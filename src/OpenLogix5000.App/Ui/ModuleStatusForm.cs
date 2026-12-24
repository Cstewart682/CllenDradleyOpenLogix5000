using OpenLogix5000.Core.Execution;
using OpenLogix5000.Core.Model;

namespace OpenLogix5000.App.Ui;

/// <summary>
/// Module status diagnostics (Studio 5000 "Module Status" equivalent): the configured I/O tree —
/// controller slot, local chassis modules, expansion interfaces and their remote modules — with a
/// per-module health verdict. Offline the tree shows configuration only; online, every mapping is
/// checked against the project's tag database (a mapping whose tag does not exist reports a Minor
/// fault) and mapped values are read live from the connected session when available.
/// </summary>
public sealed class ModuleStatusForm : Form
{
    private readonly TreeView _tree = new()
    {
        Dock = DockStyle.Fill,
        HideSelection = false,
        ShowLines = true,
    };
    private readonly TextBox _details = new()
    {
        Dock = DockStyle.Fill,
        Multiline = true,
        ReadOnly = true,
        ScrollBars = ScrollBars.Vertical,
        Font = new Font("Consolas", 9F),
        BackColor = SystemColors.Window,
    };
    private readonly Label _summary = new() { Dock = DockStyle.Bottom, AutoSize = false, Height = 24, Text = "" };

    public ModuleStatusForm()
    {
        Text = "Module Status";
        ClientSize = new Size(860, 520);
        MinimumSize = new Size(560, 320);

        var bar = new ToolStrip { Dock = DockStyle.Top, GripStyle = ToolStripGripStyle.Hidden };
        bar.Items.Add(new ToolStripButton("Refresh", null, (_, _) => Rebuild()) { DisplayStyle = ToolStripItemDisplayStyle.Text });

        var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Vertical, SplitterDistance = 420 };
        split.Panel1.Controls.Add(_tree);
        split.Panel2.Controls.Add(_details);

        _tree.AfterSelect += (_, _) => ShowDetails(_tree.SelectedNode?.Tag as IoModule);
        _tree.NodeMouseDoubleClick += (_, e) =>
        {
            if (e.Node.Tag is IoModule module)
                (Application.OpenForms.OfType<Form>().FirstOrDefault(f => f is MainForm) as MainForm)
                    ?.ShowModuleProperties(module);
        };

        Controls.Add(split);
        Controls.Add(bar);
        Controls.Add(_summary);

        Rebuild();
    }

    private void Rebuild()
    {
        _tree.BeginUpdate();
        _tree.Nodes.Clear();
        var project = ProjectSession.Current.Project;
        if (project == null)
        {
            _summary.Text = "No project open.";
            _tree.EndUpdate();
            return;
        }

        var controller = project.Controller;
        var chassis = controller.Io;
        int faults = 0, minors = 0;

        var root = _tree.Nodes.Add($"Chassis ({controller.CatalogNumber}, {Math.Max(1, controller.ChassisSize)} slots)");
        root.Tag = null;

        var ctrlNode = root.Nodes.Add($"Slot {controller.Slot} — {controller.Name} [{controller.CatalogNumber}]");
        ctrlNode.Tag = null;
        ctrlNode.ForeColor = ProjectSession.Current.IsOnline ? Color.Green : Color.Gray;

        foreach (var module in chassis.LocalModules)
        {
            var status = ModuleStatus(module);
            if (status.StartsWith("Minor")) minors++;
            var node = root.Nodes.Add(Describe(module) + "  —  " + status);
            node.Tag = module;
            node.ForeColor = StatusColor(status);
            AddChildren(node, module, ref faults, ref minors);
        }

        foreach (var exp in chassis.ExpansionInterfaces)
        {
            var status = ModuleStatus(exp);
            if (status.StartsWith("Minor")) minors++;
            var node = root.Nodes.Add($"Expansion — {Describe(exp)}  —  " + status);
            node.Tag = exp;
            node.ForeColor = StatusColor(status);
            AddChildren(node, exp, ref faults, ref minors);
        }

        root.ExpandAll();
        _tree.EndUpdate();
        _summary.Text = ProjectSession.Current.IsOnline
            ? $"{chassis.LocalModules.Count + chassis.ExpansionInterfaces.Count} module(s) configured — {minors} minor, {faults} fault."
            : "OFFLINE — configuration only (go online for health diagnostics).";
    }

    private void AddChildren(TreeNode parent, IoModule module, ref int faults, ref int minors)
    {
        foreach (var child in module.Children)
        {
            var status = ModuleStatus(child);
            if (status.StartsWith("Minor")) minors++;
            if (status.StartsWith("Fault")) faults++;
            var node = parent.Nodes.Add(Describe(child) + "  —  " + status);
            node.Tag = child;
            node.ForeColor = StatusColor(status);
            AddChildren(node, child, ref faults, ref minors);
        }
    }

    private static string Describe(IoModule m) =>
        $"Slot {m.Slot} — {m.CatalogNumber}{(string.IsNullOrEmpty(m.Description) ? "" : $" ({m.Description})")}";

    /// <summary>Health verdict for one module: offline → configuration only; online → OK unless a
    /// mapping points at a tag that does not exist in the project (Minor fault).</summary>
    private static string ModuleStatus(IoModule m)
    {
        if (!ProjectSession.Current.IsOnline) return "Offline";
        var missing = m.Mappings.Where(mp => FindTag(mp.TagName) == null).Select(mp => mp.TagName).ToList();
        return missing.Count == 0
            ? "OK"
            : $"Minor — mapping tag(s) missing: {string.Join(", ", missing)}";
    }

    private static Color StatusColor(string status) => status switch
    {
        "OK" => Color.Green,
        _ when status.StartsWith("Minor") => Color.DarkOrange,
        _ when status.StartsWith("Fault") => Color.Red,
        _ => Color.Gray,
    };

    private static Tag? FindTag(string path)
    {
        var p = ProjectSession.Current.Project;
        if (p == null || string.IsNullOrWhiteSpace(path)) return null;
        int colon = path.IndexOf(':');
        if (colon > 0)
        {
            var programName = path[..colon];
            var tagName = path[(colon + 1)..];
            return p.Controller.AllPrograms.FirstOrDefault(pr => pr.Name == programName)?.Tags.Find(tagName);
        }
        return p.Controller.ControllerTags.Find(path);
    }

    private void ShowDetails(IoModule? module)
    {
        var sb = new System.Text.StringBuilder();
        if (module == null)
        {
            _details.Text = "Select a module for details.";
            return;
        }

        sb.AppendLine($"Slot:         {module.Slot}");
        sb.AppendLine($"Catalog:      {module.CatalogNumber}");
        if (!string.IsNullOrEmpty(module.Description)) sb.AppendLine($"Description:  {module.Description}");
        if (!string.IsNullOrEmpty(module.Comment)) sb.AppendLine($"Comment:      {module.Comment}");
        sb.AppendLine($"Status:       {ModuleStatus(module)}");

        if (module.Parameters.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("Parameters:");
            foreach (var kv in module.Parameters) sb.AppendLine($"  {kv.Key} = {kv.Value}");
        }

        if (module.Mappings.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("I/O mappings:");
            TagMemory? mem = ProjectSession.Current.Simulator?.Memory;
            foreach (var mp in module.Mappings)
            {
                sb.AppendLine($"  {mp.Direction,-6} {mp.DataType,-8} offset {mp.Offset,3} size {mp.Size,2}  tag {mp.TagName}");
                if (mem != null)
                {
                    var live = ReadLive(mem, mp.TagName);
                    if (live != null) sb.AppendLine($"         live value: {live}");
                }
            }
        }

        _details.Text = sb.ToString();
    }

    /// <summary>Read a mapped tag's current value from the connected simulator memory (best effort).</summary>
    private static string? ReadLive(TagMemory mem, string tagPath)
    {
        try
        {
            int colon = tagPath.IndexOf(':');
            var name = colon > 0 ? tagPath[(colon + 1)..] : tagPath;
            var scope = colon > 0 ? tagPath[..colon] : null;
            var r = scope == null ? mem.Resolve(name, null) : mem.Resolve(name, scope);
            if (!r.IsValid || r.Instance == null) return null;
            return r.Instance.DataTypeName.Trim().ToUpperInvariant() switch
            {
                "DINT" or "UDINT" => mem.GetDint(r).ToString(),
                "REAL" => mem.GetReal(r).ToString("R"),
                "INT" => mem.GetInt(r).ToString(),
                "BOOL" => mem.GetBool(r) ? "1" : "0",
                "STRING" => mem.GetString(r).Text,
                _ => Convert.ToHexString(r.Instance.Data, r.Offset, Math.Min(4, r.Instance.Data.Length - r.Offset)),
            };
        }
        catch { return null; }
    }
}