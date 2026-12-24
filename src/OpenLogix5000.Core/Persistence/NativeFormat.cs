using System.Text.Json;
using System.Text.Json.Serialization;
using OpenLogix5000.Core.L5k;
using OpenLogix5000.Core.Model;
using Task = OpenLogix5000.Core.Model.Task;

namespace OpenLogix5000.Core.Persistence;

/// <summary>
/// Native project format (.olx5): stable, human-readable JSON with explicit DTOs.
/// Ladder rungs are stored as their L5K text (the same representation the L5X interchange uses
/// and the scan engine parses), which keeps the format independent of the internal rung-tree
/// class hierarchy and easy to diff/merge.
/// </summary>
public static class NativeFormat
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public static string Serialize(Project project)
    {
        var dto = ToDto(project);
        return JsonSerializer.Serialize(dto, Options);
    }

    public static Project Deserialize(string json)
    {
        var dto = JsonSerializer.Deserialize<ProjectDto>(json, Options)
                  ?? throw new InvalidDataException(".olx5 file is empty");
        return FromDto(dto);
    }

    public static void Save(Project project, string path) => File.WriteAllText(path, Serialize(project));

    public static Project Load(string path) => Deserialize(File.ReadAllText(path));

    // ---------- DTOs ----------

    public sealed class ProjectDto
    {
        public string Format { get; set; } = "OpenLogix5000Project";
        public int FormatVersion { get; set; } = 1;
        public ControllerDto Controller { get; set; } = new();
        public string SourceFile { get; set; } = "";
    }

    public sealed class ControllerDto
    {
        public string Name { get; set; } = "";
        public string CatalogNumber { get; set; } = "";
        public string Description { get; set; } = "";
        public int MajorRevision { get; set; }
        public int MinorRevision { get; set; }
        public int Slot { get; set; }
        public int ChassisSize { get; set; }
        public string Keyswitch { get; set; } = "Auto";
        public string EthernetAddress { get; set; } = "";
        public string EthernetSubnetMask { get; set; } = "";
        public bool IsSafety { get; set; }
        public InfoDto Info { get; set; } = new();
        public List<TaskDto> Tasks { get; set; } = new();
        public List<Tag> ControllerTags { get; set; } = new();
        public List<UdtDto> DataTypes { get; set; } = new();
        public List<AoiDto> AddOnInstructions { get; set; } = new();
        public IoDto Io { get; set; } = new();
    }

    // UserDataType.Members and ModuleTree lists are get-only collections; STJ does not populate
    // read-only collection properties on deserialize, so they get explicit settable DTOs.
    public sealed class UdtDto
    {
        public string Name { get; set; } = "";
        public string Description { get; set; } = "";
        public string? Family { get; set; }
        public List<UdtMember> Members { get; set; } = new();
    }

    public sealed class IoDto
    {
        public List<IoModuleDto> LocalModules { get; set; } = new();
        public List<IoModuleDto> ExpansionInterfaces { get; set; } = new();
    }

    public sealed class IoModuleDto
    {
        public int Slot { get; set; }
        public string CatalogNumber { get; set; } = "";
        public string? Description { get; set; }
        public string? Comment { get; set; }
        // L5X identity / topology (Update 60)
        public string ModuleName { get; set; } = "";
        public int Vendor { get; set; } = 1;
        public int ProductType { get; set; }
        public int ProductCode { get; set; }
        public int MajorRevision { get; set; } = 1;
        public int MinorRevision { get; set; }
        public string PortType { get; set; } = "";
        public string ParentModule { get; set; } = "";
        public int ParentModPortId { get; set; } = 1;
        public bool Inhibited { get; set; }
        public bool MajorFault { get; set; }
        public string EKeyState { get; set; } = "";
        public Dictionary<string, string> ModuleParameters { get; set; } = new();
        public List<IoModuleDto> Children { get; set; } = new();
        public List<IoMapping> Mappings { get; set; } = new();
    }

    public sealed class InfoDto
    {
        public string Name { get; set; } = "";
        public string Description { get; set; } = "";
        public string Author { get; set; } = "";
        public string Revision { get; set; } = "1.0";
        public DateTime Created { get; set; }
        public DateTime Modified { get; set; }
        public string? Notes { get; set; }
    }

    public sealed class TaskDto
    {
        public string Name { get; set; } = "";
        public string Type { get; set; } = "Continuous";
        public int RateMs { get; set; } = 10;
        public string Description { get; set; } = "";
        public List<ProgramDto> Programs { get; set; } = new();
    }

    public sealed class ProgramDto
    {
        public string Name { get; set; } = "";
        public string MainRoutineName { get; set; } = "MainRoutine";
        public string Description { get; set; } = "";
        public bool Enabled { get; set; } = true;
        public bool InhibitDefault { get; set; }
        public List<RoutineDto> Routines { get; set; } = new();
        public List<Tag> Tags { get; set; } = new();
    }

    public sealed class RoutineDto
    {
        public string Name { get; set; } = "";
        public string Language { get; set; } = "Ladder";
        public string Description { get; set; } = "";
        public bool Protected { get; set; }
        public string? TextSource { get; set; }
        public List<RungDto> Rungs { get; set; } = new();
        /// <summary>SFC chart content (null for non-SFC routines). Update 65: persists the
        /// step/transition graph the SFC editor edits so charts survive native save/load.</summary>
        public SfcChartDto? Sfc { get; set; }
        /// <summary>FBD content (null for non-FBD routines). Update 67: persists the block/wire graph
        /// the FBD editor edits so diagrams survive native save/load.</summary>
        public FbdContentDto? Fbd { get; set; }
    }

    public sealed class SfcChartDto
    {
        public List<SfcStepDto> Steps { get; set; } = new();
        public List<SfcTransitionDto> Transitions { get; set; } = new();
        /// <summary>Update 69: branching surface (selection/simultaneous branches, directed links,
        /// stops) so charts survive native save/load.</summary>
        public List<SfcBranchDto> Branches { get; set; } = new();
        public List<SfcLinkDto> Links { get; set; } = new();
        public List<SfcStopDto> Stops { get; set; } = new();
    }

    public sealed class SfcStepDto
    {
        /// <summary>Update 69: stable element id (0 = auto by position).</summary>
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string StepTag { get; set; } = "";
        public List<string> Actions { get; set; } = new();
    }

    public sealed class SfcTransitionDto
    {
        /// <summary>Update 69: stable element id (0 = auto by position).</summary>
        public int Id { get; set; }
        public string Condition { get; set; } = "";
        public string StateBitTag { get; set; } = "";
        public List<string> Actions { get; set; } = new();
    }

    /// <summary>Update 69: an SFC branch point (Selection/Simultaneous, Diverge/Converge).</summary>
    public sealed class SfcBranchDto
    {
        public int Id { get; set; }
        public int SourceId { get; set; }
        /// <summary>"Selection" or "Simultaneous".</summary>
        public string Kind { get; set; } = "Selection";
        /// <summary>"Diverge" or "Converge".</summary>
        public string Flow { get; set; } = "Diverge";
        public List<SfcLegDto> Legs { get; set; } = new();
    }

    public sealed class SfcLegDto
    {
        public int Id { get; set; }
        public int TargetId { get; set; }
        public bool Forced { get; set; }
    }

    public sealed class SfcLinkDto
    {
        public int FromId { get; set; }
        public int ToId { get; set; }
    }

    public sealed class SfcStopDto
    {
        public int Id { get; set; }
        public string Operand { get; set; } = "";
    }

    public sealed class FbdContentDto
    {
        public List<FbdBlockDto> Blocks { get; set; } = new();
        public List<FbdWireDto> Wires { get; set; } = new();
    }

    public sealed class FbdBlockDto
    {
        public int Id { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
        public string Mnemonic { get; set; } = "";
        public List<string> Operands { get; set; } = new();
    }

    public sealed class FbdWireDto
    {
        public int FromId { get; set; }
        public string FromParam { get; set; } = "";
        public int ToId { get; set; }
        public string ToParam { get; set; } = "";
    }

    public sealed class RungDto
    {
        public int Number { get; set; }
        public string Comment { get; set; } = "";
        public string Text { get; set; } = ";";
    }

    public sealed class AoiDto
    {
        public string Name { get; set; } = "";
        public string Description { get; set; } = "";
        public int RevisionMajor { get; set; } = 1;
        public int RevisionMinor { get; set; }
        public bool Protected { get; set; }
        public List<AoiParameter> Parameters { get; set; } = new();
        public List<Tag> LocalTags { get; set; } = new();
        public List<Tag> InputTags { get; set; } = new();
        public List<Tag> OutputTags { get; set; } = new();
        public List<RoutineDto> Routines { get; set; } = new();
    }

    // ---------- conversions ----------

    private static ProjectDto ToDto(Project project)
    {
        var c = project.Controller;
        var dto = new ProjectDto
        {
            SourceFile = project.SourceFile,
            Controller = new ControllerDto
            {
                Name = c.Name,
                CatalogNumber = c.CatalogNumber,
                Description = c.Description,
                MajorRevision = c.MajorRevision,
                MinorRevision = c.MinorRevision,
                Slot = c.Slot,
                ChassisSize = c.ChassisSize,
                Keyswitch = c.Keyswitch.ToString(),
                EthernetAddress = c.EthernetAddress,
                EthernetSubnetMask = c.EthernetSubnetMask,
                IsSafety = c.IsSafety,
                Info = new InfoDto
                {
                    Name = c.Info.Name,
                    Description = c.Info.Description,
                    Author = c.Info.Author,
                    Revision = c.Info.Revision,
                    Created = c.Info.Created,
                    Modified = c.Info.Modified,
                    Notes = c.Info.Notes,
                },
                Tasks = c.Tasks.Order.Select(ToDto).ToList(),
                ControllerTags = c.ControllerTags.Order.ToList(),
                DataTypes = c.DataTypes.Order.Select(ToDto).ToList(),
                AddOnInstructions = c.AddOnInstructions.Order.Select(ToDto).ToList(),
                Io = new IoDto
                {
                    LocalModules = c.Io.LocalModules.Select(ToDto).ToList(),
                    ExpansionInterfaces = c.Io.ExpansionInterfaces.Select(ToDto).ToList(),
                },
            },
        };
        return dto;
    }

    private static UdtDto ToDto(UserDataType udt) => new()
    {
        Name = udt.Name,
        Description = udt.Description,
        Family = udt.Family,
        Members = udt.Members.ToList(),
    };

    private static IoModuleDto ToDto(IoModule module) => new()
    {
        Slot = module.Slot,
        CatalogNumber = module.CatalogNumber,
        Description = module.Description,
        Comment = module.Comment,
        ModuleName = module.ModuleName,
        Vendor = module.Vendor,
        ProductType = module.ProductType,
        ProductCode = module.ProductCode,
        MajorRevision = module.MajorRevision,
        MinorRevision = module.MinorRevision,
        PortType = module.PortType,
        ParentModule = module.ParentModule,
        ParentModPortId = module.ParentModPortId,
        Inhibited = module.Inhibited,
        MajorFault = module.MajorFault,
        EKeyState = module.EKeyState,
        ModuleParameters = new Dictionary<string, string>(module.Parameters),
        Children = module.Children.Select(ToDto).ToList(),
        Mappings = module.Mappings.ToList(),
    };

    private static TaskDto ToDto(Task task) => new()
    {
        Name = task.Name,
        Type = task.Type.ToString(),
        RateMs = task.RateMs,
        Description = task.Description,
        Programs = task.Programs.Order.Select(ToDto).ToList(),
    };

    private static ProgramDto ToDto(Program program) => new()
    {
        Name = program.Name,
        MainRoutineName = program.MainRoutineName,
        Description = program.Description,
        Enabled = program.Enabled,
        InhibitDefault = program.InhibitDefault,
        Routines = program.Routines.Order.Select(ToDto).ToList(),
        Tags = program.Tags.Order.ToList(),
    };

    private static RoutineDto ToDto(Routine routine)
    {
        var dto = new RoutineDto
        {
            Name = routine.Name,
            Language = routine.Language.ToString(),
            Description = routine.Description,
            Protected = routine.Protected,
            TextSource = routine.TextSource,
        };
        if (routine.Ladder is { } ladder)
        {
            foreach (var rung in ladder.Rungs)
            {
                dto.Rungs.Add(new RungDto
                {
                    Number = rung.Number,
                    Comment = rung.Comment ?? "",
                    Text = L5kRungText.SerializeRung(rung.Root),
                });
            }
        }
        if (routine.Sfc is { } sfc)
        {
            dto.Sfc = new SfcChartDto();
            foreach (var step in sfc.Steps)
                dto.Sfc.Steps.Add(new SfcStepDto { Id = step.Id, Name = step.Name, StepTag = step.StepTag, Actions = new List<string>(step.Actions) });
            foreach (var trans in sfc.Transitions)
                dto.Sfc.Transitions.Add(new SfcTransitionDto { Id = trans.Id, Condition = trans.Condition, StateBitTag = trans.StateBitTag, Actions = new List<string>(trans.Actions) });
            // Update 69: branching surface.
            foreach (var branch in sfc.Branches)
            {
                var bdto = new SfcBranchDto
                {
                    Id = branch.Id,
                    SourceId = branch.SourceId,
                    Kind = branch.Kind == SfcBranchKind.Simultaneous ? "Simultaneous" : "Selection",
                    Flow = branch.Flow == SfcBranchFlow.Converge ? "Converge" : "Diverge",
                };
                foreach (var leg in branch.Legs)
                    bdto.Legs.Add(new SfcLegDto { Id = leg.Id, TargetId = leg.TargetId, Forced = leg.Forced });
                dto.Sfc.Branches.Add(bdto);
            }
            foreach (var link in sfc.Links)
                dto.Sfc.Links.Add(new SfcLinkDto { FromId = link.FromId, ToId = link.ToId });
            foreach (var stop in sfc.Stops)
                dto.Sfc.Stops.Add(new SfcStopDto { Id = stop.Id, Operand = stop.Operand });
        }
        if (routine.Fbd is { } fbd)
        {
            dto.Fbd = new FbdContentDto();
            foreach (var block in fbd.Blocks)
                dto.Fbd.Blocks.Add(new FbdBlockDto { Id = block.Id, X = block.X, Y = block.Y, Mnemonic = block.Mnemonic, Operands = new List<string>(block.Operands) });
            foreach (var wire in fbd.Wires)
                dto.Fbd.Wires.Add(new FbdWireDto { FromId = wire.FromId, FromParam = wire.FromParam, ToId = wire.ToId, ToParam = wire.ToParam });
        }
        return dto;
    }

    private static AoiDto ToDto(AddOnInstruction aoi) => new()
    {
        Name = aoi.Name,
        Description = aoi.Description,
        RevisionMajor = aoi.RevisionMajor,
        RevisionMinor = aoi.RevisionMinor,
        Protected = aoi.Protected,
        Parameters = aoi.Parameters.ToList(),
        LocalTags = aoi.LocalTags.Order.ToList(),
        InputTags = aoi.InputTags.Order.ToList(),
        OutputTags = aoi.OutputTags.Order.ToList(),
        Routines = aoi.Routines.Order.Select(ToDto).ToList(),
    };

    private static Project FromDto(ProjectDto dto)
    {
        var project = new Project();
        var c = dto.Controller;
        var ctrl = project.Controller;

        ctrl.Name = c.Name;
        ctrl.CatalogNumber = c.CatalogNumber;
        ctrl.Description = c.Description;
        ctrl.MajorRevision = c.MajorRevision;
        ctrl.MinorRevision = c.MinorRevision;
        ctrl.Slot = c.Slot;
        ctrl.ChassisSize = c.ChassisSize;
        if (Enum.TryParse<KeyswitchEmulation>(c.Keyswitch, out var ks)) ctrl.Keyswitch = ks;
        ctrl.EthernetAddress = c.EthernetAddress;
        ctrl.EthernetSubnetMask = c.EthernetSubnetMask;
        ctrl.IsSafety = c.IsSafety;

        ctrl.Info.Name = c.Info.Name;
        ctrl.Info.Description = c.Info.Description;
        ctrl.Info.Author = c.Info.Author;
        ctrl.Info.Revision = c.Info.Revision;
        ctrl.Info.Created = c.Info.Created;
        ctrl.Info.Modified = c.Info.Modified;
        ctrl.Info.Notes = c.Info.Notes;

        foreach (var tag in c.ControllerTags) ctrl.ControllerTags.Add(tag);
        foreach (var udtDto in c.DataTypes)
        {
            var udt = new UserDataType
            {
                Name = udtDto.Name,
                Description = udtDto.Description,
                Family = udtDto.Family,
            };
            foreach (var m in udtDto.Members) udt.Members.Add(m);
            ctrl.DataTypes.Add(udt);
        }
        foreach (var aoiDto in c.AddOnInstructions) ctrl.AddOnInstructions.Add(FromDto(aoiDto));

        foreach (var taskDto in c.Tasks)
        {
            var task = new Task
            {
                Name = taskDto.Name,
                RateMs = taskDto.RateMs,
                Description = taskDto.Description,
            };
            if (Enum.TryParse<TaskType>(taskDto.Type, out var tt)) task.Type = tt;

            foreach (var programDto in taskDto.Programs)
            {
                var program = new Program
                {
                    Name = programDto.Name,
                    MainRoutineName = programDto.MainRoutineName,
                    Description = programDto.Description,
                    Enabled = programDto.Enabled,
                    InhibitDefault = programDto.InhibitDefault,
                };
                foreach (var tag in programDto.Tags) program.Tags.Add(tag);
                foreach (var routineDto in programDto.Routines) program.Routines.Add(FromDto(routineDto));
                task.Programs.Add(program);
            }
            ctrl.Tasks.Add(task);
        }

        foreach (var m in c.Io.LocalModules) ctrl.Io.LocalModules.Add(FromDto(m));
        foreach (var m in c.Io.ExpansionInterfaces) ctrl.Io.ExpansionInterfaces.Add(FromDto(m));
        project.SourceFile = dto.SourceFile;
        return project;
    }

    private static IoModule FromDto(IoModuleDto dto)
    {
        var module = new IoModule
        {
            Slot = dto.Slot,
            CatalogNumber = dto.CatalogNumber,
            Description = dto.Description,
            Comment = dto.Comment,
            ModuleName = dto.ModuleName,
            Vendor = dto.Vendor,
            ProductType = dto.ProductType,
            ProductCode = dto.ProductCode,
            MajorRevision = dto.MajorRevision,
            MinorRevision = dto.MinorRevision,
            PortType = dto.PortType,
            ParentModule = dto.ParentModule,
            ParentModPortId = dto.ParentModPortId,
            Inhibited = dto.Inhibited,
            MajorFault = dto.MajorFault,
            EKeyState = dto.EKeyState,
        };
        foreach (var child in dto.Children) module.Children.Add(FromDto(child));
        foreach (var map in dto.Mappings) module.Mappings.Add(map);
        foreach (var (key, value) in dto.ModuleParameters) module.Parameters[key] = value;
        return module;
    }

    private static Routine FromDto(RoutineDto dto)
    {
        var routine = new Routine
        {
            Name = dto.Name,
            Description = dto.Description,
            Protected = dto.Protected,
            TextSource = dto.TextSource,
        };
        if (Enum.TryParse<RoutineLanguage>(dto.Language, out var lang)) routine.Language = lang;

        if (dto.Sfc is { } sfcDto)
        {
            routine.Sfc = new SfcChart();
            foreach (var s in sfcDto.Steps)
            {
                var step = new SfcStep { Id = s.Id, Name = s.Name, StepTag = s.StepTag };
                foreach (var a in s.Actions) step.Actions.Add(a);
                routine.Sfc.Steps.Add(step);
            }
            foreach (var t in sfcDto.Transitions)
            {
                var trans = new SfcTransition { Id = t.Id, Condition = t.Condition, StateBitTag = t.StateBitTag };
                foreach (var a in t.Actions) trans.Actions.Add(a);
                routine.Sfc.Transitions.Add(trans);
            }
            // Update 69: branching surface.
            foreach (var b in sfcDto.Branches)
            {
                var branch = new SfcBranch
                {
                    Id = b.Id,
                    SourceId = b.SourceId,
                    Kind = b.Kind == "Simultaneous" ? SfcBranchKind.Simultaneous : SfcBranchKind.Selection,
                    Flow = b.Flow == "Converge" ? SfcBranchFlow.Converge : SfcBranchFlow.Diverge,
                };
                foreach (var l in b.Legs)
                    branch.Legs.Add(new SfcLeg { Id = l.Id, TargetId = l.TargetId, Forced = l.Forced });
                routine.Sfc.Branches.Add(branch);
            }
            foreach (var l in sfcDto.Links)
                routine.Sfc.Links.Add(new SfcDirectedLink { FromId = l.FromId, ToId = l.ToId });
            foreach (var s in sfcDto.Stops)
                routine.Sfc.Stops.Add(new SfcStop { Id = s.Id, Operand = s.Operand });
        }

        if (dto.Fbd is { } fbdDto)
        {
            routine.Fbd = new FbdContent();
            foreach (var b in fbdDto.Blocks)
            {
                var block = new FbdBlock { Id = b.Id, X = b.X, Y = b.Y, Mnemonic = b.Mnemonic };
                foreach (var o in b.Operands) block.Operands.Add(o);
                routine.Fbd.Blocks.Add(block);
            }
            foreach (var w in fbdDto.Wires)
                routine.Fbd.Wires.Add(new FbdWire { FromId = w.FromId, FromParam = w.FromParam, ToId = w.ToId, ToParam = w.ToParam });
        }

        if (dto.Rungs.Count > 0)
        {
            routine.Ladder = new LadderContent();
            foreach (var rungDto in dto.Rungs)
            {
                var rung = new LadderRung { Number = rungDto.Number, Comment = rungDto.Comment };
                try
                {
                    rung.Root = L5kRungText.ParseRung(rungDto.Text);
                }
                catch (L5kParseException)
                {
                    rung.Root = L5kRungText.ParseRung(";");
                }
                routine.Ladder.Rungs.Add(rung);
            }
        }
        else if (routine.Language == RoutineLanguage.StructuredText || dto.TextSource != null)
        {
            routine.TextSource ??= "";
        }
        else
        {
            routine.Ladder = new LadderContent();
        }
        return routine;
    }

    private static AddOnInstruction FromDto(AoiDto dto)
    {
        var aoi = new AddOnInstruction
        {
            Name = dto.Name,
            Description = dto.Description,
            RevisionMajor = dto.RevisionMajor,
            RevisionMinor = dto.RevisionMinor,
            Protected = dto.Protected,
        };
        foreach (var p in dto.Parameters) aoi.Parameters.Add(p);
        foreach (var t in dto.LocalTags) aoi.LocalTags.Add(t);
        foreach (var t in dto.InputTags) aoi.InputTags.Add(t);
        foreach (var t in dto.OutputTags) aoi.OutputTags.Add(t);
        foreach (var r in dto.Routines) aoi.Routines.Add(FromDto(r));
        return aoi;
    }
}