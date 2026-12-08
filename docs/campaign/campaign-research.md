# What makes a good RTS campaign: research record

> Gathered 2026-12-08 by a research agent (web search), condensed. It is the evidence behind [campaign-design.md](campaign-design.md), section 2. **Limits:** coverage was thin. No GDC talk or formal post-mortem was found; several articles were paywalled or cut short and are cited from search snippets (marked *snippet*). Lines marked *inference* are the researcher's reasoning, not a source's. Nothing usable was found on Company of Heroes, Age of Empires, Northgard, Sacrifice, Spellforce, Executive Assault or C&C Renegade.

## 1. Mission design
- **Each mission is its own small game, not a skirmish with a briefing.** StarCraft II's lead designer Dustin Browder: "If you wanted a Skirmish level, you'd just go play Skirmish." Its missions (rising lava, a day and night cycle, commando maps) were built on a library of a few dozen core structures, each reworked. [Game Informer, 2009](https://gameinformer.com/games/starcraft_ii_wings_of_liberty/b/pc/archive/2009/10/30/feature-lead-designer-dustin-browder-on-story-and-map-design-in-starcraft-ii)
- **Avoid the default shape** (defend to maximum supply, push, win); give each mission a twist tied to the story. [Wayward Strategy, 2018](https://waywardstrategy.com/2018/06/22/campaign-design-world/)
- **Puzzle and covert missions work as a change of pace** after runs of battles; variety of structure is what players say they like. [Game Developer](https://gamedeveloper.com/design/one-man-war-examining-single-player-rts-design-)
- **Prototype in the engine and cut.** StarCraft II missions took about two weeks to be playable and three to four months to reach quality; ideas were cut "way too often" (Browder, same interview).
- **Disliked: repetition.** They Are Billions' campaign was criticised for one mission shape and for slow hero missions; the developer later lowered difficulty and removed some time limits. [PC Gamer](https://pcgamer.com/they-are-billions-campaign-patch-alters-difficulty-time-limits)
- **Disliked: stacked pressures.** Tempest Rising players complained of timed defences and escorts piled into one mission (a Steam thread: opinion). [Steam discussion](https://steamcommunity.com/app/1486920/discussions/0/603029755512520267)

## 2. Pacing and the roster
- **Introduce a unit through a task that suits it** (StarCraft II's "Outbreak" hands over fast scouts inside a day and night timer). [PCGamesN](https://www.pcgamesn.com/starcraft-2/campaign-revisit-2026)
- **The campaign's roster need not be the multiplayer roster**, so units can be rationed by mission. [Game Developer](https://gamedeveloper.com/business/the-design-of-i-starcraft-ii-i-)
- **Build from small forces to combined arms, and watch for spikes.** Iron Harvest did the first and was still criticised for early missions that failed to sell its combat and for sudden spikes, later patched. [PC Gamer](https://www.pcgamer.com/au/iron-harvest-review), [King Art change log](https://kingart-games.com/article/108-iron-harvest-change-log-19)
- **Pace the story in mission-free time:** loading-screen narration (Warcraft III), route-map reports (Homeworld: Deserts of Kharak), a hub (StarCraft II). (Wayward Strategy, above.)
- **Small battles can be the best ones.** Tempest Rising was judged strongest in its small, lower-stakes fights. [PCGamesN](https://www.pcgamesn.com/tempest-rising/review)
- *Inference:* for 20 to 30 missions, three or more acts, one set piece an act, and a small breather after each escalation.

## 3. Tutorials
- **Reveal complexity gradually**; limit the early toolset. [Game Developer](https://www.gamedeveloper.com/business/the-importance-of-the-new-player-s-experience)
- **Tasks that force the use of a thing teach better than "build a worker" steps.** [Wayline](https://www.wayline.io/blog/tutorial-ux-stop-documenting-start-guiding) (*snippet*)
- **An optional prologue** (Warcraft III) and **tutorials hidden inside missions with no interface change** (StarCraft II) both work; shipping none is punished (Men of War). [Bit-tech](https://www.bit-tech.net/reviews/gaming/pc/men-of-war-review/1/)
- Frost Giant's view: if a game needs more than half an hour of tutorial it is too complicated; they regretted leaving onboarding to the end. [Stormgate dev post](https://devtrackers.gg/stormgate/p/fc6e43fd-our-thoughts-on-onboarding) (*snippet*)

## 4. Branching and bonus missions
- **StarCraft II: Wings of Liberty** offered two or three missions at each step; choices mostly changed companions and options, "the ending is the ending", and unchosen content could be viewed later. Real agency at low cost. (Game Informer, above.)
- **Identical missions whichever side you pick are resented** (Dawn of War II: Retribution). [Softpedia](https://www.softpedia.com/reviews/games/pc/Dawn-of-War-II-Retribution-Review-188526.shtml)
- *Inference:* exclusive missions multiply the work, so make unchosen content small, reusable or viewable later; unlock secret missions through optional objectives.

## 5. Persistence
- **A hub with upgrades and mercenaries**, kept out of multiplayer. Browder on why heroes were not on every map: lead characters on the field force missions to be designed around them and turn a death into a loss. [GamesRadar](https://www.gamesradar.com/starcraft-ii-wings-of-liberty-hands-on)
- **Homeworld carries the fleet** from mission to mission and adjusts to its size. [Wikipedia](https://en.wikipedia.org/wiki/Homeworld)
- **Carry character change forward**; a reset to the status quo reads as a sitcom. (Wayward Strategy, above.)
- *Inference:* cap what is carried and give a floor, so a player can neither snowball nor be locked out.

## 6. Story on a small budget
- **The weight comes from missions that are the plot.** Characters should change; the antagonist's power should be shown before the antagonist. (Wayward Strategy, above.)
- **A stock hero's journey was Stormgate's main story complaint**; the studio agreed and rewrote. [Stormgate developer update](https://playstormgate.com/news/stormgate-developer-update-the-road-ahead-for-campaign)
- **Half-animated briefing characters were criticised** (Tempest Rising; *snippet*). *Inference:* still portraits, in-engine lines and narration are safer than weak animation.

## 7. Direct control inside an RTS
- **Men of War's direct control** was praised as its signature and was hard to learn. [GameSpot](https://www.gamespot.com/men-of-war/reviews/men-of-war-review-6206559/?page=2)
- **Dungeon Keeper's possession**: immersive, disorienting, and with "nothing vital only it could do". [MobyGames user review](https://www.mobygames.com/game/533/dungeon-keeper-2/user-review/2553972/)
- **Giants: Citizen Kabuto** mixed shooter and strategy to good reviews and complaints about the AI. [MobyGames](https://www.mobygames.com/game/2800)
- *Inference:* keep such interludes short and specific, give them something the strategy view cannot do, and never make them a weak shooter.

## 8. Difficulty and failure
- **Optional objectives are the "too easy" valve** (StarCraft II).
- **An easy default and lenient timers** (They Are Billions added both after launch).
- **Avoid a gap between a trivial Medium and a punishing Hard** (Iron Harvest).
- *Inference:* checkpoints or saves inside missions are expected; no source on medals was found.

## 9. Common failures
- The campaign treated as training for multiplayer. (Game Developer, section 1.)
- Too little of it (Stormgate's early access: six missions, a familiar story). [GamesRadar](https://www.gamesradar.com/games/real-time-strategy/stormgate-review)
- A weak campaign around a strong core (They Are Billions).
- Spikes and one mission shape (Iron Harvest, They Are Billions).
- The same content for every faction (Retribution).
- Random maps undermining a strong world (Tooth and Tail). (Wayward Strategy.)

## The twelve rules

1. Every mission has a twist a skirmish cannot give.
2. Design maps by hand; reuse a small library of structures with different twists.
3. Introduce each unit or mechanic through a task that fits it.
4. Do not use the campaign to train for multiplayer.
5. Alternate big and small; put a puzzle, commando or hold-out after long runs of battles.
6. Prototype early and cut hard.
7. Branch cheaply (the researched preference: in the middle, with one ending).
8. Keep persistence modest and capped: no soft-locks, no snowballs.
9. Teach through play; reveal complexity gradually.
10. Let characters change; show the antagonist's power early; avoid a stock hero's journey.
11. Be forgiving by default.
12. Use direct control only where the strategy view cannot do the job (*inference*).
