---
name: verify-change
description: Verify a StarForge code change in the shared Unity Editor - pick the level and the named check (trial, MapChecks, AgentPlay helper, evaluation), take the Editor slot from peer sessions, compile, play, run, read numbers against the area-note target, stop and clean up. Use before reporting any change under Assets/ as done, when reproducing a bug, and when writing a new play-mode trial.
---

# Verify a change in the Editor

Performance, fps, flicker, gallery and the player benchmark: use the `measure-performance` skill instead. This one covers correctness in play mode.

## 1. Pick the level (before editing: name the check you will run)
| Level | Change | Verification |
|---|---|---|
| 1 | Docs, comments, area notes, README, docs/ | `git diff -- <paths>` read through |
| 2 | Contained code: one area, behaviour unchanged (refactor, text, tool script, Editor helper) | compiles clean + the area's closest check or a one-off `call` + diff read |
| 3 | Behaviour in gameplay, AI, World, View, shaders or a generator | level 2 + the named check(s) below with numbers against target + `reviewer` agent (`effort: "xhigh"` only for a large (~50+ lines) or rule-changing change in `Scripts/AI/` or `Scripts/World/`, else its default `high`: CLAUDE.md, Agents) |
| 4 | Cross-area, balance, Commander/MechBrain, anything a gate covers | level 3 + `StarForge/Evaluate AI/Full` (perf too if per-frame cost changed) + final `git diff -- <your paths>` |

Bug fix: reproduce first with the check that shows it (numbers), fix, the same check shows it gone. Report as REPRODUCED / NOT REPRODUCED, then FIXED AND VERIFIED / NOT VERIFIED.

## 2. Pick the check
The area notes name each check and its target; take the target from there, never from memory. Entry points: `grep -n "public static string" Assets/StarForge/Editor/<File>.cs`; all are called as `Tools/editor.sh call StarForge.EditorTools.<Type>.<Method>` (MechSpeech is `StarForge.AI.MechSpeech`). Staged trials answer "staging; call XReport ..."; call the `...Report` method after the time it names.

| Change touches | Check | Target lives in |
|---|---|---|
| Commander, Perception, OpponentModel, StrategySelector | a player Quick (`python3 Tools/queue.py player-eval quick`, in the background; the default since backlog 68) (an Editor Full to gate), `AIReview.Perceive`/`PerceiveReport` | `Scripts/AI/CLAUDE.md`, docs/ai.md |
| MechBrain, bay, Mech speech | `BayEdgeCases.Run` (+`Only`), `MechTrials.Watch`, `MechSpeech.Check`/`JournalReport`; Full eval | `Scripts/AI/CLAUDE.md` |
| Mech rules, parts, balance, tracks | `MechDuel.Run*Fresh*`, `MechDesigns.ArmourySurvey`, `MechTrackRide.Run` | `Scripts/World/Mech/CLAUDE.md` |
| Unit rules, targeting, harvest, commands, HUD cards | `BugTrials.*` (or a new `BugTrial`), `BugTrials.Cards`/`Quality` | `Scripts/World/CLAUDE.md` |
| Navigation, pathing, blocking | `AgentPlay.OrderTrial`/`StallTrial`, `MapChecks.Report` (edit mode too) | `Scripts/World/CLAUDE.md` |
| Kept state told of changes (fog version, dropoffs, plant poses, regenerated plants) | `MathChecks.Run`/`Report` (~50 s, 0 mismatches) | `Scripts/World/CLAUDE.md` |
| Statics a trial may leave (Suspended, time scale, match settings) | `BugTrials.Statics` before and after, with the trial stopped mid-run | `Editor/CLAUDE.md` |
| Fire, felling, wind, craters | `AgentPlay.FireTrial`/`FellTrial`/`BuildingFireTrial`/`PushLook`/`GrassFuelCheck` | `Scripts/World/CLAUDE.md` |
| Morale, desertion | `MoraleTrials.CampSeeds`/`Desert`/`Punish`; Full eval `morale:` line | `Scripts/World/CLAUDE.md` |
| Map generation | `MapChecks.Report`, `AgentPlay.GroveBatch`/`IslandBatch` | `Scripts/World/MapGen/CLAUDE.md` |
| FX, smoke, wrecks, audio, fauna | `AgentPlay.*Look` (captures in `Temp/*.png`), `FxLook.Run`, `AgentPlay.RifleCheck`/`AudioReport`/`FXCounts` | `Scripts/View/CLAUDE.md` |
| Generators (`Editor/*Builder*`, `SFMaterialLibrary`, `RenderSetup`, `SceneAssembler`) | re-run that Build step and every later one, then the check of what it produces | `Editor/CLAUDE.md` |
| Shaders, quality presets, anything per frame | `measure-performance` skill | `Scripts/Game/CLAUDE.md` |

No check covers it? Write one (see [new-trial.md](new-trial.md)) rather than reporting "should work". Look captures are judged by reading the PNG with Read, and by a number where one exists.

## 3. Take the Editor slot
The Editor is one shared resource for every session: a `.cs` write recompiles under anyone's play mode and wrecks their trial.
**Through the queue (always, since Q2):** every Editor run is a job; `submit` starts the runner when none is up, so this needs no orchestrator and no Terminal tab, and the lock hook refuses direct `editor.sh compile|play|call|wait|menu|eval|refresh` to a session without the Editor window. **`.cs` changes go in staged:** write your copies outside `Assets/` (e.g. `Art/Source/staged/<topic>/`), then `python3 Tools/queue.py submit --label <what> --minutes <estimate> --stage Assets/<path>.cs=<your copy> [--stage ...] [--delete Assets/<old>.cs] -- play "call StarForge.EditorTools.<Type>.<Run>" "wait StarForge.EditorTools.<Type>.<Report>" stop`, and `python3 Tools/queue.py await <id>` with `run_in_background` (one notification; it prints the job's log tail and exits with its code). Submit compiles the staged files offline (refused at once if they do not build; it also says when the tree does not build without them); at the job's turn the runner checks each target is still what you staged on (66 "rebase": stage again on top of the file as it is now), compiles offline again if any script changed meanwhile (67), writes them in, compiles in the Editor (a failure puts the old files back and recompiles: the job exits with the compile's code), and records them in your ledger, so `session_commit.py` commits them as yours; then your steps run. The runner (no LLM) waits out windows, play modes and compiles, stops a play its job left on (a run you start needs its `wait` step, or it is cut short), and checks `BugTrials.Statics` before and after (65: your job left statics, forced night or match settings changed; clear them in a follow-up job). Steps are only `editor.sh` commands, `call`/`wait` only `StarForge.*`, `menu` only `StarForge/`, evaluations only as `eval quick|full|quick-unpinned|resume` (`resume`: a run stopped part-way, at its next whole game). The result lists other files that changed while the job ran (generator output, captures): they are in no ledger, so commit yours with `session_commit.py commit --take P`. **For what steps cannot say** (a non-StarForge `call`, `Client.Resolve`, a script eval that enters play, watching a run by hand): `python3 Tools/queue.py window --minutes <N>`, await it (exit 0 = the window is yours), then the steps below and sections 4-5 with direct commands, renew with `Tools/lock.sh own $SF_SESSION <min>` before it runs out, and end it with `python3 Tools/queue.py release`. `queue.py status` shows the queue, the window and why the runner waits.
**Inside a window:**
1. `pgrep -f "Unity.app/Contents/MacOS/Unity"`: no Editor means no play-mode check (`editor.sh` says "no Editor running" and exits 1). Start it only if the user or task needs it: `open -na /Applications/Unity/Hub/Editor/6000.7.1f1/Unity.app --args -projectPath /Users/sige/starforge` (minutes to import).
2. `python3 Tools/queue.py status` names your session as the window's owner (the await exits 0 when it is granted); never stop a play mode you did not start. Subagents cannot take a window: the main session does.
3. `SF_EDITOR_TIMEOUT=30 Tools/editor.sh state` → want `playing=False compiling=False`. Behind other apps it keeps ~7.6x only at Interaction Mode No Throttling (`editor.sh call StarForge.EditorTools.EditorThrottle.State`; `.NoThrottling` sets it). If it still crawls, bring it frontmost: `open -a /Applications/Unity/Hub/Editor/6000.7.1f1/Unity.app`.
4. No peer messages are needed: the queue holds every other job, and the hook refuses peers' direct Editor commands, until you release.

## 4. Compile, play, run
**Never write a sleep/poll loop for the Editor**: the commands below block until their thing is done and return at once when it is (hand-written loops waited out 3-5 min timeouts on ~10 s compiles and played empty scenes for minutes).
1. All `.cs` edits first, in one batch, then `Tools/editor.sh compile`: refreshes, waits out the compile and the domain reload, prints `compiled` (~10-15 s after a write; 0.5 s when nothing changed) or `COMPILE ERRORS` with each CS error (exit 1). A failure in a file you did not touch is a peer's: tell them, do not fix it.
2. `Tools/editor.sh play`: opens the Battlefield if another scene is open, enters play, returns `ready: match Menu` once the scene is up (~3 s). Enter play only this way, and start trials that enter play with `editor.sh call`: `unity command editor.playmode start` plays whatever scene is open, waits for nothing, and is an agent's play (muted, match settings restored at the stop, never night) only after `editor.sh call StarForge.EditorTools.AgentAudio.Mute`. Play `editor.sh` starts is muted until it stops (`AgentAudio`; `call StarForge.EditorTools.AgentAudio.Hear` first only when the user is meant to listen).
3. `call` the check. Staged trials: `Tools/editor.sh wait StarForge.EditorTools.<Type>.<Name>Report` returns the report the moment it stops reading `staging`/`running`/`looking`/`starting`/`shooting`/`watching`/`waiting` (and the trials' other progress texts: `fight N:`, `N chars so far`, `map N`), and exits 1 on `no trial running`, `none` or `no ... running`; a report that prints progress lines first needs its done-pattern, e.g. `wait StarForge.EditorTools.AgentPlay.FireTrialReport "fires. Plants"`. It gives up after 540 s (third argument: seconds); longer trials and evaluations (`Tools/editor.sh eval quick|full`) run in the background, and nothing is written under `Assets/` until they end.
4. Exceptions during the run (`eval` counts them for you): `grep -nE "^([A-Za-z.+]*Exception|Unhandled Exception)(:| )" Logs/Editor.log | grep -v SuperProxy | tail -20` (only lines after your play started count; `SuperProxyClient` lines came from the AI Assistant package, removed 2026-11-25; `unity command console get --level error` also counts exceptions, but from a 2000-entry buffer not cut at your play's start, so the log grep stays the check for long or chatty runs; a bare `grep Exception` also counts `System.Exception&` in the stack traces of ordinary Editor UI log lines).

## 5. Clean up and release
In a job, its last step is `stop` and the runner checks the statics. In a window: `Tools/editor.sh stop`, then `python3 Tools/queue.py release` (the next job waits until then or the window's end). Reset every static the run set (`Commander.Suspended`, `Commander.IgnoreSites`, `MechCore.LegacyBalance`, trial fields like `MechDuel.Upgrades/Seeds/Fresh`, `BayEdgeCases.Only`; the runners reset some, a one-off command must reset its own).

## 6. Report
Per check: name, the numbers, the target and where it came from, PASS / FAIL / NOT RUN (with why). Say what was not exercised. A failed check is a finding: read the exception or the report, fix, re-run the same check; do not re-run unchanged code hoping for a pass. Where a number is noisy (Trooper counts, match results), the area notes say how many seeds or designs to compare over.
