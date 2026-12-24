using OpenLogix5000.Core.L5k;
using OpenLogix5000.Core.Model;

namespace OpenLogix5000.Core.Validation;

/// <summary>
/// The kind of difference a <see cref="ProjectCompare"/> entry describes. Studio 5000's project
/// compare/verify reports differences by category (controller, tasks, programs, routines, tags, data
/// types, AOIs, I/O); the category lets the UI group and filter the result.
/// </summary>
public enum CompareCategory
{
    Controller,
    Task,
    Program,
    Routine,
    Tag,
    DataType,
    AddOnInstruction,
    Io,
}

/// <summary>How two things differ. Studio distinguishes "only in A", "only in B" and "different".</summary>
public enum CompareDifference
{
    /// <summary>Present in project A but not B.</summary>
    OnlyInA,
    /// <summary>Present in project B but not A.</summary>
    OnlyInB,
    /// <summary>Present in both but not equal.</summary>
    Different,
}

/// <summary>One difference reported by <see cref="ProjectCompare"/>.</summary>
public sealed record CompareEntry(
    CompareCategory Category,
    CompareDifference Difference,
    string Path,
    string Detail);

/// <summary>
/// Project compare / verify — the offline equivalent of Studio 5000's "Compare" (project vs project)
/// and the project half of "Verify" (project vs the connected controller). Walks both projects'
/// controller settings, tasks, programs, routines, tags, user-defined data types, add-on instructions
/// and I/O configuration, and reports every structural difference.
///
/// Comparison rules (deliberately conservative, documented):
/// - Routines compare on language + canonical rung text (L5K serialization with normalized mnemonics)
///   or ST/SFC source, so cosmetic operand re-formatting does not report a false difference while a
///   real logic change does.
/// - Tags compare on declaration (name, data type, dimensions, alias, initial value, flags); current
///   runtime values are NOT compared (that is what online verify/monitor is for).
/// - Names are matched case-insensitively (Studio/Logix naming convention), reported with the A-side
///   spelling.
/// This is the project-vs-project core; a project-vs-PLC verify layers the connected controller's
/// uploaded state on top (see PlcTransferService) and is a separate, larger step.
/// </summary>
public static class ProjectCompare
{
    /// <summary>Update 68: the outcome of a verify — whether the two things matched plus the full
    /// difference list. Used by project-vs-PLC verify (PlcTransferService.VerifyAgainstPlc).</summary>
    public sealed record CompareResult(bool Matches, IReadOnlyList<CompareEntry> Differences);

    public static List<CompareEntry> Compare(Project a, Project b)
    {
        var diffs = new List<CompareEntry>();
        CompareController(a.Controller, b.Controller, diffs);
        CompareTasks(a.Controller, b.Controller, diffs);
        CompareDataTypes(a.Controller, b.Controller, diffs);
        CompareAois(a.Controller, b.Controller, diffs);
        CompareIo(a.Controller, b.Controller, diffs);
        return diffs;
    }

    // ---------- controller identity + project metadata ----------

    private static void CompareController(Controller a, Controller b, List<CompareEntry> diffs)
    {
        Cmp(diffs, CompareCategory.Controller, a.Name, b.Name, "controller name");
        Cmp(diffs, CompareCategory.Controller, a.CatalogNumber, b.CatalogNumber, "catalog number");
        Cmp(diffs, CompareCategory.Controller, a.Description, b.Description, "description");
        Cmp(diffs, CompareCategory.Controller, $"{a.MajorRevision}.{a.MinorRevision}", $"{b.MajorRevision}.{b.MinorRevision}", "firmware revision");
        Cmp(diffs, CompareCategory.Controller, a.Slot.ToString(), b.Slot.ToString(), "chassis slot");
        Cmp(diffs, CompareCategory.Controller, a.ChassisSize.ToString(), b.ChassisSize.ToString(), "chassis size");
        Cmp(diffs, CompareCategory.Controller, a.Keyswitch.ToString(), b.Keyswitch.ToString(), "keyswitch");
        Cmp(diffs, CompareCategory.Controller, a.EthernetAddress, b.EthernetAddress, "Ethernet address");
        Cmp(diffs, CompareCategory.Controller, a.IsSafety.ToString(), b.IsSafety.ToString(), "safety flag");

        Cmp(diffs, CompareCategory.Controller, a.Info.Name, b.Info.Name, "project name");
        Cmp(diffs, CompareCategory.Controller, a.Info.Description, b.Info.Description, "project description");
        Cmp(diffs, CompareCategory.Controller, a.Info.Author, b.Info.Author, "author");
        Cmp(diffs, CompareCategory.Controller, a.Info.Revision, b.Info.Revision, "project revision");
        Cmp(diffs, CompareCategory.Controller, a.Info.Notes ?? "", b.Info.Notes ?? "", "notes");
    }

    // ---------- tasks + programs + routines ----------

    private static void CompareTasks(Controller a, Controller b, List<CompareEntry> diffs)
    {
        foreach (var ta in a.Tasks.Order)
        {
            var tb = b.Tasks.Find(ta.Name);
            if (tb == null) { diffs.Add(new CompareEntry(CompareCategory.Task, CompareDifference.OnlyInA, $"Task:{ta.Name}", "task present only in A")); continue; }
            Cmp(diffs, CompareCategory.Task, ta.Type.ToString(), tb.Type.ToString(), $"Task:{ta.Name} type");
            Cmp(diffs, CompareCategory.Task, ta.RateMs.ToString(), tb.RateMs.ToString(), $"Task:{ta.Name} rate");
            Cmp(diffs, CompareCategory.Task, ta.Priority.ToString(), tb.Priority.ToString(), $"Task:{ta.Name} priority");
            Cmp(diffs, CompareCategory.Task, ta.WatchdogMs.ToString(), tb.WatchdogMs.ToString(), $"Task:{ta.Name} watchdog");
            Cmp(diffs, CompareCategory.Task, ta.InhibitTask.ToString(), tb.InhibitTask.ToString(), $"Task:{ta.Name} inhibit");
            Cmp(diffs, CompareCategory.Task, ta.Description, tb.Description, $"Task:{ta.Name} description");
            ComparePrograms(ta.Programs, tb.Programs, $"Task:{ta.Name}", diffs);
        }
        foreach (var tb in b.Tasks.Order)
            if (a.Tasks.Find(tb.Name) == null)
                diffs.Add(new CompareEntry(CompareCategory.Task, CompareDifference.OnlyInB, $"Task:{tb.Name}", "task present only in B"));
    }

    private static void ComparePrograms(ProgramCollection a, ProgramCollection b, string taskPath, List<CompareEntry> diffs)
    {
        foreach (var pa in a.Order)
        {
            var pb = b.Find(pa.Name);
            if (pb == null) { diffs.Add(new CompareEntry(CompareCategory.Program, CompareDifference.OnlyInA, $"{taskPath}/{pa.Name}", "program present only in A")); continue; }
            Cmp(diffs, CompareCategory.Program, pa.MainRoutineName, pb.MainRoutineName, $"Program:{pa.Name} main routine");
            Cmp(diffs, CompareCategory.Program, pa.Enabled.ToString(), pb.Enabled.ToString(), $"Program:{pa.Name} enabled");
            Cmp(diffs, CompareCategory.Program, pa.Description, pb.Description, $"Program:{pa.Name} description");
            CompareRoutines(pa.Routines, pb.Routines, $"Program:{pa.Name}", diffs);
            CompareTags(pa.Tags, pb.Tags, $"Program:{pa.Name}", diffs);
        }
        foreach (var pb in b.Order)
            if (a.Find(pb.Name) == null)
                diffs.Add(new CompareEntry(CompareCategory.Program, CompareDifference.OnlyInB, $"{taskPath}/{pb.Name}", "program present only in B"));
    }

    private static void CompareRoutines(RoutineCollection a, RoutineCollection b, string progPath, List<CompareEntry> diffs)
    {
        foreach (var ra in a.Order)
        {
            var rb = b.Find(ra.Name);
            if (rb == null) { diffs.Add(new CompareEntry(CompareCategory.Routine, CompareDifference.OnlyInA, $"{progPath}/{ra.Name}", "routine present only in A")); continue; }
            Cmp(diffs, CompareCategory.Routine, ra.Language.ToString(), rb.Language.ToString(), $"Routine:{progPath}/{ra.Name} language");
            Cmp(diffs, CompareCategory.Routine, ra.Description, rb.Description, $"Routine:{progPath}/{ra.Name} description");
            Cmp(diffs, CompareCategory.Routine, ra.Protected.ToString(), rb.Protected.ToString(), $"Routine:{progPath}/{ra.Name} protected");
            var bodyA = RoutineBody(ra);
            var bodyB = RoutineBody(rb);
            if (!string.Equals(bodyA, bodyB, StringComparison.Ordinal))
                diffs.Add(new CompareEntry(CompareCategory.Routine, CompareDifference.Different, $"Routine:{progPath}/{ra.Name}", "logic differs"));
        }
        foreach (var rb in b.Order)
            if (a.Find(rb.Name) == null)
                diffs.Add(new CompareEntry(CompareCategory.Routine, CompareDifference.OnlyInB, $"{progPath}/{rb.Name}", "routine present only in B"));
    }

    // ---------- tags ----------

    private static void CompareTags(TagCollection a, TagCollection b, string scopePath, List<CompareEntry> diffs)
    {
        foreach (var ta in a.Order)
        {
            var tb = b.Find(ta.Name);
            if (tb == null) { diffs.Add(new CompareEntry(CompareCategory.Tag, CompareDifference.OnlyInA, $"{scopePath}:{ta.Name}", "tag present only in A")); continue; }
            var declA = TagDeclaration(ta);
            var declB = TagDeclaration(tb);
            if (!string.Equals(declA, declB, StringComparison.Ordinal))
                diffs.Add(new CompareEntry(CompareCategory.Tag, CompareDifference.Different, $"{scopePath}:{ta.Name}", $"declaration differs (A: {declA} | B: {declB})"));
        }
        foreach (var tb in b.Order)
            if (a.Find(tb.Name) == null)
                diffs.Add(new CompareEntry(CompareCategory.Tag, CompareDifference.OnlyInB, $"{scopePath}:{tb.Name}", "tag present only in B"));
    }

    private static string TagDeclaration(Tag t)
    {
        var dims = t.Dimensions.Length == 0 ? "" : "[" + string.Join(",", t.Dimensions) + "]";
        var alias = string.IsNullOrEmpty(t.AliasFor) ? "" : $" alias={t.AliasFor}";
        return $"{t.DataTypeName}{dims} init='{t.InitialValue}'{alias} perm={t.Permanent} ext={t.ExternalAccess}";
    }

    // ---------- data types + AOIs ----------

    private static void CompareDataTypes(Controller a, Controller b, List<CompareEntry> diffs)
    {
        foreach (var da in a.DataTypes.Order)
        {
            var db = b.DataTypes.Find(da.Name);
            if (db == null) { diffs.Add(new CompareEntry(CompareCategory.DataType, CompareDifference.OnlyInA, $"DataType:{da.Name}", "UDT present only in A")); continue; }
            Cmp(diffs, CompareCategory.DataType, da.Members.Count.ToString(), db.Members.Count.ToString(), $"DataType:{da.Name} member count");
            Cmp(diffs, CompareCategory.DataType, da.Description, db.Description, $"DataType:{da.Name} description");
            if (da.Members.Count == db.Members.Count)
            {
                for (int i = 0; i < da.Members.Count; i++)
                {
                    var ma = da.Members[i];
                    var mb = db.Members[i];
                    Cmp(diffs, CompareCategory.DataType, $"{ma.Name}:{ma.DataTypeName}", $"{mb.Name}:{mb.DataTypeName}", $"DataType:{da.Name} member[{i}]");
                }
            }
        }
        foreach (var db in b.DataTypes.Order)
            if (a.DataTypes.Find(db.Name) == null)
                diffs.Add(new CompareEntry(CompareCategory.DataType, CompareDifference.OnlyInB, $"DataType:{db.Name}", "UDT present only in B"));
    }

    private static void CompareAois(Controller a, Controller b, List<CompareEntry> diffs)
    {
        foreach (var aa in a.AddOnInstructions.Order)
        {
            var ab = b.AddOnInstructions.Find(aa.Name);
            if (ab == null) { diffs.Add(new CompareEntry(CompareCategory.AddOnInstruction, CompareDifference.OnlyInA, $"AOI:{aa.Name}", "AOI present only in A")); continue; }
            Cmp(diffs, CompareCategory.AddOnInstruction, $"{aa.RevisionMajor}.{aa.RevisionMinor}", $"{ab.RevisionMajor}.{ab.RevisionMinor}", $"AOI:{aa.Name} revision");
            Cmp(diffs, CompareCategory.AddOnInstruction, aa.Description, ab.Description, $"AOI:{aa.Name} description");
            Cmp(diffs, CompareCategory.AddOnInstruction, aa.Parameters.Count.ToString(), ab.Parameters.Count.ToString(), $"AOI:{aa.Name} parameter count");
            CompareRoutines(aa.Routines, ab.Routines, $"AOI:{aa.Name}", diffs);
        }
        foreach (var ab in b.AddOnInstructions.Order)
            if (a.AddOnInstructions.Find(ab.Name) == null)
                diffs.Add(new CompareEntry(CompareCategory.AddOnInstruction, CompareDifference.OnlyInB, $"AOI:{ab.Name}", "AOI present only in B"));
    }

    // ---------- I/O ----------

    private static void CompareIo(Controller a, Controller b, List<CompareEntry> diffs)
    {
        CompareModules(a.Io.LocalModules, b.Io.LocalModules, "Io", diffs);
        CompareModules(a.Io.ExpansionInterfaces, b.Io.ExpansionInterfaces, "Io/Expansion", diffs);
    }

    private static void CompareModules(System.Collections.Generic.IReadOnlyList<IoModule> a, System.Collections.Generic.IReadOnlyList<IoModule> b, string path, List<CompareEntry> diffs)
    {
        // Match by module name when present, else by catalog+slot.
        foreach (var ma in a)
        {
            var key = !string.IsNullOrEmpty(ma.ModuleName) ? ma.ModuleName : $"{ma.CatalogNumber}@{ma.Slot}";
            var mb = b.FirstOrDefault(x => (!string.IsNullOrEmpty(x.ModuleName) ? x.ModuleName : $"{x.CatalogNumber}@{x.Slot}") == key);
            if (mb == null) { diffs.Add(new CompareEntry(CompareCategory.Io, CompareDifference.OnlyInA, $"{path}/{key}", "module present only in A")); continue; }
            Cmp(diffs, CompareCategory.Io, ma.CatalogNumber, mb.CatalogNumber, $"Module:{key} catalog");
            Cmp(diffs, CompareCategory.Io, ma.Slot.ToString(), mb.Slot.ToString(), $"Module:{key} slot");
            Cmp(diffs, CompareCategory.Io, ma.Description ?? "", mb.Description ?? "", $"Module:{key} description");
            CompareModules(ma.Children, mb.Children, $"{path}/{key}", diffs);
        }
        foreach (var mb in b)
        {
            var key = !string.IsNullOrEmpty(mb.ModuleName) ? mb.ModuleName : $"{mb.CatalogNumber}@{mb.Slot}";
            if (a.All(x => (!string.IsNullOrEmpty(x.ModuleName) ? x.ModuleName : $"{x.CatalogNumber}@{x.Slot}") != key))
                diffs.Add(new CompareEntry(CompareCategory.Io, CompareDifference.OnlyInB, $"{path}/{key}", "module present only in B"));
        }
    }

    // ---------- helpers ----------

    private static void Cmp(List<CompareEntry> diffs, CompareCategory cat, string va, string vb, string path)
    {
        if (!string.Equals(va ?? "", vb ?? "", StringComparison.Ordinal))
            diffs.Add(new CompareEntry(cat, CompareDifference.Different, path, $"A='{va}' B='{vb}'"));
    }

    /// <summary>Canonical body text of a routine for comparison: ladder rungs serialized with normalized
    /// mnemonics, or the ST/SFC source. Cosmetic operand re-formatting therefore does not differ.</summary>
    private static string RoutineBody(Routine r)
    {
        if (r.Ladder != null)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var rung in r.Ladder.Rungs)
            {
                sb.Append(rung.Number).Append(':');
                sb.Append(CanonicalRung(rung.Root)).Append('\n');
            }
            return sb.ToString();
        }
        return r.TextSource ?? "";
    }

    private static string CanonicalRung(RungNode root) =>
        MnemonicCompat.Normalize(L5kRungText.SerializeRung(root));
}