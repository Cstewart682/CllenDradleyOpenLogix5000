using System.Text.RegularExpressions;
using OpenLogix5000.Core.Model;

namespace OpenLogix5000.Core.Acd;

/// <summary>
/// Parses an FBD routine body from the SbRegion "REGION NT" neutral-text lines captured by
/// <see cref="AcdRungSource"/> (Update 76). The neutral text is a linear sequence of instruction
/// calls — <c>Mnemonic(arg, arg)</c> — interleaved with structural markers (<c>start_block</c>,
/// <c>end_block</c>, <c>ATI</c>) that carry no block of their own. Each real instruction becomes an
/// <see cref="FbdBlock"/> in evaluation order (list order is the evaluation order, per the model's
/// contract). Pin-level wiring is not recoverable from this representation, so
/// <see cref="FbdContent.Wires"/> stays empty; this is a best-effort import (docs\ACD_RE.md §8.7).
/// </summary>
internal static class AcdFbdText
{
    // Instruction call: a mnemonic identifier immediately followed by a parenthesised argument list.
    private static readonly Regex Instruction =
        new(@"([A-Za-z_][A-Za-z0-9_]*)\(([^)]*)\)", RegexOptions.Compiled);

    // Structural markers that frame a diagram/block but are not blocks themselves.
    private static readonly HashSet<string> Structural =
        new(StringComparer.Ordinal) { "start_block", "end_block", "ATI" };

    /// <summary>Build FBD content from the region's neutral-text lines; null when nothing parses.</summary>
    public static FbdContent? Parse(List<string> regionTextLines)
    {
        var fbd = new FbdContent();
        foreach (string line in regionTextLines)
        {
            foreach (Match m in Instruction.Matches(line))
            {
                string mnemonic = m.Groups[1].Value;
                if (Structural.Contains(mnemonic)) continue;
                var block = new FbdBlock
                {
                    Id = fbd.Blocks.Count + 1,
                    X = 0,
                    Y = fbd.Blocks.Count * 50,
                    Mnemonic = mnemonic,
                };
                string args = m.Groups[2].Value;
                if (args.Length > 0)
                    foreach (string operand in args.Split(','))
                    {
                        string trimmed = operand.Trim();
                        if (trimmed.Length > 0) block.Operands.Add(trimmed);
                    }
                fbd.Blocks.Add(block);
            }
        }
        return fbd.Blocks.Count > 0 ? fbd : null;
    }
}