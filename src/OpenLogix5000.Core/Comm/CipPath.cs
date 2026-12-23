using System.Text;

namespace OpenLogix5000.Core.Comm;

/// <summary>One segment of a decoded CIP logical path (or a tag path being encoded).</summary>
public sealed class CipPathSegment
{
    public const string Member = "Member";
    public const string Array = "Array";
    public const string Bit = "Bit";

    public string Kind { get; init; } = Member;
    public string Name { get; init; } = "";
    public int[] Indices { get; init; } = System.Array.Empty<int>();
    public int BitNumber { get; init; }
}

/// <summary>A tag reference split into program scope + root + segments ("Prog:Root.M[1].B3").</summary>
public sealed class CipTagPath
{
    public string ProgramName { get; set; } = "";
    public string RootName { get; set; } = "";
    public List<CipPathSegment> Segments { get; } = new();

    /// <summary>Bit index if the path ends in a bit selector (.N), else -1.</summary>
    public int BitIndex => Segments.Count > 0 && Segments[^1].Kind == CipPathSegment.Bit ? Segments[^1].BitNumber : -1;

    public override string ToString() => CipPathCodec.FormatPath(this);
}

/// <summary>
/// CIP logical-path codec.
///
/// Encoding rules (pylogix _build_ioi + libplctag encode_segment_path):
///   symbolic segment  = 0x91, length byte, name bytes, one 0x00 pad byte when the length is odd
///   8-bit  data value = 0x28 + u8
///   16-bit data value = 0x29 + u16 LE
///   32-bit data value = 0x2A + u32 LE
///   class  8/16 bit   = 0x20/0x21 (+ u8 / u16 LE)
///   instance 8/16 bit = 0x24/0x25 (+ u8 / u16 LE; a 16-bit instance occupies 3 bytes and is
///                        padded with one 0x00 so the path stays word-aligned — this is exactly
///                        the libplctag tag-listing path 20 6B 25 00 00 00)
/// Bit selectors (.B3 / .5) are NOT encoded into the IOI: the whole word is read and the bit is
/// extracted client-side (writes use Masked Edit). Program scope is a leading symbolic segment;
/// tag-LIST targeting uses the "PROGRAM:name" symbolic form (libplctag eip_cip.c).
/// </summary>
public static class CipPathCodec
{
    public static CipTagPath Parse(string path)
    {
        var result = new CipTagPath();
        if (string.IsNullOrWhiteSpace(path)) return result;

        var text = path.Trim();
        string program = "";
        int colon = text.IndexOf(':');
        if (colon > 0)
        {
            program = text[..colon];
            text = text[(colon + 1)..];
        }

        // Split on dots that are outside [..] brackets.
        var parts = SplitTopLevel(text);
        if (parts.Count == 0) return result;

        result.ProgramName = program;

        // The root part may itself carry indices ("Arr[2]", "Arr[1,2]").
        var rootPart = parts[0];
        int rootOpen = rootPart.IndexOf('[');
        result.RootName = rootOpen >= 0 ? rootPart[..rootOpen] : rootPart;
        AppendBracketedIndices(result.Segments, rootPart, rootOpen);

        for (int i = 1; i < parts.Count; i++)
        {
            var part = parts[i];
            bool isLast = i == parts.Count - 1;

            // Trailing bare number = bit selector ("Word.5", "Arr[2].3"); Logix member names
            // never start with a digit, so this is unambiguous.
            if (isLast && part.Length > 0 && part.All(char.IsDigit) && int.TryParse(part, out var bit) && bit is >= 0 and <= 31)
            {
                result.Segments.Add(new CipPathSegment { Kind = CipPathSegment.Bit, BitNumber = bit });
                continue;
            }

            int open = part.IndexOf('[');
            string name = open >= 0 ? part[..open] : part;
            if (name.Length > 0)
                result.Segments.Add(new CipPathSegment { Kind = CipPathSegment.Member, Name = name });

            AppendBracketedIndices(result.Segments, part, open);
        }
        return result;
    }

    /// <summary>Encode a tag path into CIP IOI bytes (program symbolic included when present).</summary>
    public static byte[] BuildIoi(CipTagPath path)
    {
        var ms = new MemoryStream();
        if (!string.IsNullOrEmpty(path.ProgramName)) WriteSymbolic(ms, path.ProgramName);
        WriteSymbolic(ms, path.RootName);
        foreach (var seg in path.Segments)
        {
            switch (seg.Kind)
            {
                case CipPathSegment.Member:
                    WriteSymbolic(ms, seg.Name);
                    break;
                case CipPathSegment.Array:
                    foreach (var idx in seg.Indices) WriteIndex(ms, idx);
                    break;
                case CipPathSegment.Bit:
                    // Not encoded — handled client-side / via masked edit.
                    break;
            }
        }
        return ms.ToArray();
    }

    /// <summary>
    /// Decode IOI bytes into a tag path. The first symbolic becomes <see cref="CipTagPath.RootName"/>
    /// and every later step (symbolic -> Member, data value -> Array) lands in order in
    /// <see cref="CipTagPath.Segments"/>; <see cref="CipTagPath.ProgramName"/> is left empty because
    /// the wire alone cannot distinguish "program + tag" from "controller tag + member" — the server
    /// resolves the root in controller scope first and re-scopes (first symbolic = program) only when
    /// the root is unknown, exactly like a real controller's symbol object.
    /// </summary>
    public static CipTagPath ParseIoi(byte[] ioi)
    {
        var path = new CipTagPath();
        int pos = 0;
        bool first = true;

        while (pos < ioi.Length)
        {
            byte seg = ioi[pos];
            switch (seg)
            {
                case CipConstants.SegSymbolic:
                {
                    pos++;
                    if (pos >= ioi.Length) throw new FormatException("truncated symbolic segment");
                    int len = ioi[pos++];
                    if (pos + len > ioi.Length) throw new FormatException("truncated symbolic name");
                    var name = Encoding.ASCII.GetString(ioi, pos, len);
                    pos += len;
                    if (len % 2 != 0) pos++; // pad byte
                    if (first) { path.RootName = name; first = false; }
                    else path.Segments.Add(new CipPathSegment { Kind = CipPathSegment.Member, Name = name });
                    break;
                }
                case CipConstants.SegClass8:
                    pos += 2; // class segments only appear in tag-list paths; skip
                    break;
                case CipConstants.SegClass16:
                    pos += 3;
                    break;
                case CipConstants.SegInstance8:
                    pos += 2;
                    break;
                case CipConstants.SegInstance16:
                    pos += 4; // 0x25 + u16 + pad
                    break;
                case CipConstants.SegData8:
                {
                    if (pos + 1 >= ioi.Length) throw new FormatException("truncated 8-bit index");
                    path.Segments.Add(new CipPathSegment { Kind = CipPathSegment.Array, Indices = new[] { (int)ioi[pos + 1] } });
                    pos += 2;
                    break;
                }
                case CipConstants.SegData16:
                {
                    if (pos + 2 >= ioi.Length) throw new FormatException("truncated 16-bit index");
                    path.Segments.Add(new CipPathSegment { Kind = CipPathSegment.Array, Indices = new[] { (int)BitConverter.ToUInt16(ioi, pos + 1) } });
                    pos += 3;
                    break;
                }
                case CipConstants.SegData32:
                {
                    if (pos + 4 >= ioi.Length) throw new FormatException("truncated 32-bit index");
                    path.Segments.Add(new CipPathSegment { Kind = CipPathSegment.Array, Indices = new[] { BitConverter.ToInt32(ioi, pos + 1) } });
                    pos += 5;
                    break;
                }
                default:
                    throw new FormatException($"unsupported path segment 0x{seg:X2}");
            }
        }
        return path;
    }

    /// <summary>
    /// Tag-listing logical path: controller scope = class 0x6B instance 0 (20 6B 25 00 00 00);
    /// program scope = symbolic "PROGRAM:name" + the same class/instance (libplctag eip_cip.c).
    /// </summary>
    public static byte[] BuildTagListIoi(string? programName)
    {
        var ms = new MemoryStream();
        if (!string.IsNullOrEmpty(programName)) WriteSymbolic(ms, "PROGRAM:" + programName);
        ms.WriteByte(CipConstants.SegClass8);
        ms.WriteByte(CipConstants.ClsTagSymbol);
        ms.WriteByte(CipConstants.SegInstance16);
        ms.WriteByte(0x00);
        ms.WriteByte(0x00);
        ms.WriteByte(0x00); // word-align pad (libplctag: "25 00 00 00")
        return ms.ToArray();
    }

    /// <summary>Reconstruct the dot-path string used by TagMemory.Resolve ("Root.Member[Idx]").</summary>
    public static string FormatPath(CipTagPath path)
    {
        var sb = new StringBuilder();
        if (!string.IsNullOrEmpty(path.ProgramName)) sb.Append(path.ProgramName).Append(':');
        sb.Append(path.RootName);
        foreach (var seg in path.Segments)
        {
            switch (seg.Kind)
            {
                case CipPathSegment.Member:
                    sb.Append('.').Append(seg.Name);
                    break;
                case CipPathSegment.Array:
                    sb.Append('[').Append(string.Join(',', seg.Indices)).Append(']');
                    break;
                case CipPathSegment.Bit:
                    sb.Append('.').Append(seg.BitNumber);
                    break;
            }
        }
        return sb.ToString();
    }

    private static void WriteSymbolic(MemoryStream ms, string name)
    {
        var bytes = Encoding.ASCII.GetBytes(name);
        ms.WriteByte(CipConstants.SegSymbolic);
        ms.WriteByte((byte)bytes.Length);
        ms.Write(bytes, 0, bytes.Length);
        if (bytes.Length % 2 != 0) ms.WriteByte(0x00);
    }

    private static void WriteIndex(MemoryStream ms, int index)
    {
        if (index <= byte.MaxValue && index >= 0)
        {
            ms.WriteByte(CipConstants.SegData8);
            ms.WriteByte((byte)index);
        }
        else if (index <= ushort.MaxValue)
        {
            ms.WriteByte(CipConstants.SegData16);
            ms.Write(BitConverter.GetBytes((ushort)index));
        }
        else
        {
            ms.WriteByte(CipConstants.SegData32);
            ms.Write(BitConverter.GetBytes(index));
        }
    }

    private static void AppendBracketedIndices(List<CipPathSegment> segments, string part, int open)
    {
        while (open >= 0)
        {
            int close = part.IndexOf(']', open);
            if (close < 0) throw new FormatException($"unterminated '[' in path segment '{part}'");
            var idxText = part[(open + 1)..close];
            var indices = idxText.Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(s => int.TryParse(s.Trim(), out var v) ? v : throw new FormatException($"bad index '{s}' in '{part}'"))
                .ToArray();
            segments.Add(new CipPathSegment { Kind = CipPathSegment.Array, Indices = indices });
            open = part.IndexOf('[', close);
        }
    }

    private static List<string> SplitTopLevel(string text)
    {
        var parts = new List<string>();
        int depth = 0;
        int start = 0;
        for (int i = 0; i < text.Length; i++)
        {
            switch (text[i])
            {
                case '[': depth++; break;
                case ']': depth--; break;
                case '.':
                    if (depth == 0)
                    {
                        parts.Add(text[start..i]);
                        start = i + 1;
                    }
                    break;
            }
        }
        parts.Add(text[start..]);
        return parts;
    }
}