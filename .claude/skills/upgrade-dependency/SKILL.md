---
name: upgrade-dependency
description: Upgrade anything Quenchstone depends on, to any version - the Unity Editor (patch, minor, LTS, major), a Unity package, the Unity CLI, Blender, Python and its packages, ffmpeg, whisper.cpp, git-lfs, macOS - or judge whether to. Use when the user says he upgraded or wants to upgrade or update one of them, asks what a new version brings or breaks, when a tool behaves differently after a brew, Hub or macOS update, or when `upgrade_check.py versions` shows one moved. Not for adding a new dependency (licence rules in CLAUDE.md) or vendored art.
---

# Upgrade a dependency

**An upgrade rarely fails loudly.** Unity 6.7 (2026-12-15) compiled clean, won its Quick 4/4 and had switched the physics engine off; it took a week to notice. A clean compile is where the checking starts: look for what changed *without* an error.

## Which one
| Upgrading | Read next |
|---|---|
| Unity Editor, URP or another Unity package, `com.unity.pipeline`, Unity CLI | [references/unity.md](references/unity.md) |
| Blender | [references/blender.md](references/blender.md) |
| Python, numpy, Pillow, ffmpeg, whisper.cpp, the sound venv, git, git-lfs, gh, uv, macOS | [references/tools.md](references/tools.md) |

`python3 Tools/upgrade_check.py versions` (1 s) compares every installed version with the one last settled (`Tools/versions.txt`). Run it first: it also shows what moved along unasked (`brew upgrade` moves Python under the hooks, a macOS update can move `/usr/bin/python3`).

## The steps, for all of them
1. **Say why and to what.** Is there a fix, a feature or an end of support behind it? "Newer" alone is a weak reason; "stay" is a valid answer. Prefer a stable or LTS release with a patch or two behind it; alphas and betas only to look, never on this tree.
2. **Read before touching.** The vendor's release notes and upgrade guide for *every* version between the old and the new, from the web and not from memory. For each breaking change: grep the project, note hit or no hit. Look in the known issues for macOS, Apple silicon and Metal. Search the version with "broke" or "stopped working". Show the author 3-5 findings with links and what each means here.
3. **Ask once** (`AskUserQuestion`, while `Tools/presence.py` says HERE; else hold it, CLAUDE.md, Definition of done 4) before any download, install, removal or account link, with version, source and size. If he already upgraded it himself, go on at step 5 and take the old side from git.
4. **Record the old side while it still runs:** the output the new version will be compared with (each reference says which), and how to go back. Keep the old version installed until step 8.
5. **Upgrade one thing.** Never two together, never with a feature: a difference must have one possible cause. Packages that the tool forces along are part of it; optional ones come after, one at a time.
6. **Read what it rewrote before fixing anything**, then commit the tool's own changes alone. Your fixes are a second commit.
7. **Check in this order:** it runs; warnings and deprecations (next version's errors); old output against new; then the named checks of the reference. A check that needed no running part of the tool proves nothing about it: name what was not exercised.
8. **Settle it:** version strings in docs, skills and tools; a new trap goes in the area `CLAUDE.md` (rule, reason, check) and as a row in the reference's table here; measured results in `docs/measurements.md`; `python3 Tools/upgrade_check.py record <name>`; real leftovers in the backlog (`backlog` skill). Then `/checkpoint`. Removing the old version is the author's card.

**Stop and go back** when a named check fails and the cause is not found in the session, or a must-have has no replacement. Say so and leave the project on the old version; half-upgraded is the worst state in a tree that several sessions share.

**Shared Mac:** an Editor or Blender upgrade hits every session. Read the RUNNING lines first; Unity needs all of them ended or paused. Put `touches: ProjectSettings, Packages, all materials` (or what applies) in your own line.

## Report
Old and new version; what the notes said that concerns us; what changed silently; each check with its number and the old number; what was not checked; how to go back.
