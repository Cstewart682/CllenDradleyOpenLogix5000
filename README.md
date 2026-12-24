# OpenLogix5000

OpenLogix5000 is an open, clean-room PLC programming environment for Windows, built in the
spirit of Studio 5000 Logix Designer. It gives you a full project workspace — controllers,
tasks, programs, routines, tags, UDTs and add-on instructions — along with real editing
tools, a working scan engine that actually executes your logic, and connectivity to
controllers over EtherNet/IP and DF1 serial.

It is written from scratch in C# (.NET 8, WinForms). No Rockwell code, binaries or
proprietary formats were used to build it. Everything it implements was reverse-engineered
from the *public* material: the official Studio 5000 online help (crawled and kept in this
repo), the published L5X XML schema, and the RM516 DF1 protocol specification. Where a
behavior could not be confirmed from documentation, it is explicitly labeled in the code —
we would rather mark something "pending verification" than pretend to certainty.

## What you can do with it today

**Edit logic the way you'd expect.** Ladder logic has a graphical canvas where you can drag
instructions in from a palette, wire up parallel branches, and edit operands — plus a text
view that reads like classic rung logic. Structured Text, graphical SFC (sequential
function chart) and FBD (function block diagram) editors are all in, and a sequencer editor
handles DINT step tables with CONTROL tags. Undo/redo, search-and-replace, cross-reference
and printing all work.

**Run it for real.** The scan engine implements prescan/run semantics, task scheduling,
JSR/JMP/LBL/MCR/RET program control, one-shots, latches, timers (including retentive
variants), counters, PID, sequencer instructions, and more. All **150 instruction
mnemonics** catalogued from the official help are registered, and the great majority are
executed by the engine.

**Talk to controllers.** Connect over EtherNet/IP (CIP) to browse identities, read and
write tags symbolically, transfer UDT instances, and upload/download whole projects
against the bundled simulated PLC. A DF1 full-duplex serial driver (RM516 frames, CRC/BCC,
character stuffing) is included for older SLC-era hardware. The in-process **simulated
controller** means you can go online, run logic, force tags and watch trends without any
physical hardware.

A **driver registry** unifies the connection families — EtherNet/IP, DF1 serial, ControlNet,
DeviceNet, EtherNet/IP remote adapters, EtherCAT/SERCOS motion, and a virtual/emulate
controller — behind one "Go Online ▸ All Drivers..." dialog. CIP is transport-agnostic, so the
fieldbus drivers reuse the same CIP layer over the bus; each family has a simulated endpoint so
you can exercise the whole stack offline. The physical wire formats for ControlNet/DeviceNet/
motion and real remote-adapter chassis enumeration are proprietary and not publicly documented,
so those hardware paths are deliberately **gated** (they refuse rather than send unverified
bytes) — see `docs\HARDWARE_PENDING.md`.

**Keep your work.** Projects save to a native `.olx5` format with an automatic backup
vault, and import/export L5X (validated against reference fixtures) and L5K text. There's
a `.ola` project archive bundler too. A project-compare window diffs two projects, and
**Verify against PLC** compares your open project with the logic actually running on a
connected controller.

## Current state

| Area | State |
|---|---|
| Project model (controllers/tasks/programs/routines/tags/UDTs/AOIs/I-O) | Done |
| Ladder text parser/writer + graphical canvas (drag-drop, branches, undo/redo) | Done |
| ST / SFC / FBD / sequencer editors | Done |
| Scan engine (prescan/run, tasks, jumps, MCR, JSR/RET, one-shots, latches) | Done |
| Instructions — 150/150 catalogued mnemonics registered, most executed | Done |
| EtherNet/IP + CIP client + simulated PLC server | Done |
| DF1 full-duplex serial driver (serial + simulated transports) | Done |
| Driver registry: ControlNet, DeviceNet, remote adapter, motion, virtual (sim endpoints; HW gated) | Done |
| L5X / L5K interchange + native `.olx5` + backup vault + `.ola` archive | Done |
| Native `.ACD` reader/writer — container round-trip + project model (tags, tasks, UDTs, AOIs) + RLL rung logic + rung comments + FBD body | Done |
| Project compare + verify-against-PLC | Done |
| Forces, trends, fault log, module diagnostics, data monitor | Done |
| Smoke test suite | **170 passed / 0 failed** |

### Honest limitations

- Nothing has been verified against **real physical hardware** — the CIP/DF1 stacks are
  tested against the simulated controller and protocol references. Real-PLC verification
  is tracked in `docs\HARDWARE_PENDING.md`.
- Rockwell's **compiled-logic transfer format** (the binary a real Logix controller uses
  for whole-program upload/download) is proprietary; whole-project transfer here uses an
  open JSON extension against the simulated controller. Tag-level transfer is fully
  implemented.
- The native **`.ACD`** project binary is read and written: the container repacks
  byte-identically, and the project model (controller, tasks, programs, routines, tags,
  UDTs, AOIs) **plus RLL ladder rung logic, rung comments and FBD routine bodies** is populated
  from `Comps.Dat` + the Region Map + `SbRegion.Dat` + `Comments.Dat` + `RegnLink.Dat` (verified
  against the Studio-exported `.L5X` twins). ST/SFC routine bodies are not yet decoded — they are
  stored as opaque (high-entropy) blobs; the reverse-engineering notes live in `docs\ACD_RE.md`.
- Some instruction families (motion, drive) are catalogued but not executed, because the
  source material doesn't document them.

## Build and run

You need the .NET 8 SDK. From the repo root:

```powershell
dotnet build OpenLogix5000.sln

# run the smoke suite (170 tests: engine, L5X/persistence, CIP, DF1, instructions, drivers, .ACD)
dotnet run --project src\OpenLogix5000.Smoke

# launch the app
dotnet run --project src\OpenLogix5000.App
```

Tip: if a running app instance locks the build output, stop it first
(`Stop-Process -Name OpenLogix5000 -Force`). If your SDK or NuGet cache lives somewhere
unusual, point `DOTNET_ROOT` and `NUGET_PACKAGES` at them.

## How the code is organized

```
OpenLogix5000.sln
src\OpenLogix5000.Core\      model, L5K/L5X, execution engine, CIP + DF1 comms
src\OpenLogix5000.App\       WinForms shell (MainForm + Ui\ editors/dialogs)
src\OpenLogix5000.Smoke\     dependency-free test runner (Suites\*.cs)
docs\                        help corpus, compiled digests, schema + protocol notes
ref-l5x\                     L5X reference fixtures used to validate the writer/reader
```

The interesting parts of Core:

- `Model\` — the project tree (Project/Controller/Task/Program/Routine), tags with radices,
  the ladder rung tree, UDTs/AOIs, and the CIP data-type table.
- `L5k\` — the rung-text parser/writer; the single source of truth for ladder content.
- `Execution\` — `TagMemory` (the tag store, with TIMER/COUNTER/CONTROL/STRING/UDT member
  layouts), `ValueLoader`, and `ScanEngine` (the instruction interpreter).
- `Comm\` — `CipClient`/`EipProtocol`, `SimulatedPlcServer`, the DF1 stack (codec, session,
  simulated PLC) and DF1 tag mapping; the driver framework (`DriverRegistry`) and the fieldbus /
  remote-adapter / motion / virtual driver families.
- `Instructions\InstructionTable.cs` — the instruction catalog (mnemonic, operands,
  category, class, and a `Verified` flag per entry).

## Provenance and honesty

- `docs\raw-help\` holds the verbatim Studio 5000 help pages this project was built from;
  `docs\compiled\` holds the digested reference.
- `InstructionDefinition.Verified = true` means the semantics were confirmed against a
  crawled official help page; `false` marks entries from general knowledge still awaiting
  the verification pass.
- Assumptions forced by missing documentation are called out in code comments and collected
  in `docs\HARDWARE_PENDING.md`. Protocol details with sources are written up in
  `docs\PROTOCOL_NOTES.md`.
- Original work for this workspace. The DF1 stack was ported from a predecessor project's
  open implementation with RM516 provenance comments preserved.

## License

Original work — see the repository for licensing terms. If you reuse any part of it,
please keep the provenance notes intact: they're what makes the "clean-room" claim mean
something.