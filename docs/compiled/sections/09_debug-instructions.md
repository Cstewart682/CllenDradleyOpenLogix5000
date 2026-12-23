# Debug Instructions

These instructions are compatible only with Studio 5000 Logix Emulate software, which enables emulating a Logix 5000 controller on a personal computer. These instructions are not compatible with emulated 5580 controllers.

## BPT — Breakpoints (BPT)

- **Category:** Debug Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block, Structured Text)
- **Source:** docs\raw-help\debug-instructions\breakpoints--bpt-.txt

### Operands

There are data conversion rules for mixed data types within an instruction. See Data conversions.
**Ladder Diagram**
| Operand | Type | Format | Description |
|---|---|---|---|
| Format | String | Tag | A string that sets the formatting for the text that appears in the trace window for the breakpoint. |
| Trace This | BOOL, SINT, INT, DINT, REAL | Tag | The tag that has a value you want to display in the trace window. |

Required/Default values: (not documented on page)

### Description

Breakpoints are programmed with the Breakpoint output instruction (BPT). When the inputs on a rung containing a BPT instruction are true, the BPT instruction stops program execution. The software displays a window indicating that the breakpoint triggered and the values that triggered it.
When a breakpoint triggers, the emulator displays a window informing you that a breakpoint occurred. The title bar of the window shows the slot containing the emulator that encountered the breakpoint.
When you click OK, the emulator resumes program execution. If the conditions that triggered the breakpoint persist, the breakpoint will recur.
In addition, the emulator opens a trace window for the breakpoint. The trace window displays information about the breakpoint and the values.
IMPORTANT: When a breakpoint triggers, you will not be able to edit your project until you permit the execution to continue. You can go online with the emulator to observe the state of your project, but you will not be able to edit it. If you try to accept a rung edit while a breakpoint is triggered, you will see a dialog box saying the controller is not in the correct mode.
String Format
With the Format string in the tracepoint and breakpoint instructions, you can control how the traced tags appear in the traces or breakpoint windows. The format of the string is:
heading:(text)%(type)
where heading is a text string identifying the tracepoint or breakpoint, text is a string describing the tag (or any other text you choose), and %(type) indicates the format of the tag. You need one type indicator for each tag you are tracing with the tracepoint or breakpoint instruction.
For example, you could format a tracepoint string as shown.
My tracepoint:Tag 1 = %e and Tag 2 = %d
The %e formats the first traced tag as double-precision float with an exponent, and %d formats the second traced tag as a signed decimal integer.
In this case, you would have a tracepoint instruction that has two Trace This operands (one for a REAL and one for an INT, although the value of any tag can be formatted with any flag).
The resulting tracepoint window that would appear when the tracepoint is triggered would look like the example.

### Execution

| Condition | Action Taken |
|---|---|
| Prescan | The rung becomes false. |
| Rung-condition-in is false | The rung becomes false. |
| Rung-condition-in is true | The rung becomes true.<br>Execution jumps to the rung that contains the LBL instruction with the referenced label name. |
| Postscan | The rung becomes false. |

### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `BPT(Format, Trace This)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## TPT — Tracepoints (TPT)

- **Category:** Debug Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block, Structured Text)
- **Source:** docs\raw-help\debug-instructions\tracepoints--tpt-.txt

### Operands

There are data conversion rules for mixed data types within an instruction. See Data conversions.
**Ladder Diagram**
| Operand | Type | Format | Description |
|---|---|---|---|
| Format | String | Tag | A string that sets the formatting for the trace reports (both on-screen and logged to disk). |
| Trace This | BOOL<br>SINT<br>INT<br>DINT<br>REAL | Tag | The tag you want to trace. |

Required/Default values: (not documented on page)

### Description

Tracepoints are programmed with the tracepoint output instruction (TPT). When the inputs on a rung containing a TPT instruction are true, the TPT instruction writes a trace entry to a trace display or log file.
You can trace many tags with the TPT instruction. However, the formatting string can contain only 82 characters. Because the formatting string requires two characters for each tag you want to trace, you cannot trace more than 41 tags with a single TPT instruction. However, to separate tag data in your traces, you will need to include spaces and other formatting, thus reducing the number of tags that one TPT instruction can effectively trace to far fewer than 41.
String Format
With the Format string in the tracepoint and breakpoint instructions, you can control how the traced tags appear in the traces or breakpoint windows. The format of the string is as shown here:
heading:(text)%(type)
where heading is a text string identifying the tracepoint or breakpoint, text is a string describing the tag (or any other text you choose), and %(type) indicates the format of the tag. You need one type indicator for each tag you are tracing with the tracepoint or breakpoint instruction.
For example, you could format a tracepoint string as shown:
My tracepoint:Tag 1 = %e and Tag 2 = %d
The %e formats the first traced tag as double-precision float with an exponent, and %d formats the second traced tag as a signed decimal integer.
In this case, you have a tracepoint instruction that has two Trace This operands (one for a REAL and one for an INT, although the value of any tag can be formatted with any flag).
The resulting tracepoint window that would appear when the tracepoint is triggered would look like the example.

### Execution

| Condition | Relay Ladder Action |
|---|---|
| Prescan | The rung becomes false. |
| Rung-condition-in is false | The rung becomes false. |
| Rung-condition-in is true | The rung becomes true. Execution jumps to the rung that contains the LBL instruction with the referenced label name. |
| Postscan | The rung becomes false. |

### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `TPT(Format, Trace This)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

