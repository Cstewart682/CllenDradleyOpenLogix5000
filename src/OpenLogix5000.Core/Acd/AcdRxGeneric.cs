namespace OpenLogix5000.Core.Acd;

/// <summary>One extended attribute (id/value pair) from an RxGeneric record.</summary>
public readonly record struct AcdRxAttribute(uint Id, byte[] Value);

/// <summary>
/// Parser for the RxGeneric object body carried in Comps.Dat record payloads. Every project
/// object (controller, task, program, routine, tag, UDT, module, ...) uses this framing:
/// <code>
///   @0x00 parent_id u32            @0x04 unique_tag_identifier u32
///   @0x08 record_format_version u16  @0x0A cip_type u16  @0x0C comment_id u16
///   @0x0E main_record (60 bytes):
///        tag/UDT-relevant fields (offsets relative to the main record start):
///        @+0x0C dimension_1 u32  @+0x10 dimension_2 u32  @+0x14 dimension_3 u32
///        @+0x1C data_type u32 (object id of the data-type record)
///        @+0x20 radix u16  @+0x22 external_access u16  @+0x24 data_table_instance u32
///        @+0x34 cip_data_type u16
///   @0x4A len_record u32 (== payload length - 74)  @0x4E count_record u32
///   @0x52 (count_record - 1) × attribute records: attribute_id u32, len_value u32, value[len]
///   optionally a trailing "last attribute" record (value size = len_value - 4)
/// </code>
/// Verified against v34 project files (CuteLogix, ACDTests). Legacy (pre-v20) records use a
/// different framing and are reported as unparseable rather than misread.
/// </summary>
public sealed class AcdRxGeneric
{
    private readonly byte[] _payload;

    private AcdRxGeneric(uint parentId, uint uniqueTagIdentifier, ushort recordFormatVersion,
        ushort cipType, ushort commentId, byte[] mainRecord, IReadOnlyList<AcdRxAttribute> attributes,
        byte[] payload)
    {
        ParentId = parentId;
        UniqueTagIdentifier = uniqueTagIdentifier;
        RecordFormatVersion = recordFormatVersion;
        CipType = cipType;
        CommentId = commentId;
        MainRecord = mainRecord;
        Attributes = attributes;
        _payload = payload;
    }

    public uint ParentId { get; }
    public uint UniqueTagIdentifier { get; }
    public ushort RecordFormatVersion { get; }

    /// <summary>CIP type code. 0x68/0x6B = tag record with a full main record.</summary>
    public ushort CipType { get; }

    /// <summary>Comment key component; combined with CipType as (comment_id &lt;&lt; 16) | cip_type for Comments.Dat lookups.</summary>
    public ushort CommentId { get; }

    /// <summary>The 60-byte main record (absolute payload offset 0x0E).</summary>
    public byte[] MainRecord { get; }

    /// <summary>Extended attributes in stored order (count_record - 1 entries, plus any trailing record).</summary>
    public IReadOnlyList<AcdRxAttribute> Attributes { get; }

    // ---- main-record fields (offsets relative to payload start) ----

    /// <summary>Array dimension 1 (0 = none). Absolute payload offset 0x1A.</summary>
    public uint Dimension1 => ReadU32(0x1A);

    /// <summary>Array dimension 2 (0 = none). Absolute payload offset 0x1E.</summary>
    public uint Dimension2 => ReadU32(0x1E);

    /// <summary>Array dimension 3 (0 = none). Absolute payload offset 0x22.</summary>
    public uint Dimension3 => ReadU32(0x22);

    /// <summary>Object id of the referenced data-type record (0xFFFFFFFF = none). Absolute payload offset 0x2A.</summary>
    public uint DataTypeObjectId => ReadU32(0x2A);

    /// <summary>Display radix index (0 = type default). Absolute payload offset 0x2E.</summary>
    public ushort Radix => ReadU16(0x2E);

    /// <summary>External access enum (0 = Read/Write, 2 = Read Only, 3 = None). Absolute payload offset 0x30.</summary>
    public ushort ExternalAccessField => ReadU16(0x30);

    /// <summary>Data table instance handle. Absolute payload offset 0x32.</summary>
    public uint DataTableInstance => ReadU32(0x32);

    /// <summary>CIP data type code. Absolute payload offset 0x42.</summary>
    public ushort CipDataType => ReadU16(0x42);

    /// <summary>True when the record is a tag (cip_type 0x68 or 0x6B).</summary>
    public bool IsTagRecord => CipType is 0x68 or 0x6B;

    private uint ReadU32(int offset) =>
        offset + 4 <= _payload.Length ? BitConverter.ToUInt32(_payload, offset) : 0u;

    private ushort ReadU16(int offset) =>
        offset + 2 <= _payload.Length ? BitConverter.ToUInt16(_payload, offset) : (ushort)0;

    /// <summary>Look up an extended attribute by id.</summary>
    public bool TryGetAttribute(uint id, out byte[] value)
    {
        foreach (var a in Attributes)
        {
            if (a.Id == id) { value = a.Value; return true; }
        }
        value = Array.Empty<byte>();
        return false;
    }

    /// <summary>True when the payload carries the generated (v20+) RxGeneric framing.</summary>
    public static bool IsGeneratedLayout(byte[] payload)
        => payload.Length >= 82 && BitConverter.ToUInt32(payload, 0x4A) == (uint)(payload.Length - 74);

    /// <summary>
    /// Parse an RxGeneric payload; returns null when the framing is not the generated layout
    /// (legacy records, non-object bodies) or the payload is too small.
    /// </summary>
    public static AcdRxGeneric? TryParse(byte[] payload)
    {
        if (!IsGeneratedLayout(payload)) return null;

        uint parentId = BitConverter.ToUInt32(payload, 0x00);
        uint uniqueTagIdentifier = BitConverter.ToUInt32(payload, 0x04);
        ushort recordFormatVersion = BitConverter.ToUInt16(payload, 0x08);
        ushort cipType = BitConverter.ToUInt16(payload, 0x0A);
        ushort commentId = BitConverter.ToUInt16(payload, 0x0C);
        var mainRecord = new byte[60];
        Array.Copy(payload, 0x0E, mainRecord, 0, 60);
        uint countRecord = BitConverter.ToUInt32(payload, 0x4E);

        var attributes = new List<AcdRxAttribute>();
        int pos = 0x52;
        uint count = countRecord > 0 ? countRecord - 1 : 0;
        for (uint i = 0; i < count && pos + 8 <= payload.Length; i++)
        {
            uint id = BitConverter.ToUInt32(payload, pos);
            uint len = BitConverter.ToUInt32(payload, pos + 4);
            pos += 8;
            if (len > payload.Length - pos) len = (uint)(payload.Length - pos); // clamp truncated tail
            var value = new byte[len];
            Array.Copy(payload, pos, value, 0, (int)len);
            pos += (int)len;
            attributes.Add(new AcdRxAttribute(id, value));
        }

        // Trailing "last attribute" record (e.g. the controller CommPath 0x06A): the counted
        // attributes stop 4 bytes early; the tail carries one more id/len/value triple whose
        // value size is len_value - 4.
        if (pos + 8 <= payload.Length)
        {
            uint id = BitConverter.ToUInt32(payload, pos);
            uint len = BitConverter.ToUInt32(payload, pos + 4);
            if (id != 0 && len >= 4 && len - 4 <= payload.Length - pos - 8)
            {
                var value = new byte[len - 4];
                Array.Copy(payload, pos + 8, value, 0, (int)(len - 4));
                attributes.Add(new AcdRxAttribute(id, value));
            }
        }

        return new AcdRxGeneric(parentId, uniqueTagIdentifier, recordFormatVersion, cipType,
            commentId, mainRecord, attributes, payload);
    }
}