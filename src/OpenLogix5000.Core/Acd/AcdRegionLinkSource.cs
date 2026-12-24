namespace OpenLogix5000.Core.Acd;

/// <summary>
/// Routine → logic-region linkage from RegnLink.Dat (Update 76). The file holds a flat,
/// file-ordered list of 20-byte node records —
/// <c>[u32 0][u32 0xFFFFFFFF][oid][oid][first_child]</c> — one per routine and per logic-region
/// group (verified against ACDTestsWithAOI.ACD; see docs\ACD_RE.md §8.7). Studio writes a
/// non-ladder routine's logic region as the node record that immediately follows the routine's
/// own node record: FBDRoutine is followed by the FBD region whose SbRegion "REGION NT" texts
/// carry the FBD body. Ladder routines are followed by the next routine instead (their rungs
/// hang off the Region Map directly), so consumers only query non-ladder routines.
/// </summary>
internal sealed class AcdRegionLinkSource
{
    private readonly List<uint> _nodeOrder = new();
    private readonly Dictionary<uint, int> _index = new();

    private AcdRegionLinkSource() { }

    /// <summary>Number of node records found (diagnostics).</summary>
    public int NodeCount => _nodeOrder.Count;

    public static AcdRegionLinkSource Build(AcdArchive archive, List<string> warnings)
    {
        var link = new AcdRegionLinkSource();
        var entry = archive["RegnLink.Dat"];
        if (entry == null) return link;
        byte[] data;
        try { data = entry.Data; }
        catch (Exception ex)
        {
            warnings.Add($"RegnLink.Dat read failed: {ex.Message}");
            return link;
        }
        for (int j = 0; j + 20 <= data.Length; j++)
        {
            if (data[j] == 0 && data[j + 1] == 0 && data[j + 2] == 0 && data[j + 3] == 0
                && data[j + 4] == 0xFF && data[j + 5] == 0xFF && data[j + 6] == 0xFF && data[j + 7] == 0xFF
                && data[j + 8] == data[j + 12] && data[j + 9] == data[j + 13]
                && data[j + 10] == data[j + 14] && data[j + 11] == data[j + 15])
            {
                uint oid = BitConverter.ToUInt32(data, j + 8);
                if (oid == 0 || oid == 0xFFFFFFFF) continue;
                if (link._index.ContainsKey(oid)) continue; // first occurrence wins
                link._index[oid] = link._nodeOrder.Count;
                link._nodeOrder.Add(oid);
            }
        }
        return link;
    }

    /// <summary>The node record that follows the given oid in file order — for a non-ladder
    /// routine this is its logic region group.</summary>
    public bool TryGetNextNode(uint oid, out uint nextOid)
    {
        nextOid = 0;
        if (!_index.TryGetValue(oid, out int i)) return false;
        if (i + 1 >= _nodeOrder.Count) return false;
        nextOid = _nodeOrder[i + 1];
        return nextOid != oid;
    }
}