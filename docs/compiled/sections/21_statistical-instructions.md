# Statistical Instructions

The Statistical instructions include these instructions:

## MAVE — Moving Average (MAVE)

- **Category:** Statistical Instructions
- **Languages:** Function Block, Structured Text (NOT available in: Ladder Diagram)
- **Source:** docs\raw-help\statistical-instructions\mave.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, CompactGuardLogix 5370, GuardLogix 5570, CompactGuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| MAVE tag | MOVING_AVERAGE | structure | MAVE structure |
| storage | REAL | array | Holds the moving average samples. This array must be at least as large as NumberOfSamples. |
| weight | REAL | array | (optional)<br>Used for weighted averages. This array must be at least as large as NumberOfSamples. Element [0] is used for the newest sample; element [n] is used for the oldest sample. |

Required/Default values: (not documented on page)

### Description

The MAVE instruction calculates a weighted or non-weighted moving average of the input signal. The NumberOfSamples specifies the length of the moving average span. At every scan of the block when Sample Enable is set, the instruction moves the value of In into the storage array and discards the oldest value. Each Inn has a user-configured Weightn, which is used if UseWeights is set.
| Condition | Action |
|---|---|
| Weighted averaging method<br>UseWeights is set. |  |
| Uniform averaging method<br>UseWeights is cleared. | The instruction will not place an invalid In value (NAN or ± INF) into the storage array. When In is invalid, the instruction sets Out = In and logs an overflow minor fault, if this reporting is enabled. When In becomes valid, the instruction initializes the averaging algorithm and continues executing.<br>You can make runtime changes to the NumberOfSamples parameter. If you increase the number, the instruction incrementally averages new data from the current sample size to the new sample size. If you decrease the number, the instruction recalculates the average from the beginning of the sample array to the new NumberOfSamples value.<br>Initializing the Averaging Algorithm<br>Certain conditions, such as instruction first scan and instruction first run, require the instruction to initialize the moving average algorithm. When this occurs, the instruction considers the sample StorageArray empty and incrementally averages samples from 1 to the NumberOfSamples value. For example: |


### Execution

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

### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `MAVE(MAVE tag, storage, weight)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## MAXC — Maximum Capture (MAXC)

- **Category:** Statistical Instructions
- **Languages:** Function Block, Structured Text (NOT available in: Ladder Diagram)
- **Source:** docs\raw-help\statistical-instructions\maxc.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, CompactGuardLogix 5370, GuardLogix 5570, CompactGuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| MAXC tag | MAXIMUM_CAPTURE | Structure | MAXC structure |

Required/Default values: (not documented on page)

### Description

The MAXC instruction executes this algorithm:
| Condition | Action |
|---|---|
| Reset is set | LastMaximum = Reset value<br>Out = LastMaximum |
| Reset is cleared | If In > LastMaximum then update LastMaximum.<br>Out = LastMaximum. |


### Execution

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

### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Common Attributes  for operand-related faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `MAXC(MAXC tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## MINC — Minimum Capture (MINC)

- **Category:** Statistical Instructions
- **Languages:** Function Block, Structured Text (NOT available in: Ladder Diagram)
- **Source:** docs\raw-help\statistical-instructions\minc.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, CompactGuardLogix 5370, GuardLogix 5570, CompactGuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| MINC tag | MINIMUM_CAPTURE | structure | MINC structure |

Required/Default values: (not documented on page)

### Description

The MINC instruction executes this algorithm:
| Condition | Action |
|---|---|
| Reset is set | LastMinimum = ResetValue<br>Out = ResetValue |
| Reset is cleared | If In < LastMinimum then update LastMinimum.<br>Out = LastMinimum. |


### Execution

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

### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `MINC(MINC tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## MSTD — Moving Standard Deviation (MSTD)

- **Category:** Statistical Instructions
- **Languages:** Function Block, Structured Text (NOT available in: Ladder Diagram)
- **Source:** docs\raw-help\statistical-instructions\mstd.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, CompactGuardLogix 5370, GuardLogix 5570, CompactGuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| block tag | MOVING_STD_DEV | structure | MSTD structure |
| StorageArray | REAL | array | Holds the In samples. This array must be at least as large as NumberOfSamples. |

Required/Default values: (not documented on page)

### Description

The MSTD instruction supports any input queue length. Each scan, if SampleEnable is set, the instruction enters the value of In into a storage array. When the storage array is full, each new value of In causes the oldest entry to be deleted.
The MSTD instructions uses these equations for the outputs:
| Condition | Action |
|---|---|
| Average |  |
| Out | The instruction will not place an invalid In value (NAN or  INF) into the storage array. When In is invalid, the instruction sets Out = In, sets Average = In, and logs an overflow minor fault, if this reporting is enabled. When In becomes valid, the instruction initializes the standard deviation algorithm and continues executing.<br>You can make runtime changes to the NumberOfSamples parameter. If you increase the number, the instruction incrementally processes new data from the current sample size to the new sample size. If you decrease the number, the instruction re-calculates the standard deviation from the beginning of the sample array to the new NumberOfSamples value.<br>Initializing the Standard Deviation Algorithm<br>Certain conditions, such as instruction first scan and instruction first run, require the instruction to initialize the standard deviation algorithm. When this occurs, the instruction considers the StorageArray empty and incrementally processes samples from 1 to the NumberOfSamples value. For example: |


### Execution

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

### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `MSTD(block tag, StorageArray)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

