using System.Linq;
using OpenLogix5000.Core.Model;

namespace OpenLogix5000.Smoke;

/// <summary>
/// Graphical ladder layout tests: the pure geometry that the canvas paints. Series chains run
/// left-to-right on a common centre line; parallel branches stack vertically, left-aligned. These
/// lock the rendering contract without needing a display.
/// </summary>
internal static class LadderLayoutSuite
{
    public static void Register()
    {
        Program.Test("ladder-layout: contact vs box element sizing", ElementSizing);
        Program.Test("ladder-layout: series chain advances left-to-right on a common centre line", SeriesLayout);
        Program.Test("ladder-layout: parallel branches stack vertically, left-aligned", ParallelLayout);
        Program.Test("ladder-layout: nested sequence + parallel (seal-in with branch)", MixedLayout);
        Program.Test("ladder-layout: instruction leaves enumerated in order", InstructionEnumeration);
        Program.Test("ladder-layout: hit-test selects the instruction under a point", HitTesting);
        Program.Test("ladder-layout: hit-test resolves the right instruction inside parallel branches", HitTestInBranches);
        Program.Test("ladder-layout: drop resolves to the branch series when dropped inside a branch", DropIntoBranch);
        Program.Test("ladder-layout: drop appends to the top level in empty space / returns null for bare root", DropFallback);
    }

    private static InstructionInstance Ins(string mnemonic, params string[] operands)
    {
        var i = new InstructionInstance { Mnemonic = mnemonic };
        foreach (var o in operands) i.Operands.Add(o);
        return i;
    }

    private static RungNode Seq(params RungNode[] elements)
    {
        var s = new RungSequence();
        foreach (var e in elements) s.Elements.Add(e);
        return s;
    }

    private static RungNode Par(params RungNode[] branches)
    {
        var p = new RungParallel();
        foreach (var b in branches) p.Branches.Add(b);
        return p;
    }

    private static RungNode Instr(string mnemonic, params string[] operands) =>
        new InstructionNode { Instruction = Ins(mnemonic, operands) };

    private static void ElementSizing()
    {
        Program.Assert(LadderLayout.IsContactStyle("XIC"), "XIC is contact style");
        Program.Assert(LadderLayout.IsContactStyle("OTE"), "OTE is contact style");
        Program.Assert(!LadderLayout.IsContactStyle("TON"), "TON is a box");
        Program.Assert(!LadderLayout.IsContactStyle("MOV"), "MOV is a box");

        var (cw, ch) = LadderLayout.ElementSize("XIC");
        var (bw, bh) = LadderLayout.ElementSize("TON");
        Program.Assert(bw > cw, "box wider than contact");
        Program.Assert(bh > ch, "box taller than contact");
        Program.AssertEqual(LadderMetrics.ContactWidth, cw, "contact width metric");
    }

    private static void SeriesLayout()
    {
        var root = Seq(Instr("XIC", "Start"), Instr("XIC", "Stop"), Instr("OTE", "Motor"));
        var layout = LadderLayout.Build(root);

        Program.AssertEqual(3, layout.Children.Count, "three series elements");
        Program.Assert(layout.Children[0].X < layout.Children[1].X, "element 1 left of element 2");
        Program.Assert(layout.Children[1].X < layout.Children[2].X, "element 2 left of element 3");
        Program.AssertEqual(layout.Children[0].CenterY, layout.Children[1].CenterY, "common centre line (0-1)");
        Program.AssertEqual(layout.Children[1].CenterY, layout.Children[2].CenterY, "common centre line (1-2)");

        // Total width = 3 contacts + 2 gaps.
        Program.AssertEqual(LadderMetrics.ContactWidth * 3 + LadderMetrics.SeriesGap * 2, layout.Width, "series width");
        // Each step advances by contact width + gap.
        Program.AssertEqual(LadderMetrics.ContactWidth + LadderMetrics.SeriesGap, layout.Children[1].X - layout.Children[0].X, "step 0->1");
    }

    private static void ParallelLayout()
    {
        var root = Par(Seq(Instr("XIC", "A")), Seq(Instr("XIC", "B")), Seq(Instr("XIC", "C")));
        var layout = LadderLayout.Build(root);

        Program.AssertEqual(3, layout.Children.Count, "three branches");
        Program.AssertEqual(layout.Children[0].X, layout.Children[1].X, "branches left-aligned (0-1)");
        Program.AssertEqual(layout.Children[1].X, layout.Children[2].X, "branches left-aligned (1-2)");
        Program.Assert(layout.Children[0].Y < layout.Children[1].Y, "branch 1 above branch 2");
        Program.Assert(layout.Children[1].Y < layout.Children[2].Y, "branch 2 above branch 3");
        Program.AssertEqual(LadderMetrics.ContactHeight * 3 + LadderMetrics.BranchGap * 2, layout.Height, "parallel height");
    }

    private static void MixedLayout()
    {
        // XIC(Start) series [ XIC(A) parallel [ XIC(B) series OTE(X), XIC(C) ] ] series OTE(Motor)
        var branch1 = Seq(Instr("XIC", "B"), Instr("OTE", "X"));
        var branch2 = Seq(Instr("XIC", "C"));
        var inner = Seq(Instr("XIC", "A"), Par(branch1, branch2));
        var root = Seq(inner, Instr("OTE", "Motor"));

        var layout = LadderLayout.Build(root);
        Program.AssertEqual(2, layout.Children.Count, "top-level series has 2 elements");

        // root = [ inner, OTE(Motor) ]; inner = [ XIC(A), parallel ]; parallel = [ branch1, branch2 ].
        var innerSeq = layout.Children[0];
        var ote = layout.Children[1];
        Program.AssertEqual(2, innerSeq.Children.Count, "inner series has 2 elements");
        var parallel = innerSeq.Children[1];

        Program.Assert(parallel.Right <= ote.X, "parallel group left of final coil");
        Program.AssertEqual(2, parallel.Children.Count, "parallel has 2 branches");
        Program.AssertEqual(parallel.Children[0].X, parallel.Children[1].X, "mixed: branches left-aligned");
        // Branch 1 is taller (contact + box) than branch 2 (contact).
        Program.Assert(parallel.Children[0].Height >= parallel.Children[1].Height, "taller branch drives group height");
    }

    private static void InstructionEnumeration()
    {
        var root = Seq(Instr("XIC", "Start"), Par(Seq(Instr("XIC", "A")), Seq(Instr("XIC", "B"))), Instr("OTE", "Motor"));
        var layout = LadderLayout.Build(root);
        var mnemonics = LadderLayout.Instructions(layout).Select(i => i.Instruction.Mnemonic).ToList();

        Program.AssertEqual(4, mnemonics.Count, "four instruction leaves");
        Program.AssertEqual("XIC", mnemonics[0], "first leaf XIC(Start)");
        Program.AssertEqual("OTE", mnemonics[^1], "last leaf OTE(Motor)");
        // Depth-first order visits the parallel's branches between the outer series elements.
        Program.Assert(mnemonics.Skip(1).Take(2).All(m => m == "XIC"), "parallel leaves are the two XICs");
    }

    private static void HitTesting()
    {
        var root = Seq(Instr("XIC", "Start"), Instr("XIC", "Mid"), Instr("OTE", "Out"));
        var layout = LadderLayout.Build(root);

        // The centre of every instruction box hits that exact instruction node.
        foreach (var child in layout.Children)
        {
            if (child.Node is not InstructionNode instrNode) continue;
            var hit = LadderLayout.HitTest(layout, child.CenterX, child.CenterY);
            Program.Assert(hit != null, "centre of an element hits something");
            Program.Assert(ReferenceEquals(hit, instrNode), "centre hits the exact instruction node");
        }

        // The gap between two series elements is inside the rung's bounds but hits no instruction.
        double gapX = (layout.Children[0].Right + layout.Children[1].X) / 2;
        Program.Assert(LadderLayout.HitTest(layout, gapX, layout.Children[0].CenterY) == null,
            "gap between elements hits nothing");

        // A point above the rung (outside every box) hits nothing.
        Program.Assert(LadderLayout.HitTest(layout, layout.CenterX, -10) == null, "above the rung hits nothing");
    }

    private static void HitTestInBranches()
    {
        // Parallel: [ XIC(A) series OTE(X) ] over [ XIC(B) ].
        var root = Par(Seq(Instr("XIC", "A"), Instr("OTE", "X")), Seq(Instr("XIC", "B")));
        var layout = LadderLayout.Build(root);

        // Hitting the second element of the first branch resolves to that branch's OTE.
        var oteX = layout.Children[0].Children[1];
        var hit1 = LadderLayout.HitTest(layout, oteX.CenterX, oteX.CenterY);
        Program.Assert(hit1 != null, "hit inside first branch");
        Program.AssertEqual("OTE", hit1!.Instruction.Mnemonic, "first-branch hit returns the OTE");

        // Hitting the second branch resolves to its XIC.
        var branch1 = layout.Children[1];
        var hit2 = LadderLayout.HitTest(layout, branch1.CenterX, branch1.CenterY);
        Program.Assert(hit2 != null, "hit inside second branch");
        Program.AssertEqual("XIC", hit2!.Instruction.Mnemonic, "second-branch hit returns its XIC");

        // The vertical gap between branches hits nothing.
        double gapY = (layout.Children[0].Bottom + layout.Children[1].Y) / 2;
        Program.Assert(LadderLayout.HitTest(layout, layout.Children[0].CenterX, gapY) == null,
            "gap between branches hits nothing");
    }

    private static void DropIntoBranch()
    {
        // Top level: [ XIC(A)  series  parallel[ XIC(B) / XIC(C) ] ].
        var a = Instr("XIC", "A");
        var branchB = Seq(Instr("XIC", "B"));
        var branchC = Seq(Instr("XIC", "C"));
        var par = Par(branchB, branchC);
        var root = Seq(a, par);
        var layout = LadderLayout.Build(root);

        // Drop just inside branch B's left edge (left of B's centre) → insert at index 0 of branch B.
        var target = LadderLayout.ResolveDrop(layout, 56, 13);
        Program.Assert(target != null, "a drop inside a branch resolves");
        Program.Assert(ReferenceEquals(target!.Sequence, branchB), "targets branch B's series");
        Program.AssertEqual(0, target.Index, "inserts before B (left of its centre)");
    }

    private static void DropFallback()
    {
        var a = Instr("XIC", "A");
        var branchB = Seq(Instr("XIC", "B"));
        var branchC = Seq(Instr("XIC", "C"));
        var par = Par(branchB, branchC);
        var root = Seq(a, par);
        var layout = LadderLayout.Build(root);

        // Drop in the vertical gap between branches (inside root, right of the parallel) → append
        // to the top-level series.
        var gap = LadderLayout.ResolveDrop(layout, 99, 32);
        Program.Assert(gap != null, "a drop in empty space resolves");
        Program.Assert(ReferenceEquals(gap!.Sequence, root), "falls back to the top-level series");
        Program.AssertEqual(2, gap.Index, "appends after the two top-level elements");

        // A bare-instruction root has no series to target → null (the caller wraps it).
        var bareLayout = LadderLayout.Build(Instr("XIC", "Solo"));
        Program.Assert(LadderLayout.ResolveDrop(bareLayout, 20, 13) == null, "a bare-instruction root returns null");
    }
}