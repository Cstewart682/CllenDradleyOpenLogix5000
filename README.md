# OpenLogix5000

A clean-room, Logix Designer-class PLC programming environment for Windows — project
management, ladder/ST editing, a real scan engine, EtherNet/IP + CIP and DF1 serial
connectivity (including an in-process simulated controller), L5X/L5K interchange, and
native `.olx5` project files with automatic backups.

Built from the official Studio 5000 help corpus (crawled into `docs\raw-help\` and digested
into `docs\compiled\`), the public L5X schema, and the RM516 DF1 specification. **No
Rockwell code or binaries were used** — this is an independent reimplementation, and every
behavior that could not be confirmed from documentation is explicitly labeled
(`Verified` flags, `PENDING VERIFICATION` comments, `docs\HARDWARE_PENDING.md`).

## Status

| Area | State |
|---|---|
| Project model (controller/tasks/programs/routines/tags/UDTs/AOIs/I-O) | Done |
| L5K rung text parser/writer (canonical internal ladder form) | Done |
| L5X reader/writer (validated vs 3 reference fixtures) + `.olx5` JSON persistence + backup vault | Done |
| Scan engine: prescan/run semantics, tasks, jumps, MCR, JSR/RET/SBR, one-shots, latches | Done |
| Instructions: 80 catalog entries; ~70 executed by the engine (timers incl. retentive variants, counters, compares, math incl. trig/log/EXPT/MOD, bitwise, MEQ, conversions, BCD, ASCII strings incl. MID/FIND/DELETE/INSERT/CONCAT, FFL/FFU over CONTROL, program control, MSG/GSV/SSV) | Done (deferred families documented) |
| EtherNet/IP + CIP client (session, ListIdentity browse, symbolic tag read/write, UDT templates) + simulated PLC server | Done |
| DF1 full-duplex serial driver (RM516 frame/CRC/BCC/stuffing, N7 tag mapping, serial + simulated transports) | Done |
| WinForms shell: MDI organizer, ladder text editor, ST editor, tag editor, data monitor (CIP + DF1), Who Active, DF1 serial config dialog | Done (phase 1) |
| Smoke suite | **54 passed / 0 failed**, build 0 warnings / 0 errors |
| Graphical ladder canvas, UDT/AOI editors, forces, trends, CIP program upload/download | Phase 2+ (roadmap in `D:\Workspace2\State.md`) |

## Build & run

Everything lives on `D:` (SDK, NuGet cache, CLI home) — nothing is written to `C:`.

```powershell
$env:DOTNET_ROOT='D:\dotnet'
$env:PATH="D:\dotnet;$env:PATH"
$env:NUGET_PACKAGES='D:\Workspace2\.nuget'
$env:DOTNET_CLI_HOME='D:\Workspace2\.dotnet-cli'
$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'

# build
dotnet build D:\Workspace2\OpenLogix5000\OpenLogix5000.sln

# run the smoke suite (54 tests: engine, L5X/persistence, CIP, DF1, instructions)
dotnet run --project D:\Workspace2\OpenLogix5000\src\OpenLogix5000.Smoke

# run the app
dotnet run --project D:\Workspace2\OpenLogix5000\src\OpenLogix5000.App
```

Note: a running app instance locks the build output — stop it (`Stop-Process -Name
OpenLogix5000 -Force`) before rebuilding.

## Layout

```
OpenLogix5000.sln
src\OpenLogix5000.Core\      model, L5K/L5X, execution engine, CIP + DF1 comms
src\OpenLogix5000.App\       WinForms shell (MainForm + Ui\ editors/dialogs)
src\OpenLogix5000.Smoke\     dependency-free test runner (Suites\*.cs)
docs\                        crawled help corpus, compiled digests, schema + protocol notes
ref-l5x\                     L5X reference fixtures used to validate the writer/reader
tools\                       maintenance scripts (UTF-8 repair, etc.)
D:\Workspace2\State.md       living progress log, open issues, next steps, token ledger
```

Key Core pieces:

- `Model\` — Project/Controller/Task/Program/Routine, tags + radices, ladder rung tree,
  UDTs/AOIs, CIP data-type table.
- `L5k\` — rung text parser/writer (the single source of truth for ladder content).
- `Execution\` — `TagMemory` (byte-oriented tag store with TIMER/COUNTER/CONTROL/STRING/UDT
  member layouts), `ValueLoader`, `ScanEngine` (the instruction interpreter).
- `Comm\` — `CipClient`/`EipProtocol`/`CipConstants`, `SimulatedPlcServer`, `Df1` stack
  (codec, simulated PLC, session), `Df1TagMap`.
- `Instructions\InstructionTable.cs` — the instruction catalog (mnemonic, operands,
  category, class, `Verified` flag, notes).

## Honesty policy

- `InstructionDefinition.Verified = true` means the semantics were confirmed against a
  crawled official help page; `false` marks entries from general knowledge awaiting the
  verification pass.
- Assumptions forced by missing documentation (flow-chart images, uncaptured wire layouts)
  are called out in code comments and collected in `docs\HARDWARE_PENDING.md`.
- Protocol details with sources are written up in `docs\PROTOCOL_NOTES.md`.

## License / provenance

Original work for this workspace. The DF1 stack was ported from the predecessor project's
open implementation in `D:\Strata\Workspace\OpenLogix\` (read-only reference) with RM516
provenance comments preserved.