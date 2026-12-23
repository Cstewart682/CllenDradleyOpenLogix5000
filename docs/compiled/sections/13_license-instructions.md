# License Instructions

Use the License instruction to verify licenses in a project.

## LV — License Validation (LV)

- **Category:** License Instructions
- **Languages:** Ladder Diagram, Function Block, Structured Text
- **Source:** docs\raw-help\license-instructions\license-validation--lv-.txt
- **Applies to:** Controllers: Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

**Ladder Diagram**
| Operand | Type | Format | Description |
|---|---|---|---|
| Vendor Code | DINT | immediate | Unique number identifying the vendor of the license associated with a routine or Add-On Instruction.<br>Accepts an immediate integer value in the range of 0 to 2,147,483,647. |
| Product Code | DINT | immediate | Unique number identifying the product code of the license associated with a routine or Add-On Instruction.<br>Accepts an immediate integer value in the range of 0 to 2,147,483,647. |

Required/Default values: (not documented on page)

### Description

(not documented on page)

### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | N/A |
| Rung-condition-in is true | Numeric compare"<br>If the license is valid and used in the project<br>Set Rung-condition-out to true<br>else<br>Clear Rung-condition-out to false |
| Postscan | N/A |

### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction.
### L5K / ladder text form

Operand order (L5K-style positional form): `LV(Vendor Code, Product Code)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

