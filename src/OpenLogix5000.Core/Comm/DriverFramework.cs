namespace OpenLogix5000.Core.Comm;

/// <summary>
/// Update 71: the driver families OpenLogix5000 can go online through. Mirrors the RSLinx /
/// Studio 5000 "Who Active" driver list: the two legacy northbound drivers (EtherNet/IP, DF1),
/// the in-process simulated PLC, and the five families that were previously missing —
/// ControlNet, DeviceNet, EtherNet/IP remote adapters, EtherCAT/SERCOS motion, and the
/// virtual/emulate driver.
/// </summary>
public enum DriverKind
{
    /// <summary>EtherNet/IP (CIP over TCP 44818) — the primary controller driver.</summary>
    EtherNetIp,
    /// <summary>DF1 serial (RM516 protected typed logical) over a real COM port.</summary>
    Df1Serial,
    /// <summary>DF1 serial against the in-process MicroLogix-style word simulator.</summary>
    Df1Simulated,
    /// <summary>In-process simulated controller (CIP server front, real scan engine).</summary>
    SimulatedPlc,
    /// <summary>ControlNet — CIP over the ControlNet fieldbus (unscheduled message transfer).</summary>
    ControlNet,
    /// <summary>DeviceNet — CIP over the DeviceNet fieldbus (explicit message to a MAC ID).</summary>
    DeviceNet,
    /// <summary>EtherNet/IP remote adapter (1756-EN2T class): adapter → chassis → slot.</summary>
    RemoteAdapter,
    /// <summary>EtherCAT / SERCOS motion network — axis-level driver (move/home/fault).</summary>
    Motion,
    /// <summary>Virtual/emulate controller — first-class offline emulation of a chosen model.</summary>
    Virtual,
}

/// <summary>
/// Static description of a driver family for the driver-selection UI and the online status bar.
/// <see cref="HardwareVerified"/> is the honesty flag: false means the wire format has never been
/// checked against physical hardware (see docs\HARDWARE_PENDING.md) and the driver gates real
/// connections unless the user explicitly overrides.
/// </summary>
public sealed record DriverDescriptor
{
    public required DriverKind Kind { get; init; }
    /// <summary>Menu/dialog label, e.g. "ControlNet".</summary>
    public required string DisplayName { get; init; }
    /// <summary>One-line description of what the driver talks to.</summary>
    public required string Description { get; init; }
    /// <summary>True when the family supports the CIP tag database (upload/download/verify).</summary>
    public required bool SupportsTagDatabase { get; init; }
    /// <summary>True when the family can carry whole-program logic transfer (class 0x6D).</summary>
    public required bool SupportsLogicTransfer { get; init; }
    /// <summary>True when this driver can reach physical hardware (vs. simulation only).</summary>
    public required bool RequiresHardware { get; init; }
    /// <summary>True when the wire format has been verified against real hardware.</summary>
    public required bool HardwareVerified { get; init; }
    /// <summary>False for families whose real-hardware path is not yet implemented (sim-only today).</summary>
    public required bool HardwarePathImplemented { get; init; }
}

/// <summary>
/// The driver registry — the single source of truth for which driver families exist, shown by the
/// "Go Online ▸ All Drivers..." dialog and used by the status bar. Adding a driver family means
/// adding one descriptor here.
/// </summary>
public static class DriverRegistry
{
    private static readonly DriverDescriptor[] All =
    {
        new()
        {
            Kind = DriverKind.EtherNetIp, DisplayName = "EtherNet/IP",
            Description = "CIP over TCP 44818 — ControlLogix / CompactLogix / Compact 5000 controllers.",
            SupportsTagDatabase = true, SupportsLogicTransfer = true,
            RequiresHardware = false, HardwareVerified = true, HardwarePathImplemented = true,
        },
        new()
        {
            Kind = DriverKind.Df1Serial, DisplayName = "DF1 Serial",
            Description = "RM516 protected typed logical over a real serial port (SLC / Micro800 bootloader).",
            SupportsTagDatabase = false, SupportsLogicTransfer = false,
            RequiresHardware = true, HardwareVerified = true, HardwarePathImplemented = true,
        },
        new()
        {
            Kind = DriverKind.Df1Simulated, DisplayName = "DF1 (Simulated)",
            Description = "DF1 against the in-process MicroLogix-style N7 word simulator.",
            SupportsTagDatabase = false, SupportsLogicTransfer = false,
            RequiresHardware = false, HardwareVerified = true, HardwarePathImplemented = true,
        },
        new()
        {
            Kind = DriverKind.SimulatedPlc, DisplayName = "Simulated PLC",
            Description = "In-process controller: CIP server front, real scan engine, no hardware.",
            SupportsTagDatabase = true, SupportsLogicTransfer = true,
            RequiresHardware = false, HardwareVerified = true, HardwarePathImplemented = true,
        },
        new()
        {
            Kind = DriverKind.ControlNet, DisplayName = "ControlNet",
            Description = "CIP over the ControlNet fieldbus (network/node addressing, unscheduled transfer).",
            SupportsTagDatabase = true, SupportsLogicTransfer = false,
            RequiresHardware = true, HardwareVerified = false, HardwarePathImplemented = false,
        },
        new()
        {
            Kind = DriverKind.DeviceNet, DisplayName = "DeviceNet",
            Description = "CIP over the DeviceNet fieldbus (MAC ID 0-63, 125k/250k/500k baud).",
            SupportsTagDatabase = true, SupportsLogicTransfer = false,
            RequiresHardware = true, HardwareVerified = false, HardwarePathImplemented = false,
        },
        new()
        {
            Kind = DriverKind.RemoteAdapter, DisplayName = "Remote Adapter",
            Description = "EtherNet/IP remote adapter (1756-EN2T class): adapter → chassis → slot.",
            SupportsTagDatabase = true, SupportsLogicTransfer = false,
            RequiresHardware = false, HardwareVerified = false, HardwarePathImplemented = true,
        },
        new()
        {
            Kind = DriverKind.Motion, DisplayName = "EtherCAT / SERCOS Motion",
            Description = "Axis-level motion driver: home / move / position / fault over a motion network.",
            SupportsTagDatabase = false, SupportsLogicTransfer = false,
            RequiresHardware = true, HardwareVerified = false, HardwarePathImplemented = false,
        },
        new()
        {
            Kind = DriverKind.Virtual, DisplayName = "Virtual / Emulate",
            Description = "First-class offline emulation of a chosen controller model (no hardware).",
            SupportsTagDatabase = true, SupportsLogicTransfer = true,
            RequiresHardware = false, HardwareVerified = true, HardwarePathImplemented = true,
        },
    };

    public static IReadOnlyList<DriverDescriptor> Drivers => All;

    public static DriverDescriptor? Find(DriverKind kind) =>
        All.FirstOrDefault(d => d.Kind == kind);

    /// <summary>Descriptors whose real-hardware path is implemented and usable today.</summary>
    public static IReadOnlyList<DriverDescriptor> HardwareUsable =>
        All.Where(d => d.HardwarePathImplemented).ToList();
}