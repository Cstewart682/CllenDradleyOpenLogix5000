namespace OpenLogix5000.Core.Model;

using System.Text;

/// <summary>One instruction found by <see cref="LadderSearch"/>, with the context needed to jump to
/// it (program / routine / rung) and the operands that matched the search term.</summary>
public sealed record CrossReferenceHit(
    string ProgramName,
    string RoutineName,
    int RungNumber,
    InstructionNode Node,
    IReadOnlyList<string> MatchedOperands);

/// <summary>
/// Read-only search / cross-reference over a project's ladder logic: finds every instruction whose
/// mnemonic or any operand references a search term. Matching is whole-word (case-insensitive), so
/// "Start" hits the operands "Start", "Start.Button" and "Start[0]" but not "StartButton" — the
/// behaviour a tag cross-reference needs. Backs the Find / cross-reference window.
/// </summary>
public static class LadderSearch
{
    public static List<CrossReferenceHit> Find(Project? project, string term)
    {
        var hits = new List<CrossReferenceHit>();
        if (project == null || string.IsNullOrWhiteSpace(term)) return hits;
        term = term.Trim();

        foreach (var program in project.Controller.AllPrograms)
            foreach (var routine in program.Routines)
            {
                if (routine.Ladder == null) continue;
                foreach (var rung in routine.Ladder.Rungs)
                    Walk(rung.Root, program.Name, routine.Name, rung.Number, term, hits);
            }
        return hits;
    }

    private static void Walk(RungNode? node, string program, string routine, int rungNumber,
        string term, List<CrossReferenceHit> hits)
    {
        switch (node)
        {
            case InstructionNode instr when instr.Instruction != null:
                var inst = instr.Instruction;
                var matched = inst.Operands.Where(o => MatchesWord(o, term)).ToList();
                if (matched.Count > 0 || MatchesWord(inst.Mnemonic, term))
                    hits.Add(new CrossReferenceHit(program, routine, rungNumber, instr, matched));
                break;
            case RungSequence seq:
                foreach (var e in seq.Elements) Walk(e, program, routine, rungNumber, term, hits);
                break;
            case RungParallel par:
                foreach (var b in par.Branches) Walk(b, program, routine, rungNumber, term, hits);
                break;
        }
    }

    /// <summary>Whole-word case-insensitive match: the term occurs in <paramref name="text"/>
    /// bounded by characters that cannot be part of a tag / instruction name.</summary>
    private static bool MatchesWord(string? text, string term)
    {
        if (string.IsNullOrEmpty(text)) return false;
        int start = 0;
        while ((start = text.IndexOf(term, start, StringComparison.OrdinalIgnoreCase)) >= 0)
        {
            int end = start + term.Length;
            bool leftOk = start == 0 || !IsWordChar(text[start - 1]);
            bool rightOk = end >= text.Length || !IsWordChar(text[end]);
            if (leftOk && rightOk) return true;
            start = end;
        }
        return false;
    }

    /// <summary>
    /// Replaces every whole-word occurrence of <paramref name="term"/> in instruction **operands**
    /// with <paramref name="replacement"/>; returns the number of operands changed. Mnemonics are
    /// never replaced. Whole-word + case-insensitive, mirroring <see cref="Find"/> — so replacing
    /// "Start" touches "Start" and "Start.Button" but not "StartButton".
    /// </summary>
    public static int ReplaceAll(Project? project, string term, string replacement)
    {
        if (project == null || string.IsNullOrWhiteSpace(term)) return 0;
        term = term.Trim();
        int count = 0;

        foreach (var program in project.Controller.AllPrograms)
            foreach (var routine in program.Routines)
            {
                if (routine.Ladder == null) continue;
                foreach (var rung in routine.Ladder.Rungs)
                    count += ReplaceWalk(rung.Root, term, replacement);
            }
        return count;
    }

    private static int ReplaceWalk(RungNode? node, string term, string replacement)
    {
        int count = 0;
        switch (node)
        {
            case InstructionNode instr when instr.Instruction != null:
                var inst = instr.Instruction;
                for (int i = 0; i < inst.Operands.Count; i++)
                {
                    string? replaced = ReplaceWords(inst.Operands[i], term, replacement);
                    if (replaced != null)
                    {
                        inst.Operands[i] = replaced;
                        count++;
                    }
                }
                break;
            case RungSequence seq:
                foreach (var e in seq.Elements) count += ReplaceWalk(e, term, replacement);
                break;
            case RungParallel par:
                foreach (var b in par.Branches) count += ReplaceWalk(b, term, replacement);
                break;
        }
        return count;
    }

    /// <summary>Replaces whole-word occurrences within one operand; null when nothing changed.</summary>
    private static string? ReplaceWords(string? text, string term, string replacement)
    {
        if (string.IsNullOrEmpty(text) || !MatchesWord(text, term)) return null;

        var sb = new StringBuilder(text.Length);
        int pos = 0;
        int changed = 0;
        while (pos < text.Length)
        {
            int idx = text.IndexOf(term, pos, StringComparison.OrdinalIgnoreCase);
            if (idx < 0)
            {
                sb.Append(text, pos, text.Length - pos);
                break;
            }
            int end = idx + term.Length;
            bool leftOk = idx == 0 || !IsWordChar(text[idx - 1]);
            bool rightOk = end >= text.Length || !IsWordChar(text[end]);
            if (leftOk && rightOk)
            {
                sb.Append(text, pos, idx - pos).Append(replacement);
                changed++;
            }
            else
            {
                sb.Append(text, pos, end - pos);
            }
            pos = end;
        }
        return changed > 0 ? sb.ToString() : null;
    }

    private static bool IsWordChar(char c) => char.IsLetterOrDigit(c) || c == '_';
}