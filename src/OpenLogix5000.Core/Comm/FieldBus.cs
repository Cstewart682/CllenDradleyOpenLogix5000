namespace OpenLogix5000.Core.Comm;

/// <summary>
/// Update 71: message-oriented transport for the fieldbus drivers (ControlNet, DeviceNet).
/// Unlike DF1's byte-stream <see cref="ICommTransport"/>, the fieldbuses are message buses: a
/// request goes out as one CIP message and exactly one reply comes back (optionally broadcast/
/// multi-drop, modelled here as request→reply). Implementations:
/// <list type="bullet">
/// <item><see cref="SimulatedFieldBusTransport"/> — in-process, serves CIP from a
/// <see cref="SimulatedPlcServer"/> so the whole stack is testable offline.</item>
/// <item><see cref="ControlNetHardwareTransport"/> / <see cref="DeviceNetHardwareTransport"/> —
/// real-bus stubs. The physical-layer framing for these proprietary/ODVA buses is NOT in the
/// captured corpus and has never been hardware-verified, so Open() throws with guidance rather
/// than pretending (see docs\HARDWARE_PENDING.md #28/#29).</item>
/// </list>
/// </summary>
public interface IFieldBusTransport : IDisposable
{
    string Description { get; }
    bool IsOpen { get; }
    void Open();
    void Close();
    /// <summary>Sends one CIP request message and returns the single CIP reply message.</summary>
    byte[] Exchange(byte[] cipRequest, int timeoutMs);
}

/// <summary>Shared config for the CIP-over-fieldbus session (node addressing differs per bus).</summary>
public abstract class FieldBusConfig
{
    /// <summary>Response timeout for a bus exchange, milliseconds.</summary>
    public int ResponseTimeoutMs { get; set; } = 1000;
    /// <summary>Number of retries on a timeout before surfacing the error.</summary>
    public int MaxRetries { get; set; } = 2;
    public abstract string Describe();
}

/// <summary>
/// ControlNet driver configuration. ControlNet addresses a device by <b>node</b> (0-99) on a
/// <b>network number</b> (0-99); CIP messages ride the bus as unscheduled message transfers.
/// The node/network model is the documented ControlNet addressing scheme; the unscheduled-transfer
/// wire framing itself is not in the corpus (HARDWARE_PENDING #28).
/// </summary>
public sealed class ControlNetConfig : FieldBusConfig
{
    /// <summary>ControlNet network number (0-99).</summary>
    public int NetworkNumber { get; set; } = 1;
    /// <summary>ControlNet node address of the target (0-99).</summary>
    public int Node { get; set; } = 1;

    public override string Describe() => $"ControlNet net {NetworkNumber} node {Node}";

    public void Validate()
    {
        if (NetworkNumber is < 0 or > 99) throw new ArgumentOutOfRangeException(nameof(NetworkNumber), "ControlNet network number must be 0-99.");
        if (Node is < 0 or > 99) throw new ArgumentOutOfRangeException(nameof(Node), "ControlNet node must be 0-99.");
    }
}

/// <summary>
/// DeviceNet driver configuration. DeviceNet addresses a device by <b>MAC ID</b> (0-63) at a
/// bus <b>baud rate</b> (125k / 250k / 500k); CIP explicit messages are directed to the MAC ID.
/// The MAC-ID/baud model is the documented DeviceNet scheme; the explicit-message wire framing
/// is not in the corpus (HARDWARE_PENDING #29).
/// </summary>
public sealed class DeviceNetConfig : FieldBusConfig
{
    public const int Baud125k = 125000;
    public const int Baud250k = 250000;
    public const int Baud500k = 500000;

    /// <summary>DeviceNet MAC ID of the target (0-63).</summary>
    public int MacId { get; set; } = 1;
    /// <summary>Bus baud rate: 125000, 250000 or 500000.</summary>
    public int Baud { get; set; } = Baud250k;

    public override string Describe() => $"DeviceNet MAC {MacId} @ {Baud / 1000}k";

    public void Validate()
    {
        if (MacId is < 0 or > 63) throw new ArgumentOutOfRangeException(nameof(MacId), "DeviceNet MAC ID must be 0-63.");
        if (Baud is not (Baud125k or Baud250k or Baud500k))
            throw new ArgumentOutOfRangeException(nameof(Baud), "DeviceNet baud must be 125000, 250000 or 500000.");
    }
}

/// <summary>
/// A CIP session over a fieldbus transport. CIP is transport-agnostic, so the request building
/// and reply parsing are the <b>same</b> code paths the EtherNet/IP driver uses (reused via
/// <see cref="CipClient"/>'s internal builders/parsers); only the transport below CIP differs.
/// This is exactly how Studio 5000 reaches controllers on ControlNet/DeviceNet: CIP, carried by
/// the bus.
/// </summary>
public sealed class FieldBusSession : IDisposable
{
    private readonly IFieldBusTransport _transport;
    private readonly FieldBusConfig _config;

    public FieldBusSession(FieldBusConfig config, IFieldBusTransport transport)
    {
        _config = config;
        _transport = transport;
    }

    public bool IsConnected => _transport.IsOpen;
    public string Description => _transport.Description;
    public FieldBusConfig Config => _config;

    public void Connect() => _transport.Open();
    public void Disconnect() => _transport.Close();

    /// <summary>Sends one CIP request with the configured retry budget; throws on exhaustion.</summary>
    private byte[] ExchangeWithRetry(byte[] cipRequest)
    {
        int attempts = Math.Max(1, _config.MaxRetries + 1);
        Exception? last = null;
        for (int i = 0; i < attempts; i++)
        {
            try { return _transport.Exchange(cipRequest, _config.ResponseTimeoutMs); }
            catch (Exception ex) { last = ex; }
        }
        throw new FieldBusException($"fieldbus exchange failed after {attempts} attempt(s): {last?.Message}", last);
    }

    /// <summary>Reads a tag by symbolic path (CIP class 0x6B service 0x4C) over the bus.</summary>
    public CipReadResult ReadTag(string tagPath, int elementCount = 1)
    {
        var ioi = CipPathCodec.BuildIoi(CipPathCodec.Parse(tagPath));
        var reply = ExchangeWithRetry(CipClient.BuildReadTagRequest(ioi, elementCount));
        return CipClient.ParseReadReply(reply);
    }

    /// <summary>Writes a tag by symbolic path (CIP class 0x6B service 0x4D) over the bus.</summary>
    public byte WriteTag(string tagPath, byte[] data, ushort cipType, ushort structHandle = 0)
    {
        var ioi = CipPathCodec.BuildIoi(CipPathCodec.Parse(tagPath));
        var reply = ExchangeWithRetry(CipClient.BuildWriteTagRequest(ioi, data, cipType, structHandle));
        return reply.Length >= 2 ? reply[1] : (byte)0xC0;
    }

    /// <summary>Class 0x01 (identity) GetAttributeSingle — used to confirm a node is alive.
    /// IOI layout matches <see cref="CipClient.GetAttributeSingle"/> exactly (class8 + instance16).</summary>
    public (byte Status, byte[] Data) GetAttributeSingle(byte cipClass, uint instance, byte attribute)
    {
        var ioi = new byte[] { CipConstants.SegClass8, cipClass, CipConstants.SegInstance16,
            (byte)(instance & 0xFF), (byte)((instance >> 8) & 0xFF), 0x00 };
        var req = new List<byte> { CipConstants.SvcGetAttributeSingle, (byte)(ioi.Length / 2) };
        req.AddRange(ioi);
        req.Add(attribute);
        var reply = ExchangeWithRetry(req.ToArray());
        if (reply.Length < 3) return (0xC0, Array.Empty<byte>());
        byte status = reply[1];
        int addSize = reply[2];
        var data = reply.Length > 3 + addSize ? reply[(3 + addSize)..] : Array.Empty<byte>();
        return (status, data);
    }

    public void Dispose() => _transport.Dispose();
}

/// <summary>Raised when a fieldbus exchange fails or a bus-level error occurs.</summary>
public sealed class FieldBusException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>
/// In-process fieldbus endpoint: serves CIP requests from a <see cref="SimulatedPlcServer"/>
/// (the same CIP service stack the EtherNet/IP simulator uses), so ControlNet/DeviceNet sessions
/// are fully testable offline against a real scan engine + tag memory.
/// </summary>
public sealed class SimulatedFieldBusTransport(SimulatedPlcServer server) : IFieldBusTransport
{
    private bool _open;
    public SimulatedPlcServer Server { get; } = server;
    public string Description => "simulated fieldbus";
    public bool IsOpen => _open;
    public void Open() => _open = true;
    public void Close() => _open = false;

    public byte[] Exchange(byte[] cipRequest, int timeoutMs)
    {
        if (!_open) throw new FieldBusException("fieldbus transport is not open");
        return Server.HandleCipMessage(cipRequest);
    }

    public void Dispose() => _open = false;
}

/// <summary>
/// Real ControlNet hardware transport. NOT IMPLEMENTED at the wire level: the ControlNet
/// unscheduled-message-transfer framing is proprietary and absent from the captured corpus
/// (HARDWARE_PENDING #28). Open() refuses with guidance rather than emitting unverified bytes.
/// </summary>
public sealed class ControlNetHardwareTransport(ControlNetConfig config) : IFieldBusTransport
{
    public string Description => config.Describe() + " (hardware, unverified)";
    public bool IsOpen => false;
    public void Open() => throw new NotSupportedException(
        "The ControlNet hardware path is not implemented: the bus wire format is not in the " +
        "captured corpus and has never been hardware-verified (docs\\HARDWARE_PENDING.md #28). " +
        "Use a simulated fieldbus endpoint, or supply a ControlNet capture + node to verify against.");
    public void Close() { }
    public byte[] Exchange(byte[] cipRequest, int timeoutMs) =>
        throw new NotSupportedException("ControlNet hardware transport is not open (see Open()).");
    public void Dispose() { }
}

/// <summary>
/// Real DeviceNet hardware transport. NOT IMPLEMENTED at the wire level: the DeviceNet
/// explicit-message framing is an ODVA spec not present in the captured corpus
/// (HARDWARE_PENDING #29). Open() refuses with guidance rather than emitting unverified bytes.
/// </summary>
public sealed class DeviceNetHardwareTransport(DeviceNetConfig config) : IFieldBusTransport
{
    public string Description => config.Describe() + " (hardware, unverified)";
    public bool IsOpen => false;
    public void Open() => throw new NotSupportedException(
        "The DeviceNet hardware path is not implemented: the bus wire format is an ODVA spec " +
        "not in the captured corpus and has never been hardware-verified " +
        "(docs\\HARDWARE_PENDING.md #29). Use a simulated fieldbus endpoint, or supply a " +
        "DeviceNet capture + MAC ID to verify against.");
    public void Close() { }
    public byte[] Exchange(byte[] cipRequest, int timeoutMs) =>
        throw new NotSupportedException("DeviceNet hardware transport is not open (see Open()).");
    public void Dispose() { }
}