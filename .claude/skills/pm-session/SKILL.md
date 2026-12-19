---
name: pm-session
description: Run Quenchstone's backlog as the project-manager (PM) session - pick the next docs/backlog.md items and give the author each one's model, effort and prompt (he starts the sessions; the PM never does), keep the index status current, collect DONE reports with SHAs. Also the prompt the author pastes to start a backlog session himself. Use when acting as PM or orchestrator, when the author says "implement N" or "start N", or when a backlog session starts or finishes.
---

# PM session: handing out the backlog

One PM session coordinates backlog work (backlog item 47). While an orchestrator session runs, it plays the PM; there is never a second coordinator. Source of truth: `docs/backlog.md` (items, index status, model column, "Priorities, dependencies and merges"). Live state: `Art/Source/staged/SESSION_TABLE.md` (who runs what, the Editor, whether the author is away).

## 1. Pick (at most 3 at once)
- **Work in progress: at most 3 backlog sessions**, plus the PM. Fewer is better (token policy); a fourth waits.
- **One session per file area.** Never two at once from the backlog's "Never in parallel" list (`AI/Commander.cs` set, roster set, `FXDirector` set, 24 with 32, 28 with 38, 25 with 26). Prefer one Editor-heavy session beside docs-only or Editor-light ones.
- Take items in the order the audit section gives, respecting its dependencies and merges (a merged item goes with its host: 13 with 8, 16 with 20, and so on). Items stay coarse: one session per item or merged group, not per sub-step.
- Skip `parked`, `done` and `dropped`, and items marked "needs the author's card" until he has answered (ask him by `AskUserQuestion` card; he allows cards even while away).

## 2. Hand out
- **Model and effort: the index's "Model · effort · ultracode" column**, unchanged. A "design first" item gets its design session first (Fable/Opus max), and that session ends in a card to the author, not code.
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
- On DONE the PM reads the commit (`git show --stat <sha>`), confirms the index row, updates SESSION_TABLE.md, frees the slot and suggests the next item. New ideas a session found go at the end of the backlog with the next free number. Pushes stay batched and on the author's word.

## 4. The session prompt (fill N, title, model)
**Start from the item's sample in `docs/backlog-prompts.md`** (one per session as the audit groups them, staged items one per stage; Grep the item's heading, read only that block) and bring it up to date: index row, new card answers, what runs now, the tree. An item with no sample there gets the generic prompt below, and its sample is added.
```text
Backlog item N in /Users/sige/starforge: <feature>. Read CLAUDE.md, docs/backlog.md (item N whole, its index row, "How to use", the 2026-12-09 audit section for N) and the area notes it names.
Message the PM session (ListAgents: the orchestrator/PM) "START N ..." per the pm-session skill; start work only after it says go.
First step: set N's index status to in progress (<this session's title>, <date>). Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py.
Ask the author by AskUserQuestion card for anything that needs his word. Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting N to done (<work sha>, <date>), no push.
End by messaging the PM "DONE N: <shas>; check: ...; open: ...".
```

## 5. The author starting a session himself
New Code session in `/Users/sige/starforge`, pick the model and effort from item N's index row, paste the section 4 prompt with N filled in. If no PM or orchestrator is running, the session skips the START/DONE messages, checks SESSION_TABLE.md and the "Never in parallel" list itself, and reports DONE to the author in its closing message.
