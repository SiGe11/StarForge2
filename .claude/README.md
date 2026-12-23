# Claude Code setup for StarForge

For the humans maintaining it. Claude reads `CLAUDE.md`, the area notes, the skills and the agents; nothing loads this file.

```
CLAUDE.md                          always loaded (every session and subagent): cross-cutting rules
Assets/StarForge/**/CLAUDE.md,     area notes: rules + measured targets per area; the first time a tool call
Tools/**/CLAUDE.md                   touches the area a short file is injected whole, a long one as an index
.claude/
  settings.json                    hooks, read-denies, git deny/ask rules, Bash output cap,
                                     claudeMdExcludes (native area-note loading off: the hook is the one loader)
  hooks/area_notes.py              area-note injector, state per session *and* per subagent
  hooks/session_ledger.py          per-session ledger of edits and Bash-changed paths (.git/sf_ledger/),
                                     read by Tools/session_commit.py to commit one session's work only
  hooks/editor_lock.py             refuses Editor commands outside the job queue or a window, .cs writes while a
                                     job runs, and git commands that slip past the deny/ask rules
  agents/scout.md                  read-only investigator (Sonnet)
  agents/reviewer.md               read-only adversarial reviewer (Opus)
  skills/verify-change/            levels, check per area, Editor-slot protocol (+ new-trial.md)
  skills/measure-performance/      player benchmark, burst, gallery, AI evaluation
  skills/checkpoint/               every commit: this session's files only
  skills/blender-scripting/        bpy for Tools/blender: 5.3 API table, headless pitfalls, trusting a check
                                     (references/ are MIT text from outside: THIRD-PARTY.md)
  skills/backlog/                  docs/backlog.md: read an item, add one, its prompt, model and effort,
                                     dependencies, side by side, garden; Tools/backlog.py reads both files
  skills/pm-session/               "what next": which backlog items to hand the author, with their prompts
  skills/editor-queue/             the one shared Editor through Tools/queue.py: jobs, staged .cs, windows, codes
  skills/lore/                     which lore file and section to read before any player-facing text
  skills/gemini/                   images and small questions through Google Gemini
  skills/sound-judge/              is this sound what it should be: CLAP, whisper.cpp, spectrograms, hit rates
  skills/upgrade-dependency/       a new Unity, package, CLI, Blender, Python or tool version: steps and silent traps
                                     (Tools/upgrade_check.py, Tools/versions.txt)
.github/workflows/licences.yml     CI: offline licence check on every push to main and every PR
```
Outside the repo: the Unity CLI (`~/.unity/bin/unity`, `unity self-update`) drives the open Editor through the `com.unity.pipeline` package; its MCP server is registered at user scope as `unity-editor-mcp` in `~/.claude.json`. The Blender Lab MCP comes from a Claude Desktop extension.
Auto-memory (`~/.claude/projects/-Users-sige-starforge/memory/`) holds session state such as feature progress. It reaches the main conversation only, never a subagent, so no rule may live only there.

## Why it is shaped like this
- **Parallelism is at the session level, not inside one.** The user runs several sessions, one per feature, in one working tree with one Unity Editor. A `.cs` write recompiles under every session's play mode, so within a session one agent writes and subagents only read. That is why there are no gameplay, Unity, UI, QA or performance *implementer* agents. The domain knowledge such agents would carry already lives in the area notes, which reach any agent that touches the area.
- **Two agents, each earning its keep.** `scout` keeps wide reads out of the main context, and unlike built-in Explore it loads `CLAUDE.md` (grep-first discipline, invariants). `reviewer` gives a fresh, skeptical context, checks StarForge's own failure lenses, and returns file:line findings tied to the check that would expose each.
- **Skills hold procedures**, loaded on demand: `verify-change` (correctness in the Editor), `measure-performance` (fps and evaluation), `checkpoint` (path-scoped commits).
- **The Editor is driven from Bash, two ways.** `Tools/editor.sh` (file inbox) needs nothing but compiling Editor scripts; the Unity CLI (`unity command script eval`, ~0.6 s) runs C# in the live Editor. The AI Assistant package's MCP relay was dropped on 2026-11-25: Unity deprecated it, it ran one relay per session and served only one client, and the package with its generators made up ~30 of the 133 compiled assemblies. Its removal, with five unused packages, took warm domain reloads from ~2.8 s to ~1.7 s.
- **Commits come from a ledger, not from the shared index.** Every session writes into one working tree, and a plain `git commit` once swept a peer's round into another's commit. The ledger hook records each session's Edit/Write edits exactly (replayable onto HEAD for a file peers also changed) and the paths each Bash call changed (with the call's length, since a peer's change in the same seconds is caught too). `Tools/session_commit.py` builds the commit in a private index, compiles it offline and moves the branch with a guard. It is plain git underneath, so LFS and GitHub are unchanged. Chosen over Jujutsu (no Git LFS) and GitButler (one branch per session in one folder, but it takes over HEAD, sees only Edit/Write, and its LFS fixes were weeks old) on 2026-11-26; revisit GitButler once its LFS support has held for a few releases. Test the hook and the tool with `python3 Tools/session_commit.py selftest` (a temp repo with two sessions, a shared file, a generator, LFS).
- **No git worktrees.** A worktree is a second Unity project with its own `Library` to import, and the open Editor cannot drive it. Isolation comes from path-scoped commits and the deny/ask rules instead.
- **No Agent Teams.** They are experimental, and while on they turn named subagents into teammates writing the same tree. Cross-session `SendMessage` already covers coordination between the user's sessions.
- **Skills from outside are audited, cut to what fits, and vendored** (2026-12-10, the user's request): Blender skills from GitHub were read against the pipeline and their API claims probed on the local Blender 5.3 (43 of 43 held). Kept: EL4CTEO/blender-skills' 4.x-to-5.3 API table and aaddrick/scripting-blender-scenes' headless pitfalls and check discipline, under our own `blender-scripting` SKILL.md that puts `Tools/blender/CLAUDE.md` first. Left out: their Unity FBX presets (`bake_space_transform`, applied scale, PBR maps) and Rigify, which contradict the contract; the rest of those suites (hair, cloth, weather, video, render looks); repositories with no licence (6xvl/blender-skill, AndreiFlau/blender-mcp-skill, CatDarkGame/claude-skill-unity-urp); 94-skill packs of stubs (arjun988). No community Unity skill was taken: they repeat general Unity knowledge (Nice-Wolf-Studio, JulianKerignard), target mobile field operations (tianzhiying/Unity-perf), ship their own Claude and git hooks (iabloko) or a second Editor driver (Besty0728/Unity-Skills). Unity's official plugin is installed at user scope and updated there, so nothing of it is copied in; `CLAUDE.md` says which of its skills fit and that the queue rules win over its Editor-driving advice. Before taking another: a licence file, a gap the area notes do not cover, no clash with the contract or the queue. A second pass the same day went through all 33 official skills: the frame-advance, console, unfocused-throttling and run-in-background checks of `unity-cli`'s play-mode loop were already ours (`editor.sh play`, `BugTrial.Wait`, verify-change step 4, NoThrottling, `runInBackground` 1); its CLI profiler commands were not, so they were tried on a live match and written into `measure-performance`. Its recipes are not copied: they name flags our `com.unity.pipeline` 1.0.1 spells differently (`--save_path` where ours takes `output-path`). `craft-game-floors` (art direction, lighting, look scorecard) is reference for the realism round, no procedure; TextMeshPro, Audio Mixer, 2D, ads, IAP, web and Vivox skills do not apply (the project uses none of them); `localization` waits for a translation; Project Auditor needs a package we left out.
- **The licence rule has a backstop outside Claude.** Instructions are not enforcement, and the repository is public. CI runs `check_licences.py --offline` on exactly what was pushed (paths only, so LFS content is not fetched). A clean-clone simulation of `21713ac` found the committed register naming two flipbook PNGs that were never committed.
- **Area-note hook state is keyed on session_id + agent_id.** A subagent's tool calls carry the parent's `session_id`. Keyed on that alone, a subagent never got notes the parent already had (and a subagent's first touch hid them from the parent).
- **Long area files go out as an index, not whole** (2026-12-23). In chunks of 9,000 characters, two a tool call, World arrived complete in 2 of the 10 sessions that touched it and View in 2 of 12, and a first touch of `SF_Tree.shader` queued 35 chunks (~59k tokens). The index lists every section and paragraph (AI has two sections, Shaders none) with its line, size and lead, and names the paragraphs that mention the touched file; it takes 1-3 hook calls. Looked (2026-12-23): Claude Code's docs, `additionalContext` capped at 10,000 characters (https://code.claude.com/docs/en/hooks) and a CLAUDE.md best under 200 lines (https://code.claude.com/docs/en/memory): used.

## Using it
- Ask normally; the session implements. For "how does X work" or "what would adding Y touch", it should send `scout` (or ask for it: "use the scout agent").
- Before a gameplay, AI, View, shader or generator change is reported done, the session runs `verify-change` (named check, numbers against the area-note target) and then `reviewer` (pass `effort: "xhigh"` for AI or World changes; the agent's own default is `high`). Ask for either by name at any time.
- `/checkpoint [subject]` commits only this session's files with their `.meta` and lists the peers' files it left alone.
- New or edited agent definitions load at session start: open a new session after changing `.claude/agents/`. Skills reload live.

## Maintaining it
- **A new lesson** goes in the area `CLAUDE.md` it belongs to (rule + one-clause reason + target), not here and not in an agent.
- **A new skill** only after a workflow has been done by hand twice and needed re-explaining (candidates: adding a unit type, adding a Mech part). Capture the touch-point list `scout` produced then.
- **A new agent** only for a distinct read-only role with its own context needs. Never an implementer while one Editor is shared.
- **Audit every few weeks:** `/doctor prompt-audit` in a terminal `claude` session (duplicates and contradictions across CLAUDE.md, rules, skills, agents); check that descriptions still trigger, that the reviewer's lenses match the area notes, and that the `verify-change` table names checks that still exist (`grep -n "public static string" Assets/StarForge/Editor/*.cs`).
- **Test the hook after editing it** (it runs on every tool call of every session and fails silently): pipe a fake event in, once without and once with `agent_id`, and expect notes both times:
  a short area (Mech, Campaign) comes whole, a long one as an index:
  `echo '{"session_id":"t","hook_event_name":"PreToolUse","tool_name":"Read","tool_input":{"file_path":"Assets/StarForge/Scripts/Game/GameBootstrap.cs"}}' | CLAUDE_PROJECT_DIR=$PWD python3 .claude/hooks/area_notes.py`, then the same with `"agent_id":"x"`; then `rm Temp/sf_area_notes_t*`.

## Known limits
- Bash deny/ask rules match the command as written, so `git -C . reset --hard` and `git push origin main --force` passed the deny rules; `editor_lock.py` refuses those forms since 2026-12-23. What a script or `python -c` runs is still not looked into; `CLAUDE.md` states the rule.
- `checkout`/`restore` of a single file prompts too (the Blender notes restore FBXs that way): approve it when it is the session's own file.
- Unverified: if a subagent's own compaction fires `PostCompact` without `agent_id`, the hook resets the parent's state instead. The cost is notes sent twice, never lost. To check, log the stdin keys on `PostCompact` while a long subagent compacts.
- A `SessionStart` (startup, clear, compact, and apparently a working-directory change in the desktop app) resets the injected-notes state, so the next touch re-injects an area's notes or index (1-3 hook calls).
