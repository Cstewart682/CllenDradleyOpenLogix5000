using System.Collections;

namespace OpenLogix5000.Core.Model;

/// <summary>Project-level metadata (the Studio 5000 "Properties" dialog fields).</summary>
public sealed class ProjectInfo
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string Author { get; set; } = "";
    public string Revision { get; set; } = "1.0";
    public DateTime Created { get; set; } = DateTime.Now;
    public DateTime Modified { get; set; } = DateTime.Now;
    public string? Notes { get; set; }
}

/// <summary>
/// The controller object — Studio 5000's root organizer node. Owns tasks, programs,
/// controller-scoped tags, data types, add-on instructions and the I/O module tree.
/// </summary>
public sealed class Controller
{
    public string Name { get; set; } = "Controller";
    public string CatalogNumber { get; set; } = "1756-L83E";
    public string Description { get; set; } = "";

    /// <summary>Firmware major/minor revision (e.g. 33.011 for Studio 5000 v39-era firmware).</summary>
    public int MajorRevision { get; set; } = 33;
    public int MinorRevision { get; set; } = 11;

    /// <summary>Chassis slot the controller occupies (0 = embedded/local Ethernet controllers).</summary>
    public int Slot { get; set; } = 0;

    /// <summary>Chassis size in slots (1756-A10 = 10, etc.). 0 = not applicable.</summary>
    public int ChassisSize { get; set; } = 10;

    /// <summary>Keyswitch emulation: Studio can override the physical keyswitch when going online.</summary>
    public KeyswitchEmulation Keyswitch { get; set; } = KeyswitchEmulation.Auto;

    /// <summary>Ethernet interface address of the controller (blank = use discovered/Who-Active value).</summary>
    public string EthernetAddress { get; set; } = "";
    public string EthernetSubnetMask { get; set; } = "255.255.255.0";

    /// <summary>GuardLogix / safety flag (safety projects are out of scope for editing; modeled for fidelity).</summary>
    public bool IsSafety { get; set; }

    public ProjectInfo Info { get; } = new();

    public TaskCollection Tasks { get; } = new();
    public TagCollection ControllerTags { get; } = new();
    public DataTypeCollection DataTypes { get; } = new();
    public AddOnInstructionCollection AddOnInstructions { get; } = new();
    public ModuleTree Io { get; } = new();

    public Task? FindTask(string name) => Tasks.Find(name);
    public IEnumerable<Program> AllPrograms => Tasks.SelectMany(t => t.Programs.Order);

    public Program? FindProgram(string name)
    {
        foreach (var p in AllPrograms)
            if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)) return p;
        return null;
    }

    public Controller Clone()
    {
        var c = (Controller)MemberwiseClone();
        // Deep-clone the owned collections so a backup copy is independent.
        var clone = new Controller
        {
            Name = Name,
            CatalogNumber = CatalogNumber,
            Description = Description,
            MajorRevision = MajorRevision,
            MinorRevision = MinorRevision,
            Slot = Slot,
            ChassisSize = ChassisSize,
            Keyswitch = Keyswitch,
            EthernetAddress = EthernetAddress,
            EthernetSubnetMask = EthernetSubnetMask,
            IsSafety = IsSafety,
        };
        clone.Info.Name = Info.Name;
        clone.Info.Description = Info.Description;
        clone.Info.Author = Info.Author;
        clone.Info.Revision = Info.Revision;
        clone.Info.Created = Info.Created;
        clone.Info.Modified = Info.Modified;
        clone.Info.Notes = Info.Notes;
        foreach (var t in Tasks) clone.Tasks.Add(t.Clone());
        foreach (var tag in ControllerTags) clone.ControllerTags.Add(tag.Clone());
        foreach (var dt in DataTypes) clone.DataTypes.Add(dt.Clone());
        foreach (var aoi in AddOnInstructions) clone.AddOnInstructions.Add(aoi.Clone());
        clone.Io.LoadFrom(Io);
        return clone;
    }
}

public enum KeyswitchEmulation
{
    /// <summary>Follow the physical keyswitch (Studio default).</summary>
    Auto,
    /// <summary>Emulate Program mode regardless of physical key.</summary>
    Program,
    /// <summary>Emulate Run mode.</summary>
    Run,
}

/// <summary>A task: continuous, periodic (rate) or exception (motion/event) — Studio's Task types.</summary>
public sealed class Task
{
    public string Name { get; set; } = "MainTask";
    public TaskType Type { get; set; } = TaskType.Continuous;

    /// <summary>Periodic rate in milliseconds (Periodic tasks only).</summary>
    public int RateMs { get; set; } = 10;

    public string Description { get; set; } = "";

    /// <summary>Studio task priority (L5X Task@Priority; Studio default 10).</summary>
    public int Priority { get; set; } = 10;

    /// <summary>Task watchdog time in milliseconds (L5X Task@Watchdog; Studio default 500).</summary>
    public int WatchdogMs { get; set; } = 500;

    /// <summary>L5X Task@DisableUpdateOutputs — hold output-image updates for this task.</summary>
    public bool DisableUpdateOutputs { get; set; }

    /// <summary>L5X Task@InhibitTask — Studio: an inhibited task does not execute its programs.</summary>
    public bool InhibitTask { get; set; }

    public ProgramCollection Programs { get; } = new();

    public Program? FindProgram(string name) => Programs.Find(name);

    public Task Clone()
    {
        var t = new Task
        {
            Name = Name,
            Type = Type,
            RateMs = RateMs,
            Description = Description,
            Priority = Priority,
            WatchdogMs = WatchdogMs,
            DisableUpdateOutputs = DisableUpdateOutputs,
            InhibitTask = InhibitTask,
        };
        foreach (var p in Programs) t.Programs.Add(p.Clone());
        return t;
    }
}

public enum TaskType
{
    Continuous,
    Periodic,
    Exception,
    Motion, // coordinate-system motion tasks (modeled; motion logic is add-on driven)
}

/// <summary>A program: routines + program-scoped tags, scheduled by its task.</summary>
public sealed class Program
{
    public string Name { get; set; } = "MainProgram";
    public string MainRoutineName { get; set; } = "MainRoutine";
    public string Description { get; set; } = "";

    /// <summary>Studio: "Inhibit/Enable" execution state of the program.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>When true the program scans even if the previous scan overran (Studio: "Disable" overrun? — modeled).</summary>
    public bool InhibitDefault { get; set; }

    public RoutineCollection Routines { get; } = new();
    public TagCollection Tags { get; } = new();

    public Routine? MainRoutine => Routines.Find(MainRoutineName);
    public Routine? FindRoutine(string name) => Routines.Find(name);

    public Program Clone()
    {
        var p = new Program
        {
            Name = Name,
            MainRoutineName = MainRoutineName,
            Description = Description,
            Enabled = Enabled,
            InhibitDefault = InhibitDefault,
        };
        foreach (var r in Routines) p.Routines.Add(r.Clone());
        foreach (var t in Tags) p.Tags.Add(t.Clone());
        return p;
    }
}

/// <summary>Language of a routine.</summary>
public enum RoutineLanguage
{
    Ladder,
    StructuredText,
    FunctionBlock,
    SFC, // sequence (add-on based in real Studio; modeled for organizer fidelity)
}

public sealed class Routine
{
    public string Name { get; set; } = "MainRoutine";
    public RoutineLanguage Language { get; set; } = RoutineLanguage.Ladder;
    public string Description { get; set; } = "";
    public bool Protected { get; set; }

    /// <summary>Ladder content (null for non-ladder routines).</summary>
    public LadderContent? Ladder { get; set; }

    /// <summary>Structured text / FBD / SFC source (null for ladder).</summary>
    public string? TextSource { get; set; }

    /// <summary>SFC chart content (null for non-SFC routines). Update 52: the step/transition data
    /// model that backs SFC execution, EOT/SFP/SFR and the SFC_STEP tag type.</summary>
    public SfcChart? Sfc { get; set; }

    /// <summary>FBD (function block diagram) content (null for non-FBD routines). Update 67: a graph of
    /// blocks + wires that backs FBD execution. Mirrors the v38 XSD FBDContentType (Block/Wire/IRef/ORef);
    /// the linear evaluation order + simplified wiring are flagged in HARDWARE_PENDING.</summary>
    public FbdContent? Fbd { get; set; }

    public Routine Clone()
    {
        var r = new Routine
        {
            Name = Name,
            Language = Language,
            Description = Description,
            Protected = Protected,
            TextSource = TextSource,
            Ladder = Ladder?.Clone(),
            Sfc = Sfc?.Clone(),
            Fbd = Fbd?.Clone(),
        };
        return r;
    }
}

// ================= FBD (Function Block Diagram) data model — Update 67 =================
// Studio 5000 FBD routines are graphs of BLOCKS connected by WIRES. A block is an instruction instance
// (mnemonic + operands) placed at an (X,Y); a wire connects one block's output pin to another block's
// input pin. Execution evaluates blocks in dependency order, feeding wired outputs into inputs. The v38
// XSD FBDContentType models this as <Block>/<Wire>/<IRef>/<ORef> under <Sheet>; this is a faithful-but-
// minimal substrate (blocks + wires, list order = evaluation order) flagged PENDING VERIFICATION.

/// <summary>One FBD block: an instruction instance at a canvas position with its operand/pin values.</summary>
public sealed class FbdBlock
{
    /// <summary>Stable id used by wires to reference this block (matches the XSD Block/@ID).</summary>
    public int Id { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
    /// <summary>Instruction mnemonic (XSD Block/@Type), e.g. "TON", "ADD".</summary>
    public string Mnemonic { get; set; } = "";
    /// <summary>Operand/pin values in pin order (XSD Block/@Operand is a comma list; we keep them split).</summary>
    public List<string> Operands { get; } = new();
    public FbdBlock Clone()
    {
        var b = new FbdBlock { Id = Id, X = X, Y = Y, Mnemonic = Mnemonic };
        foreach (var o in Operands) b.Operands.Add(o);
        return b;
    }
}

/// <summary>One FBD wire: connects a source block's output pin to a target block's input pin
/// (XSD FBD_WireType FromID/FromParam -> ToID/ToParam).</summary>
public sealed class FbdWire
{
    public int FromId { get; set; }
    /// <summary>Source output pin index ("" = the block's default/only output).</summary>
    public string FromParam { get; set; } = "";
    public int ToId { get; set; }
    /// <summary>Target input pin index ("" = the block's default/only input).</summary>
    public string ToParam { get; set; } = "";
    public FbdWire Clone() => new() { FromId = FromId, FromParam = FromParam, ToId = ToId, ToParam = ToParam };
}

/// <summary>An FBD routine's content: an ordered list of blocks + the wires between them. List order is
/// the evaluation order (a faithful-but-minimal stand-in for full dependency sorting).</summary>
public sealed class FbdContent
{
    public List<FbdBlock> Blocks { get; } = new();
    public List<FbdWire> Wires { get; } = new();
    public FbdContent Clone()
    {
        var c = new FbdContent();
        foreach (var b in Blocks) c.Blocks.Add(b.Clone());
        foreach (var w in Wires) c.Wires.Add(w.Clone());
        return c;
    }
}

// ================= SFC (Sequential Function Chart) data model — Update 52, branching Update 69 =================
// Studio 5000 SFC routines are graphs of STEPS and TRANSITIONS. A step holds action(s); a transition
// holds a condition. Execution: the chart starts at its initial step; when the active step's
// outgoing transition condition is true, the step completes (its actions stop) and the next step
// activates. The official instruction surface captured in docs\raw-help is EOT (set/return a
// transition state bit), SFP (pause/resume an SFC routine; fault 4/85 if not SFC) and SFR (reset an
// SFC routine to a target step; faults 4/85 / 4/89). Update 69 adds the v38-XSD branching surface:
// <Branch> (Selection = one leg taken / Simultaneous = all legs active), <Leg>, <DirectedLink>
// (explicit element-to-element connections that override the linear default) and <Stop>. Branch
// semantics beyond the linear substrate remain PENDING VERIFICATION in HARDWARE_PENDING.

/// <summary>One SFC step: a name, the action rung(s) executed while the step is active, and the
/// step's "step tag" (SFC_STEP) used by SFR to address it.</summary>
public sealed class SfcStep
{
    /// <summary>Update 69: stable element id (the L5X Step/@ID). 0 = auto-assign by position
    /// (index + 1, matching the writer's scheme). Directed links and branches reference this id.</summary>
    public int Id { get; set; }
    public string Name { get; set; } = "";
    /// <summary>Action logic executed while this step is active (ladder rungs as text lines, or
    /// null when the step is action-less). The engine evaluates each line as a rung.</summary>
    public List<string> Actions { get; } = new();
    /// <summary>The SFC_STEP tag name bound to this step (SFR targets it). Empty = unnamed.</summary>
    public string StepTag { get; set; } = "";
    public SfcStep Clone()
    {
        var s = new SfcStep { Id = Id, Name = Name, StepTag = StepTag };
        foreach (var a in Actions) s.Actions.Add(a);
        return s;
    }
}

/// <summary>One SFC transition: a condition rung evaluated while its preceding step is active.
/// When the condition is true the step completes and the chart advances.</summary>
public sealed class SfcTransition
{
    /// <summary>Update 69: stable element id (the L5X Transition/@ID). 0 = auto-assign by position
    /// (Steps.Count + index + 1, matching the writer's scheme).</summary>
    public int Id { get; set; }
    /// <summary>Condition rung text evaluated for the transition (single rung line).</summary>
    public string Condition { get; set; } = "";
    /// <summary>Optional transition action rung(s) (executed once when the transition fires).</summary>
    public List<string> Actions { get; } = new();
    /// <summary>The EOT state bit tag (0 = executing, 1 = completed) when the transition uses EOT.</summary>
    public string StateBitTag { get; set; } = "";
    public SfcTransition Clone()
    {
        var t = new SfcTransition { Id = Id, Condition = Condition, StateBitTag = StateBitTag };
        foreach (var a in Actions) t.Actions.Add(a);
        return t;
    }
}

/// <summary>Update 69: SFC branch type (v38 XSD SFCBranchTypeEnum). Selection = exactly one leg is
/// taken (first true condition, in leg order); Simultaneous = every leg whose condition is true
/// becomes active at the same time (parallel branches).</summary>
public enum SfcBranchKind
{
    Selection,
    Simultaneous,
}

/// <summary>Update 69: SFC branch flow (v38 XSD SFCBranchFlowEnum). Diverge = one point splits into
/// several legs; Converge = several legs merge into one point.</summary>
public enum SfcBranchFlow
{
    Diverge,
    Converge,
}

/// <summary>Update 69: one leg of an SFC branch — a path leaving (Diverge) or entering (Converge)
/// the branch point. <see cref="TargetId"/> is the id of the element the leg leads to (a step, a
/// transition, or a stop); <see cref="Forced"/> mirrors the XSD SFCLegForceEnum (a forced leg never
/// fires). The v38 XSD Leg carries only ID/Force; the target binding is the OpenLogix5000 extension
/// documented in HARDWARE_PENDING.</summary>
public sealed class SfcLeg
{
    public int Id { get; set; }
    /// <summary>Id of the element this leg leads to (step/transition/stop). 0 = unbound.</summary>
    public int TargetId { get; set; }
    /// <summary>True when the leg is forced false (XSD SFCLegForceEnum "FALSE") — it never fires.</summary>
    public bool Forced { get; set; }
    public SfcLeg Clone() => new() { Id = Id, TargetId = TargetId, Forced = Forced };
}

/// <summary>Update 69: an SFC branch point (v38 XSD SFCBranchType). <see cref="SourceId"/> is the id
/// of the step/transition the branch hangs off (Diverge) or merges into (Converge); the legs carry
/// the per-leg targets. Selection branches take the first true leg; Simultaneous branches activate
/// every true leg (parallel execution). The SourceId binding is the OpenLogix5000 extension (the XSD
/// Branch has no source attribute); on L5X round-trip the connectivity is also emitted as
/// DirectedLink elements so standard readers keep the graph.</summary>
public sealed class SfcBranch
{
    public int Id { get; set; }
    /// <summary>Id of the step/transition this branch diverges from or converges into.</summary>
    public int SourceId { get; set; }
    public SfcBranchKind Kind { get; set; } = SfcBranchKind.Selection;
    public SfcBranchFlow Flow { get; set; } = SfcBranchFlow.Diverge;
    public List<SfcLeg> Legs { get; } = new();
    public SfcBranch Clone()
    {
        var b = new SfcBranch { Id = Id, SourceId = SourceId, Kind = Kind, Flow = Flow };
        foreach (var l in Legs) b.Legs.Add(l.Clone());
        return b;
    }
}

/// <summary>Update 69: an explicit directed connection between two chart elements (v38 XSD
/// SFCDLinkType FromID/ToID). A link from a step overrides that step's default linear successor:
/// when the step's outgoing transition fires, each link target becomes active per the branch kind.
/// A link from a transition routes that transition's fire to the target element.</summary>
public sealed class SfcDirectedLink
{
    public int FromId { get; set; }
    public int ToId { get; set; }
    public SfcDirectedLink Clone() => new() { FromId = FromId, ToId = ToId };
}

/// <summary>Update 69: an SFC stop element (v38 XSD SFCStopType) — a leg that terminates the chart
/// at a named point instead of advancing to another step.</summary>
public sealed class SfcStop
{
    public int Id { get; set; }
    public string Operand { get; set; } = "";
    public SfcStop Clone() => new() { Id = Id, Operand = Operand };
}

/// <summary>An SFC chart: an ordered list of steps, each followed by the transition that leaves it
/// (the last step's transition may be empty = end), plus the Update-69 branching surface: branches
/// (selection/simultaneous, diverge/converge), directed links and stops. Runtime state (active step
/// set, paused flag) lives in SfcChartState and is owned by the scan engine.</summary>
public sealed class SfcChart
{
    public List<SfcStep> Steps { get; } = new();
    public List<SfcTransition> Transitions { get; } = new();
    /// <summary>Update 69: branch points (selection/simultaneous).</summary>
    public List<SfcBranch> Branches { get; } = new();
    /// <summary>Update 69: explicit element-to-element connections overriding the linear default.</summary>
    public List<SfcDirectedLink> Links { get; } = new();
    /// <summary>Update 69: stop elements (leg terminators).</summary>
    public List<SfcStop> Stops { get; } = new();

    /// <summary>Update 69: effective id of a step (Id when set, else position + 1 — the writer's
    /// scheme). Used by links/branches to address elements.</summary>
    public int StepIdAt(int index) => index >= 0 && index < Steps.Count && Steps[index].Id != 0
        ? Steps[index].Id
        : index + 1;

    /// <summary>Update 69: effective id of a transition (Id when set, else Steps.Count + position + 1
    /// — the writer's scheme, so steps and transitions share one id space like the L5X file).</summary>
    public int TransitionIdAt(int index) => index >= 0 && index < Transitions.Count && Transitions[index].Id != 0
        ? Transitions[index].Id
        : Steps.Count + index + 1;

    /// <summary>Update 69: finds a step by effective id. Returns -1 when absent.</summary>
    public int FindStepByEffectiveId(int id)
    {
        for (int i = 0; i < Steps.Count; i++) if (StepIdAt(i) == id) return i;
        return -1;
    }

    /// <summary>Update 69: finds a transition by effective id. Returns -1 when absent.</summary>
    public int FindTransitionByEffectiveId(int id)
    {
        for (int i = 0; i < Transitions.Count; i++) if (TransitionIdAt(i) == id) return i;
        return -1;
    }

    public SfcChart Clone()
    {
        var c = new SfcChart();
        foreach (var s in Steps) c.Steps.Add(s.Clone());
        foreach (var t in Transitions) c.Transitions.Add(t.Clone());
        foreach (var b in Branches) c.Branches.Add(b.Clone());
        foreach (var l in Links) c.Links.Add(l.Clone());
        foreach (var s in Stops) c.Stops.Add(s.Clone());
        return c;
    }
}

/// <summary>Per-chart runtime state owned by the ScanEngine (not part of the saved project): the
/// active step set (Update 69: a chart can have several active steps at once when a Simultaneous
/// branch is open), the paused flag (SFP), and the executing/completed transition state bits.</summary>
public sealed class SfcChartState
{
    /// <summary>Update 69: the set of active step indices. Linear charts hold exactly one entry;
    /// a Simultaneous branch can hold several (parallel legs). Kept sorted for determinism.</summary>
    public List<int> ActiveSteps { get; } = new();

    /// <summary>The first active step index (linear position). -1 when nothing is active. Setting it
    /// replaces the active set with a single step (SFR reset semantics).</summary>
    public int ActiveStep
    {
        get => ActiveSteps.Count > 0 ? ActiveSteps[0] : -1;
        set
        {
            ActiveSteps.Clear();
            if (value >= 0) ActiveSteps.Add(value);
        }
    }

    public bool Paused { get; set; }
    /// <summary>Transition state bits keyed by transition index (EOT: 0 = executing, 1 = completed).</summary>
    public Dictionary<int, bool> TransitionState { get; } = new();
    /// <summary>Update 69: converge-merge arrival counters keyed by target step index — a Converge
    /// step activates only when every incoming parallel leg has arrived.</summary>
    public Dictionary<int, int> PendingMerges { get; } = new();
    public SfcChartState Clone()
    {
        var s = new SfcChartState { Paused = Paused };
        foreach (var a in ActiveSteps) s.ActiveSteps.Add(a);
        foreach (var kv in TransitionState) s.TransitionState[kv.Key] = kv.Value;
        foreach (var kv in PendingMerges) s.PendingMerges[kv.Key] = kv.Value;
        return s;
    }
}

/// <summary>I/O module tree node: chassis, local modules, expansion interfaces and their modules.</summary>
public sealed class IoModule
{
    public int Slot { get; set; }
    public string CatalogNumber { get; set; } = "";
    public string? Description { get; set; }
    public string? Comment { get; set; }

    // ---- L5X module identity / topology (Update 60) ----
    /// <summary>L5X <c>Name</c> attribute (e.g. "Local_Mod_2", "L1M1"). Empty for hand-built modules.</summary>
    public string ModuleName { get; set; } = "";
    /// <summary>L5X <c>Vendor</c> (decimal vendor id; 1 = Rockwell Automation).</summary>
    public int Vendor { get; set; } = 1;
    /// <summary>L5X <c>ProductType</c>.</summary>
    public int ProductType { get; set; }
    /// <summary>L5X <c>ProductCode</c>.</summary>
    public int ProductCode { get; set; }
    /// <summary>L5X <c>Major</c> revision.</summary>
    public int MajorRevision { get; set; } = 1;
    /// <summary>L5X <c>Minor</c> revision.</summary>
    public int MinorRevision { get; set; }
    /// <summary>Connection port type the module hangs off ("ICP", "Ethernet", "PointIO", "Flex", "RIOChassis", "5094", ...).</summary>
    public string PortType { get; set; } = "";
    /// <summary>L5X <c>ParentModule</c> name this module is plugged into ("Local" = the controller chassis).</summary>
    public string ParentModule { get; set; } = "";
    /// <summary>L5X <c>ParentModPortId</c> (port id on the parent this module connects to).</summary>
    public int ParentModPortId { get; set; } = 1;
    /// <summary>L5X <c>Inhibited</c>.</summary>
    public bool Inhibited { get; set; }
    /// <summary>L5X <c>MajorFault</c>.</summary>
    public bool MajorFault { get; set; }
    /// <summary>EKey state ("ExactMatch", "CompatibleMatch", ...); empty when absent.</summary>
    public string EKeyState { get; set; } = "";

    /// <summary>Module-specific parameters as key/value pairs (Studio's Module Properties "Connection"/"List" params).</summary>
    public Dictionary<string, string> Parameters { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Child modules (an expansion interface's remote chassis, or a nested rack).</summary>
    public List<IoModule> Children { get; } = new();

    /// <summary>Produced/Consumed connection tags (Studio I/O mapping).</summary>
    public List<IoMapping> Mappings { get; } = new();

    public IoModule Clone()
    {
        var m = new IoModule
        {
            Slot = Slot,
            CatalogNumber = CatalogNumber,
            Description = Description,
            Comment = Comment,
            ModuleName = ModuleName,
            Vendor = Vendor,
            ProductType = ProductType,
            ProductCode = ProductCode,
            MajorRevision = MajorRevision,
            MinorRevision = MinorRevision,
            PortType = PortType,
            ParentModule = ParentModule,
            ParentModPortId = ParentModPortId,
            Inhibited = Inhibited,
            MajorFault = MajorFault,
            EKeyState = EKeyState,
        };
        foreach (var kv in Parameters) m.Parameters[kv.Key] = kv.Value;
        foreach (var c in Children) m.Children.Add(c.Clone());
        foreach (var mp in Mappings) m.Mappings.Add(mp.Clone());
        return m;
    }
}

/// <summary>An I/O-to-tag mapping (e.g. 1734 point input -> tag).</summary>
public sealed class IoMapping
{
    public string Direction { get; set; } = "Input"; // Input | Output
    public string TagName { get; set; } = "";
    public int Offset { get; set; }
    public int Size { get; set; }
    public string DataType { get; set; } = "DINT";

    public IoMapping Clone() => (IoMapping)MemberwiseClone();
}

/// <summary>The controller's I/O configuration root (local chassis + expansion networks).</summary>
public sealed class ModuleTree
{
    public List<IoModule> LocalModules { get; } = new();

    /// <summary>Expansion interfaces (1734-AENT POINT, 1756-DLR, 5069-... etc.) modeled as children of root.</summary>
    public List<IoModule> ExpansionInterfaces { get; } = new();

    public void LoadFrom(ModuleTree other)
    {
        LocalModules.Clear();
        ExpansionInterfaces.Clear();
        foreach (var m in other.LocalModules) LocalModules.Add(m.Clone());
        foreach (var e in other.ExpansionInterfaces) ExpansionInterfaces.Add(e.Clone());
    }
}

// ---------- collection helpers ----------

public sealed class TaskCollection : IEnumerable<Task>
{
    private readonly Dictionary<string, Task> _map = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<Task> _order = new();
    public IReadOnlyList<Task> Order => _order;
    public int Count => _order.Count;
    public Task? this[string name] => _map.TryGetValue(name, out var t) ? t : null;
    public Task? Find(string name) => _map.TryGetValue(name, out var t) ? t : null;
    public bool Contains(string name) => _map.ContainsKey(name);

    public void Add(Task task)
    {
        if (_map.ContainsKey(task.Name)) throw new InvalidOperationException($"Task '{task.Name}' exists.");
        _map.Add(task.Name, task);
        _order.Add(task);
    }

    public bool Remove(string name)
    {
        if (!_map.Remove(name, out var t)) return false;
        _order.Remove(t);
        return true;
    }

    public IEnumerator<Task> GetEnumerator() => _order.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

public sealed class ProgramCollection : IEnumerable<Program>
{
    private readonly Dictionary<string, Program> _map = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<Program> _order = new();
    public IReadOnlyList<Program> Order => _order;
    public int Count => _order.Count;
    public Program? this[string name] => _map.TryGetValue(name, out var p) ? p : null;
    public Program? Find(string name) => _map.TryGetValue(name, out var p) ? p : null;
    public bool Contains(string name) => _map.ContainsKey(name);

    public void Add(Program program)
    {
        if (_map.ContainsKey(program.Name)) throw new InvalidOperationException($"Program '{program.Name}' exists.");
        _map.Add(program.Name, program);
        _order.Add(program);
    }

    public bool Remove(string name)
    {
        if (!_map.Remove(name, out var p)) return false;
        _order.Remove(p);
        return true;
    }

    public IEnumerator<Program> GetEnumerator() => _order.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

public sealed class RoutineCollection : IEnumerable<Routine>
{
    private readonly Dictionary<string, Routine> _map = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<Routine> _order = new();
    public IReadOnlyList<Routine> Order => _order;
    public int Count => _order.Count;
    public Routine? this[string name] => _map.TryGetValue(name, out var r) ? r : null;
    public Routine? Find(string name) => _map.TryGetValue(name, out var r) ? r : null;
    public bool Contains(string name) => _map.ContainsKey(name);

    public void Add(Routine routine)
    {
        if (_map.ContainsKey(routine.Name)) throw new InvalidOperationException($"Routine '{routine.Name}' exists.");
        _map.Add(routine.Name, routine);
        _order.Add(routine);
    }

    public bool Remove(string name)
    {
        if (!_map.Remove(name, out var r)) return false;
        _order.Remove(r);
        return true;
    }

    public IEnumerator<Routine> GetEnumerator() => _order.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

public sealed class DataTypeCollection : IEnumerable<UserDataType>
{
    private readonly Dictionary<string, UserDataType> _map = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<UserDataType> _order = new();
    public IReadOnlyList<UserDataType> Order => _order;
    public int Count => _order.Count;
    public UserDataType? this[string name] => _map.TryGetValue(name, out var t) ? t : null;
    public UserDataType? Find(string name) => _map.TryGetValue(name, out var t) ? t : null;
    public bool Contains(string name) => _map.ContainsKey(name);

    public void Add(UserDataType type)
    {
        if (_map.ContainsKey(type.Name)) throw new InvalidOperationException($"Data type '{type.Name}' exists.");
        _map.Add(type.Name, type);
        _order.Add(type);
    }

    public bool Remove(string name)
    {
        if (!_map.Remove(name, out var t)) return false;
        _order.Remove(t);
        return true;
    }

    public IEnumerator<UserDataType> GetEnumerator() => _order.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

public sealed class AddOnInstructionCollection : IEnumerable<AddOnInstruction>
{
    private readonly Dictionary<string, AddOnInstruction> _map = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<AddOnInstruction> _order = new();
    public IReadOnlyList<AddOnInstruction> Order => _order;
    public int Count => _order.Count;
    public AddOnInstruction? this[string name] => _map.TryGetValue(name, out var a) ? a : null;
    public AddOnInstruction? Find(string name) => _map.TryGetValue(name, out var a) ? a : null;
    public bool Contains(string name) => _map.ContainsKey(name);

    public void Add(AddOnInstruction aoi)
    {
        if (_map.ContainsKey(aoi.Name)) throw new InvalidOperationException($"AOI '{aoi.Name}' exists.");
        _map.Add(aoi.Name, aoi);
        _order.Add(aoi);
    }

    public bool Remove(string name)
    {
        if (!_map.Remove(name, out var a)) return false;
        _order.Remove(a);
        return true;
    }

    public IEnumerator<AddOnInstruction> GetEnumerator() => _order.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>The whole project file — what .olx5 and L5X round-trip.</summary>
public sealed class Project
{
    public Controller Controller { get; } = new();
    public string SourceFile { get; set; } = "";
    public bool Dirty { get; set; }

    public static Project CreateNew(string controllerName, string catalogNumber, string projectName)
    {
        var p = new Project();
        p.Controller.Name = controllerName;
        p.Controller.CatalogNumber = catalogNumber;
        p.Controller.Info.Name = projectName;

        var task = new Task { Name = "MainTask", Type = TaskType.Continuous };
        var program = new Program { Name = "MainProgram", MainRoutineName = "MainRoutine" };
        program.Routines.Add(new Routine
        {
            Name = "MainRoutine",
            Language = RoutineLanguage.Ladder,
            Ladder = new LadderContent(),
        });
        task.Programs.Add(program);
        p.Controller.Tasks.Add(task);
        return p;
    }

    /// <summary>Deep clone used by EditHistory snapshots (Update 53).</summary>
    public Project Clone()
    {
        var p = new Project { SourceFile = SourceFile, Dirty = Dirty };
        // Controller has its own Clone; replicate its contents into the new project's controller.
        var src = Controller.Clone();
        p.Controller.Name = src.Name;
        p.Controller.CatalogNumber = src.CatalogNumber;
        p.Controller.Info.Name = src.Info.Name;
        // Tasks/Programs/Routines: rebuild via the collection Add APIs to keep maps consistent.
        foreach (var t in Controller.Tasks.Order)
        {
            var nt = new Task { Name = t.Name, Type = t.Type, RateMs = t.RateMs, Priority = t.Priority, Description = t.Description, WatchdogMs = t.WatchdogMs, DisableUpdateOutputs = t.DisableUpdateOutputs, InhibitTask = t.InhibitTask };
            foreach (var prog in t.Programs.Order)
            {
                var np = prog.Clone();
                nt.Programs.Add(np);
            }
            p.Controller.Tasks.Add(nt);
        }
        foreach (var tag in Controller.ControllerTags.Order) p.Controller.ControllerTags.Add(tag.Clone());
        return p;
    }
}