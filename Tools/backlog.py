#!/usr/bin/env python3
"""Read and check Quenchstone's feature backlog without loading it whole.

docs/backlog.md (~189 KB) and docs/backlog-prompts.md (~164 KB) are far past a
plain Read. This prints the part a task needs. Read-only: it never edits either
file. Stdlib only. Procedure around it: the `backlog` skill (.claude/skills/backlog/).

  show N [--no-prompt]  index row, item text, its "Priorities" clauses, conflicts,
                        session-map row and prompt(s)
  find WORDS...         items and "already in the game" rows holding every word
  next                  the next free item number
  deps [--idle-days N]  in progress (finish first), ready, blocked (by what),
                        long idle (no edit for N days, default 30: keep, park or drop?)
  parallel N M ...      conflicts and shared runs between items (a stage too: 9a 31b)
  lint                  drift a garden pass fixes (status, models, session map,
                        prompt hygiene, a prompt and its item disagreeing on a
                        dependency); exit 1 on errors only
  --backlog F --prompts F   read copies instead (try a change before it goes in)

Every live prompt declares its dependencies on one line above its ```text block:

  Relations: needs 4; needs later 63; never beside 2, 8 (same file); before 5a.

needs / never beside / before (what waits for it) are always there ("none" when
empty); "needs later" blocks a later part only, not the start. Entries are item
numbers, with a stage letter where one stage is meant (31a); a note goes in
parentheses. A staged item has a line per stage prompt; one prompt covering two
stages has "Relations (a):" and "Relations (b):". The earliest stage with a
prompt decides what blocks the item; later stages are told, not blocking.

The item side (item text and "Priorities, dependencies and merges") is read from
prose by keyword (needs, after, before, comes before, prerequisite for, never
beside, one at a time, may share). `lint` warns where the two sides disagree. The
prose reading is a heuristic: a finding is a place to look, not a verdict.
"""
import argparse
import datetime
import re
import subprocess
import sys
import time
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
BACKLOG = ROOT / 'docs' / 'backlog.md'
PROMPTS = ROOT / 'docs' / 'backlog-prompts.md'

# A status cell longer than this is a report, not a status: its detail belongs
# in the item text (51's cell reached 921 characters).
STATUS_MAX = 150
# An `in progress` row whose newest date is older than this is asked about.
STALE_DAYS = 7
# An open item nobody has edited (row or text, by git blame) for this long, and
# outside the author's order of work, is worth one keep/park/drop question.
IDLE_DAYS = 30
STATUS_WORDS = ('open', 'in progress', 'done', 'dropped', 'merged into', 'partly done', 'parked')
MODELS = ('Fable', 'Opus', 'Sonnet', 'Haiku')
EFFORT_RE = re.compile(r'\b(xhigh|high|medium|low|max)\b')
HEAVY_RE = re.compile(r'full eval|fps|benchmark|league|baselines', re.I)
# A prompt's declared dependencies (see the docstring).
REL_RE = re.compile(r'Relations(?: \(([a-d])\))?:\s*(.*)')
REL_FIELDS = ('needs later', 'needs', 'never beside', 'before')
ENTRY_RE = re.compile(r'(\d{1,3})([a-d])?(?:\s*\((.*)\))?$')
# "needs 44, 97 and 98": every number of the list, not the first alone.
NUMS = r'(\d{1,3}[a-d]?(?:(?:\s*,\s*and\s+|\s*,\s*|\s+and\s+)\d{1,3}[a-d]?)*)(?!\w|\.\d)'
# Items closed since the last "Backlog garden:" commit that make a pass due.
GARDEN_CLOSED = 10
# Days since the last "Weekly maintenance:" commit that make item 114's weekly run due.
MAINTENANCE_DAYS = 7


# ---------------------------------------------------------------- parsing

def read_lines(path):
    try:
        return path.read_text(encoding='utf-8').split('\n')
    except FileNotFoundError:
        sys.exit(f'backlog.py: {path} not found (run from the StarForge checkout)')


def strip_noise(text):
    """Text with what is not an item number blanked: code, URLs, dates, SHAs, units."""
    t = re.sub(r'`[^`]*`', ' ', text)
    t = re.sub(r'\]\([^)]*\)', ']', t)                       # link targets
    t = re.sub(r'\d{4}-\d{2}-\d{2}', ' ', t)                  # dates
    t = re.sub(r'\b\d{1,2}:\d{2}\b', ' ', t)                  # times
    t = re.sub(r'\b(?=[0-9a-f]*\d)(?=[0-9a-f]*[a-f])[0-9a-f]{7,40}\b', ' ', t)  # SHAs
    t = re.sub(r'\d+(?:\.\d+)+\w*', ' ', t)                   # versions, decimals
    t = re.sub(r'\d+\s*/\s*\d+', ' ', t)                      # scores 15/20
    t = re.sub(r'[+-]\d+', ' ', t)                            # signed numbers
    t = re.sub(r'\b(?:seed|map|Unity|step|steps|Build|build|phase|Phase|Act|act|case|top|ranks?|'
               r'F|x|Q|E|v|prompt|prompts|sheet|level|audit|Full|Quick|Macro)\s*-?\d+(?:\s*-\s*\d+)?\b',
               ' ', t)
    t = re.sub(r'\b\d+\s*(?:s|ms|min|h|m|fps|[KMG]?B|px|Hz|kHz|x|%|Elo|SE|games?|seeds?|lines?|'
               r'clips?|tracks?|levels?|points?|minutes|seconds|days|hours|voices?|sets?|kinds?|'
               r'types?|sessions?|items?|notes?|ideas?|players?|reviews?|calls?)\b', ' ', t)
    t = re.sub(r'\b\d+\s*v\s*\d+\b', ' ', t)                   # 2 v 2
    return t


def refs(text, maxn):
    """Item numbers named in text, in order of appearance (ranges expanded)."""
    t = strip_noise(text)

    def expand(m):
        a, b = int(m.group(1)), int(m.group(2))
        if 0 < a < b <= maxn and b - a <= 12:
            return ' ' + ', '.join(str(i) for i in range(a, b + 1)) + ' '
        return m.group(0)
    t = re.sub(r'(?<![\w.])(\d{1,3})\s*[-\u2013]\s*(\d{1,3})(?!\w|\.\d)', expand, t)
    out = []
    for m in re.finditer(r'(?<![\w.#/])(\d{1,3})(?:[a-d])?(?!\w|\.\d)', t):
        n = int(m.group(1))
        if 1 <= n <= maxn and n not in out:
            out.append(n)
    return out


def model_sets(text):
    """(models, efforts) named in a model cell or line; the reviewer's effort and
    any 'ultracode' column are not the session's."""
    t = re.sub(r'reviewer(?: at effort)?\s+\w+', ' ', text)
    t = re.sub(r'\bultracode\b', ' ', t)
    t = re.sub(r'\bwas\s+(?:' + '|'.join(MODELS) + r')\b[\w.]*', ' ', t)  # "(was Fable)": history, not the row
    return ({m for m in MODELS if re.search(r'\b' + m + r'\b', t)}, set(EFFORT_RE.findall(t)))


def split_outside_parens(text, sep):
    out, depth, cur = [], 0, ''
    for ch in text:
        depth += (ch == '(') - (ch == ')')
        if ch == sep and depth == 0:
            out.append(cur)
            cur = ''
        else:
            cur += ch
    out.append(cur)
    return [x.strip() for x in out if x.strip()]


def parse_relations(body):
    """A Relations line's fields: ({field: [(item, stage, note)]}, [problems])."""
    out, bad = {}, []
    for part in split_outside_parens(body.strip().rstrip('.'), ';'):
        field = next((f for f in REL_FIELDS if part.startswith(f + ' ')), None)
        if not field or field in out:
            bad.append(f'unreadable or repeated field "{part[:60]}"')
            continue
        out[field] = []
        rest = part[len(field):].strip()
        if re.match(r'none(?:\s*\(.*\))?$', rest):
            continue
        for e in split_outside_parens(rest, ','):
            m = ENTRY_RE.match(e)
            if m:
                out[field].append((int(m.group(1)), m.group(2), m.group(3) or ''))
            else:
                bad.append(f'"{e[:40]}" in "{field}" is not a number, a stage (31a) or one of those with a (note)')
    bad += [f'no "{f}" field (write "{f} none")' for f in ('needs', 'never beside', 'before') if f not in out]
    return out, bad


class Decl:
    """One Relations line: whose it is (the section's items, each with its stage) and what it says."""
    def __init__(self, nums, rec, line, qual, fields):
        self.nums, self.rec, self.line, self.qual = list(dict.fromkeys(nums)), rec, line, qual
        heading = rec[1].split('.')[0]
        self.stages = {int(a): b or None for a, b in re.findall(r'(\d+)([a-d])?', heading)}
        self.needs = fields.get('needs', [])
        self.later = fields.get('needs later', [])
        self.never = fields.get('never beside', [])
        self.before = fields.get('before', [])

    def stage(self, n):
        return self.qual or self.stages.get(n)


class Item:
    def __init__(self, num, title, area, status, model, line):
        self.num, self.title, self.area, self.status, self.model = num, title, area, status, model
        self.index_line = line
        self.sec = None          # (start, end) line indexes into backlog lines
        self.sec_title = ''

    @property
    def state(self):
        s = self.status.lower()
        for w in STATUS_WORDS:
            if s.startswith(w):
                return w
        return '?'

    @property
    def finished(self):
        return self.state in ('done', 'dropped', 'merged into')

    @property
    def host(self):
        m = re.match(r'merged into (\d+)', self.status.lower())
        return int(m.group(1)) if m else None


class Backlog:
    def __init__(self):
        self.lines = read_lines(BACKLOG)
        self.plines = read_lines(PROMPTS)
        self.items = {}
        self.dupes = []
        self._index()
        self.maxn = max(self.items) if self.items else 0
        self._sections()
        self._priorities()
        self._prompts()
        self._declarations()
        self._relations()

    # -- backlog.md
    def _index(self):
        start = next((i for i, l in enumerate(self.lines) if l.strip() == '## Index'), None)
        if start is None:
            sys.exit('backlog.py: no "## Index" heading in docs/backlog.md')
        for i in range(start + 1, len(self.lines)):
            l = self.lines[i]
            if l.startswith('## ') or l.strip() == '---':
                break
            if not re.match(r'\|\s*\d+\s*\|', l):
                continue
            cells = [c.strip() for c in l.strip().strip('|').split('|')]
            if len(cells) < 5:
                continue
            n = int(cells[0])
            it = Item(n, cells[1], cells[2], ' | '.join(cells[3:-1]), cells[-1], i)
            if n in self.items:
                self.dupes.append(n)
            self.items[n] = it

    def _sections(self):
        self.orphan_sections = []
        heads = [i for i, l in enumerate(self.lines)
                 if l.startswith('### ') or l.startswith('## ') or l.strip() == '---']
        for i, l in enumerate(self.lines):
            m = re.match(r'### (\d+)\. (.*)', l)
            if not m:
                continue
            n = int(m.group(1))
            end = next((h for h in heads if h > i), len(self.lines))
            if n in self.items:
                self.items[n].sec = (i, end)
                self.items[n].sec_title = m.group(2).strip()
            else:
                self.orphan_sections.append((n, i))
        self.notlisted = []
        s = next((i for i, l in enumerate(self.lines) if l.startswith('## Not listed')), None)
        if s is not None:
            for i in range(s + 1, len(self.lines)):
                l = self.lines[i]
                if l.startswith('## '):
                    break
                if l.startswith('| ') and not l.startswith('| Note') and not l.startswith('|---'):
                    self.notlisted.append((i, l))

    def section_text(self, n):
        it = self.items.get(n)
        if not it or not it.sec:
            return ''
        a, b = it.sec
        return '\n'.join(self.lines[a:b])

    def _priorities(self):
        """Blocks of the "Priorities, dependencies and merges" section, each split
        into clauses: [(line, label, clause)]."""
        self.clauses = []
        s = next((i for i, l in enumerate(self.lines) if l.startswith('## Priorities')), None)
        if s is None:
            return
        blocks, cur = [], None
        for i in range(s + 1, len(self.lines)):
            l = self.lines[i]
            if l.startswith('## '):
                break
            st = l.strip()
            if not st:
                cur = None
                continue
            new = st.startswith(('**', '- ')) or re.match(r'\d+(?:-\d+)?(?:, \d+)* added', st)
            if cur is None or new:
                cur = [i + 1, st]
                blocks.append(cur)
            else:
                cur[1] += ' ' + st
        for line, text in blocks:
            m = re.match(r'(?:- )?\*\*([^*]+?):?\*\*:?\s*(.*)', text)
            label, body = (m.group(1).strip(), m.group(2)) if m else ('', text)
            for c in re.split(r';\s+|(?<=[a-z0-9)])\.\s+(?=[A-Z0-9*(])', body):
                c = c.strip().rstrip('.')
                if c:
                    self.clauses.append((line, label, c))

    # -- backlog-prompts.md
    def _prompts(self):
        """Prompt sections: {item: [(heading line, heading, header line, has_text, start, end)]}
        and the session map rows."""
        self.prompts = {}
        self.pheads = []
        self.smap = []
        heads = [i for i, l in enumerate(self.plines) if l.startswith('## ') or l.startswith('### ')]
        for i, l in enumerate(self.plines):
            m = re.match(r'### ((?:\d+[a-d]?(?:\s*/\s*)?)+)\.\s*(.*)', l)
            if not m:
                continue
            nums = [int(x) for x in re.findall(r'(\d+)[a-d]?', m.group(1))]
            nums += [int(x) for x in re.findall(r'\((\d+)\)', m.group(2))]
            end = next((h for h in heads if h > i), len(self.plines))
            body = self.plines[i + 1:end]
            header = next((b.strip() for b in body if b.strip()), '')
            has_text = any(b.startswith('```') for b in body)  # older prompts use a bare fence
            rec = (i, l[4:].strip(), header, has_text, i, end)
            self.pheads.append((nums, rec))
            for n in dict.fromkeys(nums):
                self.prompts.setdefault(n, []).append(rec)
        s = next((i for i, l in enumerate(self.plines) if l.startswith('## Session map')), None)
        if s is not None:
            for i in range(s + 1, len(self.plines)):
                l = self.plines[i]
                if l.startswith('## ') or l.strip() == '---':
                    break
                if re.match(r'\|\s*\d', l):
                    cells = [c.strip() for c in l.strip().strip('|').split('|')]
                    keys = sorted({int(x) for x in re.findall(r'(\d+)[a-d]?', cells[0])} |
                                  {int(x) for x in re.findall(r'\((\d+)\)', cells[1] if len(cells) > 1 else '')})
                    self.smap.append((i, keys, cells))

    def smap_rows(self, n):
        return [r for r in self.smap if n in r[1]]

    # -- declared dependencies
    def _declarations(self):
        self.decls, self.decl_errors = [], []
        for nums, rec in self.pheads:
            if not rec[3]:          # "Done (<sha>): no prompt." declares nothing
                continue
            for i in range(rec[4] + 1, rec[5]):
                l = self.plines[i].strip()
                if l.startswith('```'):
                    break
                m = REL_RE.match(l)
                if not m:
                    continue
                fields, bad = parse_relations(m.group(2))
                self.decls.append(Decl(nums, rec, i, m.group(1), fields))
                self.decl_errors += [(i, x) for x in bad]

    def decls_of(self, n, stage=None):
        """n's Relations lines: a stage's own (plus unstaged ones), or all."""
        ds = [d for d in self.decls if n in d.nums]
        if stage and any(d.stage(n) for d in ds):
            ds = [d for d in ds if d.stage(n) in (stage, None)]
        return ds

    def current_stage(self, n):
        """The earliest stage that still has a prompt: it decides what blocks n."""
        return min((d.stage(n) for d in self.decls_of(n) if d.stage(n)), default=None)

    def stage_done(self, n, stage):
        """Is n (or its stage) finished? A finished stage's prompt is shrunk to "Done"."""
        it = self.items.get(n)
        if not it or it.finished or it.state == 'partly done' and not stage:
            return True
        if not stage:
            return False
        recs = [r for nums, r in self.pheads if n in nums
                and re.search(rf'(?<!\d){n}{stage}(?![\w])', r[1].split('.')[0])]
        if recs:
            return not any(r[3] for r in recs)
        current = self.current_stage(n)
        return bool(current) and stage < current

    def together(self, a, b):
        """a and b are built in one session (one prompt names both)."""
        return any(a in d.nums and b in d.nums for d in self.decls)

    # -- relations
    def _relations(self):
        """needs: {(a, b, source)}: a needs b first. never: {(a, b, source)}.
        share: {(a, b, source)}: one run or round could serve both."""
        self.needs, self.never, self.share = set(), set(), set()
        self.stage_needs = set()   # needs of a later stage (31c): told, but they do not block the item
        self.parked = set()
        mx = self.maxn
        # Priorities section
        for line, label, c in self.clauses:
            src = f'backlog.md:{line} ({label or "Priorities"})'
            low = c.lower()
            lab_refs = refs(label, mx)
            if 'parked' in low:
                before = c[:low.index('parked')]
                for n in (refs(before, mx) or lab_refs):
                    self.parked.add(n)
            if label.lower().startswith('dependencies') or ' before ' in f' {low} ' or ' after ' in f' {low} ':
                self._order_edges(c, src)
            if label.lower().startswith('never in parallel') or 'never beside' in low \
                    or 'never at once' in low or 'one at a time' in low:
                if 'invalidates' in low or 're-take' in low:
                    grp = refs(c, mx)
                    self._pairs(grp, self.share, src + ' baseline re-take')
                else:
                    self._never_clause(c, None, src)
            if re.search(r'may share|share one|one roster round|one session', low):
                self._pairs(refs(c, mx), self.share, f'{src}: {c[:90]}')
        # item texts: the subject is the item
        for n, it in self.items.items():
            if not it.sec:
                continue
            a, b = it.sec
            text = ' '.join(self.lines[a + 1:b])
            self._item_edges(n, text, f'item {n} text')
        # what the item side alone says: lint compares the declarations with it
        self.item_needs = {(a, b) for a, b, _ in self.needs}
        self.item_never = {(a, b) for a, b, _ in self.never}
        declared = {d.rec[0] for d in self.decls}
        for nums, rec in self.pheads:
            if rec[0] not in declared:
                # no Relations line (yet): the header's prose is all there is
                self._item_edges(nums[0], rec[2], f'prompts.md:{rec[0] + 1}', subjects=nums)
            else:
                for sent in re.split(r'(?<=[.;])\s+', rec[2]):
                    if re.search(r'may share|share one|one roster round', sent.lower()):
                        for o in refs(sent, mx):
                            for n in dict.fromkeys(nums):
                                if o != n:
                                    self.share.add((min(n, o), max(n, o), f'prompts.md:{rec[0] + 2}: {sent[:90]}'))
        self._declared_edges()
        # items built in one session are not two sessions that could collide
        self.never = {(a, b, src) for a, b, src in self.never if not self.together(a, b)}
        # merged items share their host's session
        for n, it in self.items.items():
            if it.host:
                self.share.add((min(n, it.host), max(n, it.host), f'{n} merged into {it.host}'))

    def _declared_edges(self):
        """Where an item has Relations lines they say what blocks it: the earliest
        stage's "needs" block, later stages' and "needs later" are told only."""
        covered = {n for d in self.decls for n in d.nums}
        prose = self.needs
        self.needs = {(a, b, s) for a, b, s in prose if a not in covered}
        said = set()
        for d in self.decls:
            src = f'prompts.md:{d.line + 1}'
            for n in d.nums:
                current, stage = self.current_stage(n), d.stage(n)
                for later, entries in ((False, d.needs), (True, d.later)):
                    for m, ms, _ in entries:
                        if m == n or m not in self.items or n not in self.items:
                            continue
                        said.add((n, m))
                        if self.stage_done(m, ms):
                            continue
                        if later or (stage and current and stage > current):
                            self.stage_needs.add((n, m, 'later' if later else stage, src))
                        else:
                            self.needs.add((n, m, src))
                for m, _, _ in d.never:
                    if m != n and m in self.items:
                        self.never.add((min(n, m), max(n, m), src))
        # said by the item and by no Relations line: block on it (lint warns)
        for a, b, src in prose:
            if a in covered and (a, b) not in said and not self.together(a, b):
                self.needs.add((a, b, src))

    def _pairs(self, grp, into, src):
        for i, a in enumerate(grp):
            for b in grp[i + 1:]:
                if a != b:
                    into.add((min(a, b), max(a, b), src))

    def _order_edges(self, c, src):
        mx = self.maxn
        # "A before B before C" / "A before B, C and every baseline"
        parts = re.split(r'\bbefore\b', c)
        for p, q in zip(parts, parts[1:]):
            left = refs(p, mx)
            right = refs(re.split(r'\bafter\b', q)[0], mx)
            if left and right:
                for x in left[-1:]:
                    for y in right:
                        if x != y:
                            self.needs.add((y, x, src))
        # "A after B"
        for m in re.finditer(r'(\d{1,3})[a-d]?\s+(?:comes\s+)?after\s+(\d{1,3})', strip_noise(c)):
            a, b = int(m.group(1)), int(m.group(2))
            if a != b and a <= mx and b <= mx:
                self.needs.add((a, b, src))

    def _never_clause(self, c, subjects, src):
        mx = self.maxn
        low = c.lower()
        m = re.search(r'never beside|not beside|never at once|one at a time|never in parallel|with', low)
        objs = refs(c[m.end():], mx) if m else []
        if subjects:
            for s in subjects:
                for o in objs:
                    if s != o:
                        self.never.add((min(s, o), max(s, o), src))
            return
        grp = refs(c, mx)
        # "70 after 69 and never beside 71": the clause's first item against what follows
        subj = refs(c[:m.start()], mx)[:1] if m else []
        if subj and objs and 'never beside' in low:
            for o in objs:
                self._pairs(subj + [o], self.never, src)
        else:
            self._pairs(grp, self.never, src)

    def _item_edges(self, n, text, src, subjects=None):
        mx = self.maxn
        subjects = subjects or [n]
        # a dated aside ("(2026-12-09, before 32)") is history, not an order; other
        # asides count only when they carry a relation word
        t = re.sub(r'\([^()]*\)', lambda m: ' ' if re.search(r'\d{4}-\d{2}-\d{2}', m.group(0)) else (
            m.group(0) if re.search(r'never|beside|before|after|first|needs|until|depends|prerequisite|waits|one at a time',
                                    m.group(0), re.I) else ' '), text)
        for sent in re.split(r'(?<=[.;])\s+', t):
            low = sent.lower()
            if re.search(r're-tak|baselines? (?:are|is) re', low):
                grp = refs(sent, mx)
                self._pairs(grp, self.share, src + ' baseline re-take')
                continue
            ns = strip_noise(sent)
            # this item needs X
            for m in re.finditer(r'(?:depends on|needs|after|waits for|comes after|builds on|until)\s+(?:item\s+)?' + NUMS,
                                 ns, re.I):
                for x in map(int, re.findall(r'\d+', m.group(1))):
                    if x <= mx and x not in subjects:
                        for s in subjects:
                            self.needs.add((s, x, src))
            # X needs this item, except "no build before 32", which says the opposite
            for m in re.finditer(r'(?:prerequisite (?:for|of)|comes before|before|ahead of)\s+(?:item\s+)?' + NUMS,
                                 ns, re.I):
                negated = re.search(r'\b(?:no|not|nothing|never)\b[^,;]{0,30}$', ns[:m.start()], re.I)
                for x in map(int, re.findall(r'\d+', m.group(1))):
                    if x <= mx and x not in subjects:
                        for s in subjects:
                            self.needs.add((s, x, src) if negated else (x, s, src))
            for m in re.finditer(r'(\d{1,3})\s+comes first', strip_noise(sent)):
                x = int(m.group(1))
                if x <= mx and x not in subjects:
                    for s in subjects:
                        self.needs.add((s, x, src))
            if re.search(r'never beside|not beside|never at once|one at a time', low):
                same = re.search(r'same "?never beside"? set as (\d+)', low)
                if same:
                    self._copy_never = getattr(self, '_copy_never', [])
                    self._copy_never.append((subjects, int(same.group(1)), src))
                else:
                    seg = sent[re.search(r'never beside|not beside|never at once|one at a time', low).start():]
                    self._never_clause(seg, subjects, src)
            if re.search(r'may share|share one|one roster round', low):
                for o in refs(sent, mx):
                    for s in subjects:
                        if o != s:
                            self.share.add((min(s, o), max(s, o), f'{src}: {sent.strip()[:90]}'))
        for subjects2, other, src2 in getattr(self, '_copy_never', []):
            for a, b, _ in list(self.never):
                if other in (a, b):
                    o = b if a == other else a
                    for s in subjects2:
                        if s != o:
                            self.never.add((min(s, o), max(s, o), src2))
        self._copy_never = []

    # -- derived
    def order_of_work(self):
        """Item numbers in the author's order: priority lines, then "Order of work"."""
        seq = []
        for it in self.items.values():
            if '**priority**' in it.status.lower():
                seq.append(it.num)
        for line, label, c in self.clauses:
            if label.lower().startswith(('priority', 'then', 'order of work')):
                for n in refs(c, self.maxn):
                    if n not in seq:
                        seq.append(n)
        return seq

    def blockers(self, n):
        """Why item n cannot start now: [(reason)]."""
        it = self.items[n]
        out = []
        s = it.status.lower()
        if n in self.parked or 'parked' in s or 'shelved' in s or s.startswith('open (later'):
            out.append('parked or later (the author)')
        m = re.search(r'(waits? for [^;)]*|needs the author[^;)]*|needs his [^;)]*)', s)
        if m:
            out.append(m.group(1))
        srcs = {}
        for a, b, src in sorted(self.needs):
            if a == n and b in self.items:
                srcs.setdefault(b, []).append(src)
        for b, ss in sorted(srcs.items()):
            dep = self.items[b]
            # the stages the current Relations lines name for b; none named: all of b
            named = sorted({ms or '' for d in self.decls_of(n, self.current_stage(n))
                            for m, ms, _ in d.needs if m == b})
            if dep.state == 'dropped':
                out.append(f'needs {b} (dropped!) [{"; ".join(ss)}]')
            elif not dep.finished and dep.state != 'partly done':
                if named and all(x and self.stage_done(b, x) for x in named):
                    continue
                what = ', '.join(f'{b}{x}' for x in named) or str(b)
                out.append(f'needs {what} ({dep.state}) [{"; ".join(ss)}]')
        if not self.has_prompt(n):
            out.append('no session prompt in backlog-prompts.md')
        return out

    def has_prompt(self, n):
        return any(rec[3] or 'no own session' in rec[2].lower() for rec in self.prompts.get(n, []))

    def files_named(self, n):
        """Code and tool paths an item's text and prompts name (for overlap hints),
        less the ones most prompts name anyway (queue.py, editor.sh: the standard lines)."""
        if not hasattr(self, '_common'):
            count = {}
            for m in self.items:
                for f in self._files(m):
                    count[f] = count.get(f, 0) + 1
            self._common = {f for f, c in count.items() if c >= 8}
        return self._files(n) - self._common

    def _files(self, n):
        text = self.section_text(n)
        for rec in self.prompts.get(n, []):
            text += '\n' + '\n'.join(self.plines[rec[4]:rec[5]])
        names = set(re.findall(r'[\w/]*\w+\.(?:cs|py|sh|shader|hlsl|uss|uxml)\b', text))
        return {x.split('/')[-1] for x in names}


# ---------------------------------------------------------------- commands

def p(*a):
    print(*a)


def cmd_show(bl, args):
    n = args.n
    it = bl.items.get(n)
    if not it:
        sys.exit(f'item {n} is not in the index (1..{bl.maxn}); try: backlog.py find <words>')
    p(f'== {n}. {it.title}  [{it.area}]')
    p(f'status: {it.status}')
    p(f'model:  {it.model}')
    p(f'(index: docs/backlog.md:{it.index_line + 1})')
    if it.host:
        p(f'merged: built in {it.host}\'s session; {it.host} is {bl.items[it.host].status}')
    p()
    if it.sec:
        a, b = it.sec
        p(f'-- item text (docs/backlog.md:{a + 1}-{b})')
        for l in bl.lines[a:b]:
            p(l)
    else:
        p('-- no "### N." section for this item (lint error)')
    mine = [(line, label, c) for line, label, c in bl.clauses if n in refs(c, bl.maxn) or
            (n in refs(label, bl.maxn) and label)]
    if mine:
        p('-- in "Priorities, dependencies and merges"')
        for line, label, c in mine:
            p(f'  :{line} {label + ": " if label else ""}{c}')
    if bl.decls_of(n):
        p('-- declared in its prompts (Relations lines)')
        for d in bl.decls_of(n):
            p(f'  {n}{d.stage(n) or ""} prompts.md:{d.line + 1}: ' + bl.plines[d.line].strip().split(':', 1)[1].strip())
    nd = sorted({b for a, b, src in bl.needs if a == n})
    by = sorted({a for a, b, src in bl.needs if b == n})
    nv = sorted({(b if a == n else a) for a, b, _ in bl.never if n in (a, b)})
    sh = sorted({(b if a == n else a) for a, b, _ in bl.share if n in (a, b)})
    p('-- relations (Relations lines and the prose; check them)')
    p('  needs first: ' + (', '.join(f'{b} ({bl.items[b].state})' for b in nd) or 'none found'))
    p('  comes before: ' + (', '.join(f'{a} ({bl.items[a].state})' for a in by) or 'none found'))
    for a, b, stage, src in sorted(bl.stage_needs):
        if a == n:
            who = f'later part of {a}' if stage == 'later' else f'stage {a}{stage}'
            p(f'  {who} needs: {b} ({bl.items[b].state}) [{src}]')
    p('  never beside: ' + (', '.join(str(x) for x in nv) or 'none found'))
    p('  shares a run/round with: ' + (', '.join(str(x) for x in sh) or 'none found'))
    bk = bl.blockers(n) if not it.finished else []
    p('  blocked by: ' + ('; '.join(bk) if bk else 'nothing found'))
    for line, keys, cells in bl.smap_rows(n):
        p(f'-- session map (prompts.md:{line + 1}): ' + ' | '.join(cells))
    if not it.finished:
        p('-- at close (backlog skill, section 7): set the status, then `backlog.py lint` and tidy what '
          'your item left')
    if args.no_prompt:
        return
    for rec in bl.prompts.get(n, []):
        i, head, header, has_text, a, b = rec
        p(f'-- prompt: {head} (docs/backlog-prompts.md:{a + 1}-{b})')
        for l in bl.plines[a + 1:b]:
            p(l)
    if n not in bl.prompts:
        p('-- prompt: none in docs/backlog-prompts.md')


def cmd_find(bl, args):
    words = [w.lower() for w in args.words]

    def hit(s):
        s = s.lower()
        return all(w in s for w in words)
    found = 0
    for n, it in sorted(bl.items.items()):
        where = None
        if hit(it.title) or hit(it.sec_title):
            where = 'title'
        elif it.sec:
            a, b = it.sec
            for i in range(a, b):
                if hit(bl.lines[i]):
                    where = f':{i + 1} ' + bl.lines[i].strip()[:110]
                    break
        if where:
            found += 1
            p(f'{n:>3} [{it.state}] {it.title}  {"" if where == "title" else "-- " + where}')
    for i, row in bl.notlisted:
        if hit(row):
            found += 1
            p(f'already in the game (backlog.md:{i + 1}): {row.strip()[:160]}')
    if not found:
        p('nothing found; try fewer or other words (synonyms, the notes\' language)')


def cmd_next(bl, args):
    p(bl.maxn + 1)


def cmd_deps(bl, args):
    order = bl.order_of_work()
    rank = {n: i for i, n in enumerate(order)}
    live = [it for it in bl.items.values() if not it.finished]
    prog = [it for it in live if it.state in ('in progress', 'partly done')]
    due = maintenance_due()
    if due:
        p(due + '\n')
    marked = [it for it in live if '**priority**' in it.status.lower()]
    if marked:
        p('== Priority (the author\'s mark: hand these out before anything else)')
        for it in sorted(marked, key=lambda x: x.num):
            bk = bl.blockers(it.num)
            p(f'{it.num:>3} {it.title}  [{it.model}]' + (f' -- blocked: {"; ".join(bk)}' if bk else f' -- {it.status[:80]}'))
        p('')
    p('== In progress (finish these first: "start finishing, stop starting")')
    for it in sorted(prog, key=lambda x: x.num):
        p(f'{it.num:>3} {it.title} -- {it.status[:120]}')
    blocked, ready = [], []
    for it in live:
        if it in prog or it.state not in ('open', 'parked'):
            continue
        bk = bl.blockers(it.num)
        (blocked if bk else ready).append((it, bk))
    key = lambda x: (rank.get(x[0].num, 999), x[0].num)
    p('\n== Ready (open, nothing found in the way), in the order of work')
    for it, _ in sorted(ready, key=key):
        r = rank.get(it.num)
        p(f'{it.num:>3} {"#" + str(r + 1) if r is not None else "  -"} {it.title}  [{it.model}]')
    p('\n== Blocked or not ready')
    for it, bk in sorted(blocked, key=key):
        p(f'{it.num:>3} {it.title}: ' + '; '.join(bk))
    later = [(a, b, s) for a, b, s, _ in sorted(bl.stage_needs)
             if not bl.items[a].finished and not bl.items[b].finished]
    if later:
        p('\n== Later stages only (these do not block the item)')
        for a, b, s in sorted(set(later)):
            p(f'{a:>3}{" (later)" if s == "later" else s} needs {b} ({bl.items[b].state})')
    times = blame_times(BACKLOG)
    p(f'\n== Long idle: open, outside the order of work, row and text unedited for {args.idle_days}+ days '
      '(offer keep, park or drop on one card; never drop unasked)')
    if times is None:
        p('   (git blame unavailable for this file: a copy outside the repository?)')
    else:
        today = datetime.date.today()
        idle = []
        for it in live:
            if it.state != 'open' or it.num in rank or bl.blockers(it.num)[:1] == ['parked or later (the author)']:
                continue
            idx = [it.index_line] + (list(range(*it.sec)) if it.sec else [])
            newest = max((times[i] for i in idx if i < len(times) and times[i]), default=None)
            if newest is None:
                continue
            age = (today - datetime.date.fromtimestamp(newest)).days
            if age >= args.idle_days:
                idle.append((age, it))
        for age, it in sorted(idle, key=lambda x: -x[0]):
            p(f'{it.num:>3} {it.title}: {age} days')
        if not idle:
            p('   none')
    if args.verbose:
        p('\n== Every "needs" edge found (a needs b: source)')
        for a, b, src in sorted(bl.needs):
            p(f'  {a} needs {b}: {src}')


def declares_never(bl, a, sa, b, sb):
    """Does a's (stage sa's) Relations line say never beside b (stage sb)?"""
    return any(m == b and (ms is None or sb is None or ms == sb)
               for d in bl.decls_of(a, sa) for m, ms, _ in d.never)


def cmd_parallel(bl, args):
    nums, stages = [], {}
    for x in args.nums:
        m = re.match(r'(\d+)([a-d])?$', x)
        if not m or int(m.group(1)) not in bl.items:
            sys.exit(f'{x} is not an item (or a stage of one) in the index')
        n = int(m.group(1))
        nums.append(n)
        stages[n] = m.group(2)
    for n in nums:
        it = bl.items[n]
        rows = bl.smap_rows(n)
        ed = ', '.join(r[2][3] for r in rows if len(r[2]) > 3) or '?'
        hv = ', '.join(r[2][4] for r in rows if len(r[2]) > 4) or '?'
        bk = bl.blockers(n) if not it.finished else ['finished: ' + it.state]
        p(f'{n:>3} {it.title} [{it.state}] Editor: {ed}; heavy run: {hv}' + (f'; not ready: {"; ".join(bk)}' if bk else ''))
    p()
    dirty = subprocess.run(['git', '-C', str(ROOT), 'status', '--porcelain'], capture_output=True, text=True).stdout
    dirty_names = {Path(l[3:].strip().strip('"')).name for l in dirty.splitlines() if l.strip()}
    files = {n: bl.files_named(n) for n in nums}
    for n in nums:
        mine = files[n] & dirty_names
        if mine:
            p(f'uncommitted now in the tree (a peer\'s?), named by {n}: {", ".join(sorted(mine))}')
    for i, a in enumerate(nums):
        for b in nums[i + 1:]:
            lo, hi = min(a, b), max(a, b)
            nv = sorted({src for x, y, src in bl.never if (x, y) == (lo, hi)})
            sh = sorted({src for x, y, src in bl.share if (x, y) == (lo, hi)})
            dep = sorted({f'{x} needs {y}' for x, y, _ in bl.needs if {x, y} == {a, b}})
            sa, sb = stages[a], stages[b]
            if sa or sb:
                # a stage was named: only what that stage's own line says counts
                if not (declares_never(bl, a, sa, b, sb) or declares_never(bl, b, sb, a, sa)):
                    nv = [] if bl.decls_of(a) and bl.decls_of(b) else nv
                dep = sorted({f'{x}{stages[x] or ""} needs {y}' for x, sx, y, sy in ((a, sa, b, sb), (b, sb, a, sa))
                              for d in bl.decls_of(x, sx) for m, ms, _ in d.needs
                              if m == y and not bl.stage_done(y, ms) and (ms is None or sy is None or sy <= ms)})
            both = files[a] & files[b]
            ra = [r[2] for r in bl.smap_rows(a)]
            rb = [r[2] for r in bl.smap_rows(b)]
            ea = any(len(r) > 3 and r[3].lower().startswith('yes') for r in ra)
            eb = any(len(r) > 3 and r[3].lower().startswith('yes') for r in rb)
            ha = any(len(r) > 4 and HEAVY_RE.search(r[4]) for r in ra)
            hb = any(len(r) > 4 and HEAVY_RE.search(r[4]) for r in rb)
            verdict = 'CONFLICT' if nv or dep else ('CAUTION' if both or (ha and hb) else 'ok')
            p(f'{a} + {b}: {verdict}')
            for s in nv:
                p(f'   never beside: {s}')
            for d in dep:
                p(f'   order: {d} (run one after the other)')
            if both:
                p(f'   both name: {", ".join(sorted(both))}')
            if ea and eb:
                p('   both drive the Editor: the queue serialises their jobs (slower, not wrong)')
            if ha and hb:
                p('   two heavy runs: one at a time (the player lane sees to it)')
            for s in sh:
                p(f'   synergy: {s}')
            if nv and sh:
                p('   -> side by side they collide; done as one session or round they share the gate run')


def blame_times(path):
    """Author time (unix seconds) of each line of path by git blame; an uncommitted
    line reads as now. None when blame fails (a copy outside the repository)."""
    r = subprocess.run(['git', '-C', str(ROOT), 'blame', '--line-porcelain', '--', str(path)],
                       capture_output=True, text=True)
    if r.returncode:
        return None
    times, cur = [], None
    for l in r.stdout.splitlines():
        if l.startswith('author-time '):
            cur = int(l.split()[1])
        elif l.startswith('\t'):
            times.append(cur)
    return times


def git_missing(shas):
    if not shas:
        return set()
    inp = ''.join(f'{s}^{{commit}}\n' for s in shas)
    r = subprocess.run(['git', '-C', str(ROOT), 'cat-file', '--batch-check'], input=inp,
                       capture_output=True, text=True)
    bad = set()
    for line in r.stdout.splitlines():
        if line.endswith(' missing') or line.endswith(' ambiguous'):
            bad.add(line.split('^')[0])
    return bad


def cmd_lint(bl, args):
    errs, warns, infos = [], [], []
    E, W, I = errs.append, warns.append, infos.append
    items = bl.items
    # numbering and sections
    for n in bl.dupes:
        E(f'{n}: two index rows')
    for n in range(1, bl.maxn + 1):
        if n not in items:
            E(f'{n}: missing from the index (numbers are never reused or skipped)')
    for n, it in items.items():
        if not it.sec:
            E(f'{n}: index row but no "### {n}." section')
        if it.state == '?':
            E(f'{n}: status "{it.status[:40]}" starts with none of: {", ".join(STATUS_WORDS)}')
        if len(it.status) > STATUS_MAX:
            W(f'{n}: status cell {len(it.status)} chars: keep "{it.state} (<sha>, <date>)" + a few words, the rest into the item text')
        if it.host:
            h = items.get(it.host)
            if not h:
                E(f'{n}: merged into {it.host}, which is not in the index')
            elif n not in refs(bl.section_text(it.host) + ' ' + h.title + ' ' + h.status, bl.maxn):
                W(f'{n}: merged into {it.host}, but {it.host}\'s row and text never name {n}')
            elif h.state == 'dropped':
                E(f'{n}: merged into {it.host}, which is dropped')
    for n, line in bl.orphan_sections:
        E(f'{n}: section at backlog.md:{line + 1} but no index row')
    # SHAs
    shas = {}
    for n, it in items.items():
        for s in re.findall(r'\b(?=[0-9a-f]*\d)(?=[0-9a-f]*[a-f])[0-9a-f]{7,40}\b', it.status):
            shas.setdefault(s, n)
    for s in sorted(git_missing(list(shas))):
        E(f'{shas[s]}: commit {s} in the status is not in this repository (typo, or not fetched)')
    # in progress age
    today = datetime.date.today()
    for n, it in items.items():
        if it.state == 'in progress':
            ds = re.findall(r'\d{4}-\d{2}-\d{2}', it.status)
            if ds:
                d = max(datetime.date.fromisoformat(x) for x in ds)
                age = (today - d).days
                if age > STALE_DAYS:
                    I(f'{n}: in progress, newest date {d} ({age} days): still live? (ask the owner or the author)')
            else:
                I(f'{n}: in progress with no date in the status')
    # model drift between the four places
    for n, it in items.items():
        if it.finished:
            continue
        base = model_sets(it.model)
        if not base[0] and not base[1]:
            continue
        others = []
        for line, keys, cells in bl.smap_rows(n):
            # a row that holds n only as "(10)" in its Items cell is the host's
            if len(cells) > 2 and str(n) in re.findall(r'(\d+)[a-d]?', cells[0]):
                multi = '/' in cells[0] or len(keys) > 1
                others.append((f'session map prompts.md:{line + 1}', cells[2], multi))
        for rec in bl.prompts.get(n, []):
            if rec[3] and re.search(r'\b(Fable|Opus|Sonnet|Haiku)\b', rec[2]):
                if len([x for x in bl.pheads if n in x[0] and x[1][3]]) == 1 or rec[1].split('.')[0].strip().rstrip('abc') == str(n):
                    multi = len([x for x in bl.pheads if x[1] is rec][0][0]) > 1
                    others.append((f'prompt header prompts.md:{rec[0] + 2}', rec[2], multi))
        if it.sec:
            a, b = it.sec
            for i in range(a, b):
                l = bl.lines[i]
                mm = re.match(r'\s*\**Model\**:?\**\s*(.*)', l)
                if mm:
                    others.append((f'item Model line backlog.md:{i + 1}', re.sub(r'\([^()]*\)', ' ', mm.group(1)), False))
        # a staged item's parts may each name one stage: compare the union
        stage_models = set().union(*[model_sets(t)[0] for _, t, _ in others]) if others else set()
        stage_efforts = set().union(*[model_sets(t)[1] for _, t, _ in others]) if others else set()
        for where, text, multi in others:
            ms, es = model_sets(text)
            if ms and ms - base[0]:
                W(f'{n}: model {"/".join(sorted(ms - base[0]))} in {where} not in the index cell "{it.model}"')
            elif es and es - base[1] and not multi:
                W(f'{n}: effort {"/".join(sorted(es))} in {where} not in the index cell "{it.model}"')
        if others and (base[0] - stage_models or base[1] - stage_efforts):
            miss = sorted((base[0] - stage_models) | (base[1] - stage_efforts))
            I(f'{n}: index cell "{it.model}" names {"/".join(miss)}, which no prompt, map row or Model line repeats (a finished stage?)')
    # prompts
    for n, it in items.items():
        if it.finished or it.state == '?':
            continue
        if not bl.has_prompt(n):
            W(f'{n}: {it.state}, but no prompt in backlog-prompts.md (add one with the item)')
        if not bl.smap_rows(n) and bl.has_prompt(n) and not any('no own session' in r[2].lower() for r in bl.prompts.get(n, [])):
            I(f'{n}: has a prompt but no session-map row')
    for nums, rec in bl.pheads:
        known = [x for x in nums if x in items]
        if rec[3] and known and all(items[x].finished for x in known):
            size = sum(len(l) for l in bl.plines[rec[4]:rec[5]])
            W(f'{"+".join(map(str, dict.fromkeys(known)))}: finished, prompt still in full at prompts.md:{rec[0] + 1} '
              f'({size} chars): shrink to "Done (<sha>): no prompt." in a garden pass')
    # session map order
    last = 0
    for line, keys, cells in bl.smap:
        if keys and keys[0] < last:
            W(f'session map row {cells[0]} (prompts.md:{line + 1}) out of numeric order')
        last = max(last, keys[0] if keys else last)
    # finished items still named where only live work belongs
    for line, label, c in bl.clauses:
        lab = label.lower()
        if lab.startswith(('order of work', 'never in parallel')):
            stale = [x for x in refs(c, bl.maxn) if items.get(x) and items[x].finished]
            if stale:
                W(f'Priorities :{line} "{label}" still names finished {", ".join(map(str, stale))} '
                  f'({"; ".join(items[x].state for x in stale)})')
    # relations
    lint_docs(bl, E, W)
    lint_relations(bl, E, W)
    closed = closed_since_garden(bl)
    if closed and len(closed[0]) >= GARDEN_CLOSED:
        I(f'garden pass due: {len(closed[0])} items closed since "{closed[1]}" (backlog skill, section 7)')
    due = maintenance_due()
    if due:
        I(due)
    for a, b, src in sorted(bl.needs):
        if a in items and b in items and items[b].state == 'dropped' and not items[a].finished:
            E(f'{a}: needs {b}, which is dropped [{src}]')
    seen = set()
    for a, b, src in sorted(bl.needs):
        if (a, b) in seen or a not in items or b not in items:
            continue
        seen.add((a, b))
        ia, ib = items[a], items[b]
        if ia.finished or ib.finished:
            continue
        ta = refs(bl.section_text(a), bl.maxn)
        tb = refs(bl.section_text(b), bl.maxn)
        if b not in ta:
            I(f'one-sided: {a} needs {b} [{src}], but item {a}\'s text never names {b}')
        if a not in tb:
            I(f'one-sided: {a} needs {b} [{src}], but item {b}\'s text never names {a}')
    cyc = cycles(bl)
    for c in cyc:
        W('dependency cycle: ' + ' -> '.join(map(str, c)) + ' (a card for the author, or a misread)')
    for lst, tag in ((errs, 'ERROR'), (warns, 'WARN'), (infos, 'INFO')):
        if args.quiet and tag == 'INFO':
            continue
        for x in lst:
            p(f'{tag} {x}')
    p(f'-- {len(errs)} errors, {len(warns)} warnings, {len(infos)} notes '
      f'({len(items)} items, {sum(1 for i in items.values() if not i.finished)} live)')
    return 1 if errs else 0


def fenced(bl, rec):
    """The text inside a prompt section's fences, inline code blanked (a prompt may quote a defect)."""
    out, inside = [], False
    for l in bl.plines[rec[4]:rec[5]]:
        if l.startswith('```'):
            inside = not inside
        elif inside:
            out.append(re.sub(r'`[^`]*`', ' ', l))
    return out


HYGIENE = (('Read CLAUDE.md', r'\bRead CLAUDE\.md', 'loaded already'),
           ('backlog.md (whole', r'backlog\.md \(whole', 'use backlog.py'),
           ("a literal \\'", r"\\'", 'write a plain apostrophe'),
           ('"the PM"', r'\bthe PM\b', 'no PM session since 2026-12-20'),
           ('"START and DONE"', r'\bSTART and DONE\b', 'no START messages since 2026-12-20'))


def lint_docs(bl, E, W):
    items = bl.items
    # prompt hygiene, live prompts only
    for nums, rec in bl.pheads:
        known = [x for x in nums if x in items]
        if not rec[3] or not known or all(items[x].finished for x in known):
            continue
        body = fenced(bl, rec)
        where = f'prompts.md:{rec[0] + 1}'
        for name, rx, why in HYGIENE:
            if any(re.search(rx, l) for l in body):
                W(f'{known[0]}: prompt at {where} holds {name} ({why})')
        if any(l.startswith('First:') for l in body) and any(l.startswith('First step:') for l in body):
            W(f'{known[0]}: prompt at {where} has both "First:" and "First step:"')
        if any(l.startswith(('Backlog item', 'First step:')) for l in body) and not any('touches:' in l for l in fenced_raw(bl, rec)):
            W(f'{known[0]}: prompt at {where} asks for no "touches:" line')
    # session map
    for line, keys, cells in bl.smap:
        if keys and all(k in items and items[k].finished for k in keys):
            W(f'session map row {cells[0]} (prompts.md:{line + 1}) lists only finished or dropped items')
        if len(cells) > 4 and re.fullmatch(r'[\d ,/]+[a-d]?', cells[4]):
            W(f'session map row {cells[0]} (prompts.md:{line + 1}): Heavy run "{cells[4]}" is not a run')
    # Fable is not used (the author, 2026-12-22): in none of a live item's four model places
    fable = [(f'{n}: index model cell', it.model) for n, it in items.items() if not it.finished]
    for n, it in items.items():
        if it.sec and not it.finished:
            fable += [(f'{n}: Model line backlog.md:{i + 1}', bl.lines[i]) for i in range(*it.sec)
                      if re.match(r'\s*\**Model\**:', bl.lines[i])]
    fable += [(f'session map row {c[0]}', c[2]) for _, _, c in bl.smap if len(c) > 2]
    fable += [(f'prompt header prompts.md:{rec[0] + 2}', rec[2]) for _, rec in bl.pheads]
    for where, text in dict.fromkeys(fable):
        if re.search(r'\bFable\b', text):
            W(f'{where} names Fable, which is not used')
    # the item text says done, the index does not
    for n, it in items.items():
        if it.sec and it.state in ('open', 'in progress') \
                and any(re.match(r'\*\*Done\b', bl.lines[i]) for i in range(*it.sec)):
            W(f'{n}: text has a "**Done" paragraph but the status is {it.state}')
    # parked by the author's word, not by the index cell
    for n in sorted(bl.parked):
        it = items.get(n)
        if it and not it.finished and 'parked' not in it.status.lower():
            W(f'{n}: "Priorities" says parked, the status cell does not')


def lint_relations(bl, E, W):
    """Relations lines against each other and against the item side."""
    items = bl.items

    def live(n):
        return n in items and not items[n].finished

    for i, msg in bl.decl_errors:
        E(f'prompts.md:{i + 1}: Relations line: {msg}')
    declared = {d.rec[0] for d in bl.decls}
    for nums, rec in bl.pheads:
        if rec[3] and rec[0] not in declared and any(live(x) for x in nums):
            W(f'{nums[0]}: prompt at prompts.md:{rec[0] + 1} has no "Relations:" line')
    needs, never = set(), set()
    for d in bl.decls:
        where = f'prompts.md:{d.line + 1}'
        subjects = [n for n in d.nums if live(n)]
        for field, entries in (('needs', d.needs), ('needs later', d.later),
                               ('never beside', d.never), ('before', d.before)):
            for m, ms, note in entries:
                if m not in items:
                    E(f'{where}: "{field} {m}": no such item')
                    continue
                if not live(m):
                    if not (field.startswith('needs') and 'done' in note):
                        W(f'{d.nums[0]}: {where} still names finished {m} in "{field}": drop it'
                          + (' or mark it "(done)"' if field.startswith('needs') else ''))
                    continue
                if ms and not bl.stage_done(m, ms) and not any(x.stage(m) == ms for x in bl.decls_of(m)):
                    W(f'{where}: "{field} {m}{ms}": item {m} has no prompt or Relations line for stage {ms}')
                if field.startswith('needs'):
                    needs |= {(n, m) for n in subjects if n != m}
                    # mirror: what needs m is listed in m's "before", at the same stage
                    theirs = bl.decls_of(m, ms)
                    for n in subjects:
                        if n == m or not theirs or bl.stage_done(m, ms):
                            continue
                        if not any(e[0] == n and e[1] == d.stage(n) for x in theirs for e in x.before):
                            W(f'{n}{d.stage(n) or ""}: {where} needs {m}{ms or ""}, but {m}\'s Relations '
                              f'line (prompts.md:{theirs[-1].line + 1}) has no "before {n}{d.stage(n) or ""}"')
                if field == 'never beside':
                    never |= {(n, m, d) for n in subjects if n != m}
                if field == 'before':
                    theirs = bl.decls_of(m, ms)
                    if theirs and not any(e[0] in d.nums for x in theirs if ms is None or x.stage(m) == ms
                                          for e in x.needs + x.later):
                        W(f'{d.nums[0]}: {where} says before {m}{ms or ""}, but {m}\'s Relations line for '
                          f'it (prompts.md:{theirs[0].line + 1}) does not need {d.nums[0]}')
    covered = {n for d in bl.decls for n in d.nums if live(n)}

    def lines(n):
        return ', '.join(f'prompts.md:{d.line + 1}' for d in bl.decls_of(n))

    # item side -> prompt
    for a, b in sorted(bl.item_needs):
        if a in covered and live(b) and not bl.together(a, b) and (a, b) not in needs:
            W(f'{a}: item says it needs {b}, but no Relations line of its prompts does ({lines(a)})')
    said = {(n, m) for n, m, _ in never}
    for a, b in sorted(bl.item_never):
        for x, y in ((a, b), (b, a)):
            if x in covered and live(y) and not bl.together(x, y) and (x, y) not in said:
                W(f'{x}: item says never beside {y}, but no Relations line of its prompts does ({lines(x)})')
    # prompt -> item side; a shared prompt's line is backed by any of its items
    for d in bl.decls:
        subjects = [n for n in d.nums if live(n)]
        if not subjects:
            continue
        where = f'prompts.md:{d.line + 1}'
        for m in sorted({m for m, _, _ in d.needs + d.later if live(m) and m not in d.nums}):
            if not any((n, m) in bl.item_needs for n in subjects):
                W(f'{subjects[0]}: {where} says needs {m}, but neither item text nor Priorities does')
        for m in sorted({m for m, _, _ in d.never if live(m) and m not in d.nums}):
            if not any((min(n, m), max(n, m)) in bl.item_never for n in subjects):
                W(f'{subjects[0]}: {where} says never beside {m}, but neither item text nor Priorities does')


def closed_since_garden(bl):
    """(items finished since the last "Backlog garden" commit, that commit's line), or None."""
    r = subprocess.run(['git', '-C', str(ROOT), 'log', '-1', '--format=%h %cs %s', '--grep=^Backlog garden'],
                       capture_output=True, text=True)
    if r.returncode or not r.stdout.strip():
        return None
    line = r.stdout.strip()
    old = subprocess.run(['git', '-C', str(ROOT), 'show', f'{line.split()[0]}:docs/backlog.md'],
                         capture_output=True, text=True)
    if old.returncode:
        return None
    then = {}
    for l in old.stdout.splitlines():
        m = re.match(r'\|\s*(\d+)\s*\|', l)
        if m:
            cells = [c.strip() for c in l.strip().strip('|').split('|')]
            if len(cells) >= 5:
                then[int(m.group(1))] = ' | '.join(cells[3:-1]).lower()
    done = ('done', 'dropped', 'merged into')
    return [n for n, it in bl.items.items() if it.finished and not then.get(n, '').startswith(done)], line


def maintenance_due():
    """A line when item 114's weekly run is due (its commits start "Weekly maintenance:"), else None."""
    r = subprocess.run(['git', '-C', str(ROOT), 'log', '-1', '--format=%ct %cs', '--grep=^Weekly maintenance:'],
                       capture_output=True, text=True)
    if r.returncode:
        return None
    if not r.stdout.strip():
        return 'maintenance due: item 114 has never run'
    stamp, day = r.stdout.split()
    days = int((time.time() - int(stamp)) // 86400)
    return f'maintenance due: item 114 last ran {day}, {days} days ago' if days >= MAINTENANCE_DAYS else None


def fenced_raw(bl, rec):
    return bl.plines[rec[4]:rec[5]]


def cycles(bl):
    g = {}
    for a, b, _ in bl.needs:
        if a in bl.items and b in bl.items and not bl.items[a].finished and not bl.items[b].finished:
            g.setdefault(a, set()).add(b)
    out, seen = [], set()

    def walk(n, path):
        for m in sorted(g.get(n, ())):
            if m in path:
                c = path[path.index(m):] + [m]
                key = frozenset(c)
                if key not in seen:
                    seen.add(key)
                    out.append(c)
            elif len(path) < 30:
                walk(m, path + [m])
    for n in sorted(g):
        walk(n, [n])
    return out


def main():
    global BACKLOG, PROMPTS
    ap = argparse.ArgumentParser(description=__doc__.split('\n')[0],
                                 formatter_class=argparse.RawDescriptionHelpFormatter, epilog=__doc__)
    # copies to try a change on before it goes into the shared files
    ap.add_argument('--backlog', default=str(BACKLOG), help='backlog.md to read (default: docs/)')
    ap.add_argument('--prompts', default=str(PROMPTS), help='backlog-prompts.md to read (default: docs/)')
    sub = ap.add_subparsers(dest='cmd', required=True)
    s = sub.add_parser('show'); s.add_argument('n', type=int); s.add_argument('--no-prompt', action='store_true')
    s = sub.add_parser('find'); s.add_argument('words', nargs='+')
    sub.add_parser('next')
    s = sub.add_parser('deps'); s.add_argument('-v', '--verbose', action='store_true')
    s.add_argument('--idle-days', type=int, default=IDLE_DAYS)
    s = sub.add_parser('parallel'); s.add_argument('nums', nargs='+', metavar='N[stage]')
    s = sub.add_parser('lint'); s.add_argument('-q', '--quiet', action='store_true', help='leave out notes')
    args = ap.parse_args()
    BACKLOG, PROMPTS = Path(args.backlog), Path(args.prompts)
    bl = Backlog()
    rc = {'show': cmd_show, 'find': cmd_find, 'next': cmd_next, 'deps': cmd_deps,
          'parallel': cmd_parallel, 'lint': cmd_lint}[args.cmd](bl, args)
    sys.exit(rc or 0)


if __name__ == '__main__':
    main()
