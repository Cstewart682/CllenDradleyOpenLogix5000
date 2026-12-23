# For/Break Instructions

Use the FOR instruction to repeatedly call a subroutine. Use the BRK instruction to interrupt the execution of a subroutine.

## BRK — Break (BRK)

- **Category:** For/Break Instructions
- **Languages:** Ladder Diagram
- **Source:** docs\raw-help\for-break-instructions\break--brk-.txt
- **Applies to:** This information applies to the CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Description

(not documented on page)

### Execution

**Ladder Diagram**
| Condition/State | Action |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | N/A |
| Rung-condition-in is true | The instruction executes. |
| Postscan | N/A |

### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
### Example

When enabled, the BRK instruction stops executing the current routine and returns to the instruction that follows the calling FOR instruction.
Ladder Diagram
This is the routine2:

### L5K / ladder text form

Operand order: (not documented on page)
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## FOR — For (FOR)

- **Category:** For/Break Instructions
- **Languages:** Ladder Diagram
- **Source:** docs\raw-help\for-break-instructions\for--for-.txt
- **Applies to:** This information applies to the CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

**Ladder Diagram**
| Operand | Type | Format | Description |
|---|---|---|---|
| Routine name | ROUTINE | tag | Subroutine that is invoked each time the FOR loop executes. |
| Index | DINT | tag | Counts how many times the routine has been executed |
| Initial value | SINT<br>INT<br>DINT | immediate<br>tag | Value at which to start the index |
| Terminal value | SINT<br>INT<br>DINT | immediate<br>tag | Value at which to stop executing the routine |
| Step size | SINT<br>INT<br>DINT | immediate<br>tag | Amount to add to the index each time the FOR instruction executes the routine |

Required/Default values: (not documented on page)

### Description

(not documented on page)

### Execution

| Condition/State | Action |
|---|---|
| Prescan | The instruction will prescan the named subroutine if it has never been prescanned before.<br>Tip: If recursive FOR instruction exist to the same subroutine, or multiple FOR instruction exist (non-recursive) to the same subroutine, the subroutine is pre-scanned only once. This is also true if the subordinate was prescanned by a JSR. |
| Rung-condition-in is false | N/A |
| Rung-condition-in is true | See the following FOR Flow Chart (True). |
| Postscan | The instruction will postscan the named subroutine exactly once. |

FOR Flow Chart (True)
### Affects Math Status Flags

No

### Major/Minor Faults

A major fault will occur if:
| Fault type | Fault code | — |
|---|---|---|
| The nesting level limit > 25 | 4 | 94 |

_(Leftmost column header not documented on page; rows list condition | fault type | fault code.)_

the subroutine is an SFC and it is already executing (recursive call)
4
82
See Common Attributes for operand-related faults.
### Examples

When enabled, the FOR instruction repeatedly executes routine_2 and increments value_2 by 1 each time. When value_2 is > 50000 or a BRK instruction is enabled, the FOR instruction no longer executes routine_2.

### L5K / ladder text form

Operand order (L5K-style positional form): `FOR(Routine name, Index, Initial value, Terminal value, Step size)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

