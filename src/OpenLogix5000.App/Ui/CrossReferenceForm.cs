using OpenLogix5000.Core.Model;

namespace OpenLogix5000.App.Ui;

/// <summary>
/// Find / replace window: searches every routine's ladder logic for a tag, instruction
/// mnemonic or operand text (whole-word match — see <see cref="LadderSearch"/>) and lists each hit
/// with its program / routine / rung. Double-clicking a hit opens that routine in the ladder editor.
/// Replace All rewrites every whole-word occurrence in instruction operands (mnemonics are never
/// touched) across the whole project.
/// </summary>
public sealed class CrossReferenceForm : Form
{
    private static CrossReferenceForm? _instance;

    private readonly TextBox _term = new() { Width = 180 };
    private readonly TextBox _replaceWith = new() { Width = 180 };
    private readonly ListView _list = new()
    {
        View = View.Details,
        FullRowSelect = true,
        HideSelection = false,
        Dock = DockStyle.Fill,
        Font = new Font("Consolas", 9.5F),
    };
    private readonly Label _status = new() { Dock = DockStyle.Bottom, Height = 22, Text = "" };
    private List<CrossReferenceHit> _hits = new();

    public static void ShowFor(MainForm main)
    {
        if (_instance == null || _instance.IsDisposed)
        {
            _instance = new CrossReferenceForm { MdiParent = main };
            _instance.Show();
        }
        _instance.Activate();
    }

    private CrossReferenceForm()
    {
        Text = "Find / Replace";
        ClientSize = new Size(820, 470);
        MinimumSize = new Size(560, 280);

        _list.Columns.Add("Program", 150);
        _list.Columns.Add("Routine", 150);
        _list.Columns.Add("Rung", 55);
        _list.Columns.Add("Instruction", 200);
        _list.Columns.Add("Matched operands", 180);
        _list.Columns[3].Width = -2;

        var bar = new ToolStrip { Dock = DockStyle.Top, GripStyle = ToolStripGripStyle.Hidden };
        bar.Items.Add(new ToolStripLabel("Find what:") { DisplayStyle = ToolStripItemDisplayStyle.Text });
        bar.Items.Add(new ToolStripControlHost(_term));
        bar.Items.Add(new ToolStripLabel("Replace with:") { DisplayStyle = ToolStripItemDisplayStyle.Text });
        bar.Items.Add(new ToolStripControlHost(_replaceWith));
        bar.Items.Add(new ToolStripButton("Find", null, (_, _) => RunSearch()) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        bar.Items.Add(new ToolStripButton("Replace All", null, (_, _) => RunReplace()) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        bar.Items.Add(new ToolStripButton("Print", null, (_, _) => PrintCrossReference()) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        Controls.Add(_list);
        Controls.Add(bar);
        Controls.Add(_status);

        _term.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) { RunSearch(); e.SuppressKeyPress = true; } };
        _replaceWith.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) { RunReplace(); e.SuppressKeyPress = true; } };
        _list.DoubleClick += (_, _) => OpenHit();
        _status.Text = "Enter a tag name, instruction mnemonic or operand text, then Find or Replace All.";
    }

    private void RunSearch()
    {
        var term = _term.Text.Trim();
        var project = ProjectSession.Current.Project;
        if (term.Length == 0 || project == null)
        {
            _hits = new();
            RenderHits();
            _status.Text = term.Length == 0
                ? "Enter a tag name, instruction mnemonic or operand text, then Find."
                : "No project open.";
            return;
        }

        _hits = LadderSearch.Find(project, term);
        RenderHits();
        _status.Text = _hits.Count == 0
            ? $"No references to \"{term}\" found."
            : $"{_hits.Count} reference(s) to \"{term}\" — double-click to open the routine.";
    }

    private void RunReplace()
    {
        var term = _term.Text.Trim();
        var replacement = _replaceWith.Text;
        var project = ProjectSession.Current.Project;
        if (term.Length == 0 || project == null)
        {
            _status.Text = term.Length == 0
                ? "Enter a term to replace, then Replace All."
                : "No project open.";
            return;
        }
        if (string.Equals(term, replacement, StringComparison.OrdinalIgnoreCase))
        {
            _status.Text = "Replacement text is identical to the search term.";
            return;
        }

        int changed = LadderSearch.ReplaceAll(project, term, replacement);
        if (changed > 0)
        {
            project.Dirty = true;
            ProjectSession.Current.IsDirty = true;
            ProjectSession.Current.NotifyChanged();
            _status.Text = $"Replaced {changed} operand(s) — \"{term}\" → \"{replacement}\". " +
                           "Re-open any open ladder windows to see the changes.";
        }
        else
        {
            _status.Text = $"No operand references to \"{term}\" to replace.";
        }
        RunSearch(); // refresh the hit list against the modified logic
    }

    private void PrintCrossReference()
    {
        var headers = new[] { "Program", "Routine", "Rung", "Instruction", "Matched operands" };
        var rows = _list.Items.Cast<ListViewItem>()
            .Select(i => headers.Select((_, c) => c < i.SubItems.Count ? i.SubItems[c].Text : "").ToArray())
            .ToList();
        LadderPrinter.PrintPreviewText(this, "Cross Reference", LadderPrinter.BuildTableText(headers, rows));
    }

    private void RenderHits()
    {
        _list.BeginUpdate();
        _list.Items.Clear();
        foreach (var hit in _hits)
        {
            var inst = hit.Node.Instruction;
            var item = new ListViewItem(hit.ProgramName) { Tag = hit };
            item.SubItems.Add(hit.RoutineName);
            item.SubItems.Add(hit.RungNumber.ToString());
            item.SubItems.Add(inst.Mnemonic + "(" + string.Join(", ", inst.Operands) + ")");
            item.SubItems.Add(string.Join(", ", hit.MatchedOperands));
            _list.Items.Add(item);
        }
        _list.EndUpdate();
    }

    private void OpenHit()
    {
        if (_list.SelectedItems.Count == 0) return;
        if (_list.SelectedItems[0].Tag is not CrossReferenceHit hit) return;
        var project = ProjectSession.Current.Project;
        if (project == null) return;

        var program = project.Controller.AllPrograms.FirstOrDefault(p => p.Name == hit.ProgramName);
        var routine = program?.FindRoutine(hit.RoutineName);
        if (program != null && routine != null && MdiParent is MainForm main)
            main.ShowLadderEditor(program, routine);
        else
            _status.Text = $"Could not open {hit.ProgramName}:{hit.RoutineName}.";
    }
}