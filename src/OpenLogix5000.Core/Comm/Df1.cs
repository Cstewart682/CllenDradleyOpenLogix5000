using System.IO.Ports;

namespace OpenLogix5000.Core.Comm;

/// <summary>Raised for DF1 link-level failures (NAK exhaustion, timeouts, bad frames, PLC error status).</summary>
public sealed class Df1Exception(string message) : Exception(message);

/// <summary>DF1 file-type codes (RM516 ch. 7). Only integer files are modeled.</summary>
public static class Df1FileTypes
{
    public const byte Integer = 0x89;
}

/// <summary>Serial parity options. The RSLinx RS-232 DF1 driver offers None/Odd/Even;
/// Mark/Space exist for completeness of the underlying SerialPort mapping.</summary>
public enum Df1Parity { None, Odd, Even, Mark, Space }

/// <summary>DF1 error checking: BCC or CRC (RM516 ch. 5).</summary>
public enum Df1ErrorCheck { Bcc, Crc }

/// <summary>
/// Serial DF1 driver parameters, mirroring the configuration surface of RSLinx's AB_DF1.DRV /
/// "Configure an RS-232 DF1 driver" dialog: port, node address, baud rate, parity, stop bits,
/// error checking (BCC/CRC), full/half duplex, retry budget and response timeout.
/// </summary>
public sealed class Df1DriverConfig
{
    public string PortName { get; set; } = "COM1";
    public int BaudRate { get; set; } = 19200;
    public Df1Parity Parity { get; set; } = Df1Parity.None;

    /// <summary>Stop bits: 1, 1.5 or 2. "Basic DF1 protocol generally uses 1" (RM516/RSLinx).</summary>
    public double StopBits { get; set; } = 1.0;

    /// <summary>BCC or CRC, matched to the DF1 device on the link.</summary>
    public Df1ErrorCheck ErrorCheck { get; set; } = Df1ErrorCheck.Crc;

    /// <summary>DF1 retry budget before the session gives up.</summary>
    public int MaxDf1Retries { get; set; } = 2;

    /// <summary>Node address of the PLC on the DF1 network (station number).</summary>
    public byte StationAddress { get; set; } = 0;

    /// <summary>Source address used by the master side of the link.</summary>
    public byte MasterAddress { get; set; } = 0;

    /// <summary>True = full duplex, false = half duplex.</summary>
    public bool FullDuplex { get; set; } = true;

    /// <summary>Response timeout per attempt, milliseconds.</summary>
    public int ResponseTimeoutMs { get; set; } = 1000;

    public static readonly int[] CommonBaudRates = { 1200, 2400, 4800, 9600, 19200, 38400, 57600, 115200 };

    public string Describe() =>
        $"{PortName} @{BaudRate} {Parity} {StopBits:0.#} stop {(ErrorCheck == Df1ErrorCheck.Crc ? "CRC" : "BCC")} " +
        $"node {StationAddress} {(FullDuplex ? "full" : "half")}-duplex";
}

/// <summary>
/// CRC-16, reflected bitwise form, exactly as publication 1770-RM516 (DF1 Protocol and Command
/// Set) prescribes: register cleared at frame start, each byte XORed into the low eight bits,
/// then eight right shifts inserting 0s at the left, XORing with the reflected constant 0xA001
/// (reflected form of X^16+X^15+X^2+X^0 = 0x8005) whenever a 1 is shifted out; transmitted low
/// byte first. This is CRC-16/ARC (check value 0xBB3D for "123456789").
/// </summary>
public sealed class Df1Crc16(ushort poly, ushort init)
{
    public ushort Compute(ReadOnlySpan<byte> data)
    {
        ushort crc = init;
        foreach (byte b in data)
        {
            crc ^= b;
            for (int i = 0; i < 8; i++)
                crc = (crc & 1) != 0 ? (ushort)((crc >> 1) ^ poly) : (ushort)(crc >> 1);
        }
        return crc;
    }
}

/// <summary>
/// DF1 full-duplex wire constants and PCCC-style command codes.
///
/// PROVENANCE (carried from the predecessor OpenLogix driver, verified against publication
/// 1770-RM516 "DF1 Protocol and Command Set"):
///   - frame: DLE STX (10 02) ... DLE ETX (10 03) ... check bytes (ch. 5, fig 5-3);
///   - DLE double-stuffing: data value 10h is sent as DLE DLE, only one DLE counts toward the
///     check; the check byte itself is never stuffed (ch. 5-4/5-5);
///   - CRC-16 coverage: link-layer data bytes + the ETX byte, DLEs excluded (ch. 5-6);
///   - BCC: 2's complement of the mod-256 sum of the bytes between DLE STX and DLE ETX
///     (ch. 5-4);
///   - packet: DST SRC CMD FNC STS TNS(lo,hi) then command fields (ch. 6-2..6-8); replies
///     interchange DST/SRC and set CMD bit 6 (0x40) (ch. 6-4/6-5);
///   - commands: protected typed logical read 0F/A2 and write 0F/AA (ch. 7-17/7-18, SLC 500
///     family — the MicroLogix instruction family), echo 06/00, change mode 0F/3A,
///     enter/exit download mode 07/04, 07/05.
/// Remaining assumption, flagged for the first hardware session: the byte order of the
/// address/size fields inside the typed-logical packet (manual figures extract ambiguously);
/// field presence and codes are verified, intra-field ordering follows standard SLC layout.
/// </summary>
public sealed class Df1WireProfile
{
    // -- control symbols (RM516 ch. 1 glossary / ch. 4) -----------------------------------------
    public byte Stx { get; init; } = 0x02;   // DLE STX opens a frame
    public byte Etx { get; init; } = 0x03;   // DLE ETX closes the data field
    public byte Dle { get; init; } = 0x10;   // escape/control prefix
    public byte Ack { get; init; } = 0x06;   // DLE ACK
    public byte Nak { get; init; } = 0x15;   // DLE NAK
    public byte Enq { get; init; } = 0x05;   // DLE ENQ

    // -- CRC: RM516 ch. 5-6, reflected engine, init 0 (CRC-16/ARC) -------------------------------
    public ushort CrcPolynomial { get; init; } = 0xA001;
    public ushort CrcInitial { get; init; } = 0x0000;

    // -- command codes (RM516 ch. 7 tables; reply = CMD | 0x40) ----------------------------------
    public byte CmdTypedLogicalRead { get; init; } = 0x0F;  // FNC A2
    public byte FncTypedLogicalRead { get; init; } = 0xA2;
    public byte CmdTypedLogicalWrite { get; init; } = 0x0F; // FNC AA
    public byte FncTypedLogicalWrite { get; init; } = 0xAA;
    public byte CmdEcho { get; init; } = 0x06;              // FNC 00
    public byte FncEcho { get; init; } = 0x00;
    public byte CmdChangeMode { get; init; } = 0x0F;        // FNC 3A
    public byte FncChangeMode { get; init; } = 0x3A;
    public byte CmdEnterDownloadMode { get; init; } = 0x07; // FNC 04
    public byte FncEnterDownloadMode { get; init; } = 0x04;
    public byte CmdExitDownloadMode { get; init; } = 0x07;  // FNC 05
    public byte FncExitDownloadMode { get; init; } = 0x05;

    /// <summary>Reply CMD bit: RM516 ch. 6-5 (reply message = command code + 0x40).</summary>
    public byte ReplyFlag { get; init; } = 0x40;

    /// <summary>Constants verified against 1770-RM516; field-order risks still flagged below.</summary>
    public bool Verified { get; init; } = true;

    public static Df1WireProfile TestProfile() => new();

    public Df1Crc16 Crc() => new(CrcPolynomial, CrcInitial);

    /// <summary>Facts still awaiting a hardware capture (not spec gaps, ordering/behavior risks).</summary>
    public static IReadOnlyList<string> PendingHardwareConfirmation { get; } = new[]
    {
        "Byte order of address/size fields inside the typed-logical packet (codes/fields verified; order per standard SLC layout)",
        "DLE ACK-then-reply sequencing on the real link (manual flowcharts show ACK and reply as separate symbols)",
        "MicroLogix 1400 deviations from the SLC 500 command set (manual tables cover SLC 500 family)",
    };
}

/// <summary>A byte-oriented communication link: a real serial port or an in-process simulation.</summary>
public interface ICommTransport : IDisposable
{
    string Description { get; }
    bool IsOpen { get; }
    void Open();
    void Close();
    /// <summary>Reads up to <paramref name="count"/> bytes, waiting at most
    /// <paramref name="timeoutMs"/>; returns the byte count read (0 on timeout).</summary>
    int Read(byte[] buffer, int offset, int count, int timeoutMs);
    void Write(byte[] data);
}

/// <summary>Real serial link over System.IO.Ports (RS-232/CFC port, or a USB programming port
/// that enumerates as a serial device).</summary>
public sealed class SerialTransport(Df1DriverConfig config) : ICommTransport
{
    private readonly SerialPort _port = new(config.PortName)
    {
        BaudRate = config.BaudRate,
        Parity = ToParity(config.Parity),
        DataBits = 8,
        StopBits = ToStopBits(config.StopBits),
        ReadTimeout = config.ResponseTimeoutMs,
        WriteTimeout = config.ResponseTimeoutMs,
    };

    private static StopBits ToStopBits(double s) => s switch
    {
        1.0 => StopBits.One,
        1.5 => StopBits.OnePointFive,
        2.0 => StopBits.Two,
        _ => throw new ArgumentOutOfRangeException(nameof(s)),
    };

    private static Parity ToParity(Df1Parity p) => p switch
    {
        Df1Parity.None => Parity.None,
        Df1Parity.Odd => Parity.Odd,
        Df1Parity.Even => Parity.Even,
        Df1Parity.Mark => Parity.Mark,
        Df1Parity.Space => Parity.Space,
        _ => throw new ArgumentOutOfRangeException(nameof(p)),
    };

    public string Description => config.Describe();
    public bool IsOpen => _port.IsOpen;
    public void Open() => _port.Open();
    public void Close() { if (_port.IsOpen) _port.Close(); }

    public int Read(byte[] buffer, int offset, int count, int timeoutMs)
    {
        _port.ReadTimeout = timeoutMs;
        try { return _port.Read(buffer, offset, count); }
        catch (TimeoutException) { return 0; }
    }

    public void Write(byte[] data) => _port.Write(data, 0, data.Length);
    public void Dispose() => _port.Dispose();
}

/// <summary>A DF1 application-layer message packet (RM516 ch. 6): DST SRC CMD FNC STS TNS then
/// command-specific fields.</summary>
public readonly record struct Df1Packet(byte Dst, byte Src, byte Cmd, byte Fnc, byte Sts, ushort Tns, byte[] Data)
{
    /// <summary>True when STS indicates an extended status byte follows (RM516 ch. 6-5).</summary>
    public bool HasExtSts => Sts == 0xF0;
    public byte ExtSts => HasExtSts && Data.Length > 0 ? Data[0] : (byte)0;
    /// <summary>Command payload with the EXT STS byte removed (STS == 0xF0 case).</summary>
    public byte[] PayloadWithoutExtSts => HasExtSts ? Data[1..] : Data;
}

/// <summary>A single DF1 frame as parsed off the wire.</summary>
public readonly record struct Df1ParsedFrame(byte Dst, byte Src, byte Cmd, byte Fnc, byte Sts, ushort Tns, byte[] Data);

/// <summary>
/// DF1 full-duplex frame build/parse per publication 1770-RM516: DLE STX, DLE-double-stuffed
/// packet bytes, DLE ETX, then the check field (CRC-16 low byte first, or a single BCC byte).
/// CRC coverage is the packet bytes plus the ETX byte; BCC coverage is the packet bytes only
/// (ch. 5-4/5-6). The check field itself is never stuffed.
/// </summary>
public static class Df1FrameCodec
{
    /// <summary>Wraps an application packet into a wire frame for the configured check type.</summary>
    public static byte[] BuildFrame(Df1WireProfile p, Df1DriverConfig cfg, byte[] packet)
    {
        var wire = new List<byte>(packet.Length + 8) { p.Dle, p.Stx };
        foreach (byte b in packet)
        {
            wire.Add(b);
            if (b == p.Dle) wire.Add(p.Dle);   // double-stuff (RM516 5-4/5-5)
        }
        wire.Add(p.Dle);
        wire.Add(p.Etx);

        byte checkLo;
        byte? checkHi = null;
        if (cfg.ErrorCheck == Df1ErrorCheck.Crc)
        {
            var cov = new byte[packet.Length + 1];
            Array.Copy(packet, 0, cov, 0, packet.Length);
            cov[^1] = p.Etx;                   // CRC covers data + ETX (RM516 5-6)
            ushort crc = p.Crc().Compute(cov);
            checkLo = (byte)(crc & 0xFF);      // low byte first (RM516 5-6)
            checkHi = (byte)(crc >> 8);
        }
        else
        {
            int sum = 0;
            foreach (byte b in packet) sum += b;          // BCC excludes ETX (RM516 5-4)
            checkLo = (byte)((0x100 - (sum & 0xFF)) & 0xFF);   // 2's complement
        }

        wire.Add(checkLo);
        if (checkHi is byte h) wire.Add(h);
        return wire.ToArray();
    }

    /// <summary>Builds a frame from DST/SRC/CMD/FNC/STS/TNS plus command fields.</summary>
    public static byte[] BuildFrame(Df1WireProfile p, Df1DriverConfig cfg, byte dst, byte src,
        byte cmd, byte fnc, byte sts, ushort tns, byte[] commandFields)
    {
        var packet = new List<byte>(16 + commandFields.Length)
        {
            dst, src, cmd, fnc, sts, (byte)(tns & 0xFF), (byte)(tns >> 8),
        };
        packet.AddRange(commandFields);
        return BuildFrame(p, cfg, packet.ToArray());
    }

    /// <summary>Parses one frame starting at <paramref name="start"/>; on success returns true
    /// and reports the consumed length. Validates the check field and un-stuffs DLE pairs.</summary>
    public static bool TryParseFrame(Df1WireProfile p, Df1DriverConfig cfg, byte[] buf, int len,
        int start, out Df1ParsedFrame frame, out int consumed)
    {
        frame = default;
        consumed = 0;
        int i = start;
        if (i + 1 >= len || buf[i] != p.Dle || buf[i + 1] != p.Stx) return false;
        i += 2;

        var logical = new List<byte>(len - i);
        bool closed = false;
        while (i < len)
        {
            byte b = buf[i];
            if (b != p.Dle) { logical.Add(b); i++; continue; }
            if (i + 1 >= len) return false;
            byte next = buf[i + 1];
            if (next == p.Dle) { logical.Add(p.Dle); i += 2; continue; }
            if (next == p.Etx) { closed = true; i += 2; break; }
            return false;   // unexpected control symbol inside the frame
        }
        if (!closed) return false;

        int checkLen = cfg.ErrorCheck == Df1ErrorCheck.Crc ? 2 : 1;
        if (i + checkLen > len) return false;
        if (cfg.ErrorCheck == Df1ErrorCheck.Crc)
        {
            var cov = new byte[logical.Count + 1];
            Array.Copy(logical.ToArray(), 0, cov, 0, logical.Count);
            cov[^1] = p.Etx;
            ushort expect = p.Crc().Compute(cov);
            if (buf[i] != (byte)(expect & 0xFF) || buf[i + 1] != (byte)(expect >> 8)) return false;
            i += 2;
        }
        else
        {
            int sum = 0;
            foreach (byte b in logical) sum += b;
            if (buf[i] != (byte)((0x100 - (sum & 0xFF)) & 0xFF)) return false;
            i += 1;
        }

        consumed = i - start;
        if (logical.Count < 7) return false;
        frame = new Df1ParsedFrame(logical[1], logical[0], logical[2], logical[3], logical[4],
            (ushort)(logical[5] | (logical[6] << 8)), logical[7..].ToArray());
        return true;
    }

    /// <summary>Locates the next DLE STX at or after <paramref name="start"/>.</summary>
    public static int FindFrameStart(byte[] buf, int len, int start, byte dle, byte stx)
    {
        for (int i = start; i + 1 < len; i++)
            if (buf[i] == dle && buf[i + 1] == stx) return i;
        return -1;
    }
}

/// <summary>
/// An in-process MicroLogix stand-in: word memory plus DF1 full-duplex frame handling per the
/// wire profile and the RM516 typed-logical commands. Lets the whole session stack be debugged
/// without hardware; conformance to a real processor still awaits the first capture session.
/// </summary>
public sealed class Df1SimulatedPlc(Df1WireProfile profile)
{
    private readonly Dictionary<(int File, int Element), short> _words = new();

    public void Seed(int file, int element, short[] values)
    {
        for (int i = 0; i < values.Length; i++) _words[(file, element + i)] = values[i];
    }

    /// <summary>One RM516 address field: a byte, or 0xFF + 16-bit little-endian above 254.</summary>
    private static bool TryReadAddressField(byte[] buf, ref int at, out int value)
    {
        value = 0;
        if (at >= buf.Length) return false;
        byte first = buf[at]; at++;
        if (first != 0xFF) { value = first; return true; }
        if (at + 2 > buf.Length) return false;
        value = buf[at] | (buf[at + 1] << 8);
        at += 2;
        return true;
    }

    public short[] Read(int file, int element, int count)
    {
        var v = new short[count];
        for (int i = 0; i < count; i++)
            if (!_words.TryGetValue((file, element + i), out short w))
                throw new Df1Exception($"simulated PLC has no word at file {file}:{element + i}");
            else v[i] = w;
        return v;
    }

    public void Write(int file, int element, short[] values)
    {
        for (int i = 0; i < values.Length; i++) _words[(file, element + i)] = values[i];
    }

    /// <summary>Processes one inbound frame; returns DLE ACK followed by the reply frame, or a
    /// bare DLE NAK when the frame is malformed or the command is unsupported.</summary>
    public byte[] OnFrame(byte[] frame, Df1DriverConfig cfg)
    {
        if (!Df1FrameCodec.TryParseFrame(profile, cfg, frame, frame.Length, 0, out var pf, out _))
            return new byte[] { profile.Dle, profile.Nak };
        if (pf.Cmd != profile.CmdTypedLogicalRead && pf.Cmd != profile.CmdTypedLogicalWrite)
            return new byte[] { profile.Dle, profile.Nak };

        // Typed-logical address fields: FileNo FileType EleNo S/EleNo SizeLo SizeHi (+data).
        // Address fields are one byte, or 0xFF + 16-bit LE above 254 (RM516 7-17/7-18).
        byte[] d = pf.Data;
        if (d.Length < 6) return new byte[] { profile.Dle, profile.Nak };
        int at = 0;
        if (!TryReadAddressField(d, ref at, out int fileNo)) return new byte[] { profile.Dle, profile.Nak };
        if (at >= d.Length) return new byte[] { profile.Dle, profile.Nak };
        at++;                                         // file type, unused by the simulator
        if (!TryReadAddressField(d, ref at, out int element)) return new byte[] { profile.Dle, profile.Nak };
        if (!TryReadAddressField(d, ref at, out int subElement)) return new byte[] { profile.Dle, profile.Nak };
        if (at + 2 > d.Length) return new byte[] { profile.Dle, profile.Nak };
        int size = d[at] | (d[at + 1] << 8);
        int dataAt = at + 2;
        if (subElement != 0) return new byte[] { profile.Dle, profile.Nak };   // word-only model

        byte[] replyFields;
        if (pf.Cmd == profile.CmdTypedLogicalRead && pf.Fnc == profile.FncTypedLogicalRead)
        {
            if (size % 2 != 0 || size == 0) return new byte[] { profile.Dle, profile.Nak };
            try
            {
                short[] values = Read(fileNo, element, size / 2);
                replyFields = new byte[values.Length * 2];
                for (int i = 0; i < values.Length; i++)
                {
                    replyFields[i * 2] = (byte)(values[i] & 0xFF);
                    replyFields[i * 2 + 1] = (byte)((values[i] >> 8) & 0xFF);
                }
            }
            catch (Df1Exception) { return new byte[] { profile.Dle, profile.Nak }; }
        }
        else // protected typed logical write
        {
            if (d.Length < dataAt + size) return new byte[] { profile.Dle, profile.Nak };
            if (size % 2 != 0) return new byte[] { profile.Dle, profile.Nak };
            var values = new short[size / 2];
            for (int i = 0; i < values.Length; i++)
                values[i] = (short)(d[dataAt + i * 2] | (d[dataAt + i * 2 + 1] << 8));
            Write(fileNo, element, values);
            replyFields = Array.Empty<byte>();
        }

        var packet = new List<byte>(8 + replyFields.Length)
        {
            pf.Src, pf.Dst,                       // reply interchanges DST/SRC (RM516 6-4)
            (byte)(pf.Cmd | profile.ReplyFlag),   // reply flag (RM516 6-5)
            pf.Fnc, 0,                            // STS = 0 on success
            (byte)(pf.Tns & 0xFF), (byte)(pf.Tns >> 8),
        };
        packet.AddRange(replyFields);
        var outFrame = Df1FrameCodec.BuildFrame(profile, cfg, packet.ToArray());
        var result = new byte[outFrame.Length + 2];
        result[0] = profile.Dle;
        result[1] = profile.Ack;                 // link-layer ACK precedes the reply frame
        Array.Copy(outFrame, 0, result, 2, outFrame.Length);
        return result;
    }
}

/// <summary>Loopback transport: writes are handed to a <see cref="Df1SimulatedPlc"/> and the
/// response is queued for the next read. Used by the smoke suite and the app's simulator mode.</summary>
public sealed class SimulatedTransport(Df1DriverConfig config, Df1SimulatedPlc? plc = null) : ICommTransport
{
    private readonly Df1SimulatedPlc _plc = plc ?? new Df1SimulatedPlc(Df1WireProfile.TestProfile());
    private readonly Queue<byte> _rx = new();
    private readonly object _gate = new();
    private bool _open;

    public Df1SimulatedPlc Plc => _plc;
    public string Description => "simulated link (" + config.Describe() + ")";
    public bool IsOpen => _open;
    public void Open() => _open = true;
    public void Close() => _open = false;

    public int Read(byte[] buffer, int offset, int count, int timeoutMs)
    {
        var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
        lock (_gate)
        {
            while (_rx.Count == 0)
            {
                if (!_open) return 0;
                if (DateTime.UtcNow >= deadline) return 0;
                Monitor.Wait(_gate, 10);
            }
            int n = Math.Min(count, _rx.Count);
            for (int i = 0; i < n; i++) buffer[offset + i] = _rx.Dequeue();
            return n;
        }
    }

    public void Write(byte[] data)
    {
        byte[] response = _plc.OnFrame(data, config);
        lock (_gate)
        {
            foreach (byte b in response) _rx.Enqueue(b);
            Monitor.PulseAll(_gate);
        }
    }

    /// <summary>Clears any queued response — models "the request was rejected, nothing is
    /// pending", so a retry produces a single fresh response (as on a real link).</summary>
    public void DiscardPending()
    {
        lock (_gate) _rx.Clear();
    }

    public void Dispose() => _open = false;
}

/// <summary>
/// A DF1 session: full-duplex framing with DLE stuffing, CRC/BCC checks, DLE ACK/NAK retry and
/// timeout handling over an <see cref="ICommTransport"/>, with RM516 protected typed logical
/// read/write on top.
/// </summary>
public sealed class Df1Session(Df1WireProfile profile, Df1DriverConfig config, ICommTransport transport) : IDisposable
{
    private ushort _tns;
    private bool _usedUnverifiedOverride;

    public bool IsConnected => transport.IsOpen;
    public string Description => _usedUnverifiedOverride
        ? transport.Description + " [UNVERIFIED PROFILE]"
        : transport.Description;
    public Df1SimulatedPlc? SimulatedPlc => (transport as SimulatedTransport)?.Plc;

    /// <summary>Opens the link. Transports other than the simulation require a verified wire
    /// profile unless the caller explicitly accepts the unverified override; the session then
    /// labels itself "[UNVERIFIED PROFILE]" everywhere it is reported.</summary>
    public void Connect(bool allowUnverified = false)
    {
        if (transport is not SimulatedTransport && !profile.Verified)
        {
            if (!allowUnverified)
                throw new NotSupportedException(
                    "The DF1 wire profile is not verified, so real-port sessions are gated off. " +
                    "Use simulator mode, or accept the unverified override to attempt the link " +
                    "(the status bar will flag the session).");
            _usedUnverifiedOverride = true;
        }
        transport.Open();
    }

    public void Disconnect() => transport.Close();

    /// <summary>Reads <paramref name="count"/> words via protected typed logical read (RM516
    /// 7-17, CMD 0F FNC A2). File type is integer (0x89); sub-element 0.</summary>
    public short[] ReadWords(int file, int element, int count)
    {
        var fields = new List<byte>();
        AppendAddressField(fields, file);
        fields.Add(Df1FileTypes.Integer);
        AppendAddressField(fields, element);
        AppendAddressField(fields, 0);
        fields.Add((byte)((count * 2) & 0xFF));
        fields.Add((byte)((count * 2) >> 8));
        Df1Packet reply = Exchange(profile.CmdTypedLogicalRead, profile.FncTypedLogicalRead, fields.ToArray());
        byte[] data = reply.PayloadWithoutExtSts;
        if (data.Length < count * 2)
            throw new Df1Exception($"short read response: {data.Length} bytes for {count} word(s)");
        var values = new short[count];
        for (int i = 0; i < count; i++)
            values[i] = (short)(data[i * 2] | (data[i * 2 + 1] << 8));
        return values;
    }

    /// <summary>Writes words via protected typed logical write (RM516 7-18, CMD 0F FNC AA).</summary>
    public void WriteWords(int file, int element, short[] values)
    {
        var fields = new List<byte>();
        AppendAddressField(fields, file);
        fields.Add(Df1FileTypes.Integer);
        AppendAddressField(fields, element);
        AppendAddressField(fields, 0);
        fields.Add((byte)((values.Length * 2) & 0xFF));
        fields.Add((byte)((values.Length * 2) >> 8));
        for (int i = 0; i < values.Length; i++)
        {
            fields.Add((byte)(values[i] & 0xFF));
            fields.Add((byte)((values[i] >> 8) & 0xFF));
        }
        Exchange(profile.CmdTypedLogicalWrite, profile.FncTypedLogicalWrite, fields.ToArray());
    }

    /// <summary>RM516 7-17/7-18 address field: one byte for 0-254; 0xFF followed by the value
    /// as a 16-bit little-endian pair for higher addresses.</summary>
    private static void AppendAddressField(List<byte> b, int value)
    {
        if (value <= 254) { b.Add((byte)value); return; }
        b.Add(0xFF);
        b.Add((byte)value);
        b.Add((byte)(value >> 8));
    }

    /// <summary>Sends one command packet: DLE ACK then reply frame, retrying on NAK or timeout
    /// up to MaxDf1Retries.</summary>
    private Df1Packet Exchange(byte cmd, byte fnc, byte[] commandFields)
    {
        if (!transport.IsOpen) throw new InvalidOperationException("session is not connected");
        ushort tns = _tns++;
        byte[] request = Df1FrameCodec.BuildFrame(
            profile, config, config.StationAddress, config.MasterAddress, cmd, fnc, 0, tns, commandFields);

        var buf = new byte[512];
        for (int attempt = 0; attempt <= config.MaxDf1Retries; attempt++)
        {
            transport.Write(request);
            int n = transport.Read(buf, 0, buf.Length, config.ResponseTimeoutMs);
            if (n == 0) continue;                                   // timeout -> retry
            if (n >= 2 && buf[0] == profile.Dle && buf[1] == profile.Nak) continue;   // NAK -> retry
            if (!(n >= 2 && buf[0] == profile.Dle && buf[1] == profile.Ack)) continue; // garbage -> retry

            // After the link ACK the reply frame follows (same read or a subsequent one).
            int have = n - 2;
            while (true)
            {
                if (Df1FrameCodec.TryParseFrame(profile, config, buf, n, 2, out var frame, out _))
                {
                    if (frame.Src != config.StationAddress) break;   // wrong node -> retry exchange
                    if ((frame.Cmd & profile.ReplyFlag) == 0) break; // not a reply -> retry
                    if (frame.Sts == 0xF0)
                        throw new Df1Exception(
                            $"PLC reported error status 0x{(frame.Data.Length > 0 ? frame.Data[0] : 0):X2}");
                    return new Df1Packet(frame.Dst, frame.Src, frame.Cmd, frame.Fnc, frame.Sts, frame.Tns, frame.Data);
                }
                int extra = transport.Read(buf, have, buf.Length - have, config.ResponseTimeoutMs);
                if (extra == 0) break;                               // reply never came -> retry
                have += extra;
                n = 2 + have;
            }
        }
        throw new Df1Exception(
            $"no valid response after {config.MaxDf1Retries + 1} attempt(s) (cmd 0x{cmd:X2} fnc 0x{fnc:X2})");
    }

    public void Dispose() => transport.Dispose();
}