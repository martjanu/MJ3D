# Ashvale – Chapter XI build plan: The Assault, part one (2026-10-30)

From `ashvale-chapter11-design.md`. Everything marked agreed there is binding.
**Approved by the user, 2026-10-30 ("Approve it"), with its Proposed items. Building started 2026-10-30: steps 1–8 are done (§17–§23).**
Items marked **Proposed** are Claude's choices for the user to confirm or change.
The hero is about level 95–100 here (the end of X).

## 0. What already exists to build on
| Need in XI | Existing system | From |
|---|---|---|
| Jungle regions, wind, rain, ground growth | `WildwoodBuilder` + `.Growth`, `WildwoodRegion`, `RegionExit`, `GroundGrowth`, `FoliageWind`, `WildwoodWeather`, `ForestSounds` | VII |
| Hunger, thirst, the day clock, sleep | `SurvivalNeeds`, `GameClock`, `HeroRest` | VII–IX |
| The fever | `HeroPoison` (as a pattern: a status with a cure item) | VIII |
| Wild creatures with dens, once a day | `WildAnimal`, `CanopyCreatures` | VII, X |
| Nyx's stealth | `Stealth`, `SightCone`, `HunterSenses`, `HunterPatrol`, `SearchDirector`, `SearchLevel`, `HidingPlace` | VII |
| Climbing, ladders, links | `ClimbPoint`, `LinkJumper` (Jump, Ladder, Lift, Zip) | VIII, X |
| The Three fighting beside the hero | `VaelorCompanion`, `NyxCompanion`; the spar skill sets in `Spar` | VI, IX, X |
| The camp talk | `TableTalk` + `TableTalkWindow` | IX |
| Boss fights, telegraphs, the boss bar | `BossPhaseLogic`, `BossTelegraphs`, `EnemySkillSet` | all |
| Dark places that need Ember | `DarkRoom`, `HeroEmber` | X |
| Fire, rain, real sounds | `CanopyFire`, `CanopyWeather`, `FireSound`, `WaterSound` | X |
| The governors' room | `KeepWarSet`, `WarCouncilScene`, the Keep pieces | IX |
| The island map | `Docs/Ashvale/Maps/capital_island_map.png`, `PlansBookWindow` | X |
| City streets, roofs, walls | `CityKit`, `TownWallBuilder`, `ChaseRoofs` | V |

**New systems XI needs** (the risky part, built first):
1. **Playing as the Three** (`PartyControl`): a mission puts the player in Nyx's, Ezra's or Vaelor's body with their
   fixed kit. In the wardens' fight it switches between all four live.
2. **The stage clock** (`MissionClock`): timed stages, restart on failure, the HUD.
3. **The rewind** (`NightRewind`): four missions over one stretch of story time, with crossings.

## 1. The chapter's frame
- **`AssaultStory`** (Proposed name) holds every id. **All ids are new and permanent.**
  - Flags:
    - `chapter11_started`, `chapter11_done`;
    - `ch11_council_seen`, `ch11_camp1_done`, `ch11_day1_done`, `ch11_ridge_seen`, `ch11_camp2_done`,
      `ch11_scouted`;
    - `ch11_split`, `ch11_m_nyx`, `ch11_m_ezra`, `ch11_m_vaelor`, `ch11_m_hero`;
    - `ch11_alarm_seen`, `ch11_wardens_won`.
  - Items:
    - `capital_maps_book`, `jungle_herb`, the creature parts, the new gear tier (§10).
- **`GameSession.BeginChapter11`:** X's card → XI. Today the card says "to be continued in Chapter XI"; it becomes
  Continue.
- **The title:**
  - the chapter check and the save list label "Chapter XI";
  - the title backdrop (§12).
- **The Chapter XI card** at the end; its Continue says "to be continued in Chapter XII".
- **The gallery's Chapter XI page.**
- **Saves:**
  - at each camp (the agreed checkpoints: the river bank, the ridge camp, the reed camp);
  - at the split, and after each finished mission;
  - before the wardens' fight.
  - Dying on the march → the last camp, the day starting over. Dying in a mission → that stage again.

## 2. Scenes
Three new scenes, each built by its own builder (menu "Ashvale/Chapter 11/…"):

| Scene | Builder | What is in it |
|---|---|---|
| `Chapter11 Jungle/Jungle.unity` | `JungleBuilder` (on `WildwoodBuilder`'s patterns) | Day 1 the river lowlands, day 2 the high forest up to the ridge, each 15–20 min of walking, with the camps |
| `Chapter11 Capital/Shore.unity` | `CapitalBuilder.Shore` | The reed camp, the scouting spot, the sewer outfall; the island across the water |
| `Chapter11 Capital/Capital.unity` | `CapitalBuilder` | Ring I (the Harbour Wall, the Water Gate, the bell tower), the sewer under it, Ring II (back streets, roofs, the Mage Tower, the Iron Gate's winch house), the Golden Wall's gate square. The Keep is a distance mesh only |

- **The Capital's layout** follows the approved island map (`capital_island_map.png`). Only the slice the missions
  use is built and walkable; the rest is distance meshes.
- **Proposed:** one Capital scene holds all four missions. Each mission switches on its own part (spawn, routes,
  guards), so the crossings happen in the same place.
- **Light:**
  - dusk turning to night over the missions;
  - rain throughout, heavier by the wardens' fight;
  - lamps on the walls, light falling through the street drains into the sewer.

## 3. The government scenes (in the Keep's War room, `KeepWarSet`)
- **"My Lady"** (XI's first scene, before the river):
  1. Stroud reports the camp destroyed.
  2. Graive reads the dead: Dora, Tomas, Agna, Merrow. Others are alive, whereabouts unknown, and the four villains
     are not among the dead.
  3. Stroud wants to hunt them.
  4. The woman steps out of the shadow into the lamp's light: about sixty, grey-streaked hair pulled back, a plain dark
     robe, one silver ring. "Don't be foolish." A few calm, cold words; the three go silent. They call her "my lady".
- **"The Bell"** (after the Iron Gate opens):
  1. The bell rings over the city and a runner bursts in.
  2. The governors argue.
  3. She stays calm and sends for the three wardens of the Golden Gate.

## 4. Out of the river, and the march (the Jungle scene)
- **"Out of the River"** (cutscene):
  - the four surface downstream and drag themselves onto a sandbank;
  - far upstream, the canopy is still burning.
  - Then play, at night: walk to a dry spot and make camp.
- **Camp 1:**
  - a fire, food shared;
  - the table talk (topics: the dead we don't know about, what now, the plan without boats, why not fold there);
  - it ends in "We go at first light". Sleep → dawn, day 1.
- **The march:**
  - The Three walk their own set route at their own pace, fight what attacks them, and wait if the hero falls behind.
    - **Proposed:** a new `JungleWalker` built on `VaelorCompanion`'s fighting, with a waypoint route and "wait for
      the hero" within 25 m.
  - Hunger, thirst and the clock are on; dawn to dusk is one region.
  - Side branches hold herbs, food, water, dens and a few chests in the ruins.
- **Day 1 → camp at dusk** at the region's end (a save). **Day 2** in the high forest.
- **"The Ridge"** (cutscene, about half way through day 2):
  - the lake, the island, the three rings of walls, the Keep on top;
  - the Three name the walls and Vaelor points out the sewer outfall;
  - the maps book is given here.
- **The descent to the shore at dusk** → the reed camp (night 2: no fire, the table talk again).
- **Day 3, scouting (about 10 min):**
  - a spyglass on the shore; three patrols to watch, each marked on the map when watched long enough;
  - small talk with the Three;
  - then wait for dusk.
  - **"The Rain"** (cutscene): the rain starts and they go to the sewer pipe.

## 5. The creatures (level 95–100, on Chapter VIII's scaling)
| Creature | Where | What it does | Drops |
|---|---|---|---|
| crocodile | river, swamp pools (day 1) | still in the water, a lunge; slow on land | croc hide |
| giant mosquito | swarms at dusk, swamps | small bites that build the fever | — |
| leech | in the water (day 1) | clings and drains while you stand in the water | — |
| constrictor snake | roots, ruins (day 2) | grabs and holds; mash to break free | `item_snake_skin` (existing) |
| jaguar | high forest (day 2) | stalks unseen, pounces from cover | jaguar pelt |
| giant beetle | ruins (day 2) | armoured, in packs; hit from behind or with fire | beetle shell |
| sewer creature | the sewer | **Proposed:** a pale blind crawler, drawn by sound | — |

- **The fever:**
  - each mosquito bite adds to a fever meter; when it is full, the hero has a fever;
  - the fever blurs the screen edges and slows stamina regen;
  - a `jungle_herb` (gathered; Nyx tells you which) or a potion cures it.
- **Snakes:** the existing Cobra or Giant Snake model (II) if it fits, re-tinted and scaled; otherwise new.
- Dens restock once a day, as in VIII.

## 6. The split, the rewind, the clock
- **"The Split"** (cutscene, four versions):
  - it always opens the same way: the rain, the outfall, the hero lowered into the shaft;
  - then it follows whoever leaves: Nyx, then Ezra, then Vaelor, then (last) the hero's own way down.
- **The rewind (`NightRewind`):**
  1. a fade;
  2. the clock spins back ("Earlier that evening…");
  3. the next version of the split;
  4. a card with the character's name and goal.
  - Finished missions are saved; a mission quit half way starts again.
- **The stage clock (`MissionClock`):**
  - top centre, 3–4 minutes per stage, with the stage's goal under it;
  - red under 30 s, with ticking.
  - The clock running out, a death, or (Nyx) being seen → that stage starts again from its own start point, the
    clock reset.
- **Crossings:**
  - each crossing is a short cutscene or a scripted moment, keyed to the stage;
  - the other side of a crossing is already known from earlier missions, so the same shots are reused from the other
    angle;
  - all crossings follow the timeline in the design's §5.

## 7. The four missions
**Playing as the Three (`PartyControl`, Proposed approach):**
- The player's controller drives a party member's body.
- Each of the Three has a fixed kit:
  - a weapon, four skills on the skill keys, 3 healing potions;
  - no inventory, no gear changes.
- Their stats are fixed at the hero's level.
- The hero's own inventory and gear are set aside untouched and come back after the mission; **the save never holds
  the Three's kit**.

| Mission | Stage 1 | Stage 2 | Stage 3 | Stage 4 |
|---|---|---|---|---|
| **Nyx** (daggers, shadowstep, poison cut, smoke; silent takedowns) | Along the shore; Vaelor folds her onto the wall | The wall top, past the guards (sight cones, search, bodies found), to the bell tower | Kill the bell guard quietly; wave to Ezra | — |
| **Ezra** (greatsword, charge, war cry, ground slam) | In the reeds: the tremor, then Nyx's wave | Break the Water Gate; hold the square against waves, with the Water Gate leader and a few rebels, until the violet flash | Fight through the streets to the Iron Gate | — |
| **Vaelor** (fire bolt, geyser, fold, shield) | Fold roof to roof (fold targets on roofs, unseen), folding Nyx onto the wall | Follow the tremor's dust; pull the hero out of the flooding tunnel | Up the Mage Tower; break 3 ward stones while battle-mages climb | — |
| **The hero** (the player's own gear and spells; Ember) | Down the pipe, walkways, patrols, sewer creatures, dark stretches; blow the rusted grate (the tremor) | The flooding tunnel; valves and grates; Vaelor pulls him out | Ring II's back streets | The winch house: hold until the ward breaks, turn the winch |

- **Nyx:** being seen restarts the stage. The rain shrinks the guards' sight cones and hearing (Proposed: −30 %).
- **Ezra:**
  - the Water Gate leader is the rebel chosen in X (Aldren, Fenn or Bram), from the X save's flag;
  - read from `CanopyStory.GateAldren` / `GateFenn` / `GateBram`; in old saves without one, Aldren.
- **Vaelor:** fold = click a marked fold point in sight (a new `FoldPoint`, using `LinkJumper`'s jump).
- **The hero:** the water rises faster in the rain (the flood stage's own clock). Rain weakens fire in the open
  (Proposed: −25 % fire damage outside).
- **The Water Gate leader's look:**
  - the people models from X;
  - the surviving rebels reuse X's rebel outfits.

## 8. The Iron Gate, the Golden Gate, the wardens
- **"Through the Iron Gate"** (cutscene):
  1. the winch, the gate rising;
  2. Nyx jumps down, Vaelor folds in, Ezra fights his way in;
  3. all four through, the Golden Wall ahead;
  4. "The Bell" (§3);
  5. the three wardens come down.
- **The fight** (no clock), in the gate square, at night, in pouring rain:
  - **the knight:** tower shield and halberd; blocks from the front, sweeping arcs, a shield charge;
  - **the mage:** light lances, chains that root a target, a blinding flare; teleports between two balconies;
  - **the archer:** on the gatehouse; pinning bolts, a volley strip, a smoke-and-move;
  - all three use `BossTelegraphs`. **One shared bar** on top, plus each warden's own bar.
  - **Switching:**
    - keys 1–4, or Tab to cycle;
    - a quick camera swing;
    - portraits with health bars on the left.
  - The others run their AI: Ezra takes the knight, Nyx the archer, Vaelor the mage (their best matches) unless the
    player takes over.
  - The Three go down and get up again after a few seconds; the fight is lost only if the hero falls → the fight
    starts again (the save before it).
  - Each warden drops one piece of the new gear tier.
- **"The Golden Gate"** (cutscene):
  - the third warden falls;
  - the four push the gate open onto the gardens, the Keep ahead in the night.
  - → `chapter11_done`, the save, the Chapter XI card.

## 9. Cutscenes (all into the gallery, Chapter XI's page)
1. My Lady.
2. Out of the River.
3. The Ridge.
4. The Rain.
5. The Split (the four versions as one gallery entry with a picker, **Proposed**; or four entries).
6. The crossings: The Tremor, The Wave, The Pull, The Ward Breaks.
7. Through the Iron Gate.
8. The Bell.
9. The Golden Gate.
- Real-world sounds in every one: rain on stone, water, the bell, the winch's chain, the gate, footsteps in water,
  fire, steel.

## 10. Gear: the new tier
- **Proposed:** a set one step above IX's:
  - a sword, an axe, a staff and a bow, plus armour (helm, chest, legs, boots), as the Capital garrison's gear;
  - found in the ruins' chests and on mission guards;
  - each warden drops one piece: the knight the armour chest, the mage the staff, the archer the bow.
- Models in Blender (§11).

## 11. Models (Blender, in the game's style; renders for the user's approval in one batch at the end)
- **The jungle kit:**
  - big jungle trees (buttress roots, lianas, broad crowns);
  - palms, ferns, big-leaf plants, reeds, mangrove roots;
  - swamp pools, fallen logs;
  - ruins (stone blocks, steps, broken arches).
  - Ground growth: new jungle plants in `GroundGrowth`.
- **The Capital kit:**
  - wall segments and towers for the Harbour, Iron and Golden walls;
  - the Water Gate, the Iron Gate (with its winch house), the Golden Gate;
  - the bell tower;
  - Ring II houses and roofs (on Vellmark's city kit pieces where they fit);
  - the Mage Tower with 3 ward stones;
  - the sewer (brick vaults, walkways, channel, grates, valves, the outfall pipe);
  - the Keep as a distance mesh.
- **People:**
  - the ruler: about sixty, grey-streaked, a dark robe, a silver ring;
  - Capital guards: spear, crossbow, sergeant, bell guard (gold and white over mail);
  - battle-mages;
  - the three wardens: knight, mage, archer;
  - a runner.
- **Creatures:** crocodile, giant mosquito, leech, jaguar, giant beetle, sewer crawler (and the snake if the old one
  doesn't fit).
- **Props:**
  - the spyglass, the maps book, the jungle herb;
  - the cold camp's bedrolls;
  - the gear tier's weapons and armour.
- **Stand-ins until the batch is approved** (as in X), all replaced before "done".

## 12. Music, the title backdrop, achievements
- **Music** (FluidSynth, the user listens before they stay):
  - ~~`JungleMarch`~~: no music in the jungle, only nature sounds (the user, after the approval);
  - `JungleCamp`: quiet guitar;
  - four mission tracks, all intense (the user, after the approval):
    - `MissionNyx`: shadowy;
    - `MissionEzra`: fighting;
    - `MissionVaelor`: puzzle-like;
    - `MissionHero`: a dungeon sound that brings the sewer to mind.
  - `Wardens`: full and heroic.
  - The government scenes reuse the War Council music.
- **The title backdrop:**
  - a fixed camera in the jungle;
  - jungle trees in front, one or two at the jungle's edge;
  - the Capital's walls and the government buildings far off;
  - leaves and bushes moving in the wind, rain, dusk.
  - Sound: the jungle's nature sounds and the rain, no music (the user, after the approval).
- **Achievements**, hidden until earned (names **Proposed**):

  | Id | Name | When |
  |---|---|---|
  | `ACH_JUNGLE_UNHARMED` | "Not a Scratch" | through the jungle without dying |
  | `ACH_THREE_CLEAN` | "Like Clockwork" | the Three's missions with no stage restart |
  | `ACH_SEWER_SWIFT` | "Ahead of the Flood" | the hero's mission under time (Proposed: all stages with 30 s left) |
  | `ACH_UNSEEN_NYX` | "Never There" | Nyx's mission, never seen |
  | `ACH_WARDENS` | "The Gate Falls" | the wardens beaten |
  | `ACH_CHAPTER_11` | "The Assault" | `chapter11_done` |

  - Steam icons from `achievement_icons.py`; the Steamworks entries are the user's to add.

## 13. Order of work
1. **The new systems on a test map:** `PartyControl` (playing as one of the Three, the save untouched), `MissionClock`
   with stage restarts, the rewind. EditMode tests for these first.
2. The frame (§1): ids, BeginChapter11, title, card, gallery page, saves.
3. The government scenes (§3) in `KeepWarSet`.
4. The Jungle scene: two regions, camps, the Three's walking, survival, the fever, the creatures with stand-in looks.
5. The Shore: the reed camp, scouting, the outfall.
6. The Capital scene skeleton: walls, sewer, Ring II, roofs, tower, gates; NavMesh and links.
7. The missions, in play order: Nyx, Ezra, Vaelor, the hero; the crossings.
8. The Iron Gate, the wardens' fight with switching, the Golden Gate.
9. The cutscenes.
10. Blender: the kits, people, creatures, gear. **One batched approval**, then export and swap the stand-ins.
11. Music, the title backdrop, achievements and icons.
12. Balance at level 95–100, the chapter end to end from a Chapter X save, the review sheets (with models.html), the
    dev status, a commit message.

## 14. Done means
- The chapter plays end to end from a Chapter X save.
- Every new cutscene is in the Cutscene Gallery.
- EditMode tests all pass. New ones cover:
  - the ids;
  - the Three's kit never reaching the save;
  - the stage restart;
  - mission saves and resume;
  - the fever and its cure;
  - the Water Gate leader from X's choice;
  - the switching.
- The user's saves are backed up before every play test and byte-identical after.
- The dev status is updated, and a commit message suggested. No push.

## 15. Size and risk
- **The biggest chapter so far:** three scenes, four playable characters, about 40 new models.
- **The risk is in `PartyControl`** (the hero's controller, camera, HUD and skills all assume the hero). It is built and
  tested first, so problems show early.
- **Proposed:** a review stop for the user after step 1, and again after Nyx's mission (step 7), before the rest.

## 16. Later answers (2026-10-30, after the approval; design §15)
- **The march:**
  - the Three can't die (no health to lose) and kill what attacks them; they still wait when the hero lags;
  - Vaelor's warning before setting off;
  - the route takes about 75 % of the day. If dusk comes before the camp, the cutscene "Vaelor Keeps His Word" plays
    (a portal over the hero, a stone): a death, back to the last camp. It goes into the gallery.
  - **New:** a compass at the top with a sun bar (dawn to dusk, the camp's mark); Vaelor warns at 85 % and 95 %.
  - About 15 short walking exchanges (bubbles).
- **Vaelor's portals:** every attack comes out of a portal opening near him, aimed at the target. Its colour depends
  on the magic. The shield is a portal disc. This applies everywhere he fights, IX and X included: `TravellerSkills`,
  `VaelorCompanion`, his spar and the duel. A new `PortalCast` VFX is shared by all of these.
- **Skill looks:** Nyx's black shadow smoke and green poison trails; Ezra's dust, sparks, shockwave ring and skid marks.
- **The sewer:**
  - the powder keg from a smugglers' cache, lit with Ember (the tremor);
  - the pale blind crawler, which hunts by sound;
  - the flood stage: two valves, a jammed grate, a breath clock, Vaelor's portal;
  - the rain heard muffled, louder under the drains.
- **Nyx:**
  - she can drag bodies or tip them off the wall; found bodies raise the search;
  - the bell guard's death is a short cutscene ("The Bell Guard", into the gallery).
- **Ezra:** 4 waves (spears, crossbows on the wall, a mixed rush, a sergeant with a shield wall).
- **Vaelor's mission:**
  - folds cost mana from a fixed bar, with mana crystals on the roofs;
  - at the Mage Tower, each stone is channelled while battle-mages come up in pairs.
- **The hero's stage 3:** sneaking and small fights in the back streets (the guards are pulled south).
- **Scouting:** the patrols watched on day 3 are drawn on the maps book during the missions.
- **Guards talk** on patrol (short lines, some of them hints).
- **The ruins** belong to an older kingdom (carvings hinting at the ruler's line; a lore note or two).
- **Camps:** cooking (food for the next day), fever cures from herbs, sharpening (a small buff).
- **The Three's stats** are fixed at the hero's level. **The clocks are fixed** (the game has no difficulty setting).
- **"Through the Iron Gate":** the hero opens the gate and sees Ezra amid the wreck, bodies behind him; Nyx jumps down
  from the wall; Vaelor teleports in from far off.
- **Ezra:** stage 1 becomes a ~30 s cutscene, leaving 2 timed stages.
- **The hero's stage 4:** clear the winch house, bar the door, hold until the ward breaks, then hold to turn the winch.
- **The jungle day:** about 25 real minutes from dawn to dusk.
- **Mission ends:**
  - Nyx after the wave (on the wall);
  - Ezra at the Iron Gate after his street fight (stage 3 kept);
  - Vaelor when the ward breaks.
  - They meet only in "Through the Iron Gate".
- **Ezra's stage 3:**
  - many knights between the Water Gate and the Iron Gate;
  - a **mini-boss at the Iron Gate**, the Iron Gate's captain (dark iron armour, a two-handed maul, ground smashes, a
    shoulder charge; a new model), to kill within the clock; the kill completes the mission, though knights still
    attack.
  - In "Through the Iron Gate", Ezra goes through and closes the gate; the knights stay outside for good.
- **"The Bell"** rings the Keep's great bell (Nyx silenced the Harbour Wall's).
- **The rebels** hold the Water Gate behind Ezra and stay outside the Iron Gate (their fate in XII).
- **Nyx's fold onto the wall:** a cutscene in her mission, aimed and cast by the player in Vaelor's.
- **Vaelor's pull:** track the dust and water noise to a street drain, then open the portal in a short window.
- **The violet "go" flash** is a quick goal in Vaelor's stage 2: when Nyx's wave shows on the wall, he casts it into
  the sky (one key). Ezra's mission shows it from below.
- **After the wardens:** boss-sized XP for each warden (a level-up likely), and each drops its piece of the new tier.
- **No traders in XI:** creature parts are kept for XII.
- **The XII hook:** a last shot of the ruler at a high window of the Keep, watching the four in the gardens, rain on
  the glass. Then the Chapter XI card.
- **Music:** six tracks: the camp, four mission tracks (one per character), the wardens. **The jungle has no music**,
  only nature sounds (birds, insects, monkeys, frogs, water, wind in the leaves, rain), on `ForestSounds`' pattern.
- **Hunger and thirst pause in the missions:** they stop at the split and start again after the wardens' fight. The
  Three have none.
- **The maps book (Tab) for all four:** each sees the island map with their own position, their goal and the scouted
  patrols.
- **The stage clock stops** while the game is paused or the inventory or map is open.
- **The fever is cured at the reed camp:** Nyx brews the herb on night 2 for everyone, so the hero starts the
  missions healthy.
- **Crocodiles:** only their eyes and a ripple show above the water; a splash just before the lunge.
- **Leeches:** they drain while the hero is in the water; on land, Ember or a torch burns them off fast, or they drop
  off slowly.
- **The jaguar:** a growl and rustling leaves before the pounce; a dodge in time makes it miss.
- **Ember in the sewer** costs mana as now; the blind crawlers don't notice it, but the lantern patrols see its glow
  from afar.

## 17. Step 1 built (2026-10-30): the new systems, on a test map
- **How playing as the Three works (`PartyControl`):** the hero's own body is lent out.
  - `Become(member)` copies the hero's state the way a save does (`GameStateMapper.Capture`), then puts the member's
    kit on him with the same code that loads a save (`ApplyHero`). The kit is built by `PartyKit.Build` as a
    `SaveData`. He is dressed in the member's model (`Resources/Visuals`: V5_nyx, C4_Ezra, V5_c1_aldric).
  - `ReturnToHero()` loads the copy back.
  - The camera, the HUD, the enemies and the 191 files that use `Hero.Current` work as they are.
  - **The save never holds a kit:**
    - saving is refused while a member is played ("Not during the assault…");
    - `GameSession.CaptureState` always writes the hero's own state (`PatchCapture`);
    - loading a save drops the lent state (`Forget`).
  - **For the wardens' fight (step 8)** the same lending is switched between the four bodies.
- **The kits (`PartyKit`):**
  - the hero's level, with attributes shared out per member: Ezra strength, Nyx dexterity, Vaelor intelligence;
  - one weapon (stand-ins: the rondel dagger, the champion's greatsword, the rootheart staff);
  - 3 healing potions on quick slot 1; no bag, no gold.
  - Skills so far: Nyx shadowstep; Vaelor fireball II, geyser, fold. Ezra's three, Nyx's poison cut and smoke, and
    Vaelor's shield come with their missions.
  - Kills and XP made as one of the Three don't stay with the hero (his state is loaded back).
- **The missions (`MissionRun`):**
  - stages with a goal, a time and a start point;
  - each stage starts from a copy of the body as the stage found it, so a restart puts health and potions back as
    they were;
  - a time-out, a death (`GameSession`'s death handling asks `MissionRun.HandleDeath`) or `FailStage` (being seen)
    restarts the stage;
  - the last stage sets the flag, gives the hero back and saves.
  - `ReachPoint`: a lit place-goal.
- **The clock (`StageClock` + `MissionClock`):** top centre, with the member's name and the goal; red under 30 s,
  with ticking. It holds while paused, while a window, dialogue or cutscene is open, and while the body is down.
- **The night (`AssaultNight` + `AssaultNightRunner` + `NightRewind`):**
  - Nyx → Ezra → Vaelor → the hero, resuming at the first mission not done;
  - between missions: dark, "Earlier that evening…" with the clock running back T+18 → T+0, then the name card
    with the goal. The split cutscene slots in between (step 9).
- **The test map:** `Scenes/Tests/AssaultTest.unity` (menu "Ashvale/Chapter 11/Build Assault Test (scene)"), with
  four corners and two short stages each.
- **Driven in play:**
  - Nyx's look, kit and clock;
  - goal → stage 2 at its own start;
  - a death → that stage again, still Nyx;
  - a time-out → that stage again, a full clock;
  - the rewind and Ezra's card;
  - Ezra, Vaelor (his kit on Q W E) and the hero in turn;
  - the hero's own skills back after each;
  - all four done, no errors.
  - The saves were byte-identical after; the slot was still 1.
- **Seen, for later:** Ezra's Chapter IV model reads smaller than Nyx's next to the hero; to compare when the models
  are done.
- **Tests:** `AssaultTests` (the ids, the clock, the night's order and resume, the kits, the save always the hero's).

## 18. Step 2 built (2026-10-30): the chapter's frame
- **Ids (`AssaultStory`):**
  - arrivals: `ch11_river` (the sandbank), `ch11_camp1` (the river bank, night 0), `ch11_camp2` (the end of the
    lowlands, night 1), `ch11_reeds` (the reed camp, night 2), `ch11_at_split`, `ch11_golden_gate`;
  - the reed night's flag is `ch11_reed_night_done`.
- **Scenes:** `GameSession.JungleScene` / `ShoreScene` / `CapitalScene` ("Jungle", "Shore", "Capital"), not built
  yet (steps 4–6).
- **`GameSession.BeginChapter11`:** the flag set, the clock to 23:30 (ashore a little before midnight), the quest log
  cleared except `q_ch11`, travel to the Jungle at `ch11_river`.
- **Chapter X's card:** Continue starts XI once the Jungle scene exists. Until then it shows "To be continued ·
  Chapter XI", as before. Its "saved at the end of Chapter …" line now names X correctly; before, it said V.
- **Chapter XI's card** (`StoryScreen.ShowEnding11`): "THE ASSAULT · Four against the walls", enemies slain, deaths,
  walls behind you (2 of 3), level; Continue → "To be continued · Chapter XII".
- **The title:**
  - a save in XI (one of its scenes, or its flag) reads "Chapter XI · The Assault" and "Chapter XI" in the slot list;
  - Chapter X and IX checks now leave XI saves out;
  - until XI's own backdrop is built (step 11), an XI save shows the canopy at dusk, with its music.
- **Saving:** a save at X's end stays "the chapter is over" until XI starts; XI's end blocks saves the same way.
- **The gallery:** Chapter XI's line is "The assault · four against the walls" (its scenes come with step 9).
- **Tests:** arrivals distinct, and a save counts as XI by its scene or its flag (a save at X's end does not).

## 19. Step 3 built (2026-10-30): the government scenes
- `Cinematics/AssaultGovernmentScenes.cs`:
  - **"My Lady"** (`MyLadyScene`): Stroud reports the camp burned; Graive names the dead (Dora Quell, Tomas and Agna,
    Merrow), the rest alive and scattered, none of the four among them. Stroud wants the army in the jungle. She steps
    out of the dark into a warm light ("Don't be foolish"), then: the jungle swallows an army, four people it lets
    through; there is only one place they can go, here; keep the walls, keep the gates, let them come. "Yes, my lady."
    Sets `ch11_council_seen`.
  - **"The Bell"** (`TheBellScene`): rain on the windows; three strokes of the Keep's bell; a runner says the Iron
    Gate is open. A greatsword broke the Water Gate and the garrison ran south; Mire says the Traveller undid the ward
    from the Mage Tower; Graive notes the Harbour Wall's bell never rang. Stroud would go himself. She: "You'll stay
    where you are", and sends for the three wardens of the Golden Gate. Sets `ch11_alarm_seen`.
  - She wears the silhouette's model until her own is approved (`GovernmentLooks.Ruler` picks `V5_c11_ruler` once it
    exists).
- Both are on the gallery's Chapter XI page. They were played there: the set, the actors and the shots work; the reveal
    and close-up shots were moved off Stroud's head after the first runs.

## 20. Step 4 in progress (2026-10-30): the jungle's runtime (written, compiles)
- `Scripts/Assault/`:
  - `JungleManager`: regions, the opening (My Lady → Out of the River), the first camp made on dry ground (save),
    the dawn start of each march, the ridge, the exits (the next camp at dusk + a save; day 2 → the Shore scene);
  - `JungleRegion` (camp, exit, ridge, route, sandbank, camp spots);
  - `JungleWalker`: the Three walk the route, wait over 26 m, grumble, kill what comes, march talk in bubbles;
    Vaelor's bolts come out of a portal (`PortalCast`);
  - `JungleDay` + `MarchDay`: a 25-minute day via `GameSession.ClockSpeed`; warnings at 85 % and 95 %; the stone at
    dusk ("Vaelor Keeps His Word");
  - `JungleCamp`: the service window's "Camp": talk, sleep to first light (saves), cook, brew the draught, sharpen
    (+10 % until the next camp);
  - `CampTalk` (the river-bank night and the reed night) and `MarchTalk` (15 exchanges); `SpeechBubble`;
  - `HeroFever` + `FeverMeter` (bites, the fever, green swimming edges, slow stamina; cured by `curesFever` items or
    any healing potion);
  - `JungleDens`, `JungleCreature` (crocodile, mosquito, leech + `LeechDrain`, constrictor, jaguar, beetle, crawler);
  - `JungleFind`, `JungleCompass` (arrow, distance, dawn–dusk sun bar with the camp's mark), `AssaultRain`.
- `Cinematics/AssaultMarchScenes.cs`: "Out of the River", "The Ridge", "Vaelor Keeps His Word".
- Audio:
  - new SFX kinds Growl, Buzz, Croak, MonkeyCall and Birdcall; ambience Jungle and JungleNight;
  - music kinds JungleCamp, MissionNyx, MissionEzra, MissionVaelor, MissionHero and Wardens, with synth fallbacks,
    rendered with FluidSynth (`Tools/render_music.py`);
  - the jungle plays no music, only its sounds (the camp at night plays its guitar).
- Engine hooks: `Hero.StaminaRegenMultiplier`, `ItemDefinition.curesFever`, `GameSession.ClockSpeed`.
- Next: `WildwoodBuilder.Jungle.cs` (the scene, the items, the quests, the creatures' definitions), tests, a driven run.

## 21. Step 4 built (2026-10-30): the Jungle scene
- `Editor/WildwoodBuilder.Jungle.cs` (menu "Ashvale/Chapter 11/Build Jungle (scene)") →
  `Scenes/Chapter11 Jungle/Jungle.unity`:
  - two 660 m regions 2 km apart (`JungleMap`), each a ~2.5 km zig-zag route;
  - about 1,300–1,500 trees each, including ~400 jungle giants built from the canopy kit's trunk, crowns and vines;
  - undergrowth models, and ~70k GPU-instanced ground plants per region.
  - Day 1: the river on the west edge (too deep to cross), the sandbank, six swamp pools with reeds and lilypads.
  - Day 2: four ruins of the older kingdom (the Keep's columns, fallen and standing), rubbings, chests, the ridge
    stop.
- **Data:**
  - items: Fever Leaf (cures the fever; brewed into the Fever Draught), crocodile hide, jaguar pelt, beetle shell, two
    rubbings, the Capital's Plans;
  - quests: "Out of the River" (make camp) and "To the Capital" (the shore by the second dusk);
  - creatures: crocodile, mosquito, leech, constrictor, jaguar, beetle, at level 95–100, in Chapter X's numbers a step
    up. They have stand-in looks by kind until the Blender models (Crocodile, GiantMosquito, Leech, Constrictor, Jaguar,
    GiantBeetle in Resources/Creatures).
- **Driven in play:**
  - the opening (My Lady → Out of the River);
  - the sandbank at night; the walk to dry ground; the camp made, with the fire, the quest and the Three seated;
  - the talk window;
  - dawn: the march, the slowed clock, the Three on the route, the compass and sun bar;
  - the exit → camp at dusk in the high forest;
  - day 2: the ridge (the maps book given);
  - dusk short of the camp: Vaelor's stone (a death).
  - The saves were byte-identical after.
- **Fixed after the run:** the ridge's rock moved out of the view; the fog lifts for the ridge shot.
- **Still to come:** the Capital's distance model in the ridge view (with step 6).

## 22. Step 5 built (2026-10-30): the Shore, and the Capital's shape
- **`CapitalLayout`** (runtime): the approved map in metres (910 px = 600 m):
  - the Harbour Wall r 227, the Iron Wall r 146, the Golden Wall r 87;
  - every gate at 180° (south), the Supply Gate at 90°;
  - the bell tower at 162° on the Harbour Wall; the Mage Tower at 49°, r 119;
  - `Polar`, `RingOf`.
- **`Editor/CapitalShape.cs`**: the Capital in Vellmark's approved city style (`VellmarkBuilder.MakeKit`; a gold
  stone for the Golden Wall):
  - ring walls with towers, the gatehouses, the bell tower, two Mage Towers;
  - Ring II's halls (barracks, arsenal, stables, prison, guard hall);
  - Ring I's houses (140 far, 260 full), the gardens' trees, and the Keep (a hall and three towers, the spire 58 m).
  - The jungle's ridge now looks at it across the lake (the island 28 m below, the fog lifted and the far clip
    raised for the shot).
- **`Editor/WildwoodBuilder.Shore.cs`** → `Scenes/Chapter11 Jungle/Shore.unity`:
  - the jungle's edge, the reeds, the cold camp (`JungleCamp` talk 2, cold: no fire, no cooking);
  - three spyglass spots, each with a `FarPatrol` on the Harbour Wall (lantern, guard's model);
  - the outfall culvert, and the Capital 650 m across the Crown Mere.
- **Runtime:**
  - `ShoreManager`: the night in the reeds (Nyx's brew cures the fever; a save), day 3 at first light, dusk →
    "The Rain" → the Capital scene (`ch11_at_split`);
  - `Spyglass`: a 4.5° view with an eyepiece mask; 7 s on a patrol → `ch11_scouted_patrol_N` and a line about its
    round;
  - `SmallTalk` (three lines each); `AssaultWeather` (`AssaultRain` + rain particles + the rain's sound);
  - the camp's "Wait for dusk" on day 3; quest "The Night of the Assault" (`q_ch11_night`).
- **Driven in play:** the reed camp; a spyglass view of the Harbour Wall. The far guards were made larger, so they show
  over the merlons. The saves were unchanged.

## 23. Steps 6–8 built (2026-10-31): the Capital, the four missions, the wardens
- **`Editor/WildwoodBuilder.Capital.cs`** (menu "Ashvale/Chapter 11/Build Capital (scene)") →
  `Scenes/Chapter11 Jungle/Capital.unity`:
  - the island and the full Capital (`CapitalShape`): no towers on Nyx's stretch of the Harbour Wall (128°–175°), a
    flat roof on the Mage Tower, the streets kept clear of houses;
  - the harbour shore and the outfall at 196°;
  - the sewer 30 m down along five points (stand-in brick: boxes in the city stone until the sewer kit);
  - lamps up the gate street and through Ring II, braziers on the wall walk; a moonlit night ambient.
- **The missions:**
  - **Nyx:** shore → Vaelor's fold onto the wall at 132° (a crossing) → the wall top, past two `WatchGuard`s and a
    shore patrol (sight cones shrunk by the rain; being seen restarts the stage; takedowns from behind tip the body off
    the wall) → the bell guard → "The Bell Guard" → the wave.
  - **Ezra:**
    - "In the Reeds" (the tremor, Nyx's wave);
    - the Water Gate's bars (9,000 HP);
    - the holdout, four waves (spears; crossbows; a mixed rush; a sergeant and shields), with the rebels out of the
      reeds (`RebelAlly`, X's people);
    - the violet flash;
    - the gate street's knights, and the Iron Gate's captain (26,000 HP, the boss bar). His death ends the mission.
  - **Vaelor:**
    - five flat roofs with `FoldPoint`s (70 m reach, 14 % of his mana a fold, two `ManaCrystal`s), the fold that
      lifts Nyx;
    - over the Iron Wall to the dusty drain: "The Pull", then the signal;
    - the Mage Tower's roof: three ward stones (4 s each) while battle-mages come in pairs. The ward over the Iron Gate
      goes out.
  - **The hero:**
    - the shaft, the sewer's blind crawlers, the smugglers' keg → the rusted grate lit with Ember (the tremor);
    - the flood (`RisingWater`): two valves, the jam, the water to the chin, "Pulled Out" onto a Ring II street;
    - Ring II's back streets to the winch house;
    - the winch crew, the bar, holding the door 25 s, the ward breaking, the winch.
  - Every mission starts at dusk (18:40): time goes back to the split.
- **The end of the night:**
  - "Through the Iron Gate" (Ezra in the wreck, Nyx drops from the wall, Vaelor folds in, Ezra drops the gate), then
    "The Bell", then "The Wardens";
  - the fight (`WardensFight`, at night 20:30, pouring rain): the Golden Knight, the Lightbinder and the Gatewatch,
    42,000 HP each, with `WardenSkills` (sweep, shield charge; light lances, chains, a flare, stepping between
    posts; a pinning bolt, a volley, smoke and away);
  - switching with 1–4 / Tab (`PartyBody` AI bodies; `GameInput.PartySwitching` keeps 1/2 off the quick slots and
    Tab off the map), the shared bar, the Three going down and up, the hero's fall restarting the fight;
  - the win: 60,000 XP and the Golden Gate (the ruler at the window), the chapter's end save, the card.
  - The Three's own skills: Charge, War Cry, Ground Slam, Poison Cut, Smoke, Portal Shield, made on the existing spell
    kinds as stand-ins (`Data/Skills/Capital`).
- **Music:** each mission plays its own track, the wardens' fight its own; the shore plays the camp guitar at night,
  the jungle's sounds by day.
- **Driven end to end in play:**
  - Nyx (being seen → restart; the bell guard);
  - Ezra (the gate, the four waves, the flash, the captain);
  - Vaelor (folds, the Nyx fold, the pull, the signal, the stones; a death → restart);
  - the hero (the keg and grate, valves, the pull, the winch house);
  - the Iron Gate, the Bell, the Wardens, switching to Ezra and back, the fight's loss → restart, the win, the
    Golden Gate, the Chapter XI card.
  - The saves were unchanged.
- **Fixed after the run:**
  - the outfall's culvert was too big (it filled the view);
  - the clock ran into full night, so each mission now starts back at dusk;
  - waves are cleared when a mission ends;
  - the hero's stage-3 goal was missing;
  - the Mage Tower's spire covered the roof;
  - it was raining in the sewer;
  - the bell guard's shot was too tight;
  - one story for the outfall (under the Harbour Wall, crossed in the old fisherman's boat).

## 24. Steps 9–11 built (2026-10-31): the models, the gear tier, the title, the achievements
- **The user approved every render in one batch (2026-10-31).**
- **People (Blender, `Blender/tools/ch11_people.py`):** 12 people on X's tools (the ruler, four kinds of guard, a
  knight, a battle-mage, the Iron Gate's captain, the three wardens, the runner) → `Art/Chapter5/V_c11_*.fbx` →
  prefabs `V5_c11_*`. `CapitalLooks` and `GovernmentLooks` pick them up by themselves; the shore's far wall patrols
  wear the crossbowman. Preview `Blender/previews/ch11_people.png`.
- **Creatures (`Blender/tools/ch11_animals.py`, `Blender/Ch11_Animals.blend`):** crocodile, giant mosquito, leech,
  constrictor, jaguar, giant beetle, sewer crawler → `Art/Resources/Creatures`. Preview `ch11_animals.png`.
- **Fixed on the way (all chapters):** `CreatureVisual` looked for a part called exactly "Body"; models built
  several to a .blend export "Body.006" and so on, and fell back to a primitive stand-in (or, for bats and centipedes,
  to nothing at all). It now accepts Blender's numbering (`CreatureVisual.IsPart`). That brings in nine models never
  seen in play until now: XI's seven, and X's giant moth and howler ape. A test checks every creature model has a body.
- **The gear tier (§10), `Editor/WildwoodBuilder.CapitalGear.cs` → `Data/Items/Capital`:**
  - Capital Longsword (Str 34, 30 dmg), Garrison War Axe (two hands, Str 38, 42 dmg), Lightbinder's Staff (Int 34,
    +65 % spell power, +80 mana), Gatewatch's Needle (rogue, Dex 34, +9 % crit);
  - the guard's helm, gauntlets and boots, the Golden Cuirass (14 armour, +120 health), the White Robe of the Capital.
  - Held models and icons: `Blender/tools/ch11_weapons.py` (reuses ch9's render/export/icons) →
    `Art/Resources/HeldWeapons`, `Art/Resources/Icons`. Preview `ch11_weapons.png`.
  - Loot (`Data/Loot/Capital`): guards 4 %, sergeants and knights 12 %, the captain 50 %.
  - **The wardens' drops:** the knight the Golden Cuirass, the mage the Lightbinder's Staff, the archer the
    **Gatewatch's Needle instead of a bow** (the game has no bow for the hero: ranged weapons would need a new attack).
- **Props:** `Blender/tools/ch11_props.py`: Vaelor's spyglass on a tripod (`CutsceneProps/CP_Spyglass`), beside each
  of the shore's three spyglass spots. The maps book and the fever leaf are inventory items (icons reused).
- **The title (§12):** an XI save shows the shore at the jungle's edge at dusk (19:24) in the rain, the Capital across
  the water; a still view with a slow sway (`TitleScene.LoadJungleEdge`); no music, the rain over the jungle.
- **Achievements (6, hidden):** "Not a Scratch" (to the Crown Mere without dying), "Like Clockwork" (the Three's
  missions without a restart), "Ahead of the Flood" (every sewer stage with 30 s left), "Never There" (Nyx unseen),
  "The Gate Falls" (the wardens), "The Assault" (the chapter). Bookkeeping flags in `AssaultStory`; judged in
  `MissionRun.Achieved`, `ShoreManager`, `GameSession.Death`. Icons: `achievement_icons.py` (enamel 12, jungle teal)
  → `Blender/previews/achievements/sheet_ch11.png`, `Steam/AchievementIcons`. **The Steamworks entries are the
  user's to add.**
- `Tools/listen_music.html` regenerated (55 tracks, XI's six included).
- Review sheets rebuilt (Chapter XI group, the XI card); models.html current.

**Not done / stand-ins left:** the jungle and sewer kits (the jungle uses the Wildwood kit; the sewer and parts of the
Capital are boxes and city-kit pieces); the Three's six skills are made on existing spell kinds; in the wardens'
fight 1/2 switch people, so the potion quick slots 1/2 can't be used there.
