using System.Buffers.Binary;
using System.Text;
using OpenLogix5000.Core.Model;

namespace OpenLogix5000.Core.Execution;

/// <summary>Resolved reference to one tag element (or structure member) inside TagMemory.</summary>
public readonly struct TagRef
{
    public TagRef(TagInstance instance, int offset, int size, string typeName, int bitIndex = -1)
    {
        Instance = instance;
        Offset = offset;
        Size = size;
        TypeName = typeName;
        BitIndex = bitIndex;
    }

    public TagInstance Instance { get; }
    public int Offset { get; }
    public int Size { get; }
    public string TypeName { get; }

    /// <summary>Bit index counted from the byte at Offset when the reference addresses a bit
    /// (values ≥ 8 address subsequent bytes — e.g. PID .CTL bits 7..31; -1 = whole byte/value).</summary>
    public int BitIndex { get; }

    public bool IsValid => Instance != null && Offset >= 0 && Size > 0;
}

/// <summary>One live tag instance in the simulated controller's memory.</summary>
public sealed class TagInstance
{
    public required string Scope { get; init; }      // "" = controller scope, else program name
    public required string Name { get; init; }
    public required string DataTypeName { get; init; }
    public int[] Dimensions { get; init; } = Array.Empty<int>();
    public byte[] Data { get; set; } = Array.Empty<byte>();

    /// <summary>System structure kind (TIMER/COUNTER/MESSAGE) for synthesized status semantics.</summary>
    public SystemStructKind SystemKind { get; init; } = SystemStructKind.None;

    public string FullName => Scope.Length == 0 ? Name : $"Program:{Scope}.{Name}";
}

public enum SystemStructKind
{
    None,
    Timer,
    Counter,
    Message,
    Control,
    Pid,
    MovingAverage,
    MaximumCapture,
    MinimumCapture,
    MovingStdDev,
    Select,
    Multiplexer,
    SelectEnhanced,
    HlLimit,
    SelectableNegate,
    SelectedSummer,
    RateLimiter,
    FlipFlopD,
    FlipFlopJk,
    SetDominant,
    ResetDominant,
    MaskedMove,
    BitFieldDistribute,
    LowPassFilter,
    HighPassFilter,
    NotchFilter,
    Derivative,
    LeadLagSecOrder,
    FbdOneShot,
}

/// <summary>One leaf member of a resolved structure layout.</summary>
public sealed class LayoutMember
{
    public required string Name { get; init; }
    public int Offset { get; init; }
    public int Size { get; init; }
    public required string TypeName { get; init; }
    public bool IsBit { get; init; }
    public int Bit { get; init; }
}

/// <summary>
/// Byte-oriented tag memory for the simulated controller: every project tag gets an instance;
/// UDT instances get a flat member table (full dotted paths -> offsets) resolved from the
/// project's data types; system structures (TIMER, COUNTER, MESSAGE) use canonical simulator
/// layouts. Status-bit members of timers/counters (.EN/.TT/.DN/.TE, .DN/.OV/.UL/.CU/.CD) are
/// real bits in memory so rung logic and CIP reads see consistent values.
///
/// Member-name sets confirmed against the official help pages (docs\raw-help\): TIMER =
/// .EN/.TT/.DN/.PRE/.ACC; COUNTER = .CU/.CD/.DN/.OV/.UN/.PRE/.ACC. See docs\PROTOCOL_NOTES.md.
/// </summary>
public sealed class TagMemory
{
    private readonly Dictionary<string, TagInstance> _instances = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<TagInstance, Dictionary<string, LayoutMember>> _memberTables = new();
    // Concurrent: the force table (UI thread) adds/removes forces while the scan thread reads them
    // every scan. TagInstance has no value equality, so the default comparer is reference equality.
    private readonly System.Collections.Concurrent.ConcurrentDictionary<TagInstance, byte[]> _forces = new();
    private Model.Project? _project;

    public IReadOnlyCollection<TagInstance> Instances => _instances.Values;

    /// <summary>Build memory for a project: instances + resolved member tables + initial values.</summary>
    public static TagMemory FromProject(Model.Project project)
    {
        var mem = new TagMemory { _project = project };
        foreach (var tag in project.Controller.ControllerTags)
            mem.CreateInstance("", tag);
        foreach (var program in project.Controller.AllPrograms)
            foreach (var tag in program.Tags)
                mem.CreateInstance(program.Name, tag);
        return mem;
    }

    public TagInstance? Find(string scope, string name) =>
        _instances.TryGetValue(Key(scope, name), out var t) ? t : null;

    public TagInstance? FindByName(string name)
    {
        if (_instances.TryGetValue(Key("", name), out var ctl)) return ctl;
        foreach (var inst in _instances.Values)
            if (string.Equals(inst.Name, name, StringComparison.OrdinalIgnoreCase)) return inst;
        return null;
    }

    public void CreateInstance(string scope, Tag tag)
    {
        var key = Key(scope, tag.Name);
        if (_instances.ContainsKey(key)) return;

        var (size, sysKind) = ResolveBaseType(tag.DataTypeName);
        long count = Math.Max(1, tag.ElementCount);
        var inst = new TagInstance
        {
            Scope = scope,
            Name = tag.Name,
            DataTypeName = tag.DataTypeName,
            Dimensions = (int[])tag.Dimensions.Clone(),
            Data = new byte[(int)(size * count)],
            SystemKind = sysKind,
        };
        _instances[key] = inst;

        if (sysKind == SystemStructKind.Timer) BuildSystemMemberTable(inst, TimerLayout());
        else if (sysKind == SystemStructKind.Counter) BuildSystemMemberTable(inst, CounterLayout());
        else if (sysKind == SystemStructKind.Control) BuildSystemMemberTable(inst, ControlLayout());
        else if (sysKind == SystemStructKind.Pid) BuildSystemMemberTable(inst, PidLayout());
        else if (sysKind == SystemStructKind.MovingAverage) BuildSystemMemberTable(inst, MovingAverageLayout());
        else if (sysKind == SystemStructKind.MaximumCapture) BuildSystemMemberTable(inst, MaximumCaptureLayout());
        else if (sysKind == SystemStructKind.MinimumCapture) BuildSystemMemberTable(inst, MinimumCaptureLayout());
        else if (sysKind == SystemStructKind.MovingStdDev) BuildSystemMemberTable(inst, MovingStdDevLayout());
        else if (sysKind == SystemStructKind.Select) BuildSystemMemberTable(inst, SelectLayout());
        else if (sysKind == SystemStructKind.Multiplexer) BuildSystemMemberTable(inst, MultiplexerLayout());
        else if (sysKind == SystemStructKind.SelectEnhanced) BuildSystemMemberTable(inst, SelectEnhancedLayout());
        else if (sysKind == SystemStructKind.HlLimit) BuildSystemMemberTable(inst, HlLimitLayout());
        else if (sysKind == SystemStructKind.SelectableNegate) BuildSystemMemberTable(inst, SelectableNegateLayout());
        else if (sysKind == SystemStructKind.SelectedSummer) BuildSystemMemberTable(inst, SelectedSummerLayout());
        else if (sysKind == SystemStructKind.RateLimiter) BuildSystemMemberTable(inst, RateLimiterLayout());
        else if (sysKind == SystemStructKind.FlipFlopD) BuildSystemMemberTable(inst, FlipFlopDLayout());
        else if (sysKind == SystemStructKind.FlipFlopJk) BuildSystemMemberTable(inst, FlipFlopJkLayout());
        else if (sysKind == SystemStructKind.SetDominant) BuildSystemMemberTable(inst, SetDominantLayout());
        else if (sysKind == SystemStructKind.ResetDominant) BuildSystemMemberTable(inst, ResetDominantLayout());
        else if (sysKind == SystemStructKind.MaskedMove) BuildSystemMemberTable(inst, MaskedMoveLayout());
        else if (sysKind == SystemStructKind.BitFieldDistribute) BuildSystemMemberTable(inst, BitFieldDistributeLayout());
        else if (sysKind == SystemStructKind.LowPassFilter) BuildSystemMemberTable(inst, LowPassFilterLayout());
        else if (sysKind == SystemStructKind.HighPassFilter) BuildSystemMemberTable(inst, HighPassFilterLayout());
        else if (sysKind == SystemStructKind.NotchFilter) BuildSystemMemberTable(inst, NotchFilterLayout());
        else if (sysKind == SystemStructKind.Derivative) BuildSystemMemberTable(inst, DerivativeLayout());
        else if (sysKind == SystemStructKind.LeadLagSecOrder) BuildSystemMemberTable(inst, LeadLagSecOrderLayout());
        else if (sysKind == SystemStructKind.FbdOneShot) BuildSystemMemberTable(inst, FbdOneShotLayout());
        else if (!DataTypeInfo.TryParseName(tag.DataTypeName, out _))
            BuildUdtMemberTable(inst, tag.DataTypeName, (int)Math.Max(1, tag.ElementCount));

        // FB-style select/limit and statistical structures: official defaults — .EnableIn defaults
        // to set; MAVE's .SampleEnable also defaults to set (MSTD's does not); SNEG's .NegateEnable
        // defaults to set; SSUM's Gain1..Gain8 default to 1.0.
        if (sysKind is SystemStructKind.MovingAverage or SystemStructKind.MaximumCapture
            or SystemStructKind.MinimumCapture or SystemStructKind.MovingStdDev
            or SystemStructKind.Select or SystemStructKind.Multiplexer
            or SystemStructKind.SelectEnhanced or SystemStructKind.HlLimit
            or SystemStructKind.SelectableNegate or SystemStructKind.SelectedSummer
            or SystemStructKind.RateLimiter
            or SystemStructKind.LowPassFilter or SystemStructKind.HighPassFilter
            or SystemStructKind.NotchFilter or SystemStructKind.Derivative
            or SystemStructKind.LeadLagSecOrder
            or SystemStructKind.FbdOneShot)
        {
            inst.Data[0] = 1; // .EnableIn (official default: set, for all FB structures)
            if (sysKind == SystemStructKind.MovingAverage) inst.Data[3] = 1; // .SampleEnable
            if (sysKind == SystemStructKind.SelectableNegate) inst.Data[1] = 1; // .NegateEnable
            if (sysKind == SystemStructKind.SelectedSummer)
                for (int g = 0; g < 8; g++)
                    System.Buffers.Binary.BinaryPrimitives.WriteSingleLittleEndian(inst.Data.AsSpan(16 + g * 8, 4), 1.0f);
            // Official defaults for the filter family: DERV .Gain = 1.0; NTCH .WNotch = max positive
            // float and .QFactor = 0.5; LDL2 .ZetaLag = 0.05 and .Order = 2. (LPF/HPF WLag/WLead and
            // Order default to 0/1 which the zeroed struct already provides.)
            if (sysKind == SystemStructKind.Derivative)
                System.Buffers.Binary.BinaryPrimitives.WriteSingleLittleEndian(inst.Data.AsSpan(8, 4), 1.0f); // .Gain
            if (sysKind == SystemStructKind.NotchFilter)
            {
                System.Buffers.Binary.BinaryPrimitives.WriteSingleLittleEndian(inst.Data.AsSpan(12, 4), float.MaxValue); // .WNotch
                System.Buffers.Binary.BinaryPrimitives.WriteSingleLittleEndian(inst.Data.AsSpan(16, 4), 0.5f);          // .QFactor
                System.Buffers.Binary.BinaryPrimitives.WriteSingleLittleEndian(inst.Data.AsSpan(20, 4), 2.0f);          // .Order
            }
            if (sysKind == SystemStructKind.LeadLagSecOrder)
            {
                System.Buffers.Binary.BinaryPrimitives.WriteSingleLittleEndian(inst.Data.AsSpan(24, 4), 0.05f); // .ZetaLag
                System.Buffers.Binary.BinaryPrimitives.WriteSingleLittleEndian(inst.Data.AsSpan(28, 4), 2.0f); // .Order
            }
        }

        if (!string.IsNullOrWhiteSpace(tag.InitialValue))
            ValueLoader.ApplyInitial(inst, tag.InitialValue, this);
    }

    private static string Key(string scope, string name) => scope + "\u0000" + name;

    private static (int Size, SystemStructKind Kind) ResolveBaseType(string typeName)
    {
        if (DataTypeInfo.TryParseName(typeName, out var baseType))
        {
            if (baseType == LogixDataType.String) return (DataTypeInfo.StringTotalBytes, SystemStructKind.None);
            return (Math.Max(1, DataTypeInfo.ElementSize(baseType)), SystemStructKind.None);
        }

        switch (typeName.ToUpperInvariant())
        {
            case "TIMER":
            case "TOF":
            case "RTO":
            case "RTOR":
            case "TONR":
            case "TOFR":
                return (12, SystemStructKind.Timer);
            case "COUNTER":
            case "CTU":
            case "CTD":
            case "CTUD":
                return (12, SystemStructKind.Counter);
            case "MESSAGE":
            case "MSG":
                return (64, SystemStructKind.Message);
            case "CONTROL":
                return (12, SystemStructKind.Control);
            case "PID":
                return (184, SystemStructKind.Pid); // simulator-defined layout; member set official
            case "MOVING_AVERAGE":
                return (32, SystemStructKind.MovingAverage);
            case "MAXIMUM_CAPTURE":
                return (20, SystemStructKind.MaximumCapture);
            case "MINIMUM_CAPTURE":
                return (20, SystemStructKind.MinimumCapture);
            case "MOVING_STD_DEV":
                return (32, SystemStructKind.MovingStdDev);
            case "SELECT":
                return (20, SystemStructKind.Select);
            case "MULTIPLEXER":
                return (52, SystemStructKind.Multiplexer);
            case "SELECT_ENHANCED":
                return (72, SystemStructKind.SelectEnhanced);
            case "HL_LIMIT":
                return (32, SystemStructKind.HlLimit);
            case "SELECTABLE_NEGATE":
                return (16, SystemStructKind.SelectableNegate);
            case "SELECTED_SUMMER":
                return (88, SystemStructKind.SelectedSummer);
            case "RATE_LIMITER":
                return (44, SystemStructKind.RateLimiter);
            case "FLIP_FLOP_D":
                return (8, SystemStructKind.FlipFlopD);
            case "FLIP_FLOP_JK":
                return (8, SystemStructKind.FlipFlopJk);
            case "SETD":
                return (8, SystemStructKind.SetDominant);
            case "RESD":
                return (8, SystemStructKind.ResetDominant);
            case "FBD_MASKED_MOVE":
                return (24, SystemStructKind.MaskedMove);
            case "FBD_BIT_FIELD_DISTRIBUTE":
                return (32, SystemStructKind.BitFieldDistribute);
            case "FILTER_LOW_PASS":
                return (52, SystemStructKind.LowPassFilter);
            case "FILTER_HIGH_PASS":
                return (52, SystemStructKind.HighPassFilter);
            case "FILTER_NOTCH":
                return (56, SystemStructKind.NotchFilter);
            case "DERIVATIVE":
                return (48, SystemStructKind.Derivative);
            case "LEAD_LAG_SEC_ORDER":
                return (56, SystemStructKind.LeadLagSecOrder);
            case "FBD_ONESHOT":
                return (8, SystemStructKind.FbdOneShot);
        }

        return (4, SystemStructKind.None); // unknown: opaque blob, importer flags it
    }

    private void BuildSystemMemberTable(TagInstance inst, IReadOnlyList<LayoutMember> layout)
    {
        var table = new Dictionary<string, LayoutMember>(StringComparer.OrdinalIgnoreCase);
        foreach (var m in layout) table[m.Name] = m;
        _memberTables[inst] = table;
    }

    private void BuildUdtMemberTable(TagInstance inst, string udtName, int elementCount = 1)
    {
        if (_project == null) return;
        var udt = _project.Controller.DataTypes.Find(udtName);
        if (udt == null) return;

        var table = new Dictionary<string, LayoutMember>(StringComparer.OrdinalIgnoreCase);
        int total = WalkUdt(udt, prefix: "", baseOffset: 0, table, depth: 0);
        // grow instance data if the UDT is larger than the base-size estimate; arrays hold
        // elementCount contiguous padded elements (the wire/transfer stride).
        int needed = ((total + 3) & ~3) * Math.Max(1, elementCount);
        if (inst.Data.Length < needed)
        {
            var grown = inst.Data;
            Array.Resize(ref grown, needed);
            inst.Data = grown;
        }
        _memberTables[inst] = table;
    }

    private int WalkUdt(UserDataType udt, string prefix, int baseOffset,
        Dictionary<string, LayoutMember> table, int depth)
    {
        if (depth > 16) return baseOffset; // cyclic guard
        int offset = baseOffset;
        foreach (var m in udt.Members)
        {
            string path = prefix.Length == 0 ? m.Name : prefix + "." + m.Name;

            if (DataTypeInfo.TryParseName(m.DataTypeName, out var baseType))
            {
                int elemSize = baseType == LogixDataType.String
                    ? DataTypeInfo.StringBytes(m.StringCapacity)
                    : Math.Max(1, DataTypeInfo.ElementSize(baseType));
                int dimCount = m.Dimensions.Length == 0 ? 1 : m.Dimensions.Aggregate(1, (a, b) => a * b);
                table[path] = new LayoutMember { Name = m.Name, Offset = offset, Size = elemSize * dimCount, TypeName = m.DataTypeName };
                offset += elemSize * dimCount;
            }
            else
            {
                var nested = _project?.Controller.DataTypes.Find(m.DataTypeName);
                if (nested != null)
                {
                    int nestedSize = WalkUdt(nested, path, offset, table, depth + 1);
                    // also expose the nested struct itself as a member
                    table[path] = new LayoutMember { Name = m.Name, Offset = offset, Size = nestedSize, TypeName = nested.Name };
                    offset = nestedSize + offset;
                }
                else
                {
                    table[path] = new LayoutMember { Name = m.Name, Offset = offset, Size = 4, TypeName = m.DataTypeName };
                    offset += 4;
                }
            }
        }
        return offset;
    }

    public IReadOnlyList<LayoutMember> GetLayout(TagInstance inst) =>
        _memberTables.TryGetValue(inst, out var t) ? t.Values.ToList() : Array.Empty<LayoutMember>();

    /// <summary>Canonical TIMER layout (official members): PRE@0, ACC@4, status byte@8 (EN b0, TT b1, DN b2).</summary>
    public static IReadOnlyList<LayoutMember> TimerLayout() => new LayoutMember[]
    {
        new() { Name = "PRE", Offset = 0, Size = 4, TypeName = "DINT" },
        new() { Name = "ACC", Offset = 4, Size = 4, TypeName = "DINT" },
        new() { Name = "EN", Offset = 8, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 0 },
        new() { Name = "TT", Offset = 8, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 1 },
        new() { Name = "DN", Offset = 8, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 2 },
    };

    /// <summary>Canonical COUNTER layout (official member names): PRE@0, ACC@4, status byte@8 (DN b0, OV b1, UN b2, CU b3, CD b4).</summary>
    public static IReadOnlyList<LayoutMember> CounterLayout() => new LayoutMember[]
    {
        new() { Name = "PRE", Offset = 0, Size = 4, TypeName = "DINT" },
        new() { Name = "ACC", Offset = 4, Size = 4, TypeName = "DINT" },
        new() { Name = "DN", Offset = 8, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 0 },
        new() { Name = "OV", Offset = 8, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 1 },
        new() { Name = "UN", Offset = 8, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 2 },
        new() { Name = "CU", Offset = 8, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 3 },
        new() { Name = "CD", Offset = 8, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 4 },
    };

    /// <summary>
    /// CONTROL layout for the FFL/FFU FIFO instructions (official member names from the
    /// array/file/shift help pages: .EN/.DN/.EM/.EU/.LEN/.POS). Internal simulator layout:
    /// LEN@0, POS@4, status byte@8 (EN b0, DN b1, EM b2, EU b3). The real controller's CONTROL
    /// wire layout is not in the crawled corpus — see docs\HARDWARE_PENDING.md.
    /// </summary>
    public static IReadOnlyList<LayoutMember> ControlLayout() => new LayoutMember[]
    {
        new() { Name = "LEN", Offset = 0, Size = 4, TypeName = "DINT" },
        new() { Name = "POS", Offset = 4, Size = 4, TypeName = "DINT" },
        new() { Name = "EN", Offset = 8, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 0 },
        new() { Name = "DN", Offset = 8, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 1 },
        new() { Name = "EM", Offset = 8, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 2 },
        new() { Name = "EU", Offset = 8, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 3 },
        new() { Name = "UL", Offset = 8, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 4 },
        new() { Name = "ER", Offset = 8, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 5 },
    };

    /// <summary>
    /// PID structure layout (simulator-defined offsets; the member set and semantics are the
    /// official ones from the PID help page). .CTL is the 32-bit status word — its bits are also
    /// exposed as named members (EN=31 … PVHA=7). .DATA[17] holds the loop's internal state
    /// (integral accumulation, previous PV/ERR/CV, scaling constants, …); element addressing of
    /// .DATA is not modelled — the engine accesses it by raw offset.
    /// </summary>
    public static IReadOnlyList<LayoutMember> PidLayout() => new LayoutMember[]
    {
        new() { Name = "CTL", Offset = 0, Size = 4, TypeName = "DINT" },
        new() { Name = "SP", Offset = 4, Size = 4, TypeName = "REAL" },
        new() { Name = "KP", Offset = 8, Size = 4, TypeName = "REAL" },
        new() { Name = "KI", Offset = 12, Size = 4, TypeName = "REAL" },
        new() { Name = "KD", Offset = 16, Size = 4, TypeName = "REAL" },
        new() { Name = "BIAS", Offset = 20, Size = 4, TypeName = "REAL" },
        new() { Name = "MAXS", Offset = 24, Size = 4, TypeName = "REAL" },
        new() { Name = "MINS", Offset = 28, Size = 4, TypeName = "REAL" },
        new() { Name = "DB", Offset = 32, Size = 4, TypeName = "REAL" },
        new() { Name = "SO", Offset = 36, Size = 4, TypeName = "REAL" },
        new() { Name = "MAXO", Offset = 40, Size = 4, TypeName = "REAL" },
        new() { Name = "MINO", Offset = 44, Size = 4, TypeName = "REAL" },
        new() { Name = "UPD", Offset = 48, Size = 4, TypeName = "REAL" },
        new() { Name = "PV", Offset = 52, Size = 4, TypeName = "REAL" },
        new() { Name = "ERR", Offset = 56, Size = 4, TypeName = "REAL" },
        new() { Name = "OUT", Offset = 60, Size = 4, TypeName = "REAL" },
        new() { Name = "PVH", Offset = 64, Size = 4, TypeName = "REAL" },
        new() { Name = "PVL", Offset = 68, Size = 4, TypeName = "REAL" },
        new() { Name = "DVP", Offset = 72, Size = 4, TypeName = "REAL" },
        new() { Name = "DVN", Offset = 76, Size = 4, TypeName = "REAL" },
        new() { Name = "PVDB", Offset = 80, Size = 4, TypeName = "REAL" },
        new() { Name = "DVDB", Offset = 84, Size = 4, TypeName = "REAL" },
        new() { Name = "MAXI", Offset = 88, Size = 4, TypeName = "REAL" },
        new() { Name = "MINI", Offset = 92, Size = 4, TypeName = "REAL" },
        new() { Name = "TIE", Offset = 96, Size = 4, TypeName = "REAL" },
        new() { Name = "MAXCV", Offset = 100, Size = 4, TypeName = "REAL" },
        new() { Name = "MINCV", Offset = 104, Size = 4, TypeName = "REAL" },
        new() { Name = "MINITIE", Offset = 108, Size = 4, TypeName = "REAL" },
        new() { Name = "MAXTIE", Offset = 112, Size = 4, TypeName = "REAL" },
        new() { Name = "DATA", Offset = 116, Size = 68, TypeName = "REAL" },
        // .CTL status bits (official bit numbers) — also reachable through the .CTL word.
        new() { Name = "EN", Offset = 0, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 31 },
        new() { Name = "CT", Offset = 0, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 30 },
        new() { Name = "CL", Offset = 0, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 29 },
        new() { Name = "PVT", Offset = 0, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 28 },
        new() { Name = "DOE", Offset = 0, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 27 },
        new() { Name = "SWM", Offset = 0, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 26 },
        new() { Name = "CA", Offset = 0, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 25 },
        new() { Name = "MO", Offset = 0, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 24 },
        new() { Name = "PE", Offset = 0, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 23 },
        new() { Name = "NDF", Offset = 0, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 22 },
        new() { Name = "NOBC", Offset = 0, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 21 },
        new() { Name = "NOZC", Offset = 0, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 20 },
        new() { Name = "INI", Offset = 0, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 15 },
        new() { Name = "SPOR", Offset = 0, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 14 },
        new() { Name = "OLL", Offset = 0, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 13 },
        new() { Name = "OLH", Offset = 0, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 12 },
        new() { Name = "EWD", Offset = 0, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 11 },
        new() { Name = "DVNA", Offset = 0, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 10 },
        new() { Name = "DVPA", Offset = 0, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 9 },
        new() { Name = "PVLA", Offset = 0, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 8 },
        new() { Name = "PVHA", Offset = 0, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 7 },
    };

    // ---------- statistical instruction structures (simulator-defined layouts; member set official) ----------

    /// <summary>MOVING_AVERAGE (MAVE): inputs EnableIn/In/InFault/Initialize/SampleEnable/
    /// NumberOfSamples/UseWeights, outputs EnableOut/Out/Status. Byte 28 is an internal sample
    /// count (not an official member).</summary>
    public static IReadOnlyList<LayoutMember> MovingAverageLayout() => new LayoutMember[]
    {
        new() { Name = "EnableIn", Offset = 0, Size = 1, TypeName = "BOOL" },
        new() { Name = "InFault", Offset = 1, Size = 1, TypeName = "BOOL" },
        new() { Name = "Initialize", Offset = 2, Size = 1, TypeName = "BOOL" },
        new() { Name = "SampleEnable", Offset = 3, Size = 1, TypeName = "BOOL" },
        new() { Name = "UseWeights", Offset = 4, Size = 1, TypeName = "BOOL" },
        new() { Name = "In", Offset = 8, Size = 4, TypeName = "REAL" },
        new() { Name = "NumberOfSamples", Offset = 12, Size = 4, TypeName = "DINT" },
        new() { Name = "EnableOut", Offset = 16, Size = 1, TypeName = "BOOL" },
        new() { Name = "Out", Offset = 20, Size = 4, TypeName = "REAL" },
        new() { Name = "Status", Offset = 24, Size = 4, TypeName = "DINT" },
        new() { Name = "InstructFault", Offset = 24, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 0 },
        new() { Name = "InFaulted", Offset = 24, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 1 },
        new() { Name = "NumberOfSampInv", Offset = 24, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 2 },
    };

    /// <summary>MAXIMUM_CAPTURE / MINIMUM_CAPTURE (MAXC/MINC): EnableIn/In/Reset/ResetValue →
    /// EnableOut/Out. LastMaximum/LastMinimum live in .Out (Out = captured value at all times).</summary>
    public static IReadOnlyList<LayoutMember> MaximumCaptureLayout() => new LayoutMember[]
    {
        new() { Name = "EnableIn", Offset = 0, Size = 1, TypeName = "BOOL" },
        new() { Name = "Reset", Offset = 1, Size = 1, TypeName = "BOOL" },
        new() { Name = "In", Offset = 4, Size = 4, TypeName = "REAL" },
        new() { Name = "ResetValue", Offset = 8, Size = 4, TypeName = "REAL" },
        new() { Name = "EnableOut", Offset = 12, Size = 1, TypeName = "BOOL" },
        new() { Name = "Out", Offset = 16, Size = 4, TypeName = "REAL" },
    };

    public static IReadOnlyList<LayoutMember> MinimumCaptureLayout() => MaximumCaptureLayout();

    /// <summary>MOVING_STD_DEV (MSTD): like MAVE plus an Average output. Byte 28 is an internal
    /// sample count (not an official member).</summary>
    public static IReadOnlyList<LayoutMember> MovingStdDevLayout() => new LayoutMember[]
    {
        new() { Name = "EnableIn", Offset = 0, Size = 1, TypeName = "BOOL" },
        new() { Name = "InFault", Offset = 1, Size = 1, TypeName = "BOOL" },
        new() { Name = "Initialize", Offset = 2, Size = 1, TypeName = "BOOL" },
        new() { Name = "SampleEnable", Offset = 3, Size = 1, TypeName = "BOOL" },
        new() { Name = "In", Offset = 4, Size = 4, TypeName = "REAL" },
        new() { Name = "NumberOfSamples", Offset = 8, Size = 4, TypeName = "DINT" },
        new() { Name = "EnableOut", Offset = 12, Size = 1, TypeName = "BOOL" },
        new() { Name = "Out", Offset = 16, Size = 4, TypeName = "REAL" },
        new() { Name = "Average", Offset = 20, Size = 4, TypeName = "REAL" },
        new() { Name = "Status", Offset = 24, Size = 4, TypeName = "DINT" },
        new() { Name = "InstructFault", Offset = 24, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 0 },
        new() { Name = "InFaulted", Offset = 24, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 1 },
        new() { Name = "NumberOfSampInv", Offset = 24, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 2 },
    };

    // ---------- select/limit instruction structures (simulator-defined layouts; member set official) ----------

    /// <summary>SELECT (SEL): EnableIn/In1/In2/SelectorIn → EnableOut/Out.</summary>
    public static IReadOnlyList<LayoutMember> SelectLayout() => new LayoutMember[]
    {
        new() { Name = "EnableIn", Offset = 0, Size = 1, TypeName = "BOOL" },
        new() { Name = "SelectorIn", Offset = 1, Size = 1, TypeName = "BOOL" },
        new() { Name = "In1", Offset = 4, Size = 4, TypeName = "REAL" },
        new() { Name = "In2", Offset = 8, Size = 4, TypeName = "REAL" },
        new() { Name = "EnableOut", Offset = 12, Size = 1, TypeName = "BOOL" },
        new() { Name = "Out", Offset = 16, Size = 4, TypeName = "REAL" },
    };

    /// <summary>MULTIPLEXER (MUX): EnableIn/In1..In8/Selector → EnableOut/Out/Status.</summary>
    public static IReadOnlyList<LayoutMember> MultiplexerLayout() => new LayoutMember[]
    {
        new() { Name = "EnableIn", Offset = 0, Size = 1, TypeName = "BOOL" },
        new() { Name = "In1", Offset = 4, Size = 4, TypeName = "REAL" },
        new() { Name = "In2", Offset = 8, Size = 4, TypeName = "REAL" },
        new() { Name = "In3", Offset = 12, Size = 4, TypeName = "REAL" },
        new() { Name = "In4", Offset = 16, Size = 4, TypeName = "REAL" },
        new() { Name = "In5", Offset = 20, Size = 4, TypeName = "REAL" },
        new() { Name = "In6", Offset = 24, Size = 4, TypeName = "REAL" },
        new() { Name = "In7", Offset = 28, Size = 4, TypeName = "REAL" },
        new() { Name = "In8", Offset = 32, Size = 4, TypeName = "REAL" },
        new() { Name = "Selector", Offset = 36, Size = 4, TypeName = "DINT" },
        new() { Name = "EnableOut", Offset = 40, Size = 1, TypeName = "BOOL" },
        new() { Name = "Out", Offset = 44, Size = 4, TypeName = "REAL" },
        new() { Name = "Status", Offset = 48, Size = 4, TypeName = "DINT" },
        new() { Name = "InstructFault", Offset = 48, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 0 },
        new() { Name = "SelectorInv", Offset = 48, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 1 },
    };

    /// <summary>SELECT_ENHANCED (ESEL): 6 inputs with per-input health, InsUsed, selector mode
    /// (0 manual / 1 high / 2 low / 3 median / 4 average), program/operator selector + request
    /// handshaking → EnableOut/Out/SelectedIn/ProgOper/Override/Status.</summary>
    public static IReadOnlyList<LayoutMember> SelectEnhancedLayout() => new LayoutMember[]
    {
        new() { Name = "EnableIn", Offset = 0, Size = 1, TypeName = "BOOL" },
        new() { Name = "In1Fault", Offset = 1, Size = 1, TypeName = "BOOL" },
        new() { Name = "In2Fault", Offset = 2, Size = 1, TypeName = "BOOL" },
        new() { Name = "In3Fault", Offset = 3, Size = 1, TypeName = "BOOL" },
        new() { Name = "In4Fault", Offset = 4, Size = 1, TypeName = "BOOL" },
        new() { Name = "In5Fault", Offset = 5, Size = 1, TypeName = "BOOL" },
        new() { Name = "In6Fault", Offset = 6, Size = 1, TypeName = "BOOL" },
        new() { Name = "ProgProgReq", Offset = 7, Size = 1, TypeName = "BOOL" },
        new() { Name = "ProgOperReq", Offset = 8, Size = 1, TypeName = "BOOL" },
        new() { Name = "ProgOverrideReq", Offset = 9, Size = 1, TypeName = "BOOL" },
        new() { Name = "OperProgReq", Offset = 10, Size = 1, TypeName = "BOOL" },
        new() { Name = "OperOperReq", Offset = 11, Size = 1, TypeName = "BOOL" },
        new() { Name = "ProgValueReset", Offset = 12, Size = 1, TypeName = "BOOL" },
        new() { Name = "In1", Offset = 16, Size = 4, TypeName = "REAL" },
        new() { Name = "In2", Offset = 20, Size = 4, TypeName = "REAL" },
        new() { Name = "In3", Offset = 24, Size = 4, TypeName = "REAL" },
        new() { Name = "In4", Offset = 28, Size = 4, TypeName = "REAL" },
        new() { Name = "In5", Offset = 32, Size = 4, TypeName = "REAL" },
        new() { Name = "In6", Offset = 36, Size = 4, TypeName = "REAL" },
        new() { Name = "InsUsed", Offset = 40, Size = 4, TypeName = "DINT" },
        new() { Name = "SelectorMode", Offset = 44, Size = 4, TypeName = "DINT" },
        new() { Name = "ProgSelector", Offset = 48, Size = 4, TypeName = "DINT" },
        new() { Name = "OperSelector", Offset = 52, Size = 4, TypeName = "DINT" },
        new() { Name = "SelectedIn", Offset = 56, Size = 4, TypeName = "DINT" },
        new() { Name = "EnableOut", Offset = 60, Size = 1, TypeName = "BOOL" },
        new() { Name = "ProgOper", Offset = 61, Size = 1, TypeName = "BOOL" },
        new() { Name = "Override", Offset = 62, Size = 1, TypeName = "BOOL" },
        new() { Name = "Out", Offset = 64, Size = 4, TypeName = "REAL" },
        new() { Name = "Status", Offset = 68, Size = 4, TypeName = "DINT" },
        new() { Name = "InstructFault", Offset = 68, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 0 },
        new() { Name = "InsFaulted", Offset = 68, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 1 },
        new() { Name = "InsUsedInv", Offset = 68, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 2 },
        new() { Name = "SelectorModeInv", Offset = 68, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 3 },
        new() { Name = "ProgSelectorInv", Offset = 68, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 4 },
        new() { Name = "OperSelectorInv", Offset = 68, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 5 },
    };

    /// <summary>HL_LIMIT (HLL): EnableIn/In/HighLimit/LowLimit/SelectLimit → EnableOut/Out/
    /// HighAlarm/LowAlarm/Status.</summary>
    public static IReadOnlyList<LayoutMember> HlLimitLayout() => new LayoutMember[]
    {
        new() { Name = "EnableIn", Offset = 0, Size = 1, TypeName = "BOOL" },
        new() { Name = "In", Offset = 4, Size = 4, TypeName = "REAL" },
        new() { Name = "HighLimit", Offset = 8, Size = 4, TypeName = "REAL" },
        new() { Name = "LowLimit", Offset = 12, Size = 4, TypeName = "REAL" },
        new() { Name = "SelectLimit", Offset = 16, Size = 4, TypeName = "DINT" },
        new() { Name = "EnableOut", Offset = 20, Size = 1, TypeName = "BOOL" },
        new() { Name = "HighAlarm", Offset = 21, Size = 1, TypeName = "BOOL" },
        new() { Name = "LowAlarm", Offset = 22, Size = 1, TypeName = "BOOL" },
        new() { Name = "Out", Offset = 24, Size = 4, TypeName = "REAL" },
        new() { Name = "Status", Offset = 28, Size = 4, TypeName = "DINT" },
        new() { Name = "InstructFault", Offset = 28, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 0 },
        new() { Name = "LimitsInv", Offset = 28, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 1 },
        new() { Name = "SelectLimitInv", Offset = 28, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 2 },
    };

    /// <summary>SELECTABLE_NEGATE (SNEG): EnableIn/In/NegateEnable → EnableOut/Out.</summary>
    public static IReadOnlyList<LayoutMember> SelectableNegateLayout() => new LayoutMember[]
    {
        new() { Name = "EnableIn", Offset = 0, Size = 1, TypeName = "BOOL" },
        new() { Name = "NegateEnable", Offset = 1, Size = 1, TypeName = "BOOL" },
        new() { Name = "In", Offset = 4, Size = 4, TypeName = "REAL" },
        new() { Name = "EnableOut", Offset = 8, Size = 1, TypeName = "BOOL" },
        new() { Name = "Out", Offset = 12, Size = 4, TypeName = "REAL" },
    };

    /// <summary>SELECTED_SUMMER (SSUM): EnableIn + 8 × (In/Gain/Select) + Bias → EnableOut/Out.
    /// Gain1..Gain8 default to 1.0 at creation.</summary>
    public static IReadOnlyList<LayoutMember> SelectedSummerLayout()
    {
        var members = new List<LayoutMember>
        {
            new() { Name = "EnableIn", Offset = 0, Size = 1, TypeName = "BOOL" },
        };
        for (int n = 1; n <= 8; n++)
            members.Add(new LayoutMember { Name = $"Select{n}", Offset = n, Size = 1, TypeName = "BOOL" });
        for (int n = 1; n <= 8; n++)
        {
            members.Add(new LayoutMember { Name = $"In{n}", Offset = 12 + (n - 1) * 8, Size = 4, TypeName = "REAL" });
            members.Add(new LayoutMember { Name = $"Gain{n}", Offset = 16 + (n - 1) * 8, Size = 4, TypeName = "REAL" });
        }
        members.Add(new LayoutMember { Name = "Bias", Offset = 76, Size = 4, TypeName = "REAL" });
        members.Add(new LayoutMember { Name = "EnableOut", Offset = 80, Size = 1, TypeName = "BOOL" });
        members.Add(new LayoutMember { Name = "Out", Offset = 84, Size = 4, TypeName = "REAL" });
        return members;
    }

    /// <summary>RATE_LIMITER (RLIM): EnableIn/In/IncRate/DecRate/ByPass/TimingMode (+RTS members)
    /// → EnableOut/Out/Status. Period-mode timing uses the engine scan slice; oversample/real-time
    /// sampling modes fall back to period semantics (simplified — PENDING VERIFICATION).</summary>
    public static IReadOnlyList<LayoutMember> RateLimiterLayout() => new LayoutMember[]
    {
        new() { Name = "EnableIn", Offset = 0, Size = 1, TypeName = "BOOL" },
        new() { Name = "ByPass", Offset = 1, Size = 1, TypeName = "BOOL" },
        new() { Name = "In", Offset = 4, Size = 4, TypeName = "REAL" },
        new() { Name = "IncRate", Offset = 8, Size = 4, TypeName = "REAL" },
        new() { Name = "DecRate", Offset = 12, Size = 4, TypeName = "REAL" },
        new() { Name = "OversampleDT", Offset = 16, Size = 4, TypeName = "REAL" },
        new() { Name = "TimingMode", Offset = 20, Size = 4, TypeName = "DINT" },
        new() { Name = "RTSTime", Offset = 24, Size = 4, TypeName = "DINT" },
        new() { Name = "RTSTimeStamp", Offset = 28, Size = 4, TypeName = "DINT" },
        new() { Name = "EnableOut", Offset = 32, Size = 1, TypeName = "BOOL" },
        new() { Name = "Out", Offset = 36, Size = 4, TypeName = "REAL" },
        new() { Name = "Status", Offset = 40, Size = 4, TypeName = "DINT" },
        new() { Name = "InstructFault", Offset = 40, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 0 },
        new() { Name = "IncRateInv", Offset = 40, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 1 },
        new() { Name = "DecRateInv", Offset = 40, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 2 },
        new() { Name = "TimingModeInv", Offset = 40, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 27 },
        new() { Name = "RTSMissed", Offset = 40, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 28 },
        new() { Name = "RTSTimeInv", Offset = 40, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 29 },
        new() { Name = "RTSTimeStampInv", Offset = 40, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 30 },
        new() { Name = "DeltaTInv", Offset = 40, Size = 1, TypeName = "BOOL", IsBit = true, Bit = 31 },
    };

    // ---------- Update 47: function-block / move-logical structure layouts ----------
    // Member sets are official (help pages); byte offsets/sizes are the engine's compact
    // convention (BOOL bytes 0..3, DINTs 4-aligned) consistent with the other system structs.

    /// <summary>FLIP_FLOP_D (DFF) — official members: EnableIn/D/Clear/Clock inputs,
    /// EnableOut/Q/QNot outputs, plus the internal Clock(n-1) edge-memory bit the official
    /// description references ("if Clock is set and Clockn-1 is cleared").</summary>
    public static IReadOnlyList<LayoutMember> FlipFlopDLayout() => new LayoutMember[]
    {
        new() { Name = "EnableIn", Offset = 0, Size = 1, TypeName = "BOOL" },
        new() { Name = "D", Offset = 1, Size = 1, TypeName = "BOOL" },
        new() { Name = "Clear", Offset = 2, Size = 1, TypeName = "BOOL" },
        new() { Name = "Clock", Offset = 3, Size = 1, TypeName = "BOOL" },
        new() { Name = "EnableOut", Offset = 4, Size = 1, TypeName = "BOOL" },
        new() { Name = "Q", Offset = 5, Size = 1, TypeName = "BOOL" },
        new() { Name = "QNot", Offset = 6, Size = 1, TypeName = "BOOL" },
        new() { Name = "ClockPrev", Offset = 7, Size = 1, TypeName = "BOOL" },
    };

    /// <summary>FLIP_FLOP_JK (JKFF) — official members: EnableIn/Clear/Clock inputs,
    /// EnableOut/Q/QNot outputs, internal Clock(n-1) edge memory.</summary>
    public static IReadOnlyList<LayoutMember> FlipFlopJkLayout() => new LayoutMember[]
    {
        new() { Name = "EnableIn", Offset = 0, Size = 1, TypeName = "BOOL" },
        new() { Name = "Clear", Offset = 1, Size = 1, TypeName = "BOOL" },
        new() { Name = "Clock", Offset = 2, Size = 1, TypeName = "BOOL" },
        new() { Name = "EnableOut", Offset = 3, Size = 1, TypeName = "BOOL" },
        new() { Name = "Q", Offset = 4, Size = 1, TypeName = "BOOL" },
        new() { Name = "QNot", Offset = 5, Size = 1, TypeName = "BOOL" },
        new() { Name = "ClockPrev", Offset = 6, Size = 1, TypeName = "BOOL" },
    };

    /// <summary>SETD / RESD — official members: EnableIn/Set/Reset inputs, EnableOut/Out/OutNot
    /// outputs. The official tables list no Q-type complement beyond OutNot.</summary>
    public static IReadOnlyList<LayoutMember> SetDominantLayout() => new LayoutMember[]
    {
        new() { Name = "EnableIn", Offset = 0, Size = 1, TypeName = "BOOL" },
        new() { Name = "Set", Offset = 1, Size = 1, TypeName = "BOOL" },
        new() { Name = "Reset", Offset = 2, Size = 1, TypeName = "BOOL" },
        new() { Name = "EnableOut", Offset = 3, Size = 1, TypeName = "BOOL" },
        new() { Name = "Out", Offset = 4, Size = 1, TypeName = "BOOL" },
        new() { Name = "OutNot", Offset = 5, Size = 1, TypeName = "BOOL" },
    };

    public static IReadOnlyList<LayoutMember> ResetDominantLayout() => new LayoutMember[]
    {
        new() { Name = "EnableIn", Offset = 0, Size = 1, TypeName = "BOOL" },
        new() { Name = "Set", Offset = 1, Size = 1, TypeName = "BOOL" },
        new() { Name = "Reset", Offset = 2, Size = 1, TypeName = "BOOL" },
        new() { Name = "EnableOut", Offset = 3, Size = 1, TypeName = "BOOL" },
        new() { Name = "Out", Offset = 4, Size = 1, TypeName = "BOOL" },
        new() { Name = "OutNot", Offset = 5, Size = 1, TypeName = "BOOL" },
    };

    /// <summary>FBD_MASKED_MOVE (MVMT) — official members: EnableIn/Source/Mask/Target inputs,
    /// EnableOut/Dest output.</summary>
    public static IReadOnlyList<LayoutMember> MaskedMoveLayout() => new LayoutMember[]
    {
        new() { Name = "EnableIn", Offset = 0, Size = 1, TypeName = "BOOL" },
        new() { Name = "Source", Offset = 4, Size = 4, TypeName = "DINT" },
        new() { Name = "Mask", Offset = 8, Size = 4, TypeName = "DINT" },
        new() { Name = "Target", Offset = 12, Size = 4, TypeName = "DINT" },
        new() { Name = "EnableOut", Offset = 16, Size = 1, TypeName = "BOOL" },
        new() { Name = "Dest", Offset = 20, Size = 4, TypeName = "DINT" },
    };

    /// <summary>FBD_BIT_FIELD_DISTRIBUTE (BTDT) — official members: EnableIn/Source/SourceBit/
    /// Length/DestBit/Target inputs, EnableOut/Dest output.</summary>
    public static IReadOnlyList<LayoutMember> BitFieldDistributeLayout() => new LayoutMember[]
    {
        new() { Name = "EnableIn", Offset = 0, Size = 1, TypeName = "BOOL" },
        new() { Name = "Source", Offset = 4, Size = 4, TypeName = "DINT" },
        new() { Name = "SourceBit", Offset = 8, Size = 4, TypeName = "DINT" },
        new() { Name = "Length", Offset = 12, Size = 4, TypeName = "DINT" },
        new() { Name = "DestBit", Offset = 16, Size = 4, TypeName = "DINT" },
        new() { Name = "Target", Offset = 20, Size = 4, TypeName = "DINT" },
        new() { Name = "EnableOut", Offset = 24, Size = 1, TypeName = "BOOL" },
        new() { Name = "Dest", Offset = 28, Size = 4, TypeName = "DINT" },
    };

    // ---------- Update 48: filter instruction structures (LPF/HPF/NTCH/DERV/LDL2) ----------
    // Member names, types, valid ranges and Status bit numbers are official (help pages
    // filter-instructions\*). The recursion equations are image-only in the text capture, so the
    // engine ships a documented canonical interim algorithm (see ScanEngine.FilterOp) flagged
    // PENDING VERIFICATION. Offsets follow the engine's compact convention (BOOLs 0..3, REALs/
    // DINTs 4-aligned), matching the other system structs. Status is a DINT bitfield at the tail.

    private static LayoutMember StatusBit(string name, int offset, int bit) =>
        new() { Name = name, Offset = offset, Size = 1, TypeName = "BOOL", IsBit = true, Bit = bit };

    /// <summary>FILTER_LOW_PASS (LPF) — EnableIn/In/Initialize/WLag/Order/TimingMode/OversampleDT/
    /// RTSTime/RTSTimeStamp in; EnableOut/Out/DeltaT/Status out. Status: InstructFault.0,
    /// WLagInv.1, OrderInv.2, TimingModeInv.27, RTSMissed.28, RTSTimeInv.29, RTSTimeStampInv.30,
    /// DeltaTInv.31 (official).</summary>
    public static IReadOnlyList<LayoutMember> LowPassFilterLayout() => new LayoutMember[]
    {
        new() { Name = "EnableIn", Offset = 0, Size = 1, TypeName = "BOOL" },
        new() { Name = "In", Offset = 4, Size = 4, TypeName = "REAL" },
        new() { Name = "Initialize", Offset = 8, Size = 1, TypeName = "BOOL" },
        new() { Name = "WLag", Offset = 12, Size = 4, TypeName = "REAL" },
        new() { Name = "Order", Offset = 16, Size = 4, TypeName = "REAL" },
        new() { Name = "TimingMode", Offset = 20, Size = 4, TypeName = "DINT" },
        new() { Name = "OversampleDT", Offset = 24, Size = 4, TypeName = "REAL" },
        new() { Name = "RTSTime", Offset = 28, Size = 4, TypeName = "DINT" },
        new() { Name = "RTSTimeStamp", Offset = 32, Size = 4, TypeName = "DINT" },
        new() { Name = "EnableOut", Offset = 36, Size = 1, TypeName = "BOOL" },
        new() { Name = "Out", Offset = 40, Size = 4, TypeName = "REAL" },
        new() { Name = "DeltaT", Offset = 44, Size = 4, TypeName = "REAL" },
        new() { Name = "Status", Offset = 48, Size = 4, TypeName = "DINT" },
        StatusBit("InstructFault", 48, 0),
        StatusBit("WLagInv", 48, 1),
        StatusBit("OrderInv", 48, 2),
        StatusBit("TimingModeInv", 48, 27),
        StatusBit("RTSMissed", 48, 28),
        StatusBit("RTSTimeInv", 48, 29),
        StatusBit("RTSTimeStampInv", 48, 30),
        StatusBit("DeltaTInv", 48, 31),
    };

    /// <summary>FILTER_HIGH_PASS (HPF) — like LPF but WLead replaces WLag (no Initialize lag
    /// member difference beyond name). Status: InstructFault.0, WLeadInv.1, OrderInv.2, then the
    /// shared timing bits 27-31.</summary>
    public static IReadOnlyList<LayoutMember> HighPassFilterLayout() => new LayoutMember[]
    {
        new() { Name = "EnableIn", Offset = 0, Size = 1, TypeName = "BOOL" },
        new() { Name = "In", Offset = 4, Size = 4, TypeName = "REAL" },
        new() { Name = "Initialize", Offset = 8, Size = 1, TypeName = "BOOL" },
        new() { Name = "WLead", Offset = 12, Size = 4, TypeName = "REAL" },
        new() { Name = "Order", Offset = 16, Size = 4, TypeName = "REAL" },
        new() { Name = "TimingMode", Offset = 20, Size = 4, TypeName = "DINT" },
        new() { Name = "OversampleDT", Offset = 24, Size = 4, TypeName = "REAL" },
        new() { Name = "RTSTime", Offset = 28, Size = 4, TypeName = "DINT" },
        new() { Name = "RTSTimeStamp", Offset = 32, Size = 4, TypeName = "DINT" },
        new() { Name = "EnableOut", Offset = 36, Size = 1, TypeName = "BOOL" },
        new() { Name = "Out", Offset = 40, Size = 4, TypeName = "REAL" },
        new() { Name = "DeltaT", Offset = 44, Size = 4, TypeName = "REAL" },
        new() { Name = "Status", Offset = 48, Size = 4, TypeName = "DINT" },
        StatusBit("InstructFault", 48, 0),
        StatusBit("WLeadInv", 48, 1),
        StatusBit("OrderInv", 48, 2),
        StatusBit("TimingModeInv", 48, 27),
        StatusBit("RTSMissed", 48, 28),
        StatusBit("RTSTimeInv", 48, 29),
        StatusBit("RTSTimeStampInv", 48, 30),
        StatusBit("DeltaTInv", 48, 31),
    };

    /// <summary>FILTER_NOTCH (NTCH) — WNotch + QFactor (0.5..100.0, default 0.5) replace WLag;
    /// Order valid 2 or 4 (default 2). Status adds QFactorInv.2 / OrderInv.3.</summary>
    public static IReadOnlyList<LayoutMember> NotchFilterLayout() => new LayoutMember[]
    {
        new() { Name = "EnableIn", Offset = 0, Size = 1, TypeName = "BOOL" },
        new() { Name = "In", Offset = 4, Size = 4, TypeName = "REAL" },
        new() { Name = "Initialize", Offset = 8, Size = 1, TypeName = "BOOL" },
        new() { Name = "WNotch", Offset = 12, Size = 4, TypeName = "REAL" },
        new() { Name = "QFactor", Offset = 16, Size = 4, TypeName = "REAL" },
        new() { Name = "Order", Offset = 20, Size = 4, TypeName = "REAL" },
        new() { Name = "TimingMode", Offset = 24, Size = 4, TypeName = "DINT" },
        new() { Name = "OversampleDT", Offset = 28, Size = 4, TypeName = "REAL" },
        new() { Name = "RTSTime", Offset = 32, Size = 4, TypeName = "DINT" },
        new() { Name = "RTSTimeStamp", Offset = 36, Size = 4, TypeName = "DINT" },
        new() { Name = "EnableOut", Offset = 40, Size = 1, TypeName = "BOOL" },
        new() { Name = "Out", Offset = 44, Size = 4, TypeName = "REAL" },
        new() { Name = "DeltaT", Offset = 48, Size = 4, TypeName = "REAL" },
        new() { Name = "Status", Offset = 52, Size = 4, TypeName = "DINT" },
        StatusBit("InstructFault", 52, 0),
        StatusBit("WNotchInv", 52, 1),
        StatusBit("QFactorInv", 52, 2),
        StatusBit("OrderInv", 52, 3),
        StatusBit("TimingModeInv", 52, 27),
        StatusBit("RTSMissed", 52, 28),
        StatusBit("RTSTimeInv", 52, 29),
        StatusBit("RTSTimeStampInv", 52, 30),
        StatusBit("DeltaTInv", 52, 31),
    };

    /// <summary>DERIVATIVE (DERV) — Gain + ByPass replace the W*/Order members. Status: only the
    /// shared timing bits (InstructFault.0, TimingModeInv.27..DeltaTInv.31).</summary>
    public static IReadOnlyList<LayoutMember> DerivativeLayout() => new LayoutMember[]
    {
        new() { Name = "EnableIn", Offset = 0, Size = 1, TypeName = "BOOL" },
        new() { Name = "In", Offset = 4, Size = 4, TypeName = "REAL" },
        new() { Name = "Gain", Offset = 8, Size = 4, TypeName = "REAL" },
        new() { Name = "ByPass", Offset = 12, Size = 1, TypeName = "BOOL" },
        new() { Name = "TimingMode", Offset = 16, Size = 4, TypeName = "DINT" },
        new() { Name = "OversampleDT", Offset = 20, Size = 4, TypeName = "REAL" },
        new() { Name = "RTSTime", Offset = 24, Size = 4, TypeName = "DINT" },
        new() { Name = "RTSTimeStamp", Offset = 28, Size = 4, TypeName = "DINT" },
        new() { Name = "EnableOut", Offset = 32, Size = 1, TypeName = "BOOL" },
        new() { Name = "Out", Offset = 36, Size = 4, TypeName = "REAL" },
        new() { Name = "DeltaT", Offset = 40, Size = 4, TypeName = "REAL" },
        new() { Name = "Status", Offset = 44, Size = 4, TypeName = "DINT" },
        StatusBit("InstructFault", 44, 0),
        StatusBit("TimingModeInv", 44, 27),
        StatusBit("RTSMissed", 44, 28),
        StatusBit("RTSTimeInv", 44, 29),
        StatusBit("RTSTimeStampInv", 44, 30),
        StatusBit("DeltaTInv", 44, 31),
    };

    /// <summary>LEAD_LAG_SEC_ORDER (LDL2) — WLead + WLag + ZetaLead (0..4) + ZetaLag (0.05..4) +
    /// Order (1..2, default 2); no OversampleDT/RTSTime (only RTSTimeStamp). Status adds
    /// ZetaLeadInv.3 / ZetaLagInv.4 / OrderInv.5 / WLagRatioInv.6.</summary>
    public static IReadOnlyList<LayoutMember> LeadLagSecOrderLayout() => new LayoutMember[]
    {
        new() { Name = "EnableIn", Offset = 0, Size = 1, TypeName = "BOOL" },
        new() { Name = "In", Offset = 4, Size = 4, TypeName = "REAL" },
        new() { Name = "Initialize", Offset = 8, Size = 1, TypeName = "BOOL" },
        new() { Name = "WLead", Offset = 12, Size = 4, TypeName = "REAL" },
        new() { Name = "WLag", Offset = 16, Size = 4, TypeName = "REAL" },
        new() { Name = "ZetaLead", Offset = 20, Size = 4, TypeName = "REAL" },
        new() { Name = "ZetaLag", Offset = 24, Size = 4, TypeName = "REAL" },
        new() { Name = "Order", Offset = 28, Size = 4, TypeName = "REAL" },
        new() { Name = "TimingMode", Offset = 32, Size = 4, TypeName = "DINT" },
        new() { Name = "RTSTimeStamp", Offset = 36, Size = 4, TypeName = "DINT" },
        new() { Name = "EnableOut", Offset = 40, Size = 1, TypeName = "BOOL" },
        new() { Name = "Out", Offset = 44, Size = 4, TypeName = "REAL" },
        new() { Name = "DeltaT", Offset = 48, Size = 4, TypeName = "REAL" },
        new() { Name = "Status", Offset = 52, Size = 4, TypeName = "DINT" },
        StatusBit("InstructFault", 52, 0),
        StatusBit("WLeadInv", 52, 1),
        StatusBit("WLagInv", 52, 2),
        StatusBit("ZetaLeadInv", 52, 3),
        StatusBit("ZetaLagInv", 52, 4),
        StatusBit("OrderInv", 52, 5),
        StatusBit("WLagRatioInv", 52, 6),
        StatusBit("TimingModeInv", 52, 27),
        StatusBit("RTSMissed", 52, 28),
        StatusBit("RTSTimeInv", 52, 29),
        StatusBit("RTSTimeStampInv", 52, 30),
        StatusBit("DeltaTInv", 52, 31),
    };

    /// <summary>FBD_ONESHOT (OSFI/OSRI) — EnableIn/InputBit in; EnableOut/OutputBit out, plus an
    /// internal previous-input memory byte. Official: EnableIn default set; OutputBit set for one
    /// scan on the InputBit edge (falling for OSFI, rising for OSRI).</summary>
    public static IReadOnlyList<LayoutMember> FbdOneShotLayout() => new LayoutMember[]
    {
        new() { Name = "EnableIn", Offset = 0, Size = 1, TypeName = "BOOL" },
        new() { Name = "InputBit", Offset = 1, Size = 1, TypeName = "BOOL" },
        new() { Name = "EnableOut", Offset = 2, Size = 1, TypeName = "BOOL" },
        new() { Name = "OutputBit", Offset = 3, Size = 1, TypeName = "BOOL" },
        new() { Name = "PreviousInput", Offset = 4, Size = 1, TypeName = "BOOL" },
    };

    // ---------- forcing (Studio 5000 force/unforce over the scan) ----------

    /// <summary>True when <paramref name="inst"/> is currently forced. Forced tags return the frozen
    /// forced value on every read, while the scan keeps computing the underlying memory — so
    /// unforcing restores the logic-driven value (the Logix force semantic).</summary>
    public bool IsForced(TagInstance inst) => _forces.ContainsKey(inst);

    /// <summary>All currently forced instances.</summary>
    public IReadOnlyCollection<TagInstance> ForcedTags => _forces.Keys.ToList();

    /// <summary>Force a tag at its current value: reads are frozen at this snapshot until unforced.</summary>
    public void ForceCurrent(TagInstance inst) => _forces[inst] = (byte[])inst.Data.Clone();

    /// <summary>Force a tag to a typed literal (BOOL/DINT/INT/REAL/STRING/...). The value is applied
    /// to a snapshot of the tag's layout, so it stays frozen until unforced.</summary>
    public void ForceValue(TagInstance inst, string literal)
    {
        var forced = (byte[])inst.Data.Clone();
        var scratch = new TagInstance
        {
            Scope = inst.Scope,
            Name = inst.Name,
            DataTypeName = inst.DataTypeName,
            Dimensions = inst.Dimensions,
            Data = forced,
            SystemKind = inst.SystemKind,
        };
        ValueLoader.ApplyInitial(scratch, literal, this);
        _forces[inst] = forced;
    }

    /// <summary>Remove a force; the tag resumes returning its live (logic-computed) memory.</summary>
    public void Unforce(TagInstance inst) { _forces.TryRemove(inst, out _); }

    /// <summary>Remove all forces.</summary>
    public void UnforceAll() => _forces.Clear();

    /// <summary>The bytes reads should see: the frozen forced snapshot when forced, else live memory.
    /// Writes always target live memory so the scan keeps computing in the background.</summary>
    private byte[] EffectiveData(TagInstance inst) =>
        _forces.TryGetValue(inst, out var forced) ? forced : inst.Data;

    // ---------- typed access ----------

    public int GetDint(TagRef r) => BinaryPrimitives.ReadInt32LittleEndian(EffectiveData(r.Instance).AsSpan(r.Offset, 4));
    public void SetDint(TagRef r, int value) => BinaryPrimitives.WriteInt32LittleEndian(r.Instance.Data.AsSpan(r.Offset, 4), value);
    public short GetInt(TagRef r) => BinaryPrimitives.ReadInt16LittleEndian(EffectiveData(r.Instance).AsSpan(r.Offset, 2));
    public void SetInt(TagRef r, short value) => BinaryPrimitives.WriteInt16LittleEndian(r.Instance.Data.AsSpan(r.Offset, 2), value);
    public float GetReal(TagRef r) => BinaryPrimitives.ReadSingleLittleEndian(EffectiveData(r.Instance).AsSpan(r.Offset, 4));
    public void SetReal(TagRef r, float value) => BinaryPrimitives.WriteSingleLittleEndian(r.Instance.Data.AsSpan(r.Offset, 4), value);
    public double GetLreal(TagRef r) => BinaryPrimitives.ReadDoubleLittleEndian(EffectiveData(r.Instance).AsSpan(r.Offset, 8));
    public void SetLreal(TagRef r, double value) => BinaryPrimitives.WriteDoubleLittleEndian(r.Instance.Data.AsSpan(r.Offset, 8), value);
    public byte GetByte(TagRef r) => EffectiveData(r.Instance)[r.Offset];

    public bool GetBool(TagRef r)
    {
        var data = EffectiveData(r.Instance);
        // BitIndex may exceed 7 (e.g. PID .CTL bits 7..31): it counts bits from Offset's byte.
        return r.BitIndex >= 0 ? (data[r.Offset + (r.BitIndex >> 3)] & (1 << (r.BitIndex & 7))) != 0
                               : data[r.Offset] != 0;
    }

    public void SetBool(TagRef r, bool value)
    {
        if (r.BitIndex >= 0)
        {
            int byteOffset = r.Offset + (r.BitIndex >> 3);
            int mask = 1 << (r.BitIndex & 7);
            if (byteOffset < r.Instance.Data.Length)
            {
                if (value) r.Instance.Data[byteOffset] |= (byte)mask;
                else r.Instance.Data[byteOffset] &= (byte)~mask;
            }
        }
        else
        {
            r.Instance.Data[r.Offset] = value ? (byte)1 : (byte)0;
        }
    }

    /// <summary>Read a Logix STRING at the reference: returns (length, text).</summary>
    public (int Length, string Text) GetString(TagRef r)
    {
        var data = EffectiveData(r.Instance);
        int len = BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(r.Offset, 4));
        if (len < 0) len = 0;
        int dataArea = Math.Max(0, r.Size - 4);
        if (len > dataArea) len = dataArea;
        var bytes = data.AsSpan(r.Offset + 4, len).ToArray();
        return (len, Encoding.ASCII.GetString(bytes));
    }

    public void SetString(TagRef r, string value)
    {
        int dataArea = Math.Max(0, r.Size - 4);
        if (value.Length > dataArea) value = value[..dataArea];
        BinaryPrimitives.WriteInt32LittleEndian(r.Instance.Data.AsSpan(r.Offset, 4), value.Length);
        Array.Clear(r.Instance.Data, r.Offset + 4, dataArea);
        Encoding.ASCII.GetBytes(value, 0, value.Length, r.Instance.Data, r.Offset + 4);
    }

    // ---------- path resolution ----------

    /// <summary>
    /// Resolve a tag reference ("Tag", "Tag.Member", "Prog.Tag", "Timer.TT", "Arr[2]",
    /// "Arr[1,2]", "DintTag.5") to a concrete memory location. Invalid TagRef when not found.
    /// </summary>
    public TagRef Resolve(string reference, string? inProgram = null)
    {
        var path = Addressing.TagPath.Parse(reference);
        if (path.RootName.Length == 0) return default;

        TagInstance? inst;
        if (path.WasQualified) inst = Find(path.ProgramName, path.RootName);
        else if (!string.IsNullOrEmpty(inProgram)) inst = Find(inProgram, path.RootName) ?? FindByName(path.RootName);
        else inst = Find("", path.RootName) ?? FindByName(path.RootName);

        if (inst == null) return default;

        int offset = 0;
        int size = inst.Data.Length;
        string typeName = inst.DataTypeName;
        int bitIndex = -1;

        // Root-level array dimensions: flat index from leading Array segments.
        var segments = path.Segments;
        int segIdx = 0;

        // Consume leading array indices for the root tag's own dimensions.
        if (inst.Dimensions.Length > 0 && segIdx < segments.Count &&
            segments[segIdx].Kind == Addressing.TagPath.PathSegmentKind.Array)
        {
            int elemSize = (int)(inst.Data.Length / Math.Max(1, inst.ElementCountOf()));
            int flat = FlattenIndex(inst.Dimensions, segments[segIdx].Indices);
            if (flat < 0) return default;
            offset = flat * elemSize;
            size = elemSize;
            segIdx++;
        }

        for (; segIdx < segments.Count; segIdx++)
        {
            var seg = segments[segIdx];
            switch (seg.Kind)
            {
                case Addressing.TagPath.PathSegmentKind.Member:
                {
                    if (!_memberTables.TryGetValue(inst, out var table)) return default;
                    // Build the dotted key from here to the next non-member segment.
                    var key = new StringBuilder(seg.Name);
                    int look = segIdx + 1;
                    while (look < segments.Count && segments[look].Kind == Addressing.TagPath.PathSegmentKind.Member)
                    {
                        key.Append('.').Append(segments[look].Name);
                        look++;
                    }
                    if (!table.TryGetValue(key.ToString(), out var member)) return default;
                    offset += member.Offset;
                    size = member.Size;
                    typeName = member.TypeName;
                    if (member.IsBit) bitIndex = member.Bit; // status-bit members address a single bit
                    segIdx = look - 1;
                    break;
                }
                case Addressing.TagPath.PathSegmentKind.Array:
                {
                    // Array index within a member (UDT member arrays) or after a member chain.
                    int elemSize = ElementSizeOfMember(inst, offset, size);
                    if (elemSize <= 0) return default;
                    int flat = FlattenIndex(inst.Dimensions.Length > 0 ? inst.Dimensions : MemberDimensions(inst, seg.Indices.Length), seg.Indices);
                    if (flat < 0) return default;
                    offset += flat * elemSize;
                    size = elemSize;
                    break;
                }
                case Addressing.TagPath.PathSegmentKind.Bit:
                {
                    bitIndex = seg.Bit;
                    size = 1;
                    break;
                }
            }
        }

        if (offset < 0 || offset >= inst.Data.Length) return default;
        size = Math.Min(size, inst.Data.Length - offset);
        return new TagRef(inst, offset, size, typeName, bitIndex);
    }

    private static int ElementSizeOfMember(TagInstance inst, int offset, int size) => size;

    private static int[] MemberDimensions(TagInstance inst, int count) =>
        Enumerable.Repeat(1, Math.Max(1, count)).ToArray();

    private static int FlattenIndex(int[] dimensions, int[] indices)
    {
        if (dimensions.Length == 0) return indices.Length == 1 ? indices[0] : -1;
        int flat = 0;
        int multiplier = 1;
        for (int d = 0; d < indices.Length && d < dimensions.Length; d++)
        {
            if (indices[d] < 0 || indices[d] >= dimensions[d]) return -1;
            flat += indices[d] * multiplier;
            multiplier *= dimensions[d];
        }
        return flat;
    }
}

/// <summary>Extension: total element count of an instance from its dimensions.</summary>
public static class TagInstanceExtensions
{
    public static long ElementCountOf(this TagInstance inst)
    {
        long n = 1;
        foreach (var d in inst.Dimensions) n *= Math.Max(1, d);
        return n;
    }
}