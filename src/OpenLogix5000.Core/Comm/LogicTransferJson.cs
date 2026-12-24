using System.Text.Json.Nodes;
using OpenLogix5000.Core.Model;

namespace OpenLogix5000.Core.Comm;

/// <summary>
/// Wire format for routine-logic transfer against the simulated controller
/// (OpenLogix5000.Core.Comm.CipConstants.ClsLogicTransfer). Both ends are OpenLogix5000 code,
/// so the payload is plain JSON rather than Rockwell's proprietary compiled-logic encoding:
/// <code>
/// { "programs": [ { "name": str,
///     "tags":     [ { "n","t","d":[dims],"s":scope,"p":programName,"i":init,"desc" } ],
///     "routines": [ { "n","lang","desc","prot","st":source?,"rungs":[ { "num","comment","root":node } ] } ] } ],
///   "controllerTags": [ same tag shape ] }
/// </code>
/// where <c>node</c> is a rung expression tree:
/// <c>{ "t":"seq", "e":[node…] } | { "t":"par", "b":[node…] } | { "t":"ins", "m":mnemonic, "o":[operands], "note":str? }</c>.
/// <para>
/// Apply() creates missing tags (never overwrites existing ones, mirroring Studio's upload merge)
/// and replaces routine bodies in place, so a running ScanEngine picks the new logic up on its
/// next scan without a rebuild.
/// </para>
/// </summary>
public static class LogicTransferJson
{
    // ------------------------------------------------------------------ serialize

    public static string Serialize(Project project)
    {
        var root = new JsonObject();
        var progs = new JsonArray();
        foreach (var prog in project.Controller.AllPrograms)
        {
            var po = new JsonObject { ["name"] = prog.Name };
            po["tags"] = TagsToJson(prog.Tags);
            var routines = new JsonArray();
            foreach (var r in prog.Routines)
            {
                var ro = new JsonObject
                {
                    ["n"] = r.Name,
                    ["lang"] = r.Language.ToString(),
                    ["desc"] = r.Description,
                    ["prot"] = r.Protected,
                };
                if (r.TextSource != null) ro["st"] = r.TextSource;
                if (r.Ladder != null)
                {
                    var rungs = new JsonArray();
                    foreach (var rung in r.Ladder.Rungs)
                        rungs.Add(new JsonObject
                        {
                            ["num"] = rung.Number,
                            ["comment"] = rung.Comment,
                            ["root"] = NodeToJson(rung.Root),
                        });
                    ro["rungs"] = rungs;
                }
                routines.Add(ro);
            }
            po["routines"] = routines;
            progs.Add(po);
        }
        root["programs"] = progs;
        root["controllerTags"] = TagsToJson(project.Controller.ControllerTags);
        return root.ToJsonString();
    }

    private static JsonArray TagsToJson(TagCollection tags)
    {
        var arr = new JsonArray();
        foreach (var t in tags)
        {
            var dims = new JsonArray();
            foreach (var d in t.Dimensions) dims.Add(d);
            arr.Add(new JsonObject
            {
                ["n"] = t.Name,
                ["t"] = t.DataTypeName,
                ["d"] = dims,
                ["s"] = t.Scope.ToString(),
                ["p"] = t.ProgramName,
                ["i"] = t.InitialValue,
                ["desc"] = t.Description,
            });
        }
        return arr;
    }

    private static JsonNode? NodeToJson(RungNode? node) => node switch
    {
        null => null,
        RungSequence seq => new JsonObject
        {
            ["t"] = "seq",
            ["e"] = new JsonArray(seq.Elements.Select(NodeToJson).ToArray()),
        },
        RungParallel par => new JsonObject
        {
            ["t"] = "par",
            ["b"] = new JsonArray(par.Branches.Select(NodeToJson).ToArray()),
        },
        InstructionNode ins => new JsonObject
        {
            ["t"] = "ins",
            ["m"] = ins.Instruction.Mnemonic,
            ["o"] = new JsonArray(ins.Instruction.Operands.Select(op => (JsonNode)op).ToArray()),
            ["note"] = ins.Instruction.Note,
        },
        _ => throw new NotSupportedException($"Rung node type {node.GetType().Name} cannot be serialized."),
    };

    // ------------------------------------------------------------------ apply

    /// <summary>
    /// Apply a logic payload to <paramref name="project"/>. Missing tags are created; existing tags
    /// are never overwritten. Routine bodies are replaced in place. Returns the number of routines
    /// touched; <paramref name="createdTags"/> lists newly created tag names.
    /// </summary>
    public static int Apply(Project project, string json, out List<string> createdTags)
    {
        createdTags = new List<string>();
        int routinesTouched = 0;
        var root = JsonNode.Parse(json) as JsonObject
            ?? throw new InvalidDataException("logic payload is not a JSON object");

        foreach (var pnode in root["programs"] as JsonArray ?? new JsonArray())
        {
            var pname = (pnode as JsonObject)?["name"]?.GetValue<string>() ?? "";
            var prog = project.Controller.AllPrograms.FirstOrDefault(p => p.Name == pname);
            if (prog == null) continue; // unknown program — skipped, mirrors upload merge

            foreach (var tnode in (pnode as JsonObject)?["tags"] as JsonArray ?? new JsonArray())
            {
                var to = tnode as JsonObject;
                if (to == null) continue;
                var name = to["n"]?.GetValue<string>() ?? "";
                if (name.Length == 0 || prog.Tags.Find(name) != null) continue;
                var tag = new Tag { Name = name };
                tag.DataTypeName = to["t"]?.GetValue<string>() ?? "DINT";
                var dims = to["d"] as JsonArray;
                if (dims != null) tag.Dimensions = dims.Select(d => d?.GetValue<int>() ?? 1).ToArray();
                if (to["s"]?.GetValue<string>() is string scopeName &&
                    Enum.TryParse<TagScope>(scopeName, out var scope)) tag.Scope = scope;
                tag.ProgramName = to["p"]?.GetValue<string>() ?? "";
                tag.InitialValue = to["i"]?.GetValue<string>() ?? "";
                tag.Description = to["desc"]?.GetValue<string>() ?? "";
                prog.Tags.Add(tag);
                createdTags.Add(name);
            }

            foreach (var rnode in (pnode as JsonObject)?["routines"] as JsonArray ?? new JsonArray())
            {
                var ro = rnode as JsonObject;
                if (ro == null) continue;
                var rname = ro["n"]?.GetValue<string>() ?? "";
                if (rname.Length == 0) continue;
                var routine = prog.FindRoutine(rname);
                if (routine == null)
                {
                    routine = new Routine { Name = rname };
                    prog.Routines.Add(routine);
                }
                if (ro["lang"]?.GetValue<string>() is string langName &&
                    Enum.TryParse<RoutineLanguage>(langName, out var lang)) routine.Language = lang;
                routine.Description = ro["desc"]?.GetValue<string>() ?? "";
                routine.Protected = ro["prot"]?.GetValue<bool>() ?? false;

                var rungsNode = ro["rungs"] as JsonArray;
                if (rungsNode != null)
                {
                    var ladder = new LadderContent();
                    foreach (var gnode in rungsNode)
                    {
                        var go = gnode as JsonObject;
                        if (go == null) continue;
                        ladder.Rungs.Add(new LadderRung
                        {
                            Number = go["num"]?.GetValue<int>() ?? 0,
                            Comment = go["comment"]?.GetValue<string>() ?? "",
                            Root = NodeFromJson(go["root"]) ?? new RungSequence(),
                        });
                    }
                    routine.Ladder = ladder;
                    routine.TextSource = ro["st"]?.GetValue<string>();
                }
                else if (ro["st"] != null)
                {
                    routine.TextSource = ro["st"]?.GetValue<string>();
                    routine.Ladder = null;
                }
                routinesTouched++;
            }
        }

        foreach (var tnode in root["controllerTags"] as JsonArray ?? new JsonArray())
        {
            var to = tnode as JsonObject;
            if (to == null) continue;
            var name = to["n"]?.GetValue<string>() ?? "";
            if (name.Length == 0 || project.Controller.ControllerTags.Find(name) != null) continue;
            var tag = new Tag { Name = name, Scope = TagScope.Controller };
            tag.DataTypeName = to["t"]?.GetValue<string>() ?? "DINT";
            var dims = to["d"] as JsonArray;
            if (dims != null) tag.Dimensions = dims.Select(d => d?.GetValue<int>() ?? 1).ToArray();
            tag.InitialValue = to["i"]?.GetValue<string>() ?? "";
            tag.Description = to["desc"]?.GetValue<string>() ?? "";
            project.Controller.ControllerTags.Add(tag);
            createdTags.Add(name);
        }

        return routinesTouched;
    }

    /// <summary>Update 68: rebuild a standalone <see cref="Project"/> from a logic-transfer payload
    /// (the JSON <see cref="Serialize"/> produces). Unlike <see cref="Apply"/>, which merges into an
    /// existing project, this creates every program/tag/routine fresh so the controller's state becomes
    /// a comparable Project — the basis of project-vs-PLC verify. Programs not present in the payload
    /// are absent; controller-scope tags land on the controller.</summary>
    public static Project ToProject(string json, string controllerName = "PlcCtrl", string catalogNumber = "1756-L83E", string projectName = "PLC")
    {
        var project = Project.CreateNew(controllerName, catalogNumber, projectName);
        // Start from a clean skeleton: drop the default MainTask (and its MainProgram/MainRoutine).
        foreach (var t in project.Controller.Tasks.Order.ToList())
            project.Controller.Tasks.Remove(t.Name);

        var root = JsonNode.Parse(json) as JsonObject
            ?? throw new InvalidDataException("logic payload is not a JSON object");

        Model.Task? mainTask = null;
        foreach (var pnode in root["programs"] as JsonArray ?? new JsonArray())
        {
            var po = pnode as JsonObject;
            if (po == null) continue;
            var pname = po["name"]?.GetValue<string>() ?? "";
            if (pname.Length == 0) continue;

            // Place every program under a single MainTask (the payload carries no task info).
            mainTask ??= new Model.Task { Name = "MainTask", Type = Model.TaskType.Continuous };
            if (!project.Controller.Tasks.Contains(mainTask.Name)) project.Controller.Tasks.Add(mainTask);
            var prog = new Program { Name = pname };
            mainTask.Programs.Add(prog);

            foreach (var tnode in po["tags"] as JsonArray ?? new JsonArray())
            {
                var to = tnode as JsonObject;
                if (to == null) continue;
                var name = to["n"]?.GetValue<string>() ?? "";
                if (name.Length == 0 || prog.Tags.Find(name) != null) continue;
                var tag = new Tag { Name = name };
                tag.DataTypeName = to["t"]?.GetValue<string>() ?? "DINT";
                var dims = to["d"] as JsonArray;
                if (dims != null) tag.Dimensions = dims.Select(d => d?.GetValue<int>() ?? 1).ToArray();
                if (to["s"]?.GetValue<string>() is string scopeName && Enum.TryParse<TagScope>(scopeName, out var scope)) tag.Scope = scope;
                tag.ProgramName = to["p"]?.GetValue<string>() ?? "";
                tag.InitialValue = to["i"]?.GetValue<string>() ?? "";
                tag.Description = to["desc"]?.GetValue<string>() ?? "";
                prog.Tags.Add(tag);
            }

            foreach (var rnode in po["routines"] as JsonArray ?? new JsonArray())
            {
                var ro = rnode as JsonObject;
                if (ro == null) continue;
                var rname = ro["n"]?.GetValue<string>() ?? "";
                if (rname.Length == 0) continue;
                var routine = new Routine { Name = rname };
                if (ro["lang"]?.GetValue<string>() is string langName && Enum.TryParse<RoutineLanguage>(langName, out var lang)) routine.Language = lang;
                routine.Description = ro["desc"]?.GetValue<string>() ?? "";
                routine.Protected = ro["prot"]?.GetValue<bool>() ?? false;

                var rungsNode = ro["rungs"] as JsonArray;
                if (rungsNode != null)
                {
                    var ladder = new LadderContent();
                    foreach (var gnode in rungsNode)
                    {
                        var go = gnode as JsonObject;
                        if (go == null) continue;
                        ladder.Rungs.Add(new LadderRung
                        {
                            Number = go["num"]?.GetValue<int>() ?? 0,
                            Comment = go["comment"]?.GetValue<string>() ?? "",
                            Root = NodeFromJson(go["root"]) ?? new RungSequence(),
                        });
                    }
                    routine.Ladder = ladder;
                    routine.TextSource = ro["st"]?.GetValue<string>();
                }
                else if (ro["st"] != null)
                {
                    routine.TextSource = ro["st"]?.GetValue<string>();
                }
                prog.Routines.Add(routine);
                if (prog.MainRoutineName != "MainRoutine" || prog.Routines.Find(prog.MainRoutineName) == null)
                    prog.MainRoutineName = rname; // first routine becomes main if the named one is absent
            }
        }

        foreach (var tnode in root["controllerTags"] as JsonArray ?? new JsonArray())
        {
            var to = tnode as JsonObject;
            if (to == null) continue;
            var name = to["n"]?.GetValue<string>() ?? "";
            if (name.Length == 0 || project.Controller.ControllerTags.Find(name) != null) continue;
            var tag = new Tag { Name = name, Scope = TagScope.Controller };
            tag.DataTypeName = to["t"]?.GetValue<string>() ?? "DINT";
            var dims = to["d"] as JsonArray;
            if (dims != null) tag.Dimensions = dims.Select(d => d?.GetValue<int>() ?? 1).ToArray();
            tag.InitialValue = to["i"]?.GetValue<string>() ?? "";
            tag.Description = to["desc"]?.GetValue<string>() ?? "";
            project.Controller.ControllerTags.Add(tag);
        }

        return project;
    }

    private static RungNode? NodeFromJson(JsonNode? node)
    {
        if (node is not JsonObject o) return null;
        switch (o["t"]?.GetValue<string>())
        {
            case "seq":
            {
                var seq = new RungSequence();
                foreach (var child in o["e"] as JsonArray ?? new JsonArray())
                {
                    var n = NodeFromJson(child);
                    if (n != null) seq.Elements.Add(n);
                }
                return seq;
            }
            case "par":
            {
                var par = new RungParallel();
                foreach (var child in o["b"] as JsonArray ?? new JsonArray())
                {
                    var n = NodeFromJson(child);
                    if (n != null) par.Branches.Add(n);
                }
                return par;
            }
            case "ins":
            {
                var ins = new InstructionNode();
                ins.Instruction.Mnemonic = o["m"]?.GetValue<string>() ?? "";
                foreach (var op in o["o"] as JsonArray ?? new JsonArray())
                    ins.Instruction.Operands.Add(op?.GetValue<string>() ?? "");
                var note = o["note"]?.GetValue<string>();
                if (note != null) ins.Instruction.Note = note;
                return ins;
            }
            default:
                return null;
        }
    }
}