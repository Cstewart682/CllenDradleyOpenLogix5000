using System.Xml.Linq;
using OpenLogix5000.Core.Model;
using Task = OpenLogix5000.Core.Model.Task;

namespace OpenLogix5000.Core.L5x;

/// <summary>
/// Reads an L5X file into a <see cref="Project"/>. Handles controller exports (the shape in
/// ref-l5x) and AOI-definition exports. Ladder text is re-parsed into the semantic rung tree via
/// <see cref="L5k.L5kRungText"/>; a rung that fails to parse is kept as an empty rung with the
/// original text preserved in a PARSE-ERROR comment (lenient import, reported via L5xReadReport).
/// </summary>
public static class L5xReader
{
    public sealed class L5xReadReport
    {
        public List<string> Warnings { get; } = new();
        public int RungParseFailures { get; set; }
    }

    public static Project Read(string xml) => Read(xml, out _);

    public static Project Read(string xml, out L5xReadReport report)
    {
        report = new L5xReadReport();
        var doc = XDocument.Parse(xml);
        var root = doc.Root ?? throw new InvalidDataException("L5X file has no root element");
        if (root.Name.LocalName != "RSLogix5000Content")
            throw new InvalidDataException($"Unexpected L5X root element '{root.Name.LocalName}'");

        // Programs are collected before tasks (tasks reference programs by name); this map
        // bridges the two passes. Local so repeated reads never share state.
        var pendingPrograms = new Dictionary<string, Program>(StringComparer.OrdinalIgnoreCase);

        var ctrlEl = root.Element("Controller") ?? throw new InvalidDataException("L5X file has no <Controller>");
        var project = new Project();

        // Controller header
        var ctrl = project.Controller;
        ctrl.Name = (string?)ctrlEl.Attribute("Name") ?? "Controller";
        ctrl.CatalogNumber = (string?)ctrlEl.Attribute("ProcessorType") ?? ctrl.CatalogNumber;
        if (int.TryParse((string?)ctrlEl.Attribute("MajorRev"), out var maj)) ctrl.MajorRevision = maj;
        if (int.TryParse((string?)ctrlEl.Attribute("MinorRev"), out var min)) ctrl.MinorRevision = min;
        if (DateTime.TryParseExact((string?)ctrlEl.Attribute("ProjectCreationDate"),
                "ddd MMM d HH:mm:ss yyyy", System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out var created))
            ctrl.Info.Created = created;
        if (DateTime.TryParseExact((string?)ctrlEl.Attribute("LastModifiedDate"),
                "ddd MMM d HH:mm:ss yyyy", System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out var modified))
            ctrl.Info.Modified = modified;
        var descEl = ctrlEl.Element("Description");
        if (descEl != null) ctrl.Description = descEl.Value;

        // Data types (UDTs)
        foreach (var typeEl in ctrlEl.Element("DataTypes")?.Elements("DataType") ?? Enumerable.Empty<XElement>())
        {
            var udt = new UserDataType
            {
                Name = (string?)typeEl.Attribute("Name") ?? "",
                Family = (string?)typeEl.Attribute("Family"),
                Description = typeEl.Element("Description")?.Value ?? "",
            };
            foreach (var mEl in typeEl.Element("Members")?.Elements("Member") ?? Enumerable.Empty<XElement>())
            {
                int dim = int.TryParse((string?)mEl.Attribute("Dimension"), out var d) ? d : 0;
                var member = new UdtMember
                {
                    Name = (string?)mEl.Attribute("Name") ?? "",
                    DataTypeName = (string?)mEl.Attribute("DataType") ?? "DINT",
                    Description = mEl.Element("Description")?.Value ?? "",
                };
                if (dim > 0) member.Dimensions = new[] { dim };
                if (member.DataTypeName.Equals("STRING", StringComparison.OrdinalIgnoreCase) && dim > 0)
                    member.StringCapacity = 0; // default capacity; per-member capacity editing is a later milestone
                udt.Members.Add(member);
            }
            ctrl.DataTypes.Add(udt);
        }

        // Add-on instruction definitions
        foreach (var aoiEl in ctrlEl.Element("AddOnInstructionDefinitions")?.Elements("AddOnInstructionDefinition")
                     ?? Enumerable.Empty<XElement>())
        {
            var aoi = new AddOnInstruction
            {
                Name = (string?)aoiEl.Attribute("Name") ?? "",
                Description = aoiEl.Element("Description")?.Value ?? "",
            };
            var rev = (string?)aoiEl.Attribute("Revision");
            if (!string.IsNullOrEmpty(rev))
            {
                var parts = rev.Split('.');
                if (parts.Length > 0 && int.TryParse(parts[0], out var rm)) aoi.RevisionMajor = rm;
                if (parts.Length > 1 && int.TryParse(parts[1], out var rn)) aoi.RevisionMinor = rn;
            }

            foreach (var pEl in aoiEl.Element("Parameters")?.Elements("Parameter") ?? Enumerable.Empty<XElement>())
            {
                var p = new AoiParameter
                {
                    Name = (string?)pEl.Attribute("Name") ?? "",
                    DataTypeName = (string?)pEl.Attribute("DataType") ?? "DINT",
                    Description = pEl.Element("Description")?.Value ?? "",
                    DefaultValue = pEl.Elements("DefaultData").FirstOrDefault(d =>
                        (string?)d.Attribute("Format") == "L5K")?.Value ?? "",
                };
                p.Direction = (string?)pEl.Attribute("Usage") switch
                {
                    "Output" => AoiParameterDirection.Output,
                    "InOut" => AoiParameterDirection.InOut,
                    "Local" => AoiParameterDirection.Local,
                    _ => AoiParameterDirection.Input,
                };
                var dims = (string?)pEl.Attribute("Dimensions");
                if (!string.IsNullOrEmpty(dims))
                    p.Dimensions = dims.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                        .Select(s => int.TryParse(s, out var v) ? v : 1).ToArray();
                aoi.Parameters.Add(p);
            }

            foreach (var ltEl in aoiEl.Element("LocalTags")?.Elements("LocalTag") ?? Enumerable.Empty<XElement>())
            {
                var t = ReadTag(ltEl, "DefaultData");
                aoi.LocalTags.Add(t);
            }

            foreach (var rEl in aoiEl.Element("Routines")?.Elements("Routine") ?? Enumerable.Empty<XElement>())
                aoi.Routines.Add(ReadRoutine(rEl, report));

            ctrl.AddOnInstructions.Add(aoi);
        }

        // Controller-scoped tags
        foreach (var tEl in ctrlEl.Element("Tags")?.Elements("Tag") ?? Enumerable.Empty<XElement>())
            ctrl.ControllerTags.Add(ReadTag(tEl, "Data"));

        // Programs (before tasks: tasks reference programs by name)
        foreach (var pEl in ctrlEl.Element("Programs")?.Elements("Program") ?? Enumerable.Empty<XElement>())
        {
            var program = new Program
            {
                Name = (string?)pEl.Attribute("Name") ?? "Program",
                MainRoutineName = (string?)pEl.Attribute("MainRoutineName") ?? "MainRoutine",
                Description = pEl.Element("Description")?.Value ?? "",
            };
            // Studio writes Disabled="true|false"; older/hand-edited files use Enable="true|false".
            var disabled = (string?)pEl.Attribute("Disabled");
            var enable = (string?)pEl.Attribute("Enable");
            program.Enabled = disabled != null
                ? disabled.Trim().ToLowerInvariant() != "true"
                : enable?.Trim().ToLowerInvariant() != "false";

            foreach (var tEl in pEl.Element("Tags")?.Elements("Tag") ?? Enumerable.Empty<XElement>())
                program.Tags.Add(ReadTag(tEl, "Data"));

            foreach (var rEl in pEl.Element("Routines")?.Elements("Routine") ?? Enumerable.Empty<XElement>())
                program.Routines.Add(ReadRoutine(rEl, report));

            // Programs live on the task that schedules them; unscheduled ones are attached to a
            // task after the task pass (see below).
            pendingPrograms[program.Name] = program;
        }

        // Tasks
        foreach (var tEl in ctrlEl.Element("Tasks")?.Elements("Task") ?? Enumerable.Empty<XElement>())
        {
            var task = new Task
            {
                Name = (string?)tEl.Attribute("Name") ?? "MainTask",
                Type = L5xFormat.TaskTypeFromL5x((string?)tEl.Attribute("Type")),
                Description = tEl.Element("Description")?.Value ?? "",
            };
            if (int.TryParse((string?)tEl.Attribute("Rate"), out var rate)) task.RateMs = rate;
            if (int.TryParse((string?)tEl.Attribute("Priority"), out var prio)) task.Priority = prio;
            if (int.TryParse((string?)tEl.Attribute("Watchdog"), out var watchdog)) task.WatchdogMs = watchdog;
            if (bool.TryParse((string?)tEl.Attribute("DisableUpdateOutputs"), out var duo)) task.DisableUpdateOutputs = duo;
            if (bool.TryParse((string?)tEl.Attribute("InhibitTask"), out var inhibit)) task.InhibitTask = inhibit;

            foreach (var spEl in tEl.Element("ScheduledPrograms")?.Elements("ScheduledProgram")
                         ?? Enumerable.Empty<XElement>())
            {
                var name = (string?)spEl.Attribute("Name") ?? "";
                if (pendingPrograms.Remove(name, out var program))
                    task.Programs.Add(program);
                else
                    report.Warnings.Add($"Task '{task.Name}' schedules unknown program '{name}'");
            }
            ctrl.Tasks.Add(task);
        }

        // Any program not scheduled by a task: attach to the first task (or create MainTask).
        foreach (var program in pendingPrograms.Values)
        {
            var task = ctrl.Tasks.Count > 0 ? ctrl.Tasks.Order[0] : null;
            if (task == null)
            {
                task = new Task { Name = "MainTask", Type = TaskType.Continuous };
                ctrl.Tasks.Add(task);
            }
            task.Programs.Add(program);
            report.Warnings.Add($"Program '{program.Name}' was not scheduled by any task; attached to '{task.Name}'");
        }

        // Modules: full tree import (Update 60). L5X writes a FLAT <Module> list where each module
        // references its parent via ParentModule (+ ParentModPortId) and its slot via a Port Address
        // (ICP ports). We rebuild the parent/child tree, capture identity (vendor/product/revision),
        // port type, EKey state, and inhibited/major-fault flags. The "Local" controller module seeds
        // the chassis; everything else hangs off it (or off an expansion interface).
        ReadModules(ctrlEl, ctrl, report);

        return project;
    }

    private static void ReadModules(XElement ctrlEl, Controller ctrl, L5xReadReport report)
    {
        var moduleEls = ctrlEl.Element("Modules")?.Elements("Module").ToList() ?? new List<XElement>();
        if (moduleEls.Count == 0) return;

        // First pass: create every module node + index by L5X Name.
        var byName = new Dictionary<string, IoModule>(StringComparer.OrdinalIgnoreCase);
        foreach (var mEl in moduleEls)
        {
            var name = (string?)mEl.Attribute("Name") ?? "";
            if (name.Length == 0) continue;
            var mod = new IoModule
            {
                ModuleName = name,
                CatalogNumber = (string?)mEl.Attribute("CatalogNumber") ?? "",
                Description = mEl.Element("Description")?.Value ?? "",
                ParentModule = (string?)mEl.Attribute("ParentModule") ?? "",
                PortType = "",
                Inhibited = bool.TryParse((string?)mEl.Attribute("Inhibited"), out var inh) && inh,
                MajorFault = bool.TryParse((string?)mEl.Attribute("MajorFault"), out var mf) && mf,
                Vendor = int.TryParse((string?)mEl.Attribute("Vendor"), out var v) ? v : 1,
                ProductType = int.TryParse((string?)mEl.Attribute("ProductType"), out var pt) ? pt : 0,
                ProductCode = int.TryParse((string?)mEl.Attribute("ProductCode"), out var pc) ? pc : 0,
                MajorRevision = int.TryParse((string?)mEl.Attribute("Major"), out var maj) ? maj : 1,
                MinorRevision = int.TryParse((string?)mEl.Attribute("Minor"), out var min) ? min : 0,
                ParentModPortId = int.TryParse((string?)mEl.Attribute("ParentModPortId"), out var pp) ? pp : 1,
                EKeyState = (string?)mEl.Element("EKey")?.Attribute("State") ?? "",
            };
            // Slot + port type from the module's first connection Port (ICP Address = backplane slot).
            var port = mEl.Element("Ports")?.Elements("Port").FirstOrDefault();
            if (port != null)
            {
                mod.PortType = (string?)port.Attribute("Type") ?? "";
                if (int.TryParse((string?)port.Attribute("Address"), out var addr)) mod.Slot = addr;
            }
            byName[name] = mod;
        }

        // Second pass: link children to parents. A module whose ParentModule is "Local" (the controller)
        // or that has no resolvable parent becomes a top-level local module; nested ones attach to parent.
        foreach (var (name, mod) in byName)
        {
            if (name.Equals("Local", StringComparison.OrdinalIgnoreCase)) continue; // the controller chassis itself
            if (!string.IsNullOrEmpty(mod.ParentModule) && byName.TryGetValue(mod.ParentModule, out var parent)
                && !parent.ModuleName.Equals("Local", StringComparison.OrdinalIgnoreCase))
            {
                parent.Children.Add(mod);
            }
            else
            {
                ctrl.Io.LocalModules.Add(mod);
            }
        }
    }

    public static Project ReadFile(string path) => Read(File.ReadAllText(path));

    public static Project ReadFile(string path, out L5xReadReport report) => Read(File.ReadAllText(path), out report);

    private static Tag ReadTag(XElement el, string dataElementName)
    {
        var t = new Tag
        {
            Name = (string?)el.Attribute("Name") ?? "",
            DataTypeName = (string?)el.Attribute("DataType") ?? "DINT",
            Radix = L5xFormat.RadixFromL5x((string?)el.Attribute("Radix")),
            ExternalAccess = ((string?)el.Attribute("ExternalAccess")) != "None",
            Description = el.Element("Description")?.Value ?? "",
        };

        var dims = (string?)el.Attribute("Dimensions");
        if (!string.IsNullOrEmpty(dims))
            t.Dimensions = dims.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Select(s => int.TryParse(s, out var v) ? v : 1).ToArray();

        var data = el.Elements(dataElementName).FirstOrDefault(d =>
            (string?)d.Attribute("Format") == "L5K")?.Value ?? "";

        if (t.DataTypeName.Equals("STRING", StringComparison.OrdinalIgnoreCase))
        {
            var decoded = L5xFormat.DecodeStringLiteral(data);
            t.InitialValue = decoded.Length > 0 ? $"'{decoded}'" : "";
        }
        else
        {
            t.InitialValue = data.Trim();
        }

        t.AliasFor = (string?)el.Attribute("AliasFor") ?? "";
        var alias = el.Element("AliasBaseTag"); // tolerate the element form too
        if (alias != null) t.AliasFor = (string?)alias.Attribute("Name") ?? t.AliasFor;

        return t;
    }

    private static Routine ReadRoutine(XElement el, L5xReadReport report)
    {
        var routine = new Routine
        {
            Name = (string?)el.Attribute("Name") ?? "Routine",
            // Studio writes the language on the "Type" attribute (RLL/ST/FBD/SFC); "Language"
            // is accepted as a fallback for hand-edited files.
            Language = L5xFormat.LanguageFromL5x(
                (string?)el.Attribute("Type") ?? (string?)el.Attribute("Language")),
            Description = el.Element("Description")?.Value ?? "",
        };

        var st = el.Element("STContent");
        if (st != null)
        {
            routine.Language = RoutineLanguage.StructuredText;
            routine.TextSource = string.Join('\n',
                st.Elements("Line").Select(l => l.Value));
            return routine;
        }

        // Update 65/69: SFC routines carry <SFCContent> with <Step>/<Transition> elements (v38 XSD
        // SFCContentType). The linear step→transition model maps Steps[i] + Transitions[i]; Update 69
        // adds the branching surface: <Branch> (Selection/Simultaneous, Diverge/Converge) with <Leg>,
        // <DirectedLink> (FromID/ToID explicit connections) and <Stop>. Step/Transition @ID are read
        // so links/branches can address elements; X/Y layout is not retained (flagged HARDWARE_PENDING).
        var sfcEl = el.Element("SFCContent");
        if (sfcEl != null)
        {
            routine.Language = RoutineLanguage.SFC;
            routine.Sfc = new SfcChart();
            foreach (var stepEl in sfcEl.Elements("Step"))
            {
                var step = new SfcStep
                {
                    Id = int.TryParse((string?)stepEl.Attribute("ID"), out var sid) ? sid : 0,
                    Name = (string?)stepEl.Attribute("Operand") ?? $"Step{routine.Sfc.Steps.Count}",
                    StepTag = (string?)stepEl.Attribute("Operand") ?? "",
                };
                foreach (var actionEl in stepEl.Elements("Action"))
                {
                    var body = actionEl.Element("Body")?.Element("STContent");
                    if (body != null)
                        foreach (var line in body.Elements("Line"))
                            if (!string.IsNullOrWhiteSpace(line.Value)) step.Actions.Add(line.Value.Trim());
                }
                routine.Sfc.Steps.Add(step);
            }
            foreach (var transEl in sfcEl.Elements("Transition"))
            {
                var trans = new SfcTransition
                {
                    Id = int.TryParse((string?)transEl.Attribute("ID"), out var tid) ? tid : 0,
                };
                var cond = transEl.Element("Condition")?.Element("STContent");
                if (cond != null)
                    trans.Condition = string.Join("\n", cond.Elements("Line").Select(l => l.Value)).Trim();
                routine.Sfc.Transitions.Add(trans);
            }
            // Update 69: branches — BranchType (Selection/Simultaneous), BranchFlow (Diverge/Converge),
            // Legs (target binding is the OpenLogix5000 extension: Leg/@TargetId when present, else the
            // leg's position maps to a DirectedLink out of the branch source — see the writer).
            foreach (var branchEl in sfcEl.Elements("Branch"))
            {
                var branch = new SfcBranch
                {
                    Id = int.TryParse((string?)branchEl.Attribute("ID"), out var bid) ? bid : 0,
                    Kind = (string?)branchEl.Attribute("BranchType") == "Simultaneous"
                        ? SfcBranchKind.Simultaneous : SfcBranchKind.Selection,
                    Flow = (string?)branchEl.Attribute("BranchFlow") == "Converge"
                        ? SfcBranchFlow.Converge : SfcBranchFlow.Diverge,
                };
                // The branch source is carried on Leg/@SourceId (OpenLogix5000 extension) or inferred
                // as the single DirectedLink source pointing at the branch's legs.
                foreach (var legEl in branchEl.Elements("Leg"))
                {
                    var leg = new SfcLeg
                    {
                        Id = int.TryParse((string?)legEl.Attribute("ID"), out var lid) ? lid : 0,
                        TargetId = int.TryParse((string?)legEl.Attribute("TargetId"), out var ltid) ? ltid : 0,
                        Forced = (string?)legEl.Attribute("Force") == "FALSE",
                    };
                    branch.Legs.Add(leg);
                    if (branch.SourceId == 0 && int.TryParse((string?)legEl.Attribute("SourceId"), out var src))
                        branch.SourceId = src;
                }
                routine.Sfc.Branches.Add(branch);
            }
            foreach (var linkEl in sfcEl.Elements("DirectedLink"))
            {
                routine.Sfc.Links.Add(new SfcDirectedLink
                {
                    FromId = int.TryParse((string?)linkEl.Attribute("FromID"), out var fid) ? fid : 0,
                    ToId = int.TryParse((string?)linkEl.Attribute("ToID"), out var tid2) ? tid2 : 0,
                });
            }
            foreach (var stopEl in sfcEl.Elements("Stop"))
            {
                routine.Sfc.Stops.Add(new SfcStop
                {
                    Id = int.TryParse((string?)stopEl.Attribute("ID"), out var sid2) ? sid2 : 0,
                    Operand = (string?)stopEl.Attribute("Operand") ?? "",
                });
            }
            return routine;
        }

        // Update 67: FBD routines carry <FBDContent><Sheet> with <Block>/<Wire> elements (v38 XSD
        // FBDContentType). Block/@Type = mnemonic, @Operand = comma-separated operand list, @X/@Y =
        // position; Wire maps FromID/FromParam -> ToID/ToParam. The simplified block/wire substrate is
        // flagged in HARDWARE_PENDING.
        var fbdEl = el.Element("FBDContent");
        if (fbdEl != null)
        {
            routine.Language = RoutineLanguage.FunctionBlock;
            routine.Fbd = new FbdContent();
            var sheet = fbdEl.Element("Sheet") ?? fbdEl; // tolerate blocks directly under FBDContent
            int fallbackId = 1;
            foreach (var blockEl in sheet.Elements("Block"))
            {
                var block = new FbdBlock
                {
                    Id = int.TryParse((string?)blockEl.Attribute("ID"), out var bid) ? bid : fallbackId++,
                    X = int.TryParse((string?)blockEl.Attribute("X"), out var bx) ? bx : 0,
                    Y = int.TryParse((string?)blockEl.Attribute("Y"), out var by) ? by : 0,
                    Mnemonic = (string?)blockEl.Attribute("Type") ?? "",
                };
                var operand = (string?)blockEl.Attribute("Operand");
                if (!string.IsNullOrWhiteSpace(operand))
                    foreach (var o in operand!.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
                        block.Operands.Add(o);
                routine.Fbd.Blocks.Add(block);
            }
            foreach (var wireEl in sheet.Elements("Wire"))
            {
                routine.Fbd.Wires.Add(new FbdWire
                {
                    FromId = int.TryParse((string?)wireEl.Attribute("FromID"), out var fid) ? fid : 0,
                    FromParam = (string?)wireEl.Attribute("FromParam") ?? "",
                    ToId = int.TryParse((string?)wireEl.Attribute("ToID"), out var tid) ? tid : 0,
                    ToParam = (string?)wireEl.Attribute("ToParam") ?? "",
                });
            }
            return routine;
        }

        routine.Ladder = new LadderContent();
        var rll = el.Element("RLLContent");
        // Studio/L5X place <Rung> elements directly under <RLLContent> (confirmed against the
        // v38 XSD and both sample corpora); a <Rungs> wrapper is tolerated for hand-edited files.
        var rungEls = rll?.Elements("Rung").Any() == true
            ? rll.Elements("Rung")
            : rll?.Element("Rungs")?.Elements("Rung") ?? Enumerable.Empty<XElement>();

        foreach (var rEl in rungEls)
        {
            int number = int.TryParse((string?)rEl.Attribute("Number"), out var n) ? n : 0;
            var text = rEl.Element("Text")?.Value ?? "";
            var comment = rEl.Element("Comment")?.Value ?? "";

            var rung = new LadderRung { Number = number, Comment = comment };
            try
            {
                rung.Root = L5k.L5kRungText.ParseRung(text);
            }
            catch (Exception ex) when (ex is L5k.L5kParseException or FormatException)
            {
                report.RungParseFailures++;
                report.Warnings.Add($"Rung {number} of routine '{routine.Name}' failed to parse: {ex.Message}");
                rung.Comment = $"PARSE-ERROR: {text}";
                rung.Root = L5k.L5kRungText.ParseRung(";");
            }
            routine.Ladder.Rungs.Add(rung);
        }
        return routine;
    }
}