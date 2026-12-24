using System.Text;

namespace OpenLogix5000.Core.Acd;

/// <summary>
/// Rung comments extracted from <c>Comments.Dat</c> (Update 75). Each 0xFAFA record is an
/// ASCII comment keyed by <c>parent = (comment_id &lt;&lt; 16) | cip_type</c> — the same key an
/// object's RxGeneric header carries at payload offsets 0x0C/0x0A. A record is a *user rung
/// comment* (rather than schema/metadata) when its <c>rung_content</c> field (u32 at body
/// offset 4 of the 13-byte <c>unknown_1</c> block) is non-zero; the 1-based rung index is the
/// object_id field and the NUL-terminated ASCII text follows the body. Verified against
/// ACDTestsWithAOI.ACD ("Im a Rung Comment" on MainRoutine rung 0).
/// </summary>
internal sealed class AcdCommentSource
{
    private readonly List<(uint Parent, int RungIndex, string Text)> _comments;

    private AcdCommentSource(List<(uint, int, string)> comments) => _comments = comments;

    /// <summary>Number of rung comments found (diagnostics).</summary>
    public int Count => _comments.Count;

    /// <summary>True when the object identified by <paramref name="parentKey"/> has a comment on rung <paramref name="rungIndex"/>.</summary>
    public bool TryGetRungComment(uint parentKey, int rungIndex, out string text)
    {
        foreach (var (parent, idx, t) in _comments)
        {
            if (parent == parentKey && idx == rungIndex) { text = t; return true; }
        }
        text = "";
        return false;
    }

    public static AcdCommentSource Build(AcdArchive archive, List<string> warnings)
    {
        var comments = new List<(uint, int, string)>();
        var entry = archive["Comments.Dat"];
        if (entry == null) return new AcdCommentSource(comments);

        try
        {
            var dat = AcdDatFile.Parse(entry.Data);
            foreach (var rec in dat.Records)
            {
                if (rec.Identifier != AcdDatFile.IdComponent) continue;
                var b = rec.Buffer;
                if (b.Length < 0x30) continue;

                ushort recordType = BitConverter.ToUInt16(b, 6);
                if (recordType != 1 && recordType != 2) continue; // AsciiRecord only

                uint rungContent = BitConverter.ToUInt32(b, 0x12);
                if (rungContent == 0) continue; // schema/metadata, not a user rung comment

                uint parent = BitConverter.ToUInt32(b, 10);
                uint rungIndex1 = BitConverter.ToUInt32(b, 0x1B);
                if (rungIndex1 == 0) continue; // object_id is 1-based; 0 = unset

                int nul = Array.IndexOf(b, (byte)0, 0x2C);
                if (nul < 0) nul = b.Length;
                string text = Encoding.ASCII.GetString(b, 0x2C, nul - 0x2C).TrimEnd('\0', '\r', '\n');

                comments.Add((parent, (int)rungIndex1 - 1, text));
            }
        }
        catch (Exception ex)
        {
            warnings.Add($"Comments.Dat parse failed: {ex.Message}");
        }

        return new AcdCommentSource(comments);
    }
}