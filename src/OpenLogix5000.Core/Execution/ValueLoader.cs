using System.Globalization;
using System.Text;
using OpenLogix5000.Core.Model;

namespace OpenLogix5000.Core.Execution;

/// <summary>Typed operand/value carrier used by the scan engine.</summary>
public readonly struct OperandValue
{
    public OperandValueKind Kind { get; init; }
    public bool Bool { get; init; }
    public long Int { get; init; }
    public double Real { get; init; }
    public string? Str { get; init; }

    public static readonly OperandValue None = new() { Kind = OperandValueKind.None };

    public bool IsNumeric => Kind is OperandValueKind.Bool or OperandValueKind.Int or OperandValueKind.Real;
}

public enum OperandValueKind
{
    None,
    Bool,
    Int,
    Real,
    String,
    Struct,
}

/// <summary>
/// Parses Studio 5000 / L5K initial-value literals and applies them to TagMemory instances:
/// decimals (with 16#/8#/2# radix prefixes and _ grouping), reals (fixed/scientific),
/// 'strings' with $HH escapes, [a,b,c] arrays, [m0,m1,...] structure initializers.
/// </summary>
public static class ValueLoader
{
    public static void ApplyInitial(TagInstance inst, string literal, TagMemory memory)
    {
        var text = literal.Trim();
        if (text.Length == 0) return;

        if (text.StartsWith('['))
            ApplyAggregate(inst, text, memory);
        else
            ApplyScalar(inst, 0, text, memory, out _);
    }

    private static void ApplyAggregate(TagInstance inst, string text, TagMemory memory)
    {
        // Split top-level comma list inside [ ... ] — strip exactly one bracket level so
        // nested groups ("[[10,1],[20,0]]") survive intact.
        var inner = text.Length >= 2 ? text[1..^1] : text;
        var items = SplitTopLevel(inner);

        // TIMER/COUNTER arrays: flat positional [pre0,acc0,pre1,acc1,...] over 12-byte elements.
        var baseName = inst.DataTypeName.Trim().ToUpperInvariant();
        if ((baseName == "TIMER" || baseName == "COUNTER") && inst.Dimensions.Length > 0)
        {
            int off = 0;
            for (int i = 0; i + 1 < items.Count && off + 12 <= inst.Data.Length; i += 2, off += 12)
            {
                int pre = (int)ParseInteger(items[i]);
                int acc = (int)ParseInteger(items[i + 1]);
                for (int b = 0; b < 4; b++) inst.Data[off + b] = (byte)((pre >> (8 * b)) & 0xFF);
                for (int b = 0; b < 4; b++) inst.Data[off + 4 + b] = (byte)((acc >> (8 * b)) & 0xFF);
            }
            return;
        }

        var layout = memory.GetLayout(inst);
        if (layout.Count > 0)
        {
            // UDT array: nested positional initializers, one group of members per element.
            if (inst.Dimensions.Length > 0)
            {
                int elemCount = inst.Dimensions.Aggregate(1, (a, b) => a * b);
                int stride = elemCount > 0 ? inst.Data.Length / elemCount : 0;
                for (int e = 0; e < elemCount && e < items.Count; e++)
                {
                    var gtext = items[e].Trim();
                    var ginner = gtext.Length >= 2 ? gtext[1..^1] : gtext;
                    var gitems = SplitTopLevel(ginner);
                    for (int j = 0; j < layout.Count && j < gitems.Count; j++)
                        ApplyMemberValue(inst, layout[j], gitems[j], e * stride);
                }
                return;
            }
            // Structure initializer: positional walk of the resolved member layout.
            // KNOWN LIMITATION: for UDTs with nested structs, the layout lists nested leaves
            // before the nested struct itself, so positional init of nested aggregates is not
            // yet supported (flat UDTs work). Flagged in State.md.
            int i = 0;
            foreach (var m in layout)
            {
                if (i >= items.Count) break;
                ApplyMemberValue(inst, m, items[i].Trim());
                i++;
            }
            return;
        }

        int offset = 0;
        foreach (var item in items)
        {
            offset = ApplyScalarAt(inst, offset, item.Trim(), memory);
        }
    }

    /// <summary>Apply one aggregate item to a resolved layout member (mirrors ApplyScalarAt).
    /// <paramref name="elemBase"/> shifts member offsets for UDT array elements.</summary>
    private static void ApplyMemberValue(TagInstance inst, LayoutMember m, string text, int elemBase = 0)
    {
        if (string.IsNullOrWhiteSpace(text)) return;

        int off = m.Offset + elemBase;
        if (m.IsBit)
        {
            if (ParseBool(text)) inst.Data[off] |= (byte)(1 << m.Bit);
            else inst.Data[off] &= (byte)~(1 << m.Bit);
            return;
        }

        if (!DataTypeInfo.TryParseName(m.TypeName, out var baseType)) return; // nested structs: see limitation above
        switch (baseType)
        {
            case LogixDataType.Bool:
                inst.Data[off] = ParseBool(text) ? (byte)1 : (byte)0;
                break;
            case LogixDataType.SInt:
            case LogixDataType.USInt:
            case LogixDataType.Byte:
                inst.Data[off] = (byte)ParseInteger(text);
                break;
            case LogixDataType.Int:
            case LogixDataType.Word:
                WriteInt16(inst.Data, off, (short)ParseInteger(text));
                break;
            case LogixDataType.DInt:
            case LogixDataType.UDInt:
            case LogixDataType.DWord:
                WriteInt32(inst.Data, off, (int)ParseInteger(text));
                break;
            case LogixDataType.LInt:
            case LogixDataType.LWord:
                WriteInt64(inst.Data, off, ParseInteger(text));
                break;
            case LogixDataType.Real:
                WriteSingle(inst.Data, off, (float)ParseReal(text));
                break;
            case LogixDataType.LReal:
                WriteDouble(inst.Data, off, ParseReal(text));
                break;
            case LogixDataType.String:
                ApplyStringAt(inst.Data, off, text);
                break;
        }
    }

    /// <summary>Apply one scalar at the given byte offset; returns the new offset.</summary>
    private static int ApplyScalarAt(TagInstance inst, int offset, string text, TagMemory memory)
    {
        if (string.IsNullOrWhiteSpace(text)) return offset;

        if (DataTypeInfo.TryParseName(inst.DataTypeName, out var baseType))
        {
            switch (baseType)
            {
                case LogixDataType.Bool:
                    inst.Data[offset] = ParseBool(text) ? (byte)1 : (byte)0;
                    return offset + 1;
                case LogixDataType.SInt:
                case LogixDataType.USInt:
                case LogixDataType.Byte:
                    inst.Data[offset] = (byte)ParseInteger(text);
                    return offset + 1;
                case LogixDataType.Int:
                case LogixDataType.Word:
                    WriteInt16(inst.Data, offset, (short)ParseInteger(text));
                    return offset + 2;
                case LogixDataType.DInt:
                case LogixDataType.UDInt:
                case LogixDataType.DWord:
                    WriteInt32(inst.Data, offset, (int)ParseInteger(text));
                    return offset + 4;
                case LogixDataType.LInt:
                case LogixDataType.LWord:
                    WriteInt64(inst.Data, offset, ParseInteger(text));
                    return offset + 8;
                case LogixDataType.Real:
                    WriteSingle(inst.Data, offset, (float)ParseReal(text));
                    return offset + 4;
                case LogixDataType.LReal:
                    WriteDouble(inst.Data, offset, ParseReal(text));
                    return offset + 8;
                case LogixDataType.String:
                    ApplyStringAt(inst.Data, offset, text);
                    return DataTypeInfo.StringTotalBytes;
            }
        }

        // System structures: TIMER/COUNTER initializers are positional (PRE, ACC, ...)
        if (inst.SystemKind == SystemStructKind.Timer || inst.SystemKind == SystemStructKind.Counter)
        {
            var layout = inst.SystemKind == SystemStructKind.Timer ? TagMemory.TimerLayout() : TagMemory.CounterLayout();
            foreach (var m in layout)
            {
                if (offset + m.Size > inst.Data.Length) break;
                // status bits come from trailing 0/1 items; keep simple: only PRE/ACC accepted here
                if (m.Name is "PRE" or "ACC")
                {
                    WriteInt32(inst.Data, offset, (int)ParseInteger(text));
                    offset += 4;
                }
                else break;
            }
            return offset;
        }

        // Unknown: skip
        return offset + 4;
    }

    private static int ApplyScalar(TagInstance inst, int offset, string text, TagMemory memory, out int newOffset)
    {
        newOffset = ApplyScalarAt(inst, offset, text, memory);
        return newOffset;
    }

    public static bool ParseBool(string text)
    {
        text = text.Trim();
        if (text is "1" or "true" or "True" or "TRUE") return true;
        if (text is "0" or "false" or "False" or "FALSE") return false;
        return ParseInteger(text) != 0;
    }

    public static long ParseInteger(string text)
    {
        text = text.Trim();
        if (text.Length == 0) return 0;

        // Radix-prefixed literals: 16#..., 8#..., 2#... with _ grouping
        int hash = text.IndexOf('#');
        if (hash > 0 && hash <= 2)
        {
            int radix = text[..hash].ToUpperInvariant() switch { "16" => 16, "8" => 8, "2" => 2, _ => 0 };
            if (radix > 0)
            {
                var digits = new StringBuilder();
                for (int i = hash + 1; i < text.Length; i++)
                {
                    if (text[i] == '_') continue;
                    digits.Append(text[i]);
                }
                return Convert.ToInt64(digits.ToString(), radix);
            }
        }

        if (long.TryParse(text.Replace("_", ""), NumberStyles.Integer, CultureInfo.InvariantCulture, out var v))
            return v;
        // real literal used where an integer is expected: truncate
        if (double.TryParse(text.Replace("_", ""), NumberStyles.Float, CultureInfo.InvariantCulture, out var d))
            return (long)d;
        throw new FormatException($"Cannot parse integer literal '{text}'.");
    }

    public static double ParseReal(string text)
    {
        text = text.Trim();
        if (double.TryParse(text.Replace("_", ""), NumberStyles.Float, CultureInfo.InvariantCulture, out var v))
            return v;
        throw new FormatException($"Cannot parse real literal '{text}'.");
    }

    /// <summary>Parse an L5K string literal ('...' with $HH escapes) or bare text.</summary>
    public static string ParseStringLiteral(string text)
    {
        text = text.Trim();
        if (text.Length >= 2 && text[0] == '\'' && text[^1] == '\'')
            text = text[1..^1];
        var sb = new StringBuilder();
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] == '$' && i + 2 < text.Length &&
                byte.TryParse(text.AsSpan(i + 1, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var b))
            {
                sb.Append((char)b);
                i += 2;
            }
            else sb.Append(text[i]);
        }
        return sb.ToString();
    }

    private static void ApplyStringAt(byte[] data, int offset, string text)
    {
        string value = ParseStringLiteral(text);
        int dataArea = Math.Max(0, data.Length - offset - 4);
        if (value.Length > dataArea) value = value[..dataArea];
        System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(offset, 4), value.Length);
        Array.Clear(data, offset + 4, dataArea);
        Encoding.ASCII.GetBytes(value, 0, value.Length, data, offset + 4);
    }

    internal static List<string> SplitTopLevel(string text)
    {
        var result = new List<string>();
        int depth = 0;
        bool inString = false;
        int start = 0;
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (inString)
            {
                if (c == '\'') inString = false;
                continue;
            }
            switch (c)
            {
                case '\'': inString = true; break;
                case '[': case '(': depth++; break;
                case ']': case ')': depth--; break;
                case ',' when depth == 0:
                    result.Add(text[start..i]);
                    start = i + 1;
                    break;
            }
        }
        result.Add(text[start..]);
        return result;
    }

    private static void WriteInt16(byte[] d, int o, short v) => System.Buffers.Binary.BinaryPrimitives.WriteInt16LittleEndian(d.AsSpan(o, 2), v);
    private static void WriteInt32(byte[] d, int o, int v) => System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(d.AsSpan(o, 4), v);
    private static void WriteInt64(byte[] d, int o, long v) => System.Buffers.Binary.BinaryPrimitives.WriteInt64LittleEndian(d.AsSpan(o, 8), v);
    private static void WriteSingle(byte[] d, int o, float v) => System.Buffers.Binary.BinaryPrimitives.WriteSingleLittleEndian(d.AsSpan(o, 4), v);
    private static void WriteDouble(byte[] d, int o, double v) => System.Buffers.Binary.BinaryPrimitives.WriteDoubleLittleEndian(d.AsSpan(o, 8), v);
}