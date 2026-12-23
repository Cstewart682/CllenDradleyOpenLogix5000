using OpenLogix5000.Core.Instructions;
using OpenLogix5000.Core.Model;

namespace OpenLogix5000.App.Ui;

/// <summary>
/// Edits the raw operands of a single instruction instance. Operand slot names come from the
/// instruction catalog when available; values are written back as raw text — the same raw-operand
/// model the L5K text editor uses (resolution against the tag database happens at scan/validate
/// time, so this dialog stays type-agnostic).
/// </summary>
public sealed class OperandEditDialog : Form
{
    private readonly InstructionInstance _instance;
    private readonly TextBox[] _boxes;

    public OperandEditDialog(InstructionInstance instance)
    {
        _instance = instance;
        Text = $"Edit {instance.Mnemonic} — operands";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;

        var def = InstructionTable.Find(instance.Mnemonic);
        int slotCount = Math.Max(Math.Max(def?.Operands.Count ?? 0, instance.Operands.Count), 1);

        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            Padding = new Padding(14, 12, 14, 8),
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        _boxes = new TextBox[slotCount];
        for (int i = 0; i < slotCount; i++)
        {
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            string slotName = def != null && i < def.Operands.Count ? def.Operands[i].Name : $"Operand {i + 1}";
            table.Controls.Add(new Label
            {
                Text = slotName,
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Padding = new Padding(0, 6, 0, 0),
            }, 0, i);

            var box = new TextBox
            {
                Text = i < instance.Operands.Count ? instance.Operands[i] : "",
                Dock = DockStyle.Fill,
            };
            _boxes[i] = box;
            table.Controls.Add(box, 1, i);
        }

        // Button row (spans both columns, right-aligned).
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var buttons = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            Anchor = AnchorStyles.Right,
            Margin = new Padding(0, 8, 0, 0),
        };
        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Width = 82, Height = 26 };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Width = 82, Height = 26 };
        buttons.Controls.Add(ok);
        buttons.Controls.Add(cancel);
        table.Controls.Add(buttons, 0, slotCount);
        table.SetColumnSpan(buttons, 2);

        AcceptButton = ok;
        CancelButton = cancel;
        ClientSize = new Size(400, 74 + slotCount * 32);
        Controls.Add(table);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        if (DialogResult == DialogResult.OK)
        {
            _instance.Operands.Clear();
            foreach (var box in _boxes) _instance.Operands.Add(box.Text.Trim());
            // Drop trailing empty slots so L5K serialization stays clean ("XIC(A)" not "XIC(A, )").
            while (_instance.Operands.Count > 0 && _instance.Operands[^1].Length == 0)
                _instance.Operands.RemoveAt(_instance.Operands.Count - 1);
        }
        base.OnFormClosed(e);
    }
}