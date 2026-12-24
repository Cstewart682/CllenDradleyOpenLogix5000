using OpenLogix5000.Core.Instructions;
using OpenLogix5000.Core.Model;

namespace OpenLogix5000.App.Ui;

/// <summary>
/// Graphical ladder canvas: renders a routine's rung tree the way Studio 5000 draws it — power
/// rails, contact/coil symbols, function boxes with operand text, and vertical parallel-branch
/// connectors — scrollable top-to-bottom. Click selects an instruction (highlighted); instructions
/// can be dragged in from the <see cref="InstructionPaletteForm"/>, deleted, and operand-edited
/// (double-click). Every edit mutates the shared rung tree and raises <see cref="ContentEdited"/>
/// so the host can mark the project dirty and refresh the L5K text view. Layout geometry, hit
/// testing and drop resolution come from <see cref="LadderLayout"/> in Core so they are unit-testable.
/// </summary>
public sealed class LadderCanvasControl : Panel
{
    /// <summary>Drag-and-drop format carrying an instruction mnemonic from the palette to the canvas.</summary>
    public const string InstructionDragFormat = "OpenLogix5000/Instruction";
    private static readonly Font SymbolFont = new("Segoe UI", 8.5F, FontStyle.Bold);
    private static readonly Font OperandFont = new("Segoe UI", 7.5F);
    private static readonly Font RungNumberFont = new("Segoe UI", 8F);

    private static readonly Pen RailPen = new(Color.FromArgb(60, 60, 60), 2F);
    private static readonly Pen ConnPen = new(Color.FromArgb(60, 60, 60), 1.5F);
    private static readonly Pen SymbolPen = new(Color.Black, 1.6F);
    private static readonly Brush TextBrush = Brushes.Black;
    private static readonly Color ScanColor = Color.FromArgb(255, 248, 220);   // online highlight

    private LadderContent? _content;
    private readonly List<(LadderRung Rung, double Y, double Height)> _placed = new();
    private InstructionNode? _selected;

    /// <summary>The instruction currently selected by a click, or null. Selection only for now —
    /// editing still happens in the L5K text editor.</summary>
    public InstructionNode? SelectedInstruction => _selected;

    /// <summary>Raised when the click-selection changes (hook for future inline editing / palette).</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>Raised after a model edit (insert / delete / operand change) so the host can mark
    /// the project dirty and refresh the L5K text view.</summary>
    public event EventHandler? ContentEdited;

    public LadderContent? Content
    {
        get => _content;
        set
        {
            _content = value;
            _selected = null;
            Rebuild();
            Invalidate();
        }
    }

    public LadderCanvasControl()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        BackColor = Color.White;
        TabStop = true;
        BorderStyle = BorderStyle.None;
        AutoScroll = true;
        AllowDrop = true;
    }

    /// <summary>Recompute each rung's vertical placement and the scrollable extent.</summary>
    private void Rebuild()
    {
        _placed.Clear();
        double y = LadderMetrics.RungGap;
        double maxWidth = LadderMetrics.LeftMargin + LadderMetrics.RightMargin;
        foreach (var rung in _content?.Rungs ?? new List<LadderRung>())
        {
            var (rungWidth, rungHeight) = LadderLayout.Measure(rung.Root);
            double height = Math.Max(rungHeight, LadderMetrics.ContactHeight);
            _placed.Add((rung, y, height));
            y += height + LadderMetrics.RungGap;
            maxWidth = Math.Max(maxWidth, LadderMetrics.LeftMargin + rungWidth + LadderMetrics.RightMargin);
        }
        AutoScrollMinSize = new Size((int)Math.Ceiling(maxWidth), (int)Math.Ceiling(y));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        PaintLadder(e.Graphics);
    }

    /// <summary>
    /// Draws the whole routine onto a surface. Public so the headless render self-test
    /// (<c>OpenLogix5000.exe --render-selftest</c>) can paint to a bitmap without a form.
    /// </summary>
    public void PaintLadder(Graphics g) => PaintCore(g, applyScrollOffset: true);

    /// <summary>
    /// Renders the whole routine for printing: identical to <see cref="PaintLadder"/> but always
    /// starts at the content top (the scroll offset is ignored). Works on a canvas whose handle
    /// was never created, provided <see cref="Content"/> was assigned (layout is computed there).
    /// </summary>
    public void PaintForPrint(Graphics g) => PaintCore(g, applyScrollOffset: false);

    private void PaintCore(Graphics g, bool applyScrollOffset)
    {
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        // Shift drawing by the scroll offset so scrolled content paints in the right place
        // (AutoScrollPosition is negative when scrolled; identity when at the top / in the
        // headless self-test where no handle exists).
        if (applyScrollOffset && IsHandleCreated)
            g.TranslateTransform(AutoScrollPosition.X, AutoScrollPosition.Y);

        if (_content == null || _placed.Count == 0)
        {
            g.DrawString("No rungs.", OperandFont, Brushes.Gray, 12, 12);
            return;
        }

        foreach (var (rung, y, _) in _placed)
            DrawRung(g, rung, y);
    }

    /// <summary>Total content extent (width × height in DIPs) — used by print pagination.</summary>
    public static SizeF MeasureContent(LadderContent? content)
    {
        double y = LadderMetrics.RungGap;
        double maxWidth = LadderMetrics.LeftMargin + LadderMetrics.RightMargin;
        foreach (var rung in content?.Rungs ?? new List<LadderRung>())
        {
            var (rungWidth, rungHeight) = LadderLayout.Measure(rung.Root);
            double height = Math.Max(rungHeight, LadderMetrics.ContactHeight);
            y += height + LadderMetrics.RungGap;
            maxWidth = Math.Max(maxWidth, LadderMetrics.LeftMargin + rungWidth + LadderMetrics.RightMargin);
        }
        return new SizeF((float)maxWidth, (float)y);
    }

    // ------------------------------------------------------------------
    // Interaction (select / edit / drag-drop)
    // ------------------------------------------------------------------

    /// <summary>Re-measure the rungs and repaint without touching the current selection (used when
    /// the content tree is mutated in place and the host refreshes).</summary>
    public void Relayout()
    {
        Rebuild();
        Invalidate();
    }

    /// <summary>The instruction under a client-space point, or null. Converts for the scroll offset.</summary>
    private InstructionNode? HitTestAt(int clientX, int clientY)
    {
        double contentX = clientX - AutoScrollPosition.X;
        double contentY = clientY - AutoScrollPosition.Y;
        foreach (var (rung, y, height) in _placed)
        {
            if (contentY < y - 4 || contentY > y + height + 4) continue;   // outside this rung's band
            var layout = LadderLayout.Build(rung.Root);
            var hit = LadderLayout.HitTest(layout, contentX - LadderMetrics.LeftMargin, contentY - y);
            if (hit != null) return hit;
        }
        return null;
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        if (e.Button != MouseButtons.Left) return;
        Select(HitTestAt(e.X, e.Y));   // clicking empty space clears the selection
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        var node = HitTestAt(e.X, e.Y);
        if (node == null) return;
        Select(node);
        EditOperands(node);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Delete && DeleteSelected()) e.Handled = true;
        base.OnKeyDown(e);
    }

    /// <summary>Delete the selected instruction from its rung. Returns false when nothing is selected.</summary>
    public bool DeleteSelected()
    {
        if (_selected == null || _content == null) return false;
        foreach (var (rung, _, _) in _placed)
        {
            if (ReferenceEquals(rung.Root, _selected) || LadderEdit.FindParent(rung.Root, _selected) != null)
            {
                ProjectSession.Current.BeginEdit(); // undo checkpoint before mutating
                LadderEdit.Delete(rung, _selected);
                _selected = null;
                SelectionChanged?.Invoke(this, EventArgs.Empty);
                ContentEdited?.Invoke(this, EventArgs.Empty);
                Invalidate();
                return true;
            }
        }
        return false;
    }

    /// <summary>Wrap the selected instruction's position in a new parallel branch (Studio 5000
    /// "add branch"). Valid when the selection's immediate parent is a series. Returns false when
    /// nothing is selected or the position cannot take a branch.</summary>
    public bool AddBranchAtSelection()
    {
        if (_selected == null || _content == null) return false;
        foreach (var (rung, _, _) in _placed)
        {
            var found = LadderEdit.FindParent(rung.Root, _selected);
            if (found == null) continue;
            var (parent, index) = found.Value;
            if (parent is RungSequence seq)
            {
                ProjectSession.Current.BeginEdit(); // undo checkpoint before mutating
                LadderEdit.InsertBranch(rung, seq, index);
                ContentEdited?.Invoke(this, EventArgs.Empty);
                Invalidate();
                return true;
            }
        }
        return false;
    }

    /// <summary>Delete the parallel branch containing the selected instruction (collapsing it when
    /// under-filled). Returns false when the selection is not inside a branch.</summary>
    public bool DeleteBranchAtSelection()
    {
        if (_selected == null || _content == null) return false;
        foreach (var (rung, _, _) in _placed)
        {
            var found = LadderEdit.FindEnclosingBranch(rung.Root, _selected);
            if (found == null) continue;
            var (par, branchIndex) = found.Value;
            if (LadderEdit.DeleteBranch(rung, par, branchIndex))
            {
                ProjectSession.Current.BeginEdit(); // undo checkpoint before mutating
                _selected = null;
                SelectionChanged?.Invoke(this, EventArgs.Empty);
                ContentEdited?.Invoke(this, EventArgs.Empty);
                Invalidate();
                return true;
            }
        }
        return false;
    }

    /// <summary>Open the operand editor for an instruction; on OK the edit is committed and
    /// <see cref="ContentEdited"/> is raised.</summary>
    private void EditOperands(InstructionNode node)
    {
        using var dlg = new OperandEditDialog(node.Instruction);
        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            ProjectSession.Current.BeginEdit(); // undo checkpoint before mutating
            ContentEdited?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }
    }

    // ---- drag & drop (instructions dragged in from the palette) ----

    private static bool IsInstructionDrag(DragEventArgs e) =>
        e.Data != null && e.Data.GetDataPresent(InstructionDragFormat);

    protected override void OnDragEnter(DragEventArgs e)
    {
        base.OnDragEnter(e);
        e.Effect = IsInstructionDrag(e) ? DragDropEffects.Copy : DragDropEffects.None;
    }

    protected override void OnDragOver(DragEventArgs e)
    {
        base.OnDragOver(e);
        e.Effect = IsInstructionDrag(e) ? DragDropEffects.Copy : DragDropEffects.None;
    }

    protected override void OnDragDrop(DragEventArgs e)
    {
        base.OnDragDrop(e);
        if (!IsInstructionDrag(e)) return;
        string mnemonic = e.Data!.GetData(InstructionDragFormat) as string ?? "";
        if (string.IsNullOrWhiteSpace(mnemonic) || _content == null) return;

        double contentX = e.X - AutoScrollPosition.X;
        double contentY = e.Y - AutoScrollPosition.Y;
        foreach (var (rung, y, height) in _placed)
        {
            if (contentY < y - 6 || contentY > y + height + 6) continue;
            var layout = LadderLayout.Build(rung.Root);
            var node = LadderEdit.CreateInstruction(mnemonic);
            var target = LadderLayout.ResolveDrop(layout, contentX - LadderMetrics.LeftMargin, contentY - y);
            ProjectSession.Current.BeginEdit(); // undo checkpoint before mutating
            if (target != null) LadderEdit.InsertAt(target.Sequence, target.Index, node);
            else LadderEdit.InsertIntoRung(rung, node);
            Select(node);
            ContentEdited?.Invoke(this, EventArgs.Empty);
            Invalidate();
            return;
        }
    }

    private void Select(InstructionNode? node)
    {
        if (ReferenceEquals(_selected, node)) return;
        _selected = node;
        SelectionChanged?.Invoke(this, EventArgs.Empty);
        Invalidate();
    }

    /// <summary>Programmatically select an instruction (e.g. after an edit, or for the render
    /// self-test). Pass null to clear.</summary>
    public void SelectInstruction(InstructionNode? node) => Select(node);

    private void DrawRung(Graphics g, LadderRung rung, double yBase)
    {
        var layout = LadderLayout.Build(rung.Root);
        double leftRail = LadderMetrics.LeftMargin;
        double rightRail = leftRail + layout.Width;
        double top = yBase;
        double bottom = yBase + layout.Height;

        // Online scan highlight behind the rung.
        if (rung.LastScanResult)
        {
            using var bg = new SolidBrush(Color.FromArgb(40, ScanColor));
            g.FillRectangle(bg, (float)(leftRail - 6), (float)(top - 4), (float)(layout.Width + 12), (float)(layout.Height + 8));
        }

        // Rung number (gutter).
        var numSize = g.MeasureString(rung.Number.ToString(), RungNumberFont);
        g.DrawString(rung.Number.ToString(), RungNumberFont, TextBrush,
            (float)(leftRail - 8 - numSize.Width), (float)(yBase + layout.CenterY - numSize.Height / 2));

        // Power rails.
        g.DrawLine(RailPen, (float)leftRail, (float)top, (float)leftRail, (float)bottom);
        g.DrawLine(RailPen, (float)rightRail, (float)top, (float)rightRail, (float)bottom);

        DrawNode(g, layout, yBase);
    }

    // ------------------------------------------------------------------
    // Recursive node rendering
    // ------------------------------------------------------------------

    private void DrawNode(Graphics g, LadderLayoutNode node, double yBase)
    {
        switch (node.Node)
        {
            case InstructionNode inst:
            {
                double ix = LadderMetrics.LeftMargin + node.X;
                double iy = yBase + node.Y;
                if (ReferenceEquals(inst, _selected))
                {
                    using var sel = new SolidBrush(Color.FromArgb(70, 0, 102, 204));
                    g.FillRectangle(sel, (float)(ix - 3), (float)(iy - 3), (float)(node.Width + 6), (float)(node.Height + 6));
                }
                DrawInstruction(g, inst.Instruction, ix, iy, node.Width, node.Height);
                break;
            }
            case RungSequence:
                DrawSequence(g, node, yBase);
                break;
            case RungParallel:
                DrawParallel(g, node, yBase);
                break;
        }
    }

    /// <summary>Series chain: horizontal power-line segments between elements, stubs to both edges.</summary>
    private void DrawSequence(Graphics g, LadderLayoutNode layout, double yBase)
    {
        if (layout.Children.Count == 0) return;
        double busY = yBase + layout.CenterY;
        double left = LadderMetrics.LeftMargin + layout.X;
        double right = LadderMetrics.LeftMargin + layout.Right;

        double prev = left;
        foreach (var child in layout.Children)
        {
            double childLeft = LadderMetrics.LeftMargin + child.X;
            g.DrawLine(ConnPen, (float)prev, (float)busY, (float)childLeft, (float)busY);
            DrawNode(g, child, yBase);
            prev = LadderMetrics.LeftMargin + child.Right;
        }
        g.DrawLine(ConnPen, (float)prev, (float)busY, (float)right, (float)busY);
    }

    /// <summary>Parallel group: vertical rails joining the branches + stubs to each branch.</summary>
    private void DrawParallel(Graphics g, LadderLayoutNode layout, double yBase)
    {
        if (layout.Children.Count == 0) return;
        double leftEdge = LadderMetrics.LeftMargin + layout.X;
        double rightEdge = LadderMetrics.LeftMargin + layout.Right;
        double firstCenter = yBase + layout.Children[0].CenterY;
        double lastCenter = yBase + layout.Children[^1].CenterY;

        g.DrawLine(ConnPen, (float)leftEdge, (float)firstCenter, (float)leftEdge, (float)lastCenter);
        g.DrawLine(ConnPen, (float)rightEdge, (float)firstCenter, (float)rightEdge, (float)lastCenter);

        foreach (var branch in layout.Children)
        {
            double branchBusY = yBase + branch.CenterY;
            double branchLeft = LadderMetrics.LeftMargin + branch.X;
            double branchRight = LadderMetrics.LeftMargin + branch.Right;
            // Stub from the group's left rail into the branch, and from the branch to the right rail.
            g.DrawLine(ConnPen, (float)leftEdge, (float)branchBusY, (float)branchLeft, (float)branchBusY);
            DrawNode(g, branch, yBase);
            g.DrawLine(ConnPen, (float)branchRight, (float)branchBusY, (float)rightEdge, (float)branchBusY);
        }
    }

    // ------------------------------------------------------------------
    // Instruction symbols
    // ------------------------------------------------------------------

    private void DrawInstruction(Graphics g, InstructionInstance inst, double x, double y, double w, double h)
    {
        string mnemonic = inst.Mnemonic.Trim().ToUpperInvariant();
        double cx = x + w / 2;
        double cy = y + h / 2;

        if (LadderLayout.IsContactStyle(mnemonic))
            DrawContactSymbol(g, mnemonic, x, y, w, h);
        else
            DrawBoxSymbol(g, mnemonic, inst, x, y, w, h);

        // Operand text beneath the symbol.
        if (inst.Operands.Count > 0)
        {
            string operands = string.Join(", ", inst.Operands);
            var size = g.MeasureString(operands, OperandFont);
            double tx = Math.Max(x - 10, cx - size.Width / 2);
            g.DrawString(operands, OperandFont, TextBrush, (float)tx, (float)(y + h + 1));
        }
    }

    /// <summary>Contacts (XIC/XIO), coils (OTE/OTL/OTU) drawn as the classic ladder symbols.</summary>
    private void DrawContactSymbol(Graphics g, string mnemonic, double x, double y, double w, double h)
    {
        double cx = x + w / 2;
        double cy = y + h / 2;
        double barHalf = 6;      // half-distance between the two contact bars
        double barHeight = h * 0.62;

        switch (mnemonic)
        {
            case "XIC":
                g.DrawLine(SymbolPen, (float)x, (float)cy, (float)(cx - barHalf), (float)cy);
                g.DrawLine(SymbolPen, (float)(cx + barHalf), (float)cy, (float)(x + w), (float)cy);
                g.DrawLine(SymbolPen, (float)(cx - barHalf), (float)(cy - barHeight / 2), (float)(cx - barHalf), (float)(cy + barHeight / 2));
                g.DrawLine(SymbolPen, (float)(cx + barHalf), (float)(cy - barHeight / 2), (float)(cx + barHalf), (float)(cy + barHeight / 2));
                break;

            case "XIO":
                g.DrawLine(SymbolPen, (float)x, (float)cy, (float)(cx - barHalf), (float)cy);
                g.DrawLine(SymbolPen, (float)(cx + barHalf), (float)cy, (float)(x + w), (float)cy);
                g.DrawLine(SymbolPen, (float)(cx - barHalf), (float)(cy - barHeight / 2), (float)(cx - barHalf), (float)(cy + barHeight / 2));
                g.DrawLine(SymbolPen, (float)(cx + barHalf), (float)(cy - barHeight / 2), (float)(cx + barHalf), (float)(cy + barHeight / 2));
                // Diagonal slash through the left bar marks "normally open / examine if false".
                g.DrawLine(SymbolPen, (float)(cx - barHalf - 4), (float)(cy + barHeight / 2), (float)(cx - barHalf + 4), (float)(cy - barHeight / 2));
                break;

            case "OTE":
                DrawCoil(g, cx, cy, w, null);
                break;
            case "OTL":
                DrawCoil(g, cx, cy, w, "L");
                break;
            case "OTU":
                DrawCoil(g, cx, cy, w, "U");
                break;

            default:
                DrawBoxSymbol(g, mnemonic, new InstructionInstance { Mnemonic = mnemonic }, x, y, w, h);
                break;
        }
    }

    private void DrawCoil(Graphics g, double cx, double cy, double w, string? label)
    {
        double coilW = Math.Min(18, w * 0.5);
        double coilH = 14;
        g.DrawLine(SymbolPen, (float)(cx - w / 2), (float)cy, (float)(cx - coilW / 2), (float)cy);
        g.DrawLine(SymbolPen, (float)(cx + coilW / 2), (float)cy, (float)(cx + w / 2), (float)cy);
        g.DrawEllipse(SymbolPen, (float)(cx - coilW / 2), (float)(cy - coilH / 2), (float)coilW, (float)coilH);
        if (label != null)
        {
            var size = g.MeasureString(label, OperandFont);
            g.DrawString(label, OperandFont, TextBrush, (float)(cx - size.Width / 2), (float)(cy - size.Height / 2));
        }
    }

    /// <summary>Function / timer / counter / compare box with the mnemonic centred and operands below.</summary>
    private void DrawBoxSymbol(Graphics g, string mnemonic, InstructionInstance inst, double x, double y, double w, double h)
    {
        var rect = new RectangleF((float)x, (float)y, (float)w, (float)h);
        using var fill = new SolidBrush(Color.FromArgb(245, 245, 250));
        g.FillRectangle(fill, rect);
        g.DrawRectangle(SymbolPen, rect.X, rect.Y, rect.Width, rect.Height);

        var size = g.MeasureString(mnemonic, SymbolFont);
        g.DrawString(mnemonic, SymbolFont, TextBrush, (float)(x + w / 2 - size.Width / 2), (float)(y + h / 2 - size.Height / 2));
    }
}