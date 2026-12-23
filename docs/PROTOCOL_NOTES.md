# PROTOCOL_NOTES — OpenLogix5000 protocol knowledge

Everything in this file was established from primary sources available to the project:
Rockwell's published Studio 5000 help (crawled into `docs\raw-help\`, digested into
`docs\compiled\`), the public L5X schema research (`docs\L5X_SCHEMA.md`), pylogix-verified
wire layouts, and the RM516 DF1 specification as ported from the predecessor project.
Items that still need real hardware are listed in `HARDWARE_PENDING.md`.

---

## 1. EtherNet/IP + CIP (comms layer, `src\OpenLogix5000.Core\Comm\`)

### Transport
- EtherNet/IP encapsulation over TCP port **44818**; ListIdentity discovery over
  **UDP 44818** with broadcast enabled (`CipClient.ListIdentity` sets `EnableBroadcast`;
  Who Active defaults to 255.255.255.255 or a comma-separated host list).
- Session bring-up: **RegisterSession** (EIP command **0x0065**) then unconnected CIP
  messaging via **SendRRData** (**0x006F**, UCMM); the reply's CPF items are walked to the
  unconnected-data item (0x00B2). Connection services live in class 0x06
  (`SvcForwardOpen` 0x54 / `SvcForwardClose` 0x4E — see `CipConstants.cs`). The unregister
  session reply must be drained before closing.
- All of the above is validated end-to-end against the bundled simulated PLC server
  (11 CIP smoke tests); hardware confirmation pending (HARDWARE_PENDING.md).

### Data types & tag services
- Symbolic tag access is routed by service (read/write tag services in `CipConstants.cs`),
  with CIP data-type codes per `Model\DataTypes.cs`: **BOOL = 0xC1** (1 byte, bit semantics
  in rung context); **STRING = type 0xA0 with struct handle 0x0FCE** (libplctag/pylogix
  value) — DINT length header + data area, default capacity 82, total wire size 88 bytes
  (pylogix pads the data area to 84).
- **TIMER wire layout (pylogix-verified):** status DINT @0 (EN bit31, TT bit30, DN bit29),
  PRE DINT @4, ACC DINT @8. Engine + simulated server agree on this layout.
- **COUNTER wire layout:** PRE @0, ACC @4, status byte @8 (DN b0, OV b1, UN b2, CU b3,
  CD b4). Bit assignment is an *inference* — pending hardware (see HARDWARE_PENDING.md).
- **CONTROL layout (FFL/FFU):** internal simulator layout LEN@0, POS@4, status byte@8
  (EN b0, DN b1, EM b2, EU b3). Member *names* are official; the wire layout is not.
- CIP error replies are **3 bytes** (add-status + extra-size + status); drain them fully.
- `RemoveLastSegment` mutates the path — capture `BitIndex` before calling it.

### Simulated PLC server
- `SimulatedPlcServer` implements the same CIP surface as the client expects (identity,
  list identity, read/write tag, session register/unregister) so **online mode is identical
  for simulator and hardware** — the UI always goes through the real driver objects.

---

## 2. DF1 full-duplex protocol (`src\OpenLogix5000.Core\Comm\Df1.cs`)

Ported from the predecessor project (`D:\Strata\Workspace\OpenLogix\src\OpenLogix.Core\Comm\`,
read-only reference) with RM516 provenance preserved in code comments.

- Frame: `DLE STX [DLE ETX [STS] payload ETX [check-lo check-hi]]`; DLE stuffing (0x10 doubled)
  applies to payload and check bytes; **the check is never stuffed**.
- CRC-16/ARC (poly 0xA001, init 0, no reflect, final xor 0) — golden vector "123456789" →
  **0xBB3D** (smoke-tested). CRC covers data + ETX, low byte first. BCC excludes ETX
  (XOR of all bytes between STX and ETX).
- Reply flag 0x40 ORs the STS byte; `STS == 0xF0` is the error frame (session raises
  `Df1Exception`). Address field: file 0..254 as a single byte, else `0xFF` + 16-bit LE;
  element/word counts follow the same rule.
- Read command 0x0F, write 0x10 (with 0xA2/0xAA subsequence for multi-word writes per the
  predecessor's proven implementation), ACK 0x06, NAK 0x15.
- `Df1SimulatedPlc` seeds N7 integer files (type 0x89) from the project via `Df1TagMap`
  (controller tags then program tags, sequential non-overlapping word allocation, REAL packed
  as IEEE-754 bits, unsupported types skipped).
- 9 smoke tests cover CRC/BCC vectors, stuffing, corruption rejection, session read/write,
  extended address fields, NAK exhaustion, and tag-map allocation.

---

## 3. L5X / L5K / .olx5 persistence

- **L5X** (Rockwell XML): reader/writer validated against 3 reference fixtures in `ref-l5x\`;
  schema digest in `docs\L5X_SCHEMA.md`. Ladder content is L5K-neutral text inside
  `<Rung>/<Text>`; routines are RLL/ST/FBD/SFC; `MainRoutineName` attribute; tags carry
  dual-encoded data (value + description).
- **L5K rung text** is the internal canonical ladder form:
  `instruction := MNEMONIC '(' [ operand { ',' operand } ] ')'` — zero operands allowed
  (`NOP();`), operands are tag names, immediates (`1234`, `16#FF`), or quoted strings
  (`'hello '`). The same parser feeds the engine, the L5X writer, and the ladder text editor.
- **.olx5** is this project's native JSON project format (model round-trip tested, 7 smoke
  tests) with a backup manager (`backups\`, keep 20, timestamped copies on save).

---

## 4. Scan engine semantics (official help pages, `docs\compiled\sections\`)

- **Prescan** is the first scan: actions apply with power flow; ONS storage initializes to
  prevent a first-scan trigger; CTU `.CU` / CTD `.CD` edge memories set true to prevent
  invalid first-scan counts; FFL/FFU pseudo-operand initialization (`.LEN`/`.POS`) happens
  on prescan only because `.POS` is stateful.
- **Result type follows destination type** (official data-conversion rule): REAL/LREAL
  destinations receive float bits; integral destinations receive truncated integers.
- **Invalid math** (SQRT/LN/LOG of negative, ASIN/ACOS outside [-1,1], MOD by zero) →
  **minor** fault + zero result; controller stays in Program mode. Fault codes 4/25, 4/26,
  4/27 are provisional (HARDWARE_PENDING.md).
- **Integer signedness:** SINT/INT/DINT/LINT are signed; USINT/UINT/UDINT/BYTE/WORD/DWORD/
  LWORD unsigned. (An earlier bug read signed types unsigned and broke negative operands.)
- **CTD** decrements when RCI true and `.CD` false; prescan sets `.CD` true (official
  execution table). The `.DN` completion rule is an inference (`.ACC <= .PRE`) because the
  official flow chart is an image absent from the text capture.
- **FFL/FFU** data actions are derived from the official CONTROL member descriptions
  (`.DN` inhibits loading until `.POS < .LEN`; `.EM`+`.DN` set when `.LEN <= 0` or
  `.POS < 0`; `.EU` guards false unloads) plus SLC-500 FIFO shift semantics; flow charts
  absent from the capture.
- **MEQ** RCO true when `((Source XOR Compare) AND Mask) == 0`.
- **TO_BCD/BCD_TO** pack one decimal digit per nibble (official worked example
  16#12345678 ↔ 12345678).
- **DTOS** converts a REAL source to DINT first, then decimal text; **STOD** truncates a
  floating-point source string; **RTOS** renders REAL with "G9" format.
- **String instructions** use 1-based positions; MID/DELETE/INSERT/CONCAT/FIND operand order
  is official (MID is Source, **Quantity**, **Start**, Dest).
- **EVENT** triggers Exception-type tasks on the next scan (consumed-once flag).
- **OSRI/OSFI** are function-block-only instructions (FBD_ONESHOT structure) — flagged
  `Ladder = false` in the table and deliberately not executed by the ladder engine.
- **CTUD** official form is a single FBD_COUNTER structure (CUEnable/CDEnable edge inputs,
  Reset input, count-up before count-down); the FBD_COUNTER member layout is not in the
  corpus, so the engine ships an interim count-up-only ladder form (documented in the table).

---

## 5. Instruction corpus

- 144 mnemonic rows crawled from the official help (`docs\compiled\_summary_rows.csv`),
  raw pages in `docs\raw-help\`, per-section digests in `docs\compiled\sections\NN_*.md`.
- The instruction table (`InstructionTable.cs`) currently holds **80 entries**; every entry
  implemented from a crawled page carries `Verified = true`. Entries from general knowledge
  are `Verified = false` and are candidates for the verification pass.
- Deferred families (structure/control-dependent or loop machinery): SEL/MUX/ESEL/HLL/SNEG/
  SSUM/RLIM (SELECT/MULTIPLEXER/HL_LIMIT structures), MAVE/MAXC/MINC/MSTD (CONTROL),
  COP/CPS/BSL/BSR/LFL/LFU/FSC/SQP/SSF/SQC/SQL/SQS (CONTROL + array ops), FOR/BRK/JXR
  (loop/jump machinery), PID/FBC. FFL/FFU are now implemented over the CONTROL structure.

---

## 6. PLC tag transfer (upload/download) — `Comm\PlcTransferService.cs`

Moves a Logix **tag database** between a controller (real or simulated) and an OpenLogix5000
project. This is the data-level half of "upload PLC program / download project".

- **Upload** = enumerate the symbol table (Get Attribute All / **service 0x55** on class **0x6B**,
  controller scope + each `PROGRAM:name` scope), read every transferable tag (**0x4C/0x52** with
  fragment continuation), and recreate the declarations (name, type, array shape, initial value)
  in the target project. Existing tags are skipped, never overwritten.
- **Download** = push each transferable tag's current value back (**Write Tag 0x4D**). Atomic and
  STRING internal layouts already match the wire layout, so the payload is a direct copy of the
  instance data. The tag must already exist on the controller — **symbol creation is a proprietary
  service** and is not attempted.
- **Type identification** (`WireValueCodec.TryMapTagName`): atomic types map 1:1 from their CIP
  codes; among struct type **0xA0** only **STRING** is identifiable (fixed 88-byte wire size).
  TIMER and COUNTER are both 12 bytes and UDTs vary, so without the **struct-handle attribute**
  they cannot be told apart and are **skipped, not fabricated**.
- **Deferred (honest):** STRUCT/UDT value+type transfer (needs the struct-handle attribute),
  BOOL arrays (real Logix packs them as DWORD elements — a hardware detail the simulator does not
  reproduce), STRING arrays, program-structure reconstruction, and compiled ladder/logic transfer
  (proprietary Rockwell mechanism outside the public CIP surface).
- Validated end-to-end against the simulated PLC (6 `TransferSuite` tests: upload controller +
  program tags, value/array fidelity, download writes, merge-skip, struct-skip, full
  upload→mutate→download round-trip). Hardware confirmation pending (HARDWARE_PENDING.md).