using System.Text;
using OpenLogix5000.Core.Comm;

namespace OpenLogix5000.App.Ui;

/// <summary>
/// Data monitor: live tag values refreshed over the active CIP connection (simulated or real).
/// Tags are added by name ("Tag" or "Program:Tag"); each refresh reads them and renders values
/// by CIP type (BOOL/INT/DINT/REAL/STRING/hex).
/// </summary>
public sealed class DataMonitorForm : Form
{
    private static DataMonitorForm? _instance;

    private readonly ListView _list = new()
    {
        View = View.Details,
        FullRowSelect = true,
        HideSelection = false,
        Dock = DockStyle.Fill,
        Font = new Font("Consolas", 9.5F),
    };
    private readonly TextBox _addBox = new() { Width = 260 };
    private readonly Label _status = new() { Dock = DockStyle.Bottom, Height = 22, Text = "" };
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 500 };
    private readonly List<string> _tags = new();
    private bool _refreshing;

    public static void ShowFor(MainForm main)
    {
        if (_instance == null || _instance.IsDisposed)
        {
            _instance = new DataMonitorForm { MdiParent = main };
            _instance.Show();
        }
        _instance.Activate();
    }

    private DataMonitorForm()
    {
        Text = "Data Monitor";
        ClientSize = new Size(680, 460);
        MinimumSize = new Size(480, 260);

        _list.Columns.Add("Tag", 240);
        _list.Columns.Add("Value", 240);
        _list.Columns.Add("Status", 140);
        _list.Columns[1].Width = -2;

        var bar = new ToolStrip { Dock = DockStyle.Top, GripStyle = ToolStripGripStyle.Hidden };
        bar.Items.Add(new ToolStripLabel("Tag:") { DisplayStyle = ToolStripItemDisplayStyle.Text });
        bar.Items.Add(new ToolStripControlHost(_addBox));
        bar.Items.Add(new ToolStripButton("Add", null, (_, _) => AddTag()) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        bar.Items.Add(new ToolStripButton("Remove Selected", null, (_, _) => RemoveSelected()) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        bar.Items.Add(new ToolStripSeparator());
        bar.Items.Add(new ToolStripButton("Clear", null, (_, _) => { _tags.Clear(); RefreshList(); }) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        Controls.Add(_list);
        Controls.Add(bar);
        Controls.Add(_status);

        _timer.Tick += (_, _) => _ = RefreshValues();
        _timer.Start();
    }

    private void AddTag()
    {
        var name = _addBox.Text.Trim();
        if (name.Length == 0) return;
        if (!_tags.Contains(name, StringComparer.Ordinal)) _tags.Add(name);
        _addBox.Clear();
        RefreshList();
    }

    private void RemoveSelected()
    {
        if (_list.SelectedItems.Count == 0) return;
        var name = _list.SelectedItems[0].Text;
        _tags.RemoveAll(t => string.Equals(t, name, StringComparison.Ordinal));
        RefreshList();
    }

    private void RefreshList()
    {
        _list.BeginUpdate();
        _list.Items.Clear();
        foreach (var tag in _tags)
        {
            var item = new ListViewItem(tag);
            item.SubItems.Add("");
            item.SubItems.Add("");
            _list.Items.Add(item);
        }
        _list.EndUpdate();
    }

    private async System.Threading.Tasks.Task RefreshValues()
    {
        var session = ProjectSession.Current;
        if (_tags.Count == 0)
        {
            _status.Text = "Add tags to monitor (e.g. 'Motor' or 'MainProgram:Start').";
            return;
        }

        if (session.Mode == OnlineMode.Df1Simulated || session.Mode == OnlineMode.Df1Serial)
        {
            await RefreshDf1(session);
            return;
        }

        // Update 71: the motion driver is axis-level — tag monitoring does not apply.
        if (session.Mode == OnlineMode.Motion)
        {
            _status.Text = "Motion driver online — tag monitoring is not applicable (axis driver).";
            return;
        }

        if (!session.IsOnline || _refreshing)
        {
            _status.Text = session.IsOnline
                ? $"{_tags.Count} tag(s) monitored."
                : "Offline — go online (simulated, Ethernet or DF1) to see live values.";
            return;
        }

        _refreshing = true;
        var snapshot = _tags.ToList();

        // Update 71: fieldbus modes (ControlNet/DeviceNet) read through the CIP-over-bus session;
        // every other CIP mode (Ethernet, simulated, remote adapter, virtual) reads via Client.
        var fieldBus = session.FieldBus;
        var client = session.Client;

        var results = await System.Threading.Tasks.Task.Run(() =>
        {
            var map = new Dictionary<string, (string Value, string Status)>();
            foreach (var tag in snapshot)
            {
                try
                {
                    CipReadResult r = fieldBus != null ? fieldBus.ReadTag(tag) : client!.ReadTag(tag);
                    map[tag] = r.Success ? (FormatValue(r), "OK") : ($"—", $"0x{r.Status:X2}");
                }
                catch (Exception ex)
                {
                    map[tag] = ("—", ex.Message.Length > 40 ? ex.Message[..40] : ex.Message);
                }
            }
            return map;
        });

        _refreshing = false;
        if (IsDisposed) return;
        foreach (ListViewItem item in _list.Items)
        {
            if (results.TryGetValue(item.Text, out var value))
            {
                item.SubItems[1].Text = value.Value;
                item.SubItems[2].Text = value.Status;
                item.SubItems[2].ForeColor = value.Status == "OK" ? System.Drawing.Color.DimGray : System.Drawing.Color.Firebrick;
            }
        }
        _status.Text = $"{snapshot.Count} tag(s) — refreshed {DateTime.Now:HH:mm:ss}.";
    }

    private async System.Threading.Tasks.Task RefreshDf1(ProjectSession session)
    {
        if (_refreshing || session.Df1 == null || session.Df1Map == null) return;
        _refreshing = true;
        var snapshot = _tags.ToList();
        var df1 = session.Df1;
        var map = session.Df1Map;

        var results = await System.Threading.Tasks.Task.Run(() =>
        {
            var m = new Dictionary<string, (string Value, string Status)>();
            foreach (var tag in snapshot)
            {
                if (!map.TryGet(tag, out var entry)) { m[tag] = ("—", "not mapped"); continue; }
                try
                {
                    var words = df1.ReadWords(Df1TagMap.FileNumber, entry.Element, entry.Words);
                    m[tag] = (FormatDf1(entry.DataType, words), "OK");
                }
                catch (Exception ex)
                {
                    m[tag] = ("—", ex.Message.Length > 40 ? ex.Message[..40] : ex.Message);
                }
            }
            return m;
        });

        _refreshing = false;
        if (IsDisposed) return;
        foreach (ListViewItem item in _list.Items)
        {
            if (results.TryGetValue(item.Text, out var value))
            {
                item.SubItems[1].Text = value.Value;
                item.SubItems[2].Text = value.Status;
                item.SubItems[2].ForeColor = value.Status == "OK" ? System.Drawing.Color.DimGray : System.Drawing.Color.Firebrick;
            }
        }
        _status.Text = $"{snapshot.Count} tag(s) via DF1 — refreshed {DateTime.Now:HH:mm:ss}.";
    }

    private static string FormatDf1(string dataType, short[] words)
    {
        switch (dataType.ToUpperInvariant())
        {
            case "SINT": return ((sbyte)words[0]).ToString();
            case "USINT":
            case "BYTE": return (words[0] & 0xFF).ToString();
            case "INT": return words[0].ToString();
            case "UINT":
            case "WORD": return ((ushort)words[0]).ToString();
            case "DINT": return ((int)((uint)(ushort)words[0] | ((uint)(ushort)words[1] << 16))).ToString();
            case "UDINT":
            case "DWORD": return ((uint)((uint)(ushort)words[0] | ((uint)(ushort)words[1] << 16))).ToString();
            case "REAL":
            {
                int bits = (int)((uint)(ushort)words[0] | ((uint)(ushort)words[1] << 16));
                return BitConverter.ToSingle(BitConverter.GetBytes(bits), 0).ToString("G6");
            }
            default:
                return Convert.ToHexString(words.SelectMany(w => BitConverter.GetBytes(w)).ToArray());
        }
    }

    private static string FormatValue(CipReadResult r)
    {
        switch (r.CipType)
        {
            case CipConstants.TypeBool:
                return r.Data.Length > 0 && r.Data[0] != 0 ? "TRUE" : "FALSE";
            case CipConstants.TypeSint:
                return r.Data.Length > 0 ? ((sbyte)r.Data[0]).ToString() : "";
            case CipConstants.TypeUsint:
            case CipConstants.TypeByte:
                return r.Data.Length > 0 ? r.Data[0].ToString() : "";
            case CipConstants.TypeInt:
                return r.Data.Length >= 2 ? BitConverter.ToInt16(r.Data, 0).ToString() : "";
            case CipConstants.TypeUint:
            case CipConstants.TypeWord:
                return r.Data.Length >= 2 ? BitConverter.ToUInt16(r.Data, 0).ToString() : "";
            case CipConstants.TypeDint:
                return r.Data.Length >= 4 ? BitConverter.ToInt32(r.Data, 0).ToString() : "";
            case CipConstants.TypeUdint:
            case CipConstants.TypeDword:
                return r.Data.Length >= 4 ? BitConverter.ToUInt32(r.Data, 0).ToString() : "";
            case CipConstants.TypeLint:
                return r.Data.Length >= 8 ? BitConverter.ToInt64(r.Data, 0).ToString() : "";
            case CipConstants.TypeReal:
                return r.Data.Length >= 4 ? BitConverter.ToSingle(r.Data, 0).ToString("G6") : "";
            case CipConstants.TypeLreal:
                return r.Data.Length >= 8 ? BitConverter.ToDouble(r.Data, 0).ToString("G6") : "";
            case CipConstants.TypeStruct:
            {
                // STRING on the wire: DINT length + data. TIMER/COUNTER render as hex for now.
                if (r.Data.Length >= 4)
                {
                    int len = BitConverter.ToInt32(r.Data, 0);
                    if (len >= 0 && len <= 82 && len <= r.Data.Length - 4)
                        return "'" + Encoding.ASCII.GetString(r.Data, 4, len) + "'";
                }
                return Convert.ToHexString(r.Data.Length > 24 ? r.Data[..24] : r.Data);
            }
            default:
                return Convert.ToHexString(r.Data.Length > 24 ? r.Data[..24] : r.Data);
        }
    }
}