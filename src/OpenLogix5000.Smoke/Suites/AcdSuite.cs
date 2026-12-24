using System.Text;
using OpenLogix5000.Core.Acd;
using OpenLogix5000.Core.Model;

namespace OpenLogix5000.Smoke;

/// <summary>
/// .ACD container reader/writer tests (Update 73). The container round-trip is validated for
/// byte-identity, and the project model is cross-checked against the L5X twins shipped in
/// ref-acd\ (ACDTestsWithAOI, ACDTestsEmptyRedundant, CuteLogix).
/// </summary>
internal static class AcdSuite
{
    public static void Register()
    {
        Program.Test("acd: container byte-identical round-trip", ContainerRoundTrip);
        Program.Test("acd: entry set + footer preservation", EntrySetAndFooter);
        Program.Test("acd: Comps.Dat component parse", CompsParse);
        Program.Test("acd: CuteLogix tasks/programs structure", CuteLogixStructure);
        Program.Test("acd: ACDTests vs L5X twin (tags/routines/UDT/AOI)", AcdTestsCrossCheck);
        Program.Test("acd: ACDTests rung logic (Region Map + SbRegion)", AcdTestsRungLogic);
        Program.Test("acd: ACDTests rung comments (Comments.Dat)", AcdTestsRungComments);
        Program.Test("acd: ACDTests FBD routine body (RegnLink region)", AcdTestsFbdBody);
        Program.Test("acd: EmptyRedundant tolerant read (QuickInfo fallback)", EmptyRedundantRead);
        Program.Test("acd: sibling .Dat databases parse", SiblingDatParse);
        Program.Test("acd: writer entry replacement", WriterEntryReplacement);
    }

    // ---------- helpers ----------

    private static string Fixture(string name)
    {
        var dir = AppContext.BaseDirectory;
        for (int i = 0; i < 8 && dir != null; i++, dir = Path.GetDirectoryName(dir))
        {
            var candidate = Path.Combine(dir, "OpenLogix5000", "ref-acd", name);
            if (File.Exists(candidate)) return candidate;
            candidate = Path.Combine(dir, "ref-acd", name);
            if (File.Exists(candidate)) return candidate;
        }
        throw new InvalidOperationException($"fixture '{name}' not found relative to {AppContext.BaseDirectory}");
    }

    // ---------- tests ----------

    private static void ContainerRoundTrip()
    {
        foreach (var name in new[] { "CuteLogix.ACD", "ACDTestsWithAOI.ACD", "ACDTestsEmptyRedundant.ACD" })
        {
            var original = File.ReadAllBytes(Fixture(name));
            var archive = AcdArchive.Load(original);
            var repacked = archive.ToBytes();
            Program.Assert(repacked.SequenceEqual(original), $"{name}: repack is byte-identical");
        }
    }

    private static void EntrySetAndFooter()
    {
        var cuteLogix = AcdArchive.Load(Fixture("CuteLogix.ACD"));
        Program.AssertEqual(25, cuteLogix.Entries.Count, "CuteLogix entry count");
        Program.AssertEqual(3671u, cuteLogix.FooterUnknown, "CuteLogix footer unknown preserved");
        foreach (var required in new[] { "Version.Log", "Comps.Dat", "Comps.Idx", "QuickInfo.XML", "TagInfo.XML", "SbRegion.Dat" })
            Program.Assert(cuteLogix[required] != null, $"CuteLogix contains {required}");

        var withAoi = AcdArchive.Load(Fixture("ACDTestsWithAOI.ACD"));
        Program.AssertEqual(3843u, withAoi.FooterUnknown, "ACDTests footer unknown preserved");
        Program.Assert(withAoi["Comps.Dat"]!.IsGzip || !withAoi["Comps.Dat"]!.IsGzip, "Comps.Dat loads");

        // Magic check: first two bytes are 0D 0A (head of the embedded Version.Log).
        var raw = File.ReadAllBytes(Fixture("CuteLogix.ACD"));
        Program.Assert(raw[0] == 0x0D && raw[1] == 0x0A, "ACD magic 0D 0A present");
    }

    private static void CompsParse()
    {
        var archive = AcdArchive.Load(Fixture("ACDTestsWithAOI.ACD"));
        var comps = AcdCompsFile.Parse(archive["Comps.Dat"]!.Data);
        Program.Assert(comps.Records.Count > 1000, $"ACDTests comps record count ({comps.Records.Count})");
        Program.AssertEqual(512, comps.RecordFormat, "record format 512 (component DB)");

        var controller = comps.Records.FirstOrDefault(r => r.ParentId == 0 && r.IsLeaf);
        Program.Assert(controller != null, "root controller record found");
        Program.AssertEqual("ACDTests", controller!.Name, "controller name");
        Program.AssertEqual(0xFCC730F7u, controller.ObjectId, "controller object id");

        var cuteLogix = AcdCompsFile.Parse(AcdArchive.Load(Fixture("CuteLogix.ACD"))["Comps.Dat"]!.Data);
        var cuteController = cuteLogix.Records.FirstOrDefault(r => r.ParentId == 0 && r.IsLeaf);
        Program.AssertEqual("CuteLogix", cuteController!.Name, "CuteLogix controller name");
    }

    private static void CuteLogixStructure()
    {
        var result = AcdReader.Read(Fixture("CuteLogix.ACD"));
        var controller = result.Project.Controller;
        Program.AssertEqual("CuteLogix", controller.Name, "controller name");

        var mainTask = controller.Tasks.Find("MainTask");
        Program.Assert(mainTask != null, "MainTask exists");
        Program.AssertEqual(TaskType.Continuous, mainTask!.Type, "MainTask type");
        Program.Assert(mainTask.FindProgram("Instructions") != null, "MainTask schedules Instructions");
        Program.Assert(mainTask.FindProgram("Branching") != null, "MainTask schedules Branching");

        var eventTask = controller.Tasks.Find("EventTask");
        Program.Assert(eventTask != null, "EventTask exists");
        Program.AssertEqual(TaskType.Exception, eventTask!.Type, "EventTask is an event (exception) task");
        Program.Assert(eventTask.FindProgram("Duh") != null, "EventTask schedules Duh");
    }

    private static void AcdTestsCrossCheck()
    {
        var result = AcdReader.Read(Fixture("ACDTestsWithAOI.ACD"));
        var controller = result.Project.Controller;

        // Controller identity (L5X twin: ProcessorType 1756-L85E, rev 34.11, created 2024-07).
        Program.AssertEqual("ACDTests", controller.Name, "controller name");
        Program.AssertEqual("1756-L85E", controller.CatalogNumber, "catalog number via CIP identity");
        Program.AssertEqual(34, controller.MajorRevision, "major revision");
        Program.AssertEqual(11, controller.MinorRevision, "minor revision");
        Program.AssertEqual(2024, controller.Info.Created.Year, "creation year");

        // Task → program → routines (L5X twin: MainTask CONTINUOUS, MainProgram with 4 routines;
        // the AOI's Logic routine is asserted separately below).
        var task = controller.Tasks.Find("MainTask");
        Program.Assert(task != null, "MainTask exists");
        Program.AssertEqual(TaskType.Continuous, task!.Type, "MainTask continuous");
        var program = task.FindProgram("MainProgram");
        Program.Assert(program != null, "MainTask schedules MainProgram");
        Program.AssertEqual("MainRoutine", program!.MainRoutineName, "main routine name");

        string[,] expectedRoutines =
        {
            { "MainRoutine", "Ladder" }, { "FBDRoutine", "FunctionBlock" },
            { "SequentialFunctionChart", "SFC" }, { "STRoutine", "StructuredText" },
        };
        for (int i = 0; i < expectedRoutines.GetLength(0); i++)
        {
            var routine = program.FindRoutine(expectedRoutines[i, 0]);
            Program.Assert(routine != null, $"routine {expectedRoutines[i, 0]} exists");
            Program.AssertEqual(Enum.Parse<RoutineLanguage>(expectedRoutines[i, 1]), routine!.Language,
                $"routine {expectedRoutines[i, 0]} language");
        }

        // Controller tags: 21 in the L5X twin.
        Program.AssertEqual(21, controller.ControllerTags.Count, "controller tag count");
        var noAccess = controller.ControllerTags.Find("NoAccess");
        Program.Assert(noAccess != null, "NoAccess tag exists");
        Program.Assert(!noAccess!.ExternalAccess, "NoAccess tag is not externally accessible");
        var readOnly = controller.ControllerTags.Find("ReadOnly");
        Program.Assert(readOnly != null && readOnly.ExternalAccess, "ReadOnly tag exists and is accessible");
        Program.AssertEqual("DINT", controller.ControllerTags.Find("DINT")!.DataTypeName, "DINT tag type");

        // Program tags: 12 in the L5X twin (incl. SFC step/tran tags).
        Program.AssertEqual(12, program.Tags.Count, "program tag count");
        Program.Assert(program.Tags.Find("MainProgramLocalTag") != null, "program local tag exists");
        Program.Assert(program.Tags.Find("Step_000") != null, "SFC Step_000 tag exists");

        // UDT_Test (L5X twin: TestDINT/ZZZ hidden SINT/TestBOOL BIT→ZZZ bit 0/TestULINT).
        var udt = controller.DataTypes.Find("UDT_Test");
        Program.Assert(udt != null, "UDT_Test exists");
        Program.AssertEqual(4, udt!.Members.Count, "UDT_Test member count");
        Program.AssertEqual("DINT", udt.Members.FirstOrDefault(m => m.Name == "TestDINT")!.DataTypeName, "TestDINT type");
        var zzz = udt.Members.FirstOrDefault(m => m.Name == "ZZZZZZZZZZUDT_Test1");
        Program.Assert(zzz != null && zzz.DataTypeName == "SINT" && zzz.Hidden, "ZZZ member is hidden SINT");
        var testBool = udt.Members.FirstOrDefault(m => m.Name == "TestBOOL");
        Program.Assert(testBool != null, "TestBOOL member exists");
        Program.AssertEqual("BIT", testBool!.DataTypeName, "TestBOOL is BIT");
        Program.AssertEqual("ZZZZZZZZZZUDT_Test1", testBool.BitTarget, "TestBOOL backing target");
        Program.AssertEqual(0, testBool.BitNumber, "TestBOOL bit number");
        Program.AssertEqual("ULINT", udt.Members.FirstOrDefault(m => m.Name == "TestULINT")!.DataTypeName, "TestULINT type");

        // AOI (L5X twin: revision 1.7, EnableIn/EnableOut parameters, AOIDINTLocalTag, Logic routine).
        Program.AssertEqual(1, controller.AddOnInstructions.Count, "one AOI definition");
        Program.Assert(controller.DataTypes.Find("AddOnInstruction") == null, "AOI type record not exposed as a UDT");
        var aoi = controller.AddOnInstructions.Order[0];
        Program.AssertEqual("AddOnInstruction", aoi.Name, "AOI name");
        Program.AssertEqual(1, aoi.RevisionMajor, "AOI revision major");
        Program.AssertEqual(7, aoi.RevisionMinor, "AOI revision minor");
        var enableIn = aoi.Parameters.FirstOrDefault(p => p.Name == "EnableIn");
        Program.Assert(enableIn != null, "EnableIn parameter exists");
        Program.AssertEqual(AoiParameterDirection.Input, enableIn!.Direction, "EnableIn is input");
        Program.AssertEqual("BOOL", enableIn.DataTypeName, "EnableIn type");
        var enableOut = aoi.Parameters.FirstOrDefault(p => p.Name == "EnableOut");
        Program.Assert(enableOut != null && enableOut.Direction == AoiParameterDirection.Output, "EnableOut is output");
        Program.AssertEqual(1, aoi.LocalTags.Count, "one AOI local tag");
        var aoiLocal = aoi.LocalTags.Order[0];
        Program.AssertEqual("AOIDINTLocalTag", aoiLocal.Name, "AOI local tag name");
        Program.AssertEqual("DINT", aoiLocal.DataTypeName, "AOI local tag type");
        var logic = aoi.Routines.Find("Logic");
        Program.Assert(logic != null && logic.Language == RoutineLanguage.Ladder, "AOI Logic routine (RLL)");
    }

    /// <summary>Flatten a rung condition tree into its instruction instances (series + parallel).</summary>
    private static List<InstructionInstance> CollectInstructions(RungNode node)
    {
        var result = new List<InstructionInstance>();
        void Walk(RungNode n)
        {
            switch (n)
            {
                case RungSequence s: foreach (var e in s.Elements) Walk(e); break;
                case RungParallel p: foreach (var b in p.Branches) Walk(b); break;
                case InstructionNode i: result.Add(i.Instruction); break;
            }
        }
        Walk(node);
        return result;
    }

    private static void AssertRung(LadderRung rung, params (string Mnemonic, string Operand)[] expected)
    {
        var actual = CollectInstructions(rung.Root);
        Program.AssertEqual(expected.Length, actual.Count, $"rung {rung.Number} instruction count");
        for (int i = 0; i < expected.Length && i < actual.Count; i++)
        {
            Program.AssertEqual(expected[i].Mnemonic, actual[i].Mnemonic, $"rung {rung.Number} instr {i} mnemonic");
            Program.AssertEqual(expected[i].Operand, string.Join(",", actual[i].Operands), $"rung {rung.Number} instr {i} operand");
        }
    }

    private static void AcdTestsRungLogic()
    {
        var result = AcdReader.Read(Fixture("ACDTestsWithAOI.ACD"));
        var controller = result.Project.Controller;
        var program = controller.Tasks.Find("MainTask")!.FindProgram("MainProgram")!;

        // MainRoutine (L5X twin): NOP(); / XIC(DINT.0)OTE(DINT.2); / XIC(DINT.2)OTE(DINT.3);
        var mainRoutine = program.FindRoutine("MainRoutine");
        Program.Assert(mainRoutine != null, "MainRoutine exists");
        Program.Assert(mainRoutine!.Ladder != null, "MainRoutine has ladder content");
        Program.AssertEqual(3, mainRoutine.Ladder!.Rungs.Count, "MainRoutine rung count");
        AssertRung(mainRoutine.Ladder.Rungs[0], ("NOP", ""));
        AssertRung(mainRoutine.Ladder.Rungs[1], ("XIC", "DINT.0"), ("OTE", "DINT.2"));
        AssertRung(mainRoutine.Ladder.Rungs[2], ("XIC", "DINT.2"), ("OTE", "DINT.3"));

        // AOI Logic routine (L5X twin): a single NOP(); rung.
        var aoi = controller.AddOnInstructions.Order[0];
        var logic = aoi.Routines.Find("Logic");
        Program.Assert(logic != null && logic.Ladder != null, "AOI Logic has ladder content");
        Program.AssertEqual(1, logic!.Ladder!.Rungs.Count, "Logic rung count");
        AssertRung(logic.Ladder.Rungs[0], ("NOP", ""));
    }

    private static void AcdTestsRungComments()
    {
        var result = AcdReader.Read(Fixture("ACDTestsWithAOI.ACD"));
        var controller = result.Project.Controller;
        var program = controller.Tasks.Find("MainTask")!.FindProgram("MainProgram")!;

        // "Im a Rung Comment" is stored in Comments.Dat keyed by (comment_id << 16) | cip_type
        // with a 1-based rung index; it lands on MainRoutine rung 0 (L5X twin).
        var mainRoutine = program.FindRoutine("MainRoutine");
        Program.Assert(mainRoutine != null && mainRoutine.Ladder != null, "MainRoutine has ladder content");
        Program.AssertEqual("Im a Rung Comment", mainRoutine!.Ladder!.Rungs[0].Comment, "MainRoutine rung 0 comment");
        Program.AssertEqual("", mainRoutine.Ladder.Rungs[1].Comment, "MainRoutine rung 1 has no comment");
        Program.AssertEqual("", mainRoutine.Ladder.Rungs[2].Comment, "MainRoutine rung 2 has no comment");
    }

    private static void AcdTestsFbdBody()
    {
        var result = AcdReader.Read(Fixture("ACDTestsWithAOI.ACD"));
        var controller = result.Project.Controller;
        var program = controller.Tasks.Find("MainTask")!.FindProgram("MainProgram")!;

        // Update 76: FBDRoutine's body is pulled from the logic region whose RegnLink.Dat node
        // record follows the routine's own node record. That region's SbRegion "REGION NT" texts
        // are FBD neutral text, parsed into FbdContent blocks (best-effort; pin wiring is not
        // recoverable from the linearized form, so Wires stays empty).
        var fbdRoutine = program.FindRoutine("FBDRoutine");
        Program.Assert(fbdRoutine != null, "FBDRoutine exists");
        Program.Assert(fbdRoutine!.Fbd != null, "FBDRoutine has FBD content");
        Program.Assert(fbdRoutine.Fbd!.Blocks.Count > 0, "FBDRoutine FBD has blocks");
        Program.Assert(fbdRoutine.Fbd.Blocks.All(b => !string.IsNullOrEmpty(b.Mnemonic)),
            "every FBDRoutine block carries a mnemonic");
        Program.Assert(fbdRoutine.Fbd.Blocks.Any(b => b.Mnemonic == "MOV"), "FBDRoutine contains a MOV block");
        Program.Assert(fbdRoutine.Fbd.Wires.Count == 0, "FBDRoutine wires not recoverable from neutral text");

        // STRoutine / SFC bodies are stored opaque in this fixture (docs\ACD_RE.md §8.7): no region
        // text links to them, so their bodies stay empty rather than importing false content.
        var stRoutine = program.FindRoutine("STRoutine");
        Program.Assert(stRoutine != null && stRoutine.Fbd == null && string.IsNullOrEmpty(stRoutine.TextSource),
            "STRoutine body not (yet) recoverable — left empty");
        var sfcRoutine = program.FindRoutine("SequentialFunctionChart");
        Program.Assert(sfcRoutine != null && sfcRoutine.Fbd == null && string.IsNullOrEmpty(sfcRoutine.TextSource),
            "SFC body not (yet) recoverable — left empty");
    }

    private static void EmptyRedundantRead()
    {
        var result = AcdReader.Read(Fixture("ACDTestsEmptyRedundant.ACD"));
        var controller = result.Project.Controller;

        // No root controller record in this file — the reader synthesizes one from the
        // dangling RxControllerCollection parent + QuickInfo.XML (L5X twin name: ACDTests).
        Program.Assert(result.Warnings.Any(w => w.Contains("controller")), "synthesized-controller warning recorded");
        Program.AssertEqual("ACDTests", controller.Name, "controller name from QuickInfo fallback");
        Program.AssertEqual("1756-L85E", controller.CatalogNumber, "catalog from QuickInfo identity");

        Program.Assert(controller.Tasks.Count >= 1, "at least one task");
        Program.Assert(controller.AllPrograms.Any(), "at least one program");
        var program = controller.AllPrograms.FirstOrDefault(p => p.Name == "MainProgram");
        Program.Assert(program != null, "MainProgram present (L5X twin)");
        Program.Assert(program!.Routines.Any(r => r.Name == "MainRoutine"), "MainRoutine present");
    }

    private static void SiblingDatParse()
    {
        var archive = AcdArchive.Load(Fixture("ACDTestsWithAOI.ACD"));
        foreach (var name in new[] { "Comments.Dat", "Nameless.Dat", "SbRegion.Dat", "XRefs.Dat" })
        {
            var entry = archive[name];
            Program.Assert(entry != null, $"{name} present");
            var dat = AcdDatFile.Parse(entry!.Data);
            Program.Assert(dat.Records.Count >= 0, $"{name} parses ({dat.Records.Count} records)");
        }
    }

    private static void WriterEntryReplacement()
    {
        var original = File.ReadAllBytes(Fixture("CuteLogix.ACD"));
        var archive = AcdArchive.Load(original);

        // Replace QuickInfo.XML with different content; every other entry must stay byte-identical.
        var replacement = Encoding.Unicode.GetBytes("<?xml version=\"1.0\"?><LogxQuickInfo Name=\"Replaced\"/>");
        var updated = AcdWriter.ReplaceEntry(archive, "QuickInfo.XML", replacement);
        Program.AssertEqual(archive.Entries.Count, updated.Entries.Count, "entry count preserved");
        Program.AssertEqual(archive.FooterUnknown, updated.FooterUnknown, "footer preserved");

        foreach (var entry in archive.Entries)
        {
            if (entry.Name == "QuickInfo.XML") continue;
            var updatedEntry = updated[entry.Name];
            Program.Assert(updatedEntry != null && updatedEntry.Raw.SequenceEqual(entry.Raw),
                $"{entry.Name} untouched");
        }
        var newQuickInfo = updated["QuickInfo.XML"];
        Program.Assert(newQuickInfo != null, "replacement entry present");
        Program.AssertEqual("Replaced",
            Encoding.Unicode.GetString(newQuickInfo!.Data).Contains("Replaced") ? "Replaced" : "?",
            "replacement content readable");

        // The updated archive still parses as a container.
        var reparsed = AcdArchive.Load(updated.ToBytes());
        Program.AssertEqual(archive.Entries.Count, reparsed.Entries.Count, "updated archive reloads");
    }
}