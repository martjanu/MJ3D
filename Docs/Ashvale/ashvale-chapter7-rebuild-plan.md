# Ashvale – Chapter VII rebuild plan (backlog 68–73; the user's go-ahead 2026-11-10)

The user played Chapter VII and found it too small and too easy to run through. This plan rebuilds the four forest
regions. The story, the cutscenes' content, the hamlet (region 5), Varek's fight and the door puzzle stay.

## The user's decisions (2026-11-10)
- **Regions about 700 × 700 m**, on **real hilly terrain** (Unity Terrain), not a flat plane.
- **No void at the edges:** the forest goes on to the horizon (hills, then the Greyspine), and a visible barrier stands
  at the region's edge (thick undergrowth, rock walls, steep slopes, the river).
- **Every region is a chain of mandatory tasks.** A task appears when the hero reaches its obstacle (a thought, then
  the journal). No arrows, no map marks.
- **The stars must matter:** more and stronger enemies with more stars; from 3–4 stars they come for where he really
  is; more archers; fast runners on foot instead of mounted wardens; they search longer and wider; high stars fall
  more slowly.
- **Hiding places** carry an always-visible mark, also on Nyx's map.
- **Food and water:** drink from rivers and streams and fill the waterskin; pick berries and mushrooms; hunt and cook;
  more stores in huts, camps and carts.
- **The disguise** at the bridge post is worn and visible: the warden's tabard, and a cap, boots and gloves.
- **A deer** (new Blender model): flees people, crosses the ford at dawn, hunted for meat.

## Architecture
- **`Wildwood/WildwoodMap`** (runtime, shared by the builder, Nyx's map and the cutscenes): the half size (350 m), the
  spacing between regions, each region's height function, paths, river, landmarks.
- **Terrain per region**, about 1100 m square: the 700 m playable square plus a margin of forest and hills that only
  the camera sees. Far hills and the Greyspine stand beyond it as low meshes.
- **`Wildwood/ForestStand`**: trees, bushes and rocks kept as data and drawn instanced. Near the hero it keeps real
  trunk colliders and real `WildwoodCover` bushes from a pool; a crown between the camera and the hero is drawn faded.
  The NavMesh is baked with temporary trunk colliders. Reason: 6,000 trees a region as GameObjects would make the scene
  file about 100 MB.
- **Ground growth** is grown at run time from a seed, a chunk at a time, on the terrain's height.
- **The wind shader** measures height from each object's own foot, so trees on a hill sway as they do on the flat.
- **Old saves:** a save made in the old layout puts the hero at his region's start (`ch7_layout` number). No ids are
  renamed; new hiding places, stashes, quests and flags get new ids.
- **Chapter IX (the Westlands)** reuses Chapter VII's systems on flat regions and keeps working unchanged: every new
  runtime piece falls back to the flat ground when there is no terrain.

## Build order
Each step ends with the EditMode tests, a play check and a dev-status note. Blender models are batched for one
approval round near the end.

1. **The ground (71, 72).** `WildwoodMap`, terrain and textures for regions 1–4, edges and horizon, `ForestStand`,
   run-time growth, the wind fix, the NavMesh, start and exit, the old-save rule.
2. **Moving the old content in.** Patrols, animals, campfires, hiding places, huts, the road and carts, the fen pools
   and the fen fire, the hidden door and Varek's clearing; Nyx's map; the cutscenes' places.
3. **The stars (70).** Tiers by stars: numbers, strength, kinds (archers, runners), knowing where he is, longer and
   wider searches, slower fall at high stars. The exit rule.
4. **Hiding marks (69).** The mark over each hiding place and on Nyx's map; used ones greyed.
5. **Food and water (68).** Drinking and filling at rivers and streams, berries and mushrooms, the deer and the cooking,
   more stores.
6. **The tasks (73).**
   - 1: the river (ford or raft), the bridge post (the disguise).
   - 2: the rope bridge, the barricade (honey and the bear).
   - 3: the eel-catcher (the herb from the snake island), the safe path (stakes in the fog; the bog).
   - 4: Varek's snares, the four marks.
7. **Blender batch** (one approval round): the deer, the warden's cap, boots, gloves and tabard, the raft, the rope
   bridge, the barricade, the beehives, the eel-catcher and her hut, the stakes, the snares, the carved marks, rock
   walls and thicket for the edges.
8. **Finish.** Sounds for everything that would sound, the review sheets, a full run of the chapter, balance numbers,
   backlog and dev status, a commit summary.

## Progress
- 2026-11-10: plan written; step 1 started.
- 2026-11-10, step 1 and most of step 2 written (not play-tested yet):
  - New runtime: `WildwoodMap` (shapes, heights, places), `WildwoodGround`, `ForestStand` + `StandData`, `WildGrowth`;
    `WildwoodRegion.terrain`, `WildwoodWater.hole`, `WildwoodStory.LayoutKey` (old saves start their region again).
  - New editor: `ForestFloorBaker`, `WildwoodBuilder.Hills.cs` (terrain, waters, edges, stand, growth),
    `WildwoodBuilder.Places.cs` (old content moved in), `WildwoodBuilder.Tasks.cs` (stub; a plank walk over Splitrock).
  - `WildwoodBuilder.Build` builds regions 1–4 with `HillRegion` and the hamlet as before (at `WildwoodMap.Origin(5)`).
  - The wind shader measures height from the object's own foot.
  - The scene builds in about 40 s: scene 4.4 MB, each terrain asset 13 MB, each stand 1–2 MB, NavMesh 2.6–7 MB.
  - **Gotchas:**
    - The NavMesh pathfinder gives a *partial* path for very long ways (over about 450 m through the dense forest
      mesh). Shorter legs are complete. Region checks must test legs, not start-to-exit.
    - `ForestStand` and `WildGrowth` cull against `Camera.main`: a second camera tagged MainCamera shows nothing.
    - The stand only draws in play mode (it is drawn from `Update`).
  - **Still to do in step 2:** Nyx's map (`NyxMap` uses half = 120 and old paths), the cutscenes' places (`R(x, z)` now
    snaps to the ground, but the old coordinates are wrong), `SightCone` on slopes, a play test of every region.
- 2026-11-10, later: **steps 1–4 are built and checked in play** (test slot 4; the user's saves byte-identical).
  - Step 2 done: Nyx's map draws the new regions from `WildwoodMap` (waters, clefts, roads, the mere), with her new
    notes as hints; the opening's river scene moved to the south stream; `SightCone` lies on the slopes.
  - Step 3 done (`StarTiers`, tested): searchers 0/2/4/6/9/12, strength x1 to x1.6 (damage for every hunter, health
    for the ones sent), archers from 2 stars, runners (`HunterKind.Runner`, `ww_runner`) and more hounds from 3, word
    of where he is every 20/10/5 s from 3 stars, losing track after 7 to 30 s, search radius 28 to 56 m, the fall
    x0.7/0.45/0.25 from 3 stars and none on the move at 5. Checked: at 5 stars 12 searchers came, 1.6x, with runners.
  - Step 4 done: `HidingMark` (a closed-eye badge over each hiding place, drawn over the trees by `Shaders/Marker`,
    grey and struck through once used) and the same marks on Nyx's map.
  - **How to start a test without the prologue:** on Title set slot 4, `GameSession.CreateRig()`, set the flag
    `ch7_opening_seen`, `BeginChapter7()`. (`BeginNewGame` now starts the Prologue, which hides the hero.)
  - **Open:** the runner uses the tracker's look until his own model (`V5_ww_runner`) is made in the Blender batch;
    the exit still only refuses while a hunter chases within 45 m (ask the user about "no exit above 1 star").
  - **Next:** step 5 (food and water), step 6 (the tasks), step 7 (Blender), step 8 (finish).
- 2026-11-10, evening: **steps 5 and 6 are built and checked in play** (test slot 4; the user's saves byte-identical).
  - Step 5 (food and water):
    - `WaterEdge`: a drop mark at the nearest water within 5.5 m; click it to drink and fill the waterskins (the
      fountain window, titled "The Water's Edge"). The fen's pools are foul (drinking sickens); a hidden camp in the
      fen has "Boil fen water".
    - `ForageSpot` (22–27 a region): berries, blueberries, mushrooms and pale caps (they poison); they grow back after
      30 game hours (`ch7_forage_<id>`). New items `item_forest_mushrooms`, `item_pale_caps`.
    - Boars, bears and wolves carry raw meat (`Data/Loot/Wildwood`); it cooks at a hidden camp as before.
    - Six supply chests at the posts and camps (`sup_r…`); three huts a region (two in the fen); the first hut and
      the fen's hut hold a refillable waterskin.
    - `HunterKind.Deer` exists, but no deer are placed until the model is made.
  - Step 6 (the tasks; `WildTasks`, `Scripts/Wildwood/Tasks/`, `WildwoodBuilder.Tasks.cs`), 8 quests `q_ch7_…`:
    - 1: `RoadTasks`, `RaftLanding` (rope from the hut, two hours, then the raft crosses both ways), the warden's
      four pieces (given when a Road Warden is knocked out or killed unseen; `WildTasks.DisguisedNow`: hunters and
      carters only know him within 3.5 m, and slowly), `PostGate` (the bar at the bridge's north end lifts for him
      in disguise, walking, not hunted).
    - 2: `RopeBridge` (planks and rope from the southern camp, an hour), `Beehive`, `Barricade` (the honeycomb is
      laid from the bag; the bear runs to it; within 30 m of the gate the men flee and the gate stays open).
    - 3: `FenTasks` (the bog slows and then takes 5 % health a second; the hunt won't enter it), Ysbet the
      eel-catcher (`npc_ch7_eelcatcher`, dialogue `dlg_ch7_eelcatcher`), the fenwort on the mere's island, the stakes
      shown once she has it.
    - 4: `BellLine` x3 (cut at a post; walking through one rings: +1.5 stars and an alert), `CarvedMark` x4; the
      door's plates refuse until the bells are down and the four marks found.
    - Checked in play: the whole chain of regions 1 and 2, the bog and the eel-catcher's turn, the bells and marks.
  - **Kit stand-ins waiting for Blender models (step 7):** the raft, the gate's bar, the rope bridge's boards, the
    barricade and its gate, the hives, the plank stack, the coils of rope (no model), the fenwort plant, the stakes
    with rags (hard to see at night: the rag should catch the light), the bell lines' cord and bells, the carved
    marks (plain boulders now), Ysbet's look (`V5_ww_eelcatcher`), the runner's look (`V5_ww_runner`), the warden's
    four worn pieces (`Resources/Worn/item_warden_*`), the deer, and icons for the new items.
  - **Also open:** the opening and region cutscenes need a look on the new ground; sounds for the new actions
    (raft, mending, gate, bells are synth stand-ins from existing kinds); Nyx's map marks look like plain dots.

## 2026-11-10 (evening): the Blender batch: approved, exported, in the scene

The user approved all four sheets. Previews in `Blender/previews/`:

- `forestkit_tasks.png` (new group "tasks" in `Blender/tools/forest_kit.py`): FK_Raft, FK_GatePosts, FK_GateBar,
  FK_RopeBridge, FK_RopeBridgeBroken, FK_Barricade, FK_BarricadeGate, FK_Beehive, FK_PlankStack, FK_RopeCoil,
  FK_Fenwort, FK_RagStake, FK_BellPost, FK_BellCord, FK_MarkStone_Wolf / _Moon / _Raven / _Eye. New SPEC colours:
  rag_red, band_yellow, rope_tar, honey, comb, fenwort, fenwort_dark, fenwort_flower. Render / export one group:
  `blender -b --factory-startup --python forest_kit.py -- build render group=tasks` (then `-- build export group=tasks`).
- `ch7_animals.png`: the Deer (`ch7_animals.py`; export only it with `-- build export only=Deer`).
- `ch7_people_runner_eelcatcher.png`: ww_runner (the bounty runner) and ww_eelcatcher (Ysbet), in `ch7_people.py`.
- `worn_warden_set.png`: the warden's cap, tabard, gloves and boots on the hero (`worn_gear.py`, `worn_gear_items.json`).

Done after the approval: everything exported (`Art/ForestKit/FK_*`, `Resources/Creatures/Deer.fbx`, `Art/Chapter5/V_ww_runner`
and `V_ww_eelcatcher` with prefabs `V5_ww_runner` / `V5_ww_eelcatcher`, `Resources/Worn/item_warden_*.fbx`), ForestKitSetup
run, every "(kit stand-in)" in `WildwoodBuilder.Tasks.cs` replaced, the scene rebuilt and looked at in the editor (the
bar on the Cleft's bridge, the rope bridge, the barricade in its gap, the bell lines, a mark stone). Notes:

- Felled timber in the tasks group uses its own colours `log`, `log_dark`, `log_grey`: the `bark` materials sway in the
  wind (Ashvale/Wind Lit), and a palisade must not.
- Axes: Blender +X is Unity -X, so the bar and the gate leaf are modelled along -X.
- The deer: `ww_deer` (HunterKind.Deer, loot `ww_deer`), four herds (two in region 1, one each in 2 and 4). It has no
  aggro range: `WildAnimal` makes such game bolt when the hero is within `ShyWithin` (9 m); struck, it fights back weakly.
- Checked in play the same evening (test slot 4, saves byte-identical after): the four warden pieces show on the hero and
  make the disguise; the deer bolt some 30 m when he comes within 9 m; the bar lifts about its pin for the disguised
  hero; the raft floats level on the Alder; the runner and Ysbet look right in the game's light. The rope coil at the
  river hut was inside the wall: it now hangs outside on the front wall beside the door. Not walked by hand: the rope
  bridge's mending, the barricade's gate swinging, the bell cords going down, Ysbet in her own place.
- Still to do after this: cutscene checks on the new ground, review sheets, a full hand run and balance.

## 2026-11-10 (night): icons, Varek's snares, sounds

- **Icons** (approved): `Blender/tools/ch7_icons.py` draws ten in the Pit icons' item style (rope coil, plank bundle,
  honeycomb, fenwort, the warden's cap / tabard / gloves / boots, forest mushrooms, pale caps), sheet
  `Blender/previews/ch7_icons.png`; `-- install` copies them to `Art/Resources/Icons`. Imported as sprites; the items
  take them on the next build (they looked for `Icons/<id>.png` already).
- **Snares** (model approved; the user: they stay a hazard, the task is still the three bell lines):
  `Scripts/Wildwood/Tasks/Snare.cs`, six places in `WildwoodMap.Snares` (the dell, before and between the bell lines),
  models `FK_Snare` / `FK_SnareSprung`. A step within 0.75 m springs it: rooted 2.6 s, 6 % of his health, +1 star, the
  hunt within 40 m alerted. Clicked in time it is cut loose. Spent for good either way (`ch7_snare_<id>`). One hint the
  first time he comes within 5 m of any. Checked in play: cut one, stepped in another (health down, one star, the
  sapling upright).
- **Sounds** (the game's own synth kinds, no new clips): the bell lines ring with `Bell` (high) instead of coins; the
  hives hum (`Buzz`, low, within 14 m) and roar when robbed; the post's bar: `ChainRattle` then `Creak`; mending the
  bridge: `Repair`, then `Plank`; the barricade: the bear's `Growl`, the gate's `Creak` and `Thud`; a mark: `Scratch`;
  boiling and filling at a camp: `Pour`; a snare: `WoodSnap`, `Swing`, the hero's hurt.

## 2026-11-10 (late night): the cutscenes on the new ground

All twelve of Chapter VII's gallery scenes played and looked at (the Council, Wanted, Across the River, Nyx's Map, the
three region scenes, the Fen Fire, Varek Thorne, the Door in the Hill, the Letter, Over the Greyspine). Found and fixed:

- **Actors on slopes.** A scene's actors are placed by flat offsets from a known spot and walk in straight lines, so on
  the hills they could stand in the air or in the ground. `WildScene.OnForestGround` (false by default: `WildScene` is
  also the base of Chapters IX to XII's scenes) is true for Wanted, Across the River, Nyx's Map, the region scenes, the
  Fen Fire, Varek Thorne and the Door: their actors (people, beasts, the hero) are put on the terrain and held on it
  every frame while the scene plays. Measured in play: every actor 0.00 m off the ground.
- **Bells rung by being moved (a real bug, not only the gallery's).** `BellLine` took any move across its cord as a
  crossing, so the hero being put north of the dell (a loaded game, a scene, the gallery) rang all three: 4.5 stars out
  of nowhere, and from four stars the hunt posts its watch at the region's way out, so two hunters stood at the door in
  its own scene. Now only a step counts (`BellLine.IsStep`, at most 3 m between two frames), and never in a cutscene
  or the gallery. A test covers it.
- **The gallery** starts each Wildwood scene with no stars (`OnWildwood`).

Seen and left as they are (the user's call if they matter): the wanted poster stands in a tree's shade in its close
shot; the region scenes' opening sweep passes close through tree crowns; in the Fenmire's scene Varek says the tracks
go "into the water" on dry ground a few metres from any pool; the stream looks pale and bright at night.
The review sheets were rebuilt the same night (Ashvale > Build Review Sheets, whole game: 328 characters, 171 enemies,
1363 models, 24 UI shots; `Docs/Ashvale/Sheets/index.html`). New in them from this rebuild: the tasks' kit pieces and the
snares (models), the Deer and the bounty runner (enemies), Ysbet and the hero in the warden's four pieces (characters).
The tool reported four subjects with no visible model, none of them Chapter VII's: Shadow of the Great Sandworm, Killer,
Prisoner, PRW_Marks. Still to do: a full run of the chapter by hand, balance.

## 2026-11-10 (the user's play): the river walked across, hiding places

- **The Alder could be walked across along its bed anywhere** (the user). The "No Walking" `NavMeshModifierVolume`s
  along the barrier channels were on the Default layer, and a `NavMeshSurface` skips every modifier volume whose layer
  is not in its own layer mask (ground and wall here), so none of them counted; the Cleft and Splitrock only held
  because their walls are too steep. They are on the ground layer now (`WildwoodBuilder.Hills.cs`), the scene rebuilt.
  Checked every 2 m along all three: the Alder is open only at the deer's ford (x 254 to 272), the Cleft and Splitrock
  nowhere; the Cleft's bridge is a complete path once its bar is up.
- **Hiding places are no longer a forced sleep** (the user: "I can hide there, or sleep there too"; he chose hiding in
  real time, and picking the hours to sleep). `HidingPlace`: a click and he crawls in and stays, unseen and unheard
  (`HunterSenses`), no prey for animals, no scent, no word of him going round; the search falls three times as fast as
  in a bush (three stars to under two in about 20 s). A right-click brings him out; a click on the place opens the
  hidden-sleep window with its 2 / 4 / 6 / 8 h and until dawn or dusk. It works any number of times now (it used to
  work once, skip an hour behind a black screen and take three stars off). `HidingPlace.Used` is always false; the old
  `ch7_hid_*` flags mean nothing.
- Asked and left alone: starting the chapter with full stats (the user: skip it). Dying is the game-wide rule in
  `GameSession.Death.cs` (`WakeAfterDeath`): 75 % health, full mana and stamina, food, rest and water at half, poison
  halved (the user's rule of 2026-11-07). Asked whether health, mana and stamina should drop to 50 % too: the user, 2026-11-10: leave it as it is.
- **An owl by day** (the user). The code only ever hooted at night; the hooting was in the day bed itself: four low
  synth notes (about 476 Hz) twice in every 81 s loop of `Ambience/Forest`. Notched out of the file (the original is in
  git). `ForestSounds` now keeps the animals to their hours: owls only in the true dark (20:30 to 04:30), the day's
  birds by day with a dawn chorus, frogs from dusk to dawn at the nearest water (anywhere in the fen), gnats in the fen
  at dusk. A test holds the hours apart.
- **The river sounded like a leaking pipe** (the user): `Sfx/WaterFlow` was a 1.9 s loop. It is a 24 s seamless loop
  now (filtered noise with the old recording mixed in low, same loudness). Not listened to by Claude: made and checked
  by its spectrum only; the user's ear decides.
- **Leaving a region with stars** (the question that was open; the user, 2026-11-10): the way out stays open whatever
  the stars (it still refuses only while a hunter chases within 45 m), but **all the stars cross with him**
  (`StarTiers.RegionKeep` = 1; half of them came along before). Chapter IX keeps its half.
- **Spells can be changed anywhere in Chapter VII** (the user, 2026-11-10): `SkillAssignPanel.InTown` counts the
  Wildwood (not Chapter IX's Westlands, which run on the same manager). Before this they could not be changed in the
  chapter at all: it has no town.

## 2026-11-10 (late): six more notes from the user's play

- **The bridges walked** in play after the river fix: the Cleft's bridge end to end with its bar up, the rope bridge
  over Splitrock once mended. Both complete paths, the hero on the boards all the way.
- **Food he couldn't find.** Region 1 had 19 forage spots on 700 x 700 m. Now 48 (34 berry bushes, 14 mushrooms);
  region 2: 50, region 3: 33, region 4: 42. Other food: the animals' meat (cooked at a hidden camp), the huts'
  stashes, and now the hunters.
- **The hunters carry things** (`WildwoodBuilder.Food.cs`, `HunterLoot`; tables `Data/Loot/Wildwood/Loot_ww_*`): a
  purse and rations by kind (bread, apples, salted fish, cooked meat, a waterskin, a potion now and then), and one of
  the four Wildwood skill books at 3 to 5 % a kill. Only the dead give it up; a man knocked out keeps his. Hounds: none.
- **Hooves and a creak from nowhere**: both were the road's carts, played wherever they were. Now only within 30 m of
  the hero, louder the nearer (`RoadCart.HeardWithin`).
- **People's footsteps**: hunters and travellers within 13 m are heard walking (`ForestSounds.Steps`), louder the
  nearer; not the animals.
- **The title's camera** drifts on over the forest toward the Greyspine at 1.5 m/s for 900 m, easing to a stop
  (`WildwoodTitleView.Drift`); it stood still before (backlog 67).

## 2026-11-10 (night): the bridge post's scene, searching a man out cold, shots on the hills, the way out

- **"The Bridge Post"** (the user): the first time he comes within 42 m of the Cleft's post with nobody after him, a
  scene: over his shoulder to the post, the post itself, along the bridge to the bar and the warden behind it, then his
  decision ("So I need a warden's gear..."). When it ends the task is his (`q_ch7_post`, its text now says how: take a
  warden down unseen, search him for the four pieces, wear them, walk up to the bar). `BridgePostScene` in
  `WildwoodCutscenes.cs`, triggered by `RoadTasks`, flag `ch7_post_seen`; in the Cutscene Gallery ("The Bridge Post").
  With the hunt on him there is no scene: the thought and the task come when he is right up against the post. A save
  that already has the task does not get the scene.
- **A man knocked out can be searched** (the user: "you can take all his things, but he isn't dead"). `HunterSenses`:
  out cold, he carries a loot window ("... (out cold)"): his purse and rations, and a road warden's cap, tabard, gloves
  and boots (they were handed over automatically before). What is left on him is still his when he wakes, and all there
  is on his body if he is killed later (no second roll). A click on him searches him; it is a blow only once nothing is
  left on him (`PlayerCombat`). A warden killed outright has the gear on his body.
- **Nobody could hit him on the bridge** (the user). Two causes. The Cleft bridge had unseen Wall boxes along its rails
  from the boards up: no line of sight to a man on it, so no archer loosed. Removed (the deck's edge is the NavMesh's
  edge). And projectiles flew dead level from the shooter's height, so on slopes they passed over or under: while a
  hill region is up they now keep their height over the ground they cross (`Projectile.HugGround`, set by
  `WildwoodManager`; off everywhere else). Checked in play: an archer on the road hits the hero on the boards.
- **The way out is shut while he has any star** (the user changed his mind the same night: first "you may go on, the
  stars go with you", then "after all, you can't go on with stars"). `RegionExit.StarsRefuse`, Chapter VII only.
  `StarTiers.RegionKeep` = 1 stays but no longer matters.
- **Round the bar** (found while checking, same night): with the rail walls gone a man could step off the deck onto
  the Cleft's bank and walk round the bar. A strip of "not walkable" runs along each side of the bridge now
  (`NavMeshModifierVolume`, no collider). Checked in play: bar down, no path over; bar up, a complete path.
- **Shadowstep past the bar** (the user): in the Wildwood the step only goes where his feet could have taken him
  (`PitSpells.StepBlocked`: a complete walkable path to the man, and no long way round); "There's no way through to
  him." The Pit, where Nyx taught it, is as it was.
- **Men leaning on the fence** (the user): a hunter without a bow whose way to him is cut (the bar, the barricade, a
  gap) gives the chase up for nine seconds, falls back a few paces and shouts the others on, then looks for a way
  again (`HunterSenses.CantGetAtHim`). Archers stay and shoot. Not watched in play yet.
- **No mending while hunted** (the user): in Chapter VII his health doesn't come back while he has any star
  (`Hero.NoHealthRegen`, set by `WildwoodManager`).
