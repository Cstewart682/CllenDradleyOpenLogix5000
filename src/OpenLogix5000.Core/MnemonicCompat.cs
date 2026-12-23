namespace OpenLogix5000.Core;

/// <summary>
/// Instruction-mnemonic compatibility between Logix Designer v35-and-earlier and v36-and-later.
///
/// Official source: Studio 5000 Logix Designer help, "Updated instruction mnemonics" —
/// "In Logix Designer versions 36 and later, these instruction mnemonics have been updated to
/// conform to IEC 61131-3 and PLCopen standards." The table below is that page verbatim.
///
/// OpenLogix5000 stores and exports the v36+ (canonical) mnemonic and accepts the v35-and-earlier
/// spelling on input, mirroring how a current Logix Designer opens an older project: the old
/// mnemonic keeps working, the editor shows (and saves) the new one.
/// </summary>
public static class MnemonicCompat
{
    /// <summary>v35-and-earlier mnemonic -> v36-and-later canonical mnemonic.</summary>
    public static IReadOnlyDictionary<string, string> LegacyToCanonical { get; } =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["ACS"] = "ACOS",   // Arc Cosine
            ["ASN"] = "ASIN",   // Arc Sine
            ["ATN"] = "ATAN",   // Arc Tangent
            ["TOD"] = "TO_BCD", // Convert to BCD
            ["FRD"] = "BCD_TO", // Convert from BCD
            ["EQU"] = "EQ",     // Equal To
            ["GRT"] = "GT",     // Greater Than
            ["GEQ"] = "GE",     // Greater Than or Equal To
            ["LEQ"] = "LE",     // Less Than or Equal To
            ["LES"] = "LT",     // Less Than
            ["LIM"] = "LIMIT",  // Limit
            ["MOV"] = "MOVE",   // Move
            ["NEQ"] = "NE",     // Not Equal To
            ["SQR"] = "SQRT",   // Square Root
            ["TRN"] = "TRUNC",  // Truncate
            ["XPY"] = "EXPT",   // X to the Power of Y
        };

    /// <summary>Canonical mnemonic -> the v35-and-earlier spelling (for UI hints / docs).</summary>
    public static IReadOnlyDictionary<string, string> CanonicalToLegacy { get; } =
        LegacyToCanonical.ToDictionary(kvp => kvp.Value, kvp => kvp.Key, StringComparer.OrdinalIgnoreCase);

    /// <summary>Maps any accepted spelling to its canonical v36+ form; unknown names pass through
    /// upper-cased so the engine's "unknown instruction" fault still fires for them.</summary>
    public static string Normalize(string mnemonic)
    {
        var key = mnemonic.Trim().ToUpperInvariant();
        return LegacyToCanonical.TryGetValue(key, out var canonical) ? canonical : key;
    }

    /// <summary>True when the name is a canonical v36+ mnemonic or a v35-and-earlier alias.</summary>
    public static bool IsKnown(string mnemonic)
    {
        var key = mnemonic.Trim().ToUpperInvariant();
        return LegacyToCanonical.ContainsKey(key) || CanonicalToLegacy.ContainsKey(key);
    }
}