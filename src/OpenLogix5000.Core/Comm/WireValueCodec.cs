using System.Buffers.Binary;
using System.Globalization;
using System.Text;
using OpenLogix5000.Core.Model;

namespace OpenLogix5000.Core.Comm;

/// <summary>
/// Converts between CIP wire payloads (the byte layout a Logix controller returns from Read Tag /
/// accepts by Write Tag) and Studio 5000 initial-value literals, plus the tag-list type-code →
/// Logix type-name mapping used by the PLC transfer service.
///
/// Scope: atomic scalar types and STRING, scalar or array. TIMER / COUNTER / UDT instances are
/// reported by the tag listing as struct type 0xA0; the struct-handle attribute (decoded in
/// Update 35) distinguishes TIMER from COUNTER and identifies UDTs, so all three transfer.
/// BOOL arrays are skipped: real Logix packs BOOL arrays as DWORD elements (libplctag), a
/// hardware detail the simulator does not reproduce — see docs\HARDWARE_PENDING.md.
/// </summary>
public static class WireValueCodec
{
    /// <summary>
    /// Map a tag-listing entry (symbol type code + element length) to a Logix type name.
    /// Returns false for struct types that cannot be identified from the listing alone
    /// (TIMER/COUNTER/UDT) — the caller skips them instead of guessing.
    /// </summary>
    public static bool TryMapTagName(ushort cipType, ushort elementLength, out string typeName)
    {
        switch (cipType)
        {
            case 0xC1: typeName = "BOOL"; return true;
            case 0xC2: typeName = "SINT"; return true;
            case 0xC3: typeName = "INT"; return true;
            case 0xC4: typeName = "DINT"; return true;
            case 0xC5: typeName = "LINT"; return true;
            case 0xC6: typeName = "USINT"; return true;
            case 0xC7: typeName = "UINT"; return true;
            case 0xC8: typeName = "UDINT"; return true;
            case 0xC9: typeName = "LWORD"; return true;
            case 0xCA: typeName = "REAL"; return true;
            case 0xCB: typeName = "LREAL"; return true;
            case 0xD1: typeName = "BYTE"; return true;
            case 0xD2: typeName = "WORD"; return true;
            case 0xD3: typeName = "DWORD"; return true;
            case 0xA0:
                // Only STRING is identifiable by its fixed 88-byte wire size (4-byte DINT length
                // + 84 data bytes). TIMER/COUNTER (12 bytes) and UDTs are ambiguous — skip.
                typeName = elementLength == DataTypeInfo.StringTotalBytes ? "STRING" : "";
                return elementLength == DataTypeInfo.StringTotalBytes;
            default:
                typeName = "";
                return false;
        }
    }

    /// <summary>CIP wire type code for a Logix type name (0 = unsupported).</summary>
    public static ushort CipCodeFor(string typeName)
    {
        if (DataTypeInfo.TryParseName(typeName, out var t)) return DataTypeInfo.CipCode(t);
        return 0;
    }

    /// <summary>Struct handle that must accompany a struct-typed write. STRING = 0x0FCE per the
    /// libplctag/ab_server reference; the TIMER/COUNTER handles are simulator-defined (real
    /// hardware carries controller-assigned handles — see CipConstants PENDING notes).</summary>
    public static ushort StructHandleFor(string typeName) => typeName.ToUpperInvariant() switch
    {
        "STRING" => DataTypeInfo.StringStructHandle,
        "TIMER" => CipConstants.TimerStructHandle,
        "COUNTER" => CipConstants.CounterStructHandle,
        _ => (ushort)0,
    };

    /// <summary>System struct handle → base type name (null = user UDT or unknown handle).
    /// Lets the transfer service tell TIMER from COUNTER in a struct-listing entry.</summary>
    public static string? TypeNameForStructHandle(ushort handle)
    {
        if (handle == DataTypeInfo.StringStructHandle) return "STRING";
        if (handle == CipConstants.TimerStructHandle) return "TIMER";
        if (handle == CipConstants.CounterStructHandle) return "COUNTER";
        return null;
    }

    /// <summary>ControlLogix packs BOOL[N] on the wire as type 0xD3 with one 32-bit word per
    /// BOOL element (libplctag/ab_server, seen on a ControlLogix). Packs the internal
    /// one-byte-per-element storage into wire DWORDs.</summary>
    public static byte[] PackBoolArray(ReadOnlySpan<byte> bits, int count)
    {
        var wire = new byte[count * 4];
        for (int i = 0; i < count; i++)
            BinaryPrimitives.WriteInt32LittleEndian(wire.AsSpan(i * 4, 4), bits[i] != 0 ? 1 : 0);
        return wire;
    }

    /// <summary>Inverse of <see cref="PackBoolArray"/>: unpacks wire DWORDs into one byte per
    /// element; returns the number of elements written.</summary>
    public static int UnpackBoolArray(ReadOnlySpan<byte> wire, byte[] bits, int count)
    {
        int n = Math.Min(count, wire.Length / 4);
        for (int i = 0; i < n; i++)
            bits[i] = (byte)(BinaryPrimitives.ReadInt32LittleEndian(wire.Slice(i * 4, 4)) != 0 ? 1 : 0);
        return n;
    }

    /// <summary>Internal TIMER (PRE@0, ACC@4, status byte@8: EN b0/TT b1/DN b2) to the 12-byte wire
    /// form (status DINT @0: EN31/TT30/DN29, PRE@4, ACC@8). Shared by the simulator and the
    /// transfer service so both sides agree on the layout.</summary>
    public static byte[] TimerInternalToWire(byte[] internalData, int offset)
    {
        var wire = new byte[12];
        byte status = offset + 8 < internalData.Length ? internalData[offset + 8] : (byte)0;
        uint statusWord = 0;
        if ((status & 0x01) != 0) statusWord |= 1u << 31; // EN
        if ((status & 0x02) != 0) statusWord |= 1u << 30; // TT
        if ((status & 0x04) != 0) statusWord |= 1u << 29; // DN
        Buffer.BlockCopy(BitConverter.GetBytes((int)statusWord), 0, wire, 0, 4);
        Buffer.BlockCopy(internalData, offset, wire, 4, 4);     // PRE
        Buffer.BlockCopy(internalData, offset + 4, wire, 8, 4); // ACC
        return wire;
    }

    /// <summary>Internal COUNTER (status byte@8: DN b0/OV b1/UN b2/CU b3/CD b4) to the 12-byte wire
    /// form (CU31/CD30/DN29/OV28/UN27, PRE@4, ACC@8).</summary>
    public static byte[] CounterInternalToWire(byte[] internalData, int offset)
    {
        var wire = new byte[12];
        byte status = offset + 8 < internalData.Length ? internalData[offset + 8] : (byte)0;
        uint statusWord = 0;
        if ((status & 0x08) != 0) statusWord |= 1u << 31; // CU
        if ((status & 0x10) != 0) statusWord |= 1u << 30; // CD
        if ((status & 0x01) != 0) statusWord |= 1u << 29; // DN
        if ((status & 0x02) != 0) statusWord |= 1u << 28; // OV
        if ((status & 0x04) != 0) statusWord |= 1u << 27; // UN
        Buffer.BlockCopy(BitConverter.GetBytes((int)statusWord), 0, wire, 0, 4);
        Buffer.BlockCopy(internalData, offset, wire, 4, 4);     // PRE
        Buffer.BlockCopy(internalData, offset + 4, wire, 8, 4); // ACC
        return wire;
    }

    /// <summary>Concatenates per-element 12-byte TIMER/COUNTER wire structs from the internal
    /// 12-byte elements — the array form of <see cref="TimerInternalToWire"/> and
    /// <see cref="CounterInternalToWire"/>.</summary>
    public static byte[] StructArrayToWire(byte[] internalData, int count, bool isTimer)
    {
        var wire = new byte[count * 12];
        for (int i = 0; i < count; i++)
        {
            var elem = isTimer ? TimerInternalToWire(internalData, i * 12)
                               : CounterInternalToWire(internalData, i * 12);
            Buffer.BlockCopy(elem, 0, wire, i * 12, 12);
        }
        return wire;
    }

    /// <summary>True when the type can be transferred (atomic or STRING; not TIMER/COUNTER/UDT).</summary>
    public static bool IsTransferable(string typeName) =>
        typeName.Length > 0 && DataTypeInfo.TryParseName(typeName, out _);

    /// <summary>Byte stride of one array element on the wire (STRING = 88; atomics from DataTypeInfo).</summary>
    public static int ElementStride(string typeName, byte[] data, int elementCount)
    {
        if (string.Equals(typeName, "STRING", StringComparison.OrdinalIgnoreCase))
            return elementCount > 0 ? Math.Max(4, data.Length / elementCount) : DataTypeInfo.StringTotalBytes;
        return DataTypeInfo.ElementSize(LogixDataTypeFromString(typeName));
    }

    private static LogixDataType LogixDataTypeFromString(string typeName) =>
        DataTypeInfo.TryParseName(typeName, out var t) ? t : LogixDataType.Unknown;

    /// <summary>
    /// Decode a Read Tag payload into a Studio initial-value literal. <paramref name="elementCount"/>
    /// is the number of array elements the payload holds (1 for a scalar). Strings are emitted as
    /// quoted literals; arrays as [a,b,c]; reals with a guaranteed decimal point.
    /// </summary>
    public static string WireToLiteral(string typeName, byte[] data, int elementCount)
    {
        if (data.Length == 0) return "";
        if (elementCount < 1) elementCount = 1;

        // BOOL[N] wire payload is one DWORD word per BOOL; unpack to one byte per element first.
        if (string.Equals(typeName, "BOOL", StringComparison.OrdinalIgnoreCase) &&
            elementCount > 1 && data.Length == elementCount * 4)
        {
            var bits = new byte[elementCount];
            UnpackBoolArray(data, bits, elementCount);
            data = bits;
        }

        if (elementCount == 1)
            return DecodeOne(typeName, data, 0);

        int stride = ElementStride(typeName, data, elementCount);
        var parts = new List<string>();
        for (int i = 0; i < elementCount && (long)i * stride < data.Length; i++)
            parts.Add(DecodeOne(typeName, data, i * stride));
        return "[" + string.Join(",", parts) + "]";
    }

    private static string DecodeOne(string typeName, byte[] data, int offset)
    {
        if (string.Equals(typeName, "STRING", StringComparison.OrdinalIgnoreCase))
            return DecodeString(data, offset);

        if (!DataTypeInfo.TryParseName(typeName, out var t)) return "";
        int need = offset + Math.Max(1, DataTypeInfo.ElementSize(t));
        if (need > data.Length) return "";

        switch (t)
        {
            case LogixDataType.Bool:
                return data[offset] != 0 ? "1" : "0";
            case LogixDataType.SInt:
                return ((sbyte)data[offset]).ToString(CultureInfo.InvariantCulture);
            case LogixDataType.USInt:
            case LogixDataType.Byte:
                return data[offset].ToString(CultureInfo.InvariantCulture);
            case LogixDataType.Int:
                return BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(offset, 2)).ToString(CultureInfo.InvariantCulture);
            case LogixDataType.UInt:
            case LogixDataType.Word:
                return BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(offset, 2)).ToString(CultureInfo.InvariantCulture);
            case LogixDataType.DInt:
                return BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(offset, 4)).ToString(CultureInfo.InvariantCulture);
            case LogixDataType.UDInt:
            case LogixDataType.DWord:
                return BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(offset, 4)).ToString(CultureInfo.InvariantCulture);
            case LogixDataType.LInt:
                return BinaryPrimitives.ReadInt64LittleEndian(data.AsSpan(offset, 8)).ToString(CultureInfo.InvariantCulture);
            case LogixDataType.LWord:
                return BinaryPrimitives.ReadUInt64LittleEndian(data.AsSpan(offset, 8)).ToString(CultureInfo.InvariantCulture);
            case LogixDataType.Real:
                return FormatReal(BinaryPrimitives.ReadSingleLittleEndian(data.AsSpan(offset, 4)));
            case LogixDataType.LReal:
                return FormatReal(BinaryPrimitives.ReadDoubleLittleEndian(data.AsSpan(offset, 8)));
            default:
                return "";
        }
    }

    /// <summary>STRING wire layout: DINT length @0 + ASCII data @4. Emitted as a quoted literal.</summary>
    private static string DecodeString(byte[] data, int offset)
    {
        if (offset + 4 > data.Length) return "''";
        int len = BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(offset, 4));
        if (len < 0) len = 0;
        int avail = Math.Min(len, data.Length - offset - 4);
        if (avail < 0) avail = 0;
        var text = Encoding.ASCII.GetString(data, offset + 4, avail);
        return "'" + text.Replace("'", "$27") + "'";
    }

    /// <summary>Round-trip real format with a guaranteed decimal point; NaN/Inf collapse to a safe literal.</summary>
    private static string FormatReal(double value)
    {
        if (double.IsNaN(value)) return "0.0";
        if (double.IsInfinity(value)) return value > 0 ? "1.0e300" : "-1.0e300";
        string s = value.ToString("R", CultureInfo.InvariantCulture);
        if (s.IndexOfAny(new[] { '.', 'e', 'E' }) < 0) s += ".0";
        return s;
    }
}