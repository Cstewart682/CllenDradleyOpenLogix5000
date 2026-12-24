using System.Globalization;
using System.Xml.Linq;
using OpenLogix5000.Core.Model;
using Task = OpenLogix5000.Core.Model.Task;

namespace OpenLogix5000.Core.Acd;

/// <summary>
/// Reads an .ACD project file into the Studio 5000 project model: container → Comps.Dat
/// component graph → RxGeneric object bodies → tasks / programs / routines / tags / UDTs / AOIs.
/// </summary>
public static class AcdReader
{
    /// <summary>Read an .ACD file from disk.</summary>
    public static AcdReadResult Read(string path) => AcdReadResult.Read(path);

    /// <summary>Read an .ACD container.</summary>
    public static AcdReadResult Read(AcdArchive archive) => AcdReadResult.Read(archive);
}

/// <summary>
/// Result of reading an .ACD project file: the populated <see cref="Project"/> model plus the
/// underlying archive/component database and any non-fatal warnings (skipped tags, synthesized
/// controllers, unparsed records).
/// </summary>
public sealed class AcdReadResult
{
    internal AcdReadResult(Project project, AcdArchive archive, AcdCompsFile? comps, List<string> warnings)
    {
        Project = project;
        Archive = archive;
        Comps = comps;
        Warnings = warnings;
    }

    /// <summary>The populated project model.</summary>
    public Project Project { get; }

    /// <summary>The source container (entries remain available for further parsing, e.g. Comments.Dat).</summary>
    public AcdArchive Archive { get; }

    /// <summary>Parsed component database, or null when Comps.Dat was absent/unreadable.</summary>
    public AcdCompsFile? Comps { get; }

    /// <summary>Non-fatal issues encountered while reading (skipped records, fallbacks used).</summary>
    public IReadOnlyList<string> Warnings { get; }

    /// <summary>Read an .ACD file from disk.</summary>
    public static AcdReadResult Read(string path) => Read(AcdArchive.Load(path));

    /// <summary>Read an .ACD container.</summary>
    public static AcdReadResult Read(AcdArchive archive)
    {
        var warnings = new List<string>();
        AcdCompsFile? comps = null;
        var compsEntry = archive["Comps.Dat"];
        if (compsEntry != null)
        {
            try
            {
                comps = AcdCompsFile.Parse(compsEntry.Data);
            }
            catch (Exception ex)
            {
                warnings.Add($"Comps.Dat parse failed: {ex.Message}");
            }
        }
        else
        {
            warnings.Add("Comps.Dat not present in archive.");
        }

        var project = new Project();
        if (comps != null) Populate(project, archive, comps, warnings);
        return new AcdReadResult(project, archive, comps, warnings);
    }

    // ---------- component-tree population ----------

    private static void Populate(Project project, AcdArchive archive, AcdCompsFile comps, List<string> warnings)
    {
        var controller = project.Controller;
        QuickInfo? quickInfo = ReadQuickInfo(archive, warnings);

        // --- Controller record: top-level leaf object, in stream order. Redundancy-stripped
        // samples may lack it; fall back to the dangling parent id referenced by
        // RxControllerCollection + QuickInfo.XML.
        AcdComponentRecord? ctrlRecord = null;
        foreach (var r in comps.Records)
        {
            if (r.ParentId == 0 && r.IsLeaf) { ctrlRecord = r; break; }
        }
        uint controllerId;
        if (ctrlRecord != null)
        {
            controllerId = ctrlRecord.ObjectId;
            if (!string.IsNullOrWhiteSpace(ctrlRecord.Name)) controller.Name = ctrlRecord.Name;
        }
        else
        {
            var ctrlCollection = FindAnyCollection(comps, "RxControllerCollection");
            controllerId = ctrlCollection?.ParentId ?? 0;
            warnings.Add("No root controller record in Comps.Dat (redundancy-stripped file?); synthesized from QuickInfo.");
        }
        if (quickInfo != null)
        {
            if (ctrlRecord == null || string.IsNullOrWhiteSpace(controller.Name)) controller.Name = quickInfo.Name;
            controller.Info.Description = quickInfo.Description;
            controller.CatalogNumber = AcdCatalog.Lookup(quickInfo.VendorId, quickInfo.ProductType, quickInfo.ProductCode)
                                       ?? controller.CatalogNumber;
            if (quickInfo.MajorRevision >= 0) controller.MajorRevision = quickInfo.MajorRevision;
            if (quickInfo.MinorRevision >= 0) controller.MinorRevision = quickInfo.MinorRevision;
        }
        if (string.IsNullOrWhiteSpace(controller.Name)) controller.Name = "Controller";
        controller.Info.Name = controller.Name;

        var rxByObject = ParseRxRecords(comps, warnings);

        // Rung-level logic (Region Map + SbRegion.Dat) — resolved once, shared by all routines.
        var rungSource = AcdRungSource.Build(archive, comps, warnings);

        // Rung comments (Comments.Dat) — resolved once, shared by all routines.
        var commentSource = AcdCommentSource.Build(archive, warnings);

        // Routine → logic-region linkage (RegnLink.Dat) — resolved once, shared by all routines.
        // Non-ladder (FBD/ST/SFC) routine bodies hang off the region whose RegnLink.Dat node record
        // follows the routine's own node record (Update 76; docs\ACD_RE.md §8.7).
        var regionLink = AcdRegionLinkSource.Build(archive, warnings);

        // Controller extended attributes: creation/modification timestamps (FILETIME, 100ns from 1601).
        if (ctrlRecord != null && rxByObject.TryGetValue(ctrlRecord.ObjectId, out var ctrlRx))
        {
            if (ctrlRx.TryGetAttribute(0x65, out var created) && created.Length >= 8)
                controller.Info.Created = FromFileTime(BitConverter.ToInt64(created, 0));
            if (ctrlRx.TryGetAttribute(0x66, out var modified) && modified.Length >= 8)
                controller.Info.Modified = FromFileTime(BitConverter.ToInt64(modified, 0));
        }

        // --- Programs first (tasks reference them by comment id).
        var programs = new List<Program>();
        var commentIdToProgram = new Dictionary<ushort, Program>();
        var progCollection = comps.FindCollection(controllerId, "RxProgramCollection");
        if (progCollection != null)
        {
            foreach (var child in comps.ChildrenOf(progCollection.ObjectId).Where(c => c.IsLeaf))
            {
                var program = BuildProgram(comps, rxByObject, rungSource, regionLink, commentSource, child, warnings);
                programs.Add(program);
                if (rxByObject.TryGetValue(child.ObjectId, out var rx) && rx.CommentId != 0)
                    commentIdToProgram[rx.CommentId] = program;
            }
        }

        // --- Tasks: RxTaskCollection children. Task records schedule programs by comment id.
        Task? firstTask = null;
        var taskCollection = comps.FindCollection(controllerId, "RxTaskCollection");
        if (taskCollection != null)
        {
            foreach (var child in comps.ChildrenOf(taskCollection.ObjectId).Where(c => c.IsLeaf))
            {
                var task = BuildTask(comps, rxByObject, child, commentIdToProgram, programs, warnings);
                controller.Tasks.Add(task);
                firstTask ??= task;
            }
        }
        if (firstTask == null)
        {
            firstTask = new Task { Name = "MainTask" };
            controller.Tasks.Add(firstTask);
            warnings.Add("No task records found; created a default MainTask.");
        }
        // Programs the tasks did not claim land in the first task.
        foreach (var program in programs)
        {
            bool scheduled = controller.Tasks.Any(t => t.FindProgram(program.Name) != null);
            if (!scheduled) firstTask.Programs.Add(program);
        }

        // --- Controller-scoped tags.
        var tagCollection = comps.FindCollection(controllerId, "RxTagCollection");
        if (tagCollection != null)
        {
            foreach (var child in comps.ChildrenOf(tagCollection.ObjectId))
            {
                var tag = BuildTag(comps, rxByObject, child, TagScope.Controller, "", warnings);
                if (tag != null)
                {
                    try { controller.ControllerTags.Add(tag); }
                    catch (InvalidOperationException) { /* duplicate name in source file */ }
                }
            }
        }

        // --- User-defined data types (skip product-defined and module-defined families).
        var dataTypeCollection = comps.FindCollection(controllerId, "RxDataTypeCollection");
        if (dataTypeCollection != null)
        {
            foreach (var child in comps.ChildrenOf(dataTypeCollection.ObjectId).Where(c => c.IsLeaf))
            {
                var udt = BuildUserDataType(comps, rxByObject, child, warnings);
                if (udt != null)
                {
                    try { controller.DataTypes.Add(udt); }
                    catch (InvalidOperationException) { /* duplicate name in source file */ }
                }
            }
        }

        // --- Add-On Instructions: RxUDIDefinitionCollection children (v16+; absent in older files).
        var aoiCollection = comps.FindCollection(controllerId, "RxUDIDefinitionCollection");
        if (aoiCollection != null)
        {
            foreach (var child in comps.ChildrenOf(aoiCollection.ObjectId).Where(c => c.IsLeaf))
            {
                var aoi = BuildAddOnInstruction(comps, rxByObject, rungSource, regionLink, commentSource, child, warnings);
                if (aoi != null)
                {
                    try { controller.AddOnInstructions.Add(aoi); }
                    catch (InvalidOperationException) { /* duplicate name in source file */ }
                }
            }
        }
    }

    private static Dictionary<uint, AcdRxGeneric> ParseRxRecords(AcdCompsFile comps, List<string> warnings)
    {
        var map = new Dictionary<uint, AcdRxGeneric>(comps.ByObjectId.Count);
        int unparsed = 0;
        foreach (var (objectId, record) in comps.ByObjectId)
        {
            var rx = AcdRxGeneric.TryParse(record.Payload);
            if (rx != null) map[objectId] = rx;
            else unparsed++;
        }
        if (unparsed > 0) warnings.Add($"{unparsed} component records have no generated RxGeneric payload (legacy or non-object records).");
        return map;
    }

    // ---------- programs / routines ----------

    private static Program BuildProgram(AcdCompsFile comps, Dictionary<uint, AcdRxGeneric> rxByObject,
        AcdRungSource rungSource, AcdRegionLinkSource regionLink, AcdCommentSource commentSource,
        AcdComponentRecord record, List<string> warnings)
    {
        var program = new Program { Name = record.Name };
        rxByObject.TryGetValue(record.ObjectId, out var rx);

        // MainRoutineName: extended attribute 0x12D carries the main routine's object id.
        if (rx != null && rx.TryGetAttribute(0x12D, out var mainAttr) && mainAttr.Length >= 4)
        {
            uint mainOid = BitConverter.ToUInt32(mainAttr, 0);
            if (mainOid != 0 && mainOid != 0xFFFFFFFF)
            {
                var resolved = comps.NameOf(mainOid);
                if (!string.IsNullOrEmpty(resolved)) program.MainRoutineName = resolved!;
            }
        }

        // Enabled: extended attribute 0x01, u32 at 0x24 (0 = enabled, 0xFFFFFFFF = disabled).
        if (rx != null && rx.TryGetAttribute(0x01, out var ext01) && ext01.Length >= 0x28)
            program.Enabled = BitConverter.ToUInt32(ext01, 0x24) == 0;

        // Routines from the program's RxRoutineCollection. Routine children include bodyless
        // FDFD stubs (record type 0x0) in stripped files; 0x200 (512) entries are placeholders.
        var routineCollection = comps.FindCollection(record.ObjectId, "RxRoutineCollection");
        if (routineCollection != null)
        {
            foreach (var child in comps.ChildrenOf(routineCollection.ObjectId).Where(c => c.RecordType != 512))
                program.Routines.Add(BuildRoutine(record.Name, rungSource, regionLink, commentSource, child, warnings));
        }
        if (program.Routines.Order.Count == 0)
        {
            program.MainRoutineName = "";
        }
        else if (!program.Routines.Order.Any(r => r.Name == program.MainRoutineName))
        {
            // MainRoutineName did not resolve to a real routine; fall back to the first routine.
            program.MainRoutineName = program.Routines.Order[0].Name;
            warnings.Add($"Program '{record.Name}': main routine reference unresolved; using '{program.MainRoutineName}'.");
        }

        // Program-scoped tags.
        var tagCollection = comps.FindCollection(record.ObjectId, "RxTagCollection");
        if (tagCollection != null)
        {
            foreach (var child in comps.ChildrenOf(tagCollection.ObjectId))
            {
                var tag = BuildTag(comps, rxByObject, child, TagScope.Program, record.Name, warnings);
                if (tag != null)
                {
                    try { program.Tags.Add(tag); }
                    catch (InvalidOperationException) { /* duplicate name in source file */ }
                }
            }
        }
        return program;
    }

    private static Routine BuildRoutine(string programName, AcdRungSource rungSource,
        AcdRegionLinkSource regionLink, AcdCommentSource commentSource, AcdComponentRecord record,
        List<string> warnings)
    {
        var routine = new Routine { Name = record.Name };
        // Routine language: u16 at payload offset 0x3E (main record + 0x30).
        // 0 = typeless, 1 = RLL, 2 = FBD, 3 = SFC, 4 = ST, 5 = external, 6 = encrypted.
        if (record.Payload.Length > 0x40)
        {
            ushort language = BitConverter.ToUInt16(record.Payload, 0x3E);
            routine.Language = language switch
            {
                2 => RoutineLanguage.FunctionBlock,
                3 => RoutineLanguage.SFC,
                4 => RoutineLanguage.StructuredText,
                _ => RoutineLanguage.Ladder, // 0/1/5/6 — ladder is the safe default (typeless routines with rungs are RLL)
            };
            routine.Protected = language == 6;
        }

        // Ladder rung source from the Region Map + SbRegion.Dat (Update 74). Typeless routines
        // that carry rungs are RLL (Studio stores the type byte unreadably in some revisions);
        // each rung's L5K neutral text is parsed into the condition tree.
        if (rungSource != null && routine.Language == RoutineLanguage.Ladder
            && rungSource.TryGetRungs(record.ObjectId, out var rungTexts))
        {
            var ladder = new LadderContent();
            for (int i = 0; i < rungTexts.Count; i++)
            {
                var rung = new LadderRung { Number = i };
                try
                {
                    rung.Root = L5k.L5kRungText.ParseRung(rungTexts[i]);
                }
                catch (Exception ex) when (ex is L5k.L5kParseException or FormatException)
                {
                    warnings.Add($"Routine '{record.Name}' rung {i}: parse failed ({ex.Message}); kept as empty rung.");
                    rung.Root = L5k.L5kRungText.ParseRung(";");
                }
                ladder.Rungs.Add(rung);
            }
            // Rung comments from Comments.Dat (Update 75). The routine's comment key is
            // (comment_id << 16) | cip_type from its RxGeneric header; matched by rung index.
            if (commentSource != null && AcdRxGeneric.IsGeneratedLayout(record.Payload)
                && record.Payload.Length > 0x0E)
            {
                ushort cipType = BitConverter.ToUInt16(record.Payload, 0x0A);
                ushort commentId = BitConverter.ToUInt16(record.Payload, 0x0C);
                uint commentKey = ((uint)commentId << 16) | cipType;
                foreach (var rung in ladder.Rungs)
                    if (commentSource.TryGetRungComment(commentKey, rung.Number, out var comment))
                        rung.Comment = comment;
            }
            routine.Ladder = ladder;
        }
        // Update 76: non-ladder (FBD/ST/SFC) bodies. RegnLink.Dat node order links each non-ladder
        // routine to the logic region whose node record follows it, and that region's SbRegion
        // "REGION NT" texts carry the body source. FBD neutral text parses into FbdContent blocks;
        // in the reference fixture the ST/SFC regions are stored opaque (docs\ACD_RE.md §8.7), so
        // their bodies stay empty until that encoding is cracked.
        else if (rungSource != null && regionLink != null
            && routine.Language != RoutineLanguage.Ladder
            && regionLink.TryGetNextNode(record.ObjectId, out uint regionOid)
            && rungSource.TryGetRungs(regionOid, out var bodyTexts))
        {
            if (routine.Language == RoutineLanguage.FunctionBlock)
                routine.Fbd = AcdFbdText.Parse(bodyTexts);
            else
                routine.TextSource = string.Join("\n", bodyTexts);
        }
        return routine;
    }

    // ---------- tasks ----------

    private static Task BuildTask(AcdCompsFile comps, Dictionary<uint, AcdRxGeneric> rxByObject,
        AcdComponentRecord record, Dictionary<ushort, Program> commentIdToProgram,
        List<Program> programs, List<string> warnings)
    {
        var task = new Task { Name = record.Name };
        var payload = record.Payload;
        uint rateUs = 0;
        ushort typeCode = 4;
        ushort priority = 10;
        uint watchdogUs = 500_000;
        int programOffset = -1;

        if (payload.Length > 0x112E)
        {
            // Large ("extended") task record layout, verified on v34 files.
            rateUs = BitConverter.ToUInt32(payload, 0x106C);
            typeCode = BitConverter.ToUInt16(payload, 0x10F6);
            priority = BitConverter.ToUInt16(payload, 0x10F8);
            watchdogUs = BitConverter.ToUInt32(payload, 0x110A);
            task.DisableUpdateOutputs = payload[0x112E] != 0;
            programOffset = 0x5A;
        }
        else if (rxByObject.TryGetValue(record.ObjectId, out var rx)
                 && rx.TryGetAttribute(0x01, out var ext01) && ext01.Length >= 806)
        {
            rateUs = BitConverter.ToUInt32(ext01, 514);
            typeCode = BitConverter.ToUInt16(ext01, 652);
            priority = BitConverter.ToUInt16(ext01, 654);
            watchdogUs = BitConverter.ToUInt32(ext01, 802);
            programOffset = 0;
        }
        else
        {
            warnings.Add($"Task '{record.Name}': no recognized task descriptor layout; using defaults.");
        }

        task.Type = typeCode switch
        {
            1 => TaskType.Exception,   // EVENT
            2 => TaskType.Periodic,    // PERIODIC
            _ => TaskType.Continuous,  // CONTINUOUS (4) and anything else
        };
        task.RateMs = (int)(rateUs / 1000);
        task.Priority = priority;
        task.WatchdogMs = (int)(watchdogUs / 1000);

        // Scheduled programs: u16 count + N × u32 comment ids at programOffset.
        if (programOffset >= 0 && programOffset + 2 <= payload.Length)
        {
            ushort count = BitConverter.ToUInt16(payload, programOffset);
            for (int i = 0; i < count; i++)
            {
                int pos = programOffset + 2 + i * 4;
                if (pos + 4 > payload.Length) break;
                ushort commentId = BitConverter.ToUInt16(payload, pos);
                if (commentIdToProgram.TryGetValue(commentId, out var program))
                {
                    try { task.Programs.Add(program.Clone()); }
                    catch (InvalidOperationException) { /* same program listed twice on one task */ }
                }
                else
                    warnings.Add($"Task '{record.Name}': scheduled program comment id {commentId} not found.");
            }
        }
        return task;
    }

    // ---------- tags ----------

    /// <summary>
    /// Build a tag from a component record. Internal names (Studio's hidden `$hex$` data tags,
    /// `__Map:` scope markers and `:`-qualified members) are skipped, mirroring the L5X export.
    /// Returns null when the record is filtered out.
    /// </summary>
    private static Tag? BuildTag(AcdCompsFile comps, Dictionary<uint, AcdRxGeneric> rxByObject,
        AcdComponentRecord record, TagScope scope, string programName, List<string> warnings)
    {
        string name = record.Name;
        if (name.Length == 0) return null;
        if (record.RecordType == 512) return null; // 0x200 placeholder stubs (edited-away tags)
        if (name[0] == '$' || name.StartsWith("__", StringComparison.Ordinal) || name.Contains(':'))
            return null;

        var tag = new Tag { Name = name, Scope = scope, ProgramName = programName };
        rxByObject.TryGetValue(record.ObjectId, out var rx);
        if (rx == null || !rx.IsTagRecord)
        {
            warnings.Add($"Tag '{name}': no RxGeneric tag payload; imported without a data type.");
            return tag;
        }

        // Data type: the u32 at payload 0x2A is the object id of the data-type record.
        uint dtOid = rx.DataTypeObjectId;
        if (dtOid != 0 && dtOid != 0xFFFFFFFF)
        {
            var typeName = comps.NameOf(dtOid);
            if (!string.IsNullOrEmpty(typeName)) tag.DataTypeName = typeName!;
            else warnings.Add($"Tag '{name}': data type object {dtOid:X} not found.");
        }

        var dims = new List<int>();
        if (rx.Dimension1 != 0) dims.Add((int)rx.Dimension1);
        if (rx.Dimension2 != 0) dims.Add((int)rx.Dimension2);
        if (rx.Dimension3 != 0) dims.Add((int)rx.Dimension3);
        tag.Dimensions = dims.ToArray();

        tag.Radix = MapRadix(rx.Radix);

        // ExternalAccess: byte at raw record offset 0x278 (0 = Read/Write, 2 = Read Only, 3 = None).
        if (record.Payload.Length > 0x278)
            tag.ExternalAccess = record.Payload[0x278] != 3;

        return tag;
    }

    private static TagRadix MapRadix(ushort index) => index switch
    {
        2 => TagRadix.Binary,
        3 => TagRadix.Octal,
        5 => TagRadix.Hex,
        7 => TagRadix.Real,
        8 or 9 => TagRadix.String,
        10 or 11 => TagRadix.DateAndTime,
        _ => TagRadix.Decimal, // 0 (type default), 1 (general), 4 (decimal), 6 (exponential), 12 (use type style)
    };

    // ---------- user-defined data types ----------

    private static UserDataType? BuildUserDataType(AcdCompsFile comps, Dictionary<uint, AcdRxGeneric> rxByObject,
        AcdComponentRecord record, List<string> warnings)
    {
        rxByObject.TryGetValue(record.ObjectId, out var rx);
        if (rx == null)
        {
            warnings.Add($"Data type '{record.Name}': no RxGeneric payload; skipped.");
            return null;
        }

        // Class filter: 0x67 = built-in flags (bits 0-1 → product-defined mirror type),
        // 0x69 = module-defined (IO) type. Product AOI type records also carry 0x67.
        if (rx.TryGetAttribute(0x67, out var builtIn) && builtIn.Length >= 4
            && (BitConverter.ToUInt32(builtIn, 0) & 3) != 0)
            return null;
        if (rx.TryGetAttribute(0x69, out var moduleDefined) && moduleDefined.Length >= 4
            && BitConverter.ToUInt32(moduleDefined, 0) > 0)
            return null;

        var udt = new UserDataType { Name = record.Name };

        // Member names: prefer the RxTypeMemberCollection children (seq order); the member
        // bodies live in the UDT record's extended attributes 0x6E + index (168-byte blobs
        // that also carry the name as UTF-16LE at offset 0).
        var memberNames = new List<string>();
        var memberCollection = comps.FindCollection(record.ObjectId, "RxTypeMemberCollection");
        if (memberCollection != null)
            memberNames.AddRange(comps.ChildrenOf(memberCollection.ObjectId).Select(c => c.Name));

        int blobCount = 0;
        while (rx.TryGetAttribute((uint)(0x6E + blobCount), out _)) blobCount++;
        if (memberNames.Count == 0)
        {
            // No member collection records: fall back to the names embedded in the blobs.
            for (int i = 0; i < blobCount; i++)
            {
                if (!rx.TryGetAttribute((uint)(0x6E + i), out var blob)) break;
                memberNames.Add(ReadUtf16Z(blob, 0));
            }
        }
        int count = Math.Min(memberNames.Count, blobCount);

        // Pass 1: byte-offset → member-name map for BIT member resolution. Plain (non-BIT)
        // members carry 0x6C = 0xFFFFFFFF and 0x68 = 0x800; their 0x60 field is the member's
        // byte offset inside the UDT, which BIT members reference as their backing field.
        var offset60ToName = new Dictionary<uint, string>();
        for (int i = 0; i < count; i++)
        {
            if (!rx.TryGetAttribute((uint)(0x6E + i), out var blob) || blob.Length < 0x70) continue;
            uint targetKey = BitConverter.ToUInt32(blob, 0x6C);
            uint val68 = BitConverter.ToUInt32(blob, 0x68);
            if (targetKey == 0xFFFFFFFF && val68 == 0x800)
                offset60ToName[BitConverter.ToUInt32(blob, 0x60)] = memberNames[i];
        }

        // Pass 2: build members. Pattern-2 BIT members (no backing-field pointer) fall back to
        // the most recent preceding hidden member.
        string? lastHiddenMember = null;
        for (int i = 0; i < count; i++)
        {
            if (!rx.TryGetAttribute((uint)(0x6E + i), out var blob) || blob.Length < 0x74)
            {
                warnings.Add($"UDT '{record.Name}' member '{memberNames[i]}': descriptor too short; skipped.");
                continue;
            }
            if (BitConverter.ToUInt32(blob, 0x70) != 0) lastHiddenMember = memberNames[i];

            var member = new UdtMember { Name = memberNames[i] };
            member.Hidden = BitConverter.ToUInt32(blob, 0x70) != 0;

            uint dtOid = BitConverter.ToUInt32(blob, 0x58);
            if (dtOid != 0 && dtOid != 0xFFFFFFFF)
                member.DataTypeName = comps.NameOf(dtOid) ?? member.DataTypeName;

            uint dim = BitConverter.ToUInt32(blob, 0x5C);
            if (dim != 0) member.Dimensions = new[] { (int)dim };

            // BIT members: data type resolves to BOOL but the 0x68/0x6C fields mark a bit view
            // onto a backing field. 0x5C then holds a bit offset, not an array size.
            if (string.Equals(member.DataTypeName, "BOOL", StringComparison.Ordinal))
            {
                uint targetKey = BitConverter.ToUInt32(blob, 0x6C);
                uint val68 = BitConverter.ToUInt32(blob, 0x68);
                string? target = null;
                bool isBit = false;
                if (targetKey != 0xFFFFFFFF)
                {
                    isBit = true; // pattern 1: direct backing-field reference via the offset-60 map
                    target = offset60ToName.TryGetValue(targetKey, out var t) ? t : null;
                }
                else if (val68 == 0)
                {
                    isBit = true; // pattern 2: no backing pointer — most recent preceding hidden member
                    target = lastHiddenMember;
                }
                else if (val68 == 1)
                {
                    isBit = true; // pattern 3: own 0x60 offset matches the backing hidden field
                    target = offset60ToName.TryGetValue(BitConverter.ToUInt32(blob, 0x60), out var t) ? t : null;
                }
                // else: plain BOOL (0x6C = 0xFFFFFFFF, 0x68 = 0x800) — leave as BOOL.
                if (isBit)
                {
                    member.DataTypeName = "BIT";
                    member.BitTarget = target;
                    member.BitNumber = (int)BitConverter.ToUInt32(blob, 0x64);
                    member.Dimensions = Array.Empty<int>();
                }
            }
            udt.Members.Add(member);
        }
        return udt;
    }

    private static string ReadUtf16Z(byte[] data, int start)
    {
        var sb = new System.Text.StringBuilder();
        for (int i = start; i + 1 < data.Length; i += 2)
        {
            char c = (char)(data[i] | (data[i + 1] << 8));
            if (c == 0) break;
            sb.Append(c);
        }
        return sb.ToString();
    }

    // ---------- add-on instructions ----------

    private static AddOnInstruction? BuildAddOnInstruction(AcdCompsFile comps, Dictionary<uint, AcdRxGeneric> rxByObject,
        AcdRungSource rungSource, AcdRegionLinkSource regionLink, AcdCommentSource commentSource,
        AcdComponentRecord record, List<string> warnings)
    {
        var aoi = new AddOnInstruction { Name = record.Name };
        rxByObject.TryGetValue(record.ObjectId, out var rx);

        if (rx != null && rx.TryGetAttribute(0x01, out var ext01) && ext01.Length >= 0x1E)
        {
            aoi.RevisionMajor = BitConverter.ToUInt16(ext01, 0x1A);
            aoi.RevisionMinor = BitConverter.ToUInt16(ext01, 0x1C);
        }

        // The instance record's tag entries are often bodyless stubs; the AOI *type* record
        // (same name, in the data-type collection) carries the real member descriptors.
        var memberTypes = BuildAoiMemberTypes(comps, rxByObject, record.Name);

        // Parameters vs local tags: children of the AOI's RxTagCollection (seq order).
        // Usage flags at ext[0x01][0x20E]: 0x04 = Input, 0x08 = Output (both = InOut); neither = local.
        var tagCollection = comps.FindCollection(record.ObjectId, "RxTagCollection");
        if (tagCollection != null)
        {
            foreach (var child in comps.ChildrenOf(tagCollection.ObjectId).Where(c => c.RecordType != 512))
            {
                string name = child.Name;
                if (name.Length == 0) continue;

                uint dtOid = child.Payload.Length >= 0x2E ? BitConverter.ToUInt32(child.Payload, 0x2A) : 0;
                string dataTypeName = dtOid != 0 && dtOid != 0xFFFFFFFF ? comps.NameOf(dtOid) ?? "" : "";
                if (dataTypeName.Length == 0 && memberTypes.TryGetValue(name, out var blobType))
                    dataTypeName = blobType;
                var dims = new List<int>();
                if (child.Payload.Length >= 0x1E)
                {
                    uint dim = BitConverter.ToUInt32(child.Payload, 0x1A);
                    if (dim != 0) dims.Add((int)dim);
                }

                rxByObject.TryGetValue(child.ObjectId, out var childRx);
                byte flags = 0;
                if (childRx != null && childRx.TryGetAttribute(0x01, out var childExt01) && childExt01.Length > 0x20E)
                    flags = childExt01[0x20E];

                if ((flags & 0x0C) != 0)
                {
                    var direction = flags switch
                    {
                        0x04 => AoiParameterDirection.Input,
                        0x08 => AoiParameterDirection.Output,
                        _ => AoiParameterDirection.InOut,
                    };
                    aoi.Parameters.Add(new AoiParameter
                    {
                        Name = name,
                        Direction = direction,
                        DataTypeName = dataTypeName,
                        Dimensions = dims.ToArray(),
                    });
                }
                else
                {
                    var tag = new Tag
                    {
                        Name = name,
                        DataTypeName = dataTypeName,
                        Dimensions = dims.ToArray(),
                        Scope = TagScope.Controller,
                    };
                    try { aoi.LocalTags.Add(tag); }
                    catch (InvalidOperationException) { /* duplicate name in source file */ }
                }
            }
        }

        // Internal routines (same rule as program routines: include bodyless stubs, skip 512 placeholders).
        var routineCollection = comps.FindCollection(record.ObjectId, "RxRoutineCollection");
        if (routineCollection != null)
        {
            foreach (var child in comps.ChildrenOf(routineCollection.ObjectId).Where(c => c.RecordType != 512))
                aoi.Routines.Add(BuildRoutine(record.Name, rungSource, regionLink, commentSource, child, warnings));
        }
        return aoi;
    }

    /// <summary>
    /// AOI member name → data-type map. The AOI *type* record (same name as the instance, stored
    /// in the data-type collection) carries one 168-byte member descriptor per attribute 0x6E+i —
    /// the same layout UDT members use (name UTF-16LE NUL-terminated at 0x00, data-type oid at
    /// 0x58). Hidden bit-host descriptors are included but simply never looked up.
    /// </summary>
    private static Dictionary<string, string> BuildAoiMemberTypes(AcdCompsFile comps,
        Dictionary<uint, AcdRxGeneric> rxByObject, string aoiName)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var candidate in comps.ByObjectId.Values)
        {
            if (candidate.RecordType != 0x100 || !string.Equals(candidate.Name, aoiName, StringComparison.Ordinal))
                continue;
            if (!rxByObject.TryGetValue(candidate.ObjectId, out var rx)) continue;
            for (int i = 0; ; i++)
            {
                if (!rx.TryGetAttribute((uint)(0x6E + i), out var blob)) break;
                if (blob.Length < 0x5C) continue;
                string memberName = ReadUtf16Z(blob, 0);
                if (memberName.Length == 0) continue;
                uint dtOid = BitConverter.ToUInt32(blob, 0x58);
                if (dtOid == 0 || dtOid == 0xFFFFFFFF) continue;
                string? typeName = comps.NameOf(dtOid);
                if (!string.IsNullOrEmpty(typeName)) result[memberName] = typeName!;
            }
        }
        return result;
    }

    // ---------- QuickInfo.XML ----------

    private sealed record QuickInfo(string Name, string Description, int VendorId, int ProductType,
        int ProductCode, int MajorRevision, int MinorRevision);

    private static QuickInfo? ReadQuickInfo(AcdArchive archive, List<string> warnings)
    {
        var entry = archive["QuickInfo.XML"];
        if (entry == null) return null;
        try
        {
            // The file is UTF-16LE with a BOM and an encoding="UTF-16" declaration; let the
            // XmlReader detect it from the stream.
            using var stream = new MemoryStream(entry.Data);
            var doc = XDocument.Load(stream);
            var root = doc.Root; // LogixQuickInfo
            if (root == null) return null;
            string name = (string?)root.Attribute("Name") ?? "";
            string description = root.Element("Description")?.Value.Trim() ?? "";
            var identity = root.Element("DeviceIdentity");
            int Get(string attr) => identity != null && int.TryParse((string?)identity.Attribute(attr), NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : -1;
            return new QuickInfo(name, description,
                Get("VendorID"), Get("ProductType"), Get("ProductCode"),
                Get("MajorRevision"), Get("MinorRevision"));
        }
        catch (Exception ex)
        {
            warnings.Add($"QuickInfo.XML parse failed: {ex.Message}");
            return null;
        }
    }

    private static AcdComponentRecord? FindAnyCollection(AcdCompsFile comps, string name)
        => comps.Records.FirstOrDefault(r =>
            r.RecordType != 0x100 && string.Equals(r.Name, name, StringComparison.Ordinal));

    private static DateTime FromFileTime(long value)
    {
        if (value <= 0) return DateTime.Now;
        try { return DateTime.FromFileTimeUtc(value).ToLocalTime(); }
        catch (ArgumentOutOfRangeException) { return DateTime.Now; }
    }
}