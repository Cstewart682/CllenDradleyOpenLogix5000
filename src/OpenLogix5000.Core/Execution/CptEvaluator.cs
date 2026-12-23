namespace OpenLogix5000.Core.Execution;

/// <summary>
/// A CPT expression value: integral or floating point. The <see cref="Real"/> flag drives the
/// official promotion rules (any LREAL/REAL operand, a REAL Dest, or a transcendental function
/// makes the whole expression floating point).
/// </summary>
public readonly struct CptValue
{
    private CptValue(bool real, double d, long i) { Real = real; D = d; I = i; }
    public bool Real { get; }
    public double D { get; }
    public long I { get; }
    public static CptValue Int(long v) => new(false, 0, v);
    public static CptValue RealV(double v) => new(true, v, 0);
    public double ToDouble() => Real ? D : I;
    public long ToInt() => Real ? (long)D : I;
}

/// <summary>
/// Recursive-descent evaluator for the CPT (Compute) expression language, per the official page
/// "Compute (CPT)": precedence ( ) &gt; functions &gt; ** &gt; unary - / NOT &gt; * / MOD &gt; + - &gt;
/// relational (= &lt;&gt; &lt; &gt; &lt;= &gt;=) &gt; AND &gt; XOR &gt; OR with equal order left-to-right;
/// one-operand functions ABS, ACOS, ASIN, ATAN,
/// COS, DEG, LN, LOG, RAD, SIN, SQRT, TAN, BCD_TO, TO_BCD, TRUNC (legacy spellings ACS/ASN/ATN
/// normalize through MnemonicCompat). Tag operands resolve through the supplied callback;
/// immediates are decimal (with optional exponent) or 16#hex. Division of two integers truncates;
/// MOD of two integers is integer remainder.
/// </summary>
public static class CptEvaluator
{
    /// <summary>Resolves a tag operand to its live value; null = unknown tag (evaluation fails).</summary>
    public delegate CptValue? TagResolver(string name);

    public static bool Evaluate(string expression, TagResolver resolve, out CptValue value)
    {
        try
        {
            value = new Parser(expression, resolve).ParseTop();
            return true;
        }
        catch (Exception e) when (e is InvalidOperationException or FormatException or OverflowException)
        {
            value = default;
            return false;
        }
    }

    private sealed class Parser
    {
        private readonly string[] _t;      // tokens
        private readonly CptValue?[] _tv;  // parallel numeric payloads (null = not a number)
        private readonly string[] _op;     // parallel operator text
        private readonly TagResolver _resolve;
        private int _p;

        public Parser(string expression, TagResolver resolve)
        {
            _resolve = resolve;
            Tokenize(expression, out _t, out _tv, out _op);
        }

        private static void Tokenize(string s, out string[] tok, out CptValue?[] vals, out string[] ops)
        {
            var toks = new List<string>();
            var vs = new List<CptValue?>();
            var os = new List<string>();
            int i = 0;
            while (i < s.Length)
            {
                char c = s[i];
                if (char.IsWhiteSpace(c)) { i++; continue; }
                if (c == '1' && i + 2 < s.Length && s[i + 1] == '6' && s[i + 2] == '#')
                {
                    int start = i + 3;
                    i += 3;
                    while (i < s.Length && Uri.IsHexDigit(s[i])) i++;
                    string hex = s[start..i];
                    if (hex.Length == 0) throw new InvalidOperationException("empty 16# immediate");
                    toks.Add("#num"); vs.Add(CptValue.Int((long)Convert.ToUInt64(hex, 16))); os.Add("");
                    continue;
                }
                if (char.IsDigit(c) || (c == '.' && i + 1 < s.Length && char.IsDigit(s[i + 1])))
                {
                    int start = i;
                    bool real = false;
                    while (i < s.Length && (char.IsDigit(s[i]) || s[i] == '.')) { if (s[i] == '.') real = true; i++; }
                    if (i < s.Length && (s[i] == 'e' || s[i] == 'E') && i + 1 < s.Length &&
                        (char.IsDigit(s[i + 1]) || ((s[i + 1] == '+' || s[i + 1] == '-') && i + 2 < s.Length && char.IsDigit(s[i + 2]))))
                    {
                        real = true; i++;
                        if (s[i] == '+' || s[i] == '-') i++;
                        while (i < s.Length && char.IsDigit(s[i])) i++;
                    }
                    string text = s[start..i];
                    CptValue v = real
                        ? CptValue.RealV(double.Parse(text, System.Globalization.CultureInfo.InvariantCulture))
                        : CptValue.Int(long.Parse(text));
                    toks.Add("#num"); vs.Add(v); os.Add("");
                    continue;
                }
                if (char.IsLetter(c) || c == '_' || c == '@')
                {
                    int start = i;
                    while (i < s.Length && (char.IsLetterOrDigit(s[i]) || s[i] == '_' || s[i] == '@')) i++;
                    // operators are keywords in the expression language (case-insensitive)
                    string word = s[start..i];
                    if (word is "MOD" or "AND" or "XOR" or "OR" or "NOT")
                    {
                        toks.Add("#op"); vs.Add(null); os.Add(word.ToUpperInvariant());
                        continue;
                    }
                    // member paths: identifier '.' member (a '.' followed by a digit is decimal)
                    while (i < s.Length && s[i] == '.' && i + 1 < s.Length &&
                           (char.IsLetter(s[i + 1]) || s[i + 1] == '_'))
                    {
                        i++;
                        while (i < s.Length && (char.IsLetterOrDigit(s[i]) || s[i] == '_' || s[i] == '@')) i++;
                    }
                    toks.Add("#id"); vs.Add(null); os.Add(s[start..i]);
                    continue;
                }
                if (c == '*' && i + 1 < s.Length && s[i + 1] == '*') { toks.Add("#op"); vs.Add(null); os.Add("**"); i += 2; continue; }
                if ("+-*/(),".Contains(c)) { toks.Add("#op"); vs.Add(null); os.Add(c.ToString()); i++; continue; }
                if (c == '<' && i + 1 < s.Length && s[i + 1] == '>') { toks.Add("#op"); vs.Add(null); os.Add("<>"); i += 2; continue; }
                if (c == '<' && i + 1 < s.Length && s[i + 1] == '=') { toks.Add("#op"); vs.Add(null); os.Add("<="); i += 2; continue; }
                if (c == '>' && i + 1 < s.Length && s[i + 1] == '=') { toks.Add("#op"); vs.Add(null); os.Add(">="); i += 2; continue; }
                if (c is '<' or '>' or '=') { toks.Add("#op"); vs.Add(null); os.Add(c.ToString()); i++; continue; }
                throw new InvalidOperationException($"unexpected character '{c}' in CPT expression");
            }
            toks.Add("#eof"); vs.Add(null); os.Add("");
            tok = toks.ToArray(); vals = vs.ToArray(); ops = os.ToArray();
        }

        private string PeekOp() => _op[_p];
        private bool IsOp(string op) => _t[_p] == "#op" && _op[_p] == op;
        private string Eat() => _op[_p++];

        /// <summary>Top-level entry: the whole expression must be consumed. Parenthesized
        /// sub-expressions call ParseExpression, which stops at the closing paren instead.</summary>
        public CptValue ParseTop()
        {
            CptValue v = ParseExpression();
            if (_t[_p] != "#eof") throw new InvalidOperationException("trailing tokens in CPT expression");
            return v;
        }

        public CptValue ParseExpression() => ParseOr();

        private CptValue ParseOr()
        {
            CptValue l = ParseXor();
            while (IsOp("OR")) { Eat(); l = Bitwise(l, ParseXor(), (a, b) => a | b); }
            return l;
        }

        private CptValue ParseXor()
        {
            CptValue l = ParseAnd();
            while (IsOp("XOR")) { Eat(); l = Bitwise(l, ParseAnd(), (a, b) => a ^ b); }
            return l;
        }

        private CptValue ParseAnd()
        {
            CptValue l = ParseRelational();
            while (IsOp("AND")) { Eat(); l = Bitwise(l, ParseRelational(), (a, b) => a & b); }
            return l;
        }

        /// <summary>Relational layer (=, &lt;&gt;, &lt;, &gt;, &lt;=, &gt;=): binds looser than + -
        /// and tighter than AND/XOR/OR; yields integer 0/1 per the official CPT operator table.</summary>
        private CptValue ParseRelational()
        {
            CptValue l = ParseAdd();
            while (IsOp("=") || IsOp("<>") || IsOp("<") || IsOp(">") || IsOp("<=") || IsOp(">="))
            {
                string op = Eat();
                CptValue r = ParseAdd();
                l = CptValue.Int(CompareRelational(l, r, op));
            }
            return l;
        }

        private static int CompareRelational(CptValue l, CptValue r, string op)
        {
            int cmp = l.Real || r.Real ? l.ToDouble().CompareTo(r.ToDouble()) : l.I.CompareTo(r.I);
            return op switch
            {
                "=" => cmp == 0 ? 1 : 0,
                "<>" => cmp != 0 ? 1 : 0,
                "<" => cmp < 0 ? 1 : 0,
                ">" => cmp > 0 ? 1 : 0,
                "<=" => cmp <= 0 ? 1 : 0,
                _ => cmp >= 0 ? 1 : 0,
            };
        }

        private CptValue ParseAdd()
        {
            CptValue l = ParseMul();
            while (IsOp("+") || IsOp("-"))
            {
                string op = Eat();
                CptValue r = ParseMul();
                l = l.Real || r.Real
                    ? CptValue.RealV(l.ToDouble() + (op == "+" ? r.ToDouble() : -r.ToDouble()))
                    : CptValue.Int(l.I + (op == "+" ? r.I : -r.I));
            }
            return l;
        }

        private CptValue ParseMul()
        {
            CptValue l = ParseUnary();
            while (IsOp("*") || IsOp("/") || IsOp("MOD"))
            {
                string op = Eat();
                CptValue r = ParseUnary();
                if (op == "MOD")
                {
                    if (!l.Real && !r.Real)
                    {
                        if (r.I == 0) throw new InvalidOperationException("MOD by zero");
                        l = CptValue.Int(l.I % r.I);
                    }
                    else
                    {
                        double d = r.ToDouble();
                        if (d == 0) throw new InvalidOperationException("MOD by zero");
                        l = CptValue.RealV(l.ToDouble() % d);
                    }
                }
                else if (op == "/")
                {
                    if (!l.Real && !r.Real)
                    {
                        if (r.I == 0) throw new InvalidOperationException("division by zero");
                        l = CptValue.Int(l.I / r.I); // integer division truncates toward zero
                    }
                    else
                    {
                        double d = r.ToDouble();
                        if (d == 0) throw new InvalidOperationException("division by zero");
                        l = CptValue.RealV(l.ToDouble() / d);
                    }
                }
                else
                {
                    l = l.Real || r.Real
                        ? CptValue.RealV(l.ToDouble() * r.ToDouble())
                        : CptValue.Int(l.I * r.I);
                }
            }
            return l;
        }

        private CptValue ParseUnary()
        {
            if (IsOp("-")) { Eat(); CptValue a = ParseUnary(); return a.Real ? CptValue.RealV(-a.D) : CptValue.Int(-a.I); }
            if (IsOp("+")) { Eat(); return ParseUnary(); }
            if (IsOp("NOT"))
            {
                Eat();
                CptValue a = ParseUnary();
                return CptValue.Int(~a.ToInt());
            }
            return ParsePow();
        }

        private CptValue ParsePow()
        {
            CptValue l = ParsePrimary();
            while (IsOp("**"))
            {
                Eat();
                CptValue r = ParseUnary();
                double result = Math.Pow(l.ToDouble(), r.ToDouble());
                l = !l.Real && !r.Real && result == Math.Floor(result) && Math.Abs(result) < 9.2e18
                    ? CptValue.Int((long)result)
                    : CptValue.RealV(result);
            }
            return l;
        }

        private CptValue ParsePrimary()
        {
            if (IsOp("("))
            {
                Eat();
                CptValue v = ParseExpression();
                if (!IsOp(")")) throw new InvalidOperationException("missing )");
                Eat();
                return v;
            }
            if (_t[_p] == "#num") { CptValue v = _tv[_p]!.Value; _p++; return v; }
            if (_t[_p] == "#id")
            {
                string name = _op[_p];
                if (_p + 1 < _t.Length && _t[_p + 1] == "#op" && _op[_p + 1] == "(")
                {
                    _p += 2;
                    CptValue a = ParseExpression();
                    if (IsOp(",")) throw new InvalidOperationException("CPT functions take one operand");
                    if (!IsOp(")")) throw new InvalidOperationException("missing ) after function argument");
                    Eat();
                    return Function(MnemonicCompat.Normalize(name), a);
                }
                CptValue? resolved = _resolve(name);
                if (resolved == null) throw new InvalidOperationException($"unknown tag '{name}'");
                _p++;
                return resolved.Value;
            }
            throw new InvalidOperationException($"unexpected token '{_op[_p]}'");
        }

        private static CptValue Bitwise(CptValue a, CptValue b, Func<long, long, long> op) =>
            CptValue.Int(op(a.ToInt(), b.ToInt()));

        private static CptValue Function(string fn, CptValue a)
        {
            double d = a.ToDouble();
            switch (fn)
            {
                case "ABS": return a.Real ? CptValue.RealV(Math.Abs(d)) : CptValue.Int(Math.Abs(a.I));
                case "SIN": return CptValue.RealV(Math.Sin(d));
                case "COS": return CptValue.RealV(Math.Cos(d));
                case "TAN": return CptValue.RealV(Math.Tan(d));
                case "ACOS": return CptValue.RealV(Math.Acos(d));
                case "ASIN": return CptValue.RealV(Math.Asin(d));
                case "ATAN": return CptValue.RealV(Math.Atan(d));
                case "LN": return CptValue.RealV(Math.Log(d));
                case "LOG": return CptValue.RealV(Math.Log10(d));
                case "SQRT": return CptValue.RealV(Math.Sqrt(d));
                case "DEG": return CptValue.RealV(d * 180.0 / Math.PI);
                case "RAD": return CptValue.RealV(d * Math.PI / 180.0);
                case "TRUNC": return CptValue.Int((long)d); // truncates toward zero
                case "BCD_TO": // unpack BCD nibbles: 16#1234 -> 1234
                {
                    long v = a.I, r = 0, mult = 1;
                    while (v != 0) { r += (v & 0xF) * mult; mult *= 10; v >>= 4; }
                    return CptValue.Int(r);
                }
                case "TO_BCD": // pack decimal digits into nibbles: 1234 -> 16#1234
                {
                    long v = a.I, r = 0, mult = 1;
                    while (v != 0) { r += (v % 10) * mult; mult *= 16; v /= 10; }
                    return CptValue.Int(r);
                }
                default: throw new InvalidOperationException($"unknown function '{fn}'");
            }
        }
    }
}