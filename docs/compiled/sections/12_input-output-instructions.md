# Input/Output Instructions

The input/output instructions read or write data to or from the controller or a block of data to or from another module on another network.

## GSV / SSV — Get System Value (GSV) and Set System Value (SSV)

- **Category:** Input/Output Instructions
- **Languages:** Ladder Diagram, Function Block, Structured Text
- **Source:** docs\raw-help\input-output-instructions\get-system-value--gsv--and-set-system-value--ssv-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

There are data conversion rules for mixed data types within an instruction. See Data Conversion.
Ladder Diagram and Structured Text
| Operand | Type | Format | Description |
|---|---|---|---|
| Class name | name | The name of object class |  |
| Instance name | name | The name of specific object, when object requires name |  |
| Attribute name | name | The attribute of object<br>The data type depends on the attribute you select |  |
| Destination (GSV) | SINT<br>INT<br>DINT<br>REAL<br>structure<br>TIME32<br>TIME<br>DT<br>LDT | tag | The destination for attribute data |
| Source (SSV) | SINT<br>INT<br>DINT<br>REAL<br>structure<br>TIME32<br>TIME<br>LTIME<br>DT<br>LDT | tag | The tag that contains data you want to copy to the attribute<br>TIP: See Time and date data types for a complete description of Relative Time (LTIME, TIME, and TIME32) and Absolute Time (LDT and DT) data types.<br>TIP: When you use the GSV Instruction with the WallClock class and the CSTOffset attribute with the TIME32 data type, you must create the TIME32 data type tag a TIME32[2] array tag. |

Required/Default values: (not documented on page)

### Description

The GSV/SSV instructions get and set controller status data that is stored in objects. The controller stores status data in objects. There is no status file, as in the PLC-5 processor.
When true, the GSV instruction retrieves the specified information and places it in the destination. When true, the SSV instruction sets the specified attribute with data from the source.
When you enter a GSV/SSV instruction, the programming software displays the valid object classes, object names, and attribute names for each instruction. For the GSV instruction, you can get values for all the attributes. For the SSV instruction, the software displays only those attributes you can set (SSV).
NOTE: CAUTION: Use the SSV instructions carefully. Making changes to objects can cause unexpected controller operation or injury to personnel.
You must test and confirm that the instructions do not change data that you do not want to change.
The SSV instructions write and the GSV instructions read past a member into other members of a tag. If the tag is too small, the instructions do not write or read the data. They log a minor fault instead.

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
| Prescan | See Prescan in the Ladder Diagrams table. |
| Normal Execution | See rung-condition-in is true in the Ladder Diagrams table. |
| Postscan | See Postscan in the Ladder Diagrams table. |

### Major/Minor Faults

A minor fault will occur if:
| Fault Type | Fault Code | — |
|---|---|---|
| There is an invalid object address | 4 | 5 |
| The specified object that does not support GSV/SSV | 4 | 6 |
| There is an invalid attribute | 4 | 6 |
| There was not enough information supplied for an SSV instruction | 4 | 6 |

_(Leftmost column header not documented on page; rows list condition | fault type | fault code.)_

The GSV destination was not large enough to hold the requested data
4
7
See Common Attributes for operand-related faults.
### Example 1

Member_A is too small for the attribute. So the GSV instruction writes the last value to Member_B.

### Example 2

My_Tag is too small for the attribute. So the GSV instruction stops and logs a minor fault. The Destination tag remains unchanged.
GSV/SSV Objects define each object’s attributes and their associated data types. For example, the MajorFaultRecord attribute of the Program object requires a DINT[11] data type.

### Example

Ladder Diagrams
Structured Text
GSV (Program,THIS,LASTSCANTIME,dest1);
SSV (Program, THIS, MinorFaultRecord, src[0]);
Input/Output Instructions
Input/Output Instructions
Input/Output Instructions
Input/Output Instructions
Input/Output Instructions
Input/Output Instructions
Instruction Set

### L5K / ladder text form

Operand order (L5K-style positional form): `GSV(Class name, Instance name, Attribute name, Destination, Source)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## IOT — Immediate Output (IOT)

- **Category:** Input/Output Instructions
- **Languages:** Ladder Diagram, Structured Text (NOT available in: Function Block)
- **Source:** docs\raw-help\input-output-instructions\immediate-output--iot-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers. Controller differences are noted where applicable

### Operands

**Ladder Diagram**
| Operand | TYPE | FORMAT | DESCRIPTION |
|---|---|---|---|
| Update Tag | Tag | Tag that contains data you want to copy to the attribute tag that you want to update; either:<br>Output tag of an I/O module or Produced tag |  |

**Structured Text**
The operands are the same as those for the ladder diagram IOT instruction.
See Structured Text Syntax for more information on the syntax of expressions within structured text.
Required/Default values: (not documented on page)

### Description

The IOT instruction overrides the requested packet interval (RPI) of an output connection and sends fresh data over the connection.
An output connection is a connection that is associated with the output tag of an I/O module or with a produced tag. If the connection is for a produced tag, the IOT instruction also sends the event trigger to the consuming controller. This allows the IOT instruction to trigger an event task in the consuming controller.
To use an IOT instruction and a produced tag to trigger an event task in a consumer controller, check the Programmatically (IOT Instruction) Send Event Trigger to Consumer checkbox on the Connection tab of the Tag Properties dialog box.
TIP: For CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers , when controlling 5069 I/O over a remote network, an optimization is used to group module connections configured with the same RPI rate into one packet for sending over the network. If the IOT is used on one of these tags, the IOT may cause immediate update of some data tags for other modules that are configured at the same RPI and in the same backplane and are being grouped together with that tag. If this is not desirable, it can be avoided by making the RPI not exactly equal to the RPI other module connections.
TIP: When using this instruction with a ControlLogix Redundancy system, outputs controlled by this instruction may not be bumpless during a redundancy switchover.
The type of network between the controllers determines when the consuming controller receives the new data and event trigger via the IOT instruction.
Over this network
The consuming device receives the data and event trigger
Backplane
Immediately
EtherNet/IP
Immediately
ControlNet
Within the actual packet interval (API) of the consumed tag (connection)
The following diagrams compare the receipt of data via an IOT instruction over EtherNet/IP and ControlNet networks.

### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Rung-condition-in is false | N/A |
| Rung-condition-in is true | The instruction updates the connection of the specified tag resets the RPI timer of the connection. |
| Postscan | N/A |

**Structured Text**
| Condition/State | Action Taken |
|---|---|
| Prescan | N/A |
| Normal execution | See rung-condition-in is true in the Ladder Diagram |
| Postscan | N/A |

### Affects Math Status Flags

No

### L5K / ladder text form

Operand order (L5K-style positional form): `IOT(Update Tag)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## MSG — Message (MSG)

- **Category:** Input/Output Instructions
- **Languages:** Ladder Diagram, Structured Text (NOT available in: Function Block)
- **Source:** docs\raw-help\input-output-instructions\message--msg-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

**Ladder Diagram**
| Operand | Type | Format | Description |
|---|---|---|---|
| Message | MSG | tag | Message structure |

**Structured Text**
| Operand | Type | Format | Description |
|---|---|---|---|
| Message | MSG | tag | Message structure<br>See Structured Text Syntax for more information on the syntax of expressions within structured text. |

Required/Default values: (not documented on page)

### Description

The MSG instruction transfers elements of data. This is a transitional instruction:
In ladder diagram, toggle the EnableIn from cleared to set each time the instruction executes.
The size of each element depends on the data types you specify and the type of message command you use.
Where
Description
1
EnableIn is true
.EN is set
.EW is set
connection is opened
2
message is sent
.ST is set
.EW is cleared
3
message is done or errored EnableIn is false
.DN or .ER is set
.ST is cleared
connection is closed (if .EN_CC = 0)
.EN is cleared (because the EnableIn is false)
4
EnableIn is true and .DN or .ER was previously set
.EN is set
.EW is set
connection is opened
.DN or .ER is cleared
5
message is sent
.ST is set
.EW is cleared
6
message is done or errored and EnableIn is still true
.DN or .ER is set
.ST is cleared
connection is closed (if .EN_CC = 0)
7
EnableIn goes false and .DN or .ER is set
.EN is cleared

### Execution

**Ladder Diagram**
| Condition/State | Action Taken |
|---|---|
| Prescan | The .EWS, .ST, .DN, and .ER bits are cleared. |
| Rung-condition-in is false | See MSG Flow Chart (False) |
| Rung-condition-in is true | See MSG Flow Chart (True) |
| Postscan | N/A |

**Structured Text**
| Condition/State | Action Taken |
|---|---|
| Prescan | See Prescan in the Ladder Diagram table |
| Normal execution | See MSG Flow Chart (True) |
| Postscan | See Postscan in the Ladder Diagram table |

MSG Flow Chart (False)
MSG Flow Chart (True)
### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction. See Common Attributes for operand-related faults.
### L5K / ladder text form

Operand order (L5K-style positional form): `MSG(Message)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

## REF — Reference (REF)

- **Category:** Input/Output Instructions
- **Languages:** (not documented on page)
- **Source:** docs\raw-help\input-output-instructions\reference--ref-.txt
- **Applies to:** Controllers: CompactLogix 5370, ControlLogix 5570, Compact GuardLogix 5370, GuardLogix 5570, Compact GuardLogix 5380, CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, and GuardLogix 5580 controllers

### Operands

| Operand | Type | Format | Description |
|---|---|---|---|
| Source | AXIS_CIP_DRIVE<br>AXIS_CONSUMED<br>AXIS_GENERIC_DRIVE<br>AXIS_SERVO<br>AXIS_SERVO_DRIVE<br>AXIS_VIRTUAL COORDINATE_SYSTEM | Immediate Tag | Name of the axis or coordinate system to reference. |
| Reference | REF_TO_AXIS_CIP_DRIVE<br>REF_TO_AXIS_CONSUMED<br>REF_TO_AXIS_GENERIC_DRIVE<br>REF_TO_AXIS_SERVO<br>REF_TO_AXIS_SERVO_DRIVE<br>REF_TO_AXIS_VIRTUAL<br>REF_TO_COORDINATE_SYSTEM | Tag | Name of the reference to be populated. |

Required/Default values: (not documented on page)

### Description

(not documented on page)

### Execution

| Condition/State | Action Taken |
|---|---|
| Prescan | The instruction uses the Source address to populate the Reference. |
| Rung-condition-in is false | Set Rung-condition-out to Rung-condition-in. The instruction uses the Source address to populate the Reference. |
| Rung-condition-in is true | Set Rung-condition-out to Rung-condition-in. The instruction uses the Source address to populate the Reference. |
| Postscan | The instruction uses the Source address to populate the Reference.<br>Error Codes<br>None specific to this instruction. |

### Affects Math Status Flags

No

### Major/Minor Faults

None specific to this instruction.
### Example

Relay Ladder
Structured Text
REF(AxisCip, Ref_AxisCip);

### L5K / ladder text form

Operand order (L5K-style positional form): `REF(Source, Reference)`
(L5K text form is not documented on the help page; operand order taken from the operand table.)

### Related / reference pages (compact index)

### VALUES — Access System Values

- This procedure will help you to get or use status information about your Logix 5000 controller.
- Full page text: `docs\raw-help\input-output-instructions\access-system-values.txt`

### OBJECT — Access the AddOnInstructionDefinition Object

- The AddOnInstructionDefinition object lets you customize instructions for sets of commonly-used logic, provides a common interface to this logic, and provides documentation for the instruction.
- Full page text: `docs\raw-help\input-output-instructions\access-the-addoninstructiondefinition-object.txt`

### OBJECT — Access the ALARMBUFFER object

- The ALARMBUFFER object is part of the Publisher/Subscriber infrastructure.
- Full page text: `docs\raw-help\input-output-instructions\access-the-alarmbuffer-object.txt`

### OBJECT — Access the Axis object

- The AXIS object provides status information about an axis.
- Full page text: `docs\raw-help\input-output-instructions\access-the-axis-object.txt`

### OBJECT — Access the Controller object

- The Controller object provides status information about controller execution.
- Full page text: `docs\raw-help\input-output-instructions\access-the-controller-object.txt`

### OBJECT — Access the ControllerDevice object

- The ControllerDevice object identifies the physical hardware of the controller.
- Full page text: `docs\raw-help\input-output-instructions\access-the-controllerdevice-object.txt`

### OBJECT — Access the CoordinateSystem object

- The COORDINATESYSTEM object provides status information about motion coordinate system execution.
- Full page text: `docs\raw-help\input-output-instructions\access-the-coordinatesystem-object.txt`

### OBJECT — Access the CST object

- The coordinated system time (CST) object provides coordinated system time for the devices in one chassis.
- Full page text: `docs\raw-help\input-output-instructions\access-the-cst-object.txt`

### OBJECT — Access the DF1 object

- The DF1 object provides an interface to the DF1 communication driver.
- Full page text: `docs\raw-help\input-output-instructions\access-the-df1-object.txt`

### OBJECT — Access the FaultLog object

- The FaultLog object provides fault information about the controller.
- Full page text: `docs\raw-help\input-output-instructions\access-the-faultlog-object.txt`

### OBJECT — Access the HardwareStatus object

- The HardwareStatus object is used to obtain status information about the UPS, fans, and temperatures with GSV instructions for the CompactLogix 5480 controller projects.
- Full page text: `docs\raw-help\input-output-instructions\access-the-hardwarestatus-object.txt`

### OBJECT — Access the Message object

- Access the Message object through the GSV/SSV instructions.
- Full page text: `docs\raw-help\input-output-instructions\access-the-message-object.txt`

### OBJECT — Access the Module object

- The Module object provides status information about a module.
- Full page text: `docs\raw-help\input-output-instructions\access-the-module-object.txt`

### OBJECT — Access the MotionGroup object

- The MOTIONGROUP object provides status information about a group of axes for the servo module.
- Full page text: `docs\raw-help\input-output-instructions\access-the-motiongroup-object.txt`

### OBJECT — Access the Program object

- The Program object provides status information about a program.
- Full page text: `docs\raw-help\input-output-instructions\access-the-program-object.txt`

### OBJECT — Access the Redundancy object

- The REDUNDANCY object provides status information about the redundancy system.
- Full page text: `docs\raw-help\input-output-instructions\access-the-redundancy-object.txt`

### OBJECT — Access the Routine object

- The Routine object provides status information about a routine.
- Full page text: `docs\raw-help\input-output-instructions\access-the-routine-object.txt`

### OBJECT — Access the Safety object

- The Safety Controller object provides safety status and safety signature information.
- Full page text: `docs\raw-help\input-output-instructions\access-the-safety-object.txt`

### OBJECT — Access the Task object

- The TASK object provides status information about a task.
- Full page text: `docs\raw-help\input-output-instructions\access-the-task-object.txt`

### OBJECT — Access the TimeSynchronize object

- The TIMESYNCHRONIZE object provides a Common Industrial Protocol (CIP) interface to the IEEE 1588 (IEC 61588) Standard for a precision clock synchronization protocol for networked measurement and control systems.
- Full page text: `docs\raw-help\input-output-instructions\access-the-timesynchronize-object.txt`

### OBJECT — Access the WallClockTime object

- The WallClockTime object provides a timestamp that the controller can use for scheduling.
- Full page text: `docs\raw-help\input-output-instructions\access-the-wallclocktime-object.txt`

### INFORMATION — Determine Controller Memory Information

- This is information is not applicable to CompactLogix 5380, CompactLogix 5480, ControlLogix 5580, Compact GuardLogix 5380, and GuardLogix 5580 controllers.
- Full page text: `docs\raw-help\input-output-instructions\determine-controller-memory-information.txt`

### CODES — DeviceNet Status Codes

- The following are the DeviceNet Status Codes.
- Full page text: `docs\raw-help\input-output-instructions\devicenet-status-codes.txt`

### DATA — Get and Set System Data

- The controller stores system data in objects.
- Full page text: `docs\raw-help\input-output-instructions\get-and-set-system-data.txt`

### OBJECTS — GSV/SSV Objects

- When entering a GSV/SSV instruction, specify the object and its attribute to access.
- Full page text: `docs\raw-help\input-output-instructions\gsv-ssv-objects.txt`

### EXAMPLE — GSV/SSV Programming Example

- The following examples use GSV instruction to get fault information.
- Full page text: `docs\raw-help\input-output-instructions\gsv-ssv-programming-example.txt`

### OBJECTS — GSV/SSV Safety Objects

- For safety tasks, the GSV and SSV instructions are more restricted.
- Full page text: `docs\raw-help\input-output-instructions\gsv-ssv-safety-objects.txt`

### CODES — Major fault types and codes

- Refer to the Logix 5000 Controller Fault Codes spreadsheet for a complete list of fault codes.
- Full page text: `docs\raw-help\input-output-instructions\major-fault-types-and-codes.txt`

### CODES — Minor fault types and codes

- The following are the minor fault types and codes.
- Full page text: `docs\raw-help\input-output-instructions\minor-fault-types-and-codes.txt`

### 00FF — Module Faults: 16#0000 - 16#00ff

- These are the module faults: 16#0000 - 16#00ff
- Full page text: `docs\raw-help\input-output-instructions\module-faults--16-0000---16-00ff.txt`

### 01FF — Module Faults: 16#0100 - 16#01ff

- These are the module faults: 16#0100 - 16#01ff
- Full page text: `docs\raw-help\input-output-instructions\module-faults--16-0100---16-01ff.txt`

### 02FF — Module Faults: 16#0200 - 16#02ff

- These are the module faults: 16#0200 - 16#02ff.
- Full page text: `docs\raw-help\input-output-instructions\module-faults--16-0200---16-02ff.txt`

### 03FF — Module Faults: 16#0300 - 16#03ff

- These are the module faults: 16#0300 - 16#03ff
- Full page text: `docs\raw-help\input-output-instructions\module-faults--16-0300---16-03ff.txt`

### 08FF — Module Faults: 16#0800 - 16#08ff

- These are the module faults: 16#0800 - 16#08ff
- Full page text: `docs\raw-help\input-output-instructions\module-faults--16-0800---16-08ff.txt`

### FDFF — Module Faults: 16#fd00 - 16#fdff

- The module faults: 16#fd00 - 16#fdff.
- Full page text: `docs\raw-help\input-output-instructions\module-faults--16-fd00---16-fdff.txt`

### FEFF — Module Faults: 16#fe00 - 16#feff

- The module faults: 16#fe00 - 16#feff.
- Full page text: `docs\raw-help\input-output-instructions\module-faults--16-fe00---16-feff.txt`

### FFFF — Module Faults: 16#ff00 - 16#ffff

- These are the module faults: 16#ff00 - 16#ffff.
- Full page text: `docs\raw-help\input-output-instructions\module-faults--16-ff00---16-ffff.txt`

### FLAGS — Monitor Status Flags

- The controller supports status keywords you can use in your logic to monitor specific events:
- Full page text: `docs\raw-help\input-output-instructions\monitor-status-flags.txt`

### EXAMPLES — MSG Configuration Examples

- The following examples show source and destination tags and elements for different controller combinations.
- Full page text: `docs\raw-help\input-output-instructions\msg-configuration-examples.txt`

### TYPE — Select the Message Type

- After entering the MSG instruction and specifying the MESSAGE structure, select the Configuration tab of the Message Configuration dialog to specify the details of the message.
- Full page text: `docs\raw-help\input-output-instructions\select-the-message-type.txt`

### MESSAGES — Specify PLC-2 Messages

- The PLC-2 message types are designed for PLC-2 processors.
- Full page text: `docs\raw-help\input-output-instructions\specify--p2--messages.txt`

### MESSAGES — Specify PLC-3 Messages

- The PLC-3 message types are designed for PLC-3 processors.
- Full page text: `docs\raw-help\input-output-instructions\specify--p3--messages.txt`

### MESSAGES — Specify PLC-5 Messages

- Use the PLC-5 message types to communicate with PLC-5 controllers.
- Full page text: `docs\raw-help\input-output-instructions\specify--p5--messages.txt`

### MESSAGES — Specify SLC Messages

- Use the SLC message types to communicate with SLC and MicroLogix controllers.
- Full page text: `docs\raw-help\input-output-instructions\specify--slc--messages.txt`

### MESSAGES — Specify Block Transfer Messages

- The block-transfer message types are used to communicate with block-transfer modules over a Universal Remote I/O network.
- Full page text: `docs\raw-help\input-output-instructions\specify-block-transfer-messages.txt`

### MESSAGES — Specify CIP Messages

- The CIP Data Table Read and Write message types transfer data between Logix 5000 controllers.
- Full page text: `docs\raw-help\input-output-instructions\specify-cip-messages.txt`

### DETAILS — Specify the Communication Details

- Set up a broadcast in ladder logic or structured text programs.
- Full page text: `docs\raw-help\input-output-instructions\specify-the-communication-details.txt`

