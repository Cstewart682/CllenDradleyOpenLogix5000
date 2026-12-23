using System.Globalization;
using System.Text;

namespace OpenLogix5000.Core.L5x;

/// <summary>
/// Shared encodings for the L5X interchange format (decoded from the ref-l5x corpus and the
/// schema-reference XSD; see docs\L5X_SCHEMA.md).
/// </summary>
public static class L5xFormat
{
    public const string SchemaRevision = "1.0";
    public const string SoftwareRevision = "37.00";
    public const string ExportOptions = "NoRawData L5KData DecoratedData ForceProtectedEncoding AllProjDocTrans";

    /// <summary>Rockwell "ctime" date format, e.g. "Wed Jun 24 12:00:00 2026".</summary>
    public static string CTime(DateTime dt) =>
        dt.ToString("ddd MMM d HH:mm:ss yyyy", CultureInfo.InvariantCulture);

    public static DateTime ParseCTime(string text) =>
        DateTime.TryParseExact(text.Trim(), "ddd MMM d HH:mm:ss yyyy", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var dt) ? dt : DateTime.Now;

    // ---------- radix ----------

    public static string RadixToL5x(Model.TagRadix radix) => radix switch
    {
        Model.TagRadix.Decimal => "Decimal",
        Model.TagRadix.Hex => "Hex",
        Model.TagRadix.Octal => "Octal",
        Model.TagRadix.Binary => "Binary",
        Model.TagRadix.Real => "Float",
        Model.TagRadix.String => "NullType",
        Model.TagRadix.Enum => "NullType",
        Model.TagRadix.Time => "Time",
        Model.TagRadix.DateAndTime => "Date/Time",
        _ => "Decimal",
    };

    public static Model.TagRadix RadixFromL5x(string? text) => text?.Trim() switch
    {
        "Hex" => Model.TagRadix.Hex,
        "Octal" => Model.TagRadix.Octal,
        "Binary" => Model.TagRadix.Binary,
        "Float" or "Exponential" => Model.TagRadix.Real,
        "Time" => Model.TagRadix.Time,
        "Date/Time" => Model.TagRadix.DateAndTime,
        _ => Model.TagRadix.Decimal,
    };

    // ---------- routine language ----------

    public static string LanguageToL5x(Model.RoutineLanguage language) => language switch
    {
        Model.RoutineLanguage.Ladder => "RLL",
        Model.RoutineLanguage.StructuredText => "ST",
        Model.RoutineLanguage.FunctionBlock => "FBD",
        Model.RoutineLanguage.SFC => "SFC",
        _ => "Typeless",
    };

    public static Model.RoutineLanguage LanguageFromL5x(string? text) => text?.Trim().ToUpperInvariant() switch
    {
        "RLL" => Model.RoutineLanguage.Ladder,
        "ST" => Model.RoutineLanguage.StructuredText,
        "FBD" => Model.RoutineLanguage.FunctionBlock,
        "SFC" => Model.RoutineLanguage.SFC,
        _ => Model.RoutineLanguage.Ladder,
    };

    // ---------- task type ----------

    public static string TaskTypeToL5x(Model.TaskType type) => type switch
    {
        Model.TaskType.Continuous => "CONTINUOUS",
        Model.TaskType.Periodic => "PERIODIC",
        Model.TaskType.Exception => "EVENT",
        Model.TaskType.Motion => "MOTION", // best-effort; Studio stores motion tasks as PERIODIC variants
        _ => "CONTINUOUS",
    };

    public static Model.TaskType TaskTypeFromL5x(string? text) => text?.Trim().ToUpperInvariant() switch
    {
        "PERIODIC" => Model.TaskType.Periodic,
        "EVENT" => Model.TaskType.Exception,
        "MOTION" => Model.TaskType.Motion,
        _ => Model.TaskType.Continuous,
    };

    // ---------- STRING initial-value literals ----------
    //
    // Authoritative form (ref-l5x\full-project-test.L5Sharp.Test.L5X):
    //     [0,'$00$00$00$00$00...$00']     capacity=0 (default 82), 88 raw bytes = LEN DINT + 84 data
    // The conveyor sample shows a capacity-less variant `['$00$00$00$00Batch_ID']` whose LEN field
    // disagrees with the visible text; the decoder below is lenient (see DecodeStringLiteral).

    /// <summary>Encode a string value as the L5X raw-byte literal `[0,'$HH...']`.</summary>
    public static string EncodeStringLiteral(string value, int capacity = 0)
    {
        var bytes = new List<byte>(88);
        bytes.AddRange(BitConverter.GetBytes(value.Length));
        bytes.AddRange(Encoding.Latin1.GetBytes(value));
        while (bytes.Count < 88) bytes.Add(0);

        var sb = new StringBuilder(256);
        sb.Append('[').Append(capacity).Append(",'");
        for (int i = 0; i < 88; i++)
        {
            sb.Append('$').Append(bytes[i].ToString("X2"));
        }
        sb.Append("']");
        return sb.ToString();
    }

    /// <summary>
    /// Decode a STRING tag's L5K data into plain text. Accepts:
    ///   [0,'$HH$HH...']  [n,'...']  ['...']  'plain text'
    /// Lenient rule for the LEN field: if it says 0 but visible characters follow, those characters
    /// are used (matches the conveyor sample's $00$00$00$00Batch_ID shape).
    /// </summary>
    public static string DecodeStringLiteral(string data)
    {
        var text = data.Trim();

        // Strip the optional [capacity,] prefix.
        if (text.StartsWith('['))
        {
            int close = text.IndexOf('\'');
            if (close > 0)
            {
                // leading number before the quote is the declared capacity; ignore it
            }
        }

        int q1 = text.IndexOf('\'');
        int q2 = q1 >= 0 ? text.LastIndexOf('\'') : -1;
        if (q1 < 0 || q2 <= q1)
            return text; // not a quoted literal at all

        var body = text[(q1 + 1)..q2];

        // Decode $HH escapes (and raw characters) into bytes.
        var bytes = new List<byte>(96);
        for (int i = 0; i < body.Length; i++)
        {
            if (body[i] == '$' && i + 2 < body.Length &&
                byte.TryParse(body.AsSpan(i + 1, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var b))
            {
                bytes.Add(b);
                i += 2;
            }
            else
            {
                bytes.AddRange(Encoding.Latin1.GetBytes(body[i].ToString()));
            }
        }

        if (bytes.Count < 4) return "";

        int len = BitConverter.ToInt32(bytes.ToArray(), 0);
        if (len > 0 && len <= bytes.Count - 4)
            return Encoding.Latin1.GetString(bytes.ToArray(), 4, len);

        // LEN says 0 (or is implausible): fall back to visible characters after the LEN field.
        var sb = new StringBuilder();
        for (int i = 4; i < bytes.Count && bytes[i] != 0; i++)
            sb.Append((char)bytes[i]);
        return sb.ToString();
    }
}