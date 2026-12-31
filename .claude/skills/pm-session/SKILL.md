---
name: pm-session
description: Hand out Quenchstone's backlog - pick the next docs/backlog.md items and give the author each one's model, effort and prompt (he starts the sessions), keep the index status current, end with a DONE line. No standing PM or orchestrator session since 2026-12-20: any session the author asks "what next", "implement N" or "start N" uses this for that answer. The backlog files' content (reading an item, adding one, writing its prompt, model and effort, dependencies, gardening) is the backlog skill's.
---

# Handing out the backlog

**No standing PM or orchestrator session since 2026-12-20** (the author's card, after the token audit: the queue, `session_commit.py` and `backlog.py deps/parallel` do its jobs). The author is the PM; any session he asks "what next" or "start N" follows this skill for that one answer and does not stay on as coordinator. Sessions do not message each other except to settle a real clash (Editor window, a shared file), in at most 3 lines. Source of truth: `docs/backlog.md` (items, index status, model column, "Priorities, dependencies and merges"), read through `python3 Tools/backlog.py` and the `backlog` skill, never whole. Live state: `Art/Source/staged/SESSION_TABLE.md` (who runs what, the Editor).

## 1. Pick
- **Priority-marked items come first** (the author, 2026-12-31): an index status holding `**priority**` is offered before everything else, the in-progress and order-of-work items included; `backlog.py deps` lists them at the top. One that is running is not handed out twice; a blocked one is named with why, then the next.
- **Work in progress: at most 2 backlog sessions working at once, 3 only when it is token-cheap (the others idle)** (the author, 2026-12-18). Fewer is better (token policy).
- **Finish first:** `backlog.py deps` lists the in-progress items, then the ready ones in the order of work, then the blocked ones and why. Items stay coarse: one session per item or merged group (a merged item goes with its host), not per sub-step.
- **One session per file area:** `backlog.py parallel <running> <candidate>` before every hand-out; never a pair it calls CONFLICT. Prefer one Editor-heavy session beside docs-only or Editor-light ones (the `backlog` skill, section 6).
- **Game changes before more campaign** (the author's card, 2026-12-23): offer no 31c, 59 or 96 while a rule, unit, Mech, map, combat, morale, fire or AI item is live (the list: backlog, "Game changes first").
- Skip `parked`, `done` and `dropped`, and items marked "needs the author's card" until he has answered (ask him by `AskUserQuestion` card while `Tools/presence.py` says HERE).

## 2. Hand out
- **Model and effort: the index's "Model · effort · ultracode" column**, unchanged (choosing or changing one: the `backlog` skill, section 4). A "design first" item gets its design session first (Opus 5.6 xhigh; 32 and 34 max), and that session ends in a card to the author, not code.
- **Never start the session yourself** (`start_session` or a subagent), not even when nothing else can run: a session another one starts gets at most its starter's effort (2026-12-19: every "high" item started from a medium orchestrator ran at medium). The author starts it with the model and effort from the row; the session he started says so if its own differ from the row.
  The author's rule, 2026-12-09: no `start_session`, no session cards, no `Agent` calls for the item's work.
- **Give the author, per item, in your reply:** the title `Backlog N: <feature>`, model and effort from the column, and the section 4 prompt filled in, in a `text` code block ready to paste. He starts it (section 5).
- The session itself sets index status `in progress (<session title>, <date>)` in its first step and adds its line to SESSION_TABLE.md with `touches: <files/areas>` (an overlap with a RUNNING line: one message to that session, CLAUDE.md "Parallel sessions").

## 3. Status and reports
- **Status lives only in the index table** (`open` / `in progress (...)` / `done (<sha>, <date>)` / `dropped (<reason>)`). Partial delivery: say which part in the item's text, keep `in progress`.
- A commit cannot name its own SHA: the work commit keeps `in progress`, then a small follow-up commit sets `done (<work sha>, <date>)`. `docs/backlog.md` is shared: commit it through `Tools/session_commit.py` or `git commit --only docs/backlog.md` after `git diff` shows only your own hunks.
- **The session ends its closing message with one line** for the author: `DONE N: <sha> [<sha>...]; check: <named check + number>; open: <items or none>` (or `BLOCKED N: <why>`), confirms the index row and removes or updates its SESSION_TABLE.md line. New ideas it found go at the end of the backlog with the next free number (the `backlog` skill, section 2). Pushes stay batched and on the author's word; the next item is whatever `backlog.py deps` lists first when he asks.

## 4. The session prompt (fill N, title, model)
`python3 Tools/backlog.py show N` prints the item's sample prompt from `docs/backlog-prompts.md` (one per session as the audit groups them, staged items one per stage). Bring it up to date before you hand it out: the index row, new card answers, what runs now, the tree. An item with no sample gets one in the canonical shape (the `backlog` skill, section 3), and the sample goes into the prompts file in the same change.

## 5. The author starting a session himself
New Code session in `/Users/sige/starforge`, pick the model and effort from item N's index row, paste the section 4 prompt with N filled in. The session checks SESSION_TABLE.md and the "Never in parallel" list itself, keeps its own line in SESSION_TABLE.md, and reports DONE to the author in its closing message. Evaluations and leagues run beside him at any time (low priority, `queue.py pause` holds them); full-screen fps only in the monthly run (`Tools/monthly_run.py`), when he says he is leaving.
