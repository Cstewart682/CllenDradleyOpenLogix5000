using System.Globalization;
using Task = OpenLogix5000.Core.Model.Task;
using System.Text;
using OpenLogix5000.Core.Model;

namespace OpenLogix5000.Core.Execution;

/// <summary>Controller operating state (mirrors Studio 5000's online state model).</summary>
public enum ControllerState
{
    Program,
    Run,
    Faulted,
    Unknown,
}

/// <summary>One recorded controller fault (major or minor).</summary>
public sealed record FaultRecord(int FaultType, int FaultCode, string Description, long ScanClockMs, bool Major);

/// <summary>
/// Offline scan engine: evaluates a project's ladder against a TagMemory, implementing Logix
/// scan semantics (task scheduling, rung power flow, timer/counter accumulation, JSR/JMP/LBL/
/// MCR/RET control flow, one-shots, compare/math/move).
///
/// Semantics sources (docs\raw-help\ — official Studio 5000 help pages):
/// - TON/TOF/RTO/CTU/CTD/RES/ONS/OSR/OSF: verified against the captured official pages
///   (1 ms time base, edge-memory bits, prescan rules, .DN conventions, fault type 4 / code 34).
/// - Resolved against official pages (Update 9): JSR prescan rule (rung false during prescan;
///   the controller executes all subroutines once), RES on CONTROL (.POS + status bits cleared,
///   .LEN preserved), TRUNC truncation toward zero.
/// - PENDING VERIFICATION (flagged in code): CTUD down-count (FBD_COUNTER layout not in the
///   corpus), TONR/RTOR/TOFR reset variants, ONS/OSR prescan storage values, CTD .DN completion
///   rule, FFL/FFU data actions, FIND not-found convention, JSR parameter passing,
///   divide-by-zero fault behavior, math-status fault codes — flow-chart images and the common
///   attributes page are not in the text captures; full list in docs\HARDWARE_PENDING.md.
/// </summary>
public sealed partial class ScanEngine
{
    private readonly Project _project;
    private readonly TagMemory _memory;

    private readonly Dictionary<string, long> _timerLastScan = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, long> _taskLastRun = new(StringComparer.OrdinalIgnoreCase);

    private long _clockMs;
    private bool _firstScan = true;
    private string? _jumpTarget;
    private bool _mcrZoneActive = true;
    private int _callDepth;
    private bool _returnRequested;
    private int _forNesting;      // FOR recursion depth (official limit 25)
    private bool _breakRequested; // set by BRK; consumed by the enclosing FOR loop
    private readonly HashSet<string> _pidUpdFaulted = new(); // PID tags already faulted on bad .UPD
    private readonly HashSet<string> _pidWasManual = new();  // PID tags currently in manual mode
    private readonly HashSet<string> _statsFirstRun = new();    // MAXC/MINC initialized with current input; MSTD first-scan init done
    private readonly HashSet<string> _statsReinit = new();      // MAVE/MSTD: re-init requested while disabled / on edge recovery
    private readonly HashSet<string> _statsInitHold = new();    // MAVE/MSTD tags with .Initialize currently held
    private readonly HashSet<string> _statsInFaultHold = new(); // MAVE/MSTD tags with .InFault currently held
    private readonly Dictionary<string, long> _rlimLastScan = new(); // RLIM: last-execution clock per instruction
    private bool _eventTriggered; // set by the EVENT instruction; consumed by the next scan
    // Update 52: SFC chart runtime state, keyed by SFC routine name (active step, paused flag,
    // EOT transition state bits). Owned by the engine; not part of the saved project.
    private readonly Dictionary<string, SfcChartState> _sfcState = new(StringComparer.OrdinalIgnoreCase);
    // Update 62: GSV/SSV system-value table (Studio "Get and Set System Data"). Refreshed each scan
    // with live controller/task/program/module/wall-clock/fault-log values; GSV/SSV read/write through it.
    private readonly SystemValueTable _sysValues = new();
    public SystemValueTable SystemValues => _sysValues;

    public ScanEngine(Project project, TagMemory memory)
    {
        _project = project;
        _memory = memory;
    }

    public ControllerState State { get; private set; } = ControllerState.Program;
    public long ScanCount { get; private set; }
    public long ScanClockMs => _clockMs;

    /// <summary>Simulated scan slice in milliseconds (periodic task granularity).</summary>
    public int ScanSliceMs { get; set; } = 10;

    private readonly List<FaultRecord> _faults = new();
    public IReadOnlyList<FaultRecord> Faults => _faults;

    /// <summary>Clears the recorded fault log (Studio 5000's fault-log "Clear" action).</summary>
    public void ClearFaults() => _faults.Clear();

    /// <summary>Studio fault recovery: after a major fault the controller returns to Run (the
    /// keyswitch emulation still overrides). The log itself is cleared separately.</summary>
    public void RecoverFaults()
    {
        if (State == ControllerState.Faulted) State = ControllerState.Run;
    }

    public void SetState(ControllerState state) => State = state;

    /// <summary>Run one controller scan.</summary>
    public void Scan()
    {
        if (State == ControllerState.Faulted) return; // major fault halts the scan
        // Controller-mode gate (Studio): a Program keyswitch emulation halts user logic;
        // otherwise the engine is in Run while it scans.
        if (_project.Controller.Keyswitch == KeyswitchEmulation.Program)
        {
            State = ControllerState.Program;
            return;
        }
        State = ControllerState.Run;
        _clockMs += Math.Max(1, ScanSliceMs);
        ScanCount++;

        bool prescan = _firstScan;
        _firstScan = false;

        foreach (var task in _project.Controller.Tasks.Order)
        {
            // Studio: an inhibited task does not execute its programs.
            if (task.InhibitTask) continue;
            bool due = task.Type switch
            {
                TaskType.Continuous => true,
                TaskType.Periodic or TaskType.Motion => IsTaskDue(task),
                // Event tasks run on the scan after an EVENT instruction triggered them.
                TaskType.Exception => _eventTriggered,
                _ => true,
            };
            if (!due) continue;
            // Update 62: measure real per-task scan time (µs) for the TASK Last/MaxScanTime attributes.
            var taskSw = System.Diagnostics.Stopwatch.StartNew();
            _taskLastRun[task.Name] = _clockMs;
            ScanPrograms(task, prescan);
            taskSw.Stop();
            _sysValues.RecordScanTimeUs(SystemValueTable.SysClass.Task, task.Name, taskSw.Elapsed.Ticks / 10);
        }
        _eventTriggered = false;

        // Update 62: refresh the GSV/SSV system-value table (controller/task/program/module/wall-clock/
        // fault-log live values) once per scan, after logic has run so scan times are current.
        _sysValues.Refresh(_project, this,
            _faults.Count(f => f.Major), _faults.Count(f => !f.Major),
            MajorFaultBits(), MinorFaultBits());
    }

    /// <summary>Update-62 GSV/SSV: aggregate the current fault log into the FaultLog object's bit fields
    /// (Studio: individual bits indicate the reason for the current fault — we map fault type to bit).</summary>
    private long MajorFaultBits()
    {
        long bits = 0;
        foreach (var f in _faults)
            if (f.Major) bits |= 1L << Math.Min(31, f.FaultType);
        return bits;
    }

    private long MinorFaultBits()
    {
        long bits = 0;
        foreach (var f in _faults)
            if (!f.Major) bits |= 1L << Math.Min(31, f.FaultType);
        return bits;
    }

    private bool IsTaskDue(Task task)
    {
        if (!_taskLastRun.TryGetValue(task.Name, out var last)) return true;
        return _clockMs - last >= Math.Max(1, task.RateMs);
    }

    private void ScanPrograms(Task task, bool prescan)
    {
        foreach (var program in task.Programs.Order)
        {
            if (!program.Enabled) continue;
            var routine = program.MainRoutine;
            if (routine == null) continue;
            // Update 62: measure real per-program scan time (µs) for the PROGRAM Last/MaxScanTime attributes.
            var progSw = System.Diagnostics.Stopwatch.StartNew();
            ExecuteRoutine(program, routine, prescan);
            if (prescan) ExecuteSubroutinesForPrescan(program);
            // Update 52: SFC routines execute their charts each scan (pausable via SFP, resettable
            // via SFR). Prescan initializes the charts (active step = initial) without advancing.
            ExecuteSfcRoutines(program, prescan);
            progSw.Stop();
            _sysValues.RecordScanTimeUs(SystemValueTable.SysClass.Program, program.Name, progSw.Elapsed.Ticks / 10);
        }
    }

    /// <summary>
    /// Official JSR prescan rule: "The controller executes all subroutines" during prescan
    /// (the JSR rung itself is false). Each non-main ladder routine of the program runs once
    /// with prescan semantics so its rungs see initialized state. Ordering choice (subroutines
    /// after their program's main routine) is not specified by the page.
    /// </summary>
    private void ExecuteSubroutinesForPrescan(Program program)
    {
        foreach (var routine in program.Routines.Order)
        {
            if (routine == program.MainRoutine) continue;
            if (routine.Language == RoutineLanguage.StructuredText)
            {
                ExecuteStructuredText(program, routine, prescan: true);
                continue;
            }
            if (routine.Language != RoutineLanguage.Ladder || routine.Ladder == null) continue;
            ExecuteRoutine(program, routine, prescan: true);
        }
    }

    // ---------- Update 52/69: SFC (Sequential Function Chart) execution ----------
    /// <summary>Update 69: converge-merge arrival tracking — the set of SOURCE step indices that have
    /// fired into a converge target since it last activated. Keyed by target step index, then by
    /// routine name (the engine scans many charts). A converge step activates when the set reaches the
    /// number of its incoming legs.</summary>
    private readonly Dictionary<string, Dictionary<int, HashSet<int>>> _mergeArrivals = new(StringComparer.Ordinal);

    /// <summary>Runs every SFC routine's chart in the program. Prescan initializes each chart
    /// (active step = initial step 0, transition state cleared) without advancing. Normal scans
    /// advance the chart: while not paused, each active step's action rungs execute; then the
    /// outgoing transition condition is evaluated — when true the step completes (EOT state bit set
    /// to completed/1 when the transition declares one) and the chart advances.
    /// <para>Update 69 adds the v38-XSD branching surface. A step's successor set comes from its
    /// outgoing <see cref="SfcDirectedLink"/>s when present (otherwise the linear default: its
    /// position-indexed transition, then the next step). A <see cref="SfcBranchKind.Selection"/>
    /// branch takes the FIRST leg whose transition condition is true (leg order = priority); a
    /// <see cref="SfcBranchKind.Simultaneous"/> branch fires EVERY true leg, activating all target
    /// steps at once (parallel execution — the active-step set grows). A Converge step activates only
    /// when every incoming parallel leg has arrived (arrival counters in <see
    /// cref="SfcChartState.PendingMerges"/>). A link into an <see cref="SfcStop"/> terminates that
    /// leg. Branch semantics beyond this substrate remain PENDING VERIFICATION (HARDWARE_PENDING
    /// #26).</summary>
    private void ExecuteSfcRoutines(Program program, bool prescan)
    {
        foreach (var routine in program.Routines.Order)
        {
            if (routine.Language != RoutineLanguage.SFC || routine.Sfc == null) continue;
            var chart = routine.Sfc;
            if (chart.Steps.Count == 0) continue;
            if (!_sfcState.TryGetValue(routine.Name, out var st))
            {
                st = new SfcChartState();
                _sfcState[routine.Name] = st;
            }
            if (prescan)
            {
                st.ActiveStep = 0; // initial step
                st.TransitionState.Clear();
                st.PendingMerges.Clear();
                if (_mergeArrivals.TryGetValue(routine.Name, out var staleArrivals)) staleArrivals.Clear();
                continue;
            }
            if (st.Paused) continue; // SFP pause halts chart advancement

            // Per-routine converge-arrival tracking (keyed by routine so parallel charts don't mix).
            if (!_mergeArrivals.TryGetValue(routine.Name, out var arrivals))
            {
                arrivals = new Dictionary<int, HashSet<int>>();
                _mergeArrivals[routine.Name] = arrivals;
            }

            // Clamp any stale active steps into range (defensive; SFR/editor could leave one).
            for (int i = st.ActiveSteps.Count - 1; i >= 0; i--)
                if (st.ActiveSteps[i] >= chart.Steps.Count) st.ActiveSteps[i] = chart.Steps.Count - 1;
            st.ActiveSteps.Sort();

            // 1) execute every active step's action rungs (parallel legs each run their own)
            foreach (var stepIdx in st.ActiveSteps.ToList())
            {
                var step = chart.Steps[stepIdx];
                foreach (var action in step.Actions)
                {
                    var node = OpenLogix5000.Core.L5k.L5kRungText.ParseRung(action);
                    EvaluateNode(node, program, true, prescan: false);
                }
            }

            // 2) evaluate each active step's outgoing transitions; advance when true. A step whose
            //    exit fires completes: it leaves the active set this scan (matching the Update-52
            //    linear behavior where the active pointer simply moved on). Each fired target carries
            //    the SOURCE step it came from so a converge step can count distinct arriving legs
            //    (two parallel legs reaching Merge in the same scan count as two arrivals).
            var nextSteps = new List<(int Target, int Source)>();
            var completed = new List<int>();
            foreach (var stepIdx in st.ActiveSteps.ToList())
            {
                var fired = EvaluateStepExit(chart, st, stepIdx, program);
                if (fired.Count > 0) completed.Add(stepIdx);
                foreach (var t in fired) nextSteps.Add((t, stepIdx));
            }

            // 3) merge: converge steps wait for all incoming legs; others activate immediately
            foreach (var group in nextSteps.GroupBy(x => x.Target))
            {
                int targetIdx = group.Key;
                int incoming = CountIncomingLegs(chart, targetIdx);
                if (incoming > 1)
                {
                    // Converge: count DISTINCT arriving legs; activate once every leg has arrived
                    // (across scans if the parallel branches finish at different times).
                    if (!arrivals.TryGetValue(targetIdx, out var arrivedSet))
                    {
                        arrivedSet = new HashSet<int>();
                        arrivals[targetIdx] = arrivedSet;
                    }
                    foreach (var (_, source) in group) arrivedSet.Add(source);
                    if (arrivedSet.Count >= incoming)
                    {
                        arrivals.Remove(targetIdx);
                        st.PendingMerges.Remove(targetIdx);
                        if (!st.ActiveSteps.Contains(targetIdx)) st.ActiveSteps.Add(targetIdx);
                    }
                }
                else if (!st.ActiveSteps.Contains(targetIdx))
                {
                    st.ActiveSteps.Add(targetIdx);
                }
            }

            // 4) completed steps leave the active set.
            foreach (var stepIdx in completed) st.ActiveSteps.Remove(stepIdx);
            st.ActiveSteps.Sort();
        }
    }

    /// <summary>Update 69: evaluates the exit of one active step and returns the indices of the steps
    /// it advances to (empty = the step holds). Honors directed links, branch kind (selection takes
    /// the first true leg; simultaneous fires every true leg), stops and converge counters.</summary>
    private List<int> EvaluateStepExit(SfcChart chart, SfcChartState st, int stepIdx, Program program)
    {
        var result = new List<int>();
        int stepId = chart.StepIdAt(stepIdx);

        // Outgoing links from this step override the linear default.
        var outLinks = chart.Links.Where(l => l.FromId == stepId).ToList();
        if (outLinks.Count > 0)
        {
            // Selection vs simultaneous: look for a branch anchored at this step.
            var branch = chart.Branches.FirstOrDefault(b => b.SourceId == stepId && b.Flow == SfcBranchFlow.Diverge);
            bool simultaneous = branch?.Kind == SfcBranchKind.Simultaneous;

            foreach (var link in outLinks)
            {
                // A link target may be a stop (leg terminator) or a step/transition.
                var stop = chart.Stops.FirstOrDefault(s => s.Id == link.ToId);
                if (stop != null) continue; // leg terminates here; no advance

                // The leg's condition comes from the transition the link passes through, when the
                // target is a transition; a direct step target with no transition fires unconditionally.
                var transIdx = chart.FindTransitionByEffectiveId(link.ToId);
                bool cond = true;
                int targetStepIdx = -1;
                if (transIdx >= 0)
                {
                    var trans = chart.Transitions[transIdx];
                    cond = string.IsNullOrWhiteSpace(trans.Condition)
                        || EvaluateNode(OpenLogix5000.Core.L5k.L5kRungText.ParseRung(trans.Condition), program, true, prescan: false);
                    if (cond) FireTransitionEffects(chart, st, transIdx, trans, program);
                    // Resolve the transition's own outgoing link to its target step.
                    var transOut = chart.Links.FirstOrDefault(l => l.FromId == chart.TransitionIdAt(transIdx));
                    if (transOut != null) targetStepIdx = chart.FindStepByEffectiveId(transOut.ToId);
                }
                else
                {
                    targetStepIdx = chart.FindStepByEffectiveId(link.ToId);
                }

                if (targetStepIdx < 0) continue;
                if (cond)
                {
                    result.Add(targetStepIdx);
                    if (!simultaneous) break; // selection: first true leg wins
                }
            }
            return result;
        }

        // Linear default: the step's position-indexed transition, then the next step.
        if (stepIdx >= chart.Transitions.Count) return result; // no outgoing transition = end
        var t0 = chart.Transitions[stepIdx];
        bool c0 = string.IsNullOrWhiteSpace(t0.Condition)
            || EvaluateNode(OpenLogix5000.Core.L5k.L5kRungText.ParseRung(t0.Condition), program, true, prescan: false);
        if (!c0) return result;
        FireTransitionEffects(chart, st, stepIdx, t0, program);
        result.Add(stepIdx + 1);
        return result;
    }

    /// <summary>Update 69: side effects when a transition fires — run its action rungs and set its
    /// EOT state bit to completed (1), mirroring the Update-52 linear behavior.</summary>
    private void FireTransitionEffects(SfcChart chart, SfcChartState st, int transIdx, SfcTransition trans, Program program)
    {
        foreach (var ta in trans.Actions)
            EvaluateNode(OpenLogix5000.Core.L5k.L5kRungText.ParseRung(ta), program, true, prescan: false);
        if (!string.IsNullOrWhiteSpace(trans.StateBitTag))
        {
            var r = _memory.Resolve(trans.StateBitTag, program.Name);
            if (r.IsValid && r.Instance != null) WriteRefValue(r, 1); // EOT completed state
            st.TransitionState[transIdx] = true;
        }
    }

    /// <summary>Update 69: counts the distinct incoming links into a step (from steps or
    /// transitions). 0 or 1 = no converge wait; &gt;1 = the step merges parallel legs.</summary>
    private static int CountIncomingLegs(SfcChart chart, int targetStepIdx)
    {
        int targetId = chart.StepIdAt(targetStepIdx);
        var sources = new HashSet<int>();
        foreach (var l in chart.Links)
        {
            if (l.ToId != targetId) continue;
            // A link into the step: its source is either a step or a transition. Record the source
            // element id so parallel legs from different transitions count separately.
            sources.Add(l.FromId);
        }
        return sources.Count;
    }

    /// <summary>Returns (creating if needed) the runtime state for an SFC routine.</summary>
    private SfcChartState GetOrInitSfcState(string routineName)
    {
        if (!_sfcState.TryGetValue(routineName, out var st)) { st = new SfcChartState(); _sfcState[routineName] = st; }
        return st;
    }

    // ---------- Update 67/70: FBD (Function Block Diagram) execution ----------
    /// <summary>Runs an FBD routine's block graph. Update 70 upgrades the Update-67 list-order
    /// substrate to a <b>dependency-sorted</b> evaluation: blocks execute in topological order of the
    /// wire graph (Kahn's algorithm, deterministic — ties break by list order), so a block always sees
    /// its sources' results regardless of the order blocks were added. Blocks caught in a wire cycle
    /// (feedback) fall back to list order after the sorted blocks and evaluate with whatever their
    /// sources produced before them (single pass — no hang, no infinite recursion).
    /// <para>Power flow: a block with incoming wire(s) evaluates with rci = OR of its source blocks'
    /// results; a block with no incoming wire evaluates with rci true (self-contained operands, e.g.
    /// XIC(tag)). Pin labels (wire FromParam/ToParam) are carried and reserved for pin-level routing
    /// (HARDWARE_PENDING); today every wire contributes its source's boolean result to the target's
    /// power flow. Prescan runs the same pass so timer/counter state initializes.</para></summary>
    private void ExecuteFbdRoutine(Program program, Routine routine, bool prescan)
    {
        var fbd = routine.Fbd;
        if (fbd == null || fbd.Blocks.Count == 0) return;

        // Update 70: dependency sort — evaluate each block after all blocks its wires come from.
        var order = TopologicalBlockOrder(fbd);

        // Resolve each block's output (the power/value a wire would carry) as a boolean.
        var outputs = new Dictionary<int, bool>();
        foreach (var block in order)
        {
            var ins = new Model.InstructionInstance { Mnemonic = block.Mnemonic };
            foreach (var o in block.Operands) ins.Operands.Add(o);

            // Power flow: if any wire feeds this block, rci = OR of the source blocks' results.
            bool hasIncoming = false;
            bool powerIn = false;
            foreach (var wire in fbd.Wires)
            {
                if (wire.ToId != block.Id) continue;
                hasIncoming = true;
                if (outputs.TryGetValue(wire.FromId, out var src)) powerIn |= src;
            }

            bool result = ExecuteInstruction(ins, program, rci: hasIncoming ? powerIn : true, prescan);
            outputs[block.Id] = result;
        }
    }

    /// <summary>Update 70: orders FBD blocks so every block follows the blocks its incoming wires
    /// come from (Kahn's algorithm). Deterministic: among blocks whose dependencies are all satisfied,
    /// the one earliest in the routine's block list goes first. Blocks left in a wire cycle (feedback
    /// loops) are appended in list order after the sorted blocks — they evaluate with whatever their
    /// sources produced before them in the single pass, so a feedback loop can never hang the scan.</summary>
    private static List<Model.FbdBlock> TopologicalBlockOrder(FbdContent fbd)
    {
        var byId = new Dictionary<int, Model.FbdBlock>();
        foreach (var b in fbd.Blocks) byId[b.Id] = b;

        // Dependencies: block id -> set of source block ids its incoming wires come from.
        var deps = new Dictionary<int, HashSet<int>>();
        var dependents = new Dictionary<int, List<int>>(); // source id -> blocks it feeds
        foreach (var b in fbd.Blocks)
        {
            deps[b.Id] = new HashSet<int>();
            dependents[b.Id] = new List<int>();
        }
        foreach (var w in fbd.Wires)
        {
            if (!byId.ContainsKey(w.FromId) || !byId.ContainsKey(w.ToId)) continue;
            if (w.FromId == w.ToId) continue; // self-feedback: ignore for ordering (single pass handles it)
            if (deps[w.ToId].Add(w.FromId))
                dependents[w.FromId].Add(w.ToId);
        }

        var sorted = new List<Model.FbdBlock>();
        var ready = new List<Model.FbdBlock>(fbd.Blocks.Where(b => deps[b.Id].Count == 0));
        var emitted = new HashSet<int>();
        while (ready.Count > 0)
        {
            // Deterministic tie-break: earliest in list order.
            ready.Sort((a, b) => fbd.Blocks.IndexOf(a).CompareTo(fbd.Blocks.IndexOf(b)));
            var next = ready[0];
            ready.RemoveAt(0);
            if (!emitted.Add(next.Id)) continue;
            sorted.Add(next);
            foreach (var dep in dependents[next.Id])
            {
                if (deps[dep].Remove(next.Id) && deps[dep].Count == 0)
                    ready.Add(byId[dep]);
            }
        }

        // Cycle remainder: blocks never emitted (feedback loops), in list order.
        foreach (var b in fbd.Blocks)
            if (!emitted.Contains(b.Id)) sorted.Add(b);
        return sorted;
    }

    /// <summary>Online read of an SFC chart's active step index (0 = initial). Returns -1 when the
    /// routine has no chart state yet (never scanned). Backs online monitoring + smoke tests.</summary>
    public int GetSfcActiveStep(string routineName) =>
        _sfcState.TryGetValue(routineName, out var st) ? st.ActiveStep : -1;

    /// <summary>Update 69: online read of an SFC chart's full active-step set (parallel legs when a
    /// Simultaneous branch is open). Empty when the routine has no chart state yet.</summary>
    public IReadOnlyList<int> GetSfcActiveSteps(string routineName) =>
        _sfcState.TryGetValue(routineName, out var st) ? st.ActiveSteps : Array.Empty<int>();

    /// <summary>Online read of an SFC chart's paused flag (set by SFP).</summary>
    public bool GetSfcPaused(string routineName) =>
        _sfcState.TryGetValue(routineName, out var st) && st.Paused;

    /// <summary>EOT (End Of Transition) — official page end-of-transition--eot-. Operands: StateBit
    /// (BOOL; 0 = executing, 1 = completed). The instruction returns the state-bit value to the
    /// calling routine (RCO semantics in ladder: the rung sees the bit). When called outside a
    /// transition subroutine it acts as a NOP (official). The engine sets the bit to the completed
    /// state (1) when EOT executes with rung-condition-in true, mirroring "EOT sets the state of a
    /// transition" — the transition-subroutine call convention is not modelled, so EOT simply writes
    /// the completed state and returns the prior value as RCO.</summary>
    private void EotOp(Model.InstructionInstance ins, Program? ctx, bool rci, bool prescan)
    {
        if (prescan || !rci || ins.Operands.Count < 1) return;
        var r = _memory.Resolve(Operand(ins, 0), ctx?.Name);
        if (!r.IsValid || r.Instance == null) return;
        WriteRefValue(r, 1); // completed state (official: 0 = executing, 1 = completed)
        // RCO would carry the prior bit value in ST; in ladder the rung continues with RCI (caller).
    }

    /// <summary>SFP (Pause SFC) — official page pause-sfc--sfp-. Operands: SFCRoutineName (ROUTINE),
    /// TargetState (DINT immediate; 0 = Executing/resume, 1 = Paused). Pauses or resumes the named
    /// SFC routine. Major fault 4/85 when the routine type is not an SFC routine (official).</summary>
    private void SfpOp(Model.InstructionInstance ins, Program? ctx, bool rci, bool prescan)
    {
        if (prescan || !rci || ins.Operands.Count < 2) return;
        var routineName = Operand(ins, 0);
        var routine = ctx?.FindRoutine(routineName);
        if (routine == null || routine.Language != RoutineLanguage.SFC)
        {
            Fault(4, 85, $"SFP: routine '{routineName}' is not an SFC routine.", major: true);
            return;
        }
        int target = (int)ResolveNumeric(ins.Operands[1], ctx);
        var st = GetOrInitSfcState(routineName);
        st.Paused = target != 0; // 0 = Executing (resume), 1 = Paused
    }

    /// <summary>SFR (Reset SFC) — official page reset-sfc--sfr-. Operands: SFCRoutineName (ROUTINE),
    /// StepName (SFC_STEP tag; the target step to resume at; 0/empty = initial step). Resets the
    /// named SFC routine: stored actions stop and execution begins at the target step. Major fault
    /// 4/85 when the routine is not SFC; 4/89 when the target step does not exist in the routine
    /// (official fault table).</summary>
    private void SfrOp(Model.InstructionInstance ins, Program? ctx, bool rci, bool prescan)
    {
        if (prescan || !rci || ins.Operands.Count < 2) return;
        var routineName = Operand(ins, 0);
        var routine = ctx?.FindRoutine(routineName);
        if (routine == null || routine.Language != RoutineLanguage.SFC)
        {
            Fault(4, 85, $"SFR: routine '{routineName}' is not an SFC routine.", major: true);
            return;
        }
        var chart = routine.Sfc;
        if (chart == null || chart.Steps.Count == 0)
        {
            Fault(4, 89, $"SFR: SFC routine '{routineName}' has no steps.", major: true);
            return;
        }
        var stepVal = ResolveValue(Operand(ins, 1), ctx);
        int target = 0; // 0 = initial step (official) when the operand is the literal 0 / empty
        if (stepVal.Kind is OperandValueKind.Int or OperandValueKind.Real or OperandValueKind.Bool)
        {
            long vi = stepVal.Kind == OperandValueKind.Bool ? (stepVal.Bool ? 1 : 0)
                    : stepVal.Kind == OperandValueKind.Real ? (long)stepVal.Real : stepVal.Int;
            if (vi >= 0 && vi < chart.Steps.Count) target = (int)vi;
            else
            {
                Fault(4, 89, $"SFR: target step index {vi} does not exist in SFC routine '{routineName}'.", major: true);
                return;
            }
        }
        else if (stepVal.Kind == OperandValueKind.String && stepVal.Str is string sname)
        {
            int idx = chart.Steps.FindIndex(s => string.Equals(s.Name, sname, StringComparison.OrdinalIgnoreCase)
                                              || string.Equals(s.StepTag, sname, StringComparison.OrdinalIgnoreCase));
            if (idx < 0)
            {
                Fault(4, 89, $"SFR: target step '{Operand(ins, 1)}' does not exist in SFC routine '{routineName}'.", major: true);
                return;
            }
            target = idx;
        }
        else if (stepVal.Kind == OperandValueKind.None)
        {
            // Unresolvable operand (e.g. an unknown tag name): official treats a target step that
            // does not exist as fault 4/89.
            Fault(4, 89, $"SFR: target step '{Operand(ins, 1)}' does not exist in SFC routine '{routineName}'.", major: true);
            return;
        }
        var st = GetOrInitSfcState(routineName);
        st.ActiveStep = target;
        st.TransitionState.Clear(); // stored actions stop; transition state resets
        // Note: SFR does NOT clear Paused (the PLC-5 pause/un-pause was decoupled into SFP, official).
    }

    private void ExecuteRoutine(Program program, Routine routine, bool prescan)
    {
        if (routine.Language == RoutineLanguage.StructuredText)
        {
            ExecuteStructuredText(program, routine, prescan);
            return;
        }
        // Update 67: FBD routines execute their block graph each scan (list order = evaluation order;
        // wires feed a block's output into a downstream block's input).
        if (routine.Language == RoutineLanguage.FunctionBlock && routine.Fbd != null)
        {
            ExecuteFbdRoutine(program, routine, prescan);
            return;
        }
        if (routine.Language != RoutineLanguage.Ladder || routine.Ladder == null) return;
        if (_callDepth > 16)
        {
            Fault(4, 17, "Subroutine call depth exceeded (JSR recursion).", major: true);
            return;
        }

        _callDepth++;
        _returnRequested = false;
        _jumpTarget = null;
        _mcrZoneActive = true;

        try
        {
            foreach (var rung in routine.Ladder.Rungs)
            {
                if (_returnRequested) break; // RET ended the routine

                // JMP/LBL handling
                if (_jumpTarget != null)
                {
                    // While jumping, rungs are skipped until the matching LBL executes.
                    if (TryHandleLabel(rung, program, skipEvaluation: true)) break;
                    continue;
                }

                // MCR zone off: evaluate with false power (outputs de-energize, timers reset).
                bool rci = _mcrZoneActive;
                bool rco = EvaluateNode(rung.Root, program, rci, prescan);
                rung.LastScanResult = rco;

                if (TryHandleJumpSource(rung, program)) { /* jump registered; continue to LBL */ }
            }
        }
        finally
        {
            _callDepth--;
        }
    }

    /// <summary>Handles LBL rungs while a JMP is pending. skipEvaluation=true means we are jumping over it.</summary>
    private bool TryHandleLabel(LadderRung rung, Program program, bool skipEvaluation)
    {
        var lbl = FindInstruction(rung, "LBL");
        if (lbl == null) return false;
        var label = lbl.Operands.Count > 0 ? lbl.Operands[0] : "";
        if (_jumpTarget != null && string.Equals(label, _jumpTarget, StringComparison.OrdinalIgnoreCase))
        {
            _jumpTarget = null;
            return true; // jump complete
        }
        return false;
    }

    /// <summary>Registers a JMP target when the rung executed a JMP.</summary>
    private bool TryHandleJumpSource(LadderRung rung, Program program)
    {
        var jmp = FindInstruction(rung, "JMP");
        if (jmp == null || jmp.Operands.Count == 0) return false;
        _jumpTarget = jmp.Operands[0];
        return true;
    }

    private static Model.InstructionInstance? FindInstruction(LadderRung rung, string mnemonic)
    {
        foreach (var node in EnumerateNodes(rung.Root))
            if (node is Model.InstructionNode i &&
                string.Equals(i.Instruction.Mnemonic, mnemonic, StringComparison.OrdinalIgnoreCase))
                return i.Instruction;
        return null;
    }

    private static IEnumerable<RungNode> EnumerateNodes(RungNode node)
    {
        yield return node;
        switch (node)
        {
            case RungSequence s:
                foreach (var e in s.Elements) foreach (var n in EnumerateNodes(e)) yield return n;
                break;
            case RungParallel p:
                foreach (var b in p.Branches) foreach (var n in EnumerateNodes(b)) yield return n;
                break;
        }
    }

    // ---------- tree evaluation ----------

    private bool EvaluateNode(RungNode node, Program? ctx, bool rci, bool prescan)
    {
        switch (node)
        {
            case RungSequence seq:
            {
                bool power = rci;
                foreach (var el in seq.Elements)
                    power = EvaluateNode(el, ctx, power, prescan);
                return power;
            }
            case RungParallel par:
            {
                bool any = false;
                foreach (var branch in par.Branches)
                    any |= EvaluateNode(branch, ctx, rci, prescan);
                return any;
            }
            case Model.InstructionNode ins:
                return ExecuteInstruction(ins.Instruction, ctx, rci, prescan);
            default:
                return rci;
        }
    }

    // ---------- instruction execution ----------

    /// <summary>Canonical (v36+ IEC 61131-3) mnemonic for dispatch; v35-and-earlier spellings
    /// (MOV, EQU, LIM, …) normalize here so both generations execute identically.</summary>
    private static string Mn(Model.InstructionInstance ins) => MnemonicCompat.Normalize(ins.Mnemonic);

    private bool ExecuteInstruction(Model.InstructionInstance ins, Program? ctx, bool rci, bool prescan)
    {
        switch (Mn(ins))
        {
            case "XIC":
                return rci && ReadBit(Operand(ins, 0), ctx);

            case "XIO":
                return rci && !ReadBit(Operand(ins, 0), ctx);

            case "OTE":
                WriteBit(Operand(ins, 0), ctx, rci);
                return rci;

            case "OTL":
                if (rci) WriteBit(Operand(ins, 0), ctx, true);
                return rci;

            case "OTU":
                if (rci) WriteBit(Operand(ins, 0), ctx, false);
                return rci;

            case "ONS":
                return OneShotPulse(ins, ctx, rci, prescan);

            case "OSR":
                return OneShotOutput(ins, ctx, rci, rising: true, prescan);

            case "OSF":
                return OneShotOutput(ins, ctx, rci, rising: false, prescan);

            case "OSFI":
            case "OSRI":
                FbdOneShotOp(ins, ctx, rci, prescan, rising: Mn(ins) == "OSRI");
                return rci;

            case "TON":
            case "TONR":
                return ExecTon(ins, ctx, rci, prescan);

            case "TOF":
            case "TOFR":
                return ExecTof(ins, ctx, rci, prescan);

            case "RTO":
            case "RTOR":
                return ExecRto(ins, ctx, rci, prescan);

            case "CTU":
                return ExecCtu(ins, ctx, rci, prescan);

            case "CTD":
                return ExecCtd(ins, ctx, rci, prescan);

            case "CTUD":
                // Interim: up-count only (CTU behavior). The CTUD help page is function-block
                // oriented (CUEnable/CDEnable inputs); ladder up/down semantics PENDING VERIFICATION.
                return ExecCtu(ins, ctx, rci, prescan);

            case "RES":
                if (rci) ResetTag(Operand(ins, 0), ctx);
                return rci;

            case "LT":
            case "LE":
            case "EQ":
            case "NE":
            case "GT":
            case "GE":
                return rci && Compare(ins, ctx);

            case "LIMIT":
                return rci && LimitTest(ins, ctx);

            case "MOVE":
                if (rci) Move(ins, ctx);
                return rci;

            case "BTD":
                if (rci) BitFieldDistribute(ins, ctx);
                return rci;

            case "FBC":
                FileBitCompare(ins, ctx, rci);
                return rci;

            case "CPT":
                if (rci) Compute(ins, ctx);
                return rci;

            case "MVM":
                if (rci) MaskedMove(ins, ctx);
                return rci;

            case "CLR":
                if (rci) ClearTag(Operand(ins, 0), ctx);
                return rci;

            case "ADD":
            case "SUB":
            case "MUL":
            case "DIV":
                if (rci) MathOp(ins, ctx);
                return rci;

            // ---- instruction-table completion batch A (official help pages, docs\raw-help\) ----
            case "ABS":
            case "NEG":
            case "SQRT":
            case "LN":
            case "LOG":
            case "SIN":
            case "COS":
            case "TAN":
            case "ASIN":
            case "ACOS":
            case "ATAN":
            case "TRUNC":
            case "DEG":
            case "RAD":
                if (rci) MathFuncOp(ins, ctx);
                return rci;

            case "EXPT":
            case "MOD":
            case "ATAN2":
                if (rci) MathFunc2Op(ins, ctx);
                return rci;

            case "AND":
            case "OR":
            case "XOR":
                if (rci) LogicOp(ins, ctx);
                return rci;

            case "NOT":
                if (rci) LogicNotOp(ins, ctx);
                return rci;

            case "MEQ":
                return rci && MaskCompare(ins, ctx);

            case "DTOS":
            case "STOD":
            case "RTOS":
            case "STOR":
            case "LOWER":
            case "UPPER":
            case "TO_BCD":
            case "BCD_TO":
                if (rci) ConversionOp(ins, ctx);
                return rci;

            // ---- instruction-table completion batch B: strings + program control ----
            case "CONCAT":
            case "MID":
            case "FIND":
            case "DELETE":
            case "INSERT":
                if (rci) StringOp(ins, ctx);
                return rci;

            case "NOP":
            case "UID":
            case "UIE":
            case "TND":
                // Pass-through: interrupt/end-of-transition concerns with no simulator action;
                // RCO = RCI keeps them harmless inside ladder rungs.
                return rci;

            case "EOT":
                EotOp(ins, ctx, rci, prescan);
                return rci;
            case "SFP":
                SfpOp(ins, ctx, rci, prescan);
                return rci;
            case "SFR":
                SfrOp(ins, ctx, rci, prescan);
                return rci;

            case "AFI":
                return false; // official: AFI sets its EnableOut (RCO) false unconditionally

            case "EVENT":
                // Official: programmatically triggers the event (exception) task(s). The flag is
                // consumed by the next Scan's task-due evaluation.
                if (rci) _eventTriggered = true;
                return rci;

            case "FFL":
            case "FFU":
                FifoOp(ins, ctx, rci, prescan, string.Equals(ins.Mnemonic, "FFL", StringComparison.OrdinalIgnoreCase));
                return rci;

            case "COP":
            case "CPS":
                CopyOp(ins, ctx, rci, withMask: string.Equals(ins.Mnemonic, "CPS", StringComparison.OrdinalIgnoreCase));
                return rci;

            case "FLL":
                FillOp(ins, ctx, rci);
                return rci;

            case "BSL":
            case "BSR":
                BitShiftOp(ins, ctx, rci, prescan, left: string.Equals(ins.Mnemonic, "BSL", StringComparison.OrdinalIgnoreCase));
                return rci;

            case "LFL":
            case "LFU":
                LifoOp(ins, ctx, rci, prescan, load: string.Equals(ins.Mnemonic, "LFL", StringComparison.OrdinalIgnoreCase));
                return rci;

            case "SQL":
                SqlOp(ins, ctx, rci, prescan);
                return rci;

            case "SQO":
                SqoOp(ins, ctx, rci, prescan);
                return rci;

            case "SQI":
                return SqiOp(ins, ctx, rci, prescan);
            // ---- Update 44 batch: catalog-completion instructions (official help pages) ----
            case "SIZE":
                SizeOp(ins, ctx, rci);
                return rci;
            case "SWPB":
                SwpbOp(ins, ctx, rci);
                return rci;
            case "BAND":
            case "BOR":
            case "BXOR":
            case "BNOT":
                return BoolReduceOp(ins, ctx, rci);
            case "ISINF":
            case "ISNAN":
                return FloatTestOp(ins, ctx, rci);
            case "CMP":
                return CmpOp(ins, ctx, rci);
            case "IOT":
            case "BPT":
            case "TPT":
            case "UNK":
                return rci; // pass-through: the simulator has no I/O connections, trace window, or unknown-instruction marker semantics
            case "LV":
                return false; // no license database in the simulator — validation always fails
            case "AVE":
            case "STD":
            case "SRT":
                return FileStatOp(ins, ctx, rci, prescan);
            case "FAL":
                FalOp(ins, ctx, rci, prescan);
                return rci; // official: RCO always equals rung-condition-in

            case "FSC":
                FscOp(ins, ctx, rci, prescan);
                return rci; // official: RCO always equals rung-condition-in

            case "PID":
                PidOp(ins, ctx, rci);
                return rci;

            case "MAVE":
                MaveOp(ins, ctx, rci, prescan);
                return rci;

            case "MAXC":
                MaxcOp(ins, ctx, rci, prescan);
                return rci;

            case "MINC":
                MincOp(ins, ctx, rci, prescan);
                return rci;

            case "MSTD":
                MstdOp(ins, ctx, rci, prescan);
                return rci;

            case "SEL":
                SelOp(ins, ctx, rci, prescan);
                return rci;

            case "MUX":
                MuxOp(ins, ctx, rci, prescan);
                return rci;

            case "ESEL":
                EselOp(ins, ctx, rci, prescan);
                return rci;

            case "HLL":
                HllOp(ins, ctx, rci, prescan);
                return rci;

            case "SNEG":
                SnegOp(ins, ctx, rci, prescan);
                return rci;

            case "SSUM":
                SsumOp(ins, ctx, rci, prescan);
                return rci;

            case "RLIM":
                RlimOp(ins, ctx, rci, prescan);
                return rci;

            case "DFF":
            case "JKFF":
                FlipFlopOp(ins, ctx, rci, prescan, jk: Mn(ins) == "JKFF");
                return rci;
            case "SETD":
            case "RESD":
                SetResetDominantOp(ins, ctx, rci, prescan, resetDominant: Mn(ins) == "RESD");
                return rci;
            case "MVMT":
                MvmtOp(ins, ctx, rci, prescan);
                return rci;
            case "BTDT":
                BtnDistributeOp(ins, ctx, rci, prescan);
                return rci;
            case "DTR":
                return DtrOp(ins, ctx, rci, prescan);
            case "DDT":
                DdtOp(ins, ctx, rci, prescan);
                return rci;
            case "LPF":
            case "HPF":
            case "NTCH":
            case "DERV":
            case "LDL2":
                FilterOp(ins, ctx, rci, prescan);
                return rci;

            case "JSR":
                // Official JSR execution table: during prescan the rung is set to false (no
                // call, and downstream logic sees false); the controller instead executes all
                // subroutines once during prescan — see ScanPrograms' prescan pass.
                if (prescan) return false;
                if (rci) CallSubroutine(ins, ctx);
                return rci;

            case "RET":
                _returnRequested = true;
                return rci;

            case "FOR":
                ForOp(ins, ctx, rci, prescan);
                return rci;

            case "BRK":
                // Official: BRK stops executing the current routine and returns to the instruction
                // following the calling FOR instruction (it also ends the FOR loop).
                if (rci) { _returnRequested = true; _breakRequested = true; }
                return rci;

            case "JMP":
            case "LBL":
                // handled at rung level (jump/label bookkeeping above)
                return rci;

            case "MCR":
                Mcr(ins, ctx);
                return rci;

            case "MSG":
                // Simulator: MSG is a no-op completing immediately (real CIP messaging needs hardware).
                return rci;

            case "JXR":
                // JXR calls an external routine (a DLL in real Logix). The simulator has no
                // external-routine concept, so JXR is a no-op call: RCO = RCI, nothing executes,
                // parameters are not transferred. Projects using JXR run unchanged.
                return rci;

            case "GSV":
                if (rci) Gsv(ins, ctx);
                return rci;

            case "SSV":
                if (rci) Ssv(ins, ctx);
                return rci;

            case "SBR":
                // SBR is the subroutine-header instruction that receives the input parameters passed
                // by the JSR (official: jump-to-subroutine--jsr---subroutine--sbr---and-re). It is a
                // declaration, not an executable operation: the engine's JSR parameter semantics are
                // PENDING VERIFICATION and currently ignored, so SBR is a benign no-op that lets a
                // subroutine's header rung scan without raising the unknown-instruction fault.
                return rci;

            case "REF":
                // REF (Reference) associates a reference (REF_TO_AXIS_*) with the address of an axis
                // or coordinate system (AXIS_*). It is a transitional instruction: "the instruction
                // uses the Source address to populate the Reference" (official reference--ref-). The
                // AXIS_* / REF_TO_AXIS_* / COORDINATE_SYSTEM type definitions are not in the captured
                // corpus, so the engine resolves both operands (so an imported REF rung scans without
                // faulting) and otherwise treats the population as opaque — flagged PENDING
                // VERIFICATION in HARDWARE_PENDING. RCO always equals RCI.
                if (ins.Operands.Count > 0) _memory.Resolve(Operand(ins, 0), ctx?.Name);
                if (ins.Operands.Count > 1) _memory.Resolve(Operand(ins, 1), ctx?.Name);
                return rci;

            default:
                Fault(4, 23, $"Unknown instruction '{ins.Mnemonic}' in routine scan.", major: true);
                return rci;
        }
    }

    private string Operand(Model.InstructionInstance ins, int index) =>
        index < ins.Operands.Count ? ins.Operands[index] : "";

    // ---------- operand reading ----------

    private OperandValue ResolveValue(string operand, Program? ctx)
    {
        if (operand.Length == 0) return OperandValue.None;

        // immediates
        if (operand == "?") return OperandValue.None;
        if (operand[0] == '\'' || operand[0] == '"')
            return new OperandValue { Kind = OperandValueKind.String, Str = ValueLoader.ParseStringLiteral(operand) };
        if (IsNumericLiteral(operand))
        {
            // integer vs real: real literals contain '.', 'e'/'E' (without radix prefix)
            if (!operand.Contains('#') && (operand.Contains('.') || operand.Contains('e') || operand.Contains('E')))
                return new OperandValue { Kind = OperandValueKind.Real, Real = ValueLoader.ParseReal(operand) };
            return new OperandValue { Kind = OperandValueKind.Int, Int = ValueLoader.ParseInteger(operand) };
        }

        // tag reference
        var r = _memory.Resolve(operand, ctx?.Name);
        if (!r.IsValid) return OperandValue.None;

        if (DataTypeInfo.TryParseName(r.TypeName, out var bt))
        {
            switch (bt)
            {
                case LogixDataType.Bool:
                    return new OperandValue { Kind = OperandValueKind.Bool, Bool = _memory.GetBool(r) };
                case LogixDataType.Real:
                    return new OperandValue { Kind = OperandValueKind.Real, Real = _memory.GetReal(r) };
                case LogixDataType.LReal:
                    return new OperandValue { Kind = OperandValueKind.Real, Real = _memory.GetLreal(r) };
                case LogixDataType.String:
                case LogixDataType.OString:
                case LogixDataType.ShortString:
                    var (len, text) = _memory.GetString(r);
                    return new OperandValue { Kind = OperandValueKind.String, Str = text };
            }
        }
        if (r.TypeName.Equals("TIMER", StringComparison.OrdinalIgnoreCase) ||
            r.TypeName.Equals("COUNTER", StringComparison.OrdinalIgnoreCase) ||
            r.TypeName.Equals("MESSAGE", StringComparison.OrdinalIgnoreCase))
            return new OperandValue { Kind = OperandValueKind.Struct };

        // Integral types — Logix signedness: SINT/INT/DINT/LINT are SIGNED, the U*/BYTE/WORD/
        // DWORD/LWORD forms are unsigned. (Reading signed types as unsigned broke negative
        // operands: ABS(-5) resolved 0xFFFFFFFB and produced -5 back.)
        long v = r.TypeName.ToUpperInvariant() switch
        {
            "SINT" => (sbyte)r.Instance.Data[r.Offset],
            "USINT" or "BYTE" => r.Instance.Data[r.Offset],
            "INT" => (short)System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(r.Instance.Data.AsSpan(r.Offset, 2)),
            "UINT" or "WORD" => System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(r.Instance.Data.AsSpan(r.Offset, 2)),
            "DINT" => (int)System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(r.Instance.Data.AsSpan(r.Offset, 4)),
            "UDINT" or "DWORD" => (long)System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(r.Instance.Data.AsSpan(r.Offset, 4)),
            "LINT" => System.Buffers.Binary.BinaryPrimitives.ReadInt64LittleEndian(r.Instance.Data.AsSpan(r.Offset, 8)),
            "ULINT" or "LWORD" => (long)System.Buffers.Binary.BinaryPrimitives.ReadUInt64LittleEndian(r.Instance.Data.AsSpan(r.Offset, 8)),
            _ => ReadSignedDefault(r),
        };
        return new OperandValue { Kind = OperandValueKind.Int, Int = v };
    }

    private long ReadSignedDefault(TagRef r)
    {
        try { return System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(r.Instance.Data.AsSpan(r.Offset, 4)); }
        catch { return 0; }
    }



    private static bool IsNumericLiteral(string s)
    {
        if (s.Length == 0) return false;
        char c = s[0];
        if (char.IsDigit(c)) return true;
        if ((c == '+' || c == '-') && s.Length > 1 && char.IsDigit(s[1])) return true;
        if (s.Length > 2 && s[1] == '#' && "0123456789".Contains(s[0])) return true; // 16#.. 8#.. 2#..
        return false;
    }

    private bool ReadBit(string operand, Program? ctx)
    {
        if (operand.Length == 0) return false;
        // bit-of-word suffix handled by resolver (".5")
        var r = _memory.Resolve(operand, ctx?.Name);
        if (!r.IsValid) return false;
        return _memory.GetBool(r);
    }

    private void WriteBit(string operand, Program? ctx, bool value)
    {
        if (operand.Length == 0) return;
        var r = _memory.Resolve(operand, ctx?.Name);
        if (!r.IsValid) return;
        _memory.SetBool(r, value);
    }

    private bool OneShotPulse(Model.InstructionInstance ins, Program? ctx, bool rci, bool prescan)
    {
        // ONS (official): single "storage bit" operand; RCO is the one-scan pulse.
        // Prescan: storage=TRUE (prevents a first-scan trigger).
        // RCI false: storage=false, RCO=false. RCI true: pulse when storage was false.
        var operand = Operand(ins, 0);
        if (operand.Length == 0) return rci;
        var r = _memory.Resolve(operand, ctx?.Name);
        if (!r.IsValid) return rci;
        if (prescan)
        {
            _memory.SetBool(r, true);
            return rci;
        }
        bool storage = _memory.GetBool(r);
        if (!rci)
        {
            _memory.SetBool(r, false);
            return false;
        }
        _memory.SetBool(r, true);
        return !storage;
    }

    private bool OneShotOutput(Model.InstructionInstance ins, Program? ctx, bool rci, bool rising, bool prescan)
    {
        // OSR/OSF (official): two operands — storage bit + output bit. RCO = RCI always;
        // the output-bit operand is set for one scan on the edge.
        // OSF prescan (official): storage=false, output=false.
        // OSR prescan (assumed mirror of ONS): storage=true, output=false — prevents a spurious
        // first-scan output when RCI is true. PENDING VERIFICATION.
        if (ins.Operands.Count < 2) return rci;
        var storageR = _memory.Resolve(ins.Operands[0], ctx?.Name);
        var outputR = _memory.Resolve(ins.Operands[1], ctx?.Name);
        if (!storageR.IsValid || !outputR.IsValid) return rci;

        if (prescan)
        {
            _memory.SetBool(storageR, !rising);
            _memory.SetBool(outputR, false);
            return rci;
        }

        if (rci)
        {
            bool edge = rising && !_memory.GetBool(storageR);
            _memory.SetBool(storageR, true);
            _memory.SetBool(outputR, edge);
        }
        else
        {
            bool edge = !rising && _memory.GetBool(storageR);
            _memory.SetBool(storageR, false);
            _memory.SetBool(outputR, edge);
        }
        return rci;
    }

    // ---------- timers ----------

    private string TimerKey(Model.InstructionInstance ins, Program? ctx) =>
        (ctx?.Name ?? "") + "\u0000T\u0000" + Operand(ins, 0);

    private static bool HasPseudoOperand(Model.InstructionInstance ins, int index) =>
        ins.Operands.Count > index && ins.Operands[index] != "?" && ins.Operands[index].Length > 0;

    private bool ExecTon(Model.InstructionInstance ins, Program? ctx, bool rci, bool prescan)
    {
        // Official TON semantics (docs\raw-help\timer-and-counter-instructions\timer-on-delay--ton-.txt):
        // 1 ms time base; ACC += (now - lastScan); .DN when .ACC >= .PRE; timing pauses while .DN is
        // set; rung-false resets .EN/.TT/.DN/.ACC; RCO = RCI; major fault type 4 / code 34 on .PRE<0/.ACC<0.
        var timerRef = _memory.Resolve(Operand(ins, 0), ctx?.Name);
        if (!timerRef.IsValid) return rci;
        var data = timerRef.Instance.Data;
        int off = timerRef.Offset;

        if (prescan)
        {
            // Official prescan: .EN/.TT/.DN cleared, .ACC = 0.
            SetBit(data, off + 8, 0, false);
            SetBit(data, off + 8, 1, false);
            SetBit(data, off + 8, 2, false);
            WriteInt32(data, off + 4, 0);
            return rci;
        }

        if (rci)
        {
            if (HasPseudoOperand(ins, 1))
            {
                int preset = (int)ResolveNumeric(ins.Operands[1], ctx);
                WriteInt32(data, off, preset);
                if (preset < 0) Fault(4, 34, $"TON preset negative on '{Operand(ins, 0)}'.", major: true);
            }
            int pre = ReadInt32(data, off);
            int acc = ReadInt32(data, off + 4);

            SetBit(data, off + 8, 0, true);   // .EN = RCI
            bool dn = GetBit(data, off + 8, 2);

            if (dn)
            {
                // Paused: official — .DN set pauses timing; clearing .DN resumes.
                SetBit(data, off + 8, 1, false); // .TT off while paused/done
            }
            else
            {
                long last = _timerLastScan.TryGetValue(TimerKey(ins, ctx), out var l) ? l : _clockMs;
                acc += (int)(_clockMs - last);
                _timerLastScan[TimerKey(ins, ctx)] = _clockMs;
                if (acc < 0)
                {
                    WriteInt32(data, off + 4, 0);
                    Fault(4, 34, $"TON accumulator negative on '{Operand(ins, 0)}'.", major: true);
                    acc = 0;
                }
                WriteInt32(data, off + 4, acc);
                if (acc >= pre)
                {
                    SetBit(data, off + 8, 1, false); // .TT off
                    SetBit(data, off + 8, 2, true);  // .DN on
                }
                else
                {
                    SetBit(data, off + 8, 1, true);  // .TT on
                    SetBit(data, off + 8, 2, false);
                }
            }
            return rci; // official: RCO = RCI
        }
        else
        {
            // Official rung-false behavior: reset everything.
            SetBit(data, off + 8, 0, false);
            SetBit(data, off + 8, 1, false);
            SetBit(data, off + 8, 2, false);
            WriteInt32(data, off + 4, 0);
            _timerLastScan.Remove(TimerKey(ins, ctx));
            return rci;
        }
    }

    private bool ExecTof(Model.InstructionInstance ins, Program? ctx, bool rci, bool prescan)
    {
        // Official TOF semantics (timer-off-delay--tof-.txt):
        // Non-retentive off-delay; accumulates while rung-condition-in is FALSE.
        // .DN is a double negative: "when cleared indicates the timing operation is complete (or paused)".
        // Rung true: .EN=1, .TT=0, .DN=1, .ACC=0. Rung false: .EN=0; while .ACC<.PRE: .TT=1 (timing);
        // on completion the timer clears .DN to false and stops accumulating.
        // Prescan: .EN/.TT/.DN=0, .ACC=.PRE. Major fault 4/34 on .PRE<0/.ACC<0.
        var r = _memory.Resolve(Operand(ins, 0), ctx?.Name);
        if (!r.IsValid) return rci;
        var data = r.Instance.Data;
        int off = r.Offset;

        if (prescan)
        {
            SetBit(data, off + 8, 0, false);
            SetBit(data, off + 8, 1, false);
            SetBit(data, off + 8, 2, false);
            WriteInt32(data, off + 4, ReadInt32(data, off)); // .ACC = .PRE (official)
            return rci;
        }

        if (HasPseudoOperand(ins, 1))
        {
            int preset = (int)ResolveNumeric(ins.Operands[1], ctx);
            WriteInt32(data, off, preset);
            if (preset < 0) Fault(4, 34, $"TOF preset negative on '{Operand(ins, 0)}'.", major: true);
        }

        if (rci)
        {
            SetBit(data, off + 8, 0, true);   // .EN
            SetBit(data, off + 8, 1, false);  // .TT
            SetBit(data, off + 8, 2, true);   // .DN (not complete)
            WriteInt32(data, off + 4, 0);     // .ACC = 0
            _timerLastScan.Remove(TimerKey(ins, ctx));
        }
        else
        {
            SetBit(data, off + 8, 0, false); // .EN
            int pre = ReadInt32(data, off);
            int acc = ReadInt32(data, off + 4);
            if (acc < pre)
            {
                long last = _timerLastScan.TryGetValue(TimerKey(ins, ctx), out var l) ? l : _clockMs;
                acc += (int)(_clockMs - last);
                _timerLastScan[TimerKey(ins, ctx)] = _clockMs;
                if (acc < 0)
                {
                    WriteInt32(data, off + 4, 0);
                    Fault(4, 34, $"TOF accumulator negative on '{Operand(ins, 0)}'.", major: true);
                    acc = 0;
                }
                WriteInt32(data, off + 4, acc);
                if (acc >= pre)
                {
                    SetBit(data, off + 8, 1, false); // .TT off — complete
                    SetBit(data, off + 8, 2, false); // .DN cleared = complete (official)
                }
                else
                {
                    SetBit(data, off + 8, 1, true);  // .TT on — timing
                    SetBit(data, off + 8, 2, true);  // .DN still 1 (not complete)
                }
            }
            else
            {
                // Already complete: hold state, stop accumulating (official: accumulates until
                // disabled or complete).
                SetBit(data, off + 8, 1, false);
                SetBit(data, off + 8, 2, false);
            }
        }
        return rci; // official: RCO = RCI in both states
    }

    private bool ExecRto(Model.InstructionInstance ins, Program? ctx, bool rci, bool prescan)
    {
        // Official RTO semantics (retentive-timer-on--rto-.txt):
        // Retentive on-delay: same accumulation as TON, but rung-false only clears .EN/.TT —
        // .ACC and .DN are retained. Prescan: .EN/.TT cleared (.ACC retained).
        // Pause via .DN (set = paused), resume by clearing .DN. Major fault 4/34 on .PRE<0/.ACC<0.
        var r = _memory.Resolve(Operand(ins, 0), ctx?.Name);
        if (!r.IsValid) return rci;
        var data = r.Instance.Data;
        int off = r.Offset;

        if (prescan)
        {
            SetBit(data, off + 8, 0, false);
            SetBit(data, off + 8, 1, false);
            return rci;
        }

        if (HasPseudoOperand(ins, 1))
        {
            int preset = (int)ResolveNumeric(ins.Operands[1], ctx);
            WriteInt32(data, off, preset);
            if (preset < 0) Fault(4, 34, $"RTO preset negative on '{Operand(ins, 0)}'.", major: true);
        }

        if (rci)
        {
            SetBit(data, off + 8, 0, true); // .EN
            bool dn = GetBit(data, off + 8, 2);
            if (dn)
            {
                SetBit(data, off + 8, 1, false); // paused/done: no accumulation
            }
            else
            {
                long last = _timerLastScan.TryGetValue(TimerKey(ins, ctx), out var l) ? l : _clockMs;
                int acc = ReadInt32(data, off + 4) + (int)(_clockMs - last);
                _timerLastScan[TimerKey(ins, ctx)] = _clockMs;
                if (acc < 0)
                {
                    WriteInt32(data, off + 4, 0);
                    Fault(4, 34, $"RTO accumulator negative on '{Operand(ins, 0)}'.", major: true);
                    acc = 0;
                }
                WriteInt32(data, off + 4, acc);
                int pre = ReadInt32(data, off);
                if (acc >= pre)
                {
                    SetBit(data, off + 8, 1, false);
                    SetBit(data, off + 8, 2, true);
                }
                else
                {
                    SetBit(data, off + 8, 1, true);
                    SetBit(data, off + 8, 2, false);
                }
            }
        }
        else
        {
            SetBit(data, off + 8, 0, false); // .EN
            SetBit(data, off + 8, 1, false); // .TT
            // .ACC and .DN retained (retentive). Drop the timing reference so the disabled
            // period is not accumulated when the rung becomes true again.
            _timerLastScan.Remove(TimerKey(ins, ctx));
        }
        return rci;
    }

    // ---------- counters ----------

    private bool ExecCtu(Model.InstructionInstance ins, Program? ctx, bool rci, bool prescan)
    {
        // Official CTU semantics (count-up--ctu-.txt):
        // .CU is the edge memory ("contains rung-condition-in when the instruction was last
        // executed"); prescan sets .CU=true to prevent an invalid first-scan increment.
        // RCI true && .CU false -> .ACC += 1; then .CU = RCI. .DN (set = complete) is the level
        // .ACC >= .PRE and remains set while counting continues. .OV on passing 2,147,483,647.
        var r = _memory.Resolve(Operand(ins, 0), ctx?.Name);
        if (!r.IsValid) return rci;
        var data = r.Instance.Data;
        int off = r.Offset;

        if (prescan)
        {
            SetBit(data, off + 8, 3, true); // .CU
            return rci;
        }

        if (HasPseudoOperand(ins, 1))
            WriteInt32(data, off, (int)ResolveNumeric(ins.Operands[1], ctx));

        bool cu = GetBit(data, off + 8, 3);
        if (rci)
        {
            if (!cu)
            {
                long next = (long)ReadInt32(data, off + 4) + 1;
                if (next > int.MaxValue)
                {
                    WriteInt32(data, off + 4, int.MaxValue);
                    SetBit(data, off + 8, 1, true); // .OV (clamp; exact wrap behavior PENDING VERIFICATION)
                }
                else WriteInt32(data, off + 4, (int)next);
            }
            SetBit(data, off + 8, 3, true); // .CU = RCI
        }
        else
        {
            SetBit(data, off + 8, 3, false); // .CU cleared
        }

        SetBit(data, off + 8, 0, ReadInt32(data, off + 4) >= ReadInt32(data, off)); // .DN level
        return rci;
    }

    private bool ExecCtd(Model.InstructionInstance ins, Program? ctx, bool rci, bool prescan)
    {
        // Official CTD semantics (count-down--ctd-.txt):
        // .CD is the edge memory; prescan sets .CD=true. RCI true && .CD false -> .ACC -= 1;
        // then .CD = RCI. .DN double-negative: "when clear indicates the counting operation is
        // complete" — modeled as complete when .ACC <= .PRE (inference from the .PRE description;
        // the CTD flow chart image is not in the text capture — PENDING VERIFICATION).
        var r = _memory.Resolve(Operand(ins, 0), ctx?.Name);
        if (!r.IsValid) return rci;
        var data = r.Instance.Data;
        int off = r.Offset;

        if (prescan)
        {
            SetBit(data, off + 8, 4, true); // .CD
            return rci;
        }

        if (HasPseudoOperand(ins, 1))
            WriteInt32(data, off, (int)ResolveNumeric(ins.Operands[1], ctx));

        bool cd = GetBit(data, off + 8, 4);
        if (rci)
        {
            if (!cd)
            {
                long next = (long)ReadInt32(data, off + 4) - 1;
                if (next < int.MinValue)
                {
                    WriteInt32(data, off + 4, int.MinValue);
                    SetBit(data, off + 8, 2, true); // .UN underflow
                }
                else WriteInt32(data, off + 4, (int)next);
            }
            SetBit(data, off + 8, 4, true); // .CD = RCI
        }
        else
        {
            SetBit(data, off + 8, 4, false); // .CD cleared
        }

        SetBit(data, off + 8, 0, ReadInt32(data, off + 4) > ReadInt32(data, off)); // .DN (cleared = complete)
        return rci;
    }

    private void ResetTag(string operand, Program? ctx)
    {
        // RES (official RES page): TIMER/COUNTER — .ACC to 0, control status bits to false.
        // CONTROL — .POS to 0, control status bits to false (.LEN is preserved).
        var r = _memory.Resolve(operand, ctx?.Name);
        if (!r.IsValid) return;
        var data = r.Instance.Data;
        int off = r.Offset;
        if (r.Instance.SystemKind == SystemStructKind.Timer || r.Instance.SystemKind == SystemStructKind.Counter)
        {
            WriteInt32(data, off + 4, 0); // .ACC
            data[off + 8] = 0;            // all status bits
            _timerLastScan.Remove((ctx?.Name ?? "") + "\u0000T\u0000" + operand);
        }
        else if (r.Instance.SystemKind == SystemStructKind.Control)
        {
            WriteInt32(data, off + 4, 0); // .POS
            data[off + 8] = 0;            // .EN/.DN/.EM/.EU
        }
        else
        {
            Array.Clear(data, off, Math.Min(r.Size, data.Length - off));
        }
    }

    // ---------- compare / math / move ----------

    private bool Compare(Model.InstructionInstance ins, Program? ctx)
    {
        var a = ResolveValue(Operand(ins, 0), ctx);
        var b = ResolveValue(Operand(ins, 1), ctx);
        int cmp = CompareValues(a, b);
        return Mn(ins) switch
        {
            "LT" => cmp < 0,
            "LE" => cmp <= 0,
            "EQ" => cmp == 0,
            "NE" => cmp != 0,
            "GT" => cmp > 0,
            "GE" => cmp >= 0,
            _ => false,
        };
    }

    private static int CompareValues(OperandValue a, OperandValue b)
    {
        if (a.Kind == OperandValueKind.String && b.Kind == OperandValueKind.String)
            return string.CompareOrdinal(a.Str, b.Str);
        double da = ToDouble(a), db = ToDouble(b);
        return da.CompareTo(db);
    }

    private static double ToDouble(OperandValue v) => v.Kind switch
    {
        OperandValueKind.Bool => v.Bool ? 1 : 0,
        OperandValueKind.Int => v.Int,
        OperandValueKind.Real => v.Real,
        _ => 0,
    };

    /// <summary>BTD (ladder-only per the official page; operands Source, SourceBit, Destination,
    /// DestinationBit, Length): copy Length bits from SourceBit into DestinationBit. Bits running
    /// past the destination width are dropped (no wrap); SINT/INT operands zero-fill to the
    /// 32-bit field per the official note.</summary>
    private void BitFieldDistribute(Model.InstructionInstance ins, Program? ctx)
    {
        var srcRef = _memory.Resolve(Operand(ins, 0), ctx?.Name);
        var dstRef = _memory.Resolve(Operand(ins, 2), ctx?.Name);
        if (!srcRef.IsValid || !dstRef.IsValid) return;

        ulong src = BtdWidth(ResolveValue(Operand(ins, 0), ctx).Int, srcRef.TypeName);
        ulong dst = BtdWidth(ResolveValue(Operand(ins, 2), ctx).Int, dstRef.TypeName);
        int srcBit = BtdClamp(ResolveValue(Operand(ins, 1), ctx).Int, 0, 31);
        int dstBit = BtdClamp(ResolveValue(Operand(ins, 3), ctx).Int, 0, 31);
        int length = BtdClamp(ResolveValue(Operand(ins, 4), ctx).Int, 1, 32);

        ulong field = (src >> srcBit) & BtdMask(length);
        int keep = Math.Min(length, 32 - dstBit); // destination-side overflow is dropped
        ulong mask = BtdMask(keep);
        dst = (dst & ~(mask << dstBit)) | ((field & mask) << dstBit);
        WriteDestIntegral(dstRef, (long)dst);
    }

    /// <summary>Mask of the low <paramref name="n"/> bits (n = 0..32).</summary>
    private static ulong BtdMask(int n) => n >= 32 ? 0xFFFFFFFFUL : (1UL << n) - 1;

    private static int BtdClamp(long v, int lo, int hi) => (int)Math.Max(lo, Math.Min(hi, v));

    /// <summary>Zero-fill an integer operand to its storage width (official: SINT/INT zero-fill).</summary>
    private static ulong BtdWidth(long value, string typeName) => typeName.ToUpperInvariant() switch
    {
        "SINT" => (ulong)(value & 0xFF),
        "INT" => (ulong)(value & 0xFFFF),
        _ => (ulong)value & 0xFFFFFFFFUL,
    };

    /// <summary>Per-instruction RCI edge memory for FBC. The official trigger is the
    /// false→true transition of EnableIn; the flow charts are image-only in the help corpus,
    /// so the documented prose (search on the edge, .IN selects the mode, .POS resumes) governs.</summary>
    private readonly Dictionary<Model.InstructionInstance, bool> _fbcRise = new();

    /// <summary>FBC (File Bit Comparison): compares the bits of the Source DINT array with the
    /// Reference DINT array and records the bit number of each mismatch in the Result array.
    /// Pins: Source, Reference, Result, CmpControl, Length, Position, ResultControl,
    /// ResultLength, ResultPosition. CONTROL layout (generic CONTROL UDT): .LEN@0, .POS@4,
    /// bits@8 with .EN=0, .DN=2, .IN=5, .FD=6, .ER=7. Length/Position pins load the controls
    /// while uninitialized (.LEN == 0 / fresh start) so .POS can resume between triggers.
    /// .IN=0: all-mismatch mode (whole range per trigger); .IN=1: one mismatch per trigger,
    /// resuming at .POS. Rung-false clears .EN and retains state.</summary>
    private void FileBitCompare(Model.InstructionInstance ins, Program? ctx, bool rci)
    {
        bool prev = _fbcRise.TryGetValue(ins, out bool p) && p;
        _fbcRise[ins] = rci;

        var srcRef = _memory.Resolve(Operand(ins, 0), ctx?.Name);
        var refRef = _memory.Resolve(Operand(ins, 1), ctx?.Name);
        var resRef = _memory.Resolve(Operand(ins, 2), ctx?.Name);
        var cmpRef = _memory.Resolve(Operand(ins, 3), ctx?.Name);
        var resCtlRef = Operand(ins, 6).Length > 0 ? _memory.Resolve(Operand(ins, 6), ctx?.Name) : default;
        if (!srcRef.IsValid || !refRef.IsValid || !resRef.IsValid || !cmpRef.IsValid) return;

        byte[] c = cmpRef.Instance.Data;
        int co = cmpRef.Offset;
        SetBit(c, co + 8, 0, rci); // .EN = RCI
        int len = ReadInt32(c, co);
        if (len == 0) // uninitialized control: the Length pin loads it
        {
            len = BtdClamp(ResolveValue(Operand(ins, 4), ctx).Int, 0, int.MaxValue);
            WriteInt32(c, co, len);
        }
        if (len <= 0)
        {
            SetBit(c, co + 8, 7, true); // .ER
            Fault(4, 20, "FBC: .LEN <= 0", false);
            return;
        }
        SetBit(c, co + 8, 7, false);

        if (!rci || prev) return; // retain state; official work happens on the EnableIn edge

        int pos = ReadInt32(c, co + 4);
        bool fresh = pos == 0 && !GetBit(c, co + 8, 6) && !GetBit(c, co + 8, 2);
        if (fresh) pos = BtdClamp(ResolveValue(Operand(ins, 5), ctx).Int, 0, len);
        WriteInt32(c, co + 4, pos);

        byte[] rd = resRef.Instance.Data;
        int ro = resRef.Offset;
        byte[]? rc = resCtlRef.IsValid ? resCtlRef.Instance.Data : null;
        int rco = resCtlRef.IsValid ? resCtlRef.Offset : -1;
        int rLen = rc != null ? ReadInt32(rc, rco) : (resRef.Instance.Dimensions.Length > 0 ? resRef.Instance.Dimensions[0] : 0);
        if (rc != null && rLen == 0)
        {
            rLen = BtdClamp(ResolveValue(Operand(ins, 7), ctx).Int, 0, int.MaxValue);
            WriteInt32(rc, rco, rLen);
        }
        int rPos = rc != null ? ReadInt32(rc, rco + 4) : 0;
        if (rc != null && rPos == 0 && rLen > 0)
            rPos = BtdClamp(ResolveValue(Operand(ins, 8), ctx).Int, 0, rLen);

        int srcBits = (srcRef.Instance.Dimensions.Length > 0 ? srcRef.Instance.Dimensions[0] : 0) * 32;
        bool one = GetBit(c, co + 8, 5); // .IN search mode
        bool found = false;
        int stop = len;
        int b = pos;
        for (; b < len; b++)
        {
            if (srcBits > 0 && b >= srcBits)
            {
                SetBit(c, co + 8, 7, true);
                Fault(4, 20, "FBC: read past end of Source array", true);
                WriteInt32(c, co + 4, b);
                return;
            }
            int sv = ReadInt32(srcRef.Instance.Data, srcRef.Offset + (b / 32) * 4);
            int rv = ReadInt32(refRef.Instance.Data, refRef.Offset + (b / 32) * 4);
            if ((((sv >> (b % 32)) & 1) != 0) == (((rv >> (b % 32)) & 1) != 0)) continue;

            found = true;
            if (rc != null && rLen > 0)
            {
                if (rPos >= rLen) { SetBit(rc, rco + 8, 2, true); stop = b; break; } // result full
                WriteInt32(rd, ro + rPos * 4, b);
                rPos++;
                if (rPos >= rLen) SetBit(rc, rco + 8, 2, true); // result .DN when full
            }
            if (one) { stop = b + 1; break; } // one mismatch per trigger, resume after it
        }

        if (rc != null) WriteInt32(rc, rco + 4, rPos);
        WriteInt32(c, co + 4, stop);
        SetBit(c, co + 8, 6, found);                                  // .FD
        SetBit(c, co + 8, 2, stop >= len);                            // .DN when last bit compared
    }

    /// <summary>CPT (Compute): evaluates the expression operand and stores the result in Dest
    /// (official: ladder-only; evaluates whenever the rung is true). Type promotion follows the
    /// evaluator (REAL/LREAL operands or transcendental functions make the expression floating
    /// point); the write is type-aware through WriteRefValue.</summary>
    private void Compute(Model.InstructionInstance ins, Program? ctx)
    {
        string expr = Operand(ins, 1);
        if (string.IsNullOrWhiteSpace(expr)) return;
        var destRef = _memory.Resolve(Operand(ins, 0), ctx?.Name);
        if (!destRef.IsValid) return;
        if (!CptEvaluator.Evaluate(expr, name => ReadCptTag(name, ctx), out CptValue val)) return;
        WriteRefValue(destRef, val.ToDouble());
    }

    /// <summary>Resolves a CPT tag operand (program scope first, then controller scope) to a
    /// typed CptValue; null when the tag is unknown (the whole expression then fails to
    /// evaluate, leaving Dest untouched — no fault, per the official page).</summary>
    private CptValue? ReadCptTag(string name, Program? ctx)
    {
        var r = _memory.Resolve(name, ctx?.Name);
        if (!r.IsValid) r = _memory.Resolve(name, "");
        if (!r.IsValid) return null;
        double v = ReadRefValue(r);
        return r.TypeName.Trim().ToUpperInvariant() is "REAL" or "LREAL"
            ? CptValue.RealV(v)
            : CptValue.Int((long)v);
    }

    private bool LimitTest(Model.InstructionInstance ins, Program? ctx)
    {
        // Official operand order (help page "Limit (LIMIT)"): Low Limit, Test, High Limit.
        var low = ToDouble(ResolveValue(Operand(ins, 0), ctx));
        var test = ToDouble(ResolveValue(Operand(ins, 1), ctx));
        var high = ToDouble(ResolveValue(Operand(ins, 2), ctx));
        return test >= low && test <= high;
    }

    private long ResolveNumeric(string operand, Program? ctx)
    {
        var v = ResolveValue(operand, ctx);
        return v.Kind == OperandValueKind.Real ? (long)v.Real : v.Int;
    }

    private void MathOp(Model.InstructionInstance ins, Program? ctx)
    {
        var a = ResolveValue(Operand(ins, 0), ctx);
        var b = ResolveValue(Operand(ins, 1), ctx);
        var destRef = _memory.Resolve(Operand(ins, 2), ctx?.Name);
        if (!destRef.IsValid) return;

        double result = ins.Mnemonic.ToUpperInvariant() switch
        {
            "ADD" => ToDouble(a) + ToDouble(b),
            "SUB" => ToDouble(a) - ToDouble(b),
            "MUL" => ToDouble(a) * ToDouble(b),
            // Divide-by-zero: math-status condition like MOD — minor fault + zero result.
            // (The official math pages are not in the corpus; the fault code is provisional.)
            "DIV" => ToDouble(b) == 0 ? InvalidMath(ins, ctx, "divide by zero") : ToDouble(a) / ToDouble(b),
            _ => 0,
        };
        WriteMathResult(destRef, result);
    }

    /// <summary>
    /// Result type follows the destination (official data-conversion rule): REAL/LREAL
    /// destinations receive the real value, integral destinations receive it truncated toward
    /// zero. (Replaces an earlier operand-type-driven rule that could write float bits into an
    /// integral destination.)
    /// </summary>
    private void WriteMathResult(TagRef destRef, double result)
    {
        if (destRef.TypeName.Equals("REAL", StringComparison.OrdinalIgnoreCase)) _memory.SetReal(destRef, (float)result);
        else if (destRef.TypeName.Equals("LREAL", StringComparison.OrdinalIgnoreCase)) _memory.SetLreal(destRef, result);
        else WriteDestIntegral(destRef, (long)result); // truncation toward zero — official TRUNC page: "Truncating does not round the value; rather, the non-fractional part remains the same" (matches the data-conversion rule for integral destinations)
    }

    // ---------- math functions, logic, conversions (instruction-table completion) ----------

    private void MathFuncOp(Model.InstructionInstance ins, Program? ctx)
    {
        var src = ResolveValue(Operand(ins, 0), ctx);
        var destRef = _memory.Resolve(Operand(ins, 1), ctx?.Name);
        if (!destRef.IsValid) return;
        double x = ToDouble(src);
        double result = ins.Mnemonic.ToUpperInvariant() switch
        {
            "ABS" => Math.Abs(x),
            "NEG" => -x,
            "SQRT" when x < 0 => InvalidMath(ins, ctx, "square root of a negative value"),
            "SQRT" => Math.Sqrt(x),
            "LN" when x <= 0 => InvalidMath(ins, ctx, "natural log of a non-positive value"),
            "LN" => Math.Log(x),
            "LOG" when x <= 0 => InvalidMath(ins, ctx, "log base 10 of a non-positive value"),
            "LOG" => Math.Log10(x),
            "SIN" => Math.Sin(x),
            "COS" => Math.Cos(x),
            "TAN" => Math.Tan(x),
            "ASIN" when x < -1 || x > 1 => InvalidMath(ins, ctx, "arcsine outside [-1, 1]"),
            "ASIN" => Math.Asin(x),
            "ACOS" when x < -1 || x > 1 => InvalidMath(ins, ctx, "arccosine outside [-1, 1]"),
            "ACOS" => Math.Acos(x),
            "ATAN" => Math.Atan(x),
            "DEG" => x * (180.0 / Math.PI),
            "RAD" => x * (Math.PI / 180.0),
            "TRUNC" => Math.Truncate(x),
            _ => 0,
        };
        WriteMathResult(destRef, result);
    }

    private void MathFunc2Op(Model.InstructionInstance ins, Program? ctx)
    {
        var a = ResolveValue(Operand(ins, 0), ctx);
        var b = ResolveValue(Operand(ins, 1), ctx);
        var destRef = _memory.Resolve(Operand(ins, 2), ctx?.Name);
        if (!destRef.IsValid) return;
        double x = ToDouble(a), y = ToDouble(b);
        double result = ins.Mnemonic.ToUpperInvariant() switch
        {
            "EXPT" => Math.Pow(x, y),
            "MOD" when y == 0 => InvalidMath(ins, ctx, "modulo by zero"),
            "MOD" => x % y, // truncated remainder (integer semantics; operands are integral on real hardware)
            "ATAN2" => Math.Atan2(y, x),
            _ => 0,
        };
        WriteMathResult(destRef, result);
    }

    /// <summary>
    /// Math status condition: minor fault + zero result. Fault type/code are provisional —
    /// PENDING VERIFICATION against the official math-status-flag pages.
    /// </summary>
    private double InvalidMath(Model.InstructionInstance ins, Program? ctx, string what)
    {
        Fault(4, 25, $"{ins.Mnemonic}: {what}; result set to 0.", major: false);
        return 0;
    }

    private void LogicOp(Model.InstructionInstance ins, Program? ctx)
    {
        // AND/OR/XOR (official): Source A, Source B, Dest — bitwise on the operand values.
        long a = ResolveNumeric(Operand(ins, 0), ctx);
        long b = ResolveNumeric(Operand(ins, 1), ctx);
        var destRef = _memory.Resolve(Operand(ins, 2), ctx?.Name);
        if (!destRef.IsValid) return;
        long r = ins.Mnemonic.ToUpperInvariant() switch
        {
            "AND" => a & b,
            "OR" => a | b,
            "XOR" => a ^ b,
            _ => 0,
        };
        WriteDestIntegral(destRef, r);
    }

    private void LogicNotOp(Model.InstructionInstance ins, Program? ctx)
    {
        // NOT (official): Source, Dest — bitwise complement.
        long a = ResolveNumeric(Operand(ins, 0), ctx);
        var destRef = _memory.Resolve(Operand(ins, 1), ctx?.Name);
        if (!destRef.IsValid) return;
        WriteDestIntegral(destRef, ~a);
    }

    private bool MaskCompare(Model.InstructionInstance ins, Program? ctx)
    {
        // MEQ (official): Source, Mask, Compare — RCO true when ((Source XOR Compare) AND Mask) == 0.
        long s = ResolveNumeric(Operand(ins, 0), ctx);
        long m = ResolveNumeric(Operand(ins, 1), ctx);
        long c = ResolveNumeric(Operand(ins, 2), ctx);
        return ((s ^ c) & m) == 0;
    }

    private void ConversionOp(Model.InstructionInstance ins, Program? ctx)
    {
        var mnemonic = Mn(ins);
        var srcValue = ResolveValue(Operand(ins, 0), ctx);
        var destRef = _memory.Resolve(Operand(ins, 1), ctx?.Name);
        if (!destRef.IsValid) return;
        string srcText = srcValue.Kind == OperandValueKind.String ? srcValue.Str ?? "" : "";

        switch (mnemonic)
        {
            case "DTOS":
            {
                // Official note: a REAL source converts to DINT first; result is decimal text.
                long i = (long)Math.Truncate(ToDouble(srcValue));
                _memory.SetString(destRef, i.ToString(System.Globalization.CultureInfo.InvariantCulture));
                break;
            }
            case "RTOS":
                _memory.SetString(destRef, ToDouble(srcValue).ToString("G9", System.Globalization.CultureInfo.InvariantCulture));
                break;
            case "STOD":
            {
                // Official note: a floating-point source string truncates to the integer result.
                if (int.TryParse(srcText.Trim(), out int i32)) WriteDestIntegral(destRef, i32);
                else if (double.TryParse(srcText.Trim(), out double d)) WriteDestIntegral(destRef, (long)d);
                else Fault(4, 26, $"STOD: '{srcText}' is not numeric; destination unchanged.", major: false);
                break;
            }
            case "STOR":
                if (double.TryParse(srcText.Trim(), out double dReal)) _memory.SetReal(destRef, (float)dReal);
                else Fault(4, 26, $"STOR: '{srcText}' is not numeric; destination unchanged.", major: false);
                break;
            case "LOWER":
            case "UPPER":
                _memory.SetString(destRef, mnemonic == "LOWER" ? srcText.ToLowerInvariant() : srcText.ToUpperInvariant());
                break;
            case "TO_BCD":
            {
                // Decimal value -> packed BCD: each decimal digit becomes one nibble (BCD_TO's
                // official worked example confirms the packing: 16#12345678 <-> 12345678).
                long v = ResolveNumeric(Operand(ins, 0), ctx);
                string digits = Math.Abs(v).ToString(System.Globalization.CultureInfo.InvariantCulture);
                if (digits.Length * 4 > 64)
                {
                    Fault(4, 26, "TO_BCD: value exceeds 16 packed BCD digits.", major: false);
                    break;
                }
                ulong bcd = 0;
                foreach (char c in digits) bcd = (bcd << 4) | (uint)(c - '0');
                WriteDestIntegral(destRef, (long)bcd);
                break;
            }
            case "BCD_TO":
            {
                ulong v = (ulong)ResolveNumeric(Operand(ins, 0), ctx);
                long result = 0, mult = 1;
                bool ok = true;
                while (v != 0)
                {
                    int nibble = (int)(v & 0xF);
                    if (nibble > 9)
                    {
                        Fault(4, 26, "BCD_TO: non-BCD nibble in source.", major: false);
                        ok = false;
                        break;
                    }
                    result += nibble * mult;
                    mult *= 10;
                    v >>= 4;
                }
                if (ok) WriteDestIntegral(destRef, result);
                break;
            }
        }
    }

    private static void WriteDestIntegral(TagRef r, long value)
    {
        switch (r.TypeName.ToUpperInvariant())
        {
            case "SINT":
            case "USINT":
            case "BYTE":
                r.Instance.Data[r.Offset] = (byte)value;
                break;
            case "INT":
            case "UINT":
            case "WORD":
                System.Buffers.Binary.BinaryPrimitives.WriteInt16LittleEndian(r.Instance.Data.AsSpan(r.Offset, 2), (short)value);
                break;
            case "LINT":
            case "ULINT":
            case "LWORD":
                System.Buffers.Binary.BinaryPrimitives.WriteInt64LittleEndian(r.Instance.Data.AsSpan(r.Offset, 8), value);
                break;
            default:
                System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(r.Instance.Data.AsSpan(r.Offset, 4), (int)value);
                break;
        }
    }

    private void Move(Model.InstructionInstance ins, Program? ctx)
    {
        var destRef = _memory.Resolve(Operand(ins, 1), ctx?.Name);
        if (!destRef.IsValid) return;
        var source = Operand(ins, 0);

        if (DataTypeInfo.TryParseName(destRef.TypeName, out var bt) && bt == LogixDataType.String)
        {
            _memory.SetString(destRef, ValueLoader.ParseStringLiteral(source));
            return;
        }
        var v = ResolveValue(source, ctx);
        switch (destRef.TypeName.ToUpperInvariant())
        {
            case "REAL":
                _memory.SetReal(destRef, (float)ToDouble(v));
                break;
            case "LREAL":
                _memory.SetLreal(destRef, ToDouble(v));
                break;
            case "BOOL":
                _memory.SetBool(destRef, v.Kind == OperandValueKind.Bool ? v.Bool : ToDouble(v) != 0);
                break;
            default:
                WriteDestIntegral(destRef, v.Kind == OperandValueKind.Real ? (long)v.Real : v.Int);
                break;
        }
    }

    private void MaskedMove(Model.InstructionInstance ins, Program? ctx)
    {
        var destRef = _memory.Resolve(Operand(ins, 2), ctx?.Name);
        if (!destRef.IsValid) return;
        long src = ResolveNumeric(Operand(ins, 0), ctx);
        long mask = ResolveNumeric(Operand(ins, 1), ctx);
        long existing = ReadDestIntegral(destRef);
        WriteDestIntegral(destRef, (existing & ~mask) | (src & mask));
    }

    private long ReadDestIntegral(TagRef r) => r.TypeName.ToUpperInvariant() switch
    {
        "SINT" or "USINT" or "BYTE" => r.Instance.Data[r.Offset],
        "INT" or "UINT" or "WORD" => System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(r.Instance.Data.AsSpan(r.Offset, 2)),
        "LINT" or "ULINT" or "LWORD" => (long)System.Buffers.Binary.BinaryPrimitives.ReadUInt64LittleEndian(r.Instance.Data.AsSpan(r.Offset, 8)),
        _ => System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(r.Instance.Data.AsSpan(r.Offset, 4)),
    };

    private void ClearTag(string operand, Program? ctx)
    {
        var r = _memory.Resolve(operand, ctx?.Name);
        if (!r.IsValid) return;
        Array.Clear(r.Instance.Data, r.Offset, Math.Min(r.Size, r.Instance.Data.Length - r.Offset));
    }

    // ---------- string instructions (batch B) ----------

    private void StringOp(Model.InstructionInstance ins, Program? ctx)
    {
        var mnemonic = ins.Mnemonic.ToUpperInvariant();

        // Operand layout (official): CONCAT(A,B,Dest); MID(Src,Qty,Start,Dest);
        // FIND(Src,Search,Start,Result); DELETE(Src,Qty,Start,Dest); INSERT(A,B,Start,Dest).
        int destIndex = mnemonic == "CONCAT" ? 2 : 3;
        var destRef = _memory.Resolve(Operand(ins, destIndex), ctx?.Name);
        if (!destRef.IsValid) return;

        string Src(int i) => ResolveValue(Operand(ins, i), ctx) is { Kind: OperandValueKind.String } v ? v.Str ?? "" : "";
        int Num(int i) => (int)ResolveNumeric(Operand(ins, i), ctx); // 1-based positions

        string result;
        switch (mnemonic)
        {
            case "CONCAT":
                result = Src(0) + Src(1);
                break;

            case "MID":
            {
                string src = Src(0);
                int qty = Num(1), start = Num(2);
                if (start < 1 || qty < 0 || start - 1 + qty > src.Length)
                {
                    Fault(4, 27, $"MID: Start={start} Quantity={qty} outside source length {src.Length}; destination unchanged.", major: false);
                    return;
                }
                result = src.Substring(start - 1, qty);
                break;
            }

            case "FIND":
            {
                string src = Src(0), search = Src(1);
                int start = Num(2);
                if (start < 1) start = 1;
                int idx = search.Length == 0
                    ? start - 1 // empty search string: position is the start itself
                    : src.IndexOf(search, Math.Min(start - 1, src.Length), StringComparison.Ordinal);
                // Result is the 1-based position, or 0 when not found (convention; PENDING
                // VERIFICATION against the official FIND example).
                WriteDestIntegral(destRef, idx >= 0 ? idx + 1 : 0);
                return;
            }

            case "DELETE":
            {
                string src = Src(0);
                int qty = Num(1), start = Num(2);
                if (start < 1 || qty < 0 || start - 1 + qty > src.Length)
                {
                    Fault(4, 27, $"DELETE: Start={start} Quantity={qty} outside source length {src.Length}; destination unchanged.", major: false);
                    return;
                }
                result = src.Remove(start - 1, qty);
                break;
            }

            case "INSERT":
            {
                string a = Src(0), b = Src(1);
                int start = Num(2);
                if (start < 1 || start > a.Length + 1)
                {
                    Fault(4, 27, $"INSERT: Start={start} outside 1..{a.Length + 1}; destination unchanged.", major: false);
                    return;
                }
                result = a.Insert(start - 1, b);
                break;
            }

            default:
                return;
        }

        _memory.SetString(destRef, result);
    }

    // ---------- FFL/FFU — FIFO load/unload over a CONTROL structure ----------

    /// <summary>
    /// Official operand layout:
    ///   FFL(Source, FIFO, Control[, Length, Position])
    ///   FFU(FIFO, Destination, Control[, Length, Position])
    /// Length/Position are pseudo-operands that initialize CONTROL.LEN/.POS on prescan
    /// (official "pseudo-operand initialization"; Position is stateful, so it must NOT be
    /// rewritten every scan).
    ///
    /// The official execution flow charts are images absent from the text capture, so the data
    /// actions below are derived from the official CONTROL member descriptions — .DN inhibits
    /// loading until .POS &lt; .LEN; .EM and .DN are both set when .LEN &lt;= 0 or .POS &lt; 0; .EU
    /// prevents a false unload — combined with SLC-500 FIFO shift semantics (FFL stores at
    /// .POS and increments; FFU unloads element 0, shifts the loaded window down, decrements).
    /// PENDING VERIFICATION against real hardware.
    /// </summary>
    private void FifoOp(Model.InstructionInstance ins, Program? ctx, bool rci, bool prescan, bool load)
    {
        int fifoIndex = load ? 1 : 0;
        int dataOperand = load ? 0 : 1;

        var ctrl = _memory.Resolve(Operand(ins, 2), ctx?.Name);
        var fifo = _memory.Resolve(Operand(ins, fifoIndex), ctx?.Name);
        if (!ctrl.IsValid || ctrl.Instance == null) return;
        if (!fifo.IsValid || fifo.Instance == null) return;

        var cdata = ctrl.Instance.Data;

        if (prescan)
        {
            if (ins.Operands.Count > 3 && HasPseudoOperand(ins, 3))
                WriteInt32(cdata, 0, (int)ResolveNumeric(ins.Operands[3], ctx)); // .LEN init
            if (ins.Operands.Count > 4 && HasPseudoOperand(ins, 4))
                WriteInt32(cdata, 4, (int)ResolveNumeric(ins.Operands[4], ctx)); // .POS init
            SetBit(cdata, 8, load ? 0 : 3, false); // prescan clears the enable bit
            return;
        }

        SetBit(cdata, 8, load ? 0 : 3, rci); // .EN (FFL) / .EU (FFU) follow the rung
        if (!rci) return;

        int len = ReadInt32(cdata, 0);
        int pos = ReadInt32(cdata, 4);

        // Invalid configuration: .LEN <= 0 or .POS < 0 -> .EM and .DN set, no operation (official).
        if (len <= 0 || pos < 0)
        {
            SetBit(cdata, 8, 2, true); // .EM
            SetBit(cdata, 8, 1, true); // .DN
            return;
        }

        var inst = fifo.Instance;
        int elemCount = (int)Math.Max(1, inst.ElementCountOf());
        int elemSize = Math.Max(1, inst.Data.Length / elemCount);
        string elemType = inst.DataTypeName;

        if (load)
        {
            bool dn = GetBit(cdata, 8, 1);
            if (dn || pos >= len) return; // .DN inhibits loading until .POS < .LEN (official)
            if (pos >= elemCount) { SetBit(cdata, 8, 1, true); return; } // bounds guard

            var src = ResolveValue(Operand(ins, dataOperand), ctx);
            int slot = fifo.Offset + pos * elemSize;
            if (!WriteFifoElement(inst.Data, slot, elemType, src))
            {
                Fault(4, 27, $"FFL: cannot store operand of kind {src.Kind} into a {elemType} FIFO element.", major: false);
                return;
            }
            pos += 1;
            WriteInt32(cdata, 4, pos);
            SetBit(cdata, 8, 2, false); // .EM cleared — the FIFO now holds data
            if (pos >= len) SetBit(cdata, 8, 1, true); // .DN — FIFO full
        }
        else
        {
            bool em = GetBit(cdata, 8, 2);
            if (em || pos <= 0) return; // nothing loaded — cannot unload (.EU guards false unloads)

            var destRef = _memory.Resolve(Operand(ins, dataOperand), ctx?.Name);
            if (!destRef.IsValid) return;

            if (!ReadFifoElement(inst.Data, fifo.Offset, elemType, out double num, out bool ok))
            {
                Fault(4, 27, $"FFU: {elemType} FIFO elements are not supported for unload yet.", major: false);
                return;
            }
            if (destRef.TypeName.Equals("REAL", StringComparison.OrdinalIgnoreCase) ||
                destRef.TypeName.Equals("LREAL", StringComparison.OrdinalIgnoreCase))
                _memory.SetReal(destRef, (float)num);
            else
                WriteDestIntegral(destRef, (long)num);

            // Shift the loaded window down one element (SLC FIFO semantics).
            for (int i = 0; i < pos - 1; i++)
                Array.Copy(inst.Data, fifo.Offset + (i + 1) * elemSize, inst.Data, fifo.Offset + i * elemSize, elemSize);
            pos -= 1;
            WriteInt32(cdata, 4, pos);
            SetBit(cdata, 8, 1, false); // .DN cleared — no longer full
            if (pos <= 0) SetBit(cdata, 8, 2, true); // .EM — FIFO now empty
        }
    }

    /// <summary>Stores a source value into one FIFO element slot; false when the element type is unsupported.</summary>
    private static bool WriteFifoElement(byte[] data, int offset, string elemType, OperandValue src)
    {
        double d = ToDouble(src);
        switch (elemType.ToUpperInvariant())
        {
            case "SINT": data[offset] = (byte)(sbyte)d; return true;
            case "USINT":
            case "BYTE": data[offset] = (byte)d; return true;
            case "INT":
                System.Buffers.Binary.BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(offset, 2), (short)d); return true;
            case "UINT":
            case "WORD":
                System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(offset, 2), (ushort)d); return true;
            case "DINT": WriteInt32(data, offset, (int)d); return true;
            case "UDINT":
            case "DWORD":
                System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(offset, 4), (uint)d); return true;
            case "REAL":
                System.Buffers.Binary.BinaryPrimitives.WriteSingleLittleEndian(data.AsSpan(offset, 4), (float)d); return true;
            default:
                return false; // STRING/LREAL elements: unsupported for now
        }
    }

    /// <summary>Reads one FIFO element slot as a number; false when the element type is unsupported.</summary>
    private static bool ReadFifoElement(byte[] data, int offset, string elemType, out double num, out bool ok)
    {
        num = 0;
        switch (elemType.ToUpperInvariant())
        {
            case "SINT": num = (sbyte)data[offset]; ok = true; return true;
            case "USINT":
            case "BYTE": num = data[offset]; ok = true; return true;
            case "INT":
                num = System.Buffers.Binary.BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(offset, 2)); ok = true; return true;
            case "UINT":
            case "WORD":
                num = System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(offset, 2)); ok = true; return true;
            case "DINT": num = ReadInt32(data, offset); ok = true; return true;
            case "UDINT":
            case "DWORD":
                num = System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(offset, 4)); ok = true; return true;
            case "REAL":
                num = System.Buffers.Binary.BinaryPrimitives.ReadSingleLittleEndian(data.AsSpan(offset, 4)); ok = true; return true;
            default:
                ok = false; return false; // STRING/LREAL elements: unsupported for now
        }
    }

    // ---------- array (file) / shift instructions ----------

    /// <summary>
    /// COP / CPS — straight byte-to-byte copy of Length destination elements from Source to Dest
    /// (official: the instructions operate on contiguous memory). The byte count is clamped to both
    /// tags' remaining sizes (5580-era controllers clamp the copy to the source tag as well). CPS
    /// additionally applies the Mask operand per bit — dest = (src &amp; mask) | (dest &amp; ~mask);
    /// on the simulator its synchronous/atomic behaviour is identical to COP.
    /// </summary>
    private void CopyOp(Model.InstructionInstance ins, Program? ctx, bool rci, bool withMask)
    {
        if (!rci) return; // official: RCO = RCI; the copy happens only when enabled

        var src = _memory.Resolve(Operand(ins, 0), ctx?.Name);
        var dest = _memory.Resolve(Operand(ins, withMask ? 2 : 1), ctx?.Name);
        if (!src.IsValid || src.Instance == null || !dest.IsValid || dest.Instance == null) return;

        int length = (int)ResolveNumeric(Operand(ins, withMask ? 3 : 2), ctx);
        if (length <= 0) return;

        var sInst = src.Instance;
        var dInst = dest.Instance;
        int sElem = Math.Max(1, sInst.Data.Length / (int)Math.Max(1, sInst.ElementCountOf()));
        int dElem = Math.Max(1, dInst.Data.Length / (int)Math.Max(1, dInst.ElementCountOf()));

        int bytes = length * dElem;
        bytes = Math.Min(bytes, dInst.Data.Length - dest.Offset);
        bytes = Math.Min(bytes, sInst.Data.Length - src.Offset);
        if (bytes <= 0) return;

        if (!withMask)
        {
            Array.Copy(sInst.Data, src.Offset, dInst.Data, dest.Offset, bytes);
            return;
        }

        // CPS: per-bit mask — an integer immediate (bytes repeated across each element) or a tag/array.
        var maskVal = ResolveValue(Operand(ins, 1), ctx);
        var maskRef = _memory.Resolve(Operand(ins, 1), ctx?.Name);
        bool maskImmediate = maskVal.Kind == OperandValueKind.Int;
        byte[]? maskData = null;
        int maskOffset = 0, maskElem = 1;
        if (!maskImmediate)
        {
            if (maskRef.IsValid && maskRef.Instance != null)
            {
                maskData = maskRef.Instance.Data;
                maskOffset = maskRef.Offset;
                maskElem = Math.Max(1, maskData.Length / (int)Math.Max(1, maskRef.Instance.ElementCountOf()));
            }
            else
            {
                Fault(4, 27, "CPS: the Mask operand is not a valid tag or integer.", major: false);
                return;
            }
        }

        long maskImm = maskVal.Int;
        int elemSpan = Math.Min(dElem, maskImmediate ? 8 : maskElem);
        for (int i = 0; i < bytes; i++)
        {
            int m;
            if (maskImmediate) m = (int)((maskImm >> (8 * (i % elemSpan))) & 0xFF);
            else
            {
                int mi = maskOffset + (i / dElem) * maskElem + (i % dElem);
                m = mi < maskData!.Length ? maskData[mi] : 0;
            }
            int si = src.Offset + i;
            int di = dest.Offset + i;
            dInst.Data[di] = (byte)((sInst.Data[si] & m) | (dInst.Data[di] & ~m));
        }
    }

    /// <summary>FLL — fills the whole destination array with the source value (official operand
    /// order FLL(Source, Destination); the destination's element count drives the fill).</summary>
    private void FillOp(Model.InstructionInstance ins, Program? ctx, bool rci)
    {
        if (!rci) return;
        var dest = _memory.Resolve(Operand(ins, 1), ctx?.Name);
        if (!dest.IsValid || dest.Instance == null) return;
        var src = ResolveValue(Operand(ins, 0), ctx);

        var inst = dest.Instance;
        int elemCount = (int)Math.Max(1, inst.ElementCountOf());
        int elemSize = Math.Max(1, inst.Data.Length / elemCount);
        string elemType = inst.DataTypeName;

        for (int i = 0; i < elemCount; i++)
        {
            int off = dest.Offset + i * elemSize;
            if (off + elemSize > inst.Data.Length) break; // bounds guard
            if (!WriteFifoElement(inst.Data, off, elemType, src))
            {
                Fault(4, 27, $"FLL: cannot fill a {elemType} array with this source.", major: false);
                return;
            }
        }
    }

    /// <summary>
    /// BSL / BSR — shifts a window of .LEN bits starting at array bit 0 one position left (BSL) or
    /// right (BSR). The bit shifted out of the window is stored in .UL; the Source Bit fills the
    /// vacated position; .DN marks that a shift occurred; .ER sets on .LEN &lt; 0; .LEN past the
    /// array size is a major fault (type 4, code 20 — official). The flow charts are images absent
    /// from the text capture, so the action set follows the CONTROL member descriptions and the
    /// worked examples (PENDING VERIFICATION against hardware).
    /// </summary>
    private void BitShiftOp(Model.InstructionInstance ins, Program? ctx, bool rci, bool prescan, bool left)
    {
        var ctrl = _memory.Resolve(Operand(ins, 1), ctx?.Name);
        var arr = _memory.Resolve(Operand(ins, 0), ctx?.Name);
        if (!ctrl.IsValid || ctrl.Instance == null || !arr.IsValid || arr.Instance == null) return;
        var cdata = ctrl.Instance.Data;

        if (prescan && ins.Operands.Count > 3 && HasPseudoOperand(ins, 3))
            WriteInt32(cdata, 0, (int)ResolveNumeric(ins.Operands[3], ctx)); // .LEN init

        if (prescan || !rci)
        {
            // Official: prescan and rung-false clear .EN/.DN/.ER and .POS.
            SetBit(cdata, 8, 0, false); // .EN
            SetBit(cdata, 8, 1, false); // .DN
            SetBit(cdata, 8, 5, false); // .ER
            WriteInt32(cdata, 4, 0);    // .POS
            return;
        }

        SetBit(cdata, 8, 0, true); // .EN follows the rung

        int len = ReadInt32(cdata, 0);
        if (len < 0) { SetBit(cdata, 8, 5, true); return; } // .ER — official
        if (len == 0) return;

        var inst = arr.Instance;
        int availBits = (inst.Data.Length - arr.Offset) * 8;
        if (len > availBits)
        {
            Fault(4, 20, $"BSL/BSR: .LEN {len} exceeds the array size ({availBits} bits).", major: true);
            return;
        }

        bool sourceBit = ReadBit(Operand(ins, 2), ctx);
        int baseBit = arr.Offset * 8;
        bool ul = GetArrayBit(inst.Data, baseBit + (left ? len - 1 : 0));
        if (left)
        {
            // BSL: bits move up; the source fills bit 0 (the window's low end).
            for (int i = len - 1; i >= 1; i--)
                SetArrayBit(inst.Data, baseBit + i, GetArrayBit(inst.Data, baseBit + i - 1));
            SetArrayBit(inst.Data, baseBit, sourceBit);
        }
        else
        {
            // BSR: bits move down; the source fills the window's high end (bit .LEN-1).
            for (int i = 0; i <= len - 2; i++)
                SetArrayBit(inst.Data, baseBit + i, GetArrayBit(inst.Data, baseBit + i + 1));
            SetArrayBit(inst.Data, baseBit + len - 1, sourceBit);
        }
        SetBit(cdata, 8, 4, ul);   // .UL — the bit shifted out of the window
        SetBit(cdata, 8, 1, true); // .DN — a shift occurred
    }

    private static bool GetArrayBit(byte[] data, int bit) => (data[bit >> 3] & (1 << (bit & 7))) != 0;

    private static void SetArrayBit(byte[] data, int bit, bool value)
    {
        if (value) data[bit >> 3] |= (byte)(1 << (bit & 7));
        else data[bit >> 3] &= (byte)~(1 << (bit & 7));
    }

    /// <summary>
    /// LFL / LFU — LIFO load/unload sharing one CONTROL (official: same CONTROL as the paired
    /// instruction). Load writes at .POS and increments it (inhibited by .DN when full); unload
    /// pops the top element LIFO[.POS-1] into the destination and decrements .POS — no window
    /// shift, unlike FFU. .EU guards false unloads; .EM/.DN follow the loaded count. The flow
    /// charts are images absent from the text capture — derived from the CONTROL member
    /// descriptions (PENDING VERIFICATION against hardware).
    /// </summary>
    private void LifoOp(Model.InstructionInstance ins, Program? ctx, bool rci, bool prescan, bool load)
    {
        var ctrl = _memory.Resolve(Operand(ins, 2), ctx?.Name);
        var lifo = _memory.Resolve(Operand(ins, load ? 1 : 0), ctx?.Name);
        if (!ctrl.IsValid || ctrl.Instance == null || !lifo.IsValid || lifo.Instance == null) return;
        var cdata = ctrl.Instance.Data;

        if (prescan)
        {
            if (ins.Operands.Count > 3 && HasPseudoOperand(ins, 3))
                WriteInt32(cdata, 0, (int)ResolveNumeric(ins.Operands[3], ctx)); // .LEN init
            if (ins.Operands.Count > 4 && HasPseudoOperand(ins, 4))
                WriteInt32(cdata, 4, (int)ResolveNumeric(ins.Operands[4], ctx)); // .POS init
            SetBit(cdata, 8, 3, false); // prescan clears .EU
            return;
        }

        SetBit(cdata, 8, 3, rci); // .EU follows the rung
        if (!rci) return;

        int len = ReadInt32(cdata, 0);
        int pos = ReadInt32(cdata, 4);

        // Invalid configuration: .LEN <= 0 or .POS < 0 -> .EM and .DN set, no operation (official).
        if (len <= 0 || pos < 0)
        {
            SetBit(cdata, 8, 2, true); // .EM
            SetBit(cdata, 8, 1, true); // .DN
            return;
        }

        var inst = lifo.Instance;
        int elemCount = (int)Math.Max(1, inst.ElementCountOf());
        int elemSize = Math.Max(1, inst.Data.Length / elemCount);
        string elemType = inst.DataTypeName;

        if (load)
        {
            bool dn = GetBit(cdata, 8, 1);
            if (dn || pos >= len) return; // .DN inhibits loading until .POS < .LEN (official)
            if (pos >= elemCount) { SetBit(cdata, 8, 1, true); return; } // bounds guard

            var src = ResolveValue(Operand(ins, 0), ctx);
            int slot = lifo.Offset + pos * elemSize;
            if (!WriteFifoElement(inst.Data, slot, elemType, src))
            {
                Fault(4, 27, $"LFL: cannot store operand of kind {src.Kind} into a {elemType} LIFO element.", major: false);
                return;
            }
            pos += 1;
            WriteInt32(cdata, 4, pos);
            SetBit(cdata, 8, 2, false); // .EM cleared — the LIFO now holds data
            if (pos >= len) SetBit(cdata, 8, 1, true); // .DN — LIFO full
        }
        else
        {
            bool em = GetBit(cdata, 8, 2);
            if (em || pos <= 0) return; // nothing loaded — cannot unload

            var destRef = _memory.Resolve(Operand(ins, 1), ctx?.Name);
            if (!destRef.IsValid) return;

            if (!ReadFifoElement(inst.Data, lifo.Offset + (pos - 1) * elemSize, elemType, out double num, out bool ok))
            {
                Fault(4, 27, $"LFU: {elemType} LIFO elements are not supported for unload yet.", major: false);
                return;
            }
            if (destRef.TypeName.Equals("REAL", StringComparison.OrdinalIgnoreCase) ||
                destRef.TypeName.Equals("LREAL", StringComparison.OrdinalIgnoreCase))
                _memory.SetReal(destRef, (float)num);
            else
                WriteDestIntegral(destRef, (long)num);

            pos -= 1; // pop the top — no window shift (LIFO)
            WriteInt32(cdata, 4, pos);
            SetBit(cdata, 8, 1, false); // .DN cleared — no longer full
            if (pos <= 0) SetBit(cdata, 8, 2, true); // .EM — LIFO now empty
        }
    }

    // ---------- sequencers (SQI / SQL / SQO over CONTROL) ----------

    /// <summary>
    /// Shared sequencer gate: applies the prescan pseudo-operand initialization (.LEN/.POS from the
    /// Length/Position immediates) and the official .ER conditions (SQL page: .LEN &lt;= 0, .POS &lt; 0
    /// or .POS &gt; .LEN → .ER set, instruction must not execute). Returns the current .LEN/.POS.
    /// </summary>
    private bool SequencerGate(TagRef ctrl, Model.InstructionInstance ins, Program? ctx, bool prescan,
        int lenIdx, int posIdx, out int len, out int pos)
    {
        var cdata = ctrl.Instance!.Data;
        len = ReadInt32(cdata, 0);
        pos = ReadInt32(cdata, 4);
        if (prescan && ins.Operands.Count > lenIdx && HasPseudoOperand(ins, lenIdx))
        {
            WriteInt32(cdata, 0, (int)ResolveNumeric(ins.Operands[lenIdx], ctx));
            WriteInt32(cdata, 4, (int)ResolveNumeric(ins.Operands[posIdx], ctx));
            len = ReadInt32(cdata, 0);
            pos = ReadInt32(cdata, 4);
        }
        if (len <= 0 || pos < 0 || pos > len)
        {
            SetBit(cdata, 8, 5, true); // .ER
            return false;
        }
        return true;
    }

    /// <summary>Reads a mask operand as a zero-extended 32-bit value. Tag masks of SINT/INT width are
    /// zero-extended to DINT (official); immediates are used as given.</summary>
    private uint ReadMaskValue(string text, Program? ctx)
    {
        var r = _memory.Resolve(text, ctx?.Name);
        if (r.IsValid && r.Instance != null)
        {
            int size = r.TypeName.ToUpperInvariant() switch
            {
                "SINT" or "USINT" => 1,
                "INT" or "UINT" => 2,
                _ => 4,
            };
            uint m = 0;
            for (int i = 0; i < size && r.Offset + i < r.Instance.Data.Length; i++)
                m |= (uint)r.Instance.Data[r.Offset + i] << (8 * i);
            return m;
        }
        return (uint)ResolveNumeric(text, ctx);
    }

    /// <summary>
    /// SQL — Sequencer Load: stores Source into Array[.POS] and increments .POS; .DN sets when .POS
    /// reaches .LEN (further loads are inhibited until RES). Official major fault 4/20 when .POS
    /// exceeds the array size. RCO is undocumented on the official page — RCI passes through.
    /// </summary>
    private void SqlOp(Model.InstructionInstance ins, Program? ctx, bool rci, bool prescan)
    {
        var ctrl = _memory.Resolve(Operand(ins, 2), ctx?.Name);
        var arr = _memory.Resolve(Operand(ins, 0), ctx?.Name);
        if (!ctrl.IsValid || ctrl.Instance == null || !arr.IsValid || arr.Instance == null) return;

        if (prescan)
        {
            SetBit(ctrl.Instance.Data, 8, 0, true); // .EN set on prescan (official)
            SequencerGate(ctrl, ins, ctx, prescan: true, 3, 4, out _, out _); // .LEN/.POS init only
            return; // no data movement on prescan (engine convention, matches FFL)
        }
        if (!rci) { SetBit(ctrl.Instance.Data, 8, 0, false); return; } // rung false clears .EN
        SetBit(ctrl.Instance.Data, 8, 0, true); // .EN

        if (!SequencerGate(ctrl, ins, ctx, prescan: false, 3, 4, out int len, out int pos)) return;

        var inst = arr.Instance;
        int elemCount = (int)Math.Max(1, inst.ElementCountOf());
        int elemSize = Math.Max(1, inst.Data.Length / elemCount);
        string elemType = inst.DataTypeName;

        if (pos >= elemCount)
        {
            Fault(4, 20, $"SQL: position {pos} exceeds the array size {elemCount}.", major: true);
            return;
        }
        if (pos == len) { SetBit(ctrl.Instance.Data, 8, 1, true); return; } // .DN — fully loaded, inhibit

        var src = ResolveValue(Operand(ins, 1), ctx);
        int off = arr.Offset + pos * elemSize;
        if (off + elemSize <= inst.Data.Length && WriteFifoElement(inst.Data, off, elemType, src))
        {
            pos += 1;
            WriteInt32(ctrl.Instance.Data, 4, pos);
            if (pos == len) SetBit(ctrl.Instance.Data, 8, 1, true); // .DN when .POS = .LEN
        }
        else
        {
            Fault(4, 27, $"SQL: cannot load a {elemType} array with this source.", major: false);
        }
    }

    /// <summary>
    /// SQO — Sequencer Output: Dest = (Array[.POS] &amp; Mask) | (Dest &amp; ~Mask) (official masking
    /// rule), then .POS++ (.DN when .POS reaches .LEN; inhibited until RES). No instruction-specific
    /// faults — an out-of-range .POS sets .ER instead. RCO is undocumented — RCI passes through.
    /// </summary>
    private void SqoOp(Model.InstructionInstance ins, Program? ctx, bool rci, bool prescan)
    {
        var ctrl = _memory.Resolve(Operand(ins, 3), ctx?.Name);
        var arr = _memory.Resolve(Operand(ins, 0), ctx?.Name);
        var dest = _memory.Resolve(Operand(ins, 2), ctx?.Name);
        if (!ctrl.IsValid || ctrl.Instance == null || !arr.IsValid || arr.Instance == null ||
            !dest.IsValid || dest.Instance == null) return;

        if (prescan)
        {
            SetBit(ctrl.Instance.Data, 8, 0, true); // .EN set on prescan (official)
            SequencerGate(ctrl, ins, ctx, prescan: true, 4, 5, out _, out _); // .LEN/.POS init only
            return; // no data movement on prescan (engine convention, matches FFL)
        }
        if (!rci) { SetBit(ctrl.Instance.Data, 8, 0, false); return; }
        SetBit(ctrl.Instance.Data, 8, 0, true);

        if (!SequencerGate(ctrl, ins, ctx, prescan: false, 4, 5, out int len, out int pos)) return;

        var inst = arr.Instance;
        int elemCount = (int)Math.Max(1, inst.ElementCountOf());
        int elemSize = Math.Max(1, inst.Data.Length / elemCount);

        if (pos == len) { SetBit(ctrl.Instance.Data, 8, 1, true); return; } // .DN — sequence done
        if (pos >= elemCount) { SetBit(ctrl.Instance.Data, 8, 5, true); return; } // .ER — no output

        uint mask = ReadMaskValue(Operand(ins, 1), ctx);
        int size = Math.Min(elemSize, 4); // DINT-width masking (official operand types)
        int aOff = arr.Offset + pos * elemSize;
        for (int i = 0; i < size; i++)
        {
            int ai = aOff + i;
            int di = dest.Offset + i;
            if (ai >= inst.Data.Length || di >= dest.Instance.Data.Length) break;
            int mb = (int)((mask >> (8 * i)) & 0xFF);
            dest.Instance.Data[di] = (byte)((inst.Data[ai] & mb) | (dest.Instance.Data[di] & ~mb));
        }

        pos += 1;
        WriteInt32(ctrl.Instance.Data, 4, pos);
        if (pos == len) SetBit(ctrl.Instance.Data, 8, 1, true); // .DN when .POS = .LEN
    }

    /// <summary>
    /// SQI — Sequencer Input: RCO is true when (Array[.POS] &amp; Mask) equals (Source &amp; Mask)
    /// (official). SQI does not advance .POS — external logic steps the sequence when SQI runs
    /// without SQO. An out-of-range .POS sets .ER and clears RCO. Prescan only initializes
    /// .LEN/.POS (official: Prescan N/A otherwise).
    /// </summary>
    private bool SqiOp(Model.InstructionInstance ins, Program? ctx, bool rci, bool prescan)
    {
        var ctrl = _memory.Resolve(Operand(ins, 3), ctx?.Name);
        var arr = _memory.Resolve(Operand(ins, 0), ctx?.Name);
        if (!ctrl.IsValid || ctrl.Instance == null || !arr.IsValid || arr.Instance == null) return false;

        if (!SequencerGate(ctrl, ins, ctx, prescan, 4, 5, out int len, out int pos)) return false;
        if (prescan) return false; // official: Prescan N/A — no compare on prescan
        if (!rci) return false;

        var inst = arr.Instance;
        int elemCount = (int)Math.Max(1, inst.ElementCountOf());
        int elemSize = Math.Max(1, inst.Data.Length / elemCount);
        if (pos >= elemCount) { SetBit(ctrl.Instance.Data, 8, 5, true); return false; } // .ER

        uint mask = ReadMaskValue(Operand(ins, 1), ctx);
        var src = ResolveValue(Operand(ins, 2), ctx);
        if (!ReadFifoElement(inst.Data, arr.Offset + pos * elemSize, inst.DataTypeName, out double arrNum, out bool ok))
            return false;

        // 32-bit masked comparison (official operand types are SINT/INT/DINT)
        int a = (int)arrNum;
        int s = (int)ToDouble(src);
        return rci && ((a & (int)mask) == (s & (int)mask));
    }

    // ---------- Update 46: FAL (File Arithmetic and Logic) ----------
    /// <summary>FAL — File Arithmetic and Logic (official page: file-arithmetic_logic-fal).
    /// FAL(Control, Length, Position, Mode, Expression, Destination): evaluates an expression per
    /// element of the window [.POS .. .LEN-1] and writes results to Destination. Modes: ALL (whole
    /// window on one EnableIn false→true transition), INC (one element per false→true transition)
    /// or a numeric N (N elements per scan; once triggered, execution continues to completion even
    /// if EnableIn goes false). Array operands inside the expression and array Destinations are
    /// auto-indexed at the current .POS — consistent with all eight official worked examples, but
    /// the exact syntax appears only in ladder-diagram images (PENDING VERIFICATION). .POS &lt; 0 or
    /// .LEN &lt; 0 raises major fault 4/21 (official fault table); expression overflow sets .ER and
    /// stops.</summary>
    private void FalOp(Model.InstructionInstance ins, Program? ctx, bool rci, bool prescan)
    {
        var ctrl = _memory.Resolve(Operand(ins, 0), ctx?.Name);
        if (!ctrl.IsValid || ctrl.Instance == null) return;
        var cdata = ctrl.Instance.Data;
        if (prescan)
        {
            // official: Prescan N/A — pseudo-operand init only (.LEN/.POS from Length/Position)
            if (HasPseudoOperand(ins, 1))
            {
                WriteInt32(cdata, 0, (int)ResolveNumeric(ins.Operands[1], ctx));
                if (ins.Operands.Count > 2 && HasPseudoOperand(ins, 2))
                    WriteInt32(cdata, 4, (int)ResolveNumeric(ins.Operands[2], ctx));
            }
            return;
        }
        int len = ReadInt32(cdata, 0);
        int pos = ReadInt32(cdata, 4);
        if (len < 0 || pos < 0)
        {
            SetBit(cdata, 8, 5, true); // .ER
            Fault(4, 21, $"FAL: .LEN/.POS negative ({len}/{pos}).", major: true);
            return;
        }
        bool numeric = TryNumericMode(Operand(ins, 3), out int perScan);
        bool incremental = !numeric && string.Equals(Operand(ins, 3).Trim(), "INC", StringComparison.OrdinalIgnoreCase);
        bool en = GetBit(cdata, 8, 0);
        bool completed = pos >= len;

        if (numeric)
        {
            if (GetBit(cdata, 8, 5)) return; // .ER set — halted (flowchart images missing; interpretation)
            // trigger: EnableIn false→true — .EN doubles as the edge/in-progress flag
            if (rci && !en && !GetBit(cdata, 8, 1)) { SetBit(cdata, 8, 0, true); en = true; }
            if (en && !completed)
            {
                // runs even with EnableIn false once triggered (official numerical-mode rule)
                pos += FalStepWindow(ins, ctx, cdata, pos, len, perScan);
                WriteInt32(cdata, 4, pos);
                if (pos >= len) SetBit(cdata, 8, 1, true); // .DN
                if (!rci && pos >= len) SetBit(cdata, 8, 0, false); // completed w/ EnableIn false: .EN cleared now
            }
            else if (!rci)
            {
                if (en && completed) SetBit(cdata, 8, 0, false); // completed: .EN cleared immediately
                else if (!en && GetBit(cdata, 8, 1))             // one scan later: .DN/.POS cleared
                { WriteInt32(cdata, 4, 0); SetBit(cdata, 8, 1, false); }
            }
            return;
        }

        // ALL / INC modes
        if (!rci)
        {
            SetBit(cdata, 8, 0, false); // .EN
            SetBit(cdata, 8, 1, false); // .DN
            SetBit(cdata, 8, 5, false); // .ER re-armed (flowchart images missing; interpretation)
            // ALL clears .POS with EnableIn false (official). INC retains the stepping position —
            // without it, pulse-per-element stepping could never advance (flowchart image missing).
            if (!incremental) WriteInt32(cdata, 4, 0);
            return;
        }
        if (GetBit(cdata, 8, 5)) return; // .ER set — halted
        if (incremental)
        {
            if (en) return; // one element per false→true transition only
            SetBit(cdata, 8, 0, true);
            if (completed) { SetBit(cdata, 8, 1, true); return; }
            FalStepWindow(ins, ctx, cdata, pos, len, 1);
            pos += 1;
            WriteInt32(cdata, 4, pos);
            if (pos >= len) SetBit(cdata, 8, 1, true); // .DN — last element operated on
        }
        else // ALL
        {
            if (en && GetBit(cdata, 8, 1)) return; // already completed this enable period
            SetBit(cdata, 8, 0, true);
            if (completed) { SetBit(cdata, 8, 1, true); return; }
            FalStepWindow(ins, ctx, cdata, pos, len, len - pos);
            WriteInt32(cdata, 4, len);
            SetBit(cdata, 8, 1, true); // .DN
        }
    }

    /// <summary>Executes up to <paramref name="count"/> FAL expression steps starting at
    /// <paramref name="start"/>; returns the number processed. Sets .ER and stops on expression
    /// overflow or an unreadable/overrun element (official).</summary>
    private int FalStepWindow(Model.InstructionInstance ins, Program? ctx, byte[] cdata, int start, int len, int count)
    {
        string expr = Operand(ins, 4);
        if (string.IsNullOrWhiteSpace(expr)) { SetBit(cdata, 8, 5, true); return 0; }
        var dest = _memory.Resolve(Operand(ins, 5), ctx?.Name);
        if (!dest.IsValid || dest.Instance == null) { SetBit(cdata, 8, 5, true); return 0; }
        int done = 0;
        for (int i = 0; i < count; i++)
        {
            int p = start + i;
            if (p >= len) break;
            if (!CptEvaluator.Evaluate(expr, name => FalCptResolve(name, ctx, p), out CptValue val))
            { SetBit(cdata, 8, 5, true); break; } // overflow/unknown tag — .ER, stop (official)
            double d = val.ToDouble();
            if (dest.Instance.Dimensions.Length > 0)
            {
                int elemCount = (int)Math.Max(1, dest.Instance.ElementCountOf());
                int elemSize = Math.Max(1, dest.Instance.Data.Length / elemCount);
                int off = dest.Offset + p * elemSize;
                if (p >= elemCount || off + elemSize > dest.Instance.Data.Length) { SetBit(cdata, 8, 5, true); break; }
                WriteFifoElement(dest.Instance.Data, off, dest.TypeName, new OperandValue { Kind = OperandValueKind.Real, Real = d });
            }
            else
            {
                WriteRefValue(dest, d);
            }
            done++;
        }
        return done;
    }

    /// <summary>FAL expression resolver: scalars resolve normally; array tags resolve to the
    /// element at the current .POS (auto-indexing — matches all eight official examples).</summary>
    private CptValue? FalCptResolve(string name, Program? ctx, int pos)
    {
        var r = _memory.Resolve(name, ctx?.Name);
        if (!r.IsValid || r.Instance == null) return null;
        if (r.Instance.Dimensions.Length == 0) return ReadCptTag(name, ctx);
        int elemCount = (int)Math.Max(1, r.Instance.ElementCountOf());
        if (pos < 0 || pos >= elemCount) return null;
        int elemSize = Math.Max(1, r.Instance.Data.Length / elemCount);
        int off = r.Offset + pos * elemSize;
        if (off + elemSize > r.Instance.Data.Length) return null;
        if (!ReadFifoElement(r.Instance.Data, off, r.TypeName, out double v, out bool ok) || !ok) return null;
        return r.TypeName.Trim().ToUpperInvariant() is "REAL" or "LREAL" ? CptValue.RealV(v) : CptValue.Int((long)v);
    }

    // ---------- Update 49: FSC (File Search and Compare) ----------
    /// <summary>FSC — the file search/compare sibling of FAL (official page
    /// array-file-misc-instructions\file-search-and-compare-fsc-). Operands: Control, Length
    /// (pseudo), Position (pseudo), Mode, Expression — the expression is evaluated per element and
    /// treated as a boolean (CptEvaluator comparisons yield 0/1). On the first true result the
    /// instruction sets .FD and .IN, leaves .POS at the found element and STOPS iterating (the .IN
    /// inhibit bit must be cleared by the user to resume the search). Mode selects INC (one element
    /// per EnableIn false-to-true transition), ALL (whole window on one transition) or a number N
    /// (N elements per scan; once triggered, runs to completion). .EN/.DN/.POS clear when EnableIn
    /// goes false (ALL/INC) per the official execution rules; .ER is not modified by FSC.</summary>
    private void FscOp(Model.InstructionInstance ins, Program? ctx, bool rci, bool prescan)
    {
        var ctrl = _memory.Resolve(Operand(ins, 0), ctx?.Name);
        if (!ctrl.IsValid || ctrl.Instance == null) return;
        var cdata = ctrl.Instance.Data;
        if (prescan)
        {
            // official: Prescan N/A — pseudo-operand init only (.LEN/.POS from Length/Position)
            if (HasPseudoOperand(ins, 1))
            {
                WriteInt32(cdata, 0, (int)ResolveNumeric(ins.Operands[1], ctx));
                if (ins.Operands.Count > 2 && HasPseudoOperand(ins, 2))
                    WriteInt32(cdata, 4, (int)ResolveNumeric(ins.Operands[2], ctx));
            }
            return;
        }
        int len = ReadInt32(cdata, 0);
        int pos = ReadInt32(cdata, 4);
        if (len < 0 || pos < 0)
        {
            Fault(4, 21, $"FSC: .LEN/.POS negative ({len}/{pos}).", major: true);
            return;
        }
        // .IN inhibit: while set, the search is paused (official). User clears it to resume.
        if (GetBit(cdata, 8, 2)) return; // .IN — inhibit, stop iterating

        bool numeric = TryNumericMode(Operand(ins, 3), out int perScan);
        bool incremental = !numeric && string.Equals(Operand(ins, 3).Trim(), "INC", StringComparison.OrdinalIgnoreCase);
        bool en = GetBit(cdata, 8, 0);
        bool completed = pos >= len;

        if (numeric)
        {
            if (rci && !en && !GetBit(cdata, 8, 1)) { SetBit(cdata, 8, 0, true); en = true; }
            if (en && !completed)
            {
                pos += FscStepWindow(ins, ctx, cdata, pos, len, perScan);
                WriteInt32(cdata, 4, pos);
                if (GetBit(cdata, 8, 3)) { SetBit(cdata, 8, 1, true); } // .FD found → also .DN? no: found stops. Keep .DN for completion only.
                if (pos >= len) SetBit(cdata, 8, 1, true); // .DN
                if (!rci && pos >= len) SetBit(cdata, 8, 0, false);
            }
            else if (!rci)
            {
                if (en && completed) SetBit(cdata, 8, 0, false);
                else if (!en && GetBit(cdata, 8, 1)) { WriteInt32(cdata, 4, 0); SetBit(cdata, 8, 1, false); }
            }
            return;
        }

        // ALL / INC modes
        if (!rci)
        {
            SetBit(cdata, 8, 0, false); // .EN
            SetBit(cdata, 8, 1, false); // .DN
            if (!incremental) WriteInt32(cdata, 4, 0); // ALL clears .POS; INC retains stepping position
            return;
        }
        if (incremental)
        {
            if (en) return; // one element per false→true transition only
            SetBit(cdata, 8, 0, true);
            if (completed) { SetBit(cdata, 8, 1, true); return; }
            FscStepWindow(ins, ctx, cdata, pos, len, 1);
            if (!GetBit(cdata, 8, 3)) { pos += 1; WriteInt32(cdata, 4, pos); } // no advance if found (stopped at .POS)
            // On found: .FD + .IN set by FscStepWindow; .EN stays set while EnableIn is true (official).
            if (pos >= len) SetBit(cdata, 8, 1, true);
        }
        else // ALL
        {
            if (en && GetBit(cdata, 8, 1)) return;
            SetBit(cdata, 8, 0, true);
            if (completed) { SetBit(cdata, 8, 1, true); return; }
            FscStepWindow(ins, ctx, cdata, pos, len, len - pos);
            // FscStepWindow writes .POS itself: the found element on a match, else .LEN (window fully
            // searched). Do not overwrite it here with the stale start position.
            if (!GetBit(cdata, 8, 3)) { WriteInt32(cdata, 4, len); SetBit(cdata, 8, 1, true); } // no match: .POS=.LEN, .DN
            // On found: .FD + .IN are set by FscStepWindow and .POS already reflects the found element;
            // .EN stays set while EnableIn is true (official: .EN/.DN/.POS clear only when EnableIn false).
        }
    }

    /// <summary>Evaluates the FSC comparison expression over up to <paramref name="count"/> elements
    /// starting at <paramref name="start"/>. On the first true result sets .FD (status byte 2 b3) and
    /// .IN (b2) and leaves .POS at the found element; returns the number of elements consumed.</summary>
    private int FscStepWindow(Model.InstructionInstance ins, Program? ctx, byte[] cdata, int start, int len, int count)
    {
        string expr = Operand(ins, 4);
        if (string.IsNullOrWhiteSpace(expr)) return 0;
        int done = 0;
        for (int i = 0; i < count; i++)
        {
            int p = start + i;
            if (p >= len) break;
            if (!CptEvaluator.Evaluate(expr, name => FalCptResolve(name, ctx, p), out CptValue val))
            { SetBit(cdata, 8, 5, true); break; } // unreadable element — .ER, stop
            done++;
            if (val.ToDouble() != 0)
            {
                WriteInt32(cdata, 4, p);          // .POS = the found element
                SetBit(cdata, 8, 3, true);        // .FD — true comparison found
                SetBit(cdata, 8, 2, true);        // .IN — inhibit further iteration
                break;
            }
        }
        return done;
    }

    private static bool TryNumericMode(string text, out int perScan)
    {
        perScan = 0;
        var t = text.Trim();
        if (t.Length == 0) return false;
        if (t.Equals("ALL", StringComparison.OrdinalIgnoreCase) || t.Equals("INC", StringComparison.OrdinalIgnoreCase)) return false;
        return int.TryParse(t, out perScan) && perScan > 0;
    }

    // ---------- Update 47: flip-flops, set/reset-dominant, MVMT, BTDT, DTR, DDT ----------

    /// <summary>DFF / JKFF — official pages d-flip-flop--dff / jk-flip-flop--jkff. DFF: on the
    /// cleared-to-set transition of Clock, Q := D and QNot := NOT(D) (Clear overrides: Q := 0,
    /// QNot := 1). JKFF: on the same transition Q and QNot toggle (Clear overrides). Both store
    /// Clock(n-1) every scan. EnableIn cleared → instruction does not execute, outputs not updated.
    /// Layout: FlipFlopDLayout / FlipFlopJkLayout (member set official, offsets engine convention).
    /// </summary>
    private void FlipFlopOp(Model.InstructionInstance ins, Program? ctx, bool rci, bool prescan, bool jk)
    {
        var m = _memory.Resolve(Operand(ins, 0), ctx?.Name);
        if (!m.IsValid || m.Instance == null) return;
        var d = m.Instance.Data;
        // member offsets per the Update-47 layouts (D: DFF 1 / JKFF none; Clear 2/1; Clock 3/2;
        // EnableOut 4/3; Q 5/4; QNot 6/5; ClockPrev 7/6)
        int offD = jk ? -1 : 1, offClear = jk ? 1 : 2, offClock = jk ? 2 : 3;
        int offEnOut = jk ? 3 : 4, offQ = jk ? 4 : 5, offQNot = jk ? 5 : 6, offPrev = jk ? 6 : 7;
        if (prescan || !rci || d[0] == 0) { d[offEnOut] = 0; return; } // EnableIn cleared → no update
        d[offEnOut] = 1;
        bool clock = d[offClock] != 0;
        bool prev = d[offPrev] != 0;
        if (d[offClear] != 0)
        {
            d[offQ] = 0; d[offQNot] = 1;
        }
        else if (clock && !prev) // cleared-to-set transition of Clock
        {
            if (jk) { bool q = d[offQ] == 0; d[offQ] = (byte)(q ? 1 : 0); d[offQNot] = (byte)(q ? 0 : 1); }
            else { bool dv = d[offD] != 0; d[offQ] = (byte)(dv ? 1 : 0); d[offQNot] = (byte)(dv ? 0 : 1); }
        }
        d[offPrev] = (byte)(clock ? 1 : 0); // Clock(n-1) := Clock every scan (official)
    }

    /// <summary>SETD / RESD — official pages set-dominant--setd / reset-dominant--resd. SETD:
    /// Set has precedence (Set true → Out latched true; Set false + Reset true → Out cleared).
    /// RESD: Reset has precedence (Reset true → Out cleared; when Reset returns false Out latches
    /// to the current Set state). OutNot := NOT(Out). EnableIn cleared → no update.</summary>
    private void SetResetDominantOp(Model.InstructionInstance ins, Program? ctx, bool rci, bool prescan, bool resetDominant)
    {
        var m = _memory.Resolve(Operand(ins, 0), ctx?.Name);
        if (!m.IsValid || m.Instance == null) return;
        var d = m.Instance.Data;
        if (prescan || !rci || d[0] == 0) { d[3] = 0; return; } // EnableOut cleared
        d[3] = 1;
        bool set = d[1] != 0, reset = d[2] != 0;
        bool outVal = resetDominant
            ? (reset ? false : set)   // RESD: Reset precedence; Reset false → latch to Set
            : (set ? true : !reset);  // SETD: Set precedence; Set false + Reset → cleared
        d[4] = (byte)(outVal ? 1 : 0);   // Out
        d[5] = (byte)(outVal ? 0 : 1);   // OutNot (opposite of Out, official)
    }

    /// <summary>MVMT — masked move with target (official page masked-move-with-target--mvmt).
    /// FBD_MASKED_MOVE: Dest := (Target) with Source bits passed through Mask — i.e.
    /// Dest = (Source &amp; Mask) | (Target &amp; ~Mask). Mask "1" passes the Source bit, "0"
    /// blocks it. EnableIn cleared → no update.</summary>
    private void MvmtOp(Model.InstructionInstance ins, Program? ctx, bool rci, bool prescan)
    {
        var m = _memory.Resolve(Operand(ins, 0), ctx?.Name);
        if (!m.IsValid || m.Instance == null) return;
        var d = m.Instance.Data;
        if (prescan || !rci || d[0] == 0) { d[16] = 0; return; } // EnableOut cleared
        d[16] = 1;
        int src = ReadInt32(d, 4), mask = ReadInt32(d, 8), target = ReadInt32(d, 12);
        WriteInt32(d, 20, (src & mask) | (target & ~mask));
    }

    /// <summary>BTDT — bit-field distribute with target (official page
    /// bit-field-distribute-with-target--btdt). FBD_BIT_FIELD_DISTRIBUTE: first copies Target to
    /// Dest, then copies <paramref name="Length"/> bits starting at Source.SourceBit into Dest
    /// starting at Dest.DestBit. Bits extending past bit 31 are dropped (no wrap, official).
    /// SourceBit 0-31, Length 1-32, DestBit 0-31; invalid values are ignored (no update).</summary>
    private void BtnDistributeOp(Model.InstructionInstance ins, Program? ctx, bool rci, bool prescan)
    {
        var m = _memory.Resolve(Operand(ins, 0), ctx?.Name);
        if (!m.IsValid || m.Instance == null) return;
        var d = m.Instance.Data;
        if (prescan || !rci || d[0] == 0) { d[24] = 0; return; } // EnableOut cleared
        d[24] = 1;
        int src = ReadInt32(d, 4);
        int srcBit = ReadInt32(d, 8);
        int length = ReadInt32(d, 12);
        int destBit = ReadInt32(d, 16);
        int target = ReadInt32(d, 20);
        if (srcBit < 0 || srcBit > 31 || length < 1 || length > 32 || destBit < 0 || destBit > 31) return;
        uint dest = (uint)target;
        // copy `length` bits from src[srcBit..] into dest[destBit..]; drop bits past 31 (official)
        uint field = length >= 32 ? unchecked((uint)~0) : ((1u << length) - 1);
        uint shifted = (uint)(((ulong)(uint)src >> srcBit) & field);
        if (destBit + length > 32) shifted &= (1u << (32 - destBit)) - 1; // no wrap past bit 31
        dest = (dest & ~((length >= 32 || destBit == 0) ? unchecked((uint)~0) : ((1u << length) - 1) << destBit))
             | (shifted << destBit);
        WriteInt32(d, 28, unchecked((int)dest));
    }

    /// <summary>DTR — data transition detect (official page data-transition--dtr).
    /// DTR(Source, Mask, Reference): EnableOut goes true for ONE scan when (Source &amp; Mask)
    /// differs from Reference; the masked Source value is then written into Reference for the next
    /// comparison (Source unchanged). Mask "1" passes the bit, "0" blocks it. RCO = EnableOut.
    /// Prescan: no comparison (flow chart is an image; engine convention — Reference untouched).
    /// </summary>
    private bool DtrOp(Model.InstructionInstance ins, Program? ctx, bool rci, bool prescan)
    {
        if (prescan || !rci) return false;
        var src = _memory.Resolve(Operand(ins, 0), ctx?.Name);
        var reference = _memory.Resolve(Operand(ins, 2), ctx?.Name);
        if (!src.IsValid || src.Instance == null || !reference.IsValid || reference.Instance == null) return false;
        uint mask = ReadMaskValue(Operand(ins, 1), ctx);
        int s = (int)(ReadFifoElementSafe(src) & 0xFFFFFFFFu);
        int r = ReadInt32(reference.Instance.Data, reference.Offset);
        bool changed = ((uint)s & mask) != ((uint)r & mask);
        WriteInt32(reference.Instance.Data, reference.Offset, s); // masked value stored for next compare
        return changed;
    }

    private static long ReadFifoElementSafe(TagRef r)
    {
        var inst = r.Instance!;
        int elemCount = (int)Math.Max(1, inst.ElementCountOf());
        int elemSize = Math.Max(1, inst.Data.Length / elemCount);
        if (ReadFifoElement(inst.Data, r.Offset, inst.DataTypeName, out double v, out bool ok) && ok) return (long)v;
        return 0;
    }

    /// <summary>DDT — diagnostic detect (official page diagnostic-detect--ddt).
    /// DDT(Source, Reference, Result, CmpControl, Length, Position, ResultControl, ResultLength,
    /// ResultPosition): compares bits of Source against Reference over the .LEN-bit window; each
    /// mismatch records its bit position into Result and changes the Reference bit to match Source
    /// (the DDT/FBC difference, official). .IN bit selects search mode: 1 = one mismatch per
    /// EnableIn false→true transition; 0 = all mismatches per transition. Compare CONTROL: .EN/.DN
    /// (last bit compared)/.FD (mismatch recorded)/.IN/.ER (POS/LEN invalid)/.LEN/.POS. RESULT
    /// CONTROL: .DN when the Result array is full, .LEN (storage locations), .POS (current slot).
    /// Major fault 4/20 when Result.POS exceeds the Result array size (official fault table).
    /// Operand layout follows the official table order; the bit window walks Source/Reference/
    /// Result contiguously ("operates on contiguous memory", official).</summary>
    private void DdtOp(Model.InstructionInstance ins, Program? ctx, bool rci, bool prescan)
    {
        var src = _memory.Resolve(Operand(ins, 0), ctx?.Name);
        var reference = _memory.Resolve(Operand(ins, 1), ctx?.Name);
        var result = _memory.Resolve(Operand(ins, 2), ctx?.Name);
        var cmp = _memory.Resolve(Operand(ins, 3), ctx?.Name);
        var resCtl = Operand(ins, 6).Length > 0 ? _memory.Resolve(Operand(ins, 6), ctx?.Name) : default;
        if (!src.IsValid || src.Instance == null || !reference.IsValid || reference.Instance == null ||
            !result.IsValid || result.Instance == null || !cmp.IsValid || cmp.Instance == null) return;
        var cdata = cmp.Instance.Data;
        int len = ReadInt32(cdata, 0);
        int pos = ReadInt32(cdata, 4);
        bool oneAtATime = GetBit(cdata, 8, 2); // .IN bit (engine CONTROL convention: EN b0, DN b1, ER b5; .IN = b2 here)
        if (prescan)
        {
            // pseudo-operand init only (Length/Position at operands 4/5 when present)
            if (HasPseudoOperand(ins, 4))
            {
                WriteInt32(cdata, 0, (int)ResolveNumeric(ins.Operands[4], ctx));
                if (ins.Operands.Count > 5 && HasPseudoOperand(ins, 5))
                    WriteInt32(cdata, 4, (int)ResolveNumeric(ins.Operands[5], ctx));
            }
            return;
        }
        if (len < 0 || pos < 0) { SetBit(cdata, 8, 5, true); return; } // .ER — POS/LEN invalid (official)
        if (!rci)
        {
            SetBit(cdata, 8, 0, false); SetBit(cdata, 8, 1, false); SetBit(cdata, 8, 2, false); SetBit(cdata, 8, 5, false);
            return;
        }
        SetBit(cdata, 8, 0, true); // .EN
        // Result array (operand 2) stores mismatch bit positions; the result CONTROL tracks the
        // write slot (.POS) and capacity (.LEN = storage locations, official). Fault 4/20 when the
        // result .POS exceeds the result array size (official fault table).
        int resPos = 0;
        int resSlots = (int)Math.Max(1, result.Instance.ElementCountOf());
        if (resCtl.IsValid && resCtl.Instance != null)
        {
            resPos = ReadInt32(resCtl.Instance.Data, 4);
            if (resPos > resSlots) { Fault(4, 20, $"DDT: result .POS {resPos} exceeds result array size {resSlots}.", major: true); return; }
        }
        // bit window: [pos .. pos+len-1] over contiguous Source/Reference memory
        int found = 0;
        for (int i = 0; i < len; i++)
        {
            int bit = pos + i;
            int byteIdx = bit / 8, bitIdx = bit % 8;
            int sOff = src.Offset + byteIdx;
            if (sOff >= src.Instance.Data.Length) break;
            bool sb = (src.Instance.Data[sOff] & (1 << bitIdx)) != 0;
            int rOff = reference.Offset + byteIdx;
            if (rOff >= reference.Instance.Data.Length) break;
            bool rb = (reference.Instance.Data[rOff] & (1 << bitIdx)) != 0;
            if (sb != rb)
            {
                reference.Instance.Data[rOff] = (byte)(rb ? reference.Instance.Data[rOff] & ~(1 << bitIdx)
                                                        : reference.Instance.Data[rOff] | (1 << bitIdx)); // match Source (official)
                if (resPos < resSlots)
                {
                    int rOff2 = result.Offset + resPos * 4;
                    if (rOff2 + 4 <= result.Instance.Data.Length) { WriteInt32(result.Instance.Data, rOff2, bit); resPos++; }
                }
                found++;
                SetBit(cdata, 8, 3, true); // .FD — mismatch recorded (official)
                if (oneAtATime) break;     // .IN mode: stop after one mismatch (official)
            }
        }
        if (resCtl.IsValid && resCtl.Instance != null) WriteInt32(resCtl.Instance.Data, 4, resPos);
        // .POS advances past the window (one-at-a-time: past the single mismatch found)
        WriteInt32(cdata, 4, oneAtATime && found > 0 ? pos + 1 : pos + len);
        SetBit(cdata, 8, 1, true); // .DN — last bit compared / all mismatches recorded (official)
    }

    // ---------- Update 48: OSFI / OSRI one-shot with input (FBD_ONESHOT structure) ----------
    /// <summary>OSFI / OSRI — the function-block one-shot family (official pages
    /// bit-instructions1\osfi-, osri-). Operands on a single FBD_ONESHOT structure:
    /// EnableIn(0)/InputBit(1)/EnableOut(2)/OutputBit(3)/PreviousInput(4). Official execution
    /// table: prescan clears .EnableIn/.EnableOut and (OSFI) requires a true→false transition of
    /// .InputBit; EnableIn false clears .EnableIn/.EnableOut and leaves outputs; EnableIn true sets
    /// both bits and executes. OSFI sets .OutputBit for one scan when .InputBit goes true→false;
    /// OSRI when it goes false→true.</summary>
    private void FbdOneShotOp(Model.InstructionInstance ins, Program? ctx, bool rci, bool prescan, bool rising)
    {
        var m = _memory.Resolve(Operand(ins, 0), ctx?.Name);
        if (!m.IsValid || m.Instance == null) return;
        var d = m.Instance.Data;
        if (prescan)
        {
            d[2] = 0; // .EnableOut cleared
            d[3] = 0; // .OutputBit cleared
            // OSFI prescan (official): previous-input history cleared to require a True→False
            // transition — i.e. seed PreviousInput = false so the first false input is an edge.
            d[4] = 0; // .PreviousInput = false
            return;
        }
        if (!rci || d[0] == 0)
        {
            d[2] = 0; // .EnableOut cleared when EnableIn false (official)
            return;   // outputs not updated
        }
        d[2] = 1; // .EnableOut set
        bool input = d[1] != 0;
        bool prev = d[4] != 0;
        bool edge = rising ? (!prev && input) : (prev && !input);
        d[3] = (byte)(edge ? 1 : 0); // .OutputBit for one scan on the edge
        d[4] = (byte)(input ? 1 : 0); // remember this scan's input for next scan's edge
    }

    // ---------- Update 48: filter instruction family (LPF/HPF/NTCH/DERV/LDL2) ----------
    /// <summary>LPF / HPF / NTCH / DERV / LDL2 — the Studio 5000 filter family (official pages
    /// filter-instructions\*). Member names, types, valid ranges and Status bit numbers are
    /// official; the recursion equations are image-only in the text capture, so the algorithm here
    /// is a documented canonical interim (PENDING VERIFICATION, HARDWARE_PENDING #23):
    ///  - Scaffolding is exact: EnableIn gates execution and EnableOut; prescan/EnableIn-false/
    ///    postscan clear .EnableIn/.EnableOut; .Initialize (and DERV .ByPass) set Out = In;
    ///    invalid TimingMode/Order/W*/Zeta/QFactor set the official Status bits and clamp;
    ///    .DeltaT = elapsed scan seconds; first run seeds Out = In.
    ///  - Interim algorithm: LPF/HPF/NTCH use a canonical first-order exponential smoother
    ///    Out += (In - Out) * (DeltaT * Wc) / (1 + DeltaT * Wc) toward the cutoff frequency Wc
    ///    (WLag/WLead/WNotch); DERV uses the backward-difference derivative Gain * (In - OutPrev)
    ///    / DeltaT; LDL2 chains a lead stage and a lag stage. These reproduce the qualitative
    ///    behaviour (low-pass attenuates fast changes, derivative measures rate, Initialize passes
    ///    the signal) but NOT the exact official coefficients — confirm against hardware.</summary>
    private void FilterOp(Model.InstructionInstance ins, Program? ctx, bool rci, bool prescan)
    {
        var mn = Mn(ins);
        var m = _memory.Resolve(Operand(ins, 0), ctx?.Name);
        if (!m.IsValid || m.Instance == null) return;
        var d = m.Instance.Data;

        // member offsets per the Update-48 layouts
        int offIn = 4;                       // .In (all)
        int offInit = 8;                     // .Initialize (LPF/HPF/NTCH/LDL2); DERV .Gain=8/.ByPass=12
        int offW = 12;                       // .WLag/.WLead/.WNotch (LPF/HPF/NTCH/LDL2 WLead)
        int offOrder = mn switch { "NTCH" => 20, "LDL2" => 28, _ => 16 };
        int offMode = mn switch { "NTCH" => 24, "LDL2" => 32, "DERV" => 16, _ => 20 };
        int offEnOut = mn switch { "NTCH" => 40, "LDL2" => 40, "DERV" => 32, _ => 36 };
        int offOut = mn switch { "NTCH" => 44, "LDL2" => 44, "DERV" => 36, _ => 40 };
        int offDT = mn switch { "NTCH" => 48, "LDL2" => 48, "DERV" => 40, _ => 44 };
        int offStatus = mn switch { "NTCH" => 52, "LDL2" => 52, "DERV" => 44, _ => 48 };
        bool isDerv = mn == "DERV";

        if (prescan) { d[offEnOut] = 0; return; }            // official: prescan clears .EN/.EnableOut
        if (!rci || d[0] == 0) { d[offEnOut] = 0; return; }   // official: EnableIn false clears bits
        d[offEnOut] = 1;

        // ---- DeltaT: elapsed scan seconds (period mode); stored to .DeltaT ----
        string key = StatKey(ctx, ins);
        if (!_rlimLastScan.ContainsKey(key)) _rlimLastScan[key] = _clockMs;
        double deltaT = (_clockMs - _rlimLastScan[key]) / 1000.0;
        _rlimLastScan[key] = _clockMs;
        if (deltaT <= 0) deltaT = ScanSliceMs / 1000.0;
        WriteSingle(d, offDT, (float)deltaT);

        int status = 0;
        int mode = ReadInt32(d, offMode);
        if (mode < 0 || mode > 2) status |= 1 << 27;          // TimingModeInv (official)

        float inVal = ReadSingle(d, offIn);
        bool firstRun = !_statsFirstRun.Contains(key);

        // ---- Initialize / ByPass / first-run: Out = In ----
        bool init = isDerv ? (d[12] != 0) : (d[offInit] != 0);  // DERV .ByPass at 12; others .Initialize at 8
        if (init || firstRun)
        {
            WriteSingle(d, offOut, inVal);
            if (isDerv) WriteSingle(d, offOut, inVal);           // seed derivative memory
            WriteInt32(d, offStatus, status);
            _statsFirstRun.Add(key);                              // seed done; next scan runs the algorithm
            return;
        }

        float prev = ReadSingle(d, offOut);
        float outVal;
        if (isDerv)
        {
            // Interim: backward-difference derivative * Gain (per-second units).
            float gain = ReadSingle(d, 8);
            outVal = gain * (inVal - prev) / (float)deltaT;
        }
        else
        {
            // Interim: canonical first-order exponential smoother toward the cutoff frequency.
            float wc = ReadSingle(d, offW);
            if (wc < 0) { wc = 0; status |= 1 << 1; WriteSingle(d, offW, 0); } // W*Inv + clamp (official)
            int order = (int)ReadSingle(d, offOrder);
            int validMinOrder = mn == "NTCH" ? 2 : 1;
            int validMaxOrder = mn == "NTCH" ? 4 : (mn == "LDL2" ? 2 : 3);
            if (order < validMinOrder || order > validMaxOrder)
            {
                order = mn == "NTCH" ? 2 : (mn == "LDL2" ? 2 : 1);
                status |= 1 << (mn == "NTCH" ? 3 : (mn == "LDL2" ? 5 : 2)); // OrderInv official bit
                WriteSingle(d, offOrder, order);
            }
            // NTCH QFactor range check (0.5..100.0, official)
            if (mn == "NTCH")
            {
                float q = ReadSingle(d, 16);
                if (q < 0.5f || q > 100.0f) { q = Math.Clamp(q, 0.5f, 100.0f); status |= 1 << 2; WriteSingle(d, 16, q); }
            }
            // LDL2 zeta range checks (ZetaLead 0..4, ZetaLag 0.05..4, official)
            if (mn == "LDL2")
            {
                float zl = ReadSingle(d, 20);
                if (zl < 0 || zl > 4) { zl = Math.Clamp(zl, 0, 4); status |= 1 << 3; WriteSingle(d, 20, zl); }
                float zg = ReadSingle(d, 24);
                if (zg < 0.05f || zg > 4) { zg = Math.Clamp(zg, 0.05f, 4); status |= 1 << 4; WriteSingle(d, 24, zg); }
            }
            double alpha = deltaT * wc / (1.0 + deltaT * wc);
            alpha = Math.Clamp(alpha, 0.0, 1.0);
            outVal = (float)(prev + (inVal - prev) * alpha);
        }

        if (float.IsNaN(outVal) || float.IsInfinity(outVal))
        {
            // official: invalid output → Out = invalid value, EnableOut cleared
            WriteSingle(d, offOut, outVal);
            d[offEnOut] = 0;
            status |= 1; // InstructFault
        }
        else
        {
            WriteSingle(d, offOut, outVal);
        }
        WriteInt32(d, offStatus, status);
        _statsFirstRun.Add(key);
    }

    // ---------- Update 45 batch: AVE / STD / SRT (file statistical instructions) ----------
    /// <summary>Gate for the file statistical family: initializes .LEN/.POS from the pseudo-
    /// operands on prescan and validates them (.LEN &lt;= 0 or .POS &lt; 0 sets .ER). Mirrors
    /// SequencerGate but without the sequencer's pos&gt;len rule (these instructions address a
    /// window, not a single position).</summary>
    private bool FileOpGate(TagRef ctrl, Model.InstructionInstance ins, Program? ctx, bool prescan,
        int lenIdx, int posIdx, out int len, out int pos)
    {
        var cdata = ctrl.Instance!.Data;
        len = ReadInt32(cdata, 0);
        pos = ReadInt32(cdata, 4);
        if (prescan && HasPseudoOperand(ins, lenIdx))
        {
            WriteInt32(cdata, 0, (int)ResolveNumeric(ins.Operands[lenIdx], ctx));
            if (posIdx < ins.Operands.Count && HasPseudoOperand(ins, posIdx))
                WriteInt32(cdata, 4, (int)ResolveNumeric(ins.Operands[posIdx], ctx));
            len = ReadInt32(cdata, 0);
            pos = ReadInt32(cdata, 4);
        }
        if (len <= 0 || pos < 0)
        {
            SetBit(cdata, 8, 5, true); // .ER
            return false;
        }
        return true;
    }

    /// <summary>AVE/STD/SRT — file statistical instructions (official pages: file-average-ave,
    /// file-standard-deviation-std, file-sort-srt). All-mode semantics in a single scan: on a true
    /// rung the window [.POS .. .POS+.LEN-1] along Dimension-to-vary is processed and .DN sets;
    /// prescan and a false rung clear .EN/.DN/.ER (and .POS on a false rung). Reading past the end
    /// of the array sets .ER and stops (official). SRT also raises a major fault on .LEN/.POS &lt; 0.
    /// STD uses the population formula (÷N) — the official flow-chart image was not captured in the
    /// text dump, so the exact variance divisor is PENDING VERIFICATION against hardware.</summary>
    private bool FileStatOp(Model.InstructionInstance ins, Program? ctx, bool rci, bool prescan)
    {
        var mn = Mn(ins);
        var arr = _memory.Resolve(Operand(ins, 0), ctx?.Name);
        var ctrl = _memory.Resolve(Operand(ins, mn == "SRT" ? 2 : 3), ctx?.Name);
        if (!arr.IsValid || arr.Instance == null || !ctrl.IsValid || ctrl.Instance == null) return false;
        var cdata = ctrl.Instance.Data;
        int lenIdx = mn == "SRT" ? 3 : 4;
        int posIdx = mn == "SRT" ? 4 : 5;
        if (prescan)
        {
            SetBit(cdata, 8, 0, false); SetBit(cdata, 8, 1, false); SetBit(cdata, 8, 5, false); // .EN/.DN/.ER cleared (official)
            FileOpGate(ctrl, ins, ctx, prescan: true, lenIdx, posIdx, out _, out _); // .LEN/.POS init only
            return false;
        }
        if (!rci)
        {
            SetBit(cdata, 8, 0, false); SetBit(cdata, 8, 1, false); SetBit(cdata, 8, 5, false);
            WriteInt32(cdata, 4, 0); // .POS cleared (official)
            return false;
        }
        SetBit(cdata, 8, 0, true); // .EN
        if (mn == "SRT" && (ReadInt32(cdata, 0) < 0 || ReadInt32(cdata, 4) < 0))
        {
            SetBit(cdata, 8, 5, true); // .ER
            Fault(4, 20, $"SRT: .LEN/.POS negative ({ReadInt32(cdata, 0)}/{ReadInt32(cdata, 4)}).", major: true);
            return false;
        }
        if (!FileOpGate(ctrl, ins, ctx, prescan: false, lenIdx, posIdx, out int len, out int pos)) return false;
        var inst = arr.Instance;
        int elemCount = (int)Math.Max(1, inst.ElementCountOf());
        int elemSize = Math.Max(1, inst.Data.Length / elemCount);
        string elemType = inst.DataTypeName;
        int dim = (int)ResolveNumeric(Operand(ins, 1), ctx);
        // Stride along the varied dimension; the window is [pos .. pos+len-1] along it.
        int stride = 1;
        var dims = inst.Dimensions;
        if (dim >= 0 && dim < dims.Length)
            for (int d = dim + 1; d < dims.Length; d++) stride *= dims[d];
        // Reading past the end of the array sets .ER and stops (official).
        long lastIndex = (long)pos + (len - 1) * stride;
        if (lastIndex >= elemCount) { SetBit(cdata, 8, 5, true); return false; }
        var vals = new double[len];
        var offs = new int[len];
        for (int i = 0; i < len; i++)
        {
            int off = arr.Offset + (int)((pos + (long)i * stride) * elemSize);
            if (off + elemSize > inst.Data.Length ||
                !ReadFifoElement(inst.Data, off, elemType, out double v, out bool ok) || !ok)
            { SetBit(cdata, 8, 5, true); return false; }
            vals[i] = v;
            offs[i] = off;
        }
        if (mn == "SRT")
        {
            // Ascending sort: values are reordered across the window's existing offsets.
            var order = Enumerable.Range(0, len).OrderBy(i => vals[i]).ToArray();
            for (int i = 0; i < len; i++)
                WriteFifoElement(inst.Data, offs[i], elemType, new OperandValue { Kind = OperandValueKind.Real, Real = vals[order[i]] });
        }
        else
        {
            var dest = _memory.Resolve(Operand(ins, 2), ctx?.Name);
            if (!dest.IsValid) { SetBit(cdata, 8, 5, true); return false; }
            if (mn == "AVE")
            {
                double sum = 0;
                foreach (var v in vals) sum += v;
                WriteRefValue(dest, sum / len);
            }
            else // STD: population standard deviation (see Notes — divisor PENDING VERIFICATION)
            {
                double mean = 0;
                foreach (var v in vals) mean += v;
                mean /= len;
                double sq = 0;
                foreach (var v in vals) sq += (v - mean) * (v - mean);
                WriteRefValue(dest, Math.Sqrt(sq / len));
            }
        }
        SetBit(cdata, 8, 1, true); // .DN — all-mode completes within the scan
        return rci;
    }

    // ---------- Update 44 batch: SIZE / SWPB / boolean reduces / float tests / CMP ----------
    /// <summary>SIZE(Source, DimToVary, Size): element count of the chosen dimension of an array
    /// (0/1/2 = first/second/third); string operands report the string capacity (82 for the
    /// default STRING, per the official page). Out-of-range dimensions report 1.</summary>
    private void SizeOp(Model.InstructionInstance ins, Program? ctx, bool rci)
    {
        if (!rci) return;
        var dest = _memory.Resolve(Operand(ins, 2), ctx?.Name);
        if (!dest.IsValid) return;
        var src = _memory.Resolve(Operand(ins, 0), ctx?.Name);
        int size;
        if (!src.IsValid || src.Instance == null)
        {
            size = 0; // unverifiable source — nothing to count
        }
        else if (string.Equals(src.TypeName.Trim(), "STRING", StringComparison.OrdinalIgnoreCase))
        {
            size = OpenLogix5000.Core.Comm.CipConstants.DefaultStringCapacity;
        }
        else
        {
            var dims = src.Instance.Dimensions;
            int dim = (int)ResolveNumeric(Operand(ins, 1), ctx);
            size = dim >= 0 && dim < dims.Length ? dims[dim] : 1;
        }
        WriteDestIntegral(dest, size);
    }

    /// <summary>SWPB(Source, OrderMode, Dest): byte rearrangement. INT sources always swap the two
    /// bytes (AB =&gt; BA); DINT sources honour REVERSE (ABCD =&gt; DCBA), WORD (ABCD =&gt; BADC) and
    /// HIGHLOW (ABCD =&gt; CDAB, the default). The order mode is a list item carried as operand text
    /// (entered as HIGHLOW without a slash).</summary>
    private void SwpbOp(Model.InstructionInstance ins, Program? ctx, bool rci)
    {
        if (!rci) return;
        var src = _memory.Resolve(Operand(ins, 0), ctx?.Name);
        var dest = _memory.Resolve(Operand(ins, 2), ctx?.Name);
        if (!src.IsValid || src.Instance == null || !dest.IsValid) return;
        string mode = Operand(ins, 1).Trim().ToUpperInvariant();
        var data = src.Instance.Data;
        if (src.TypeName.Trim().ToUpperInvariant() is "INT" or "WORD")
        {
            // INT: any order mode -> AB => BA
            ushort v = System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(src.Offset, 2));
            ushort swapped = (ushort)(((v & 0xFF) << 8) | ((v >> 8) & 0xFF));
            WriteDestIntegral(dest, swapped);
        }
        else
        {
            uint v = System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(src.Offset, 4));
            uint result = mode switch
            {
                "REVERSE" => ((v & 0xFFu) << 24) | ((v & 0xFF00u) << 8) | ((v >> 8) & 0xFF00u) | ((v >> 24) & 0xFFu),
                "WORD" => (((v & 0x00FFu) << 8) | ((v & 0xFF00u) >> 8)) | (((v & 0x00FF0000u) << 8) | ((v & 0xFF000000u) >> 8)),
                _ => ((v & 0xFFFFu) << 16) | (v >> 16), // HIGHLOW (default): swap the two words
            };
            WriteDestIntegral(dest, result);
        }
    }

    /// <summary>BAND/BOR/BXOR/BNOT: Boolean reduces over up to eight BOOL operands (function-block
    /// instructions in Studio 5000; modelled as rung-condition-out results here).</summary>
    private bool BoolReduceOp(Model.InstructionInstance ins, Program? ctx, bool rci)
    {
        if (!rci) return false;
        var mn = Mn(ins);
        int count = mn is "BAND" or "BOR" ? 8 : mn == "BXOR" ? 2 : 1;
        bool result = ReadBit(Operand(ins, 0), ctx);
        if (mn == "BNOT") return !result;
        for (int i = 1; i < count; i++)
        {
            var text = Operand(ins, i);
            if (string.IsNullOrWhiteSpace(text)) break; // fewer operands supplied
            bool b = ReadBit(text, ctx);
            result = mn == "BAND" ? result && b : mn == "BOR" ? result || b : result != b;
        }
        return result;
    }

    /// <summary>ISINF/ISNAN: rung-condition-out from the infinity / NaN test of the Source.</summary>
    private bool FloatTestOp(Model.InstructionInstance ins, Program? ctx, bool rci)
    {
        if (!rci) return false;
        double v = ToDouble(ResolveValue(Operand(ins, 0), ctx));
        return Mn(ins) == "ISINF" ? double.IsInfinity(v) : double.IsNaN(v);
    }

    /// <summary>CMP(Expression): evaluates the expression through the CPT evaluator (relational,
    /// logical and arithmetic operators, parentheses) and sets the rung-condition-out from the
    /// result (non-zero = true).</summary>
    private bool CmpOp(Model.InstructionInstance ins, Program? ctx, bool rci)
    {
        if (!rci) return false;
        string expr = Operand(ins, 0);
        if (string.IsNullOrWhiteSpace(expr)) return false;
        if (!CptEvaluator.Evaluate(expr, name => ReadCptTag(name, ctx), out CptValue val)) return false;
        return val.Real ? val.D != 0 : val.I != 0;
    }

    // ---------- PID (process control) ----------

    /// <summary>
    /// PID — proportional/integral/derivative loop (official operand order
    /// PID(PID, ProcessVariable, Tieback, ControlVariable, PIDMasterLoop, InHoldBit, InHoldValue)).
    /// Executes every scan while enabled (official). Implements the independent and dependent PID
    /// equations, reverse/direct action, PV scaling, deadband (integral/derivative inhibit),
    /// anti-reset windup (integral clamped to the achievable output range), derivative on PV or
    /// error with optional first-order smoothing, output limiting with .OLH/.OLL, PV/deviation
    /// alarms, the setpoint-range check (.SPOR + minor fault 4/36), .SO initial output on INI,
    /// software/station manual mode with bumpless re-initialization, and CV descaling to the
    /// ControlVariable tag. The 4/35 fault fires once per bad-.UPD episode (not every scan).
    /// Cascade (PIDMasterLoop), InHold bumpless-restart and .NOZC zero-crossing are not modelled
    /// (PENDING VERIFICATION — flow charts absent from the text capture).
    /// </summary>
    private void PidOp(Model.InstructionInstance ins, Program? ctx, bool rci)
    {
        var pid = _memory.Resolve(Operand(ins, 0), ctx?.Name);
        if (!pid.IsValid || pid.Instance == null || pid.Instance.SystemKind != SystemStructKind.Pid) return;
        var d = pid.Instance.Data;

        if (!rci) { SetPidBit(d, 31, false); return; } // .EN cleared when EnableIn is false
        SetPidBit(d, 31, true); // .EN — execution status follows EnableIn

        double upd = GetSingle(d, 48); // .UPD
        string key = (ctx?.Name ?? "") + "\u0000PID\u0000" + Operand(ins, 0);
        if (upd <= 0)
        {
            if (_pidUpdFaulted.Add(key))
                Fault(4, 35, "PID: loop update time (.UPD) must be greater than zero.", major: false);
            return;
        }
        _pidUpdFaulted.Remove(key);

        const int O_SP = 4, O_KP = 8, O_KI = 12, O_KD = 16, O_BIAS = 20, O_MAXS = 24, O_MINS = 28,
                  O_DB = 32, O_SO = 36, O_MAXO = 40, O_MINO = 44, O_PV = 52, O_ERR = 56, O_OUT = 60,
                  O_PVH = 64, O_PVL = 68, O_DVP = 72, O_DVN = 76, O_MAXI = 88, O_MINI = 92,
                  O_MAXCV = 100, O_MINCV = 104, O_DATA = 116;
        double Data(int i) => GetSingle(d, O_DATA + i * 4);
        void SetData(int i, double v) => SetSingle(d, O_DATA + i * 4, v);

        double pvRaw = ResolveNumeric(Operand(ins, 1), ctx);

        // ---- INI: the first execution initializes the loop and returns ----
        if (!GetPidBit(d, 15)) // .INI
        {
            double span = GetSingle(d, O_MAXI) - GetSingle(d, O_MINI);
            SetData(6, span == 0 ? 1 : (GetSingle(d, O_MAXS) - GetSingle(d, O_MINS)) / span); // .DATA[6] PV scaling
            SetSingle(d, O_PV, (pvRaw - GetSingle(d, O_MINI)) * Data(6) + GetSingle(d, O_MINS));
            SetSingle(d, O_ERR, 0);
            SetData(0, 0);              // integral accumulation
            SetData(1, 0);              // derivative smoothing temporary
            SetData(2, GetSingle(d, O_PV)); // previous .PV
            SetData(3, 0);              // previous .ERR
            SetData(4, GetSingle(d, O_SP)); // previous valid .SP
            SetData(14, 0);             // previous .CV
            SetSingle(d, O_OUT, GetSingle(d, O_SO)); // .OUT = .SO (set output)
            SetPidBit(d, 15, true);     // .INI
            return;
        }

        // ---- scale the PV ----
        SetSingle(d, O_PV, (pvRaw - GetSingle(d, O_MINI)) * Data(6) + GetSingle(d, O_MINS));
        double pv = GetSingle(d, O_PV);

        // ---- setpoint range (.SPOR + minor fault 4/36 on the 0->1 transition) ----
        double sp = GetSingle(d, O_SP);

        // ---- cascade (.CL, .CTL bit 29): a slave loop (.CT = 0, .CTL bit 30) takes its setpoint
        // from the master PID's output named by operand 4; .CT = 1 marks the master (its .OUT is
        // consumed by slaves). Simplification: the master's .OUT (% output) is used directly as the
        // slave's scaled setpoint — PENDING VERIFICATION against hardware cascade scaling. ----
        if (GetPidBit(d, 29) && !GetPidBit(d, 30) && ins.Operands.Count > 4)
        {
            var master = _memory.Resolve(Operand(ins, 4), ctx?.Name);
            if (master.IsValid && master.Instance != null && master.Instance.SystemKind == SystemStructKind.Pid)
                sp = GetSingle(master.Instance.Data, O_OUT);
        }

        bool spOut = sp > GetSingle(d, O_MAXS) || sp < GetSingle(d, O_MINS);
        bool wasSpOut = GetPidBit(d, 14);
        SetPidBit(d, 14, spOut);
        if (spOut && !wasSpOut)
            Fault(4, 36, "PID: setpoint outside the .MINS..MAXS scaling range.", major: false);

        // ---- error (reverse action SP-PV is the default; direct action PV-SP with .CA) ----
        double err = GetPidBit(d, 25) ? pv - sp : sp - pv;
        SetSingle(d, O_ERR, err);

        // ---- alarms ----
        SetPidBit(d, 7, pv > GetSingle(d, O_PVH));   // .PVHA
        SetPidBit(d, 8, pv < GetSingle(d, O_PVL));   // .PVLA
        SetPidBit(d, 9, err > GetSingle(d, O_DVP));  // .DVPA
        SetPidBit(d, 10, err < GetSingle(d, O_DVN)); // .DVNA

        // ---- tieback operand (optional): .TIE = value; "0" means unused ----
        if (ins.Operands.Count > 2)
        {
            string tieText = Operand(ins, 2);
            if (tieText != "0") SetSingle(d, 96, ResolveNumeric(tieText, ctx));
        }

        var cvRef = ins.Operands.Count > 3 ? _memory.Resolve(Operand(ins, 3), ctx?.Name) : default;
        bool hasCv = cvRef.IsValid && cvRef.Instance != null;

        // ---- InHold (operands 5/6): an analog-output InHold bit forces the control variable to
        // the InHold value and re-anchors the loop for a bumpless restart at that value. ----
        if (ins.Operands.Count > 5)
        {
            var holdRef = _memory.Resolve(Operand(ins, 5), ctx?.Name);
            if (holdRef.IsValid && holdRef.Instance != null && _memory.GetBool(holdRef))
            {
                double holdVal = ins.Operands.Count > 6 ? ResolveNumeric(Operand(ins, 6), ctx) : GetSingle(d, O_OUT);
                SetData(14, holdVal);
                if (hasCv)
                {
                    WriteRefValue(cvRef, holdVal);
                    double cvSpanH = GetSingle(d, O_MAXCV) - GetSingle(d, O_MINCV);
                    SetSingle(d, O_OUT, cvSpanH == 0 ? 0 : (holdVal - GetSingle(d, O_MINCV)) * 100.0 / cvSpanH);
                }
                _pidWasManual.Add(key); // bumpless restart: re-anchor the integral at the held value
                return;
            }
        }

        // ---- manual mode (software .SWM or station .MO): output follows the CV, no PID terms ----
        if (GetPidBit(d, 26) || GetPidBit(d, 24))
        {
            if (hasCv)
            {
                double cv = ReadRefValue(cvRef);
                double cvSpan = GetSingle(d, O_MAXCV) - GetSingle(d, O_MINCV);
                SetSingle(d, O_OUT, cvSpan == 0 ? 0 : (cv - GetSingle(d, O_MINCV)) * 100.0 / cvSpan);
                SetData(14, cv);
            }
            _pidWasManual.Add(key);
            return;
        }
        // bumpless manual -> auto: re-anchor the integral once the P/D terms are known (below)
        bool reanchor = _pidWasManual.Remove(key);

        // ---- gains (independent is the default; dependent converts resets/rate per minute) ----
        double kp = GetSingle(d, O_KP), ki = GetSingle(d, O_KI), kd = GetSingle(d, O_KD);
        if (GetPidBit(d, 23)) // .PE — dependent equation
        {
            SetData(11, kp);
            SetData(12, kp * ki / 60.0);
            SetData(13, kp * kd / 60.0);
            ki = Data(12);
            kd = Data(13);
        }
        // gain-change tracking (.DATA[8..10]): re-anchor the integral when a gain changes
        if (kp != Data(8) || ki != Data(9) || kd != Data(10))
        {
            SetData(0, 0);
            SetData(8, kp);
            SetData(9, ki);
            SetData(10, kd);
        }

        // ---- deadband: .EWD marks the error inside the band and inhibits the integral and
        // derivative terms. With .NOZC (no zero crossing, .CTL bit 20) the output is held
        // strictly while the error is inside the band (every term sees zero error); the default
        // zero-crossing mode keeps the proportional term active inside the band. The post-SP-
        // crossing hold nuance is not modelled (equation images absent from the docs capture). ----
        bool inDb = Math.Abs(err) <= GetSingle(d, O_DB);
        SetPidBit(d, 11, inDb);
        double errTerm = (inDb && GetPidBit(d, 20)) ? 0 : err;

        // ---- proportional ----
        double pTerm = kp * errTerm;

        // ---- derivative (on PV or error with .DOE; optional first-order smoothing with .NDF) ----
        double dTerm = 0;
        if (!inDb && kd != 0)
        {
            double raw = GetPidBit(d, 27)
                ? kd * (err - Data(3)) / upd    // derivative on error
                : -kd * (pv - Data(2)) / upd;   // derivative on PV
            if (GetPidBit(d, 22)) // .NDF — smoothing constant provisional (PENDING VERIFICATION)
                raw = 0.5 * Data(1) + 0.5 * raw;
            dTerm = raw;
            SetData(1, raw);
        }

        // ---- integral with anti-reset windup (clamped to the achievable output range) ----
        double iTerm = Data(0);
        if (!inDb && !reanchor) iTerm += ki * errTerm * upd;
        double maxO = GetSingle(d, O_MAXO), minO = GetSingle(d, O_MINO);
        double bias = GetSingle(d, O_BIAS);
        double tentative = pTerm + iTerm + dTerm + bias;
        double clamped = Math.Clamp(tentative, minO, maxO);
        if (reanchor)
        {
            // bumpless manual -> auto: anchor the integral so .OUT starts at the manual output
            iTerm = Math.Clamp(GetSingle(d, O_OUT) - pTerm - dTerm - bias,
                minO - pTerm - dTerm - bias, maxO - pTerm - dTerm - bias);
            tentative = pTerm + iTerm + dTerm + bias;
            clamped = Math.Clamp(tentative, minO, maxO);
        }
        else if (clamped != tentative)
        {
            iTerm = Math.Clamp(iTerm, minO - pTerm - dTerm - bias, maxO - pTerm - dTerm - bias);
        }
        SetData(0, iTerm);

        // ---- output + limit bits ----
        SetSingle(d, O_OUT, clamped);
        SetPidBit(d, 12, tentative > maxO); // .OLH
        SetPidBit(d, 13, tentative < minO); // .OLL

        // ---- history for the next scan ----
        SetData(2, pv);
        SetData(3, err);
        SetData(4, sp);

        // ---- CV descaling to the ControlVariable tag ----
        if (hasCv)
        {
            double cv = GetSingle(d, O_MINCV) + clamped * (GetSingle(d, O_MAXCV) - GetSingle(d, O_MINCV)) / 100.0;
            WriteRefValue(cvRef, cv);
            SetData(14, cv);
        }
    }

    /// <summary>Reads/writes a .CTL status bit (the .CTL DINT lives at offset 0).</summary>
    private static bool GetPidBit(byte[] d, int bit) => (d[bit >> 3] & (1 << (bit & 7))) != 0;
    private static void SetPidBit(byte[] d, int bit, bool value)
    {
        int b = bit >> 3;
        int m = 1 << (bit & 7);
        d[b] = value ? (byte)(d[b] | m) : (byte)(d[b] & ~m);
    }

    private static double GetSingle(byte[] d, int o) => System.Buffers.Binary.BinaryPrimitives.ReadSingleLittleEndian(d.AsSpan(o, 4));
    private static void SetSingle(byte[] d, int o, double v) => System.Buffers.Binary.BinaryPrimitives.WriteSingleLittleEndian(d.AsSpan(o, 4), (float)v);

    /// <summary>Type-aware numeric read of a tag reference (PID CV/tieback operands).</summary>
    private double ReadRefValue(TagRef r) => r.TypeName.Trim().ToUpperInvariant() switch
    {
        "BOOL" => _memory.GetBool(r) ? 1 : 0,
        "SINT" => (sbyte)_memory.GetByte(r),
        "USINT" or "BYTE" => _memory.GetByte(r),
        "INT" => _memory.GetInt(r),
        "UINT" or "WORD" => (ushort)_memory.GetInt(r),
        "DINT" => _memory.GetDint(r),
        "UDINT" or "DWORD" => (uint)_memory.GetDint(r),
        "REAL" => _memory.GetReal(r),
        "LREAL" => _memory.GetLreal(r),
        _ => 0,
    };

    /// <summary>Type-aware numeric write of a tag reference (PID ControlVariable output).</summary>
    private void WriteRefValue(TagRef r, double value)
    {
        switch (r.TypeName.Trim().ToUpperInvariant())
        {
            case "BOOL": _memory.SetBool(r, value != 0); break;
            case "REAL": _memory.SetReal(r, (float)value); break;
            case "LREAL": _memory.SetLreal(r, value); break;
            default: WriteDestIntegral(r, (long)Math.Round(value)); break; // SINT..DWORD integral types
        }
    }

    // ---------- control flow ----------

    // ---------- Update 62: GSV / SSV system values ----------

    /// <summary>
    /// GSV(ClassName, InstanceName, AttributeName, Dest) — retrieves a controller system value into a
    /// destination tag (official "Get and Set System Data"). Operand roles: 0 = object class, 1 = object
    /// instance (empty for the Controller/WallClockTime/FaultLog classes which have no instance), 2 =
    /// attribute, 3 = destination tag. Only the attribute's own size is copied; a destination too small
    /// to hold it logs minor fault 4/7 and is left unchanged. Invalid class → minor 4/5; unknown attribute
    /// (or a non-gettable one) → minor 4/6.
    /// </summary>
    private void Gsv(Model.InstructionInstance ins, Program? ctx)
    {
        if (ins.Operands.Count < 4)
        {
            Fault(4, 6, "GSV: not enough operands supplied.", major: false);
            return;
        }
        var className = Operand(ins, 0);
        var instance = Operand(ins, 1);
        var attrName = Operand(ins, 2);
        var destOperand = Operand(ins, 3);

        if (!SystemValueTable.TryParseClass(className, out var cls) || !SystemValueTable.IsSupportedClass(cls))
        {
            Fault(4, 5, $"GSV: invalid object class '{className}'.", major: false);
            return;
        }
        if (SystemValueTable.FindAttribute(cls, attrName) is not { } attr)
        {
            Fault(4, 6, $"GSV: object '{className}' has no attribute '{attrName}'.", major: false);
            return;
        }
        if (!attr.CanGet)
        {
            Fault(4, 6, $"GSV: attribute '{attrName}' of '{className}' is not readable.", major: false);
            return;
        }

        var dest = _memory.Resolve(destOperand, ctx?.Name);
        if (!dest.IsValid)
        {
            Fault(4, 5, $"GSV: destination tag '{destOperand}' not found.", major: false);
            return;
        }
        if (!_sysValues.TryGetValue(cls, instance, attr.Name, out var value))
        {
            // Attribute exists but has no value yet (e.g. a task that has not run) — write nothing.
            return;
        }

        // Size check (official): only the attribute's size is copied; a too-small destination is a 4/7.
        int needed = attr.SizeBytes > 0 ? attr.SizeBytes : AttrSizeForType(attr.Type);
        if (needed > 0 && dest.Size < needed)
        {
            Fault(4, 7, $"GSV: destination '{destOperand}' is too small for attribute '{attrName}'.", major: false);
            return;
        }

        WriteSysValueToTag(dest, attr.Type, value);
    }

    /// <summary>
    /// SSV(ClassName, InstanceName, AttributeName, Source) — sets a settable controller system attribute
    /// from a source tag. Only attributes the object supports for SSV are writable; an unknown class →
    /// minor 4/5, unknown/non-settable attribute or a missing source → minor 4/6.
    /// </summary>
    private void Ssv(Model.InstructionInstance ins, Program? ctx)
    {
        if (ins.Operands.Count < 4)
        {
            Fault(4, 6, "SSV: not enough operands supplied.", major: false);
            return;
        }
        var className = Operand(ins, 0);
        var instance = Operand(ins, 1);
        var attrName = Operand(ins, 2);
        var sourceOperand = Operand(ins, 3);

        if (!SystemValueTable.TryParseClass(className, out var cls) || !SystemValueTable.IsSupportedClass(cls))
        {
            Fault(4, 5, $"SSV: invalid object class '{className}'.", major: false);
            return;
        }
        if (SystemValueTable.FindAttribute(cls, attrName) is not { } attr)
        {
            Fault(4, 6, $"SSV: object '{className}' has no attribute '{attrName}'.", major: false);
            return;
        }
        if (!attr.CanSet)
        {
            Fault(4, 6, $"SSV: attribute '{attrName}' of '{className}' is not settable.", major: false);
            return;
        }

        var src = _memory.Resolve(sourceOperand, ctx?.Name);
        if (!src.IsValid)
        {
            Fault(4, 6, $"SSV: source tag '{sourceOperand}' not found (not enough information supplied).", major: false);
            return;
        }

        var value = ReadSysValueFromTag(src, attr.Type);
        _sysValues.SetValue(cls, instance, attr.Name, value);
    }

    /// <summary>Size in bytes an attribute of a base type occupies (0 for variable-size types).</summary>
    private static int AttrSizeForType(LogixDataType t) => t switch
    {
        LogixDataType.Bool or LogixDataType.SInt or LogixDataType.USInt or LogixDataType.Byte => 1,
        LogixDataType.Int or LogixDataType.UInt or LogixDataType.Word => 2,
        LogixDataType.DInt or LogixDataType.UDInt or LogixDataType.DWord or LogixDataType.Real => 4,
        LogixDataType.LInt or LogixDataType.LWord or LogixDataType.LReal or LogixDataType.Dt or LogixDataType.Time => 8,
        _ => 0,
    };

    /// <summary>Write a boxed system value into a destination tag, honouring the tag's own type.</summary>
    private void WriteSysValueToTag(TagRef dest, LogixDataType attrType, object value)
    {
        switch (dest.TypeName.Trim().ToUpperInvariant())
        {
            case "STRING":
                _memory.SetString(dest, value as string ?? "");
                return;
            case "REAL":
                _memory.SetReal(dest, (float)ToDoubleValue(value));
                return;
            case "LREAL":
                _memory.SetLreal(dest, ToDoubleValue(value));
                return;
            case "BOOL":
                _memory.SetBool(dest, value is bool b ? b : ToDoubleValue(value) != 0);
                return;
            default:
                WriteDestIntegral(dest, value is string s && long.TryParse(s, out var sl) ? sl : (long)ToDoubleValue(value));
                return;
        }
    }

    /// <summary>Read a source tag into a boxed system value of the attribute's type.</summary>
    private object ReadSysValueFromTag(TagRef src, LogixDataType attrType)
    {
        if (attrType == LogixDataType.String)
            return _memory.GetString(src).Text;
        if (attrType == LogixDataType.Real || attrType == LogixDataType.LReal)
            return (double)ReadTagAsDouble(src);
        if (attrType == LogixDataType.Bool)
            return _memory.GetBool(src);
        // Integral: read the tag as its native signed/unsigned width, return long.
        return ReadTagAsLong(src);
    }

    private double ReadTagAsDouble(TagRef r) => r.TypeName.Trim().ToUpperInvariant() switch
    {
        "REAL" => _memory.GetReal(r),
        "LREAL" => _memory.GetLreal(r),
        _ => (double)ReadTagAsLong(r),
    };

    private long ReadTagAsLong(TagRef r)
    {
        switch (r.TypeName.Trim().ToUpperInvariant())
        {
            case "BOOL": return _memory.GetBool(r) ? 1 : 0;
            case "SINT": return (sbyte)r.Instance.Data[r.Offset];
            case "USINT": case "BYTE": return r.Instance.Data[r.Offset];
            case "INT": return (short)System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(r.Instance.Data.AsSpan(r.Offset, 2));
            case "UINT": case "WORD": return System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(r.Instance.Data.AsSpan(r.Offset, 2));
            case "DINT": return (int)System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(r.Instance.Data.AsSpan(r.Offset, 4));
            case "UDINT": case "DWORD": return (long)System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(r.Instance.Data.AsSpan(r.Offset, 4));
            case "LINT": return System.Buffers.Binary.BinaryPrimitives.ReadInt64LittleEndian(r.Instance.Data.AsSpan(r.Offset, 8));
            case "ULINT": case "LWORD": return (long)System.Buffers.Binary.BinaryPrimitives.ReadUInt64LittleEndian(r.Instance.Data.AsSpan(r.Offset, 8));
            case "REAL": return (long)_memory.GetReal(r);
            case "LREAL": return (long)_memory.GetLreal(r);
            default: return ReadSignedDefault(r);
        }
    }

    private static double ToDoubleValue(object value) => value switch
    {
        long l => l,
        int i => i,
        double d => d,
        float f => f,
        bool b => b ? 1 : 0,
        string s when double.TryParse(s, out var d) => d,
        _ => 0,
    };

    private void CallSubroutine(Model.InstructionInstance ins, Program? ctx)
    {
        var routineName = Operand(ins, 0);
        var routine = ctx?.FindRoutine(routineName);
        if (routine == null)
        {
            Fault(4, 21, $"JSR target routine '{routineName}' not found.", major: true);
            return;
        }
        ExecuteRoutine(ctx!, routine, prescan: false);
        // JSR parameter semantics (operands 1/2) PENDING VERIFICATION — currently ignored.
    }

    /// <summary>
    /// FOR — repeatedly calls a subroutine while the index runs from Initial to Terminal by Step
    /// (official: FOR(Routine, Index, Initial, Terminal, Step)). The index tag holds the iteration
    /// value during each call and the first out-of-range value after the loop. A BRK inside the
    /// called routine ends the loop early. Official faults: nesting &gt; 25 → type 4 code 94 (major).
    /// Prescan needs no special handling (the controller's global prescan pass already prescans
    /// every subroutine once); the official postscan pass is not modelled by this engine.
    /// </summary>
    private void ForOp(Model.InstructionInstance ins, Program? ctx, bool rci, bool prescan)
    {
        if (prescan || !rci) return;

        var routineName = Operand(ins, 0);
        var routine = ctx?.FindRoutine(routineName);
        if (routine == null)
        {
            Fault(4, 21, $"FOR target routine '{routineName}' not found.", major: true);
            return;
        }

        var indexRef = _memory.Resolve(Operand(ins, 1), ctx?.Name);
        if (!indexRef.IsValid) return;

        long initial = ResolveNumeric(Operand(ins, 2), ctx);
        long terminal = ResolveNumeric(Operand(ins, 3), ctx);
        long step = ResolveNumeric(Operand(ins, 4), ctx);
        if (step == 0)
        {
            Fault(4, 27, "FOR: step size is zero.", major: false);
            return;
        }

        _breakRequested = false; // clear any stale BRK from outside a loop
        long idx = initial;
        int guard = 0;
        while (step > 0 ? idx <= terminal : idx >= terminal)
        {
            if (++guard > 1_000_000)
            {
                Fault(4, 94, "FOR: iteration limit (1,000,000) exceeded.", major: true);
                break;
            }
            if (_forNesting >= 25)
            {
                Fault(4, 94, "FOR: nesting level limit (25) exceeded.", major: true);
                break;
            }

            WriteDestIntegral(indexRef, idx);
            _forNesting++;
            ExecuteRoutine(ctx!, routine, prescan: false);
            _forNesting--;

            if (_breakRequested)
            {
                _breakRequested = false;
                _returnRequested = false;
                break;
            }
            idx += step;
        }
        WriteDestIntegral(indexRef, idx); // first out-of-range value (official)
    }

    private void Mcr(Model.InstructionInstance ins, Program? ctx)
    {
        if (ins.Operands.Count == 0)
        {
            _mcrZoneActive = true; // zone-end MCR
            return;
        }
        _mcrZoneActive = ReadBit(ins.Operands[0], ctx);
    }

    // ---------- statistical instructions (FB/ST family; executed from any rung in the simulator) ----------

    /// <summary>Stable per-instruction key for statistical instruction state tracking.</summary>
    private static string StatKey(Program? ctx, Model.InstructionInstance ins) =>
        (ctx?.Name ?? "?") + "|" + ins.Mnemonic + "|" + string.Join("\u0001", ins.Operands);

    /// <summary>
    /// MAXC — maximum capture: LastMaximum = .ResetValue while .Reset is set, otherwise it tracks
    /// the maximum of .In; .Out = LastMaximum at all times. First run initialises LastMaximum with
    /// the current input. Prescan / rung-false / .EnableIn-false clear .EnableOut without executing.
    /// </summary>
    private void MaxcOp(Model.InstructionInstance ins, Program? ctx, bool rci, bool prescan)
    {
        var m = _memory.Resolve(Operand(ins, 0), ctx?.Name);
        if (!m.IsValid || m.Instance == null) return;
        var d = m.Instance.Data;
        if (prescan || !rci || d[0] == 0) { d[12] = 0; return; } // .EnableOut cleared
        d[12] = 1;                                               // .EnableOut
        float inVal = ReadSingle(d, 4);
        if (_statsFirstRun.Add(StatKey(ctx, ins)))
        {
            WriteSingle(d, 16, inVal); // first run: initialise LastMaximum with the current input
            return;
        }
        float last = ReadSingle(d, 16);
        if (d[1] != 0) last = ReadSingle(d, 8);  // .Reset → LastMaximum = .ResetValue
        else if (inVal > last) last = inVal;     // track the maximum
        WriteSingle(d, 16, last);
    }

    /// <summary>MINC — minimum capture (mirror of MAXC).</summary>
    private void MincOp(Model.InstructionInstance ins, Program? ctx, bool rci, bool prescan)
    {
        var m = _memory.Resolve(Operand(ins, 0), ctx?.Name);
        if (!m.IsValid || m.Instance == null) return;
        var d = m.Instance.Data;
        if (prescan || !rci || d[0] == 0) { d[12] = 0; return; }
        d[12] = 1;
        float inVal = ReadSingle(d, 4);
        if (_statsFirstRun.Add(StatKey(ctx, ins)))
        {
            WriteSingle(d, 16, inVal);
            return;
        }
        float last = ReadSingle(d, 16);
        if (d[1] != 0) last = ReadSingle(d, 8);
        else if (inVal < last) last = inVal;
        WriteSingle(d, 16, last);
    }

    /// <summary>
    /// MAVE — moving average: with .SampleEnable set, .In is pushed into the storage array (oldest
    /// sample discarded) and .Out = the average (uniform, or weighted by the weight array when
    /// .UseWeights is set — weight[0] belongs to the newest sample). .InFault holds .Out; .Initialize
    /// holds .Out = .In; clearing .EnableIn requests re-initialisation. Invalid .In (NaN/±Inf) is
    /// never stored — .Out = .In and Status.InstructFault is set.
    /// </summary>
    private void MaveOp(Model.InstructionInstance ins, Program? ctx, bool rci, bool prescan)
    {
        var m = _memory.Resolve(Operand(ins, 0), ctx?.Name);
        var storage = _memory.Resolve(Operand(ins, 1), ctx?.Name);
        var weight = _memory.Resolve(Operand(ins, 2), ctx?.Name); // optional — invalid when absent
        if (!m.IsValid || m.Instance == null || !storage.IsValid || storage.Instance == null) return;
        var d = m.Instance.Data;
        string key = StatKey(ctx, ins);

        if (prescan) { d[16] = 0; return; }               // .EnableOut cleared on prescan
        if (!rci || d[0] == 0)                            // rung false or .EnableIn cleared
        {
            d[16] = 0;
            _statsReinit.Add(key);                        // request re-init for the next execution
            return;
        }
        d[16] = 1;                                        // .EnableOut

        // status word reflects current conditions
        int status = 0;
        if (d[1] != 0) status |= 2;                       // InFaulted (Status.1)
        int numSamples = ReadInt32(d, 12);
        int sCount = (int)Math.Max(1, storage.Instance.Data.Length / Math.Max(1, storage.Instance.ElementCountOf()));
        int maxSamples = sCount;
        if (weight.IsValid && weight.Instance != null)
            maxSamples = Math.Min(maxSamples, (int)Math.Max(1, weight.Instance.Data.Length / Math.Max(1, weight.Instance.ElementCountOf())));
        bool nInvalid = numSamples < 1 || numSamples > maxSamples;
        if (nInvalid) status |= 4;                        // NumberOfSampInv (Status.2)
        WriteInt32(d, 24, status);

        float inVal = ReadSingle(d, 8);
        bool invalidIn = float.IsNaN(inVal) || float.IsInfinity(inVal);

        if (d[1] != 0) { _statsInFaultHold.Add(key); return; }    // .InFault held: hold .Out
        if (_statsInFaultHold.Remove(key)) _statsReinit.Add(key); // InFault set→cleared: re-init

        if (d[2] != 0)                                    // .Initialize held: .Out = .In
        {
            if (!invalidIn) WriteSingle(d, 20, inVal);
            _statsInitHold.Add(key);
            return;
        }
        if (_statsInitHold.Remove(key)) _statsReinit.Add(key);    // Initialize set→cleared: re-init

        if (invalidIn)                                    // NaN/Inf never stored; .Out = .In
        {
            WriteInt32(d, 24, status | 1);                // InstructFault (Status.0)
            WriteSingle(d, 20, inVal);
            return;
        }
        if (nInvalid) return;                             // hold .Out

        if (_statsReinit.Remove(key)) WriteInt32(d, 28, 0);       // internal count: array empty

        if (d[3] != 0)                                    // .SampleEnable: push .In into the window
        {
            int sElem = Math.Max(1, storage.Instance.Data.Length / sCount);
            int count = ReadInt32(d, 28);
            int shift = Math.Min(count, numSamples - 1);
            for (int i = shift; i >= 1; i--)
                WriteSingle(storage.Instance.Data, storage.Offset + i * sElem,
                             ReadSingle(storage.Instance.Data, storage.Offset + (i - 1) * sElem));
            WriteSingle(storage.Instance.Data, storage.Offset, inVal);
            WriteInt32(d, 28, Math.Min(count + 1, numSamples));
        }

        // .Out = average of storage[0..count-1] (uniform or weighted)
        int n = ReadInt32(d, 28);
        if (n <= 0) return;
        int sSize = Math.Max(1, storage.Instance.Data.Length / sCount);
        if (d[4] != 0 && weight.IsValid && weight.Instance != null)
        {
            int wElem = (int)Math.Max(1, weight.Instance.Data.Length / Math.Max(1, weight.Instance.ElementCountOf()));
            double num = 0, den = 0;
            for (int i = 0; i < n; i++)
            {
                double w = ReadSingle(weight.Instance.Data, weight.Offset + i * wElem);
                num += ReadSingle(storage.Instance.Data, storage.Offset + i * sSize) * w;
                den += w;
            }
            if (den != 0) WriteSingle(d, 20, (float)(num / den));
        }
        else
        {
            double sum = 0;
            for (int i = 0; i < n; i++)
                sum += ReadSingle(storage.Instance.Data, storage.Offset + i * sSize);
            WriteSingle(d, 20, (float)(sum / n));
        }
    }

    /// <summary>
    /// MSTD — moving standard deviation: like MAVE, but .Out = population standard deviation and
    /// .Average = mean of the window (the equation images are absent from the docs capture — the
    /// population formula is PENDING VERIFICATION). .Initialize holds .Out = 0 and .Average = .In;
    /// first scan initialises .Out = 0 and .Average = .In.
    /// </summary>
    private void MstdOp(Model.InstructionInstance ins, Program? ctx, bool rci, bool prescan)
    {
        var m = _memory.Resolve(Operand(ins, 0), ctx?.Name);
        var storage = _memory.Resolve(Operand(ins, 1), ctx?.Name);
        if (!m.IsValid || m.Instance == null || !storage.IsValid || storage.Instance == null) return;
        var d = m.Instance.Data;
        string key = StatKey(ctx, ins);

        if (prescan) { d[12] = 0; return; }
        if (!rci || d[0] == 0)
        {
            d[12] = 0;
            _statsReinit.Add(key);
            return;
        }
        d[12] = 1;

        int status = 0;
        if (d[1] != 0) status |= 2;                       // InFaulted (Status.1)
        int numSamples = ReadInt32(d, 8);
        int sCount = (int)Math.Max(1, storage.Instance.Data.Length / Math.Max(1, storage.Instance.ElementCountOf()));
        bool nInvalid = numSamples < 1 || numSamples > sCount;
        if (nInvalid) status |= 4;                        // NumberOfSampInv (Status.2)
        WriteInt32(d, 24, status);

        float inVal = ReadSingle(d, 4);
        bool invalidIn = float.IsNaN(inVal) || float.IsInfinity(inVal);

        if (d[1] != 0) { _statsInFaultHold.Add(key); return; }
        if (_statsInFaultHold.Remove(key)) _statsReinit.Add(key);

        if (d[2] != 0)                                    // .Initialize held: .Out = 0, .Average = .In
        {
            if (!invalidIn)
            {
                WriteSingle(d, 16, 0);
                WriteSingle(d, 20, inVal);
            }
            _statsInitHold.Add(key);
            return;
        }
        if (_statsInitHold.Remove(key)) _statsReinit.Add(key);

        if (invalidIn)
        {
            WriteInt32(d, 24, status | 1);                // InstructFault (Status.0)
            WriteSingle(d, 16, inVal);
            WriteSingle(d, 20, inVal);
            return;
        }
        if (nInvalid) return;                             // hold .Out / .Average

        if (_statsFirstRun.Add(key))                      // first scan: .Out = 0, .Average = .In
        {
            WriteSingle(d, 16, 0);
            WriteSingle(d, 20, inVal);
        }
        if (_statsReinit.Remove(key)) WriteInt32(d, 28, 0);

        if (d[3] != 0)                                    // .SampleEnable
        {
            int sElem = Math.Max(1, storage.Instance.Data.Length / sCount);
            int count = ReadInt32(d, 28);
            int shift = Math.Min(count, numSamples - 1);
            for (int i = shift; i >= 1; i--)
                WriteSingle(storage.Instance.Data, storage.Offset + i * sElem,
                             ReadSingle(storage.Instance.Data, storage.Offset + (i - 1) * sElem));
            WriteSingle(storage.Instance.Data, storage.Offset, inVal);
            WriteInt32(d, 28, Math.Min(count + 1, numSamples));
        }

        int n = ReadInt32(d, 28);
        if (n <= 0) return;
        int sSize = Math.Max(1, storage.Instance.Data.Length / sCount);
        double sum = 0;
        for (int i = 0; i < n; i++)
            sum += ReadSingle(storage.Instance.Data, storage.Offset + i * sSize);
        float avg = (float)(sum / n);
        double sq = 0;
        for (int i = 0; i < n; i++)
        {
            double dev = ReadSingle(storage.Instance.Data, storage.Offset + i * sSize) - avg;
            sq += dev * dev;
        }
        WriteSingle(d, 16, (float)Math.Sqrt(sq / n));    // population std dev — PENDING VERIFICATION
        WriteSingle(d, 20, avg);
    }

    // ---------- select/limit instructions (FB/ST family; executed from any rung in the simulator) ----------

    /// <summary>SEL — two-input select: Out = .SelectorIn ? .In2 : .In1.</summary>
    private void SelOp(Model.InstructionInstance ins, Program? ctx, bool rci, bool prescan)
    {
        var m = _memory.Resolve(Operand(ins, 0), ctx?.Name);
        if (!m.IsValid || m.Instance == null) return;
        var d = m.Instance.Data;
        if (prescan || !rci || d[0] == 0) { d[12] = 0; return; } // .EnableOut cleared
        d[12] = 1;
        WriteSingle(d, 16, d[1] != 0 ? ReadSingle(d, 8) : ReadSingle(d, 4));
    }

    /// <summary>MUX — eight-input multiplexer: Out = .In[.Selector]; an invalid .Selector
    /// (including 0) sets Status.SelectorInv and holds .Out.</summary>
    private void MuxOp(Model.InstructionInstance ins, Program? ctx, bool rci, bool prescan)
    {
        var m = _memory.Resolve(Operand(ins, 0), ctx?.Name);
        if (!m.IsValid || m.Instance == null) return;
        var d = m.Instance.Data;
        if (prescan || !rci || d[0] == 0) { d[40] = 0; return; }
        d[40] = 1;
        int sel = ReadInt32(d, 36);
        if (sel < 1 || sel > 8)
        {
            WriteInt32(d, 48, 2); // SelectorInv (Status.1)
            return;
        }
        WriteInt32(d, 48, 0);
        WriteSingle(d, 44, ReadSingle(d, 4 + (sel - 1) * 4));
    }

    /// <summary>
    /// ESEL — enhanced selector: six inputs with per-input health, modes manual/high/low/median/
    /// average over .InsUsed inputs, program/operator control handshaking (.ProgOper: true =
    /// program control; first run is Operator control), Override → manual-style select. Bad-health
    /// inputs are disregarded in modes 1-4; all used inputs bad → Status.InsFaulted + hold.
    /// Simplifications: .ProgValueReset clears the program request inputs each execution; operator
    /// requests pulse-clear; an invalid .InsUsed holds .Out; even-count median picks the lower
    /// middle candidate first-found in input order (PENDING VERIFICATION).
    /// </summary>
    private void EselOp(Model.InstructionInstance ins, Program? ctx, bool rci, bool prescan)
    {
        var m = _memory.Resolve(Operand(ins, 0), ctx?.Name);
        if (!m.IsValid || m.Instance == null) return;
        var d = m.Instance.Data;
        if (prescan || !rci || d[0] == 0) { d[60] = 0; return; }
        d[60] = 1;

        // ---- program/operator request handshaking ----
        if (d[12] != 0) { d[7] = 0; d[8] = 0; d[9] = 0; }  // .ProgValueReset clears program requests
        if (d[11] != 0) { d[61] = 0; d[11] = 0; }           // .OperOperReq → operator control (pulse)
        if (d[10] != 0) { d[61] = 1; d[10] = 0; }           // .OperProgReq → program control (pulse)
        if (d[8] != 0) d[61] = 0;                           // .ProgOperReq locks operator control
        else if (d[7] != 0) d[61] = 1;                      // .ProgProgReq locks program control
        d[62] = d[9];                                       // .Override = .ProgOverrideReq

        int insUsed = ReadInt32(d, 40);
        int mode = ReadInt32(d, 44);
        bool progControl = d[61] != 0;
        bool over = d[62] != 0;
        int good = Math.Min(Math.Max(insUsed, 0), 6);

        // ---- all used inputs bad health → hold ----
        bool allFaulted = good > 0;
        for (int n = 1; n <= good; n++)
            if (d[n] == 0) { allFaulted = false; break; }
        if (allFaulted)
        {
            WriteInt32(d, 68, 2); // InsFaulted (Status.1)
            return;
        }

        if (mode < 0 || mode > 4) { WriteInt32(d, 68, 8); return; }           // SelectorModeInv — hold
        if (insUsed < 1 || insUsed > 6) { WriteInt32(d, 68, 4); return; }     // InsUsedInv — hold

        if (mode == 0 || over)
        {
            // ---- manual select (or override → manual-style): control side picks the selector ----
            int sel = progControl ? ReadInt32(d, 48) : ReadInt32(d, 52);
            if (sel == 0) return;                                             // do not update
            if (sel < 1 || sel > 6)
            {
                WriteInt32(d, 68, progControl ? 16 : 32);                     // ProgSelectorInv / OperSelectorInv
                return;
            }
            WriteInt32(d, 68, 0);
            WriteSingle(d, 64, ReadSingle(d, 16 + (sel - 1) * 4));
            WriteInt32(d, 56, sel);                                           // .SelectedIn
            return;
        }

        // ---- modes 1-4 over the good-health inputs In1..InInsUsed ----
        WriteInt32(d, 68, 0);
        if (mode == 4)
        {
            double sum = 0; int count = 0;
            for (int n = 1; n <= good; n++)
                if (d[n] == 0) { sum += ReadSingle(d, 16 + (n - 1) * 4); count++; }
            if (count > 0) WriteSingle(d, 64, (float)(sum / count));
            WriteInt32(d, 56, 0);                                             // average select: .SelectedIn = 0
            return;
        }

        if (mode == 3)
        {
            // median: sort the good values; odd count → the middle, even → first-found middle candidate
            var vals = new List<(float V, int Idx)>();
            for (int n = 1; n <= good; n++)
                if (d[n] == 0) vals.Add((ReadSingle(d, 16 + (n - 1) * 4), n));
            if (vals.Count == 0) return;
            var sorted = vals.OrderBy(t => t.V).ToList();
            int k = sorted.Count / 2;
            bool even = sorted.Count % 2 == 0;
            float lo = sorted[even ? k - 1 : k].V;
            float hi = sorted[k].V;
            var pick = vals.First(t => t.V == lo || (even && t.V == hi));
            WriteSingle(d, 64, pick.V);
            WriteInt32(d, 56, pick.Idx);
            return;
        }

        // high (1) / low (2) select — first found wins ties
        float best = 0; int bestIdx = -1;
        for (int n = 1; n <= good; n++)
        {
            if (d[n] != 0) continue; // bad health: disregard
            float v = ReadSingle(d, 16 + (n - 1) * 4);
            if (bestIdx < 0 || (mode == 1 ? v > best : v < best)) { best = v; bestIdx = n; }
        }
        if (bestIdx < 0) return; // defensive — all-bad handled above
        WriteSingle(d, 64, best);
        WriteInt32(d, 56, bestIdx);
    }

    /// <summary>
    /// HLL — high/low limiter: .SelectLimit 0 = both limits, 1 = high only, 2 = low only; an
    /// invalid .SelectLimit assumes 0 + Status.SelectLimitInv. HighLimit &lt;= LowLimit →
    /// Status.LimitsInv + Out = .LowLimit. Alarms: .HighAlarm when .In exceeds .HighLimit,
    /// .LowAlarm when .In is below .LowLimit (each disabled per .SelectLimit).
    /// </summary>
    private void HllOp(Model.InstructionInstance ins, Program? ctx, bool rci, bool prescan)
    {
        var m = _memory.Resolve(Operand(ins, 0), ctx?.Name);
        if (!m.IsValid || m.Instance == null) return;
        var d = m.Instance.Data;
        if (prescan || !rci || d[0] == 0) { d[20] = 0; return; }
        d[20] = 1;

        float inVal = ReadSingle(d, 4);
        float hi = ReadSingle(d, 8), lo = ReadSingle(d, 12);
        int sel = ReadInt32(d, 16);
        int status = 0;
        if (sel < 0 || sel > 2) { sel = 0; status |= 4; } // SelectLimitInv (Status.2) — assume both
        if (sel == 0 && hi <= lo)
        {
            WriteSingle(d, 24, lo);
            WriteInt32(d, 28, status | 2); // LimitsInv (Status.1)
            return;
        }
        WriteInt32(d, 28, status);

        float outVal;
        bool highAlarm = false, lowAlarm = false;
        if (sel == 1) { outVal = Math.Min(inVal, hi); highAlarm = inVal > hi; }
        else if (sel == 2) { outVal = Math.Max(inVal, lo); lowAlarm = inVal < lo; }
        else
        {
            outVal = Math.Min(Math.Max(inVal, lo), hi);
            highAlarm = inVal > hi;
            lowAlarm = inVal < lo;
        }
        WriteSingle(d, 24, outVal);
        d[21] = (byte)(highAlarm ? 1 : 0);
        d[22] = (byte)(lowAlarm ? 1 : 0);
    }

    /// <summary>SNEG — selectable negate: Out = .NegateEnable ? -.In : .In.</summary>
    private void SnegOp(Model.InstructionInstance ins, Program? ctx, bool rci, bool prescan)
    {
        var m = _memory.Resolve(Operand(ins, 0), ctx?.Name);
        if (!m.IsValid || m.Instance == null) return;
        var d = m.Instance.Data;
        if (prescan || !rci || d[0] == 0) { d[8] = 0; return; }
        d[8] = 1;
        float inVal = ReadSingle(d, 4);
        WriteSingle(d, 12, d[1] != 0 ? -inVal : inVal);
    }

    /// <summary>SSUM — selectable summer: Out = Σ(.Selectn ? .Inn × .Gainn) + .Bias.</summary>
    private void SsumOp(Model.InstructionInstance ins, Program? ctx, bool rci, bool prescan)
    {
        var m = _memory.Resolve(Operand(ins, 0), ctx?.Name);
        if (!m.IsValid || m.Instance == null) return;
        var d = m.Instance.Data;
        if (prescan || !rci || d[0] == 0) { d[80] = 0; return; }
        d[80] = 1;
        double sum = ReadSingle(d, 76); // .Bias
        for (int n = 1; n <= 8; n++)
            if (d[n] != 0)
                sum += ReadSingle(d, 12 + (n - 1) * 8) * ReadSingle(d, 16 + (n - 1) * 8);
        WriteSingle(d, 84, (float)sum);
    }

    /// <summary>
    /// RLIM — rate limiter: separate increment/decrement rates (per second) slew .Out toward .In;
    /// .ByPass passes .In straight through (re-anchoring the previous output). First scan
    /// initialises .Out = .In. Negative rates are zeroed + status bit. Period-mode timing uses
    /// the engine scan slice; oversample/real-time sampling modes fall back to period semantics
    /// (simplified — the equation images are absent from the docs capture).
    /// </summary>
    private void RlimOp(Model.InstructionInstance ins, Program? ctx, bool rci, bool prescan)
    {
        var m = _memory.Resolve(Operand(ins, 0), ctx?.Name);
        if (!m.IsValid || m.Instance == null) return;
        var d = m.Instance.Data;
        if (prescan || !rci || d[0] == 0) { d[32] = 0; return; }
        d[32] = 1;

        int status = 0;
        int mode = ReadInt32(d, 20);
        if (mode < 0 || mode > 2) status |= 1 << 27;                      // TimingModeInv (Status.27)
        float inc = ReadSingle(d, 8), dec = ReadSingle(d, 12);
        if (inc < 0) { inc = 0; status |= 2; WriteSingle(d, 8, 0); }      // IncRateInv + zero the member
        if (dec < 0) { dec = 0; status |= 4; WriteSingle(d, 12, 0); }     // DecRateInv + zero the member
        WriteInt32(d, 40, status);

        float inVal = ReadSingle(d, 4);
        if (d[1] != 0) { WriteSingle(d, 36, inVal); return; }             // .ByPass: Out = In

        string key = StatKey(ctx, ins);
        if (!_rlimLastScan.ContainsKey(key)) _rlimLastScan[key] = _clockMs;
        double deltaT = (_clockMs - _rlimLastScan[key]) / 1000.0;
        _rlimLastScan[key] = _clockMs;

        if (_statsFirstRun.Add(key)) { WriteSingle(d, 36, inVal); return; } // first scan: Out = In

        float prev = ReadSingle(d, 36);
        float delta = inVal - prev;
        float maxInc = (float)(inc * deltaT), maxDec = (float)(dec * deltaT);
        float outVal;
        if (delta > maxInc) outVal = prev + maxInc;
        else if (-delta > maxDec) outVal = prev - maxDec;
        else outVal = inVal;
        WriteSingle(d, 36, outVal);
    }

    // ---------- faults ----------

    private void Fault(int type, int code, string description, bool major)
    {
        _faults.Add(new FaultRecord(type, code, description, _clockMs, major));
        if (major) State = ControllerState.Faulted;
    }

    // ---------- byte helpers ----------

    private static int ReadInt32(byte[] d, int o) => System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(d.AsSpan(o, 4));
    private static void WriteInt32(byte[] d, int o, int v) => System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(d.AsSpan(o, 4), v);
    private static float ReadSingle(byte[] d, int o) => System.Buffers.Binary.BinaryPrimitives.ReadSingleLittleEndian(d.AsSpan(o, 4));
    private static void WriteSingle(byte[] d, int o, float v) => System.Buffers.Binary.BinaryPrimitives.WriteSingleLittleEndian(d.AsSpan(o, 4), v);
    private static bool GetBit(byte[] d, int o, int bit) => (d[o] & (1 << bit)) != 0;
    private static void SetBit(byte[] d, int o, int bit, bool value)
    {
        if (value) d[o] |= (byte)(1 << bit);
        else d[o] &= (byte)~(1 << bit);
    }
}