# Move/Logical Instructions

The Move instructions modify and move bits.

## AND — Bitwise And (AND)

- **Category:** Move/Logical Instructions
- **Languages:** Ladder Diagram, Function Block Diagram, Function Block (NOT available in: Structured Text)
- **Source:** docs\raw-help\move-logical-instructions\bitwise-and--and-.txt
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
| Source A | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | immediate<br>tag | Value to AND with Source B. //Float includes REAL and LREAL data types.<br>Tip: Float inputs are converted to integer which may cause an overflow. |
| Source B | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | immediate<br>tag | Value to AND with Source A.<br>Tip: Float inputs are converted to integer which may cause an overflow. |
| Dest | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | tag | Tag to store result of the instruction.<br>Tip: If the destination type is Float, the resultant value will be converted to Float.<br>TIP: When integer promotion is required for the inputs, the smaller type is converted to the larger type using zero extension. |

**Function Block**
| Operand | Data Type | Format | Description |
|---|---|---|---|
| AND | FBD_LOGICAL | tag | AND structure |

Required/Default values: (not documented on page)

### Description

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

### Execution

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

### Affects Math Status Flags

Yes

### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `AND(Source A, Source B, Dest)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## BAND — Boolean AND (BAND)

- **Category:** Move/Logical Instructions
- **Languages:** Function Block Diagram (NOT available in: Ladder Diagram, Structured Text)
- **Source:** docs\raw-help\move-logical-instructions\boolean-and--band-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

**Function Block Diagram**
FBD Block
| Operand | Data Type | Format | Description |
|---|---|---|---|
| BAND tag | FBD_BOOLEAN_AND | structure | BAND structure |

Required/Default values: (not documented on page)

### Description

(not documented on page)

### Execution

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

### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction.
### L5K / ladder text form

Operand order (L5K-style positional form): `BAND(BAND tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## BNOT — Boolean NOT (BNOT)

- **Category:** Move/Logical Instructions
- **Languages:** Function Block Diagram (NOT available in: Ladder Diagram, Structured Text)
- **Source:** docs\raw-help\move-logical-instructions\boolean-not--bnot-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

**Function Block Diagram**
FBD Block
| Operand | Data Type | Format | Description |
|---|---|---|---|
| BNOT tag | FBD_BOOLEAN_NOT | structure | BNOT structure |

Required/Default values: (not documented on page)

### Description

(not documented on page)

### Execution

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

### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction.
### L5K / ladder text form

Operand order (L5K-style positional form): `BNOT(BNOT tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## BOR — Boolean OR (BOR)

- **Category:** Move/Logical Instructions
- **Languages:** Function Block Diagram (NOT available in: Ladder Diagram, Structured Text)
- **Source:** docs\raw-help\move-logical-instructions\boolean-or--bor-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers. Controller differences are noted where applicable

### Operands

**Function Block Diagram**
FBD Block
| Operand | Data Type | Format | Description |
|---|---|---|---|
| BOR tag | FBD_BOOLEAN_OR | structure | BOR structure |

Required/Default values: (not documented on page)

### Description

(not documented on page)

### Execution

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

### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction.
### L5K / ladder text form

Operand order (L5K-style positional form): `BOR(BOR tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## BTD — Bit Field Distribute (BTD)

- **Category:** Move/Logical Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block, Structured Text)
- **Source:** docs\raw-help\move-logical-instructions\bit-field-distribute--btd-.txt
- **Applies to:** This information applies to the CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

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

### Description

When enabled, the BTD instruction copies a group of bits from the Source to the Destination. The group of bits is identified by the Source bit (lowest bit number of the Source) and the Length (number of bits to copy). The Destination bit identifies the lowest bit number to start with in the Destination. The Source remains unchanged.
If the length of the bit field extends beyond the Destination, the instruction does not save the extra bits. Any extra bits do not wrap to the next word.
A SINT or INT tag is converted to a DINT value by zero-fill.

### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false. | N/A |
| Rung-condition-in is true. | The instruction copies and shifts the Source bits to the Destination. |
| Postscan | N/A |

### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `BTD(Source, Source bit, Destination, Destination bit, Length)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## BTDT — Bit Field Distribute with Target (BTDT)

- **Category:** Move/Logical Instructions
- **Languages:** Ladder Diagram, Function Block, Structured Text
- **Source:** docs\raw-help\move-logical-instructions\bit-field-distribute-with-target--btdt-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers. Controller differences are noted where applicable

### Operands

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

### Description

When true, the BTDT instruction first copies the Target to the Destination, and copies a group of bits from the Source to the Destination. The group of bits is identified by the Source bit (lowest bit number of the group) and the Length (number of bits to copy). The Destination bit identifies the lowest bit number bit to start with in the Destination. The Source and Target remains unchanged.
If the length of the bit field extends beyond the Destination, the instruction does not save the extra bits. Any extra bits do not wrap to the next word.

### Execution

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

### Affects Math Status Flags

Yes

### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
### Example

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

### L5K / ladder text form

Operand order (L5K-style positional form): `BTDT(BTDT tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## BXOR — Boolean Exclusive OR (BXOR)

- **Category:** Move/Logical Instructions
- **Languages:** Function Block Diagram (NOT available in: Ladder Diagram, Structured Text)
- **Source:** docs\raw-help\move-logical-instructions\boolean-exclusive-or--bxor-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

**Function Block Diagram**
FBD Block
| Operand | Data Type | Format | Description |
|---|---|---|---|
| BXOR tag | FBD_BOOLEAN_XOR | Structure | BXOR structure |

Required/Default values: (not documented on page)

### Description

(not documented on page)

### Execution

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

### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction.
### L5K / ladder text form

Operand order (L5K-style positional form): `BXOR(BXOR tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## CLR — Clear (CLR)

- **Category:** Move/Logical Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block, Structured Text)
- **Source:** docs\raw-help\move-logical-instructions\clear--clr-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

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

### Description

(not documented on page)

### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in. |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in.<br>Clear Dest to 0. |
| Postscan | N/A |

### Affects Math Status Flags

Yes

### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `CLR(Dest)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## MOVE — Move (MOVE)

- **Category:** Move/Logical Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block, Structured Text)
- **Source:** docs\raw-help\move-logical-instructions\move--move-.txt

### Operands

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

### Description

(not documented on page)

### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in. |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in.<br>The instruction copies the Source into the Dest.<br>String operands:<br>If Source.LEN > SIZE( Dest.DATA)<br>The string is truncated to what will fit<br>S:V is set. |
| Postscan | N/A |

### Affects Math Status Flags

Yes

### Major/Minor Faults

A minor fault will occur if:
| Fault type | Fault code | — |
|---|---|---|
| Overflow detection feature is enabled and the Source value is outside the range of Dest type. | 4 | 4 |

_(Leftmost column header not documented on page; rows list condition | fault type | fault code.)_

### L5K / ladder text form

Operand order (L5K-style positional form): `MOVE(Source)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## MVM — Masked Move (MVM)

- **Category:** Move/Logical Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block, Structured Text)
- **Source:** docs\raw-help\move-logical-instructions\masked-move--mvm-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers. Controller differences are noted where applicable

### Operands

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

### Description

(not documented on page)

### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | N/A |
| Rung-condition-in is true | The instruction passes the Source through the Mask and copies the result into the Destination. Unmasked bits in the Destination remain unchanged. |
| Postscan | N/A |

### Affects Math Status Flags

No

### Major/Minor Faults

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
### L5K / ladder text form

Operand order (L5K-style positional form): `MVM(Source, Mask, Dest)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## MVMT — Masked Move with Target (MVMT)

- **Category:** Move/Logical Instructions
- **Languages:** Function Block, Structured Text (NOT available in: Ladder Diagram)
- **Source:** docs\raw-help\move-logical-instructions\masked-move-with-target--mvmt-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers. Controller differences are noted where applicable

### Operands

**Structured Text**
| Variable | Type | Format | Description |
|---|---|---|---|
| MVMT tag | FBD_MASKED_MOVE | Structure | MVMT structure<br>See Structured Text Syntax for information on the syntax of expressions within structured text. |

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| MVMT tag | FBD_MASKED_MOVE | Structure | MVMT structure |

Required/Default values: (not documented on page)

### Description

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

### Execution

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

### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `MVMT(MVMT tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## NOT — Bitwise Not (NOT)

- **Category:** Move/Logical Instructions
- **Languages:** Ladder Diagram, Function Block Diagram, Function Block (NOT available in: Structured Text)
- **Source:** docs\raw-help\move-logical-instructions\bitwise-not--not-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers. Controller differences are noted where applicable

### Operands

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

### Description

When enabled, the instruction evaluates the bitwise NOT operation:
  Dest = NOT Source
If the bit in the Source is:
The bit in the Dest is:
0
1
1
0

### Execution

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

### Affects Math Status Flags

Yes

### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `NOT(Source, Dest)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## OR — Bitwise Inclusive Or (OR)

- **Category:** Move/Logical Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\move-logical-instructions\bitwise-inclusive-or--or-.txt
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
| Source A | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | immediate<br>tag | Value to OR with Source B. //Float includes REAL and LREAL data types.<br>Tip: Float inputs are converted to integer which may cause an overflow. |
| Source B | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | immediate<br>tag | Value to OR with Source A.<br>Tip: Float inputs are converted to integer which may cause an overflow. |
| Dest | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | tag | Tag to store result of the instruction.<br>Tip: If the destination type is Float, the resultant value will be converted to Float.<br>TIP: When integer promotion is required for the inputs, the smaller type is converted to the larger type using zero extension. |

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| OR | FBD_LOGICAL | tag | OR structure |

Required/Default values: (not documented on page)

### Description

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

### Execution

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

### Affects Math Status Flags

Yes

### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `OR(Source A, Source B, Dest)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## SWPB — Swap Byte (SWPB)

- **Category:** Move/Logical Instructions
- **Languages:** Ladder Diagram, Structured Text (NOT available in: Function Block)
- **Source:** docs\raw-help\move-logical-instructions\swap-byte--swpb-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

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

### Description

(not documented on page)

### Execution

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

### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `SWPB(Source, Order Mode, Dest, INT, DINT, ABCD =>CDAB, ABCD => BADC, INT, DINT)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## XOR — Bitwise Exclusive Or (XOR)

- **Category:** Move/Logical Instructions
- **Languages:** Ladder Diagram, Function Block Diagram, Function Block (NOT available in: Structured Text)
- **Source:** docs\raw-help\move-logical-instructions\bitwise-exclusive-or--xor-.txt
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
| Source A | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | immediate<br>tag | Value to XOR with Source B. //Float includes REAL and LREAL data types.<br>Tip: Float inputs are converted to integer which may cause an overflow. |
| Source B | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | immediate<br>tag | Value to XOR with Source A.<br>Tip: Float inputs are converted to integer which may cause an overflow. |
| Dest | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | tag | Tag to store result of the instruction.<br>Tip: If the destination type is Float, the resultant value will be converted to Float.<br>TIP: When integer promotion is required for the inputs, the smaller type is converted to the larger type using zero extension. |

**Function Block**
| Operand | Data Type | Format | Description |
|---|---|---|---|
| XOR | FBD_LOGICAL | tag | XOR structure |

Required/Default values: (not documented on page)

### Description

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

### Execution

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

### Affects Math Status Flags

Yes

### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `XOR(Source A, Source B, Dest)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

