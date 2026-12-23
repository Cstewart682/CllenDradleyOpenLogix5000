# Filter Instructions

The Filter instructions include these instructions:

## DERV — Derivative (DERV)

- **Category:** Filter Instructions
- **Languages:** Ladder Diagram, Function Block, Structured Text
- **Source:** docs\raw-help\filter-instructions\derivative--derv-.txt
- **Applies to:** This information applies to the CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| DERV tag | DERIVATIVE | structure | DERV structure |

Required/Default values: (not documented on page)

### Structure members / status bits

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

### Description

The DERV instruction supports a bypass input that lets you stop calculating the derivative and pass the signal directly to the output.
When Bypass is
The instruction uses this equation
Cleared and DeltaT > 0
where DeltaT is in seconds
Set

### Execution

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

### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
### Examples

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

### L5K / ladder text form

Operand order (L5K-style positional form): `DERV(DERV tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## HPF — High Pass Filter (HPF)

- **Category:** Filter Instructions
- **Languages:** Function Block, Structured Text (NOT available in: Ladder Diagram)
- **Source:** docs\raw-help\filter-instructions\high-pass-filter--hpf-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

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

### Description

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

### Execution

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

### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `HPF(HPF tag, EnableIn, In, Initialize, WLead, Order, OversampleDT, RTSTime, RTSTimeStamp, EnableOut, Out, DeltaT, Status, InstructFault, WLeadInv, OrderInv, TimingModeInv, RTSMissed, RTSTimeInv, RTSTimeStampInv, DeltaTInv)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## LDL2 — Second-Order Lead Lag (LDL2)

- **Category:** Filter Instructions
- **Languages:** Function Block, Structured Text (NOT available in: Ladder Diagram)
- **Source:** docs\raw-help\filter-instructions\second-order-lead-lag--ldl2-.txt
- **Applies to:** This information applies to the CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| LDL2 tag | LEAD_LAG_SEC_ORDER | Structure | LDL2 structure |

Required/Default values: (not documented on page)

### Description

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

### Execution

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

### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `LDL2(LDL2 tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## LPF — Low Pass Filter (LPF)

- **Category:** Filter Instructions
- **Languages:** Function Block, Structured Text (NOT available in: Ladder Diagram)
- **Source:** docs\raw-help\filter-instructions\low-pass-filter--lpf-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| LPF tag | FILTER_LOW_PASS | Structure | LPF structure |

Required/Default values: (not documented on page)

### Description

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

### Execution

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

### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `LPF(LPF tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## NTCH — Notch Filter (NTCH)

- **Category:** Filter Instructions
- **Languages:** Function Block, Structured Text (NOT available in: Ladder Diagram)
- **Source:** docs\raw-help\filter-instructions\notch-filter--ntch-.txt
- **Applies to:** This information applies to the CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| NTCH tag | FILTER_NOTCH | Structure | NTCH structure |

Required/Default values: (not documented on page)

### Description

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

### Execution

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

### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `NTCH(NTCH tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

