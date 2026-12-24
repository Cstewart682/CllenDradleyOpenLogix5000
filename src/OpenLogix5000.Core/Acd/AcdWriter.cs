namespace OpenLogix5000.Core.Acd;

/// <summary>
/// Write side of the .ACD container. v1 writes preserve the original stored bytes verbatim
/// (byte-identical repack), optionally replacing one embedded file. Full project regeneration
/// from the model (new Comps.Dat, SbRegion, etc.) is a later update; until then the writer
/// round-trips what it read.
/// </summary>
public static class AcdWriter
{
    /// <summary>Serialize an archive to bytes (byte-identical repack of the stored entries).</summary>
    public static byte[] ToBytes(AcdArchive archive) => archive.ToBytes();

    /// <summary>Write an archive to disk.</summary>
    public static void Write(AcdArchive archive, string path) => archive.Save(path);

    /// <summary>
    /// Copy of <paramref name="archive"/> with one embedded file replaced. The payload is stored
    /// gzip-compressed when <paramref name="gzip"/> is true or the original entry was compressed.
    /// </summary>
    public static AcdArchive ReplaceEntry(AcdArchive archive, string name, byte[] data, bool? gzip = null)
        => archive.WithEntry(name, data, gzip);
}