using System.Text;
using OpenLogix5000.Core.Comm;

namespace OpenLogix5000.Smoke;

/// <summary>
/// DF1 driver tests: CRC-16/ARC golden vector, frame build/parse round-trips for CRC and BCC
/// error checking (including DLE double-stuffing), and full session exchanges against the
/// in-process DF1 PLC simulator (typed-logical read/write, extended address fields, NAK paths).
/// Wire constants are sourced from publication 1770-RM516 (see Df1WireProfile provenance).
/// </summary>
internal static class Df1Suite
{
    public static void Register()
    {
        Program.Test("df1: CRC-16/ARC golden vector", CrcGoldenVector);
        Program.Test("df1: frame round-trip (CRC)", FrameRoundTripCrc);
        Program.Test("df1: frame round-trip (BCC)", FrameRoundTripBcc);
        Program.Test("df1: DLE double-stuffing", DleStuffing);
        Program.Test("df1: corrupted check field rejected", CorruptedCheckRejected);
        Program.Test("df1: session read/write vs simulated PLC", SessionReadWrite);
        Program.Test("df1: extended address fields (>254)", ExtendedAddressFields);
        Program.Test("df1: unknown word -> NAK -> session error", UnknownWordNaks);
        Program.Test("df1: tag map allocation + seeding", TagMapAllocation);
    }

    private static void AssertBytes(byte[] expected, byte[] actual, string what) =>
        Program.Assert(expected.SequenceEqual(actual), $"{what}: expected [{Convert.ToHexString(expected)}], got [{Convert.ToHexString(actual)}]");

    // ---------- wire layer ----------

    private static void CrcGoldenVector()
    {
        // CRC-16/ARC (reflected 0x8005 form = 0xA001, init 0) check value for "123456789".
        var crc = new Df1Crc16(0xA001, 0x0000);
        Program.AssertEqual((ushort)0xBB3D, crc.Compute(Encoding.ASCII.GetBytes("123456789")), "CRC-16/ARC check");
        // The RM516 profile must use exactly these constants.
        var profile = Df1WireProfile.TestProfile();
        Program.AssertEqual((ushort)0xA001, profile.CrcPolynomial, "profile polynomial");
        Program.AssertEqual((ushort)0x0000, profile.CrcInitial, "profile init");
    }

    private static void FrameRoundTripCrc()
    {
        var profile = Df1WireProfile.TestProfile();
        var cfg = new Df1DriverConfig { ErrorCheck = Df1ErrorCheck.Crc };
        var fields = new byte[] { 0x07, 0x89, 0x00, 0x00, 0x04, 0x00 }; // N7:0 size 4 bytes

        var frame = Df1FrameCodec.BuildFrame(profile, cfg, 0, 0, 0x0F, 0xA2, 0, 0x0001, fields);

        // DLE STX ... DLE ETX ... CRC lo hi  (last four bytes: DLE ETX lo hi)
        Program.Assert(frame[0] == 0x10 && frame[1] == 0x02, "opens with DLE STX");
        Program.Assert(frame[^4] == 0x10 && frame[^3] == 0x03, "closes with DLE ETX before check");
        Program.AssertEqual(frame.Length, 2 + 7 + fields.Length + 2 + 2, "frame length (header+packet+ETX+CRC)");

        Program.Assert(Df1FrameCodec.TryParseFrame(profile, cfg, frame, frame.Length, 0, out var parsed, out int consumed), "frame parses");
        Program.AssertEqual(frame.Length, consumed, "whole frame consumed");
        Program.AssertEqual((byte)0, parsed.Dst, "dst");
        Program.AssertEqual((byte)0, parsed.Src, "src");
        Program.AssertEqual((byte)0x0F, parsed.Cmd, "cmd");
        Program.AssertEqual((byte)0xA2, parsed.Fnc, "fnc");
        Program.AssertEqual((byte)0, parsed.Sts, "sts");
        Program.AssertEqual((ushort)0x0001, parsed.Tns, "tns");
        AssertBytes(fields, parsed.Data, "command fields");
    }

    private static void FrameRoundTripBcc()
    {
        var profile = Df1WireProfile.TestProfile();
        var cfg = new Df1DriverConfig { ErrorCheck = Df1ErrorCheck.Bcc };
        var fields = new byte[] { 0x07, 0x89, 0x0A, 0x00, 0x02, 0x00, 0x2A, 0x00 };

        var frame = Df1FrameCodec.BuildFrame(profile, cfg, 0, 0, 0x0F, 0xAA, 0, 0x0007, fields);

        // BCC frame: one check byte, no hi byte.
        Program.AssertEqual(frame.Length, 2 + 7 + fields.Length + 2 + 1, "BCC frame length");
        Program.Assert(Df1FrameCodec.TryParseFrame(profile, cfg, frame, frame.Length, 0, out var parsed, out _), "BCC frame parses");
        Program.AssertEqual((byte)0x0F, parsed.Cmd, "cmd");
        Program.AssertEqual((byte)0xAA, parsed.Fnc, "fnc");
        AssertBytes(fields, parsed.Data, "write fields");
    }

    private static void DleStuffing()
    {
        var profile = Df1WireProfile.TestProfile();
        var cfg = new Df1DriverConfig { ErrorCheck = Df1ErrorCheck.Crc };

        // A payload byte equal to DLE (0x10) must appear doubled on the wire and un-stuff on parse.
        var fields = new byte[] { 0x10, 0x10, 0x89, 0x10 };   // three DLE bytes in the payload
        var frame = Df1FrameCodec.BuildFrame(profile, cfg, 0, 0, 0x0F, 0xA2, 0, 0, fields);

        // Count stuffed DLEs inside the packet region (after DLE STX, before DLE ETX).
        int stuffCount = 0;
        for (int i = 2; i < frame.Length - 4; i++)
            if (frame[i] == 0x10 && frame[i + 1] == 0x10) { stuffCount++; i++; }
        Program.AssertEqual(3, stuffCount, "three DLE payload bytes double-stuffed");

        Program.Assert(Df1FrameCodec.TryParseFrame(profile, cfg, frame, frame.Length, 0, out var parsed, out _), "stuffed frame parses");
        AssertBytes(fields, parsed.Data, "un-stuffed payload matches");
    }

    private static void CorruptedCheckRejected()
    {
        var profile = Df1WireProfile.TestProfile();
        var cfg = new Df1DriverConfig { ErrorCheck = Df1ErrorCheck.Crc };
        var frame = Df1FrameCodec.BuildFrame(profile, cfg, 0, 0, 0x0F, 0xA2, 0, 1, new byte[] { 7, 0x89, 0, 0, 2, 0 });

        frame[^2] ^= 0xFF; // corrupt the CRC low byte
        Program.Assert(!Df1FrameCodec.TryParseFrame(profile, cfg, frame, frame.Length, 0, out _, out _), "corrupted CRC rejected");

        var cfgBcc = new Df1DriverConfig { ErrorCheck = Df1ErrorCheck.Bcc };
        var frameBcc = Df1FrameCodec.BuildFrame(profile, cfgBcc, 0, 0, 0x0F, 0xA2, 0, 1, new byte[] { 7, 0x89, 0, 0, 2, 0 });
        frameBcc[^1] ^= 0x01; // corrupt BCC
        Program.Assert(!Df1FrameCodec.TryParseFrame(profile, cfgBcc, frameBcc, frameBcc.Length, 0, out _, out _), "corrupted BCC rejected");
    }

    // ---------- session layer ----------

    private static (Df1Session Session, SimulatedTransport Transport) NewSession(out Df1SimulatedPlc plc)
    {
        plc = new Df1SimulatedPlc(Df1WireProfile.TestProfile());
        var cfg = new Df1DriverConfig { ErrorCheck = Df1ErrorCheck.Crc, MaxDf1Retries = 1, ResponseTimeoutMs = 200 };
        var transport = new SimulatedTransport(cfg, plc);
        var session = new Df1Session(Df1WireProfile.TestProfile(), cfg, transport);
        session.Connect();
        return (session, transport);
    }

    private static void SessionReadWrite()
    {
        var (session, _) = NewSession(out var plc);
        plc.Seed(7, 0, new short[] { 1, 2, 3 });

        var values = session.ReadWords(7, 0, 3);
        Program.AssertEqual(3, values.Length, "read count");
        Program.AssertEqual((short)1, values[0], "word 0");
        Program.AssertEqual((short)2, values[1], "word 1");
        Program.AssertEqual((short)3, values[2], "word 2");

        session.WriteWords(7, 10, new short[] { -5, 300 });
        var readBack = session.ReadWords(7, 10, 2);
        Program.AssertEqual((short)-5, readBack[0], "written word 0");
        Program.AssertEqual((short)300, readBack[1], "written word 1");

        // Overwrite seeded words.
        session.WriteWords(7, 0, new short[] { 99 });
        Program.AssertEqual((short)99, session.ReadWords(7, 0, 1)[0], "overwrite");
    }

    private static void ExtendedAddressFields()
    {
        var (session, _) = NewSession(out var plc);
        // File and element above 254 use the 0xFF + 16-bit LE encoding (RM516 7-17).
        plc.Seed(300, 600, new short[] { 0x1234 });
        var values = session.ReadWords(300, 600, 1);
        Program.AssertEqual((short)0x1234, values[0], "extended file/element round-trip");
    }

    private static void UnknownWordNaks()
    {
        var (session, _) = NewSession(out var plc);
        plc.Seed(7, 0, new short[] { 1 });
        // N7:50 was never seeded -> PLC NAKs -> session exhausts retries and throws Df1Exception.
        bool threw = false;
        try { session.ReadWords(7, 50, 1); }
        catch (Df1Exception) { threw = true; }
        Program.Assert(threw, "NAK exhaustion surfaces as Df1Exception");

        // Seeding afterwards makes the same address readable (retry semantics intact).
        plc.Seed(7, 50, new short[] { 42 });
        Program.AssertEqual((short)42, session.ReadWords(7, 50, 1)[0], "readable after seed");
    }

    private static void TagMapAllocation()
    {
        // A project with mixed tag types exercises allocation, skipping and seeding.
        var project = OpenLogix5000.Core.Model.Project.CreateNew("Ctrl", "1756-L83E", "P");
        project.Controller.ControllerTags.Add(new OpenLogix5000.Core.Model.Tag { Name = "CtrlDint", DataTypeName = "DINT", InitialValue = "7" });
        var program = project.Controller.AllPrograms.First();
        program.Tags.Add(new OpenLogix5000.Core.Model.Tag { Name = "Speed", DataTypeName = "DINT", InitialValue = "100" });
        program.Tags.Add(new OpenLogix5000.Core.Model.Tag { Name = "Word1", DataTypeName = "INT", InitialValue = "-2" });
        program.Tags.Add(new OpenLogix5000.Core.Model.Tag { Name = "Sp", DataTypeName = "REAL", InitialValue = "2.5" });
        program.Tags.Add(new OpenLogix5000.Core.Model.Tag { Name = "Arr", DataTypeName = "DINT", Dimensions = new[] { 3 }, InitialValue = "[10,20,30]" });
        program.Tags.Add(new OpenLogix5000.Core.Model.Tag { Name = "Msg", DataTypeName = "STRING" }); // unsupported -> skipped
        program.Tags.Add(new OpenLogix5000.Core.Model.Tag { Name = "Flag", DataTypeName = "BOOL" });  // unsupported -> skipped

        var map = Df1TagMap.Build(project);

        Program.Assert(map.TryGet("CtrlDint", out var e1), "controller tag mapped");
        Program.AssertEqual(2, e1.Words, "DINT = 2 words");
        Program.Assert(map.TryGet("MainProgram:Speed", out var e2), "program tag mapped");
        Program.Assert(map.TryGet("MainProgram:Word1", out var e3), "INT mapped");
        Program.AssertEqual(1, e3.Words, "INT = 1 word");
        Program.Assert(map.TryGet("MainProgram:Sp", out var e4), "REAL mapped");
        Program.Assert(map.TryGet("MainProgram:Arr", out var e5), "array mapped");
        Program.AssertEqual(6, e5.Words, "DINT[3] = 6 words");
        Program.Assert(!map.TryGet("MainProgram:Msg", out _), "STRING skipped");
        Program.Assert(!map.TryGet("MainProgram:Flag", out _), "BOOL skipped");

        // Elements are allocated sequentially without overlap.
        Program.AssertEqual(0, e1.Element, "first element 0");
        Program.Assert(e2.Element >= e1.Element + e1.Words, "no overlap after CtrlDint");
        Program.Assert(e3.Element >= e2.Element + e2.Words, "no overlap after Speed");
        Program.Assert(e4.Element >= e3.Element + e3.Words, "no overlap after Word1");
        Program.Assert(e5.Element >= e4.Element + e4.Words, "no overlap after Sp");

        // Seeding: integers as two's-complement word pairs, REAL as IEEE-754 bits.
        var speedWords = Df1TagMap.SeedWords(program.Tags.Find("Speed")!);
        Program.AssertEqual((short)100, speedWords[0], "Speed word 0");
        Program.AssertEqual((short)0, speedWords[1], "Speed word 1 (positive)");

        var word1 = Df1TagMap.SeedWords(program.Tags.Find("Word1")!);
        Program.AssertEqual((short)-2, word1[0], "Word1 negative");

        var sp = Df1TagMap.SeedWords(program.Tags.Find("Sp")!);
        int bits = (sp[0] & 0xFFFF) | (sp[1] << 16);
        Program.AssertEqual(2.5f, BitConverter.ToSingle(BitConverter.GetBytes(bits), 0), "Sp seeded as float bits");
    }
}