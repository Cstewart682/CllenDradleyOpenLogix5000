namespace OpenLogix5000.Core.Model;

/// <summary>
/// Ladder routine content: an ordered list of rungs. Each rung is a tree of nodes so arbitrary
/// parallel/series branch structures are expressible (the editor renders the tree; the scan
/// engine evaluates it). This mirrors Studio 5000's rung model without its internal BST/NXB
/// record encoding — structure is semantic, not byte-level.
/// </summary>
public sealed class LadderContent
{
    public List<LadderRung> Rungs { get; } = new();

    public LadderRung? FindRung(int number) => Rungs.FirstOrDefault(r => r.Number == number);

    public LadderContent Clone()
    {
        var c = new LadderContent();
        foreach (var r in Rungs) c.Rungs.Add(r.Clone());
        return c;
    }
}

/// <summary>One ladder rung: number, optional comment, and the condition tree feeding the right rail.</summary>
public sealed class LadderRung
{
    public int Number { get; set; }
    public string Comment { get; set; } = "";

    /// <summary>Condition tree. Evaluation: see ScanEngine.Evaluate. Default: empty (vacuously true).</summary>
    public RungNode Root { get; set; } = new RungSequence();

    /// <summary>Per-scanned-state: true when the rung condition was true this scan (simulator/online monitor).</summary>
    public bool LastScanResult { get; set; }

    public LadderRung Clone()
    {
        var r = new LadderRung { Number = Number, Comment = Comment, LastScanResult = LastScanResult };
        r.Root = CloneNode(Root);
        return r;
    }

    internal static RungNode CloneNode(RungNode node) => node switch
    {
        RungSequence s => new RungSequence { Elements = s.Elements.Select(CloneNode).ToList() },
        RungParallel p => new RungParallel { Branches = p.Branches.Select(CloneNode).ToList() },
        InstructionNode i => new InstructionNode { Instruction = i.Instruction.Clone() },
        _ => throw new NotSupportedException($"Unknown rung node '{node.GetType().Name}'."),
    };
}

/// <summary>Base class for rung tree nodes.</summary>
public abstract class RungNode;

/// <summary>A series chain of elements (evaluated left to right; all must pass unless an element is a latch-style output).</summary>
public sealed class RungSequence : RungNode
{
    public List<RungNode> Elements { get; set; } = new();
}

/// <summary>A parallel group: any branch true makes the group true (Studio's parallel branch structure).</summary>
public sealed class RungParallel : RungNode
{
    public List<RungNode> Branches { get; set; } = new();
}

/// <summary>A leaf instruction on a rung.</summary>
public sealed class InstructionNode : RungNode
{
    public InstructionInstance Instruction { get; set; } = new();
}

/// <summary>
/// An instruction instance: mnemonic + raw operand text as typed in the editor.
/// Operand resolution against the tag database happens at scan/validate time.
/// </summary>
public sealed class InstructionInstance
{
    public string Mnemonic { get; set; } = "";

    /// <summary>Raw operand strings, in order (e.g. ["Motor1", "Motor2"] for OTU? no — per instruction spec).</summary>
    public List<string> Operands { get; } = new();

    /// <summary>Optional per-instance note shown in the editor (Studio's instruction "comment").</summary>
    public string? Note { get; set; }

    public InstructionInstance Clone()
    {
        var i = new InstructionInstance { Mnemonic = Mnemonic, Note = Note };
        foreach (var o in Operands) i.Operands.Add(o);
        return i;
    }

    public override string ToString() =>
        Operands.Count == 0 ? Mnemonic : $"{Mnemonic}({string.Join(", ", Operands)})";
}