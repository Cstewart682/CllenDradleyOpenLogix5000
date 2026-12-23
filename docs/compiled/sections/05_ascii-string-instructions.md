# ASCII String Instructions

Use the ASCII string instructions to modify and create strings of ASCII characters.

## CONCAT — String Concatenate (CONCAT)

- **Category:** ASCII String Instructions
- **Languages:** Ladder Diagram, Structured Text (NOT available in: Function Block)
- **Source:** docs\raw-help\ascii-string-instructions\string-concatenate--concat-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

There are data conversion rules for mixed data types within an instruction. See Data conversions for more information on Data Conversion.
Ladder Diagram and Structured Text
| Operand | Type | Format | Description | Notes |
|---|---|---|---|---|
| Source A | ANY_STRING | tag | Tag that contains the initial characters | String types are:<br>Default STRING data type with maximum 82 length of characters for the string.<br>Any new string type you created with configurable length of characters for the string. |
| Source B | ANY_STRING | tag | Tag that contains the end characters |  |
| Destination | ANY_STRING | tag | Tag to store the result<br>See Structured Text Syntax for more information on the syntax of expressions within structured text. |  |

Required/Default values: (not documented on page)

### Description

The CONCAT instruction combines the characters in Source A with the characters in Source B and places the result in the Destination.
The characters from Source A are first, followed by the characters from Source B.
Unless Source A and the Destination are the same tag, Source A remains unchanged.

### Execution

**Ladder Diagram**
| Condition | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | N/A |
| Rung-condition-in is true | The instruction executes. |
| Postscan | N/A |

**Structured Text**
| Condition | Action Taken |
|---|---|
| Prescan | See Prescan in the Ladder Diagram table. |
| Normal execution | See rung-condition-in is true in the Ladder Diagram table. |
| Postscan | See Postscan in the Ladder Diagram table.<br>Concat String flow chart |

### Affects Math Status Flags

No

### Major/Minor Faults

A minor fault will occur if:
| Fault Type | Fault Code | — |
|---|---|---|
| The LEN value of the string tag is greater than the DATA size of the string tag. | 4 | 51 |

_(Leftmost column header not documented on page; rows list condition | fault type | fault code.)_

The sum length of Source A and Source B is greater than the DATA size of the string tag.
4
51
See Index through arrays for array-indexing faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `CONCAT(Source A, Source B, Destination)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## DELETE — String Delete (DELETE)

- **Category:** ASCII String Instructions
- **Languages:** Ladder Diagram, Structured Text (NOT available in: Function Block)
- **Source:** docs\raw-help\ascii-string-instructions\string-delete--delete-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

There are data conversion rules for mixed data types within an instruction. See Data conversions.
Ladder Diagram and Structured Text
| Operand | Type | Format | Description | Notes |
|---|---|---|---|---|
| Source | ANY_STRING | tag | The tag that contains the string from which you want to delete characters | String types are:<br>default STRING data type with max 82 length of characters for the string.<br>any new string type you created with configurable length of characters for the string. |
| Quantity | SINT<br>INT<br>DINT | immediate<br>tag | The number of characters to delete | The Start plus the Quantity must be less than or equal to the length of the Source plus 1. |
| Start | SINT<br>INT<br>DINT | immediate<br>tag | The position of the first character to delete | Enter a number between 1 and the DATA size of the Source. |
| Destination | String type | tag | The tag to store the result | See Structured Text Syntax for more information on the syntax of expressions within structured text. |

Required/Default values: (not documented on page)

### Description

The DELETE instruction deletes (removes) one or more characters from the Source and places the remaining characters in the Destination.
The Start position and Quantity define the characters to remove.
Unless Source A and the Destination are the same tag, Source A remains unchanged.

### Execution

**Ladder Diagram**
| Condition/State | Action |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | N/A |
| Rung-condition-in is true | The instruction executes. |
| Postscan | N/A |

**Structured Text**
| Condition/State | Action |
|---|---|
| Prescan | See Prescan in the Ladder Diagram table. |
| Normal execution | See rung-condition-in is true in the Ladder Diagram table. |
| Postscan | See Postscan in the Ladder Diagram table. |

### Affects Math Status Flags

No

### Major/Minor Faults

A minor fault will occur if:
| Fault Type | Fault Code | — |
|---|---|---|
| The LEN value of the Source string tag is greater than the DATA size of the Source string tag. | 4 | 51 |
| The length of output string is larger than the DATA size of the destination string tag. | 4 | 52 |

_(Leftmost column header not documented on page; rows list condition | fault type | fault code.)_

The Start or Quantity value is invalid.
4
56
See Common Attributes for operand-related faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `DELETE(Source, Quantity, Start, Destination)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## FIND — Find String (FIND)

- **Category:** ASCII String Instructions
- **Languages:** Ladder Diagram, Structured Text (NOT available in: Function Block)
- **Source:** docs\raw-help\ascii-string-instructions\find-string--find-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

There are data conversion rules for mixed data types within an instruction. See Data conversions.
Ladder Diagram and Structured Text
| Operand | Type | Format | Description | Notes |
|---|---|---|---|---|
| Source | ANY_STRING | Tag | The string to search in | String types are:<br>default STRING data type with max 82 length of characters for the string.<br>any new string type you created with configurable length of characters for the string. |
| Search | ANY_STRING | Tag | The string to find |  |
| Start | SINT<br>INT<br>DINT | Immediate<br>tag | The position in Source to start the search | Enter a number between 1 and the DATA size of the Source. |
| Result | DINT<br>SINT<br>INT | Tag | The position in Source where search string was found | See Structured Text Syntax for more information on the syntax of expressions within structured text. |

Required/Default values: (not documented on page)

### Description

The FIND instruction searches the Source string for the Search string. If the instruction finds the Search string, the Result shows the starting position of the Search string within the Source string. Otherwise the Results is zero.

### Execution

**Ladder Diagram**
| Condition | Action |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | N/A |
| Rung-condition-in is true | The instruction executes. |
| Postscan | N/A |

**Structured Text**
| Condition | Action |
|---|---|
| Prescan | See Prescan in the Ladder Diagram table |
| Normal execution | See Rung-condition-in is true in the Ladder Diagram table. |
| Postscan | See Postscan in the Ladder Diagram table |

### Affects Math Status Flags

No

### Major/Minor Faults

A minor fault will occur if:
| Fault Type | Fault Code | — |
|---|---|---|
| The LEN value of the string tag is greater than the DATA size of the string tag. | 4 | 51 |

_(Leftmost column header not documented on page; rows list condition | fault type | fault code.)_

The Start value is invalid, or
the Source string is empty.
4
56
None specific to this instruction. See Common Attributes for operand related faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `FIND(Source, Search, Start, Result)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## INSERT — Insert String (INSERT)

- **Category:** ASCII String Instructions
- **Languages:** Ladder Diagram, Function Block, Structured Text
- **Source:** docs\raw-help\ascii-string-instructions\insert-string--insert-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

There are data conversion rules for mixed data types within an instruction. See Data conversions. The INSERT instruction uses the following operands.
Ladder Diagram and Structured Text
| Operand | Type | Format | Description | Notes |
|---|---|---|---|---|
| Source A | String type | Tag | String to add the characters to | String types are default STRING data types or any new string types you create |
| Source B | String type | Tag | String containing the characters to add |  |
| Start | SINT<br>DINT | Immediate tag | Position in Source A to add the characters | Enter a number between 1 and the DATA size of the Source. |
| Destination | String type | Tag | String to store the result | See Structured Text Syntax for more information on the syntax of expressions within structured text. |

Required/Default values: (not documented on page)

### Description

The INSERT instruction adds the characters in Source B to a designated position within Source A and places the result in the Destination.
Start defines where in Source A that Source B is added.
Unless Source A and the Destination are the same tag, Source A remains unchanged.

### Execution

**Ladder Diagram**
| Condition | Ladder Diagram Action |
|---|---|
| Prescan | The rung-condition-out is set to false. |
| Rung-condition-in is false | The rung-condition-out is set to false. |
| Rung-condition-in is true | The instruction executes.<br>The rung-condition-out is set to true. |
| Postscan | The rung-condition-out is set to false. |

**Structured Text**
| Condition | Action |
|---|---|
| Prescan | See Prescan in the Ladder Diagram table |
| Normal execution | See rung-condition-in is true in the Ladder Diagram table. |
| Postscan | See Postscan in the Ladder Diagram table |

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
56
The Start or Quantity value is invalid.
Check that the Start value is between 1 and the DATA size of the Source.
### Example

When temp_high is set, the INSERT instruction adds the characters in string_2 to position 2 within string_1 and places the result in string_3.
Ladder Diagram
Structured Text
IF temp_high THEN
INSERT(string_1,string_2,2,string_3);
temp_high := 0;
END_IF;

### L5K / ladder text form

Operand order (L5K-style positional form): `INSERT(Source A, Source B, Start, Destination)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## MID — Middle String (MID)

- **Category:** ASCII String Instructions
- **Languages:** Ladder Diagram, Structured Text (NOT available in: Function Block)
- **Source:** docs\raw-help\ascii-string-instructions\middle-string--mid-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

There are data conversion rules for mixed data types within an instruction. See Data conversions.
Ladder Diagram and Structured Text
| Operand | Type | Format | Description | Notes |
|---|---|---|---|---|
| Source | ANY_STRING | Tag | The string to copy characters from | String types are:<br>default STRING data type with max 82 length of characters for the string.<br>any new string type you created with configurable length of characters for the string. |
| Quantity | SINT<br>INT<br>DINT | Immediate<br>tag | The number of characters to copy | The Start plus the Quantity must be less than or equal to the length size of the Source plus 1. |
| Start | SINT<br>INT<br>DINT | Immediate<br>tag | The position of the first character to copy | Enter a number between 1 and the DATA size of the Source. |
| Destination | ANY_STRING | Tag | The string to copy the characters to | See Structured Text Syntax for more information on the syntax of expressions within structured text. |

Required/Default values: (not documented on page)

### Description

The MID instruction copies a group of characters from the Source and places the result in the Destination.
The Start position and Quantity define the characters to copy.
Unless the Source and the Destination are the same tag, the Source remains unchanged.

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
| Prescan | See Prescan in the Ladder Diagram table |
| Normal execution | See rung-condition-in is true in the Ladder Diagram table. |
| Postscan | See Postscan in the Ladder Diagram table |

### Affects Math Status Flags

No

### Major/Minor Faults

A minor fault will occur if:
| Fault Type | Fault Code | — |
|---|---|---|
| The LEN value of the Source string tag is greater than the DATA size of the Source string tag. | 4 | 51 |
| The length of output string is larger than the DATA size of the destination string tag. | 4 | 52 |
| The Start or Quantity value is invalid. | 4 | 56 |

_(Leftmost column header not documented on page; rows list condition | fault type | fault code.)_

### L5K / ladder text form

Operand order (L5K-style positional form): `MID(Source, Quantity, Start, Destination)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

