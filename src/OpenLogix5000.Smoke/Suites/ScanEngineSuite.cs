using OpenLogix5000.Core.Execution;
using OpenLogix5000.Core.L5k;
using OpenLogix5000.Core.Model;

namespace OpenLogix5000.Smoke;

/// <summary>
/// Scan-engine + tag-memory + L5K-text self-tests. Semantics verified against the captured
/// official Studio 5000 help pages (docs\raw-help\): TON/TOF/RTO/CTU/CTD/RES/ONS/OSR/OSF.
/// Remember: the FIRST Scan() call performs prescan actions and skips logic evaluation
/// (official prescan phase), so tests start with an explicit prescan scan.
/// </summary>
internal static class ScanEngineSuite
{
    private const string Prog = "MainProgram";

    public static void Register()
    {
        Program.Test("l5k: simple series rung round-trip", L5kSimpleRoundTrip);
        Program.Test("l5k: parallel branch round-trip", L5kParallelRoundTrip);
        Program.Test("l5k: operands preserved verbatim", L5kVerbatimOperands);
        Program.Test("l5k: empty rung + invalid text", L5kEmptyAndInvalid);
        Program.Test("values: initial-value literals (radix/real/string/array)", InitialValueLiterals);
        Program.Test("udt: member resolution + aggregate init", UdtMembers);
        Program.Test("scan: seal-in start/hold/stop circuit", SealInCircuit);
        Program.Test("scan: TON timing, done, pause, reset (official)", TonTiming);
        Program.Test("scan: TOF off-delay + DN double-negative (official)", TofBehavior);
        Program.Test("scan: RTO retentive + RES (official)", RtoRetentive);
        Program.Test("scan: CTU count-up + DN level + RES (official)", CtuCounting);
        Program.Test("scan: CTD count-down edge memory (official)", CtdCounting);
        Program.Test("scan: MOV radix + LES + ADD + MVM mask", MoveCompareMath);
        Program.Test("scan: ONS storage-bit one-shot (official)", OneShotBehavior);
        Program.Test("scan: JSR subroutine call + retention", JsrCall);
        Program.Test("scan: XIO/OTL/OTU basics", LatchUnlatch);
        Program.Test("force: ForceCurrent freezes reads; unforce restores live value", ForceFreezesValue);
        Program.Test("force: ForceValue applies a typed literal", ForceToTypedValue);
        Program.Test("force: forced input drives scan logic", ForceDrivesLogic);
        Program.Test("force: force tracking + selective / unforce-all", ForceTracking);
        Program.Test("search: cross-reference finds tag uses across rungs", CrossReferenceFindsTagUses);
        Program.Test("search: whole-word match avoids substring false-positives", CrossReferenceWordMatch);
        Program.Test("search: ReplaceAll rewrites whole-word operands", ReplaceAllOperands);
        Program.Test("scan: inhibited task does not execute its programs", InhibitedTaskDoesNotScan);
        Program.Test("scan: FBC bit compare — all-mode + one-at-a-time (.IN) + result array", FbcBitCompare);
        Program.Test("scan: keyswitch mode gate + major-fault halt + recovery", KeyswitchAndFaultGates);
    }

    // ---------- setup helpers ----------

    private static Tag T(string name, string type = "BOOL", string initial = "") =>
        new() { Name = name, DataTypeName = type, InitialValue = initial };

    private static (Project P, TagMemory Mem, ScanEngine Eng) Setup(string[] rungs, params Tag[] tags)
    {
        var p = Project.CreateNew("SmokeCtrl", "1756-L83E", "Smoke");
        var program = p.Controller.Tasks["MainTask"]!.Programs[Prog]!;
        foreach (var t in tags) program.Tags.Add(t);
        var ladder = program.MainRoutine!.Ladder!;
        int n = 1;
        foreach (var text in rungs)
            ladder.Rungs.Add(new LadderRung { Number = n++, Root = L5kRungText.ParseRung(text) });
        var mem = TagMemory.FromProject(p);
        var eng = new ScanEngine(p, mem);
        return (p, mem, eng);
    }

    private static bool Bit(TagMemory mem, string path) => mem.GetBool(mem.Resolve(path, Prog));
    private static void SetBit(TagMemory mem, string path, bool v) => mem.SetBool(mem.Resolve(path, Prog), v);
    private static int Int(TagMemory mem, string path) => mem.GetDint(mem.Resolve(path, Prog));
    private static void SetInt(TagMemory mem, string path, int v) => mem.SetDint(mem.Resolve(path, Prog), v);

    /// <summary>First scan = prescan phase (official): actions applied, logic not evaluated.</summary>
    private static void Prescan(ScanEngine eng) => eng.Scan();

    // ---------- L5K text ----------

    private static void L5kSimpleRoundTrip()
    {
        const string text = "XIC(a)XIO(b)OTE(c);";
        var root = L5kRungText.ParseRung(text);
        Program.AssertEqual(text, L5kRungText.SerializeRung(root), "round-trip");
    }

    private static void L5kParallelRoundTrip()
    {
        const string text = "XIO(Stop)[XIC(Start),XIC(Motor)]OTE(Motor);";
        var root = L5kRungText.ParseRung(text);
        Program.Assert(root is RungSequence { Elements.Count: 3 }, "tree shape: 3 series elements");
        Program.Assert(root is RungSequence s && s.Elements[1] is RungParallel { Branches.Count: 2 }, "parallel group with 2 branches");
        Program.AssertEqual(text, L5kRungText.SerializeRung(root), "round-trip");
    }

    private static void L5kVerbatimOperands()
    {
        // Real-world shapes from ref-l5x samples.
        Program.AssertEqual("MOVE(1234,LocalDint);", L5kRungText.SerializeRung(L5kRungText.ParseRung("MOV(1234,LocalDint);")));
        Program.AssertEqual("TON(Timer1,100);", L5kRungText.SerializeRung(L5kRungText.ParseRung("TON(Timer1,100);")));
        Program.AssertEqual("MOVE('a,b',Dest);", L5kRungText.SerializeRung(L5kRungText.ParseRung("MOV('a,b',Dest);")), "comma inside string literal");
        Program.AssertEqual("JSR(MySub,0,0);", L5kRungText.SerializeRung(L5kRungText.ParseRung("JSR(MySub,0,0);")));
        var parsed = (RungSequence)L5kRungText.ParseRung("MOV('a,b',Dest);");
        var mov = (InstructionNode)parsed.Elements[0];
        Program.AssertEqual(2, mov.Instruction.Operands.Count, "operand count");
        Program.AssertEqual("'a,b'", mov.Instruction.Operands[0], "string operand kept whole");
    }

    private static void L5kEmptyAndInvalid()
    {
        Program.AssertEqual(";", L5kRungText.SerializeRung(L5kRungText.ParseRung(";")));
        Program.Assert(!L5kRungText.CanParse("XIC(unclosed", out _), "unterminated operand list rejected");
        Program.Assert(!L5kRungText.CanParse("OTE)", out _), "stray close-paren rejected");
        try
        {
            L5kRungText.ParseRung("[XIC(a)");
            throw new InvalidOperationException("should have thrown");
        }
        catch (L5kParseException) { /* expected */ }
    }

    // ---------- initial values / UDT ----------

    private static void InitialValueLiterals()
    {
        var (_, mem, _) = Setup(Array.Empty<string>(),
            T("RadixInt", "DINT", "16#FF"),
            T("OctInt", "DINT", "8#17"),
            T("BinByte", "BYTE", "2#1010"),
            T("NegInt", "DINT", "-42"),
            T("RealTag", "REAL", "1.5e+002"),
            T("StrTag", "STRING", "'hello'"),
            new Tag { Name = "ArrTag", DataTypeName = "DINT", Dimensions = new[] { 3 }, InitialValue = "[1,2,3]" });

        Program.AssertEqual(255, Int(mem, "RadixInt"), "16#FF");
        Program.AssertEqual(15, Int(mem, "OctInt"), "8#17");
        Program.AssertEqual(10, (int)mem.InstanceOf("BinByte").Data[0], "2#1010");
        Program.AssertEqual(-42, Int(mem, "NegInt"), "negative decimal");
        Program.Assert(Math.Abs(mem.GetReal(mem.Resolve("RealTag", Prog)) - 150.0) < 1e-6, "scientific real");

        var (len, text) = mem.GetString(mem.Resolve("StrTag", Prog));
        Program.AssertEqual(5, len, "string length");
        Program.AssertEqual("hello", text, "string value");

        Program.AssertEqual(1, Int(mem, "ArrTag[0]"), "array elem 0");
        Program.AssertEqual(2, Int(mem, "ArrTag[1]"), "array elem 1");
        Program.AssertEqual(3, Int(mem, "ArrTag[2]"), "array elem 2");
    }

    private static void UdtMembers()
    {
        var p = Project.CreateNew("SmokeCtrl", "1756-L83E", "Smoke");
        var udt = new UserDataType { Name = "MotorUDT" };
        udt.Members.Add(new UdtMember { Name = "Speed", DataTypeName = "DINT" });
        udt.Members.Add(new UdtMember { Name = "Run", DataTypeName = "BOOL" });
        udt.Members.Add(new UdtMember { Name = "Name", DataTypeName = "STRING", StringCapacity = 20 });
        p.Controller.DataTypes.Add(udt);

        var program = p.Controller.Tasks["MainTask"]!.Programs[Prog]!;
        program.Tags.Add(new Tag { Name = "Motor1", DataTypeName = "MotorUDT", InitialValue = "[1750,1,'pump#1']" });
        program.Tags.Add(new Tag { Name = "CtrlWord", DataTypeName = "DINT", InitialValue = "16#AB00" });

        var mem = TagMemory.FromProject(p);

        var speed = mem.Resolve("Motor1.Speed", Prog);
        Program.Assert(speed.IsValid, "Motor1.Speed resolves");
        Program.AssertEqual(1750, mem.GetDint(speed), "Speed initial value");

        var run = mem.Resolve("Motor1.Run", Prog);
        Program.Assert(run.IsValid, "Motor1.Run resolves");
        Program.Assert(mem.GetBool(run), "Run bit initial value");

        var name = mem.Resolve("Motor1.Name", Prog);
        Program.Assert(name.IsValid, "Motor1.Name resolves");
        var (nlen, ntext) = mem.GetString(name);
        Program.AssertEqual(6, nlen, "Name length");
        Program.AssertEqual("pump#1", ntext, "Name value");

        // unknown member must fail cleanly
        Program.Assert(!mem.Resolve("Motor1.Nope", Prog).IsValid, "unknown member rejected");
    }

    // ---------- bit logic ----------

    private static void SealInCircuit()
    {
        var (_, mem, eng) = Setup(
            new[] { "XIO(Stop)[XIC(Start),XIC(Motor)]OTE(Motor);" },
            T("Start"), T("Stop"), T("Motor"));

        Prescan(eng);
        Program.Assert(!Bit(mem, "Motor"), "motor off after prescan");

        SetBit(mem, "Start", true);
        eng.Scan();
        Program.Assert(Bit(mem, "Motor"), "motor on after start");

        SetBit(mem, "Start", false);
        eng.Scan();
        Program.Assert(Bit(mem, "Motor"), "motor sealed through its own contact");

        SetBit(mem, "Stop", true);
        eng.Scan();
        Program.Assert(!Bit(mem, "Motor"), "stop breaks the seal");
        Program.AssertEqual(0, eng.Faults.Count, "no faults");
    }

    private static void LatchUnlatch()
    {
        var (_, mem, eng) = Setup(
            new[] { "XIC(SetIn)OTL(Latched);", "XIC(ResetIn)OTU(Latched);" },
            T("SetIn"), T("ResetIn"), T("Latched"));

        Prescan(eng);
        SetBit(mem, "SetIn", true);
        eng.Scan();
        Program.Assert(Bit(mem, "Latched"), "latch sets");
        SetBit(mem, "SetIn", false);
        eng.Scan();
        Program.Assert(Bit(mem, "Latched"), "latch retains");
        SetBit(mem, "ResetIn", true);
        eng.Scan();
        Program.Assert(!Bit(mem, "Latched"), "unlatch clears");
    }

    // ---------- timers ----------

    private static void TonTiming()
    {
        var (_, mem, eng) = Setup(
            new[] { "XIC(RunIn)TON(Timer1,100);" },
            T("RunIn", "BOOL", "1"),
            T("Timer1", "TIMER"));

        Prescan(eng); // prescan: EN/TT/DN cleared, ACC=0
        Program.Assert(!Bit(mem, "Timer1.EN"), "prescan clears .EN");

        // 11 evaluated scans at 10 ms/scan -> ACC reaches 100 on the 12th Scan() call.
        for (int i = 0; i < 11; i++) eng.Scan();
        Program.AssertEqual(100, Int(mem, "Timer1.ACC"), "ACC after 11 evaluations");
        Program.Assert(Bit(mem, "Timer1.DN"), ".DN set at preset");
        Program.Assert(!Bit(mem, "Timer1.TT"), ".TT cleared when done");
        Program.Assert(Bit(mem, "Timer1.EN"), ".EN tracks rung");

        eng.Scan(); // done + still enabled: paused, no further accumulation
        Program.AssertEqual(100, Int(mem, "Timer1.ACC"), "ACC frozen while done");

        SetBit(mem, "RunIn", false);
        eng.Scan();
        Program.Assert(!Bit(mem, "Timer1.EN") && !Bit(mem, "Timer1.TT") && !Bit(mem, "Timer1.DN"), "rung-false resets status");
        Program.AssertEqual(0, Int(mem, "Timer1.ACC"), "rung-false clears ACC");
        Program.AssertEqual(0, eng.Faults.Count, "no faults");
    }

    private static void TofBehavior()
    {
        var (_, mem, eng) = Setup(
            new[] { "XIC(RunIn)TOF(TOF1,50);" },
            T("RunIn", "BOOL", "1"),
            T("TOF1", "TIMER"));

        Prescan(eng); // prescan: .ACC = .PRE (official)

        eng.Scan(); // rung true: EN=1, TT=0, DN=1, ACC=0 (armed)
        Program.Assert(Bit(mem, "TOF1.EN") && Bit(mem, "TOF1.DN") && !Bit(mem, "TOF1.TT"), "rung true arms TOF");
        Program.AssertEqual(0, Int(mem, "TOF1.ACC"), "ACC cleared while enabled");

        SetBit(mem, "RunIn", false);
        eng.Scan(); // timing starts
        Program.Assert(!Bit(mem, "TOF1.EN"), ".EN follows rung");
        Program.Assert(Bit(mem, "TOF1.TT"), ".TT set while timing");
        Program.Assert(Bit(mem, "TOF1.DN"), ".DN stays 1 while not complete (double negative)");

        for (int i = 0; i < 5; i++) eng.Scan(); // 5 more scans -> ACC=50 -> complete
        Program.AssertEqual(50, Int(mem, "TOF1.ACC"), "TOF accumulated to preset");
        Program.Assert(!Bit(mem, "TOF1.TT"), ".TT cleared on completion");
        Program.Assert(!Bit(mem, "TOF1.DN"), ".DN cleared on completion (official)");

        eng.Scan(); // still false: holds completed state, no accumulation
        Program.AssertEqual(50, Int(mem, "TOF1.ACC"), "ACC frozen after completion");

        SetBit(mem, "RunIn", true);
        eng.Scan(); // re-arm
        Program.Assert(Bit(mem, "TOF1.EN") && Bit(mem, "TOF1.DN") && !Bit(mem, "TOF1.TT"), "re-arm on rung true");
        Program.AssertEqual(0, Int(mem, "TOF1.ACC"), "ACC cleared on re-arm");
    }

    private static void RtoRetentive()
    {
        var (_, mem, eng) = Setup(
            new[] { "XIC(RunIn)RTO(RTO1,30);", "XIC(ResetIn)RES(RTO1);" },
            T("RunIn", "BOOL", "1"),
            T("ResetIn"),
            T("RTO1", "TIMER"));

        Prescan(eng);
        for (int i = 0; i < 4; i++) eng.Scan(); // ACC: 0,10,20,30 -> done on 4th evaluation
        Program.Assert(Bit(mem, "RTO1.DN"), "RTO done at preset");
        Program.AssertEqual(30, Int(mem, "RTO1.ACC"), "RTO ACC");

        SetBit(mem, "RunIn", false);
        eng.Scan();
        Program.Assert(!Bit(mem, "RTO1.EN") && !Bit(mem, "RTO1.TT"), "rung-false clears .EN/.TT only");
        Program.Assert(Bit(mem, "RTO1.DN"), ".DN retained (retentive)");
        Program.AssertEqual(30, Int(mem, "RTO1.ACC"), ".ACC retained (retentive)");

        SetBit(mem, "RunIn", true);
        eng.Scan(); // .DN set => paused; no accumulation
        Program.AssertEqual(30, Int(mem, "RTO1.ACC"), "paused via .DN, no accumulation");

        SetBit(mem, "ResetIn", true);
        eng.Scan(); // RES clears status + ACC
        Program.AssertEqual(0, Int(mem, "RTO1.ACC"), "RES clears ACC");
        Program.Assert(!Bit(mem, "RTO1.DN") && !Bit(mem, "RTO1.EN") && !Bit(mem, "RTO1.TT"), "RES clears status bits");

        SetBit(mem, "ResetIn", false);
        eng.Scan(); // timing resumes from zero (.DN was cleared)
        Program.Assert(Bit(mem, "RTO1.TT"), "timing resumes after RES");
    }

    // ---------- counters ----------

    private static void CtuCounting()
    {
        var (_, mem, eng) = Setup(
            new[] { "XIC(Part)CTU(Cnt1,5);", "XIC(ResetIn)RES(Cnt1);" },
            T("Part"), T("ResetIn"),
            T("Cnt1", "COUNTER"));

        Prescan(eng); // prescan sets .CU=true (official: no invalid first-scan increment)

        SetBit(mem, "Part", true);
        eng.Scan();
        Program.AssertEqual(0, Int(mem, "Cnt1.ACC"), "no increment while .CU preset");

        SetBit(mem, "Part", false);
        eng.Scan(); // .CU cleared -> next rising edge counts

        for (int i = 0; i < 5; i++)
        {
            SetBit(mem, "Part", true);
            eng.Scan();
            SetBit(mem, "Part", false);
            eng.Scan();
        }
        Program.AssertEqual(5, Int(mem, "Cnt1.ACC"), "5 edges counted");
        Program.Assert(Bit(mem, "Cnt1.DN"), ".DN at preset");

        SetBit(mem, "Part", true);
        eng.Scan(); // keeps counting past preset; .DN remains set (official example)
        Program.AssertEqual(6, Int(mem, "Cnt1.ACC"), "counts past preset");
        Program.Assert(Bit(mem, "Cnt1.DN"), ".DN remains set");

        SetBit(mem, "Part", false);
        SetBit(mem, "ResetIn", true);
        eng.Scan();
        Program.AssertEqual(0, Int(mem, "Cnt1.ACC"), "RES clears ACC");
        Program.Assert(!Bit(mem, "Cnt1.DN"), "RES clears .DN");
    }

    private static void CtdCounting()
    {
        // CTD paired with preload: PRE=3, ACC=5. .DN (modeled: cleared when ACC<=PRE) starts set
        // (5>3), clears once ACC reaches PRE. The .DN rule is an inference — see ScanEngine.ExecCtd.
        var p = Project.CreateNew("SmokeCtrl", "1756-L83E", "Smoke");
        var program = p.Controller.Tasks["MainTask"]!.Programs[Prog]!;
        program.Tags.Add(new Tag { Name = "Part", DataTypeName = "BOOL" });
        program.Tags.Add(new Tag { Name = "Cnt2", DataTypeName = "COUNTER", InitialValue = "[3,5]" });
        program.MainRoutine!.Ladder!.Rungs.Add(new LadderRung { Number = 0, Root = L5kRungText.ParseRung("XIC(Part)CTD(Cnt2);") });
        var mem = TagMemory.FromProject(p);
        var eng = new ScanEngine(p, mem);

        Prescan(eng); // prescan sets .CD=true
        SetBit(mem, "Part", true);
        eng.Scan(); // first evaluation: .CD preset -> no decrement; .DN computed from ACC/PRE
        Program.AssertEqual(3, Int(mem, "Cnt2.PRE"), "PRE from aggregate init");
        Program.AssertEqual(5, Int(mem, "Cnt2.ACC"), "ACC from aggregate init");
        Program.Assert(Bit(mem, "Cnt2.DN"), ".DN initially set (ACC>PRE)");

        SetBit(mem, "Part", false);
        eng.Scan(); // .CD cleared -> next rising edge decrements
        SetBit(mem, "Part", true);
        eng.Scan(); // edge -> decrement
        Program.AssertEqual(4, Int(mem, "Cnt2.ACC"), "decremented once");

        SetBit(mem, "Part", false);
        eng.Scan();
        SetBit(mem, "Part", true);
        eng.Scan();
        Program.AssertEqual(3, Int(mem, "Cnt2.ACC"), "decremented twice");
        Program.Assert(!Bit(mem, "Cnt2.DN"), ".DN cleared at PRE (modeled rule)");
    }

    // ---------- math / move ----------

    private static void MoveCompareMath()
    {
        var (_, mem, eng) = Setup(
            new[]
            {
                "MOV(16#FF,MyInt);",
                "LES(MyInt,300)OTE(SmallFlag);",
                "ADD(MyInt,7,Sum);",
                "MVM(CtrlWordSrc,16#00FF,MvmDest);",
            },
            T("MyInt", "DINT"),
            T("Sum", "DINT"),
            T("SmallFlag"),
            T("CtrlWordSrc", "DINT", "16#1234"),
            T("MvmDest", "DINT", "16#AB00"));

        Prescan(eng);
        eng.Scan();

        Program.AssertEqual(255, Int(mem, "MyInt"), "MOV with radix literal");
        Program.Assert(Bit(mem, "SmallFlag"), "LES(255,300) true");
        Program.AssertEqual(262, Int(mem, "Sum"), "ADD 255+7");
        // MVM: (0xAB00 & ~0x00FF) | (0x1234 & 0x00FF) = 0xAB34
        Program.AssertEqual(0xAB34, Int(mem, "MvmDest"), "MVM masked merge");
        Program.AssertEqual(0, eng.Faults.Count, "no faults");
    }

    // ---------- one-shots ----------

    private static void OneShotBehavior()
    {
        var (_, mem, eng) = Setup(
            new[] { "XIC(Trigger)ONS(Pulse)OTE(Lamp);" },
            T("Trigger"), T("Pulse"), T("Lamp"));

        Prescan(eng); // official: ONS prescan sets storage bit TRUE (no first-scan trigger)
        Program.Assert(Bit(mem, "Pulse"), "prescan sets storage bit");

        SetBit(mem, "Trigger", true);
        eng.Scan();
        Program.Assert(!Bit(mem, "Lamp"), "no pulse on first true scan (storage preset)");

        SetBit(mem, "Trigger", false);
        eng.Scan();
        Program.Assert(!Bit(mem, "Pulse"), "storage cleared while rung false");

        SetBit(mem, "Trigger", true);
        eng.Scan();
        Program.Assert(Bit(mem, "Lamp"), "one-scan pulse on false-to-true edge");
        Program.Assert(Bit(mem, "Pulse"), "storage bit set after pulse");

        eng.Scan();
        Program.Assert(!Bit(mem, "Lamp"), "pulse lasts exactly one scan");
    }

    // ---------- program control ----------

    private static void JsrCall()
    {
        var p = Project.CreateNew("SmokeCtrl", "1756-L83E", "Smoke");
        var program = p.Controller.Tasks["MainTask"]!.Programs[Prog]!;
        program.Tags.Add(T("CallIt"));
        program.Tags.Add(T("SubCond"));
        program.Tags.Add(T("SubOut"));

        var main = program.MainRoutine!;
        main.Ladder!.Rungs.Add(new LadderRung { Number = 0, Root = L5kRungText.ParseRung("XIC(CallIt)JSR(Sub1);") });

        var sub = new Routine { Name = "Sub1", Language = RoutineLanguage.Ladder, Ladder = new LadderContent() };
        sub.Ladder.Rungs.Add(new LadderRung { Number = 0, Root = L5kRungText.ParseRung("XIC(SubCond)OTE(SubOut);") });
        program.Routines.Add(sub);

        var mem = TagMemory.FromProject(p);
        var eng = new ScanEngine(p, mem);

        Prescan(eng);
        SetBit(mem, "CallIt", true);
        SetBit(mem, "SubCond", true);
        eng.Scan();
        Program.Assert(Bit(mem, "SubOut"), "subroutine executed when JSR enabled");

        SetBit(mem, "CallIt", false);
        eng.Scan();
        Program.Assert(Bit(mem, "SubOut"), "subroutine output retained when not called");

        SetBit(mem, "SubCond", false);
        SetBit(mem, "CallIt", true);
        eng.Scan();
        Program.Assert(!Bit(mem, "SubOut"), "subroutine output follows its own logic");
        Program.AssertEqual(0, eng.Faults.Count, "no faults (routine found)");
    }

    // ---------- forcing ----------

    private static void ForceFreezesValue()
    {
        var (_, mem, _) = Setup(Array.Empty<string>(), T("Spd", "DINT", "5"));
        var inst = mem.InstanceOf("Spd");
        var r = mem.Resolve("Spd", Prog);

        Program.AssertEqual(5, mem.GetDint(r), "initial value");
        mem.ForceCurrent(inst);
        Program.Assert(mem.IsForced(inst), "tag reports forced");

        // A write during the force updates live memory, but reads stay frozen at the forced value.
        mem.SetDint(r, 99);
        Program.AssertEqual(5, mem.GetDint(r), "forced read ignores the live write");

        mem.Unforce(inst);
        Program.Assert(!mem.IsForced(inst), "tag reports unforced");
        Program.AssertEqual(99, mem.GetDint(r), "after unforce the live value is visible again");
    }

    private static void ForceToTypedValue()
    {
        var (_, mem, _) = Setup(Array.Empty<string>(), T("Spd", "DINT", "5"));
        var inst = mem.InstanceOf("Spd");
        var r = mem.Resolve("Spd", Prog);

        mem.ForceValue(inst, "42");
        Program.AssertEqual(42, mem.GetDint(r), "forced to the typed literal");
        mem.SetDint(r, 7);
        Program.AssertEqual(42, mem.GetDint(r), "stays at the forced value despite writes");
        mem.Unforce(inst);
        Program.AssertEqual(7, mem.GetDint(r), "live value resumes after unforce");
    }

    private static void ForceDrivesLogic()
    {
        var (_, mem, eng) = Setup(
            new[] { "XIC(Start)OTE(Motor);" },
            T("Start"), T("Motor"));

        Prescan(eng);
        Program.Assert(!Bit(mem, "Motor"), "motor off before forcing");

        // Force the Start input to 1 — the scan must see the forced value and energise Motor.
        mem.ForceValue(mem.InstanceOf("Start"), "1");
        eng.Scan();
        Program.Assert(Bit(mem, "Motor"), "forced input drives the rung");

        // Writing Start to 0 changes live memory only; the force keeps the rung true.
        SetBit(mem, "Start", false);
        eng.Scan();
        Program.Assert(Bit(mem, "Motor"), "forced input stays 1 despite the write");

        mem.Unforce(mem.InstanceOf("Start"));
        eng.Scan();
        Program.Assert(!Bit(mem, "Motor"), "after unforce the logic regains control");
    }

    private static void ForceTracking()
    {
        var (_, mem, _) = Setup(Array.Empty<string>(), T("A", "DINT"), T("B", "DINT"));
        var a = mem.InstanceOf("A");
        var b = mem.InstanceOf("B");

        Program.AssertEqual(0, mem.ForcedTags.Count, "nothing forced initially");
        mem.ForceCurrent(a);
        mem.ForceCurrent(b);
        Program.AssertEqual(2, mem.ForcedTags.Count, "two tags forced");
        Program.Assert(mem.IsForced(a) && mem.IsForced(b), "both tracked");
        mem.Unforce(a);
        Program.Assert(!mem.IsForced(a) && mem.IsForced(b), "selective unforce");
        mem.UnforceAll();
        Program.AssertEqual(0, mem.ForcedTags.Count, "unforce-all clears the list");
    }

    // ---------- cross-reference / search ----------

    private static void CrossReferenceFindsTagUses()
    {
        var (p, _, _) = Setup(
            new[] { "XIC(Start)OTE(Motor);", "XIC(Motor)OTE(Stop);" },
            T("Start"), T("Motor"), T("Stop"));

        var hits = LadderSearch.Find(p, "Motor");
        Program.AssertEqual(2, hits.Count, "Motor is referenced in two rungs");
        Program.Assert(hits.All(h => h.MatchedOperands.Count > 0), "each hit matched an operand");
        Program.Assert(hits.All(h => h.ProgramName == Prog), "hits carry the program name");

        Program.AssertEqual(0, LadderSearch.Find(p, "Absent").Count, "an unused tag has no hits");
        Program.AssertEqual(0, LadderSearch.Find(p, "  ").Count, "a blank term returns nothing");
    }

    private static void CrossReferenceWordMatch()
    {
        var (p, _, _) = Setup(
            new[] { "XIC(Start)OTE(StartButton);" },
            T("Start"), T("StartButton"));

        var hits = LadderSearch.Find(p, "Start");
        Program.AssertEqual(1, hits.Count, "only the whole-word 'Start' matches, not 'StartButton'");
        Program.AssertEqual("XIC", hits[0].Node.Instruction.Mnemonic, "the matched instruction is XIC(Start)");
        Program.AssertEqual("Start", hits[0].MatchedOperands[0], "the matched operand is 'Start'");
    }

    private static void ReplaceAllOperands()
    {
        var (p, _, _) = Setup(
            new[] { "XIC(Start)OTE(Motor);", "XIC(Motor)OTE(Stop);" },
            T("Start"), T("Motor"), T("Stop"));

        int changed = LadderSearch.ReplaceAll(p, "Motor", "Drive");
        Program.AssertEqual(2, changed, "two operands referenced 'Motor'");
        Program.AssertEqual(0, LadderSearch.Find(p, "Motor").Count, "'Motor' is no longer referenced");
        Program.AssertEqual(2, LadderSearch.Find(p, "Drive").Count, "'Drive' is now referenced in two rungs");

        // whole-word semantics: 'StartButton' must survive a replace of 'Start'
        var (p2, _, _) = Setup(
            new[] { "XIC(Start)OTE(StartButton);" },
            T("Start"), T("StartButton"));
        Program.AssertEqual(1, LadderSearch.ReplaceAll(p2, "Start", "Go"), "only the whole-word operand replaced");
        var goHits = LadderSearch.Find(p2, "Go");
        Program.AssertEqual(1, goHits.Count, "'Go' replaced the whole-word 'Start'");
        Program.AssertEqual("Go", goHits[0].MatchedOperands[0], "the operand is now 'Go'");
        Program.AssertEqual(1, LadderSearch.Find(p2, "StartButton").Count, "'StartButton' was not touched");

        // dotted operands: replacing the leading word keeps the member path
        var (p3, _, _) = Setup(new[] { "XIC(Start.Button)OTE(X);" }, T("Start"));
        Program.AssertEqual(1, LadderSearch.ReplaceAll(p3, "Start", "Go"), "dotted operand replaced");
        Program.AssertEqual(1, LadderSearch.Find(p3, "Go.Button").Count, "dotted operand became 'Go.Button'");

        Program.AssertEqual(0, LadderSearch.ReplaceAll(p, "  ", "x"), "a blank term replaces nothing");
    }

    /// <summary>Studio: an inhibited task does not execute — its programs stay idle even with
    /// true input conditions (L5X Task@InhibitTask, modeled on the Task).</summary>
    private static void InhibitedTaskDoesNotScan()
    {
        var p = Project.CreateNew("SmokeCtrl", "1756-L83E", "Inh");
        var task = p.Controller.Tasks["MainTask"]!;
        task.InhibitTask = true;
        var prog = task.FindProgram("MainProgram")!;
        prog.Tags.Add(new Tag { Name = "In", DataTypeName = "BOOL", InitialValue = "1" });
        prog.Tags.Add(new Tag { Name = "OutTag", DataTypeName = "BOOL" });
        prog.MainRoutine!.Ladder!.Rungs.Add(
            new LadderRung { Number = 1, Root = L5kRungText.ParseRung("XIC(In)OTE(OutTag);") });

        var mem = TagMemory.FromProject(p);
        var eng = new ScanEngine(p, mem);
        eng.Scan(); // prescan
        eng.Scan(); // run
        Program.Assert(!mem.GetBool(mem.Resolve("OutTag", "MainProgram")), "inhibited task does not execute");

        task.InhibitTask = false;
        eng.Scan();
        Program.Assert(mem.GetBool(mem.Resolve("OutTag", "MainProgram")), "re-enabling the task resumes execution");
    }

    /// <summary>FBC compares Source vs Reference bit-for-bit and records mismatch bit numbers in
    /// Result; work runs on the EnableIn false→true edge; .IN=0 compares the whole range per
    /// trigger, .IN=1 records one mismatch per trigger resuming at .POS (official prose).</summary>
    private static void FbcBitCompare()
    {
        var p = Project.CreateNew("SmokeCtrl", "1756-L83E", "Fbc");
        var prog = p.Controller.Tasks["MainTask"]!.FindProgram("MainProgram")!;
        prog.Tags.Add(new Tag { Name = "En", DataTypeName = "BOOL", InitialValue = "1" });
        prog.Tags.Add(new Tag { Name = "Src", DataTypeName = "DINT", Dimensions = new[] { 2 } });
        prog.Tags.Add(new Tag { Name = "Ref", DataTypeName = "DINT", Dimensions = new[] { 2 } });
        prog.Tags.Add(new Tag { Name = "Res", DataTypeName = "DINT", Dimensions = new[] { 4 } });
        prog.Tags.Add(new Tag { Name = "Ctl", DataTypeName = "CONTROL" });
        prog.Tags.Add(new Tag { Name = "ResCtl", DataTypeName = "CONTROL" });
        prog.MainRoutine!.Ladder!.Rungs.Add(
            new LadderRung { Number = 1, Root = L5kRungText.ParseRung("XIC(En)FBC(Src,Ref,Res,Ctl,64,0,ResCtl,4,0);") });

        var mem = TagMemory.FromProject(p);
        BitConverter.GetBytes(15).CopyTo(mem.Resolve("Src", "MainProgram").Instance.Data, 0); // bits 0..3 set
        var eng = new ScanEngine(p, mem);

        static bool B(byte[] d, int o, int bit) => (d[o] & (1 << bit)) != 0;
        static int I(byte[] d, int o) => BitConverter.ToInt32(d, o);

        byte[] res = mem.Resolve("Res", "MainProgram").Instance.Data;
        byte[] ctl = mem.Resolve("Ctl", "MainProgram").Instance.Data;
        byte[] rctl = mem.Resolve("ResCtl", "MainProgram").Instance.Data;

        eng.Scan(); // prescan: rung true on the rising edge -> all-mode over 64 bits
        Program.AssertEqual(0, I(res, 0), "mismatch bit 0 recorded");
        Program.AssertEqual(1, I(res, 4), "mismatch bit 1 recorded");
        Program.AssertEqual(2, I(res, 8), "mismatch bit 2 recorded");
        Program.AssertEqual(3, I(res, 12), "mismatch bit 3 recorded");
        Program.Assert(B(ctl, 8, 0), ".EN set while rung true");
        Program.Assert(B(ctl, 8, 2), ".DN set when the last bit was compared");
        Program.Assert(B(ctl, 8, 6), ".FD set after recording all mismatches");
        Program.AssertEqual(64, I(ctl, 4), ".POS at the end of the range");
        Program.Assert(B(rctl, 8, 2), "result .DN when the result array is full");
        Program.AssertEqual(4, I(rctl, 4), "result .POS = 4 recorded");

        // One-at-a-time mode: .IN=1 with a fresh position; each EnableIn edge records the next mismatch.
        BitConverter.GetBytes(0).CopyTo(ctl, 4);
        ctl[8] = 0x20; // only .IN
        BitConverter.GetBytes(0).CopyTo(rctl, 4);
        rctl[8] = 0;
        Array.Clear(res);
        mem.Resolve("En", "MainProgram").Instance.Data[0] = 0;
        eng.Scan(); // rung false: .EN clears, state retained
        Program.Assert(!B(ctl, 8, 0), ".EN cleared while rung false");
        mem.Resolve("En", "MainProgram").Instance.Data[0] = 1;
        eng.Scan(); // rising edge: first mismatch (bit 0)
        Program.AssertEqual(0, I(res, 0), "one-at-a-time records the first mismatch");
        Program.AssertEqual(1, I(ctl, 4), ".POS resumes after the recorded bit");
        Program.Assert(B(ctl, 8, 6), ".FD set");
        Program.Assert(!B(ctl, 8, 2), ".DN not set mid-search");
        mem.Resolve("En", "MainProgram").Instance.Data[0] = 0;
        eng.Scan();
        mem.Resolve("En", "MainProgram").Instance.Data[0] = 1;
        eng.Scan();
        Program.AssertEqual(1, I(res, 4), "the next edge records the next mismatch");
        Program.AssertEqual(2, I(ctl, 4), ".POS advanced");
    }

    /// <summary>Studio controller-mode gates: a Program keyswitch emulation halts user logic and
    /// the engine reports Program; Run resumes and reports Run; a major fault halts the scan until
    /// RecoverFaults returns the controller to Run.</summary>
    private static void KeyswitchAndFaultGates()
    {
        var p = Project.CreateNew("SmokeCtrl", "1756-L83E", "Mode");
        var prog = p.Controller.Tasks["MainTask"]!.FindProgram("MainProgram")!;
        prog.Tags.Add(new Tag { Name = "En", DataTypeName = "BOOL" });
        prog.Tags.Add(new Tag { Name = "OutTag", DataTypeName = "BOOL" });
        prog.Tags.Add(new Tag { Name = "Src", DataTypeName = "DINT", Dimensions = new[] { 1 } });
        prog.Tags.Add(new Tag { Name = "Ref", DataTypeName = "DINT", Dimensions = new[] { 1 } });
        prog.Tags.Add(new Tag { Name = "Res", DataTypeName = "DINT", Dimensions = new[] { 4 } });
        prog.Tags.Add(new Tag { Name = "Ctl", DataTypeName = "CONTROL" });
        prog.Tags.Add(new Tag { Name = "ResCtl", DataTypeName = "CONTROL" });
        prog.MainRoutine!.Ladder!.Rungs.Add(
            new LadderRung { Number = 1, Root = L5kRungText.ParseRung("XIC(En)FBC(Src,Ref,Res,Ctl,64,0,ResCtl,4,0);") });
        prog.MainRoutine.Ladder.Rungs.Add(
            new LadderRung { Number = 2, Root = L5kRungText.ParseRung("XIC(En)OTE(OutTag);") });
        var mem = TagMemory.FromProject(p);
        var eng = new ScanEngine(p, mem);

        // Program keyswitch: logic halts, engine reports Program.
        p.Controller.Keyswitch = KeyswitchEmulation.Program;
        eng.Scan();
        Program.AssertEqual(ControllerState.Program, eng.State, "Program keyswitch halts logic");
        Program.Assert(!mem.GetBool(mem.Resolve("OutTag", "MainProgram")), "no execution while Program");

        // Run keyswitch: resumes and reports Run (En still false, so no fault yet).
        p.Controller.Keyswitch = KeyswitchEmulation.Run;
        eng.Scan();
        Program.AssertEqual(ControllerState.Run, eng.State, "Run keyswitch reports Run");

        // Major fault: FBC reads past the end of the 1-element Source array.
        mem.Resolve("En", "MainProgram").Instance.Data[0] = 1;
        eng.Scan();
        Program.AssertEqual(ControllerState.Faulted, eng.State, "major fault faults the controller");
        eng.Scan();
        Program.AssertEqual(ControllerState.Faulted, eng.State, "faulted scans halt");
        eng.RecoverFaults();
        Program.AssertEqual(ControllerState.Run, eng.State, "recovery returns the controller to Run");
    }
}

/// <summary>Small lookup helper used by the suite.</summary>
internal static class SmokeTagExtensions
{
    public static TagInstance InstanceOf(this TagMemory mem, string name) =>
        mem.FindByName(name) ?? throw new InvalidOperationException($"tag '{name}' not found");
}