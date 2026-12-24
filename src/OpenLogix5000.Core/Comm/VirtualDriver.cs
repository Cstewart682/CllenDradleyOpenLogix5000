namespace OpenLogix5000.Core.Comm;

/// <summary>
/// Update 71: the virtual/emulate driver — a first-class offline emulation of a chosen controller
/// model. Unlike the bare "Simulated PLC" menu item (which mirrors the open project's controller
/// as-is), the virtual driver lets you pick a concrete catalog model and controller name and run
/// the project's logic against it with no hardware at all — the RSLinx " emulate a controller"
/// workflow. It is a thin, honest facade over <see cref="SimulatedPlcServer"/>: the CIP server
/// front + real scan engine are already correct and hardware-independent by construction.
/// </summary>
public sealed class VirtualDriverConfig
{
    /// <summary>One of the <see cref="VirtualControllerModels"/> catalog entries (or a custom one).</summary>
    public required string CatalogNumber { get; init; }
    /// <summary>Controller name shown in Who Active / the status bar.</summary>
    public string ControllerName { get; set; } = "VirtualController";
    /// <summary>Emulated scan slice in milliseconds (how fast the engine loop runs).</summary>
    public int ScanSliceMs { get; set; } = 10;
    /// <summary>Start the emulated engine in RUN immediately on connect.</summary>
    public bool StartInRun { get; set; }

    public string Describe() => $"Virtual {CatalogNumber} '{ControllerName}'";
}

/// <summary>A selectable controller model for the virtual driver (catalog + identity numbers).</summary>
public sealed record VirtualControllerModel(string CatalogNumber, string Family, ushort VendorId, byte ProductType, byte ProductCode);

/// <summary>
/// The virtual controller model catalog. Vendor/Product codes follow the EtherNet/IP identity
/// object conventions already used by the simulator (vendor 0x0001 = Rockwell Automation).
/// Product codes are representative; they affect only the emulated identity string, not logic.
/// </summary>
public static class VirtualControllerModels
{
    public static readonly VirtualControllerModel ControlLogix =
        new("1756-L83E", "ControlLogix", 0x0001, 0x0C, 0x3E);
    public static readonly VirtualControllerModel CompactLogix =
        new("1769-L306ER", "CompactLogix", 0x0001, 0x0C, 0x5A);
    public static readonly VirtualControllerModel Compact5000 =
        new("5069-L306ER", "Compact 5000", 0x0001, 0x0C, 0x69);

    public static IReadOnlyList<VirtualControllerModel> All => new[] { ControlLogix, CompactLogix, Compact5000 };

    public static VirtualControllerModel? Find(string catalogNumber) =>
        All.FirstOrDefault(m => string.Equals(m.CatalogNumber, catalogNumber, StringComparison.OrdinalIgnoreCase));
}

/// <summary>
/// A live virtual driver session: owns a <see cref="SimulatedPlcServer"/> configured with the
/// chosen model's identity, plus the <see cref="CipClient"/> the rest of the app talks through
/// (identical code path to hardware Ethernet — that is the point).
/// </summary>
public sealed class VirtualDriverSession : IDisposable
{
    private readonly SimulatedPlcServer _server;
    private readonly CipClient _client;

    public VirtualDriverSession(VirtualDriverConfig config, Model.Project project)
    {
        Config = config;
        var model = VirtualControllerModels.Find(config.CatalogNumber);

        _server = new SimulatedPlcServer(project, 0);
        // Give the emulated controller the chosen model's identity + scan rate.
        if (model != null)
        {
            _server.Identity.VendorId = model.VendorId;
            _server.Identity.ProductType = model.ProductType;
            _server.Identity.ProductCode = model.ProductCode;
            _server.Identity.ProductName = $"{model.Family} (virtual) {model.CatalogNumber}";
        }
        _server.Engine.ScanSliceMs = Math.Max(1, config.ScanSliceMs);
        _server.RunEngine = config.StartInRun;

        _server.Start();
        _client = new CipClient("127.0.0.1", _server.Port);
        _client.Connect();
    }

    public VirtualDriverConfig Config { get; }
    public SimulatedPlcServer Server => _server;
    public CipClient Client => _client;
    public bool RunEngine { get => _server.RunEngine; set => _server.RunEngine = value; }
    public string Description => Config.Describe();

    public void Dispose()
    {
        try { _client.Dispose(); } catch { }
        try { _server.Dispose(); } catch { }
    }
}