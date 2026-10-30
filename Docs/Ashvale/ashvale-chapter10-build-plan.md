# Ashvale – Chapter X build plan: The Camp in the Canopy (2026-10-30)

From `ashvale-chapter10-design.md` (its "Answers", "phases and errands" and "cutscenes" sections are binding).
**Approved by the user, 2026-10-30: build it.** Also answered:
- the spider and the bat reuse Chapter I's and Chapter VI's models, rescaled and re-tinted;
- Aldren's note can be opened, at a cost;
- the Blender models are approved in one batch at the end; stand-ins until then.

Other items marked **Proposed** are still the user's to confirm when they come up.

**Status 2026-10-30:** built through step 13.9 (see the dev status's Chapter X sections). Later answers: models approved and exported; four new music tracks; the six proposed achievement names; the title backdrop at dusk in rain. Still open: the achievement icons, a hand-played run and balance.
The hero is about level 90–95 here, as at the end of IX.

## 0. Chapter IX: the government scene (before the teleport)
- **"The War Council"** (`WarCouncilScene`, Chapter IX's gallery page).
  - It plays after "Let's go" and before "The Horizon": `VaelorLessons` "Let's go" → War Council → Horizon → the IX card.
  - The set is the Keep's War floor (the approved `Keep/view_2_war.png`, "The Keep · Level 1"):
    - a round table with the campaign map, columns, red banners, weapon racks, one hanging ring lamp;
    - a cutscene set, built in code from the new Keep pieces (step 11), not a playable room.
  - **Present:**
    - Marshal Garran Stroud: loud, slams the table;
    - Lord Chancellor Cassius Graive: cold, counts the losses;
    - Archmagister Lucan Mire: quiet, "we may be attacked";
    - a messenger;
    - the woman's silhouette in the shadow past the lamp's ring, silent (one slow turn of the head, nothing more).
  - **The beats (design §1):**
    1. "We can close the book on Ashvale."
    2. "We have a rough location for the Revolutionary Camp. We'll confirm it, and if it's true, we destroy it."
    3. The messenger: the army failed, the agent is dead, the fourth villain stepped in.
    4. Anger (Stroud), the cost (Graive), then wariness (Mire): "All three are loose. We could be attacked."
- **A save that already finished IX** (`chapter9_done`) hasn't seen it: the scene plays once at the start of Chapter X,
  before the arrival (flag `ch10_war_council_seen`).

## 1. The chapter's frame
- `CanopyStory` holds every id (flags, quests, NPCs, items, arrivals). **All ids are new and permanent.**
  - Flags: `chapter10_started`, `chapter10_done`, `ch10_phase2`, `ch10_phase3`, `ch10_war_council_held`,
    `ch10_fire_night`, `ch10_fall_started`, `ch10_fall_done`, plus one per errand.
- `GameSession.BeginChapter10`: StoryScreen's IX card → X (today it says "to be continued").
- The title's chapter check and the save list label "Chapter X".
- The Chapter X card at the end; its Continue says "to be continued in Chapter XI".
- The gallery's Chapter X page.
- Saves:
  - the hammock (sleep and save);
  - an auto-save at the start of each phase;
  - the fall has its own checkpoint.

## 2. The scene: the canopy, 1 km up
- `Scenes/Chapter10 Canopy/Canopy.unity`, built by `CanopyBuilder` (menu "Ashvale/Chapter 10/Build Canopy (scene)").
- The camp stands at a real **y ≈ 1,000 m**.
  - Below it: the jungle's crowns thinning into dark trunks and a dark floor far down (distance meshes, never walkable).
  - **Proposed:** a few thousand GPU-instanced leaf clusters and trunk segments, as Chapter VII's `GroundGrowth`, so
    looking over a rail shows the drop.
- **Three layers** (design §3):

  | Layer | Height above the camp deck | What is there |
  |---|---|---|
  | The crown | +20–30 m | the lookout, the signal fire, Nyx's lonely branch |
  | The camp | 0 | Bram's command platform, the plans table, the mess hall, the training hall, the armoury, the healer, Dora's kitchen, the hammocks, Vaelor's hut, the rebels' huts |
  | The low branches | −40 to −120 m | the rope lift's foot, the dark storeroom, the boars' and apes' branches; lowest down, the spiders' webs and the glow-fungus |

- **Getting around:**
  - plank decks and rope bridges in the camp; ladders and the rope lift between layers (a lift ride, like the Pit's platform);
  - below the camp, **branch to branch**: click a branch across a gap and the hero jumps by himself.
    - NavMesh links with a scripted arc; he can't miss.
    - `CityChase`'s link crossing is moved into a shared `LinkJumper` (so Chapter V's roof chase uses the same code).
  - Rails and NavMesh edges keep him on the wood. **Nobody falls before the fire night.**
- **Light by height** (as the Pit's light by depth):
  - bright and green at the crown and the camp;
  - dimmer below by day, black at night: a torch, a lantern or Ember is needed.
- **Weather** (on Chapter VII's rain and wind; **no fog, no snow**):
  - rain from light to very heavy (a new heavy step: denser streaks, loud drumming on the leaves and roofs);
  - strong wind:
    - the trees' crowns sway;
    - the rope bridges swing (a visual sway; the hero's model rides it);
    - on a bridge in strong wind the hero walks slower (−35 %).
  - Mostly look and sound.
- Day and night (the clock), hunger and thirst on (Dora feeds you; rain barrels for water).

## 3. The people
- **Bram Coldwater** (`npc_c10_bram`, his Chapter VIII look) leads: on the command platform by day, at the plans table at dusk.
- **The Three** (`npc_c10_ezra`, `npc_c10_nyx`, `npc_c10_vaelor`), with routines on the day clock:
  - **Ezra:** trains recruits on the training platform by day;
  - **Nyx:** alone on the lookout or her branch, a different place each day; short answers;
  - **Vaelor:** at the plans table in the morning, in his hut in the afternoon;
  - **all three** eat together in the mess hall at 12:00 and 19:00.
- **The rebels**, each with a story (why they joined, what they hold against the government, what they want):
  - Garrick (`npc_c10_garrick`, Chapter I's smith): the armoury;
  - Dora Quell (`npc_c10_dora`): the kitchen;
  - Aldren Voss (`npc_c10_aldren`): the deserter;
  - Old Fenn Rusk (`npc_c10_fenn`): the boatwright, building boats in pieces on a deck;
  - Merrow (`npc_c10_merrow`): veiled, the healer's helper;
  - Kip (`npc_c10_kip`): the runner;
  - Tomas and Agna (`npc_c10_tomas`, `npc_c10_agna`).
- **Proposed:** about 12 nameless rebels (recruits on Ezra's platform, cooks, lookouts, carriers) for life.
- **Services:**
  - the armoury (Garrick): buys, sells and upgrades (the existing upgrade system), stocking the Chapter IX tier;
  - the healer: potions;
  - Dora: food, once she trusts you;
  - the hammock: sleep and save.

## 4. The planning, played (3 phases, 10 errands)
Quests `q_ch10_*`, one per errand, plus the chapter's main line `q_ch10_camp`.

**Phase 1, the new one (trust)**
1. `q_ch10_introduce`: Bram: "Introduce yourself to everyone. Nobody here knows you." A tick for each rebel met.
2. `q_ch10_meat`: Dora: "Hungry people don't talk. Bring me meat." Hunt climbing boars in the low branches (5 boar meat).
3. `q_ch10_note`: Aldren: "Prove you're no spy." His sealed note goes to Merrow.
   - **Proposed:** the bag has "Open it" on the note.
   - Opening it sets `ch10_note_opened`: Merrow sees the broken seal, Aldren stays cold one phase longer. The quest goes on either way.
4. `q_ch10_garrick`: Garrick knows you from Ashvale (cutscene "You're Alive"); the armoury opens.

**Phase 2, messenger** (an auto-save as it starts)

5. `q_ch10_boats`: Fenn needs resin and rope.
   - The resin is on the howler apes' tree (fight the pack).
   - The rope comes from Tomas.
6. `q_ch10_charm`: Tomas's and Agna's story; Agna wants a bat-wing charm (giant bats) as "proof you fought for us".
7. `q_ch10_news`: the news chain: Aldren's patrol notes → Fenn (how many boats) → Vaelor (the timing) → Bram. Kip runs along and jokes.
8. `q_ch10_ember`: Vaelor's main quest:
   - fetch glow-fungus from the lowest branches (spiders, moths);
   - he makes the skillbook;
   - light the dark storeroom to try it.
   - "Why do I need it?" "You'll see. It's part of the plan."

**Phase 3, the war council** (an auto-save as it starts)

9. `q_ch10_council`: everyone at the plans table at dusk. Cutscene "The Plan": the book's pages turn with what is said
   (the island, the walls, the cisterns). Boats by night, the cisterns; the rebels storm the Water Gate as a distraction.
   The assault is set for dawn.
10. `q_ch10_evening`: a free evening (eat with the Three, spar, the hammock). Sleeping, or midnight, starts the fire night.

- **Some won't talk yet:** until their errand's condition, each such rebel has a short "not now" line (kind, a little
  bullying).

## 5. Ember: the skillbook and the upgrade
- `item_book_skill_c10_ember`, a new book that teaches **the same `skill_pit_ember`**, so the Pit's spell and the camp's
  are one.
- A hero who already knows it gets the upgrade instead: flag `ch10_ember_upgraded`.
  - `HeroEmber` reads it: the light 7 → 11 m, the singe radius 2.2 → 3 m, mana per second ×0.6.
  - The spellbook tooltip says "Ember (Vaelor's)".
- The test: the storeroom has no light at all; it counts as done when Ember is lit inside for 3 s.
- EditMode test: the book teaches it or upgrades it, and old saves keep their Ember.

## 6. Creatures of the branches (level 90–95, on Chapter VIII's scaling)
| Creature | Where | What it does | Drops |
|---|---|---|---|
| climbing boar | middle–low branches | charges along a branch | boar meat (Dora) |
| tree viper | anywhere below the camp | still until close, a poison bite | — |
| howler ape | the apes' tree | packs; throw fruit from range, leap across gaps by the links | ape resin from the tree |
| giant bird | the crown and open gaps | swoops from the air, then climbs away | feathers |
| giant bat | low branches, at night | swoops; drawn to light | bat wing (Agna's charm) |
| web spider | the lowest branches | webs between branches slow you; ambush | silk |
| giant moth | the lowest branches | drawn to light (torch or Ember), a blinding dust | glow dust |

- They don't refill while you watch: once a day per branch, as in VIII.
- **Proposed:** the spider reuses the approved Chapter I cave spider, scaled and re-tinted; the bat reuses Chapter VI's bat,
  scaled ×2.5. Everything else is new.

## 7. Spars with the Three (side activity)
- Talk to Ezra, Nyx or Vaelor: "Spar with me?"
- **When they say no (Proposed):**
  - Ezra: only between 8:00 and 18:00, not while eating;
  - Nyx: only after dark, and only from phase 2;
  - Vaelor: only after his Ember quest;
  - each one once a day.
- **On yes:**
  - they walk to the training hall at their own pace;
  - when they arrive, "Prepare yourself" shows (the boss bar's scripted label);
  - 15 s later they attack.
- **The end:** whoever has lost 50 % of their HP first. Nobody dies; the loser stands down.
- Skills: on Chapter IX's skill sets.
  - Ezra: heavy swings and a charge (new, small);
  - Nyx: Chapter VI's shadow step and a poison cut;
  - Vaelor: `c9_vaelor_duel`'s geysers, shield and blinks.
- XP for a win; a flag per win (an achievement for beating all three).

## 8. The fire night and the fall
- **"The Night"** (cutscene): a storm that dies down, a horn below, saws, fire climbing the trunks; the wind fans it.
- **The camp burning** (about 60 s of play): the four run from Bram's platform to their tree through fire and falling
  boards; the bridges burn behind them. No rebels are seen dying.
- **"The Tree Leans"** (cutscene). The checkpoint `ch10_fall_started` is set here and saved.
- **The fall** (`TreeFall`, about 2½ minutes, hard). The tree is one big moving rig, falling and turning through the other
  crowns.
  - **A, the lean (about 30 s):** run up the tilting deck while crates and planks slide down past (dodge them).
  - **B, through the crowns (about 80 s):** the core.
    - A branch or a rope glows when the tree passes it; click it within the window (**Proposed:** 1.2 s, slow motion
      while it is open) and the hero jumps.
    - Miss it and he falls: a death, and the fall starts again.
    - Burning debris falls: red rings on the deck show where; step out.
    - Rope swings: grab a glowing rope, swing, and click again in the bright window to let go onto the next branch.
  - **C, the low canopy (about 40 s):** down burning vines and the last branches, then the drop into the river.
  - **The Three** jump on their own branches, in their own places, and always make it.
- **Dying:** back to the checkpoint; "The Tree Leans" is skipped the second time.
- **"The River"** (cutscene): the current carries them away; on the bank, the camp burning above. "The plan's ash. So we
  go now." → `chapter10_done`, the save, the Chapter X card.

## 9. Cutscenes (all into the gallery)
- **Chapter IX's page:**
  1. The War Council.
- **Chapter X's page:**
  2. Into the Canopy: out of the teleport onto a deck; the camera drops over the edge, 1 km down.
  3. You're Alive (Garrick).
  4. The Plan (the war council, with the book's pages).
  5. The Night.
  6. The Tree Leans.
  7. The River.
- Real-world sounds in every one: rain on leaves and roofs, boards, ropes creaking, the horn, saws, fire, cracking wood,
  the splash.

## 10. The plans table: the book
- A new window, `PlansBookWindow` (Gilded Dusk), opened by clicking the plans table.
  - Left and right pages, page turning (←/→, a click on the corner, a paper sound).
  - Pages:
    1. the island map;
    2. the six Keep plans;
    3. the six Keep views.
    - Each page shows the sheet's own title.
- The approved PNGs are copied into `Art/Resources/Plans/`; `Docs/Ashvale/Maps` stays the source.
- The war council's cutscene drives the same book (it turns to the pages being talked about).

## 11. Models (Blender, in the game's style; renders for the user's approval before export)
- **The canopy kit** (`Blender/tools/canopy_kit.py`):
  - giant tree trunk segments with buttress roots and moss;
  - crown clusters, big leaves, branches (walkable, flat on top);
  - plank decks, rails, rope bridges (planks + rope);
  - ladders, the rope lift;
  - treehouses (round and square, leaf-thatched), the mess hall, the training platform, the lookout, the signal fire;
  - vines, glow-fungus, webs;
  - burnt and broken versions for the fire night.
- **Camp props:**
  - the plans table with its book;
  - a hammock, the kitchen, the armoury rack, the healer's shelf;
  - boat pieces, rope coils, resin pots, rain barrels.
- **People:**
  - new: Dora, Aldren (a torn white-and-gold uniform), Fenn, Merrow (veiled), Kip, and the nameless rebels' outfits;
  - the governors: Stroud, Graive and Mire, from the design's look table;
  - the messenger;
  - the woman's silhouette (a dark, tall figure, no face).
  - Bram, Tomas, Agna, Garrick and the Three already exist.
- **Creatures:** the climbing boar, tree viper, howler ape, giant bird, giant moth (+ the reused spider and bat, see §6).
- **The Keep's War floor pieces** for the cutscene set: the round table, columns, banners, weapon racks, the ring lamp.
- **Proposed:** no new weapon tier in X (Garrick upgrades the IX tier). Chapter XI can bring the next one.

## 12. Music, the title backdrop, achievements (all Proposed)
- **Music** (FluidSynth, as before; the user listens before they stay):
  - `Canopy`: the camp by day, marimba and wooden flutes over soft strings;
  - `CanopyNight`: the camp at night, low and sparse;
  - `LowBranches`: below the camp, dark and close, low drums;
  - `TreeFall`: the fire night and the fall, hard and fast;
  - the War Council reuses the Chapter IX council music.
- **The title backdrop:** the camp at dusk in the rain, the camera slowly circling the command platform, lanterns lit.
  Music: `Canopy`.
- **Achievements**, hidden until earned (names for the user to choose):
  - `ACH_NOBODY_KNOWS_YOU` "One of Us" (Phase 1 done);
  - `ACH_EMBER_KEPT` "Vaelor's Flame" (the Ember quest);
  - `ACH_SPARRED_ALL` "Bruised by the Best" (beat all three in a spar);
  - `ACH_THE_PLAN` "The Plan" (the war council);
  - `ACH_FELL_1000` "A Thousand Metres" (survive the fall);
  - `ACH_CHAPTER_10` "The Camp in the Canopy" (`chapter10_done`).

## 13. Order of work
1. Step 0: the War Council scene in IX (with stand-in governors until the models).
2. The frame (§1) and the scene skeleton: decks, bridges, links, layers, light by height, weather.
3. The people and routines, the services, the hammock; the plans book.
4. The errands, phase by phase; Ember; the creatures with stand-in looks.
5. Spars.
6. The fire night and the fall.
7. The cutscenes.
8. Blender: the kit, people and creatures. **One batched approval** for the user, then export and swap the stand-ins.
9. Music, the title backdrop, achievements.
10. Balance at level 90–95; the whole chapter from a Chapter IX save in one run; the review sheets (with models.html);
    the dev status; a commit message.

## 14. Done means
- The chapter plays end to end from a Chapter IX save.
- Every new cutscene is in the Cutscene Gallery.
- EditMode tests all pass (new ones: the ids, the Ember book and upgrade, the spar rules, the fall's checkpoint).
- The user's saves are backed up before every play test and byte-identical after.
- The dev status is updated, and a commit message suggested. No push.

## 15. Changes from the final design ("Answers, part 4", 2026-10-30), against what is built
Most of the chapter was already built from the earlier plan (see the dev status). These are the differences; approved by the user
and built on 2026-10-30.

1. **Getting between levels.** Built: the rope lift, the lookout ladder, a vine ladder, branch jumps. **Add:**
   - spiral stairs round the Command and Sleeping trunks between the decks and the middle band (kit piece `CK_Stairs`);
   - rope ladders on two more trunks (`CK_Ladder`);
   - zip lines, one way, from the camp down to two lower trees (a "Zip" link: he rides a handle down the rope;
     `CK_ZipLine`); new Blender pieces go to the user for approval.
2. **The council's choice.** After "The Plan", Bram asks who leads the Water Gate distraction: Aldren (he knows the
   guards), Fenn (he knows the water) or Bram. Saved as one of `ch10_gate_aldren` / `ch10_gate_fenn` / `ch10_gate_bram` for Chapter XI.
3. **Spars at full power.** The Three are stronger than the hero: Ezra, Nyx and Vaelor get about twice their present
   health and damage (measured at level 90–95 so a fight is hard but winnable). A win gives XP only.
4. **Arrival at dusk.** The chapter starts at about 18:30 (orange light, the lanterns coming on).
5. **No day limit.** Already so; nothing to change.
6. **Achievements: five**, replacing the six added earlier today (not yet on Steam):
   `ACH_ONE_OF_US` "One of Us" (every rebel's trust: phase 2 reached), `ACH_BESTED_VILLAIN` "Bested a Villain" (any spar
   won), `ACH_LIGHT_IN_DARK` "Light in the Dark" (Ember learnt or upgraded from Vaelor's book), `ACH_LONG_WAY_DOWN`
   "Long Way Down" (the fall survived), `ACH_CHAPTER_10` "The Camp in the Canopy". Icons for approval.
7. **Music: warm and hopeful.** Re-arrange the rendered tracks: by day hand drums (melodic toms), flute and strings;
   at night a campfire tune (nylon guitar, recorder, warm pad); the fire night its own urgent track (as now). The low
   branches' darker track stays (the user chose to keep it).
8. **Title backdrop:** the camp at dusk with lanterns, swaying bridges and the green below; **no rain** (built with rain).
9. **Garrick:** unchanged ("You're Alive" stands).
