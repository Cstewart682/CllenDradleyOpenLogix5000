using OpenLogix5000.Core.L5k;
using OpenLogix5000.Core.Model;
using ProgramType = OpenLogix5000.Core.Model.Program;

namespace OpenLogix5000.App.Ui;

/// <summary>
/// Routine editor. Ladder routines show one row per rung (number + L5K neutral text) with a
/// text editor pane for the selected rung; ST routines show the whole source as text. Rung text
/// is parsed/validated with the same L5K parser the scan engine and L5X writer use.
/// </summary>
public sealed class LadderEditorForm : Form
{
    private static readonly Dictionary<Routine, LadderEditorForm> _open = new();

    private readonly Routine _routine;
    private readonly ProgramType _program;
    private readonly ListView _rungs = new()
    {
        View = View.Details,
        FullRowSelect = true,
        HideSelection = false,
        Dock = DockStyle.Fill,
    };
    private readonly TextBox _editor = new()
    {
        Multiline = true,
        Dock = DockStyle.Fill,
        ScrollBars = ScrollBars.Vertical,
        Font = new Font("Consolas", 10F),
        AcceptsReturn = true,
        HideSelection = false,
    };
    private LadderCanvasControl? _canvas;
    private InstructionPaletteForm? _palette;
    private readonly Label _status = new() { Dock = DockStyle.Bottom, AutoSize = false, Height = 22, Text = "" };

    public static void ShowFor(MainForm main, ProgramType program, Routine routine)
    {
        if (_open.TryGetValue(routine, out var existing) && !existing.IsDisposed)
        {
            existing.Activate();
            return;
        }
        var form = new LadderEditorForm(program, routine) { MdiParent = main };
        _open[routine] = form;
        form.FormClosed += (_, _) => _open.Remove(routine);
        form.Show();
        form.Activate();
    }

    private LadderEditorForm(ProgramType program, Routine routine)
    {
        _program = program;
        _routine = routine;
        Text = $"{routine.Name} — {program.Name}  [{routine.Language}]";
        ClientSize = new Size(900, 560);
        MinimumSize = new Size(560, 320);

        if (routine.Language == RoutineLanguage.StructuredText)
        {
            _editor.Text = routine.TextSource ?? "";
            _editor.Dock = DockStyle.Fill;
            Controls.Add(_editor);
            var stBar = new ToolStrip { Dock = DockStyle.Top, GripStyle = ToolStripGripStyle.Hidden };
            stBar.Items.Add(new ToolStripButton("Save", null, (_, _) => SaveSt()) { DisplayStyle = ToolStripItemDisplayStyle.Text });
            stBar.Items.Add(new ToolStripButton("Print", null, (_, _) => LadderPrinter.PrintPreviewText(this, $"{_routine.Name} — {_program.Name} (ST)", _editor.Text)) { DisplayStyle = ToolStripItemDisplayStyle.Text });
            Controls.Add(stBar);
            Controls.Add(_status);
            return;
        }

        // Ladder: rung list on top, rung text editor at the bottom.
        _rungs.Columns.Add("Rung", 70);
        _rungs.Columns.Add("Instruction (L5K text)", 800);
        _rungs.Columns[1].Width = -2;
        _rungs.ItemActivate += (_, _) => LoadSelected();

        var splitter = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            SplitterDistance = 340,
        };
        splitter.Panel1.Controls.Add(_rungs);

        // Bottom pane: Text (L5K) editing + a graphical, editable view of the whole routine.
        var editorTabs = new TabControl { Dock = DockStyle.Fill };
        var textTab = new TabPage("Text") { BackColor = SystemColors.Window };
        textTab.Controls.Add(_editor);
        var graphTab = new TabPage("Graphical") { BackColor = Color.White };
        _canvas = new LadderCanvasControl { Dock = DockStyle.Fill, Content = _routine.Ladder };
        _canvas.ContentEdited += (_, _) => { ProjectSession.Current.IsDirty = true; RefreshRungs(); };
        graphTab.Controls.Add(_canvas);
        editorTabs.TabPages.Add(textTab);
        editorTabs.TabPages.Add(graphTab);
        splitter.Panel2.Controls.Add(editorTabs);

        var bar = new ToolStrip { Dock = DockStyle.Top, GripStyle = ToolStripGripStyle.Hidden };
        bar.Items.Add(new ToolStripButton("Add Rung", null, (_, _) => AddRung()) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        bar.Items.Add(new ToolStripButton("Delete Rung", null, (_, _) => DeleteRung()) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        bar.Items.Add(new ToolStripButton("Delete Instruction", null, (_, _) => _canvas?.DeleteSelected()) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        bar.Items.Add(new ToolStripButton("Add Branch", null, (_, _) => BranchAction(add: true)) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        bar.Items.Add(new ToolStripButton("Delete Branch", null, (_, _) => BranchAction(add: false)) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        bar.Items.Add(new ToolStripSeparator());
        bar.Items.Add(new ToolStripButton("Apply Rung", null, (_, _) => ApplyRung()) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        bar.Items.Add(new ToolStripButton("Instruction Palette", null, (_, _) => TogglePalette()) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        bar.Items.Add(new ToolStripSeparator());
        bar.Items.Add(new ToolStripButton("Print", null, (_, _) => PrintRoutine()) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        bar.Items.Add(new ToolStripSeparator());
        bar.Items.Add(new ToolStripButton("Close", null, (_, _) => Close()) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        Controls.Add(splitter);
        Controls.Add(bar);
        Controls.Add(_status);

        RefreshRungs();
    }

    // ------------------------------------------------------------------
    // Graphical editing (palette + canvas)
    // ------------------------------------------------------------------

    private void TogglePalette()
    {
        if (_palette == null || _palette.IsDisposed)
        {
            _palette = new InstructionPaletteForm();
            _palette.InstructionPicked += InsertFromPalette;
            _palette.FormClosed += (_, _) => _palette = null;
            _palette.Location = new Point(Math.Min(Right + 6, Screen.PrimaryScreen?.WorkingArea.Right ?? Right), Top + 30);
            _palette.Show(this);
        }
        else if (_palette.Visible)
        {
            _palette.Hide();
        }
        else
        {
            _palette.Show(this);
            _palette.BringToFront();
        }
    }

    /// <summary>Insert a palette instruction into the selected rung (or the last rung, creating one
    /// if the routine is empty), then refresh both views.</summary>
    private void InsertFromPalette(string mnemonic)
    {
        if (_routine.Ladder == null) return;
        var rung = (_rungs.SelectedItems.Count > 0 ? _rungs.SelectedItems[0].Tag as LadderRung : null)
                   ?? _routine.Ladder.Rungs.LastOrDefault();
        if (rung == null)
        {
            _routine.Ladder.Rungs.Add(new LadderRung { Number = 1 });
            rung = _routine.Ladder.Rungs[0];
        }
        ProjectSession.Current.BeginEdit(); // undo checkpoint before mutating
        LadderEdit.InsertIntoRung(rung, LadderEdit.CreateInstruction(mnemonic));
        ProjectSession.Current.IsDirty = true;
        RefreshRungs();
        _status.Text = $"Inserted {mnemonic} into rung {rung.Number}.";
    }

    /// <summary>Add or delete a parallel branch at the selected instruction (canvas edit), with a
    /// status hint when the selection cannot take the operation.</summary>
    private void BranchAction(bool add)
    {
        ProjectSession.Current.BeginEdit(); // undo checkpoint before mutating
        bool ok = add ? _canvas?.AddBranchAtSelection() == true : _canvas?.DeleteBranchAtSelection() == true;
        _status.Text = ok
            ? (add ? "Branch added at the selection." : "Branch deleted.")
            : (add
                ? "Select an instruction that sits in a series, then Add Branch."
                : "Select an instruction inside a parallel branch, then Delete Branch.");
    }

    // ------------------------------------------------------------------
    // Ladder
    // ------------------------------------------------------------------

    private void RefreshRungs()
    {
        _rungs.BeginUpdate();
        _rungs.Items.Clear();
        foreach (var rung in _routine.Ladder?.Rungs ?? new List<LadderRung>())
        {
            var text = TrySerialize(rung);
            var item = new ListViewItem(rung.Number.ToString());
            item.SubItems.Add(text);
            item.Tag = rung;
            _rungs.Items.Add(item);
        }
        _rungs.EndUpdate();
        if (_canvas != null)
        {
            // Same LadderContent instance mutated in place → just re-measure (keeps the selection);
            // only reassign Content when the routine's ladder object itself changed.
            if (!ReferenceEquals(_canvas.Content, _routine.Ladder)) _canvas.Content = _routine.Ladder;
            else _canvas.Relayout();
        }
        _status.Text = $"{_rungs.Items.Count} rungs — double-click a rung to edit, Apply to commit.";
    }

    private static string TrySerialize(LadderRung rung)
    {
        try { return L5kRungText.SerializeRung(rung.Root); }
        catch { return "(unserializable)"; }
    }

    private void LoadSelected()
    {
        if (_rungs.SelectedItems.Count == 0) return;
        var rung = _rungs.SelectedItems[0].Tag as LadderRung;
        if (rung == null) return;
        _editor.Text = TrySerialize(rung);
        _editor.Focus();
    }

    private void ApplyRung()
    {
        if (_rungs.SelectedItems.Count == 0)
        {
            _status.Text = "Select a rung first.";
            return;
        }
        var rung = _rungs.SelectedItems[0].Tag as LadderRung;
        if (rung == null) return;

        var text = _editor.Text.Trim();
        try
        {
            rung.Root = text.Length == 0 ? new RungSequence() : L5kRungText.ParseRung(text);
        }
        catch (L5kParseException ex)
        {
            _status.Text = $"Parse error: {ex.Message}";
            return;
        }
        ProjectSession.Current.IsDirty = true;
        RefreshRungs();
        _status.Text = "Rung applied.";
    }

    private void AddRung()
    {
        if (_routine.Ladder == null) return;
        int next = _routine.Ladder.Rungs.Count == 0 ? 1 : _routine.Ladder.Rungs.Max(r => r.Number) + 1;
        _routine.Ladder.Rungs.Add(new LadderRung { Number = next });
        ProjectSession.Current.IsDirty = true;
        RefreshRungs();
    }

    private void DeleteRung()
    {
        if (_routine.Ladder == null || _rungs.SelectedItems.Count == 0) return;
        var rung = _rungs.SelectedItems[0].Tag as LadderRung;
        if (rung == null) return;
        ProjectSession.Current.BeginEdit(); // undo checkpoint before mutating
        _routine.Ladder.Rungs.Remove(rung);
        // Renumber sequentially.
        int n = 1;
        foreach (var r in _routine.Ladder.Rungs) r.Number = n++;
        ProjectSession.Current.IsDirty = true;
        RefreshRungs();
    }

    private void SaveSt()
    {
        _routine.TextSource = _editor.Text;
        ProjectSession.Current.IsDirty = true;
        _status.Text = "ST source saved.";
    }

    private void PrintRoutine()
    {
        if (_routine.Ladder == null) return;
        LadderPrinter.PrintPreviewLadder(this, _routine.Ladder,
            $"{_routine.Name} — {_program.Name}", "OpenLogix5000 ladder routine");
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        if (_palette != null && !_palette.IsDisposed) _palette.Close();
        base.OnFormClosed(e);
    }
}