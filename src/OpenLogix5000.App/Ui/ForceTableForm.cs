using OpenLogix5000.Core.Execution;

namespace OpenLogix5000.App.Ui;

/// <summary>
/// Studio 5000-style force table: lists every project tag with its live value and force state, and
/// forces / unforces tags against the in-process simulated PLC's tag memory. Forcing freezes the
/// value the scan (and CIP clients) read while the scan keeps computing the underlying memory, so
/// unforcing restores the logic-driven value — the Logix force semantic (see TagMemory forcing).
/// Requires the simulated online mode; Ethernet/DF1 links talk to remote word memory and are not
/// forceable here.
/// </summary>
public sealed class ForceTableForm : Form
{
    private static ForceTableForm? _instance;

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
    private readonly List<(string Scope, string Name, string Type)> _tags = new();
    private bool _refreshing;

    public static void ShowFor(MainForm main)
    {
        if (_instance == null || _instance.IsDisposed)
        {
            _instance = new ForceTableForm { MdiParent = main };
            _instance.Show();
        }
        _instance.Activate();
    }

    private ForceTableForm()
    {
        Text = "Force Table";
        ClientSize = new Size(740, 470);
        MinimumSize = new Size(540, 280);

        _list.Columns.Add("Tag", 280);
        _list.Columns.Add("Type", 90);
        _list.Columns.Add("Value", 200);
        _list.Columns.Add("Forced", 90);
        _list.Columns[2].Width = -2;

        var bar = new ToolStrip { Dock = DockStyle.Top, GripStyle = ToolStripGripStyle.Hidden };
        bar.Items.Add(new ToolStripButton("Force Selected", null, (_, _) => ForceSelected(toValue: false)) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        bar.Items.Add(new ToolStripButton("Force to Value…", null, (_, _) => ForceSelected(toValue: true)) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        bar.Items.Add(new ToolStripButton("Unforce Selected", null, (_, _) => UnforceSelected()) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        bar.Items.Add(new ToolStripSeparator());
        bar.Items.Add(new ToolStripButton("Unforce All", null, (_, _) => UnforceAll()) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        Controls.Add(_list);
        Controls.Add(bar);
        Controls.Add(_status);

        _timer.Tick += (_, _) => RefreshValues();
        BuildTagList();
        _timer.Start();
    }

    private void BuildTagList()
    {
        _tags.Clear();
        var project = ProjectSession.Current.Project;
        if (project != null)
        {
            foreach (var tag in project.Controller.ControllerTags)
                _tags.Add(("", tag.Name, tag.DataTypeName));
            foreach (var program in project.Controller.AllPrograms)
                foreach (var tag in program.Tags)
                    _tags.Add((program.Name, tag.Name, tag.DataTypeName));
        }

        _list.BeginUpdate();
        _list.Items.Clear();
        foreach (var (scope, name, type) in _tags)
        {
            var display = scope.Length == 0 ? name : $"{scope}:{name}";
            var item = new ListViewItem(display) { Tag = (scope, name) };
            item.SubItems.Add(type);
            item.SubItems.Add("");
            item.SubItems.Add("");
            _list.Items.Add(item);
        }
        _list.EndUpdate();
        _status.Text = _tags.Count == 0
            ? "No project open — create or open a project to use the force table."
            : $"{_tags.Count} tag(s).";
    }

    private TagMemory? Memory => ProjectSession.Current.Simulator?.Memory;

    private void RefreshValues()
    {
        if (_refreshing) return;
        var mem = Memory;
        if (mem == null)
        {
            _status.Text = ProjectSession.Current.IsOnline
                ? "Force table needs the simulated PLC — go online (simulated) to force tags."
                : "Offline — go online (simulated) to use the force table.";
            return;
        }

        _refreshing = true;
        _list.BeginUpdate();
        try
        {
            int forcedCount = 0;
            foreach (ListViewItem item in _list.Items)
            {
                if (item.Tag is not (string scope, string name)) continue;
                var inst = mem.Find(scope, name);
                if (inst == null)
                {
                    item.SubItems[2].Text = "—";
                    item.SubItems[3].Text = "";
                    continue;
                }
                item.SubItems[2].Text = ReadValue(mem, inst, scope, name);
                bool forced = mem.IsForced(inst);
                item.SubItems[3].Text = forced ? "FORCED" : "";
                item.SubItems[3].ForeColor = forced ? Color.Firebrick : SystemColors.WindowText;
                if (forced) forcedCount++;
            }
            _status.Text = $"{_tags.Count} tag(s), {forcedCount} forced — refreshed {DateTime.Now:HH:mm:ss}.";
        }
        finally
        {
            _list.EndUpdate();
            _refreshing = false;
        }
    }

    private void ForceSelected(bool toValue)
    {
        var mem = Memory;
        if (mem == null) { _status.Text = "Go online (simulated) to force tags."; return; }
        if (_list.SelectedItems.Count == 0) { _status.Text = "Select one or more tags to force."; return; }

        string? literal = null;
        if (toValue)
        {
            using var dlg = new ToolStripInputPrompt("Force to value", "Value to force:", "");
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            literal = dlg.Value.Trim();
            if (literal.Length == 0) { _status.Text = "Empty value — nothing forced."; return; }
        }

        int n = 0;
        foreach (ListViewItem item in _list.SelectedItems)
        {
            if (item.Tag is not (string scope, string name)) continue;
            var inst = mem.Find(scope, name);
            if (inst == null) continue;
            if (literal == null) mem.ForceCurrent(inst);
            else mem.ForceValue(inst, literal);
            n++;
        }
        RefreshValues();
        _status.Text = literal == null
            ? $"Forced {n} tag(s) at their current value."
            : $"Forced {n} tag(s) to {literal}.";
    }

    private void UnforceSelected()
    {
        var mem = Memory;
        if (mem == null) { _status.Text = "Go online (simulated) to unforce tags."; return; }
        if (_list.SelectedItems.Count == 0) { _status.Text = "Select one or more tags to unforce."; return; }

        int n = 0;
        foreach (ListViewItem item in _list.SelectedItems)
        {
            if (item.Tag is not (string scope, string name)) continue;
            var inst = mem.Find(scope, name);
            if (inst == null) continue;
            mem.Unforce(inst);
            n++;
        }
        RefreshValues();
        _status.Text = $"Unforced {n} tag(s).";
    }

    private void UnforceAll()
    {
        var mem = Memory;
        if (mem == null) { _status.Text = "Go online (simulated) first."; return; }
        mem.UnforceAll();
        RefreshValues();
        _status.Text = "All forces cleared.";
    }

    // ---------- value display (force-aware via the typed getters) ----------

    private static string ReadValue(TagMemory mem, TagInstance inst, string scope, string name)
    {
        try
        {
            var r = mem.Resolve(name, scope);
            if (!r.IsValid) return "—";
            switch (inst.DataTypeName.Trim().ToUpperInvariant())
            {
                case "BOOL": return mem.GetBool(r) ? "TRUE" : "FALSE";
                case "SINT": return ((sbyte)mem.GetByte(r)).ToString();
                case "USINT":
                case "BYTE": return mem.GetByte(r).ToString();
                case "INT": return mem.GetInt(r).ToString();
                case "UINT":
                case "WORD": return ((ushort)mem.GetInt(r)).ToString();
                case "DINT": return mem.GetDint(r).ToString();
                case "UDINT":
                case "DWORD": return ((uint)mem.GetDint(r)).ToString();
                case "REAL": return mem.GetReal(r).ToString("G6");
                case "LREAL": return mem.GetLreal(r).ToString("G6");
                case "STRING": return "'" + mem.GetString(r).Text + "'";
                default: return HexOf(inst, r);
            }
        }
        catch
        {
            return "—";
        }
    }

    private static string HexOf(TagInstance inst, TagRef r)
    {
        int count = Math.Min(r.Size > 0 ? r.Size : inst.Data.Length - r.Offset, 16);
        return count <= 0 ? "—" : Convert.ToHexString(inst.Data, r.Offset, count);
    }
}