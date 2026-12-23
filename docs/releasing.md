# Making a release

*Part of the [Quenchstone](../README.md) documentation. How a public download is built, checked and put on itch.io.*

A release is its own build. The test build (`Builds/Quenchstone.app`) obeys the `-sf` test flags,
because every measurement runs on it. The release is compiled without them. **Never upload the
test build.**

## 1. Build it

1. In `CHANGELOG.md`, give the new version a heading, newest first: `## 0.2.0 (2027-01-31)`. The
   build takes the version from there. There is no second place to change. Put the day you mean to
   upload in the brackets **before** the build: the changelog goes into the zip, and "not yet released"
   would go with it.
2. **StarForge ▸ Build macOS Release (for download)**, or through the job queue:

   ```bash
   python3 Tools/queue.py submit --label "release build" -- compile "call StarForge.EditorTools.BuildMac.BuildRelease"
   ```

It writes to `Builds/release/`:

| | |
|---|---|
| `Quenchstone-<version>-macos/` | what a player gets: the app, `Read me.txt`, the changelog, `LICENSE`, `THIRD-PARTY.md` and the licence texts |
| `Quenchstone-<version>-macos.zip` | the same, zipped so that the app stays runnable |
| `SHA256SUMS.txt` | the zip's SHA-256, to publish beside it |
| `build/` | where Unity built the app. Never ship it |

## 2. Check it

```bash
python3 Tools/check_release.py
```

It reads the version, the signature, the licences and the settings back out of the packed folder, then starts a
silent copy with every `-sf` flag at once: no benchmark, evaluation, picture or mute may come of it, and no
connection may be seen while it stands at the title. If the build failed, there is nothing in the folder to check. Then
run `python3 Tools/check_licences.py`. Commit the changelog.

If the last line says "not for upload", the packed changelog still says "not yet released": date the heading, build
and check again.

## 3. Put it on itch.io (the author's own steps)

Before the page goes public, the backlog wants the final legal review (item 99) and a decision on
signed installers (item 98).

**The page, once**

1. Make an account at <https://itch.io/register>, then choose *Upload new project*.
2. Fill it in from [store-draft.md](store-draft.md): title, project URL, short description, the long description,
   genre and tags.
3. *Kind of project*: **Downloadable**. *Release status*: **In development**.
4. *Pricing*: **No payments**. Not "$0 or donate": the game is never sold and takes no money, and
   the CC BY-NC work in it stands on that.
5. *AI disclosure*: **yes**. Graphics, sound, text and code (sound for the intro clip). The wording for the description is in
   the store draft.
6. *Community*: comments or a discussion board, as you like.
7. Add a cover image and three to five screenshots (the store draft names them).
8. Leave *Visibility* on **Draft** and save.

**The file, each release.** The simple way:

1. On the project's edit page, *Upload files*, choose the zip and tick **macOS**.
2. Set its version, and paste the line from `SHA256SUMS.txt` into the description's *Checking the
   download* part.
3. Download it from the draft page in a browser and open it as a player would, on a Mac that has
   not had it before if you can. This is the only test of macOS's warning. Then play a short match
   in it: the check only stands at the title.
4. Set *Visibility* to **Public**.

With itch's own tool, [butler](https://itch.io/docs/butler/), players who use the itch app get
small updates. Install it, run `butler login` once, then:

```bash
butler push Builds/release/Quenchstone-0.1.0-macos YOURNAME/quenchstone:macos --userversion 0.1.0
```

**Afterwards**

1. In the README, replace "There is no download yet" with the page's link.
2. On GitHub, set the description and topics in [store-draft.md](store-draft.md), *The repository's description*, and
   the page as the website.
3. Post the changelog entry as a devlog on the page.
