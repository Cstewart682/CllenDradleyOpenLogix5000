# Special Instructions

The special instructions perform application-specific operations.

## DDT — Diagnostic Detect (DDT)

- **Category:** Special Instructions
- **Languages:** Ladder Diagram
- **Source:** docs\raw-help\special-instructions\diagnostic-detect--ddt-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

There are data conversion rules for mixed data types within an instruction. See Data Conversion.
**Ladder Diagram**
| Operand | Type | Format | Description |
|---|---|---|---|
| Source | DINT | array tag | Array to compare to the reference<br>do not use CONTROL.POS in the subscript |
| Reference | DINT | array tag | Array to compare to the source<br>do not use CONTROL.POS in the subscript |
| Result | DINT | array tag | Array to store the results<br>do not use CONTROL.POS in the subscript |
| Cmp. Control | CONTROL | structure | Control structure for the compare |
| Length | DINT | immediate | Number of bits to compare |
| Position | DINT | immediate | Current position in the source<br>initial value typically 0 |
| Result control | CONTROL | structure | Control structure for the results |
| Length | DINT | immediate | Number of storage locations in the result |
| Position | DINT | immediate | Current position in the result<br>initial value typically 0<br>IMPORTANT: Use different tags for the compare control structure and the result control structure. Using the same tag for both could result in unpredictable operation, possibly causing equipment damage and/or injury to personnel. |

Required/Default values: (not documented on page)

### Structure members / status bits

**COMPARE Structure**
| Mnemonic | Data Type | Description |
|---|---|---|
| .EN | BOOL | The enable bit indicates the DDT instruction is enabled. |
| .DN | BOOL | The done bit is set when the DDT instruction compares the last bit in the Source and Reference arrays. |
| .FD | BOOL | The found bit is set each time the DDT instruction records a mismatch (one-at-a-time operation) or after recording all mismatches (all-per-scan operation). |
| .IN | BOOL | The inhibit bit indicates the DDT search mode.<br>0 = all mode<br>1 = one mismatch at a time mode |
| .ER | BOOL | The error bit is either POS or LEN are invalid. |
| .LEN | DINT | The length value identifies the number of bits to compare. |
| .POS | DINT | The position value identifies the current bit. |

**RESULT Structure**
| Mnemonic | Data Type | Description | — |
|---|---|---|---|
| .DN | BOOL | The done bit is set when the Result array is full. |  |
| .LEN | DINT | The length value identifies the number of storage locations in the Result array. |  |
| .POS | DINT | The position value identifies the current position in the Result array.<br>Select the search mode<br>If you want to detect: | Select this mode: |
| One mismatch at a time | Set the .IN bit in the compare CONTROL structure.<br>Each time the EnableIn goes from false to true, the DDT instruction searches for the next mismatch between the Source and Reference arrays. Upon finding a mismatch, the instruction stops, sets the .FD bit, and records the position of the mismatch. |  |  |
| All mismatches | Clear the .IN bit in the compare CONTROL structure.<br>Each time the EnableIn goes from false to true, the DDT instruction searches for all mismatches between the Source and Reference arrays. |  |  |

### Description

(not documented on page)

### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | See DDT Flow Chart (Prescan) |
| Rung-condition-in is false | See DDT Flow Chart (False) |
| Rung-condition-in is true | See DDT Flow Chart (True) |
| Postscan | N/A<br>DDT Flow Chart (Prescan) |

DDT Flow Chart (False)
DDT Flow Chart (True)
DDT Flow Chart (True) – Continued
### Affects Math Status Flags

No

### Major/Minor Faults

A major fault will occur if:
| Fault type | Fault code | — |
|---|---|---|

result.POS > size of result array
4
20
See Common Attributes for operand related faults.
### Examples

Ladder Diagram

### L5K / ladder text form

Operand order (L5K-style positional form): `DDT(Source, Reference, Result, Cmp. Control, Length, Position, Result control, Length, Position)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## DTR — Data Transition (DTR)

- **Category:** Special Instructions
- **Languages:** Ladder Diagram
- **Source:** docs\raw-help\special-instructions\data-transition--dtr-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

**Ladder Diagram**
| Operand | Type | Format | Description | — |
|---|---|---|---|---|
| Source | DINT | immediate<br>tag | array to compare to the reference |  |
| Mask | DINT | immediate<br>tag | which bits to block or pass |  |
| Reference | DINT | tag | array to compare to the source<br>Entering an immediate mask value<br>When you enter a mask, the programming software defaults to decimal values. If you want to enter a mask using another format, precede the value with the correct prefix.<br>Prefix | Description |
| 16# | hexadecimal (e.g., 16#0F0F) |  |  |  |
| 8# | octal (e.g., 8#16) |  |  |  |
| 2# | binary (e.g., 2#00110011) |  |  |  |

Required/Default values: (not documented on page)

### Description

(not documented on page)

### Execution

**Ladder Diagram**
| Condition | Action |
|---|---|
| Prescan | The Reference = Source AND Mask. |
| Rung-condition-in is false | The Reference = Source AND Mask. |
| Rung-condition-in is true | See DTR Flow Chart (True) |
| Postscan | N/A |

DTR Flow Chart (True)
### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
### Example

Ladder Diagram
When enabled, the DTR instruction masks value_1. If there is a difference in the two masked values, the EnableOut is set to true.
In example 1, since reference value is equal to sourcevalue_1 AND mask, so the EnableOut will always set to false. In example 2, for some reason, the source value is changed, then reference_value is not equal to source_value AND mask, so in case of this, the EnableOut will be set to TRUE and the referencevalue will be updated based on the sourceValue and mask. That’s why you see in previous scan the reference value is 183, but in current scan it is 187. The rung remains true only for one scan when a change is detected because in the next scan as long as source is not changed, the rung will remains false because the reference value will be equal to source value AND mask again.

### L5K / ladder text form

Operand order (L5K-style positional form): `DTR(Source, Mask, Reference, 16#, 8#, 2#)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## FBC — File Bit Comparison (FBC)

- **Category:** Special Instructions
- **Languages:** Ladder Diagram
- **Source:** docs\raw-help\special-instructions\file-bit-comparison--fbc-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

There are data conversion rules for mixed data types within an instruction. See Data Conversion.
**Ladder Diagram**
| Operand | Type | Format | Description |
|---|---|---|---|
| Source | DINT | array tag | Array to compare to the reference<br>do not use CONTROL.POS in the subscript |
| Reference | DINT | array tag | Array to compare to the source<br>do not use CONTROL.POS in the subscript |
| Result | DINT | array tag | Array to store the result<br>do not use CONTROL.POS in the subscripts |
| Cmp. Control | CONTROL | structure | Control structure for the compare |
| Length | DINT | immediate | Number of bits to compare |
| Position | DINT | immediate | Current position in the source<br>initial value is typically 0 |
| Result control | CONTROL | structure | Control structure for the results |
| Length | DINT | immediate | number of storage locations in the result |
| Position | DINT | immediate | Current position in the result<br>initial value is typically 0<br>CAUTION: Use different tags for the compare control structure and the result control structure. Using the same tag for both could result in unpredictable operation, possibly causing equipment damage and injury to personnel. |

Required/Default values: (not documented on page)

### Structure members / status bits

**COMPARE Structure**
| Mnemonic | Data Type | Description |
|---|---|---|
| .EN | BOOL | The enable bit indicates the FBC instruction is enabled. |
| .DN | BOOL | The done bit is set when the FBC instruction compares the last bit in the Source and Reference arrays. |
| .FD | BOOL | The found bit is set each time the FBC instruction records a mismatch (one-at-a-time operation) or after recording all mismatches (all-per-scan operation). |
| .IN | BOOL | The inhibit bit indicates the FBC search mode.<br>0 = all mode<br>1 = one mismatch at a time mode |
| .ER | BOOL | The error bit is set either POS or LEN are invalid. |
| .LEN | DINT | The length value identifies the number of bits to compare. |
| .POS | DINT | The position value identifies the current bit. |

**RESULT Structure**
| Mnemonic | Data Type | Description | — |
|---|---|---|---|
| .DN | BOOL | The done bit is set when the Result array is full. |  |
| .LEN | DINT | The length value identifies the number of storage locations in the Result array. |  |
| .POS | DINT | The position value identifies the current position in the Result array.<br>Select the search mode<br>If you want to detect: | Select this mode: |
| One mismatch at a time | Set the .IN bit in the compare CONTROL structure.<br>Each time the EnableIn goes from false to true, the FBC instruction searches for the next mismatch between the Source and Reference arrays. Upon finding a mismatch, the instruction sets the .FD bit, records the position of the mismatch, and stops executing. |  |  |
| All mismatches | Clear the .IN bit in the compare CONTROL structure.<br>Each time EnableIn goes from false to true, the FBC instruction searches for all mismatches between the Source and Reference arrays. |  |  |

### Description

(not documented on page)

### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | See FBC Flow Chart (Prescan) |
| Rung-condition-in is false | See FBC Flow Chart (False) |
| Rung-condition-in is true | See FBC Flow Chart (True) |
| Postscan | N/A<br>FBC Flow Chart (Prescan) |

FBC Flow Chart (False)
FBC Flow Chart (True)
FBC Flow Chart (True) - continued
### Affects Math Status Flags

No

### Major/Minor Faults

A major fault will occur if:
| Fault type | Fault code | — |
|---|---|---|

result.POS > size of result array
4
20
See Common Attributes for operand related faults.
### Example

Ladder Diagram

### L5K / ladder text form

Operand order (L5K-style positional form): `FBC(Source, Reference, Result, Cmp. Control, Length, Position, Result control, Length, Position)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## PID — Proportional Integral Derivative (PID)

- **Category:** Special Instructions
- **Languages:** Ladder Diagram, Structured Text
- **Source:** docs\raw-help\special-instructions\proportional-integral-derivative--pid-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

There are data conversion rules for mixed data types within an instruction. See Data conversions.
**Ladder Diagram**
| Operand | Type | Format | Description |
|---|---|---|---|
| PID | PID | structure | PID structure |
| Process variable | SINT | tag | Value you want to control |

INT
DINT
REAL
Tieback
SINT
immediate
(optional)
INT
tag
DINT
Output of a hardware hand/auto station which is bypassing the output of the controller.
Enter 0 if you don’t want to use this parameter
REAL
Control variable
SINT
tag
Value which goes to the final control device (valve, damper, etc.)
INT
DINT
If you are using the deadband, the Control variable must be REAL or it will be forced to 0 when the error is within the deadband.
REAL
PID master loop
PID
Structure
Optional
PID tag for the master PID
If you are performing cascade control and this PID is a slave loop, enter the name of the master PID
Enter 0 if you do not want to use this parameter
Inhold bit
BOOL
tag
Optional
Current status of the inhold bit from a 1756 analog
Output channel to support bumpless restart
Inhold value
SINT
tag
Optional
INT
Data readback value from a 1756 analog output
DINT
Channel to support bumpless restart
REAL
Enter 0 if you don’t want to use this parameter
Setpoint
Display only
Current value of the setpoint
Process variable
Display only
Current value of the scaled Process_Variable
Output %
Display only
Current output percentage value
PID structure
Specify a unique PID structure for each PID instruction.
| Mnemonic | Data Type | Description |
|---|---|---|
| .CTL | DINT | The .CTL member provides access to the status members (bits) in one, 32-bit word.<br>Bits 07-15 are set by the PID instruction.<br>See .CTL member. |
| .SP | REAL | setpoint |
| .KP | REAL | Independent - proportional gain (unitless) |

Dependent - controller gain (unitless)
.KI
REAL
Independent - integral gain (1/sec)
Dependent - reset time (minutes per repeat)
.KD
REAL
Independent - derivative gain (seconds)
Dependent - rate time (minutes)
.BIAS
REAL
feedforward or bias %
.MAXS
REAL
maximum engineering unit scaling value
.MINS
REAL
minimum engineering unit scaling value
.DB
REAL
deadband engineering units
.SO
REAL
set
.MAXO
REAL
maximum output limit (% of output)
.MINO
REAL
minimum output limit (% of output)
.UPD
REAL
loop update time (seconds)
.PV
REAL
scaled PV value
.ERR
REAL
scaled error value
.OUT
REAL
output %
.PVH
REAL
process variable high alarm limit
.PVL
REAL
process variable low alarm limit
.DVP
REAL
positive deviation alarm limit
.DVN
REAL
negative deviation alarm limit
.PVDB
REAL
process variable alarm deadband
.DVDB
REAL
deviation alarm deadband
.MAXI
REAL
maximum PV value (unscaled input)
.MINI
REAL
minimum PV value (unscaled input)
.TIE
REAL
tieback value for manual control
.MAXCV
REAL
maximum CV value (corresponding to 100%)
.MINCV
REAL
minimum CV value (corresponding to 0%)
.MINITIE
REAL
minimum tieback value (corresponding to 100%)
.MAXTIE
REAL
maximum tieback value (corresponding to 0%)
.DATA[17]
REAL
The .DATA member stores:
.DATA[0] - integral accumulation
.DATA[1] - derivative smoothing temporary value
.DATA[2] - previous .PV value
.DATA[3] - previous .ERR value
.DATA[4] - previous valid .SP value
.DATA[5] - percent scaling constant
.DATA[6] - .PV scaling constant
.DATA[7] - derivative scaling constant
.DATA[8] - previous .KP value
.DATA[9] - previous .KI value
.DATA[10] - previous .KD value
.DATA[11] - dependend gain .KP
.DATA[12] - dependend gain .KI
.DATA[13] - dependend gain .KD
.DATA[14] - previous .CV value
.DATA[15] - .CV descaling constant
.DATA[16] - tieback descaling constant
The .CTL member
| Bit | Number | Description |
|---|---|---|
| .EN | 31 |  |
| .CT | 30 | cascade type (0=slave; 1=master) |
| .CL | 29 | cascade loop (0=no; 1=yes) |
| .PVT | 28 | process variable tracking (0=no; 1=yes) |
| .DOE | 27 | derivative of (0=PV; 1=error) |
| .SWM | 26 | software mode (0=no-auto); 1=yes- sw manual) |
| .CA | 25 | control action (0=reverse (SP-PV); 1=direct (PV- SP)) |
| .MO | 24 | station mode (0=automatic; 1=manual) |
| .PE | 23 | PID equation (0=independent; 1=dependent) |
| .NDF | 22 | derivative smoothing (0=no; 1=yes) |
| .NOBC | 21 | bias calculation (0=no; 1=yes) |
| .NOZC | 20 | zero crossing (0=no; 1=for deadband) |
| .INI | 15 | PID initialized (0=no; 1=yes) |
| .SPOR | 14 | setpoint out of range (0=no; 1=yes) |
| .OLL | 13 | CV is below minimum output value (0=no; 1=yes) |
| .OLH | 12 | CV is above maximum output value (0=no; 1=yes) |
| .EWD | 11 | error is within deadband (0=no; 1=yes) |
| .DVNA | 10 | error is alarmed low (0=no; 1=yes) |
| .DVPA | 9 | error is alarmed high (0=no; 1=yes) |
| .PVLA | 8 | PV is alarmed low (0=no; 1=yes) |
| .PVHA | 7 | PV is alarmed high (0=no; 1=yes) |

Required/Default values: (not documented on page)

### Description

(not documented on page)

### Affects Math Status Flags

No

### Major/Minor Faults

A minor fault will occur if:
| Fault Type | Fault Code | — |
|---|---|---|
| UPD ≥ 0 | 4 | 35 |

_(Leftmost column header not documented on page; rows list condition | fault type | fault code.)_

setpoint out of range
4
36
See Common Attributes for operand-related faults.
Special Instructions
Using PID Instructions
Anti-reset Windup and Bumpless Transfer From Manual To Auto (PID)
Bumpless Restart (PID)
Cascading Loops (PID)
Controlling a Ratio (PID)
Derivative Smoothing (PID)
Feedforward or Output Biasing (PID)
PID Instruction Timing
Setting the Deadband (PID)
Using Output Limiting (PID)
### L5K / ladder text form

Operand order (L5K-style positional form): `PID(PID, Process variable)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### Related / reference pages (compact index)

### PID — Anti-reset Windup and Bumpless Transfer From Manual To Auto (PID)

- The PID instruction automatically avoids reset windup by preventing the integral term from accumulating whenever the CV output reaches its maximum or minimum values, as set by .MAXO and .MINO.
- Full page text: `docs\raw-help\special-instructions\proportional-integral-derivative--pid-__anti-reset-windup-bumpless-transfer-manual-auto--p.txt`

### PID — Bumpless Restart (PID)

- The PID instruction can interact with the 1756 analog output modules to support a bumpless restart when the controller changes from Program to Run mode or when the controller powers up.
- Full page text: `docs\raw-help\special-instructions\proportional-integral-derivative--pid-__bumpless-restart--pid-.txt`

### PID — Cascading Loops (PID)

- The PID cascades two loops by assigning the output in percent of the master loop to the setpoint of the slave loop.
- Full page text: `docs\raw-help\special-instructions\proportional-integral-derivative--pid-__cascading-loops--pid-.txt`

### PID — Controlling a Ratio (PID)

- You can maintain two values in a ratio by using these parameters:
- Full page text: `docs\raw-help\special-instructions\proportional-integral-derivative--pid-__controlling-a-ratio--pid-.txt`

### PID — Derivative Smoothing (PID)

- The derivative calculation is enhanced by a derivative smoothing filter.
- Full page text: `docs\raw-help\special-instructions\proportional-integral-derivative--pid-__derivative-smoothing--pid-.txt`

### PID — Feedforward or Output Biasing (PID)

- Feedforward a disturbance from the system by feeding the .BIAS value into the PID instruction’s feedforward/bias value.
- Full page text: `docs\raw-help\special-instructions\proportional-integral-derivative--pid-__feedforward-or-output-biasing--pid-.txt`

### TIMING — PID Instruction Timing

- The PID instruction and the sampling of the process variable need to be updated at a periodic rate.
- Full page text: `docs\raw-help\special-instructions\proportional-integral-derivative--pid-__pid-instruction-timing.txt`

### PID — Setting the Deadband (PID)

- The adjustable deadband lets you select an error range above and below the setpoint where output does not change as long as the error remains within this range.
- Full page text: `docs\raw-help\special-instructions\proportional-integral-derivative--pid-__setting-the-deadband--pid-.txt`

### PID — Using Output Limiting (PID)

- Set an output limit (percentage of output) on the control output.
- Full page text: `docs\raw-help\special-instructions\proportional-integral-derivative--pid-__using-output-limiting--pid-.txt`

### INSTRUCTIONS — Using PID Instructions

- After entering the PID instruction and specifying the PID structure, use the configuration tabs to specify how the PID instruction should function.
- Full page text: `docs\raw-help\special-instructions\proportional-integral-derivative--pid-__using-pid-instructions.txt`

