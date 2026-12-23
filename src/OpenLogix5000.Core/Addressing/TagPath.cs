using System.Text;

namespace OpenLogix5000.Core.Addressing;

/// <summary>
/// Parsed Studio 5000 tag reference. Grammar (subset accepted by the editor; unknown tails are
/// kept verbatim so nothing is lost on round-trip):
///
///   ref        := [ "Program:" programName "." | programName ":" ] path
///   path       := name segment*
///   segment    := "." member | "[" indices "]" | "." bitIndex
///   indices    := int { "," int }
///
/// Examples: "MotorStart", "Program:Seq1.StepCounter", "Tank.Level[2]", "MyDINT.5" (bit 5),
/// "TON10.TT", "MyUDT.Member.SubMember[1,2]".
/// </summary>
public sealed class TagPath
{
    /// <summary>Owning program when the reference is program-qualified ("Program:X." or "X:"). Empty = controller scope.</summary>
    public string ProgramName { get; private set; } = "";

    /// <summary>Root tag name (first identifier).</summary>
    public string RootName { get; private set; } = "";

    /// <summary>Ordered segments after the root: members, array indices and bit selectors.</summary>
    public List<PathSegment> Segments { get; } = new();

    /// <summary>True when the source text carried a program qualifier.</summary>
    public bool WasQualified { get; private set; }

    public sealed class PathSegment
    {
        public PathSegmentKind Kind { get; init; }
        public string Name { get; init; } = "";
        public int[] Indices { get; init; } = Array.Empty<int>();
        public int Bit { get; init; }

        public override string ToString() => Kind switch
        {
            PathSegmentKind.Member => "." + Name,
            PathSegmentKind.Array => "[" + string.Join(",", Indices) + "]",
            PathSegmentKind.Bit => "." + Bit,
            _ => "?",
        };
    }

    public enum PathSegmentKind
    {
        Member,
        Array,
        Bit,
    }

    /// <summary>Parse a tag reference. Never throws on odd input: unparseable tails land in RawRemainder.</summary>
    public static TagPath Parse(string text)
    {
        var p = new TagPath();
        if (string.IsNullOrWhiteSpace(text)) return p;
        text = text.Trim();

        // Program qualifier: "Program:Name." or "Name:" (Name: form only when the colon is followed by a tag-ish char).
        var work = text;
        if (work.StartsWith("Program:", StringComparison.OrdinalIgnoreCase))
        {
            p.WasQualified = true;
            work = work["Program:".Length..];
            int dot = work.IndexOf('.');
            if (dot < 0)
            {
                p.ProgramName = work;
                return Finish(p, "");
            }
            p.ProgramName = work[..dot];
            work = work[(dot + 1)..];
        }
        else
        {
            int colon = work.IndexOf(':');
            if (colon > 0 && IsIdentChar(work[colon + 1]) && !work.Contains("::"))
            {
                // "Prog:Tag" legacy qualification
                p.WasQualified = true;
                p.ProgramName = work[..colon];
                work = work[(colon + 1)..];
            }
        }

        return Finish(p, work);
    }

    private static TagPath Finish(TagPath p, string work)
    {
        if (work.Length == 0) return p;
        if (!IsIdentStart(work[0]))
        {
            p.RawRemainder = work;
            return p;
        }

        var sb = new StringBuilder();
        int i = 0;
        while (i < work.Length && IsIdentChar(work[i]))
        {
            sb.Append(work[i]);
            i++;
        }
        p.RootName = sb.ToString();

        while (i < work.Length)
        {
            char c = work[i];
            if (c == '.')
            {
                // numeric tail => bit selector; otherwise member
                int j = i + 1;
                int k = j;
                while (k < work.Length && char.IsDigit(work[k])) k++;
                if (k > j && (k == work.Length || work[k] == '.' || work[k] == '['))
                {
                    if (int.TryParse(work.AsSpan(j, k - j), out int bit))
                    {
                        p.Segments.Add(new TagPath.PathSegment { Kind = PathSegmentKind.Bit, Bit = bit });
                        i = k;
                        continue;
                    }
                }
                // member name
                var mb = new StringBuilder();
                k = j;
                while (k < work.Length && IsIdentChar(work[k]))
                {
                    mb.Append(work[k]);
                    k++;
                }
                if (mb.Length == 0)
                {
                    p.RawRemainder = work[i..];
                    return p;
                }
                p.Segments.Add(new TagPath.PathSegment { Kind = PathSegmentKind.Member, Name = mb.ToString() });
                i = k;
            }
            else if (c == '[')
            {
                int close = work.IndexOf(']', i);
                if (close < 0)
                {
                    p.RawRemainder = work[i..];
                    return p;
                }
                string inner = work[(i + 1)..close];
                var parts = inner.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
                var indices = new int[parts.Length];
                bool ok = parts.Length > 0;
                for (int d = 0; d < parts.Length && ok; d++) ok = int.TryParse(parts[d], out indices[d]);
                if (!ok)
                {
                    p.RawRemainder = work[i..];
                    return p;
                }
                p.Segments.Add(new TagPath.PathSegment { Kind = PathSegmentKind.Array, Indices = indices });
                i = close + 1;
            }
            else
            {
                p.RawRemainder = work[i..];
                return p;
            }
        }
        return p;
    }

    /// <summary>Unparseable tail kept verbatim (round-trip fidelity).</summary>
    public string RawRemainder { get; private set; } = "";

    /// <summary>Rebuild the canonical reference text (loses nothing that parsed).</summary>
    public override string ToString()
    {
        var sb = new StringBuilder();
        if (WasQualified) sb.Append("Program:").Append(ProgramName).Append('.');
        sb.Append(RootName);
        foreach (var s in Segments) sb.Append(s);
        if (RawRemainder.Length > 0) sb.Append(RawRemainder);
        return sb.ToString();
    }

    /// <summary>True when the path addresses exactly a root tag (no segments, no qualifier).</summary>
    public bool IsSimpleRoot => !WasQualified && Segments.Count == 0 && RawRemainder.Length == 0;

    private static bool IsIdentStart(char c) => char.IsLetter(c) || c == '_' || (c >= 0x80);
    private static bool IsIdentChar(char c) => char.IsLetterOrDigit(c) || c == '_' || (c >= 0x80);
}

/// <summary>Resolves a TagPath against a project's tag database (controller + optional program scope).</summary>
public static class TagResolver
{
    /// <summary>
    /// Resolve a path to (scope tags, root tag). Returns null when the root tag does not exist.
    /// Program-qualified paths resolve in the named program's scope; unqualified paths try the
    /// given program scope first, then controller scope (Studio's scoping rules, simplified).
    /// </summary>
    public static ResolvedTag? Resolve(Model.Project project, TagPath path, string? inProgram = null)
    {
        if (path.RootName.Length == 0) return null;

        Model.TagCollection? scope = null;
        if (path.WasQualified)
        {
            var program = project.Controller.FindProgram(path.ProgramName);
            if (program == null) return null;
            scope = program.Tags;
        }
        else if (inProgram != null)
        {
            var program = project.Controller.FindProgram(inProgram);
            scope = program?.Tags;
        }

        var tag = scope?.Find(path.RootName) ?? project.Controller.ControllerTags.Find(path.RootName);
        if (tag == null) return null;
        return new ResolvedTag(tag, scope == project.Controller.ControllerTags ? Model.TagScope.Controller : Model.TagScope.Program, path);
    }

    public sealed class ResolvedTag
    {
        public ResolvedTag(Model.Tag tag, Model.TagScope scope, TagPath path)
        {
            Tag = tag;
            Scope = scope;
            Path = path;
        }

        public Model.Tag Tag { get; }
        public Model.TagScope Scope { get; }
        public TagPath Path { get; }

        /// <summary>Canonical display path for messages/comm.</summary>
        public string DisplayPath =>
            (Scope == Model.TagScope.Program && Path.WasQualified == false ? "" : "") + Path.ToString();
    }
}