using System.Net;
using System.Net.Sockets;
using System.Text;

namespace OpenLogix5000.Core.Comm;

/// <summary>One tag as reported by the controller's tag listing (service 0x55).</summary>
public sealed class TagInfo
{
    public string Name { get; init; } = "";
    public ushort CipType { get; init; }
    public ushort InstanceId { get; init; }
    public ushort ElementLength { get; init; }
    public int[] Dimensions { get; init; } = Array.Empty<int>();

    /// <summary>
    /// For struct-typed entries (0xA0): the user-defined type name when the tag is a UDT
    /// instance; null for STRING/TIMER/COUNTER/system structures. Populated from the extra
    /// string field the simulator appends to struct listing entries (mirrors the struct-handle
    /// attribute the real tag listing exposes for struct symbols).
    /// </summary>
    public string? StructTypeName { get; init; }

    /// <summary>Struct handle from a struct-listing entry (STRING 0x0FCE; simulator-defined
    /// TIMER/COUNTER handles; 0 for user UDTs and non-struct entries).</summary>
    public ushort StructHandle { get; init; }

    public bool IsArray => Dimensions.Length > 0 && Dimensions[0] > 1;
}

/// <summary>Result of a CIP read-tag request.</summary>
public sealed class CipReadResult
{
    public byte Status { get; init; }
    public byte[] AdditionalStatus { get; init; } = Array.Empty<byte>();
    public string TagName { get; init; } = "";
    public ushort CipType { get; init; }
    public ushort ElementCount { get; init; }
    public byte[] Data { get; init; } = Array.Empty<byte>();

    public bool Success => Status == CipConstants.StatusSuccess && AdditionalStatus.Length == 0;
}

/// <summary>
/// EtherNet/IP client: TCP 44818 session + CIP unconnected messaging (SendRRData/UCMM).
/// Synchronous request/response; one call in flight at a time (lock-guarded). Matches the
/// wire behaviour of libplctag and pylogix against real ControlLogix/CompactLogix hardware.
/// </summary>
public sealed class CipClient : IDisposable
{
    private readonly TcpClient _tcp = new();
    private NetworkStream? _stream;
    private readonly object _gate = new();
    private uint _sessionHandle;
    private ulong _senderContext;
    private int _connectTimeoutMs = 5000;
    private int _ioTimeoutMs = 5000;

    public string Host { get; }
    public int Port { get; }
    public uint SessionHandle => _sessionHandle;
    public bool IsConnected => _tcp.Connected && _sessionHandle != 0;

    public CipClient(string host, int port = CipConstants.EipPort)
    {
        Host = host;
        Port = port;
    }

    public void Connect()
    {
        // Bounded connect so a dead host fails fast instead of hanging the UI thread.
        var connectTask = _tcp.ConnectAsync(Host, Port);
        if (!connectTask.Wait(_connectTimeoutMs))
            throw new TimeoutException($"connection to {Host}:{Port} timed out after {_connectTimeoutMs} ms");
        connectTask.GetAwaiter().GetResult(); // surfaces refused/unreachable errors unwrapped
        _tcp.NoDelay = true;
        _stream = _tcp.GetStream();
        _stream.ReadTimeout = _ioTimeoutMs;
        RegisterSession();
    }

    private void RegisterSession()
    {
        _senderContext = (ulong)Environment.TickCount & 0xFFFFFFFF;
        var req = EipProtocol.BuildRegisterSession(_senderContext);
        WriteAll(req);
        var pkt = ReadPacket();
        var (command, status, _) = EipProtocol.ParseEncapsulation(pkt);
        if (command != CipConstants.CmdRegisterSession)
            throw new IOException($"expected RegisterSession reply (0x65), got 0x{command:X4}");
        if (status != 0)
            throw new IOException($"RegisterSession failed with EIP status 0x{status:X8}");
        _sessionHandle = EipProtocol.ParseSessionHandle(pkt);
    }

    /// <summary>Send one CIP request inside SendRRData and return the raw CIP reply bytes.</summary>
    public byte[] SendCipRequest(byte[] cipRequest)
    {
        lock (_gate)
        {
            EnsureSession();
            _senderContext++;
            var pkt = EipProtocol.BuildSendRrData(_sessionHandle, _senderContext, cipRequest);
            WriteAll(pkt);
            var reply = ReadPacket();
            var (command, status, payload) = EipProtocol.ParseEncapsulation(reply);
            if (command != CipConstants.CmdSendRRData)
                throw new IOException($"expected SendRRData reply (0x6F), got 0x{command:X4}");
            if (status != 0)
                throw new IOException($"SendRRData failed with EIP status 0x{status:X8}");
            var udi = EipProtocol.ExtractUdiPayload(payload);
            if (udi.Length == 0)
                throw new IOException("SendRRData reply contained no unconnected-data item");
            return udi;
        }
    }

    private void EnsureSession()
    {
        if (_sessionHandle != 0) return;
        if (!_tcp.Connected)
        {
            _tcp.Connect(Host, Port);
            _stream = _tcp.GetStream();
            _stream.ReadTimeout = _ioTimeoutMs;
        }
        RegisterSession();
    }

    // ------------------------------------------------------------------
    // CIP services
    // ------------------------------------------------------------------

    /// <summary>Read Tag (0x4C) with automatic Read Tag Fragmented (0x52) continuation.</summary>
    public CipReadResult ReadTag(string tagPath, int elementCount = 1)
    {
        var cip = CipPathCodec.Parse(tagPath);
        var ioi = CipPathCodec.BuildIoi(cip);
        var reply = SendCipRequest(BuildReadTagRequest(ioi, elementCount));
        var result = ParseReadReply(reply);

        // Fragment continuation: status 0x06 means more data; keep reading fragments.
        while (result.Status == CipConstants.StatusFragmentation)
        {
            int offset = result.Data.Length;
            var frag = SendCipRequest(BuildReadTagFragmentRequest(ioi, offset, elementCount));
            var fragResult = ParseReadReply(frag, expectFragment: true);
            if (!fragResult.Success && fragResult.Status != CipConstants.StatusFragmentation)
                return fragResult;
            result = CombineResults(result, fragResult);
        }
        return result;
    }

    /// <summary>Write Tag (0x4D). For STRING/TIMER/COUNTER/UDT payloads pass the struct handle.</summary>
    public byte WriteTag(string tagPath, byte[] data, ushort cipType, ushort structHandle = 0)
    {
        var ioi = CipPathCodec.BuildIoi(CipPathCodec.Parse(tagPath));
        var reply = SendCipRequest(BuildWriteTagRequest(ioi, data, cipType, structHandle));
        return ParseSimpleReply(reply);
    }

    /// <summary>Masked Edit (0x4E) — write individual bits of a word/byte tag.</summary>
    public byte MaskedWrite(string tagPath, ushort mask, ushort add)
    {
        var ioi = CipPathCodec.BuildIoi(CipPathCodec.Parse(tagPath));
        var req = new List<byte>
        {
            CipConstants.SvcMaskedWrite,
            (byte)(ioi.Length / 2),
        };
        req.AddRange(ioi);
        req.Add((byte)CipConstants.TypeBool); // IOI type = BOOL
        req.Add(0x00);                  // reserved
        req.AddRange(BitConverter.GetBytes((ushort)1)); // mask byte count
        req.Add((byte)(mask & 0xFF));
        req.Add((byte)(add & 0xFF));
        var reply = SendCipRequest(req.ToArray());
        return ParseSimpleReply(reply);
    }

    /// <summary>
    /// Simulator extension (class 0x6D): push or pull routine logic as a LogicTransferJson payload.
    /// Real controllers answer with ServiceNotSupported — callers must treat that as "logic transfer
    /// unavailable" and fall back to tag-only transfer.
    /// </summary>
    public (byte Status, byte[] Data) SendLogic(byte service, string json)
    {
        var ioi = new byte[] { CipConstants.SegClass8, CipConstants.ClsLogicTransfer };
        var req = new List<byte> { service, (byte)(ioi.Length / 2) };
        req.AddRange(ioi);
        req.AddRange(System.Text.Encoding.UTF8.GetBytes(json));
        var reply = SendCipRequest(req.ToArray());
        if (reply.Length < 2) return (0xC0, Array.Empty<byte>());
        byte status = reply[1];
        int addSize = reply.Length > 2 ? reply[2] : 0;
        var data = reply.Length > 3 + addSize ? reply[(3 + addSize)..] : Array.Empty<byte>();
        return (status, data);
    }

    /// <summary>Get Attribute Single (0x0E) on an object instance.</summary>
    public (byte Status, byte[] Data) GetAttributeSingle(byte cipClass, uint instance, byte attribute)
    {
        var ioi = new byte[] { CipConstants.SegClass8, cipClass, CipConstants.SegInstance16,
            (byte)(instance & 0xFF), (byte)((instance >> 8) & 0xFF), 0x00 };
        var req = new List<byte> { CipConstants.SvcGetAttributeSingle, (byte)(ioi.Length / 2) };
        req.AddRange(ioi);
        req.Add(attribute);
        var reply = SendCipRequest(req.ToArray());
        if (reply.Length < 3) return (0xC0, Array.Empty<byte>());
        byte status = reply[1];
        int addSize = reply[2];
        var data = reply.Length > 3 + addSize ? reply[(3 + addSize)..] : Array.Empty<byte>();
        return (status, data);
    }

    /// <summary>
    /// List all tags (service 0x55 on class 0x6B) for the controller or one program.
    /// Attributes requested: symbol type (2), element size (7), dimensions (8), name (1).
    /// </summary>
    public List<TagInfo> ListTags(string? programName = null)
    {
        var ioi = CipPathCodec.BuildTagListIoi(programName);
        var req = new List<byte> { CipConstants.SvcGetAllTagsAttributes, (byte)(ioi.Length / 2) };
        req.AddRange(ioi);
        // Attributes: symbol type (2), element size (7), dimensions (8), name (1),
        // struct handle / UDT name (9 — simulator convention for struct entries).
        req.AddRange(BitConverter.GetBytes((ushort)5));
        foreach (ushort attr in new ushort[] { 2, 7, 8, 1, 9 })
            req.AddRange(BitConverter.GetBytes(attr));

        var tags = new List<TagInfo>();
        byte status;
        do
        {
            var reply = SendCipRequest(req.ToArray());
            if (reply.Length < 5) break;
            status = reply[1];
            int addSize = reply[2];
            int pos = 3 + addSize;
            if (pos + 2 > reply.Length) break;
            int count = reply[pos] | (reply[pos + 1] << 8);
            pos += 2;
            for (int i = 0; i < count && pos + 4 + 2 + 2 + 12 + 2 <= reply.Length; i++)
            {
                uint instance = (uint)reply[pos] | ((uint)reply[pos + 1] << 8) | ((uint)reply[pos + 2] << 16) | ((uint)reply[pos + 3] << 24);
                ushort symbolType = (ushort)(reply[pos + 4] | (reply[pos + 5] << 8));
                ushort elementLength = (ushort)(reply[pos + 6] | (reply[pos + 7] << 8));
                var dims = new int[3];
                for (int d = 0; d < 3; d++)
                    dims[d] = reply[pos + 8 + d * 4] | (reply[pos + 9 + d * 4] << 8) | (reply[pos + 10 + d * 4] << 16) | (reply[pos + 11 + d * 4] << 24);
                pos += 4 + 2 + 2 + 12;
                int nameLen = reply[pos] | (reply[pos + 1] << 8);
                pos += 2;
                if (pos + nameLen > reply.Length) break;
                var name = Encoding.ASCII.GetString(reply, pos, nameLen).TrimEnd('\0');
                pos += nameLen;
                if (nameLen % 2 != 0) pos++; // pad
                string? structTypeName = null;
                ushort structHandle = 0;
                if (symbolType == CipConstants.TypeStruct && pos + 2 <= reply.Length)
                {
                    // Struct entries carry the struct handle (the real service's handle
                    // attribute: STRING 0x0FCE, simulator-defined TIMER/COUNTER), then an extra
                    // string field: the UDT name for UDT instances, empty for system structures.
                    structHandle = (ushort)(reply[pos] | (reply[pos + 1] << 8));
                    pos += 2;
                    if (pos + 2 <= reply.Length)
                    {
                        int extLen = reply[pos] | (reply[pos + 1] << 8);
                        pos += 2;
                        if (extLen > 0 && pos + extLen <= reply.Length)
                        {
                            structTypeName = Encoding.ASCII.GetString(reply, pos, extLen);
                            pos += extLen;
                            if (extLen % 2 != 0) pos++;
                        }
                    }
                }
                tags.Add(new TagInfo { Name = name, CipType = symbolType, InstanceId = (ushort)instance, ElementLength = elementLength, Dimensions = dims, StructTypeName = structTypeName, StructHandle = structHandle });
            }
        } while (status == CipConstants.StatusFragmentation);

        return tags;
    }

    /// <summary>Typed convenience readers.</summary>
    public bool ReadBool(string tagPath)
    {
        // Bit selector? Read the parent word and extract. Capture the bit index BEFORE
        // RemoveLastSegment mutates the path (BitIndex would become -1 afterwards).
        var parsed = CipPathCodec.Parse(tagPath);
        int bit = parsed.BitIndex;
        if (bit >= 0)
        {
            var parent = RemoveLastSegment(parsed);
            var word = ReadTag(CipPathCodec.FormatPath(parent));
            return (word.Data.Length > 0 && (word.Data[0] & (1 << bit)) != 0)
                || (word.Data.Length > 1 && (word.Data[1] & (1 << (bit - 8))) != 0);
        }
        var r = ReadTag(tagPath);
        return r.Data.Length > 0 && r.Data[0] != 0;
    }

    public short ReadInt16(string tagPath)
    {
        var r = ReadTag(tagPath);
        return r.Data.Length >= 2 ? BitConverter.ToInt16(r.Data, 0) : (short)0;
    }

    public int ReadInt32(string tagPath)
    {
        var r = ReadTag(tagPath);
        return r.Data.Length >= 4 ? BitConverter.ToInt32(r.Data, 0) : 0;
    }

    public float ReadReal(string tagPath)
    {
        var r = ReadTag(tagPath);
        return r.Data.Length >= 4 ? BitConverter.ToSingle(r.Data, 0) : 0f;
    }

    public string ReadString(string tagPath)
    {
        var r = ReadTag(tagPath);
        // STRING on the wire: struct payload = [DINT length][data bytes]; client got raw struct data.
        if (r.Data.Length >= 4)
        {
            int len = BitConverter.ToInt32(r.Data, 0);
            if (len > 0 && len <= r.Data.Length - 4)
                return Encoding.ASCII.GetString(r.Data, 4, len);
        }
        return "";
    }

    public void WriteBool(string tagPath, bool value)
    {
        var parsed = CipPathCodec.Parse(tagPath);
        int bit = parsed.BitIndex;
        if (bit >= 0)
        {
            var parent = RemoveLastSegment(parsed);
            MaskedWrite(CipPathCodec.FormatPath(parent), (ushort)(1 << bit), value ? (ushort)(1 << bit) : (ushort)0);
            return;
        }
        WriteTag(tagPath, new[] { (byte)(value ? 1 : 0) }, CipConstants.TypeBool);
    }

    public void WriteInt32(string tagPath, int value) =>
        WriteTag(tagPath, BitConverter.GetBytes(value), CipConstants.TypeDint);

    public void WriteReal(string tagPath, float value) =>
        WriteTag(tagPath, BitConverter.GetBytes(value), CipConstants.TypeReal);

    /// <summary>Write a Logix STRING (capacity 82): DINT length + 84 data bytes, struct handle 0x0FCE.</summary>
    public void WriteString(string tagPath, string value, int capacity = CipConstants.DefaultStringCapacity)
    {
        var bytes = Encoding.ASCII.GetBytes(value ?? "");
        if (bytes.Length > capacity) bytes = bytes[..capacity];
        // STRING on the wire: DINT length + 84 data bytes (capacity 82 + 2 slack) = 88 bytes.
        var data = new byte[4 + 84];
        Buffer.BlockCopy(BitConverter.GetBytes(bytes.Length), 0, data, 0, 4);
        Buffer.BlockCopy(bytes, 0, data, 4, bytes.Length);
        WriteTag(tagPath, data, CipConstants.TypeStruct, CipConstants.StringStructHandle);
    }

    /// <summary>UDP ListIdentity discovery. Sends the magic datagram and parses the first reply.</summary>
    public static IdentityInfo? ListIdentity(string host, int port = CipConstants.EipPort, int timeoutMs = 1500)
    {
        using var udp = new UdpClient();
        udp.EnableBroadcast = true;
        udp.Client.ReceiveTimeout = timeoutMs;
        var datagram = EipProtocol.BuildListIdentityDatagram();
        udp.Send(datagram, datagram.Length, host, port);
        try
        {
            var ep = new IPEndPoint(System.Net.IPAddress.Any, 0);
            var reply = udp.Receive(ref ep);
            return EipProtocol.ParseIdentityDatagram(reply);
        }
        catch (SocketException)
        {
            return null; // no device answered
        }
    }

    public void Disconnect()
    {
        lock (_gate)
        {
            if (_sessionHandle != 0)
            {
                try
                {
                    var req = new byte[CipConstants.EncapsulationHeaderSize];
                    // UnregisterSession (0x0066): header only.
                    req[0] = (byte)(CipConstants.CmdUnregisterSession & 0xFF);
                    req[4] = (byte)(_sessionHandle & 0xFF);
                    req[5] = (byte)((_sessionHandle >> 8) & 0xFF);
                    req[6] = (byte)((_sessionHandle >> 16) & 0xFF);
                    req[7] = (byte)(_sessionHandle >> 24);
                    WriteAll(req);
                    try { ReadPacket(); } catch { /* server may have closed */ }
                }
                catch { /* best effort */ }
                _sessionHandle = 0;
            }
        }
    }

    public void Dispose()
    {
        Disconnect();
        _tcp.Dispose();
    }

    // ------------------------------------------------------------------
    // Request builders
    // ------------------------------------------------------------------

    internal static byte[] BuildReadTagRequest(byte[] ioi, int elementCount)
    {
        var req = new List<byte> { CipConstants.SvcReadTag, (byte)(ioi.Length / 2) };
        req.AddRange(ioi);
        req.AddRange(BitConverter.GetBytes((ushort)elementCount));
        return req.ToArray();
    }

    internal static byte[] BuildReadTagFragmentRequest(byte[] ioi, int byteOffset, int elementCount)
    {
        var req = new List<byte> { CipConstants.SvcReadTagFragment, (byte)(ioi.Length / 2) };
        req.AddRange(ioi);
        req.AddRange(BitConverter.GetBytes((uint)byteOffset));
        req.AddRange(BitConverter.GetBytes((ushort)elementCount));
        return req.ToArray();
    }

    internal static byte[] BuildWriteTagRequest(byte[] ioi, byte[] data, ushort cipType, ushort structHandle)
    {
        var req = new List<byte> { CipConstants.SvcWriteTag, (byte)(ioi.Length / 2) };
        req.AddRange(ioi);
        if (cipType == CipConstants.TypeStruct)
        {
            req.Add(0xA0);                       // struct type
            req.Add(0x02);                       // struct handle marker
            req.AddRange(BitConverter.GetBytes(structHandle));
            req.AddRange(BitConverter.GetBytes((ushort)1)); // element count
        }
        else
        {
            req.Add((byte)(cipType & 0xFF));
            req.Add(0x00);                       // type size byte (0 for atomics)
            req.AddRange(BitConverter.GetBytes((ushort)1)); // element count
        }
        req.AddRange(data);
        return req.ToArray();
    }

    // ------------------------------------------------------------------
    // Reply parsing
    // ------------------------------------------------------------------

    // Update 71: internal (was private) so transport-agnostic fieldbus sessions can reuse the
    // exact reply framing — same assembly, no public-surface change.
    internal static CipReadResult ParseReadReply(byte[] reply, bool expectFragment = false)
    {
        // [service|0x80][status][addSize][addStatus...][nameLen][name padded][type][reserved][count][data]
        if (reply.Length < 3)
            return new CipReadResult { Status = 0xC0 };
        byte service = (byte)(reply[0] & 0x7F);
        byte status = reply[1];
        int addSize = reply[2];
        if (reply.Length < 3 + addSize + 1)
            return new CipReadResult { Status = status };
        var addStatus = reply.Length > 3 + addSize ? reply[3..(3 + addSize)] : Array.Empty<byte>();
        int pos = 3 + addSize;
        int nameLen = reply[pos];
        pos++;
        var name = Encoding.ASCII.GetString(reply, pos, Math.Min(nameLen, reply.Length - pos));
        pos += nameLen;
        if (nameLen % 2 != 0) pos++;

        if (pos + 4 > reply.Length)
            return new CipReadResult { Status = status, TagName = name, AdditionalStatus = addStatus };
        byte type = reply[pos];
        pos += 1;
        int dataStart;
        ushort count;
        if (type == CipConstants.TypeStruct)
        {
            // Struct reply: [type 0xA0][0x02 marker][struct handle u16][element count u16][data...]
            pos += 1; // marker
            pos += 2; // struct handle
            if (pos + 2 > reply.Length)
                return new CipReadResult { Status = status, TagName = name, AdditionalStatus = addStatus };
            count = (ushort)(reply[pos] | (reply[pos + 1] << 8));
            pos += 2;
            dataStart = pos;
            int avail = reply.Length - dataStart;
            if (avail < 0) avail = 0;
            return new CipReadResult { Status = status, TagName = name, CipType = type, ElementCount = count, Data = reply[dataStart..(dataStart + avail)], AdditionalStatus = addStatus };
        }
        else
        {
            pos += 1; // reserved byte
            count = (ushort)(reply[pos] | (reply[pos + 1] << 8));
            pos += 2;
            dataStart = pos;
        }

        int elemSize = ElementSizeFor(type);
        if (type == CipConstants.TypeBool && count > 1) elemSize = 4; // BOOL[N] wire = one DWORD per element
        int dataLen = Math.Min(count * elemSize, reply.Length - dataStart);
        if (dataLen < 0) dataLen = 0;
        var data = reply[dataStart..(dataStart + dataLen)];
        return new CipReadResult { Status = status, TagName = name, CipType = type, ElementCount = count, Data = data, AdditionalStatus = addStatus };
    }

    private static CipReadResult CombineResults(CipReadResult first, CipReadResult frag)
    {
        var combined = new byte[first.Data.Length + frag.Data.Length];
        Buffer.BlockCopy(first.Data, 0, combined, 0, first.Data.Length);
        Buffer.BlockCopy(frag.Data, 0, combined, first.Data.Length, frag.Data.Length);
        return new CipReadResult
        {
            Status = frag.Status,
            TagName = first.TagName,
            CipType = first.CipType,
            ElementCount = (ushort)(first.ElementCount + frag.ElementCount),
            Data = combined,
            AdditionalStatus = Array.Empty<byte>(),
        };
    }

    private static int ElementSizeFor(ushort type) => type switch
    {
        CipConstants.TypeBool => 1,
        CipConstants.TypeSint or CipConstants.TypeUsint or CipConstants.TypeByte => 1,
        CipConstants.TypeInt or CipConstants.TypeUint or CipConstants.TypeWord => 2,
        CipConstants.TypeDint or CipConstants.TypeUdint or CipConstants.TypeDword or CipConstants.TypeReal => 4,
        CipConstants.TypeLint or CipConstants.TypeLword or CipConstants.TypeLreal => 8,
        _ => 1,
    };

    private static byte ParseSimpleReply(byte[] reply)
    {
        // Write replies: [service|0x80][status][addSize][addStatus...]
        if (reply.Length < 2) return 0xC0;
        return reply[1];
    }

    private static CipTagPath RemoveLastSegment(CipTagPath path)
    {
        if (path.Segments.Count > 0) path.Segments.RemoveAt(path.Segments.Count - 1);
        return path;
    }

    private void WriteAll(byte[] data) => _stream!.Write(data, 0, data.Length);

    private byte[] ReadPacket()
    {
        var header = ReadExact(CipConstants.EncapsulationHeaderSize);
        int length = header[2] | (header[3] << 8);
        if (length < 0 || length > 100_000)
            throw new IOException($"implausible SendRRData payload length {length}");
        if (length == 0) return header; // RegisterSession / UnregisterSession replies carry no payload
        var rest = ReadExact(length);
        var pkt = new byte[header.Length + rest.Length];
        Buffer.BlockCopy(header, 0, pkt, 0, header.Length);
        Buffer.BlockCopy(rest, 0, pkt, header.Length, rest.Length);
        return pkt;
    }

    private byte[] ReadExact(int count)
    {
        var buf = new byte[count];
        int read = 0;
        while (read < count)
        {
            int n = _stream!.Read(buf, read, count - read);
            if (n <= 0) throw new IOException("connection closed by peer");
            read += n;
        }
        return buf;
    }
}