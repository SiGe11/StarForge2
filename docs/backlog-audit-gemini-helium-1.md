# Backlog Audit 1 (Gemini Helium, 2026-12-21)

> Read-only audit of [backlog.md](backlog.md), [backlog-prompts.md](backlog-prompts.md),
> `Tools/backlog.py`, and current repo state (git HEAD `2ff0d54`, plus uncommitted edits from
> session 80). **Created by: Gemini Helium.** Linked from backlog item **82** (`**priority**`).

## Summary

- `python3 Tools/backlog.py lint` reports **0 errors, 6 warnings, 0 notes** (81 items, 50 live).
- A deeper cross-check found **high-impact drift, contradictions, false blockers, stale
  orchestration wording, repeated prompt defects (54–56 prompts), and linter blind spots** that
  `backlog.py lint` does not currently catch.
- **Note on uncommitted work:** `docs/backlog.md` and `docs/backlog-prompts.md` currently carry
  uncommitted edits from session 80 (updating 80's section text and adding 81). Fix those only
  after coordinating with session 80 / committing its hunks.

---

## High-severity findings

### 1. Item 80 contradicts itself across index, text, and `SESSION_TABLE.md`
- **Index** ([backlog.md](backlog.md#L129)): `in progress (80 AI invariants check session, 2026-12-20)`
- **Item text** ([backlog.md](backlog.md#L1245-L1252)): begins with `**Done 2026-12-20:** a Roslyn analyzer ...`
- **`Art/Source/staged/SESSION_TABLE.md`**: still lists item 80 under `RUNNING`.
- **Effect:** item 81 appears blocked by 80 in `backlog.py deps`, even though 80's text describes
  it as finished (work is still uncommitted in the tree).
- **Fix:** once 80 commits, set 80's index row to `done (<sha>, 2026-12-20)` and move its line in
  `SESSION_TABLE.md` to `DONE` (unblocking 81).

### 2. Contradictions and stale entries in `Priorities, dependencies and merges`
In [backlog.md](backlog.md#L1373-L1416):
- **46 merge contradiction:** line 1390 says `46 into 45` (and [backlog-prompts.md](backlog-prompts.md#L10)
  plus session map row `45` still bundle `45+46`), while line 1391 says `the garden card of 2026-12-19 ... kept 11 and 46 separate`.
  The author's 2026-12-19 decision wins, so line 1390 and the `45+46` prompt wording are stale.
- **Parked status missing from index cells:** line 1391 says `33, 34 and 37 are parked` (confirmed at
  lines 1405–1407), but the index rows say:
  - 33 ([backlog.md](backlog.md#L82)): `partly done: first audit 122d0b5 (2026-12-09); second audit after 32`
  - 34 ([backlog.md](backlog.md#L83)): `open`
  - 37 ([backlog.md](backlog.md#L86)): `open (experiment)`
- **Finished/merged items still in active lists:**
  - `Priority` / `Unity 6.7` (lines 1373–1374): still lead with finished `68`, `69`, `72`.
  - `Order of work` (line 1377): still names finished `28, 29` (`backlog.py lint` WARN).
  - `Dependencies` (line 1379): still lists resolved/merged edges `28 before 29`, `31 phase 1 before 30`, `8 before 13`, `41 before 39, 42`.
  - `Never in parallel` (line 1385): still lists `14c` in the `FXDirector` set even though line 1391 and item 14 ([backlog.md](backlog.md#L470)) cut 14 to part `(b)` (sight through `Sees`, not `FXDirector`).
  - `Merges and drops` (line 1389): still says `29 and 30 fold into campaign phase 2` even though 29 is done (through 79) and 30 is merged into 31.
  - Line 1414 (`Added after the audit`): still says `51 and 52 each need the author's card before a build`, though both are `done`.
  - Line 1371 cites untracked `Art/Source/staged/backlog_audit_2026-12-09.md`.
- **Fix:** garden pass updates resolved/stale clauses (mechanical where already decided; any
  re-ordering or dropping goes to an author card). Reconcile `45` and `46` prompt/map entries with
  the 2026-12-19 card.

### 3. False blocker on item 31 in `backlog.py deps` (plus stale index note)
- `python3 Tools/backlog.py deps` reports item **31** (`Campaign (27 levels)`) as **Blocked** by
  `needs 9 (open) [prompts.md:464]; needs 32 (open) [prompts.md:464]`.
- Line 464 of [backlog-prompts.md](backlog-prompts.md#L464) is **only stage `31c`** (later acts:
  `Act II needs 9, Act III needs 32`). Stages `31a` (phase 1 foundations) and `31b` (vertical slice)
  are not blocked by 9 or 32.
- [backlog.md](backlog.md#L80) also still says `build not started, after 79`, even though 79 is
  done (`c7d57ac`). And `31`'s status cell is **182 chars** (over the 150-char limit; `backlog.py lint` WARN).
- **Fix:** shorten 31's index row and mark 79 `(done)`. Teach `backlog.py` (or adjust `31c`'s
  header phrasing) so stage-specific needs on `31c` do not falsely block `31a`/`31b`.

### 4. Item 43b prompt directly instructs reading `docs/backlog.md` whole
- [backlog-prompts.md](backlog-prompts.md#L819):
  `Read CLAUDE.md, docs/backlog.md (whole: this part adds items)`
- This directly violates the `backlog` skill's core rule ("Never read either whole: run
  `python3 Tools/backlog.py`") and wastes tens of thousands of tokens per run.
- **Fix:** replace with targeted `Tools/backlog.py find` / `show` / `next` instructions.

---

## Medium-severity findings

### 5. Finished items still have full prompts and stale `Session map` rows
`backlog-prompts.md` still carries full prompts for **4 finished items** (`backlog.py lint` WARN):
- `54` ([backlog-prompts.md](backlog-prompts.md#L254), 1,840 chars) — done `39e6a76`
- `28` ([backlog-prompts.md](backlog-prompts.md#L419), 2,123 chars) — done `c7d57ac` (through 79)
- `77` ([backlog-prompts.md](backlog-prompts.md#L778), 2,080 chars) — done `3d12a7f`
- `79` ([backlog-prompts.md](backlog-prompts.md#L873), 1,654 chars) — done `c7d57ac`

The `Session map` table ([backlog-prompts.md](backlog-prompts.md#L27-L79)) still lists **5 finished/dropped items**:
- `28` (line 47, done)
- `49` (line 62, dropped)
- `54` (line 64, done)
- `77` (line 76, done)
- `79` (line 77, done)

And row `81` ([backlog-prompts.md](backlog-prompts.md#L79)) puts dependency **`80`** in the **`Heavy run`** column (`| 81 | Commander ore as last seen | Opus 5.5 · xhigh, reviewer xhigh | yes (queue) | 80 |`), and uses a slightly different model string than the index (`Opus 5.5 · xhigh · reviewer xhigh · no`).

### 6. Systemic prompt defects across 54–56 prompts in `backlog-prompts.md`
Automated scan of every fenced prompt block in [backlog-prompts.md](backlog-prompts.md):
- **56 of 56 existing prompts** say `Read CLAUDE.md` (violating `.claude/skills/backlog/SKILL.md`
  section 3: `CLAUDE.md` is already loaded). Only the uncommitted item `81` follows the new shape.
- **54 prompts** (all except 79, 80, 81) have a **duplicate start instruction** on consecutive lines:
  `First: check Art/Source/staged/SESSION_TABLE.md ...` immediately followed by `First step: set N's index status to in progress ...`
- **54 prompts** contain a **literal backslash-escaped apostrophe** `\'` (`End by setting the item\'s index row...`).
- **56 prompts** omit the `touches: <files/areas>` requirement added in `5029b77` (only uncommitted `81` has it).
- **Stale `PM` / `START and DONE` references** remain after orchestrator retirement on 2026-12-20:
  - Prompt bodies: items `24` (line 379: `START and DONE` + `the PM`), `42` (line 796), `43a` (line 812), `43b` (line 819), `44` (line 834).
  - Headers/guidance: [backlog.md](backlog.md#L39-L40), [backlog-prompts.md](backlog-prompts.md#L4), [backlog-prompts.md](backlog-prompts.md#L16), [backlog-prompts.md](backlog-prompts.md#L20).
- **Note:** item `31b` prompt ([backlog-prompts.md](backlog-prompts.md#L451-L462)) still says `with the walk (29)` and `After 31a and 28` and `set 29 to in progress` / `sets 29 to done` — even though `28` and `29` are done through `79`!

### 7. Model-policy drift (`Fable` and column format)
- Item **51** (`done`) still says **`Fable or Opus max`** in both its index cell ([backlog.md](backlog.md#L100)) and its `Model:` line without `(was Fable)`, violating the 2026-12-19 policy (`grep -n "was Fable"` rule in the `backlog` skill).
- Three live index rows omit the standard trailing `no` / `**yes**` ultracode marker shape (`backlog.md` lines 61, 66, 91):
  - `12`: `Opus 5.5 · high · reviewer xhigh`
  - `17`: `Opus 5.5 · high · reviewer xhigh`
  - `42`: `Opus 5.5 · ultracode · **yes** (delta only)` (minor)
- Item `81` (uncommitted) differs slightly across index (`Opus 5.5 · xhigh · reviewer xhigh · no`), session map (`Opus 5.5 · xhigh, reviewer xhigh`), and prompt header (`Opus 5.5 · xhigh (reviewer xhigh)`).

### 8. Missing/stale repo paths and stale item body text
- [backlog.md](backlog.md#L572) (item 28, done): references `.claude/worktrees/player-unit-switching-tps-fps-322d51`, which no longer exists.
- [backlog.md](backlog.md#L1230) (item 77, done): references `Assets/csc.rsp`, which was deleted by 77 itself — the item text still reads as an open todo list instead of a short `Done (<sha>, <date>):` summary.
- Item **48** title differs slightly between index (`Rework tooltips and a learn-to-play system`) and section heading (`Rework the tooltips and add a learn-to-play system`).

---

## Low-severity / tooling findings

### 9. `Tools/backlog.py lint` blind spots
`Tools/backlog.py lint` currently misses several checks that caught real bugs above:
1. Finished/dropped items remaining in `Session map` (`28, 49, 54, 77, 79`).
2. `Fable` mentioned in index/model lines/prompts without `(was Fable)` (`51`).
3. Prompt hygiene inside fenced blocks (`Read CLAUDE.md`, `backlog.md (whole`, duplicate `First:`/`First step:`, literal `\'`, stale `the PM` / `START and DONE`).
4. Contradiction between `**Done ...:**` in an item's section text and `in progress`/`open` in its index row (`80`).
5. Invalid `Heavy run` column values in `Session map` (e.g., item number `80` in row `81`).
6. Stage-scoped dependencies in `backlog-prompts.md` (like `31c` needing `9` and `32`) bleeding onto the parent item (`31`).
7. Missing `parked` word in index status cells for items marked parked in `Priorities` (`33, 34, 37`).

### 10. Minor metadata & completeness gaps
- **24 open items** lack an explicit check/target keyword in their `backlog.md` section text (their prompts carry the checks instead): `3, 4, 5, 6, 7, 8, 9, 11, 12, 14, 15, 17, 21, 22, 23, 25, 26, 31, 34, 35, 42, 43, 46, 48, 59`.
- **11 open items** lack a `From ...` source line in their `backlog.md` section text: `53, 55, 56, 59, 61, 62, 63, 64, 65, 71, 80`.
- **5 numbers** have no `### N.` heading in `backlog-prompts.md`: `50, 57, 58, 74, 75` (all finished or merged; acceptable, though inconsistent with other done/merged stubs such as `1, 16, 18, 19, 20, 47, 49`).
- **6 live items** do not appear as their own `Session` key in `Session map` (bundled inside host rows instead: `10` in `9c / 10`, `11` in `31a`, `12`/`22` in `7`, `26` in `25`, `46` in `45`) — `46` should be revisited because the 2026-12-19 card kept `46` separate.

### 11. External sanity checks that passed
- All markdown links across `docs/backlog.md` and `docs/backlog-prompts.md` resolve.
- All commit SHAs referenced in item texts and prompts (not just index status cells) exist in git.
- All 81 numbers `1..81` exist in the index with no duplicates or gaps.
- No dependency cycles exist in `Tools/backlog.py lint`.
