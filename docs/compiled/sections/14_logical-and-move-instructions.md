# Logical and Move Instructions

These instructions are used to perform logical operations on and move output data.

## DFF — D Flip-Flop (DFF)

- **Category:** Logical and Move Instructions
- **Languages:** Function Block, Structured Text (NOT available in: Ladder Diagram)
- **Source:** docs\raw-help\logical-and-move-instructions\d-flip-flop--dff-.txt
- **Applies to:** This information applies to the CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| DFF tag | FLIP_FLOP_D | structure | DFF structure |

Required/Default values: (not documented on page)

### Description

When Clear is set, the instructions clears Q and sets QNot. Otherwise, if Clock is set and Clockn-1 is cleared, the instruction sets Q=D and sets QNot = NOT (D).
The instruction sets Clockn-1 = Clock state every scan.

### Execution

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

### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `DFF(DFF tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## JKFF — JK Flip-Flop (JKFF)

- **Category:** Logical and Move Instructions
- **Languages:** Function Block, Structured Text (NOT available in: Ladder Diagram)
- **Source:** docs\raw-help\logical-and-move-instructions\jk-flip-flop--jkff-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| JKFF tag | FLIP_FLOP_JK | Structure | JKFF structure |

Required/Default values: (not documented on page)

### Description

When Clear is set, the instructions clears Q and sets QNot. Otherwise, if Clock is set and Clockn-1 is cleared, the instruction toggles Q and QNot.
The instruction sets Clockn-1 = Clock state every scan.

### Execution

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

### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `JKFF(JKFF tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## RESD — Reset Dominant (RESD)

- **Category:** Logical and Move Instructions
- **Languages:** Ladder Diagram, Function Block, Structured Text
- **Source:** docs\raw-help\logical-and-move-instructions\reset-dominant--resd-.txt
- **Applies to:** Controllers: Compact GuardLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, Compact GuardLogix 5480, and ControlLogix 5580 controllers

### Operands

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| RESD tag | DOMINANT_RESET | structure | RESD structure |

Required/Default values: (not documented on page)

### Structure members / status bits

**DOMINANT_RESET Structure**
| Input Parameter | Data Type | Description | — | — |
|---|---|---|---|---|
| EnableIn | BOOL | Enable input. If cleared, the instruction does not execute and outputs are not updated.<br>Default is set. |  |  |
| Set | BOOL | Set input to the instruction.<br>Default is cleared. |  |  |
| Reset | BOOL | Reset input to the instruction.<br>Default is cleared.<br>Output Parameter | Data Type | Description |
| EnableOut | BOOL | Indicates if instruction is enabled. |  |  |
| Out | BOOL | The output of the instruction. |  |  |
| OutNot | BOOL | The inverted output of the instruction.<br>Structured text<br>See Structured Text Syntax for more information on the syntax of expressions within structured text. |  |  |

### Description

The Reset Dominant instruction uses the Set and Reset input parameters to control latched output parameters Out and OutNot. The Reset input has precedence over the Set input.
Out will be latched true whenever the Set input parameter is set true. Setting the Reset parameter to true will override the current state of Out, setting Out to false.
When Reset returns to false, Out will be latched to the current state of the Set input parameter. OutNot will be set to the opposite state of Out.

### Execution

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

### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Common Attributes for fault related attributes.
### Example

When Set is true and Reset is false, Out is set true. When Reset is true, Out is cleared. The Reset input has precedence over the Set input. The RESD instruction sets OutNot to the opposite state of Out.
Function Block
Structured Text
RESD_01.Set := set_input;
RESD_01.Reset := reset_input;
RESD(RESD_01);
out_output := RESD_01.Out;
outNot_output := RESD_01.OutNot;

### L5K / ladder text form

Operand order (L5K-style positional form): `RESD(RESD tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## SETD — Set Dominant (SETD)

- **Category:** Logical and Move Instructions
- **Languages:** Function Block, Structured Text (NOT available in: Ladder Diagram)
- **Source:** docs\raw-help\logical-and-move-instructions\set-dominant--setd-.txt

### Operands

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

### Description

The Set Dominant instruction uses the Set and Reset input parameters to control latched output parameters Out and OutNot. The Set input has precedence over the Reset input.
Out will be latched true whenever the Set input parameter is set true. Setting the Reset parameter to true will set Out to false only if the Set input is false. OutNot will be set to the opposite state of Out.

### Execution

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

### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
### L5K / ladder text form

Operand order: (not documented on page)
(L5K text form is not documented on the help page; operand order taken from the operand table.)

