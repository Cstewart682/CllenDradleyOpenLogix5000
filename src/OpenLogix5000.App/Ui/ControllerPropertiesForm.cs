using OpenLogix5000.Core.Model;

namespace OpenLogix5000.App.Ui;

/// <summary>
/// Studio 5000's controller/project Properties window: edits the controller object (identity,
/// firmware revision, chassis/slot, keyswitch emulation, Ethernet address, safety flag) and the
/// project metadata (name, description, author, revision, notes). Applied changes mutate the live
/// model, mark the project dirty and raise ProjectChanged so open views refresh.
/// </summary>
public sealed class ControllerPropertiesForm : Form
{
    private static ControllerPropertiesForm? _instance;

    /// <summary>Resolved live so File > New/Open (which swaps the project) never leaves a stale target.</summary>
    private Controller Ctrl => ProjectSession.Current.Project!.Controller;
    private readonly TextBox _name = new() { Width = 260 };
    private readonly TextBox _catalog = new() { Width = 160 };
    private readonly TextBox _description = new() { Width = 420 };
    private readonly NumericUpDown _major = new() { Minimum = 0, Maximum = 255, Width = 70 };
    private readonly NumericUpDown _minor = new() { Minimum = 0, Maximum = 255, Width = 70 };
    private readonly NumericUpDown _slot = new() { Minimum = 0, Maximum = 30, Width = 70 };
    private readonly NumericUpDown _chassis = new() { Minimum = 0, Maximum = 30, Width = 70 };
    private readonly ComboBox _keyswitch = new() { Width = 140, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox _ethAddress = new() { Width = 160 };
    private readonly TextBox _ethMask = new() { Width = 160 };
    private readonly CheckBox _safety = new() { AutoSize = true, Text = "Safety (GuardLogix) controller" };
    private readonly TextBox _projName = new() { Width = 260 };
    private readonly TextBox _projDesc = new() { Width = 420 };
    private readonly TextBox _author = new() { Width = 260 };
    private readonly TextBox _revision = new() { Width = 100 };
    private readonly TextBox _notes = new() { Width = 420, Multiline = true, Height = 64, ScrollBars = ScrollBars.Vertical };

    public static void ShowFor(MainForm main)
    {
        if (ProjectSession.Current.Project == null) return; // nothing to edit before a project exists
        if (_instance == null || _instance.IsDisposed)
        {
            _instance = new ControllerPropertiesForm { MdiParent = main };
            _instance.Show();
        }
        _instance.Activate();
        _instance.LoadFromModel();
    }

    private ControllerPropertiesForm()
    {
        Text = "Controller Properties";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(560, 560);
        StartPosition = FormStartPosition.CenterParent;

        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            Padding = new Padding(14, 10, 14, 6),
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        int row = 0;
        void AddRow(string label, Control control)
        {
            table.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Padding = new Padding(0, 6, 8, 0) }, 0, row);
            control.Anchor = AnchorStyles.Left;
            table.Controls.Add(control, 1, row);
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            row++;
        }

        AddRow("Controller name:", _name);
        AddRow("Catalog number:", _catalog);
        AddRow("Description:", _description);
        var revPanel = new FlowLayoutPanel { AutoSize = true };
        revPanel.Controls.Add(_major);
        revPanel.Controls.Add(new Label { Text = ".", AutoSize = true, Padding = new Padding(4, 6, 4, 0) });
        revPanel.Controls.Add(_minor);
        AddRow("Firmware revision:", revPanel);
        AddRow("Chassis slot:", _slot);
        AddRow("Chassis size (slots):", _chassis);
        _keyswitch.Items.AddRange(new object[] { "Auto (follow physical key)", "Program", "Run" });
        AddRow("Keyswitch emulation:", _keyswitch);
        AddRow("Ethernet address:", _ethAddress);
        AddRow("Subnet mask:", _ethMask);
        AddRow("", _safety);
        AddRow("—  Project  —", new Label());
        AddRow("Project name:", _projName);
        AddRow("Project description:", _projDesc);
        AddRow("Author:", _author);
        AddRow("Revision:", _revision);

        var notesLabel = new Label { Text = "Notes:", AutoSize = true, Anchor = AnchorStyles.Left, Padding = new Padding(0, 6, 8, 0) };
        table.Controls.Add(notesLabel, 0, row);
        table.Controls.Add(_notes, 1, row);
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        row++;

        var buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Anchor = AnchorStyles.Right, Margin = new Padding(0, 10, 0, 0) };
        var ok = new Button { Text = "OK", Width = 84, Height = 26 };
        var cancel = new Button { Text = "Cancel", Width = 84, Height = 26, DialogResult = DialogResult.Cancel };
        ok.Click += (_, _) => ApplyAndClose();
        buttons.Controls.Add(ok);
        buttons.Controls.Add(cancel);
        table.Controls.Add(buttons, 1, row);
        table.SetColumnSpan(buttons, 1);

        Controls.Add(table);
        AcceptButton = ok;
        CancelButton = cancel;
    }

    private void LoadFromModel()
    {
        _name.Text = Ctrl.Name;
        _catalog.Text = Ctrl.CatalogNumber;
        _description.Text = Ctrl.Description;
        _major.Value = Math.Clamp(Ctrl.MajorRevision, 0, 255);
        _minor.Value = Math.Clamp(Ctrl.MinorRevision, 0, 255);
        _slot.Value = Math.Clamp(Ctrl.Slot, 0, 30);
        _chassis.Value = Math.Clamp(Ctrl.ChassisSize, 0, 30);
        _keyswitch.SelectedIndex = Ctrl.Keyswitch switch
        {
            KeyswitchEmulation.Program => 1,
            KeyswitchEmulation.Run => 2,
            _ => 0,
        };
        _ethAddress.Text = Ctrl.EthernetAddress;
        _ethMask.Text = Ctrl.EthernetSubnetMask;
        _safety.Checked = Ctrl.IsSafety;
        _projName.Text = Ctrl.Info.Name;
        _projDesc.Text = Ctrl.Info.Description;
        _author.Text = Ctrl.Info.Author;
        _revision.Text = Ctrl.Info.Revision;
        _notes.Text = Ctrl.Info.Notes ?? "";
    }

    private void ApplyAndClose()
    {
        if (_name.Text.Trim().Length == 0)
        {
            MessageBox.Show(this, "Controller name cannot be empty.", "Properties",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        Ctrl.Name = _name.Text.Trim();
        Ctrl.CatalogNumber = _catalog.Text.Trim();
        Ctrl.Description = _description.Text.Trim();
        Ctrl.MajorRevision = (int)_major.Value;
        Ctrl.MinorRevision = (int)_minor.Value;
        Ctrl.Slot = (int)_slot.Value;
        Ctrl.ChassisSize = (int)_chassis.Value;
        Ctrl.Keyswitch = _keyswitch.SelectedIndex switch
        {
            1 => KeyswitchEmulation.Program,
            2 => KeyswitchEmulation.Run,
            _ => KeyswitchEmulation.Auto,
        };
        Ctrl.EthernetAddress = _ethAddress.Text.Trim();
        Ctrl.EthernetSubnetMask = _ethMask.Text.Trim();
        Ctrl.IsSafety = _safety.Checked;

        Ctrl.Info.Name = _projName.Text.Trim();
        Ctrl.Info.Description = _projDesc.Text.Trim();
        Ctrl.Info.Author = _author.Text.Trim();
        Ctrl.Info.Revision = _revision.Text.Trim();
        Ctrl.Info.Notes = _notes.Text.Trim();
        Ctrl.Info.Modified = DateTime.Now;

        ProjectSession.Current.IsDirty = true;
        ProjectSession.Current.NotifyChanged();
        Close();
    }
}