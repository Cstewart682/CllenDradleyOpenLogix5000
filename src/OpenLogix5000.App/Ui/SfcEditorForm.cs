using OpenLogix5000.Core.Model;
using ProgramType = OpenLogix5000.Core.Model.Program;

namespace OpenLogix5000.App.Ui;

/// <summary>
/// Graphical SFC (Sequential Function Chart) editor — the Studio 5000 SFC-editor equivalent over the
/// Update-52/69 SFC data model + execution substrate. Renders the chart the way Logix Designer draws it:
/// steps as boxes down the centre, the outgoing transition as a horizontal bar between consecutive
/// steps with its condition, directed links/arrows for the Update-69 branching surface, and the active
/// step(s) highlighted when online (a Simultaneous branch can light several steps at once). Edits
/// (add/remove step, transition, branch, link or stop; rename; edit actions/condition/state-bit) mutate
/// the shared <see cref="SfcChart"/> and mark the project dirty + raise ProjectChanged so open views
/// refresh.
///
/// The linear substrate (step → transition → step) is the default; Update 69 adds Selection and
/// Simultaneous branches, directed links and stops, matching the v38 XSD SFCContentType branching
/// surface. Actions and conditions are edited as L5K rung text (the same text the scan engine
/// evaluates), consistent with the ladder editor's Text pane. Branch semantics beyond this substrate
/// remain flagged in HARDWARE_PENDING.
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
    private int _selectedBranch = -1, _selectedLink = -1, _selectedStop = -1;

    // Two-click directed-link drawing state (Update 69): source element id awaiting a target.
    private int _linkFromId = -1;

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
        bar.Items.Add(new ToolStripSeparator());
        bar.Items.Add(new ToolStripButton("Add Branch", null, (_, _) => AddBranch()) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        bar.Items.Add(new ToolStripButton("Add Link", null, (_, _) => BeginLink()) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        bar.Items.Add(new ToolStripButton("Add Stop", null, (_, _) => AddStop()) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        bar.Items.Add(new ToolStripSeparator());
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
        public SfcBranch? Branch { get; init; }
        public SfcDirectedLink? Link { get; init; }
        public SfcStop? Stop { get; init; }
        public override string ToString()
        {
            if (Step != null) return $"Step {Index}: {Step.Name}";
            if (Transition != null) return $"Transition {Index}: {(string.IsNullOrWhiteSpace(Transition.Condition) ? "(unconditional)" : Transition.Condition)}";
            if (Branch != null) return $"Branch {Branch.Id}: {(Branch.Kind == SfcBranchKind.Simultaneous ? "Parallel" : "Selection")} {(Branch.Flow == SfcBranchFlow.Converge ? "converge" : "diverge")} (src {Branch.SourceId})";
            if (Link != null) return $"Link {Link.FromId} → {Link.ToId}";
            if (Stop != null) return $"Stop {Stop.Id}: {Stop.Operand}";
            return "?";
        }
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
        // Update 69: branches, links and stops as list entries so they can be selected + edited.
        for (int i = 0; i < _chart.Branches.Count; i++)
            _elements.Items.Add(new StepItem { Index = i, Branch = _chart.Branches[i] });
        for (int i = 0; i < _chart.Links.Count; i++)
            _elements.Items.Add(new StepItem { Index = i, Link = _chart.Links[i] });
        for (int i = 0; i < _chart.Stops.Count; i++)
            _elements.Items.Add(new StepItem { Index = i, Stop = _chart.Stops[i] });
        _elements.EndUpdate();
        if (_elements.Items.Count > 0) _elements.SelectedIndex = 0;
    }

    private void ShowSelectedProps()
    {
        _props.SelectedObject = null;
        _selectedBranch = _selectedLink = _selectedStop = -1;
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
        else if (item.Branch != null)
        {
            _selectedBranch = item.Index; _selectedStep = _selectedTrans = -1;
            _props.SelectedObject = new BranchProxy(item.Branch);
        }
        else if (item.Link != null)
        {
            _selectedLink = item.Index; _selectedStep = _selectedTrans = -1;
            _props.SelectedObject = new LinkProxy(item.Link);
        }
        else if (item.Stop != null)
        {
            _selectedStop = item.Index; _selectedStep = _selectedTrans = -1;
            _props.SelectedObject = new StopProxy(item.Stop);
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

    // ---------- Update 69: branch / link / stop property proxies ----------

    private sealed class BranchProxy
    {
        private readonly SfcBranch _b;
        public BranchProxy(SfcBranch b) => _b = b;
        [System.ComponentModel.Category("SFC"), System.ComponentModel.DisplayName("Branch kind")]
        public SfcBranchKind Kind { get => _b.Kind; set { _b.Kind = value; Edited(); } }
        [System.ComponentModel.Category("SFC"), System.ComponentModel.DisplayName("Branch flow")]
        public SfcBranchFlow Flow { get => _b.Flow; set { _b.Flow = value; Edited(); } }
        [System.ComponentModel.Category("SFC"), System.ComponentModel.DisplayName("Source element id")]
        public int SourceId { get => _b.SourceId; set { _b.SourceId = value; Edited(); } }
        [System.ComponentModel.Category("SFC"), System.ComponentModel.DisplayName("Leg targets (comma-separated element ids)")]
        public string Legs { get => string.Join(", ", _b.Legs.Select(l => l.TargetId)); set { _b.Legs.Clear(); foreach (var part in value.Split(',')) if (int.TryParse(part.Trim(), out var id) && id != 0) _b.Legs.Add(new SfcLeg { Id = _b.Legs.Count + 1, TargetId = id }); Edited(); } }
        private static void Edited() { ProjectSession.Current.BeginEdit(); ProjectSession.Current.IsDirty = true; }
    }

    private sealed class LinkProxy
    {
        private readonly SfcDirectedLink _l;
        public LinkProxy(SfcDirectedLink l) => _l = l;
        [System.ComponentModel.Category("SFC"), System.ComponentModel.DisplayName("From element id")]
        public int FromId { get => _l.FromId; set { _l.FromId = value; Edited(); } }
        [System.ComponentModel.Category("SFC"), System.ComponentModel.DisplayName("To element id")]
        public int ToId { get => _l.ToId; set { _l.ToId = value; Edited(); } }
        private static void Edited() { ProjectSession.Current.BeginEdit(); ProjectSession.Current.IsDirty = true; }
    }

    private sealed class StopProxy
    {
        private readonly SfcStop _s;
        public StopProxy(SfcStop s) => _s = s;
        [System.ComponentModel.Category("SFC"), System.ComponentModel.DisplayName("Stop name")]
        public string Operand { get => _s.Operand; set { _s.Operand = value; Edited(); } }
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
        var activeSteps = ActiveStepsOnline();

        double x = MarginX;
        double y = MarginY;
        // First pass: record each step box's center so links/branches can be drawn between them.
        var centers = new Dictionary<int, PointF>();
        double yy = MarginY;
        for (int i = 0; i < _chart.Steps.Count; i++)
        {
            yy += StepBoxH + GapV;
            if (i > 0) yy += GapV / 2 + TransitionBarH / 2;
            centers[i] = new PointF((float)(MarginX + StepBoxW / 2), (float)(yy - GapV / 2 - TransitionBarH / 2 + StepBoxH / 2));
            yy += StepBoxH;
        }

        x = MarginX;
        y = MarginY;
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
            bool active = activeSteps.Contains(i);
            bool selS = _selectedStep == i;
            using var fill = new SolidBrush(active ? Color.FromArgb(200, 235, 200) : selS ? Color.FromArgb(220, 235, 255) : Color.White);
            g.FillRectangle(fill, stepRect);
            using var pen = new Pen(active ? Color.Green : selS ? Color.RoyalBlue : Color.Black, active || selS ? 2F : 1.4F);
            g.DrawRectangle(pen, stepRect);
            using var tb = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString(step.Name, SystemFonts.DefaultFont, Brushes.Black, stepRect, tb);
            y += StepBoxH;
        }

        // Update 69: draw directed links as arrows between element centers (step→step, or step→stop).
        using var linkPen = new Pen(Color.FromArgb(0, 90, 180), 1.6F);
        using var linkAdj = new System.Drawing.Drawing2D.AdjustableArrowCap(4, 5);
        linkPen.CustomEndCap = linkAdj;
        foreach (var link in _chart.Links)
        {
            PointF? from = null, to = null;
            int fromStep = _chart.FindStepByEffectiveId(link.FromId);
            if (fromStep >= 0) from = centers[fromStep];
            int toStep = _chart.FindStepByEffectiveId(link.ToId);
            if (toStep >= 0) to = centers[toStep];
            if (from == null || to == null) continue; // transition/stop endpoints not drawn as arrows
            bool selL = _selectedLink >= 0 && _selectedLink < _chart.Links.Count && ReferenceEquals(_chart.Links[_selectedLink], link);
            using var lp = selL ? new Pen(Color.Red, 2.2F) { CustomEndCap = linkAdj } : linkPen;
            g.DrawLine(lp, from.Value, to.Value);
        }

        // Update 69: draw a branch marker (diamond + kind label) at each Diverge branch's source step.
        foreach (var branch in _chart.Branches.Where(b => b.Flow == SfcBranchFlow.Diverge))
        {
            int srcStep = _chart.FindStepByEffectiveId(branch.SourceId);
            if (srcStep < 0 || !centers.TryGetValue(srcStep, out var c)) continue;
            bool selB = _selectedBranch >= 0 && _selectedBranch < _chart.Branches.Count && ReferenceEquals(_chart.Branches[_selectedBranch], branch);
            const int r = 9;
            var diamond = new PointF[]
            {
                new(c.X, c.Y - StepBoxH / 2 - r - 2),
                new(c.X + r, c.Y - StepBoxH / 2 - 2),
                new(c.X, c.Y - StepBoxH / 2 + r - 2),
                new(c.X - r, c.Y - StepBoxH / 2 - 2),
            };
            using var bpen = new Pen(selB ? Color.Red : Color.DarkMagenta, selB ? 2F : 1.4F);
            g.DrawPolygon(bpen, diamond);
            using var bbr = new SolidBrush(Color.DarkMagenta);
            g.DrawString(branch.Kind == SfcBranchKind.Simultaneous ? "||" : "X?", SystemFonts.DefaultFont, bbr, c.X + r + 2, c.Y - StepBoxH / 2 - r - 2);
        }
    }

    private IReadOnlyList<int> ActiveStepsOnline()
    {
        var sim = ProjectSession.Current.Simulator;
        if (sim == null) return Array.Empty<int>();
        return sim.Engine.GetSfcActiveSteps(_routine.Name);
    }

    private int ActiveStepOnline()
    {
        var sim = ProjectSession.Current.Simulator;
        if (sim == null) return -1;
        return sim.Engine.GetSfcActiveStep(_routine.Name);
    }

    private void OnCanvasClick(object? sender, MouseEventArgs e)
    {
        // Update 69: when a link is pending (Add Link pressed), the next step click completes it.
        if (_linkFromId > 0)
        {
            for (int i = 0; i < _stepHits.Count; i++)
            {
                if (!_stepHits[i].Box.Contains(e.Location)) continue;
                int targetId = _chart.StepIdAt(_stepHits[i].StepIndex);
                if (targetId == _linkFromId) { _linkFromId = -1; UpdateStatus(); return; } // clicked the source = cancel
                ProjectSession.Current.BeginEdit();
                _chart.Links.Add(new SfcDirectedLink { FromId = _linkFromId, ToId = targetId });
                ProjectSession.Current.IsDirty = true;
                ProjectSession.Current.NotifyChanged();
                _linkFromId = -1;
                RebuildList(); RebuildCanvas(); UpdateStatus();
                return;
            }
        }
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
        else if (_selectedBranch >= 0 && _selectedBranch < _chart.Branches.Count)
        {
            ProjectSession.Current.BeginEdit();
            _chart.Branches.RemoveAt(_selectedBranch);
            _selectedBranch = -1;
        }
        else if (_selectedLink >= 0 && _selectedLink < _chart.Links.Count)
        {
            ProjectSession.Current.BeginEdit();
            _chart.Links.RemoveAt(_selectedLink);
            _selectedLink = -1;
        }
        else if (_selectedStop >= 0 && _selectedStop < _chart.Stops.Count)
        {
            ProjectSession.Current.BeginEdit();
            _chart.Stops.RemoveAt(_selectedStop);
            _selectedStop = -1;
        }
        else return;
        ProjectSession.Current.IsDirty = true;
        ProjectSession.Current.NotifyChanged();
        RebuildList(); RebuildCanvas(); UpdateStatus();
    }

    // ---------- Update 69: branch / link / stop edits ----------

    /// <summary>Adds a Selection diverge branch anchored at the currently selected step (or step 0).
    /// The user then edits the branch's legs (target element ids) in the property grid.</summary>
    private void AddBranch()
    {
        ProjectSession.Current.BeginEdit();
        int sourceId = _selectedStep >= 0 && _selectedStep < _chart.Steps.Count
            ? _chart.StepIdAt(_selectedStep)
            : _chart.Steps.Count > 0 ? _chart.StepIdAt(0) : 1;
        int nextId = _chart.Branches.Count == 0 ? 1 : _chart.Branches.Max(b => b.Id) + 1;
        var branch = new SfcBranch { Id = nextId, SourceId = sourceId, Kind = SfcBranchKind.Selection, Flow = SfcBranchFlow.Diverge };
        _chart.Branches.Add(branch);
        ProjectSession.Current.IsDirty = true;
        ProjectSession.Current.NotifyChanged();
        RebuildList(); RebuildCanvas(); UpdateStatus();
        // Select the new branch so its properties show immediately.
        for (int i = 0; i < _elements.Items.Count; i++)
            if (_elements.Items[i] is StepItem { Branch: not null } bi && ReferenceEquals(bi.Branch, branch)) { _elements.SelectedIndex = i; break; }
    }

    /// <summary>Starts two-click directed-link drawing: the next step/transition clicked becomes the
    /// link's target (the source is the currently selected element, or the first step).</summary>
    private void BeginLink()
    {
        if (_selectedStep >= 0 && _selectedStep < _chart.Steps.Count)
            _linkFromId = _chart.StepIdAt(_selectedStep);
        else if (_selectedTrans >= 0 && _selectedTrans < _chart.Transitions.Count)
            _linkFromId = _chart.TransitionIdAt(_selectedTrans);
        else if (_chart.Steps.Count > 0)
            _linkFromId = _chart.StepIdAt(0);
        else { _linkFromId = -1; return; }
        _status.Text = $"Link from element {_linkFromId} — click a target step on the canvas (or press Add Link again to cancel).";
    }

    private void AddStop()
    {
        ProjectSession.Current.BeginEdit();
        int nextId = _chart.Stops.Count == 0 ? 1 : _chart.Stops.Max(s => s.Id) + 1;
        _chart.Stops.Add(new SfcStop { Id = nextId, Operand = $"Stop{nextId}" });
        ProjectSession.Current.IsDirty = true;
        ProjectSession.Current.NotifyChanged();
        RebuildList(); RebuildCanvas(); UpdateStatus();
    }

    private void UpdateStatus()
    {
        if (_linkFromId > 0)
        {
            _status.Text = $"Link from element {_linkFromId} — click a target step on the canvas.";
            return;
        }
        int active = ActiveStepOnline();
        var activeSteps = ActiveStepsOnline();
        string activeText = activeSteps.Count > 0
            ? string.Join(", ", activeSteps.Where(i => i < _chart.Steps.Count).Select(i => _chart.Steps[i].Name))
            : "?";
        _status.Text = active >= 0
            ? $"Online — active step(s): {activeText}"
            : $"{_chart.Steps.Count} step(s), {_chart.Transitions.Count} transition(s), {_chart.Branches.Count} branch(es), {_chart.Links.Count} link(s) — offline.";
    }
}