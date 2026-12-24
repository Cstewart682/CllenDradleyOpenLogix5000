using System.Text;
using System.Xml.Linq;
using OpenLogix5000.Core.Model;

namespace OpenLogix5000.Core.L5x;

/// <summary>
/// Writes a <see cref="Project"/> to the L5X interchange format. The element/attribute layout
/// mirrors the ref-l5x corpus (RSLogix 5000 v35-37 exports), so files round-trip through Studio 5000
/// import/export with the fidelity the model supports. Unknown-to-us Studio sections (Trends,
/// DataLogs, ...) are emitted empty, exactly like a fresh project export.
/// </summary>
public static class L5xWriter
{
    public static string Write(Project project)
    {
        var ctrl = project.Controller;

        var root = new XElement("RSLogix5000Content",
            new XAttribute("SchemaRevision", L5xFormat.SchemaRevision),
            new XAttribute("SoftwareRevision", L5xFormat.SoftwareRevision),
            new XAttribute("TargetName", ctrl.Name),
            new XAttribute("TargetType", "Controller"),
            new XAttribute("ContainsContext", "false"),
            new XAttribute("Owner", "OpenLogix5000"),
            new XAttribute("ExportDate", L5xFormat.CTime(DateTime.Now)),
            new XAttribute("ExportOptions", L5xFormat.ExportOptions),
            BuildController(project));

        var doc = new XDocument(new XDeclaration("1.0", "UTF-8", "yes"), root);
        using var sw = new StringWriter(new StringBuilder(1 << 16));
        doc.Save(sw);
        return sw.ToString();
    }

    public static void WriteFile(Project project, string path) =>
        File.WriteAllText(path, Write(project), new UTF8Encoding(false));

    private static XElement BuildController(Project project)
    {
        var ctrl = project.Controller;
        var now = DateTime.Now;

        var el = new XElement("Controller",
            new XAttribute("Use", "Target"),
            new XAttribute("Name", ctrl.Name),
            new XAttribute("ProcessorType", ctrl.CatalogNumber),
            new XAttribute("MajorRev", ctrl.MajorRevision),
            new XAttribute("MinorRev", ctrl.MinorRevision),
            new XAttribute("TimeSlice", "20"),
            new XAttribute("ShareUnusedTimeSlice", "1"),
            new XAttribute("ProjectCreationDate", L5xFormat.CTime(ctrl.Info.Created)),
            new XAttribute("LastModifiedDate", L5xFormat.CTime(ctrl.Info.Modified == default ? now : ctrl.Info.Modified)),
            new XAttribute("SFCExecutionControl", "CurrentActive"),
            new XAttribute("SFCRestartPosition", "MostRecent"),
            new XAttribute("SFCLastScan", "DontScan"),
            new XAttribute("ProjectSN", "16#0000_0000"),
            new XAttribute("MatchProjectToController", "false"),
            new XAttribute("CanUseRPIFromProducer", "false"),
            new XAttribute("InhibitAutomaticFirmwareUpdate", "0"),
            new XAttribute("PassThroughConfiguration", "EnabledWithAppend"),
            new XAttribute("DownloadProjectDocumentationAndExtendedProperties", "true"),
            new XAttribute("DownloadProjectCustomProperties", "true"),
            new XAttribute("ReportMinorOverflow", "false"));

        if (!string.IsNullOrEmpty(ctrl.Description))
            el.Add(new XElement("Description", new XCData(ctrl.Description)));

        el.Add(new XElement("RedundancyInfo",
            new XAttribute("Enabled", "false"),
            new XAttribute("KeepTestEditsOnSwitchOver", "false")));
        el.Add(new XElement("Security",
            new XAttribute("Code", "0"),
            new XAttribute("ChangesToDetect", "16#ffff_ffff_ffff_ffff")));
        el.Add(new XElement("SafetyInfo"));

        el.Add(BuildDataTypes(ctrl));
        el.Add(BuildModules(ctrl));
        el.Add(BuildAois(ctrl));
        el.Add(BuildTags(ctrl.ControllerTags));
        el.Add(BuildPrograms(ctrl));
        el.Add(BuildTasks(ctrl));

        el.Add(new XElement("CST", new XAttribute("MasterID", "0")));
        el.Add(new XElement("WallClockTime",
            new XAttribute("LocalTimeAdjustment", "0"), new XAttribute("TimeZone", "0")));
        el.Add(new XElement("Trends"));
        el.Add(new XElement("DataLogs"));
        el.Add(new XElement("TimeSynchronize",
            new XAttribute("Priority1", "128"), new XAttribute("Priority2", "128"), new XAttribute("PTPEnable", "false")));

        return el;
    }

    private static XElement BuildDataTypes(Controller ctrl)
    {
        var el = new XElement("DataTypes");
        foreach (var udt in ctrl.DataTypes.Order)
        {
            var type = new XElement("DataType",
                new XAttribute("Name", udt.Name),
                new XAttribute("Family", udt.Family ?? "NoFamily"),
                new XAttribute("Class", "User"));
            if (!string.IsNullOrEmpty(udt.Description))
                type.Add(new XElement("Description", new XCData(udt.Description)));

            var members = new XElement("Members");
            foreach (var m in udt.Members)
            {
                int dim = m.Dimensions.Length > 0 ? m.Dimensions[0] : 0;
                members.Add(new XElement("Member",
                    new XAttribute("Name", m.Name),
                    new XAttribute("DataType", m.DataTypeName),
                    new XAttribute("Dimension", dim),
                    new XAttribute("Radix", "NullType"),
                    new XAttribute("Hidden", "false"),
                    new XAttribute("ExternalAccess", "Read/Write"),
                    string.IsNullOrEmpty(m.Description) ? null : new XElement("Description", new XCData(m.Description))));
            }
            type.Add(members);
            el.Add(type);
        }
        return el;
    }

    private static XElement BuildModules(Controller ctrl)
    {
        var el = new XElement("Modules");

        // Local controller module (matches the sample corpus shape).
        el.Add(new XElement("Module",
            new XAttribute("Name", "Local"),
            new XAttribute("CatalogNumber", ctrl.CatalogNumber),
            new XAttribute("Vendor", "1"),
            new XAttribute("ProductType", "14"),
            new XAttribute("ProductCode", "93"),
            new XAttribute("Major", ctrl.MajorRevision),
            new XAttribute("Minor", ctrl.MinorRevision),
            new XAttribute("ParentModule", "Local"),
            new XAttribute("ParentModPortId", "1"),
            new XAttribute("Inhibited", "false"),
            new XAttribute("MajorFault", "true"),
            new XElement("EKey", new XAttribute("State", "ExactMatch")),
            new XElement("Ports",
                new XElement("Port",
                    new XAttribute("Id", "1"),
                    new XAttribute("Address", "0"),
                    new XAttribute("Type", "ICP"),
                    new XAttribute("Upstream", "false"),
                    new XElement("Bus", new XAttribute("Size", Math.Max(1, ctrl.ChassisSize)))))));

        foreach (var mod in ctrl.Io.LocalModules) AddModuleElement(el, mod, "Local");
        return el;
    }

    /// <summary>Write one module (and its children recursively) as an L5X &lt;Module&gt; element.
    /// Identity/topology fields round-trip with the reader (Update 60).</summary>
    private static void AddModuleElement(XElement parent, IoModule mod, string parentName)
    {
        var el = new XElement("Module",
            new XAttribute("Name", string.IsNullOrEmpty(mod.ModuleName) ? $"Slot{mod.Slot}" : mod.ModuleName),
            new XAttribute("CatalogNumber", mod.CatalogNumber),
            new XAttribute("Vendor", mod.Vendor),
            new XAttribute("ProductType", mod.ProductType),
            new XAttribute("ProductCode", mod.ProductCode),
            new XAttribute("Major", mod.MajorRevision),
            new XAttribute("Minor", mod.MinorRevision),
            new XAttribute("ParentModule", string.IsNullOrEmpty(mod.ParentModule) ? parentName : mod.ParentModule),
            new XAttribute("ParentModPortId", mod.ParentModPortId),
            new XAttribute("Inhibited", mod.Inhibited ? "true" : "false"),
            new XAttribute("MajorFault", mod.MajorFault ? "true" : "false"));
        if (!string.IsNullOrEmpty(mod.Description))
            el.Add(new XElement("Description", mod.Description));
        if (!string.IsNullOrEmpty(mod.EKeyState))
            el.Add(new XElement("EKey", new XAttribute("State", mod.EKeyState)));
        // Port: ICP Address carries the backplane slot when known.
        if (mod.Slot > 0 || !string.IsNullOrEmpty(mod.PortType))
        {
            el.Add(new XElement("Ports",
                new XElement("Port",
                    new XAttribute("Id", "1"),
                    new XAttribute("Address", mod.Slot),
                    new XAttribute("Type", string.IsNullOrEmpty(mod.PortType) ? "ICP" : mod.PortType),
                    new XAttribute("Upstream", "true"))));
        }
        parent.Add(el);
        foreach (var child in mod.Children) AddModuleElement(parent, child, el.Attribute("Name")!.Value.ToString());
    }

    private static XElement BuildAois(Controller ctrl)
    {
        var el = new XElement("AddOnInstructionDefinitions");
        foreach (var aoi in ctrl.AddOnInstructions.Order)
        {
            var def = new XElement("AddOnInstructionDefinition",
                new XAttribute("Use", "Target"),
                new XAttribute("Name", aoi.Name),
                new XAttribute("Revision", $"{aoi.RevisionMajor}.{aoi.RevisionMinor}"),
                new XAttribute("Vendor", "OpenLogix5000"),
                new XAttribute("ExecutePrescan", "false"),
                new XAttribute("ExecutePostscan", "false"),
                new XAttribute("ExecuteEnableInFalse", "false"),
                new XAttribute("CreatedDate", DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ")),
                new XAttribute("EditedDate", DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ")),
                new XAttribute("SoftwareRevision", "v" + L5xFormat.SoftwareRevision));

            if (!string.IsNullOrEmpty(aoi.Description))
                def.Add(new XElement("Description", new XCData(aoi.Description)));

            var parameters = new XElement("Parameters");
            foreach (var p in aoi.Parameters)
            {
                var pe = new XElement("Parameter",
                    new XAttribute("Name", p.Name),
                    new XAttribute("TagType", "Base"),
                    new XAttribute("DataType", p.DataTypeName),
                    new XAttribute("Usage", p.Direction switch
                    {
                        AoiParameterDirection.Input => "Input",
                        AoiParameterDirection.Output => "Output",
                        AoiParameterDirection.InOut => "InOut",
                        _ => "Local",
                    }),
                    new XAttribute("Radix", "Decimal"),
                    new XAttribute("Required", p.Direction == AoiParameterDirection.Input ? "true" : "false"),
                    new XAttribute("Visible", "true"));
                if (p.Dimensions.Length > 0)
                    pe.Add(new XAttribute("Dimensions", string.Join(' ', p.Dimensions)));
                if (!string.IsNullOrEmpty(p.Description))
                    pe.Add(new XElement("Description", new XCData(p.Description)));
                if (!string.IsNullOrEmpty(p.DefaultValue))
                {
                    pe.Add(new XElement("DefaultData", new XAttribute("Format", "L5K"), new XCData(p.DefaultValue)));
                    pe.Add(new XElement("DefaultData", new XAttribute("Format", "Decorated"),
                        new XElement("DataValue",
                            new XAttribute("DataType", p.DataTypeName),
                            new XAttribute("Radix", "Decimal"),
                            new XAttribute("Value", p.DefaultValue))));
                }
                parameters.Add(pe);
            }
            def.Add(parameters);

            def.Add(BuildAoiTags("LocalTags", aoi.LocalTags));
            def.Add(BuildRoutines(aoi.Routines));
            el.Add(def);
        }
        return el;
    }

    private static XElement BuildAoiTags(string name, TagCollection tags)
    {
        var el = new XElement(name);
        foreach (var t in tags.Order)
        {
            var te = new XElement("LocalTag",
                new XAttribute("Name", t.Name),
                new XAttribute("DataType", t.DataTypeName),
                new XAttribute("Radix", L5xFormat.RadixToL5x(t.Radix)),
                new XAttribute("ExternalAccess", "None"));
            if (t.Dimensions.Length > 0)
                te.Add(new XAttribute("Dimensions", string.Join(' ', t.Dimensions)));
            var l5k = StringLiteral(t);
            te.Add(new XElement("DefaultData", new XAttribute("Format", "L5K"), new XCData(l5k)));
            te.Add(new XElement("DefaultData", new XAttribute("Format", "Decorated"),
                new XElement("DataValue",
                    new XAttribute("DataType", t.DataTypeName),
                    new XAttribute("Radix", L5xFormat.RadixToL5x(t.Radix)),
                    new XAttribute("Value", l5k))));
            el.Add(te);
        }
        return el;
    }

    private static XElement BuildPrograms(Controller ctrl)
    {
        var el = new XElement("Programs");
        foreach (var program in ctrl.AllPrograms)
        {
            var pe = new XElement("Program",
                new XAttribute("Name", program.Name),
                new XAttribute("TestEdits", "false"),
                new XAttribute("Disabled", program.Enabled ? "false" : "true"),
                new XAttribute("UseAsFolder", "false"),
                new XAttribute("MainRoutineName", program.MainRoutineName));
            if (!string.IsNullOrEmpty(program.Description))
                pe.Add(new XElement("Description", new XCData(program.Description)));

            pe.Add(BuildTags(program.Tags));
            pe.Add(BuildRoutines(program.Routines));
            pe.Add(new XElement("RungComments"));
            pe.Add(new XElement("DataTypes"));
            pe.Add(new XElement("Props"));
            pe.Add(new XElement("Wizard"));
            pe.Add(new XElement("Params"));
            el.Add(pe);
        }
        return el;
    }

    private static XElement BuildRoutines(RoutineCollection routines)
    {
        var el = new XElement("Routines");
        int number = 0;
        foreach (var routine in routines.Order)
        {
            var re = new XElement("Routine",
                new XAttribute("Name", routine.Name),
                new XAttribute("Number", number++),
                new XAttribute("Type", L5xFormat.LanguageToL5x(routine.Language)));
            if (!string.IsNullOrEmpty(routine.Description))
                re.Add(new XElement("Description", new XCData(routine.Description)));

            if (routine.Language == RoutineLanguage.StructuredText)
            {
                var st = new XElement("STContent");
                var lines = (routine.TextSource ?? "").Split('\n');
                for (int i = 0; i < lines.Length; i++)
                    st.Add(new XElement("Line", new XAttribute("Number", i), new XCData(lines[i].TrimEnd('\r'))));
                re.Add(st);
            }
            else if (routine.Language == RoutineLanguage.SFC && routine.Sfc is { } sfc)
            {
                // Update 65/69: emit <SFCContent> with <Step>/<Transition> elements (v38 XSD
                // SFCContentType) plus the Update-69 branching surface: <Branch>/<Leg>,
                // <DirectedLink> and <Stop>. Step/Transition/@ID use the element's effective id so
                // links/branches survive the round-trip. X/Y laid out top-to-bottom so the file is
                // schema-shaped and re-importable.
                var sfcEl = new XElement("SFCContent",
                    new XAttribute("SheetOrientation", "Vertical"));
                int id = 1;
                for (int i = 0; i < sfc.Steps.Count; i++)
                {
                    var step = sfc.Steps[i];
                    int stepId = sfc.StepIdAt(i);
                    var stepEl = new XElement("Step",
                        new XAttribute("ID", stepId),
                        new XAttribute("X", 100),
                        new XAttribute("Y", 100 + i * 200),
                        new XAttribute("Operand", step.Name),
                        new XAttribute("InitialStep", i == 0 ? "Yes" : "No"));
                    foreach (var action in step.Actions)
                    {
                        var actionEl = new XElement("Action",
                            new XAttribute("ID", ++id),
                            new XAttribute("Operand", step.StepTag),
                            new XAttribute("Qualifier", "QualifierTypeNull"),
                            new XAttribute("IsBoolean", "No"));
                        var body = new XElement("Body", new XElement("STContent",
                            new XElement("Line", new XAttribute("Number", 0), new XCData(action))));
                        actionEl.Add(body);
                        stepEl.Add(actionEl);
                    }
                    sfcEl.Add(stepEl);
                }
                for (int i = 0; i < sfc.Transitions.Count; i++)
                {
                    var trans = sfc.Transitions[i];
                    int transId = sfc.TransitionIdAt(i);
                    var transEl = new XElement("Transition",
                        new XAttribute("ID", transId),
                        new XAttribute("X", 100),
                        new XAttribute("Y", 200 + i * 200),
                        new XAttribute("Operand", ""));
                    if (!string.IsNullOrWhiteSpace(trans.Condition))
                    {
                        var cond = new XElement("Condition", new XElement("STContent",
                            new XElement("Line", new XAttribute("Number", 0), new XCData(trans.Condition))));
                        transEl.Add(cond);
                    }
                    sfcEl.Add(transEl);
                }
                // Update 69: branches (BranchType/BranchFlow per the XSD; the leg target binding is the
                // OpenLogix5000 extension carried on Leg/@TargetId + @SourceId so the graph round-trips).
                foreach (var branch in sfc.Branches)
                {
                    var branchEl = new XElement("Branch",
                        new XAttribute("ID", branch.Id),
                        new XAttribute("Y", 0),
                        new XAttribute("BranchType", branch.Kind == SfcBranchKind.Simultaneous ? "Simultaneous" : "Selection"),
                        new XAttribute("BranchFlow", branch.Flow == SfcBranchFlow.Converge ? "Converge" : "Diverge"));
                    foreach (var leg in branch.Legs)
                    {
                        var legEl = new XElement("Leg",
                            new XAttribute("ID", leg.Id),
                            new XAttribute("TargetId", leg.TargetId),
                            new XAttribute("SourceId", branch.SourceId));
                        if (leg.Forced) legEl.Add(new XAttribute("Force", "FALSE"));
                        branchEl.Add(legEl);
                    }
                    sfcEl.Add(branchEl);
                }
                // Update 69: directed links — the explicit connectivity a standard L5X reader uses.
                foreach (var link in sfc.Links)
                {
                    sfcEl.Add(new XElement("DirectedLink",
                        new XAttribute("FromID", link.FromId),
                        new XAttribute("ToID", link.ToId),
                        new XAttribute("Show", "Yes")));
                }
                // Update 69: stop elements.
                foreach (var stop in sfc.Stops)
                {
                    sfcEl.Add(new XElement("Stop",
                        new XAttribute("ID", stop.Id),
                        new XAttribute("X", 100),
                        new XAttribute("Y", 0),
                        new XAttribute("Operand", stop.Operand)));
                }
                re.Add(sfcEl);
            }
            else if (routine.Language == RoutineLanguage.FunctionBlock && routine.Fbd is { } fbd)
            {
                // Update 67: emit <FBDContent><Sheet> with <Block>/<Wire> elements (v38 XSD
                // FBDContentType). Block/@Type = mnemonic, @Operand = comma list, @X/@Y = position;
                // Wire = FromID/FromParam -> ToID/ToParam. Schema-shaped + re-importable.
                var fbdEl = new XElement("FBDContent",
                    new XAttribute("SheetOrientation", "Horizontal"));
                var sheet = new XElement("Sheet", new XAttribute("Number", 0));
                foreach (var block in fbd.Blocks)
                {
                    var blockEl = new XElement("Block",
                        new XAttribute("Type", block.Mnemonic),
                        new XAttribute("ID", block.Id),
                        new XAttribute("X", block.X),
                        new XAttribute("Y", block.Y),
                        new XAttribute("Operand", string.Join(",", block.Operands)),
                        new XAttribute("Verified", "No"));
                    sheet.Add(blockEl);
                }
                foreach (var wire in fbd.Wires)
                {
                    var wireEl = new XElement("Wire",
                        new XAttribute("FromID", wire.FromId),
                        new XAttribute("FromParam", wire.FromParam),
                        new XAttribute("ToID", wire.ToId),
                        new XAttribute("ToParam", wire.ToParam),
                        new XAttribute("Verified", "No"));
                    sheet.Add(wireEl);
                }
                fbdEl.Add(sheet);
                re.Add(fbdEl);
            }
            else if (routine.Ladder is { } ladder)
            {
                var rll = new XElement("RLLContent");
                foreach (var rung in ladder.Rungs)
                {
                    var rungEl = new XElement("Rung",
                        new XAttribute("Number", rung.Number),
                        new XAttribute("Type", "N")); // Studio marks normal rungs Type="N"
                    if (!string.IsNullOrEmpty(rung.Comment))
                        rungEl.Add(new XElement("Comment", new XCData(rung.Comment)));
                    rungEl.Add(new XElement("Text", new XCData(L5k.L5kRungText.SerializeRung(rung.Root))));
                    rll.Add(rungEl);
                }
                re.Add(rll);
            }
            else
            {
                // Empty routine: emit one empty rung so the file stays schema-shaped.
                var rll = new XElement("RLLContent",
                    new XElement("Rung",
                        new XAttribute("Number", 0),
                        new XAttribute("Type", "N"),
                        new XElement("Text", new XCData(";"))));
                re.Add(rll);
            }
            el.Add(re);
        }
        return el;
    }

    private static XElement BuildTags(TagCollection tags)
    {
        var el = new XElement("Tags");
        foreach (var t in tags.Order)
            el.Add(BuildTag(t));
        return el;
    }

    private static XElement BuildTag(Tag t)
    {
        var tagType = !string.IsNullOrEmpty(t.AliasFor) ? "Alias" : "Base";
        var te = new XElement("Tag",
            new XAttribute("Name", t.Name),
            new XAttribute("TagType", tagType),
            new XAttribute("DataType", t.DataTypeName),
            new XAttribute("Radix", L5xFormat.RadixToL5x(t.Radix)),
            new XAttribute("Constant", "false"),
            new XAttribute("ExternalAccess", t.ExternalAccess ? "Read/Write" : "None"));

        if (t.Dimensions.Length > 0)
            te.Add(new XAttribute("Dimensions", string.Join(' ', t.Dimensions)));
        if (!string.IsNullOrEmpty(t.Description))
            te.Add(new XElement("Description", new XCData(t.Description)));

        var l5k = StringLiteral(t);
        te.Add(new XElement("Data", new XAttribute("Format", "L5K"), new XCData(l5k)));
        te.Add(new XElement("Data", new XAttribute("Format", "Decorated"),
            new XElement("DataValue",
                new XAttribute("DataType", t.DataTypeName),
                new XAttribute("Radix", L5xFormat.RadixToL5x(t.Radix)),
                new XAttribute("Value", l5k))));

        if (!string.IsNullOrEmpty(t.AliasFor))
            te.Add(new XAttribute("AliasFor", t.AliasFor)); // Studio encodes aliases as an attribute

        return te;
    }

    /// <summary>L5K initial-value text; STRING tags use the raw-byte literal form.</summary>
    private static string StringLiteral(Tag t)
    {
        if (string.IsNullOrEmpty(t.InitialValue))
            return t.DataTypeName.Equals("STRING", StringComparison.OrdinalIgnoreCase) ? L5xFormat.EncodeStringLiteral("") : "";
        if (t.DataTypeName.Equals("STRING", StringComparison.OrdinalIgnoreCase) &&
            t.InitialValue.StartsWith('\''))
        {
            var text = L5xFormat.DecodeStringLiteral(t.InitialValue);
            int capacity = 82; // default; per-tag capacity editing is a later milestone
            return L5xFormat.EncodeStringLiteral(text, capacity);
        }
        return t.InitialValue;
    }

    private static XElement BuildTasks(Controller ctrl)
    {
        var el = new XElement("Tasks");
        foreach (var task in ctrl.Tasks.Order)
        {
            var te = new XElement("Task",
                new XAttribute("Name", task.Name),
                new XAttribute("Type", L5xFormat.TaskTypeToL5x(task.Type)),
                new XAttribute("Priority", task.Priority),
                new XAttribute("Watchdog", task.WatchdogMs),
                new XAttribute("DisableUpdateOutputs", task.DisableUpdateOutputs ? "true" : "false"),
                new XAttribute("InhibitTask", task.InhibitTask ? "true" : "false"));
            if (task.Type == TaskType.Periodic)
                te.Add(new XAttribute("Rate", task.RateMs));
            if (!string.IsNullOrEmpty(task.Description))
                te.Add(new XElement("Description", new XCData(task.Description)));

            var scheduled = new XElement("ScheduledPrograms");
            foreach (var program in task.Programs.Order)
                scheduled.Add(new XElement("ScheduledProgram", new XAttribute("Name", program.Name)));
            te.Add(scheduled);
            el.Add(te);
        }
        return el;
    }
}