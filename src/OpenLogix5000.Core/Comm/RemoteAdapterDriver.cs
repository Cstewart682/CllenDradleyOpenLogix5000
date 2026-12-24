namespace OpenLogix5000.Core.Comm;

/// <summary>
/// Update 71: EtherNet/IP remote-adapter driver configuration. A remote adapter (1756-EN2T /
/// 1756-EN3T / 5069-ADVANCED class) is an EtherNet/IP device that sits in a chassis and forwards
/// CIP to the controller (or I/O) in a given slot. The Studio workflow is: pick the adapter by IP
/// → pick the chassis slot → go online to whatever is in that slot.
/// </summary>
public sealed class RemoteAdapterConfig
{
    /// <summary>Adapter IP address or host name.</summary>
    public required string AdapterHost { get; init; }
    /// <summary>EtherNet/IP port (default 44818).</summary>
    public int Port { get; set; } = CipConstants.EipPort;
    /// <summary>Chassis slot the target controller/module occupies (1-based; slot 0 = adapter itself).</summary>
    public int TargetSlot { get; set; } = 1;
    /// <summary>Optional expected module catalog number for sanity-checking the slot.</summary>
    public string? ExpectedCatalog { get; set; }

    public string Describe() => $"Remote adapter {AdapterHost}:{Port} slot {TargetSlot}";
}

/// <summary>One chassis slot as reported by the adapter (or the simulated adapter).</summary>
public sealed record RemoteSlotInfo(int Slot, string CatalogNumber, string Description, bool Occupied);

/// <summary>
/// The chassis topology behind a remote adapter: the adapter itself plus the slots it sees.
/// Populated from the adapter's identity + (simulated) chassis object. Real-hardware chassis
/// enumeration via the adapter is not in the captured corpus (HARDWARE_PENDING #30), so the
/// simulated adapter supplies a representative topology and the hardware path is flagged.
/// </summary>
public sealed class RemoteChassisInfo
{
    public string AdapterHost { get; init; } = "";
    public string AdapterCatalog { get; init; } = "";
    public int SlotCount { get; init; }
    public IReadOnlyList<RemoteSlotInfo> Slots { get; init; } = Array.Empty<RemoteSlotInfo>();

    public RemoteSlotInfo? Slot(int slot) => Slots.FirstOrDefault(s => s.Slot == slot);
}

/// <summary>
/// A live remote-adapter session. Connects a <see cref="CipClient"/> to the adapter (so the rest
/// of the app — Data Monitor, tag upload/download, verify — works unchanged), and exposes the
/// chassis topology + slot targeting that make it a "remote adapter" rather than plain Ethernet.
/// </summary>
public sealed class RemoteAdapterSession : IDisposable
{
    private readonly CipClient _client;

    public RemoteAdapterSession(RemoteAdapterConfig config, RemoteChassisInfo chassis)
    {
        Config = config;
        Chassis = chassis;
        _client = new CipClient(config.AdapterHost, config.Port);
        _client.Connect();
    }

    public RemoteAdapterConfig Config { get; }
    public RemoteChassisInfo Chassis { get; }
    public CipClient Client => _client;
    public string Description => Config.Describe();

    /// <summary>The slot the session is targeting (for the status bar / Who Active).</summary>
    public int TargetSlot => Config.TargetSlot;

    public void Dispose()
    {
        try { _client.Dispose(); } catch { }
    }
}

/// <summary>
/// Builds a representative simulated chassis topology for a remote adapter (adapter in slot 0,
/// a controller in the target slot). Used by the simulated remote-adapter endpoint and tests;
/// real-hardware enumeration is flagged in HARDWARE_PENDING #30.
/// </summary>
public static class RemoteAdapterSimulator
{
    public static RemoteChassisInfo BuildSimulatedChassis(string adapterHost, string adapterCatalog, int slotCount, int controllerSlot, string controllerCatalog)
    {
        var slots = new List<RemoteSlotInfo>();
        slots.Add(new RemoteSlotInfo(0, adapterCatalog, "Communication adapter", true));
        for (int s = 1; s <= slotCount; s++)
        {
            if (s == controllerSlot)
                slots.Add(new RemoteSlotInfo(s, controllerCatalog, "Controller", true));
            else
                slots.Add(new RemoteSlotInfo(s, "", "(empty)", false));
        }
        return new RemoteChassisInfo
        {
            AdapterHost = adapterHost,
            AdapterCatalog = adapterCatalog,
            SlotCount = slotCount,
            Slots = slots,
        };
    }
}