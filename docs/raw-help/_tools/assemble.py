# -*- coding: utf-8 -*-
"""Assemble docs/INSTRUCTION_SET.md from compiled sections + summary CSV."""
import os, re, csv

DOCS = r'D:\Workspace2\OpenLogix5000\docs'
SEC = os.path.join(DOCS, 'compiled', 'sections')
RAW = os.path.join(DOCS, 'raw-help')

CAT_ORDER = [
    ('01_advanced-math-instructions.md',        'Advanced Math Instructions'),
    ('02_array--file--shift-instructions.md',   'Array (File)/Shift Instructions'),
    ('03_array-file-misc-instructions.md',      'Array File-Misc Instructions'),
    ('04_ascii-conversion-instructions.md',     'ASCII Conversion Instructions'),
    ('05_ascii-string-instructions.md',         'ASCII String Instructions'),
    ('06_bit-instructions1.md',                 'Bit Instructions'),
    ('07_compare-instructions.md',              'Compare Instructions'),
    ('08_compute-math-instructions.md',         'Compute/Math Instructions'),
    ('09_debug-instructions.md',                'Debug Instructions'),
    ('10_filter-instructions.md',               'Filter Instructions'),
    ('11_for-break-instructions.md',            'For/Break Instructions'),
    ('12_input-output-instructions.md',         'Input/Output Instructions'),
    ('13_license-instructions.md',              'License Instructions'),
    ('14_logical-and-move-instructions.md',     'Logical and Move Instructions'),
    ('15_math-conversion-instructions.md',      'Math Conversion Instructions'),
    ('16_move-logical-instructions.md',         'Move/Logical Instructions'),
    ('17_program-control-instructions.md',      'Program Control Instructions'),
    ('18_select-limit-instructions.md',         'Select/Limit Instructions'),
    ('19_sequencer-instructions.md',            'Sequencer Instructions'),
    ('20_special-instructions.md',              'Special Instructions'),
    ('21_statistical-instructions.md',          'Statistical Instructions'),
    ('22_timer-and-counter-instructions.md',    'Timer and Counter Instructions'),
    ('23_trigonometric-instructions.md',        'Trigonometric Instructions'),
]

FACTS = """### 1. TON timing rule (exact)

The TON time base is always 1 millisecond (`.PRE` is in ms; for a 2 s timer enter 2000). Each time the
instruction executes while enabled it computes:

    ACC = ACC + (current_time - last_time_scanned)

and then sets `last_time_scanned = current_time`. The `.DN` bit is set to true when the timer completes.

### 2. TON pause/resume and non-retentive reset

While enabled, timing can be paused by setting `.DN` to true and resumed by clearing `.DN` to false.
When rung-condition-in is false — and on Prescan and Postscan — `.EN`, `.TT`, `.DN` are cleared to false
and `.ACC` is cleared to zero. TON is non-retentive: accumulated value does not survive a false rung.

### 3. RTO is retentive (the key difference from TON)

RTO "is a retentive timer that accumulates time when the instruction is enabled." Its execution table
clears only `.EN`/`.TT` on Prescan and on rung-condition-in false; `.ACC` is NOT cleared (Postscan: N/A).
Only a RES instruction clears `.ACC`. RTO can also be paused/resumed via `.DN` like TON.

### 4. TOF accumulates while the rung is FALSE

"The TOF instruction is a non-retentive timer that accumulates time when the instruction is enabled
(rung-condition-in is false)." While rung-condition-in is true: `.EN`=true, `.TT`=false, `.DN`=true,
`.ACC`=0. On Prescan and Postscan: `.EN`/`.TT`/`.DN` cleared to false and `.ACC` set equal to `.PRE`.

### 5. CTU counts on the false-to-true transition only

"When rung-condition-in is set to true and .CU is false, ACC will be incremented by one. When
rung-condition-in is false, .CU will be cleared to false." Prescan sets `.CU` true to prevent an invalid
increment during the first program scan. Counting continues past `.PRE`: once `.DN` is set it remains set
and `.ACC` keeps incrementing (per the documented example) until RES resets the counter. Postscan: N/A.

### 6. CTD is the exact mirror of CTU

"When rung-condition-in is set to true and .CD is false, .ACC will be decremented by one. When
rung-condition-in is false, .CD will be cleared to false." Prescan sets `.CD` true "to prevent invalid
decrements during the first program scan."

### 7. RES reset targets (exact)

When true, RES clears: TIMER — `.ACC` to 0 and control status bits to false; COUNTER — `.ACC` to 0 and
control status bits to false; CONTROL — `.POS` to 0 and control status bits to false. Prescan: N/A.

### 8. JMP/LBL branch rules

When true, JMP skips to the referenced LBL and execution continues there; when false it has no effect.
JMP and LBL must be in the same routine. Jumps may go forward (saves scan time by omitting logic) or
backward (repeats logic — beware watchdog timeouts). "Jumped logic is not scanned. Place critical logic
outside the jumped zone." The label must exist before an offline download.

### 9. MCR zone semantics (override bit)

MCR forces every instruction in its zone to execute as if rung-condition-in is false. Each execution of
an MCR with rung-condition-in false TOGGLES the override — there is only ONE override bit per program
(zones cannot be nested; nesting creates multiple smaller zones). Two MCRs normally bracket a zone: a
conditioned start and an unconditional terminator. The MCR must be the last instruction of its rung.
The override bit resets at the end of the routine and when a subroutine/AOI returns. Do not jump into an
MCR zone (if the starting MCR is not executed, the zone is not disabled).

### 10. JSR/SBR subroutine scanning and ONS one-shot behavior

JSR invokes a subroutine. On Prescan the controller executes ALL subroutines (RET instructions are
ignored so every rung is prescanned; input/return parameters are not passed; a subroutine invoked
multiple times is prescanned only once). ONS keeps a storage bit that "retains the rung-condition-in
from the last time the instruction was executed"; its output is true for one scan on the false-to-true
transition of rung-condition-in. Prescan sets the storage bit true "to prevent an invalid trigger during
the first scan"; on rung false the storage bit and rung-condition-out are cleared."""

def demote(text):
    out = []
    for l in text.split('\n'):
        m = re.match(r'^(#{1,5})(\s)', l)
        if m:
            out.append('#' + l)
        else:
            out.append(l)
    return '\n'.join(out)

def main():
    parts = []
    # ---------- header ----------
    parts.append("""# Studio 5000 Logix Designer v37 — Instruction Set Reference (Clean-Room Compilation)

**Source:** Rockwell Automation, Studio 5000 Logix Designer Online Help v37.00 (official vendor documentation)
**Base URL:** `https://www.rockwellautomation.com/en-us/docs/studio-5000-logix-designer/37-00/contents-ditamap/`
**Crawled:** 2026-12-21 (browser capture of `document.body.innerText`; 256/256 pages OK, 0 failures)
**Purpose:** ground-truth reference for the OpenLogix5000 clean-room PLC instruction implementation.
**Fidelity rule:** semantics are copied verbatim from the vendor pages. Anything the page does not
document is marked "(not documented on page)" — nothing has been invented. Where the page's innerText
layout could not be converted to a table (rowspan tables, separator-less pin tables), the verbatim
text lines are preserved as-is.

## Document map

| Artifact | Location | Contents |
|---|---|---|
| Raw page dumps | `docs\\raw-help\\<category>\\*.txt` | 256 verbatim pages: 144 instruction entries + concept pages + reference pages |
| Concept pages | `docs\\raw-help\\_concepts\\*.txt` | 18 concept/reference pages (data types, conversions, timing, attributes...) |
| Page inventory | `docs\\raw-help\\_inventory.txt` | 454 href+title entries for categories not dumped (Motion, Safety, PlantPAx, Drives, Alarm, SFC, Process Control, ...) |
| Compiled sections | `docs\\compiled\\sections\\NN_*.md` | Per-category compiled reference (this document's part III) |
| Summary CSV | `docs\\compiled\\_summary_rows.csv` | Machine-readable summary (mnemonic, category, purpose, signature, source) |
| Converter | `docs\\raw-help\\_tools\\convert.py` | Deterministic raw-dump -> markdown compiler (re-runnable) |
""")

    # ---------- summary table ----------
    rows = []
    with open(os.path.join(DOCS, 'compiled', '_summary_rows.csv'), encoding='utf-8') as f:
        for r in csv.DictReader(f):
            rows.append(r)
    parts.append('## Part I — Instruction summary (%d instructions)\n' % len(rows))
    parts.append('| Mnemonic | Category | Purpose | Operand signature |')
    parts.append('|---|---|---|---|')
    for r in sorted(rows, key=lambda r: (r['category'], r['mnemonic'].upper())):
        purpose = (r['purpose'] or '(not documented)').replace('|', '\\|')
        if len(purpose) > 180:
            purpose = purpose[:177] + '...'
        sig = (r['sig'] or '(not documented)').replace('|', '\\|')
        parts.append('| %s | %s | %s | `%s` |' % (r['mnemonic'], r['category'], purpose, sig))
    parts.append('')

    # ---------- semantics facts ----------
    parts.append('## Part II — Implementation-critical semantics (timers, counters, branches)\n')
    parts.append('All facts below are verbatim or near-verbatim from the v37 help pages '
                 '(see each instruction\'s entry in Part III for the full execution tables and fault codes).\n')
    parts.append(FACTS)
    parts.append('')

    # ---------- category sections ----------
    parts.append('## Part III — Instruction reference by category\n')
    for fname, catname in CAT_ORDER:
        p = os.path.join(SEC, fname)
        if not os.path.isfile(p):
            parts.append('> MISSING section file: %s\n' % fname)
            continue
        with open(p, encoding='utf-8') as f:
            parts.append(demote(f.read()))
        parts.append('')

    # ---------- concepts index ----------
    parts.append('## Part IV — Concept & reference pages (verbatim dumps)\n')
    parts.append('Full text of each page is in `docs\\raw-help\\_concepts\\`:\n')
    cdir = os.path.join(RAW, '_concepts')
    for f in sorted(os.listdir(cdir)):
        if not f.endswith('.txt'):
            continue
        p = os.path.join(cdir, f)
        title = ''
        with open(p, encoding='utf-8') as fh:
            for l in fh:
                s = l.strip()
                if s and '\u27e9' not in s and s not in ('SHARE', 'PRINT'):
                    title = s
                    break
        parts.append('- `%s` — %s' % (f, title or '(no title line)'))
    parts.append('')

    # ---------- inventory pointer ----------
    parts.append('## Part V — Non-dumped categories (inventory only)\n')
    inv = os.path.join(RAW, '_inventory.txt')
    n_inv = sum(1 for l in open(inv, encoding='utf-8') if l.strip()) if os.path.isfile(inv) else 0
    parts.append('''The remaining instruction categories were inventoried (href + title) but not dumped, per task scope.
See `docs\\raw-help\\_inventory.txt` (%d entries) for: Motion, Motion Move, Motion Coordinate Systems,
Motion Coupled, Motion Axis, Motion Axis Group, Motion Instruction, PlantPAx, PlantPAx Base, PlantPAx
Device, PlantPAx Motion, Safety, Safety Instruction, Safety Extreme, Metal Form, Drives, Drive Safety,
Equipment Sequence, Equipment Phase, Alarm, Analog Alarm, SFC, Process Control, and attribute-reference
sub-categories. Each entry records the page title and relative path under the v37 help base URL.

## Reproducing / extending

- Re-run the compiler: `python docs\\raw-help\\_tools\\convert.py` (reads `docs\\raw-help\\`,
  writes `docs\\compiled\\sections\\` + `_summary_rows.csv`).
- Raw dumps are the ground truth; compiled sections are derived. If a dump is re-crawled, re-run the
  compiler to refresh Part III.
''' % n_inv)

    out = os.path.join(DOCS, 'INSTRUCTION_SET.md')
    with open(out, 'w', encoding='utf-8') as f:
        f.write('\n'.join(parts))
    print('WROTE', out, os.path.getsize(out), 'bytes')

if __name__ == '__main__':
    main()