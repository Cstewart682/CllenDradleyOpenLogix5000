namespace OpenLogix5000.Core.Model;

/// <summary>
/// Graphical metrics for ladder rendering, in abstract units (the canvas control scales these to
/// device pixels). Keeping the layout in Core makes it unit-testable without a display.
/// </summary>
public static class LadderMetrics
{
    public const double ContactWidth = 46;   // narrow symbol: XIC/XIO/OTE/OTL/OTU
    public const double ContactHeight = 26;
    public const double BoxWidth = 70;       // function / timer / counter / compare box
    public const double BoxHeight = 40;
    public const double SeriesGap = 8;       // horizontal gap between series elements
    public const double BranchGap = 12;      // vertical gap between parallel branches
    public const double RungGap = 18;        // vertical gap between rungs on the canvas
    public const double LeftMargin = 34;     // space for the rung number gutter
    public const double RightMargin = 16;
}

/// <summary>A positioned node in a rendered rung — the layout result the canvas paints.</summary>
public sealed class LadderLayoutNode
{
    public required RungNode Node { get; init; }
    public double X { get; set; }
    public double Y { get; set; }
    public double Width { get; set; }
    public double Height { get; set; }
    public List<LadderLayoutNode> Children { get; } = new();

    public double Right => X + Width;
    public double Bottom => Y + Height;
    public double CenterX => X + Width / 2;
    public double CenterY => Y + Height / 2;

    /// <summary>True when the point (x, y) falls inside this node's bounding box.</summary>
    public bool Contains(double x, double y) => x >= X && x <= Right && y >= Y && y <= Bottom;
}

/// <summary>
/// Lays a rung's condition tree out for graphical rendering. Series chains run left-to-right;
/// parallel groups stack their branches vertically (left-aligned on a common rail), exactly the
/// Studio 5000 branch convention. Pure geometry — no drawing — so it is unit-testable.
/// </summary>
public static class LadderLayout
{
    /// <summary>Bounding size of a node's subtree.</summary>
    public static (double Width, double Height) Measure(RungNode node) => node switch
    {
        InstructionNode inst => ElementSize(inst.Instruction.Mnemonic),
        RungSequence seq => MeasureSequence(seq),
        RungParallel par => MeasureParallel(par),
        _ => (0, 0),
    };

    private static (double Width, double Height) MeasureSequence(RungSequence seq)
    {
        if (seq.Elements.Count == 0) return (0, 0);
        double width = 0, height = 0;
        for (int i = 0; i < seq.Elements.Count; i++)
        {
            var (w, h) = Measure(seq.Elements[i]);
            width += w + (i > 0 ? LadderMetrics.SeriesGap : 0);
            height = Math.Max(height, h);
        }
        return (width, height);
    }

    private static (double Width, double Height) MeasureParallel(RungParallel par)
    {
        if (par.Branches.Count == 0) return (0, 0);
        double width = 0, height = 0;
        for (int i = 0; i < par.Branches.Count; i++)
        {
            var (w, h) = Measure(par.Branches[i]);
            width = Math.Max(width, w);
            height += h + (i > 0 ? LadderMetrics.BranchGap : 0);
        }
        return (width, height);
    }

    /// <summary>Per-instruction element size: contacts are narrow, functions/timers/compares are boxes.</summary>
    public static (double Width, double Height) ElementSize(string mnemonic) =>
        IsContactStyle(mnemonic)
            ? (LadderMetrics.ContactWidth, LadderMetrics.ContactHeight)
            : (LadderMetrics.BoxWidth, LadderMetrics.BoxHeight);

    /// <summary>Contacts/coils/one-shots render as narrow symbols; everything else as a labelled box.</summary>
    public static bool IsContactStyle(string mnemonic) =>
        mnemonic.Trim().ToUpperInvariant() switch
        {
            "XIC" or "XIO" or "OTE" or "OTL" or "OTU" => true,
            _ => false,
        };

    /// <summary>Build the positioned layout tree for a rung root.</summary>
    public static LadderLayoutNode Build(RungNode root)
    {
        var (w, h) = Measure(root);
        var node = Wrap(root, 0, 0, w, h);
        Assign(root, node);
        return node;
    }

    private static LadderLayoutNode Wrap(RungNode node, double x, double y, double w, double h) =>
        new() { Node = node, X = x, Y = y, Width = w, Height = h };

    /// <summary>Recursively assign child positions inside an already-sized parent.</summary>
    private static void Assign(RungNode node, LadderLayoutNode layout)
    {
        switch (node)
        {
            case RungSequence seq:
            {
                double x = layout.X;
                foreach (var child in seq.Elements)
                {
                    var (cw, ch) = Measure(child);
                    var childLayout = Wrap(child, x, layout.Y + (layout.Height - ch) / 2, cw, ch);
                    layout.Children.Add(childLayout);
                    Assign(child, childLayout);
                    x += cw + LadderMetrics.SeriesGap;
                }
                break;
            }
            case RungParallel par:
            {
                // Branches are left-aligned on the group's left edge and stack vertically.
                double y = layout.Y;
                foreach (var branch in par.Branches)
                {
                    var (bw, bh) = Measure(branch);
                    var branchLayout = Wrap(branch, layout.X, y, bw, bh);
                    layout.Children.Add(branchLayout);
                    Assign(branch, branchLayout);
                    y += bh + LadderMetrics.BranchGap;
                }
                break;
            }
            // InstructionNode: leaf, nothing to assign.
        }
    }

    /// <summary>
    /// Collect every instruction leaf in rendering order (depth-first), for hit-testing and the
    /// canvas's symbol pass.
    /// </summary>
    public static IEnumerable<InstructionNode> Instructions(LadderLayoutNode layout)
    {
        if (layout.Node is InstructionNode inst) yield return inst;
        foreach (var child in layout.Children)
            foreach (var i in Instructions(child))
                yield return i;
    }

    /// <summary>
    /// Return the instruction leaf whose box contains the point (x, y), or null when the point is
    /// in empty space / a connector. This is the hit-test the canvas uses for click-to-select;
    /// keeping it here makes selection geometry unit-testable without a display.
    /// </summary>
    public static InstructionNode? HitTest(LadderLayoutNode layout, double x, double y)
    {
        if (!layout.Contains(x, y)) return null;
        if (layout.Node is InstructionNode inst) return inst;
        foreach (var child in layout.Children)
        {
            var hit = HitTest(child, x, y);
            if (hit != null) return hit;
        }
        return null;
    }

    /// <summary>Where a dragged instruction should be inserted: a series to insert into and the
    /// index within it. <see cref="Sequence"/> is the live model node, so the reference stays valid
    /// after the (transient) layout is discarded.</summary>
    public sealed record DropTarget(RungSequence Sequence, int Index);

    /// <summary>
    /// Resolve a drop point (layout coordinates) to the series it should be inserted into and the
    /// index within it. Prefers the deepest series containing the point — so dropping inside a
    /// parallel branch targets that branch's condition — and otherwise falls back to the top-level
    /// series (appending). Returns null only for a bare-instruction root, which the caller wraps via
    /// <c>LadderEdit.InsertIntoRung</c>. This is the geometry the canvas uses to place a dragged
    /// instruction; unit-testable without a display.
    /// </summary>
    public static DropTarget? ResolveDrop(LadderLayoutNode layout, double x, double y)
    {
        var (seq, index) = FindDeepestSequence(layout, x, y);
        if (seq != null) return new DropTarget(seq, index);
        if (layout.Node is RungSequence root) return new DropTarget(root, root.Elements.Count);
        return null;
    }

    private static (RungSequence? Seq, int Index) FindDeepestSequence(LadderLayoutNode node, double x, double y)
    {
        if (!node.Contains(x, y)) return (null, 0);

        // A deeper series inside this subtree wins (e.g. a parallel branch's own condition).
        foreach (var child in node.Children)
        {
            var (deep, deepIndex) = FindDeepestSequence(child, x, y);
            if (deep != null) return (deep, deepIndex);
        }

        if (node.Node is RungSequence seq)
        {
            // Insert index = how many children sit left of the drop point's centre line.
            int index = 0;
            foreach (var child in node.Children)
                if (x >= child.CenterX) index++;
            return (seq, index);
        }
        return (null, 0);
    }
}