# Math Conversion Instructions

The math conversion instructions convert values.

## BCD_TO — Convert to Integer (BCD_TO)

- **Category:** Math Conversion Instructions
- **Languages:** Ladder Diagram, Function Block Diagram, Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\math-conversion-instructions\convert-to-integer--bcd-to-.txt

### Description

The BCD_TO instruction converts a BCD value (Source) to a decimal value and stores the result in the Destination.
This formula is used for calculations when source is 32bits:
Destination =(16#Source8*107)+ (16#Source7*106)+ (16#Source6*105)+( 16#Source5*104)+ (16#Source4*103)+(16#Source3*102)+ (16#Source2*101)+( 16#Source1*100)
For example:
Source = 16#1234_567E
Destination = (1*107)+(2*106)+(3*105)+ (4*104)+(5*103)+(6*102)+(7*101)+ (14*100)=12345684

### Execution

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

### Affects Math Status Flags

Yes

### Major/Minor Faults

Controllers
### L5K / ladder text form

Operand order: (not documented on page)
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## DEG — Degrees (DEG)

- **Category:** Math Conversion Instructions
- **Languages:** Ladder Diagram, Function Block Diagram, Function Block (NOT available in: Structured Text)
- **Source:** docs\raw-help\math-conversion-instructions\degrees--deg-.txt

### Operands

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

### Description

The DEG instruction uses this algorithm:
Source*180/pi = Source*57.29578

### Execution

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

### Affects Math Status Flags

Yes

### Major/Minor Faults

Controllers
### L5K / ladder text form

Operand order (L5K-style positional form): `DEG(Source, Destination)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## RAD — Radian (RAD)

- **Category:** Math Conversion Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\math-conversion-instructions\radian--rad-.txt

### Operands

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

### Description

The RAD instruction uses this algorithm:
Deg2RadConvFactor=pi/180= 0.017453292
Destination = Source * Deg2RadConvFactor

### Execution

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

### Affects Math Status Flags

Yes

### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `RAD(Source, Destination)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## TO_BCD — Convert to BCD (TO_BCD)

- **Category:** Math Conversion Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\math-conversion-instructions\convert-to-bcd--to-bcd-.txt

### Operands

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

### Description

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

### Execution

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

### Affects Math Status Flags

Yes

### Major/Minor Faults

See Common Attributes for operand related faults.
A minor fault will occur if:
| Fault type | Fault code | — |
|---|---|---|
| feature is enabled and overflow detected and Source < 0 | 4 | 4 |
| feature is enabled and overflow detected and Source > 99,999,999 / 9,999, 999,999, 999,999 | 4 | 4 |
| feature is enabled and overflow detected | 4 | 4 |

_(Leftmost column header not documented on page; rows list condition | fault type | fault code.)_

### L5K / ladder text form

Operand order (L5K-style positional form): `TO_BCD(Source, Destination)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## TRUNC — Truncate (TRUNC)

- **Category:** Math Conversion Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\math-conversion-instructions\truncate--trn-.txt

### Operands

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

### Description

Truncating does not round the value; rather, the non-fractional part remains the same, regardless of the value of the fractional part.

### Execution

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

### Affects Math Status Flags

Yes

### Major/Minor Faults

None specific to this instruction. See Index through arrays for array-indexing faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `TRUNC(Source, Destination)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

