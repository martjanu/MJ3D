# Ashvale – Chapter VI build plan (for review, no code yet)

Written 2026-10-28 from `ashvale-chapter6-design.md`. How the Pit would be built on the systems the game already has, in
what order, and what to check after each step. Nothing here is started until the user says so.

## The shape of it
- **One new scene, `Chapter6 Pit/Pit.unity`**, holding only the floor the hero is on, plus a few visual-only floors above
  and below so the hole looks endless. Changing floors rebuilds the room from that floor's number and its saved state.
  The cave floors already work this way (`DungeonManager` builds each floor at runtime from a seed). Two hand-built
  places sit in the same scene: **the Bottom** and **floor 0**.
- **The whole Pit lives as data** (`PitWorld`): 80 floors, every prisoner, the platform, the day count. It's plain C#,
  saved with the game and tested in EditMode. The hero's floor plays in real time; every other floor is worked out in
  one step when it matters (the platform passing, the 3-day move).

## 1. The simulation (plain C#, tests first)
- `PitWorld`: floors 1–80 + the Bottom; each prisoner has an id, floor, HP, hunger, poison, temper (by zone) and what
  each hand holds. 4 per floor at the start (320), seeded.
- `PitPlatform` schedule: comes down once a day from floor 0; stops **30 s** only where someone is alive; passes empty
  floors; the 6 sectors hold dishes (food, water, antidotes, scrolls, sometimes poisoned or spoiled).
  Each day's load is drawn anew from the pool (different dishes, different sectors) up to a near-fixed food total
  (±10 %), so what comes changes but the amount doesn't. A test checks the totals over many days.
- Off-screen floors eat in one step as the platform passes (by hunger and temper), so the food thins out going down
  and is often gone by about floor 40.
- **The 3-day move**: every living prisoner goes to a random floor with what they hold; the hero follows
  **60 → 30 → 73 → 6 (changed 2026-11-06 from 6 → 24 → 13 → 60 → 78 → 1 → 40; he arrives on 1, which never comes back)** and repeats; the Bottom is never gassed.
- Saved as a new, optional part of the save (old saves load untouched; no ids renamed).
- Tests:
  - the platform skips empty floors
  - the food runs out in the expected range
  - the hero's order repeats
  - the Bottom is never gassed
  - poison → max HP (100 % = 1)
  - a save round trip of the Pit state
  - old-save fixtures still load

## 2. The hero's rules in the Pit
- **No inventory**: the inventory window, quick slots, shops and drops are switched off while `PitRules` is active.
  What the hero brought is already gone (confiscated at the end of Chapter V).
- **Two hands** (`HeroHands`): a main hand and an off-hand, shown with the existing held-model system. Picking something
  up drops what that hand held onto the floor.
- **Spells wiped** on arrival: the known-skills list is emptied for good. Spells learned in the Pit stay.
- **Poison** (`HeroPoison`, like `HeroSanity` in Chapter IV): a new HUD bubble.
  - max HP × (1 − poison)
  - sources: spoiled food, rats, centipede bites
  - −~5 % per sleep; antidotes and Purge take more
- Eating is refused at 100 % full (also a rule for the existing needs).
- Death: you wake on the same floor, your hands empty, time moved on (an `AfterDeath` rule for this chapter).

## 3. The floor and the platform
- **The floor room**: a bare square room with the rectangular hole in the middle; walls, a few props (bones, rags, a
  bucket, writing on the walls), lamps on some floors (fewer deeper), dressed by zone (Ledge / Drip / Rot / Hungry).
  NavMesh built at runtime; the hole is cut out so nobody walks into it except on purpose.
- **The platform**: a stone slab on four chains, moving through the hole, with 6 sector spots.
  - Walk to a sector → a small window lists its dishes → eat, drink, read, or take one into a hand.
- **Riding**:
  - When the platform starts to leave, a short "Jump on" window opens. Hold the key or click it, and the hero rides
    down to the next stop.
  - Missing it means waiting for tomorrow.
  - Jumping into the hole without it kills you.
  - The scene swaps the room under the platform as it moves (the next floor builds while you ride).
- **At the Bottom** it jolts, rises fast without stopping, lets you off only at floor 1, then goes on to floor 0.

## 4. Prisoners and creatures
- `PrisonerBrain` (on the existing NPC and enemy pieces):
  - friendly near the top: talk, share, give a tip
  - neutral in the middle: grab from the platform first
  - cruel deep down: armed, attack for food or for what you hold
  - they eat from the platform, ride it down, and fight each other for a higher floor
- **Prisoner looks** (the user, 2026-10-28: 80 × 4 = 320 at the start, looking like people fighting to survive):
  - **20 prisoner types, approved 2026-10-28** (`Blender/tools/ch6_prisoners.py`), in four kinds: **worn out** (thin, hunched), **beaten** (bandages, a sling,
    bruises), **mad** (wild hair, chains, rags) and **killers** (scars, tattoos, a shiv).
  - KayKit bodies in rags.
  - The game mixes them per prisoner: tint, size, pieces on or off. So 320 people, but no two side by side alike.
  - The kind follows the temper (killers deeper down).
- **Creatures**:
  - **rats**: the existing model; food when killed, but + poison
  - **cave centipedes**: new Blender model; middle zones; a poisonous bite
  - **blind fish**: new; in the Bottom's puddles; caught by hand; Nyx's food
  - **bats**: new; in the shaft; they attack while you ride

## 5. Spells (five new SkillDefinitions)
- **Ember**: a new kind of spell, a **toggle**. While it's on it gives light and burns whoever is close, and costs mana
  every second; press again to put it out. `SkillCaster` gets a toggle mode.
- **Purge**: −10 % poison, at a big cost in mana and hunger.
- **Stillness**: one enemy can't move for a few seconds.
- **Rat Sense**: for a while, food and chests on the floor glow green (clean) or red (poisoned).
- **Shadowstep** (Nyx teaches it): in the dark, vanish and come out behind an enemy with a strike.
- **How they're learned**:
  - scrolls ride the platform (read one and you know the spell)
  - writing scratched on the walls of some floors (read it, sometimes more than once)
  - Nyx, in dialogue

## 6. Story: Corvin, Nyx, floor 0
- **Old Corvin Ash** on floor 1 (KayKit, old smith, rags): the rules, the legend, quest `q_ch6_bottom` "Reach the
  Bottom". He's on floor 1 when you come back up.
- **The Bottom**: hand-built (puddles with blind fish, the chains' last links, Nyx in the dark).
- **Nyx** (`NyxCare`, like `BuddyLife` in Chapter IV):
  - She starts at poison 100 % and hunger 0. You feed her in dialogue from what you hold.
  - At **poison 0 + full** she gets up: a cutscene, quest `q_ch6_nyx`, and she teaches Shadowstep.
  - She heals herself in the dark.
  - Not enough food → ride up to floor 1 and come back down with more.
  - Her state is saved in the story flags, like the buddy's.
  - After she's up she's a **companion** (ally AI with Shadowstep and dagger strikes), and she rides the platform
    with you.
- **Floor 0** (hand-built):
  - The kitchen with ovens, the guard post, and the chain machine (gears).
  - Staff: guards and cooks (KayKit, the Pit's own uniform).
  - Alone, you're caught and killed (back to floor 1).
  - With Nyx, she cuts through them; you can hand her improvised weapons first.
  - **The way out**: the drain under the kitchen. Then the chapter's end card, the save, and "To be continued"
    (Chapter VII doesn't exist yet).
- **Quest ids** (permanent): `q_ch6_bottom`, `q_ch6_nyx`, `q_ch6_escape`; flags `ch6_*`; NPC ids `npc_corvin`,
  `npc_nyx`.

## 7. Joining the game
- Chapter V's end currently waits at "To be continued". With Chapter VI it goes on:
  - `BeginChapter6` (arrival cutscene → floor 1)
  - the title backdrop and music for a Chapter VI save
  - the chapter card and statistics
- A new **Cutscene Gallery** section, CHAPTER VI.
- **Achievements**: new ones for Chapter VI (proposed separately for approval), and icons in the same medallion style.

## 8. Art (Blender, renders for approval before export)
- The Pit kit:
  - floor walls and floor
  - the hole's rim
  - the platform and its chains
  - lamps and torch sconces
  - wall writing, bones, rags, buckets
  - chests and boxes
  - food dishes
- Floor 0: ovens, kitchen tables, the chain machine and gears, the guard post, the drain grate.
- **Decor details, many of them** (the user, 2026-10-28: don't forget the small things). Each floor is dressed from
  its zone's set and a seed, so no two floors look the same:
  - **The floor's number**, big and scratched into the wall in rough, uneven strokes (generated per floor with a
    jitter so no two 7s look alike), on the wall facing the hole.
  - **Everywhere**:
    - scratched tally marks and names on the walls, old wall writing
    - chains and iron rings in the walls, rusted shackles on the floor
    - straw and rag beds, a blanket heap, a piss bucket, a chipped bowl and spoon
    - bones (animal and other), a broken jug, candle stubs and wax drips
    - cracks and puddles, moss in the corners, drips from the ceiling
    - the hole's edge worn smooth, scratches round it, a dropped dish on the rim
  - **The Ledge (1–12)**:
    - wall torches and lamps
    - dry straw, a stool made from a crate
    - a chalked game board, dice, a hand-drawn calendar
    - rag dolls, a little altar of pebbles
  - **The Drip (13–32)**:
    - water running down the walls, puddles, dripping icicles of lime
    - wet rags drying on a string, a bucket catching a drip
    - green slime, mushrooms in the cracks
  - **The Rot (33–56)**:
    - mould patches, rotting food heaps, flies (VFX)
    - rat holes and rat nests, chewed bones
    - hoarded boxes and chests (some with spoiled food)
    - torn blankets, barricades of junk
  - **The Hungry (57–80)**:
    - nearly dark: a single dying lamp or none
    - blood stains and drag marks, crude weapons lying about
    - bone piles, sharpened stakes, warning marks scratched on the walls
    - a body under a sheet
  - **The Bottom**:
    - black water pools with the blind fish
    - the last links of the great chains, the platform's resting stones
    - fungus that glows faintly, old belongings of the dead, Nyx's nest
  - **Floor 0**:
    - ovens, pots and ladles
    - sacks and barrels of food, a cutting table, hanging meat
    - the guards' table with cards and mugs, the duty ledger, the keys on hooks
    - the chain machine's gears and counterweights, the drain grate
- **Lighting and air**:
  - torches and lamps flicker and fade with depth
  - mist hangs in the shaft
  - dust in the light, drips falling, steam on floor 0
- People: Corvin, prisoner variants (by zone), guards and cooks. Nyx is approved; she's exported when the chapter is
  built.
- Creatures: centipede, blind fish, bats.
- Lighting: cold, wet, dark; fog in the shaft; drips.

## 9. Sound and music
- **Music** (written new, rendered like the other dark tracks):
  - "the Pit": slow, low, dripping
  - "the Bottom": near silence, a hum
  - "the escape": fast, with drums
  - a title track for a Chapter VI save
- **Sounds**:
  - the platform: chains, grinding stone, its stop, its jolt and fast rise
  - gas hissing
  - eating and drinking
  - rats, centipedes, bats
  - splashes, dripping
  - the kitchen
- **Ambience**: drips, distant voices, chains.

## 10. Order of work (each step ends in a play check)
| Step | What | Check |
|---|---|---|
| A | The simulation + tests (**done 2026-10-28**) | EditMode tests pass |
| B | The scene: one floor, the hole, the platform moving, riding, empty floors skipped (simple stand-in shapes, replaced in G) (**done 2026-10-28**) | ride from floor 1 to 10 |
| C | Hands, no inventory, the 6 sectors, eating, poison bubble, death rule (**done 2026-10-28**) | a day on floor 6 |
| D | Prisoners and creatures, the 3-day move (**done 2026-10-28**, rats only; centipedes, blind fish, bats need Blender models: step G) | three moves in a row |
| E | The five spells (**done 2026-10-28**) | each spell in play |
| F | Corvin, the Bottom, Nyx, the climb, floor 0, the escape, the chapter end (**done 2026-10-28**, stand-in looks; no cutscenes yet) | the whole chapter in one run |
| G | Art (Blender approvals as one batch), sound, music, cutscenes (after the user's notes), gallery, title, achievements (**art in progress 2026-10-28**: people + the kit done; creatures in the cc-fork session; sound, music, title, gallery, achievements, cutscenes still to do) | the chapter with real art |
| H | Full play test + release build | the .exe from Chapter V's end to Chapter VI's end |

## Decided (the user, 2026-10-28)
1. **One scene**, floors built at runtime (plus the visual-only floors above and below, the Bottom and floor 0 by hand).
2. **Stand-in shapes during steps B–F**; all replaced with Blender art in step G before the chapter counts as done.
3. Chapter VI starts **straight after Chapter V's ending card** (the arrival cutscene follows), and a save made at
   Chapter V's end starts it from the title's Continue the same way.

## Cutscenes (the user's notes, 2026-10-28; step G)
Every scene goes into the gallery's Chapter VI page. The hero's lines are written by Claude (short and plain); the user
can change them.
1. **6.1 The Pit (arrival).** Black. He comes to on the cold floor of floor 6 and gets up slowly, trying to understand
   where he is: walls, the scratched 6, the hole, prisoners staring. Title card "Chapter VI · The Pit". Checkpoint save.
2. **6.2 Over the edge.** The first time he steps up to the hole he looks down. The camera drops fast down the shaft as if
   falling, the floor numbers flicking past, darker and darker, all the way to the Bottom: near black, two faint eyes.
   It looks back up at the tiny square of light, then cuts to him, stunned, with a line.
3. **6.3 The first platform.** He sees the platform come down for the first time, with the food laid out on it.
4. **Riders.** Prisoners really ride the platform: some hop on at a stop and get off at a later one. The first time he
   sees one, a short scene.
5. **Finding Nyx.** The Bottom is truly black (no glowing fungus). Coming near, only her eyes show. With light (his
   Ember, or a dying lamp by the nest that catches as he steps close) he sees her sitting on the ground, back to the wall.
6. **Nyx stands.** Fed and clean, she gets up slowly, stretches, eyes alight, a few lines, then teaches Shadowstep.
7. **The escape.** Up on floor 0 with her: the guards attack, and she kills them all very fast with her skills. She kicks
   the staff door open and you run out. **The door replaces the drain** (a new Blender door for approval).
8. **Stage changes.** The first time he wakes or steps off in a new depth stage (the Drip, the Rot, the Hungry, the
   Bottom): a few seconds over the floor, the stage's name on screen, a line from him, then a checkpoint save (dying
   loads it).

## More change over time (the user, 2026-11-07)
The Pit felt "the same over and over". In the user's order (people first):
1. Talk with prisoners: left click talks, right attacks; rumours, tips, deals (give, trade, ask). **Done 2026-11-07.**
2. Hunger changes moods; prisoners remember the hero (favour); lean and feast runs. **Done 2026-11-07.**
3. Prisoner skills (brawler, chain, poisoner, thief, mad caster); tougher with depth. **Done 2026-11-07.**
4. New weapons, all made from Pit things: bone spear, chain-flail, glass knife, pot-lid shield (Blender, the user approves) **Done 2026-11-07** (models approved; carried by prisoners and traded, never on the platform).
5. Floor variety: flooded, collapsed, a shrine, cages, wall writings telling a story (Blender, the user approves). **Done 2026-11-07** (about one floor in eight; the story is Ansel's diary, 11 entries).
6. Prisoners react to Nyx (fear, gang up, ask to come); Corvin grows old and dies if never fed; Nyx talks on the way up. **Done 2026-11-07.**
