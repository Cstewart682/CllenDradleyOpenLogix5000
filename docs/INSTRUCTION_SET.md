# Studio 5000 Logix Designer v37 — Instruction Set Reference (Clean-Room Compilation)

**Source:** Rockwell Automation, Studio 5000 Logix Designer Online Help v37.00 (official vendor documentation)
**Base URL:** `https://www.rockwellautomation.com/en-us/docs/studio-5000-logix-designer/37-00/contents-ditamap/`
**Crawled:** 2026-12-21 (browser capture of `document.body.innerText`; 256/256 pages OK, 0 failures)
**Purpose:** ground-truth reference for the OpenLogix5000 clean-room PLC instruction implementation.
**Fidelity rule:** semantics are copied verbatim from the vendor pages. Anything the page does not
document is marked "(not documented on page)" — nothing has been invented. Where the page's innerText
layout could not be converted to a table (rowspan tables, separator-less pin tables), the verbatim
text lines are preserved as-is.

## Document map

| Artifact | Location | Contents |
|---|---|---|
| Raw page dumps | `docs\raw-help\<category>\*.txt` | 256 verbatim pages: 144 instruction entries + concept pages + reference pages |
| Concept pages | `docs\raw-help\_concepts\*.txt` | 18 concept/reference pages (data types, conversions, timing, attributes...) |
| Page inventory | `docs\raw-help\_inventory.txt` | 454 href+title entries for categories not dumped (Motion, Safety, PlantPAx, Drives, Alarm, SFC, Process Control, ...) |
| Compiled sections | `docs\compiled\sections\NN_*.md` | Per-category compiled reference (this document's part III) |
| Summary CSV | `docs\compiled\_summary_rows.csv` | Machine-readable summary (mnemonic, category, purpose, signature, source) |
| Converter | `docs\raw-help\_tools\convert.py` | Deterministic raw-dump -> markdown compiler (re-runnable) |

## Part I — Instruction summary (144 instructions)

| Mnemonic | Category | Purpose | Operand signature |
|---|---|---|---|
| DTOS | ASCII Conversion Instructions | The DTOS instruction converts the Source to a string of ASCII characters and places the result in the Destination. | `(Source, Destination)` |
| LOWER | ASCII Conversion Instructions | The LOWER instruction converts all the letters in the Source to lower case, and places the result in the Destination. | `(Source, Destination)` |
| RTOS | ASCII Conversion Instructions | The RTOS instruction converts the Source to a string of ASCII characters and places the result in the Destination. | `(Source, Destination)` |
| STOD | ASCII Conversion Instructions | The STOD instruction converts the Source to an integer and places the result in the Destination. | `(Source, Destination)` |
| STOR | ASCII Conversion Instructions | The STOR instruction converts the Source to a REAL value and places the result in the Destination. | `(Source, Destination)` |
| UPPER | ASCII Conversion Instructions | The UPPER instruction converts all the letters in the Source to upper case, and places the result in the Destination. | `(Source, Destination)` |
| CONCAT | ASCII String Instructions | The CONCAT instruction combines the characters in Source A with the characters in Source B and places the result in the Destination. | `(Source A, Source B, Destination)` |
| DELETE | ASCII String Instructions | The DELETE instruction deletes (removes) one or more characters from the Source and places the remaining characters in the Destination. | `(Source, Quantity, Start, Destination)` |
| FIND | ASCII String Instructions | The FIND instruction searches the Source string for the Search string. | `(Source, Search, Start, Result)` |
| INSERT | ASCII String Instructions | The INSERT instruction adds the characters in Source B to a designated position within Source A and places the result in the Destination. | `(Source A, Source B, Start, Destination)` |
| MID | ASCII String Instructions | The MID instruction copies a group of characters from the Source and places the result in the Destination. | `(Source, Quantity, Start, Destination)` |
| EXPT | Advanced Math Instructions | The XPY instruction takes Source A (X) to the power of Source B (Y) and stores the result in the Destination. | `(Source A, Source B, Dest)` |
| LN | Advanced Math Instructions | The Natural Log (LN) instruction takes the natural log of the Source and stores the result in the Destination. | `(Source, Destination)` |
| LOG | Advanced Math Instructions | The LOG instruction takes the log base 10 of the Source and stores the result in the Destination. | `(Source, Destination)` |
| BSL | Array (File)/Shift Instructions | The BSL instruction shifts the specified bits within the Array one position left. | `(Array, Control, Source Bit, Length)` |
| BSR | Array (File)/Shift Instructions | The BSR instruction shifts the specified bits within the Array one position right. | `(Array, Control, Source Bit, Length)` |
| FFL | Array (File)/Shift Instructions | The FFL instruction copies the Source value to the FIFO. | `(Source, FIFO, Control, Length, Position)` |
| FFU | Array (File)/Shift Instructions | The FFU instruction unloads the value from position 0 (first position) of the FIFO and stores that value in the Destination. | `(FIFO, Destination, Control, Length, Position)` |
| LFL | Array (File)/Shift Instructions | The LFL instruction copies the Source value to the LIFO. | `(Source, LIFO, Control, Length, Position)` |
| LFU | Array (File)/Shift Instructions | The LFU instruction unloads the value at .POS of the LIFO and stores 0 in that location. | `(LIFO, Destination, Control, Length, Position)` |
| AVE | Array File-Misc Instructions | The AVE instruction calculates the average of a set of values. | `(Array Tag, Dimension to vary, Destination, Control, Length, Position)` |
| COP / CPS | Array File-Misc Instructions | The COP and CPS instructions copy the value(s) in the Source to the values in the Dest. | `(Source, Dest, Length)` |
| FAL | Array File-Misc Instructions | This instruction applies to the Compact GuardLogix 5370 and Compact GuardLogix 5380, CompactLogix 5370, CompactLogix 5380, and CompactLogix 5480, ControlLogix 5570 and ControlLo... | `(Control, Length, Position, Mode, Expression, Destination)` |
| FLL | Array File-Misc Instructions | The FLL instruction fills a block of memory with the provided source value. | `(Source, Destination)` |
| FSC | Array File-Misc Instructions | When the EnableIn of the FSC instruction transitions from false to true, the expression is evaluated over the specified mode of iteration. | `(Control, Length, Position, Mode, Expression)` |
| SIZE | Array File-Misc Instructions | The SIZE instruction finds the number of elements (size) in the designated dimension of the Source array or string operand and places the result in the Size operand. | `(Source, Dimension to Vary, For the size of:, first dimension, second dimension, third dimension, Size)` |
| SRT | Array File-Misc Instructions | The SRT instruction sorts a set of values in one dimension (Dim to vary) of the Array into ascending order. | `(Array, Dimension to vary, Control, Length, Position)` |
| STD | Array File-Misc Instructions | The standard deviation is calculated according to this formula: Where: start = dimension-to-vary subscript of the array operand | `(Array, Dimension to vary, Destination, Control, Length, Position)` |
| ONS | Bit Instructions | The One Shot (ONS) instruction makes the remainder of the rung true each time rung-condition-in transitions from false to true. | `(Storage bit)` |
| OSF | Bit Instructions | The One Shot Falling (OSF) instruction sets the output bit for one scan when rung-condition-in transitions from true to false. | `(Storage Bit, Output Bit)` |
| OSFI | Bit Instructions | If InputBit is false, and it was true the last time the instruction was scanned then OutputBit will be set, otherwise OutputBit will be cleared. | `(OSFI tag)` |
| OSR | Bit Instructions | The One Shot Rising (OSR) instruction sets the output bit for one scan when rung-condition-in transitions from false to true. | `(Storage Bit, Output Bit)` |
| OSRI | Bit Instructions | If InputBit is true, and it was false the last time the instruction was scanned then OutputBit will be set, otherwise OutputBit will be cleared. | `(OSRI tag)` |
| OTE | Bit Instructions | The Output Energize (OTE) instruction sets or clears the data bit based on rung condition. | `(Data bit)` |
| OTL | Bit Instructions | The Output Latch (OTL) instruction sets (latches) the data bit. | `(Data bit)` |
| OTU | Bit Instructions | The Output Unlatch (OTU) instruction clears (unlatches) the data bit. | `(Data bit)` |
| XIC | Bit Instructions | The Examine if Closed (XIC) instruction examines the data bit to set or clear the rung condition. | `(Data bit)` |
| XIO | Bit Instructions | The Examine If Open (XIO) instruction examines the data bit to set or clear the rung condition. | `(Data bit)` |
| CMP | Compare Instructions | The advantage of the CMP instruction is that it allows complex expressions in one instruction. | `(Expression)` |
| EQ | Compare Instructions | When enabled, the EQ instruction and the operator = test whether Source A is equal to Source B. | `(Source A)` |
| GE | Compare Instructions | When enabled, the Greater Than or Equal To (GE) instruction and the operator test whether Source A is greater than or equal to Source B. | `(Source A)` |
| GT | Compare Instructions | When enabled, the Greater Than (GT) instruction and the operator > tests whether Source A is greater than Source B. | `(Source A)` |
| IsINF | Compare Instructions | When enabled, the Is Infinity (IsINF) instruction tests whether the Source is infinity. | `(Source)` |
| IsNAN | Compare Instructions | When enabled, the Is Not a Number (IsNAN) instruction tests whether the source is not a number. | `(Source)` |
| LE | Compare Instructions | When enabled, the Less Than or Equal To (LE) instruction and the operator tests whether Source A is less than or equal to Source B. | `(Source A)` |
| LIMIT | Compare Instructions | The LIMIT instruction tests if the Test value is within the range of the Low and High Limits as indicated in the LIMIT Flow Chart (True). | `(Low Limit, Test, High Limit)` |
| LT | Compare Instructions | When enabled, the Less Than (LT) instruction and the operator < tests Source A is less than Source B. | `(Source A)` |
| MEQ | Compare Instructions | The MEQ instruction passes the Source and Compare values through a Mask and compares the results. | `(Source, Mask, Compare)` |
| NE | Compare Instructions | When enabled, the Not Equal To (NE) instruction and the <> operator tests whether Source A is not equal to Source B. | `(Source A)` |
| ABS | Compute/Math Instructions | When enabled, the ABS instruction and operator take the absolute value of Source. | `(Source, Dest)` |
| ADD | Compute/Math Instructions | When enabled, the ADD instruction and the operator '+' adds Source A to Source B. | `(SourceA, SourceB, Dest)` |
| CPT | Compute/Math Instructions | When enabled, the CPT instruction evaluates the expression and places the result in the Dest. | `(Dest, Expression)` |
| DIV | Compute/Math Instructions | When enabled, the DIV instruction and the operator '/' divides Source A by Source B. | `(SourceA, SourceB, Dest)` |
| MOD | Compute/Math Instructions | When enabled, the MOD instruction and the operator divides Source A by Source B and places the remainder in Dest. | `(Source A, Source B, Dest)` |
| MUL | Compute/Math Instructions | When enabled, the MUL instruction and the operator '*' multiplies Source A with Source B. | `(Source A, Source B, Dest)` |
| NEG | Compute/Math Instructions | When enabled, the NEG instruction and operator subtract the Source value from zero. | `(Source, Dest)` |
| SQRT | Compute/Math Instructions | If the Dest is not an LREAL/REAL, the instruction handles the fractional portion of the result as follows: If the Source is: (For CompactLogix 5370, ControlLogix 5570, Compact G... | `(Source, Dest)` |
| SUB | Compute/Math Instructions | When enabled, the SUB instruction and the operator '-' subtracts Source B from Source A. | `(Source A, Source B, Dest)` |
| BPT | Debug Instructions | Breakpoints are programmed with the Breakpoint output instruction (BPT). | `(Format, Trace This)` |
| TPT | Debug Instructions | Tracepoints are programmed with the tracepoint output instruction (TPT). | `(Format, Trace This)` |
| DERV | Filter Instructions | The DERV instruction supports a bypass input that lets you stop calculating the derivative and pass the signal directly to the output. | `(DERV tag)` |
| HPF | Filter Instructions | The HPF instruction uses the Order parameter to control the sharpness of the cutoff. | `(HPF tag, EnableIn, In, Initialize, WLead, Order, OversampleDT, RTSTime, RTSTimeStamp, EnableOut, Out, DeltaT, Status, InstructFault, WLeadInv, OrderInv, TimingModeInv, RTSMissed, RTSTimeInv, RTSTimeStampInv, DeltaTInv)` |
| LDL2 | Filter Instructions | The LDL2 instruction filter is used in reference forcing and feedback forcing control methodologies. | `(LDL2 tag)` |
| LPF | Filter Instructions | The LPF instruction uses the Order parameter to control the sharpness of the cutoff. | `(LPF tag)` |
| NTCH | Filter Instructions | The NTCH instruction uses the Order parameter to control the sharpness of the cutoff. | `(NTCH tag)` |
| BRK | For/Break Instructions | The BRK instruction interrupts the execution of a routine that was called by a FOR instruction. | `(not documented)` |
| FOR | For/Break Instructions | The FOR instruction executes a routine repeatedly. | `(Routine name, Index, Initial value, Terminal value, Step size)` |
| GSV / SSV | Input/Output Instructions | The GSV/SSV instructions get and set controller status data that is stored in objects. | `(Class name, Instance name, Attribute name, Destination, Source)` |
| IOT | Input/Output Instructions | The IOT instruction overrides the requested packet interval (RPI) of an output connection and sends fresh data over the connection. | `(Update Tag)` |
| MSG | Input/Output Instructions | The MSG instruction transfers elements of data. | `(Message)` |
| REF | Input/Output Instructions | The Reference (REF) Instruction associates a reference with the address of an axis or coordinate system concrete tag. | `(Source, Reference)` |
| LV | License Instructions | The License Validation ( LV) instruction verifies if a non-expired license associated with a routine or Add-On Instruction is present in the controller. | `(Vendor Code, Product Code)` |
| DFF | Logical and Move Instructions | When Clear is set, the instructions clears Q and sets QNot. | `(DFF tag)` |
| JKFF | Logical and Move Instructions | When Clear is set, the instructions clears Q and sets QNot. | `(JKFF tag)` |
| RESD | Logical and Move Instructions | The Reset Dominant instruction uses the Set and Reset input parameters to control latched output parameters Out and OutNot. | `(RESD tag)` |
| SETD | Logical and Move Instructions | The Set Dominant instruction uses the Set and Reset input parameters to control latched output parameters Out and OutNot. | `(not documented)` |
| BCD_TO | Math Conversion Instructions | The BCD_TO instruction converts a BCD value (Source) to a decimal value and stores the result in the Destination. | `(not documented)` |
| DEG | Math Conversion Instructions | The DEG instruction uses this algorithm: Source*180/pi = Source*57.29578 | `(Source, Destination)` |
| RAD | Math Conversion Instructions | The RAD instruction uses this algorithm: Deg2RadConvFactor=pi/180= 0.017453292 Destination = Source * Deg2RadConvFactor | `(Source, Destination)` |
| TO_BCD | Math Conversion Instructions | BCD is the Binary Coded Decimal number system that expresses individual decimal digits (0-9) in a 4-bit binary notation. | `(Source, Destination)` |
| TRUNC | Math Conversion Instructions | Truncating does not round the value; rather, the non-fractional part remains the same, regardless of the value of the fractional part. | `(Source, Destination)` |
| AND | Move/Logical Instructions | When enabled, the instruction evaluates the bitwise AND operation: Dest = A AND B If the bit in Source A is: | `(Source A, Source B, Dest)` |
| BAND | Move/Logical Instructions | The BAND instruction logically ANDs up to eight Boolean inputs. | `(BAND tag)` |
| BNOT | Move/Logical Instructions | The BNOT instruction complements a Boolean input. | `(BNOT tag)` |
| BOR | Move/Logical Instructions | The BOR instruction logically ORs up to eight Boolean inputs. | `(BOR tag)` |
| BTD | Move/Logical Instructions | When enabled, the BTD instruction copies a group of bits from the Source to the Destination. | `(Source, Source bit, Destination, Destination bit, Length)` |
| BTDT | Move/Logical Instructions | When true, the BTDT instruction first copies the Target to the Destination, and copies a group of bits from the Source to the Destination. | `(BTDT tag)` |
| BXOR | Move/Logical Instructions | The BXOR instruction performs an exclusive OR on two Boolean inputs. | `(BXOR tag)` |
| CLR | Move/Logical Instructions | The CLR instruction clears all the bits of the Dest. | `(Dest)` |
| MOVE | Move/Logical Instructions | The MOVE instruction moves a copy of the Source to the Dest. | `(Source)` |
| MVM | Move/Logical Instructions | The MVM instruction copies the Source to a Destination and allows portions of the data to be masked. | `(Source, Mask, Dest)` |
| MVMT | Move/Logical Instructions | When enabled, the MVMT instruction uses a Mask to pass or block Source data bits. | `(MVMT tag)` |
| NOT | Move/Logical Instructions | When enabled, the instruction evaluates the bitwise NOT operation: Dest = NOT Source If the bit in the Source is: | `(Source, Dest)` |
| OR | Move/Logical Instructions | When enabled, the instruction evaluates the bitwise OR operation: Dest = Source A OR Source B If the bit in | `(Source A, Source B, Dest)` |
| SWPB | Move/Logical Instructions | The SWPB instruction rearranges the order of the bytes of the Source. | `(Source, Order Mode, Dest, INT, DINT, ABCD =>CDAB, ABCD => BADC, INT, DINT)` |
| XOR | Move/Logical Instructions | When enabled, the instruction evaluates the bitwise XOR operation: Dest = Source A XOR Source B If the bit in | `(Source A, Source B, Dest)` |
| AFI | Program Control Instructions | The AFI instruction sets its EnableOut to false. | `(not documented)` |
| EOT | Program Control Instructions | Because the EOT instruction returns a boolean state, multiple SFC routines can share the same routine that contains the EOT instruction. | `(State Bit)` |
| EVENT | Program Control Instructions | Use the EVENT instruction to programmatically execute an event task. | `(Task)` |
| JMP / LBL | Program Control Instructions | When true, the JMP instruction skips to the referenced LBL instruction and the controller continues executing from there. | `(not documented)` |
| JSR / SBR / RET | Program Control Instructions | The JSR instruction invokes another routine. | `(Routine Name, Input Par)` |
| JXR | Program Control Instructions | Use the Jump to External Routine (JXR) instruction to call the external routine from a ladder routine in your project. | `(External routine name, External routine control, Parameter, Return parameter)` |
| MCR | Program Control Instructions | The MCR instruction is able to override the normal behavior of rungs; forcing every instruction to execute as if rung-condition-in is false. | `(not documented)` |
| NOP | Program Control Instructions | You can place the NOP instruction anywhere on a rung. | `(not documented)` |
| SFP | Program Control Instructions | The SFP instruction lets you pause an executing SFC routine. | `(SFCRoutineName, TargetState)` |
| SFR | Program Control Instructions | When the SFR instruction is enabled: In the specified SFC routine, all stored actions stop executing (reset). | `(SFCRoutineName, StepName)` |
| TND | Program Control Instructions | When enabled, the TND instruction acts as the end of the routine. | `(not documented)` |
| UID / UIE | Program Control Instructions | When the rung-condition-in is true, the: UID instruction prevents higher-priority tasks from interrupting the current task, but does not disable execution of a fault routine or ... | `(not documented)` |
| UNK | Program Control Instructions | The UNK instruction functions as an indication that you have entered an instruction type that is not defined within the Logix Designer instruction set. | `(Unknown)` |
| ESEL | Select/Limit Instructions | The ESEL instruction operates as follows Condition Action | `(ESEL tag)` |
| HLL | Select/Limit Instructions | The HLL instruction determines the value of the Out using these rules: Selection Condition | `(HLL tag)` |
| MUX | Select/Limit Instructions | Based on the Selector value, the MUX instruction sets Out equal to one of eight inputs. | `(Block tag)` |
| RLIM | Select/Limit Instructions | The RLIM instruction provides separate increment and decrement rates in per-second units. | `(RLIM tag)` |
| SEL | Select/Limit Instructions | The SEL instruction operates as follows: Condition Action | `(SEL tag)` |
| SNEG | Select/Limit Instructions | The SNEG instruction operates as follows: Condition Action | `(SNEG tag)` |
| SSUM | Select/Limit Instructions | The SSUM instruction operates as follows: Condition Action | `(SSUM tag)` |
| SQI | Sequencer Instructions | The SQI instruction detects when a step is complete in a sequence pair of SQO/SQI instructions. | `(Array, Mask, Source, Control, Length, Position)` |
| SQL | Sequencer Instructions | The SQL instruction loads the source operand value into the sequencer array. | `(Array, Source, Control, Length, Position)` |
| SQO | Sequencer Instructions | The SQO instruction sets output conditions for the next step of a sequence pair of SQO/SQI instructions. | `(Array, Mask, Destination, Control, Length, Position)` |
| DDT | Special Instructions | The DDT instruction compares bits in a Source array with bits in a Reference array to find mismatch bit. | `(Source, Reference, Result, Cmp. Control, Length, Position, Result control, Length, Position)` |
| DTR | Special Instructions | The DTR instruction passes the Source value through a Mask and compares the result with the Reference value. | `(Source, Mask, Reference, 16#, 8#, 2#)` |
| FBC | Special Instructions | The FBC instruction compares bits in a Source array with bits in a Reference array. | `(Source, Reference, Result, Cmp. Control, Length, Position, Result control, Length, Position)` |
| PID | Special Instructions | The PID instruction controls a process variable such as flow, pressure, temperature, or level. | `(PID, Process variable)` |
| MAVE | Statistical Instructions | The MAVE instruction calculates a weighted or non-weighted moving average of the input signal. | `(MAVE tag, storage, weight)` |
| MAXC | Statistical Instructions | The MAXC instruction executes this algorithm: Condition Action | `(MAXC tag)` |
| MINC | Statistical Instructions | The MINC instruction executes this algorithm: Condition Action | `(MINC tag)` |
| MSTD | Statistical Instructions | The MSTD instruction supports any input queue length. | `(block tag, StorageArray)` |
| CTD | Timer and Counter Instructions | The CTD instruction is typically used with a CTU instruction that references the same counter structure. | `(Counter, Preset, Accum)` |
| CTU | Timer and Counter Instructions | When rung-condition-in is set to true and .CU is false, ACC will be incremented by one. | `(Counter, Preset, Accum)` |
| CTUD | Timer and Counter Instructions | When true and CUEnable is true, the CTUD instructions increments the counter by one. | `(CTUD tag)` |
| RES | Timer and Counter Instructions | When true, the RES instruction clears these elements: When using a RES instruction for a: The instruction clears: | `(Structure)` |
| RTO | Timer and Counter Instructions | The RTO instruction accumulates time until: The timer is disabled. | `(Timer, Preset, Accum)` |
| RTOR | Timer and Counter Instructions | The RTOR instruction accumulates time until it is false. | `(RTOR tag)` |
| TOF | Timer and Counter Instructions | The TOF instruction accumulates time until: The timer is disabled The timer completes | `(Timer, Preset, Accum)` |
| TOFR | Timer and Counter Instructions | When true, the TOFR instruction accumulates time until the: TOFR instruction is disabled ACC is greater than or equal to PRE | `(TOFR tag)` |
| TON | Timer and Counter Instructions | The TON instruction accumulates time from the time it is enabled until: The timer is disabled The timer completes | `(Timer, Preset, Accum)` |
| TONR | Timer and Counter Instructions | When true, the TONR instruction accumulates time until the: TONR instruction is disabled ACC PRE | `(TONR tag)` |
| ACOS | Trigonometric Instructions | The ACOS instruction takes the arc cosine of the Source value and stores the result in the Destination (in radians). | `(Source, Destination)` |
| ASIN | Trigonometric Instructions | When enabled, the Arc Sine (ASIN) instruction takes the arc sine of the Source value and stores the result in the Destination (in radians). | `(Source, Destination)` |
| ATAN | Trigonometric Instructions | When enabled, the ATAN instruction computes the arc tangent of the Source value and stores the result in the Destination (in radians). | `(not documented)` |
| ATAN2 | Trigonometric Instructions | The ATAN2 instruction takes the two-argument arc tangent of the Source values and stores the result in the Destination (in radians). | `(Source Y, Source X, Dest)` |
| COS | Trigonometric Instructions | The COS instruction takes the cosine of the Source value (in radians) and stores the result in the Destination. | `(not documented)` |
| SIN | Trigonometric Instructions | The SIN instruction takes the sine of the Source value (in radians) and stores the result in the Destination. | `(Source, Destination)` |
| TAN | Trigonometric Instructions | The TAN instruction takes the tangent of the Source value (in radians) and stores the result in the Destination. | `(Source, Destination)` |

## Part II — Implementation-critical semantics (timers, counters, branches)

All facts below are verbatim or near-verbatim from the v37 help pages (see each instruction's entry in Part III for the full execution tables and fault codes).

### 1. TON timing rule (exact)

The TON time base is always 1 millisecond (`.PRE` is in ms; for a 2 s timer enter 2000). Each time the
instruction executes while enabled it computes:

    ACC = ACC + (current_time - last_time_scanned)

and then sets `last_time_scanned = current_time`. The `.DN` bit is set to true when the timer completes.

### 2. TON pause/resume and non-retentive reset

While enabled, timing can be paused by setting `.DN` to true and resumed by clearing `.DN` to false.
When rung-condition-in is false — and on Prescan and Postscan — `.EN`, `.TT`, `.DN` are cleared to false
and `.ACC` is cleared to zero. TON is non-retentive: accumulated value does not survive a false rung.

### 3. RTO is retentive (the key difference from TON)

RTO "is a retentive timer that accumulates time when the instruction is enabled." Its execution table
clears only `.EN`/`.TT` on Prescan and on rung-condition-in false; `.ACC` is NOT cleared (Postscan: N/A).
Only a RES instruction clears `.ACC`. RTO can also be paused/resumed via `.DN` like TON.

### 4. TOF accumulates while the rung is FALSE

"The TOF instruction is a non-retentive timer that accumulates time when the instruction is enabled
(rung-condition-in is false)." While rung-condition-in is true: `.EN`=true, `.TT`=false, `.DN`=true,
`.ACC`=0. On Prescan and Postscan: `.EN`/`.TT`/`.DN` cleared to false and `.ACC` set equal to `.PRE`.

### 5. CTU counts on the false-to-true transition only

"When rung-condition-in is set to true and .CU is false, ACC will be incremented by one. When
rung-condition-in is false, .CU will be cleared to false." Prescan sets `.CU` true to prevent an invalid
increment during the first program scan. Counting continues past `.PRE`: once `.DN` is set it remains set
and `.ACC` keeps incrementing (per the documented example) until RES resets the counter. Postscan: N/A.

### 6. CTD is the exact mirror of CTU

"When rung-condition-in is set to true and .CD is false, .ACC will be decremented by one. When
rung-condition-in is false, .CD will be cleared to false." Prescan sets `.CD` true "to prevent invalid
decrements during the first program scan."

### 7. RES reset targets (exact)

When true, RES clears: TIMER — `.ACC` to 0 and control status bits to false; COUNTER — `.ACC` to 0 and
control status bits to false; CONTROL — `.POS` to 0 and control status bits to false. Prescan: N/A.

### 8. JMP/LBL branch rules

When true, JMP skips to the referenced LBL and execution continues there; when false it has no effect.
JMP and LBL must be in the same routine. Jumps may go forward (saves scan time by omitting logic) or
backward (repeats logic — beware watchdog timeouts). "Jumped logic is not scanned. Place critical logic
outside the jumped zone." The label must exist before an offline download.

### 9. MCR zone semantics (override bit)

MCR forces every instruction in its zone to execute as if rung-condition-in is false. Each execution of
an MCR with rung-condition-in false TOGGLES the override — there is only ONE override bit per program
(zones cannot be nested; nesting creates multiple smaller zones). Two MCRs normally bracket a zone: a
conditioned start and an unconditional terminator. The MCR must be the last instruction of its rung.
The override bit resets at the end of the routine and when a subroutine/AOI returns. Do not jump into an
MCR zone (if the starting MCR is not executed, the zone is not disabled).

### 10. JSR/SBR subroutine scanning and ONS one-shot behavior

JSR invokes a subroutine. On Prescan the controller executes ALL subroutines (RET instructions are
ignored so every rung is prescanned; input/return parameters are not passed; a subroutine invoked
multiple times is prescanned only once). ONS keeps a storage bit that "retains the rung-condition-in
from the last time the instruction was executed"; its output is true for one scan on the false-to-true
transition of rung-condition-in. Prescan sets the storage bit true "to prevent an invalid trigger during
the first scan"; on rung false the storage bit and rung-condition-out are cleared.

## Part III — Instruction reference by category

## Advanced Math Instructions

The advanced math instructions include these instructions:

### EXPT — X to the Power of Y (EXPT)

- **Category:** Advanced Math Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\advanced-math-instructions\expt.txt

#### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structure operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
There are data conversion rules for mixing numeric data types within an instruction. See Data conversions.
**Ladder Diagram**
| Operand | Data Type<br>CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Format | Description |
|---|---|---|---|---|
| Source A | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | immediate<br>tag | value to exponentiate |
| Source B | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | immediate<br>tag | exponent |
| Dest | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | tag | Tag to store the result of the instruction. |

**Function Block Diagram**
FBD Block
| Operand | Data Type | Format | Description |
|---|---|---|---|
| EXPT | FBD_MATH | tag | EXPT structure |

Required/Default values: (not documented on page)

#### Description

The XPY instruction takes Source A (X) to the power of Source B (Y) and stores the result in the Destination. If Source A (X) is negative, Source B (Y) must be a non-fractional value or a minor fault will occur.

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A. |
| Rung-condition-in is false. | Set Rung-condition-out to Rung-condition-in. |
| Rung-condition-in is true. | Set Rung-condition-out to Rung-condition-in.<br>Dest = value of Source X to the power of Source Y. |
| Postscan | N/A. |

**Function Block Diagram**
FBD Block
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| EnableIn is false | Set EnableOut to EnableIn. |
| EnableIn is true | Dest = value of Source X to the power of Source Y.<br>If overflow occurs<br>Clear EnableOut to false.<br>else<br>Set EnableOut to true. |
| Instruction first scan | N/A |
| Instruction first run | N/A |
| Postscan | N/A |

#### Affects Math Status Flags

Yes

#### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `EXPT(Source A, Source B, Dest)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### LN — Natural Log (LN)

- **Category:** Advanced Math Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\advanced-math-instructions\ln.txt

#### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structure operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
There are data conversion rules for mixing numeric data types within an instruction. See Data conversions.
**Ladder Diagram**
| Operand | Data Type<br>CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Format | Description |
|---|---|---|---|---|
| Source | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | Immediate<br>tag | Find the natural log of this value. |
| Destination | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | tag | Tag to store the result of the instruction. |

**Function Block Diagram**
FBD Block
| Operand | Data Type | Format | Description |
|---|---|---|---|
| LN | FBD_MATH_ADVANCED | tag | LN structure |

Required/Default values: (not documented on page)

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in. |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in.<br>Dest = value of natural log of the Source. |
| Postscan | N/A |

**Function Block Diagram**
FBD Block
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| EnableIn is false | Set EnableOut to EnableIn. |
| EnableIn is true | Dest = value of natural log of the Source.<br>If overflow occurs<br>Clear EnableOut to false.<br>else<br>Set EnableOut to true. |
| Instruction first scan | N/A |
| Instruction first run | N/A |
| Postscan | N/A |

FBD Function
TIP: FBD Function is applicable to CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers only.
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Normal Scan | Dest = value of natural log of the Source |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A |

#### Affects Math Status Flags

Yes

#### Major/Minor Faults

None specific to this instruction. See Index through arrays for array-indexing faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `LN(Source, Destination)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### LOG — Log Base 10 (LOG)

- **Category:** Advanced Math Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\advanced-math-instructions\log.txt

#### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structure operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
There are data conversion rules for mixing numeric data types within an instruction. See Data conversions.
**Ladder Diagram**
| Operand | Data Type<br>CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Format | Description |
|---|---|---|---|---|
| Source | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | Immediate<br>tag | Value for which the instruction finds the log. |
| Destination | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | tag | Tag to store the result of the instruction. |

**Function Block Diagram**
FBD Block
| Operand | Type | Format | Description |
|---|---|---|---|
| LOG | FBD_MATH_ADVANCED | tag | LOG structure |

Required/Default values: (not documented on page)

#### Description

The LOG instruction takes the log base 10 of the Source and stores the result in the Destination. The Source must be greater than zero or a minor fault will occur.

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in. |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in.<br>Dest = value of log base 10 of the Source. |
| Postscan | N/A. |

**Function Block Diagram**
FBD Block
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| EnableIn is false. | Set EnableOut to EnableIn. |
| EnableIn is true | Dest = value of natural log of the Source.<br>If overflow occurs<br>Clear EnableOut to false.<br>else<br>Set EnableOut to true. |
| Instruction first scan | N/A |
| Instruction first run | N/A |
| Postscan | N/A |

FBD Function
TIP: FBD Function is applicable to CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers only.
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Normal Scan | Dest = value of log base 10 of the Source. |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A |

#### Affects Math Status Flags

Yes

#### Major/Minor Faults

None specific to this instruction. See Index through arrays for array-indexing faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `LOG(Source, Destination)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)



## Array (File)/Shift Instructions

Use the array (file)/shift instructions to modify the location of data within arrays.

### BSL — Bit Shift Left (BSL)

- **Category:** Array (File)/Shift Instructions
- **Languages:** Ladder Diagram
- **Source:** docs\raw-help\array--file--shift-instructions\bit-shift-left--bsl-.txt

#### Operands

**Ladder Diagram**
| Operand | Type | Format | Description |
|---|---|---|---|
| Array | DINT ARRAY | tag | Array to modify<br>specify the first element where to begin the shift |
| Control | CONTROL | tag | Control structure for the operation |
| Source Bit | BOOL | tag | Bit to shift into the vacated position. |
| Length | DINT | immediate | Number of bits in the array to shift |

Required/Default values: (not documented on page)

#### Structure members / status bits

**CONTROL Structure**
| Mnemonic | Data Type | Description |
|---|---|---|
| .EN | BOOL | The enable bit indicates the BSL instruction is enabled. |
| .DN | BOOL | The done bit is set to indicate that bits shifted one position to the left. |
| .UL | BOOL | The unload bit is the instruction’s output. The .UL bit stores the status of the bit that was shifted out of the range of bits. |
| .ER | BOOL | The error bit is set when .LEN < 0. |
| .LEN | DINT | The length specifies the number of array bits to shift. |

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | The .EN bit is cleared to false.<br>The .DN bit is cleared to false.<br>The .ER bit is cleared to false.<br>The .POS value is cleared |
| Rung-condition-in is false | The .EN bit is cleared to false.<br>The .DN bit is cleared to false.<br>The .ER bit is cleared to false.<br>The .POS value is cleared. |
| Rung-condition-in is true | See BSL Flow Chart (True). |
| Postscan | N/A |

BSL Flow Chart (True)
#### Affects Math Status Flags

No

#### Major/Minor Faults

A Major Fault Occurs If
| Fault Type | Fault Code | — |
|---|---|---|

The LEN exceeds the size of the array
4
20
See Common Attributes for operand related faults.
#### Example 1

When enabled, the BSL instruction starts at bit 0 in array_dint[0]. The instruction unloads array_dint[0].9 into the .UL bit, shifts the remaining bits, and loads input_1 into array_dint[0].0. The remaining bits (10-31) are invalid.
Ladder Diagram
Example 2:
When enabled, the BSL instruction starts at bit 0 in array_dint[0]. The instruction unloads array_dint[1].25 into the .UL bit, shifts the remaining bits, and loads input_1 into array_dint[0].0. The remaining bits (31-26 in array_dint[1]) are invalid.

#### L5K / ladder text form

Operand order (L5K-style positional form): `BSL(Array, Control, Source Bit, Length)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### BSR — Bit Shift Right (BSR)

- **Category:** Array (File)/Shift Instructions
- **Languages:** Ladder Diagram
- **Source:** docs\raw-help\array--file--shift-instructions\bit-shift-right--bsr-.txt

#### Operands

There are data conversion rules for mixed data types within an instruction. See Data Conversion.
**Ladder Diagram**
| Operand | Data Type | Format | Description |
|---|---|---|---|
| Array | DINT ARRAY | tag | Array to modify<br>specify the first element to be shifted. |
| Control | CONTROL | tag | Control structure for the operation |
| Source Bit | BOOL | tag | Bit to load into the vacated position. |
| Length | DINT | immediate | Number of bits in the array to shift |

Required/Default values: (not documented on page)

#### Structure members / status bits

**CONTROL Structure**
| Mnemonic | Data Type | Description |
|---|---|---|
| .EN | BOOL | The enable bit indicates the BSR instruction is enabled. |
| .DN | BOOL | The done bit is set to indicate that bits shifted one position to the right. |
| .UL | BOOL | The unload bit is the instruction’s output. The .UL bit stores the status of the bit that was shifted out of the range of bits. |
| .ER | BOOL | The error bit is set when .LEN < 0. |
| .LEN | DINT | The length specifies the number of array bits to shift. |

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | The .EN bit is cleared to false.<br>The .DN bit is cleared to false.<br>The .ER bit is cleared to false.<br>The .POS value is cleared. |
| Rung-condition-in is false | The .EN bit is cleared to false.<br>The .DN bit is cleared to false.<br>The .ER bit is cleared to false.<br>The .POS value is cleared. |
| Rung-condition-in is true | See the following BSR Flow Chart (True) |
| Postscan | N/A |

BSR Flow Chart (True)
#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Index through arrays for array-indexing faults.
#### Example 1

When enabled, the BSR instruction copies array_dint[0].0 to the .UL bit, shifts 0-9 to the right, and loads the input_1 into array_dint[0].9. The remaining bits (10-31) are invalid, which indicates the bits may not be modified.
Ladder Diagram

#### Example 2

When enabled, the BSR instruction copies array_dint[0].0 to the .UL bit, shifts 0-9 to the right, and loads the input_1 into array_dint[1].25.. The remaining bits (31-26 in dint_array[1]) are invalid, which indicates that the bits may not be modified. Note how array_dint[1].0 shifts across words into array_dint[0].31.
Ladder Diagram

#### L5K / ladder text form

Operand order (L5K-style positional form): `BSR(Array, Control, Source Bit, Length)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### FFL — FIFO Load (FFL)

- **Category:** Array (File)/Shift Instructions
- **Languages:** Ladder Diagram
- **Source:** docs\raw-help\array--file--shift-instructions\fifo-load--ffl-.txt

#### Operands

Conversion only occurs if the type of the source operand does not match the type of the FIFO.
**Ladder Diagram**
| Operand | Type | Format | Description |
|---|---|---|---|
| Source | SINT<br>INT<br>DINT<br>REAL<br>String type<br>structure | immediate<br>tag | Data to be stored in the FIFO |
| FIFO | SINT<br>INT<br>DINT<br>REAL<br>String type<br>structure | array tag | FIFO to modify<br>Specify the first element of the FIFO |
| Control | CONTROL | tag | Control structure for the operation<br>Typically use the same CONTROL as the associated FFU |
| Length | DINT | immediate | Maximum number of elements the FIFO can hold at one time |
| Position | DINT | immediate | Next location in the FIFO where the instruction loads data<br>initial value is typically 0 |

Required/Default values: (not documented on page)

#### Structure members / status bits

**CONTROL Structure**
| Mnemonic | Data Type | Description |
|---|---|---|
| .EN | BOOL | The enable bit indicates the FFL instruction is enabled. |
| .DN | BOOL | The done bit is set to indicate that the FIFO is full. The .DN bit inhibits loading the FIFO until .POS < .LEN. |
| .EM | BOOL | The empty bit indicates the FIFO is empty. If .LEN is < or = to 0 or .POS < 0, the .EM bit and .DN bits are set. |
| .LEN | DINT | The length word specifies the maximum number of elements in the FIFO. |
| .POS | DINT | The position word identifies the location in the FIFO where the instruction loads the next value. |

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | See the FFL Flow Chart (Prescan). |
| Rung-condition-in is false | See FFL Flow Chart (False) |
| Rung-condition-in is true | See FFL Flow Chart (True) |
| Postscan | N/A<br>FFL Flow Chart (Prescan) |

FFL Flow Chart (False)
FFL Flow Chart (True)
#### Affects Math Status Flags

No

#### Major/Minor Faults

A major fault will occur if:
| Fault Type | Fault Code | — |
|---|---|---|

The (starting element + .POS) is past the end of FIFO array
4
20
See Common Attributes for operand-related faults.
#### Example 1

Ladder Diagram

#### Example 2

Source array is STRING array or Structure array.
Ladder Diagram

#### Example 3

Data type of source mismatch data type of FIFO array.
Ladder Diagram

#### L5K / ladder text form

Operand order (L5K-style positional form): `FFL(Source, FIFO, Control, Length, Position)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### FFU — FIFO Unload (FFU)

- **Category:** Array (File)/Shift Instructions
- **Languages:** Ladder Diagram
- **Source:** docs\raw-help\array--file--shift-instructions\fifo-unload--ffu-.txt

#### Operands

There are data conversion rules for mixed data types within an instruction.
**Ladder Diagram**
| Operand | Type | Format | Description |
|---|---|---|---|
| FIFO | SINT<br>INT<br>DINT<br>REAL<br>String type<br>structure | array tag | FIFO to modify<br>Specify the first element of the FIFO<br>Do Not use CONTROL.POS in the subscript |
| Destination | SINT<br>INT<br>DINT<br>REAL<br>String type<br>structure | tag | Value unloaded from the FIFO. |
| Control | CONTROL | tag | Control structure for the operation<br>typically use the same CONTROL as the associated FFL |
| Length | DINT | immediate | Maximum number of elements the FIFO can hold at one time |
| Position | DINT | immediate | Next location in the FIFO where the instruction loads data<br>initial value is typically 0 |

Required/Default values: (not documented on page)

#### Structure members / status bits

**CONTROL Structure**
| Mnemonic | Data Type | Description |
|---|---|---|
| .EU | BOOL | The enable unload bit indicates the FFU instruction is enabled. The .EU bit is set to prevent a false unload when the prescan begins. |
| .DN | BOOL | The done bit is set to indicate that the FIFO is full (.POS = .LEN). |
| .EM | BOOL | The empty bit indicates the FIFO is empty. If .LEN is , or = to 0 or .POS < 0, the .EM bit and .DN bits are set. |
| .LEN | DINT | The length specifies the maximum number of elements in the FIFO. |
| .POS | DINT | The position identifies the end of the data that has been loaded into the FIFO. |

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition / State | Action Taken |
|---|---|
| Prescan | See FFU Flow Chart (Prescan). |
| Rung-condition-in is false | See FFL Flow Chart (False). |
| Rung-condition-in is true | See FFU Flow Chart (True) |
| Postscan | N/A<br>FFU Flow Chart (Prescan) |

FFL Flow Chart (False)
FFU Flow Chart (True)
#### Affects Math Status Flags

No

#### Major/Minor Faults

A major fault will occur if:
| Fault Type | Fault Code | — |
|---|---|---|

The specified Length is past the end of FIFO array
4
20
See Common Attributes for operand-related faults.
#### Example 1

Ladder Diagram

#### Example 2

Destination array is STRING array or Structure array
Ladder Diagram

#### Example 3

Data type of FIFO source array mismatch data type of destination array
Ladder Diagram

#### L5K / ladder text form

Operand order (L5K-style positional form): `FFU(FIFO, Destination, Control, Length, Position)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### LFL — LIFO Load (LFL)

- **Category:** Array (File)/Shift Instructions
- **Languages:** Ladder Diagram
- **Source:** docs\raw-help\array--file--shift-instructions\lifo-load--lfl-.txt

#### Operands

There are data conversion rules for mixed data types within an instruction.
**Ladder Diagram**
| Operand | Type | Format | Description |
|---|---|---|---|
| Source | SINT<br>INT<br>DINT<br>REAL<br>String type<br>structure | immediate<br>tag | Data to be stored in the LIFO. |
| LIFO | SINT<br>INT<br>DINT<br>REAL<br>String type<br>structure | array tag | LIFO to modify<br>Specify the first element of the LIFO |
| Control | CONTROL | tag | Control structure for the operation<br>Typically use the same CONTROL as the associated LFU |
| Length | DINT | immediate | Maximum number of elements the LIFO can hold at one time |
| Position | DINT | immediate | Next location in the LIFO where the instruction loads data<br>Initial value is typically 0 |

Required/Default values: (not documented on page)

#### Structure members / status bits

**CONTROL Structure**
| Mnemonic | Data Type | Description |
|---|---|---|
| .EN | BOOL | The enable bit indicates the LFL instruction is enabled. |
| .DN | BOOL | The done bit is set to indicate that the LIFO is full (.POS = .LEN). The .DN bit inhibits loading the LIFO until .POS < .LEN. |
| .EM | BOOL | The empty bit indicates the LIFO is empty. If .LEN < or = to 0 or .POS < 0, the .EM bit and .DN bits are set. |
| .LEN | DINT | The length specifies the maximum number of elements the LIFO can hold at one time. |
| .POS | DINT | The position identifies the location in the LIFO where the instruction will load the next value. |

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | See LFL Flow Chart (Prescan) |
| Rung-condition-in is false | See LFL Flow Chart (False) |
| Rung-condition-in is true | See LFL Flow Chart (True) |
| Postscan | N/A.<br>LFL Flow Chart (Prescan) |

LFL Flow Chart (False)
LFL Flow Chart (True)
#### Affects Math Status Flags

No

#### Major/Minor Faults

A major fault will occur if:
| Fault Type | Fault Code | — |
|---|---|---|

If (starting element + .POS) is past the end of LIFO array
4
20
See Common Attributes for operand-related faults.
#### Example 1

Ladder Diagram

#### Example 2

Source array is STRING array or Structure array.
Ladder Diagram

#### Example 3

Data type of source mismatch data type of LIFO array.
Ladder Diagram

#### L5K / ladder text form

Operand order (L5K-style positional form): `LFL(Source, LIFO, Control, Length, Position)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### LFU — LIFO Unload (LFU)

- **Category:** Array (File)/Shift Instructions
- **Languages:** Ladder Diagram
- **Source:** docs\raw-help\array--file--shift-instructions\lifo-unload--lfu-.txt

#### Operands

There are data conversion rules for mixed data types within an instruction.
**Ladder Diagram**
| Operand | Type | Format | Description |
|---|---|---|---|
| LIFO | SINT<br>INT<br>DINT<br>REAL<br>String type<br>structure | array tag | LIFO to modify<br>Specify the first element of the LIFO<br>Not use CONTROL.POS in the subscript |
| Destination | SINT<br>INT<br>DINT<br>REAL<br>String type<br>structure | tag | Value unloaded from the LIFO. |
| Control | CONTROL | tag | Control structure for the operation<br>Typically use the same CONTROL as the associated LFL. |
| Length | DINT | immediate | Maximum number of elements the LIFO can hold at one time |
| Position | DINT | immediate | Next location in the LIFO where the instruction unloads data<br>Initial value is typically 0 |

Required/Default values: (not documented on page)

#### Structure members / status bits

**CONTROL Structure**
| Mnemonic | Data Type | Description |
|---|---|---|
| .EU | BOOL | The enable bit indicates the LFU instruction is enabled. |
| .DN | BOOL | The done bit is set to indicate that the LIFO is full (.POS = .LEN). |
| .EM | BOOL | The empty bit indicates the LIFO is empty. If .LEN < or = to 0 or .POS < 0, both the .EM bit and .DN bit are set. |
| .LEN | DINT | The length specifies the maximum number of elements the LIFO can hold at one time. |
| .POS | DINT | The position identifies the end of the data that has been loaded into the LIFO. |

#### Description

(not documented on page)

#### Execution

All conditions occur only during Normal Scan mode
**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | See LFU Flow Chart (Prescan) |
| Rung-condition-in is false | See LFU Flow Chart (False) |
| Rung-condition-in is true | See LFU Flow Chart (True) |
| Postscan | N/A<br>LFU Flow Chart (Prescan) |

LFU Flow Chart (False)
LFU Flow Chart (True)
#### Affects Math Status Flags

No

#### Major/Minor Faults

A major fault will occur if:
| Fault Type | Fault Code | — |
|---|---|---|

If the specified Length is past the end of LIFO array
4
20
See Common Attributes for operand-related faults.
#### Example 1

Ladder Diagram

#### Example 2

Destination array is STRING array or Structure array
Ladder Diagram

#### Example 3

Data type of LIFO source array mismatch data type of destination array
Ladder Diagram

#### L5K / ladder text form

Operand order (L5K-style positional form): `LFU(LIFO, Destination, Control, Length, Position)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)



## Array File-Misc Instructions

The file/miscellaneous instructions operate on arrays of data.

### AVE — File Average (AVE)

- **Category:** Array File-Misc Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block, Structured Text)
- **Source:** docs\raw-help\array-file-misc-instructions\file-average-ave.txt

#### Operands

There are data conversion rules for mixed data types within an instruction. See Data Conversion.
**Ladder Diagram**
| Operand | Type | Format | Description |
|---|---|---|---|
| Array Tag | SINT<br>INT<br>DINT<br>REAL | tag | Find the average of the values in this array<br>specify the first element of the group of elements to average<br>Do not use CONTROL.POS in the subscript |
| Dimension to vary | DINT | immediate<br>(0, 1, 2) | Which dimension to use<br>the order of the dimensions is: array[0,1,2] |
| Destination | SINT<br>INT<br>DINT<br>REAL | tag | Result of the operation |
| Control | CONTROL | tag | Control structure for the operation |
| Length | DINT | immediate | Number of elements of the array to average |
| Position | DINT | immediate | Offset into the specified array which identifies the current element that the instruction is accessing.<br>initial value is typically 0<br>Length and Position (corresponding to .LEN and .POS in the control tag) are pseudo-operands. For details, see Pseudo-operand initialization. |

Required/Default values: (not documented on page)

> Length and Position (corresponding to .LEN and .POS in the control tag) are pseudo-operands. For details, see Pseudo-operand initialization.

#### Description

The AVE instruction calculates the average of a set of values.
IMPORTANT: Make sure the Length does not cause the instruction to exceed the specified Dimension to vary. If this happens, the destination will be incorrect. For more information, see Viewing an Array as a Block of Memory.
If an overflow occurs during expression evaluation, the instructions reads past the end of an array, the instruction sets the ER bit and stops execution

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | The .EN bit is cleared.<br>The .DN bit is cleared.<br>If .ER bit is zero during prescan, all the control bits (.DN, .EN, .EU, .EM, .UL, .IN and .FD) will be cleared to zero. |
| Rung-condition-in is false. | See AVE Flow Chart (False) |
| Rung-condition-in is true. | The AVE instruction calculates the average by adding all the specified elements in the array and dividing by the number of elements. |
| Postscan | N/A. |

AVE Flow Chart (False)
#### Affects Math Status Flags

Yes

#### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand related faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `AVE(Array Tag, Dimension to vary, Destination, Control, Length, Position)`
Pseudo-operands: see the note under Operands (PRE/ACC-style pseudo-operands map to structure members).
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### COP / CPS — Copy (COP) - Synchronous Copy (CPS)

- **Category:** Array File-Misc Instructions
- **Languages:** Ladder Diagram, Structured Text (NOT available in: Function Block)
- **Source:** docs\raw-help\array-file-misc-instructions\copy-synchronous-copy-file--cps-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, CompactLogix 5380, CompactLogix 5480, and ControlLogix 5580 controllers. Controller differences are noted where applicable

#### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structure operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
**Ladder Diagram**
| Operand | CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers<br>Data Type | CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers<br>Data Type | Format | Description |
|---|---|---|---|---|
| Source | SINT<br>INT<br>DINT<br>LINT<br>REAL<br>String type<br>structure | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL<br>String type<br>structure | tag | Initial element to copy.<br>For controllers that support the REF_TO motion data types, the supported axis operand type can be replaced by an equivalent REF_TO type. The Reference (REF) Instruction associates a reference with an axis or coordinate system concrete tag. |
| Dest | SINT<br>INT<br>DINT<br>LINT<br>REAL<br>String type<br>structure | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL<br>String type<br>structure | tag | Initial element to be overwritten by the Source |
| Length | SINT<br>INT<br>DINT | SINT<br>INT<br>DINT | immediate<br>tag | Number of Destination elements to copy |

**Structured Text**
| Operand | CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers<br>Data Type | CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers<br>Data Type | Format | Description |
|---|---|---|---|---|
| Source | SINT<br>INT<br>DINT<br>LINT<br>REAL<br>String type<br>structure | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL<br>String type<br>structure<br>REF_TO_AXIS_VIRTUAL<br>REF_TO_AXIS_CONSUMED<br>REF_TO_AXIS_GENERIC_DRIVE<br>REF_TO_AXIS_SERVO<br>REF_TO_AXIS_SERVO_DRIVE<br>REF_TO_AXIS_CIP_DRIVE | tag | Initial element to copy |
| Dest | SINT<br>INT<br>DINT<br>LINT<br>REAL<br>String type<br>structure | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL<br>String type<br>structure | tag | Initial element to be overwritten by the Source |
| Length | SINT<br>INT<br>DINT | SINT<br>INT<br>DINT | immediate<br>tag | Number of Destination elements to copy<br>See Structured Text Syntax for more information on the syntax of expressions within structured text. |

Required/Default values: (not documented on page)

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in. |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in.<br>The instruction copies the data. |
| Postscan | N/A |

**Structured Text**
| Condition/State | Action Taken |
|---|---|
| Prescan | See Prescan in the Ladder Diagram table |
| Normal execution | See Rung-condition-in is true in Ladder Diagram table. |

Postscan
See Postscan in the Ladder Diagram table.
During execution of the COP and CPS instructions, other controller actions may try to interrupt the copy operation and change the source:
If the source or destination is:
And need to:
Then select:
Notes
produced tag
consumed tag
I/O data
data that another task can overwrite
non-atomic tag that is written to by a remote device
Prevent the source data from changing during the copy operation
CPS
Tasks that attempt to interrupt a CPS instruction are delayed until the instruction is done.
To estimate the execution time of the CPS instruction, refer to the ControlLogix System User Manual, publication 1756-UM001.
Use interlock application code to ensure a remote client is not updating the source while the CPS instruction is executing.
Allow the source data to change during the copy operation
COP
None of the above
--------------->
COP
The COP and CPS instructions operate on contiguous memory and perform a straight byte-to-byte memory copy.
When the Source and Dest are different data types the number of bytes copied equals the smaller of:
Requested amount equals Length x (the number of bytes in a destination element)
The number of bytes in the destination tag
For
Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, or GuardLogix 5580 controller
s: the number of bytes in the source tag
TIP: The end of the destination or source tag is defined as the last byte of the base tag. If the tag is a structure, the end of the tag is the last byte of the last element of the structure. This means the COP and CPS instruction could write past the end of a member array but will never write past the end of the base tag.
IMPORTANT: Test and confirm that the instruction does not change data that it should not change.
#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `COP(Source, Dest, Length)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### FAL — File Arithmetic and Logic (FAL)

- **Category:** Array File-Misc Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block, Structured Text)
- **Source:** docs\raw-help\array-file-misc-instructions\file-arithmetic_logic-fal.txt

#### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structure operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
There are data conversion rules for mixing numeric data types within an instruction. See Data Conversions.
**Ladder Diagram**
| Operand | Data Type<br>CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Format | Description |
|---|---|---|---|---|
| Control | CONTROL | CONTROL | Tag | Control structure for the operation |
| Length | DINT | DINT | Immediate | This represents the CONTROL structure .LEN |
| Position | DINT | DINT | Immediate | This represents the CONTROL structure .POS |
| Mode | DINT | DINT | Immediate | Shows how to distribute the operation.<br>Select INC, ALL, or enter number in the range of 1 to 2147483647 |
| Expression | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | Immediate<br>Tag | An expression consisting of tags and/or immediate values separated by operators. |
| Destination | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | Tag | The value of the Expression will be stored in destination.<br>Length and Position (corresponding to .LEN and .POS in the control tag) are pseudo-operands. For details, see Pseudo-operand initialization. |

Required/Default values: (not documented on page)

> Length and Position (corresponding to .LEN and .POS in the control tag) are pseudo-operands. For details, see Pseudo-operand initialization.

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition / State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in.<br>See FAL Flow Chart (Rung-condition-out is False) |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in.<br>See FAL Flow Chart (Rung-condition-out is True) |
| Postscan | N/A<br>FAL Flow Chart (Rung-condition-out is False)<br>FAL Flow Chart (Rung-condition-out is True)<br>FAL Flow Chart (All Mode)<br>FAL Flow Chart (Numerical Mode)<br>FAL Flow Chart (Incremental Mode) |

#### Affects Math Status Flags

No

#### Major/Minor Faults

A major fault will occur if:
| Fault type | Fault code | — |
|---|---|---|

.POS < 0 or .LEN < 0
4
21
See Index Through Arrays for array-indexing faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `FAL(Control, Length, Position, Mode, Expression, Destination)`
Pseudo-operands: see the note under Operands (PRE/ACC-style pseudo-operands map to structure members).
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### FLL — File Fill (FLL)

- **Category:** Array File-Misc Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block, Structured Text)
- **Source:** docs\raw-help\array-file-misc-instructions\file-fill-fll.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, CompactLogix 5380, CompactLogix 5480, and ControlLogix 5580 controllers. Controller differences are noted where applicable

#### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structure operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
There are data conversion rules for mixing numeric data types within an instruction. See Data Conversions.
**Ladder Diagram**
| Operand | Data Type | Format | Description |
|---|---|---|---|
| Source | SINT<br>INT<br>DINT<br>REAL | immediate<br>tag | Element to copy |
| Destination | SINT<br>INT<br>DINT<br>REAL<br>structure | tag | Initial element to be overwritten by the Source. |

Length
DINT
INT
SINT
immediate
tag
Number of destination elements to fill.
The number of bytes filled is the smaller of:
Requested amount = Length x (number of bytes in a destination element)
The number of bytes in the destination tag
TIP: The end of the destination tag is defined as the last byte of the base tag. If the tag is a structure, the end of the tag is the last byte of the last element of the structure. This means the FLL instruction could write past the end of a member array, but will never write past the end of the base tag. Test and confirm that the FLL instruction does not change data that should not be changed.
For best results, the Source and Destination should be the same type. Use FLL to fill a structure with a constant, such as 0s.
If initializing a structure, be sure to have one instance containing the initial values, and use COP to replicate it. FLL can be used, for example, zero out the entire structure.
If the Source is:
And the Destination is:
The Source is converted to:
SINT, INT, DINT, or REAL
SINT
SINT
SINT, INT, DINT, or REAL
INT
INT
SINT, INT, DINT, or REAL
DINT
DINT
SINT, INT, DINT, or REAL
REAL
REAL
Conversion from larger integers to smaller integers will result in truncation (the high bits are discarded). Once the source is converted, it is written to the destination N times, where N = byte count. Sign extension results when converting from smaller integers to larger integers. REAL numbers will be rounded when converted to integers.
Required/Default values: (not documented on page)

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | N/A |
| Rung-condition-in is true | The instruction fills the memory. |
| Postscan | N/A |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Index through arrays  for array-indexing faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `FLL(Source, Destination)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### FSC — File Search and Compare (FSC)

- **Category:** Array File-Misc Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block, Structured Text)
- **Source:** docs\raw-help\array-file-misc-instructions\file-search-and-compare-fsc.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, CompactLogix 5380, CompactLogix 5480, and ControlLogix 5580 controllers. Controller differences are noted where applicable

#### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structure operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
There are data conversion rules for mixing numeric data types within an instruction. See Data conversions.
**Ladder Diagram**
| Operand | Data Type<br>CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Format | Description |
|---|---|---|---|---|
| Control | CONTROL | CONTROL | Tag | Control structure for the operation |
| Length | DINT | DINT | Immediate | This represents the CONTROL structure .LEN |
| Position | DINT | DINT | Immediate | This represents the CONTROL structure .POS |
| Mode | DINT | DINT | Immediate | Shows how to distribute the operation.<br>Select INC, ALL, or enter number in the range of 1 to 2147483647 |
| Expression | SINT<br>INT<br>DINT<br>REAL<br>STRING | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL<br>String type | Immediate<br>Tag | An expression consisting of tags and/or immediate values separated by operators<br>Length and Position (corresponding to .LEN and .POS in the control tag) are pseudo-operands. For details, see Pseudo-operand initialization. |

Required/Default values: (not documented on page)

> Length and Position (corresponding to .LEN and .POS in the control tag) are pseudo-operands. For details, see Pseudo-operand initialization.

#### Description

When the EnableIn of the FSC instruction transitions from false to true, the expression is evaluated over the specified mode of iteration.
If the evaluation result is true, the instruction sets the .FD bit, and the .POS value reflects the array position where the instruction found the true comparison. The instruction sets the .IN bit to prevent further iteration.
Select Mode of Operation
For FSC instructions, the mode tells the controller how to distribute the array operation.
If you want to:
Select this mode:
Operate on all of the specified elements in an array before continuing on to the next instruction.
All
Distribute array operation over a number of scans.
Enter the number of elements to operate on per scan (1-2147483647).
Numerical
Manipulate one element of the array each time the EnableIn goes from false to true.
Incremental
All Mode
In All mode, all the specified elements in the array are operated on before continuing on to the next instruction. The operation begins when the instruction’s EnableIn goes from false to true. The position (.POS) value in the control structure points to the element in the array that the instruction is currently using. Operation stops under two conditions. When the .POS value equals or exceeds the .LEN value, AND when the expression evaluates to true.
The following timing diagram shows the relationship between status bits and instruction operation. When the instruction execution is complete, the .DN bit is true. The .DN bit, the .EN bit, and the .POS value are cleared when the EnableIn is false. Only then can another execution of the instruction be triggered by a false-to-true transition of EnableIn.
Numerical Mode
Numerical mode distributes the array operation over a number of scans. This mode is useful when working with non-time-critical data or large amounts of data. You enter the number of elements to operate on for each scan, which keeps scan time shorter.
Execution is triggered when the EnableIn goes from false to true. Once triggered, the instruction is executed each time it is scanned for the number of scans necessary to complete operating on the entire array. Once triggered, EnableIn can change repeatedly without interrupting execution of the instruction.
Avoid using the results of a file instruction operating in numerical mode until the .DN or .IN bit is true.
The following timing diagram shows the relationship between status bits and instruction operation. When the instruction execution is complete, the .DN bit is true.
If the EnableIn is true at completion, the .EN and .DN bit are true until the EnableIn goes false. When the EnableIn goes false, these bits are cleared and the .POS value is cleared.
If the EnableIn is false at completion, the .EN bit is cleared immediately. One scan after the .EN bit is cleared, the .DN bit and the .POS value are cleared.
Incremental Mode
Incremental mode manipulates one element of the array each time the instruction’s EnableIn goes from false to true.
The following timing diagram shows the relationship between status bits and instruction operation. Execution occurs only in a scan in which the EnableIn goes from false to true. Each time this occurs, only one element of the array is manipulated. If the EnableIn remains true for more than one scan, the instruction only executes during the first scan.
The .EN bit is set when rung-condition-in is true. The .DN bit is set when the last element in the array has been manipulated. When the last element has been manipulated and the rung-condition-in goes false, the .EN bit, the .DN bit, and the .POS value are cleared.
The difference between incremental mode and numerical mode at a rate of one element per scan is:
Numerical mode with any number of elements per scan requires only one false-to-true transition of the EnableIn to start execution. The instruction continues to execute the specified number of elements each scan until completion regardless of the state of the EnableIn.
Incremental mode requires the EnableIn to change from false to true to manipulate one element in the array.
Format expressions
For each operator that you use in an expression, you must provide one or two operands (tags or immediate values). Use the following table to format operators and operands within an expression.
For operators that operate on:
Use this format:

#### Execution

**Ladder Diagram**
| Condition / State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | See FSC Flow Chart (Rung-condition-out is False) |
| Rung-condition-in is true | See FSC Flow Chart (Rung-condition-out is True) |
| Postscan | N/A<br>FSC Flow Chart (Rung-condition-out is False)<br>FSC Flow Chart (Rung-condition-out is True)<br>FSC Flow Chart (FSC Common Subflow)<br>FSC Flow Chart (FSC Common Exception Subflow) |

#### Affects Math Status Flags

No

#### Major/Minor Faults

A major fault will occur if:
| Fault type | Fault code | — |
|---|---|---|

.POS < 0 or .LEN < 0
4
21
See Common Attributes for operand related faults. See Index Through Arrays for array-indexing faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `FSC(Control, Length, Position, Mode, Expression)`
Pseudo-operands: see the note under Operands (PRE/ACC-style pseudo-operands map to structure members).
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### SIZE — Size In Elements (SIZE)

- **Category:** Array File-Misc Instructions
- **Languages:** Ladder Diagram, Structured Text (NOT available in: Function Block)
- **Source:** docs\raw-help\array-file-misc-instructions\size-in-elements-size.txt
- **Applies to:** Controllers: Compact GuardLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, Compact GuardLogix 5480, and ControlLogix 5580 controllers

#### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structure operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
There are data conversion rules for mixing numeric data types within an instruction. See Data Conversions.
**Ladder Diagram**
| Operand | Data Type | Format | Description |
|---|---|---|---|
| Source | SINT<br>INT<br>DINT<br>REAL<br>structure<br>String type | Array tag | First element of the array on which the instruction is to operate<br>Tags that are not array are not accepted during verification |
| Dimension to Vary | DINT | immediate<br>(0, 1, 2) | Dimension to use: |
| For the size of: | Enter: |  |  |
| first dimension | 0 |  |  |
| second dimension | 1 |  |  |
| third dimension | 2 |  |  |
| Size | SINT<br>INT<br>DINT<br>REAL | tag | Tag to store the number of elements in the specified dimension of the array<br>See Structured Text Syntax for more information on the syntax of expressions within structured text. |

Required/Default values: (not documented on page)

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in. |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in.<br>The instruction executes. |
| Postscan | N/A |

**Structured Text**
| Condition/State | Action Taken |
|---|---|
| Prescan | See Prescan in the Ladder Diagram table |
| Normal execution | See rung-condition-in is true in Ladder Diagram table. |
| Postscan | See Postscan in the Ladder Diagram table. |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `SIZE(Source, Dimension to Vary, For the size of:, first dimension, second dimension, third dimension, Size)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### SRT — File Sort (SRT)

- **Category:** Array File-Misc Instructions
- **Languages:** Ladder Diagram, Structured Text (NOT available in: Function Block)
- **Source:** docs\raw-help\array-file-misc-instructions\file-sort-srt.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, CompactLogix 5380, CompactLogix 5480, and ControlLogix 5580 controllers. Controller differences are noted where applicable

#### Operands

**Ladder Diagram**
| Operand | Type | Format | Description |
|---|---|---|---|
| Array | SINT<br>INT<br>DINT<br>REAL | Array tag | array to sort<br>specify the first element of the group of elements to sort |
| Dimension to vary | DINT | Immediate<br>(0, 1, 2) | which dimension to use<br>the order of the dimensions is: array[0,1,2] |
| Control | CONTROL | Tag | control structure for the operation |
| Length | DINT | Immediate | number of elements of the array to sort |
| Position | DINT | Immediate | current element in the array<br>initial value is typically 0<br>Length and Position (corresponding to .LEN and .POS in the control tag) are pseudo-operands. For details, see Pseudo-operand initialization. |

**Structured Text**
| Operand | Type | Format | Description |
|---|---|---|---|
| Array | SINT<br>INT<br>DINT<br>REAL | Array tag | array to sort<br>specify the first element of the group of elements to sort |
| Dimension to vary | DINT | Immediate<br>(0, 1, 2) | which dimension to use<br>the order of the dimensions is: array[0,1,2] |
| Control | CONTROL | Tag | control structure for the operation |
| Length | DINT | Immediate | Number of elements of the array to sort.<br>The specified Length and Position values are accessed from the .LEN and .POS members of the CONTROL structure. |
| Position | DINT | Immediate | current element in the array<br>initial value is typically 0<br>The specified Length and Position values are accessed from the .LEN and .POS members of the CONTROL structure.<br>See Structured Text Syntax for more information on the syntax of expressions within structured text. |

Required/Default values: (not documented on page)

> Length and Position (corresponding to .LEN and .POS in the control tag) are pseudo-operands. For details, see Pseudo-operand initialization.

#### Description

The SRT instruction sorts a set of values in one dimension (Dim to vary) of the Array into ascending order.
IMPORTANT: You must test and confirm that the instruction does not change data that you don’t want it to change.
The SRT instruction operates on contiguous data memory. For the
CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers
only, the scope of the instruction is constrained by the base tag. The SRT instruction will not write data outside of the base tag but can cross member boundaries. If you specify an array that is a member of a structure, and the length exceeds the size of that array you must test and confirm that the SRT instruction does not change data you do not want changed.
In the
CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers
, the data is constrained by the specified member.
In this transitional instruction, the relay ladder toggles the rung-condition-in from false to true for the instruction to execute.

#### Execution

**Ladder Diagram**
| Condition / State | Action Taken |
|---|---|
| Prescan | N/A. |
| Rung-condition-in is false | .EN bit is cleared to false<br>.EN bit is cleared to false<br>.DN bit is cleared to false |
| Rung-condition-in is true | The instruction executes |
| Postscan | N/A. |

**Structured Text**
| Condition / State | Action Taken |
|---|---|
| Prescan | See Prescan in the Ladder Diagram table |
| Normal execution | Since this instruction requires a transition to execute it is executed false and then true. See the Ladder Diagram table for details. |
| Postscan | See Postscan in the Ladder Diagram table. |

#### Affects Math Status Flags

No

#### Major/Minor Faults

A major fault will occur if:
| Fault type | Fault code | — |
|---|---|---|
| .POS < 0 or .LEN < 0 | 4 | 21 |
| Dimension to vary > number of dimensions | 4 | 20 |

_(Leftmost column header not documented on page; rows list condition | fault type | fault code.)_

Length > end of array
4
20
See Common Attributes for operand related faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `SRT(Array, Dimension to vary, Control, Length, Position)`
Pseudo-operands: see the note under Operands (PRE/ACC-style pseudo-operands map to structure members).
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### STD — File Standard Deviation (STD)

- **Category:** Array File-Misc Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block, Structured Text)
- **Source:** docs\raw-help\array-file-misc-instructions\file-standard-deviation-std.txt

#### Operands

There are data conversion rules for mixed data types within an instruction. See Data Conversion.
**Ladder Diagram**
| Operand | Type | Format | Description |
|---|---|---|---|
| Array | SINT<br>INT<br>DINT<br>REAL | array tag | Find the standard deviation of the values in this array<br>specify the first element of the group of elements to use in calculating the standard deviation |
| Dimension to vary | DINT | immediate<br>(0, 1, 2) | which dimension to use<br>the order of the dimensions is: array[0,1,2] |
| Destination | REAL | tag | result of the operation |
| Control | CONTROL | tag | Control structure for the operation |
| Length | DINT | immediate | number of elements of the array to use in calculating the standard deviation |
| Position | DINT | immediate | Offset into the specified array which identifies the current element that the instruction is accessing.<br>initial value is typically 0<br>Length and Position (corresponding to .LEN and .POS in the control tag) are pseudo-operands. For details, see Pseudo-operand initialization. |

Required/Default values: (not documented on page)

> Length and Position (corresponding to .LEN and .POS in the control tag) are pseudo-operands. For details, see Pseudo-operand initialization.

#### Description

The standard deviation is calculated according to this formula:
Where:
start = dimension-to-vary subscript of the array operand
xi = variable element in the array
N = number of specified elements in the array
AVE = 
IMPORTANT: Make sure the Length does not cause the instruction to exceed the specified Dimension to vary. If this happens, the Destination will be incorrect.
If an overflow occurs during expression evaluation or if the instructions reads past the end of an array, the instruction sets the ER bit and stops execution.

#### Execution

**Ladder Diagram**
| Condition / State | Action Taken |
|---|---|
| Prescan | The .EN bit is cleared.<br>The .DN bit is cleared.<br>The .ER bit is cleared. |
| Rung-condition-in is false | The .EN bit is cleared.<br>The .ER bit is cleared.<br>The .DN bit is cleared.<br>The .POS value is cleared.<br>The rung-condition-out is false. |
| Rung-condition-in is true | Internally, the instruction uses a FAL instruction to calculate the average:<br>Expression = standard deviation calculation<br>Mode = ALL |
| Postscan | N/A. |

#### Affects Math Status Flags

Yes

#### Major/Minor Faults

A major fault will occur if:
| Fault type | Fault code | — |
|---|---|---|
| .POS < 0 or .LEN < 0 | 4 | 21 |

_(Leftmost column header not documented on page; rows list condition | fault type | fault code.)_

Dimension to vary > number of dimensions
4
20
See Common Attributes for operand-related faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `STD(Array, Dimension to vary, Destination, Control, Length, Position)`
Pseudo-operands: see the note under Operands (PRE/ACC-style pseudo-operands map to structure members).
(L5K text form is not documented on the help page; operand order taken from the operand table.)

#### Related / reference pages (compact index)

#### FSC — All Mode Flow Chart-FSC

- (no summary)
- Full page text: `docs\raw-help\array-file-misc-instructions\all-mode-flow-chart-fsc.txt`

#### TAG — Array Tag

- When you enter an array tag, make sure to specify the first element of the array to manipulate.
- Full page text: `docs\raw-help\array-file-misc-instructions\array-tag.txt`

#### FSC — Incremental Mode Flow Chart-FSC

- (no summary)
- Full page text: `docs\raw-help\array-file-misc-instructions\incremental-mode-flow-chart-fsc.txt`

#### MODE — Incremental Mode

- Incremental mode manipulates one element of the array each time the instruction’s rung-condition-in goes from false to true.
- Full page text: `docs\raw-help\array-file-misc-instructions\incremental-mode.txt`

#### FSC — Numeric Mode Flow Chart-FSC

- (no summary)
- Full page text: `docs\raw-help\array-file-misc-instructions\numeric-mode-flow-chart-fsc.txt`

#### MODE — Numerical Mode

- Numerical mode distributes the array operation over a number of scans.
- Full page text: `docs\raw-help\array-file-misc-instructions\numerical-mode.txt`

#### DEVIATION — Standard Deviation

- The standard deviation is calculated according to this formula:
- Full page text: `docs\raw-help\array-file-misc-instructions\standard-deviation.txt`



## ASCII Conversion Instructions

Use the ASCII conversion instructions to convert data to or from strings of ASCII characters.

### DTOS — DINT to String-DTOS

- **Category:** ASCII Conversion Instructions
- **Languages:** Ladder Diagram, Structured Text (NOT available in: Function Block)
- **Source:** docs\raw-help\ascii-conversion-instructions\dint-to-string-dtos.txt
- **Applies to:** This information applies to the CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

Ladder Diagram and Structured Text
| Operand | Type | Format | Description | Notes |
|---|---|---|---|---|
| Source | SINT<br>INT<br>DINT<br>REAL | Tag | The tag that contains the value | If the Source is a REAL, the instruction converts it to a DINT value. |
| Destination | String type | Tag | The tag to store the integer value | String types are:<br>default STRING data type<br>any new string type you create |

Required/Default values: (not documented on page)

#### Description

The DTOS instruction converts the Source to a string of ASCII characters and places the result in the Destination.

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | N/A |
| Rung-condition-in is true | The instruction executes. |
| Postscan | N/A |

**Structured Text**
| Condition | Action |
|---|---|
| Prescan | See Prescan in the preceding Ladder Diagram table |
| Normal execution | See rung-condition-in is true in the preceding Ladder Diagram table. |
| Postscan | See Postscan in the preceding Ladder Diagram table |

#### Affects Math Status Flags

No

#### Major/Minor Faults

Type
Code
Cause
Recovery Method
4
51
The LEN value of the string tag is greater than the DATA size of the string tag.
Check that no instruction is writing to the LEN member of the string type tag.
In the LEN value, enter the number of characters that the string contains.
4
52
The output string is larger than the destination.
Create a new string type that is large enough for the output string. Use the new string type as the data type for the destination.
See Common Attributes for operand-related faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `DTOS(Source, Destination)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### LOWER — Lower Case-LOWER

- **Category:** ASCII Conversion Instructions
- **Languages:** Ladder Diagram, Structured Text (NOT available in: Function Block)
- **Source:** docs\raw-help\ascii-conversion-instructions\lower-case-lower.txt
- **Applies to:** This information applies to the CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

Ladder Diagram and Structured Text
| Operand | Type | Format | Description |
|---|---|---|---|
| Source | String | Tag | The tag that contains the characters you want to convert to lower case |
| Destination | String | Tag | The tag to store the characters in lower case<br>See Structured Text for more information on the syntax of expressions within structured text. |

Required/Default values: (not documented on page)

#### Description

The LOWER instruction converts all the letters in the Source to lower case, and places the result in the Destination.
ASCII characters are case-sensitive. Upper case A ($41) is not equal to lower case a ($61).
If operators directly enter ASCII characters, convert the characters to all upper case or lower case before you compare them.
Any characters in the Source string that are not letters remain unchanged.

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | N/A |
| Rung-condition-in is true | The instruction executes. |
| Postscan | N/A |

**Structured Text**
| Condition | Action |
|---|---|
| Prescan | See Prescan in the preceding Ladder Diagram table |
| Normal execution | See rung-condition-in is true in the preceding Ladder Diagram table. |
| Postscan | See Postscan in the preceding Ladder Diagram table |

#### Affects Math Status Flags

No

#### Major/Minor Faults

Type
Code
Cause
Recovery Method
4
51
The LEN value of the string tag is greater than the DATA size of the string tag.
Check that no instruction is writing to the LEN member of the string type tag.
In the LEN value, enter the number of characters that the string contains.
4
52
The output string is larger than the destination
Create a new string type that is large enough for the output string. Use the new string type as the data type for the destination.
#### L5K / ladder text form

Operand order (L5K-style positional form): `LOWER(Source, Destination)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### RTOS — REAL to String (RTOS)

- **Category:** ASCII Conversion Instructions
- **Languages:** Ladder Diagram, Structured Text (NOT available in: Function Block)
- **Source:** docs\raw-help\ascii-conversion-instructions\real-to-string-rtos.txt

#### Operands

Ladder Diagram and Structured Text
| Operand | Type | Format | Description | Notes |
|---|---|---|---|---|
| Source | REAL | Tag | The tag that contains the REAL value |  |
| Destination | String type | Tag | The tag to store the ASCII value | String types are:<br>Default STRING data type<br>Any new string type you create<br>See Structured Text Syntax for more information on the syntax of expressions. |

Required/Default values: (not documented on page)

#### Description

The RTOS instruction converts the Source to a string of ASCII characters and places the result in the Destination.

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | N/A |
| Rung-condition-in is true | The instruction executes. |
| Postscan | N/A |

**Structured Text**
| Condition | Action |
|---|---|
| Prescan | See Prescan in the preceding Ladder Diagram table |
| Normal execution | See rung-condition-in is true in the preceding Ladder Diagram table. |
| Postscan | See Postscan in the preceding Ladder Diagram table |

#### Affects Math Status Flags

No

#### Major/Minor Faults

Type
Code
Cause
Recovery Method
4
52
The output string is larger than the destination
Create a new string type that is large enough for the output string. Use the new string type as the data type for the destination.
See Common Attributes for operand-related faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `RTOS(Source, Destination)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### STOD — String to DINT (STOD)

- **Category:** ASCII Conversion Instructions
- **Languages:** Ladder Diagram, Structured Text (NOT available in: Function Block)
- **Source:** docs\raw-help\ascii-conversion-instructions\string-to-dint-stod.txt
- **Applies to:** This information applies to the CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

There are data conversion rules for mixed data types within an instructions. See Data Conversion.
Ladder Diagram and Structured Text
| Operand | Type | Format | Description | Notes |
|---|---|---|---|---|
| Source | String type | Tag | The tag that contains the value in ASCII | String types are:<br>Default STRING data type<br>Any new string type you create |
| Destination | SINT<br>INT<br>DINT | Tag | The tag to store the integer value | If the Source value is a floating-point number, the instruction converts only the non-fractional part of the number (regardless of the destination data type).<br>See Structured Text Syntax for more information on the syntax of expressions. |

Required/Default values: (not documented on page)

#### Description

The STOD instruction converts the Source to an integer and places the result in the Destination.
The instruction converts positive and negative numbers.
If the Source string contains non-numeric characters, the STOD converts the first set of contiguous numbers:
The instruction skips any initial control or non-numeric characters, except the minus sign in front of a number.
If the string contains multiple groups of numbers that are separated by delimiters (e.g., /), the instruction converts only the first group of numbers.

#### Execution

**Ladder Diagram**
| Condition | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | N/A |
| Rung-condition-in is true | The instruction executes.<br>Destination is cleared<br>The instruction converts the Source. |
| Postscan | N/A |

**Structured Text**
| Condition | Action |
|---|---|
| Prescan | See Prescan in the preceding Ladder Diagram table |
| Normal execution | See rung-condition-in is true in the preceding Ladder Diagram table. |
| Postscan | See Postscan in the preceding Ladder Diagram table |

#### Major/Minor Faults

Type
Code
Cause
Recovery Method
4
51
The LEN value of the string tag is greater than the DATA size of the string tag.
Check that no instruction is writing to the LEN member of the string type tag.
In the LEN value, enter the number of characters that the string contains.
4
53
The output number is beyond the limits of the destination data type.
Reduce the size of the ASCII value, or
Use a larger data type for the destination
See Common Attributes for operand-related faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `STOD(Source, Destination)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### STOR — String to REAL (STOR)

- **Category:** ASCII Conversion Instructions
- **Languages:** Ladder Diagram, Structured Text (NOT available in: Function Block)
- **Source:** docs\raw-help\ascii-conversion-instructions\string-to-real-stor.txt
- **Applies to:** This information applies to the CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

There are data conversion rules for mixed data types within an instructions. See Data Conversion.
Ladder Diagram and Structured Text
| Operand | Type | Format | Description | Notes |
|---|---|---|---|---|
| Source | String type | tag | The tag that contains the value in ASCII | String types are:<br>Default STRING data type<br>Any new string type you create |
| Destination | REAL | tag | The tag to store the REAL value | Structured Text for more information on the syntax of expressions within structured text. |

Required/Default values: (not documented on page)

#### Description

The STOR instruction converts the Source to a REAL value and places the result in the Destination.
The instruction converts positive and negative numbers.
If the Source string contains non-numeric characters, the STOR converts the first set of contiguous numbers, including the decimal point [.].
The instruction skips any initial control or non-numeric characters (except the minus sign in front of a number).
If the string contains multiple groups of numbers that are separated by delimiters (e.g., /), the instruction converts only the first group of numbers.

#### Execution

**Ladder Diagram**
| Condition | Ladder Diagram Action |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | N/A |
| Rung-condition-in is true | The instruction executes. |
| Postscan | N/A |

**Structured Text**
| Condition | Action |
|---|---|
| Prescan | See Prescan in the preceding Ladder Diagram table |
| Normal execution | See rung-condition-in is true in the preceding Ladder Diagram table. |
| Postscan | See Postscan in the preceding Ladder Diagram table |

#### Major/Minor Faults

Type
Code
Cause
Recovery Method
4
51
The LEN value of the string tag is greater than the DATA size of the string tag.
Check that no instruction is writing to the LEN member of the string type tag.
In the LEN value, enter the number of characters that the string contains.
4
53
The output number is beyond the limits of the destination data type.
Reduce the size of the ASCII value, or
Use a larger data type for the destination
See Common Attributes for operand-related faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `STOR(Source, Destination)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### UPPER — Upper Case (UPPER)

- **Category:** ASCII Conversion Instructions
- **Languages:** Ladder Diagram, Structured Text (NOT available in: Function Block)
- **Source:** docs\raw-help\ascii-conversion-instructions\upper-case-upper.txt
- **Applies to:** This information applies to the CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

Ladder Diagram and Structured Text
| Operand | Type | Format | Description |
|---|---|---|---|
| Source | String | tag | Tag that contains the characters you want to convert to upper case |
| Destination | String | tag | Tag to store the characters in upper case<br>See Structured Text for more information on the syntax of expressions within structured text. |

Required/Default values: (not documented on page)

#### Description

The UPPER instruction converts all the letters in the Source to upper case, and places the result in the Destination.
ASCII characters are case-sensitive. Upper case A ($41) is not equal to lower case a ($61).
If operators directly enter ASCII characters, convert the characters to all upper case or lower case before you compare them.
Any characters in the Source string that are not letters remain unchanged.

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | N/A |
| Rung-condition-in is true | The instruction executes. |
| Postscan | N/A |

**Structured Text**
| Condition | Action |
|---|---|
| Prescan | See Prescan in the preceding Ladder Diagram table |
| Normal execution | See rung-condition-in is true in the preceding Ladder Diagram table. |
| Postscan | See Postscan in the preceding Ladder Diagram table |

#### Affects Math Status Flags

No

#### Major/Minor Faults

Type
Code
Cause
Recovery Method
4
51
The LEN value of the string tag is greater than the DATA size of the string tag.
Check that no instruction is writing to the LEN member of the string type tag.
In the LEN value, enter the number of characters that the string contains.
4
52
The output string is larger than the destination
Create a new string type that is large enough for the output string. Use the new string type as the data type for the destination.
#### L5K / ladder text form

Operand order (L5K-style positional form): `UPPER(Source, Destination)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)



## ASCII String Instructions

Use the ASCII string instructions to modify and create strings of ASCII characters.

### CONCAT — String Concatenate (CONCAT)

- **Category:** ASCII String Instructions
- **Languages:** Ladder Diagram, Structured Text (NOT available in: Function Block)
- **Source:** docs\raw-help\ascii-string-instructions\string-concatenate--concat-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

There are data conversion rules for mixed data types within an instruction. See Data conversions for more information on Data Conversion.
Ladder Diagram and Structured Text
| Operand | Type | Format | Description | Notes |
|---|---|---|---|---|
| Source A | ANY_STRING | tag | Tag that contains the initial characters | String types are:<br>Default STRING data type with maximum 82 length of characters for the string.<br>Any new string type you created with configurable length of characters for the string. |
| Source B | ANY_STRING | tag | Tag that contains the end characters |  |
| Destination | ANY_STRING | tag | Tag to store the result<br>See Structured Text Syntax for more information on the syntax of expressions within structured text. |  |

Required/Default values: (not documented on page)

#### Description

The CONCAT instruction combines the characters in Source A with the characters in Source B and places the result in the Destination.
The characters from Source A are first, followed by the characters from Source B.
Unless Source A and the Destination are the same tag, Source A remains unchanged.

#### Execution

**Ladder Diagram**
| Condition | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | N/A |
| Rung-condition-in is true | The instruction executes. |
| Postscan | N/A |

**Structured Text**
| Condition | Action Taken |
|---|---|
| Prescan | See Prescan in the Ladder Diagram table. |
| Normal execution | See rung-condition-in is true in the Ladder Diagram table. |
| Postscan | See Postscan in the Ladder Diagram table.<br>Concat String flow chart |

#### Affects Math Status Flags

No

#### Major/Minor Faults

A minor fault will occur if:
| Fault Type | Fault Code | — |
|---|---|---|
| The LEN value of the string tag is greater than the DATA size of the string tag. | 4 | 51 |

_(Leftmost column header not documented on page; rows list condition | fault type | fault code.)_

The sum length of Source A and Source B is greater than the DATA size of the string tag.
4
51
See Index through arrays for array-indexing faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `CONCAT(Source A, Source B, Destination)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### DELETE — String Delete (DELETE)

- **Category:** ASCII String Instructions
- **Languages:** Ladder Diagram, Structured Text (NOT available in: Function Block)
- **Source:** docs\raw-help\ascii-string-instructions\string-delete--delete-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

There are data conversion rules for mixed data types within an instruction. See Data conversions.
Ladder Diagram and Structured Text
| Operand | Type | Format | Description | Notes |
|---|---|---|---|---|
| Source | ANY_STRING | tag | The tag that contains the string from which you want to delete characters | String types are:<br>default STRING data type with max 82 length of characters for the string.<br>any new string type you created with configurable length of characters for the string. |
| Quantity | SINT<br>INT<br>DINT | immediate<br>tag | The number of characters to delete | The Start plus the Quantity must be less than or equal to the length of the Source plus 1. |
| Start | SINT<br>INT<br>DINT | immediate<br>tag | The position of the first character to delete | Enter a number between 1 and the DATA size of the Source. |
| Destination | String type | tag | The tag to store the result | See Structured Text Syntax for more information on the syntax of expressions within structured text. |

Required/Default values: (not documented on page)

#### Description

The DELETE instruction deletes (removes) one or more characters from the Source and places the remaining characters in the Destination.
The Start position and Quantity define the characters to remove.
Unless Source A and the Destination are the same tag, Source A remains unchanged.

#### Execution

**Ladder Diagram**
| Condition/State | Action |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | N/A |
| Rung-condition-in is true | The instruction executes. |
| Postscan | N/A |

**Structured Text**
| Condition/State | Action |
|---|---|
| Prescan | See Prescan in the Ladder Diagram table. |
| Normal execution | See rung-condition-in is true in the Ladder Diagram table. |
| Postscan | See Postscan in the Ladder Diagram table. |

#### Affects Math Status Flags

No

#### Major/Minor Faults

A minor fault will occur if:
| Fault Type | Fault Code | — |
|---|---|---|
| The LEN value of the Source string tag is greater than the DATA size of the Source string tag. | 4 | 51 |
| The length of output string is larger than the DATA size of the destination string tag. | 4 | 52 |

_(Leftmost column header not documented on page; rows list condition | fault type | fault code.)_

The Start or Quantity value is invalid.
4
56
See Common Attributes for operand-related faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `DELETE(Source, Quantity, Start, Destination)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### FIND — Find String (FIND)

- **Category:** ASCII String Instructions
- **Languages:** Ladder Diagram, Structured Text (NOT available in: Function Block)
- **Source:** docs\raw-help\ascii-string-instructions\find-string--find-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

There are data conversion rules for mixed data types within an instruction. See Data conversions.
Ladder Diagram and Structured Text
| Operand | Type | Format | Description | Notes |
|---|---|---|---|---|
| Source | ANY_STRING | Tag | The string to search in | String types are:<br>default STRING data type with max 82 length of characters for the string.<br>any new string type you created with configurable length of characters for the string. |
| Search | ANY_STRING | Tag | The string to find |  |
| Start | SINT<br>INT<br>DINT | Immediate<br>tag | The position in Source to start the search | Enter a number between 1 and the DATA size of the Source. |
| Result | DINT<br>SINT<br>INT | Tag | The position in Source where search string was found | See Structured Text Syntax for more information on the syntax of expressions within structured text. |

Required/Default values: (not documented on page)

#### Description

The FIND instruction searches the Source string for the Search string. If the instruction finds the Search string, the Result shows the starting position of the Search string within the Source string. Otherwise the Results is zero.

#### Execution

**Ladder Diagram**
| Condition | Action |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | N/A |
| Rung-condition-in is true | The instruction executes. |
| Postscan | N/A |

**Structured Text**
| Condition | Action |
|---|---|
| Prescan | See Prescan in the Ladder Diagram table |
| Normal execution | See Rung-condition-in is true in the Ladder Diagram table. |
| Postscan | See Postscan in the Ladder Diagram table |

#### Affects Math Status Flags

No

#### Major/Minor Faults

A minor fault will occur if:
| Fault Type | Fault Code | — |
|---|---|---|
| The LEN value of the string tag is greater than the DATA size of the string tag. | 4 | 51 |

_(Leftmost column header not documented on page; rows list condition | fault type | fault code.)_

The Start value is invalid, or
the Source string is empty.
4
56
None specific to this instruction. See Common Attributes for operand related faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `FIND(Source, Search, Start, Result)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### INSERT — Insert String (INSERT)

- **Category:** ASCII String Instructions
- **Languages:** Ladder Diagram, Function Block, Structured Text
- **Source:** docs\raw-help\ascii-string-instructions\insert-string--insert-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

There are data conversion rules for mixed data types within an instruction. See Data conversions. The INSERT instruction uses the following operands.
Ladder Diagram and Structured Text
| Operand | Type | Format | Description | Notes |
|---|---|---|---|---|
| Source A | String type | Tag | String to add the characters to | String types are default STRING data types or any new string types you create |
| Source B | String type | Tag | String containing the characters to add |  |
| Start | SINT<br>DINT | Immediate tag | Position in Source A to add the characters | Enter a number between 1 and the DATA size of the Source. |
| Destination | String type | Tag | String to store the result | See Structured Text Syntax for more information on the syntax of expressions within structured text. |

Required/Default values: (not documented on page)

#### Description

The INSERT instruction adds the characters in Source B to a designated position within Source A and places the result in the Destination.
Start defines where in Source A that Source B is added.
Unless Source A and the Destination are the same tag, Source A remains unchanged.

#### Execution

**Ladder Diagram**
| Condition | Ladder Diagram Action |
|---|---|
| Prescan | The rung-condition-out is set to false. |
| Rung-condition-in is false | The rung-condition-out is set to false. |
| Rung-condition-in is true | The instruction executes.<br>The rung-condition-out is set to true. |
| Postscan | The rung-condition-out is set to false. |

**Structured Text**
| Condition | Action |
|---|---|
| Prescan | See Prescan in the Ladder Diagram table |
| Normal execution | See rung-condition-in is true in the Ladder Diagram table. |
| Postscan | See Postscan in the Ladder Diagram table |

#### Affects Math Status Flags

No

#### Major/Minor Faults

Type
Code
Cause
Recovery Method
4
51
The LEN value of the string tag is greater than the DATA size of the string tag.
Check that no instruction is writing to the LEN member of the string type tag.
In the LEN value, enter the number of characters that the string contains.
4
56
The Start or Quantity value is invalid.
Check that the Start value is between 1 and the DATA size of the Source.
#### Example

When temp_high is set, the INSERT instruction adds the characters in string_2 to position 2 within string_1 and places the result in string_3.
Ladder Diagram
Structured Text
IF temp_high THEN
INSERT(string_1,string_2,2,string_3);
temp_high := 0;
END_IF;

#### L5K / ladder text form

Operand order (L5K-style positional form): `INSERT(Source A, Source B, Start, Destination)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### MID — Middle String (MID)

- **Category:** ASCII String Instructions
- **Languages:** Ladder Diagram, Structured Text (NOT available in: Function Block)
- **Source:** docs\raw-help\ascii-string-instructions\middle-string--mid-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

There are data conversion rules for mixed data types within an instruction. See Data conversions.
Ladder Diagram and Structured Text
| Operand | Type | Format | Description | Notes |
|---|---|---|---|---|
| Source | ANY_STRING | Tag | The string to copy characters from | String types are:<br>default STRING data type with max 82 length of characters for the string.<br>any new string type you created with configurable length of characters for the string. |
| Quantity | SINT<br>INT<br>DINT | Immediate<br>tag | The number of characters to copy | The Start plus the Quantity must be less than or equal to the length size of the Source plus 1. |
| Start | SINT<br>INT<br>DINT | Immediate<br>tag | The position of the first character to copy | Enter a number between 1 and the DATA size of the Source. |
| Destination | ANY_STRING | Tag | The string to copy the characters to | See Structured Text Syntax for more information on the syntax of expressions within structured text. |

Required/Default values: (not documented on page)

#### Description

The MID instruction copies a group of characters from the Source and places the result in the Destination.
The Start position and Quantity define the characters to copy.
Unless the Source and the Destination are the same tag, the Source remains unchanged.

#### Execution

**Ladder Diagram**
| Condition | Ladder Diagram Action |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | N/A |
| Rung-condition-in is true | The instruction executes. |
| Postscan | N/A |

**Structured Text**
| Condition | Action |
|---|---|
| Prescan | See Prescan in the Ladder Diagram table |
| Normal execution | See rung-condition-in is true in the Ladder Diagram table. |
| Postscan | See Postscan in the Ladder Diagram table |

#### Affects Math Status Flags

No

#### Major/Minor Faults

A minor fault will occur if:
| Fault Type | Fault Code | — |
|---|---|---|
| The LEN value of the Source string tag is greater than the DATA size of the Source string tag. | 4 | 51 |
| The length of output string is larger than the DATA size of the destination string tag. | 4 | 52 |
| The Start or Quantity value is invalid. | 4 | 56 |

_(Leftmost column header not documented on page; rows list condition | fault type | fault code.)_

#### L5K / ladder text form

Operand order (L5K-style positional form): `MID(Source, Quantity, Start, Destination)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)



## Bit Instructions

Use the bit (relay-type) instructions to monitor and control the status of bits, such as input bits or timer-control word bits.

### ONS — One Shot (ONS)

- **Category:** Bit Instructions
- **Languages:** Ladder Diagram
- **Source:** docs\raw-help\bit-instructions1\one-shot--ons-1.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten
Members of a structure operand are overwritten
Except when specified, structure operands are shared by multiple instructions.
**Ladder Diagram**
| Operand | Data Type | Format | Description |
|---|---|---|---|
| Storage bit | BOOL | tag | Internal storage bit.<br>Retains the rung-condition-in from the last time the instruction was executed.<br>There are various operand addressing modes possible for the storage bit, see Bit Addressing for examples. |

Required/Default values: (not documented on page)

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | The storage bit is set to true to prevent an invalid trigger during the first scan. |
| Rung-condition-in is false | The storage bit is cleared to false, rung-condition-out is cleared to false. |
| Rung-condition-in is true | See ONS Flow Chart (True). |
| Postscan | N/A |

ONS Flow Chart (True)
#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Index through arrays for array-indexing faults.
#### Example

Ladder Diagram
In this example, the sum increments each time limit_switch_1 goes from false to true.

#### L5K / ladder text form

Operand order (L5K-style positional form): `ONS(Storage bit)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### OSF — One Shot Falling (OSF)

- **Category:** Bit Instructions
- **Languages:** Ladder Diagram
- **Source:** docs\raw-help\bit-instructions1\one-shot-falling--osf-1.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten
Members of a structure operand are overwritten
Except when specified, structure operands are shared by multiple instructions.
**Ladder Diagram**
| Operand | Data Type | Format | Description |
|---|---|---|---|
| Storage Bit | BOOL | tag | Stores the rung-condition-in from when the instruction was last executed.<br>There are various operand addressing modes possible for the storage bit, see Bit Addressing for examples. |
| Output Bit | BOOL | tag | Bit to be modified. |

Required/Default values: (not documented on page)

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | The storage bit is cleared to false to prevent an invalid trigger during the first program scan.<br>The output bit is cleared to false. |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in.<br>See OSF Flow Chart (False). |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in.<br>The storage bit is set to true.<br>The output bit is cleared to false. |
| Postscan | N/A |

OSF Flow Chart (False)
#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Index through arrays for array-indexing faults.
#### Example

Ladder Diagram
This example shows how an OSF can be used to make one or more instructions edge-triggered. Each time Limit_Switch_01 transitions from true to false the OSF will set Output_bit_02 to true. Any instruction conditioned by Output_bit_02 will be enabled and, since Output_bit_02 is only true for one scan, will execute once per transition.

#### L5K / ladder text form

Operand order (L5K-style positional form): `OSF(Storage Bit, Output Bit)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### OSFI — One Shot Falling with Input (OSFI)

- **Category:** Bit Instructions
- **Languages:** Function Block, Structured Text (NOT available in: Ladder Diagram)
- **Source:** docs\raw-help\bit-instructions1\osfi.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

**Structured Text**
| Operand | Type | Format | Description |
|---|---|---|---|
| OSFI tag | FBD_ONESHOT | Structure | OSFI structure<br>See Structured Text Syntax for operand-related faults |

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| OSFI tag | FBD_ONESHOT | Structure | OSFI structure |

Required/Default values: (not documented on page)

#### Description

If InputBit is false, and it was true the last time the instruction was scanned then OutputBit will be set, otherwise OutputBit will be cleared.

#### Execution

**Function Block**
| Condition / State | Action Taken |
|---|---|
| Prescan | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is false | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is true | EnableIn and EnableOut bits are set to true.<br>The instruction executes |
| Instruction first run | N/A |
| Instruction first scan | Previous InputBit history is cleared to require a True to False transition of InputBit. |
| Postscan | EnableIn and EnableOut bits are cleared to false. |

**Structured Text**
| Condition / State | Action Taken |
|---|---|
| Prescan | See Prescan in the Function Block table. |
| Normal execution | See Tag.EnableIn is true in the Function Block table. |
| Postscan | See Postscan in the Function Block table. |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `OSFI(OSFI tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### OSR — One Shot Rising (OSR)

- **Category:** Bit Instructions
- **Languages:** Ladder Diagram
- **Source:** docs\raw-help\bit-instructions1\one-shot-rising--osr-1.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten
Members of a structure operand are overwritten
Except when specified, structure operands are shared by multiple instructions.
**Ladder Diagram**
| Operand | Data Type | Format | Description |
|---|---|---|---|
| Storage Bit | BOOL | tag | Stores the rung-condition-in from when the instruction was last executed.<br>There are various operand addressing modes possible for the storage bit, see Bit Addressing for examples. |
| Output Bit | BOOL | tag | Bit to be modified. |

Required/Default values: (not documented on page)

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | The storage bit is set to true to prevent an invalid trigger during the first program scan.<br>The output bit is cleared to false. |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in<br>The storage bit is cleared to false.<br>The output bit is cleared to false. |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in<br>See OSR Flow Chart (True). |
| Postscan | N/A |

OSR Flow Chart (True)
#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Index through arrays for array-indexing faults.
#### Example

Ladder Diagram
This example shows how an OSR can be used to make one or more instructions edge-triggered. Each time Limit_Switch_01 transitions from false to true the OSR will set Output_bit_02 to true. Any instruction conditioned by Output_bit_02 will be enabled and, since Output_bit_02 is only true for one scan, will execute once per transition.

#### L5K / ladder text form

Operand order (L5K-style positional form): `OSR(Storage Bit, Output Bit)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### OSRI — One Shot Rising with Input (OSRI)

- **Category:** Bit Instructions
- **Languages:** Function Block, Structured Text (NOT available in: Ladder Diagram)
- **Source:** docs\raw-help\bit-instructions1\osri.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

**Structured Text**
| Operand | Type | Format | Description |
|---|---|---|---|
| OSRI tag | FBD_ONESHOT | Structure | OSRI structure |

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| OSRI tag | FBD_ONESHOT | Structure | OSRI structure |

Required/Default values: (not documented on page)

#### Description

If InputBit is true, and it was false the last time the instruction was scanned then OutputBit will be set, otherwise OutputBit will be cleared.

#### Execution

**Function Block**
| Condition/State | Action Taken |
|---|---|
| Prescan | EnableIn and EnableOut bits are cleared to false. |
| Tag.Enable-in is false | EnableIn and EnableOut bits are cleared to false. |
| Tag.Enable-in is true | EnableIn and EnableOut bits are set to true.<br>The instruction executes. |
| Instruction first run | N/A |
| Instruction first scan | Previous InputBit history is set to require a False to True transition of InputBit. |
| Postscan | EnableIn and EnableOut bits are cleared to false. |

**Structured Text**
| Condition/State | Action Taken |
|---|---|
| Prescan | See Prescan in the Function Block table. |
| Normal execution | See Tag.EnableIn is true in the Function Block table. |
| Postscan | See Postscan in the Function Block table |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `OSRI(OSRI tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### OTE — Output Energize (OTE)

- **Category:** Bit Instructions
- **Languages:** Ladder Diagram
- **Source:** docs\raw-help\bit-instructions1\output-energize--ote-11.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten
Members of a structure operand are overwritten
Except when specified, structure operands are shared by multiple instructions.
**Ladder Diagram**
| Operand | Data Type | Format | Description |
|---|---|---|---|
| Data bit | BOOL | tag | Bit to be modified. There are various operand addressing modes possible for the data bit, see Bit Addressing for examples. |

Required/Default values: (not documented on page)

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | The data bit is cleared to false |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in.<br>The data bit is cleared to false |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in.<br>The data bit is set to true. |
| Postscan | The data bit is cleared to false. |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Index through arrays for array-indexing faults.
#### Example

Ladder Diagram
When switch is true, the OTE instruction sets Light_01 to true. When switch is false, the OTE instruction clears Light_01 to false.

#### L5K / ladder text form

Operand order (L5K-style positional form): `OTE(Data bit)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### OTL — Output Latch (OTL)

- **Category:** Bit Instructions
- **Languages:** Ladder Diagram
- **Source:** docs\raw-help\bit-instructions1\output-latch--otl-1.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten
Members of a structure operand are overwritten
Except when specified, structure operands are shared by multiple instructions.
**Ladder Diagram**
| Operand | Data Type | Format | Description |
|---|---|---|---|
| Data bit | BOOL | tag | Bit to be modified. There are various operand addressing modes possible for the data bit, see Bit Addressing for examples. |

Required/Default values: (not documented on page)

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in. |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in.<br>The data bit is set to true. |
| Postscan | N/A |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Index through arrays for array-indexing faults.
If the operand is an indirect array reference and the subscript is out of range, then the controller does not generate a major fault when the OTL instruction is false.
#### Example

Ladder Diagram
When enabled, the OTL instruction turns the light on.

#### L5K / ladder text form

Operand order (L5K-style positional form): `OTL(Data bit)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### OTU — Output Unlatch (OTU)

- **Category:** Bit Instructions
- **Languages:** Ladder Diagram
- **Source:** docs\raw-help\bit-instructions1\output-unlatch--otu-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten
Members of a structure operand are overwritten
Except when specified, structure operands are shared by multiple instructions.
**Ladder Diagram**
| Operand | Data Type | Format | Description |
|---|---|---|---|
| Data bit | BOOL | tag | Bit to be modified. There are various operand addressing modes possible for the data bit, see Bit Addressing for examples. |

Required/Default values: (not documented on page)

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in. |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in.<br>The data bit is set to true. |
| Postscan | N/A |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Index through arrays for array-indexing faults.
If the operand is an indirect array reference and the subscript is out of range, then the controller does not generate a major fault when the OTL instruction is false.
#### Example

Ladder Diagram
When enabled, the OTL instruction clears Light_02.

#### L5K / ladder text form

Operand order (L5K-style positional form): `OTU(Data bit)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### XIC — Examine if Closed (XIC)

- **Category:** Bit Instructions
- **Languages:** Ladder Diagram
- **Source:** docs\raw-help\bit-instructions1\examine-if-closed--xic-1.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

**Ladder Diagram**
| Operand | Data Type | Format | Description |
|---|---|---|---|
| Data bit | BOOL | tag | Bit to be tested. There are various operand addressing modes possible for the data bit, see Bit Addressing for examples. |

Required/Default values: (not documented on page)

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in |
| Rung-condition-in is true | If DataBit is true, rung-condition-out is set to true.<br>If DataBit is false, rung-condition-out is cleared to false. |
| Postscan | N/A |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Index through arrays for array-indexing faults.
#### Example 1

Ladder Diagram
If Limit_Switch_1 is true, the next instruction is enabled.

#### Example 2

Ladder Diagram
If S:V is true (generated by MOV), the next instruction is enabled.

#### Example 3

Ladder Diagram
XIC Access LINT Number
Axis_04 is an AXIS_CIP_DRIVE tag.
Test_Axis_00 is an Alias for Axis_04.
The AXIS_CIP_DRIVE type has a LINT member called CIPAxisFaults.
BusUndervoltageULFault is a bit member of CIPAxisFaults.
Test_Axis_00.BusUndervoltageULFault is bit 34 of CIPAxisFaults. The bit 34 value is 0x400000000.
If Test_Axis_00.BusUndervoltageULFault is true, this enables the next instruction.

#### L5K / ladder text form

Operand order (L5K-style positional form): `XIC(Data bit)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### XIO — Examine If Open (XIO)

- **Category:** Bit Instructions
- **Languages:** Ladder Diagram
- **Source:** docs\raw-help\bit-instructions1\examine-if-open--xio-1.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

**Ladder Diagram**
| Operand | Data Type | Format | Description |
|---|---|---|---|
| Data bit | BOOL | tag | Bit to be tested. There are various operand addressing modes possible for the data bit, see Bit Addressingfor examples. |

Required/Default values: (not documented on page)

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in |
| Rung-condition-in is true | If Data Bit is true, rung-condition-out is cleared to false.<br>If Data Bit is false, rung-condition-out is set to true. |
| Postscan | N/A |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Index through arrays for array-indexing faults.
#### Example 1

Ladder Diagram
If Limit_Switch_01 is false, the next instruction is enabled.

#### Example 2

Ladder Diagram
If S:V is false, this enables the next instruction.

#### L5K / ladder text form

Operand order (L5K-style positional form): `XIO(Data bit)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)



## Compare Instructions

The compare instructions let you compare values by using an expression or a specific compare instruction.

### CMP — Compare (CMP)

- **Category:** Compare Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block, Structured Text)
- **Source:** docs\raw-help\compare-instructions\compare--cmp-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers. Controller differences are noted where applicable

#### Operands

These are the operands for the CMP instruction.
IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structure operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
There are data conversion rules for mixing numeric data types within an instruction. See Data Conversions.
**Ladder Diagram**
The following is the Ladder Diagram operand.
| Operand | Data Type<br>CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Format | Description | — |
|---|---|---|---|---|---|
| Expression | SINT<br>INT<br>DINT<br>REAL<br>String type | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL<br>String type | immediate tag | An expression consisting of tags and/or immediate values separated by operators<br>Formatting expressions<br>For each operator used in an expression, one or two operands (tags or immediate values) must be provided. Use the following table to format operators and operands within an expression.<br>For operators that operate on: | Use this format: |

Required/Default values: (not documented on page)

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A. |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in<br>if expression evaluates to false<br>Rung-condition-out is cleared to false |
| Postscan | N/A |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `CMP(Expression)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### EQ — Equal To (EQ)

- **Category:** Compare Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\compare-instructions\equal-to--eq-.txt

#### Operands

There are data conversion rules for mixing numeric data types within an instruction. See Data Conversions.
**Ladder Diagram**
Numeric Comparison
| Operand | Data Type<br>CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Format | Description |
|---|---|---|---|---|
| Source A | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL<br>TIME<br>TIME32<br>LTIME<br>DT<br>LDT | immediate tag | Value to test against Source B |

Source B
SINT
INT
DINT
REAL
SINT
INT
DINT
LINT
USINT
UINT
UDINT
ULINT
REAL
LREAL
TIME
TIME32
LTIME
DT
LDT
immediate tag
Source to test against Source A
TIP: See Time and date data types for a complete description of Relative Time (LTIME, TIME, and TIME32) and Absolute Time (LDT and DT) data types.
String Comparison
TIP: Immediate string literals are only applicable to the CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers.
| Operand | Data Type | Format | Description |
|---|---|---|---|
| Source A | String type | immediate literal value<br>tag | String to test against Source B |
| Source B | String type | immediate literal value<br>tag | String to test against Source A |

**Function Block Diagram**
FBD Block
| Operand | Data Type | Format | Description |
|---|---|---|---|
| EQU | FBD_COMPARE | tag | EQ structure |

Required/Default values: (not documented on page)

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in |
| Rung-condition-in is true | Numeric compare:<br>If Source A and Source B are not NANs and Source A is equal to Source B.<br>Set Rung-condition-out to true<br>else<br>Clear Rung-condition-out to false. |

String compare:
See EQU String Compare Flow Chart.
If output is false
Clear Rung-condition-out to false
else
Set Rung-condition-out to true
Postscan
N/A
**Function Block Diagram**
FBD Block
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| EnableIn is false | Set EnableOut to EnableIn |
| EnableIn is true | Numeric compare:<br>Set EnableOut to EnableIn<br>If SourceA and SourceB are not NANs and SourceA is equal to SourceB.<br>Set Dest to true<br>else<br>Clear Dest to false. |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A |

FBD Function
TIP: FBD Function is applicable to CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers only.
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Normal Scan | Numeric compare:<br>If SourceA and SourceB are not NANs and SourceA is equal to SourceB.<br>Set Dest to true<br>else<br>Clear Dest to false. |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A<br>EQ String Compare Flow Chart |

#### Affects Math Status Flags

No

#### Major/Minor Faults

See EQ String Compare Flow Chart for faults.
See Index Through Arrays for array-indexing faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `EQ(Source A)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### GE — Greater Than or Equal To (GE)

- **Category:** Compare Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\compare-instructions\greater-than-or-equal-to--ge-.txt

#### Operands

There are data conversion rules for mixing numeric data types within an instruction. See Data Conversions..
**Ladder Diagram**
Numeric Comparison
| Operand | Data Type<br>CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Format | Description |
|---|---|---|---|---|
| Source A | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL<br>TIME<br>TIME32<br>LTIME<br>DT<br>LDT | immediate tag | Value to test against Source B |

Source B
SINT
INT
DINT
REAL
SINT
INT
DINT
LINT
USINT
UINT
UDINT
ULINT
REAL
LREAL
TIME
TIME32
LTIME
DT
LDT
immediate
tag
Value to test against Source A
TIP: See Time and date data types for a complete description of Relative Time (LTIME, TIME, and TIME32) and Absolute Time (LDT and DT) data types.
String Comparison
TIP: Immediate string literals are only applicable to the CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers.
| Operand | Data Type | Format | Description |
|---|---|---|---|
| Source A | String type | immediate literal value<br>tag | String to test against Source B |
| Source B | String type | immediate literal value<br>tag | String to test against Source A |

**Function Block Diagram**
FBD Block
| Operand | Data Type | Format | Description |
|---|---|---|---|
| GE | FBD_COMPARE | tag | GE structure |

Required/Default values: (not documented on page)

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in |
| Rung-condition-in is true | Numeric compare:<br>If Source A and Source B are not NANs and Source A is greater than or equal to Source B.<br>Set Rung-condition-out to true<br>else<br>Clear Rung-condition-out to false. |

String compare:
See GEQ String Compare Flow Chart.
If output is false
Clear Rung-condition-out to false
else
Set Rung-condition-out to true
Postscan
N/A
**Function Block Diagram**
FBD Block
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| EnableIn is false | Set EnableOut to EnableIn |
| EnableIn is true | Numeric compare:<br>Set EnableOut to EnableIn<br>If SourceA and SourceB are not NANs and SourceA is greater than or equal to SourceB.<br>Set Dest to true<br>else<br>Clear Dest to false. |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A |

FBD Function
TIP: FBD Function is applicable to CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers only.
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Normal Scan | Numeric compare:<br>If SourceA and SourceB are not NANs and SourceA is greater than or equal to SourceB.<br>Set Dest to true<br>else<br>Clear Dest to false. |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A<br>GE String Compare Flow Chart<br>SourceA.LEN and SourceB.LEN are handled as unsigned values. |

#### Affects Math Status Flags

No

#### Major/Minor Faults

See GE String Compare Flow Chart below for faults.
See Index Through Arrays for array-indexing faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `GE(Source A)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### GT — Greater Than (GT)

- **Category:** Compare Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\compare-instructions\greater-than--gt-.txt

#### Operands

There are data conversion rules for mixing numeric data types within an instruction. See Data Conversions.
**Ladder Diagram**
Numeric Comparison
| Operand | Data Type<br>CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Format | Description |
|---|---|---|---|---|
| Source A | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL<br>TIME<br>TIME32<br>LTIME<br>DT<br>LDT | immediate<br>tag | Value to test against Source B |

Source B
SINT
INT
DINT
REAL
SINT
INT
DINT
LINT
USINT
UINT
UDINT
ULINT
REAL
LREAL
TIME
TIME32
LTIME
DT
LDT
immediate
tag
Value to test against Source A
TIP: See Time and date data types for a complete description of Relative Time (LTIME, TIME, and TIME32) and Absolute Time (LDT and DT) data types.
String Comparison
TIP: Immediate string literals are only applicable to the CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers.
| Operand | Data Type | Format | Description |
|---|---|---|---|
| Source A | String type | immediate literal value<br>tag | String to test against Source B |
| Source B | String type | immediate literal value<br>tag | String to test against Source A |

**Function Block Diagram**
FBD Block
| Operand | Data Type | Format | Description |
|---|---|---|---|
| GT | FBD_COMPARE | tag | GT structure |

Required/Default values: (not documented on page)

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in |
| Rung-condition-in is true | Numeric compare:<br>If Source A and Source B are not NANs and Source A is greater than Source B.<br>Set Rung-condition-out to true<br>else<br>Clear Rung-condition-out to false. |

String compare:
See GT String Compare Flow Chart
If output is false
Clear Rung-condition-out to false
else
Set Rung-condition-out to true
Postscan
N/A
**Function Block Diagram**
FBD Block
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| EnableIn is false | Set EnableOut to EnableIn |
| EnableIn is true | Numeric compare:<br>Set EnableOut to EnableIn<br>If SourceA and SourceB are not NANs and SourceA is greater than SourceB.<br>Set Dest to true<br>else<br>Clear Dest to false. |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A |

FBD Function
TIP: FBD Function is applicable to CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers only.
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Normal Scan | Numeric compare:<br>If SourceA and SourceB are not NANs and SourceA is greater than SourceB.<br>Set Dest to true<br>else<br>Clear Dest to false. |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A<br>GT String Compare Flow Chart<br>SourceA.LEN and SourceB.LEN are handled as unsigned values. |

#### Affects Math Status Flags

No

#### Major/Minor Faults

See GT String Compare Flow Chart for faults.
See Index Through Arrays for array-indexing faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `GT(Source A)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### IsINF — Is Infinity (IsINF)

- **Category:** Compare Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block Diagram, Structured Text)
- **Source:** docs\raw-help\compare-instructions\is-infinity--isinf-.txt

#### Operands

**Ladder Diagram**
| Operand | CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers<br>Data Type | Format | Description |
|---|---|---|---|
| Source | REAL<br>LREAL | tag | Value to test against Infinity. |

Required/Default values: (not documented on page)

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in |
| Rung-condition-in is true | If Source is +INF or -INF.<br>Set Rung-condition-out to true<br>else<br>Clear Rung-condition-out to false. |
| Postscan | N/A |

#### Affects Math Status Flags

No

#### Major/Minor Faults

This instruction does not generate any major/minor faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `IsINF(Source)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### IsNAN — Is Not a Number (IsNAN)

- **Category:** Compare Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block Diagram, Structured Text)
- **Source:** docs\raw-help\compare-instructions\is-not-a-number--isnan-.txt

#### Operands

**Ladder Diagram**
| Operand | CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers<br>Data Type | Format | Description |
|---|---|---|---|
| Source | REAL<br>LREAL | tag | Value to test against Infinity |

Required/Default values: (not documented on page)

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in |
| Rung-condition-in is true | If Source is NAN.<br>Set Rung-condition-out to true<br>else<br>Clear Rung-condition-out to false. |
| Postscan | N/A |

#### Affects Math Status Flags

No

#### Major/Minor Faults

This instruction does not generate any major/minor faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `IsNAN(Source)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### LE — Less Than or Equal To (LE)

- **Category:** Compare Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\compare-instructions\less-than-or-equal-to--le-.txt

#### Operands

There are data conversion rules for mixing numeric data types within an instruction. See Data Conversions.
**Ladder Diagram**
Numeric Comparison
| Operand | Data Type<br>CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Format | Description |
|---|---|---|---|---|
| Source A | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL<br>TIME<br>TIME32<br>LTIME<br>DT<br>LDT | immediate<br>tag | Value to test against Source B |

Source B
SINT
INT
DINT
REAL
SINT
INT
DINT
LINT
USINT
UINT
UDINT
ULINT
REAL
LREAL
TIME
TIME32
LTIME
DT
LDT
immediate
tag
Value to test against Source A
TIP: See Time and date data types for a complete description of Relative Time (LTIME, TIME, and TIME32) and Absolute Time (LDT and DT) data types.
String Comparison
TIP: Immediate string literals are only applicable to the CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers.
| Operand | Data Type | Format | Description |
|---|---|---|---|
| Source A | String type | immediate literal value<br>tag | String to test against Source B |
| Source B | String type | immediate literal value<br>tag | String to test against Source A |

**Function Block Diagram**
FBD Block
| Operand | Data Type | Format | Description |
|---|---|---|---|
| LE | FBD_COMPARE | tag | LE structure |

Required/Default values: (not documented on page)

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in |
| Rung-condition-in is true | Numeric compare:<br>If Source A and Source B are not NANs and Source A is less than or equal to Source B.<br>Set Rung-condition-out to true<br>else<br>Clear Rung-condition-out to false. |

String compare:
See LE String Compare Flow Chart.
If output is false
Clear Rung-condition-out to false
else
Set Rung-condition-out to true
Postscan
N/A
**Function Block Diagram**
FBD Block
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| EnableIn is false | Set EnableOut to EnableIn |
| EnableIn is true | Numeric compare:<br>Set EnableOut to EnableIn<br>If SourceA and SourceB are not NANs and SourceA is less than or equal to SourceB.<br>Set Dest to true<br>else<br>Clear Dest to false. |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A |

FBD Function
TIP: FBD Function is applicable to CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers only.
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Normal Scan | Numeric compare:<br>If SourceA and SourceB are not NANs and SourceA is less than or equal to SourceB.<br>Set Dest to true<br>else<br>Clear Dest to false. |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A<br>LE String Compare Flow Chart<br>SourceA.LEN and SourceB.LEN are handled as unsigned values. |

#### Affects Math Status Flags

No

#### Major/Minor Faults

See LE String Compare Flow Chart for faults.
See Index Through Arrays for array-indexing faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `LE(Source A)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### LIMIT — Limit (LIMIT)

- **Category:** Compare Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\compare-instructions\limit--limit-.txt

#### Operands

There are data conversion rules for mixing numeric data types within an instruction. See Data Conversions.
**Ladder Diagram**
| Operand | Data Type<br>CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Format | Description |
|---|---|---|---|---|
| Low Limit | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | immediate<br>tag | Value of lower limit. |
| Test | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | immediate<br>tag | Value to test against limits. |
| High Limit | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | immediate<br>tag | Value of upper limit. |

**Function Block Diagram**
FBD Block
| Operand | Data Type | Format | Description |
|---|---|---|---|
| LIMIT | FBD_LIMIT | tag | LIMIT structure |

Required/Default values: (not documented on page)

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in. |
| Rung-condition-in is true | See LIMIT Flow Chart (True)<br>If output is true<br>Set Rung-condition-out to true.<br>else<br>Clear Rung-condition-out to false. |
| Postscan | N/A |

**Function Block Diagram**
FBD Block
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| EnableIn is false | Set EnableOut to EnableIn. |
| EnableIn is true | Set EnableOut to EnableIn.<br>See LIM Flow Chart (True)<br>Dest = output |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A |

FBD Function
TIP: FBD Function is applicable to CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers only.
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Normal Scan | See LIMIT Flow Chart (True)<br>Dest = output |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A |

LIMIT Flow Chart (True)
#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `LIMIT(Low Limit, Test, High Limit)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### LT — Less Than (LT)

- **Category:** Compare Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\compare-instructions\less-than--lt-.txt

#### Operands

There are data conversion rules for mixing numeric data types within an instruction. See Data Conversions.
**Ladder Diagram**
Numeric Comparison
| Operand | Data Type<br>CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Format | Description |
|---|---|---|---|---|
| Source A | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL<br>TIME<br>TIME32<br>LTIME<br>DT<br>LDT | immediate<br>tag | Value to test against Source B |

Source B
SINT
INT
DINT
REAL
SINT
INT
DINT
LINT
USINT
UINT
UDINT
ULINT
REAL
LREAL
TIME
TIME32
LTIME
DT
LDT
immediate
tag
Value to test against Source A
TIP: See Time and date data types for a complete description of Relative Time (LTIME, TIME, and TIME32) and Absolute Time (LDT and DT) data types.
String Comparison
TIP: Immediate string literals are applicable to the CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers only.
| Operand | Data Type | Format | Description |
|---|---|---|---|
| Source A | String type | immediate literal value<br>tag | String to test against Source B |
| Source B | String type | immediate literal value<br>tag | String to test against Source A |

**Function Block Diagram**
FBD Block
| Operand | Data Type | Format | Description |
|---|---|---|---|
| LT | FBD_COMPARE | tag | LT structure |

Required/Default values: (not documented on page)

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in |
| Rung-condition-in is true | Numeric compare:<br>If Source A and Source B are not NANs and Source A is less than Source B.<br>Set Rung-condition-out to true<br>else<br>Clear Rung-condition-out to false. |

String compare:
See LES String Compare Flow Chart.
If output is false
Clear Rung-condition-out to false
else
Set Rung-condition-out to true
Postscan
N/A
**Function Block Diagram**
FBD Block
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| EnableIn is false | Set EnableOut to EnableIn |
| EnableIn is true | Numeric compare:<br>If SourceA and SourceB are not NANs and SourceA is less than SourceB.<br>Set Dest to true<br>else<br>Clear Dest to false. |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A |

FBD Function
TIP: FBD Function is applicable to CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers only.
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Normal Scan | Numeric compare:<br>Set EnableOut to EnableIn<br>If SourceA and SourceB are not NANs and SourceA is less than SourceB.<br>Set Dest to true<br>else<br>Clear Dest to false. |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A<br>LT String Compare Flow Chart<br>SourceA.LEN and SourceB.LEN are handled as unsigned values. |

#### Affects Math Status Flags

No

#### Major/Minor Faults

See LES String Compare Flow Chart below for faults.
See Index Through Arrays for array-indexing faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `LT(Source A)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### MEQ — Mask Equal To (MEQ)

- **Category:** Compare Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\compare-instructions\mask-equal-to--meq-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

There are data conversion rules for mixing numeric data types within an instruction. See Data Conversions.
**Ladder Diagram**
| Operand | Data Type<br>CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Format | Description |
|---|---|---|---|---|
| Source | SINT<br>INT<br>DINT | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT | immediate<br>tag | Value to test against Compare. |
| Mask | SINT<br>INT<br>DINT | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT | immediate<br>tag | Which bits to block or pass. |
| Compare | SINT<br>INT<br>DINT | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT | immediate<br>tag | Value to test against Source. |

**Function Block Diagram**
FBD Block
| Operand | Data Type | Format | Description |
|---|---|---|---|
| MEQ | FBD_MASK_EQUAL | tag | MEQ structure |

Required/Default values: (not documented on page)

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in. |
| Rung-condition-in is true | Refer to MEQ Flow Chart (True).<br>If output is true<br>Set Rung-condition-out to true<br>else<br>Clear Rung-condition-out to false |
| Postscan | N/A |

**Function Block Diagram**
FBD Block
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| EnableIn is false | Set EnableOut to EnableIn. |
| EnableIn is true | Set EnableOut to EnableIn.<br>Refer to MEQ Flow Chart (True).<br>If output is true<br>Set Dest to true<br>else<br>Clear Dest to false |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A |

FBD Function
TIP: FBD Function is applicable to CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers only.
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Normal Scan | Refer to MEQ Flow Chart (True).<br>If output is true<br>Set Dest to true<br>else<br>Clear Dest to false |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A |

MEQ Flow Chart (True)
#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `MEQ(Source, Mask, Compare)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### NE — Not Equal To (NE)

- **Category:** Compare Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\compare-instructions\not-equal-to--ne-.txt

#### Operands

There are data conversion rules for mixing numeric data types within an instruction. See Data Conversions.
**Ladder Diagram**
Numeric Comparison
| Operand | Data Type<br>CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Format | Description |
|---|---|---|---|---|
| Source A | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL<br>TIME<br>TIME32<br>LTIME<br>DT<br>LDT | immediate<br>tag | Value to test against Source B |

Source B
SINT
INT
DINT
REAL
SINT
INT
DINT
LINT
USINT
UINT
UDINT
ULINT
REAL
LREAL
TIME
TIME32
LTIME
DT
LDT
immediate
tag
Value to test against Source A
TIP: See Time and date data types for a complete description of Relative Time (LTIME, TIME, and TIME32) and Absolute Time (LDT and DT) data types.
String Comparison
TIP: Immediate string literals are only applicable to CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers.
| Operand | Data Type | Format | Description |
|---|---|---|---|
| Source A | String type | immediate literal value<br>tag | String to test against Source B |
| Source B | String type | immediate literal value<br>tag | String to test against Source A |

**Function Block Diagram**
FBD Block
| Operand | Data Type | Format | Description |
|---|---|---|---|
| NEQ | FBD_COMPARE | tag | NE structure |

Required/Default values: (not documented on page)

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in |
| Rung-condition-in is true | Numeric compare:<br>If Source A or Source B is NAN or Source A is not equal to Source B.<br>Set Rung-condition-out to true<br>else<br>Clear Rung-condition-out to false. |

String compare:
See NE String Compare Flow Chart.
If output is false
Clear Rung-condition-out to false
else
Set Rung-condition-out to true
Postscan
N/A
**Function Block Diagram**
FBD Block
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| EnableIn is false | Set EnableOut to EnableIn |
| EnableIn is true | Numeric compare:<br>Set EnableOut to EnableIn<br>If SourceA or SourceB is NAN or SourceA is not equal to SourceB.<br>Set Dest to true<br>else<br>Clear Dest to false. |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A |

FBD Function
TIP: FBD Function is applicable to CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers only.
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Normal Scan | Numeric compare:<br>If SourceA or SourceB is NAN or SourceA is not equal to SourceB.<br>Set Dest to true<br>else<br>Clear Dest to false. |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A<br>NE String Compare Flow Chart<br>SourceA.LEN and SourceB.LEN are handled as unsigned values. |

#### Affects Math Status Flags

No

#### Major/Minor Faults

See NE String Compare Flow Chart for faults.
See Index Through Arrays for array-indexing faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `NE(Source A)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

#### Related / reference pages (compact index)

#### TRUE — GT Flow Chart (True)

- (no summary)
- Full page text: `docs\raw-help\compare-instructions\gt-flow-chart--true-.txt`

#### OPERATORS — Valid operators

- This table lists the valid operators.
- Full page text: `docs\raw-help\compare-instructions\valid-operators.txt`

#### FILL — What is zero fill?

- There are two ways a smaller integer type can be converted to a larger one:
- Full page text: `docs\raw-help\compare-instructions\what-is-zero-fill-.txt`



## Compute/Math Instructions

The compute/math instructions evaluate arithmetic operations using an expression or a specific arithmetic instruction.

### ABS — Absolute Value (ABS)

- **Category:** Compute/Math Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\compute-math-instructions\absolute-value--abs-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers. Controller differences are noted where applicable

#### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structure operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
There are data conversion rules for mixing numeric data types within an instruction. See Data Conversions.
**Ladder Diagram**
| Operand | Data Type<br>CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Format | Description |
|---|---|---|---|---|
| Source | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | immediate<br>tag | Value of which to take the absolute value. |
| Dest | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | tag | Tag to store result of the instruction. |

**Function Block Diagram**
FBD Block
| Operand | Data Type | Format | Description |
|---|---|---|---|
| ABS | FBD_MATH_ADVANCED | tag | ABS structure |

Required/Default values: (not documented on page)

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in. |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in.<br>Dest = absolute value of Source. |
| Postscan | N/A |

**Function Block Diagram**
FBD Block
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| EnableIn is false. | Set EnableOut to EnableIn. |
| EnableIn is true | Dest = absolute value of Source.<br>If overflow occurs<br>Clear EnableOut to false.<br>else<br>Set EnableOut to true. |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A |

FBD Function
TIP: FBD Function is applicable to CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers only.
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Normal Scan | Dest = absolute value of Source |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A |

#### Affects Math Status Flags

Yes

#### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `ABS(Source, Dest)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### ADD — Add (ADD)

- **Category:** Compute/Math Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\compute-math-instructions\add--add-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers. Controller differences are noted where applicable

#### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structure operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
There are data conversion rules for mixing numeric data types within an instruction. See Data Conversions.
**Ladder Diagram**
| Operand | Data Type<br>CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Format | Description |
|---|---|---|---|---|
| SourceA | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL<br>LTIME*<br>TIME*<br>TIME32*<br>LDT*<br>DT* | immediate tag | Value to add to Source B |
| SourceB | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL<br>LTIME*<br>TIME*<br>TIME32*<br>LDT*<br>DT* | immediate tag | Value to add to Source A |
| Dest | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL<br>LTIME*<br>TIME*<br>TIME32*<br>LDT*<br>DT* | tag | Tag to store result of the instruction<br>NOTE: *Keep these considerations in mind when using relative time (LTIME, TIME32, TIME) and absolute time (LDT, DT) data types in ADD instructions:<br>If both Source A and Source B are relative time, the Dest must be relative time.<br>If Source A is relative time and Source B is absolute time or vice versa, the Dest must be absolute time.<br>In ADD instructions, Source A and Source B cannot both be absolute time.<br>See Time and date data types for a complete description of Relative Time (LTIME, TIME, and TIME32) and Absolute Time (LDT and DT) data types. |

**Function Block Diagram**
FBD Block
| Operand | Data Type | Format | Description |
|---|---|---|---|
| ADD | FBD_MATH | tag | ADD structure |

Required/Default values: (not documented on page)

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in Dest = Source A + Source B |
| Postscan | N/A |

**Function Block Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| EnableIn is false | Set EnableOut to EnableIn |
| EnableIn is true | Dest = SourceA + SourceB<br>If overflow occurs<br>Clear EnableOut to false<br>else<br>Set EnableOut to true |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A |

#### Affects Math Status Flags

Yes

#### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `ADD(SourceA, SourceB, Dest)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### CPT — Compute (CPT)

- **Category:** Compute/Math Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block, Structured Text)
- **Source:** docs\raw-help\compute-math-instructions\compute--cpt-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers. Controller differences are noted where applicable

#### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structure operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
There are data conversion rules for mixing numeric data types within an instruction. See Data Conversions.
**Ladder Diagram**
| Operand | Data Type<br>CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Format | Description | — |
|---|---|---|---|---|---|
| Dest | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | tag | Tag to store the result. |  |
| Expression | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | immediate<br>tag | An expression consisting of tags and/or immediate values separated by operators.<br>Formatting expressions<br>For each operator used in an expression, one or two operands (tags or immediate values) must be provided. Use the following table to format operators and operands within an expression.<br>For operators that operate on: | Use this format: |

Required/Default values: (not documented on page)

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in. |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in.<br>The instruction evaluates the expression and places the result in the Dest. |
| Postscan | N/A |

#### Affects Math Status Flags

Yes

#### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `CPT(Dest, Expression)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### DIV — Divide (DIV)

- **Category:** Compute/Math Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\compute-math-instructions\divide--div-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers. Controller differences are noted where applicable

#### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structure operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
There are data conversion rules for mixing numeric data types within an instruction. See Data Conversions.
**Ladder Diagram**
| Operand | Data Type<br>CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Format | Description |
|---|---|---|---|---|
| SourceA | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | immediate<br>tag | Value of the dividend |
| SourceB | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | immediate<br>tag | Value of the divisor |
| Dest | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | tag | Tag to store the result of the instruction. |

**Function Block Diagram**
FBD Block
| Operand | Data Type | Format | Description |
|---|---|---|---|
| DIV | FBD_MATH | tag | DIV structure |

Required/Default values: (not documented on page)

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in<br>Dest = Source A / Source B 1,2 |
| Postscan | N/A |

**Function Block Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| EnableIn is false | Set EnableOut to EnableIn |
| EnableIn is true | Dest = SourceA / SourceB 1,2<br>If overflow occurs<br>Clear EnableOut to false<br>else<br>Set EnableOut to true |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A |

FBD Function
TIP: FBD Function is applicable to CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers only.
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Normal Scan | Dest = SourceA / SourceB 1,2 |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A<br>1 If SourceB is zero the result will be SourceA for integer divides and 1.$ for floating point divides. This condition can also cause minor overflow faults.<br>2 For integer destination and source operands the result is truncated. |

#### Affects Math Status Flags

Yes

#### Major/Minor Faults

A minor fault will occur if:
| Fault Type | Fault Code | — |
|---|---|---|

Source_B = 0
4
4
See Index Through Arrays for array-indexing faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `DIV(SourceA, SourceB, Dest)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### MOD — Modulo (MOD)

- **Category:** Compute/Math Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\compute-math-instructions\modulo--mod-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers. Controller differences are noted where applicable

#### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structure operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
There are data conversion rules for mixing numeric data types within an instruction. See Data Conversions.
**Ladder Diagram**
These are the operands for Ladder Diagram.
| Operand | Data Type<br>CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Format | Description |
|---|---|---|---|---|
| Source A | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | immediate<br>tag | Value of the dividend. |
| Source B | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | immediate<br>tag | Value of the divisor. |
| Dest | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | tag | Tag to store result of the instruction. |

**Function Block Diagram**
FBD Block
| Operand | Data Type | Format | Description |
|---|---|---|---|
| MOD | FBD_MATH | tag | MOD structure |

Required/Default values: (not documented on page)

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in<br>Dest is set (to the remainder) as described in the Description section. |
| Postscan | N/A |

**Function Block Diagram**
FBD Block
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| EnableIn is false | Set EnableOut to EnableIn |
| EnableIn is true | Dest is set (to the remainder) as described in the Description section.<br>If an overflow occurs<br>Clear EnableOut to false<br>else<br>Set EnableOut to true |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A |

FBD Function
TIP: FBD Function is applicable to CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers only.
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Normal Scan | Dest is set (to the remainder) as described in the Description section. |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A<br>TIP: If Source B is 0, the result is 0 and a minor fault is generated. |

#### Affects Math Status Flags

Yes

#### Major/Minor Faults

A minor fault will occur if:
| Fault Type | Fault Code | — |
|---|---|---|

Source B = 0
4
4
See Index Through Arrays for array-indexing faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `MOD(Source A, Source B, Dest)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### MUL — Multiply (MUL)

- **Category:** Compute/Math Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\compute-math-instructions\multiply--mul-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers. Controller differences are noted where applicable

#### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structure operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
There are data conversion rules for mixing numeric data types within an instruction. See Data Conversions.
**Ladder Diagram**
| Operand | Data Type<br>CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Format | Description |
|---|---|---|---|---|
| Source A | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | immediate<br>tag | Value of the multiplicand. |
| Source B | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | immediate<br>tag | Value of the multiplier. |
| Dest | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | tag | Tag to store the result of the instruction. |

**Function Block Diagram**
FBD Block
| Operand | Data Type | Format | Description |
|---|---|---|---|
| MUL | FBD_MATH | tag | MUL structure |

Required/Default values: (not documented on page)

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in<br>Dest = Source A x Source B |
| Postscan | N/A |

**Function Block Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| EnableIn is false | Set EnableOut to EnableIn |
| EnableIn is true | Dest = SourceA x SourceB<br>If overflow occurs<br>Clear EnableOut to false<br>else<br>Set EnableOut to true |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A |

FBD Function
TIP: FBD Function is applicable to CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers only.
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Normal Scan | Dest = Source A x Source B |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A |

#### Affects Math Status Flags

Yes

#### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `MUL(Source A, Source B, Dest)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### NEG — Negate (NEG)

- **Category:** Compute/Math Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\compute-math-instructions\negate--neg-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers. Controller differences are noted where applicable

#### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structure operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
There are data conversion rules for mixing numeric data types within an instruction. See Data Conversions.
**Ladder Diagram**
| Operand | Data Type<br>CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Format | Description |
|---|---|---|---|---|
| Source | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | immediate<br>tag | Value to negate |
| Dest | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | tag | Tag to store result of the instruction. |

**Function Block Diagram**
FBD Block
| Operand | Data Type | Format | Description |
|---|---|---|---|
| NEG | FBD_MATH_ADVANCED | tag | NEG structure |

Required/Default values: (not documented on page)

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in. |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in.<br>Dest = 0 - Source. |
| Postscan | N/A |

**Function Block Diagram**
FBD Block
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| EnableIn is false | Set EnableOut to EnableIn. |
| EnableIn is true | Dest = 0 - Source.<br>If overflow occurs<br>Clear EnableOut to false<br>else<br>Set EnableOut to true |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A |

FBD Function
TIP: FBD Function is applicable to CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers only.
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Normal Scan | Dest = 0 - Source. |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A |

#### Affects Math Status Flags

Yes

#### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `NEG(Source, Dest)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### SQRT — Square Root (SQRT)

- **Category:** Compute/Math Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\compute-math-instructions\square-root--sqrt-.txt

#### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structure operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
There are data conversion rules for mixing numeric data types within an instruction. See Data Conversions.
**Ladder Diagram**
| Operand | Data Type<br>CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Format | Description |
|---|---|---|---|---|
| Source | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | immediate<br>tag | Computes the square root of this value. |
| Dest | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | tag | Tag to store the result of the instruction. |

**Function Block Diagram**
FBD Block
| Operand | Data Type | Format | Description |
|---|---|---|---|
| SQRT | FBD_MATH_ADVANCED | tag | SQRT structure |

Required/Default values: (not documented on page)

#### Description

If the Dest is not an LREAL/REAL, the instruction handles the fractional portion of the result as follows:
If the Source is:
(For CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers)
The fractional portion of the result:

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in. |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in.<br>Dest = square root of Source. |
| Postscan | N/A |

**Function Block Diagram**
FBD Block
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| EnableIn is false | Set EnableOut to EnableIn. |
| EnableIn is true | Dest. = square root of Source.<br>If overflow occurs<br>Clear EnableOut to false<br>else<br>Set EnableOut to true |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A |

FBD Function
TIP: FBD Function is applicable to CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers only.
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Normal Scan | Dest = square root of Source |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A |

#### Affects Math Status Flags

Yes

#### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `SQRT(Source, Dest)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### SUB — Subtract (SUB)

- **Category:** Compute/Math Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\compute-math-instructions\subtract--sub-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers. Controller differences are noted where applicable

#### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structure operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
There are data conversion rules for mixing numeric data types within an instruction. See Data Conversions.
**Ladder Diagram**
| Operand | Data Type<br>CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Format | Description |
|---|---|---|---|---|
| Source A | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL<br>LTIME*<br>TIME*<br>TIME32*<br>LDT*<br>DT* | immediate<br>tag | Value from which to subtract Source B. |
| Source B | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL<br>LTIME*<br>TIME*<br>TIME32*<br>LDT*<br>DT* | immediate<br>tag | Value to subtract from Source A. |
| Dest | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL<br>LTIME*<br>TIME*<br>TIME32*<br>LDT*<br>DT* | tag | Tag to store result of the instruction.<br>TIP: *Keep these considerations in mind when using relative time (LTIME, TIME32, TIME) and absolute time (LDT, DT) data types in SUB instructions:<br>If both Source A and Source B are relative time, the Dest must be relative time.<br>If Source A is relative time and Source B is absolute time or vice versa, the Dest must be absolute time.<br>In ADD instructions, Source A and Source B cannot both be absolute time.<br>See Time and date data types for a complete description of Relative Time (LTIME, TIME, and TIME32) and Absolute Time (LDT and DT) data types. |

**Function Block Diagram**
FBD Block
| Operand | Data Type | Format | Description |
|---|---|---|---|
| SUB | FBD_MATH | tag | SUB structure |

Required/Default values: (not documented on page)

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in<br>Dest = Source A - Source B |
| Postscan | N/A |

**Function Block Diagram**
FBD Block
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| EnableIn is false | Set EnableOut to EnableIn |
| EnableIn is true | Dest = SourceA - SourceB<br>If overflow occurs<br>Clear EnableOut to false<br>else<br>Set EnableOut to true |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A |

FBD Function
TIP: FBD Function is applicable to CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers only.
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Normal Scan | Dest = SourceA - SourceB |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A |

#### Affects Math Status Flags

Yes

#### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `SUB(Source A, Source B, Dest)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

#### Related / reference pages (compact index)

#### FUNCTIONS — FBD Functions

- FBD Functions are implemented in accordance with IEC 61131-3 Edition 3.
- Full page text: `docs\raw-help\compute-math-instructions\fbd-functions.txt`

#### OVERLOADING — Function Overloading

- Function overloading defines two or more functions with the same name but different signature, such as argument or return type.
- Full page text: `docs\raw-help\compute-math-instructions\function-overloading.txt`



## Debug Instructions

These instructions are compatible only with Studio 5000 Logix Emulate software, which enables emulating a Logix 5000 controller on a personal computer. These instructions are not compatible with emulated 5580 controllers.

### BPT — Breakpoints (BPT)

- **Category:** Debug Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block, Structured Text)
- **Source:** docs\raw-help\debug-instructions\breakpoints--bpt-.txt

#### Operands

There are data conversion rules for mixed data types within an instruction. See Data conversions.
**Ladder Diagram**
| Operand | Type | Format | Description |
|---|---|---|---|
| Format | String | Tag | A string that sets the formatting for the text that appears in the trace window for the breakpoint. |
| Trace This | BOOL, SINT, INT, DINT, REAL | Tag | The tag that has a value you want to display in the trace window. |

Required/Default values: (not documented on page)

#### Description

Breakpoints are programmed with the Breakpoint output instruction (BPT). When the inputs on a rung containing a BPT instruction are true, the BPT instruction stops program execution. The software displays a window indicating that the breakpoint triggered and the values that triggered it.
When a breakpoint triggers, the emulator displays a window informing you that a breakpoint occurred. The title bar of the window shows the slot containing the emulator that encountered the breakpoint.
When you click OK, the emulator resumes program execution. If the conditions that triggered the breakpoint persist, the breakpoint will recur.
In addition, the emulator opens a trace window for the breakpoint. The trace window displays information about the breakpoint and the values.
IMPORTANT: When a breakpoint triggers, you will not be able to edit your project until you permit the execution to continue. You can go online with the emulator to observe the state of your project, but you will not be able to edit it. If you try to accept a rung edit while a breakpoint is triggered, you will see a dialog box saying the controller is not in the correct mode.
String Format
With the Format string in the tracepoint and breakpoint instructions, you can control how the traced tags appear in the traces or breakpoint windows. The format of the string is:
heading:(text)%(type)
where heading is a text string identifying the tracepoint or breakpoint, text is a string describing the tag (or any other text you choose), and %(type) indicates the format of the tag. You need one type indicator for each tag you are tracing with the tracepoint or breakpoint instruction.
For example, you could format a tracepoint string as shown.
My tracepoint:Tag 1 = %e and Tag 2 = %d
The %e formats the first traced tag as double-precision float with an exponent, and %d formats the second traced tag as a signed decimal integer.
In this case, you would have a tracepoint instruction that has two Trace This operands (one for a REAL and one for an INT, although the value of any tag can be formatted with any flag).
The resulting tracepoint window that would appear when the tracepoint is triggered would look like the example.

#### Execution

| Condition | Action Taken |
|---|---|
| Prescan | The rung becomes false. |
| Rung-condition-in is false | The rung becomes false. |
| Rung-condition-in is true | The rung becomes true.<br>Execution jumps to the rung that contains the LBL instruction with the referenced label name. |
| Postscan | The rung becomes false. |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `BPT(Format, Trace This)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### TPT — Tracepoints (TPT)

- **Category:** Debug Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block, Structured Text)
- **Source:** docs\raw-help\debug-instructions\tracepoints--tpt-.txt

#### Operands

There are data conversion rules for mixed data types within an instruction. See Data conversions.
**Ladder Diagram**
| Operand | Type | Format | Description |
|---|---|---|---|
| Format | String | Tag | A string that sets the formatting for the trace reports (both on-screen and logged to disk). |
| Trace This | BOOL<br>SINT<br>INT<br>DINT<br>REAL | Tag | The tag you want to trace. |

Required/Default values: (not documented on page)

#### Description

Tracepoints are programmed with the tracepoint output instruction (TPT). When the inputs on a rung containing a TPT instruction are true, the TPT instruction writes a trace entry to a trace display or log file.
You can trace many tags with the TPT instruction. However, the formatting string can contain only 82 characters. Because the formatting string requires two characters for each tag you want to trace, you cannot trace more than 41 tags with a single TPT instruction. However, to separate tag data in your traces, you will need to include spaces and other formatting, thus reducing the number of tags that one TPT instruction can effectively trace to far fewer than 41.
String Format
With the Format string in the tracepoint and breakpoint instructions, you can control how the traced tags appear in the traces or breakpoint windows. The format of the string is as shown here:
heading:(text)%(type)
where heading is a text string identifying the tracepoint or breakpoint, text is a string describing the tag (or any other text you choose), and %(type) indicates the format of the tag. You need one type indicator for each tag you are tracing with the tracepoint or breakpoint instruction.
For example, you could format a tracepoint string as shown:
My tracepoint:Tag 1 = %e and Tag 2 = %d
The %e formats the first traced tag as double-precision float with an exponent, and %d formats the second traced tag as a signed decimal integer.
In this case, you have a tracepoint instruction that has two Trace This operands (one for a REAL and one for an INT, although the value of any tag can be formatted with any flag).
The resulting tracepoint window that would appear when the tracepoint is triggered would look like the example.

#### Execution

| Condition | Relay Ladder Action |
|---|---|
| Prescan | The rung becomes false. |
| Rung-condition-in is false | The rung becomes false. |
| Rung-condition-in is true | The rung becomes true. Execution jumps to the rung that contains the LBL instruction with the referenced label name. |
| Postscan | The rung becomes false. |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `TPT(Format, Trace This)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)



## Filter Instructions

The Filter instructions include these instructions:

### DERV — Derivative (DERV)

- **Category:** Filter Instructions
- **Languages:** Ladder Diagram, Function Block, Structured Text
- **Source:** docs\raw-help\filter-instructions\derivative--derv-.txt
- **Applies to:** This information applies to the CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| DERV tag | DERIVATIVE | structure | DERV structure |

Required/Default values: (not documented on page)

#### Structure members / status bits

**DERIVATIVE Structure**
| Input Parameter | Data Type | Description | — | — |
|---|---|---|---|---|
| EnableIn | BOOL | Enable input. If false, the instruction does not execute and outputs are not updated.<br>Default is true. |  |  |
| In | REAL | The analog signal input to the instruction.<br>Valid = any float<br>Default = 0.0 |  |  |
| Gain | REAL | Derivative multiplier<br>Valid = any float<br>Default = 1.0 |  |  |
| ByPass | BOOL | Request to bypass the algorithm. When ByPass is true, the instruction sets Out = In.<br>Default is false. |  |  |
| TimingMode | DINT | Selects timing execution mode.<br>0 = periodic mode<br>1 = oversampling mode<br>2 = Real time sampling mode<br>For more information about timing modes, see Function Block Attributes<br>Valid = 0 to 2<br>Default = 0 |  |  |
| OversampleDT | REAL | Execution time for oversample mode.<br>Valid = 0 to 4194.303 seconds<br>Default = 0 |  |  |
| RTSTime | DINT | Module update period for real time sampling mode<br>Valid = 1 to 32,767ms<br>Default = 1 |  |  |
| RTSTimeStamp | DINT | Module time stamp value for real time sampling mode.<br>Valid = 0 to 32,767ms<br>Default = 0<br>Output Parameter | Data Type | Description |
| EnableOut | BOOL | Indicates if instruction is enabled. Cleared to false if Out overflows. |  |  |
| Out | REAL | The calculated output of the algorithm. |  |  |
| DeltaT | REAL | Elapsed time between updates. This is the elapsed time in seconds used by the control algorithm to calculate the process output. |  |  |
| Status | DINT | Status of the function block. |  |  |
| InstructFault (Status.0) | BOOL | The instruction detected one of the following execution errors. This is not a minor or major controller error. Check the remaining status bits to determine what occurred. |  |  |
| TimingModeInv (Status.27) | BOOL | Invalid TimingMode value.<br>For more information about timing modes, see Function Block Attributes. |  |  |
| RTSMissed (Status.28) | BOOL | Only used in real time sampling mode. Set to true when<br>ABS (DeltaT - RTSTime) > 1 millisecond. |  |  |
| RTSTimeInv (Status.29) | BOOL | Invalid RTSTime value. |  |  |
| RTSTimeStampInv (Status.30) | BOOL | Invalid RTSTimeStamp value. |  |  |
| DeltaTInv (Status.31) | BOOL | Invalid DeltaT value. |  |  |

Structured Text
| Operand | Type | Format | Description |
|---|---|---|---|
| DERV tag | DERIVATIVE | structure | DERV structure<br>See Structured Text Syntax for more information on the syntax of expressions within structured text. |

#### Description

The DERV instruction supports a bypass input that lets you stop calculating the derivative and pass the signal directly to the output.
When Bypass is
The instruction uses this equation
Cleared and DeltaT > 0
where DeltaT is in seconds
Set

#### Execution

**Function Block**
| Condition/State | Action Taken |
|---|---|
| Prescan | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is false | EnableIn and EnableOut bits are cleared to false.<br>Structured Text: NA |
| Tag.EnableIn is true | EnableIn and EnableOut bits are set to true.<br>The instruction executes. |
| Instruction first run | N/A |
| Instruction first scan | Recalculate coefficients. |
| Postscan | EnableIn and EnableOut bits are cleared to false. |

**Structured Text**
| Condition/State | Action Taken |
|---|---|
| Prescan | See Prescan in the Function Block table. |
| Normal Execution | See Tag.EnableIn is true in the Function Block table. |
| Postscan | See Postscan in the Function Block table. |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
#### Examples

This example is the minimal legal programming of the DERV function block and is only used to show the neutral text and generated code for this instruction. This is for internal purposes only and is not a testable case.
Function Block
Structured Text
DERV_01.In := Speed_Reference;
DERV_01.Gain := Feedforward_Gain;
DERV(DERV_01);
PI_01.In := Speed_Reference - Speed_feedback;
PI_01.Kp := Proportional_Gain;
PI_01.Wld := Integral_Gain;
PI(PI_01);
regulator_out := DERV_01.Out + PI_01.Out;
Filter Instructions
Filter Instructions
Instruction Set
Filter Instructions
Function Block Attributes
Common Attributes
Structured Text Syntax

#### L5K / ladder text form

Operand order (L5K-style positional form): `DERV(DERV tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### HPF — High Pass Filter (HPF)

- **Category:** Filter Instructions
- **Languages:** Function Block, Structured Text (NOT available in: Ladder Diagram)
- **Source:** docs\raw-help\filter-instructions\high-pass-filter--hpf-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

**Function Block**
| Operand | Type | Format | Description | — | — |
|---|---|---|---|---|---|
| HPF tag | FILTER_HIGH_PASS | structure | HPF structure<br>Input Parameter | Data Type | Description |
| EnableIn | BOOL | Enable input. If false, the instruction does not execute and outputs are not updated.<br>Default is true. |  |  |  |
| In | REAL | The analog signal input to the instruction.<br>Valid = any float<br>Default = 0.0 |  |  |  |
| Initialize | BOOL | Request to initialize filter control algorithm. When true, the instruction sets Out = In.<br>Default is false. |  |  |  |
| WLead | REAL | The lead frequency in radians/second. If WLead < minimum or WLead > maximum, the instruction sets the appropriate bit in Status and limits WLead.<br>Valid = see Description section below for valid ranges.<br>Default = 0.0 |  |  |  |
| Order | REAL | Order of the filter. Order controls the sharpness of the cutoff. If Order is invalid, the instruction sets the appropriate bit in Status and uses Order = 1.<br>Valid = 1 to 3<br>Default = 1 |  |  |  |
| OversampleDT | REAL | Execution time for oversample mode.<br>Valid = 0 to 4194.303 seconds<br>Default = 0 |  |  |  |
| RTSTime | DINT | Module update period for real time sampling mode<br>Valid = 1 to 32,767ms<br>Default = 1 |  |  |  |
| RTSTimeStamp | DINT | Module time stamp value for real time sampling mode.<br>Valid = 0 to 32,767ms<br>Default = 0<br>Output Parameter | Data Type | Description |  |
| EnableOut | BOOL | Indicates if instruction is enabled. Cleared to false if Out overflows. |  |  |  |
| Out | REAL | The calculated output of the algorithm. |  |  |  |
| DeltaT | REAL | Elapsed time between updates. This is the elapsed time in seconds used by the control algorithm to calculate the process output. |  |  |  |
| Status | DINT | Status of the function block. |  |  |  |
| InstructFault (Status.0) | BOOL | The instruction detected one of the following execution errors. This is not a minor or major controller error. Check the remaining status bits to determine what occurred. |  |  |  |
| WLeadInv (Status.1) | BOOL | WLead < minimum value or WLead > maximum value. |  |  |  |
| OrderInv (Status.2) | BOOL | Invalid Order value. |  |  |  |
| TimingModeInv (Status.27) | BOOL | Invalid TimingMode value.<br>For more information about timing modes, see Function Block Attributes. |  |  |  |
| RTSMissed (Status.28) | BOOL | Only used in real time sampling mode. Set to true when<br>ABS (DeltaT - RTSTime) > 1 millisecond. |  |  |  |
| RTSTimeInv (Status.29) | BOOL | Invalid RTSTime value. |  |  |  |
| RTSTimeStampInv (Status.30) | BOOL | Invalid RTSTimeStamp value. |  |  |  |
| DeltaTInv (Status.31) | BOOL | Invalid DeltaT value. |  |  |  |

**Structured Text**
| Operand | Type | Format | Description |
|---|---|---|---|
| HPF tag | FILTER_HIGH_PASS | Structure | HPF structure<br>See Structured Text Syntax for more information on the syntax of expressions within structured text. |

Required/Default values: (not documented on page)

#### Description

The HPF instruction uses the Order parameter to control the sharpness of the cutoff. The HPF instruction is designed to execute in a task where the scan rate remains constant.
The HPF instruction uses these equations:
When:
The instruction uses this transfer function:
Order = 1
Order = 2
Order = 3
with these parameter limits (where DeltaT is in seconds):
Parameter
Limitations
WLead first order
LowLimit
WLead second order
LowLimit
WLead third order
LowLimit
HighLimit
Whenever the value computed for the output is invalid, NAN, or  INF, the instruction sets Out = the invalid value. When the value computed for the output becomes valid, the instruction initializes the internal parameters and sets Out = In.

#### Execution

**Function Block**
| Condition/State | Action Taken |
|---|---|
| Prescan | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is false | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is true | EnableIn and EnableOut are set to true.<br>The instruction executes. |
| Instruction first run | N/A |
| Instruction first scan | Recalculate coefficients. |
| Postscan | EnableIn and EnableOut bits are cleared to false. |

**Structured Text**
| Condition/State | Action Taken |
|---|---|
| Prescan | See Prescan in the Function Block table. |
| Normal Execution | See Tag.EnableIn is true in the Function Block table. |
| Postscan | See Postscan in the Function Block table. |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `HPF(HPF tag, EnableIn, In, Initialize, WLead, Order, OversampleDT, RTSTime, RTSTimeStamp, EnableOut, Out, DeltaT, Status, InstructFault, WLeadInv, OrderInv, TimingModeInv, RTSMissed, RTSTimeInv, RTSTimeStampInv, DeltaTInv)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### LDL2 — Second-Order Lead Lag (LDL2)

- **Category:** Filter Instructions
- **Languages:** Function Block, Structured Text (NOT available in: Ladder Diagram)
- **Source:** docs\raw-help\filter-instructions\second-order-lead-lag--ldl2-.txt
- **Applies to:** This information applies to the CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| LDL2 tag | LEAD_LAG_SEC_ORDER | Structure | LDL2 structure |

Required/Default values: (not documented on page)

#### Description

The LDL2 instruction filter is used in reference forcing and feedback forcing control methodologies. The LDL2 instruction is designed to execute in a task where the scan rate remains constant.
The LDL2 instruction uses these equations:
When:
The instruction uses this Laplace transfer function:
Order = 1
Order = 2
with these parameter limits (where DeltaT is in seconds):
Parameter
Limitations
WLead first order
LowLimit
WLead second order
LowLimit
HighLimit
WLead:WLag ratio
If WLead > WLag, no limitations
If WLag > WLead:
No minimum limitation for WLag:WLead
First order maximum for WLag:WLead = 40:1 and the instruction limits WLag to enforce this ratio
Second order maximum for WLag:WLead = 10:1 and the instruction limits WLag to enforce this ratio
ZetaLead second order only
LowLimit = 0.0
HighLimit = 4.0
ZetaLag second order only
LowLimit = 0.05
HighLimit = 4.0
Whenever the value computed for the output is invalid, NAN, or  INF, the instruction sets Out = the invalid value. When the value computed for the output becomes valid, the instruction initializes the internal parameters and sets Out = In.

#### Execution

**Function Block**
| Condition/State | Action Taken |
|---|---|
| Prescan | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is false | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is true | EnableIn and EnableOut bits are set to true.<br>The instruction executes. |
| Instruction first run | N/A |
| Instruction first scan | Recalculate coefficients. |
| Postscan | EnableIn and EnableOut bits are cleared to false. |

**Structured Text**
| Condition/State | Action Taken |
|---|---|
| Prescan | See Prescan in the Function Block table. |
| Normal Execution | See Tag.EnableIn is true in the Function Block table. |
| Postscan | See Postscan in the Function Block table. |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `LDL2(LDL2 tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### LPF — Low Pass Filter (LPF)

- **Category:** Filter Instructions
- **Languages:** Function Block, Structured Text (NOT available in: Ladder Diagram)
- **Source:** docs\raw-help\filter-instructions\low-pass-filter--lpf-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| LPF tag | FILTER_LOW_PASS | Structure | LPF structure |

Required/Default values: (not documented on page)

#### Description

The LPF instruction uses the Order parameter to control the sharpness of the cutoff. The LPF instruction is designed to execute in a task where the scan rate remains constant.
The LPF instruction uses these equations:
When:
The instruction uses this Laplace transfer function:
Order = 1
Order = 2
Order = 3
with these parameters limits (where DeltaT is in seconds):
Parameter
Limitations
WLag first order
LowLimit
WLag second order
LowLimit
WLag third order
LowLimit
HighLimit
Whenever the value computed for the output is invalid, NAN, or  INF, the instruction sets Out = the invalid value. When the value computed for the output becomes valid, the instruction initializes the internal parameters and sets Out = In.

#### Execution

**Function Block**
| Condition/State | Action Taken |
|---|---|
| Prescan | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is false | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is true | EnableIn and EnableOut bits are set to true.<br>The instruction executes. |
| Instruction first run | N/A |
| Instruction first scan | Recalculate coefficients. |
| Postscan | EnableIn and EnableOut bits are cleared to false. |

**Structured Text**
| Condition/State | Action Taken |
|---|---|
| Prescan | See Prescan in the Function Block table. |
| Normal Execution | See Tag.EnableIn is true in the Function Block table. |
| Postscan | See Postscan in the Function Block table. |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `LPF(LPF tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### NTCH — Notch Filter (NTCH)

- **Category:** Filter Instructions
- **Languages:** Function Block, Structured Text (NOT available in: Ladder Diagram)
- **Source:** docs\raw-help\filter-instructions\notch-filter--ntch-.txt
- **Applies to:** This information applies to the CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| NTCH tag | FILTER_NOTCH | Structure | NTCH structure |

Required/Default values: (not documented on page)

#### Description

The NTCH instruction uses the Order parameter to control the sharpness of the cutoff. The QFactor parameter controls the width and the depth ratio of the notch. The NTCH instruction is designed to execute in a task where the scan rate remains constant.
The NTCH instruction uses this equation:
where i is the Order operator with these parameters limits (where DeltaT is in seconds):
Parameter
Limitations
WNotch second order
LowLimit
WNotch fourth order
LowLimit
HighLimit
QFactor
LowLimit = 0.5
HighLimit = 100.0
Whenever the value computed for the output is invalid, NAN, or  INF, the instruction sets Out = the invalid value. When the value computed for the output becomes valid, the instruction initializes the internal parameters and sets Out = In.

#### Execution

**Function Block**
| Condition/State | Action Taken |
|---|---|
| Prescan | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is false | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is true | EnableIn and EnableOut bits are set to true.<br>The instruction executes. |
| Instruction first run | N/A |
| Instruction first scan | Recalculate coefficients. |
| Postscan | EnableIn and EnableOut bits are cleared to false. |

**Structured Text**
| Condition/State | Action Taken |
|---|---|
| Prescan | See Prescan in the Function Block table. |
| Normal Execution | See Tag.EnableIn is true in the Function Block table. |
| Postscan | See Postscan in the Function Block table. |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `NTCH(NTCH tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)



## For/Break Instructions

Use the FOR instruction to repeatedly call a subroutine. Use the BRK instruction to interrupt the execution of a subroutine.

### BRK — Break (BRK)

- **Category:** For/Break Instructions
- **Languages:** Ladder Diagram
- **Source:** docs\raw-help\for-break-instructions\break--brk-.txt
- **Applies to:** This information applies to the CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | N/A |
| Rung-condition-in is true | The instruction executes. |
| Postscan | N/A |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
#### Example

When enabled, the BRK instruction stops executing the current routine and returns to the instruction that follows the calling FOR instruction.
Ladder Diagram
This is the routine2:

#### L5K / ladder text form

Operand order: (not documented on page)
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### FOR — For (FOR)

- **Category:** For/Break Instructions
- **Languages:** Ladder Diagram
- **Source:** docs\raw-help\for-break-instructions\for--for-.txt
- **Applies to:** This information applies to the CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

**Ladder Diagram**
| Operand | Type | Format | Description |
|---|---|---|---|
| Routine name | ROUTINE | tag | Subroutine that is invoked each time the FOR loop executes. |
| Index | DINT | tag | Counts how many times the routine has been executed |
| Initial value | SINT<br>INT<br>DINT | immediate<br>tag | Value at which to start the index |
| Terminal value | SINT<br>INT<br>DINT | immediate<br>tag | Value at which to stop executing the routine |
| Step size | SINT<br>INT<br>DINT | immediate<br>tag | Amount to add to the index each time the FOR instruction executes the routine |

Required/Default values: (not documented on page)

#### Description

(not documented on page)

#### Execution

| Condition/State | Action |
|---|---|
| Prescan | The instruction will prescan the named subroutine if it has never been prescanned before.<br>Tip: If recursive FOR instruction exist to the same subroutine, or multiple FOR instruction exist (non-recursive) to the same subroutine, the subroutine is pre-scanned only once. This is also true if the subordinate was prescanned by a JSR. |
| Rung-condition-in is false | N/A |
| Rung-condition-in is true | See the following FOR Flow Chart (True). |
| Postscan | The instruction will postscan the named subroutine exactly once. |

FOR Flow Chart (True)
#### Affects Math Status Flags

No

#### Major/Minor Faults

A major fault will occur if:
| Fault type | Fault code | — |
|---|---|---|
| The nesting level limit > 25 | 4 | 94 |

_(Leftmost column header not documented on page; rows list condition | fault type | fault code.)_

the subroutine is an SFC and it is already executing (recursive call)
4
82
See Common Attributes for operand-related faults.
#### Examples

When enabled, the FOR instruction repeatedly executes routine_2 and increments value_2 by 1 each time. When value_2 is > 50000 or a BRK instruction is enabled, the FOR instruction no longer executes routine_2.

#### L5K / ladder text form

Operand order (L5K-style positional form): `FOR(Routine name, Index, Initial value, Terminal value, Step size)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)



## Input/Output Instructions

The input/output instructions read or write data to or from the controller or a block of data to or from another module on another network.

### GSV / SSV — Get System Value (GSV) and Set System Value (SSV)

- **Category:** Input/Output Instructions
- **Languages:** Ladder Diagram, Function Block, Structured Text
- **Source:** docs\raw-help\input-output-instructions\get-system-value--gsv--and-set-system-value--ssv-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

There are data conversion rules for mixed data types within an instruction. See Data Conversion.
Ladder Diagram and Structured Text
| Operand | Type | Format | Description |
|---|---|---|---|
| Class name | name | The name of object class |  |
| Instance name | name | The name of specific object, when object requires name |  |
| Attribute name | name | The attribute of object<br>The data type depends on the attribute you select |  |
| Destination (GSV) | SINT<br>INT<br>DINT<br>REAL<br>structure<br>TIME32<br>TIME<br>DT<br>LDT | tag | The destination for attribute data |
| Source (SSV) | SINT<br>INT<br>DINT<br>REAL<br>structure<br>TIME32<br>TIME<br>LTIME<br>DT<br>LDT | tag | The tag that contains data you want to copy to the attribute<br>TIP: See Time and date data types for a complete description of Relative Time (LTIME, TIME, and TIME32) and Absolute Time (LDT and DT) data types.<br>TIP: When you use the GSV Instruction with the WallClock class and the CSTOffset attribute with the TIME32 data type, you must create the TIME32 data type tag a TIME32[2] array tag. |

Required/Default values: (not documented on page)

#### Description

The GSV/SSV instructions get and set controller status data that is stored in objects. The controller stores status data in objects. There is no status file, as in the PLC-5 processor.
When true, the GSV instruction retrieves the specified information and places it in the destination. When true, the SSV instruction sets the specified attribute with data from the source.
When you enter a GSV/SSV instruction, the programming software displays the valid object classes, object names, and attribute names for each instruction. For the GSV instruction, you can get values for all the attributes. For the SSV instruction, the software displays only those attributes you can set (SSV).
NOTE: CAUTION: Use the SSV instructions carefully. Making changes to objects can cause unexpected controller operation or injury to personnel.
You must test and confirm that the instructions do not change data that you do not want to change.
The SSV instructions write and the GSV instructions read past a member into other members of a tag. If the tag is too small, the instructions do not write or read the data. They log a minor fault instead.

#### Execution

**Ladder Diagram**
| Condition | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | N/A |
| Rung-condition-in is true | The instruction executes. |
| Postscan | N/A |

**Structured Text**
| Condition | Action Taken |
|---|---|
| Prescan | See Prescan in the Ladder Diagrams table. |
| Normal Execution | See rung-condition-in is true in the Ladder Diagrams table. |
| Postscan | See Postscan in the Ladder Diagrams table. |

#### Major/Minor Faults

A minor fault will occur if:
| Fault Type | Fault Code | — |
|---|---|---|
| There is an invalid object address | 4 | 5 |
| The specified object that does not support GSV/SSV | 4 | 6 |
| There is an invalid attribute | 4 | 6 |
| There was not enough information supplied for an SSV instruction | 4 | 6 |

_(Leftmost column header not documented on page; rows list condition | fault type | fault code.)_

The GSV destination was not large enough to hold the requested data
4
7
See Common Attributes for operand-related faults.
#### Example 1

Member_A is too small for the attribute. So the GSV instruction writes the last value to Member_B.

#### Example 2

My_Tag is too small for the attribute. So the GSV instruction stops and logs a minor fault. The Destination tag remains unchanged.
GSV/SSV Objects define each object’s attributes and their associated data types. For example, the MajorFaultRecord attribute of the Program object requires a DINT[11] data type.

#### Example

Ladder Diagrams
Structured Text
GSV (Program,THIS,LASTSCANTIME,dest1);
SSV (Program, THIS, MinorFaultRecord, src[0]);
Input/Output Instructions
Input/Output Instructions
Input/Output Instructions
Input/Output Instructions
Input/Output Instructions
Input/Output Instructions
Instruction Set

#### L5K / ladder text form

Operand order (L5K-style positional form): `GSV(Class name, Instance name, Attribute name, Destination, Source)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### IOT — Immediate Output (IOT)

- **Category:** Input/Output Instructions
- **Languages:** Ladder Diagram, Structured Text (NOT available in: Function Block)
- **Source:** docs\raw-help\input-output-instructions\immediate-output--iot-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers. Controller differences are noted where applicable

#### Operands

**Ladder Diagram**
| Operand | TYPE | FORMAT | DESCRIPTION |
|---|---|---|---|
| Update Tag | Tag | Tag that contains data you want to copy to the attribute tag that you want to update; either:<br>Output tag of an I/O module or Produced tag |  |

**Structured Text**
The operands are the same as those for the ladder diagram IOT instruction.
See Structured Text Syntax for more information on the syntax of expressions within structured text.
Required/Default values: (not documented on page)

#### Description

The IOT instruction overrides the requested packet interval (RPI) of an output connection and sends fresh data over the connection.
An output connection is a connection that is associated with the output tag of an I/O module or with a produced tag. If the connection is for a produced tag, the IOT instruction also sends the event trigger to the consuming controller. This allows the IOT instruction to trigger an event task in the consuming controller.
To use an IOT instruction and a produced tag to trigger an event task in a consumer controller, check the Programmatically (IOT Instruction) Send Event Trigger to Consumer checkbox on the Connection tab of the Tag Properties dialog box.
TIP: For CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers , when controlling 5069 I/O over a remote network, an optimization is used to group module connections configured with the same RPI rate into one packet for sending over the network. If the IOT is used on one of these tags, the IOT may cause immediate update of some data tags for other modules that are configured at the same RPI and in the same backplane and are being grouped together with that tag. If this is not desirable, it can be avoided by making the RPI not exactly equal to the RPI other module connections.
TIP: When using this instruction with a ControlLogix Redundancy system, outputs controlled by this instruction may not be bumpless during a redundancy switchover.
The type of network between the controllers determines when the consuming controller receives the new data and event trigger via the IOT instruction.
Over this network
The consuming device receives the data and event trigger
Backplane
Immediately
EtherNet/IP
Immediately
ControlNet
Within the actual packet interval (API) of the consumed tag (connection)
The following diagrams compare the receipt of data via an IOT instruction over EtherNet/IP and ControlNet networks.

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | N/A |
| Rung-condition-in is true | The instruction updates the connection of the specified tag resets the RPI timer of the connection. |
| Postscan | N/A |

**Structured Text**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Normal execution | See rung-condition-in is true in the Ladder Diagram |
| Postscan | N/A |

#### Affects Math Status Flags

No

#### L5K / ladder text form

Operand order (L5K-style positional form): `IOT(Update Tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### MSG — Message (MSG)

- **Category:** Input/Output Instructions
- **Languages:** Ladder Diagram, Structured Text (NOT available in: Function Block)
- **Source:** docs\raw-help\input-output-instructions\message--msg-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

**Ladder Diagram**
| Operand | Type | Format | Description |
|---|---|---|---|
| Message | MSG | tag | Message structure |

**Structured Text**
| Operand | Type | Format | Description |
|---|---|---|---|
| Message | MSG | tag | Message structure<br>See Structured Text Syntax for more information on the syntax of expressions within structured text. |

Required/Default values: (not documented on page)

#### Description

The MSG instruction transfers elements of data. This is a transitional instruction:
In ladder diagram, toggle the EnableIn from cleared to set each time the instruction executes.
The size of each element depends on the data types you specify and the type of message command you use.
Where
Description
1
EnableIn is true
.EN is set
.EW is set
connection is opened
2
message is sent
.ST is set
.EW is cleared
3
message is done or errored EnableIn is false
.DN or .ER is set
.ST is cleared
connection is closed (if .EN_CC = 0)
.EN is cleared (because the EnableIn is false)
4
EnableIn is true and .DN or .ER was previously set
.EN is set
.EW is set
connection is opened
.DN or .ER is cleared
5
message is sent
.ST is set
.EW is cleared
6
message is done or errored and EnableIn is still true
.DN or .ER is set
.ST is cleared
connection is closed (if .EN_CC = 0)
7
EnableIn goes false and .DN or .ER is set
.EN is cleared

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | The .EWS, .ST, .DN, and .ER bits are cleared. |
| Rung-condition-in is false | See MSG Flow Chart (False) |
| Rung-condition-in is true | See MSG Flow Chart (True) |
| Postscan | N/A |

**Structured Text**
| Condition/State | Action Taken |
|---|---|
| Prescan | See Prescan in the Ladder Diagram table |
| Normal execution | See MSG Flow Chart (True) |
| Postscan | See Postscan in the Ladder Diagram table |

MSG Flow Chart (False)
MSG Flow Chart (True)
#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `MSG(Message)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### REF — Reference (REF)

- **Category:** Input/Output Instructions
- **Languages:** (not documented on page)
- **Source:** docs\raw-help\input-output-instructions\reference--ref-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

| Operand | Type | Format | Description |
|---|---|---|---|
| Source | AXIS_CIP_DRIVE<br>AXIS_CONSUMED<br>AXIS_GENERIC_DRIVE<br>AXIS_SERVO<br>AXIS_SERVO_DRIVE<br>AXIS_VIRTUAL COORDINATE_SYSTEM | Immediate Tag | Name of the axis or coordinate system to reference. |
| Reference | REF_TO_AXIS_CIP_DRIVE<br>REF_TO_AXIS_CONSUMED<br>REF_TO_AXIS_GENERIC_DRIVE<br>REF_TO_AXIS_SERVO<br>REF_TO_AXIS_SERVO_DRIVE<br>REF_TO_AXIS_VIRTUAL<br>REF_TO_COORDINATE_SYSTEM | Tag | Name of the reference to be populated. |

Required/Default values: (not documented on page)

#### Description

(not documented on page)

#### Execution

| Condition/State | Action Taken |
|---|---|
| Prescan | The instruction uses the Source address to populate the Reference. |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in. The instruction uses the Source address to populate the Reference. |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in. The instruction uses the Source address to populate the Reference. |
| Postscan | The instruction uses the Source address to populate the Reference.<br>Error Codes<br>None specific to this instruction. |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction.
#### Example

Relay Ladder
Structured Text
REF(AxisCip, Ref_AxisCip);

#### L5K / ladder text form

Operand order (L5K-style positional form): `REF(Source, Reference)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

#### Related / reference pages (compact index)

#### VALUES — Access System Values

- This procedure will help you to get or use status information about your Logix 5000 controller.
- Full page text: `docs\raw-help\input-output-instructions\access-system-values.txt`

#### OBJECT — Access the AddOnInstructionDefinition Object

- The AddOnInstructionDefinition object lets you customize instructions for sets of commonly-used logic, provides a common interface to this logic, and provides documentation for the instruction.
- Full page text: `docs\raw-help\input-output-instructions\access-the-addoninstructiondefinition-object.txt`

#### OBJECT — Access the ALARMBUFFER object

- The ALARMBUFFER object is part of the Publisher/Subscriber infrastructure.
- Full page text: `docs\raw-help\input-output-instructions\access-the-alarmbuffer-object.txt`

#### OBJECT — Access the Axis object

- The AXIS object provides status information about an axis.
- Full page text: `docs\raw-help\input-output-instructions\access-the-axis-object.txt`

#### OBJECT — Access the Controller object

- The Controller object provides status information about controller execution.
- Full page text: `docs\raw-help\input-output-instructions\access-the-controller-object.txt`

#### OBJECT — Access the ControllerDevice object

- The ControllerDevice object identifies the physical hardware of the controller.
- Full page text: `docs\raw-help\input-output-instructions\access-the-controllerdevice-object.txt`

#### OBJECT — Access the CoordinateSystem object

- The COORDINATESYSTEM object provides status information about motion coordinate system execution.
- Full page text: `docs\raw-help\input-output-instructions\access-the-coordinatesystem-object.txt`

#### OBJECT — Access the CST object

- The coordinated system time (CST) object provides coordinated system time for the devices in one chassis.
- Full page text: `docs\raw-help\input-output-instructions\access-the-cst-object.txt`

#### OBJECT — Access the DF1 object

- The DF1 object provides an interface to the DF1 communication driver.
- Full page text: `docs\raw-help\input-output-instructions\access-the-df1-object.txt`

#### OBJECT — Access the FaultLog object

- The FaultLog object provides fault information about the controller.
- Full page text: `docs\raw-help\input-output-instructions\access-the-faultlog-object.txt`

#### OBJECT — Access the HardwareStatus object

- The HardwareStatus object is used to obtain status information about the UPS, fans, and temperatures with GSV instructions for the CompactLogix 5480 controller projects.
- Full page text: `docs\raw-help\input-output-instructions\access-the-hardwarestatus-object.txt`

#### OBJECT — Access the Message object

- Access the Message object through the GSV/SSV instructions.
- Full page text: `docs\raw-help\input-output-instructions\access-the-message-object.txt`

#### OBJECT — Access the Module object

- The Module object provides status information about a module.
- Full page text: `docs\raw-help\input-output-instructions\access-the-module-object.txt`

#### OBJECT — Access the MotionGroup object

- The MOTIONGROUP object provides status information about a group of axes for the servo module.
- Full page text: `docs\raw-help\input-output-instructions\access-the-motiongroup-object.txt`

#### OBJECT — Access the Program object

- The Program object provides status information about a program.
- Full page text: `docs\raw-help\input-output-instructions\access-the-program-object.txt`

#### OBJECT — Access the Redundancy object

- The REDUNDANCY object provides status information about the redundancy system.
- Full page text: `docs\raw-help\input-output-instructions\access-the-redundancy-object.txt`

#### OBJECT — Access the Routine object

- The Routine object provides status information about a routine.
- Full page text: `docs\raw-help\input-output-instructions\access-the-routine-object.txt`

#### OBJECT — Access the Safety object

- The Safety Controller object provides safety status and safety signature information.
- Full page text: `docs\raw-help\input-output-instructions\access-the-safety-object.txt`

#### OBJECT — Access the Task object

- The TASK object provides status information about a task.
- Full page text: `docs\raw-help\input-output-instructions\access-the-task-object.txt`

#### OBJECT — Access the TimeSynchronize object

- The TIMESYNCHRONIZE object provides a Common Industrial Protocol (CIP) interface to the IEEE 1588 (IEC 61588) Standard for a precision clock synchronization protocol for networked measurement and control systems.
- Full page text: `docs\raw-help\input-output-instructions\access-the-timesynchronize-object.txt`

#### OBJECT — Access the WallClockTime object

- The WallClockTime object provides a timestamp that the controller can use for scheduling.
- Full page text: `docs\raw-help\input-output-instructions\access-the-wallclocktime-object.txt`

#### INFORMATION — Determine Controller Memory Information

- This is information is not applicable to CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers.
- Full page text: `docs\raw-help\input-output-instructions\determine-controller-memory-information.txt`

#### CODES — DeviceNet Status Codes

- The following are the DeviceNet Status Codes.
- Full page text: `docs\raw-help\input-output-instructions\devicenet-status-codes.txt`

#### DATA — Get and Set System Data

- The controller stores system data in objects.
- Full page text: `docs\raw-help\input-output-instructions\get-and-set-system-data.txt`

#### OBJECTS — GSV/SSV Objects

- When entering a GSV/SSV instruction, specify the object and its attribute to access.
- Full page text: `docs\raw-help\input-output-instructions\gsv-ssv-objects.txt`

#### EXAMPLE — GSV/SSV Programming Example

- The following examples use GSV instruction to get fault information.
- Full page text: `docs\raw-help\input-output-instructions\gsv-ssv-programming-example.txt`

#### OBJECTS — GSV/SSV Safety Objects

- For safety tasks, the GSV and SSV instructions are more restricted.
- Full page text: `docs\raw-help\input-output-instructions\gsv-ssv-safety-objects.txt`

#### CODES — Major fault types and codes

- Refer to the Logix 5000 Controller Fault Codes spreadsheet for a complete list of fault codes.
- Full page text: `docs\raw-help\input-output-instructions\major-fault-types-and-codes.txt`

#### CODES — Minor fault types and codes

- The following are the minor fault types and codes.
- Full page text: `docs\raw-help\input-output-instructions\minor-fault-types-and-codes.txt`

#### 00FF — Module Faults: 16#0000 - 16#00ff

- These are the module faults: 16#0000 - 16#00ff
- Full page text: `docs\raw-help\input-output-instructions\module-faults--16-0000---16-00ff.txt`

#### 01FF — Module Faults: 16#0100 - 16#01ff

- These are the module faults: 16#0100 - 16#01ff
- Full page text: `docs\raw-help\input-output-instructions\module-faults--16-0100---16-01ff.txt`

#### 02FF — Module Faults: 16#0200 - 16#02ff

- These are the module faults: 16#0200 - 16#02ff.
- Full page text: `docs\raw-help\input-output-instructions\module-faults--16-0200---16-02ff.txt`

#### 03FF — Module Faults: 16#0300 - 16#03ff

- These are the module faults: 16#0300 - 16#03ff
- Full page text: `docs\raw-help\input-output-instructions\module-faults--16-0300---16-03ff.txt`

#### 08FF — Module Faults: 16#0800 - 16#08ff

- These are the module faults: 16#0800 - 16#08ff
- Full page text: `docs\raw-help\input-output-instructions\module-faults--16-0800---16-08ff.txt`

#### FDFF — Module Faults: 16#fd00 - 16#fdff

- The module faults: 16#fd00 - 16#fdff.
- Full page text: `docs\raw-help\input-output-instructions\module-faults--16-fd00---16-fdff.txt`

#### FEFF — Module Faults: 16#fe00 - 16#feff

- The module faults: 16#fe00 - 16#feff.
- Full page text: `docs\raw-help\input-output-instructions\module-faults--16-fe00---16-feff.txt`

#### FFFF — Module Faults: 16#ff00 - 16#ffff

- These are the module faults: 16#ff00 - 16#ffff.
- Full page text: `docs\raw-help\input-output-instructions\module-faults--16-ff00---16-ffff.txt`

#### FLAGS — Monitor Status Flags

- The controller supports status keywords you can use in your logic to monitor specific events:
- Full page text: `docs\raw-help\input-output-instructions\monitor-status-flags.txt`

#### EXAMPLES — MSG Configuration Examples

- The following examples show source and destination tags and elements for different controller combinations.
- Full page text: `docs\raw-help\input-output-instructions\msg-configuration-examples.txt`

#### TYPE — Select the Message Type

- After entering the MSG instruction and specifying the MESSAGE structure, select the Configuration tab of the Message Configuration dialog to specify the details of the message.
- Full page text: `docs\raw-help\input-output-instructions\select-the-message-type.txt`

#### MESSAGES — Specify PLC-2 Messages

- The PLC-2 message types are designed for PLC-2 processors.
- Full page text: `docs\raw-help\input-output-instructions\specify--p2--messages.txt`

#### MESSAGES — Specify PLC-3 Messages

- The PLC-3 message types are designed for PLC-3 processors.
- Full page text: `docs\raw-help\input-output-instructions\specify--p3--messages.txt`

#### MESSAGES — Specify PLC-5 Messages

- Use the PLC-5 message types to communicate with PLC-5 controllers.
- Full page text: `docs\raw-help\input-output-instructions\specify--p5--messages.txt`

#### MESSAGES — Specify SLC Messages

- Use the SLC message types to communicate with SLC and MicroLogix controllers.
- Full page text: `docs\raw-help\input-output-instructions\specify--slc--messages.txt`

#### MESSAGES — Specify Block Transfer Messages

- The block-transfer message types are used to communicate with block-transfer modules over a Universal Remote I/O network.
- Full page text: `docs\raw-help\input-output-instructions\specify-block-transfer-messages.txt`

#### MESSAGES — Specify CIP Messages

- The CIP Data Table Read and Write message types transfer data between Logix 5000 controllers.
- Full page text: `docs\raw-help\input-output-instructions\specify-cip-messages.txt`

#### DETAILS — Specify the Communication Details

- Set up a broadcast in ladder logic or structured text programs.
- Full page text: `docs\raw-help\input-output-instructions\specify-the-communication-details.txt`



## License Instructions

Use the License instruction to verify licenses in a project.

### LV — License Validation (LV)

- **Category:** License Instructions
- **Languages:** Ladder Diagram, Function Block, Structured Text
- **Source:** docs\raw-help\license-instructions\license-validation--lv-.txt
- **Applies to:** Controllers: Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

**Ladder Diagram**
| Operand | Type | Format | Description |
|---|---|---|---|
| Vendor Code | DINT | immediate | Unique number identifying the vendor of the license associated with a routine or Add-On Instruction.<br>Accepts an immediate integer value in the range of 0 to 2,147,483,647. |
| Product Code | DINT | immediate | Unique number identifying the product code of the license associated with a routine or Add-On Instruction.<br>Accepts an immediate integer value in the range of 0 to 2,147,483,647. |

Required/Default values: (not documented on page)

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | N/A |
| Rung-condition-in is true | Numeric compare"<br>If the license is valid and used in the project<br>Set Rung-condition-out to true<br>else<br>Clear Rung-condition-out to false |
| Postscan | N/A |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction.
#### L5K / ladder text form

Operand order (L5K-style positional form): `LV(Vendor Code, Product Code)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)



## Logical and Move Instructions

These instructions are used to perform logical operations on and move output data.

### DFF — D Flip-Flop (DFF)

- **Category:** Logical and Move Instructions
- **Languages:** Function Block, Structured Text (NOT available in: Ladder Diagram)
- **Source:** docs\raw-help\logical-and-move-instructions\d-flip-flop--dff-.txt
- **Applies to:** This information applies to the CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| DFF tag | FLIP_FLOP_D | structure | DFF structure |

Required/Default values: (not documented on page)

#### Description

When Clear is set, the instructions clears Q and sets QNot. Otherwise, if Clock is set and Clockn-1 is cleared, the instruction sets Q=D and sets QNot = NOT (D).
The instruction sets Clockn-1 = Clock state every scan.

#### Execution

**Function Block**
| Condition/State | Action Taken |
|---|---|
| Prescan | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is false | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is true | EnableIn and EnableOut bits are set to true.<br>The instruction executes. |
| Instruction first run | Clockn-1 is set to 1.<br>Qn-1 is cleared to 0. |
| Instruction first scan | Previous input Clock state is set True.<br>Previous output Q state is set False. |
| Postscan | EnableIn and EnableOut bits are cleared to false. |

**Structured Text**
| Condition/State | Action Taken |
|---|---|
| Prescan | See Prescan in the Function Block table. |
| Normal Execution | See Tag.EnableIn is true in the Function Block table. |
| Postscan | See Postscan in the Function Block table. |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `DFF(DFF tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### JKFF — JK Flip-Flop (JKFF)

- **Category:** Logical and Move Instructions
- **Languages:** Function Block, Structured Text (NOT available in: Ladder Diagram)
- **Source:** docs\raw-help\logical-and-move-instructions\jk-flip-flop--jkff-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| JKFF tag | FLIP_FLOP_JK | Structure | JKFF structure |

Required/Default values: (not documented on page)

#### Description

When Clear is set, the instructions clears Q and sets QNot. Otherwise, if Clock is set and Clockn-1 is cleared, the instruction toggles Q and QNot.
The instruction sets Clockn-1 = Clock state every scan.

#### Execution

**Function Block**
| Condition/State | Action Taken |
|---|---|
| Prescan | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is false | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is true | EnableIn and EnableOut bits are set to true.<br>The instruction executes. |
| Instruction first run | Clockn-1 is set to 1.<br>Qn-1 is cleared to 0. |
| Instruction first scan | Previous input Clock states is set to True.<br>Previous output Q state is False. |
| Postscan | EnableIn and EnableOut bits are cleared to false. |

**Structured Text**
| Condition/State | Action Taken |
|---|---|
| Prescan | See Prescan in the Function Block table. |
| Normal Execution | See Tag.EnableIn is true in the Function Block table. |
| Postscan | See Postscan in the Function Block table. |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `JKFF(JKFF tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### RESD — Reset Dominant (RESD)

- **Category:** Logical and Move Instructions
- **Languages:** Ladder Diagram, Function Block, Structured Text
- **Source:** docs\raw-help\logical-and-move-instructions\reset-dominant--resd-.txt
- **Applies to:** Controllers: Compact GuardLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, Compact GuardLogix 5480, and ControlLogix 5580 controllers

#### Operands

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| RESD tag | DOMINANT_RESET | structure | RESD structure |

Required/Default values: (not documented on page)

#### Structure members / status bits

**DOMINANT_RESET Structure**
| Input Parameter | Data Type | Description | — | — |
|---|---|---|---|---|
| EnableIn | BOOL | Enable input. If cleared, the instruction does not execute and outputs are not updated.<br>Default is set. |  |  |
| Set | BOOL | Set input to the instruction.<br>Default is cleared. |  |  |
| Reset | BOOL | Reset input to the instruction.<br>Default is cleared.<br>Output Parameter | Data Type | Description |
| EnableOut | BOOL | Indicates if instruction is enabled. |  |  |
| Out | BOOL | The output of the instruction. |  |  |
| OutNot | BOOL | The inverted output of the instruction.<br>Structured text<br>See Structured Text Syntax for more information on the syntax of expressions within structured text. |  |  |

#### Description

The Reset Dominant instruction uses the Set and Reset input parameters to control latched output parameters Out and OutNot. The Reset input has precedence over the Set input.
Out will be latched true whenever the Set input parameter is set true. Setting the Reset parameter to true will override the current state of Out, setting Out to false.
When Reset returns to false, Out will be latched to the current state of the Set input parameter. OutNot will be set to the opposite state of Out.

#### Execution

**Function Block**
| Condition/State | Action Taken |
|---|---|
| Prescan | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is false | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is true | EnableIn and EnableOut bits are set to true.<br>The instruction executes. |
| Instruction first run | Out bit is set to false. OutNot is set to true. |
| Instruction first scan | N/A |
| Postscan | EnableIn and EnableOut bits are cleared to false. |

**Structured Text**
| Condition/State | Action Taken |
|---|---|
| Prescan | See Prescan in the Function Block table. |
| Normal Execution | See Tag.EnableIn is true in the Function Block table. |
| Postscan | See Postscan in the Function Block table. |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Common Attributes for fault related attributes.
#### Example

When Set is true and Reset is false, Out is set true. When Reset is true, Out is cleared. The Reset input has precedence over the Set input. The RESD instruction sets OutNot to the opposite state of Out.
Function Block
Structured Text
RESD_01.Set := set_input;
RESD_01.Reset := reset_input;
RESD(RESD_01);
out_output := RESD_01.Out;
outNot_output := RESD_01.OutNot;

#### L5K / ladder text form

Operand order (L5K-style positional form): `RESD(RESD tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### SETD — Set Dominant (SETD)

- **Category:** Logical and Move Instructions
- **Languages:** Function Block, Structured Text (NOT available in: Ladder Diagram)
- **Source:** docs\raw-help\logical-and-move-instructions\set-dominant--setd-.txt

#### Operands

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|

SETD tag
DOMINANT_SET
structure
SETD structure
Structured text
| Operand | Type | Format | Description |
|---|---|---|---|
| SETD tag | DOMINANT_SET | structure | SETD structure<br>See Structured Text Syntax for more information on the syntax of expressions within structured text. |

Required/Default values: (not documented on page)

#### Description

The Set Dominant instruction uses the Set and Reset input parameters to control latched output parameters Out and OutNot. The Set input has precedence over the Reset input.
Out will be latched true whenever the Set input parameter is set true. Setting the Reset parameter to true will set Out to false only if the Set input is false. OutNot will be set to the opposite state of Out.

#### Execution

| Condition/State | Action Taken |
|---|---|
| Prescan | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is false | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is true | EnableIn and EnableOut bits are set to true.<br>The instruction executes. |
| Instruction first run | Out bit is set to true. OutNot is cleared to false. |
| Instruction first scan | N/A |
| Postscan | EnableIn and EnableOut bits are cleared to false. |

**Structured Text**
| Condition/State | Action Taken |
|---|---|
| Prescan | See Prescan in the Function Block table. |
| Normal Execution | See Tag.EnableIn is true in the Function Block table. |
| Postscan | See Postscan in the Function Block table. |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
#### L5K / ladder text form

Operand order: (not documented on page)
(L5K text form is not documented on the help page; operand order taken from the operand table.)



## Math Conversion Instructions

The math conversion instructions convert values.

### BCD_TO — Convert to Integer (BCD_TO)

- **Category:** Math Conversion Instructions
- **Languages:** Ladder Diagram, Function Block Diagram, Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\math-conversion-instructions\convert-to-integer--bcd-to-.txt

#### Description

The BCD_TO instruction converts a BCD value (Source) to a decimal value and stores the result in the Destination.
This formula is used for calculations when source is 32bits:
Destination =(16#Source8*107)+ (16#Source7*106)+ (16#Source6*105)+( 16#Source5*104)+ (16#Source4*103)+(16#Source3*102)+ (16#Source2*101)+( 16#Source1*100)
For example:
Source = 16#1234_567E
Destination = (1*107)+(2*106)+(3*105)+ (4*104)+(5*103)+(6*102)+(7*101)+ (14*100)=12345684

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in. |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in.<br>Dest = decimal value of source with BCD value. |
| Postscan | N/A |

**Function Block Diagram**
FBD Block
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| EnableIn is false | Set EnableOut to EnableIn. |
| EnableIn is true | Dest = decimal value of source with BCD value If overflow occurs<br>Clear EnableOut to false.<br>else<br>Set EnableOut to true. |
| Instruction first scan | N/A |
| Instruction first run | N/A |
| Postscan | N/A |

#### Affects Math Status Flags

Yes

#### Major/Minor Faults

Controllers
#### L5K / ladder text form

Operand order: (not documented on page)
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### DEG — Degrees (DEG)

- **Category:** Math Conversion Instructions
- **Languages:** Ladder Diagram, Function Block Diagram, Function Block (NOT available in: Structured Text)
- **Source:** docs\raw-help\math-conversion-instructions\degrees--deg-.txt

#### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structure operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
There are data conversion rules for mixing numeric data types within an instruction. See Data conversions.
**Ladder Diagram**
| Operand | Data Type<br>CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Format | Description |
|---|---|---|---|---|
| Source | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | Immediate<br>tag | Value to convert to degrees |
| Destination | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | tag | Tag to store the result |

**Function Block Diagram**
FBD Block
| Operand | Type | Format | Description |
|---|---|---|---|
| DEG | FBD_MATH_ADVANCED | tag | DEG structure |

FBD Function
TIP: FBD Function is applicable to CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers only.
| Input Operands (Left Pins) | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Description | — | — |
|---|---|---|---|---|
| Source | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | Value to convert to degrees<br>Output Operand (Right Pin) | Data Type<br>CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers | Description |
| Dest | REAL<br>LREAL | Result of the function<br>See FBD Functions. |  |  |

Required/Default values: (not documented on page)

#### Description

The DEG instruction uses this algorithm:
Source*180/pi = Source*57.29578

#### Execution

**Ladder Diagram**
| Condition/State | Action taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in. |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in.<br>Dest = degree value of the Source. |
| Postscan | N/A |

**Function Block Diagram**
**Function Block**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| EnableIn is false | Set EnableOut to EnableIn. |
| EnableIn is true | Dest = degree value of the Source.<br>If overflow occurs<br>Clear EnableOut to false<br>else<br>Set EnableOut to true. |
| Instruction first scan | N/A |
| Instruction first run | N/A |
| Postscan | N/A |

FBD Function
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Normal Scan | Dest = DEG(Source) |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A |

#### Affects Math Status Flags

Yes

#### Major/Minor Faults

Controllers
#### L5K / ladder text form

Operand order (L5K-style positional form): `DEG(Source, Destination)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### RAD — Radian (RAD)

- **Category:** Math Conversion Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\math-conversion-instructions\radian--rad-.txt

#### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structure operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
There are data conversion rules for mixing numeric data types within an instruction. See Data conversions.
**Ladder Diagram**
| Operand | Data Type<br>CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Format | Description |
|---|---|---|---|---|
| Source | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | Immediate<br>tag | Value to convert to radians |
| Destination | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | tag | Tag to store the result |

**Function Block Diagram**
FBD Block
| Operand | Type | Format | Description |
|---|---|---|---|
| RAD | FBD_MATH_ADVANCED | tag | RAD structure |

FBD Function
TIP: FBD Function is applicable to CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers only.
| Input Operands (Left Pins) | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Description | — | — |
|---|---|---|---|---|
| Source | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | Value to convert to radians<br>Output Operand (Right Pin) | CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers<br>Data Type | Description |
| Dest | REAL<br>LREAL | Result of the function. |  |  |

Required/Default values: (not documented on page)

#### Description

The RAD instruction uses this algorithm:
Deg2RadConvFactor=pi/180= 0.017453292
Destination = Source * Deg2RadConvFactor

#### Execution

**Ladder Diagram**
| Condition/State | Action taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in. |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in.<br>Dest = radian value of the Source. |
| Postscan | N/A |

**Function Block Diagram**
FBD Block
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| EnableIn is false | Set EnableOut to EnableIn. |
| EnableIn is true | Dest = radian value of the Source.<br>If overflow occurs<br>Clear EnableOut to false.<br>else<br>Set EnableOut to true. |
| Instruction first scan | N/A |
| Instruction first run | N/A |
| Postscan | N/A |

FBD Function
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Normal Scan | Dest = RAD(Source) |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A |

#### Affects Math Status Flags

Yes

#### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `RAD(Source, Destination)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### TO_BCD — Convert to BCD (TO_BCD)

- **Category:** Math Conversion Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\math-conversion-instructions\convert-to-bcd--to-bcd-.txt

#### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structure operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
There are data conversion rules for mixing numeric data types within an instruction. See Data conversions.
**Ladder Diagram**
| Operand | Data Type<br>CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Format | Description |
|---|---|---|---|---|
| Source | SINT<br>INT<br>DINT | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT | Immediate<br>tag | Value to convert to BCD<br>0  Source  99,999,999 |
| Destination | SINT<br>INT<br>DINT | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT | tag | Tag to store the result |

**Function Block Diagram**
FBD Block
| Operand | Type | Format | Description |
|---|---|---|---|
| TO_BCD tag | FBD_CONVERT | Structure | TO_BCD structure |

Required/Default values: (not documented on page)

#### Description

BCD is the Binary Coded Decimal number system that expresses individual decimal digits (0-9) in a 4-bit binary notation.
Source
Destination
Destination Type
Negative source < 0
0
Source > 9,999, 999,999, 999,999
16#9999_9999_9999_9999
ULINT
Source > 9,999, 999,999, 999,999
16#9999_9999_9999_9999
LINT
Source > 99,999,999
16#9999_9999
UDINT
Source > 99,999,999
16#9999_9999
DINT
Source > 99,999,999
16#9999
UINT
Source > 99,999,999
16#9999
INT
Source > 99,999,999
16#99
USINT
Source > 99,999,999
16#99
SINT

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A. |
| Rung-condition-in is false | N/A. |
| Rung-condition-in is true | The controller converts the Source to BCD and places the result in the Destination. |
| Postscan | N/A. |

**Function Block Diagram**
FBD Block
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Tag.EnableIn is false. | EnableOut is cleared to false |
| Tag.EnableIn is true | Dest = the result of computation in BCD value.<br>If overflow occurs<br>Clear EnableOut to false.<br>else<br>Set EnableOut to true. |
| Instruction first scan | N/A |
| Instruction first run | N/A |
| Postscan | N/A |

#### Affects Math Status Flags

Yes

#### Major/Minor Faults

See Common Attributes for operand related faults.
A minor fault will occur if:
| Fault type | Fault code | — |
|---|---|---|
| feature is enabled and overflow detected and Source < 0 | 4 | 4 |
| feature is enabled and overflow detected and Source > 99,999,999 / 9,999, 999,999, 999,999 | 4 | 4 |
| feature is enabled and overflow detected | 4 | 4 |

_(Leftmost column header not documented on page; rows list condition | fault type | fault code.)_

#### L5K / ladder text form

Operand order (L5K-style positional form): `TO_BCD(Source, Destination)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### TRUNC — Truncate (TRUNC)

- **Category:** Math Conversion Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\math-conversion-instructions\truncate--trn-.txt

#### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structure operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
There are data conversion rules for mixing numeric data types within an instruction. See Data conversions.
**Ladder Diagram**
| Operand | Data Type<br>CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Format | Description |
|---|---|---|---|---|
| Source | SINT<br>INT<br>DINT<br>REAL | REAL<br>LREAL | immediate<br>tag | Value to truncate. |
| Destination | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | tag | Tag to store the result of the instruction. |

**Function Block Diagram**
FBD Block
| Operand | Type | Format | Description |
|---|---|---|---|
| TRUNC | FBD_TRUNCATE | tag | TRN structure |

FBD Function
| Input Operands (Left Pins) | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Description | — | — |
|---|---|---|---|---|
| Source | REAL<br>LREAL | Value to truncate<br>Output Operand (Right Pin) | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Description |
| Dest | LINT | Result of the function.<br>See FBD Functions. |  |  |

Required/Default values: (not documented on page)

#### Description

Truncating does not round the value; rather, the non-fractional part remains the same, regardless of the value of the fractional part.

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A. |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in. |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in.<br>Dest = Truncated value of the Source. |
| Postscan | N/A. |

**Function Block Diagram**
FBD Block
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| EnableIn is false | Set EnableOut to EnableIn. |
| EnableIn is true | Dest = Truncated value of the Source.<br>If overflow occurs<br>Clear EnableOut to false.<br>else<br>Set EnableOut to true. |
| Instruction first scan | N/A |
| Instruction first run | N/A |
| Postscan | N/A |

FBD Function
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Normal Scan | Dest = Truncated value of the Source. |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A |

#### Affects Math Status Flags

Yes

#### Major/Minor Faults

None specific to this instruction. See Index through arrays for array-indexing faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `TRUNC(Source, Destination)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)



## Move/Logical Instructions

The Move instructions modify and move bits.

### AND — Bitwise And (AND)

- **Category:** Move/Logical Instructions
- **Languages:** Ladder Diagram, Function Block Diagram, Function Block (NOT available in: Structured Text)
- **Source:** docs\raw-help\move-logical-instructions\bitwise-and--and-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers. Controller differences are noted where applicable

#### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structure operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
There are data conversion rules for mixing numeric data types within an instruction. See Data Conversions.
**Ladder Diagram**
| Operand | Data Type<br>CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Format | Description |
|---|---|---|---|---|
| Source A | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | immediate<br>tag | Value to AND with Source B. //Float includes REAL and LREAL data types.<br>Tip: Float inputs are converted to integer which may cause an overflow. |
| Source B | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | immediate<br>tag | Value to AND with Source A.<br>Tip: Float inputs are converted to integer which may cause an overflow. |
| Dest | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | tag | Tag to store result of the instruction.<br>Tip: If the destination type is Float, the resultant value will be converted to Float.<br>TIP: When integer promotion is required for the inputs, the smaller type is converted to the larger type using zero extension. |

**Function Block**
| Operand | Data Type | Format | Description |
|---|---|---|---|
| AND | FBD_LOGICAL | tag | AND structure |

Required/Default values: (not documented on page)

#### Description

When enabled, the instruction evaluates the bitwise AND operation: Dest = A AND B
If the bit in
Source A is:
And the bit in
Source B is:
The bit in the
Dest is:
0
0
0
0
1
0
1
0
0
1
1
1

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in<br>Dest is set as described in the Description section. |
| Postscan | N/A |

**Function Block**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| EnableIn is false | Set EnableOut to EnableIn |
| EnableIn is true | Set EnableOut to EnableIn<br>Dest is set as described in the Description section. |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A |

FBD Function
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Normal Scan | Dest = SourceA AND SourceB |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A |

#### Affects Math Status Flags

Yes

#### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `AND(Source A, Source B, Dest)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### BAND — Boolean AND (BAND)

- **Category:** Move/Logical Instructions
- **Languages:** Function Block Diagram (NOT available in: Ladder Diagram, Structured Text)
- **Source:** docs\raw-help\move-logical-instructions\boolean-and--band-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

**Function Block Diagram**
FBD Block
| Operand | Data Type | Format | Description |
|---|---|---|---|
| BAND tag | FBD_BOOLEAN_AND | structure | BAND structure |

Required/Default values: (not documented on page)

#### Description

(not documented on page)

#### Execution

**Function Block Diagram**
FBD Block
| Condition/State | Action Taken |
|---|---|
| Prescan | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is false | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is true | EnableIn and EnableOut bits are set to true.<br>The instruction executes as described in the Operation section. |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | EnableIn and EnableOut bits are cleared to false. |

FBD Function
TIP: FBD Function is applicable to CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers only.
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Normal Scan | Out = In1 AND In2 |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction.
#### L5K / ladder text form

Operand order (L5K-style positional form): `BAND(BAND tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### BNOT — Boolean NOT (BNOT)

- **Category:** Move/Logical Instructions
- **Languages:** Function Block Diagram (NOT available in: Ladder Diagram, Structured Text)
- **Source:** docs\raw-help\move-logical-instructions\boolean-not--bnot-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

**Function Block Diagram**
FBD Block
| Operand | Data Type | Format | Description |
|---|---|---|---|
| BNOT tag | FBD_BOOLEAN_NOT | structure | BNOT structure |

Required/Default values: (not documented on page)

#### Description

(not documented on page)

#### Execution

**Function Block Diagram**
FBD Block
| Condition/State | Action Taken | — |
|---|---|---|
| Prescan | EnableIn and EnableOut bits are cleared to false. |  |
| Tag.EnableIn is false | EnableIn and EnableOut bits are cleared to false. |  |
| Tag.EnableIn is true | EnableIn and EnableOut bits are set to true.<br>The instruction executes as described in the Operation section. |  |
| Instruction first run | N/A |  |
| Instruction first scan | N/A |  |
| Postscan | EnableIn and EnableOut bits are cleared to false.<br>FBD Functions<br>TIP: FBD Function is applicable to CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers only.<br>Condition/State | Action Taken |
| Prescan | N/A |  |
| Normal Scan | The instruction executes as described in the Operation section. |  |
| Instruction first run | N/A |  |
| Instruction first scan | N/A |  |
| Postscan | N/A |  |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction.
#### L5K / ladder text form

Operand order (L5K-style positional form): `BNOT(BNOT tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### BOR — Boolean OR (BOR)

- **Category:** Move/Logical Instructions
- **Languages:** Function Block Diagram (NOT available in: Ladder Diagram, Structured Text)
- **Source:** docs\raw-help\move-logical-instructions\boolean-or--bor-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers. Controller differences are noted where applicable

#### Operands

**Function Block Diagram**
FBD Block
| Operand | Data Type | Format | Description |
|---|---|---|---|
| BOR tag | FBD_BOOLEAN_OR | structure | BOR structure |

Required/Default values: (not documented on page)

#### Description

(not documented on page)

#### Execution

**Function Block Diagram**
FBD Block
| Condition/State | Action Taken |
|---|---|
| Prescan | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is false | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is true | EnableIn and EnableOut bits are set to true. The instruction executes as described in the Operation section. |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | EnableIn and EnableOut bits are cleared to false. |

FBD Function
TIP: FBD Function is applicable to CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers only.
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Normal Scan | Out = In1 OR In2 |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction.
#### L5K / ladder text form

Operand order (L5K-style positional form): `BOR(BOR tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### BTD — Bit Field Distribute (BTD)

- **Category:** Move/Logical Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block, Structured Text)
- **Source:** docs\raw-help\move-logical-instructions\bit-field-distribute--btd-.txt
- **Applies to:** This information applies to the CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

There are data conversion rules for mixed data types within an instruction. See Data Conversion.
**Ladder Diagram**
| Operand | Type | Format | Description |
|---|---|---|---|
| Source | SINT<br>INT<br>DINT | immediate<br>tag | Tag that contains the bits to move |
| Source bit | DINT | immediate (0-31) | Number of the bit (lowest bit number) from where to start the move<br>Must be within the valid range for the Source data type |
| Destination | SINT<br>INT<br>DINT | tag | Tag where to move the bits |
| Destination bit | DINT | immediate (0-31) | The number of the bit to which the data should be moved must be within the valid range for the Destination data type. |
| Length | DINT | immediate (1-32) | Number of bits to move |

Required/Default values: (not documented on page)

#### Description

When enabled, the BTD instruction copies a group of bits from the Source to the Destination. The group of bits is identified by the Source bit (lowest bit number of the Source) and the Length (number of bits to copy). The Destination bit identifies the lowest bit number to start with in the Destination. The Source remains unchanged.
If the length of the bit field extends beyond the Destination, the instruction does not save the extra bits. Any extra bits do not wrap to the next word.
A SINT or INT tag is converted to a DINT value by zero-fill.

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false. | N/A |
| Rung-condition-in is true. | The instruction copies and shifts the Source bits to the Destination. |
| Postscan | N/A |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `BTD(Source, Source bit, Destination, Destination bit, Length)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### BTDT — Bit Field Distribute with Target (BTDT)

- **Category:** Move/Logical Instructions
- **Languages:** Ladder Diagram, Function Block, Structured Text
- **Source:** docs\raw-help\move-logical-instructions\bit-field-distribute-with-target--btdt-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers. Controller differences are noted where applicable

#### Operands

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| BTDT tag | FBD_BIT_FIELD_DISTRIBUTE | structure | BTDT structure |

**Structured Text**
| Input Parameter | Data Type | Description | — | — |
|---|---|---|---|---|
| EnableIn | BOOL | If cleared, the instruction does not execute and outputs are not updated. If set, the instruction executes.<br>Default is set. |  |  |
| Source | DINT | Input value containing the bits to move to Destination.<br>Valid = any integer |  |  |
| SourceBit | DINT | The bit position in Source (lowest bit number from where to start the move).<br>Valid = 0-31 |  |  |
| Length | DINT | Number of bits to move.<br>Valid = 1-32 |  |  |
| DestBit | DINT | The bit position in Dest (lowest bit number to start copying bits into).<br>Valid = 0-31 |  |  |
| Target | DINT | Input value to move to Dest prior to moving bits from the Source.<br>Valid = any integer<br>Output Parameter | Data Type | Description |
| EnableOut | BOOL | Indicates if instruction is enabled. |  |  |
| Dest | DINT | Result of the bit move operation.<br>See Structured Text Syntax for information on the syntax of expressions within structured text. |  |  |

Required/Default values: (not documented on page)

#### Description

When true, the BTDT instruction first copies the Target to the Destination, and copies a group of bits from the Source to the Destination. The group of bits is identified by the Source bit (lowest bit number of the group) and the Length (number of bits to copy). The Destination bit identifies the lowest bit number bit to start with in the Destination. The Source and Target remains unchanged.
If the length of the bit field extends beyond the Destination, the instruction does not save the extra bits. Any extra bits do not wrap to the next word.

#### Execution

**Function Block**
| Condition/State | Action Taken |
|---|---|
| Prescan | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is false | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is true | EnableIn and EnableOut bits are set to true.<br>The instruction executes. |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | EnableIn and EnableOut bits are cleared to false. |

**Structured Text**
| Condition/State | Action Taken |
|---|---|
| Prescan | See Prescan in the Function Block table. |
| Normal Execution | See Tag.EnableIn is true in the Function Block table. |
| Postscan | See Postscan in the Function Block table. |

#### Affects Math Status Flags

Yes

#### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
#### Example

Step 1
The controller copies Target into Dest.
Step 2
The SourceBit and the Length specify which bits in Source to copy into Dest. Starting at DestBit, Source and Target remain unchanged.
Function Block
Structured Text
BTDT_01.Source := sourceSTX;
BTDT_01.SourceBit := source_bitSTX;
BTDT_01.Length := LengthSTX;
BTDT_01.DestBit := dest_bitSTX;
BTDT_01.Target := TargetSTX;
BTDT(BTDT_01);
distributed_value := BTDT_01.Dest;

#### L5K / ladder text form

Operand order (L5K-style positional form): `BTDT(BTDT tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### BXOR — Boolean Exclusive OR (BXOR)

- **Category:** Move/Logical Instructions
- **Languages:** Function Block Diagram (NOT available in: Ladder Diagram, Structured Text)
- **Source:** docs\raw-help\move-logical-instructions\boolean-exclusive-or--bxor-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

**Function Block Diagram**
FBD Block
| Operand | Data Type | Format | Description |
|---|---|---|---|
| BXOR tag | FBD_BOOLEAN_XOR | Structure | BXOR structure |

Required/Default values: (not documented on page)

#### Description

(not documented on page)

#### Execution

**Function Block Diagram**
FBD Block
| Condition/State | Action Taken |
|---|---|
| Prescan | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is false | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is true | EnableIn and EnableOut bits are set to true.<br>The instruction executes as described in the Operation section. |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | EnableIn and EnableOut bits are cleared to false. |

FBD Function
TIP: FBD Function is applicable to CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers only.
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Normal Scan | Out = In1 XOR In2 |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction.
#### L5K / ladder text form

Operand order (L5K-style positional form): `BXOR(BXOR tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### CLR — Clear (CLR)

- **Category:** Move/Logical Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block, Structured Text)
- **Source:** docs\raw-help\move-logical-instructions\clear--clr-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structure operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
The CLR instruction supports elementary data types. See Elementary Data Types.
**Ladder Diagram**
| Operand | Data Type<br>CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Format | Description |
|---|---|---|---|---|
| Dest | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL<br>LTIME<br>TIME<br>TIME32<br>LDT<br>DT | tag | Tag to clear.<br>TIP: See Time and date data types for a complete description of Relative Time (LTIME, TIME, and TIME32) and Absolute Time (LDT and DT) data types. |

Required/Default values: (not documented on page)

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in. |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in.<br>Clear Dest to 0. |
| Postscan | N/A |

#### Affects Math Status Flags

Yes

#### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `CLR(Dest)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### MOVE — Move (MOVE)

- **Category:** Move/Logical Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block, Structured Text)
- **Source:** docs\raw-help\move-logical-instructions\move--move-.txt

#### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structure operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
There are data conversion rules for mixing numeric data types within an instruction. See Data Conversions.
**Ladder Diagram**
Numeric
| Operand | Data Type<br>CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Format | Description |
|---|---|---|---|---|
| Source | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL<br>TIME<br>TIME32<br>LTIME<br>DT<br>LDT | immediate<br>tag | Value to move |

Dest
SINT
INT
DINT
REAL
SINT
INT
DINT
LINT
USINT
UINT
UDINT
ULINT
REAL
LREAL
TIME
TIME32
LTIME
DT
LDT
tag
Tag to store the result
TIP: See Time and date data types for a complete description of Relative Time (LTIME, TIME, and TIME32) and Absolute Time (LDT and DT) data types.
TIP: Keep these restrictions in mind when using Relative Time (LTIME, TIME, TIME32) and Absolute Time (LDT, DT) data types:
A relative time type can move only to or from another relative time type.
And absolute time type can move only to or from another absolute time type. Additionally, you can program an absolute time type with a LINT to accommodate some legacy timestamp practices.
String (for CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers only)
| Operand | Data Type | Format | Description |
|---|---|---|---|
| Source | String type | immediate<br>tag | String to move |
| Dest | String type | tag | Tag to store the result |

Required/Default values: (not documented on page)

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in. |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in.<br>The instruction copies the Source into the Dest.<br>String operands:<br>If Source.LEN > SIZE( Dest.DATA)<br>The string is truncated to what will fit<br>S:V is set. |
| Postscan | N/A |

#### Affects Math Status Flags

Yes

#### Major/Minor Faults

A minor fault will occur if:
| Fault type | Fault code | — |
|---|---|---|
| Overflow detection feature is enabled and the Source value is outside the range of Dest type. | 4 | 4 |

_(Leftmost column header not documented on page; rows list condition | fault type | fault code.)_

#### L5K / ladder text form

Operand order (L5K-style positional form): `MOVE(Source)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### MVM — Masked Move (MVM)

- **Category:** Move/Logical Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block, Structured Text)
- **Source:** docs\raw-help\move-logical-instructions\masked-move--mvm-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers. Controller differences are noted where applicable

#### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structure operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
There are data conversion rules for mixed data types within an instruction. See Data Conversions.
**Ladder Diagram**
| Operand | Data Type | Format | Description |
|---|---|---|---|
| Source | SINT<br>INT<br>DINT | immediate<br>tag | Value to move |
| Mask | SINT<br>INT<br>DINT | immediate<br>tag | Which bits to block or pass |
| Dest | SINT<br>INT<br>DINT | tag | Tag to store the result |

Required/Default values: (not documented on page)

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | N/A |
| Rung-condition-in is true | The instruction passes the Source through the Mask and copies the result into the Destination. Unmasked bits in the Destination remain unchanged. |
| Postscan | N/A |

#### Affects Math Status Flags

No

#### Major/Minor Faults

Controllers
A minor fault will occur if:
| Fault Type | Fault Code | — | — |
|---|---|---|---|
| CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | The feature is enabled and overflow is detected | 4 | 4 |

_(Leftmost column header not documented on page; rows list condition | fault type | fault code.)_

CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers
N/A
N/A
N/A
See Index Through Arrays for array-indexing faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `MVM(Source, Mask, Dest)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### MVMT — Masked Move with Target (MVMT)

- **Category:** Move/Logical Instructions
- **Languages:** Function Block, Structured Text (NOT available in: Ladder Diagram)
- **Source:** docs\raw-help\move-logical-instructions\masked-move-with-target--mvmt-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers. Controller differences are noted where applicable

#### Operands

**Structured Text**
| Variable | Type | Format | Description |
|---|---|---|---|
| MVMT tag | FBD_MASKED_MOVE | Structure | MVMT structure<br>See Structured Text Syntax for information on the syntax of expressions within structured text. |

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| MVMT tag | FBD_MASKED_MOVE | Structure | MVMT structure |

Required/Default values: (not documented on page)

#### Description

When enabled, the MVMT instruction uses a Mask to pass or block Source data bits. A "1" in the mask means the data bit is passed. A "0" in the mask means the data bit is blocked.
If you mix integer data types, the instruction fills the upper bits of the smaller integer data types with 0s so that they are the same size as the largest data type.
Entering an immediate mask value using an Input Reference
When you enter a mask, the programming software defaults to decimal values. If you want to enter a mask using another format, precede the value with the correct prefix.
Prefix
Description
16#
hexadecimal (e.g., 16#0F0F)
8#
octal (e.g., 8#16)
2#
binary (e.g., 2#00110011)

#### Execution

**Function Block**
| Condition/State | Action Taken |
|---|---|
| Prescan | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is false | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is true | EnableIn and EnableOut bits are set to true.<br>The instruction executes. |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | EnableIn and EnableOut bits are cleared to false. |

**Structured Text**
| Condition/State | Action Taken |
|---|---|
| Prescan | See Prescan in the Function Block table. |
| Normal execution | See Tag.EnableIn is true in the Function Block table. |
| Postscan | See Postscan in the Function Block table. |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `MVMT(MVMT tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### NOT — Bitwise Not (NOT)

- **Category:** Move/Logical Instructions
- **Languages:** Ladder Diagram, Function Block Diagram, Function Block (NOT available in: Structured Text)
- **Source:** docs\raw-help\move-logical-instructions\bitwise-not--not-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers. Controller differences are noted where applicable

#### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structure operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
There are data conversion rules for mixing numeric data types within an instruction. See Data Conversions.
**Ladder Diagram**
| Operand | CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers<br>Data Type | CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers<br>Data Type | Format | Description |
|---|---|---|---|---|
| Source | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | immediate<br>tag | Value to NOT<br>//FLOAT includes REAL and LREAL data types.<br>Tip: Floating point inputs are converted to integer which may cause an overflow. |
| Dest | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | tag | Tag to store result of the instruction.<br>Tip: If the destination type is FLOAT, the resultant value will be converted to floating point.<br>TIP: When integer promotion is required for the inputs, the smaller type is converted to the larger type using zero extension. |

**Function Block**
| Operand | Data Type | Format | Description |
|---|---|---|---|
| NOT | FBD_CONVERT | tag | NOT structure |

Required/Default values: (not documented on page)

#### Description

When enabled, the instruction evaluates the bitwise NOT operation:
  Dest = NOT Source
If the bit in the Source is:
The bit in the Dest is:
0
1
1
0

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in<br>Dest is set as described in the Description section. |
| Postscan | N/A |

**Function Block**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| EnableIn is false | Set EnableOut to EnableIn |
| EnableIn is true | Set EnableOut to EnableIn<br>Dest is set as described in the Description section. |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A |

FBD Function
TIP: FBD Function is applicable to CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers only.
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Normal Scan | Dest = NOT Source |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A |

#### Affects Math Status Flags

Yes

#### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `NOT(Source, Dest)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### OR — Bitwise Inclusive Or (OR)

- **Category:** Move/Logical Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\move-logical-instructions\bitwise-inclusive-or--or-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers. Controller differences are noted where applicable

#### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structure operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
There are data conversion rules for mixing numeric data types within an instruction. See Data Conversions.
**Ladder Diagram**
| Operand | Data Type<br>CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Format | Description |
|---|---|---|---|---|
| Source A | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | immediate<br>tag | Value to OR with Source B. //Float includes REAL and LREAL data types.<br>Tip: Float inputs are converted to integer which may cause an overflow. |
| Source B | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | immediate<br>tag | Value to OR with Source A.<br>Tip: Float inputs are converted to integer which may cause an overflow. |
| Dest | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | tag | Tag to store result of the instruction.<br>Tip: If the destination type is Float, the resultant value will be converted to Float.<br>TIP: When integer promotion is required for the inputs, the smaller type is converted to the larger type using zero extension. |

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| OR | FBD_LOGICAL | tag | OR structure |

Required/Default values: (not documented on page)

#### Description

When enabled, the instruction evaluates the bitwise OR operation:
Dest = Source A OR Source B
If the bit in
Source A is:
And the bit in
Source B is:
The bit in
Dest is:
0
0
0
0
1
1
1
0
1
1
1
1

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in<br>Dest is set as described in the Description section. |
| Postscan | N/A |

**Function Block**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| EnableIn is false | Set EnableOut to EnableIn |
| EnableIn is true | Set EnableOut to EnableIn<br>Dest is set as described in the Description section. |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A |

FBD Function
TIP: FBD Function is applicable to CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers only.
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Normal Scan | Dest = SourceA OR SourceB |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A |

#### Affects Math Status Flags

Yes

#### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `OR(Source A, Source B, Dest)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### SWPB — Swap Byte (SWPB)

- **Category:** Move/Logical Instructions
- **Languages:** Ladder Diagram, Structured Text (NOT available in: Function Block)
- **Source:** docs\raw-help\move-logical-instructions\swap-byte--swpb-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structure operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
There are data conversion rules for mixing numeric data types within an instruction. See Data Conversion.
Ladder Diagram and Structured Text
| Operand | Data Type | Format | Description | — | — |
|---|---|---|---|---|---|
| Source | INT<br>DINT | tag | Tag that contains the bytes to rearrange. |  |  |
| Order Mode | list item | This operand specifies how to reorder. Refer Order Mode table. |  |  |  |
| Dest | INT<br>DINT | tag | Tag to store the bytes in a new order. Refer Dest table.<br>If selecting the HIGH/LOW order mode, enter it as HIGHLOW (without the slash). See Structured Text Syntax for more information on the syntax of expressions within structured text.<br>Order Mode<br>If the Source is an | And you want to change the bytes to this pattern(each letter represents a different byte) | Then select |
| INT | AB => BA | Any option |  |  |  |
| DINT | ABCD => DCBA | REVERSE |  |  |  |
| ABCD =>CDAB | WORD |  |  |  |  |
| ABCD => BADC | HIGH/LOW<br>Dest<br>If the Source is an | Then the Destination must be an |  |  |  |
| INT | INT, DINT<br>If the destination is a DINT, the result is sign extended after bytes swap. |  |  |  |  |
| DINT | DINT |  |  |  |  |

Required/Default values: (not documented on page)

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | N/A |
| Rung-condition-in is true | The instruction rearranges the specified bytes. |
| Postscan | N/A |

**Structured Text**
| Condition/State | Action Taken |
|---|---|
| Prescan | See Prescan in the Ladder Diagram table. |
| Normal Execution | See Rung-condition-in is true in the Ladder Diagram table. |
| Postscan | See Postscan in the Ladder Diagram table. |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `SWPB(Source, Order Mode, Dest, INT, DINT, ABCD =>CDAB, ABCD => BADC, INT, DINT)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### XOR — Bitwise Exclusive Or (XOR)

- **Category:** Move/Logical Instructions
- **Languages:** Ladder Diagram, Function Block Diagram, Function Block (NOT available in: Structured Text)
- **Source:** docs\raw-help\move-logical-instructions\bitwise-exclusive-or--xor-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers. Controller differences are noted where applicable

#### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structure operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
There are data conversion rules for mixing numeric data types within an instruction. See Data Conversions.
**Ladder Diagram**
| Operand | Data Type<br>CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Format | Description |
|---|---|---|---|---|
| Source A | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | immediate<br>tag | Value to XOR with Source B. //Float includes REAL and LREAL data types.<br>Tip: Float inputs are converted to integer which may cause an overflow. |
| Source B | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | immediate<br>tag | Value to XOR with Source A.<br>Tip: Float inputs are converted to integer which may cause an overflow. |
| Dest | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | tag | Tag to store result of the instruction.<br>Tip: If the destination type is Float, the resultant value will be converted to Float.<br>TIP: When integer promotion is required for the inputs, the smaller type is converted to the larger type using zero extension. |

**Function Block**
| Operand | Data Type | Format | Description |
|---|---|---|---|
| XOR | FBD_LOGICAL | tag | XOR structure |

Required/Default values: (not documented on page)

#### Description

When enabled, the instruction evaluates the bitwise XOR operation:
  Dest = Source A XOR Source B
If the bit in
Source A is:
And the bit in
Source B is:
The bit in
Dest is:
0
0
0
0
1
1
1
0
1
1
1
0

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in<br>Dest is set as described in the Description section. |
| Postscan | N/A |

**Function Block**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| EnableIn is false | Set EnableOut to EnableIn |
| EnableIn is true | Set EnableOut to EnableIn<br>Dest is set as described in the Description section. |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A |

#### Affects Math Status Flags

Yes

#### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `XOR(Source A, Source B, Dest)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)



## Program Control Instructions

Use the program control instructions to change the flow of logic.

### AFI — Always False (AFI)

- **Category:** Program Control Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block, Structured Text)
- **Source:** docs\raw-help\program-control-instructions\always-false--afi-.txt
- **Applies to:** This information applies to the CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

**Ladder Diagram**
None
Required/Default values: (not documented on page)

#### Description

The AFI instruction sets its EnableOut to false.

#### Execution

All conditions below the thick solid line can only occur during Normal Scan mode.
| Condition | Action |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Clear EnableOut to false. |
| Rung-condition-in is true | Clear EnableOut to false. |
| Postscan | N/A |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults
#### L5K / ladder text form

Operand order: (not documented on page)
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### EOT — End of Transition (EOT)

- **Category:** Program Control Instructions
- **Languages:** Ladder Diagram, Structured Text (NOT available in: Function Block)
- **Source:** docs\raw-help\program-control-instructions\end-of-transition--eot-.txt
- **Applies to:** This information applies to the CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

**Ladder Diagram**
| Operand | Type | Format | Description |
|---|---|---|---|
| State Bit | BOOL | tag | state of the transition<br>(0=executing, 1=completed) |

**Structured Text**
| Operand | Type | Format | Description |
|---|---|---|---|
| State Bit | BOOL | tag | state of the transition<br>(0=executing, 1=completed)<br>See Structured Text Syntax for more information on the syntax of expressions within structured text. |

Required/Default values: (not documented on page)

#### Description

Because the EOT instruction returns a boolean state, multiple SFC routines can share the same routine that contains the EOT instruction. If the calling routine is not a transition, the EOT instruction acts as a NOP instruction.
In a Logix controller, the return parameter returns the transition state, since rung condition is not available in all Logix programming languages.

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | N/A |
| Rung-condition-in is true | The instruction returns the data bit value to the calling routine. |
| Postscan | N/A |

**Structured Text**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Normal execution | The instruction returns the data bit value to the calling routine. |
| Postscan | N/A |

#### Affects Math Status Flags

No

#### L5K / ladder text form

Operand order (L5K-style positional form): `EOT(State Bit)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### EVENT — Trigger Event Task (EVENT)

- **Category:** Program Control Instructions
- **Languages:** Ladder Diagram, Structured Text (NOT available in: Function Block)
- **Source:** docs\raw-help\program-control-instructions\trigger-event-task--event-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

**Ladder Diagram**
| Operand | Type | Format | Description |
|---|---|---|---|
| Task | TASK | name | Event task to execute. If a task is specified that is not the Event task, the specified task will not be executed. |

**Structured Text**
| Operand | Type | Format | Description |
|---|---|---|---|
| Task | TASK | name | Event task to execute. If a task is specified that is not the Event task, the specified task will not be executed.<br>See Structured Text Syntax for more information on the syntax of expressions within structured text. |

Required/Default values: (not documented on page)

#### Description

Use the EVENT instruction to programmatically execute an event task.
Each time the instruction executes, it trigger the specified event task.
Make sure that you give the event task enough time to complete its execution before you trigger it again. If not, an overlap occurs.
If you execute an EVENT instruction while the event task is already executing, the controller increments the overlap counter, but it does not trigger the event task.
EVENT instruction can be used to trigger Event Task with all the trigger types.
Programmatically Determine if an EVENT Instruction Triggered a Task
To determine if an EVENT instruction triggered an event task, use a Get System Value (GSV) instruction to monitor the Status attribute of the task.
| Attribute | Data Type | Instruction | Description |
|---|---|---|---|
| Status | DINT | GSV<br>SSV | Provides status information about the task. Once the controller sets a bit, you must manually clear the bit to determine if another fault of that type occurred. |
| To determine if | Examine this bit |  |  |
| An EVENT instruction triggered the task (event task only) | 0 |  |  |
| A timeout triggered the task (event task only) | 1 |  |  |
| An overlap occurred for this task | 2<br>The controller does not clear the bits of the Status attribute once they are set. To use a bit for new status information, you must manually clear the bit. Use a Set System Value (SSV) instruction to set the attribute to a different value. |  |  |


#### Execution

**Ladder Diagram**
| Condition | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | N/A |
| Rung-condition-in is true | The instruction executes. |
| Postscan | N/A |

**Structured Text**
| Condition | Action Taken |
|---|---|
| Prescan | N/A |
| Normal execution | The instruction executes. |
| Postscan | N/A |

#### Affects Math Status Flags

No

#### L5K / ladder text form

Operand order (L5K-style positional form): `EVENT(Task)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### JMP / LBL — Jump to Label (JMP) and Label (LBL)

- **Category:** Program Control Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block, Structured Text)
- **Source:** docs\raw-help\program-control-instructions\jump-to-label--jmp--and-label--lbl-.txt
- **Applies to:** This information applies to the CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

**Ladder Diagram**
| Operand | Format | Description |
|---|---|---|

JMP instruction
Label name
label name
Enter the name for associated LBL instruction
LBL instruction
Label name
label name
Execution jumps to the references LBL instruction
Required/Default values: (not documented on page)

#### Description

When true, the JMP instruction skips to the referenced LBL instruction and the controller continues executing from there. When false, the JMP instruction does not affect ladder execution.
The JMP and LBL it references must be in the same routine.
The JMP instruction can move ladder execution forward or backward. Jumping forward to a label saves program scan time by omitting a logic segment until it is needed. Jumping backward lets the controller repeat iterations of logic.
IMPORTANT: Be careful not to jump backward an excessive number of times. The watchdog timer could time out because the scan does not complete in time.
IMPORTANT: Jumped logic is not scanned. Place critical logic outside the jumped zone.
A JMP instruction requires the associated label to exist before you:
Download when working offline
Accept edits when working online
The LBL instruction must be the first instruction on the rung.
A label name must be unique within a routine. The name can:
Have as many as 40 characters
Contain letters, numbers, and underscores (_)

#### Execution

**Ladder Diagram**
| Condition | Action |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | N/A |
| Rung-condition-in is true | (For JMP) Execution jumps to the rung that contains the LBL instruction with the referenced label name.<br>(For LBL) no action taken |
| Postscan | N/A |

#### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
#### L5K / ladder text form

Operand order: (not documented on page)
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### JSR / SBR / RET — Jump to Subroutine (JSR), Subroutine (SBR), and Return (RET)

- **Category:** Program Control Instructions
- **Languages:** Ladder Diagram, Function Block, Structured Text
- **Source:** docs\raw-help\program-control-instructions\jump-to-subroutine--jsr---subroutine--sbr---and-re.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structure operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
WARNING: For each parameter in an SBR or RET instruction, use the same data type (including any array dimensions) as the corresponding parameter in the JSR instruction. Using different data types may yield unexpected results.
**Ladder Diagram**
JSR Instruction
| Operand | Data Type<br>CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Format | Description |
|---|---|---|---|---|
| Routine Name | ROUTINE | ROUTINE | name | Subroutine to execute |
| Input Par | BOOL<br>SINT<br>INT<br>DINT<br>REAL<br>structure | BOOL<br>SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL<br>structure | immediate<br>tag<br>array tag | Data from this routine to copy to a tag in the subroutine.<br>Input parameters are optional<br>Enter a maximum of 40 input parameters, if needed. |

Return Par
BOOL
SINT
INT
DINT
REAL
structure
BOOL
SINT
INT
DINT
LINT
USINT
UINT
UDINT
ULINT
REAL
LREAL
structure
tag
array tag
Tag in this routine to copy result from subroutine.
Return parameters are optional
Enter a maximum of 40 return parameters, if needed
SBR Instruction
| Operand | Data Type<br>CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Format | Description |
|---|---|---|---|---|

Input Par
BOOL
SINT
INT
DINT
REAL
structure
BOOL
SINT
INT
DINT
LINT
USINT
UINT
UDINT
ULINT
REAL
LREAL
structure
tag
array tag
Tag in this routine into which to copy the corresponding input parameter (maximum 40) from the JSR instruction.
RET Instruction
| Operand | Data Type<br>CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Format | Description |
|---|---|---|---|---|
| Return Par | BOOL<br>SINT<br>INT<br>DINT<br>REAL<br>structure | BOOL<br>SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL<br>structure | immediate tag<br>array tag | Data from this routine to copy to the corresponding return parameter (maximum 40) in the JSR instruction. |

Required/Default values: (not documented on page)

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | The rung is set to false.<br>The controller executes all subroutines. To ensure that all rungs in the subroutine are prescanned, the controller ignores RET instructions (that is, RET instructions do not exit the subroutine).<br>Input and return parameters are not passed.<br>If the same subroutine is invoked multiple times, it will only be prescanned once. |
| Rung-condition-in is false (to the JSR instruction) | N/A |
| Rung-condition-in is true | Parameters are passed and the subroutine is executed. |
| Postscan | Same action as Prescan |

**Function Block**
| Condition/State | Action Taken |
|---|---|
| Prescan | See Prescan in the Ladder Diagram table. |
| EnableIn is false | N/A |
| EnableIn is true | Parameters are passed and the subroutine is executed |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | See Postscan in the Ladder Diagram table. |

**Structured Text**
| Condition/State | Action Taken |
|---|---|
| Prescan | See Prescan in the Ladder Diagram table. |
| Normal Execution | Parameters are passed and the subroutine is executed. |
| Postscan | See Postscan in the Ladder Diagram table. |

#### Affects Math Status Flags

No

#### Major/Minor Faults

A major fault will occur if:
| Fault type | Fault code | — |
|---|---|---|
| JSR instruction has fewer input parameters than SBR instruction | 4 | 31 |

_(Leftmost column header not documented on page; rows list condition | fault type | fault code.)_

JSR instruction jumps to a fault routine
4
990 or user-supplied
RET instruction has fewer return parameters than JSR instruction
4
31
Main routine contains a RET instruction
4
31
Operation
IMPORTANT: Any routine may contain a JSR instruction but a JSR instruction cannot call (execute) the main routine.
The JSR instruction initiates the execution of the specified routine, which is referred to as a subroutine:
The subroutine executes each time it is scanned.
After the subroutine executes, logic execution returns to the routine that contains the JSR instruction and continues with the instruction following the JSR.
To program a jump to a subroutine, follow these guidelines.
JSR
To copy data to a tag in the subroutine enter an input parameter.
To copy a result of the subroutine to a tag in this routine, enter a return parameter.
Enter up to 40 inputs and enter up to 40 return parameters as needed.
SBR
If the JSR instruction has an input parameter enter an SBR instruction.
Place SBR instruction as the first instruction in the routine.
For each input Parameter in the JSR Instruction, enter the tag into which you want to copy the data.
RET
If the JSR instruction has a return parameter, enter an RET instruction.
Place the RET instruction as the last instruction in the routine.
For each return parameter in the JSR instruction, enter a return parameter to send to the JSR instruction.
In a ladder routine, place additional RET instructions to exit the subroutine based on different input conditions, if required (Function block routines only permit one RET instruction).
Invoke up to 25 nested subroutines, with a maximum of 40 parameters passed into a subroutine, and a maximum of 40 parameters returned from a subroutine.
TIP: Select the Edit > Edit Ladder Element menu to add and remove variable operands. For the JSR and SBR instructions, add Input Parameter. For JSR and RET instructions, add Output Parameter. For all three instructions, remove Instruction Parameter.
#### Example 1

Ladder Diagram
Structured Text
Routine
	
Program


Main routine
	
JSR(routine_1,2,value_1,value_2,float_value_1);


Subroutine
	
SBR(value_a,value_b);
<statements>;
RET(float_a);

#### Example 2

Ladder Diagram
Main routine
subroutine_1

#### Example 3

Function Block
Program Control Instructions
Add Input Parameter command

#### L5K / ladder text form

Operand order (L5K-style positional form): `JSR(Routine Name, Input Par)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### JXR — Jump to External Routine (JXR)

- **Category:** Program Control Instructions
- **Languages:** Ladder Diagram, Function Block, Structured Text
- **Source:** docs\raw-help\program-control-instructions\jump-to-external-routine--jxr-.txt
- **Applies to:** Controllers: SoftLogix 5800 controller only

#### Operands

**Ladder Diagram**
| Operand | Type | Format | Description |
|---|---|---|---|
| External routine name | ROUTINE | Name | External routine to execute |
| External routine control | EXT_ROUTINE_CONTROL | Tag | Control structure |
| Parameter | BOOL<br>SINT<br>INT<br>DINT<br>REAL<br>structure | Immediate<br>Tag<br>Array tag | Data from this routine that you want to copy to a variable in the external routine<br>Parameters are optional.<br>Enter multiple parameters, if needed.<br>You can have as many as 10 parameters. |
| Return parameter | BOOL<br>SINT<br>INT<br>DINT<br>REAL | Tag | Tag in this routine to which you want to copy a result of the external routine<br>The return parameter is optional.<br>You can have only one return parameter |

Required/Default values: (not documented on page)

#### Structure members / status bits

**EXT_ROUTINE_CONTROL Structure**
| Mnemonic | Data Type | Description | Implementation |
|---|---|---|---|
| ErrorCode | SINT | If an error occurs, this value identifies the error. Valid values are from 0-255. | There are no predefined error codes. The developer of the external routine must provide the error codes. |
| NumParams | SINT | This value indicates the number of parameters associated with this instruction. | Display only - this information is derived from the instruction entry. |
| ParameterDefs | EXT_ROUTINE_ PARAMETERS[10] | This array contains definitions of the parameters to pass to the external routine. The instruction can pass as many as 10 parameters. | Display only - this information is derived from the instruction entry. |
| ReturnParamDef | EXT_ROUTIN_ PARAMETERS | This value contains definitions of the return parameter from the external routine. There is only one return parameter. | Display only - this information is derived from the instruction entry. |
| EN | BOOL | When set, the enable bit indicates that the JXR instruction is enabled. | The external routine sets this bit. |
| ReturnsValue | BOOL | If set, this bit indicates that a return parameter was entered for the instruction. If cleared, this bit indicates that no return parameter was entered for the instruction. | Display only - this information is derived from the instruction entry. |
| DN | BOOL | The done bit is set when the external routine has executed once to completion. | The external routine sets this bit. |
| ER | BOOL | The error bit is set if an error occurs. The instruction stops executing until the program clears the error bit. | The external routine sets this bit. |
| FirstScan | BOOL | This bit identifies whether this is the first scan after switching the controller to Run mode. Use FirstScan to initialize the external routine, if needed. | The controller sets this bit to reflect scan status. |
| EnableOut | BOOL | Enable output. | The external routine sets this bit. |
| EnableIn | BOOL | Enable input. | The controller sets this bit to reflect rung-condition-in. The instruction executes regardless of rung condition. The developer of the external routine should monitor this status and act accordingly. |
| User1 | BOOL | These bits are available for the user. The controller does not initialize these bits. | Either the external routine or the user program can set these bits. |
| User0 | BOOL |  |  |
| ScanType1 | BOOL | These bits identify the current scan type:<br>Bit Values | Scan Type |
| 00 | Normal |  |  |
| 01 | Pre Scan |  |  |
| 10 | Post Scan (not applicable to relay ladder programs) | The controller sets these bits to reflect scan status. |  |
| ScanType0 | BOOL |  |  |

#### Description

Use the Jump to External Routine (JXR) instruction to call the external routine from a ladder routine in your project. The JXR instruction supports multiple parameters so you can pass values between the ladder routine and the external routine.
The JXR instruction is similar to the Jump to Subroutine ( JSR) instruction. The JXR instruction initiates the execution of the specified external routine:
The external routine executes one time.
After the external routine executes, logic execution returns to the routine that contains the JXR instruction.

#### Execution

The JXR can be synchronous or asynchronous depending on the implementation of the DLL. The code in the DLL also determines how to respond to scan status, rung-condition-in status, and rung-condition-out status.
For more information on using the JXR instruction and creating external routines, see thehttps://literature.rockwellautomation.com/idc/groups/literature/documents/um/1789-um002_-en-p.pdf.
#### Affects Math Status Flags

No

#### Major/Minor Faults

A major fault will occur if
| Fault Type | Fault Code: | — |
|---|---|---|
| An exception occurs in the external routine DLL.<br>The DLL could not be loaded.<br>The entry point was not found in the DLL. | 4 | 88 |

_(Leftmost column header not documented on page; rows list condition | fault type | fault code.)_

#### L5K / ladder text form

Operand order (L5K-style positional form): `JXR(External routine name, External routine control, Parameter, Return parameter)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### MCR — Master Control Reset (MCR)

- **Category:** Program Control Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block, Structured Text)
- **Source:** docs\raw-help\program-control-instructions\master-control-reset--mcr-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Description

The MCR instruction is able to override the normal behavior of rungs; forcing every instruction to execute as if rung-condition-in is false. Typically, false execution of an instruction is faster than true so, selectively disabling unneeded sections of code could result in an overall improvement in scan time.
Each time the MCR instruction is executed with rung-condition-in false, the override behavior is toggled. Consequently, two MCR instructions are normally required: one to start the "zone" and a second to terminate it.
The starting MCR is typically conditioned by one or more input instructions. When the input conditions are false, the zone will be disabled. When the input conditions are true, the zone will operate normally.
The terminating MCR is normally unconditional. If the zone is enabled, the terminating MCR will be true so it will do nothing. If the zone is disabled, however, the terminating MCR will be false so it will toggle the override, re-enabling the rungs that follow it.
When you program an MCR zone, note that:
MCR instruction must be the last instruction of a rung.
You should end the zone with an unconditional MCR instruction. If the terminating MCR is false, and the zone is enabled, the terminating MCR will disable all of the rungs that follow it.
You cannot nest one MCR zone within another. There is only one override bit in each program. Each MCR instruction has the ability to toggle this override. Attempting to nest MCR zones will actually result in multiple smaller zones to be created.
Do not jump into an MCR zone. If the starting MCR is not executed, the zone will not be disabled.
The override bit is automatically reset at the end of the routine. If an MCR zone continues to the end of the routine, you do not have to program an MCR instruction to end the zone, however, to avoid confusion when online editing, it is recommended that the terminating MCR always be used.
If the MCR is disabled in a subroutine or an AOI, the override bit will be reset when the subroutine/AOI returns.
AOIs have their own override bit which is initialized when the AOI is invoked. If an AOI is invoked from within a disabled MCR zone, the false scan mode routine will execute normally. After the AOI returns, the state of the zone will be restored to what it was before the AOI was invoked.
IMPORTANT: The MCR instruction is not a substitute for a hard-wired master control relay that provides emergency-stop capability. You should still install a hard-wired master control relay to provide emergency I/O power shutdown.
IMPORTANT: Do not overlap or nest MCR zones. Each MCR zone must be separate and complete. If they overlap or nest, unpredictable machine operation could occur with possible damage to equipment or injury to personnel.
Place critical operations outside the MCR zone. If you start instructions such as timers in a MCR zone, instruction execution becomes false when the zone is disabled and the timer will be cleared.

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | The override behavior is toggled enabling or disabling the rungs that follow. |
| Rung-condition-in is true | N/A |
| Postscan | N/A |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
#### L5K / ladder text form

Operand order: (not documented on page)
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### NOP — No Operation (NOP)

- **Category:** Program Control Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block, Structured Text)
- **Source:** docs\raw-help\program-control-instructions\no-operation--nop-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

**Ladder Diagram**
None
Required/Default values: (not documented on page)

#### Description

You can place the NOP instruction anywhere on a rung. When enabled the NOP instruction performs no operation. When disabled, the NOP instruction performs no operation.

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | N/A |
| Rung-condition-in is true | N/A |
| Postscan | N/A |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
#### L5K / ladder text form

Operand order: (not documented on page)
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### SFP — Pause SFC (SFP)

- **Category:** Program Control Instructions
- **Languages:** Ladder Diagram, Structured Text (NOT available in: Function Block)
- **Source:** docs\raw-help\program-control-instructions\pause-sfc--sfp-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

**Ladder Diagram**
| Operand | Type | Format | Description |
|---|---|---|---|
| SFCRoutineName | ROUTINE | name | SFC routine to pause |
| TargetState | DINT | immediate | Select one:<br>Executing (or enter 0)<br>Paused (or enter 1) |

**Structured Text**
| Operand | Type | Format | Description |
|---|---|---|---|
| SFCRoutineName | ROUTINE | name | SFC routine to pause |
| TargetState | DINT | immediate | Select one:<br>Executing (or enter 0)<br>Paused (or enter 1)<br>See Structured Text Syntax for more information on the syntax of expressions within structured text. |

Required/Default values: (not documented on page)

#### Description

The SFP instruction lets you pause an executing SFC routine.

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false. | N/A |
| Rung-condition-in is true | The instruction pauses or resumes execution of the specified SFC routine. |
| Postscan | N/A |

**Structured Text**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Normal execution | The instruction pauses or resumes execution of the specified SFC routine. |
| Postscan | N/A |

#### Affects Math Status Flags

No

#### L5K / ladder text form

Operand order (L5K-style positional form): `SFP(SFCRoutineName, TargetState)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### SFR — Reset SFC (SFR)

- **Category:** Program Control Instructions
- **Languages:** Ladder Diagram, Structured Text (NOT available in: Function Block)
- **Source:** docs\raw-help\program-control-instructions\reset-sfc--sfr-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

**Ladder Diagram**
| Operand | Type | Format | Description |
|---|---|---|---|
| SFCRoutineName | ROUTINE | name | SFC routine to reset |
| StepName | SFC_STEP | tag | Target step where to resume execution |

**Structured Text**
| Operand | Type | Format | Description |
|---|---|---|---|
| SFCRoutineName | ROUTINE | name | SFC routine to reset |
| StepName | SFC_STEP | tag | Target step where to resume execution<br>See Structured Text Syntax for more information on the syntax of expressions within structured text. |

Required/Default values: (not documented on page)

#### Description

When the SFR instruction is enabled:
In the specified SFC routine, all stored actions stop executing (reset).
The SFC begins executing at the specified step.
If the target step is 0, the chart will be reset to is initial step.
The Logix implementation of the SFR instruction differs from that in the PLC-5 controller. In the PLC-5 controller, the SFR executes when the rung condition is true. After reset, the SFC would remain paused until the rung containing the SFR became false. This allowed the execution following a reset to be delayed. This pause/un-pause feature of the PLC-5 SFR instruction was decoupled from the rung condition and moved into the SFP instruction.

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-inis false | N/A |
| Rung-condition-in is true | The instruction reset the specified SFC routine execution to a particular step. |
| Postscan | N/A |

**Structured Text**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Normal execution | The instruction reset the specified SFC routine execution to a particular step. |
| Postscan | N/A |

#### Affects Math Status Flags

No

#### L5K / ladder text form

Operand order (L5K-style positional form): `SFR(SFCRoutineName, StepName)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### TND — Temporary End (TND)

- **Category:** Program Control Instructions
- **Languages:** Ladder Diagram, Structured Text (NOT available in: Function Block)
- **Source:** docs\raw-help\program-control-instructions\temporary-end--tnd-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

**Ladder Diagram**
None
**Structured Text**
None
Required/Default values: (not documented on page)

#### Description

When enabled, the TND instruction acts as the end of the routine. If the TND instruction is in a subroutine, control returns to the calling routine. If the TND instruction is in a main routine, control returns to the next program within the current task.

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | N/A |
| Rung-condition-in is true. | The routine ends |
| Postscan | N/A |

**Structured Text**
| Condition/State | Action Taken |
|---|---|
| Prescan | See Prescan in the Ladder Diagram table. |
| Normal execution | See rung-condition-in is true in the Ladder Diagram table |
| Postscan | See Postscan in the Ladder Digram table. |

**Structured Text**
InputA[:=] OutputB;
IF (InputA) THEN
  TND();
END_IF;
InputE [:=] OutputF;
#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
#### L5K / ladder text form

Operand order: (not documented on page)
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### UID / UIE — User Interrupt Disable (UID)/User Interrupt Enable (UIE)

- **Category:** Program Control Instructions
- **Languages:** (not documented on page)
- **Source:** docs\raw-help\program-control-instructions\user-interrupt-disable--uid--user-interrupt-enable.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

**Ladder Diagram**
This instruction is not available in ladder diagram.
**Structured Text**
This instruction is not available in structured text. You must enter the parentheses () after the instruction mnemonic, even though there are no operands.
Required/Default values: (not documented on page)

#### Description

When the rung-condition-in is true, the:
UID instruction prevents higher-priority tasks from interrupting the current task, but does not disable execution of a fault routine or the Controller Fault Handler.
UIE instruction enables other tasks to interrupt the current task.
To prevent a series of rungs from being interrupted:
Limit the number of rungs that you do not want interrupted to as few as possible. Disabling interrupts for a prolonged period of time can produce communication loss.
Above the first rung that you do not want interrupted, enter a rung and a UID instruction.
After the last rung in the series that you do not want interrupted, enter a rung and a UIE instruction.
If required, you can nest pairs of UID/UIE instructions.
When the UID is called for the first time, it bumps priority, saves the old priority, and increments a nesting counter. Each subsequent call increments the count. The UIE will decrement the nesting counter. If the new value is 0, it will restore the saved priority.

#### Execution

**Ladder Diagram**
| Condition/State | Action |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | N/A |
| Rung-condition-in is true | The UID instruction prevents the containing user task from being Interrupted.<br>The UIE instruction enables the containing user task to be interrupted as is normally in the case. |
| Postscan | N/A |

**Structured Text**
| Condition/State | Action |
|---|---|
| Prescan | N/A |
| Normal execution | The UID instruction prevents the containing user task from being Interrupted.<br>The UIE instruction enables the containing user task to be interrupted as is normally in the case. |
| Postscan | N/A |

#### Example

Ladder Diagram
Structured Text
UID();
<statements>
UIE();

#### L5K / ladder text form

Operand order: (not documented on page)
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### UNK — Unknown Instruction (UNK)

- **Category:** Program Control Instructions
- **Languages:** Ladder Diagram, Structured Text (NOT available in: Function Block)
- **Source:** docs\raw-help\program-control-instructions\unknown-instruction--unk-.txt

#### Operands

**Ladder Diagram**
| Operand | Type | Format | Description |
|---|---|---|---|
| Unknown | immediate | immediate |  |

Required/Default values: (not documented on page)

#### Description

(not documented on page)

#### L5K / ladder text form

Operand order (L5K-style positional form): `UNK(Unknown)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

#### Related / reference pages (compact index)

#### CMD — Add Input Parameter command

- Choose this command to add an input operand to a JSR or SBR instruction.
- Full page text: `docs\raw-help\program-control-instructions\jump-to-subroutine--jsr---subroutine--sbr---and-re__add-input-parameter-cmd.txt`

#### FALSE — MCR Flow Chart (False)

- (no summary)
- Full page text: `docs\raw-help\program-control-instructions\mcr-flow-chart--false-.txt`



## Select/Limit Instructions

The Select/Limit instructions include these instructions:

### ESEL — Enhanced Select (ESEL)

- **Category:** Select/Limit Instructions
- **Languages:** Function Block, Structured Text (NOT available in: Ladder Diagram)
- **Source:** docs\raw-help\select-limit-instructions\esel.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| ESEL tag | SELECT_ENHANCED | Structure | ESEL structure |

Required/Default values: (not documented on page)

#### Description

The ESEL instruction operates as follows
| Condition | Action |
|---|---|

SelectorMode = 0 (manual select) or
Override is true, ProgOper is false and OperSelector is not equal to 0
Out = In[OperSelector]
SelectedIn = OperSelector
SelectorMode = 0 (manual select) or
Override is true, ProgOper is true and ProgSelector is not equal to 0
Out = In[ProgSelector]
SelectedIn = ProgSelector
SelectorMode = 1 (high select) and
Override is false
Out = maximum of In[InsUsed]
SelectedIn = index to the maximum input value
SelectorMode = 2 (low select) and
Override is false
Out = minimum of In[InsUsed]
SelectedIn = index to the minimum input value
SelectorMode = 3 (median select) and
Override is false
Out = median of In[InsUsed]
SelectedIn = index to the median input value
SelectorMode = 4 (average select) and
Override is false
Out = average of In[InsUsed]
SelectedIn = 0
For SelectorMode 1 through 4, a bad health indication for any of the inputs causes that bad input to be disregarded in the selection. For example, if SelectorMode = 1 (high select) and if In6 had the highest value but had bad health, then the next highest input with good health is moved into the output.
For high or low select mode, if two inputs are equal and are high or low, the instruction outputs the first found input. For median select mode, the median value always represents a value selected from the available inputs. If more than one value could be the median, the instruction outputs the first found input.
Switch Between Program Control and Operator Control
The following diagram shows how the ESEL instruction changes between Program control and Operator control.
(1) You can lock the instruction in Operator control mode by leaving ProgOperReq true.
(2) You can lock the instruction in Program control mode by leaving ProgProgReq true while ProgOperReq is false.

#### Execution

**Function Block**
| Condition/State | Action Taken |
|---|---|
| Prescan | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is false | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is true | EnableIn and EnableOut bits are set to true.<br>The instruction executes |
| Instruction first run | The instruction is set to Operator control. |
| Instruction first scan | N/A |
| Postscan | EnableIn and EnableOut bits are cleared to false. |

**Structured Text**
| Condition/State | Action Taken |
|---|---|
| Prescan | See Prescan in the Function Block table. |
| Normal Execution | See Tag.EnableIn is true in the Function Block table. |
| Postscan | See Postscan in the Function Block table. |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `ESEL(ESEL tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### HLL — High/Low Limit (HLL)

- **Category:** Select/Limit Instructions
- **Languages:** Function Block, Structured Text (NOT available in: Ladder Diagram)
- **Source:** docs\raw-help\select-limit-instructions\hll.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| HLL tag | HL_LIMIT | structure | HLL structure |

Required/Default values: (not documented on page)

#### Description

The HLL instruction determines the value of the Out using these rules:
Selection
| Condition | Action | — |
|---|---|---|
| SelectLimit = 0<br>(use high and low limits) | In < HighLimit and<br>In > LowLimit | Out = In |
| In  HighLimit | Out = HighLimit |  |
| In  LowLimit | Out = LowLimit |  |
| HighLimit  LowLimit | Out = LowLimit |  |
| SelectLimit = 1<br>(use high limit only) | In < HighLimit | Out = In |
| InHighLimit | Out = HighLimit |  |
| SelectLimit = 2<br>(use low limit only) | In > LowLimit | Out = In |
| In  LowLimit | Out = LowLimit |  |


#### Execution

**Function Block**
| Condition/State | Action Taken |
|---|---|
| Prescan | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is false | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is true | EnableIn and EnableOut bits are set to true.<br>The instruction executes. |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | EnableIn and EnableOut bits are cleared to false. |

**Structured Text**
| Condition/State | Action Taken |
|---|---|
| Prescan | See Prescan in the Function Block table. |
| Normal Execution | See Tag.EnableIn is true in the Function Block table. |
| Postscan | See Postscan in the Function Block table. |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `HLL(HLL tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### MUX — Multiplexer (MUX)

- **Category:** Select/Limit Instructions
- **Languages:** Function Block, Structured Text (NOT available in: Ladder Diagram)
- **Source:** docs\raw-help\select-limit-instructions\mux.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| Block tag | MULTIPLEXER | Structure | MUX structure |

Required/Default values: (not documented on page)

#### Description

Based on the Selector value, the MUX instruction sets Out equal to one of eight inputs.

#### Execution

**Function Block**
| Condition | Action |
|---|---|
| Prescan | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is false | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is true | EnableIn and EnableOut bits are set to true.<br>The instruction executes. |
| Instruction first run | N/A |
| Instruction first scan | Set internal value of Out to zero. |
| Postscan | EnableIn and EnableOut bits are cleared to false. |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `MUX(Block tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### RLIM — Rate Limiter (RLIM)

- **Category:** Select/Limit Instructions
- **Languages:** Function Block, Structured Text (NOT available in: Ladder Diagram)
- **Source:** docs\raw-help\select-limit-instructions\rlim.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| RLIM tag | RATE_LIMITER | structure | RLIM structure |

Required/Default values: (not documented on page)

#### Description

The RLIM instruction provides separate increment and decrement rates in per-second units. The ByPass input lets you stop rate limiting and pass the signal directly to the output.
| Condition | Action |
|---|---|
| ByPass is true | Outn = Inn<br>Outn-1 = Inn |
| ByPass is false and<br>DeltaT > 0 |  |


#### Execution

**Function Block**
| Condition/State | Action Taken |
|---|---|
| Prescan | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is false | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is true | EnableIn and EnableOut bits are set to true<br>The instruction executes. |
| Instruction first run | N/A |
| Instruction first scan | Initialize Out with the value of In. |
| Postscan | EnableIn and EnableOut bits are cleared to false. |

**Structured Text**
| Condition/State | Action Taken |
|---|---|
| Prescan | See Prescan in the Function Block table. |
| Normal Execution | See Tag.EnableIn is true in the Function Block table. |
| Postscan | See Postscan in the Function Block table. |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `RLIM(RLIM tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### SEL — Select (SEL)

- **Category:** Select/Limit Instructions
- **Languages:** Function Block (NOT available in: Ladder Diagram, Structured Text)
- **Source:** docs\raw-help\select-limit-instructions\sel.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| SEL tag | SELECT | structure | SEL structure |

Required/Default values: (not documented on page)

#### Description

The SEL instruction operates as follows:
| Condition | Action |
|---|---|
| SelectorIn is set | Out = In2 |
| SelectorIn is cleared | Out = In1 |


#### Execution

**Function Block**
| Condition/State | Action Taken |
|---|---|
| Prescan | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is false | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is true | EnableIn and EnableOut bits are set to true.<br>The instruction executes. |
| Instruction first run | N/A |
| Instruction first scan | Out n-1 is set to 0. |
| Postscan | N/A |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `SEL(SEL tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### SNEG — Selected Negate (SNEG)

- **Category:** Select/Limit Instructions
- **Languages:** Function Block, Structured Text (NOT available in: Ladder Diagram)
- **Source:** docs\raw-help\select-limit-instructions\sneg.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| SNEG tag | SELECTABLE_NEGATE | Structure | SNEG structure |

Required/Default values: (not documented on page)

#### Description

The SNEG instruction operates as follows:
| Condition | Action |
|---|---|
| NegateEnable is true | Out = - In |
| NegateEnable is false | Out = In |


#### Execution

**Function Block**
| Condition/State | Action Taken |
|---|---|
| Prescan | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is false | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is true | EnableIn and EnableOut bits are set to true.<br>The instruction executes. |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | EnableIn and EnableOut bits are cleared to false. |

**Structured Text**
| Condition/State | Action Taken |
|---|---|
| Prescan | See Prescan in the Function Block table. |
| Normal Execution | See Tag.EnableIn is true in the Function Block table. |
| Postscan | See Postscan in the Function Block table. |

#### Affects Math Status Flags

No

#### L5K / ladder text form

Operand order (L5K-style positional form): `SNEG(SNEG tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### SSUM — Selected Summer (SSUM)

- **Category:** Select/Limit Instructions
- **Languages:** Function Block, Structured Text (NOT available in: Ladder Diagram)
- **Source:** docs\raw-help\select-limit-instructions\ssum.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| SSUM tag | SELECTED_SUMMER | Structure | SSUM structure |

Required/Default values: (not documented on page)

#### Description

The SSUM instruction operates as follows:
| Condition | Action |
|---|---|
| No In is selected | Out = Bias |
| One or more In are selected | For all n where Selectn is true<br>Out = ∑ (Inn x Gainn) + Bias |


#### Execution

**Function Block**
| Condition/State | Action Taken |
|---|---|
| Prescan | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is false | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is true | EnableIn and EnableOut bits are set to true.<br>The instruction executes. |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | EnableIn and EnableOut bits are cleared to false. |

**Structured Text**
| Condition/State | Action Taken |
|---|---|
| Prescan | See Prescan in the Function Block table. |
| Normal Execution | See Tag.EnableIn is true in the Function Block table. |
| Postscan | See Postscan in the Function Block table. |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `SSUM(SSUM tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)



## Sequencer Instructions

Sequencer instructions monitor consistent and repeatable operations.

### SQI — Sequencer Input (SQI)

- **Category:** Sequencer Instructions
- **Languages:** Ladder Diagram
- **Source:** docs\raw-help\sequencer-instructions\sequencer-input--sqi-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

The data conversion rules for mixed data types within an instruction. See Data Conversion.
| Operand | Type | Format | Description |
|---|---|---|---|
| Array | DINT | array tag | Sequencer array<br>Specify the first element of the sequencer array<br>do not use CONTROL.POS in the subscript |
| Mask | SINT<br>INT<br>DINT | tag<br>immediate | This operand is used to determine which bits to block (0) or pass (1) when applied to the Source and the Array element referenced by .POS.<br>INT and SINT types are zero extended to the size of a DINT type. |
| Source | SINT<br>INT<br>DINT | tag<br>immediate | The input data used to compare with an array element referenced by .POS.. |
| Control | CONTROL | tag | Control structure for the operation<br>The same control tag should be used in the SQO and SQL instructions |
| Length | DINT | immediate | This represents the CONTROL structure .LEN. |
| Position | DINT | immediate | This represents the CONTROL structure .POS. |

Required/Default values: (not documented on page)

#### Structure members / status bits

**CONTROL Structure**
| Mnemonic | Data Type | Description |
|---|---|---|
| .ER (Error) | BOOL | The instruction encountered an error. |
| .LEN (Length) | DINT | The length specifies the number of sequencer steps in the sequencer array |
| .POS (Position) | DINT | The position identifies the Array element that the instruction is currently comparing with the Source.<br>The initial value is typically 0<br>Using SQI without SQO<br>When the SQI instruction determines a step is complete, the ADD instruction increments the sequencer array. The GRT determines whether another value is available to check in the sequencer array. The MOV instruction resets the position value after completely stepping through the sequencer array one time. |

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | N/A |
| Rung-condition-in is true | See Flow Chart (True) |
| Postscan | N/A<br>Flow Chart (True) |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
#### Example

Ladder Diagram
If you use the SQI instruction without a paired SQO instruction, you have to externally increment the sequencer array.
The rung-condition-in will be set to true when the instructions enableOut will be true when the result of ANDing the array value specified by the Position e.g. Array[Position] with the Mask value is equal to the result of ANDing the Source value with the Mask value, otherwise the rung-condition-out will be cleared to false.

#### L5K / ladder text form

Operand order (L5K-style positional form): `SQI(Array, Mask, Source, Control, Length, Position)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### SQL — Sequencer Load (SQL)

- **Category:** Sequencer Instructions
- **Languages:** Ladder Diagram
- **Source:** docs\raw-help\sequencer-instructions\sequencer-load--sql-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

The data conversion rules for mixed data types within an instruction. See Data Conversion.
| Operand | Type | Format | Description |
|---|---|---|---|
| Array | DINT | array tag | Sequencer array<br>Specify the first element of the sequencer array<br>do not use CONTROL.POS in the subscript |
| Source | SINT<br>INT<br>DINT | tag<br>immediate | Data to load into the sequencer array at a location specified by .POS. |
| Control | CONTROL | tag | Control structure for the operation<br>The same control tag should be used in the SQI and SQO instructions |
| Length | DINT | immediate | This represents the CONTROL structure .LEN. |
| Position | DINT | immediate | This represents the CONTROL structure .POS. |

Required/Default values: (not documented on page)

#### Structure members / status bits

**CONTROL Structure**
| Mnemonic | Data Type | Description |
|---|---|---|
| .EN (Enable) | BOOL | The enable bit indicates the SQL instruction is enabled. |
| .DN (Done) | BOOL | The done bit is set when all the specified elements have been loaded into Array. |
| .ER (Error) | BOOL | The error bit is set when .LEN < or = to 0, .POS < 0, or .POS > .LEN. |
| .LEN (Length) | DINT | The length specifies the number of sequencer steps in the sequencer array. |
| .POS (Position) | DINT | The position identifies where in the Array the Source value will be stored. |

#### Description

(not documented on page)

#### Execution

| Condition/State | Action Taken |
|---|---|
| Prescan | The .EN is set to true. |
| Rung-condition-in is false | The .EN is cleared to false |
| Rung-condition-in is true | See Flow Chart (True) |
| Postscan | N/A<br>Flow Chart - True |

#### Affects Math Status Flags

No

#### Major/Minor Faults

A major fault will occur if:
| Fault Type | Fault Code | — |
|---|---|---|
| position > size of Array | 4 | 20 |

_(Leftmost column header not documented on page; rows list condition | fault type | fault code.)_

#### Example

Ladder Diagram
When enabled, the SQL instruction loads value_3 into the next position in the sequencer array, which is array_dint[5] in this example.

#### L5K / ladder text form

Operand order (L5K-style positional form): `SQL(Array, Source, Control, Length, Position)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### SQO — Sequencer Output (SQO)

- **Category:** Sequencer Instructions
- **Languages:** Ladder Diagram
- **Source:** docs\raw-help\sequencer-instructions\sequencer-output--sqo-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

The data conversion rules for mixed data types within an instruction. See Data Conversion.
| Operand | Type | Format | Description |
|---|---|---|---|
| Array | DINT | array tag | Sequencer array<br>Specify the first element of the sequencer array<br>do not use CONTROL.POS in the subscript |
| Mask | SINT<br>INT<br>DINT | tag<br>immediate | Used to determine which bits to block (0) or pass (1) and applied during the output masking operation. |
| Destination | DINT | tag | Output data from the sequencer array. This value is used in the output masking operation. |
| Control | CONTROL | tag | Control structure for the operation<br>The same control tag should be used in the SQI and SQL instructions |
| Length | DINT | immediate | Number of elements in the Array (sequencer table) to the output |
| Position | DINT | immediate | Current position in the array<br>Initial value is typically 0. |

Required/Default values: (not documented on page)

#### Structure members / status bits

**CONTROL Structure**
| Mnemonic | Data Type | Description |
|---|---|---|
| .EN (Enable) | BOOL | The enable bit indicates the SQO instruction is enabled. |
| .DN (Done) | BOOL | The done bit is set when .POS = .LEN |
| .ER (Error) | BOOL | Indicates the instruction encountered an error. |
| .LEN (Length) | DINT | The length specifies the number of sequencer steps in the sequencer array. |
| .POS (Position) | DINT | The position identifies the Array element that the instruction is currently using in the output masking operation. |

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | The .EN is set to true. |
| Rung-condition-in is false | The .EN is cleared to false |
| Rung-condition-in is true | See the following Flow Chart (True) |
| Postscan | N/A<br>Flow Chart (True) |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
#### Example

The Mask value is AND’d with the array value e.g. Array[SqoControl.POS]. The complement of the Mask value is AND’d with the current Dest value. The results of these two operations are then OR’d together and the result is stored to the Dest.
To reset .POS to the initial value (.POS = 0), us'e a RES instruction to clear the control structure. This example uses the status of the first-scan bit to clear the .POS value.
Ladder Diagram

#### L5K / ladder text form

Operand order (L5K-style positional form): `SQO(Array, Mask, Destination, Control, Length, Position)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)



## Special Instructions

The special instructions perform application-specific operations.

### DDT — Diagnostic Detect (DDT)

- **Category:** Special Instructions
- **Languages:** Ladder Diagram
- **Source:** docs\raw-help\special-instructions\diagnostic-detect--ddt-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

There are data conversion rules for mixed data types within an instruction. See Data Conversion.
**Ladder Diagram**
| Operand | Type | Format | Description |
|---|---|---|---|
| Source | DINT | array tag | Array to compare to the reference<br>do not use CONTROL.POS in the subscript |
| Reference | DINT | array tag | Array to compare to the source<br>do not use CONTROL.POS in the subscript |
| Result | DINT | array tag | Array to store the results<br>do not use CONTROL.POS in the subscript |
| Cmp. Control | CONTROL | structure | Control structure for the compare |
| Length | DINT | immediate | Number of bits to compare |
| Position | DINT | immediate | Current position in the source<br>initial value typically 0 |
| Result control | CONTROL | structure | Control structure for the results |
| Length | DINT | immediate | Number of storage locations in the result |
| Position | DINT | immediate | Current position in the result<br>initial value typically 0<br>IMPORTANT: Use different tags for the compare control structure and the result control structure. Using the same tag for both could result in unpredictable operation, possibly causing equipment damage and/or injury to personnel. |

Required/Default values: (not documented on page)

#### Structure members / status bits

**COMPARE Structure**
| Mnemonic | Data Type | Description |
|---|---|---|
| .EN | BOOL | The enable bit indicates the DDT instruction is enabled. |
| .DN | BOOL | The done bit is set when the DDT instruction compares the last bit in the Source and Reference arrays. |
| .FD | BOOL | The found bit is set each time the DDT instruction records a mismatch (one-at-a-time operation) or after recording all mismatches (all-per-scan operation). |
| .IN | BOOL | The inhibit bit indicates the DDT search mode.<br>0 = all mode<br>1 = one mismatch at a time mode |
| .ER | BOOL | The error bit is either POS or LEN are invalid. |
| .LEN | DINT | The length value identifies the number of bits to compare. |
| .POS | DINT | The position value identifies the current bit. |

**RESULT Structure**
| Mnemonic | Data Type | Description | — |
|---|---|---|---|
| .DN | BOOL | The done bit is set when the Result array is full. |  |
| .LEN | DINT | The length value identifies the number of storage locations in the Result array. |  |
| .POS | DINT | The position value identifies the current position in the Result array.<br>Select the search mode<br>If you want to detect: | Select this mode: |
| One mismatch at a time | Set the .IN bit in the compare CONTROL structure.<br>Each time the EnableIn goes from false to true, the DDT instruction searches for the next mismatch between the Source and Reference arrays. Upon finding a mismatch, the instruction stops, sets the .FD bit, and records the position of the mismatch. |  |  |
| All mismatches | Clear the .IN bit in the compare CONTROL structure.<br>Each time the EnableIn goes from false to true, the DDT instruction searches for all mismatches between the Source and Reference arrays. |  |  |

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | See DDT Flow Chart (Prescan) |
| Rung-condition-in is false | See DDT Flow Chart (False) |
| Rung-condition-in is true | See DDT Flow Chart (True) |
| Postscan | N/A<br>DDT Flow Chart (Prescan) |

DDT Flow Chart (False)
DDT Flow Chart (True)
DDT Flow Chart (True) – Continued
#### Affects Math Status Flags

No

#### Major/Minor Faults

A major fault will occur if:
| Fault type | Fault code | — |
|---|---|---|

result.POS > size of result array
4
20
See Common Attributes for operand related faults.
#### Examples

Ladder Diagram

#### L5K / ladder text form

Operand order (L5K-style positional form): `DDT(Source, Reference, Result, Cmp. Control, Length, Position, Result control, Length, Position)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### DTR — Data Transition (DTR)

- **Category:** Special Instructions
- **Languages:** Ladder Diagram
- **Source:** docs\raw-help\special-instructions\data-transition--dtr-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

**Ladder Diagram**
| Operand | Type | Format | Description | — |
|---|---|---|---|---|
| Source | DINT | immediate<br>tag | array to compare to the reference |  |
| Mask | DINT | immediate<br>tag | which bits to block or pass |  |
| Reference | DINT | tag | array to compare to the source<br>Entering an immediate mask value<br>When you enter a mask, the programming software defaults to decimal values. If you want to enter a mask using another format, precede the value with the correct prefix.<br>Prefix | Description |
| 16# | hexadecimal (e.g., 16#0F0F) |  |  |  |
| 8# | octal (e.g., 8#16) |  |  |  |
| 2# | binary (e.g., 2#00110011) |  |  |  |

Required/Default values: (not documented on page)

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition | Action |
|---|---|
| Prescan | The Reference = Source AND Mask. |
| Rung-condition-in is false | The Reference = Source AND Mask. |
| Rung-condition-in is true | See DTR Flow Chart (True) |
| Postscan | N/A |

DTR Flow Chart (True)
#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
#### Example

Ladder Diagram
When enabled, the DTR instruction masks value_1. If there is a difference in the two masked values, the EnableOut is set to true.
In example 1, since reference value is equal to sourcevalue_1 AND mask, so the EnableOut will always set to false. In example 2, for some reason, the source value is changed, then reference_value is not equal to source_value AND mask, so in case of this, the EnableOut will be set to TRUE and the referencevalue will be updated based on the sourceValue and mask. That’s why you see in previous scan the reference value is 183, but in current scan it is 187. The rung remains true only for one scan when a change is detected because in the next scan as long as source is not changed, the rung will remains false because the reference value will be equal to source value AND mask again.

#### L5K / ladder text form

Operand order (L5K-style positional form): `DTR(Source, Mask, Reference, 16#, 8#, 2#)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### FBC — File Bit Comparison (FBC)

- **Category:** Special Instructions
- **Languages:** Ladder Diagram
- **Source:** docs\raw-help\special-instructions\file-bit-comparison--fbc-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

There are data conversion rules for mixed data types within an instruction. See Data Conversion.
**Ladder Diagram**
| Operand | Type | Format | Description |
|---|---|---|---|
| Source | DINT | array tag | Array to compare to the reference<br>do not use CONTROL.POS in the subscript |
| Reference | DINT | array tag | Array to compare to the source<br>do not use CONTROL.POS in the subscript |
| Result | DINT | array tag | Array to store the result<br>do not use CONTROL.POS in the subscripts |
| Cmp. Control | CONTROL | structure | Control structure for the compare |
| Length | DINT | immediate | Number of bits to compare |
| Position | DINT | immediate | Current position in the source<br>initial value is typically 0 |
| Result control | CONTROL | structure | Control structure for the results |
| Length | DINT | immediate | number of storage locations in the result |
| Position | DINT | immediate | Current position in the result<br>initial value is typically 0<br>CAUTION: Use different tags for the compare control structure and the result control structure. Using the same tag for both could result in unpredictable operation, possibly causing equipment damage and injury to personnel. |

Required/Default values: (not documented on page)

#### Structure members / status bits

**COMPARE Structure**
| Mnemonic | Data Type | Description |
|---|---|---|
| .EN | BOOL | The enable bit indicates the FBC instruction is enabled. |
| .DN | BOOL | The done bit is set when the FBC instruction compares the last bit in the Source and Reference arrays. |
| .FD | BOOL | The found bit is set each time the FBC instruction records a mismatch (one-at-a-time operation) or after recording all mismatches (all-per-scan operation). |
| .IN | BOOL | The inhibit bit indicates the FBC search mode.<br>0 = all mode<br>1 = one mismatch at a time mode |
| .ER | BOOL | The error bit is set either POS or LEN are invalid. |
| .LEN | DINT | The length value identifies the number of bits to compare. |
| .POS | DINT | The position value identifies the current bit. |

**RESULT Structure**
| Mnemonic | Data Type | Description | — |
|---|---|---|---|
| .DN | BOOL | The done bit is set when the Result array is full. |  |
| .LEN | DINT | The length value identifies the number of storage locations in the Result array. |  |
| .POS | DINT | The position value identifies the current position in the Result array.<br>Select the search mode<br>If you want to detect: | Select this mode: |
| One mismatch at a time | Set the .IN bit in the compare CONTROL structure.<br>Each time the EnableIn goes from false to true, the FBC instruction searches for the next mismatch between the Source and Reference arrays. Upon finding a mismatch, the instruction sets the .FD bit, records the position of the mismatch, and stops executing. |  |  |
| All mismatches | Clear the .IN bit in the compare CONTROL structure.<br>Each time EnableIn goes from false to true, the FBC instruction searches for all mismatches between the Source and Reference arrays. |  |  |

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | See FBC Flow Chart (Prescan) |
| Rung-condition-in is false | See FBC Flow Chart (False) |
| Rung-condition-in is true | See FBC Flow Chart (True) |
| Postscan | N/A<br>FBC Flow Chart (Prescan) |

FBC Flow Chart (False)
FBC Flow Chart (True)
FBC Flow Chart (True) - continued
#### Affects Math Status Flags

No

#### Major/Minor Faults

A major fault will occur if:
| Fault type | Fault code | — |
|---|---|---|

result.POS > size of result array
4
20
See Common Attributes for operand related faults.
#### Example

Ladder Diagram

#### L5K / ladder text form

Operand order (L5K-style positional form): `FBC(Source, Reference, Result, Cmp. Control, Length, Position, Result control, Length, Position)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### PID — Proportional Integral Derivative (PID)

- **Category:** Special Instructions
- **Languages:** Ladder Diagram, Structured Text
- **Source:** docs\raw-help\special-instructions\proportional-integral-derivative--pid-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

There are data conversion rules for mixed data types within an instruction. See Data conversions.
**Ladder Diagram**
| Operand | Type | Format | Description |
|---|---|---|---|
| PID | PID | structure | PID structure |
| Process variable | SINT | tag | Value you want to control |

INT
DINT
REAL
Tieback
SINT
immediate
(optional)
INT
tag
DINT
Output of a hardware hand/auto station which is bypassing the output of the controller.
Enter 0 if you don’t want to use this parameter
REAL
Control variable
SINT
tag
Value which goes to the final control device (valve, damper, etc.)
INT
DINT
If you are using the deadband, the Control variable must be REAL or it will be forced to 0 when the error is within the deadband.
REAL
PID master loop
PID
Structure
Optional
PID tag for the master PID
If you are performing cascade control and this PID is a slave loop, enter the name of the master PID
Enter 0 if you do not want to use this parameter
Inhold bit
BOOL
tag
Optional
Current status of the inhold bit from a 1756 analog
Output channel to support bumpless restart
Inhold value
SINT
tag
Optional
INT
Data readback value from a 1756 analog output
DINT
Channel to support bumpless restart
REAL
Enter 0 if you don’t want to use this parameter
Setpoint
Display only
Current value of the setpoint
Process variable
Display only
Current value of the scaled Process_Variable
Output %
Display only
Current output percentage value
PID structure
Specify a unique PID structure for each PID instruction.
| Mnemonic | Data Type | Description |
|---|---|---|
| .CTL | DINT | The .CTL member provides access to the status members (bits) in one, 32-bit word.<br>Bits 07-15 are set by the PID instruction.<br>See .CTL member. |
| .SP | REAL | setpoint |
| .KP | REAL | Independent - proportional gain (unitless) |

Dependent - controller gain (unitless)
.KI
REAL
Independent - integral gain (1/sec)
Dependent - reset time (minutes per repeat)
.KD
REAL
Independent - derivative gain (seconds)
Dependent - rate time (minutes)
.BIAS
REAL
feedforward or bias %
.MAXS
REAL
maximum engineering unit scaling value
.MINS
REAL
minimum engineering unit scaling value
.DB
REAL
deadband engineering units
.SO
REAL
set
.MAXO
REAL
maximum output limit (% of output)
.MINO
REAL
minimum output limit (% of output)
.UPD
REAL
loop update time (seconds)
.PV
REAL
scaled PV value
.ERR
REAL
scaled error value
.OUT
REAL
output %
.PVH
REAL
process variable high alarm limit
.PVL
REAL
process variable low alarm limit
.DVP
REAL
positive deviation alarm limit
.DVN
REAL
negative deviation alarm limit
.PVDB
REAL
process variable alarm deadband
.DVDB
REAL
deviation alarm deadband
.MAXI
REAL
maximum PV value (unscaled input)
.MINI
REAL
minimum PV value (unscaled input)
.TIE
REAL
tieback value for manual control
.MAXCV
REAL
maximum CV value (corresponding to 100%)
.MINCV
REAL
minimum CV value (corresponding to 0%)
.MINITIE
REAL
minimum tieback value (corresponding to 100%)
.MAXTIE
REAL
maximum tieback value (corresponding to 0%)
.DATA[17]
REAL
The .DATA member stores:
.DATA[0] - integral accumulation
.DATA[1] - derivative smoothing temporary value
.DATA[2] - previous .PV value
.DATA[3] - previous .ERR value
.DATA[4] - previous valid .SP value
.DATA[5] - percent scaling constant
.DATA[6] - .PV scaling constant
.DATA[7] - derivative scaling constant
.DATA[8] - previous .KP value
.DATA[9] - previous .KI value
.DATA[10] - previous .KD value
.DATA[11] - dependend gain .KP
.DATA[12] - dependend gain .KI
.DATA[13] - dependend gain .KD
.DATA[14] - previous .CV value
.DATA[15] - .CV descaling constant
.DATA[16] - tieback descaling constant
The .CTL member
| Bit | Number | Description |
|---|---|---|
| .EN | 31 |  |
| .CT | 30 | cascade type (0=slave; 1=master) |
| .CL | 29 | cascade loop (0=no; 1=yes) |
| .PVT | 28 | process variable tracking (0=no; 1=yes) |
| .DOE | 27 | derivative of (0=PV; 1=error) |
| .SWM | 26 | software mode (0=no-auto); 1=yes- sw manual) |
| .CA | 25 | control action (0=reverse (SP-PV); 1=direct (PV- SP)) |
| .MO | 24 | station mode (0=automatic; 1=manual) |
| .PE | 23 | PID equation (0=independent; 1=dependent) |
| .NDF | 22 | derivative smoothing (0=no; 1=yes) |
| .NOBC | 21 | bias calculation (0=no; 1=yes) |
| .NOZC | 20 | zero crossing (0=no; 1=for deadband) |
| .INI | 15 | PID initialized (0=no; 1=yes) |
| .SPOR | 14 | setpoint out of range (0=no; 1=yes) |
| .OLL | 13 | CV is below minimum output value (0=no; 1=yes) |
| .OLH | 12 | CV is above maximum output value (0=no; 1=yes) |
| .EWD | 11 | error is within deadband (0=no; 1=yes) |
| .DVNA | 10 | error is alarmed low (0=no; 1=yes) |
| .DVPA | 9 | error is alarmed high (0=no; 1=yes) |
| .PVLA | 8 | PV is alarmed low (0=no; 1=yes) |
| .PVHA | 7 | PV is alarmed high (0=no; 1=yes) |

Required/Default values: (not documented on page)

#### Description

(not documented on page)

#### Affects Math Status Flags

No

#### Major/Minor Faults

A minor fault will occur if:
| Fault Type | Fault Code | — |
|---|---|---|
| UPD ≥ 0 | 4 | 35 |

_(Leftmost column header not documented on page; rows list condition | fault type | fault code.)_

setpoint out of range
4
36
See Common Attributes for operand-related faults.
Special Instructions
Using PID Instructions
Anti-reset Windup and Bumpless Transfer From Manual To Auto (PID)
Bumpless Restart (PID)
Cascading Loops (PID)
Controlling a Ratio (PID)
Derivative Smoothing (PID)
Feedforward or Output Biasing (PID)
PID Instruction Timing
Setting the Deadband (PID)
Using Output Limiting (PID)
#### L5K / ladder text form

Operand order (L5K-style positional form): `PID(PID, Process variable)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

#### Related / reference pages (compact index)

#### PID — Anti-reset Windup and Bumpless Transfer From Manual To Auto (PID)

- The PID instruction automatically avoids reset windup by preventing the integral term from accumulating whenever the CV output reaches its maximum or minimum values, as set by .MAXO and .MINO.
- Full page text: `docs\raw-help\special-instructions\proportional-integral-derivative--pid-__anti-reset-windup-bumpless-transfer-manual-auto--p.txt`

#### PID — Bumpless Restart (PID)

- The PID instruction can interact with the 1756 analog output modules to support a bumpless restart when the controller changes from Program to Run mode or when the controller powers up.
- Full page text: `docs\raw-help\special-instructions\proportional-integral-derivative--pid-__bumpless-restart--pid-.txt`

#### PID — Cascading Loops (PID)

- The PID cascades two loops by assigning the output in percent of the master loop to the setpoint of the slave loop.
- Full page text: `docs\raw-help\special-instructions\proportional-integral-derivative--pid-__cascading-loops--pid-.txt`

#### PID — Controlling a Ratio (PID)

- You can maintain two values in a ratio by using these parameters:
- Full page text: `docs\raw-help\special-instructions\proportional-integral-derivative--pid-__controlling-a-ratio--pid-.txt`

#### PID — Derivative Smoothing (PID)

- The derivative calculation is enhanced by a derivative smoothing filter.
- Full page text: `docs\raw-help\special-instructions\proportional-integral-derivative--pid-__derivative-smoothing--pid-.txt`

#### PID — Feedforward or Output Biasing (PID)

- Feedforward a disturbance from the system by feeding the .BIAS value into the PID instruction’s feedforward/bias value.
- Full page text: `docs\raw-help\special-instructions\proportional-integral-derivative--pid-__feedforward-or-output-biasing--pid-.txt`

#### TIMING — PID Instruction Timing

- The PID instruction and the sampling of the process variable need to be updated at a periodic rate.
- Full page text: `docs\raw-help\special-instructions\proportional-integral-derivative--pid-__pid-instruction-timing.txt`

#### PID — Setting the Deadband (PID)

- The adjustable deadband lets you select an error range above and below the setpoint where output does not change as long as the error remains within this range.
- Full page text: `docs\raw-help\special-instructions\proportional-integral-derivative--pid-__setting-the-deadband--pid-.txt`

#### PID — Using Output Limiting (PID)

- Set an output limit (percentage of output) on the control output.
- Full page text: `docs\raw-help\special-instructions\proportional-integral-derivative--pid-__using-output-limiting--pid-.txt`

#### INSTRUCTIONS — Using PID Instructions

- After entering the PID instruction and specifying the PID structure, use the configuration tabs to specify how the PID instruction should function.
- Full page text: `docs\raw-help\special-instructions\proportional-integral-derivative--pid-__using-pid-instructions.txt`



## Statistical Instructions

The Statistical instructions include these instructions:

### MAVE — Moving Average (MAVE)

- **Category:** Statistical Instructions
- **Languages:** Function Block, Structured Text (NOT available in: Ladder Diagram)
- **Source:** docs\raw-help\statistical-instructions\mave.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, CompactGuardLogix 5370, GuardLogix 5570, CompactGuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| MAVE tag | MOVING_AVERAGE | structure | MAVE structure |
| storage | REAL | array | Holds the moving average samples. This array must be at least as large as NumberOfSamples. |
| weight | REAL | array | (optional)<br>Used for weighted averages. This array must be at least as large as NumberOfSamples. Element [0] is used for the newest sample; element [n] is used for the oldest sample. |

Required/Default values: (not documented on page)

#### Description

The MAVE instruction calculates a weighted or non-weighted moving average of the input signal. The NumberOfSamples specifies the length of the moving average span. At every scan of the block when Sample Enable is set, the instruction moves the value of In into the storage array and discards the oldest value. Each Inn has a user-configured Weightn, which is used if UseWeights is set.
| Condition | Action |
|---|---|
| Weighted averaging method<br>UseWeights is set. |  |
| Uniform averaging method<br>UseWeights is cleared. | The instruction will not place an invalid In value (NAN or ± INF) into the storage array. When In is invalid, the instruction sets Out = In and logs an overflow minor fault, if this reporting is enabled. When In becomes valid, the instruction initializes the averaging algorithm and continues executing.<br>You can make runtime changes to the NumberOfSamples parameter. If you increase the number, the instruction incrementally averages new data from the current sample size to the new sample size. If you decrease the number, the instruction recalculates the average from the beginning of the sample array to the new NumberOfSamples value.<br>Initializing the Averaging Algorithm<br>Certain conditions, such as instruction first scan and instruction first run, require the instruction to initialize the moving average algorithm. When this occurs, the instruction considers the sample StorageArray empty and incrementally averages samples from 1 to the NumberOfSamples value. For example: |


#### Execution

**Function Block**
| Condition/State | Action Taken |
|---|---|
| Prescan | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is false | Request re-initialization of Storage array the next time the instruction executes. |
| Tag.EnableIn is true | EnableIn and EnableOut bits are set to true.<br>The instruction executes. |
| Instruction first run | N/A |
| Instruction first scan | Initialize Out to zero. |
| Postscan | EnableIn and EnableOut bits are cleared to false. |

**Structured Text**
| Condition/State | Action Taken |
|---|---|
| Prescan | See Prescan in the Function Block table. |
| Normal Execution | See Tag.EnableIn is true in the Function Block table. |
| Postscan | See Postscan in the Function Block table. |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `MAVE(MAVE tag, storage, weight)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### MAXC — Maximum Capture (MAXC)

- **Category:** Statistical Instructions
- **Languages:** Function Block, Structured Text (NOT available in: Ladder Diagram)
- **Source:** docs\raw-help\statistical-instructions\maxc.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, CompactGuardLogix 5370, GuardLogix 5570, CompactGuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| MAXC tag | MAXIMUM_CAPTURE | Structure | MAXC structure |

Required/Default values: (not documented on page)

#### Description

The MAXC instruction executes this algorithm:
| Condition | Action |
|---|---|
| Reset is set | LastMaximum = Reset value<br>Out = LastMaximum |
| Reset is cleared | If In > LastMaximum then update LastMaximum.<br>Out = LastMaximum. |


#### Execution

**Function Block**
| Condition/State | Action Taken |
|---|---|
| Prescan | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is false | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is true | EnableIn and EnableOut bits are set to true.<br>The instruction executes. |
| Instruction first run | N/A |
| Instruction first scan | Set request to initialize the Maximum value with the current input. |
| Postscan | EnableIn and EnableOut bits are cleared to false. |

**Structured Text**
| Condition/State | Action Taken |
|---|---|
| Prescan | See Prescan in the Function Block table. |
| Normal Execution | See Tag.EnableIn is true in the Function Block table. |
| Postscan | See Postscan in the Function Block table. |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Common Attributes  for operand-related faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `MAXC(MAXC tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### MINC — Minimum Capture (MINC)

- **Category:** Statistical Instructions
- **Languages:** Function Block, Structured Text (NOT available in: Ladder Diagram)
- **Source:** docs\raw-help\statistical-instructions\minc.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, CompactGuardLogix 5370, GuardLogix 5570, CompactGuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| MINC tag | MINIMUM_CAPTURE | structure | MINC structure |

Required/Default values: (not documented on page)

#### Description

The MINC instruction executes this algorithm:
| Condition | Action |
|---|---|
| Reset is set | LastMinimum = ResetValue<br>Out = ResetValue |
| Reset is cleared | If In < LastMinimum then update LastMinimum.<br>Out = LastMinimum. |


#### Execution

**Function Block**
| Condition/State | Action Taken |
|---|---|
| Prescan | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is false | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is true | EnableIn and EnableOut bits are set to true.<br>The instruction executes. |
| Instruction first run | N/A |
| Instruction first scan | Set request to initialize the Maximum value with the current input. |
| Postscan | EnableIn and EnableOut bits are cleared to false. |

**Structured Text**
| Condition/State | Action Taken |
|---|---|
| Prescan | See Prescan in the Function Block table. |
| Normal Execution | See Tag.EnableIn is true in the Function Block table. |
| Postscan | See Postscan in the Function Block table. |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `MINC(MINC tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### MSTD — Moving Standard Deviation (MSTD)

- **Category:** Statistical Instructions
- **Languages:** Function Block, Structured Text (NOT available in: Ladder Diagram)
- **Source:** docs\raw-help\statistical-instructions\mstd.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, CompactGuardLogix 5370, GuardLogix 5570, CompactGuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| block tag | MOVING_STD_DEV | structure | MSTD structure |
| StorageArray | REAL | array | Holds the In samples. This array must be at least as large as NumberOfSamples. |

Required/Default values: (not documented on page)

#### Description

The MSTD instruction supports any input queue length. Each scan, if SampleEnable is set, the instruction enters the value of In into a storage array. When the storage array is full, each new value of In causes the oldest entry to be deleted.
The MSTD instructions uses these equations for the outputs:
| Condition | Action |
|---|---|
| Average |  |
| Out | The instruction will not place an invalid In value (NAN or  INF) into the storage array. When In is invalid, the instruction sets Out = In, sets Average = In, and logs an overflow minor fault, if this reporting is enabled. When In becomes valid, the instruction initializes the standard deviation algorithm and continues executing.<br>You can make runtime changes to the NumberOfSamples parameter. If you increase the number, the instruction incrementally processes new data from the current sample size to the new sample size. If you decrease the number, the instruction re-calculates the standard deviation from the beginning of the sample array to the new NumberOfSamples value.<br>Initializing the Standard Deviation Algorithm<br>Certain conditions, such as instruction first scan and instruction first run, require the instruction to initialize the standard deviation algorithm. When this occurs, the instruction considers the StorageArray empty and incrementally processes samples from 1 to the NumberOfSamples value. For example: |


#### Execution

**Function Block**
| Condition/State | Action Taken |
|---|---|
| Prescan | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is false | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is true | EnableIn and EnableOut bits are set to true.<br>The instruction executes. |
| Instruction first run | Initialize the previous Output and Average. |
| Instruction first scan | Initialize Out to zero.<br>Initialize Average to Input<br>Initialize the instruction algorithm. |
| Postscan | EnableIn and EnableOut bits are cleared to false. |

**Structured Text**
| Condition/State | Action Taken |
|---|---|
| Prescan | See Prescan in the Function Block table. |
| Normal Execution | See Tag.EnableIn is true in the Function Block table. |
| Postscan | See Postscan in the Function Block table. |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `MSTD(block tag, StorageArray)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)



## Timer and Counter Instructions

Timers and counters control operations based on time or the number of events.

### CTD — Count Down (CTD)

- **Category:** Timer and Counter Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block, Structured Text)
- **Source:** docs\raw-help\timer-and-counter-instructions\count-down--ctd-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structure operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
**Ladder Diagram**
| Operand | Data Type | Format | Description |
|---|---|---|---|
| Counter | COUNTER | tag | Counter structure |
| Preset | DINT | immediate | Value of Counter.PRE. |
| Accum | DINT | immediate | Value of Counter.ACC.<br>Preset and Accum (corresponding to .PRE and .ACC in the counter tag) are pseudo-operands. For details, see Pseudo-operand initialization. |

Required/Default values: (not documented on page)

> Preset and Accum (corresponding to .PRE and .ACC in the counter tag) are pseudo-operands. For details, see Pseudo-operand initialization.

#### Description

The CTD instruction is typically used with a CTU instruction that references the same counter structure.
When rung-condition-in is set to true and .CD is false, .ACC will be decremented by one. When rung-condition-in is false, .CD will be cleared to false.

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | The .CD bit is set to true to prevent invalid decrements during the first program scan. |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in<br>See CTD Flow Chart (False) |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in<br>See CTD Flow Chart (True) |
| Postscan | N/A |

CTD Flow Chart (False)
CTD Flow Chart (True)
#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Index through arrays for array-indexing faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `CTD(Counter, Preset, Accum)`
Pseudo-operands: see the note under Operands (PRE/ACC-style pseudo-operands map to structure members).
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### CTU — Count Up (CTU)

- **Category:** Timer and Counter Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block, Structured Text)
- **Source:** docs\raw-help\timer-and-counter-instructions\count-up--ctu-.txt
- **Applies to:** This information applies to the CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structure operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
**Ladder Diagram**
| Operand | Data Type | Format | Description |
|---|---|---|---|
| Counter | COUNTER | tag | Counter structure |
| Preset | DINT | immediate | Value of Counter.PRE. |
| Accum | DINT | immediate | Value of Counter.ACC.<br>Length (corresponding to .LEN in the control tag) is a pseudo-operand. For details, see Pseudo-operand initialization. |

Required/Default values: (not documented on page)

> Length (corresponding to .LEN in the control tag) is a pseudo-operand. For details, see Pseudo-operand initialization.

#### Description

When rung-condition-in is set to true and .CU is false, ACC will be incremented by one. When rung-condition-in is false, .CU will be cleared to false.

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | The .CU bit is set to true to prevent invalid increments during the first program scan. |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in<br>See CTU Flow Chart (False) |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in<br>See CTU Flow Chart (True) |
| Postscan | N/A |

CTU Flow Chart (False)
CTU Flow Chart (True)
#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Index through arrays for array-indexing faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `CTU(Counter, Preset, Accum)`
Pseudo-operands: see the note under Operands (PRE/ACC-style pseudo-operands map to structure members).
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### CTUD — Count Up/Down (CTUD)

- **Category:** Timer and Counter Instructions
- **Languages:** Function Block, Structured Text (NOT available in: Ladder Diagram)
- **Source:** docs\raw-help\timer-and-counter-instructions\count-up-down--ctud-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

**Structured Text**
| Variable | Type | Format | Description |
|---|---|---|---|
| CTUD tag | FBD_COUNTER | Structure | CTUD structure<br>See Structured Text Syntax for more information on the syntax of expressions within structured text. |

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| CTUD tag | FBD_COUNTER | Structure | CTUD structure |

Required/Default values: (not documented on page)

#### Description

When true and CUEnable is true, the CTUD instructions increments the counter by one. When true and CDEnable is true, the CTUD instruction decrements the counter by one.
Both the CUEnable and CDEnable input parameters can be toggled during the same scan. The instruction executes the count up prior to the count down.
Count Up
Count Down
When disabled, the CTUD instruction retains its accumulated value. Set the Reset input parameter to reset the instruction.

#### Execution

**Function Block**
| Condition/State | Action Taken |
|---|---|
| Prescan | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is false | EnableIn and EnableOut bits are cleared to false. Initialize data to require a "zero to one" transition of CuEnable or CdEnable to effect ACC. |
| Tag.EnableIn is true | EnableIn and EnableOut bits are set to true.<br>The instruction executes. |
| Instruction first run | Initialize data to require a "zero to one" transition of CuEnable or CdEnable to effect ACC. |
| Instruction first scan | Initialize data to require a "zero to one" transition of CuEnable or CdEnable to effect ACC. |
| Postscan | EnableIn and EnableOut bits are cleared to false. |

**Structured Text**
| Condition/State | Action Taken |
|---|---|
| Prescan | See Prescan in the Function Block table. |
| Normal execution | See Tag.EnableIn is true in the Function Block table. |
| Postscan | See Postscan in the Function Block table. |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `CTUD(CTUD tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### RES — Reset (RES)

- **Category:** Timer and Counter Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block, Structured Text)
- **Source:** docs\raw-help\timer-and-counter-instructions\reset--res-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structure operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
**Ladder Diagram**
| Operand | Data Type | Format | Description |
|---|---|---|---|
| Structure | TIMER<br>CONTROL<br>COUNTER | Tag | Structure to reset |

Required/Default values: (not documented on page)

#### Description

When true, the RES instruction clears these elements:
When using a RES instruction for a:
The instruction clears:
TIMER
.ACC value to 0
control status bits to false
COUNTER
.ACC value to 0
control status bits to false
CONTROL
.POS value to 0
control status bits to false

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in. |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in.<br>Reset the specified structure. |
| Postscan | N/A |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Index through arrays for array-indexing faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `RES(Structure)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### RTO — Retentive Timer On (RTO)

- **Category:** Timer and Counter Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block, Structured Text)
- **Source:** docs\raw-help\timer-and-counter-instructions\retentive-timer-on--rto-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structure operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
**Ladder Diagram**
| Operand | Data Type | Format | Description |
|---|---|---|---|
| Timer | TIMER | tag | Timer structure |
| Preset | DINT | immediate | Value of Timer.PRE. |
| Accum | DINT | immediate | Value of Timer.ACC.<br>Preset and Accum (corresponding to .PRE and .ACC in the timer tag) are pseudo-operands. For details, see Pseudo-operand initialization. |

Required/Default values: (not documented on page)

> Preset and Accum (corresponding to .PRE and .ACC in the timer tag) are pseudo-operands. For details, see Pseudo-operand initialization.

#### Description

The RTO instruction accumulates time until:
The timer is disabled.
The timer completes.
The time base is always 1 millisecond. For example, for a 2 second timer, enter 2000 for the .PRE value.
The timer will set the .DN bit to true when the timer completes.
When enabled, timing can be paused by setting the .DN bit to true and resumed by clearing the .DN bit to false.
How a Timer Runs
A timer runs by subtracting the time of its last scan from the current time:
ACC = ACC + (current_time - last_time_scanned)
After it updates the ACC, the timer sets last_time_scanned = current_time. This gets the timer ready for the next scan.

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | The .EN bit is cleared to false.<br>The .TT bit is cleared to false. |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in<br>The .EN bit is cleared to false.<br>The .TT bit is cleared to false. |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in<br>See RTO Flow Chart (True). |
| Postscan | N/A |

RTO Flow Chart (True)
#### Affects Math Status Flags

No

#### Major/Minor Faults

A major fault will occur if:
| Fault type | Fault code | — |
|---|---|---|
| .PRE < 0 | 4 | 34 |

_(Leftmost column header not documented on page; rows list condition | fault type | fault code.)_

.ACC < 0
4
34
See Index through arrays for array-indexing faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `RTO(Timer, Preset, Accum)`
Pseudo-operands: see the note under Operands (PRE/ACC-style pseudo-operands map to structure members).
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### RTOR — Retentive Timer On with Reset (RTOR)

- **Category:** Timer and Counter Instructions
- **Languages:** Function Block, Structured Text (NOT available in: Ladder Diagram)
- **Source:** docs\raw-help\timer-and-counter-instructions\retentive-timer-on-with-reset--rtor-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

**Structured Text**
| Variable | Type | Format | Description |
|---|---|---|---|
| RTOR tag | FBD_TIMER | Structure | RTOR structure<br>See Structured Text Syntax for more information on the syntax of expressions within structured text. |

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| RTOR tag | FBD_TIMER | Structure | RTOR structure |

Required/Default values: (not documented on page)

#### Description

The RTOR instruction accumulates time until it is false. When the RTOR instruction is false, it retains its ACC value. You must clear the .ACC value using the Reset input.
The time base is always 1 msec. For example, for a 2-second timer, enter 2000 for the PRE value.
Set the Reset input parameter to reset the instruction. If TimerEnable is set when Reset is set, the RTOR instruction begins timing again when Reset is cleared.
How a Timer Runs
A timer runs by subtracting the time of its last scan from the current time:
ACC = ACC + (current_time - last_time_scanned)
After it updates the ACC, the timer sets last_time_scanned= current_time. This gets the timer ready for the next scan.
IMPORTANT: Be sure to scan the timer at least every 69 minutes while it runs. Otherwise, the ACC value won’t be correct.
The last_time_scanned value has a range of up to 69 minutes. The timer’s calculation rolls over if you don’t scan the timer within 69 minutes. The ACC value won’t be correct if this happens.
While a timer runs, scan it within 69 minutes if you put it in a:
Subroutine
Section of code that is between JMP and LBL instructions
Sequential function chart (SFC)
Event or periodic task
State routine of a phase

#### Execution

**Function Block**
| Condition/State | Action Taken |
|---|---|
| Prescan | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is false | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is true | EnableIn and EnableOut bits are set to true.<br>The instruction executes.<br>When the Reset input parameter is set, the instruction clears EN, TT and DN and sets ACC = 0. |
| Instruction first run | EN, TT and DN are cleared to false.<br>The instruction executes. |
| Instruction first scan | N/A |
| Postscan | EnableIn and EnableOut are cleared to false. |

**Structured Text**
| Condition/State | Action Taken |
|---|---|
| Prescan | See Prescan in the Function Block table. |
| Normal execution | See Tag.EnableIn is true in the Function Block table. |
| Postscan | See Postscan in the Function Block table. |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `RTOR(RTOR tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### TOF — Timer Off Delay (TOF)

- **Category:** Timer and Counter Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block, Structured Text)
- **Source:** docs\raw-help\timer-and-counter-instructions\timer-off-delay--tof-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structure operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
**Ladder Diagram**
| Operand | Data Type | Format | Description |
|---|---|---|---|
| Timer | TIMER | tag | Timer structure |
| Preset | DINT | immediate | Value of Timer.PRE. |
| Accum | DINT | immediate | Value of Timer.ACC.<br>Preset and Accum (corresponding to .PRE and .ACC in the timer tag) are pseudo-operands. For details, see Pseudo-operand initialization. |

Required/Default values: (not documented on page)

> Preset and Accum (corresponding to .PRE and .ACC in the timer tag) are pseudo-operands. For details, see Pseudo-operand initialization.

#### Description

The TOF instruction accumulates time until:
The timer is disabled
The timer completes
The time base is always 1 millisecond. For example, for a 2 second timer, enter 2000 for the .PRE value.
The timer will clear the .DN bit to false when the timer completes.
When enabled, timing can be paused by clearing the .DN bit to false and resumed by setting the .DN bit to true.
How a Timer Runs
A timer runs by subtracting the time of its last scan from the current time:
ACC = ACC + (current_time - last_time_scanned)
After it updates the ACC, the timer sets last_time_scanned = current_time. This gets the timer ready for the next scan.

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | The .EN bit is cleared to false.<br>The .TT bit is cleared to false.<br>The .DN bit is cleared to false.<br>The .ACC value is set to equal the .PRE value. |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in<br>See TOF Flow Chart (False). |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in<br>The .EN bit is set to true.<br>The .TT bit is cleared to false.<br>The .DN bit is set to true.<br>The .ACC value is cleared to zero. |
| Postscan | The .EN bit is cleared to false.<br>The .TT bit is cleared to false.<br>The .DN bit is cleared to false.<br>The .ACC value is set to equal the .PRE value. |

TOF Flow Chart (False)
#### Affects Math Status Flags

No

#### Major/Minor Faults

A major fault will occur if:
| Fault type | Fault code | — |
|---|---|---|
| .PRE < 0 | 4 | 34 |

_(Leftmost column header not documented on page; rows list condition | fault type | fault code.)_

.ACC < 0
4
34
See Index through arrays for array-indexing faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `TOF(Timer, Preset, Accum)`
Pseudo-operands: see the note under Operands (PRE/ACC-style pseudo-operands map to structure members).
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### TOFR — Timer Off Delay with Reset (TOFR)

- **Category:** Timer and Counter Instructions
- **Languages:** Function Block, Structured Text (NOT available in: Ladder Diagram)
- **Source:** docs\raw-help\timer-and-counter-instructions\timer-off-delay-with-reset--tofr-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

**Structured Text**
| Variable | Type | Format | Description |
|---|---|---|---|
| TOFR tag | FBD_TIMER | Structure | TOFR structure<br>See Structured Text Syntax for more information on the syntax of expressions within structured text. |

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| TOFR tag | FBD_TIMER | Structure | TOFR structure |

Required/Default values: (not documented on page)

#### Description

When true, the TOFR instruction accumulates time until the:
TOFR instruction is disabled
ACC is greater than or equal to PRE
The time base is always 1 msec. For example, for a 2-second timer, enter 2000 for the PRE value.
Set the Reset input parameter to reset the instruction. If TimerEnable is false when Reset is true, the TOFR instruction does not begin timing again when Reset is false.
How a Timer Runs
A timer runs by subtracting the time of its last scan from the current time:
ACC = ACC + (current_time - last_time_scanned)
After it updates the ACC, the timer sets last_time_scanned= current_time. This gets the timer ready for the next scan.
IMPORTANT: Be sure to scan the timer at least every 69 minutes while it runs. Otherwise, the ACC value won’t be correct.
The last_time_scanned value has a range of up to 69 minutes. The timer’s calculation rolls over if you don’t scan the timer within 69 minutes. The ACC value won’t be correct if this happens.
While a timer runs, scan it within 69 minutes if you put it in a:
Subroutine
Section of code that is between JMP and LBL instructions
Sequential function chart (SFC)
Event or periodic task
State routine of a phase

#### Execution

**Function Block**
| Condition/State | Action Taken |
|---|---|
| Prescan | EnableIn and EnableOut bits are cleared to false. |

Tag. EnableIn is false
EnableIn and EnableOut bits are cleared to false.
Tag. EnableIn is true
EnableIn and EnableOut bits are set to true.
The main algorithm of the instruction will be executed and outputs will be updated.
Instruction first run
N/A
Instruction first scan
EN, TT and DN are cleared ACC value is not modified.
Postscan
EnableIn and EnableOut bits are cleared to false.
**Structured Text**
| Condition/State | Action Taken |
|---|---|
| Prescan | See Prescan in the Function Block table. |
| Normal execution | See Tag.EnableIn is true in the Function Block table. |
| Postscan | See Postscan in the Function Block table. |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `TOFR(TOFR tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### TON — Timer On Delay (TON)

- **Category:** Timer and Counter Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block, Structured Text)
- **Source:** docs\raw-help\timer-and-counter-instructions\timer-on-delay--ton-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structure operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
**Ladder Diagram**
| Operand | Data Type | Format | Description |
|---|---|---|---|
| Timer | TIMER | tag | Timer structure |
| Preset | DINT | immediate | Value of Timer.PRE. |
| Accum | DINT | immediate | Value of Timer.ACC.<br>Preset and Accum (corresponding to .PRE and .ACC in the timer tag) are pseudo-operands. For details, see Pseudo-operand initialization. |

Required/Default values: (not documented on page)

> Preset and Accum (corresponding to .PRE and .ACC in the timer tag) are pseudo-operands. For details, see Pseudo-operand initialization.

#### Description

The TON instruction accumulates time from the time it is enabled until:
The timer is disabled
The timer completes
The time base is always 1 millisecond. For example, for a 2 second timer, enter 2000 for the .PRE value.
The timer will set the .DN bit to true when the timer completes.
When enabled, timing can be paused by setting the .DN bit to true and resumed by clearing the .DN bit to false.
How a Timer Runs
A timer runs by subtracting the time of its last scan from the current time:
ACC = ACC + (current_time - last_time_scanned)
After it updates the ACC, the timer sets last_time_scanned = current_time. This gets the timer ready for the next scan.

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | The .EN bit is cleared to false.<br>The .TT bit is cleared to false.<br>The .DN bit is cleared to false.<br>The .ACC value is cleared to zero. |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in<br>The .EN bit is cleared to false.<br>The .TT bit is cleared to false.<br>The .DN bit is cleared to false.<br>The .ACC value is cleared to zero. |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in<br>See TON Flow Chart (True) |
| Postscan | The .EN bit is cleared to false.<br>The .TT bit is cleared to false.<br>The .DN bit is cleared to false.<br>The .ACC value is cleared to zero. |

TON Flow Chart (True)
#### Affects Math Status Flags

No

#### Major/Minor Faults

A major fault will occur if:
| Fault type | Fault code | — |
|---|---|---|
| .PRE < 0 | 4 | 34 |

_(Leftmost column header not documented on page; rows list condition | fault type | fault code.)_

.ACC < 0
4
34
See Index through arrays for array-indexing faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `TON(Timer, Preset, Accum)`
Pseudo-operands: see the note under Operands (PRE/ACC-style pseudo-operands map to structure members).
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### TONR — Timer On Delay with Reset (TONR)

- **Category:** Timer and Counter Instructions
- **Languages:** Function Block, Structured Text (NOT available in: Ladder Diagram)
- **Source:** docs\raw-help\timer-and-counter-instructions\timer-on-delay-with-reset--tonr-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

**Structured Text**
| Operand | Type | Format | Description |
|---|---|---|---|
| TONR tag | FBD_TIMER | Structure | TONR structure<br>See Structured Text Syntax for more information on the syntax of expressions within structured text. |

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| TONR tag | FBD_TIMER | Structure | TONR structure |

Required/Default values: (not documented on page)

#### Description

When true, the TONR instruction accumulates time until the:
TONR instruction is disabled
ACC  PRE
The time base is always 1 msec. For example, for a 2-second timer, enter 2000 for the PRE value.
Set the Reset input parameter to reset the instruction. If TimerEnable is set when Reset is true, the TONR instruction begins timing again when Reset is false.
How a Timer Runs
A timer runs by subtracting the time of its last scan from the current time:
ACC = ACC + (current_time - last_time_scanned)
After it updates the ACC, the timer sets last_time_scanned= current_time. This gets the timer ready for the next scan.
IMPORTANT: Be sure to scan the timer at least every 69 minutes while it runs. Otherwise, the ACC value will not be correct.
The last_time_scanned value has a range of up to 69 minutes. The timer’s calculation rolls over if you don’t scan the timer within 69 minutes. The ACC value won’t be correct if this happens.
While a timer runs, scan it within 69 minutes if you put it in a:
Subroutine
Section of code that is between JMP and LBL instructions
Sequential function chart (SFC)
Event or periodic task
State routine of a phase

#### Execution

**Function Block**
| Condition/State | Action Taken |
|---|---|
| Prescan | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is false | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is true | EnableIn and EnableOut bits are set to true.<br>The main algorithm of the instruction is executed and outputs are updated. |
| Instruction first run | N/A |
| Instruction first scan | EN, TT and DN are cleared ACC value is set to 0. |
| Postscan | EnableIn and EnableOut bits are cleared to false. |

**Structured Text**
| Condition/State | Action Taken |
|---|---|
| Prescan | See Prescan in the Function Block table. |
| Normal execution | See Tag.EnableIn is true in the Function Block table. |
| Postscan | See Postscan in the Function Block table. |

#### Affects Math Status Flags

No

#### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `TONR(TONR tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)



## Trigonometric Instructions

The trigonometric instructions evaluate arithmetic operations using trigonometric operations.

### ACOS — Arc Cosine (ACOS)

- **Category:** Trigonometric Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\trigonometric-instructions\arc-cosine--acos-.txt

#### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structured operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
**Ladder Diagram**
| Operand | Data Type<br>CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Format | Description |
|---|---|---|---|---|
| Source | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | Immediate<br>tag | Value to convert to arc cosine. |
| Destination | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | tag | Tag to store result of the instruction. |

**Function Block Diagram**
FBD Block
| Operand | Type | Format | Description |
|---|---|---|---|
| ACOS | FBD_MATH_ADVANCED | tag | ACS structure |

Required/Default values: (not documented on page)

#### Description

The ACOS instruction takes the arc cosine of the Source value and stores the result in the Destination (in radians). The ACOS operator/function computes the arc cosine of the Source and returns the floating point result. The Source must be greater than or equal to -1 and less than or equal to 1. The resulting value in the Destination is greater than or equal to 0 or less than or equal to pi (where pi = 3.141593). If Source is smaller than -1 or greater than 1 then Destination is set to NAN.

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in. |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in.<br>Dest = arc cosine value of the Source. |
| Postscan | N/A |

**Function Block Diagram**
FBD Block
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| EnableIn is false. | Set EnableOut to EnableIn. |
| EnableIn is true | Dest = arc cosine value of the Source.<br>If overflow occurs<br>Clear EnableOut to false.<br>else<br>Set EnableOut to true. |
| Instruction first scan | N/A |
| Instruction first run | N/A |
| Postscan | N/A |

FBD Function
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Normal Scan | Dest = arc cosine value of the Source. |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A |

#### Affects Math Status Flags

Yes

#### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `ACOS(Source, Destination)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### ASIN — Arc Sine (ASIN)

- **Category:** Trigonometric Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\trigonometric-instructions\arc-sine--asin-.txt

#### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structured operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
**Ladder Diagram**
| Operand | Data Type<br>CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Format | Description |
|---|---|---|---|---|
| Source | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | Immediate<br>tag | Value to convert to arc sine |
| Destination | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | tag | Tag to store result of the instruction |

**Function Block Diagram**
FBD Block
| Operand | Type | Format | Description |
|---|---|---|---|
| ASN | FBD_MATH_ADVANCED | tag | ASN structure |

FBD Function
TIP: FBD Function is applicable to CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers only.
| Operand | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Description | — | — |
|---|---|---|---|---|
| Source | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | Value to convert to arc sine.<br>Output Operand (Right Pin) | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Description |
| Dest | REAL<br>LREAL | Result of the function.<br>See FBD Functions. |  |  |

Required/Default values: (not documented on page)

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in. |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in.<br>Dest = arc sine value of the Source. |
| Postscan | N/A |

**Function Block Diagram**
FBD Block
| Condition/State | Action Taken | — |
|---|---|---|
| Prescan | N/A |  |
| EnableIn is false | Set EnableOut to EnableIn. |  |
| EnableIn is true | Dest = arc sine value of the Source.<br>If overflow occurs<br>Clear EnableOut to false.<br>else<br>Set EnableOut to true. |  |
| Instruction first scan | N/A |  |
| Instruction first run | N/A |  |
| Postscan | N/A<br>FBD Function<br>TIP: FBD Function is applicable to CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers only.<br>Condition/State | Action Taken |
| Prescan | N/A |  |
| Normal Scan | Dest = arc since value of the Source. |  |
| Instruction first run | N/A |  |
| Instruction first scan | N/A |  |
| Postscan | N/A |  |

#### Affects Math Status Flags

Yes

#### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `ASIN(Source, Destination)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### ATAN — Arc Tangent (ATAN)

- **Category:** Trigonometric Instructions
- **Languages:** Ladder Diagram, Function Block Diagram, Ladder Diagram, Function Block Diagram, Function Block (NOT available in: Structured Text)
- **Source:** docs\raw-help\trigonometric-instructions\arc-tangent--atan-.txt

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in. |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in.<br>Dest = arc tangent value of the Source. |
| Postscan | N/A |

**Function Block Diagram**
FBD Block
| Condition/State | Action Taken | — |
|---|---|---|
| Prescan | N/A |  |
| EnableIn is false | Set EnableOut to EnableIn. |  |
| EnableIn is true | Dest = arc tangent value of the Source.<br>If overflow occurs<br>Clear EnableOut to false.<br>else<br>Set EnableOut to true. |  |
| Instruction first scan | N/A |  |
| Instruction first run | N/A |  |
| Postscan | N/A<br>FBD Function<br>TIP: FBD Function is applicable to CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers only.<br>Condition/State | Action Taken |
| Prescan | N/A |  |
| Normal Scan | Dest = arc tangent value of the Source. |  |
| Instruction first run | N/A |  |
| Instruction first scan | N/A |  |
| Postscan | N/A |  |

#### Affects Math Status Flags

Yes

#### Major/Minor Faults

None specific to this instruction. See Index through arrays for array-indexing faults.
#### L5K / ladder text form

Operand order: (not documented on page)
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### ATAN2 — Two-Argument Arctangent (ATAN2)

- **Category:** Trigonometric Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\trigonometric-instructions\two-argument-arctangent--atan2-.txt
- **Applies to:** This information applies to the Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

#### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structured operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
**Ladder Diagram**
| Operand | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Format | Description |
|---|---|---|---|
| Source Y | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | immediate<br>tag | Source Y of ATAN2 Input |
| Source X | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | immediate<br>tag | Source X of ATAN2 Input |
| Dest | REAL<br>LREAL | tag | Tag to store result of the instruction. |

**Function Block Diagram**
FBD Function
| Operand | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Description | — | — |
|---|---|---|---|---|
| Source Y | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | Source Y of ATAN2 Input |  |  |
| Source Y | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | Source X of ATAN2 Input<br>Output Operand (Right Pin) | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Description |
| Dest | REAL<br>LREAL | Result of the function.<br>See FBD Functions.<br>Operator Aspects<br>The ATAN2 operator can be used in various RLL expressions. Similarly, the ATAN2 function is invoked in Structured Text statements. ATAN2 returns a FLOAT result containing the result of two argument arc tangent of the Source Y and Source X. Depending on the context, this value can then be type converted if appropriate. |  |  |

Required/Default values: (not documented on page)

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in. |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in.<br>Dest = ATAN2(Source Y, Source X) |
| Postscan | N/A |

**Function Block Diagram**
FBD Function
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Normal Scan | Dest = ATAN2(Source Y, Source X) |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A |

#### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `ATAN2(Source Y, Source X, Dest)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### COS — Cosine (COS)

- **Category:** Trigonometric Instructions
- **Languages:** Ladder Diagram, Function Block Diagram, Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\trigonometric-instructions\cosine--cos-.txt

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in. |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in.<br>Dest = cosine value of the Source. |
| Postscan | N/A |

**Function Block Diagram**
FBD Block
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| EnableIn is false | Set EnableOut to EnableIn. |
| EnableIn is true | Dest = cosine value of the Source.<br>If overflow occurs<br>Clear EnableOut to false<br>else<br>Set EnableOut to true. |
| Instruction first scan | N/A |
| Instruction first run | N/A |
| Postscan | N/A |

FBD Function
TIP: FBD Function is applicable to CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers only.
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Normal Scan | Dest = cosine value of the Source. |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A |

#### Affects Math Status Flags

Yes

#### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
#### L5K / ladder text form

Operand order: (not documented on page)
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### SIN — Sine (SIN)

- **Category:** Trigonometric Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\trigonometric-instructions\sine--sin-.txt

#### Operands

**Ladder Diagram**
| Operand | Data Type<br>CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Format | Description |
|---|---|---|---|---|
| Source | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | Immediate<br>tag | Value to convert to sine. |
| Destination | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | tag | Tag to store the result of the instruction. |

**Function Block Diagram**
FBD Block
| Operand | Type | Format | Description |
|---|---|---|---|
| SIN tag | FBD_MATH_ADVANCED | tag | SIN structure |

Required/Default values: (not documented on page)

#### Description

The SIN instruction takes the sine of the Source value (in radians) and stores the result in the Destination.
The SIN operator or function computes the sine of Source and returns the floating point result. The resulting value is always greater than or equal to -1 and less than or equal to 1.

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A. |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in. |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in.<br>Dest = sine value of the Source. |
| Postscan | N/A |

**Function Block**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Tag.EnableIn is false. | Set EnableOut to EnableIn. |
| Tag.EnableIn is true | Dest = sine value of the Source.<br>If overflow occurs<br>Clear EnableOut to false.<br>else<br>Set EnableOut to true. |
| Instruction first scan | N/A |
| Instruction first run | N/A |
| Postscan | N/A |

FBD Function
TIP: FBD Function is applicable to CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers only.
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Normal Scan | Dest = sine value of the Source. |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A |

#### Affects Math Status Flags

Yes

#### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `SIN(Source, Destination)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### TAN — Tangent (TAN)

- **Category:** Trigonometric Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\trigonometric-instructions\tangent--tan-.txt

#### Operands

**Ladder Diagram**
| Operand | Data Type<br>CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Format | Description |
|---|---|---|---|---|
| Source | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | Immediate<br>tag | Value to convert to tangent. |
| Destination | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | tag | Tag to store result of the instruction. |

**Function Block Diagram**
FBD Block
| Operand | Data Type | Format | Description |
|---|---|---|---|
| TAN tag | FBD_MATH_ADVANCED | Structure | TAN structure |

Required/Default values: (not documented on page)

#### Description

(not documented on page)

#### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in. |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in.<br>Dest = tangent value of the Source. |
| Postscan | N/A |

**Function Block Diagram**
FBD Block
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Tag.EnableIn is false | Set EnableOut to EnableIn. |
| Tag.EnableIn is true | Dest = tangent value of the Source.<br>If overflow occurs<br>Clear EnableOut to false.<br>else<br>Set EnableOut to true. |
| Instruction first scan | N/A |
| Instruction first run | N/A |
| Postscan | N/A |

FBD Function
TIP: FBD Function is applicable to CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers only.
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Normal Scan | Dest = tangent value of the Source. |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | N/A |

#### Affects Math Status Flags

Yes

#### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
#### L5K / ladder text form

Operand order (L5K-style positional form): `TAN(Source, Destination)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)



## Part IV — Concept & reference pages (verbatim dumps)

Full text of each page is in `docs\raw-help\_concepts\`:

- `array-concepts.txt` — US | EN
- `bit-addressing.txt` — US | EN
- `common-attributes.txt` — US | EN
- `data-conversions.txt` — US | EN
- `elementary-data-types.txt` — US | EN
- `floating-point-values.txt` — US | EN
- `immediate-values.txt` — US | EN
- `index-through-arrays.txt` — US | EN
- `interpret-the-attribute-tables.txt` — US | EN
- `math-status-flags.txt` — US | EN
- `pseudo-operand-initialization.txt` — US | EN
- `structures.txt` — US | EN
- `time-and-date-data-types.txt` — US | EN
- `time-and-date-data-types__gsv-ssv-support-time-date-data-types.txt` — US | EN
- `understand-instruction-timing.txt` — US | EN
- `understand-instruction-timing__immediate-type-instructions.txt` — US | EN
- `understand-instruction-timing__message-type-instructions.txt` — US | EN
- `updated-instruction-mnemonics.txt` — US | EN

## Part V — Non-dumped categories (inventory only)

The remaining instruction categories were inventoried (href + title) but not dumped, per task scope.
See `docs\raw-help\_inventory.txt` (498 entries) for: Motion, Motion Move, Motion Coordinate Systems,
Motion Coupled, Motion Axis, Motion Axis Group, Motion Instruction, PlantPAx, PlantPAx Base, PlantPAx
Device, PlantPAx Motion, Safety, Safety Instruction, Safety Extreme, Metal Form, Drives, Drive Safety,
Equipment Sequence, Equipment Phase, Alarm, Analog Alarm, SFC, Process Control, and attribute-reference
sub-categories. Each entry records the page title and relative path under the v37 help base URL.

## Reproducing / extending

- Re-run the compiler: `python docs\raw-help\_tools\convert.py` (reads `docs\raw-help\`,
  writes `docs\compiled\sections\` + `_summary_rows.csv`).
- Raw dumps are the ground truth; compiled sections are derived. If a dump is re-crawled, re-run the
  compiler to refresh Part III.
