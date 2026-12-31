# Security

Quenchstone is a single-player and AI-versus-AI game. It has no server, no account, no chat and **no network code of its own**
(its own scripts open no connection. Unity's engine would report to Unity by default: the release build is made with that off, holds no Unity service address, and opened no connection at the title when checked on 2026-12-31, `Tools/check_release.py`. A build you make yourself from the source with the default settings does try to reach `config.uca.cloud.unity3d.com` and `cdp.cloud.unity3d.com` at start: `docs/gdpr-and-privacy-check.md`). Everything below is about what the files on your own
machine can and cannot do.

## What the game protects

- **Saves are sealed against casual edits.** The Season file, the service record and the AI memory file carry an HMAC-SHA256
  seal (`Assets/StarForge/Scripts/Game/SaveSeal.cs`). A save that was hand-edited, truncated, unsealed after sealing began or
  moved to another store is not trusted: the game starts that part fresh and logs one line. Loading a save never executes
  anything; saves are plain JSON read into plain data.
- **Hostile save sizes and text are bounded:** a Season save over 1 MB is not read, and names and summaries from a file
  are length-limited and stripped of markup characters before they reach the screen.
- **A Season cannot be played with developer switches or the cheat key:** a match with `-sfdebug`, `-sfseed`,
  `-sffeedbackoff` (test builds only) or the cheat code is marked cheated and not recorded.
- **The macOS app is ad-hoc signed with the hardened runtime where the Mono player allows it** (see docs/building.md, "Build and
  security").

## What it does not protect

- **The seal is not secret-keyed security.** The key is in this public repository. It only stops hand edits of the JSON; anyone
  who reads `SaveSeal.cs` can write a valid seal for any content. Do not treat a sealed save as proof of anything.
- **The test and benchmark flags (`-sfbench`, `-sfeval`, `-sfleague`, `-sfseed`, ...) work in the builds the game is measured
  with**, and in any you make yourself from the menu's test build. The public release is compiled without them
  (docs/releasing.md).
- **No paid code signing.** The app is not notarised and has no Developer ID or Authenticode certificate, so macOS and
  Windows will warn on first launch. Check the SHA-256 sums published beside a release (`SHA256SUMS.txt`) against your download.
- Windows builds are not produced or tested from this repository yet.

## Reporting a problem

Open an issue on the repository's GitHub issues page (https://github.com/SiGe11/StarForge2/issues). Please do not post a working
exploit for something that could harm other players' machines in a public issue: say that you have one and what it affects,
and a private channel will be arranged there.
