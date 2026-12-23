# Compare Instructions

The compare instructions let you compare values by using an expression or a specific compare instruction.

## CMP — Compare (CMP)

- **Category:** Compare Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block, Structured Text)
- **Source:** docs\raw-help\compare-instructions\compare--cmp-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers. Controller differences are noted where applicable

### Operands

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

### Description

(not documented on page)

### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A. |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in<br>if expression evaluates to false<br>Rung-condition-out is cleared to false |
| Postscan | N/A |

### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `CMP(Expression)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## EQ — Equal To (EQ)

- **Category:** Compare Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\compare-instructions\equal-to--eq-.txt

### Operands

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

### Description

(not documented on page)

### Execution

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

### Affects Math Status Flags

No

### Major/Minor Faults

See EQ String Compare Flow Chart for faults.
See Index Through Arrays for array-indexing faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `EQ(Source A)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## GE — Greater Than or Equal To (GE)

- **Category:** Compare Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\compare-instructions\greater-than-or-equal-to--ge-.txt

### Operands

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

### Description

(not documented on page)

### Execution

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

### Affects Math Status Flags

No

### Major/Minor Faults

See GE String Compare Flow Chart below for faults.
See Index Through Arrays for array-indexing faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `GE(Source A)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## GT — Greater Than (GT)

- **Category:** Compare Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\compare-instructions\greater-than--gt-.txt

### Operands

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

### Description

(not documented on page)

### Execution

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

### Affects Math Status Flags

No

### Major/Minor Faults

See GT String Compare Flow Chart for faults.
See Index Through Arrays for array-indexing faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `GT(Source A)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## IsINF — Is Infinity (IsINF)

- **Category:** Compare Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block Diagram, Structured Text)
- **Source:** docs\raw-help\compare-instructions\is-infinity--isinf-.txt

### Operands

**Ladder Diagram**
| Operand | CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers<br>Data Type | Format | Description |
|---|---|---|---|
| Source | REAL<br>LREAL | tag | Value to test against Infinity. |

Required/Default values: (not documented on page)

### Description

(not documented on page)

### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in |
| Rung-condition-in is true | If Source is +INF or -INF.<br>Set Rung-condition-out to true<br>else<br>Clear Rung-condition-out to false. |
| Postscan | N/A |

### Affects Math Status Flags

No

### Major/Minor Faults

This instruction does not generate any major/minor faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `IsINF(Source)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## IsNAN — Is Not a Number (IsNAN)

- **Category:** Compare Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block Diagram, Structured Text)
- **Source:** docs\raw-help\compare-instructions\is-not-a-number--isnan-.txt

### Operands

**Ladder Diagram**
| Operand | CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers<br>Data Type | Format | Description |
|---|---|---|---|
| Source | REAL<br>LREAL | tag | Value to test against Infinity |

Required/Default values: (not documented on page)

### Description

(not documented on page)

### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in |
| Rung-condition-in is true | If Source is NAN.<br>Set Rung-condition-out to true<br>else<br>Clear Rung-condition-out to false. |
| Postscan | N/A |

### Affects Math Status Flags

No

### Major/Minor Faults

This instruction does not generate any major/minor faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `IsNAN(Source)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## LE — Less Than or Equal To (LE)

- **Category:** Compare Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\compare-instructions\less-than-or-equal-to--le-.txt

### Operands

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

### Description

(not documented on page)

### Execution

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

### Affects Math Status Flags

No

### Major/Minor Faults

See LE String Compare Flow Chart for faults.
See Index Through Arrays for array-indexing faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `LE(Source A)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## LIMIT — Limit (LIMIT)

- **Category:** Compare Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\compare-instructions\limit--limit-.txt

### Operands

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

### Description

(not documented on page)

### Execution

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
### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `LIMIT(Low Limit, Test, High Limit)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## LT — Less Than (LT)

- **Category:** Compare Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\compare-instructions\less-than--lt-.txt

### Operands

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

### Description

(not documented on page)

### Execution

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

### Affects Math Status Flags

No

### Major/Minor Faults

See LES String Compare Flow Chart below for faults.
See Index Through Arrays for array-indexing faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `LT(Source A)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## MEQ — Mask Equal To (MEQ)

- **Category:** Compare Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\compare-instructions\mask-equal-to--meq-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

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

### Description

(not documented on page)

### Execution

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
### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `MEQ(Source, Mask, Compare)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## NE — Not Equal To (NE)

- **Category:** Compare Instructions
- **Languages:** Ladder Diagram, Function Block Diagram (NOT available in: Structured Text)
- **Source:** docs\raw-help\compare-instructions\not-equal-to--ne-.txt

### Operands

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

### Description

(not documented on page)

### Execution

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

### Affects Math Status Flags

No

### Major/Minor Faults

See NE String Compare Flow Chart for faults.
See Index Through Arrays for array-indexing faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `NE(Source A)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### Related / reference pages (compact index)

### TRUE — GT Flow Chart (True)

- (no summary)
- Full page text: `docs\raw-help\compare-instructions\gt-flow-chart--true-.txt`

### OPERATORS — Valid operators

- This table lists the valid operators.
- Full page text: `docs\raw-help\compare-instructions\valid-operators.txt`

### FILL — What is zero fill?

- There are two ways a smaller integer type can be converted to a larger one:
- Full page text: `docs\raw-help\compare-instructions\what-is-zero-fill-.txt`

