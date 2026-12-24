using System.Text;

namespace OpenLogix5000.Core.Acd;

/// <summary>
/// One component record from Comps.Dat — the object-graph node table of a Logix project
/// (controller, task, program, routine, tag, data type, module, collection folder, ...).
/// </summary>
public sealed class AcdComponentRecord
{
    internal AcdComponentRecord(ushort identifier, uint objectId, uint parentId, ushort seqNumber,
        ushort recordType, string name, byte[] payload, int headerSize)
    {
        Identifier = identifier;
        ObjectId = objectId;
        ParentId = parentId;
        SeqNumber = seqNumber;
        RecordType = recordType;
        Name = name;
        Payload = payload;
        HeaderSize = headerSize;
    }

    /// <summary>0xFAFA (component) or 0xFDFD (pointer variant).</summary>
    public ushort Identifier { get; }

    /// <summary>Object id — the graph key other records reference (parent, data type, routine, ...).</summary>
    public uint ObjectId { get; }

    /// <summary>Parent object id (0 = top level).</summary>
    public uint ParentId { get; }

    /// <summary>Sequence number within the parent (ordering hint, e.g. UDT member order).</summary>
    public ushort SeqNumber { get; }

    /// <summary>Record type. 0x100 = leaf object (program/routine/tag/...); 0x0 = collection/folder.</summary>
    public ushort RecordType { get; }

    /// <summary>Object name (UTF-16LE, NUL-terminated 124-byte field in the record header).</summary>
    public string Name { get; }

    /// <summary>
    /// Object payload (the RxGeneric-style body parsed by <see cref="AcdRxGeneric"/>):
    /// FAFA records store it at record offset 0x94, FDFD records at 0x9B.
    /// </summary>
    public byte[] Payload { get; }

    /// <summary>Header size consumed before the payload (148 for FAFA, 155 for FDFD).</summary>
    public int HeaderSize { get; }

    /// <summary>True for leaf objects (record type 0x100).</summary>
    public bool IsLeaf => RecordType == 0x100;
}

/// <summary>
/// Parser for Comps.Dat — the component database of an .ACD project file. Unlike the generic
/// .Dat layout, Comps.Dat carries a region-pointer header:
/// <code>
///   [8-byte magic][total_length u32][region_pointer_offset u32][unknown u32]
///   [num_records u32][num_records_table2 u32]   (header ends at offset 28)
///   ... padding ...
///   region header @ region_pointer_offset:  FE FE magic, length, 2×unknown,
///                                            pointer_metadata_region, pointer_records_region
///   ... padding ...
///   record header @ pointer_records_region:   FE FE magic, record_header_length, 2×unknown,
///                                            record_format (512 = component DB, 132 = xfer DB)
///   records @ pointer_records_region + record_header_length
/// </code>
/// Each record is <c>u16 identifier + u32 length + payload</c>; FAFA payloads carry a
/// 148-byte component header (record_length u32, seq u16 @0x08, type u16 @0x0A,
/// object_id u32 @0x10, parent_id u32 @0x14, name UTF-16LE @0x18) followed by the object body.
/// FBBF blocks (B-tree index structures) are counted but not decoded.
/// </summary>
public sealed class AcdCompsFile
{
    private AcdCompsFile(uint totalLength, uint numRecords, uint numRecordsTable2,
        int recordHeaderLength, int recordFormat, IReadOnlyList<AcdComponentRecord> records)
    {
        TotalLength = totalLength;
        NumRecords = numRecords;
        NumRecordsTable2 = numRecordsTable2;
        RecordHeaderLength = recordHeaderLength;
        RecordFormat = recordFormat;
        Records = records;
        ByObjectId = BuildDedup(records);
        Children = BuildChildren(records);
    }

    /// <summary>Header u32 at offset 8 — declared database length.</summary>
    public uint TotalLength { get; }

    /// <summary>Header u32 at offset 20 — declared component record count.</summary>
    public uint NumRecords { get; }

    /// <summary>Header u32 at offset 24 — count of second-table records (both are iterated).</summary>
    public uint NumRecordsTable2 { get; }

    /// <summary>Record-header length field (54 in v34 files) — records start header_len past the record header.</summary>
    public int RecordHeaderLength { get; }

    /// <summary>Record format: 512 = component database (132 = cross-reference, unsupported).</summary>
    public int RecordFormat { get; }

    /// <summary>All decoded FAFA/FDFD records in stream order.</summary>
    public IReadOnlyList<AcdComponentRecord> Records { get; }

    /// <summary>
    /// Object id → record, deduplicated the way Studio's own reader behaves: tombstones
    /// (0xFFFFFFFF), zero-length records and duplicate ids collapse to the record with the
    /// largest payload.
    /// </summary>
    public IReadOnlyDictionary<uint, AcdComponentRecord> ByObjectId { get; }

    private readonly Dictionary<uint, List<AcdComponentRecord>> Children;

    /// <summary>Children of an object (deduplicated set), ordered by seq number then object id.</summary>
    public IReadOnlyList<AcdComponentRecord> ChildrenOf(uint parentId)
        => Children.TryGetValue(parentId, out var list) ? list : Array.Empty<AcdComponentRecord>();

    /// <summary>Resolve an object id to its name; null when unknown.</summary>
    public string? NameOf(uint objectId)
        => ByObjectId.TryGetValue(objectId, out var r) ? r.Name : null;

    /// <summary>Find the single collection folder with the given name directly under a parent.</summary>
    public AcdComponentRecord? FindCollection(uint parentId, string name)
        => ChildrenOf(parentId).FirstOrDefault(c =>
            c.RecordType != 0x100 && string.Equals(c.Name, name, StringComparison.Ordinal));

    /// <summary>
    /// The root controller record: top-level (parent 0) leaf object. Real projects have exactly
    /// one; redundancy-stripped samples may have none (callers fall back to QuickInfo.XML).
    /// </summary>
    public AcdComponentRecord? FindController()
        => Records.FirstOrDefault(r => r.ParentId == 0 && r.IsLeaf);

    /// <summary>Parse Comps.Dat bytes.</summary>
    public static AcdCompsFile Parse(byte[] data)
    {
        if (data.Length < 28) throw new InvalidDataException("Comps.Dat is truncated (header).");
        uint totalLength = BitConverter.ToUInt32(data, 8);
        uint regionPointerOffset = BitConverter.ToUInt32(data, 12);
        uint numRecords = BitConverter.ToUInt32(data, 20);
        uint numRecordsTable2 = BitConverter.ToUInt32(data, 24);

        if (regionPointerOffset + 22 > data.Length)
            throw new InvalidDataException("Comps.Dat region pointer is out of range.");
        int regionPos = (int)regionPointerOffset;
        if (data[regionPos] != 0xFE || data[regionPos + 1] != 0xFE)
            throw new InvalidDataException("Comps.Dat region header magic missing (FE FE).");
        int recordsRegion = BitConverter.ToInt32(data, regionPos + 18);
        if (recordsRegion <= 0 || recordsRegion + 18 > data.Length)
            throw new InvalidDataException("Comps.Dat records-region pointer is out of range.");
        if (data[recordsRegion] != 0xFE || data[recordsRegion + 1] != 0xFE)
            throw new InvalidDataException("Comps.Dat record header magic missing (FE FE).");
        int recordHeaderLength = BitConverter.ToInt32(data, recordsRegion + 2);
        int recordFormat = BitConverter.ToInt32(data, recordsRegion + 14);
        if (recordFormat != 512)
            throw new InvalidDataException($"Comps.Dat record format {recordFormat} unsupported (512 = component DB).");

        int pos = recordsRegion + recordHeaderLength;
        long expected = (long)numRecords + numRecordsTable2;
        var records = new List<AcdComponentRecord>((int)Math.Min(expected, 1 << 20));
        long seen = 0;
        while (pos + 6 <= data.Length && seen < expected)
        {
            ushort identifier = BitConverter.ToUInt16(data, pos);
            uint length = BitConverter.ToUInt32(data, pos + 2);
            seen++;
            if (length >= 6 && identifier is AcdDatFile.IdComponent or AcdDatFile.IdPointer)
            {
                var record = TryParseRecord(data, pos, identifier, length);
                if (record != null) records.Add(record);
            }
            pos += (int)length;
        }
        return new AcdCompsFile(totalLength, numRecords, numRecordsTable2, recordHeaderLength, recordFormat, records);
    }

    private static AcdComponentRecord? TryParseRecord(byte[] data, int pos, ushort identifier, uint length)
    {
        int body = pos + 6;                       // start of the record payload (after id+len)
        int available = (int)length - 6;          // bytes of record payload in the stream
        int headerSize, seqOffset;
        if (identifier == AcdDatFile.IdComponent)
        {
            // FAFA: record_length u32 @0, then the 144-byte header, then the object body.
            // Normally record_length + 6 == length; legacy files can carry a 4-byte trailer,
            // so accept record_length <= available and clip the payload to the declared size.
            uint recordLength = BitConverter.ToUInt32(data, body);
            if (recordLength < 148 || recordLength > (uint)available) return null;
            headerSize = 148;
            seqOffset = 8;
        }
        else
        {
            // FDFD: 155-byte header (no record_length prefix), body follows.
            headerSize = 155;
            seqOffset = 4;
            if (available < headerSize) return null;
        }
        if (available < headerSize) return null;

        ushort seqNumber = BitConverter.ToUInt16(data, body + seqOffset);
        ushort recordType = BitConverter.ToUInt16(data, body + 0x0A);
        uint objectId = BitConverter.ToUInt32(data, body + 0x10);
        uint parentId = BitConverter.ToUInt32(data, body + 0x14);
        string name = ReadUtf16Z(data, body + 0x18, 124);

        // Clip to the record's own declared length when present (legacy 4-byte trailers).
        int payloadEnd = available;
        if (identifier == AcdDatFile.IdComponent)
            payloadEnd = (int)Math.Min(BitConverter.ToUInt32(data, body), (uint)available);
        int payloadLength = payloadEnd - headerSize;
        var payload = new byte[Math.Max(payloadLength, 0)];
        if (payloadLength > 0) Array.Copy(data, body + headerSize, payload, 0, payloadLength);
        return new AcdComponentRecord(identifier, objectId, parentId, seqNumber, recordType, name, payload, headerSize);
    }

    private static string ReadUtf16Z(byte[] data, int start, int maxBytes)
    {
        var sb = new StringBuilder();
        for (int i = 0; i + 1 < maxBytes; i += 2)
        {
            char c = (char)(data[start + i] | (data[start + i + 1] << 8));
            if (c == 0) break;
            sb.Append(c);
        }
        return sb.ToString();
    }

    private static Dictionary<uint, AcdComponentRecord> BuildDedup(IReadOnlyList<AcdComponentRecord> records)
    {
        var map = new Dictionary<uint, AcdComponentRecord>(records.Count);
        foreach (var r in records)
        {
            if (r.ObjectId == 0 || r.ObjectId == 0xFFFFFFFF) continue;   // tombstones
            if (r.Payload.Length == 0 && r.RecordType != 0) continue;    // empty stubs
            if (!map.TryGetValue(r.ObjectId, out var existing) || r.Payload.Length > existing.Payload.Length)
                map[r.ObjectId] = r;
        }
        return map;
    }

    private static Dictionary<uint, List<AcdComponentRecord>> BuildChildren(IReadOnlyList<AcdComponentRecord> records)
    {
        var map = new Dictionary<uint, List<AcdComponentRecord>>();
        var dedup = BuildDedup(records);
        foreach (var r in dedup.Values)
        {
            if (!map.TryGetValue(r.ParentId, out var list))
            {
                list = new List<AcdComponentRecord>();
                map[r.ParentId] = list;
            }
            list.Add(r);
        }
        foreach (var list in map.Values)
            list.Sort((a, b) => a.SeqNumber != b.SeqNumber ? a.SeqNumber.CompareTo(b.SeqNumber)
                                                       : a.ObjectId.CompareTo(b.ObjectId));
        return map;
    }
}