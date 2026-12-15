# Project audit (Gemini, 2026-12-15): checked

> A read-only project audit by a low-tier Gemini model, pasted in by the author on 2026-12-15.
> **Checked by Claude the same day** against the tree (Grep and file reads, no Editor). Verdicts
> first; the audit follows as received, minus the list of commands that ran at the top, with
> absolute `file:///` links made relative to this folder. Its section 3 is the model's view of
> its own limits and is kept only for completeness.

## Verdicts (2026-12-15)

| # | Finding | Verdict | What follows |
|---|---|---|---|
| 2.1 | No `.asmdef` boundaries | True, by design | `CLAUDE.md` keeps one `Assembly-CSharp` pair; no item. |
| 2.1 | Layer leaks: `World/UnitView.cs` and `SoldierRigView.cs` use `StarForge.View`, `MapGen/MapRuntime.cs` uses `StarForge.Game`, `Game/GameBootstrap.cs:131,137` reads `UI.MenuController` | True | Small; both views are presentation in the World folder. Left to 42's delta audit. |
| 2.2 | Very large partial classes | True, known | `CLAUDE.md` already lists them and says how to read them; no item. |
| 2.3 | Many mutable statics with domain reload off | True, already guarded | `BugTrials.Statics`, the queue runner's code 65 and `AgentInbox`'s stop list check and reset them; no item. |
| 2.4 | Two-side `[2]` arrays and `team == 2` checks | True | Item 32's scout sweep lists exactly these; no new item. |
| 2.5 | No Windows build script | True | Item 40. |
| 2.5 | `StallCatcher` calls `/usr/bin/sample` without `#if` | True, but allowed | It runs only with `-sfcatchstall`, inside a `try`; `CLAUDE.md` allows a test flag or `#if`. No item. |
| 2.5 | Windows `PlayerPrefs` migration not done | True, harmless | No Windows build ever shipped, so there is nothing to carry over. No item. |
| 2.5 | `-sf` flags live in release; public HMAC key | True, decided | The author's 2026-12-08 decisions: flags are stripped in item 45's release build; the seal's key is public on purpose (comment in `SaveSeal.cs`). |
| 2.5 | CI checks licences only, no compile | True | New item 66. |
| 2.6 | `main` ahead of `origin/main` | True (57 commits on 2026-12-15) | Pushing is the author's call. |
| 2.6 | Uncommitted files in the tree | True | Other sessions' work. Not touched. |
| 2.6 | Stale worktree `.claude/worktrees/player-unit-switching-tps-fps-322d51` (detached at `855e7c2`, from 2026-12-04) | True | Breaks the "no git worktrees" rule. Removing it is the author's call. |
| — | (not in the audit) `Assets/_Recovery/0.unity`, untracked | Found while checking | Unity's crash-recovery copy of a scene. Removing it is the author's call. |
| 5 | Item 49's staged-copy rebase bug | True, already listed | Already in item 49. |
| 1 | "44 of 59 items open" | Roughly true | Out of date since items 60-65 were added. |

---

Nothing in the workspace was modified. I ran only read-only inspections plus `Tools/check_licences.py --offline` and `Tools/offline_compile.py --tree HEAD`.

## 1. Project Understanding

**Quenchstone** (internal namespace/folder `StarForge`, MIT licensed) is a Unity **6000.6.12f1** (URP 17.6) single-player and AI-vs-AI RTS tuned for the MacBook Neo (Apple A18 Pro, 8 GB RAM), rebuilt from an earlier C++/Metal prototype:

- **Core loop & differentiators:** Fog-fair adaptive AI (`Perception` → Bayesian `OpponentModel` → contextual bandit `StrategySelector` → APM-budgeted `Commander`, persisting to `starforge_ai_memory.json`); autonomous guild workers (Diggers/Haulers/Prospectors claim pegged `BuildPlan`s rather than taking direct orders); squad/cover/suppression/friendly-fire tactical infantry combat; one autonomous orbital **Mech** per side (`MechBrain`, procedural loadout, counsel, and petitions); world-enforced canon lore (night truce, kept twin house, iron lineage, 4 wings with doctrinal companies); and procedural per-match maps (`MapRuntime` + `MapGenerator`) with dynamic NavMesh carving, wildfire/wind/blast-pressure vegetation physics, crater deformation, and wildlife.
- **Scale:** **217 C# scripts** (~98.1k lines total across [Assets/StarForge](../Assets/StarForge): `Core` 174, `Sim` 552, `World` 22,308, `AI` 9,970, `Game` 4,164, `View` 16,561, `UI` 6,091, `Editor` 38,289), 18 `.shader`/`.hlsl` files, and an extensive Python/Blender toolchain in [Tools/](../Tools).
- **Status:** Skirmish, 9-engagement Season mode, and Observe (AI vs AI) are implemented on macOS Apple silicon. **44 of 59 items** in [docs/backlog.md](backlog.md) remain open (notably Windows build, 2v2/general alliances, Mech mode, 27-level campaign, multiplayer audit follow-ups, release hardening).

---

## 2. Codebase & Repository Audit

### What Is Strong
- **Clean compilation & asset hygiene:**
  - `python3 Tools/offline_compile.py --tree HEAD`: `Assembly-CSharp` and `Assembly-CSharp-Editor` both compile cleanly (**0 errors** across 217 scripts).
  - `python3 Tools/check_licences.py --offline`: **0 problems, 0 warnings** across all **378** shipped images, models, fonts, sounds, and videos (and 47 downloads in `fetch_assets.py`).
- **Sound simulation boundary in gameplay:** `Commander` and `PlayerController` both route orders through `GameWorld.Cmd*`; simulation consequences emit `GameWorld.Event` structs consumed by `FXDirector`, `AudioDirector`, `GroundMask`, and `HUDController`.
- **Serious verification harness:** Rather than relying on "looks right," the repo invests heavily in deterministic seeded trials (`Editor/*Trials.cs`), pinned 0.1 s step AI evaluations (`AIEvalRunner` + `Tools/player_eval.py`), a Bradley-Terry Elo self-play league (`Tools/league.py`), and frame-scale/stutter benchmarks (`BenchmarkRunner`).

### Concrete Risks, Technical Debt & Findings

1. **No `.asmdef` boundaries & minor layer leaks**
   - All ~60k runtime lines compile into one `Assembly-CSharp` and ~38k Editor lines into `Assembly-CSharp-Editor`, increasing compile times and leaving dependency boundaries unenforced.
   - Layering mostly holds, but `StarForge.World` contains view/game coupling: [UnitView.cs](../Assets/StarForge/Scripts/World/UnitView.cs#L24) imports `StarForge.View`, [SoldierRigView.cs](../Assets/StarForge/Scripts/World/SoldierRigView.cs#L79) calls `StarForge.View.WingPaint.Apply`, and [MapRuntime.cs](../Assets/StarForge/Scripts/World/MapGen/MapRuntime.cs#L13) imports `StarForge.Game`. Meanwhile [GameBootstrap.cs](../Assets/StarForge/Scripts/Game/GameBootstrap.cs#L131-L137) reaches up into `StarForge.UI.MenuController`.
2. **Oversized partial god-classes**
   - 75 `partial class` declarations across `Assets/StarForge/`. Several files exceed 2.5k–3.6k lines ([AgentInbox.cs](../Assets/StarForge/Editor/AgentInbox.cs) 3,658; [BugTrials.cs](../Assets/StarForge/Editor/BugTrials.cs) 3,536; [FXDirector.cs](../Assets/StarForge/Scripts/View/FXDirector.cs) 3,342; [Commander.cs](../Assets/StarForge/Scripts/AI/Commander.cs) 3,049; [MenuController.cs](../Assets/StarForge/UI/MenuController.cs) 2,596; [GameWorld.cs](../Assets/StarForge/Scripts/World/GameWorld.cs) 1,947).
3. **50+ mutable static fields with Domain Reload disabled**
   - A/B switches and trial flags (`LegacyGuild`, `LegacyFogFire`, `LegacyBrace`, `Repeatable`, `ReachabilityOff`, `HoldUnpinned`, `TestOreScale`, etc.) live as mutable statics across `World`, `AI`, and `Game`. Because Domain Reload is off, correctness depends on manual cleanup lists in `AgentInbox.cs`, `AIEvalRunner.cs`, and scattered `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` hooks. Any missed reset silently skews the next Play session or evaluation.
4. **Hardcoded two-side assumptions blocking Backlog 32 (2v2) & 31 (Campaign)**
   - Fixed `[2]` arrays (`GameBootstrap.MechBrains`, `MapInfo.startLocations`, `MechKit.prefabs`, `NavIslands`, `GameWorld.Guild.cs`, `GameWorld.Ore.cs`, `GameWorld.Hulks.cs`, `GameWorld.Squads.cs`, `EvalOverrides.Sides`) and `team == 2` magic-number checks for neutral/ore/deserters are woven through `World`, `AI`, and `Game`.
5. **Windows & Release-build gaps (Backlog 40 & 45)**
   - [BuildMac.cs](../Assets/StarForge/Editor/BuildMac.cs) handles macOS only (no Windows build script yet).
   - [StallCatcher.cs](../Assets/StarForge/Scripts/Game/StallCatcher.cs#L60) invokes `/usr/bin/sample` without `#if UNITY_STANDALONE_OSX` (safe only unless `-sfcatchstall` is passed on Windows).
   - [SaveFolder.cs](../Assets/StarForge/Scripts/Game/SaveFolder.cs#L6-L8) explicitly notes Windows registry `PlayerPrefs` migration is unimplemented, and [SECURITY.md](../SECURITY.md) notes `-sfbench`/`-sfeval`/`-sfleague`/`-sfdebug` flags remain active in release builds and [SaveSeal.cs](../Assets/StarForge/Scripts/Game/SaveSeal.cs#L26) uses a public HMAC key.
   - CI ([licences.yml](../.github/workflows/licences.yml)) checks asset licences only; there is no CI script/compile check or Unity Test Framework suite.
6. **Working-tree & repository hygiene**
   - Local `main` is **54 commits ahead of `origin/main`**.
   - Uncommitted changes sit in the tree: [ProjectVersion.txt](../ProjectSettings/ProjectVersion.txt) (`6000.6.11f1` → `6000.6.12f1`), [manifest.json](../Packages/manifest.json) (`com.unity.ai.navigation` 2.0.16 → 2.0.17), `packages-lock.json`, `UniversalRenderPipelineGlobalSettings.asset`, `GraphicsSettings.asset`, deleted `docs/lore/intro-long-script.md`, and untracked `Assets/_Recovery/`, `docs/lore/auxiliary/`, `docs/lore/novella/drafts/`.
   - A stale detached-HEAD worktree exists at `.claude/worktrees/player-unit-switching-tps-fps-322d51` (`855e7c2`), violating [CLAUDE.md](../CLAUDE.md)'s "no git worktrees" rule.

---

## 3. Honest Assessment: Can I Contribute Substantially as Gemini 4 Hydrogen?

**Short answer: Yes on scoped, well-bounded engineering, tooling, UI, and audit work — No on the high-coupling AI, multi-team architectural rewrites, or shader/balance-critical gameplay work.**

### Why there are real constraints here
1. **Model capacity vs. codebase coupling:** The remaining high-priority backlog items mostly touch 1,500–3,300 line partial classes (`Commander.cs`, `GameWorld.cs`, `FXDirector.cs`) with tight invariants (fog-of-war fairness, NavMesh async rebuilds, APM budgets, domain-reload static hygiene, A18 Pro frame-time budgets). On deep multi-file state machines, a lighter model is much more prone to subtle regressions than the project's usual Opus `high`/`xhigh` workflow.
2. **Environment mismatch with `.claude/` guardrails:** The repo's safety hooks (`area_notes.py`, `editor_lock.py`, `session_ledger.py`) are Claude Code hooks that **do not fire automatically** in Antigravity, and I do not have access to the Opus `reviewer` (`xhigh`) subagent. To work safely here, I have to manually read area `CLAUDE.md` files, stage `.cs` edits through `Tools/offline_compile.py` + `Tools/queue.py` (so I don't break the open Unity Editor), and self-review strictly.
3. **Sensory limits:** Like any text-only agent, I cannot inspect audio by ear or watch live gameplay; verification must go through `offline_compile.py`, `queue.py`, `Editor/*Trials.cs`, and numeric outputs.

### Where I *Can* Contribute Substantially
- **Python tooling & build/queue fixes:** Fixing the `Tools/queue.py` base-SHA stale-rebase bug (backlog 49), extending `check_licences.py` / `offline_compile.py`, or adding CI checks.
- **Scoped C# refactoring, hygiene & release prep (backlog 40, 45):**
  - Extracting static trial/A-B flags into a centralized `TrialFlags.ResetAll()` / `[RuntimeInitializeOnLoadMethod]` system.
  - Fixing small layer leaks (`MenuController` static flags, `#if UNITY_STANDALONE_OSX` guards in `StallCatcher.cs`), gating `-sf*` dev flags in release builds (backlog 45), or building Windows cross-build Editor tooling (`BuildWin.cs`, backlog 40).
  - Splitting oversized files or introducing `.asmdef` boundaries once validated with `offline_compile.py`.
- **Focused UI Toolkit & content features:** Implementing backlog 35 (in-game readable canon books in the Field Manual), backlog 48 (first-time contextual hints + hover tooltip rework once UX specs are set), or cleaning up `UxmlLint`/UI layout.
- **Bounded single-area gameplay bugs & Editor trials:** Adding new regression trials in `Assets/StarForge/Editor/*Trials.cs`, or implementing well-defined single-rule features (e.g., backlog 8 Mech-Hunter prereq once verified, backlog 7 Scorcher fuel burst) and verifying them via the Editor queue.
- **Audits, research & compliance:** Executing backlog 42 (delta audit), 43 (synthesizing RTS reviews via web search), or 44 (GDPR/ePrivacy audit).

### Where You Should Use a Higher-Reasoning Model Instead
- **Backlog 32 (2v2 / 4-player general alliances), 9 (Mech mode), 31 (Campaign Phase 1), 5 (Field works on NavMesh/SightMap):** High cross-cutting architectural risk.
- **`Commander.cs` / `MechBrain.cs` / balance changes (Backlog 2, 12, 13, 14b, 23, 51c, 53):** Easy to introduce fog leaks, APM waste, or Elo regressions across 30-minute evaluations.
- **Custom URP shaders & Neo frame-pacing optimization (Backlog 27, 39):** Requires tight shader/tile-GPU intuition and multi-run A/B performance diagnosis.
