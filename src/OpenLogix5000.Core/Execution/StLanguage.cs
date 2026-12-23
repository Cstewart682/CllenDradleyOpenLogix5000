namespace OpenLogix5000.Core.Execution;

/// <summary>Thrown when an ST routine's text cannot be parsed; the engine records it as a
/// minor fault (Studio 5000 would flag it at build time).</summary>
public sealed class StParseException(string message) : Exception(message);

// ---------------------------------------------------------------------------
// Statement AST
// ---------------------------------------------------------------------------

internal abstract record StStatement;

/// <summary>`Target := Expr;`</summary>
internal sealed record StAssign(string Target, string Expr) : StStatement;

/// <summary>`Mnemonic(arg, arg, ...);` — instruction called as a statement.</summary>
internal sealed record StCall(string Mnemonic, List<string> Args) : StStatement;

internal sealed record StClause(string Cond, List<StStatement> Body);

/// <summary>IF / ELSIF / ELSE chain.</summary>
internal sealed record StIf(List<StClause> Clauses, List<StStatement>? ElseBody) : StStatement;

/// <summary>`FOR Var := Start TO End [BY Step] DO ... END_FOR;`</summary>
internal sealed record StFor(string Var, string Start, string End, string? Step, List<StStatement> Body) : StStatement;

/// <summary>`WHILE Cond DO ... END_WHILE;`</summary>
internal sealed record StWhile(string Cond, List<StStatement> Body) : StStatement;

/// <summary>One `label, label: body` arm of a CASE.</summary>
internal sealed record StCaseArm(List<string> Labels, List<StStatement> Body);

/// <summary>`CASE Expr OF l1: ... ELSE ... END_CASE;`</summary>
internal sealed record StCase(string Expr, List<StCaseArm> Arms, List<StStatement>? ElseBody) : StStatement;

/// <summary>Bare expression statement (evaluated, result discarded).</summary>
internal sealed record StExpr(string Text) : StStatement;

internal sealed class StBlock
{
    public List<StStatement> Statements { get; } = new();
}

// ---------------------------------------------------------------------------
// Lexer + parser
// ---------------------------------------------------------------------------

/// <summary>
/// Parser for the Structured Text subset supported by the scan engine: assignments, instruction
/// calls, IF/ELSIF/ELSE, FOR, WHILE and bare expressions, separated by ';' with (* *) and //
/// comments. Expressions are handed verbatim to <see cref="CptEvaluator"/>, so the official
/// compute precedence, functions and literal rules apply unchanged. CASE is not yet supported.
/// </summary>
internal sealed class StParser
{
    private static readonly HashSet<string> Keywords = new(StringComparer.OrdinalIgnoreCase)
    {
        "IF", "THEN", "ELSIF", "ELSE", "END_IF", "ENDIF",
        "FOR", "TO", "BY", "DO", "END_FOR", "ENDFOR",
        "WHILE", "END_WHILE", "ENDWHILE",
        "CASE", "OF", "END_CASE", "ENDCASE",
    };

    private static readonly HashSet<string> BlockStarters = new(StringComparer.OrdinalIgnoreCase)
    {
        "IF", "FOR", "WHILE", "CASE", "ELSE", "ELSIF",
        "END_IF", "ENDIF", "END_FOR", "ENDFOR", "END_WHILE", "ENDWHILE", "END_CASE", "ENDCASE",
        "OF", "THEN", "DO", "TO", "BY",
    };

    public static StBlock Parse(string source)
    {
        var parser = new StParser(Tokenize(source));
        return parser.ParseBlock();
    }

    private static List<string> Tokenize(string source)
    {
        var toks = new List<string>();
        int i = 0;
        while (i < source.Length)
        {
            char c = source[i];
            if (char.IsWhiteSpace(c)) { i++; continue; }
            if (c == '(' && i + 1 < source.Length && source[i + 1] == '*')
            {
                int end = source.IndexOf("*)", i + 2, StringComparison.Ordinal);
                i = end < 0 ? source.Length : end + 2;
                continue;
            }
            if (c == '/' && i + 1 < source.Length && source[i + 1] == '/')
            {
                int end = source.IndexOf('\n', i);
                i = end < 0 ? source.Length : end + 1;
                continue;
            }
            if (char.IsLetter(c) || c == '_')
            {
                int start = i;
                while (i < source.Length && (char.IsLetterOrDigit(source[i]) || source[i] == '_' || source[i] == '.' ||
                       // ':' belongs to identifier paths like T4:0 — never to ":=" or "ELSE:"
                       (source[i] == ':' && i + 1 < source.Length &&
                        (char.IsLetterOrDigit(source[i + 1]) || source[i + 1] == '_'))))
                {
                    i++;
                }
                toks.Add(source[start..i]);
                continue;
            }
            if (char.IsDigit(c) || (c == '-' && i + 1 < source.Length && (char.IsDigit(source[i + 1]) || source[i + 1] == '.')))
            {
                int start = i;
                if (c == '-') i++;
                if (i + 2 < source.Length && (source[i] == '1' || source[i] == '2') && source[i + 1] == '#')
                {
                    i += 2;
                    while (i < source.Length && Uri.IsHexDigit(source[i])) i++;
                }
                else
                {
                    while (i < source.Length && (char.IsDigit(source[i]) || source[i] == '.')) i++;
                    if (i < source.Length && (source[i] == 'e' || source[i] == 'E'))
                    {
                        i++;
                        if (i < source.Length && (source[i] == '+' || source[i] == '-')) i++;
                        while (i < source.Length && char.IsDigit(source[i])) i++;
                    }
                }
                toks.Add(source[start..i]);
                continue;
            }
            if (c == '"')
            {
                int end = source.IndexOf('"', i + 1);
                if (end < 0) end = source.Length - 1;
                toks.Add(source[i..(end + 1)]);
                i = end + 1;
                continue;
            }
            if (i + 1 < source.Length)
            {
                string two = source.Substring(i, 2);
                if (two is ":=" or "<>" or ">=" or "<=" or "**")
                {
                    toks.Add(two);
                    i += 2;
                    continue;
                }
            }
            if (":=<>+-*/()[],;".IndexOf(c) >= 0)
            {
                toks.Add(c.ToString());
                i++;
                continue;
            }
            i++; // unknown character: skip
        }
        return toks;
    }

    private readonly List<string> _t;
    private int _p;

    private StParser(List<string> toks) => _t = toks;

    private string Peek => _p < _t.Count ? _t[_p] : "";
    private string Upper => _p < _t.Count ? _t[_p].ToUpperInvariant() : "";

    private bool AtKeyword(string kw) => Upper == kw;

    private StBlock ParseBlock()
    {
        var block = new StBlock();
        ParseStatements(block.Statements, []);
        if (_p < _t.Count)
            throw new StParseException($"unexpected '{_t[_p]}' at end of routine");
        return block;
    }

    private void ParseStatements(List<StStatement> list, HashSet<string> stop, Func<bool>? customStop = null)
    {
        while (true)
        {
            if (_p >= _t.Count) break;
            if (Peek == ";") { _p++; continue; }
            if (stop.Contains(Upper)) break;
            if (customStop != null && customStop()) break;
            if (AtKeyword("IF")) { list.Add(ParseIf()); continue; }
            if (AtKeyword("FOR")) { list.Add(ParseFor()); continue; }
            if (AtKeyword("WHILE")) { list.Add(ParseWhile()); continue; }
            if (AtKeyword("CASE")) { list.Add(ParseCase(customStop)); continue; }
            list.Add(ParseSimple());
        }
    }

    private List<StStatement> ParseBody(HashSet<string> stop, Func<bool>? customStop = null)
    {
        var list = new List<StStatement>();
        ParseStatements(list, stop, customStop);
        return list;
    }

    private StStatement ParseSimple()
    {
        // Assignment: <target> := <expr>;
        if (IsIdent(Peek) && _p + 1 < _t.Count && _t[_p + 1] == ":=")
        {
            string target = _t[_p];
            _p += 2;
            string expr = CollectExpr([";"]);
            if (_p < _t.Count && _t[_p] == ";") _p++;
            return new StAssign(target, expr);
        }
        // Instruction call: Mnemonic(args);
        if (IsIdent(Peek) && _p + 1 < _t.Count && _t[_p + 1] == "(")
        {
            string mnemonic = _t[_p];
            _p += 2;
            var args = CollectArgs();
            if (_p < _t.Count && _t[_p] == ";") _p++;
            return new StCall(mnemonic, args);
        }
        // Bare expression.
        int before = _p;
        string text = CollectExpr([";"]);
        if (_p < _t.Count && _t[_p] == ";") _p++;
        if (_p == before) _p++; // guarantee progress on stray tokens
        return new StExpr(text);
    }

    private StStatement ParseIf()
    {
        _p++; // IF
        string cond = CollectExpr(["THEN"]);
        Expect("THEN");
        var clauses = new List<StClause> { new(cond, ParseBody(["ELSIF", "ELSE", "END_IF", "ENDIF"])) };
        while (AtKeyword("ELSIF"))
        {
            _p++;
            cond = CollectExpr(["THEN"]);
            Expect("THEN");
            clauses.Add(new StClause(cond, ParseBody(["ELSIF", "ELSE", "END_IF", "ENDIF"])));
        }
        List<StStatement>? elseBody = null;
        if (AtKeyword("ELSE"))
        {
            _p++;
            elseBody = ParseBody(["END_IF", "ENDIF"]);
        }
        ExpectEnd(["END_IF", "ENDIF"]);
        if (_p < _t.Count && _t[_p] == ";") _p++;
        return new StIf(clauses, elseBody);
    }

    private StStatement ParseFor()
    {
        _p++; // FOR
        if (!IsIdent(Peek)) throw new StParseException("FOR expects a variable");
        string var = _t[_p];
        _p++;
        Expect(":=");
        string start = CollectExpr(["TO"]);
        Expect("TO");
        string end = CollectExpr(["BY", "DO"]);
        string? step = null;
        if (AtKeyword("BY"))
        {
            _p++;
            step = CollectExpr(["DO"]);
        }
        Expect("DO");
        var body = ParseBody(["END_FOR", "ENDFOR"]);
        ExpectEnd(["END_FOR", "ENDFOR"]);
        if (_p < _t.Count && _t[_p] == ";") _p++;
        return new StFor(var, start, end, step, body);
    }

    private StStatement ParseWhile()
    {
        _p++; // WHILE
        string cond = CollectExpr(["DO"]);
        Expect("DO");
        var body = ParseBody(["END_WHILE", "ENDWHILE"]);
        ExpectEnd(["END_WHILE", "ENDWHILE"]);
        if (_p < _t.Count && _t[_p] == ";") _p++;
        return new StWhile(cond, body);
    }

    private StStatement ParseCase(Func<bool>? ignored)
    {
        _p++; // CASE
        string expr = CollectExpr(["OF"]);
        Expect("OF");

        var arms = new List<StCaseArm>();
        List<StStatement>? elseBody = null;
        while (true)
        {
            if (_p >= _t.Count) throw new StParseException("CASE missing END_CASE");
            if (AtKeyword("ELSE"))
            {
                _p++;
                if (_p < _t.Count && _t[_p] == ":") _p++; // "ELSE:" spelling of the final arm
                elseBody = ParseBody(["END_CASE", "ENDCASE"]);
                ExpectEnd(["END_CASE", "ENDCASE"]);
                break;
            }
            if (AtKeyword("END_CASE") || AtKeyword("ENDCASE"))
            {
                _p++;
                break;
            }
            if (!LooksLikeLabelLine())
                throw new StParseException($"expected a CASE label but found '{Peek}'");
            var labels = CollectLabels();
            var body = ParseBody(["ELSE", "END_CASE", "ENDCASE"], LooksLikeLabelLine);
            arms.Add(new StCaseArm(labels, body));
        }
        if (_p < _t.Count && _t[_p] == ";") _p++;
        return new StCase(expr, arms, elseBody);
    }

    /// <summary>True when the tokens at the cursor form a CASE label line (`expr , expr :`),
    /// i.e. a top-level ':' appears before any ';' or block keyword.</summary>
    private bool LooksLikeLabelLine()
    {
        int save = _p;
        int depth = 0;
        bool found = false;
        while (_p < _t.Count)
        {
            string tok = _t[_p];
            if (tok is "(" or "[") depth++;
            else if (tok is ")" or "]") depth--;
            else if (depth == 0)
            {
                if (tok == ":") { found = true; break; }
                if (tok == ";") break;
                if (BlockStarters.Contains(tok.ToUpperInvariant())) break;
            }
            _p++;
        }
        _p = save;
        return found;
    }

    private List<string> CollectLabels()
    {
        var labels = new List<string>();
        var parts = new List<string>();
        int depth = 0;
        while (_p < _t.Count)
        {
            string tok = _t[_p];
            if (tok is "(" or "[") depth++;
            else if (tok is ")" or "]") depth--;
            else if (depth == 0 && tok == ":") { _p++; break; }
            else if (depth == 0 && tok == ",")
            {
                labels.Add(string.Join(" ", parts));
                parts.Clear();
                _p++;
                continue;
            }
            parts.Add(tok);
            _p++;
        }
        if (parts.Count > 0) labels.Add(string.Join(" ", parts));
        return labels;
    }

    /// <summary>Collects expression tokens until a top-level stop token, joined for CptEvaluator.</summary>
    private string CollectExpr(string[] stop)
    {
        var parts = new List<string>();
        int depth = 0;
        while (_p < _t.Count)
        {
            string tok = _t[_p];
            if (tok is "(" or "[") depth++;
            else if (tok is ")" or "]") depth--;
            else if (depth == 0)
            {
                if (tok == ";") break;
                if (stop.Contains(tok.ToUpperInvariant())) break;
            }
            parts.Add(tok);
            _p++;
        }
        return string.Join(" ", parts);
    }

    /// <summary>Collects call arguments (split on top-level commas) until the matching ')'.</summary>
    private List<string> CollectArgs()
    {
        var args = new List<string>();
        var parts = new List<string>();
        int depth = 1; // the caller consumed the opening paren
        while (_p < _t.Count)
        {
            string tok = _t[_p];
            if (tok == "(") { depth++; parts.Add(tok); _p++; continue; }
            if (tok == ")")
            {
                depth--;
                if (depth == 0) { _p++; break; }
                parts.Add(tok);
                _p++;
                continue;
            }
            if (tok == "," && depth == 1)
            {
                args.Add(string.Join(" ", parts));
                parts.Clear();
                _p++;
                continue;
            }
            parts.Add(tok);
            _p++;
        }
        if (parts.Count > 0) args.Add(string.Join(" ", parts));
        return args;
    }

    private void Expect(string tok)
    {
        if (_p < _t.Count && _t[_p] == tok) { _p++; return; }
        throw new StParseException($"expected '{tok}' but found '{Peek}'");
    }

    private void ExpectEnd(string[] variants)
    {
        if (_p < _t.Count && variants.Contains(Upper)) { _p++; return; }
        throw new StParseException($"expected {string.Join(" or ", variants)} but found '{Peek}'");
    }

    private static bool IsIdent(string tok) =>
        tok.Length > 0 && (char.IsLetter(tok[0]) || tok[0] == '_') && !Keywords.Contains(tok);
}