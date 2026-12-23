using OpenLogix5000.Core.Execution;

namespace OpenLogix5000.App.Ui;

/// <summary>
/// Studio 5000-style controller fault log: shows every major/minor fault the scan engine has
/// recorded (type, code, description, scan clock, severity), live while the simulated PLC runs.
/// Major faults are shown in red. The Clear button empties the engine's fault log, mirroring the
/// fault-log clear action in Logix Designer.
/// </summary>
public sealed class FaultLogForm : Form
{
    private static FaultLogForm? _instance;

    private readonly ListView _list = new()
    {
        View = View.Details,
        FullRowSelect = true,
        HideSelection = false,
        Dock = DockStyle.Fill,
        Font = new Font("Consolas", 9.5F),
    };
    private readonly Label _status = new() { Dock = DockStyle.Bottom, Height = 22, Text = "" };
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 500 };
    private int _shownCount; // faults already in the list (from the engine's log)
    private bool _refreshing;

    public static void ShowFor(MainForm main)
    {
        if (_instance == null || _instance.IsDisposed)
        {
            _instance = new FaultLogForm { MdiParent = main };
            _instance.Show();
        }
        _instance.Activate();
    }

    private FaultLogForm()
    {
        Text = "Fault Log";
        ClientSize = new Size(820, 440);
        MinimumSize = new Size(560, 260);

        _list.Columns.Add("Scan Clock", 110);
        _list.Columns.Add("Type", 60);
        _list.Columns.Add("Code", 60);
        _list.Columns.Add("Severity", 80);
        _list.Columns.Add("Description", 420);
        _list.Columns[4].Width = -2;

        var bar = new ToolStrip { Dock = DockStyle.Top, GripStyle = ToolStripGripStyle.Hidden };
        bar.Items.Add(new ToolStripButton("Clear Log", null, (_, _) => ClearLog()) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        bar.Items.Add(new ToolStripButton("Recover Faults", null, (_, _) => RecoverFaults()) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        bar.Items.Add(new ToolStripSeparator());
        var autoCheck = new ToolStripButton("Auto-refresh", null, (_, _) => { }) { DisplayStyle = ToolStripItemDisplayStyle.Text, CheckOnClick = true, Checked = true };
        autoCheck.CheckedChanged += (_, _) => { if (autoCheck.Checked) _timer.Start(); else _timer.Stop(); };
        bar.Items.Add(autoCheck);
        Controls.Add(_list);
        Controls.Add(bar);
        Controls.Add(_status);

        _timer.Tick += (_, _) => RefreshLog();
        RefreshLog();
        _timer.Start();
    }

    private ScanEngine? Engine => ProjectSession.Current.Simulator?.Engine;

    /// <summary>Studio fault-recovery action: the controller returns to Run mode.</summary>
    private void RecoverFaults()
    {
        Engine?.RecoverFaults();
        _status.Text = "Faults recovered — controller returned to Run.";
        RefreshLog();
    }

    private void RefreshLog()
    {
        if (_refreshing) return;
        var engine = Engine;
        if (engine == null)
        {
            _status.Text = ProjectSession.Current.IsOnline
                ? "Fault log needs the simulated PLC — go online (simulated) to record faults."
                : "Offline — go online (simulated) to record faults.";
            return;
        }

        _refreshing = true;
        _list.BeginUpdate();
        try
        {
            var faults = engine.Faults;
            // Append only the new tail (the engine log is append-only until cleared).
            if (faults.Count < _shownCount) _list.Items.Clear(); // log was cleared elsewhere
            for (int i = _shownCount; i < faults.Count; i++)
            {
                var f = faults[i];
                var item = new ListViewItem(f.ScanClockMs.ToString("N0"))
                {
                    Tag = i,
                    ForeColor = f.Major ? Color.Firebrick : SystemColors.WindowText,
                };
                item.SubItems.Add(f.FaultType.ToString());
                item.SubItems.Add(f.FaultCode.ToString());
                item.SubItems.Add(f.Major ? "MAJOR" : "MINOR");
                item.SubItems.Add(f.Description);
                _list.Items.Add(item);
            }
            _shownCount = faults.Count;
            _status.Text = faults.Count == 0
                ? "No faults recorded."
                : $"{faults.Count} fault(s) recorded — refreshed {DateTime.Now:HH:mm:ss}.";
        }
        finally
        {
            _list.EndUpdate();
            _refreshing = false;
        }
    }

    private void ClearLog()
    {
        var engine = Engine;
        if (engine == null) { _status.Text = "Go online (simulated) to clear the fault log."; return; }
        engine.ClearFaults();
        _list.Items.Clear();
        _shownCount = 0;
        _status.Text = "Fault log cleared.";
    }
}