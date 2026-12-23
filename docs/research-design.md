# Research: the design (backlog 34)

A wing's surveyors read the ore before its own Diggers eat it. Each outcrop read is a bearing. Bearings and ore buy sheets at a Survey Post, and each sheet changes what the army can do. This is the design stage. The build sessions (section 12) work from it.

- **State read:** `34e7428`. Go by the symbol, not the line number.
- **Nothing here is built.** Prices, times and strengths are starting values for the trials to settle. Fun, balance and frame rate are not measured. Where a number is calculated, the text says so.
- **The author's answers** are in section 15, and the text follows them. They are not to be asked again.

## 1. In short

1. The Armory makes an army stronger, for ore. Research makes it different, for bearings and ore. The Armory does not change.
2. A Survey Post trains up to two Surveyors. A Surveyor stands at an outcrop for 15 seconds and writes a bearing. Every outcrop gives each side one, once.
3. An outcrop mined out or broken before you read it is a bearing lost. Your own Diggers eat your research, so a late start leaves less to read.
4. Bearings buy sheets in two steps, each step one of two. You end with two of the four, and the other two are gone for that match.
5. The staff does the same by the same rules, and knows only what its side sees.
6. Every Skirmish and Season match has it, for both sides. The campaign hands out none, but the survey party of mission 20 is this unit.
7. Three build sessions: the rules, the staff, the look.

## 2. What the research changed

`Looked (2026-12-23)`:

| Finding | What it changes here |
|---|---|
| [Wayward Strategy on upgrades](https://waywardstrategy.com/2020/06/08/the-tapestry-of-rts-design-upgrades-and-research/): invisible +1 bonuses are the weakest kind; the best change what a unit does, rule each other out, and can be read by both players | Used. The Armory keeps the percentages. Research sells new behaviour, one of two, and both sides can see it |
| Supreme Commander 2: [research facilities make the points](https://en.wikipedia.org/wiki/Supreme_Commander_2), and [a review](https://www.macworld.com/article/1154173/supreme_commander2.html) says players rushed one force far ahead with them. [Tempest Rising](https://support.saber.games/hc/en/tempest-rising/articles/march-10-2026-patch-notes-21) cut one source of its second resource because late income ran too high | Used. The map caps the bearings. Kills and time give none |
| [Northgard](https://www.gamepressure.com/northgard-game-guide/lore/z5ab0b): scholars stand on special places on the map, and each unlock costs more than the last | Used. The work is done out at the ore, and the second step is dearer |
| [Age of Empires IV's Delhi](https://www.pcgamesn.com/age-of-empires-4/delhi-sultanate-guide): scholars speed up research only while they sit in a building | Not used. It is upkeep and gives the enemy nothing to do about it |
| [Flash spotters of 1914-18](https://warfarehistorynetwork.com/article/locating-enemies-on-the-western-front/): posts took bearings on a gun's flash, and the gun stood where they crossed | Used. It names the points, and it is the Gun Sheet |
| Tempest Rising again: the same patch added an option to start the campaign with everything unlocked | Used. Nothing is carried from one mission to the next |

## 3. Bearings

- **On a map:** 40 outcrops, 20 on each half. Seven stand at each base, 10-24 m from the Foundry. The other 26 lie in twin deposits of one to four, at least 36 m from either base.
- **Reading:** a Surveyor within 3 m of an outcrop, standing still for 15 seconds. If he is shot at he stops, and starts again later. The bearing counts at once; nothing is carried home.
- **Once a side:** both sides may read the same outcrop. The map is mirrored, so both have the same number to read.
- **Lost:** an outcrop mined out or broken unread gives nothing to anyone.
- **Nothing else gives bearings:** no kills, no time, no second reading.

**The Surveyor:** 50 ore, 1 supply, 14 s, trained at the post, two at a time a side.

- He is a soldier in the iron with a pistol, as the Pathfinder is. He takes cover, and can be wounded and mended, like any soldier.
- He does not count as army: `F2` leaves him at his work, the staff takes him on no attack, and he never deserts.
- Left alone he reads the nearest unread outcrop on his own half that his side thinks safe.
- You can send him to any outcrop with a right-click. Beyond the middle he goes only when sent.
- He falls back from an armed enemy within 20 m, as a Digger does, unless you have ordered him to stay.

**How fast (calculated, not played):** if the post stands at 4:00, both men are out by 4:30 and the first five outcrops are read by about 5:20. The first sheet is drawn at about 6:00 and the second at about 8:00. The post, two men and both sheets cost 500 ore together.

## 4. The Survey Post

- 125 ore, 25 s, 600 hit points, needs a Garrison. It stands on the advanced build card.
- One a side. If it falls it can be raised again.
- It draws one sheet at a time. Cancelling gives everything back.
- If it falls while drawing, that sheet's price is lost, as an Armory's research is. Bearings in hand and sheets already drawn stay yours.

## 5. The sheets

| Step | Sheet | Price | What it does | Pick it when |
|---|---|---|---|---|
| 1 | **Watch Sheet** | 5 bearings, 100 ore, 40 s | Every outcrop you have read keeps watch: it sees 16 m round it, as a man standing there would, until it is gone | They raid you, or you do not know where they are |
| 1 | **Depth Sheet** | the same | Every outcrop you have read holds a fifth more ore (300), for whoever digs it | You expect a long match |
| 2 | **Gun Sheet** | 8 bearings, 175 ore, 50 s | An enemy Marksman, Thumper, Gunner or Mauler shows for 5 s each time it fires at your side, wherever it stands | They shell you from behind a ridge |
| 2 | **Stake Sheet** | the same | A soldier who has stood 15 s in one place, not under fire, sets aiming stakes and shoots a fifth truer until he leaves | You hold ground |

- **Watch Sheet.** Walls, ridges and smoke block it, and lying down hides from it, as from a man. The mark can be seen on the outcrop, so the enemy knows which ones watch. The watch ends when the outcrop is dug out or a blast breaks it.
- **Depth Sheet.** Home seams hold 10,500 ore, about eight minutes' worth at the average pace of a measured match (calculated: 19,236 ore mined in 900 s). Seven home outcrops read give 2,100 more, about 100 seconds' worth. An outcrop gets it once, whoever's sheet it is.
- **Gun Sheet.** It marks four types: Marksmen (55 m), Thumpers (45), Gunners (40) and Maulers (38). It marks no others, so no Sentinel and no Mech. A mortar fires over cover, so the men it hits have no line to it, and a Marksman shoots 10 m farther than a rifleman sees. Today both can stay unseen while they fire (`TrySpot`). Your own Thumpers then answer without being told, because they fire at whatever their side sees.
- **Stake Sheet.** The stakes stand in front of the man, for both sides to see. What a fifth is worth, calculated from `RifleSpread`:

| Rounds that hit, from a crouched rifleman | Today | With stakes |
|---|---|---|
| Man standing in the open, 20 m | 74% | 85% |
| The same, 35 m | 44% | 57% |
| Half a metre showing over a wall, 20 m | 44% | 59% |
| The same, 35 m | 17% | 26% |

An Armory level is 10% more damage, everywhere and always. So a fifth is the most this sheet should give, and only to men who had time to prepare.

**A third step stays on paper.** Two steps take 13 bearings. A third at 12 would make 25, more than the 20 on your own half, so it would have to be fought for beyond the middle. It is worth building only if play shows two are too few.

**Weighed and left out:**

| Idea | Why not |
|---|---|
| Thumpers and Maulers reach farther | They already outreach a Sentinel (45 and 38 m against 37). It would be one more percentage |
| Soldiers march faster | A double right-click does that today, for nothing |
| More ore a minute | It pays for itself too early, so everybody must take it |
| Guns fire at buildings nobody sees | It would tell you when the building has fallen |
| Bearings carried home by hand | A man shot on the way would lose a bearing that nobody can read again |

## 6. Beside the Armory

| | Armory | Survey Post |
|---|---|---|
| Sells | Strength, and tools every army needs | A different way to fight |
| For | Ore | Bearings and ore |
| How many | Every line, in the end | Two of four |
| The enemy can | Destroy it | Destroy it, shoot the Surveyors, eat the outcrops |

No line of the Armory moves. **Smoke by research (backlog 85) stays at the Armory**, as its own text says, and does not wait for this.

## 7. The staff

- **When:** after its Armory, at a time drawn for its personality, and never in a rush. The new draws come after the old ones in the same stream, so older choices do not shift.
- **Surveyors:** two, replaced while unread outcrops are left on its half. They work by themselves, which costs no actions. Sending one beyond the middle is an order and costs one.
- **Which sheet:** from what its own side has seen, with the personality's taste and some chance.

| Leans to | When it has seen |
|---|---|
| Watch | Its Diggers raided, or no enemy army for a minute |
| Depth | Its home ore half gone and no second field |
| Gun | Three or more of the guns it marks |
| Stake | A rush, or its own plan is to defend |

- **Paying:** through `ActionBudget` and the tech reserve, like an Armory level.
- **For comparison:** `Commander.LegacySurvey` turns all of it off.
- **Fairness:** whatever new it reads from `GameWorld` goes into `Tools/ai_invariants/ai_invariants.txt`. The enemy's post and Surveyors count only when seen.

## 8. The campaign's tech gate

- **What is there** already covers the post and the Surveyor. `GameWorld.TechBarred(team, type)` is the one question asked by the cards, the pegging, the training and the staff. A side with an allow-list has neither unless the list names it.
- **What is missing** is a gate for one sheet. `SideRules.Sheets(...)` names the sheets a side may draw, and `GameWorld.SheetBarred(team, sheet)` answers for them, with the same words on the card ("Not available on this field").
- **Use:** none of the missions hands out research. Each mission that gives something new already gives its one new thing, Acts III and V give nothing on purpose, and the campaign design promises no upgrade tree.
- **Mission 20:** the survey party that R20 asks for is this unit. The mission puts the Surveyors down itself (`GameWorld.Field`), without a post, and sets its own reading time.

## 9. On screen

- **Top bar:** bearings appear as a third figure once a post stands.
- **Outcrop panel:** says whether you have read it.
- **On the ground:** an outcrop you have read carries a small pennant in your wing's colour. Whoever sees the outcrop sees the pennant.
- **The post's card:** the two sheets of a step side by side, with what each does. Once you pick, the other is struck out for the match.
- **Gun Sheet:** a ring on the ground and a blip on the minimap where the gun stands.
- **After-action report:** bearings taken and sheets drawn, for both sides.

## 10. In the lore

Surveyors are canon already. The Host's surveyors read the seams of Vesper (the Annals; lore, section 5), every wing's surveyors follow the ore (section 12), and the war eats its own map (section 6). The Annalists call them *seamrederen*, seam-readers, and mission 20's text already has them taking bearings. New is only that they work beside the army and that their readings are of use to it.

**For the lore's section 6** (approved as worded, 2026-12-23; build 3 enters it):

> **Surveyors.** Every wing's surveyors go with its army. A surveyor reads an outcrop before the Diggers take it down and writes a **bearing**: where it stands, and which way its seam runs. At the **survey post** the bearings are drawn into **sheets**, for anyone who has to see, dig or shoot on that ground. What all the bearings show together is on no sheet.

With it go one row in section 10 (Survey Post, Surveyors, bearings, sheets: the wings' surveyors, reading the seams before the Foundries take them) and one in section 13's table of rules (an outcrop gives each side one bearing, and none once it is gone: the war eats its own map).

The last sentence says that something is kept back. It does not say what, so section 11 stays unanswered.

## 11. Checks

| # | Check | Target |
|---|---|---|
| 1 | `SurveyTrials` (new): read, disturbed, read by both sides, mined out and broken unread, a Surveyor struck down, the post lost while drawing, cancel, each sheet, a barred field | 0 failed |
| 2 | Matches where nobody raises a post: `AIEvalRunner`'s world sums on fixed seeds, before and after | Equal at every step |
| 3 | Stake Sheet: 8 Troopers with stakes against 8 without, 35 m, open ground, 40 fights | Stakes win 60-70% |
| 4 | Gun Sheet: a Thumper behind a ridge and a Marksman at 55 m fire on a squad | Shown within a second and gone 5 s after the last shot; never shown without the sheet |
| 5 | Watch Sheet: 40 outcrops watching | A man standing at 15 m is seen, one lying at 8 m is not; sight time up by 10% at most |
| 6 | League: a staff with research against one without, 240 games, about 3 h | Research wins 45-60% (read to about 6 points either way) |
| 7 | League: the four pairs of sheets against each other, 180 games, about 2.5 h | No sheet above 60% (read to about 9 points either way) |
| 8 | What the staff picks in those games when it is free to choose | Every sheet in at least a fifth of its offers |
| 9 | A Quick after builds 1 and 2, one Full after build 2 | 19 of 20 won or better; mean win times within a tenth of 402 / 504 / 323 / 360 s |
| 10 | Frame rate in the built player, every outcrop read and stakes out, as a pair | 33 fps, and no loss beyond the noise between pairs |

The scripted opponents do no research. So an evaluation shows only what research costs the staff, and the league shows what it is worth. Checks 6, 7, 9 (the Full) and 10 are heavy: only while the author is away, and on his word.

## 12. Build sessions

1. **34b-1, the rules.** Both new types with stand-in models, bearings, the four sheets, the gate, the cards and the figures in the HUD, `SurveyTrials`. The staff does not use it yet. Checks 1-5 and a Quick.
2. **34b-2, the staff.** When, how many, which sheet; the league's switches; prices settled. Checks 6-9.
3. **34b-3, look, sound and words.** Models (a free one first, its licence recorded), pennants, stakes, marks, icons, tooltips, the lore lines, `docs/gameplay.md`, `docs/ai.md`. Check 10. The guide's Thumper and Marksman ranges are out of date and are put right in the same edit: it says 26 and 30 m, the match plays 45 and 55.

The campaign's part goes with mission 20's own session.

**Where it goes in the code:**

| Rule | Place |
|---|---|
| Reading, bearings, sheets | New `World/GameWorld.Survey.cs` and `World/Unit.Survey.cs`; one mark a side on the outcrop |
| Watch Sheet | `UpdateSight`, after the units, as `StampFlares` does it; asked in `TrySpot`, as `Lit` is |
| Depth Sheet | `Unit.oreLeft`, when the sheet is drawn and at every reading after |
| Gun Sheet | `RevealShooter`, which every gun passes as it fires; ahead of its early return for a gun already seen, or that gun is not held for the 5 s |
| Stake Sheet | `ShotSpread`, where every round's error is set |
| Two men, one post | As the wings' companies (`TrainBarred`) and the field hospital (`HospitalsMax`) |
| Which outcrop is safe | `GuildDanger`: the reach of the towers, bays and Mech his side has seen |
| Not army | `UnitDef.IsArmy`, which `F2`, desertion and the staff's squads (`SquadTypes`) all ask. It is true of every soldier who is no Digger, so it has to name him |
| Staff | New `AI/Commander.Survey.cs`, beside `Commander.Wounds.cs` |

## 13. Decided here, without a card

- Smoke (backlog 85) stays at the Armory.
- Two Surveyors and one post a side. A Surveyor does not count as army.
- The Gun Sheet marks no Sentinel and no Mech.
- **Alliances (32):** every side reads and draws for itself. Allies share what the Watch Sheet sees, because they share sight. The mark on an outcrop has room for four sides from the start.
- **Season:** nothing is carried over. A fifth more is a fifth of what that area's outcrops hold.
- **Wings:** no wing leans toward a sheet in these builds.
- **Mech mode (9):** both staffs use research as in any match. The knight has nothing to do with it.

## 14. Known traps

- **The unit files are not the numbers in play.** `TacticalRules.Apply` rewrites reach, sight and speed when a match starts: the Thumper's file says 26 m, the match plays 45. Read them from `Defs.Get`.
- **A side with no allow-list may raise everything**, the new types included. Check every built mission's lists when the types go in.
- **New unit types go at the end of `UnitType`**, because the files store them as numbers.
- **`OreFill` stops at full.** With 300 more in it an outcrop must neither look odd nor read as "mined" later than it is.
- **Sight is written for two sides** (`vis[0]`, `vis[1]`). Item 32 will change that, so the marks go through one loop over the sides.
- **What may not run at the same time** (roster items, `AI/Commander.cs`, the HUD, `FXDirector`) is on the `Relations:` line of prompt 34b.

## 15. The author's answers

Cards of 2026-12-23. He took the recommended option on each.

1. **Beside the Armory:** its own small tree. The Armory stays as it is.
2. **Points:** from reading ore on the map. 15 seconds an outcrop, one point, once a side, and nothing after it is mined out.
3. **How much:** two steps, one of two each. 5 bearings and 100 ore, then 8 and 175. The two not taken are gone for that match.
4. **Who:** the Host's surveyors. The names are Surveyor, Survey Post, bearings and sheets.
5. **The four sheets:** Watch or Depth, then Gun or Stake. The numbers are starting values that the trials settle.
6. **Orders:** a Surveyor works by himself on his own half, or goes where you send him. Beyond the middle he goes only when sent.
7. **Campaign:** only mission 20's party. No mission lets you build a Survey Post. He asked once more what this means, was told that research belongs to every normal match, and said to go on.
8. **Lore:** the text in section 10, as worded.

The model and effort of each build are in the backlog's row.
