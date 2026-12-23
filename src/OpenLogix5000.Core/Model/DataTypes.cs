namespace OpenLogix5000.Core.Model;

/// <summary>
/// Logix 5000 base data types. CIP codes and element sizes follow the codes observed in
/// pylogix's hardware-proven CIPTypes table and libplctag's ab protocol layer
/// (see docs\PROTOCOL_NOTES.md for sources). Logix BOOL arrays are stored as DWORD elements
/// (libplctag: "what Logix makes a BOOL array of").
/// </summary>
public enum LogixDataType
{
    Unknown = 0,
    Bool,       // CIP 0xC1, 1 byte (bit semantics in rung context)
    SInt,       // CIP 0xC2
    Int,        // CIP 0xC3
    DInt,       // CIP 0xC4
    LInt,       // CIP 0xC5
    USInt,      // CIP 0xC6
    UInt,       // CIP 0xC7
    UDInt,      // CIP 0xC8
    LWord,      // CIP 0xC9
    Real,       // CIP 0xCA
    LReal,      // CIP 0xCB
    Dt,         // CIP 0xC0 (date/time, 8 bytes)
    Time,       // CIP 0xD7 (8 bytes) / Time32 0xD6 (4)
    String,     // Logix STRING: DINT length + data area (see StringBytes)
    Byte,       // CIP 0xD1
    Word,       // CIP 0xD2
    DWord,      // CIP 0xD3
    Struct,     // CIP 0xA0 (UDT instance; handle follows)
    // Micro800 / other-family codes kept so the comm layer can decode them without loss:
    OString,    // CIP 0xD0 (1-byte-count string, Micro800 SHORT_STRING family)
    ShortString,// CIP 0xDA
}

/// <summary>Static facts about the base data types.</summary>
public static class DataTypeInfo
{
    /// <summary>Element size in bytes for atomic types; 0 for Struct (variable).</summary>
    public static int ElementSize(LogixDataType t) => t switch
    {
        LogixDataType.Bool => 1,
        LogixDataType.SInt => 1,
        LogixDataType.Int => 2,
        LogixDataType.DInt => 4,
        LogixDataType.LInt => 8,
        LogixDataType.USInt => 1,
        LogixDataType.UInt => 2,
        LogixDataType.UDInt => 4,
        LogixDataType.LWord => 8,
        LogixDataType.Real => 4,
        LogixDataType.LReal => 8,
        LogixDataType.Dt => 8,
        LogixDataType.Time => 8,
        LogixDataType.String => 0, // computed: StringBytes
        LogixDataType.Byte => 1,
        LogixDataType.Word => 2,
        LogixDataType.DWord => 4,
        _ => 0,
    };

    public static byte CipCode(LogixDataType t) => t switch
    {
        LogixDataType.Bool => 0xC1,
        LogixDataType.SInt => 0xC2,
        LogixDataType.Int => 0xC3,
        LogixDataType.DInt => 0xC4,
        LogixDataType.LInt => 0xC5,
        LogixDataType.USInt => 0xC6,
        LogixDataType.UInt => 0xC7,
        LogixDataType.UDInt => 0xC8,
        LogixDataType.LWord => 0xC9,
        LogixDataType.Real => 0xCA,
        LogixDataType.LReal => 0xCB,
        LogixDataType.Dt => 0xC0,
        LogixDataType.Time => 0xD7,
        LogixDataType.String => 0xA0, // carries struct handle 0x0FCE
        LogixDataType.Byte => 0xD1,
        LogixDataType.Word => 0xD2,
        LogixDataType.DWord => 0xD3,
        LogixDataType.Struct => 0xA0,
        LogixDataType.OString => 0xD0,
        LogixDataType.ShortString => 0xDA,
        _ => 0x00,
    };

    /// <summary>
    /// On-wire size of a Logix STRING with the given declared capacity.
    /// Verified model (libplctag logix_tag_byte_order + pylogix make_standard_string):
    /// 4-byte DINT length word + a data area padded so the default (capacity 82) totals 88
    /// bytes; pylogix zero-fills the data area to 84 characters. Custom STRING[n]: 4 + n,
    /// rounded up to a multiple of 4 (86 -> 88 for the default, matching libplctag's
    /// str_total_length = 88 / str_max_capacity = 82).
    /// </summary>
    public static int StringBytes(int capacity)
    {
        if (capacity <= 0) capacity = DefaultStringCapacity;
        int raw = 4 + capacity;
        return (raw + 3) & ~3; // round up to 4
    }

    public const int DefaultStringCapacity = 82;
    public const int StringTotalBytes = 88;   // 4 + 84 (pylogix pads data to 84 chars)
    public const ushort StringStructHandle = 0x0FCE; // libplctag TAG_CIP_STRUCT_HANDLE_STRING / pylogix StringID

    /// <summary>Map a CIP type code to a Logix base type (for comm replies).</summary>
    public static LogixDataType FromCipCode(byte code) => code switch
    {
        0xC1 => LogixDataType.Bool,
        0xC2 => LogixDataType.SInt,
        0xC3 => LogixDataType.Int,
        0xC4 => LogixDataType.DInt,
        0xC5 => LogixDataType.LInt,
        0xC6 => LogixDataType.USInt,
        0xC7 => LogixDataType.UInt,
        0xC8 => LogixDataType.UDInt,
        0xC9 => LogixDataType.LWord,
        0xCA => LogixDataType.Real,
        0xCB => LogixDataType.LReal,
        0xC0 => LogixDataType.Dt,
        0xD7 => LogixDataType.Time,
        0xD6 => LogixDataType.Time, // TIME32 folded into Time
        0xD1 => LogixDataType.Byte,
        0xD2 => LogixDataType.Word,
        0xD3 => LogixDataType.DWord,
        0xD0 => LogixDataType.OString,
        0xDA => LogixDataType.ShortString,
        0xA0 => LogixDataType.Struct,
        _ => LogixDataType.Unknown,
    };

    /// <summary>Display names as Studio 5000 shows them.</summary>
    public static string DisplayName(LogixDataType t) => t switch
    {
        LogixDataType.Bool => "BOOL",
        LogixDataType.SInt => "SINT",
        LogixDataType.Int => "INT",
        LogixDataType.DInt => "DINT",
        LogixDataType.LInt => "LINT",
        LogixDataType.USInt => "USINT",
        LogixDataType.UInt => "UINT",
        LogixDataType.UDInt => "UDINT",
        LogixDataType.LWord => "LWORD",
        LogixDataType.Real => "REAL",
        LogixDataType.LReal => "LREAL",
        LogixDataType.Dt => "DT",
        LogixDataType.Time => "TIME",
        LogixDataType.String => "STRING",
        LogixDataType.Byte => "BYTE",
        LogixDataType.Word => "WORD",
        LogixDataType.DWord => "DWORD",
        LogixDataType.Struct => "STRUCT",
        LogixDataType.OString => "STRING",
        LogixDataType.ShortString => "SHORT_STRING",
        _ => "UNKNOWN",
    };

    public static bool TryParseName(string name, out LogixDataType type)
    {
        switch (name.Trim().ToUpperInvariant())
        {
            case "BOOL": type = LogixDataType.Bool; return true;
            case "SINT": type = LogixDataType.SInt; return true;
            case "INT": type = LogixDataType.Int; return true;
            case "DINT": type = LogixDataType.DInt; return true;
            case "LINT": type = LogixDataType.LInt; return true;
            case "USINT": type = LogixDataType.USInt; return true;
            case "UINT": type = LogixDataType.UInt; return true;
            case "UDINT": type = LogixDataType.UDInt; return true;
            case "LWORD": type = LogixDataType.LWord; return true;
            case "REAL": type = LogixDataType.Real; return true;
            case "LREAL": type = LogixDataType.LReal; return true;
            case "DT": type = LogixDataType.Dt; return true;
            case "TIME": type = LogixDataType.Time; return true;
            case "STRING": type = LogixDataType.String; return true;
            case "BYTE": type = LogixDataType.Byte; return true;
            case "WORD": type = LogixDataType.Word; return true;
            case "DWORD": type = LogixDataType.DWord; return true;
            default: type = LogixDataType.Unknown; return false;
        }
    }
}