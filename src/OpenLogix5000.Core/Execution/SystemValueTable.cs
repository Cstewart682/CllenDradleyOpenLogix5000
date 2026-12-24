using OpenLogix5000.Core.Model;

namespace OpenLogix5000.Core.Execution;

/// <summary>
/// The controller's GSV/SSV system-value table (Studio 5000 "Get and Set System Data"). Real Logix
/// controllers store status in typed objects (Controller, Task, Program, Module, WallClockTime,
/// FaultLog, …); GSV reads an attribute into a destination tag, SSV writes a source tag into a
/// settable attribute. This table is the simulator's backing store: the <see cref="ScanEngine"/>
/// refreshes the live values each scan (scan times, fault counts, mode, wall clock) and the GSV/SSV
/// instruction handlers read/write through it.
///
/// Semantics per the captured official help pages (docs\raw-help\input-output-instructions\):
/// - GSV(Class, Instance, Attribute, Dest): "retrieves the specified information and places it in
///   the destination." Only the specified size is copied; a too-small destination logs minor fault
///   4/7 and leaves the destination unchanged.
/// - SSV(Class, Instance, Attribute, Source): "sets the specified attribute with data from the
///   source." Only settable attributes are writable.
/// - Minor faults: invalid object address 4/5; object does not support GSV/SSV or invalid attribute
///   or not enough information for SSV → 4/6.
/// - Time-valued attributes (Rate, Watchdog, LastScanTime, MaxScanTime) are microseconds.
///
/// The attribute set implemented here is the documented, simulator-sourceable subset (scalars; the
/// DINT[11] fault-record arrays are not modelled). Attribute names are case-insensitive, matching
/// Studio. Unknown class/instance/attribute → the documented minor faults.
/// </summary>
public sealed class SystemValueTable
{
    /// <summary>Object classes the simulator exposes for GSV/SSV.</summary>
    public enum SysClass
    {
        Controller,
        Task,
        Program,
        Module,
        WallClockTime,
        FaultLog,
    }

    /// <summary>One GSV/SSV-able attribute: its data type, size, and get/set support.</summary>
    public sealed record Attribute(string Name, LogixDataType Type, int SizeBytes, bool CanGet, bool CanSet);

    /// <summary>Parse a class name ("CONTROLLER", "TASK", …) case-insensitively.</summary>
    public static bool TryParseClass(string name, out SysClass cls)
    {
        switch (name.Trim().ToUpperInvariant())
        {
            case "CONTROLLER": cls = SysClass.Controller; return true;
            case "TASK": cls = SysClass.Task; return true;
            case "PROGRAM": cls = SysClass.Program; return true;
            case "MODULE": cls = SysClass.Module; return true;
            case "WALLCLOCKTIME": case "WALLCLOCK": cls = SysClass.WallClockTime; return true;
            case "FAULTLOG": cls = SysClass.FaultLog; return true;
            default: cls = default; return false;
        }
    }

    // ---- static attribute descriptors per class (name -> Attribute) ----
    private static readonly Dictionary<string, Attribute> ControllerAttrs = Build(
        ("Name", LogixDataType.String, 0, canGet: true, canSet: false),
        ("TimeSlice", LogixDataType.Int, 2, canGet: true, canSet: true),
        ("ShareUnusedTimeSlice", LogixDataType.Int, 2, canGet: true, canSet: true),
        ("MajorRevision", LogixDataType.Int, 2, canGet: true, canSet: false),
        ("MinorRevision", LogixDataType.Int, 2, canGet: true, canSet: false));

    private static readonly Dictionary<string, Attribute> TaskAttrs = Build(
        ("Name", LogixDataType.String, 0, canGet: true, canSet: false),
        ("Priority", LogixDataType.Int, 2, canGet: true, canSet: true),
        ("Rate", LogixDataType.DInt, 4, canGet: true, canSet: true),
        ("Watchdog", LogixDataType.DInt, 4, canGet: true, canSet: true),
        ("InhibitTask", LogixDataType.DInt, 4, canGet: true, canSet: true),
        ("DisableUpdateOutputs", LogixDataType.DInt, 4, canGet: true, canSet: true),
        ("LastScanTime", LogixDataType.DInt, 4, canGet: true, canSet: true),
        ("MaxScanTime", LogixDataType.DInt, 4, canGet: true, canSet: true),
        ("OverlapCount", LogixDataType.DInt, 4, canGet: true, canSet: true));

    private static readonly Dictionary<string, Attribute> ProgramAttrs = Build(
        ("DisableFlag", LogixDataType.SInt, 1, canGet: true, canSet: true),
        ("LastScanTime", LogixDataType.DInt, 4, canGet: true, canSet: true),
        ("MaxScanTime", LogixDataType.DInt, 4, canGet: true, canSet: true));

    private static readonly Dictionary<string, Attribute> ModuleAttrs = Build(
        ("FaultCode", LogixDataType.DInt, 4, canGet: true, canSet: false),
        ("FaultInfo", LogixDataType.DInt, 4, canGet: true, canSet: false),
        ("Mode", LogixDataType.Int, 2, canGet: true, canSet: false));

    private static readonly Dictionary<string, Attribute> WallClockAttrs = Build(
        ("CurrentValue", LogixDataType.LInt, 8, canGet: true, canSet: true),
        ("CSTOffset", LogixDataType.DInt, 4, canGet: true, canSet: true),
        ("ApplyDST", LogixDataType.SInt, 1, canGet: true, canSet: true));

    private static readonly Dictionary<string, Attribute> FaultLogAttrs = Build(
        ("MajorEvents", LogixDataType.Int, 2, canGet: true, canSet: true),
        ("MinorEvents", LogixDataType.Int, 2, canGet: true, canSet: true),
        ("MajorFaultBits", LogixDataType.DInt, 4, canGet: true, canSet: true),
        ("MinorFaultBits", LogixDataType.DInt, 4, canGet: true, canSet: true));

    private static Dictionary<string, Attribute> Build(params (string Name, LogixDataType Type, int Size, bool canGet, bool canSet)[] defs)
    {
        var d = new Dictionary<string, Attribute>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, type, size, canGet, canSet) in defs)
            d[name] = new Attribute(name, type, size, canGet, canSet);
        return d;
    }

    private static Dictionary<string, Attribute> DescriptorsFor(SysClass cls) => cls switch
    {
        SysClass.Controller => ControllerAttrs,
        SysClass.Task => TaskAttrs,
        SysClass.Program => ProgramAttrs,
        SysClass.Module => ModuleAttrs,
        SysClass.WallClockTime => WallClockAttrs,
        SysClass.FaultLog => FaultLogAttrs,
        _ => new(),
    };

    /// <summary>Look up an attribute descriptor for a class. Returns null for unknown attributes.</summary>
    public static Attribute? FindAttribute(SysClass cls, string attributeName) =>
        DescriptorsFor(cls).TryGetValue(attributeName.Trim(), out var a) ? a : null;

    /// <summary>Whether the class itself is a valid GSV/SSV object (used for fault 4/5 vs 4/6).</summary>
    public static bool IsSupportedClass(SysClass cls) => DescriptorsFor(cls).Count > 0;

    // ---- live value store ----
    // Keyed "Class|Instance|Attribute" (all case-insensitive). Values are boxed: long (integral/bool),
    // double (real), or string. The engine Refresh()s the live entries each scan.
    private readonly Dictionary<string, object> _values = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, long> _maxScanTimeUs = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, long> _overlapCount = new(StringComparer.OrdinalIgnoreCase);

    private static string Key(SysClass cls, string instance, string attr) => $"{cls}|{instance}|{attr}";

    /// <summary>Read a live value. Returns false when the attribute has no value yet.</summary>
    public bool TryGetValue(SysClass cls, string instance, string attr, out object value) =>
        _values.TryGetValue(Key(cls, instance, attr), out value!);

    /// <summary>Write a live value (engine refresh, or SSV).</summary>
    public void SetValue(SysClass cls, string instance, string attr, object value) =>
        _values[Key(cls, instance, attr)] = value;

    /// <summary>Record a program/task scan duration (microseconds) for Last/Max scan-time attributes.</summary>
    public void RecordScanTimeUs(SysClass cls, string instance, long us)
    {
        SetValue(cls, instance, "LastScanTime", us);
        var key = Key(cls, instance, "MaxScanTime");
        if (!_maxScanTimeUs.TryGetValue(key, out var max) || us > max)
        {
            _maxScanTimeUs[key] = us;
            SetValue(cls, instance, "MaxScanTime", us);
        }
    }

    /// <summary>Increment a task's overlap count (triggered while still executing).</summary>
    public void BumpOverlapCount(string taskName)
    {
        var key = Key(SysClass.Task, taskName, "OverlapCount");
        _overlapCount.TryGetValue(key, out var n);
        _overlapCount[key] = n + 1;
        SetValue(SysClass.Task, taskName, "OverlapCount", _overlapCount[key]);
    }

    /// <summary>
    /// Refresh the values the engine can derive from the live project + its own state. Called once per
    /// scan by <see cref="ScanEngine"/>. Scan-time, overlap and fault-log values are cumulative and are
    /// NOT reset here (they persist for the controller's life, matching Studio).
    /// </summary>
    public void Refresh(Project project, ScanEngine engine, int majorFaultCount, int minorFaultCount, long majorFaultBits, long minorFaultBits)
    {
        var ctrl = project.Controller;

        // Controller object
        SetValue(SysClass.Controller, "", "Name", ctrl.Name);
        SetValue(SysClass.Controller, "", "MajorRevision", (long)ctrl.MajorRevision);
        SetValue(SysClass.Controller, "", "MinorRevision", (long)ctrl.MinorRevision);
        // Studio defaults: TimeSlice 50 (10..90), ShareUnusedTimeSlice 1.
        if (!TryGetValue(SysClass.Controller, "", "TimeSlice", out _)) SetValue(SysClass.Controller, "", "TimeSlice", 50L);
        if (!TryGetValue(SysClass.Controller, "", "ShareUnusedTimeSlice", out _)) SetValue(SysClass.Controller, "", "ShareUnusedTimeSlice", 1L);

        // Task objects — config-derived attributes + live inhibit state.
        foreach (var task in ctrl.Tasks)
        {
            SetValue(SysClass.Task, task.Name, "Name", task.Name);
            SetValue(SysClass.Task, task.Name, "Priority", (long)task.Priority);
            SetValue(SysClass.Task, task.Name, "Rate", (long)task.RateMs * 1000);          // µs
            SetValue(SysClass.Task, task.Name, "Watchdog", (long)task.WatchdogMs * 1000);   // µs
            SetValue(SysClass.Task, task.Name, "InhibitTask", task.InhibitTask ? 1L : 0L);
            SetValue(SysClass.Task, task.Name, "DisableUpdateOutputs", task.DisableUpdateOutputs ? 1L : 0L);
        }

        // Program objects — disable flag reflects the model's Enabled.
        foreach (var program in ctrl.AllPrograms)
            SetValue(SysClass.Program, program.Name, "DisableFlag", program.Enabled ? 0L : 1L);

        // Module objects — offline: no fault, mode = run (0x1 = "Run" per module-profile convention).
        foreach (var module in EnumerateModules(ctrl.Io))
        {
            if (string.IsNullOrEmpty(module.ModuleName)) continue;
            SetValue(SysClass.Module, module.ModuleName, "FaultCode", 0L);
            SetValue(SysClass.Module, module.ModuleName, "FaultInfo", 0L);
            SetValue(SysClass.Module, module.ModuleName, "Mode", 0x1L);
        }

        // WallClockTime.CurrentValue — µs since Unix epoch (documented).
        long epochUs = new DateTimeOffset(DateTime.UtcNow).ToUnixTimeMilliseconds() * 1000;
        SetValue(SysClass.WallClockTime, "", "CurrentValue", epochUs);
        if (!TryGetValue(SysClass.WallClockTime, "", "CSTOffset", out _)) SetValue(SysClass.WallClockTime, "", "CSTOffset", 0L);
        if (!TryGetValue(SysClass.WallClockTime, "", "ApplyDST", out _)) SetValue(SysClass.WallClockTime, "", "ApplyDST", 0L);

        // FaultLog object — cumulative counts + current fault bits.
        SetValue(SysClass.FaultLog, "", "MajorEvents", (long)majorFaultCount);
        SetValue(SysClass.FaultLog, "", "MinorEvents", (long)minorFaultCount);
        SetValue(SysClass.FaultLog, "", "MajorFaultBits", majorFaultBits);
        SetValue(SysClass.FaultLog, "", "MinorFaultBits", minorFaultBits);
    }

    private static IEnumerable<IoModule> EnumerateModules(ModuleTree tree)
    {
        foreach (var m in tree.LocalModules) { yield return m; foreach (var c in Descendants(m)) yield return c; }
        foreach (var m in tree.ExpansionInterfaces) { yield return m; foreach (var c in Descendants(m)) yield return c; }
    }

    private static IEnumerable<IoModule> Descendants(IoModule m)
    {
        foreach (var c in m.Children) { yield return c; foreach (var g in Descendants(c)) yield return g; }
    }
}