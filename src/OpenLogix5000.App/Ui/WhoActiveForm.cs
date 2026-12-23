using OpenLogix5000.Core.Comm;

namespace OpenLogix5000.App.Ui;

/// <summary>
/// Who-Active style discovery: sends the EtherNet/IP ListIdentity datagram (UDP 44818) to a
/// broadcast address or a comma-separated list of hosts, lists the responders, and returns the
/// selected address for Go-Online-Ethernet.
/// </summary>
public sealed class WhoActiveForm : Form
{
    private readonly TextBox _address = new() { Left = 12, Top = 12, Width = 300, Text = "255.255.255.255" };
    private readonly NumericUpDown _port = new() { Left = 322, Top = 10, Width = 80, Minimum = 1, Maximum = 65535, Value = CipConstants.EipPort };
    private readonly ListView _list = new()
    {
        View = View.Details,
        FullRowSelect = true,
        HideSelection = false,
        Left = 12, Top = 44, Width = 640, Height = 220,
    };
    private readonly Label _status = new() { Left = 12, Top = 270, AutoSize = true, Text = "Enter a broadcast address (255.255.255.255) or comma-separated hosts, then Browse." };

    public string? SelectedAddress { get; private set; }

    public WhoActiveForm()
    {
        Text = "Who Active — EtherNet/IP Discovery";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(664, 330);

        _list.Columns.Add("Address", 130);
        _list.Columns.Add("Vendor", 70);
        _list.Columns.Add("Type", 55);
        _list.Columns.Add("Code", 55);
        _list.Columns.Add("Rev", 60);
        _list.Columns.Add("Serial", 90);
        _list.Columns.Add("Product Name", 180);

        var browse = new Button { Text = "Browse", Left = 412, Top = 10, Width = 80 };
        browse.Click += (_, _) => Browse();
        var ok = new Button { Text = "Go Online", Left = 496, Top = 292, Width = 80, DialogResult = DialogResult.OK, Enabled = false };
        var cancel = new Button { Text = "Cancel", Left = 580, Top = 292, Width = 72, DialogResult = DialogResult.Cancel };
        ok.Click += (_, _) =>
        {
            if (_list.SelectedItems.Count > 0)
                SelectedAddress = _list.SelectedItems[0].SubItems[0].Text;
        };
        _list.ItemSelectionChanged += (_, e) => ok.Enabled = e.IsSelected;

        Controls.Add(new Label { Text = "Address:", Left = 12, Top = 15, AutoSize = true });
        // Move the address box right of its label.
        _address.Left = 70;
        _address.Width = 240;
        _port.Left = 320;
        Controls.Add(_address);
        Controls.Add(_port);
        Controls.Add(browse);
        Controls.Add(_list);
        Controls.Add(_status);
        Controls.Add(ok);
        Controls.Add(cancel);
        AcceptButton = null;
        CancelButton = cancel;
    }

    private async void Browse()
    {
        var targets = _address.Text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (targets.Length == 0) return;
        int port = (int)_port.Value;

        _list.Items.Clear();
        _status.Text = "Browsing...";
        SetBrowseEnabled(false);

        var found = await Task.Run(() =>
        {
            var results = new List<(string Address, IdentityInfo Info)>();
            foreach (var target in targets)
            {
                var info = CipClient.ListIdentity(target, port, 1200);
                if (info != null) results.Add((target, info));
            }
            return results;
        });

        SetBrowseEnabled(true);
        if (found.Count == 0)
        {
            _status.Text = "No devices answered.";
            return;
        }
        _list.BeginUpdate();
        foreach (var (address, info) in found)
        {
            var item = new ListViewItem(address);
            item.SubItems.Add($"0x{info.VendorId:X4}");
            item.SubItems.Add(info.ProductType.ToString());
            item.SubItems.Add(info.ProductCode.ToString());
            item.SubItems.Add($"{info.MajorRev}.{info.MinorRev}");
            item.SubItems.Add(info.SerialNumber.ToString());
            item.SubItems.Add($"{info.ProductName} [{info.StateText}]");
            _list.Items.Add(item);
        }
        _list.EndUpdate();
        _status.Text = $"{found.Count} device(s) found. Select one and click Go Online.";
    }

    private void SetBrowseEnabled(bool enabled)
    {
        foreach (var c in Controls.OfType<Button>())
            if (c.Text == "Browse") c.Enabled = enabled;
    }
}