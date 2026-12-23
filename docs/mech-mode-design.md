# Mech mode: the design (backlog 9)

You join a battle that has been going for seven minutes, look at the whole field, build your Mech for it, and then you are the knight: one Mech, no army. This is stage 9a. The build sessions (section 9) work from it.

- **State read:** `e0e9224`, plus session 31's files of 2026-12-23 (since committed, `4da2c14`). Go by the symbol, not the line number.
- **Nothing here is built.** The numbers in 3.2 are counted from the parts table and those in 3.1 come from `docs/measurements.md`. Fun, balance and frame rate are not measured.
- **The author's answers** are in section 10, and the text follows them. They are not to be asked again.

## 1. In short

1. Mech mode is its own entry in the menu. Skirmish does not change, and the two are never mixed. Only the campaign may put the player in the saddle partway through a field.
2. Two staffs fight a real match for seven minutes, undrawn. The match stops at the drop call and you see all of it.
3. You spend 100 points on the Mech. The fit the Vigilants would have sent is already on the screen, to change or to keep.
4. You steer with the mouse. WASD stays the camera's. The rules fire the guns, and you say at whom.
5. You call to the staff as a knight does today, and it answers. It petitions you as you petition a knight today.
6. Sayings reach you first, with no speaker named; one in a match has a phrase in the Old Language. Say one to the field and it goes out in English, and it may steady the men near you.
7. If the Mech falls, the battle decides.

## 2. What the research changed

`Looked (2026-12-23)`:

| Finding | What it changes here |
|---|---|
| [Executive Assault](https://imperium.news/?p=5660): steering a unit yourself is "rarely more beneficial" than leaving it to the AI | Used. The first check asks whether the seat matters at all (section 8, check 1) |
| [Titanfall](https://news.xbox.com/en-us/2014/02/18/games-titanfall-ai/): the machine follows or guards when its pilot is out of it | Used for the campaign only: a Mech handed over starts from where it stands, not from old goals |
| [Silica](https://www.gamepressure.com/editorials/silica-early-access-preview/zc62d): a human commander made no real difference to the player on the ground | Used. Staff and knight talk both ways, and every call gets an answer |
| [World of Tanks](https://worldoftanks.com/en/content/guide/newcomers-guide/game_controls/): where you look and where the gun points are drawn apart | Used. The HUD shows which guns bear on your mark |
| [MechWarrior 5](https://www.sarna.net/news/mechwarrior-5-mercenaries-has-arrived-heres-what-you-can-expect/amp/): a simple fitting view helps new players | Used. The screen opens on a complete fit, changed one part at a time |

## 3. Before the drop

### 3.1 The seven minutes

- **Setup page:** your order (one of the eight), your wing and the facing wing, the difficulty, the area. Nothing about parts yet.
- **The battle:** both sides are played by a `Commander`. Both start with a finished gantry (`GameWorld.Field` with a `MechBay` force), so both drops fall at 7:00 by today's rule and `MechDropDelay` is not touched.
- **Running it forward:** as `BenchmarkRunner.Skip` does it, cameras off and pinned steps. The built player ran 545 s of match in 42 s, so the 411 s to the drop call should take about half a minute. Your order's page is on screen meanwhile.
- **A battle you cannot join:** if your gantry or your last Foundry is gone before the call, the next seed is run. How often that happens is not known (check 2).
- **The same battle again:** pinned runs repeat step for step, so the report offers "Same battle, another Mech" with the same seed.

### 3.2 The fitting

- **When:** `GameWorld.Mech.cs` fits the Mech nine seconds before it lands (`FitOutMech`). Mech mode holds the match just before that call and writes your design with `designChosen = true`. `FitOutMech` then leaves it alone.
- **What you see:** the whole field from above with both sides on it and no fog. Beside it stand the enemy's totals: soldiers, armour, aircraft, buildings, Mech. The orders' own fitting reads the same field (`MechArmoury.Read`), but counts aircraft with the light units, so the screen does its own sum. WASD moves the camera. The fog comes back when you land.
- **What you pick:** locomotion, frame, a weapon for each hardpoint, one utility, and the field name. The fit from `MechArmoury.Compose` is already there. Points you do not spend become armour, as today, and the screen says how much.
- **What is legal:** the generator's own rules, moved into one check both use: 100 points, arm or top mount, two of a kind at most, never only a mortar or a flame weapon, one weapon a mount. The screen never lets you leave with an illegal fit.
- **Extra Hardpoint:** the reserve gun is shown and can be changed. The staff buys upgrades. A knight "accepts gifts and asks for none" (lore, section 7).

What the budget allows today (22,755 legal fits in all):

| Frame | Points left for guns and utility | What that means |
|---|---|---|
| Vanguard, 3 guns | 64-70 | Never short: the three dearest guns and a Shield cost 57 |
| Citadel, 4 guns | 56-62 | Real choices: four guns cost 36-58 |
| Colossus, 5 guns | 48-54 | Almost never full: 15 fits in all carry five guns and a utility |

**From item 10, Mech mode needs nothing to ship.** Three parts would improve the choice and should come first there: a dear arm gun (about 18-22 points) and a heavy utility (about 15-18) to tempt the Vanguard, and a cheap top gun (about 6-7) so a Colossus can fill its mounts.

## 4. In the saddle

| Input | Does |
|---|---|
| Right-click the ground, or hold | Walk there, or keep walking toward the pointer |
| Right-click an enemy you can see | Mark it: guns that bear on it prefer it. The rest choose for themselves |
| `X` | Stand still |
| `1` `2` `3` | Call to the staff at the pointer: attack here, defend here, pull back |
| `4` | Plain ping |
| `Y` `N` | Answer the staff's petition |
| `F` | Say the saying to the field |
| `/` | Drop behind the Mech, or back above it. Same controls |
| WASD, `Q` `E`, wheel | Camera, as everywhere. `Space` brings it back to the Mech |

- **Walking and shooting are separate.** A mark never moves the Mech, so you can back off from what you shoot at.
- **Marks obey sight.** Only what `GameWorld.Sees(0, unit)` allows can be marked or shown.
- **No shooting at bare ground.** No Mech gun can do it today, and it would be a new rule.
- **HUD:** hull, each gun with a light when it bears on the mark, reload, the calls, petition, saying, minimap. No ore, no command cards, no selection.
- **Repair:** walk to your gantry and stand, as the knight does.
- **Your own deserters:** mark one and your guns take him (`SetPurge` on while he is the mark). Leave him, and nothing happens. The judgement is yours.
- **The view from behind:** `FollowCamera` leaves the Mech out today. It needs a longer arm for a 9 m machine, a check against trees and buildings, and its own frame-rate reading.
- **Off in this mode:** the cheat, night truces, and leaving the saddle.

## 5. The staff and you

- **Your calls** go to `Commander.HearMech`, the same door the knight's calls use. The staff decides by its own judgement and trust, as today. New: it answers on the field net, yes or no and why in a few words. Today only the debug text knows.
- **Its petitions:** `AskKnight` works only for side 1. It opens for a side whose knight is steered. You answer with `Y` or `N`, and the knight speaks your answer ("Commander. ..."). A refusal costs nothing but the staff's next wait, as today.
- **The staff gives the Mech no orders**, and you give the staff none.

## 6. What the Mech's own brain still does

One flag a side, "steered", on the match state. `UnitDef.Autonomous` is shared by both Mechs and must not be used for this.

| `MechBrain` part | While you steer |
|---|---|
| `Think`, `MoveTo`, `Focus`, halts, petitions served, repair trips | Off |
| `Verdict` on deserters | Off: yours (section 4) |
| The knight's own calls to attack, defend, regroup | Off: yours (section 5) |
| `JudgeFriends` (how much risk to your men the guns accept) | On, by your order's temper |
| `Escort` (the Returners' Yeomen) | On |
| Choosing a saying | On, but it goes to you first (section 7) |

- Lines in which the knight says what he is about to do must not play while you steer. The list is in `MechBrain` (`Say` and `Speak` calls).
- **In Mech mode nothing is handed back.** The Mech is steered from landing to its fall.
- **In the campaign** (missions 13 and 21D) the saddle is entered at the break between two phases. That needs the Mech's brain stopped cleanly (goal, purge and last order cleared) and a staff started mid-field without cancelling what stands. This belongs to the campaign's session (R25). Missions as written never hand it back, so that is not built.

**Memory.** Nothing is learnt and nothing is read: both staffs start without the opponent file, and `EndMatch` skips it, because two staffs and a knight are not the player's style as a Commander. The service record keeps Mech mode on a line of its own.

## 7. Sayings

- **What you see:** one line in quotation marks. No name, no sound but the soft chirp such lines have today, no hint of who says it. It may be the core or the order's book of sayings, and nothing tells you which (lore, sections 7 and 11).
- **Your choice:** it stays about 12 seconds. Say it, and it goes out on the field net, quoted, exactly as a Commander sees such lines today. Leave it, and nobody hears it.
- **The Old Language:** at most one saying in a match carries a phrase in it, as `old-language.md` section 8 rules today. On your screen the phrase has no translation. When you say the line to the field, the phrase goes out in English. The one such line in the game: "*Lighttheinto gangen*. The rest of us still have work." The field hears: "Gone into the light. The rest of us still have work." (In skirmish a Commander goes on hearing the phrase untranslated, as section 8 says.)
- **The Field Manual** keeps the phrases you have said, each with its English.
- **How often:** as today. At most four in ten minutes, 90 seconds apart, never the same twice in a match.
- **Which lines:** the 514 there are, unchanged. About seven more with a phrase are written, so that matches differ, from words the lexicon already has (it covers 353). A new word would need the author's OK.

**Steadying.** Saying one gives the men near you a chance to hold. It does not always work.

- **Who:** soldiers of your side within 40 m of the Mech when you say it, for 60 seconds.
- **When it counts:** only if their side's nerve is tested in that time (`TickMorale`) and most of the men in that fight heard you.
- **Whether it takes** depends on their mood at that moment. It starts at 85% and falls with how badly the war is going (`severity`), with each man fallen near them in the last 30 seconds beyond the two such a test always needs, and with the state of the Mech itself, down to 15%. Men who are losing friends beside a burning Mech are past words.
- **What it does when it takes:** the chance that some of them run is halved. If that is what kept them, the net says so and the report counts it. If the words did not take, nothing is said.
- **How much that is worth:** little, by design. A side breaks in about one long match in ten.
- **The rolls:** the words use a random stream of their own, so a match in which nothing is said plays out exactly as before.
- **Only the steered Mech has it.** The knight across says nothing aloud, and skirmish is unchanged.

## 8. When it ends, and the checks

**The Mech falls:** it is not replaced. The staff fights on, and you watch from above with your side's sight or run the battle forward to its end. Its result is your result. A win needs what every match needs.

| # | Check | Target |
|---|---|---|
| 1 | **Does the seat matter?** 20 seeds from the drop on: the knight's own brain, against the same Mech standing at its gantry. Run it first, before any screen is built | The brain wins clearly more. If not, stop and ask the author |
| 2 | Forward run over 20 seeds: time, battles that cannot be joined, how even the sides are at 6:51 | About 32 s; the rest is recorded, then judged |
| 3 | `SaddleTrials` (new): walk and mark at once, a mark lost to fog, calls answered, petitions answered, Mech falls, own deserter marked and left | 0 errors, 0 orders from the brain while steered |
| 4 | Skirmish unchanged: `AIEvalRunner`'s world sums on fixed seeds, before and after | Equal at every step |
| 5 | The fit check over all 22,755 fits, and `MechDuel` on the extreme ones | No illegal fit passes; strength inside the band in the World/Mech notes |
| 6 | Steadying: a forced crisis with and without a saying, 1,000 rolls each at light and at heavy losses | Takes about 85% and 15% of the time; breaks halved when it takes; with nothing said, the same match as before |
| 7 | `MechSpeech.Check` with the new lines; never two phrases in a match; ö ü Ó in every font that shows them | 0 problems |
| 8 | The opponent's memory file before and after a match | Byte for byte the same |
| 9 | Known trials: `MechDuel.Run*Fresh*`, `MechDesigns.ArmourySurvey`, `BayEdgeCases.Run`, `PetitionTrials.Run`, `CreedTrials.Yeomen`, `ThirdPersonTrials.Run`, `MoraleTrials`, `MenuTrials.Walk` | As recorded |
| 10 | Frame rate from behind the Mech, in the built player | 33 fps |
| 11 | Quick after each build; one Full after the last (only while the author is away) | As recorded |

## 9. Build sessions

One at a time: all three touch `MechBrain`, the HUD or the menu.

1. **9b-1, the saddle.** Check 1 first. Then the steered flag, mouse steering, marks, calls and petitions both ways, the staff's answers, the view from behind, `SaddleTrials`. Entered from a trial only, nothing in the menu.
2. **9b-2, the mode.** Menu entry and setup page, the seven minutes, the fitting screen and its check, the fall and running forward, report, service record.
3. **9b-3, the sayings.** The choice to say them, the new phrase lines, the Field Manual page, the steadying rule, the Full.

The lore lines of section 10 go in with the session that builds what they describe: the fitting with 9b-2, the steadying with 9b-3.

Then item 10 (9c), its first three parts from 3.2. The campaign's session adds entering the saddle mid-field and scripted petitions.

**Decided here, without a card:** both gantries stand from the start; the staff buys upgrades; keys as in section 4; 40 m, 60 s, 85% to 15% and half for the steadying; about seven new phrase lines; no memory; no cheat; day only.

**Known traps** (from the trace of `MechBrain`):
- A staff started mid-field cancels plans older than a minute and takes over every unit. This concerns only the campaign, since in Mech mode it commands from the first second.
- A purge left on keeps the guns on the Mech's own side.
- An old Move order starts the Mech walking again by itself.
- `MatchSettings.spectate` is read in dozens of places. Mech mode needs its own switch.
- `Restart` and `LoadForMatch` must carry the mode, the seed and the fit.

## 10. The author's answers (2026-12-23)

- **His picture:** you choose Mech mode and deploy into a battle already going for seven minutes; you can assess the situation and pick the parts on points; then you control only the Mech; you can also ping and suggest, as a Mech does.
- **Steering:** the mouse, in both views.
- **The fitting:** the whole field, both sides.
- **The Mech falls:** the battle decides.
- **Skirmish:** "No. We don't mix Mech mode with normal mode." This replaces the decision of 2026-12-09 that the Mech can be entered and left in an ordinary match.
- **Campaign:** "We can do it in campaign." Missions 13 and 21D keep their switch to the saddle.
- **Sayings:** they come to you, and you decide whether to repeat them in English to the field. No speaker named. An English line with one Old Language phrase, not a whole line in it, and one such line a match, as the rule stands.
- **Steadying:** saying one steadies the men near you, but not always: it depends on their mood, the losses and so on.
- **Lore, approved as worded** (`starforge-lore.md` section 7, not yet entered):
  - *Fitting-out:* "A knight who asks to see the field first may choose the fitting himself, at the Vigilants' table, within the weight the drop allows."
  - *Knights:* "Soldiers say a line holds better when the knight has spoken to it. The orders make no claim either way."
