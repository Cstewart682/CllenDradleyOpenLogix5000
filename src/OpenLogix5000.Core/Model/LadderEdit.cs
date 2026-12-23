namespace OpenLogix5000.Core.Model;

/// <summary>
/// Tree-editing operations on a ladder rung's condition graph. These mutate the
/// <see cref="RungSequence"/> / <see cref="RungParallel"/> / <see cref="InstructionNode"/> tree in
/// place. Both the graphical canvas and the L5K text view read the same tree, so an edit made here
/// shows up in both after a refresh. Kept in Core and free of any UI so every operation is
/// unit-testable headlessly.
/// </summary>
public static class LadderEdit
{
    /// <summary>Build an <see cref="InstructionNode"/> from a mnemonic + operand list.</summary>
    public static InstructionNode CreateInstruction(string mnemonic, params string[] operands)
    {
        var inst = new InstructionInstance { Mnemonic = mnemonic };
        foreach (var o in operands) inst.Operands.Add(o);
        return new InstructionNode { Instruction = inst };
    }

    /// <summary>Insert <paramref name="node"/> into <paramref name="seq"/> at <paramref name="index"/>,
    /// clamped to the valid range.</summary>
    public static void InsertAt(RungSequence seq, int index, RungNode node)
    {
        int i = Math.Clamp(index, 0, seq.Elements.Count);
        seq.Elements.Insert(i, node);
    }

    /// <summary>Insert a node into a rung's top-level condition. If the root is a bare instruction
    /// (not a series), it is wrapped in a new <see cref="RungSequence"/> first. <paramref name="index"/>
    /// of -1 appends.</summary>
    public static void InsertIntoRung(LadderRung rung, RungNode node, int index = -1)
    {
        if (rung.Root is not RungSequence seq)
        {
            var wrapper = new RungSequence();
            if (rung.Root != null) wrapper.Elements.Add(rung.Root);
            rung.Root = wrapper;
            seq = wrapper;
        }
        InsertAt(seq, index < 0 ? seq.Elements.Count : index, node);
    }

    /// <summary>Locate <paramref name="node"/>'s parent container and child index, or null when it is
    /// the root or not present in the tree.</summary>
    public static (RungNode Parent, int Index)? FindParent(RungNode root, RungNode node)
    {
        switch (root)
        {
            case RungSequence seq:
                for (int i = 0; i < seq.Elements.Count; i++)
                {
                    if (ReferenceEquals(seq.Elements[i], node)) return (seq, i);
                    var found = FindParent(seq.Elements[i], node);
                    if (found != null) return found;
                }
                return null;
            case RungParallel par:
                for (int i = 0; i < par.Branches.Count; i++)
                {
                    if (ReferenceEquals(par.Branches[i], node)) return (par, i);
                    var found = FindParent(par.Branches[i], node);
                    if (found != null) return found;
                }
                return null;
            default:
                return null;
        }
    }

    /// <summary>Remove a branch from a parallel group, collapsing the group when fewer than two
    /// branches remain (a 1-branch parallel becomes that branch; a 0-branch parallel becomes an
    /// empty series). Handles the group being the rung root.</summary>
    private static void RemoveBranchAndCollapse(LadderRung rung, RungParallel par, int index)
    {
        par.Branches.RemoveAt(index);
        if (par.Branches.Count == 1)
            ReplaceNode(rung, par, par.Branches[0]);
        else if (par.Branches.Count == 0)
            ReplaceNode(rung, par, new RungSequence());
    }

    /// <summary>Replace <paramref name="old"/> with <paramref name="newNode"/> inside its parent, or
    /// reassign the rung root when <paramref name="old"/> is the root.</summary>
    private static void ReplaceNode(LadderRung rung, RungNode old, RungNode newNode)
    {
        if (ReferenceEquals(rung.Root, old)) { rung.Root = newNode; return; }
        var found = FindParent(rung.Root, old);
        if (found == null) return;
        var (parent, index) = found.Value;
        if (parent is RungSequence seq) seq.Elements[index] = newNode;
        else if (parent is RungParallel par) par.Branches[index] = newNode;
    }

    /// <summary>Delete <paramref name="node"/> from the rung, collapsing any parallel group it leaves
    /// under-filled. Deleting the rung's whole root replaces it with an empty series. Returns false
    /// when the node is not in the tree.</summary>
    public static bool Delete(LadderRung rung, RungNode node)
    {
        if (ReferenceEquals(rung.Root, node))
        {
            rung.Root = new RungSequence();
            return true;
        }
        var found = FindParent(rung.Root, node);
        if (found == null) return false;
        var (parent, index) = found.Value;

        if (parent is RungSequence seq) { seq.Elements.RemoveAt(index); return true; }
        if (parent is RungParallel par) { RemoveBranchAndCollapse(rung, par, index); return true; }
        return false;
    }

    /// <summary>Move <paramref name="node"/> out of its current position and into
    /// <paramref name="target"/> at <paramref name="index"/> (clamped). The source group is collapsed
    /// if it becomes under-filled. Returns false when the node is the root or not found.</summary>
    public static bool Move(LadderRung rung, RungNode node, RungSequence target, int index)
    {
        if (ReferenceEquals(rung.Root, node)) return false;
        var found = FindParent(rung.Root, node);
        if (found == null) return false;
        var (parent, parentIndex) = found.Value;

        if (parent is RungSequence srcSeq) srcSeq.Elements.RemoveAt(parentIndex);
        else if (parent is RungParallel srcPar) { RemoveBranchAndCollapse(rung, srcPar, parentIndex); }
        else return false;

        // Re-locate the target after the source mutation (collapse may have replaced containers),
        // falling back to the instance we were given when it is still attached.
        RungSequence dest = ResolveStillAttached(rung.Root, target) ?? target;
        InsertAt(dest, index, node);
        return true;
    }

    private static RungSequence? ResolveStillAttached(RungNode root, RungSequence node)
    {
        if (ReferenceEquals(root, node)) return node;
        switch (root)
        {
            case RungSequence s:
                foreach (var e in s.Elements) { var r = ResolveStillAttached(e, node); if (r != null) return r; }
                return null;
            case RungParallel p:
                foreach (var b in p.Branches) { var r = ResolveStillAttached(b, node); if (r != null) return r; }
                return null;
            default:
                return null;
        }
    }

    /// <summary>Wrap the element at <paramref name="index"/> of <paramref name="seq"/> in a new
    /// parallel group whose first branch is that element and second branch is empty — the Studio 5000
    /// "add branch" operation.</summary>
    public static void InsertBranch(LadderRung rung, RungSequence seq, int index)
    {
        if (index < 0 || index >= seq.Elements.Count) return;
        var par = new RungParallel();
        par.Branches.Add(seq.Elements[index]);
        par.Branches.Add(new RungSequence());
        seq.Elements[index] = par;
    }

    /// <summary>Delete one branch of a parallel group (collapsing when under-filled).</summary>
    public static bool DeleteBranch(LadderRung rung, RungParallel par, int branchIndex)
    {
        if (branchIndex < 0 || branchIndex >= par.Branches.Count) return false;
        if (par.Branches.Count <= 1) return false;   // keep at least the structure meaningful
        RemoveBranchAndCollapse(rung, par, branchIndex);
        return true;
    }

    /// <summary>True when <paramref name="node"/> is anywhere inside the subtree rooted at
    /// <paramref name="root"/> (reference equality).</summary>
    public static bool ContainsNode(RungNode root, RungNode node)
    {
        if (ReferenceEquals(root, node)) return true;
        switch (root)
        {
            case RungSequence seq:
                foreach (var e in seq.Elements) if (ContainsNode(e, node)) return true;
                return false;
            case RungParallel par:
                foreach (var b in par.Branches) if (ContainsNode(b, node)) return true;
                return false;
            default:
                return false;
        }
    }

    /// <summary>Find the parallel group whose branch (directly or transitively) contains
    /// <paramref name="node"/>, plus that branch's index — the "which branch am I in?" query the
    /// canvas needs for delete-branch. Returns the shallowest enclosing parallel, or null when the
    /// node is not inside any branch.</summary>
    public static (RungParallel Parallel, int BranchIndex)? FindEnclosingBranch(RungNode root, RungNode node)
    {
        switch (root)
        {
            case RungParallel par:
                for (int i = 0; i < par.Branches.Count; i++)
                    if (ContainsNode(par.Branches[i], node)) return (par, i);
                foreach (var b in par.Branches)
                {
                    var found = FindEnclosingBranch(b, node);
                    if (found != null) return found;
                }
                return null;
            case RungSequence seq:
                foreach (var e in seq.Elements)
                {
                    var found = FindEnclosingBranch(e, node);
                    if (found != null) return found;
                }
                return null;
            default:
                return null;
        }
    }
}