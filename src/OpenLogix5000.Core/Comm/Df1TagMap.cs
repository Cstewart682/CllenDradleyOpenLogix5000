using OpenLogix5000.Core.Model;

namespace OpenLogix5000.Core.Comm;

/// <summary>
/// Maps project tags onto DF1 integer-file words (N7) so the DF1 driver and the data monitor can
/// reach Logix-style tags over a word-addressable link. MVP mapping: 16-bit scalars occupy one
/// word, 32-bit scalars/REAL two words, arrays occupy element-count × words-per-element; strings,
/// timers, counters and 64-bit types are skipped (not representable in the word model).
/// </summary>
public sealed class Df1TagMap
{
    public const int FileNumber = 7; // N7 integer file

    public sealed record Entry(string Path, int Element, int Words, string DataType);

    private readonly Dictionary<string, Entry> _byPath = new(StringComparer.Ordinal);

    public IReadOnlyDictionary<string, Entry> Entries => _byPath;

    public bool TryGet(string path, out Entry entry) => _byPath.TryGetValue(path, out entry!);

    public static Df1TagMap Build(Project project)
    {
        var map = new Df1TagMap();
        int element = 0;

        void Add(string path, Tag tag)
        {
            int wordsPerElement = WordsPerElement(tag.DataTypeName, out _);
            if (wordsPerElement == 0) return; // unsupported type — skip
            int elements = 1;
            foreach (var d in tag.Dimensions) elements *= Math.Max(1, d);
            map._byPath[path] = new Entry(path, element, wordsPerElement * elements, tag.DataTypeName);
            element += wordsPerElement * elements;
        }

        foreach (var tag in project.Controller.ControllerTags.Order)
            Add(tag.Name, tag);
        foreach (var program in project.Controller.AllPrograms)
            foreach (var tag in program.Tags.Order)
                Add($"{program.Name}:{tag.Name}", tag);

        return map;
    }

    /// <summary>Words per element for a type, 0 when unsupported. Also reports whether the
    /// initial value should be parsed as a float (REAL).</summary>
    public static int WordsPerElement(string dataTypeName, out bool isFloat)
    {
        isFloat = false;
        switch (dataTypeName.ToUpperInvariant())
        {
            case "SINT" or "USINT" or "INT" or "UINT" or "BYTE":
                return 1;
            case "DINT" or "WORD" or "UDINT" or "DWORD":
                return 2;
            case "REAL":
                isFloat = true;
                return 2;
            case "LINT" or "ULINT" or "LWORD":
                return 4;
            case "LREAL":
                return 8;
            default:
                return 0; // BOOL/STRING/TIMER/COUNTER/STRUCT/AOI — not in the word model
        }
    }

    /// <summary>Seed words for a tag's initial value (best effort; zeros when unparseable).</summary>
    public static short[] SeedWords(Tag tag)
    {
        int words = WordsPerElement(tag.DataTypeName, out bool isFloat);
        int elements = tag.Dimensions.Length == 0 ? 1 : Product(tag.Dimensions);
        var result = new short[words * elements];
        if (words == 0) return result;

        long numeric = 0;
        if (isFloat)
        {
            if (float.TryParse(tag.InitialValue?.Trim(), out float f))
                numeric = BitConverter.SingleToInt32Bits(f);
        }
        else if (!long.TryParse(tag.InitialValue?.Trim(), out numeric))
        {
            numeric = 0;
        }

        // First element carries the initial value; remaining array elements stay zero
        // (Studio-style initial-value semantics apply to element [0]).
        WriteWords(result, 0, words, numeric);
        return result;
    }

    private static int Product(int[] dims)
    {
        int p = 1;
        foreach (var d in dims) p *= Math.Max(1, d);
        return p;
    }

    private static void WriteWords(short[] buffer, int offset, int words, long value)
    {
        for (int i = 0; i < words; i++)
        {
            int shift = i * 16;
            buffer[offset + i] = (short)(((ulong)value >> shift) & 0xFFFF);
        }
    }
}