# Writing a new play-mode check

Model: `TargetingTrial` in `Assets/StarForge/Editor/BugTrials.cs` (staged trial) and `BugTrials.PauseSpeed` (answers at once). Put a new check in the Editor file of its family (`BugTrials`, `MoraleTrials`, `MechTrials`, or `AgentPlay` in `AgentInbox.cs` for World/View helpers), never in runtime scripts.

## Shape
- **Answers at once** (reads state, flips a setting and back): a `public static string Name()` that returns `"not playing"` unless `EditorApplication.isPlaying`, then the numbers.
- **Takes match time:** a `public sealed class NameTrial : BugTrial` with `IEnumerator Start()`, plus `public static string Name() => Stage<NameTrial>("Name")` and `NameReport() => Report<NameTrial>()`. `Stage` replaces any earlier instance; `report` holds "staging" until the trial writes it.
- Inside `Start`: `yield return EnsureMatch()` (starts a match with memory off if none runs), `if (!Ready) { report = "no match running"; yield break; }`, then `Wait(seconds)` in match time. `FindField(rng, ...)` finds open dry ground away from both bases; `Remove(u)` kills a staged unit.

## Start staged, end on the verdict (the author's card, 2026-12-22)
- **Put the situation there, do not wait for the match to reach it:** spawn the units, or a Mech already landed (`world.TrialMech(team, MechParts.Generate(seed), at, yaw, false, true)`: no drop, booked as its side's Mech, so its AI drives it). The game's own Mech lands about nine minutes in.
- **End as soon as pass or fail is known** (the target died, the order was given, the count was passed), with a time limit that reports a fail or "not reached", never a fixed span "to be sure".
- **Not where the way there is what is tested:** evaluations, balance, economy, anything read from the Commander's memory (a staged unit is unknown to it until seen) or from a grown base. Those play from the start, fast: `AIEvalRunner.Pin()` with `timeScale` 8, no frame cap and nothing drawn (as `BayEdgeCases` does: 270 s against 846), `Unpin()` at the end and in `OnDestroy`. On the player, `-sfskipto mech` does it for an fps run.
- **An old trial is changed over only when someone works on it anyway**, and its earlier records then no longer compare: say so beside them.

## Rules
- **Save and restore every static you touch, in `OnDestroy` too:** `Commander.Suspended` and the 3x clock through `HoldStatics`/`ReleaseStatics` (one count shared by every `BugTrial` and `MoraleTrial`), `Time.timeScale`, A/B switches like `Unit.StickyTargets`. Unity skips a coroutine's `finally` when its object goes (play stopped, the trial restaged), so `try/finally` alone leaks. A trial with cleanup of its own writes `protected override void OnDestroy() { base.OnDestroy(); ... }` (a private `OnDestroy` hides the base's). Statics survive play sessions; one left on skewed a whole evaluation. `MatchSettings` (seed, map, spectate, memory, difficulty) are put back when an agent's play session ends (`AgentInbox`), keeping a map seed set on purpose through `AgentInbox.SetHeldMapSeed` (`TacticalTrials.UseSeed1000`/`ClearSeed`).
- **Spawn and order through the same API the game uses** (`world.Spawn`, `world.Cmd*`), and observe through `world.Event` (unsubscribe at the end). Do not poke private state to make the scenario happen.
- **Own seeded randomness** (`new System.Random(<constant>)`), never `UnityEngine.Random`, so the trial repeats.
- **`report` starts with `staging`, `running`, `looking`, `starting`, `shooting`, `watching` or `waiting` until the trial is done** (progress as `running: fight 3 of 12`), so `Tools/editor.sh wait <Name>Report` returns the moment it is; any other first word reads as done. A report with nothing to report on returns exactly `no trial running` (`wait` exits 1 on it, and on `none` or `no ... running`). A `BugTrial` whose `Wait` could not run its span (its world replaced, match time standing still 30 s) reads `INCOMPLETE (...)` first, and `wait` exits 1 on that too.
- **Report numbers next to the target**, plus A/B when a switch exists ("before"/"after" in one run). One line per case; say what "good" is in the doc comment (`/// <summary>`), and add the check and its target to the area notes of the code it tests.
- Look-helpers (captures) never restart a running match; write PNGs to `Temp/<name>_*.png`; judge them by reading the PNG and, where possible, a number.
- Writing the trial is a `.cs` write: take the Editor slot first (SKILL.md step 3), run `Tools/editor.sh compile` before `play`, or the Editor enters play on the old assembly without your trial.
