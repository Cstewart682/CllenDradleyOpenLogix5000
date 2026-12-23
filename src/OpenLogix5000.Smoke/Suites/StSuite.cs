using OpenLogix5000.Core.Execution;
using OpenLogix5000.Core.Model;

namespace OpenLogix5000.Smoke;

/// <summary>
/// Structured Text execution tests: assignments, IF/ELSIF/ELSE, FOR, WHILE, instruction-call
/// statements and parse-error faulting — run by the real scan engine through the ST interpreter.
/// </summary>
internal static class StSuite
{
    public static void Register()
    {
        Program.Test("st: assignment with CPT expression semantics", Assignment);
        Program.Test("st: IF/ELSE branches", IfElse);
        Program.Test("st: ELSIF chain", Elsif);
        Program.Test("st: FOR loop accumulates", ForLoop);
        Program.Test("st: WHILE loop terminates", WhileLoop);
        Program.Test("st: instruction call statement", InstructionCall);
        Program.Test("st: CASE ... OF ... ELSE ... END_CASE", CaseStatement);
        Program.Test("st: parse error raises one minor fault", ParseError);
    }

    private static (Project P, TagMemory Mem, ScanEngine Eng) Setup(string stSource, params Tag[] tags)
    {
        var p = Project.CreateNew("StCtrl", "1756-L83E", "St");
        var program = p.Controller.Tasks["MainTask"]!.Programs["MainProgram"]!;
        foreach (var t in tags) program.Tags.Add(t);
        var routine = program.MainRoutine!;
        routine.Language = RoutineLanguage.StructuredText;
        routine.TextSource = stSource;
        var mem = TagMemory.FromProject(p);
        var eng = new ScanEngine(p, mem);
        return (p, mem, eng);
    }

    private static Tag D(string name, string value = "0") => new() { Name = name, DataTypeName = "DINT", InitialValue = value };
    private static Tag B(string name, string value = "0") => new() { Name = name, DataTypeName = "BOOL", InitialValue = value };

    private static void Assignment()
    {
        var (_, mem, eng) = Setup("Count := Count + 5;", D("Count"));
        eng.Scan(); // prescan
        eng.Scan(); // run
        Program.AssertEqual(10, mem.GetDint(mem.Resolve("Count")), "two scans added 5 each");
    }

    private static void IfElse()
    {
        var (_, mem, eng) = Setup("IF Mode THEN Out := 1; ELSE Out := 2; END_IF;", B("Mode", "1"), D("Out"));
        eng.Scan();
        Program.AssertEqual(1, mem.GetDint(mem.Resolve("Out")), "true branch taken");

        var (_, mem2, eng2) = Setup("IF Mode THEN Out := 1; ELSE Out := 2; END_IF;", B("Mode", "0"), D("Out"));
        eng2.Scan();
        Program.AssertEqual(2, mem2.GetDint(mem2.Resolve("Out")), "false branch taken");
    }

    private static void Elsif()
    {
        var (_, mem, eng) = Setup(
            "IF A THEN R := 1; ELSIF B THEN R := 2; ELSE R := 3; END_IF;",
            B("A", "0"), B("B", "1"), D("R"));
        eng.Scan();
        Program.AssertEqual(2, mem.GetDint(mem.Resolve("R")), "second ELSIF clause taken");
    }

    private static void ForLoop()
    {
        var (_, mem, eng) = Setup("FOR i := 1 TO 5 DO Sum := Sum + i; END_FOR;", D("Sum"), D("i"));
        eng.Scan(); // prescan: +15
        eng.Scan(); // run: +15
        Program.AssertEqual(30, mem.GetDint(mem.Resolve("Sum")), "1+2+3+4+5 per scan, twice");
        Program.AssertEqual(5, mem.GetDint(mem.Resolve("i")), "FOR variable left at final value");
    }

    private static void WhileLoop()
    {
        var (_, mem, eng) = Setup("WHILE N < 3 DO N := N + 1; END_WHILE;", D("N"));
        eng.Scan();
        eng.Scan();
        Program.AssertEqual(3, mem.GetDint(mem.Resolve("N")), "loop stops at 3 and stays");
    }

    private static void InstructionCall()
    {
        var (_, mem, eng) = Setup("OTE(Start);", B("Start"));
        eng.Scan();
        Program.Assert(mem.GetBool(mem.Resolve("Start")), "OTE executed as ST statement");
    }

    private static void CaseStatement()
    {
        var (_, mem, eng) = Setup(
            "CASE Mode OF 1: R := 10; 2: R := 20; ELSE: R := 30; END_CASE;",
            D("Mode", "2"), D("R"));
        eng.Scan();
        Program.AssertEqual(20, mem.GetDint(mem.Resolve("R")), "matching arm taken");

        var (_, mem2, eng2) = Setup(
            "CASE Mode OF 1: R := 10; 2: R := 20; ELSE: R := 30; END_CASE;",
            D("Mode", "7"), D("R"));
        eng2.Scan();
        Program.Assert(eng2.Faults.Count == 0, $"no parse faults expected, got: {string.Join("; ", eng2.Faults)}");
        Program.AssertEqual(30, mem2.GetDint(mem2.Resolve("R")), "ELSE arm taken");
    }

    private static void ParseError()
    {
        var (_, _, eng) = Setup("IF Mode THEN", B("Mode"));
        eng.Scan();
        eng.Scan();
        Program.Assert(eng.Faults.Any(f => f.FaultCode == 20 && !f.Major), "parse error recorded as minor fault");
        Program.Assert(eng.State != ControllerState.Faulted, "parse error does not fault the controller");
        Program.Assert(eng.Faults.Count(f => f.FaultCode == 20) == 1, "parse fault raised once, not per scan");
    }
}