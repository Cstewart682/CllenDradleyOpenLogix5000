using System.Collections;

namespace OpenLogix5000.Core.Model;

/// <summary>Where a tag lives, mirroring Studio 5000's tag scopes.</summary>
public enum TagScope
{
    Controller,
    Program,
    Io,          // I/O tags mapped to modules (Studio: "I/O Configuration" tags)
    Alias,       // alias pointing at another tag
    Permanent,   // controller-permanent tags (Studio 5000 v32+ feature)
}

/// <summary>Display radix options for a tag.</summary>
public enum TagRadix
{
    Decimal,
    Hex,
    Octal,
    Binary,
    Real,        // float display
    String,
    Enum,
    Time,
    DateAndTime,
}

/// <summary>Engineering-unit scaling as edited in the tag's Scale panel.</summary>
public sealed class TagScaling
{
    public bool Enabled { get; set; }
    public double MaxRaw { get; set; } = 32767;
    public double MinRaw { get; set; } = 0;
    public double MaxEng { get; set; } = 100;
    public double MinEng { get; set; } = 0;

    public double ScaleToEng(double raw)
    {
        if (!Enabled || MaxRaw == MinRaw) return raw;
        return MinEng + (raw - MinRaw) * (MaxEng - MinEng) / (MaxRaw - MinRaw);
    }

    public double ScaleFromEng(double eng)
    {
        if (!Enabled || MaxEng == MinEng) return eng;
        return MinRaw + (eng - MinEng) * (MaxRaw - MinRaw) / (MaxEng - MinEng);
    }
}

/// <summary>
/// A single tag declaration. Data type is expressed by name (base type or UDT name) exactly as
/// Studio 5000 stores it; dimensions are the declared array shape (empty = scalar).
/// Values live in the tag database (TagDatabase) so the model stays serializable without
/// embedding live state; initial values are kept here for fresh downloads.
/// </summary>
public sealed class Tag
{
    public string Name { get; set; } = "";
    public string DataTypeName { get; set; } = "DINT";
    public int[] Dimensions { get; set; } = Array.Empty<int>();
    public TagScope Scope { get; set; } = TagScope.Controller;

    /// <summary>Owning program name for program/alias scope ("" = controller scope).</summary>
    public string ProgramName { get; set; } = "";

    public TagRadix Radix { get; set; } = TagRadix.Decimal;
    public string Description { get; set; } = "";
    public string EngineeringUnits { get; set; } = "";
    public TagScaling? Scaling { get; set; }

    /// <summary>Initial value as Studio shows it ("0", "12.5", "'text'", "[1,2,3]").</summary>
    public string InitialValue { get; set; } = "";

    /// <summary>Alias tags: the tag this one points at (full path text).</summary>
    public string AliasFor { get; set; } = "";

    public bool Permanent { get; set; }
    public bool ExternalAccess { get; set; } = true;
    public bool Hidden { get; set; }
    public bool BaselineEdited { get; set; }
    public string? Comment { get; set; }

    /// <summary>True when the type name refers to a UDT rather than a base type.</summary>
    public bool IsBaseType => DataTypeInfo.TryParseName(DataTypeName, out _);

    public bool IsArray => Dimensions.Length > 0;

    /// <summary>Total element count for arrays (product of dimensions).</summary>
    public long ElementCount
    {
        get
        {
            long n = 1;
            foreach (var d in Dimensions) n *= Math.Max(1, d);
            return n;
        }
    }

    public Tag Clone() => (Tag)MemberwiseClone();

    public override string ToString() =>
        IsArray ? $"{Name}[{string.Join(",", Dimensions)}] : {DataTypeName}" : $"{Name} : {DataTypeName}";
}

/// <summary>
/// Ordered tag collection with scope-aware lookup. Names are case-insensitive inside a scope
/// (Logix rule) but kept with original casing for display.
/// </summary>
public sealed class TagCollection : IEnumerable<Tag>
{
    private readonly Dictionary<string, Tag> _tags = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<Tag> _order = new();

    public IReadOnlyList<Tag> Order => _order;
    public int Count => _order.Count;

    public Tag? this[string name] => _tags.TryGetValue(name, out var t) ? t : null;

    public Tag? Find(string name) => _tags.TryGetValue(name, out var t) ? t : null;

    public bool Contains(string name) => _tags.ContainsKey(name);

    public void Add(Tag tag)
    {
        if (string.IsNullOrWhiteSpace(tag.Name)) throw new ArgumentException("Tag name required.", nameof(tag));
        if (_tags.ContainsKey(tag.Name))
            throw new InvalidOperationException($"Tag '{tag.Name}' already exists in this scope.");
        _tags.Add(tag.Name, tag);
        _order.Add(tag);
    }

    public bool Remove(string name)
    {
        if (!_tags.Remove(name, out var tag)) return false;
        _order.Remove(tag);
        return true;
    }

    public void Rename(string oldName, string newName)
    {
        if (!_tags.TryGetValue(oldName, out var tag)) throw new KeyNotFoundException($"No tag '{oldName}'.");
        if (_tags.ContainsKey(newName)) throw new InvalidOperationException($"Tag '{newName}' already exists.");
        _tags.Remove(oldName);
        tag.Name = newName;
        _tags.Add(newName, tag);
    }

    public void Clear()
    {
        _tags.Clear();
        _order.Clear();
    }

    public IEnumerator<Tag> GetEnumerator() => _order.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}