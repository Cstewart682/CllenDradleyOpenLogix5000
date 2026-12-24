# ACD_RE.md — Native `.ACD` project binary + Rockwell compiled-logic transfer: RE findings

Status: **IN PROGRESS** (top-priority item per maintainer direction 2026-12-23).
Tooling: **Ghidra 12.2 PUBLIC** + **Temurin JDK 25** installed at `D:\Workspace2\tools\`
(`ghidra_12.2_PUBLIC\`, `jdk25\jdk-25.0.5.1+2\`); headless analyzer verified. Headless project at
`D:\Workspace2\studio-recon\ghidra-proj\` (analysis of `services.dll` running).

## 1. Where the code lives (Update 28 recon, confirmed)

| Assembly | Size | Role |
|---|---|---|
| `services.dll` | 42.5 MB | **Core.** Owns `RxACDFile` (the .ACD file class), `RxController::SaveAsACDX`, the `PackageDownload`/`PD*` compiled-logic transfer stack, and the whole `Rx*` project model. ~1861 ACD/RxController symbol refs. |
| `logixac.dll` | 11.7 MB | Logix Designer app layer; `SaveAsACDX@RxController`, `GX_CXmlWriter`, L5X import (`AF_CDataExchangeImporter::ImportToL5X`). |
| `rxonline.dll` | 8.7 MB | Online transfer: `RxASAAcPacketServer::CreateACDFile/ReadACDFile/ReadACDFileSize/WriteACDFile/GetACDFileData` — the ASA packet protocol that moves .ACD data to/from the controller. |
| `rslogix5000projectfiles.dll` | 126 KB | Thin COM wrapper: ProgID `RSLogix5000ProjectFiles.ACDFile.1`, CLSID `{D3E44947-865A-4916-83BE-EEFB74AC7A3E}`, `IACDFile4` dispatch. Delegates to the real code. |
| `logixacdeu.dll` | 1.8 MB | Manifest/UI only (no format code). |

All are **native C++ (x86 32-bit), no managed metadata** — hence Ghidra. PDBs referenced
(`D:\Jenkins\ldbld\RSLogix5000\BuildProducts\RELEASE\*.pdb`) are **not** shipped, so no debug symbols.

## 2. .ACD container format — evidence so far (string/symbol triage)

- `RxACDFile` methods: `Initialize(char*)`, `GetQuickInfo`, `GetTagInfo`, `GetOfflineChangeLog`,
  `NodeValueFromXML`, `TransformNumber`. `NodeValueFromXML` strongly implies the .ACD (or an inner
  layer) is **XML-node based**.
- `RxController::SaveAsACDX(char*, char*)` — an **`.ACDX` XML variant** exists (the readable bridge);
  written via `GX_CXmlWriter` (`WriteStartElement/WriteElementString/WriteAttribute/...`,
  `WriteXMLDeclaration`). `.ACDX` is almost certainly the XML export of the same project data.
- `services.dll` **bundles zlib (deflate/inflate 1.3.1)** → the .ACD binary likely uses
  **zlib-compressed sections/streams**.
- The managed interchange model (`ra.logix.dataexchange` → `RA.Logix.L5x.Model`, root element
  `RSLogix5000Content`) is the **L5X** shape; the .ACD binary maps onto the same project data but is
  a distinct native container (zlib + XML nodes), not L5X.
- **No `.ACD`/`.ACDX` sample file exists anywhere on disk** (searched the extracted 31.8 GB installer
  and the whole workspace). Format work must proceed from the decompiled code, not a sample.

## 3. Compiled-logic transfer — evidence so far

- The transfer stack is `PackageDownload` / `PD*` in `services.dll`: `PDImplementationCtrl`,
  `PDImplementationLpf`, `PDBufferManager`, `PDController`, `PDChangeLog`, `PDAuditLog`,
  `RxDataPreservedDownloadManager`, `LargeWriteData@PackageDownload`. ~996 Upload/Download refs.
- Transport is Rockwell's **ASA (Automation Service Architecture) packet protocol** over CIP
  (`RxASAAcPacketServer`, `AsaDownloadLogMessage`, `ASARAIIDownloadCollectionLog`), i.e. the same
  packet server that moves .ACD data (`rxonline.dll`).
- This is **distinct from** our OpenLogix5000 CIP extension class 0x6D (simulator-only). Real
  compiled-logic transfer = ASA packets carrying compiled routine/logic payloads to a real controller.

## 4. Headless Ghidra pass on `services.dll` — RESULT (Update 55)

The headless analysis **completed and saved** (project `ACDRE`, program `/services.dll`). The
`ExportFunctions.java` postScript (fixed for the Ghidra 12.2 API — `DecompInterface`,
`DecompileResults.getDecompiledFunction().getC()`, `AddressSetView.getNumAddresses()`) then ran
against the saved program:

- **Function inventory: 70,065 functions** exported to `functions.csv` (2.1 MB).
- **46.1% (32,296) are ≤20 bytes** — vtable thunks / import stubs, not real logic. Only **4,588
  functions are >200 bytes** (real bodies).
- The `ACD`-name filter matched **48 functions**; the `Compress` filter matched **9**.

### What the ACD-named surface actually is
The `RxACDFile`/`ACD`-named functions in `services.dll` are **not** the .ACD container reader/writer.
They are:
- **Thunks/stubs** (`RxACDFile` ctor/dtor, `SaveAsACDX@RxController` — all size 1–81, import stubs).
- **Security**: `RxCheckACDSecurityInfo(RxCONTROLLER_SECURITY_CONFIG_LEGACY*)`, `RxGetACDSecurityInfo`.
- **Drive/motor attribute conversion** (ACD ↔ controller): `ConvertDriveAttributesFromACD`,
  `ConvertMotorAttributesFromACD`, `InitAOPDependentMotorAttributesForACDConversion`,
  `DPDACDataTypeReader::ResolvePredefinedType`.
- **Change-log simulation**: `RxChangeLogEntry::SimulateACData(RxACLogSimulator*)`,
  `RxRegionLogEntry::ReadACData`.
- **File manager** (the real .ACD file I/O layer): `RxACFileManagerSimulator` with
  `Get/SetUncompressedSize`, `SetFileName`, `SetFileSize`, `SetControllerIdentity(DeviceIdentity)`,
  `IsLocked`, `GetNVStorageInsufficient`; plus `FileManagerReadFile`/`FileManagerWriteFile`.

### Compression framing (concrete, named)
`RxACFileManagerSimulator::Get/SetUncompressedSize` + `CompressAndCMSBuffer`,
`ExpandCompressed{LogEntries,Chart,Program,Routine}`, `RxReconstructionData::Compress/Decompress`,
`RxMetadataArchive`. This confirms the .ACD stores **size-prefixed, compressed sections** (program /
routine / chart / log entries), consistent with the bundled zlib.

### CRITICAL negative result — naive decompile is NOT trustworthy here
The decompiled bodies for the target functions are **garbage**: "Control flow encountered bad
instruction data", "Instruction overlaps instruction", ARM-style `swi()` emitted on an **x86** target,
and nonsensical flag arithmetic (`SCARRY4`/`SBORROW4`/`in_PF`). This means Ghidra's naive auto-analysis
**mis-disassembled** these regions — they are vtable thunks / data / wrong function boundaries, not the
real code. **A plain full-DLL decompile cannot recover the .ACD format.** The real logic needs targeted
function identification and, more importantly, analysis of the assembly that actually owns it.

### Where the real .ACD serialization lives
`services.dll` has only **5 `CArchive` Serialize** functions — the project-object serialization is
**not** there. The `.ACD` project model is **MFC `CArchive`-based** and lives in **`logixac.dll`**
(the app layer that owns `SaveAsACDX` and the project object model). `services.dll` is the
controller/online/file-manager layer. So the next RE target is `logixac.dll`, not `services.dll`.

## 5. Next steps (this RE effort)

1. **Analyze `logixac.dll`** headless (owns `SaveAsACDX` + the CArchive project serialization). Export
   the `Serialize@*` / `CArchive` / `SaveAsACDX` function bodies — that is the real .ACD writer.
2. Correctly identify real function entry points in both DLLs (skip the 46% thunk layer); re-run
   decompile only on >200-byte bodies at correct addresses.
3. From the recovered `Serialize`/`SaveAsACDX`, extract the .ACD header (magic, version, section table)
   and the size-prefixed compressed-section framing (`Get/SetUncompressedSize`, `ExpandCompressed*`).
4. From `PDImplementationCtrl` + `RxASAAcPacketServer`, recover the ASA packet layout for
   compiled-logic upload/download (service codes, payload framing).
5. Prototype a reader in OpenLogix5000.Core against the recovered format; validate by round-tripping
   an `.ACDX` (XML) export if one can be produced, else document the binary layout for hardware check.

## 6. Constraints / honesty

- Nothing here is verified against real hardware or a real `.ACD` file yet.
- The `.ACD` binary is proprietary; this is clean-room RE of Rockwell's own shipped binaries for
  interoperability, per the maintainer's decompile permission. No Rockwell code is copied into
  OpenLogix5000 — only format knowledge is extracted.
