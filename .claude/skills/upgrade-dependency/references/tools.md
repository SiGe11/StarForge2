# Python, command-line tools, macOS

## Which Python runs what
| Interpreter | Runs | Moves with |
|---|---|---|
| `python3` (Homebrew) | the hooks on every tool call, `queue.py`, `session_commit.py`, most of `Tools/` | any `brew upgrade` |
| `Tools/py` (`Art/Source/toolsvenv`, on Homebrew's `python@3.15`) | whatever needs numpy or Pillow: packers, `diff_shots.py`, `analyse_burst.py`, `sound_judge.py`, the texture and audio makers | `Tools/requirements.txt` for the packages; its Python with `brew upgrade` (patches only) |
| `/usr/bin/python3` (Apple) | no numpy or Pillow script since 2026-12-23 | macOS and Command Line Tools |
| `Art/Source/soundjudge/venv` | CLAP (`sound_judge_clap.py`), pinned in `sound_judge.py` (`VENV_PINS`) | nothing; recreated by `setup` |
| Blender's own | `Tools/blender/` | Blender |

**The hooks fail without a message:** a Python that breaks them takes the Editor lock, the commit ledger and the area notes with it, in every session.

## Python
1. Read "What's New" of each version between: the *Removed* and *Porting* parts.
2. Before the switch, with the new one already installed beside (`/opt/homebrew/opt/python@3.X/bin/python3.X`): `python3 Tools/upgrade_check.py python <new interpreter>`: 0 do not compile, no new warnings. That is syntax only: a removed module shows when a script runs. On Apple's 3.9 one script, `fps_batch.py`, does not compile and need not.
3. After the switch, not beside an fps run:
   - `upgrade_check.py selftest`, `which_checks.py --selftest`, `fps_batch.py --selftest`, `queue.py selftest`, `check_licences.py --offline`, `session_commit.py status`;
   - each hook with a fake event, as `.claude/README.md` ("Test the hook") does it: a hook that prints nothing is broken, not quiet.
4. Never `pip install` into Homebrew's or Apple's Python to make something pass. A new need goes in a venv.
5. A script of ours that is named like a standard module hides it: `Tools/queue.py` hides `queue`, so `ThreadPoolExecutor` fails in anything run from `Tools/` (seen on 3.15.3).

6. When `python@3.15` goes from Homebrew, `Tools/py` says the environment is missing: raise the 3.15 in `Tools/py` and in the head of `Tools/requirements.txt`, make the hashes again, `Tools/py setup`.

**numpy, Pillow:** the new pins go in `Tools/requirements.txt` (the command is in its head), tried in a scratch environment first. Run every packer (`--out`) and texture or audio maker with the old and the new one into two scratch folders and compare pixels and samples, not bytes (a new encoder writes other bytes for the same picture, and an Ogg stream carries a random serial number). Look at Pillow's resize first: the step from 11.3 to 13 changed the order of its two passes for tall crops, ±1 in `hud_frame.png` (2026-12-23). `diff_shots.py` on one pair of folders must give the same numbers.

## ffmpeg, whisper.cpp, the sound venv
The `sound-judge` skill's hit rates belong to the versions they were measured with. After a change run `sound_judge.py numbers` on one known sound and `say` on one known voice line, old against new. If they differ, the rates are void until `sound_judge_eval.py` has run again. A broken venv is recreated from its pins (delete it only after the author's yes); a changed pin is an upgrade of its own.

## git, git-lfs, gh, uv
`git lfs version`, `git lfs status`, `git lfs ls-files | wc -l` the same as before; `session_commit.py commit --dry-run` on a small change; `gh auth status`. The CI action in `.github/workflows/licences.yml` is pinned by commit: take a new SHA from the release page, with its version in the comment, and watch the first run after the push.

## Homebrew
`brew outdated` first and `brew upgrade <one formula>`; a bare `brew upgrade` moves everything at once, Python included. `brew cleanup` deletes the version you would go back to.

## macOS, Command Line Tools
Not undoable: the author's own step. Afterwards `upgrade_check.py versions`, then: `Tools/py -c 'import numpy, PIL'` runs; the Editor opens and draws (Metal); the player starts and its signature verifies (`codesign --verify --deep --strict Builds/Quenchstone.app`); an fps pair, because the driver moved: old records no longer compare.

## Something not in this list
Follow the steps in SKILL.md. Then add it: a row in `TOOLS` in `Tools/upgrade_check.py`, `record` it, and two lines here on what to compare.
