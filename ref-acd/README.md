# ref-acd — real `.ACD` reference fixtures

These are **real Studio 5000 / RSLogix 5000 `.ACD` project files** used to validate the
OpenLogix5000 `.ACD` reader/writer. They are not Rockwell code — they are project data files
published in the open-source **hutcheb/acd** project ("Rockwell ACD Tools"):

- Source: <https://github.com/hutcheb/acd> (branch `main`)
- License: Apache License 2.0 (see `D:\Workspace2\studio-recon\acd-ref\LICENSE`)
- Location when fetched: `resources/` in that repository

## Files

| File | Notes |
|---|---|
| `CuteLogix.ACD` | Small controller project (25 archive entries, 7061 component records). Primary format fixture. |
| `ACDTestsWithAOI.ACD` + `ACDTestsWithAOI.L5X` | `.ACD` / `.L5X` **twin pair** — same project in both formats; used to cross-check decode. |
| `ACDTestsEmptyRedundant.ACD` + `ACDTestsEmptyRedundant.L5X` | `.ACD` / `.L5X` twin pair (empty, redundant-controller project). |

## Format knowledge (verified against these files)

The `.ACD` container is an **archive**: the file ends with `(u32 fileCount, u32 unknown)`;
the record table sits at `size - fileCount*528 - 8`; each 528-byte entry is a UTF-16LE name
(NUL-terminated, zero-padded to 520 bytes) followed by `u32 length`, `u32 offset`; each payload
is gzip (`1F 8B`) or stored raw. Inside are `Comps.Dat`, `SbRegion.Dat`, `Comments.Dat`,
`Nameless.Dat`, `QuickInfo.XML`, `TagInfo.XML`, `XRefs.Dat` … (each a `.Dat` record stream).

Full field-level notes: `docs\ACD_RE.md` §7 and the reference sources in
`D:\Workspace2\studio-recon\acd-ref\src\`.

## Provenance

The format was reverse-engineered by the hutcheb/acd authors, not copied from Rockwell code.
Format knowledge is used here for interoperability: OpenLogix5000 reads/writes `.ACD` files
itself in C# (`src\OpenLogix5000.Core\Acd\`); no Python is involved at runtime.
