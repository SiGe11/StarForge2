---
name: pm-session
description: Run Quenchstone's backlog as the project-manager (PM) session - pick the next docs/backlog.md items and give the author each one's model, effort and prompt (he starts the sessions; the PM never does), keep the index status current, collect DONE reports with SHAs. Also the prompt the author pastes to start a backlog session himself. Use when acting as PM or orchestrator, when the author says "implement N" or "start N", or when a backlog session starts or finishes. The backlog files' content (reading an item, adding one, writing its prompt, model and effort, dependencies, gardening) is the backlog skill's.
---

# PM session: handing out the backlog

One PM session coordinates backlog work (backlog item 47). While an orchestrator session runs, it plays the PM; there is never a second coordinator. Source of truth: `docs/backlog.md` (items, index status, model column, "Priorities, dependencies and merges"), read through `python3 Tools/backlog.py` and the `backlog` skill, never whole. Live state: `Art/Source/staged/SESSION_TABLE.md` (who runs what, the Editor, whether the author is away).

## 1. Pick
- **Work in progress: at most 2 backlog sessions working at once, 3 only when it is token-cheap (the others idle)** (the author, 2026-12-18), plus the PM. Fewer is better (token policy).
- **Finish first:** `backlog.py deps` lists the in-progress items, then the ready ones in the order of work, then the blocked ones and why. Items stay coarse: one session per item or merged group (a merged item goes with its host), not per sub-step.
- **One session per file area:** `backlog.py parallel <running> <candidate>` before every hand-out; never a pair it calls CONFLICT. Prefer one Editor-heavy session beside docs-only or Editor-light ones (the `backlog` skill, section 6).
- Skip `parked`, `done` and `dropped`, and items marked "needs the author's card" until he has answered (ask him by `AskUserQuestion` card; he allows cards even while away).

## 2. Hand out
- **Model and effort: the index's "Model · effort · ultracode" column**, unchanged (choosing or changing one: the `backlog` skill, section 4). A "design first" item gets its design session first (Opus 5.5 max, was Fable), and that session ends in a card to the author, not code.
- **Never start the session yourself** (`start_session` or a subagent), not even when nothing else can run: a session the PM starts gets at most the PM's own effort (2026-12-19: every "high" item started from a medium orchestrator ran at medium). The author starts it with the model and effort from the row; at START, the PM checks them with `get_session` and says so if they differ from the row.
- **The PM never starts work sessions or subagents for backlog work** (the author's rule, 2026-12-09: he starts them himself). No `start_session`, no session cards, no `Agent` calls for the item's work.
- **It gives the author, per item, in its reply:** the title `Backlog N: <feature>`, model and effort from the column, and the section 4 prompt filled in, in a `text` code block ready to paste. He starts it (section 5).
- When the session reports START, the PM records it: index status `in progress (<session title>, <date>)` (or the session does it in its first step) and one line in SESSION_TABLE.md.

## 3. Status and reports
- **Status lives only in the index table** (`open` / `in progress (...)` / `done (<sha>, <date>)` / `dropped (<reason>)`). Partial delivery: say which part in the item's text, keep `in progress`.
- A commit cannot name its own SHA: the work commit keeps `in progress`, then a small follow-up commit sets `done (<work sha>, <date>)`. `docs/backlog.md` is shared: commit it through `Tools/session_commit.py` or `git commit --only docs/backlog.md` after `git diff` shows only your own hunks.
- **Two messages per session to the PM, three lines at most:**
  - start: `START N <title>: <model/effort>, files/area, Editor yes/no`. The PM answers what the others are running and whether the area is free.
  - end: `DONE N: <sha> [<sha>...]; check: <named check + number>; open: <items or none>` (or `BLOCKED N: <why>`).
- On DONE the PM reads the commit (`git show --stat <sha>`), confirms the index row, updates SESSION_TABLE.md, frees the slot and suggests the next item. New ideas a session found go at the end of the backlog with the next free number (the `backlog` skill, section 2). Pushes stay batched and on the author's word.

## 4. The session prompt (fill N, title, model)
`python3 Tools/backlog.py show N` prints the item's sample prompt from `docs/backlog-prompts.md` (one per session as the audit groups them, staged items one per stage). Bring it up to date before you hand it out: the index row, new card answers, what runs now, the tree. An item with no sample gets one in the canonical shape (the `backlog` skill, section 3), and the sample goes into the prompts file in the same change.

## 5. Keeping the PM cheap
- **Start the PM/orchestrator fresh each day** instead of letting it compact: at the day's end it writes a handoff note (running sessions, open cards, next items; under 40 lines) to SESSION_TABLE.md, and the next day's session reads that. Its context is re-read on every call (audit 2026-12-20: the orchestrator had compacted 3+ times).
- `list_sessions` with `linked: true` or a small `limit`, not the full list; relay a DONE to the author in one line, not the session's report.

## 6. The author starting a session himself
New Code session in `/Users/sige/starforge`, pick the model and effort from item N's index row, paste the section 4 prompt with N filled in. If no PM or orchestrator is running, the session skips the START/DONE messages, checks SESSION_TABLE.md and the "Never in parallel" list itself, and reports DONE to the author in its closing message.
