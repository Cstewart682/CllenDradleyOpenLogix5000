# L5X (Logix 5000 XML) Schema Digest

Clean-room reference for the OpenLogix5000 project. Compiled 2026-12-21 from real-world `.L5X`
samples and a community transcription of Rockwell's official XSD. All claims below are either
**observed** in the sample files in `ref-l5x\` or sourced from the XSD; anything unverifiable is
listed in §12 ("Could NOT determine").

---

## 1. Sample files and provenance

All samples live in `D:\Workspace2\OpenLogix5000\ref-l5x\`.

| File | Bytes | SW ver | Scope | Source |
|---|---|---|---|---|
| `full-project-conveyor.MyFirstPLCProject.L5X` | 38,819 | 37.00 | full Controller (8 routines, 20 rungs) | github.com/petem903/studio5000-learning `02-conveyor/MyFirstPLCProject.L5X` |
| `full-project-simple.L5Sharp.Simple.L5X` | 315,044 | 36.00 | full Controller "Empty" (1756-L84E; 1000 tags, module, alarms, trends) | github.com/tnunnink/L5Sharp `tests/L5Sharp.Tests.Samples/Projects/Simple.L5X` |
| `full-project-test.L5Sharp.Test.L5X` | 513,521 | 36.00 | full Controller "TestController" (1756-L83E; all task types, EP programs, AOI instances, module comms, QuickWatch) | github.com/tnunnink/L5Sharp `tests/L5Sharp.Tests.Samples/Projects/Test.L5X` |
| `routine-main-ladder.Main.L5Sharp.L5X` | 1,377 | 32.02 | Routine-scoped RLL export w/ context | github.com/tnunnink/L5Sharp `.../Routines/Main.L5X` |
| `routine-st.ST.L5Sharp.L5X` | 21,674 | 32.02 | Routine-scoped ST export w/ context | github.com/tnunnink/L5Sharp `.../Routines/ST.L5X` |
| `rung-snippet.Rung1_from_Main.L5Sharp.L5X` | 41,950 | 33.01 | Rung-scoped export (1 rung) from real project "KM_TUS_Skid" (EN Engineering), incl. UDT + AOI context | github.com/tnunnink/L5Sharp `.../Rungs/Rung1_from_Main.L5X` |
| `aoi-small.Array_RSUM.JeremyMedders.L5X` | 3,843 | 35.00 | AOI-scoped export (ST-based AOI) | github.com/JeremyMedders/LogixLibraries `src/Math/Array/Array_RSUM_AOI.L5X` |
| `schema-reference.l5x-v38.xsd` | 188,842 | — | Official-style XSD for L5X v38 (repo also has v32–v37) | github.com/benmusson/l5x-schema `schemas/l5x-v38.xsd` |

**Trust notes.**
- The L5Sharp samples are test fixtures of a mature, widely used L5X library; `Rung1_from_Main` and
  the routine exports carry realistic industrial metadata (real project names, dates, export options)
  and are treated as genuine-format samples.
- ⚠ `full-project-conveyor` (petem903/studio5000-learning) is a **synthetic, hand-built teaching
  file**: `Owner="Training"`, round-number timestamps, ASCII-art comments, and it lacks attributes
  (e.g. `OpcUaAccess`) that real v33+ exports contain. Its *structure* matches the schema, and its
  rung instruction text is plausible, but do **not** treat its content as authoritative Studio 5000
  output. It is kept only as a compact structural example.
- The XSD is a community transcription (repo has no README stating provenance); it is extremely
  detailed and self-consistent but **incomplete** (see §11.3 for elements it omits that real files contain).

---

## 2. File-level facts

- Extension `.L5X`; content is plain XML, **no XML namespace** anywhere (all elements are
  unqualified, `elementFormDefault="qualified"` in the XSD but no `targetNamespace`).
- XML declaration: `<?xml version="1.0" encoding="UTF-8" standalone="yes"?>` in every sample.
- Encoding: UTF-8. **BOM present** in 6 of 7 L5X samples (absent in the synthetic conveyor file and
  in the XSD). Parsers must accept BOM and no-BOM.
- Line endings are **not fixed**: L5Sharp-written files use LF only; the synthetic file uses CRLF.
  Tolerate both.
- Root element is always **`RSLogix5000Content`**, containing at most one `<Controller>` (per XSD).
- Descriptions/comments/logic text are frequently wrapped in `<![CDATA[ ... ]]>`.

### 2.1 Root attributes (`RSLogix5000Content`)

Observed in samples; all optional per XSD:

| Attribute | Example | Notes |
|---|---|---|
| `SchemaRevision` | `"1.0"` | Constant `1.0` in every sample seen (v32–v37 exports). |
| `SoftwareRevision` | `"32.02"`, `"33.01"`, `"35.00"`, `"36.00"`, `"37.00"` | Studio 5000 version that exported the file (major = product version, e.g. 36.00 = v36). |
| `TargetName` | `"TestController"`, `"Main"`, `"ST"`, `"AO_Array_RSUM"` | Name of exported target. |
| `TargetType` | `"Controller"` \| `"Routine"` \| `"Rung"` \| `"AddOnInstructionDefinition"` | What is being exported (full project vs partial). |
| `TargetSubType` | `"ST"`, `"RLL"` | Present on Routine-scoped exports. |
| `TargetCount` | `"1"` | Present on Rung-scoped export. |
| `TargetRevision` | `"1.0 "` (note trailing space, observed) | AOI-scoped exports. |
| `TargetLastEdited` | `"2023-01-19T01:50:43.729Z"` | AOI-scoped exports (ISO 8601). |
| `ContainsContext` | `"true"`/`"false"` | `true` when partial export includes referenced context. |
| `Owner` | `"tnunnink, EN Engineering"`, `"Administrator, EN Engineering"` | Windows/project owner. |
| `ExportDate` | `"Wed Jan 18 19:54:30 2023"`, `"Tue Feb 17 15:38:50 2026"` | ctime-style, **no timezone**. |
| `ExportOptions` | see below | Space-separated flags. |

XSD-only root attrs (not observed in samples): `TargetClass`, `TargetSignature`, `CurrentLanguage`.

**ExportOptions flags observed** (semantics inferred, not documented):
- Full-controller exports: `NoRawData L5KData DecoratedData ForceProtectedEncoding AllProjDocTrans`
- Partial (routine/rung/AOI) exports: `References NoRawData L5KData DecoratedData Context Dependencies ForceProtectedEncoding AllProjDocTrans`
- Rung-scoped export additionally: `RoutineLabels AliasExtras IOTags NoStringData`

### 2.2 The `Use` attribute / context mechanism

Every major element can carry `Use` with XSD enum: `Invalid, Context, Create, Target, Update,
Delete, Insert, Append, Redefine, Reference, Overwrite`. In practice:
- Full-project export: `<Controller Use="Target" ...>`.
- Partial export (AOI/routine/rung): the exported item is `Use="Target"`, and everything it depends
  on is pulled in as `Use="Context"` (e.g. `<Controller Use="Context" Name="TestController">`,
  `<DataTypes Use="Context">`, `<Program Use="Context" ...>`, `<Tags Use="Context">`).

---

## 3. Element inventory (observed + XSD)

### 3.1 Controller child sequence (authoritative order from XSD `ControllerType`)

```
Controller
├── Description            (optional; NOT observed in samples)
├── RedundancyInfo         observed: Enabled, KeepTestEditsOnSwitchOver, IOMemoryPadPercentage="90", DataTablePadPercentage="50"
├── Security               observed: <Security Code="0" ChangesToDetect="16#ffff_ffff_ffff_ffff"/>
├── SafetyInfo             observed: empty element <SafetyInfo/>
├── DataTypes              UDT collection (see §8)
├── Modules                IO/module collection (see §10)
├── AddOnInstructionDefinitions   AOI definitions (see §9)
├── Tags                   controller-scoped tags (see §7)  ← NOT "ControllerTags"
├── Programs               program collection (see §5)
├── Tasks                  task collection (see §4)
├── CommPorts              XSD-only (serial ports); not observed
├── CST                    observed: <CST MasterID="0"/>  (Controller Sync Time master)
├── WallClockTime          observed: <WallClockTime LocalTimeAdjustment="0" TimeZone="0"/>
├── Trends                 observed (Test.L5X): Trend elements w/ SamplePeriod, NumberOfCaptures,
│                          CaptureSizeType/CaptureSize, StartTrigger* attrs, TrendxVersion, Pens
├── QuickWatchLists        observed (Test.L5X): QuickWatchList Name → WatchTag Specifier Scope
├── TimeSynchronize        observed: <TimeSynchronize Priority1="128" Priority2="128" PTPEnable="false"/>
├── InternetProtocol       XSD-only; not observed
├── EthernetPorts          XSD-only at controller level; not observed (module-level Ports observed)
└── EthernetNetwork        XSD-only; not observed
```

**Not present anywhere** (checked samples + XSD): a `ControllerProperties` section, a
`ControllerTags`/`ProgramTags` element, and an `EthernetCommunication` element. The task brief's
names don't exist in this format; the real equivalents are: controller settings = `<Controller>`
attributes; controller tags = `<Controller>/<Tags>`; program tags = `<Program>/<Tags>`; Ethernet =
`<Module>/<Ports>/<Port Type="Ethernet">` and module `<Communications>`.

**Observed extra (not in v38 XSD):** `<ParameterConnections>` appears in Test.L5X right after
`</Tasks>` (controller level):

```xml
<ParameterConnections>
  <ParameterConnection EndPoint1="\NProgram.InOutTag" EndPoint2="FlexIO:1:I.Ch00.RollingTimestamp"/>
</ParameterConnections>
```

(connects an AOI instance program parameter to a module tag; endpoints are fully-qualified paths,
program scope prefixed with `\`).

### 3.2 `<Controller>` attributes (observed)

`Use`, `Name`, `ProcessorType` (`"1756-L72"`, `"1756-L83E"`, `"1756-L84E"`), `MajorRev`, `MinorRev`,
`TimeSlice`, `ShareUnusedTimeSlice`, `ProjectCreationDate`, `LastModifiedDate` (ctime-style),
`SFCExecutionControl="CurrentActive"`, `SFCRestartPosition="MostRecent"`, `SFCLastScan="DontScan"`,
`CommPath` (e.g. `"AUECHO01\10.11.19.204\Backplane\1"`), `ProjectSN="16#0000_0000"`,
`MatchProjectToController="false"`, `CanUseRPIFromProducer="false"`,
`InhibitAutomaticFirmwareUpdate="0"`, `PassThroughConfiguration="EnabledWithAppend"`,
`DownloadProjectDocumentationAndExtendedProperties="true"`,
`DownloadProjectCustomProperties="true"`, `ReportMinorOverflow="false"`,
plus v36-only: `AutoDiagsEnabled`, `WebServerEnabled`.

XSD adds (unobserved): `OldName`, `UId`, `ParentUId`, `PowerLossProgram(UId)`,
`MajorFaultProgram(UId)`, `CommDriver`, `OnlineSN`, `CurrentProjectLanguage`,
`DefaultProjectLanguage`, `ControllerLanguage`, `IOForcesEnabled`, `SFCForcesEnabled`,
`RedundancyUId`, `SafetyUId`, `*UId` collection refs. Note XSD typo `ParentlUId` on TagType
(literally "ParentlUId" with a lowercase L).

---

## 4. Tasks (`<Tasks>` → `<Task>`)

Observed (Test.L5X has all three task types):

```xml
<Tasks>
  <Task Name="Continuous" Type="CONTINUOUS" Priority="10" Watchdog="500"
        DisableUpdateOutputs="false" InhibitTask="false">
    <Description><![CDATA[Test continuous task]]></Description>
    <ScheduledPrograms>
      <ScheduledProgram Name="MainProgram"/>
    </ScheduledPrograms>
  </Task>
  <Task Name="Event" Type="EVENT" Rate="11" Priority="10" Watchdog="500"
        DisableUpdateOutputs="true" InhibitTask="false">
    <EventInfo EventTrigger="EVENT Instruction Only" EnableTimeout="true"/>
    <ScheduledPrograms>
      <ScheduledProgram Name="EventProgram"/>
    </ScheduledPrograms>
  </Task>
  <Task Name="Periodic" Type="PERIODIC" Rate="10" Priority="10" Watchdog="500"
        DisableUpdateOutputs="false" InhibitTask="false">
    <ScheduledPrograms>
      <ScheduledProgram Name="EPProgram"/>
      <ScheduledProgram Name="NProgram"/>
      <ScheduledProgram Name="Empty"/>
    </ScheduledPrograms>
  </Task>
</Tasks>
```

- `Type` enum (XSD `TaskTypeEnum`): **`CONTINUOUS` | `PERIODIC` | `EVENT`** (required).
- Attributes: `Name`, `Type`, `Priority` (1–15 in practice; 10 observed), `Watchdog` (ms; 500
  observed), `Rate` (ms period; only on PERIODIC/EVENT), `DisableUpdateOutputs`, `InhibitTask`.
- XSD-only: `MaxInterval`, `MinInterval`, `StartTime`, `LastScanTime`, `MaxScanTime`, `Class`, UIds.
- Children: `Description`, `EventInfo` (`EventTrigger` enum incl. `"EVENT Instruction Only"`,
  `"Consumed Tag"`, `"Module Input Data State Change"`, axis triggers…, `EventTag`,
  `EnableTimeout`), `ScheduledPrograms` → `ScheduledProgram Name="..."` (execution order =
  document order).

---

## 5. Programs (`<Programs>` → `<Program>`)

Observed:

```xml
<Programs>
  <Program Name="MainProgram" TestEdits="false" MainRoutineName="Main"
           Disabled="false" UseAsFolder="false">
    <Description><![CDATA[...]]></Description>
    <Tags> ... program-scoped tags ... </Tags>
    <Routines> ... </Routines>
  </Program>
  <Program Name="NProgram" TestEdits="false" MainRoutineName="Main" FaultRoutineName="Fault"
           Disabled="false" UseAsFolder="false">
    <Tags>
      <Tag Name="InOutTag" TagType="Base" DataType="INT" Radix="Decimal" Usage="InOut" .../>
    </Tags>
    <LocalTags>
      <LocalTag Name="LocalBool" DataType="BOOL" Radix="Decimal" ExternalAccess="None"> ... </LocalTag>
    </LocalTags>
    <Routines> ... </Routines>
  </Program>
  <Program Name="EPProgram" Type="EquipmentPhase" TestEdits="false" Disabled="false"
           InitialStepIndex="0" InitialState="Idle" CompleteStateIfNotImpl="StateComplete"
           LossOfCommCmd="None" ExternalRequestAction="None" UseAsFolder="false"
           AutoValueAssignStepToPhase="true" ...> ... </Program>
</Programs>
```

Key facts:
- **There is no `<MainRoutine>` element.** The main routine is named by the `MainRoutineName`
  **attribute** on `<Program>`. (`PreStateRoutineName`, `FaultRoutineName` similarly.)
- `Type` (XSD `ProgTypeEnum`): `Typeless` (default/absent) | `Normal` | `EquipmentPhase`;
  EP programs add `InitialStepIndex`, `InitialState`, `CompleteStateIfNotImpl`, `LossOfCommCmd`,
  `ExternalRequestAction`, `AutoValueAssign*` attributes.
- `UseAsFolder="true"` marks a folder program (observed: `FolderProgram` with empty Tags/Routines).
- Child order (XSD): `Description`, `Tags` (program scope), `Parameters` (AOI-instance parameter
  connections), `LocalTags` (hidden/local tags of AOI instances), `Routines`.
- `Disabled`, `TestEdits`, `Verified`, `EditsExist`, UIds also exist per XSD.

---

## 6. Routines and ladder/ST encoding  ⭐ core of the format

### 6.1 `<Routine>`

```xml
<Routine Name="Main" Type="RLL"> ... </Routine>
<Routine Name="Prescan" Type="RLL"/>          <!-- empty routines are self-closing -->
```

- `Type` enum (XSD `RoutineTypeEnum`): **`RLL` (ladder) | `ST` (structured text) | `FBD` | `SFC` |
  `Typeless` | `External` | `Encrypted`**. ⚠ Not "Ladder"/"FB" — the shorthand codes are RLL/ST/FBD/SFC.
- Other attrs: `SourceKey`, `SourceProtectionType` (source protection), `Verified`, `EncryptReady`,
  UIds.
- Children (XSD order): `Description` (repeatable), then one of `RLLContent` / `FBDContent` /
  `SFCContent` / `STContent` / `ExternalContent`. `Routines` can also contain `<EncodedData>`
  (encoded/protected routine) — not observed in samples.
- `<RLLContent>` may contain an optional `<Labels>` collection (`Label Name` + UId) then `Rung`
  elements; attrs `Use`, `Start`, `Count` (used for partial rung-range exports).

### 6.2 Ladder rungs — **Text-encoded, NOT instruction elements** ⭐⭐

This is the single most important fact for implementers. **Ladder instructions are NOT individual
XML elements.** There are no `<XIC>`, `<OTE>`, `<Branch>` etc. elements anywhere in the format.
Verified three ways: (a) Rockwell-style XSD `RungType` allows exactly one optional `Comment` and one
optional `Text` child; (b) the L5Sharp library (which produces Studio-5000-compatible files) models
`Rung` as `Comment` + `Text` only; (c) every sample rung uses the text form.

```xml
<Rung Number="0" Type="N">
  <Comment><![CDATA[rung annotation text]]></Comment>   <!-- optional -->
  <Text><![CDATA[XIC(Contact1)XIO(Contact2)OTE(Coil);]]></Text>
</Rung>
```

- `Number`: 0-based rung index. `Type`: rung edit-state; observed `"N"` (Normal) on all 62 rungs.
  XSD `RungTypeEnum` also defines: `I, D, IR, rR, R, rI, rN, e, er, dN, dD, dI, dIR` (meanings not
  determinable from samples). XSD also has `UId`, `RungId`, `Verified`.
- `<Comment>`: XSD type allows `LocalizedComment`/`Value` children; samples use plain CDATA.
- `<Text>`: the rung's logic in **L5K "neutral text"** (see §6.3), normally wrapped in CDATA.
- A rung with no logic has `Text` = `";"` (L5Sharp default).

### 6.3 L5K neutral-text grammar (as observed)

- Instructions are `KEY(arg1,arg2,...)` — mnemonic + parenthesized comma-separated operands,
  **no space between instructions**, rungs end with `;`. Whitespace is generally insignificant
  (some files put spaces inside branch groups).
- **Series** connections: instructions concatenated: `XIC(a)XIO(b)OTE(c);`
- **Parallel branches**: a `[ ... ]` group; comma-separated elements inside the group are parallel
  branches. A branch element is either a single instruction or a full series chain.
- **Member/instance suffixes**: `Timer_StartDelay.DN`, `Timer_StartDelay.TT`,
  `Counter_TotalPartsProduced.ACC`, UDT members `Input_Data.Pt00.Data`, `TestComplexTag.SimpleMember.BoolMember`.
- **Module tag paths**: `IO_R4_INJ_FLEX:5:I`, `FlexIO:1:I.Ch00.RollingTimestamp`,
  `Local_Mod_8` style producer refs; EngineeringUnit operands use leading dot: `.CH00.DATA`.
- **Array elements in operands**: `LocalArray[0]`, `Ref_Data[i]`; multi-dim `[0,0,0]` (seen in data,
  not in observed rung text).
- **AOI instance calls**: `AOIName(InstanceTag,param1,param2,...);` — first argument is the
  instance tag name, remaining arguments are the parameter connections (constants or tag refs).
- `?` appears as an operand placeholder (observed as 3rd arg of `TON`/`CTU`); exact semantics not
  determinable from samples (§12).
- Constants appear inline: decimal (`1234`, `999999`), and per L5K literal syntax elsewhere:
  `16#hex`, `8#oct`, `2#bin`, strings `'$...'`.

**Verbatim rung examples (real samples):**

Series + MOV (Main.L5X, v32):
```xml
<Rung Number="0" Type="N">
<Text>
<![CDATA[XIC(LocalBool)MOV(1234,LocalDint);]]>
</Text>
</Rung>
```

Seal-in circuit with parallel branch (conveyor file — synthetic but schema-conformant):
```xml
<Text><![CDATA[[XIC(PushButton_Green_Start),XIC(Bit_SealIn_ConveyorRunning)]XIO(PushButton_Red_Stop)OTE(Bit_SealIn_ConveyorRunning);]]></Text>
```

Timer + done-bit usage (conveyor):
```
XIC(Bit_SealIn_ConveyorRunning)TON(Timer_StartDelay,3000,?);
XIC(Bit_SealIn_ConveyorRunning)XIC(Timer_StartDelay.DN)XIO(PushButton_Mushroom_EmergencyStop)XIC(Sensor_Gate_SafetyDoorClosed)OTE(Motor_Conveyor_RunCommand);
XIC(Motor_Conveyor_RunCommand)XIC(Timer_StartDelay.TT)OTE(Light_Amber_BatchComplete);
```

Counter + one-shot + reset + compare (conveyor):
```
XIC(Sensor_PhotoEye_PartDetected)ONS(Bit_OneShot_PartEdge)CTU(Counter_TotalPartsProduced,999999,?);
XIC(PushButton_Blue_Reset)RES(Counter_TotalPartsProduced);
GEQ(Counter_TotalPartsProduced.ACC,Tag_HowManyPartsBeforeStopping)OTE(Bit_BatchComplete);
```

Multi-branch rung from real project (Rung1_from_Main.L5X, v33):
```
[XIC(Input_Data.Pt00.Data) OTE(Ch0.ChData) ,XIC(Input_Data.Pt00.Fault) OTE(Ch0.ChFault) ];
```

16-way parallel branch (same file):
```
[XIC(Input_Data.Pt00.Fault) ,XIC(Input_Data.Pt01.Fault) ,XIC(Input_Data.Pt02.Fault) ,... ,XIC(Input_Data.Pt15.Fault) ]OTE(IO_Faults);
```

AOI instance invocation (same file; instance tag `INJ_R4Module5AOI` of UDT/AOI type `aoi5094IB16`):
```
aoi5094IB16(INJ_R4Module5AOI,IO_R4_INJ_FLEX:5:I,IO_R4_Faults.INJ_S05.Faulted,di_13XS_101,di_13XS_201,Spare_DI_Channel_5094,...,Spare_DI_Channel_5094);
```

Event-task rung (Test.L5X): `EVENT(Event);`

**Instruction mnemonics observed**: `XIC, XIO, OTE, OTL, TON, CTU, RES, ONS, GEQ, MOV, JSR, EVENT`
(conveyor/Test files). `JSR(Routine_Name,0,0)` — routine call with two trailing numeric operands
(observed form `JSR(name,0,0);`). L5Sharp's known-instruction set additionally includes XIO/OSF/TOF/
RTO/CTD/MC/MPB/MSB/JMP/LBL/MSG/GSV/SSV/MOT comparison & math mnemonics (LIM, LES, LEQ, EQU, NEQ,
GRT, GEQ, SIN, COS, TAN, …) but only the above were verified in samples.

### 6.4 Structured Text (ST) encoding

`<STContent>` contains one `<Line Number="N">` per source line (0-based), each line's text in
CDATA. Blank lines and leading tabs are preserved verbatim.

Verbatim (ST.L5X, v32):
```xml
<STContent>
<Line Number="0">
<![CDATA[SimpleBool := TestComplexTag.SimpleMember.BoolMember;]]>
</Line>
<Line Number="1">
<![CDATA[]]>
</Line>
<Line Number="2">
<![CDATA[if SimpleDint >= 1000 then]]>
</Line>
<Line Number="3">
<![CDATA[	SimpleBool := 0;]]>
</Line>
<Line Number="4">
<![CDATA[end_if;]]>
</Line>
...
<Line Number="8">
<![CDATA[elsif not SimpleBool and SimpleInt >= 100 then]]>
</Line>
```

Verbatim (AOI `Logic` routine, Array_RSUM, v35) showing comments and loops:
```xml
<Routine Name="Logic" Type="ST">
<STContent>
<Line Number="1"><![CDATA[/*]]></Line>
<Line Number="2"><![CDATA[	AO_Array_RSUM]]></Line>
<Line Number="3"><![CDATA[*/]]></Line>
<Line Number="5"><![CDATA[SIZE(Ref_Data, 0, Size);]]></Line>
<Line Number="6"><![CDATA[Sum := 0.0;]]></Line>
<Line Number="9"><![CDATA[while (i < Size) do]]></Line>
<Line Number="10"><![CDATA[	Sum := Sum + Ref_Data[i];]]></Line>
<Line Number="12"><![CDATA[end_while;]]></Line>
<Line Number="14"><![CDATA[Val := Sum;]]></Line>
</STContent>
</Routine>
```

Observations: IEC-style keywords (`if/then/elsif/else/end_if`, `while/do/end_while`, `:=`),
`SIZE(src, 0, dest)` instruction form, `/* */` block comments; L5Sharp's tokenizer also accepts
`//` line comments and treats `:` `;` `?` `.` `[` `]` `(` `)` `,` as structural tokens. ST is stored
as plain source — no per-statement XML structure. XSD: `STContentType` has attrs `Use/Start/Count/
OnlineEditType`; `STLineType` has attr `Number` and mixed content.

### 6.5 FBD / SFC (not sampled)

XSD defines rich element-based content: `FBDContent/Sheet` with `IRef/ORef/ICon/OCon` (ID, X, Y
coordinates, Operand/Name), `Block` (Type, ID), `AddOnInstruction`, `GSV/SSV/JSR/SBR/RET`, `Wire`,
`FeedbackWire`, `TextBox`, `Attachment`; SFC has `Branch BranchType=...` etc. **No samples** — treat
as underspecified (§12).

---

## 7. Tags

### 7.1 Where tags live

- Controller scope: `<Controller>/<Tags>` (there is **no** `ControllerTags` element).
- Program scope: `<Program>/<Tags>`.
- AOI definitions: `<LocalTags>` + `<Parameters>`; AOI **instances** in programs use `<Tags>`
  (instance tags, `Usage` attr) + `<LocalTags>`/`<Parameters>`.
- Tag element name is always `<Tag>`; collections are `<Tags>` (XSD `TagCollection`, attrs `Use`,
  UIds).

### 7.2 `<Tag>` attributes (observed)

| Attribute | Example / values |
|---|---|
| `Name` | `PushButton_Green_Start`, `Timer_StartDelay`, `MyArray` |
| `TagType` | `Base` \| `Alias` \| `Produced` \| `Consumed` (XSD `TagTypeEnum`) |
| `DataType` | `BOOL, SINT, INT, DINT, LINT, USINT, UINT, UDINT, ULINT, REAL, LREAL, STRING`, UDT names (`SimpleType`, `aoi5094IB16`, `SFC_ACTION`, `ALARM_ANALOG`, `PS:MVI56E_MCM:I:0`), **not** `STRING[n]` (never observed) |
| `Dimensions` | array dims; on Tag **space-separated**: `Dimensions="1 1 2"`, `Dimensions="5"`; inside `<Array>` data **comma-separated**: `Dimensions="1,1,2"` |
| `Radix` | `Decimal, Hex, Octal, Binary, Float, ASCII, Unicode, Date/Time, General, Exponential, NullType, UseTypeStyle` (XSD `RadixEnum`) |
| `Constant` | `true`/`false` |
| `ExternalAccess` | `Read/Write` \| `Read Only` \| `None` |
| `Usage` | `Input` \| `Output` \| `InOut` (on AOI-instance parameter tags; XSD also `Normal, Local, Static, NULL`) |
| `AliasFor` (+`AliasBase`) | alias target tag name; observed `<Tag Name="AliasTag" TagType="Alias" Radix="Decimal" AliasFor="Another" .../>` |
| `OpcUaAccess` | `"None"` — present on v33+ exports; absent in v32 files |
| XSD-only (unobserved) | `IO`, `Scope`, `CanForce`, `FullName`, `DataExchangeId`, `OldName`, UIds |

### 7.3 `<Tag>` children (XSD order; observed marked)

`BaseDescription` (unobserved), `Comments` (CommentCollection; unobserved), `ConsumeInfo`
(observed), `Data` (observed), `Description` (observed, CDATA), `ForceData` (unobserved),
`ProduceInfo` (observed).

```xml
<ProduceInfo ProduceCount="1" ProgrammaticallySendEventTrigger="false" UnicastPermitted="true"
             MinimumRPI="0.200" MaximumRPI="536870.900" DefaultRPI="0"/>
<ConsumeInfo Producer="Local_Mod_8" RemoteTag="Member" RemoteInstance="0" RPI="20" Unicast="true"/>
```

### 7.4 Tag values: the `<Data>` element

Each tag that carries a value has **two (or more) `<Data>` elements**, one per format:

```xml
<Tag Name="PushButton_Green_Start" TagType="Base" DataType="BOOL" Radix="Decimal" Constant="false" ExternalAccess="Read/Write">
  <Description><![CDATA[The GREEN button...]]></Description>
  <Data Format="L5K"><![CDATA[0]]></Data>
  <Data Format="Decorated"><DataValue DataType="BOOL" Radix="Decimal" Value="0"/></Data>
</Tag>
```

Observed `Format` values: **`L5K`**, **`Decorated`**, **`String`** (strings only; has `Length`
attr), **`Alarm`** (analog/digital alarm config tags). `L5K` = the L5K literal in CDATA;
`Decorated` = structured XML (§7.5). XSD `Data` type also allows `AlarmAnalogParameters`,
`AlarmConfig`, `AlarmDigitalParameters`, `Array`, `AxisParameters`, `CoordinateSystemParameters`,
`DataValue`, `MessageParameters`, `MotionGroupParameters`, `Structure` children; attrs `Format`,
`Length`.

**L5K literal formats observed:**
- BOOL/int: `0`, `4`, `999999`, `-128`
- Hex: `16#0020_0000` (CIP `16#` prefix, `_` digit grouping); octal `8#000_000`,
  `8#00_000_002_322`; binary `2#0000_..._0000`, `2#0`
- REAL: `0.00000000e+000` (scientific, 8 decimals) in L5K; `0.0` in Decorated
- STRING: `[LEN,'$HH$HH...']` — logical length, then every allocated character as `$` + 2 hex
  digits. Verified: empty STRING-82 tag → `LEN=0` + 82 `$00` pairs (full capacity buffer).
- Structure/UDT value: `[m0,m1,...]` in member order, nesting recursively;
  e.g. SFC_ACTION → `[2097152,0,0,0]`; SimpleType → `[0,0,0,0,0,0.00000000e+000]`
- Array value: `[v0,v1,...]`; arrays of structs nest brackets; array-of-arrays doubly nested.
- Radix in L5K text may mix (`2#0` inside otherwise-decimal arrays — observed in TestArrayOfArray).

### 7.5 Decorated data model (XSD + observed)

- Scalar: `<DataValue Name? DataType Radix Value ForceValue?/>` — `Value` encoded per `Radix`
  (e.g. `16#00`, `8#000_000`, `'…'` ASCII strings with `$HH` escapes inside).
- UDT instance: `<Structure Name? DataType="UDTName">` containing, in member order:
  `<DataValueMember Name DataType Radix? Value/>`, nested `<StructureMember Name DataType>`
  (recursively containing the same), `<ArrayMember Name DataType Dimensions Radix?>` with
  `<Element Index="[i]" Value/>` children.
- Plain array: `<Array DataType Dimensions Radix?>` + `<Element Index="[0,0,0]" Value="0"/>`.

Verbatim (Test.L5X program tag):
```xml
<Data Format="Decorated">
  <Structure DataType="SFC_ACTION">
    <DataValueMember Name="Status" DataType="DINT" Radix="Hex" Value="16#0020_0000"/>
    <DataValueMember Name="A" DataType="BOOL" Value="0"/>
    <DataValueMember Name="Q" DataType="BOOL" Value="0"/>
    <DataValueMember Name="PauseTimer" DataType="BOOL" Value="1"/>
    <DataValueMember Name="PRE" DataType="DINT" Radix="Decimal" Value="0"/>
    <DataValueMember Name="T" DataType="DINT" Radix="Decimal" Value="0"/>
    <DataValueMember Name="Count" DataType="DINT" Radix="Decimal" Value="0"/>
  </Structure>
</Data>
```

Verbatim (array tag, note Tag `Dimensions="1 1 2"` vs Array `Dimensions="1,1,2"`):
```xml
<Tag Name="TestArray" TagType="Base" DataType="DINT" Dimensions="1 1 2" Radix="Decimal" Constant="false" ExternalAccess="Read/Write" OpcUaAccess="None">
  <Data Format="L5K"><![CDATA[[0,0]]]></Data>
  <Data Format="Decorated">
    <Array DataType="DINT" Dimensions="1,1,2" Radix="Decimal">
      <Element Index="[0,0,0]" Value="0"/>
      <Element Index="[0,0,1]" Value="0"/>
    </Array>
  </Data>
</Tag>
```

### 7.6 STRING tags

- Declared simply `DataType="STRING"` (no `[n]` suffix anywhere in samples).
- Length/capacity is implied by the data: L5K `[LEN,'$HH…']` carries the full allocated buffer
  (82 `$00` bytes for the default STRING-82), plus a separate
  `<Data Format="String" Length="0"><![CDATA['']]></Data>` element carrying the logical string in
  single quotes.
- UDT members: `<Member Name="StringArray" DataType="STRING" Dimension="5" Radix="NullType" .../>`
  (Dimension = array count of STRINGs; `0` = scalar STRING member).
- `ExportOptions` flag `NoStringData` suppresses the `String`-format Data (seen on the rung-scoped
  export).

### 7.7 Alarm tags

`DataType="ALARM_ANALOG"` (or digital) tags carry `<Data Format="Alarm">` containing
`<AlarmAnalogParameters .../>` (huge attribute set: EnableIn, InFault, HHEnabled, HEnabled,
LEnabled, LLEnabled, AckRequired, Prog/OperAckAll, per-level *ProgAck/*OperAck, suppress/shelve/
disable flags, In, HHLimit/HHSeverity, …, Deadband, ROCPosLimit, ROCPeriod — all observed verbatim
in Test.L5X) and `<AlarmConfig/>`. XSD types: `ALMAType`, `AlarmConfigType`, `ALMDType`.

---

## 8. DataTypes (UDTs) — `<DataTypes>` → `<DataType>`

```xml
<DataTypes Use="Context">
  <DataType Name="DI_5094IB16" Family="NoFamily" Class="User">
    <Description><![CDATA[Digital Input 5094-IB16 Structure]]></Description>
    <Members>
      <Member Name="ZZZZZZZZZZDI_1756IB30" DataType="SINT" Dimension="0" Radix="Decimal" Hidden="true" ExternalAccess="Read/Write"/>
      <Member Name="ChData" DataType="BIT" Dimension="0" Radix="Decimal" Hidden="false" Target="ZZZZZZZZZZDI_1756IB30" BitNumber="0" ExternalAccess="Read/Write">
        <Description><![CDATA[Channel Data]]></Description>
      </Member>
      ...
    </Members>
  </DataType>
</DataTypes>
```

- `DataType` attrs: `Name`, `Family` (`NoFamily` | `StringFamily`), `Class` (`User` |
  `ProductDefined` | `IO`), `Size`, `Use`, UIds (XSD).
- `Member` attrs: `Name`, `DataType` (base type, UDT name, `BIT`, `STRING`), **`Dimension`**
  (singular; 0 = scalar, n = array of n), `Radix`, `Hidden`, `Target`+`BitNumber` (BIT member that
  aliases a bit of a hidden parent member), `ExternalAccess`; XSD adds `Size, Offset, MinValue,
  MaxValue, DefaultValue`.
- `Dependencies` → `<DataTypeDependency Type Name/>` (XSD) for cross-type references.
- ⚠ Member arrays use `Dimension`, tag arrays use `Dimensions` — different names, both real.
- No `STRING[n]` and no `DataTypes/DataTypes/...` nesting observed; nested UDTs reference by name.

---

## 9. AddOnInstructionDefinitions → `<AddOnInstructionDefinition>`

Verbatim skeleton (Array_RSUM, v35 — full file is 3.8 KB and worth reading):

```xml
<AddOnInstructionDefinition Use="Target" Name="AO_Array_RSUM" Revision="1.0" Vendor="Jeremy Medders"
  ExecutePrescan="false" ExecutePostscan="false" ExecuteEnableInFalse="false"
  CreatedDate="2016-12-14T18:34:14.091Z" CreatedBy="APEX\Jeremy"
  EditedDate="2023-01-19T01:50:43.729Z" EditedBy="APEX\Jeremy" SoftwareRevision="v35.00">
  <Description><![CDATA[Finds the sum of an array of REAL.]]></Description>
  <Parameters>
    <Parameter Name="EnableIn" TagType="Base" DataType="BOOL" Usage="Input" Radix="Decimal"
               Required="false" Visible="false" ExternalAccess="Read Only">...</Parameter>
    <Parameter Name="EnableOut" TagType="Base" DataType="BOOL" Usage="Output" .../>
    <Parameter Name="Ref_Data" TagType="Base" DataType="REAL" Dimensions="1" Usage="InOut"
               Radix="Float" Required="true" Visible="true" Constant="true">...</Parameter>
    <Parameter Name="Val" TagType="Base" DataType="REAL" Usage="Output" Radix="Float" ...>
      <DefaultData Format="L5K"><![CDATA[0.00000000e+000]]></DefaultData>
      <DefaultData Format="Decorated"><DataValue DataType="REAL" Radix="Float" Value="0.0"/></DataValue></DefaultData>
    </Parameter>
  </Parameters>
  <LocalTags>
    <LocalTag Name="Sum" DataType="REAL" Radix="Float" ExternalAccess="None">
      <DefaultData Format="L5K">...</DefaultData>
      <DefaultData Format="Decorated">...</DefaultData>
    </LocalTag>
    ...
  </LocalTags>
  <Routines>
    <Routine Name="Logic" Type="ST"><STContent>...</STContent></Routine>
  </Routines>
</AddOnInstructionDefinition>
```

- Attrs: `Name`, `Revision` (+`RevisionExtension`), `Vendor`, `ExecutePrescan`, `ExecutePostscan`,
  `ExecuteEnableInFalse`, `CreatedDate/CreatedBy/EditedDate/EditedBy` (ISO 8601 — note: AOI dates
  are ISO, root/controller dates are ctime-style), `SoftwareRevision` (here `"v35.00"` — with `v`
  prefix, unlike the root's `"35.00"`), `Class`, `OriginalLibrary/OriginalName/OriginalRevision/
  OriginalVendor`, `AddedToProject`, `SourceKey`, `SourceProtectionType` (XSD).
- Children (XSD order): `Description`, `RevisionNote`, `AdditionalHelpText`, `Parameters`,
  `LocalTags`, `Tags`, `Routines`, `Dependencies`, `SignatureHistory`.
- `Parameter` attrs: `Name`, `TagType`, `DataType`, `DataTypeUId`, `Dimensions`, **`Usage`
  (required)** (`Input|Output|InOut|Static|Local|Normal`), `Radix`, `Required`, `Visible`,
  `Constant`, `ExternalAccess`, `Verified`; children `Comments`/`DefaultData`/`Description`.
  `EnableIn`/`EnableOut` are implicit system parameters (observed as regular Parameters).
- `LocalTag` attrs: `Name`, `DataType`, `Radix`, `ExternalAccess` (+ Comments/DefaultData/
  Description children).
- AOI **instances** are ordinary `Base` tags with `DataType` = AOI name (e.g.
  `<Tag Name="INJ_R4Module5AOI" TagType="Base" DataType="aoi5094IB16" .../>`); calls appear in rung
  text per §6.3.
- `<AddOnInstructionDefinitions>` may also contain `<EncodedData>` (protected AOI) per XSD —
  not observed.

---

## 10. Modules / IO — `<Modules>` → `<Module>`

```xml
<Module Name="Local" CatalogNumber="1756-L84E" Vendor="1" ProductType="14" ProductCode="167"
        Major="36" Minor="11" ParentModule="Local" ParentModPortId="1" Inhibited="false" MajorFault="true">
  <EKey State="Disabled"/>
  <Ports>
    <Port Id="1" Address="1" Type="ICP" Upstream="false"><Bus Size="10"/></Port>
    <Port Id="2" Type="Ethernet" Upstream="false"><Bus/></Port>
  </Ports>
</Module>
<Module Name="Test" CatalogNumber="5094-AENTR/A" Vendor="1" ProductType="12" ProductCode="253"
        Major="4" Minor="1" ParentModule="Local" ParentModPortId="2" Inhibited="true"
        MajorFault="false" SafetyEnabled="false">
  <EKey State="CompatibleModule"/>
  <Ports>...</Ports>
  <Communications>
    <ConfigData ConfigSize="0"><Data Format="L5K"><![CDATA[[4,4]]]></Data></ConfigData>
    <Connections>
      <Connection Name="Output" RPI="5000" Type="Output" EventID="0"
                  ProgrammaticallySendEventTrigger="false" Unicast="false">
        <InputTag ExternalAccess="Read/Write" OpcUaAccess="None">
          <Data Format="Decorated">
            <Structure DataType="PS:MVI56E_MCM:I:0">
              <ArrayMember Name="Data" DataType="INT" Dimensions="250" Radix="Decimal">
                <Element Index="[0]" Value="0"/> ...
```

- Attrs: `Name` (`"Local"` for the controller itself), `CatalogNumber`, `Vendor` (numeric ID; 1 =
  Rockwell), `ProductType`, `ProductCode`, `Major`, `Minor`, `ParentModule`, `ParentModPortId`
  (required), `Inhibited`, `MajorFault`, `SafetyEnabled`, `ConfigMethod`, `Mode`, `DtlsFileName`,
  `ConfigCode`, `ControlNetSignature`, `ShutdownParentOnFault`, `UserDefined*` overrides, `Throttle`,
  `DriverType` (XSD).
- `EKey State`: observed `ExactMatch`, `Disabled`, `CompatibleModule`.
- `Port`: `Id`, `Address`, `Type` (`ICP` | `Ethernet`), `Upstream`; child `<Bus Size?>`.
- `Communications` (module-level; XSD `CommunicationsType`): children `ConfigData` (ConfigSize,
  DataType, Dimension + Data), `ConfigScript`, `ConfigTag`, `Connections` → `Connection`
  (`Name`, `RPI`, `Type` e.g. `Output`/`StandardDataDriven`, `InputSize`, `OutputSize`, `EventID`,
  `Priority="Scheduled"`, `InputConnectionType="Unicast"`, `InputProductionTrigger="Cyclic"`,
  `ConnectionPath="20 04 24 a5 2c 6a 2c 8b"`, `InputTagSuffix="I"`, `OutputTagSuffix="O"`, …) with
  `<InputTag>`/`<OutputTag>` children carrying `ExternalAccess`, `OpcUaAccess`, `Data`, and
  **`EngineeringUnits`**:

```xml
<EngineeringUnits>
  <EngineeringUnit Operand=".CH00.DATA"><![CDATA[%]]></EngineeringUnit>
  ...
</EngineeringUnits>
```

  (This is the only `EngineeringUnits` construct found — it is an element under connection
  InputTag/OutputTag, **not** a Tag attribute. Not in the v38 XSD.)
- `ExtendedProperties` (module-level per XSD, `xs:any` content) — declared but not observed with
  content.
- Module tag addressing seen in operands: `<ModuleTagPath>:<slot>:<I|O suffix>.<member>`, e.g.
  `IO_R4_INJ_FLEX:5:I`, `FlexIO:1:I.Ch00.RollingTimestamp`, `PS:MVI56E_MCM:I:0` (as a DataType for
  I/O structure tags).

---

## 11. Cross-cutting facts for implementers

### 11.1 Top schema facts (summary)

1. **Ladder logic is stored as L5K neutral text inside `<Rung>/<Text>`** (branches as `[a,b]`
   groups), not as instruction elements; ST is stored as plain `<Line>` text. A clean-room
   implementation needs an L5K rung-text parser/serializer, not an XML instruction tree.
2. Root is always `<RSLogix5000Content>` (no namespaces); `SoftwareRevision` encodes the Studio
   version; `SchemaRevision="1.0"`; partial exports use `Use="Context"/"Target"` scoping.
3. Routine types are `RLL`/`ST`/`FBD`/`SFC` (not "Ladder"/"FB"); the program's main routine is the
   `MainRoutineName` **attribute**, there is no `<MainRoutine>` element.
4. Tag data is dual-encoded (`Format="L5K"` + `Format="Decorated"`; also `String`/`Alarm`), with
   CIP-style literals (`16#…`, `8#…`, `2#…`, `$HH` string escapes, `0.00000000e+000` reals).
5. Arrays: `Dimensions` attr (space-separated on Tag, comma-separated in data) +
   `<Element Index="[i,j,k]" Value>`; UDT members use singular `Dimension`; member/instance access
   is dotted text (`.DN`, `.TT`, `.ACC`, `.EN`-style suffixes on UDT/AOI instances).

### 11.2 Naming quirks to replicate exactly

- `RLLContent` (not `LadderContent`), `STContent`, `FBDContent`, `SFCContent`.
- `RSLogix5000Content` root name persists even for Studio 5000 (v3x) files.
- XSD attribute typo `ParentlUId` on tags (if you generate UIds).
- Trailing space observed in `TargetRevision="1.0 "`.
- Attribute `Format="L5K"` vs element name `Data`; `<Data Format="String" Length="0">` for strings.

### 11.3 XSD vs samples — known XSD gaps

The v38 XSD does **not** define (but real samples contain): `ParameterConnections`/
`ParameterConnection`, `EngineeringUnits`/`EngineeringUnit`, `OpcUaAccess` attribute, module
`SafetyEnabled` is defined but several v36 Controller attrs (`AutoDiagsEnabled`,
`WebServerEnabled`) are not. Conversely the XSD defines elements no sample uses (`CommPorts`,
`EthernetNetwork`, `InternetProtocol`, `QuickWatchLists` — except QuickWatch in Test.L5X,
`ForceData`, `EncodedData`, `ExternalContent`). Treat samples + XSD together as ground truth; where
they conflict, prefer samples for existence/shape, XSD for enumerations/order.

---

## 12. Could NOT determine from the samples

1. **Full L5K neutral-text grammar** — only ~15 instruction mnemonics were observed; operand typing
   rules, implicit operands, and the exact meaning of `?` (seen as 3rd TON/CTU arg — presumably a
   "default/unspecified" placeholder) are unverified.
2. **Rung `Type` edit-state codes** other than `N` (`I, D, IR, rR, R, rI, rN, e, er, dN, dD, dI, dIR`)
   — meanings unknown.
3. **FBD and SFC content encoding** — XSD-only; no samples downloaded.
4. **`EncodedData`** (source-protected/encrypted routines & AOIs) representation.
5. **`ExportOptions` flag semantics** — inferred from names/position only (e.g. that `NoStringData`
   suppresses `Format="String"` data is consistent but unproven).
6. **Round-trip fidelity** — whether Studio 5000 regenerates everything from `<Text>` (it appears
   to, since no structured rung data exists) and how it handles hand-edited Text.
7. **`STRING[n]` references** — never observed; STRING length only implied via Data payloads.
8. **ForceData / forces** representation — no sample contains forces.
9. **`LocalizedComment`** multi-language rung/tag comments — XSD-only.
10. **Studio-version differences** — only v32.02, v33.01, v35, v36, v37 headers observed; per-version
    attribute deltas beyond `OpcUaAccess`/`AutoDiagsEnabled`/`WebServerEnabled` not systematically
    compared (v38 XSD exists but no v38 sample).
11. **XSD provenance** — benmusson/l5x-schema has no README; assumed faithful transcription of
    Rockwell's schema but unconfirmed.
12. Whether real Studio 5000 exports always include the UTF-8 BOM and CRLF (our "real" samples were
    tool-written with LF+BOM; the synthetic one was CRLF no-BOM).

---

## 13. Recommended next steps for OpenLogix5000

1. Implement the `<Text>` L5K rung parser first (tokenizer per L5Sharp's `NeutralText`: operators,
   structural `( ) [ ] , . : ; ?`, identifiers, literals, `'…'` strings with `$HH` escapes, `//` and
   `/* */` comments) — it is the heart of ladder I/O.
2. Model `Data` as (Format → payload) pairs and keep both L5K and Decorated representations in sync
   on write, exactly as Studio does.
3. Validate against `schema-reference.l5x-v38.xsd` but whitelist the §11.3 gap elements.
4. Keep the four L5Sharp full/partial samples as round-trip regression fixtures; add at least one
    genuine Studio-5000-exported file (none of the downloaded "real" files can be *proven* to come
    straight from Studio — all are from tool/library repos) before trusting write compatibility.