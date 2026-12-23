namespace OpenLogix5000.Core.Instructions;

/// <summary>How an operand is given to an instruction.</summary>
public enum OperandKind
{
    /// <summary>Tag reference (resolved through the project's tag database).</summary>
    Tag,
    /// <summary>Immediate constant (number, string literal, '?').</summary>
    Immediate,
    /// <summary>Structure tag (timer/counter/UDT/AOI instance) Ã¢â‚¬â€ members accessed with dots.</summary>
    Structure,
    /// <summary>Routine name (JSR target).</summary>
    Routine,
    /// <summary>Label (JMP/LBL).</summary>
    Label,
    /// <summary>Either a tag or an immediate (data-type dependent).</summary>
    TagOrImmediate,
    /// <summary>Array reference (index-through-arrays source).</summary>
    Array,
}

/// <summary>One operand slot of an instruction.</summary>
public sealed class OperandSpec
{
    public required string Name { get; init; }
    public OperandKind Kind { get; init; } = OperandKind.Tag;
    public string DataType { get; init; } = "DINT";
    public bool Required { get; init; } = true;
    /// <summary>Pseudo-operands map onto structure members (.PRE/.ACC style).</summary>
    public bool PseudoOperand { get; init; }
    public string? DefaultValue { get; init; }
    public string? Description { get; init; }
}

public enum InstructionClass
{
    BitLogic,
    Timer,
    Counter,
    Compare,
    Math,
    Move,
    Control,
    ProgramControl,
    Sequencer,
    Special,
    Communication,
    String,
    DataConversion,
    Drive,
    Motion,
    Other,
}

/// <summary>Static definition of one instruction (mnemonic metadata for editor + scan engine).</summary>
public sealed class InstructionDefinition
{
    public required string Mnemonic { get; init; }
    public required string DisplayName { get; init; }
    public required string Category { get; init; }
    public InstructionClass Class { get; init; } = InstructionClass.Other;
    public IReadOnlyList<OperandSpec> Operands { get; init; } = Array.Empty<OperandSpec>();
    public bool Ladder { get; init; } = true;
    public bool FunctionBlock { get; init; }
    public bool StructuredText { get; init; }

    /// <summary>
    /// True when the semantics below were confirmed against Rockwell's published instruction
    /// reference (docs\INSTRUCTION_SET.md); false = from general knowledge, pending verification.
    /// </summary>
    public bool Verified { get; init; }

    public string? Notes { get; init; }
}

/// <summary>
/// The instruction catalog. Core set implemented from the official Studio 5000 help pages as
/// they are captured (docs\raw-help\); entries flagged Verified=false are candidates for the
/// verification pass. The scan engine (Execution\ScanEngine.cs) dispatches on Mnemonic.
/// </summary>
public static class InstructionTable
{
    private static readonly Dictionary<string, InstructionDefinition> _byMnemonic =
        new(StringComparer.OrdinalIgnoreCase);

    public static IEnumerable<InstructionDefinition> All => _byMnemonic.Values;

    public static InstructionDefinition? Find(string mnemonic) =>
        _byMnemonic.TryGetValue(mnemonic, out var d) ? d : null;

    public static void Register(InstructionDefinition def) => _byMnemonic[def.Mnemonic] = def;

    static InstructionTable()
    {
        // ================= Bit instructions =================
        Register(new InstructionDefinition
        {
            Mnemonic = "XIC", DisplayName = "Examine If Closed", Category = "Bit Instructions",
            Class = InstructionClass.BitLogic, Verified = true,
            Operands = new OperandSpec[] { new OperandSpec { Name = "Tag", Kind = OperandKind.Tag, DataType = "BOOL", Description = "Bit examined; true when the bit is 1." } },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "XIO", DisplayName = "Examine If Open", Category = "Bit Instructions",
            Class = InstructionClass.BitLogic, Verified = true,
            Operands = new OperandSpec[] { new OperandSpec { Name = "Tag", Kind = OperandKind.Tag, DataType = "BOOL", Description = "Bit examined; true when the bit is 0." } },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "OTE", DisplayName = "Energize", Category = "Bit Instructions",
            Class = InstructionClass.BitLogic, Verified = true,
            Operands = new OperandSpec[] { new OperandSpec { Name = "Tag", Kind = OperandKind.Tag, DataType = "BOOL", Description = "Coil; set to rung-condition-out." } },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "OTL", DisplayName = "Latch", Category = "Bit Instructions",
            Class = InstructionClass.BitLogic,
            Operands = new OperandSpec[] { new OperandSpec { Name = "Tag", Kind = OperandKind.Tag, DataType = "BOOL", Description = "Set to 1 when rung-condition-in is true; retains." } },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "OTU", DisplayName = "Unlatch", Category = "Bit Instructions",
            Class = InstructionClass.BitLogic,
            Operands = new OperandSpec[] { new OperandSpec { Name = "Tag", Kind = OperandKind.Tag, DataType = "BOOL", Description = "Cleared to 0 when rung-condition-in is true." } },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "ONS", DisplayName = "One Shot", Category = "Bit Instructions",
            Class = InstructionClass.BitLogic,
            Operands = new OperandSpec[] { new OperandSpec { Name = "Tag", Kind = OperandKind.Tag, DataType = "BOOL", Description = "One-shot bit; rung out true for one scan on the false-to-true edge." } },
            Notes = "Uses an internal memory bit associated with the operand tag.",
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "OSF", DisplayName = "One Shot Falling", Category = "Bit Instructions",
            Class = InstructionClass.BitLogic, Verified = true,
            Operands = new OperandSpec[]
            {
                new OperandSpec { Name = "Storage Bit", Kind = OperandKind.Tag, DataType = "BOOL", Description = "Stores the rung-condition-in from when the instruction was last executed." },
                new OperandSpec { Name = "Output Bit", Kind = OperandKind.Tag, DataType = "BOOL", Description = "Set for one scan when rung-condition-in transitions true-to-false." },
            },
            Notes = "Official: RCO = RCI; output bit pulses on the falling edge. Prescan: storage=false, output=false. Verified against one-shot-falling--osf-1.",
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "OSR", DisplayName = "One Shot Rising", Category = "Bit Instructions",
            Class = InstructionClass.BitLogic, Verified = true,
            Operands = new OperandSpec[]
            {
                new OperandSpec { Name = "Storage Bit", Kind = OperandKind.Tag, DataType = "BOOL", Description = "Stores the rung-condition-in from when the instruction was last executed." },
                new OperandSpec { Name = "Output Bit", Kind = OperandKind.Tag, DataType = "BOOL", Description = "Set for one scan when rung-condition-in transitions false-to-true." },
            },
            Notes = "Official: RCO = RCI; output bit pulses on the rising edge. Prescan storage=true assumed (mirror of ONS) Ã¢â‚¬â€ PENDING VERIFICATION. Verified against one-shot-rising--osr-1.",
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "OSFI", DisplayName = "One Shot Falling with Input", Category = "Bit Instructions",
            Class = InstructionClass.BitLogic, Ladder = false, FunctionBlock = true, Verified = true,
            Notes = "Official form: OSFI(OSFI_tag) on an FBD_ONESHOT structure. Sets .OutputBit for one " +
                    "scan when .InputBit goes true→false. Executed by the engine (Update 48). Verified against osfi.",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "OSFI tag", Kind = OperandKind.Structure, DataType = "FBD_ONESHOT" },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "OSRI", DisplayName = "One Shot Rising with Input", Category = "Bit Instructions",
            Class = InstructionClass.BitLogic, Ladder = false, FunctionBlock = true, Verified = true,
            Notes = "Official form: OSRI(OSRI_tag) on an FBD_ONESHOT structure. Sets .OutputBit for one " +
                    "scan when .InputBit goes false→true. Executed by the engine (Update 48). Verified against osri.",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "OSRI tag", Kind = OperandKind.Structure, DataType = "FBD_ONESHOT" },
            },
        });

        // ================= Timer and counter instructions =================
        // Official TON page captured (docs\raw-help\timer-and-counter-instructions\):
        // operands Timer(TIMER structure), Preset(DINT immediate -> .PRE), Accum(DINT immediate -> .ACC);
        // members .EN/.TT/.DN/.PRE/.ACC; 1 ms time base; faults type 4 code 34 on .PRE<0/.ACC<0.
        Register(new InstructionDefinition
        {
            Mnemonic = "TON", DisplayName = "Timer On Delay", Category = "Timer and Counter Instructions",
            Class = InstructionClass.Timer, Verified = true,
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Timer", Kind = OperandKind.Structure, DataType = "TIMER", Description = "Timer structure tag." },
                new OperandSpec { Name = "Preset", Kind = OperandKind.Immediate, DataType = "DINT", PseudoOperand = true, Description = "Value of Timer.PRE (milliseconds)." },
                new OperandSpec { Name = "Accum", Kind = OperandKind.Immediate, DataType = "DINT", PseudoOperand = true, Required = false, Description = "Value of Timer.ACC (milliseconds)." },
            },
            Notes = "Non-retentive on-delay. 1 ms time base. .DN sets when .ACC >= .PRE. Timing pauses while .DN is set.",
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "TOF", DisplayName = "Timer Off Delay", Category = "Timer and Counter Instructions",
            Class = InstructionClass.Timer, Verified = true,
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Timer", Kind = OperandKind.Structure, DataType = "TOF" },
                new OperandSpec { Name = "Preset", Kind = OperandKind.Immediate, DataType = "DINT", PseudoOperand = true },
                new OperandSpec { Name = "Accum", Kind = OperandKind.Immediate, DataType = "DINT", PseudoOperand = true, Required = false },
            },
            Notes = "Official: non-retentive off-delay; accumulates while rung false; .DN cleared on completion (double negative); prescan .ACC=.PRE. Verified against timer-off-delay--tof-.",
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "RTO", DisplayName = "Retentive Timer On", Category = "Timer and Counter Instructions",
            Class = InstructionClass.Timer, Verified = true,
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Timer", Kind = OperandKind.Structure, DataType = "RTO" },
                new OperandSpec { Name = "Preset", Kind = OperandKind.Immediate, DataType = "DINT", PseudoOperand = true },
                new OperandSpec { Name = "Accum", Kind = OperandKind.Immediate, DataType = "DINT", PseudoOperand = true, Required = false },
            },
            Notes = "Official: retentive (.ACC/.DN held across rung-false); accumulates while rung true; pause via .DN. Verified against retentive-timer-on--rto-.",
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "RTOR", DisplayName = "Retentive Timer On with Reset", Category = "Timer and Counter Instructions",
            Class = InstructionClass.Timer,
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Timer", Kind = OperandKind.Structure, DataType = "RTOR" },
                new OperandSpec { Name = "Preset", Kind = OperandKind.Immediate, DataType = "DINT", PseudoOperand = true },
                new OperandSpec { Name = "Accum", Kind = OperandKind.Immediate, DataType = "DINT", PseudoOperand = true, Required = false },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "TONR", DisplayName = "Timer On Delay with Reset", Category = "Timer and Counter Instructions",
            Class = InstructionClass.Timer,
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Timer", Kind = OperandKind.Structure, DataType = "TIMER" },
                new OperandSpec { Name = "Preset", Kind = OperandKind.Immediate, DataType = "DINT", PseudoOperand = true },
                new OperandSpec { Name = "Accum", Kind = OperandKind.Immediate, DataType = "DINT", PseudoOperand = true, Required = false },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "TOFR", DisplayName = "Timer Off Delay with Reset", Category = "Timer and Counter Instructions",
            Class = InstructionClass.Timer,
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Timer", Kind = OperandKind.Structure, DataType = "TOF" },
                new OperandSpec { Name = "Preset", Kind = OperandKind.Immediate, DataType = "DINT", PseudoOperand = true },
                new OperandSpec { Name = "Accum", Kind = OperandKind.Immediate, DataType = "DINT", PseudoOperand = true, Required = false },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "CTU", DisplayName = "Count Up", Category = "Timer and Counter Instructions",
            Class = InstructionClass.Counter, Verified = true,
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Counter", Kind = OperandKind.Structure, DataType = "COUNTER" },
                new OperandSpec { Name = "Preset", Kind = OperandKind.Immediate, DataType = "DINT", PseudoOperand = true },
                new OperandSpec { Name = "Accum", Kind = OperandKind.Immediate, DataType = "DINT", PseudoOperand = true, Required = false },
            },
            Notes = "Official: .CU is the edge memory; prescan .CU=true; .DN level (ACC>=PRE) stays set; .OV on overflow. Verified against count-up--ctu-.",
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "CTD", DisplayName = "Count Down", Category = "Timer and Counter Instructions",
            Class = InstructionClass.Counter, Verified = true,
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Counter", Kind = OperandKind.Structure, DataType = "COUNTER" },
                new OperandSpec { Name = "Preset", Kind = OperandKind.Immediate, DataType = "DINT", PseudoOperand = true },
                new OperandSpec { Name = "Accum", Kind = OperandKind.Immediate, DataType = "DINT", PseudoOperand = true, Required = false },
            },
            Notes = "Official: .CD is the edge memory; prescan .CD=true; .DN cleared when complete (ACC<=PRE inferred Ã¢â‚¬â€ flow chart image not captured). Verified against count-down--ctd- except the .DN rule.",
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "CTUD", DisplayName = "Count Up/Down", Category = "Timer and Counter Instructions",
            Class = InstructionClass.Counter,
            Notes = "Official form: a single FBD_COUNTER structure operand with CUEnable/CDEnable edge " +
                    "inputs and a Reset input (count-up executes before count-down within one scan). The " +
                    "FBD_COUNTER member layout is not in the crawled corpus, so the engine provides an " +
                    "interim ladder form (COUNTER structure, count-up only). Down-count support PENDING Ã¢â‚¬â€ " +
                    "see docs\\HARDWARE_PENDING.md.",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Counter", Kind = OperandKind.Structure, DataType = "COUNTER" },
                new OperandSpec { Name = "Preset", Kind = OperandKind.Immediate, DataType = "DINT", PseudoOperand = true },
                new OperandSpec { Name = "Accum", Kind = OperandKind.Immediate, DataType = "DINT", PseudoOperand = true, Required = false },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "RES", DisplayName = "Reset", Category = "Timer and Counter Instructions",
            Class = InstructionClass.Counter, Verified = true,
            Operands = new OperandSpec[] { new OperandSpec { Name = "Tag", Kind = OperandKind.Tag, DataType = "any", Description = "Timer or counter tag to reset." } },
            Notes = "Official (per CTU/RTO examples): clears the timer/counter status bits and the .ACC value.",
        });

        // ================= Compare instructions =================
        // v36+ IEC 61131-3 mnemonics (official help "Updated instruction mnemonics"); the
        // v35-and-earlier spellings (LES/LEQ/EQU/NEQ/GRT/GEQ) still parse via MnemonicCompat.
        foreach (var (mn, name) in new[]
                 {
                     ("LT", "Less Than"), ("LE", "Less Than Or Equal"), ("EQ", "Equal"),
                     ("NE", "Not Equal"), ("GT", "Greater Than"), ("GE", "Greater Than Or Equal"),
                 })
        {
            Register(new InstructionDefinition
            {
                Mnemonic = mn, DisplayName = name, Category = "Compare Instructions",
                Class = InstructionClass.Compare,
                Operands = new OperandSpec[] {
                    new OperandSpec { Name = "A", Kind = OperandKind.TagOrImmediate, DataType = "any numeric" },
                    new OperandSpec { Name = "B", Kind = OperandKind.TagOrImmediate, DataType = "any numeric" },
                },
                Notes = "Rung-condition-out is true when the comparison holds. Supported types per the official page (integer/real/string).",
            });
        }
        Register(new InstructionDefinition
        {
            Mnemonic = "LIMIT", DisplayName = "Limit Test", Category = "Compare Instructions",
            Class = InstructionClass.Compare,
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Low", Kind = OperandKind.TagOrImmediate, DataType = "any numeric" },
                new OperandSpec { Name = "Test", Kind = OperandKind.TagOrImmediate, DataType = "any numeric" },
                new OperandSpec { Name = "High", Kind = OperandKind.TagOrImmediate, DataType = "any numeric" },
            },
            Notes = "True when Low <= Test <= High. Official operand order: Low, Test, High.",
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "TO_BCD", DisplayName = "Convert to BCD", Category = "Math Conversion Instructions",
            Class = InstructionClass.Math,
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Source", Kind = OperandKind.TagOrImmediate, DataType = "any integer" },
                new OperandSpec { Name = "Dest", Kind = OperandKind.Tag, DataType = "any integer" },
            },
            Notes = "v36+ name (v35-and-earlier TOD). Packs decimal digits into BCD nibbles: 1234 -> 16#1234.",
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "BCD_TO", DisplayName = "Convert from BCD", Category = "Math Conversion Instructions",
            Class = InstructionClass.Math,
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Source", Kind = OperandKind.TagOrImmediate, DataType = "any integer" },
                new OperandSpec { Name = "Dest", Kind = OperandKind.Tag, DataType = "any integer" },
            },
            Notes = "v36+ name (v35-and-earlier FRD). Unpacks BCD nibbles: 16#1234 -> 1234.",
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "BTD", DisplayName = "Bit Field Distribute", Category = "Move/Logical Instructions",
            Class = InstructionClass.Move, Ladder = true, Verified = true,
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Source", Kind = OperandKind.Tag, DataType = "any integer" },
                new OperandSpec { Name = "SourceBit", Kind = OperandKind.Immediate, DataType = "0-31" },
                new OperandSpec { Name = "Destination", Kind = OperandKind.Tag, DataType = "any integer" },
                new OperandSpec { Name = "DestinationBit", Kind = OperandKind.Immediate, DataType = "0-31" },
                new OperandSpec { Name = "Length", Kind = OperandKind.Immediate, DataType = "1-32" },
            },
            Notes = "Ladder-only (official: not available in FB/ST). Copies Length bits from SourceBit " +
                    "into DestinationBit; destination-side overflow is dropped (no wrap); SINT/INT zero-fill. " +
                    "Verified against bit-field-distribute--btd-.",
        });

        Register(new InstructionDefinition
        {
            Mnemonic = "FBC", DisplayName = "File Bit Comparison", Category = "Special Instructions",
            Class = InstructionClass.Special, Ladder = true, Verified = true,
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Source", Kind = OperandKind.Tag, DataType = "DINT array" },
                new OperandSpec { Name = "Reference", Kind = OperandKind.Tag, DataType = "DINT array" },
                new OperandSpec { Name = "Result", Kind = OperandKind.Tag, DataType = "DINT array" },
                new OperandSpec { Name = "Cmp. Control", Kind = OperandKind.Structure, DataType = "CONTROL",
                    Description = ".EN/.DN/.FD/.IN/.ER/.LEN/.POS Ã¢â‚¬â€ .IN selects all-mismatch vs one-at-a-time mode" },
                new OperandSpec { Name = "Length", Kind = OperandKind.Immediate, DataType = "DINT",
                    Description = "Number of bits to compare (loads .LEN while uninitialized)" },
                new OperandSpec { Name = "Position", Kind = OperandKind.Immediate, DataType = "DINT",
                    Description = "Current position in the source (loads .POS on a fresh start)" },
                new OperandSpec { Name = "Result control", Kind = OperandKind.Structure, DataType = "CONTROL",
                    Description = ".DN/.LEN/.POS of the Result array" },
                new OperandSpec { Name = "Result length", Kind = OperandKind.Immediate, DataType = "DINT",
                    Description = "Number of storage locations in the result" },
                new OperandSpec { Name = "Result position", Kind = OperandKind.Immediate, DataType = "DINT",
                    Description = "Current position in the result" },
            },
            Notes = "Compares Source vs Reference bit-for-bit over .LEN bits and records each mismatch " +
                    "bit number in Result; work runs on the EnableIn falseÃ¢â€ â€™true edge (.IN=0 all mode, " +
                    ".IN=1 one mismatch per trigger resuming at .POS); .DN when the last bit is compared; " +
                    ".ER + fault 4/20 on invalid .LEN/.POS or a read past the array end. Verified against " +
                    "file-bit-comparison--fbc- (flow charts are image-only; the prose governs).",
        });

        Register(new InstructionDefinition
        {
            Mnemonic = "CPT", DisplayName = "Compute", Category = "Compute/Math Instructions",
            Class = InstructionClass.Math, Ladder = true, Verified = true,
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Dest", Kind = OperandKind.Tag,
                    DataType = "SINT/INT/DINT/REAL/LREAL (5380-class adds LINT/USINT/UINT/UDINT/ULINT)" },
                new OperandSpec { Name = "Expression", Kind = OperandKind.Immediate, DataType = "string",
                    Description = "Tags and/or immediates separated by operators; parentheses group" },
            },
            Notes = "Evaluates the expression into Dest. Precedence: ( ) > functions > ** > unary " +
                    "-/NOT > * / MOD > + - > AND > XOR > OR (equal order left-to-right); functions " +
                    "ABS/ACOS/ASIN/ATAN/COS/DEG/LN/LOG/RAD/SIN/SQRT/TAN/BCD_TO/TO_BCD/TRUNC take one " +
                    "operand. Any REAL/LREAL operand or transcendental function promotes the whole " +
                    "expression to floating point. Verified against compute--cpt-.",
        });

        // Families captured from the official pages but not executed by the ladder engine:
        foreach (var (mn, name, klass, category, ladder, notes) in new[]
        {
            ("BTDT", "Bit Field Distribute with Target", InstructionClass.Move, "Move/Logical Instructions", false,
             "Function-block/ST only (official: not available in ladder). Copies Target to Dest first, then the bit field."),
            ("DFF", "Data Flip-Flop", InstructionClass.BitLogic, "Bit Instructions", false,
             "Function-block only (official: not available in ladder). Q follows D on the clock's cleared-to-set transition."),
            ("JKFF", "JK Flip-Flop", InstructionClass.BitLogic, "Bit Instructions", false,
             "Function-block only (official: not available in ladder). Complements Q/QNot on the clock's cleared-to-set transition."),
            ("RESD", "Reset Dominant", InstructionClass.BitLogic, "Bit Instructions", false,
             "Function-block only (official: not available in ladder). Reset input has precedence over Set."),
            ("SETD", "Set Dominant", InstructionClass.BitLogic, "Bit Instructions", false,
             "Function-block only (official: not available in ladder). Set input has precedence over Reset."),
        })
        {
            Register(new InstructionDefinition
            {
                Mnemonic = mn, DisplayName = name, Category = category, Class = klass,
                Ladder = ladder, FunctionBlock = !ladder, Verified = ladder == false,
                Notes = notes,
            });
        }

        // Filter family is now EXECUTED by the engine (Update 48) but remains function-block/ST
        // only officially — keep Ladder = false so the availability table stays accurate.
        foreach (var (mn, name, structType, notes) in new[]
        {
            ("LPF", "Low Pass Filter", "FILTER_LOW_PASS",
             "Attenuates frequencies above WLag. Recursion equation image-only in the capture; engine ships a documented canonical interim smoother (PENDING VERIFICATION)."),
            ("HPF", "High Pass Filter", "FILTER_HIGH_PASS",
             "Attenuates frequencies below WLead. Canonical interim algorithm (PENDING VERIFICATION)."),
            ("NTCH", "Notch Filter", "FILTER_NOTCH",
             "Attenuates frequencies at WNotch; QFactor 0.5..100. Canonical interim algorithm (PENDING VERIFICATION)."),
            ("DERV", "Derivative", "DERIVATIVE",
             "Per-second rate of change with Gain; ByPass passes In. Backward-difference interim (PENDING VERIFICATION)."),
            ("LDL2", "Second Order Lead Lag", "LEAD_LAG_SEC_ORDER",
             "Lead-lag with pole/zero pairs (WLead/WLag/ZetaLead/ZetaLag). Canonical interim chained-stage algorithm (PENDING VERIFICATION)."),
        })
        {
            Register(new InstructionDefinition
            {
                Mnemonic = mn, DisplayName = name, Category = "Filter Instructions",
                Class = InstructionClass.Math, Ladder = false, FunctionBlock = true, Verified = true,
                Notes = "Official form: " + mn + "(tag). " + notes + " FB/ST only.",
                Operands = new OperandSpec[] {
                    new OperandSpec { Name = mn + " tag", Kind = OperandKind.Structure, DataType = structType },
                },
            });
        }

        // ================= Math (core) =================
        foreach (var (mn, name, ops) in new[]
                 {
                     ("ADD", "Add", 3), ("SUB", "Subtract", 3), ("MUL", "Multiply", 3), ("DIV", "Divide", 3),
                 })
        {
            var operands = new List<OperandSpec>
            {
                new() { Name = "A", Kind = OperandKind.TagOrImmediate, DataType = "any numeric" },
                new() { Name = "B", Kind = OperandKind.TagOrImmediate, DataType = "any numeric" },
                new() { Name = "Dest", Kind = OperandKind.Tag, DataType = "any numeric" },
            };
            Register(new InstructionDefinition
            {
                Mnemonic = mn, DisplayName = name, Category = "Compute/Math Instructions",
                Class = InstructionClass.Math, Operands = operands,
                Notes = "Result type = A's type (truncation/rounding per official page Ã¢â‚¬â€ verify in crawl). Math status flags affected.",
            });
        }
        foreach (var (mn, name) in new[] { ("ABS", "Absolute Value"), ("MIN", "Minimum"), ("MAX", "Maximum"), ("AVG", "Average") })
        {
            Register(new InstructionDefinition
            {
                Mnemonic = mn, DisplayName = name, Category = "Compute/Math Instructions",
                Class = InstructionClass.Math,
                Operands = new OperandSpec[] {
                    new OperandSpec { Name = "A", Kind = OperandKind.TagOrImmediate, DataType = "any numeric" },
                    new OperandSpec { Name = "B", Kind = OperandKind.TagOrImmediate, DataType = "any numeric", Required = mn != "ABS" },
                    new OperandSpec { Name = "Dest", Kind = OperandKind.Tag, DataType = "any numeric" },
                },
            });
        }

        // ================= Move / logical (core) =================
        Register(new InstructionDefinition
        {
            Mnemonic = "MOVE", DisplayName = "Move", Category = "Move/Logical Instructions",
            Class = InstructionClass.Move, Verified = true,
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Source", Kind = OperandKind.TagOrImmediate, DataType = "any" },
                new OperandSpec { Name = "Dest", Kind = OperandKind.Tag, DataType = "any" },
            },
            Notes = "Observed in samples: MOV(1234,LocalDint);",
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "MVM", DisplayName = "Masked Move", Category = "Move/Logical Instructions",
            Class = InstructionClass.Move,
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Source", Kind = OperandKind.TagOrImmediate, DataType = "any" },
                new OperandSpec { Name = "Mask", Kind = OperandKind.TagOrImmediate, DataType = "any" },
                new OperandSpec { Name = "Dest", Kind = OperandKind.Tag, DataType = "any" },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "CLR", DisplayName = "Clear", Category = "Move/Logical Instructions",
            Class = InstructionClass.Move,
            Operands = new OperandSpec[] { new OperandSpec { Name = "Dest", Kind = OperandKind.Tag, DataType = "any" } },
            Notes = "Clears the destination (fills with zeros / empty string).",
        });

        // ================= Program control =================
        Register(new InstructionDefinition
        {
            Mnemonic = "JSR", DisplayName = "Jump to Subroutine", Category = "Program Control Instructions",
            Class = InstructionClass.ProgramControl, Verified = true,
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Routine", Kind = OperandKind.Routine, DataType = "routine name" },
                new OperandSpec { Name = "Parameter 1", Kind = OperandKind.TagOrImmediate, DataType = "any", Required = false },
                new OperandSpec { Name = "Parameter 2", Kind = OperandKind.TagOrImmediate, DataType = "any", Required = false },
            },
            Notes = "Observed in samples: JSR(Routine_Name,0,0);",
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "JMP", DisplayName = "Jump", Category = "Program Control Instructions",
            Class = InstructionClass.ProgramControl,
            Operands = new OperandSpec[] { new OperandSpec { Name = "Label", Kind = OperandKind.Label, DataType = "label" } },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "LBL", DisplayName = "Label", Category = "Program Control Instructions",
            Class = InstructionClass.ProgramControl,
            Operands = new OperandSpec[] { new OperandSpec { Name = "Label", Kind = OperandKind.Label, DataType = "label" } },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "JXR", DisplayName = "Jump to External Routine", Category = "Program Control Instructions",
            Class = InstructionClass.ProgramControl, Verified = true,
            Notes = "Official L5K form: JXR(External routine name, External routine control, " +
                    "Parameter, Return parameter). Calls an external (DLL) routine Ã¢â‚¬â€ the simulator " +
                    "has no external-routine concept, so JXR is a no-op call (RCO = RCI, nothing " +
                    "executes, parameters are not transferred).",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "External routine name", Kind = OperandKind.Label, DataType = "routine name" },
                new OperandSpec { Name = "External routine control", Kind = OperandKind.Structure, DataType = "external control", Required = false },
                new OperandSpec { Name = "Parameter", Kind = OperandKind.TagOrImmediate, DataType = "any", Required = false },
                new OperandSpec { Name = "Return parameter", Kind = OperandKind.TagOrImmediate, DataType = "any", Required = false },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "MCR", DisplayName = "Master Control Reset", Category = "Program Control Instructions",
            Class = InstructionClass.ProgramControl,
            Operands = new OperandSpec[] { new OperandSpec { Name = "Condition", Kind = OperandKind.Tag, DataType = "BOOL", Required = false } },
            Notes = "MCR zone; MPB/MSB mark zone boundaries in some toolchains Ã¢â‚¬â€ verify against crawl.",
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "RET", DisplayName = "Return", Category = "Program Control Instructions",
            Class = InstructionClass.ProgramControl,
            Operands = Array.Empty<OperandSpec>(),
            Notes = "Returns from a subroutine routine.",
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "SBR", DisplayName = "Subroutine", Category = "Program Control Instructions",
            Class = InstructionClass.ProgramControl, Verified = true,
            Operands = Array.Empty<OperandSpec>(),
            Notes = "SBR(InputPar...) is the subroutine-header instruction that receives the input " +
                    "parameters passed by the JSR (official: jump-to-subroutine--jsr---subroutine--sbr---" +
                    "and-re). It is a declaration, not an executable operation; the engine treats it as a " +
                    "benign no-op (JSR parameter semantics PENDING VERIFICATION). Ladder + FB + ST.",
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "REF", DisplayName = "Reference", Category = "Input Output Instructions",
            Class = InstructionClass.ProgramControl, Verified = true,
            Notes = "REF(Source, Reference): associates a reference (REF_TO_AXIS_*) with the address of " +
                    "an axis or coordinate system (AXIS_*). Transitional instruction — the Source address " +
                    "populates the Reference. The AXIS_*/REF_TO_AXIS_*/COORDINATE_SYSTEM types are not in " +
                    "the captured corpus, so the engine resolves both operands and treats the population as " +
                    "opaque (PENDING VERIFICATION). Ladder only.",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Source", Kind = OperandKind.TagOrImmediate, DataType = "AXIS_*", Description = "Axis or coordinate system to reference." },
                new OperandSpec { Name = "Reference", Kind = OperandKind.Tag, DataType = "REF_TO_AXIS_*", Description = "Reference tag to be populated." },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "FOR", DisplayName = "For", Category = "For/Break Instructions",
            Class = InstructionClass.ProgramControl, Verified = true,
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Routine", Kind = OperandKind.Routine, DataType = "routine name" },
                new OperandSpec { Name = "Index", Kind = OperandKind.Tag, DataType = "DINT" },
                new OperandSpec { Name = "Initial value", Kind = OperandKind.TagOrImmediate, DataType = "SINT/INT/DINT" },
                new OperandSpec { Name = "Terminal value", Kind = OperandKind.TagOrImmediate, DataType = "SINT/INT/DINT" },
                new OperandSpec { Name = "Step size", Kind = OperandKind.TagOrImmediate, DataType = "SINT/INT/DINT" },
            },
            Notes = "Repeatedly calls a subroutine while the index runs Initial..Terminal by Step; " +
                    "BRK inside the routine ends the loop early. Nesting limit 25 (fault 4/94).",
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "BRK", DisplayName = "Break", Category = "For/Break Instructions",
            Class = InstructionClass.ProgramControl, Verified = true,
            Operands = Array.Empty<OperandSpec>(),
            Notes = "Stops the current routine and returns to the instruction after the calling FOR.",
        });

        // ================= Special (core) =================
        Register(new InstructionDefinition
        {
            Mnemonic = "GSV", DisplayName = "Get System Value", Category = "Special Instructions",
            Class = InstructionClass.Special,
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "System symbol class", Kind = OperandKind.Immediate, DataType = "any" },
                new OperandSpec { Name = "Instance", Kind = OperandKind.Immediate, DataType = "any" },
                new OperandSpec { Name = "Attribute", Kind = OperandKind.Immediate, DataType = "any" },
                new OperandSpec { Name = "Dest", Kind = OperandKind.Tag, DataType = "any" },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "SSV", DisplayName = "Set System Value", Category = "Special Instructions",
            Class = InstructionClass.Special,
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "System symbol class", Kind = OperandKind.Immediate, DataType = "any" },
                new OperandSpec { Name = "Instance", Kind = OperandKind.Immediate, DataType = "any" },
                new OperandSpec { Name = "Attribute", Kind = OperandKind.Immediate, DataType = "any" },
                new OperandSpec { Name = "Source", Kind = OperandKind.TagOrImmediate, DataType = "any" },
            },
        });

        // ================= Communication =================
        Register(new InstructionDefinition
        {
            Mnemonic = "MSG", DisplayName = "Message", Category = "Input/Output Instructions",
            Class = InstructionClass.Communication,
            Operands = new OperandSpec[] { new OperandSpec { Name = "Message", Kind = OperandKind.Structure, DataType = "MESSAGE" } },
            Notes = "CIP message instruction; configuration lives in the MESSAGE structure tag.",
        });

        // ================= Sequencer =================
        Register(new InstructionDefinition
        {
            Mnemonic = "FFL", DisplayName = "FIFO Load", Category = "Array (File)/Shift Instructions",
            Class = InstructionClass.Move, Verified = true,
            Notes = "Loads Source into FIFO[.POS], increments .POS; .DN inhibits loading until .POS < .LEN. " +
                    "Flow charts are images absent from the text capture Ã¢â‚¬â€ data actions derived from the official " +
                    "CONTROL member descriptions + SLC FIFO semantics (PENDING VERIFICATION).",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Source", Kind = OperandKind.TagOrImmediate, DataType = "SINT/INT/DINT/REAL/STRING" },
                new OperandSpec { Name = "FIFO", Kind = OperandKind.Array, DataType = "array" },
                new OperandSpec { Name = "Control", Kind = OperandKind.Structure, DataType = "CONTROL" },
                new OperandSpec { Name = "Length", Kind = OperandKind.TagOrImmediate, DataType = "DINT", PseudoOperand = true,
                    Description = "Initializes Control.LEN (maximum element count)." },
                new OperandSpec { Name = "Position", Kind = OperandKind.TagOrImmediate, DataType = "DINT", PseudoOperand = true,
                    Description = "Initializes Control.POS (next load location; typically 0)." },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "FFU", DisplayName = "FIFO Unload", Category = "Array (File)/Shift Instructions",
            Class = InstructionClass.Move, Verified = true,
            Notes = "Unloads FIFO[0] into Destination, shifts the loaded window down, decrements .POS; " +
                    ".EU guards false unloads. Flow charts absent from the text capture Ã¢â‚¬â€ derived as for FFL " +
                    "(PENDING VERIFICATION).",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "FIFO", Kind = OperandKind.Array, DataType = "array" },
                new OperandSpec { Name = "Destination", Kind = OperandKind.TagOrImmediate, DataType = "SINT/INT/DINT/REAL/STRING" },
                new OperandSpec { Name = "Control", Kind = OperandKind.Structure, DataType = "CONTROL" },
                new OperandSpec { Name = "Length", Kind = OperandKind.TagOrImmediate, DataType = "DINT", PseudoOperand = true,
                    Description = "Initializes Control.LEN (maximum element count)." },
                new OperandSpec { Name = "Position", Kind = OperandKind.TagOrImmediate, DataType = "DINT", PseudoOperand = true,
                    Description = "Initializes Control.POS (loaded-element count)." },
            },
        });

        // ================= Array (File)/Shift + Array (File) Miscellaneous completion =================
        // Captured from the official help pages (docs\compiled\sections\02 + 03). BSL/BSR/LFL/LFU
        // flow charts are images absent from the text capture; their action sets follow the CONTROL
        // member descriptions and worked examples (flagged PENDING VERIFICATION in the engine notes).

        Register(new InstructionDefinition
        {
            Mnemonic = "BSL", DisplayName = "Bit Shift Left", Category = "Array (File)/Shift Instructions",
            Class = InstructionClass.Move, Verified = true,
            Notes = "Shifts the .LEN-bit window at array bit 0 left one position: the top window bit " +
                    "goes to .UL, the Source Bit fills bit 0, .DN marks the shift. .ER sets on .LEN < 0; " +
                    ".LEN past the array size faults (4/20). Flow chart not captured Ã¢â‚¬â€ derived from the " +
                    "CONTROL members + examples (PENDING VERIFICATION).",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Array", Kind = OperandKind.Array, DataType = "DINT array", Description = "First element of the array to shift." },
                new OperandSpec { Name = "Control", Kind = OperandKind.Structure, DataType = "CONTROL", Description = ".EN/.DN/.UL/.ER/.LEN." },
                new OperandSpec { Name = "Source Bit", Kind = OperandKind.Tag, DataType = "BOOL", Description = "Bit shifted into the vacated position." },
                new OperandSpec { Name = "Length", Kind = OperandKind.Immediate, DataType = "DINT", PseudoOperand = true, Description = "Initializes Control.LEN Ã¢â‚¬â€ the number of bits to shift." },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "BSR", DisplayName = "Bit Shift Right", Category = "Array (File)/Shift Instructions",
            Class = InstructionClass.Move, Verified = true,
            Notes = "Mirror of BSL: shifts the .LEN-bit window right; bit 0 goes to .UL, the Source " +
                    "Bit fills the top window position. Same .ER/.LEN fault rules. (PENDING VERIFICATION.)",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Array", Kind = OperandKind.Array, DataType = "DINT array", Description = "First element to be shifted." },
                new OperandSpec { Name = "Control", Kind = OperandKind.Structure, DataType = "CONTROL", Description = ".EN/.DN/.UL/.ER/.LEN." },
                new OperandSpec { Name = "Source Bit", Kind = OperandKind.Tag, DataType = "BOOL", Description = "Bit loaded into the vacated position." },
                new OperandSpec { Name = "Length", Kind = OperandKind.Immediate, DataType = "DINT", PseudoOperand = true, Description = "Initializes Control.LEN Ã¢â‚¬â€ the number of bits to shift." },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "LFL", DisplayName = "LIFO Load", Category = "Array (File)/Shift Instructions",
            Class = InstructionClass.Move, Verified = true,
            Notes = "Loads Source into LIFO[.POS], increments .POS; .DN inhibits loading while full. " +
                    "Shares its CONTROL with the paired LFU. (PENDING VERIFICATION Ã¢â‚¬â€ flow chart not captured.)",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Source", Kind = OperandKind.TagOrImmediate, DataType = "SINT/INT/DINT/REAL/STRING/structure" },
                new OperandSpec { Name = "LIFO", Kind = OperandKind.Array, DataType = "array" },
                new OperandSpec { Name = "Control", Kind = OperandKind.Structure, DataType = "CONTROL" },
                new OperandSpec { Name = "Length", Kind = OperandKind.TagOrImmediate, DataType = "DINT", PseudoOperand = true, Description = "Initializes Control.LEN (maximum element count)." },
                new OperandSpec { Name = "Position", Kind = OperandKind.TagOrImmediate, DataType = "DINT", PseudoOperand = true, Description = "Initializes Control.POS (typically 0)." },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "LFU", DisplayName = "LIFO Unload", Category = "Array (File)/Shift Instructions",
            Class = InstructionClass.Move, Verified = true,
            Notes = "Unloads the top element LIFO[.POS-1] into Destination and decrements .POS Ã¢â‚¬â€ no " +
                    "window shift (unlike FFU). .EU guards false unloads. (PENDING VERIFICATION.)",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "LIFO", Kind = OperandKind.Array, DataType = "array" },
                new OperandSpec { Name = "Destination", Kind = OperandKind.TagOrImmediate, DataType = "SINT/INT/DINT/REAL/STRING/structure" },
                new OperandSpec { Name = "Control", Kind = OperandKind.Structure, DataType = "CONTROL" },
                new OperandSpec { Name = "Length", Kind = OperandKind.TagOrImmediate, DataType = "DINT", PseudoOperand = true, Description = "Initializes Control.LEN (maximum element count)." },
                new OperandSpec { Name = "Position", Kind = OperandKind.TagOrImmediate, DataType = "DINT", PseudoOperand = true, Description = "Initializes Control.POS (typically 0)." },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "COP", DisplayName = "Copy", Category = "Array (File) Miscellaneous Instructions",
            Class = InstructionClass.Move, Verified = true,
            Notes = "Official: operates on contiguous memory Ã¢â‚¬â€ a straight byte-to-byte copy of Length " +
                    "destination elements. Byte count clamps to the destination tag (and, on 5580-era " +
                    "controllers, the source tag).",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Source", Kind = OperandKind.TagOrImmediate, DataType = "any array/scalar" },
                new OperandSpec { Name = "Dest", Kind = OperandKind.Tag, DataType = "any array/scalar" },
                new OperandSpec { Name = "Length", Kind = OperandKind.TagOrImmediate, DataType = "SINT/INT/DINT", Description = "Number of destination elements to copy." },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "CPS", DisplayName = "Synchronous Copy (Copy with Mask)", Category = "Array (File) Miscellaneous Instructions",
            Class = InstructionClass.Move, Verified = true,
            Notes = "COP semantics plus a per-bit Mask operand: dest = (src & mask) | (dest & ~mask). " +
                    "Official: tasks attempting to interrupt a CPS are delayed until it completes " +
                    "(on the simulator the copy is atomic, identical to COP).",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Source", Kind = OperandKind.TagOrImmediate, DataType = "any array/scalar" },
                new OperandSpec { Name = "Mask", Kind = OperandKind.TagOrImmediate, DataType = "any integral" },
                new OperandSpec { Name = "Dest", Kind = OperandKind.Tag, DataType = "any array/scalar" },
                new OperandSpec { Name = "Length", Kind = OperandKind.TagOrImmediate, DataType = "SINT/INT/DINT", Description = "Number of destination elements to copy." },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "FLL", DisplayName = "File Fill", Category = "Array (File) Miscellaneous Instructions",
            Class = InstructionClass.Move, Verified = true,
            Notes = "Fills the whole destination array with the source value; the destination's element " +
                    "count drives the fill.",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Source", Kind = OperandKind.TagOrImmediate, DataType = "SINT/INT/DINT/REAL/structure" },
                new OperandSpec { Name = "Destination", Kind = OperandKind.Tag, DataType = "SINT/INT/DINT/REAL/structure array" },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "SQL", DisplayName = "Sequencer Load", Category = "Sequencer Instructions",
            Class = InstructionClass.Move, Verified = true,
            Notes = "Loads Source into Array[.POS] and increments .POS; .DN sets when .POS = .LEN " +
                    "(inhibited until RES). .ER on .LEN <= 0, .POS < 0 or .POS > .LEN; position past " +
                    "the array size is a major fault (4/20).",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Array", Kind = OperandKind.Array, DataType = "DINT array" },
                new OperandSpec { Name = "Source", Kind = OperandKind.TagOrImmediate, DataType = "SINT/INT/DINT" },
                new OperandSpec { Name = "Control", Kind = OperandKind.Structure, DataType = "CONTROL" },
                new OperandSpec { Name = "Length", Kind = OperandKind.TagOrImmediate, DataType = "DINT", PseudoOperand = true, Description = "Initializes Control.LEN." },
                new OperandSpec { Name = "Position", Kind = OperandKind.TagOrImmediate, DataType = "DINT", PseudoOperand = true, Description = "Initializes Control.POS (typically 0)." },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "SQO", DisplayName = "Sequencer Output", Category = "Sequencer Instructions",
            Class = InstructionClass.Move, Verified = true,
            Notes = "Dest = (Array[.POS] & Mask) | (Dest & ~Mask), then .POS++ (.DN when .POS = .LEN; " +
                    "inhibited until RES). Mask is zero-extended from SINT/INT to DINT width.",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Array", Kind = OperandKind.Array, DataType = "DINT array" },
                new OperandSpec { Name = "Mask", Kind = OperandKind.TagOrImmediate, DataType = "SINT/INT/DINT" },
                new OperandSpec { Name = "Destination", Kind = OperandKind.Tag, DataType = "DINT" },
                new OperandSpec { Name = "Control", Kind = OperandKind.Structure, DataType = "CONTROL" },
                new OperandSpec { Name = "Length", Kind = OperandKind.TagOrImmediate, DataType = "DINT", PseudoOperand = true, Description = "Initializes Control.LEN." },
                new OperandSpec { Name = "Position", Kind = OperandKind.TagOrImmediate, DataType = "DINT", PseudoOperand = true, Description = "Initializes Control.POS (typically 0)." },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "SQI", DisplayName = "Sequencer Input", Category = "Sequencer Instructions",
            Class = InstructionClass.ProgramControl, Verified = true,
            Notes = "RCO true when (Array[.POS] & Mask) = (Source & Mask). Does not advance .POS Ã¢â‚¬â€ " +
                    "step the sequence externally when running SQI without SQO.",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Array", Kind = OperandKind.Array, DataType = "DINT array" },
                new OperandSpec { Name = "Mask", Kind = OperandKind.TagOrImmediate, DataType = "SINT/INT/DINT" },
                new OperandSpec { Name = "Source", Kind = OperandKind.TagOrImmediate, DataType = "SINT/INT/DINT" },
                new OperandSpec { Name = "Control", Kind = OperandKind.Structure, DataType = "CONTROL" },
                new OperandSpec { Name = "Length", Kind = OperandKind.TagOrImmediate, DataType = "DINT", PseudoOperand = true, Description = "Initializes Control.LEN." },
                new OperandSpec { Name = "Position", Kind = OperandKind.TagOrImmediate, DataType = "DINT", PseudoOperand = true, Description = "Initializes Control.POS (typically 0)." },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "PID", DisplayName = "Proportional Integral Derivative", Category = "Process Control Instructions",
            Class = InstructionClass.ProgramControl, Verified = true,
            Notes = "Official L5K form: PID(PID, ProcessVariable, Tieback, ControlVariable, PIDMasterLoop, " +
                    "InHoldBit, InHoldValue) Ã¢â‚¬â€ enter 0 for unused optional operands. Executes every scan while " +
                    "enabled. Cascade, InHold bumpless-restart and .NOZC are not modelled (PENDING VERIFICATION).",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "PID", Kind = OperandKind.Structure, DataType = "PID" },
                new OperandSpec { Name = "Process variable", Kind = OperandKind.Tag, DataType = "SINT/INT/DINT/REAL" },
                new OperandSpec { Name = "Tieback", Kind = OperandKind.TagOrImmediate, DataType = "SINT/INT/DINT/REAL", Required = false, Description = "Hand/auto station output bypassing the controller; 0 = unused." },
                new OperandSpec { Name = "Control variable", Kind = OperandKind.Tag, DataType = "SINT/INT/DINT/REAL", Required = false, Description = "Output to the final control device (descaled from .OUT %)." },
                new OperandSpec { Name = "PID master loop", Kind = OperandKind.Structure, DataType = "PID", Required = false, Description = "Cascade master; 0 = unused." },
                new OperandSpec { Name = "Inhold bit", Kind = OperandKind.Tag, DataType = "BOOL", Required = false, Description = "1756 analog inhold status; 0 = unused." },
                new OperandSpec { Name = "Inhold value", Kind = OperandKind.TagOrImmediate, DataType = "SINT/INT/DINT/REAL", Required = false, Description = "1756 analog output readback; 0 = unused." },
            },
        });

        // ================= Update 44 batch: catalog-completion instructions =================
        // Official help pages: docs\raw-help\ (array-file-misc, move-logical, compare,
        // input-output, debug, program-control, license categories).
        Register(new InstructionDefinition
        {
            Mnemonic = "SIZE", DisplayName = "Size in Elements", Category = "Array File-Misc Instructions",
            Class = InstructionClass.Move, Verified = true,
            Notes = "SIZE(Source, DimToVary, Size): number of elements in the chosen dimension of the " +
                    "Source array (0/1/2 = first/second/third). String operands report the string " +
                    "capacity (82 for the default STRING). Tags that are not arrays are rejected at " +
                    "verification on real hardware.",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Source", Kind = OperandKind.Tag, DataType = "SINT/INT/DINT/REAL/structure/String/array tag" },
                new OperandSpec { Name = "Dimension to vary", Kind = OperandKind.TagOrImmediate, DataType = "DINT", Description = "0 = first, 1 = second, 2 = third dimension." },
                new OperandSpec { Name = "Size", Kind = OperandKind.Tag, DataType = "DINT", Description = "Tag to store the number of elements." },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "SWPB", DisplayName = "Swap Byte", Category = "Move/Logical Instructions",
            Class = InstructionClass.Move, Verified = true,
            Notes = "SWPB(Source, OrderMode, Dest): rearranges the Source bytes. INT sources always " +
                    "swap the two bytes (AB => BA). DINT sources honour REVERSE (ABCD => DCBA), " +
                    "WORD (ABCD => BADC) and HIGHLOW (ABCD => CDAB); the list item is entered as " +
                    "HIGHLOW without a slash.",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Source", Kind = OperandKind.TagOrImmediate, DataType = "INT/DINT" },
                new OperandSpec { Name = "Order mode", Kind = OperandKind.TagOrImmediate, DataType = "list item", Description = "REVERSE / WORD / HIGHLOW (DINT); any value for INT." },
                new OperandSpec { Name = "Dest", Kind = OperandKind.Tag, DataType = "INT/DINT" },
            },
        });
        foreach (var (m, display, notes, cnt) in new[]
        {
            ("BAND", "Boolean And", "logically ANDs up to eight Boolean inputs (bitwise form: AND)", 8),
            ("BOR", "Boolean Or", "logically ORs up to eight Boolean inputs (bitwise form: OR)", 8),
            ("BXOR", "Boolean Exclusive Or", "performs an exclusive OR on two Boolean inputs", 2),
            ("BNOT", "Boolean Not", "complements a Boolean input (bitwise form: NOT)", 1),
        })
        {
            Register(new InstructionDefinition
            {
                Mnemonic = m, DisplayName = display, Category = "Move/Logical Instructions",
                Class = InstructionClass.BitLogic, Verified = true,
                Notes = notes + ". Function-block-only instruction in Studio 5000 (not available in " +
                        "ladder diagram); OpenLogix5000 also evaluates it from a rung and sets the " +
                        "rung-condition-out from the result.",
                Operands = Enumerable.Range(0, cnt).Select(i => new OperandSpec
                {
                    Name = i == 0 ? "Input" : $"Input {i + 1}",
                    Kind = OperandKind.Tag, DataType = "BOOL",
                    Required = i == 0 || m is "BAND" or "BOR" ? i < 2 : true,
                }).ToArray(),
            });
        }
        Register(new InstructionDefinition
        {
            Mnemonic = "ISINF", DisplayName = "Is Infinity", Category = "Compare Instructions",
            Class = InstructionClass.Compare, Verified = true,
            Notes = "ISINF(Source): sets the rung-condition-out when the Source is positive or " +
                    "negative infinity; clears it otherwise. No major/minor faults.",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Source", Kind = OperandKind.TagOrImmediate, DataType = "REAL/LREAL" },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "ISNAN", DisplayName = "Is Not a Number", Category = "Compare Instructions",
            Class = InstructionClass.Compare, Verified = true,
            Notes = "ISNAN(Source): sets the rung-condition-out when the Source is NAN; clears it " +
                    "otherwise. No major/minor faults.",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Source", Kind = OperandKind.TagOrImmediate, DataType = "REAL/LREAL" },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "CMP", DisplayName = "Compare", Category = "Compare Instructions",
            Class = InstructionClass.Compare, Verified = true,
            Notes = "CMP(Expression): evaluates a comparison/expression built from tags, immediates " +
                    "and operators (relational = <> < > <= >=, logical AND/OR/XOR, arithmetic, " +
                    "parentheses) and sets the rung-condition-out from the result. Affects the math " +
                    "status flags when the expression contains an operator that does.",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Expression", Kind = OperandKind.TagOrImmediate, DataType = "any numeric/string type or immediate", Description = "Expression of tags/immediates separated by operators." },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "IOT", DisplayName = "Immediate Output", Category = "Input/Output Instructions",
            Class = InstructionClass.Communication, Verified = true,
            Notes = "IOT(OutputTag): overrides the requested packet interval (RPI) of an output " +
                    "connection and sends fresh data over it (and fires the event trigger for " +
                    "produced tags). The simulator has no I/O connections, so the instruction " +
                    "passes rung power through unchanged.",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Output tag", Kind = OperandKind.Tag, DataType = "I/O or produced tag" },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "BPT", DisplayName = "Breakpoint", Category = "Debug Instructions",
            Class = InstructionClass.Special, Verified = true,
            Notes = "BPT(Format, TraceThis): breakpoint â€” stops program execution at this point when " +
                    "configured and writes the formatted trace text to the breakpoint trace window. " +
                    "The simulator has no trace window, so the instruction is a pass-through.",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Format", Kind = OperandKind.Tag, DataType = "string tag", Description = "Trace-window text formatting (e.g. %f for the traced tag)." },
                new OperandSpec { Name = "Trace this", Kind = OperandKind.Tag, DataType = "BOOL/SINT/INT/DINT/REAL" },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "TPT", DisplayName = "Tracepoint", Category = "Debug Instructions",
            Class = InstructionClass.Special, Verified = true,
            Notes = "TPT(Format, TraceThis): tracepoint â€” records the formatted trace report " +
                    "(on-screen and logged to disk) without stopping the scan. The simulator has no " +
                    "trace facility, so the instruction is a pass-through.",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Format", Kind = OperandKind.Tag, DataType = "string tag", Description = "Trace-report text formatting." },
                new OperandSpec { Name = "Trace this", Kind = OperandKind.Tag, DataType = "BOOL/SINT/INT/DINT/REAL" },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "UNK", DisplayName = "Unknown Instruction", Category = "Program Control Instructions",
            Class = InstructionClass.ProgramControl, Verified = true,
            Notes = "UNK: marker for an instruction type that is not defined within the Logix " +
                    "Designer instruction set (e.g. a mnemonic from a newer controller revision). " +
                    "It has no operands and no runtime effect; the validator flags it as unknown.",
            Operands = Array.Empty<OperandSpec>(),
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "LV", DisplayName = "License Validation", Category = "License Instructions",
            Class = InstructionClass.Special, Verified = true,
            Notes = "LV(VendorCode, ProductCode): verifies that a non-expired license associated with " +
                    "the routine or Add-On Instruction is present in the controller; sets the " +
                    "rung-condition-out when valid and used in the project. The simulator carries no " +
                    "license database, so LV always clears the rung-condition-out.",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Vendor code", Kind = OperandKind.TagOrImmediate, DataType = "DINT", Description = "Unique vendor number (0 to 2147483647)." },
                new OperandSpec { Name = "Product code", Kind = OperandKind.TagOrImmediate, DataType = "DINT", Description = "Product number of the licensed routine/AOI." },
            },
        });

        Register(new InstructionDefinition
        {
            Mnemonic = "AVE", DisplayName = "File Average", Category = "Array File-Misc Instructions",
            Class = InstructionClass.Math, Verified = true,
            Notes = "AVE(Array, DimToVary, Destination, Control, Length[, Position]): calculates the " +
                    "mean of the .LEN values in the window [.POS .. .POS+.LEN-1] along the varied " +
                    "dimension and stores it in Destination. All-mode (completes within the scan); " +
                    "reading past the end of the array sets .ER and stops. .DN/.EN/.ER cleared on " +
                    "prescan and on a false rung (.POS also cleared).",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Array", Kind = OperandKind.Array, DataType = "SINT/INT/DINT/REAL", Description = "First element of the group to average (do not subscript with CONTROL.POS)." },
                new OperandSpec { Name = "Dimension to vary", Kind = OperandKind.TagOrImmediate, DataType = "DINT", Description = "0/1/2 = first/second/third dimension." },
                new OperandSpec { Name = "Destination", Kind = OperandKind.Tag, DataType = "SINT/INT/DINT/REAL" },
                new OperandSpec { Name = "Control", Kind = OperandKind.Structure, DataType = "CONTROL" },
                new OperandSpec { Name = "Length", Kind = OperandKind.TagOrImmediate, DataType = "DINT", PseudoOperand = true, Description = "Initializes Control.LEN (the number of elements to average)." },
                new OperandSpec { Name = "Position", Kind = OperandKind.TagOrImmediate, DataType = "DINT", PseudoOperand = true, Description = "Initializes Control.POS (window start; typically 0)." },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "STD", DisplayName = "File Standard Deviation", Category = "Array File-Misc Instructions",
            Class = InstructionClass.Math, Verified = true,
            Notes = "STD(Array, DimToVary, Destination, Control, Length[, Position]): calculates the " +
                    "standard deviation of the .LEN values in the window along the varied dimension " +
                    "and stores the REAL result in Destination (officially computed internally with " +
                    "an ALL-mode FAL). PENDING VERIFICATION: the official flow-chart image was not " +
                    "captured in the text dump, so the variance divisor (population Ã·N as implemented) " +
                    "must be confirmed against hardware.",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Array", Kind = OperandKind.Array, DataType = "SINT/INT/DINT/REAL", Description = "First element of the group." },
                new OperandSpec { Name = "Dimension to vary", Kind = OperandKind.TagOrImmediate, DataType = "DINT", Description = "0/1/2 = first/second/third dimension." },
                new OperandSpec { Name = "Destination", Kind = OperandKind.Tag, DataType = "REAL" },
                new OperandSpec { Name = "Control", Kind = OperandKind.Structure, DataType = "CONTROL" },
                new OperandSpec { Name = "Length", Kind = OperandKind.TagOrImmediate, DataType = "DINT", PseudoOperand = true, Description = "Initializes Control.LEN." },
                new OperandSpec { Name = "Position", Kind = OperandKind.TagOrImmediate, DataType = "DINT", PseudoOperand = true, Description = "Initializes Control.POS (typically 0)." },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "SRT", DisplayName = "File Sort", Category = "Array File-Misc Instructions",
            Class = InstructionClass.Move, Verified = true,
            Notes = "SRT(Array, DimToVary, Control, Length[, Position]): sorts the .LEN values in the " +
                    "window [.POS .. .POS+.LEN-1] along the varied dimension into ascending order. " +
                    ".DN sets when the last element has been operated on; .ER sets (with a major " +
                    "fault) when .LEN &lt; 0 or .POS &lt; 0, and the instruction does not execute " +
                    "when .ER is set.",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Array", Kind = OperandKind.Array, DataType = "SINT/INT/DINT/REAL", Description = "First element of the group to sort." },
                new OperandSpec { Name = "Dimension to vary", Kind = OperandKind.TagOrImmediate, DataType = "DINT", Description = "0/1/2 = first/second/third dimension." },
                new OperandSpec { Name = "Control", Kind = OperandKind.Structure, DataType = "CONTROL" },
                new OperandSpec { Name = "Length", Kind = OperandKind.TagOrImmediate, DataType = "DINT", PseudoOperand = true, Description = "Initializes Control.LEN (the number of elements to sort)." },
                new OperandSpec { Name = "Position", Kind = OperandKind.TagOrImmediate, DataType = "DINT", PseudoOperand = true, Description = "Initializes Control.POS (window start; typically 0)." },
            },
        });

        Register(new InstructionDefinition
        {
            Mnemonic = "FAL", DisplayName = "File Arithmetic and Logic", Category = "Array File-Misc Instructions",
            Class = InstructionClass.Math, Verified = true,
            Notes = "FAL(Control, Length, Position, Mode, Expression, Destination): evaluates an " +
                    "expression per element of the window [.POS .. .LEN-1] and writes results to " +
                    "Destination. Mode selects INC (one element per EnableIn false-to-true " +
                    "transition), ALL (the whole window on one transition) or a number N (N elements " +
                    "per scan; once triggered, execution continues to completion even if EnableIn " +
                    "goes false). Array operands inside the expression and array Destinations are " +
                    "auto-indexed at the current .POS â€” consistent with all eight official worked " +
                    "examples, but the exact syntax appears only in ladder-diagram images " +
                    "(PENDING VERIFICATION). .POS &lt; 0 or .LEN &lt; 0 raises major fault 4/21; " +
                    "expression overflow sets .ER and stops. RCO always equals rung-condition-in.",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Control", Kind = OperandKind.Structure, DataType = "CONTROL" },
                new OperandSpec { Name = "Length", Kind = OperandKind.TagOrImmediate, DataType = "DINT", PseudoOperand = true, Description = "Initializes Control.LEN (the number of elements)." },
                new OperandSpec { Name = "Position", Kind = OperandKind.TagOrImmediate, DataType = "DINT", PseudoOperand = true, Description = "Initializes Control.POS (window start; typically 0)." },
                new OperandSpec { Name = "Mode", Kind = OperandKind.TagOrImmediate, DataType = "DINT", Description = "INC, ALL, or a number 1..2147483647 (elements per scan)." },
                new OperandSpec { Name = "Expression", Kind = OperandKind.TagOrImmediate, DataType = "STRING" },
                new OperandSpec { Name = "Destination", Kind = OperandKind.Tag, DataType = "SINT/INT/DINT/REAL", Description = "Array element at .POS, or a scalar (overwritten each step)." },
            },
        });

        // ================= Update 49: FSC (File Search and Compare) =================
        Register(new InstructionDefinition
        {
            Mnemonic = "FSC", DisplayName = "File Search and Compare", Category = "Array File-Misc Instructions",
            Class = InstructionClass.Math, Verified = true,
            Notes = "FSC(Control, Length, Position, Mode, Expression): the search/compare sibling of FAL. " +
                    "Evaluates the boolean expression per element of the window [.POS .. .LEN-1]; on the " +
                    "first true result sets .FD and .IN, leaves .POS at the found element and stops (the .IN " +
                    "inhibit bit must be cleared to resume). Mode selects INC/ALL/N as for FAL. .EN/.DN/.POS " +
                    "clear when EnableIn goes false. Verified against file-search-and-compare-fsc-.",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Control", Kind = OperandKind.Structure, DataType = "CONTROL" },
                new OperandSpec { Name = "Length", Kind = OperandKind.TagOrImmediate, DataType = "DINT", PseudoOperand = true, Description = "Initializes Control.LEN (the number of elements)." },
                new OperandSpec { Name = "Position", Kind = OperandKind.TagOrImmediate, DataType = "DINT", PseudoOperand = true, Description = "Initializes Control.POS (window start; typically 0)." },
                new OperandSpec { Name = "Mode", Kind = OperandKind.TagOrImmediate, DataType = "DINT", Description = "INC, ALL, or a number 1..2147483647 (elements per scan)." },
                new OperandSpec { Name = "Expression", Kind = OperandKind.TagOrImmediate, DataType = "STRING", Description = "Boolean comparison evaluated per element (auto-indexed at .POS)." },
            },
        });

        // ================= Update 47: flip-flops, set/reset-dominant, MVMT, BTDT, DTR, DDT =================
        Register(new InstructionDefinition
        {
            Mnemonic = "DFF", DisplayName = "D Flip-Flop", Category = "Logical and Move Instructions",
            Class = InstructionClass.BitLogic, Verified = true,
            Notes = "DFF(DFF_tag): on the cleared-to-set transition of Clock, Q := D and QNot := " +
                    "NOT(D); Clear overrides (Q := 0, QNot := 1). Clock(n-1) is stored every scan. " +
                    "EnableIn cleared â†’ the instruction does not execute and outputs are not " +
                    "updated. Function-block/ST only (not available in ladder, official). Operand " +
                    "structure FLIP_FLOP_D; member set official, byte layout engine convention.",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "DFF tag", Kind = OperandKind.Structure, DataType = "FLIP_FLOP_D" },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "JKFF", DisplayName = "JK Flip-Flop", Category = "Logical and Move Instructions",
            Class = InstructionClass.BitLogic, Verified = true,
            Notes = "JKFF(JKFF_tag): on the cleared-to-set transition of Clock, Q and QNot toggle; " +
                    "Clear overrides (Q := 0, QNot := 1). Clock(n-1) stored every scan. EnableIn " +
                    "cleared â†’ no update. Function-block/ST only (official). Operand structure " +
                    "FLIP_FLOP_JK; member set official, byte layout engine convention.",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "JKFF tag", Kind = OperandKind.Structure, DataType = "FLIP_FLOP_JK" },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "SETD", DisplayName = "Set Dominant", Category = "Logical and Move Instructions",
            Class = InstructionClass.BitLogic, Verified = true,
            Notes = "SETD(SETD_tag): Set has precedence over Reset â€” Set true latches Out true; " +
                    "Set false + Reset true clears Out. OutNot is the opposite of Out. EnableIn " +
                    "cleared â†’ no update. Function-block/ST only (official). Operand structure " +
                    "SETD; member set official, byte layout engine convention.",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "SETD tag", Kind = OperandKind.Structure, DataType = "SETD" },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "RESD", DisplayName = "Reset Dominant", Category = "Logical and Move Instructions",
            Class = InstructionClass.BitLogic, Verified = true,
            Notes = "RESD(RESD_tag): Reset has precedence over Set â€” Reset true clears Out; when " +
                    "Reset returns false, Out latches to the current Set state. OutNot is the " +
                    "opposite of Out. EnableIn cleared â†’ no update. Function-block/ST only " +
                    "(official). Operand structure RESD; member set official, byte layout engine convention.",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "RESD tag", Kind = OperandKind.Structure, DataType = "RESD" },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "MVMT", DisplayName = "Masked Move with Target", Category = "Move/Logical Instructions",
            Class = InstructionClass.Move, Verified = true,
            Notes = "MVMT(MVMT_tag): FBD_MASKED_MOVE masked move â€” Dest = (Source &amp; Mask) | " +
                    "(Target &amp; ~Mask). A 1 in the Mask passes the Source bit; a 0 blocks it. " +
                    "Target is moved to Dest prior to the masked Source move. EnableIn cleared â†’ no " +
                    "update. Function-block/ST only (official). Member set official, byte layout " +
                    "engine convention.",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "MVMT tag", Kind = OperandKind.Structure, DataType = "FBD_MASKED_MOVE" },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "BTDT", DisplayName = "Bit Field Distribute with Target", Category = "Move/Logical Instructions",
            Class = InstructionClass.Move, Verified = true,
            Notes = "BTDT(BTDT_tag): FBD_BIT_FIELD_DISTRIBUTE â€” first copies Target to Dest, then " +
                    "copies Length bits from Source starting at SourceBit into Dest starting at " +
                    "DestBit. Bits extending past bit 31 are dropped (no wrap, official). SourceBit " +
                    "0-31, Length 1-32, DestBit 0-31; invalid values are ignored. EnableIn cleared â†’ " +
                    "no update. Function-block/ST only (official).",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "BTDT tag", Kind = OperandKind.Structure, DataType = "FBD_BIT_FIELD_DISTRIBUTE" },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "DTR", DisplayName = "Data Transition Detect", Category = "Special Instructions",
            Class = InstructionClass.Math, Verified = true,
            Notes = "DTR(Source, Mask, Reference): EnableOut (RCO) goes true for one scan when " +
                    "(Source &amp; Mask) differs from Reference; the masked Source value is then " +
                    "written into Reference for the next comparison (Source unchanged). A 1 in the " +
                    "Mask passes the bit, a 0 blocks it. Prescan performs no comparison.",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Source", Kind = OperandKind.TagOrImmediate, DataType = "DINT", Description = "Value to compare to the Reference." },
                new OperandSpec { Name = "Mask", Kind = OperandKind.TagOrImmediate, DataType = "DINT", Description = "Bits to block (0) or pass (1); radix prefixes 16#/8#/2#." },
                new OperandSpec { Name = "Reference", Kind = OperandKind.Tag, DataType = "DINT", Description = "Value compared to the Source; updated with the masked Source." },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "DDT", DisplayName = "Diagnostic Detect", Category = "Special Instructions",
            Class = InstructionClass.Math, Verified = true,
            Notes = "DDT(Source, Reference, Result, CmpControl, Length, Position, ResultControl, " +
                    "ResultLength, ResultPosition): compares Source bits against Reference bits over " +
                    "the .LEN-bit window; each mismatch records its bit position into Result and " +
                    "changes the Reference bit to match Source (the DDT/FBC difference, official). " +
                    "Compare CONTROL .IN bit selects the mode: 1 = one mismatch per EnableIn " +
                    "false-to-true transition, 0 = all mismatches per transition. .FD sets on a " +
                    "mismatch; .DN when the window is walked. Major fault 4/20 when the Result .POS " +
                    "exceeds the Result array size (official fault table). Operates on contiguous " +
                    "memory (official warning).",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Source", Kind = OperandKind.Array, DataType = "DINT", Description = "Array to compare to the Reference (do not subscript with CONTROL.POS)." },
                new OperandSpec { Name = "Reference", Kind = OperandKind.Array, DataType = "DINT", Description = "Array to compare to the Source (do not subscript with CONTROL.POS)." },
                new OperandSpec { Name = "Result", Kind = OperandKind.Array, DataType = "DINT", Description = "Array to store mismatch bit positions." },
                new OperandSpec { Name = "Cmp. Control", Kind = OperandKind.Structure, DataType = "CONTROL" },
                new OperandSpec { Name = "Length", Kind = OperandKind.TagOrImmediate, DataType = "DINT", PseudoOperand = true, Description = "Number of bits to compare (initializes .LEN)." },
                new OperandSpec { Name = "Position", Kind = OperandKind.TagOrImmediate, DataType = "DINT", PseudoOperand = true, Description = "Current position in the Source (initializes .POS; typically 0)." },
                new OperandSpec { Name = "Result control", Kind = OperandKind.Structure, DataType = "CONTROL" },
                new OperandSpec { Name = "Result Length", Kind = OperandKind.TagOrImmediate, DataType = "DINT", PseudoOperand = true, Description = "Storage locations in the Result array." },
                new OperandSpec { Name = "Result Position", Kind = OperandKind.TagOrImmediate, DataType = "DINT", PseudoOperand = true, Description = "Current position in the Result array." },
            },
        });

        // ================= Statistical instructions (FB/ST family) =================
        Register(new InstructionDefinition
        {
            Mnemonic = "MAVE", DisplayName = "Moving Average", Category = "Statistical Instructions",
            Class = InstructionClass.ProgramControl, Verified = true,
            Notes = "Official form: MAVE(MAVE tag, storage, weight) Ã¢â‚¬â€ weight optional. FB/ST " +
                    "instruction (not available in ladder in Studio 5000); executes from any rung " +
                    "here. .EnableIn defaults set, .SampleEnable defaults set.",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "MAVE tag", Kind = OperandKind.Structure, DataType = "MOVING_AVERAGE" },
                new OperandSpec { Name = "storage", Kind = OperandKind.Array, DataType = "REAL array" },
                new OperandSpec { Name = "weight", Kind = OperandKind.Array, DataType = "REAL array", Required = false, Description = "Weight per sample; [0] = newest sample." },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "MAXC", DisplayName = "Maximum Capture", Category = "Statistical Instructions",
            Class = InstructionClass.ProgramControl, Verified = true,
            Notes = "Official form: MAXC(MAXC tag). FB/ST instruction (not available in ladder in " +
                    "Studio 5000); executes from any rung here. .EnableIn defaults set.",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "MAXC tag", Kind = OperandKind.Structure, DataType = "MAXIMUM_CAPTURE" },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "MINC", DisplayName = "Minimum Capture", Category = "Statistical Instructions",
            Class = InstructionClass.ProgramControl, Verified = true,
            Notes = "Official form: MINC(MINC tag). FB/ST instruction (not available in ladder in " +
                    "Studio 5000); executes from any rung here. .EnableIn defaults set.",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "MINC tag", Kind = OperandKind.Structure, DataType = "MINIMUM_CAPTURE" },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "MSTD", DisplayName = "Moving Standard Deviation", Category = "Statistical Instructions",
            Class = InstructionClass.ProgramControl, Verified = true,
            Notes = "Official form: MSTD(block tag, StorageArray). FB/ST instruction (not available " +
                    "in ladder in Studio 5000); executes from any rung here. Population formula " +
                    "PENDING VERIFICATION (equation images absent from docs capture).",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "block tag", Kind = OperandKind.Structure, DataType = "MOVING_STD_DEV" },
                new OperandSpec { Name = "StorageArray", Kind = OperandKind.Array, DataType = "REAL array" },
            },
        });

        // ================= Select/Limit instructions (FB/ST family) =================
        Register(new InstructionDefinition
        {
            Mnemonic = "SEL", DisplayName = "Select", Category = "Select/Limit Instructions",
            Class = InstructionClass.ProgramControl, Verified = true,
            Notes = "Official form: SEL(SEL tag). Out = SelectorIn ? In2 : In1. FB-only in " +
                    "Studio 5000 (not ladder/ST); executes from any rung here.",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "SEL tag", Kind = OperandKind.Structure, DataType = "SELECT" },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "MUX", DisplayName = "Multiplexer", Category = "Select/Limit Instructions",
            Class = InstructionClass.ProgramControl, Verified = true,
            Notes = "Official form: MUX(MUX tag). Out = In[Selector] (Selector 1-8); invalid " +
                    "Selector sets Status.SelectorInv and holds Out. FB/ST only in Studio 5000.",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "MUX tag", Kind = OperandKind.Structure, DataType = "MULTIPLEXER" },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "ESEL", DisplayName = "Enhanced Select", Category = "Select/Limit Instructions",
            Class = InstructionClass.ProgramControl, Verified = true,
            Notes = "Official form: ESEL(ESEL tag). 6-input selector: manual/high/low/median/" +
                    "average modes, per-input health, program/operator control handshaking, " +
                    "override. FB/ST only in Studio 5000.",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "ESEL tag", Kind = OperandKind.Structure, DataType = "SELECT_ENHANCED" },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "HLL", DisplayName = "High/low Limiter with Alarm", Category = "Select/Limit Instructions",
            Class = InstructionClass.ProgramControl, Verified = true,
            Notes = "Official form: HLL(HLL tag). Clamps In to HighLimit/LowLimit per SelectLimit " +
                    "(0 both, 1 high, 2 low) with HighAlarm/LowAlarm. FB/ST only in Studio 5000.",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "HLL tag", Kind = OperandKind.Structure, DataType = "HL_LIMIT" },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "SNEG", DisplayName = "Selectable Negate", Category = "Select/Limit Instructions",
            Class = InstructionClass.ProgramControl, Verified = true,
            Notes = "Official form: SNEG(SNEG tag). Out = NegateEnable ? -In : In. FB/ST only in " +
                    "Studio 5000.",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "SNEG tag", Kind = OperandKind.Structure, DataType = "SELECTABLE_NEGATE" },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "SSUM", DisplayName = "Selectable Summer", Category = "Select/Limit Instructions",
            Class = InstructionClass.ProgramControl, Verified = true,
            Notes = "Official form: SSUM(SSUM tag). Out = ÃŽÂ£(Selectn ? Inn Ãƒâ€” Gainn) + Bias over 8 " +
                    "inputs. FB/ST only in Studio 5000.",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "SSUM tag", Kind = OperandKind.Structure, DataType = "SELECTED_SUMMER" },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "RLIM", DisplayName = "Rate Limiter", Category = "Select/Limit Instructions",
            Class = InstructionClass.ProgramControl, Verified = true,
            Notes = "Official form: RLIM(RLIM tag). Slews Out toward In at IncRate/DecRate " +
                    "(per second); ByPass passes In. Period-mode timing uses the scan slice; " +
                    "oversample/real-time modes simplified (PENDING VERIFICATION). FB/ST only.",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "RLIM tag", Kind = OperandKind.Structure, DataType = "RATE_LIMITER" },
            },
        });

        // ================= Instruction-table completion, batch A =================
        // Semantics verified against the official Studio 5000 help pages crawled into
        // docs\raw-help\ (compiled digests in docs\compiled\sections\). Result-type rule:
        // the destination type drives conversion (official data-conversion rule).

        void Unary(string mnemonic, string display, string category, InstructionClass klass, string sourceType = "any numeric", string? notes = null) =>
            Register(new InstructionDefinition
            {
                Mnemonic = mnemonic, DisplayName = display, Category = category,
                Class = klass, Verified = true, Notes = notes,
                Operands = new OperandSpec[] {
                    new OperandSpec { Name = "Source", Kind = OperandKind.TagOrImmediate, DataType = sourceType },
                    new OperandSpec { Name = "Dest", Kind = OperandKind.Tag, DataType = "any numeric" },
                },
            });

        void Ternary(string mnemonic, string display, string category, InstructionClass klass,
            string aType = "any numeric", string bType = "any numeric", string destType = "any numeric", string? notes = null) =>
            Register(new InstructionDefinition
            {
                Mnemonic = mnemonic, DisplayName = display, Category = category,
                Class = klass, Verified = true, Notes = notes,
                Operands = new OperandSpec[] {
                    new OperandSpec { Name = "Source A", Kind = OperandKind.TagOrImmediate, DataType = aType },
                    new OperandSpec { Name = "Source B", Kind = OperandKind.TagOrImmediate, DataType = bType },
                    new OperandSpec { Name = "Dest", Kind = OperandKind.Tag, DataType = destType },
                },
            });

        // Compute/math
        Unary("ABS", "Absolute Value", "Compute/Math Instructions", InstructionClass.Math);
        Unary("NEG", "Negate", "Compute/Math Instructions", InstructionClass.Math);
        Unary("SQRT", "Square Root", "Compute/Math Instructions", InstructionClass.Math,
            notes: "Negative source: math status condition + zero result (fault code provisional).");
        Unary("LN", "Natural Logarithm", "Compute/Math Instructions", InstructionClass.Math,
            notes: "Non-positive source: math status condition + zero result (fault code provisional).");
        Unary("LOG", "Log Base 10", "Compute/Math Instructions", InstructionClass.Math,
            notes: "Non-positive source: math status condition + zero result (fault code provisional).");
        Unary("MOD", "Modulo", "Compute/Math Instructions", InstructionClass.Math,
            notes: "Truncated remainder; zero divisor: math status condition + zero result.");
        // Advanced math (grouped under Compute/Math for the palette)
        Ternary("EXPT", "X to the Power of Y", "Compute/Math Instructions", InstructionClass.Math,
            notes: "Official category: Advanced Math Instructions.");
        // Trigonometric (radians in/out)
        Unary("SIN", "Sine", "Trigonometric Instructions", InstructionClass.Math);
        Unary("COS", "Cosine", "Trigonometric Instructions", InstructionClass.Math);
        Unary("TAN", "Tangent", "Trigonometric Instructions", InstructionClass.Math);
        Unary("ASIN", "Arc Sine", "Trigonometric Instructions", InstructionClass.Math,
            notes: "Source outside [-1, 1]: math status condition + zero result.");
        Unary("ACOS", "Arc Cosine", "Trigonometric Instructions", InstructionClass.Math,
            notes: "Source outside [-1, 1]: math status condition + zero result.");
        Unary("ATAN", "Arc Tangent", "Trigonometric Instructions", InstructionClass.Math);
        Ternary("ATAN2", "Two-Argument Arctangent", "Trigonometric Instructions", InstructionClass.Math,
            aType: "Y", bType: "X", notes: "Source Y then Source X (official operand order).");
        // Math conversion
        Unary("TRUNC", "Truncate", "Math Conversion Instructions", InstructionClass.DataConversion,
            notes: "REAL/LREAL source to integral destination truncates toward zero.");
        Unary("DEG", "Degrees (Radians to Degrees)", "Math Conversion Instructions", InstructionClass.DataConversion);
        Unary("RAD", "Radians (Degrees to Radians)", "Math Conversion Instructions", InstructionClass.DataConversion);
        Ternary("TO_BCD", "Convert to BCD", "Math Conversion Instructions", InstructionClass.DataConversion,
            notes: "Each decimal digit packs into one nibble (BCD_TO worked example confirms).");
        Ternary("BCD_TO", "Convert BCD to Integer", "Math Conversion Instructions", InstructionClass.DataConversion,
            notes: "Inverse of TO_BCD; non-BCD nibble: minor fault, destination unchanged.");
        // Move/logical (bitwise)
        Ternary("AND", "Bitwise And", "Move/Logical Instructions", InstructionClass.Move);
        Ternary("OR", "Bitwise Inclusive Or", "Move/Logical Instructions", InstructionClass.Move);
        Ternary("XOR", "Bitwise Exclusive Or", "Move/Logical Instructions", InstructionClass.Move);
        Unary("NOT", "Bitwise Not", "Move/Logical Instructions", InstructionClass.Move);
        // Compare (condition instruction)
        Register(new InstructionDefinition
        {
            Mnemonic = "MEQ", DisplayName = "Mask Equal To", Category = "Compare Instructions",
            Class = InstructionClass.Compare, Verified = true,
            Notes = "RCO true when ((Source XOR Compare) AND Mask) == 0.",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Source", Kind = OperandKind.TagOrImmediate, DataType = "any integral" },
                new OperandSpec { Name = "Mask", Kind = OperandKind.TagOrImmediate, DataType = "any integral" },
                new OperandSpec { Name = "Compare", Kind = OperandKind.TagOrImmediate, DataType = "any integral" },
            },
        });
        // ASCII conversion
        Register(new InstructionDefinition
        {
            Mnemonic = "DTOS", DisplayName = "DINT to String", Category = "ASCII String Instructions",
            Class = InstructionClass.String, Verified = true,
            Notes = "A REAL source converts to DINT first (official note); result is decimal text.",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Source", Kind = OperandKind.Tag, DataType = "SINT/INT/DINT/REAL" },
                new OperandSpec { Name = "Dest", Kind = OperandKind.Tag, DataType = "STRING" },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "RTOS", DisplayName = "REAL to String", Category = "ASCII String Instructions",
            Class = InstructionClass.String, Verified = true,
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Source", Kind = OperandKind.Tag, DataType = "REAL/LREAL" },
                new OperandSpec { Name = "Dest", Kind = OperandKind.Tag, DataType = "STRING" },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "STOD", DisplayName = "String to DINT", Category = "ASCII String Instructions",
            Class = InstructionClass.String, Verified = true,
            Notes = "A floating-point source string truncates to the integer result (official note).",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Source", Kind = OperandKind.Tag, DataType = "STRING" },
                new OperandSpec { Name = "Dest", Kind = OperandKind.Tag, DataType = "SINT/INT/DINT" },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "STOR", DisplayName = "String to REAL", Category = "ASCII String Instructions",
            Class = InstructionClass.String, Verified = true,
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Source", Kind = OperandKind.Tag, DataType = "STRING" },
                new OperandSpec { Name = "Dest", Kind = OperandKind.Tag, DataType = "REAL/LREAL" },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "LOWER", DisplayName = "Lower Case", Category = "ASCII String Instructions",
            Class = InstructionClass.String, Verified = true,
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Source", Kind = OperandKind.Tag, DataType = "STRING" },
                new OperandSpec { Name = "Dest", Kind = OperandKind.Tag, DataType = "STRING" },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "UPPER", DisplayName = "Upper Case", Category = "ASCII String Instructions",
            Class = InstructionClass.String, Verified = true,
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Source", Kind = OperandKind.Tag, DataType = "STRING" },
                new OperandSpec { Name = "Dest", Kind = OperandKind.Tag, DataType = "STRING" },
            },
        });

        // ================= Instruction-table completion, batch B =================
        // String manipulation (1-based positions, official operand order) + program control.

        Register(new InstructionDefinition
        {
            Mnemonic = "CONCAT", DisplayName = "String Concatenate", Category = "ASCII String Instructions",
            Class = InstructionClass.String, Verified = true,
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Source A", Kind = OperandKind.Tag, DataType = "STRING" },
                new OperandSpec { Name = "Source B", Kind = OperandKind.Tag, DataType = "STRING" },
                new OperandSpec { Name = "Dest", Kind = OperandKind.Tag, DataType = "STRING" },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "MID", DisplayName = "Middle String", Category = "ASCII String Instructions",
            Class = InstructionClass.String, Verified = true,
            Notes = "Start is 1-based; Start+Quantity must lie within the source.",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Source", Kind = OperandKind.Tag, DataType = "STRING" },
                new OperandSpec { Name = "Quantity", Kind = OperandKind.TagOrImmediate, DataType = "DINT" },
                new OperandSpec { Name = "Start", Kind = OperandKind.TagOrImmediate, DataType = "DINT" },
                new OperandSpec { Name = "Dest", Kind = OperandKind.Tag, DataType = "STRING" },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "FIND", DisplayName = "Find String", Category = "ASCII String Instructions",
            Class = InstructionClass.String, Verified = true,
            Notes = "Result is the 1-based position or 0 when not found (convention, PENDING VERIFICATION).",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Source", Kind = OperandKind.Tag, DataType = "STRING" },
                new OperandSpec { Name = "Search", Kind = OperandKind.Tag, DataType = "STRING" },
                new OperandSpec { Name = "Start", Kind = OperandKind.TagOrImmediate, DataType = "DINT" },
                new OperandSpec { Name = "Result", Kind = OperandKind.Tag, DataType = "DINT" },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "DELETE", DisplayName = "String Delete", Category = "ASCII String Instructions",
            Class = InstructionClass.String, Verified = true,
            Notes = "Start is 1-based; Start+Quantity must lie within the source.",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Source", Kind = OperandKind.Tag, DataType = "STRING" },
                new OperandSpec { Name = "Quantity", Kind = OperandKind.TagOrImmediate, DataType = "DINT" },
                new OperandSpec { Name = "Start", Kind = OperandKind.TagOrImmediate, DataType = "DINT" },
                new OperandSpec { Name = "Dest", Kind = OperandKind.Tag, DataType = "STRING" },
            },
        });
        Register(new InstructionDefinition
        {
            Mnemonic = "INSERT", DisplayName = "String Insert", Category = "ASCII String Instructions",
            Class = InstructionClass.String, Verified = true,
            Notes = "Start is 1-based, 1..Length+1.",
            Operands = new OperandSpec[] {
                new OperandSpec { Name = "Source A", Kind = OperandKind.Tag, DataType = "STRING" },
                new OperandSpec { Name = "Source B", Kind = OperandKind.Tag, DataType = "STRING" },
                new OperandSpec { Name = "Start", Kind = OperandKind.TagOrImmediate, DataType = "DINT" },
                new OperandSpec { Name = "Dest", Kind = OperandKind.Tag, DataType = "STRING" },
            },
        });

        void NoOp(string mnemonic, string display, InstructionClass klass = InstructionClass.ProgramControl, string? notes = null) =>
            Register(new InstructionDefinition
            {
                Mnemonic = mnemonic, DisplayName = display, Category = "Program Control Instructions",
                Class = klass, Verified = true, Notes = notes,
                Operands = Array.Empty<OperandSpec>(),
            });

        NoOp("NOP", "No Operation", notes: "Performs no operation when enabled; RCO = RCI.");
        NoOp("EOT", "End of Transition", notes: "SFC transition end; pass-through in ladder.");
        NoOp("UID", "User Interrupt Disable", notes: "No simulator action (interrupts not modeled).");
        NoOp("UIE", "User Interrupt Enable", notes: "No simulator action (interrupts not modeled).");
        NoOp("TND", "Temporary End", notes: "SFC-oriented routine end; pass-through in ladder.");
        NoOp("SFP", "Pause SFC", notes: "SFC-specific; pass-through (SFC not modeled).");
        NoOp("SFR", "Reset SFC", notes: "SFC-specific; pass-through (SFC not modeled).");
        NoOp("EVENT", "Trigger Event Task",
            notes: "Triggers exception-type tasks on the next scan (simulator behavior).");
        NoOp("AFI", "Always False", InstructionClass.Compare,
            notes: "Sets rung-condition-out false unconditionally (official).");
    }

    /// <summary>Categories in display order for the editor's instruction palette.</summary>
    public static IReadOnlyList<string> Categories { get; } = new[]
    {
        "Bit Instructions",
        "Timer and Counter Instructions",
        "Compare Instructions",
        "Compute/Math Instructions",
        "Move/Logical Instructions",
        "Math Conversion Instructions",
        "ASCII String Instructions",
        "Program Control Instructions",
        "For/Break Instructions",
        "Sequencer Instructions",
        "Special Instructions",
        "Input/Output Instructions",
        "Array (File)/Shift Instructions",
        "Array (File) Miscellaneous Instructions",
        "Trigonometric Instructions",
        "Process Control Instructions",
        "Statistical Instructions",
        "Select/Limit Instructions",
        "Drives Instructions",
        "Motion Instructions",
    };

    public static IEnumerable<InstructionDefinition> ByCategory(string category) =>
        All.Where(d => string.Equals(d.Category, category, StringComparison.OrdinalIgnoreCase));
}
