using System.Text;
using OpenLogix5000.Core.Model;

namespace OpenLogix5000.Core.L5k;

/// <summary>Raised when rung text cannot be parsed. Carries the character position.</summary>
public sealed class L5kParseException : Exception
{
    public int Position { get; }

    public L5kParseException(string message, int position)
        : base($"{message} (at char {position})")
    {
        Position = position;
    }
}

/// <summary>
/// L5K "neutral text" rung parser/serializer — the format Studio 5000 stores ladder logic in
/// inside &lt;Rung&gt;/&lt;Text&gt; (see docs\L5X_SCHEMA.md §6.3).
///
/// Grammar (as observed in real exports):
///   rung      := sequence ';'
///   sequence  := element*                      (series: concatenated, empty allowed)
///   element   := instruction | branchGroup
///   branchGroup := '[' branch { ',' branch } ']'   (parallel branches)
///   branch    := sequence
///   instruction := MNEMONIC '(' [ operand { ',' operand } ] ')'
///   operand   := raw text up to the next top-level ',' (tag refs, immediates, literals, '?')
///
/// Operand text is captured VERBATIM (trimmed) so round-trips preserve Studio's exact operand
/// strings (16#hex literals, '$HH' strings, member paths, module paths, '?'). Whitespace between
/// structural tokens is insignificant and normalized away on serialize; comments ('//' and
/// '/* */') are skipped and not preserved (documented limitation).
/// </summary>
public static class L5kRungText
{
    /// <summary>Parse one rung's text into a condition tree. The returned root is always a
    /// RungSequence (possibly empty, which represents an empty rung / ";").</summary>
    public static RungNode ParseRung(string text)
    {
        if (text == null) throw new ArgumentNullException(nameof(text));
        var parser = new Parser(text);
        var seq = parser.ParseSequence(stopAtBranchBoundary: false);
        parser.ExpectEndOfRung();
        return seq;
    }

    /// <summary>Serialize a condition tree back to canonical L5K text (including the ';' terminator).</summary>
    public static string SerializeRung(RungNode root)
    {
        var sb = new StringBuilder();
        SerializeNode(root, sb, topLevel: true);
        if (sb.Length == 0) return ";"; // L5Sharp convention for an empty rung
        sb.Append(';');
        return sb.ToString();
    }

    /// <summary>True when the text parses cleanly (used by validators/importers).</summary>
    public static bool CanParse(string text, out string? error)
    {
        try
        {
            ParseRung(text);
            error = null;
            return true;
        }
        catch (L5kParseException ex)
        {
            error = ex.Message;
            return false;
        }
    }

    private static void SerializeNode(RungNode node, StringBuilder sb, bool topLevel)
    {
        switch (node)
        {
            case RungSequence seq:
                foreach (var el in seq.Elements) SerializeNode(el, sb, topLevel);
                break;

            case RungParallel par:
                sb.Append('[');
                for (int i = 0; i < par.Branches.Count; i++)
                {
                    if (i > 0) sb.Append(',');
                    SerializeNode(par.Branches[i], sb, topLevel: false);
                }
                sb.Append(']');
                break;

            case InstructionNode ins:
                sb.Append(ins.Instruction.Mnemonic);
                sb.Append('(');
                for (int i = 0; i < ins.Instruction.Operands.Count; i++)
                {
                    if (i > 0) sb.Append(',');
                    sb.Append(ins.Instruction.Operands[i]);
                }
                sb.Append(')');
                break;

            default:
                throw new NotSupportedException($"Unknown rung node type '{node.GetType().Name}'.");
        }
    }

    // ---------- tokenizer/parser ----------

    private enum TokenKind
    {
        Ident,      // instruction mnemonic
        OpenParen,
        CloseParen,
        OpenBracket,
        CloseBracket,
        Comma,
        Semicolon,
        End,
    }

    private readonly struct Token
    {
        public TokenKind Kind { get; init; }
        public string Text { get; init; }
        public int Pos { get; init; }
    }

    private sealed class Parser
    {
        private readonly string _src;
        private int _i;

        public Parser(string src)
        {
            _src = src;
        }

        /// <summary>Parse a series chain. Stops at ']', ',' (branch boundary) or ';' / end.</summary>
        public RungSequence ParseSequence(bool stopAtBranchBoundary)
        {
            var seq = new RungSequence();
            while (true)
            {
                SkipWhitespaceAndComments();
                if (_i >= _src.Length) break;
                char c = _src[_i];

                if (c == ']')
                {
                    if (stopAtBranchBoundary) break;
                    throw new L5kParseException("Unexpected ']'", _i);
                }
                if (c == ',')
                {
                    if (stopAtBranchBoundary) break;
                    throw new L5kParseException("Unexpected ','", _i);
                }
                if (c == ';') break; // end of rung (handled by caller)
                if (c == ')')
                {
                    if (stopAtBranchBoundary) break;
                    throw new L5kParseException("Unexpected ')'", _i);
                }

                if (c == '[')
                {
                    seq.Elements.Add(ParseBranchGroup());
                    continue;
                }

                if (IsIdentStart(c))
                {
                    seq.Elements.Add(ParseInstruction());
                    continue;
                }

                throw new L5kParseException($"Unexpected character '{c}'", _i);
            }
            return seq;
        }

        private RungParallel ParseBranchGroup()
        {
            // current char is '['
            var openPos = _i;
            _i++; // consume '['
            var group = new RungParallel();
            while (true)
            {
                SkipWhitespaceAndComments();
                if (_i >= _src.Length)
                    throw new L5kParseException("Unterminated branch group '['", openPos);

                if (_src[_i] == ']')
                {
                    _i++;
                    return group;
                }

                var branch = ParseSequence(stopAtBranchBoundary: true);
                // A branch must contain at least one element.
                if (branch.Elements.Count == 0)
                    throw new L5kParseException("Empty branch in branch group", _i);
                group.Branches.Add(branch);

                SkipWhitespaceAndComments();
                if (_i >= _src.Length)
                    throw new L5kParseException("Unterminated branch group '['", openPos);
                if (_src[_i] == ',')
                {
                    _i++;
                    continue;
                }
                if (_src[_i] == ']')
                {
                    _i++;
                    return group;
                }
                throw new L5kParseException($"Expected ',' or ']' in branch group, found '{_src[_i]}'", _i);
            }
        }

        private RungNode ParseInstruction()
        {
            var mnemonic = ReadIdentifier();
            SkipWhitespaceAndComments();
            if (_i >= _src.Length || _src[_i] != '(')
                throw new L5kParseException($"Instruction '{mnemonic}' missing '('", _i);
            _i++; // consume '('

            var ins = new InstructionNode { Instruction = new InstructionInstance { Mnemonic = MnemonicCompat.Normalize(mnemonic) } };

            SkipWhitespaceAndComments();
            if (_i < _src.Length && _src[_i] == ')')
            {
                _i++;
                return ins;
            }

            // Raw operand capture: scan to the matching ')' tracking (), [] and ' quotes;
            // split on top-level commas. Operand text preserved verbatim (trimmed).
            int depth = 0;
            int segStart = _i;
            bool inString = false;
            while (_i < _src.Length)
            {
                char c = _src[_i];
                if (inString)
                {
                    if (c == '\'') inString = false;
                    _i++;
                    continue;
                }
                switch (c)
                {
                    case '\'':
                        inString = true;
                        _i++;
                        break;
                    case '(':
                    case '[':
                        depth++;
                        _i++;
                        break;
                    case ')':
                    case ']':
                        if (depth == 0 && c == ')')
                        {
                            // end of operand list — capture trailing operand
                            AddOperand(ins, _src.AsSpan(segStart, _i - segStart));
                            _i++;
                            return ins;
                        }
                        depth--;
                        _i++;
                        break;
                    case ',':
                        if (depth == 0)
                        {
                            AddOperand(ins, _src.AsSpan(segStart, _i - segStart));
                            _i++;
                            segStart = _i;
                        }
                        else _i++;
                        break;
                    default:
                        _i++;
                        break;
                }
            }
            throw new L5kParseException($"Unterminated operand list for '{mnemonic}'", segStart);
        }

        private static void AddOperand(InstructionNode ins, ReadOnlySpan<char> raw)
        {
            var text = raw.ToString().Trim();
            ins.Instruction.Operands.Add(text);
        }

        public void ExpectEndOfRung()
        {
            SkipWhitespaceAndComments();
            if (_i < _src.Length && _src[_i] == ';') _i++;
            SkipWhitespaceAndComments();
            if (_i < _src.Length)
                throw new L5kParseException($"Trailing content after rung end: '{_src[_i]}'", _i);
        }

        private string ReadIdentifier()
        {
            int start = _i;
            while (_i < _src.Length && IsIdentPart(_src[_i])) _i++;
            if (_i == start) throw new L5kParseException("Expected identifier", _i);
            return _src[start.._i];
        }

        private void SkipWhitespaceAndComments()
        {
            while (_i < _src.Length)
            {
                char c = _src[_i];
                if (char.IsWhiteSpace(c))
                {
                    _i++;
                    continue;
                }
                if (c == '/' && _i + 1 < _src.Length)
                {
                    char n = _src[_i + 1];
                    if (n == '/')
                    {
                        // line comment
                        while (_i < _src.Length && _src[_i] != '\n') _i++;
                        continue;
                    }
                    if (n == '*')
                    {
                        _i += 2;
                        int end = _src.IndexOf("*/", _i, StringComparison.Ordinal);
                        if (end < 0) throw new L5kParseException("Unterminated /* comment", _i);
                        _i = end + 2;
                        continue;
                    }
                }
                break;
            }
        }

        private static bool IsIdentStart(char c) => char.IsLetter(c) || c == '_';
        private static bool IsIdentPart(char c) => char.IsLetterOrDigit(c) || c == '_';
    }
}