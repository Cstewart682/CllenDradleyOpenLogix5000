using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using OpenLogix5000.Core.Execution;
using OpenLogix5000.Core.Model;

namespace OpenLogix5000.Core.Comm;

/// <summary>
/// In-process simulated PLC that speaks EtherNet/IP + CIP over TCP 44818 (or an ephemeral port
/// for tests) against a real <see cref="Project"/>: tag reads/writes go through <see cref="TagMemory"/>,
/// optional background scans run the real <see cref="ScanEngine"/>, and UDP ListIdentity answers
/// discovery. This is the offline "Go Online" target used by the smoke suite and the UI's
/// simulator mode; the same CIP services a real ControlLogix answers (Read/Write/Fragment/
/// MaskedEdit/TagList/Identity) are implemented here, following the wire formats verified in
/// CipConstants.
///
/// Wire-layout notes:
///  - TIMER on the wire (pylogix example 40, hardware-proven): status DINT @0 (EN bit31, TT bit30,
///    DN bit29), PRE @4, ACC @8. Internal layout is PRE@0/ACC@4/status byte@8 — converted here.
///  - COUNTER wire layout is INFERRED (CU31/CD30/DN29/OV28/UN27) — pending hardware verification.
///  - STRING on the wire: struct handle 0x0FCE, DINT LEN + 84 data bytes.
/// </summary>
public sealed class SimulatedPlcServer : IDisposable
{
    private readonly Project _project;
    private readonly TagMemory _memory;
    private readonly ScanEngine _engine;
    private readonly object _gate = new();       // guards memory + engine against the scan thread
    private readonly TcpListener _listener;
    private readonly UdpClient? _udp;
    private Thread? _acceptThread;
    private Thread? _udpThread;
    private Thread? _scanThread;
    private volatile bool _running;
    private int _nextSession;
    private IdentityInfo _identity;

    public int Port { get; }
    public int UdpPort { get; }
    public TagMemory Memory => _memory;
    public ScanEngine Engine => _engine;
    public bool RunEngine { get; set; }
    public IdentityInfo Identity => _identity;

    public SimulatedPlcServer(Project project, int port = 0)
    {
        _project = project;
        _memory = TagMemory.FromProject(project);
        _engine = new ScanEngine(project, _memory);
        _listener = new TcpListener(IPAddress.Loopback, port);
        _listener.Start();
        Port = ((IPEndPoint)_listener.LocalEndpoint).Port;

        var ctrl = project.Controller;
        _identity = new IdentityInfo
        {
            VendorId = 0x0001,          // Rockwell Automation
            ProductType = 14,
            ProductCode = 93,
            MajorRev = (byte)ctrl.MajorRevision,
            MinorRev = (byte)ctrl.MinorRevision,
            Status = 1,
            SerialNumber = (uint)(StringComparer.Ordinal.GetHashCode(ctrl.Name) & 0x7FFFFFFF),
            ProductName = Truncate("OpenLogix5000 Simulator", 32),
            StateText = "Idle",
        };

        // UDP identity listener on the same port number (best effort — tests may skip it).
        try
        {
            _udp = new UdpClient(Port);
            UdpPort = Port;
        }
        catch (SocketException)
        {
            _udp = null;
            UdpPort = -1;
        }
    }

    public void Start()
    {
        if (_running) return;
        _running = true;

        _acceptThread = new Thread(AcceptLoop) { IsBackground = true, Name = "SimPlc-Tcp" };
        _acceptThread.Start();

        if (_udp != null)
        {
            _udpThread = new Thread(UdpLoop) { IsBackground = true, Name = "SimPlc-Udp" };
            _udpThread.Start();
        }

        _scanThread = new Thread(ScanLoop) { IsBackground = true, Name = "SimPlc-Scan" };
        _scanThread.Start();
    }

    public void Stop()
    {
        _running = false;
        try { _listener.Stop(); } catch { }
        try { _udp?.Close(); } catch { }
    }

    public void Dispose() => Stop();

    // ------------------------------------------------------------------
    // Background loops
    // ------------------------------------------------------------------

    private void AcceptLoop()
    {
        while (_running)
        {
            TcpClient client;
            try { client = _listener.AcceptTcpClient(); }
            catch { break; }
            var t = new Thread(() => HandleConnection(client)) { IsBackground = true, Name = "SimPlc-Conn" };
            t.Start();
        }
    }

    private void UdpLoop()
    {
        try
        {
            while (_running && _udp != null)
            {
                var ep = new IPEndPoint(IPAddress.Any, 0);
                byte[] datagram = _udp.Receive(ref ep);
                if (datagram.Length >= 11 && datagram[0] == 0x63 && datagram[4] == 0xFA)
                {
                    _identity.StateText = RunEngine ? "Running" : "Idle";
                    var reply = EipProtocol.BuildIdentityResponse(_identity);
                    _udp.Send(reply, reply.Length, ep);
                }
            }
        }
        catch { /* listener closed */ }
    }

    private void ScanLoop()
    {
        while (_running)
        {
            if (RunEngine)
            {
                lock (_gate) { _engine.Scan(); }
                _identity.StateText = "Running";
            }
            Thread.Sleep(Math.Max(1, _engine.ScanSliceMs));
        }
    }

    // ------------------------------------------------------------------
    // TCP connection handling
    // ------------------------------------------------------------------

    private void HandleConnection(TcpClient client)
    {
        using (client)
        {
            var stream = client.GetStream();
            stream.ReadTimeout = 30000;
            try
            {
                while (_running)
                {
                    var header = ReadExact(stream, CipConstants.EncapsulationHeaderSize);
                    if (header == null) break;
                    int length = header[2] | (header[3] << 8);
                    byte[] payload = length > 0 ? ReadExact(stream, length) ?? Array.Empty<byte>() : Array.Empty<byte>();
                    var packet = new byte[header.Length + payload.Length];
                    Buffer.BlockCopy(header, 0, packet, 0, header.Length);
                    Buffer.BlockCopy(payload, 0, packet, header.Length, payload.Length);

                    ushort command = (ushort)(packet[0] | (packet[1] << 8));
                    uint session = EipProtocol.ParseSessionHandle(packet);
                    ulong context = ReadSenderContext(packet);

                    byte[] reply;
                    switch (command)
                    {
                        case CipConstants.CmdRegisterSession:
                            int handle = Interlocked.Increment(ref _nextSession);
                            reply = BuildHeaderReply(command, 0, (uint)handle, 0, context);
                            break;
                        case CipConstants.CmdUnregisterSession:
                            reply = BuildHeaderReply(command, 0, session, 0, context);
                            break;
                        case CipConstants.CmdSendRRData:
                        {
                            var cpf = EipProtocol.ExtractUdiPayload(packet.AsSpan(CipConstants.EncapsulationHeaderSize));
                            byte[] cipReply = DispatchCip(cpf);
                            reply = EipProtocol.BuildSendRrDataResponse(session, context, cipReply);
                            break;
                        }
                        default:
                            reply = BuildHeaderReply(command, 0, session, 0x0001, context); // invalid command
                            break;
                    }
                    stream.Write(reply, 0, reply.Length);
                }
            }
            catch { /* client disconnect */ }
        }
    }

    private static ulong ReadSenderContext(byte[] packet)
    {
        ulong ctx = 0;
        for (int i = 0; i < 8; i++) ctx |= (ulong)packet[12 + i] << (8 * i);
        return ctx;
    }

    private static byte[] BuildHeaderReply(ushort command, int payloadLength, uint session, uint status, ulong context)
    {
        var pkt = new byte[CipConstants.EncapsulationHeaderSize + payloadLength];
        pkt[0] = (byte)(command & 0xFF);
        pkt[1] = (byte)(command >> 8);
        pkt[2] = (byte)(payloadLength & 0xFF);
        pkt[3] = (byte)(payloadLength >> 8);
        pkt[4] = (byte)(session & 0xFF);
        pkt[5] = (byte)((session >> 8) & 0xFF);
        pkt[6] = (byte)((session >> 16) & 0xFF);
        pkt[7] = (byte)(session >> 24);
        pkt[8] = (byte)(status & 0xFF);
        pkt[9] = (byte)((status >> 8) & 0xFF);
        pkt[10] = (byte)((status >> 16) & 0xFF);
        pkt[11] = (byte)((status >> 24) & 0xFF);
        for (int i = 0; i < 8; i++) pkt[12 + i] = (byte)(context >> (8 * i));
        return pkt;
    }

    private static byte[]? ReadExact(NetworkStream stream, int count)
    {
        var buf = new byte[count];
        int read = 0;
        while (read < count)
        {
            int n;
            try { n = stream.Read(buf, read, count - read); }
            catch { return null; }
            if (n <= 0) return null;
            read += n;
        }
        return buf;
    }

    // ------------------------------------------------------------------
    // CIP dispatch
    // ------------------------------------------------------------------

    /// <summary>Update 71: public CIP message entry point. Dispatches one raw CIP request
    /// (service + path-size + IOI + payload, exactly what travels inside an EtherNet/IP
    /// SendRRData CPF item) to the tag/identity/logic-transfer services and returns the raw CIP
    /// reply. Lets transport-agnostic drivers (ControlNet/DeviceNet fieldbus sessions, remote
    /// adapters) reuse the identical CIP semantics over their own bus transport instead of
    /// duplicating the service stack.</summary>
    public byte[] HandleCipMessage(byte[] cipRequest) => DispatchCip(cipRequest);

    private byte[] DispatchCip(byte[] cip)
    {
        if (cip.Length < 2) return CipError(0x00, CipConstants.StatusInsufficientData);
        byte service = cip[0];
        int pathSize = cip[1];
        int ioiStart = 2;
        int ioiLen = pathSize * 2;
        if (ioiStart + ioiLen > cip.Length) return CipError(service, CipConstants.StatusInsufficientData);
        var ioi = cip[ioiStart..(ioiStart + ioiLen)];
        var rest = cip[(ioiStart + ioiLen)..];

        // Tag services (Read/Write/MaskedEdit/Fragment/TagList) travel on symbolic tag paths —
        // the leading segment is 0x91, not a class segment; the service code itself selects the
        // tag object. Class-qualified paths (0x20/0x21 first) route by class instead.
        bool isTagService = service is CipConstants.SvcReadTag or CipConstants.SvcWriteTag
            or CipConstants.SvcMaskedWrite or CipConstants.SvcReadTagFragment
            or CipConstants.SvcWriteTagFragment or CipConstants.SvcGetAllTagsAttributes;
        byte cipClass = ioi.Length >= 2 && (ioi[0] == CipConstants.SegClass8 || ioi[0] == CipConstants.SegClass16)
            ? ioi[1]
            : (byte)0xFF;

        lock (_gate)
        {
            if (isTagService)
            {
                return service switch
                {
                    CipConstants.SvcReadTag => HandleReadTag(service, ioi, rest, fragmented: false),
                    CipConstants.SvcReadTagFragment => HandleReadTag(service, ioi, rest, fragmented: true),
                    CipConstants.SvcWriteTag => HandleWriteTag(service, ioi, rest),
                    CipConstants.SvcMaskedWrite => HandleMaskedWrite(service, ioi, rest),
                    CipConstants.SvcGetAllTagsAttributes => HandleListTags(service, ioi, rest),
                    _ => CipError(service, CipConstants.StatusServiceNotSupported),
                };
            }

            return cipClass switch
            {
                CipConstants.ClsIdentity => service == CipConstants.SvcGetAttributeSingle
                    ? HandleGetAttribute(service, rest)
                    : CipError(service, CipConstants.StatusServiceNotSupported),
                CipConstants.ClsTagSymbol => CipError(service, CipConstants.StatusServiceNotSupported),
                CipConstants.ClsLogicTransfer => service switch
                {
                    CipConstants.SvcPullLogic => HandlePullLogic(service),
                    CipConstants.SvcPushLogic => HandlePushLogic(service, rest),
                    _ => CipError(service, CipConstants.StatusServiceNotSupported),
                },
                _ => CipError(service, CipConstants.StatusPathDestinationUnknown),
            };
        }
    }

    /// <summary>
    /// Resolve an IOI to a tag instance. Tries controller scope first (root = first symbolic);
    /// if unknown and a second symbolic exists, re-scopes: first symbolic = program name,
    /// second = tag inside it — the same resolution order a real controller's symbol object uses.
    /// </summary>
    private (TagInstance? Instance, TagRef Ref, string Error) ResolveIoi(byte[] ioi)
    {
        CipTagPath p;
        try { p = CipPathCodec.ParseIoi(ioi); }
        catch (FormatException ex) { return (null, default, ex.Message); }
        if (string.IsNullOrEmpty(p.RootName)) return (null, default, "empty path");

        // Attempt A: controller scope.
        var refA = CipPathCodec.FormatPath(p);
        var instA = _memory.Find("", p.RootName);
        if (instA != null)
        {
            try
            {
                var r = _memory.Resolve(refA, "");
                if (r.IsValid) return (r.Instance, r, "");
            }
            catch { /* fall through to program scope */ }
        }

        // Attempt B: program scope (first symbolic = program, second = tag).
        if (p.Segments.Count > 0 && p.Segments[0].Kind == CipPathSegment.Member)
        {
            var program = p.RootName;
            var child = new CipTagPath { RootName = p.Segments[0].Name };
            child.Segments.AddRange(p.Segments.Skip(1));
            var refB = CipPathCodec.FormatPath(child);
            var instB = _memory.Find(program, p.Segments[0].Name);
            if (instB != null)
            {
                try
                {
                    var r = _memory.Resolve(refB, program);
                    if (r.IsValid) return (r.Instance, r, "");
                }
                catch { }
            }
        }

        return (null, default, $"tag '{CipPathCodec.FormatPath(p)}' not found");
    }

    private byte[] HandleReadTag(byte service, byte[] ioi, byte[] rest, bool fragmented)
    {
        if (rest.Length < 2) return CipError(service, CipConstants.StatusInsufficientData);
        int elementCount = rest[0] | (rest[1] << 8);
        int byteOffset = 0;
        if (fragmented)
        {
            if (rest.Length < 6) return CipError(service, CipConstants.StatusInsufficientData);
            byteOffset = rest[0] | (rest[1] << 8) | (rest[2] << 16) | (rest[3] << 24);
            elementCount = rest[4] | (rest[5] << 8);
        }

        var (inst, tagRef, err) = ResolveIoi(ioi);
        if (inst == null || !tagRef.IsValid)
            return CipError(service, err.Contains("not found") ? CipConstants.StatusPathDestinationUnknown : CipConstants.StatusInvalidParameter);

        byte[] fullData = EncodeTagValue(inst, tagRef);
        if (fragmented)
        {
            int elemSize = ElementSize(inst.DataTypeName, inst.Data);
            if (byteOffset >= fullData.Length)
                return BuildReadReply(service, ioi, inst, Array.Empty<byte>(), elementCount, CipConstants.StatusSuccess);
            int chunk = Math.Min(Math.Min(elementCount * Math.Max(1, elemSize), 496), fullData.Length - byteOffset);
            bool more = byteOffset + chunk < fullData.Length;
            return BuildReadReply(service, ioi, inst, fullData[byteOffset..(byteOffset + chunk)], elementCount,
                more ? CipConstants.StatusFragmentation : CipConstants.StatusSuccess);
        }

        return BuildReadReply(service, ioi, inst, fullData, elementCount, CipConstants.StatusSuccess);
    }

    private byte[] HandleWriteTag(byte service, byte[] ioi, byte[] rest)
    {
        if (rest.Length < 4) return CipError(service, CipConstants.StatusInsufficientData);
        byte wireType = rest[0];
        int pos;
        ushort structHandle = 0;
        if (wireType == CipConstants.TypeStruct)
        {
            // Struct shape: [0xA0 @0][0x02 marker @1][handle u16 @2-3][count u16 @4-5][data @6...]
            if (rest.Length < 6) return CipError(service, CipConstants.StatusInsufficientData);
            structHandle = (ushort)(rest[2] | (rest[3] << 8));
            pos = 4;
        }
        else
        {
            // Atomic shape: [type u8 @0][reserved u8 @1][count u16 @2-3][data @4...]
            pos = 2;
        }

        var (inst, tagRef, err) = ResolveIoi(ioi);
        if (inst == null || !tagRef.IsValid)
            return CipError(service, err.Contains("not found") ? CipConstants.StatusPathDestinationUnknown : CipConstants.StatusInvalidParameter);

        if (pos + 2 > rest.Length) return CipError(service, CipConstants.StatusInsufficientData);
        pos += 2; // skip element count (whole-tag writes assumed)
        if (pos >= rest.Length) return CipError(service, CipConstants.StatusInsufficientData);
        var data = rest[pos..];

        bool ok = ApplyTagValue(inst, tagRef, wireType, structHandle, data);
        return ok ? BuildWriteReply(service) : CipError(service, CipConstants.StatusInvalidParameter);
    }

    private byte[] HandleMaskedWrite(byte service, byte[] ioi, byte[] rest)
    {
        // [ioiType u8][reserved u8][byteCount u16][mask...][add...]
        if (rest.Length < 6) return CipError(service, CipConstants.StatusInsufficientData);
        int byteCount = rest[2] | (rest[3] << 8);
        if (rest.Length < 4 + byteCount * 2) return CipError(service, CipConstants.StatusInsufficientData);
        var mask = rest[4..(4 + byteCount)];
        var add = rest[(4 + byteCount)..(4 + byteCount * 2)];

        var (inst, tagRef, err) = ResolveIoi(ioi);
        if (inst == null || !tagRef.IsValid)
            return CipError(service, err.Contains("not found") ? CipConstants.StatusPathDestinationUnknown : CipConstants.StatusInvalidParameter);

        int offset = tagRef.Offset;
        if (offset + byteCount > inst.Data.Length) return CipError(service, CipConstants.StatusInvalidParameter);
        for (int i = 0; i < byteCount; i++)
        {
            byte old = inst.Data[offset + i];
            inst.Data[offset + i] = (byte)((old & ~mask[i]) | (add[i] & mask[i]));
        }
        return BuildSimpleReply((byte)(service | 0x80), CipConstants.StatusSuccess);
    }

    private byte[] HandleListTags(byte service, byte[] ioi, byte[] rest)
    {
        if (rest.Length < 2) return CipError(service, CipConstants.StatusInsufficientData);
        // Determine scope: a leading symbolic "PROGRAM:name" targets one program; else controller.
        string? scope = null;
        if (ioi.Length >= 2 && ioi[0] == CipConstants.SegSymbolic)
        {
            int len = ioi[1];
            if (ioi.Length >= 2 + len)
            {
                var seg = Encoding.ASCII.GetString(ioi, 2, len);
                if (seg.StartsWith("PROGRAM:", StringComparison.Ordinal))
                    scope = seg["PROGRAM:".Length..];
            }
        }

        var entries = new List<byte[]>();
        int syntheticInstance = 1;
        foreach (var inst in _memory.Instances)
        {
            if (scope != null && !string.Equals(inst.Scope, scope, StringComparison.Ordinal)) continue;
            if (scope == null && inst.Scope.Length != 0) continue; // controller listing = controller tags

            ushort cipType = CipConstants.CipTypeFor(inst.DataTypeName);
            ushort elemLen = (ushort)ElementSize(inst.DataTypeName, inst.Data);
            var dims = new int[3];
            if (inst.Dimensions.Length > 0)
            {
                for (int d = 0; d < Math.Min(3, inst.Dimensions.Length); d++) dims[d] = inst.Dimensions[d];
            }
            else dims[0] = 1;

            var nameBytes = Encoding.ASCII.GetBytes(inst.Name);
            var entry = new List<byte>();
            entry.AddRange(BitConverter.GetBytes((uint)syntheticInstance++));
            entry.AddRange(BitConverter.GetBytes(cipType));
            entry.AddRange(BitConverter.GetBytes(elemLen));
            for (int d = 0; d < 3; d++) entry.AddRange(BitConverter.GetBytes(dims[d]));
            entry.AddRange(BitConverter.GetBytes((ushort)nameBytes.Length));
            entry.AddRange(nameBytes);
            if (nameBytes.Length % 2 != 0) entry.Add(0x00);
            if (cipType == CipConstants.TypeStruct)
            {
                // Struct entries carry the struct handle first (the real service's handle
                // attribute), then an extra string field: the UDT name for UDT instances
                // (empty for STRING/TIMER/COUNTER/system structures).
                entry.AddRange(BitConverter.GetBytes(WireValueCodec.StructHandleFor(inst.DataTypeName)));
                var ext = CipConstants.IsUdtInstance(inst.DataTypeName)
                    ? Encoding.ASCII.GetBytes(inst.DataTypeName)
                    : Array.Empty<byte>();
                entry.AddRange(BitConverter.GetBytes((ushort)ext.Length));
                entry.AddRange(ext);
                if (ext.Length % 2 != 0) entry.Add(0x00);
            }
            entries.Add(entry.ToArray());
        }

        var body = new List<byte> { (byte)(service | 0x80), CipConstants.StatusSuccess, 0x00 };
        body.AddRange(BitConverter.GetBytes((ushort)entries.Count));
        foreach (var e in entries) body.AddRange(e);
        return body.ToArray();
    }

    private byte[] HandleGetAttribute(byte service, byte[] rest)
    {
        if (rest.Length < 1) return CipError(service, CipConstants.StatusInsufficientData);
        byte attr = rest[0];
        byte[] data = attr switch
        {
            1 => BitConverter.GetBytes((ushort)0x0001),          // Vendor ID
            7 => new[] { (byte)_identity.MajorRev, (byte)_identity.MinorRev }, // Revision
            _ => Array.Empty<byte>(),
        };
        if (data.Length == 0) return CipError(service, CipConstants.StatusAttributeNotSettable2);
        return BuildSimpleReply((byte)(service | 0x80), CipConstants.StatusSuccess, data);
    }

    // ------------------------------------------------------------------
    // Value encode/decode (internal TagMemory layout <-> CIP wire layout)
    // ------------------------------------------------------------------

    private byte[] EncodeTagValue(TagInstance inst, TagRef r)
    {
        switch (inst.DataTypeName.Trim().ToUpperInvariant())
        {
            case "STRING" when inst.Dimensions.Length == 0:
            {
                var (len, text) = _memory.GetString(r);
                var wire = new byte[4 + 84];
                Buffer.BlockCopy(BitConverter.GetBytes(len), 0, wire, 0, 4);
                var textBytes = Encoding.ASCII.GetBytes(text);
                Buffer.BlockCopy(textBytes, 0, wire, 4, Math.Min(84, textBytes.Length));
                return wire;
            }
            case "TIMER" when inst.Dimensions.Length > 0:
                return WireValueCodec.StructArrayToWire(inst.Data, inst.Data.Length / 12, isTimer: true);
            case "COUNTER" when inst.Dimensions.Length > 0:
                return WireValueCodec.StructArrayToWire(inst.Data, inst.Data.Length / 12, isTimer: false);
            case "TIMER":
                return TimerToWire(inst.Data, r.Offset);
            case "COUNTER":
                return CounterToWire(inst.Data, r.Offset);
            case "BOOL" when inst.Dimensions.Length > 0:
                // ControlLogix wire form: one 32-bit word per BOOL element (libplctag/ab_server).
                return WireValueCodec.PackBoolArray(inst.Data, inst.Data.Length);
            case "STRING" when inst.Dimensions.Length > 0:
                // STRING[N] wire = contiguous 88-byte elements, which is already the internal layout.
                return (byte[])inst.Data.Clone();
            default:
            {
                int size = r.Size > 0 ? r.Size : inst.Data.Length - r.Offset;
                var data = new byte[size];
                Buffer.BlockCopy(inst.Data, r.Offset, data, 0, size);
                return data;
            }
        }
    }

    private bool ApplyTagValue(TagInstance inst, TagRef r, byte wireType, ushort structHandle, byte[] data)
    {
        switch (inst.DataTypeName.Trim().ToUpperInvariant())
        {
            case "STRING" when inst.Dimensions.Length == 0:
            {
                if (data.Length < 4) return false;
                int len = BitConverter.ToInt32(data, 0);
                if (len < 0 || len > 82) len = Math.Min(len, 82);
                var text = Encoding.ASCII.GetString(data, 4, Math.Min(len, data.Length - 4));
                _memory.SetString(r, text);
                return true;
            }
            case "TIMER" when inst.Dimensions.Length > 0:
            case "COUNTER" when inst.Dimensions.Length > 0:
            {
                int count = inst.Data.Length / 12;
                if (data.Length < count * 12) return false;
                bool isTimer = inst.DataTypeName.Trim().Equals("TIMER", StringComparison.OrdinalIgnoreCase);
                var elem = new byte[12];
                for (int i = 0; i < count; i++)
                {
                    Buffer.BlockCopy(data, i * 12, elem, 0, 12);
                    if (isTimer) WireToTimer(elem, inst.Data, i * 12);
                    else WireToCounter(elem, inst.Data, i * 12);
                }
                return true;
            }
            case "TIMER":
                if (data.Length < 12) return false;
                WireToTimer(data, inst.Data, r.Offset);
                return true;
            case "BOOL" when inst.Dimensions.Length > 0:
                WireValueCodec.UnpackBoolArray(data, inst.Data, inst.Data.Length);
                return true;
            case "STRING" when inst.Dimensions.Length > 0:
                // STRING[N] internal layout matches the wire (contiguous 88-byte elements),
                // so the payload copies straight into the instance data.
                if (data.Length < inst.Data.Length) return false;
                Buffer.BlockCopy(data, 0, inst.Data, 0, inst.Data.Length);
                return true;
            case "COUNTER":
                if (data.Length < 12) return false;
                WireToCounter(data, inst.Data, r.Offset);
                return true;
            default:
            {
                int size = Math.Min(data.Length, inst.Data.Length - r.Offset);
                if (size <= 0) return false;
                Buffer.BlockCopy(data, 0, inst.Data, r.Offset, size);
                return true;
            }
        }
    }

    /// <summary>Internal TIMER (PRE@0, ACC@4, status byte@8: EN b0/TT b1/DN b2) → wire (status DINT @0: EN31/TT30/DN29, PRE@4, ACC@8).</summary>
    private static byte[] TimerToWire(byte[] internalData, int offset) =>
        WireValueCodec.TimerInternalToWire(internalData, offset);

    private static void WireToTimer(byte[] wire, byte[] internalData, int offset)
    {
        int statusWord = BitConverter.ToInt32(wire, 0);
        byte status = 0;
        if ((statusWord & (1 << 31)) != 0) status |= 0x01; // EN
        if ((statusWord & (1 << 30)) != 0) status |= 0x02; // TT
        if ((statusWord & (1 << 29)) != 0) status |= 0x04; // DN
        Buffer.BlockCopy(wire, 4, internalData, offset, 4);     // PRE
        Buffer.BlockCopy(wire, 8, internalData, offset + 4, 4); // ACC
        if (offset + 8 < internalData.Length) internalData[offset + 8] = status;
    }

    /// <summary>Internal COUNTER (status byte@8: DN b0/OV b1/UN b2/CU b3/CD b4) → wire (CU31/CD30/DN29/OV28/UN27 — inferred).</summary>
    private static byte[] CounterToWire(byte[] internalData, int offset) =>
        WireValueCodec.CounterInternalToWire(internalData, offset);

    private static void WireToCounter(byte[] wire, byte[] internalData, int offset)
    {
        int statusWord = BitConverter.ToInt32(wire, 0);
        byte status = 0;
        if ((statusWord & (1 << 31)) != 0) status |= 0x08; // CU
        if ((statusWord & (1 << 30)) != 0) status |= 0x10; // CD
        if ((statusWord & (1 << 29)) != 0) status |= 0x01; // DN
        if ((statusWord & (1 << 28)) != 0) status |= 0x02; // OV
        if ((statusWord & (1 << 27)) != 0) status |= 0x04; // UN
        Buffer.BlockCopy(wire, 4, internalData, offset, 4);     // PRE
        Buffer.BlockCopy(wire, 8, internalData, offset + 4, 4); // ACC
        if (offset + 8 < internalData.Length) internalData[offset + 8] = status;
    }

    private static int ElementSize(string dataTypeName, byte[] instanceData)
    {
        switch (dataTypeName.Trim().ToUpperInvariant())
        {
            case "STRING": return CipConstants.StringTotalBytes; // 88
            case "TIMER":
            case "COUNTER": return 12;
            case "BOOL": return instanceData.Length > 1 ? 4 : 1; // BOOL[N] wire = one DWORD per element
            case "SINT":
            case "USINT":
            case "BYTE": return 1;
            case "INT":
            case "UINT":
            case "WORD": return 2;
            case "DINT":
            case "UDINT":
            case "DWORD":
            case "REAL": return 4;
            case "LINT":
            case "LWORD":
            case "LREAL": return 8;
            default: return Math.Max(1, instanceData.Length); // UDT: whole instance
        }
    }

    // ------------------------------------------------------------------
    // Reply builders
    // ------------------------------------------------------------------

    private byte[] BuildReadReply(byte service, byte[] ioi, TagInstance inst, byte[] data, int elementCount, byte status)
    {
        var nameBytes = Encoding.ASCII.GetBytes(CipPathCodec.FormatPath(new CipTagPath { RootName = inst.Name }));
        var body = new List<byte> { (byte)(service | 0x80), status, 0x00 };
        body.Add((byte)nameBytes.Length);
        body.AddRange(nameBytes);
        if (nameBytes.Length % 2 != 0) body.Add(0x00);

        string typeName = inst.DataTypeName.Trim().ToUpperInvariant();
        if (typeName is "STRING" or "TIMER" or "COUNTER" || CipConstants.IsStructType(typeName) || CipConstants.IsUdtInstance(inst.DataTypeName))
        {
            ushort handle = typeName switch
            {
                "STRING" => CipConstants.StringStructHandle,
                "TIMER" => CipConstants.TimerStructHandle,
                "COUNTER" => CipConstants.CounterStructHandle,
                _ => 0x0000, // UDT instances + system structures: simulator handle 0
            };
            body.Add((byte)CipConstants.TypeStruct);
            body.Add(0x02);
            body.AddRange(BitConverter.GetBytes(handle));
            body.AddRange(BitConverter.GetBytes((ushort)1));
            body.AddRange(data);
        }
        else
        {
            byte type = (byte)(CipConstants.CipTypeFor(typeName) & 0xFF);
            body.Add(type);
            body.Add(0x00); // reserved
            body.AddRange(BitConverter.GetBytes((ushort)elementCount));
            body.AddRange(data);
        }
        return body.ToArray();
    }

    private static byte[] BuildWriteReply(byte service) =>
        BuildSimpleReply((byte)(service | 0x80), CipConstants.StatusSuccess);

    /// <summary>Logic transfer (class 0x6D): hand the running project's logic to the client.</summary>
    private byte[] HandlePullLogic(byte service) =>
        BuildSimpleReply((byte)(service | 0x80), CipConstants.StatusSuccess,
            System.Text.Encoding.UTF8.GetBytes(LogicTransferJson.Serialize(_project)));

    /// <summary>Logic transfer (class 0x6D): replace this project's routine bodies in place; the
    /// live ScanEngine walks the model every scan, so new logic runs without a rebuild. Tags the
    /// payload declares are added to memory too (existing instances are untouched).</summary>
    private byte[] HandlePushLogic(byte service, byte[] rest)
    {
        try
        {
            LogicTransferJson.Apply(_project, System.Text.Encoding.UTF8.GetString(rest), out _);
            SyncMemoryWithProject();
            return BuildSimpleReply((byte)(service | 0x80), CipConstants.StatusSuccess);
        }
        catch (Exception ex)
        {
            return BuildSimpleReply((byte)(service | 0x80), CipConstants.StatusInvalidParameter,
                System.Text.Encoding.UTF8.GetBytes(ex.Message));
        }
    }

    /// <summary>Create memory instances for any project tags that appeared after startup
    /// (logic-push can declare new tags). Idempotent — existing instances are skipped.</summary>
    private void SyncMemoryWithProject()
    {
        foreach (var tag in _project.Controller.ControllerTags) _memory.CreateInstance("", tag);
        foreach (var prog in _project.Controller.AllPrograms)
            foreach (var tag in prog.Tags) _memory.CreateInstance(prog.Name, tag);
    }

    private static byte[] BuildSimpleReply(byte service, byte status, byte[]? data = null)
    {
        var body = new List<byte> { service, status, 0x00 };
        if (data != null) body.AddRange(data);
        return body.ToArray();
    }

    private static byte[] CipError(byte service, byte status) =>
        BuildSimpleReply((byte)(service | 0x80), status);

    private static string Truncate(string text, int max) => text.Length <= max ? text : text[..max];
}