using OpenLogix5000.Core.Execution;
using OpenLogix5000.Core.Model;

namespace OpenLogix5000.App.Ui;

/// <summary>
/// Sequencer editor — the Studio 5000 "Sequencer" instructions (SQL/SQO/SQI) table editor. A sequencer
/// in Logix is a DINT array (the step table) plus a CONTROL tag (.LEN/.POS/.DN/.ER). This editor lists
/// the project's candidate array + CONTROL tags, lets the user pair them into a named sequencer, edits
/// the array's word table (the InitialValue aggregate the scan engine loads) and the CONTROL .LEN, and
/// shows the live .POS/.DN/.ER when online against the simulated PLC.
///
/// The array words are edited as the tag's InitialValue ("[w0,w1,...]") — the same representation the
/// tag editor and ValueLoader use — so edits persist with the project and seed the simulator on download.
/// Live .POS/.DN/.ER come from the simulated TagMemory when online (simulated); Ethernet/DF1 links talk
/// to remote word memory and are not represented here (flagged like the force table).
/// </summary>
public sealed class SequencerEditorForm : Form
{
    private static SequencerEditorForm? _instance;

    private readonly ComboBox _arrayBox = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
    private readonly ComboBox _controlBox = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
    private readonly DataGridView _words = new()
    {
        Dock = DockStyle.Fill,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        RowHeadersVisible = false,
        ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
    };
    private readonly Label _status = new() { Dock = DockStyle.Bottom, AutoSize = false, Height = 22, Text = "" };
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 1000 };

    private Tag? _arrayTag;
    private Tag? _controlTag;
    private string _arrayScope = "";
    private string _controlScope = "";

    public static void ShowFor(MainForm main)
    {
        if (_instance == null || _instance.IsDisposed)
        {
            _instance = new SequencerEditorForm { MdiParent = main };
            _instance.Show();
        }
        _instance.Activate();
        _instance.RefreshTagLists();
    }

    private SequencerEditorForm()
    {
        Text = "Sequencer Editor";
        ClientSize = new Size(720, 520);
        MinimumSize = new Size(520, 320);

        _words.Columns.Add(new DataGridViewTextBoxColumn { Name = "Index", HeaderText = "Word", Width = 70, ReadOnly = true });
        _words.Columns.Add(new DataGridViewTextBoxColumn { Name = "Value", HeaderText = "Value (DINT)", Width = 160 });

        var top = new Panel { Dock = DockStyle.Top, Height = 34 };
        top.Controls.Add(new Label { Text = "Array:", Left = 8, Top = 8, AutoSize = true });
        _arrayBox.Left = 60; _arrayBox.Top = 5; _arrayBox.SelectedIndexChanged += (_, _) => LoadArray();
        top.Controls.Add(_arrayBox);
        top.Controls.Add(new Label { Text = "CONTROL:", Left = 300, Top = 8, AutoSize = true });
        _controlBox.Left = 372; _controlBox.Top = 5; _controlBox.SelectedIndexChanged += (_, _) => LoadControl();
        top.Controls.Add(_controlBox);
        var addBtn = new Button { Text = "Add Sequencer…", Left = 610, Top = 4, Width = 100 };
        addBtn.Click += (_, _) => AddSequencer();
        top.Controls.Add(addBtn);

        var bar = new ToolStrip { Dock = DockStyle.Top, GripStyle = ToolStripGripStyle.Hidden };
        bar.Items.Add(new ToolStripButton("Apply Words", null, (_, _) => ApplyWords()) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        bar.Items.Add(new ToolStripButton("Refresh Live", null, (_, _) => LoadControl()) { DisplayStyle = ToolStripItemDisplayStyle.Text });

        Controls.Add(_words);
        Controls.Add(bar);
        Controls.Add(top);
        Controls.Add(_status);

        _timer.Tick += (_, _) => LoadControl();
        _timer.Start();
    }

    // ---------- tag discovery ----------

    private void RefreshTagLists()
    {
        var project = ProjectSession.Current.Project;
        _arrayBox.Items.Clear();
        _controlBox.Items.Clear();
        if (project == null)
        {
            _status.Text = "Open a project to edit sequencers.";
            return;
        }

        // Candidate array tags: DINT arrays (the SQL/SQO/SQI step table).
        foreach (var tag in project.Controller.ControllerTags.Order)
            if (tag.DataTypeName.Equals("DINT", StringComparison.OrdinalIgnoreCase) && tag.IsArray)
            { _arrayBox.Items.Add(MakeItem(tag, "")); }
        foreach (var prog in project.Controller.AllPrograms)
            foreach (var tag in prog.Tags.Order)
                if (tag.DataTypeName.Equals("DINT", StringComparison.OrdinalIgnoreCase) && tag.IsArray)
                { _arrayBox.Items.Add(MakeItem(tag, prog.Name)); }

        // Candidate CONTROL tags.
        foreach (var tag in project.Controller.ControllerTags.Order)
            if (tag.DataTypeName.Equals("CONTROL", StringComparison.OrdinalIgnoreCase))
            { _controlBox.Items.Add(MakeItem(tag, "")); }
        foreach (var prog in project.Controller.AllPrograms)
            foreach (var tag in prog.Tags.Order)
                if (tag.DataTypeName.Equals("CONTROL", StringComparison.OrdinalIgnoreCase))
                { _controlBox.Items.Add(MakeItem(tag, prog.Name)); }

        _status.Text = $"{_arrayBox.Items.Count} DINT array(s), {_controlBox.Items.Count} CONTROL tag(s) found.";
        if (_arrayBox.Items.Count > 0) _arrayBox.SelectedIndex = 0;
        if (_controlBox.Items.Count > 0) _controlBox.SelectedIndex = 0;
    }

    private sealed class TagItem
    {
        public Tag Tag { get; init; } = null!;
        public string Scope { get; init; } = "";
        public override string ToString() => Scope.Length == 0 ? Tag.Name : $"{Scope}:{Tag.Name}";
    }

    private static TagItem MakeItem(Tag tag, string scope) => new() { Tag = tag, Scope = scope };

    // ---------- array word table ----------

    private void LoadArray()
    {
        if (_arrayBox.SelectedItem is not TagItem item) { _arrayTag = null; return; }
        _arrayTag = item.Tag;
        _arrayScope = item.Scope;

        int count = (int)Math.Min(item.Tag.ElementCount, 4096);
        _words.Rows.Clear();
        var words = ParseWords(item.Tag.InitialValue, count);
        for (int i = 0; i < count; i++)
            _words.Rows.Add(i.ToString(), i < words.Count ? words[i].ToString() : "0");
        _status.Text = $"{item.Tag.Name} — {count} word(s). Edit values then Apply Words.";
    }

    private void ApplyWords()
    {
        if (_arrayTag == null) { _status.Text = "Select an array tag first."; return; }
        ProjectSession.Current.BeginEdit();
        var values = new List<string>();
        foreach (DataGridViewRow row in _words.Rows)
            values.Add(row.Cells[1].Value?.ToString()?.Trim() ?? "0");
        _arrayTag.InitialValue = "[" + string.Join(",", values) + "]";
        ProjectSession.Current.IsDirty = true;
        ProjectSession.Current.NotifyChanged();
        _status.Text = $"Applied {values.Count} word(s) to {_arrayTag.Name} (saved with the project).";
    }

    private static List<int> ParseWords(string initialValue, int count)
    {
        var result = new List<int>();
        var text = (initialValue ?? "").Trim();
        if (text.Length == 0) return result;
        if (text.StartsWith('[')) text = text[1..];
        if (text.EndsWith(']')) text = text[..^1];
        foreach (var part in text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (result.Count >= count) break;
            if (int.TryParse(part, out int v)) result.Add(v);
            else result.Add(0);
        }
        return result;
    }

    // ---------- CONTROL live status ----------

    private void LoadControl()
    {
        if (_controlBox.SelectedItem is not TagItem item) { _controlTag = null; return; }
        _controlTag = item.Tag;
        _controlScope = item.Scope;

        var mem = ProjectSession.Current.Simulator?.Memory;
        if (mem == null)
        {
            _status.Text = $"{item.Tag.Name} — offline (go online simulated for live .POS/.DN/.ER).";
            return;
        }
        var inst = mem.Find(item.Scope, item.Tag.Name);
        if (inst == null)
        {
            _status.Text = $"{item.Tag.Name} — not in simulated memory.";
            return;
        }
        int len = ReadDint(mem, inst, 0);
        int pos = ReadDint(mem, inst, 4);
        bool dn = ReadBit(mem, inst, 1);
        bool er = ReadBit(mem, inst, 5);
        _status.Text = $"{item.Tag.Name} — .LEN={len} .POS={pos} .DN={(dn ? "1" : "0")} .ER={(er ? "1" : "0")}";
    }

    private static int ReadDint(TagMemory mem, TagInstance inst, int offset) =>
        offset + 4 <= inst.Data.Length
            ? System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(inst.Data.AsSpan(offset, 4))
            : 0;

    private static bool ReadBit(TagMemory mem, TagInstance inst, int bit) =>
        8 + bit < inst.Data.Length && (inst.Data[8] & (1 << bit)) != 0;

    // ---------- add sequencer ----------

    private void AddSequencer()
    {
        var project = ProjectSession.Current.Project;
        if (project == null) return;
        using var dlg = new ToolStripInputPrompt("Add sequencer", "Array tag name (DINT array) and CONTROL tag name, e.g. Seq,SeqCtl:", "Seq,SeqCtl");
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        var parts = dlg.Value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 2) { _status.Text = "Enter two comma-separated names: array,CONTROL."; return; }

        ProjectSession.Current.BeginEdit();
        try
        {
            if (project.Controller.ControllerTags.Find(parts[0]) == null)
                project.Controller.ControllerTags.Add(new Tag { Name = parts[0], DataTypeName = "DINT", Dimensions = new[] { 8 }, InitialValue = "[0,0,0,0,0,0,0,0]" });
            if (project.Controller.ControllerTags.Find(parts[1]) == null)
                project.Controller.ControllerTags.Add(new Tag { Name = parts[1], DataTypeName = "CONTROL", InitialValue = "" });
        }
        catch (InvalidOperationException ex)
        {
            _status.Text = ex.Message;
            return;
        }
        ProjectSession.Current.IsDirty = true;
        ProjectSession.Current.NotifyChanged();
        RefreshTagLists();
        _status.Text = $"Added {parts[0]} (DINT[8]) + {parts[1]} (CONTROL).";
    }
}