namespace OpenLogix5000.Core.Acd;

/// <summary>One record from a .Dat database record stream.</summary>
public sealed class AcdDatRecord
{
    internal AcdDatRecord(ushort identifier, uint length, byte[] buffer)
    {
        Identifier = identifier;
        Length = length;
        Buffer = buffer;
    }

    /// <summary>Record identifier: 0xFAFA (component), 0xFDFD (pointer/alias variant), 0xFBBF (index block), 0xFEFE (region header).</summary>
    public ushort Identifier { get; }

    /// <summary>The u32 length field that precedes the record payload (includes the 6-byte record header).</summary>
    public uint Length { get; }

    /// <summary>Record payload after the identifier+length header.</summary>
    public byte[] Buffer { get; }
}

/// <summary>
/// Reader for the .Dat databases embedded in an .ACD (SbRegion.Dat, Comments.Dat, Nameless.Dat, ...).
/// These use the generic Logix database layout: a 24-byte header followed by a record stream of
/// <c>u16 identifier + u32 length + payload</c>. Comps.Dat instead uses the region-pointer layout
/// parsed by <see cref="AcdCompsFile"/>; both record streams share the same per-record framing.
/// </summary>
public sealed class AcdDatFile
{
    /// <summary>Component record (FAFA).</summary>
    public const ushort IdComponent = 0xFAFA;

    /// <summary>Pointer/alias record (FDFD).</summary>
    public const ushort IdPointer = 0xFDFD;

    /// <summary>Index/link block (FBBF) — B-tree style structure, not a component.</summary>
    public const ushort IdIndex = 0xFBBF;

    /// <summary>Region-header record (FEFE).</summary>
    public const ushort IdRegion = 0xFEFE;

    private AcdDatFile(uint formatType, uint fileLength, uint firstRecordPosition, uint numberRecordsFafa,
        IReadOnlyList<AcdDatRecord> records)
    {
        FormatType = formatType;
        FileLength = fileLength;
        FirstRecordPosition = firstRecordPosition;
        NumberRecordsFafa = numberRecordsFafa;
        Records = records;
    }

    /// <summary>Header u32 at offset 0 (database format tag).</summary>
    public uint FormatType { get; }

    /// <summary>Header u32 at offset 8 — declared total database length.</summary>
    public uint FileLength { get; }

    /// <summary>Header u32 at offset 12 — offset of the first record.</summary>
    public uint FirstRecordPosition { get; }

    /// <summary>Header u32 at offset 20 — declared component (FAFA) record count.</summary>
    public uint NumberRecordsFafa { get; }

    /// <summary>All records in stream order.</summary>
    public IReadOnlyList<AcdDatRecord> Records { get; }

    /// <summary>Parse a generic .Dat database (24-byte header + record stream).</summary>
    public static AcdDatFile Parse(byte[] data)
    {
        if (data.Length < 24) throw new InvalidDataException(".Dat file is truncated (header).");
        uint formatType = BitConverter.ToUInt32(data, 0);
        uint fileLength = BitConverter.ToUInt32(data, 8);
        uint firstRecordPosition = BitConverter.ToUInt32(data, 12);
        uint numberRecordsFafa = BitConverter.ToUInt32(data, 20);

        var records = new List<AcdDatRecord>();
        int pos = (int)firstRecordPosition;
        while (pos + 6 <= data.Length)
        {
            ushort identifier = BitConverter.ToUInt16(data, pos);
            uint length = BitConverter.ToUInt32(data, pos + 2);
            if (identifier is not (IdComponent or IdPointer or IdIndex or IdRegion)) break;

            if (identifier == IdRegion)
            {
                // Self-describing: u32 buffer length + 3×u32 + buffer.
                if (pos + 22 > data.Length) break;
                uint bufferLength = BitConverter.ToUInt32(data, pos + 6);
                if (pos + 22 + bufferLength > data.Length) break;
                var buffer = new byte[bufferLength];
                Array.Copy(data, pos + 22, buffer, 0, (int)bufferLength);
                records.Add(new AcdDatRecord(identifier, 22 + bufferLength, buffer));
                pos += (int)(22 + bufferLength);
                continue;
            }

            if (length < 6 || pos + length > data.Length) break;
            var payload = new byte[length - 6];
            Array.Copy(data, pos + 6, payload, 0, (int)(length - 6));
            records.Add(new AcdDatRecord(identifier, length, payload));
            pos += (int)length;
        }
        return new AcdDatFile(formatType, fileLength, firstRecordPosition, numberRecordsFafa, records);
    }
}