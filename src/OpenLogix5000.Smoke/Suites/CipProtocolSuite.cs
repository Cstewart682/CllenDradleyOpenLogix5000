using System.Text;
using System.Threading;
using OpenLogix5000.Core.Comm;
using OpenLogix5000.Core.L5k;
using OpenLogix5000.Core.Model;

namespace OpenLogix5000.Smoke;

/// <summary>
/// EtherNet/IP + CIP protocol tests: golden wire bytes (validated against the libplctag
/// ab_server framing test layout), path codec round-trips, and full client↔simulator
/// end-to-end sessions including running the real scan engine over the wire.
/// </summary>
internal static class CipProtocolSuite
{
    private const string Prog = "MainProgram";

    public static void Register()
    {
        Program.Test("cip: SendRRData golden bytes (libplctag framing layout)", SendRrDataGoldenBytes);
        Program.Test("cip: RegisterSession golden bytes", RegisterSessionGoldenBytes);
        Program.Test("cip: path encoding (symbolic padding, program, index, bit exclusion)", PathEncoding);
        Program.Test("cip: IOI decode round-trip", IoiDecodeRoundTrip);
        Program.Test("eip: client<->simulator end-to-end (read/write/string/array/list)", EndToEnd);
        Program.Test("eip: engine run — seal-in + TON over the wire", EngineOverTheWire);
        Program.Test("eip: masked bit write + bit read", MaskedBitWrite);
        Program.Test("eip: unknown tag -> 0x05, unknown service -> 0x08", ErrorPaths);
        Program.Test("eip: fragmented read continuation", FragmentedRead);
        Program.Test("eip: identity UDP discovery", IdentityDiscovery);
        Program.Test("eip: session register/unregister", SessionLifecycle);
    }

    // ---------- golden wire bytes ----------

    private static void SendRrDataGoldenBytes()
    {
        var cip = new byte[] { 0x4C, 0x03, 0x20, 0x6B, 0x25, 0x00, 0x00, 0x00, 0x01, 0x00 };
        var pkt = EipProtocol.BuildSendRrData(0x12345678, 0x9ABCDEF0, cip);

        Program.AssertEqual(24 + 16 + cip.Length, pkt.Length, "total packet length");
        Program.AssertEqual((ushort)0x006F, (ushort)(pkt[0] | (pkt[1] << 8)), "command = SendRRData");
        Program.AssertEqual((ushort)(16 + cip.Length), (ushort)(pkt[2] | (pkt[3] << 8)), "length = CPF header + CIP");
        Program.AssertEqual(0x12345678u, (uint)pkt[4] | ((uint)pkt[5] << 8) | ((uint)pkt[6] << 16) | ((uint)pkt[7] << 24), "session handle");
        Program.AssertEqual(0u, (uint)pkt[8] | ((uint)pkt[9] << 8) | ((uint)pkt[10] << 16) | ((uint)pkt[11] << 24), "status = 0");
        // sender context @12..19
        Program.AssertEqual(0x9ABCDEF0ul, ReadU64(pkt, 12), "sender context");
        // CPF: interface(4) timeout(2) count(2) @24..29, items @30+
        Program.AssertEqual((ushort)0, (ushort)(pkt[24] | (pkt[25] << 8)), "interface handle = 0");
        Program.AssertEqual((ushort)2, (ushort)(pkt[30] | (pkt[31] << 8)), "item count = 2");
        Program.AssertEqual((ushort)0x0000, (ushort)(pkt[32] | (pkt[33] << 8)), "item1 = null address");
        Program.AssertEqual((ushort)0x0000, (ushort)(pkt[34] | (pkt[35] << 8)), "item1 length = 0");
        Program.AssertEqual((ushort)0x00B2, (ushort)(pkt[36] | (pkt[37] << 8)), "item2 = unconnected data");
        Program.AssertEqual((ushort)cip.Length, (ushort)(pkt[38] | (pkt[39] << 8)), "item2 length = CIP length");
        for (int i = 0; i < cip.Length; i++)
            Program.AssertEqual(cip[i], pkt[40 + i], $"CIP byte {i} @ packet offset 40");
    }

    private static void RegisterSessionGoldenBytes()
    {
        var pkt = EipProtocol.BuildRegisterSession(0x1122334455667788);
        Program.AssertEqual(28, pkt.Length, "24-byte header + 4-byte command data");
        Program.AssertEqual((ushort)0x0065, (ushort)(pkt[0] | (pkt[1] << 8)), "command = RegisterSession");
        Program.AssertEqual((ushort)4, (ushort)(pkt[2] | (pkt[3] << 8)), "length = 4");
        Program.AssertEqual(0x1122334455667788ul, ReadU64(pkt, 12), "sender context");
        Program.AssertEqual((byte)1, pkt[24], "protocol version = 1");
        Program.AssertEqual((byte)0, pkt[25], "version high = 0");
        Program.AssertEqual((byte)0, pkt[26], "option flags = 0");
        Program.AssertEqual((byte)0, pkt[27], "option flags high = 0");
    }

    private static void AssertBytes(byte[] expected, byte[] actual, string what) =>
        Program.Assert(expected.SequenceEqual(actual),
            $"{what}: expected [{string.Join(",", expected.Select(x => x.ToString("X2")))}] got [{string.Join(",", actual.Select(x => x.ToString("X2")))}]");

    private static ulong ReadU64(byte[] b, int offset)
    {
        ulong v = 0;
        for (int i = 0; i < 8; i++) v |= (ulong)b[offset + i] << (8 * i);
        return v;
    }

    // ---------- path codec ----------

    private static void PathEncoding()
    {
        // "Motor" (5 chars, odd) -> symbolic + pad
        AssertBytes(
            new byte[] { 0x91, 0x05, 0x4D, 0x6F, 0x74, 0x6F, 0x72, 0x00 },
            CipPathCodec.BuildIoi(CipPathCodec.Parse("Motor")),
            "symbolic segment padded to word");

        // "Ab" (2 chars, even) -> no pad
        AssertBytes(
            new byte[] { 0x91, 0x02, 0x41, 0x62 },
            CipPathCodec.BuildIoi(CipPathCodec.Parse("Ab")),
            "even-length symbolic unpadded");

        // "Prog:Motor" -> program symbolic + tag symbolic
        AssertBytes(
            new byte[] { 0x91, 0x04, 0x50, 0x72, 0x6F, 0x67, 0x91, 0x05, 0x4D, 0x6F, 0x74, 0x6F, 0x72, 0x00 },
            CipPathCodec.BuildIoi(CipPathCodec.Parse("Prog:Motor")),
            "program scope = leading symbolic");

        // "Tag[3]" -> symbolic(padded) + 8-bit index
        AssertBytes(
            new byte[] { 0x91, 0x03, 0x54, 0x61, 0x67, 0x00, 0x28, 0x03 },
            CipPathCodec.BuildIoi(CipPathCodec.Parse("Tag[3]")),
            "array index = 0x28 segment");

        // Bit selectors stay out of the IOI
        var bitPath = CipPathCodec.Parse("Word.5");
        Program.AssertEqual(5, bitPath.BitIndex, "bit index parsed");
        AssertBytes(
            new byte[] { 0x91, 0x04, 0x57, 0x6F, 0x72, 0x64 },
            CipPathCodec.BuildIoi(bitPath),
            "bit excluded from IOI");

        // Tag-list paths
        AssertBytes(
            new byte[] { 0x20, 0x6B, 0x25, 0x00, 0x00, 0x00 },
            CipPathCodec.BuildTagListIoi(null),
            "controller tag-list path");
        var progList = CipPathCodec.BuildTagListIoi("MainProgram");
        Program.AssertEqual((byte)0x91, progList[0], "program list starts with symbolic");
        Program.Assert(Encoding.ASCII.GetString(progList, 2, 19) == "PROGRAM:MainProgram", "PROGRAM: prefix");
    }

    private static void IoiDecodeRoundTrip()
    {
        var ioi = CipPathCodec.BuildIoi(CipPathCodec.Parse("Prog:Motor.Speed[2]"));
        var decoded = CipPathCodec.ParseIoi(ioi);
        Program.AssertEqual("Prog", decoded.RootName, "first symbolic = root");
        Program.AssertEqual(3, decoded.Segments.Count, "segment count");
        Program.AssertEqual(CipPathSegment.Member, decoded.Segments[0].Kind, "Motor is member");
        Program.AssertEqual("Speed", decoded.Segments[1].Name, "Speed member");
        Program.AssertEqual(CipPathSegment.Array, decoded.Segments[2].Kind, "index segment");
        Program.AssertEqual(2, decoded.Segments[2].Indices[0], "index value");
        Program.AssertEqual("Prog.Motor.Speed[2]", CipPathCodec.FormatPath(decoded), "format round-trip");
    }

    // ---------- simulator fixtures ----------

    private static (Project P, SimulatedPlcServer Srv) BuildSim()
    {
        var p = Project.CreateNew("SimCtrl", "1756-L83E", "Sim");
        var program = p.Controller.Tasks["MainTask"]!.Programs[Prog]!;
        program.Tags.Add(new Tag { Name = "Start", DataTypeName = "BOOL" });
        program.Tags.Add(new Tag { Name = "Stop", DataTypeName = "BOOL" });
        program.Tags.Add(new Tag { Name = "Motor", DataTypeName = "BOOL" });
        program.Tags.Add(new Tag { Name = "Speed", DataTypeName = "DINT", InitialValue = "100" });
        program.Tags.Add(new Tag { Name = "Word1", DataTypeName = "DINT" });
        program.Tags.Add(new Tag { Name = "Msg", DataTypeName = "STRING", InitialValue = "'hello'" });
        program.Tags.Add(new Tag { Name = "Timer1", DataTypeName = "TIMER" });
        program.Tags.Add(new Tag { Name = "Arr", DataTypeName = "DINT", Dimensions = new[] { 3 }, InitialValue = "[10,20,30]" });

        p.Controller.ControllerTags.Add(new Tag { Name = "CtrlTag", DataTypeName = "DINT", InitialValue = "7" });
        p.Controller.ControllerTags.Add(new Tag { Name = "BigArr", DataTypeName = "DINT", Dimensions = new[] { 200 } });

        var ladder = program.MainRoutine!.Ladder!;
        ladder.Rungs.Add(new LadderRung { Number = 1, Root = L5kRungText.ParseRung("XIO(Stop)[XIC(Start),XIC(Motor)]OTE(Motor);") });
        ladder.Rungs.Add(new LadderRung { Number = 2, Root = L5kRungText.ParseRung("XIC(Start)TON(Timer1,100);") });

        var srv = new SimulatedPlcServer(p, 0);
        srv.Start();
        return (p, srv);
    }

    private static CipClient Connect(SimulatedPlcServer srv)
    {
        var client = new CipClient("127.0.0.1", srv.Port);
        client.Connect();
        return client;
    }

    // ---------- end-to-end ----------

    private static void EndToEnd()
    {
        var (_, srv) = BuildSim();
        try
        {
            using var client = Connect(srv);
            Program.Assert(client.SessionHandle != 0, "session handle assigned");

            // Initial values
            Program.Assert(!client.ReadBool($"{Prog}:Start"), "Start initial false");
            Program.AssertEqual(100, client.ReadInt32($"{Prog}:Speed"), "DINT initial value");
            Program.AssertEqual(7, client.ReadInt32("CtrlTag"), "controller-scope tag");
            Program.AssertEqual("hello", client.ReadString($"{Prog}:Msg"), "STRING initial value");
            var arr1 = client.ReadTag($"{Prog}:Arr[1]");
            Program.AssertEqual(20, BitConverter.ToInt32(arr1.Data, 0), "array element [1]");

            // Writes
            client.WriteInt32($"{Prog}:Speed", 250);
            Program.AssertEqual(250, client.ReadInt32($"{Prog}:Speed"), "DINT write");
            client.WriteReal($"{Prog}:Speed", 3.5f);
            Program.Assert(Math.Abs(client.ReadReal($"{Prog}:Speed") - 3.5f) < 1e-6, "REAL write");
            client.WriteString($"{Prog}:Msg", "world");
            Program.AssertEqual("world", client.ReadString($"{Prog}:Msg"), "STRING write");
            client.WriteBool($"{Prog}:Start", true);
            Program.Assert(client.ReadBool($"{Prog}:Start"), "BOOL write");

            // Tag listing — program scope
            var progTags = client.ListTags(Prog);
            Program.Assert(progTags.Any(t => t.Name == "Speed"), "program listing has Speed");
            var speed = progTags.First(t => t.Name == "Speed");
            Program.AssertEqual((ushort)0x00C4, speed.CipType, "Speed CIP type = DINT");
            var arr = progTags.First(t => t.Name == "Arr");
            Program.AssertEqual(3, arr.Dimensions[0], "Arr dimension");
            Program.AssertEqual((ushort)0x00A0, progTags.First(t => t.Name == "Msg").CipType, "Msg CIP type = struct");
            Program.AssertEqual((ushort)0x00A0, progTags.First(t => t.Name == "Timer1").CipType, "Timer CIP type = struct");

            // Tag listing — controller scope
            var ctrlTags = client.ListTags();
            Program.Assert(ctrlTags.Any(t => t.Name == "CtrlTag"), "controller listing has CtrlTag");
            Program.Assert(ctrlTags.Any(t => t.Name == "BigArr"), "controller listing has BigArr");
            Program.Assert(!ctrlTags.Any(t => t.Name == "Speed"), "controller listing excludes program tags");
        }
        finally
        {
            srv.Dispose();
        }
    }

    private static void EngineOverTheWire()
    {
        var (_, srv) = BuildSim();
        try
        {
            using var client = Connect(srv);
            srv.RunEngine = true;

            client.WriteBool($"{Prog}:Start", true);
            Thread.Sleep(400); // ~40 scans at 10 ms

            Program.Assert(client.ReadBool($"{Prog}:Motor"), "seal-in: Motor energized by Start");

            var tmr = client.ReadTag($"{Prog}:Timer1");
            Program.AssertEqual((ushort)0x00A0, tmr.CipType, "TIMER served as struct");
            Program.AssertEqual(12, tmr.Data.Length, "TIMER wire size = 12 bytes");
            int status = BitConverter.ToInt32(tmr.Data, 0);
            int acc = BitConverter.ToInt32(tmr.Data, 8);
            Program.Assert((status & (1 << 29)) != 0, "TIMER .DN set (wire bit 29)");
            Program.Assert(acc >= 100, $"TIMER .ACC >= PRE (got {acc})");

            // Start drops: seal-in holds Motor; TON resets ACC.
            client.WriteBool($"{Prog}:Start", false);
            Thread.Sleep(150);
            Program.Assert(client.ReadBool($"{Prog}:Motor"), "seal-in holds Motor after Start drops");
            var tmr2 = client.ReadTag($"{Prog}:Timer1");
            Program.AssertEqual(0, BitConverter.ToInt32(tmr2.Data, 8), "TON resets ACC when EN false");

            // Stop breaks the seal.
            client.WriteBool($"{Prog}:Stop", true);
            Thread.Sleep(150);
            Program.Assert(!client.ReadBool($"{Prog}:Motor"), "Stop breaks seal-in");
        }
        finally
        {
            srv.Dispose();
        }
    }

    private static void MaskedBitWrite()
    {
        var (_, srv) = BuildSim();
        try
        {
            using var client = Connect(srv);
            var writeStatus = client.MaskedWrite($"{Prog}:Word1", 8, 8);
            Program.AssertEqual((byte)0x00, writeStatus, "masked write CIP status");
            Program.AssertEqual(8, client.ReadInt32($"{Prog}:Word1"), "masked write sets bit 3");
            Program.Assert(client.ReadBool($"{Prog}:Word1.3"), "bit read extracts bit 3");
            Program.Assert(!client.ReadBool($"{Prog}:Word1.4"), "bit read extracts bit 4 (clear)");
            client.WriteBool($"{Prog}:Word1.3", false);
            Program.AssertEqual(0, client.ReadInt32($"{Prog}:Word1"), "masked write clears bit 3");
        }
        finally
        {
            srv.Dispose();
        }
    }

    private static void ErrorPaths()
    {
        var (_, srv) = BuildSim();
        try
        {
            using var client = Connect(srv);

            var missing = client.ReadTag($"{Prog}:NoSuchTag");
            Program.AssertEqual((byte)0x05, missing.Status, "unknown tag -> path destination unknown");

            // Unknown service on the known tag class -> 0x08.
            var raw = new byte[] { 0x99, 0x03, 0x20, 0x6B, 0x25, 0x00, 0x00, 0x00 };
            var reply = client.SendCipRequest(raw);
            Program.AssertEqual((byte)0x08, reply[1], "unknown service -> service not supported");
        }
        finally
        {
            srv.Dispose();
        }
    }

    private static void FragmentedRead()
    {
        var (_, srv) = BuildSim();
        try
        {
            using var client = Connect(srv);

            // BigArr = DINT[200] = 800 bytes; server fragments at 496 bytes per chunk.
            var ioi = CipPathCodec.BuildIoi(CipPathCodec.Parse("BigArr"));
            Program.AssertEqual(4, ioi.Length / 2, "BigArr IOI = 4 words");

            var frag1Req = new List<byte> { 0x52, (byte)(ioi.Length / 2) };
            frag1Req.AddRange(ioi);
            frag1Req.AddRange(BitConverter.GetBytes((uint)0));
            frag1Req.AddRange(BitConverter.GetBytes((ushort)250));
            var frag1 = client.SendCipRequest(frag1Req.ToArray());
            Program.AssertEqual((byte)0x06, frag1[1], "first fragment -> status 0x06 (more to come)");

            var frag2Req = new List<byte> { 0x52, (byte)(ioi.Length / 2) };
            frag2Req.AddRange(ioi);
            frag2Req.AddRange(BitConverter.GetBytes((uint)496));
            frag2Req.AddRange(BitConverter.GetBytes((ushort)250));
            var frag2 = client.SendCipRequest(frag2Req.ToArray());
            Program.AssertEqual((byte)0x00, frag2[1], "final fragment -> status 0x00");
        }
        finally
        {
            srv.Dispose();
        }
    }

    private static void IdentityDiscovery()
    {
        var (_, srv) = BuildSim();
        try
        {
            var identity = CipClient.ListIdentity("127.0.0.1", srv.Port, 2500);
            if (identity == null)
            {
                // UDP first-packet loss under load: one retry before declaring failure.
                Thread.Sleep(200);
                identity = CipClient.ListIdentity("127.0.0.1", srv.Port, 2500);
            }
            Program.Assert(identity != null, "identity response received");
            Program.AssertEqual((ushort)0x0001, identity!.VendorId, "vendor = Rockwell");
            Program.Assert(identity.ProductName.StartsWith("OpenLogix5000"), "product name");
            Program.AssertEqual((byte)33, identity.MajorRev, "major revision from controller");
        }
        finally
        {
            srv.Dispose();
        }
    }

    private static void SessionLifecycle()
    {
        var (_, srv) = BuildSim();
        try
        {
            using var client = Connect(srv);
            Program.Assert(client.SessionHandle != 0, "handle assigned on connect");
            Program.Assert(client.IsConnected, "connected");
            client.Disconnect();
            Program.Assert(!client.IsConnected, "disconnected");
            // Reconnect transparently re-registers.
            Program.AssertEqual(100, client.ReadInt32($"{Prog}:Speed"), "reads work after re-register");
            Program.Assert(client.SessionHandle != 0, "new session handle");
        }
        finally
        {
            srv.Dispose();
        }
    }
}