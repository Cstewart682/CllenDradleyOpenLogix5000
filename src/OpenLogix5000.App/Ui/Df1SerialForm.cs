using System.IO.Ports;
using OpenLogix5000.Core.Comm;

namespace OpenLogix5000.App.Ui;

/// <summary>
/// DF1 serial driver configuration — mirrors the RSLinx "Configure an RS-232 DF1 driver"
/// surface: port, baud, parity, stop bits, error checking (BCC/CRC), node address, duplex,
/// retry budget and response timeout.
/// </summary>
public sealed class Df1SerialForm : Form
{
    private readonly ComboBox _port = new() { Left = 130, Top = 12, Width = 140, DropDownStyle = ComboBoxStyle.DropDown };
    private readonly ComboBox _baud = new() { Left = 130, Top = 44, Width = 140, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _parity = new() { Left = 130, Top = 76, Width = 140, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _stopBits = new() { Left = 130, Top = 108, Width = 140, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _errorCheck = new() { Left = 130, Top = 140, Width = 140, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly NumericUpDown _node = new() { Left = 130, Top = 172, Width = 70, Minimum = 0, Maximum = 255 };
    private readonly NumericUpDown _master = new() { Left = 330, Top = 172, Width = 70, Minimum = 0, Maximum = 255 };
    private readonly NumericUpDown _retries = new() { Left = 130, Top = 204, Width = 70, Minimum = 0, Maximum = 10 };
    private readonly NumericUpDown _timeout = new() { Left = 330, Top = 204, Width = 70, Minimum = 100, Maximum = 10000, Increment = 100 };
    private readonly CheckBox _fullDuplex = new() { Left = 130, Top = 236, Width = 140, Text = "Full duplex", Checked = true };

    public Df1DriverConfig Config { get; } = new();

    public Df1SerialForm()
    {
        Text = "DF1 Serial Driver";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(430, 300);

        foreach (var name in SerialPort.GetPortNames()) _port.Items.Add(name);
        _port.Text = _port.Items.Count > 0 ? _port.Items[0]!.ToString()! : "COM1";

        foreach (var rate in Df1DriverConfig.CommonBaudRates) _baud.Items.Add(rate);
        _baud.SelectedItem = 19200;

        _parity.Items.AddRange(new object[] { "None", "Odd", "Even" });
        _parity.SelectedItem = "None";

        _stopBits.Items.AddRange(new object[] { "1", "1.5", "2" });
        _stopBits.SelectedItem = "1";

        _errorCheck.Items.AddRange(new object[] { "CRC", "BCC" });
        _errorCheck.SelectedItem = "CRC";

        Controls.Add(new Label { Text = "Port:", Left = 12, Top = 15, AutoSize = true });
        Controls.Add(_port);
        Controls.Add(new Label { Text = "Baud rate:", Left = 12, Top = 47, AutoSize = true });
        Controls.Add(_baud);
        Controls.Add(new Label { Text = "Parity:", Left = 12, Top = 79, AutoSize = true });
        Controls.Add(_parity);
        Controls.Add(new Label { Text = "Stop bits:", Left = 12, Top = 111, AutoSize = true });
        Controls.Add(_stopBits);
        Controls.Add(new Label { Text = "Error checking:", Left = 12, Top = 143, AutoSize = true });
        Controls.Add(_errorCheck);
        Controls.Add(new Label { Text = "PLC node:", Left = 12, Top = 174, AutoSize = true });
        Controls.Add(_node);
        Controls.Add(new Label { Text = "Master node:", Left = 212, Top = 174, AutoSize = true });
        Controls.Add(_master);
        Controls.Add(new Label { Text = "Retries:", Left = 12, Top = 206, AutoSize = true });
        Controls.Add(_retries);
        Controls.Add(new Label { Text = "Timeout (ms):", Left = 212, Top = 206, AutoSize = true });
        Controls.Add(_timeout);
        Controls.Add(_fullDuplex);

        var ok = new Button { Text = "Connect", Left = 242, Top = 262, Width = 80, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Cancel", Left = 330, Top = 262, Width = 80, DialogResult = DialogResult.Cancel };
        AcceptButton = ok;
        CancelButton = cancel;
        Controls.Add(ok);
        Controls.Add(cancel);
    }

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        if (DialogResult == DialogResult.OK)
        {
            Config.PortName = _port.Text.Trim();
            Config.BaudRate = (int)_baud.SelectedItem!;
            Config.Parity = _parity.SelectedItem?.ToString() switch
            {
                "Odd" => Df1Parity.Odd,
                "Even" => Df1Parity.Even,
                _ => Df1Parity.None,
            };
            Config.StopBits = double.Parse(_stopBits.SelectedItem?.ToString() ?? "1", System.Globalization.CultureInfo.InvariantCulture);
            Config.ErrorCheck = _errorCheck.SelectedItem?.ToString() == "BCC" ? Df1ErrorCheck.Bcc : Df1ErrorCheck.Crc;
            Config.StationAddress = (byte)_node.Value;
            Config.MasterAddress = (byte)_master.Value;
            Config.MaxDf1Retries = (int)_retries.Value;
            Config.ResponseTimeoutMs = (int)_timeout.Value;
            Config.FullDuplex = _fullDuplex.Checked;
        }
        base.OnClosing(e);
    }
}