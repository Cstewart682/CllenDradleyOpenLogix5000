namespace OpenLogix5000.Core.Catalog;

/// <summary>
/// Known Logix controllers. Verified=true means the catalog number and family were confirmed
/// against Rockwell public product literature; everything else is best-effort seed data pending
/// the research pass (docs\RESEARCH.md). The app never depends on this table for connectivity —
/// identity reads from the controller itself are authoritative — it only seeds the New Project
/// wizard and labels unknown catalog numbers honestly.
/// </summary>
public sealed record CatalogEntry(
    string CatalogNumber,
    string Family,
    string Description,
    int MaxTasks,
    int MaxPrograms,
    int MemoryBytes, // approximate user memory from public spec sheets; 0 = unknown
    bool EmbeddedEthernet,
    bool Safety,
    bool Verified);

public static class ControllerCatalog
{
    public static IReadOnlyList<CatalogEntry> All { get; } = Build();

    private static List<CatalogEntry> Build() => new()
    {
        // ---- ControlLogix 5580 (1756-L8xE): embedded Ethernet, current generation ----
        new("1756-L81E", "ControlLogix 5580", "Controller with embedded EtherNet/IP", 32, 2048, 8 * 1024 * 1024, true, false, false),
        new("1756-L82E", "ControlLogix 5580", "Controller with embedded EtherNet/IP", 32, 2048, 16 * 1024 * 1024, true, false, false),
        new("1756-L83E", "ControlLogix 5580", "Controller with embedded EtherNet/IP", 32, 2048, 32 * 1024 * 1024, true, false, true),
        new("1756-L84E", "ControlLogix 5580", "Controller with embedded EtherNet/IP", 32, 2048, 64 * 1024 * 1024, true, false, false),
        new("1756-L85E", "ControlLogix 5580", "Controller with embedded EtherNet/IP", 32, 2048, 128 * 1024 * 1024, true, false, false),

        // ---- ControlLogix 1756-L7x: previous generation, no embedded Ethernet ----
        new("1756-L71", "ControlLogix", "Controller (requires 1756-EN2T for EtherNet/IP)", 32, 2048, 2 * 1024 * 1024, false, false, true),
        new("1756-L72", "ControlLogix", "Controller (requires 1756-EN2T for EtherNet/IP)", 32, 2048, 4 * 1024 * 1024, false, false, true),
        new("1756-L73", "ControlLogix", "Controller (requires 1756-EN2T for EtherNet/IP)", 32, 2048, 8 * 1024 * 1024, false, false, true),
        new("1756-L74", "ControlLogix", "Controller (requires 1756-EN2T for EtherNet/IP)", 32, 2048, 16 * 1024 * 1024, false, false, true),
        new("1756-L75", "ControlLogix", "Controller (requires 1756-EN2T for EtherNet/IP)", 32, 2048, 32 * 1024 * 1024, false, false, true),

        // ---- CompactLogix 5380 (1769-L3xx) ----
        new("1769-L306ER", "CompactLogix 5380", "Controller with embedded EtherNet/IP", 32, 2048, 8 * 1024 * 1024, true, false, false),
        new("1769-L320ER", "CompactLogix 5380", "Controller with embedded EtherNet/IP", 32, 2048, 16 * 1024 * 1024, true, false, false),

        // ---- CompactLogix 5370 (1769-L3x) ----
        new("1769-L31", "CompactLogix 5370", "Controller", 32, 2048, 1024 * 1024, false, false, true),
        new("1769-L32E", "CompactLogix 5370", "Controller with embedded EtherNet/IP", 32, 2048, 2 * 1024 * 1024, true, false, true),

        // ---- Compact 5000 (5069-L3x) ----
        new("5069-L306ER", "Compact 5000", "Controller with embedded EtherNet/IP", 32, 2048, 8 * 1024 * 1024, true, false, false),
        new("5069-L320ER", "Compact 5000", "Controller with embedded EtherNet/IP", 32, 2048, 16 * 1024 * 1024, true, false, false),

        // ---- GuardLogix (safety) — safety logic editing is out of scope; modeled for fidelity ----
        new("1756-L71S", "GuardLogix", "Safety controller", 32, 2048, 2 * 1024 * 1024, false, true, false),
        new("1756-L83ES", "GuardLogix 5580", "Safety controller with embedded EtherNet/IP", 32, 2048, 32 * 1024 * 1024, true, true, false),
    };

    public static CatalogEntry? Find(string catalogNumber) =>
        All.FirstOrDefault(e => string.Equals(e.CatalogNumber, catalogNumber, StringComparison.OrdinalIgnoreCase));
}

/// <summary>
/// Representative I/O module catalog (seed data for the I/O configuration picker).
/// Studio 5000 allows any catalog number; unknown entries render as generic modules.
/// </summary>
public static class ModuleCatalog
{
    public sealed record ModuleEntry(string CatalogNumber, string Family, string Description, bool IsAdapter);

    public static IReadOnlyList<ModuleEntry> All { get; } = new List<ModuleEntry>
    {
        // 1756 ControlLogix I/O (representative)
        new("1756-IB16", "ControlLogix 1756", "16-point DC input, 125V", false),
        new("1756-OB16E", "ControlLogix 1756", "16-point DC output", false),
        new("1756-OW16I", "ControlLogix 1756", "16-point relay output, isolated", false),
        new("1756-DNB", "ControlLogix 1756", "DeviceNet scanner", false),
        new("1756-EN2T", "ControlLogix 1756", "EtherNet/IP communication module", true),
        new("1756-EN3TR", "ControlLogix 1756", "EtherNet/IP communication module, redundant", true),

        // 1769 CompactLogix I/O
        new("1769-IA16", "CompactLogix 1769", "16-point AC input", false),
        new("1769-OA16", "CompactLogix 1769", "16-point triac output", false),
        new("1769-IF8", "CompactLogix 1769", "8-channel isolated analog input", false),
        new("1769-OF4", "CompactLogix 1769", "4-channel analog output", false),

        // POINT I/O (1734) — adapters and modules
        new("1734-AENT", "POINT I/O", "EtherNet/IP adapter", true),
        new("1734-AENTR", "POINT I/O", "EtherNet/IP adapter, redundant", true),
        new("1734-IB8", "POINT I/O", "8-point DC input", false),
        new("1734-IE4V", "POINT I/O", "4-channel voltage analog input", false),
        new("1734-OV8", "POINT I/O", "8-point DC output", false),

        // Compact 5000 (5069) I/O
        new("5069-IB16", "Compact 5000", "16-point DC input", false),
        new("5069-OB16", "Compact 5000", "16-point DC output", false),
        new("5069-IF4XOF2", "Compact 5000", "Combined analog input/output", false),

        // PowerFlex drives (DriveExplorer-class tools target these over EtherNet/IP)
        new("25B-D012N104", "PowerFlex 525", "AC drive, EtherNet/IP", false),
        new("20F11NC022JA0NNNNN", "PowerFlex 755", "AC drive, EtherNet/IP", false),
        new("20G11NC022JA0NNNNN", "PowerFlex 753", "AC drive, EtherNet/IP", false),
    };

    public static ModuleEntry? Find(string catalogNumber) =>
        All.FirstOrDefault(e => string.Equals(e.CatalogNumber, catalogNumber, StringComparison.OrdinalIgnoreCase));
}