# Timer and Counter Instructions

Timers and counters control operations based on time or the number of events.

## CTD — Count Down (CTD)

- **Category:** Timer and Counter Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block, Structured Text)
- **Source:** docs\raw-help\timer-and-counter-instructions\count-down--ctd-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structure operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
**Ladder Diagram**
| Operand | Data Type | Format | Description |
|---|---|---|---|
| Counter | COUNTER | tag | Counter structure |
| Preset | DINT | immediate | Value of Counter.PRE. |
| Accum | DINT | immediate | Value of Counter.ACC.<br>Preset and Accum (corresponding to .PRE and .ACC in the counter tag) are pseudo-operands. For details, see Pseudo-operand initialization. |

Required/Default values: (not documented on page)

> Preset and Accum (corresponding to .PRE and .ACC in the counter tag) are pseudo-operands. For details, see Pseudo-operand initialization.

### Description

The CTD instruction is typically used with a CTU instruction that references the same counter structure.
When rung-condition-in is set to true and .CD is false, .ACC will be decremented by one. When rung-condition-in is false, .CD will be cleared to false.

### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | The .CD bit is set to true to prevent invalid decrements during the first program scan. |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in<br>See CTD Flow Chart (False) |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in<br>See CTD Flow Chart (True) |
| Postscan | N/A |

CTD Flow Chart (False)
CTD Flow Chart (True)
### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Index through arrays for array-indexing faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `CTD(Counter, Preset, Accum)`
Pseudo-operands: see the note under Operands (PRE/ACC-style pseudo-operands map to structure members).
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## CTU — Count Up (CTU)

- **Category:** Timer and Counter Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block, Structured Text)
- **Source:** docs\raw-help\timer-and-counter-instructions\count-up--ctu-.txt
- **Applies to:** This information applies to the CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structure operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
**Ladder Diagram**
| Operand | Data Type | Format | Description |
|---|---|---|---|
| Counter | COUNTER | tag | Counter structure |
| Preset | DINT | immediate | Value of Counter.PRE. |
| Accum | DINT | immediate | Value of Counter.ACC.<br>Length (corresponding to .LEN in the control tag) is a pseudo-operand. For details, see Pseudo-operand initialization. |

Required/Default values: (not documented on page)

> Length (corresponding to .LEN in the control tag) is a pseudo-operand. For details, see Pseudo-operand initialization.

### Description

When rung-condition-in is set to true and .CU is false, ACC will be incremented by one. When rung-condition-in is false, .CU will be cleared to false.

### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | The .CU bit is set to true to prevent invalid increments during the first program scan. |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in<br>See CTU Flow Chart (False) |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in<br>See CTU Flow Chart (True) |
| Postscan | N/A |

CTU Flow Chart (False)
CTU Flow Chart (True)
### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Index through arrays for array-indexing faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `CTU(Counter, Preset, Accum)`
Pseudo-operands: see the note under Operands (PRE/ACC-style pseudo-operands map to structure members).
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## CTUD — Count Up/Down (CTUD)

- **Category:** Timer and Counter Instructions
- **Languages:** Function Block, Structured Text (NOT available in: Ladder Diagram)
- **Source:** docs\raw-help\timer-and-counter-instructions\count-up-down--ctud-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

**Structured Text**
| Variable | Type | Format | Description |
|---|---|---|---|
| CTUD tag | FBD_COUNTER | Structure | CTUD structure<br>See Structured Text Syntax for more information on the syntax of expressions within structured text. |

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| CTUD tag | FBD_COUNTER | Structure | CTUD structure |

Required/Default values: (not documented on page)

### Description

When true and CUEnable is true, the CTUD instructions increments the counter by one. When true and CDEnable is true, the CTUD instruction decrements the counter by one.
Both the CUEnable and CDEnable input parameters can be toggled during the same scan. The instruction executes the count up prior to the count down.
Count Up
Count Down
When disabled, the CTUD instruction retains its accumulated value. Set the Reset input parameter to reset the instruction.

### Execution

**Function Block**
| Condition/State | Action Taken |
|---|---|
| Prescan | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is false | EnableIn and EnableOut bits are cleared to false. Initialize data to require a "zero to one" transition of CuEnable or CdEnable to effect ACC. |
| Tag.EnableIn is true | EnableIn and EnableOut bits are set to true.<br>The instruction executes. |
| Instruction first run | Initialize data to require a "zero to one" transition of CuEnable or CdEnable to effect ACC. |
| Instruction first scan | Initialize data to require a "zero to one" transition of CuEnable or CdEnable to effect ACC. |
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

Operand order (L5K-style positional form): `CTUD(CTUD tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## RES — Reset (RES)

- **Category:** Timer and Counter Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block, Structured Text)
- **Source:** docs\raw-help\timer-and-counter-instructions\reset--res-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structure operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
**Ladder Diagram**
| Operand | Data Type | Format | Description |
|---|---|---|---|
| Structure | TIMER<br>CONTROL<br>COUNTER | Tag | Structure to reset |

Required/Default values: (not documented on page)

### Description

When true, the RES instruction clears these elements:
When using a RES instruction for a:
The instruction clears:
TIMER
.ACC value to 0
control status bits to false
COUNTER
.ACC value to 0
control status bits to false
CONTROL
.POS value to 0
control status bits to false

### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in. |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in.<br>Reset the specified structure. |
| Postscan | N/A |

### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Index through arrays for array-indexing faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `RES(Structure)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## RTO — Retentive Timer On (RTO)

- **Category:** Timer and Counter Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block, Structured Text)
- **Source:** docs\raw-help\timer-and-counter-instructions\retentive-timer-on--rto-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structure operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
**Ladder Diagram**
| Operand | Data Type | Format | Description |
|---|---|---|---|
| Timer | TIMER | tag | Timer structure |
| Preset | DINT | immediate | Value of Timer.PRE. |
| Accum | DINT | immediate | Value of Timer.ACC.<br>Preset and Accum (corresponding to .PRE and .ACC in the timer tag) are pseudo-operands. For details, see Pseudo-operand initialization. |

Required/Default values: (not documented on page)

> Preset and Accum (corresponding to .PRE and .ACC in the timer tag) are pseudo-operands. For details, see Pseudo-operand initialization.

### Description

The RTO instruction accumulates time until:
The timer is disabled.
The timer completes.
The time base is always 1 millisecond. For example, for a 2 second timer, enter 2000 for the .PRE value.
The timer will set the .DN bit to true when the timer completes.
When enabled, timing can be paused by setting the .DN bit to true and resumed by clearing the .DN bit to false.
How a Timer Runs
A timer runs by subtracting the time of its last scan from the current time:
ACC = ACC + (current_time - last_time_scanned)
After it updates the ACC, the timer sets last_time_scanned = current_time. This gets the timer ready for the next scan.

### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | The .EN bit is cleared to false.<br>The .TT bit is cleared to false. |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in<br>The .EN bit is cleared to false.<br>The .TT bit is cleared to false. |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in<br>See RTO Flow Chart (True). |
| Postscan | N/A |

RTO Flow Chart (True)
### Affects Math Status Flags

No

### Major/Minor Faults

A major fault will occur if:
| Fault type | Fault code | — |
|---|---|---|
| .PRE < 0 | 4 | 34 |

_(Leftmost column header not documented on page; rows list condition | fault type | fault code.)_

.ACC < 0
4
34
See Index through arrays for array-indexing faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `RTO(Timer, Preset, Accum)`
Pseudo-operands: see the note under Operands (PRE/ACC-style pseudo-operands map to structure members).
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## RTOR — Retentive Timer On with Reset (RTOR)

- **Category:** Timer and Counter Instructions
- **Languages:** Function Block, Structured Text (NOT available in: Ladder Diagram)
- **Source:** docs\raw-help\timer-and-counter-instructions\retentive-timer-on-with-reset--rtor-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

**Structured Text**
| Variable | Type | Format | Description |
|---|---|---|---|
| RTOR tag | FBD_TIMER | Structure | RTOR structure<br>See Structured Text Syntax for more information on the syntax of expressions within structured text. |

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| RTOR tag | FBD_TIMER | Structure | RTOR structure |

Required/Default values: (not documented on page)

### Description

The RTOR instruction accumulates time until it is false. When the RTOR instruction is false, it retains its ACC value. You must clear the .ACC value using the Reset input.
The time base is always 1 msec. For example, for a 2-second timer, enter 2000 for the PRE value.
Set the Reset input parameter to reset the instruction. If TimerEnable is set when Reset is set, the RTOR instruction begins timing again when Reset is cleared.
How a Timer Runs
A timer runs by subtracting the time of its last scan from the current time:
ACC = ACC + (current_time - last_time_scanned)
After it updates the ACC, the timer sets last_time_scanned= current_time. This gets the timer ready for the next scan.
IMPORTANT: Be sure to scan the timer at least every 69 minutes while it runs. Otherwise, the ACC value won’t be correct.
The last_time_scanned value has a range of up to 69 minutes. The timer’s calculation rolls over if you don’t scan the timer within 69 minutes. The ACC value won’t be correct if this happens.
While a timer runs, scan it within 69 minutes if you put it in a:
Subroutine
Section of code that is between JMP and LBL instructions
Sequential function chart (SFC)
Event or periodic task
State routine of a phase

### Execution

**Function Block**
| Condition/State | Action Taken |
|---|---|
| Prescan | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is false | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is true | EnableIn and EnableOut bits are set to true.<br>The instruction executes.<br>When the Reset input parameter is set, the instruction clears EN, TT and DN and sets ACC = 0. |
| Instruction first run | EN, TT and DN are cleared to false.<br>The instruction executes. |
| Instruction first scan | N/A |
| Postscan | EnableIn and EnableOut are cleared to false. |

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

Operand order (L5K-style positional form): `RTOR(RTOR tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## TOF — Timer Off Delay (TOF)

- **Category:** Timer and Counter Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block, Structured Text)
- **Source:** docs\raw-help\timer-and-counter-instructions\timer-off-delay--tof-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structure operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
**Ladder Diagram**
| Operand | Data Type | Format | Description |
|---|---|---|---|
| Timer | TIMER | tag | Timer structure |
| Preset | DINT | immediate | Value of Timer.PRE. |
| Accum | DINT | immediate | Value of Timer.ACC.<br>Preset and Accum (corresponding to .PRE and .ACC in the timer tag) are pseudo-operands. For details, see Pseudo-operand initialization. |

Required/Default values: (not documented on page)

> Preset and Accum (corresponding to .PRE and .ACC in the timer tag) are pseudo-operands. For details, see Pseudo-operand initialization.

### Description

The TOF instruction accumulates time until:
The timer is disabled
The timer completes
The time base is always 1 millisecond. For example, for a 2 second timer, enter 2000 for the .PRE value.
The timer will clear the .DN bit to false when the timer completes.
When enabled, timing can be paused by clearing the .DN bit to false and resumed by setting the .DN bit to true.
How a Timer Runs
A timer runs by subtracting the time of its last scan from the current time:
ACC = ACC + (current_time - last_time_scanned)
After it updates the ACC, the timer sets last_time_scanned = current_time. This gets the timer ready for the next scan.

### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | The .EN bit is cleared to false.<br>The .TT bit is cleared to false.<br>The .DN bit is cleared to false.<br>The .ACC value is set to equal the .PRE value. |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in<br>See TOF Flow Chart (False). |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in<br>The .EN bit is set to true.<br>The .TT bit is cleared to false.<br>The .DN bit is set to true.<br>The .ACC value is cleared to zero. |
| Postscan | The .EN bit is cleared to false.<br>The .TT bit is cleared to false.<br>The .DN bit is cleared to false.<br>The .ACC value is set to equal the .PRE value. |

TOF Flow Chart (False)
### Affects Math Status Flags

No

### Major/Minor Faults

A major fault will occur if:
| Fault type | Fault code | — |
|---|---|---|
| .PRE < 0 | 4 | 34 |

_(Leftmost column header not documented on page; rows list condition | fault type | fault code.)_

.ACC < 0
4
34
See Index through arrays for array-indexing faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `TOF(Timer, Preset, Accum)`
Pseudo-operands: see the note under Operands (PRE/ACC-style pseudo-operands map to structure members).
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## TOFR — Timer Off Delay with Reset (TOFR)

- **Category:** Timer and Counter Instructions
- **Languages:** Function Block, Structured Text (NOT available in: Ladder Diagram)
- **Source:** docs\raw-help\timer-and-counter-instructions\timer-off-delay-with-reset--tofr-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

**Structured Text**
| Variable | Type | Format | Description |
|---|---|---|---|
| TOFR tag | FBD_TIMER | Structure | TOFR structure<br>See Structured Text Syntax for more information on the syntax of expressions within structured text. |

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| TOFR tag | FBD_TIMER | Structure | TOFR structure |

Required/Default values: (not documented on page)

### Description

When true, the TOFR instruction accumulates time until the:
TOFR instruction is disabled
ACC is greater than or equal to PRE
The time base is always 1 msec. For example, for a 2-second timer, enter 2000 for the PRE value.
Set the Reset input parameter to reset the instruction. If TimerEnable is false when Reset is true, the TOFR instruction does not begin timing again when Reset is false.
How a Timer Runs
A timer runs by subtracting the time of its last scan from the current time:
ACC = ACC + (current_time - last_time_scanned)
After it updates the ACC, the timer sets last_time_scanned= current_time. This gets the timer ready for the next scan.
IMPORTANT: Be sure to scan the timer at least every 69 minutes while it runs. Otherwise, the ACC value won’t be correct.
The last_time_scanned value has a range of up to 69 minutes. The timer’s calculation rolls over if you don’t scan the timer within 69 minutes. The ACC value won’t be correct if this happens.
While a timer runs, scan it within 69 minutes if you put it in a:
Subroutine
Section of code that is between JMP and LBL instructions
Sequential function chart (SFC)
Event or periodic task
State routine of a phase

### Execution

**Function Block**
| Condition/State | Action Taken |
|---|---|
| Prescan | EnableIn and EnableOut bits are cleared to false. |

Tag. EnableIn is false
EnableIn and EnableOut bits are cleared to false.
Tag. EnableIn is true
EnableIn and EnableOut bits are set to true.
The main algorithm of the instruction will be executed and outputs will be updated.
Instruction first run
N/A
Instruction first scan
EN, TT and DN are cleared ACC value is not modified.
Postscan
EnableIn and EnableOut bits are cleared to false.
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

Operand order (L5K-style positional form): `TOFR(TOFR tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## TON — Timer On Delay (TON)

- **Category:** Timer and Counter Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block, Structured Text)
- **Source:** docs\raw-help\timer-and-counter-instructions\timer-on-delay--ton-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structure operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
**Ladder Diagram**
| Operand | Data Type | Format | Description |
|---|---|---|---|
| Timer | TIMER | tag | Timer structure |
| Preset | DINT | immediate | Value of Timer.PRE. |
| Accum | DINT | immediate | Value of Timer.ACC.<br>Preset and Accum (corresponding to .PRE and .ACC in the timer tag) are pseudo-operands. For details, see Pseudo-operand initialization. |

Required/Default values: (not documented on page)

> Preset and Accum (corresponding to .PRE and .ACC in the timer tag) are pseudo-operands. For details, see Pseudo-operand initialization.

### Description

The TON instruction accumulates time from the time it is enabled until:
The timer is disabled
The timer completes
The time base is always 1 millisecond. For example, for a 2 second timer, enter 2000 for the .PRE value.
The timer will set the .DN bit to true when the timer completes.
When enabled, timing can be paused by setting the .DN bit to true and resumed by clearing the .DN bit to false.
How a Timer Runs
A timer runs by subtracting the time of its last scan from the current time:
ACC = ACC + (current_time - last_time_scanned)
After it updates the ACC, the timer sets last_time_scanned = current_time. This gets the timer ready for the next scan.

### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | The .EN bit is cleared to false.<br>The .TT bit is cleared to false.<br>The .DN bit is cleared to false.<br>The .ACC value is cleared to zero. |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in<br>The .EN bit is cleared to false.<br>The .TT bit is cleared to false.<br>The .DN bit is cleared to false.<br>The .ACC value is cleared to zero. |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in<br>See TON Flow Chart (True) |
| Postscan | The .EN bit is cleared to false.<br>The .TT bit is cleared to false.<br>The .DN bit is cleared to false.<br>The .ACC value is cleared to zero. |

TON Flow Chart (True)
### Affects Math Status Flags

No

### Major/Minor Faults

A major fault will occur if:
| Fault type | Fault code | — |
|---|---|---|
| .PRE < 0 | 4 | 34 |

_(Leftmost column header not documented on page; rows list condition | fault type | fault code.)_

.ACC < 0
4
34
See Index through arrays for array-indexing faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `TON(Timer, Preset, Accum)`
Pseudo-operands: see the note under Operands (PRE/ACC-style pseudo-operands map to structure members).
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## TONR — Timer On Delay with Reset (TONR)

- **Category:** Timer and Counter Instructions
- **Languages:** Function Block, Structured Text (NOT available in: Ladder Diagram)
- **Source:** docs\raw-help\timer-and-counter-instructions\timer-on-delay-with-reset--tonr-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

**Structured Text**
| Operand | Type | Format | Description |
|---|---|---|---|
| TONR tag | FBD_TIMER | Structure | TONR structure<br>See Structured Text Syntax for more information on the syntax of expressions within structured text. |

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| TONR tag | FBD_TIMER | Structure | TONR structure |

Required/Default values: (not documented on page)

### Description

When true, the TONR instruction accumulates time until the:
TONR instruction is disabled
ACC  PRE
The time base is always 1 msec. For example, for a 2-second timer, enter 2000 for the PRE value.
Set the Reset input parameter to reset the instruction. If TimerEnable is set when Reset is true, the TONR instruction begins timing again when Reset is false.
How a Timer Runs
A timer runs by subtracting the time of its last scan from the current time:
ACC = ACC + (current_time - last_time_scanned)
After it updates the ACC, the timer sets last_time_scanned= current_time. This gets the timer ready for the next scan.
IMPORTANT: Be sure to scan the timer at least every 69 minutes while it runs. Otherwise, the ACC value will not be correct.
The last_time_scanned value has a range of up to 69 minutes. The timer’s calculation rolls over if you don’t scan the timer within 69 minutes. The ACC value won’t be correct if this happens.
While a timer runs, scan it within 69 minutes if you put it in a:
Subroutine
Section of code that is between JMP and LBL instructions
Sequential function chart (SFC)
Event or periodic task
State routine of a phase

### Execution

**Function Block**
| Condition/State | Action Taken |
|---|---|
| Prescan | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is false | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is true | EnableIn and EnableOut bits are set to true.<br>The main algorithm of the instruction is executed and outputs are updated. |
| Instruction first run | N/A |
| Instruction first scan | EN, TT and DN are cleared ACC value is set to 0. |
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

Operand order (L5K-style positional form): `TONR(TONR tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

