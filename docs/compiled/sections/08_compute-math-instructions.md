# Compute/Math Instructions

The compute/math instructions evaluate arithmetic operations using an expression or a specific arithmetic instruction.

## ABS — Absolute Value (ABS)

- **Category:** Compute/Math Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\compute-math-instructions\absolute-value--abs-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers. Controller differences are noted where applicable

### Operands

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

### Description

(not documented on page)

### Execution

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

### Affects Math Status Flags

Yes

### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `ABS(Source, Dest)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## ADD — Add (ADD)

- **Category:** Compute/Math Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\compute-math-instructions\add--add-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers. Controller differences are noted where applicable

### Operands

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

### Description

(not documented on page)

### Execution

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

### Affects Math Status Flags

Yes

### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `ADD(SourceA, SourceB, Dest)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## CPT — Compute (CPT)

- **Category:** Compute/Math Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block, Structured Text)
- **Source:** docs\raw-help\compute-math-instructions\compute--cpt-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers. Controller differences are noted where applicable

### Operands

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

### Description

(not documented on page)

### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in. |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in.<br>The instruction evaluates the expression and places the result in the Dest. |
| Postscan | N/A |

### Affects Math Status Flags

Yes

### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `CPT(Dest, Expression)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## DIV — Divide (DIV)

- **Category:** Compute/Math Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\compute-math-instructions\divide--div-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers. Controller differences are noted where applicable

### Operands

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

### Description

(not documented on page)

### Execution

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

### Affects Math Status Flags

Yes

### Major/Minor Faults

A minor fault will occur if:
| Fault Type | Fault Code | — |
|---|---|---|

Source_B = 0
4
4
See Index Through Arrays for array-indexing faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `DIV(SourceA, SourceB, Dest)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## MOD — Modulo (MOD)

- **Category:** Compute/Math Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\compute-math-instructions\modulo--mod-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers. Controller differences are noted where applicable

### Operands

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

### Description

(not documented on page)

### Execution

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

### Affects Math Status Flags

Yes

### Major/Minor Faults

A minor fault will occur if:
| Fault Type | Fault Code | — |
|---|---|---|

Source B = 0
4
4
See Index Through Arrays for array-indexing faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `MOD(Source A, Source B, Dest)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## MUL — Multiply (MUL)

- **Category:** Compute/Math Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\compute-math-instructions\multiply--mul-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers. Controller differences are noted where applicable

### Operands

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

### Description

(not documented on page)

### Execution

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

### Affects Math Status Flags

Yes

### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `MUL(Source A, Source B, Dest)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## NEG — Negate (NEG)

- **Category:** Compute/Math Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\compute-math-instructions\negate--neg-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers. Controller differences are noted where applicable

### Operands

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

### Description

(not documented on page)

### Execution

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

### Affects Math Status Flags

Yes

### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `NEG(Source, Dest)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## SQRT — Square Root (SQRT)

- **Category:** Compute/Math Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\compute-math-instructions\square-root--sqrt-.txt

### Operands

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

### Description

If the Dest is not an LREAL/REAL, the instruction handles the fractional portion of the result as follows:
If the Source is:
(For CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers)
The fractional portion of the result:

### Execution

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

### Affects Math Status Flags

Yes

### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `SQRT(Source, Dest)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## SUB — Subtract (SUB)

- **Category:** Compute/Math Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\compute-math-instructions\subtract--sub-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers. Controller differences are noted where applicable

### Operands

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

### Description

(not documented on page)

### Execution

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

### Affects Math Status Flags

Yes

### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `SUB(Source A, Source B, Dest)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### Related / reference pages (compact index)

### FUNCTIONS — FBD Functions

- FBD Functions are implemented in accordance with IEC 61131-3 Edition 3.
- Full page text: `docs\raw-help\compute-math-instructions\fbd-functions.txt`

### OVERLOADING — Function Overloading

- Function overloading defines two or more functions with the same name but different signature, such as argument or return type.
- Full page text: `docs\raw-help\compute-math-instructions\function-overloading.txt`

