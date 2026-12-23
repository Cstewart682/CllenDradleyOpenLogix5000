# Trigonometric Instructions

The trigonometric instructions evaluate arithmetic operations using trigonometric operations.

## ACOS — Arc Cosine (ACOS)

- **Category:** Trigonometric Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\trigonometric-instructions\arc-cosine--acos-.txt

### Operands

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

### Description

The ACOS instruction takes the arc cosine of the Source value and stores the result in the Destination (in radians). The ACOS operator/function computes the arc cosine of the Source and returns the floating point result. The Source must be greater than or equal to -1 and less than or equal to 1. The resulting value in the Destination is greater than or equal to 0 or less than or equal to pi (where pi = 3.141593). If Source is smaller than -1 or greater than 1 then Destination is set to NAN.

### Execution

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

### Affects Math Status Flags

Yes

### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `ACOS(Source, Destination)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## ASIN — Arc Sine (ASIN)

- **Category:** Trigonometric Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\trigonometric-instructions\arc-sine--asin-.txt

### Operands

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

### Description

(not documented on page)

### Execution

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

### Affects Math Status Flags

Yes

### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `ASIN(Source, Destination)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## ATAN — Arc Tangent (ATAN)

- **Category:** Trigonometric Instructions
- **Languages:** Ladder Diagram, Function Block Diagram, Ladder Diagram, Function Block Diagram, Function Block (NOT available in: Structured Text)
- **Source:** docs\raw-help\trigonometric-instructions\arc-tangent--atan-.txt

### Description

(not documented on page)

### Execution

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

### Affects Math Status Flags

Yes

### Major/Minor Faults

None specific to this instruction. See Index through arrays for array-indexing faults.
### L5K / ladder text form

Operand order: (not documented on page)
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## ATAN2 — Two-Argument Arctangent (ATAN2)

- **Category:** Trigonometric Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\trigonometric-instructions\two-argument-arctangent--atan2-.txt
- **Applies to:** This information applies to the Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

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

### Description

(not documented on page)

### Execution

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

### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `ATAN2(Source Y, Source X, Dest)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## COS — Cosine (COS)

- **Category:** Trigonometric Instructions
- **Languages:** Ladder Diagram, Function Block Diagram, Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\trigonometric-instructions\cosine--cos-.txt

### Description

(not documented on page)

### Execution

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

### Affects Math Status Flags

Yes

### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
### L5K / ladder text form

Operand order: (not documented on page)
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## SIN — Sine (SIN)

- **Category:** Trigonometric Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\trigonometric-instructions\sine--sin-.txt

### Operands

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

### Description

The SIN instruction takes the sine of the Source value (in radians) and stores the result in the Destination.
The SIN operator or function computes the sine of Source and returns the floating point result. The resulting value is always greater than or equal to -1 and less than or equal to 1.

### Execution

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

### Affects Math Status Flags

Yes

### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `SIN(Source, Destination)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## TAN — Tangent (TAN)

- **Category:** Trigonometric Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\trigonometric-instructions\tangent--tan-.txt

### Operands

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

### Description

(not documented on page)

### Execution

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

### Affects Math Status Flags

Yes

### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `TAN(Source, Destination)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

