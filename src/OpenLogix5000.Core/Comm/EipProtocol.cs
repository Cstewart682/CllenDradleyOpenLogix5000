namespace OpenLogix5000.Core.Comm;

/// <summary>Parsed EtherNet/IP identity record (ListIdentity response).</summary>
public sealed class IdentityInfo
{
    public ushort VendorId { get; set; }
    public byte ProductType { get; set; }
    public byte ProductCode { get; set; }
    public byte MajorRev { get; set; }
    public byte MinorRev { get; set; }
    public byte Status { get; set; }
    public uint SerialNumber { get; set; }
    public string ProductName { get; set; } = "";
    public string StateText { get; set; } = "";
}

/// <summary>
/// EtherNet/IP encapsulation framing (ODVA CIP vol 2 ch 2 + libplctag defs.h).
///
/// Encapsulation header (24 bytes, little-endian):
///   command u16 | length u16 | session handle u32 | status u32 | sender context 8 bytes | options u32
///
/// SendRRData (0x006F) command-specific data — the ODVA-correct layout (Timeout is UINT, 16-bit;
/// libplctag defs.h agrees; pylogix's 4-byte timeout is a non-standard variant that real devices
/// tolerate):
///   interface handle u32 (0) | timeout u16 (0) | item count u16 (2)
///   item 1: type u16 0x0000 (null address), length u16 0
///   item 2: type u16 0x00B2 (unconnected data item), length u16, then the CIP request
///
/// The reply uses the same CPF shape; item walking is done generically so both layouts parse.
/// </summary>
public static class EipProtocol
{
    public static byte[] BuildRegisterSession(ulong senderContext)
    {
        var pkt = new byte[CipConstants.EncapsulationHeaderSize + 4];
        WriteHeader(pkt, CipConstants.CmdRegisterSession, 4, 0, senderContext);
        // Command-specific data: protocol version 1, option flags 0.
        pkt[24] = 0x01; // version low byte
        pkt[25] = 0x00;
        pkt[26] = 0x00; // options
        pkt[27] = 0x00;
        return pkt;
    }

    public static byte[] BuildSendRrData(uint sessionHandle, ulong senderContext, byte[] cipRequest)
    {
        // CPF header 16 bytes + CIP request.
        var payload = new byte[16 + cipRequest.Length];
        // interface handle u32 = 0 (already zero)
        payload[4] = 0x00; // timeout u16 = 0 (already zero)
        payload[6] = 0x02; // item count = 2   (offset 24+6 within packet == payload[6])
        payload[8] = 0x00; // item1 type low   (null address item)
        payload[9] = 0x00; // item1 type high
        payload[10] = 0x00; // item1 length
        payload[11] = 0x00;
        payload[12] = (byte)(CipConstants.CpfItemUdi & 0xFF);   // item2 type = 0x00B2
        payload[13] = (byte)(CipConstants.CpfItemUdi >> 8);
        payload[14] = (byte)(cipRequest.Length & 0xFF);          // item2 length
        payload[15] = (byte)(cipRequest.Length >> 8);
        Buffer.BlockCopy(cipRequest, 0, payload, 16, cipRequest.Length);

        var pkt = new byte[CipConstants.EncapsulationHeaderSize + payload.Length];
        WriteHeader(pkt, CipConstants.CmdSendRRData, payload.Length, sessionHandle, senderContext);
        Buffer.BlockCopy(payload, 0, pkt, CipConstants.EncapsulationHeaderSize, payload.Length);
        return pkt;
    }

    /// <summary>Parse an encapsulation packet: header fields + raw payload.</summary>
    public static (ushort Command, uint Status, byte[] Payload) ParseEncapsulation(ReadOnlySpan<byte> pkt)
    {
        if (pkt.Length < CipConstants.EncapsulationHeaderSize)
            throw new InvalidDataException("packet shorter than encapsulation header");
        ushort command = (ushort)(pkt[0] | (pkt[1] << 8));
        // ushort length = (ushort)(pkt[2] | (pkt[3] << 8));
        uint status = (uint)pkt[8] | ((uint)pkt[9] << 8) | ((uint)pkt[10] << 16) | ((uint)pkt[11] << 24);
        var payload = pkt.Slice(CipConstants.EncapsulationHeaderSize).ToArray();
        return (command, status, payload);
    }

    public static uint ParseSessionHandle(ReadOnlySpan<byte> pkt) =>
        (uint)pkt[4] | ((uint)pkt[5] << 8) | ((uint)pkt[6] << 16) | ((uint)pkt[7] << 24);

    /// <summary>
    /// Walk the CPF items of a SendRRData reply and return the unconnected-data (0x00B2) payload.
    /// Item walk: [type u16][length u16][data]. Generic, so both the ODVA layout and pylogix's
    /// 4-byte-timeout variant parse.
    /// </summary>
    public static byte[] ExtractUdiPayload(ReadOnlySpan<byte> cpfPayload)
    {
        if (cpfPayload.Length < 10) return Array.Empty<byte>();
        int itemCount = cpfPayload[6] | (cpfPayload[7] << 8);
        int pos = 8; // after interface(4)+timeout(2)+itemcount(2) — ODVA/libplctag layout
        // If that walk fails (pylogix-style reply with a 4-byte timeout), fall back to scanning
        // for the UDI item type at any 2-byte-aligned position after offset 8.
        for (int i = 0; i < itemCount && pos + 4 <= cpfPayload.Length; i++)
        {
            ushort type = (ushort)(cpfPayload[pos] | (cpfPayload[pos + 1] << 8));
            ushort len = (ushort)(cpfPayload[pos + 2] | (cpfPayload[pos + 3] << 8));
            if (pos + 4 + len > cpfPayload.Length) break;
            if (type == CipConstants.CpfItemUdi)
                return cpfPayload.Slice(pos + 4, len).ToArray();
            pos += 4 + len;
        }

        int scan = 8;
        while (scan + 4 <= cpfPayload.Length)
        {
            ushort type = (ushort)(cpfPayload[scan] | (cpfPayload[scan + 1] << 8));
            ushort len = (ushort)(cpfPayload[scan + 2] | (cpfPayload[scan + 3] << 8));
            if (type == CipConstants.CpfItemUdi && scan + 4 + len <= cpfPayload.Length)
                return cpfPayload.Slice(scan + 4, len).ToArray();
            scan += 2;
        }
        return Array.Empty<byte>();
    }

    /// <summary>Build a SendRRData reply wrapping a CIP reply payload (server side).</summary>
    public static byte[] BuildSendRrDataResponse(uint sessionHandle, ulong senderContext, byte[] cipPayload)
    {
        var payload = new byte[16 + cipPayload.Length];
        payload[6] = 0x02; // item count
        payload[12] = (byte)(CipConstants.CpfItemUdi & 0xFF);
        payload[13] = (byte)(CipConstants.CpfItemUdi >> 8);
        payload[14] = (byte)(cipPayload.Length & 0xFF);
        payload[15] = (byte)(cipPayload.Length >> 8);
        Buffer.BlockCopy(cipPayload, 0, payload, 16, cipPayload.Length);

        var pkt = new byte[CipConstants.EncapsulationHeaderSize + payload.Length];
        WriteHeader(pkt, CipConstants.CmdSendRRData, payload.Length, sessionHandle, senderContext);
        Buffer.BlockCopy(payload, 0, pkt, CipConstants.EncapsulationHeaderSize, payload.Length);
        return pkt;
    }

    /// <summary>
    /// The ListIdentity discovery datagram (20 bytes) sent to UDP 44818. Magic bytes from
    /// pylogix _build_list_identity: command 0x0063, zero length/handle/status, then
    /// FA 48 69 4D 6F 6D 00 00 00 00 00.
    /// </summary>
    public static byte[] BuildListIdentityDatagram()
    {
        var datagram = new byte[20];
        datagram[0] = 0x63;
        datagram[1] = 0x00;
        datagram[4] = 0xFA;
        datagram[5] = 0x48; // 'H'
        datagram[6] = 0x69; // 'i'
        datagram[7] = 0x4D; // 'M'
        datagram[8] = 0x6F; // 'o'
        datagram[9] = 0x6D; // 'm'
        datagram[10] = 0x00;
        return datagram;
    }

    /// <summary>
    /// Parse a ListIdentity reply datagram. Layout (ODVA identity object over ListIdentity):
    /// vendor u16 | product type u8 | product code u8 | major rev u8 | minor rev u8 | status u8
    /// | serial u32 | product name 32 bytes | state: length u8 + text.
    /// </summary>
    public static IdentityInfo? ParseIdentityDatagram(ReadOnlySpan<byte> datagram)
    {
        if (datagram.Length < 2 + 1 + 1 + 1 + 1 + 1 + 4) return null;
        var info = new IdentityInfo
        {
            VendorId = (ushort)(datagram[0] | (datagram[1] << 8)),
            ProductType = datagram[2],
            ProductCode = datagram[3],
            MajorRev = datagram[4],
            MinorRev = datagram[5],
            Status = datagram[6],
            SerialNumber = (uint)datagram[7] | ((uint)datagram[8] << 8) | ((uint)datagram[9] << 16) | ((uint)datagram[10] << 24),
        };

        int pos = 11;
        int nameLen = Math.Min(32, datagram.Length - pos);
        if (nameLen > 0)
        {
            var name = System.Text.Encoding.ASCII.GetString(datagram.Slice(pos, nameLen)).TrimEnd('\0', ' ');
            info.ProductName = name;
            pos += 32; // product name field is always 32 bytes
        }
        if (pos < datagram.Length)
        {
            int stateLen = datagram[pos];
            if (pos + 1 + stateLen <= datagram.Length)
                info.StateText = System.Text.Encoding.ASCII.GetString(datagram.Slice(pos + 1, stateLen));
        }
        return info;
    }

    /// <summary>Build a ListIdentity reply datagram for the simulated PLC (server side).</summary>
    public static byte[] BuildIdentityResponse(IdentityInfo info)
    {
        var ms = new System.IO.MemoryStream();
        ms.Write(BitConverter.GetBytes(info.VendorId));
        ms.WriteByte(info.ProductType);
        ms.WriteByte(info.ProductCode);
        ms.WriteByte(info.MajorRev);
        ms.WriteByte(info.MinorRev);
        ms.WriteByte(info.Status);
        ms.Write(BitConverter.GetBytes(info.SerialNumber));
        var name = new byte[32];
        var nameBytes = System.Text.Encoding.ASCII.GetBytes(info.ProductName ?? "");
        Buffer.BlockCopy(nameBytes, 0, name, 0, Math.Min(32, nameBytes.Length));
        ms.Write(name, 0, 32);
        var state = System.Text.Encoding.ASCII.GetBytes(info.StateText ?? "");
        ms.WriteByte((byte)Math.Min(255, state.Length));
        ms.Write(state, 0, Math.Min(255, state.Length));
        return ms.ToArray();
    }

    private static void WriteHeader(byte[] pkt, ushort command, int length, uint sessionHandle, ulong senderContext)
    {
        pkt[0] = (byte)(command & 0xFF);
        pkt[1] = (byte)(command >> 8);
        pkt[2] = (byte)(length & 0xFF);
        pkt[3] = (byte)(length >> 8);
        pkt[4] = (byte)(sessionHandle & 0xFF);
        pkt[5] = (byte)((sessionHandle >> 8) & 0xFF);
        pkt[6] = (byte)((sessionHandle >> 16) & 0xFF);
        pkt[7] = (byte)(sessionHandle >> 24);
        pkt[8] = 0; pkt[9] = 0; pkt[10] = 0; pkt[11] = 0; // status
        for (int i = 0; i < 8; i++) pkt[12 + i] = (byte)(senderContext >> (8 * i));
        pkt[20] = 0; pkt[21] = 0; pkt[22] = 0; pkt[23] = 0; // options
    }
}