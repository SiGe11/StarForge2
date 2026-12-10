---
name: lore
description: Read and understand Quenchstone's canon lore (docs/lore/) before using it - which file and section holds what, what to read for each kind of task, the traps agents fall into (names, voices, speakers), the rules that are never broken, and where the lore shows in the code. Use before writing any player-facing text, name, Mech/knight/core line, unit blurb, soldier report, tip, art prompt or Old Language text; before answering a question about the world; and when a code change touches a game rule the lore leans on (lore section 13's rules table), since that lore line must change with it.
---

# Reading the lore

This skill is a **map, not a copy**. The files below are canon and change; whenever this page and a lore file disagree, the file wins. Cite lore by file and section number (`starforge-lore.md` §7), never by line number.

## The set, and what is canon

| File | Status | Holds |
|---|---|---|
| `docs/lore/starforge-lore.md` | **canon**, the master | §1 one-paragraph summary · §2 Bright Age, starfire, the Quenching · §3 Empire, two hands, Compact, wings, worlds, daily life · §4 the Luminary, Rite, hours, Great Liturgy, Rite in camp, twin houses · §5 quenchstone, Vesper, Clearance, the Division (four wings' aims) · §6 the war, the iron, deserters, Ironclad, capes, Biolab · §7 knightly orders, cores, Gantry Right, verdict, the lance, the eight orders' table · §8 the Starforge · §9 soldiers' lore and words · §10 game↔lore table · §11 **left open on purpose** · §12 sample core lines · §13 **writing rules**, rules table, where the lore shows in the game |
| `docs/lore/old-language.md` | canon | the Old Language (*Highspeche*): who uses it (§1), grammar (§3-8), set texts incl. the Host-oath (§9), lexicon (§10), rules for writers (§11) |
| `docs/lore/the-three-books.md` | canon | six pages each of the Book of Makings, the Annals of the Long Night, the Book of Mothers; §4 = what they add to canon (dates, Matriarchs, Khans) |
| `docs/lore/novella/manuscript.md` | canon (the novella *Gone Quiet*) | one company's season; its **customs** are taken into the lore file, its **people and events** (Bram, Aldith, Heron...) stay out of it |
| `docs/lore/novella/notes.md` | working file | the author's decisions, style sheet, "Canon this book adds", scene registry |
| `docs/lore/prompts.md` | working file, art only | complete image/video prompts; table at the top; "What to check before keeping a result" at the end |
| `docs/lore/auxiliary/`, `docs/lore/novella/drafts/` | **not canon** (research notes, the novella's working drafts) | never cite them as lore |

Outline any file before reading: `grep -n '^##' docs/lore/<file>`. The lore file is ~450 lines (about 20k tokens); read the sections a task needs, but read §13 whole every time you write something.

## What to read, by task

- **Any player-facing text** (menu, manual, tip, HUD dispatch, unit `blurb`, after-action line): lore §13 whole (speakers, words, numbers), §11 (the list you must not answer), then the sections of the subject. Find what already exists in code first: §13 "Where the lore shows in the game" names the files (paths there are under `Assets/StarForge/`; `UI/LoreText.cs` holds most texts).
- **A Mech line** (knight's call or core's quiet line): §13 "Who speaks", §7 (cores, two voices, the orders' table, the verdict, a halved oath), §12 samples, then the existing lines: `grep -n` in `Assets/StarForge/Scripts/AI/MechSpeech*.cs` (1k+ lines: grep, never read whole).
- **Soldiers' reports / field net / callsigns:** §6 (squads, the field net, deserters), §9 soldiers' words; soldiers say who, where, what, and no lore.
- **Old Language text** (oath, motto, title, inscription, a phrase in a core line): `old-language.md` §11 rules, §1 where it may appear, then grep §10's lexicon for every word; a word not there is added to the lexicon (with its gender) in the same change, and that is a lore change (author's OK). Copy set texts from §9 rather than rebuilding them.
- **Night maps, vespers, lamps, celebrants, the Quenching night, the Great Liturgy:** lore §4 (the Rite, the Rite in camp), §5 (the Kindling on Vesper), §9 (the Night of the Quenching on Vesper), §13 rules table rows on nights.
- **Readings / quoting the books:** `the-three-books.md` §4 first, then the page; quote the Old Language with the halls' Vulgar.
- **Art or an image prompt:** prompts.md (use a prompt whole, never assemble one), lore §13 "Art" for the fixed motifs; the `gemini` skill for making it.
- **Novella work:** notes.md (Decisions, Style sheet, Writer's contract, "Canon this book adds"), then the scene in manuscript.md.
- **A code change to a lore-backed rule** (morale, desertion, Mech drop/bay, the lance, celebrants, wounds, nights, squads, seasons): find the row in §13 "Game rules the lore leans on"; if the rule changes, the lore's line changes in the same round, which needs the author's OK. Then update §10/§13 lists if what shows changed.
- **A question about the world:** answer from the files with section citations; if the files do not say, say so. If it is in §11, the answer is that it is left open on purpose.

## The world in brief (orientation only; read the section before using any of it)

A thousand years ago **starfire** (a craft that gave made things a *purpose*) went out in one night, **the Quenching**; the present age is **the Long Night** (§2). The **Empire of the Brightest Star** is held by two hands that may never be one: the **Khan** (holds) and the **Holy Mother / Matriarch** (blesses, elects the Khan), bound by the **Compact** (§3). On the farm-world **Vesper**, emptied a century ago by **the Clearance**, twin seams of **quenchstone** point to the **Starforge**, the first hearth (§5, §8). The Muster split four ways along the **wings** of the one Imperial Host (**the Division**): Blue Kindlers, Red Keepers, Green Bearers, Yellow Returners; both leaders keep **the Silence** (§5). The **knightly orders** answer any lawful host's gantry with one **knight** and one **core** (a purposed Bright Age mind) a field, by **the Gantry Right** (§7). Soldiers fight faceless in **the iron**; the clergy (all women) keep the hours and the **field celebrants / lampwardens** walk the field unaimed-at (§4, §6, §9).

## Traps (where agents go wrong)

- **Quenchstone** (capital) is the game's title; **quenchstone** is the ore's formal name. **StarForge** is the code/repo name; **the Starforge** is the in-world hearth, and also soldiers' name for the whole campaign ("two seasons in the Starforge"). Never rename either.
- The ore has three names by speaker: **quenchstone** (formal), **teal** (soldiers), **ore** (the interface). The Mech's rider is a **knight** in the world, may be the **pilot** in the interface.
- **Two voices:** calls, reports and verdicts are the knight's ("I", "Commander", places and numbers); quiet quoted sayings are the core's (old, dry, one to three sentences). The Commander only ever hears the knight, passing the core on. Whether a core truly speaks is §11: never settle it.
- **Celebrant = lampwarden** (one office; soldiers say lampwarden, "the Lamp"). All clergy are women; only men are sworn knights; the iron holds women and men.
- **The Ironclad** is never "a knight" or "a Mech" (knights call it a kettle, stilt-house, pretender).
- **Four wings, one Host:** Blue and Red first, Green and Yellow split from them in the year 212 of the Compact. The enemy is lawful, never rebels, traitors, heretics or aliens; no text in the game's, knight's or core's voice prefers a wing.
- **Knights' names:** given name + birth-star (Anselm Wrenstar), no house. Ordinary people: given name, house, birth-star.
- **Light is received, not petitioned:** no prayers that ask, no gods, no magic except to deny it, no "robot"/"program" for a core, no Earth places or dates (§13 Words).
- **Numbers that must agree** are in §13 (years since the Quenching, house wars, the Empire's age, the Clearance, a Mech's height). Check them, do not recall them.
- **Section 11** (why the fire went out, whether the Starforge exists, why the hands are silent, who the Commander is, and more): a speaker may refuse to say; nobody may say. Old Language text may be as ambiguous as the Vulgar, never more revealing.
- The novella's people and events are canon **in the novella**; do not write them into the lore file or the game unasked.

## Changing the lore

- A change to any canon file needs the **author's OK** (ask with a card, per CLAUDE.md). Fitting the game to the lore needs none; editing the lore to fit the game does.
- Lore and code agree in both directions: when a rule in §13's table changes, its lore line changes; when a lore text appears in a new place, add it to §13 "Where the lore shows in the game".
- Existing checks: `Assets/StarForge/Editor/LoreTrials.cs` (iron ledger, staff read, orders page...); run them through the `editor-queue` skill when a change touches what they cover.
- Lore writing rules for prose (style, how texts are built) live in §13 and in `old-language.md` §11; the novella has its own style sheet in notes.md.
