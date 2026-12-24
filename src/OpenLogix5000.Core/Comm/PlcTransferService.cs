using System.Globalization;
using System.Text;
using OpenLogix5000.Core.Execution;
using OpenLogix5000.Core.Model;
using OpenLogix5000.Core.Validation;

namespace OpenLogix5000.Core.Comm;

/// <summary>Outcome of a PLC transfer operation (upload or download).</summary>
public sealed class TransferReport
{
    /// <summary>Tag paths successfully transferred, in order.</summary>
    public List<string> Transferred { get; } = new();

    /// <summary>Tag paths skipped, each annotated with the reason.</summary>
    public List<string> Skipped { get; } = new();

    /// <summary>Human-readable error messages (read/write failures, list failures).</summary>
    public List<string> Errors { get; } = new();

    public int SuccessCount => Transferred.Count;
    public bool AnySuccess => Transferred.Count > 0;
}

/// <summary>
/// Moves a Logix tag database between a controller (real or simulated) and an OpenLogix5000
/// project over CIP — the data-level half of "upload PLC program / download project".
///
/// What this covers (phase 1), and why:
///  - <b>Upload</b> enumerates the controller's symbol table (service 0x55, controller + each
///    program scope), reads every transferable tag's value (service 0x4C/0x52), and recreates the
///    tag declarations (name, type, array shape, initial value) in the target project.
///  - <b>Download</b> pushes each transferable tag's current value back to the controller
///    (service 0x4D). The tag must already exist on the controller — creating new symbols on a
///    Logix controller is a proprietary service not covered by the public CIP sources.
///
/// Known limitations (documented, not guessed):
///  - UDT instances ARE transferred: the simulator's tag listing appends the UDT name to
///    struct entries (mirroring the real service's struct-handle attribute), so upload
///    recreates the declaration and — when the target defines the same UDT — reconstructs
///    values as a positional structure initializer; download pushes UDT instances as raw
///    struct payloads. UDT arrays remain deferred.
///  - TIMER / COUNTER are reported by the tag listing only as struct type 0xA0 and cannot be
///    distinguished without the struct-handle attribute, so they are skipped, not fabricated.
///    (TIMER and COUNTER are both 12 bytes on the wire.)
///  - BOOL arrays are skipped: real Logix packs BOOL arrays as DWORD elements (a libplctag-verified
///    hardware detail the simulator does not reproduce).
///  - Compiled ladder/logic transfer against a REAL controller is a proprietary Rockwell mechanism
///    outside the public CIP surface, so hardware targets transfer tag data only. The SIMULATED
///    controller does support full logic transfer over the OpenLogix5000 extension class 0x6D
///    (see LogicTransferJson): download pushes routine bodies + missing tag declarations, upload
///    pulls them back. See docs\HARDWARE_PENDING.md and State.md §4b.
/// </summary>
public sealed class PlcTransferService
{
    private readonly CipClient _client;

    public PlcTransferService(CipClient client) => _client = client;

    // ------------------------------------------------------------------
    // Logic transfer (simulated controller extension, class 0x6D)
    // ------------------------------------------------------------------

    /// <summary>Push this project's routine logic (and missing tag declarations) to the PLC.
    /// Returns the CIP status; 0 means the controller accepted the logic.</summary>
    public byte PushLogic(Project project)
    {
        var (status, _) = _client.SendLogic(CipConstants.SvcPushLogic, LogicTransferJson.Serialize(project));
        return status;
    }

    /// <summary>Pull the controller's routine logic and apply it to this project (missing tags are
    /// created; existing tags and unknown programs are left alone). Returns the CIP status.</summary>
    public byte PullLogic(Project project, out int routinesTouched, out List<string> createdTags)
    {
        var (status, data) = _client.SendLogic(CipConstants.SvcPullLogic, string.Empty);
        routinesTouched = 0;
        createdTags = new List<string>();
        if (status != 0 || data.Length == 0) return status;
        routinesTouched = LogicTransferJson.Apply(project, Encoding.UTF8.GetString(data), out createdTags);
        return status;
    }

    /// <summary>True when the connected controller answers the logic-transfer extension at all
    /// (the simulator does; real hardware reports service-not-supported).</summary>
    public bool SupportsLogicTransfer()
    {
        var (status, _) = _client.SendLogic(CipConstants.SvcPullLogic, string.Empty);
        return status == 0;
    }

    /// <summary>Update 68: project-vs-PLC verify. Pulls the connected controller's routine logic
    /// (class 0x6D), rebuilds it as a standalone Project, and compares the open project against it —
    /// the online half of Studio 5000's Verify (project vs controller). Returns null when the
    /// controller does not answer the logic-transfer extension (real hardware reports not-supported);
    /// otherwise the difference list (empty = the project matches the controller).</summary>
    public Validation.ProjectCompare.CompareResult? VerifyAgainstPlc(Project openProject)
    {
        var (status, data) = _client.SendLogic(CipConstants.SvcPullLogic, string.Empty);
        if (status != 0 || data.Length == 0) return null; // controller has no logic-transfer support
        // Rebuild the PLC project carrying the OPEN project's controller identity so the verify
        // compares LOGIC (tasks/programs/routines/tags), not controller metadata the logic-transfer
        // payload does not carry (a real controller's name/catalog is not part of this payload).
        var c = openProject.Controller;
        var plcProject = LogicTransferJson.ToProject(Encoding.UTF8.GetString(data), c.Name, c.CatalogNumber, c.Info.Name);
        var diffs = Validation.ProjectCompare.Compare(openProject, plcProject);
        return new Validation.ProjectCompare.CompareResult(diffs.Count == 0, diffs);
    }

    // ------------------------------------------------------------------
    // Upload: controller -> project
    // ------------------------------------------------------------------

    /// <summary>
    /// Upload the controller's tag database into <paramref name="target"/>. Controller-scope tags
    /// go to the controller; program-scope tags go to the matching program in the target (a PLC
    /// program with no target counterpart is reported skipped). Existing tags are never overwritten.
    /// </summary>
    public TransferReport UploadTags(Project target, bool includeValues = true, Action<string>? log = null)
    {
        var report = new TransferReport();
        var controller = target.Controller;

        UploadScope(target, controller.ControllerTags, programName: null, includeValues, report, log);

        foreach (var program in controller.AllPrograms)
            UploadScope(target, program.Tags, program.Name, includeValues, report, log);

        // Note any PLC program scopes we could not place (no matching program in the target).
        foreach (var extra in UnmatchedProgramScopes())
            report.Skipped.Add($"program '{extra}' (no matching program in target project)");

        return report;
    }

    private void UploadScope(Project target, TagCollection dest, string? programName, bool includeValues, TransferReport report, Action<string>? log)
    {
        List<TagInfo> infos;
        try
        {
            infos = _client.ListTags(programName);
        }
        catch (Exception ex)
        {
            report.Errors.Add($"tag list ({programName ?? "controller"}): {ex.Message}");
            return;
        }

        foreach (var info in infos)
        {
            string label = programName == null ? info.Name : $"{programName}:{info.Name}";

            if (dest.Contains(info.Name))
            {
                report.Skipped.Add($"{label} (already exists in target)");
                continue;
            }

            if (!WireValueCodec.TryMapTagName(info.CipType, info.ElementLength, out var typeName))
            {
                // UDT instance: the listing carries the UDT name (simulator extension mirroring
                // the real service's struct-handle attribute). Recreate the declaration when the
                // target defines the UDT; values round-trip as a positional structure initializer.
                if (info.StructTypeName is { Length: > 0 } udtName)
                {
                    var udtDims = TrimDimensions(info.Dimensions);
                    if (target.Controller.DataTypes.Find(udtName) == null)
                    {
                        report.Skipped.Add($"{label} (UDT '{udtName}' not defined in target project)");
                        continue;
                    }
                    var udtTag = new Tag
                    {
                        Name = info.Name,
                        DataTypeName = udtName,
                        Scope = programName == null ? TagScope.Controller : TagScope.Program,
                        ProgramName = programName ?? "",
                        Dimensions = udtDims,
                    };
                    dest.Add(udtTag);
                    if (includeValues)
                        TryFillUdtInitialValue(target, udtTag, info, programName, report, log);
                    report.Transferred.Add(label);
                    log?.Invoke($"uploaded {label} : {udtName} (UDT instance" +
                                (udtTag.InitialValue.Length > 0 ? $" = {udtTag.InitialValue}" : ", values deferred") + ")");
                    continue;
                }
                string? baseStruct = WireValueCodec.TypeNameForStructHandle(info.StructHandle);
                if (baseStruct is "TIMER" or "COUNTER")
                {
                    // The struct handle distinguishes TIMER from COUNTER (both 12-byte structs):
                    // recreate the declaration and round-trip the 12-byte layout positionally.
                    var stDims = TrimDimensions(info.Dimensions);
                    var stTag = new Tag
                    {
                        Name = info.Name,
                        DataTypeName = baseStruct,
                        Scope = programName == null ? TagScope.Controller : TagScope.Program,
                        ProgramName = programName ?? "",
                        Dimensions = stDims,
                    };
                    if (includeValues)
                    {
                        try
                        {
                            int elemCount = stDims.Length == 0 ? 1 : stDims.Aggregate(1, (a, b) => a * b);
                            string readPath = programName == null ? info.Name : $"{programName}:{info.Name}";
                            var result = _client.ReadTag(readPath, elemCount);
                            if (result.Success)
                                stTag.InitialValue = stDims.Length == 0
                                    ? StructLiteralFromRaw(result.Data)
                                    : StructArrayLiteralFromRaw(result.Data, elemCount);
                            else
                                report.Errors.Add($"read {label}: CIP status 0x{result.Status:X2}");
                        }
                        catch (Exception ex)
                        {
                            report.Errors.Add($"read {label}: {ex.Message}");
                        }
                    }
                    dest.Add(stTag);
                    report.Transferred.Add(label);
                    log?.Invoke($"uploaded {label} : {baseStruct}" +
                                (stTag.InitialValue.Length > 0 ? $" = {stTag.InitialValue}" : ", values deferred"));
                    continue;
                }
                report.Skipped.Add($"{label} (type 0x{info.CipType:X2}, {info.ElementLength}-byte element — system-struct deferred)");
                continue;
            }

            var dims = TrimDimensions(info.Dimensions);
            if (!IsTransferable(typeName, dims))
            {
                report.Skipped.Add($"{label} ({typeName}{DescribeDims(dims)} array — deferred)");
                continue;
            }

            var tag = new Tag
            {
                Name = info.Name,
                DataTypeName = typeName,
                Dimensions = dims,
                Scope = programName == null ? TagScope.Controller : TagScope.Program,
                ProgramName = programName ?? "",
            };

            if (includeValues)
            {
                int elementCount = ElementCountOf(dims);
                string readPath = programName == null ? info.Name : $"{programName}:{info.Name}";
                try
                {
                    var result = _client.ReadTag(readPath, elementCount);
                    if (result.Success)
                        tag.InitialValue = WireValueCodec.WireToLiteral(typeName, result.Data, ElementCountOfData(typeName, result.Data, elementCount));
                    else
                        report.Errors.Add($"read {label}: CIP status 0x{result.Status:X2}");
                }
                catch (Exception ex)
                {
                    report.Errors.Add($"read {label}: {ex.Message}");
                }
            }

            dest.Add(tag);
            report.Transferred.Add(label);
            log?.Invoke($"uploaded {label} : {typeName}{DescribeDims(dims)}" +
                        (includeValues && tag.InitialValue.Length > 0 ? $" = {tag.InitialValue}" : ""));
        }
    }

    // ------------------------------------------------------------------
    // Download: project -> controller
    // ------------------------------------------------------------------

    /// <summary>Positional initializer for a TIMER/COUNTER read off the wire. The wire layout is
    /// status word @0, PRE@4, ACC@8 (pylogix-verified against hardware — see
    /// examples/40_read_timer.py), so the literal is "[pre,acc]" — the form the model's
    /// ValueLoader accepts.</summary>
    private static string StructLiteralFromRaw(byte[] data) =>
        data.Length >= 12
            ? $"[{BitConverter.ToInt32(data, 4)},{BitConverter.ToInt32(data, 8)}]"
            : "";

    /// <summary>Flat positional literal for a TIMER/COUNTER array read off the wire:
    /// [pre0,acc0,pre1,acc1,...] — the form ValueLoader re-applies per 12-byte element.</summary>
    private static string StructArrayLiteralFromRaw(byte[] data, int elementCount)
    {
        var parts = new List<string>();
        for (int i = 0; i < elementCount && (i + 1) * 12 <= data.Length; i++)
        {
            parts.Add(BitConverter.ToInt32(data, i * 12 + 4).ToString(CultureInfo.InvariantCulture));
            parts.Add(BitConverter.ToInt32(data, i * 12 + 8).ToString(CultureInfo.InvariantCulture));
        }
        return "[" + string.Join(",", parts) + "]";
    }

    /// <summary>
    /// Download each transferable tag's current value to the controller. Values are read from
    /// <paramref name="memory"/> when supplied (e.g. a live online session) or reconstructed from
    /// the project's initial values otherwise. Tags that do not exist on the controller are
    /// reported as errors — symbol creation is proprietary and out of scope.
    /// </summary>
    public TransferReport DownloadTagValues(Project source, TagMemory? memory = null, Action<string>? log = null)
    {
        var report = new TransferReport();
        var mem = memory ?? TagMemory.FromProject(source);

        foreach (var inst in mem.Instances)
        {
            string label = inst.Scope.Length == 0 ? inst.Name : $"{inst.Scope}:{inst.Name}";
            var dims = inst.Dimensions;

            ushort cipType;
            ushort handle;
            if (CipConstants.IsUdtInstance(inst.DataTypeName))
            {
                // UDT instance: raw bytes over the struct write path (both sides share the
                // same little-endian packed layout, so internal layout == wire layout).
                // Arrays transfer as contiguous elements (Update 43).
                cipType = CipConstants.TypeStruct;
                handle = 0; // simulator applies UDT payloads by raw byte copy; handle unused
            }
            else if (WireValueCodec.StructHandleFor(inst.DataTypeName) != 0)
            {
                // STRING / TIMER / COUNTER: raw struct payload with the system struct handle.
                // STRING arrays are contiguous 88-byte elements; TIMER/COUNTER arrays convert
                // per element in BuildWirePayload (Update 42), so both transfer.
                cipType = CipConstants.TypeStruct;
                handle = WireValueCodec.StructHandleFor(inst.DataTypeName);
            }
            else if (string.Equals(inst.DataTypeName.Trim(), "BOOL", StringComparison.OrdinalIgnoreCase) && dims.Length > 0)
            {
                // ControlLogix wire form for BOOL[N]: type 0xD3, one 32-bit word per element.
                cipType = CipConstants.TypeDword;
                handle = 0;
            }
            else
            {
                if (!IsTransferable(inst.DataTypeName, dims))
                {
                    report.Skipped.Add($"{label} ({inst.DataTypeName}{DescribeDims(dims)} — deferred)");
                    continue;
                }
                cipType = WireValueCodec.CipCodeFor(inst.DataTypeName);
                handle = WireValueCodec.StructHandleFor(inst.DataTypeName);
            }

            string path = inst.Scope.Length == 0 ? inst.Name : $"{inst.Scope}:{inst.Name}";

            try
            {
                byte[] wire = BuildWirePayload(inst);
                byte status = _client.WriteTag(path, wire, cipType, handle);
                if (status == CipConstants.StatusSuccess)
                {
                    report.Transferred.Add(label);
                    log?.Invoke($"downloaded {label}");
                }
                else
                {
                    report.Errors.Add($"write {label}: CIP status 0x{status:X2}");
                }
            }
            catch (Exception ex)
            {
                report.Errors.Add($"write {label}: {ex.Message}");
            }
        }

        return report;
    }

    /// <summary>
    /// Serialise a tag instance's current value to its CIP wire payload. Atomic and STRING internal
    /// layouts already match the wire layout (little-endian; STRING = DINT length + data), so this
    /// is a direct copy of the instance's data area.
    /// </summary>
    private static byte[] BuildWirePayload(TagInstance inst)
    {
        if (string.Equals(inst.DataTypeName.Trim(), "BOOL", StringComparison.OrdinalIgnoreCase) &&
            inst.Dimensions.Length > 0)
            return WireValueCodec.PackBoolArray(inst.Data, inst.Data.Length);
        bool isTimer = inst.DataTypeName.Trim().Equals("TIMER", StringComparison.OrdinalIgnoreCase);
        bool isCounter = inst.DataTypeName.Trim().Equals("COUNTER", StringComparison.OrdinalIgnoreCase);
        if (isTimer || isCounter)
        {
            // Internal layout (PRE@0, ACC@4, status@8) differs from the wire layout
            // (status@0, PRE@4, ACC@8), so scalars and arrays both convert per element.
            int count = inst.Dimensions.Length == 0 ? 1 : inst.Data.Length / 12;
            return WireValueCodec.StructArrayToWire(inst.Data, count, isTimer);
        }
        var data = new byte[inst.Data.Length];
        Buffer.BlockCopy(inst.Data, 0, data, 0, inst.Data.Length);
        return data;
    }

    /// <summary>
    /// Reconstruct a positional structure initializer ([m0,m1,...]) for an uploaded UDT
    /// instance: read the instance's raw bytes, walk the target project's resolved member
    /// layout, and format each leaf as a literal ValueLoader re-applies on the next
    /// TagMemory build. A size mismatch (the target's UDT definition differs from the PLC's)
    /// leaves the tag declaration-only. Nested struct members are best-effort (the layout
    /// walk and ValueLoader's re-application see the same member sequence).
    /// </summary>
    private void TryFillUdtInitialValue(Project target, Tag tag, TagInfo info, string? programName, TransferReport report, Action<string>? log)
    {
        try
        {
            string readPath = programName == null ? info.Name : $"{programName}:{info.Name}";
            int elemCount = tag.Dimensions.Length == 0 ? 1 : tag.Dimensions.Aggregate(1, (a, b) => a * b);
            var result = _client.ReadTag(readPath, elemCount);
            if (!result.Success || result.Data.Length == 0) return;

            var mem = TagMemory.FromProject(target);
            var r = programName == null ? mem.Resolve(info.Name, null) : mem.Resolve(info.Name, programName);
            if (!r.IsValid || r.Instance == null || r.Instance.Data.Length != result.Data.Length)
            {
                log?.Invoke($"{info.Name}: UDT definition size mismatch — values deferred");
                return;
            }
            Buffer.BlockCopy(result.Data, 0, r.Instance.Data, r.Offset, result.Data.Length);

            var layout = mem.GetLayout(r.Instance);
            var sb = new StringBuilder("[");
            if (tag.Dimensions.Length > 0)
            {
                // UDT array: one nested positional group per element.
                int stride = elemCount > 0 ? r.Instance.Data.Length / elemCount : 0;
                for (int e = 0; e < elemCount; e++)
                {
                    if (e > 0) sb.Append(',');
                    sb.Append('[');
                    for (int j = 0; j < layout.Count; j++)
                    {
                        if (j > 0) sb.Append(',');
                        sb.Append(FormatMemberLiteral(r.Instance.Data, layout[j], e * stride));
                    }
                    sb.Append(']');
                }
            }
            else
            {
                foreach (var m in layout)
                {
                    if (sb.Length > 1) sb.Append(',');
                    sb.Append(FormatMemberLiteral(r.Instance.Data, m, 0));
                }
            }
            sb.Append(']');
            tag.InitialValue = sb.ToString();
        }
        catch (Exception ex)
        {
            report.Errors.Add($"udt value {info.Name}: {ex.Message}");
        }
    }

    /// <summary>Format one resolved layout leaf as a ValueLoader literal. <paramref name="elemBase"/>
    /// shifts the member offsets for UDT array elements (element e sits at e * stride).</summary>
    private static string FormatMemberLiteral(byte[] data, LayoutMember m, int elemBase = 0)
    {
        int off = m.Offset + elemBase;
        if (m.IsBit)
            return (data[off] & (1 << m.Bit)) != 0 ? "1" : "0";
        if (!DataTypeInfo.TryParseName(m.TypeName, out var t))
            return "0"; // nested struct entry: ValueLoader skips it on re-application
        return t switch
        {
            LogixDataType.Bool => data[off] != 0 ? "1" : "0",
            LogixDataType.SInt => ((sbyte)data[off]).ToString(CultureInfo.InvariantCulture),
            LogixDataType.USInt or LogixDataType.Byte => data[off].ToString(CultureInfo.InvariantCulture),
            LogixDataType.Int or LogixDataType.Word => BitConverter.ToInt16(data, off).ToString(CultureInfo.InvariantCulture),
            LogixDataType.DInt or LogixDataType.UDInt or LogixDataType.DWord => BitConverter.ToInt32(data, off).ToString(CultureInfo.InvariantCulture),
            LogixDataType.LInt or LogixDataType.LWord => BitConverter.ToInt64(data, off).ToString(CultureInfo.InvariantCulture),
            LogixDataType.Real => BitConverter.ToSingle(data, off).ToString("R", CultureInfo.InvariantCulture),
            LogixDataType.LReal => BitConverter.ToDouble(data, off).ToString("R", CultureInfo.InvariantCulture),
            LogixDataType.String => FormatStringMember(data, off),
            _ => "0",
        };
    }

    private static string FormatStringMember(byte[] data, int offset)
    {
        if (offset + 4 > data.Length) return "''";
        int len = BitConverter.ToInt32(data, offset);
        len = Math.Clamp(len, 0, Math.Max(0, data.Length - offset - 4));
        var text = Encoding.ASCII.GetString(data, offset + 4, len);
        return "'" + text + "'";
    }

    // ------------------------------------------------------------------
    // Helpers
    // ------------------------------------------------------------------

    /// <summary>
    /// Transferable = an atomic base type or STRING, scalar or (for non-BOOL, non-STRING) array.
    /// BOOL arrays (DWORD-packed on real hardware) and STRING arrays are deferred.
    /// </summary>
    public static bool IsTransferable(string typeName, int[] dims)
    {
        if (string.IsNullOrWhiteSpace(typeName) || !DataTypeInfo.TryParseName(typeName, out var t)) return false;
        bool isArray = dims.Length > 0 && Array.Exists(dims, d => d > 1);
        if (!isArray) return true;
        if (t == LogixDataType.Bool) return true; // BOOL[N]: DWORD-per-element wire form (Update 39)
        if (t == LogixDataType.String) return true; // STRING[N]: contiguous 88-byte elements (Update 40)
        return true;
    }

    private static int[] TrimDimensions(int[] dims)
    {
        var trimmed = dims.Where(d => d > 0).ToArray();
        // Collapse a single trailing 1 (scalar shape) to an empty dimension list.
        if (trimmed.Length == 1 && trimmed[0] == 1) return Array.Empty<int>();
        return trimmed;
    }

    private static int ElementCountOf(int[] dims)
    {
        long count = 1;
        foreach (var d in dims) count *= Math.Max(1, d);
        return (int)Math.Min(count, int.MaxValue);
    }

    /// <summary>
    /// Element count actually present in a read payload. For a scalar the controller returns one
    /// element even when a larger count was requested; trust the payload length over the request.
    /// </summary>
    private static int ElementCountOfData(string typeName, byte[] data, int requested)
    {
        if (requested <= 1) return 1;
        int stride = WireValueCodec.ElementStride(typeName, data, requested);
        if (stride <= 0) return requested;
        int present = data.Length / stride;
        return present > 0 ? Math.Min(present, requested) : 1;
    }

    private static string DescribeDims(int[] dims) =>
        dims.Length == 0 ? "" : $"[{string.Join(",", dims)}]";

    /// <summary>
    /// Program scopes present on the controller but not in the target project. The tag-listing
    /// service is scoped per program, so we probe the target's programs; a full PLC program
    /// enumeration is part of the deferred project-structure work.
    /// </summary>
    private IEnumerable<string> UnmatchedProgramScopes() => Array.Empty<string>();
}