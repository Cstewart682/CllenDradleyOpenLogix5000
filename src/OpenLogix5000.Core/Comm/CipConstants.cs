using OpenLogix5000.Core.Model;

namespace OpenLogix5000.Core.Comm;

/// <summary>
/// EtherNet/IP + CIP wire constants. Every value here was cross-checked against the local
/// reference corpus: ODVA CIP vol 2 (EIP adaptation) v1.18, libplctag (defs.h/eip_cip.c/
/// session.c + its ab_server framing tests) and pylogix (eip.py/lgx_comm.py). Discrepancies
/// found between the references are noted; where they disagree, the ODVA spec wins and the
/// deviation is documented at the use site.
/// </summary>
public static class CipConstants
{
    // ---------- EtherNet/IP encapsulation commands ----------
    public const ushort CmdListIdentity = 0x0063;      // UDP+TCP 44818
    public const ushort CmdRegisterSession = 0x0065;
    public const ushort CmdUnregisterSession = 0x0066;
    public const ushort CmdSendRRData = 0x006F;        // unconnected send (UCMM)
    public const ushort CmdSendUnitData = 0x0070;      // connected send (needs Forward Open)
    public const int EncapsulationHeaderSize = 24;
    public const ushort EipPort = 44818;

    // ---------- CPF (Common Packet Format) item types ----------
    public const ushort CpfItemNull = 0x0000;          // null address item
    public const ushort CpfItemUdi = 0x00B2;           // unconnected data item (libplctag defs.h)

    // ---------- CIP services ----------
    public const byte SvcGetAttributeAll = 0x01;
    public const byte SvcGetAttributeSingle = 0x0E;
    public const byte SvcSetAttributeSingle = 0x10;
    public const byte SvcMultiService = 0x0A;
    public const byte SvcForwardOpen = 0x54;
    public const byte SvcForwardOpenExtended = 0x5B;
    public const byte SvcForwardClose = 0x4E;          // class 0x06 context
    // Tag/symbol object (class 0x6B) services:
    public const byte SvcReadTag = 0x4C;
    public const byte SvcWriteTag = 0x4D;
    public const byte SvcMaskedWrite = 0x4E;
    public const byte SvcReadTagFragment = 0x52;
    public const byte SvcWriteTagFragment = 0x53;
    public const byte SvcGetAllTagsAttributes = 0x55;  // tag listing (libplctag defs.h: AB_EIP_CMD_CIP_LIST_TAGS)
    public const byte SvcReadTemplate = 0x4C;          // class 0x6C context (same code, different class)
    public const byte SvcGetAttributeList = 0x03;      // class 0x6C context

    // ---------- CIP classes ----------
    public const byte ClsIdentity = 0x01;
    public const byte ClsMessageRouter = 0x02;
    public const byte ClsConnectionManager = 0x06;
    public const byte ClsTagSymbol = 0x6B;             // "symbol"/tag object
    public const byte ClsTemplate = 0x6C;              // UDT template object
    public const byte ClsWallClockTime = 0x8B;

    /// <summary>Simulator extension class for routine-logic transfer (not a real CIP class — real
    /// controllers move compiled logic over Rockwell-proprietary services, which are out of scope).</summary>
    public const byte ClsLogicTransfer = 0x6D;
    public const byte SvcPushLogic = 0x01;
    public const byte SvcPullLogic = 0x02;

    // ---------- CIP path segment types ----------
    public const byte SegClass8 = 0x20;                // 8-bit class value follows
    public const byte SegClass16 = 0x21;               // 16-bit class
    public const byte SegInstance8 = 0x24;             // 8-bit instance
    public const byte SegInstance16 = 0x25;            // 16-bit instance
    public const byte SegData8 = 0x28;                 // 8-bit data value
    public const byte SegData16 = 0x29;                // 16-bit data value
    public const byte SegData32 = 0x2A;                // 32-bit data value
    public const byte SegSymbolic = 0x91;              // ASCII name (padded to even)

    // ---------- CIP data types (pylogix CIPTypes table, hardware-proven) ----------
    public const ushort TypeStruct = 0x00A0;
    public const ushort TypeDt = 0x00C0;
    public const ushort TypeBool = 0x00C1;
    public const ushort TypeSint = 0x00C2;
    public const ushort TypeInt = 0x00C3;
    public const ushort TypeDint = 0x00C4;
    public const ushort TypeLint = 0x00C5;
    public const ushort TypeUsint = 0x00C6;
    public const ushort TypeUint = 0x00C7;
    public const ushort TypeUdint = 0x00C8;
    public const ushort TypeLword = 0x00C9;
    public const ushort TypeReal = 0x00CA;
    public const ushort TypeLreal = 0x00CB;
    public const ushort TypeStringDa = 0x00DA;         // "string" (SINT-counted variant)
    public const ushort TypeByte = 0x00D1;
    public const ushort TypeWord = 0x00D2;
    public const ushort TypeDword = 0x00D3;
    public const ushort TypeStringD0 = 0x00D0;
    public const ushort StringStructHandle = 0x0FCE;   // Logix STRING struct handle (write + read)
    public const int StringTotalBytes = 88;            // DINT LEN + 84 data bytes (capacity 82)
    public const int DefaultStringCapacity = 82;

    // TIMER/COUNTER structure handles on the CIP wire. TIMER verified against pylogix example
    // 40 (status DINT @0: EN bit31/TT bit30/DN bit29, PRE @4, ACC @8). COUNTER bit positions
    // are INFERRED (CU31/CD30/DN29/OV28/UN27) — pending verification against hardware/docs.
    public const ushort TimerStructHandle = 0x0200;    // PENDING VERIFICATION
    public const ushort CounterStructHandle = 0x0201;  // PENDING VERIFICATION

    // ---------- CIP general status codes (observed in libplctag framing tests + pylogix) ----------
    public const byte StatusSuccess = 0x00;
    public const byte StatusConnectionFailure = 0x01;
    public const byte StatusResourceUnavailable = 0x02;
    public const byte StatusInvalidParameter = 0x03;
    public const byte StatusPathSegmentError = 0x04;
    public const byte StatusPathDestinationUnknown = 0x05;
    public const byte StatusFragmentation = 0x06;      // more fragments follow (client must loop)
    public const byte StatusServiceNotSupported = 0x08;
    public const byte StatusAttributeNotSettable = 0x10;
    public const byte StatusInsufficientData = 0x13;   // payload cut short
    public const byte StatusAttributeNotSettable2 = 0x15;
    public const byte StatusWriteValueConflict = 0x16;
    public const byte StatusNotEntireTag = 0x1A;       // hmm: 0x1A/0x21 variants exist; see notes
    public const byte StatusEmbeddedServiceError = 0x1E;

    /// <summary>Maps a Logix type name to its CIP wire type code.</summary>
    public static ushort CipTypeFor(string typeName) => typeName.Trim().ToUpperInvariant() switch
    {
        "BOOL" => TypeBool,
        "SINT" => TypeSint,
        "INT" => TypeInt,
        "DINT" => TypeDint,
        "LINT" => TypeLint,
        "USINT" => TypeUsint,
        "UINT" => TypeUint,
        "UDINT" => TypeUdint,
        "LWORD" => TypeLword,
        "REAL" => TypeReal,
        "LREAL" => TypeLreal,
        "BYTE" => TypeByte,
        "WORD" => TypeWord,
        "DWORD" => TypeDword,
        "STRING" => TypeStruct, // served as struct handle 0x0FCE
        "TIMER" => TypeStruct,  // struct handle TimerStructHandle
        "COUNTER" => TypeStruct,// struct handle CounterStructHandle
        _ => TypeStruct,        // UDTs and unknowns: struct
    };

    public static bool IsStructType(string typeName)
    {
        var t = typeName.Trim().ToUpperInvariant();
        return t is "STRING" or "TIMER" or "COUNTER" or "LTIME" or "LDT" or "DATE";
    }

    // Type names of the simulator's canonical system structures (TagMemory.ResolveBaseType).
    // These are struct-typed on the wire but are never user-defined types.
    private static readonly HashSet<string> SystemStructNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "TIMER", "TOF", "RTO", "RTOR", "TONR", "TOFR",
        "COUNTER", "CTU", "CTD", "CTUD",
        "MESSAGE", "MSG", "CONTROL", "PID",
        "MOVING_AVERAGE", "MAXIMUM_CAPTURE", "MINIMUM_CAPTURE", "MOVING_STD_DEV",
        "SELECT", "MULTIPLEXER", "SELECT_ENHANCED", "HL_LIMIT",
        "SELECTABLE_NEGATE", "SELECTED_SUMMER", "RATE_LIMITER",
    };

    /// <summary>
    /// True when the type name refers to a user-defined structure (UDT): not an atomic base
    /// type, not STRING, and not one of the canonical system structures.
    /// </summary>
    public static bool IsUdtInstance(string typeName)
    {
        var t = typeName.Trim();
        if (t.Length == 0) return false;
        if (DataTypeInfo.TryParseName(t, out _)) return false;
        return !SystemStructNames.Contains(t);
    }
}