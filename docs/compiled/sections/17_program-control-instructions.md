# Program Control Instructions

Use the program control instructions to change the flow of logic.

## AFI — Always False (AFI)

- **Category:** Program Control Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block, Structured Text)
- **Source:** docs\raw-help\program-control-instructions\always-false--afi-.txt
- **Applies to:** This information applies to the CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

**Ladder Diagram**
None
Required/Default values: (not documented on page)

### Description

The AFI instruction sets its EnableOut to false.

### Execution

All conditions below the thick solid line can only occur during Normal Scan mode.
| Condition | Action |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | Clear EnableOut to false. |
| Rung-condition-in is true | Clear EnableOut to false. |
| Postscan | N/A |

### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults
### L5K / ladder text form

Operand order: (not documented on page)
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## EOT — End of Transition (EOT)

- **Category:** Program Control Instructions
- **Languages:** Ladder Diagram, Structured Text (NOT available in: Function Block)
- **Source:** docs\raw-help\program-control-instructions\end-of-transition--eot-.txt
- **Applies to:** This information applies to the CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

**Ladder Diagram**
| Operand | Type | Format | Description |
|---|---|---|---|
| State Bit | BOOL | tag | state of the transition<br>(0=executing, 1=completed) |

**Structured Text**
| Operand | Type | Format | Description |
|---|---|---|---|
| State Bit | BOOL | tag | state of the transition<br>(0=executing, 1=completed)<br>See Structured Text Syntax for more information on the syntax of expressions within structured text. |

Required/Default values: (not documented on page)

### Description

Because the EOT instruction returns a boolean state, multiple SFC routines can share the same routine that contains the EOT instruction. If the calling routine is not a transition, the EOT instruction acts as a NOP instruction.
In a Logix controller, the return parameter returns the transition state, since rung condition is not available in all Logix programming languages.

### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | N/A |
| Rung-condition-in is true | The instruction returns the data bit value to the calling routine. |
| Postscan | N/A |

**Structured Text**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Normal execution | The instruction returns the data bit value to the calling routine. |
| Postscan | N/A |

### Affects Math Status Flags

No

### L5K / ladder text form

Operand order (L5K-style positional form): `EOT(State Bit)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## EVENT — Trigger Event Task (EVENT)

- **Category:** Program Control Instructions
- **Languages:** Ladder Diagram, Structured Text (NOT available in: Function Block)
- **Source:** docs\raw-help\program-control-instructions\trigger-event-task--event-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

**Ladder Diagram**
| Operand | Type | Format | Description |
|---|---|---|---|
| Task | TASK | name | Event task to execute. If a task is specified that is not the Event task, the specified task will not be executed. |

**Structured Text**
| Operand | Type | Format | Description |
|---|---|---|---|
| Task | TASK | name | Event task to execute. If a task is specified that is not the Event task, the specified task will not be executed.<br>See Structured Text Syntax for more information on the syntax of expressions within structured text. |

Required/Default values: (not documented on page)

### Description

Use the EVENT instruction to programmatically execute an event task.
Each time the instruction executes, it trigger the specified event task.
Make sure that you give the event task enough time to complete its execution before you trigger it again. If not, an overlap occurs.
If you execute an EVENT instruction while the event task is already executing, the controller increments the overlap counter, but it does not trigger the event task.
EVENT instruction can be used to trigger Event Task with all the trigger types.
Programmatically Determine if an EVENT Instruction Triggered a Task
To determine if an EVENT instruction triggered an event task, use a Get System Value (GSV) instruction to monitor the Status attribute of the task.
| Attribute | Data Type | Instruction | Description |
|---|---|---|---|
| Status | DINT | GSV<br>SSV | Provides status information about the task. Once the controller sets a bit, you must manually clear the bit to determine if another fault of that type occurred. |
| To determine if | Examine this bit |  |  |
| An EVENT instruction triggered the task (event task only) | 0 |  |  |
| A timeout triggered the task (event task only) | 1 |  |  |
| An overlap occurred for this task | 2<br>The controller does not clear the bits of the Status attribute once they are set. To use a bit for new status information, you must manually clear the bit. Use a Set System Value (SSV) instruction to set the attribute to a different value. |  |  |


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
| Prescan | N/A |
| Normal execution | The instruction executes. |
| Postscan | N/A |

### Affects Math Status Flags

No

### L5K / ladder text form

Operand order (L5K-style positional form): `EVENT(Task)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## JMP / LBL — Jump to Label (JMP) and Label (LBL)

- **Category:** Program Control Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block, Structured Text)
- **Source:** docs\raw-help\program-control-instructions\jump-to-label--jmp--and-label--lbl-.txt
- **Applies to:** This information applies to the CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

**Ladder Diagram**
| Operand | Format | Description |
|---|---|---|

JMP instruction
Label name
label name
Enter the name for associated LBL instruction
LBL instruction
Label name
label name
Execution jumps to the references LBL instruction
Required/Default values: (not documented on page)

### Description

When true, the JMP instruction skips to the referenced LBL instruction and the controller continues executing from there. When false, the JMP instruction does not affect ladder execution.
The JMP and LBL it references must be in the same routine.
The JMP instruction can move ladder execution forward or backward. Jumping forward to a label saves program scan time by omitting a logic segment until it is needed. Jumping backward lets the controller repeat iterations of logic.
IMPORTANT: Be careful not to jump backward an excessive number of times. The watchdog timer could time out because the scan does not complete in time.
IMPORTANT: Jumped logic is not scanned. Place critical logic outside the jumped zone.
A JMP instruction requires the associated label to exist before you:
Download when working offline
Accept edits when working online
The LBL instruction must be the first instruction on the rung.
A label name must be unique within a routine. The name can:
Have as many as 40 characters
Contain letters, numbers, and underscores (_)

### Execution

**Ladder Diagram**
| Condition | Action |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | N/A |
| Rung-condition-in is true | (For JMP) Execution jumps to the rung that contains the LBL instruction with the referenced label name.<br>(For LBL) no action taken |
| Postscan | N/A |

### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
### L5K / ladder text form

Operand order: (not documented on page)
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## JSR / SBR / RET — Jump to Subroutine (JSR), Subroutine (SBR), and Return (RET)

- **Category:** Program Control Instructions
- **Languages:** Ladder Diagram, Function Block, Structured Text
- **Source:** docs\raw-help\program-control-instructions\jump-to-subroutine--jsr---subroutine--sbr---and-re.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

IMPORTANT: Unexpected operation may occur if:
Output tag operands are overwritten.
Members of a structure operand are overwritten.
Except when specified, structure operands are shared by multiple instructions.
WARNING: For each parameter in an SBR or RET instruction, use the same data type (including any array dimensions) as the corresponding parameter in the JSR instruction. Using different data types may yield unexpected results.
**Ladder Diagram**
JSR Instruction
| Operand | Data Type<br>CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Format | Description |
|---|---|---|---|---|
| Routine Name | ROUTINE | ROUTINE | name | Subroutine to execute |
| Input Par | BOOL<br>SINT<br>INT<br>DINT<br>REAL<br>structure | BOOL<br>SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL<br>structure | immediate<br>tag<br>array tag | Data from this routine to copy to a tag in the subroutine.<br>Input parameters are optional<br>Enter a maximum of 40 input parameters, if needed. |

Return Par
BOOL
SINT
INT
DINT
REAL
structure
BOOL
SINT
INT
DINT
LINT
USINT
UINT
UDINT
ULINT
REAL
LREAL
structure
tag
array tag
Tag in this routine to copy result from subroutine.
Return parameters are optional
Enter a maximum of 40 return parameters, if needed
SBR Instruction
| Operand | Data Type<br>CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Format | Description |
|---|---|---|---|---|

Input Par
BOOL
SINT
INT
DINT
REAL
structure
BOOL
SINT
INT
DINT
LINT
USINT
UINT
UDINT
ULINT
REAL
LREAL
structure
tag
array tag
Tag in this routine into which to copy the corresponding input parameter (maximum 40) from the JSR instruction.
RET Instruction
| Operand | Data Type<br>CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, and GuardLogix 5570 controllers | Data Type<br>CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers | Format | Description |
|---|---|---|---|---|
| Return Par | BOOL<br>SINT<br>INT<br>DINT<br>REAL<br>structure | BOOL<br>SINT<br>INT<br>DINT<br>LINT<br>USINT<br>UINT<br>UDINT<br>ULINT<br>REAL<br>LREAL<br>structure | immediate tag<br>array tag | Data from this routine to copy to the corresponding return parameter (maximum 40) in the JSR instruction. |

Required/Default values: (not documented on page)

### Description

(not documented on page)

### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | The rung is set to false.<br>The controller executes all subroutines. To ensure that all rungs in the subroutine are prescanned, the controller ignores RET instructions (that is, RET instructions do not exit the subroutine).<br>Input and return parameters are not passed.<br>If the same subroutine is invoked multiple times, it will only be prescanned once. |
| Rung-condition-in is false (to the JSR instruction) | N/A |
| Rung-condition-in is true | Parameters are passed and the subroutine is executed. |
| Postscan | Same action as Prescan |

**Function Block**
| Condition/State | Action Taken |
|---|---|
| Prescan | See Prescan in the Ladder Diagram table. |
| EnableIn is false | N/A |
| EnableIn is true | Parameters are passed and the subroutine is executed |
| Instruction first run | N/A |
| Instruction first scan | N/A |
| Postscan | See Postscan in the Ladder Diagram table. |

**Structured Text**
| Condition/State | Action Taken |
|---|---|
| Prescan | See Prescan in the Ladder Diagram table. |
| Normal Execution | Parameters are passed and the subroutine is executed. |
| Postscan | See Postscan in the Ladder Diagram table. |

### Affects Math Status Flags

No

### Major/Minor Faults

A major fault will occur if:
| Fault type | Fault code | — |
|---|---|---|
| JSR instruction has fewer input parameters than SBR instruction | 4 | 31 |

_(Leftmost column header not documented on page; rows list condition | fault type | fault code.)_

JSR instruction jumps to a fault routine
4
990 or user-supplied
RET instruction has fewer return parameters than JSR instruction
4
31
Main routine contains a RET instruction
4
31
Operation
IMPORTANT: Any routine may contain a JSR instruction but a JSR instruction cannot call (execute) the main routine.
The JSR instruction initiates the execution of the specified routine, which is referred to as a subroutine:
The subroutine executes each time it is scanned.
After the subroutine executes, logic execution returns to the routine that contains the JSR instruction and continues with the instruction following the JSR.
To program a jump to a subroutine, follow these guidelines.
JSR
To copy data to a tag in the subroutine enter an input parameter.
To copy a result of the subroutine to a tag in this routine, enter a return parameter.
Enter up to 40 inputs and enter up to 40 return parameters as needed.
SBR
If the JSR instruction has an input parameter enter an SBR instruction.
Place SBR instruction as the first instruction in the routine.
For each input Parameter in the JSR Instruction, enter the tag into which you want to copy the data.
RET
If the JSR instruction has a return parameter, enter an RET instruction.
Place the RET instruction as the last instruction in the routine.
For each return parameter in the JSR instruction, enter a return parameter to send to the JSR instruction.
In a ladder routine, place additional RET instructions to exit the subroutine based on different input conditions, if required (Function block routines only permit one RET instruction).
Invoke up to 25 nested subroutines, with a maximum of 40 parameters passed into a subroutine, and a maximum of 40 parameters returned from a subroutine.
TIP: Select the Edit > Edit Ladder Element menu to add and remove variable operands. For the JSR and SBR instructions, add Input Parameter. For JSR and RET instructions, add Output Parameter. For all three instructions, remove Instruction Parameter.
### Example 1

Ladder Diagram
Structured Text
Routine
	
Program


Main routine
	
JSR(routine_1,2,value_1,value_2,float_value_1);


Subroutine
	
SBR(value_a,value_b);
<statements>;
RET(float_a);

### Example 2

Ladder Diagram
Main routine
subroutine_1

### Example 3

Function Block
Program Control Instructions
Add Input Parameter command

### L5K / ladder text form

Operand order (L5K-style positional form): `JSR(Routine Name, Input Par)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## JXR — Jump to External Routine (JXR)

- **Category:** Program Control Instructions
- **Languages:** Ladder Diagram, Function Block, Structured Text
- **Source:** docs\raw-help\program-control-instructions\jump-to-external-routine--jxr-.txt
- **Applies to:** Controllers: SoftLogix 5800 controller only

### Operands

**Ladder Diagram**
| Operand | Type | Format | Description |
|---|---|---|---|
| External routine name | ROUTINE | Name | External routine to execute |
| External routine control | EXT_ROUTINE_CONTROL | Tag | Control structure |
| Parameter | BOOL<br>SINT<br>INT<br>DINT<br>REAL<br>structure | Immediate<br>Tag<br>Array tag | Data from this routine that you want to copy to a variable in the external routine<br>Parameters are optional.<br>Enter multiple parameters, if needed.<br>You can have as many as 10 parameters. |
| Return parameter | BOOL<br>SINT<br>INT<br>DINT<br>REAL | Tag | Tag in this routine to which you want to copy a result of the external routine<br>The return parameter is optional.<br>You can have only one return parameter |

Required/Default values: (not documented on page)

### Structure members / status bits

**EXT_ROUTINE_CONTROL Structure**
| Mnemonic | Data Type | Description | Implementation |
|---|---|---|---|
| ErrorCode | SINT | If an error occurs, this value identifies the error. Valid values are from 0-255. | There are no predefined error codes. The developer of the external routine must provide the error codes. |
| NumParams | SINT | This value indicates the number of parameters associated with this instruction. | Display only - this information is derived from the instruction entry. |
| ParameterDefs | EXT_ROUTINE_ PARAMETERS[10] | This array contains definitions of the parameters to pass to the external routine. The instruction can pass as many as 10 parameters. | Display only - this information is derived from the instruction entry. |
| ReturnParamDef | EXT_ROUTIN_ PARAMETERS | This value contains definitions of the return parameter from the external routine. There is only one return parameter. | Display only - this information is derived from the instruction entry. |
| EN | BOOL | When set, the enable bit indicates that the JXR instruction is enabled. | The external routine sets this bit. |
| ReturnsValue | BOOL | If set, this bit indicates that a return parameter was entered for the instruction. If cleared, this bit indicates that no return parameter was entered for the instruction. | Display only - this information is derived from the instruction entry. |
| DN | BOOL | The done bit is set when the external routine has executed once to completion. | The external routine sets this bit. |
| ER | BOOL | The error bit is set if an error occurs. The instruction stops executing until the program clears the error bit. | The external routine sets this bit. |
| FirstScan | BOOL | This bit identifies whether this is the first scan after switching the controller to Run mode. Use FirstScan to initialize the external routine, if needed. | The controller sets this bit to reflect scan status. |
| EnableOut | BOOL | Enable output. | The external routine sets this bit. |
| EnableIn | BOOL | Enable input. | The controller sets this bit to reflect rung-condition-in. The instruction executes regardless of rung condition. The developer of the external routine should monitor this status and act accordingly. |
| User1 | BOOL | These bits are available for the user. The controller does not initialize these bits. | Either the external routine or the user program can set these bits. |
| User0 | BOOL |  |  |
| ScanType1 | BOOL | These bits identify the current scan type:<br>Bit Values | Scan Type |
| 00 | Normal |  |  |
| 01 | Pre Scan |  |  |
| 10 | Post Scan (not applicable to relay ladder programs) | The controller sets these bits to reflect scan status. |  |
| ScanType0 | BOOL |  |  |

### Description

Use the Jump to External Routine (JXR) instruction to call the external routine from a ladder routine in your project. The JXR instruction supports multiple parameters so you can pass values between the ladder routine and the external routine.
The JXR instruction is similar to the Jump to Subroutine ( JSR) instruction. The JXR instruction initiates the execution of the specified external routine:
The external routine executes one time.
After the external routine executes, logic execution returns to the routine that contains the JXR instruction.

### Execution

The JXR can be synchronous or asynchronous depending on the implementation of the DLL. The code in the DLL also determines how to respond to scan status, rung-condition-in status, and rung-condition-out status.
For more information on using the JXR instruction and creating external routines, see thehttps://literature.rockwellautomation.com/idc/groups/literature/documents/um/1789-um002_-en-p.pdf.
### Affects Math Status Flags

No

### Major/Minor Faults

A major fault will occur if
| Fault Type | Fault Code: | — |
|---|---|---|
| An exception occurs in the external routine DLL.<br>The DLL could not be loaded.<br>The entry point was not found in the DLL. | 4 | 88 |

_(Leftmost column header not documented on page; rows list condition | fault type | fault code.)_

### L5K / ladder text form

Operand order (L5K-style positional form): `JXR(External routine name, External routine control, Parameter, Return parameter)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## MCR — Master Control Reset (MCR)

- **Category:** Program Control Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block, Structured Text)
- **Source:** docs\raw-help\program-control-instructions\master-control-reset--mcr-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Description

The MCR instruction is able to override the normal behavior of rungs; forcing every instruction to execute as if rung-condition-in is false. Typically, false execution of an instruction is faster than true so, selectively disabling unneeded sections of code could result in an overall improvement in scan time.
Each time the MCR instruction is executed with rung-condition-in false, the override behavior is toggled. Consequently, two MCR instructions are normally required: one to start the "zone" and a second to terminate it.
The starting MCR is typically conditioned by one or more input instructions. When the input conditions are false, the zone will be disabled. When the input conditions are true, the zone will operate normally.
The terminating MCR is normally unconditional. If the zone is enabled, the terminating MCR will be true so it will do nothing. If the zone is disabled, however, the terminating MCR will be false so it will toggle the override, re-enabling the rungs that follow it.
When you program an MCR zone, note that:
MCR instruction must be the last instruction of a rung.
You should end the zone with an unconditional MCR instruction. If the terminating MCR is false, and the zone is enabled, the terminating MCR will disable all of the rungs that follow it.
You cannot nest one MCR zone within another. There is only one override bit in each program. Each MCR instruction has the ability to toggle this override. Attempting to nest MCR zones will actually result in multiple smaller zones to be created.
Do not jump into an MCR zone. If the starting MCR is not executed, the zone will not be disabled.
The override bit is automatically reset at the end of the routine. If an MCR zone continues to the end of the routine, you do not have to program an MCR instruction to end the zone, however, to avoid confusion when online editing, it is recommended that the terminating MCR always be used.
If the MCR is disabled in a subroutine or an AOI, the override bit will be reset when the subroutine/AOI returns.
AOIs have their own override bit which is initialized when the AOI is invoked. If an AOI is invoked from within a disabled MCR zone, the false scan mode routine will execute normally. After the AOI returns, the state of the zone will be restored to what it was before the AOI was invoked.
IMPORTANT: The MCR instruction is not a substitute for a hard-wired master control relay that provides emergency-stop capability. You should still install a hard-wired master control relay to provide emergency I/O power shutdown.
IMPORTANT: Do not overlap or nest MCR zones. Each MCR zone must be separate and complete. If they overlap or nest, unpredictable machine operation could occur with possible damage to equipment or injury to personnel.
Place critical operations outside the MCR zone. If you start instructions such as timers in a MCR zone, instruction execution becomes false when the zone is disabled and the timer will be cleared.

### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | The override behavior is toggled enabling or disabling the rungs that follow. |
| Rung-condition-in is true | N/A |
| Postscan | N/A |

### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
### L5K / ladder text form

Operand order: (not documented on page)
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## NOP — No Operation (NOP)

- **Category:** Program Control Instructions
- **Languages:** Ladder Diagram (NOT available in: Function Block, Structured Text)
- **Source:** docs\raw-help\program-control-instructions\no-operation--nop-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

**Ladder Diagram**
None
Required/Default values: (not documented on page)

### Description

You can place the NOP instruction anywhere on a rung. When enabled the NOP instruction performs no operation. When disabled, the NOP instruction performs no operation.

### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | N/A |
| Rung-condition-in is true | N/A |
| Postscan | N/A |

### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
### L5K / ladder text form

Operand order: (not documented on page)
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## SFP — Pause SFC (SFP)

- **Category:** Program Control Instructions
- **Languages:** Ladder Diagram, Structured Text (NOT available in: Function Block)
- **Source:** docs\raw-help\program-control-instructions\pause-sfc--sfp-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

**Ladder Diagram**
| Operand | Type | Format | Description |
|---|---|---|---|
| SFCRoutineName | ROUTINE | name | SFC routine to pause |
| TargetState | DINT | immediate | Select one:<br>Executing (or enter 0)<br>Paused (or enter 1) |

**Structured Text**
| Operand | Type | Format | Description |
|---|---|---|---|
| SFCRoutineName | ROUTINE | name | SFC routine to pause |
| TargetState | DINT | immediate | Select one:<br>Executing (or enter 0)<br>Paused (or enter 1)<br>See Structured Text Syntax for more information on the syntax of expressions within structured text. |

Required/Default values: (not documented on page)

### Description

The SFP instruction lets you pause an executing SFC routine.

### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false. | N/A |
| Rung-condition-in is true | The instruction pauses or resumes execution of the specified SFC routine. |
| Postscan | N/A |

**Structured Text**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Normal execution | The instruction pauses or resumes execution of the specified SFC routine. |
| Postscan | N/A |

### Affects Math Status Flags

No

### L5K / ladder text form

Operand order (L5K-style positional form): `SFP(SFCRoutineName, TargetState)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## SFR — Reset SFC (SFR)

- **Category:** Program Control Instructions
- **Languages:** Ladder Diagram, Structured Text (NOT available in: Function Block)
- **Source:** docs\raw-help\program-control-instructions\reset-sfc--sfr-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

**Ladder Diagram**
| Operand | Type | Format | Description |
|---|---|---|---|
| SFCRoutineName | ROUTINE | name | SFC routine to reset |
| StepName | SFC_STEP | tag | Target step where to resume execution |

**Structured Text**
| Operand | Type | Format | Description |
|---|---|---|---|
| SFCRoutineName | ROUTINE | name | SFC routine to reset |
| StepName | SFC_STEP | tag | Target step where to resume execution<br>See Structured Text Syntax for more information on the syntax of expressions within structured text. |

Required/Default values: (not documented on page)

### Description

When the SFR instruction is enabled:
In the specified SFC routine, all stored actions stop executing (reset).
The SFC begins executing at the specified step.
If the target step is 0, the chart will be reset to is initial step.
The Logix implementation of the SFR instruction differs from that in the PLC-5 controller. In the PLC-5 controller, the SFR executes when the rung condition is true. After reset, the SFC would remain paused until the rung containing the SFR became false. This allowed the execution following a reset to be delayed. This pause/un-pause feature of the PLC-5 SFR instruction was decoupled from the rung condition and moved into the SFP instruction.

### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-inis false | N/A |
| Rung-condition-in is true | The instruction reset the specified SFC routine execution to a particular step. |
| Postscan | N/A |

**Structured Text**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Normal execution | The instruction reset the specified SFC routine execution to a particular step. |
| Postscan | N/A |

### Affects Math Status Flags

No

### L5K / ladder text form

Operand order (L5K-style positional form): `SFR(SFCRoutineName, StepName)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## TND — Temporary End (TND)

- **Category:** Program Control Instructions
- **Languages:** Ladder Diagram, Structured Text (NOT available in: Function Block)
- **Source:** docs\raw-help\program-control-instructions\temporary-end--tnd-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

**Ladder Diagram**
None
**Structured Text**
None
Required/Default values: (not documented on page)

### Description

When enabled, the TND instruction acts as the end of the routine. If the TND instruction is in a subroutine, control returns to the calling routine. If the TND instruction is in a main routine, control returns to the next program within the current task.

### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | N/A |
| Rung-condition-in is true. | The routine ends |
| Postscan | N/A |

**Structured Text**
| Condition/State | Action Taken |
|---|---|
| Prescan | See Prescan in the Ladder Diagram table. |
| Normal execution | See rung-condition-in is true in the Ladder Diagram table |
| Postscan | See Postscan in the Ladder Digram table. |

**Structured Text**
InputA[:=] OutputB;
IF (InputA) THEN
  TND();
END_IF;
InputE [:=] OutputF;
### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
### L5K / ladder text form

Operand order: (not documented on page)
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## UID / UIE — User Interrupt Disable (UID)/User Interrupt Enable (UIE)

- **Category:** Program Control Instructions
- **Languages:** (not documented on page)
- **Source:** docs\raw-help\program-control-instructions\user-interrupt-disable--uid--user-interrupt-enable.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

**Ladder Diagram**
This instruction is not available in ladder diagram.
**Structured Text**
This instruction is not available in structured text. You must enter the parentheses () after the instruction mnemonic, even though there are no operands.
Required/Default values: (not documented on page)

### Description

When the rung-condition-in is true, the:
UID instruction prevents higher-priority tasks from interrupting the current task, but does not disable execution of a fault routine or the Controller Fault Handler.
UIE instruction enables other tasks to interrupt the current task.
To prevent a series of rungs from being interrupted:
Limit the number of rungs that you do not want interrupted to as few as possible. Disabling interrupts for a prolonged period of time can produce communication loss.
Above the first rung that you do not want interrupted, enter a rung and a UID instruction.
After the last rung in the series that you do not want interrupted, enter a rung and a UIE instruction.
If required, you can nest pairs of UID/UIE instructions.
When the UID is called for the first time, it bumps priority, saves the old priority, and increments a nesting counter. Each subsequent call increments the count. The UIE will decrement the nesting counter. If the new value is 0, it will restore the saved priority.

### Execution

**Ladder Diagram**
| Condition/State | Action |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | N/A |
| Rung-condition-in is true | The UID instruction prevents the containing user task from being Interrupted.<br>The UIE instruction enables the containing user task to be interrupted as is normally in the case. |
| Postscan | N/A |

**Structured Text**
| Condition/State | Action |
|---|---|
| Prescan | N/A |
| Normal execution | The UID instruction prevents the containing user task from being Interrupted.<br>The UIE instruction enables the containing user task to be interrupted as is normally in the case. |
| Postscan | N/A |

### Example

Ladder Diagram
Structured Text
UID();
<statements>
UIE();

### L5K / ladder text form

Operand order: (not documented on page)
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## UNK — Unknown Instruction (UNK)

- **Category:** Program Control Instructions
- **Languages:** Ladder Diagram, Structured Text (NOT available in: Function Block)
- **Source:** docs\raw-help\program-control-instructions\unknown-instruction--unk-.txt

### Operands

**Ladder Diagram**
| Operand | Type | Format | Description |
|---|---|---|---|
| Unknown | immediate | immediate |  |

Required/Default values: (not documented on page)

### Description

(not documented on page)

### L5K / ladder text form

Operand order (L5K-style positional form): `UNK(Unknown)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### Related / reference pages (compact index)

### CMD — Add Input Parameter command

- Choose this command to add an input operand to a JSR or SBR instruction.
- Full page text: `docs\raw-help\program-control-instructions\jump-to-subroutine--jsr---subroutine--sbr---and-re__add-input-parameter-cmd.txt`

### FALSE — MCR Flow Chart (False)

- (no summary)
- Full page text: `docs\raw-help\program-control-instructions\mcr-flow-chart--false-.txt`

