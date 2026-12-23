using System.Globalization;
using OpenLogix5000.Core.Execution;
using OpenLogix5000.Core.Instructions;
using OpenLogix5000.Core.Model;

namespace OpenLogix5000.Core.Validation;

/// <summary>Severity of a validation issue. Studio 5000's build blocks download on errors;
/// warnings are advisory.</summary>
public enum ValidationSeverity
{
    Error,
    Warning,
}

/// <summary>One problem found by <see cref="ProjectValidator"/>.</summary>
public sealed record ValidationIssue(ValidationSeverity Severity, string Scope, string Message)
{
    public override string ToString() => $"[{Severity}] {Scope}: {Message}";
}

/// <summary>
/// Project-level validation — the offline equivalent of Studio 5000's build check. Walks every
/// ladder routine of every program and reports: unknown instruction mnemonics, operands naming
/// tags/routines/labels that do not exist, JMP labels with no matching LBL, and tags whose data
/// type is neither a built-in type nor a UDT/AOI defined in the project. Member paths
/// (UDT/timer members) resolve through the tag database's member tables.
/// </summary>
public static class ProjectValidator
{
    public static List<ValidationIssue> Validate(Project project)
    {
        var issues = new List<ValidationIssue>();
        var mem = TagMemory.FromProject(project);

        foreach (var inst in mem.Instances)
        {
            if (DataTypeIsDefined(project, inst.DataTypeName)) continue;
            string scope = inst.Scope.Length == 0 ? "Controller" : $"Program:{inst.Scope}";
            string label = inst.Scope.Length == 0 ? inst.Name : $"{inst.Scope}:{inst.Name}";
            issues.Add(new ValidationIssue(ValidationSeverity.Error, scope,
                $"tag '{label}' has unknown data type '{inst.DataTypeName}'"));
        }

        foreach (var program in project.Controller.AllPrograms)
        {
            foreach (var routine in program.Routines.Order)
            {
                if (routine.Language != RoutineLanguage.Ladder || routine.Ladder is null) continue;

                // Two passes: collect every LBL target first so JMP checks see all labels.
                var labels = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var ins in EnumerateInstructions(routine.Ladder))
                    if (ins.Mnemonic == "LBL")
                        foreach (var op in ins.Operands)
                            if (op.Length > 0) labels.Add(op);

                foreach (var ins in EnumerateInstructions(routine.Ladder))
                    ValidateInstruction(project, mem, program, routine, labels, ins, issues);
            }
        }
        return issues;
    }

    private static bool DataTypeIsDefined(Project project, string typeName) =>
        DataTypeInfo.TryParseName(typeName, out _)
        || project.Controller.DataTypes.Find(typeName) != null
        || project.Controller.AddOnInstructions.Find(typeName) != null;

    private static IEnumerable<InstructionInstance> EnumerateInstructions(LadderContent ladder)
    {
        foreach (var rung in ladder.Rungs)
            foreach (var ins in Walk(rung.Root))
                yield return ins;
    }

    private static IEnumerable<InstructionInstance> Walk(RungNode node)
    {
        switch (node)
        {
            case InstructionNode insn:
                yield return insn.Instruction;
                break;
            case RungSequence seq:
                foreach (var child in seq.Elements)
                    foreach (var ins in Walk(child)) yield return ins;
                break;
            case RungParallel par:
                foreach (var branch in par.Branches)
                    foreach (var ins in Walk(branch)) yield return ins;
                break;
        }
    }

    private static void ValidateInstruction(
        Project project, TagMemory mem, Program program, Routine routine,
        HashSet<string> labels, InstructionInstance ins, List<ValidationIssue> issues)
    {
        string scope = $"Program:{program.Name}/{routine.Name}";
        var def = InstructionTable.Find(ins.Mnemonic);
        if (def is null)
        {
            issues.Add(new ValidationIssue(ValidationSeverity.Error, scope,
                $"unknown instruction '{ins.Mnemonic}'"));
            return;
        }

        for (int i = 0; i < ins.Operands.Count; i++)
        {
            string op = ins.Operands[i];
            if (op.Length == 0) continue;
            var kind = i < def.Operands.Count ? def.Operands[i].Kind : OperandKind.TagOrImmediate;
            switch (kind)
            {
                case OperandKind.Routine:
                    if (program.FindRoutine(op) is null)
                        issues.Add(new ValidationIssue(ValidationSeverity.Error, scope,
                            $"'{ins.Mnemonic}' targets routine '{op}' which is not defined in program '{program.Name}'"));
                    break;
                case OperandKind.Label:
                    if (ins.Mnemonic == "JMP" && !labels.Contains(op))
                        issues.Add(new ValidationIssue(ValidationSeverity.Error, scope,
                            $"JMP label '{op}' has no matching LBL in routine '{routine.Name}'"));
                    break;
                case OperandKind.Tag:
                case OperandKind.Structure:
                case OperandKind.Array:
                case OperandKind.TagOrImmediate:
                    if (!IsImmediateLiteral(op) && !mem.Resolve(op, program.Name).IsValid)
                        issues.Add(new ValidationIssue(ValidationSeverity.Error, scope,
                            $"operand '{op}' of '{ins.Mnemonic}' does not resolve to a tag"));
                    break;
            }
        }
    }

    /// <summary>True for constants (decimal/exponent/hex/binary immediates, string literals and
    /// the '?' placeholder) that never name a tag.</summary>
    private static bool IsImmediateLiteral(string op)
    {
        if (op.Length == 0) return false;
        if (op[0] == '"' || op[0] == '\'' || op[0] == '?') return true;
        string body = op[0] == '-' ? op[1..] : op;
        if (body.StartsWith("16#", StringComparison.OrdinalIgnoreCase) ||
            body.StartsWith("2#", StringComparison.OrdinalIgnoreCase)) return true;
        return int.TryParse(op, NumberStyles.Integer, CultureInfo.InvariantCulture, out _)
            || double.TryParse(op, NumberStyles.Float, CultureInfo.InvariantCulture, out _);
    }
}