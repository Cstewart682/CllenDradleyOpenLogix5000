# Bit Instructions

Use the bit (relay-type) instructions to monitor and control the status of bits, such as input bits or timer-control word bits.

## ONS — One Shot (ONS)

- **Category:** Bit Instructions
- **Languages:** Ladder Diagram
- **Source:** docs\raw-help\bit-instructions1\one-shot--ons-1.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten
Members of a structure operand are overwritten
Except when specified, structure operands are shared by multiple instructions.
**Ladder Diagram**
| Operand | Data Type | Format | Description |
|---|---|---|---|
| Storage bit | BOOL | tag | Internal storage bit.<br>Retains the rung-condition-in from the last time the instruction was executed.<br>There are various operand addressing modes possible for the storage bit, see Bit Addressing for examples. |

Required/Default values: (not documented on page)

### Description

(not documented on page)

### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | The storage bit is set to true to prevent an invalid trigger during the first scan. |
| Rung-condition-in is false | The storage bit is cleared to false, rung-condition-out is cleared to false. |
| Rung-condition-in is true | See ONS Flow Chart (True). |
| Postscan | N/A |

ONS Flow Chart (True)
### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Index through arrays for array-indexing faults.
### Example

Ladder Diagram
In this example, the sum increments each time limit_switch_1 goes from false to true.

### L5K / ladder text form

Operand order (L5K-style positional form): `ONS(Storage bit)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## OSF — One Shot Falling (OSF)

- **Category:** Bit Instructions
- **Languages:** Ladder Diagram
- **Source:** docs\raw-help\bit-instructions1\one-shot-falling--osf-1.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten
Members of a structure operand are overwritten
Except when specified, structure operands are shared by multiple instructions.
**Ladder Diagram**
| Operand | Data Type | Format | Description |
|---|---|---|---|
| Storage Bit | BOOL | tag | Stores the rung-condition-in from when the instruction was last executed.<br>There are various operand addressing modes possible for the storage bit, see Bit Addressing for examples. |
| Output Bit | BOOL | tag | Bit to be modified. |

Required/Default values: (not documented on page)

### Description

(not documented on page)

### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | The storage bit is cleared to false to prevent an invalid trigger during the first program scan.<br>The output bit is cleared to false. |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in.<br>See OSF Flow Chart (False). |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in.<br>The storage bit is set to true.<br>The output bit is cleared to false. |
| Postscan | N/A |

OSF Flow Chart (False)
### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Index through arrays for array-indexing faults.
### Example

Ladder Diagram
This example shows how an OSF can be used to make one or more instructions edge-triggered. Each time Limit_Switch_01 transitions from true to false the OSF will set Output_bit_02 to true. Any instruction conditioned by Output_bit_02 will be enabled and, since Output_bit_02 is only true for one scan, will execute once per transition.

### L5K / ladder text form

Operand order (L5K-style positional form): `OSF(Storage Bit, Output Bit)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## OSFI — One Shot Falling with Input (OSFI)

- **Category:** Bit Instructions
- **Languages:** Function Block, Structured Text (NOT available in: Ladder Diagram)
- **Source:** docs\raw-help\bit-instructions1\osfi.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

**Structured Text**
| Operand | Type | Format | Description |
|---|---|---|---|
| OSFI tag | FBD_ONESHOT | Structure | OSFI structure<br>See Structured Text Syntax for operand-related faults |

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| OSFI tag | FBD_ONESHOT | Structure | OSFI structure |

Required/Default values: (not documented on page)

### Description

If InputBit is false, and it was true the last time the instruction was scanned then OutputBit will be set, otherwise OutputBit will be cleared.

### Execution

**Function Block**
| Condition / State | Action Taken |
|---|---|
| Prescan | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is false | EnableIn and EnableOut bits are cleared to false. |
| Tag.EnableIn is true | EnableIn and EnableOut bits are set to true.<br>The instruction executes |
| Instruction first run | N/A |
| Instruction first scan | Previous InputBit history is cleared to require a True to False transition of InputBit. |
| Postscan | EnableIn and EnableOut bits are cleared to false. |

**Structured Text**
| Condition / State | Action Taken |
|---|---|
| Prescan | See Prescan in the Function Block table. |
| Normal execution | See Tag.EnableIn is true in the Function Block table. |
| Postscan | See Postscan in the Function Block table. |

### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `OSFI(OSFI tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## OSR — One Shot Rising (OSR)

- **Category:** Bit Instructions
- **Languages:** Ladder Diagram
- **Source:** docs\raw-help\bit-instructions1\one-shot-rising--osr-1.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten
Members of a structure operand are overwritten
Except when specified, structure operands are shared by multiple instructions.
**Ladder Diagram**
| Operand | Data Type | Format | Description |
|---|---|---|---|
| Storage Bit | BOOL | tag | Stores the rung-condition-in from when the instruction was last executed.<br>There are various operand addressing modes possible for the storage bit, see Bit Addressing for examples. |
| Output Bit | BOOL | tag | Bit to be modified. |

Required/Default values: (not documented on page)

### Description

(not documented on page)

### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | The storage bit is set to true to prevent an invalid trigger during the first program scan.<br>The output bit is cleared to false. |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in<br>The storage bit is cleared to false.<br>The output bit is cleared to false. |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in<br>See OSR Flow Chart (True). |
| Postscan | N/A |

OSR Flow Chart (True)
### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Index through arrays for array-indexing faults.
### Example

Ladder Diagram
This example shows how an OSR can be used to make one or more instructions edge-triggered. Each time Limit_Switch_01 transitions from false to true the OSR will set Output_bit_02 to true. Any instruction conditioned by Output_bit_02 will be enabled and, since Output_bit_02 is only true for one scan, will execute once per transition.

### L5K / ladder text form

Operand order (L5K-style positional form): `OSR(Storage Bit, Output Bit)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## OSRI — One Shot Rising with Input (OSRI)

- **Category:** Bit Instructions
- **Languages:** Function Block, Structured Text (NOT available in: Ladder Diagram)
- **Source:** docs\raw-help\bit-instructions1\osri.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

**Structured Text**
| Operand | Type | Format | Description |
|---|---|---|---|
| OSRI tag | FBD_ONESHOT | Structure | OSRI structure |

**Function Block**
| Operand | Type | Format | Description |
|---|---|---|---|
| OSRI tag | FBD_ONESHOT | Structure | OSRI structure |

Required/Default values: (not documented on page)

### Description

If InputBit is true, and it was false the last time the instruction was scanned then OutputBit will be set, otherwise OutputBit will be cleared.

### Execution

**Function Block**
| Condition/State | Action Taken |
|---|---|
| Prescan | EnableIn and EnableOut bits are cleared to false. |
| Tag.Enable-in is false | EnableIn and EnableOut bits are cleared to false. |
| Tag.Enable-in is true | EnableIn and EnableOut bits are set to true.<br>The instruction executes. |
| Instruction first run | N/A |
| Instruction first scan | Previous InputBit history is set to require a False to True transition of InputBit. |
| Postscan | EnableIn and EnableOut bits are cleared to false. |

**Structured Text**
| Condition/State | Action Taken |
|---|---|
| Prescan | See Prescan in the Function Block table. |
| Normal execution | See Tag.EnableIn is true in the Function Block table. |
| Postscan | See Postscan in the Function Block table |

### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `OSRI(OSRI tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## OTE — Output Energize (OTE)

- **Category:** Bit Instructions
- **Languages:** Ladder Diagram
- **Source:** docs\raw-help\bit-instructions1\output-energize--ote-11.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten
Members of a structure operand are overwritten
Except when specified, structure operands are shared by multiple instructions.
**Ladder Diagram**
| Operand | Data Type | Format | Description |
|---|---|---|---|
| Data bit | BOOL | tag | Bit to be modified. There are various operand addressing modes possible for the data bit, see Bit Addressing for examples. |

Required/Default values: (not documented on page)

### Description

(not documented on page)

### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | The data bit is cleared to false |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in.<br>The data bit is cleared to false |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in.<br>The data bit is set to true. |
| Postscan | The data bit is cleared to false. |

### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Index through arrays for array-indexing faults.
### Example

Ladder Diagram
When switch is true, the OTE instruction sets Light_01 to true. When switch is false, the OTE instruction clears Light_01 to false.

### L5K / ladder text form

Operand order (L5K-style positional form): `OTE(Data bit)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## OTL — Output Latch (OTL)

- **Category:** Bit Instructions
- **Languages:** Ladder Diagram
- **Source:** docs\raw-help\bit-instructions1\output-latch--otl-1.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten
Members of a structure operand are overwritten
Except when specified, structure operands are shared by multiple instructions.
**Ladder Diagram**
| Operand | Data Type | Format | Description |
|---|---|---|---|
| Data bit | BOOL | tag | Bit to be modified. There are various operand addressing modes possible for the data bit, see Bit Addressing for examples. |

Required/Default values: (not documented on page)

### Description

(not documented on page)

### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in. |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in.<br>The data bit is set to true. |
| Postscan | N/A |

### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Index through arrays for array-indexing faults.
If the operand is an indirect array reference and the subscript is out of range, then the controller does not generate a major fault when the OTL instruction is false.
### Example

Ladder Diagram
When enabled, the OTL instruction turns the light on.

### L5K / ladder text form

Operand order (L5K-style positional form): `OTL(Data bit)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## OTU — Output Unlatch (OTU)

- **Category:** Bit Instructions
- **Languages:** Ladder Diagram
- **Source:** docs\raw-help\bit-instructions1\output-unlatch--otu-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten
Members of a structure operand are overwritten
Except when specified, structure operands are shared by multiple instructions.
**Ladder Diagram**
| Operand | Data Type | Format | Description |
|---|---|---|---|
| Data bit | BOOL | tag | Bit to be modified. There are various operand addressing modes possible for the data bit, see Bit Addressing for examples. |

Required/Default values: (not documented on page)

### Description

(not documented on page)

### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in. |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in.<br>The data bit is set to true. |
| Postscan | N/A |

### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Index through arrays for array-indexing faults.
If the operand is an indirect array reference and the subscript is out of range, then the controller does not generate a major fault when the OTL instruction is false.
### Example

Ladder Diagram
When enabled, the OTL instruction clears Light_02.

### L5K / ladder text form

Operand order (L5K-style positional form): `OTU(Data bit)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## XIC — Examine if Closed (XIC)

- **Category:** Bit Instructions
- **Languages:** Ladder Diagram
- **Source:** docs\raw-help\bit-instructions1\examine-if-closed--xic-1.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

**Ladder Diagram**
| Operand | Data Type | Format | Description |
|---|---|---|---|
| Data bit | BOOL | tag | Bit to be tested. There are various operand addressing modes possible for the data bit, see Bit Addressing for examples. |

Required/Default values: (not documented on page)

### Description

(not documented on page)

### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in |
| Rung-condition-in is true | If DataBit is true, rung-condition-out is set to true.<br>If DataBit is false, rung-condition-out is cleared to false. |
| Postscan | N/A |

### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Index through arrays for array-indexing faults.
### Example 1

Ladder Diagram
If Limit_Switch_1 is true, the next instruction is enabled.

### Example 2

Ladder Diagram
If S:V is true (generated by MOV), the next instruction is enabled.

### Example 3

Ladder Diagram
XIC Access LINT Number
Axis_04 is an AXIS_CIP_DRIVE tag.
Test_Axis_00 is an Alias for Axis_04.
The AXIS_CIP_DRIVE type has a LINT member called CIPAxisFaults.
BusUndervoltageULFault is a bit member of CIPAxisFaults.
Test_Axis_00.BusUndervoltageULFault is bit 34 of CIPAxisFaults. The bit 34 value is 0x400000000.
If Test_Axis_00.BusUndervoltageULFault is true, this enables the next instruction.

### L5K / ladder text form

Operand order (L5K-style positional form): `XIC(Data bit)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## XIO — Examine If Open (XIO)

- **Category:** Bit Instructions
- **Languages:** Ladder Diagram
- **Source:** docs\raw-help\bit-instructions1\examine-if-open--xio-1.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

**Ladder Diagram**
| Operand | Data Type | Format | Description |
|---|---|---|---|
| Data bit | BOOL | tag | Bit to be tested. There are various operand addressing modes possible for the data bit, see Bit Addressingfor examples. |

Required/Default values: (not documented on page)

### Description

(not documented on page)

### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in |
| Rung-condition-in is true | If Data Bit is true, rung-condition-out is cleared to false.<br>If Data Bit is false, rung-condition-out is set to true. |
| Postscan | N/A |

### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Index through arrays for array-indexing faults.
### Example 1

Ladder Diagram
If Limit_Switch_01 is false, the next instruction is enabled.

### Example 2

Ladder Diagram
If S:V is false, this enables the next instruction.

### L5K / ladder text form

Operand order (L5K-style positional form): `XIO(Data bit)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

