using OpenLogix5000.Core.Model;

namespace OpenLogix5000.Smoke;

/// <summary>
/// Ladder tree-editing tests: the operations the graphical canvas uses to insert / delete / move /
/// branch instructions. These mutate the same rung tree the L5K text view renders, so locking their
/// behaviour here keeps the two views consistent.
/// </summary>
internal static class LadderEditSuite
{
    public static void Register()
    {
        Program.Test("ladder-edit: insert into an empty rung", InsertIntoEmptyRung);
        Program.Test("ladder-edit: insert wraps a bare-instruction root", InsertWrapsBareRoot);
        Program.Test("ladder-edit: InsertAt honours the index and clamps", InsertAtClamps);
        Program.Test("ladder-edit: FindParent locates nested nodes", FindParentLocates);
        Program.Test("ladder-edit: delete removes from a series", DeleteFromSeries);
        Program.Test("ladder-edit: deleting a branch collapses a one-branch parallel", DeleteBranchCollapses);
        Program.Test("ladder-edit: InsertBranch wraps an element in a new parallel", InsertBranchWraps);
        Program.Test("ladder-edit: DeleteBranch removes and collapses", DeleteBranchRemoves);
        Program.Test("ladder-edit: Move relocates an instruction", MoveRelocates);
        Program.Test("ladder-edit: ContainsNode finds nested / absent nodes", ContainsNodeFinds);
        Program.Test("ladder-edit: FindEnclosingBranch locates the branch containing a node", FindEnclosingBranchLocates);
    }

    private static InstructionNode Instr(string mnemonic, params string[] operands) =>
        LadderEdit.CreateInstruction(mnemonic, operands);

    private static RungSequence Seq(params RungNode[] elements)
    {
        var s = new RungSequence();
        foreach (var e in elements) s.Elements.Add(e);
        return s;
    }

    private static RungParallel Par(params RungNode[] branches)
    {
        var p = new RungParallel();
        foreach (var b in branches) p.Branches.Add(b);
        return p;
    }

    private static void InsertIntoEmptyRung()
    {
        var rung = new LadderRung();               // Root defaults to an empty RungSequence
        var node = Instr("XIC", "A");
        LadderEdit.InsertIntoRung(rung, node);
        Program.Assert(rung.Root is RungSequence seq && seq.Elements.Count == 1 && ReferenceEquals(seq.Elements[0], node),
            "inserted into the empty rung root");
    }

    private static void InsertWrapsBareRoot()
    {
        var bare = Instr("XIC", "Bare");
        var rung = new LadderRung { Root = bare };
        var node = Instr("OTE", "Out");

        LadderEdit.InsertIntoRung(rung, node);
        Program.Assert(rung.Root is RungSequence, "root wrapped into a sequence");
        var seq = (RungSequence)rung.Root;
        Program.AssertEqual(2, seq.Elements.Count, "bare + new element");
        Program.Assert(ReferenceEquals(seq.Elements[0], bare), "bare instruction kept first");
        Program.Assert(ReferenceEquals(seq.Elements[1], node), "new element appended");
    }

    private static void InsertAtClamps()
    {
        var a = Instr("XIC", "A");
        var b = Instr("XIC", "B");
        var seq = Seq(a, b);
        var x = Instr("XIC", "X");
        var y = Instr("XIC", "Y");

        LadderEdit.InsertAt(seq, 99, x);
        Program.Assert(ReferenceEquals(seq.Elements[2], x), "high index clamps to the end");

        LadderEdit.InsertAt(seq, -5, y);
        Program.Assert(ReferenceEquals(seq.Elements[0], y), "negative index clamps to the front");
    }

    private static void FindParentLocates()
    {
        var inner = Instr("XIC", "Inner");
        var branch = Seq(inner);
        var par = Par(branch, Seq(Instr("XIC", "Other")));
        var outer = Seq(par, Instr("OTE", "Out"));
        var rung = new LadderRung { Root = outer };

        var found = LadderEdit.FindParent(rung.Root, inner);
        Program.Assert(found != null, "found the parent of a nested node");
        Program.Assert(ReferenceEquals(found!.Value.Parent, branch), "parent is the branch series");
        Program.AssertEqual(0, found.Value.Index, "index within the branch");

        Program.Assert(LadderEdit.FindParent(rung.Root, outer) == null, "the root has no parent");
    }

    private static void DeleteFromSeries()
    {
        var a = Instr("XIC", "A");
        var b = Instr("XIC", "B");
        var c = Instr("OTE", "C");
        var seq = Seq(a, b, c);
        var rung = new LadderRung { Root = seq };

        Program.Assert(LadderEdit.Delete(rung, b), "delete returned true");
        Program.AssertEqual(2, seq.Elements.Count, "one element removed");
        Program.Assert(ReferenceEquals(seq.Elements[0], a) && ReferenceEquals(seq.Elements[1], c), "A and C remain in order");
        Program.Assert(!LadderEdit.Delete(rung, Instr("XIC", "Absent")), "deleting an absent node returns false");
    }

    private static void DeleteBranchCollapses()
    {
        var branchA = Seq(Instr("XIC", "A"));
        var branchB = Seq(Instr("XIC", "B"));
        var par = Par(branchA, branchB);
        var rung = new LadderRung { Root = par };

        Program.Assert(LadderEdit.Delete(rung, branchA), "deleting a whole branch succeeds");
        Program.Assert(ReferenceEquals(rung.Root, branchB), "parallel collapsed to the surviving branch");
    }

    private static void InsertBranchWraps()
    {
        var a = Instr("XIC", "A");
        var b = Instr("XIC", "B");
        var seq = Seq(a, b);
        var rung = new LadderRung { Root = seq };

        LadderEdit.InsertBranch(rung, seq, 0);
        Program.AssertEqual(2, seq.Elements.Count, "top-level element count unchanged");
        Program.Assert(seq.Elements[0] is RungParallel, "element 0 wrapped in a parallel");
        var p = (RungParallel)seq.Elements[0];
        Program.AssertEqual(2, p.Branches.Count, "parallel has two branches");
        Program.Assert(ReferenceEquals(p.Branches[0], a), "first branch is the original element");
        Program.Assert(p.Branches[1] is RungSequence, "second branch is an empty series");
        Program.Assert(ReferenceEquals(seq.Elements[1], b), "element 1 untouched");
    }

    private static void DeleteBranchRemoves()
    {
        var branchA = Seq(Instr("XIC", "A"));
        var branchB = Seq(Instr("XIC", "B"));
        var par = Par(branchA, branchB);
        var rung = new LadderRung { Root = par };

        Program.Assert(LadderEdit.DeleteBranch(rung, par, 1), "delete branch returned true");
        Program.AssertEqual(1, par.Branches.Count, "one branch remains in the group");
        Program.Assert(ReferenceEquals(rung.Root, branchA), "root collapsed to the surviving branch A");
        Program.Assert(!LadderEdit.DeleteBranch(rung, par, 0), "a one-branch group refuses further branch deletion");
    }

    private static void MoveRelocates()
    {
        var a = Instr("XIC", "A");
        var b = Instr("XIC", "B");
        var c = Instr("XIC", "C");
        var seq = Seq(a, b, c);
        var rung = new LadderRung { Root = seq };

        Program.Assert(LadderEdit.Move(rung, c, seq, 0), "move returned true");
        Program.AssertEqual(3, seq.Elements.Count, "still three elements");
        Program.Assert(ReferenceEquals(seq.Elements[0], c), "C moved to the front");
        Program.Assert(ReferenceEquals(seq.Elements[1], a), "A shifted right");
        Program.Assert(ReferenceEquals(seq.Elements[2], b), "B shifted right");

        Program.Assert(!LadderEdit.Move(rung, seq, seq, 0), "moving the root is refused");
    }

    private static void ContainsNodeFinds()
    {
        var inner = Instr("XIC", "Inner");
        var branch = Seq(inner);
        var par = Par(branch, Seq(Instr("XIC", "Other")));
        var outer = Seq(par, Instr("OTE", "Out"));

        Program.Assert(LadderEdit.ContainsNode(outer, inner), "finds a deeply nested node");
        Program.Assert(LadderEdit.ContainsNode(branch, inner), "finds a direct child");
        Program.Assert(!LadderEdit.ContainsNode(outer, Instr("XIC", "Absent")), "an absent node is not contained");
        Program.Assert(!LadderEdit.ContainsNode(inner, outer), "a leaf does not contain its ancestor");
    }

    private static void FindEnclosingBranchLocates()
    {
        var target = Instr("XIC", "Target");
        var branchA = Seq(target);
        var branchB = Seq(Instr("XIC", "B"));
        var par = Par(branchA, branchB);
        var outer = Seq(Instr("XIC", "Lead"), par, Instr("OTE", "Out"));

        var found = LadderEdit.FindEnclosingBranch(outer, target);
        Program.Assert(found != null, "found the enclosing branch");
        Program.Assert(ReferenceEquals(found!.Value.Parallel, par), "parallel is the enclosing group");
        Program.AssertEqual(0, found.Value.BranchIndex, "target is in branch 0");

        var foundB = LadderEdit.FindEnclosingBranch(outer, branchB.Elements[0]);
        Program.Assert(foundB != null && foundB.Value.BranchIndex == 1, "a branch-1 node resolves to index 1");

        Program.Assert(LadderEdit.FindEnclosingBranch(outer, outer.Elements[0]) == null,
            "a top-level element is not inside any branch");
    }
}