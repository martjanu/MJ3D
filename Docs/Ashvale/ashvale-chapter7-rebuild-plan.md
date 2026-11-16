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

## 2026-11-12: the warden lifts the bar himself, the stutter at the bridge

- **"The wardens don't move or react after the scene"** (the user): not a freeze. Looked at his running game: 04:00, no
  light on him, so a warden sees 7 m and only ahead, and he stood right behind the post's two. Played the scene three
  ways (skipped, to its end, from his own save copied to the test slot): everyone is given back his wits when it ends.
  Left as it is; posted wardens still never look round (offered, no answer).
- **The bar is lifted by its warden** (the user: "by the warden himself, not by itself"). `PostGate`: for a disguised,
  walking, unhunted hero the gate's warden says so, walks to the bar's end, throws the chain off, heaves it up, holds
  it while he passes, lets it down and goes back to his place. With no warden left standing at it the hero can lift it
  himself (click the bar: a "Bar Handle" collider). Checked in play from the user's save: bar up with the warden at
  it, the hero through (task done), bar down, the warden back at his post.
- **Stutter when walking at the bridge** (the user): `PlayerMovement.ClickReachable` worked out a whole path
  12 times a second while the button was held; on a spot he can't get to (beyond the bar) that searched the whole
  region's NavMesh each time. A straight walkable line now needs no path, and the same question within half a second
  gets the same answer. Shared code (every chapter): the answers are the same, only asked less often. Not measured.
- **Bright nights** (the user, unsure): there are no moon phases in Chapter VII; at 03:00 from his save the night is
  dark (moon 0.18, ambient near black). Not found; to look at again if he sees it, with the hour.

## 2026-11-12 (later): hitches, black nights, an empty pinewood, food made plain

- **Short hitches while walking** (the user): two things were done all at once as he crossed a line. `WildGrowth`
  grew up to six new 24 m chunks in one frame: now one a frame. `ForestStand.MakeReal` switched every trunk, rock and
  bush collider of the new ring on and off in the frame he had moved 4 m: now `Settle` does six a frame, nearest
  first (what is within 6 m of him at once). Not measured; his own play decides.
- **Nights are pitch black unless the moon is full** (the user). The Wildwood's `DayNightLighting` has
  `pitchBlackNights` with its own hours (`blackFrom` 20:30, `blackUntil` 05:30; `OwnBlackness`): no moon, no ambient,
  only carried lights. One night in six (`StarTiers.FullMoonNight`) the moon is full: bright blue, and hunters see
  three quarters of their daylight range (`Stealth.Moonlight`). He is told at moonrise, and once on a black night.
  Shadowstep still only asks for night.
- **"Not one person or creature in the pine forest"** (the user): the parties kept to the flanks; the trail's first
  450 m had nobody within 100 m. Twelve more people and seven more animals along the way he walks (32 people, 15
  animals by day). Regions 3 and 4 were not looked at for the same.
- **Food and water made plain** (the user): a hint the first time he is thirsty and the first time hungry (flags
  `ch7_hint_water`, `ch7_hint_food`); and a small mark over each plant ready to pick (`ForageMark`: its item's icon,
  half a metre across, in the world over the plant, within 26 m, hidden by trees: his second word on it was "not in the
  foreground, a little mark over the mushroom"; shader `Ashvale/World Mark`, material `Resources/Materials/ForageMark`).
- **Nyx's map hints** (the user: "a hunch on the map about who has the rope"): four new notes in her hand: the
  ferryman's hut ("he kept good rope"), the cutters' sawpit ("planks, rope, carts: they sleep sound after dark"), the
  wild bees ("bears walk a long way for honey"), the mere's island ("a grey herb that grows nowhere else").
- **Varek's dog stood like a statue** (the user): `BeastIdle` on every scene animal: it breathes, wags in bursts,
  drops its head to sniff, looks about. Not watched in a scene yet.
- **The fen and the old wood looked at the same way** (the user: "yes, check 3-4"; measured along each region's path,
  "nobody within 70 m"). The fen had 615 m of it, from the fire camp to the bog's far side; the old wood 150 m in the
  trail's middle. Added in the fen, south and north of the bog only: a tracker and hound round the camp, fen folk and
  reed cutters by day, a pair on the firm ground past the bog, deer, two pairs of boar, wolves by night (18 people, 18
  animals by day). In the old wood: a pair on the trail, a tracker and hound, deer, boar, wolves by night (15 people,
  13 animals). Left quiet on purpose: the bog's belt itself (about 370 m of the safe path) and Varek's dell.
  Spawned and counted in play, all on the NavMesh; not walked by hand.

## 2026-11-13: "I loaded my save and can't walk", the title low over the road, Nyx's lesson

- **"I loaded my save and can't walk"** (the user). His save was in the pinewood at night. Unity finds paths for
  everybody in one queue, 100 steps a frame; the night wolves' round in the pinewood crossed Splitrock (an old line),
  and a wolf asking the way over the ravine searched the whole region's NavMesh first. Everyone behind it waited,
  the hero's own click with them: hundreds of frames before he took a step. Reproduced with a copy of his save (19 of
  46 agents waiting, his among them), fixed two ways: the forest does `WildwoodManager.PathIterations` = 5000 steps a
  frame (measured 0.6 ms; restored when the scene goes), and the wolves' round is south of the ravine. Every patrol
  and animal round of all four regions was then walked through the NavMesh leg by leg: one more that could not be
  reached (a deer round in region 1) moved; 221 legs, none bad. With the copy of his save he walks at once.
- **The title, nature only** (the user): the wagons' hooves and creaking are gone (`TitleRoadTraveller`); the forest's
  night ambience and the chapter's music stay.
- **The title, close to the ground** (the user: "from up there the quality is rubbish"; his choice: over the road,
  about 5 m). `WildwoodTitleView`: the camera rides 5 m over the great road's own line, between the trees, looking
  on along it (turned 15 degrees left so the road sits in the part of the screen the menu leaves free), still
  drifting toward the Greyspine. Seen on the title.
- **Nyx shows Shadowstep, and goes alone** (the user; his choices: at night on a searcher; she leaves in shadow steps
  and teaches it if he never learned it). "Across the River": after the torches pass, one searcher comes along their
  own bank alone; Nyx steps out of the dark behind him and drops him, and says what it is for out here (night is all
  it asks; a man alone, from behind). A hero who never had it from her in the Pit learns it there (flag
  `ch6_shadowstep_taught`, not from a gallery replay). "Nyx's Map": he asks her to come; she has no time and he would
  slow her down; she is gone in three steps from tree to tree. Both watched in play.
- **Scenes at night are moonlit** (found on the way): with the black nights "Across the River" was a black screen
  with two torches. While a scene plays the night is lit as by a full moon (`WildwoodManager.Moon`); the hunters'
  sight keeps to the real moon.
- Not done: the hitches were still not measured; the title's mountains hardly show from down there at night.
- **The camps on Nyx's map** (the user, later the same day: "make the camp show on the map"; he was looking for the
  cutters' camp for Splitrock's planks and rope). The two woodcutters' camps of the pinewood are drawn as tents, twice
  a pine's mark (`NyxMap.Camps`, `Tent`); the sawpit note sits under its tent. Seen on the map.
- **"Why is it so light at night, with shadows?"** (the user, Day 95, 03:36): that night's moon is full (the night of
  day 94: one in six). Nothing had told him: the word came only at moonrise, and he had loaded into the night. A game
  loaded into a full-moon night now says so a few seconds in.

## 2026-11-13 (later): sixty people a region, he tires, the gear, long messages, the moon sets

- **Sixty people a region** (the user: "far more NPCs, I really meet nobody; they're meant to find me; the map is big,
  hiding is very easy; some 60"; his choice: about 60 people in each region). `WildwoodBuilder.Crowd` (a new file)
  fills each region up to `PeoplePerRegion` = 60 after its own parties and posts: 20, 16, 27 and 24 more search
  parties, spread at least 46 m apart, each on a round of its own that crosses no river, cleft or ridge and keeps out
  of the bog's belt, the mere and Varek's dell. Villagers and travellers go home at dusk, so nights have fewer. All
  521 legs of every round in the four regions were walked through the NavMesh in play: none bad (one spot in the old
  wood is on a no-go list). Not played for balance: in one test a single sighting among so many went to five stars
  fast; his own play decides.
- **He tires** (the user: "for some reason fatigue doesn't go down"). The forest counted as a town, where tiredness
  only mends: his energy stood at full. In Chapter VII's four regions he now tires as in the Pit (rested to collapsing
  in about one game day; `WildwoodManager.Tiring`), and only sleep gives it back (a hiding place, a hidden camp, a
  hut). Not in Nyx's hamlet; Chapter IX as it was. Seen in play (5 % in a minute and a half).
- **The warden's gear** (the user: "only the first wardens let me through; for all the others the gear does nothing,
  nine times in ten they know me"). Two things. In his save he wore the cap, gloves and boots but a padded tunic in
  place of the tabard: the disguise wants all four, and nothing said so: he is now told when it starts to work, when
  it stops, and once after loading with part of it on (`WildTasks.GearWord`). And a party passing within 3.5 m saw
  through it: now nobody does while no star is up, however near (`WildTasks.SeenThrough`); with a star up, from close
  by, as before. Hounds were never fooled. Seen in play: 2 m in front of a bounty hunter in full gear, no notice.
- **Long messages** (the user: "sometimes a message is so long it doesn't fit the screen"): the messages at the top
  wrap onto as many lines as they need (1000 wide) and a long one stays up longer (`Toasts`, every chapter). Seen.
- **The full moon sets** (the user: "after the full moon it's dark at once, as if someone switched the light off"):
  it went out at 06:00, before the sun was up. `StarTiers.MoonStrength`: it rises from 19:00 to 20:30 and stays until
  the morning's daylight has taken over (gone by 09:30). Not watched through a dawn.
- **The way out reaches the edge** (the user, at the pinewood's north rim: "where do I go now?", then "move my player
  to the fen's entrance"). He stood ten metres past the exit: its box was 4 m deep and 6 m high, and a hero turned
  back at it once (a star up, or chased) who walked on up the rim was behind it for good. He was sent on through the
  game's own region change while he played. The exits of regions 1 to 3 now run from the way out to the region's
  very edge and are 40 m tall (`WildwoodBuilder.Hills`). Seen in play: placed 10 m past region 1's exit, he went on.

## 2026-11-13 (evening): the fen fire in fingers, torchlight and whistles, the baying hound, water

- **The fen fire runs in fingers** (the user: "not a circle spreading every way: it branches here and there, so I
  have to pick my way between the fires"). `FireGrid.Fingers`: a fan of five fingers from where the torch fell, each
  wandering north on the wind and throwing off side branches, about 6 m wide; the ground between them is wet and
  never catches. About a quarter of the band burns (540 of 2280 cells), all of it within two minutes, with lanes
  between. What stands on a finger burns as it is. Seen burning in the scene (its cells read out; one screenshot).
- **Smoke keeps to the flames** (the user: "at most 20 m from the nearest fire"): `FenFire.SmokeReach` = 20 m, wherever
  he stands (it was carried 30 m past the band's edge); the smoke particles drift half as far.
- **Caught in a torch's light** (the user: "at night, if I walk into their light they go for me at once, and signal
  with whistles; everyone who hears, within a range, comes"). By night anyone inside a torch-bearer's 7 m circle is
  seen at once whichever way the man faces (`HunterSenses.InTorchLight`; cover, a wall and a warden's gear still
  hold); he blows a whistle (a new sound, `SfxKind.Whistle`), and every hunter within 55 m comes for the spot. Seen in
  play: placed 5 m behind a warden at 23:00, caught in under five seconds, his partner with him.
- **The hound bays** (the user: "a dog that's on me doesn't attack: it keeps 5 m off and barks, and that tells the
  people where I am; they go to where the dog is; I must kill it quickly or it keeps barking"). Chapter VII's hound
  never bites: it stands off 5 m, barks every second or two, and each bark calls whoever is within 45 m to the hound
  (`HunterSenses.Bay`). Seen in play: it held at 5.7 m, an archer and a warden came. Chapter IX's hounds as they were.
- **Water, and their things** (the user: "it isn't clear where to find water: a brook somewhere to fill up; and
  mainly, step behind people with Shadowstep and take their things; I should be able to get their light"). Four
  springs: two in the pines (one each side of Splitrock), two in the old wood (`WildwoodMap.PineSprings`,
  `OldSprings`), each a small pool to drink and fill skins at, drawn and noted on Nyx's map. What the hunters carry:
  a waterskin on about half of them (it was 12 to 30 %, and none on three kinds), a torch on about half, a lantern
  now and then. Shadowstep behind a man who hasn't seen him already knocks him out, and he can be searched (as
  before). His own save has a torch in the off hand: it lights by night. Not played: the springs were only found on
  the ground and the NavMesh, nobody drank from one; no loot was rolled.
- With 60 people a region the stars went to five within half a minute of the hound's first bark: balance is his to
  judge in play.
- **The fire right across the fen** (the user, of the first fingers: "I just walked round its right side and there was
  no fire: it has to keep spreading and spreading, a great deal of flame"). The band of real trees was 120 m wide in a
  700 m region, and one fan left both its sides open. The fire's own band is now 600 m wide
  (`WildwoodMap.FireHalfWidth`): fifteen fans of fingers side by side, one every 38 m, each kept to its own winding
  strip, with a lane some 10 to 20 m wide between two strips that never burns. Sparks carry along the band: the next
  fan catches every 4 seconds of the fire's time, outward to both sides. The fingers are peat (`Fuel.Peat`: burns 70 s,
  taller flames): about a third of the band burns, some 1900 cells alight a minute in, all out after about 200 s.
  Flames are drawn within 90 m of him. Seen in play: standing in a lane, tall flames on both sides, smoke 0.2, no
  frame-time cost (16 ms). The real trees' band in the middle is as it was.
- **The bog, plainly** (the user: "in the bog the picture shakes, pounding sounds, everything very fast: I can't tell
  what happened"). It hurt him every frame: a blow, a shake and a sound sixty times a second. Now it says what it is
  the moment he steps in (and that only the eel-catcher knows the way), gives him 2.5 s, then takes 6 % of his health
  every 1.5 s with one wet sound (`FenTasks.BogBiteEvery`). Seen: the message at once; 31 % gone after 13 s.
- **An arrow for a task he follows** (the user: "the eel-catcher gives the quest for the herb and says roughly where;
  when I click that quest there should be a pointer to roughly where to look, and when I have it the pointer goes
  back"). This replaces "the tasks have no arrows" of 2026-11-10 for a task he chooses to track: click it in the log
  (J), as in Vellmark, and one gold arrow at the screen's edge points the way, with the distance (`WildWay`, on
  `QuestCompass`'s leading arrow). A thing to look for is pointed at 14 m off, the same way each time; a person or a
  place exactly. The eel-catcher: to her hut; once she has asked (`ch7_herb_asked`, set by "I'll find it."), "Fenwort"
  roughly at the mere's island; with the herb on him, back to her. The others: the Alder's ford, the bridge post,
  planks and rope then Splitrock's bridge, the hives then the big camp, the bog's first rag (none across the bog: the
  rags are the way), the dell. Nyx's four marks get none (a riddle). A task of a region further on points at this
  region's way north. Seen in play with a copy of his save: all three steps of the herb; the arrow on screen.

## 2026-11-14: a hundred and fifty a region, the chase, hiding seen or unseen, real light in scenes

All on the user's word of that morning (his answers to the questions in brackets).

- **150 people a region by day, about 80 by night** ("with 60 I still travel and meet nobody; guards of a gate or a
  bridge may stand, a camp keeps one or two, everyone else walks all over the map; make it 150, at night some 80";
  each of the four regions, not the chapter). `WildwoodBuilder.Crowd`: `PeopleByDay` 150, `PeopleByNight` 80; about 70
  more parties a region, 30 m apart at least, on long rounds (30 to 95 m out, three to five points); a quarter of the
  people alone, three quarters in twos and threes ("75 % in twos and threes, 25 % alone"); enough go home at dusk to
  leave 80. All 1340 legs of every round walked through the NavMesh in play: none bad (four spots on the no-go
  list). Cost with 157 hunters alive: scripts 7.6 ms, path-finding 3 ms, drawing 15.5 ms a frame in the editor. Five
  stars came within 20 s of one knock-out among them: the balance is his to judge.
- **The chase** ("make the ones after me a little slower; they just decide not to follow any more: they must always
  chase; if they sprint they run out of breath and stand"; 10 s sprint, 5 s standing). They no longer turn back 60 m
  from where they started (`EnemyAI.NoLeash`). A man in a chase sprints 10 s at 95 % of his speed, stands winded 5 s,
  jogs 10 s at 75 %, and round again (`HunterSenses.BreathShare`). Seen: shares 0.95, 0, 0.75 on men in a chase.
  Out of sight long enough they still lose him, as before.
- **A hiding place, seen or unseen** ("if they plainly saw me get in they know I'm there; if they had fallen back when
  I got in, they don't"; within 15 m and seeing him). He may crawl in with the hunt after him (it was refused). A
  pursuer who sees him from within 15 m knows: the first to reach the place has him out. Otherwise they go to where
  they last saw him and lose him. Seen: going in unseen. Not seen: being dragged out.
- **His mate notices** ("if two walk together and I take one, the other turns at once; those alone I can take unseen;
  out of a group everyone turns"): a knock-out or a kill by the hero is seen by every man within 9 m
  (`HunterSenses.MatesNotice`). Seen: a warden knocked out, the tracker 2 m off on him at once.
- **Scenes at the real hour, with real light** ("in the scene it's much lighter though there's no fire or light: the
  same hour as the game, and some light source"). The moon no longer lights a scene played at the game's own hour;
  only the opening's own night keeps it (a scene with an hour of its own). In the dark, a scene's people carry
  torches, and the hero his own light (or a faint one). Not watched in play.
- **The fen fire**: the forest's people are let go the moment it catches and the three at the fire run at once
  ("they just stand there with the fire on them"); peat burns 150 s and trees 130 s, and the fire's band goes on north
  to the bog's edge ("it should burn much longer, and can burn a bigger piece"); the party's camp (tent, logs, stumps,
  ring) is burnt black afterwards and stays so ("only burnt"). Not watched in play after these changes.
- **Hiding marks from afar**: shown to 600 m (it was 140), the same size on screen.
- **No drinking from the fen** ("drinking from the bog is nonsense: its mark walked me into the bog"): the fen's pools
  and mere show no water mark. Three springs of clean water on firm ground instead (`WildwoodMap.FenSprings`: two
  south of the bog, one north), on Nyx's map. Boiling at a hidden camp is still there.
- **A light on a quick key, in every chapter** ("a torch or a lantern can go in quick slot 1 or 2: the key takes it
  into my off hand, pressed again it puts it away; the slot only points at it, there is only ever the one torch").
  `HeroInventory.QuickLight`. Seen: key 1 took the torch out and put it away; the slot kept pointing at it.
- **The search zone** (the user: "at no stars everyone walks their own ways; at one star a few more gather round me,
  they only guess that side; with every star more of them guess where I am and come, even from the far end of the
  map: not attacking, just moving toward my spot; at four they know quite exactly, at five everyone knows; and a
  second circle on the map that closes with the stars"; his choices: wide at first, the zone follows by the stars,
  the people drawn from the whole region). A circle the hunt believes he is somewhere inside (never its middle):
  radius 150, 100, 60, 30, 10 m at one to five stars; it moves after him every 60, 40, 20, 10, 5 s, and stays put
  while he lies hidden (`WildwoodManager.Zone`, `StarTiers.ZoneRadius`, `ZoneShare`, `ZoneEvery`). Each walking party
  of the region has a lot from 0 to 1, and while the stars' share (15, 30, 50, 75, 100 %) is above it, the party
  leaves its round, steps out for the circle at a brisk walk and combs it like searchers; when the stars fall it goes
  back to its round (`HunterPatrol.draw`, `CalledToTheZone`). Posted guards stay at their posts. The searchers the
  stars send, and the word that reaches them from three stars, are as before. Nyx's map shows the circle as a dark
  ring beside his own red one. Seen in play: at two stars 63 of 149 walking people called, one from 667 m off; at
  five, all 145 not already fighting; the ring on the map.
- **The day's work played through** (the user: "now test that what we made today works"; the editor muted for it, by
  his new rule). Seen working: the search zone at one star (150 m, 17 of 149 called), two (63 of 149) and five (all);
  dragged out of a hiding place by an archer who saw him go in from 9 m; a knocked-out warden's pockets (waterskin,
  torch, all four pieces of gear), a tracker's (meat, fish, waterskin, torch, lantern); the gear's word on putting
  the fourth piece on; no water mark at a fen pool, one at a fen spring, and its window (drink, fill); the fen fire's
  scene by night, lit by the party's fire and torches; a real tracker 16 m from the camp 86 m off when the scene
  ended; 3461 cells alight 84 s in, right across and north to the bog's edge; the camp's ring, logs, tent and stumps
  burnt black; Varek's scene in the old wood by night, lit by his own torch.
- **Found by it, and mended: no crown ever faded.** The trees' shader (`Ashvale/Wind Lit`) writes depth and never
  blends, so the see-through copy `ForestStand` draws of a crown between the camera and the hero was as solid as the
  tree: in every region. Under the old wood's great trees he could not be seen at all. The copy is drawn with the
  plain lit shader now; a crown is taken as half as wide again as its radius; and a great crown, many boughs over
  one another, is drawn much thinner (6 % against 22 %). Seen: at the old wood's start he stands clear under an
  ancient tree.
- Hiding marks now show to 1000 m (one of twelve was past 600).
- Not settled by the test: three and four stars could not be held long enough to count (a sighting took them to
  five); the leash could not be staged by moving the hero in jumps (he breaks their line of sight), only seen in the
  earlier run, where wardens came on from 140 and 220 m.
- **"It lags when I walk"** (the user, in the afternoon, with 150 people a region). Measured with the editor's
  profiler on a copy of his save, walking the fen with 177 hunters alive (frame by frame, 16 s). The spikes: every
  hunter looking for bodies asked every other hunter (180 x 180 looks a round): 65 to 116 ms in a frame where they all
  thought together; every animal asking each of 180 people what it was, twice a second: 20 to 47 ms and 1.3 MB of
  garbage; 170 forage marks each looking up the camera every frame, their once-a-second checks all in one frame: up
  to 31 ms. Mended: the unfound bodies are worked out once a frame (`HunterSenses.Bodies`, usually none); what a
  hunter is, is asked once (`HunterSenses.Animal`); a hunter far from the hero looks about less often
  (`ThinkEvery`: 0.15 s within 60 m, 0.45 s to 120 m, 1.2 s beyond) and one with nothing on his mind does nothing
  more that frame; the animals and the forage marks no longer all fall in the same frame, and a mark far from him
  looks again every half second or two; footsteps are worked out every third frame. After: hunters 4.8 ms a frame on
  average in a five-star chase with 28 of them after him (20 to 26 ms at worst, from 116), animals 0.5 ms, the forage
  marks off the list; 467 frames in the 16 s that gave 289 before. All in the editor with the profiler on: his own
  play is the judge.
- **"How do I cross that bog? Is there someone by it?"** (the user, at the bog's western end, the eel-catcher's task
  untracked). A Chapter VII task is now followed from the moment he has it (once: stopping it in the log stays
  stopped; flag `ch7_way_told_<quest>`), so the gold arrow points at her hut at once; seen with a copy of his save.
  Her hut is drawn on Nyx's map as a little house with her note beside it (the note stood in the middle of the bog),
  and the task's text says where it is.
- One of the fen's ten hiding places (`r3_5`) stood in the bog itself, where the ground takes him: moved 34 m south
  onto firm ground (found when the user asked where the fen's hiding places are, 2026-11-14). The fen's 327 legs
  walked again: none bad.
- **The water marks, always** (the user, 2026-11-14: "the water marks and the hiding marks must always be visible").
  Every spring carries a standing drop over it, seen from anywhere in its region and through the trees like the
  hiding places' marks (`WaterMark`; it steps aside within 7 m, where the mark he clicks takes over). The clickable
  mark at the water's edge stands at the nearest drinkable water from any distance (`WaterEdge.SeenFrom`; it showed
  only within 5.5 m), the same size on screen. Seen in the fen with a copy of his save: three spring marks shown at
  243 to 466 m, the edge mark at 240 m, all ten hiding marks. They are marks in the world: one outside the camera's
  view is not on the screen.
- **Harder to see by night without a light** (the user, 2026-11-14: "at night or at dusk the NPCs' field of sight
  shrinks, it's harder for them to make me out; much more so if I carry no light"). It shrank to 40 % for everyone.
  In Chapter VII a hero with no light in his hand is now seen at 18 % of the daylight range in the dead of night
  (`Stealth.UnlitNightShare`), easing in through dusk and out through dawn: a hunter with 20 m of sight by day sees
  him at 3.6 m, so a torch-bearer sees him only inside his own torch's 7 m circle. With a light in his hand he is
  seen from 22 m, as before; a full moon lifts it, as before. The sight cones on the ground shrink with it. Rule
  tested; not played.
- **The eel-catcher's house can be entered** (the user, 2026-11-14: "let me go into the house of the one with the
  quest: a save zone; with 0 stars I get in, otherwise a message that it's locked, probably because of the stars;
  some food there and water to fill up from, she has a butt"; then "the hut must be bigger, two people and the
  furniture won't fit" (10 x 8 m inside, his choice) and "no other NPC may enter that house"). New models, approved:
  `FK_EelHouse`, `FK_HutDoor`, `FK_WaterButt` (forest_kit.py, group "eel"). `EelDoor` opens at a click with no star
  up and shuts behind him; with any star it stays barred and says so; from inside it always opens; it won't open
  while one of the hunt stands within 12 m, and no round passes within 18 m. The doorway is too narrow for the
  NavMesh, so a NavMeshLink ("Way In") carries him over the threshold, and exists only while the door is open: shut,
  there is no way in for anyone. Inside: nobody sees, hears or scents him (`EelDoor.HeroInside`), the game saves as
  he comes in at 0 stars (save spot 39), Ysbet stands by her hearth, the water butt fills his skin (a Fountain
  service point), the larder gives 2 salted fish, 2 bread, 2 apples once (`hut_eel`), the spare bed is slept in.
  Roof and walls ghost while he is inside, the furniture stays solid (`OcclusionGroup.Only`); no grass grows through
  the floor (`WildGrowth.BareHouse`). Played: in at 0 stars, saved, door shut, no path in while shut, out at 2 stars,
  refused from outside at 2 stars. Not played by hand: the larder, the butt's window, sleeping in the bed.
- **A click on the house walks him in** (the user, 2026-11-14, right after: "when I click on the house I should go
  in; now I get a message that I can't get there, at 0 stars": the click fell on the floor inside, which had no way
  to it until the door itself was clicked). The way over the threshold is now simply there whenever the door would
  open to him (0 stars from outside, always from inside, nobody of the hunt within 12 m; `EelDoor` looks four times
  a second), so a click on the house, the floor or the door walks him in and a click outside walks him out; the leaf
  swings open as he comes within 2.6 m and shuts behind him. While it is barred to him the whole house answers a
  click with the reason ("House Click" under the door). Played: in by a click on the floor at 0 stars, saved, out at
  2 stars, then barred with the house answering the click.
- **The house by night, and from outside** (the user, 2026-11-14, three notes). (1) "At dusk or by night some light
  must burn inside": `HearthFire` on her hearth, lit 18:00 to 07:00 (flames, a glow that fills the room, the crackle).
  (2) "A lamp or a torch by the entrance door, lit only by night": a new model, approved, `FK_DoorLantern` (an iron
  bracket and a horn lantern), with `DoorLantern` (a small flame and a pool of light on the doorstep, the hearth's
  hours). (3) "I mustn't be able to click the bed through the wall to sleep" and "the inside of the hut is seen only
  once I am in": while he is outside, the whole house is one thing to click (a click on it is a click on the door:
  it walks him in or says why it is barred), the house stays solid whatever it hides (`OcclusionGroup.Solid`, new,
  shared) and Ysbet's name plate is hidden. Played at 22:00: lantern lit, no name over the roof, a click toward the
  bed from outside lands on the house, inside the hearth burns and the bed can be clicked.
- **The quest log: a name, not an id; and the task's line moves on** (the user, 2026-11-14, with a screenshot: "the
  text runs out" (the row read "main quest · npc_ch7_eelcatcher") and "the quest didn't change" after Ysbet had asked
  for the herb). (1) Whole game: `QuestDefinition.giverName` (new, optional) and `GiverShown`; the log never prints a
  raw `npc_` id. `Ashvale > Quests > Fill Giver Names` (Editor/QuestGiverNames.cs) filled 26 quests of Chapters V to IX
  from their NPC assets; run it again after adding a quest whose giver is an id. The `giver` ids themselves are
  untouched (the waypoints use them). (2) Chapter VII: `WildWay.Step` gives a task's line as its step changes
  (eel-catcher: speak to her, find fenwort on the mere's island, bring it to her; the bridge and the barricade
  likewise), shown in the log and said once as a message when it changes. The quests' objectives are as they were
  (saves untouched). Seen with a copy of his save: "Ysbet", the fenwort step, the message.
- **The fenwort can be told from the growth round it** (the user, 2026-11-14: "the flower is only a model, I can't
  take it"). The pickup itself worked (taken in play through the game's own click path); the plant is small and pale
  among the island's grass, the arrow is 14 m off on purpose, and its click sphere was 0.9 m. Every `QuestPickup`
  (fenwort, rope, planks) now has slow gold sparks rising off it until taken, and a 1.3 m click sphere (set at run
  time: no scene rebuild).
- **The searchers' whistle is a real one** (the user, 2026-11-14: "something beeps as if I were being hurt, but
  nothing happens; is that the sound of the stars going up?"; it sounds "when they see me"). The one sound of the
  hunt that was still synthesised: a 2.5 kHz trill when a torch-bearer catches him in his light by night. Now two
  recordings in `Resources/Audio/Sfx/Whistle` (public domain, *Human whistling* by TwoWings, Wikimedia Commons; the
  user's leave to download; credited in Art/CREDITS.md): the whole call, and its long note alone. Not heard by Claude
  (the spectrum shows clean notes sweeping 1.2 to 2.4 kHz); the user is to judge it. Stars going up have no sound of
  their own below two stars; from two up a horn sounds (at most every 30 s). `AudioDirector.Trace` (editor only) tells
  of every effect asked for: how the sound was looked for.
- **Thick bushes are hiding places; in the wild he sleeps two hours** (the user, 2026-11-15: "the places I can sleep
  in need an icon over them; having gone in I can choose to hide or to sleep"; his answers: "sleeping places count as
  hiding places too, only no icon over a bed", the icon "always, from afar", and "in the wild you can sleep only 2 h,
  there should be no other options"). A thick bush (`WildwoodCover.thick`, not a bed) gets a `HidingPlace` when it
  wakes (`Kind.ThickBush`, added at run time, nothing saved in the scene): the hiding places' closed-eye mark over it,
  seen across the region; a click and he crawls in and is hidden like in a hollow tree; it shows on Nyx's map with the
  others. Going into any hiding place now opens the choice at once (not when they saw him go in): "Stay hidden,
  awake" or sleep. In the wild (bush, hollow, cart: `ServiceWindow`, `sleepFixed`) the only sleep offered is 2 h; beds
  (the huts', Ysbet's spare one) and the hidden camps keep all their hours. Chapter VII only (`StarTiers.On`).
  Played: the mark over a bush, crawled in, the window with "2 h" alone, a 6 h try refused, two hours slept, still
  inside afterwards.
- **A mark only over a bush he can hide in** (the user, 2026-11-15, the same evening: "there is a mark but I can't
  hide"). The forest's covers are pooled (`ForestStand`): the object that had been a thick bush became a tuft he
  cannot click, and kept the hiding place and its mark. `WildwoodCover.SyncHiding` now puts the hiding place and the
  mark on and off with what the cover is each time it is reused, and Nyx's map leaves the switched-off ones out.
  Seen with a copy of his save: 18 thick bushes, 18 marks, none on anything else, the tuft by his feet bare, a reused
  cover switched off, and a thick bush taking him in.
- **Nobody stands about on his hiding place; the camp fire is two hours too** (the user, 2026-11-15: "by the fire
  only 2 h as well" and "in a hiding place some of them, when near, look stuck, and now some three mill about by my
  hiding place"). Three causes, seen with a copy of his save (hidden at 3 stars, a hound standing 0.1 m from him):
  (1) the manager laid one scent mark a frame on the hiding place itself, so a hound walked up and stood on him: no
  scent is laid while he is hidden, in the eel-catcher's house or under a cart's canvas. (2) One of the region's own
  who had once been alerted searched the same ground for good: after 45 s with no news he goes back to his round or
  post, a dog to its people's ground (`HunterPatrol.SearchGivesUp`, `GivesUp`, tested). (3) The stars' own searchers
  were called home only from 45 m off and out of view, and never got that far from his last known place: the ones no
  longer wanted now walk 85 m off (`SearchDirector.WalksOffTo`, `HunterPatrol.LeaveFor`) and are gone from there;
  news of him turns them back. After: at 163 s nobody within 10 m, only a party passing on its round within 25 m.
  The hidden camps' fires offer 2 h only (`ServiceWindow.sleepFixed`); the camp fire's window was not opened in play.
- **Ysbet asks for the herb when he comes back** (the user, 2026-11-15, the fenwort in his bag: "why is there no talk
  to hand the item in"). It was there, three choices deep in the first talk over again ("Sent..." > "Your hands." >
  "Here. Fenwort"). A new opening node `back` in `dlg_ch7_eelcatcher` (once she has asked, until she has it): "Back,
  are you. Well?..." with "Here. Fenwort, root and all." (only with the herb), "Not yet. Where does it grow, again?"
  and "I'm still looking." (lines Claude's, the user's to correct). The dialogue asset was made again from
  `WildwoodBuilder.EelCatcher()` alone; no scene rebuild. With a copy of his save: the choice is the first one, the
  herb is taken, `ch7_herb_given` set, The Eel-Catcher turned in, the bog quest active.
- **The arrow goes from rag to rag over the bog** (the user, 2026-11-15: "how do I cross the bog, where is the
  first rag? The arrow led me to a spot and I don't understand what I am to do"). Seen with a copy of his save: night,
  rain, one small rag in his torch's light, the next 14 m off in the dark, and the arrow gone (it stopped at the
  first rag on purpose). With her path known the arrow now reads "The next rag" and points 9 m further along the
  safe path from wherever he stands (`WildWay.NextRag`, `RagStep`, tested), then "Firm ground" past the last one;
  what the rags are is said once at the bog's edge. Without her path it is as it was: to the first rag and no
  further. Walked in play after the arrow alone, the whole 520 m: never more than 2.4 m off the line (it bears him
  to 3.2 m), no health lost in the bog, The Bog finished on the far side.
- **One mark to a thicket, a way out of a bush, the called parties spread out** (the user, 2026-11-15, with a
  screenshot of some twenty marks over one thicket and a dozen searchers shoulder to shoulder: "there must be one
  icon; the others crowd terribly", then "and I can't get out of them at all"). (1) A thick bush's mark gives way to
  one already standing within 22 m (`HidingMark.OneMarkWithin`, `GivesWay`): with a copy of his save, 39 bushes awake,
  7 marks, no two nearer than 23 m; every bush of the thicket still hides him. (2) The right-click that brought him
  out of a bush fell on the bush he stood in and put him straight back: for 4 s after coming out a bush won't take
  him in (`HidingPlace.OutFor`, `MayGoIn`; a click on a bush then walks him to the ground under the cursor), and he is
  put down clear of its leaves. (3) In a small circle (4 and 5 stars, 30 and 10 m) every called party made for the
  same few metres: each now keeps a ring of its own by its lot, 9 to 55 m out, on the side it came from
  (`HunterPatrol.RingFor`). Seen hidden at 5 stars falling to 1: nobody within 12 m, six within 25 m, none standing
  packed; the ring itself at a standing 5 stars was not watched (the stars fell too fast while he hid).
- **The hedge at the square's edge is hedge again; nobody is left behind it** (the user, 2026-11-15: "make one big
  bush, not many small ones: I don't understand how you came to put 40 in one place; I can't get out at all", "I
  could walk about inside the bush but couldn't get out"). Not a thicket he was meant to hide in: the three rows of
  `FK_BushThick` the builder plants every 2.2 m along the square's edge. `StandKind` told kinds apart by name alone,
  so the hedge got the thick bush's kind (cover, sleepable, and since this week a hiding place with a mark): now by
  name, cover and thick, and the scene is rebuilt. In the fen about him: 15 thick bushes awake, none at the edge,
  nothing clickable within 12 m of where the 39 stood. His save had him behind the hedge (local 52.9, 353), on a
  strip of NavMesh with no way back in (a hedge bush's "come out" had set him there):
  `WildwoodManager.Unstrand` (when a region wakes, and when he comes out of a hiding place) sets a hero who is past
  the edge with no way in down on the ground just inside it (`PastTheEdge`, tested). With a copy of his save: set
  down at (52.9, 344), the way to the region's exit whole, the ground about him walkable.
- **The ways on are on Nyx's map** (the user, 2026-11-15: "mark on the map where the crossings to the next region
  are"; he had asked where to go to leave the fen). A red arrow pointing north at each region's exit
  (`WildwoodMap.Shape.exit`), drawn into the sheet (`NyxMap.WayOn`), with her note "the way on, north" ("to my
  people" in the old wood). Seen on the map in play: four arrows.
- **The dell at the old wood's end is his refuge** (the user, 2026-11-15: "make the place where the end is, where the
  arrow points when I follow the quest in the fourth part, like one big hiding place: if I get there with 0 stars I
  can work the puzzle in peace and nobody sees what I do; there are so many of them, and the moment I come out they
  hunt me again"; then "there must be a water source too, and food: mushrooms, apples", "set bushes round it that
  you can't crawl into but that shut off the horizon, so it makes sense they don't see me", "I must be able to walk
  straight through them"). `DellRefuge` (static; `InDell`, `Safe`, tested): from 10 m south of the dell's mouth to the
  door, with no star up and outside Varek's fight, nobody of the hunt sees, hears or scents him, no word goes round,
  the hunt's circle stays put; a star (a bell rung) ends it. Said once as he comes in. In the mouth: a spring
  (`WildwoodMap.DellSpring`, the third of the old wood's), three mushroom spots and two berry bushes
  (`r4_dell_m0..2`, `r4_dell_b0..1`), and Nyx's people's cache (`sup_r4_dell`: 5 apples, 2 bread, a waterskin
  refill). A hedge of thick bushes across the mouth from ridge to ridge, three rows, a gap at the path: scenery only,
  walked straight through anywhere (path whole, 27 m for 27 m). Scene rebuilt. Played in a fresh game set in the old
  wood: a searcher held 6 m in front of him for 7.5 s in the dell at 0 stars never saw him (awareness 0, stars 0).
  Not played: the bells, Varek and the plates from inside the refuge.
- **The arrow leads to each of Nyx's marks** (the user, 2026-11-15: "make the arrow lead to every mark"; he had asked
  what to do next in the dell, and the four marks, without which the plates won't turn, stand in the old wood's four
  corners with only her note to find them by). `q_ch7_marks` now begins the moment he is in the old wood (it began
  only when he touched a plate or a mark), stands before the bells in `WildWay`'s order, and its arrow reads "Nyx's
  mark: the wolf / moon / raven / eye" for the nearest one not found (`WildWay.NearestMark`, tested); with all four
  it goes back to "The dell". With a copy of his save: raven (217 m off), then eye, and after the fourth the dell.
- **2026-11-16, a batch of nine notes from the user** (he asked for questions where unclear; answers: no sight cone
  for hounds; people "only 60-80-150-100"; Varek "a short scene, no fight"; "about 8" springs in the old wood).
  - Hounds: no sight cone on the ground (`SightCone`: they find him by nose and ear); a bark is seen as well as heard
    (`CreatureVisual.Bark`, two jerks of the head and chest, called where the bay and the bark sound).
  - The bog: the arrow no longer goes from rag to rag ("it flickers in my eyes when it keeps changing place"). The
    safe way is a dotted line on the ground from rag to rag (`BogTrail`, 261 pale dashes, unlit, laid on the ground;
    made at run time once Ysbet has told him), and it is dotted in red on Nyx's map from then on (`NyxMap.MarkBogPath`).
    The arrow leads to the bog's edge ("The dotted trail") and no further.
  - People by day, per region: 60, 80, 150, 100; by night 32, 43, 80, 53 (`WildwoodBuilder.PeopleByDay/Night`, now per
    region). The build's log: 60/32, 80/43, 150/79, 100/52.
  - The old wood has eight springs (`WildwoodMap.OldSprings`).
  - The old wood's arrows: Nyx's marks one by one, then Varek's cords one by one ("Varek's bell cord (n of 3 cut)"),
    and only with both done the last one: "The four plates at the hill", then "The way in, to Nyx's people"
    (`q_ch7_village` is now in `WildWay`'s order, last).
  - Varek: his scene as before, then no fight in Chapter VII: he and his dog stand, he says he will not have it here,
    the smoke, gone; the flag, the XP and the closing line as after the fight (`VarekFight.Withdraw`). Chapter IX's
    roads keep the fight. The line is Claude's, for the user to correct.
  - The old wood's main task in the log is a to-do list: marks (n of 4), cords (n of 3), Varek, the plates, the door
    (`WildWay.ToDo`, drawn by `QuestWindow` under the objective).
  - A star more on him has a sound of its own: two low drum strokes (`SfxKind.StarUp`, synthesised). The "tin tin tin"
    he heard as the stars rose was Varek's bells; the stars had no sound below two, and a horn from two up.
  - Played with a copy of his save: the list, 8 spring marks, 52 people by night, no cone on six hounds; the arrow
    raven > ... > cord 0 > cord 1 > the plates; Varek's scene, no fight, fled, the refuge still on, no star; the
    dotted trail seen on the ground by day in the rain. Not played: the bark seen, the star's sound heard, the path
    on the map looked at, the plates turned.
- **The hunt is saved with the game; the arrow stands on the very post** (the user, 2026-11-16: "if I save and come
  back into the game the NPCs' places must be saved, not made anew: with a great many of them round me I can save and
  load and that is that"; "the arrows must show the exact spot where the bells are taken, and once taken show the
  next place at once"). (1) `SaveData.wildHunt` (new, optional: `WildHuntData`, `WildHunterData`): the region, its
  marker count, each of the region's own (his marker and number, place, facing, leg of his round, health, down or
  not) and the stars' searchers (kind, place, health). `SearchDirector.CaptureHunt` fills it on every save;
  `GameSession.LoadGame` hands it over (`PendingHunt`) and `RegionBegan` uses it once: each man stands where he stood
  and goes on with his leg, the downed stay away, the searchers are out again. Another region, an older save (region
  0) or a scene rebuilt with other markers: the hunt begins as it always did. Wild animals, the guards at the exit and
  who was chasing whom are not saved. With a copy of his save, at 4 stars: 64 places saved (59 of the region's own, 5
  searchers); the first frame after the load 64 people out, every one on his saved place (worst 0.00 m). (2) The
  bells' arrow stands on the post nearest him of the nearest cord not cut (`BellLine.PostNear`, `BellLine.All`): 0.00 m
  from it; and `WildWay.Now()` (called when a cord is cut, a mark found, a thing picked up) has it look again at once:
  two frames after a cut it stood on the next cord's post. (3) Asked to check: the old wood's eight springs all carry
  their water mark (eight marks counted in play the same morning).
- **A plate that stands right says so; the torches nearest him burn** (the user, 2026-11-16: "when I turn a plate,
  give a message when each one is right"; "the NPCs use light sources when it is pitch black"). (1) `HiddenDoor.Turn`:
  when a plate comes to its own sign, "The raven stands at the top of the third post, and something inside the post
  clicks home. That one is right. (1 of 4)" and a soft click (`RightCount`, tested). With a copy of his save: one
  turn of each plate gave the raven's line alone, as it should. (2) Every searcher has carried a torch all along, but
  only six were real lights and they were the first six that asked, near or far, so men stood beside him in the dark
  unlit. `HunterTorch`: the 16 nearest within 70 m, chosen four times a second (`Lit`, tested). At 01:00 with 18
  torch-bearers set round him: 16 lit, all six within 30 m among them, the two unlit the farthest (61 m and more).
  Noticed, not changed: the day's people do not go home when night falls while he is in the region (99 people out
  at 01:00 in a game loaded by day; the night's number holds only when the region begins at night).
- **Dusk and dawn change the watch; Maren's chests explain themselves** (the user, 2026-11-16: yes to "the day's
  people go home at dusk while he is in the region"; and "when I talk to the leader and it shows what I can take,
  there must be a hover window that explains what the skills are, their stats and the rest"). (1) `SearchDirector`:
  the region's markers are kept, each party comes out through `SpawnParty`, and `Shifts` (once a second, Chapter VII)
  sends a party home when its hour is over (they walk off and are gone once 45 m away and out of his sight) and
  brings out the ones whose hour has come, four parties a second, where he cannot see them arrive (`OutNow`,
  tested). In a fresh game on the road: 61 people at 08:00; at 22:00, 85 s on, 43 (36 of the region's own and 7 the
  stars had sent: he stood at five stars); at 09:00, 50 s on, 76 (64 and 12). (2) `HoverTip` (new, UI: a tooltip for
  anything that is not an item slot) on every choice in `HamletGearWindow`: a spellbook shows its spell's own card
  (`SkillTooltip.Describe`: mana, damage or healing, range, cooldown, cast time, for the hero as he stands), a weapon
  its item card, a kit its four pieces with armour, bonuses and what they ask, and the kit's armour in all. With a
  copy of his save (he stands in the hamlet, the chests not yet opened): eleven tips, their texts read back, one seen.
