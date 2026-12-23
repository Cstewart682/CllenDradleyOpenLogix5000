# Advanced Math Instructions

The advanced math instructions include these instructions:

## EXPT — X to the Power of Y (EXPT)

- **Category:** Advanced Math Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\advanced-math-instructions\expt.txt

### Operands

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

### Description

The XPY instruction takes Source A (X) to the power of Source B (Y) and stores the result in the Destination. If Source A (X) is negative, Source B (Y) must be a non-fractional value or a minor fault will occur.

### Execution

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

### Affects Math Status Flags

Yes

### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `EXPT(Source A, Source B, Dest)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## LN — Natural Log (LN)

- **Category:** Advanced Math Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\advanced-math-instructions\ln.txt

### Operands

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

### Description

(not documented on page)

### Execution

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

### Affects Math Status Flags

Yes

### Major/Minor Faults

None specific to this instruction. See Index through arrays for array-indexing faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `LN(Source, Destination)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## LOG — Log Base 10 (LOG)

- **Category:** Advanced Math Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\advanced-math-instructions\log.txt

### Operands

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

### Description

The LOG instruction takes the log base 10 of the Source and stores the result in the Destination. The Source must be greater than zero or a minor fault will occur.

### Execution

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

### Affects Math Status Flags

Yes

### Major/Minor Faults

None specific to this instruction. See Index through arrays for array-indexing faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `LOG(Source, Destination)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

