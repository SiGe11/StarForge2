# Unity: Editor, packages, CLI

## How big is it
| Step | Example | Expect |
|---|---|---|
| Patch | 6000.7.1 -> 6000.7.2 | sections 1-6, short: the checks marked P |
| Minor or LTS | 6000.7 -> 6000.8 | everything here |
| Major | 6000.x -> 7000.x | a project of its own: backlog item first (`backlog.py show 72` has the Unity 7 plan), the author's cards on what it takes away |

One minor or major step at a time (Unity's own advice); with several between, still read each guide.

## 1. Read
Every docs page has a plain text copy: add `.md`. `curl -sL https://docs.unity.com/en-us/engine/<6000.8>/manual/<page>.md`
- `upgrade-guides` lists the guides (`upgrade-guides/upgrade-guide-unity67`, ...); `whats-new`; `render-pipelines/universal-render-pipeline/introduction/installing-and-configuring-urp/upgrade-guides` for URP.
- Release notes with known issues: `https://unity.com/releases/editor/whats-new/<full version>`. `unity releases --stream lts --limit 5` lists versions.
- Grep each removed or renamed API in `Assets/StarForge` before the upgrade. Project Auditor's Upgrade tab does the same with a target version (needs the Project Auditor Rules package).
- Read with extra care what this project leans on: URP (own shaders, renderer features, SSAO, upscaler), NavMesh, physics, UI Toolkit themes, shader variants, Mono, serialization, Input System, Metal.

**Code that reaches into Unity's internals by reflection breaks without a compile error:** `GameWorld` (`NavMeshSurface`), `ShaderWarmup`, `EditorThrottle`, `AudioMixerBuilder`, `ResolutionTrials`. Find them all: `git grep -nE 'NonPublic|GetType\("UnityEditor' -- 'Assets/StarForge/*.cs'`.

## 2. Before (old Editor still open)
- **The tree must be clean under `Assets/`, `Packages/` and `ProjectSettings/`.** The upgrade rewrites hundreds of materials and `.meta` files, and a peer's uncommitted edits can't be told from it afterwards. Peers commit first; no session works on.
- `python3 Tools/upgrade_check.py unity`: 0 failed, or know why.
- Old player: build HEAD if `Builds/Quenchstone.app` is not of it, then `mkdir -p Builds/upgrade-old && cp -Rc Builds/Quenchstone.app Builds/upgrade-old/` (a clone, no space). It is the old half of the fps pair and of any "was it always like that?".
- Pictures: `ModelSheet.SheetA` and `SheetB` (edit mode, ~4 s each), and a quick gallery (`measure-performance`).
- Note the commit: `OLD=$(git rev-parse HEAD)`.

## 3. Install and open
All upgrades so far were made by the author in Unity Hub; the CLI route is from its help (1.4.0) and untried here.
- `unity editors upgrade <version> --dry-run` shows the newest patch; `unity install <version> --dry-run` the size. Same modules as the old Editor (`unity editors --format json`). Check free disk first. Keep the old Editor: no `--replace`.
- An Editor window (`editor-queue` skill), nothing playing, then `unity close /Users/sige/starforge` (refuses when a scene is unsaved: ask, never `--force`).
- Open with the new version in Hub, or `unity projects upgrade --to <version> --no-cloud`. Without `--no-cloud` a step to 6.7 or later may link a Unity Cloud project, which is the author's decision.
- If Unity offers to rewrite obsolete scripts, decline and fix them yourself: the rewrite goes straight into `Assets/`.
- Compile errors open Safe Mode: `unity status` shows them. The first import takes minutes, and so does the first player build.

## 4. Read what it rewrote, before any fix
```bash
python3 Tools/upgrade_check.py changed "$OLD"
```
It lists settings values that **changed or vanished** and materials that **lost a keyword**, and only counts new ones (260 files of the 6.7 upgrade come out as 36 lines, the lost physics engine among them). Explain every line, or look it up. Then:
- `python3 Tools/upgrade_check.py unity`: 0 failed except version strings (step 6). Its log lines count only after the new Editor, and later the new player, have started once.
- `git diff --stat "$OLD"` for files of a kind you did not expect; new files under `ProjectSettings/` are committed too.
- Commit this alone (`/checkpoint`): "Unity <version>: project version, packages, upgrader changes".

## 5. Fix and check
Compile first (a queue job). Then obsolete-API warnings, staged as always. Then Build steps 0-4 if a generator, URP or a material format changed; read `git diff` on what they write. Then:

| Check | Shows | P |
|---|---|---|
| `GroundLook.Run` + `Report` (play) | physics works: dead riflemen tilt 85-100 degrees, 0 without an engine | P |
| a player Quick (`queue.py player-eval quick`) | builds, runs, AI and rules; needs no physics, so it does not show it missing | P |
| `ReloadHold.State` reads 1, `EditorThrottle.State` reads NoThrottling | per-machine Editor settings and their reflection survived | P |
| `ModelSheet.SheetC`, then `Tools/py Tools/diff_shots.py <a> <c> --group` | light, shaders and materials against the old Editor (old against old is 0 except half-built) | P |
| `BugTrials.MapSweepCover` (play, ~2.5 min, once) | NavMesh, terrain and generation: 200 seeds, target all zeros | |
| console and player log: `not found: NavMesh rebuilds stay asynchronous` absent | `GameWorld`'s reach into the NavMesh package | |
| `SeasonTrials.SaveFile` (edit mode) | saves and serialization: 0 failed | |
| `MenuTrials.Walk` + `WalkReport`, `BugTrials.Cards` | UI Toolkit layout and theme | |
| `CameraKeyTrials.Run` | input | |
| release build (`StarForge/Build macOS Player`), then a copy with `-sfbench 20 -sfmute` | hardened signing still runs | |
| Build step 5 after a played match with fights and Mechs | shader variants of the new pipeline, else the player hitches | |
| gallery old against new, and an fps pair old player against new, alternating (`measure-performance`; full screen, so on his word or in the monthly run; before it `Tools/quiet_cost.py`, old player against new) | look and cost. Bar: 33 fps | |
| an Editor Full, once, at the end | minor or major only | |

`which_checks.py <changed paths>` adds what the fixes need. Level 4: `reviewer` on your fixes, not on Unity's own rewrite.

## 6. Settle
- Version strings: `upgrade_check.py unity` lists the stale ones (docs, skills, tools, the engine line in `Scripts/Game/CLAUDE.md`). Records in `docs/measurements.md` and the backlog keep the version they were taken on.
- Say in `docs/measurements.md` which baselines are older than this engine. Compare fps only within one engine; re-taking baselines is the author's card.
- `Tools/offline_compile.py` takes the *last* installed Editor by name: with two installed it may be the wrong one (`6000.10` sorts before `6000.7`, a 7000 beta after both). `upgrade_check.py unity` fails on that.
- `upgrade_check.py record unity` and the packages that moved.

**Going back:** `git revert` the upgrade commits (after the author's yes), open with the old Editor, let the Library import again. Before the commit, ask him: undoing files in bulk is denied to agents.

## What past upgrades broke
| Upgrade | Silent change | Seen by |
|---|---|---|
| 6.6 -> 6.7 | `m_CurrentBackendId` in `DynamicsManager.asset` set to a placeholder: no body moves, no ray hits the ground, no error. Set it back to 4072204805 (PhysX), restart the Editor. [Others had it on 6.3](https://discussions.unity.com/t/physics-stopped-working-in-unity-6-3/1718320) | `upgrade_check.py unity`, `GroundLook.Run` |
| 6.6 -> 6.7 | URP reads the upscaler and SSAO from new places; the old fields stay and do nothing | `Editor/CLAUDE.md` (URP quirks), `ResolutionTrials.Options` |
| 6.6 -> 6.7 | `_EMISSION` stripped from materials whose GI flag is not `RealtimeDirectEmission` | `changed`, `unity` |
| 6.6 -> 6.7 | hundreds of new analyzer warnings buried the real ones | read the console by code, count each |
| 6.6 -> 6.7 | build profiles of a project linked to Unity Cloud send diagnostic data by default ([guide](https://docs.unity.com/en-us/engine/6000.7/manual/upgrade-guides/upgrade-guide-unity67)) | ours is linked: open with the author |

**Unity 7, known on 2026-12-23** ([beta coverage](https://indietooling.com/posts/unity-7-beta-mono-intel-mac), read the official guide when it is out): Mono is gone, and this project's rule is Mono on both platforms; Intel Macs are dropped; URP's lit shaders divide by pi, so lights look about three times darker until converted, and our own shaders need checking by hand; 7.0 is not an LTS.

## A package alone
`unity command package list`, `package add <name>@<version>` with `--dry-run` first, or edit `Packages/manifest.json` and resolve in a window (`editor.sh call UnityEditor.PackageManager.Client.Resolve`; a refresh does not). Read the package's changelog. URP, uGUI and Input System are tied to the Editor's version. After `com.unity.ai.navigation`: the NavMesh rows above.

## Unity CLI and `com.unity.pipeline`
Two halves of one connection; upgrade them one after the other. `unity self-update --check`, `--changelog`, and `--rollback` to go back; `unity pipeline list-versions` for the package. Then:
- `unity status`, `unity command script eval '1+1'`, `unity command console get --level error`, one `capture`;
- the names that `.claude/hooks/editor_lock.py` matches (`unity command script`, `editor.playmode`) still exist: `unity command --query playmode`. A renamed command walks past the lock.
- commands quoted in CLAUDE.md and the skills still parse.
`Tools/editor.sh` does not need either: it is the way in while they are broken.
