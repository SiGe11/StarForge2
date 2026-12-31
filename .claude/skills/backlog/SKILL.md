---
name: backlog
description: Read, add to and maintain Quenchstone's feature backlog (docs/backlog.md, docs/backlog-prompts.md) with Tools/backlog.py instead of reading 350 KB - show one item with its card answers, relations and prompt; check whether an idea is already listed or already in the game; add a new item the right way; write or refresh an item's session prompt; choose its model and effort; check dependencies and blockers; find what may run side by side and what can share a gate run; garden the list (shrink done items and bloated rows, fix drift between the index, item text, session map and prompts, ask the author about dropping or merging). Use whenever a task reads or edits either backlog file or asks "is X on the backlog", "add this idea", "write the prompt for N", "which model for N", "what blocks N", "what can run beside N", "what next", or asks to clean up, prune or audit the backlog. Handing items to live sessions, START/DONE reports and the session cap belong to the pm-session skill.
---

# Backlog: read, add, prompt, garden

`docs/backlog.md` (~189 KB) and `docs/backlog-prompts.md` (~164 KB) are far past a plain Read and cost ~90k tokens together. **Never read either whole: run `python3 Tools/backlog.py`** (read-only, stdlib):

| Command | Gives |
|---|---|
| `show N [--no-prompt]` | index row, item text, its clauses in "Priorities, dependencies and merges", relations, blockers, session-map row, prompt(s) |
| `find WORDS...` | items, and "Not listed: already in the game" rows, holding every word |
| `next` | the next free number |
| `deps [-v] [--idle-days N]` | in progress (finish first), ready in the order of work, blocked and by what, long idle (open, outside the order of work, unedited for 30 days by git blame) |
| `parallel N M ...` | per pair: CONFLICT / CAUTION / ok, with the reason, and shared runs; a stage too (`9a 31b`) |
| `lint [-q]` | drift a garden pass fixes, a prompt and its item disagreeing on a dependency included (ERROR, WARN, INFO); exit 1 on errors only, so read the WARN lines |

It reads dependencies from the prompts' `Relations:` lines (section 5) and, on the item side, from the prose by keyword, so its findings are places to look, not verdicts: check one against the text before you act on it. Read a range of a file only for what the tool does not print.

**Where each fact lives (once):** status: the index only. Model · effort: the index column (the item's `Model:` line, the session-map row and the prompt header repeat it and must agree). Dependencies and never-in-parallel: the item side ("Priorities, dependencies and merges", the item texts) and each prompt's `Relations:` line, which `lint` holds together. Merges and the author's card answers: "Priorities" plus one line in **each** item concerned. Prompts: `backlog-prompts.md`, one per session (a merged item shares its host's; a staged item has one per stage). Who runs what now: `Art/Source/staged/SESSION_TABLE.md` and the pm-session skill.

Both files are shared: peers change status rows while you work. Edit with exact-match Edit right after reading the lines, never by rewriting the file from an old read; commit only your hunks (section 8).

## 1. Reading an item ("implement N", "what is N")
`show N`, then the area notes it names. Its card answers are decisions: build to them, never ask them again ("do not ask again" lines included). Partial delivery: say which part in the item's text and keep `in progress`.

## 2. Adding an item
1. **Search first:** `find` with the idea's words, synonyms, and the author's own words (he writes Hungarian and English). Already an item: add the note to it (`From notes (<date>): "..."`) rather than a new number. Already in the game: a row in "Not listed: already in the game", no item.
2. **Look first, before writing a prompt** (the author, 2026-12-22: research first): the game (`find`, "Not listed", Grep and the area notes, `scout` for a wide question), the backlog (items it overlaps, what a done one left open) and outside sources (how other games do it, an asset's licence, a vendor's page; skipped only for a known fix). Record it in the item as `Looked (<date>): ...`: what exists, what is missing, what stays unclear, each outside finding with its link and `used` or `not used`.
3. **Number:** `next`. Numbers are permanent: never reuse or renumber; one dropped stays `dropped (<reason>)` with its text.
4. **Index row:** `| N | Feature | Area | open | Model · effort · ultracode |` (section 4). **When he says "prio" or "priority" ("add a prio backlog item"), always mark it:** status `open (**priority**, <date>)`, that exact spelling (the tool reads it), which puts it first in every hand-out (pm-session, section 1); then check `deps` lists it under Priority. Only on his word.
5. **Section** under the `##` area heading it belongs to: `### N. Title`; `From notes:` with the author's words quoted and dated; what it is, in the game's terms; what is decided (by whom, when) and what is still open; the area notes to read; the check that will prove it, with a target; `Model: ... (why)`.
6. **Relations on both items**, in the words the tool reads: `needs N` / `after N`, `comes before N` / `prerequisite for N`, `never beside N` (and why: the shared file), `may share one ... with N`, `merged into N`. Add one `N added <date> (<who>): ...` line under "Priorities, dependencies and merges", and the item to its files' groups under "Never in parallel".
7. **Prompt:** an entry in `backlog-prompts.md` (section 3, with its `Relations:` line; add the new number to the lines of the prompts it names) and its session-map row (numeric order), in the same change. An item still unclear after the look gets a prompt whose first step is that look, ending in a card, not code.
8. `lint`, then commit (section 8): `Backlog N: <title> (added)`.

**Ready to hand out** only when: the look is recorded; scope says what is in and out; every design question is answered by card or the item is staged as "design first"; the check and its target are named; the needs are done; the model is set; the prompt is current. `deps` lists the rest as blocked, with why.

## 3. The session prompt
The shape in `backlog-prompts.md` is the canonical one (pm-session uses it). Above the block, two paragraphs: model · effort (reviewer effort) with any note that is not a dependency, then the `Relations:` line (section 5). Inside the ```text block, in this order:
1. `Backlog item N in /Users/sige/starforge: <outcome in one line>. Read item N with python3 Tools/backlog.py show N (index row, card answers, dependencies).` (CLAUDE.md is loaded already and area notes come by the hook: never tell a session to read them.)
2. Before starting: `Check Art/Source/staged/SESSION_TABLE.md and the backlog's "Never in parallel" list (python3 Tools/backlog.py parallel <running> N), add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.` (No orchestrator since 2026-12-20: no START/GO messages.)
3. First step: `set N's index status to in progress (<this session's title>, <date>)`; then **the `Research first (CLAUDE.md): ...` line, copied word for word from any live prompt** (the author's card, 2026-12-23), left out only for a known fix or an item that is research itself; then the first card when the item opens on a question.
4. Scope: the outcome, what the author decided (dated, so it is not asked again), what is out of scope, the traps the item names. Describe the result, not the steps.
5. `Checks:` the named trials or measurements with their targets, the evaluation and its gate rule (frame cost: `Tools/quiet_cost.py` with its limit; a Full runs at any time; only the monthly full-screen run needs him away), the reviewer and its effort.
6. Rules that apply, by name: licences (anything from outside), lore (player-facing text, names), AI invariants (AI, World), the skills it needs (`blender-scripting`, `measure-performance`, `sound-judge`, `lore`, `verify-change`, `editor-queue`); "nothing can be heard or watched: measure" for audio and look; Editor only through queue.py; cards for the author's word.
7. Commit: `checkpoint` skill, `docs/backlog.md` with only its hunks, then a follow-up commit setting N to `done (<work sha>, <date>)`; no push; tidy as section 7, "At close". A merged item stays `merged into H`; a staged item is done only with its last stage.
8. `End with "DONE N: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED N: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.`

Good prompts are short, about 150 words (the item holds the detail; a rule CLAUDE.md or a skill already holds is named, never restated: every prompt word is re-read on every call of the session), name the completion condition and the stops wanted (a card for his word, BLOCKED for a missing prerequisite), and never widen the item with "maybe also" (non multa, sed multum). 

**A `Goal:` line** (the author, 2026-12-22), under `Relations:`, for the author to paste as a session's whole first message. `/goal <condition>` ([docs](https://code.claude.com/docs/en/goal)) starts the work, and after every turn a small model judges the condition from the conversation alone (it runs nothing and reads no file), sending the session on until it holds.
- **Only for an item with a measured end it can reach on its own**: exit codes, counts, levels against a number. Not for a design, a look, an item that opens on a card, a run that waits for the monthly full-screen run, or a noisy result as the end (evaluations, fps: the loop would rerun until lucky, against `verify-change`'s repeats rule; such a check is "run once and reported").
- **The condition**: `Backlog item N is finished by its prompt (show N)`, the proof as output shown in the conversation, what must not change or be loosened, then the ways out: BLOCKED N printed, or a turn limit (there is none built in). One line, under 4,000 characters, no backticks. It does not replace the prompt or `Checks:`.

**Refresh before every hand-out:** the index row, new card answers, what runs now, `git status` in the item's files.

## 4. Model and effort
First question when a session did badly: did it not know enough (a stronger model) or not try hard enough (more effort)? The author's mapping (his card, 2026-12-22, for Sonnet and Opus 5.6; a done or dropped item keeps the model written when it was live):

| Work | Model · effort |
|---|---|
| Mechanical, fully specified work that changes no game code: bookkeeping, gardening, asset and level passes with a numeric check, read-only harvests and re-checks | Sonnet 5.6 · medium |
| Scoped single-area code with a named check; look, View, UI, audio code, tools, docs needing judgement; legal research | Opus 5.6 · medium |
| World rules, AI, Perception, NavMesh, balance, cross-file gameplay, campaign levels, Full-eval gates; audits and syntheses | Opus 5.6 · high, reviewer by CLAUDE.md's rule |
| A design stage that ends in a card, not code; a build that reworks a system-wide assumption (32b's builds 1, 3 and 4) | Opus 5.6 · xhigh |
| 32's and 34's design (his card) | Opus 5.6 · max |

- **Why (the chart data in Anthropic's 5.6 announcement, read 2026-12-22; not measured here).** FrontierCode 2.0 score at cost per rollout, then the Artificial Analysis index at cost per task:

  | Effort | Opus 5.6 coding | Opus index | Sonnet 5.6 coding | Sonnet index |
  |---|---|---|---|---|
  | low | 56.2 at $1.28 | 59 at $1.69 | 42.1 at $0.48 | 46 at $0.63 |
  | medium | 56.0 at $1.35 | 59 at $1.91 | 46.6 at $0.59 | 49 at $0.85 |
  | high | 55.7 at $1.82 | 61 at $2.55 | 49.5 at $0.96 | 54 at $1.61 |
  | xhigh | 57.6 at $3.12 | 62 at $3.95 | 52.1 at $1.61 | 57 at $3.11 |
  | max | 56.0 at $12.68 | 65 at $12.40 | 52.0 at $3.79 | 59 at $8.16 |

  - **Sonnet above medium never pays:** Opus medium scores more than Sonnet xhigh for less, and 5-6.5 points more than Sonnet high for 19-40% more.
  - **Sonnet medium pays only where it seldom fails:** at 44% of Opus medium's price, redoing its failures on Opus costs the same as Opus from the start ($1.31 against $1.35), before a reviewer run or the author's time. On 5.5, 3 of 6 reviews of Sonnet medium work here had a high-severity finding (Opus high 2 of 11, xhigh 6 of 26; few, and not equal tasks).
  - **Opus high over medium** gains nothing on coding and 2 index points for a third more: kept for World rules and AI, where a miss costs a Full evaluation. **xhigh** doubles the price for 1.6-3 points: design stages, whose mistakes run through every build after them. **max** gains only on open reasoning, at 6-9 times medium.
- **In this project's transcripts (12-08..12-22, list prices)** output is 8-20% of a main session's cost, the rest is context re-read and re-written at every call, so a lower effort saves only as far as it makes fewer calls. Sonnet costs about half of Opus a call. What saves most: short sessions, and none resumed after an hour's pause (the whole context is written to the cache again). On 5.6 (12-22 and 23) an Opus call cost $0.17-0.21 at every effort, at ~260k tokens of context. Serious findings by the builder's effort: medium 1 of 3 reviews, high 2 of 6, xhigh 1 of 2: too few, on unequal tasks, to rank the levels (102 looks again).
- **Raise a row, one level,** when its named check fails twice or the reviewer finds a high-severity defect. More effort can go on in the same session: on Opus and Sonnet 5.6 an effort switch keeps the cache ([docs](https://code.claude.com/docs/en/prompt-caching); measured 2026-12-23, high to max: 362k tokens read, 4 written). A model switch re-writes it, so that starts a fresh session. Sonnet medium not enough: Opus medium, not Sonnet xhigh. Say so in the report: he starts that session, and the row changes on his card.
- **Fable is not used** (the author, 2026-12-22): never in a row or prompt; `lint` warns.
- Split an item with open design questions into a design stage (ends in cards) and a build stage, each with its own row: the design gets the most effort, the build steady effort with a reviewer.
- Haiku 5.5: not for backlog sessions (in long agent prompts at low effort it skips checks).
- **Ultracode** (`/effort ultracode`) is a session setting, not a level: xhigh plus automatic parallel subagents, very costly. On no live row since 2026-12-22: a read-only sweep that splits into independent parts runs at its row's effort and fans out to `scout` subagents (Sonnet 5.6 medium; web pages to `web-fetch`). Back on a row only by the author's card. The column's last part says `no`.
- A session started by another session runs at most at its starter's effort (2026-12-19: every "high" item an orchestrator started ran at medium), so the author starts them himself (pm-session).
- Cell format: `Opus 5.6 · high · no`, `Opus 5.6 xhigh (design), Opus 5.6 high (build) · no`, `Opus 5.6 · high · reviewer xhigh`. Changing an existing row is the author's card.

## 5. Dependencies and blockers
**Each live prompt states its own, above its ```text block** (the author's card, 2026-12-22):

    Relations: needs 4, 9b; needs later 63; never beside 2, 8 (`AI/Commander.cs`); before 5a.

- `needs`: done first. `needs later`: only a later part needs it (a public page, voices reaching the game); it does not block the start. `never beside`: not at once. `before`: what waits for it. All but "needs later" are always there, `none` when empty.
- Entries are item numbers, with a stage letter where one stage is meant (`31a`); notes go in parentheses.
- One line per stage prompt; one prompt covering two stages has `Relations (a):` and `Relations (b):`. The earliest stage with a prompt decides what blocks the item; later stages are only told (`deps`, "Later stages only").
- The item side says the same things: "needs N" in the item text or Priorities, a file's items under "Never in parallel". `lint` warns where the two disagree, where `needs` and `before` do not mirror each other, and on a live prompt with no line. Fix the side that is wrong; never silence a warning by cutting a true fact.

Kinds: **needs** (the item builds on another's code); **order** (a baseline first, one map change before the re-take); **card** (his answer); **external** (his token, his time, a Windows PC, campaign text); **parked** (his word). `deps` sorts the live items:
- In progress first: start finishing, stop starting. The exception is unfinished work that cannot run now (it waits for his card, or for the monthly run).
- A dependency on a done item is resolved: mark it `(done)` or drop the sentence in a garden pass. On a dropped item: the item needs a rethink (a card).
- A cycle, or a relation written on one item only: read both texts. Write it on both sides, or ask.
- Never offer a blocked, parked or card-waiting item as ready.

## 6. What can run side by side
`parallel N M ...` (name the stage when only one would run: a design stage rarely collides), then judge:
- **Conflicts:** the same files (the "Never in parallel" groups and each prompt's `Relations:` line; `both name:` lists file overlaps), an order between them, a peer's uncommitted files in the area. **Caution:** two heavy runs (Full evals, leagues, cost checks: one at a time, the player lane sees to it); two Editor-heavy sessions (the queue serialises them: slower, not wrong); a seed-1000 map change beside anything that measures.
- **Synergies:** one Build 2-4 and one Full eval serving several roster items (2, 3, 4 as one roster round); one baseline re-take after all map changes (24, 27, 32); items on the same files done as one session rather than side by side (a merge: the author's card); an Editor-heavy session beside an Editor-free one (design cards, audits, research, docs).
- The cap on sessions at once is pm-session's.

## 7. Gardening (maintenance)
Run `lint`, fix what is mechanical, and put every decision on **one** card (the author's rule: cards, 2-4 options, recommended first).

**A pass is due** when `lint` shows a warning nobody is about to fix, or notes `garden pass due` (10 items closed since the last `Backlog garden:` commit). Commit it `Backlog garden: ...`, which restarts the count. Item 114, the weekly maintenance run, includes a pass; `deps` and `lint` note `maintenance due` 7 days after its last `Weekly maintenance:` commit.

**At close, every session tidies what it finished**, in the follow-up commit that sets `done`:
1. Its prompt becomes `Done (<sha>): no prompt.` (a finished stage of a one-prompt item: delete its `Relations (a):` line).
2. A finished item: its session-map row goes, and its number leaves the other prompts' `Relations:` lines (`needs` may keep `4 (done)`) and "Never in parallel". A finished stage: the same for its `31a` entries.
3. Its item text is shortened (below).
4. `lint` shows 0 errors and 0 warnings from your item; a warning that is not yours stays and is named in your report.

**Safe without asking**, once you have checked that every fact you cut is recorded elsewhere (the commit message, `docs/measurements.md`, a doc the item links):
- A status cell over 150 characters: keep `done (<sha>, <date>)` and a few words, and move the rest into the item's text.
- A done item's text: keep the heading, the `From notes` line and a short `Done (<sha>, <date>):` paragraph (what shipped, where its numbers are, what it left open). What it left open becomes a new item or stays named.
- A finished session's prompt block becomes `Done (<sha>): no prompt.`; a merged item's becomes `No own session: with H.`
- Finished numbers come out of "Order of work" and the "Never in parallel" lists. Session-map rows go in numeric order and match the index. Resolved dependencies are marked `(done)`.
- The four model places agree with the index (the index wins unless it is the stale one: then card).

**The author's card, never defaulted** (he decides even while away; it waits): dropping an item (`dropped (<reason>)`, its text kept), merging or splitting, re-scoping, re-ordering priorities, parking or unparking, changing a model row, deleting any block outright or moving done items to an archive file. An `in progress` row with no recent activity: ask its session (through the PM) or him. Long-idle open items (`deps` lists them): offer keep, park or drop for a few at a time. They are his ideas: never drop one unasked.

## 8. Committing
`python3 Tools/session_commit.py status`, then `commit` (the `checkpoint` skill); or `git commit --only docs/backlog.md docs/backlog-prompts.md` after `git diff` shows only your hunks. Messages: `Backlog N: ...` for one item, `Backlog garden: ...` for a maintenance pass. Pushes are batched and on the author's word.
