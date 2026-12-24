using OpenLogix5000.Core.Model;
using ProgramType = OpenLogix5000.Core.Model.Program;

namespace OpenLogix5000.App.Ui;

/// <summary>
/// Controller organizer: the Studio-5000-style tree (controller → tasks → programs → routines,
/// tag scopes, data types, AOIs, I/O). Double-click a routine to open the ladder/ST editor;
/// double-click a Tags node to open the tag editor for that scope.
/// </summary>
public sealed class OrganizerForm : Form
{
    private readonly TreeView _tree = new()
    {
        Dock = DockStyle.Fill,
        HideSelection = false,
        ShowLines = true,
        ShowPlusMinus = true,
        ShowRootLines = true,
    };

    public OrganizerForm()
    {
        Text = "Controller Organizer";
        ClientSize = new Size(420, 640);
        MinimumSize = new Size(280, 320);
        _tree.NodeMouseDoubleClick += OnNodeDoubleClick;
        Controls.Add(_tree);
        Rebuild();
    }

    public void Rebuild()
    {
        _tree.BeginUpdate();
        _tree.Nodes.Clear();
        var project = ProjectSession.Current.Project;
        if (project != null) BuildProject(project);
        _tree.EndUpdate();
        if (_tree.Nodes.Count > 0) _tree.Nodes[0].Expand();
    }

    private void BuildProject(Project project)
    {
        var ctrl = project.Controller;
        var root = new TreeNode($"{ctrl.Name}  [{ctrl.CatalogNumber}]") { Tag = new NodeInfo("Controller", ctrl) };
        _tree.Nodes.Add(root);

        // ---- Tasks ----
        var tasksNode = new TreeNode("Tasks") { Tag = new NodeInfo("Tasks", null) };
        root.Nodes.Add(tasksNode);
        foreach (var task in ctrl.Tasks.Order)
        {
            var taskNode = new TreeNode($"{task.Name}  ({Describe(task)})") { Tag = new NodeInfo("Task", task) };
            tasksNode.Nodes.Add(taskNode);
            foreach (var program in task.Programs.Order)
            {
                var programNode = new TreeNode($"{program.Name}{(program.Enabled ? "" : "  (disabled)")}")
                {
                    Tag = new NodeInfo("Program", program),
                };
                taskNode.Nodes.Add(programNode);

                var progTags = new TreeNode($"Tags  ({program.Tags.Count})") { Tag = new NodeInfo("Tags", program.Name) };
                programNode.Nodes.Add(progTags);

                foreach (var routine in program.Routines.Order)
                {
                    var routineNode = new TreeNode($"{routine.Name}  ({routine.Language})")
                    {
                        Tag = new NodeInfo("Routine", (program, routine)),
                    };
                    if (routine.Name == program.MainRoutineName)
                        routineNode.NodeFont = new Font(_tree.Font, FontStyle.Bold);
                    programNode.Nodes.Add(routineNode);
                }
            }
        }

        // ---- Tag scopes / types / AOIs ----
        root.Nodes.Add(new TreeNode($"Controller Tags  ({ctrl.ControllerTags.Count})") { Tag = new NodeInfo("Tags", "") });
        root.Nodes.Add(new TreeNode($"Data Types  ({ctrl.DataTypes.Count})") { Tag = new NodeInfo("DataTypes", null) });
        root.Nodes.Add(new TreeNode($"Add-On Instructions  ({ctrl.AddOnInstructions.Count})") { Tag = new NodeInfo("Aos", null) });
        root.Nodes.Add(new TreeNode("Fault Log") { Tag = new NodeInfo("Faults", null) });

        // ---- I/O ----
        var ioNode = new TreeNode("I/O Configuration") { Tag = new NodeInfo("Io", null) };
        root.Nodes.Add(ioNode);
        foreach (var module in ctrl.Io.LocalModules) AddModule(ioNode, module);
        if (ctrl.Io.ExpansionInterfaces.Count > 0)
        {
            var expNode = new TreeNode("Expansion I/O") { Tag = new NodeInfo("Io", null) };
            ioNode.Nodes.Add(expNode);
            foreach (var module in ctrl.Io.ExpansionInterfaces) AddModule(expNode, module);
        }
    }

    private static void AddModule(TreeNode parent, IoModule module)
    {
        var text = $"Slot {module.Slot}: {module.CatalogNumber}";
        if (!string.IsNullOrEmpty(module.Description)) text += $"  ({module.Description})";
        var node = new TreeNode(text) { Tag = new NodeInfo("Module", module) };
        parent.Nodes.Add(node);
        foreach (var child in module.Children) AddModule(node, child);
    }

    private static string Describe(OpenLogix5000.Core.Model.Task task) => task.Type switch
    {
        TaskType.Continuous => "Continuous",
        TaskType.Periodic => $"Periodic {task.RateMs} ms",
        TaskType.Exception => "Exception",
        TaskType.Motion => "Motion",
        _ => task.Type.ToString(),
    };

    private void OnNodeDoubleClick(object? sender, TreeNodeMouseClickEventArgs e)
    {
        if (e.Node.Tag is not NodeInfo info) return;
        var main = FindMainForm();
        if (main == null) return;

        switch (info.Kind)
        {
            case "Routine" when info.Payload is (ProgramType program, Routine routine):
                main.ShowRoutineEditor(program, routine);
                break;
            case "Tags":
                main.ShowTagEditor((string)info.Payload!);
                break;
            case "Controller":
                main.ShowControllerProperties();
                break;
            case "Module" when info.Payload is IoModule module:
                main.ShowModuleProperties(module);
                break;
            case "DataTypes":
                UdtEditorForm.ShowFor(main);
                break;
            case "Aos":
                AoiEditorForm.ShowFor(main);
                break;
            case "Faults":
                main.ShowFaultLog();
                break;
        }
    }

    private static MainForm? FindMainForm() =>
        Application.OpenForms.OfType<Form>().FirstOrDefault(f => f is MainForm) as MainForm;

    private sealed record NodeInfo(string Kind, object? Payload);
}