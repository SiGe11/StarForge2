---
name: checkpoint
description: How to commit in the shared StarForge working tree - this session's files only, explicit paths with their .meta and LFS files, peers' work untouched, after verification and review. Use for every commit: at the end of a round (the Definition of done's standing word to commit) or when the user asks to commit or checkpoint; push only when the user asks.
argument-hint: "[commit subject]"
allowed-tools: Bash(git status *) Bash(git diff *) Bash(git add -- *) Bash(git commit -m *) Bash(git show *) Bash(git log *) Bash(git fetch origin) Bash(git rev-list *) Bash(git lfs status *)
---

# Checkpoint this session's work

The working tree is shared by several sessions, each with uncommitted work. A commit must hold this session's files and nothing else (one session's work once landed inside another's "Mech part 1" commit).

## 0. The session ledger does the scoping (since 2026-11-26)
`.claude/hooks/session_ledger.py` records every session's Edit/Write edits exactly and the paths its Bash calls changed (generators, `cp`, Unity), and `Tools/session_commit.py` commits from it:
- `python3 Tools/session_commit.py status`: what is yours. **whole** (yours alone), **replay** (a file a peer also changed: only your edits, replayed onto HEAD, go in, and their hunks stay in the working tree), **refuse** (it can't tell: a Bash- or Write-made file a peer also claims, changes no ledger explains, or a path seen only during a Bash call over 20 s).
- `python3 Tools/session_commit.py commit -m "<subject>" -m "<body>" [--dry-run]`: builds the commit in a private index, adds the `.meta` of new or deleted `Assets/` files, compiles `.cs` offline (`offline_compile.py --tree`), moves the branch only if no peer committed meanwhile, and syncs the shared index for its own paths only. Refused paths stop it: use `--take P` (yours after reading `git diff -- P`), `--exclude P`, `forget P`, or `--allow-refused` to commit the rest.
- Then step 2's gate and step 4's report as below. `prepush` runs the push checks (fetch, ahead/behind, compile HEAD) and prints the command; pushing stays the user's word.
- Work done before the hook loaded (a session started earlier) is not in the ledger: `--take` those paths, or use steps 1 and 3 by hand.

## 1. Scope (by hand, when the ledger can't decide)
- **Mine:** every file this session wrote or edited (your Edit/Write calls), the outputs of generators this session ran, and the `.meta` of each new or deleted file under `Assets/`.
- `git status --short`. Every changed path not in "mine" belongs to a peer: leave it out and list it in the report.
- **Shared files** (touched by this session and a peer, e.g. `README.md`, `CLAUDE.md`, `GameWorld.cs`, a regenerated scene): `git diff -- <file>`. If any hunk is not yours, stop and ask the user (commit it together with the peer's agreement, or leave it out); there is no interactive staging here.
- Never: `git add -A`/`.`/`-u`, `git commit -a`, `--amend`, `stash`, `reset`, `checkout`/`restore` of files you did not change, `clean`, branch switches (they move every session's files and make the open Editor reimport). The project settings ask the user before these.

## 2. Gate
- `git fetch origin` and `git rev-list --count HEAD..origin/main`: if the remote is ahead, stop and ask the user (no merge or rebase in a shared tree).
- The change met its level in the `verify-change` skill; at level 3+ the `reviewer` verdict is not CHANGES REQUIRED, or the user accepted the open findings.
- Anything under `Assets/`, `Art/` or `Tools/` that came from outside: `python3 Tools/check_licences.py` is clean, and the asset is in `fetch_assets.py`, `THIRD-PARTY.md` and the README in this same commit.
- `git diff -- <paths>`: read it once more for debug leftovers, stray `Debug.Log`, a static left on, edits to generated output instead of its generator.

## 3. Commit
```bash
git add -- <new files and their .meta>
git commit -m "<subject>" -m "<body>" -- <every path in scope>
git show --stat HEAD
```
`git commit -- <paths>` commits exactly those paths even if a peer staged something else. Subject: `$ARGUMENTS` if given, else a short line naming the feature or fix. Body: what changed, and the verification run with its numbers (trial, evaluation line, bench). End with the co-author trailer from the session's attribution instructions.
Check `git show --stat HEAD` lists only the scoped paths. Binaries matching `.gitattributes` (png, jpg, fbx, wav, unity, ...) go through Git LFS: `git lfs status` before committing should list new ones as LFS objects, not as plain blobs.
Push only when the user asks: the repository is public, a push uploads the LFS objects too, and CI (`.github/workflows/licences.yml`) runs the offline licence check on what was pushed. After a push, `gh run list -R SiGe11/StarForge2 --limit 1` shows the check's result.

## 4. Report and tidy
Report the commit hash, the files in it, and the peers' files left out. Update auto-memory notes that call this work "uncommitted".
