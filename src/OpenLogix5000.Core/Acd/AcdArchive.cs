using System.Text;

namespace OpenLogix5000.Core.Acd;

/// <summary>
/// One file inside an .ACD container. <see cref="Raw"/> holds the bytes exactly as stored
/// (gzip-deflated or plain), so a load/repack cycle is byte-identical; <see cref="Data"/>
/// lazily returns the decompressed content used for parsing.
/// </summary>
public sealed class AcdArchiveEntry
{
    internal AcdArchiveEntry(string name, byte[] raw)
    {
        Name = name;
        Raw = raw;
    }

    /// <summary>Embedded file name as stored in the container record table (e.g. "Comps.Dat").</summary>
    public string Name { get; }

    /// <summary>Stored bytes exactly as they appear in the container (gzip-compressed or raw).</summary>
    public byte[] Raw { get; }

    /// <summary>True when the stored payload carries the gzip magic (1F 8B).</summary>
    public bool IsGzip => Raw.Length > 2 && Raw[0] == 0x1F && Raw[1] == 0x8B;

    private byte[]? _data;

    /// <summary>Decompressed file content (gzip entries are inflated on first access).</summary>
    public byte[] Data => _data ??= IsGzip ? Gunzip(Raw) : Raw;

    internal static byte[] Gunzip(byte[] gzip)
    {
        using var input = new MemoryStream(gzip);
        using var gz = new System.IO.Compression.GZipStream(input, System.IO.Compression.CompressionMode.Decompress);
        using var output = new MemoryStream();
        gz.CopyTo(output);
        return output.ToArray();
    }
}

/// <summary>
/// A Rockwell "ACD" project container — the footer-based archive Studio 5000 saves projects as.
/// Layout (verified against v34 project files):
/// <code>
///   [file data blocks, packed sequentially from offset 0 — each block gzip-deflated or raw]
///   [file record table: 528 bytes per file]
///     [name: UTF-16LE, NUL-terminated, zero-padded to 520 bytes]
///     [length: u32_le — stored (compressed) size]
///     [offset: u32_le — absolute offset of the data block]
///   [footer: u32_le file count, u32_le unknown (observed 3671/3843 — preserve on write)]
/// </code>
/// The first two bytes of the file (0D 0A) are simply the head of the first embedded file
/// (Version.Log); the reader checks them as the format's magic number.
/// </summary>
public sealed class AcdArchive
{
    /// <summary>Record-table entry size: 520-byte name field + u32 length + u32 offset.</summary>
    public const int RecordSize = 528;

    private readonly List<AcdArchiveEntry> _entries = new();
    private readonly Dictionary<string, AcdArchiveEntry> _byName = new(StringComparer.OrdinalIgnoreCase);

    private AcdArchive(IReadOnlyList<AcdArchiveEntry> entries, uint footerUnknown)
    {
        foreach (var e in entries)
        {
            _entries.Add(e);
            _byName[e.Name] = e;
        }
        FooterUnknown = footerUnknown;
    }

    /// <summary>Container entries in stored order.</summary>
    public IReadOnlyList<AcdArchiveEntry> Entries => _entries;

    /// <summary>The u32 following the file count in the footer. Preserve the original value on write.</summary>
    public uint FooterUnknown { get; }

    /// <summary>Look up an entry by name (case-insensitive); null when absent.</summary>
    public AcdArchiveEntry? this[string name] => _byName.TryGetValue(name, out var e) ? e : null;

    /// <summary>Entry names in stored order.</summary>
    public IEnumerable<string> Names => _entries.Select(e => e.Name);

    /// <summary>Load a container from disk.</summary>
    public static AcdArchive Load(string path) => Load(File.ReadAllBytes(path));

    /// <summary>Parse container bytes (magic check + record table walk + gzip detection).</summary>
    public static AcdArchive Load(byte[] file)
    {
        if (file.Length < 8) throw new InvalidDataException("ACD file is truncated.");
        if (file[0] != 0x0D || file[1] != 0x0A)
            throw new InvalidDataException("Not an ACD file (missing 0D 0A magic — first embedded file is not Version.Log).");

        uint count = BitConverter.ToUInt32(file, file.Length - 8);
        uint footerUnknown = BitConverter.ToUInt32(file, file.Length - 4);
        long tablePos = file.Length - (long)count * RecordSize - 8;
        if (count == 0 || tablePos < 0)
            throw new InvalidDataException($"ACD record table does not fit (count={count}, size={file.Length}).");

        var entries = new List<AcdArchiveEntry>((int)count);
        long p = tablePos;
        for (uint i = 0; i < count; i++)
        {
            // Name: UTF-16LE code units until a NUL code unit, zero-padded to 520 bytes.
            var nameBytes = new List<byte>();
            while (true)
            {
                if (p + 1 >= file.Length) throw new InvalidDataException("ACD record table runs past EOF.");
                if (file[p] == 0 && file[p + 1] == 0) { p += 2; break; }
                nameBytes.Add(file[p]);
                nameBytes.Add(file[p + 1]);
                p += 2;
            }
            string name = Encoding.Unicode.GetString(nameBytes.ToArray());
            p += 520 - nameBytes.Count - 2; // skip zero padding
            if (p + 8 > file.Length) throw new InvalidDataException("ACD record entry runs past EOF.");
            uint length = BitConverter.ToUInt32(file, (int)p);
            uint offset = BitConverter.ToUInt32(file, (int)p + 4);
            p += 8;

            if ((long)offset + length > file.Length)
                throw new InvalidDataException($"ACD entry '{name}' points past EOF (off={offset}, len={length}).");
            var raw = new byte[length];
            Array.Copy(file, offset, raw, 0, length);
            entries.Add(new AcdArchiveEntry(name, raw));
        }
        return new AcdArchive(entries, footerUnknown);
    }

    /// <summary>
    /// Pack entries into container bytes. Each entry's raw bytes are stored verbatim (already
    /// compressed or not); <paramref name="footerUnknown"/> is written into the footer second slot.
    /// </summary>
    public static byte[] Build(IReadOnlyList<(string Name, byte[] Raw)> entries, uint footerUnknown)
    {
        var output = new List<byte>();
        var records = new List<(string Name, uint Length, uint Offset)>(entries.Count);
        foreach (var (name, raw) in entries)
        {
            records.Add((name, (uint)raw.Length, (uint)output.Count));
            output.AddRange(raw);
        }
        foreach (var (name, length, offset) in records)
        {
            var nameBytes = Encoding.Unicode.GetBytes(name);
            var record = new byte[RecordSize];
            Array.Copy(nameBytes, record, Math.Min(nameBytes.Length, 518));
            // record[518..520) stays zero — the NUL terminator + padding.
            BitConverter.GetBytes(length).CopyTo(record, 520);
            BitConverter.GetBytes(offset).CopyTo(record, 524);
            output.AddRange(record);
        }
        var footer = new byte[8];
        BitConverter.GetBytes((uint)records.Count).CopyTo(footer, 0);
        BitConverter.GetBytes(footerUnknown).CopyTo(footer, 4);
        output.AddRange(footer);
        return output.ToArray();
    }

    /// <summary>Repack the archive byte-identically (stored bytes preserved verbatim).</summary>
    public byte[] ToBytes() => Build(_entries.Select(e => (e.Name, e.Raw)).ToList(), FooterUnknown);

    /// <summary>Write the archive to disk (byte-identical repack).</summary>
    public void Save(string path) => File.WriteAllBytes(path, ToBytes());

    /// <summary>
    /// Produce a copy with one entry replaced. <paramref name="gzip"/> chooses the storage
    /// encoding for the new payload (true = deflate, false = raw); null keeps the original's choice.
    /// </summary>
    public AcdArchive WithEntry(string name, byte[] raw, bool? gzip = null)
    {
        var original = this[name];
        bool useGzip = gzip ?? original?.IsGzip ?? false;
        byte[] stored = raw;
        if (useGzip && !(raw.Length > 2 && raw[0] == 0x1F && raw[1] == 0x8B))
        {
            using var ms = new MemoryStream();
            using (var gz = new System.IO.Compression.GZipStream(ms, System.IO.Compression.CompressionLevel.Optimal, true))
                gz.Write(raw, 0, raw.Length);
            stored = ms.ToArray();
        }
        var entries = _entries.Select(e =>
            string.Equals(e.Name, name, StringComparison.OrdinalIgnoreCase)
                ? (e.Name, stored)
                : (e.Name, e.Raw)).ToList();
        if (original == null) entries.Add((name, stored));
        return new AcdArchive(entries.Select(t => new AcdArchiveEntry(t.Item1, t.Item2)).ToList(), FooterUnknown);
    }
}