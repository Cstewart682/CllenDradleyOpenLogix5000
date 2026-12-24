using OpenLogix5000.Core.Model;
using ProgramType = OpenLogix5000.Core.Model.Program;

namespace OpenLogix5000.App.Ui;

/// <summary>
/// Graphical SFC (Sequential Function Chart) editor — the Studio 5000 SFC-editor equivalent over the
/// Update-52 SFC data model + execution substrate. Renders the chart the way Logix Designer draws it:
/// steps as boxes down the centre, the outgoing transition as a horizontal bar between consecutive
/// steps with its condition, and the active step highlighted when online. Edits (add/remove step or
/// transition, rename, edit actions/condition/state-bit) mutate the shared <see cref="SfcChart"/> and
/// mark the project dirty + raise ProjectChanged so open views refresh.
///
/// The chart is linear (step → transition → step), matching the execution substrate's model; the
/// branching/selection/parallel structures of a full SFC grammar are a later increment (flagged in
/// HARDWARE_PENDING). Actions and conditions are edited as L5K rung text (the same text the scan
/// engine evaluates), consistent with the ladder editor's Text pane.
/// </summary>
public sealed class SfcEditorForm : Form
{
    private static readonly Dictionary<Routine, SfcEditorForm> _open = new();

    private readonly ProgramType _program;
    private readonly Routine _routine;
    private readonly SfcChart _chart;

    private readonly Panel _canvas = new()
    {
        Dock = DockStyle.Fill,
        AutoScroll = true,
        BackColor = Color.White,
    };
    private readonly ListBox _elements = new() { Dock = DockStyle.Fill, IntegralHeight = false };
    private readonly PropertyGrid _props = new() { Dock = DockStyle.Fill, PropertySort = PropertySort.Alphabetical };
    private readonly Label _status = new() { Dock = DockStyle.Bottom, AutoSize = false, Height = 22, Text = "" };

    // Layout constants (px).
    private const int StepBoxW = 180, StepBoxH = 44, TransitionBarH = 8, GapV = 34, MarginX = 60, MarginY = 24;

    // Hit-test regions for click-to-select.
    private readonly List<(Rectangle Box, int StepIndex)> _stepHits = new();
    private readonly List<(Rectangle Bar, int TransIndex)> _transHits = new();
    private int _selectedStep = -1, _selectedTrans = -1;

    public static void ShowFor(MainForm main, ProgramType program, Routine routine)
    {
        if (_open.TryGetValue(routine, out var existing) && !existing.IsDisposed)
        {
            existing.Activate();
            return;
        }
        if (routine.Sfc == null) routine.Sfc = new SfcChart(); // ensure a chart exists to edit
        var form = new SfcEditorForm(program, routine) { MdiParent = main };
        _open[routine] = form;
        form.FormClosed += (_, _) => _open.Remove(routine);
        form.Show();
        form.Activate();
    }

    private SfcEditorForm(ProgramType program, Routine routine)
    {
        _program = program;
        _routine = routine;
        _chart = routine.Sfc!;

        Text = $"{routine.Name} — {program.Name}  [SFC]";
        ClientSize = new Size(980, 620);
        MinimumSize = new Size(640, 420);

        // Left: element list. Right: canvas on top, property grid below.
        var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Vertical, SplitterDistance = 240 };

        _elements.SelectedIndexChanged += (_, _) => ShowSelectedProps();
        split.Panel1.Controls.Add(_elements);

        var rightSplit = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, SplitterDistance = 360 };
        _canvas.Paint += OnCanvasPaint;
        _canvas.MouseClick += OnCanvasClick;
        rightSplit.Panel1.Controls.Add(_canvas);
        rightSplit.Panel2.Controls.Add(_props);
        split.Panel2.Controls.Add(rightSplit);

        var bar = new ToolStrip { Dock = DockStyle.Top, GripStyle = ToolStripGripStyle.Hidden };
        bar.Items.Add(new ToolStripButton("Add Step", null, (_, _) => AddStep()) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        bar.Items.Add(new ToolStripButton("Add Transition", null, (_, _) => AddTransition()) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        bar.Items.Add(new ToolStripButton("Delete Selected", null, (_, _) => DeleteSelected()) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        bar.Items.Add(new ToolStripSeparator());
        bar.Items.Add(new ToolStripButton("Refresh", null, (_, _) => { RebuildList(); RebuildCanvas(); }) { DisplayStyle = ToolStripItemDisplayStyle.Text });

        Controls.Add(split);
        Controls.Add(bar);
        Controls.Add(_status);

        RebuildList();
        RebuildCanvas();
        UpdateStatus();
    }

    // ---------- element list + property grid ----------

    private sealed class StepItem
    {
        public int Index { get; init; }
        public SfcStep? Step { get; init; }
        public SfcTransition? Transition { get; init; }
        public override string ToString() =>
            Step != null ? $"Step {Index}: {Step.Name}" : $"Transition {Index}: {(string.IsNullOrWhiteSpace(Transition!.Condition) ? "(unconditional)" : Transition.Condition)}";
    }

    private void RebuildList()
    {
        _elements.BeginUpdate();
        _elements.Items.Clear();
        for (int i = 0; i < _chart.Steps.Count; i++)
        {
            _elements.Items.Add(new StepItem { Index = i, Step = _chart.Steps[i] });
            if (i < _chart.Transitions.Count)
                _elements.Items.Add(new StepItem { Index = i, Transition = _chart.Transitions[i] });
        }
        _elements.EndUpdate();
        if (_elements.Items.Count > 0) _elements.SelectedIndex = 0;
    }

    private void ShowSelectedProps()
    {
        _props.SelectedObject = null;
        if (_elements.SelectedItem is not StepItem item) return;
        if (item.Step != null)
        {
            _selectedStep = item.Index; _selectedTrans = -1;
            _props.SelectedObject = new StepProxy(item.Step);
        }
        else if (item.Transition != null)
        {
            _selectedTrans = item.Index; _selectedStep = -1;
            _props.SelectedObject = new TransitionProxy(item.Transition);
        }
        RebuildCanvas();
    }

    private sealed class StepProxy
    {
        private readonly SfcStep _s;
        public StepProxy(SfcStep s) => _s = s;
        [System.ComponentModel.Category("SFC"), System.ComponentModel.DisplayName("Name")]
        public string Name { get => _s.Name; set { _s.Name = value; Edited(); } }
        [System.ComponentModel.Category("SFC"), System.ComponentModel.DisplayName("Step tag (SFR target)")]
        public string StepTag { get => _s.StepTag; set { _s.StepTag = value; Edited(); } }
        [System.ComponentModel.Category("SFC"), System.ComponentModel.DisplayName("Actions (one L5K rung per line)")]
        public string Actions { get => string.Join('\n', _s.Actions); set { _s.Actions.Clear(); foreach (var l in value.Split('\n')) if (!string.IsNullOrWhiteSpace(l)) _s.Actions.Add(l.Trim()); Edited(); } }
        private static void Edited() { ProjectSession.Current.BeginEdit(); ProjectSession.Current.IsDirty = true; }
    }

    private sealed class TransitionProxy
    {
        private readonly SfcTransition _t;
        public TransitionProxy(SfcTransition t) => _t = t;
        [System.ComponentModel.Category("SFC"), System.ComponentModel.DisplayName("Condition (L5K rung)")]
        public string Condition { get => _t.Condition; set { _t.Condition = value; Edited(); } }
        [System.ComponentModel.Category("SFC"), System.ComponentModel.DisplayName("EOT state-bit tag")]
        public string StateBitTag { get => _t.StateBitTag; set { _t.StateBitTag = value; Edited(); } }
        [System.ComponentModel.Category("SFC"), System.ComponentModel.DisplayName("Actions (one L5K rung per line)")]
        public string Actions { get => string.Join('\n', _t.Actions); set { _t.Actions.Clear(); foreach (var l in value.Split('\n')) if (!string.IsNullOrWhiteSpace(l)) _t.Actions.Add(l.Trim()); Edited(); } }
        private static void Edited() { ProjectSession.Current.BeginEdit(); ProjectSession.Current.IsDirty = true; }
    }

    // ---------- canvas ----------

    private void RebuildCanvas()
    {
        _stepHits.Clear();
        _transHits.Clear();
        double y = MarginY;
        double maxWidth = MarginX * 2 + StepBoxW;
        foreach (var step in _chart.Steps)
        {
            y += StepBoxH + GapV; // transition bar sits in the gap above each step (except the first)
            maxWidth = Math.Max(maxWidth, MarginX + StepBoxW);
        }
        y += MarginY;
        _canvas.AutoScrollMinSize = new Size((int)Math.Ceiling(maxWidth), (int)Math.Ceiling(y));
        _canvas.Invalidate();
    }

    private void OnCanvasPaint(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        int activeStep = ActiveStepOnline();

        double x = MarginX;
        double y = MarginY;
        for (int i = 0; i < _chart.Steps.Count; i++)
        {
            var step = _chart.Steps[i];
            // transition bar between this step and the next (drawn above the step box)
            if (i > 0)
            {
                y += GapV;
                var barRect = new Rectangle((int)x, (int)(y - GapV / 2 - TransitionBarH / 2), StepBoxW, TransitionBarH);
                _transHits.Add((barRect, i - 1));
                bool selT = _selectedTrans == i - 1;
                using var barBrush = new SolidBrush(selT ? Color.FromArgb(255, 224, 178) : Color.FromArgb(120, 120, 120));
                g.FillRectangle(barBrush, barRect);
                g.DrawRectangle(Pens.Black, barRect);
                // connector lines step->bar->step
                using var connPen = new Pen(Color.FromArgb(60, 60, 60), 1.5F);
                g.DrawLine(connPen, (float)(x + StepBoxW / 2), (float)(y - GapV / 2 - TransitionBarH / 2 - GapV / 2 + TransitionBarH / 2), (float)(x + StepBoxW / 2), (float)(y - GapV / 2 - TransitionBarH / 2));
                // condition text
                var cond = _chart.Transitions[i - 1].Condition;
                if (!string.IsNullOrWhiteSpace(cond))
                    using (var br = new SolidBrush(Color.Black))
                        g.DrawString(cond, SystemFonts.DefaultFont, br, (float)(x + StepBoxW + 8), (float)(y - GapV / 2 - 8));
                y += GapV / 2 + TransitionBarH / 2;
            }

            var stepRect = new Rectangle((int)x, (int)y, StepBoxW, StepBoxH);
            _stepHits.Add((stepRect, i));
            bool active = activeStep == i;
            bool selS = _selectedStep == i;
            using var fill = new SolidBrush(active ? Color.FromArgb(200, 235, 200) : selS ? Color.FromArgb(220, 235, 255) : Color.White);
            g.FillRectangle(fill, stepRect);
            using var pen = new Pen(active ? Color.Green : selS ? Color.RoyalBlue : Color.Black, active || selS ? 2F : 1.4F);
            g.DrawRectangle(pen, stepRect);
            using var tb = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString(step.Name, SystemFonts.DefaultFont, Brushes.Black, stepRect, tb);
            y += StepBoxH;
        }
    }

    private int ActiveStepOnline()
    {
        var sim = ProjectSession.Current.Simulator;
        if (sim == null) return -1;
        return sim.Engine.GetSfcActiveStep(_routine.Name);
    }

    private void OnCanvasClick(object? sender, MouseEventArgs e)
    {
        for (int i = 0; i < _stepHits.Count; i++)
            if (_stepHits[i].Box.Contains(e.Location)) { SelectStep(_stepHits[i].StepIndex); return; }
        for (int i = 0; i < _transHits.Count; i++)
            if (_transHits[i].Bar.Contains(e.Location)) { SelectTransition(_transHits[i].TransIndex); return; }
    }

    private void SelectStep(int index)
    {
        _selectedStep = index; _selectedTrans = -1;
        for (int i = 0; i < _elements.Items.Count; i++)
            if (_elements.Items[i] is StepItem { Step: not null, Index: var si } && si == index) { _elements.SelectedIndex = i; return; }
        RebuildCanvas();
    }

    private void SelectTransition(int index)
    {
        _selectedTrans = index; _selectedStep = -1;
        for (int i = 0; i < _elements.Items.Count; i++)
            if (_elements.Items[i] is StepItem { Transition: not null, Index: var ti } && ti == index) { _elements.SelectedIndex = i; return; }
        RebuildCanvas();
    }

    // ---------- edits ----------

    private void AddStep()
    {
        ProjectSession.Current.BeginEdit();
        _chart.Steps.Add(new SfcStep { Name = $"Step{_chart.Steps.Count}" });
        // Ensure a transition exists to reach the new step (from the previous step).
        while (_chart.Transitions.Count < _chart.Steps.Count - 1)
            _chart.Transitions.Add(new SfcTransition());
        ProjectSession.Current.IsDirty = true;
        ProjectSession.Current.NotifyChanged();
        RebuildList(); RebuildCanvas(); UpdateStatus();
    }

    private void AddTransition()
    {
        ProjectSession.Current.BeginEdit();
        while (_chart.Transitions.Count < _chart.Steps.Count - 1)
            _chart.Transitions.Add(new SfcTransition());
        ProjectSession.Current.IsDirty = true;
        ProjectSession.Current.NotifyChanged();
        RebuildList(); RebuildCanvas(); UpdateStatus();
    }

    private void DeleteSelected()
    {
        if (_selectedStep >= 0 && _selectedStep < _chart.Steps.Count)
        {
            ProjectSession.Current.BeginEdit();
            _chart.Steps.RemoveAt(_selectedStep);
            // Remove the transition that led INTO the deleted step (if any) and keep counts consistent.
            if (_selectedStep < _chart.Transitions.Count) _chart.Transitions.RemoveAt(_selectedStep);
            while (_chart.Transitions.Count > _chart.Steps.Count - 1 && _chart.Transitions.Count > 0)
                _chart.Transitions.RemoveAt(_chart.Transitions.Count - 1);
            _selectedStep = -1;
        }
        else if (_selectedTrans >= 0 && _selectedTrans < _chart.Transitions.Count)
        {
            ProjectSession.Current.BeginEdit();
            _chart.Transitions.RemoveAt(_selectedTrans);
            _selectedTrans = -1;
        }
        else return;
        ProjectSession.Current.IsDirty = true;
        ProjectSession.Current.NotifyChanged();
        RebuildList(); RebuildCanvas(); UpdateStatus();
    }

    private void UpdateStatus()
    {
        int active = ActiveStepOnline();
        _status.Text = active >= 0
            ? $"Online — active step: {(active < _chart.Steps.Count ? _chart.Steps[active].Name : "?")} ({active})"
            : $"{_chart.Steps.Count} step(s), {_chart.Transitions.Count} transition(s) — offline (no live highlight).";
    }
}