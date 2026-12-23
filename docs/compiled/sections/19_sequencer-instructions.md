# Sequencer Instructions

Sequencer instructions monitor consistent and repeatable operations.

## SQI — Sequencer Input (SQI)

- **Category:** Sequencer Instructions
- **Languages:** Ladder Diagram
- **Source:** docs\raw-help\sequencer-instructions\sequencer-input--sqi-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

The data conversion rules for mixed data types within an instruction. See Data Conversion.
| Operand | Type | Format | Description |
|---|---|---|---|
| Array | DINT | array tag | Sequencer array<br>Specify the first element of the sequencer array<br>do not use CONTROL.POS in the subscript |
| Mask | SINT<br>INT<br>DINT | tag<br>immediate | This operand is used to determine which bits to block (0) or pass (1) when applied to the Source and the Array element referenced by .POS.<br>INT and SINT types are zero extended to the size of a DINT type. |
| Source | SINT<br>INT<br>DINT | tag<br>immediate | The input data used to compare with an array element referenced by .POS.. |
| Control | CONTROL | tag | Control structure for the operation<br>The same control tag should be used in the SQO and SQL instructions |
| Length | DINT | immediate | This represents the CONTROL structure .LEN. |
| Position | DINT | immediate | This represents the CONTROL structure .POS. |

Required/Default values: (not documented on page)

### Structure members / status bits

**CONTROL Structure**
| Mnemonic | Data Type | Description |
|---|---|---|
| .ER (Error) | BOOL | The instruction encountered an error. |
| .LEN (Length) | DINT | The length specifies the number of sequencer steps in the sequencer array |
| .POS (Position) | DINT | The position identifies the Array element that the instruction is currently comparing with the Source.<br>The initial value is typically 0<br>Using SQI without SQO<br>When the SQI instruction determines a step is complete, the ADD instruction increments the sequencer array. The GRT determines whether another value is available to check in the sequencer array. The MOV instruction resets the position value after completely stepping through the sequencer array one time. |

### Description

(not documented on page)

### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | N/A |
| Rung-condition-in is true | See Flow Chart (True) |
| Postscan | N/A<br>Flow Chart (True) |

### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
### Example

Ladder Diagram
If you use the SQI instruction without a paired SQO instruction, you have to externally increment the sequencer array.
The rung-condition-in will be set to true when the instructions enableOut will be true when the result of ANDing the array value specified by the Position e.g. Array[Position] with the Mask value is equal to the result of ANDing the Source value with the Mask value, otherwise the rung-condition-out will be cleared to false.

### L5K / ladder text form

Operand order (L5K-style positional form): `SQI(Array, Mask, Source, Control, Length, Position)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## SQL — Sequencer Load (SQL)

- **Category:** Sequencer Instructions
- **Languages:** Ladder Diagram
- **Source:** docs\raw-help\sequencer-instructions\sequencer-load--sql-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

The data conversion rules for mixed data types within an instruction. See Data Conversion.
| Operand | Type | Format | Description |
|---|---|---|---|
| Array | DINT | array tag | Sequencer array<br>Specify the first element of the sequencer array<br>do not use CONTROL.POS in the subscript |
| Source | SINT<br>INT<br>DINT | tag<br>immediate | Data to load into the sequencer array at a location specified by .POS. |
| Control | CONTROL | tag | Control structure for the operation<br>The same control tag should be used in the SQI and SQO instructions |
| Length | DINT | immediate | This represents the CONTROL structure .LEN. |
| Position | DINT | immediate | This represents the CONTROL structure .POS. |

Required/Default values: (not documented on page)

### Structure members / status bits

**CONTROL Structure**
| Mnemonic | Data Type | Description |
|---|---|---|
| .EN (Enable) | BOOL | The enable bit indicates the SQL instruction is enabled. |
| .DN (Done) | BOOL | The done bit is set when all the specified elements have been loaded into Array. |
| .ER (Error) | BOOL | The error bit is set when .LEN < or = to 0, .POS < 0, or .POS > .LEN. |
| .LEN (Length) | DINT | The length specifies the number of sequencer steps in the sequencer array. |
| .POS (Position) | DINT | The position identifies where in the Array the Source value will be stored. |

### Description

(not documented on page)

### Execution

| Condition/State | Action Taken |
|---|---|
| Prescan | The .EN is set to true. |
| Rung-condition-in is false | The .EN is cleared to false |
| Rung-condition-in is true | See Flow Chart (True) |
| Postscan | N/A<br>Flow Chart - True |

### Affects Math Status Flags

No

### Major/Minor Faults

A major fault will occur if:
| Fault Type | Fault Code | — |
|---|---|---|
| position > size of Array | 4 | 20 |

_(Leftmost column header not documented on page; rows list condition | fault type | fault code.)_

### Example

Ladder Diagram
When enabled, the SQL instruction loads value_3 into the next position in the sequencer array, which is array_dint[5] in this example.

### L5K / ladder text form

Operand order (L5K-style positional form): `SQL(Array, Source, Control, Length, Position)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## SQO — Sequencer Output (SQO)

- **Category:** Sequencer Instructions
- **Languages:** Ladder Diagram
- **Source:** docs\raw-help\sequencer-instructions\sequencer-output--sqo-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

The data conversion rules for mixed data types within an instruction. See Data Conversion.
| Operand | Type | Format | Description |
|---|---|---|---|
| Array | DINT | array tag | Sequencer array<br>Specify the first element of the sequencer array<br>do not use CONTROL.POS in the subscript |
| Mask | SINT<br>INT<br>DINT | tag<br>immediate | Used to determine which bits to block (0) or pass (1) and applied during the output masking operation. |
| Destination | DINT | tag | Output data from the sequencer array. This value is used in the output masking operation. |
| Control | CONTROL | tag | Control structure for the operation<br>The same control tag should be used in the SQI and SQL instructions |
| Length | DINT | immediate | Number of elements in the Array (sequencer table) to the output |
| Position | DINT | immediate | Current position in the array<br>Initial value is typically 0. |

Required/Default values: (not documented on page)

### Structure members / status bits

**CONTROL Structure**
| Mnemonic | Data Type | Description |
|---|---|---|
| .EN (Enable) | BOOL | The enable bit indicates the SQO instruction is enabled. |
| .DN (Done) | BOOL | The done bit is set when .POS = .LEN |
| .ER (Error) | BOOL | Indicates the instruction encountered an error. |
| .LEN (Length) | DINT | The length specifies the number of sequencer steps in the sequencer array. |
| .POS (Position) | DINT | The position identifies the Array element that the instruction is currently using in the output masking operation. |

### Description

(not documented on page)

### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | The .EN is set to true. |
| Rung-condition-in is false | The .EN is cleared to false |
| Rung-condition-in is true | See the following Flow Chart (True) |
| Postscan | N/A<br>Flow Chart (True) |

### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
### Example

The Mask value is AND’d with the array value e.g. Array[SqoControl.POS]. The complement of the Mask value is AND’d with the current Dest value. The results of these two operations are then OR’d together and the result is stored to the Dest.
To reset .POS to the initial value (.POS = 0), us'e a RES instruction to clear the control structure. This example uses the status of the first-scan bit to clear the .POS value.
Ladder Diagram

### L5K / ladder text form

Operand order (L5K-style positional form): `SQO(Array, Mask, Destination, Control, Length, Position)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

