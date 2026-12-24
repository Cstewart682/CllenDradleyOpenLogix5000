namespace OpenLogix5000.Core.Model;

/// <summary>
/// A user-defined data type (Studio 5000's "User-Defined" folder / STRUCT).
/// Members reference base types or other UDTs by name, with optional array dimensions.
/// </summary>
public sealed class UserDataType
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public List<UdtMember> Members { get; } = new();

    /// <summary>Studio: family = base type family for the UDT (used by some comm paths as the template handle).</summary>
    public string? Family { get; set; }

    /// <summary>
    /// Total size in bytes. For UDTs referencing only fixed-size members this is computed;
    /// when a member is a variable-size STRING the size depends on declared capacity —
    /// computed here with the declared capacities stored on the members.
    /// </summary>
    public int ComputeSize(Func<string, UserDataType?>? resolver = null)
        => ComputeSize(resolver, new HashSet<string>(StringComparer.OrdinalIgnoreCase));

    private int ComputeSize(Func<string, UserDataType?>? resolver, HashSet<string> visiting)
    {
        // Cycle guard: if this type is already on the computation stack, report 0 rather than recurse.
        if (!visiting.Add(Name)) return 0;
        int total = 0;
        foreach (var m in Members)
        {
            int elemSize = ElementSizeOf(m, resolver, visiting);
            int count = m.Dimensions.Length == 0 ? 1 : m.Dimensions.Aggregate(1, (a, b) => a * b);
            total += elemSize * count;
        }
        visiting.Remove(Name);
        // Logix structs pad to a 4-byte boundary (observed: libplctag STRING total 88 = 86+2 pad).
        return (total + 3) & ~3;
    }

    private static int ElementSizeOf(UdtMember m, Func<string, UserDataType?>? resolver, HashSet<string> visiting)
    {
        if (DataTypeInfo.TryParseName(m.DataTypeName, out var baseType))
        {
            if (baseType == LogixDataType.String)
                return DataTypeInfo.StringBytes(m.StringCapacity);
            return DataTypeInfo.ElementSize(baseType);
        }
        // UDT member: resolve through the caller-supplied type graph. The shared `visiting` set is
        // threaded through every level so cyclic type references terminate (the cycle resolves to 0).
        if (resolver == null) return 0;
        var udt = resolver(m.DataTypeName);
        return udt?.ComputeSize(resolver, visiting) ?? 0;
    }

    /// <summary>Resolve member offsets (4-byte padded, Logix struct layout).</summary>
    public List<(UdtMember Member, int Offset)> ComputeLayout(Func<string, UserDataType?>? resolver = null)
    {
        var layout = new List<(UdtMember, int)>();
        int offset = 0;
        foreach (var m in Members)
        {
            layout.Add((m, offset));
            int elemSize = ElementSizeOf(m, resolver, new HashSet<string>(StringComparer.OrdinalIgnoreCase));
            int count = m.Dimensions.Length == 0 ? 1 : m.Dimensions.Aggregate(1, (a, b) => a * b);
            offset += elemSize * count;
            // pad each member start to 4? Logix pads the struct; members keep natural alignment.
            // Keep natural offsets; round the struct total at the end (ComputeSize).
        }
        return layout;
    }

    public UserDataType Clone()
    {
        var t = new UserDataType { Name = Name, Description = Description, Family = Family };
        foreach (var m in Members) t.Members.Add(m.Clone());
        return t;
    }
}

/// <summary>One member of a UDT.</summary>
public sealed class UdtMember
{
    public string Name { get; set; } = "";
    public string DataTypeName { get; set; } = "DINT";
    public int[] Dimensions { get; set; } = Array.Empty<int>();
    public string Description { get; set; } = "";

    /// <summary>Declared capacity when DataTypeName is STRING (0 = default 82).</summary>
    public int StringCapacity { get; set; }

    /// <summary>Studio "Hidden" member (L5X Member@Hidden). Hidden members back BIT views.</summary>
    public bool Hidden { get; set; }

    /// <summary>When DataTypeName is BIT: name of the backing member this bit views (L5X Member@Target).</summary>
    public string? BitTarget { get; set; }

    /// <summary>When DataTypeName is BIT: bit index within the backing member (L5X Member@BitNumber).</summary>
    public int? BitNumber { get; set; }

    public UdtMember Clone()
    {
        var m = new UdtMember
        {
            Name = Name,
            DataTypeName = DataTypeName,
            Dimensions = (int[])Dimensions.Clone(),
            Description = Description,
            StringCapacity = StringCapacity,
            Hidden = Hidden,
            BitTarget = BitTarget,
            BitNumber = BitNumber,
        };
        return m;
    }
}

/// <summary>An Add-On Instruction (Studio 5000's AOI): parameters, local tags, internal logic.</summary>
public sealed class AddOnInstruction
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public int RevisionMajor { get; set; } = 1;
    public int RevisionMinor { get; set; } = 0;
    public bool Protected { get; set; }

    public List<AoiParameter> Parameters { get; } = new();
    public TagCollection LocalTags { get; } = new();   // tags in the AOI's internal logic
    public TagCollection InputTags { get; } = new();   // Studio: "Input" tag folder
    public TagCollection OutputTags { get; } = new();  // Studio: "Output" tag folder

    /// <summary>Internal routine(s) implementing the instruction (usually one ladder routine).</summary>
    public RoutineCollection Routines { get; } = new();

    public AddOnInstruction Clone()
    {
        var a = new AddOnInstruction
        {
            Name = Name,
            Description = Description,
            RevisionMajor = RevisionMajor,
            RevisionMinor = RevisionMinor,
            Protected = Protected,
        };
        foreach (var p in Parameters) a.Parameters.Add(p.Clone());
        foreach (var t in LocalTags) a.LocalTags.Add(t.Clone());
        foreach (var t in InputTags) a.InputTags.Add(t.Clone());
        foreach (var t in OutputTags) a.OutputTags.Add(t.Clone());
        foreach (var r in Routines) a.Routines.Add(r.Clone());
        return a;
    }
}

/// <summary>AOI parameter: direction, data type, optional dimension, default value.</summary>
public sealed class AoiParameter
{
    public string Name { get; set; } = "";
    public AoiParameterDirection Direction { get; set; } = AoiParameterDirection.Input;
    public string DataTypeName { get; set; } = "DINT";
    public int[] Dimensions { get; set; } = Array.Empty<int>();
    public string DefaultValue { get; set; } = "";
    public string Description { get; set; } = "";

    public AoiParameter Clone()
    {
        var p = new AoiParameter
        {
            Name = Name,
            Direction = Direction,
            DataTypeName = DataTypeName,
            Dimensions = (int[])Dimensions.Clone(),
            DefaultValue = DefaultValue,
            Description = Description,
        };
        return p;
    }
}

public enum AoiParameterDirection
{
    Input,
    Output,
    InOut,
    Local, // private (Studio: "private" parameters are LocalTags in newer model; kept for L5X fidelity)
}