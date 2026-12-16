# Quenchstone: prompts for the pictures and the intro clip

Written 2026-11-22 for Google Gemini, against `starforge-lore.md` beside this file.

**How to use.** Every prompt below is complete: copy the whole block, attach the file it names, send.
Nothing has to be put together from pieces. Save what Gemini returns under the file name given, in
`Art/Source/llm/lore/` (the folder exists and is not committed). The game's copies are made from
there, and each one is recorded in `THIRD-PARTY.md` with the tool and the date.

| # | What | Needed? | Attach | Save as |
|---|---|---|---|---|
| 1 | Key art with the Brightest Star | yes | `Assets/StarForge/UI/Art/keyart.jpg` | `keyart_star.png` |
| 2 | Plate: the Quenching | optional | the result of prompt 1 | `plate_quenching.png` |
| 3 | Plate: the two hands | optional | the result of prompt 1 | `plate_two_hands.png` |
| 4 | Plate: vespers in two camps | optional | the result of prompt 1 | `plate_vespers.png` |
| 5 | Plate: the gantry | optional | the result of prompt 1 | `plate_gantry.png` |
| 6 | Intro clip, ten seconds | optional | the result of prompt 1 | `intro.mp4` |
| 4 (v2) | Plate: vespers, redone for the lore of 2026-11-23 | **yes** (the old plate shows a male celebrant and knights' plate) | `keyart_star.jpg` and `ref_iron_trooper.png` | `plate_vespers_v2.png` |
| 12 | Touch-up: seal the core, light the beacon (gantry plate) | **yes** (a core is never shown) | `plate_gantry.jpg` | `plate_gantry_v2.png` |
| 13 | Plate: the Taking of the Light | new, wanted | `keyart_star.jpg` and `plate_two_hands.jpg` | `plate_taking.png` |
| 14 | Plate: the iron | new, wanted | `keyart_star.jpg` and `ref_iron_trooper.png` | `plate_iron.png` |
| 24 | Concept sheet: the iron | made 2026-12-15 | nothing | `Art/Source/llm/ConceptArt/iron_sheet.jpg` |
| 25 | Concept sheet: the iron's six trades | made 2026-12-15 | nothing | `Art/Source/llm/ConceptArt/iron_trades_sheet.jpg` |
| 26 | Concept sheet: the Mauler | made 2026-12-15 | nothing | `Art/Source/llm/ConceptArt/mauler_sheet.jpg` |
| 27 | Concept sheet: the Lancer | made 2026-12-15 (sent again; kept as a 1456 x 834 capture of the app's viewer, the original would not save) | nothing | `Art/Source/llm/ConceptArt/lancer_sheet.jpg` |
| 28 | Concept sheet: the Digger | made 2026-12-15 | nothing | `Art/Source/llm/ConceptArt/digger_sheet.jpg` |
| 29 | Concept sheet: the Kestrel | made 2026-12-15 | nothing | `Art/Source/llm/ConceptArt/kestrel_sheet.jpg` |
| 30 | Concept sheet: the Ironclad | made 2026-12-15 | nothing | `Art/Source/llm/ConceptArt/ironclad_sheet.jpg` |
| 31 | Concept sheet: the Foundry | made 2026-12-15 | nothing | `Art/Source/llm/ConceptArt/foundry_sheet.jpg` |
| 32 | Concept sheet: the Garrison | made 2026-12-15 | nothing | `Art/Source/llm/ConceptArt/garrison_sheet.jpg` |
| 33 | Concept sheet: the Workshop | made 2026-12-15 | nothing | `Art/Source/llm/ConceptArt/workshop_sheet.jpg` |
| 34 | Concept sheet: the Armory | made 2026-12-15 | nothing | `Art/Source/llm/ConceptArt/armory_sheet.jpg` |
| 35 | Concept sheet: the Airfield | made 2026-12-15 | nothing | `Art/Source/llm/ConceptArt/airfield_sheet.jpg` |
| 36 | Concept sheet: the Aegis | made 2026-12-15 | nothing | `Art/Source/llm/ConceptArt/aegis_sheet.jpg` |
| 37 | Concept sheet: the Swift | made 2026-12-15 | nothing | `Art/Source/llm/ConceptArt/swift_sheet.jpg` |
| 38 | Concept sheet: the Mech-Hunter | made 2026-12-15 | nothing | `Art/Source/llm/ConceptArt/mechhunter_sheet.jpg` |
| 39 | Concept sheet: the Mech | made 2026-12-15 | nothing | `Art/Source/llm/ConceptArt/mech_sheet.jpg` |
| 40 | Concept sheet: the Mech's three torsos | made 2026-12-15 | nothing | `Art/Source/llm/ConceptArt/mech_frames_sheet.jpg` |
| 41 | Concept sheet: the Mech's four undercarriages | made 2026-12-15 | nothing | `Art/Source/llm/ConceptArt/mech_legs_sheet.jpg` |
| 42 | Concept sheet: the Mech's eight weapons | made 2026-12-15 | nothing | `Art/Source/llm/ConceptArt/mech_weapons_sheet.jpg` |

The key art is the title screen's background. The four plates are for the Field Manual's Chronicle
page. The intro clip plays once before the title and can be skipped.

Before a result is committed: the repository is public, so check that your Gemini plan lets you
redistribute what it makes.

---

## 1. Key art with the Brightest Star (needed)

Attach `Assets/StarForge/UI/Art/keyart.jpg`. Save the result as `Art/Source/llm/lore/keyart_star.png`.

```text
Edit the attached painting. Keep everything exactly as it is: the composition, the colours, the
brushwork, the image size and the wide 16:9 shape. Make only these three additions.

1. Add one brilliant blue-white star low in the clear band of sky just above the horizon, a little
left of centre. It is far brighter than anything else in the sky, with a faint four-point glint and
a soft halo. Add a faint reflection of it in each of the two lakes.

2. On the near grassy slope at the left, add a tumbled dry-stone field wall and the roofless corner
of a small stone farmhouse with a young birch tree growing inside it. They are old, mossy and half
sunk into the grass, small in the picture, and painted in the same style as the rocks around them.

3. On the walking war machine that stands on the ridge at the right, add a cloth standard hanging
from a crossbar on its back, as a dark silhouette like the machine itself.

Do not add any text, letters, logos or watermark. Do not change the two small armies, the glowing
crystals, the lakes, the road, the cliffs, the fire or the clouds. Do not brighten the picture: the
dark edges and the calm dark sky at the top must stay as they are, because a title is laid over them.
```

---

## 2. Plate: the Quenching (optional)

Attach the finished key art from prompt 1. Save as `Art/Source/llm/lore/plate_quenching.png`.

```text
Paint a new picture in exactly the style of the attached painting: the same painterly digital
matte-painting brushwork, the same muted palette of slate blue, moss green and weathered grey stone
with small accents of ember orange, the same soft haze and the same dark vignette toward every edge.
Use the attached painting only for its style. The new picture shows a different scene. Wide 16:9.

The scene: night on a bare hilltop. In the middle stands a small stone hearth, no larger than a
village smithy's, open to the sky. Its fire is white-gold like sunlight, steady and without smoke,
and it is failing: only the last of it is left, low in the hearth, and the stone is already going
dark. Nine armoured guards stand in a ring round the hearth with their backs to us, each with a
small oil lamp at his feet. Eight of the lamps have burnt out. The ninth is still alight. In the
valley far below, the lights of a city are going out one district at a time. Overhead there is one
brilliant blue-white star with a faint four-point glint, far brighter than the others. The mood is
silent, still and grave: gold draining away into black.

The lower third of the picture is darker and quiet, so that text can be laid over it. No text, no
letters, no logos, no watermark. No modern objects. No magic effects, no beams, no spells: this is a
craftsman's hearth going out. No faces are visible.
```

---

## 3. Plate: the two hands (optional)

Attach the finished key art from prompt 1. Save as `Art/Source/llm/lore/plate_two_hands.png`.

```text
Paint a new picture in exactly the style of the attached painting: the same painterly digital
matte-painting brushwork, the same muted palette of slate blue and weathered grey stone with small
accents of warm lamplight, the same soft haze and the same dark vignette toward every edge. Use the
attached painting only for its style. The new picture shows a different scene. Wide 16:9.

The scene: a vast, plain stone hall at night, open to the sky through one round opening in the roof.
Under the opening two figures stand apart, facing each other across an empty stone table. On the
left is a tall woman veiled in white cloth from the crown of her head to the floor, so that her face
cannot be seen at all; she holds a tall staff topped with a small lamp. On the right is a weathered
war-leader in dark riding armour and a heavy fur-collared cloak, bare-headed, with no crown, his
face in shadow. On the table between them lie two unbroken wax seals and one blank unsigned sheet.
Through the round opening above them shines one brilliant blue-white star with a faint four-point
glint. Neither figure is looking at the other. Cold lamplight, long shadows, great stillness.

The lower third of the picture is darker and quiet, so that text can be laid over it. No text, no
letters or writing on the sheet, no logos, no watermark. No modern objects. No magic effects.
```

---

## 4. Plate: vespers in two camps (v2 needed)

**Redone 2026-11-23** for the expanded lore: the clergy are women and veiled, soldiers wear the
iron (the headless suit of the game's infantry model), and only soldiers who took the second oath
wear a cape. The first plate (a bald man as celebrant, knights' plate, a cape on everyone) no longer
fits.

Attach `Art/Source/llm/lore/keyart_star.jpg` (for the style) and
`Art/Source/llm/lore/ref_iron_trooper.png` (the soldier's armour, a render of the game's model).
Save the result as `Art/Source/llm/lore/plate_vespers_v2.png`.

```text
Paint a new picture in exactly the style of the attached painting: the same painterly digital
matte-painting brushwork, the same muted twilight palette of slate blue, moss green and weathered
grey stone, the same soft haze and the same dark vignette toward every edge. Use the attached
painting only for its style. The new picture shows a different scene. Wide 16:9.

The second attached picture shows only the soldiers' armour: copy that armour's shape, not that
picture's style.

The scene: dusk on a northern moorland. In the foreground is an army camp whose lamps and markings
are clear blue. Soldiers kneel in rows, seen from behind. Every soldier wears the same bulky suit
of grey plate armour with no helmet and no visible head: the face is hidden behind a narrow slit
high in the breastplate, the shoulder guards are large and painted blue, and two short slim masts
rise from the back plate. A few of the soldiers, not most, wear an ankle-length blue cloth cape
with a thin bronze edge over the armour. In front of them stands a celebrant, a woman in a long
white linen robe girded with a gold cord, a stiff gold mantle over it, and a white veil that falls
from her head to her waist so that her face is not seen. She raises a small oil hand-lamp toward
the sky, and a thin thread of incense rises beside her. Low heavy tanks are parked at the edge of
the camp with their guns lowered. Across a shallow valley, small and far away, a second camp whose lamps are
orange-red is doing exactly the same thing at the same moment: the same kneeling rows in the same
armour, the same veiled celebrant, the same raised lamp. Between the two camps lies dark ground with a few clusters of softly glowing pale teal
crystals. Above both camps is the first star of the evening: one brilliant blue-white star with a
faint four-point glint.

The two armies have identical equipment; only the colour differs. The lower third of the picture is
darker and quiet, so that text can be laid over it. No text, no letters, no logos, no watermark. No
modern objects. No faces turned to the viewer.
```

---

## 5. Plate: the gantry (optional)

Attach the finished key art from prompt 1. Save as `Art/Source/llm/lore/plate_gantry.png`.

```text
Paint a new picture in exactly the style of the attached painting: the same painterly digital
matte-painting brushwork, the same muted twilight palette of slate blue and weathered steel grey
with small accents of ember orange, the same soft haze and the same dark vignette toward every edge.
Use the attached painting only for its style. The new picture shows a different scene. Wide 16:9.

The scene: dusk at the edge of a military base. A tall steel gantry stands on a landing pad under
floodlights. In the gantry stands a walking war machine nine metres tall, angular and worn, with the
armour plates of its chest swung open. Deep inside the open chest, behind a metal grille, sits an
old dark-metal object about the size of a barrel with a faint, steady light inside it, like a banked
ember; it does not glow brightly. On a service platform level with the chest stands a knight in
plain dark armour with the helmet held under one arm, turned away from us so that the face is not
seen, resting one bare hand on the grille. A cloth standard hangs from a crossbar on the machine's
back. Far overhead are the small running lights of ships in orbit, and one brilliant blue-white
star with a faint four-point glint.

The lower third of the picture is darker and quiet, so that text can be laid over it. No text, no
letters, no logos, no watermark. No screens or holograms. No magic effects.
```

---

## 6. Intro clip, ten seconds (optional)

Two complete versions. Use A unless you want cuts: it starts from the key art and the camera never
moves, so its last frame is the title screen's background and the clip can end straight into the
menu. If your plan's clips are shorter than ten seconds, send the prompt as it is.

### 6A. The key art comes alive (recommended)

Attach the finished key art from prompt 1 as the starting image. Save as `Art/Source/llm/lore/intro.mp4`.

```text
Make a 10-second video from the attached painting, in the same painterly style. Wide 16:9. The
camera is locked off and does not move, zoom or cut at any time: the first frame and the last frame
have exactly the framing of the painting. Only things inside the scene move.

Seconds 0 to 3: dusk, very still. Clouds drift slowly. The single blue-white star above the horizon
brightens and gives a soft four-point glint. The pale teal crystals in the foreground rocks grow
brighter and dimmer slowly, like breathing. Mist moves over the two lakes.

Seconds 3 to 7: between the two small armies in the valley, thin lines of tracer fire begin to
flicker, blue from the left army and orange-red from the right. A few small muzzle flashes. The
smoke from the burning wood on the right leans with the wind.

Seconds 7 to 10: the walking war machine on the ridge at the right turns its head toward the valley
and takes one slow, heavy step; the cloth standard on its back stirs. The star glints once more.
Hold still on the last frame.

Sound: wind over open ground; far away, a low choir chanting without instruments and without words;
distant gunfire starting at second 3; one deep footfall at second 8. A calm, dry, low narrator
speaks once, slowly, between seconds 1 and 7: "One army. One oath. And a fire no one living has seen."
No other speech. No music with drums.

No text, no titles, no subtitles, no logos, no watermark anywhere in the video. No magic effects,
no beams, no explosions in the foreground. Keep the picture as dark and muted as the painting.
```

### 6B. Three cuts, from text alone

Nothing to attach. Save as `Art/Source/llm/lore/intro.mp4`.

```text
Make a 10-second cinematic video in the style of animated painterly matte paintings, like high-end
strategy-game key art brought to life: visible brushwork, a muted twilight palette of slate blue,
moss green and weathered grey with small accents of ember orange and pale teal light, soft haze,
dark vignette at the edges. Not photorealistic, not cartoon. Wide 16:9. Three shots.

Shot 1, seconds 0 to 3: a black night sky. One brilliant blue-white star appears and steadies, with
a faint four-point glint. The camera tilts slowly down to a northern moorland valley at dusk: spruce
woods, grey cliffs, two small lakes, clusters of softly glowing pale teal crystals in the dark
rocks. In the valley two small army camps face each other, one lit with blue lamps and one with
orange-red lamps, with identical low heavy tanks and armoured infantry, a few of them in ankle-length capes.

Shot 2, seconds 3 to 7: a walking war machine nine metres tall, angular and worn, falls out of the
dusk clouds on retro-rockets and lands beside a floodlit steel gantry in a blast of dust. It
straightens. A cloth standard unfurls from a crossbar on its back. Soldiers in blue-shouldered armour look up at
it from the height of its knees.

Shot 3, seconds 7 to 10: wide over the whole valley. Thin lines of blue and orange-red tracer fire
flicker between the two camps. A spruce wood is burning on the right, the smoke leaning with the
wind. The war machine stands as a dark silhouette on a ridge at the right. The blue-white star
shines above the horizon. Hold on this view.

Sound: wind; a low choir chanting without instruments and without words; the roar of the rockets and
a heavy landing in shot 2; distant gunfire in shot 3. A calm, dry, low narrator speaks once, slowly,
over shots 1 and 2: "One army. One oath. And a fire no one living has seen." No other speech.

No text, no titles, no subtitles, no logos, no watermark anywhere in the video. No magic effects,
no energy beams, no modern Earth vehicles or buildings. The two armies have identical equipment;
only their colour differs.
```

If the narrator's voice comes out badly, delete the two sentences about the narrator and send the
prompt again; the line can be added later, or left out.

---

## Results, 2026-11-22 (Google Gemini)

All five pictures came back at 2752 x 1536 as JPG and the clip at 1280 x 720, 24 frames a second,
10 seconds, with sound. Kept in `Art/Source/llm/lore/`.

| File | Verdict |
|---|---|
| `keyart_star.jpg` | In the game since 2026-11-22 as `Assets/StarForge/UI/Art/keyart.jpg`. Used as it is: the star with its reflections, the farmhouse and wall, the standard. The dark areas the title sits on are unchanged (mean luminance within 0.007 of the old picture). |
| `plate_two_hands.jpg` | Good as it is. (All four plates are scaled to 1024 x 572 for the game.) |
| `plate_vespers.jpg` | Good as it is. Replaced on 2026-11-23 by `plate_vespers_v2.jpg` (the lore's new rules). |
| `plate_vespers_v2.jpg` | 2026-11-23, from prompt 4 v2. Soldiers in the iron (masts, blue shoulders, no heads), one in a cape, the celebrant a woman veiled to the waist with a gold cord; the red camp mirrors it. No gold mantle on her: accepted. In the game as `plate_vespers.jpg`. |
| `plate_gantry_v2.jpg` | 2026-11-23, from touch-up 12. The casket behind the grille is closed and dark; a beacon on the gantry's top throws a straight beam up. In the game as `plate_gantry.jpg`. |
| `plate_taking.jpg` | 2026-11-23, from prompt 13. Veiled clergy pass the flame through the open screen to kneeling women and men; nearly every lamp is already lit (the prompt asked for the light spreading back): accepted. In the game beside "Two tongues". |
| `plate_iron.jpg` | 2026-11-23, from prompt 14. Five empty suits of the iron, blue worn to grey, a red shoulder being repainted. In the game beside "The iron". |
| `plate_gantry.jpg` | First version: a hand gripped the grille from inside the chest (touch-up 7). Second version, 23:04: the hand is gone, and the core behind the grille went with it, so the chest is empty. Touch-up 9 below puts the core back. Third version, 23:08: the core is back behind the grille and there is no hand. Good as it is. |
| `plate_quenching.jpg` | Usable. A second small star sits beside the Brightest Star, the hearth's fire is orange, and every lantern is lit. Touch-up 8 below, optional. |
| `plate_quenching_v2.jpg` | 2026-11-23, from touch-up 8. The hearth's fire is white-gold and the smoke is gone, which was the point; the nine guards and the city are unchanged. The small second star is fainter but still there, and several lanterns are still lit: neither shows at the size the Chronicle page draws the plate. This is the version prepared for the game. |
| `order_standards.jpg` | 2026-11-23, from prompt 10. Eight banners in the order asked, on plain green, seven of them right: ring, unlit lantern, nine stars with the last one solid (eight-pointed, not four), plain black, broken crown, horizon line, hammer. The Emberguard's ember came out as a flame with a heart shape in it (the prompt's own word "heart" did that), and the Broken Crown's banner has a darker band down its whole height: touch-up 11 below. The banners are about 5:4, not twice as tall as wide; each standard is rebuilt at the Mech banner's proportions from its device and field, so that does not matter. |
| `order_standards_v2.jpg` | 2026-11-23, from touch-up 11. The Emberguard's ember is a glowing coal now and the Broken Crown's field is one even brown, as asked. The edit also scattered five crosses and a star over the Wardens' horizon. So the game's texture takes seven banners from this sheet and the Wardens' from the first one (`Tools/pack_standards.py`, `KEEP_FIRST`); all eight are right in it. |
| `intro.MP4` | Prepared for the game as a 1280 x 712 copy (the pale rows at the bottom cropped off; nothing else changed). The camera holds still as asked. By the end a second, larger war machine has walked in at the right edge, so the last frame is not the key art. A thin pale line runs along the bottom edge (cropped when the clip is prepared for the game). |

## 7. Touch-up: the hand in the gantry plate

Attach `Art/Source/llm/lore/plate_gantry.jpg`. Save the result over it, as `plate_gantry.jpg`.

```text
Edit the attached painting. Keep everything exactly as it is except for one thing. Inside the open
chest of the war machine, at the right-hand side of the opening, a human hand is gripping the bars of
the grille from the inside. Remove that hand completely and paint the grille bars and the dark
interior where it was. Nobody is inside the machine.

The knight standing on the platform at the left stays exactly as he is. Do not change anything
else: the same image size, the same wide 16:9 shape, the same colours and brushwork. No text, no
letters, no logos, no watermark.
```

## 8. Touch-up: the Quenching plate (optional)

Attach `Art/Source/llm/lore/plate_quenching.jpg`. Save the result beside it, as
`plate_quenching_v2.jpg`: the current plate is usable and stays until the new one has been checked
(the gantry plate lost its core to an edit saved over the original).

```text
Edit the attached painting. Keep everything exactly as it is except for these three changes.

1. Remove the small second star just to the lower right of the large blue-white star, so that the
large star is the only bright star in the sky.

2. Change the small fire in the stone hearth from an orange wood fire to a white-gold light like
sunlight: steady, low, without flames licking upward and without smoke. Remove the wisp of smoke
rising beside the hearth.

3. Small lanterns stand on the ground around the ring of guards. Leave exactly one of them alight,
the one nearest the bottom of the picture. Make all the others dark and unlit, with no glow.

Do not change anything else: the same nine guards, the same city in the valley, the same image
size, the same wide 16:9 shape, the same colours and brushwork. No text, no letters, no logos, no
watermark.
```

## 9. Touch-up: put the core back in the gantry plate

Attach `Art/Source/llm/lore/plate_gantry.jpg` (the version without the hand). Save the result over it.

```text
Edit the attached painting. Keep everything exactly as it is except for one thing. Behind the bars
of the grille in the open chest of the war machine, the interior is empty and dark. Put back what
belongs there: in the middle of the dark interior, behind the bars, an old dark-metal object about
the size of a barrel, rounded like a lidded urn, with a small window in its side through which a
faint, steady, warm orange light shows, like a banked ember. The light is dim: it touches only the
nearest bars and does not glow brightly. No hand, no person and no face inside the machine.

The knight on the platform, the gantry, the standard, the sky and everything else stay exactly as
they are: the same image size, the same wide 16:9 shape, the same colours and brushwork. No text,
no letters, no logos, no watermark.
```

## 10. Sheet: the eight orders' standards (for the Mech's banner)

Attach nothing. Save as `Art/Source/llm/lore/order_standards.jpg`. The banners are cut out of the
sheet by their place in it, so the order matters: top row Ashen Covenant, Iron Lantern, Ninth
Vigil, Sable Oath; bottom row Broken Crown, Emberguard, Wardens of the Long Night, Brazen Host.
The lore names no field colour for the Ninth Vigil and the Broken Crown: dark plum and dark brown
are chosen here to keep clear of the wings' blue and red.

```text
Paint one flat reference sheet showing eight cloth banners, for use as game textures. Wide 16:9.

Layout: the eight banners stand in two rows of four, evenly spaced, none touching, all exactly the
same size and shape. Each banner is a tall plain rectangle, about twice as tall as it is wide, with
straight edges and square corners. Every banner is seen exactly from the front, perfectly flat, as
if pinned to a board: no folds, no ripples, no perspective, no pole, no cords, no tassels, no
fringe. The light is even and shadowless. Behind the banners the whole background is one flat,
solid, bright green with nothing else on it and no shadows.

Style: heavy woven wool with the device sewn on as applique and thick embroidery thread. Flat,
bold, simple heraldry that reads from far away: one device per banner, centred, about half the
banner's width, in one or two flat colours. The cloth is muted and a little worn and faded, never
shiny. Each banner has the same narrow stitched hem all round, in a slightly darker tone of its own
field colour.

Top row, left to right:
First banner: ash-grey field. A plain white ring: a thick open circle, nothing inside it.
Second banner: pale bone-white field. A black hand lantern in silhouette, with a ring handle on
top. It is unlit: no flame and no glow, and its panes show the pale field through them.
Third banner: very dark plum-violet field. Nine small four-pointed stars in bone white, in three
rows of three. Eight of them are thin outlines only, hollow. The ninth, at the bottom right, is
solid.
Fourth banner: plain black field with no device at all, only the woven black cloth and its hem.

Bottom row, left to right:
Fifth banner: dark brown field. A simple crown in tarnished gold, split cleanly down the middle
into two halves that stand a little apart, with a clear gap of brown between them.
Sixth banner: black field. One small glowing ember in orange: a single rounded coal shape, solid
orange with a paler yellow-orange heart. No flames, no sparks, no rays.
Seventh banner: dark slate-grey field. One thin pale horizontal line across the full width of the
banner, a little below the middle, like a far horizon. Nothing else.
Eighth banner: charcoal field. A smith's hammer in brass yellow, upright, its head at the top and
its straight handle below.

No blue and no red anywhere. No text, no letters, no numbers, no labels, no logos, no watermark. No
people, no hands, no objects other than the eight banners.
```

## 11. Touch-up: the ember and the brown banner in the orders' sheet

Attach `Art/Source/llm/lore/order_standards.jpg`. Save the result beside it, as
`order_standards_v2.jpg`.

```text
Edit the attached picture of eight cloth banners. Keep everything exactly as it is except for these
two changes.

1. The banner in the bottom row, second from the left, is black with a small orange flame that has
a heart shape inside it. Replace that flame with a single ember: one small glowing lump of coal, a
rounded, slightly irregular oval lying on its side, about as wide as the flame was. It is solid
ember orange, brighter and more yellow toward its middle and darker orange at its edge. It is not a
flame: no pointed tip, no tongues, no heart shape, no sparks, no rays. It is sewn on as applique
like the devices on the other banners. The black field and its hem stay as they are.

2. The banner in the bottom row at the far left is dark brown with a gold crown in two halves. A
darker vertical band runs down the whole height of this banner through its middle. Remove that
band, so that the field is one even dark brown from edge to edge. The two halves of the crown stay
exactly where they are, with the gap of plain brown between them.

Do not change anything else: the other six banners, the green background, the layout, the image
size and the wide 16:9 shape all stay the same. No text, no letters, no numbers, no logos, no
watermark.
```

---

## 12. Touch-up: seal the core and light the beacon in the gantry plate (needed)

The lore of 2026-11-23: no core is ever shown (it rides sealed in a reliquary), and a gantry is a
cradle and a beacon. Attach `Art/Source/llm/lore/plate_gantry.jpg`. Save the result as
`Art/Source/llm/lore/plate_gantry_v2.png`.

```text
Edit the attached painting. Keep everything exactly as it is except for two things.

First: behind the bars of the grille in the open chest of the war machine, the old dark-metal
object is now completely closed and dark. It is a sealed casket of dark, worn metal, rounded like a
lidded urn, with no window, no opening and no light of any kind. The bars of the grille are lit only
by the floodlights, as the rest of the machine is.

Second: on the very top of the steel gantry, at its highest point, add one beacon: a single round
lamp on a short mast, giving a steady pale white light and a thin straight beam that points up into
the sky. It is plainly a signal, calm, not a searchlight sweeping about.

The knight on the platform, the machine, the standard, the sky, the star and everything else stay
exactly as they are: the same image size, the same wide 16:9 shape, the same colours and brushwork.
No text, no letters, no logos, no watermark.
```

---

## 13. Plate: the Taking of the Light (new)

Attach `Art/Source/llm/lore/keyart_star.jpg` (for the style) and
`Art/Source/llm/lore/plate_two_hands.jpg` (the stone hall and the round opening in its roof).
Save the result as `Art/Source/llm/lore/plate_taking.png`.

```text
Paint a new picture in exactly the style of the first attached painting: the same painterly
digital matte-painting brushwork, the same muted palette of slate blue and weathered grey stone,
warmed here by small lamp flames, the same soft haze and the same dark vignette toward every edge.
Take the stone architecture from the second attached painting. The new picture shows a different
scene. Wide 16:9.

The scene: night inside a long hall of dark stone with no seats. High above the far end is a round
opening in the roof, through which one brilliant blue-white star with a faint four-point glint
shines down. Across the hall stands a tall pierced stone screen hung with small lamps and with
painted gold-ground panels showing only stars, no figures; the two doors in its middle stand open.
Through the open doors come women of the clergy in long white linen robes girded with gold cords,
each veiled in white from the head to the waist so that no face is seen. The foremost holds out a
small lit oil lamp and is touching its flame to the wick of a lamp held up by a kneeling worshipper.
The worshippers, ordinary women and men in plain dark clothes, kneel on the stone floor in rows,
seen from behind and the side, each holding a small clay lamp: the lamps nearest the screen are
already lit, those further back are still dark, so the light visibly spreads from lamp to lamp
toward the viewer. A thin haze of incense hangs in the air. The hall is otherwise dark.

The lower third of the picture is darker and quiet, so that text can be laid over it. No text, no
letters, no logos, no watermark. No faces turned to the viewer. No magic effects: every light is an
ordinary small flame or the star.
```

---

## 14. Plate: the iron (new)

Attach `Art/Source/llm/lore/keyart_star.jpg` (for the style) and
`Art/Source/llm/lore/ref_iron_trooper.png` (the soldiers' armour, a render of the game's model).
Save the result as `Art/Source/llm/lore/plate_iron.png`.

```text
Paint a new picture in exactly the style of the first attached painting: the same painterly
digital matte-painting brushwork, the same muted twilight palette of slate blue, moss green and
weathered grey, the same soft haze and the same dark vignette toward every edge. The second
attached picture shows only the armour: copy that armour's shape, not that picture's style. Wide
16:9.

The scene: dusk in a field workshop under an open-sided canvas awning at the edge of a camp on a
northern moorland. Five empty suits of heavy grey plate armour stand on wooden frames in a row, each
exactly like the attached armour: bulky, with no helmet and no head, a narrow slit high in the
breastplate where the eyes would be, large shoulder guards, and two short slim masts on the back.
The suits are old and much mended: scratched, dented, patched. Their shoulder guards are painted
blue, but where the paint has worn away the same plain grey shows underneath. On the nearest suit a
soldier in plain work clothes, seen from behind, is painting over an orange-red shoulder guard with
blue, so that half of it is still red. Paint pots and brushes stand on a bench. Beyond the awning,
far away, are the camp's blue lamps, and in the sky one brilliant blue-white star with a faint
four-point glint.

The lower third of the picture is darker and quiet, so that text can be laid over it. No text, no
letters, no numbers, no logos, no watermark. No faces turned to the viewer.
```

---

## 15. Texture: hull plating (new)

Made 2026-12-03 in the Gemini app (Nano Banana 2 Lite, 1:1, 1024 px), by Claude on the author's
account. Save as `Art/Source/llm/hull_plating.jpg`; `Tools/pack_plating.py` makes `armor.png` and
`armor_n.png` from it. Used in the game as plating texture, not as a picture: the shader takes only
its light and dark, so its colour does not matter.

```text
Seamless tileable texture, square, viewed perfectly straight-on (orthographic, no perspective), flat
even shadowless lighting, no vignette: painted steel armour plating of a heavy armoured war machine.
Four to six large rectangular steel plates of different sizes fill the square, joined by thin
recessed seams; short rows of small flush rivets along some seams; one small inset access panel.
Fine paint scratches, chipped paint along some plate edges showing a little bare metal, faint
vertical rain streaks and light dust. Neutral mid-grey paint with almost no colour, even overall
brightness across the whole image, low contrast between plates. Must tile seamlessly on all four
edges. No text, no numbers, no symbols, no logos, no hazard stripes, no bolts or anything casting
shadows.
```

---

## 16. Texture: blasted crater soil (new)

Made the same way. Save as `Art/Source/llm/crater_soil.jpg`; `Tools/blender/pack_turf.py` makes
`ground_crater.jpg` from it (detail over its own mean: the shader keeps the crater's colours).

```text
Seamless tileable texture, square, top-down orthographic view straight down, flat overcast
shadowless lighting, no vignette: freshly blasted battlefield earth inside a shell crater. Broken,
churned dark brown soil with clods of turned earth, small stones and grit, a few charred wood
splinters and fine dark soot dust spread through it. Even density over the whole image, no single
crater shape, no centre focus, no horizon, no grass, no water, no metal, no objects, no text.
Natural colour, medium-dark, moderate contrast. Must tile seamlessly on all four edges.
```

---

## 17. UI: the HUD's panel frame (new)

Made the same way. Save as `Art/Source/llm/hud_frame.jpg`; `Tools/pack_hud_frame.py` cuts the
9-slice `UI/Hud/hud_frame.png` from its top-left quarter, mirrored (a generated picture is never
exactly symmetric).

```text
Game user-interface element, straight front view, perfectly symmetric left-right and top-bottom,
centred on a plain pure black background: one empty square panel frame for a science-fantasy
strategy game HUD. The frame is a narrow border of dark blued gunmetal iron with a small bevel, a
thin inlaid enamel line of pale star-blue (#a8d4ff) running just inside the outer edge, and four
identical small angular corner plates, each with one tiny rivet. The straight sides are plain and
uniform along their whole length so they can be stretched. The inside of the frame is completely
empty flat black. Border thickness about 4% of the image width. Light wear only. No gold, no
orange, no text, no symbols, no glow, no drop shadow.
```

---

## 18. Menu: the opponent's three dossier portraits (new)

Made 2026-12-03 in the Gemini app (16:9, 1376×768), by Claude on the author's account. They replace
the 2026-11-20 holograms: the lore's opponent is a staff with the Annalists' dossier, not a
hologram. Save as `Art/Source/llm/portraits/opponent_<grade>_v1.jpg`; `Tools/pack_portraits.py`
makes `UI/Art/opponent_<grade>.jpg` (1408×768) from them and turns the Veteran's trim from gold to
bronze (Gemini kept the gold). The grade shows in the cape: none for the Recruit, bronze trim for
the Veteran, gold for the Commander, and in the wear.

**Commander.** Attach `Assets/StarForge/UI/Art/plate_iron.jpg` (for the style) and a front and
back render of the rigged Trooper with orange-red shoulders (for the armour's shape).

```text
Paint a new picture in exactly the style of the first attached painting: the same painterly digital
matte-painting brushwork, the same muted twilight palette of slate blue, moss green and weathered
grey, the same soft haze and the same dark vignette toward every edge. The second attached picture
is only a plain render of the armour (front and back): copy that armour's shape, not that picture's
style. Wide 16:9.

A dossier portrait of an enemy field officer, seen from the waist up, facing the viewer with a
slight three-quarter turn, centred, standing still at dusk at the edge of a camp on a northern
moorland. The officer wears the iron, exactly like the attached armour: a bulky suit of heavy plate
with no helmet and no head at all; on top of the breastplate a raised block with one narrow
horizontal eye slit, dark with a faint pale glint; large boxy shoulder guards painted orange-red;
two short slim black masts rising from the back plate behind the shoulders. The plate is plain old
grey steel, very old and much mended: dents, deep scratches, welded patches, rows of rivets, the
orange-red paint on the shoulders chipped down to the grey and painted over again in layers. Over
the shoulders, falling behind the back, hangs a heavy cape of orange-red cloth, worn and weathered,
edged with a narrow gold trim. Far behind, soft and out of focus, a few orange-red camp lamps and
the dark line of tents under the dusk sky. The eye slit and the shoulders sit in the upper middle
of the picture and the masts reach toward the top edge. The lower third of the picture is darker
and quiet. No text, no letters, no numbers, no logos, no badges, no insignia, no watermark. No face,
no head, no helmet, no visor, no weapon.
```

**Veteran.** In the same chat, right after the Commander:

```text
Now paint the same picture again: the same officer in the same iron, the same framing, pose, light,
background and painting style. Change only this: the cape's narrow trim is dull bronze instead of
gold, and the iron is less worn than in this picture: fewer patches and fewer deep scratches, the
orange-red paint on the shoulder guards mostly whole and chipped only along the edges. Still no
text, no letters, no head, no face, no helmet, no weapon.
```

**Recruit.** A new chat with nothing attached. Every chat that carried an attachment or a
companion request refused here ("the interests of third-party content providers"), even when told
the painting is the author's own. Send this, then the correction below it:

```text
A dark, moody, painterly digital painting for a strategy game's menu, a dossier portrait: a newly
sworn officer in a bulky suit of heavy grey plate armour, seen waist up, facing the viewer straight
on, centred. The armour has no head, no helmet and no neck: the breastplate is one tall slab whose
top edge rises into a short, wide, flat-topped box, flush with the front of the chest plate and as
wide as a third of the chest, with one narrow dark horizontal eye slit across it, like a tank's
raised visor block built into the torso. Very large boxy orange-red shoulder guards, square and
flat-topped, freshly painted and whole. The grey plate freshly repainted, a few faint old
scratches. Exactly two short slim black masts rising from the back plate, one behind each shoulder
guard. No cape, no cloak. Dusk at the edge of a moorland camp, soft out-of-focus lamps and canvas
tents behind, cold blue-grey sky, haze, heavy brushwork, a dark vignette to the edges. No people,
no text, no letters, no logos, no insignia, no face, no weapon. Wide 16:9 landscape.
```

```text
Good, keep everything, but change three things. Zoom out a little so the whole figure from the top
of the masts to the waist fits with dark sky above. Make the raised eye-slit block much lower and
wider: a squat box only about half as tall as it is wide, its top no higher than the tops of the
shoulder guards, its front face slanting back a little, sitting directly on the breastplate so it
reads as part of the chest armour and never as a helmet or a head. Keep exactly two slim black
masts behind the shoulders. Wide 16:9.
```

Check: no head, helmet or neck (the first Recruit put the block on a collar ring and read as a
head); exactly two masts; the block no taller than the guards; no cape on the Recruit; no text.
The Recruit is framed closer than the other two (accepted: the tiles crop from the top).

---

## 19. UI: the command cards' emblems (new)

Twenty emblems for the command card (the Armory's and the Mech Bay's upgrades, the orders), four to
a picture in a 2 x 2 grid on black, all in one chat so the style holds. Save each as
`Art/Source/llm/emblems/sheet_<n>.jpg`; `Tools/pack_emblems.py` cuts each medallion out (alpha
from its silhouette against the black) into `Resources/Emblems/emblem_<name>.png`. The first
picture sets the style:

```text
Generate an image: a 2x2 grid of four game interface button emblems on a pure black background,
each centred in its own quarter with wide black margins, none touching. Every emblem is a square
medallion with softly rounded corners, cast in dark blued gunmetal iron with a bevelled rim and a
faint hammered texture, lit softly from the top left. The symbol on each is inlaid in pale
star-blue enamel (#a8d4ff) with a thin bright edge, bold and simple so it still reads at 40
pixels. Flat front view, no perspective, no text, no letters, no numbers, no frame around the
grid. Top left: a rifle seen from the side. Top right: an armoured breastplate with a squat block
above it that has one narrow horizontal eye slit (no head, no helmet). Bottom left: a single
artillery shell standing upright. Bottom right: three overlapping riveted armour plates. Same
size, style and lighting for all four.
```

The rest follow in the same chat as "Generate another image in exactly the same style, layout,
size and lighting (2x2 grid on pure black, the same plain gunmetal iron medallions with a bevelled
rim and no bolts, pale star-blue enamel symbols, no text)", then the four symbols:

- 2: (three claw slashes, unused) / a segmented insect carapace seen from above / a long lance
  head pointing up / a cog wheel with two forward chevrons beside it.
- 3: a tall heavy shield with two thick riveted bands / (a cannon with a muzzle starburst: came
  out a wheeled field cannon, unused) / a square mounting bracket with a bolt in each corner and a
  plus sign / a targeting reticle.
- 4: a straight sword pointing up and right with a bold forward arrow behind it / a solid square /
  a heater shield planted on a short bar of ground / a circular target on the ground at a slant
  with a bold arrow coming down onto its centre.
- 5: a bold X / a return arrow curving back to the left / a hammer and a spanner crossed / a
  pickaxe crossed over a faceted ore crystal.
- 6: (a rotary cannon: its barrels crossed the rim) / one long curved fang with a single drop
  falling from its tip / (spares).
- 7, with "Every symbol must sit wholly inside its medallion, well clear of the rim: nothing
  crosses the rim": a short rotary cannon, six barrels, pointing right / (spares).

Check: one medallion size and rim on every sheet (sheet 3 added corner bolts on one; the later
prompts say "no bolts"); nothing crosses the rim; no text; reads at 56 px.

---

## 20-23. Textures for the realism pass (made 2026-12-15, Google Gemini)

Made in the Gemini app, 1:1, each prompt below sent with "Generate an image, square 1:1." before it
(2048 px). All four are in the game, used for their light and dark only. 21 and 22 were kept at their
second version, made by the follow-up given under each.

### 20. Texture: the iron's field plate (infantry-scale plating)

Save as `Art/Source/llm/iron_plate.jpg`. For the infantry: prompt 15's hull plates are a vehicle's
(four to six plates a square), and on a man's breastplate one plate fills the whole suit. Packed by
`Tools/pack_surfaces.py` into `iron.png` and `iron_n.png`, the infantry's own palette material.

```text
Seamless tileable texture, square, viewed perfectly straight-on (orthographic, no perspective), flat
even shadowless lighting, no vignette: the surface of old hand-forged steel plate armour worn by
heavy infantry, steel-grey. One continuous plate with no large seams: fine hammer marks, many thin
scratches running in different directions, a few shallow dents, two small riveted patch plates of
different sizes mending old damage, a short row of small dome rivets along one edge, faint dark
staining round the rivets. Dull worn metal, no shine, no reflections, no text, no symbols, no
people, no objects. The left edge matches the right and the top matches the bottom.
```

### 21. Texture: chipped-paint mask

Save as `Art/Source/llm/paint_chips.jpg`. For every painted plate: the flakes `SF_Unit` now makes
from two octaves of noise (2026-12-09) are round blobs; real paint comes off in ragged flakes and
scratches. Packed by `Tools/pack_surfaces.py` into the blue of `armor.png` and `iron.png`, read in place of the noise.

```text
Seamless tileable texture, square, viewed perfectly straight-on, pure black and white mask with no
grey shading and no lighting: white marks on a solid black ground showing where paint has chipped
off an old steel machine. Clusters of small ragged angular flakes of different sizes, a few long
thin scratches in different directions, scattered pin-point specks; most of the square (about four
fifths) stays solid black, the marks unevenly spread with some empty areas. No text, no symbols, no
gradients, no border. The left edge matches the right and the top matches the bottom.
```

Follow-up in the same chat (the version kept):

```text
Make a new version, square 1:1, same pure white on solid black and still seamless, with much larger
and denser damage: about fifteen big ragged paint flakes of clearly different sizes, the largest a
fifth of the square wide, with torn angular outlines and small black islands of paint left inside
them, medium flakes clustered round them, and several long thin scratches crossing the square. About
a quarter of the square is white. No grey, no text.
```

### 22. Texture: creature hide

Save as `Art/Source/llm/creature_hide.jpg`. For the four Biolab creatures: their detail sheet
(`Art/Fauna/Creature_detail.png`) was baked occlusion and mottling only. Multiplied into the
flesh in `build_creatures.py`'s bake.

```text
Seamless tileable texture, square, viewed perfectly straight-on (orthographic), flat even shadowless
lighting, greyscale: the skin of a large unnatural animal bred in a vat, seen very close. Small
irregular pebbled scales packed together, crossed by fine creases and a few thicker wrinkles, here
and there a raised wart or a pore, faint darker veins under the surface. Mid-grey overall with
gentle light and dark, no strong shadows, no hair, no eyes, no text. The left edge matches the right
and the top matches the bottom.
```

Follow-up in the same chat (the version kept):

```text
Make a new version, square 1:1, greyscale, still seamless and evenly lit, that reads clearly as
reptile-like hide: about thirty large rounded scales across the square, uneven in size and packed
edge to edge, each gently domed and lighter in the middle with a thin dark crease around it, patches
of much smaller pebbled scales between the groups, and three or four deep folds running across. Clean
crisp shapes, no stone or concrete grain, no text.
```

### 23. Texture: foam on water

Save as `Art/Source/llm/water_foam.jpg`. For the lake's shoreline: `SF_Water`'s foam is a band cut
from the ripple normals (`water_n.jpg` itself stays: the author rejected a replacement). Read
twice in the foam band of `SF_Water`, drifting.

```text
Seamless tileable texture, square, viewed perfectly straight-on from above, greyscale on a solid
black ground: sea foam lying on still dark water. A loose net of thin white foam lines enclosing
irregular dark cells of different sizes, the lines breaking into strings of small bubbles in places,
a few denser white patches; about two thirds of the square stays black. Soft edges, no waves, no
horizon, no perspective, no objects, no text. The left edge matches the right and the top matches
the bottom.
```

## 24-42. Concept sheets for the models (made 2026-12-15, Google Gemini)

Model reference sheets in the manner of the author's `Art/Source/llm/ConceptArt/iron-poc.jpeg`, for
refining the Blender models on (the realism pass). Nothing is attached. Results are kept under
`Art/Source/llm/ConceptArt/` (git-ignored) and none goes into the game as a picture.

### 24. THE IRON // IMPERIAL HOST INFANTRY PLATE (BLUE WING) (save as `iron_sheet.jpg`)

```text
Generate an image, widescreen 16:9. Draw a production reference sheet for a 3D modeller: pale
blue-grey graph paper, clean dark outlines, flat cel shading with soft ambient shadow, every form
built from simple faceted volumes (boxes, wedges, short cylinders) with bevelled edges, like a game
studio's model turnaround.

Title, top left, bold capitals: "THE IRON // IMPERIAL HOST INFANTRY PLATE (BLUE WING)". Under it, small capitals: "MODEL REFERENCE // LOW-POLY
FACETED FORMS, BEVELLED EDGES".

Subject: one suit of heavy plate armour for a foot soldier, bulky and wide-shouldered, standing in a neutral pose. The suit has no helmet and no head: the top of the cuirass rises between the shoulders into a low armoured cowl, and the wearer looks out through one narrow horizontal eye-slit, lit pale cyan, set high in the breastplate. Very large shoulder guards. A breastplate made as one piece, hinged along its bottom edge, with two latches at its top corners. A fauld and hanging thigh plates at the hips, knee guards, greaves, heavy square boots, forearm guards, armoured fists. On the back a square pack with two short slim masts side by side, and two cables as thick as a finger running from the back plate to the foot of the masts. In the hero view the soldier holds a short carbine.

Finish: old weathered grey steel plate, scratched and chipped, with a few mismatched replacement
plates and weld seams; the two shoulder guards painted blue, the same grey showing where the paint has chipped;
dull dark gunmetal for barrels and running gear, black rubber, small pale cyan lamps. The subject
itself carries no letters, numerals or insignia.

Top row, four views of the same subject at the same scale: "ORTHOGRAPHIC FRONT", "ORTHOGRAPHIC SIDE", "ORTHOGRAPHIC REAR" and "3/4 HERO VIEW". A height bar at the left marked 2 m.

Bottom row, six framed callouts labelled exactly: "1. EYE-SLIT IN THE BREASTPLATE (NO HELM)", "2. BREASTPLATE HINGE AND TWO LATCHES", "3. FIELD NET MASTS AND LEADS", "4. NAMES SCRATCHED INSIDE", "5. CARBINE AND SIDEARM", "6. MENDED AND MISMATCHED PLATE".

Spell every label exactly as given. No other text, no logos, no watermark.
```

### 25. THE IRON // SIX TRADES OF THE HOST (BLUE WING) (save as `iron_trades_sheet.jpg`)

```text
Generate an image, widescreen 16:9. Draw a production reference sheet for a 3D modeller: pale
blue-grey graph paper, clean dark outlines, flat cel shading with soft ambient shadow, every form
built from simple faceted volumes (boxes, wedges, short cylinders) with bevelled edges, like a game
studio's model turnaround. Title, top left, bold capitals: "THE IRON // SIX TRADES OF THE HOST (BLUE
WING)". Under it, small capitals: "MODEL REFERENCE // LOW-POLY FACETED FORMS, BEVELLED EDGES".
Subject: six soldiers standing in a row, all in the same heavy headless plate armour: no helmet and
no head, a low armoured cowl at the top of the cuirass with one narrow eye-slit lit pale cyan high
in the breastplate, very large shoulder guards, two short slim masts on the back. They differ only
in what they carry. First, a short carbine. Second, a dark cloth cowl draped over the shoulders and
a rifle half again as long as the soldier is tall. Third, a short mortar tube carried across the
shoulder and its round base plate slung on the back. Fourth, a flame projector with a hose to two
fuel bottles on the back. Fifth, a long rocket tube on the right shoulder. Sixth, a heavy belt-fed
machine gun held at the hip with an ammunition box. Finish: old weathered grey steel plate,
scratched and chipped, with a few mismatched replacement plates and weld seams; the shoulder guards
painted blue, the same grey showing where the paint has chipped; dull dark gunmetal for barrels and
running gear, black rubber, small pale cyan lamps. The subject itself carries no letters, numerals
or insignia. Top row, four views of the same subject at the same scale: "TROOPER", "MARKSMAN",
"THUMPER" in the upper row and "SCORCHER", "ROCKETEER", "GUNNER" in the lower row, each soldier
shown once from the front three-quarter (six figures in all, no further views). A height bar at the
left marked 2 m. Bottom row, six framed callouts labelled exactly: "1. CARBINE", "2. LONG RIFLE",
"3. MORTAR AND BASE PLATE", "4. FLAME PROJECTOR", "5. ROCKET TUBE", "6. BELT-FED GUN". Spell every
label exactly as given. No other text, no logos, no watermark.
```

### 26. THE MAULER // HOST HEAVY TANK (BLUE WING) (save as `mauler_sheet.jpg`)

```text
Generate an image, widescreen 16:9. Draw a production reference sheet for a 3D modeller: pale
blue-grey graph paper, clean dark outlines, flat cel shading with soft ambient shadow, every form
built from simple faceted volumes (boxes, wedges, short cylinders) with bevelled edges, like a game
studio's model turnaround.

Title, top left, bold capitals: "THE MAULER // HOST HEAVY TANK (BLUE WING)". Under it, small capitals: "MODEL REFERENCE // LOW-POLY
FACETED FORMS, BEVELLED EDGES".

Subject: a low, wide heavy tank about 7 m long. Tracks with five large rubber-tyred road wheels a side, dished steel hubs, under a flat track guard. A hull with a sloped glacis, two headlamps, tow shackles, a wooden stowage chest on one front fender, and a flat engine deck at the rear with a louvred grille and two exhaust stubs. A broad turret set toward the rear, rounded like a single casting, with thick cheek plates, a heavy gun mantlet, a commander's cupola and a periscope; a long large-bore gun with a muzzle brake; and a stowage bustle at the turret's rear.

Finish: old weathered grey steel plate, scratched and chipped, with a few mismatched replacement
plates and weld seams; the top plate of the turret bustle and a narrow band along each track guard painted blue, the same grey showing where the paint has chipped;
dull dark gunmetal for barrels and running gear, black rubber, small pale cyan lamps. The subject
itself carries no letters, numerals or insignia.

Top row, four views of the same subject at the same scale: "ORTHOGRAPHIC SIDE", "ORTHOGRAPHIC FRONT", "ORTHOGRAPHIC TOP" and "3/4 HERO VIEW" seen from above, as a strategy game's camera sees it. At the left a scale bar beside the outline of a standing soldier 2 m tall.

Bottom row, six framed callouts labelled exactly: "1. CAST TURRET AND MANTLET", "2. MUZZLE BRAKE", "3. ROAD WHEEL AND TRACK LINK", "4. ENGINE DECK GRILLE", "5. WING-COLOUR BUSTLE PLATE", "6. FIELD REPAIR PLATE".

Spell every label exactly as given. No other text, no logos, no watermark.
```

### 27. THE LANCER // HOST TANK DESTROYER (BLUE WING) (save as `lancer_sheet.jpg`)

```text
Generate an image, widescreen 16:9. Draw a production reference sheet for a 3D modeller: pale
blue-grey graph paper, clean dark outlines, flat cel shading with soft ambient shadow, every form
built from simple faceted volumes (boxes, wedges, short cylinders) with bevelled edges, like a game
studio's model turnaround.

Title, top left, bold capitals: "THE LANCER // HOST TANK DESTROYER (BLUE WING)". Under it, small capitals: "MODEL REFERENCE // LOW-POLY
FACETED FORMS, BEVELLED EDGES".

Subject: a low, narrow tank destroyer about 6.5 m long, lighter than a heavy tank. Tracks with six small rubber-tyred road wheels a side behind a thin side skirt. A long flat hull with a shallow glacis, two headlamps and a rear engine grille. A small, flat, wedge-shaped turret set at mid-hull with a gunner's sight box, carrying a very long slim high-velocity gun with a fume extractor half way along and a slotted muzzle; the gun overhangs the bow by a third of the hull's length. Spare track links hung on the turret side.

Finish: old weathered grey steel plate, scratched and chipped, with a few mismatched replacement
plates and weld seams; the turret's rear plate and a strip along each side skirt painted blue, the same grey showing where the paint has chipped;
dull dark gunmetal for barrels and running gear, black rubber, small pale cyan lamps. The subject
itself carries no letters, numerals or insignia.

Top row, four views of the same subject at the same scale: "ORTHOGRAPHIC SIDE", "ORTHOGRAPHIC FRONT", "ORTHOGRAPHIC TOP" and "3/4 HERO VIEW" seen from above, as a strategy game's camera sees it. At the left a scale bar beside the outline of a standing soldier 2 m tall.

Bottom row, six framed callouts labelled exactly: "1. LONG GUN AND FUME EXTRACTOR", "2. WEDGE TURRET", "3. SIDE SKIRT", "4. REAR ENGINE GRILLE", "5. GUNNER'S SIGHT", "6. SPARE TRACK LINKS".

Spell every label exactly as given. No other text, no logos, no watermark.
```

### 28. THE DIGGER // FOUNDRY GUILD MINING ENGINE (save as `digger_sheet.jpg`)

```text
Generate an image, widescreen 16:9. Draw a production reference sheet for a 3D modeller: pale
blue-grey graph paper, clean dark outlines, flat cel shading with soft ambient shadow, every form
built from simple faceted volumes (boxes, wedges, short cylinders) with bevelled edges, like a game
studio's model turnaround.

Title, top left, bold capitals: "THE DIGGER // FOUNDRY GUILD MINING ENGINE". Under it, small capitals: "MODEL REFERENCE // LOW-POLY
FACETED FORMS, BEVELLED EDGES".

Subject: a squat tracked mining engine about 4 m long, a civilian working machine and no weapon. Narrow tracks with four rubber-tyred road wheels a side under a wide flat deck. A jointed arm reaching out in front that ends in a toothed steel cutter wheel. A big ore drum slung across the rear, banded with ribs, with small windows through which the ore inside glows teal. An open hopper on top heaped with raw teal crystal. A small driver's cab set off to one side with one lamp and a whip aerial. A rack of hand tools on the deck.

Finish: old weathered grey steel plate, scratched and chipped, with a few mismatched replacement
plates and weld seams; the driver's cab painted blue, the same grey showing where the paint has chipped;
dull dark gunmetal for barrels and running gear, black rubber, small pale cyan lamps. The subject
itself carries no letters, numerals or insignia.

Top row, four views of the same subject at the same scale: "ORTHOGRAPHIC SIDE", "ORTHOGRAPHIC FRONT", "ORTHOGRAPHIC TOP" and "3/4 HERO VIEW" seen from above, as a strategy game's camera sees it. At the left a scale bar beside the outline of a standing soldier 2 m tall.

Bottom row, six framed callouts labelled exactly: "1. CUTTER WHEEL AND ARM", "2. ORE DRUM WITH WINDOWS", "3. HOPPER OF RAW QUENCHSTONE", "4. OFFSET CAB", "5. NARROW TRACK UNIT", "6. GUILD TOOL RACK".

Spell every label exactly as given. No other text, no logos, no watermark.
```

### 29. THE KESTREL // HOST GUNSHIP (BLUE WING) (save as `kestrel_sheet.jpg`)

```text
Generate an image, widescreen 16:9. Draw a production reference sheet for a 3D modeller: pale
blue-grey graph paper, clean dark outlines, flat cel shading with soft ambient shadow, every form
built from simple faceted volumes (boxes, wedges, short cylinders) with bevelled edges, like a game
studio's model turnaround.

Title, top left, bold capitals: "THE KESTREL // HOST GUNSHIP (BLUE WING)". Under it, small capitals: "MODEL REFERENCE // LOW-POLY
FACETED FORMS, BEVELLED EDGES".

Subject: a compact twin-rotor gunship about 8 m long. A slab-sided armoured fuselage with a glazed nose and a chin lamp. A short stub wing on each side carrying a ducted rotor in a ring shroud at its tip and a rocket pod beneath it. A slim tail boom ending in one tall fin. Skid undercarriage.

Finish: old weathered grey steel plate, scratched and chipped, with a few mismatched replacement
plates and weld seams; the tail fin and the two rotor shrouds painted blue, the same grey showing where the paint has chipped;
dull dark gunmetal for barrels and running gear, black rubber, small pale cyan lamps. The subject
itself carries no letters, numerals or insignia.

Top row, four views of the same subject at the same scale: "ORTHOGRAPHIC SIDE", "ORTHOGRAPHIC FRONT", "ORTHOGRAPHIC TOP" and "3/4 HERO VIEW" seen from above, as a strategy game's camera sees it. At the left a scale bar beside the outline of a standing soldier 2 m tall.

Bottom row, six framed callouts labelled exactly: "1. DUCTED ROTOR AND SHROUD", "2. ROCKET POD", "3. GLAZED NOSE", "4. TAIL BOOM AND FIN", "5. SKID", "6. ARMOURED ENGINE HOUSING".

Spell every label exactly as given. No other text, no logos, no watermark.
```

### 30. THE IRONCLAD // HOUSE-WARS WALKER (BLUE WING) (save as `ironclad_sheet.jpg`)

```text
Generate an image, widescreen 16:9. Draw a production reference sheet for a 3D modeller: pale
blue-grey graph paper, clean dark outlines, flat cel shading with soft ambient shadow, every form
built from simple faceted volumes (boxes, wedges, short cylinders) with bevelled edges, like a game
studio's model turnaround.

Title, top left, bold capitals: "THE IRONCLAD // HOUSE-WARS WALKER (BLUE WING)". Under it, small capitals: "MODEL REFERENCE // LOW-POLY
FACETED FORMS, BEVELLED EDGES".

Subject: a two-legged armoured walker about 6 m tall, of a very old pattern: a round-shouldered boiler-like cab on tall stilt legs, in the rough shape of a knight but plainly a machine. Each leg has a thigh, a shin and a broad flat foot pad, joined by large drum-shaped pin joints. The cab has a rider's hatch at the back with a saddle inside, a rear equipment box, a heavy cannon in an armoured housing on each shoulder, and a box missile pod beside each cannon. Thick riveted plate, much older than the rest of the army's machines.

Finish: old weathered grey steel plate, scratched and chipped, with a few mismatched replacement
plates and weld seams; the cab's front plate painted blue, the same grey showing where the paint has chipped;
dull dark gunmetal for barrels and running gear, black rubber, small pale cyan lamps. The subject
itself carries no letters, numerals or insignia.

Top row, four views of the same subject at the same scale: "ORTHOGRAPHIC FRONT", "ORTHOGRAPHIC SIDE", "ORTHOGRAPHIC REAR" and "3/4 HERO VIEW" seen from above, as a strategy game's camera sees it. At the left a scale bar beside the outline of a standing soldier 2 m tall.

Bottom row, six framed callouts labelled exactly: "1. SHOULDER CANNON", "2. MISSILE POD", "3. KNEE PIN JOINT", "4. RIDER'S HATCH AND SADDLE", "5. FOOT PAD", "6. OLD RIVETED PLATE".

Spell every label exactly as given. No other text, no logos, no watermark.
```

### 31. THE FOUNDRY // HOST PRINTWORKS AND COMMAND HALL (BLUE WING) (save as `foundry_sheet.jpg`)

```text
Generate an image, widescreen 16:9. Draw a production reference sheet for a 3D modeller: pale
blue-grey graph paper, clean dark outlines, flat cel shading with soft ambient shadow, every form
built from simple faceted volumes (boxes, wedges, short cylinders) with bevelled edges, like a game
studio's model turnaround.

Title, top left, bold capitals: "THE FOUNDRY // HOST PRINTWORKS AND COMMAND HALL (BLUE WING)". Under it, small capitals: "MODEL REFERENCE // LOW-POLY
FACETED FORMS, BEVELLED EDGES".

Subject: a fortified industrial hall about 14 m across, standing on an eight-sided ground slab. Thick walls with a buttress at each corner. A central furnace tower with a rounded top and a furnace mouth glowing teal. An ore intake on one side: a ramp up to a hopper. A flat roof deck with two short chimneys, a rail and a signal mast with two slim aerials. One heavy double door. Roof panels and a hanging standard in the wing's colour (a plain blue cloth with no device).

Finish: old weathered grey steel plate, scratched and chipped, with a few mismatched replacement
plates and weld seams; the roof panels and the standard painted blue, the same grey showing where the paint has chipped;
dull dark gunmetal for barrels and running gear, black rubber, small pale cyan lamps. The subject
itself carries no letters, numerals or insignia.

Top row, four views of the same subject at the same scale: "ORTHOGRAPHIC FRONT", "ORTHOGRAPHIC SIDE", "ORTHOGRAPHIC TOP" and "3/4 HERO VIEW" seen from above, as a strategy game's camera sees it. At the left a scale bar beside the outline of a standing soldier 2 m tall.

Bottom row, six framed callouts labelled exactly: "1. FURNACE TOWER", "2. ORE INTAKE AND HOPPER", "3. CORNER BUTTRESS", "4. ROOF DECK AND CHIMNEYS", "5. SIGNAL MAST", "6. DOUBLE DOOR".

Spell every label exactly as given. No other text, no logos, no watermark.
```

### 32. THE GARRISON // HOST MUSTER HALL (BLUE WING) (save as `garrison_sheet.jpg`)

```text
Generate an image, widescreen 16:9. Draw a production reference sheet for a 3D modeller: pale
blue-grey graph paper, clean dark outlines, flat cel shading with soft ambient shadow, every form
built from simple faceted volumes (boxes, wedges, short cylinders) with bevelled edges, like a game
studio's model turnaround.

Title, top left, bold capitals: "THE GARRISON // HOST MUSTER HALL (BLUE WING)". Under it, small capitals: "MODEL REFERENCE // LOW-POLY
FACETED FORMS, BEVELLED EDGES".

Subject: a low fortified barracks about 12 m long. A long hall with thick sloped walls and a shallow ridged roof, a square watch tower at one end with a lamp, a wide muster door under a lintel, firing slits along the walls, an arms rack and a row of iron frames for empty suits of plate under a lean-to at the side, sandbag revetments at the door. Roof ridge plates and a hanging standard in the wing's colour (a plain blue cloth with no device).

Finish: old weathered grey steel plate, scratched and chipped, with a few mismatched replacement
plates and weld seams; the roof ridge plates and the standard painted blue, the same grey showing where the paint has chipped;
dull dark gunmetal for barrels and running gear, black rubber, small pale cyan lamps. The subject
itself carries no letters, numerals or insignia.

Top row, four views of the same subject at the same scale: "ORTHOGRAPHIC FRONT", "ORTHOGRAPHIC SIDE", "ORTHOGRAPHIC TOP" and "3/4 HERO VIEW" seen from above, as a strategy game's camera sees it. At the left a scale bar beside the outline of a standing soldier 2 m tall.

Bottom row, six framed callouts labelled exactly: "1. WATCH TOWER AND LAMP", "2. MUSTER DOOR", "3. FIRING SLIT", "4. MENDER'S LEAN-TO WITH EMPTY IRON", "5. ROOF RIDGE PLATE", "6. SANDBAG REVETMENT".

Spell every label exactly as given. No other text, no logos, no watermark.
```

### 33. THE WORKSHOP // HOST VEHICLE WORKS (BLUE WING) (save as `workshop_sheet.jpg`)

```text
Generate an image, widescreen 16:9. Draw a production reference sheet for a 3D modeller: pale
blue-grey graph paper, clean dark outlines, flat cel shading with soft ambient shadow, every form
built from simple faceted volumes (boxes, wedges, short cylinders) with bevelled edges, like a game
studio's model turnaround.

Title, top left, bold capitals: "THE WORKSHOP // HOST VEHICLE WORKS (BLUE WING)". Under it, small capitals: "MODEL REFERENCE // LOW-POLY
FACETED FORMS, BEVELLED EDGES".

Subject: a heavy vehicle works about 8 m long on a square concrete slab: a half-barrel hangar of ribbed steel plate, open at the front behind a heavy angled portal frame with a roller door half raised and warm furnace light inside. A tall gantry crane straddles the hangar on two braced legs running on rails, with a trolley and hook under its beam. Roof vents along the ridge, two canted exhaust stacks at the rear corners, a lean-to with a work bench, a stack of spare road wheels and track links by one leg, gas bottles in a rack, a floodlight on each side of the portal.

Finish: old weathered grey steel plate, scratched and chipped, with a few mismatched replacement
plates and weld seams; the crane's beam painted blue, the same grey showing where the paint has chipped;
dull dark gunmetal for barrels and running gear, black rubber, small warm lamps. The subject
itself carries no letters, numerals or insignia.

Top row, four views of the same subject at the same scale: "ORTHOGRAPHIC FRONT", "ORTHOGRAPHIC SIDE", "ORTHOGRAPHIC TOP" and "3/4 HERO VIEW" seen from above, as a strategy game's camera sees it. At the left a scale bar beside a plain upright post marked 2 m.

Bottom row, six framed callouts labelled exactly: "1. ROLLER DOOR AND PORTAL", "2. GANTRY LEG AND RAIL", "3. TROLLEY AND HOOK", "4. ROOF VENTS", "5. SPARE WHEELS AND TRACK", "6. EXHAUST STACK".

Spell every label exactly as given. No other text, no logos, no watermark.
```

### 34. THE ARMORY // HOST FORGE AND PATTERN HOUSE (BLUE WING) (save as `armory_sheet.jpg`)

The sheet was drawn before a check against the lore, so it gives shapes only: the Armory keeps the
sealed pattern and the Workshop forges to it (section 13), and a camp's lamps burn behind glass in the
wing's colour, not as bare lanterns. If it is drawn again, change the title's "forge", the lanterns and
the "quench tank" label first.

```text
Generate an image, widescreen 16:9. Draw a production reference sheet for a 3D modeller: pale
blue-grey graph paper, clean dark outlines, flat cel shading with soft ambient shadow, every form
built from simple faceted volumes (boxes, wedges, short cylinders) with bevelled edges, like a game
studio's model turnaround.

Title, top left, bold capitals: "THE ARMORY // HOST FORGE AND PATTERN HOUSE (BLUE WING)". Under it, small capitals: "MODEL REFERENCE // LOW-POLY
FACETED FORMS, BEVELLED EDGES".

Subject: a forge hall about 7 m across on a square slab: thick battered walls with corner buttresses, a low pitched roof of overlapping steel plates with a ridge vent, a great double door in a heavy frame with a warm glow under it, and one tall round chimney with iron bands and a glowing throat at a rear corner. Along one wall a rack of finished gun barrels under a small awning, along the other a rack of curved armour plates; a quench tank, an anvil block and ammunition crates by the door; a crane jib over the door.

Finish: old weathered grey steel plate, scratched and chipped, with a few mismatched replacement
plates and weld seams; a band on the chimney and the roof's ridge painted blue, the same grey showing where the paint has chipped;
dull dark gunmetal for barrels and running gear, black rubber, small warm lamps like lanterns. The subject
itself carries no letters, numerals or insignia.

Top row, four views of the same subject at the same scale: "ORTHOGRAPHIC FRONT", "ORTHOGRAPHIC SIDE", "ORTHOGRAPHIC TOP" and "3/4 HERO VIEW" seen from above, as a strategy game's camera sees it. At the left a scale bar beside a plain upright post marked 2 m.

Bottom row, six framed callouts labelled exactly: "1. BANDED CHIMNEY", "2. FORGE DOOR", "3. BARREL RACK AND AWNING", "4. ARMOUR PLATE RACK", "5. RIDGE VENT", "6. QUENCH TANK AND ANVIL".

Spell every label exactly as given. No other text, no logos, no watermark.
```

### 35. THE AIRFIELD // HOST LANDING GROUND (BLUE WING) (save as `airfield_sheet.jpg`)

```text
Generate an image, widescreen 16:9. Draw a production reference sheet for a 3D modeller: pale
blue-grey graph paper, clean dark outlines, flat cel shading with soft ambient shadow, every form
built from simple faceted volumes (boxes, wedges, short cylinders) with bevelled edges, like a game
studio's model turnaround.

Title, top left, bold capitals: "THE AIRFIELD // HOST LANDING GROUND (BLUE WING)". Under it, small capitals: "MODEL REFERENCE // LOW-POLY
FACETED FORMS, BEVELLED EDGES".

Subject: a landing ground about 10 m across on a square slab: two round landing pads side by side at the front, each a raised disc with a painted ring, a cross at its centre and small edge lamps; behind them a long half-barrel hangar with ribbed roof plates and folding doors; at one rear corner a round control tower with an eight-sided glazed cab, a rail round it, a ladder and a mast with a wind vane. Fuel drums and a fuel pump with a hose beside the pads, a row of rocket crates, a small tow tractor, a windsock on a pole.

Finish: old weathered grey steel plate, scratched and chipped, with a few mismatched replacement
plates and weld seams; the rings of the two pads and the hangar's roof ribs painted blue, the same grey showing where the paint has chipped;
dull dark gunmetal for barrels and running gear, black rubber, small pale lamps. The subject
itself carries no letters, numerals or insignia.

Top row, four views of the same subject at the same scale: "ORTHOGRAPHIC FRONT", "ORTHOGRAPHIC SIDE", "ORTHOGRAPHIC TOP" and "3/4 HERO VIEW" seen from above, as a strategy game's camera sees it. At the left a scale bar beside a plain upright post marked 2 m.

Bottom row, six framed callouts labelled exactly: "1. TOWER CAB AND RAIL", "2. LANDING PAD EDGE", "3. HANGAR FOLDING DOORS", "4. FUEL PUMP AND DRUMS", "5. WINDSOCK AND MAST", "6. ROOF RIB".

Spell every label exactly as given. No other text, no logos, no watermark.
```

### 36. THE AEGIS // HOST ANTI-AIRCRAFT CARRIAGE (BLUE WING) (save as `aegis_sheet.jpg`)

```text
Generate an image, widescreen 16:9. Draw a production reference sheet for a 3D modeller: pale
blue-grey graph paper, clean dark outlines, flat cel shading with soft ambient shadow, every form
built from simple faceted volumes (boxes, wedges, short cylinders) with bevelled edges, like a game
studio's model turnaround.

Title, top left, bold capitals: "THE AEGIS // HOST ANTI-AIRCRAFT CARRIAGE (BLUE WING)". Under it, small capitals: "MODEL REFERENCE // LOW-POLY
FACETED FORMS, BEVELLED EDGES".

Subject: a tall boxy armoured carriage about 4 m long on six big rubber-tyred wheels with steel hubs, three a side under a fender; a sloped nose with two headlamps and a driver's vision block, side doors with a step, a spare wheel on the rear, stowage bins and a jerrycan rack. On its roof a squat round turret with twin long flak cannons raised at the sky, flash hiders, a recoil cradle, two ammunition drums at the sides, a gunner's seat back and a round radar dish on a yoke behind the guns.

Finish: old weathered grey steel plate, scratched and chipped, with a few mismatched replacement
plates and weld seams; a panel on each flank and a collar round the turret's base painted blue, the same grey showing where the paint has chipped;
dull dark gunmetal for barrels and running gear, black rubber, small pale cyan lamps. The subject
itself carries no letters, numerals or insignia.

Top row, four views of the same subject at the same scale: "ORTHOGRAPHIC FRONT", "ORTHOGRAPHIC SIDE", "ORTHOGRAPHIC TOP" and "3/4 HERO VIEW" seen from above, as a strategy game's camera sees it. At the left a scale bar beside a plain upright post marked 2 m.

Bottom row, six framed callouts labelled exactly: "1. TWIN FLAK CANNONS", "2. AMMUNITION DRUM", "3. RADAR DISH AND YOKE", "4. WHEEL AND HUB", "5. SIDE DOOR AND STEP", "6. REAR STOWAGE".

Spell every label exactly as given. No other text, no logos, no watermark.
```

### 37. THE SWIFT // HOST INTERCEPTOR (BLUE WING) (save as `swift_sheet.jpg`)

```text
Generate an image, widescreen 16:9. Draw a production reference sheet for a 3D modeller: pale
blue-grey graph paper, clean dark outlines, flat cel shading with soft ambient shadow, every form
built from simple faceted volumes (boxes, wedges, short cylinders) with bevelled edges, like a game
studio's model turnaround.

Title, top left, bold capitals: "THE SWIFT // HOST INTERCEPTOR (BLUE WING)". Under it, small capitals: "MODEL REFERENCE // LOW-POLY
FACETED FORMS, BEVELLED EDGES".

Subject: a small single-seat interceptor aircraft about 5 m long, worn and workmanlike: a needle nose with a thin probe, a framed glass canopy behind a windscreen arch, a square air intake on each flank, a broad delta wing with separate flap panels at its trailing edge, two outward-canted tail fins with rudders, one large round engine nozzle made of overlapping petals with a warm glow, two cannon barrels in the wing roots, a slim missile on a rail under each wing, a belly keel.

Finish: old weathered grey steel plate, scratched and chipped, with a few mismatched replacement
plates and weld seams; the wing tips and the two fins painted blue, the same grey showing where the paint has chipped;
dull dark gunmetal for barrels and running gear, black rubber, small pale cyan lamps. The subject
itself carries no letters, numerals or insignia.

Top row, four views of the same subject at the same scale: "ORTHOGRAPHIC FRONT", "ORTHOGRAPHIC SIDE", "ORTHOGRAPHIC TOP" and "3/4 HERO VIEW" seen from above, as a strategy game's camera sees it. At the left a scale bar beside a plain upright post marked 2 m.

Bottom row, six framed callouts labelled exactly: "1. CANOPY FRAME", "2. FLANK AIR INTAKE", "3. ENGINE NOZZLE PETALS", "4. WING ROOT CANNON", "5. FLAP PANELS", "6. MISSILE AND RAIL".

Spell every label exactly as given. No other text, no logos, no watermark.
```

### 38. THE MECH-HUNTER // LICENSED LANCE CARRIAGE (BLUE WING) (save as `mechhunter_sheet.jpg`)

```text
Generate an image, widescreen 16:9. Draw a production reference sheet for a 3D modeller: pale
blue-grey graph paper, clean dark outlines, flat cel shading with soft ambient shadow, every form
built from simple faceted volumes (boxes, wedges, short cylinders) with bevelled edges, like a game
studio's model turnaround.

Title, top left, bold capitals: "THE MECH-HUNTER // LICENSED LANCE CARRIAGE (BLUE WING)". Under it, small capitals: "MODEL REFERENCE // LOW-POLY
FACETED FORMS, BEVELLED EDGES".

Subject: a light open carriage about 3 m long on four big rubber-tyred wheels with coil-spring suspension arms and steel hubs, an open tube frame you can see through, a thin sloped nose plate, two small headlamps, a crew bench with a low back, power cells strapped along the deck with thick cables, and a tall pole at a rear corner with a crossbar and a plain blank cloth hanging from it. On a small round mount amidships, behind a riveted gun shield with a sighting notch, a very long thin coil lance more than 3 m long: a slim barrel through three evenly spaced rings wound with copper, held by a truss under the barrel, with a heavy breech and a counterweight.

Finish: old weathered grey steel plate, scratched and chipped, with a few mismatched replacement
plates and weld seams; the side panels and the box on the mount painted blue, the same grey showing where the paint has chipped;
dull dark gunmetal for barrels and running gear, black rubber, small pale cyan lamps. The subject
itself carries no letters, numerals or insignia.

Top row, four views of the same subject at the same scale: "ORTHOGRAPHIC FRONT", "ORTHOGRAPHIC SIDE", "ORTHOGRAPHIC TOP" and "3/4 HERO VIEW" seen from above, as a strategy game's camera sees it. At the left a scale bar beside a plain upright post marked 2 m.

Bottom row, six framed callouts labelled exactly: "1. COIL RING AND TRUSS", "2. BREECH AND COUNTERWEIGHT", "3. GUN SHIELD", "4. WHEEL AND SUSPENSION ARM", "5. POWER CELLS AND CABLES", "6. POLE AND CROSSBAR".

Spell every label exactly as given. No other text, no logos, no watermark.
```

### 39. THE MECH // A KNIGHT'S FRAME (BLUE WING) (save as `mech_sheet.jpg`)

```text
Generate an image, widescreen 16:9. Draw a production reference sheet for a 3D modeller: pale
blue-grey graph paper, clean dark outlines, flat cel shading with soft ambient shadow, every form
built from simple faceted volumes (boxes, wedges, short cylinders) with bevelled edges, like a game
studio's model turnaround.

Title, top left, bold capitals: "THE MECH // A KNIGHT'S FRAME (BLUE WING)". Under it, small capitals: "MODEL REFERENCE // LOW-POLY
FACETED FORMS, BEVELLED EDGES".

Subject: a piloted two-legged war machine 8 m tall, forged by an old knightly order, plainly a machine and as plainly a knight in plate. A broad wedge-shaped chest leans forward over a round waist ring. Low in the chest's front sits a beaked cockpit prow like the visor of a jousting helm, with a narrow canopy of dark blue-grey glass on top; there is no head. Over each shoulder a large pauldron of three overlapping lames; short thick arms that end in guns instead of hands, an autocannon on the right and a six-barrelled rotary cannon on the left; a box missile pod on one shoulder. The legs are reverse-jointed: an armoured thigh running forward to a knee with a pointed knee-cop, a shin running back to the ankle with two hydraulic rams behind it, and a foot of three splayed toes and a heel spur. Hanging tasset plates cover the hips. On the back a finned reactor housing with two exhaust stacks, and a pole with a crossbar and a plain blank blue cloth hanging from it.

Finish: well-kept dark weathered steel plate in two close greys, finer work than an army's: rolled
edges, shallow fluting, overlapping lames like a suit of armour, neat rows of domed rivets; the outer lame of each pauldron, the thigh's side plates and the cloth painted
blue, the steel showing where the paint has chipped; dark blued gunmetal for barrels, bright machined
steel for pistons and pins, small amber and pale cyan lamps. The subject itself carries no letters,
numerals or insignia.

Top row, four views of the same subject at the same scale: "ORTHOGRAPHIC FRONT", "ORTHOGRAPHIC SIDE", "ORTHOGRAPHIC REAR" and "3/4 HERO VIEW" seen from above, as a strategy game's camera sees it. At the left a scale bar beside the outline of a standing soldier 2 m tall.

Bottom row, six framed callouts labelled exactly: "1. PAULDRON LAMES", "2. COCKPIT PROW AND CANOPY", "3. HIP AND TASSETS", "4. KNEE-COP AND RAMS", "5. THREE-TOED FOOT", "6. REACTOR AND STACKS".

Spell every label exactly as given. No other text, no logos, no watermark.
```

### 40. THE MECH // THREE FRAMES (BLUE WING) (save as `mech_frames_sheet.jpg`)

```text
Generate an image, widescreen 16:9. Draw a production reference sheet for a 3D modeller: pale
blue-grey graph paper, clean dark outlines, flat cel shading with soft ambient shadow, every form
built from simple faceted volumes (boxes, wedges, short cylinders) with bevelled edges, like a game
studio's model turnaround.

Title, top left, bold capitals: "THE MECH // THREE FRAMES (BLUE WING)". Under it, small capitals: "MODEL REFERENCE // LOW-POLY
FACETED FORMS, BEVELLED EDGES".

Subject: three torsos for one kind of piloted war machine, without legs and without guns, each standing on its round waist ring, all plainly from the same armourer. The light one: slim, a rounded bubble canopy over the prow, small pauldrons of two lames, two swept fins on the back. The medium one: a broad wedge chest, a beaked prow like a jousting helm's visor with a narrow glass canopy on top, pauldrons of three lames. The heavy one: very broad and deep, the same prow set lower between thick chest plates, a low armoured sensor dome behind it, a raised armoured spine, pauldrons of four lames, tall exhaust stacks. Each has short thick upper arms that end in a square gun mount, a ribbed flexible waist under hanging plates, and a finned reactor on the back. None has a head.

Finish: well-kept dark weathered steel plate in two close greys, finer work than an army's: rolled
edges, shallow fluting, overlapping lames like a suit of armour, neat rows of domed rivets; the outer lame of each pauldron and a strip down each flank painted
blue, the steel showing where the paint has chipped; dark blued gunmetal for barrels, bright machined
steel for pistons and pins, small amber and pale cyan lamps. The subject itself carries no letters,
numerals or insignia.

Top row, the three torsos from the front at the same scale, labelled "LIGHT", "MEDIUM" and "HEAVY". Middle row, the same three from behind at three quarters, unlabelled. At the left a scale bar beside the outline of a standing soldier 2 m tall.

Bottom row, six framed callouts labelled exactly: "1. CHEST PLATE LAYERS", "2. BUBBLE CANOPY", "3. BEAKED PROW", "4. SENSOR DOME AND SPINE", "5. SHOULDER JOINT AND ARM", "6. REACTOR FINS".

Spell every label exactly as given. No other text, no logos, no watermark.
```

### 41. THE MECH // FOUR UNDERCARRIAGES (BLUE WING) (save as `mech_legs_sheet.jpg`)

```text
Generate an image, widescreen 16:9. Draw a production reference sheet for a 3D modeller: pale
blue-grey graph paper, clean dark outlines, flat cel shading with soft ambient shadow, every form
built from simple faceted volumes (boxes, wedges, short cylinders) with bevelled edges, like a game
studio's model turnaround.

Title, top left, bold capitals: "THE MECH // FOUR UNDERCARRIAGES (BLUE WING)". Under it, small capitals: "MODEL REFERENCE // LOW-POLY
FACETED FORMS, BEVELLED EDGES".

Subject: four different undercarriages for one kind of war machine 8 m tall, each shown alone with a bare round turntable ring on top where the torso would sit. First, a two-legged reverse-jointed walker: armoured thighs running forward, pointed knee-cops, slim shins with twin hydraulic rams behind, feet of three splayed toes and a heel spur. Second, a four-legged strider: a flat carapace with four tall arched legs, knees high, each lower leg a long tapering armoured spike on a round foot pad. Third, a tracked carriage: two broad track units with large road wheels under segmented armoured skirts, a heavy wedge ram across the bow, two exhausts at the stern. Fourth, a hovering skirt: a broad armoured disc of overlapping plates on four round ducted fans, its underside glowing pale cyan.

Finish: well-kept dark weathered steel plate in two close greys, finer work than an army's: rolled
edges, shallow fluting, overlapping lames like a suit of armour, neat rows of domed rivets; the thighs' side plates, the skirt plates and a thin ring under each turntable painted
blue, the steel showing where the paint has chipped; dark blued gunmetal for barrels, bright machined
steel for pistons and pins, small amber and pale cyan lamps. The subject itself carries no letters,
numerals or insignia.

Top row, the four undercarriages in a 3/4 view from above at the same scale, labelled "WALKER", "STRIDER", "TRACKS" and "GRAV SKIRT". Middle row, the same four from the side, unlabelled. At the left a scale bar beside the outline of a standing soldier 2 m tall.

Bottom row, six framed callouts labelled exactly: "1. HIP DRUM AND THIGH PLATES", "2. KNEE-COP AND RAMS", "3. STRIDER FOOT PAD", "4. SKIRT PLATES AND ROAD WHEELS", "5. BOW RAM", "6. DUCTED FAN".

Spell every label exactly as given. No other text, no logos, no watermark.
```

### 42. THE MECH // EIGHT WEAPONS (BLUE WING) (save as `mech_weapons_sheet.jpg`)

```text
Generate an image, widescreen 16:9. Draw a production reference sheet for a 3D modeller: pale
blue-grey graph paper, clean dark outlines, flat cel shading with soft ambient shadow, every form
built from simple faceted volumes (boxes, wedges, short cylinders) with bevelled edges, like a game
studio's model turnaround.

Title, top left, bold capitals: "THE MECH // EIGHT WEAPONS (BLUE WING)". Under it, small capitals: "MODEL REFERENCE // LOW-POLY
FACETED FORMS, BEVELLED EDGES".

Subject: eight separate weapons for one war machine 8 m tall, each 1 to 4 m long, each shown alone with the square steel mounting block it hangs from. An autocannon: a boxy receiver, a drum magazine, a thick jacketed barrel with a slotted muzzle brake. A rotary cannon: six barrels held by two collars, a motor housing, an ammunition chute. A missile box: eight round launch cells in an armoured box with a hinged lid folded back. A siege mortar: a short fat tube on a ring base between two side plates, with two recoil cylinders. A beam cannon: a slim barrel through four rings, with cooling fins and thick cables. A flame projector: two fuel bottles strapped over a short nozzle with a pilot burner. A railgun: two very long parallel rails held by five clamps, with a row of round capacitors on the breech. A flame turret: twin short nozzles on a small armoured turret on a ring, two fuel bottles behind.

Finish: well-kept dark weathered steel plate in two close greys, finer work than an army's: rolled
edges, shallow fluting, overlapping lames like a suit of armour, neat rows of domed rivets; one side plate of each weapon painted
blue, the steel showing where the paint has chipped; dark blued gunmetal for barrels, bright machined
steel for pistons and pins, small amber and pale cyan lamps. The subject itself carries no letters,
numerals or insignia.

Arrange the eight weapons in two rows of four, each in a 3/4 view at the same scale, labelled exactly: "AUTOCANNON", "ROTARY CANNON", "MISSILES", "SIEGE MORTAR", "BEAM CANNON", "FLAMER", "RAILGUN", "FLAME TOWER". At the left a scale bar beside the outline of a standing soldier 2 m tall.

No other callouts.

Spell every label exactly as given. No other text, no logos, no watermark.
```

## What to check before keeping a result

- The orders' sheet: eight banners in two rows of four, in the order given; nine stars with only
  the last one solid; the lantern unlit; the crown in two halves with a gap; the fourth banner
  empty; a plain green background; no letters or numbers.

- One star only, blue-white, brighter than everything else in the sky.
- The two armies look alike; only blue and orange-red differ.
- The Holy Mother's face is never seen; the war-leader wears no crown.
- The old fire is white-gold and steady, a hearth and never a spell. Nobody alive has seen it, so it
  appears only in the Quenching plate.
- No core is ever shown: in the gantry plate only a sealed, unlit casket behind the grille (lore of
  2026-11-23; touch-up 12). It does not shine, show a face or speak.
- Clergy are women, veiled (to the waist for a celebrant). Knights are men.
- Soldiers wear the iron: no helmet, no visible head, a slit in the breastplate, two masts on the
  back. Only some wear a cape (the second oath), never all of them.
- No text of any kind in a picture or in the clip.

The ten-minute script written first, with its narration, was dropped (2026-12-16, the author's card); git history keeps it (`intro-long-script.md`, last in 7ef26cc).
