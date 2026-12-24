using System.Linq;
using OpenLogix5000.Core.Comm;
using OpenLogix5000.Core.Execution;
using OpenLogix5000.Core.L5k;
using OpenLogix5000.Core.Model;

namespace OpenLogix5000.Smoke;

/// <summary>
/// PLC transfer service tests: the tag database moves between a (simulated) controller and an
/// OpenLogix5000 project over real CIP sessions — upload recreates tag declarations + initial
/// values from the symbol table, download pushes current values back. Round-trips, merge
/// semantics, and the documented struct/array skips are all exercised end-to-end.
/// </summary>
internal static class TransferSuite
{
    private const string Prog = "MainProgram";

    public static void Register()
    {
        Program.Test("transfer: upload controller + program tags into a fresh project", UploadBasic);
        Program.Test("transfer: uploaded types, array shape and initial values match source", UploadValues);
        Program.Test("transfer: download writes project values to the PLC", DownloadWritesValues);
        Program.Test("transfer: existing tags are skipped, not overwritten (merge)", MergeSkipsExisting);
        Program.Test("transfer: TIMER/COUNTER structs transfer via struct handle", StructTransfer);
        Program.Test("transfer: BOOL arrays pack as DWORD-per-element on the wire", BoolArrayTransfer);
        Program.Test("transfer: STRING arrays transfer as contiguous 88-byte elements", StringArrayTransfer);
        Program.Test("transfer: TIMER/COUNTER arrays transfer via per-element wire structs", TimerArrayTransfer);
        Program.Test("transfer: UDT arrays transfer with nested positional literals", UdtArrayTransfer);
        Program.Test("transfer: UDT instances upload (declaration + values) and download", UdtTransfer);
        Program.Test("transfer: full round-trip upload then download preserves values", RoundTrip);
        Program.Test("transfer: logic push/pull over the simulator extension replaces and round-trips routines", LogicTransferPushPull);
        Program.Test("transfer: project-vs-PLC verify (match + mismatch)", VerifyAgainstPlc);
    }

    // ---------- fixtures ----------

    /// <summary>Source project with a rich, known tag set (controller + program + structs).</summary>
    private static Project BuildSourceProject()
    {
        var p = Project.CreateNew("SimCtrl", "1756-L83E", "Src");
        var program = p.Controller.Tasks["MainTask"]!.Programs[Prog]!;

        p.Controller.ControllerTags.Add(new Tag { Name = "CtrlDint", DataTypeName = "DINT", InitialValue = "7" });
        p.Controller.ControllerTags.Add(new Tag { Name = "CtrlReal", DataTypeName = "REAL", InitialValue = "3.5" });
        p.Controller.ControllerTags.Add(new Tag { Name = "CtrlRealWhole", DataTypeName = "REAL", InitialValue = "100" });
        p.Controller.ControllerTags.Add(new Tag { Name = "CtrlStr", DataTypeName = "STRING", InitialValue = "'hello'" });
        p.Controller.ControllerTags.Add(new Tag { Name = "CtrlArr", DataTypeName = "DINT", Dimensions = new[] { 3 }, InitialValue = "[10,20,30]" });
        p.Controller.ControllerTags.Add(new Tag { Name = "CtrlBool", DataTypeName = "BOOL", InitialValue = "1" });
        p.Controller.ControllerTags.Add(new Tag { Name = "CtrlWord", DataTypeName = "WORD", InitialValue = "255" });
        p.Controller.ControllerTags.Add(new Tag { Name = "Timer1", DataTypeName = "TIMER" });
        p.Controller.ControllerTags.Add(new Tag { Name = "Ctr1", DataTypeName = "COUNTER" });

        program.Tags.Add(new Tag { Name = "ProgDint", DataTypeName = "DINT", InitialValue = "100" });
        program.Tags.Add(new Tag { Name = "ProgStr", DataTypeName = "STRING", InitialValue = "'world'" });
        return p;
    }

    private static (Project P, SimulatedPlcServer Srv) BuildSim(Project source)
    {
        var srv = new SimulatedPlcServer(source, 0);
        srv.Start();
        return (source, srv);
    }

    private static CipClient Connect(SimulatedPlcServer srv)
    {
        var client = new CipClient("127.0.0.1", srv.Port);
        client.Connect();
        return client;
    }

    // ---------- tests ----------

    private static void UploadBasic()
    {
        var (_, srv) = BuildSim(BuildSourceProject());
        try
        {
            using var client = Connect(srv);
            var target = Project.CreateNew("TgtCtrl", "1756-L83E", "Tgt");
            var svc = new PlcTransferService(client);
            var report = svc.UploadTags(target);

            Program.Assert(report.SuccessCount >= 9, $"expected >=9 uploads, got {report.SuccessCount} (errors: {string.Join("; ", report.Errors)})");
            Program.Assert(report.Errors.Count == 0, $"no read errors, got: {string.Join("; ", report.Errors)}");

            // Controller tags landed in the controller scope.
            foreach (var name in new[] { "CtrlDint", "CtrlReal", "CtrlRealWhole", "CtrlStr", "CtrlArr", "CtrlBool", "CtrlWord" })
                Program.Assert(target.Controller.ControllerTags.Contains(name), $"controller tag {name} uploaded");

            // Program tags landed in the matching program scope.
            var tgtProg = target.Controller.Tasks["MainTask"]!.Programs[Prog]!;
            Program.Assert(tgtProg.Tags.Contains("ProgDint"), "program tag ProgDint uploaded");
            Program.Assert(tgtProg.Tags.Contains("ProgStr"), "program tag ProgStr uploaded");

            // TIMER/COUNTER now transfer via the struct handle (Update 35).
            Program.AssertEqual("TIMER", target.Controller.ControllerTags["Timer1"]?.DataTypeName, "TIMER uploaded via struct handle");
            Program.AssertEqual("COUNTER", target.Controller.ControllerTags["Ctr1"]?.DataTypeName, "COUNTER uploaded via struct handle");
            Program.Assert(!report.Skipped.Any(s => s.Contains("Timer1") || s.Contains("Ctr1")), "TIMER/COUNTER no longer skipped");
        }
        finally { srv.Dispose(); }
    }

    private static void UploadValues()
    {
        var (_, srv) = BuildSim(BuildSourceProject());
        try
        {
            using var client = Connect(srv);
            var target = Project.CreateNew("TgtCtrl", "1756-L83E", "Tgt");
            new PlcTransferService(client).UploadTags(target);

            var ct = target.Controller.ControllerTags;
            Program.AssertEqual("DINT", ct["CtrlDint"]!.DataTypeName, "CtrlDint type");
            Program.AssertEqual("7", ct["CtrlDint"]!.InitialValue, "CtrlDint value");
            Program.AssertEqual("REAL", ct["CtrlReal"]!.DataTypeName, "CtrlReal type");
            Program.AssertEqual("3.5", ct["CtrlReal"]!.InitialValue, "CtrlReal value");
            Program.AssertEqual("100.0", ct["CtrlRealWhole"]!.InitialValue, "REAL whole value gets decimal point");
            Program.AssertEqual("STRING", ct["CtrlStr"]!.DataTypeName, "CtrlStr type");
            Program.AssertEqual("'hello'", ct["CtrlStr"]!.InitialValue, "CtrlStr value");
            Program.AssertEqual(1, ct["CtrlArr"]!.Dimensions.Length, "CtrlArr rank (trimmed to declared dims)");
            Program.AssertEqual(3, ct["CtrlArr"]!.Dimensions[0], "CtrlArr dim0");
            Program.AssertEqual("[10,20,30]", ct["CtrlArr"]!.InitialValue, "CtrlArr array value");
            Program.AssertEqual("BOOL", ct["CtrlBool"]!.DataTypeName, "CtrlBool type");
            Program.AssertEqual("1", ct["CtrlBool"]!.InitialValue, "CtrlBool value");
            Program.AssertEqual("255", ct["CtrlWord"]!.InitialValue, "CtrlWord value");

            var tgtProg = target.Controller.Tasks["MainTask"]!.Programs[Prog]!;
            Program.AssertEqual("100", tgtProg.Tags["ProgDint"]!.InitialValue, "ProgDint value");
            Program.AssertEqual("'world'", tgtProg.Tags["ProgStr"]!.InitialValue, "ProgStr value");
            Program.AssertEqual(TagScope.Program, tgtProg.Tags["ProgDint"]!.Scope, "ProgDint scope");
            Program.AssertEqual(TagScope.Controller, ct["CtrlDint"]!.Scope, "CtrlDint scope");
        }
        finally { srv.Dispose(); }
    }

    private static void DownloadWritesValues()
    {
        // PLC-side project A (the download target) starts with different values than source B.
        var a = Project.CreateNew("PlcCtrl", "1756-L83E", "A");
        a.Controller.ControllerTags.Add(new Tag { Name = "Speed", DataTypeName = "DINT", InitialValue = "1" });
        a.Controller.ControllerTags.Add(new Tag { Name = "Msg", DataTypeName = "STRING", InitialValue = "'a'" });
        a.Controller.ControllerTags.Add(new Tag { Name = "Ctrl", DataTypeName = "DINT", InitialValue = "0" });
        var (_, srv) = BuildSim(a);

        try
        {
            using var client = Connect(srv);

            // Source project B carries the values to push.
            var b = Project.CreateNew("SrcCtrl", "1756-L83E", "B");
            b.Controller.ControllerTags.Add(new Tag { Name = "Speed", DataTypeName = "DINT", InitialValue = "42" });
            b.Controller.ControllerTags.Add(new Tag { Name = "Msg", DataTypeName = "STRING", InitialValue = "'changed'" });
            b.Controller.ControllerTags.Add(new Tag { Name = "Ctrl", DataTypeName = "DINT", InitialValue = "99" });

            var report = new PlcTransferService(client).DownloadTagValues(b);
            Program.Assert(report.Errors.Count == 0, $"no write errors, got: {string.Join("; ", report.Errors)}");
            Program.AssertEqual(3, report.SuccessCount, "3 tags downloaded");

            var mem = srv.Memory;
            Program.AssertEqual(42, mem.GetDint(mem.Resolve("Speed")), "Speed written to PLC");
            Program.AssertEqual("changed", mem.GetString(mem.Resolve("Msg")).Text, "Msg written to PLC");
            Program.AssertEqual(99, mem.GetDint(mem.Resolve("Ctrl")), "Ctrl written to PLC");
        }
        finally { srv.Dispose(); }
    }

    private static void MergeSkipsExisting()
    {
        var plc = Project.CreateNew("PlcCtrl", "1756-L83E", "Plc");
        plc.Controller.ControllerTags.Add(new Tag { Name = "CtrlDint", DataTypeName = "DINT", InitialValue = "7" });
        var (_, srv) = BuildSim(plc);

        try
        {
            using var client = Connect(srv);
            var target = Project.CreateNew("TgtCtrl", "1756-L83E", "Tgt");
            target.Controller.ControllerTags.Add(new Tag { Name = "CtrlDint", DataTypeName = "DINT", InitialValue = "999" });

            var report = new PlcTransferService(client).UploadTags(target);
            Program.Assert(report.Skipped.Any(s => s.Contains("CtrlDint") && s.Contains("already exists")), "existing tag reported skipped");
            Program.AssertEqual("999", target.Controller.ControllerTags["CtrlDint"]!.InitialValue, "existing tag value not overwritten");
        }
        finally { srv.Dispose(); }
    }

    private static void StructTransfer()
    {
        var plc = Project.CreateNew("PlcCtrl", "1756-L83E", "Plc");
        plc.Controller.ControllerTags.Add(new Tag { Name = "T1", DataTypeName = "TIMER", InitialValue = "[100,0]" });
        plc.Controller.ControllerTags.Add(new Tag { Name = "C1", DataTypeName = "COUNTER", InitialValue = "[5,0]" });
        plc.Controller.ControllerTags.Add(new Tag { Name = "Plain", DataTypeName = "DINT", InitialValue = "1" });
        var (_, srv) = BuildSim(plc);

        try
        {
            using var client = Connect(srv);
            var target = Project.CreateNew("TgtCtrl", "1756-L83E", "Tgt");
            var report = new PlcTransferService(client).UploadTags(target);

            var t1 = target.Controller.ControllerTags["T1"];
            Program.Assert(t1 != null && t1.DataTypeName == "TIMER", "TIMER declaration uploaded");
            Program.AssertEqual("[100,0]", t1!.InitialValue, "TIMER values round-trip positionally");
            var c1 = target.Controller.ControllerTags["C1"];
            Program.Assert(c1 != null && c1.DataTypeName == "COUNTER", "COUNTER declaration uploaded");
            Program.AssertEqual("[5,0]", c1!.InitialValue, "COUNTER values round-trip positionally");
            Program.Assert(target.Controller.ControllerTags.Contains("Plain"), "non-struct still uploaded");
            Program.Assert(!report.Skipped.Any(s => s.Contains("T1") || s.Contains("C1")), "TIMER/COUNTER not skipped");
            Program.Assert(report.Errors.Count == 0, $"no read errors, got: {string.Join("; ", report.Errors)}");
        }
        finally { srv.Dispose(); }
    }

    private static void BoolArrayTransfer()
    {
        var plc = Project.CreateNew("PlcCtrl", "1756-L83E", "Plc");
        plc.Controller.ControllerTags.Add(new Tag { Name = "BA", DataTypeName = "BOOL", Dimensions = new[] { 4 }, InitialValue = "[1,0,1,1]" });
        var (_, srv) = BuildSim(plc);
        try
        {
            using var client = Connect(srv);

            // Upload: the listing reports BOOL[4] as 0xC1 with 4-byte elements; values decode
            // from the DWORD-per-element wire form into a positional literal.
            var target = Project.CreateNew("TgtCtrl", "1756-L83E", "Tgt");
            var report = new PlcTransferService(client).UploadTags(target);
            var ba = target.Controller.ControllerTags["BA"];
            Program.Assert(ba != null && ba.DataTypeName == "BOOL", "BOOL array uploaded");
            Program.AssertEqual("[1,0,1,1]", ba!.InitialValue, "BOOL values round-trip");
            Program.Assert(!report.Skipped.Any(s => s.Contains("BA")), "BOOL array no longer skipped");

            // Download: pack source values into the DWORD-per-element wire form and push them to
            // a second controller whose BOOL array starts at zero.
            var tgt2 = Project.CreateNew("Tgt2Ctrl", "1756-L83E", "Tgt2");
            tgt2.Controller.ControllerTags.Add(new Tag { Name = "BA", DataTypeName = "BOOL", Dimensions = new[] { 4 }, InitialValue = "[0,0,0,0]" });
            var (_, srv2) = BuildSim(tgt2);
            try
            {
                using var client2 = Connect(srv2);
                var dl = new PlcTransferService(client2).DownloadTagValues(plc);
                Program.Assert(dl.Errors.Count == 0, $"download clean, got: {string.Join("; ", dl.Errors)}");
                Program.Assert(dl.Transferred.Contains("BA"), "BOOL array downloaded");
                var wire = client2.ReadTag("BA", 4);
                Program.Assert(wire.Success && wire.Data.Length == 16, "BOOL[N] read returns 4 DWORDs");
                Program.AssertEqual(1, BitConverter.ToInt32(wire.Data, 0), "element 0 = 1");
                Program.AssertEqual(0, BitConverter.ToInt32(wire.Data, 4), "element 1 = 0");
                Program.AssertEqual(1, BitConverter.ToInt32(wire.Data, 8), "element 2 = 1");
                Program.AssertEqual(1, BitConverter.ToInt32(wire.Data, 12), "element 3 = 1");
            }
            finally { srv2.Dispose(); }
        }
        finally { srv.Dispose(); }
    }

    private static void StringArrayTransfer()
    {
        var plc = Project.CreateNew("PlcCtrl", "1756-L83E", "Plc");
        plc.Controller.ControllerTags.Add(new Tag { Name = "SA", DataTypeName = "STRING", Dimensions = new[] { 2 }, InitialValue = "['hi','yo']" });
        var (_, srv) = BuildSim(plc);
        try
        {
            using var client = Connect(srv);

            // Upload: STRING[2] lists as struct handle 0xFCEE with 88-byte elements; the payload
            // decodes into a positional quoted literal.
            var target = Project.CreateNew("TgtCtrl", "1756-L83E", "Tgt");
            var report = new PlcTransferService(client).UploadTags(target);
            var sa = target.Controller.ControllerTags["SA"];
            Program.Assert(sa != null && sa.DataTypeName == "STRING", "STRING array uploaded");
            Program.AssertEqual("['hi','yo']", sa!.InitialValue, "STRING values round-trip");
            Program.Assert(!report.Skipped.Any(s => s.Contains("SA")), "STRING array no longer skipped");

            // Download: contiguous 88-byte elements pushed to a zeroed controller.
            var tgt2 = Project.CreateNew("Tgt2Ctrl", "1756-L83E", "Tgt2");
            tgt2.Controller.ControllerTags.Add(new Tag { Name = "SA", DataTypeName = "STRING", Dimensions = new[] { 2 }, InitialValue = "" });
            var (_, srv2) = BuildSim(tgt2);
            try
            {
                using var client2 = Connect(srv2);
                var dl = new PlcTransferService(client2).DownloadTagValues(plc);
                Program.Assert(dl.Errors.Count == 0, $"download clean, got: {string.Join("; ", dl.Errors)}");
                Program.Assert(dl.Transferred.Contains("SA"), "STRING array downloaded");
                var wire = client2.ReadTag("SA", 2);
                Program.Assert(wire.Success && wire.Data.Length == 176, "STRING[2] read returns 176 bytes");
                Program.AssertEqual(2, BitConverter.ToInt32(wire.Data, 0), "element 0 length = 2");
                Program.AssertEqual((byte)'h', wire.Data[4], "element 0 char 0");
                Program.AssertEqual((byte)'i', wire.Data[5], "element 0 char 1");
                Program.AssertEqual(2, BitConverter.ToInt32(wire.Data, 88), "element 1 length = 2");
                Program.AssertEqual((byte)'y', wire.Data[92], "element 1 char 0");
                Program.AssertEqual((byte)'o', wire.Data[93], "element 1 char 1");
            }
            finally { srv2.Dispose(); }
        }
        finally { srv.Dispose(); }
    }

    private static void TimerArrayTransfer()
    {
        var plc = Project.CreateNew("PlcCtrl", "1756-L83E", "Plc");
        plc.Controller.ControllerTags.Add(new Tag { Name = "TA", DataTypeName = "TIMER", Dimensions = new[] { 2 }, InitialValue = "[1000,0,2000,5]" });
        plc.Controller.ControllerTags.Add(new Tag { Name = "CA", DataTypeName = "COUNTER", Dimensions = new[] { 2 }, InitialValue = "[100,10,200,20]" });
        var (_, srv) = BuildSim(plc);
        try
        {
            using var client = Connect(srv);

            // Upload: flat positional literals per 12-byte element.
            var target = Project.CreateNew("TgtCtrl", "1756-L83E", "Tgt");
            var report = new PlcTransferService(client).UploadTags(target);
            var ta = target.Controller.ControllerTags["TA"];
            Program.Assert(ta != null && ta.DataTypeName == "TIMER" && ta.Dimensions.Length == 1 && ta.Dimensions[0] == 2,
                "TIMER[2] declaration uploaded");
            Program.AssertEqual("[1000,0,2000,5]", ta!.InitialValue, "TIMER array values round-trip");
            var ca = target.Controller.ControllerTags["CA"];
            Program.AssertEqual("[100,10,200,20]", ca!.InitialValue, "COUNTER array values round-trip");
            Program.Assert(!report.Skipped.Any(s => s.Contains("TA") || s.Contains("CA")), "TIMER/COUNTER arrays no longer skipped");

            // Download: per-element wire structs (status@0, PRE@4, ACC@8) land on a zeroed controller.
            var tgt2 = Project.CreateNew("Tgt2Ctrl", "1756-L83E", "Tgt2");
            tgt2.Controller.ControllerTags.Add(new Tag { Name = "TA", DataTypeName = "TIMER", Dimensions = new[] { 2 } });
            tgt2.Controller.ControllerTags.Add(new Tag { Name = "CA", DataTypeName = "COUNTER", Dimensions = new[] { 2 } });
            var (_, srv2) = BuildSim(tgt2);
            try
            {
                using var client2 = Connect(srv2);
                var dl = new PlcTransferService(client2).DownloadTagValues(plc);
                Program.Assert(dl.Errors.Count == 0, $"download clean, got: {string.Join("; ", dl.Errors)}");
                Program.Assert(dl.Transferred.Contains("TA"), "TIMER array downloaded");
                var wire = client2.ReadTag("TA", 2);
                Program.Assert(wire.Success && wire.Data.Length == 24, "TIMER[2] read returns 24 bytes");
                Program.AssertEqual(1000, BitConverter.ToInt32(wire.Data, 4), "element 0 PRE on the wire");
                Program.AssertEqual(0, BitConverter.ToInt32(wire.Data, 8), "element 0 ACC on the wire");
                Program.AssertEqual(2000, BitConverter.ToInt32(wire.Data, 16), "element 1 PRE on the wire");
                Program.AssertEqual(5, BitConverter.ToInt32(wire.Data, 20), "element 1 ACC on the wire");
            }
            finally { srv2.Dispose(); }
        }
        finally { srv.Dispose(); }
    }

    private static void UdtArrayTransfer()
    {
        var plc = Project.CreateNew("PlcCtrl", "1756-L83E", "Plc");
        var motor = new UserDataType { Name = "Motor" };
        motor.Members.Add(new UdtMember { Name = "Speed", DataTypeName = "DINT" });
        motor.Members.Add(new UdtMember { Name = "Run", DataTypeName = "BOOL" });
        plc.Controller.DataTypes.Add(motor);
        plc.Controller.ControllerTags.Add(new Tag { Name = "MA", DataTypeName = "Motor", Dimensions = new[] { 2 }, InitialValue = "[[10,1],[20,0]]" });
        var (_, srv) = BuildSim(plc);
        try
        {
            using var client = Connect(srv);

            // Upload: nested positional literal, one member group per element.
            var tgt = Project.CreateNew("TgtCtrl", "1756-L83E", "Tgt");
            var tgtMotor = new UserDataType { Name = "Motor" };
            tgtMotor.Members.Add(new UdtMember { Name = "Speed", DataTypeName = "DINT" });
            tgtMotor.Members.Add(new UdtMember { Name = "Run", DataTypeName = "BOOL" });
            tgt.Controller.DataTypes.Add(tgtMotor);
            var report = new PlcTransferService(client).UploadTags(tgt);
            var ma = tgt.Controller.ControllerTags["MA"];
            Program.Assert(ma != null && ma.DataTypeName == "Motor" && ma.Dimensions.Length == 1 && ma.Dimensions[0] == 2,
                "Motor[2] declaration uploaded");
            Program.AssertEqual("[[10,1],[20,0]]", ma!.InitialValue, "UDT array values round-trip");
            Program.Assert(!report.Skipped.Any(s => s.Contains("MA")), "UDT array no longer skipped");

            // Download: per-element raw copy lands on a zeroed controller.
            var tgt2 = Project.CreateNew("Tgt2Ctrl", "1756-L83E", "Tgt2");
            var tgt2Motor = new UserDataType { Name = "Motor" };
            tgt2Motor.Members.Add(new UdtMember { Name = "Speed", DataTypeName = "DINT" });
            tgt2Motor.Members.Add(new UdtMember { Name = "Run", DataTypeName = "BOOL" });
            tgt2.Controller.DataTypes.Add(tgt2Motor);
            tgt2.Controller.ControllerTags.Add(new Tag { Name = "MA", DataTypeName = "Motor", Dimensions = new[] { 2 } });
            var (_, srv2) = BuildSim(tgt2);
            try
            {
                using var client2 = Connect(srv2);
                var dl = new PlcTransferService(client2).DownloadTagValues(plc);
                Program.Assert(dl.Errors.Count == 0, $"download clean, got: {string.Join("; ", dl.Errors)}");
                Program.AssertEqual(10, client2.ReadInt32("MA[0].Speed"), "element 0 Speed");
                Program.Assert(client2.ReadBool("MA[0].Run"), "element 0 Run");
                Program.AssertEqual(20, client2.ReadInt32("MA[1].Speed"), "element 1 Speed");
                Program.Assert(!client2.ReadBool("MA[1].Run"), "element 1 Run");
            }
            finally { srv2.Dispose(); }
        }
        finally { srv.Dispose(); }
    }

    private static void UdtTransfer()
    {
        // PLC-side project with a UDT, two instances, and a TIMER (which must stay skipped).
        var plc = Project.CreateNew("PlcCtrl", "1756-L83E", "Plc");
        var motor = new UserDataType { Name = "Motor" };
        motor.Members.Add(new UdtMember { Name = "Speed", DataTypeName = "DINT" });
        motor.Members.Add(new UdtMember { Name = "Run", DataTypeName = "BOOL" });
        plc.Controller.DataTypes.Add(motor);
        plc.Controller.ControllerTags.Add(new Tag { Name = "M1", DataTypeName = "Motor", InitialValue = "[42,1]" });
        plc.Controller.ControllerTags.Add(new Tag { Name = "M2", DataTypeName = "Motor", InitialValue = "[7,0]" });
        plc.Controller.ControllerTags.Add(new Tag { Name = "T1", DataTypeName = "TIMER" });
        var (_, srv) = BuildSim(plc);

        try
        {
            using var client = Connect(srv);

            // --- Upload into a target that defines the UDT: declaration + values round-trip.
            var tgt = Project.CreateNew("TgtCtrl", "1756-L83E", "Tgt");
            var tgtMotor = new UserDataType { Name = "Motor" };
            tgtMotor.Members.Add(new UdtMember { Name = "Speed", DataTypeName = "DINT" });
            tgtMotor.Members.Add(new UdtMember { Name = "Run", DataTypeName = "BOOL" });
            tgt.Controller.DataTypes.Add(tgtMotor);

            var report = new PlcTransferService(client).UploadTags(tgt);
            Program.Assert(report.Errors.Count == 0, $"no errors, got: {string.Join("; ", report.Errors)}");
            Program.Assert(tgt.Controller.ControllerTags.Contains("M1"), "M1 uploaded");
            Program.AssertEqual("Motor", tgt.Controller.ControllerTags["M1"]!.DataTypeName, "M1 type is the UDT");
            Program.AssertEqual("[42,1]", tgt.Controller.ControllerTags["M1"]!.InitialValue, "M1 values round-trip");
            Program.AssertEqual("[7,0]", tgt.Controller.ControllerTags["M2"]!.InitialValue, "M2 values round-trip");
            Program.AssertEqual("TIMER", tgt.Controller.ControllerTags["T1"]?.DataTypeName, "TIMER uploaded via struct handle alongside the UDT");

            // --- Upload into a target WITHOUT the UDT: declaration skipped with a clear reason.
            var tgt2 = Project.CreateNew("TgtCtrl2", "1756-L83E", "Tgt2");
            var report2 = new PlcTransferService(client).UploadTags(tgt2);
            Program.Assert(!tgt2.Controller.ControllerTags.Contains("M1"), "M1 not fabricated without the UDT");
            Program.Assert(report2.Skipped.Any(s => s.Contains("M1") && s.Contains("not defined")), "missing-UDT skip reported");

            // --- Download: mutate the PLC, then restore from the uploaded project.
            client.WriteInt32("M1.Speed", 999);
            client.MaskedWrite("M2.Run", 0xFF, 0x01);
            Program.AssertEqual(999, client.ReadInt32("M1.Speed"), "PLC value mutated before restore");

            var dl = new PlcTransferService(client).DownloadTagValues(tgt);
            Program.Assert(dl.Errors.Count == 0, $"download clean, got: {string.Join("; ", dl.Errors)}");
            Program.Assert(dl.Transferred.Contains("M1") && dl.Transferred.Contains("M2"), "both UDT instances downloaded");
            Program.AssertEqual(42, client.ReadInt32("M1.Speed"), "M1.Speed restored by round-trip");

            var mem = srv.Memory;
            Program.Assert(!mem.GetBool(mem.Resolve("M2.Run")), "M2.Run restored to 0");
        }
        finally { srv.Dispose(); }
    }

    private static void RoundTrip()
    {
        var plc = Project.CreateNew("PlcCtrl", "1756-L83E", "Plc");
        plc.Controller.ControllerTags.Add(new Tag { Name = "CtrlDint", DataTypeName = "DINT", InitialValue = "7" });
        plc.Controller.ControllerTags.Add(new Tag { Name = "CtrlStr", DataTypeName = "STRING", InitialValue = "'hello'" });
        plc.Controller.ControllerTags.Add(new Tag { Name = "CtrlArr", DataTypeName = "DINT", Dimensions = new[] { 3 }, InitialValue = "[10,20,30]" });
        var (_, srv) = BuildSim(plc);

        try
        {
            using var client = Connect(srv);
            var svc = new PlcTransferService(client);

            // Upload PLC -> project T.
            var t = Project.CreateNew("TgtCtrl", "1756-L83E", "Tgt");
            svc.UploadTags(t);

            // Mutate the PLC values so a download from T is observable.
            client.WriteInt32("CtrlDint", 999);
            client.WriteString("CtrlStr", "clobbered");
            Program.AssertEqual(999, client.ReadInt32("CtrlDint"), "PLC value mutated before restore");

            // Download T -> PLC restores the uploaded values.
            var report = svc.DownloadTagValues(t);
            Program.Assert(report.Errors.Count == 0, $"restore download clean: {string.Join("; ", report.Errors)}");

            Program.AssertEqual(7, client.ReadInt32("CtrlDint"), "DINT restored by round-trip");
            Program.AssertEqual("hello", client.ReadString("CtrlStr"), "STRING restored by round-trip");
            var arr = client.ReadTag("CtrlArr", 3);
            Program.AssertEqual(10, BitConverter.ToInt32(arr.Data, 0), "array element 0 restored");
            Program.AssertEqual(30, BitConverter.ToInt32(arr.Data, 8), "array element 2 restored");
        }
        finally { srv.Dispose(); }
    }

    /// <summary>Logic transfer over the simulator extension (class 0x6D): a push replaces the
    /// controller's routine bodies and declares missing tags; the running engine executes the new
    /// logic immediately; a pull round-trips routines and declarations into a fresh project.</summary>
    private static void LogicTransferPushPull()
    {
        // Server-side project: Start drives Motor.
        var serverProj = Project.CreateNew("SimCtrl", "1756-L83E", "Srv");
        var srvProg = serverProj.Controller.Tasks["MainTask"]!.Programs[Prog]!;
        srvProg.Tags.Add(new Tag { Name = "Start", DataTypeName = "BOOL" });
        srvProg.Tags.Add(new Tag { Name = "Motor", DataTypeName = "BOOL" });
        srvProg.MainRoutine!.Ladder!.Rungs.Add(new LadderRung { Number = 1, Root = L5kRungText.ParseRung("XIC(Start)OTE(Motor);") });

        // Client-side project: different logic — Sensor drives Alarm.
        var clientProj = Project.CreateNew("Ed", "1756-L83E", "Cli");
        var cliProg = clientProj.Controller.Tasks["MainTask"]!.Programs[Prog]!;
        cliProg.Tags.Add(new Tag { Name = "Sensor", DataTypeName = "BOOL" });
        cliProg.Tags.Add(new Tag { Name = "Alarm", DataTypeName = "BOOL" });
        cliProg.MainRoutine!.Ladder!.Rungs.Add(new LadderRung { Number = 1, Root = L5kRungText.ParseRung("XIC(Sensor)OTE(Alarm);") });

        var (_, srv) = BuildSim(serverProj);
        try
        {
            using var client = Connect(srv);
            var svc = new PlcTransferService(client);
            Program.Assert(svc.SupportsLogicTransfer(), "simulator answers the logic-transfer extension");

            var status = svc.PushLogic(clientProj);
            Program.Assert(status == 0, $"push accepted, status 0x{status:X2}");

            // Pushed tag declarations arrive on the controller (program scope).
            var listed = client.ListTags(Prog);
            Program.Assert(listed.Any(t => t.Name == "Sensor"), "push created Sensor on the controller");
            Program.Assert(listed.Any(t => t.Name == "Alarm"), "push created Alarm on the controller");

            // The controller now runs the pushed logic: Sensor=1 drives Alarm, Motor stays 0.
            client.WriteBool("MainProgram:Sensor", true);
            srv.Engine.Scan(); // prescan
            srv.Engine.Scan(); // run
            Program.Assert(client.ReadBool("MainProgram:Alarm"), "pushed logic executes on the controller (Sensor=1 -> Alarm=1)");
            Program.Assert(!client.ReadBool("MainProgram:Motor"), "the replaced logic no longer runs (Motor stays 0)");

            // Pull it back into a fresh project: routines + declarations round-trip.
            var target = Project.CreateNew("Tgt", "1756-L83E", "Tgt");
            var status2 = svc.PullLogic(target, out int routines, out _);
            Program.Assert(status2 == 0, $"pull accepted, status 0x{status2:X2}");
            Program.Assert(routines >= 1, $"pulled routines, got {routines}");
            var tgtProg = target.Controller.Tasks["MainTask"]!.Programs[Prog]!;
            Program.Assert(tgtProg.MainRoutine!.Ladder!.Rungs.Count == 1, "one rung pulled");
            var rungText = L5kRungText.SerializeRung(tgtProg.MainRoutine.Ladder.Rungs[0].Root!);
            Program.AssertEqual("XIC(Sensor)OTE(Alarm);", rungText, "pulled rung text matches source");
            Program.Assert(tgtProg.Tags.Find("Sensor") != null && tgtProg.Tags.Find("Alarm") != null,
                "pulled tag declarations present");
        }
        finally { srv.Dispose(); }
    }

    /// <summary>Update 68: project-vs-PLC verify. A project that matches the controller's logic
    /// verifies clean; a project with different logic reports the differences.</summary>
    private static void VerifyAgainstPlc()
    {
        // Controller-side project: Start drives Motor.
        var serverProj = Project.CreateNew("SimCtrl", "1756-L83E", "Srv");
        var srvProg = serverProj.Controller.Tasks["MainTask"]!.Programs[Prog]!;
        srvProg.Tags.Add(new Tag { Name = "Start", DataTypeName = "BOOL" });
        srvProg.Tags.Add(new Tag { Name = "Motor", DataTypeName = "BOOL" });
        srvProg.MainRoutine!.Ladder!.Rungs.Add(new LadderRung { Number = 1, Root = L5kRungText.ParseRung("XIC(Start)OTE(Motor);") });

        var (_, srv) = BuildSim(serverProj);
        try
        {
            using var client = Connect(srv);
            var svc = new PlcTransferService(client);

            // An identical project verifies clean (Matches = true, no differences).
            var same = Project.CreateNew("SimCtrl", "1756-L83E", "Srv");
            var sameProg = same.Controller.Tasks["MainTask"]!.Programs[Prog]!;
            sameProg.Tags.Add(new Tag { Name = "Start", DataTypeName = "BOOL" });
            sameProg.Tags.Add(new Tag { Name = "Motor", DataTypeName = "BOOL" });
            sameProg.MainRoutine!.Ladder!.Rungs.Add(new LadderRung { Number = 1, Root = L5kRungText.ParseRung("XIC(Start)OTE(Motor);") });
            var match = svc.VerifyAgainstPlc(same);
            Program.Assert(match != null, "verify returns a result against the simulator");
            Program.Assert(match!.Matches, "identical project verifies clean against the PLC");
            Program.AssertEqual(0, match.Differences.Count, "no differences for an identical project");

            // A different project reports differences (Matches = false).
            var diff = Project.CreateNew("SimCtrl", "1756-L83E", "Srv");
            var diffProg = diff.Controller.Tasks["MainTask"]!.Programs[Prog]!;
            diffProg.Tags.Add(new Tag { Name = "Sensor", DataTypeName = "BOOL" });
            diffProg.Tags.Add(new Tag { Name = "Alarm", DataTypeName = "BOOL" });
            diffProg.MainRoutine!.Ladder!.Rungs.Add(new LadderRung { Number = 1, Root = L5kRungText.ParseRung("XIC(Sensor)OTE(Alarm);") });
            var mismatch = svc.VerifyAgainstPlc(diff);
            Program.Assert(mismatch != null && !mismatch.Matches, "different project does not verify clean");
            Program.Assert(mismatch!.Differences.Count > 0, "differences reported for a different project");
        }
        finally { srv.Dispose(); }
    }
}