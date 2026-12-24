using OpenLogix5000.Core.Instructions;
using OpenLogix5000.Core.Model;
using ProgramType = OpenLogix5000.Core.Model.Program;

namespace OpenLogix5000.App.Ui;

/// <summary>
/// Graphical FBD (Function Block Diagram) editor — the Studio 5000 FBD-editor equivalent over the
/// Update-67 FBD data model + execution substrate. Renders the diagram the way Logix Designer draws it:
/// blocks as instruction boxes at their (X,Y) with mnemonic + operand text, and wires as connectors from
/// a source block's output to a target block's input. Edits (add/remove block, add/remove wire, edit
/// mnemonic/operands/position) mutate the shared <see cref="FbdContent"/> and mark the project dirty +
/// raise ProjectChanged so open views refresh.
///
/// The diagram evaluates blocks in list order with wire power flow (the execution substrate's model);
/// the full pin-level wiring + feedback wires of a production FBD are a later increment (flagged in
/// HARDWARE_PENDING). Blocks are added from the instruction catalog; operands are edited as a comma list.
/// </summary>
public sealed class FbdEditorForm : Form
{
    private static readonly Dictionary<Routine, FbdEditorForm> _open = new();

    private readonly ProgramType _program;
    private readonly Routine _routine;
    private readonly FbdContent _fbd;

    private readonly Panel _canvas = new()
    {
        Dock = DockStyle.Fill,
        AutoScroll = true,
        BackColor = Color.White,
    };
    private readonly ListBox _elements = new() { Dock = DockStyle.Fill, IntegralHeight = false };
    private readonly PropertyGrid _props = new() { Dock = DockStyle.Fill, PropertySort = PropertySort.Alphabetical };
    private readonly Label _status = new() { Dock = DockStyle.Bottom, AutoSize = false, Height = 22, Text = "" };

    // Hit-test regions for click-to-select.
    private readonly List<(Rectangle Box, int BlockIndex)> _blockHits = new();
    private int _selectedBlock = -1, _selectedWire = -1;
    // Wire-drawing interaction: first click picks the source block, second picks the target.
    private int _wireSource = -1;

    public static void ShowFor(MainForm main, ProgramType program, Routine routine)
    {
        if (_open.TryGetValue(routine, out var existing) && !existing.IsDisposed)
        {
            existing.Activate();
            return;
        }
        if (routine.Fbd == null) routine.Fbd = new FbdContent(); // ensure a diagram exists to edit
        var form = new FbdEditorForm(program, routine) { MdiParent = main };
        _open[routine] = form;
        form.FormClosed += (_, _) => _open.Remove(routine);
        form.Show();
        form.Activate();
    }

    private FbdEditorForm(ProgramType program, Routine routine)
    {
        _program = program;
        _routine = routine;
        _fbd = routine.Fbd!;

        Text = $"{routine.Name} — {program.Name}  [FBD]";
        ClientSize = new Size(980, 620);
        MinimumSize = new Size(640, 420);

        var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Vertical, SplitterDistance = 240 };
        _elements.SelectedIndexChanged += (_, _) => ShowSelectedProps();
        split.Panel1.Controls.Add(_elements);

        var rightSplit = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, SplitterDistance = 360 };
        _canvas.Paint += OnCanvasPaint;
        _canvas.MouseClick += OnCanvasClick;
        rightSplit.Panel1.Controls.Add(_canvas);
        rightSplit.Panel2.Controls.Add(_props);
        split.Panel2.Controls.Add(rightSplit);

        var bar = new ToolStrip { Dock = DockStyle.Top, GripStyle = ToolStripGripStyle.Hidden };
        bar.Items.Add(new ToolStripButton("Add Block…", null, (_, _) => AddBlock()) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        bar.Items.Add(new ToolStripButton("Draw Wire", null, (_, _) => BeginWire()) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        bar.Items.Add(new ToolStripButton("Delete Selected", null, (_, _) => DeleteSelected()) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        bar.Items.Add(new ToolStripSeparator());
        bar.Items.Add(new ToolStripButton("Refresh", null, (_, _) => { RebuildList(); RebuildCanvas(); }) { DisplayStyle = ToolStripItemDisplayStyle.Text });

        Controls.Add(split);
        Controls.Add(bar);
        Controls.Add(_status);

        RebuildList();
        RebuildCanvas();
        UpdateStatus();
    }

    // ---------- element list + property grid ----------

    private sealed class BlockItem
    {
        public int Index { get; init; }
        public FbdBlock? Block { get; init; }
        public FbdWire? Wire { get; init; }
        public override string ToString() =>
            Block != null ? $"Block {Block.Id}: {Block.Mnemonic}({string.Join(", ", Block.Operands)})"
                          : $"Wire: {Wire!.FromId} → {Wire.ToId}";
    }

    private void RebuildList()
    {
        _elements.BeginUpdate();
        _elements.Items.Clear();
        for (int i = 0; i < _fbd.Blocks.Count; i++)
            _elements.Items.Add(new BlockItem { Index = i, Block = _fbd.Blocks[i] });
        for (int i = 0; i < _fbd.Wires.Count; i++)
            _elements.Items.Add(new BlockItem { Index = i, Wire = _fbd.Wires[i] });
        _elements.EndUpdate();
        if (_elements.Items.Count > 0) _elements.SelectedIndex = 0;
    }

    private void ShowSelectedProps()
    {
        _props.SelectedObject = null;
        if (_elements.SelectedItem is not BlockItem item) return;
        if (item.Block != null)
        {
            _selectedBlock = item.Index; _selectedWire = -1;
            _props.SelectedObject = new BlockProxy(item.Block);
        }
        else if (item.Wire != null)
        {
            _selectedWire = item.Index; _selectedBlock = -1;
            _props.SelectedObject = new WireProxy(item.Wire);
        }
        RebuildCanvas();
    }

    private sealed class BlockProxy
    {
        private readonly FbdBlock _b;
        public BlockProxy(FbdBlock b) => _b = b;
        [System.ComponentModel.Category("FBD"), System.ComponentModel.DisplayName("Mnemonic")]
        public string Mnemonic { get => _b.Mnemonic; set { _b.Mnemonic = value; Edited(); } }
        [System.ComponentModel.Category("FBD"), System.ComponentModel.DisplayName("Operands (comma-separated)")]
        public string Operands { get => string.Join(", ", _b.Operands); set { _b.Operands.Clear(); foreach (var o in value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)) _b.Operands.Add(o); Edited(); } }
        [System.ComponentModel.Category("FBD"), System.ComponentModel.DisplayName("X")]
        public int X { get => _b.X; set { _b.X = value; Edited(); } }
        [System.ComponentModel.Category("FBD"), System.ComponentModel.DisplayName("Y")]
        public int Y { get => _b.Y; set { _b.Y = value; Edited(); } }
        private static void Edited() { ProjectSession.Current.BeginEdit(); ProjectSession.Current.IsDirty = true; }
    }

    private sealed class WireProxy
    {
        private readonly FbdWire _w;
        public WireProxy(FbdWire w) => _w = w;
        [System.ComponentModel.Category("FBD"), System.ComponentModel.DisplayName("From block id")]
        public int FromId { get => _w.FromId; set { _w.FromId = value; Edited(); } }
        [System.ComponentModel.Category("FBD"), System.ComponentModel.DisplayName("From pin (output pin label, '' = default)")]
        public string FromParam { get => _w.FromParam; set { _w.FromParam = value; Edited(); } }
        [System.ComponentModel.Category("FBD"), System.ComponentModel.DisplayName("To block id")]
        public int ToId { get => _w.ToId; set { _w.ToId = value; Edited(); } }
        [System.ComponentModel.Category("FBD"), System.ComponentModel.DisplayName("To pin (input pin label, '' = power)")]
        public string ToParam { get => _w.ToParam; set { _w.ToParam = value; Edited(); } }
        private static void Edited() { ProjectSession.Current.BeginEdit(); ProjectSession.Current.IsDirty = true; }
    }

    // ---------- canvas ----------

    private const int BlockW = 120, BlockH = 48;

    private void RebuildCanvas()
    {
        _blockHits.Clear();
        int maxWidth = 400, maxHeight = 300;
        foreach (var block in _fbd.Blocks)
        {
            maxWidth = Math.Max(maxWidth, block.X + BlockW + 40);
            maxHeight = Math.Max(maxHeight, block.Y + BlockH + 40);
        }
        _canvas.AutoScrollMinSize = new Size(maxWidth, maxHeight);
        _canvas.Invalidate();
    }

    private void OnCanvasPaint(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

        // Wires first (under the blocks).
        foreach (var wire in _fbd.Wires)
        {
            var from = _fbd.Blocks.FirstOrDefault(b => b.Id == wire.FromId);
            var to = _fbd.Blocks.FirstOrDefault(b => b.Id == wire.ToId);
            if (from == null || to == null) continue;
            var p1 = new PointF(from.X + BlockW, from.Y + BlockH / 2f);
            var p2 = new PointF(to.X, to.Y + BlockH / 2f);
            using var pen = new Pen(Color.FromArgb(60, 60, 60), 1.6F);
            g.DrawLine(pen, p1, p2);
        }

        // Blocks.
        for (int i = 0; i < _fbd.Blocks.Count; i++)
        {
            var block = _fbd.Blocks[i];
            var rect = new Rectangle(block.X, block.Y, BlockW, BlockH);
            _blockHits.Add((rect, i));
            bool sel = _selectedBlock == i;
            using var fill = new SolidBrush(sel ? Color.FromArgb(220, 235, 255) : Color.White);
            g.FillRectangle(fill, rect);
            using var pen = new Pen(sel ? Color.RoyalBlue : Color.Black, sel ? 2F : 1.4F);
            g.DrawRectangle(pen, rect);
            using var tb = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            var label = block.Operands.Count == 0 ? block.Mnemonic : $"{block.Mnemonic}\n({string.Join(", ", block.Operands)})";
            g.DrawString(label, SystemFonts.DefaultFont, Brushes.Black, rect, tb);
        }
    }

    private void OnCanvasClick(object? sender, MouseEventArgs e)
    {
        for (int i = 0; i < _blockHits.Count; i++)
            if (_blockHits[i].Box.Contains(e.Location))
            {
                if (_wireSource >= 0 && _wireSource != i)
                {
                    // Second click of a wire draw: connect source -> this block.
                    AddWire(_fbd.Blocks[_wireSource].Id, _fbd.Blocks[i].Id);
                    _wireSource = -1;
                    return;
                }
                SelectBlock(_blockHits[i].BlockIndex);
                return;
            }
    }

    private void SelectBlock(int index)
    {
        _selectedBlock = index; _selectedWire = -1;
        for (int i = 0; i < _elements.Items.Count; i++)
            if (_elements.Items[i] is BlockItem { Block: not null, Index: var bi } && bi == index) { _elements.SelectedIndex = i; return; }
        RebuildCanvas();
    }

    // ---------- edits ----------

    private void AddBlock()
    {
        using var dlg = new ToolStripInputPrompt("Add FBD block", "Instruction mnemonic (e.g. XIC, OTE, TON, ADD):", "XIC");
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        var mnemonic = dlg.Value.Trim();
        if (mnemonic.Length == 0) return;

        ProjectSession.Current.BeginEdit();
        int id = _fbd.Blocks.Count == 0 ? 1 : _fbd.Blocks.Max(b => b.Id) + 1;
        var block = new FbdBlock { Id = id, Mnemonic = mnemonic, X = 40 + (_fbd.Blocks.Count % 5) * 150, Y = 40 + (_fbd.Blocks.Count / 5) * 90 };
        _fbd.Blocks.Add(block);
        ProjectSession.Current.IsDirty = true;
        ProjectSession.Current.NotifyChanged();
        RebuildList(); RebuildCanvas(); UpdateStatus();
    }

    private void BeginWire()
    {
        if (_selectedBlock < 0 || _selectedBlock >= _fbd.Blocks.Count)
        {
            _status.Text = "Select a source block first, then click Draw Wire and click the target block.";
            return;
        }
        _wireSource = _fbd.Blocks[_selectedBlock].Id;
        _status.Text = $"Wire from block {_wireSource}: click the target block (or press Delete to cancel).";
    }

    private void AddWire(int fromId, int toId)
    {
        ProjectSession.Current.BeginEdit();
        _fbd.Wires.Add(new FbdWire { FromId = fromId, ToId = toId });
        ProjectSession.Current.IsDirty = true;
        ProjectSession.Current.NotifyChanged();
        RebuildList(); RebuildCanvas(); UpdateStatus();
        _status.Text = $"Wire {fromId} → {toId} added.";
    }

    private void DeleteSelected()
    {
        if (_selectedBlock >= 0 && _selectedBlock < _fbd.Blocks.Count)
        {
            ProjectSession.Current.BeginEdit();
            var id = _fbd.Blocks[_selectedBlock].Id;
            _fbd.Blocks.RemoveAt(_selectedBlock);
            _fbd.Wires.RemoveAll(w => w.FromId == id || w.ToId == id); // drop attached wires
            _selectedBlock = -1;
        }
        else if (_selectedWire >= 0 && _selectedWire < _fbd.Wires.Count)
        {
            ProjectSession.Current.BeginEdit();
            _fbd.Wires.RemoveAt(_selectedWire);
            _selectedWire = -1;
        }
        else { _wireSource = -1; return; }
        ProjectSession.Current.IsDirty = true;
        ProjectSession.Current.NotifyChanged();
        RebuildList(); RebuildCanvas(); UpdateStatus();
    }

    private void UpdateStatus()
    {
        _status.Text = $"{_fbd.Blocks.Count} block(s), {_fbd.Wires.Count} wire(s). Blocks evaluate in list order with wire power flow.";
    }
}