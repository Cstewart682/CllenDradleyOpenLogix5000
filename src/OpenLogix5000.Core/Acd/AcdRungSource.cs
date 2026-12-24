using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace OpenLogix5000.Core.Acd;

/// <summary>
/// Rung-level logic extracted from an .ACD project. Two structures cooperate:
/// <list type="bullet">
/// <item><description>The <c>Region Map</c> component in Comps.Dat maps each routine's object id
/// to an ordered list of rung ids (the order key is the entry's second u32 — Studio stores the
/// rung sequence there).</description></item>
/// <item><description>SbRegion.Dat holds the rung text: each 0xFAFA record carries the rung object
/// id at payload offset 6, a 29-byte language tag at 10 ("Rung NT"/"REGION NT" for logic) and the
/// UTF-16LE source at 55. Tag/member references appear as <c>@&lt;oid-hex&gt;@</c> and are resolved
/// against the component name table.</description></item>
/// </list>
/// The result is per-routine L5K neutral-text lines, ready for <c>L5kRungText.ParseRung</c>.
/// Ladder rungs hang directly off the routine's object id in the Region Map. A non-ladder (FBD)
/// routine's body is the ordered "REGION NT" text of its logic region — the Region Map maps that
/// region id to its child rung ids; the routine→region hop is the RegnLink.Dat node order, resolved
/// by <see cref="AcdRegionLinkSource"/> (Update 76). ST/SFC bodies are stored opaque in current
/// files; see docs\ACD_RE.md §8.7.
/// </summary>
internal sealed class AcdRungSource
{
    private readonly Dictionary<uint, List<string>> _rungsByRoutine;

    private AcdRungSource(Dictionary<uint, List<string>> rungsByRoutine) => _rungsByRoutine = rungsByRoutine;

    /// <summary>True when the routine (by object id) has ladder rung source lines.</summary>
    public bool TryGetRungs(uint routineObjectId, out List<string> rungTexts)
        => _rungsByRoutine.TryGetValue(routineObjectId, out rungTexts!);

    /// <summary>Number of routines that carry rung source (diagnostics).</summary>
    public int RoutineCount => _rungsByRoutine.Count;

    public static AcdRungSource Build(AcdArchive archive, AcdCompsFile comps, List<string> warnings)
    {
        var rungsByRoutine = new Dictionary<uint, List<string>>();

        // 1. SbRegion.Dat: rung object id -> resolved rung text.
        var rungText = new Dictionary<uint, string>();
        var sbEntry = archive["SbRegion.Dat"];
        if (sbEntry != null)
        {
            try
            {
                var dat = AcdDatFile.Parse(sbEntry.Data);
                foreach (var rec in dat.Records)
                {
                    if (rec.Identifier != AcdDatFile.IdComponent) continue;
                    var b = rec.Buffer;
                    if (b.Length < 55) continue;
                    uint oid = BitConverter.ToUInt32(b, 6);
                    if (oid == 0 || oid == 0xFFFFFFFF) continue;
                    string lang = Encoding.UTF8.GetString(b, 10, 29).TrimEnd('\0');
                    if (lang != "Rung NT" && lang != "REGION NT") continue;
                    uint len = BitConverter.ToUInt32(b, 51);
                    if (len == 0 || 55 + len > b.Length) continue;
                    string text = Encoding.Unicode.GetString(b, 55, (int)len).TrimEnd('\0');
                    rungText[oid] = ResolveTagReferences(text, comps);
                }
            }
            catch (Exception ex)
            {
                warnings.Add($"SbRegion.Dat parse failed: {ex.Message}");
            }
        }

        // 2. Region Map component: routine oid -> ordered rung ids -> resolved texts.
        var regionMap = comps.Records
            .Where(r => r.Name == "Region Map" && r.Payload.Length > 0)
            .OrderByDescending(r => r.Payload.Length)
            .FirstOrDefault();
        if (regionMap != null)
        {
            try
            {
                foreach (var (parent, orderedRungOids) in ParseRegionMap(regionMap.Payload))
                {
                    var texts = new List<string>();
                    foreach (var rungOid in orderedRungOids)
                        if (rungText.TryGetValue(rungOid, out var t) && t.Length > 0) texts.Add(t);
                    if (texts.Count > 0) rungsByRoutine[parent] = texts;
                }
            }
            catch (Exception ex)
            {
                warnings.Add($"Region Map parse failed: {ex.Message}");
            }
        }

        return new AcdRungSource(rungsByRoutine);
    }

    /// <summary>Replace <c>@&lt;oid-hex&gt;@</c> tag/member references with component names.</summary>
    private static string ResolveTagReferences(string text, AcdCompsFile comps)
        => Regex.Replace(text, @"@([0-9a-fA-F]+)@", m =>
        {
            if (uint.TryParse(m.Groups[1].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var oid))
            {
                var name = comps.NameOf(oid);
                if (!string.IsNullOrEmpty(name)) return name!;
            }
            return m.Value;
        });

    /// <summary>
    /// Parse a Region Map payload into (parent oid, rung oids ordered by the map's sequence key).
    /// Modern records carry a 78-byte prefix with a self-describing length at 0x4A and entries at
    /// 0x4E; legacy records use a 28-byte prefix with entries at 0x1C. Each entry is a 16-byte
    /// (parent, sequence, unknown, object_id) quad; a trailing 12-byte partial entry is ignored.
    /// </summary>
    private static IEnumerable<(uint Parent, List<uint> RungOids)> ParseRegionMap(byte[] payload)
    {
        if (payload.Length == 0x4A) yield break; // header-only (empty project)

        int identifierOffset;
        int entriesLength;
        if (payload.Length >= 78 && BitConverter.ToUInt32(payload, 0x4A) == (uint)(payload.Length - 0x4A))
        {
            identifierOffset = 0x4E;
            entriesLength = (int)BitConverter.ToUInt32(payload, 0x4A) - 4;
        }
        else if (payload.Length >= 28)
        {
            identifierOffset = 0x1C;
            entriesLength = payload.Length - identifierOffset;
        }
        else
        {
            yield break;
        }

        int trailer = entriesLength % 16;
        if (trailer != 0 && trailer != 12) yield break;
        int recordEnd = identifierOffset + entriesLength - trailer;

        var byParent = new Dictionary<uint, List<(int Order, uint Oid)>>();
        for (int j = identifierOffset; j + 16 <= recordEnd; j += 16)
        {
            uint parent = BitConverter.ToUInt32(payload, j);
            uint order = BitConverter.ToUInt32(payload, j + 4);
            uint obj = BitConverter.ToUInt32(payload, j + 12);
            if (obj == 0 || obj == 0xFFFFFFFF) continue;
            if (!byParent.TryGetValue(parent, out var list))
            {
                list = new List<(int, uint)>();
                byParent[parent] = list;
            }
            list.Add(((int)order, obj));
        }
        foreach (var (parent, list) in byParent)
            yield return (parent, list.OrderBy(x => x.Order).Select(x => x.Oid).ToList());
    }
}