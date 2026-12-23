# Select/Limit Instructions

The Select/Limit instructions include these instructions:

## ESEL — Enhanced Select (ESEL)

- **Category:** Select/Limit Instructions
- **Languages:** Function Block, Structured Text (NOT available in: Ladder Diagram)
- **Source:** docs\raw-help\select-limit-instructions\esel.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| ESEL tag | SELECT_ENHANCED | Structure | ESEL structure |

Required/Default values: (not documented on page)

### Description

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

### Execution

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

### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `ESEL(ESEL tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## HLL — High/Low Limit (HLL)

- **Category:** Select/Limit Instructions
- **Languages:** Function Block, Structured Text (NOT available in: Ladder Diagram)
- **Source:** docs\raw-help\select-limit-instructions\hll.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| HLL tag | HL_LIMIT | structure | HLL structure |

Required/Default values: (not documented on page)

### Description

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

No

### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `HLL(HLL tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## MUX — Multiplexer (MUX)

- **Category:** Select/Limit Instructions
- **Languages:** Function Block, Structured Text (NOT available in: Ladder Diagram)
- **Source:** docs\raw-help\select-limit-instructions\mux.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| Block tag | MULTIPLEXER | Structure | MUX structure |

Required/Default values: (not documented on page)

### Description

Based on the Selector value, the MUX instruction sets Out equal to one of eight inputs.

### Execution

**Function Block**
| Condition | Action |
|---|---|
| Prescan | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is false | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is true | EnableIn and EnableOut bits are set to true.<br>The instruction executes. |
| Instruction first run | N/A |
| Instruction first scan | Set internal value of Out to zero. |
| Postscan | EnableIn and EnableOut bits are cleared to false. |

### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `MUX(Block tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## RLIM — Rate Limiter (RLIM)

- **Category:** Select/Limit Instructions
- **Languages:** Function Block, Structured Text (NOT available in: Ladder Diagram)
- **Source:** docs\raw-help\select-limit-instructions\rlim.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| RLIM tag | RATE_LIMITER | structure | RLIM structure |

Required/Default values: (not documented on page)

### Description

The RLIM instruction provides separate increment and decrement rates in per-second units. The ByPass input lets you stop rate limiting and pass the signal directly to the output.
| Condition | Action |
|---|---|
| ByPass is true | Outn = Inn<br>Outn-1 = Inn |
| ByPass is false and<br>DeltaT > 0 |  |


### Execution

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

### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `RLIM(RLIM tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## SEL — Select (SEL)

- **Category:** Select/Limit Instructions
- **Languages:** Function Block (NOT available in: Ladder Diagram, Structured Text)
- **Source:** docs\raw-help\select-limit-instructions\sel.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| SEL tag | SELECT | structure | SEL structure |

Required/Default values: (not documented on page)

### Description

The SEL instruction operates as follows:
| Condition | Action |
|---|---|
| SelectorIn is set | Out = In2 |
| SelectorIn is cleared | Out = In1 |


### Execution

**Function Block**
| Condition/State | Action Taken |
|---|---|
| Prescan | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is false | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is true | EnableIn and EnableOut bits are set to true.<br>The instruction executes. |
| Instruction first run | N/A |
| Instruction first scan | Out n-1 is set to 0. |
| Postscan | N/A |

### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `SEL(SEL tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## SNEG — Selected Negate (SNEG)

- **Category:** Select/Limit Instructions
- **Languages:** Function Block, Structured Text (NOT available in: Ladder Diagram)
- **Source:** docs\raw-help\select-limit-instructions\sneg.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| SNEG tag | SELECTABLE_NEGATE | Structure | SNEG structure |

Required/Default values: (not documented on page)

### Description

The SNEG instruction operates as follows:
| Condition | Action |
|---|---|
| NegateEnable is true | Out = - In |
| NegateEnable is false | Out = In |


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

No

### L5K / ladder text form

Operand order (L5K-style positional form): `SNEG(SNEG tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## SSUM — Selected Summer (SSUM)

- **Category:** Select/Limit Instructions
- **Languages:** Function Block, Structured Text (NOT available in: Ladder Diagram)
- **Source:** docs\raw-help\select-limit-instructions\ssum.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| SSUM tag | SELECTED_SUMMER | Structure | SSUM structure |

Required/Default values: (not documented on page)

### Description

The SSUM instruction operates as follows:
| Condition | Action |
|---|---|
| No In is selected | Out = Bias |
| One or more In are selected | For all n where Selectn is true<br>Out = ∑ (Inn x Gainn) + Bias |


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

No

### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `SSUM(SSUM tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

