using OpenLogix5000.Core.Comm;
using OpenLogix5000.Core.Model;

namespace OpenLogix5000.Smoke;

/// <summary>
/// Update 71: driver-family tests. Covers the driver registry, the CIP-over-fieldbus sessions
/// (ControlNet + DeviceNet) against the simulated fieldbus endpoint, the gated hardware transports,
/// the remote-adapter chassis model, the motion axis model + network session, and the virtual
/// driver. Everything runs offline against in-process simulators — no hardware required.
/// </summary>
internal static class DriverSuite
{
    private const string Prog = "MainProgram";

    public static void Register()
    {
        Program.Test("drivers: registry lists all families with honest flags", RegistrySane);
        Program.Test("drivers: ControlNet CIP read/write vs simulated bus", ControlNetReadWrite);
        Program.Test("drivers: DeviceNet CIP read/write vs simulated bus", DeviceNetReadWrite);
        Program.Test("drivers: fieldbus config validation", FieldBusConfigValidation);
        Program.Test("drivers: hardware transports are gated (throw, not fake)", HardwareGated);
        Program.Test("drivers: fieldbus identity (class 0x01) confirms node", FieldBusIdentity);
        Program.Test("drivers: remote-adapter chassis topology + slot targeting", RemoteAdapterChassis);
        Program.Test("drivers: motion axis home/move/tick/fault/reset", MotionAxisMotion);
        Program.Test("drivers: motion network multi-axis + jog + stop", MotionNetwork);
        Program.Test("drivers: virtual driver emulates chosen model + runs engine", VirtualDriver);
    }

    private static (Project P, SimulatedPlcServer Srv) BuildSim()
    {
        var p = Project.CreateNew("SimCtrl", "1756-L83E", "Sim");
        var program = p.Controller.Tasks["MainTask"]!.Programs[Prog]!;
        program.Tags.Add(new Tag { Name = "Start", DataTypeName = "BOOL" });
        program.Tags.Add(new Tag { Name = "Motor", DataTypeName = "BOOL" });
        program.Tags.Add(new Tag { Name = "Speed", DataTypeName = "DINT", InitialValue = "100" });
        var srv = new SimulatedPlcServer(p, 0);
        srv.Start();
        return (p, srv);
    }

    // ---------- registry ----------

    private static void RegistrySane()
    {
        var drivers = DriverRegistry.Drivers;
        Program.Assert(drivers.Count >= 9, $"expected >=9 driver families, got {drivers.Count}");

        // Every family from the State.md connectivity gap list must be present.
        foreach (var kind in new[]
        {
            DriverKind.EtherNetIp, DriverKind.Df1Serial, DriverKind.Df1Simulated, DriverKind.SimulatedPlc,
            DriverKind.ControlNet, DriverKind.DeviceNet, DriverKind.RemoteAdapter, DriverKind.Motion, DriverKind.Virtual,
        })
            Program.Assert(DriverRegistry.Find(kind) != null, $"{kind} registered");

        // Honesty flags: the fieldbus families must NOT claim hardware verification.
        var cn = DriverRegistry.Find(DriverKind.ControlNet)!;
        Program.Assert(!cn.HardwareVerified, "ControlNet not claimed hardware-verified");
        Program.Assert(!cn.HardwarePathImplemented, "ControlNet hardware path not claimed implemented");
        var dn = DriverRegistry.Find(DriverKind.DeviceNet)!;
        Program.Assert(!dn.HardwareVerified, "DeviceNet not claimed hardware-verified");
        // The virtual driver is fully offline + verified by construction.
        var virt = DriverRegistry.Find(DriverKind.Virtual)!;
        Program.Assert(!virt.RequiresHardware && virt.HardwareVerified, "Virtual driver offline + verified");
        // DF1 serial is the one legacy driver that is hardware-verified.
        var df1 = DriverRegistry.Find(DriverKind.Df1Serial)!;
        Program.Assert(df1.HardwareVerified && df1.HardwarePathImplemented, "DF1 serial hardware-verified");
    }

    // ---------- ControlNet / DeviceNet (CIP over fieldbus) ----------

    private static void ControlNetReadWrite()
    {
        var (_, srv) = BuildSim();
        try
        {
            var config = new ControlNetConfig { NetworkNumber = 1, Node = 3 };
            using var bus = new FieldBusSession(config, new SimulatedFieldBusTransport(srv));
            bus.Connect();
            Program.Assert(bus.IsConnected, "ControlNet bus connected");

            // Read a DINT initial value over the bus.
            var speed = bus.ReadTag($"{Prog}:Speed");
            Program.Assert(speed.Success, "ControlNet read Speed succeeded");
            Program.AssertEqual(100, System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(speed.Data), "Speed == 100 over ControlNet");

            // Write it back over the bus and re-read.
            var payload = new byte[4];
            System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(payload, 42);
            var status = bus.WriteTag($"{Prog}:Speed", payload, CipConstants.TypeDint);
            Program.AssertEqual((byte)CipConstants.StatusSuccess, status, "ControlNet write status success");
            var again = bus.ReadTag($"{Prog}:Speed");
            Program.AssertEqual(42, System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(again.Data), "Speed == 42 after ControlNet write");
        }
        finally { srv.Dispose(); }
    }

    private static void DeviceNetReadWrite()
    {
        var (_, srv) = BuildSim();
        try
        {
            var config = new DeviceNetConfig { MacId = 5, Baud = DeviceNetConfig.Baud125k };
            using var bus = new FieldBusSession(config, new SimulatedFieldBusTransport(srv));
            bus.Connect();

            var start = bus.ReadTag($"{Prog}:Start");
            Program.Assert(start.Success, "DeviceNet read Start succeeded");
            Program.AssertEqual((byte)0, start.Data[0], "Start initial false over DeviceNet");

            var ok = bus.WriteTag($"{Prog}:Start", new byte[] { 1 }, CipConstants.TypeBool);
            Program.AssertEqual((byte)CipConstants.StatusSuccess, ok, "DeviceNet write status success");
            var after = bus.ReadTag($"{Prog}:Start");
            Program.AssertEqual((byte)1, after.Data[0], "Start true after DeviceNet write");
        }
        finally { srv.Dispose(); }
    }

    private static void FieldBusConfigValidation()
    {
        // ControlNet: node/network ranges.
        Program.Assert(ThrowsArgument(() => new ControlNetConfig { Node = 100 }.Validate()), "ControlNet node > 99 rejected");
        Program.Assert(ThrowsArgument(() => new ControlNetConfig { NetworkNumber = -1 }.Validate()), "ControlNet network < 0 rejected");
        new ControlNetConfig { NetworkNumber = 0, Node = 99 }.Validate(); // boundary ok

        // DeviceNet: MAC ID 0-63, baud in {125k,250k,500k}.
        Program.Assert(ThrowsArgument(() => new DeviceNetConfig { MacId = 64 }.Validate()), "DeviceNet MAC > 63 rejected");
        Program.Assert(ThrowsArgument(() => new DeviceNetConfig { Baud = 100000 }.Validate()), "DeviceNet bad baud rejected");
        new DeviceNetConfig { MacId = 0, Baud = DeviceNetConfig.Baud500k }.Validate(); // boundary ok
    }

    private static void HardwareGated()
    {
        // The real-hardware fieldbus transports must refuse rather than emit unverified bytes.
        Program.Assert(Throws<NotSupportedException>(
            () => new ControlNetHardwareTransport(new ControlNetConfig()).Open()),
            "ControlNet hardware Open() gated");
        Program.Assert(Throws<NotSupportedException>(
            () => new DeviceNetHardwareTransport(new DeviceNetConfig()).Open()),
            "DeviceNet hardware Open() gated");
    }

    private static void FieldBusIdentity()
    {
        var (_, srv) = BuildSim();
        try
        {
            using var bus = new FieldBusSession(new ControlNetConfig(), new SimulatedFieldBusTransport(srv));
            bus.Connect();
            // Class 0x01 instance 1 attribute 1 = vendor id (simulator reports 0x0001).
            var (status, data) = bus.GetAttributeSingle(CipConstants.ClsIdentity, 1, 1);
            Program.AssertEqual((byte)CipConstants.StatusSuccess, status, "identity get-attribute success");
            Program.Assert(data.Length >= 2, "identity payload present");
            Program.AssertEqual((ushort)0x0001, (ushort)(data[0] | (data[1] << 8)), "vendor id == Rockwell (0x0001)");
        }
        finally { srv.Dispose(); }
    }

    // ---------- remote adapter ----------

    private static void RemoteAdapterChassis()
    {
        var chassis = RemoteAdapterSimulator.BuildSimulatedChassis("10.0.0.5", "1756-EN2T", slotCount: 8, controllerSlot: 3, controllerCatalog: "1756-L83E");
        Program.AssertEqual(8, chassis.SlotCount, "slot count");
        var slot3 = chassis.Slot(3);
        Program.Assert(slot3 != null && slot3.Occupied && slot3.CatalogNumber == "1756-L83E", "slot 3 holds the controller");
        Program.Assert(chassis.Slot(0)!.CatalogNumber == "1756-EN2T", "slot 0 is the adapter");
        Program.Assert(!chassis.Slot(5).Occupied, "empty slot reported unoccupied");
        Program.Assert(chassis.Slot(99) == null, "out-of-range slot returns null");
    }

    // ---------- motion ----------

    private static void MotionAxisMotion()
    {
        var axis = new MotionAxis(new MotionAxisConfig { AxisName = "Axis_1", MaxVelocity = 100, Acceleration = 50 });

        // Not homed -> motion refused.
        Program.Assert(Throws<MotionException>(() => axis.MoveAbsolute(10)), "move before home refused");

        axis.Home();
        Program.Assert(axis.IsHomed && axis.State == MotionAxisState.StandingStill, "home references axis at 0");
        Program.AssertEqual(0.0, axis.Position, "home position 0");

        // Move absolute 10 units; tick until it arrives (bounded loop).
        axis.MoveAbsolute(10);
        Program.Assert(axis.State == MotionAxisState.DiscreteMotion, "discrete motion active");
        for (int i = 0; i < 1000 && axis.State != MotionAxisState.StandingStill; i++) axis.Tick(0.01);
        Program.AssertEqual(10.0, axis.Position, "reached absolute target 10");
        Program.AssertEqual(0.0, axis.Velocity, "velocity 0 at rest");

        // Relative move.
        axis.MoveRelative(-2.5);
        for (int i = 0; i < 1000 && axis.State != MotionAxisState.StandingStill; i++) axis.Tick(0.01);
        Program.Assert(Math.Abs(axis.Position - 7.5) < 1e-6, $"relative move landed at 7.5 (got {axis.Position})");

        // Fault + reset.
        axis.SetFault(7);
        Program.Assert(axis.State == MotionAxisState.Error && axis.FaultCode == 7, "fault latched");
        Program.Assert(Throws<MotionException>(() => axis.MoveAbsolute(0)), "motion refused while faulted");
        axis.ResetFault();
        Program.Assert(!axis.IsHomed && axis.State == MotionAxisState.Untouched, "reset returns to untouched");
    }

    private static void MotionNetwork()
    {
        using var net = new MotionNetworkSession(MotionAxisKind.EtherCat, new[]
        {
            new MotionAxisConfig { AxisName = "Axis_1", NodeAddress = 1, MaxVelocity = 100, Acceleration = 100 },
            new MotionAxisConfig { AxisName = "Axis_2", NodeAddress = 2, MaxVelocity = 50, Acceleration = 50 },
        });
        Program.AssertEqual(2, net.Axes.Count, "two axes on the network");
        Program.Assert(net.FindAxis("axis_1") != null, "axis lookup is case-insensitive");

        net.Home("Axis_1");
        net.MoveAbsolute("Axis_1", 5);
        for (int i = 0; i < 1000; i++) net.Tick(0.01); // advances both axes
        Program.Assert(Math.Abs(net.FindAxis("Axis_1")!.Position - 5) < 1e-6, "Axis_1 reached 5");
        Program.AssertEqual(0.0, net.FindAxis("Axis_2")!.Position, "Axis_2 untouched at 0");

        // Jog + stop (Axis_2 must be homed first).
        net.Home("Axis_2");
        net.Jog("Axis_2", 20);
        Program.Assert(net.FindAxis("Axis_2")!.State == MotionAxisState.ContinuousMotion, "jog continuous");
        for (int i = 0; i < 10; i++) net.Tick(0.01);
        Program.Assert(net.FindAxis("Axis_2")!.Position > 0, "jog moved Axis_2");
        net.Stop("Axis_2");
        Program.AssertEqual(0.0, net.FindAxis("Axis_2")!.Velocity, "stop zeroes velocity");

        Program.Assert(Throws<MotionException>(() => net.MoveAbsolute("Nope", 1)), "unknown axis throws");
    }

    // ---------- virtual driver ----------

    private static void VirtualDriver()
    {
        var p = Project.CreateNew("VirtCtrl", "1756-L83E", "Virt");
        var program = p.Controller.Tasks["MainTask"]!.Programs[Prog]!;
        program.Tags.Add(new Tag { Name = "Counter", DataTypeName = "DINT", InitialValue = "5" });

        var config = new VirtualDriverConfig
        {
            CatalogNumber = "1769-L306ER",
            ControllerName = "BenchTop",
            ScanSliceMs = 5,
            StartInRun = false,
        };
        using var virt = new VirtualDriverSession(config, p);
        Program.Assert(virt.Client != null && virt.Client.IsConnected, "virtual driver CIP client connected");
        Program.Assert(virt.Server.Identity.ProductName.Contains("1769-L306ER"), "emulated identity carries the chosen model");

        using (var client = virt.Client)
        {
            Program.AssertEqual(5, client.ReadInt32($"{Prog}:Counter"), "virtual driver reads tag initial value");
            client.WriteInt32($"{Prog}:Counter", 9);
            Program.AssertEqual(9, client.ReadInt32($"{Prog}:Counter"), "virtual driver writes tag");
        }

        // Engine run toggle works through the session facade.
        virt.RunEngine = true;
        Program.Assert(virt.RunEngine, "virtual engine run flag set");
        virt.RunEngine = false;
    }

    // ---------- helpers ----------

    private static bool Throws<T>(Action action) where T : Exception
    {
        try { action(); return false; }
        catch (T) { return true; }
        catch { return false; }
    }

    private static bool ThrowsArgument(Action action) => Throws<ArgumentOutOfRangeException>(action);
}