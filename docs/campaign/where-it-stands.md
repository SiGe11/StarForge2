# KEEP THE NINTH: where it stands

> Handover note, 2026-12-09, brought up to phase 1 on 2026-12-23. Whoever resumes starts from this page.

## Done

- **Design written and reviewed** (2026-12-08, commit `340baca3b9`): [campaign-design.md](campaign-design.md), [campaign-story.md](campaign-story.md), [campaign-missions.md](campaign-missions.md), [campaign-scripts.md](campaign-scripts.md), [campaign-research.md](campaign-research.md). An Opus xhigh review said "fixes first"; all findings are applied.
- **The author's fourteen decisions answered on cards** (2026-12-09, commit `6be567c6a0`): design, section 12. Nothing in it is open.
- **The approved lore lines are in the lore** (same commit): sections 6, 7 and 9 of [starforge-lore.md](../lore/starforge-lore.md); the list is in the story file, section 9.
- **Backlog** items 9, 31 and 32 carry the decisions.
- **Phase 1, foundations, is built** (2026-12-23, with backlog 11): `Scripts/Game/MatchRules.cs` and `World/GameWorld.Rules.cs`; the director, triggers with phases, objectives, their panel and the dialogue strip (R1, all but the briefing); bells and deadlines on the sky's hours (R2); start forces and arrivals (R3); named units, the company roll and the fallen (R4); the per-side list of what may be raised and trained, and the lance's own switch (R6); chosen seeds with authored walls, kept house, cloisters and ore scale, and `Editor/CampaignSeeds.cs` to look for them (R7); the staff's orders hold, strike and guard (R8); the text table, `CampaignData` with its sealed save, the cheat gate and `Editor/CampaignTrials.cs`. How it works: `Assets/StarForge/Scripts/Campaign/CLAUDE.md`. No mission, no menu page and no picture is in the game: the trials play samples of their own.
- **The author's word on what a mission may use** (card, 2026-12-23): in a match without Mechs the Mech-Hunter stays against Ironclads, but not every unit need be available in every mission, and some missions have units only, no buildings. Both are switches (`SideRules.Allow`, `UnitsOnly`), the lance has its own.

## Left as it is, on purpose

- The lore's section 10 table and its "game rules the lore leans on" get the campaign's rows when the missions exist, not before.
- "Whether a swearing kept outside an order's hold holds" is on the lore's section 11 list since 2026-12-09 (the author's card): no text may answer it.
- The script writer's small inventions (scripts file, section 14) stay samples (the author's card, 2026-12-09): each is decided when the real text of its scene is written.
- The author's card of 2026-12-09: the design stops here. No further design work until he asks.

## Next (design, section 10)

1. Nothing in the campaign starts before the author says so. Backlog 9 (Mech mode, steerable inside an ordinary field) and 32 (general alliances) are built first; the campaign's phase 1 could run beside them.
2. Phase 1: done, above. Left for phase 2 on purpose: the campaign's own menu page, briefing and camp, the rival's own memory file (with the first mission she commands), portraits (`Resources/Campaign/Portraits/<speaker>`; the strip shows the star until they exist), the missions' text.
3. **Phase 2, the slice:** the tutorial and missions 1-4 with walk 1 (needs backlog 28, 29, 30). The author plays it and decides whether to go on.
