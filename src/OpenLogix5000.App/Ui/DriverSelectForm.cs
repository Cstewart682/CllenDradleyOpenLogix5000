using OpenLogix5000.Core.Comm;

namespace OpenLogix5000.App.Ui;

/// <summary>
/// Update 71: unified driver-selection dialog — the RSLinx / Studio "choose your driver" surface.
/// Lists every driver family from <see cref="DriverRegistry"/> with an honest capability + hardware
/// -verification flag, and returns the chosen kind. The caller then opens that driver's config
/// dialog and connects.
/// </summary>
public sealed class DriverSelectForm : Form
{
    private readonly ListView _list = new()
    {
        Left = 12, Top = 12, Width = 640, Height = 240,
        View = View.Details, FullRowSelect = true, HideSelection = false, MultiSelect = false,
    };
    private readonly Label _detail = new() { Left = 12, Top = 260, Width = 640, Height = 54 };

    public DriverKind SelectedKind { get; private set; } = DriverKind.EtherNetIp;

    public DriverSelectForm()
    {
        Text = "Go Online — Select Driver";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(664, 350);

        _list.Columns.Add("Driver", 150);
        _list.Columns.Add("Tag DB", 60);
        _list.Columns.Add("Logic Xfer", 80);
        _list.Columns.Add("Hardware", 200);
        _list.Columns.Add("Wire Verified", 100);
        foreach (var d in DriverRegistry.Drivers)
        {
            var item = new ListViewItem(d.DisplayName);
            item.SubItems.Add(d.SupportsTagDatabase ? "yes" : "—");
            item.SubItems.Add(d.SupportsLogicTransfer ? "yes" : "—");
            item.SubItems.Add(d.HardwarePathImplemented
                ? (d.RequiresHardware ? "required" : "optional")
                : "not implemented (sim only)");
            item.SubItems.Add(d.HardwareVerified ? "yes" : "NO");
            item.Tag = d;
            _list.Items.Add(item);
        }

        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Left = 480, Top = 318, Width = 84 };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Left = 572, Top = 318, Width = 84 };
        AcceptButton = ok;
        CancelButton = cancel;

        _list.SelectedIndexChanged += (_, _) => ShowDetail();
        Controls.AddRange(new Control[] { _list, _detail, ok, cancel });
        if (_list.Items.Count > 0) { _list.Items[0].Selected = true; ShowDetail(); }
    }

    private void ShowDetail()
    {
        if (_list.SelectedItems.Count == 0) { _detail.Text = ""; return; }
        var d = (DriverDescriptor)_list.SelectedItems[0].Tag!;
        SelectedKind = d.Kind;
        _detail.Text = $"{d.Description}\r\n" +
            (d.HardwareVerified
                ? "Wire format verified against hardware."
                : "Wire format NOT hardware-verified — see docs\\HARDWARE_PENDING.md. Real-hardware path " +
                  (d.HardwarePathImplemented ? "available." : "not implemented; simulated endpoint only."));
    }
}

/// <summary>Virtual/emulate driver config: pick a controller model + name + scan rate.</summary>
public sealed class VirtualDriverForm : Form
{
    private readonly ComboBox _model = new() { Left = 150, Top = 12, Width = 220, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox _name = new() { Left = 150, Top = 44, Width = 220, Text = "VirtualController" };
    private readonly NumericUpDown _scan = new() { Left = 150, Top = 76, Width = 80, Minimum = 1, Maximum = 1000, Value = 10 };
    private readonly CheckBox _run = new() { Left = 150, Top = 108, Width = 220, Text = "Start in RUN", Checked = true };

    public VirtualDriverConfig Config { get; private set; } = null!;

    public VirtualDriverForm()
    {
        Text = "Virtual / Emulate Driver";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false; MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(400, 170);

        foreach (var m in VirtualControllerModels.All) _model.Items.Add($"{m.CatalogNumber}  ({m.Family})");
        _model.SelectedIndex = 0;

        Controls.Add(new Label { Text = "Controller model:", Left = 12, Top = 14, AutoSize = true });
        Controls.Add(_model);
        Controls.Add(new Label { Text = "Controller name:", Left = 12, Top = 46, AutoSize = true });
        Controls.Add(_name);
        Controls.Add(new Label { Text = "Scan slice (ms):", Left = 12, Top = 78, AutoSize = true });
        Controls.Add(_scan);
        Controls.Add(_run);
        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Left = 212, Top = 138, Width = 84 };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Left = 304, Top = 138, Width = 84 };
        AcceptButton = ok; CancelButton = cancel;
        Controls.AddRange(new Control[] { ok, cancel });
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (DialogResult == DialogResult.OK)
        {
            var model = VirtualControllerModels.All[Math.Max(0, _model.SelectedIndex)];
            Config = new VirtualDriverConfig
            {
                CatalogNumber = model.CatalogNumber,
                ControllerName = string.IsNullOrWhiteSpace(_name.Text) ? "VirtualController" : _name.Text.Trim(),
                ScanSliceMs = (int)_scan.Value,
                StartInRun = _run.Checked,
            };
        }
    }
}

/// <summary>ControlNet driver config: network number + node.</summary>
public sealed class ControlNetForm : Form
{
    private readonly NumericUpDown _net = new() { Left = 150, Top = 12, Width = 80, Minimum = 0, Maximum = 99, Value = 1 };
    private readonly NumericUpDown _node = new() { Left = 150, Top = 44, Width = 80, Minimum = 0, Maximum = 99, Value = 1 };

    public ControlNetConfig Config { get; private set; } = null!;

    public ControlNetForm()
    {
        Text = "ControlNet Driver";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false; MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(400, 150);

        Controls.Add(new Label { Text = "Network number:", Left = 12, Top = 14, AutoSize = true });
        Controls.Add(_net);
        Controls.Add(new Label { Text = "Node address:", Left = 12, Top = 46, AutoSize = true });
        Controls.Add(_node);
        Controls.Add(new Label
        {
            Left = 12, Top = 76, Width = 376, Height = 32,
            Text = "Connects to the simulated ControlNet endpoint. The real-hardware path is not yet " +
                   "wire-verified (HARDWARE_PENDING #28).",
        });
        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Left = 212, Top = 112, Width = 84 };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Left = 304, Top = 112, Width = 84 };
        AcceptButton = ok; CancelButton = cancel;
        Controls.AddRange(new Control[] { ok, cancel });
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (DialogResult == DialogResult.OK)
            Config = new ControlNetConfig { NetworkNumber = (int)_net.Value, Node = (int)_node.Value };
    }
}

/// <summary>DeviceNet driver config: MAC ID + baud rate.</summary>
public sealed class DeviceNetForm : Form
{
    private readonly NumericUpDown _mac = new() { Left = 150, Top = 12, Width = 80, Minimum = 0, Maximum = 63, Value = 1 };
    private readonly ComboBox _baud = new() { Left = 150, Top = 44, Width = 120, DropDownStyle = ComboBoxStyle.DropDownList };

    public DeviceNetConfig Config { get; private set; } = null!;

    public DeviceNetForm()
    {
        Text = "DeviceNet Driver";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false; MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(400, 150);

        _baud.Items.AddRange(new object[] { "125k", "250k", "500k" });
        _baud.SelectedIndex = 1;

        Controls.Add(new Label { Text = "MAC ID:", Left = 12, Top = 14, AutoSize = true });
        Controls.Add(_mac);
        Controls.Add(new Label { Text = "Baud rate:", Left = 12, Top = 46, AutoSize = true });
        Controls.Add(_baud);
        Controls.Add(new Label
        {
            Left = 12, Top = 76, Width = 376, Height = 32,
            Text = "Connects to the simulated DeviceNet endpoint. The real-hardware path is not yet " +
                   "wire-verified (HARDWARE_PENDING #29).",
        });
        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Left = 212, Top = 112, Width = 84 };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Left = 304, Top = 112, Width = 84 };
        AcceptButton = ok; CancelButton = cancel;
        Controls.AddRange(new Control[] { ok, cancel });
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (DialogResult == DialogResult.OK)
            Config = new DeviceNetConfig
            {
                MacId = (int)_mac.Value,
                Baud = _baud.SelectedIndex switch { 0 => DeviceNetConfig.Baud125k, 2 => DeviceNetConfig.Baud500k, _ => DeviceNetConfig.Baud250k },
            };
    }
}

/// <summary>Remote-adapter driver config: adapter host + target slot.</summary>
public sealed class RemoteAdapterForm : Form
{
    private readonly TextBox _host = new() { Left = 150, Top = 12, Width = 220, Text = "192.168.1.20" };
    private readonly NumericUpDown _slot = new() { Left = 150, Top = 44, Width = 80, Minimum = 0, Maximum = 32, Value = 1 };

    public RemoteAdapterConfig Config { get; private set; } = null!;

    public RemoteAdapterForm()
    {
        Text = "Remote Adapter Driver";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false; MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(400, 150);

        Controls.Add(new Label { Text = "Adapter host/IP:", Left = 12, Top = 14, AutoSize = true });
        Controls.Add(_host);
        Controls.Add(new Label { Text = "Target slot:", Left = 12, Top = 46, AutoSize = true });
        Controls.Add(_slot);
        Controls.Add(new Label
        {
            Left = 12, Top = 76, Width = 376, Height = 32,
            Text = "Connects a CIP client to the adapter and records the chassis topology. Chassis " +
                   "enumeration over real hardware is flagged (HARDWARE_PENDING #30).",
        });
        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Left = 212, Top = 112, Width = 84 };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Left = 304, Top = 112, Width = 84 };
        AcceptButton = ok; CancelButton = cancel;
        Controls.AddRange(new Control[] { ok, cancel });
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (DialogResult == DialogResult.OK && !string.IsNullOrWhiteSpace(_host.Text))
            Config = new RemoteAdapterConfig { AdapterHost = _host.Text.Trim(), TargetSlot = (int)_slot.Value };
    }
}