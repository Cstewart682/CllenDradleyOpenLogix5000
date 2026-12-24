# HARDWARE_PENDING — items awaiting verification on real hardware

OpenLogix5000 is a clean-room reimplementation. Wherever the official documentation was
silent, ambiguous, or carried its detail in images that the text crawl could not capture,
the code carries an explicit `PENDING VERIFICATION` comment and this list. **Nothing here
has been confirmed against a physical controller.** Each item notes what is known, what was
assumed, and how to confirm it.

## Comms / wire formats

| # | Item | Current assumption | How to confirm |
|---|------|--------------------|----------------|
| 1 | COUNTER CIP wire layout | PRE@0, ACC@4, status byte@8 with DN b0, OV b1, UN b2, CU b3, CD b4 (bit order inferred; TIMER layout is pylogix-verified, COUNTER is not) | Read a known COUNTER tag from a Compact/ControlLogix via this client and compare bytes |
| 2 | CONTROL wire layout (FFL/FFU) | Internal simulator layout LEN@0, POS@4, status b8 (EN b0, DN b1, EM b2, EU b3); member names official, layout invented | Download an FFL/FFU program to hardware, read the CONTROL tag bytes |
| 3 | FBD_COUNTER layout (CTUD) | Not defined — official CTUD takes a single FBD_COUNTER operand whose member layout is not in the crawled corpus; engine ships interim count-up-only COUNTER form | Export an L5X containing CTUD from Studio 5000 and read the structure definition |
| 4 | Forward open/close service codes | SvcForwardOpen 0x54 / SvcForwardClose 0x4E (class 0x06), validated only against the bundled simulated server | Connect to real hardware with Who Active + Go Online |
| 5 | CIP tag transfer (upload/download) | Tag-database transfer implemented (`PlcTransferService`: class 0x6B symbol-table enumeration + 0x4C/0x4D read/write). The **struct-handle attribute is now decoded** (list entries carry `0xA0` + handle u16 + UDT-name string), so TIMER/COUNTER/STRING/UDT instances transfer; validated **only against the bundled simulator** | Run Upload/Download against real hardware and compare with Studio 5000 |
| 6 | ListIdentity browse fields | Vendor/type/code/rev/serial/name/state parsed from the standard ListIdentity reply | Verify against a real controller's browse response |
| 7 | DF1 RM516 constants | Ported from the predecessor project with provenance comments (frame format, CRC-16/ARC golden vector 0xBB3D smoke-tested, address-field rules) | Run against a real SLC/MicroLogix over RS-232 DF1 |

## Instruction semantics

| # | Item | Current assumption | How to confirm |
|---|------|--------------------|----------------|
| 8 | Math-status fault codes | Minor Fault(4,25) invalid math, (4,26) conversion parse failure, (4,27) string range violation | Trigger each on hardware and read the fault log codes |
| 9 | FIND not-found result | Result = 0 when the search string is not found (convention; the page's example table was not captured) | Run FIND with a missing substring on hardware |
| 10 | CTD .DN completion rule | Inferred `.ACC <= .PRE` (the official CTD flow chart is an image absent from the text capture) | Compare .DN behavior on hardware vs engine |
| 11 | FFL/FFU data actions | Derived from official CONTROL member descriptions + SLC-500 FIFO shift semantics (flow charts absent) | Run a fill/drain program on hardware |
| 12 | ONS prescan storage | Prescan sets storage TRUE (prevents first-scan trigger) — mirrored from the OSR page's prescan note | Verify first-scan behavior on hardware |
| 13 | TRUNC rounding | Truncation toward zero for REAL/LREAL → integral destinations | Verify negative-value truncation on hardware |
| 14 | CTU .OV behavior | Clamps at int.MaxValue and sets .OV (exact wrap behavior unknown) | Count past overflow on hardware |
| 15 | JSR operand semantics | Operands 1/2 (parameter passing) currently ignored | Verify subroutine parameter behavior on hardware |
| 16 | CTUD down-count | Interim count-up-only (see item 3) | Implement FBD_COUNTER then verify |
| 17 | FAL expression auto-indexing | Array operands inside the FAL expression and array Destinations are auto-indexed at the current .POS; the exact syntax appears only in ladder-diagram images (all eight worked examples are consistent with this) | Build a FAL rung in Studio 5000, export L5X, compare expression text |
| 18 | FAL INC .POS retention | INC mode retains .POS across EnableIn-false (flowchart image missing); ALL mode clears it (official text) | Pulse INC EnableIn on hardware and watch .POS |
| 19 | STD variance divisor | Population (÷N); the official flow-chart image was not captured | Compare STD output on hardware vs engine |
| 20 | Flip-flop / SETD / RESD / MVMT / BTDT struct layouts | Member **names** are official; byte offsets/sizes are the engine's compact convention (BOOLs 0..3, DINTs 4-aligned), same as the other system structs | Export an L5X using FLIP_FLOP_D/JK, SETD, RESD, FBD_MASKED_MOVE, FBD_BIT_FIELD_DISTRIBUTE and compare member offsets |
| 21 | DDT .IN bit position | Compare CONTROL .IN mapped to status byte 2 (engine convention EN b0/DN b1/ER b5; .IN placed at b2) | Read a DDT compare CONTROL from hardware and locate .IN |
| 22 | DDT result-array semantics | Mismatch bit positions written to the Result DINT array at the result-control .POS slot; result control .LEN = capacity (official) but slot-advance behaviour on overflow is inferred | Run DDT with a full Result array on hardware |
| 23 | Filter recursion equations (LPF/HPF/NTCH/DERV/LDL2) | The official Laplace transfer functions / difference equations are image-only in the text capture; engine ships a documented canonical interim (first-order smoother for LPF/HPF/NTCH, backward-difference for DERV, chained lead/lag for LDL2). Member names, types, valid ranges, Status bits and EnableIn/Out/Initialize/ByPass/DeltaT scaffolding are official | Capture the filter equation images from Studio 5000 and compare coefficient output |
| 24 | FSC .IN/.FD status-bit positions | FSC CONTROL .IN mapped to status byte 2 (b2) and .FD to b3, matching the Update-47 DDT convention; the official FSC timing diagrams are image-only | Read an FSC CONTROL from hardware and locate .IN/.FD |
| 25 | REF axis-reference population | REF(Source, Reference) populates a REF_TO_AXIS_* from an AXIS_* source; the AXIS_*/REF_TO_AXIS_*/COORDINATE_SYSTEM type definitions are absent from the captured corpus, so the engine resolves both operands and treats the population as opaque | Import an L5X with a REF instruction and compare the populated reference against hardware |
| 26 | SFC graph semantics (parallel/selection/iteration, stored actions) | The captured corpus documents only the SFC instruction surface (EOT/SFP/SFR); the full SFC graph model is not in the text capture. Engine ships a faithful linear-step substrate: ordered steps + one outgoing transition each, active-step advance on a true condition, SFP pause/resume, SFR reset-to-step (faults 4/85 / 4/89 official). **Update 69** adds the v38-XSD branching surface — `<Branch>` (Selection = first true leg / Simultaneous = all true legs active), `<Leg>`, `<DirectedLink>` (explicit FromID/ToID connections overriding the linear default) and `<Stop>`; a Converge step activates only when every incoming leg has arrived (per-source arrival tracking). The Leg target binding and Branch source binding are OpenLogix5000 extensions (the XSD Leg carries only ID/Force) carried on Leg/@TargetId + @SourceId and mirrored as DirectedLink elements so standard readers keep the graph. Stored actions, SFC timers and iteration loops are still not modelled | Capture an SFC routine's step/transition graph from Studio 5000 and compare advancement against hardware |
| 27 | FBD pin-level wiring (FromParam/ToParam routing) | The v38 XSD `FBDContentType` wires carry FromID/FromParam → ToID/ToParam (pin labels). **Update 70** made execution dependency-sorted (topological/Kahn order, cycle-safe fallback) so block evaluation no longer depends on list order, and the wire model now carries + edits the pin labels end-to-end (model, L5X, native, editor). But every wire still contributes its source's boolean RCO to the target's power flow (rci = OR of sources); true pin-level routing (a wire feeding a specific input pin such as TON.PRE, or reading a named output pin such as .DN) needs a per-instruction pin table, which the captured corpus does not document | Capture FBD pin tables (input/output pin names per instruction) from Studio 5000 and route wires per-pin |
| 28 | ControlNet wire format (unscheduled message transfer) | **Update 71** added the ControlNet driver family: CIP is transport-agnostic, so the driver reuses the exact CIP request/reply code paths over a pluggable `IFieldBusTransport`, with network-number/node addressing (0-99) and a simulated endpoint for offline testing. The ControlNet *physical/transport* layer (unscheduled message transfer framing, scheduled/unscheduled classes, redundant-network media) is proprietary and absent from the captured corpus, so `ControlNetHardwareTransport.Open()` refuses with guidance rather than emitting unverified bytes | Capture a ControlNet unscheduled-message-transfer trace + node config from Studio 5000 / RSLinx and verify the framing |
| 29 | DeviceNet wire format (explicit message to MAC ID) | **Update 71** added the DeviceNet driver family: CIP explicit message directed to a MAC ID (0-63) at 125k/250k/500k baud, reusing the CIP code paths over `IFieldBusTransport`, with a simulated endpoint. The DeviceNet *explicit-message* framing (ODVA Vol 2 CIP + Vol 3 DeviceNet link layer, MAC-ID/connection allocation) is not in the captured corpus, so `DeviceNetHardwareTransport.Open()` refuses with guidance | Capture a DeviceNet explicit-message trace + MAC ID config from Studio 5000 / RSLinx and verify the framing |
| 30 | Remote-adapter chassis enumeration | **Update 71** added the EtherNet/IP remote-adapter driver: a CipClient to the adapter (so tag DB + monitor + transfer work unchanged) plus a chassis/slot topology model and slot targeting. The adapter→chassis *enumeration* (reading the adapter's chassis/assembly object to list real slots/modules) is not in the captured corpus, so the simulated adapter supplies a representative topology and real enumeration is flagged | Capture a 1756-EN2T chassis-object enumeration (class/instance/attrs) and compare the slot map |
| 31 | EtherCAT / SERCOS motion master stack | **Update 71** added the motion driver family: an axis object model (home / move absolute / move relative / jog / stop / fault / reset, trapezoidal position+velocity integration) and a multi-axis `MotionNetworkSession`, fully testable offline. The real EtherCAT (ETG) / SERCOS III *master* wire protocol needs a vendor master stack and is not in the captured corpus, so no physical master is driven; the axis model is the faithful, testable core | Supply an EtherCAT/SERCOS master config + axis capture and compare move/home/fault behaviour |

## Deliberately deferred families (not hardware-blocked, scope decisions)

- **FSC** — file search & compare (element-wise); FBC already covers the bitwise comparison form
  with the same control semantics (.FD/.IN/.POS/.LEN/.ER).
- **Motion/drive families** — REF (axis reference) and the motion/drive instruction families need
  the AXIS_* type definitions, which are not in the crawled corpus.
- **SQP/SSF/SQC/SQS** — these mnemonics do not exist in the official Studio 5000 instruction set
  (the sequencer category contains only SQI/SQL/SQO); earlier notes carried them from another
  brand's set. The real sequencer family (SQO/SQI/SQL) is implemented and tested.
- **CTUD down-count** — ships interim count-up-only (see items 3/16).
- **SFC execution** — SFP/SFR/EOT/TND are pass-throughs in the *ladder* surface; SFC routines run
  their charts via the scan engine (Update 52 linear substrate, Update 69 branching: selection,
  simultaneous/parallel, converge, stops). Stored actions, SFC timers and iteration loops remain.

Landed since this list was first written (verified present as engine cases): SEL/MUX/ESEL/HLL/
SNEG/SSUM/RLIM, MAVE/MAXC/MINC/MSTD, COP/CPS/BSL/BSR/LFL/LFU/SQL, FOR/BRK/JXR, PID, FBC,
FFL/FFU, SQO/SQI (sequencer gate with .EN/.EU/.DN/.ER and prescan init).

## PLC transfer deferrals (tag-level transfer landed; these remain)

- **STRUCT/UDT value+type transfer — DONE (Update 35).** The struct-handle attribute is decoded:
  struct-listing entries carry `0xA0` + handle u16 + (for UDTs) the type name. TIMER/COUNTER are
  distinguished by handle (simulator-defined values; real hardware carries controller-assigned
  handles), values round-trip as positional `[pre,acc]` initializers against the pylogix-verified
  wire layout (status@0, PRE@4, ACC@8). UDT instances transfer declaration + values when the
  target defines the UDT. Remaining gaps below.
- **BOOL arrays — DONE (Update 39).** ControlLogix packs BOOL[N] on the wire as type 0xD3 with one
  32-bit word per BOOL (libplctag/ab_server, seen on a ControlLogix). The simulator now packs /
  unpacks that form on read/write and the transfer service moves BOOL arrays both directions.
  Documented deviation: the simulator's tag listing reports BOOL[N] as 0xC1 with 4-byte elements
  (real hardware lists 0xD3) so uploads can recreate the BOOL declaration; a real controller's
  0xD3 listing is indistinguishable from a DWORD array and uploads as one.
- **STRING arrays — DONE (Update 40).** The wire layout is contiguous 88-byte elements
  (DINT length + 84 data bytes each, per plc.h), which matches the internal layout, so upload
  and download copy the payload directly and literals round-trip as `['a','b']`.
- **TIMER/COUNTER arrays — DONE (Update 42).** Per-element 12-byte wire conversion (status@0,
  PRE@4, ACC@8 vs internal PRE@0/ACC@4/status@8) now lives in WireValueCodec
  (TimerInternalToWire / CounterInternalToWire / StructArrayToWire) and is shared by the
  simulator and the transfer service; arrays upload as flat positional literals
  `[pre0,acc0,pre1,acc1,...]` and download as concatenated wire structs. The same conversion
  also fixes a latent bug: scalar TIMER/COUNTER downloads previously sent the internal layout
  unconverted.
- **UDT arrays — DONE (Update 43).** UDT instance arrays now transfer: upload recreates the
  declaration with dimensions and round-trips values as nested positional initializers
  (`[[m0,m1],[m2,m3]]`, one member group per element); download writes contiguous elements
  (internal layout == wire layout, same raw struct path as scalars). Fixed along the way:
  `TagMemory.BuildUdtMemberTable` used to size UDT array instances as a single element
  (pre-existing bug — UDT arrays were silently broken in tag memory).
- **Compiled ladder/logic transfer** — proprietary Rockwell mechanism outside the public CIP
  surface; tag data is the fully-specified part and is what this project transfers.
  **RE UPDATE (59):** the compiled-logic + `.ACD` transfer architecture is now mapped from
  `rxonline.dll`/`services.dll` (ASA packet protocol: `RxASAAcPacketServer` + `RxASAAcFragmentationServices`
  + `ASAEncoders`, IOI-path addressing, `_RxOnlineFragmentationHeader`, HMAC high-integrity). See
  `docs/ACD_RE.md` §3/§3b/§3c/§3d. **Hard ceiling:** the core native assemblies are **WIBU-protected**
  (`__wibu*` sections, entropy 7.999, `wibu.com`/`CmApiCallIn` present), so the function *bodies*
  (byte-level format) are not statically recoverable — only the symbol/API surface is. A native `.ACD`
  reader needs a real sample + dynamic analysis; the practical import path is `.ACDX`/L5X (XML).
- **Symbol creation on the controller** — Write Tag targets existing symbols; creating new tags/
  UDTs on a Logix controller is proprietary and not attempted.

## Known limitations (software-side, tracked here for completeness)

- Compile-time tag resolution: **landed (Update 36)** — `ProjectValidator` (View → Project
  Validation…) reports unknown mnemonics, unresolved tag/routine/label operands, JMP labels
  without LBL and unknown data types, the offline equivalent of Studio 5000's build check.
- Graphical ladder canvas, UDT/AOI editor windows, force table, trends, cross-reference: all
  present as forms (UI phase 2 landed); depth/polish varies per form.