using System.Xml.Linq;
using OpenLogix5000.Core.L5k;
using OpenLogix5000.Core.L5x;
using OpenLogix5000.Core.Model;
using OpenLogix5000.Core.Persistence;

namespace OpenLogix5000.Smoke;

/// <summary>
/// L5X interchange + native .olx5 persistence tests. The L5X reader is validated against the
/// real-world fixtures in ref-l5x\ (L5Sharp corpus + training conveyor project + AOI export).
/// </summary>
internal static class L5xSuite
{
    public static void Register()
    {
        Program.Test("l5x: read conveyor fixture", ReadConveyorFixture);
        Program.Test("l5x: read L5Sharp test fixture", ReadL5SharpFixture);
        Program.Test("l5x: read AOI fixture", ReadAoiFixture);
        Program.Test("l5x: conveyor write/read round-trip", ConveyorRoundTrip);
        Program.Test("l5x: fresh project write structure", FreshProjectWrite);
        Program.Test("olx5: native json round-trip", NativeRoundTrip);
        Program.Test("store: backup manager", BackupManager);
        Program.Test("archive: create/read/extract round-trip", ArchiveRoundTrip);
        Program.Test("udt: recursive size resolution + cycle guard", UdtRecursiveSize);
        Program.Test("l5x: task priority/watchdog/inhibit attributes round-trip", TaskAttributesRoundTrip);
        Program.Test("l5x: module tree import (identity/topology/nesting)", ModuleTreeImport);
        Program.Test("l5x: module tree round-trip (L5X + native)", ModuleTreeRoundTrip);
        Program.Test("sfc: chart round-trip (L5X + native)", SfcChartRoundTrip);
        Program.Test("fbd: block/wire round-trip (L5X + native)", FbdRoundTrip);
    }

    // ---------- helpers ----------

    private static string Fixture(string name)
    {
        var dir = AppContext.BaseDirectory;
        for (int i = 0; i < 8 && dir != null; i++, dir = Path.GetDirectoryName(dir))
        {
            var candidate = Path.Combine(dir, "OpenLogix5000", "ref-l5x", name);
            if (File.Exists(candidate)) return candidate;
            candidate = Path.Combine(dir, "ref-l5x", name);
            if (File.Exists(candidate)) return candidate;
        }
        throw new InvalidOperationException($"fixture '{name}' not found relative to {AppContext.BaseDirectory}");
    }

    private static string ScratchDir
    {
        get
        {
            var dir = Path.Combine(AppContext.BaseDirectory, "scratch");
            Directory.CreateDirectory(dir);
            return dir;
        }
    }

    // ---------- fixture reads ----------

    private static void ReadConveyorFixture()
    {
        var project = L5xReader.ReadFile(Fixture("full-project-conveyor.MyFirstPLCProject.L5X"), out var report);

        Program.AssertEqual("MyFirstPLCProject", project.Controller.Name, "controller name");
        Program.AssertEqual("1756-L72", project.Controller.CatalogNumber, "processor type");
        Program.AssertEqual(16, project.Controller.ControllerTags.Count, "controller tag count");

        var start = project.Controller.ControllerTags.Find("PushButton_Green_Start");
        Program.Assert(start != null, "PushButton_Green_Start exists");
        Program.AssertEqual("BOOL", start!.DataTypeName, "start tag type");
        Program.AssertEqual("0", start.InitialValue, "start initial value");

        Program.AssertEqual(1, project.Controller.Tasks.Count, "task count");
        var task = project.Controller.Tasks.Order[0];
        Program.AssertEqual("MainTask", task.Name, "task name");
        Program.AssertEqual(TaskType.Continuous, task.Type, "task type");
        Program.AssertEqual(1, task.Programs.Count, "scheduled programs");

        var program = task.Programs.Order[0];
        Program.AssertEqual("MainProgram", program.Name, "program name");
        Program.AssertEqual("Routine_00_MainOrchestrator", program.MainRoutineName, "main routine");
        Program.AssertEqual(8, program.Routines.Count, "routine count");

        var sealIn = program.Routines.Find("Routine_02_SealIn_StartStop");
        Program.Assert(sealIn?.Ladder != null, "seal-in routine parsed");
        var firstRung = sealIn!.Ladder!.Rungs[0];
        Program.Assert(L5kRungText.SerializeRung(firstRung.Root).Contains("XIC"), "rung text re-parsed to tree");
        Program.AssertEqual(0, report.RungParseFailures, "no rung parse failures");
    }

    private static void ReadL5SharpFixture()
    {
        var project = L5xReader.ReadFile(Fixture("full-project-test.L5Sharp.Test.L5X"));
        Program.Assert(project.Controller.DataTypes.Count >= 4, "UDT count (AlarmType..ComplexType+)");

        var alarm = project.Controller.DataTypes.Find("AlarmType");
        Program.Assert(alarm != null, "AlarmType exists");
        Program.AssertEqual(1, alarm!.Members.Count, "AlarmType member count");
        Program.AssertEqual("CAM", alarm.Members[0].DataTypeName, "CAM member type");

        // AOI local tags: aoi_Test carries a LocalString (empty string = 88 raw zero bytes).
        var aoiTest = project.Controller.AddOnInstructions.Find("aoi_Test");
        Program.Assert(aoiTest != null, "aoi_Test AOI imported");
        var strTag = aoiTest!.LocalTags.Find("LocalString");
        Program.Assert(strTag != null, "LocalString local tag imported");
        Program.AssertEqual("", strTag!.InitialValue, "empty string decodes to empty");

        // ST routine text preserved
        var stRoutine = project.Controller.AllPrograms
            .SelectMany(p => p.Routines.Order)
            .FirstOrDefault(r => r.Name == "ST" && r.Language == RoutineLanguage.StructuredText);
        Program.Assert(stRoutine != null, "ST routine imported");
        Program.Assert((stRoutine!.TextSource ?? "").Contains("SimpleBool :="), "ST content preserved");
    }

    private static void ReadAoiFixture()
    {
        var project = L5xReader.ReadFile(Fixture("aoi-small.Array_RSUM.JeremyMedders.L5X"));
        Program.AssertEqual(1, project.Controller.AddOnInstructions.Count, "AOI count");

        var aoi = project.Controller.AddOnInstructions.Order[0];
        Program.AssertEqual("AO_Array_RSUM", aoi.Name, "AOI name");
        Program.AssertEqual(1, aoi.RevisionMajor, "AOI revision major");
        Program.AssertEqual(4, aoi.Parameters.Count, "parameter count");

        var refData = aoi.Parameters.FirstOrDefault(p => p.Name == "Ref_Data");
        Program.Assert(refData != null, "Ref_Data parameter exists");
        Program.AssertEqual(AoiParameterDirection.InOut, refData!.Direction, "Ref_Data is InOut");
        Program.AssertEqual(1, refData.Dimensions.Length, "Ref_Data is an array param");

        var logic = aoi.Routines.Find("Logic");
        Program.Assert(logic != null && logic.Language == RoutineLanguage.StructuredText, "Logic ST routine");
        Program.Assert((logic!.TextSource ?? "").Contains("SIZE(Ref_Data"), "ST body preserved");
        Program.AssertEqual(3, aoi.LocalTags.Count, "AOI local tag count");
    }

    // ---------- round-trips ----------

    private static void ConveyorRoundTrip()
    {
        var original = L5xReader.ReadFile(Fixture("full-project-conveyor.MyFirstPLCProject.L5X"));
        var xml = L5xWriter.Write(original);
        var reparsed = L5xReader.Read(xml, out var report);

        Program.AssertEqual(0, report.RungParseFailures, "no rung parse failures after round-trip");
        Program.AssertEqual(original.Controller.ControllerTags.Count, reparsed.Controller.ControllerTags.Count, "tag count");
        Program.AssertEqual(original.Controller.Tasks.Count, reparsed.Controller.Tasks.Count, "task count");

        var origProgram = original.Controller.AllPrograms.First();
        var newProgram = reparsed.Controller.AllPrograms.First();
        Program.AssertEqual(origProgram.Routines.Count, newProgram.Routines.Count, "routine count");

        for (int i = 0; i < origProgram.Routines.Count; i++)
        {
            var a = origProgram.Routines.Order[i];
            var b = newProgram.Routines.Order[i];
            Program.AssertEqual(a.Name, b.Name, $"routine {i} name");
            if (a.Ladder != null && b.Ladder != null)
            {
                Program.AssertEqual(a.Ladder.Rungs.Count, b.Ladder.Rungs.Count, $"routine {a.Name} rung count");
                for (int r = 0; r < a.Ladder.Rungs.Count; r++)
                {
                    var ta = L5kRungText.SerializeRung(a.Ladder.Rungs[r].Root);
                    var tb = L5kRungText.SerializeRung(b.Ladder.Rungs[r].Root);
                    Program.AssertEqual(ta, tb, $"routine {a.Name} rung {r} text");
                }
            }
        }

        // Spot-check a tag value survived.
        var stop = reparsed.Controller.ControllerTags.Find("PushButton_Red_Stop");
        Program.Assert(stop != null && stop.InitialValue == "1", "tag value round-trip");
    }

    private static void FreshProjectWrite()
    {
        var project = Project.CreateNew("TestCtrl", "1756-L85E", "FreshProject");
        var program = project.Controller.Tasks.Order[0].Programs.Order[0];

        project.Controller.ControllerTags.Add(new Tag { Name = "Mode", DataTypeName = "DINT", InitialValue = "16#2A" });
        project.Controller.ControllerTags.Add(new Tag { Name = "ModeAlias", DataTypeName = "DINT", AliasFor = "Mode" });
        var udt = new UserDataType { Name = "AxisCfg" };
        udt.Members.Add(new UdtMember { Name = "Speed", DataTypeName = "REAL" });
        udt.Members.Add(new UdtMember { Name = "Homed", DataTypeName = "BOOL" });
        project.Controller.DataTypes.Add(udt);

        var ladder = program.MainRoutine!.Ladder!;
        ladder.Rungs.Add(new LadderRung { Number = 0, Comment = "start motor", Root = L5kRungText.ParseRung("XIC(Start)OTE(Motor);") });
        ladder.Rungs.Add(new LadderRung { Number = 1, Root = L5kRungText.ParseRung("XIO(Stop)[XIC(Motor),XIC(Hold)]OTE(Motor);") });

        var xml = L5xWriter.Write(project);
        var doc = XDocument.Parse(xml);
        var root = doc.Root!;
        Program.AssertEqual("RSLogix5000Content", root.Name.LocalName, "root element");
        Program.AssertEqual("TestCtrl", (string?)root.Attribute("TargetName"), "target name");

        var ctrl = root.Element("Controller")!;
        Program.AssertEqual("1756-L85E", (string?)ctrl.Attribute("ProcessorType"), "processor type");

        var tags = ctrl.Element("Tags")!.Elements("Tag").ToList();
        Program.AssertEqual(2, tags.Count, "tag count");
        Program.AssertEqual("16#2A", tags[0].Elements("Data").First(d => (string?)d.Attribute("Format") == "L5K").Value, "L5K data");

        var udtEl = ctrl.Element("DataTypes")!.Element("DataType");
        Program.AssertEqual("AxisCfg", (string?)udtEl!.Attribute("Name"), "UDT written");
        Program.AssertEqual(2, udtEl.Element("Members")!.Elements("Member").Count(), "UDT members");

        var reparsed = L5xReader.Read(xml);
        Program.AssertEqual("16#2A", reparsed.Controller.ControllerTags.Find("Mode")!.InitialValue, "radix literal round-trip");
        Program.AssertEqual("Mode", reparsed.Controller.ControllerTags.Find("ModeAlias")!.AliasFor, "alias round-trip");
        Program.AssertEqual(2, reparsed.Controller.DataTypes.Find("AxisCfg")!.Members.Count, "UDT members round-trip");
        var rl = reparsed.Controller.AllPrograms.First().MainRoutine!;
        Program.AssertEqual(2, rl.Ladder!.Rungs.Count, "rungs round-trip");
        Program.AssertEqual("start motor", rl.Ladder.Rungs[0].Comment, "rung comment round-trip");
    }

    private static void NativeRoundTrip()
    {
        var project = Project.CreateNew("JsonCtrl", "5069-L306ER", "NativeProject");
        var task = project.Controller.Tasks.Order[0];
        task.Type = TaskType.Periodic;
        task.RateMs = 25;
        var program = task.Programs.Order[0];

        project.Controller.ControllerTags.Add(new Tag { Name = "Speed", DataTypeName = "REAL", InitialValue = "12.5" });
        project.Controller.ControllerTags.Add(new Tag
        {
            Name = "Parts",
            DataTypeName = "DINT",
            Dimensions = new[] { 3 },
            InitialValue = "[1,2,3]",
            Radix = TagRadix.Decimal,
        });
        project.Controller.ControllerTags.Add(new Tag { Name = "Label", DataTypeName = "STRING", InitialValue = "'conveyor #1'" });

        var udt = new UserDataType { Name = "MotorUDT" };
        udt.Members.Add(new UdtMember { Name = "Speed", DataTypeName = "DINT" });
        udt.Members.Add(new UdtMember { Name = "Run", DataTypeName = "BOOL" });
        project.Controller.DataTypes.Add(udt);

        var aoi = new AddOnInstruction { Name = "MyAoi", RevisionMajor = 2, RevisionMinor = 1 };
        aoi.Parameters.Add(new AoiParameter { Name = "EnableIn", Direction = AoiParameterDirection.Input, DataTypeName = "BOOL" });
        aoi.Parameters.Add(new AoiParameter { Name = "Ref", Direction = AoiParameterDirection.InOut, DataTypeName = "DINT", Dimensions = new[] { 5 } });
        project.Controller.AddOnInstructions.Add(aoi);

        var ladder = program.MainRoutine!.Ladder!;
        ladder.Rungs.Add(new LadderRung { Number = 0, Root = L5kRungText.ParseRung("XIC(RunIn)TON(T1,100);") });
        var st = new Routine { Name = "Calc", Language = RoutineLanguage.StructuredText, TextSource = "Speed := Speed * 2.0;" };
        program.Routines.Add(st);

        var path = Path.Combine(ScratchDir, "native-roundtrip.olx5");
        ProjectStore.Save(project, path);
        Program.Assert(File.Exists(path), "file written");

        var loaded = ProjectStore.Load(path);
        Program.AssertEqual("JsonCtrl", loaded.Controller.Name, "controller name");
        Program.AssertEqual(TaskType.Periodic, loaded.Controller.Tasks.Order[0].Type, "task type");
        Program.AssertEqual(25, loaded.Controller.Tasks.Order[0].RateMs, "task rate");
        Program.AssertEqual("12.5", loaded.Controller.ControllerTags.Find("Speed")!.InitialValue, "real tag");
        Program.AssertEqual(3L, loaded.Controller.ControllerTags.Find("Parts")!.ElementCount, "array element count");
        Program.AssertEqual("'conveyor #1'", loaded.Controller.ControllerTags.Find("Label")!.InitialValue, "string tag");
        Program.AssertEqual(2, loaded.Controller.DataTypes.Find("MotorUDT")!.Members.Count, "UDT");
        Program.AssertEqual(2, loaded.Controller.AddOnInstructions.Order[0].Parameters.Count, "AOI params");
        Program.AssertEqual(AoiParameterDirection.InOut,
            loaded.Controller.AddOnInstructions.Order[0].Parameters.First(p => p.Name == "Ref").Direction,
            "AOI param direction");
        Program.AssertEqual("XIC(RunIn)TON(T1,100);",
            L5kRungText.SerializeRung(loaded.Controller.AllPrograms.First().MainRoutine!.Ladder!.Rungs[0].Root),
            "rung text round-trip");
        Program.AssertEqual("Speed := Speed * 2.0;",
            loaded.Controller.AllPrograms.First().Routines.Find("Calc")!.TextSource, "ST source round-trip");
    }

    private static void BackupManager()
    {
        var dir = Path.Combine(ScratchDir, "backup-test");
        if (Directory.Exists(dir)) Directory.Delete(dir, true); // fresh state each run
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, "proj.olx5");

        var p1 = Project.CreateNew("B1", "1756-L83E", "P1");
        ProjectStore.Save(p1, path); // first save: no existing file -> no backup
        var backupsDir = Path.Combine(dir, "backups");
        Program.Assert(!Directory.Exists(backupsDir) || Directory.GetFiles(backupsDir).Length == 0, "no backup on first save");

        p1.Controller.Name = "B2";
        ProjectStore.Save(p1, path); // second save: backup created
        Program.Assert(Directory.Exists(backupsDir), "backup dir created");
        var files = Directory.GetFiles(backupsDir, "proj_*.olx5");
        Program.AssertEqual(1, files.Length, "one backup after second save");

        p1.Controller.Name = "B3";
        ProjectStore.Save(p1, path);
        Program.AssertEqual(2, Directory.GetFiles(backupsDir, "proj_*.olx5").Length, "two backups after third save");

        var reloaded = ProjectStore.Load(path);
        Program.AssertEqual("B3", reloaded.Controller.Name, "latest content loaded");
    }

    private static void ArchiveRoundTrip()
    {
        // Build a project with a save history so the archive can carry backups too.
        var dir = Path.Combine(ScratchDir, "archive-test");
        if (Directory.Exists(dir)) Directory.Delete(dir, true);
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, "arch.olx5");

        var p = Project.CreateNew("ArchCtrl", "1756-L83E", "Arch");
        ProjectStore.Save(p, path);
        p.Controller.Name = "ArchCtrl2";
        ProjectStore.Save(p, path); // second save -> one timestamped backup in dir\backups
        Program.Assert(Directory.GetFiles(Path.Combine(dir, "backups"), "arch_*.olx5").Length == 1, "precondition: one backup");

        // Bundle: live model + the backup folder.
        var archive = Path.Combine(dir, "proj.ola");
        ProjectArchive.Create(p, archive, Path.Combine(dir, "backups"), includeBackups: 10);
        Program.Assert(File.Exists(archive), "archive file written");

        var manifest = ProjectArchive.ReadManifest(archive);
        Program.Assert(manifest != null, "manifest present");
        Program.AssertEqual("Arch", manifest!.ProjectName, "manifest project name");
        Program.AssertEqual("ArchCtrl2", manifest.ControllerName, "manifest controller name");
        Program.AssertEqual(1, manifest.BackupCount, "one backup included");

        // Extract and load the bundled project back.
        var outDir = Path.Combine(dir, "restored");
        var projectPath = ProjectArchive.Extract(archive, outDir);
        Program.Assert(Directory.Exists(Path.Combine(outDir, "backups")), "backups folder extracted");
        Program.AssertEqual(1, Directory.GetFiles(Path.Combine(outDir, "backups")).Length, "backup file extracted");
        var loaded = ProjectStore.Load(projectPath);
        Program.AssertEqual("ArchCtrl2", loaded.Controller.Name, "extracted project loads with live content");
    }

    private static void UdtRecursiveSize()
    {
        // Inner = 2xDINT = 8 bytes. Outer = Inner(8) + REAL(4) = 12 bytes when resolved recursively.
        var inner = new UserDataType { Name = "Inner" };
        inner.Members.Add(new UdtMember { Name = "A", DataTypeName = "DINT" });
        inner.Members.Add(new UdtMember { Name = "B", DataTypeName = "DINT" });

        var outer = new UserDataType { Name = "Outer" };
        outer.Members.Add(new UdtMember { Name = "Nested", DataTypeName = "Inner" });
        outer.Members.Add(new UdtMember { Name = "R", DataTypeName = "REAL" });

        var types = new[] { inner, outer };
        UserDataType? Resolve(string n) => types.FirstOrDefault(t =>
            string.Equals(t.Name, n, StringComparison.OrdinalIgnoreCase));

        Program.AssertEqual(8, inner.ComputeSize(Resolve), "inner = 2xDINT");
        Program.AssertEqual(12, outer.ComputeSize(Resolve), "outer resolves nested Inner");
        Program.AssertEqual(4, outer.ComputeSize(), "no resolver -> nested UDT member counts 0 (legacy)");

        // Array member: Inner[3] = 24 bytes; outer then = 24 + REAL(4) = 28.
        outer.Members[0].Dimensions = new[] { 3 };
        Program.AssertEqual(28, outer.ComputeSize(Resolve), "array of nested UDT multiplies");
        outer.Members[0].Dimensions = Array.Empty<int>();

        // Cyclic reference (Inner -> Outer -> Inner) must terminate, not stack-overflow.
        inner.Members.Add(new UdtMember { Name = "Back", DataTypeName = "Outer" });
        var size = outer.ComputeSize(Resolve);
        Program.Assert(size >= 0, "cycle guard terminates");
    }

    /// <summary>Real Studio L5X carries Task Priority/Watchdog/DisableUpdateOutputs/InhibitTask;
    /// the model keeps them and write/read round-trips them (the writer used to hardcode them).</summary>
    private static void TaskAttributesRoundTrip()
    {
        var p = Project.CreateNew("TaskCtrl", "1756-L83E", "T");
        var task = p.Controller.Tasks["MainTask"]!;
        task.Priority = 5;
        task.WatchdogMs = 100;
        task.DisableUpdateOutputs = true;
        task.InhibitTask = true;

        var back = L5xReader.Read(L5xWriter.Write(p));
        var t2 = back.Controller.Tasks["MainTask"]!;
        Program.AssertEqual(5, t2.Priority, "Priority round-trips");
        Program.AssertEqual(100, t2.WatchdogMs, "Watchdog round-trips");
        Program.Assert(t2.DisableUpdateOutputs, "DisableUpdateOutputs round-trips");
        Program.Assert(t2.InhibitTask, "InhibitTask round-trips");
        Program.AssertEqual(10, new OpenLogix5000.Core.Model.Task().Priority, "Studio default priority is 10");
        Program.AssertEqual(500, new OpenLogix5000.Core.Model.Task().WatchdogMs, "Studio default watchdog is 500");
    }

    // ---------- module I/O tree (Update 60) ----------

    /// <summary>The L5Sharp test fixture carries a 36-module I/O topology (flat L5X list with
    /// ParentModule + Port-Address slot references). The reader must rebuild the parent/child tree and
    /// capture identity (vendor/product/revision), port type, EKey state, and slot.</summary>
    private static void ModuleTreeImport()
    {
        var p = L5xReader.ReadFile(Fixture("full-project-test.L5Sharp.Test.L5X"));
        var locals = p.Controller.Io.LocalModules;

        // 35 modules in the tree (36 <Module> elements minus the "Local" controller chassis).
        Program.AssertEqual(35, CountTree(locals), "total modules in tree");
        Program.Assert(locals.Count > 0, "has top-level local modules");

        // The 1756-EN2T ethernet module at slot 7 with 3 children (L1M1, L1M2, L1M3).
        var en2t = locals.FirstOrDefault(m => m.ModuleName == "Local_Mod_1");
        Program.Assert(en2t != null, "Local_Mod_1 (1756-EN2T) imported");
        Program.AssertEqual("1756-EN2T", en2t!.CatalogNumber, "EN2T catalog number");
        Program.AssertEqual(7, en2t.Slot, "EN2T slot from ICP port Address");
        Program.AssertEqual("ICP", en2t.PortType, "EN2T port type");
        Program.AssertEqual(1, en2t.Vendor, "EN2T vendor (Rockwell)");
        Program.AssertEqual(12, en2t.ProductType, "EN2T product type");
        Program.AssertEqual(166, en2t.ProductCode, "EN2T product code");
        Program.AssertEqual(11, en2t.MajorRevision, "EN2T major revision");
        Program.AssertEqual("CompatibleModule", en2t.EKeyState, "EN2T EKey state");
        Program.AssertEqual(3, en2t.Children.Count, "EN2T has 3 child modules");

        // Nested chain: Local_Mod_1 -> L1M1 (1756-EN2T) -> L1M1D1 (1756-IT6I analog input).
        var l1m1 = en2t.Children.FirstOrDefault(c => c.ModuleName == "L1M1");
        Program.Assert(l1m1 != null, "L1M1 nested under EN2T");
        Program.AssertEqual("1756-EN2T", l1m1!.CatalogNumber, "L1M1 catalog");
        var it6i = l1m1.Children.FirstOrDefault(c => c.ModuleName == "L1M1D1");
        Program.Assert(it6i != null, "L1M1D1 nested under L1M1");
        Program.AssertEqual("1756-IT6I", it6i!.CatalogNumber, "L1M1D1 analog input catalog");

        // A POINT Flex module (1734-AENT) hangs off the EN2T too.
        var aent = en2t.Children.FirstOrDefault(c => c.ModuleName == "L1M2");
        Program.Assert(aent != null, "L1M2 (1734-AENT POINT) imported");
        Program.AssertEqual("1734-AENT/B", aent!.CatalogNumber, "POINT adapter catalog");

        // FlexLogix (5094-AEN2TR) with 7 children.
        var flex = locals.FirstOrDefault(m => m.ModuleName == "FlexIO");
        Program.Assert(flex != null, "FlexIO (5094 FlexLogix) imported");
        Program.AssertEqual(7, flex!.Children.Count, "FlexLogix has 7 children");
    }

    /// <summary>Module identity + tree must survive both the L5X write/read and the native .olx5
    /// round-trips (the writer used to emit hardcoded placeholder identity).</summary>
    private static void ModuleTreeRoundTrip()
    {
        var original = L5xReader.ReadFile(Fixture("full-project-test.L5Sharp.Test.L5X"));
        int before = CountTree(original.Controller.Io.LocalModules);

        // L5X round-trip.
        var back = L5xReader.Read(L5xWriter.Write(original));
        Program.AssertEqual(before, CountTree(back.Controller.Io.LocalModules), "module count survives L5X round-trip");
        var en2t = back.Controller.Io.LocalModules.FirstOrDefault(m => m.ModuleName == "Local_Mod_1");
        Program.Assert(en2t != null, "Local_Mod_1 survives L5X round-trip");
        Program.AssertEqual("1756-EN2T", en2t!.CatalogNumber, "catalog survives");
        Program.AssertEqual(166, en2t.ProductCode, "product code survives");
        Program.AssertEqual("CompatibleModule", en2t.EKeyState, "EKey state survives");
        Program.AssertEqual(3, en2t.Children.Count, "child count survives");

        // Native .olx5 round-trip.
        var path = Path.Combine(ScratchDir, "module-roundtrip.olx5");
        ProjectStore.Save(original, path);
        var nat = ProjectStore.Load(path);
        Program.AssertEqual(before, CountTree(nat.Controller.Io.LocalModules), "module count survives native round-trip");
        var natEn2t = nat.Controller.Io.LocalModules.FirstOrDefault(m => m.ModuleName == "Local_Mod_1");
        Program.Assert(natEn2t != null, "Local_Mod_1 survives native round-trip");
        Program.AssertEqual(11, natEn2t!.MajorRevision, "revision survives native round-trip");
        Program.AssertEqual("ICP", natEn2t.PortType, "port type survives native round-trip");
    }

    private static int CountTree(System.Collections.Generic.IEnumerable<IoModule> modules)
    {
        int n = 0;
        foreach (var m in modules) n += 1 + CountTree(m.Children);
        return n;
    }

    /// <summary>Update 65: an SFC routine's step/transition chart survives both the L5X round-trip
    /// (via the v38 SFCContentType &lt;SFCContent&gt; elements) and the native .olx5 round-trip
    /// (via the new SfcChartDto), so charts edited in the SFC editor persist.</summary>
    private static void SfcChartRoundTrip()
    {
        var p = Project.CreateNew("SfcCtrl", "1756-L83E", "Sfc");
        var prog = p.Controller.Tasks["MainTask"]!.Programs["MainProgram"]!;
        var sfc = new Routine { Name = "Seq", Language = RoutineLanguage.SFC, Sfc = new SfcChart() };
        sfc.Sfc.Steps.Add(new SfcStep { Name = "Idle", StepTag = "IdleTag" });
        sfc.Sfc.Steps.Add(new SfcStep { Name = "Run", StepTag = "RunTag" });
        sfc.Sfc.Steps[0].Actions.Add("MOV(1, S0)");
        sfc.Sfc.Steps[1].Actions.Add("MOV(1, S1)");
        sfc.Sfc.Transitions.Add(new SfcTransition { Condition = "XIC(Go)", StateBitTag = "GoState" });
        prog.Routines.Add(sfc);

        // L5X round-trip.
        var back = L5xReader.Read(L5xWriter.Write(p));
        var sfcBack = back.Controller.Tasks["MainTask"]!.Programs["MainProgram"]!.Routines.Find("Seq");
        Program.Assert(sfcBack != null && sfcBack.Sfc != null, "SFC routine survives L5X round-trip");
        Program.AssertEqual(2, sfcBack!.Sfc!.Steps.Count, "step count survives L5X");
        Program.AssertEqual("Idle", sfcBack.Sfc.Steps[0].Name, "step name survives L5X");
        Program.AssertEqual("MOV(1, S0)", sfcBack.Sfc.Steps[0].Actions[0], "step action survives L5X");
        Program.AssertEqual(1, sfcBack.Sfc.Transitions.Count, "transition count survives L5X");
        Program.AssertEqual("XIC(Go)", sfcBack.Sfc.Transitions[0].Condition, "transition condition survives L5X");

        // Native .olx5 round-trip.
        var path = Path.Combine(ScratchDir, "sfc-roundtrip.olx5");
        ProjectStore.Save(p, path);
        var nat = ProjectStore.Load(path);
        var sfcNat = nat.Controller.Tasks["MainTask"]!.Programs["MainProgram"]!.Routines.Find("Seq");
        Program.Assert(sfcNat != null && sfcNat.Sfc != null, "SFC routine survives native round-trip");
        Program.AssertEqual(2, sfcNat!.Sfc!.Steps.Count, "step count survives native");
        Program.AssertEqual("Run", sfcNat.Sfc.Steps[1].Name, "step name survives native");
        Program.AssertEqual("MOV(1, S1)", sfcNat.Sfc.Steps[1].Actions[0], "step action survives native");
        Program.AssertEqual("XIC(Go)", sfcNat.Sfc.Transitions[0].Condition, "transition condition survives native");

        // Update 69: branching surface (branches/links/stops) survives both round-trips.
        var p2 = Project.CreateNew("SfcCtrl", "1756-L83E", "Sfc");
        var prog2 = p2.Controller.Tasks["MainTask"]!.Programs["MainProgram"]!;
        var sfc2 = new Routine { Name = "Branch", Language = RoutineLanguage.SFC, Sfc = new SfcChart() };
        sfc2.Sfc.Steps.Add(new SfcStep { Id = 1, Name = "Start" });
        sfc2.Sfc.Steps.Add(new SfcStep { Id = 2, Name = "LegA" });
        sfc2.Sfc.Steps.Add(new SfcStep { Id = 3, Name = "LegB" });
        sfc2.Sfc.Transitions.Add(new SfcTransition { Id = 11, Condition = "" });
        sfc2.Sfc.Transitions.Add(new SfcTransition { Id = 12, Condition = "XIC(XA)" });
        sfc2.Sfc.Branches.Add(new SfcBranch { Id = 5, SourceId = 1, Kind = SfcBranchKind.Simultaneous, Flow = SfcBranchFlow.Diverge });
        sfc2.Sfc.Branches[0].Legs.Add(new SfcLeg { Id = 1, TargetId = 12 });
        sfc2.Sfc.Branches[0].Legs.Add(new SfcLeg { Id = 2, TargetId = 13 });
        sfc2.Sfc.Links.Add(new SfcDirectedLink { FromId = 1, ToId = 12 });
        sfc2.Sfc.Links.Add(new SfcDirectedLink { FromId = 12, ToId = 2 });
        sfc2.Sfc.Stops.Add(new SfcStop { Id = 20, Operand = "EndStop" });
        prog2.Routines.Add(sfc2);

        var back2 = L5xReader.Read(L5xWriter.Write(p2));
        var sfc2Back = back2.Controller.Tasks["MainTask"]!.Programs["MainProgram"]!.Routines.Find("Branch");
        Program.Assert(sfc2Back != null && sfc2Back.Sfc != null, "branching SFC survives L5X round-trip");
        Program.AssertEqual(1, sfc2Back!.Sfc!.Branches.Count, "branch count survives L5X");
        Program.AssertEqual(SfcBranchKind.Simultaneous, sfc2Back.Sfc.Branches[0].Kind, "branch kind survives L5X");
        Program.AssertEqual(1, sfc2Back.Sfc.Branches[0].SourceId, "branch source survives L5X");
        Program.AssertEqual(2, sfc2Back.Sfc.Branches[0].Legs.Count, "leg count survives L5X");
        Program.AssertEqual(12, sfc2Back.Sfc.Branches[0].Legs[0].TargetId, "leg target survives L5X");
        Program.AssertEqual(2, sfc2Back.Sfc.Links.Count, "link count survives L5X");
        Program.AssertEqual(1, sfc2Back.Sfc.Links[0].FromId, "link from-id survives L5X");
        Program.AssertEqual(1, sfc2Back.Sfc.Steps[0].Id, "step id survives L5X");
        Program.AssertEqual(11, sfc2Back.Sfc.Transitions[0].Id, "transition id survives L5X");
        Program.AssertEqual(1, sfc2Back.Sfc.Stops.Count, "stop survives L5X");
        Program.AssertEqual("EndStop", sfc2Back.Sfc.Stops[0].Operand, "stop operand survives L5X");

        var path2 = Path.Combine(ScratchDir, "sfc-branch-roundtrip.olx5");
        ProjectStore.Save(p2, path2);
        var nat2 = ProjectStore.Load(path2);
        var sfc2Nat = nat2.Controller.Tasks["MainTask"]!.Programs["MainProgram"]!.Routines.Find("Branch");
        Program.Assert(sfc2Nat != null && sfc2Nat.Sfc != null, "branching SFC survives native round-trip");
        Program.AssertEqual(1, sfc2Nat!.Sfc!.Branches.Count, "branch count survives native");
        Program.AssertEqual(SfcBranchKind.Simultaneous, sfc2Nat.Sfc.Branches[0].Kind, "branch kind survives native");
        Program.AssertEqual(2, sfc2Nat.Sfc.Links.Count, "link count survives native");
        Program.AssertEqual(1, sfc2Nat.Sfc.Stops.Count, "stop survives native");
    }

    /// <summary>Update 67: an FBD routine's block/wire graph survives both the L5X round-trip (via the
    /// v38 FBDContentType &lt;FBDContent&gt;&lt;Sheet&gt;&lt;Block&gt;/&lt;Wire&gt;) and the native .olx5
    /// round-trip (via FbdContentDto), so diagrams edited in the FBD editor persist.</summary>
    private static void FbdRoundTrip()
    {
        var p = Project.CreateNew("FbdCtrl", "1756-L83E", "Fbd");
        var prog = p.Controller.Tasks["MainTask"]!.Programs["MainProgram"]!;
        var fbd = new Routine { Name = "Logic", Language = RoutineLanguage.FunctionBlock, Fbd = new FbdContent() };
        fbd.Fbd.Blocks.Add(new FbdBlock { Id = 1, X = 40, Y = 40, Mnemonic = "XIC" });
        fbd.Fbd.Blocks[0].Operands.Add("Start");
        fbd.Fbd.Blocks.Add(new FbdBlock { Id = 2, X = 240, Y = 40, Mnemonic = "OTE" });
        fbd.Fbd.Blocks[1].Operands.Add("Out");
        fbd.Fbd.Wires.Add(new FbdWire { FromId = 1, FromParam = "", ToId = 2, ToParam = "" });
        prog.Routines.Add(fbd);

        // L5X round-trip.
        var back = L5xReader.Read(L5xWriter.Write(p));
        var fbdBack = back.Controller.Tasks["MainTask"]!.Programs["MainProgram"]!.Routines.Find("Logic");
        Program.Assert(fbdBack != null && fbdBack.Fbd != null, "FBD routine survives L5X round-trip");
        Program.AssertEqual(2, fbdBack!.Fbd!.Blocks.Count, "block count survives L5X");
        Program.AssertEqual("XIC", fbdBack.Fbd.Blocks[0].Mnemonic, "block mnemonic survives L5X");
        Program.AssertEqual("Start", fbdBack.Fbd.Blocks[0].Operands[0], "block operand survives L5X");
        Program.AssertEqual(1, fbdBack.Fbd.Wires.Count, "wire count survives L5X");
        Program.AssertEqual(1, fbdBack.Fbd.Wires[0].FromId, "wire from-id survives L5X");
        Program.AssertEqual(2, fbdBack.Fbd.Wires[0].ToId, "wire to-id survives L5X");

        // Native .olx5 round-trip.
        var path = Path.Combine(ScratchDir, "fbd-roundtrip.olx5");
        ProjectStore.Save(p, path);
        var nat = ProjectStore.Load(path);
        var fbdNat = nat.Controller.Tasks["MainTask"]!.Programs["MainProgram"]!.Routines.Find("Logic");
        Program.Assert(fbdNat != null && fbdNat.Fbd != null, "FBD routine survives native round-trip");
        Program.AssertEqual(2, fbdNat!.Fbd!.Blocks.Count, "block count survives native");
        Program.AssertEqual("OTE", fbdNat.Fbd.Blocks[1].Mnemonic, "block mnemonic survives native");
        Program.AssertEqual(1, fbdNat.Fbd.Wires.Count, "wire count survives native");
    }
}