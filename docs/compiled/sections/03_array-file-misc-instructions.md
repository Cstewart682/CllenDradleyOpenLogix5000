# Array File-Misc Instructions

The file/miscellaneous instructions operate on arrays of data.

## AVE — File Average (AVE)

- **Category:** Array File-Misc Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block, Structured Text)
- **Source:** docs\raw-help\array-file-misc-instructions\file-average-ave.txt

### Operands

There are data conversion rules for mixed data types within an instruction. See Data Conversion.
**Ladder Diagram**
| Operand | Type | Format | Description |
|---|---|---|---|
| Array Tag | SINT<br>INT<br>DINT<br>REAL | tag | Find the average of the values in this array<br>specify the first element of the group of elements to average<br>Do not use CONTROL.POS in the subscript |
| Dimension to vary | DINT | immediate<br>(0, 1, 2) | Which dimension to use<br>the order of the dimensions is: array[0,1,2] |
| Destination | SINT<br>INT<br>DINT<br>REAL | tag | Result of the operation |
| Control | CONTROL | tag | Control structure for the operation |
| Length | DINT | immediate | Number of elements of the array to average |
| Position | DINT | immediate | Offset into the specified array which identifies the current element that the instruction is accessing.<br>initial value is typically 0<br>Length and Position (corresponding to .LEN and .POS in the control tag) are pseudo-operands. For details, see Pseudo-operand initialization. |

Required/Default values: (not documented on page)

> Length and Position (corresponding to .LEN and .POS in the control tag) are pseudo-operands. For details, see Pseudo-operand initialization.

### Description

The AVE instruction calculates the average of a set of values.
IMPORTANT: Make sure the Length does not cause the instruction to exceed the specified Dimension to vary. If this happens, the destination will be incorrect. For more information, see Viewing an Array as a Block of Memory.
If an overflow occurs during expression evaluation, the instructions reads past the end of an array, the instruction sets the ER bit and stops execution

### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | The .EN bit is cleared.<br>The .DN bit is cleared.<br>If .ER bit is zero during prescan, all the control bits (.DN, .EN, .EU, .EM, .UL, .IN and .FD) will be cleared to zero. |
| Rung-condition-in is false. | See AVE Flow Chart (False) |
| Rung-condition-in is true. | The AVE instruction calculates the average by adding all the specified elements in the array and dividing by the number of elements. |
| Postscan | N/A. |

AVE Flow Chart (False)
### Affects Math Status Flags

Yes

### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand related faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `AVE(Array Tag, Dimension to vary, Destination, Control, Length, Position)`
Pseudo-operands: see the note under Operands (PRE/ACC-style pseudo-operands map to structure members).
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## COP / CPS — Copy (COP) - Synchronous Copy (CPS)

- **Category:** Array File-Misc Instructions
- **Languages:** Ladder Diagram, Structured Text (NOT available in: Function Block)
- **Source:** docs\raw-help\array-file-misc-instructions\copy-synchronous-copy-file--cps-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, CompactLogix 5380, CompactLogix 5480, and ControlLogix 5580 controllers. Controller differences are noted where applicable

### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structure operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
**Ladder Diagram**
| Operand | CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers<br>Data Type | CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers<br>Data Type | Format | Description |
|---|---|---|---|---|
| Source | SINT<br>INT<br>DINT<br>LINT<br>REAL<br>String type<br>structure | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL<br>String type<br>structure | tag | Initial element to copy.<br>For controllers that support the REF_TO motion data types, the supported axis operand type can be replaced by an equivalent REF_TO type. The Reference (REF) Instruction associates a reference with an axis or coordinate system concrete tag. |
| Dest | SINT<br>INT<br>DINT<br>LINT<br>REAL<br>String type<br>structure | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL<br>String type<br>structure | tag | Initial element to be overwritten by the Source |
| Length | SINT<br>INT<br>DINT | SINT<br>INT<br>DINT | immediate<br>tag | Number of Destination elements to copy |

**Structured Text**
| Operand | CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers<br>Data Type | CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers<br>Data Type | Format | Description |
|---|---|---|---|---|
| Source | SINT<br>INT<br>DINT<br>LINT<br>REAL<br>String type<br>structure | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL<br>String type<br>structure<br>REF_TO_AXIS_VIRTUAL<br>REF_TO_AXIS_CONSUMED<br>REF_TO_AXIS_GENERIC_DRIVE<br>REF_TO_AXIS_SERVO<br>REF_TO_AXIS_SERVO_DRIVE<br>REF_TO_AXIS_CIP_DRIVE | tag | Initial element to copy |
| Dest | SINT<br>INT<br>DINT<br>LINT<br>REAL<br>String type<br>structure | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL<br>String type<br>structure | tag | Initial element to be overwritten by the Source |
| Length | SINT<br>INT<br>DINT | SINT<br>INT<br>DINT | immediate<br>tag | Number of Destination elements to copy<br>See Structured Text Syntax for more information on the syntax of expressions within structured text. |

Required/Default values: (not documented on page)

### Description

(not documented on page)

### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in. |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in.<br>The instruction copies the data. |
| Postscan | N/A |

**Structured Text**
| Condition/State | Action Taken |
|---|---|
| Prescan | See Prescan in the Ladder Diagram table |
| Normal execution | See Rung-condition-in is true in Ladder Diagram table. |

Postscan
See Postscan in the Ladder Diagram table.
During execution of the COP and CPS instructions, other controller actions may try to interrupt the copy operation and change the source:
If the source or destination is:
And need to:
Then select:
Notes
produced tag
consumed tag
I/O data
data that another task can overwrite
non-atomic tag that is written to by a remote device
Prevent the source data from changing during the copy operation
CPS
Tasks that attempt to interrupt a CPS instruction are delayed until the instruction is done.
To estimate the execution time of the CPS instruction, refer to the ControlLogix System User Manual, publication 1756-UM001.
Use interlock application code to ensure a remote client is not updating the source while the CPS instruction is executing.
Allow the source data to change during the copy operation
COP
None of the above
--------------->
COP
The COP and CPS instructions operate on contiguous memory and perform a straight byte-to-byte memory copy.
When the Source and Dest are different data types the number of bytes copied equals the smaller of:
Requested amount equals Length x (the number of bytes in a destination element)
The number of bytes in the destination tag
For
Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, or GuardLogix 5580 controller
s: the number of bytes in the source tag
TIP: The end of the destination or source tag is defined as the last byte of the base tag. If the tag is a structure, the end of the tag is the last byte of the last element of the structure. This means the COP and CPS instruction could write past the end of a member array but will never write past the end of the base tag.
IMPORTANT: Test and confirm that the instruction does not change data that it should not change.
### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `COP(Source, Dest, Length)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## FAL — File Arithmetic and Logic (FAL)

- **Category:** Array File-Misc Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block, Structured Text)
- **Source:** docs\raw-help\array-file-misc-instructions\file-arithmetic_logic-fal.txt

### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structure operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
There are data conversion rules for mixing numeric data types within an instruction. See Data Conversions.
**Ladder Diagram**
| Operand | Data Type<br>CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Format | Description |
|---|---|---|---|---|
| Control | CONTROL | CONTROL | Tag | Control structure for the operation |
| Length | DINT | DINT | Immediate | This represents the CONTROL structure .LEN |
| Position | DINT | DINT | Immediate | This represents the CONTROL structure .POS |
| Mode | DINT | DINT | Immediate | Shows how to distribute the operation.<br>Select INC, ALL, or enter number in the range of 1 to 2147483647 |
| Expression | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | Immediate<br>Tag | An expression consisting of tags and/or immediate values separated by operators. |
| Destination | SINT<br>INT<br>DINT<br>REAL | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL | Tag | The value of the Expression will be stored in destination.<br>Length and Position (corresponding to .LEN and .POS in the control tag) are pseudo-operands. For details, see Pseudo-operand initialization. |

Required/Default values: (not documented on page)

> Length and Position (corresponding to .LEN and .POS in the control tag) are pseudo-operands. For details, see Pseudo-operand initialization.

### Description

(not documented on page)

### Execution

**Ladder Diagram**
| Condition / State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in.<br>See FAL Flow Chart (Rung-condition-out is False) |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in.<br>See FAL Flow Chart (Rung-condition-out is True) |
| Postscan | N/A<br>FAL Flow Chart (Rung-condition-out is False)<br>FAL Flow Chart (Rung-condition-out is True)<br>FAL Flow Chart (All Mode)<br>FAL Flow Chart (Numerical Mode)<br>FAL Flow Chart (Incremental Mode) |

### Affects Math Status Flags

No

### Major/Minor Faults

A major fault will occur if:
| Fault type | Fault code | — |
|---|---|---|

.POS < 0 or .LEN < 0
4
21
See Index Through Arrays for array-indexing faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `FAL(Control, Length, Position, Mode, Expression, Destination)`
Pseudo-operands: see the note under Operands (PRE/ACC-style pseudo-operands map to structure members).
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## FLL — File Fill (FLL)

- **Category:** Array File-Misc Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block, Structured Text)
- **Source:** docs\raw-help\array-file-misc-instructions\file-fill-fll.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, CompactLogix 5380, CompactLogix 5480, and ControlLogix 5580 controllers. Controller differences are noted where applicable

### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structure operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
There are data conversion rules for mixing numeric data types within an instruction. See Data Conversions.
**Ladder Diagram**
| Operand | Data Type | Format | Description |
|---|---|---|---|
| Source | SINT<br>INT<br>DINT<br>REAL | immediate<br>tag | Element to copy |
| Destination | SINT<br>INT<br>DINT<br>REAL<br>structure | tag | Initial element to be overwritten by the Source. |

Length
DINT
INT
SINT
immediate
tag
Number of destination elements to fill.
The number of bytes filled is the smaller of:
Requested amount = Length x (number of bytes in a destination element)
The number of bytes in the destination tag
TIP: The end of the destination tag is defined as the last byte of the base tag. If the tag is a structure, the end of the tag is the last byte of the last element of the structure. This means the FLL instruction could write past the end of a member array, but will never write past the end of the base tag. Test and confirm that the FLL instruction does not change data that should not be changed.
For best results, the Source and Destination should be the same type. Use FLL to fill a structure with a constant, such as 0s.
If initializing a structure, be sure to have one instance containing the initial values, and use COP to replicate it. FLL can be used, for example, zero out the entire structure.
If the Source is:
And the Destination is:
The Source is converted to:
SINT, INT, DINT, or REAL
SINT
SINT
SINT, INT, DINT, or REAL
INT
INT
SINT, INT, DINT, or REAL
DINT
DINT
SINT, INT, DINT, or REAL
REAL
REAL
Conversion from larger integers to smaller integers will result in truncation (the high bits are discarded). Once the source is converted, it is written to the destination N times, where N = byte count. Sign extension results when converting from smaller integers to larger integers. REAL numbers will be rounded when converted to integers.
Required/Default values: (not documented on page)

### Description

(not documented on page)

### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | N/A |
| Rung-condition-in is true | The instruction fills the memory. |
| Postscan | N/A |

### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Index through arrays  for array-indexing faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `FLL(Source, Destination)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## FSC — File Search and Compare (FSC)

- **Category:** Array File-Misc Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block, Structured Text)
- **Source:** docs\raw-help\array-file-misc-instructions\file-search-and-compare-fsc.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, CompactLogix 5380, CompactLogix 5480, and ControlLogix 5580 controllers. Controller differences are noted where applicable

### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structure operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
There are data conversion rules for mixing numeric data types within an instruction. See Data conversions.
**Ladder Diagram**
| Operand | Data Type<br>CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Format | Description |
|---|---|---|---|---|
| Control | CONTROL | CONTROL | Tag | Control structure for the operation |
| Length | DINT | DINT | Immediate | This represents the CONTROL structure .LEN |
| Position | DINT | DINT | Immediate | This represents the CONTROL structure .POS |
| Mode | DINT | DINT | Immediate | Shows how to distribute the operation.<br>Select INC, ALL, or enter number in the range of 1 to 2147483647 |
| Expression | SINT<br>INT<br>DINT<br>REAL<br>STRING | SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL<br>String type | Immediate<br>Tag | An expression consisting of tags and/or immediate values separated by operators<br>Length and Position (corresponding to .LEN and .POS in the control tag) are pseudo-operands. For details, see Pseudo-operand initialization. |

Required/Default values: (not documented on page)

> Length and Position (corresponding to .LEN and .POS in the control tag) are pseudo-operands. For details, see Pseudo-operand initialization.

### Description

When the EnableIn of the FSC instruction transitions from false to true, the expression is evaluated over the specified mode of iteration.
If the evaluation result is true, the instruction sets the .FD bit, and the .POS value reflects the array position where the instruction found the true comparison. The instruction sets the .IN bit to prevent further iteration.
Select Mode of Operation
For FSC instructions, the mode tells the controller how to distribute the array operation.
If you want to:
Select this mode:
Operate on all of the specified elements in an array before continuing on to the next instruction.
All
Distribute array operation over a number of scans.
Enter the number of elements to operate on per scan (1-2147483647).
Numerical
Manipulate one element of the array each time the EnableIn goes from false to true.
Incremental
All Mode
In All mode, all the specified elements in the array are operated on before continuing on to the next instruction. The operation begins when the instruction’s EnableIn goes from false to true. The position (.POS) value in the control structure points to the element in the array that the instruction is currently using. Operation stops under two conditions. When the .POS value equals or exceeds the .LEN value, AND when the expression evaluates to true.
The following timing diagram shows the relationship between status bits and instruction operation. When the instruction execution is complete, the .DN bit is true. The .DN bit, the .EN bit, and the .POS value are cleared when the EnableIn is false. Only then can another execution of the instruction be triggered by a false-to-true transition of EnableIn.
Numerical Mode
Numerical mode distributes the array operation over a number of scans. This mode is useful when working with non-time-critical data or large amounts of data. You enter the number of elements to operate on for each scan, which keeps scan time shorter.
Execution is triggered when the EnableIn goes from false to true. Once triggered, the instruction is executed each time it is scanned for the number of scans necessary to complete operating on the entire array. Once triggered, EnableIn can change repeatedly without interrupting execution of the instruction.
Avoid using the results of a file instruction operating in numerical mode until the .DN or .IN bit is true.
The following timing diagram shows the relationship between status bits and instruction operation. When the instruction execution is complete, the .DN bit is true.
If the EnableIn is true at completion, the .EN and .DN bit are true until the EnableIn goes false. When the EnableIn goes false, these bits are cleared and the .POS value is cleared.
If the EnableIn is false at completion, the .EN bit is cleared immediately. One scan after the .EN bit is cleared, the .DN bit and the .POS value are cleared.
Incremental Mode
Incremental mode manipulates one element of the array each time the instruction’s EnableIn goes from false to true.
The following timing diagram shows the relationship between status bits and instruction operation. Execution occurs only in a scan in which the EnableIn goes from false to true. Each time this occurs, only one element of the array is manipulated. If the EnableIn remains true for more than one scan, the instruction only executes during the first scan.
The .EN bit is set when rung-condition-in is true. The .DN bit is set when the last element in the array has been manipulated. When the last element has been manipulated and the rung-condition-in goes false, the .EN bit, the .DN bit, and the .POS value are cleared.
The difference between incremental mode and numerical mode at a rate of one element per scan is:
Numerical mode with any number of elements per scan requires only one false-to-true transition of the EnableIn to start execution. The instruction continues to execute the specified number of elements each scan until completion regardless of the state of the EnableIn.
Incremental mode requires the EnableIn to change from false to true to manipulate one element in the array.
Format expressions
For each operator that you use in an expression, you must provide one or two operands (tags or immediate values). Use the following table to format operators and operands within an expression.
For operators that operate on:
Use this format:

### Execution

**Ladder Diagram**
| Condition / State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | See FSC Flow Chart (Rung-condition-out is False) |
| Rung-condition-in is true | See FSC Flow Chart (Rung-condition-out is True) |
| Postscan | N/A<br>FSC Flow Chart (Rung-condition-out is False)<br>FSC Flow Chart (Rung-condition-out is True)<br>FSC Flow Chart (FSC Common Subflow)<br>FSC Flow Chart (FSC Common Exception Subflow) |

### Affects Math Status Flags

No

### Major/Minor Faults

A major fault will occur if:
| Fault type | Fault code | — |
|---|---|---|

.POS < 0 or .LEN < 0
4
21
See Common Attributes for operand related faults. See Index Through Arrays for array-indexing faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `FSC(Control, Length, Position, Mode, Expression)`
Pseudo-operands: see the note under Operands (PRE/ACC-style pseudo-operands map to structure members).
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## SIZE — Size In Elements (SIZE)

- **Category:** Array File-Misc Instructions
- **Languages:** Ladder Diagram, Structured Text (NOT available in: Function Block)
- **Source:** docs\raw-help\array-file-misc-instructions\size-in-elements-size.txt
- **Applies to:** Controllers: Compact GuardLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, Compact GuardLogix 5480, and ControlLogix 5580 controllers

### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structure operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
There are data conversion rules for mixing numeric data types within an instruction. See Data Conversions.
**Ladder Diagram**
| Operand | Data Type | Format | Description |
|---|---|---|---|
| Source | SINT<br>INT<br>DINT<br>REAL<br>structure<br>String type | Array tag | First element of the array on which the instruction is to operate<br>Tags that are not array are not accepted during verification |
| Dimension to Vary | DINT | immediate<br>(0, 1, 2) | Dimension to use: |
| For the size of: | Enter: |  |  |
| first dimension | 0 |  |  |
| second dimension | 1 |  |  |
| third dimension | 2 |  |  |
| Size | SINT<br>INT<br>DINT<br>REAL | tag | Tag to store the number of elements in the specified dimension of the array<br>See Structured Text Syntax for more information on the syntax of expressions within structured text. |

Required/Default values: (not documented on page)

### Description

(not documented on page)

### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in. |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in.<br>The instruction executes. |
| Postscan | N/A |

**Structured Text**
| Condition/State | Action Taken |
|---|---|
| Prescan | See Prescan in the Ladder Diagram table |
| Normal execution | See rung-condition-in is true in Ladder Diagram table. |
| Postscan | See Postscan in the Ladder Diagram table. |

### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Index Through Arrays for array-indexing faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `SIZE(Source, Dimension to Vary, For the size of:, first dimension, second dimension, third dimension, Size)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## SRT — File Sort (SRT)

- **Category:** Array File-Misc Instructions
- **Languages:** Ladder Diagram, Structured Text (NOT available in: Function Block)
- **Source:** docs\raw-help\array-file-misc-instructions\file-sort-srt.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, CompactLogix 5380, CompactLogix 5480, and ControlLogix 5580 controllers. Controller differences are noted where applicable

### Operands

**Ladder Diagram**
| Operand | Type | Format | Description |
|---|---|---|---|
| Array | SINT<br>INT<br>DINT<br>REAL | Array tag | array to sort<br>specify the first element of the group of elements to sort |
| Dimension to vary | DINT | Immediate<br>(0, 1, 2) | which dimension to use<br>the order of the dimensions is: array[0,1,2] |
| Control | CONTROL | Tag | control structure for the operation |
| Length | DINT | Immediate | number of elements of the array to sort |
| Position | DINT | Immediate | current element in the array<br>initial value is typically 0<br>Length and Position (corresponding to .LEN and .POS in the control tag) are pseudo-operands. For details, see Pseudo-operand initialization. |

**Structured Text**
| Operand | Type | Format | Description |
|---|---|---|---|
| Array | SINT<br>INT<br>DINT<br>REAL | Array tag | array to sort<br>specify the first element of the group of elements to sort |
| Dimension to vary | DINT | Immediate<br>(0, 1, 2) | which dimension to use<br>the order of the dimensions is: array[0,1,2] |
| Control | CONTROL | Tag | control structure for the operation |
| Length | DINT | Immediate | Number of elements of the array to sort.<br>The specified Length and Position values are accessed from the .LEN and .POS members of the CONTROL structure. |
| Position | DINT | Immediate | current element in the array<br>initial value is typically 0<br>The specified Length and Position values are accessed from the .LEN and .POS members of the CONTROL structure.<br>See Structured Text Syntax for more information on the syntax of expressions within structured text. |

Required/Default values: (not documented on page)

> Length and Position (corresponding to .LEN and .POS in the control tag) are pseudo-operands. For details, see Pseudo-operand initialization.

### Description

The SRT instruction sorts a set of values in one dimension (Dim to vary) of the Array into ascending order.
IMPORTANT: You must test and confirm that the instruction does not change data that you don’t want it to change.
The SRT instruction operates on contiguous data memory. For the
CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers
only, the scope of the instruction is constrained by the base tag. The SRT instruction will not write data outside of the base tag but can cross member boundaries. If you specify an array that is a member of a structure, and the length exceeds the size of that array you must test and confirm that the SRT instruction does not change data you do not want changed.
In the
CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers
, the data is constrained by the specified member.
In this transitional instruction, the relay ladder toggles the rung-condition-in from false to true for the instruction to execute.

### Execution

**Ladder Diagram**
| Condition / State | Action Taken |
|---|---|
| Prescan | N/A. |
| Rung-condition-in is false | .EN bit is cleared to false<br>.EN bit is cleared to false<br>.DN bit is cleared to false |
| Rung-condition-in is true | The instruction executes |
| Postscan | N/A. |

**Structured Text**
| Condition / State | Action Taken |
|---|---|
| Prescan | See Prescan in the Ladder Diagram table |
| Normal execution | Since this instruction requires a transition to execute it is executed false and then true. See the Ladder Diagram table for details. |
| Postscan | See Postscan in the Ladder Diagram table. |

### Affects Math Status Flags

No

### Major/Minor Faults

A major fault will occur if:
| Fault type | Fault code | — |
|---|---|---|
| .POS < 0 or .LEN < 0 | 4 | 21 |
| Dimension to vary > number of dimensions | 4 | 20 |

_(Leftmost column header not documented on page; rows list condition | fault type | fault code.)_

Length > end of array
4
20
See Common Attributes for operand related faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `SRT(Array, Dimension to vary, Control, Length, Position)`
Pseudo-operands: see the note under Operands (PRE/ACC-style pseudo-operands map to structure members).
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## STD — File Standard Deviation (STD)

- **Category:** Array File-Misc Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block, Structured Text)
- **Source:** docs\raw-help\array-file-misc-instructions\file-standard-deviation-std.txt

### Operands

There are data conversion rules for mixed data types within an instruction. See Data Conversion.
**Ladder Diagram**
| Operand | Type | Format | Description |
|---|---|---|---|
| Array | SINT<br>INT<br>DINT<br>REAL | array tag | Find the standard deviation of the values in this array<br>specify the first element of the group of elements to use in calculating the standard deviation |
| Dimension to vary | DINT | immediate<br>(0, 1, 2) | which dimension to use<br>the order of the dimensions is: array[0,1,2] |
| Destination | REAL | tag | result of the operation |
| Control | CONTROL | tag | Control structure for the operation |
| Length | DINT | immediate | number of elements of the array to use in calculating the standard deviation |
| Position | DINT | immediate | Offset into the specified array which identifies the current element that the instruction is accessing.<br>initial value is typically 0<br>Length and Position (corresponding to .LEN and .POS in the control tag) are pseudo-operands. For details, see Pseudo-operand initialization. |

Required/Default values: (not documented on page)

> Length and Position (corresponding to .LEN and .POS in the control tag) are pseudo-operands. For details, see Pseudo-operand initialization.

### Description

The standard deviation is calculated according to this formula:
Where:
start = dimension-to-vary subscript of the array operand
xi = variable element in the array
N = number of specified elements in the array
AVE = 
IMPORTANT: Make sure the Length does not cause the instruction to exceed the specified Dimension to vary. If this happens, the Destination will be incorrect.
If an overflow occurs during expression evaluation or if the instructions reads past the end of an array, the instruction sets the ER bit and stops execution.

### Execution

**Ladder Diagram**
| Condition / State | Action Taken |
|---|---|
| Prescan | The .EN bit is cleared.<br>The .DN bit is cleared.<br>The .ER bit is cleared. |
| Rung-condition-in is false | The .EN bit is cleared.<br>The .ER bit is cleared.<br>The .DN bit is cleared.<br>The .POS value is cleared.<br>The rung-condition-out is false. |
| Rung-condition-in is true | Internally, the instruction uses a FAL instruction to calculate the average:<br>Expression = standard deviation calculation<br>Mode = ALL |
| Postscan | N/A. |

### Affects Math Status Flags

Yes

### Major/Minor Faults

A major fault will occur if:
| Fault type | Fault code | — |
|---|---|---|
| .POS < 0 or .LEN < 0 | 4 | 21 |

_(Leftmost column header not documented on page; rows list condition | fault type | fault code.)_

Dimension to vary > number of dimensions
4
20
See Common Attributes for operand-related faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `STD(Array, Dimension to vary, Destination, Control, Length, Position)`
Pseudo-operands: see the note under Operands (PRE/ACC-style pseudo-operands map to structure members).
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### Related / reference pages (compact index)

### FSC — All Mode Flow Chart-FSC

- (no summary)
- Full page text: `docs\raw-help\array-file-misc-instructions\all-mode-flow-chart-fsc.txt`

### TAG — Array Tag

- When you enter an array tag, make sure to specify the first element of the array to manipulate.
- Full page text: `docs\raw-help\array-file-misc-instructions\array-tag.txt`

### FSC — Incremental Mode Flow Chart-FSC

- (no summary)
- Full page text: `docs\raw-help\array-file-misc-instructions\incremental-mode-flow-chart-fsc.txt`

### MODE — Incremental Mode

- Incremental mode manipulates one element of the array each time the instruction’s rung-condition-in goes from false to true.
- Full page text: `docs\raw-help\array-file-misc-instructions\incremental-mode.txt`

### FSC — Numeric Mode Flow Chart-FSC

- (no summary)
- Full page text: `docs\raw-help\array-file-misc-instructions\numeric-mode-flow-chart-fsc.txt`

### MODE — Numerical Mode

- Numerical mode distributes the array operation over a number of scans.
- Full page text: `docs\raw-help\array-file-misc-instructions\numerical-mode.txt`

### DEVIATION — Standard Deviation

- The standard deviation is calculated according to this formula:
- Full page text: `docs\raw-help\array-file-misc-instructions\standard-deviation.txt`

