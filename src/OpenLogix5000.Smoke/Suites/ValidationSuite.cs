using OpenLogix5000.Core.L5k;
using OpenLogix5000.Core.Model;
using OpenLogix5000.Core.Validation;

// The smoke harness exposes a static `Program` class; alias the model type to avoid the clash.
using ProgType = OpenLogix5000.Core.Model.Program;

namespace OpenLogix5000.Smoke;

/// <summary>
/// Project-validation tests (Studio 5000's build-check equivalent): unresolved tag operands,
/// missing JSR targets, JMP labels without LBL, unknown data types and unknown mnemonics are
/// all reported; a clean project validates with zero issues.
/// </summary>
internal static class ValidationSuite
{
    public static void Register()
    {
        Program.Test("validation: clean project reports no issues", CleanProject);
        Program.Test("validation: unresolved tag operands are errors", UnresolvedTag);
        Program.Test("validation: JSR target and JMP label checks", RoutineAndLabelChecks);
        Program.Test("validation: unknown data type and unknown mnemonic", TypeAndMnemonicChecks);
    }

    private static (Project P, ProgType Prog) Build()
    {
        var p = Project.CreateNew("ValCtrl", "1756-L83E", "Val");
        var prog = p.Controller.Tasks["MainTask"]!.Programs["MainProgram"]!;
        return (p, prog);
    }

    private static void AddRungs(ProgType prog, params string[] rungs)
    {
        int n = 1;
        foreach (var text in rungs)
            prog.MainRoutine!.Ladder!.Rungs.Add(new LadderRung { Number = n++, Root = L5kRungText.ParseRung(text) });
    }

    private static void CleanProject()
    {
        var (p, prog) = Build();
        prog.Tags.Add(new Tag { Name = "Start", DataTypeName = "BOOL" });
        prog.Tags.Add(new Tag { Name = "Count", DataTypeName = "DINT", InitialValue = "0" });
        AddRungs(prog, "XIC(Start) OTU(Count);", "XIC(Start) OTE(Start);");
        var issues = ProjectValidator.Validate(p);
        Program.AssertEqual(0, issues.Count, $"clean project validates: {string.Join("; ", issues)}");
    }

    private static void UnresolvedTag()
    {
        var (p, prog) = Build();
        AddRungs(prog, "XIC(Nowhere) OTE(AlsoMissing);");
        var issues = ProjectValidator.Validate(p);
        Program.Assert(issues.Count == 2 && issues.All(i => i.Severity == ValidationSeverity.Error),
            $"both operands error, got: {string.Join("; ", issues)}");
        Program.Assert(issues.Any(i => i.Message.Contains("Nowhere")), "Nowhere reported");
        Program.Assert(issues.Any(i => i.Message.Contains("AlsoMissing")), "AlsoMissing reported");
    }

    private static void RoutineAndLabelChecks()
    {
        var (p, prog) = Build();
        prog.Routines.Add(new Routine { Name = "Sub1" });
        AddRungs(prog, "JSR(Sub1);", "JMP(Gone);", "LBL(Here);", "JMP(Here);");
        var issues = ProjectValidator.Validate(p);
        Program.Assert(issues.Count == 1 && issues[0].Message.Contains("Gone"),
            $"only the missing label errors, got: {string.Join("; ", issues)}");

        AddRungs(prog, "JSR(Ghost);");
        var issues2 = ProjectValidator.Validate(p);
        Program.Assert(issues2.Any(i => i.Message.Contains("Ghost")), "missing JSR target reported");
    }

    private static void TypeAndMnemonicChecks()
    {
        var (p, prog) = Build();
        prog.Tags.Add(new Tag { Name = "Odd", DataTypeName = "WIDGET" });
        AddRungs(prog, "FOO(Bar);");
        var issues = ProjectValidator.Validate(p);
        Program.Assert(issues.Any(i => i.Message.Contains("WIDGET")), "unknown data type reported");
        Program.Assert(issues.Any(i => i.Message.Contains("FOO")), "unknown mnemonic reported");
    }
}