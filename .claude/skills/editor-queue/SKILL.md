---
name: editor-queue
description: Drive the one shared StarForge Unity Editor through the job queue (Tools/queue.py) - compile, play, run a trial or AI evaluation, run a Build step or the player build, stage a .cs change, take an Editor window. Use whenever a session needs the Editor for anything; read this instead of the Editor-lock notes in Tools/CLAUDE.md.
---

# Editor queue (the only way to the Editor)

## The rule
- Never run `Tools/editor.sh compile|play|call|wait|menu|eval|refresh` yourself, nor `unity command editor.playmode`, nor a `unity command script` that enters play. `.claude/hooks/editor_lock.py` refuses them to any session without the window, and to everyone (window holder too, plus any `unity command script` and every Unity MCP tool but console/capture/diagnostics) while a job runs; the MCP play/test/build tools also need the window. `editor.sh state` passes; a plain `stop` only while no job runs and no peer window is live, and never stop a play you did not start.
- Never Edit/Write `Assets/**/*.cs` directly: stage it (below). The hook refuses such a write while a job runs; when none runs it lets it through, but the write still recompiles under whoever plays next.
- Subagents read only; the main session submits jobs and takes windows.

## Does it need the Editor at all?
A play-mode trial usually does not: `python3 Tools/lab.py run <Type>.<Run> --fast` plays it in a player with no window (the `verify-change` skill, 2b). The Editor is for compiling and staging, builds, Build steps, edit-mode checks, pictures of the Game view, and trials that end there with exit 3.

## A job (the normal path)
```
python3 Tools/queue.py submit --label "<what>" --minutes <est> [--stage Assets/X.cs=<copy>]... [--delete Assets/Y.cs]... -- <step> <step> ...
python3 Tools/queue.py await <id>        # run_in_background: true; ONE await, no polling
```
- First word printed is the job id. `submit` starts the runner if none is up (no orchestrator, no Terminal tab).
- `--minutes`: estimate 0.5-600 (default 10); budget = 2x estimate, at least 5 min; over it: 142. `eval quick|quick-unpinned` raise it to 10, `eval full` to 40.
- Steps (whitelist; each step is ONE shell word, split again with shlex, so nest quotes around anything with spaces): `compile` | `play` | `"play here"` | `stop` | `state` | `refresh` | `"call StarForge.X.Y"` | `"wait StarForge.X.YReport [regex] [s]"` | `'menu "StarForge/Build All"'` | `"eval quick|full|quick-unpinned|resume [s]"`. Nothing else: no non-StarForge call, no `menu StarForge/Evaluate AI...`, no `AIEvalMenu` call (use `eval`). Bad step or estimate: `submit` exits 2 at once.
- `wait` gives up after 540 s unless its third argument says more; seconds without a regex need an empty one: `"wait StarForge.EditorTools.X.YReport '' 900"`; a regex with spaces: `'wait StarForge.EditorTools.AgentPlay.FireTrialReport "fires. Plants"'`. The job budget must cover every wait.
- One job per verification target: `play "call ...Run" "wait ...Report" stop` (after a compile: staged files compile before the steps). A run started without its `wait` is cut short: the runner stops any play left on at the job's end.
- Play the runner starts is an agent's play (muted, match settings restored at the stop) because steps are `editor.sh` commands.
- `await` prints one header line (exit, wait/run time), paths changed meanwhile, then the last 60 log lines (more in `.git/sf_queue/results/<id>.log`). Read the header and the report lines; do not cat the log.
- `python3 Tools/queue.py status`: queue, running job/step, window holder, why the runner waits. `cancel <id>` (own jobs only; a running one ends after its current step). `stats [--day YYYY-MM-DD]`.

## Staged .cs changes
- Write your copies outside `Assets/` (e.g. `Art/Source/staged/<topic>/X.cs`), batch every file of the change into ONE submit: `--stage Assets/X.cs=<copy>` per file (path spelled as on disk, folder must exist), `--delete Assets/Y.cs` to remove one.
- `submit` compiles them offline (refused at once if they do not build; it says if the tree fails without them too). At the job's turn: target changed since submit -> **66 rebase**, nothing applied: merge your change onto the file as it is now, stage again. A script changed elsewhere -> offline compile again, failure -> **67**: fix against the current tree, resubmit. Then written, compiled in the Editor (Editor compile failure: old files put back, job exits with the compile's code), and claimed in your ledger.
- A staged submit with no steps is valid: it applies and compiles in the Editor. `-- compile` alone is for an unstaged recompile. Pre-check without the Editor: `python3 Tools/offline_compile.py --use Assets/X.cs=<copy>`.

## Window (only for what steps cannot say)
Non-StarForge `call`, `UnityEditor.PackageManager.Client.Resolve`, a script eval that plays, watching by hand.
- `python3 Tools/queue.py window --minutes N [--label T]` (N 1-240), `await <id>` in background: exit 0 = the window is yours.
- Inside: drive `Tools/editor.sh` directly (verify-change sections 4-5); a play not via `editor.sh play`/`call` needs `editor.sh call StarForge.EditorTools.AgentAudio.Mute` first.
- Renew before it runs out: `Tools/lock.sh own $SF_SESSION <min>` (compare-and-swap: exit 1 if another session's window is live; a renewal by the holder passes). Expired mid-play leaves you only `stop`.
- End: `editor.sh stop` if you played, then `python3 Tools/queue.py release`. Never `lock.sh clear --force` (the user's override).

## Evaluations and heavy runs
- **A Quick goes to the player lane by default** (backlog 68): see the next line. The Editor Quick only for what only the Editor runs (`quick-unpinned`, a Quick after a trial that set Editor statics for it, `AIEvalMenu.Replay`).
- Editor eval: `submit --label "<what>" -- "eval quick"` (~1-2 min since 2026-12-22, display parts off) / `"eval full"` (~8 min pinned on an idle Mac, 2026-12-16; Fulls stay in the Editor: the author's card of 2026-12-16 after backlog 68's parity runs) / `"eval quick-unpinned"` (step-pin A/B only). Never change scale, caps or seeds.
- Player eval lane (the default for Quicks): `python3 Tools/queue.py player-eval quick|full [--max-pressure 2] [--pressure-wait 30] [-- <player_eval.py run args>]` in the background. Short Editor job builds + snapshots the player, then runs it outside the Editor (one at a time). Memory guard default level 2 (warn); `--max-pressure 1` stricter; 4 always refused; stays high for `--pressure-wait` min -> **69**. Exits with the run's code (player_eval.py 2/3/68/124, 128+N), the build job's, 2 for no snapshot, 68 the pre-flight refused. No `--app`. Meanwhile submit no job that plays with AI memory on (it fails the player run's check, 3).
- **A stopped evaluation resumes at its next whole game** (130/142/75, a stop, the Editor or Mac going down): submit `-- "eval resume"` (Editor run) or `queue.py player-eval quick|full -- --resume RUN_DIR` (the player run's `resumable:` line names the folder). The interrupted game is played again from its start, never mid-match. Refused when the code changed since (a fresh run then); a fresh `eval quick|full` drops the old journal. Benchmarks, galleries and trials restart.
- **Evaluations, leagues and trials run at any time, whatever his status** (the author's word, 2026-12-25; no GO): players run without a window at low priority (`Tools/background_run.py`). **`python3 Tools/queue.py pause`** stops every such player on the spot and starts no further job until `resume` (an Editor job already running goes on to its end: a play mode cannot be frozen); `status` says when it is paused. He types neither: the session he tells that he needs the Mac or that it is slow runs `pause` at once, and `resume` when he says so. Never pause or resume without his word; held up by a pause, ask him once by card whether tests may go on.
- **Frame cost: `python3 Tools/quiet_cost.py`** (any time). A windowed or full-screen fps run, burst or gallery: only the monthly run (`Tools/monthly_run.py`) or on his word. Skill: `measure-performance`.

## Result codes (`await` exit)
| 0 | ok (window: granted) | 64 | refused by the runner (bad job file) |
|---|---|---|---|
| step's own | a failing step (e.g. 1: compile errors, `wait` saw no trial/INCOMPLETE) | 65 | statics/forced night/match settings left changed: clear them in a follow-up job (runner checks `BugTrials.Statics`, never clears) |
| 66 | staged target changed: rebase, restage | 67 | staged files no longer compile against the current tree |
| 70 | runner error (staged files put back) | 75 | runner died mid-job: submit again if still wanted |
| 130 | cancelled or runner stopped | 142 | over budget (2x estimate) |
| 124 | await timed out (default 4 h): await again | 3 | unknown job id |
| 2 | submit/cancel refused (bad args, not your job) | 69 | player-eval: memory pressure stayed high |
| 68 | the pre-flight refused an evaluation (`eval` step or player-eval): its `preflight refused:` lines say why | 5 | player-eval `--resume`: the player refused the journal (other code or settings): run it fresh |

## Keeping the Mac awake
The runner holds `caffeinate` while a job runs, and `player_eval.py`, `league.py`, `quiet_cost.py` and `monthly_run.py` their own (windowless players let the display go dark). A direct player run (benchmark, gallery, `-sfplay`) needs yours: `caffeinate -dims -t <s>` in the background, kill only that pid after. Between runs nothing does while he is at the Mac; while the USER line is not HERE each working session holds it for its whole round (CLAUDE.md, "The Mac must not sleep").

## Token-lean habits
- All edits first, then ONE job (compile + play + trial + stop); no compile-then-resubmit ping-pong, no sleep/poll loops, no repeated `status`.
- Read only the header and the report/summary lines of a result; long output stays in the log file.
- Stopping work: `queue.py cancel <id>` your waiting jobs, `release` your window. Never `pkill` the runner, Unity or a peer's caffeinate; never stop a peer's play.

## Commit
`/checkpoint` or `python3 Tools/session_commit.py status|commit`. Staged files land in your ledger at apply (committed as yours). Other paths a job changed (generator output, captures) are listed in its result as unclaimed: after `git diff -- P`, `session_commit.py commit --take P` for yours only.
