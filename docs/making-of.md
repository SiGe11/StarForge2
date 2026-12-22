# How Quenchstone is made

Quenchstone (called StarForge until 2026-12-04) is made by one developer working LLM-first:
Claude (Anthropic's model, run as Claude Code) writes the code, the tools, the generators and most
of the documentation; the author
decides what the game is, plays it, and signs off. This page describes that process as the
repository records it. Every rule quoted here lives in a file you can open; the paths are given.

The repository has over 360 commits since 2026-09-16 (counted 2026-12-17). The game itself is a Unity 6 rebuild of the
author's earlier C++/Metal StarForge, whose rules and adaptive AI were ported faithfully.

## Who decides what

- **The author** makes the design calls (what a unit does, whether a Mech may be chased, which
  palette the HUD wears), owns the lore, and is the only one who can approve a commit, a push,
  a deletion or a change to the canon. Decisions are put to him as a question card with two to
  four options and a recommendation, never as an open question at the end of a report
  (`CLAUDE.md`, "Definition of done", item 4). Many of the rules below carry the date he made them.
- **Claude** implements, measures and reports. A round is done only when it is tested against a
  named check, reviewed, committed, every open question answered or listed, and its temporary
  files cleaned up: the five-point Definition of done in `CLAUDE.md`, a standing instruction for
  every session.
- **The lore decides the game, not the other way round.** `docs/lore/starforge-lore.md` is canon;
  its section 13 holds the writing rules for anything a player reads, and the questions in its
  section 11 are never answered. Where a rule and the lore disagree, the game is changed: every
  ore outcrop keeps a twin through the map centre because the lore says the seams point to one
  origin.

## Where the knowledge lives

- **`CLAUDE.md`** at the root holds only cross-cutting rules: licences, the Editor protocol, AI
  invariants (the opponent sees only through `GameWorld.Sees`, orders only through the public
  `GameWorld.Cmd*` the mouse uses, paid from an action budget), the Definition of done.
- **Area notes**, one `CLAUDE.md` per folder (`Scripts/AI`, `Scripts/World`, `World/MapGen`,
  `World/Mech`, `Scripts/View`, `Scripts/Game`, `Shaders`, `Editor`, `Tools`, `Tools/blender`),
  hold each area's rules and measured targets: a rule, a one-clause reason, an acceptance number.
  A hook (`.claude/hooks/area_notes.py`) injects an area's notes the first time any tool call
  touches that area. Claude Code's own on-demand loading of these files is switched off, because
  once it reached desktop sessions every area file arrived twice.
- **Skills** hold procedures loaded on demand (`.claude/skills/`): `verify-change` (how to check a
  change in the Editor, by area), `measure-performance` (benchmark, burst capture, gallery, AI
  evaluation), `checkpoint` (commits).
- **`.claude/README.md`** explains for humans why the setup is shaped the way it is.
- **[`docs/measurements.md`](measurements.md)** keep results that are records rather than targets, so
  the area notes stay short.

## How a change is verified

The project has no unit-test suite. A change is checked by running the game and reading numbers
against a target named before the edit (`CLAUDE.md`, "Measure, don't guess"; nothing can be
watched or listened to from the agent's side).

- **Trials.** Named play-mode scenarios in `Assets/StarForge/Editor/*Trials.cs` stage one
  situation (a Mauler behind a ridge, deserters at the rear of a fight, a Mech defending its bay)
  and return a report. Example from [the AI page](ai.md): a Mauler firing at a rifleman behind a ridge put
  21 shells into the ridge in 45 seconds, every one about 9.6 m short; after the fix it missed
  three times, drove round, and the next shell landed 0.3 m from him.
- **Map checks.** `StarForge/Debug/Check Map Blocking` (`MapChecks.Report`) samples the NavMesh
  under scenery and structures. Map-wide checks of this kind found that on two maps in forty the
  bases were joined only through a crack one unit wide; the connectivity check now runs on the
  ground as units see it and carves a ramp where it fails.
- **The AI evaluation.** `StarForge/Evaluate AI/Quick` or `Full` plays the AI against four
  scripted opponents (rusher, macro, turtle, harasser) at a fixed seed (1000), reporting wins,
  how often it read each opponent correctly, and its actions a minute. Full is 20 matches. Recorded
  results include 16 of 20 won and none lost after the Mechs arrived, and 20 of 20 after the
  rush-reading change ([docs/ai.md](ai.md), "Developer view").
- **The benchmark.** Frame rates are measured on the built player (`-sfbench 420 -sfplay`), never
  in the Editor, in alternating pairs, with the battery state recorded (`pmset -g batt`). The bar
  is 35 fps on the MacBook Neo, the user's decision of 2026-11-03; the *High* preset holds about
  42 fps at a render scale of about 0.76 ([docs/performance.md](performance.md)).

## Two agents that only read

`.claude/agents/` holds two subagents, and neither may edit:

- **`scout`**, a read-only investigator for questions spanning several areas or files of over a
  thousand lines: how a system works, every place a new unit, weapon or part must touch.
- **`reviewer`**, an adversarial reviewer run before any change of level 3 or above is reported
  done. It gets the changed files, the intent and the checks already run with their numbers, and
  returns file:line findings; changes to the AI or the world rules get it at a higher effort.

There are deliberately no implementer agents: one Unity Editor and one compiled assembly mean a
second writer recompiles the game under someone else's play mode (`.claude/README.md`).

## Parallel sessions, one Editor

Several Claude sessions often work at once, one per feature, in one working tree with one open
Unity Editor, on the same 8 GB MacBook the game is tuned for. Git worktrees are not used: a
worktree is a second Unity project with its own import that the open Editor cannot drive.

- **The job queue.** Sessions drive the Editor only through `Tools/queue.py`: they submit steps
  (compile, play, call a trial, wait for its report) and one runner executes them in turn. A
  script change goes in *staged*: the session writes its copy outside `Assets/`, the queue
  compiles it offline at submit, applies it at the job's turn and rolls it back if the Editor
  compile fails. `Tools/editor.sh` is the file-based inbox the steps go through.
- **No edits during play mode.** Unity holds the switch to new code until play stops, so a script
  edited during someone's match would compile half-done under whoever stops it (`CLAUDE.md`,
  first cross-cutting rule; `Editor/ReloadHold.cs`).
- **Agent runs are silent.** Play started by an agent is muted (`Editor/AgentAudio.cs`), because
  the author works beside the Mac.
- **The session ledger.** A hook (`.claude/hooks/session_ledger.py`) records each session's edits
  and the paths its commands change; `Tools/session_commit.py` commits only that session's files,
  and in a file a peer also changed only that session's edits, through a private git index. It
  exists because a plain `git commit` once swept a peer's work into another session's commit.
  Jujutsu and GitButler were weighed on 2026-11-26 and not taken (no Git LFS; taking over HEAD).

## Licences

The repository is public, so nothing from outside goes in until its licence is checked and
written down, in the same change: fetched by `Tools/fetch_assets.py`, registered in
[`THIRD-PARTY.md`](../THIRD-PARTY.md), credited in the README. Art and audio must be CC0, (since
2026-11-24) CC BY or (since 2026-12-22, the game being free and never sold) CC BY-NC; Asset Store,
Fab, Mixamo, share-alike, no-derivatives and "free for personal use" assets are refused (`CLAUDE.md`, "Licences are not optional").

Instructions are not enforcement, so there is a backstop outside Claude:
`Tools/check_licences.py` re-checks every source page against the register and fails if any
image, model, font or sound under `Assets/` is in neither the register nor its by-name list of
what the project made itself, and CI runs it offline on every push to `main` and every pull
request (`.github/workflows/licences.yml`). A clean-clone simulation of one commit found the
register naming two flipbook images that had never been committed.

Pictures made with an image model are recorded in the same register; the list of what a player
sees is in [generated-content.md](generated-content.md).

## What went wrong along the way

Recorded in the notes, and the rule each one left behind:

- **Hand-written wait loops** waited out three-to-five-minute timeouts on compiles that take about
  ten seconds; `editor.sh compile`, `play` and `wait` replaced them all (`CLAUDE.md`, Commands).
- **A shared-index commit** mixed one session's files into another's: hence the ledger.
- **A clean clone could not be built** from what the register named: hence the CI check.
- **Home-made procedural art was rejected** by the author: a procedural deer, procedural tree
  crowns and synthesised music. The standing rule since is to look for a licence-clean
  third-party asset before writing a generator (`CLAUDE.md`).
- **Unity's AI Assistant relay** served one client at a time and was deprecated; it was dropped on
  2026-11-25 for the Unity CLI, and with five unused packages its removal took warm domain
  reloads from about 2.8 s to 1.7 s (`.claude/README.md`).
- **Area notes loaded twice** once Claude Code's own loader reached desktop sessions; the native
  loader was switched off and the hook kept.
- **Statics survive play sessions** (domain reload is off), so a trial that suspends the AI and
  does not clear it skews the next evaluation; trials must clear what they set (`CLAUDE.md`).
- **The Mac sleeping** stalls a long run, and a locked screen caps the player at 20 fps; long runs
  hold `caffeinate` and benchmarks are taken unlocked (`CLAUDE.md`).

## What this page does not claim

It says nothing about how good the game is or how it will be received. The measured numbers are in
[performance.md](performance.md) and [measurements.md](measurements.md); the scope is in its "Scope, honestly"; the open work is in the area notes.
