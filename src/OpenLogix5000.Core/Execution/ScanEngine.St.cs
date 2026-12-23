using OpenLogix5000.Core.Model;

namespace OpenLogix5000.Core.Execution;

/// <summary>
/// Structured Text execution half of the scan engine. Routines whose Language is
/// StructuredText run their parsed statement tree every scan (prescan included), sharing the
/// ladder engine's instruction executor, tag memory and fault reporting. Parse results are cached
/// per routine and invalidated when the text changes; a parse failure raises one minor fault per
/// routine instead of failing every scan.
/// </summary>
public sealed partial class ScanEngine
{
    private sealed record StCacheEntry(string Text, List<StStatement>? Ast, string? Error);

    private readonly Dictionary<Routine, StCacheEntry> _stCache = new();
    private readonly HashSet<Routine> _stFaulted = new();

    private const int StLoopCap = 100_000; // runaway-guard for FOR/WHILE bodies

    private void ExecuteStructuredText(Program program, Routine routine, bool prescan)
    {
        string text = routine.TextSource ?? "";
        if (!_stCache.TryGetValue(routine, out var entry) || entry.Text != text)
        {
            List<StStatement>? ast = null;
            string? error = null;
            try
            {
                ast = StParser.Parse(text).Statements;
            }
            catch (StParseException ex)
            {
                error = ex.Message;
            }
            entry = new StCacheEntry(text, ast, error);
            _stCache[routine] = entry;
        }

        if (entry.Error != null)
        {
            if (_stFaulted.Add(routine))
                Fault(4, 20, $"ST routine '{routine.Name}' failed to parse: {entry.Error}", major: false);
            return;
        }
        if (entry.Ast is null || entry.Ast.Count == 0) return;

        _stLoopBudget = StLoopCap;
        RunSt(program, entry.Ast, prescan);
    }

    private void RunSt(Program program, List<StStatement> statements, bool prescan)
    {
        foreach (var statement in statements)
            ExecuteSt(program, statement, prescan);
    }

    private void ExecuteSt(Program program, StStatement statement, bool prescan)
    {
        switch (statement)
        {
            case StAssign assign:
            {
                var value = EvaluateSt(program, assign.Expr);
                var r = _memory.Resolve(assign.Target, program.Name);
                if (r.IsValid) WriteRefValue(r, value?.ToDouble() ?? 0);
                break;
            }
            case StCall call:
            {
                var ins = new InstructionInstance { Mnemonic = call.Mnemonic };
                ins.Operands.AddRange(call.Args);
                ExecuteInstruction(ins, program, rci: true, prescan);
                break;
            }
            case StIf ifStmt:
            {
                foreach (var clause in ifStmt.Clauses)
                {
                    if (Truthy(EvaluateSt(program, clause.Cond)))
                    {
                        RunSt(program, clause.Body, prescan);
                        return;
                    }
                }
                if (ifStmt.ElseBody != null) RunSt(program, ifStmt.ElseBody, prescan);
                break;
            }
            case StFor forStmt:
            {
                double start = EvaluateSt(program, forStmt.Start)?.ToDouble() ?? 0;
                double end = EvaluateSt(program, forStmt.End)?.ToDouble() ?? 0;
                double step = forStmt.Step == null ? 1 : EvaluateSt(program, forStmt.Step)?.ToDouble() ?? 1;
                if (step == 0) break; // Studio would fault; stay silent rather than spam the log
                var varRef = _memory.Resolve(forStmt.Var, program.Name);
                for (double v = start; (step > 0 ? v <= end : v >= end); v += step)
                {
                    if (--_stLoopBudget < 0) break;
                    if (varRef.IsValid) WriteRefValue(varRef, v);
                    RunSt(program, forStmt.Body, prescan);
                }
                break;
            }
            case StWhile whileStmt:
            {
                while (Truthy(EvaluateSt(program, whileStmt.Cond)))
                {
                    if (--_stLoopBudget < 0) break;
                    RunSt(program, whileStmt.Body, prescan);
                }
                break;
            }
            case StCase caseStmt:
            {
                long selected = EvaluateSt(program, caseStmt.Expr)?.ToInt() ?? 0;
                foreach (var arm in caseStmt.Arms)
                {
                    foreach (var label in arm.Labels)
                    {
                        if (EvaluateSt(program, label)?.ToInt() == selected)
                        {
                            RunSt(program, arm.Body, prescan);
                            return;
                        }
                    }
                }
                if (caseStmt.ElseBody != null) RunSt(program, caseStmt.ElseBody, prescan);
                break;
            }
            case StExpr expr:
                EvaluateSt(program, expr.Text);
                break;
        }
    }

    // Runaway guard shared by all FOR/WHILE iterations of one routine scan.
    private int _stLoopBudget;

    private CptValue? EvaluateSt(Program program, string expression)
    {
        if (expression.Trim().Length == 0) return null;
        return CptEvaluator.Evaluate(expression, name => ReadStTag(name, program), out var value) ? value : null;
    }

    private CptValue? ReadStTag(string name, Program program)
    {
        var r = _memory.Resolve(name, program.Name);
        if (!r.IsValid) return null;
        double d = ReadRefValue(r);
        return IsIntegralStType(r.TypeName) ? CptValue.Int((long)d) : CptValue.RealV(d);
    }

    private static bool IsIntegralStType(string typeName) => typeName.Trim().ToUpperInvariant() switch
    {
        "BOOL" or "SINT" or "INT" or "DINT" or "LINT" or "USINT" or "UINT" or "UDINT" or "ULINT"
            or "BYTE" or "WORD" or "DWORD" or "LWORD" => true,
        _ => false,
    };

    private static bool Truthy(CptValue? value) => value.HasValue && value.Value.ToDouble() != 0;
}