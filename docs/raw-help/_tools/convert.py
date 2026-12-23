# -*- coding: utf-8 -*-
"""
convert.py — Compile raw Studio 5000 Logix Designer v37 help dumps (document.body.innerText)
into a structured INSTRUCTION_SET.md reference.  (v4: first-cell header detection,
multi-line cell merging, controller-split data-type columns, FBD labels.)
"""
import os, re, csv

BASE = r'D:\Workspace2\OpenLogix5000\docs\raw-help'
OUTDIR = r'D:\Workspace2\OpenLogix5000\docs\compiled\sections'
DOCS = r'D:\Workspace2\OpenLogix5000\docs'

CATS = [
    ('advanced-math-instructions',        'Advanced Math Instructions'),
    ('array--file--shift-instructions',   'Array (File)/Shift Instructions'),
    ('array-file-misc-instructions',      'Array File-Misc Instructions'),
    ('ascii-conversion-instructions',     'ASCII Conversion Instructions'),
    ('ascii-string-instructions',         'ASCII String Instructions'),
    ('bit-instructions1',                 'Bit Instructions'),
    ('compare-instructions',              'Compare Instructions'),
    ('compute-math-instructions',         'Compute/Math Instructions'),
    ('debug-instructions',                'Debug Instructions'),
    ('filter-instructions',               'Filter Instructions'),
    ('for-break-instructions',            'For/Break Instructions'),
    ('input-output-instructions',         'Input/Output Instructions'),
    ('license-instructions',              'License Instructions'),
    ('logical-and-move-instructions',     'Logical and Move Instructions'),
    ('math-conversion-instructions',      'Math Conversion Instructions'),
    ('move-logical-instructions',         'Move/Logical Instructions'),
    ('program-control-instructions',      'Program Control Instructions'),
    ('select-limit-instructions',         'Select/Limit Instructions'),
    ('sequencer-instructions',            'Sequencer Instructions'),
    ('special-instructions',              'Special Instructions'),
    ('statistical-instructions',          'Statistical Instructions'),
    ('timer-and-counter-instructions',    'Timer and Counter Instructions'),
    ('trigonometric-instructions',        'Trigonometric Instructions'),
]
ALL_CAT_NAMES = [c[1] for c in CATS]

INDEX_ONLY_EXACT = {
    'compare-instructions': ['gt-flow-chart--true-.txt', 'valid-operators.txt', 'what-is-zero-fill-.txt'],
    'compute-math-instructions': ['fbd-functions.txt', 'function-overloading.txt'],
    'program-control-instructions': ['mcr-flow-chart--false-.txt'],
    'array-file-misc-instructions': ['all-mode-flow-chart-fsc.txt', 'numerical-mode.txt',
                                     'numeric-mode-flow-chart-fsc.txt', 'incremental-mode.txt',
                                     'incremental-mode-flow-chart-fsc.txt', 'array-tag.txt',
                                     'standard-deviation.txt'],
}
IO_FULL = {'message--msg-.txt', 'get-system-value--gsv--and-set-system-value--ssv-.txt',
           'immediate-output--iot-.txt', 'reference--ref-.txt'}

KNOWN_HEADINGS = {'Available Languages', 'Operands', 'Description', 'Execution',
                  'Affects Math Status Flags', 'Major/Minor Faults'}
EXAMPLE_RE = re.compile(r'^Examples?(\s+\d+)?\s*$')
STRUCT_RE = re.compile(r'^([A-Z][A-Z0-9_]{1,30}) Structure\s*$')
LANG_LABELS = {'Ladder Diagram', 'Function Block', 'Function Block Diagram', 'Structured Text'}
STOP_LABELS = LANG_LABELS | {'FBD Block', 'FBD Function', 'FBD Block Diagram'}

FLOWCHART_CAPTION_RE = re.compile(r'^[A-Z0-9].*Flow Chart \((?:True|False)\)\s*$')

def read_lines(path):
    with open(path, encoding='utf-8', newline='') as f:
        txt = f.read()
    lines = txt.split('\n')
    return [(l[:-1] if l.endswith('\r') else l) for l in lines]

def is_heading(s):
    s = s.strip()
    return (s in KNOWN_HEADINGS) or bool(EXAMPLE_RE.match(s)) or bool(STRUCT_RE.match(s))

def is_section_heading(s, next_line):
    s = s.strip()
    if not is_heading(s):
        return False
    # 'Description' is also an operand-table header cell; that cell is followed by a
    # blank line, whereas a real 'Description' section heading is followed by content.
    if s == 'Description' and (next_line is None or next_line.strip() == ''):
        return False
    return True

def is_table_stop(s):
    s = s.strip()
    if s == 'Description':
        return False
    if s in STOP_LABELS:
        return True
    return is_heading(s)

EMBED_HEAD_RE = re.compile(r'(?<=[a-z.])(Description|Execution|Operands|Available Languages|Affects Math Status Flags|Major/Minor Faults)(?=[A-Z])')

EMBED_HEADINGS = ('Affects Math Status Flags', 'Major/Minor Faults', 'Available Languages',
                  'Description', 'Execution', 'Operands')

def split_embedded_headings(content):
    """Some pages concatenate section headings into the preceding text cell without
    newlines (innerText quirk, e.g. find-string page). Re-insert line breaks."""
    expanded = []
    for l in content:
        ms = [m for m in EMBED_HEAD_RE.finditer(l) if m.start() > 0]
        if not ms:
            expanded.append(l)
            continue
        prev = 0
        for m in ms:
            expanded.append(l[prev:m.start()])
            prev = m.start()
        expanded.append(l[prev:])
    out = []
    for l in expanded:
        if l.strip() == '':
            out.append(l)   # preserve blank/whitespace-only lines (row separators!)
            continue
        cur = l
        while cur:
            m = re.match(r'^(Yes|No)(?=[A-Z])', cur)
            if m:
                out.append(m.group(1))
                cur = cur[m.end():]
                continue
            for h in EMBED_HEADINGS:
                if cur.startswith(h):
                    rest = cur[len(h):]
                    if rest and (rest[0].isupper() or rest[0].isdigit()):
                        out.append(h)
                        cur = rest
                        break
            else:
                out.append(cur)
                break
    return out

def extract_content(lines, drop_names):
    bi = None
    for i, l in enumerate(lines):
        if '\u27e9' in l:
            bi = i
            break
    if bi is not None:
        start = bi + 1
    else:
        start = 0
        for i, l in enumerate(lines):
            if l.strip() == 'PRINT':
                start = i + 1
                break
    while start < len(lines) and lines[start].strip() in ('SHARE', 'PRINT', ''):
        start += 1
    end = len(lines)
    for i in range(start, len(lines)):
        if lines[i].strip() == 'Provide Feedback':
            end = i
            break
    content = split_embedded_headings(lines[start:end])
    drop = set(n.lower() for n in drop_names if n)
    while content and content[-1].strip().lower() in drop:
        content.pop()
    while content and content[-1].strip() == '':
        content.pop()
    return content

def split_sections(content):
    intro, sections, cur_head, cur = [], [], None, []
    n = len(content)
    for idx, l in enumerate(content):
        nxt = content[idx + 1] if idx + 1 < n else None
        if is_section_heading(l, nxt):
            if cur_head is not None or cur:
                sections.append((cur_head, cur))
            cur_head, cur = l.strip(), []
        else:
            if cur_head is None:
                intro.append(l)
            else:
                cur.append(l)
    if cur_head is not None or cur:
        sections.append((cur_head, cur))
    return intro, sections

# ---------------- table parsing ----------------

def cells_of_line(l):
    return [p.strip() for p in l.split('\t') if p.strip() != '']

def match_row(lines, j):
    """Parse one table row starting at line j. Handles:
       - pattern A: one tab-separated line per row
       - pattern B: one cell per line, tab-only/whitespace-only lines as intra-row separators
       - consecutive text lines merge into a single (multi-line) cell
       Row ends at a truly blank line, a pattern-A line mismatch, a heading,
       a language/FBD label, or a flow-chart caption."""
    n = len(lines)
    if j >= n:
        return None
    if '\t' in lines[j]:
        c = cells_of_line(lines[j])
        if len(c) >= 2:
            return c, j + 1
    cells, cur, seen_sep = [], None, False
    while j < n:
        l = lines[j]
        s = l.strip()
        if l == '':
            break
        if s == '':
            # whitespace-only line. A pure-tab line is an intra-row cell separator.
            # A line with other whitespace (e.g. no-break spaces \xa0) is a separator
            # only when followed by a tab-only line; otherwise it terminates the row.
            if l.strip('\t') == '':
                if cur is not None:
                    seen_sep = True
                j += 1
                continue
            nxt = lines[j + 1] if j + 1 < n else ''
            if nxt.strip() == '' and '\t' in nxt:
                if cur is not None:
                    seen_sep = True
                j += 1
                continue
            break
        if '\t' in l and len(cells_of_line(l)) >= 2:
            break
        if is_table_stop(s):
            break
        if FLOWCHART_CAPTION_RE.match(s) and not s.startswith('See'):
            break
        if cur is not None and seen_sep:
            cells.append(cur)
            cur, seen_sep = s, False
        elif cur is not None:
            cur = cur + '\n' + s
        else:
            cur = s
        j += 1
    if cur is not None:
        cells.append(cur)
    if not cells:
        return None
    return cells, j

def normalize_header_cells(cells):
    """A header may arrive as one merged multi-line cell (consecutive lines without
    tab separators). Split it back into individual header cells."""
    if len(cells) == 1 and '\n' in cells[0]:
        parts = [x.strip() for x in cells[0].split('\n') if x.strip()]
        if len(parts) >= 2:
            return parts
    return cells

def header_kind(cells):
    cells = normalize_header_cells(cells)
    if not cells:
        return None
    first = cells[0].strip().lower()
    if (first.startswith('operand') or first.startswith('variable')) and len(cells) >= 2:
        return 'operand'
    if first.startswith('condition'):
        return 'exec'
    if first.startswith('fault type'):
        return 'fault'
    if first.startswith('attribute') and len(cells) >= 2:
        return 'operand'
    if first == 'mnemonic' and len(cells) >= 2:
        return 'operand'
    if first == 'bit' and len(cells) >= 3:
        return 'operand'
    if re.match(r'^(input|output)\s+(operands?|parameters?|pins?)', first) and len(cells) >= 2:
        return 'operand'
    return None

# row validators
def ok_operand(cells):
    # 2-cell rows occur in rowspan-continuation tables (e.g. PID .CTL bits)
    return 2 <= len(cells) <= 6 and all(len(c) < 800 for c in cells)

def ok_exec(cells):
    if not (1 <= len(cells) <= 4):
        return False
    first = cells[0]
    return len(first) < 80 and '. ' not in first

def ok_struct(cells):
    if not (2 <= len(cells) <= 5):
        return False
    first = cells[0]
    return len(first) <= 50 and '. ' not in first

def ok_fault(cells):
    if len(cells) < 2:
        return False
    return bool(re.match(r'^[0-9A-Fa-f#x]{1,14}$', cells[-1].strip()))

VALIDATORS = {'operand': ok_operand, 'exec': ok_exec, 'struct': ok_struct, 'fault': ok_fault}

def capture_rows(lines, j, ok):
    n = len(lines)
    rows = []
    while True:
        while j < n and lines[j].strip() == '':
            j += 1
        if j >= n:
            break
        r = match_row(lines, j)
        if r is None:
            break
        cells, j2 = r
        if j2 == j:
            break
        if not ok(cells):
            break
        rows.append(cells)
        j = j2
    return rows, j

def parse_table(lines, kind):
    """Scan lines for tables of the given kind; header identified by first-cell signature."""
    ok = VALIDATORS[kind]
    blocks, i, n = [], 0, len(lines)
    while i < n:
        peek = match_row(lines, i)
        if peek is not None:
            cells = normalize_header_cells(peek[0])
            j = peek[1]
            # A "header" with >6 cells is a merged-run artifact (tables on these pages
            # have at most 5 columns); leave such lines as verbatim text.
            if len(cells) <= 6 and header_kind(cells) == kind:
                rows, j = capture_rows(lines, j, VALIDATORS[kind])
                blocks.append(('table', cells, rows))
                i = j
                continue
        blocks.append(('text', lines[i]))
        i += 1
    return blocks

def parse_struct_table(lines):
    """Structure tables: first multi-cell row in the section is the header (labels vary)."""
    blocks, i, n = [], 0, len(lines)
    ok = VALIDATORS['struct']
    while i < n:
        peek = match_row(lines, i)
        if peek is not None:
            hdr = normalize_header_cells(peek[0])
            if 2 <= len(hdr) <= 6:
                rows, j = capture_rows(lines, peek[1], ok)
                blocks.append(('table', hdr, rows))
                i = j
                continue
        blocks.append(('text', lines[i]))
        i += 1
    return blocks

def parse_table_any(lines):
    """Detect tables of any kind (operand/exec/fault) in a mixed section body."""
    blocks, i, n = [], 0, len(lines)
    while i < n:
        peek = match_row(lines, i)
        if peek is not None:
            cells = normalize_header_cells(peek[0])
            if len(cells) <= 6:
                hk = header_kind(cells)
                if hk is not None:
                    rows, j = capture_rows(lines, peek[1], VALIDATORS[hk])
                    blocks.append(('table', cells, rows))
                    i = j
                    continue
        blocks.append(('text', lines[i]))
        i += 1
    return blocks

def md_table(header, rows, min_cols=None):
    ncol = max([len(header)] + [len(r) for r in rows]) if rows else len(header)
    if min_cols:
        ncol = max(ncol, min_cols)
    hdr = list(header) + [''] * (ncol - len(header))
    out = ['| ' + ' | '.join((h.replace('\n', '<br>') if h.strip() else '—') for h in hdr) + ' |',
           '|' + '|'.join(['---'] * ncol) + '|']
    for r in rows:
        rr = list(r) + [''] * (ncol - len(r))
        out.append('| ' + ' | '.join(c.replace('\n', '<br>') for c in rr[:ncol]) + ' |')
    out.append('')
    return out

def render_blocks(blocks, out):
    for b in blocks:
        if b[0] == 'text':
            s = b[1].strip()
            if s == '':
                continue
            if s in LANG_LABELS:
                out.append('**%s**' % s)
            else:
                out.append(b[1])
        else:
            _, header, rows = b
            out.extend(md_table(header, rows))

# ---------------- per-page processing ----------------

def mnemonic_from_title(title, fname):
    parens = re.findall(r'\(([A-Za-z][A-Za-z0-9_]{0,9})\)', title)
    mn = []
    for p in parens:
        if p in ('True', 'False'):
            continue
        mn.append(p)
    if mn:
        seen, out = set(), []
        for m in mn:
            if m.upper() not in seen:
                seen.add(m.upper())
                out.append(m)
        return ' / '.join(out)
    slug = fname[:-4] if fname.endswith('.txt') else fname
    tail = re.split(r'--+', slug)[-1].strip('-')
    tail = tail.split('-')[-1]
    tail = re.sub(r'[^A-Za-z0-9]', '', tail)
    return tail.upper() if tail else slug.upper()

def first_sentence(text):
    text = re.sub(r'\s+', ' ', text).strip()
    m = re.match(r'^(.{15,300}?\.)\s', text)
    if m:
        return m.group(1)
    return text[:200]

def process_page(path, catdir, catname):
    fname = os.path.basename(path)
    lines = read_lines(path)
    content = extract_content(lines, ALL_CAT_NAMES + [catname])
    if not content:
        return None
    title = ''
    for l in content:
        if l.strip():
            title = l.strip()
            break
    intro, sections = split_sections(content)

    applies_to, intro_purpose = '', ''
    for l in intro:
        s = l.strip()
        if not s or s == title:
            continue
        if s.startswith('This information applies to'):
            applies_to = s
        elif not intro_purpose:
            sl = s.lower()
            if (len(s) > 40 and 'instruction' in sl
                    and not sl.startswith(('this table', 'this information', 'the following table'))):
                intro_purpose = s

    sec, order = {}, []
    for h, body in sections:
        if h is None:
            continue
        key = h.strip()
        sec.setdefault(key, []).extend(body)
        if key not in order:
            order.append(key)

    def body_of(key):
        return sec.get(key, [])

    # languages
    langs_avail, langs_unavail = [], []
    for l in body_of('Available Languages'):
        s = l.strip()
        if s in LANG_LABELS:
            langs_avail.append(s)
        m = re.match(r'This instruction is not available in (ladder diagram|function block( diagram)?|structured text)', s, re.I)
        if m:
            langs_unavail.append(m.group(1).lower())
    def _canon(lang):
        ll = lang.lower()
        if 'structured text' in ll:
            return 'st'
        if 'ladder' in ll:
            return 'ld'
        if 'function block' in ll and 'diagram' in ll:
            return 'fbd'
        if 'function block' in ll:
            return 'fb'
        return ll
    unavail_canon = set(_canon(u) for u in langs_unavail)
    langs_avail = [l for l in langs_avail if _canon(l) not in unavail_canon]
    lang_str = ', '.join(langs_avail) if langs_avail else '(not documented on page)'
    if langs_unavail:
        nice = {'ld': 'Ladder Diagram', 'st': 'Structured Text', 'fbd': 'Function Block Diagram', 'fb': 'Function Block'}
        order = {'ld': 0, 'fb': 1, 'fbd': 2, 'st': 3}
        lang_str += ' (NOT available in: ' + ', '.join(nice[u] for u in sorted(unavail_canon, key=lambda x: order.get(x, 9))) + ')'

    # operands
    operand_md, operand_rows = [], []
    op_blocks = parse_table(body_of('Operands'), 'operand')
    first_done = False
    for b in op_blocks:
        if b[0] == 'text':
            s = b[1].strip()
            if s == '':
                continue
            if s in LANG_LABELS:
                operand_md.append('**%s**' % s)
            else:
                operand_md.append(b[1])
        else:
            _, header, rows = b
            if not first_done:
                operand_rows = rows
                first_done = True
            operand_md.extend(md_table(header, rows))
    pseudo = ''
    pm = re.search(r'([^\n]*pseudo-operand[^\n]*)', '\n'.join(content), re.I)
    if pm:
        pseudo = pm.group(1).strip()

    # structure tables
    struct_md = []
    for key in order:
        if not STRUCT_RE.match(key):
            continue
        struct_md.append('**%s**' % key)
        st_blocks = parse_struct_table(body_of(key))
        for b in st_blocks:
            if b[0] == 'text':
                s = b[1].strip()
                if s:
                    struct_md.append(b[1])
            else:
                _, header, rows = b
                struct_md.extend(md_table(header, rows))

    # description (with in-place table detection for FB/ST pages)
    desc_lines = list(body_of('Description'))
    while desc_lines and desc_lines[-1].strip() == '':
        desc_lines.pop()
    desc_md = []
    if desc_lines:
        desc_blocks = parse_table_any(desc_lines)
        render_blocks(desc_blocks, desc_md)

    # execution
    exec_md = []
    ex_blocks = parse_table(body_of('Execution'), 'exec')
    render_blocks(ex_blocks, exec_md)

    # math flags
    flags = ''
    for l in body_of('Affects Math Status Flags'):
        s = l.strip()
        if s in ('Yes', 'No'):
            flags = s
            break

    # faults
    fault_md = []
    f_blocks = parse_table(body_of('Major/Minor Faults'), 'fault')
    for b in f_blocks:
        if b[0] == 'text':
            s = b[1].strip()
            if s:
                fault_md.append(b[1])
        else:
            _, header, rows = b
            fault_md.extend(md_table(header, rows, min_cols=3))
            if rows and max(len(r) for r in rows) > len(header):
                fault_md.append('_(Leftmost column header not documented on page; rows list condition | fault type | fault code.)_')
                fault_md.append('')

    # examples
    ex_sections = [(k, body_of(k)) for k in order if EXAMPLE_RE.match(k)]

    # purpose & signature
    purpose = ''
    dlines = [l.strip() for l in desc_lines if l.strip()]
    if dlines:
        purpose = first_sentence(' '.join(dlines[:3]))
    if not purpose and intro_purpose:
        purpose = first_sentence(intro_purpose)
    sig = ''
    if operand_rows:
        names = [re.sub(r'\s*\(.*?\)\s*', '', r[0].replace('\n', ' ')).strip() for r in operand_rows if r and r[0]]
        if names:
            sig = '(%s)' % ', '.join(names)
    mn = mnemonic_from_title(title, fname)

    # assemble
    L = ['## %s — %s' % (mn, title), '']
    L.append('- **Category:** %s' % catname)
    L.append('- **Languages:** %s' % lang_str)
    L.append('- **Source:** docs\\raw-help\\%s\\%s' % (catdir, fname))
    if applies_to:
        L.append('- **Applies to:** %s' % applies_to.replace('This information applies to the ', 'Controllers: ').rstrip('.'))
    L.append('')
    if op_blocks:
        L += ['### Operands', '']
        L += operand_md
        L.append('Required/Default values: (not documented on page)')
        if pseudo:
            L += ['', '> %s' % pseudo]
        L.append('')
    if struct_md:
        L += ['### Structure members / status bits', '']
        L += struct_md
    L += ['### Description', '']
    L += desc_md if desc_md else ['(not documented on page)']
    L.append('')
    if exec_md:
        L += ['### Execution', '']
        L += exec_md
    if flags:
        L += ['### Affects Math Status Flags', '', flags, '']
    if fault_md:
        L += ['### Major/Minor Faults', '']
        L += fault_md
    for k, body in ex_sections:
        bl = list(body)
        while bl and bl[-1].strip() == '':
            bl.pop()
        if bl:
            L += ['### %s' % k.strip(), '']
            L += bl
            L.append('')
    L += ['### L5K / ladder text form', '']
    if sig:
        L.append('Operand order (L5K-style positional form): `%s%s`' % (mn.split(' / ')[0], sig))
    else:
        L.append('Operand order: (not documented on page)')
    if pseudo:
        L.append('Pseudo-operands: see the note under Operands (PRE/ACC-style pseudo-operands map to structure members).')
    L.append('(L5K text form is not documented on the help page; operand order taken from the operand table.)')
    L.append('')
    return {'mnemonic': mn, 'title': title, 'cat': catname, 'catdir': catdir,
            'file': fname, 'purpose': purpose, 'sig': sig, 'md': '\n'.join(L)}

def process_index_page(path, catdir, catname):
    fname = os.path.basename(path)
    lines = read_lines(path)
    content = extract_content(lines, ALL_CAT_NAMES + [catname])
    title, purpose = '', ''
    for l in content:
        s = l.strip()
        if not s:
            continue
        if not title:
            title = s
            continue
        if s.startswith('This information applies to'):
            continue
        if not purpose:
            purpose = first_sentence(s)
    mn = mnemonic_from_title(title, fname) if title else fname
    return ('### %s — %s\n\n- %s\n- Full page text: `docs\\raw-help\\%s\\%s`\n' %
            (mn, title, purpose or '(no summary)', catdir, fname))

def main():
    os.makedirs(OUTDIR, exist_ok=True)
    summary = []
    for ci, (catdir, catname) in enumerate(CATS, 1):
        d = os.path.join(BASE, catdir)
        if not os.path.isdir(d):
            print('MISSING DIR', catdir)
            continue
        files = sorted(f for f in os.listdir(d) if f.endswith('.txt') and f != '_category.txt')
        idx_exact = set(INDEX_ONLY_EXACT.get(catdir, []))
        entries, idx_entries = [], []
        for f in files:
            p = os.path.join(d, f)
            is_index = (f in idx_exact) or ('__' in f) or \
                       (catdir == 'input-output-instructions' and f not in IO_FULL)
            if is_index:
                idx_entries.append(process_index_page(p, catdir, catname))
            else:
                r = process_page(p, catdir, catname)
                if r:
                    entries.append(r)
                    summary.append({'mnemonic': r['mnemonic'], 'category': catname,
                                    'purpose': r['purpose'], 'sig': r['sig'],
                                    'source': 'docs\\raw-help\\%s\\%s' % (catdir, f)})
        entries.sort(key=lambda e: e['mnemonic'].upper())
        catdesc = ''
        cp = os.path.join(d, '_category.txt')
        if os.path.isfile(cp):
            cc = extract_content(read_lines(cp), ALL_CAT_NAMES + [catname])
            for l in cc:
                s = l.strip()
                if not s or s.startswith('This information applies to') or s.lower() == catname.lower():
                    continue
                catdesc = s
                break
        md = ['# %s' % catname, '']
        if catdesc:
            md += [catdesc, '']
        md += [e['md'] for e in entries]
        if idx_entries:
            md += ['### Related / reference pages (compact index)', '']
            md += idx_entries
        outp = os.path.join(OUTDIR, '%02d_%s.md' % (ci, catdir))
        with open(outp, 'w', encoding='utf-8') as fh:
            fh.write('\n'.join(md) + '\n')
        print('%-45s %3d entries %3d indexed' % (catname, len(entries), len(idx_entries)))
    with open(os.path.join(DOCS, 'compiled', '_summary_rows.csv'), 'w', encoding='utf-8', newline='') as fh:
        w = csv.DictWriter(fh, fieldnames=['mnemonic', 'category', 'purpose', 'sig', 'source'])
        w.writeheader()
        for r in summary:
            w.writerow(r)
    print('SUMMARY ROWS:', len(summary))

if __name__ == '__main__':
    main()