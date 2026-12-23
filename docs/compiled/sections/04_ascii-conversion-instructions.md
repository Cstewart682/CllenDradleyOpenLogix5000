# ASCII Conversion Instructions

Use the ASCII conversion instructions to convert data to or from strings of ASCII characters.

## DTOS — DINT to String-DTOS

- **Category:** ASCII Conversion Instructions
- **Languages:** Ladder Diagram, Structured Text (NOT available in: Function Block)
- **Source:** docs\raw-help\ascii-conversion-instructions\dint-to-string-dtos.txt
- **Applies to:** This information applies to the CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

Ladder Diagram and Structured Text
| Operand | Type | Format | Description | Notes |
|---|---|---|---|---|
| Source | SINT<br>INT<br>DINT<br>REAL | Tag | The tag that contains the value | If the Source is a REAL, the instruction converts it to a DINT value. |
| Destination | String type | Tag | The tag to store the integer value | String types are:<br>default STRING data type<br>any new string type you create |

Required/Default values: (not documented on page)

### Description

The DTOS instruction converts the Source to a string of ASCII characters and places the result in the Destination.

### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | N/A |
| Rung-condition-in is true | The instruction executes. |
| Postscan | N/A |

**Structured Text**
| Condition | Action |
|---|---|
| Prescan | See Prescan in the preceding Ladder Diagram table |
| Normal execution | See rung-condition-in is true in the preceding Ladder Diagram table. |
| Postscan | See Postscan in the preceding Ladder Diagram table |

### Affects Math Status Flags

No

### Major/Minor Faults

Type
Code
Cause
Recovery Method
4
51
The LEN value of the string tag is greater than the DATA size of the string tag.
Check that no instruction is writing to the LEN member of the string type tag.
In the LEN value, enter the number of characters that the string contains.
4
52
The output string is larger than the destination.
Create a new string type that is large enough for the output string. Use the new string type as the data type for the destination.
See Common Attributes for operand-related faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `DTOS(Source, Destination)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## LOWER — Lower Case-LOWER

- **Category:** ASCII Conversion Instructions
- **Languages:** Ladder Diagram, Structured Text (NOT available in: Function Block)
- **Source:** docs\raw-help\ascii-conversion-instructions\lower-case-lower.txt
- **Applies to:** This information applies to the CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

Ladder Diagram and Structured Text
| Operand | Type | Format | Description |
|---|---|---|---|
| Source | String | Tag | The tag that contains the characters you want to convert to lower case |
| Destination | String | Tag | The tag to store the characters in lower case<br>See Structured Text for more information on the syntax of expressions within structured text. |

Required/Default values: (not documented on page)

### Description

The LOWER instruction converts all the letters in the Source to lower case, and places the result in the Destination.
ASCII characters are case-sensitive. Upper case A ($41) is not equal to lower case a ($61).
If operators directly enter ASCII characters, convert the characters to all upper case or lower case before you compare them.
Any characters in the Source string that are not letters remain unchanged.

### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | N/A |
| Rung-condition-in is true | The instruction executes. |
| Postscan | N/A |

**Structured Text**
| Condition | Action |
|---|---|
| Prescan | See Prescan in the preceding Ladder Diagram table |
| Normal execution | See rung-condition-in is true in the preceding Ladder Diagram table. |
| Postscan | See Postscan in the preceding Ladder Diagram table |

### Affects Math Status Flags

No

### Major/Minor Faults

Type
Code
Cause
Recovery Method
4
51
The LEN value of the string tag is greater than the DATA size of the string tag.
Check that no instruction is writing to the LEN member of the string type tag.
In the LEN value, enter the number of characters that the string contains.
4
52
The output string is larger than the destination
Create a new string type that is large enough for the output string. Use the new string type as the data type for the destination.
### L5K / ladder text form

Operand order (L5K-style positional form): `LOWER(Source, Destination)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## RTOS — REAL to String (RTOS)

- **Category:** ASCII Conversion Instructions
- **Languages:** Ladder Diagram, Structured Text (NOT available in: Function Block)
- **Source:** docs\raw-help\ascii-conversion-instructions\real-to-string-rtos.txt

### Operands

Ladder Diagram and Structured Text
| Operand | Type | Format | Description | Notes |
|---|---|---|---|---|
| Source | REAL | Tag | The tag that contains the REAL value |  |
| Destination | String type | Tag | The tag to store the ASCII value | String types are:<br>Default STRING data type<br>Any new string type you create<br>See Structured Text Syntax for more information on the syntax of expressions. |

Required/Default values: (not documented on page)

### Description

The RTOS instruction converts the Source to a string of ASCII characters and places the result in the Destination.

### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | N/A |
| Rung-condition-in is true | The instruction executes. |
| Postscan | N/A |

**Structured Text**
| Condition | Action |
|---|---|
| Prescan | See Prescan in the preceding Ladder Diagram table |
| Normal execution | See rung-condition-in is true in the preceding Ladder Diagram table. |
| Postscan | See Postscan in the preceding Ladder Diagram table |

### Affects Math Status Flags

No

### Major/Minor Faults

Type
Code
Cause
Recovery Method
4
52
The output string is larger than the destination
Create a new string type that is large enough for the output string. Use the new string type as the data type for the destination.
See Common Attributes for operand-related faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `RTOS(Source, Destination)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## STOD — String to DINT (STOD)

- **Category:** ASCII Conversion Instructions
- **Languages:** Ladder Diagram, Structured Text (NOT available in: Function Block)
- **Source:** docs\raw-help\ascii-conversion-instructions\string-to-dint-stod.txt
- **Applies to:** This information applies to the CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

There are data conversion rules for mixed data types within an instructions. See Data Conversion.
Ladder Diagram and Structured Text
| Operand | Type | Format | Description | Notes |
|---|---|---|---|---|
| Source | String type | Tag | The tag that contains the value in ASCII | String types are:<br>Default STRING data type<br>Any new string type you create |
| Destination | SINT<br>INT<br>DINT | Tag | The tag to store the integer value | If the Source value is a floating-point number, the instruction converts only the non-fractional part of the number (regardless of the destination data type).<br>See Structured Text Syntax for more information on the syntax of expressions. |

Required/Default values: (not documented on page)

### Description

The STOD instruction converts the Source to an integer and places the result in the Destination.
The instruction converts positive and negative numbers.
If the Source string contains non-numeric characters, the STOD converts the first set of contiguous numbers:
The instruction skips any initial control or non-numeric characters, except the minus sign in front of a number.
If the string contains multiple groups of numbers that are separated by delimiters (e.g., /), the instruction converts only the first group of numbers.

### Execution

**Ladder Diagram**
| Condition | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | N/A |
| Rung-condition-in is true | The instruction executes.<br>Destination is cleared<br>The instruction converts the Source. |
| Postscan | N/A |

**Structured Text**
| Condition | Action |
|---|---|
| Prescan | See Prescan in the preceding Ladder Diagram table |
| Normal execution | See rung-condition-in is true in the preceding Ladder Diagram table. |
| Postscan | See Postscan in the preceding Ladder Diagram table |

### Major/Minor Faults

Type
Code
Cause
Recovery Method
4
51
The LEN value of the string tag is greater than the DATA size of the string tag.
Check that no instruction is writing to the LEN member of the string type tag.
In the LEN value, enter the number of characters that the string contains.
4
53
The output number is beyond the limits of the destination data type.
Reduce the size of the ASCII value, or
Use a larger data type for the destination
See Common Attributes for operand-related faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `STOD(Source, Destination)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## STOR — String to REAL (STOR)

- **Category:** ASCII Conversion Instructions
- **Languages:** Ladder Diagram, Structured Text (NOT available in: Function Block)
- **Source:** docs\raw-help\ascii-conversion-instructions\string-to-real-stor.txt
- **Applies to:** This information applies to the CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

There are data conversion rules for mixed data types within an instructions. See Data Conversion.
Ladder Diagram and Structured Text
| Operand | Type | Format | Description | Notes |
|---|---|---|---|---|
| Source | String type | tag | The tag that contains the value in ASCII | String types are:<br>Default STRING data type<br>Any new string type you create |
| Destination | REAL | tag | The tag to store the REAL value | Structured Text for more information on the syntax of expressions within structured text. |

Required/Default values: (not documented on page)

### Description

The STOR instruction converts the Source to a REAL value and places the result in the Destination.
The instruction converts positive and negative numbers.
If the Source string contains non-numeric characters, the STOR converts the first set of contiguous numbers, including the decimal point [.].
The instruction skips any initial control or non-numeric characters (except the minus sign in front of a number).
If the string contains multiple groups of numbers that are separated by delimiters (e.g., /), the instruction converts only the first group of numbers.

### Execution

**Ladder Diagram**
| Condition | Ladder Diagram Action |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | N/A |
| Rung-condition-in is true | The instruction executes. |
| Postscan | N/A |

**Structured Text**
| Condition | Action |
|---|---|
| Prescan | See Prescan in the preceding Ladder Diagram table |
| Normal execution | See rung-condition-in is true in the preceding Ladder Diagram table. |
| Postscan | See Postscan in the preceding Ladder Diagram table |

### Major/Minor Faults

Type
Code
Cause
Recovery Method
4
51
The LEN value of the string tag is greater than the DATA size of the string tag.
Check that no instruction is writing to the LEN member of the string type tag.
In the LEN value, enter the number of characters that the string contains.
4
53
The output number is beyond the limits of the destination data type.
Reduce the size of the ASCII value, or
Use a larger data type for the destination
See Common Attributes for operand-related faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `STOR(Source, Destination)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## UPPER — Upper Case (UPPER)

- **Category:** ASCII Conversion Instructions
- **Languages:** Ladder Diagram, Structured Text (NOT available in: Function Block)
- **Source:** docs\raw-help\ascii-conversion-instructions\upper-case-upper.txt
- **Applies to:** This information applies to the CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

Ladder Diagram and Structured Text
| Operand | Type | Format | Description |
|---|---|---|---|
| Source | String | tag | Tag that contains the characters you want to convert to upper case |
| Destination | String | tag | Tag to store the characters in upper case<br>See Structured Text for more information on the syntax of expressions within structured text. |

Required/Default values: (not documented on page)

### Description

The UPPER instruction converts all the letters in the Source to upper case, and places the result in the Destination.
ASCII characters are case-sensitive. Upper case A ($41) is not equal to lower case a ($61).
If operators directly enter ASCII characters, convert the characters to all upper case or lower case before you compare them.
Any characters in the Source string that are not letters remain unchanged.

### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | N/A |
| Rung-condition-in is true | The instruction executes. |
| Postscan | N/A |

**Structured Text**
| Condition | Action |
|---|---|
| Prescan | See Prescan in the preceding Ladder Diagram table |
| Normal execution | See rung-condition-in is true in the preceding Ladder Diagram table. |
| Postscan | See Postscan in the preceding Ladder Diagram table |

### Affects Math Status Flags

No

### Major/Minor Faults

Type
Code
Cause
Recovery Method
4
51
The LEN value of the string tag is greater than the DATA size of the string tag.
Check that no instruction is writing to the LEN member of the string type tag.
In the LEN value, enter the number of characters that the string contains.
4
52
The output string is larger than the destination
Create a new string type that is large enough for the output string. Use the new string type as the data type for the destination.
### L5K / ladder text form

Operand order (L5K-style positional form): `UPPER(Source, Destination)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

