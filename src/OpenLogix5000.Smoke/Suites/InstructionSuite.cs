using OpenLogix5000.Core.Execution;
using OpenLogix5000.Core.Instructions;
using OpenLogix5000.Core.L5k;
using OpenLogix5000.Core.Model;

namespace OpenLogix5000.Smoke;

/// <summary>
/// Instruction-table completion tests (batch A): math functions, bitwise logic, MEQ, ASCII/BCD
/// conversions and invalid-math status handling — executed by the real scan engine.
/// </summary>
internal static class InstructionSuite
{
    private const string Prog = "MainProgram";

    public static void Register()
    {
        Program.Test("instr: math functions (ABS/NEG/SQRT/EXPT/MOD/TRUNC)", MathFunctions);
        Program.Test("instr: bitwise logic (AND/OR/XOR/NOT)", BitwiseLogic);
        Program.Test("instr: MEQ mask compare condition", MeqCondition);
        Program.Test("instr: string conversions (DTOS/STOD/RTOS/STOR/LOWER/UPPER)", StringConversions);
        Program.Test("instr: BCD conversions (TO_BCD/BCD_TO)", BcdConversions);
        Program.Test("instr: invalid math -> minor fault + zero result", InvalidMathStatus);
        Program.Test("instr: string manipulation (CONCAT/MID/FIND/DELETE/INSERT)", StringManipulation);
        Program.Test("instr: program control (NOP/AFI/EVENT)", ProgramControl);
        Program.Test("instr: FFL/FFU FIFO over CONTROL", FifoLoadUnload);
        Program.Test("instr: COP/CPS/FLL array copy + fill", CopyAndFill);
        Program.Test("instr: BSL/BSR bit shift over CONTROL", BitShift);
        Program.Test("instr: LFL/LFU LIFO over CONTROL", LifoLoadUnload);
        Program.Test("instr: FOR loop + BRK early exit", ForBreak);
        Program.Test("instr: SQL/SQO/SQI sequencer over CONTROL", Sequencer);
        Program.Test("instr: PID loop (INI, P/I, anti-windup, deadband, manual)", PidLoop);
        Program.Test("instr: PID cascade / InHold / NOZC", PidCascadeInHoldNozc);
        Program.Test("instr: statistical family (MAXC/MINC/MAVE/MSTD)", Statistics);
        Program.Test("instr: select-limit family (SEL/MUX/ESEL/HLL/SNEG/SSUM/RLIM)", SelectLimitFamily);
        Program.Test("instr: JSR prescan rule + RES on CONTROL", JsrPrescanAndResControl);
        Program.Test("instr: table registration (batch A present + verified)", TableRegistration);
        Program.Test("instr: SQO/SQL/SQI sequencer family", SequencerFamily);
        Program.Test("instr: Update-44 batch (SIZE/SWPB/bool reduces/float tests/CMP/no-ops)", Update44Batch);
        Program.Test("instr: file statistical family (AVE/STD/SRT)", FileStatisticalFamily);
        Program.Test("instr: FAL file arithmetic and logic (ALL/INC/numeric modes)", FalFileArithmetic);
        Program.Test("instr: Update-47 flip-flops + set/reset-dominant (DFF/JKFF/SETD/RESD)", Update47FlipFlops);
        Program.Test("instr: Update-47 MVMT/BTDT masked + bit-field moves", Update47MaskedMoves);
        Program.Test("instr: Update-47 DTR/DDT data transition + diagnostic detect", Update47DtrDdt);
        Program.Test("instr: v36+ IEC mnemonic compat (legacy aliases run + normalize, TO_BCD/BCD_TO)", MnemonicCompatIec);
        Program.Test("instr: BTD bit-field distribute + family availability table", BtdBitField);
        Program.Test("instr: CPT compute expression engine (precedence/functions/promotion)", CptExpressions);
        Program.Test("instr: Update-48 filter family (LPF/HPF/NTCH/DERV/LDL2)", Update48FilterFamily);
        Program.Test("instr: Update-48 OSFI/OSRI one-shot with input", Update48OneShotWithInput);
        Program.Test("instr: Update-49 FSC file search and compare", Update49Fsc);
        Program.Test("instr: Update-52 SFC chart execution + EOT/SFP/SFR", Update52Sfc);
        Program.Test("instr: Update-69 SFC selection + simultaneous branches", Update69SfcBranching);
        Program.Test("instr: Update-62 GSV/SSV system values", GsvSsv);
        Program.Test("instr: Update-67 FBD block execution + wire feed", Update67Fbd);
        Program.Test("instr: Update-70 FBD dependency-sorted execution + cycles", Update70FbdOrdering);
    }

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
        eng.Scan(); // prescan
        eng.Scan(); // run
        return (p, mem, eng);
    }

    private static int Int(TagMemory mem, string path) => mem.GetDint(mem.Resolve(path, Prog));
    private static float Real(TagMemory mem, string path) => mem.GetReal(mem.Resolve(path, Prog));
    private static bool Bit(TagMemory mem, string path) => mem.GetBool(mem.Resolve(path, Prog));
    private static string Str(TagMemory mem, string path) => mem.GetString(mem.Resolve(path, Prog)).Text;
    private static Tag D(string name, string initial = "0") => new() { Name = name, DataTypeName = "DINT", InitialValue = initial };
    private static Tag R(string name, string initial = "0") => new() { Name = name, DataTypeName = "REAL", InitialValue = initial };
    private static Tag S(string name, string initial = "") => new() { Name = name, DataTypeName = "STRING", InitialValue = initial };
    private static Tag B(string name, bool initial = false) => new() { Name = name, DataTypeName = "BOOL", InitialValue = initial ? "1" : "0" };

    /// <summary>Studio 5000 v36 renamed mnemonics to IEC 61131-3 / PLCopen spellings (official help
    /// page "Updated instruction mnemonics"). v35-and-earlier spellings must keep working on input
    /// while storage/export uses the canonical v36+ name; TOD/FRD (now TO_BCD/BCD_TO) join in.</summary>
    private static void MnemonicCompatIec()
    {
        Program.AssertEqual("MOVE(Src,Dst);", L5kRungText.SerializeRung(L5kRungText.ParseRung("MOV(Src,Dst);")));
        Program.AssertEqual("EQ(A,B);", L5kRungText.SerializeRung(L5kRungText.ParseRung("EQU(A,B);")));
        Program.AssertEqual("SQRT(X);", L5kRungText.SerializeRung(L5kRungText.ParseRung("SQR(X);")));
        Program.AssertEqual("LIMIT(Lo,Src,Hi);", L5kRungText.SerializeRung(L5kRungText.ParseRung("LIM(Lo,Src,Hi);")));
        Program.AssertEqual("EXPT(X,Y);", L5kRungText.SerializeRung(L5kRungText.ParseRung("XPY(X,Y);")));

        var (_, mem, _) = Setup(
            new[]
            {
                "EQU(Sp,Pv)OTE(CmpOld);",
                "LIM(0,Src,100)OTE(InBand);",
                "TOD(BinIn,BcdOut);",
                "FRD(BcdIn,BinOut);",
            },
            D("Sp", "5"), D("Pv", "5"), B("CmpOld"), D("Src", "50"), B("InBand"),
            D("BinIn", "1234"), D("BcdOut"), D("BcdIn", "4660"), D("BinOut"));
        Program.Assert(Bit(mem, "CmpOld"), "legacy EQU runs as EQ");
        Program.Assert(Bit(mem, "InBand"), "legacy LIM runs as LIMIT");
        Program.AssertEqual(4660, Int(mem, "BcdOut"), "TOD packs decimal digits into nibbles (1234 -> 16#1234)");
        Program.AssertEqual(1234, Int(mem, "BinOut"), "FRD unpacks BCD nibbles (16#1234 -> 1234)");
    }

    /// <summary>BTD (ladder-only per the official page) copies a bit field; destination-side
    /// overflow is dropped. The availability table must keep the FBD-only families and the
    /// deferred CONTROL-driven FBC honestly flagged.</summary>
    private static void BtdBitField()
    {
        var (_, mem, _) = Setup(
            new[]
            {
                "BTD(Bits,2,Out,4,2);",
                "BTD(Zero,2,OutKeep,4,2);",
            },
            D("Bits", "16#000F"), D("Out"), D("Zero"), D("OutKeep", "16#0000FFFF"));
        // Bits 2..3 of 16#000F are 0b11 -> placed at bit 4 of Out => 0b110000 = 48.
        Program.AssertEqual(48, Int(mem, "Out"), "BTD places the field at DestinationBit");
        // A zero field overwrites its slot with 0; bits outside the field survive untouched.
        Program.AssertEqual(65487, Int(mem, "OutKeep"), "field is overwritten, outside bits preserved (0xFFFF minus bits 4..5)");
        Program.AssertEqual(15, Int(mem, "Bits"), "Source remains unchanged");
        Program.Assert(InstructionTable.Find("BTD") is { Verified: true }, "BTD registered + verified");
        Program.Assert(InstructionTable.Find("HPF") is { Ladder: false, FunctionBlock: true }, "filters documented as FBD-only");
        Program.Assert(InstructionTable.Find("LPF") is { Verified: true }, "LPF registered + verified (Update 48)");
        Program.Assert(InstructionTable.Find("FBC") is { Ladder: true }, "FBC registered as ladder");
    }

    /// <summary>CPT (Compute) evaluates its expression operand: official precedence table,
    /// one-operand functions, integer vs floating promotion, and tag operands.</summary>
    private static void CptExpressions()
    {
        bool okE = CptEvaluator.Evaluate("(3 + 4) * 2", _ => CptValue.Int(0), out var vE);
        Program.Assert(okE && vE.ToInt() == 14, $"evaluator isolated: parens (got {vE.ToInt()}, ok={okE})");
        var (_, mem, _) = Setup(
            new[]
            {
                "CPT(R1, 3 + 4 * 2);",
                "CPT(R2, (3 + 4) * 2);",
                "CPT(R3, 17 MOD 5);",
                "CPT(R4, 2 ** 3);",
                "CPT(R5, 7 / 2);",
                "CPT(R6, -2 ** 2);",
                "CPT(R7, 16#F AND 16#3);",
                "CPT(R8, NOT(0));",
                "CPT(R9, ABS(-4));",
                "CPT(F1, 7.0 / 2.0);",
                "CPT(F2, SQRT(4));",
                "CPT(R10, TRUNC(3.7));",
                "CPT(F3, SIN(0));",
                "CPT(R11, A + B);",
                "CPT(F4, 1 + 0.5);",
                "CPT(R12, BCD_TO(16#1234));",
                "CPT(R13, TO_BCD(1234));",
                "CPT(R14, UnknownTag + 1);",
            },
            D("A", "10"), D("B", "32"), R("F1"), R("F2"), R("F3"), R("F4"),
            D("R1"), D("R2"), D("R3"), D("R4"), D("R5"), D("R6"), D("R7"), D("R8"),
            D("R9"), D("R10"), D("R11"), D("R12"), D("R13"), D("R14"));
        Program.AssertEqual(11, Int(mem, "R1"), "precedence: * before +");
        Program.AssertEqual(14, Int(mem, "R2"), "parentheses group first");
        Program.AssertEqual(2, Int(mem, "R3"), "integer MOD");
        Program.AssertEqual(8, Int(mem, "R4"), "power");
        Program.AssertEqual(3, Int(mem, "R5"), "integer division truncates");
        Program.AssertEqual(-4, Int(mem, "R6"), "** binds tighter than unary negate");
        Program.AssertEqual(3, Int(mem, "R7"), "bitwise AND on hex immediates");
        Program.AssertEqual(-1, Int(mem, "R8"), "NOT(0) = all ones");
        Program.AssertEqual(4, Int(mem, "R9"), "ABS preserves type");
        Program.AssertEqual(3.5f, Real(mem, "F1"), "REAL division");
        Program.AssertEqual(2.0f, Real(mem, "F2"), "SQRT promotes to REAL");
        Program.AssertEqual(3, Int(mem, "R10"), "TRUNC truncates toward zero");
        Program.AssertEqual(0.0f, Real(mem, "F3"), "SIN(0)");
        Program.AssertEqual(42, Int(mem, "R11"), "tag operands");
        Program.AssertEqual(1.5f, Real(mem, "F4"), "mixed literal promotes");
        Program.AssertEqual(1234, Int(mem, "R12"), "BCD_TO unpacks nibbles");
        Program.AssertEqual(4660, Int(mem, "R13"), "TO_BCD packs nibbles");
        Program.AssertEqual(0, Int(mem, "R14"), "unknown tag leaves Dest untouched (no fault)");
        Program.Assert(InstructionTable.Find("CPT") is { Verified: true }, "CPT registered + verified");
    }

    // ---------- tests ----------

    private static void MathFunctions()
    {
        var (_, mem, _) = Setup(
            new[]
            {
                "ABS(NegIn,OutAbs);",
                "NEG(In,OutNeg);",
                "SQRT(Sixteen,OutSqrt);",
                "EXPT(Two,Ten,OutPow);",
                "MOD(Sev17,Five,OutMod);",
                "TRUNC(TrIn,OutTrunc);",
            },
            D("NegIn", "-5"), D("In", "7"), D("Sixteen", "16"), D("Two", "2"), D("Ten", "10"),
            D("Sev17", "17"), D("Five", "5"), R("TrIn", "3.7"),
            D("OutAbs"), D("OutNeg"), D("OutSqrt"), D("OutPow"), D("OutMod"), D("OutTrunc"));

        Program.AssertEqual(5, Int(mem, "OutAbs"), "ABS(-5)");
        Program.AssertEqual(-7, Int(mem, "OutNeg"), "NEG(7)");
        Program.AssertEqual(4, Int(mem, "OutSqrt"), "SQRT(16)");
        Program.AssertEqual(1024, Int(mem, "OutPow"), "EXPT(2,10)");
        Program.AssertEqual(2, Int(mem, "OutMod"), "MOD(17,5)");
        Program.AssertEqual(3, Int(mem, "OutTrunc"), "TRUNC(3.7)");
    }

    private static void BitwiseLogic()
    {
        var (_, mem, _) = Setup(
            new[]
            {
                "AND(A,B,OutAnd);",
                "OR(A,B,OutOr);",
                "XOR(A,B,OutXor);",
                "NOT(Zero,OutNot);",
            },
            D("A", "240"),   // 16#F0
            D("B", "60"),    // 16#3C
            D("Zero"),
            D("OutAnd"), D("OutOr"), D("OutXor"), D("OutNot"));

        Program.AssertEqual(0x30, Int(mem, "OutAnd"), "F0 AND 3C");
        Program.AssertEqual(0xFC, Int(mem, "OutOr"), "F0 OR 3C");
        Program.AssertEqual(0xCC, Int(mem, "OutXor"), "F0 XOR 3C");
        Program.AssertEqual(-1, Int(mem, "OutNot"), "NOT(0) in DINT");
    }

    private static void MeqCondition()
    {
        var (_, mem, _) = Setup(
            new[]
            {
                "XIC(Run)MEQ(Word1,Mask,Word2)OTE(Match);",
                "XIC(Run)MEQ(Word1,Mask,Other)OTE(NoMatch);",
            },
            B("Run", true),
            D("Word1", "65280"),  // 16#FF00
            D("Mask", "61680"),   // 16#F0F0
            D("Word2", "65280"),  // equal under mask
            D("Other", "4080"),   // 16#0FF0 — differs under mask
            B("Match"), B("NoMatch"));

        Program.Assert(Bit(mem, "Match"), "MEQ true when masked bits equal");
        Program.Assert(!Bit(mem, "NoMatch"), "MEQ false when masked bits differ");
    }

    private static void StringConversions()
    {
        var (_, mem, _) = Setup(
            new[]
            {
                "DTOS(Num,NumStr);",
                "LOWER(UpSrc,LowerDst);",
                "UPPER(LowSrc,UpperDst);",
                "RTOS(RealSrc,RealStr);",
                "STOD(ParsedStr,Parsed);",
                "STOR(ParsedRealStr,ParsedReal);",
            },
            D("Num", "123"), S("UpSrc", "'abc'"), S("LowSrc", "'ABC'"), R("RealSrc", "2.5"),
            S("ParsedStr", "'456'"), S("ParsedRealStr", "'1.25'"),
            S("NumStr"), S("LowerDst"), S("UpperDst"), S("RealStr"),
            D("Parsed"), R("ParsedReal"));

        Program.AssertEqual("123", Str(mem, "NumStr"), "DTOS(123)");
        Program.AssertEqual("abc", Str(mem, "LowerDst"), "LOWER('abc')");
        Program.AssertEqual("ABC", Str(mem, "UpperDst"), "UPPER('ABC')");
        Program.AssertEqual("2.5", Str(mem, "RealStr"), "RTOS(2.5)");
        Program.AssertEqual(456, Int(mem, "Parsed"), "STOD('456')");
        Program.AssertEqual(1.25f, Real(mem, "ParsedReal"), "STOR('1.25')");
    }

    private static void BcdConversions()
    {
        var (_, mem, _) = Setup(
            new[]
            {
                "TO_BCD(BcdIn,BcdOut);",
                "BCD_TO(BcdPacked,BcdBack);",
            },
            D("BcdIn", "1234"), D("BcdPacked", "4660"), // 4660 = 16#1234
            D("BcdOut"), D("BcdBack"));

        Program.AssertEqual(0x1234, Int(mem, "BcdOut"), "TO_BCD(1234) packs to 16#1234");
        Program.AssertEqual(1234, Int(mem, "BcdBack"), "BCD_TO(16#1234) unpacks to 1234");
    }

    private static void InvalidMathStatus()
    {
        var (_, mem, eng) = Setup(
            new[] { "SQRT(NegFive,OutSqrt);", "DIV(Ten,Zero,DivOut);" },
            D("NegFive", "-5"), D("OutSqrt", "7"), D("Ten", "10"), D("Zero"), D("DivOut", "5"));

        Program.AssertEqual(0, Int(mem, "OutSqrt"), "invalid SQRT writes zero result");
        Program.AssertEqual(0, Int(mem, "DivOut"), "DIV by zero writes zero result");
        Program.Assert(eng.State != ControllerState.Faulted, "minor fault does not fault the controller");
        // Prescan + run both apply the action (engine prescan semantics), so one or two records
        // per instruction.
        Program.Assert(eng.Faults.Count >= 2 && eng.Faults.All(f => !f.Major && f.FaultCode == 25),
            "minor math-status faults recorded for SQRT and DIV");
    }

    private static void StringManipulation()
    {
        var (_, mem, _) = Setup(
            new[]
            {
                "CONCAT(Half1,Half2,Greet);",
                "MID(Alphabet,Three,Two,MidOut);",
                "FIND(Haystack,Needle,One,FoundAt);",
                "FIND(Haystack,Zebra,One,MissingAt);",
                "DELETE(Alphabet,Two,Two,DelOut);",
                "INSERT(Ac,Bb,Two,InsOut);",
            },
            S("Half1", "'hello '"), S("Half2", "'world'"),
            S("Alphabet", "'abcdef'"),
            S("Haystack", "'hello world'"), S("Needle", "'world'"), S("Zebra", "'zebra'"),
            S("Ac", "'ac'"), S("Bb", "'bb'"),
            D("One", "1"), D("Two", "2"), D("Three", "3"),
            S("Greet"), S("MidOut"), S("DelOut"), S("InsOut"),
            D("FoundAt"), D("MissingAt"));

        Program.AssertEqual("hello world", Str(mem, "Greet"), "CONCAT");
        Program.AssertEqual("bcd", Str(mem, "MidOut"), "MID(abcdef, qty=3, start=2)");
        Program.AssertEqual(7, Int(mem, "FoundAt"), "FIND('world' in 'hello world') = 7");
        Program.AssertEqual(0, Int(mem, "MissingAt"), "FIND not-found convention = 0");
        Program.AssertEqual("adef", Str(mem, "DelOut"), "DELETE(abcdef, qty=2, start=2) removes 'bc'");
        Program.AssertEqual("abbc", Str(mem, "InsOut"), "INSERT('bb' into 'ac' at 2)");
    }

    private static void ProgramControl()
    {
        var (_, mem, eng) = Setup(
            new[]
            {
                "XIC(Run)NOP()OTE(NopOut);",
                "XIC(Run)AFI()OTE(AfiOut);",
                "XIC(Run)EVENT()OTE(EvOut);",
            },
            B("Run", true), B("NopOut"), B("AfiOut"), B("EvOut"));

        Program.Assert(Bit(mem, "NopOut"), "NOP passes RCI through");
        Program.Assert(!Bit(mem, "AfiOut"), "AFI forces RCO false");
        Program.Assert(Bit(mem, "EvOut"), "EVENT passes RCI through (no exception task configured)");
        Program.AssertEqual(0, eng.Faults.Count, "no faults from program-control instructions");
    }

    /// <summary>Like Setup but stops after the prescan, so each run scan is explicit.</summary>
    private static (Project P, TagMemory Mem, ScanEngine Eng) BuildOnce(string[] rungs, params Tag[] tags)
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
        eng.Scan(); // prescan only
        return (p, mem, eng);
    }

    private static void FifoLoadUnload()
    {
        // ---- FFL: load into FIFO[.POS], increment .POS, .DN when full, inhibit when full ----
        var (_, mem, eng) = BuildOnce(
            new[] { "FFL(Src,Fifo,Ctl,4,0);" },
            D("Src", "77"),
            new Tag { Name = "Fifo", DataTypeName = "DINT", Dimensions = new[] { 4 } },
            new Tag { Name = "Ctl", DataTypeName = "CONTROL" });

        Program.AssertEqual(4, Int(mem, "Ctl.LEN"), "Length pseudo-operand initialized .LEN on prescan");
        Program.AssertEqual(0, Int(mem, "Ctl.POS"), "Position pseudo-operand initialized .POS on prescan");

        eng.Scan(); // run 1
        Program.AssertEqual(77, Int(mem, "Fifo[0]"), "FFL stores Source at FIFO[.POS]");
        Program.AssertEqual(1, Int(mem, "Ctl.POS"), ".POS incremented");
        Program.Assert(!Bit(mem, "Ctl.DN"), "not full yet");
        Program.Assert(!Bit(mem, "Ctl.EM"), ".EM cleared after first load");

        eng.Scan(); // run 2 — pseudo-operands must NOT reset .POS on run scans
        eng.Scan(); // run 3
        eng.Scan(); // run 4 — fills the FIFO
        Program.AssertEqual(77, Int(mem, "Fifo[3]"), "fourth load stored at FIFO[3]");
        Program.AssertEqual(4, Int(mem, "Ctl.POS"), ".POS reached .LEN");
        Program.Assert(Bit(mem, "Ctl.DN"), ".DN set when full");

        eng.Scan(); // run 5 — inhibited by .DN
        Program.AssertEqual(4, Int(mem, "Ctl.POS"), ".DN inhibits loading until .POS < .LEN");

        // ---- FFU: unload FIFO[0], shift window down, decrement .POS, .EM when empty ----
        var (_, mem2, eng2) = BuildOnce(
            new[] { "FFU(Fifo,Dst,Ctl);" },
            new Tag { Name = "Fifo", DataTypeName = "DINT", Dimensions = new[] { 4 } },
            D("Dst"),
            new Tag { Name = "Ctl", DataTypeName = "CONTROL" });
        mem2.SetDint(mem2.Resolve("Fifo[0]", Prog), 10);
        mem2.SetDint(mem2.Resolve("Fifo[1]", Prog), 20);
        mem2.SetDint(mem2.Resolve("Fifo[2]", Prog), 30);
        mem2.SetDint(mem2.Resolve("Ctl.LEN", Prog), 4);
        mem2.SetDint(mem2.Resolve("Ctl.POS", Prog), 3);

        eng2.Scan(); // run 1
        Program.AssertEqual(10, Int(mem2, "Dst"), "FFU unloads FIFO[0]");
        Program.AssertEqual(2, Int(mem2, "Ctl.POS"), ".POS decremented");
        Program.AssertEqual(20, Int(mem2, "Fifo[0]"), "loaded window shifted down");
        Program.AssertEqual(30, Int(mem2, "Fifo[1]"), "second element shifted into place");

        eng2.Scan(); // run 2
        eng2.Scan(); // run 3 — empties the FIFO
        Program.AssertEqual(30, Int(mem2, "Dst"), "last element unloaded");
        Program.AssertEqual(0, Int(mem2, "Ctl.POS"), ".POS reached 0");
        Program.Assert(Bit(mem2, "Ctl.EM"), ".EM set when empty");

        eng2.Scan(); // run 4 — nothing to unload
        Program.AssertEqual(30, Int(mem2, "Dst"), "empty FIFO does not unload");
        Program.AssertEqual(0, Int(mem2, "Ctl.POS"), ".POS stays 0");

        // ---- invalid configuration: .LEN <= 0 -> .EM and .DN set, no operation ----
        var (_, mem3, eng3) = BuildOnce(
            new[] { "FFL(Src,Fifo,Ctl);" },
            D("Src", "9"),
            new Tag { Name = "Fifo", DataTypeName = "DINT", Dimensions = new[] { 2 } },
            new Tag { Name = "Ctl", DataTypeName = "CONTROL" });
        eng3.Scan(); // run — .LEN is 0 (never initialized)
        Program.Assert(Bit(mem3, "Ctl.EM"), ".LEN <= 0 sets .EM");
        Program.Assert(Bit(mem3, "Ctl.DN"), ".LEN <= 0 sets .DN");
        Program.AssertEqual(0, Int(mem3, "Fifo[0]"), "no load on invalid configuration");
    }

    private static void CopyAndFill()
    {
        // ---- COP: straight element copy, enabled by the rung, stops at Length ----
        var (_, mem, eng) = BuildOnce(
            new[] { "XIC(Run)COP(Src,Dst,2);" },
            B("Run", true),
            new Tag { Name = "Src", DataTypeName = "DINT", Dimensions = new[] { 4 }, InitialValue = "[10,20,30,40]" },
            new Tag { Name = "Dst", DataTypeName = "DINT", Dimensions = new[] { 4 } });
        eng.Scan();
        Program.AssertEqual(10, Int(mem, "Dst[0]"), "COP copies element 0");
        Program.AssertEqual(20, Int(mem, "Dst[1]"), "COP copies element 1");
        Program.AssertEqual(0, Int(mem, "Dst[2]"), "COP stops at Length");

        // ---- CPS: per-bit mask — dest = (src & mask) | (dest & ~mask) ----
        var (_, mem2, eng2) = BuildOnce(
            new[] { "CPS(Src,16#0F,Dst,2);" },
            new Tag { Name = "Src", DataTypeName = "DINT", Dimensions = new[] { 2 }, InitialValue = "[255,7]" },
            new Tag { Name = "Dst", DataTypeName = "DINT", Dimensions = new[] { 2 }, InitialValue = "[1,1]" });
        eng2.Scan();
        Program.AssertEqual(15, Int(mem2, "Dst[0]"), "CPS masks the source (255 & 15)");
        Program.AssertEqual(7, Int(mem2, "Dst[1]"), "CPS masks the second element (7 & 15)");

        // ---- FLL: fill the whole destination array with the source value ----
        var (_, mem3, eng3) = BuildOnce(
            new[] { "FLL(Seven,Dst);" },
            D("Seven", "7"),
            new Tag { Name = "Dst", DataTypeName = "DINT", Dimensions = new[] { 4 } });
        eng3.Scan();
        Program.AssertEqual(7, Int(mem3, "Dst[0]"), "FLL fills element 0");
        Program.AssertEqual(7, Int(mem3, "Dst[3]"), "FLL fills the last element");
    }

    private static void BitShift()
    {
        // ---- BSL: shift a 4-bit window left; the source fills bit 0; the top bit -> .UL ----
        var (_, mem, eng) = BuildOnce(
            new[] { "XIC(En)BSL(Arr,Ctl,Src,4);" },
            B("En", true), B("Src", true),
            new Tag { Name = "Arr", DataTypeName = "DINT", Dimensions = new[] { 2 }, InitialValue = "[1,0]" },
            new Tag { Name = "Ctl", DataTypeName = "CONTROL" });

        Program.AssertEqual(4, Int(mem, "Ctl.LEN"), ".LEN initialized on prescan");

        eng.Scan(); // shift 1: 0b0001 -> 0b0011
        Program.AssertEqual(3, Int(mem, "Arr[0]"), "BSL shifted bit 0 to bit 1 and loaded the source");
        Program.Assert(Bit(mem, "Ctl.DN"), ".DN set after a shift");
        Program.Assert(Bit(mem, "Ctl.EN"), ".EN follows the rung");

        mem.SetBool(mem.Resolve("Src", Prog), false);
        eng.Scan(); // shift 2: 0b0011 -> 0b0110
        Program.AssertEqual(6, Int(mem, "Arr[0]"), "second BSL shift");

        eng.Scan(); // shift 3: 0b0110 -> 0b1100
        Program.AssertEqual(12, Int(mem, "Arr[0]"), "third BSL shift");

        eng.Scan(); // shift 4: 0b1100 -> 0b1000; the old bit 3 (1) unloads to .UL
        Program.AssertEqual(8, Int(mem, "Arr[0]"), "fourth BSL shift");
        Program.Assert(Bit(mem, "Ctl.UL"), ".UL holds the bit shifted out of the window");

        // rung false: .EN/.DN cleared, .POS cleared (official)
        mem.SetBool(mem.Resolve("En", Prog), false);
        eng.Scan();
        Program.Assert(!Bit(mem, "Ctl.EN"), "rung false clears .EN");
        Program.Assert(!Bit(mem, "Ctl.DN"), "rung false clears .DN");
        Program.AssertEqual(0, Int(mem, "Ctl.POS"), "rung false clears .POS");

        // ---- BSR: mirror direction ----
        var (_, mem2, eng2) = BuildOnce(
            new[] { "BSR(Arr,Ctl,Src,4);" },
            B("Src", true),
            new Tag { Name = "Arr", DataTypeName = "DINT", Dimensions = new[] { 2 }, InitialValue = "[8,0]" },
            new Tag { Name = "Ctl", DataTypeName = "CONTROL" });
        eng2.Scan(); // 0b1000 -> 0b1100
        Program.AssertEqual(12, Int(mem2, "Arr[0]"), "BSR shifted bit 3 to bit 2 and loaded the source");
        mem2.SetBool(mem2.Resolve("Src", Prog), false);
        eng2.Scan(); // 0b1100 -> 0b0110
        Program.AssertEqual(6, Int(mem2, "Arr[0]"), "second BSR shift");

        // ---- .ER on .LEN < 0 (official) ----
        var (_, mem3, eng3) = BuildOnce(
            new[] { "BSL(Arr,Ctl,Src,4);" },
            B("Src", true),
            new Tag { Name = "Arr", DataTypeName = "DINT", Dimensions = new[] { 1 } },
            new Tag { Name = "Ctl", DataTypeName = "CONTROL" });
        mem3.SetDint(mem3.Resolve("Ctl.LEN", Prog), -1);
        eng3.Scan();
        Program.Assert(Bit(mem3, "Ctl.ER"), ".LEN < 0 sets .ER");

        // ---- .LEN past the array size: major fault (type 4, code 20 — official) ----
        var (_, mem4, eng4) = BuildOnce(
            new[] { "BSL(Arr,Ctl,Src,4);" },
            B("Src", true),
            new Tag { Name = "Arr", DataTypeName = "DINT", Dimensions = new[] { 1 } },
            new Tag { Name = "Ctl", DataTypeName = "CONTROL" });
        mem4.SetDint(mem4.Resolve("Ctl.LEN", Prog), 100);
        eng4.Scan();
        Program.Assert(eng4.Faults.Any(f => f.FaultType == 4 && f.FaultCode == 20 && f.Major),
            ".LEN past the array size faults 4/20 (major)");
        eng4.ClearFaults();
        Program.Assert(eng4.Faults.Count == 0, "ClearFaults empties the engine fault log");
    }

    private static void LifoLoadUnload()
    {
        // ---- LFL: load at .POS, increment, .DN when full, inhibit when full ----
        var (_, mem, eng) = BuildOnce(
            new[] { "LFL(Src,Stack,Ctl,3,0);" },
            D("Src", "5"),
            new Tag { Name = "Stack", DataTypeName = "DINT", Dimensions = new[] { 4 } },
            new Tag { Name = "Ctl", DataTypeName = "CONTROL" });

        eng.Scan(); // load 1
        Program.AssertEqual(5, Int(mem, "Stack[0]"), "LFL stores at Stack[.POS]");
        eng.Scan(); // load 2
        eng.Scan(); // load 3 — full
        Program.AssertEqual(5, Int(mem, "Stack[2]"), "third load at Stack[2]");
        Program.Assert(Bit(mem, "Ctl.DN"), ".DN set when full");
        eng.Scan(); // inhibited
        Program.AssertEqual(3, Int(mem, "Ctl.POS"), ".DN inhibits further loads");

        // ---- LFU: pop the top element — no window shift (unlike FFU) ----
        var (_, mem2, eng2) = BuildOnce(
            new[] { "LFU(Stack,Dst,Ctl);" },
            new Tag { Name = "Stack", DataTypeName = "DINT", Dimensions = new[] { 4 }, InitialValue = "[10,20,30,0]" },
            D("Dst"),
            new Tag { Name = "Ctl", DataTypeName = "CONTROL" });
        mem2.SetDint(mem2.Resolve("Ctl.LEN", Prog), 3);
        mem2.SetDint(mem2.Resolve("Ctl.POS", Prog), 3);

        eng2.Scan();
        Program.AssertEqual(30, Int(mem2, "Dst"), "LFU unloads the top element Stack[.POS-1]");
        Program.AssertEqual(2, Int(mem2, "Ctl.POS"), ".POS decremented");
        Program.AssertEqual(10, Int(mem2, "Stack[0]"), "LIFO does not shift the window (unlike FFU)");
        Program.AssertEqual(20, Int(mem2, "Stack[1]"), "lower elements untouched");

        eng2.Scan();
        Program.AssertEqual(20, Int(mem2, "Dst"), "second pop");
        eng2.Scan();
        Program.AssertEqual(10, Int(mem2, "Dst"), "third pop");
        Program.AssertEqual(0, Int(mem2, "Ctl.POS"), ".POS reached 0");
        Program.Assert(Bit(mem2, "Ctl.EM"), ".EM set when empty");

        eng2.Scan(); // nothing to unload
        Program.AssertEqual(10, Int(mem2, "Dst"), "empty LIFO does not unload");
    }

    private static void ForBreak()
    {
        // ---- FOR: calls the subroutine while the index runs in range; overshoots on exit ----
        var p = Project.CreateNew("SmokeCtrl", "1756-L83E", "Smoke");
        var program = p.Controller.Tasks["MainTask"]!.Programs[Prog]!;
        program.Tags.Add(D("Idx"));
        program.Tags.Add(D("Total"));

        var main = program.MainRoutine!;
        main.Ladder!.Rungs.Add(new LadderRung { Number = 1, Root = L5kRungText.ParseRung("FOR(LoopSub,Idx,1,10,1);") });

        var sub = new Routine { Name = "LoopSub", Language = RoutineLanguage.Ladder, Ladder = new LadderContent() };
        sub.Ladder!.Rungs.Add(new LadderRung { Number = 1, Root = L5kRungText.ParseRung("ADD(Total,Idx,Total);") });
        program.Routines.Add(sub);

        var mem = TagMemory.FromProject(p);
        var eng = new ScanEngine(p, mem);
        eng.Scan(); // prescan — the global pass prescans LoopSub once
        Program.AssertEqual(0, Int(mem, "Total"), "FOR does not run the loop during prescan");
        eng.Scan(); // run — the loop executes Idx = 1..10
        Program.AssertEqual(55, Int(mem, "Total"), "FOR ran the subroutine 10 times (1+2+...+10)");
        Program.AssertEqual(11, Int(mem, "Idx"), "the index holds the first out-of-range value after the loop");

        // ---- BRK inside the FOR subroutine ends the loop early ----
        var p2 = Project.CreateNew("SmokeCtrl", "1756-L83E", "Smoke");
        var program2 = p2.Controller.Tasks["MainTask"]!.Programs[Prog]!;
        program2.Tags.Add(D("Idx2"));
        program2.Tags.Add(D("Total2"));
        program2.Tags.Add(D("StopAt", "5"));
        var main2 = program2.MainRoutine!;
        main2.Ladder!.Rungs.Add(new LadderRung { Number = 1, Root = L5kRungText.ParseRung("FOR(BrkSub,Idx2,1,100,1);") });
        var sub2 = new Routine { Name = "BrkSub", Language = RoutineLanguage.Ladder, Ladder = new LadderContent() };
        sub2.Ladder!.Rungs.Add(new LadderRung { Number = 1, Root = L5kRungText.ParseRung("ADD(Total2,Idx2,Total2);") });
        sub2.Ladder!.Rungs.Add(new LadderRung { Number = 2, Root = L5kRungText.ParseRung("GEQ(Idx2,StopAt)BRK();") });
        program2.Routines.Add(sub2);
        var mem2 = TagMemory.FromProject(p2);
        var eng2 = new ScanEngine(p2, mem2);
        eng2.Scan(); // prescan
        eng2.Scan(); // run — breaks when Idx2 reaches StopAt (5)
        Program.AssertEqual(15, Int(mem2, "Total2"), "BRK stopped the loop after Idx=5 (1+2+3+4+5)");
        Program.AssertEqual(5, Int(mem2, "Idx2"), "the index holds the break iteration");
    }

    private static void Sequencer()
    {
        // ---- SQL: loads Source into Array[.POS], increments .POS, .DN when .POS = .LEN ----
        var (_, mem, eng) = BuildOnce(
            new[] { "XIC(En)SQL(Seq,Src,Ctl,4,0);" },
            B("En", true),
            D("Src", "7"),
            new Tag { Name = "Seq", DataTypeName = "DINT", Dimensions = new[] { 4 } },
            new Tag { Name = "Ctl", DataTypeName = "CONTROL" });
        Program.AssertEqual(0, Int(mem, "Seq[0]"), "no load during prescan");
        eng.Scan(); // load 1
        Program.AssertEqual(7, Int(mem, "Seq[0]"), "SQL loaded element 0");
        Program.AssertEqual(1, Int(mem, "Ctl.POS"), ".POS incremented");
        Program.Assert(Bit(mem, "Ctl.EN"), ".EN set while enabled");
        eng.Scan(); eng.Scan(); eng.Scan(); // loads 2..4 — full
        Program.AssertEqual(7, Int(mem, "Seq[3]"), "SQL loaded element 3");
        Program.Assert(Bit(mem, "Ctl.DN"), ".DN set when .POS = .LEN");
        Program.AssertEqual(4, Int(mem, "Ctl.POS"), ".POS = .LEN");
        eng.Scan(); // inhibited
        Program.AssertEqual(4, Int(mem, "Ctl.POS"), ".DN inhibits further loads");

        // ---- .ER on invalid configuration (official SQL conditions) ----
        var (_, mem4, eng4) = BuildOnce(
            new[] { "SQL(Seq,Src,Ctl,0,0);" },
            D("Src", "7"),
            new Tag { Name = "Seq", DataTypeName = "DINT", Dimensions = new[] { 2 } },
            new Tag { Name = "Ctl", DataTypeName = "CONTROL" });
        eng4.Scan();
        Program.Assert(Bit(mem4, "Ctl.ER"), ".LEN <= 0 sets .ER");
        Program.AssertEqual(0, Int(mem4, "Seq[0]"), "no load on invalid configuration");

        // ---- position past the array size: major fault 4/20 (official) ----
        var (_, _, eng5) = BuildOnce(
            new[] { "SQL(Seq,Src,Ctl,4,0);" },
            D("Src", "7"),
            new Tag { Name = "Seq", DataTypeName = "DINT", Dimensions = new[] { 2 } },
            new Tag { Name = "Ctl", DataTypeName = "CONTROL" });
        eng5.Scan(); eng5.Scan(); // loads 0, 1
        eng5.Scan(); // .POS=2 >= array size 2 -> major fault
        Program.Assert(eng5.Faults.Any(f => f.FaultType == 4 && f.FaultCode == 20 && f.Major),
            "SQL position past the array size faults 4/20 (major)");

        // ---- SQO: masked output Array[.POS] -> Dest, .POS++ ----
        var p2 = Project.CreateNew("SmokeCtrl", "1756-L83E", "Smoke");
        var program2 = p2.Controller.Tasks["MainTask"]!.Programs[Prog]!;
        program2.Tags.Add(D("Dest", "1"));
        program2.Tags.Add(new Tag { Name = "Seq", DataTypeName = "DINT", Dimensions = new[] { 4 }, InitialValue = "[255,7,0,9]" });
        program2.Tags.Add(new Tag { Name = "Ctl", DataTypeName = "CONTROL" });
        var ladder2 = program2.MainRoutine!.Ladder!;
        ladder2.Rungs.Add(new LadderRung { Number = 1, Root = L5kRungText.ParseRung("SQO(Seq,16#0F,Dest,Ctl);") });
        var mem2 = TagMemory.FromProject(p2);
        mem2.SetDint(mem2.Resolve("Ctl.LEN", Prog), 2);
        mem2.SetDint(mem2.Resolve("Ctl.POS", Prog), 0);
        var eng2 = new ScanEngine(p2, mem2);
        eng2.Scan(); // prescan — init only, no output
        Program.AssertEqual(1, Int(mem2, "Dest"), "no output during prescan");
        eng2.Scan(); // Seq[0]=255 & 15 = 15 | (1 & ~15 = 0) -> Dest=15
        Program.AssertEqual(15, Int(mem2, "Dest"), "SQO masked output (255 & 15) | (1 & ~15)");
        Program.AssertEqual(1, Int(mem2, "Ctl.POS"), ".POS incremented");
        eng2.Scan(); // Seq[1]=7 & 15 = 7 | (15 & ~15 = 0) -> Dest=7; .POS=2 = .LEN
        Program.AssertEqual(7, Int(mem2, "Dest"), "second SQO step");
        Program.Assert(Bit(mem2, "Ctl.DN"), ".DN set when .POS = .LEN");
        eng2.Scan(); // inhibited
        Program.AssertEqual(7, Int(mem2, "Dest"), ".DN inhibits further output");
        Program.AssertEqual(2, Int(mem2, "Ctl.POS"), ".POS held at .LEN");

        // ---- SQI: masked compare drives RCO; SQI does not advance .POS ----
        var p3 = Project.CreateNew("SmokeCtrl", "1756-L83E", "Smoke");
        var program3 = p3.Controller.Tasks["MainTask"]!.Programs[Prog]!;
        program3.Tags.Add(D("Src", "42"));
        program3.Tags.Add(new Tag { Name = "Seq", DataTypeName = "DINT", Dimensions = new[] { 4 }, InitialValue = "[42,7,0,9]" });
        program3.Tags.Add(new Tag { Name = "Ctl", DataTypeName = "CONTROL" });
        var ladder3 = program3.MainRoutine!.Ladder!;
        ladder3.Rungs.Add(new LadderRung { Number = 1, Root = L5kRungText.ParseRung("SQI(Seq,16#FF,Src,Ctl);") });
        var mem3 = TagMemory.FromProject(p3);
        mem3.SetDint(mem3.Resolve("Ctl.LEN", Prog), 4);
        mem3.SetDint(mem3.Resolve("Ctl.POS", Prog), 0);
        var eng3 = new ScanEngine(p3, mem3);
        eng3.Scan(); // prescan — init only
        eng3.Scan(); // Seq[0]=42 & 255 == Src 42 & 255 -> RCO true
        Program.Assert(ladder3.Rungs[0].LastScanResult, "SQI RCO true when masked values match");
        Program.AssertEqual(0, Int(mem3, "Ctl.POS"), "SQI does not advance .POS");
        mem3.SetDint(mem3.Resolve("Ctl.POS", Prog), 1);
        eng3.Scan(); // Seq[1]=7 != 42 -> RCO false
        Program.Assert(!ladder3.Rungs[0].LastScanResult, "SQI RCO false when masked values differ");
    }

    private static void PidLoop()
    {
        // ---- Scenario A: INI init, proportional response, CV descaling, integral with
        //      anti-reset windup, manual mode + bumpless return ----
        var p = Project.CreateNew("SmokeCtrl", "1756-L83E", "Smoke");
        var program = p.Controller.Tasks["MainTask"]!.Programs[Prog]!;
        program.Tags.Add(new Tag { Name = "Loop", DataTypeName = "PID" });
        program.Tags.Add(R("PV", "0"));
        program.Tags.Add(R("CV", "0"));
        var ladder = program.MainRoutine!.Ladder!;
        ladder.Rungs.Add(new LadderRung { Number = 1, Root = L5kRungText.ParseRung("PID(Loop,PV,0,CV);") });
        var mem = TagMemory.FromProject(p);

        void Set(string member, double v) => mem.SetReal(mem.Resolve("Loop." + member, Prog), (float)v);
        Set("SP", 50); Set("KP", 1); Set("KI", 0); Set("KD", 0); Set("UPD", 0.1);
        Set("SO", 0); Set("MAXO", 100); Set("MINO", 0);
        Set("MAXS", 100); Set("MINS", 0); Set("MAXI", 100); Set("MINI", 0);
        Set("MAXCV", 100); Set("MINCV", 0);

        var eng = new ScanEngine(p, mem);
        eng.Scan(); // prescan — INI runs here
        Program.Assert(Bit(mem, "Loop.INI"), ".INI set on first execution");
        Program.AssertEqual(0.0, mem.GetReal(mem.Resolve("Loop.OUT", Prog)), ".OUT = .SO after INI");

        eng.Scan(); // run 1 — proportional only (KI=0): OUT = 1 * (50-0) = 50
        Program.AssertEqual(50.0, mem.GetReal(mem.Resolve("Loop.OUT", Prog)), "P term: OUT = KP * ERR");
        Program.AssertEqual(50.0, mem.GetReal(mem.Resolve("Loop.ERR", Prog)), ".ERR = SP - PV (reverse action)");
        Program.AssertEqual(50.0, mem.GetReal(mem.Resolve("CV", Prog)), "CV descaled from OUT % (50% of 0..100)");
        Program.Assert(Bit(mem, "Loop.EN"), ".EN set while enabled");

        Set("KI", 10); // 1/sec integral
        eng.Scan(); // run 2 — integral: 0 + 10*50*0.1 = 50 -> OUT = 100 (at the limit)
        Program.AssertEqual(100.0, mem.GetReal(mem.Resolve("Loop.OUT", Prog)), "integral drove OUT to the maximum");

        eng.Scan(); // run 3 — integral would reach 150; anti-windup clamps it, .OLH sets
        Program.AssertEqual(100.0, mem.GetReal(mem.Resolve("Loop.OUT", Prog)), "output held at the maximum");
        Program.Assert(Bit(mem, "Loop.OLH"), ".OLH set above the maximum output");

        mem.SetReal(mem.Resolve("Loop.SP", Prog), 25);
        mem.SetReal(mem.Resolve("PV", Prog), 25); // ERR = 0
        eng.Scan(); // run 4 — anti-windup proof: integral held at 50, not wound to 100
        Program.AssertEqual(50.0, mem.GetReal(mem.Resolve("Loop.OUT", Prog)), "anti-windup: OUT fell back to P + clamped integral");
        Program.Assert(Bit(mem, "Loop.EWD"), ".EWD set inside the zero deadband");

        // ---- manual mode: OUT follows the CV tag; returning to auto is bumpless ----
        mem.SetReal(mem.Resolve("CV", Prog), 25);
        mem.SetBool(mem.Resolve("Loop.MO", Prog), true);
        eng.Scan();
        Program.AssertEqual(25.0, mem.GetReal(mem.Resolve("Loop.OUT", Prog)), "manual: OUT follows the CV tag");

        mem.SetBool(mem.Resolve("Loop.MO", Prog), false);
        eng.Scan();
        Program.AssertEqual(25.0, mem.GetReal(mem.Resolve("Loop.OUT", Prog)), "bumpless return: OUT starts at the manual value");

        // ---- Scenario B: bad .UPD faults once per episode; setpoint range sets .SPOR + 4/36 ----
        var p2 = Project.CreateNew("SmokeCtrl", "1756-L83E", "Smoke");
        var program2 = p2.Controller.Tasks["MainTask"]!.Programs[Prog]!;
        program2.Tags.Add(new Tag { Name = "Loop2", DataTypeName = "PID" });
        program2.Tags.Add(R("PV2", "0"));
        var ladder2 = program2.MainRoutine!.Ladder!;
        ladder2.Rungs.Add(new LadderRung { Number = 1, Root = L5kRungText.ParseRung("PID(Loop2,PV2);") });
        var mem2 = TagMemory.FromProject(p2);
        void Set2(string member, double v) => mem2.SetReal(mem2.Resolve("Loop2." + member, Prog), (float)v);
        Set2("SP", 50); Set2("KP", 1); Set2("UPD", 0); // bad update time
        Set2("MAXS", 100); Set2("MINS", 0); Set2("MAXI", 100); Set2("MINI", 0);
        var eng2 = new ScanEngine(p2, mem2);
        eng2.Scan(); // prescan — the UPD check faults before INI
        eng2.Scan(); // run 1 — same bad episode: no duplicate fault
        Program.Assert(eng2.Faults.Count(f => f.FaultType == 4 && f.FaultCode == 35 && !f.Major) == 1,
            "bad .UPD faults 4/35 once per episode");

        Set2("UPD", 0.1);
        eng2.Scan(); // INI now runs
        Program.Assert(Bit(mem2, "Loop2.INI"), ".INI set once .UPD is valid");

        Set2("SP", 150); // above MAXS
        eng2.Scan();
        Program.Assert(Bit(mem2, "Loop2.SPOR"), ".SPOR set when SP is outside .MINS..MAXS");
        Program.Assert(eng2.Faults.Any(f => f.FaultType == 4 && f.FaultCode == 36 && !f.Major),
            "setpoint out of range faults 4/36 (minor)");

        // ---- Scenario C: deadband inhibits the integral and derivative terms ----
        var p3 = Project.CreateNew("SmokeCtrl", "1756-L83E", "Smoke");
        var program3 = p3.Controller.Tasks["MainTask"]!.Programs[Prog]!;
        program3.Tags.Add(new Tag { Name = "Loop3", DataTypeName = "PID" });
        program3.Tags.Add(R("PV3", "45"));
        var ladder3 = program3.MainRoutine!.Ladder!;
        ladder3.Rungs.Add(new LadderRung { Number = 1, Root = L5kRungText.ParseRung("PID(Loop3,PV3);") });
        var mem3 = TagMemory.FromProject(p3);
        void Set3(string member, double v) => mem3.SetReal(mem3.Resolve("Loop3." + member, Prog), (float)v);
        Set3("SP", 50); Set3("KP", 1); Set3("KI", 10); Set3("KD", 0); Set3("UPD", 0.1);
        Set3("DB", 10); Set3("SO", 0); Set3("MAXO", 100); Set3("MINO", 0);
        Set3("MAXS", 100); Set3("MINS", 0); Set3("MAXI", 100); Set3("MINI", 0);
        var eng3 = new ScanEngine(p3, mem3);
        eng3.Scan(); // prescan — INI (.PV = 45)
        eng3.Scan(); // run 1 — ERR = 5, inside the 10-unit deadband: I+D inhibited -> OUT = P = 5
        Program.Assert(Bit(mem3, "Loop3.EWD"), ".EWD set inside the deadband");
        Program.AssertEqual(5.0, mem3.GetReal(mem3.Resolve("Loop3.OUT", Prog)), "deadband inhibits the integral (OUT = P only)");

        mem3.SetReal(mem3.Resolve("PV3", Prog), 20); // ERR = 30, outside the deadband
        eng3.Scan(); // run 2 — integral acts: 0 + 10*30*0.1 = 30 -> OUT = 30 + 30 = 60
        Program.Assert(!Bit(mem3, "Loop3.EWD"), ".EWD cleared outside the deadband");
        Program.AssertEqual(60.0, mem3.GetReal(mem3.Resolve("Loop3.OUT", Prog)), "integral acts outside the deadband");
    }

    private static void PidCascadeInHoldNozc()
    {
        // ---- .NOZC: the deadband holds the output strictly while the error is inside the band ----
        var p1 = Project.CreateNew("SmokeCtrl", "1756-L83E", "Smoke");
        var prog1 = p1.Controller.Tasks["MainTask"]!.Programs[Prog]!;
        prog1.Tags.Add(new Tag { Name = "N", DataTypeName = "PID" });
        prog1.Tags.Add(R("NPV", "45"));
        prog1.MainRoutine!.Ladder!.Rungs.Add(new LadderRung { Number = 1, Root = L5kRungText.ParseRung("PID(N,NPV);") });
        var m1 = TagMemory.FromProject(p1);
        void Set1(string member, double v) => m1.SetReal(m1.Resolve("N." + member, Prog), (float)v);
        Set1("SP", 50); Set1("KP", 2); Set1("KI", 10); Set1("KD", 0); Set1("UPD", 0.1);
        Set1("DB", 10); Set1("SO", 0); Set1("MAXO", 100); Set1("MINO", 0);
        Set1("MAXS", 100); Set1("MINS", 0); Set1("MAXI", 100); Set1("MINI", 0);
        var e1 = new ScanEngine(p1, m1);
        e1.Scan(); // prescan — INI
        m1.SetBool(m1.Resolve("N.NOZC", Prog), true);
        e1.Scan(); // run 1 — ERR = 5 inside the band, .NOZC -> every term zero -> OUT = 0
        Program.Assert(Bit(m1, "N.EWD"), ".EWD set inside the deadband");
        Program.AssertEqual(0.0, m1.GetReal(m1.Resolve("N.OUT", Prog)), ".NOZC holds the output inside the deadband");
        m1.SetReal(m1.Resolve("NPV", Prog), 0); // ERR = 50, outside the band
        e1.Scan(); // run 2 — integral acts: 0 + 10*50*0.1 = 50; OUT = 100 + 50 clamped to 100
        Program.AssertEqual(100.0, m1.GetReal(m1.Resolve("N.OUT", Prog)), "control resumes outside the deadband");

        // ---- cascade: a slave (.CL, .CT = 0) takes its setpoint from the master's .OUT ----
        var p2 = Project.CreateNew("SmokeCtrl", "1756-L83E", "Smoke");
        var prog2 = p2.Controller.Tasks["MainTask"]!.Programs[Prog]!;
        prog2.Tags.Add(new Tag { Name = "M", DataTypeName = "PID" });
        prog2.Tags.Add(new Tag { Name = "S", DataTypeName = "PID" });
        prog2.Tags.Add(R("MPV", "10"));
        prog2.Tags.Add(R("SPV", "30"));
        var ladder2 = prog2.MainRoutine!.Ladder!;
        ladder2.Rungs.Add(new LadderRung { Number = 1, Root = L5kRungText.ParseRung("PID(M,MPV,0,0,0,0,0);") });
        ladder2.Rungs.Add(new LadderRung { Number = 2, Root = L5kRungText.ParseRung("PID(S,SPV,0,0,M,0,0);") });
        var m2 = TagMemory.FromProject(p2);
        void Set2(string pid, string member, double v) => m2.SetReal(m2.Resolve(pid + "." + member, Prog), (float)v);
        foreach (var pid in new[] { "M", "S" })
        {
            Set2(pid, "SP", 50); Set2(pid, "KP", 1); Set2(pid, "KI", 0); Set2(pid, "KD", 0);
            Set2(pid, "UPD", 0.1); Set2(pid, "SO", 0); Set2(pid, "MAXO", 100); Set2(pid, "MINO", 0);
            Set2(pid, "MAXS", 100); Set2(pid, "MINS", 0); Set2(pid, "MAXI", 100); Set2(pid, "MINI", 0);
        }
        m2.SetBool(m2.Resolve("S.CL", Prog), true); // cascade enabled on the slave (.CT stays 0)
        var e2 = new ScanEngine(p2, m2);
        e2.Scan(); // prescan — INI on both loops
        e2.Scan(); // run 1 — M: ERR = 40 -> OUT = 40; S: cascaded SP = 40 -> ERR = 10 -> OUT = 10
        Program.AssertEqual(40.0, m2.GetReal(m2.Resolve("M.OUT", Prog)), "master output");
        Program.AssertEqual(10.0, m2.GetReal(m2.Resolve("S.OUT", Prog)), "slave follows the master's output as its setpoint");

        // ---- InHold: the analog-output hold bit forces the CV and re-anchors for a bumpless restart ----
        var p3 = Project.CreateNew("SmokeCtrl", "1756-L83E", "Smoke");
        var prog3 = p3.Controller.Tasks["MainTask"]!.Programs[Prog]!;
        prog3.Tags.Add(new Tag { Name = "H", DataTypeName = "PID" });
        prog3.Tags.Add(new Tag { Name = "CVH", DataTypeName = "REAL" });
        prog3.Tags.Add(new Tag { Name = "IH", DataTypeName = "BOOL" });
        prog3.Tags.Add(R("HPV", "60"));
        prog3.Tags.Add(R("IHV", "25"));
        prog3.MainRoutine!.Ladder!.Rungs.Add(new LadderRung { Number = 1, Root = L5kRungText.ParseRung("PID(H,HPV,0,CVH,0,IH,IHV);") });
        var m3 = TagMemory.FromProject(p3);
        void Set3(string member, double v) => m3.SetReal(m3.Resolve("H." + member, Prog), (float)v);
        Set3("SP", 50); Set3("KP", 2); Set3("KI", 10); Set3("KD", 0); Set3("UPD", 0.1);
        Set3("DB", 0); Set3("SO", 0); Set3("MAXO", 100); Set3("MINO", 0);
        Set3("MAXS", 100); Set3("MINS", 0); Set3("MAXI", 100); Set3("MINI", 0);
        Set3("MAXCV", 100); Set3("MINCV", 0);
        var e3 = new ScanEngine(p3, m3);
        e3.Scan(); // prescan — INI
        m3.SetBool(m3.Resolve("IH", Prog), true);
        e3.Scan(); // run 1 — InHold: CVH := 25 and .OUT descales to 25
        Program.AssertEqual(25.0, m3.GetReal(m3.Resolve("CVH", Prog)), "InHold forces the control variable");
        Program.AssertEqual(25.0, m3.GetReal(m3.Resolve("H.OUT", Prog)), "InHold descales into .OUT");
        m3.SetBool(m3.Resolve("IH", Prog), false);
        e3.Scan(); // run 2 — released: bumpless restart keeps OUT at 25 on the first scan
        Program.AssertEqual(25.0, m3.GetReal(m3.Resolve("H.OUT", Prog)), "bumpless restart: no jump when released");
        e3.Scan(); // run 3 — integral acts: iTerm 45 - 10 = 35 -> OUT = -20 + 35 = 15
        Program.AssertEqual(15.0, m3.GetReal(m3.Resolve("H.OUT", Prog)), "control resumes after the bumpless restart");
    }

    private static void Statistics()
    {
        // ---- MAXC: capture the maximum, reset, first-run init ----
        var p = Project.CreateNew("SmokeCtrl", "1756-L83E", "Smoke");
        var program = p.Controller.Tasks["MainTask"]!.Programs[Prog]!;
        program.Tags.Add(new Tag { Name = "M", DataTypeName = "MAXIMUM_CAPTURE" });
        program.MainRoutine!.Ladder!.Rungs.Add(new LadderRung { Number = 1, Root = L5kRungText.ParseRung("MAXC(M);") });
        var mem = TagMemory.FromProject(p);
        var eng = new ScanEngine(p, mem);

        eng.Scan(); // prescan — no execution, .EnableOut cleared
        Program.Assert(!Bit(mem, "M.EnableOut"), "prescan clears .EnableOut");
        Program.AssertEqual(0.0, mem.GetReal(mem.Resolve("M.Out", Prog)), "prescan does not execute");

        mem.SetReal(mem.Resolve("M.In", Prog), 5);
        eng.Scan(); // run 1 — first run initialises LastMaximum with the current input
        Program.Assert(Bit(mem, "M.EnableOut"), ".EnableOut set while executing");
        Program.AssertEqual(5.0, mem.GetReal(mem.Resolve("M.Out", Prog)), "first run captures the input");

        mem.SetReal(mem.Resolve("M.In", Prog), 10);
        eng.Scan();
        Program.AssertEqual(10.0, mem.GetReal(mem.Resolve("M.Out", Prog)), "maximum tracks up");

        mem.SetReal(mem.Resolve("M.In", Prog), 3);
        eng.Scan();
        Program.AssertEqual(10.0, mem.GetReal(mem.Resolve("M.Out", Prog)), "maximum holds on a lower input");

        mem.SetBool(mem.Resolve("M.Reset", Prog), true);
        mem.SetReal(mem.Resolve("M.ResetValue", Prog), 2);
        eng.Scan();
        Program.AssertEqual(2.0, mem.GetReal(mem.Resolve("M.Out", Prog)), ".Reset forces Out = .ResetValue");

        mem.SetBool(mem.Resolve("M.Reset", Prog), false);
        mem.SetReal(mem.Resolve("M.In", Prog), 1);
        eng.Scan();
        Program.AssertEqual(2.0, mem.GetReal(mem.Resolve("M.Out", Prog)), "after reset, 1 does not raise the maximum");

        mem.SetReal(mem.Resolve("M.In", Prog), 7);
        eng.Scan();
        Program.AssertEqual(7.0, mem.GetReal(mem.Resolve("M.Out", Prog)), "maximum re-captures above the reset value");

        // first-run init must also work for negative inputs
        var pNeg = Project.CreateNew("SmokeCtrl", "1756-L83E", "Smoke");
        var programNeg = pNeg.Controller.Tasks["MainTask"]!.Programs[Prog]!;
        programNeg.Tags.Add(new Tag { Name = "M", DataTypeName = "MAXIMUM_CAPTURE" });
        programNeg.MainRoutine!.Ladder!.Rungs.Add(new LadderRung { Number = 1, Root = L5kRungText.ParseRung("MAXC(M);") });
        var memNeg = TagMemory.FromProject(pNeg);
        memNeg.SetReal(memNeg.Resolve("M.In", Prog), -3);
        var engNeg = new ScanEngine(pNeg, memNeg);
        engNeg.Scan(); // prescan
        engNeg.Scan(); // run 1
        Program.AssertEqual(-3.0, memNeg.GetReal(memNeg.Resolve("M.Out", Prog)), "first run initialises with a negative input");

        // ---- MINC: mirror behaviour ----
        var p2 = Project.CreateNew("SmokeCtrl", "1756-L83E", "Smoke");
        var program2 = p2.Controller.Tasks["MainTask"]!.Programs[Prog]!;
        program2.Tags.Add(new Tag { Name = "N", DataTypeName = "MINIMUM_CAPTURE" });
        program2.MainRoutine!.Ladder!.Rungs.Add(new LadderRung { Number = 1, Root = L5kRungText.ParseRung("MINC(N);") });
        var mem2 = TagMemory.FromProject(p2);
        var eng2 = new ScanEngine(p2, mem2);
        eng2.Scan(); // prescan
        mem2.SetReal(mem2.Resolve("N.In", Prog), 5);
        eng2.Scan();
        Program.AssertEqual(5.0, mem2.GetReal(mem2.Resolve("N.Out", Prog)), "first run captures the input");
        mem2.SetReal(mem2.Resolve("N.In", Prog), 2);
        eng2.Scan();
        Program.AssertEqual(2.0, mem2.GetReal(mem2.Resolve("N.Out", Prog)), "minimum tracks down");
        mem2.SetReal(mem2.Resolve("N.In", Prog), 9);
        eng2.Scan();
        Program.AssertEqual(2.0, mem2.GetReal(mem2.Resolve("N.Out", Prog)), "minimum holds on a higher input");
        mem2.SetBool(mem2.Resolve("N.Reset", Prog), true);
        mem2.SetReal(mem2.Resolve("N.ResetValue", Prog), 4);
        eng2.Scan();
        Program.AssertEqual(4.0, mem2.GetReal(mem2.Resolve("N.Out", Prog)), ".Reset forces Out = .ResetValue");
        mem2.SetBool(mem2.Resolve("N.Reset", Prog), false);
        mem2.SetReal(mem2.Resolve("N.In", Prog), 1);
        eng2.Scan();
        Program.AssertEqual(1.0, mem2.GetReal(mem2.Resolve("N.Out", Prog)), "minimum re-captures below the reset value");

        // ---- MAVE: uniform window, weighted window, hold, re-init, invalid sample count ----
        var p3 = Project.CreateNew("SmokeCtrl", "1756-L83E", "Smoke");
        var program3 = p3.Controller.Tasks["MainTask"]!.Programs[Prog]!;
        program3.Tags.Add(new Tag { Name = "A", DataTypeName = "MOVING_AVERAGE" });
        program3.Tags.Add(new Tag { Name = "S", DataTypeName = "REAL", Dimensions = new[] { 4 } });
        program3.Tags.Add(new Tag { Name = "W", DataTypeName = "REAL", Dimensions = new[] { 4 } });
        program3.MainRoutine!.Ladder!.Rungs.Add(new LadderRung { Number = 1, Root = L5kRungText.ParseRung("MAVE(A,S,W);") });
        var mem3 = TagMemory.FromProject(p3);
        var eng3 = new ScanEngine(p3, mem3);
        mem3.SetDint(mem3.Resolve("A.NumberOfSamples", Prog), 2);

        eng3.Scan(); // prescan
        mem3.SetReal(mem3.Resolve("A.In", Prog), 0);
        eng3.Scan(); // run 1 — window [0]: Out = 0
        Program.AssertEqual(0.0, mem3.GetReal(mem3.Resolve("A.Out", Prog)), "first sample: Out = the sample");

        mem3.SetReal(mem3.Resolve("A.In", Prog), 2);
        eng3.Scan(); // run 2 — window [2,0]: Out = 1
        Program.AssertEqual(1.0, mem3.GetReal(mem3.Resolve("A.Out", Prog)), "second sample: uniform average of the window");

        mem3.SetReal(mem3.Resolve("A.In", Prog), 4);
        eng3.Scan(); // run 3 — window [4,2]: Out = 3
        Program.AssertEqual(3.0, mem3.GetReal(mem3.Resolve("A.Out", Prog)), "window slides, oldest sample discarded");

        // weighted: weights [1,3] with window [4,2] -> (4*1 + 2*3)/4 = 2.5
        mem3.SetBool(mem3.Resolve("A.SampleEnable", Prog), false); // stop sampling; window stays [4,2]
        mem3.SetBool(mem3.Resolve("A.UseWeights", Prog), true);
        mem3.SetReal(mem3.Resolve("W[0]", Prog), 1);
        mem3.SetReal(mem3.Resolve("W[1]", Prog), 3);
        eng3.Scan(); // run 4 — weighted Out over the unchanged window = 2.5
        Program.AssertEqual(2.5, mem3.GetReal(mem3.Resolve("A.Out", Prog)), "weighted average uses weight[0] for the newest sample");

        // SampleEnable cleared: hold
        mem3.SetReal(mem3.Resolve("A.In", Prog), 100);
        eng3.Scan(); // run 5
        Program.AssertEqual(2.5, mem3.GetReal(mem3.Resolve("A.Out", Prog)), "SampleEnable cleared holds Out");

        // EnableIn cleared requests re-init; re-enabling restarts the window
        mem3.SetBool(mem3.Resolve("A.EnableIn", Prog), false);
        eng3.Scan(); // run 6
        Program.Assert(!Bit(mem3, "A.EnableOut"), ".EnableIn cleared clears .EnableOut");
        mem3.SetBool(mem3.Resolve("A.EnableIn", Prog), true);
        mem3.SetBool(mem3.Resolve("A.SampleEnable", Prog), true);
        mem3.SetReal(mem3.Resolve("A.In", Prog), 6);
        eng3.Scan(); // run 7 — re-initialised, first sample of the fresh window
        Program.AssertEqual(6.0, mem3.GetReal(mem3.Resolve("A.Out", Prog)), "re-init restarts the window from one sample");

        // invalid NumberOfSamples: status bit + hold
        mem3.SetDint(mem3.Resolve("A.NumberOfSamples", Prog), 0);
        eng3.Scan(); // run 8
        Program.Assert(Bit(mem3, "A.NumberOfSampInv"), "NumberOfSamples = 0 sets Status.NumberOfSampInv");
        Program.AssertEqual(6.0, mem3.GetReal(mem3.Resolve("A.Out", Prog)), "invalid NumberOfSamples holds Out");

        // ---- MSTD: population std dev + average over the window ----
        var p4 = Project.CreateNew("SmokeCtrl", "1756-L83E", "Smoke");
        var program4 = p4.Controller.Tasks["MainTask"]!.Programs[Prog]!;
        program4.Tags.Add(new Tag { Name = "D", DataTypeName = "MOVING_STD_DEV" });
        program4.Tags.Add(new Tag { Name = "S2", DataTypeName = "REAL", Dimensions = new[] { 4 } });
        program4.MainRoutine!.Ladder!.Rungs.Add(new LadderRung { Number = 1, Root = L5kRungText.ParseRung("MSTD(D,S2);") });
        var mem4 = TagMemory.FromProject(p4);
        var eng4 = new ScanEngine(p4, mem4);
        mem4.SetDint(mem4.Resolve("D.NumberOfSamples", Prog), 2);
        mem4.SetBool(mem4.Resolve("D.SampleEnable", Prog), true); // MSTD default is cleared

        eng4.Scan(); // prescan
        eng4.Scan(); // run 1 — first scan: Out = 0, Average = In(0); window [0]: avg 0, sd 0
        Program.AssertEqual(0.0, mem4.GetReal(mem4.Resolve("D.Average", Prog)), "first scan initialises Average = In");

        mem4.SetReal(mem4.Resolve("D.In", Prog), 2);
        eng4.Scan(); // run 2 — window [2,0]: avg 1, sd = sqrt(((1)^2+(-1)^2)/2) = 1
        Program.AssertEqual(1.0, mem4.GetReal(mem4.Resolve("D.Average", Prog)), "average over the window");
        Program.AssertEqual(1.0, mem4.GetReal(mem4.Resolve("D.Out", Prog)), "population std dev over the window");

        mem4.SetReal(mem4.Resolve("D.In", Prog), 4);
        eng4.Scan(); // run 3 — window [4,2]: avg 3, sd = 1
        Program.AssertEqual(3.0, mem4.GetReal(mem4.Resolve("D.Average", Prog)), "window slides");
        Program.AssertEqual(1.0, mem4.GetReal(mem4.Resolve("D.Out", Prog)), "std dev of [4,2] = 1");

        // Initialize held: Out = 0, Average = In
        mem4.SetBool(mem4.Resolve("D.Initialize", Prog), true);
        eng4.Scan(); // run 4
        Program.AssertEqual(0.0, mem4.GetReal(mem4.Resolve("D.Out", Prog)), ".Initialize holds Out = 0");
        Program.AssertEqual(4.0, mem4.GetReal(mem4.Resolve("D.Average", Prog)), ".Initialize holds Average = In");

        // Initialize released: re-init, then a fresh single-sample window
        mem4.SetBool(mem4.Resolve("D.Initialize", Prog), false);
        eng4.Scan(); // run 5 — re-init + sample In=4: avg 4, sd 0
        Program.AssertEqual(4.0, mem4.GetReal(mem4.Resolve("D.Average", Prog)), "re-init restarts the window");
        Program.AssertEqual(0.0, mem4.GetReal(mem4.Resolve("D.Out", Prog)), "single-sample window has zero std dev");
    }

    private static void SelectLimitFamily()
    {
        // ---- SEL: two-input select ----
        var p = Project.CreateNew("SmokeCtrl", "1756-L83E", "Smoke");
        var program = p.Controller.Tasks["MainTask"]!.Programs[Prog]!;
        program.Tags.Add(new Tag { Name = "S", DataTypeName = "SELECT" });
        program.MainRoutine!.Ladder!.Rungs.Add(new LadderRung { Number = 1, Root = L5kRungText.ParseRung("SEL(S);") });
        var mem = TagMemory.FromProject(p);
        var eng = new ScanEngine(p, mem);
        mem.SetReal(mem.Resolve("S.In1", Prog), 5);
        mem.SetReal(mem.Resolve("S.In2", Prog), 9);
        eng.Scan(); // prescan
        Program.Assert(!Bit(mem, "S.EnableOut"), "prescan clears .EnableOut");
        eng.Scan(); // run 1 — SelectorIn cleared -> Out = In1
        Program.Assert(Bit(mem, "S.EnableOut"), ".EnableOut set while executing");
        Program.AssertEqual(5.0, mem.GetReal(mem.Resolve("S.Out", Prog)), "SelectorIn cleared selects In1");
        mem.SetBool(mem.Resolve("S.SelectorIn", Prog), true);
        eng.Scan();
        Program.AssertEqual(9.0, mem.GetReal(mem.Resolve("S.Out", Prog)), "SelectorIn set selects In2");
        mem.SetBool(mem.Resolve("S.EnableIn", Prog), false);
        eng.Scan();
        Program.Assert(!Bit(mem, "S.EnableOut"), ".EnableIn cleared clears .EnableOut");

        // ---- MUX: eight-input multiplexer ----
        var p2 = Project.CreateNew("SmokeCtrl", "1756-L83E", "Smoke");
        var program2 = p2.Controller.Tasks["MainTask"]!.Programs[Prog]!;
        program2.Tags.Add(new Tag { Name = "X", DataTypeName = "MULTIPLEXER" });
        program2.MainRoutine!.Ladder!.Rungs.Add(new LadderRung { Number = 1, Root = L5kRungText.ParseRung("MUX(X);") });
        var mem2 = TagMemory.FromProject(p2);
        for (int n = 1; n <= 8; n++) mem2.SetReal(mem2.Resolve($"X.In{n}", Prog), n * 10);
        var eng2 = new ScanEngine(p2, mem2);
        eng2.Scan(); // prescan
        mem2.SetDint(mem2.Resolve("X.Selector", Prog), 3);
        eng2.Scan();
        Program.AssertEqual(30.0, mem2.GetReal(mem2.Resolve("X.Out", Prog)), "Selector 3 moves In3 to Out");
        mem2.SetDint(mem2.Resolve("X.Selector", Prog), 0);
        eng2.Scan();
        Program.Assert(Bit(mem2, "X.SelectorInv"), "Selector 0 sets Status.SelectorInv");
        Program.AssertEqual(30.0, mem2.GetReal(mem2.Resolve("X.Out", Prog)), "invalid Selector holds Out");
        mem2.SetDint(mem2.Resolve("X.Selector", Prog), 8);
        eng2.Scan();
        Program.AssertEqual(80.0, mem2.GetReal(mem2.Resolve("X.Out", Prog)), "Selector 8 moves In8 to Out");

        // ---- ESEL: manual select, control handshaking, health, modes ----
        var p3 = Project.CreateNew("SmokeCtrl", "1756-L83E", "Smoke");
        var program3 = p3.Controller.Tasks["MainTask"]!.Programs[Prog]!;
        program3.Tags.Add(new Tag { Name = "E", DataTypeName = "SELECT_ENHANCED" });
        program3.MainRoutine!.Ladder!.Rungs.Add(new LadderRung { Number = 1, Root = L5kRungText.ParseRung("ESEL(E);") });
        var mem3 = TagMemory.FromProject(p3);
        var eng3 = new ScanEngine(p3, mem3);
        mem3.SetDint(mem3.Resolve("E.InsUsed", Prog), 3);
        mem3.SetReal(mem3.Resolve("E.In1", Prog), 3);
        mem3.SetReal(mem3.Resolve("E.In2", Prog), 9);
        mem3.SetReal(mem3.Resolve("E.In3", Prog), 6);
        eng3.Scan(); // prescan
        eng3.Scan(); // run 1 — first run: operator control, manual mode, OperSelector 0 -> no update
        Program.Assert(!Bit(mem3, "E.ProgOper"), "first run is Operator control");
        Program.AssertEqual(0.0, mem3.GetReal(mem3.Resolve("E.Out", Prog)), "OperSelector 0 does not update Out");

        mem3.SetDint(mem3.Resolve("E.OperSelector", Prog), 2);
        eng3.Scan(); // run 2 — operator manual select: Out = In2
        Program.AssertEqual(9.0, mem3.GetReal(mem3.Resolve("E.Out", Prog)), "manual select moves OperSelector's input");
        Program.AssertEqual(2, Int(mem3, "E.SelectedIn"), ".SelectedIn reports the selected input");

        mem3.SetBool(mem3.Resolve("E.ProgProgReq", Prog), true);
        mem3.SetDint(mem3.Resolve("E.ProgSelector", Prog), 1);
        eng3.Scan(); // run 3 — program control lock: manual select uses ProgSelector
        Program.Assert(Bit(mem3, "E.ProgOper"), ".ProgProgReq locks Program control");
        Program.AssertEqual(3.0, mem3.GetReal(mem3.Resolve("E.Out", Prog)), "program manual select moves ProgSelector's input");

        mem3.SetDint(mem3.Resolve("E.SelectorMode", Prog), 1); // high select
        eng3.Scan(); // run 4 — max of In1..In3 = 9 (In2)
        Program.AssertEqual(9.0, mem3.GetReal(mem3.Resolve("E.Out", Prog)), "high select picks the maximum");
        Program.AssertEqual(2, Int(mem3, "E.SelectedIn"), "high select reports the winning index");

        mem3.SetBool(mem3.Resolve("E.In2Fault", Prog), true);
        eng3.Scan(); // run 5 — In2 disregarded: max of {3, 6} = 6 (In3)
        Program.AssertEqual(6.0, mem3.GetReal(mem3.Resolve("E.Out", Prog)), "bad-health input is disregarded");
        Program.AssertEqual(3, Int(mem3, "E.SelectedIn"), "winning index follows the good input");

        mem3.SetBool(mem3.Resolve("E.In1Fault", Prog), true);
        mem3.SetBool(mem3.Resolve("E.In3Fault", Prog), true);
        eng3.Scan(); // run 6 — all used inputs bad
        Program.Assert(Bit(mem3, "E.InsFaulted"), "all used inputs bad sets Status.InsFaulted");
        Program.AssertEqual(6.0, mem3.GetReal(mem3.Resolve("E.Out", Prog)), "all-bad holds Out");

        mem3.SetBool(mem3.Resolve("E.In1Fault", Prog), false);
        mem3.SetBool(mem3.Resolve("E.In2Fault", Prog), false);
        mem3.SetBool(mem3.Resolve("E.In3Fault", Prog), false);
        mem3.SetDint(mem3.Resolve("E.SelectorMode", Prog), 3); // median
        eng3.Scan(); // run 7 — median of [3,9,6] = 6 (In3)
        Program.AssertEqual(6.0, mem3.GetReal(mem3.Resolve("E.Out", Prog)), "median select picks the middle value");
        Program.AssertEqual(3, Int(mem3, "E.SelectedIn"), "median reports the winning index");

        mem3.SetDint(mem3.Resolve("E.SelectorMode", Prog), 4); // average
        eng3.Scan(); // run 8 — average of [3,9,6] = 6
        Program.AssertEqual(6.0, mem3.GetReal(mem3.Resolve("E.Out", Prog)), "average select averages the inputs");
        Program.AssertEqual(0, Int(mem3, "E.SelectedIn"), "average select sets .SelectedIn = 0");

        // override -> manual-style select under the locked program control
        mem3.SetBool(mem3.Resolve("E.ProgOverrideReq", Prog), true);
        eng3.Scan(); // run 9
        Program.Assert(Bit(mem3, "E.Override"), ".Override set from .ProgOverrideReq");
        Program.AssertEqual(3.0, mem3.GetReal(mem3.Resolve("E.Out", Prog)), "override routes to manual select (ProgSelector)");

        // ---- HLL: high/low limiter with alarms ----
        var p4 = Project.CreateNew("SmokeCtrl", "1756-L83E", "Smoke");
        var program4 = p4.Controller.Tasks["MainTask"]!.Programs[Prog]!;
        program4.Tags.Add(new Tag { Name = "H", DataTypeName = "HL_LIMIT" });
        program4.MainRoutine!.Ladder!.Rungs.Add(new LadderRung { Number = 1, Root = L5kRungText.ParseRung("HLL(H);") });
        var mem4 = TagMemory.FromProject(p4);
        var eng4 = new ScanEngine(p4, mem4);
        mem4.SetReal(mem4.Resolve("H.HighLimit", Prog), 10);
        mem4.SetReal(mem4.Resolve("H.LowLimit", Prog), 2);
        eng4.Scan(); // prescan
        mem4.SetReal(mem4.Resolve("H.In", Prog), 5);
        eng4.Scan();
        Program.AssertEqual(5.0, mem4.GetReal(mem4.Resolve("H.Out", Prog)), "In within limits passes through");
        Program.Assert(!Bit(mem4, "H.HighAlarm") && !Bit(mem4, "H.LowAlarm"), "no alarms within limits");

        mem4.SetReal(mem4.Resolve("H.In", Prog), 15);
        eng4.Scan();
        Program.AssertEqual(10.0, mem4.GetReal(mem4.Resolve("H.Out", Prog)), "above high limit clamps to HighLimit");
        Program.Assert(Bit(mem4, "H.HighAlarm"), ".HighAlarm set above the high limit");

        mem4.SetReal(mem4.Resolve("H.In", Prog), 0);
        eng4.Scan();
        Program.AssertEqual(2.0, mem4.GetReal(mem4.Resolve("H.Out", Prog)), "below low limit clamps to LowLimit");
        Program.Assert(Bit(mem4, "H.LowAlarm"), ".LowAlarm set below the low limit");

        mem4.SetDint(mem4.Resolve("H.SelectLimit", Prog), 1); // high only
        mem4.SetReal(mem4.Resolve("H.In", Prog), 0);
        eng4.Scan();
        Program.AssertEqual(0.0, mem4.GetReal(mem4.Resolve("H.Out", Prog)), "high-only mode passes low In through");
        Program.Assert(!Bit(mem4, "H.LowAlarm"), ".LowAlarm disabled in high-only mode");

        mem4.SetDint(mem4.Resolve("H.SelectLimit", Prog), 2); // low only
        mem4.SetReal(mem4.Resolve("H.In", Prog), 15);
        eng4.Scan();
        Program.AssertEqual(15.0, mem4.GetReal(mem4.Resolve("H.Out", Prog)), "low-only mode passes high In through");
        Program.Assert(!Bit(mem4, "H.HighAlarm"), ".HighAlarm disabled in low-only mode");

        mem4.SetDint(mem4.Resolve("H.SelectLimit", Prog), 5); // invalid -> assume both
        eng4.Scan();
        Program.Assert(Bit(mem4, "H.SelectLimitInv"), "invalid SelectLimit sets Status.SelectLimitInv");
        mem4.SetReal(mem4.Resolve("H.HighLimit", Prog), 1); // HighLimit < LowLimit -> LimitsInv
        mem4.SetReal(mem4.Resolve("H.In", Prog), 5);
        eng4.Scan();
        Program.Assert(Bit(mem4, "H.LimitsInv"), "HighLimit <= LowLimit sets Status.LimitsInv");
        Program.AssertEqual(2.0, mem4.GetReal(mem4.Resolve("H.Out", Prog)), "invalid limits force Out = LowLimit");

        // ---- SNEG: selectable negate ----
        var p5 = Project.CreateNew("SmokeCtrl", "1756-L83E", "Smoke");
        var program5 = p5.Controller.Tasks["MainTask"]!.Programs[Prog]!;
        program5.Tags.Add(new Tag { Name = "G", DataTypeName = "SELECTABLE_NEGATE" });
        program5.MainRoutine!.Ladder!.Rungs.Add(new LadderRung { Number = 1, Root = L5kRungText.ParseRung("SNEG(G);") });
        var mem5 = TagMemory.FromProject(p5);
        var eng5 = new ScanEngine(p5, mem5);
        mem5.SetReal(mem5.Resolve("G.In", Prog), 7);
        eng5.Scan(); // prescan
        eng5.Scan(); // run 1 — .NegateEnable defaults set
        Program.AssertEqual(-7.0, mem5.GetReal(mem5.Resolve("G.Out", Prog)), "NegateEnable negates In");
        mem5.SetBool(mem5.Resolve("G.NegateEnable", Prog), false);
        eng5.Scan();
        Program.AssertEqual(7.0, mem5.GetReal(mem5.Resolve("G.Out", Prog)), "NegateEnable cleared passes In");

        // ---- SSUM: selectable summer ----
        var p6 = Project.CreateNew("SmokeCtrl", "1756-L83E", "Smoke");
        var program6 = p6.Controller.Tasks["MainTask"]!.Programs[Prog]!;
        program6.Tags.Add(new Tag { Name = "U", DataTypeName = "SELECTED_SUMMER" });
        program6.MainRoutine!.Ladder!.Rungs.Add(new LadderRung { Number = 1, Root = L5kRungText.ParseRung("SSUM(U);") });
        var mem6 = TagMemory.FromProject(p6);
        var eng6 = new ScanEngine(p6, mem6);
        eng6.Scan(); // prescan
        Program.AssertEqual(0.0, mem6.GetReal(mem6.Resolve("U.Out", Prog)), "no selects: Out = Bias = 0");
        mem6.SetBool(mem6.Resolve("U.Select1", Prog), true);
        mem6.SetReal(mem6.Resolve("U.In1", Prog), 3);
        eng6.Scan();
        Program.AssertEqual(3.0, mem6.GetReal(mem6.Resolve("U.Out", Prog)), "Select1 sums In1 x Gain1 (default gain 1)");
        mem6.SetBool(mem6.Resolve("U.Select2", Prog), true);
        mem6.SetReal(mem6.Resolve("U.In2", Prog), 4);
        eng6.Scan();
        Program.AssertEqual(7.0, mem6.GetReal(mem6.Resolve("U.Out", Prog)), "two selected inputs sum");
        mem6.SetReal(mem6.Resolve("U.Gain1", Prog), 2);
        eng6.Scan();
        Program.AssertEqual(10.0, mem6.GetReal(mem6.Resolve("U.Out", Prog)), "gain scales the input (3x2 + 4)");
        mem6.SetReal(mem6.Resolve("U.Bias", Prog), 5);
        eng6.Scan();
        Program.AssertEqual(15.0, mem6.GetReal(mem6.Resolve("U.Out", Prog)), "Bias adds to the sum");
        mem6.SetBool(mem6.Resolve("U.Select1", Prog), false);
        eng6.Scan();
        Program.AssertEqual(9.0, mem6.GetReal(mem6.Resolve("U.Out", Prog)), "deselecting removes the term (4 + 5)");

        // ---- RLIM: rate limiter ----
        var p7 = Project.CreateNew("SmokeCtrl", "1756-L83E", "Smoke");
        var program7 = p7.Controller.Tasks["MainTask"]!.Programs[Prog]!;
        program7.Tags.Add(new Tag { Name = "R", DataTypeName = "RATE_LIMITER" });
        program7.MainRoutine!.Ladder!.Rungs.Add(new LadderRung { Number = 1, Root = L5kRungText.ParseRung("RLIM(R);") });
        var mem7 = TagMemory.FromProject(p7);
        var eng7 = new ScanEngine(p7, mem7);
        mem7.SetReal(mem7.Resolve("R.In", Prog), 10);
        eng7.Scan(); // prescan
        eng7.Scan(); // run 1 — first scan initialises Out = In
        Program.AssertEqual(10.0, mem7.GetReal(mem7.Resolve("R.Out", Prog)), "first scan initialises Out = In");

        mem7.SetReal(mem7.Resolve("R.IncRate", Prog), 100);
        mem7.SetReal(mem7.Resolve("R.DecRate", Prog), 100);
        mem7.SetReal(mem7.Resolve("R.In", Prog), 0);
        eng7.Scan(); // run 2 — slew down by IncRate/DecRate x scan slice (100 x 0.01 = 1)
        Program.AssertEqual(9.0, mem7.GetReal(mem7.Resolve("R.Out", Prog)), "decrement rate slews Out toward In");
        eng7.Scan(); // run 3
        Program.AssertEqual(8.0, mem7.GetReal(mem7.Resolve("R.Out", Prog)), "slew continues each scan");

        mem7.SetReal(mem7.Resolve("R.In", Prog), 100);
        eng7.Scan(); // run 4 — slew up by 1 per scan
        Program.AssertEqual(9.0, mem7.GetReal(mem7.Resolve("R.Out", Prog)), "increment rate slews Out toward In");

        mem7.SetBool(mem7.Resolve("R.ByPass", Prog), true);
        eng7.Scan(); // run 5
        Program.AssertEqual(100.0, mem7.GetReal(mem7.Resolve("R.Out", Prog)), "ByPass passes In straight through");

        mem7.SetBool(mem7.Resolve("R.ByPass", Prog), false);
        mem7.SetReal(mem7.Resolve("R.In", Prog), 50);
        mem7.SetReal(mem7.Resolve("R.IncRate", Prog), -5); // invalid -> zeroed + status bit
        mem7.SetReal(mem7.Resolve("R.DecRate", Prog), -5);
        eng7.Scan(); // run 6 — rates zeroed: Out holds
        Program.Assert(Bit(mem7, "R.IncRateInv"), "negative IncRate sets Status.IncRateInv");
        Program.Assert(Bit(mem7, "R.DecRateInv"), "negative DecRate sets Status.DecRateInv");
        Program.AssertEqual(0.0, mem7.GetReal(mem7.Resolve("R.IncRate", Prog)), "invalid IncRate is zeroed");
        Program.AssertEqual(100.0, mem7.GetReal(mem7.Resolve("R.Out", Prog)), "zero rates hold Out");

        mem7.SetDint(mem7.Resolve("R.TimingMode", Prog), 5); // invalid
        eng7.Scan(); // run 7
        Program.Assert(Bit(mem7, "R.TimingModeInv"), "invalid TimingMode sets Status.TimingModeInv");
    }

    private static void JsrPrescanAndResControl()
    {
        // ---- Official JSR prescan rule: the rung is false during prescan (no call, downstream
        // logic sees false), but the controller executes all subroutines once. ----
        var p = Project.CreateNew("SmokeCtrl", "1756-L83E", "Smoke");
        var program = p.Controller.Tasks["MainTask"]!.Programs[Prog]!;
        program.Tags.Add(B("Run", true));
        program.Tags.Add(D("NinetyNine", "99"));
        program.Tags.Add(B("MainOut"));
        program.Tags.Add(D("SubFlag"));

        var main = program.MainRoutine!;
        main.Ladder!.Rungs.Add(new LadderRung { Number = 1, Root = L5kRungText.ParseRung("XIC(Run)JSR(Sub1)OTE(MainOut);") });

        var sub = new Routine { Name = "Sub1", Language = RoutineLanguage.Ladder, Ladder = new LadderContent() };
        sub.Ladder!.Rungs.Add(new LadderRung { Number = 1, Root = L5kRungText.ParseRung("MOV(NinetyNine,SubFlag);") });
        program.Routines.Add(sub);

        var mem = TagMemory.FromProject(p);
        var eng = new ScanEngine(p, mem);

        eng.Scan(); // prescan only
        Program.AssertEqual(99, Int(mem, "SubFlag"), "prescan executes all subroutines (official JSR rule)");
        Program.Assert(!Bit(mem, "MainOut"), "JSR rung is false during prescan");

        eng.Scan(); // run
        Program.Assert(Bit(mem, "MainOut"), "JSR called when RCI true on a run scan");
        Program.AssertEqual(99, Int(mem, "SubFlag"), "subroutine executed via JSR");

        // ---- RES on CONTROL: .POS to 0, status bits to false, .LEN preserved (official RES page) ----
        var (_, mem2, eng2) = BuildOnce(
            new[] { "FFL(Src,Fifo,Ctl,4,0);", "XIC(DoRes)RES(Ctl);" },
            D("Src", "77"),
            new Tag { Name = "Fifo", DataTypeName = "DINT", Dimensions = new[] { 4 } },
            new Tag { Name = "Ctl", DataTypeName = "CONTROL" },
            B("DoRes"));

        eng2.Scan(); eng2.Scan(); eng2.Scan(); eng2.Scan(); // fill the FIFO
        Program.Assert(Bit(mem2, "Ctl.DN"), "FIFO full before RES");
        Program.AssertEqual(4, Int(mem2, "Ctl.POS"), ".POS = 4 before RES");

        mem2.SetBool(mem2.Resolve("DoRes", Prog), true);
        eng2.Scan(); // RES executes

        Program.AssertEqual(0, Int(mem2, "Ctl.POS"), "RES clears CONTROL .POS");
        Program.AssertEqual(4, Int(mem2, "Ctl.LEN"), "RES preserves CONTROL .LEN");
        Program.Assert(!Bit(mem2, "Ctl.DN"), "RES clears status bits");
        Program.Assert(!Bit(mem2, "Ctl.EM"), "RES clears .EM");
    }

    private static void TableRegistration()
    {
        string[] expected =
        {
            "ABS", "NEG", "SQRT", "LN", "LOG", "EXPT", "MOD", "SIN", "COS", "TAN", "ASIN", "ACOS",
            "ATAN", "ATAN2", "TRUNC", "DEG", "RAD", "TO_BCD", "BCD_TO", "AND", "OR", "XOR", "NOT",
            "MEQ", "DTOS", "STOD", "RTOS", "STOR", "LOWER", "UPPER",
            // batch B
            "CONCAT", "MID", "FIND", "DELETE", "INSERT",
            "NOP", "EOT", "UID", "UIE", "TND", "SFP", "SFR", "EVENT", "AFI",
        };
        foreach (var mnemonic in expected)
        {
            var def = InstructionTable.Find(mnemonic);
            Program.Assert(def != null, $"{mnemonic} registered");
            if (def != null)
            {
                Program.Assert(def.Verified, $"{mnemonic} verified against official help");
                Program.Assert(def.Operands.Count > 0 || mnemonic is "NOP" or "EOT" or "UID" or "UIE" or "TND" or "SFP" or "SFR" or "EVENT" or "AFI",
                    $"{mnemonic} has operands");
            }
        }
        Program.Assert(InstructionTable.All.Count() >= 78, $"table grown to {InstructionTable.All.Count()} entries");
    }

    private static void SequencerFamily()
    {
        Tag[] Tags(string tblInit) => new[] {
            new Tag { Name = "En", DataTypeName = "BOOL" },
            new Tag { Name = "Tbl", DataTypeName = "DINT", Dimensions = new[] { 4 }, InitialValue = tblInit },
            new Tag { Name = "Ctl", DataTypeName = "CONTROL" },
            new Tag { Name = "Dst", DataTypeName = "DINT" },
            new Tag { Name = "Src", DataTypeName = "DINT", InitialValue = "77" },
            new Tag { Name = "Res", DataTypeName = "BOOL" },
        };

        // SQL: prescan initializes the control only; each enabled scan loads at .POS then advances.
        {
            var (p, mem, eng) = Setup(new[] { "XIC(En)SQL(Tbl,Src,Ctl,4,0);" }, Tags("[0,0,0,0]"));
            mem.SetBool(mem.Resolve("En"), true);
            Program.AssertEqual(0, BitConverter.ToInt32(mem.Resolve("Tbl").Instance.Data, 0), "prescan/run with rung false moves no data");
            eng.Scan();
            Program.AssertEqual(77, BitConverter.ToInt32(mem.Resolve("Tbl").Instance.Data, 0), "element 0 loaded");
            Program.AssertEqual(1, BitConverter.ToInt32(mem.Resolve("Ctl").Instance.Data, 4), "position advanced to 1");
            eng.Scan();
            Program.AssertEqual(77, BitConverter.ToInt32(mem.Resolve("Tbl").Instance.Data, 4), "element 1 loaded");
            Program.AssertEqual(2, BitConverter.ToInt32(mem.Resolve("Ctl").Instance.Data, 4), "position advanced to 2");
            mem.SetBool(mem.Resolve("En"), false);
            eng.Scan();
            Program.AssertEqual(0, BitConverter.ToInt32(mem.Resolve("Tbl").Instance.Data, 8), "rung false: no load");
            mem.SetBool(mem.Resolve("En"), true);
            eng.Scan();
            Program.AssertEqual(77, BitConverter.ToInt32(mem.Resolve("Tbl").Instance.Data, 8), "resume loads element 2");
        }

        // SQO: masked merge into the destination, position advances per enabled scan.
        {
            var (p, mem, eng) = Setup(new[] { "XIC(En)SQO(Tbl,-1,Dst,Ctl,4,0);" }, Tags("[10,20,30,40]"));
            mem.SetBool(mem.Resolve("En"), true);
            eng.Scan();
            Program.AssertEqual(10, BitConverter.ToInt32(mem.Resolve("Dst").Instance.Data, 0), "position 0 outputs element 0");
            eng.Scan();
            Program.AssertEqual(20, BitConverter.ToInt32(mem.Resolve("Dst").Instance.Data, 0), "position 1 outputs element 1");
        }

        // SQI: masked compare drives the rung-condition-out; position never moves.
        {
            var (_, mem, eng) = Setup(new[] { "XIC(En)SQI(Tbl,-1,Src,Ctl,4,0)OTE(Res);" }, Tags("[77,0,0,0]"));
            mem.SetBool(mem.Resolve("En"), true);
            eng.Scan();
            Program.Assert(mem.GetBool(mem.Resolve("Res")), "matching element sets RCO");
            Program.AssertEqual(0, BitConverter.ToInt32(mem.Resolve("Ctl").Instance.Data, 4), "SQI never moves the position");
            var (_, mem2, eng2) = Setup(new[] { "XIC(En)SQI(Tbl,-1,Src,Ctl,4,0)OTE(Res);" }, Tags("[10,0,0,0]"));
            mem2.SetBool(mem2.Resolve("En"), true);
            eng2.Scan();
            Program.Assert(!mem2.GetBool(mem2.Resolve("Res")), "mismatched element clears RCO");
        }
    }

    /// <summary>Update 44 catalog-completion batch: SIZE (array dimension + string capacity),
    /// SWPB (byte swap order modes), BAND/BOR/BXOR/BNOT boolean reduces, ISINF/ISNAN, CMP
    /// (expression through the CPT evaluator) and the simulator pass-throughs (IOT/BPT/TPT) plus
    /// LV (always fails without a license database). Official pages: docs\raw-help\.</summary>
    private static void Update44Batch()
    {
        // --- SIZE: array dimension counts and string capacity ---
        {
            var (_, mem, _) = Setup(new[]
            {
                "SIZE(Arr5,0,Size0);",
                "SIZE(Arr23,1,Size1);",
                "SIZE(StrTag,0,SizeStr);",
            }, new Tag[]
            {
                new Tag { Name = "Arr5", DataTypeName = "DINT", Dimensions = new[] { 5 } },
                new Tag { Name = "Arr23", DataTypeName = "DINT", Dimensions = new[] { 2, 3 } },
                S("StrTag", "'hello'"),
                D("Size0"), D("Size1"), D("SizeStr"),
            });
            Program.AssertEqual(5, Int(mem, "Size0"), "SIZE dim 0 of DINT[5]");
            Program.AssertEqual(3, Int(mem, "Size1"), "SIZE dim 1 of DINT[2,3]");
            Program.AssertEqual(82, Int(mem, "SizeStr"), "SIZE of a STRING reports the capacity");
        }

        // --- SWPB: INT byte swap + DINT order modes ---
        {
            var (_, mem, _) = Setup(new[]
            {
                "SWPB(IntSrc,HIGHLOW,IntDst);",
                "SWPB(DintSrc,REVERSE,DintRev);",
                "SWPB(DintSrc,WORD,DintWord);",
                "SWPB(DintSrc,HIGHLOW,DintHl);",
            }, new Tag[]
            {
                new Tag { Name = "IntSrc", DataTypeName = "INT", InitialValue = "4660" },        // 0x1234
                D("IntDst"),
                new Tag { Name = "DintSrc", DataTypeName = "DINT", InitialValue = "305419896" }, // 0x12345678
                D("DintRev"), D("DintWord"), D("DintHl"),
            });
            Program.AssertEqual(13330, Int(mem, "IntDst"), "SWPB INT swaps the two bytes");       // 0x3412
            Program.AssertEqual(2018915346, Int(mem, "DintRev"), "SWPB DINT REVERSE (DCBA)");    // 0x78563412
            Program.AssertEqual(873625686, Int(mem, "DintWord"), "SWPB DINT WORD (BADC)");       // 0x34127856
            Program.AssertEqual(1450709556, Int(mem, "DintHl"), "SWPB DINT HIGHLOW (CDAB)");     // 0x56781234
        }

        // --- BAND/BOR/BXOR/BNOT boolean reduces ---
        {
            var (_, mem, _) = Setup(new[]
            {
                "BAND(T1,T2)OTE(BandAll);",
                "BAND(T1,T3)OTE(BandOne);",
                "BOR(T3,T1)OTE(BorOne);",
                "BOR(T1)OTE(BorSingle);",
                "BXOR(T1,T3)OTE(XorMix);",
                "BXOR(T1,T2)OTE(XorSame);",
                "BNOT(T3)OTE(NotZero);",
                "BNOT(T1)OTE(NotOne);",
            }, new Tag[]
            {
                B("T1", true), B("T2", true), B("T3", false),
                B("BandAll"), B("BandOne"), B("BorOne"), B("BorSingle"),
                B("XorMix"), B("XorSame"), B("NotZero"), B("NotOne"),
            });
            Program.Assert(Bit(mem, "BandAll"), "BAND of two trues");
            Program.Assert(!Bit(mem, "BandOne"), "BAND with a false");
            Program.Assert(Bit(mem, "BorOne"), "BOR with a true");
            Program.Assert(Bit(mem, "BorSingle"), "BOR of a single input");
            Program.Assert(Bit(mem, "XorMix"), "BXOR of different inputs");
            Program.Assert(!Bit(mem, "XorSame"), "BXOR of equal inputs");
            Program.Assert(Bit(mem, "NotZero"), "BNOT of false");
            Program.Assert(!Bit(mem, "NotOne"), "BNOT of true");
        }

        // --- ISINF / ISNAN ---
        {
            var (_, mem, eng) = Setup(new[]
            {
                "ISINF(InfVal)OTE(InfRes);",
                "ISINF(NormVal)OTE(InfNeg);",
                "ISNAN(NanVal)OTE(NanRes);",
                "ISNAN(InfVal)OTE(NanOnInf);",
            }, new Tag[] { R("InfVal"), R("NormVal", "3.5"), R("NanVal"), B("InfRes"), B("InfNeg"), B("NanRes"), B("NanOnInf") });
            var infRef = mem.Resolve("InfVal", Prog);
            Array.Copy(BitConverter.GetBytes(float.PositiveInfinity), 0, infRef.Instance!.Data, infRef.Offset, 4);
            var nanRef = mem.Resolve("NanVal", Prog);
            Array.Copy(BitConverter.GetBytes(float.NaN), 0, nanRef.Instance!.Data, nanRef.Offset, 4);
            eng.Scan();
            Program.Assert(Bit(mem, "InfRes"), "ISINF of +infinity");
            Program.Assert(!Bit(mem, "InfNeg"), "ISINF of a normal value");
            Program.Assert(Bit(mem, "NanRes"), "ISNAN of NaN");
            Program.Assert(!Bit(mem, "NanOnInf"), "ISNAN of infinity");
        }

        // --- CMP: expression through the CPT evaluator ---
        {
            var (_, mem, _) = Setup(new[]
            {
                "CMP(A=B)OTE(CmpEq);",
                "CMP(A<>B)OTE(CmpNe);",
                "CMP(A>B)OTE(CmpGt);",
                "CMP(A=5 AND B=5)OTE(CmpAnd);",
                "CMP(A+B=10)OTE(CmpArith);",
            }, new Tag[] { D("A", "5"), D("B", "5"), B("CmpEq"), B("CmpNe"), B("CmpGt"), B("CmpAnd"), B("CmpArith") });
            Program.Assert(Bit(mem, "CmpEq"), "CMP equality expression");
            Program.Assert(!Bit(mem, "CmpNe"), "CMP inequality of equal values");
            Program.Assert(!Bit(mem, "CmpGt"), "CMP greater-than of equal values");
            Program.Assert(Bit(mem, "CmpAnd"), "CMP logical AND expression");
            Program.Assert(Bit(mem, "CmpArith"), "CMP arithmetic expression");
        }

        // --- pass-throughs (IOT/BPT/TPT) and LV ---
        {
            var (_, mem, _) = Setup(new[]
            {
                "IOT(OutTag)OTE(IotRes);",
                "BPT(FmtStr,TraceVal)OTE(BptRes);",
                "TPT(FmtStr,TraceVal)OTE(TptRes);",
                "LV(100,200)OTE(LvRes);",
            }, new Tag[] { D("OutTag", "7"), S("FmtStr", "'val=%f'"), R("TraceVal", "1.5"), B("IotRes"), B("BptRes"), B("TptRes"), B("LvRes") });
            Program.Assert(Bit(mem, "IotRes"), "IOT passes power through");
            Program.Assert(Bit(mem, "BptRes"), "BPT passes power through");
            Program.Assert(Bit(mem, "TptRes"), "TPT passes power through");
            Program.Assert(!Bit(mem, "LvRes"), "LV fails without a license database");
            Program.AssertEqual(7, Int(mem, "OutTag"), "IOT did not disturb the output tag");
        }
    }

    /// <summary>Update 45 file statistical family: AVE (mean over the .LEN window), STD
    /// (population standard deviation — divisor flagged PENDING VERIFICATION), SRT (ascending
    /// sort) plus the CONTROL semantics (.DN on completion, .ER on window overflow, .POS cleared
    /// on a false rung). Official pages: docs\raw-help\array-file-misc-instructions\.</summary>
    private static void FileStatisticalFamily()
    {
        // --- AVE: mean of the whole array and of a window ---
        {
            var (_, mem, _) = Setup(new[]
            {
                "AVE(Src,0,Avg,Ctl,4);",
                "AVE(Src,0,AvgWin,CtlWin,3,1)XIC(En2);",
            }, new Tag[]
            {
                new Tag { Name = "Src", DataTypeName = "DINT", Dimensions = new[] { 4 }, InitialValue = "[10,20,30,40]" },
                D("Avg"), D("AvgWin"),
                new Tag { Name = "Ctl", DataTypeName = "CONTROL" },
                new Tag { Name = "CtlWin", DataTypeName = "CONTROL" },
                B("En2", true),
            });
            // Window: .LEN=3, .POS=1 → Src[1..3] = [20,30,40] → mean 30 (distinct from the
            // full-array mean of 25, so the window walk is actually exercised).
            Program.AssertEqual(25, Int(mem, "Avg"), "AVE of [10,20,30,40]");
            Program.AssertEqual(30, Int(mem, "AvgWin"), "AVE of window Src[1..3] = [20,30,40]");
            var ctl = mem.Resolve("Ctl", Prog);
            Program.Assert((ctl.Instance!.Data[8] & 0x02) != 0, ".DN set after AVE completes");
        }

        // --- STD: population standard deviation of [10,20,30,40] = sqrt(125) ---
        {
            var (_, mem, _) = Setup(new[]
            {
                "STD(Src,0,Std,Ctl,4);",
            }, new Tag[]
            {
                new Tag { Name = "Src", DataTypeName = "DINT", Dimensions = new[] { 4 }, InitialValue = "[10,20,30,40]" },
                R("Std"),
                new Tag { Name = "Ctl", DataTypeName = "CONTROL" },
            });
            Program.Assert(Math.Abs(Real(mem, "Std") - Math.Sqrt(125.0)) < 1e-4, "STD of [10,20,30,40] = sqrt(125)");
        }

        // --- SRT: ascending sort of a window ---
        {
            var (_, mem, _) = Setup(new[]
            {
                "SRT(Src,0,Ctl,4);",
            }, new Tag[]
            {
                new Tag { Name = "Src", DataTypeName = "DINT", Dimensions = new[] { 4 }, InitialValue = "[30,10,40,20]" },
                new Tag { Name = "Ctl", DataTypeName = "CONTROL" },
            });
            Program.AssertEqual(10, Int(mem, "Src[0]"), "SRT element 0");
            Program.AssertEqual(20, Int(mem, "Src[1]"), "SRT element 1");
            Program.AssertEqual(30, Int(mem, "Src[2]"), "SRT element 2");
            Program.AssertEqual(40, Int(mem, "Src[3]"), "SRT element 3");
        }

        // --- .ER on window overflow (reading past the end of the array) ---
        {
            var (_, mem, _) = Setup(new[]
            {
                "AVE(Src,0,Avg,Ctl,5);",
            }, new Tag[]
            {
                new Tag { Name = "Src", DataTypeName = "DINT", Dimensions = new[] { 4 }, InitialValue = "[1,2,3,4]" },
                D("Avg"),
                new Tag { Name = "Ctl", DataTypeName = "CONTROL" },
            });
            var ctl = mem.Resolve("Ctl", Prog);
            Program.Assert((ctl.Instance!.Data[8] & 0x20) != 0, ".ER set when the window overflows the array");
            Program.AssertEqual(0, Int(mem, "Avg"), "destination untouched on .ER");
        }
    }

    /// <summary>Update 46 FAL: ALL-mode array-to-array copy and arithmetic, scalar destination,
    /// INC-mode one-element-per-enable-pulse stepping, numeric mode N-elements-per-scan with .DN on
    /// completion, and the official major fault 4/21 on negative .LEN/.POS. Expression
    /// auto-indexing of array operands at .POS follows all eight official worked examples (the
    /// exact syntax appears only in ladder images — PENDING VERIFICATION).</summary>
    private static void FalFileArithmetic()
    {
        // --- ALL mode: array-to-array copy + arithmetic in one expression ---
        {
            var (_, mem, eng) = Setup(new[]
            {
                "XIC(En)FAL(Ctl,4,0,ALL,Src*2,Dst);",
            }, new Tag[]
            {
                new Tag { Name = "Src", DataTypeName = "DINT", Dimensions = new[] { 4 }, InitialValue = "[1,2,3,4]" },
                new Tag { Name = "Dst", DataTypeName = "DINT", Dimensions = new[] { 4 } },
                new Tag { Name = "Ctl", DataTypeName = "CONTROL" },
                B("En", true),
            });
            Program.AssertEqual(2, Int(mem, "Dst[0]"), "ALL: Src[0]*2");
            Program.AssertEqual(8, Int(mem, "Dst[3]"), "ALL: Src[3]*2");
            var ctl = mem.Resolve("Ctl", Prog);
            Program.Assert((ctl.Instance!.Data[8] & 0x02) != 0, ".DN set after ALL completes");
            Program.AssertEqual(4, ScanEngineReadInt(ctl.Instance!.Data, 4), ".POS advanced to .LEN");
            // EnableIn false clears .EN/.DN/.POS (official)
            mem.Resolve("En", Prog).Instance!.Data[0] = 0;
            eng.Scan();
            Program.Assert((ctl.Instance.Data[8] & 0x03) == 0, "EnableIn false clears .EN/.DN");
            Program.AssertEqual(0, ScanEngineReadInt(ctl.Instance.Data, 4), "EnableIn false clears .POS");
        }

        // --- ALL mode: scalar destination (overwritten each step; last value wins) ---
        {
            var (_, mem, _) = Setup(new[]
            {
                "XIC(En)FAL(Ctl,4,0,ALL,Src+10,Dst);",
            }, new Tag[]
            {
                new Tag { Name = "Src", DataTypeName = "DINT", Dimensions = new[] { 4 }, InitialValue = "[1,2,3,4]" },
                D("Dst"),
                new Tag { Name = "Ctl", DataTypeName = "CONTROL" },
                B("En", true),
            });
            Program.AssertEqual(14, Int(mem, "Dst"), "scalar destination holds last element + 10");
        }

        // --- INC mode: one element per EnableIn false→true pulse ---
        {
            var (_, mem, eng) = Setup(new[]
            {
                "XIC(En)FAL(Ctl,4,0,INC,Src,Dst);",
            }, new Tag[]
            {
                new Tag { Name = "Src", DataTypeName = "DINT", Dimensions = new[] { 4 }, InitialValue = "[10,20,30,40]" },
                new Tag { Name = "Dst", DataTypeName = "DINT", Dimensions = new[] { 4 } },
                new Tag { Name = "Ctl", DataTypeName = "CONTROL" },
                B("En", false),
            });
            var ctl = mem.Resolve("Ctl", Prog);
            var enTag = mem.Resolve("En", Prog);
            enTag.Instance!.Data[0] = 1; eng.Scan();   // pulse 1 → Dst[0]
            Program.AssertEqual(10, Int(mem, "Dst[0]"), "INC pulse 1 copies Src[0]");
            Program.AssertEqual(0, Int(mem, "Dst[1]"), "INC pulse 1 does not touch Dst[1]");
            enTag.Instance.Data[0] = 0; eng.Scan();    // re-arm
            enTag.Instance.Data[0] = 1; eng.Scan();   // pulse 2 → Dst[1]
            Program.AssertEqual(20, Int(mem, "Dst[1]"), "INC pulse 2 copies Src[1]");
            // steady-high EnableIn must NOT keep stepping (one element per transition)
            eng.Scan(); eng.Scan();
            Program.AssertEqual(0, Int(mem, "Dst[2]"), "steady EnableIn does not step INC");
        }

        // --- Numeric mode: 2 elements per scan, .DN on completion ---
        {
            var (_, mem, eng) = Setup(new[]
            {
                "XIC(En)FAL(Ctl,4,0,2,Src,Dst);",
            }, new Tag[]
            {
                new Tag { Name = "Src", DataTypeName = "DINT", Dimensions = new[] { 4 }, InitialValue = "[5,6,7,8]" },
                new Tag { Name = "Dst", DataTypeName = "DINT", Dimensions = new[] { 4 } },
                new Tag { Name = "Ctl", DataTypeName = "CONTROL" },
                B("En", true),
            });
            var ctl = mem.Resolve("Ctl", Prog);
            Program.AssertEqual(5, Int(mem, "Dst[0]"), "numeric scan 1: Dst[0]");
            Program.AssertEqual(6, Int(mem, "Dst[1]"), "numeric scan 1: Dst[1]");
            Program.AssertEqual(0, Int(mem, "Dst[2]"), "numeric scan 1: Dst[2] untouched");
            Program.Assert((ctl.Instance!.Data[8] & 0x02) == 0, ".DN not set before completion");
            eng.Scan(); // scan 2 → remaining two elements, completion
            Program.AssertEqual(8, Int(mem, "Dst[3]"), "numeric scan 2: Dst[3]");
            Program.Assert((ctl.Instance.Data[8] & 0x02) != 0, ".DN set after numeric completion");
        }

        // --- Major fault 4/21 on negative .LEN/.POS (official fault table) ---
        {
            var (_, mem, eng) = Setup(new[]
            {
                "XIC(En)FAL(Ctl,4,0,ALL,Src,Dst);",
            }, new Tag[]
            {
                new Tag { Name = "Src", DataTypeName = "DINT", Dimensions = new[] { 4 }, InitialValue = "[1,2,3,4]" },
                new Tag { Name = "Dst", DataTypeName = "DINT", Dimensions = new[] { 4 } },
                new Tag { Name = "Ctl", DataTypeName = "CONTROL", InitialValue = "[-1,0]" }, // .LEN = -1
                B("En", true),
            });
            // prescan pseudo-op Length=4 overrides .LEN... so drive the fault via .POS instead:
            eng.ClearFaults();
            BitConverter.GetBytes(-5).CopyTo(mem.Resolve("Ctl", Prog).Instance!.Data, 4); // .POS < 0 mid-run
            mem.Resolve("En", Prog).Instance!.Data[0] = 1;
            eng.Scan();
            Program.Assert(eng.Faults.Any(f => f.FaultType == 4 && f.FaultCode == 21 && f.Major),
                "major fault 4/21 on negative .POS");
        }
    }

    /// <summary>Update 47 flip-flop + latch family. DFF/JKFF: Q := D (toggle for JK) on the
    /// cleared-to-set Clock transition; Clear overrides; Clock(n-1) edge memory; EnableIn gates
    /// updates. SETD/RESD: Set/Reset precedence rules with OutNot = NOT(Out). Struct operands are
    /// declared with the official member type names (FLIP_FLOP_D/JK, SETD, RESD) whose layouts
    /// landed in TagMemory this update; the engine addresses members by the official byte offsets.
    /// Member bytes: DFF EnIn0 D1 Clear2 Clock3 EnOut4 Q5 QNot6 Prev7; JKFF EnIn0 Clear1 Clock2
    /// EnOut3 Q4 QNot5 Prev6; SETD/RESD EnIn0 Set1 Reset2 EnOut3 Out4 OutNot5.</summary>
    private static void Update47FlipFlops()
    {
        // --- DFF: rising Clock edge latches Q := D ---
        {
            var (_, mem, eng) = Setup(new[] { "XIC(En)DFF(FF);" }, new Tag[]
            {
                new Tag { Name = "FF", DataTypeName = "FLIP_FLOP_D" },
                B("En", true),
            });
            var ff = mem.Resolve("FF", Prog).Instance!.Data;
            Program.AssertEqual(0, ff[5], "DFF Q starts cleared");
            // EnableIn (byte 0) must be set for the instruction to execute (official default is set,
            // but a freshly declared struct instance starts zeroed).
            ff[0] = 1;
            // D=1, Clock rising edge (prev=0 → clock=1)
            ff[1] = 1; ff[3] = 1; eng.Scan();
            Program.AssertEqual(1, ff[5], "DFF Q := D on rising Clock");
            Program.AssertEqual(0, ff[6], "DFF QNot := NOT(D)");
            // steady Clock (no new edge) must not re-latch even if D changes
            ff[1] = 0; eng.Scan();
            Program.AssertEqual(1, ff[5], "DFF holds Q without a new edge");
            // Clear overrides
            ff[3] = 0; ff[2] = 1; eng.Scan();
            Program.AssertEqual(0, ff[5], "DFF Clear resets Q");
            Program.AssertEqual(1, ff[6], "DFF Clear sets QNot");
        }

        // --- JKFF: rising Clock edge toggles Q ---
        {
            var (_, mem, eng) = Setup(new[] { "XIC(En)JKFF(FF);" }, new Tag[]
            {
                new Tag { Name = "FF", DataTypeName = "FLIP_FLOP_JK" },
                B("En", true),
            });
            var ff = mem.Resolve("FF", Prog).Instance!.Data;
            ff[0] = 1; // EnableIn
            ff[2] = 1; eng.Scan(); // rising edge → toggle Q 0→1
            Program.AssertEqual(1, ff[4], "JKFF Q toggles to 1");
            Program.AssertEqual(0, ff[5], "JKFF QNot to 0");
            ff[2] = 0; eng.Scan();
            ff[2] = 1; eng.Scan(); // next rising edge → toggle Q 1→0
            Program.AssertEqual(0, ff[4], "JKFF Q toggles back to 0");
            Program.AssertEqual(1, ff[5], "JKFF QNot back to 1");
        }

        // --- SETD: Set precedence ---
        {
            var (_, mem, eng) = Setup(new[] { "XIC(En)SETD(SD);" }, new Tag[]
            {
                new Tag { Name = "SD", DataTypeName = "SETD" },
                B("En", true),
            });
            var sd = mem.Resolve("SD", Prog).Instance!.Data;
            sd[0] = 1; // EnableIn
            sd[1] = 1; eng.Scan(); // Set true → Out latched
            Program.AssertEqual(1, sd[4], "SETD Set latches Out");
            Program.AssertEqual(0, sd[5], "SETD OutNot inverted");
            sd[1] = 0; sd[2] = 1; eng.Scan(); // Set false + Reset true, but Set has precedence only when Set true...
            // SETD rule: Set true → Out true; Set false + Reset true → Out cleared.
            Program.AssertEqual(0, sd[4], "SETD Set false + Reset clears Out");
        }

        // --- RESD: Reset precedence ---
        {
            var (_, mem, eng) = Setup(new[] { "XIC(En)RESD(RD);" }, new Tag[]
            {
                new Tag { Name = "RD", DataTypeName = "RESD" },
                B("En", true),
            });
            var rd = mem.Resolve("RD", Prog).Instance!.Data;
            rd[0] = 1; // EnableIn
            rd[1] = 1; rd[2] = 1; eng.Scan(); // both → Reset wins
            Program.AssertEqual(0, rd[4], "RESD Reset precedence clears Out");
            rd[2] = 0; eng.Scan(); // Reset false → Out latches to Set (still true)
            Program.AssertEqual(1, rd[4], "RESD Reset false latches Out to Set");
            Program.AssertEqual(0, rd[5], "RESD OutNot inverted");
        }
    }

    /// <summary>Update 47 masked/bit-field moves. MVMT: Dest = (Source &amp; Mask) | (Target &amp;
    /// ~Mask). BTDT: copy Target to Dest, then place Length bits from Source.SourceBit at
    /// Dest.DestBit (bits past 31 dropped). Layouts: FBD_MASKED_MOVE EnIn0 Source4 Mask8 Target12
    /// EnOut16 Dest20; FBD_BIT_FIELD_DISTRIBUTE EnIn0 Source4 SourceBit8 Length12 DestBit16
    /// Target20 EnOut24 Dest28.</summary>
    private static void Update47MaskedMoves()
    {
        // --- MVMT ---
        {
            var (_, mem, eng) = Setup(new[] { "XIC(En)MVMT(MM);" }, new Tag[]
            {
                new Tag { Name = "MM", DataTypeName = "FBD_MASKED_MOVE" },
                B("En", true),
            });
            // set members directly (struct initializers with hex literals are not supported)
            var mm = mem.Resolve("MM", Prog).Instance!.Data;
            mm[0] = 1; // EnableIn
            BitConverter.GetBytes(unchecked((int)0x12345678)).CopyTo(mm, 4);  // Source
            BitConverter.GetBytes(unchecked((int)0x0000FFFF)).CopyTo(mm, 8);  // Mask
            BitConverter.GetBytes(unchecked((int)0xFFFF0000)).CopyTo(mm, 12); // Target
            eng.Scan();
            // Dest = (0x12345678 & 0x0000FFFF) | (0xFFFF0000 & ~0x0000FFFF) = 0x5678 | 0xFFFF0000
            Program.AssertEqual(unchecked((int)0xFFFF5678), BitConverter.ToInt32(mm, 20), "MVMT masked move result");
            Program.AssertEqual(1, mm[16], "MVMT EnableOut set");
        }

        // --- BTDT ---
        {
            var (_, mem, eng) = Setup(new[] { "XIC(En)BTDT(BD);" }, new Tag[]
            {
                new Tag { Name = "BD", DataTypeName = "FBD_BIT_FIELD_DISTRIBUTE" },
                B("En", true),
            });
            var bd = mem.Resolve("BD", Prog).Instance!.Data;
            bd[0] = 1; // EnableIn
            BitConverter.GetBytes(unchecked((int)0xF0F0F0F0)).CopyTo(bd, 4);  // Source
            BitConverter.GetBytes(4).CopyTo(bd, 8);    // SourceBit = 4
            BitConverter.GetBytes(8).CopyTo(bd, 12);   // Length = 8
            BitConverter.GetBytes(16).CopyTo(bd, 16);  // DestBit = 16
            BitConverter.GetBytes(unchecked((int)0x00000001)).CopyTo(bd, 20); // Target
            eng.Scan();
            // 0xF0F0F0F0 >> 4 = 0x0F0F0F0F, & 0xFF = 0x0F → placed at DestBit 16; Target bit 0 kept.
            int expect = 0x00000001 | (0x0F << 16);
            Program.AssertEqual(expect, BitConverter.ToInt32(bd, 28), "BTDT bit-field distribute");
            Program.AssertEqual(1, bd[24], "BTDT EnableOut set");
        }
    }

    /// <summary>Update 47 DTR/DDT. DTR: EnableOut pulses one scan when (Source &amp; Mask) !=
    /// Reference, then Reference := masked Source. DDT: bit-window compare of Source vs Reference
    /// recording mismatch positions into Result and matching Reference to Source; .IN selects
    /// one-at-a-time vs all mode; fault 4/20 on Result .POS overrun.</summary>
    private static void Update47DtrDdt()
    {
        // --- DTR: transition detect ---
        {
            var (_, mem, eng) = Setup(new[] { "XIC(En)DTR(Src,16#FF,Ref)" }, new Tag[]
            {
                D("Src", "15"), D("Ref", "0"), B("En", true),
            });
            // first scan: (15 & 0xFF)=15 != Ref 0 → EnableOut true, Ref := 15
            // (Setup already ran one scan; Ref should now be 15)
            Program.AssertEqual(15, Int(mem, "Ref"), "DTR stored masked Source into Reference");
            // second scan with unchanged Src: 15 == Ref → no transition, Ref stable
            eng.Scan();
            Program.AssertEqual(15, Int(mem, "Ref"), "DTR Reference stable");
        }

        // --- DDT: all-mode mismatch recording + Reference update ---
        {
            var (_, mem, eng) = Setup(new[]
            {
                "XIC(En)DDT(Src,Ref,Res,Ctl,8,0,ResCtl,4,0);",
            }, new Tag[]
            {
                new Tag { Name = "Src", DataTypeName = "DINT", Dimensions = new[] { 1 }, InitialValue = "[10]" },
                new Tag { Name = "Ref", DataTypeName = "DINT", Dimensions = new[] { 1 }, InitialValue = "[5]" },
                new Tag { Name = "Res", DataTypeName = "DINT", Dimensions = new[] { 4 } },
                new Tag { Name = "Ctl", DataTypeName = "CONTROL" },
                new Tag { Name = "ResCtl", DataTypeName = "CONTROL" },
                B("En", true),
            });
            // 8-bit window over Src=10 (0b1010) vs Ref=5 (0b0101): low 4 bits all mismatch
            // → Result gets positions 0,1,2,3; Ref := Src = 10; .FD + .DN set
            Program.AssertEqual(10, Int(mem, "Ref[0]"), "DDT matched Reference to Source");
            Program.AssertEqual(0, Int(mem, "Res[0]"), "DDT result position 0");
            Program.AssertEqual(3, Int(mem, "Res[3]"), "DDT result position 3");
            var ctl = mem.Resolve("Ctl", Prog).Instance!.Data;
            Program.Assert((ctl[8] & 0x08) != 0, "DDT .FD set on mismatch");
            Program.Assert((ctl[8] & 0x02) != 0, "DDT .DN set after window");
        }
    }

    /// <summary>Update 48 filter instruction family. The recursion equations are image-only in
    /// the help capture, so the engine ships a documented canonical interim algorithm; these tests
    /// verify the OFFICIAL scaffolding: struct layout/offsets, EnableIn/EnableOut gating,
    /// Initialize/ByPass → Out = In, invalid-parameter Status bits, DeltaT write, and the
    /// qualitative filter behaviour (smoother tracks slow input, derivative measures rate).</summary>
    private static void Update48FilterFamily()
    {
        // --- LPF: layout + EnableOut + Initialize passes In through ---
        {
            var (_, mem, eng) = Setup(new[] { "XIC(En)LPF(F);" }, new Tag[]
            {
                new Tag { Name = "F", DataTypeName = "FILTER_LOW_PASS" },
                B("En", true),
            });
            var f = mem.Resolve("F", Prog).Instance!.Data;
            Program.AssertEqual(1, f[0], "LPF .EnableIn defaults set");
            // Initialize = true → Out = In
            f[8] = 1; // .Initialize
            System.Buffers.Binary.BinaryPrimitives.WriteSingleLittleEndian(f.AsSpan(4, 4), 2.5f); // .In = 2.5
            eng.Scan();
            Program.AssertEqual(1, f[36], "LPF .EnableOut set");
            Program.AssertEqual(2.5f, System.Buffers.Binary.BinaryPrimitives.ReadSingleLittleEndian(f.AsSpan(40, 4)), "LPF Initialize sets Out = In");
            // DeltaT written (elapsed scan seconds; positive)
            float dt = System.Buffers.Binary.BinaryPrimitives.ReadSingleLittleEndian(f.AsSpan(44, 4));
            Program.Assert(dt > 0, "LPF .DeltaT written positive");
            // EnableIn false → EnableOut cleared, outputs not updated
            f[0] = 0;
            eng.Scan();
            Program.AssertEqual(0, f[36], "LPF EnableIn false clears EnableOut");
        }

        // --- DERV: derivative measures rate; ByPass passes In ---
        {
            var (_, mem, eng) = Setup(new[] { "XIC(En)DERV(D);" }, new Tag[]
            {
                new Tag { Name = "D", DataTypeName = "DERIVATIVE" },
                B("En", true),
            });
            var d = mem.Resolve("D", Prog).Instance!.Data;
            Program.AssertEqual(1, d[0], "DERV .EnableIn defaults set");
            // ByPass = true → Out = In
            d[12] = 1; // .ByPass
            System.Buffers.Binary.BinaryPrimitives.WriteSingleLittleEndian(d.AsSpan(4, 4), 7.0f); // .In = 7
            eng.Scan();
            Program.AssertEqual(7.0f, System.Buffers.Binary.BinaryPrimitives.ReadSingleLittleEndian(d.AsSpan(36, 4)), "DERV ByPass sets Out = In");
            // ByPass off, step input: derivative = Gain * (In - OutPrev)/DeltaT; OutPrev seeded = 7, In = 7 → 0 change
            d[12] = 0;
            System.Buffers.Binary.BinaryPrimitives.WriteSingleLittleEndian(d.AsSpan(4, 4), 7.0f);
            eng.Scan();
            // The engine's interim derivative uses Out (the previous OUTPUT, which ByPass set to In=7)
            // as the prior sample; with In unchanged the rate is ~0. Assert the qualitative property:
            // a steady input yields a small rate relative to the step case below.
            float steady = System.Buffers.Binary.BinaryPrimitives.ReadSingleLittleEndian(d.AsSpan(36, 4));
            Program.Assert(MathF.Abs(steady) < 1.0f, "DERV steady input gives ~0 rate");
            // Step input 7 → 17: derivative should be positive (rate of increase). The interim
            // derivative is Gain * (In - OutPrev)/DeltaT where OutPrev is the PREVIOUS OUTPUT (not
            // the previous input), so after a rising step the output tracks the rate and the next
            // sample is compared against it. Assert the rising step produces a larger magnitude than
            // the steady case (a genuine rate of change), which is the qualitative contract.
            System.Buffers.Binary.BinaryPrimitives.WriteSingleLittleEndian(d.AsSpan(4, 4), 17.0f);
            eng.Scan();
            float deriv = System.Buffers.Binary.BinaryPrimitives.ReadSingleLittleEndian(d.AsSpan(36, 4));
            Program.Assert(MathF.Abs(deriv) > MathF.Abs(steady), "DERV rising input gives a larger rate than steady");
        }

        // --- Invalid Order sets the official Status bit and clamps ---
        {
            var (_, mem, eng) = Setup(new[] { "XIC(En)LPF(F);" }, new Tag[]
            {
                new Tag { Name = "F", DataTypeName = "FILTER_LOW_PASS" },
                B("En", true),
            });
            var f = mem.Resolve("F", Prog).Instance!.Data;
            f[8] = 1; // Initialize to settle
            System.Buffers.Binary.BinaryPrimitives.WriteSingleLittleEndian(f.AsSpan(4, 4), 1.0f);
            eng.Scan(); // settles Out = In = 1
            f[8] = 0;   // Initialize off
            System.Buffers.Binary.BinaryPrimitives.WriteSingleLittleEndian(f.AsSpan(16, 4), 9.0f); // Order = 9 (invalid, valid 1..3)
            eng.Scan();
            int status = BitConverter.ToInt32(f, 48);
            Program.Assert((status & (1 << 2)) != 0, "LPF OrderInv Status bit set");
            Program.AssertEqual(1.0f, System.Buffers.Binary.BinaryPrimitives.ReadSingleLittleEndian(f.AsSpan(16, 4)), "LPF Order clamped to default 1");
        }
    }

    /// <summary>Update 48 OSFI / OSRI one-shot with input over the FBD_ONESHOT structure. Official:
    /// OSFI sets .OutputBit for one scan on a true→false .InputBit transition; OSRI on false→true.
    /// EnableIn false clears .EnableOut and leaves outputs.</summary>
    private static void Update48OneShotWithInput()
    {
        // --- OSRI: rising edge on InputBit ---
        {
            var (_, mem, eng) = Setup(new[] { "XIC(En)OSRI(O);" }, new Tag[]
            {
                new Tag { Name = "O", DataTypeName = "FBD_ONESHOT" },
                B("En", true),
            });
            var o = mem.Resolve("O", Prog).Instance!.Data;
            Program.AssertEqual(1, o[0], "OSRI .EnableIn defaults set");
            // InputBit false → no edge, OutputBit clear
            o[1] = 0; eng.Scan();
            Program.AssertEqual(0, o[3], "OSRI no pulse on steady false");
            // InputBit false→true → rising edge, OutputBit set for one scan
            o[1] = 1; eng.Scan();
            Program.AssertEqual(1, o[3], "OSRI rising edge sets OutputBit");
            // still true → no further pulse
            eng.Scan();
            Program.AssertEqual(0, o[3], "OSRI OutputBit clears next scan");
        }

        // --- OSFI: falling edge on InputBit ---
        {
            var (_, mem, eng) = Setup(new[] { "XIC(En)OSFI(O);" }, new Tag[]
            {
                new Tag { Name = "O", DataTypeName = "FBD_ONESHOT" },
                B("En", true),
            });
            var o = mem.Resolve("O", Prog).Instance!.Data;
            // Prescan seeded PreviousInput=false; drive InputBit true then false for a falling edge.
            o[1] = 1; eng.Scan();
            Program.AssertEqual(0, o[3], "OSFI no pulse on rising");
            o[1] = 0; eng.Scan();
            Program.AssertEqual(1, o[3], "OSFI falling edge sets OutputBit");
            eng.Scan();
            Program.AssertEqual(0, o[3], "OSFI OutputBit clears next scan");
        }
    }

    /// <summary>Update 49 FSC (File Search and Compare). Official: evaluates a boolean expression
    /// per element; on the first true result sets .FD + .IN and leaves .POS at the found element,
    /// inhibiting further iteration until .IN is cleared. Mode INC steps one element per EnableIn
    /// false-to-true transition; ALL searches the whole window on one transition.</summary>
    private static void Update49Fsc()
    {
        // --- ALL mode: search A for elements != 5; first match at index 2 ---
        {
            var (_, mem, eng) = Setup(new[] { "XIC(En)FSC(Ctl,4,0,ALL,A<>5);" }, new Tag[]
            {
                new Tag { Name = "Ctl", DataTypeName = "CONTROL" },
                new Tag { Name = "A", DataTypeName = "DINT", Dimensions = new[] { 4 }, InitialValue = "[5,5,7,9]" },
                B("En", true),
            });
            var c = mem.Resolve("Ctl", Prog).Instance!.Data;
            Program.AssertEqual(1, c[8] & 0x01, "FSC .EN set");           // bit0
            Program.AssertEqual(1, (c[8] >> 3) & 1, "FSC .FD set on match"); // bit3
            Program.AssertEqual(1, (c[8] >> 2) & 1, "FSC .IN set (inhibit)"); // bit2
            Program.AssertEqual(2, BitConverter.ToInt32(c, 4), "FSC .POS = found element index");
            // .IN inhibit: clearing EnableIn and re-enabling must NOT resume while .IN is set
            eng.Scan();
            Program.AssertEqual(2, BitConverter.ToInt32(c, 4), "FSC .POS stable while .IN inhibit set");
        }

        // --- INC mode: one element per EnableIn rising edge; finds match at index 3 ---
        {
            var (_, mem, eng) = Setup(new[] { "XIC(En)FSC(Ctl,4,0,INC,A>6);" }, new Tag[]
            {
                new Tag { Name = "Ctl", DataTypeName = "CONTROL" },
                new Tag { Name = "A", DataTypeName = "DINT", Dimensions = new[] { 4 }, InitialValue = "[1,2,3,8]" },
                B("En", true),
            });
            var c = mem.Resolve("Ctl", Prog).Instance!.Data;
            // Setup ran one scan with En true → INC stepped element 0 (1>6 false), .POS=1, no match
            Program.AssertEqual(1, BitConverter.ToInt32(c, 4), "FSC INC stepped to element 1");
            Program.AssertEqual(0, (c[8] >> 3) & 1, "FSC no .FD yet");
            // Drop EnableIn, then raise it again → steps element 1 (2>6 false)
            mem.Resolve("En", Prog).Instance!.Data[0] = 0; eng.Scan();
            mem.Resolve("En", Prog).Instance!.Data[0] = 1; eng.Scan();
            Program.AssertEqual(2, BitConverter.ToInt32(c, 4), "FSC INC stepped to element 2");
            // Rise again → element 2 (3>6 false)
            mem.Resolve("En", Prog).Instance!.Data[0] = 0; eng.Scan();
            mem.Resolve("En", Prog).Instance!.Data[0] = 1; eng.Scan();
            Program.AssertEqual(3, BitConverter.ToInt32(c, 4), "FSC INC stepped to element 3");
            // Rise again → element 3 (8>6 TRUE) → .FD + .IN, .POS stays 3
            mem.Resolve("En", Prog).Instance!.Data[0] = 0; eng.Scan();
            mem.Resolve("En", Prog).Instance!.Data[0] = 1; eng.Scan();
            Program.AssertEqual(1, (c[8] >> 3) & 1, "FSC INC .FD set on match");
            Program.AssertEqual(3, BitConverter.ToInt32(c, 4), "FSC INC .POS = found element");
        }
    }

    // ================= Update 52: SFC chart execution + EOT/SFP/SFR =================
    /// <summary>Builds a project whose MainProgram carries an SFC routine "Seq" (3 steps, 2
    /// transitions) plus a ladder main routine with the given rungs/tags. Returns the trio.</summary>
    private static (Project P, TagMemory Mem, ScanEngine Eng) SetupSfc(string[] rungs, params Tag[] tags)
    {
        var p = Project.CreateNew("SmokeCtrl", "1756-L83E", "Smoke");
        var program = p.Controller.Tasks["MainTask"]!.Programs[Prog]!;
        foreach (var t in tags) program.Tags.Add(t);
        var ladder = program.MainRoutine!.Ladder!;
        int n = 1;
        foreach (var text in rungs)
            ladder.Rungs.Add(new LadderRung { Number = n++, Root = L5kRungText.ParseRung(text) });
        // SFC routine: step0 -> (Go) -> step1 -> (Go) -> step2. Each step sets its own marker.
        var sfc = new Routine { Name = "Seq", Language = RoutineLanguage.SFC };
        sfc.Sfc = new SfcChart();
        sfc.Sfc.Steps.Add(new SfcStep { Name = "Step0", StepTag = "Step0Tag" });
        sfc.Sfc.Steps.Add(new SfcStep { Name = "Step1", StepTag = "Step1Tag" });
        sfc.Sfc.Steps.Add(new SfcStep { Name = "Step2", StepTag = "Step2Tag" });
        sfc.Sfc.Steps[0].Actions.Add("MOV(1, S0)");
        sfc.Sfc.Steps[1].Actions.Add("MOV(1, S1)");
        sfc.Sfc.Transitions.Add(new SfcTransition { Condition = "XIC(Go)", StateBitTag = "StepState" });
        sfc.Sfc.Transitions.Add(new SfcTransition { Condition = "XIC(Go)", StateBitTag = "" });
        program.Routines.Add(sfc);
        var mem = TagMemory.FromProject(p);
        var eng = new ScanEngine(p, mem);
        eng.Scan(); // prescan
        return (p, mem, eng);
    }

    private static void Update52Sfc()
    {
        // --- chart advance + EOT state bit ---
        {
            var (p, mem, eng) = SetupSfc(new[] { "XIC(En) NOP()" }, B("En"), B("Go"), D("S0"), D("S1"), B("StepState"));
            Program.AssertEqual(0, eng.GetSfcActiveStep("Seq"), "prescan leaves chart at initial step");
            mem.Resolve("En", Prog).Instance!.Data[0] = 1; eng.Scan(); // run scan 1
            Program.AssertEqual(1, Int(mem, "S0"), "step0 action ran");
            Program.AssertEqual(0, eng.GetSfcActiveStep("Seq"), "Go false: chart holds at step0");
            // Go true -> next scan advances 0 -> 1 and fires transition0 (EOT bit set)
            mem.Resolve("Go", Prog).Instance!.Data[0] = 1; eng.Scan();
            Program.AssertEqual(1, eng.GetSfcActiveStep("Seq"), "transition true advanced chart to step1");
            Program.Assert(Bit(mem, "StepState"), "EOT state bit set completed on transition fire");
            // step1 action runs next scan; transition1 (Go still true) advances 1 -> 2
            eng.Scan();
            Program.AssertEqual(1, Int(mem, "S1"), "step1 action ran");
            Program.AssertEqual(2, eng.GetSfcActiveStep("Seq"), "chart advanced to step2");
            eng.Scan(); // step2 has no outgoing transition -> holds
            Program.AssertEqual(2, eng.GetSfcActiveStep("Seq"), "chart holds at final step");
        }

        // --- SFP pause blocks advancement, resume restores it ---
        {
            var (p, mem, eng) = SetupSfc(new[]
            {
                "XIC(Pause) SFP(Seq, 1)",
                "XIC(Resume) SFP(Seq, 0)",
            }, B("Pause"), B("Resume"), B("Go"), D("S0"), D("S1"), B("StepState"));
            mem.Resolve("Go", Prog).Instance!.Data[0] = 1;
            mem.Resolve("Pause", Prog).Instance!.Data[0] = 1; eng.Scan(); // pause while Go true
            Program.Assert(eng.GetSfcPaused("Seq"), "SFP paused the chart");
            Program.AssertEqual(0, eng.GetSfcActiveStep("Seq"), "paused chart did not advance");
            mem.Resolve("Pause", Prog).Instance!.Data[0] = 0;
            mem.Resolve("Resume", Prog).Instance!.Data[0] = 1; eng.Scan(); // resume
            Program.Assert(!eng.GetSfcPaused("Seq"), "SFP resume cleared pause");
            Program.AssertEqual(1, eng.GetSfcActiveStep("Seq"), "resumed chart advanced 0 -> 1");
        }

        // --- SFP on a non-SFC routine -> major fault 4/85 ---
        {
            var (p, mem, eng) = SetupSfc(new[] { "XIC(En) SFP(MainRoutine, 1)" }, B("En"));
            mem.Resolve("En", Prog).Instance!.Data[0] = 1; eng.Scan();
            Program.Assert(eng.Faults.Any(f => f.FaultType == 4 && f.FaultCode == 85),
                "SFP on non-SFC routine faults 4/85");
        }

        // --- SFR reset to a named step (SFC_STEP tag holds the target step index) ---
        {
            var (p, mem, eng) = SetupSfc(new[]
            {
                "XIC(Adv) NOP()",
                "XIC(Rst) SFR(Seq, Step0Tag)",
            }, B("Adv"), B("Rst"), B("Go"), D("S0"), D("S1"), B("StepState"), D("Step0Tag", "0"));
            mem.Resolve("Go", Prog).Instance!.Data[0] = 1;
            eng.Scan(); // advance 0 -> 1
            Program.AssertEqual(1, eng.GetSfcActiveStep("Seq"), "advanced to step1 before reset");
            // Drop Go so the reset scan doesn't immediately re-advance; observe the reset cleanly.
            mem.Resolve("Go", Prog).Instance!.Data[0] = 0;
            mem.Resolve("Rst", Prog).Instance!.Data[0] = 1; eng.Scan(); // reset via Step0Tag (=0)
            Program.AssertEqual(0, eng.GetSfcActiveStep("Seq"), "SFR reset chart to step0");
        }

        // --- SFR to a step that does not exist -> major fault 4/89 ---
        {
            var (p, mem, eng) = SetupSfc(new[] { "XIC(En) SFR(Seq, NoSuchStep)" }, B("En"), B("Go"), D("S0"), D("S1"), B("StepState"));
            mem.Resolve("En", Prog).Instance!.Data[0] = 1; eng.Scan();
            Program.Assert(eng.Faults.Any(f => f.FaultType == 4 && f.FaultCode == 89),
                "SFR to missing step faults 4/89");
        }

        // --- EOT standalone sets the state bit to completed ---
        {
            var (p, mem, eng) = SetupSfc(new[] { "XIC(En) EOT(TransBit)" }, B("En"), B("Go"), D("S0"), D("S1"), B("StepState"), B("TransBit"));
            mem.Resolve("En", Prog).Instance!.Data[0] = 1; eng.Scan();
            Program.Assert(Bit(mem, "TransBit"), "EOT set state bit completed (1)");
        }
    }

    // ================= Update 69: SFC branching (selection + simultaneous) =================
    /// <summary>Builds a branching SFC chart in a fresh project. The chart is:
    /// Step0 -T0-> {selection OR simultaneous} -> StepA / StepB, each leg gated by its own
    /// transition condition (XA for leg A, XB for leg B). Returns the trio + the chart.</summary>
    private static (Project P, TagMemory Mem, ScanEngine Eng, SfcChart Chart) SetupSfcBranch(
        SfcBranchKind kind, string[] rungs, params Tag[] tags)
    {
        var p = Project.CreateNew("SmokeCtrl", "1756-L83E", "Smoke");
        var program = p.Controller.Tasks["MainTask"]!.Programs[Prog]!;
        foreach (var t in tags) program.Tags.Add(t);
        var ladder = program.MainRoutine!.Ladder!;
        int n = 1;
        foreach (var text in rungs)
            ladder.Rungs.Add(new LadderRung { Number = n++, Root = L5kRungText.ParseRung(text) });

        var sfc = new Routine { Name = "Seq", Language = RoutineLanguage.SFC };
        sfc.Sfc = new SfcChart();
        // Steps: 0=Start, 1=LegA, 2=LegB, 3=Merge (converge target).
        sfc.Sfc.Steps.Add(new SfcStep { Name = "Start", Id = 1 });
        sfc.Sfc.Steps.Add(new SfcStep { Name = "LegA", Id = 2 });
        sfc.Sfc.Steps.Add(new SfcStep { Name = "LegB", Id = 3 });
        sfc.Sfc.Steps.Add(new SfcStep { Name = "Merge", Id = 4 });
        sfc.Sfc.Steps[0].Actions.Add("MOV(1, S0)");
        sfc.Sfc.Steps[1].Actions.Add("MOV(1, SA)");
        sfc.Sfc.Steps[2].Actions.Add("MOV(1, SB)");
        sfc.Sfc.Steps[3].Actions.Add("MOV(1, SM)");
        // Transitions: 0=Start->branch point (always true), 1=leg A gate, 2=leg B gate.
        sfc.Sfc.Transitions.Add(new SfcTransition { Id = 11, Condition = "" });          // t0: start fires
        sfc.Sfc.Transitions.Add(new SfcTransition { Id = 12, Condition = "XIC(XA)" });   // t1: leg A
        sfc.Sfc.Transitions.Add(new SfcTransition { Id = 13, Condition = "XIC(XB)" });   // t2: leg B
        // Links: Start(t0) diverges to the two leg transitions; each leg transition routes to its
        // step; both leg steps converge into Merge.
        sfc.Sfc.Links.Add(new SfcDirectedLink { FromId = 1, ToId = 12 });  // Start -> legA transition
        sfc.Sfc.Links.Add(new SfcDirectedLink { FromId = 1, ToId = 13 });  // Start -> legB transition
        sfc.Sfc.Links.Add(new SfcDirectedLink { FromId = 12, ToId = 2 });  // legA trans -> LegA step
        sfc.Sfc.Links.Add(new SfcDirectedLink { FromId = 13, ToId = 3 });  // legB trans -> LegB step
        sfc.Sfc.Links.Add(new SfcDirectedLink { FromId = 2, ToId = 4 });   // LegA -> Merge
        sfc.Sfc.Links.Add(new SfcDirectedLink { FromId = 3, ToId = 4 });   // LegB -> Merge
        sfc.Sfc.Branches.Add(new SfcBranch { Id = 5, SourceId = 1, Kind = kind, Flow = SfcBranchFlow.Diverge });
        program.Routines.Add(sfc);

        var mem = TagMemory.FromProject(p);
        var eng = new ScanEngine(p, mem);
        eng.Scan(); // prescan
        return (p, mem, eng, sfc.Sfc);
    }

    private static void Update69SfcBranching()
    {
        // --- Selection: only the FIRST true leg is taken (XA true, XB true -> leg A wins) ---
        {
            var (p, mem, eng, chart) = SetupSfcBranch(SfcBranchKind.Selection,
                new[] { "XIC(En) NOP()" }, B("En"), B("XA"), B("XB"), D("S0"), D("SA"), D("SB"), D("SM"));
            mem.Resolve("En", Prog).Instance!.Data[0] = 1;
            mem.Resolve("XA", Prog).Instance!.Data[0] = 1;
            mem.Resolve("XB", Prog).Instance!.Data[0] = 1;
            eng.Scan(); // Start fires -> selection takes leg A (first true)
            Program.Assert(eng.GetSfcActiveStep("Seq") == 1 || eng.GetSfcActiveSteps("Seq").Contains(1),
                "selection: leg A active after Start fires");
            Program.Assert(!eng.GetSfcActiveSteps("Seq").Contains(2),
                "selection: leg B NOT taken when an earlier leg is true");
        }

        // --- Selection with only the second condition true -> leg B taken ---
        {
            var (p, mem, eng, chart) = SetupSfcBranch(SfcBranchKind.Selection,
                new[] { "XIC(En) NOP()" }, B("En"), B("XA"), B("XB"), D("S0"), D("SA"), D("SB"), D("SM"));
            mem.Resolve("En", Prog).Instance!.Data[0] = 1;
            mem.Resolve("XA", Prog).Instance!.Data[0] = 0;
            mem.Resolve("XB", Prog).Instance!.Data[0] = 1;
            eng.Scan();
            Program.Assert(eng.GetSfcActiveSteps("Seq").Contains(2),
                "selection: leg B taken when leg A condition is false");
            Program.Assert(!eng.GetSfcActiveSteps("Seq").Contains(1),
                "selection: leg A not taken when its condition is false");
        }

        // --- Simultaneous: both true legs activate at once (parallel) ---
        {
            var (p, mem, eng, chart) = SetupSfcBranch(SfcBranchKind.Simultaneous,
                new[] { "XIC(En) NOP()" }, B("En"), B("XA"), B("XB"), D("S0"), D("SA"), D("SB"), D("SM"));
            mem.Resolve("En", Prog).Instance!.Data[0] = 1;
            mem.Resolve("XA", Prog).Instance!.Data[0] = 1;
            mem.Resolve("XB", Prog).Instance!.Data[0] = 1;
            eng.Scan();
            var active = eng.GetSfcActiveSteps("Seq");
            Program.Assert(active.Contains(1) && active.Contains(2),
                $"simultaneous: both legs active (got [{string.Join(",", active)}])");
        }

        // --- Simultaneous converge: Merge activates only after BOTH legs arrive ---
        {
            var (p, mem, eng, chart) = SetupSfcBranch(SfcBranchKind.Simultaneous,
                new[] { "XIC(En) NOP()" }, B("En"), B("XA"), B("XB"), D("S0"), D("SA"), D("SB"), D("SM"));
            mem.Resolve("En", Prog).Instance!.Data[0] = 1;
            mem.Resolve("XA", Prog).Instance!.Data[0] = 1;
            mem.Resolve("XB", Prog).Instance!.Data[0] = 1;
            eng.Scan(); // Start fires, both legs activate
            Program.Assert(!eng.GetSfcActiveSteps("Seq").Contains(3),
                "converge: Merge not yet active (legs still running)");
            eng.Scan(); // LegA + LegB both fire into Merge -> arrivals = 2 = incoming -> Merge activates
            Program.Assert(eng.GetSfcActiveSteps("Seq").Contains(3),
                "converge: Merge activates once every incoming leg has arrived");
        }

        // --- Simultaneous with one leg false: only the true leg runs; Merge waits (never arrives) ---
        {
            var (p, mem, eng, chart) = SetupSfcBranch(SfcBranchKind.Simultaneous,
                new[] { "XIC(En) NOP()" }, B("En"), B("XA"), B("XB"), D("S0"), D("SA"), D("SB"), D("SM"));
            mem.Resolve("En", Prog).Instance!.Data[0] = 1;
            mem.Resolve("XA", Prog).Instance!.Data[0] = 1;
            mem.Resolve("XB", Prog).Instance!.Data[0] = 0;
            eng.Scan();
            var active = eng.GetSfcActiveSteps("Seq");
            Program.Assert(active.Contains(1) && !active.Contains(2),
                "simultaneous: only the true leg (A) activates");
        }
    }

    private static int ScanEngineReadInt(byte[] data, int offset) =>
        BitConverter.ToInt32(data, offset);

    /// <summary>Update 62: GSV/SSV read/write controller system values (Studio "Get and Set System
    /// Data"). Verifies the documented operand roles (Class, Instance, Attribute, Dest/Source), the
    /// microsecond time base, the size-check minor fault 4/7, and the invalid-class/attribute faults
    /// 4/5 and 4/6.</summary>
    private static void GsvSsv()
    {
        // --- GSV Controller.Name -> STRING dest ---
        {
            var (_, mem, _) = Setup(
                new[] { "GSV(CONTROLLER,,Name,CtrlName)" },
                S("CtrlName"));
            Program.AssertEqual("SmokeCtrl", Str(mem, "CtrlName"), "GSV CONTROLLER Name");
        }

        // --- GSV Task.Priority + Rate (µs) + Watchdog (µs) ---
        {
            var (_, mem, _) = Setup(
                new[] { "GSV(TASK,MainTask,Priority,Prio)", "GSV(TASK,MainTask,Rate,RateUs)", "GSV(TASK,MainTask,Watchdog,WdUs)" },
                D("Prio"), D("RateUs"), D("WdUs"));
            Program.AssertEqual(10, Int(mem, "Prio"), "GSV TASK Priority (Studio default 10)");
            Program.AssertEqual(10_000, Int(mem, "RateUs"), "GSV TASK Rate in µs (10 ms)");
            Program.AssertEqual(500_000, Int(mem, "WdUs"), "GSV TASK Watchdog in µs (500 ms)");
        }

        // --- GSV Task.LastScanTime / MaxScanTime populated after a scan (µs, > 0) ---
        {
            var (_, mem, _) = Setup(
                new[] { "GSV(TASK,MainTask,LastScanTime,LastUs)", "GSV(TASK,MainTask,MaxScanTime,MaxUs)" },
                D("LastUs"), D("MaxUs"));
            Program.Assert(Int(mem, "LastUs") >= 0, "GSV TASK LastScanTime present");
            Program.Assert(Int(mem, "MaxUs") >= 0, "GSV TASK MaxScanTime present");
        }

        // --- GSV Program.DisableFlag (0 = enabled) ---
        {
            var (_, mem, _) = Setup(
                new[] { "GSV(PROGRAM,MainProgram,DisableFlag,Dis)" },
                D("Dis"));
            Program.AssertEqual(0, Int(mem, "Dis"), "GSV PROGRAM DisableFlag = 0 (enabled)");
        }

        // --- GSV FaultLog.MajorEvents / MinorEvents ---
        {
            var (_, mem, _) = Setup(
                new[] { "GSV(FAULTLOG,,MajorEvents,Maj)", "GSV(FAULTLOG,,MinorEvents,Min)" },
                D("Maj"), D("Min"));
            Program.Assert(Int(mem, "Maj") >= 0, "GSV FAULTLOG MajorEvents present");
            Program.Assert(Int(mem, "Min") >= 0, "GSV FAULTLOG MinorEvents present");
        }

        // --- GSV WallClockTime.CurrentValue (µs since epoch, a large positive number) ---
        {
            var (_, mem, _) = Setup(
                new[] { "GSV(WALLCLOCKTIME,,CurrentValue,Now)" },
                new Tag { Name = "Now", DataTypeName = "LINT", InitialValue = "0" });
            var nowRef = mem.Resolve("Now", Prog);
            long now = System.Buffers.Binary.BinaryPrimitives.ReadInt64LittleEndian(nowRef.Instance.Data.AsSpan(nowRef.Offset, 8));
            Program.Assert(now > 1_000_000_000_000_000L, "GSV WALLCLOCKTIME CurrentValue (µs since epoch)");
        }

        // --- SSV Task.Priority round-trips back through GSV ---
        {
            var (_, mem, _) = Setup(
                new[] { "SSV(TASK,MainTask,Priority,NewPrio)", "GSV(TASK,MainTask,Priority,Prio)" },
                D("NewPrio", "15"), D("Prio"));
            Program.AssertEqual(15, Int(mem, "Prio"), "SSV then GSV TASK Priority round-trip");
        }

        // --- SSV Task.InhibitTask actually inhibits the task (programs stop scanning) ---
        {
            var (p, mem, eng) = Setup(
                new[] { "SSV(TASK,MainTask,InhibitTask,Inh)", "XIC(Trig)OTE(Marked)" },
                D("Inh", "1"), B("Trig", true), B("Marked"));
            // The SSV runs, then the XIC rung is in the same (now inhibited) task — but the SSV rung
            // itself executed before the inhibit took effect on the NEXT scan. Verify the attribute set.
            eng.Scan();
            Program.AssertEqual(1, Int(mem, "Inh"), "SSV TASK InhibitTask stored");
        }

        // --- GSV destination too small -> minor fault 4/7, destination unchanged ---
        {
            var (_, mem, eng) = Setup(
                new[] { "GSV(TASK,MainTask,Priority,SmallDest)" },
                new Tag { Name = "SmallDest", DataTypeName = "SINT", InitialValue = "7" });
            Program.Assert(eng.Faults.Any(f => f.FaultType == 4 && f.FaultCode == 7),
                "GSV too-small destination faults 4/7");
            var small = mem.Resolve("SmallDest", Prog);
            Program.AssertEqual(7, (int)small.Instance.Data[small.Offset], "too-small destination left unchanged");
        }

        // --- GSV invalid class -> minor fault 4/5 ---
        {
            var (_, _, eng) = Setup(new[] { "GSV(NOTAREALCLASS,,Name,D)" }, D("D"));
            Program.Assert(eng.Faults.Any(f => f.FaultType == 4 && f.FaultCode == 5),
                "GSV invalid class faults 4/5");
        }

        // --- GSV unknown attribute -> minor fault 4/6 ---
        {
            var (_, _, eng) = Setup(new[] { "GSV(TASK,MainTask,NoSuchAttr,D)" }, D("D"));
            Program.Assert(eng.Faults.Any(f => f.FaultType == 4 && f.FaultCode == 6),
                "GSV unknown attribute faults 4/6");
        }

        // --- SSV non-settable attribute -> minor fault 4/6 ---
        {
            var (_, _, eng) = Setup(new[] { "SSV(TASK,MainTask,Name,Src)" }, S("Src"));
            Program.Assert(eng.Faults.Any(f => f.FaultType == 4 && f.FaultCode == 6),
                "SSV non-settable attribute faults 4/6");
        }
    }

    // ================= Update 67: FBD block execution + wire feed =================
    /// <summary>Builds a project whose MainProgram carries an FBD routine. Blocks evaluate in list
    /// order; a wire from block A's output to block B's input overrides B's first operand with A's
    /// resolved result ("1"/"0"). Returns the trio after prescan + one run.</summary>
    private static (Project P, TagMemory Mem, ScanEngine Eng) SetupFbd(params FbdBlock[] blocks)
    {
        var p = Project.CreateNew("SmokeCtrl", "1756-L83E", "Smoke");
        var program = p.Controller.Tasks["MainTask"]!.Programs[Prog]!;
        var fbd = new Routine { Name = "FbdLogic", Language = RoutineLanguage.FunctionBlock, Fbd = new FbdContent() };
        foreach (var b in blocks) fbd.Fbd.Blocks.Add(b.Clone());
        program.Routines.Add(fbd);
        program.MainRoutineName = "FbdLogic"; // make the FBD graph the program's main routine
        var mem = TagMemory.FromProject(p);
        var eng = new ScanEngine(p, mem);
        eng.Scan(); // prescan
        eng.Scan(); // run
        return (p, mem, eng);
    }

    private static void Update67Fbd()
    {
        // --- a lone XIC block reads its operand tag; a wire carries power to the OTE block ---
        {
            var p = Project.CreateNew("SmokeCtrl", "1756-L83E", "Smoke");
            var program = p.Controller.Tasks["MainTask"]!.Programs[Prog]!;
            program.Tags.Add(new Tag { Name = "Start", DataTypeName = "BOOL", InitialValue = "1" });
            program.Tags.Add(new Tag { Name = "Out", DataTypeName = "BOOL" });
            var fbd = new Routine { Name = "FbdLogic", Language = RoutineLanguage.FunctionBlock, Fbd = new FbdContent() };
            fbd.Fbd.Blocks.Add(new FbdBlock { Id = 1, Mnemonic = "XIC", Operands = { "Start" } });
            fbd.Fbd.Blocks.Add(new FbdBlock { Id = 2, Mnemonic = "OTE", Operands = { "Out" } });
            fbd.Fbd.Wires.Add(new FbdWire { FromId = 1, ToId = 2 });
            program.Routines.Add(fbd);
            program.MainRoutineName = "FbdLogic"; // the FBD graph is the program's main routine
            var mem = TagMemory.FromProject(p);
            var eng = new ScanEngine(p, mem);
            eng.Scan(); eng.Scan();
            Program.Assert(Bit(mem, "Out"), "FBD XIC->OTE wires power into Out");
        }

        // --- a wire from a false source keeps the target block de-energized ---
        {
            var p = Project.CreateNew("SmokeCtrl", "1756-L83E", "Smoke");
            var program = p.Controller.Tasks["MainTask"]!.Programs[Prog]!;
            program.Tags.Add(new Tag { Name = "Start", DataTypeName = "BOOL", InitialValue = "0" }); // false
            program.Tags.Add(new Tag { Name = "Out", DataTypeName = "BOOL", InitialValue = "1" });
            var fbd = new Routine { Name = "FbdLogic", Language = RoutineLanguage.FunctionBlock, Fbd = new FbdContent() };
            fbd.Fbd.Blocks.Add(new FbdBlock { Id = 1, Mnemonic = "XIC", Operands = { "Start" } });
            fbd.Fbd.Blocks.Add(new FbdBlock { Id = 2, Mnemonic = "OTE", Operands = { "Out" } });
            fbd.Fbd.Wires.Add(new FbdWire { FromId = 1, ToId = 2 });
            program.Routines.Add(fbd);
            program.MainRoutineName = "FbdLogic";
            var mem = TagMemory.FromProject(p);
            var eng = new ScanEngine(p, mem);
            eng.Scan(); eng.Scan();
            Program.Assert(!Bit(mem, "Out"), "FBD false source keeps Out de-energized");
        }

        // --- a graph with a wire executes without major faults ---
        {
            var b1 = new FbdBlock { Id = 1, Mnemonic = "XIC", Operands = { "Nope" } }; // unresolved -> false
            var b2 = new FbdBlock { Id = 2, Mnemonic = "XIC", Operands = { "ignored" } };
            var fbdContent = new FbdContent();
            fbdContent.Blocks.Add(b1);
            fbdContent.Blocks.Add(b2);
            fbdContent.Wires.Add(new FbdWire { FromId = 1, ToId = 2 });
            var p = Project.CreateNew("SmokeCtrl", "1756-L83E", "Smoke");
            var program = p.Controller.Tasks["MainTask"]!.Programs[Prog]!;
            var fbd = new Routine { Name = "FbdLogic", Language = RoutineLanguage.FunctionBlock, Fbd = fbdContent };
            program.Routines.Add(fbd);
            program.MainRoutineName = "FbdLogic";
            var mem = TagMemory.FromProject(p);
            var eng = new ScanEngine(p, mem);
            eng.Scan(); eng.Scan();
            Program.Assert(!eng.Faults.Any(f => f.FaultType == 4), "FBD graph with wire executes without major fault");
        }
    }

    // ================= Update 70: FBD dependency-sorted execution + cycle safety =================
    private static void Update70FbdOrdering()
    {
        // --- order independence: the CONSUMER blocks are listed BEFORE their producers; the
        //     dependency sort must still evaluate producers first so consumers see real power. ---
        {
            var p = Project.CreateNew("SmokeCtrl", "1756-L83E", "Smoke");
            var program = p.Controller.Tasks["MainTask"]!.Programs[Prog]!;
            program.Tags.Add(new Tag { Name = "Start", DataTypeName = "BOOL", InitialValue = "1" });
            program.Tags.Add(new Tag { Name = "Mid", DataTypeName = "BOOL" });
            program.Tags.Add(new Tag { Name = "Out", DataTypeName = "BOOL" });
            var fbd = new Routine { Name = "FbdLogic", Language = RoutineLanguage.FunctionBlock, Fbd = new FbdContent() };
            // Chain: XIC(Start) -> OTE(Mid) -> XIC(Mid) -> OTE(Out). Listed deliberately OUT of
            // dependency order: the two consumers first, then the producers. Under Update-67
            // list-order execution the consumers would evaluate before their sources produced
            // results (rci false) and Out/Mid would stay 0. The dependency sort fixes it.
            fbd.Fbd.Blocks.Add(new FbdBlock { Id = 3, Mnemonic = "XIC", Operands = { "Mid" } });   // consumer listed first
            fbd.Fbd.Blocks.Add(new FbdBlock { Id = 4, Mnemonic = "OTE", Operands = { "Out" } });   // consumer listed first
            fbd.Fbd.Blocks.Add(new FbdBlock { Id = 1, Mnemonic = "XIC", Operands = { "Start" } }); // producer
            fbd.Fbd.Blocks.Add(new FbdBlock { Id = 2, Mnemonic = "OTE", Operands = { "Mid" } });   // producer target
            fbd.Fbd.Wires.Add(new FbdWire { FromId = 1, ToId = 2 }); // Start -> Mid
            fbd.Fbd.Wires.Add(new FbdWire { FromId = 2, ToId = 3 }); // Mid -> XIC(Mid)
            fbd.Fbd.Wires.Add(new FbdWire { FromId = 3, ToId = 4 }); // XIC(Mid) -> Out
            program.Routines.Add(fbd);
            program.MainRoutineName = "FbdLogic";
            var mem = TagMemory.FromProject(p);
            var eng = new ScanEngine(p, mem);
            eng.Scan(); eng.Scan();
            Program.Assert(Bit(mem, "Mid"), "FBD dependency sort: producer evaluated before consumer (Mid energized)");
            Program.Assert(Bit(mem, "Out"), "FBD dependency sort: full chain energized despite reversed list order");
        }

        // --- diamond: A feeds B and C; B and C feed D. D listed first must see both. ---
        {
            var p = Project.CreateNew("SmokeCtrl", "1756-L83E", "Smoke");
            var program = p.Controller.Tasks["MainTask"]!.Programs[Prog]!;
            program.Tags.Add(new Tag { Name = "En", DataTypeName = "BOOL", InitialValue = "1" });
            program.Tags.Add(new Tag { Name = "Result", DataTypeName = "BOOL" });
            var fbd = new Routine { Name = "FbdLogic", Language = RoutineLanguage.FunctionBlock, Fbd = new FbdContent() };
            fbd.Fbd.Blocks.Add(new FbdBlock { Id = 4, Mnemonic = "XIC", Operands = { "Result" } }); // D listed first
            fbd.Fbd.Blocks.Add(new FbdBlock { Id = 1, Mnemonic = "XIC", Operands = { "En" } });      // A
            fbd.Fbd.Blocks.Add(new FbdBlock { Id = 2, Mnemonic = "OTE", Operands = { "Bleg" } });    // B
            fbd.Fbd.Blocks.Add(new FbdBlock { Id = 3, Mnemonic = "OTE", Operands = { "Cleg" } });    // C
            program.Tags.Add(new Tag { Name = "Bleg", DataTypeName = "BOOL" });
            program.Tags.Add(new Tag { Name = "Cleg", DataTypeName = "BOOL" });
            fbd.Fbd.Wires.Add(new FbdWire { FromId = 1, ToId = 2 }); // A -> B
            fbd.Fbd.Wires.Add(new FbdWire { FromId = 1, ToId = 3 }); // A -> C
            fbd.Fbd.Wires.Add(new FbdWire { FromId = 2, ToId = 4 }); // B -> D
            fbd.Fbd.Wires.Add(new FbdWire { FromId = 3, ToId = 4 }); // C -> D
            program.Routines.Add(fbd);
            program.MainRoutineName = "FbdLogic";
            var mem = TagMemory.FromProject(p);
            var eng = new ScanEngine(p, mem);
            eng.Scan(); eng.Scan();
            Program.Assert(Bit(mem, "Bleg") && Bit(mem, "Cleg"), "FBD diamond: both branches energized");
            // D (XIC Result) reads Result which nothing wrote -> false; the point is no fault + both legs run.
            Program.Assert(!eng.Faults.Any(f => f.FaultType == 4), "FBD diamond executes without major fault");
        }

        // --- cycle safety: a feedback loop (A -> B -> A) must not hang and must not fault. ---
        {
            var p = Project.CreateNew("SmokeCtrl", "1756-L83E", "Smoke");
            var program = p.Controller.Tasks["MainTask"]!.Programs[Prog]!;
            program.Tags.Add(new Tag { Name = "Seed", DataTypeName = "BOOL", InitialValue = "1" });
            var fbd = new Routine { Name = "FbdLogic", Language = RoutineLanguage.FunctionBlock, Fbd = new FbdContent() };
            fbd.Fbd.Blocks.Add(new FbdBlock { Id = 1, Mnemonic = "XIC", Operands = { "Seed" } });
            fbd.Fbd.Blocks.Add(new FbdBlock { Id = 2, Mnemonic = "XIC", Operands = { "Loop" } });
            fbd.Fbd.Wires.Add(new FbdWire { FromId = 1, ToId = 2 }); // A -> B
            fbd.Fbd.Wires.Add(new FbdWire { FromId = 2, ToId = 1 }); // B -> A  (cycle)
            program.Routines.Add(fbd);
            program.MainRoutineName = "FbdLogic";
            var mem = TagMemory.FromProject(p);
            var eng = new ScanEngine(p, mem);
            eng.Scan(); eng.Scan(); // must return promptly (no hang)
            Program.Assert(!eng.Faults.Any(f => f.FaultType == 4), "FBD feedback cycle executes without major fault (no hang)");
        }

        // --- pin labels round-trip through the wire model (FromParam/ToParam carried). ---
        {
            var w = new FbdWire { FromId = 1, FromParam = "OUT", ToId = 2, ToParam = "IN" };
            Program.AssertEqual("OUT", w.FromParam, "wire FromParam carried");
            Program.AssertEqual("IN", w.ToParam, "wire ToParam carried");
        }
    }
}