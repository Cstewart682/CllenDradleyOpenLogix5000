# ACD_RE.md — Native `.ACD` project binary + Rockwell compiled-logic transfer: RE findings

Status (Update 76, 2026-12-24): **FORMAT RECOVERED + C# READER/WRITER IMPLEMENTED AND TESTED + RLL RUNG
LOGIC, COMMENTS & FBD BODY IMPORTED (§7–§8).** The `.ACD` container round-trips byte-identically; the
project model (controller, tasks, programs, routines, tags, UDTs, AOIs), **RLL ladder rung logic**,
**rung comments** and **FBD routine bodies** are populated from `Comps.Dat` + the Region Map +
`SbRegion.Dat` + `Comments.Dat` + `RegnLink.Dat`, cross-checked against the Studio-exported `.L5X`
twins in `ref-acd\`. ST/SFC bodies are the remaining gap (§8.7). The WIBU lock was diagnosed by
dynamic analysis but NOT cracked — it is no longer on the critical path (see §0 and §4b-0 of `State.md`).
Tooling: **Ghidra 12.2 PUBLIC** + **Temurin JDK 25** installed at `D:\Workspace2\tools\`
(`ghidra_12.2_PUBLIC\`, `jdk25\jdk-25.0.5.1+2\`); headless analyzer verified. Headless project at
`D:\Workspace2\studio-recon\ghidra-proj\` (analyzed `services.dll`, `logixac.dll`, `rxonline.dll`).

## 0. HARD CEILING — WIBU code protection (Update 59, definitive)

The three core native assemblies are protected with **WIBU / CODESCHLUESSEL (Sentinel LMK) software
protection** — confirmed by the literal string `https://www.wibu.com` + `CmApiCallIn` (the WIBU CM
runtime) embedded in `rxonline.dll`, and by their PE section layout:

- `services.dll`, `logixac.dll`, `rxonline.dll` all rename their sections to **`__wibu00` … `__wibu0b`**
  (12–13 sections each). The **executable** sections are `__wibu00` (services: 24.8 MB) and `__wibu04`
  (4.6 MB) — i.e. **~29 MB of the 42 MB `services.dll` is WIBU-protected code**.
- Measured entropy of `__wibu00` = **7.999** (maximum) → the code is **encrypted / virtualized**, not
  plain x86. (Normal `.text` entropy is ~6.0–6.5.)

**Consequence:** Ghidra's "bad instruction data / overlapping instruction / x86 `swi()`" decompile
garbage (§4) is **not a Ghidra bug** — it is disassembling **encrypted/virtualized WIBU payload** as
code. **Static analysis cannot recover the real function bodies** (the `.ACD` writer, the fragmentation
header encoder, the codegen) from these binaries. What **does** survive protection is the **symbol /
type metadata** the WIBU loader needs at runtime — class names, method signatures, enum values, struct
names — which is exactly what §2–§3d map. That surface is now recovered thoroughly; the **byte-level
format is not recoverable statically.**

**Pragmatic path forward (no WIBU unpacking — out of scope + legally fraught):**
1. The **`.ACDX` XML variant** (`RxController::SaveAsACDX` → `GX_CXmlWriter`) and the **L5X interchange**
   (`RA.Logix.L5x.Model`, root `RSLogix5000Content`) are the readable, documented bridges to the same
   project data. Implementing `.ACDX`/L5X **read** support gives real project import without touching the
   protected binary format.
2. A **real `.ACD` sample** + **dynamic analysis** (run Studio 5000 under a debugger / trace the ASA
   transfer against hardware or the simulator) would be required to recover the binary container — this
   is the only route to a native `.ACD` reader, and it needs hardware/a sample we do not have.
3. Everything in §1–§3d (the architecture, class/method/enum surface, transfer protocol shape) is the
   durable output of this RE effort and is what an `.ACDX`/L5X reader or a future dynamic-RE pass builds on.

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

### 3b. The compiled-logic COMPILER pipeline (Update 56, concrete)

The source→compiled-logic path is now mapped in `services.dll`:

- **AST**: ladder/ST source parses to an `AST` / `AST_node_type` tree (`Accept(RxIAstNodeVisitor*)`,
  `addVariableContent`, `createInstructionOperands`, `CheckIsMathStatusFlagConsumerTerm`,
  `CloseScope(RxGLX_NgcCodeGenerator*)`).
- **Codegen**: `RxCppCodeGenVisitor(AST*, RxGLX_NgcCodeGenerator*, RxSymbolDebug, bool,
  RxICompilerRegionFactory*)` walks the AST; `RxGLX_NgcCodeGenerator(RxRcaCodeGenContext*)` emits
  **NGC** code. `RxGLX_NgcCodeGeneratorHolder(RxController*, RoutineType, TARGET_TYPE_E)`.
- **Rca** = Rockwell Controller Architecture: `RxRcaCodeGenContext`, `RxSFC_RcaCodeGenContext` (SFC
  has its own codegen context), `RxARcaCodeTranslationStrategy`.
- **Object files → segments**: `AddObjFile`/`GetObjFiles`, `AddDiagObjFile`/`GetDiagObjFiles`,
  `CompileSegmentFiles` / `CompileAndLinkSegmentFiles` / `CompileAndLinkSegmentFilesAsync`,
  `CloseCppCaptureFile`. The compiled routine becomes **segment/object files** that are compiled+linked
  and then shipped to the controller (the PackageDownload/ASA path above).
- **Target abstraction**: `ABRISC_InstrByteSize` (instruction byte-size table) + `TARGET_TYPE_E` enum —
  the codegen is target-parameterised (multiple controller families).
- Net: **compiled-logic transfer ships NGC segment files produced by the AST→NgcCodeGenerator→
  CompileAndLinkSegmentFiles pipeline over the ASA packet protocol.** Recovering the on-wire ASA packet
  layout + segment-file container is the remaining work for a real-hardware transfer implementation.

### 3c. The ASA wire transfer model (Update 57, concrete — from `rxonline.dll`)

`rxonline.dll` (8.7 MB) owns `RxASAAcPacketServer` (**202 methods**, the online-ops surface). The
.ACD/compiled-logic transfer primitives and their exact signatures:

- **`.ACD` file transfer** (all take `RxMsgHandle*` = the CIP message handle, return `long` HRESULT):
  - `CreateACDFile(RxMsgHandle*, unsigned long long)` — open/create a .ACD transfer session.
  - `ReadACDFileSize(RxMsgHandle*)` — query the .ACD byte size.
  - `ReadACDFile(RxMsgHandle*, const void*)` — read .ACD bytes into a buffer.
  - `WriteACDFile(RxMsgHandle*, const void*)` — write .ACD bytes.
  - (plus `UploadRemoteFileFromFileSystem`, `SaveUserProgram`/`RestoreUserProgram`,
    `BeginSnapshotDownload`/`EndSnapshotDownload`/`SaveSnapshot`/`LoadSnapshot`/`DeleteSnapshot`.)
- **ASA fragmentation / large-payload layer** (`RxASAAcFragmentationServices`, 29 methods) — this is the
  wire framing for anything bigger than one CIP packet:
  - `RxEncodeFragmentationHeader(CByteArray*, _RxOnlineFragmentationHeader*)` — **the header struct is
    `_RxOnlineFragmentationHeader`** (passed by pointer to every fragmented send).
  - `SendFragmentedCommand(RxMsgHandle*, byte, RxASAInternalObjectID*, _RxOnlineFragmentationHeader*, …)`,
    `SendLargeReadWrite(RxMsgHandle*, byte, byte, RxASAInternalObjectID*, _RxOnlineFragmentationHeader*, …)`,
    `SendBlockCommand(RxMsgHandle*, _RxOnlineFragmentationHeader*, …)`,
    `Transfer_Fragmented_Read` / `Transfer_Large_Read`, `ReadFileFragmented`,
    `PackSubServiceCodeAndIOI(CByteArray*, int&, RxASAInternalObjectID*, byte)`,
    `Get/SetFragmentationWritePacketSize`, `GetQueryWithMUIDsCommandPacketSize`, `InitMsgHandleBlockCommand`.
- **Objects are addressed by IOI path** (`RxASAInternalObjectID`, formatted by
  `abm_as_hIOI_Format(char*, unsigned int, RxASAInternalObjectID*)`) — i.e. CIP logical-segment style
  paths, not flat offsets.
- **ASA command set** (`RxMessageRouterServices`, **48 `*BlockCommand` methods**) — the dispatcher
  `BlockCommandDistributor(RxOnline::BlockCommandType, RxMsgHandle*, RxASAInternalObjectID*, …)`.
  The transfer-relevant commands:
  - `TransferBlockCommand(RxMsgHandle*, unsigned short, unsigned int*, unsigned short*)` (fragmentation svc),
  - `ReadDataBlockCommand` / `WriteDataBlockCommand` / `ReadData16BlockCommand` / `WriteData16BlockCommand`
    (+ `OffsetReadData`/`OffsetWriteData` variants), all `(RxMsgHandle*, RxASAInternalObjectID*,
    RxASAReadWriteData*, unsigned short, unsigned int*, unsigned short*)`,
  - `GetBlockCommandTransferSize` / `SetBlockCommandTransferSize` / `GetBlockCommandTransferSizeDefaultValue`,
  - `CreateInstanceBlockCommand` / `DeleteInstanceBlockCommand` / `GetInstancesListBlockCommand`,
  - `GetAttributeSingle/All/ListBlockCommand`, `SetAttributeSingle/All/ListBlockCommand`,
  - `GenericServiceCallBlockCommand`, `GenericPacketSendBlockCommand`,
  - **security**: `DoesFirmwareSupportHMACBlockCommand`, `ProcessHighIntegrityBlockCommand`,
    `Get/SetMessageRouterBlockCommandHighIntegrityOption` (HMAC / high-integrity firmware path).
- **Typed ASA metadata** (`RxASAAcMetadata*`): `NumericValue`, `StringValue`, `BlobValue`,
  `ObjectReferenceValue`, `ObjectReferenceArrayValue`, `QueryValueFull`, `DirectIndex`, `EmptyValue`,
  `MetadataValues` — the typed attribute payload carried in ASA packets.

**Net compiled-logic/.ACD transfer model:** a CIP `RxMsgHandle` session is opened; the .ACD (or compiled
NGC segments) is moved as a **fragmented** payload — `_RxOnlineFragmentationHeader` + sub-service-code +
IOI path (`PackSubServiceCodeAndIOI`), chunked to `FragmentationWritePacketSize`, via
`SendFragmentedCommand`/`SendLargeReadWrite`/`TransferBlockCommand` + `Read/WriteData(BlockCommand)`,
optionally under **HMAC high-integrity** for newer firmware. The remaining unknown is the exact
`_RxOnlineFragmentationHeader` field layout + the segment-file container format (both need targeted
decompilation of `RxEncodeFragmentationHeader` + `CompileAndLinkSegmentFiles`).

### 3d. Fragmented file-transfer API + packet encoders (Update 58, from `rxonline.dll` Ghidra pass)

`rxonline.dll` analyzed headless (22,048 functions; `out-rx\functions.csv`). The fragmented-transfer
API signatures are **reliable** (from the mangled names / Ghidra prototypes) even though the function
* Bodies* still mis-disassemble (same overlap/baddata pattern as `services.dll` — see §4):

- `RxASAAcFragmentationServices::ReadFileFragmented(RxMsgHandle*, uchar subSvc,
  RxASAInternalObjectID* ioi, CByteArray& data, CString pathA, CString pathB, ushort, ulong* outSize,
  int* status)` — read a whole file/object fragmented into `data`.
- `WriteFileFragmented(RxMsgHandle*, uchar subSvc, RxASAInternalObjectID* ioi, CString pathA,
  CString pathB, CByteArray& data, ushort, ulong* outSize, int* status)` — write `data` fragmented.
- `TransferFragmentedRead(RxMsgHandle*, uchar subSvc, RxASAInternalObjectID* ioi, CByteArray& buf1,
  CByteArray& buf2, ushort, ulong* outSize, int* status)` /
  `TransferFragmentedWrite(RxMsgHandle*, uchar subSvc, RxASAInternalObjectID* ioi, CByteArray& buf1,
  CByteArray& buf2, ushort, ulong* outSize, int* status)`.
- `ASAEncoders::EncodeFragmentedWrite(RxASAInternalObjectID* ioi, CByteArray const& data, ushort,
  uchar* outBuf, ulong* outLen)` — **the wire packet producer** (encodes ioi + data into `outBuf`).
- `ASAEncoders` full encoder set (12): `EncodeCreateInstance`, `EncodeFragmentedWrite`,
  `EncodeLargeWriteService`, `EncodeGenericServiceCall`, `EncodeSetAttributeSingle`,
  `EncodeSetAttributeList`, `EncodeWriteData16`, `EncodeOffsetWriteData16`, `EncodeAddMetadataValues`,
  `EncodeModifyChart`, `EncodeModifyRegion`, `EncodeAlarmSetWriteReferencesList`.
- `RxASAAcFragmentationServices::RxEncodeFragmentationHeader(CByteArray&, _RxOnlineFragmentationHeader*)`
  — encodes the fragmentation header into a `CByteArray`.
- Fragment helpers: `GetNumberOfFragments`, `GetFragmentedServiceGeneralStatus(ushort&)`,
  `GetFragmentedServiceMsgDataRaw`, `EncodeFragmentedWrite` (ASAEncoders), `DumpRxASAAcFragmentationServices`.

So the compiled-logic/.ACD upload-download is: **encode** (ASAEncoders → ioi + sub-service + fragmented
data into a byte buffer) → **send** (SendFragmentedCommand/SendLargeReadWrite/TransferBlockCommand,
chunked, `_RxOnlineFragmentationHeader`-framed, over a CIP `RxMsgHandle`, optionally HMAC high-integrity)
→ **reassemble** controller-side. The two still-unknown binaries are the `_RxOnlineFragmentationHeader`
field layout and the NGC segment-file container; both are behind mis-disassembled regions and need
targeted function recovery (disassemble-at-symbol) rather than naive auto-analysis.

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

### Where the real .ACD serialization lives — CORRECTED (Update 56)
An earlier note said the project serialization lives in `logixac.dll`. **That was wrong.** A raw symbol
scan of the whole 728-DLL payload shows `services.dll` has by far the most serialization surface:
**51 `Serialize@` + 66 `CArchive` + all 11 `RxACDFile`** symbols (logixac.dll has 10 `Serialize@`,
0 `CArchive`, 0 `ACDFile`). `logixac.dll` is the MFC *app/UI* layer (`AF_CMainFrameImp`,
`DoDataExchange`, notifications) — it does **not** own the .ACD byte format. **`services.dll` is the
serialization core.** (The Ghidra *demangled inventory* under-counted these because MFC `Serialize`
is virtual via vtable and the demangler folds them; the raw import/export symbol table is authoritative.)

The real .ACD object model + writer in `services.dll`:
- **`RxAPersistentObject`** (3,211 `PersistentObject` refs) is the base persistent-object class — the
  .ACD object-model root. `Serialize@RxAPersistentObject@@MAEXAAVCArchive@@@Z` is the base serializer.
- Per-element `Serialize@*@@...CArchive@@` overrides: `RxABus`, `RxAConnectorGroup`, `RxAGLM_*`
  (JSR/OverlapGroup/SubroutineArgument/CompositeLanguageContainer), `RxAProgram`,
  `RxARoutineFloatingElement`, `RxATagMapEntry`, `RxBlockGraph`, `RxComponent`, `RxDataBlob`,
  `RxDeviceAggregate`, `RxExternalReferencesTable`, `RxMapDevice`, `RxPort`, `RxProgramWire`,
  `RxQuickWatch(Tag)`, `RxSegmentGraph`, `RxSheet`, `RxTagMap`, `RxUDI_*` (UDIDefinition/History/
  Revision/TagPackage/Version), `RxEncryptedComponentInfo`, `RxMOrderedCollection`, `RxSOrderedCollection`.
- **`OutputBinaryStream`** is the byte sink: `operator<<` for `_J`(8)/`_K`(8)/`D`(8)/`F`(4)/`G`(2)/
  `H`(2)/`I`(4)/`K`(4)/`M`(4)/`N`(4), plus `Write(void*,int)` (buffered block), `GetBuffer`/`GetLength`,
  `default_buffer_size`. `DoSerialize@RxSegmentGraph@@...AAVOutputBinaryStream@@` writes segments to it.
- **zlib CONFIRMED statically linked**: version strings `inflate 1.3.1 Copyright 1995-2024 Mark Adler`
  and `deflate 1.3.1 Copyright 1995-2024 Jean-loup Gailly and Mark Adler` are present in `services.dll`.
  So .ACD sections are **zlib-deflate compressed**, size-tracked by `RxACFileManagerSimulator::
  Get/SetUncompressedSize`.
- **`RxACDFile`** itself is a **read/metadata accessor only** (11 symbols: ctor/dtor/copy +
  `Initialize(char*)`, `GetQuickInfo`, `GetTagInfo`, `GetOfflineChangeLog`, `NodeValueFromXML`,
  `TransformNumber`) — it has **no Save/Write/Commit method**. The .ACD *write* path is the
  `RxAPersistentObject::Serialize(CArchive*)` → `OutputBinaryStream` chain, not `RxACDFile`.
- **Native XML reader** `RSLogix5000.NXmlTextReader::RxXmlTextReader` (`InitializeFromFilePath/
  InitializeFromXmlString`, `Read`, `Skip`, `GetAttribute`, `get_NodeType/LocalName/Value/LineNumber/
  LinePosition`, `ReadXml/ReadOuterXml/ReadDataTypes/ReadTagCollection`, enum
  `RxXmlTextReaderNodeType`). Together with `RxACDFile::NodeValueFromXML` + `SaveAsACDX` (`GX_CXmlWriter`)
  this confirms the **.ACD/.ACDX XML-node layer**: project data is modelled as XML nodes, and the
  `.ACDX` is the XML serialisation of the same tree the binary `.ACD` stores.

**Net .ACD model (best current understanding):** a `.ACD` is a container of **zlib-compressed,
size-prefixed sections** (program / routine / chart / log / tag-map / UDI / device-map), each section
holding an **MFC `CArchive` stream of `RxAPersistentObject`-derived objects** (with an XML-node view via
`NXmlTextReader` for `.ACDX`). The exact on-disk header (magic, version, section table offsets) still
needs to be lifted from `RxACDFile::Initialize` / the `CArchive` writer — those specific methods are
reached via vtable and Ghidra's auto-analysis did not turn them into decompilable functions (they
appear only as ctor/dtor thunks), so they need targeted function creation or a different analysis pass.

## 5. Next steps (this RE effort)

1. ~~Analyze `logixac.dll`~~ — **done (Update 56): it is the UI layer, not the format owner.** The real
   .ACD writer is in `services.dll` (`RxAPersistentObject::Serialize(CArchive*)` → `OutputBinaryStream`).
2. **Targeted function recovery in `services.dll`:** the `Serialize@*CArchive` overrides + `RxACDFile::
   Initialize`/`GetQuickInfo` are vtable-reached and were not auto-converted to functions. Create those
   functions explicitly (Ghidra "DISassemble file" at the symbol addresses, or a script that walks the
   `CArchive` Serialize vtable slots) and decompile only those — skip the 46% thunk layer.
3. From the recovered `Serialize`/`OutputBinaryStream` writer, extract the .ACD header (magic, version,
   section table) and the size-prefixed compressed-section framing (`Get/SetUncompressedSize`,
   `ExpandCompressed*`, zlib 1.3.1).
4. From `PDImplementationCtrl` + `RxASAAcPacketServer` + the `CompileAndLinkSegmentFiles` output, recover
   the ASA packet layout + segment-file container for compiled-logic upload/download.
5. Prototype a reader in OpenLogix5000.Core against the recovered format; validate by round-tripping an
   `.ACDX` (XML) export if one can be produced, else document the binary layout for hardware check.

## 6. Constraints / honesty

- Nothing here is verified against real hardware or a real `.ACD` file yet.
- The `.ACD` binary is proprietary; this is clean-room RE of Rockwell's own shipped binaries for
  interoperability, per the maintainer's decompile permission. No Rockwell code is copied into
  OpenLogix5000 — only format knowledge is extracted.

## 7. `.ACD` format recovered from hutcheb/acd — verified field map (Update 72)

Source of truth: the open-source **hutcheb/acd** project ("Rockwell ACD Tools"),
<https://github.com/hutcheb/acd> (branch `main`, Apache-2.0). It parses `.ACD` and converts to L5X.
References are in the workspace:

- `D:\Workspace2\studio-recon\acd-ref\` — 8 real sample `.ACD` files (incl. the
  `ACDTestsWithAOI.ACD` + `.L5X` twin), `LICENSE`, and the format sources (`src\*.py`, `src\*.ksy`).
- `D:\Workspace2\OpenLogix5000\ref-acd\` — the fixtures the smoke tests read (`CuteLogix.ACD`,
  `ACDTestsWithAOI.ACD`/`.L5X`, `ACDTestsEmptyRedundant.ACD`/`.L5X`) + provenance `README.md`.

Everything below was **verified against `CuteLogix.ACD`** with an independent C# probe
(not by running the Python).

### 7.1 Container (`.acd` archive)

- The file **ends** with `(u32 fileCount, u32 unknown)`. Record table starts at
  `fileSize - fileCount*528 - 8`; **528 bytes per entry**:
  - name: UTF-16LE, NUL-terminated, zero-padded to 520 bytes;
  - `u32 length`; `u32 offset`.
- Payload at `offset`/`length`: **gzip** if it starts `1F 8B`, else stored raw.
- `CuteLogix.ACD` = 25 entries: `Version.Log`, `TextualVersionInfo.Dat`, `CtlZ.Sep`,
  `BinaryVersionInfo.Dat`, `ProjectTemplate.ACD` (an `.ACD` inside the `.ACD`), `QuickInfo.XML`,
  `TagInfo.XML`, `OfflineChangelog.Dat`, `Comps.Dat` + `Comps.Idx`, `RegnLink.Dat` + `.Idx`,
  `SbRegion.Dat` + `.Idx`, `XRefs.Dat` + `.Idx`, `Comments.Dat` + `.Idx`, `Nameless.Dat` + `.Idx`,
  `UndoFrames.Dat` + `.Idx`, `CanonicalSize.Dat` + `.Idx`, `FileInfo.Dat`.

### 7.2 `.Dat` database / record stream

- 24-byte header: `formatType` u32, `blank` u32, `fileLength` u32, `firstRecordPosition` u32,
  `blank` u32, `recordsFafa` u32.
- Then records: `u16 identifier` + `u32 length` + payload. Identifiers:
  `0xFAFA` and `0xFBBF` = raw buffer of `length - 6`; `0xFDFD` = buffer to EOF;
  `0xFEFE` = `lenBuffer` u32 + 3 × u32 + buffer.

### 7.3 `Comps.Dat` (the project component database)

- Left header: magic u32×2, `totalLength` u32, `regionPointerOffset` u32, `hdrUnknown` u32,
  `numRecords` u32, `numRecordsTable2` u32.
- At `regionPointerOffset`: region header — magic `0xFEFE` u16, `regionPointerLength` u32,
  2 × u32, `pointerMetadataRegion` u32, `pointerRecordsRegion` u32.
- At `pointerRecordsRegion`: record header — magic `0xFEFE` u16, **`recordHeaderLength` u32**
  (= 54 in CuteLogix), 2 × u32, `recordFormat` u32 (132 = xfer_db, 512 = tag record).
- **Records start at `pointerRecordsRegion + recordHeaderLength`** (not a fixed offset).
  `numRecords + numRecordsTable2` records of `identifier u16` + `length u32` + payload.
- **FAFA record payload** (after the 6-byte record header):
  `recordLength` u32 @0x00; then header: `seq` u16 @0x08, `recordType` u16 @0x0A,
  `objectId` u32 @0x10, `parentId` u32 @0x14, `name` UTF-16LE NUL-terminated @0x18 (124 bytes);
  component data from 0x94 (`recordLength - 148`). (FDFD = alias variant: name @0x18, ids @0x10/0x14.)
- **Tree** (CuteLogix.ACD: 7061 FAFA component records of 7281 total):
  - root objects (`parentId` 0): **`CuteLogix`** — the controller, `recordType` 0x100 —
    plus `Recycling Bin`, `DataSet Data`, `Region Map`;
  - `RxProgramCollection` → programs → `RxRoutineCollection` → routines (`MainRoutine`,
    `R020_Program_Control`), `RxTagCollection` → tags, `RxTypeMemberCollection` → UDT members,
    `RxDataTypeCollection`, `RxChartCollection`, `RxAxisCollection`, `RxMapDeviceCollection`,
    `RxMotionGroupCollection`, `RxCoordinateSystemCollection`.

### 7.4 Other databases (not yet read in C#)

- `SbRegion.Dat` = rung region map (routine rungs); `Comments.Dat` = rung/tag comments;
  `Nameless.Dat` = nameless-object map; `Comps.Idx` and friends = index files.
  Their record formats are documented in the hutcheb/acd `*.ksy` templates.

### 7.5 WIBU status (dynamic analysis, Update 72)

- AxProtector E-Section: `__wibu00`/`02`/`03` AES-encrypted; `__wibu04` plaintext AxEngine
  (0x491000, identical across `services.dll`/`rxonline.dll`/`logixac.dll`); AES S-box at
  VA 0x2909A4C (in `__wibu07`).
- CodeMeter runtime extracted from the installer (`D:\Workspace2\studio-recon\codemeter\x_big`);
  daemon runs in place on port 22350. The AxEngine blocks on a modal dialog:
  **`RxOnline.dll: Start Error` — `CodeMeterAct 5000325:4000000000` required —
  `CmContainer Entry not found, Error 200`**. No licence container ships with the installer, so
  the AxEngine never reaches decryption (`__wibu00` in memory == disk). The code key lives in the
  licence → the sections cannot be decrypted without one.
- Conclusion: **the `.ACD` format did not need the WIBU code.** The format is recovered from
  hutcheb/acd; the WIBU-locked DLLs remain a curiosity (unlockable only with a CodeMeter licence).

## 8. C# reader/writer implementation (Update 73) — verified against the fixtures

Implemented in `src\OpenLogix5000.Core\Acd\` and exercised by the `AcdSuite` smoke tests
(10 tests, all green against the `ref-acd\` fixtures):

| File | Role |
|---|---|
| `AcdArchive.cs` | Container parser/serializer — footer record table, gzip/raw payloads, byte-identical repack |
| `AcdDatFile.cs` | Generic `.Dat` record-stream reader (FAFA/FDFD/FBBF/FEFE) |
| `AcdComps.cs` | `Comps.Dat` region-pointer parser — dedup by largest payload per object id, children-of, name resolution |
| `AcdRxGeneric.cs` | RxGeneric payload parser (generated v20+ layout), attribute walk, trailing-record handling |
| `AcdReader.cs` | Project-model population (controller/tasks/programs/routines/tags/UDTs/AOIs) |
| `AcdRungSource.cs` | Rung-level logic — Region Map + SbRegion.Dat → per-routine L5K source (Update 74) |
| `AcdCommentSource.cs` | Rung comments — Comments.Dat AsciiRecords keyed by `(comment_id<<16)\|cip_type` (Update 75) |
| `AcdWriter.cs` | Thin facade over `AcdArchive` (ToBytes / Save / ReplaceEntry) |
| `AcdCatalog.cs` | 129-entry CIP identity → catalog-number table |

### 8.1 Container + Comps.Dat (verified)

- Magic `0D 0A`; footer record table (528 B/entry); gzip (`1F 8B`) vs raw payloads; the footer
  `unknown` word is preserved on repack.
- **Byte-identical repack** verified on all three fixtures (CuteLogix, ACDTestsWithAOI,
  ACDTestsEmptyRedundant) — `AcdArchive.ToBytes()` reproduces the source file exactly.
- Comps.Dat region-pointer layout: records start at `pointerRecordsRegion + recordHeaderLength`
  (54 in the fixtures), **not** a fixed offset; `numRecords + numRecordsTable2` records total.
- Dedup by object id keeping the largest payload (tombstones `0xFFFFFFFF`, zero-length records and
  duplicate ids collapse) — mirrors Studio's own reader and the hutcheb loader.

### 8.2 RxGeneric body (verified)

- Generated (v20+) framing check: `u32@0x4A == payload.Length − 74`. Legacy / non-object records are
  reported unparsed rather than misread.
- Field map (payload offsets): parent@0x00, uniq@0x04, fmtVer@0x08 (u16), cipType@0x0A (u16),
  commentId@0x0C (u16); dims@0x1A/0x1E/0x22; **data-type oid@0x2A**; radix@0x2E; attribute count@0x4E;
  attribute triples (id u32, len u32, value) from 0x52; optional trailing record whose value size is
  `len − 4`.
- Tag external-access byte sits at raw payload offset **0x278** (0 = Read/Write, 2 = Read Only,
  3 = None); routine language is a u16 at payload offset **0x3E**.

### 8.3 Record-type filtering (the subtleties)

- **0x200 (512) = placeholder stubs** — edited-away tags/members left behind in the file
  (e.g. `DINTDINT`, `aConnectionWTF`, `UDINTUDINT`). Excluded everywhere: controller tags, AOI
  tags, routines. Without this filter the ACDTests controller reports 25 tags instead of 21.
- **Bodyless FDFD stubs (recordType 0x0)** are real objects stripped of their body (e.g.
  `MainRoutine` in EmptyRedundant, `Logic` in the AOI). They are included as minimal objects
  (default Ladder language) — the reference tool behaves the same way.
- Routine children therefore include everything except 0x200 — **not** just `recordType == 0x100`
  leaves — because the genuine routine stubs are 0x0.

### 8.4 AOI local-tag data types (the key finding)

The AOI *instance* record's `RxTagCollection` children are often bodyless stubs carrying no data
type. The real types live in the **AOI *type* record** (same name, stored in `RxDataTypeCollection`),
which carries one **168-byte member descriptor per attribute `0x6E+i`** — the identical layout UDT
members use:

- name: UTF-16LE NUL-terminated @0x00;
- **data-type oid @0x58** (resolves through the comps name table; e.g. `0x2080F907` → `DINT`);
- hidden flag @0x70; BIT-view fields @0x60/0x64/0x68/0x6C; CIP code @0x78; default value @0x80.

The AOI type record is kept out of the UDT pass by its `0x67` class flag (`(val & 3) != 0`).
`AcdReader.BuildAoiMemberTypes` builds the name→type map from these descriptors and uses it as a
fallback whenever an instance tag record carries no body — this is what yields
`AOIDINTLocalTag → DINT` (matching the Studio L5X twin).

### 8.5 Controller synthesis + catalog numbers

- Redundancy-stripped files (`ACDTestsEmptyRedundant`) have **no root controller record**; the reader
  synthesizes one from the dangling `RxControllerCollection` parent plus `QuickInfo.XML` (name, CIP
  identity) and records a warning.
- `AcdCatalog` maps CIP identity (vendor, product_type, product_code) → catalog number (129 entries,
  transcribed from the hutcheb/acd export table); e.g. `(1, 14, 168)` → `1756-L85E`.

### 8.6 Verification status

- 11 `AcdSuite` smoke tests green: container round-trip, entry set/footer preservation, Comps parse,
  CuteLogix task/program structure, ACDTests-vs-L5X cross-check, **rung logic (Region Map +
  SbRegion)**, **rung comments (Comments.Dat)**, **FBD routine body (RegnLink region)**,
  EmptyRedundant fallback, sibling `.Dat` parse, writer entry replacement.
- Cross-checked against the Studio-exported `.L5X` twins: controller identity/revisions, task types,
  program/routine names + languages, 21 controller tags, 12 program tags, `UDT_Test` members incl.
  the hidden `ZZZ` SINT + `TestBOOL` BIT view, AOI revision 1.7 + EnableIn/EnableOut parameters +
  `AOIDINTLocalTag` (DINT) + Logic routine, **MainRoutine's 3 ladder rungs + the AOI Logic rung +
  the "Im a Rung Comment" rung comment**.
- **Not yet decoded:** ST/SFC routine logic bodies (§8.7), tag default values, security info.
  The container round-trips byte-identically regardless, so a read→write pass preserves them
  untouched.

### 8.7 Rung-level logic — RLL source + comments + FBD body imported; ST/SFC pending (Update 74–76)

Rung source for **RLL (ladder)** routines is recovered and imported (`Core\Acd\AcdRungSource.cs`).
Two structures cooperate, both verified against `ACDTestsWithAOI.ACD` + its `.L5X` twin:

- **Region Map** — a top-level Comps.Dat component named `Region Map`. Modern payload: 78-byte
  prefix with a self-describing length at `0x4A` (`== payloadLen − 0x4A`), then 16-byte entries
  `(parent, sequence, unknown, object_id)` starting at `0x4E` (a trailing 12-byte partial entry is
  ignored; legacy files use a 28-byte prefix with entries at `0x1C`). `parent` is the routine's
  object id; entries are ordered by the **sequence** field (the entry's second u32 — Studio stores
  the rung order there). Verified: `MainRoutine` (0xEC6E6092) → rungs 0/1/2, AOI `Logic`
  (0x7935AF04) → 1 rung.
- **SbRegion.Dat** — generic `.Dat` record stream. Each 0xFAFA record: rung object id at payload
  offset **6** (the u32 at offset 0 is a small per-instruction signature, *not* the id), a 29-byte
  language tag at 10 (`"Rung NT"`/`"REGION NT"` for logic; `REGION AST`/`REGION LE UID`/
  `REGION_MANGLED_SPECIFIER`/`REGION_REF_COUNT` are skipped), record length u32 at 51, and the
  UTF-16LE source at 55. Tag/member references appear as `@<oid-hex>@` and are resolved against the
  component name table (`@bb593e67@` → `DINT`). Verified: `XIC(@bb593e67@.0)OTE(@bb593e67@.2);` →
  `XIC(DINT.0)OTE(DINT.2);`.

The resolved L5K neutral text is fed to the existing `L5k.L5kRungText.ParseRung` (same parser the
L5X importer uses), so the rung condition tree is identical to an L5X import. **Verified:**
`MainRoutine` = `NOP();` / `XIC(DINT.0)OTE(DINT.2);` / `XIC(DINT.2)OTE(DINT.3);` and AOI `Logic` =
`NOP();` — an exact match to the `.L5X` twin.

**Rung comments** are recovered from `Comments.Dat` (`Core\Acd\AcdCommentSource.cs`, Update 75). Each
0xFAFA record is an ASCII comment keyed by `parent = (comment_id << 16) | cip_type` — the same key an
object's RxGeneric header carries at payload offsets `0x0C`/`0x0A`. A record is a *user rung comment*
(not schema/metadata) when its `rung_content` field (u32 at `+4` of the 13-byte `unknown_1` block,
i.e. body offset `0x12`) is non-zero; the **1-based rung index** is the `object_id` u4 at `0x1B`, and
the NUL-terminated ASCII text follows at `0x2C`. Verified: `Im a Rung Comment` (parent `0x10070068`,
object_id 1) lands on `MainRoutine` rung 0 — matching the `.L5X` twin. (Note: in current files every
routine shares one comment key, so comments are attached by rung index within that key — the same
join the reference tooling uses.)

**Routine → region linkage (RegnLink.Dat, Update 76).** The routine→region hop is resolved by
`RegnLink.Dat`, which holds a flat, file-ordered list of 20-byte node records —
`[u32 0][u32 0xFFFFFFFF][oid][oid][first_child]` — one per routine and per logic-region group.
Studio writes a **non-ladder** routine's logic region as the node record that immediately *follows*
the routine's own node record. Verified in `ACDTestsWithAOI.ACD`: `FBDRoutine` (0xF4659F70) is
followed by FBD region `0x58BC9152`; `SequentialFunctionChart` (0x793C90D0) by `0xAFF03AC9`;
`STRoutine` (0x85DD3225) by `0xF560BC8D`. Ladder routines are followed by the next routine instead
(their rungs hang off the Region Map directly), so only non-ladder routines query the link.
`Core\Acd\AcdRegionLinkSource.cs` scans the node records and exposes `TryGetNextNode`.

**FBD bodies — imported (Update 76).** The FBD region `0x58BC9152` *is* a Region-Map parent; its
children's `REGION NT` texts are the FBD routine body in Studio's neutral form (instruction calls
like `MOV(...)`, `OTL(...)`, `XIC(...)`, `OTE(...)`, `AND(...)`, interleaved with structural
`start_block(...)`/`end_block`/`ATI` markers and AOI-instance pin-assignment "glue").
`Core\Acd\AcdFbdText.cs` parses each instruction call into an `FbdBlock` (mnemonic + comma-split
operands) in evaluation order, skipping the structural markers — giving `FBDRoutine.Fbd` 20 blocks
(the L5X twin's `BAND`/`BOR`/`AND` block types plus the MOV/OTL/XIC/OTE glue). This is a
best-effort flat list: the L5X twin's richer diagram (named blocks, `IRef`/`ORef`, pin-level
`Wire`s) is not reconstructed, so `FbdContent.Wires` stays empty. **Verified** by the
`acd: ACDTests FBD routine body` smoke test.

**Still pending (with what the recon established):**

- **ST/SFC bodies.** The regions that follow `STRoutine` (`0xF560BC8D`) and `SequentialFunctionChart`
  (`0xAFF03AC9`) carry **no** SbRegion `REGION NT` text, and the ST source (`DINT := DINT AND UDINT;`)
  is **not stored as plaintext** in any archive entry or routine payload. The routine records do carry
  a 64-byte `42 00 00 08`-prefixed high-entropy blob (60 bytes after the prefix; the SFC one begins
  with ASCII `SHO2`) in the generated-layout section — almost certainly an encrypted/compressed source
  block, not yet cracked. SFC/ST therefore import with the correct language but an empty body until
  that encoding is broken.
