using System.Drawing.Drawing2D;
using OpenLogix5000.Core.Execution;

namespace OpenLogix5000.App.Ui;

/// <summary>
/// Studio 5000-style trend: samples numeric tags from the simulated PLC's memory every 100 ms and
/// plots them as scrolling traces over a selectable time window (30 s – 10 min). Each trace gets a
/// distinct color and a legend; the value axis auto-scales across all visible points. Sampling
/// reads through the force-aware TagMemory getters, so forced values trend as forced.
/// Requires Go Online (simulated); Ethernet/DF1 links are word-memory only and not trendable here.
/// </summary>
public sealed class TrendForm : Form
{
    private sealed class Trace
    {
        public string Scope = "";
        public string Name = "";
        public Color Color = Color.Black;
        public readonly Queue<(DateTime Time, double Value)> Points = new();
        public string Label => Scope.Length == 0 ? Name : $"{Scope}.{Name}";
    }

    private static TrendForm? _instance;

    private static readonly Color[] Palette =
    {
        Color.FromArgb(0, 120, 215), Color.FromArgb(16, 124, 16), Color.FromArgb(202, 0, 0),
        Color.FromArgb(128, 0, 128), Color.FromArgb(196, 98, 0), Color.FromArgb(0, 128, 128),
        Color.FromArgb(120, 90, 40), Color.FromArgb(215, 70, 150),
    };

    private static readonly (string Text, int Seconds)[] Windows =
        { ("30 s", 30), ("2 min", 120), ("5 min", 300), ("10 min", 600) };

    private readonly TextBox _tagBox = new() { Width = 170 };
    private readonly ComboBox _window = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 80 };
    private readonly ToolStripButton _runButton = new("Start", null, null) { DisplayStyle = ToolStripItemDisplayStyle.Text };
    private readonly ListBox _traceList = new() { IntegralHeight = false };
    private readonly Panel _plot = new() { BackColor = Color.White, Dock = DockStyle.Fill };
    private readonly Label _status = new() { Dock = DockStyle.Bottom, Height = 22, Text = "" };
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 100 };
    private readonly List<Trace> _traces = new();
    private readonly Font _axisFont = new("Segoe UI", 7.5F);
    private int _nextColor;
    private bool _running;

    private TagMemory? Memory => ProjectSession.Current.Simulator?.Memory;

    public static void ShowFor(MainForm main)
    {
        if (_instance == null || _instance.IsDisposed)
        {
            _instance = new TrendForm { MdiParent = main };
            _instance.Show();
        }
        _instance.Activate();
    }

    private TrendForm()
    {
        Text = "Trends";
        ClientSize = new Size(880, 500);
        MinimumSize = new Size(640, 360);

        foreach (var w in Windows) _window.Items.Add(w.Text);
        _window.SelectedIndex = 1;

        var bar = new ToolStrip { Dock = DockStyle.Top, GripStyle = ToolStripGripStyle.Hidden };
        bar.Items.Add(new ToolStripLabel("Tag:") { DisplayStyle = ToolStripItemDisplayStyle.Text });
        bar.Items.Add(new ToolStripControlHost(_tagBox));
        bar.Items.Add(new ToolStripButton("Add", null, (_, _) => AddTag()) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        bar.Items.Add(new ToolStripSeparator());
        bar.Items.Add(new ToolStripLabel("Window:") { DisplayStyle = ToolStripItemDisplayStyle.Text });
        bar.Items.Add(new ToolStripControlHost(_window));
        bar.Items.Add(new ToolStripSeparator());
        _runButton.Click += (_, _) => ToggleRun();
        bar.Items.Add(_runButton);
        bar.Items.Add(new ToolStripButton("Clear", null, (_, _) => ClearPoints()) { DisplayStyle = ToolStripItemDisplayStyle.Text });

        var left = new Panel { Dock = DockStyle.Left, Width = 180, Padding = new Padding(6) };
        var removeBtn = new Button { Text = "Remove Trace", Dock = DockStyle.Bottom, Height = 26 };
        removeBtn.Click += (_, _) => RemoveSelected();
        left.Controls.Add(_traceList);
        left.Controls.Add(removeBtn);

        _plot.Paint += OnPaint;
        _timer.Tick += (_, _) => Sample();
        _window.SelectedIndexChanged += (_, _) => { TrimAll(); _plot.Invalidate(); };

        Controls.Add(_plot);
        Controls.Add(left);
        Controls.Add(bar);
        Controls.Add(_status);

        _tagBox.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) { AddTag(); e.SuppressKeyPress = true; } };
        _status.Text = "Add numeric tags, then Start. Requires Go Online (simulated).";
    }

    // ---------- trace management ----------

    private void AddTag()
    {
        var text = _tagBox.Text.Trim();
        if (text.Length == 0) return;

        var resolved = ResolveTag(text);
        if (resolved == null)
        {
            _status.Text = $"Tag \"{text}\" not found in the project.";
            return;
        }
        var (scope, name, typeName) = resolved.Value;
        if (!IsNumericType(typeName))
        {
            _status.Text = $"\"{name}\" is {typeName} — only numeric tags can be trended.";
            return;
        }
        if (_traces.Any(t => t.Scope == scope && t.Name == name))
        {
            _status.Text = $"\"{name}\" is already trended.";
            return;
        }

        var trace = new Trace
        {
            Scope = scope,
            Name = name,
            Color = Palette[_nextColor++ % Palette.Length],
        };
        _traces.Add(trace);
        _traceList.Items.Add(trace.Label);
        _tagBox.Clear();

        if (Memory != null && !_running) ToggleRun();
        _status.Text = _running
            ? $"Trending { _traces.Count} tag(s) every {_timer.Interval} ms."
            : $"Added \"{name}\". Go Online (simulated), then Start.";
        _plot.Invalidate();
    }

    private void RemoveSelected()
    {
        if (_traceList.SelectedIndex < 0) return;
        _traces.RemoveAt(_traceList.SelectedIndex);
        _traceList.Items.RemoveAt(_traceList.SelectedIndex);
        _plot.Invalidate();
    }

    private void ClearPoints()
    {
        foreach (var t in _traces) t.Points.Clear();
        _plot.Invalidate();
    }

    private void ToggleRun()
    {
        if (!_running)
        {
            if (Memory == null)
            {
                _status.Text = "Go Online (simulated) to sample tags for trending.";
                return;
            }
            if (_traces.Count == 0)
            {
                _status.Text = "Add at least one numeric tag first.";
                return;
            }
            _running = true;
            _timer.Start();
            _runButton.Text = "Pause";
            _status.Text = $"Trending {_traces.Count} tag(s) every {_timer.Interval} ms.";
        }
        else
        {
            _running = false;
            _timer.Stop();
            _runButton.Text = "Start";
            _status.Text = "Paused.";
        }
    }

    // ---------- sampling ----------

    private void Sample()
    {
        var mem = Memory;
        if (mem == null)
        {
            _running = false;
            _timer.Stop();
            _runButton.Text = "Start";
            _status.Text = "Went offline — sampling stopped.";
            return;
        }

        var now = DateTime.Now;
        foreach (var trace in _traces)
        {
            var value = SampleOne(mem, trace.Scope, trace.Name);
            if (value == null) continue;
            trace.Points.Enqueue((now, value.Value));
        }
        TrimAll(now);
        _plot.Invalidate();
    }

    private void TrimAll(DateTime? now = null)
    {
        DateTime nowLocal = now ?? DateTime.Now;
        var cutoff = nowLocal.AddSeconds(-Windows[_window.SelectedIndex].Seconds);
        foreach (var trace in _traces)
            while (trace.Points.Count > 0 && trace.Points.Peek().Time < cutoff)
                trace.Points.Dequeue();
    }

    /// <summary>Read one tag as a plot value through the force-aware getters; null = not available.</summary>
    private static double? SampleOne(TagMemory mem, string scope, string name)
    {
        var inst = mem.Find(scope, name);
        if (inst == null) return null;
        try
        {
            var r = mem.Resolve(name, scope);
            if (!r.IsValid) return null;
            return inst.DataTypeName.Trim().ToUpperInvariant() switch
            {
                "BOOL" => mem.GetBool(r) ? 1.0 : 0.0,
                "SINT" => (sbyte)mem.GetByte(r),
                "USINT" or "BYTE" => mem.GetByte(r),
                "INT" => mem.GetInt(r),
                "UINT" or "WORD" => (ushort)mem.GetInt(r),
                "DINT" => mem.GetDint(r),
                "UDINT" or "DWORD" => (uint)mem.GetDint(r),
                "REAL" => mem.GetReal(r),
                "LREAL" => mem.GetLreal(r),
                _ => (double?)null,
            };
        }
        catch
        {
            return null;
        }
    }

    private static bool IsNumericType(string dataTypeName) =>
        dataTypeName.Trim().ToUpperInvariant() is
            "BOOL" or "SINT" or "USINT" or "BYTE" or "INT" or "UINT" or "WORD"
            or "DINT" or "UDINT" or "DWORD" or "REAL" or "LREAL";

    /// <summary>Find a tag in the project model: plain name (controller, then programs) or Program.Tag.</summary>
    private static (string Scope, string Name, string Type)? ResolveTag(string text)
    {
        var project = ProjectSession.Current.Project;
        if (project == null || text.Length == 0) return null;

        string scope = "";
        string name = text;
        int dot = text.LastIndexOf('.');
        if (dot > 0)
        {
            scope = text[..dot];
            name = text[(dot + 1)..];
        }

        if (scope.Length > 0)
        {
            var prog = project.Controller.FindProgram(scope);
            var t = prog?.Tags.Find(name);
            return t == null ? null : (scope, t.Name, t.DataTypeName);
        }

        var ctrlTag = project.Controller.ControllerTags.Find(name);
        if (ctrlTag != null) return ("", ctrlTag.Name, ctrlTag.DataTypeName);
        foreach (var prog in project.Controller.AllPrograms)
        {
            var t = prog.Tags.Find(name);
            if (t != null) return (prog.Name, t.Name, t.DataTypeName);
        }
        return null;
    }

    // ---------- plotting ----------

    private void OnPaint(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        var rect = _plot.ClientRectangle;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var bg = new SolidBrush(Color.White)) g.FillRectangle(bg, rect);
        if (rect.Width < 120 || rect.Height < 80) return;

        var plot = new Rectangle(rect.Left + 52, rect.Top + 10, rect.Width - 64, rect.Height - 44);

        // Value range across every visible point.
        double min = double.MaxValue, max = double.MinValue;
        bool any = false;
        foreach (var t in _traces)
            foreach (var p in t.Points)
            {
                any = true;
                if (p.Value < min) min = p.Value;
                if (p.Value > max) max = p.Value;
            }
        if (!any) { min = 0; max = 1; }
        if (max - min < 1e-9) { min -= 1; max += 1; }
        double pad = (max - min) * 0.06;
        min -= pad;
        max += pad;

        int seconds = Windows[_window.SelectedIndex].Seconds;
        var now = DateTime.Now;

        using var gridPen = new Pen(Color.FromArgb(228, 228, 228));
        using var textBrush = new SolidBrush(Color.FromArgb(95, 95, 95));

        // Horizontal grid + value labels.
        for (int i = 0; i <= 4; i++)
        {
            int y = plot.Top + (int)((double)i / 4 * plot.Height);
            g.DrawLine(gridPen, plot.Left, y, plot.Right, y);
            double val = max - (max - min) * i / 4.0;
            g.DrawString(val.ToString("G4"), _axisFont, textBrush, 4, y - 7);
        }
        // Vertical grid + time labels.
        for (int i = 0; i <= 6; i++)
        {
            int x = plot.Left + (int)((double)i / 6 * plot.Width);
            g.DrawLine(gridPen, x, plot.Top, x, plot.Bottom);
            var t = now.AddSeconds(-seconds * (6 - i) / 6.0);
            g.DrawString(t.ToString(seconds >= 120 ? "HH:mm" : "HH:mm:ss"), _axisFont, textBrush, x - 18, plot.Bottom + 5);
        }
        using (var border = new Pen(Color.FromArgb(165, 165, 165))) g.DrawRectangle(border, plot);

        // Traces.
        foreach (var trace in _traces)
        {
            if (trace.Points.Count == 0) continue;
            using var pen = new Pen(trace.Color, 2f);
            PointF? prev = null;
            foreach (var (time, value) in trace.Points)
            {
                float x = plot.Left + (float)((time - now).TotalSeconds + seconds) / seconds * plot.Width;
                float y = plot.Top + (float)((max - value) / (max - min)) * plot.Height;
                y = Math.Clamp(y, plot.Top, plot.Bottom);
                var cur = new PointF(x, y);
                if (prev != null) g.DrawLine(pen, prev.Value, cur);
                else if (trace.Points.Count == 1)
                {
                    using var dot = new SolidBrush(trace.Color);
                    g.FillEllipse(dot, x - 2, y - 2, 4, 4);
                }
                prev = cur;
            }
        }

        // Legend.
        int ly = plot.Top + 6;
        foreach (var trace in _traces)
        {
            using var pen = new Pen(trace.Color, 3f);
            g.DrawLine(pen, plot.Left + 10, ly + 6, plot.Left + 30, ly + 6);
            using var brush = new SolidBrush(trace.Color);
            g.DrawString(trace.Label, _axisFont, brush, plot.Left + 34, ly);
            ly += 17;
        }
    }
}