using OpenLogix5000.Core.Instructions;

namespace OpenLogix5000.App.Ui;

/// <summary>
/// Studio 5000-style instruction palette: the instruction catalog grouped by category in a tree.
/// Instructions can be dragged onto the ladder canvas (carried as
/// <see cref="LadderCanvasControl.InstructionDragFormat"/>) or double-clicked to have the host
/// insert them at the current position. Modeless; the editor owns its lifetime.
/// </summary>
public sealed class InstructionPaletteForm : Form
{
    /// <summary>Raised when an instruction leaf is double-clicked; carries the mnemonic.</summary>
    public event Action<string>? InstructionPicked;

    private readonly TreeView _tree = new()
    {
        Dock = DockStyle.Fill,
        ShowLines = true,
        HideSelection = false,
    };

    private string? _pressMnemonic;
    private Point _pressPoint;

    public InstructionPaletteForm()
    {
        Text = "Instruction Palette";
        ClientSize = new Size(260, 540);
        MinimumSize = new Size(180, 240);
        StartPosition = FormStartPosition.Manual;

        var byCategory = InstructionTable.All
            .GroupBy(d => d.Category)
            .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase);
        foreach (var cat in byCategory)
        {
            var catNode = new TreeNode(cat.Key);
            foreach (var def in cat.OrderBy(d => d.Mnemonic, StringComparer.OrdinalIgnoreCase))
                catNode.Nodes.Add(new TreeNode($"{def.Mnemonic} — {def.DisplayName}") { Tag = def.Mnemonic });
            _tree.Nodes.Add(catNode);
        }
        _tree.ExpandAll();

        _tree.MouseDown += OnTreeMouseDown;
        _tree.MouseMove += OnTreeMouseMove;
        _tree.NodeMouseDoubleClick += (_, e) =>
        {
            if (e.Node.Tag is string mnemonic) InstructionPicked?.Invoke(mnemonic);
        };

        Controls.Add(_tree);
    }

    private void OnTreeMouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            _pressMnemonic = _tree.GetNodeAt(e.Location)?.Tag as string;
            _pressPoint = e.Location;
        }
        else
        {
            _pressMnemonic = null;
        }
    }

    private void OnTreeMouseMove(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left || _pressMnemonic == null) return;
        if (Math.Abs(e.X - _pressPoint.X) + Math.Abs(e.Y - _pressPoint.Y) <= 4) return;   // below drag threshold

        string mnemonic = _pressMnemonic;
        _pressMnemonic = null;   // one drag per press
        if (_tree.GetNodeAt(e.Location) is { } node) _tree.SelectedNode = node;

        DoDragDrop(new DataObject(LadderCanvasControl.InstructionDragFormat, mnemonic), DragDropEffects.Copy);
    }
}