# Array (File)/Shift Instructions

Use the array (file)/shift instructions to modify the location of data within arrays.

## BSL — Bit Shift Left (BSL)

- **Category:** Array (File)/Shift Instructions
- **Languages:** Ladder Diagram
- **Source:** docs\raw-help\array--file--shift-instructions\bit-shift-left--bsl-.txt

### Operands

**Ladder Diagram**
| Operand | Type | Format | Description |
|---|---|---|---|
| Array | DINT ARRAY | tag | Array to modify<br>specify the first element where to begin the shift |
| Control | CONTROL | tag | Control structure for the operation |
| Source Bit | BOOL | tag | Bit to shift into the vacated position. |
| Length | DINT | immediate | Number of bits in the array to shift |

Required/Default values: (not documented on page)

### Structure members / status bits

**CONTROL Structure**
| Mnemonic | Data Type | Description |
|---|---|---|
| .EN | BOOL | The enable bit indicates the BSL instruction is enabled. |
| .DN | BOOL | The done bit is set to indicate that bits shifted one position to the left. |
| .UL | BOOL | The unload bit is the instruction’s output. The .UL bit stores the status of the bit that was shifted out of the range of bits. |
| .ER | BOOL | The error bit is set when .LEN < 0. |
| .LEN | DINT | The length specifies the number of array bits to shift. |

### Description

(not documented on page)

### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | The .EN bit is cleared to false.<br>The .DN bit is cleared to false.<br>The .ER bit is cleared to false.<br>The .POS value is cleared |
| Rung-condition-in is false | The .EN bit is cleared to false.<br>The .DN bit is cleared to false.<br>The .ER bit is cleared to false.<br>The .POS value is cleared. |
| Rung-condition-in is true | See BSL Flow Chart (True). |
| Postscan | N/A |

BSL Flow Chart (True)
### Affects Math Status Flags

No

### Major/Minor Faults

A Major Fault Occurs If
| Fault Type | Fault Code | — |
|---|---|---|

The LEN exceeds the size of the array
4
20
See Common Attributes for operand related faults.
### Example 1

When enabled, the BSL instruction starts at bit 0 in array_dint[0]. The instruction unloads array_dint[0].9 into the .UL bit, shifts the remaining bits, and loads input_1 into array_dint[0].0. The remaining bits (10-31) are invalid.
Ladder Diagram
Example 2:
When enabled, the BSL instruction starts at bit 0 in array_dint[0]. The instruction unloads array_dint[1].25 into the .UL bit, shifts the remaining bits, and loads input_1 into array_dint[0].0. The remaining bits (31-26 in array_dint[1]) are invalid.

### L5K / ladder text form

Operand order (L5K-style positional form): `BSL(Array, Control, Source Bit, Length)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## BSR — Bit Shift Right (BSR)

- **Category:** Array (File)/Shift Instructions
- **Languages:** Ladder Diagram
- **Source:** docs\raw-help\array--file--shift-instructions\bit-shift-right--bsr-.txt

### Operands

There are data conversion rules for mixed data types within an instruction. See Data Conversion.
**Ladder Diagram**
| Operand | Data Type | Format | Description |
|---|---|---|---|
| Array | DINT ARRAY | tag | Array to modify<br>specify the first element to be shifted. |
| Control | CONTROL | tag | Control structure for the operation |
| Source Bit | BOOL | tag | Bit to load into the vacated position. |
| Length | DINT | immediate | Number of bits in the array to shift |

Required/Default values: (not documented on page)

### Structure members / status bits

**CONTROL Structure**
| Mnemonic | Data Type | Description |
|---|---|---|
| .EN | BOOL | The enable bit indicates the BSR instruction is enabled. |
| .DN | BOOL | The done bit is set to indicate that bits shifted one position to the right. |
| .UL | BOOL | The unload bit is the instruction’s output. The .UL bit stores the status of the bit that was shifted out of the range of bits. |
| .ER | BOOL | The error bit is set when .LEN < 0. |
| .LEN | DINT | The length specifies the number of array bits to shift. |

### Description

(not documented on page)

### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | The .EN bit is cleared to false.<br>The .DN bit is cleared to false.<br>The .ER bit is cleared to false.<br>The .POS value is cleared. |
| Rung-condition-in is false | The .EN bit is cleared to false.<br>The .DN bit is cleared to false.<br>The .ER bit is cleared to false.<br>The .POS value is cleared. |
| Rung-condition-in is true | See the following BSR Flow Chart (True) |
| Postscan | N/A |

BSR Flow Chart (True)
### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Index through arrays for array-indexing faults.
### Example 1

When enabled, the BSR instruction copies array_dint[0].0 to the .UL bit, shifts 0-9 to the right, and loads the input_1 into array_dint[0].9. The remaining bits (10-31) are invalid, which indicates the bits may not be modified.
Ladder Diagram

### Example 2

When enabled, the BSR instruction copies array_dint[0].0 to the .UL bit, shifts 0-9 to the right, and loads the input_1 into array_dint[1].25.. The remaining bits (31-26 in dint_array[1]) are invalid, which indicates that the bits may not be modified. Note how array_dint[1].0 shifts across words into array_dint[0].31.
Ladder Diagram

### L5K / ladder text form

Operand order (L5K-style positional form): `BSR(Array, Control, Source Bit, Length)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## FFL — FIFO Load (FFL)

- **Category:** Array (File)/Shift Instructions
- **Languages:** Ladder Diagram
- **Source:** docs\raw-help\array--file--shift-instructions\fifo-load--ffl-.txt

### Operands

Conversion only occurs if the type of the source operand does not match the type of the FIFO.
**Ladder Diagram**
| Operand | Type | Format | Description |
|---|---|---|---|
| Source | SINT<br>INT<br>DINT<br>REAL<br>String type<br>structure | immediate<br>tag | Data to be stored in the FIFO |
| FIFO | SINT<br>INT<br>DINT<br>REAL<br>String type<br>structure | array tag | FIFO to modify<br>Specify the first element of the FIFO |
| Control | CONTROL | tag | Control structure for the operation<br>Typically use the same CONTROL as the associated FFU |
| Length | DINT | immediate | Maximum number of elements the FIFO can hold at one time |
| Position | DINT | immediate | Next location in the FIFO where the instruction loads data<br>initial value is typically 0 |

Required/Default values: (not documented on page)

### Structure members / status bits

**CONTROL Structure**
| Mnemonic | Data Type | Description |
|---|---|---|
| .EN | BOOL | The enable bit indicates the FFL instruction is enabled. |
| .DN | BOOL | The done bit is set to indicate that the FIFO is full. The .DN bit inhibits loading the FIFO until .POS < .LEN. |
| .EM | BOOL | The empty bit indicates the FIFO is empty. If .LEN is < or = to 0 or .POS < 0, the .EM bit and .DN bits are set. |
| .LEN | DINT | The length word specifies the maximum number of elements in the FIFO. |
| .POS | DINT | The position word identifies the location in the FIFO where the instruction loads the next value. |

### Description

(not documented on page)

### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | See the FFL Flow Chart (Prescan). |
| Rung-condition-in is false | See FFL Flow Chart (False) |
| Rung-condition-in is true | See FFL Flow Chart (True) |
| Postscan | N/A<br>FFL Flow Chart (Prescan) |

FFL Flow Chart (False)
FFL Flow Chart (True)
### Affects Math Status Flags

No

### Major/Minor Faults

A major fault will occur if:
| Fault Type | Fault Code | — |
|---|---|---|

The (starting element + .POS) is past the end of FIFO array
4
20
See Common Attributes for operand-related faults.
### Example 1

Ladder Diagram

### Example 2

Source array is STRING array or Structure array.
Ladder Diagram

### Example 3

Data type of source mismatch data type of FIFO array.
Ladder Diagram

### L5K / ladder text form

Operand order (L5K-style positional form): `FFL(Source, FIFO, Control, Length, Position)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## FFU — FIFO Unload (FFU)

- **Category:** Array (File)/Shift Instructions
- **Languages:** Ladder Diagram
- **Source:** docs\raw-help\array--file--shift-instructions\fifo-unload--ffu-.txt

### Operands

There are data conversion rules for mixed data types within an instruction.
**Ladder Diagram**
| Operand | Type | Format | Description |
|---|---|---|---|
| FIFO | SINT<br>INT<br>DINT<br>REAL<br>String type<br>structure | array tag | FIFO to modify<br>Specify the first element of the FIFO<br>Do Not use CONTROL.POS in the subscript |
| Destination | SINT<br>INT<br>DINT<br>REAL<br>String type<br>structure | tag | Value unloaded from the FIFO. |
| Control | CONTROL | tag | Control structure for the operation<br>typically use the same CONTROL as the associated FFL |
| Length | DINT | immediate | Maximum number of elements the FIFO can hold at one time |
| Position | DINT | immediate | Next location in the FIFO where the instruction loads data<br>initial value is typically 0 |

Required/Default values: (not documented on page)

### Structure members / status bits

**CONTROL Structure**
| Mnemonic | Data Type | Description |
|---|---|---|
| .EU | BOOL | The enable unload bit indicates the FFU instruction is enabled. The .EU bit is set to prevent a false unload when the prescan begins. |
| .DN | BOOL | The done bit is set to indicate that the FIFO is full (.POS = .LEN). |
| .EM | BOOL | The empty bit indicates the FIFO is empty. If .LEN is , or = to 0 or .POS < 0, the .EM bit and .DN bits are set. |
| .LEN | DINT | The length specifies the maximum number of elements in the FIFO. |
| .POS | DINT | The position identifies the end of the data that has been loaded into the FIFO. |

### Description

(not documented on page)

### Execution

**Ladder Diagram**
| Condition / State | Action Taken |
|---|---|
| Prescan | See FFU Flow Chart (Prescan). |
| Rung-condition-in is false | See FFL Flow Chart (False). |
| Rung-condition-in is true | See FFU Flow Chart (True) |
| Postscan | N/A<br>FFU Flow Chart (Prescan) |

FFL Flow Chart (False)
FFU Flow Chart (True)
### Affects Math Status Flags

No

### Major/Minor Faults

A major fault will occur if:
| Fault Type | Fault Code | — |
|---|---|---|

The specified Length is past the end of FIFO array
4
20
See Common Attributes for operand-related faults.
### Example 1

Ladder Diagram

### Example 2

Destination array is STRING array or Structure array
Ladder Diagram

### Example 3

Data type of FIFO source array mismatch data type of destination array
Ladder Diagram

### L5K / ladder text form

Operand order (L5K-style positional form): `FFU(FIFO, Destination, Control, Length, Position)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## LFL — LIFO Load (LFL)

- **Category:** Array (File)/Shift Instructions
- **Languages:** Ladder Diagram
- **Source:** docs\raw-help\array--file--shift-instructions\lifo-load--lfl-.txt

### Operands

There are data conversion rules for mixed data types within an instruction.
**Ladder Diagram**
| Operand | Type | Format | Description |
|---|---|---|---|
| Source | SINT<br>INT<br>DINT<br>REAL<br>String type<br>structure | immediate<br>tag | Data to be stored in the LIFO. |
| LIFO | SINT<br>INT<br>DINT<br>REAL<br>String type<br>structure | array tag | LIFO to modify<br>Specify the first element of the LIFO |
| Control | CONTROL | tag | Control structure for the operation<br>Typically use the same CONTROL as the associated LFU |
| Length | DINT | immediate | Maximum number of elements the LIFO can hold at one time |
| Position | DINT | immediate | Next location in the LIFO where the instruction loads data<br>Initial value is typically 0 |

Required/Default values: (not documented on page)

### Structure members / status bits

**CONTROL Structure**
| Mnemonic | Data Type | Description |
|---|---|---|
| .EN | BOOL | The enable bit indicates the LFL instruction is enabled. |
| .DN | BOOL | The done bit is set to indicate that the LIFO is full (.POS = .LEN). The .DN bit inhibits loading the LIFO until .POS < .LEN. |
| .EM | BOOL | The empty bit indicates the LIFO is empty. If .LEN < or = to 0 or .POS < 0, the .EM bit and .DN bits are set. |
| .LEN | DINT | The length specifies the maximum number of elements the LIFO can hold at one time. |
| .POS | DINT | The position identifies the location in the LIFO where the instruction will load the next value. |

### Description

(not documented on page)

### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | See LFL Flow Chart (Prescan) |
| Rung-condition-in is false | See LFL Flow Chart (False) |
| Rung-condition-in is true | See LFL Flow Chart (True) |
| Postscan | N/A.<br>LFL Flow Chart (Prescan) |

LFL Flow Chart (False)
LFL Flow Chart (True)
### Affects Math Status Flags

No

### Major/Minor Faults

A major fault will occur if:
| Fault Type | Fault Code | — |
|---|---|---|

If (starting element + .POS) is past the end of LIFO array
4
20
See Common Attributes for operand-related faults.
### Example 1

Ladder Diagram

### Example 2

Source array is STRING array or Structure array.
Ladder Diagram

### Example 3

Data type of source mismatch data type of LIFO array.
Ladder Diagram

### L5K / ladder text form

Operand order (L5K-style positional form): `LFL(Source, LIFO, Control, Length, Position)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## LFU — LIFO Unload (LFU)

- **Category:** Array (File)/Shift Instructions
- **Languages:** Ladder Diagram
- **Source:** docs\raw-help\array--file--shift-instructions\lifo-unload--lfu-.txt

### Operands

There are data conversion rules for mixed data types within an instruction.
**Ladder Diagram**
| Operand | Type | Format | Description |
|---|---|---|---|
| LIFO | SINT<br>INT<br>DINT<br>REAL<br>String type<br>structure | array tag | LIFO to modify<br>Specify the first element of the LIFO<br>Not use CONTROL.POS in the subscript |
| Destination | SINT<br>INT<br>DINT<br>REAL<br>String type<br>structure | tag | Value unloaded from the LIFO. |
| Control | CONTROL | tag | Control structure for the operation<br>Typically use the same CONTROL as the associated LFL. |
| Length | DINT | immediate | Maximum number of elements the LIFO can hold at one time |
| Position | DINT | immediate | Next location in the LIFO where the instruction unloads data<br>Initial value is typically 0 |

Required/Default values: (not documented on page)

### Structure members / status bits

**CONTROL Structure**
| Mnemonic | Data Type | Description |
|---|---|---|
| .EU | BOOL | The enable bit indicates the LFU instruction is enabled. |
| .DN | BOOL | The done bit is set to indicate that the LIFO is full (.POS = .LEN). |
| .EM | BOOL | The empty bit indicates the LIFO is empty. If .LEN < or = to 0 or .POS < 0, both the .EM bit and .DN bit are set. |
| .LEN | DINT | The length specifies the maximum number of elements the LIFO can hold at one time. |
| .POS | DINT | The position identifies the end of the data that has been loaded into the LIFO. |

### Description

(not documented on page)

### Execution

All conditions occur only during Normal Scan mode
**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | See LFU Flow Chart (Prescan) |
| Rung-condition-in is false | See LFU Flow Chart (False) |
| Rung-condition-in is true | See LFU Flow Chart (True) |
| Postscan | N/A<br>LFU Flow Chart (Prescan) |

LFU Flow Chart (False)
LFU Flow Chart (True)
### Affects Math Status Flags

No

### Major/Minor Faults

A major fault will occur if:
| Fault Type | Fault Code | — |
|---|---|---|

If the specified Length is past the end of LIFO array
4
20
See Common Attributes for operand-related faults.
### Example 1

Ladder Diagram

### Example 2

Destination array is STRING array or Structure array
Ladder Diagram

### Example 3

Data type of LIFO source array mismatch data type of destination array
Ladder Diagram

### L5K / ladder text form

Operand order (L5K-style positional form): `LFU(LIFO, Destination, Control, Length, Position)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

