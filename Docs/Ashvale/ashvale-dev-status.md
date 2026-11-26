# Ashvale (MJ3D) – development status & handoff

Read this first when continuing development in a new chat. Last updated: 2026-10-18 evening (batches 1–7 + Chapter II built — see the last section).

## The game
- "Ashvale" (working title): 3D real-time action-RPG dungeon crawler, 45° rotatable camera, town + dungeon loop, medieval anime-adventurer tone. PC hobby project.
- Chapter 1 MVP: village Ashvale + dungeon Mossfang Hollow (floors 1–4 generated, floor 5 = handmade Giant Spider Queen arena). **The full loop exists: title → town → guild registration → quests → floors 1–4 → boss → turn-in.**
- Source of truth for rules/numbers: Claude Doc "Ashvale – Chapter 1 Game Design Document" — https://claude.ai/artifact/P1hvvqRWkNcPfmGjqmcDnA (docs tools; write ops need full block ids like `mydwsyrcwsk.13124`).
- Menu design mockups (user chose **A · Gilded Dusk**): https://claude.ai/artifact/2FWjqsRkpKZdabBQwNu6C5
- Saved skills to load: ashvale-unity-engineering, ashvale-rpg-systems, ashvale-dungeon-generation, blender-unity-modeling, ashvale-vfx (spell/explosion effects), ashvale-game-feel (shake, hit-stop, tiers).

## Working with the user
- User writes Lithuanian or English; reply in English. The game is in English.
- Free assets only (Kenney, Quaternius, Poly Haven, free Asset Store packs, Mixamo, Google Fonts OFL). Never paid.
- **Standing instruction (2026-10-17): "continue your work and don't stop until you finish; don't ask me for confirmation."** → work through the queue on your own, pick recommended options, send short progress updates (SendUserMessage) after each step, play-test each step.
- User wants professional-looking UI: use the Gilded Dusk style (`UI/MenuStyle`) for every new screen.
- **Git: the user commits with GitHub Desktop.** After each finished phase, tell the user the phase is ready and suggest a commit summary; do NOT run `git push` from inside Unity (a synchronous Process.Start + credential prompt froze the editor once and Unity had to be killed). Repo: https://github.com/martjanu/MJ3D (branch main; repo root is one level above the Unity project).
- Blender is closed by default; **ask the user to open Blender before any modelling step** (visual pass).

## Setup / workflow
- Unity 6.3 LTS (6000.3.4f1), URP 17.3, new Input System only, AI Navigation 2.0.9, uGUI (legacy Text).
- Project on user's PC: `C:\Users\Administrator\Documents\GitHub\MJ3D\MJ3D`.
- Code in `Assets/_Game/` (Scripts, Data, Materials, Prefabs, Scenes, Tests, Editor, Art). Assemblies: `Ashvale.Runtime`, `Ashvale.Editor` (refs Runtime, AI.Navigation, InputSystem, UnityEngine.UI), `Ashvale.Tests.EditMode`.
- Unity tools: `mcp__remote-devices__unityMCP__*`. If another Unity project is open on the PC the bridge can silently switch to it: call `set_active_instance` ("MJ3D@<hash>") and start snippets with `if (Application.productName != "Ashvale") return "WRONG INSTANCE";` (was "MJ3D" before 2026-10-26). execute_code = CodeDom C# 6 (`action:"execute"`): write `UnityEngine.Object`; no `?.`/`??` on Unity objects, no `using X = ...` aliases; a lambda parameter name must not be reused as a local anywhere in the snippet; `System.Func` max 16 args (pass object[] instead); `safety_checks:false` for File/Directory.Delete and Process; a MonoBehaviour method named `Start(args)` triggers a Unity warning (use Accept etc.); a call that times out may still have run — re-check state before retrying; never add a Rigidbody to the hero in tests (it falls through the floor and dies).
- `create_script` can't overwrite: create in `Assets/_Game/Incoming/`, File.Copy over, delete folder + .meta. Edits: ReadAllText/Replace/WriteAllText. Then refresh_unity + `EditorUtility.scriptCompilationFailed`, EditMode tests (`run_tests` + `get_test_job`), play-test via execute_code (`Application.runInBackground = true`; `GameSession.Current`/`CreateRig()`, set `WorldSeed` via reflection for a known layout, `BeginNewGame`, `Flags.Set("guild_registered", true)`, `Travel("Dungeon","dungeon_top")`, `DungeonManager.Current.Travel(±1)`, `EnemyFactory.Spawn(prefab, def, pos, yaw, enemiesRoot, staging)` with the private fields read by reflection, `Damageable.Kill()`, `Damageable.Configure(hp,...)` to make the hero immortal, `GameSession.PlaceHero`, `Clock.AdvanceHours`, interact with IInteractable.Interact(hero)); screenshots via manage_camera (output_folder Temp/Screenshots; omit camera to include overlay UI) — viewing them needs folder access (none connected currently).
- Downloading free assets: System.Net.WebClient on the user's PC (github raw works).
- Save files (4 slots since 2026-10-27): `%USERPROFILE%/AppData/LocalLow/MJStudio/Ashvale/ashvale_save.json` = slot 1, `ashvale_save_2.json`…`_4.json` (each + .bak); cutscenes seen in `seen_cutscenes.json` (global); the old `DefaultCompany/MJ3D` folder is copied from once (`SaveSystem.CopyLegacySave`) and kept as an archive. Delete test saves after play-testing; reset `startFloor` to 1 in Dungeon.unity after boss tests.
- Prefab edits: PrefabUtility.LoadPrefabContents → change → SaveAsPrefabAsset → UnloadPrefabContents. SO assets via SerializedObject or direct field set + SetDirty + SaveAssets.
- Layers: Ground 8, Wall 9, Player 10, Enemy 11, Interactable 12, Corpse 13, Projectile 14, Trigger 15. Build order: Title (0), Town, Dungeon, Sandbox. Version 0.5.
- Editor menus (re-run to regenerate; they overwrite): Ashvale/Build Title Scene, Build Town Graybox, Build Residents, Build Quests.

## Done (all verified in Play mode; 83 EditMode tests pass)
1–4. Foundation, combat, progression & items, dungeon generation (floors 1–4).
5a–5d. Town + travel, clock/day-night/hunger/fatigue, save/load + death reset, walk-in buildings + inn + campfire, shops + blacksmith + skill books + spellbook (K) + teleport scroll.
**Title screen** (Gilded Dusk): `UI/MenuStyle`, `MenuItemView`/`MenuGroup`, `SettingsPanel`, `Core/GameSettings`, `UI/TitleMenu`, `World/TitleScene` (dusk village background), `Editor/TitleSceneBuilder`; PauseMenu restyled (+Settings, Quit to Title); GameSession.HeroName/CreateRig/BeginNewGame/QuitToTitle. Fonts Cinzel + Cormorant Garamond in `Art/Resources/Fonts` (OFL, see Art/CREDITS.md).
**5e Villagers**: `Dialogue/` (DialogueGraph SO: entry nodes tried in order + conditions/effects; DialogueRunner plain C#; StoryFlags; HeroDialogue bridge), `Npc/` (NpcDefinition with schedule, NpcSpot, NpcBrain: clock routines, walks, talks; NpcSpawner from GameDatabase.residents; graybox capsules + plates), `UI/DialogueWindow` (bottom panel, 1/2/3 keys). 11 residents + dialogues as assets (`Data/Npcs`, `Data/Dialogues`, built by `Editor/ResidentsBuilder`). Town builder adds NpcSpots and the spawner. Guild registration: Lira, 20 g, flag `guild_registered`; cave Doorway.requiresRegistration. ServicePoint.needsKeeper: shop counters closed when the keeper isn't at an indoor spot; inn always open. Flags saved + reverted by death reset. Billboard hides indoor plates unless the hero is in that building.
**Quests**: `Quests/` (QuestDefinition SO: Kill/Collect/ReachFloor/Talk/KillBoss/Flag objectives, rewards gold/xp/item/rankPoints; QuestLog plain C# with Rank F..S thresholds {0,100,300,700,1500,3000,6000}; HeroQuests bridge). GameSession.Quests + QuestStateOf/StartQuest/CompleteQuest used by dialogue. `UI/QuestWindow` (J). 4 main (Brannoc chain: q_main_first_descent → q_main_bones → q_main_deeper → q_main_queen) + 6 side quests built by `Editor/QuestsBuilder` (run after Build Residents). Saved.
**Boss floor**: poison DoT, CaveSpider/Spiderling/SpiderQueen + loot, `Dungeon/BossFloor` (fixed layout), DungeonManager floor 5 (SpawnBoss, arena trigger, Sealed Gate, WebPatch, `IsBossFloor`), `AI/BossPhaseLogic` (pure), `AI/SpiderQueen`, `UI/BossBar`. Item: item_spider_silk.
**Dungeon features (floors 1–4)**: `Dungeon/FloorFeatures` (pure data, runs inside CaveGenerator after PlaceContent, stream `key+"/features"`): one progress **locked door** per floor on a choke of the critical chamber path (`ChokeCandidates` walks the real BFS grid path between two chambers, narrowest cells first; a door must cut the departure off in a blocked BFS) with its **key** in the region still reachable (prefers dead ends; `KeyId = "key:<floor>:<id>"`); a **secret room** on a dead-end chamber (false wall + lever 2–5 cells outside; content inside becomes the secret's guards/loot, chest id 100+n; never seals a key); 2–4 **traps** in tunnels (Spikes; Gas from floor 3, poison); 3–6 **resource nodes** (Ore/Herb/Crystal) against walls. `FloorFeatures.ValidateKeys` is part of CaveGenerator validation. Rates with the real config (240 floors): ~46 % have a door, ~20 % a secret, 4.5 traps, 4.5 nodes per floor, 2.5 ms/floor. `Dungeon/FeatureProps`: LockedDoor (NavMeshObstacle; opens with bag item category Quest + `ItemInstance.Tag == keyId`, consumes it), KeyPickup (gives `DungeonConfig.keyItem` with Tag; name shows "(floor N)"), Trap (hits hero and enemies in r 1.1, rearm, "spotted" hint), ResourceNode, SecretWall + Lever. DungeonManager.SpawnFeatures(diff) before the safe-zone campfire. FloorDiff/SaveData FloorData: openedDoors, takenKeys, gatheredNodes, revealedSecrets (round-trip verified). Items: item_dungeon_key (Quest, stack 1), item_iron_ore, item_cave_herb, item_glow_crystal (blacksmith/alchemist buy Material). DungeonConfig "Features" header (trapsMin/Max, nodesMin/Max, spikeDamage 18, gasPoisonPerSecond 3, gasSeconds 6, trapRearm 6, nightDamageMultiplier 1.25, nightRegrowthMultiplier 2 – night multipliers NOT applied yet, item refs). Tests: `Tests/EditMode/FeatureTests.cs` (120 seeds × 4 floors). Cross-floor optional keys not implemented.
**Enemy roster additions**: `EnemyDefinition.role` (EnemyRole None/Scavenger/Captain/Golem) + auraRadius/auraDamageBonus/auraSpeedBonus, fleeSpeedMultiplier/fleeSeconds. EnemyAI: new `Flee` state; Scavenger steals one random non-Quest stack on a melee hit (`TrySteal` → `Stolen`, message), runs away (`FleePoint` via NavMesh.SamplePosition) and keeps fleeing when approached/hit; on death the corpse gets the item back (`Corpse.AddItem`). Captain: `Rally()` every think tick gives allies within auraRadius `IsRallied` (+damage, +speed) with a one-time "rallies its warband" message. Golem: stats only (420 HP, armor 14, dmg 30, knockback 3, slow, Holy ×1.6, scale 1.9). `EnemyAI.GlobalDamageMultiplier` (static) is set by `DungeonManager.UpdateNight()` = `nightDamageMultiplier` while `GameSession.Clock.IsNight` (HUD message when night falls), reset in OnDestroy; regrowth on floor entry × `nightRegrowthMultiplier` at night. Assets: `Data/Enemies/GoblinScavenger` (floors 1–3), `SkeletonCaptain`, `BoneGolem` + `Data/Loot/Loot_GoblinScavenger/_SkeletonCaptain/_BoneGolem`; packs "Goblin raiders" f1–3 w1.8, "Skeleton warband" f3–4 w1.2 (captain + 2–3 warriors + 0–1 archer), "Bone golem (rare)" f3–4 w0.35. Tests: `EnemyRosterTests`. Play-tested: steal → flee → corpse returns item; rally speed ×1.2; night hits ×1.25.

**Light & map**: `ItemDefinition` light fields (lightRange/lightIntensity/lightColor, burnSeconds uses durability as fuel, placeable), `revealsMap`, `bagSlots`. `Player/HeroLight` (on Hero in GameRoot prefab): point light "Carried Light" fed by `HeroInventory.CarriedLight` (off-hand item with IsLight), torch flicker + `BurnLight` only inside the dungeon ("burns out" → removed), faint glow without a light underground, **L** = `TakeCarriedLight` + `DungeonManager.PlaceLight` (placeable lantern). `Dungeon/PlacedLight` (IInteractable: pick up again; stored in `FloorDiff.lanterns` (item id + world pos) and saved). Map: `DungeonManager.UpdateMap` marks cells within `exploreRadius` (6) into `FloorDiff.explored` every 0.25 s while `HeroHasMap` (any bag item with revealsMap); `UI/MapWindow` (Tab, on UI in GameRoot): Gilded Dusk window 1120×500, five parchment panels (RawImage textures width×height, point filter; explored open = parchment, walls bordering explored = ink, markers: hero gold/red, stairs up blue, stairs down green, campfire orange, locked doors gold), % charted; without the map item it says the trader sells one; outside the dungeon Tab shows a toast. Layouts regenerated per master seed (`DungeonManager.Config` public, `BossFloorNumber` public). Bags: `Inventory.Grow` (MaxCapacity 60), `HeroInventory.UseBag`, capacity saved (`InventoryData.capacity`). `DungeonManager.ApplyLighting` sets ambient `config.ambientLight` (0.07) + directional `sunIntensity` (0.04) on each floor build. Items: item_torch (off-hand, 480 s, 5 g; 2 in the starting kit, one equipped), item_lantern (60 g, placeable), item_hollow_map (40 g), item_small_bag (+8 slots, 45 g, also 35 % golem drop) — all in GameDatabase and the trader's stock. GameInput.PlaceLightPressed (L). Tests: `LightMapTests`.

**Chapter end & polish**: `UI/StoryScreen` (on UI in GameRoot; pauses the game, MenuGroup buttons): intro card after a new game arrives in town (`GameSession.LastArrivalId == ArriveNewGame`, sets flag `intro_done`) and the ending card after the chapter quest is turned in (`QuestDefinition.endsChapter` on q_main_queen — also set by QuestsBuilder; `HeroQuests.TurnIn` sets flag `chapter1_done` + publishes `ChapterEndedEvent`) with statistics (days, time played via new `GameStatistics.PlaySeconds` ticked in GameSession.Update, kills, deepest floor, deaths, gold, quests, rank) and "Keep playing / Quit to title". `Doorway.openFlag/openMessage`: the south gate shows "to be continued in Chapter II" once `chapter1_done` (set in Town.unity and in TownGrayboxBuilder). **Gilded Dusk everywhere**: `UIFactory.Window/Button/Text` and the `UIBar` now use the ink panel, gold hairline frame, Cinzel titles/buttons, Cormorant body text (font size ×1.1), so every GameWindow (inventory, character, loot, shop, service, spellbook) and the HUD bars match the menus. **Key rebinding**: `Core/KeyBindings` (GameAction enum: Inventory A, Character C, Spellbook K, Quests J, Map Tab, PlaceLight L, RotateLeft Z, RotateRight X, Skill1–4 QWER; PlayerPrefs `ashvale.key.<action>`; `Set` swaps the old owner; `ListenThisFrame`), GameInput reads through it; `UI/KeyRebindButton` chips in `SettingsPanel` (two columns, "Reset keys to defaults", Esc cancels; `KeyRebindButton.Listening` suppresses gameplay keys and Esc while rebinding). Verified in play mode (Map → M). HUD key hints are still hardcoded text.

**Visual & audio pass (part 1)**: `Camera/OcclusionFader` (on Main Camera in GameRoot): SphereCast camera→hero on the Wall layer, hit renderers swap to cached transparent URP copies (alpha 0.22, fade 8/s) and restore; dungeon wall chunks now 8×8 cells (`FloorMeshBuilder.Chunk`). **Audio, all synthesized** (no third-party clips): `Audio/SynthClips` (SfxKind/MusicKind/AmbienceKind; 22 kHz clips generated and cached; `Tone`/`NoiseBurst` helpers; generative chord pads for Title/TownDay/TownNight/Cave/Boss; ambience Village/Night/Cave), `Audio/AudioDirector` (self-spawning DontDestroyOnLoad singleton, two crossfading music sources + ambience + 10-voice SFX pool, prewarms clips one per frame, picks music by scene/night/boss (BossEvent wake/dead), volumes from GameSettings; SFX hooks: DamageEvent (hit/crit/magic/hurt), EnemyKilled, PlayerDied, ItemPickedUp, LevelUp, QuestUpdated complete, FloorEntered, OpenLoot, ChapterEnded; plus calls in FeatureProps (door/lever/trap/gather/key), HeroTrading & Corpse gold (Coin), MenuItemView/MenuGroup (UiConfirm/UiTick), GameWindow open/close, HeroInventory.Consume (Eat)). **Kenney kits (CC0)** in `Art/Kenney/{MiniDungeon,FantasyTown,Nature}` (FBX + colormap; downloaded via WebClient from kenney.nl, zips in Temp/Downloads): `Editor/CharacterVisualsBuilder` ("Ashvale/Build Character Visuals": loops idle/walk/sprint clips, builds `Art/Animators/MiniCharacter.controller` (Speed, Attack, Die, Revive, Interact), prefabs `Prefabs/Resources/Visuals/HeroVisual|VillagerVisual|OrcVisual` at CharacterScale 2.3 (~1.7 m) with weapon-sword on arm-right, wires HeroVisual into GameRoot (graybox Body/FacingMarker renderers disabled, old Torch Light removed, `Player/CharacterAnimator` added)). `Player/CharacterAnimator` drives Speed from the NavMeshAgent, Attack from `PlayerCombat.Swung` / `EnemyAI.WindUpStarted`, Die/Revive from Hero events. `CharacterVisual.Tint` (MaterialPropertyBlock _BaseColor; Damageable keeps pre-tinted colours). `EnemyDefinition.visualPrefab/visualTint`: Goblin → OrcVisual, Skeleton Warrior/Archer → VillagerVisual (pale tints), Captain → OrcVisual (grey-blue); EnemyFactory hides the graybox body and adds CharacterAnimator (no death squash when animated). NpcSpawner uses VillagerVisual tinted by `NpcDefinition.bodyColor` (Interact anim when talked to). `Editor/TownDresser` ("Ashvale/Dress Town", idempotent; run again after "Build Town Graybox"): graybox trees → Nature kit trees (6.5 m, capsule trunk collider on Wall layer), lamps → Fantasy Town lantern, scatter bushes/rocks/mushrooms around trees. `Editor/NatureKitRetint` ("Ashvale/Retint Nature Kit"): the kit's turquoise palette remapped to warm greens/browns via `Art/Kenney/Nature/Materials` + ModelImporter remaps. `Editor/PropVisualsBuilder` ("Ashvale/Build Prop Visuals") → `Prefabs/Resources/Props/*` (Chest, Stairs, Key, Gate, Trap, Barrel, Pot, Column, Banner, Table, Coin, Potion, Rocks, Stones, Campfire, Ore, Herb, Lantern, Cart, Stall, Fence), used by `Dungeon/KitProps.Spawn` in DungeonManager (chest, stairs up, campfire logs, key, spike trap, ore/herb nodes, `SpawnDecorations` seeded clutter per chamber) with graybox fallbacks. HeroLight only lights in the dungeon or at night. Goblin steal chance 50 % per hit. Art/CREDITS.md updated.

**Visual pass (part 2)**: `TownDresser` now also dresses buildings — kit wall tiles (2 m storeys; stone `wall*` or wood `wall-wood*` variants with random windows, `wall-door` + `overhang` on outside-only buildings' door face; tiles are registered into `BuildingInterior.walls/wallNormals` so the cutaway hides them), a `chimney` on every roof, square props (two stalls, a cart, field fences). `AI/CreatureVisual` builds low-poly creatures from primitives (`CreatureKind` Rat/Spider/Ghost/Golem/Queen via `EnemyDefinition.creature`; EnemyFactory hides the graybox body); legs/tail/bob animation, lunge on wind-up, collapse on death; ghost uses `Materials/Resources/Materials/Ghost.mat` (transparent, emissive). Assets set: GiantRat Rat, CaveSpider/Spiderling Spider, Ghost Ghost, BoneGolem Golem, SpiderQueen Queen (scaled by the enemy root ×2.6). Kit stairs at 0.85 scale, offset 0.6 m behind the arrival cell. Blender was not needed in the end.

**Balance pass**: tuned assets — SpiderQueen 650 HP / 15 dmg / cd 1.8; BoneGolem 300 HP / 22 dmg / armor 12 / scale 1.0; SkeletonCaptain 120 HP / 12 dmg / cd 1.8 / aura +20 %; SkeletonWarrior 8 dmg / cd 1.8; CaveSpider 5 dmg; Ghost 7 dmg; HeroConfig healthPerLevel 12, xpCurve exponent 1.4, 3 starting potions. `Tests/EditMode/BalanceTests` is a paper time-to-kill model over the real assets (rat pack & skeleton patrol at L1, warband at L5 with potions, queen at L8 in 40–120 s and winnable but dangerous, XP curve reaching L7–9 before the queen) — re-run after any stat change. **Blender creatures (organic, v2)**: the user asked for non-blocky, more realistic models. `Temp/creature_lib.py` (Blender-side helper, re-`exec`'d in every MCP call) builds each creature from **metaball bodies** (`meta_body`, ellipsoid elements, `use_negative` for cavities — a negative radius does nothing) and **Skin-modifier limbs** (`skin_chain`: vertex chain with per-vertex radii + Subsurf, applied), plus `sphere`/`cone` details joined into `Body` with their own materials, `roughen` (Displace + Clouds) for the golem's rock, a lathe profile + tattered hem for the ghost's robe, `decimate` to budget (~3–5k tris body, 0.3–1k per leg), `snapshot` (EEVEE render to `Temp/Screenshots`) and `export`. Axis convention verified with a test export: **Blender −Y = Unity +Z (forward), Blender +X = Unity −X, Blender Z = Unity Y** — heads at −Y, `Leg_L*` at Blender −X. Flat hierarchy (tiny `Pivot` root cube + `Body` + `Leg_L0..`, `Leg_R0..`, `Tail`), origins at the joints, `bake_space_transform=True`, `-Z` forward / `Y` up. Ghost arms and golem arms are named `Leg_L0/R0` / `Leg_L1/R1` so the walk cycle swings them. `CreatureVisual.BuildFromModel` tints **only material slots named Fur/Chitin/Stone/Ecto/Hide/Pivot** (`Renderer.SetPropertyBlock(block, slot)`), Eye/Fang/Mark/Pink/Spike/Shadow keep authored colours; Ghost swaps just the Ecto slots to `Materials/Ghost`. Hide tint = lerp(tint, sqrt(tint), 0.5).

## Known placeholders / open items
- Balance is untuned (a level-1 hero dies to the queen in seconds; XP per floor, prices, boss numbers need a real play-through). Goblin Scavenger steal rate = every melee hit while it has nothing yet (may be too mean — tune with a chance if needed).
- HUD key hints don't follow rebinding. Music/SFX are synthesized placeholders (serviceable, not final). UI not visually reviewed after the restyle (screenshots can't be viewed without folder access) — ask the user how it looks.
- Built 2026-10-28: cross-floor vault keys and pressure-plate secrets (see that day's section); the magic item box is the existing Arcane Satchel (the user: keep it as it is); torch-order puzzles and the Chapter 0 optional chores are not wanted (the user). Map window (Tab, Chapter I) reviewed and approved by the user (2026-10-28).
- Still simple: building roofs are still prisms (now shingle-textured + kit chimney), interiors (box furniture), town ground/walls/floors and cave walls/ground now have baked procedural textures; the square's well is the approved homestead Blender well since 2026-10-27 (`TownDresser.DressWell`). Creature models are smooth metaball/skin builds — good silhouettes, but untextured flat colours; no normal maps or fur.
- `Assets/Screenshots` has old test screenshots (could be git-ignored).

## Queue (do in this order, no confirmations needed)
1. **Real play-through by the user** – collect feedback on feel, difficulty and UI; fix what they report. (A scripted play-through on 2026-10-17 passed: new game → register → floors 1–5 all enemies have visuals, fight + hit VFX + corpse, boss music/bar on floor 5, queen kill → quest state → turn-in in town → ChapterDone + ending screen populated → save → quit → load restores level/xp/flags/position. Note: the queen's 400 XP is ~1.6× the whole dungeon's XP — fine as a chapter-end reward, but revisit if Chapter II continues the level curve.) Fixed: duplicate EventSystem warning on title → load / quit-to-title (GameSession.CreateRig disables+destroys the title's EventSystem before instantiating the rig; QuitToTitle disables the rig's before loading Title).
2. Polish backlog: creature textures/normal maps, the graybox well on the square, threading the synth prewarm (each track takes ~0.7–1.3 s on the main thread during the title screen). Done: **music variety** — `SynthClips.Pad` takes an optional melody string (`"midi:beats,..."`, 0 = rest, beat = ¼ chord, looped, lead + detune + echo); TownDay and Cave got melodies, new `MusicKind.TownDay2` (alternate day tune, picked on even days via `Clock.Day`) and `MusicKind.CaveDeep` (chromatic, saw pad, floors ≥3 via `FloorEnteredEvent.floor` tracked in AudioDirector.currentFloor). Done: **procedural textures** — `Editor/CaveTextureBaker.cs` ("Ashvale/Bake Cave Textures": periodic value/FBM + cellular noise → `Art/Textures/Cave/Cave_{Wall,Ground}_{Albedo,Normal}.png`, wired into `Materials/Cave_Wall|Cave_Ground` with `_NORMALMAP`; floor cells have 0..1 UVs so one texture = one 2 m cell) and `Editor/RoofTextureBaker.cs` ("Ashvale/Bake Roof Textures": grey shingle albedo + normal applied to every `Materials/Town/Roof *.mat`, tiling 6×3, `_BaseColor` ×1.35 keeps the per-building colour). Re-run the menu items after changing the generators; the PNGs are committed. **Town**: `Editor/TownTextureBaker.cs` ("Ashvale/Bake Town Textures") bakes Grass/Dirt/Cobble/Flagstone/StoneWall/Plaster/Timber/FloorPlanks (neutral grey albedo + normal, the material's `_BaseColor` keeps the colour — lifted ×1.6 once on first bake) and adds `Scripts/World/WorldTiling.cs` (ExecuteAlways; sets `_BaseMap_ST` per renderer from its world size ÷ metersPerTile so primitives tile in metres) to every Town renderer using those materials, then saves the scene. Order after a graybox rebuild: Dress Town → Bake Town Textures. TownDresser now also tiles the door column above the lintel on enterable buildings (`TileFace(..., firstRow: 1)`). Done: hit VFX (`Scripts/VFX/HitVfx.cs` — self-spawning, pooled procedural particle bursts coloured by DamageType + kill puff + point-light flash, listens to DamageEvent/EnemyKilledEvent/HealEvent), HUD skill-slot key labels and the "(C)" hint follow `KeyBindings.Changed`.

## User feedback batch 1 (2026-10-18)
- **Pitch-black dungeon**: DungeonConfig ambient = black, sun 0; `DungeonManager.ApplyLighting` also zeroes ambient/reflection intensity, disables directional lights and fog, camera background black. `HeroLight` no longer has the "eyes adjusted" glow: without a torch/lantern the hero sees nothing (one-time warning toast). Torches/lanterns, campfires, placed lights and emissive eyes are the only light.
- **Cheat**: `Scripts/Player/CheatCodes.cs` (self-spawning). **Ctrl+Shift+F** (or **F10**; the editor binds Ctrl+Shift+F to Align With View) toggles `SurvivalNeeds.CheatNoHunger`: hunger pinned to full (also during sleep); underground `HeroLight` gives 7x range (cap 90) and 7x intensity even without a torch; `Hero.Update` multiplies agent speed and acceleration by 3. Remembered in PlayerPrefs `ashvale.cheat.nohunger`.
- **HP regen**: `Hero.Update` sets HP regen multiplier to 0 while `DungeonManager.Current != null` unless `Hero.InSafeZone` (set by `SafeZone` campfires). Mana and stamina still regenerate; town keeps its ×4 regen. Potions, food effects and level-up refills still heal.
- **Food prices**: inn meal 6→2 g, bread 3→1 g (SurvivalConfig), item_bread value 3→1 (trader price follows).
- **Town wall + outskirts**: `Editor/TownWallBuilder.cs` ("Ashvale/Build Town Wall", idempotent): deletes the graybox Palisade and the South Gate posts/beam, builds a 7 m stone curtain wall (plinth, cap, merlons) on the old palisade line (x ±44, z −42..45), 8 round towers + 2 gatehouse towers with slate cone roofs (`Art/Meshes/TowerCone.asset`, convex MeshCollider so it can fade), a gate arch; all under `Town/Town Walls` (NavMesh sees them). Each section/tower has `OcclusionGroup` so `OcclusionFader` fades the whole section (merlons, roof) when it hides the hero. Outside (root `Outskirts`, not in the NavMesh): 900 m meadow plane, dirt road south from the gate, ~520 trees + 260 bushes/rocks (no colliders, no shadows) thickening into woods. Scene fog linear 45–140 m; `DayNightLighting` now drives fog colour + camera background (skyDay/skyDusk/skyNight) so the horizon is sky, never a black void. `WorldTiling.fixedTiles` added for cylinders/cones. Re-run order after a graybox rebuild: Dress Town → Bake Town Textures → Build Town Wall.


## User feedback batch 2 (2026-10-18)
- **Title Load Game**: the first item is always "Load Game"; greyed with an explanation when no save exists. **Autosave** whenever the hero arrives in town (TownManager, not after a load) with a "Game saved" toast — so a save exists after any town visit. Pause menu Save/Load unchanged.
- **Settings scroll + Back**: `UI/UIScroll.cs` (RectMask2D + ScrollRect + thin gold Scrollbar, wheel 40). Title and pause settings build SettingsPanel into it; Back sits fixed below. SettingsPanel key rows tightened (56 px chips, best-fit captions, hint on its own line); captions "Camera left/right".
- **Dungeon music**: `SynthClips.Cave()` — beating low drone + fifth, sparse bell tones (inharmonic partials, triple echo) from a phrygian-ish scale, water drips; CaveDeep adds a semitone rub and a heartbeat thump. Town keeps the chord-pad + melody tracks.
- **Torch**: torch range 7.5→12, intensity 1.4→2.4; lantern 9.5→13 / 1.8→2.6. `HeroLight` scales range (down to 30%) and intensity once fuel < 50% (smoothstep), so the circle shrinks as the torch gutters.
- **Map**: exploration is always recorded (no map item needed) and saved per floor; MapWindow always draws explored cells. Carrying item_hollow_map additionally sketches unexplored open cells faintly + stairs on every floor (description updated).
- **Stacked corpses**: LootWindow gathers every non-empty Corpse within 2.6 m of the clicked one (OverlapSphere) into one list (gold summed, rows from all, Take all over all; title "N bodies"), 10 rows.
- **Interaction**: NpcBrain InteractRange 2.2→4; all Town ServicePoints range 1.8→3.2 (scene). `Player/CursorPick.cs`: exact raycast first, else SphereCast radius 0.85 on Enemy/Interactable/Corpse picking the collider closest to the ray (enemies slightly preferred, empty corpses last); PlayerMovement uses it, ground clicks raycast the Ground layer only.


## User feedback batch 3 (2026-10-18)
- **NPC voices**: `SynthClips.Syllable` makes 5 vowel babble clips (VoiceA..VoiceU: 140 Hz harmonic series through 3 formants). DialogueWindow types each line at 48 chars/s and plays a syllable every 2 letters at a per-NPC pitch (`StableHash` of the NPC id → 0.75–1.45, ±jitter).
- **Item icons**: 36 item + 6 map icons from game-icons.net (CC BY 3.0 — credited in Art/CREDITS.md and the title Credits screen), rasterised in the cloud workspace with cairosvg + PIL (white glyph, dark outline, drop shadow, vertical shade; script kept at scratchpad gi/make_icons.py — re-run there to add icons) into `Art/Resources/Icons/<item asset name>.png` (Sprite, 128 px). `ItemDefinition.icon` (assigned) + `Icon` property falling back to `Resources/Icons/<name>`. ItemSlotView draws a dark tile tinted by iconColor and the glyph (iconColor lightened); shortLabel only when no icon. Loot gold row uses `item_gold` via `ItemSlotView.SetIcon`.
- **Map icons**: MapWindow overlays pooled 18 px Images: floor 1 stairs-up = portal (exit to Ashvale, violet), stairs up (blue), stairs down (green), unopened doors (gold), safe zone campfire (orange); shown when explored or when carrying the map item. Pixel marks for these were removed (hero mark stays).
- **Safe zones**: `DungeonConfig.safeZoneCount` = 4 (asset and code default) → a campfire on every generated floor 1–4 (floor 5 keeps its pre-boss camp). Test `SafeZones_OnePerFloor_WithShippedConfig` + the seed sweep uses the config count. Existing saves keep their stored SafeZoneFloors.
- **Load Game**: works from title and Esc menu whenever a save exists; Esc menu shows a hint when none exists yet (autosave on entering the village).


## User feedback batch 4 (2026-10-18)
- **Keys**: generation already puts every progress key on its door's floor (FloorFeatures); FeatureTests now asserts key↔door pairing per floor. The locked-door message no longer says "or the floor above"; key glow raised (2.6 intensity, 6 m) and keys get a map icon (item_dungeon_key sprite).
- **Map**: landmark icons (portal, stairs, doors, keys, safe zones) are shown on every floor regardless of exploration; a red `map_hero` (meeple) icon always marks the hero's cell on the current floor.
- **Dropping items**: right-click a bag slot → `HeroInventory.DropAt` (Quest items refused) → `Interaction/DroppedPile` (leather sack, Corpse container on the Corpse layer, merges drops within 1.8 m, destroys itself when emptied; loot it back like a corpse). Not saved: piles vanish when leaving the scene. `ItemSlotView.RightClicked` event added.
- **Item tiers & names**: `ItemDefinition.maxRarity` (default Rare; all current Chapter I bases are simple tier) clamps rolls in `LootSettings.Roll`. `Items/ItemNames.cs` names special gear deterministically from its affixes: Uncommon "Nimble Leather Boots", Rare "Hale Copper Ring of the Bear", Epic proper name ("Ashthorn"), Legendary proper name + epithet ("Hollowshard of the Deep Queen"). Tooltip shows "<Rarity> <base>" under the name. Future higher-grade bases: set maxRarity = Epic/Legendary. Already-saved items keep their rarity (only new rolls are clamped).
- **Starting kit**: every stack is 1 (health potion, mana potion, bread, torch + spare torch).
- **Skills**: the hero starts with Q = Fireball and E = Chain Lightning only (GameRoot SkillCaster slots 1/3 cleared). New books item_book_frostnova_1 / item_book_holylight_1 (60 g, always in Selwyn's alchemist stock, in GameDatabase). Reading a skill book auto-assigns the spell to the first empty Q/W/E/R slot. HUD empty slots are dark.


## Spell VFX pass (2026-10-18)
- **Textures**: 12 procedural particle textures in `Art/Resources/VFX/` (glow, core, spark, star, ring, shard, rune circle, 4×4 smoke and flame flipbooks, wisp, beam, chip) generated in the cloud workspace by scratchpad `vfxtex/gen.py` (numpy FBM). Imported Clamp + mipmaps + CompressedHQ. `Universal Render Pipeline/Particles/Unlit` added to Always Included Shaders (materials are created at runtime).
- **Code** (`Scripts/VFX/`): `VfxAssets` (texture + shared material cache per texture/blend/intensity; intensity >1 = HDR so bloom catches cores; soft particles), `VfxEffect` (pooled multi-layer effect: per-layer base size/speed/radius/burst counts scaled per play, optional tint, animated point light with flicker, follow + Detach for trails, autoDetach for cast charge), `SpellVfx` (self-spawning library + pools, cull 70 m, max 90 active; recipes: fire_trail, explosion_fire (flash, flipbook fireball, sparks, floor shockwave, scorch, smoke, embers, light 9), trail_<DamageType>, impact_<DamageType>, cast_<DamageType> (hand glow + inward motes + rune glyph), frost_nova (rune circle, 2 rings, ice shards skating out, ice spikes, mist, frost motes), holy_light (pillar, rune circle, rising rings, spiral motes, sparkles), blink_out/in, burst_magic / burst_dust (tintable; `SpellVfx.Burst` picks dust for low-saturation colours)), `LightningBolt` (jittered 14-point core + glow LineRenderers, fork, flicker light), `PostFx` (self-spawning global Volume: Bloom threshold 1.05, vignette 0.16 town / 0.32 dungeon, mild contrast/saturation; turns on camera post-processing + HDR). Ashvale.Runtime asmdef now references URP + Core RP runtime.
- **Wiring**: `CombatFx.Burst` → `SpellVfx.Burst`, `CombatFx.Line` → `SpellVfx.Bolt` (old graybox versions kept as SphereBurst/StraightLine). `Projectile` hides its sphere, attaches `SpellVfx.Trail` by damage type (tint used for Physical), impact = `Explosion` for fire with radius else `Impact`; trail detaches and lingers. `SkillEffects`: Nova (Ice/Water) → FrostNova, Blink → SpellVfx.Blink, HolyLight → SpellVfx.HolyLight. `SkillCaster` plays `CastCharge` during cast time. Explosion/Frost Nova add camera trauma.
- Verified in play mode (town daylight + pitch-black floor 1): fireball trail + explosion, chain lightning across 3 rats, frost nova, holy light, blink, gold burst. SurvivalNeedsTests now force `CheatNoHunger` off in SetUp (they failed when the cheat pref was on). 89/89 EditMode tests pass.
- Next VFX ideas: game-feel pass (hit-stop, hit flash, damage numbers per `ashvale-game-feel`), creature-specific death bursts, torch/campfire flame particles, ambient cave motes.


## User feedback batch 5 (2026-10-18)
- **Item requirements**: `ItemTooltip` lists a requirement only while it is unmet, in red with the current value ("Requires 7 Strength (you have 5)"); met requirements are hidden.
- **Map discovery + rotation**: landmark icons (portal, stairs, doors, keys, safe zone) show only once their cell is in `FloorDiff.explored` (hero has been near). Each floor drawing sits under a `Floor Pivot` RectTransform that rotates by `IsoCameraRig.Main.Yaw` (camera forward = up), scaled to fit the square panel; icons and the hero marker are children, counter-rotated/un-scaled so they stay upright.
- **Level-up refill**: `HeroProgression.OnLeveledUp` = `RestoreAll()` (HP/mana/stamina, already worked) + `HeroSurvival.Restore(1, fatigue)` (food bar full). Fatigue unchanged.
- **Fatigue recovery**: `HeroSurvival.Update` ticks fatigue negative in town (`SurvivalConfig.townFatigueRecovery` 1.5× build-up speed) and at a safe-zone campfire (`Hero.InSafeZone`, `campfireFatigueRecovery` 3×); underground elsewhere it builds as before. Warnings re-arm as it recovers. Beds still reset it instantly.
- **Cursor**: `UI/GameCursor.cs` (self-spawning, 20 picks/s with `CursorPick`, hardware cursor 48 px from `Art/Resources/Cursors/cursor_*.png`, importer type Cursor): Pointer (gilded arrow; UI, ground, paused, dialogue), Attack (steel sword, tip hotspot), Talk (NPC), Use (hand: service points, levers, keys, nodes, lanterns, door with key), Loot (bag: corpses/dropped sacks), Travel (stairs: stairs, travel doorways), Inspect (lens: message doorways/signs), Locked (padlock: locked door without key, cave gate before registration), Unavailable (grey arrow + red cross: empty corpse, closed shop, busy NPC, stunned vs enemy). `LockedDoor.HeroHasKey(hero)` added. Images generated by scratchpad `gi/make_cursors.py` (PIL arrow + game-icons badges; credits updated in CREDITS.md and title Credits).
- 89/89 EditMode tests pass; probes in play mode confirmed each cursor kind.
- **Dropped items visible** (batch 5b): `DroppedPile` now lands 1.3 m on the camera side of the hero (never hidden behind the body), shows a lighter leather sack, up to 3 item icons on dark gold-rimmed discs floating above it (billboard SpriteRenderers, bobbing, rim tinted by rarity, "+N" TextMesh for more), a rotating pulsing additive ring on the floor (rarity colour, gold for commons) and a point light (stronger underground). Collider enlarged to cover the icons.

## Gear roles (2026-10-18)
- User choices: three roles Warrior/Rogue/Mage; gear stays locked until the requirement is met (no soft penalty); a full set per role; the role attribute scales that role's weapons.
- `ItemDefinition.role` (`GearRole` Any/Warrior/Rogue/Mage) + `RoleStat` (Str/Dex/Int; Any = Str). `HeroInventory.WeaponRole/WeaponStat`. `PlayerCombat.AttackDamage` now = (weapon + flat) × `PhysicalMultiplier(WeaponStat)` for every weapon (was Strength, physical only); `PlayerCombat.CritChance` adds `StatFormulas.bladeCritPerDexterity` (0.4 %/Dex above 5) with a Rogue weapon; `Hero.SpellPower` adds `staffSpellPowerPerIntelligence` (3 %/Int above 5) with a Mage weapon. CharacterWindow shows these. Tooltip shows a coloured role line ("Warrior · heavy armour", "Rogue weapon · damage and crit grow with Dexterity", "Mage · cloth"...).
- Retagged: iron mace (W, Str 7), hunting spear (W, Str 9), iron helm (W, Str 8, armour 3→4), chainmail (W, Str 10, armour 6→8), wooden shield (W, Str 6), worn shortsword (R, starter, no req), apprentice staff (M, Int 7). Leather cap/gloves/boots, padded tunic, copper ring, bone amulet stay Any (starter basics).
- New (18, icons from game-icons via scratchpad gi/make_icons.py): Warrior — Iron Warhammer (2H, 18 dmg, Str 12), Iron Gauntlets (3, Str 9), Iron Greaves (3, −3 % move, Str 9), Kite Shield (6, Str 11), Band of Might (+2 Str, Str 8). Rogue — Rondel Dagger (6 dmg/0.6 s, +5 % crit, Dex 7), Duelist's Sabre (11/0.85 s, +3 % crit +5 % AS, Dex 10), Shadow Mask (2, +2 % crit), Studded Vest (4, +3 % crit +4 % AS, Dex 9), Thief's Wraps (1.5, +6 % AS), Swift Boots (1.5, +8 % move), Ring of the Fox (+2 Dex). Mage — Ember Staff (2H, +22 % SP, +0.5 MR, +15 mana, Int 11, unbreakable), Scholar's Hat (0.5, +5 % SP +10 mana), Apprentice Robe (1.5, +8 % SP +0.4 MR +10 mana), Silk Gloves (0.5, +4 % SP +0.2 MR), Soft Slippers (0.5, +12 mana +3 % move), Sage's Pendant (+10 % SP +0.3 MR). In GameDatabase (55 items), blacksmith (warrior + rogue, chance 0.6), alchemist (mage, 0.7), trader (jewellery, 0.5), and every loot table's gearPool.
- Tests `GearRoleTests` (role gear needs its own attribute > 5 and no other attribute; per slot heavy > light > cloth armour; each role has a weapon + jewellery; mage armour boosts magic, rogue armour boosts crit/speed). 94/94 pass. Play-checked: dagger refused at Dex 5; shortsword 7 → 8.7 dmg and crit 5 → 10.4 % at Dex 11; staff raises spell power 130 % → 161 % at Int 11.

## QUEUED batch 6 (agreed with user 2026-10-18, NOT built yet — user will add more items before leaving for ~3 h; then build everything without asking)
- **Spider Queen**: summoned spiderlings drop no loot. At 10 % HP she blasts webs everywhere → time slows + prompt "Use the Blue Flame Rune! (key)". Used in time: blue fire burns webs and her (no damage to hero), she dies and all spiderlings die. Not used / no rune: web hits = certain death. Rune item `item_blue_flame_rune` (Quest) given by **Old Fennick** at the end of the main story chain with a good-luck line. After the kill: cave shakes, ceiling collapse effect, teleport circle under the hero → town.
- **Boss floor**: arrival safe room with campfire + a portal that is just the way up to floor 4; arena further on, dressed with webs (wall webbing, hanging threads, cocoons, webbed bones).
- **Intro quest "Letter of trust"** (before registration): Marta (carry flour sacks from the cart → reference), Garrick (inspects your weapon → token), Old Fennick (tells what woke in the Hollow). All three → Lira allows registration → cave opens.
- **Inventory**: start with 12 slots; identical consumables/materials stack, weapons/armour never stack. 2 bag slots; bags add slots (small +6, bigger +10). Dropping a bag drops its contents inside it (lootable). Old saves: overflow goes into a dropped sack.
- **Danger rule**: stairs/portals/sleep blocked if an awake enemy (chasing or sees you) is within 12 m ("Enemies are too close").
- **Relentless enemies**: Ghosts chase forever once they've seen you (others unchanged).
- **Energy** (rename Fatigue; full = rested): campfire sleep fills to max; slow regen in town/at campfire. At 0 you pass out: enemy near = death; in town = robbed of 20–50 % gold + 1–2 random bag items (never equipped/quest); otherwise wake hours later.
- **Additions (14:14, clarified)**: bags by role, bought in shops (plus a basic bag for anyone):
  - Warrior bags: carry a lot of WEIGHT (big carry-weight bonus) — for heavy armour/weapons.
  - Rogue bags: many different items (most slots) and the items inside weigh less.
  - Mage "magic bag": items inside weigh nothing, but weapons and armour cannot be put in it.
  - Role bags need the role stat (Str / Dex / Int). Sold by role: warrior bags at the blacksmith, rogue bags at the trader, mage magic bag at Selwyn; basic bag at the trader.
  - Rune prompt appears ONLY if the hero carries the rune; without it the web blast simply hits (death), no prompt.
  - Using the rune = automatic win: every enemy is instantly stunned and burns; the Queen and spiderlings die. Prompt key: Space (rebindable).
  - After the Queen: teleport to town, then the existing chapter-end screen after reporting to Brannoc.
- **Boss phases (14:22, user picked "Hunter / Nest / Cocoon")** — each phase changes behaviour, the last one ends with the Blue Flame Rune:
  - P1 100–60 % HUNTER: bites, poison spit, lunges across the arena (red line telegraph).
  - P2 60–30 % NEST: climbs onto the ceiling web, untouchable; drops onto marked circles, spiderling waves, sticky web patches on the floor slow/root; kill 2 egg sacs → she falls down stunned.
  - P3 30–10 % COCOON: enraged, poison pools, web-bolts that cocoon you (mash to break free); at 10 % the web blast → rune prompt (only if carried) → automatic win.
  - Blue flames VFX "Spectral wildfire": rune flash, expanding ring of cyan-blue fire racing over the floor, tall blue flame tongues wrapping every spider and the Queen, white-hot cores, drifting blue embers and smoke, webs burning away into sparks, whole cave lit blue. Must look very beautiful (use ashvale-vfx skill; make or find textures).
- **Queen death cutscene (14:25)**: in-engine cinematic per `ashvale-cinematics` skill — slow-mo + letterbox, low-angle orbit of the burning Queen, spiderlings burning, pull-back as the cave shakes and rocks fall, push-in on the hero as the teleport circle ignites, white-out → town. Skippable with Esc (skip = same final state). ~12–15 s.
- **Opening cutscene (14:34)** on New Game, replaces the "Chapter I / Ashvale" text card. In-engine letterboxed shots + subtitled narration by Old Fennick, ~45–60 s, skippable (skip = same end state, intro_done flag). Story: Ashvale lives off the Hollow (villagers go down for herbs and ore); for years an adventurer (give him a name) kept it safe. Recently a Spider Queen hatched deep below; he went down to stop her and never came back (his torn cloak/sword is a later discovery in the cave — dead). The village fears she will climb up and destroy Ashvale; there are no fighters left. The hero arrives on the cart as a newcomer and volunteers → hands over to the "Letter of trust" quest and registration. Shots: village at dawn, villagers gathering in worry, cave mouth, dark tunnels with webs and the Queen's silhouette/glowing eyes, the old adventurer's last descent, the cart arriving, hero stepping forward.
- **The Orb (14:37)**: a dark orb in the sky over Ashvale (visible from anywhere in town, slowly swirling, faint violet edge). Appears after the 2nd main quest (Bones), grows after Deeper and again when Fennick gives the rune. A few villagers mention it in their normal talk once it appears (worried / superstitious / curious).
- **Cutscene 2 – Fennick and the rune**: before the last quest, short cutscene: hero talks with Old Fennick, he points up at the orb, both worried — something is wrong with it, nobody can explain it; a few words ("we don't know… go, I'll head down and see what happens") then he gives the Blue Flame Rune and wishes luck.
- **Cutscene 3 – Queen death + teleport incident (REPLACES the earlier Queen-death plan and the "chapter end after Brannoc" step)**: the blue flames burn everything and bring the Queen down to 1 HP, then the cutscene starts: she dies dramatically, a teleport circle appears under the hero (the hero has no teleport skill — nobody knows who did it) → hero arrives in town confused, walks out: all villagers are gathered in the yard by the dungeon entrance staring at the orb, now crackling with lightning; panic chatter. The orb explodes dramatically in lightning over the whole town and takes all the people — camera behind the hero: the blast strikes the ground first, then the shockwave rushes straight into the camera/face. This is the "teleportation incident": everyone is scattered to different places → Chapter II begins in a new location (user will describe it later). Until Chapter II exists: white-out → chapter statistics screen → "Chapter II — coming soon" (my assumption, tell the user).
- **Game-wide story (14:43)**: the whole game has three legendary main enemies — a Mage, a Warrior and a Rogue. Nothing about the Warrior or Rogue yet; Chapter I only introduces the **Mage** (real name decided later), whose magic is teleportation, traps and similar.
  - He arrives in Ashvale **disguised as an ordinary traveller under a fake name** (I pick an ordinary name, e.g. "Aldric"), at the inn, **when the orb appears (after main quest 2)**.
  - Side-chain: he asks you to bring a Glow Crystal and a Spider Silk from the Hollow "for his studies"; in return he later gives the **Blue Flame Rune** (NOT Fennick any more).
  - **Rune cutscene = Fennick + stranger**: Fennick worries about the orb with you (nobody understands it; "I'll go down and see"); afterwards the stranger approaches and quietly gives the rune and wishes luck.
  - He is the one who teleports you out of the Hollow after the Queen (hidden motives: he needs the hero for his own plans later). **Subtle hints only**: violet sparks when he leaves, the teleport circle has the same violet runes as the orb's edge, he knows things he shouldn't. Never stated outright.

## Built 2026-10-18 afternoon: opening cutscene + held gear
- **Cutscene toolkit** `Scripts/Cinematics/Cutscene.cs`: `Cutscene.Begin(name, onSkip)` → session (input blocked, all screen canvases + building `Billboard` plates hidden, `IsoCameraRig`/`OcclusionFader` parked, hero renderers hidden), overlay (letterbox bars 12 %, subtitle speaker + typed line with voice babble, title card, full-screen fade, "ESC · SKIP"), camera `Shot`/`Orbit` (unscaled time, ease in-out, sway, `Shake`), `DarkSet(on)` for staged sets, `Say`, `Fade`, `Title`, `Wait`. Esc = skip → onSkip (final state) → End. `Restore()` runs from End AND OnDestroy (scene unload mid-scene). Hooks: `DayNightLighting.OverrideHour`, `AudioDirector.MusicOverride/AmbienceOverride` (nullable), `PostFx.SetCinematic(memory, extraVignette)` (sepia memory look), PauseMenu ignores Esc while `Cutscene.Active`.
- **Opening cutscene** `Scripts/Cinematics/OpeningCutscene.cs` (~80 s, replaces the old intro text card; started by StoryScreen on new-game arrival; flag `intro_done` set by the completion path `Finish()` which skip also uses; hero ends at (4.2, 0, -5.4) facing the guild + toast "Go to the Adventurers' Guild and speak with Lira."). Shots: dawn crane over the walls → gatherers with baskets to the cave → sepia dusk memory of **Corwin Hale** (old adventurer, torch) entering the Hollow → dark nest set at y=-400 (cave materials via `Resources/Cinematics/CinematicAssets`, webs `vfx_web`, strands `vfx_strand`, cocoons, Queen + spiderlings via `CreatureVisual.Build`, coloured lights, motes; Queen rears + BossRoar + shake) → "...and he never came back." → worried crowd orbit at the well → cart + newcomer through the south gate → newcomer walks up, dialogue with Old Fennick → low push-in "I'll do it." → title "ASHVALE · Chapter I · The Mossfang Hollow". Narration voice = Fennick's stable pitch.
- **Held gear** `Scripts/Player/HeldGear.cs` (+ `HeldModels.cs` SO at `Art/Resources/HeldModels.asset` with Kenney sword/spear/shields/lantern): on the hero (GameRoot) the equipped weapon is shown in the right fist and the off-hand item (shield/torch/lantern) in the left; rebuilt on `HeroInventory.Changed`; `HeldGear.Dress(root, weaponId, offHandId)` for actors. `GripAligner` keeps each grip leaning `pitch`° forward relative to the body every frame (the arm bones' animated rotation pointed items sideways) and plays a wind-back→chop swing on `PlayerCombat.Swung`. The old fixed prefab "Sword" under arm-right is hidden. Per-item builds: Kenney models where available, primitives for mace, warhammer, dagger, sabre, staffs (glowing orb; Ember staff has a light), torch (flame particles).
- 94/94 EditMode tests pass. Full cutscene recorded in play mode (22 frames) and skip verified (same end state, no pause menu).

## QUEUED batch 7 (user 2026-10-18 15:15, NOT built yet — build after batch 6, when the user leaves)
- **Opening cutscene must start instantly**: today one second of normal gameplay shows before it. Fix: black cover from the moment the new game loads (StoryScreen 0.1 s delay + scene arrival) until the first shot.
- **More town quests** welcome (user has more ideas; I may add several small side quests of my own).
- **Romance storyline (main story, Chapter I)**: the hero meets a village girl, they grow fond of each other (she likes him too). A light, silly storyline quest = a **date**: talk for a while, joke, a conversation (dinner at the inn and/or sitting together on a bench in town), both have a great time. After it a **short cutscene** showing the hero is truly in love. In the final teleport-incident cutscene **the last person he sees as everything fades is her**; he is heartbroken, afraid to lose her. Chapter II goal: get back to the village and check whether she is there. "Add a bit of spicy lore to all of Chapter I."
- **Chapter II (desert)** — after everything above: build the village first (full functionality), then the rest:
  - The hero is teleported next to a desert village; sand everywhere, sandstorms, heat; "indian-style" village (ambiguity Native-American vs India — asked).
  - No stacked dungeon: a big open desert to walk around freely, enemies spawn around. Two mini-dungeons: a **temple** (NOT a pyramid) climbed ~3 floors UP to a **mummy mini-boss** at the top → return to the village, do a quest; then a **canyon** you descend (a few levels, wider and harder) with a **giant snake** mini-boss.
  - Collect supplies from villagers via quests (clothes against sandstorms and heat, camp gear…) so you can cross the desert alone = **Chapter III** (journey across the desert to a port, then home).
  - Maps: temple map, canyon map AND a world map of the whole desert; the temple's location has to be discovered.
  - **Heat mechanic**: you can overheat; midday max heat, dawn/dusk mild, night cool (travel at night); canyon is the shaded daytime route; the temple interior is not hot. Cooling items in the village; cactus (and other finds in canyon/temple) cool you.
  - Enemies with an Egyptian vibe: scorpions, snakes, etc.
  - User may not answer questions: decide on my own (90 % of my decisions fit), user will review and we edit later.
- **Answers 15:23 (romance + Chapter II)**:
  - Love interest is a local villager. Per new game pick ONE at random (seeded): **Elin** (new NPC, herbalist's apprentice gathering herbs by the cave mouth) or **Lira** (guild clerk). Main story, very light quests: meet → 2 small favours → date (dinner at the inn, then a bench by the well at sunset with the orb visible) → short "he's in love" cutscene. Date choices matter very little; it almost always goes well. Nothing "spicy"/special — keep it wholesome, no special content.
  - No specific extra town-quest ideas from the user → I design 4–6 small ones.
  - Chapter II: the hero keeps EVERYTHING (items, gold, level, skills). On arrival the journal (J) already has the main quest **"Return home"** (cannot be completed in Ch II — leads toward Chapter III). Rumours/a letter from travellers of other towns: the teleport incident is known, she is alive but nobody knows where.
  - Style: "indieniško" → **Native-American pueblo** (adobe, ladders, poles, woven cloth, totems). Use good-looking FREE assets so the style really works.
  - Mage in Ch II: only small reveals — the desert village **elder** knows rumours: the Mage is one of the three strongest and most evil; you learn his real name and realise the stranger who gave you the Blue Flame Rune was him. Nothing more.
  - Questions 11–21 unanswered → use my defaults (600×600 m fixed hand-made desert with random spawns; temple location via villager hint + world map revealed by exploring; order village → temple (3 floors up, Mummy Priest) → village quest → canyon (3 levels down, Giant Snake) → supplies → Ch III; hand-made layouts with random enemies/loot; Heat bar (70 % slower stamina, 90 % HP loss, 100 % pass out; shade/canyon/temple/night cool); night cool but more enemies, no freezing; no thirst bar — waterskin/cactus/cooling items lower Heat; sandstorm ~every 2 in-game days, veil/cloak protects; kit = Desert Robes, Sand Veil, Waterskin, Camp Kit, Star Chart, no mount yet; enemies scorpions + giant scorpion elite, cobras/rattlesnakes, jackals, vultures, scarab swarms; temple mummies, cursed skeletons, sand spirits).
- **Answers 15:28 (desert + dungeons) — these OVERRIDE the defaults above**:
  - World 600×600 m OK. **World edge = huge chasms/canyons all around** (you can see across them, no void); you cannot cross — walking off isn't possible (NavMesh ends at the rim).
  - Finding places: quests give rough directions ("from the X building go the other way"), or you stumble on them by wandering. **World map must be bought from a villager first**; then discovered places (temple, canyon, oasis…) get icons on the map/minimap. Arriving, you can talk to everyone and learn where you are and what's going on.
  - **Fully non-linear**: temple and canyon can be done in any order. Canyon is MUCH harder (stronger enemies + boss, more XP); the temple is the intended first one. You can also grind random desert enemies.
  - Canyon 3 levels down (default OK). Temple + canyon are **generated once per new game from the save seed** (always the same afterwards); enemies/loot random.
  - **Temperature**: one body-temperature meter with HOT and COLD sides. Heat ≥ 90 % → slowed + HP loss; 100 % → pass out = death. **Freezing** also exists (same thresholds on the cold side). Temple interior = warm/hot (go at NIGHT), canyon = very cold (go by DAY), desert = scorching midday, mild dawn/dusk, cold night. **Village = always comfortable safe zone** (a pool + shade trees cool you any time).
  - **Thirst bar** added next to food (water bar).
  - **Sandstorms**: last up to ~2 in-game days; visibility hugely reduced and movement very slow, combat normal, random enemy spawns; travel still possible; temple/canyon interiors unaffected. **Special goggles** remove the storm penalties (view clear).
- **Answers 15:30**: Q20 OK — to leave for Chapter III you need a **full travel outfit** protecting from both heat AND cold (I design the items: e.g. Desert Robes/hooded cloak, Sand Goggles, Sand Veil, Night Furs/Wool Wrap, Sun Hat, Sandals/Boots, Waterskins, Camp Kit, Star Chart), any bag, plus a required amount of **water and food for a 3-day/3-night journey** to the port. No mount. Q21 enemy list OK as proposed (scorpions + giant scorpion elite, cobras/rattlesnakes, jackals, vultures, scarab swarms; temple mummies, cursed skeletons, sand spirits, Mummy Priest boss; canyon Giant Snake boss).
- **Design notes 15:32**:
  - Village "indiškas" design + desert all around (style word still ambiguous: Native-American pueblo vs India — asked again 15:32).
  - **Canyon look**: damp — puddles, wet rocks, dripping water, moss, mist, all kinds of stones (cold, blue-green light).
  - **Temple look**: NOT a pyramid — sandstone, lots of sand drifts, statues, columns, carved reliefs, braziers; real temple atmosphere.
  - **Canyon traps**: rockfalls (stones crash down), a wall bursts and water floods out → you get swept/knocked away (damage), or it freezes → cold damage / plain damage from the water.
  - **Temple traps**: hidden (not visible until triggered) — statues topple onto you, pressure plates open floor spikes as you walk, arrows shoot out of the walls. Dodgeable (short telegraph: click/dust), but they fire.
- **15:33 Puzzles**: no special secret rooms in the canyon. In the temple, locked doors open NOT with keys but with a **lever** or a **pressure plate** somewhere else on the floor: step on it / pull it → you hear a grinding sound of a wall sliding open far away (+ short camera hint/toast). Same progress-lock logic as Chapter I keys (FloorFeatures), only the "key" is a plate/lever placed in the reachable region.
- **15:36 final before leaving (~3 h)**: build EVERYTHING queued (batch 6 → batch 7 → Chapter II). Models: download good-looking free ones or build nice ones in Blender (user turns Blender on). All VFX with particle systems (or downloaded). Desert village shops must sell **more advanced skill books** (desert enemies are much stronger). Style answer not given → Native-American pueblo default.


## BUILT 2026-10-18 evening (user away): batch 6 + batch 7 + Chapter II — supersedes the "QUEUED / NOT built yet" notes above
- 95/95 EditMode tests pass.
- Test saves were renamed to `claude_test_ashvale_save.json(.bak)` in the save folder, not deleted.
- **Commit lesson:** re-committing the same staged path through the device bridge can leave the OLD file on the PC.
  - Stage each re-commit under a fresh folder (outputs/v2, v3, …).
  - md5-check the device copy before compiling.
- **Scene-switch lesson:** opening a scene from an editor script (OpenScene Single) unloads assets loaded earlier in the same method. Reload ScriptableObjects by path after each scene switch.

**Batch 6**
- **Spider Queen rewrite** (`AI/SpiderQueen`, `AI/BossPhaseLogic`, `AI/BossTelegraphs`, `AI/CocoonBind`):
  - Hunter: bite, spit, telegraphed lunge.
  - Nest: she climbs 4.2 m. Drop circles, web patches and spiderling waves. Two egg sacs sit at cells (16,34) and (28,34); destroying both makes her fall, stunned.
  - Cocoon: poison pools, and web bolts that cocoon you (mash Space or click to break free).
  - At 10 % HP: slow-mo 0.18. `ScreenPrompt` "Use the Blue Flame Rune (Space)" appears ONLY if `item_blue_flame_rune` is carried; otherwise the blast kills.
  - `RuneWin`: `SpellVfx.BlueWildfire/BlueFlames/WebBurn`, every web (`BurnableWeb`) burns, `RuneVictory` event fires, loot goes straight into the pack.
  - Summoned spiderlings drop nothing.
  - Arena dressing `Dungeon/BossArena.Dress`: webs, egg sacs, cocoons.
  - `UI/BossBar` shows the phase names.
- **Letter of Trust** intro quest `q_intro_trust`: Marta's flour sacks from the cart at (13.2,0,6.4), Garrick's token, a talk with Fennick, then Lira allows registration.
- **Inventory**:
  - 12 slots, stacking rules, 2 bag slots.
  - Role bags: Traveller's Bag (+6), Soldier's Pack (carry weight), Thief's Satchel (more slots, lighter items), Arcane Satchel (weightless, no gear).
  - Dropping a bag keeps its contents inside. Old saves put overflow into a dropped sack.
  - `UI/InventoryWindow` rewritten: bag row, one section per bag.
- **Danger rule:** no stairs, portal or sleep with an awake enemy within 12 m.
- **Relentless ghosts.**
- **Energy bar** (renamed from fatigue). Passing out in town means robbery: 20–50 % of gold plus 1–2 items.
- **The Orb** (`World/SkyOrb`; stages via flags orb_stage_1/2/3).
  - **Limitation:** the iso gameplay camera can't see the sky, so the orb is only seen near the cave yard and in cutscenes.
- **Stranger Aldric** (the Mage in disguise) at the inn. NPC `npc_aldric` appears with `stranger_arrived` and is gone with `rune_given`.
  - Quest `q_main_stranger`: bring a glow crystal and spider silk.
  - Leads to the **rune cutscene** (`Cinematics/StoryCutscenes`): Fennick worries at the yard, then Aldric gives the rune.
- **Queen death + teleport incident** (`Cinematics/IncidentCutscenes`):
  - Orbit of the burning queen, rockfall, violet circle, white-out, then town.
  - Villagers stand in the yard, the orb crackles, lightning, shockwave; everyone vanishes, the love interest last.
  - `q_main_queen` completes → chapter end screen "THE TELEPORTATION INCIDENT" → "Continue to Chapter II".

**Batch 7**
- The opening cutscene starts from a black veil, with no gameplay frame first.
- **Romance:** Elin (new herbalist NPC) or Lira, chosen per game (`Cinematics.Romance`, flags love_elin / love_lira).
  - Quests `q_love_favour1`, `q_love_favour2`, `q_love_date` (dinner).
  - Ends with the love cutscene by the well (flag `love_scene_done`).
- **Extra town quests:** `q_side_tobin`, `q_side_ore`, `q_side_herbs`.
- All story data is built by **Ashvale/Build Story** (`Editor/StoryBuilder`).

**Chapter II – The Sunscar** (`Scenes/Desert.unity`)
- **Menu run order:**
  1. **Ashvale/Build Desert Data**
  2. **Build Desert Scene**
  3. **Build Expeditions (Temple + Canyon)**
  4. Build Desert Scene again if the expeditions changed the doors.
- **World:**
  - 640 m terrain with dunes and a chasm ring (edge > 268 m).
  - Native-American pueblo village **Sunwell** at the centre: pool, palms, stalls, kiva, totems, braziers.
  - The village is always comfortable, gives ×4 regen and autosaves when you walk in.
- **Places of interest:**
  - Discovered by walking near them (flag `poi_<id>`).
  - Shown as icons on the bought map `item_sunscar_map` (Tab).
  - Red Rocks, Bone Field, Far Oasis, Temple of the Sun (205,150), Weeping Canyon (−195,115).
- **Survival** (`Survival/HeroDesertNeeds`):
  - Body temperature −1..1 (heat and cold). At 90 % the hero slows and loses HP; at 100 % the hero dies.
  - Water bar.
  - Heat and cold protection from gear.
  - Sandstorms last up to 2 days (`Desert/DesertClimate`): dust particles and fog, slow movement unless the hero carries goggles.
  - HUD bars: Water and Heat/Cold.
- **Enemies:** 6 desert enemies (scorpion, giant scorpion, cobra, jackal, scarab, vulture), spawned around the hero by `Desert/DesertSpawner`.
- **Villagers:** 7 — Elder Oshane, Pell, Ahrin, Mesa, Talo, Yara, and Pip from Ashvale.
- **Shops:** 3. Mesa sells the **advanced tomes**: Inferno Orb, Storm Chain, Glacial Burst, Radiance.
- **Story:**
  - The elder reveals the Mage's real name, **Vaelor Morne**, and that "Aldric" was him.
  - Rumours say she is alive.
- **Quests:** q_ch2_return_home (main; can't be finished in Ch II), q_ch2_land, q_ch2_tracks, q_ch2_temple, q_ch2_well, q_ch2_canyon, q_ch2_pelts, q_ch2_venom.

**Expeditions** (`Editor/ExpeditionBuilder.cs`, a partial of DesertBuilder)
- `Scenes/Temple.unity` and `Scenes/Canyon.unity` are copies of Dungeon.unity. Their DungeonManager has new fields:
  - `dungeonId`: "hollow" = Mossfang Hollow, with unchanged behaviour.
  - `regionName`.
  - `floorCount` = 3.
  - `exitScene` / `exitArrival`: Desert, with arrivals temple_exit / canyon_exit.
  - `finalBoss`: spawned at the last floor's stairs-down cell, which has no stairs. Its death sets `<id>_cleared` and hands in `expeditionQuest`.
  - `ambientTemperature`: +0.75 temple / −0.8 canyon, via `HeroDesertNeeds.OverrideAmbient`.
  - `leverDoors` (temple): a `DoorLever` lever or pressure plate replaces the key and opens the floor's locked door with a grinding sound.
  - `trapStyle`:
    - Temple: hidden Arrows, Spikes, Statue.
    - Canyon: hidden Rockfall, Flood.
    - Hidden traps click and show a 0.55–0.8 s telegraph circle, then resolve where you stood; step out to dodge.
    - Flood knocks back, slows and chills.
  - `styleDecor`: Kenney statues and pots, or tall rocks.
  - `puddleMaterial`: canyon puddles.
  - `styleLight`.
- **Layout seed** = WorldSeed ^ Fnv1a("expedition:<id>"): the same on every visit within a save, new for each new game.
- A campfire on every floor.
- Configs `Data/Dungeon/DungeonConfig_Temple` and `_Canyon`: sandstone, and damp glossy cave materials.
- **Enemies:**
  - Temple: Mummy, Cursed Skeleton, Sand Spirit; boss **The Mummy Priest** (2600 HP).
  - Canyon: Canyon Crawler plus cobras, giant scorpions, scarabs; boss **The Giant Snake** (3400 HP).
- **Quests** `q_ch2_mummy_priest` and `q_ch2_giant_snake`: they start when you enter and are handed in automatically on the kill.
- Bosses use `BossBar.Expedition`; the bar shows while within 16 m.
- The Hollow map (Tab) is disabled inside expeditions. The dungeon HUD shows the region name.
- **Verified in play mode:**
  - Both expeditions generate.
  - The floor 3 boss spawns.
  - The kill sets the flag and the quest becomes TurnedIn.
  - Statue and flood traps fire.
  - Desert doorways travel to the expeditions.

**Known limitations / next**
- Expedition floor state (opened doors, looted chests) is NOT saved between visits; floors regenerate fresh.
- Dying inside an expedition loads the last save.
- Expedition bosses are tough stat-blocks without special phases. Both are candidates for proper boss mechanics later.
  - The Mummy Priest is a big, fire-hitting skeleton-captain model.
  - The Giant Snake is a scaled-up cobra creature.
- Orb visibility from the gameplay camera (see above).
- **Chapter III gate (built):** "Coast Road Sign" by Yara at the village's south side (`Desert/TravelKitGate`).
  - It requires heat protection ≥ 0.4 and cold protection ≥ 0.4 (worn clothes plus carried travel gear), sand goggles, a worn bag, 6 waterskins and 6 food.
  - If anything is missing, it lists what's missing. Otherwise it sets flag `ch3_ready` and shows "CHAPTER III · The Long Road — coming soon".
  - Verified with a full kit: robe + hat + fur-lined boots worn, veil + wool wrap + goggles carried, Traveller's Bag.

## Cutscene Gallery (2026-10-18 evening, user request)
**How to use:** open `Scenes/CutsceneGallery.unity` and press Play.
- Rebuild the scene with **Ashvale/Build Cutscene Gallery** (`Editor/CutsceneGalleryBuilder`).
- `Cinematics/CutsceneGallery` is a DontDestroyOnLoad controller with a Gilded Dusk menu.

**Menu entries:**
1. Opening
2. Fennick & the stranger (rune)
3. Falling in love — Elin/Lira toggle
4. The Queen's death — loads the Hollow, enters floor 5, calls `SpiderQueen.PlayRuneFinaleForGallery()`
5. Teleport incident — sets orb flags, arrives in town with "incident"
6. Chapter I ending screen
7. Chapter II arrival

Plus "Play all in order" and "Quit to title".

**How it behaves:**
- Each entry travels to its scene with arrival "gallery", stages its flags and plays.
- When the scene ends, the gallery travels back. The gallery calls `GameSession.Arrived` itself, because that scene has no manager.
- While `CutsceneGallery.Active`:
  - Saving is blocked (`SaveBlockedReason`).
  - The Queen's death doesn't travel on to the incident.
  - The incident doesn't hand in the quest or open the ending screen.
- **SKIP button:** every cutscene now has one, top right (`Cutscene.Skip()`). Esc still works.

**Also fixed:** the ending screen's "Continue to Chapter II" / "Quit to title" buttons overlapped. Buttons are now sized by label length and stack when they're too wide.

Verified: play-all ran every entry in order and returned to the gallery; the skip button ends a scene in the final state; 95/95 tests pass.

## Villagers sleep at home (2026-10-18 evening, user request)
**What happens at night**
- Each villager's last schedule entry sends them to their home spot.
- When they reach the door (`NpcSpot.home`), `NpcBrain.GoInside` runs:
  - door sound plays;
  - child visuals and name plate are turned off with SetActive;
  - colliders and the NavMeshAgent are turned off;
  - `Inside` = true.
- In the morning, the next schedule entry calls `ComeOut` at the door.
- If the town loads at night, villagers start already inside.

**Locked doors**
- `Doorway.homeSpot` locks a house while anyone is inside. The message reads: "Locked and barred for the night. Selwyn, Odo and Elin are asleep inside."

**Who lives where** (set by **Ashvale/Assign Homes**, `Editor/HomesBuilder`; re-run after Build Town Graybox; it also renames the house plates)

| Home | Residents |
|---|---|
| House 1 | Lira |
| House 2 | Brannoc + Hobb |
| House 3 | Garrick + Pip |
| House 4 | Selwyn + Odo + Elin |
| Chapel (new spot `church_home`) | Sister Elowen |
| Room upstairs at the inn (new spot `inn_upstairs`, 2–10h) | Old Fennick |

Marta, Tobin and Aldric stay in the inn.

**Unstick fallback:** a villager who makes no progress for 4 s while walking warps to their spot. Odo was trapped behind the trader's counter, on an isolated patch of NavMesh.

**Bug found:** the device's `NpcSpawner.cs` was a stale copy without the region filter, so the 7 desert villagers were spawning in Ashvale. Re-committed; a full md5 sweep of Scripts/Editor/Tests now matches.

**Verified:** at 00:30 everyone was inside except the inn staff and Fennick, who was in the tavern until 2h and then went upstairs. In the morning everyone came out and walked to work. 95/95 tests pass.

## Save policy (user, 2026-10-18 21:00)
**The user's play-through:** the user plays through the game on their own save while updates keep coming.

**When testing:**
- Before any play-mode test, copy `ashvale_save.json` and `.bak` aside.
- After the test, restore them exactly.
- Never leave a test save in place, and never rename the user's save.

**When changing the game:**
- Keep the game able to load older saves.
- Never rename or delete item, quest, flag or NPC ids that a save might reference. Add new ones instead.
- New fields must default sensibly.
- Dungeon diffs depend on the generator. If floor generation changes, warn the user, because their explored and opened state on those floors may shift.
- Story content added *behind* the user's progress should get a catch-up path (e.g. a flag check on load), or the user should be told.

## Resources regrow, floors repopulate (2026-10-18 22:30)
- **Why:** the user asked whether quest herbs and quest monsters are guaranteed in the dungeon. Before this change, gathered nodes never came back, and a 100 %-cleared floor stayed empty forever, so quests could become impossible to finish.
- **Now:** `DungeonState.Regrow(floor, today, canRepopulate)` runs before `OnEnter` on each new visit.
  - Gathered nodes come back after 2 game days. Day stored in `FloorDiff.gatheredDay` via `MarkGathered`.
  - A cleared floor gets half of its creatures back after 3 days (`clearedDay` set by `MarkKilled(..., today)`).
  - The boss floor never repopulates.
- **Old saves:** entries without a day regrow or repopulate on the next visit.
- **Save fields:** `FloorData.gatheredDays` (parallel to `gatheredNodes`) and `clearedDay`.
- **Tests:** `Tests/EditMode/RegrowTests` (3). 98/98 pass. The user's save was backed up to `user_backup_20261018_2229` before the work and is unchanged.
- **Rank note:** Chapter I gives ~300 rank points in total. F→E needs 100. The user had 90 (Bones complete but not handed in).

## Batch 8 (2026-10-19, user feedback)
101/101 EditMode tests pass; play-checked. The user's save was backed up to `user_backup_batch8` and restored after the tests.
**Note:** playing Town.unity directly autosaves over the user's save. Prefer the Cutscene Gallery (no saving), or always restore afterwards.

**Esc closes everything**
- `GameWindow.HandleEsc()` closes all GameWindows plus registered panels (quest log, dungeon map, dialogue, desert map) in one press. Panels register with `GameWindow.RegisterPanel`.
- The pause menu opens only when nothing was open.

**Shops**
- The sell side shows only what that shop buys (`ShopDefinition.Buys`).
- `buysMageGear` lets the alchemist and the desert healer buy Mage weapons and armour.
- Prices: buy ×2.5, sell 30 % (EconomyConfig asset).
- **Ashvale/Apply Quest Rewards and Prices** (`Editor/RewardsPass`) sets these and raises Chapter I quest gold (e.g. Bones 200, Queen 750, every side quest ≥ 60). Re-run it after Build Quests / Build Story.

**Dialogue**
- `DialogueRunner.ServiceId` (set from `NpcDefinition.runsService`) adds a "Let's do business." choice to every node, so quest talk never hides the shop. Up to 4 answers.

**Quest log**
- Scrolls (`UIScroll`) and shows each quest's reward line.

**Dungeon**
- Every generated floor has ≥ 1 herb and 1 ore node, plus a crystal from floor 2 (`FloorFeatures.PlaceNodes` overrides the kinds of the first nodes; positions unchanged).

**Inventory**
- Drag & drop (`ItemSlotView` drag handlers + `HeroInventory.MoveSlot`): dropping on the same stackable item merges, otherwise the two swap.
- Click still uses/equips; right-click still drops.

**World storage** (`World/WorldStash`)
- **Guild storage chest:** in the Adventurers' Guild corner, built by **Ashvale/Add Guild Storage** (`Editor/GuildStorageBuilder`). It also adds `StorageWindow` to the GameRoot prefab.
  - 36 slots, 5 g per stack stored, free to take back. Saved in `SaveData.storage`.
- **Sacks dropped in Town or the Desert:** remembered across scene changes (`SaveData.piles`, snapshot on travel). They vanish 24 game hours after the last drop, only while the hero is more than 22 m away. Dungeon drops are not kept.

**Skills**
- The Character window (C) has tabs: Character | Skills (Q W E R).
- `UI/SkillAssignPanel` is shared with the Spellbook (K). Swapping spells is still town-only.

**Orb**
- `SkyOrb.Anchor` = (18.5, 4.8, 19), low over the dirt path to the Hollow.
- Radii 1.2 / 1.65 / 2.1 per stage.
- Rune and incident cutscenes checked.

**Chapter II opening**
- `Cinematics/ChapterTwoOpening`: the hero lies in the sand at `SandwormFight.WakeSpot` (6, −150), facing away from the village; rocks and cacti within 26 m are hidden.
- Blinks awake, stands, "Where is Ashvale? {love}...!?", rumbling, the Great Sandworm bursts out, CHAPTER II title.
- **The fight** (`Desert/Sandworm`, `Desert/SandwormFight`):
  - Primitive-built worm, 1400 HP, armour 8; hittable only while surfaced.
  - **I · HUNT:** a sand mound tunnels toward the hero, a warning circle appears, it bursts out (45 damage, knockback), lunges along a red strip (35).
  - **II · SPIT:** adds 3 sand balls on telegraphed circles (22 each).
  - **III · FRENZY:** shorter warnings, 5 balls, eruptions along its tunnel (20).
  - Boss bar via `BossBar.Custom`.
  - **Dying restarts the fight:** the GameSession death hook calls `SandwormFight.HandleDeath`, with a 2.5 s grace period.
  - **Win:** flag `sandworm_dead`, +250 g, +600 XP, waterskins and pulp, then "houses to the north" + the Return Home quest.
  - A save made mid-fight resumes the fight on load.
  - Desert spawns pause during the fight.
  - In the gallery the entry plays only the cutscene.

## Batch 9 (2026-10-19) — daily creature refill + quest monsters guaranteed
- `DungeonState.Regrow`: every game day since `FloorDiff.refillDay`, ceil(50 %) of the dead come back (cleared → 50 → 75 → 87 %…, never stays empty). Per-visit regrowth in `OnEnter` removed (stairs spam refills nothing). `RepopulateDays` removed. Boss floor never refills. Old saves: one top-up. Saved as `FloorData.refillDay`.
- `Quests/QuestNeeds.cs` (new): wanted kills / missing collect items of active quests → wanted enemies (via loot tables).
- `DungeonManager.EnsureQuestEnemies`: on non-boss floors, up to 5 of each wanted creature that lives on that floor are present (revive same kind → revive others as it → convert living others); per visit only.
- `EnemyAI.OnDied`: corpse always gets a needed quest item if its loot table can drop it.
- `DesertSpawner`: wanted quest creatures (jackal, scorpion) always spawn if none alive, else 60 % of packs.
- Tests: RegrowTests rewritten, QuestNeedsTests (2), 104/104 pass.

## Batch 10 (2026-10-19) — UI polish, loading card, story timing, spell icons, Chapter II start
- `UI/StoryScreen`: card 860 wide, title measured to one line (shrinks from 40), body/stats stacked from real text heights, stats in two columns (split on '|'), HUD canvases hidden while open, overlay 0.97.
- `UI/LoadingScreen` (added by GameSession.Awake): Gilded Dusk card for ArriveNewGame / ArriveLoad / ArriveChapter2, held 1.4 s after SceneEntered then fades. `Cutscene` no longer hides the "Loading Canvas".
- Story timing: `Cinematics/StoryDirector` (in StoryCutscenes.cs) — on QuestUpdatedEvent TurnedIn: q_main_bones → new `OrbCutscene` (flag orb_scene_seen); q_main_deeper / q_main_stranger → `RuneCutscene` once both done. Plays when the dialogue closes (`DialogueWindow.Close` → `PlayPending`). Fennick's old rune node stays as fallback.
- Day/night: removed forced OverrideHour from Rune, Love, Incident, ChapterTwoOpening (Opening montage keeps its own times). `StoryScene.IsNight`; lines/music/ambience adapt. Incident sets flag `incident_by_day`; `IncidentCutscene.Subtitle` used by the chapter-end card.
- Orb relocation: `StoryScene.OrbGround/OrbToVillage/OrbView(dist, side)`; Rune and Incident staged around the orb over the Hollow path (crowd arc on village side, bolts/burst/shockwave at the orb). Over-shoulder shots pulled back for the big-headed actors. `SkyOrb.ReplayGrowth`.
- Spell icons: `Art/Resources/SkillIcons/<skill id>.png` (game-icons.net CC BY, credited), `SkillDefinition.Icon`. HUD bar shows icons (fixed icon rect fill). `SkillAssignPanel` rewritten: Q W E R drop slots + icon list, `SkillDragIcon` (drag list→slot, slot↔slot swap, slot→out clears), hover shows description. Spellbook 580×560.
- Chapter II start: `QuestLog.RemoveWhere`; BeginChapter2 + DesertManager.FirstArrival drop all non-q_ch2/q_ch3 quests, start `q_ch2_find_village` "Find Shelter" (Flag poi_village, auto turn-in on discovery, 120 XP), autosave before the opening (load → opening replays since ch2_arrived not yet set). Quest asset via "Ashvale/Add Chapter II First Quest" (run) + DesertBuilder.
- `Desert/VillageTrail`: runtime cairn lines from the wake spot and 5 other directions toward Sunwell (denser/taller near the village, red-flag markers, standing stones at the edge) + village smoke plume.
- Gallery: "The orb appears" entry; menu height grows with entries. Tests 104/104.

## Batch 11 (2026-10-19) — launch loading card, far wake spot, desert components fixed
- `LoadingScreen.Boot()` (called from TitleMenu.Start, once per launch): "ASHVALE" card over the title while it builds + Shader.WarmupAllShaders, then fades and destroys itself.
- `SandwormFight.WakeSpot` → (30, 0, -245): ~245 m walk to Sunwell; cairn trail starts there. `DesertManager.Start` places the hero at the wake spot directly on first arrival; `ready` gate so Update doesn't discover POIs before the hero is placed; no POI discovery during cutscenes; Find Shelter auto-completes if poi_village was already known.
- BUG FIXED: DesertPoi, WaterSource, SealedEntrance, CactusHarvest, TravelKitGate lived inside DesertManager.cs → Unity failed to load 122 scene components (village/red rocks/bone field/temple POIs, village pool drinking, all cactus harvesting). Moved each into its own file; all load again with their saved values (no scene edit needed). `Editor/DesertRepairPass.cs` ("Ashvale/Repair Desert Components") kept as a safety tool, not run. Rule: one scene-saved MonoBehaviour per file, file name = class name.
- User save (16:28): Desert, in the village, q_ch2_find_village Active, poi_village missing → completes on load now that the POI works.

## Batch 12 (2026-10-19) — Chapter II death → Sunwell, "finding Sunwell" cutscene
- `GameSession.villageExit` (SaveData `villageExitJson`, saved/loaded): `MarkLeftVillage()` captures CaptureState when the hero walks out of Sunwell (DesertManager.Update, after the worm is dead) and right after the worm fight (so the first walk is covered); `MarkInVillage()` clears it. AfterDeath: worm fight → dungeon entry → villageExit (restore dungeon state, flags, quests, hero; Travel Desert `ArriveVillageRespawn`) → LoadGame. Clock/statistics keep going.
- DesertManager: `ArriveVillageRespawn` → hero at `VillageWakeSpot` (-2,0,-6) with a message; `wasInVillage` initialised from the real position (a loaded save keeps its saved snapshot); temple/canyon trips keep the snapshot.
- `Cinematics/SunwellCutscene.cs`: plays from DesertPoi when the village is first discovered — over-shoulder view of walls/palms/smoke, crane over the village, relief close-up, walk on + "SUNWELL" title. Gallery entry "Chapter II: finding Sunwell".
- Verified in gallery: died in the dunes with +777 gold → woke at the plaza with the exit gold. Tests 104/104.

## Batch 13 (2026-10-19) — harder enemies, chapter starts hard
- `Editor/EnemyRebalancePass.cs` ("Ashvale/Rebalance Enemies (harder chapter starts)", run): absolute hp/armor/damage/xp per enemy id.
  - Ch I: floor 1 nearly as before (rat 32/0/4, goblin 40/1/6, skeleton warrior 62/10/10, archer 40/0/9); deep floors much tougher (cave spider 60/2/8, ghost 70/0/13, captain 180/10/16, bone golem 520/16/34, Queen 920/8/19).
  - Ch II (tuned to the level ~14 hero, real save: 308 HP, 12.5 armor, ~18 per hit): scarab 45/6/9, jackal 130/4/19, vulture 120/2/18, cobra 170/4/28, scorpion 200/10/24, sand spirit 200/0/30, cursed skeleton 240/8/32, crawler 280/12/34, mummy 360/14/38, giant scorpion 650/20/50, Mummy Priest 4200/22/65, Giant Snake 5200/26/75. XP raised with them. Sandworm (code-defined) untouched.
  - NOTE: DesertBuilder / ExpeditionBuilder write enemy stats too — re-running them resets these; run the rebalance pass after.
- BalanceTests still guard Ch I winnability (values sit near the limits); new `Chapter2_OpensHard_AndEasesAsTheHeroLevels` (lv14 scorpion 15–45% HP, two jackals 35–90%, lv22 scorpion <12%). Tests 105/105.

## Batch 14 (2026-10-19) — Sunscar map always for sale, shows every place
- `StockEntry.always` (ShopDefinition): placed first on every refresh, never cut by the shelf size, doesn't disturb the other random rolls. Pell's `item_sunscar_map` entry set to always (asset + DesertBuilder `Always(...)`). Test `AlwaysStockedItem_IsOnTheShelfEveryRefresh_EvenWhenTheShelfIsFull`.
- `DesertMap`: marks every POI — visited bright, unvisited faded with "?" (quests still need you to go there).
- SunwellCutscene end: hint that Pell sells the map if you don't have one. Tests 106/106.

## Batch 15 (2026-10-19) — wool wrap on the neck, camp kit tent, both expensive
- `Editor/CampGearPass.cs` ("Ashvale/Apply Camp Gear (wrap on the neck, camp kit tent)", run): item_wool_wrap → Armor, slot Amulet, coldProtection 0.5, not travel gear, value 160 (~400 g); item_camp_kit value 380 (~950 g), new descriptions. DesertBuilder matches.
- `Desert/CampTent.cs` (+ FireFlicker.cs): using the camp kit from the bag in the open desert (not village, no enemy within 18 m) pitches one tent (moves an old one); ServicePoint "tent" → ServiceWindow "Camp": sleep until dawn/dusk (HeroRest.SleepInTent: safe, restores, autosaves, `MarkCampCheckpoint`), cook, pack up.
- GameSession: `Camp` (saved hasCamp/campX..Z), `villageExitAtCamp` (saved). Death outside Sunwell: camp checkpoint → `ArriveCampRespawn` at the sleeping spot (tent stays a checkpoint); otherwise Sunwell as before. Entering the village or packing up clears the camp checkpoint.
- TravelKitGate (coast road) now requires the camp kit. Tests 106/106; play-verified wrap 0→0.5 night protection, pitch/sleep to dawn/die → wake at tent with reset gold.

## Batch 16 (2026-10-19) — Temple of the Sun climbable, creatures jump down
- BUG: the temple's front steps were buried inside the 2 m platform (a 2 m wall, agent climb is 0.75) → nobody could climb up; scorpions on top were stranded.
- `Editor/TempleStairsPass.cs` ("Ashvale/Fix Temple Stairs (walkable + jump-down links)", run; DesertBuilder now calls `TempleStairsPass.Build`): two flights of 8 × 25 cm solid steps (sand → platform, platform → terrace), 31 one-way NavMeshLinks (platform edges → sand, terrace sides → platform; none by the stone heads), temple_exit spawn moved to z-25, desert NavMesh re-baked (Scenes/Desert/NavMesh-Desert.asset), Desert scene saved.
- Verified: path sand → temple doors complete; hero walked up to (205, 4.1, 148); a scorpion on the platform dropped to the sand and chased the hero. Tests 106/106.
- Follow-up (same day): user still couldn't climb past the first flight — click-to-move raycasts only the Ground layer and the temple pieces were on Wall, so clicks fell through to the sand under the platform. Platform, Terrace and all 16 steps are now on Ground (TempleStairsPass + DesertBuilder). Verified with camera-ray clicks: sand → platform → terrace doors. Rule: anything the hero walks on must be on the Ground layer.

## Batch 17 (2026-10-19)
- Quest map page (Chapter I / II flowcharts + ledgers) published as an artifact.
- Level up no longer refills HP/mana. Chapter II quest rank points are banked as "pending" (QuestLog.PendingRankPoints, saved) for a future guild.
- Wearing warm gear (wool wrap) by day: heat rises fast + warning. TemperatureVignette: red/blue screen edges by body temperature (from |temp| 0.45).
- Skills tab: Q/W/E/R buttons removed; spell list is a scroll view that grows with learned spells (drag onto the 4 slots).
- Camp kit: using it turns the kit into the tent (kit leaves the bag); only one tent; "Pack up" returns the kit. Pell no longer sells it; Elder Oshane gives it (dialogue node camp_kit, flag ch2_kit_given) once all 9 Sunwell quests are turned in.
- Return Home objectives now tick: ch2_outfit_ready (checked every 2 s at the coast-road sign) and ch3_departure.
- New Face slot (WornSlot.Face / EquipSlot.Face appended): sand veil and goggles are worn there. Goggles work only worn: storm fog factor 0.3 and dust 25 %; storm fog now never hides the hero (fog starts past the camera distance).
- Durability: desert clothes have 0 armor and low durability (robe 40, hat 30, boots 40, wrap 35, veil 30, goggles 40); all gear vanishes at 0. Mage gear (role Mage) wears by mana: each worn piece loses its full durability per 4000 mana spent (HeroConfig.magicWearManaLife).
- WornGearVisuals: helmet/hat, face, chest/robe, gloves, boots, neck items shown on the hero (shapes fitted to measured Kenney body).
- Temple: stronger mummies/cursed skeletons/sand spirits; Mummy Priest scale 4.6, mummy look (bandages, sun crown, halo), skills Bandage Toss (pull + stun), Sand Slam (ring stun 2.8 s), sand orbs. Giant Scorpion: tail lunge + venom pool. Cursed skeletons: volley + backstep. Tomb Warden mini-boss on temple floor 2 (flag temple_warden_dead). Sun Hall decor around the boss. EnemySkillSet framework (AI/EnemySkillSet.cs).
- Temple spells (skill kinds Meteor, Drain, Lance appended): Fireball II, Chain Lightning II, Meteor, Life Drain, Frost Lance; tomes in 5 sun-sealed chests (floor 1: 1, floor 2: 2, floor 3: 2; flags temple_tome_0..4).
- Icons: new restyled game-icons glyphs for desert robe, veil, Sunscar map, fur-lined boots, Frost Nova / Holy Light books, 5 tomes + 5 skill icons (credited).
- Title screen circles Sunwell when the save is in Chapter II; subtitle and save location chapter-aware.
- Passes: SunwellGearPass, TempleSunPass (both run). Tests 106/106. Save unchanged vs user_backup_batch17.

## Batch 18 (2026-10-19)
- Story order enforced at runtime (Quests/QuestFlow.cs + DialogueRunner.QuestGate): a quest starts only when its `requires` is turned in and `requiresFlag` set. Ch I: Trust → First Descent → Bones → Traveller's Request → Breathing Wall → Queen; romance after Bones (now side). Ch II: Find Shelter → Lay of the Land → Tracks → Temple → Mummy Priest (auto) → Well Road → Weeping Canyon → Serpent Below (auto) → Elder's camp kit → Return Home (started by the kit). Pelts/Antivenom side after Lay of the Land.
- Flag objectives already reached count when a quest starts; Mummy Priest / Serpent / Find Shelter hand themselves in. Early-kill hand-in lines for Yara/Elder (temple) and Talo (canyon).
- Sun-priest's Rope (item_sunpriest_rope, quest item) drops from the Mummy Priest; the canyon "Way Down" Doorway needs it once (flag canyon_rope_tied), rope stays tied there (CanyonRope).
- Save migration (GameSession.MigrateStory): pre-batch-17 temple_cleared is reset once (flag temple_boss_v2); saves already in the canyon get canyon_rope_tied.
- Round survival gauges (UI/RoundGauge.cs, HudIcons/hud_*.png) with % under them; HP/MP/SP stay bars.
- Music: new synth kinds TitleDesert, DesertDay, DesertNight, Temple, Canyon, DesertBoss (hijaz scale); title plays the saved chapter's theme.
- Quest map artifact redrawn vertically with larger text.
- Pass: QuestFlowPass (run). Tests 106/106. User save unchanged.
- HOTFIX (19:55): the Sunwell title background let DesertManager autosave the fresh, empty rig while "Load game" was starting (the new hero stands in the village) — the save was overwritten with a level-1 game. Fixed: TitleScene.Active blocks saving (SaveBlockedReason) and stops DesertManager/DesertSpawner behind the title. User save restored from user_backup_batch17 (asd, Lv 14); the broken file kept as broken_level1_save_1948.json. Load from title verified: Lv 14, save untouched.
- Fixes (20:30): Scroll of Teleportation read in the temple/canyon now lands in Sunwell (ArriveScrollSunwell), not Ashvale. User save (taken to Town by that bug, day 17) moved back to the Sunwell spot in place (scene + position edited; backups user_backup_batch18_teleport / _batch18b). Temple floor 3: a round Sun Hall of radius 10 cells is carved round the priest (TempleFeatures.CarveHall). Body temperature: recovering / crossing back toward neutral is slow outside the village (~85 s from -0.65), Sunwell itself always settles to comfortable (no more freezing at the pool at night). Mana regen halved (0.5 + 0.05/Int), Mesa always stocks 5-10 mana potions, fatigue 720 → 600 s.

## Batch 19 (sandworm, spells, gear, maps, economy)
- **Sandworm:** the opening worm gives up when the hero gets within 88 m of Sunwell (`SandwormFight.Escape`, flag `sandworm_escaped`; the chapter goes on as if it was killed). Anywhere else it keeps hunting. After the opening, `DesertManager.Worms` can send a roaming worm out in the open desert: 8% every 40 s, and 55% every 20 s after leaving the village while the escaped worm is still alive. Never near the village, a place of interest or the camp. A roaming worm turns back near Sunwell (`Sandworm.Retreat`, BossEvent "gone") or when left 140 m behind. The first worm ever killed gives the full reward (600 XP, 250 gold, water, 3 teeth). Later kills (flags `sandworm_kill_2..`) give 600/(n+2) XP, 10–25 gold and Sandworm Teeth.
- **Spells:** a new `SpellStyle` field on SkillDefinition (appended) controls how each spell looks:
  - Fireball II: Twin (a second flame spirals around it).
  - Inferno: Lob (white-blue spectral fire arcs high and lands in BlueWildfire).
  - Chain Lightning II: WhiteArc.
  - Storm Chain: SkyStrike (bolts from the sky).
  - Glacial Burst: ShardRing.
  - Radiance: SunPillar.
  - Life Drain: Shadow. `VFX/ShadowThread`, an alpha-blended black smoke thread.

  Exploding projectiles now fly to the exact cursor point. Area radii are ×1.35. Heals are weaker: Holy Light 18 and Radiance 33, both on a 16 s cooldown; Life Drain heals 30% with a 5 s cooldown.
- **Gear:**
  - Clothes wear ×0.12 from hits (`HeroConfig.clothWearFactor`).
  - `magicWearManaLife` is 12000.
  - Energy (fatigue) runs out in 420 s.
  - Non-draggable slots never start a drag (`IInitializePotentialDrag`), so a slightly shaky click on worn gear still unequips it. A drag dropped back on its own slot counts as a click.
- **Maps:**
  - The Map of the Sunscar and the Hollow map go in the off hand (a rolled-scroll visual).
  - `UI/Minimap` shows a round minimap bottom-right while one is held: the Sunscar with its places, or explored cells underground. It turns with the camera.
  - The Tab desert map also turns with the camera, with a gold N.
- **World:**
  - The Far Oasis has a stone-ringed pool with reeds.
  - The Coast Road Sign moved to the north gate (6.5, 51): 4.6× scale, banners, lamps and a light.
  - The temple name no longer sticks after a quick exit: DungeonManager hides its ScreenPrompt in OnDestroy.
- **Quests / end:**
  - The Return Home outfit objective shows a to-do list (`TravelKitGate.Checklist`: each clothing piece, goggles, kit, bag, water x/6, food x/6).
  - Setting off on the coast road shows a Chapter II statistics card (`StoryScreen.ShowChapterTwoEnding`; gallery entry 9). The Chapter II baseline is saved in StatisticsData (ch2Set...).
  - Gold earned is now actually counted (`Inventory.GoldAdded`; restores don't count).
- **Economy (Editor/Batch19Pass, run):**
  - Monster gold ×0.25; bosses 50–140; chests 40–110.
  - Material drop chances ×1.35.
  - New materials: Sandworm Tooth, Grave Linen (mummy), Crawler Chitin, Vulture Feather, Spirit Dust.
  - Spell books 350–2200; books sell for a quarter of the usual rate.
  - Key gear is expensive: camp kit 1200, goggles 420, wool wrap 480, bags 220–560.
  - Weights ×1.3–2 by category (base weight remembered in the asset importer's userData).
  - Carry limit 20 + 2/Str.
- Tests 106/106. Gallery play-test: oasis, minimap, rotated map, roaming worm sent away at the village, later-kill reward, escape, quest to-do list, ending card, temple quick exit. Saves unchanged.
- Pending: the user will describe the chapter ending (worms attack the village).

## Batch 20 (Chapter II story beats and the finale)
- **Director:** `Desert/Chapter2Story` is polled from DesertManager.Update.
  - Beats play when no cutscene, dialogue or fight is running, 1.2 s after things settle. Only the newest unplayed beat plays.
  - Land turned in → `StormRollsIn` (flag `ch2_beat_storm`). Mummy Priest → `Tremor(false)`. Serpent → `Tremor(true)`, with a worm rising in the haze.
  - It also keeps `ch2_outfit_but_kit` set (the checklist minus the tent), which ticks the first Return Home objective.
- **Storm season** (`DesertClimate.UpdateSeason`): from Land turned in until `chapter2_done`.
  - Haze 0.55 all the time. Gusts last 45–90 s every 2.5–5.5 min: Storm=true, more monsters, slow without goggles, 2 dmg every 3 s without goggles.
  - 12% chance of a calm day.
  - In Sunwell the air is clear (fog ×0.42, no dust), and `StormWall` (a ring of huge dust billows at village radius + 34) hides the horizon.
  - `DesertClimate.CinematicStorm` lets cutscenes force the weather; Cutscene.Restore clears it.
- **Elder (Editor/Batch20Pass, run):**
  - Node `camp_kit` (after the Serpent): she lists the outfit, then sets `ch2_crossing_told` and starts Return Home. No kit yet.
  - Node `siege_start` (needs the ready flag, Return Home active, siege not done): sets `ch2_siege_go`.
  - Return Home objectives: ready flag / `ch2_siege_done` / `ch3_departure`.
- **Siege** (`VillageSiege` + `SandMound`):
  - Real NPCs are hidden. The Elder is an actor at (0, 25.5) with a Chest prop; the hero stands at (0.5, 19.5). The camera zooms out to 30.
  - Intro cutscene `SiegeOpening` the first time; `SiegeAgain` (the hero gets up: "Not yet... Again!") after every failure.
  - 30 s and 8 waves (~12 mounds) from 21–26 m away at 3.3–4.3 m/s. HP = max(45, (AttackDamage + 6·SpellPower)·2.4).
  - The first hit from the hero turns a mound toward the hero; it strikes with a dodgeable circle. If a mound reaches the Elder, a 1.1 s warning circle shows, then it bites. Three bites and she falls.
  - Hero death → `VillageSiege.HandleDeath` (revive, restart the stand). Music `MusicKind.Siege` (appended, plus `Crossing`).
  - Saving is blocked during the siege and finale and after `chapter2_done`. The last save is the village autosave from before the siege.
- **Finale (chained by `Chapter2Story.FinaleNext`):**
  - `SunwellFalls`: the Elder brings the tent, the farewell, the run through the north gate with worms bursting. The kit is given if missing.
  - `CrossingMontage`: DAY ONE noon, NIGHT ONE camp, DAY TWO storm, NIGHT TWO spiders, DAY THREE dawn.
  - `HarborReveal`: the hero climbs the north dune wall (z ≈ 313); `PortBuilder` builds a sand slope, beach, sea, 3 piers, 5 ships, 9 houses, a tavern and a lighthouse past z = 320. Title card.
  - Then flags `chapter2_done` and `ch3_departure`, and the Chapter II statistics card (Quit to title; "Back to the gallery" in the gallery).
- **Gallery:** "Chapter II: storm and quakes" and "Chapter II: the fall of Sunwell" (playable siege plus finale). They replaced the bare ending-screen entry.
- **Dev:** `Editor/Dev/ShotBurst` (`Start(prefix, every, count)` for play-mode screenshot bursts; `AutoDefend(true)` kills mounds for testing).
- Tests 106/106. The whole fall was played through in the gallery: the fail → retry intro, the win, the finale, the card. Saves unchanged.
- **Open:** the Chapter III name.

## Batch 20b (gallery by chapter, worms off the roofs)
- **Cutscene Gallery:**
  - Opens on a chapter page (CHAPTER I · 7 scenes, CHAPTER II · 11 scenes). Picking a chapter shows its scenes in a scrolling list (`UIScroll`), with "Play all in order" (that chapter only) and "Back to chapters". The "Girl" toggle is gone.
  - Chapter II plays cutscenes only, never gameplay: Waking, Finding Sunwell, Storm, Tremor, Great quake, The worms come, Back on your feet, Sunwell falls, Three days of sand, The harbour, Ending screen.
  - The siege scenes stage their own Elder actor and hide the real villagers. `Chapter2Story.FinaleNext` does nothing in the gallery, so finale scenes don't chain and no kit is given.
- **Worms on roofs fixed:**
  - Sand mounds keep the plaza height (no navmesh snapping) and come only from the open south, east and west side, never through the Great House.
  - Decorative worms in the siege burst 52–62 m out, past the wall.
  - Cutscene worms use `Chapter2Story.FlatGround` plus `Sandworm.Emerge(..., exact: true)`.
  - The escape-run burst moved out of the Great House.
- Tests 106/106, saves unchanged.

## Batch 21 (the siege is a minute of real destruction)
- **Siege:** 60 s (`VillageSiege.Seconds`), 4 Elder hearts, 16 waves (~27 mounds) that grow toward the end. The timer shows m:ss. Lines changed to "A minute, child".
- **New `Desert/SiegeChaos`**, created by the siege; `Begin` at the start of each stand, `Stop` when it ends, `ResetAll` on retry or destroy. While running:
  - **Every 1.6–2.8 s** a worm rears on open ground beside a target and smashes it. Targets are Sunwell Village children, except the Great House and plaza:
    - Houses and Kiva shudder, throw adobe chunks (Rigidbody cubes), then cave in: sink by 55% of their height, lean 6–14°, squash to 35%, leave rubble, and their colliders are turned off.
    - Palms snap and fall from the base.
    - Wall segments burst.
    - Stalls, totems, braziers and crops topple.
  - **Villagers:** 14 panicking actors with NavMeshAgents run between random plaza points, freezing and flailing now and then. Every 2.8–4.5 s the ground boils under one and a worm swallows them (flung into the jaws). More run out every third victim.
  - **The hero is hunted too:** every 5–7.5 s a hunter mound (`SandMound.HuntHero`) comes for the hero, mostly when they're away from the Elder. A collapsing house or falling tree near the hero hits for 18% / 10% of max HP.
  - Screams throughout. The pool is off limits for runners and meals.
- **Ruins after a win:** they stay for the finale cutscenes; a retry resets the village.
- Gallery-tested a full minute with auto-defend. Tests 106/106, saves unchanged.

## Batch 22 (worms hunt the villagers, boss skills sized to the bosses, snake skills)
- **Siege intro (`SiegeOpening`):** Kesh stands beside the Elder ("Let me help you lift that, Elder—"). The sand boils, the hero turns, and a worm swallows him whole (`SunscarScene.Eaten`: flung up into the jaws, gulp, nothing left). The Elder cries "KESH!". `Taken` uses `Eaten` too.
- **`SiegeChaos`:** the worms hunt the villagers.
  - Up to 3 hunts at once, a new one every 1.2–2.4 s. A dark mound races (7–9 m/s) after a chosen villager, following them.
  - Within 2.2 m a 0.45–0.65 s circle opens under where they stand. If they're still inside, they're flung into the jaws and swallowed (no corpse). If they ran out, the jaws snap on air.
  - Villagers see the mound coming (7–13 m, depending on each one's random "wits"), break sideways and sprint; the slow-witted react late.
  - Buildings now fall every 3.2–4.8 s.
  - **Freeze fix:** `Panic` now always yields a frame per loop (a far threat spun forever and froze Unity during testing).
- **Mummy Priest skills scale with `Definition.scale` (4.6):**
  - Bandage: 20 m long, 3 m strip, catch radius matched to the strip, line thickness and hand height scaled.
  - Slam: 10.5 m ring with a ~2 s warning; he leaps 1.6 m and three rings of sand bursts race out to the edge, with camera shake.
  - Orbs: from his hand height, 1.5 m projectiles, 28 m range.
- **New `SnakeSkills` (enemy_giant_snake, scale 3.4):**
  - STRIKE: rears back, then lunges along a 14 m line with a poisoned bite; it stays stuck for 0.6 s.
  - TAIL SWEEP: 8 m ring, 1.15 s warning, knockback plus 1 s stun.
  - VENOM RAIN: 5–7 arcing globs that leave poison pools of 2.7 m.
  - COIL (under half HP): three rings of venom geysers.
  - Cooldowns get shorter when it's hurt.
- Verified after the Unity restart: the siege runs a full minute without freezing (worms chase and swallow villagers, the village is ruined, the finale plays in the ruins); tests 106/106; saves unchanged. Boss skills compile but have not been fought.

## Batch 23 (boss test scenes)
- **Folders:** `Scenes/Tests/` holds the CutsceneGallery (moved, both chapters; Build Settings path updated), `Tests/Chapter 1/Test - Spider Queen` (level 12), and in `Tests/Chapter 2`: `Test - Mummy Priest (Temple boss)` (22), `Test - Giant Snake (Canyon boss)` (26), `Test - Siege of Sunwell (protect the Elder)` (26). Built by `Editor/TestScenesBuilder` ("Ashvale/Build Test Scenes").
- **`Cinematics/BossTest`** (one per scene; `fight`, `heroLevel` and `godMode` set in the Inspector):
  - On Play it creates the rig and travels to the fight: Hollow floor 5, the temple's or canyon's last floor (reset `temple_cleared` / `canyon_cleared`), or the Desert plus `VillageSiege.Begin`. The boss floor's `cleared` and `killed` are reset every try.
  - The hero gets the level (spellsword attributes), 10 health and 10 mana potions, the Blue Flame Rune (Queen test), and Fireball II, Frost Lance, Life Drain and Meteor on Q W E R. The hero is placed 13–14 m from the boss.
  - OnGUI panel: Restart fight, God mode, Full heal, Level ±5, Quit to title. Death → revived in place after 2 s (`BossTest.HandleDeath`, after the siege's own handler).
- **`CutsceneGallery.Testing`** (gallery or BossTest) now guards saving, the incident travel, StoryDirector, `Chapter2Story` Tick and FinaleNext, and the finale kit.
- **Mummy Priest sun disc:** it was a huge white bloom blob covering the screen; now 0.95 size with a warm 0.55 emission.
- **Checked in play:** all four test scenes load and fight (Priest slam/rings, Snake sweep/geysers, Queen phases, siege timer). Tests 106/106, saves unchanged.
- **Bridge gotcha:** `device_commit_files` can write a STALE copy when the same stagedPath is reused (BossTest, local_md5 hit this). Use a fresh staging dir per commit and verify with md5 (combined hash ee49accbb8a6 matched after this batch).

## Batch 24 — temple boss combo, poison snake, siege worms eat villagers (2026-10-20)
- **Mummy Priest:** bandage speed 30 → 75. A bandage hit (50 necrotic, 2.4 s stun) pulls the hero in and chains straight into the sand slam (telegraph 80% of normal; slam cooldown reset to 13 s). Damage up: attack 46 → 72 (`enemy_mummy_priest`), slam 38 → 70, orbs 42 (speed 15).
- **Giant Snake:** the tail sweep now poisons too (`poisonPerSecond` from the definition, 5 s), so every canyon boss skill is poisonous.
- **Siege:** `SandMound` gets `PreyNear/Devour/Release` hooks. Mounds still head for the Elder, but any villager within 4.5 m on the way is claimed, lunged at (1.4× speed) and eaten instantly (`SiegeChaos.VillagerNear/DevourNow/ReleaseVillager`). One life, no corpses. `ResetAll` also clears leftover worms and hunting mounds (a worm had stayed in the retry intro).
- **Test scene sound:** checked in play. The AudioListener is on Main Camera, AudioDirector is present, music and ambience play; the volume comes from settings (0.44). If it's silent, check the Game view "Mute Audio" toggle.
- Verified in play: bandage → pull → slam combo; villagers eaten on the way, Elder fail → retry intro. Tests 106/106; saves unchanged.

## Batch 25 — Giant Snake test fought alone (2026-10-20)
- `BossTest.Update`: in the Giant Snake test, every 0.5 s any enemy other than the boss (`BossBar.Expedition`) is removed, so canyon mobs never join the fight (also after Restart). Verified in play: only "The Giant Snake" left on the floor, no console errors.

## Batch 26 — big mana pool, temperature edges only at 95% (2026-10-20)
- **Mana:** `HeroConfig` formulas manaBase 35 → 100, manaPerIntelligence 5 → 15, manaPerLevel 3 → 8 (≈3× the pool; level 1 = 175, the boss-test level-26 hero 248 → 712). Regen unchanged (0.5 + 0.05/Int), so a long fight drains it and potions refill it. Minor Mana Potion restores 30 → 50. Code defaults in `StatFormulas` untouched (unit test keeps the old numbers).
- **Temperature vignette:** `TemperatureVignette.ShowFrom = 0.95`: nothing below 95% heat/cold, then it fades in at 60%→100% strength and pulses.
- Tests 106/106; saves unchanged.

## Batch 27 — one poison, snake phases, temple test alone, quick slots (2026-10-20)
- **Poison never stacks** (`StatusEffects`): there is only ever one poison; a new poisoned hit refreshes its duration (a stronger one replaces a weaker one). It now ticks once a second for its per-second amount (was a "1" every few frames, which looked like many poisons).
- **Giant Snake phases** (`SnakeSkills.Phase`): 1 above 2/3 health — just chases and bites; 2 below 2/3 — strike + tail sweep (roar, shake, warning line); 3 below 1/3 — everything faster: coil and venom rain too.
- **Boss tests:** the Mummy Priest test also clears every other enemy (like the snake test).
- **Quick slots** (keys 1 / 2, rebindable: `GameAction.QuickSlot1/2` appended, defaults Digit1/Digit2): `HeroInventory` links an item kind to each slot (defaults: minor health / minor mana potion) and uses one from the bags (`UseQuick`). Only consumables (potions, food, water) can be linked. Inventory window: QUICK slots right of the bag slots (drag an item onto one, click uses it, right click clears it), showing how many are left. HUD: the same two slots beside the skill bar. Disabled while a dialogue is open (digits answer there). Saved in `InventoryData.quick` (new field; missing in old saves → defaults).
- Verified in play: Temple and Snake tests have only the boss; quick 1/2 drank a potion each (10 → 9); poison ×3 = a single poison; phase 2 snake strikes and sweeps. Tests 106/106; saves unchanged.

## Batch 28 — the crossing montage (2026-10-20)
- `CrossingMontage`: the "DAY ONE / NIGHT ONE / ..." captions are gone (the light shows day and night); a short pause stands in for each.
- Both night camps now have the Elder's tent (the real camp-tent look, `CampTent.BuildModel(root, withFire)`, also used by `CampTent.Spawn`) pitched beyond the fire, opening towards it. The night-one camera sits higher so the dune doesn't hide the camp.
- Fix: each shot's walk and camera coroutines are stopped before the next shot (the day-one walk used to drag the hero away from the night-one fire; shots overlapped). Hero placed on the terrain at the camps.
- Checked in the gallery (Three days of sand). Saves unchanged.

## Batch 29 — every worm has a head, Sunwell falls for real, no cheat speed in cutscenes (2026-10-20)
- **Headless worms:** the small worm a sand mound rears up when it bites (`SandMound.Jaws`) was four plain spheres. It now gets the great worm's maw (`Sandworm.AddMaw`: lips, throat, two rings of teeth; shared materials).
- **Sunwell Falls cutscene** (`SunwellFalls`), using the siege's wreckage (`SiegeChaos.Current`, or its own in the gallery, destroyed after so the village stands again; `Harmless` = rubble doesn't hurt the hero):
  - during the farewell, worms keep rearing up on the skyline behind the two of them and buildings cave in (`Horizon()`, `SiegeChaos.RampageToward`);
  - the hero runs round the east end of the Great House, stops and turns: seven worms burst out all round it and it caves in (`SiegeChaos.FallOfTheGreatHouse(7)`; the Great House is kept out of the stand's own rampages);
  - out of the north gate, one last look back from just outside the wall (the storm thins for it): twelve worms rampaging through Sunwell, the last buildings coming down. "...Goodbye, Sunwell."
- **Ctrl+Shift+F / F10 explorer cheat:** the 3× speed is off whenever a cutscene runs (`Hero` checks `Cutscene.Active`).
- Checked in play (siege test bite-worm, gallery "Sunwell falls"). Tests 106/106; saves unchanged.

## Batch 30 — escape route inside the wall, a plain walk on day two (2026-10-20)
- `SunwellFalls`: the old route (round the Great House) cut through the village wall twice (confirmed with linecasts against the wall colliders). New route: plaza → (22,24) → stop at the Great House's east end (21,36) → between house and wall (19,41.6) → (8,44.4) → the north gap (2,50) → outside (-1,58). Sphere-cast (r 0.45) clear on every leg.
- `CrossingMontage` day two: the sand "puffs" (spell-burst sparkles and rings around the walking hero) are gone; he just walks into the storm. The night-two sword fight with the spiders stays as it was.
- Saves unchanged.

## Batch 31 — the hero wears his own clothes in cutscenes (2026-10-20)
- `StoryScene.HeroActor` (every story cutscene's hero) now also dresses the actor in the player's worn hat/helmet, face gear, chest, gloves, boots and neck item (`WornGearVisuals.Dress`), besides weapon and off-hand.
- `TravelOutfit` (true for Sunwell Falls, the Crossing montage and the Harbour): the full desert outfit, whatever is worn — sun hat, sand goggles (or the veil if worn), desert robe, fur-lined boots, wool wrap; gloves stay the player's.
- Checked in the gallery (Three days of sand). Saves unchanged.

## Batch 32 — the outfit goes on before the siege, and stays on (2026-10-20)
- **Elder Oshane checks the outfit is worn:** the "Return Home" checklist (`TravelKitGate.Checklist`, which drives `Chapter2Story.ReadyFlag`) now needs the desert robe, sun hat, wool wrap and fur-lined boots actually worn plus goggles on the face (the old "or the same protection from other clothes" shortcut is gone; the veil line is dropped since the face holds the goggles). Plus bag, water and food as before. Only then does she send you for the tent and the siege starts.
- `dlg_oshane`: new entry node `not_ready_yet` (index 1: Return Home active, not ready, siege not done): "Not yet, child. Out there you'll have no time to dress, so come to me already in it…". `siege_start` and `camp_kit` lines reworded (no veil; "put it on").
- **Gear locked during the siege** (`HeroInventory.GearIsLocked` = `VillageSiege.Active`): Equip, Unequip, wearing / taking off / dropping a bag → "No time to change clothes now — the worms are coming! Only food, water and potions." Consumables still work.
- Siege test scene: the hero is put in the full outfit before the stand (`BossTest.DesertOutfit`, `HeroInventory.WearNow`). `SiegeOpening` and `SiegeAgain` cutscenes also show the hero in the desert outfit.
- Verified in play (siege test): outfit worn, unequip refused, checklist ticks. Tests 106/106; saves unchanged.

## Batch 33 — Chapter I: the orb grows, every shop looks like itself (2026-10-20)
- **New cutscene `OrbGrowsCutscene`** (`StoryCutscenes.cs`, id `orb_grows`, flag `orb_grows_seen`): handing in "Deeper" (`q_main_deeper`) → the hero steps out of the Guild door into the square, the ground trembles, he turns to the Hollow path, the orb tears with violet lightning and swells from stage-1 to stage-2 size (`SkyOrb.GrowRate` slowed for the shot; `SkyOrb.StageRadius`), close-up: "It's bigger. It's growing..." / "The deeper we dig into the Hollow, the hungrier it gets." Finish puts the hero back and then checks for the rune scene (`StoryDirector.CheckAfterCutscene`), which used to play straight off the "Deeper" hand-in. Gallery: Chapter I "The orb grows".
- **Town interiors** — new editor pass `Editor/TownInteriorsPass.cs` (menu Ashvale / Furnish Town Interiors; runs on the saved Town.unity, idempotent). Already run; Town.unity is saved with it (backup of the old scene in `Temp/backup_b33/Town.unity`).
  - The Blacksmith, Alchemist and General Trader are rebuilt **13 m deep** (were 9; door wall still on the market road at x = −20.5, centre x −27), facades re-tiled through `TownDresser.DressShell` (extracted from `DressBuildings`), wall/floor tiling kept, counter across the middle (shop in front, workshop/storeroom behind), keeper spots behind the counter, `smith_anvil` at the anvil. 6 trees/scatter cleared from the new footprint.
  - Each room has its own panelling colours and a matching rug: Blacksmith soot + iron (stone forge with glowing coals, hood and flue, bellows, anvil on a stump with a hot blade, quench barrel, grindstone, tool rack, sword/spear rack, shields, armour stand, barrel of blades, crate of ingots); Alchemist violet + gold (bookshelves, enchanting table with a glowing rune circle, floating book and crystals, green bubbling cauldron, three shelves of coloured bottles, drying herbs, skull, crystals, mortar, candles); Trader green + brass (crate stacks, barrels, sacks of grain, chest, shelves of pots/jars/cloth, rolled rugs, display table with coins, chest and lantern, scales on the counter, green and red banners); Inn red-brown (bottle shelf and kegs behind the bar, mugs, chairs, a third table with benches, hearth rug, pot over the fire, real stair steps, hanging lanterns, banners, menu board); Guild navy + gold (blue runner, notices pinned on the board, banners and a crest with crossed swords, Spider Queen trophy, map table, shields and spears, ledger bookcase, candle ring, desk candles and ledger).
  - A sign over each shop door outside (anvil and hammer / green flask / coin sack).
  - Wall-side decor hides with its wall while the hero is inside (`BuildingInterior.walls`), so nothing blocks the camera. All keeper/guest spots reachable on the NavMesh (checked).
- Tests 106/106; saves unchanged.

## Batch 34 — shops close when you walk off, the orb grows from nothing, calmer Sunwell scenes (2026-10-20)
- **Shop / service windows** opened by *talking* to a keeper (no counter `ServicePoint`) now close once you walk 4 m from where you opened them (`ShopWindow.openedAt`, same in `ServiceWindow`); counters work as before.
- **Chapter I orb (`SkyOrb`)**: radius by stage 0 / 0.22 (head-sized) / 0.5 / 0.95 / **2.1 after the Spider Queen** (new `Stage4` = `queen_dead`). No lightning or violet sparks until the teleport incident: removed from "The orb appears" (now a tight shot of a small black ball) and "The orb grows" (a slow, close swell 0.22 → 0.5). The incident starts it at stage-3 size and swells it to full while it crackles. Teleport: every villager taken flashes white light where they stood; {love} gets a full-screen white flash; the hero's vanishing goes straight to white.
- **Chapter II village scenes, no sparkles**: sand-coloured bursts used the "magic" sparkle effect (sand is saturated enough to pass as magic). `SpellVfx.Burst` now treats warm earth tones as dust — sand puffs, rubble, worm bursts are plain dust clouds everywhere.
- **The storm rolls in / quakes**: `DesertClimate.CinematicWall` shows a dense, churning band of sand (`StormWall` close variant, radius ~53–60 m, the village wall is at 47) — a few metres past Sunwell's walls everything is lost in the storm. The big quake's worm rises at the edge of it (visible).
- **Quakes**: stronger camera shake; one winged totem (the "cross") rocks and crashes down in the plaza shot (`Tremor.TopplesTotem`, the one in view; stood back up after the scene).
- **Sunscroll of Return** (`item_scroll_teleport_desert`, orange, 150 g): the Chapter II teleport scroll (same rules: by a calm campfire in the temple/canyon → Sunwell). Pell's trader always has 1–2; Mesa's healer 70 %.
- Checked in the gallery: orb appears, storm rolls in, small tremor, great quake. Tests 106/106; saves unchanged.

## Batch 35 — living sandworms, the Queen's teleport circle (2026-10-20)
- **Sandworm body (`Sandworm.cs`)**: two ways of moving, blended into each other:
  - *path mode* — the head follows a path through the sand and every segment rides `Spacing` (1.3 m) behind the next, so the body pours out of the hole after the head and the tail follows it down. `Breach(from, to, apex, speed)`: out in a great parabola and back in (a bite at the top); `RiseAt`: up out of a hole into the reared pose; `DiveForward(dir)`: head first, forward and down in an arc, the rest following. Buried segments hide; the hit capsule wraps what's above the sand.
  - *pose mode* (reared up, `SetRise`): a wave running up the body, a slow heave and sway, segments breathing; jaws that open, splay their teeth and snap shut every few seconds (`AnimateMouth`, `Snap`).
  - `Emerge(at, faceTo, stay)` (cutscenes, siege rampages, swallowing villagers): rise, live, then plunge forward toward `faceTo` (onto the house / the victim).
- **Boss fight**: burst-out and dives use the new movement (dives forward over you or off to the side). From SPIT on, 45 % / 60 % (FRENZY) of the time it **breaches over you** instead: a red strip along the arc, a circle where the head comes down (35 dmg where it breaks out, 50 where it lands); hittable while the body is out.
- **Cutscenes / siege**: `WormBurst` now breaches in an arc (horizon worms, worms coming at Sunwell, the run through the village); new `WormRear` for rearing up (swallowing someone in the air, the shape in the storm); the last look at Sunwell is two-thirds arcs, one-third rearing; the siege's distant worms arc along the outside of the wall.
- **The Queen's death**: the Blue Flame Rune's floor circle no longer appears when the rune is used (`SpellVfx.BlueWildfire(..., withCircle:false)`, only that play — the effect is pooled). In the death scene, after the ceiling comes down, the circle burns open under the hero seen wide from above (cyan, growing to 7.5 m), close-up line, then back out wide: it spins faster and faster and turns violet, a column of light, a full white flash.
- Checked in play: the worms come (gallery), a phase-2 sandworm fight (no errors), the Queen's death (gallery). Tests 106/106; saves unchanged.

## Batch 36 (2026-10-21): Chapter III step 1 (Saltreach: arrival, town, survival)

**Flow**
- After the crossing, `Chapter2Story.NextSoon(2)` sets the chapter-end flags and shows the Chapter II ending card. The card now has a "Continue to Chapter III" button (when Coast.unity is in the build) that calls `GameSession.BeginChapter3`. That:
  - sets `chapter3_started`;
  - keeps only `q_ch3*` quests;
  - packs up a pitched tent into the bag;
  - tops water up to 60%;
  - travels to `Coast` with arrival `chapter3`.
- `HarborReveal` is no longer used, and the gallery's "The harbour" entry was removed.
- `CoastManager` (Coast/) handles the first arrival (flag `ch3_arrived`):
  - places the hero on the dune crest;
  - plays `Cinematics/SaltreachReveal`: hopeful lines while climbing, the music cuts at the crest, the ruined bay (wrecks, the lighthouse, the town), "...What happened here?", then the CHAPTER III / Saltreach title;
  - starts quest `q_ch3_saltreach` "Salt and Silence" and saves.

  The reveal moves the clock to 15:30 if the arrival time is between 16:30 and 9:00.
- Other `CoastManager` jobs:
  - loads, the `coast_respawn` arrival, and the `gallery_coast` spawn;
  - the tent in the town hall;
  - in the square: thirst doesn't drain, regen ×4, and walking in autosaves (90 s cooldown);
  - flags `ch3_waterskin` / `ch3_rod` when carried, and auto-completes the quest.
- Death in Coast loads the last save. The `villageExit` snapshot is cleared at the chapter start.
- `GameSession.Mark(flag)` is a new helper: it sets the flag once and passes it to the quest log.

**Survival**
- `HeroDesertNeeds.ThirstOnly` (set by CoastManager): no temperature; water drains at half the desert rate (1200 s full → empty); no drain while `Sheltered` (in the square). `TemperatureMatters` hides the HUD temperature gauge.
- New `ItemDefinition` fields:
  - `refillable`: charges = durability; drinking costs 1; never removed; refilled by any `WaterSource` via `HeroInventory.RefillDrinks`; no repair, no repair price.
  - `refuelLight`: lantern oil, consumed through `HeroInventory.Refuel` (the carried light, or the emptiest lantern in the bag).
  - `cooksInto`: `HeroRest.CookAll` cooks every kind; the service label is now "Cook raw food".
  - `rainHat`, `rainCoat`, `fishingRod`.
- `ItemInstance.Refill(amount)`.
- `WaterSource` in Coast only gives water and refills (flag `ch3_filled_skin`).
- `HeroLight` burns lantern fuel at night in Coast.
- `CampTent.Pitch` in Coast works only inside the town hall (flag `ch3_tent`); the tent texts differ there.
- New service `ServicePoint.SquareFire` ("The Old Fire", cooking).

**Fishing** (`Coast/FishingSpot`, `Coast/FishingGame`)
- Needs a rod in the bag.
- Sequence: cast; wait 2.5–8 s with fake nibbles (striking early scares the fish); the bobber dips (strike with click or Space within 0.6–1 s); then the reel bar. Holding pushes the green zone right and releasing lets it drift left; the fish darts about. Catch progress +0.28/s inside the zone and −0.22/s outside.
- Right-click or Esc stops; taking damage drops the line.
- Catch tables:
  - Pier: herring, mackerel, eel (night or rain only), pearl.
  - Deep (rowboat later): mackerel, cod, eel, pearl.
- Flag `ch3_caught`.

**Weather** (`Coast/CoastWeather`)
- Rolled from the seed for every day segment (6–20) and night segment (20–6): rain 28%, overcast 30%. The first segment is always clear.
- Rain lasts 30–75% of a segment, or the rest of the night (45% of night rains).
- Effects:
  - `DayNightLighting.Overcast` (new: dimmer, greyer sun, sky and ambient);
  - `StormFog` with the new `StormColor` (grey sea rain); a rain hat cuts the fog to 30%;
  - `RainSlow` ×0.72 unless wearing a raincoat or under a roof (`Hero` multiplies it into speed);
  - rain streak and splash particles around the hero.
- `CoastWeather.Downpour` (strength > 0.6) is ready for the fishmen. `Forced` is used by cutscenes.

**Audio**
- `MusicKind` CoastDay, CoastNight and TitleCoast (slow A-minor pads, lonely line with long rests).
- `AmbienceKind` Sea (swells and gulls), SeaNight (creaks and knocks) and Rain.
- `AudioDirector` has a Coast branch.
- The title screen shows Saltreach (`TitleScene.SaveInChapter3`, `LoadCoast`) with TitleCoast music.
- LoadingScreen "SALTREACH"; save line "Saltreach"; `WorldStash.KeepsPiles` covers Coast.

**New items** (`Editor/CoastBuilder.cs`, "Ashvale/Build Coast Data"; icons from game-icons, credited)

| Group | Items |
|---|---|
| Survival | `item_refill_waterskin` (5 drinks), `item_fishing_rod`, `item_lantern_oil` (+50%), `item_storm_lantern` (off-hand, 100 fuel / 420 s, range 14) |
| Fish (raw → cooked) | herring, mackerel, cod, eel (cooked eel also restores stamina) |
| Finds and food | `item_pearl`, `item_salted_fish`, `item_ship_biscuit`, `item_red_apple` |
| Gear with its own looks | `item_sou_wester` (rainHat), `item_oilskin_coat` (rainCoat), `item_sea_boots` (+4% move), `item_harbourmaster_cap` (+1 Str +1 Int), `item_coral_charm` (+2 Int +20 mana), `item_pearl_ring` (+2 Dex +2% crit), `item_harpoon` (2H, 20 dmg, reach 2.6), `item_boathook` (2H, reach 2.4), `item_sailors_cutlass` (13 dmg / 0.8 s), `item_anchor_shield` (5 armour) |

The gear looks are new cases in `WornGearVisuals` and `HeldGear`.

**Water spells** (new `SpellStyle` values Tide, Whirlpool, Geyser, Riptide; `VFX/WaterVfx.cs` adds Splash, Geyser, Whirlpool and Wave). All four are Water element, with tomes and skill icons:

| Spell | Kind | Effect |
|---|---|---|
| `skill_tide_bolt` | Projectile | Splash burst radius 1.8, knockback 5 |
| `skill_whirlpool` | Nova | Pulls enemies in 1.6 m, slow 0.55 for 3 s |
| `skill_geyser` | Meteor kind | Ground bubbles 0.9 s, then a column of water; stun 1.4 s |
| `skill_riptide` | Lance | A wave rolls along the line; slow |

`Projectile` adds splashes for Water damage.

**Scene** (`Editor/CoastBuilder.Scene.cs`, "Ashvale/Build Coast Scene" → `Scenes/Coast.unity`, added to Build Settings)
- Terrain 520×360 m: dune crest about 17 m at z −118; the town slopes up to the south; the sea is north of the quay at z 52, with a NavMeshModifierVolume so nobody walks in it.
- Terrain layers: sand, cobble, grass, rock, dirt. Terrain layers live in `Materials/Coast`; the scene's assets are in `Scenes/Coast`.
- Layout lives in `Coast/SaltreachMap` (square, town hall, fountain, fire, wake spot, dune, lighthouse, chapel, cove, piers, wrecks).
- The square: walls with a south and an east gate; fountain (`WaterSource`); fire pit (SquareFire with a light); the town hall, a walk-in shell with table, benches, notice board and a tent spot.
- Houses:
  - About 40 houses: harbour row and two old-town rows. Roughly 60% are walk-in `BuildingInterior` shells dressed with Kenney tiles in a weathered tint; the rest are boarded up.
  - Special buildings: Fisherman's Hut, Chandlery, Harbour Office.
  - 2 warehouses (chained doors) and 2 cranes.
- Quay: dead lamp posts and clutter.
- 3 piers made of Blender pieces: west and east are full with end ladders; the middle one is broken. Each has invisible rails, a walk collider and a fishing spot, plus one fishing spot on the quay.
- Wrecks A/B and a bow, the moored QuayShip (message for now), and a rowboat.
- The breakwater leads to the lighthouse (door barred, with a hint).
- Sea chapel (doors sanded shut), cemetery with open graves, west cliffs, the cove with a flooded cave and a washed-up chest.
- `Coast/SaltStash` finds (flag `stash_<id>`), 20 in total. They include: the gate satchel (waterskin), the hut (rod and boathook), the chandlery (lantern, oil, sou'wester), the harbour office (cap, anchor shield, Tide Bolt), and houses (food, sea boots, oilskin coat, cutlass, harpoon, coral charm, pearl ring, Whirlpool/Riptide/Geyser).
- Nights: moon 0.035, ambient 0.012; the lamps are out.
- Verified: NavMesh paths from the dune reach every place and stash.

**Blender models**: 17 `Art/Saltreach/SR_*.fbx`, modelled by script, approved by the user. Source: `Blender/Saltreach_props.blend`; previews in `Blender/previews`.

**Gallery**: Chapter III page with "The last dune" (index 18). Chapter II ending is index 17.

**Checks**: compiles; 106/106 EditMode tests; reveal played in the gallery; waterskin, fountain refill, cooking, tent, rain, night lantern, the fishing start and all four spells checked in play; saves unchanged.

**Next**: fishmen (kinds, sleepers, night town, stronger in rain), notes and journal, the keeper (trade: rain gear, bait, oil; quests), the rowboat, two-storey interiors, the ship level.
- **User save moved to Chapter III (2026-10-21)**: the user finished Chapter II. Backup first: `persistentDataPath/user_backup_before_ch3`. The save was then converted:
  - scene set to `Coast`;
  - flags added: `chapter2_done`, `ch3_departure`, `ch2_outfit_ready`, `chapter3_started`;
  - village-exit and dungeon-entry snapshots cleared, no camp, only `q_ch3*` quests kept (none yet).

  Continue now opens Saltreach and plays the last-dune reveal, then the first quest and autosave. The converted copy is in `user_ch3_converted`; it was restored after the test run.
- **Dune moved to the town (2026-10-21)**: the user couldn't find the town from the old crest, 118 m out.
  - The crest is now at (3, ~12, −64), right above the old town's top lane: a 20 m climb down leads straight into the streets, with the square straight ahead. A dirt track is painted down the dune.
  - New `NavMeshModifierVolume`s mark the edge of the world: behind the crest (z < −66.5) and the far shore ends (|x| > 230).
  - Fix: all volumes must be on the Ground layer, because the surface ignores volumes outside its layer mask. Because of this the sea had been walkable before; it isn't now.
  - `CoastManager` puts loads from past the crest back on it, so the user's save (on the old crest) loads on the new one.
  - All 30 places and stashes are reachable from the crest; 106/106 tests pass.
- **Camp kit in Saltreach (2026-10-21)**:
  - Right-clicking the camp kit in the bag no longer drops it: it pitches the tent where you stand. The kit can never be dropped.
  - In Coast the tent can be pitched anywhere inside the walled square (`SaltreachMap.InSquare`), not just the town hall. Sleeping in it restores fatigue and saves.
  - Texts updated. The quest objective text changed in CoastBuilder; it needs "Ashvale/Build Coast Data" to be re-run.
  - Verified after Unity came back: compiles; 106/106 tests pass; the quest data was rebuilt. In play: right-click outside the square is refused and the kit stays; inside the square the tent is pitched and the kit is gone; sleeping restores fatigue (0.2 → 0).
- **Pacing (2026-10-21)**:
  - Rain is possible only after `q_ch3_saltreach` is turned in (`CoastWeather.RainUnlocked`); overcast skies are still rolled. Fishmen will follow the same rule and crawl out of the water at night (design doc updated).
  - The square's fire pit has been removed: cooking happens at the tent. The quest text is now "Cook it at your camp fire (pitch the tent in the square)".
  - Data and scene rebuilt; 106/106 tests pass.
- **Saltreach houses rebuilt: big, furnished, enterable (2026-10-21)**: every building can be entered; each household has its own interior.
  - Layout (`Editor/CoastBuilder.Houses.cs`, `PlanTown`): four streets of houses (rows z 32 / 13 / −7 / −27), two quay warehouses, the fisherman's hut. Pinned trades: office, smokehouse, chandlery, tavern ("The Drowned Gull"), baker, doctor, school, captain, carpenter, cooper, boarding house. The rest are fisher / netmaker / family / widow / poor / sailor / clerk homes.
  - Architecture: front and back rooms with an inner doorway. 24 houses have an upstairs (1.7 m wide stairs, stairwell rail, landing, one or two bedrooms). 9 have a stone cellar (hatch with steps in the back room). Ground is levelled and dug out under each house.
  - Furniture (`CoastBuilder.Furniture.cs`): about 40 piece types, a recipe per household and room, then a filler pass of the household's odds and ends. Every wall piece keeps a clear step in front of it. Walkways are reserved: door → inner doorway, stair foot, landing, bedroom aisles, hatch. Pieces are primitive stand-ins for now; a Blender model at `Art/Saltreach/Furniture/<name>.fbx` replaces them automatically on the next build.
  - Searching: 440 search spots (chests, pantries, wardrobes, desks, crates…). Each opens the loot window with "Take all" (`SaltStash` is now a container `Corpse`). Taken items are remembered in flags `stash_<id>_<n>` / `_g` / `stash_<id>`. Old stash ids are kept. The special finds (cutlass, pearl ring, coral charm, 3 water tomes, harpoon, oilskin coat, sea boots…) sit in specific households.
  - After the NavMesh bake, `PruneStashes` turns any spot the hero can't walk to into plain furniture; special finds are never pruned.
  - `HouseLevels` (new): inside a house it hides the floors above the hero, the roof, and inner walls between the camera and the hero. Furniture, inner walls and cellars are not drawn while the hero is outside.
  - Checks: `CoastChecks.Build()` → upper 24/24, cellar 9/9, stashes 440/440 reachable from the dune. Play-tested in the gallery: loot window and Take all (flags set); upstairs and cellar views; ~105–118 fps in the editor (about 25k renderers, mostly furniture stand-ins); compiles; 106/106 tests; saves untouched.
  - Next: Blender furniture kit (waiting on the Blender connection), then fishmen.
- **Saltreach fixes and the coast day (2026-10-21)**:
  - Clicking in two-storey houses: a hidden floor's colliders switch off with it, so a click on the ground floor no longer lands on the invisible upper floor. Search spots only respond on the hero's own floor (`HouseLevels.picks`). Verified with raycasts in play.
  - Loot cut drastically: every cabinet and chest can be searched, but about two thirds are empty. The rest hold one item (count 1) or 1–8 coins. Count: 583 spots, 371 empty.
  - `SaltStash.Lifeline`: every first look into a chest counts. With no rod owned, the n-th has an n/10 chance of a fishing rod (certain by the 10th). The storm lantern works the same way, certain by the 8th. Lanterns are also rare finds in fisher homes, warehouses and the chandlery. Special finds boxed in by furniture move to a reachable spot in the same house.
  - A torch or lantern now goes in the off-hand alongside a two-handed weapon (Ember Staff + torch verified). A shield still displaces it (`Equipment.Equip` / `DisplacedCount`).
  - `CoastTime` (new): day 06:00–18:00 (fast sunrise), dusk 18:00–01:12 (dark grey-blue gloom, shapes visible), night 01:12–06:00 (pitch black). `DayNightLighting.pitchBlackNights` is on in Coast only; the hero's light comes on at dusk. Fishman hooks `FishmanTide` / `FishmanPower` are ready for later (design doc updated).
  - Rope: the sun-priest's rope is used up at the canyon (`Doorway.PassKey`). In the user's save the rope was removed from the bag; the backup is `user_backup_batch37`. The save parses fine.
  - 106/106 tests pass; Coast reachability 582/582 spots, 24 upstairs, 9 cellars.
- **Fishing pull reworked (2026-10-21)**: after the strike, the old hold-to-reel bar is replaced by a fast-click pull: 5 clicks (or Space presses) within any one second, with 4 s before the fish shakes loose. Each fish can have its own count later (`Catch.taps`, default 5). Each click tugs the rod. Once landed, the fish (a stand-in model, scaled for the camera) leaps out of the water in an arc into the hero's hands, flaps there for a moment, then goes into the bag (or onto the ground if the bag is full). Verified in play: 3 clicks/s fails ("Too slow"); fast clicking catches (mackerel into the bag, `ch3_caught` set). 106/106 tests pass.
- **Rod and lantern counters, keepsakes, save fix (2026-10-21)**:
  - `SaltStash.Lifeline` is now fixed instead of random. Counting first looks into chests, the **10th always holds a fishing rod** and the **20th a storm lantern** (`RodAt` / `LanternAt`). If the hero doesn't own one yet, a later chest offers it again, but only while no opened chest still holds an untaken one. Verified on a fresh run: rod at 10, lantern at 20, once each.
  - **Quest items become keepsakes after their chapter**: `ItemDefinition.IsBoundQuestItem` plus the table `questChapters`. Chapter 1: dungeon key, blue flame rune, flour sack, Garrick's token, letter of reference. Chapter 2: star chart, sun-priest's rope. `GameSession.Chapter` comes from `chapter1_done` / `chapter2_done`. Drop, storage and the bag check use the new property; the tooltip says "Keepsake (no longer needed)". Verified: the key can't be dropped in Ch1 but can in Ch2+; the rope can be dropped only in Ch3. New Ch3 story items must be added to the table.
  - User save: the extra camp kit was removed from the bag (the tent pitched in the square stays). Backup: `user_backup_batch38`.
  - 106/106 tests pass.
- **Save overwritten by a direct Town play (2026-10-21 13:14) — restored and prevented**:
  - Pressing Play in `Town.unity` spawned a fresh new-game rig (`GameSession.Bootstrap`), and its autosave replaced the user's Chapter III save with a 4.5 KB Town save.
  - Restored from `.bak` (the 12:58 version: rod and lantern, no extra camp kit, no rope). The overwritten file is kept in `overwritten_by_town_test_1314/`; a copy of the restored save is in `user_backup_batch39`.
  - Fix: `GameSession.StartedInScene` is set when the rig comes from `Bootstrap` (Play started in any game scene, not the title). `SaveBlockedReason` then refuses every save, autosaves included. Loading the title screen clears the flag. Verified: Play in Town gives `SaveGame()` = false and the save file is untouched.
- **Lantern and oil rework, waterskin, fish icons (2026-10-21)**:
  - Lantern oil stacks to 100. One flask is one minute of light. The storm lantern holds 30 minutes (`burnSeconds` 1800). Left-clicking oil pours as many flasks as the lantern has room for (`HeroInventory.Refuel`); verified 3 → 30 min using 27 flasks.
  - `ItemDefinition.IsOilLamp` (a light that burns oil and isn't a torch). While held in the off-hand it is lit and burning day or night, anywhere (`HeroLight`). Empty, it goes dark but is never destroyed. Torches are unchanged (lit when dark).
  - Clicking the lantern in the off-hand slot sets it down (`HeroLight.SetDownLantern`): a `GroundLantern` outside the dungeon, `PlacedLight` inside. It keeps burning its own oil there. Clicking it puts it straight back in the off-hand (`HeroInventory.HoldLantern`). Ground lanterns are saved with the scene's piles (title `@lantern`) and never expire like sacks. Verified in play.
  - `SaltStash` lifeline: the 5th search always gives a sailor's waterskin (`item_refill_waterskin`) if the hero has none; rod at 10, lantern at 20. Verified.
  - Icons: raw herring is now a single fish (cropped from double-fish) and smoked mackerel a single hanging fish. Script: scratchpad `ch3icons/onefish.py`.
  - Coast data rebuilt; 106/106 tests pass; user save untouched.
- **Clickable stairs, the new lighthouse, the keeper (2026-10-21)**:
  - `StairWay` (new): click a staircase and you go up from below or down from above. House and cellar stairs get a click box (Interactable layer; `HouseLevels` codes 23 / 12 = clickable on either of the two floors). The NavMesh walks the hero up. Verified in the tavern, both ways.
  - **Lighthouse** (`CoastBuilder.Lighthouse.cs`, replaces the small model and the barred door): a round white tower with a red band, about 12.4 m across, on a rock apron at the end of the breakwater. Four storeys: the hall (door to the breakwater), the oil store, the log room, and the lamp room (stone sill, glass all round, iron posts, outside gallery, red dome).
  - A spiral staircase of 72 steps runs along the wall. Clicking it walks the hero to the foot, then climbs the whole thing in one go (scripted, about 11 s at 7 m/s) and drops him back on the NavMesh at the top. Clicking it again comes all the way down.
  - The lamp room's floor is a NavMesh island: there is no way for anything to walk up there, which is why fishmen never reach it.
  - `TowerLevels` (new): inside the tower, floors above the hero and the camera-side half of the wall are hidden. Floor surfaces and stair clicks only work on the hero's floor.
  - `LighthouseLamp`: the great lamp (point light, range 42) and a slow sweeping beam (spot, range 140), lit from dusk to sunrise. (The later quest "fill it with oil and light it to light the town" is still to come; the user will say when.)
  - **The keeper, Tobias Wren** (`npc_keeper`, `dlg_keeper`; the scene now has its own `NpcSpawner`): asleep in his bed through the day (06–18) with a floating "z Z z" over him. He doesn't talk; clicking him shows "Zzz... He doesn't stir."
    - At 18:00 he sits up, climbs out of bed and goes to the window, then potters about all night between the window, his bookcases (reads, book in hand), the stove, the log desk, his armchair (reads) and the lamp (`NpcSpot.roam`, `reads`, `stay`, `lieAt`, `sleepMessage`; `NpcBrain` `LieDown` / `WakeUp` / `Roam`).
    - Dialogue: first meeting, then about Saltreach (the violet night), why the fishmen never come up, and why he stays.
  - The lamp room is furnished: bed and dresser, kitchen (stove, pantry, round table), work corner (log desk and chair), two bookcases, armchair on a rug by the west window, sea chest, coat rack. The lower floors hold oil barrels and crates in the hall and store, and a desk, bookcases and a chest in the log room.
  - Coast rebuilt: 582/582 search spots, 24 upstairs and 9 cellars reachable; the lighthouse hall is reachable from the town; every keeper spot is connected on the lamp-room island. 106/106 tests pass.
- **Lantern clicks, fountain choice, empty waterskin, survivor quest (2026-10-21)**:
  - Clicking the lantern in the off-hand slot is a normal unequip again (back to the bag).
  - Holding a lantern, a left-click on walkable ground (`GameInput.SelectPressed`, previously unused in the world) sends the hero there and sets it down (`HeroLight.HandlePlacing` / `SetDownLanternAt`). If the spot can't be reached, it goes down where the walk ends. A right-click (move or target) cancels. Right-clicking the set-down lantern picks it straight back into the off-hand. Verified by driving the same code path; simulated mouse input doesn't reach an unfocused Game view.
  - Coast fountains and wells now open a window (`ServicePoint.Fountain` in `ServiceWindow`): **Drink** (greyed out if not thirsty) or **Fill your waterskin(s)** (greyed out if they're full or you have none). `WaterSource.DrinkHere` / `FillHere`. The desert pool is unchanged.
  - The sailor's waterskin from the 5th chest now comes **empty** (fill it at the fountain straight away). Verified 0/5 → 5/5 through the window; `ch3_filled_skin` gets set.
  - New main quest **"Is Anyone Left?"** (`q_ch3_survivor`, objective Flag `met_keeper`): it starts with "Salt and Silence" on arrival, or on load for saves already in Chapter III, and completes and turns in automatically when the keeper's first line sets `met_keeper` (`CoastManager`). Verified Unavailable → Active → Complete → TurnedIn.
  - 106/106 tests pass.
- **Fishmen, the keeper's quests, gates, death at night, regen caps (2026-10-21)**:
  - Caps: mana regen at most 4/s, health 5/s, stamina 15/s (`StatFormulas`, clamped in `CharacterStats.Recompute`). Skill cooldowns are at least 0.5 s (`SkillCaster`). Verified with INT 75: 4/s.
  - Autosave on arriving in the town square (20 s throttle).
  - **Square gates** (`SquareGate`, south and east): click to close or open from inside. Closed, they carve the NavMesh. The state is saved in flag `square_<id>_closed`. Verified: fishmen pile up outside the bars and the path to the fountain becomes partial.
  - **Fishmen** (`CoastBuilder.Fishmen.cs`, `FishmanTide`, `FishmanBrain`):
    - `enemy_fishman` (160 hp, 16 dmg) at dusk and `enemy_fishman_deep` (340 hp, 30 dmg) in the black hours.
    - They climb up out of the water at the quay and the cove, hunt the hero, and walk back into the sea at dawn.
    - Count: (5 + 3 × quests turned in) × tide, ×1.6 in rain, at most 24. Stats +20% per quest, +25% in rain.
    - Skills (lunge, brine slam) only when Blackness > 0.5.
    - While "The Tide Comes In" is active in the black hours, at least 3 deep ones come out near the hero.
    - Nothing spawns until the keeper's window cutscene has been seen (or the old survive quest is done).
  - **Keeper's window cutscene** (`KeeperWindowCutscene`, "Show me what you mean." while the tide quest is Unavailable): a two-shot at the south window, then a look down to the quay. One fishman hauls itself out of the water, then three more; they shamble off and he explains. It ends by starting **"The Tide Comes In"** (`q_ch3_tide`: kill 5 fishmen and 3 deep fishmen; 80 g, 900 xp).
  - Turning it in leads to **"Thirty Fish"** (`q_ch3_fish`: Collect `item_fish_*_raw` × 30, any mix; 120 g, 800 xp). Quest collect keys now accept `*` patterns (`ItemDefinition.IdMatches`, `GameSession.BagCount`, `HeroQuests.TurnIn`). If you say "Later." he offers it again next time (`fish_ask`).
  - `CoastWeather.RainUnlocked` = Thirty Fish turned in.
  - Keeper shop `shop_keeper` "The Keeper's Stores": sou'wester and oilskin coat always, plus oil, biscuit, salted fish and a torch. He buys weapons, armour, accessories, materials, consumables and misc.
  - **Death at night**: the dusk snapshot is taken at 18:00 and cleared at dawn (`GameSession.TakeDuskSnapshot`; `CoastManager.WatchDusk`). Dying in Saltreach with a snapshot restores flags, quests, hero and clock, and the hero respawns by the fountain. Verified: a death at 21:30 came back at 18:00 and a flag set after dusk was gone.
  - **Fatigue** always builds in Saltreach (`HeroSurvival`). **Lighthouse cot** (`ServicePoint.LighthouseCot`) sleeps until dawn or dusk, only after `met_keeper` (`HeroRest.SleepInLighthouse`).
  - **Rod** is a two-handed Weapon. It works with a lantern in the off-hand (verified: weapon = rod, off-hand = storm lantern). `WaterFishing`: with the rod held, clicking water (not ground) while out on a pier, the breakwater or the rock (z > quay + 3) casts 3–15 m. Deep water is off the end of the breakwater or by the lighthouse. Fixed spots now require the rod too.
  - Verified in the gallery: the cutscene leads to Active, kills at dusk and night count 5/3, the turn-in leads to Thirty Fish, 30 mixed fish turn in and are removed, rain unlocks, the shop resolves, the cot exists, fatigue rises.
  - 106/106 tests pass; user save untouched (no gallery traces).
- **Keeper cutscene in the gallery (2026-10-21)**: "The keeper's window" added to Chapter III in `CutsceneGallery`. Indoor shots reframed: the camera is on the outside gallery looking in through the glass at the keeper and the hero, both facing the window, with a cold moonlight fill (`Window moonlight`, destroyed in Finish). Verified from the gallery with screenshots.
- **Fishmen roam, see, call each other and eat the dead (2026-10-21)**:
  - `FishmanBrain` rewritten. After climbing out they shamble (speed 1.5) between random reachable street points 8–24 m away. Never onto the piers' far ends, the breakwater or the lighthouse rock (`SaltreachMap.FishmenAvoid`: x > 125, z > 42). They don't know where the hero is.
  - **Sight**: every 0.25 s; 11 m in a ±65° cone in front, walls block it. A carried light (torch or lantern) is seen from 18 m from any side. The AI's own all-round sense is only 3.5 m (`aggroRange`). Seeing the hero calls `EnemyAI.Notice` (new) and the chase starts (relentless — they follow you to the lighthouse, but the lamp room is a NavMesh island).
  - **Pack**: hitting one alerts every idle fishman within 14 m (`packAlertRadius`, existing `OnDamaged` → `Aggro(true)`).
  - **Eating**: an idle fishman finds a fishman corpse within 26 m, walks to it and eats it in 5 s (the body shrinks, small dark bursts), then it's gone. A corpse is claimed by one eater at a time; it is let go if the eater sees the hero or leaves.
  - Hunters for the keeper's job (deep ones spawned near the hero in the black hours) wander about the hero's part of town instead (still must see him).
  - **Count** for now: at most 10 at once (13 in rain); +2 per finished quest up to that cap (was +3, cap 24). Spawn spots stop at x 125 (none by the breakwater).
  - **Loot**: no gold. Fishman: raw herring 6%, salted fish 3%, pearl 1%. Deep: raw mackerel 6%, oil 4%, pearl 2% (about 1 in 10 drops anything).
  - Verified in the gallery: they roam at 1.5 speed toward their own points; a corpse got walked to and eaten; hero 7 m behind a fishman without a light → not noticed, turned to face him → chase; with a torch, noticed from 15 m behind. The keeper's first conversation offers "Let's do business." (trade).
- **The lamp, the night in town, the walk home, the ship (2026-10-21)**:
  - Fishman XP 40 → 110, deep 95 → 240. Count: (6 + 2 × quests done) × tide, ceiling 8 + 3 × quests done (+4 in rain); the frenzied nights add 10 more, all hunting the keeper. Quest texts no longer say "pitch black".
  - **First rain**: the dawn after Thirty Fish is handed in, lasting 15 h (`CoastWeather.ScheduleFirstRain`, stored as a number flag `ch3_first_rain_day#N`; `StoryFlags.Number/SetNumber` new). Rolled weather only after that.
  - **Sleep**: tent and lighthouse cot offer only the next change of light (night → until dawn, day → until dusk; `HeroRest.IsNightHour`). In Saltreach the tent can't be packed up.
  - **Statistics**: "Deepest floor" removed from the pause menu and the Chapter I card, and no longer tracked (the save field stays for old saves).
  - **Quest 4a "Mending the Light"** (`q_ch3_lamp_parts`, after Thirty Fish, keeper node `lamp_idea`): five Chapter III quest items in five houses (new uniques, all reachable): prism (captain's house), brass burner (smokehouse), chimney (chandlery), silvered reflector (harbour office), clockwork (warehouse). Turn-in → **LampRepairCutscene** → **4b "Oil for the Lamp"** (`q_ch3_lamp_oil`, 20 lantern oil) → **LampLitCutscene** sets `ch3_lamp_lit`.
  - **LighthouseLamp**: until mended only a dim glow; mended: from dusk to sunrise a glow, a wash of light on the sea, a visible beam cone + halo, sweeping the sea only (-100°…135° from north, never over the town).
  - **Quest 5 "Shore Leave"** (`q_ch3_shore_leave`): agreed at night; at 06:00 Tobias (`KeeperEscort`, `NpcBrain.Direct`) walks down the spiral (`StairWay.CarryUp`) and all day to the camp by the tent (speed = path left ÷ time to 17:24, ≈0.55 m/s), opening shut square gates on his way. He has 650 HP and a health bar. **Camp night**: full moon (`DayNightLighting.FullMoon`, blue instead of black) and sea fog (`SeaFog`); `Chapter3Story.Frenzy`: +10 fishmen, all hunting him (`EnemyAI.AltTarget`, new). Shut out, they batter a closed gate open (`SquareGate`, about 22 s). **FullMoonCutscene** at 01:12: fog, a ghost ship (the same model, ghost materials, torn sails) gliding past; his hunch about full moons. Dawn → quest done.
  - **Quest 6 "The Long Way Home"** (`q_ch3_way_home`): the next day at 15:36 (wherever the hero is) → coast checkpoint → **KeeperHomewardCutscene**; he hurries home (about 30 m short at dusk, then tired); safe the moment he sets foot on the stair. If he (or the hero) dies → `GameSession.RewindCoast` back to the checkpoint and the cutscene replays. Verified.
  - **The ship** (`RescueShip`, the Kittiwake): the dawn after he's home → **ShipArrivesCutscene**; moored at the west quay (centre −100, 1, 62.2, bow west; old quay wreck hidden), its own NavMesh + a link from the gangway to the quay (walkable deck, cabins, quarterdeck, forecastle, all verified). Crew of ten (`npc_crew_*`, `CoastBuilder.Ship.cs`): ashore 06:36–16:30 wandering the town, the cook and the ship's girl stay aboard; from 16:30 all back aboard, the captain waits at the gangway foot. Hero aboard after 16:30 → save → **SailAwayCutscene** (Tobias waves from the gallery) → a "Chapter III · to be continued — The Kittiwake, five days across" card → title. Late: they wait another day (gangway up at night). Quest `q_ch3_passage`. Dialogue everywhere says the crossing to Port Vell takes **five days** — the voyage is still Chapter III (the user will give its story).
  - **The ship model** (Blender, `Assets/Models/RescueShip/RescueShip.fbx`, source `..\Blender\RescueShip.blend`, ~53k tris): 84 m three-master; hull with copper, wales, ochre band, painted ports, channels; forecastle and quarterdeck; stern windows, quarter galleries, lanterns, rudder; bowsprit, jib boom, figurehead, catheads + anchors; masts with tops, yards, three sail sets (furled/set/torn), shrouds with ratlines, stays; deck gear (capstan, hatches, boat, 8+2 guns, barrels, crates, fife and pin rails, wheel, binnacle, skylight, flag, belfry, windlass); cabins: captain's (desk, bed, table, bookcases, globe, sideboard, rug, map), mate's, chart room, crew berth (bunks, hammocks), galley (stove). `ShipRig` sets colliders by name, hides the deck above (and the rig, and people on it) while the hero is in a cabin, adds lamps.
  - All six cutscenes are in the gallery (Chapter III). 106/106 tests; user save untouched.
- **Fishing, rain, no gold, the sketch map (2026-10-21)**:
  - **Fished-out spots**: every catch adds load to a 10 m cell; the wait for a bite is ×(1 + 0.7 × load), recovering one catch per 45 s; at load 3 a hint ("the fish here are getting wary").
  - **Hooked fishman**: once the fishmen are about, 20% of bites are a fishman (harder pull, 6 taps). Landed, it climbs up the line onto the pier and attacks at once — even by day it fights until dead (`FishmanBrain.Hooked`, `FishmanTide.SpawnHooked`). Lost: "the line snaps". Verified by day.
  - **Junk**: Old Boot, Green Bottle, Rusty Tin, Tangled Net, Driftwood (~17% of normal bites; small Misc items Tobias buys). They don't count as a caught fish.
  - **Rain**: without a rain hat the fog closes to a few metres past the hero and everything dims (`DayNightLighting.RainBlind`; fog ~13–28 m vs ~21 m to the hero); twice as many raindrops; without a raincoat you walk at 55% (was 72%).
  - **Chapter III quests give XP only** (all `Rw(0, xp)`).
  - **Tobias's Sketch Map** (`item_saltreach_sketch`, bound to Chapter III): given with "Mending the Light" (also handed over once to saves already on that quest). Tab in Saltreach or left-click it in the bag: `UI.SketchMap` draws the real town in pencil on old paper (coast, quay, piers, breakwater, lighthouse, the square, the town hall, chapel, every house), the five houses circled in red ink with labels; a searched one is crossed out "(got it)"; a red mark for you.
  - 106/106 tests pass.
- **Fishmen by day, the map turns (2026-10-21)**:
  - **Stragglers**: at every dawn (also right after sleeping through the night, and on arriving/loading by day) some fishmen stay in the town (`FishmanTide.PlaceLurkers`): 1 + 1.7 × quests done (max 16), in cellars (40%), upstairs (35%) or in the shade just off a house wall (25%), never near the hero. Sometimes (25% + 7% per quest, max 70%) a pack of 4–6 waits in one cellar. They stand where they are by day (`FishmanBrain.Lurker`), see with the same cone and don't go back to the sea; at dusk they join the others. Inside a house they're hidden while you're on another floor of it (the floors are hidden too). Fishmen (and the AI's short all-round sense) can no longer see through floors (height difference > 2.2 / 2.6 m). Verified: a pack of 5 in the baker's cellar, attacking when the hero came down.
  - **Nights**: (6 + 3 × quests done) at full tide, ceiling 8 + 4 × quests done (+4 rain, +10 on the frenzied nights): by the last quest about 30 at once.
  - **Sketch map**: turns with the camera (Z / X) and is centred on you — a red arrow pointing the way you face in a pulsing ring; labels stay upright, the north arrow turns with the paper.
  - 106/106 tests pass.

## 2026-10-21 — Homeward loop fix, sleep stops for Tobias, skills in the square
- Bug: after the camp night the player slept into dusk; the homeward trigger fired at 18:00 in the dark, the frenzy killed Tobias/hero, each rewind returned to that 18:00 checkpoint → cutscene loop.
- Fix (Chapter3Story.DriveBeats): if the homeward beat fires later than HomewardHour+0.25 or before dawn, the clock goes back to 15:36 of that day ("Tobias shakes you awake") before the checkpoint is taken. Existing bad saves heal on the next rewind.
- Chapter3Story.WakeForHomeward: on the stay-day, tent and lighthouse cot offer "Sleep until Tobias sets off" (wake 15:30) instead of sleeping to dusk.
- SkillAssignPanel: skills can be assigned in the Saltreach square / town hall (counts as "in town").
- Tests 106/106.

## 2026-10-22 — Playtest fixes batch (Saltreach)
- Interactions need the same floor (|dy| < 2.4, stairs exempt): no picking items up through a floor.
- Enemies: melee, skills and windups need |dy| < 2.2 (EnemyAI.VerticalReach) — no hits through lighthouse floors.
- Lighthouse (TowerLevels): NPCs, enemies, bodies, unlisted props and name plates above the hero's floor hidden; TowerLevels.HeroInside counts as a roof (no rain inside).
- Enemy health bars only for visible enemies chasing the hero.
- Fishmen: daytime rain brings them (35% tide); growth per quest 1/1.5 (was 3/4); lurkers 1+1.3×done max 12. A fishman killed mid-climb now dies properly (EnemyAI.OnEnable death check).
- Full moon (camp night): fishmen spawn "Frenzied" (60% HP, 1.6× dmg, 1.3× speed, blue tint, glowing eyes); bodies sink away in 7 s. Full-moon cutscene plays as the moon rises (dusk), not at 01:12.
- Tobias: Damageable.Friendly (click never attacks him); NpcBrain.BusyMessage while he walks (no talking); no sleep from his outbound walk through the camp night and on the way home (Chapter3Story.NoSleep), energy floor 50% then (HeroSurvival.FatigueCap); outbound walk always in rain (CoastWeather.StoryRain).
- Death respawn: full HP/mana, food/energy/water 50% (GameSession.WakeAfterDeath).
- Skills can be changed anywhere in Saltreach.
- Sunset: last 20% of daylight gold→orange→red, afterglow 0.9 h into dusk (clear sky only).
- Sketch map: static layer prewarmed over frames; open 417 ms → 34 ms first / 3 ms after.
- Tent/cot: one-row sleep picker 2/4/6/8 h or until dawn/dusk/Tobias; naps restore energy/HP/mana by hours/8.
- Tests 106/106.

## 2026-10-22 — The crossing (Voyage scene), the ghost ship, the kraken, end of Chapter III
- Moving sea: Shaders/Sea.shader (Ashvale/Sea: swell + chop normals, glints, fresnel, crest foam, _Flow) + World/SeaSurface (grid mesh; Flow). Coast Sea.mat switched to it; voyage sea flows past the ship.
- Ghost galleon model (Blender, approved): Assets/Models/GhostShip/GhostShip.fbx, source ..\Blender\GhostShip.blend (text ghost_lib.py). ShipRig detects it (Deco_HullRot) → own materials, green lamps. Full-moon Coast cutscene uses it (RescueShip.ghostModel).
- Kittiwake FBX re-exported with masts split (Deco_Masts_/Sails_*_/Deco_Rigging_ Fore/Main/Mizzen, pivot at mast foot); ShipRig groups them (Mast("Main")), sail sets are lists. Both ship FBX now Read/Write (runtime NavMesh in builds).
- SailAway → Travel to Voyage (GameSession.VoyageScene "Voyage", ArriveVoyage). Builder: Ashvale/Build Voyage (Editor/VoyageBuilder.cs): data (items, 8 quests, 10 voyage crew NPCs npc_voy_* with dialogues), Scenes/Voyage.unity, test scenes Scenes/Tests/VoyageTest_Day1/Attack/Boss/Kraken (VoyageTestStarter + hero preset Art/Resources/TestPresets/voyage_hero.json = copy of the user's save, level 32).
- Scripts/Voyage: VoyageMap (Blender-space spots), VoyageManager (ship spawn, crew, bunk "ship_bunk", wake/spray/gulls, day messages+autosave, VoyageDay = Clock.Day − ch3_voyage_day0, NoSleep from day 4 15:00), CrewMember (day posts, night watch with storm lanterns, helm lamp; fight mode: weapons, HP, casters), VoyageQuests (Galley Hands/Pim, A Charm for Nell/Jory, Bosun's Spyglass/Edda, Captain's Chart/Holt → world chart; rewards food/water/potions only), VoyageAttack (state machine Calm→Intro→Waves(6/10/8 frenzied, clock held 19.2)→Nightfall→BossIntro→Boss→KrakenIntro→Hold 60 s→Escape→Ending→Done; checkpoint at wave 1 → death rewinds to wave 1; save blocked while running), FishmanBoss (Moonbound 5200 HP, phases 66/33%, lunge/slam/roar reinforcements/charge, floor 10%), Kraken+Tentacle (8 procedural arms, telegraphed strikes, holes), ShipWreckage (breakables, splinters, holes, mainmast fall at 26 s, deck awash), PlankCrossing (NavMeshLink for fishmen; hero only in Escape), VoyageFog.
- Cinematics/VoyageCutscenes: GhostShip, BossLeap, Kraken, Sinking → StoryScreen.ShowChapterThreeEnd ("CHAPTER III · COMPLETE"). Gallery entries added (The ghost ship / The Moonbound / The kraken / She goes down).
- UI/WorldMap (Tab or the item, item_world_chart): draft world — Old Kingdom/Ashvale/Mossfang Hollow NW, the Sunscar/Sunwell S, Saltreach E coast, the Pale Sea, Port Vell/the Vellmark E; dotted course + ship by voyage day.
- Audio: Voyage / VoyageNight / VoyageBattle / Kraken music; Sea, SeaNight, SeaVoyage (gulls), Rain ambience now synthesized (were silent).
- GameSession.RewindCoast travels to the checkpoint's scene; AfterDeath handles Voyage too.
- Tests 106/106. Verified in play: day 1 deck, attack intro, waves, boss leap, kraken, hold, escape, sinking, end card.
- Audio fix: sea wash (Sea/SeaNight) scaled by AudioDirector.SeaProximity — CoastManager sets it from distance to the water (quay, west beach, breakwater; from the camera during cutscenes); gulls only in SeaVoyage (aboard).

## 2026-10-22 — Voyage polish: neon fishmen, anglerfish Moonbound, giant kraken, heel & slide, final shot
- Full-moon fishmen glow neon cyan all over: FishmanBrain.MoonGlow (shared emissive material copies per source material, strength 0.3) from Frenzied and cutscene actors.
- Moonbound = anglerfish brute (Blender, approved): Assets/Models/Anglerfish/Anglerfish.fbx (source ..\Blender\Anglerfish.blend): big head, jutting needle-tooth jaw, glowing eyes, lure on a stalk, muscular torso/arms/legs, dorsal + forearm fins. Ashvale/Build Anglerfish Visual (VoyageBuilder.BuildAnglerVisual) makes Prefabs/Resources/Visuals/AnglerVisual.prefab = OrcVisual rig with the parts on its bones (stock head hidden, sword hidden), materials in Models/Anglerfish/Materials. CharacterVisual.Tint skips AF_* parts. Boss scale FishmanBoss.Scale 3.1 (was 1.55), lure point light, bigger slam/lunge/charge radii.
- Kraken: arms 33–42 m, 3.1 m thick, 18 segments; never still (swing, breathing curl, waves running up); bases further out (two between the hulls, one beyond the galleon); strikes every 2→0.9 s on people, deck and rails; grabs up to 3 sailors in Hold (never the survivor, not when <3 alive) and drags them under.
- Kraken cutscene: the Kittiwake heels gradually to 17° over 6.5 s; the boss slides by the slope (friction until ~7°), fetches up on the rail, topples over it and falls between the hulls; a 30 m arm takes him.
- Sinking cutscene: hero (lantern-lit) and survivor at the galleon's stern rail; follow shot behind her stern, then a fixed camera as she sails off into thickening fog (DayNightLighting.StormFog/ViewDistance/Color restored after).
- Boarding waves: fallen fishmen are inert at once (no Corpse/loot, colliders + obstacles off) and sink away.
- Kraken follow-up: every tentacle blow makes the Kittiwake shudder (Kraken.Jolt: damped roll/pitch + dip, Hold/Escape only). Special move "Seize" every 16–24 s in Hold: an arm rears over the hero (purple ring, 1.9 s to get clear); if caught the hero is lifted, carried over the side and dragged under → drowns (normal death flow). Sinking cutscene: Kraken.Engulf — every arm crashes down across her deck and sinks exactly as far as she does, then on under; the ship starts going down 1.6 s after the crash.
- Kraken cutscene readability: the fall is filmed down the gap between the hulls from astern; the boss flounders waist-deep facing the camera, a 30 m arm bursts up right behind him, snatches him (held at joint 11), lifts him high kicking, then drags him under.
- Ship fix: ShipRig gives walk colliders an up-facing mesh copy (UpFacing) — the Kittiwake's forecastle stairs faced down, so the NavMesh stopped half way and a click on the forecastle sent you into the cabin below. (The bow tip past the forecastle deck gear is still its own little island.)
- "Protect the ship" rework (Hold):
  - 10 arms, each mortal: HP = 6.5 × the hero's best hit (weapon or strongest spell; ~2750 for the test hero). A Tentacle.Body (Damageable + sphere, Enemy layer) rides the arm: on the deck where it lies, else the part nearest the ship; small world-space HP bar while stuck/just hit.
  - After a strike the arm lies across the deck 8.5 s (Stuck), writhing and slowly dragging back — swords, spells and the crew (CrewMember targets stuck arms when no fishman is near) hit it. Cut down → slumps into the sea for good (inactive; later cutscenes only use living arms).
  - A blow that would kill a sailor snatches him instead (carried off and under). Never the survivor or the captain (both Spared).
  - Goal: cut down 3 (VoyageAttack.ArmsToKill). Ship HP bar via UI.BossBar.Scripted*: "The Kittiwake · tentacles cut down n/3 · 0:ss"; runs out at 40/48/54 s with 3/2/1 still to cut; all 3 down → lasts the minute.
  - Ship HP 0 (or time up without 3) → Capsize: she rolls over, everyone slides into the sea, you drown → death → checkpoint.
  - New checkpoint: BossBeaten sets ch3_kraken_begun + ch3_crew_dead bitmask and takes the coast checkpoint; a fall from there replays from the kraken cutscene (the boss going over), dead crew stay dead.
  - Minute held → AbandonCutscene (captain: she's going down, across the plank — "No. She's my ship… I'll not leave her"); captain returns to the wheel and goes down with her (seen at the helm in the sinking cutscene).
  - Survivor = random living non-captain sailor at the kraken; crosses with you. Saved for Chapter IV: number flag ch3_buddy (crew index), flags ch3_buddy_id:<npc id>, ch3_buddy_role:mage | fighter:<weapon item id>.
- Voyage QoL: "Passage Out" turns in on boarding (Chapter3Story.Mark(Boarded) also sets met_captain and turns it in; VoyageManager closes it for saves already at sea). Every voyage side quest pays food + water (spyglass +2 waterskins, charm +2 salted fish/+1 waterskin). No sleeping from day-4 15:00 (VoyageManager.HoursUntilNoSleep; bunk sleep is capped so you wake before it). Spells can be changed aboard. Traders: Old Pim (shop_voy_galley: water, biscuit, fish, bread, tonic) and Bosun Kell (shop_voy_bosun: potions, regen, cutlass/boathook/harpoon, lantern, torches, repairs) — "Let's do business." in talk; in the fight NpcBrain.TradesWhenBusy opens their shop straight away.
- Boarding fight: the plank's NavMeshLink is area 2 (Jump) and the crew's agents leave it out, and they only go for fishmen aboard the Kittiwake — they hold their own deck, the fishmen come across. No talking or trading with the crew while they fight (NpcBrain.TradesWhenBusy stays off). Crew HP doubled: captain 2400, others 1400–1600, regen 4, armor 12.
- Kraken minute v3: every sailor but the survivor (and the captain) is taken during the minute — Kraken.PlanDoomed spreads their deaths 7–52 s, an arm comes for each (purple ring, tracks him, always takes him). Strike types: smash-and-lift (55%), smash-and-lie-there (killable), grab (purple ring: takes the sailor it was sent for, else the hero if still in the ring — instant death — else lies there). Hero grabs every 13–19 s.
- AbandonCutscene: Kraken.Rampage keeps the arms smashing the deck (harmless), ship jolts, camera shakes on each blow (Kraken.Impacted). Sinking cutscene adds "It's just the two of us now."
- The hero's agent leaves the plank area out from SetTheStage (can't walk over before the captain says go; the scripted crossing still works); restored when the voyage scene ends.
- Deaths always count: GameSession.RecordDeathInSave writes the death count straight into the save file on every death (only that number), so rewinds, checkpoints, unsaveable fights and reloads keep it (not in test scenes / gallery / editor-started games).
- Ship name plates: Billboard.HiddenByShip — plates of people in a cabin show only while the hero is in that cabin (not from the deck above or the main deck).
- Tentacle HP now (hero DPS + 60) × 17 (weapon + every damaging spell on cooldown) ≈ 5170 for the test hero — cutting three down takes about 50 s.
- Clicks look through invisible helper surfaces: PlayerMovement.PickGround (RaycastNonAlloc on Ground, nearest first) skips colliders whose renderer is off or named *Hidden* (ship WalkHidden_Ramps, the 13 house "Stair Ramp"s in Saltreach, hidden floors) unless the hit is within 1 m of the hero's own height. A click on your own deck/floor near stairs no longer sends you upstairs.
- Stacking fix: ItemInstance.CanStackWith treats null and "" tags alike (items loaded from a save had "" and never stacked with newly picked-up ones — oil in a separate slot). All plain consumables (food, drink, potions, tonics; not rarity/durability items) stack to 100 (GameDatabase.ConsumableStack, enforced in GameDatabase.OnEnable; 15 assets updated); weight stays per item.
- Lighthouse floors (TowerLevels): the hero's floor changes only once standing on a floor (floorY −0.15…+0.6); on the stairs the floor you came from stays shown — up and down.
- Lighthouse spiral (StairWay scripted climb): a click above or below the hero mid-climb (|dy| > 0.6 m, via PlayerMovement.PickGround) turns them round; the climb runs over the whole foot→top list and finishes at whichever end is reached.
- Lighthouse spiral v2: a click on any visible step (StairWay.StepUnder: nearest step to the mouse ray, first along it, skipping steps on hidden floors via TowerLevels.Hides) sends the hero up if it's above them, down if below — from the floor (StairWay.HandleClick, called by PlayerMovement before other picks; walks to the foot/top via PlayerInteraction.Begin) and mid-climb (reverses or keeps going). Clicks elsewhere during a climb are ignored.
- Indoors (a house or the lighthouse), a click on a lower floor seen from above does nothing: ground hits more than 2.4 m below the hero are ignored (PlayerMovement), and interactables on another floor are ignored instead of being walked to (PlayerInteraction.InsideBuilding + SameFloor). Stairs still work (house stairs use InteractRange 500, the spiral its own step clicks).

### Only your own floor is visible (houses + lighthouse)
- `World/HouseLevels.cs`: each furniture renderer (`contents`) is sorted to a floor (cellar/ground/upper) at Start; inside, only the hero's floor's furniture draws (nothing from outside). NPCs, enemies, corpses, dropped piles, salt stashes and ground lanterns inside the house on another floor are hidden (renderers + name plates) every 0.2 s; restored on leaving.
- `World/TowerLevels.cs`: loose props now include the ground floor and show only on the hero's floor; people on any other floor (above or below) are hidden.
- Verified in Coast: netmaker house upstairs = 0 ground-floor props shown; lighthouse top = ground props hidden. Tests 106/106.

### Lighthouse: taller, quieter sea, stair clicks, walls, missing textures
- **Taller:** `SaltreachMap.LighthouseStorey = 7` (was 4.5), `LighthouseTop = 21`. `CoastBuilder.Lighthouse` uses it (door lintel fills the taller storey, windows mid-storey, steps are solid blocks of the new rise, lamp light range 52). Cutscenes up top use `SaltreachMap.LighthouseTop`; Saltreach reveal shot aims higher. Coast scene rebuilt.
- **Sea sound:** `CoastManager.HeightFade` — full volume up to 2 m, about 0.22 at the lamp room (hero only, not cutscenes).
- **Stairs:** `StairWay.StepUnder` only counts steps in front of the first real surface the ray meets (`FirstSurface`: hidden camera-side walls and hidden upper floors are looked through). Clicking into the lamp room no longer sends the hero down.
- **Walls:** `TowerLevels` hides the camera-facing wall only on the hero's own floor; the storeys below stay closed when rotating.
- **Magenta faces fix:** `TowerLevels` no longer collects renderers that start disabled (stair blockers, walk planes with no material), which the ground-floor change had made visible.
- Verified in Coast (lamp room rotated 180°, hall). Tests 106/106.

### Chapter III ending reworked: the captain calls it, the survivor runs the plank, 20 seconds for you
- **AbandonCutscene (rewritten):**
  - opens on the surviving sailor where he really is, hacking at an arm;
  - the captain, beside his wheel, calls "Abandon ship! Over the plank to the galleon — both of you, NOW!";
  - the survivor begs him to come; he refuses ("She's my ship... GO!");
  - the survivor runs his NavMesh route to the plank, jumps up, sprints across onto the galleon and shouts for you.
- **After the cutscene:** the survivor waits on the galleon's deck (`CrewMember.WaitAt`, invulnerable, faces the plank). The captain stays at the helm, and the plank opens.
- **The 20 seconds** (`VoyageAttack.EscapeSeconds`, nothing on screen):
  - the arms keep smashing the ship (it shakes) and keep attacking you (`Kraken.BeginEscape`): blows every ~1.1 s, 45% aimed at you, a grab every 6–9 s;
  - you can't be grabbed while on the plank.
- **Too late** → phase `Drowned` → **DrownedCutscene**:
  - every arm wraps the Kittiwake and drags her under with you on deck, while the survivor shouts from the galleon;
  - then the hero dies, and the checkpoint restarts from the champion going over (kraken → hold → abandon → 20 s again).
- **Across in time** → SinkingCutscene (the survivor is already at the galleon's rail beside you) → fog → chapter end.
- **Fix:** `VoyageScene.HideLive(false)` now re-shows only the NPCs it hid. Sailors already lost no longer come back after a cutscene.
- **Gallery:** "Abandon ship" and "Taken down with her"; `DebugJump(Phase.Abandon / Phase.Drowned)`.
- **Verified** in VoyageTest_Kraken:
  - the full abandon cutscene;
  - a grab during the 20 s → death → restart;
  - drown at timeout → restart;
  - crossing → sinking → chapter end.
- Tests 106/106.

### Chapter III ending fix + Chapter IV start (the ghost galleon)
- **Sinking cutscene:** the hero (and the survivor) stand at the galleon's port rail on the main deck, turned toward where the Kittiwake went down, while the ship sails off. `CharacterAnimator` now measures speed relative to the parent, so actors carried by a moving ship no longer run in place.
- **Chapter III → IV:** the end card has "Continue to Chapter IV" → `GameSession.BeginChapter4()`. It drops non-`q_ch4` quests, clears the coast checkpoint, sets the clock to 08:00 the next day and travels to the new scene `GhostShip` (`ArriveChapter4`).
- **Ghost galleon** (`Scripts/Ghost/`, built by `Editor/Chapter4Builder.cs`, menu "Ashvale/Build Chapter IV"):
  - **Ship:** stands still at the origin while the sea flows past (3.2 m/s) and wakes foam along the hull. Her green lamps are off. Sails and rigging are drawn half see-through (sails at 0.22 opacity) so they don't hide the deck.
  - **Fog:** `StormFog` view distance 22, grey-rust by day. Fog sheets drift along the deck (`DeckFog`).
  - **Light:** days are like a dusk (dim, rust-coloured sun). Nights are pitch black: ambient, sun, sky, fog colour, reflections, sea colours, the ship's emissive glow and the wake foam all go to 0 (`LateUpdate`).
  - **The hero's light:** lamps and torches the hero carries give 0.65× range and 0.85× intensity in the fog; restored on leaving.
  - **Safe deck:** `Sheltered`, regen ×2.5; thirst only, as at sea.
  - **Fishing:** `WaterFishing.AtSea` lets the hero cast from the rail; all the water counts as deep.
- **Fix — decks:** `ShipRig` also draws the up-facing copy of walk meshes. The galleon's main deck was modelled facing down, so the sea showed through it.
- **Fix — stairs:** the model's stair walk surfaces stop short of the decks above. Hidden ramps (`Hidden_Ramp`, Ground layer) now lead to the stern castle (port and starboard), the forecastle (both sides) and the poop. NavMesh paths to all three are complete.
- **The survivor** (`npc_c4_<sailor>` from the `ch3_buddy_id:` flag, default Jory):
  - fishes off the starboard rail with a rod, a line and a float (`BuddyFisher`);
  - dialogue `dlg_c4_buddy` uses the new `EffectKind.Custom` and the `DialogueActions` registry:
    - "c4_fish": 0–5 raw fish once per game day (`ch4_fish_day`);
    - "c4_rod": a spare rod if you have none;
  - sleeps 8 h a day at a different random hour each day: he is hidden in the tent, "z Z z" shows above it, and the tent's sleep option is greyed out with "no room for two".
- **Camp** (`GhostProps`):
  - **Tent** (`c4_tent`): sleep until dawn or dusk; saves (`HeroRest.SleepOnGalleon`).
  - **Mana Roaster** (`c4_roaster`): cooks raw food for 5 mana per piece (`CookAll(limit)`), no fire.
  - **Water Filter** (`c4_filter`): drink, or fill waterskins.
- **Deckhouse** (starboard, local (4.3, 15.4)): an empty room using `BuildingInterior`. A black stair leads down with fog rising out of it; clicking it (`FogStairs`) only gives "not yet" lines.
- **Intro cutscene** `GhostIntroCutscene` (first arrival):
  - the galleon in the fog, and the hero at the rail;
  - the survivor drags up his bundle and says he grabbed the gear while the champion came over the rail;
  - the tent, the roaster and the filter grow up out of the deck one by one;
  - he goes off to fish. Then the camp is up, the flag `ch4_camp` is set and the game saves.
- **Saving:** at the end of the intro, each new morning, and in the tent.
- **Music:** new `MusicKind.GhostShip`, made by `SynthClips.Ghost`:
  - a slowly beating low D drone with a minor-second rub and a faint tritone;
  - sour chords, 8 s each;
  - an out-of-tune music box;
  - far-off sliding wails and knocks on the hull.
- **Tests:** `Tests/Chapter4Test_Intro|Camp|Night.unity` (`Chapter4TestStarter`); gallery Chapter IV "Adrift". EditMode tests 106/106.

### Chapter IV: the survivor's own life (`Ghost/BuddyLife.cs`, `BuddyNeedsPanel.cs`)
- **Food and energy**, run on the game clock in 10-minute steps; it catches up over sleeps and loads, at most 3 days back. Stored in flag numbers: `c4_bfood`, `c4_benergy`, `c4_bbasket`, `c4_btime`, `c4_bdown`, `c4_brecover`.
  - Food: −4.5%/h.
  - Energy: −6%/h awake, +12.5%/h asleep (his 8-hour sleep happens at a random hour each day).
- **Fishing:** every waking hour he catches 0–3 fish (42/35/17/6%, halved when his energy is below 15%) into a basket that holds up to 40.
  - Below 65% food he eats from the basket until 90% (each fish +22%).
  - "Any fish to spare?": he eats his fill first, then hands over everything left. No more once-a-day limit.
- **Collapse:** at 1% food he collapses at the rail (lies on his back, the rod out of the water). A warning appears and the flag `c4_buddy_down` is set.
  - Talking to him gives "Feed him...", which opens the service `c4_feed`. It lists up to 5 kinds of food from your bag, with how much each fills him; raw fish counts at 70% of the cooked value.
  - After feeding, he gets up an hour later and goes back to fishing.
  - If nobody feeds him for 4 h, he dies (`c4_buddy_dead`): the body stays lying, can't be clicked, and has no name plate.
- **His gauges:** while you talk to him (or stand near him while he's collapsed), his name, food and energy gauges show at the top of the screen, plus how many fish are in his basket.
- **Verified in Chapter4Test_Camp:** catch and eat over 10 h; give-away; collapse; feed window; recovery; death.
- EditMode tests 106/106.

## Chapter III fail/restart polish (verified)
- Kraken tentacles now grab more often (stick chance 0.8, was 0.55).
- Failing the minute (capsize → drowned) restarts from the moment the fishman boss went overboard with exactly the crew who were alive then: `BossBeaten(int keepDead)` keeps the saved dead-mask instead of recomputing it from the (inactive) crew. Verified: crew 4 and 7 killed → after restart 0,1,2,3,5,6,8,9 fight in Hold.
- Skipping the kraken cutscene leaves no boss on deck: `StoryScene.Carry(actor, parent)` records carried actors and `Complete()` destroys them (skip-safe).

## Chapter III boarding + kraken tuning (verified)
- Ghost ship arrival cutscene: the approach shot is now taken from far out to starboard (72 m) with a fixed aim on the berth beside the Kittiwake, so the 90 m galleon never passes through the camera; she glides into the held frame alongside.
- The arrival cutscene shows plain fishmen on her deck (the first wave); the glowing frenzied ones remain the third wave (`FishActor(..., frenzied=false)` / `PlainFishActor`).
- Tentacles about half as tough: arm HP = (hero dps + 60) × 8 s, clamped 700–9000 (was × 17, 1500–20000). Test hero: 2433 per arm.
- The ship health bar no longer shows a countdown (label: "The Kittiwake · tentacles cut down n/3").

## Chapter IV: the Hold Below + sanity (built, verified in play)
- **Sleep limit:** at most 12 h of sleep in any 24 h of game time (rolling log in flags `sleep_end0..7` / `sleep_len0..7`); every bed/tent/inn/campfire checks `HeroRest.CanSleep`; a longer sleep wakes you early.
- **Sanity** (`Survival/HeroSanity.cs`, only while `HeroSanity.Active` — the galleon, the hold, the tests): 0–100, saved in `SurvivalData.sanity` (old saves = 100). Drains: frights, enemy fear auras, total darkness without a light (0.5/s). Restores: tent sleep +40 (share for naps), cooked food +3, **Salt Tea** (`item_salt_tea`, +20). HUD: 4th round gauge (eye icon `hud_sanity`) pulsing while something drains it.
- **Effects** (`VFX/SanityFx.cs` + `Shaders/SanityScreen.shader` as a URP Full Screen Pass "Sanity Screen" on PC/Mobile renderers, material `Materials/SanityScreen.mat`): <50 desaturated + sickly cast; <30 darkness closes in by distance from the hero + edges; <15 liquid warp/double image (no camera spin); 0 heavy blur + `SanityPhantoms` (up to 3 phantoms through walls, no XP/loot) until back to 10.
- **The hold** (scene `ShipHold`, dungeonId "hold", `DungeonConfig_ShipHold`, `ShipHoldGenerator`): 3 decks 84×17 cells (168×34 m), stern ladder up / bow hatch down (floor 3's hatch nailed shut for now); bays and cabin rows off a gangway, bulkheads with doorways, crawl-ways along the hull. Dressing `ShipHoldDress` (ribs, lanterns mostly dead + flicker, gun deck cannons/hammocks/kegs, orlop crates/barrels/sacks/rope/chains, bilge black water + timbers/bones/weed), salt-circle safe corner per deck. Enter by the black stairs (`FogStairs` → fog veil → `GameSession.HoldScene`/`ArriveHoldTop`); ladder up returns to the top of the stairs (`ArriveFromHold`). Death = Mossfang style (snapshot at the stairs, wake at the top of them).
- **Hauntings** (`HoldBuilder`): Drowned Deckhand, Bone Corsair, Bone Musketeer, Wailing Shade (through walls, wails), Rag Man (`CreatureKind.RagMan`, moves only when unwatched), Bilge Lurker (under water, bursts out), elites Drowned Bosun and Captain's Shade, Phantom. `SpookyEnemy` (auras + behaviours), `SeaDress` (bone/drowned looks, tricorns, musket, weed, chain). Loot `Loot_Hold*`.
- **Frights** (`FrightTrap`): plank −8, corpse −12, door slam + lamp out −5, porthole face −8, ghost through you −10, hanged man −12.
- **Tests:** `Chapter4Test_Hold`, `Chapter4Test_Sanity` (panel F9: slider, 100/50/30/15/0, spawn each haunting, fire each fright, jump decks, god mode); the hold tests give a storm lantern, oil and Salt Tea. EditMode `HoldTests` (109/109).
- Known: hauntings and props are still primitive-built (to be replaced by proper models); the hold's enemies respawn each visit (expedition state).

## Chapter IV: the Chained Hall, the Four Seals, deck water (built, verified in play, 110/110 tests)
- **Chained Hall** = hold floor 4 (`ChainedHall.cs`, handmade 40×30): gallery at the stern end 3 m up, grand staircase (solid steps in the NavMesh root), four 2×2 pillars (solid shafts), the hall floor, three branch stairs at the far end (undead / silent / chapel — placeholders that say "opens soon"). `ChainedHallStage`: Ezra Holloway (NPC `npc_c4_ezra`, dialogue `dlg_c4_ezra`) frozen in the middle, four sagging chains to the pillars with drain motes flowing from him into the pillars, rune rings + seal lights, braziers along the walls, frost ring and breath. `SealPillar` (interactable): relic in bag → seal breaks (flag `c4_seal_<key>`, chain falls, Ezra's line); all four → `c4_seals_all`.
- **Cutscene** `ChainedHallCutscene` on the first visit (flag `c4_hall_seen`) → main quest **The Four Seals** (`q_c4_four_seals`, Flag objectives). Relics: `item_bosun_whistle` (ask the crewmate once the hall is seen — `c4_whistle` action; or take it from his body), `item_captain_compass`, `item_chaplain_rosary`, `item_gunner_flint` (branches, not yet placed). Icons drawn.
- Safe zone at the stairs' foot (salt circle, radius 10): spell swapping allowed there (`SkillAssignPanel.InTown`), the teleport scroll goes **up to the deck tent** (`ArriveScrollDeck`); the black stairs offer "hold" or "straight to the hall" once the hall is known (`FogStairs.ChoiceService`, `ArriveHoldHall`).
- Hold's `floorCount` = 4; `DungeonManager.IsHallFloor`.
- **Deck water:** rope-and-bucket at the port rail (`ServicePoint.RopeBucket`, `GhostProps.RopeBucket`): haul = `item_bucket_seawater` (needs/returns `item_bucket_empty`); the filter takes a bucket (+4 drinks, max 8 stored in flag `c4_filter_water`), drink (1) or fill a waterskin (2). The crewmate hands you one waterskin when the camp is up (`c4_skin_given`), never another.
- Design doc updated with all decisions (Ezra Holloway, relics, branches, stealth light rule, holy bomb recipe).

## Chapter IV: the three stairs below the hall (built, verified in play, 111/111 tests)
- **Floors** (`Dungeon/HoldFloors.cs`, hold `floorCount` = 12): 1–3 decks, 4 Chained Hall, 5–7 Silent decks, 8 Still Hall (great ghost), 9–10 Dead Men's decks, 11 Captain's Hall (lich), 12 Chapel. The hall's three stairs go to 5 / 9 / 12 (`BranchStairs` → `DungeonManager.GoToFloor`); `HoldLayout` builds the handmade halls (`Dungeon/BranchHalls.cs`: `StillHall` 64×18 with cargo cover, `CaptainsHall` 70×16 with graves, `Chapel` 30×26 oval with three side rooms) and `CaveGenerator` for the generated decks with the real floor number; `DungeonConfig_ShipHold.floors` has 12 entries (packs 0 on silent floors and halls, 7–9 on the dead decks). `FloorLabel` names them on the HUD. The sanity test panel jumps to 4/5/8/9/11/12 and hands out bombs, makings, glasses, relics.
- **Holy bombs** (`Ghost/HolyBomb.cs`): `item_holy_bomb` = sea salt + lantern oil + sailcloth, crafted by the crewmate (`c4_bomb` dialogue choice → `HolyBomb.Craft`); right-click drops one as a mine (`HeroInventory.DropAt`); a ghost over it dies / a silent ghost is banished / the great ghost takes a hit, and the blast douses other bombs within 2.5 m; pick a bomb back up by clicking it. Sea salt comes off the deck filter cloth (`c4_filter_salt`), sailcloth from hold loot and chests, a few of each in the Still Hall sea-chest.
- **Silent stair** (`Ghost/SilentGhost.cs`, `SilentDeckStage.cs`): no packs, 5–7 ghosts per deck that can't be hurt; sight cones (4.5 m + 1.5 m per unit of the hero's light), curious → walk to light, chase → sanity drains 1.1/s per chaser, touch −6; hide in lockers (`HidingSpot`) or stand in the dark; **ghosts are drawn to light — a smaller light means less attention** (`Stealth.Visibility` from `HeroLight.LitRange`). Eye meter HUD (`SilentDeckStage.Eye`, hud_sanity sprite). No safe zone on these floors.
- **Still Hall** (`StillHallStage.cs`, `GreatGhost.cs`): the Chaplain on his rounds between cargo stacks; being seen fills his awareness → charge = death; 5 holy-bomb hits with phases (faster, wider sight); dead → `c4_great_ghost_dead`, rosary pedestal on the dais opens (`RelicPedestal`).
- **Dead Men's stair** (`Ghost/DeadMen.cs`): new hauntings Plank Corpse (Riser — rises from under the planks), Bone Hound (Jackal creature, packs of 3–5), Plague Sailor (Plague — necrotic cloud on death, drains 4/s), Shadow (spawned by `ShadowSpawner` on the dead decks under 30 sanity, max 2, dies when sanity ≥ 35, no loot); shelf rooms in the secrets (potions, tea, bomb makings). **Captain's Hall**: the Captain as a lich on the throne (`enemy_captain_lich`, 4200 HP, Holy ×1.6, `CaptainSkills`: 3-bolt necrotic fan 30 each, raises 2 plank corpses from the nearest graves, dread howl −12 sanity + knockback within 7 m); his hits curse (`CurseSource` 6 sanity, at most once a second); dead → `c4_captain_dead`, compass pedestal.
- **Chapel** (`Ghost/ChapelStage.cs`): statues Lookout N / Gunner E / Helmsman S / Chaplain W (click to turn a quarter; the Chaplain shows the manuscript), braziers between carpet and statues, plates at the rose's points, three lamp-glasses (`item_glass_red/blue/gold`) in the side rooms (sea-chest, hook, behind powder crates you shove aside), three letters on tables (`ReadablePage` full-screen page, Esc/click closes, gameplay blocked). Solve: red N, blue E, gold S, Chaplain dark; all four facing the compass; walk plates N,E,S,W. Wrong plate: lights out, whisper, −5 sanity, restart. Solved → `c4_chapel_done`, white flare, flint pedestal rises in the centre. Progress in flags `c4_chapel_glass<i>` / `c4_chapel_face<i>`.
- Verified in play: floors 5, 8, 9, 10, 11, 12 load with no errors (ghosts/lockers/eye, great ghost + pedestal, packs with hounds/plague sailors, lich + skills, chapel glasses/letters/statues; puzzle solved by script, wrong plate costs 5). The lich fight killed an undefended test hero in ~15 s → bolts 42→30, basic hit 58→40, curse throttled. EditMode `HoldTests` + branch-halls test: 111/111.
- Still to do: Blender models (Ezra, scarecrow, ghosts, lich, great ghost, hauntings) for approval; the Chained Hall branch stairs' "opens soon" placeholders now go down for real.

## Chapter IV models (approved 2026-10-23, exported, in play)
- Source `Blender/Chapter4_Hauntings.blend` (one collection per model), exports in `Assets/_Game/Art/Chapter4/*.fbx`, textures in `Art/Chapter4/Textures`, CC0 packs kept in `Blender/packs/` (outside Assets).
- **Rigged (KayKit CC0 skeletons/adventurers re-dressed, drowned palette):** Bone Corsair (tricorn, weed), Bone Musketeer (bandana, musket), Plank Corpse (plank nailed across the ribs, skull nail), the Captain (bicorne, coat, epaulettes, witch-light), Ezra Holloway (frost-pale rogue body, iron collar, shackles with chain links, beard, rime). Animations are KayKit's: Idle / Walking / attack / Death_A / an "Interact" clip (Spawn_Ground for the corsair, Skeletons_Awaken_Floor for the plank corpse, Spellcast_Raise for the Captain).
- **Modelled from scratch:** Silent Ghost (hooded wraith, void face, burning eyes, reaching hand, rope, shreds), the Chaplain (3.5 m, spread arms, stole, bone rosary with cross, warm eyes), Rag Man (post + spar, oilskin coat stuffed with straw, sack head with stitched mouth, hook, gull skull), Bone Hound (block-bone dog with ribs, rope collar, weed, leg pivots Leg_L0/L1/R0/R1 + Tail for CreatureVisual's gait).
- **Unity side:** `Editor/Chapter4VisualsBuilder.cs` (menu Ashvale/Build Chapter IV visuals): URP Lit materials by name (emission on eyes/glow/frost) remapped onto every FBX, import settings (Generic rig, looping idle/walk), an AnimatorController per rigged model with CharacterAnimator's parameters, prefabs `Prefabs/Resources/Visuals/C4_*.prefab`, creature models `Art/Resources/Creatures/{Ghost,GreatGhost,RagMan,BoneHound}.prefab` (Body pivot), definitions assigned (`HoldBuilder` calls `AssignDefinitions` so rebuilding the hold keeps them). New: `EnemyDefinition.creatureModel`, `CreatureVisual.Build(..., modelName)`, `NpcDefinition.visualPrefab` (Ezra), `GreatGhost` loads `Creatures/GreatGhost`. Wailing/Captain's shades, phantom and shadow now use the Ghost model via CreatureKind.Ghost. `SeaDress` skips C4_ visuals (they come dressed); tints are skipped for them (a tint overrides untextured colours).
- Verified in play: lineup of all hauntings on the gun deck (walk/attack animate, musket smoke, lich bolts), Ezra in the hall, the Chaplain in the Still Hall. Tests 111/111. Credits updated (KayKit CC0).
- Known: the hound/ghosts/rag man are static meshes animated procedurally (bob/gait), no skeletal rigs; the Ezra model is the chunky KayKit style (user approved).
- Deck fog toned down (2026-10-23): 20 sheets at alpha 0.11 (was 34 at 0.2), fog wall at 32 m / strength 0.8 (was 22 m / 1.0), the hero's lantern dimmed less on deck (range ×0.8, intensity ×0.95).
- Scenes reorganised (2026-10-23): `Scenes/Title.unity` stays at the root; `Chapter1 Ashvale/` (Town, Dungeon), `Chapter2 Sunscar/` (Desert + its NavMesh/Terrain folder, Canyon, Temple), `Chapter3 Saltreach/` (Coast + folder, Voyage), `Chapter4 Galleon/` (GhostShip, ShipHold), `Dev/` (Sandbox + NavMesh), `Tests/` unchanged. Moved with AssetDatabase (GUIDs kept), build settings fixed, every editor builder/pass path updated. Runtime loads by scene name, so nothing else changed. Verified: Title → new game → Town → Dungeon; tests 111/111.

## Title menu follows the save's chapter (standing rule)
- **Rule (user, 2026-10-23): the main menu always shows the chapter the save is in — its backdrop AND its background music.** Every new chapter must add: `TitleScene.SaveInChapterN()`, a `LoadX()` backdrop, the subtitle in `TitleMenu`, and the music/ambience branch in `AudioDirector` (title section).
- Chapter IV done: `TitleScene.SaveInChapter4()` (scene GhostShip/ShipHold or flag `chapter4_started`) loads the GhostShip scene additively; `GhostShipManager.TitleBackdrop()` spawns only the galleon, camp, wake and deck fog (no hero, no survivor, no saving). Grey late morning (10:30), the camera circles her at 50 m; fog 60→124 m so she reads clearly while the horizon is a solid grey wall (camera clears to the fog colour, no sky band). Subtitle "Chapter IV · The Galleon". Music `GhostShip`, ambience `Sea`. `DayNightLighting` storm view distance clamp raised 60 → 200 m (only the title uses more than 60).
- Testing rule: copy the user's save aside before any play test that could start a new game (a new-game test overwrote it once; restored from .bak, extra copy in `user_backup_20261023_1745/`).

## Deck fixes + gear wear (2026-10-23)
- **Buckets:** new icons — empty bucket shows a dark open inside, the full one water to the brim with splashes (the UI tints icons one colour, so the shapes had to differ).
- **Filter:** salt clogs it at 20 (`GhostShipManager.FilterSaltMax`): pouring is blocked until the salt is scraped off (stored clean water can still be drunk). The window shows "Clean water n / 8 · Salt on the cloth n / 20".
- **Service window** sizes itself: the description is measured and the buttons go below it, button labels wrap/shrink to fit, the window grows to fit (no more text over the buttons).
- **Tent:** while the crewmate sleeps in it you still can't sleep, but "Wait until he wakes (n h)" skips the time awake (`HeroRest.WaitFor`: hunger/fatigue tick as if awake), then the tent is yours.
- **Gear wear** (`HeroInventory`): *magic gear* = role Mage or any Spell power / Max mana / Mana regen / Intelligence bonus (staffs, robes, hats, amulets, rings): every spell wears each worn piece by `MaxDur × MagicPower × cost / magicWearCasts(450)` — MagicPower 0.5–3 from its magic bonuses, upgrades and rarity; cost = manaCost/40 clamped 0.5–2. *Clothes* (protection gear, rain hat/coat, or armour ≤ 1.5, not rings): wear over time (240 game hours) and every physical hit tears every worn piece by 0.8 × (1 + dmg/40). *Armour*: one random piece per hit (0.5) + slow time wear (1200 h). Jewellery 900 h, magic 1500 h of time wear on top. Measured: 20 spells → Ghostwood Staff −13 %, officer's coat −9 %; 5 hits of 30 → tricorn/goggles −14 %; 24 h → hat −10 %, armour −2 %. Tooltip says how each piece wears.
- The staffs, rings and amulets that never wore now have durability (old saves load them full).
- **Chapter IV gear** in the hold's loot (gear pool was empty before): Drowned Officer's Coat, Witch-Light Hood, Sea-Glass Pendant, Ghostwood Staff (mage); Drowned Man's Signet; Salt-Crusted Tricorn, Bosun's Oilcloth, Boarding Boots; Barnacled Gauntlets, Captain's Bone Ring (warrior). Drops from hauntings (6 %), shades, the Rag Man, elites (65 %) and hold chests (35 %).
- Tests: `GearWearTests` (classification, stronger magic wears faster, old jewellery breakable + hold gear pool) — 114/114.

## Chapter rule for items, crewmate trade & cooking, deck fixes (2026-10-23)
- **Rule: each chapter's quest items and maps vanish when the next chapter starts** (`World/ChapterItems.cs`: id → chapter table for Ch I–III; `GameSession.Update` runs it once per chapter, flag `items_purged_ch<n>`, so old saves are cleaned on first load). Removes from bag, bag sections, worn slots and guild storage. New chapters must add their items to the table.
- **Crewmate's own things** (`WorldStash.Buddy`, 12 slots, saved as `SaveData.buddyItems`; old saves = empty): he starts with his own refillable Sailor's Waterskin (flag `c4_bstash_seeded`). Dialogue (now in 3-choice tiers): "What have you got on you?" opens `UI/BuddyTradeWindow` (his things left = click to take; yours right = click to give the stack; his food/energy as round gauges, his basket count). Hidden: "There's something else..." → whistle / holy bomb / "A few questions" → rod / where / below.
- **He eats and cooks for himself** (`BuddyLife`): hungry → cooked food from his things (what you gave him first); with fewer than 3 cooked fish and a catch in the basket, every couple of hours he cooks a few — live, he walks to the roaster, works the lid, walks back (`BuddyFisher.CookTrip`). Raw fish only if he's starving. "Any fish to spare?" keeps 2 back when he has nothing cooked.
- The waterskin the crewmate hands you is now the refillable Sailor's Waterskin (was the one-use Waterskin).
- **His rod stays propped at the rail while he sleeps** (`GhostShipManager.ShowRailRod`): click it and fish there (`FishingSpot.rodHere`, deep water, no rod needed).
- **Energy drains on the galleon** like in Saltreach (the galleon was counted as "town" and recovered fatigue).
- **Deckhouse with the black stairs was unreachable:** the door lintel (2.0 m) was below the NavMesh agent height, sealing the doorway. Door now 2.35 m high, 1.6 m wide, cabin 2.8 m, lintel without collider. Verified: path from deck to the stairs complete.
- Verified in play (camp test): purge removed 4 stale items; trade window; giving 2 cooked fish then hunger 40 % → he ate 3 (→ 97 %); rod at the rail → fishing started without a rod. Tests 114/114.
- Follow-ups (same day): "Any fish to spare?" removed — his catch goes straight into his things as real raw fish (old saves: the basket number is converted on load), he cooks from those raw fish, and you take whatever you like in the trade window. Dialogue: hello = What have you got on you? / There's something else... (whistle, holy bomb) / A few questions (rod, where, below). Trade window shows his food and energy as round icon gauges.
- **Sanity on deck:** it no longer drops there except in total darkness without a light of your own; by day or with your own lamp/torch it slowly recovers (`HeroSanity.DeckCalm` 0.12/s). Fixed two things that made the night deck count as lit: moonlight (the galleon puts the sky out after the lighting runs — `GhostShipManager.Darkness` now tells sanity) and the hero's own staff glow (only a carried lamp/torch counts now).

## 2026-10-23 evening — hold loot, poop hatch, holy-bomb side quest, gallery
- **Hold loot (Ch IV):** no gold and no junk anywhere in the hold. Drops are food, potions, mana, lamp oil, torches, tea, sailcloth; skill tomes are rare (0.25–3.5 %); gear is rare (2 % common → 45 % locked chest). New `item_ships_key` "Rusted Ship's Key" drops from kills (6 % common, 25 % rag-men, 60 % elites, 10 % chests).
- **Locked chests:** `FloorSettings.lockedChance/lockedChestLoot/chestKey`; 40 % of hold chests are locked (seeded `floor:N/chestlock:id`), show a padlock, need one key (used up), and fill from `Loot_HoldLockedChest`. Unlock is remembered by the flag `<dungeon>_unlocked_f<floor>_c<id>`.
- **Dropped items** no longer cast real light — only the glowing ring and icon.
- **Hold entrance moved** from the deckhouse to the poop deck (two flights up at the stern): `GhostProps.BuildPoopStairs`, spot (0, −35.6) in ship space, tilted to the deck. The NavMesh path from the deck is complete. The deckhouse stays as an empty shelter.
- **Side quest "Salt and Sailcloth"** (`q_c4_holy_bombs`, self hand-in, 400 XP):
  - Ezra's "How do I stand against what's down here?" hints you'll need holy bombs and starts the quest.
  - The crewmate's "Can you make anything?" answers with the bomb recipe once you have the hint, and offers to make them.
  - The first bomb completes the quest.
  - Ezra's and the buddy's dialogue were regrouped to fit the 3-choice limit; Ezra's "stairs" option had been hidden by that limit.
- **Gallery rule (user):** every new cutscene goes into the Cutscene Gallery. Added "The Chained Hall" to Chapter IV.
- Ch IV quest items (glasses, relics, ship's key) are purged at the start of Chapter V via `ChapterItems`.

## 2026-10-23 late evening — lantern, keys, ghost chests, buddy scenes, quick slots, crafting, Hold Chart
- **Lantern in the hold:** the carried light reaches ×1.45 further and ×1.3 brighter below decks than on deck (`HeroLight.HoldRange/HoldIntensity`). Silent-ghost visibility divides the range back, so stealth is unchanged.
- **Ship's key:** it's an ordinary item you can drop with right-click. Clicking it in the bag opens the nearest locked chest within 3.2 m.
- **Ghost chests:**
  - 18 % of the unlocked hold chests are traps, and they're empty.
  - Opening one causes FEAR: the hero turns away and staggers off for 1 s, slowed and out of your control, and can't attack or cast (`StatusEffects.ApplyFear`, `CantAct`). It also costs −8 sanity.
  - 1–3 random monsters already walking that floor rise out of the chest, so deeper floors give tougher ones.
- **Teleport scrolls** now drop sometimes: 2.5 % common, 15 % elite, 8 % chests, 30 % locked chests.
- **Crewmate collapse and death:**
  - He dies after 2 game hours unfed (was 4).
  - "He collapses" plays once per collapse, live or found later. It shows the hours left.
  - "Alone" plays when he dies, then counts as the hero's death. The reload leaves at least 30 min to feed him (`BuddyLife.MercyAfterReload`).
  - You can't sleep in the tent while he's lying at the rail. Saving is blocked while his death is pending.
  - Both scenes are in the cutscene gallery.
- **Safe-zone sleep in the hold** now restores sanity like the tent does (+40 for a full sleep).
- **Quick slots hold the potions themselves:**
  - Dragging a stack onto a slot moves it out of the bag; right-click puts it back.
  - Picked-up potions of that kind go into the slot first.
  - Saved in `inventory.quickCounts`. On old saves, the linked potions move from the bag into the slots on load.
- **Crafting window** (`BuddyCraftWindow`, service `c4_craft`), opened with "Can you make anything?":
  - Recipes: Holy Bomb (once Ezra has told you about them), Torch (2 sailcloth + oil), and one "Chart: <deck>" per chart leaf you carry.
  - Each recipe lists what it needs, have/need, and Make one / Make all.
  - The old craft and bombs dialogue nodes are gone.
- **Hold Chart** (`item_hold_chart`, bound to Ch IV, purged at Ch V), a book:
  - **Starting book:** found in a plain chest on the Gun Deck and covers that deck.
  - **Leaves:** each deck below has a `Chart Leaf: <deck>`. It lies mid-deck with a glowing icon (no light), and its monsters drop it 5 % of the time while it's still wanted.
  - **Upgrading:** the crewmate copies a leaf in, and the book gains that deck.
  - **Reading:** Tab below decks or on the galleon, or click the book. One deck per page with Previous/Next and a page-flip.
  - **What a page shows:** stairs up, the way on (the hall's three stairs), the safe corner, you, and only the rooms you've walked.
  - **Persistence:** seen rooms are kept in the save as 4×4-cell blocks per deck (`c4_seen_f<n>_<k>`), because the hold is rebuilt every visit.
  - Its tooltip shows the chart level and its decks.
- New icons `item_hold_chart.png` and `item_chart_leaf.png` (drawn here).
- **Storm lantern:** when its oil runs out it goes dark and stays in your hand; it isn't destroyed. An empty lantern no longer counts as a light for sanity, the Rag Man or the fishmen (`HeroLight.HasLight`). It now drops rarely in the hold: common kills 0.4 %, rag-men 2 %, elites 6 %, chests 4 %, locked chests 12 %.
- **The hold remembers between visits:** `GameSession.Hold` is saved as `SaveData.hold` (kills, looted and sprung chests, explored cells, placed lanterns). A cleared deck stays cleared when you come back from the deck; otherwise the usual survivor regrowth applies. Dying below decks restores the hold as it was when you went down. Older saves have an empty hold.
- **Salt Tea recipe (crewmate):** 1 Bucket of Seawater + 1 Tea Leaves → 2 Salt Tea, and the empty bucket comes back. New `item_tea_leaves` (Material, icon drawn here) drops in the hold: common 8 %, shades 5 %, rag-men 15 %, elites 30 %, chests 25 %, locked chests 40 %.
- **Lamp oil** weighs 0.1 kg a flask (was 0.4).
- **Crewmate's catch** is 0–5 fish a day in total (weighted toward 2–3), each landing at a seeded hour between 06 and 21; none while he's worn out. Before this it was 0–3 every waking hour.
- **Every chest in the hold is locked** (`lockedChance = 1`). 35 % of them hold the richer locked-chest haul, the rest ordinary chest loot. Ghost chests are locked too. Ship's keys drop more often: common kills 12 %, shades 8 %.
- **Crafting from the start:** the crewmate's window lists the Holy Bomb from the beginning; Ezra's hint is no longer needed. It now costs an Empty Bottle + salt + oil + sailcloth. The chart recipe is always listed: without the book it tells you where to find it, with the book it copies leaves in.
- **Torch** = 2 sailcloth + 1 Ship's Pitch. Lamp oil is for the lantern only.
- **New drops in the hold:**
  - `item_empty_bottle`: common 10 %, shades 6 %, rag-men 20 %, elites/chests 30 %, locked 40 %.
  - `item_ship_pitch`: common 10 %, shades 4 %, rag-men 20 %, elites/chests 30 %, locked 30 %.
  - Both have icons drawn here.
- **Rule (user):** every chapter has its own skill books and gear; nothing repeats from earlier chapters.
- **Chapter IV tomes** (only in the hold, replacing the old chapters' books in its loot):
  - Salt Lance (Holy lance, slows)
  - Corposant (green Lightning chain, 5 jumps)
  - Drowned Bell (Holy meteor-style toll, stun 1.6 s)
  - Lamplight (Holy nova, stun 1.2 s)
  - Soul Tether (Spirit drain)
  - All are cloned from earlier spells with stronger numbers, and each has its own skill and tome icon drawn here.
- **Chapter IV gear** is now 15 pieces, every one with its own icon: the 10 earlier ones plus Boarding Axe, Bosun's Marlinspike, Hatch-Cover Shield, Salt-Rimed Mask and Chaplain's Mitts. The hold's gear pool holds only these.
- **Running:** hold Left Shift (rebindable, "Run (hold)") while moving to go ×1.6 speed. It drains 18 stamina/s and stops stamina regen. Run out and you're winded until stamina is back to 25 %. No running while rooted, feared or in a cutscene.
- **Names at night** (`World/NightNames.cs`): after dark, name plates (`Billboard`: people, buildings) and enemy name/health bars only show within reach of the hero's light (light range ×1.1), or 6 m without a light. Unchanged by day. "Dark" means the clock's night, Saltreach's dusk and night, and the galleon's pitch-black. Tested on the galleon at 23:00: Jory's name hidden at 8 m, shown at 2.7 m.
- **Bind a Hold Chart:** if you have no chart book (never found it in the Gun Deck chest, which now needs a key), the crewmate binds one from 2 sailcloth. It starts with the Gun Deck page, and the leaves you carry can then be copied in. The book in the Gun Deck chest stays until one is found or bound. The user's save: two leaves (Orlop, Bilge) and no book.
- **Deckhouse sea-chests:** two chests against the deckhouse's outboard wall, 4×3 slots each (`DeckChestWindow`, services `c4_chest_0/1`). Click a bag stack to put it in, click a chest stack to take it out. Quest-bound items stay on you. Contents are kept for good in `WorldStash.DeckChests`, saved as `deckChestA/B` (empty in older saves).
- **Rule (user):** after every play test, open the Title scene in the editor so the user doesn't have to switch scenes.
- **Hold: chests keep their contents, monsters come back** (supersedes "cleared decks stay cleared"):
  - Every new trip down clears every deck's kills, so all monsters return. Kills still hold within a trip.
  - Each pack stands at a new random spot every trip: at least 12 cells from where you come down, 7 from the safe corner, and 8 from the other packs. The spots are fixed for the trip (`visitSeed`).
  - Chests remember what you left in them (`FloorDiff.chestLeft`, saved as `chestLeftIds/Items` JSON), so an opened chest isn't re-rolled.
  - The Gun Deck chart isn't added twice.
  - Tested: 13 alive again after a trip up and back, packs moved, and the chest still held the 4 stacks left in it.
- **The Hold Chart is never found in a chest** (user): only the crewmate's "Bind a Hold Chart" (2 sailcloth) makes it. A book already saved in a chest's remembered contents is dropped on restore. The leaves are still found on their decks.
- **Fishing from the galleon (hero):**
  - A day's catch is 10–20 fish, a seeded limit per game day kept in flags `c4_hero_fish_day/n`.
  - After that: "Nothing's biting any more today."
  - No junk and no pearls come up out here.
  - The crewmate's 0–5 a day is unchanged and separate.

## 2026-10-23 late — buddy routine, Luck, stamina, chart landmarks
- **Buddy (Chapter IV):** walks to the tent to sleep and back at dawn; stands still while you talk; walks to the roaster to cook; strolls the deck when tired. Hungry (≤60 %) with nothing to eat: he walks over and opens the "asks" dialogue himself. While hungry he won't craft and accepts **only food** (cooked, or raw fish he cooks himself); he eats until full (100 %). Verified in Chapter4Test_Camp.
- **Charisma → Luck** (same attribute slot; old saves keep the points). Luck lowers shop prices, repairs/upgrades and fees (inn room, meal, bread, guild deposit, dialogue payments) and tilts random gear toward rarer tiers. Cap: Luck <10 = Rare at best, 10–14 Epic, 15+ Legendary — drops, chests, and trader shelves (higher items are "snapped up": removed from stock, and not resold). `Items/Luck.cs`, `LootSettings.RollRarity`, `HeroTrading.Fee/FeeFor/SnappedUp`. New LuckTests (3).
- **Stamina:** regen a flat 2/s (no regen multiplier); Endurance +10 max each (base 50, so 5 End still = 100). At 0 stamina: 5 s out of breath (can't walk), regen starts after. HeroConfig.asset updated.
- **Hold Chart:** opens on the current deck's page, else the nearest deck it has. Stairs, safe corner and chests appear only after you've been within 6 m (saved per deck: `c4_mark_f<n>_<w>` bits); chests only while unopened (new `map_chest` icon, in the legend). The chart turns with the camera like the Hollow map. Chapter I map: unopened chests in explored cells shown too.
- EditMode tests 117/117.

## 2026-10-24 — whistle, one-at-a-time transfers, Chained Hall camera, seal-break scene, fog
- **Bosun's Whistle:** once the Chained Hall is seen, the crewmate walks over by himself (once) and opens the "whistle" node ("Show me." → `c4_whistle`); the ask is also a top-level choice in his talk now (was under "There's something else..."). The whistle is a bound quest item; a second line says so. Flags `c4_whistle_offer` (entry, transient) / `c4_whistle_offered`.
- **Transfers** (crewmate, deck sea-chests, guild storage): click moves one, Shift+click the whole stack (`UI/StackMove`, `ItemInstance.Copy`, `GameInput.ShiftHeld`). Storage fee is per deposit.
- **Chained Hall cutscene:** during Ezra's lines the camera keeps moving (orbits, push-ins, low angle along a chain, reverse onto the hero, wide circle, crane up to the three stairs).
- **"A Seal Breaks"** (`SealBreakCutscene`, in the gallery): runes blaze, the seal cracks, the chain snaps off the pillar (fall runs from the pillar end to Ezra, lit by a flash and a travelling glow), Ezra's line. Played by `SealPillar` instead of the instant break.
- **Fog:** each broken seal lifts a quarter of the galleon's fog (scene fog, view distance 32→200 m, deck haze); all four = clear. `Seals.FogLifted`. A line in the hall says so after each seal.
- EditMode 117/117.
- **Lantern oil (2026-10-24):** a click on oil pours one flask (one minute of light), never the whole stack (`HeroInventory.Refuel`). Verified: 14 → 13 flasks.

## 2026-10-24 afternoon — hall access, Ezra's briefing
- **Zzz** over the tent only once the crewmate is actually inside (not while he walks there).
- **Black stairs** always lead to the gun deck (the "straight to the hall" choice is gone). **Teleport scroll on the galleon's deck** → the Chained Hall (only once the hall has been seen; otherwise the scroll fizzles and isn't used). Verified.
- **Hall cutscene** starts only when Ezra is on screen and within 18 m (`ChainedHallStage.FirstVisit`), not on arrival. Gallery entry walks the hero closer first. Verified (no scene at 39 m, starts at 12 m).
- **Coming up from a branch** you arrive at the foot of that branch's stairway in the hall (`DungeonManager.HallArrival`), not on the gallery. Verified (floor 9 → hall cell 35,6).
- **Ezra's dialogue:** "What's down the three stairs?" in his main menu, with one node per branch — dead men (fight through two decks to the Captain/lich, look behind shelves), silent (no fighting; hide, small light, holy bombs, the great ghost kills on sight), chapel (a puzzle: read the letters and the Chaplain's book, wrong order = whispers).
- EditMode 117/117.
- **Chapel fixes (2026-10-24):** the Chaplain's statue could never be turned (a click always opened his book) — the puzzle was unsolvable. Now the first click reads the book, later clicks turn him, Shift+click reads it again (`ChapelStatue.BookReadFlag` = `c4_chapel_book_read`). The Helmsman's room now hides the gold glass and the Gunner's crates the blue one, as the letters say (`ChapelStage.RoomGlass`). Verified.
- **Black stairs choice (2026-10-24):** once the hall is known the stairs open a window: "Down the stairs (the gun deck)" or "Read a teleport scroll: to the Chained Hall (N left)" (greyed out without a scroll; uses one). Verified: deck → hall floor 4, 3 → 2 scrolls.

## 2026-10-24 — items pass
- **Esc** puts down a letter/book page (and doesn't open the pause menu): `ReadablePage.IsOpen`, `GameWindow.ConsumeEsc`.
- **Quick slots take any consumable** (potions, food, Salt Tea, waterskin, lamp oil) and holy bombs. Plain stacks move into the slot; things with charges (waterskin, oil) stay in the bag and the slot points at them (`HeroInventory.Holdable`). A holy bomb's key sets one down in front of you. Verified.
- **Dropped items are per floor** (they used to appear on every floor of a dungeon scene): `DungeonManager.StashPiles/RestorePiles`; gone when you leave the dungeon. Verified.
- **Set-down lanterns:** picking one up in the hold now removes it from the hold's own state (it used to stay in the save and reappear, with fresh oil, every trip); the diff keeps the oil (`id|oil`). Back on deck, every lantern left in the hold returns to your bags (port sea-chest if full) — also tidies older saves. Verified.
- **Icons:** drew the 8 missing (three lamp-glasses, onion sack, Jory's charm, spyglass, chart case, Captain Holt's chart); fixed 5 desert material icons that were imported as multi-sprite (worm tooth, grave linen, chitin, vulture feather, spirit dust). Every item in the database now has an icon.
- **Items lying in the world** (lamp-glasses, relics on pedestals) show as their own glowing icon, not a cube/ball (`ChartFindMarker.Show(sprite, tint, glow)`).
- Pending (user: later): the four chapel statues modelled in Blender — weathered grey stone sailors with spyglass / linstock / wheel / book.
- EditMode 117/117.

## 2026-10-24 evening — the end of Chapter IV (built, verified in play, 117/117 tests)
- **Free** (`EzraFreedCutscene`, after the 4th "A Seal Breaks"): Ezra drops out of the slack chains and stands; he doesn't know the way up; he can't fight. Flags `c4_ezra_free`, `c4_ezra_escort`; quest **Up Into the Air** (`q_c4_ezra_up`, objective flag `c4_ezra_deck`).
- **Escort** (`Ghost/ShipEscape.cs` → `EzraEscort`): he follows a few steps behind (900 HP, health bar), re-spawned beside you on every floor; enemies near him and nearer to him than to you go for him (`EnemyAI.AltTarget`). Stairs, branch stairs and teleport scrolls wait until he's within 9 m. If he falls, you both wake on the gallery of the Chained Hall, him whole (`WakeInHall`, `DungeonManager.RebuildCurrent`). Verified: follow, floor change, a Bone Corsair hitting him, death → hall, scroll from the hall's safe zone → deck.
- **Clear Water** (`DeckClearCutscene`, on first arrival on deck with him): the fog is gone; Jory baffled; Ezra: the seals drank from him to make it; she's just a dead ship; a boat — and only under a full moon, the way she took you aboard. Quest **A Boat by Moonlight** (`q_c4_boat`). From then on every night is a full moon (`DayNightLighting.FullMoon`, `MoonDisc`, nights 55 % less black).
- **Fog lifting** fixed: the galleon's own close fog now really clears (`DayNightLighting.ClearAir`, 25 % per seal; 0 at four).
- **Ezra on deck** (`EzraLife`): eats like the crewmate (food runs down hourly; ≤30 % he asks; 0 → collapses; 2 h more → dies = death). Feed him by talking ("Here — eat something.", `c4_ezra_eat`): cooked food first, raw fish too; he eats till full. Verified 11 % → 99 %.
- **Boat**: three loose-plank spots on deck (`LoosePlanks`, 12 planks, `item_ship_plank` with icon); crewmate recipe "A Boat with Oars" = 10 planks + 6 sailcloth + 3 ship's pitch → `c4_boat_built`, a boat on davits at the port rail (`ShipsBoat`). Only at night ("Not by day..."); the window saves the game, then:
- **By Moonlight** (`LowerBoatCutscene`): the boat goes down, the three climb in, push off and row; a bird's-eye shot of the little boat (lantern in the bow) pulling away from her long black hull.
- **The City of Adventurers** (`HarbourCutscene`, `AdventurerCityBuilder`): "Three days later" — morning, a harbour basin between two moles, lighthouse, piers, ships at anchor, warehouses on the quay, the city climbing five walled terraces of white houses with red/slate roofs, and the Guildhall with a golden dome and three spires; they row in and tie up. → `c4_escaped` → **CHAPTER IV · COMPLETE** screen (`StoryScreen.ShowEnding4`).
- Gallery: Free, Clear Water, By Moonlight, The City of Adventurers.
- Ezra dialogue: "escort" and "deck" entry nodes (food, the boat, why a full moon).

## 2026-10-24 — Silent Decks: bombs, hiding, ghosts
- Holy bombs: blast radius 5.5 m (was 2.6); every ghost the blast touches is banished. Buddy's recipe now makes 3 bombs per lot (`HolyBomb.PerCraft`).
- Banished Silent ghosts are written to the floor diff (`killed`, id 5000+n) and don't come back when you change decks.
- Hiding: getting into a locker ends every chase at once (ghost goes back to its rounds).
- Lockers: 18+ per Silent deck (+3 per deeper deck), 16 in the Still Hall along both long walls (fixed: were looking at the map edge, placed none). Each has a floating blue closed-eye marker (`Icons/map_hide`).
- Ghosts glow (emissive + point light + floor ring that grows in a chase), patrol their rounds and move straight through walls (`WallWalker`).
- Fixed: "N hunt you" stuck after a chasing ghost was destroyed by a floor change.
- Salt Tea recipe already makes 2.
- Verified in play (Chapter4Test_Sanity): bomb at 4.3 m banished; killed ghosts stay gone after floor 6 → 5; hide stops chase; markers visible; EditMode 117/117.

## 2026-10-24 17:15 — Salt and Salt Tea
- Pouring a bucket into the filter leaves a random 1–5 salt on the cloth (was 1); the message says how much. Clog limit raised 20 → 40 to match.
- New buddy recipe "Salt Tea (a full pot)": 1 bucket of seawater + 3 tea leaves = 6 Salt Tea (bucket returned). The old 1 bucket + 1 leaf = 2 stays.
- Compiles clean, EditMode 117/117.

## 2026-10-24 17:20 — Lantern oil from fish
- New buddy recipe "Lantern Oil (fish oil)": 3 raw fish of any kind (herring/mackerel/cod/eel, mixed) + 1 Empty Bottle = 2 Lantern Oil.
- BuddyCraftWindow `Need.anyOf` (any of several items count toward one need; `Take` uses them up in order).
- Play-tested in Chapter4Test_Camp (2 herring + 1 cod + bottle → +2 oil); EditMode 117/117.

## 2026-10-24 17:30 — Greasy Tallow (monster drop → lantern oil)
- New material `item_tallow` "Greasy Tallow" (stack 20, icon `Icons/item_tallow`, a fat lump with a drop). Dropped by the hold's dead: Loot_HoldDead 22 % (1–2), Loot_RagMan 40 % (1–2), Loot_HoldElite 60 % (1–3). Ghosts (Shade) don't drop it.
- Buddy recipe "Lantern Oil (tallow)": 2 Greasy Tallow + 1 Empty Bottle = 2 Lantern Oil.
- HoldBuilder.BuildAll re-run; play-tested in Chapter4Test_Camp; EditMode 117/117.

## 2026-10-24 evening — Chapter IV fixes, voices, skill cards; Chapter V (Vellmark) first build
**Chapter IV (deployed, compiles, not all play-tested):**
- Silent ghosts: a touch now hurts (12 % of max HP, min 8, Spirit) and costs 8 sanity; when you hide the chaser stops at once but *lingers* 5–8 s around the locker (State.Linger) before returning to its rounds; come out too soon and it has you again. Ghost count per Silent deck raised: `clamp(rooms/2, 6, 10) + 2 per deeper deck`.
- Fear: `Survival/FearEffect.Strike(hero, from)` — 2 s of Fear (no attacks/spells, slowed, legs carry you away). Chest ambushes and every FrightTrap use it.
- **Voices per chapter** (`Audio/VoiceAccent.cs`, `SynthClips.Voice(accent, vowel)`, `AudioDirector.PlayVoice`): Ashvale I (warm), Sunscar II (slow, nasal sing-song), Saltreach III (clipped, rising, breathy), Galleon IV (low, hollow, falling), Vellmark V (crisp, hard consonants). `VoiceAccent.ForSpeaker(idOrName)`: the hero is always Ashvale; NPC ids/names map to their home chapter (npc_crew_/npc_voy_/Jory… → III, npc_c4_/Ezra → IV, npc_c5_ → V); strangers speak the current chapter's tongue (`ChapterItems.Current`, now knows chapter5_started). Used by DialogueWindow and Cutscene.Say.
- **Skill cards** (`UI/SkillTooltip.cs`): hover a skill-bar slot (HUD `SkillSlotHover`), or a skill in the spellbook/assign panel → `ItemTooltip.ShowText` card: mana, damage per target (spell power applied; chain falloff; area), range, area, chains, cooldown, cast time, stun/root/slow/knockback, heal/drain.
**Chapter V — Vellmark, the City of Adventurers (approved mock-ups 2026-10-24: chunky KayKit people, red-brick gothic houses, stone walls/public buildings, wooden Rookery; district looks):**
- Blender: `MJ3D/Temp/Mock/vellmark_mock.blend` (texts `helpers`, `vm_helpers`, `vm_build`, `vm_render`). 23 people = KayKit CC0 Knight/Barbarian/Mage/Rogue/Rogue_Hooded re-dressed by palette-swap textures (`Blender/vellmark/tex/*.png`, made by `/tmp/claude-0/tex/specs.py` + `recolor.py`: 8×8 swatch cells per role) + bone-parented pieces (hats, caps, scarves, aprons, chains, badges, spears, lute, lamp pole…). Exported `Art/Chapter5/V_<name>.fbx` with NLA clips (Idle, Walking_A, Running_A, Interact, Cheer, Sit_*, Hit_A, Death_A, PickUp, Use_Item + class attacks; the hero gets dodges/block/spellcasts too). Four chapel statues: posed KayKit bodies baked static (`Statue_lookout/gunner/helmsman/chaplain.fbx`, stone textures).
- Unity: `Editor/VellmarkVisualsBuilder.cs` (menu Ashvale/Build Chapter V visuals) → `Prefabs/Resources/Visuals/V5_<name>.prefab` with Animator (Speed, Attack, Die, Revive, Interact, Cheer, Sit, Stand, Hit), materials `Art/Chapter5/Materials`.
- `Scripts/City/VellmarkMap.cs`: the whole plan in metres (1 px = 0.25 m of the plan sketch): wall polygon, bay, breakwaters, piers, river, pond, bridges, main streets, 18 lanes, district polygons, market square, landmarks, gates, hill.
- `Scripts/City/CityKit.cs`: buildings from primitives combined into one mesh each (planar UVs per face, textures `Art/Textures/City/Brick|Slate|Planks`): BrickHouse, Manor (turret), Shack, StoneHall, Cathedral (bell tower, rose window, memorial wall), Guild (courtyard, corner towers, dragon-skull trophy, banners), Arena, WallSegment, Tower, Gate, Lamp (+Light), Bridge, Pier, Lighthouse, Stall, Tree, Bench, Fountain, Plinth, Crate, Banner, NetFrame, Grave.
- `Editor/VellmarkBuilder.cs` (menu Ashvale/Build Vellmark Scene): terrain (hill, river/bay/sea carved, painted per district), sea plane, NavMesh "Not Walkable" volumes over water, walls+towers+gates, shore/quay/breakwaters/sea-gate chain/lighthouse, piers (arrival on the middle one), landmarks, market (fountain + Vane statue = helmsman ×3.2, stalls, benches, lamps), Avenue of Heroes statues (one face broken, one empty plinth), lamps every 14 m on main streets, houses along lanes (tier by district) + block fill, Crown Hill trees, Guild banners, harbour crates/nets, Lantern Gardens (110 trees, pond lantern walk), graveyard + catacombs entrance, spots and 63 NPC definitions (`Data/Npcs/npc_c5_*`: guards at gates/square/Magistracy, merchants at stalls, bard, priest, clerk, lamplighter (walks the lamps 18–22h), sailors, fishers, 3 adventurer parties, smith, nobles, townsfolk per district, beggars, dealer) with schedules; scene `Scenes/Chapter5 Vellmark/Vellmark.unity`, test `Scenes/Tests/Chapter5Test_Vellmark.unity` (`Chapter5TestStarter`). `GameSession.VellmarkScene/ArriveChapter5`, `VellmarkManager` (arrival, district name on the HUD).
- First play: works (88 fps), 80 houses in the first pass (too few → block-fill pass added), lamps dim (→ 3.6/13 m), hero spawned on the bay floor (→ water volumes + pier spawn y). Rebuilding.
- Fixes while building: NavMeshModifierVolumes are only collected when they sit on a layer in the surface's layerMask (→ volumes on Ground); the district polygons leave slivers (→ `DistrictAt` falls back to the nearest district inside the wall); the block fill is now one 5.5 m grid over the whole walled city (manors on a checkerboard), oriented-box overlap (SAT) instead of circles; land outside the wall never dips under the sea.

### Vellmark play test, round 2 (2026-10-24 late evening)
- Walked the hero through every district (pier arrival y 0.43 ✓, market, Harbour, Guild Quarter, Crown Hill, Lantern Gardens, Lowtown, Rookery; 62 NPCs up, name plates, adventurer parties idling in the guild yard at night).
- Fixed from the screenshots:
  - Terrain alphamap was all-cobble (painted before `CreateAsset` → lost). Now the asset is created first, painted after, `SetDirty` — grass in the Gardens, dirt in the Rookery, flagstone on Crown Hill, sand on the shore all show.
  - NavMesh islands on every roof / box top / the fountain basin (the bake collects the Wall layer). `BuildRoofVolumes()`: a Not Walkable volume over every Wall-layer collider taller than 2.6 m from 2.2 m above its base (872 volumes), tree crowns whole, plus one over the fountain. Warps/SamplePosition no longer land people on roofs or in the fountain.
  - Tree crowns hid the hero in the Gardens: `CityKit.Tree` now adds a SphereCollider on the crown (kept ≥ 2.3 m up so the bake ignores it) so the camera's OcclusionFader ghosts it like a wall.
  - Night too dark off the main streets: lamps on the lanes every 22 m (none in the Rookery, by design) and one by every landmark door → 102 lamps.
  - Windows glowed by day: `WindowGlow` on the Vellmark Manager switches the "VM Window Lit" emission with `DayNightLighting.LampsOn` (new static).
- Title screen rule for Chapter V done: `TitleScene.SaveInChapter5` (scene Vellmark or flag `chapter5_started`), `LoadVellmark()` backdrop (camera circles the market square at 19:36, lamps lit), subtitle "Chapter V · Vellmark", music `MusicKind.TitleVellmark` (stately G-major processional); in-city music `VellmarkDay` (brisk market tune) / `VellmarkNight` (hushed), village/night ambience.
- Round 2 follow-ups: the terrain paint really was lost on save (painted mid-build, any order) — now `PaintTerrain()` runs last on the saved asset and persists (checked after a forced reimport: cobble 4123 / grass 35957 / dirt 1735 / flagstone 1640 / sand 22081 cells). Gardens thinned (60 smaller trees, 5 m apart, none within 9 m of the pond) so the camera sees through. `TitleScene.DebugChapter` (EditorSessionState, dev only) lets a title backdrop be checked without touching the save — Chapter V title verified: cathedral, square with the evening crowd, "Chapter V · Vellmark". 117 EditMode tests pass; editor left on Title.unity.
- 2026-10-24 20:30 — **Piers were dead ends** (user report: can't step off the pier into town). Two causes: the 1.1 m quay parapet around the basin ran straight across every pier root, and each pier deck ended right at the basin edge, where the terrain falls into the bay over ~1.5 m — a strip with no NavMesh between deck and street. Fix in `VellmarkBuilder`: the parapet has a 7 m opening at each pier; the decks run 3.5 m onto the quay at y −0.05 (small step up from the street). All three piers now have a complete path to the market square (122–141 m), and in play the hero walked from the arrival spawn into the Harbour on his own.

### 2026-10-24 night — Vellmark walkability round (user play-test reports)
- **Piers** were dead ends: quay parapet opened 7 m at each pier, decks run 3.5 m onto the quay at y −0.05. All three piers path to the square.
- **Bridges**: each end on the ground of its own bank (tilted on Crown Hill's slope), landings kept clear of houses; the park bridge moved upstream (its north end landed in the pond). After the bake every bridge is checked: all four cross in 21 m.
- **City wall down to the ground**: `GroundedWall` cuts stretches into ≤ 6 m pieces, foot 1.5 m under the lowest ground, top at the high end + 7 m (a piece placed from one end's height floated over dips). Towers stand on their lowest side. Gates were turned 90° (standing across the opening, gaps both sides) — fixed. `SealWallGaps` walks the wall line after the bake and seals any inside→outside walk ≤ 25 m with a 5 m piece (found one, by the south gate).
- **River and pond**: stone-walled channels now (`BuildEmbankments`, 213 segments, from −2.9 m up flush with the street) — the sloping banks under the water volumes looked like ground and weren't walkable. Water Not Walkable volumes kept under street level (their corners cut holes beside the river).
- **Edge of the world**: a ring of mountains (85 m, noise ridges) on the north, east and south from 115 m in, Not Walkable above 25 m, dirt texture above 9 m; the sea plane 4 km wide with a dark seabed, open water to the horizon.
- **Every visible ground is clickable**: `FindIslands` groups NavMesh triangles that can't reach the square; raised tops (stalls, crates) get Not Walkable volumes, cracks < 4 m² between houses too, bigger closed-in patches lose the nearest house, re-bake, repeat (0 patches left). `BuildRoofVolumes` now covers every Wall-layer box whole (foot to roof, rotated with it): the bake left a walkable layer inside boxes sunk into the terrain — that is how walks got through the city wall.
- **See-through buildings off in the city** (`OcclusionFader.OnlyMarked`, set by `VellmarkManager`; trees carry `OcclusionFadeAlways` and still ghost). Turn the camera with Z / X.
- **Clicks refused on a big detour** (`PlayerMovement.ClickReachable`, everywhere): route > 2× straight distance and > 15 m longer → "Too far round — find a closer way across."; no route → "You can't get there from here." `ClickWalkTests` (4). 121 EditMode tests pass.
- **District music**: `VmHarbour` (6/8 shanty), `VmGuild` (march), `VmCrownHill` (minuet), `VmGardens` (pastoral), `VmLowtown` (folk), `VmRookery` (sparse, wary); Old Town keeps VellmarkDay/Night. `VellmarkManager.MusicDistrict` follows the hero's district after 3 s there (no flip-flop on borders); the AudioDirector's 2.5 s crossfade does the rest. Harbour has sea ambience.
- **Character restyle (Chapters I–III)**: 31 recoloured KayKit textures (`Blender/vellmark/tex/c1_*, c2_*, c3_*`), Blender texts `c123_helpers` (beards, turbans, veils, bicorn, chef hat, beanie, straw hat, glasses, pipe, cane, staff, basket, ledger, ladle, spyglass, lantern, mug, flask, pitchfork, jar, pack, amulet, long cloak, tape, sash, hunch), `c123_build`, `c123_render`; mocks `Temp/Mock/mock15..19_*.png` sent for approval. Decisions: new chunky hero everywhere; desert = robes/head-wraps/veils; Aldric clearly sinister; Ch IV survivors = same models as Ch III.

### 2026-10-24 late — Chapter I–III character restyle implemented (approved mocks)
- **Models**: 31 KayKit-based people exported from Blender (`Art/Chapter5/V_c1_*/c2_*/c3_*.fbx`, 76 clips each; export via Blender text `c123_export`: NLA copied from the KK base rig per character, `mats_c123.json` written with every accessory material's colour/rough/metal/emission). Textures `Art/Chapter5/Textures/vm_c1_*.png…`.
- **Builder** `CharacterRestyleBuilder` (menu "Ashvale/Build Chapter I–III visuals…", and "Rebuild … prefabs (no reimport)" for a quick redo): imports, builds `Resources/Visuals/V5_c?_*.prefab`, points NPC definitions at them (Chapter I/II by id; `npc_crew_*`, `npc_voy_*`, `npc_c4_*` all share `c3_<name>` — the crew look the same on the quay, at sea and on the wreck; Ezra keeps C4_Ezra), writes `Resources/Visuals/NpcVisualTable` (npc id + display name + model name → prefab, 237 keys), wires V5_hero into GameRoot's Hero/Visual. `VellmarkVisualsBuilder.Import` now remaps by the materials actually in the FBX (Blender's `.003`, `.003.001` suffixes): anything `V_<npc>_mat…` is the body texture, the rest by base name from the JSON; prefabs are saved over the old asset (same GUID) so references survive. **All people prefabs scaled 0.87** (`BodyScale`): KayKit bodies are 2.0 m, the world (doors, cutscene cameras, colliders) was built for 1.75 m people; Vellmark's too, for consistency.
- **One look everywhere**: `CharacterVisuals` (Hero / Villager / ForName / ForNameOrVillager / DesertExtra) — `StoryScene.Actor` resolves "HeroVisual" → V5_hero and named villagers → their model (no tint then; "Stranger" → Aldric), nameless villagers in Sunwell scenes (`SunscarScene.DesertPeople`) → desert people in turn; OpeningCutscene (Fennick, old hero Corwin = same body untinted), CutsceneGallery elder, VillageSiege elder, SiegeChaos crowd, PortBuilder quay sailors all go through it.
- **Gear on the KayKit body**: `KayKitRig.Ensure` plants stand-in bones (torso under spine at hip height, arm-right/left at the hands with the fist at the proxy, leg-right/left above the feet) each with a `RigProxy` (gearScale: torso 1.15×1.95×1.05, arms/legs 1.1, head 0.95) so `WornGearVisuals` and `HeldGear` keep working unchanged (Holder honours gearScale; gloves/grips sit at `fist`). Called from both Dress() paths and the cutscene actors. Verified in play: cap, tunic, boots, sword + torch on the hero in Ashvale; Brannoc/Lira textured in the guild hall; "Fennick & the stranger" runs with the new hero.
- Open: cutscene cameras were framed for shorter actors — at 0.87 the heads sit close to the frame top in some shots; fine-tune per scene if it bothers. Chapter 2 Villager extras carry props (basket/spear) since they reuse the named models.
- Verified after the 0.87 rescale: "A ship!" (Captain Holt in her bicorn opposite the new hero on the quay) frames well. 121 EditMode tests pass. Editor left on Title.unity.

### 2026-10-25 — Cutscene fix round (user's list, chapter-number convention 1-1 … 4-9), all verified in the gallery by screenshot bursts
- **1-1 Opening**: well crowd are the restyled models (Marta, Tobin, Odo, Garrick, Pip, Elowen, Selwyn; gatherers Elin/Hobb/Ahrin); live `NpcBrain`s hidden for the scene so no stray villager stands by the path. The south gate has two oak leaves (`BuildGate`, GateX 20.5–27.5, z −42) that swing outward 100° 1.2 s before the cart and shut behind the newcomer. The cart is the new Blender **covered wagon + one horse** (`Blender/Wagon.blend` → `Art/Props/Wagon.fbx` → `Resources/Visuals/Wagon.prefab`, horse leads +z, dark materials ×1.45). Cart camera moved over the road (the old start was inside the corner house); the "I'll do it" push-in moved beside Fennick (at 3.4 m it went through him).
- **2-1 Waking**: shot 1 hangs over the rig's `head` bone from the feet side (face, not crown); while he sits up a new shot backs off in front of him at face height (the old one followed the head up and ended on the crown).
- **Chapter II**: `Cutscene.Say` now turns the speaker toward the hero (`FaceTheHero`, hero = actor named `HeroActorName` else `Hero.Current`) unless `cs.SpeakersKeepFacing` — the Elder faces the player in every Sunwell scene.
- **Fishmen**: `AnglerVisual` everywhere (window scene, tide spawns, coast builder enemies `Fishman`/`DeepFishman`), `FishmanLook.Dim` = marsh-dark, no glow; the glow is only `FishmanBrain.Frenzied` / full moon.
- **3-7 A ship!** rewritten: before dawn (hour 5.2, `LighthouseLamp.ForceLit`) wide from the water — the dark ship, one lantern, the beam sweeping; then the three at the rail lantern-lit (Hal, Edda, Captain: "Dead lights don't turn… we go in at first light"); morning sail-in, "A ship!", mooring. No captain dialogue there: `ShipGreetingCutscene` (flag `ch3_ship_greeted`) plays when the hero comes within 7 m of the gangway (`RescueShip.Update`), crew near the quay hidden for it. The gallery entry plays both.
- **3-8 Farewell**: Tobias at the west pane (277.5°, between the posts at 270°/285°, clear of bookcases and rocking chair), faces the ship, waves (Cheer) through the glass; camera square on from outside at r 10.
- **3-9 Ghost ship**: `VoyageManager.DriftSpeed 0.35` when not sailing; the scene calls `SetSailing(false)` first — the water barely moves.
- **3-14 She goes down**: the rail shot is now outboard of the galleon (her own −x: he stands at the port rail; "toward the wreck" lies astern by then), hero + survivor at the rail with the sea beyond — never inside the deckhouse/rigging.
- **4-1 Adrift**: buddy stands beside each thing at its renderer extent + 0.9 m, camera on the pair's midpoint — visible next to tent, barrel, filter.
- **4-4/4-6**: Ezra resolves to `C4_Ezra` by name and id in `NpcVisualTable`; restyle builder leaves `npc_c4_ezra` alone.
- **4-9 City of Adventurers**: `LowerBoatCutscene.Finish` travels to the real **Vellmark** with arrival `harbour_arrival`; `HarbourCutscene` rows in through the sea gate across the basin to the middle pier (cathedral as the first sight), quay NPCs hidden (copy of `NpcBrain.All` — disabling removes from the list; the enumeration exception blacked the scene out) and restored in Finish. Dummy city only as a fallback.
- Cutscene notes: a new `Cutscene` starts with its veil black — any scene launched out of gameplay must fade in itself (the greeting didn't). 121 EditMode tests pass; editor on Title.unity.

### 2026-10-25 — Cutscene fix round 2 (user play-test of round 1)
- **1-1**: the Town scene's own solid "South Gate/Gate" slab stayed in the opening behind the leaves — hidden for the scene (restored in Finish), its material used for the leaves; the open gate shows the road, trees and sky.
- **2-1**: `StoryScene.Spin` rotated about Z (a roll) — he turned face-down into the sand after standing ("falls and dies"). Now yaw.
- **Chapter II Elder**: `Cutscene.FaceTheHero` is now a standing lock: speakers turned toward the hero are re-faced every LateUpdate for the rest of the scene (a live NpcBrain turned back to its spot a second later).
- **4-1**: the buddy stands at the thing's extent + 1.3 m; the camera swings 40° round to his side of the pair so he's always the nearer one (he stood behind the filter barrel).
- **4-8 By Moonlight**: `GhostShipManager.FogCleared` (honoured by the manager's fog and `DeckFog`) + full moon for the scene — no fog at all. In the gallery the scene ends on its own; in play it still travels on to the harbour (that's the chapter's end).
- **4-9**: the survivor was missing in the middle seat in Vellmark — `Chapter4Content.buddies` (9 npc_c4_* defs, filled by Chapter4Builder and now) and `SavedBuddyId` from the `ch3_buddy_id:` flag, so the harbour scene finds him without the ghost-ship manager.
- **Rowing**: `RowingPose` on the boat root (4-8 and 4-9): every seated actor facing aft gets arms and back swung on the stroke in LateUpdate, the oars sweep on the same stroke; `rowing` eases to 0 for the glide to the pier.

### 2026-10-25 afternoon — oars, Chapter 0 started (compiled, built and played through, see the 14:30 note)
- **4-9 oars**: the oar is now a pivot at the gunwale with a 0.35 m handle inboard and the loom + blade outboard (`ShipEscape.MakeBoat`) — the old centred shaft went through the middle rower.
- **Decision (user)**: Chapter 0's "skills" are the six attributes. Chapter 0 starts every attribute at 1 with 24 points, `CharacterStats.AttributeCap = 5` (`CanSpendOn`, the character window hides "+" at the cap); raising all six to 5 = exactly the Chapter I start. No spells at the start (`SkillCaster.ForgetAll`); the cellar chest holds **both** old books (Fireball + Chain Lightning) so he leaves with Chapter I's Q/E spells.
- **Chapter 0 built so far** (needs compile + "Ashvale/Build Chapter 0" + play test):
  - `GameSession`: `HomesteadScene`/`ArriveChapter0`, `BeginNewGame` → `BeginChapter0()` when the scene exists; `BeginChapter1()` after the departure (flag `chapter0_done`, cap off, `q_ch0*` quests dropped, Town `ArriveNewGame` → the old Chapter I opening); `ApplyChapterRules()` on load.
  - `Homestead/HomesteadMap` (all positions), `HomesteadThing` (clickable id → manager), `HomesteadManager` (arrival, quest chain `q_ch0_wake → breakfast → cellar → spellbook → practice → chores → bedtime → departure`, each a Flag-objective quest that hands itself in and starts the next; the cellar goes pitch dark via ambient; dummy = `Damageable` with `HealthFloor 1`, hit/cast tracked by damage type; pantry gives bread, hatch/ladder teleport, chest gives the books, harness peg, apple tree, horse visit, whistle item `item_horse_whistle` used from the bag calls `HomesteadManager.Whistle`, harness `item_horse_harness`; bed = `HeroRest.SleepAtHome`).
  - `Cinematics/Chapter0Cutscenes`: `HomesteadOpening` (0-1 pond → horse → house → bed monologue → "CHAPTER 0 · The Quiet Life") and `HomesteadDeparture` (0-3, wagon rolls down the road → `BeginChapter1`). Gallery: "CHAPTER 0" page with both (`OnHomestead`, spawn `gallery_homestead`).
  - `Editor/HomesteadBuilder`: scene `Scenes/Chapter0 Homestead/Homestead.unity` — grass plane, 52 m clearing closed by a hidden Wall ring, ~900 Kenney trees outside it with a road corridor, box house (roof OcclusionGroup, bed/pantry/stove/table), cellar room under the yard (chest, ladder, roof hidden while inside), yard fence (Kenney fence pieces + hidden walls, gate), well, woodpile, garden beds, training dummy, parked Wagon (horse part hidden), stable with harness peg, fenced meadow with trough and a **box horse** (placeholder), pond disc + pier + Campfire service point, apple tree/berry bush things, wolf-den rocks, road + fallen log. Data: items `item_book_skill_fireball_1/_chainlightning_1`, `item_horse_harness`, `item_horse_whistle` (icons made as PNGs in Art/Resources/Icons), the 8 quests; all appended to GameDatabase.
  - Title: `TitleScene.SaveInChapter0` + `LoadHomestead` backdrop (camera circles the house at 7:30), subtitle "Chapter 0 · The Quiet Life" (DebugChapter 10 previews it).
- **Not done yet (next session)**: compile + build + play through Part 1; **Part 2** fishing from the pier + cooking at the fire pit (the Campfire service is there, WaterFishing isn't wired to the pond), berries as food; **Part 3 wolves at dusk** (cutscene, 2–3 wolves targeting the horse with a health bar, checkpoint/restart) — the chores quest currently goes straight to bedtime; dusk is not forced; horse model (use the wagon's horse as its own prefab) and the horse walking to the cart after hitching; a real "pitch black" cellar (only ambient is dimmed — check the sun doesn't light it through the hatch); Chapter 0 music/ambience; title music for Chapter 0 (uses Chapter I's).
- **Chapter V logic**: nothing started (user chose Chapter 0 first). Plan in `ashvale-chapter5-story.md`.

### 2026-10-25 14:30 — Chapter 0 verified in play
- Compiled clean; scene built with "Ashvale/Build Chapter 0" (1379 objects, NavMesh reaches door/hatch/dummy/stable/horse/pier/fire/apple; the log and the cellar are cut off as meant). Played the whole loop from the Homestead scene: opening cutscene → "Itchy Feet: Up" → breakfast → hatch + torch → chest (books) → Fireball read lands on Q by itself → points capped at 5 each → dummy hit + cast → chores → bed → whistle (the horse trots over) → harness → departure cutscene → Ashvale loading → the Chapter I opening. 
- Fixed on the way: manager references were C# properties (lost on scene save) → serialized fields; roofs are Wall-layer colliders so the OcclusionFader ghosts them (interior visible); the cellar moved out of the ground to a room in the forest at (−7, 0, 95) — the camera couldn't see into a room under the ground plane — with `DayNightLighting.Underground` fading sun + ambient to black while there (only the torch lights it); he wakes hungry (satiety 0.45, set a second after the hero's Start fills the needs); bed at night sleeps until 7:00; pond = thin Wall disc through the ground plane (not walkable), pier deck raised 0.26 m above it.
- Not tested: New Game from the title (the save must not be touched); the Chapter 0 title backdrop. Still open as listed above (fishing/cooking, wolves at dusk, forced dusk, real horse model, music).

## 2026-10-26 — Steam release track: code review, bug fixes, release basics (phase 1)
- **Decision (user)**: Ashvale is no longer a hobby project — it goes to **Steam**. Studio **MJStudio**, product **Ashvale** (`PlayerSettings`), Steamworks.NET to be integrated, Cutscene Gallery becomes an Extras unlock (only watched scenes), refactoring step by step.
- **Code review** (all 374 files, ~73.6k lines): overall 6/10. Strong: dungeon generation (8), save system (7), cutscene framework (7). Weak: coupling via static `Current` singletons and god classes (`DungeonManager`, `HeroInventory`, `GameSession`), copy-paste between chapters and editor builders, runtime material/mesh leaks, no PlayMode / old-save / data-integrity tests.
- **Bugs fixed**: quick slots duplicated a linked kind (waterskin, oil) on every load (`QuickCounts` saves only real stacks, `RestoreQuick` ignores counts for non-holdable kinds — old saves are cleaned); Collect objectives, dialogue and crafting checks count quick-slot items (`HeroInventory.CountOf/CountMatching`), `RemoveMatching` all-or-nothing incl. quick stacks, `QuestLog.TurnIn` refuses when the items are gone; hero lost after "By Moonlight" (kept + restored, harbour scene finds an inactive hero); `StoryScene.Complete` stops the scene's own coroutines (skip); `GhostShipManager` unregisters all 4 dialogue actions and resets `FogCleared`; Spider Queen restores the original `fixedDeltaTime` (also on disable mid slow-mo); `EnterFloor` in try/finally (`IsLoading` never sticks); `CaveGenerator` logs an error when all attempts fail.
- **Leaks**: new `Core/RuntimeAssetOwner` (`Own(go, asset)`) destroys runtime meshes/materials with their object — dungeon chunk meshes, boss web material, sandworm and sand-ball materials. Use it for every new runtime `new Material`/`new Mesh`.
- **Shaders**: new `Core/ShaderLibrary` (Lit / Unlit / ParticlesUnlit / Sprite, cached, logs + falls back instead of `new Material(null)`); all runtime `Shader.Find` calls go through it (built-in `Standard`/`Unlit/Color`/`Particles/Standard Unlit` fallbacks removed). URP Unlit added to Always Included (Particles/Unlit was already).
- **Save folder**: `LocalLow/MJStudio/Ashvale`. `SaveSystem.DefaultPath` copies the old `DefaultCompany/MJ3D` save + .bak once if the new folder has none (copy only, never overwrite). Verified: the user's save copied and reads. PlayerPrefs (volumes, keys) are per product name: settings start fresh once.
- **Build**: `Editor/ReleaseBuild` — menu Ashvale/Build/Windows Release | Development → `Builds/Windows[-Dev]/Ashvale.exe`; release leaves out `Scenes/Dev/*` (Sandbox).
- Tests 123/123 (new: turn-in refused without items, legacy save copy).
- **Next**: Cutscene Gallery as Extras (needs entry → cutscene-name mapping + a global "seen" list), Steamworks.NET (SteamManager, Cloud), test build to catch stripped shader variants, then shared helpers → split HeroInventory/DungeonManager → chapter rules out of GameSession.

## 2026-10-26 evening — Steam track phase 2: Extras gallery, Steamworks, first build, cleanup
- **Extras gallery**: `Cinematics/SeenCutscenes` (global `seen_cutscenes.json` beside the save, not per save) is marked in `Cutscene.Begin` (not while testing). `CutsceneGallery.SeenAs` maps every gallery entry → its cutscene's Launch name (ending screens → the chapter's last scene); a player sees watched scenes + every scene of chapters the save has left behind (`TitleScene.SavedChapter()`), locked ones show "? ? ?"; editor/development builds show all (`ShowsEverything`). Title menu: **Extras** (when there is a save or a seen scene) loads the gallery scene. **Every new cutscene: add its gallery entry AND its `SeenAs` key** — `GalleryTests` fails otherwise.
- **Steamworks.NET 2025.164.1** (git package, MIT). `Platform/SteamService` boots before the first scene, `SteamAPI.Init`/`RunCallbacks`/`Shutdown`, `Ready` false without Steam (game runs anyway), `Unlock(achievementId)`. **`SteamService.AppId = 480` (Spacewar test) — replace with Ashvale's App ID** when the store page exists. Steam Cloud: use **Auto-Cloud** on the Steamworks site (root WinAppDataLocalLow, path `MJStudio/Ashvale`, files `ashvale_save*.json*` (4 slots since 2026-10-27), `seen_cutscenes.json`). Dev builds get `steam_appid.txt` beside the exe; it's git-ignored.
- **First build**: Development build OK (14 scenes, 442 MB, 19 min first time, shader variants). Smoke run: title loads, `[Steam] Ready`, no errors in Player.log, save untouched. Don't upload `Ashvale_BurstDebugInformation_DoNotShip`.
- **Cleanup**: `Core/RuntimeMaterials` (Lit/Unlit/SharedLit) replaces 13 copied material helpers; `UI/UIFormat.Percent` (cached strings, no per-frame garbage in SurvivalHud); `OcclusionFader` ghosts per renderer (no shared-alpha fight, no per-frame `sharedMaterials` alloc, ghosts destroyed); `Editor/BuilderUtil` (`NewEmptyScene`/`OpenScene` ask to save unsaved scene edits; 23 tools use it); no more reflection (`SpiderQueen.SetTelegraph`, `DungeonManager.EnterFloorForTest`); captain rally on its own timer (ran every frame in wind-up); boss pools/globs/geysers stop when the boss is dead (`EnemySkillSet.OwnerGone`); `HeroRest.OnDisable` un-freezes needs/saving if a rest is cut off; `EventBus` keeps handler arrays (no alloc, one throwing handler is logged and the rest still run); `QuestLog` loops over a snapshot (a handler may hand in / start quests); siege scream picked one villager twice.
- **Tests 129/129** (new: GalleryTests ×2, DataIntegrityTests ×2 — unique ids, quest references resolve; EventBusTests ×2; test ScriptableObjects now destroyed).
- **Play test (editor, save backed up, unchanged after):** Homestead: opening skipped (skip fix OK, scene recorded as seen) → whole `q_ch0_*` chain via `HomesteadManager.Mark` (QuestLog snapshot + EventBus OK, quests hand themselves in) → Departure skipped → Town + Chapter I Opening, no errors. Quick slots live: an old-style waterskin count no longer makes a phantom stack, `RemoveMatching` takes bag + quick and refuses short. Dungeon: floors 1 → 2 → 1, mesh count stable (686/695/689, before: +~60 per floor), hero on NavMesh with input. Title: Extras shows, opens the gallery.
- **Editor crash found and fixed**: `LoadingScreen` called `Shader.WarmupAllShaders()` — unsupported on DX12 ("incompatible keyword space", "d3d12: missing constants buffer entry") and the editor crashed in `ConstantBuffersD3D12::ResizeConstantBuffers` while the title loaded (also the likely cause of the 2026-10-23 crash). Now only on DX11/OpenGL. Steam is also off in the editor (`SteamService.InEditor = false`) — its overlay would hook the editor's DX12 device; builds use Steam.
- **Next refactor phase** (needs play tests after each step): split `HeroInventory` (quick slots / consume / wear / item actions), split `DungeonManager` (prop spawning, hold stage, boss setup), move chapter rules out of `GameSession` (BeginChapterN, AfterDeath, SaveBlockedReason) into the chapter managers, shared `BuilderUtil` helpers for `Box`/`Mat` in the editor builders, settings menu (resolution / window mode).

## 2026-10-26 late — Steam track phase 3: big classes split, item uses registered by their features
- **`Items/ItemUse`**: what a special bag item does is registered by the feature that owns it (`[RuntimeInitializeOnLoadMethod(AfterAssembliesLoaded)] static void RegisterUse()`): SketchMap, WorldMap, CampTent (kit), Corpse (ships key), HomesteadManager (whistle), HoldChart (chart + loose leaves by rule). `HeroInventory.UseOrEquip` no longer names chapter items; `HeroInventory.Owner` = the hero. **New usable item → register it in its own feature**, not in HeroInventory.
- **Partial-class splits (no behaviour change, same script GUIDs):** `HeroInventory` 1075 → core 535 + `.QuickSlots` + `.Consumables` (potions, books, teleport scroll, lights, drinks) + `.Wear`; `DungeonManager` 1215 → core 368 + `.Props` + `.Enemies` + `.Hold` (Chapter IV hold + Hold Chart) + `.LightAndMap`; `GameSession` 717 → core 445 + `.Chapters` (new game, BeginChapter0–4, chapter rules) + `.Checkpoints` (dungeon entry, village exit, dusk, coast, camp) + `.Death`.
- Play-tested: whistle from the bag (registry: 6 ids + leaf rule), dungeon floors 1 → 3 (46 / 30 enemies, chests, hero on NavMesh), no console errors; save unchanged; editor left on Title. Tests 129/129.
- Still to do for Steam: settings menu (resolution, window mode, VSync — the window is 1024 wide and not resizable), real App ID + Auto-Cloud on the Steamworks site, achievements list, release build check.
- **Settings for Steam** (same evening): `GameSettings` gains `WindowMode` (Borderless default / Exclusive fullscreen / Windowed; old "fullscreen" pref maps over), `Resolution` (0 = monitor's; list from `Screen.resolutions`, ≥1024×600, deduped), `VSync` (default on), `FrameLimit` (0/30/60/120/144/165/240, only with VSync off). `Apply` only calls `Screen.SetResolution` when mode/size really changed (it also runs on a volume change) and never in the editor. Settings panel rows: Window, Resolution, VSync, Frame limit (title + pause menu). PlayerSettings: resizable window, FullScreenWindow, native resolution by default.
- **Achievements** (`Platform/Achievements`): earned from story flags (`StoryFlags.Raised`, fired only when a flag newly turns on in play, not on load) and hero levels (`LevelUpEvent`); `Achievements.Sync` on `LoadGame` grants what a save already earned; nothing in the gallery/tests. Without Steam `SteamService.Unlock` logs `[Steam] (offline) achievement …`. `AchievementTests`: ids unique/`ACH_*`, every flag appears in the scripts. **Create these on the Steamworks site with the same API names** (hidden = spoiler):
  ACH_QUIET_LIFE (chapter0_done) · ACH_REGISTERED (guild_registered) · ACH_QUEEN (queen_dead) · ACH_CHAPTER_1* (chapter1_done) · ACH_SANDWORM (sandworm_dead) · ACH_TEMPLE_WARDEN (temple_warden_dead) · ACH_CHAPTER_2* (chapter2_done) · ACH_LIGHTHOUSE (ch3_lamp_lit) · ACH_ADRIFT* (ch4_arrived) · ACH_GHOST_CAPTAIN* (c4_captain_dead) · ACH_GREAT_GHOST* (c4_great_ghost_dead) · ACH_ESCAPED* (c4_escaped) · ACH_VELLMARK* (ch5_arrived) · ACH_LEVEL_10 / _25 / _40. (* hidden) — **plus 10 more from 2026-10-28, see that day's "Steam achievements" section.**
  New story milestone → add an `Entry` (never rename an id that has shipped).
- **Old-save fixtures** (`Tests/EditMode/SaveFixtures/`, copies of the developer's saves: ch1_town_lvl9, ch2_desert_lvl14, ch2_late_lvl28, ch3_coast_lvl28, ch4_galleon_lvl35, ch4_galleon_lvl44; never edit them). `OldSaveTests`: each parses and every item / quest / skill id it holds still exists. **When a chapter ships, add a fixture from it.**
- Overflow items from an old save (pack smaller than the save's contents) drop beside the hero once the load's travel is over (was a fixed 1.5 s — a slow load lost them). Dead code removed (`Cutscene.Vowel`, coroutine-that-only-yield-breaks `Fear`, `x ? a : a` branches); a `SendMessage("Shake")` to the camera (no such method) removed — the slam already shook via `AddTrauma`. Tests 138/138.
- Review items left (low priority, editor-only or theoretical): builders' copied `Box`/`Mat` helpers (move to `BuilderUtil` when touching a builder), `Batch19Pass` reimport order (unverified), `CombatQuery`'s shared buffer is not re-entrant.

## 2026-10-26 night — Chapter 0 Parts 2 + 3: supper from the pond, wolves at dusk (built, play-tested)
- **Flow**: after Practice, `q_ch0_chores` (harness, apples, horse — unchanged) and the new **`q_ch0_supper`** run side by side ("Supper From the Pond": catch a fish `ch0_fished`, cook it at the fire pit `ch0_cooked`). Both handed in → dusk (clock to `WolvesAtDusk.DuskHour` 18.5) → **`q_ch0_wolves`** ("Protect your horse", `ch0_wolves`) → `q_ch0_bedtime` as before. `HomesteadManager.StartNext` replaces the strict chain; `CatchUpNewSteps` on load: a save in the middle of the chores gets the supper, a save at dusk gets the wolves again, saves already at the old bedtime keep the old way. Quest ids only added.
- **Fishing**: the pier end ("pier" thing) starts fishing with the old rod that lives there (`FishingSpot.rodHere`; new `Water.Pond` + `waterLevel`; `FishingGame.PondCatch`: trout, now and then a boot). New items `item_fish_trout_raw` → `item_fish_trout_cooked` (herring numbers + icon, greenish tint). Cooking anywhere now publishes **`FoodCookedEvent`**; `CoastManager` turns it into `ch3_cooked` only in Saltreach (it used to be set by any fire in any chapter), the homestead into `ch0_cooked`.
- **Wolves at dusk** (`Homestead/WolvesAtDusk` on the manager): cutscene 0-2 `WolvesAtDuskCutscene` (howl, forest edge, three wolves out of the trees, the horse rears; in the gallery and `SeenAs`), then 3 `enemy_wolf` (new `Data/Enemies/Wolf.asset`, 60 HP, 7 dmg, relentless, **0 XP** — level 1 all chapter) spawned just inside the clearing (the den is past the hidden ring at 52 m — spawned there they had no path), `AltTarget` = the horse (runtime `Damageable`, 450 HP, boss bar "Your horse"), Siege music. All dead → `ch0_wolves`, bodies stay to loot. Horse dies **or the hero dies** (`GameSession.AfterDeath` → `WolvesAtDusk.HandleDeath`) → cutscene + fight again, hero revived at the yard gate. Saving is blocked during it.
- **Art (temporary, allowed while prototyping)**: the wolf is the Jackal primitive body in blue-grey; `creatureModel = "Wolf"` — **a Blender wolf at `Resources/Creatures/Wolf` replaces it automatically** (fight and cutscene). The horse is still the box. Both need Blender models + the user's approval before Chapter 0 is "done".
- Builder: `HomesteadBuilder.BuildData` makes the trout, the two quests and the wolf; the scene build wires `enemyPrefab` + `wolf` (already wired in the saved scene, no rebuild needed).
- Play-tested in the editor: chores + supper side by side, pier fishing starts, trout → cooked (no `ch3_cooked`), dusk + cutscene, wolves path to the horse and bite, horse death → restart, hero death → revive + restart, all wolves dead → bedtime. Tests 138/138, save unchanged, editor on Title.
- **Same night, Chapter 0 polish**: homestead music (`MusicKind.HomesteadDay` — a slow folk air in G — and `HomesteadNight`, village/night ambience; the scene had no music at all) and `TitleHomestead` for a save still at home. Berry bush gives 6 `item_wild_berries` once (half an apple's food). The title's save line names every place (`TitleMenu.PlaceName`: homestead, galleon, hold, at sea, Vellmark were all shown as "Ashvale").
- **New Game from the title tested** (save backed up, restored byte-identical after): title → New Game → Homestead + opening, cap 5, level 1, HomesteadDay music, no errors; Save → Quit to title: the Chapter 0 backdrop ("Chapter 0 · The Quiet Life", the homestead behind the menu) and its music. Seen: the house roof is a single tilted plane — the box house is a stand-in (Blender house still to do, like the horse and the wolf).
- Chapter 0 still open: Blender models (house, stable, horse, wolf — user approval of renders), optional chores (fence, wood) if wanted.

## 2026-10-26 late night — Chapter 0 animals: Blender wolf + horse (approved, in the game)
- **Wolf** (`Blender/Homestead_Animals.blend`, collection `Wolf`; editable skin-modifier source in `Wolf_source`): stylized low-poly, 3.9k tris, parts named for `CreatureVisual` (root `Wolf` → `Body` with ears/eyes/nose/ruff joined, `Leg_L0/R0` front, `Leg_L1/R1` hind with pivots at the top, `Tail`), materials `Fur_Wolf` (tinted by the enemy colour), `Eye_Wolf`, `Nose_Wolf`. Exported to **`Art/Resources/Creatures/Wolf.fbx`** → the fight and the 0-2 cutscene use it automatically (`creatureModel = "Wolf"`). Verified in play: right facing, legs move, size next to the hero.
- **Horse** (`Blender/Horse.blend`): one continuous body built from **metaballs** (legs and tail blend into the trunk — separate skin parts showed seams, the user flagged the tail and the hind legs), converted + decimated to 6.2k tris; ears/eyes/mane/hooves joined into `Body`. Exported to **`Art/Props/Horse.fbx`**; Unity materials `Art/Props/Horse Materials/Horse_*.mat` remapped on the importer (FBX colours import too light: coat 0.665 instead of chestnut 0.40). `HomesteadBuilder.Horse()` uses the model (`HorseModelPath`), the box horse only as a fallback; the saved Homestead scene already has it (children replaced, CapsuleCollider kept).
- **Export lessons**: nested children (Body → ears…) at an identity location came out in Blender axes with `bake_space_transform` — join them into the part and give each part a non-zero origin (as `Rat.fbx`). Object names are global per .blend: one animal per file (or unique names). Skin-modifier branches don't fuse into one shell; metaballs do.
- Previews in `Blender/previews/` (wolf_*.png, horse_*.png). Still a stand-in in Chapter 0: the house (box house, its roof is a single tilted plane).
- **Homestead house** (`Blender/Homestead_House.blend` → `Art/Props/HomesteadHouse.fbx`, approved): log cabin, same footprint as the box house (9×7 m, walls 3.4, ridge 5.6), crossing log corners, stone foundation + step, plank door frame (door standing open inside), side windows with shutters, gable window, two-tone shingle rows, stone chimney. Two parts: `Shell` and `Roof` (gables, ridge, chimney). Unity materials `Art/Props/House Materials/House_*.mat` remapped. `HomesteadBuilder.DressHouse` hides the box walls/roof renderers (their colliders stay: NavMesh + the camera's see-through fade) and puts the model's `Roof` under `Roof Group` (OcclusionGroup) — verified in play: the roof fades and the room shows. Applied to the saved scene.
- Noticed, not touched: the parked cart in the yard shows the wagon model's own horse (dev-status said its horse part is hidden). Chapter 0 stand-ins left: furniture (bed, pantry, stove, table), stable, well, dummy, pier.

## 2026-10-26 night — "work through it all" run (user: no stops; Blender approvals batched at the end)
- **Cart horse fixed**: the parked cart showed the wagon model's horse — `HideCartHorse` matches the real part names (`horse_*`, ear, leg, hoof, mane, tail, collar, trace; the old search for "Horse" never matched). 21 parts hidden in the scene.
- **Chapter 0 props in Blender** (`Blender/Homestead_Props.blend`, helper text block `proplib`, previews `Blender/previews/prop_*.png`) → `Art/Props/Homestead/*.fbx`: Bed, Pantry, Stove (glowing firebox, pipe), Table (+ bench), Well (stone ring, plank roof, windlass, bucket), Dummy (straw body, rope bands), Trough, Hatch, Pier (planks, stringers, piles), Stable (board walls + `Roof` part under the stable's OcclusionGroup). Shared Unity palette `Art/Props/Homestead/Materials/Prop_*.mat` remapped into every FBX. **`Editor/HomesteadDressing`** (menu Ashvale/Chapter 0/Dress…, also called by the builder): hides the stand-in boxes' renderers (colliders and click targets stay) and places each model. **Awaiting the user's approval (batched)** — to undo one: delete its "(model)" object and re-enable its boxes' renderers.
- **Optional chores**: "Chore Fence" (a yard fence section, broken/tilted ↔ mended Kenney piece, flag `ch0_fence`, stays mended on load) and "Chore Woodpile" (−25 stamina, flag `ch0_wood`). No quest, no new item ids.
- **Wolf colours**: Unity materials for `Wolf.fbx` (`Art/Creatures/Wolf Materials`: amber emissive eyes, dark nose; fur still tinted by `CreatureVisual`).
- **Release build**: `Builds/Windows/Ashvale.exe` (Ashvale/Build menu, `ReleaseBuild`), built 2026-10-26 20:26; Dev scenes excluded.

## 2026-10-26 night — Chapter V duel system: the Mira Vesk trial (built, play-tested in Vellmark)
- **`City/DuelController`** runs one 1v1 duel (design: ashvale-chapter5-story.md "1v1 fights" / "Duel AI"). `Begin(spec, onDone)` → **preparation stage** (panel: title, opponent · rank · place, hint, rules; "Enter the arena" / "Not now"; skills and gear can be changed, hero at full health) → **fight**: the opponent spawns from a *copy* of its `EnemyDefinition` with health = hero max HP × `healthVsHero` (3) and damage × `damageVsHero` (0.07), 0 XP, no loot; boss bar, Boss music, **items locked** (no potions/food), saving refused (`GameSession.SaveBlockedReason`), arena walls ghost (`OcclusionFader.OnlyMarked` off for the fight, restored after).
- **Yield, never death**: both fighters get `HealthFloor = 1`. The yield is **latched on the blow that reaches the floor** (`Damageable.Damaged`): polling `Health <= 1` failed because regeneration lifts the hero off 1 HP within a frame or two. Hero yields → 1.8 s → back to preparation at full health ("Back for more? Good."). Opponent yields → her brain and skills stop (no Second Wind after the yield), `winFlag` set, `onDone(true)`.
- **`City/DuelSpec`** (who/where/how strong/skill set/lines/flag), **`City/Duels.MiraTrial()`** (flag `ch5_trial_won`, the arena landmark at (42.5, 0, 112.5)), **`City/MiraSkills`** (feint → lunge, lunge, hit-and-jump-back, Second Wind below 40 % — broken off by a >6 % hit; faster at 66 % / 33 % with a line each), **`City/DuelDodge`** (sidesteps the hero's projectiles: 20 % base, 0.3 s reaction, 2.2 s cooldown, +6 % per hit of the same element up to +30 % — vary the spells). `Projectile` exposes `DamageType` + `HitsEnemies`.
- Data: `Data/Enemies/DuelMira.asset` (`enemy_duel_mira`, body `V5_warrior_f` for now), `VellmarkManager.enemyPrefab` + `duelists` wired by `VellmarkBuilder.WireDuels` (saved scene already wired).
- Play-tested (Vellmark, play mode started in the scene — no save written): prep panel → fight (360 HP, 8.4 dmg, lines, telegraphs, walls fade); killing blow on the hero → yield → prep at 120/120, items unlocked; second try → she yields → `ch5_trial_won`, everything released (floor 0, input on). Tests 138/138, save unchanged, editor on Title.
- **Not yet hooked into the story**: nothing calls `DuelController.Begin` yet — next are the Act 1 quests ("Salt and Coin", "Rank E" registration, the paid trial "Prove It") that start it; Mira's own look later.
- **User decisions (2026-10-26)**: all 10 Chapter 0 Blender props **approved**. Mira's trial stays **in the arena** (guild adventurers in the stands). Vellmark taxes **light, flavour**: harbour fee 10 + tax 5, trial fee 30 + tax 10. Guild rank shown on the **character panel + a HUD toast** when it changes (saved as a number; old saves start with no rank); no chest badge for now.

## 2026-10-26 night — Chapter V Act 1 "Arrival": Salt and Coin, Rank E, Prove It (built, play-tested)
- **`City/VellmarkStory`** (static; registered by `VellmarkManager`): quest/flag/NPC ids, the light taxes (harbour 10 + 5, inn +5, trial 30 + 10) and the dialogue actions `vm_harbour_paid`, `vm_register`, `vm_trial`. On arrival "Salt and Coin" starts (once); it hands itself in when the fee is settled and a night is slept at the Drowned Gull.
- **Quests** (new ids, main): `q_ch5_salt_and_coin` (flags `ch5_harbour_paid`, `ch5_inn_night`), `q_ch5_rank_e` (`ch5_registered`), `q_ch5_prove_it` (requires Rank E; `ch5_trial_won`; +60 g, 250 XP). Extra flag `ch5_trial_paid`.
- **Rank = the existing one** (user decision): registering runs `QuestLog.ClaimPendingRank()` (Chapter II's banked points count now) then **`QuestLog.RaiseRankTo(E)`** (new: a floor, never lowers, `RankedUp` toast only on a change); winning the trial → `RaiseRankTo(C)`. Shown in the Quest window as before.
- **People** (`Data/Npcs/npc_c5_*`, dialogues `dlg_c5_*`): Harbourmaster Quint (beside the arrival spot; pay / "I've nothing" — let off, no softlock / "a tax for what?"), Hettie Brine at the Drowned Gull (runs `vm_inn`: **ServiceWindow "The Drowned Gull"** — room 10 g + 5 g city tax, meal, dish-washing for a free night when short; `HeroRest.RentRoom/WorkForRoom(cityTax, woke)` — the flag is set before the autosave), Odile Sparrow the guild clerk at the Guild gate (register → board talk: Vaelor's bounty, Ruler's Day tournament rank A only; trial offer — pay 40 g, or "can't afford it" sends you to Mira, who fights for free when bored; turn-in), Mira Vesk on the square between the Guild and the arena ("Let's go." → the duel; her NPC steps aside while her duel body fights).
- **Editor**: `Editor/VellmarkAct1` (menu Ashvale/Chapter 5/Add Act 1…; also called by "Build Vellmark" after the NavMesh bake): quests (+ GameDatabase), dialogues, NPC defs, 4 spots, spawner residents. Idempotent. Applied to the saved Vellmark scene.
- Play-tested (Vellmark, save backed up and restored byte-identical): quest on arrival → harbour fee 15 g → inn 15 g, 8 h sleep → Salt and Coin turned in → register (banked 120 points → rank E) → trial offer (30 g: the free path) → Mira → duel → win → rank C → clerk turn-in (+60 g) → Mira's "beaten" line. Tests **140/140** (2 new: `RaiseRankTo` floor, registering claims banked rank first). Editor on Title.
- **Open**: nothing in the game leads into Chapter V yet — the Chapter IV ending still says "Chapter V — coming soon" and quits to the title (the hand-over Ch IV → Vellmark is its own task). Also still: the Kraken tentacle trophy in the harbour, a physical guild board, Mira's own look (uses `V5_warrior_f`), a crowd in the stands for the trial.

## 2026-10-26 night — Chapter IV → Chapter V hand-over (play-tested)
- The Chapter IV ending screen (after the harbour scene in the real Vellmark) now offers **"Continue to Chapter V"** / "Quit to title" (was "Chapter V — coming soon"). Continue → new **`GameSession.BeginChapter5()`**: flag `chapter5_started`, quest log cleared except `q_ch5*` (rank points kept — banked ones too), travel to Vellmark at the arrival pier (`ArriveChapter5`; the harbour scene already set the clock to that morning).
- `VellmarkManager`: on the chapter's first arrival (no `ch5_arrived` yet, `chapter5_started` set) "Salt and Coin" starts and the game saves — **"Chapter V — game saved"** — so a load starts at the pier, not on the galleon. The title already shows Chapter V (backdrop, "Chapter V · Vellmark", TitleVellmark music) for such a save.
- Play-tested (editor start in Vellmark, save backed up/restored byte-identical): Ch IV ending → Continue → Vellmark reloaded, hero on the arrival pier beside Harbourmaster Quint at 08:12, the Ch IV quest gone, Salt and Coin active; the save itself was refused only because the session was started from the editor (from the title it saves). Tests 140/140, editor on Title.
- Note: "Quit to title" on that screen still leaves the last save on the galleon's deck (as Chapter III's ending does) — loading it replays the departure.

## 2026-10-26 late night — Chapter V Act 2, C → B: the guild job board + four district jobs (built, play-tested; Blender models pending)
- **User decisions**: Chapter II points **don't count** in Vellmark (follows the story doc): registration now calls new **`QuestLog.SetRank(E)`** (exact; banked points untouched). New enemies as **Blender models, renders batched**. Scope: board + the 4 C → B jobs (B → A next).
- **`City/GuildJobs`** (static): `TierC` = Fog Runners (Harbour, 120 − 30), The Bell Tower (Old Town, 140 − 35), Below the Graves (Lowtown, 130 − 32), What the River Brings (Lantern Gardens, 110 − 28); any **3 → `RaiseRankTo(B)`** (flag `ch5_rank_b`). **Levy**: 25 g every 3 days from rank C (numbers `ch5_levy_debt`, `ch5_levy_day`); debt **only** blocks taking new jobs; collected pay pays the debt first; the harbourmaster's "nothing to pay" now puts 15 g on the books (`vm_harbour_owed`).
- **Job board**: `City/GuildBoard` (click target in the Guild yard) → **`UI/JobBoardWindow`** (take / in progress / collect pay / done, rank progress, levy owed, Vaelor's bounty + the tournament notice). **Vesna Crane** + two levy guards by the board (`vm_pay_levy`).
- **Fog Runners** (`City/FogRunnersJob`): nights 21–4 at the north breakwater root (`vm_fog_landing`), sea fog; 3 lookouts (`enemy_c5_fog_runner`, sailor look) → **Ada Rook** appears (flag-gated NPC) → turn in (+60 g Watch bounty, `ch5_fog_turned_in`) or let go (`ch5_fog_let_go`, `ch5_lowtown_trust`); `ch5_fog_resolved` ends it. Barrels/chests (Kenney) at the landing.
- **The Bell Tower** (`City/BellTowerJob`): the tower door (`tower_door`) → the **belfry walk** (stone balcony round the tower at 21 m, own `NavMeshSurface` → `NavMesh-Belfry.asset`), 4 gargoyles + the Nest-Mother (boss bar) → `ch5_tower_cleared`; after that the trapdoor (`tower_stair`) opens **`UI/BelfryWindow`**: quick travel to 7 districts (+20 min) or the stair down.
- **Below the Graves** (`City/CatacombsJob`): the graveyard gate (`catacombs_gate`) → new expedition scene **`Scenes/Chapter5 Vellmark/Catacombs.unity`** (in the build; `DungeonConfig_Catacombs`, 2 floors, ghouls + rats, **the Gravewight**; exit `catacombs_exit`). New `DungeonManager` options: **`guildJob`** (no auto accept/hand-in — the board pays), **`lastFloorFind`** (the **Shrine of the Three**, `City/ShrineOfThree`, `ch5_shrine_seen`, in the far dead-end), **`climate`** off, **`arrivalPrompt/arrivalLine`**. Title/music/place name know the scene.
- **What the River Brings** (`City/RiverJob`): at the Lantern Gardens dock 3 **Violet Eels** → `ch5_river_eels`; the east-wall river grate (`river_grate`) → violet crystal silt, `ch5_river_source`.
- Editor: **`Editor/VellmarkAct2`** (menus "Add Act 2…" and "Build the Catacombs scene"; also called by Build Vellmark). Applied to the saved scene.
- **Fixed (old bug)**: Old Nettie's schedule pointed at `vm_fishing_dock`, a spot that never existed (pairs are numbered `…1/2`) — she never spawned. Now `vm_fishing_dock1` (builder + her asset).
- Play-tested (Vellmark, save backed up/restored byte-identical): board → take → Fog Runners at 22:00 (fog, lookouts, Ada, let go) → collect (levy taken from pay); tower climb, nest, cleared, belfry travel; catacombs in/out (floor 2: Gravewight + shrine; job stays Complete until collected); river eels + grate; 3rd job collected → **rank B**; levy due after 3 days → board refuses → paid at Vesna. Note: dying on the belfry triggers the normal death reset (loads the last save). Tests **141/141** (+1 job-board data test).
- **Pending**: Blender models (gargoyle, ghoul, river eel, job board, shrine, violet silt) — until then the creatures use their primitive kinds and the board/shrine/silt are click targets only. B → A pool next.
- **Blender models done (2026-10-26, awaiting the user's batched approval)**: `Blender/Gargoyle.blend` → `Art/Resources/Creatures/Gargoyle.fbx` (crouching, horns, bat wings, spade tail, glowing eyes; 5k tris; also the Nest-Mother at 1.6×), `Blender/Ghoul.blend` → `Ghoul.fbx` (gaunt hunched biped, long clawed arms as `Leg_*0`, loincloth; 3.1k; also the Gravewight at 1.9×), `Blender/RiverEel.blend` → `RiverEel.fbx` (raised striking head, fin, violet crystal glitter; 3.9k), `Blender/Vellmark_Props.blend` → `Art/Props/Vellmark/JobBoard.fbx`, `Shrine.fbx` (altar + stele: sword, flame, dagger; candles, flowers), `VioletSilt.fbx` (silt mound + crystals + drowned grate). Unity materials (sRGB, emissive eyes/crystals) remapped by `VellmarkAct2.SetupModelMaterials`. Metaball creature helpers: `RFIX` — a metaball's visible radius is ~0.58 of its element radius; capsule `size_x` is absolute; clearing mesh material slots resets face indices (set slots before writing faces). Previews `Blender/previews/{gargoyle,ghoul,eel}_*.png`, `prop_{jobboard,shrine,violetsilt}.png`. Verified in play: all in place (board in the Guild yard, Nest-Mother on the belfry, eels at the dock, ghouls + shrine in the catacombs, silt at the grate).
- Fix: the catacombs' last-floor find falls back to the farthest chamber when a layout has no dead end (a seed had none — no shrine).
- **User approved all 6 Act 2 models** (gargoyle, ghoul, river eel, job board, shrine, violet silt). Next: the B → A pool (The Ledger, The Missing, Grey Wagons, Kael Draven duel "The Unbeaten").

## 2026-10-26 end of day — handoff
- User: Chapter V's key elements are defined by the user → Claude may design and build all of Chapter V. **Nothing from Chapter VI on** until the user gives its story base (also in the working rules + memory).
- Next: Act 2 **B → A** pool (The Ledger, The Missing → Grandmother Ysolde, Grey Wagons, The Unbeaten = Kael Draven duel: Smoke Veil, vanish → backstab, poisoned dagger fan, ~50 % dodge). Only looked so far, no code: the road outside the north gate is on the NavMesh (z 125–180 reachable from the Guild Quarter), so Grey Wagons can be fought there; the Garrison stands at (155, 11, 43).

## 2026-10-27 — Chapter V Act 2, B → A: four district jobs + the Kael Draven duel (built, play-tested; Blender models awaiting approval)
- **User decisions**: the Kael duel is **required** for rank A (Kael + any 2 of the other 3; his tournament revenge needs it). Grey Wagons = **escort vs the resistance** (Fog Runners pattern). Kael gets a **custom Blender look**. Build all 4 now.
- **`GuildJobs.TierB`** (The Ledger 170 − 42, The Missing 90 − 22, Grey Wagons 180 − 45, The Unbeaten 200 − 50; `RequiredB`), `TierDone` (Kael rule), flag `ch5_rank_a` → `RaiseRankTo(A)`. `CurrentTier`: the board switches to B → A once rank B is earned **and** no C-tier job is still in hand (so it can be collected). Board header shows "for rank A (The Unbeaten must be one)".
- **The Ledger** (`City/LedgerJob`): Lord Edric Varne on the Magistracy steps (`vm_ledger_briefed`) → the warehouses' east door `ledger_hideout` → 4 cutpurses (`enemy_c5_cutpurse`, they come out of the door; walk > 40 m off and they bar it again) → strongbox `ledger_box` (reads "the deep works", "crystal, 40 crates, north road") → back to Varne: whole (+40 g, `ch5_ledger_returned`) or keep the page (`ch5_ledger_page`); `ch5_ledger_resolved`.
- **The Missing** (`City/MissingJob`, no fighting): Bettany Hollis (Rookery, son Wil) → 3 signs `missing_door` / `missing_buckle` (cart lane, garrison buckle) / `missing_tally` (north gate night tally) → Bettany sends you (`ch5_missing_ysolde`) → **Grandmother Ysolde** by the black market (the Pit, "they come back wrong", the burned villages) → `ch5_ysolde_heard`. Ysolde stays for later talk (the three, the Pit).
- **Grey Wagons** (`City/GreyWagonsJob`): the "Grey Wagon" outside the north gate (`wagon_escort`, rolls 6–19 h) → fade → the ambush mark up the road → 4 grey cloaks (`enemy_c5_grey_cloak`; walk > 45 m off and they melt away, wagon goes home) → **Corra Flint** (flag-gated NPC) → look inside (8 in chains, violet crates) → defend (+50 g, `ch5_wagons_defended`) or free them (`ch5_wagons_freed`, `ch5_lowtown_trust`); `ch5_wagons_resolved`.
- **The Unbeaten** (`City/UnbeatenJob`, `City/KaelSkills`, `Duels.KaelDuel`): Kael (appears from rank B; Guild yard by day, arena gate 17–2) fights only after dusk (18–2). Skills: Circle, **Smoke → behind → backstab**, **5 poisoned knives** → **dash while you're poisoned**, **Smoke Veil** below 45 % (24 s cd; vanish 1.2 s, back 11 m away), phases 66/33 %, dodge 50 %. Win → `ch5_kael_beaten`. Duel fixes: the hero's poison/status is cleared at the prep stage and at the end.
- **`City/ArenaCrowd`** (a `DuelSpec.crowdFavourite` duel): ~36 people on the tiers (gate arc left empty), 4 torches, Cheer clips, a HUD line at most every 7 s (chants, gasps on his hits, jeers on yours).
- `City/JobSquad` (plain C#): spawn/watch/clear a job's fight. **Editor `VellmarkAct2B`** (menu "Add Act 2 B-A…", also called by Build Vellmark): enemies, Kael's `DuelKael.asset`, quests, dialogues, 5 NPCs, spots, sites + Kenney props, the wagon and ambush mark; checks every place is walkable from the square. Applied to the saved scene. `VellmarkAct2` helpers made `internal` for reuse.
- Play-tested (Vellmark, editor start, save backed up and unchanged): board → all 4 taken → Ledger (fight, box, keep page) → Missing (clues refused before the brief, Ysolde refused before Bettany sends you) → Grey Wagons (ride out, ambush, Corra, free) → Kael at 20:30 (crowd + torches, prep panel, fight, a yield → back to prep at full health, win) → collecting the 3 others kept rank B, the Unbeaten → **rank A**. Tests **141/141** (job-board test covers both tiers).
- **Blender models — approved by the user 2026-10-27 and in the game**: `Art/Chapter5/V_kael.fbx` + `vm_kael.png`, `V_ysolde.fbx` + `vm_ysolde.png` → `Resources/Visuals/V5_kael`, `V5_ysolde` (new `VellmarkVisualsBuilder.BuildSome(names)`; both added to `Names`, Kael attacks with Dualwield_Melee_Attack_Slice); `Art/Props/Vellmark/PrisonWagon.fbx` (6.5k tris, Prop_* remap in `SetupModelMaterials`) with the Chapter 0 `Horse.fbx` in its shafts. Kael's NPC + `DuelKael` use V5_kael, Ysolde's NPC V5_ysolde (VellmarkAct2B re-applied). Verified in play: wagon + horse face up the north road, Ysolde and Kael in town with their pieces, the cutpurses come out of the door into the street. Tests 141/141, save unchanged, editor on Title.
- Sources: `Blender/Kael.blend` (V_rogue_m re-dressed: palette `Blender/vellmark/tex/kael.png` dark reds → midnight blue, navy cape, gold pauldron, knife bandolier, navy mask; accessory materials use existing names gold/steel/leather_black/hat_navy), `Blender/Ysolde.blend` (V_commoner_f: `ysolde.png` grey hair + plum clothes, violet headscarf, no apron, linen blindfold, cane in handslot.r), `Blender/PrisonWagon.blend` (Prop_* palette, faces −Y). Previews `Blender/previews/kael_*`, `ysolde_*`, `prop_prisonwagon_*`. Note: the old `Temp/Mock/vellmark_mock.blend` is gone (Unity's Temp); the V_*.fbx files import into Blender with rig + clips, which is how these were made.
- Known: the jobs are tuned for a rank-B hero (a level-5 test hero dies to the cutpurses).

## 2026-10-27 — Save slots, title follows the newest save, backlog pass
- **4 save slots** (`Save/SaveSystem`): slot 1 = the original `ashvale_save.json` (old saves need no migration), slots 2–4 = `ashvale_save_N.json`; `ActiveSlot` (PlayerPrefs `ashvale.saveSlot`) is what the game reads/writes (`DefaultPath`); `SlotPath`, `SavedAt` (file time), `NewestSlot`, `FirstEmptySlot`, `Delete` (file + .bak + .tmp). Pause-menu save/load and the death reset use the active slot unchanged.
- **Title** (`UI/TitleMenu`): Continue (newest save, with its summary) · **Load Game** (slot list: name, level · chapter · place; Delete per filled slot) · **New Game** → pick a slot (a filled one asks "Use this slot" first; it's replaced at the new game's first save) → name → Begin. **Delete asks first** ("Are you sure?" with "No" pre-selected; says it can't be undone and that seen cutscenes stay unlocked), then reloads the title. `TitleScene.Awake` makes the **newest slot active**, so the backdrop, music, subtitle and Continue follow the most recently saved game.
- **Cutscene unlocks** were already global (`seen_cutscenes.json`, not per save): deleting a save never locks them.
- Steam Auto-Cloud pattern is now `ashvale_save*.json*` (all slots) — set it so on the Steamworks site.
- Backlog done: **the Ashvale square's well** is the approved homestead Blender well (`TownDresser.DressWell`, menu "Ashvale/Dress Town Well"; the graybox cylinder keeps its collider, renderers off). **Mira's trial has a crowd** (guild adventurers laughing at the newcomer; `ArenaCrowd` torches only when the lamps are lit). **Mira's own look** (`Blender/Mira.blend` → `V_mira.fbx`/`vm_mira.png` → `V5_mira`: dark ponytail + silver tie, teal cape/accents, no shield; her NPC + `DuelMira` use it; builders prefer it). **Kraken tentacle trophy** (`Blender/KrakenTrophy.blend` → `Art/Props/Vellmark/KrakenTrophy.fbx`, ~11k tris; `VellmarkAct2B.KrakenTrophy`: beside Lantern Way just up from the arrival pier (the quay is too narrow), clickable plaque "...and one passenger", carving NavMeshObstacle). Both models approved by the user. New accessory colours `cape_teal`, `hair_black`; prop palette `Prop_KrakenSkin`/`Sucker`.
- Checked and already done: the Steam settings menu (window mode, resolution, VSync, frame limit), HUD key labels following rebinding.
- Tested: tests **143/143** (+2: slot file names, slot delete). Title play test with a renamed copy of the user's save in slot 2: slot list, newest-save backdrop, delete confirmation, delete of the copy only → back to slot 1; Mira trial with crowd in her new look; the user's save byte-identical (hashes checked). Editor on Title.
- The old test screenshots in `Assets/Screenshots` were deleted (user's choice; nothing referenced them) and the folder is git-ignored — screenshots go to `Temp/Screenshots`.
- Left: low-priority refactors (builders' `Box`/`Mat` helpers, synth prewarm threading); Act 3 planning.

## 2026-10-27 — Music synthesis off the main thread
- `Audio/SynthClips`: the sample maths (pure C#: seeded System.Random + Mathf) is split from clip creation. `BakeAll()` / `Bake(music)` run on a worker (`Task.Run` in `AudioDirector.Prewarm`) and leave the samples in a locked `baked` table; `Make` on the main thread takes baked samples when present (else synthesizes at once, as before) and only does `AudioClip.Create` + `SetData`. Worker mode never touches the clip cache or any Unity API; a bake left running when play stops writes nothing (`generation`).
- Measured in the editor (6 tracks): main thread **5.4 s, worst single frame 2.4 s → 3 ms, worst 1 ms**. The full bake takes ~40 s on the worker in the editor; anything needed sooner (the title's own track) is made at once, then the rest is turned into clips one per frame.
- Test `SynthBakeTests`: worker-baked clips are sample-identical to directly made ones, baked samples are used up, clips still cached. **Tests 144/144.** Title play-checked: chapter music + ambience play, all baked samples consumed, no errors; save unchanged.

## 2026-10-27 — Play-test pass: Chapter V Act 1 → rank A, save slots (3 bugs fixed)
- **`Editor/PlaytestDriver`** (editor-only, for MCP play-tests): `Talk(npcId, picks…)` walks the real dialogue graph and takes choices by their text (conditions/effects run as for a player), `KillJobEnemies`, `Quests(ids…)`, `PlaceNear(spot)`.
- **Run (Vellmark, editor start, saves backed up)**: Act 1 via dialogues — harbour fee ("a tax for what?" → pay), inn night, register (rank E), paid trial (Luck-priced fee), Mira duel won (rank C, everything released), clerk turn-in. C → B — 4 jobs taken; Bell Tower (belfry fight, stair → BelfryWindow), River (eels + grate), Fog Runners at 22:00 (lookouts, Ada via dialogue, let go → trust); levy after 3 days (25 g owed, paid from the first pay); 3rd collected → rank B. B → A — Ledger (Varne dialogue, hideout, box, return whole), Missing (Bettany → 3 signs → Ysolde's full talk, later talk too), Grey Wagons (night refused, day ride-out, ambush, Corra → defend +50 g), Kael (day refused, night duel from his dialogue, crowd + torches, win); three others collected kept rank B, The Unbeaten → **rank A**. No console errors.
- **Bugs found and fixed**:
  1. **The board stuck on C → B** while any C job was still in hand (take all 4, do 3 → no B → A jobs until the 4th was done). Now `GuildJobs.CurrentTier` switches at rank B and the board keeps a row **"Still in hand from rank C: …"** (`GuildJobs.Leftover()`; in progress / Collect pay). Window 652 high.
  2. **NPC schedules must be sorted by start hour** (`NpcDefinition.Current` takes the last started entry): Kael (9 → 17 → 2) sat at the inn door all day — and so did **16 people from the original Vellmark build** (3 adventurer parties, 4 sailors, the bard, the dealer, the lamplighter). The builders (`VellmarkBuilder`, `VellmarkAct1`, `VellmarkAct2.Person`) now sort; the 16 assets + Kael were sorted in place (same entries). New test `NpcSchedules_AreSortedByStartHour`.
  3. Title slot list: the info line overran the panel for long place names (font 15 → 14).
- **Save slots in a real game**: title → New Game → slot 3 → "Slot Test" → homestead (opening skipped) → Save → `ashvale_save_3.json` → Quit to title: backdrop/subtitle Chapter 0 (newest = slot 3) → Load Game list shows slots 1 and 3 → load slot 3 → back → delete slot 3 with the confirmation → active/newest slot back to 1. The user's slot 1 byte-identical throughout. Tests **145/145**. Editor on Title.
- Note: the test created `seen_cutscenes.json` in the save folder (the Chapter 0 opening counts as seen) — it survived the slot delete as designed; harmless, it only unlocks that scene in Extras.

## 2026-10-27 — Play-test pass, Chapters 0–IV (3 bugs fixed) + content integrity tests
- **`Tests/EditMode/ContentIntegrityTests`** (scan Data assets, scene YAML and script text; ~30 s): every dialogue choice leads to a real node; every Custom action is in code and every Start/CompleteQuest names a real quest; **flag conditions never use a quest id** and QuestState conditions name real quests; every quest Flag objective is set somewhere (scripts, assets, scenes, or a script prefix like `"poi_" + id` / `"c4_seal_" + key` whose suffix exists as a scene id or code literal); every NPC schedule spot exists in a scene or code.
- **`PlaytestDriver.Smoke()`**: skips a cutscene, reports scene, hero on NavMesh, people up, active quests. Talk now lists the offered choices at the end.
- **Smoke run of every scene** (editor start each): Homestead, Town, Dungeon (floors 1→2 via the town's travel, after Lira registration + Brannoc's first quest through dialogue), Desert, Temple, Canyon, Coast, Voyage, GhostShip, ShipHold, Catacombs — hero on the NavMesh everywhere, no errors.
- **Bugs fixed**:
  1. **Chapter II blocker: Elder Oshane's `not_ready_yet` node** had `FlagNotSet("q_ch2_giant_snake")` (a quest id used as a flag — never set, so always true) + the camp-kit node's other two conditions: from her first talk on she only said "Not yet, child… come to me already dressed", hiding "The Land", the temple turn-ins and everything after. Broken since the node was added (git history). Now (as Batch 32 describes): `QuestState(q_ch2_return_home, Active)` + `FlagNotSet(ch2_outfit_but_kit)` + `FlagNotSet(ch2_siege_done)`. Verified: she offers The Land, hands it in, moves on to the Aldric beat; Yara offers The Tracks. (A save already past this point is unaffected.)
  2. **Homestead colliders with negative/zero sizes** (parked cart, harness peg, cellar chest — "BoxCollider does not support negative scale or size"): `HomesteadBuilder.Thing` sized boxes from world bounds via `InverseTransformVector` (turned objects go negative). New `LocalBounds` (mesh corners in the object's own space); the 3 saved colliders fixed in the scene.
  3. **Desert sandstorm walls** logged "Particle (Orbital) Velocity curves must all be in the same mode" ×3: `StormWall.SameMode` sets X/Y (and orbital X/Y) as zero ranges like Z.
- Tests **150/150**, save unchanged, editor on Title.

## 2026-10-27 — Full story runs, Chapters II–IV (2 more blockers fixed)
- Played through the real dialogues (objective flags / kills / items set directly where walking or fighting would be): **Chapter II** The Land → Tracks → Temple → Mummy Priest → Well → Canyon → Giant Snake → Return Home (outfit checklist with real gear, the fixed "not ready yet" line at the right moment) → siege → Sunwell Falls → The Crossing → chapter card → BeginChapter3. **Chapter III** keeper window → Tide → fish → lamp parts → repair → oil → light → shore leave → homeward → the ship → captain → aboard → sail → Voyage: waves (Boarders handed in) → Moonbound → kraken → hold → abandon → ending card → BeginChapter4. **Chapter IV** the hall → seals → Ezra freed → deck → boat → moonlight → harbour in Vellmark → ending card.
- **Bugs fixed**:
  1. **Chapter IV: "Bring Ezra Up" could never complete** — `GhostShipManager.EndgameOnDeck` set `c4_ezra_deck` without telling the quest. Fixed there, and generally: **`GameSession` now forwards `StoryFlags.Raised` to `Quests.OnKeyEvent(Flag, …)`**, so any flag turned on in play reaches Flag objectives.
  2. **Chapter IV quests were never handed in** (The Four Seals, Bring Ezra Up, The Boat — no hand-in talk or code; they sat "complete", rewards never paid). Added to `QuestFlow.SelfHandIn`, and **`HeroQuests` now hands in any SelfHandIn quest the moment it completes** (before, only at accept time).
  3. **Chained Hall soft-lock guard**: four seals broken but Ezra still chained (game ended between the last seal and his release) → `ChainedHallStage.UnfinishedRelease` plays his release when the hall loads.
  - **Old saves** (`GameSession.HandInSelfHandIns` on load): Flag objectives whose flag is already set are counted, then complete SelfHandIn quests are handed in (rewards once).
- Not bugs (by design, noted for testers): expedition quests (Mummy Priest, Giant Snake) are handed in by the expedition when its boss falls; Tobias's Shore Leave / Way Home by his escort code; the outfit check re-evaluates what is worn every half second; the Moonbound has a 10 % health floor.
- `PlaytestDriver`: `Flag(…)`, `Kill(id, n)` (QuestLog.OnKill), `TalkTo(npc, picks…)`; Talk plays a requested cutscene like DialogueWindow. New test `QuestFlow_ListsNameRealQuests`. **Tests 151/151.** Save unchanged, editor on Title.
- The "Failed to create agent" warnings of that run are traced and fixed (next section).

## 2026-10-27 — "Failed to create agent because it is not close enough to the NavMesh" traced (Chapter IV ending, Vellmark)
- **`Editor/PlaytestAgentWatch`** (editor-only): `Start()` after entering Play mode hooks `Application.logMessageReceived`; the moment Unity logs the warning (native, no stack of its own) it records every agent off the NavMesh *and the managed stack of the call that switched it on*. `Report()` reads it.
- **Causes and fixes**:
  1. **`NpcBrain.Direct(true)` switched the agent on wherever the NPC stood** (it found the stack): the harbour scene's actors in the boat at sea (Ezra, Jory) via `Ch4End.Stand`. `Direct(on, walk = true)`: `walk: false` leaves the agent alone (stand-ins: `Stand`, Ezra in chains); otherwise the NPC is moved onto the NavMesh before the agent is switched on.
  2. **`NpcSpawner.Spawn` created the agent before positioning** (people with no spot in the scene — Ezra in the hold / on deck — were made at 0,0,0 and warped after). New overload `Spawn(def, parent, Vector3? at, bool walks = true)`: the position (snapped within 5 m) is set first; non-walkers get their agent off from the start. Callers: `ChainedHallStage.SpawnEzra`, `GhostShipManager.SpawnEzraOnDeck`, `ShipEscape.SpawnNear`, `Ch4End.Stand`. The default path snaps too: **45 of Vellmark's 220 schedule entries** point 1.3–4.1 m off the walkable ground (door spots inside house footprints, `vm_pier_1` under the pier deck, `vm_lane_GuildQuarter_1`, `vm_lane_Lowtown_1`, `vm_graveyard_1` …).
  3. **Ezra freed** (`EzraFreedCutscene.Finish`): agent switched on in the chains, then warped — now moved onto the floor first.
  4. **The harbour scene's end** switched the hidden hero back on at his galleon-deck position (0, 7.6, −33.8 — off Vellmark's NavMesh): now he steps out onto the arrival pier (`berth`, snapped) first, then `PlaceHero`.
- Verified: the full Chapter IV ending (hall → Free → deck → Clear Water → By Moonlight → harbour → card) logs no warning or error; the hero ends on the arrival pier on the NavMesh. Tests 151/151, save unchanged, editor on Title.
- Possible later tidy-up (not needed now): move those 45 Vellmark spots onto the walkable ground in `VellmarkBuilder` so people stand exactly where the plan puts them.

## 2026-10-27 — Full story runs, Chapter 0 + Chapter I (2 bugs fixed)
- Played through for real (objective flags / kills set directly only where walking or fighting would be): **Chapter 0** opening → wake → breakfast → cellar (torch from the bag, chest) → spellbook → practice → chores + supper → dusk wolves → bedtime (sleep to 7:00) → whistle → harness → departure → arrival in Ashvale. **Chapter I** Lira → three trusts (Marta's flour sacks from the cart, Garrick, Fennick's tale) → registration → First Descent (floor 1 rats) → Bones (warriors + looted bones) → orb → Aldric's favour (crystal node, spider silk) → The Breathing Wall (floor 4 ghosts) → orb grows → rune scene → The Queen Below → Queen death → teleport incident → Chapter I card → chapter II.
- **Bugs fixed**:
  1. **A death in a game started straight from a scene in the editor loaded the real save slot** (`GameSession.AfterDeath` fell through to `LoadGame()`): the homestead test run was dropped into the player's own Chapter IV game. Saving stayed off (`StartedInScene`), so no file was touched, but the throwaway game must never load slot 1 — it now revives in place like the "no save yet" case.
  2. **Cutscene Gallery: the Queen's death replay killed the hero mid-scene.** `SpiderQueen.PlayRuneFinaleForGallery` ran `RuneWin` outside the finale state; as the blue fire burned her under 10 %, `Update` started a second "last web" (rune already spent) whose blast killed the hero, the death reset rewound to the dungeon entry and the incident never played. It now enters the finale state first, as the fight does. (The real fight was not affected: there `RuneWin` runs inside `Finale()`.)
- Design note (not changed): sleeping with too little food kills ("You starved in your sleep", `HeroRest.End`) — also in Chapter 0, whose bed takes you through a 12-hour night. A tester who skips breakfast and supper over a long session can die in the tutorial's last night.
- Verified after the fixes: Queen → death scene → incident → "Chapter I · Complete" card, Queen quest handed in by the incident, no errors or warnings in the console. **Tests 151/151.** Save unchanged, editor on Title.

## 2026-10-27 — Nobody starves in bed
- User's choice: when the hero is too hungry to survive the sleep, **the bed refuses and says why**: "You're too hungry to sleep that long. Eat something first." (`HeroRest.TooHungryLine`).
- `SurvivalNeeds.SatietyAfter(satiety, realSeconds, rate)` predicts the food bar without changing it (`Tick` uses it too); `StarvesInSleep` = waking at ≤ `SleepFoodMargin` (0.01). `HeroRest.FedForSleep(hours, …)` counts only the hours the 12-a-day limit still allows, at `sleepHungerRate`.
- Checked at every sleep: inn room (before the gold is taken), kitchen work for a room (after the shift's hunger and the stew), campfire, tent, lighthouse cot, Chapter 0 bed, galleon tent, Kittiwake bunk (after the voyage clamp). Naps use the same check. `WaitFor` (sitting awake) is unchanged.
- Verified in the homestead: food 0.20 → refused with the line; food 0.60 → sleeps 12 h, wakes at 0.29. New tests `SatietyAfter_PredictsTick_WithoutChangingAnything`, `StarvesInSleep_OnlyWhenTheNightEmptiesTheBar`. **Tests 153/153.** Save unchanged, editor on Title.

## 2026-10-27 — Cutscene Gallery pass (Chapters 0–IV), small fixes, review sheets, hats
- **Gallery pass**: every entry played in order (`Editor/PlaytestLogWatch`: timeline of each cutscene, every error/warning/`[Gallery]` line tagged with the scene, hero deaths). Fixed:
  1. **The gallery hero starved after 12 min of watching** → `HeroSurvival` doesn't tick needs while `CutsceneGallery.Testing`; `GameSession.AfterDeath` never loads the save in the gallery / boss tests (a build's gallery would have loaded the player's save mid-gallery).
  2. **"Taken down with her" showed the Kraken scene**: `VoyageAttack.DebugJump(Drowned)` now plays `PlayDrowned` directly (an escape with zero seconds never fired under the scene's own kraken scene); `DrownedEnds` doesn't kill the hero in the gallery.
  3. **"Failed to create agent"** — "Farewell": `SaltreachScene.ShowNpcs(true)` woke every NpcBrain in the scene, incl. the Kittiwake's crew after she sailed → now only those the scene hid, minus the departed ship's crew. Voyage scenes: `VoyageScene.WakeHero` puts a hero who stands nowhere back on the quarterdeck (`HeroStand`), or leaves his agent off when her deck has gone under (PlaceHero switches it on); NPCs with no deck under them stay gone. Chapter IV: clean.
- **Small fixes**: test runs started from a scene don't mark cutscenes seen (`Cutscene.Begin`, `seen_cutscenes.json` is shared with the build); `HeroRest.WaitFor` refuses when the hours would starve ("You're too hungry to wait that long…"); **Vellmark spots snapped onto the NavMesh** (`VellmarkBuilder.SnapSpotsToNavMesh`, menu "Ashvale/Chapter 5/Snap Vellmark spots onto the NavMesh", also run by the city build and the Act 1/2/2B commands): 129 of 471 moved, 1 unused door spot (`vm_door_CrownHill_244`) has none within 5 m.
- **Review sheets** (user's request): **Unity › Ashvale › Build Review Sheets** (`Editor/ReviewSheets` + `ReviewSheetsRunner`, run on `Core/CoroutineHost` since an editor-assembly component can't go on a game object) plays Town as a throwaway game and writes `Docs/Ashvale/Sheets/`: `index.html`, `characters.html` (all 127 NPC definitions front + 3/4, then the hero bare and in each of 39 wearable items), `enemies.html` (50 enemy definitions), `ui.html` (HUD, Character/Inventory/Spellbook/Storage windows, the six town services, quest log, map, dialogue, pause menu, Chapter I ending card, title screen; JPG, supersized to ~1600 px). ~21 MB. Rule added to working rules: rerun after any UI/character/enemy change.
- **Hats sat on the back of the head** (user feedback): on KayKit rigs the head gear was built for the Kenney head (one uniform 0.95 scale) — measured KayKit head (hair incl.) is 0.98 wide, 0.91 deep, centred 1 cm forward of the bone, so hats sat ~6 cm back and too narrow. `RigProxy.gearOffset` (new, used by `WornGearVisuals.Holder`) and the head proxy now `gearScale (1.06, 0.94, 1.1)`, `gearOffset (0, 0, 0.055)`. Checked on all 39 wearables in the sheet; Kenney-rig characters unchanged. **Waiting for the user's look in characters.html.**
- Tests 153/153. Save and seen-cutscenes unchanged, editor on Title.
- **Chapter II check** (user's question, renders in `Docs/Ashvale/Sheets/review_ch2/` + enemies.html): Sunwell's houses are stacked textured boxes (`DesertBuilder.Pueblo`); the Great Sandworm is spheres + cylinders (`Sandworm.cs`); Mummy Priest, Mummy and Tomb Warden use the tinted blocky villager; the Giant Snake and the other desert creatures are sphere/capsule `CreatureVisual` builds. **User added to the queue**: Blender adobe house kit for Sunwell, the three bosses (Sandworm, Mummy Priest, Giant Snake), mummies + Tomb Warden, the other desert creatures — all approved from renders before export.
- **Sunwell adobe kit (Blender, awaiting approval)**: `Blender/Sunwell_Houses.blend`, collection `SunwellKit` — `SW_Wall`, `SW_WallDoor`, `SW_WallWindow` (2 m × 3.4 m, origin at the bottom centre of the outside face, outside = −Y; darker base band), `SW_Corner` (rounded post, set 0.24 m inside the corner), `SW_Parapet` (1 m, stretched along a whole side), `SW_Spout` (canale), `SW_Viga`, `SW_Ladder`, `SW_Awning{Red,Teal,Gold}`; materials `SW_*` (linear colours). Preview renders `Blender/previews/sunwell_kit_a/b.png` (sample 2-terrace 12×9 house; the assembly rules there are what `DesertBuilder.Pueblo` will do). Not exported yet. The unsaved kraken-trophy session was kept as `Blender/previews/KrakenTrophy_unsaved_20261027.blend` (the approved `KrakenTrophy.blend` untouched).
- **Sunwell kit approved and in** (2026-10-27): 11 FBX in `Art/Props/Sunwell/` (+ shared URP materials in `Art/Props/Sunwell/Materials`, remapped by name; `SW_RoofEarth` made by the dresser). **`Editor/SunwellDresser`** (menu "Ashvale/Chapter 2/Dress Sunwell houses (adobe kit)", also called from `DesertBuilder.BuildVillage`): each of the 7 pueblo houses keeps its "Tier n" boxes as colliders (NavMesh unchanged) with every graybox renderer off, and gets "Adobe Kit": walls stretched to fill each side (door/windows where the graybox had them, a window on longer sides), corners, a parapet per side, beam ends on the front, spouts on the sides, earth roof slabs, kit ladders at the old ladders, an awning over the door. Renders `Docs/Ashvale/Sheets/review_ch2/*_after.jpg`, in-game check: path across the village complete, console clean. Note: several houses' fronts (door, beams) face away from the plaza — the original layout, unchanged.
- **Queued by the user**: check the Chapter I enemies (report first); **trees in every chapter** not primitive — a different tree set per chapter's place (audit first, Blender renders for approval).
- **Chapter II bosses in Blender (awaiting approval)**: **Great Sandworm** `Blender/Sandworm.blend` — `SandwormSegment` (unit ellipsoid, plated band of shield scutes) and `SandwormHead` (empty root: `HeadBody` with a flared five-petal crown, `Lips`, `Throat`, 24 `Tooth` cones pivoted at the base pointing up) so `Sandworm.cs` keeps posing/animating it (teeth: match by `StartsWith("Tooth")` when wired in). **Mummy Priest** `Blender/MummyPriest.blend` — KayKit `Skeleton_Mage` meshes moved onto `V_mage_m`'s rig (same 41 bones, its 109 clips), palette `Blender/vellmark/tex/mummy_texture.png` (robe → aged linen, bone → dusty), 33 linen wraps bone-parented (limbs + skull, eyes left showing), striped `Nemes` + lappets, gold `Collar`, `Mummy_Staff` (gold crook) on `handslot.r`. Previews `Blender/previews/sandworm_*.png`, `mummy_priest_*.png`. Next: Giant Snake.
- **Sandworm and Mummy Priest approved and in** (2026-10-27). Sandworm: `Art/Resources/Creatures/SandwormSegment.fbx` / `SandwormHead.fbx`; `Sandworm.BuildBody` instantiates them per segment (scale `(r, 1.45r, r)` as before; teeth matched by `StartsWith("Tooth")`), the sphere build stays as the fallback; checked in the Chapter II opening (rises, mouth parts found, console clean). Mummy Priest: `Art/Chapter5/V_mummy_priest.fbx` + `Textures/vm_mummy_priest.png` → `VellmarkVisualsBuilder` (new accessory colours `linen`, `linen_dark`, `lapis`, `eye_glow`; attack `Spellcast_Shoot`; in `Names`) → `Prefabs/Resources/Visuals/V5_mummy_priest`; `enemy_mummy_priest.visualPrefab` points at it (tint white; scale 4.6 kept, so he's ~10 m instead of ~8 m with the same hitbox). Head wraps moved clear of the glowing eyes after the in-game check.
- **Giant Snake (Blender, awaiting approval)**: `Blender/GiantSnake.blend` — empty `GiantSnake` with `Body` (rearing banded neck, cobra hood, horned head, glowing eyes, fangs) and `Tail` (coils, pivot at Blender (0, 0.2, 0.15)); materials `Hide_Scales` (tinted by the enemy colour), `Mark_*`, `Eye_Glow`, `Fang`. To wire in: export to `Art/Resources/Creatures/GiantSnake.fbx`, set `enemy_giant_snake.creatureModel = "GiantSnake"` (the cobra keeps "Snake" until the desert-creatures task).
- **Chapter I enemy audit**: Skeleton Warrior/Archer = the tinted generic villager (need real skeletons — KayKit Skeletons pack, as the Mummy Priest); Goblin Scavenger = Kenney blocky orc (kit model, older style); rat, spiders, ghost, bone golem, Queen = authored Blender models, flat colours (covered by the creature-textures task).
- **Primitive audit** (user's request): new **Unity › Ashvale › Audit Primitive Objects** (`Editor/PrimitiveAudit`) → `Docs/Ashvale/Sheets/primitives.html`: visible renderers using a built-in cube/sphere/cylinder/capsule/plane/quad per scene, grouped, plus every script that builds shapes at runtime. First run: **Coast 22,454** (Saltreach's houses are built from hundreds of cubes each — House D alone 1,029), **Town 1,134** (buildings, e.g. the Alchemist 345), Desert 245 (Far Oasis 70…), Vellmark 31 (Belfry 17), Homestead 25 (cellar 12), Voyage/GhostShip 1 each (sea); dungeon scenes 0 static — their floors' props come from code (`DungeonManager.Props` 33 calls, `ShipHoldDress` 27, `TempleFeatures` 20, `BossArena` 14…); the most shape-building scripts are `CreatureVisual` 85, `WornGearVisuals` 56, `AdventurerCityBuilder` 47, `HeldGear` 43, `GhostProps` 37.
- **Enemy animation check** (user's question): 23 humanoid enemies have an Animator with keyframed idle / walk / run / attack / hit / die (KayKit V5 models, Kenney villager/orc, Chapter IV C4_ models, the anglerfish); 27 creatures are animated procedurally by `CreatureVisual` (idle bob, leg stride / tail sway / wing flap, attack = body lunge (scorpion tail strike), death = legs splay + body sinks, golem topples; no hit reaction; snakes and ghosts have no legs). Still primitive shapes: cobra, giant scorpion, giant snake (new model pending), jackal, scarab, scorpion, vulture.
- **Giant Snake approved and in**: `Art/Resources/Creatures/GiantSnake.fbx`, `enemy_giant_snake.creatureModel = "GiantSnake"` (built from the model, Body/Tail found).
- **Queue (user, 2026-10-27)**: Chapter I — new models for **every** enemy (skeletons from the KayKit Skeletons pack, goblin, rat, spiders, ghost, bone golem, Queen; renders first); creatures keep code animation but get a **hit flinch, a proper attack wind-up and a death fall** for every kind; **Saltreach and Ashvale building kits** (Blender, renders first, dress like Sunwell with colliders kept); mummies + Tomb Warden + desert creatures; trees per chapter; then creature textures, roofs, furniture, builder tidy-up, recorded-audio list. Anything else found missing goes into this queue.
- **Chapter I enemies in Blender (awaiting approval)**: `Blender/SkeletonWarrior.blend` (KayKit `Skeleton_Warrior` on `V_warrior_m`'s rig, pack `Skeleton_Blade` (mesh turned to the FBX weapons' +Y grip axis) + `Skeleton_Shield_Small_A` on the hand slots), `Blender/SkeletonArcher.blend` (`Skeleton_Rogue` on `V_rogue_m`'s rig, `Skeleton_Crossbow` on `handslot.r`, orientation solved so it points forward with level limbs in `1H_Ranged_Aiming`; attack clip to use: `1H_Ranged_Shoot`), `Blender/Goblin.blend` (`V_rogue_m` re-dressed: palette `Art/Chapter5/Textures/vm_goblin.png` — skin → moss green, teal → brown; `Goblin_Ear` ×2 on `head`, `Goblin_Sack` + tie + straps on `chest`, one knife, no badge; body material `V_goblin_mat`). Previews in `Blender/previews/`. Next: improved creature models (rat, spiders, ghost, bone golem, Queen).
- **Skeleton Warrior, Skeleton Archer, Goblin Scavenger approved and in** (2026-10-27): `Art/Chapter5/V_skeleton_warrior.fbx`, `V_skeleton_archer.fbx`, `V_goblin.fbx` + `Textures/vm_*.png` → `VellmarkVisualsBuilder` (`Names` + attacks `1H_Melee_Attack_Slice_Diagonal` / `1H_Ranged_Shoot` / `1H_Melee_Attack_Stab`; colours `goblin_skin`, `sack_burlap`) → `V5_skeleton_warrior`, `V5_skeleton_archer`, `V5_goblin`; the three enemy definitions point at them (tint white, scales unchanged: KayKit size, like the hero). Export helper for re-dressed KayKit characters: `Blender/tools/export_v.py` (`export_v(rig, npc, renames)`, `save_tex(image, npc)`). Checked in the enemies sheet. Next: the Chapter I creatures.
- **Chapter I creatures improved in Blender (awaiting approval)**: `Blender/Ch1_Creatures.blend` — the existing `Resources/Creatures` Rat/Spider/Ghost/Golem/Queen FBX imported (one collection each, objects suffixed .00x by the import: strip on export) with detail parented to the animated parts so the code animation still drives it: **Rat** spine fur tufts (`Fur`, tinted), red `Eye_Glow`, whiskers, `Fang` incisors, `Claw`s on each `Leg_*`, ringed `Tail`; **Spider** (cave spider + spiderling) leg bristles (`Chitin`), red marking (`Mark`), abdomen bristles, jaws; **Ghost** `Eye_GhostGlow`, `Mark_Iron` shackles + chains on the arms (`Leg_L0/R0`), `Ecto` tatters; **Bone Golem** `Mark_Bone` ribcage (NURBS ribs following the chest), sternum, shoulder horns, crown horns, vertebrae, forearm shards; **Spider Queen** leg bristles, red marking plates, abdomen bristles, `Mark_Silk` egg sacs, jaws. Previews `Blender/previews/{rat,spider,ghost,golem,queen}_after_*.png`. To wire in: export each collection as `Art/Resources/Creatures/<Name>.fbx` with the original part names (Body, Leg_L0…, Tail).
- **Chapter I creatures approved and in** (2026-10-27): `Art/Resources/Creatures/Rat.fbx`, `Spider.fbx` (cave spider + spiderling), `Golem.fbx`, `Queen.fbx` overwritten (same guids, part names kept: Body, Leg_L#/Leg_R#, Tail). **The ghost is `ChainedGhost.fbx`** (the old `Ghost.fbx` renamed, same guid, it had no references): `Resources.Load("Creatures/Ghost")` resolved to `Creatures/Ghost.prefab` (the Chapter IV SilentGhost), so the improved model was never shown → `enemy_ghost.creatureModel = "ChainedGhost"`. All six checked in the rebuilt enemies sheet (`enemy_*_34.png`). Next: creature hit flinch / wind-up / death fall.
- **Creature hit flinch, attack wind-up, death fall** (queue item, 2026-10-27; `AI/CreatureVisual.cs`, still code animation): **wind-up** — while `EnemyAI` winds up the creature rears back (body draws back and up, nose lifts 12°, scorpion tail cocks); **strike** — new `EnemyAI.Struck` event (raised at the start of `Strike`) fires the lunge (forward + nose down, scorpion tail whips), so the lunge now lands with the hit instead of at the start of the wind-up; a cancelled wind-up (stun) just settles back. **Hit flinch** — `Damageable.Damaged` (any non-lethal damage): knocked back, nose up, a quick squash (scale only touched while squashed, so the ghosts' own grow/fade scripts still work). **Death fall** (0.5 s, gravity ease, small bounce; the visual turns about its middle and lands at the right height, measured from its meshes): rat/jackal/wolf onto the side, spider onto its back with the legs folded, queen/scorpion/scarab splay flat, bone golem topples on its face, rag man falls back, snakes flop sideways, vultures drop with the wings spread, ghosts slump into a low wisp. Model legs fold relative to their rest rotation; primitive legs keep the old absolute splay. The Spider Queen is hooked for hits too. Checked in a throwaway scene (all 11 kinds, real `EnemyFactory` rat: hook, flinch, lunge, death), console clean; tests 153/153; saves unchanged; editor on Title. Review sheets not rerun (still poses only). Next in the queue: Saltreach + Ashvale building kits (Blender, renders first).
- **Saltreach + Ashvale building kits (Blender, awaiting approval)** (queue item, 2026-10-27): what they replace — Saltreach's houses are cube shells (walls, floors, a 45°-box roof scaled 0.55) dressed with Kenney FantasyTown 2 m wall tiles (`TownDresser.DressShell`); Ashvale's town buildings the same, with one-colour box roofs. (Of Saltreach's 22,454 primitive renderers 19,761 are furniture — that's the separate furniture task; shells 1,166, stairs 456, roofs 52.) **`Blender/Town_Kits.blend`**, built by **`Blender/tools/town_kit.py`** (`build_all()`; `assemble(...)` = the placement rules the Unity dresser will follow), 38 pieces, 12–420 tris each. Conventions as the Sunwell kit: 2 m wall pieces, one storey = 3 m (stretched to fit), origin at the bottom centre of the outside face, outside = −Y, 0.4 m thick with a plaster inner face (houses are walked into); roof = courses of 2 m along the ridge × 1 m of run at the game's pitch (0.55), eaves 0.4 m out; unit gable triangle (scaled by the half-span); barge board stretched along the slope and tilted; doors never stretched taller than 3 m (a fill piece above). **Saltreach (SRK_)**: stone plinth + whitewash ground storey with stone quoins, painted weatherboard upper storey (`SRK_Boards` = the per-house colour: blue/red/ochre…), teal shutters, white trim, board-and-batten gables, slate roof courses, stone ridge, chimney, plank floor, stairs + cellar stairs. **Ashvale (AVK_)**: fieldstone footing + cream plaster between oak posts with flower boxes, close half-timbering with braces upstairs, half-timber gable; clay-tile roof (`AVK_Tile` = per-building colour, e.g. the Alchemist purple), thatch roof + thatch ridge for cottages; the church: dressed stone walls with lancet windows, stone gable, bell-cote with a plain ball finial. Previews `Blender/previews/townkit_{saltreach,ashvale}_{a,b}.png`, `townkit_pieces_{saltreach,ashvale}.png`. On approval: export to `Art/Props/Saltreach/Kit` + `Art/Props/Ashvale/Kit`, then a dresser (like `SunwellDresser`) that keeps every cube as the collider, turns its renderer off and puts the kit pieces in `BuildingInterior.walls/roof` + `HouseLevels` so the cut-away/ghosting keeps working.
- **Building kits approved and in** (2026-10-27): 46 pieces exported (`Blender/tools/town_kit.py` `export_all`; added for the dresser: `WallDoorClosed`, `Foundation`, `Beam`, `FloorStone` per kit) to `Art/Props/Saltreach/Kit/SRK_*.fbx` and `Art/Props/Ashvale/Kit/AVK_*.fbx`, shared URP materials in `Kit/Materials` (+ colour variants `SRK_Boards <colour>`, `AVK_Tile <colour>`/`AVK_TileDark …`). In Unity a piece's outside is +Z, its x is mirrored from Blender, roof courses rise toward −Z, corners reach toward −X/−Z. **`Editor/TownKitDresser`** (menu "Ashvale/Dress Towns with the Building Kits"; also called by `CoastBuilder.BuildScene` before the NavMesh bake, `TownDresser.Dress` and `TownInteriorsPass.Run`): every builder box stays with its collider and its place in the hide lists but loses its mesh ("hollowed", so `HouseLevels.Set` still toggles the floor colliders); the Kenney "Facade" goes; under `<building>/Kit` the walls (2 m pieces stretched per side, split around the doorway gap, storeys: one up to 4.6 m, else a 3 m ground floor + upper floors ≤ 3.6 m; stone stays one storey), corners, gables, slate/tile/thatch courses + ridge + barge boards + chimney; floors / ceilings tiled with plank or flagstone pieces, partitions as wall fill, skirts / plinths / steps as foundation blocks, rails and the under-stair closet as beams, one kit flight per staircase (old steps hollowed). New renderers join every list the old box was in (`BuildingInterior.walls/roof`, `HouseLevels.roof/upper/ground/cellar/partitions`). **Saltreach**: 55 buildings (houses with board colours from a 6-colour palette by name, warehouses in stone, the hut in grey boards, the Town Hall), the chapel (stone, slate) and its steeple (stone + bell-cote instead of the spire). **Ashvale**: the shops (roof colour kept from the old roof: purple Alchemist, green Trader…), Inn, stone Guild, House 1–4 thatched, Hobb's Barn in red boards, the church in stone with a slate roof, the bell tower with the bell-cote. Checked: renders of both towns; in play (throwaway runs) inside the Alchemist (roof and near walls hide, far walls/gable show their plaster) and the baker's house in Saltreach, ground and upper floor (floors, partitions, stairs, levels hiding right); console clean; tests 153/153; saves unchanged; editor on Title. Audit: Coast 22,454 → 20,648, Town 1,134 → 1,071 (what's left is furniture/decor — the furniture task — plus the items below). **Added to the queue**: Ashvale's town walls and towers (185 + 96 boxes), the Saltreach lighthouse tower's insides (713 boxes).
- **Desert enemies in Blender (awaiting approval)** (queue item, 2026-10-27). **Mummy** `Blender/Mummy.blend`: KayKit `Skeleton_Minion` meshes on the V rig (from `SkeletonWarrior.blend`, same 41 bones and clips), the Mummy Priest's palette (`mummy_texture`), 46 linen bands generated per bone and sized from the mesh they cover (`linen` / `linen_dark`: torso, arms, hands, legs, the skull with the eyes left open, a crown cap, loose strips), glowing eyes. **Tomb Warden** `Blender/TombWarden.blend`: `Skeleton_Warrior` body on the V rig, palette `Blender/vellmark/tex/warden_texture.png` (the mummy palette with the armour greys turned bronze), a black jackal helm with gold/lapis rings and a jackal crest (snout, tall ears), striped lappets, a gold collar, a linen kilt with a gold belt and apron, bronze bracers/greaves, a bronze khopesh on `handslot.r` (grip along the slot's +Y like the FBX weapons), a round-topped bronze-rimmed shield with a sun disc on `handslot.l`. Materials named for `VellmarkVisualsBuilder`'s accessory colours (gold, bronze, lapis, linen, hair_black, cape_darkred, wood, eye_glow). To wire in (as the Mummy Priest): `export_v` → `Art/Chapter5/V_mummy.fbx`, `V_tomb_warden.fbx` + textures, builder `Names`/attacks → `V5_mummy`, `V5_tomb_warden`, point `enemy_mummy` / `enemy_tomb_warden` at them. **Creatures** `Blender/Ch2_Creatures.blend`, built by `Blender/tools/ch2_creatures.py` (`build_all`, `export_all` → `Art/Resources/Creatures/<Name>.fbx`): **Scorpion** and **GiantScorpion** (segmented back with dark plates, pincers, 4 legs a side with knees, a 5-segment tail arching forward to the sting; the giant has spikes and bigger claws), **Scarab** (green shell with a seam and gold rim, gold horn, 3 legs a side), **Cobra** (banded rearing neck, spread hood with eye-spots, fangs, forked tongue; `Tail` = two coils on the ground), **Vulture** (hunched body, white ruff, bald pink head, hooked beak, tucked talons; wings are `Leg_L0` / `Leg_R0` from the shoulders with fanned primaries, a fan tail), **Jackal** (the approved Chapter 0 wolf made slimmer with taller ears, a narrow muzzle, a black saddle, pale belly/paws, a black-tipped tail). Part names / pivots as `CreatureVisual` expects; tinted materials named `Chitin_*` / `Hide_*` / `Fur_*`. To wire in: `creatureModel` = Scorpion / GiantScorpion / Scarab / Cobra / Vulture / Jackal on the six definitions (Chapter 0's wolves keep "Wolf"). Previews `Blender/previews/{mummy,tomb_warden}_{a,b}.png`, `{scorpion,giant_scorpion,scarab,cobra,vulture,jackal}_a.png`, `jackal_b.png`.
- **Desert enemies approved and in** (2026-10-27): **Mummy / Tomb Warden** → `Art/Chapter5/V_mummy.fbx`, `V_tomb_warden.fbx` + `Textures/vm_mummy.png` (= the Mummy Priest's palette), `vm_tomb_warden.png`; `VellmarkVisualsBuilder` `Names` + attack `1H_Melee_Attack_Slice_Diagonal` for both (the skeleton rig's 14 clips) → `V5_mummy`, `V5_tomb_warden`; `enemy_mummy` / `enemy_tomb_warden` point at them (colour white like the other V5 enemies; scales 1.15 / 1.55 kept). **Creatures** → `Art/Resources/Creatures/{Scorpion,GiantScorpion,Scarab,Cobra,Vulture,Jackal}.fbx`, `creatureModel` set on the six definitions (Chapter 0's wolves keep "Wolf"). `ch2_creatures.py export_all` now gives each creature's parts their plain names for its export (Blender had made them "Body.001"…; the game looks parts up by exact name). `CreatureVisual` death: a model's legs splay 30° (85° was for the built Y-up sticks: model legs went up like quills), and a model's body no longer sinks away from its legs. Checked in a throwaway scene (rest, walk, death of all six + the Queen) and in the rebuilt enemies sheet.
- **Tomb Warden rebuilt as an archer** (found while wiring: `enemy_tomb_warden` is ranged — `ArcherSkills` volleys, sun arrows, backsteps — and the approved model held a khopesh and shield; the user chose "give it a bow"): `Blender/TombWarden.blend` is now built on the archer rig (`SkeletonArcher.blend`, `Skeleton_Rogue` body, no hood) with the same jackal helm, collar, kilt, bracers and greaves (bone-relative, same 41 bones) and a gold-and-bronze **sun-bow** (the skeleton crossbow: gold arms, bronze head, wood stock, lapis bands, a gold sun disc with rays). The khopesh version is kept as `Blender/previews/TombWarden_khopesh_20261027.blend`. Attack clip `1H_Ranged_Shoot`. **Fixed for the Skeleton Archer too**: its model had no `1H_Ranged_Shoot` clip (the builder fell back to Idle — it never visibly shot), and its crossbow pointed straight up in the real aim/shoot clips (the earlier "solved" orientation was checked on a pose that isn't in the game). The archer file now carries `1H_Ranged_Aiming/Shoot/Shooting/Reload` (taken from `V_c1_ahrin.fbx`, identical rig), and both weapons are re-oriented in the aiming pose (stock forward, arms level); checked by sampling `1H_Ranged_Shoot` on `V5_skeleton_archer` / `V5_tomb_warden`. Note: after `BuildSome` re-creates a controller, the prefab's controller can read as null in the same editor call (stale in memory; the file is right) — reimport the prefab before checking.
- **Crossbow angle, final** (same day): pointing the weapons forward in the aim made them point into the floor in Idle (the KayKit 1H ranged clips turn the hand ~90° from the idle hold). Both the Skeleton Archer's crossbow and the Warden's sun-bow are now set halfway: ~45° down at rest, ~45° up when shooting (a lobbed shot). Sheets rebuilt; tests 153/153; saves unchanged; editor on Title. **Awaiting the user's look at the bow Warden** (`Blender/previews/tomb_warden_{a,b}.png`). Next in the queue: trees per chapter (audit done: Ch0 + Ch1 share the Kenney Nature set, Sunwell Kenney palms, Saltreach none, Vellmark `CityKit.Tree` = code-built cylinder + three balls).
- **Trees per chapter (Blender, awaiting approval)** (queue item, 2026-10-27). Audit: Chapter 0 (Homestead) and Chapter I (Town + outskirts, 520 trees) share the Kenney Nature tree set; Sunwell uses Kenney palms; Saltreach has no trees; Vellmark's `CityKit.Tree` is a code-built cylinder + three balls. **`Blender/Trees.blend`**, built by **`Blender/tools/trees.py`** (`build_all`, `export_all`), 15 trees, faceted leaf clusters (displaced icospheres, two leaf tones), six-sided tapered trunks, origin at the trunk's foot, 5–10 m, 96–1,790 tris: **Ch0 lake homestead** `TR0_Spruce`, `TR0_ScotsPine` (bare orange trunk, flat crown), `TR0_Birch` (white trunk with black marks); **Ch1 Ashvale** `TR1_Oak`, `TR1_Linden`, `TR1_FieldMaple`; **Ch2 Sunwell** `TR2_DatePalm`, `TR2_DatePalmBent` (ringed trunks, two-sided drooping fronds, date clusters), `TR2_Acacia` (umbrella crown); **Ch3 Saltreach** `TR3_WindPine` (crown streaming downwind), `TR3_SaltSnag` (bleached dead tree with roots), `TR3_Tamarisk` (grey-green clump, pink flowers); **Ch5 Vellmark** `TR5_Plane` (patchy bark), `TR5_Lime` (clipped ball), `TR5_Willow` (hanging curtain). Previews `Blender/previews/trees_ch{0,1,2,3,5}.png`. Planned wiring after approval: Homestead + Town/outskirts swap the Kenney trees for their set (same spots, colliders as now), Sunwell's Kenney palms → TR2 (+ acacias on the dunes), Vellmark `CityKit.Tree` → TR5 (planes on the avenues, limes in the Crown Hill gardens, willows round the Lantern Gardens pond), Saltreach gets a few wind pines / snags / tamarisks on the dunes and cliffs (new spots, kept off paths and the NavMesh).
- **Tree sets approved and in** (2026-10-27): 15 trees exported to `Art/Resources/Trees/TR*_*.fbx` (shared URP materials in `Trees/Materials`, instancing on). **`Editor/TreeSwap`** (menu "Ashvale/Swap Trees (per chapter)"; rerun after rebuilding any of these scenes — not hooked into the builders): every Kenney tree (a `tree_*.fbx` instance under `Art/Kenney`) and every code-built Vellmark tree (`CityKit.Tree`, the `OcclusionFadeAlways` object) keeps its object and colliders, stops drawing, and gets a "Kit Tree" child — the chapter's species at the same height (Vellmark ×1.25), species picked by a position hash — plus an `OcclusionGroup` so the new model fades when it hides the hero. **Homestead** 906 (spruce 45 % / Scots pine 30 % / birch 25 %; the apple-tree spot gets the field maple), **Town + outskirts** 588 (oak / linden / field maple), **Sunwell** 38 palms (date palm / bent) + 24 acacias planted on open walkable sand (trunk capsule on the Wall layer + a carving `NavMeshObstacle`, kept 5 m from anything and 8 m from spawn / NPC / door spots; checked: a path across one bends round the trunk), **Saltreach** 46 new trees on ground that isn't walkable but is in sight of it (no NavMesh within 8 m, NavMesh within 17 m, slope < 16°, terrain only): wind pines (all leaning inland, away from the sea) / tamarisks / salt snags along the dune ridge behind the town and the two side edges, **Vellmark** 70 (18 willows round the Lantern Gardens pond, 15 limes on Crown Hill, 37 planes). Checked in renders of every scene and in play (Sunwell: no errors, carving works); tests 153/153; saves unchanged; editor on Title. Next in the queue: creature textures, real town roofs, interior furniture, builder Box/Mat tidy-up, recorded-audio list; plus the new items (Ashvale town walls/towers, the lighthouse insides).
- **Queue (user, 2026-10-27)**: creature textures dropped (the creatures keep flat colours like the rest of the game); "real town roofs" is covered by the building kits. Now: interior furniture.
- **Saltreach furniture (Blender, awaiting approval)**: `CoastBuilder.Place` already loads `Art/Saltreach/Furniture/<name>.fbx` before falling back to the box stand-ins (`StandIn`), so the 37 pieces are modelled under exactly those names: the stand-ins' layouts were exported from Unity (`Blender/tools/sr_furniture_standins.json`: every box / cylinder / ball with position, rotation, size, colour) and rebuilt by **`Blender/tools/furniture.py`** (`build_all`, `export_all`) in **`Blender/Saltreach_Furniture.blend`**: bevelled solids, wide wooden boards split into planks with seams, 12-sided turned posts, smooth balls; footprints, heights and collider boxes unchanged. 19,416 tris for all 37. Pieces: SR_Bed, SmallBed, BedDouble, Crib, Table, TableRound, Chair, ChairFallen, Bench, Stool, Wardrobe, Dresser, Shelf, Pantry, Bookcase, Stove, Fireplace, Oven, Desk, SchoolDesk, Workbench, NetFrame, Washstand, RockingChair, Rug, CoatRack, WineRack, Counter, Pew, SeaChest, FishRack, Sacks, Blackboard, PlankStack, Sawhorse, BarrelStaves, Painting (the staircases come from the building kit). Previews `Blender/previews/furniture_{overview,a,b}.png`. On approval: export, and a dresser for the built Coast scene that swaps each piece's stand-in boxes for the model and rewrites `HouseLevels` (contents + floor lists). Ashvale's interiors (TownInteriorsPass decor) and the Homestead come after, reusing these pieces where they fit.
- **Saltreach furniture approved and in** (2026-10-27): the bookcase rebuilt as an open case (the stand-in was a solid box with dark boxes faking the shelves, the books hidden inside them); 37 pieces exported to `Art/Saltreach/Furniture/SR_*.fbx` (materials `Furniture/Materials`). **`Editor/FurnitureSwap`** (menu "Ashvale/Chapter 3/Swap in the Saltreach furniture"; a fresh Coast build loads the FBX by itself): 1,827 pieces swapped in the built scene — stand-in boxes out, model in, its renderers in their places in `HouseLevels` (floor lists; contents rebuilt), search spots and collider boxes kept. Checked in play (the tavern: furniture shows, the walls cut away, floors hide right); console clean; saves unchanged.
- **Ashvale interiors (awaiting approval; the Town scene is NOT saved with them)**: `Editor/InteriorSwap` exports each "Interior Decor" group's box layout (`Blender/tools/av_interiors_layout.json`, 75 groups, 698 parts; a lone box is a group of one), rebuilt by `furniture.py` into `Blender/Ashvale_Interiors.blend` → `Art/Props/Ashvale/Interiors/AV_<building>_<group>.fbx` (exported); `InteriorSwap.SwapAll` puts them in (boxes out, a box with a collider keeps it, wall decor keeps hiding with its wall), `FitShellPieces` gives the shells' counters, the inn's tables and hearth, the guild's desk, bench and notice board the matching Saltreach pieces fitted to the boxes. The forge's coals and the inn's fire stay as glowing boxes (the fire lights hang on them). Renders `MJ3D/Temp/Screenshots/av_int_*.jpg` (copied to `Blender/previews/av_int_*.jpg`). On approval: open Town, run `SwapAll` + `FitShellPieces`, save.
- **Ashvale interiors approved and in** (2026-10-27): Town scene — `InteriorSwap.SwapAll` (124 decor groups) + `FitShellPieces` (10: counters, the inn's tables and hearth, the guild's desk / bench / notice board), saved; no broken wall-decor references; checked in play (the Blacksmith: models show, walls cut away, NPCs in place); console clean; tests 153/153; saves unchanged; editor on Title. **Audit now**: Coast 918 (was 22,454: lighthouse tower 319, Sea Chapel 54, a few house leftovers), Town 314 (was 1,134: the town walls 185 + towers 96), Desert 245 (Far Oasis 70, Sunwell village 37, Temple of the Sun 28…), Vellmark 31, Homestead 25, Sandbox 42 (test scene). Queue next: Ashvale town walls + towers, the lighthouse tower, the Sea Chapel's insides, Sunwell's points of interest; then the builder Box/Mat tidy-up and the recorded-audio list.
- **Ashvale town walls (Blender, awaiting approval)** (queue item, 2026-10-27): `TownWallBuilder` builds the curtain wall from stone boxes (`Wall`, `Plinth`, `Cap`, `Merlon`s per section), cylinder towers (`Body`, `Corbel`, merlons, a code-made cone roof) and a box gate arch — 281 primitives. **`Blender/Town_Walls.blend`**, built by **`Blender/tools/town_walls.py`** (`build_all`, `export_all`), in the building kits' dressed stone (`AVW_Stone/StoneDark/Slate/Iron`): **`AVW_Wall`** (4 m piece, 1.8 m thick, battered plinth, block coursing both faces, cap, merlons with arrow slits on the outer edge, a low parapet on the walk side; 876 tris), **`AVW_Tower`** (r 3.2 m, 11 m: battered foot, course lines, arrow slits, 16 corbels, crenellated ring, slate cone above it with an iron finial; 1,332 tris), **`AVW_GateArch`** (one solid mass over the 7.2 m opening, elliptical arch with radial joints and a keystone, raised portcullis teeth, merlons; 658 tris). Previews `Blender/previews/town_walls_{a,gate}.png`. Plan after approval: a dresser like the building kits — each section's boxes keep their colliders and stop drawing, `AVW_Wall` pieces stretched along the section, towers scaled to each tower (the gate towers are r 2.6 / 10 m), the arch over the gate; the `OcclusionGroup`s pick the new renderers up as children.
- **Town walls approved and in** (2026-10-27): `Art/Props/Ashvale/Walls/AVW_{Wall,Tower,GateArch}.fbx` (materials `Walls/Materials`). **`Editor/TownWallDresser`** (menu "Ashvale/Dress Town Walls (Blender kit)"; rerun after "Build Town Wall"): 16 parts — each wall section's `Wall` box gives the line, the old merlons say which side is outside, `AVW_Wall` pieces stretched along it; each tower's `Body` gives radius/height for a scaled `AVW_Tower`; `AVW_GateArch` over the south gate; every old box / cylinder / cone keeps its collider but loses its mesh; the `OcclusionGroup`s fade the new pieces (checked in play: the wall between camera and hero ghosts). Town saved; console clean; tests 153/153; saves unchanged; editor on Title. Left in the queue from this: the South Gate's closed gate leaves (`Town/South Gate/Gate`, a box) — a wooden gate model.

## 2026-10-27 — Lighthouse + South Gate remesh (approved, saved)
- New `Blender/Remesh_Pieces.blend` (built by `Blender/tools/remesh_pieces.py`): 25 pieces (LH_Wall … LH_Kerb, AV_Gate) authored in the unit space of the Unity shape they replace, exported to `Art/Props/Remesh/*.fbx`.
- New `Editor/PrimitiveRemesh.cs` (menu "Ashvale/Remesh Shapes (lighthouse, gate)"): swaps only the mesh of each named shape under the Coast "Lighthouse" root (322 parts) and the Town "South Gate/Gate" (1). Objects, colliders, TowerLevels/cut-away references stay; slot 0 keeps the object's colour (textured materials become flat "(flat)" copies in the texture's average colour), the model's mortar/iron/brass follow in the extra slots.
- Approved and saved: the menu ran on Coast (322) and Town (1). Play-checked: the lighthouse hall cut-away and stairs work, the gate draws closed from outside; no console errors. EditMode 153/153. Saves untouched (89E7FCE5B48B / F5072794DAB6), slot 1.

## 2026-10-27 — Saltreach cemetery (Sea Chapel leftovers; approved, saved)
- The chapel itself was already dressed by the building kit; the 54 shapes left under "Sea Chapel" were the cemetery: 34 gravestones, 19 open graves, the wall.
- `remesh_pieces.py`: `CEMETERY` set (`build_all(CEMETERY, "Cemetery")`, `export_all(folder, "Cemetery")`): SC_Grave_A (round top, carved cross), SC_Grave_B (stone cross on a stepped base), SC_Grave_C (gabled, broken shoulder), SC_Grave_D (weathered), SC_OpenGrave (dark pit, earth lip, dug pile, spade), SC_CemeteryWall (dry stone, coped). New materials RMX_Carve / Lichen / Earth / Wood.
- `PrimitiveRemesh`: map values may list variants ("A|B|C|D", picked from the object's position); `Cemetery` map on the Coast "Sea Chapel" root; `SettleOnTerrain` puts the stones' feet in the ground and lays the open graves on the slope (the hill was reshaped after they were placed, so several were buried). Menu renamed "Ashvale/Remesh Shapes (lighthouse, gate, cemetery)".
- Approved and saved (menu: Coast Lighthouse 322 / Sea Chapel 54, Town gate 1). Play-checked: stones and open graves sit on the slope, no console errors. EditMode 153/153; saves unchanged; slot 1.

## 2026-10-27 — Sunwell points of interest (approved, saved)
- New `Blender/tools/sunwell_pieces.py` (execs remesh_pieces.py for its helpers; collection "Sunwell" in Remesh_Pieces.blend): 27 pieces → `Art/Props/Remesh/DS_*.fbx`. Far Oasis: DS_RimRock_A/B/C, DS_Reeds. Village: DS_AdobeWall, DS_Counter, DS_Awning, DS_Pole (posts, ladder sides, banner poles), DS_Rung, DS_KivaWall, DS_KivaRoof, DS_Drum_A/B/C (totem drums), DS_Eyes, DS_Wings, DS_BrazierBowl (emissive coals), DS_BrazierStand, DS_Banner, DS_Lamp. Temple: DS_TempleBase (platform + terrace), DS_TempleHall, DS_TempleRoof, DS_Column, DS_TempleDoor (bronze leaves ajar), DS_SunDisc, DS_Step (16 steps).
- `PrimitiveRemesh`: maps FarOasis / SunwellVillage / Temple on the Desert scene; menu now "Ashvale/Remesh Shapes (lighthouse, gate, cemetery, Sunwell)". Fixes: the object's own colour now goes to the model's "RMX_Main_…" slot found by name (triangulating concave outlines changed the submesh order); a re-run keeps an object's current variant; the variant pick also uses height (stacked totem drums). `U.build` triangulates n-gons.
- Left as they are: the plaza floor, the pool bottoms/water and the Adobe Kit's flat roofs (already part of the approved kit).
- Approved and saved (menu: Far Oasis 68, Sunwell Village 107, Temple 28). Play-checked in Sunwell: village draws right, no console errors; the Temple porch is still reachable on the NavMesh (path complete). EditMode 153/153; saves unchanged; slot 1.
## 2026-10-27 — Vellmark belfry + Homestead leftovers (approved, saved)
- New `Blender/tools/leftover_pieces.py` (execs sunwell_pieces.py; collection "Leftovers"): sizes go in in metres so joints/planks come out the same size whatever the box. Vellmark: VM_WalkX/Z (flagstones), VM_ParapetX/Z (blocks + coping), VM_Corbel (stepped bracket), VM_Trapdoor (planks, straps, ring), VM_ChainLink (sea-gate chain). Homestead: HS_CellarFloor (flagstones, top lifted 1.5 cm: the yard's grass plane is level with it and showed through), HS_CellarWallX/Z, HS_CellarRoof (boards + beams), HS_LadderRails + HS_Rung, HS_Barrel, HS_Sacks, HS_HarnessPeg (horse collar on a peg, both faces), HS_DenMouth, HS_GardenBed (edging, hilled rows, seedlings), HS_Floor (house floorboards).
- `PrimitiveRemesh`: maps Belfry, SeaGateChain, Cellar, HomesteadOdds (roots Stable / Odds / Yard / House); menu "Ashvale/Remesh Shapes (lighthouse, gate, cemetery, Sunwell, belfry, Homestead)".
- Note: FBX-imported colours come into the Remesh materials lighter than authored (sRGB); RMX_Earth and RMX_Leather were set by hand. Left as they are: the sea/seabed planes, the yard's grass plane, roads, the yard path, the pond.
- Approved and saved (menu: Belfry 17, Sea Gate Chain 12, Cellar 12, Stable/Odds/House 1 each, Yard 3). Play-checked: walking the belfry walk in Vellmark (no errors); the Homestead in play shows the cellar, ladder and peg (its opening cutscene holds the player, so checked by camera). EditMode 153/153; saves unchanged; slot 1. The remesh queue is done: all scenes' visible Unity shapes are now models except ground planes, water and roads.
## 2026-10-27 — Builder helper tidy-up (editor only)
- `BuilderUtil` now has the shared helpers the scene builders each carried a copy of: `Shape(type, name, parent, pos, size, mat, collide, rot, local)`, `LitMaterial(path, colour, smooth)`, `ApplyTextures(mat, texPath)`, `MakeTransparent(mat)`.
- CoastBuilder, DesertBuilder, HomesteadBuilder, VellmarkBuilder, TownGrayboxBuilder, TownInteriorsPass and TownWallBuilder keep their Box/Cyl/Sphere/Mat/Transparent as short wrappers for what is their own (layer rule, static flag, WorldTiling, material folder, the Homestead's half-height cylinders and material-less invisible blockers). HoldBuilder's and Batch19Pass's `Mat` do different jobs and stay.
- No scene was rebuilt. Checked by calling every wrapper by reflection in an unsaved scene: same placement, rotation, scale, collider, layer, static flag and tiling as before. Compiles clean (two old warnings only); EditMode 153/153.
- Queue left: the recorded-audio list.
## 2026-10-27 — Recorded-audio list
- New `Docs/Ashvale/ashvale-audio-list.md`. The project has no audio files: all 35 SFX, 35 music loops, 7 ambience beds and the NPC babble are synthesised in `Scripts/Audio/SynthClips.cs`. The doc lists each one with where it plays and a free source, in three priority tiers; the missing sounds (footsteps, weapon swings, spell casts, creature voices, animals, equip, bells, thunder, water, desert wind, city crowd, fire); and the music choices (re-voice the synth tunes with a free SoundFont, replace with free tracks, or commission).
- Proposed first step (not done): a file lookup with synth fallback (`Resources/Audio/<clip name>`), so recordings can arrive one at a time.
- Open decisions for the user: which licences are allowed beyond CC0 (CC-BY with credits, Sonniss GDC bundle), and the music route.
- The build-out queue from 2026-10-27 is finished.

## 2026-10-27 — Recorded audio: lookup + Kenney CC0 sounds, footsteps, swings
- `Scripts/Audio/RecordedClips.cs`: recordings in `Resources/Audio/Sfx|Music|Ambience/<enum name>/` (any number of variants, random, never the same twice running) take the place of the synth; none = synth as before. `AudioDirector` uses them for SFX, music and ambience; `RecordedClips.Gain` matches loudness to the old synth (measured RMS). `Editor/RecordedAudioImport.cs`: SFX mono + decompress on load, music/ambience streamed.
- 77 Kenney CC0 clips (RPG Audio, Impact Sounds, Interface Sounds; zips kept outside the repo) for HitPhysical, HitCrit, HurtHero, EnemyDie, Pickup, Coin, UiTick, UiConfirm, UiOpen, UiClose, DoorOpen, Gather and the footsteps. Credits in `Art/CREDITS.md`.
- New `SfxKind`s (appended): Swing, StepGrass, StepStone, StepWood, StepSand, StepDirt (each has a synth fallback). `Scripts/Audio/Footsteps.cs` (added by `Hero.Awake`): a step every 0.78 m; surface from the terrain's strongest layer or the floor's material name (an invisible walk box by its own name: "Pier Walk" → wood, "Floor" → wood, else stone). `PlayerCombat` plays Swing when a swing starts.
- Checked: every scene's terrain layers and floor materials map to a sensible surface; in play on the Coast the quay played stone steps and the pier wood steps; no console errors. EditMode 167/167 (14 new: lookup, fallback, no-repeat, surface names, `Footsteps.Surface` material-first rule); the swing and a recorded hit checked playing in Saltreach. Saves unchanged; slot 1; editor on Title.
- Still synth: Swing (no swoosh in these packs), Eat, HitMagic, and everything in priorities 2–3 (`Docs/Ashvale/ashvale-audio-list.md`).
- Priority 2 from the same Kenney packs (2026-10-27): Lever (metalLatch, metalClick; gain 1.8), Creak (creak1–3), Thud (impactWood_heavy ×5; gain 1.4). Checked playing in Saltreach (variants alternate, gains applied); EditMode 167/167; saves unchanged; editor on Title. The rest of priority 2 has no match in these packs and stays synthesised (see the audio list).

## 2026-10-27 — Play-test pass 2: Chapter V arrival → rank A, save slots (1 fix)
- Run on today's build (remeshed belfry, recorded audio), editor start in Vellmark, saves backed up (`Documents/ashvale_save_backup_20261027_playtest`) and byte-identical after. Driven with `Editor/PlaytestDriver` (real dialogue graph) plus direct calls to the job sites, the belfry window, the duel controller.
- **Act 1**: harbour fee ("A tax? For what?" → pay 15 g) → inn night (15 g, Salt and Coin turned in) → register (rank E) → paid trial (40 g) → Mira duel fought for real by the test hero: lost → **yield → back to the preparation stage at full health**; second try won (rank C) → clerk turn-in (+60 g).
- **Mid-chapter save/load in slot 2**: save → change gold/flag/clock/place → load → everything back (gold, flags, rank, quests, place, level). Then a real fight against the three Fog Runner lookouts killed the (ungeared) test hero → **death reset** reloaded the slot-2 save, no errors.
- **C → B**: 4 jobs taken; Fog Runners at 21:30 (lookouts, Ada → "Who pays you?" → **turned in**, +60 g, Ada leaves); Bell Tower (belfry walk on the NavMesh, 4 gargoyles + Nest-Mother, trapdoor → BelfryWindow → Lantern Gardens, +~25 min); River (eels, grate); **Catacombs end to end** (gate → floor 1 → floor 2: Gravewight + Shrine of the Three → back up twice → out at the gate). Collected 3 → **rank B**, board on B → A with "Still in hand from rank C: Below the Graves" (net pay right: 90/105/82/98 g).
- **B → A**: Ledger (Varne → hideout → 4 cutpurses → box → **kept the page**), Missing (Bettany → 3 signs → Ysolde's whole talk), Grey Wagons at 10:00 (ambush, Corra → look inside → **freed them**, Lowtown trust), 3 collected → still rank B (Kael required), Kael at 20:30 (crowd, his skills ran, won; poison cleared, his NPC back) → collected → **rank A** (+150 g). Levy: day 4 → 25 g owed → paid at Vesna.
- **Save slots from the title**: with slot 2 newest the title showed Chapter V (backdrop, "Chapter V · Vellmark", TitleVellmark music, Continue = slot 2); Load Game listed slot 1 (Chapter IV) + 2; Continue loaded slot 2 at the saved spot; Quit to title → delete slot 2 (confirmation text right, "No" preselected) → title back to slot 1 (Chapter IV · The Galleon, GhostShip music), remembered slot 1.
- **Fixed**: Kael between 2:00 and 6:00 refused with "In daylight? To empty stands?" in the dark; now "At this hour? The crowd's gone home to bed…" (`City/UnbeatenJob`).
- Seen, not bugs: the HUD keeps a disabled boss-name label and a faded place subtitle in the hierarchy (invisible). The duel opponent's numbers follow the hero, so an editor-start hero (starter gear, unspent points) loses to Mira and dies to job squads — a real Chapter V hero comes geared.
- Title version line is now just "Version 0.5" (user, 2026-10-27; was "· graybox build"). No console errors in the whole run. EditMode 167/167; editor on Title.

## 2026-10-27 — More CC0 sounds (OpenGameArt)
- Downloaded with the user's OK (14.5 MB, kept outside the repo): rubberduck's *80 CC0 creature SFX* and *100 CC0 SFX*, artisticdude's *Swishes*, qubodup's *Ghost Moans*, Luke.RUSTLTD's *wind1*. In the game: Swing (swish-5…9, gain 0.75), BossRoar (roar_01–03), HeroDie (scream_01–02, 1.2), Eat (eat_01–04, 0.4), Splash (splash_01–02, 1.2), Wail (GhostMoan01–05, 1.3). Musket tried and dropped (a 0.1 s crack, no boom).
- New ambience `AmbienceKind.DesertWind` (appended; synth fallback: gusting wind bed) — `AudioDirector` plays it in the desert by day (was silence); nights keep the crickets.
- Checked in the Desert at 08:00: wind1 playing, each new sound plays its recording; no console errors. EditMode 168/168 (+1: every ambience has a recording or synth; the fallback test now uses Whisper). Saves unchanged; editor on Title. Credits in `Art/CREDITS.md`.
- Picked by name and measurement; the user listened (listening page `MJ3D/Temp/listen_new_sounds.html`) and kept all of them (2026-10-27).

## 2026-10-27 — Queue item (user): dungeon stairs into the walls
- The way up **and** the way down between dungeon floors must not stand as loose stairs in the middle of a room: a **stairway into the wall** (stone arch in a wall, steps disappearing into darkness behind it) in every dungeon — Ashvale dungeon / the Hollow, Temple, Canyon, the galleon's hold, Catacombs. **Chapter IV's ladders up** too (against a wall, up into a hatch/opening). User's choices 2026-10-27 (both directions; the stairway look). Not started.

## 2026-10-27 — Smoke run of every scene + standalone build (1 fix)
- Editor start of all 12 game scenes on today's build (Homestead, Town, Dungeon, Desert + Sunwell plaza, Temple, Canyon, Coast, Voyage, GhostShip, ShipHold, Catacombs, Vellmark): cutscene skipped, hero on the NavMesh, a 5–12 m walk with footsteps, **no console errors** anywhere. Surfaces heard: grass (Homestead), stone/dirt (Town), cave dirt (Dungeon), sand + wind (Desert), stone (Sunwell plaza), wood (Voyage, GhostShip).
- **Fixed**: the Temple of the Sun's generated floors ("Temple Floor") played dirt steps → `Footsteps.ByName` counts "temple" as stone; test cases for Temple Floor / Hold Planks / Cave_Ground. EditMode **171/171**.
- **Standalone Windows release build** (`Ashvale/Build/Windows Release` → `Builds/Windows/Ashvale.exe`, git-ignored): 14 scenes, 869 MB, 1.7 min, no build errors. Launched windowed: reached the title, responsive ~90 s, closed cleanly; its log has no errors or exceptions (Steam: "not running through Steam"). Not played past the title in the build.
- Saves byte-identical (backup `Documents/ashvale_save_backup_20261027_playtest3`); editor on Title.

## 2026-10-27 — Dungeon stairs set into the walls (built; models approved by the user)
- User's request: no loose stairs in the middle of a room; the ways up **and** down go into a wall, as if they lead somewhere; Chapter IV's ladders up too.
- **`Dungeon/StairNiche`** (pure, tested): near each stairs cell (≤ 10 steps), the nearest wall cell in a straight wall (3 wide) with rock 2 deep behind it and room in front (wide landing first, then narrower), not on/in front of a chest, trap, door, key, node, enemy, safe zone or secret wall. `FloorLayout.upNiche/upLanding/downNiche/downLanding`, `UpStand`/`DownStand`. Assigned in `DungeonManager.EnterFloor` before the mesh (not on the Chained Hall; no way down at a branch's end, the Hollow's sealed gate or an expedition's last floor). Found on 100 % of 1,120 sampled floors (5 dungeons × 40 seeds); the Hollow's boss floor and the hold's halls get theirs too.
- **`FloorMeshBuilder`**: a niche's wall face toward its landing is left open (the cell keeps its top as the stairway's ceiling).
- **Models** (`Blender/tools/stairways.py` → `Blender/Dungeon_Stairways.blend` → `Art/Resources/Stairways/`): `DG_StairwayUp` (stone arch, arch stones, keystone, torch sconce, steps climbing into black), `DG_StairwayDown` (same arch, steps going down into black), `DG_HoldLadderUp` (timber frame, ladder up the back into a dark hatch), `DG_HoldStairsDown` (timber frame, companionway treads into the dark). One wall cell each, opening toward the room; box-projected UVs. `Editor/StairwaySetup` (menu Ashvale/Dungeon/Set Up Stairway Materials): DG_Void unlit black, Dusk/Iron/Wood/Flame; the game swaps `DG_Main` for the dungeon's own wall material.
- **`DungeonManager.SpawnProps`**: `InNiche` places the model in the wall cell facing the landing, height = min(wall, 3 m) (taller walls — the canyon's 5 m — get rock above it), its click target in the arch's mouth, a torch at the arch (cold glow below on the ways down; grey hatch light / cold glimmer in the hold; the hold's last deck: planks nailed across). It fades with the walls (a Wall-layer box + `OcclusionGroup`, added after the NavMesh bake). Arrival and death respawn stand you on the landing; map icons and the Hold Chart point at the landings; hold ribs and lanterns keep out of a stairway's mouth. Floors with no fitting wall fall back to the old loose stairs.
- Checked in play: Ashvale dungeon (both, going down lands you in front of the next floor's way up), Temple (sandstone), Canyon (5 m walls), the hold (ladder + companionway). No console errors. New `StairNicheTests` (3); EditMode **174/174**. Saves unchanged; editor on Title. Previews `Blender/previews/st_*.jpg`.

## 2026-10-27 — Music with real instruments (rendered; the user listened and kept all 30)
- **`Tools/render_music.py`**: reads every `Pad(...)` track from `SynthClips.Music` (30: titles, day/night, bosses, voyage, Vellmark districts, Homestead), gives each its instruments (General MIDI: e.g. Ashvale strings + nylon guitar + flute/oboe; desert sitar/shakuhachi/shehnai + taiko; coast tin whistle; voyage/harbour accordion + fiddle; Guild Quarter brass + trumpet; Crown Hill harpsichord; Vellmark title organ + tubular bells), writes MIDI (chords, the low doubling, the bass pulse on the beats, the lead melody exactly as in the source), renders with **FluidSynth 2.6.1** + **FluidR3Mono_GM.sf3** (MIT, MuseScore's copy) three passes over and keeps the middle one (a seamless loop with real tails), loudness −17 LUFS (≈ −20 dB RMS, the synth averages −19.5), Vorbis q5 → `Resources/Audio/Music/<MusicKind>/<clip>.ogg` (11 MB total, streamed). Tools downloaded with the user's OK, kept outside the repo.
- The generative tracks stay synthesized: Cave, CaveDeep, Temple, Canyon, GhostShip.
- `RecordedClips` already picks them up; checked in Town: `music_town` (16.8 s) playing, looping, no errors. Test `MelodicMusic_IsRendered_GenerativeStaysSynth`; EditMode **175/175**. Credits in `Art/CREDITS.md`. Listening page: `python Tools/listen_music_page.py` → `Tools/listen_music.html` (git-ignored).
- To redo one track: change its line in `ARR` and run `python Tools/render_music.py <fluidsynth.exe> <FluidR3Mono_GM.sf3> <Kind>`.

## 2026-10-27 — Fire and torch sounds
- Downloaded with the user's OK: PagDev's CC0 "Fireplace Sound loop" (fire.wav, 29 s stereo, kept outside the repo) → mono seamless 24 s loop (body crossfaded with its own continuation), −20 LUFS → `Resources/Audio/Sfx/Fire/fire_loop.ogg` (249 KB). New `SfxKind.Fire` (appended; synth fallback: filtered-noise roar + pops).
- **`Audio/FireSound`** (Torch / Brazier / Hearth): `AudioDirector` runs `FireSound.UpdateAll` 5×/s — only the 6 nearest fires to the hero play, loudness from the hero's distance (full within 1.2/2/2.5 m, silent beyond 9/14/16 m), spatial blend 0.35 for pan only, pitch by size (torches brighter, hearths deeper), random start.
- Hooked: every `FireFlicker` (the forge's coals, the desert camp, the Temple's fires); the arena's night torches; the dungeon stairways' torches; the builders (Sunwell braziers, the Homestead fire pit, the Ashvale inn's fire); `Editor/FireSoundsPass` (menu Ashvale/Audio/Add Fire Sounds) put them on the 9 fires in the saved Desert, Homestead and Town scenes. Not on: Saltreach's cold hearths, oil street lamps, candles, the hold's lanterns.
- Checked in Sunwell: the brazier 3 m away crackles (vol 0.48), braziers beyond 14 m silent; no errors from the game. EditMode 175/175. Saves unchanged; editor on Title. Credits updated.

## 2026-10-27 — Dark music with real instruments (the user listened and kept all five)
- **`Tools/render_dark_music.py`**: the five generative tracks (not `Pad(...)` tunes, so `render_music.py` can't read them) written anew as music in the same keys, scales and mood, from fixed seeds (a re-run gives the same notes), rendered with the same FluidSynth + FluidR3Mono:
  - `Cave` (48 s, D dark minor): low string drone, celesta and harp bells with echoes, a far horn.
  - `CaveDeep` (47.6 s, A): contrabass drone, cello a semitone above, a timpani heartbeat every 1.7 s, low tubular bells and celesta.
  - `Temple` (48 s, D hijaz): choir drone, a temple bell every 12 s, a shakuhachi wandering the scale, harp.
  - `Canyon` (48 s, A aeolian): wide string chords Am F G Em, distant taiko, a pan flute, harp.
  - `GhostShip` (64 s, D): drone with a minor-second rub, tremolo strings on the synth's eight sour chords, the synth's music-box tune (every fifth note flat, by pitch bend) with its echo, two far-off voices sliding down at 13 s and 41 s.
- Loops: three passes rendered, the middle kept, its last 80 ms blended into the audio just before it; no chorus; one fixed gain per piece to −19 LUFS (a little under the melodic −17, so the dungeons stay hushed), because loudnorm's moving gain broke the loop seam. Seams measured clean.
- `Resources/Audio/Music/{Cave,CaveDeep,Temple,Canyon,GhostShip}/` (same clip names as the synth), streamed, ~2.6 MB. Every `MusicKind` now has a rendered track; the synth stays the fallback. Test renamed to `EveryMusic_IsRendered_AndKeepsItsSynth`; EditMode **175/175**.
- Checked in play (Title, `MusicOverride`): Cave, GhostShip, Temple play the recordings (stereo, new lengths), no errors. Saves unchanged; remembered slot 1; editor on Title. Credits updated. Listening page `Tools/listen_dark_music.html` (git-ignored).
- To redo one: change its function and run `python Tools/render_dark_music.py <fluidsynth.exe> <FluidR3Mono_GM.sf3> <Kind>` (set `ASHVALE_MUSIC_OUT` to render a preview elsewhere first).

## 2026-10-28 — Work queue from the user's cutscene review (answers given; nothing started yet)
Numbers are chapter,cutscene in Cutscene Gallery order (confirmed by the user).
- **Models (Blender, approval first):** a menacing Mossfang Hollow entrance (only the Hollow); talking mouths with visible teeth for everyone who speaks (dialogue window and cutscenes).
- **Voices:** babble about twice as loud (+6 dB), dialogue and cutscenes. 3,2 Tobias and 3,12 the captain speak with the Chapter III accent.
- **Animation:** 0,3 and 1,1 the cart horse walks (legs move). 4,2 the survivor's collapse is animated. 4,1 the survivor faces what he sets down. 4,9 the oars are in the middle rower's hands. 4,4 Ezra's chains are fixed to his body, not his head.
- **Staging:** 1,1 the villagers' meeting at a long trestle table with benches in the square by the well (not at the well). 1,5 the two on the bench no longer overlap, and the camera pulls back. 2,8 the main building collapses too (it blocks the view of the ruined town). 3,4 the camera angle changes so Tobias doesn't hide the lamp. 3,5 a clearly visible full moon, with fog on the sea. 3,9 a fishman is always on the ghost ship's deck when she comes alongside. 4,1 the bailer is set further away so it doesn't block him while he talks. 4,6 only one chain is left, and it breaks (in the gallery any one; in play the actual last). 4,7 Clear Water happens by day. 4,8 a bright moonlit night.
- **Effects:** 2,4 screen shake on the tremor.
- **Sounds:** 2,1 worm in/out of the sand; 2,8 buildings collapsing; 2,9 hits on the scorpions/creatures; 3,2 the fishman out of the water; 3,3 repair sounds; 3,9 the plank hitting our ship; 3,10 the boss landing on the deck; 3,11 splashes and tentacles surfacing; 3,12 blows on the deck; 4,1 setting things down; 4,5 the chain snapping.
- **Gallery:** clean cut from one cutscene to the next (black or a loading screen, never a frame of the next one or the game camera). Add the Chapter V cutscenes.
- **Save:** after 4,2 He collapses, an autosave into the current slot (with .bak); if the hero dies, load back to the collapse with the two-hour timer reset.
- **Older work still open, added to this queue (the user asked, 2026-10-28):** the four Sea Chapel statues in Blender (weathered grey stone sailors with spyglass / linstock / wheel / book; the user said "later" on 2026-10-24); a full play-test of Chapters 0–IV on the new build (models, sounds, music, stairways); Chapter V Act 3 planning (the user's design answers first); add `_Recovery/` to `.gitignore`.
- **Rule from this review:** anything that would make a sound in reality makes one in the game; ask when unsure (`ashvale-working-rules.md`).

## 2026-10-28 — Chapter V Act 3 decisions; `_Recovery` ignored (this session; the cutscene queue is with the cc-fork session)
- **Act 3 (Ruler's Day) design answers** are in `ashvale-chapter5-story.md` › "Act 3 details": it starts a few days after rank A; the city stays open between the daily events; entry fee 500 g + tax; Day 1 archery and strength timing mini-games plus food stalls; betting only between Day 2 rounds; gold per round plus an item after the semi-final; a Rennick scene about Corwin after the semi-final. Nothing is built yet.
- **`_Recovery/`** (Unity's crash-recovery scene copies, 6.3 MB, 18 files) is now in `MJ3D/.gitignore`, placed after the "never ignore meta files" rule so `_Recovery.meta` is covered too. Nothing in the game references those files. With the user's OK they were removed from the index (`git rm -r --cached`; 19 deletions staged, the files stay on disk).
- **Chapter V plan, more (same day)**: Act 3 cutscenes (the festival opening; the Governor's speech, full text agreed: "the Sword" unnamed and sealed under the sea, the Shadow in chains, Vaelor Morne "the Traveller… in the flash of a circle" with the reward doubled; an opponent intro before every tournament fight) and Act 4 details (Rennick knocked aside; Ezra leaves through a teleport circle; the chase is run-only, 2–3 min, ends at Hask; ending cutscene + statistics card, no cell night; the hero loses all gear, inventory and gold) are in `ashvale-chapter5-story.md`. Also: round prizes 150/300/500 g + a class weapon after the semi; Day 2 rounds at morning, noon and evening; 8-fighter bracket; the bard sings propaganda; a safe festival; Day 1 games pay gold only; the waiting days (decorations, visitors, guards and posters, the fighters around town); Kael's Day 1 taunt; no love interest in Chapter V.

## 2026-10-28 — Cutscene review: sounds and quick fixes (built, play-checked in the gallery)
- **Voices**: every babble syllable normalised to the same peak (0.9) and played a little louder (cutscenes 0.55→0.66, dialogue 0.45→0.54): about +6 dB. **Tobias Wren** (`npc_keeper`, "Tobias…") now speaks Saltreach (he was mapped to Ashvale). The captain (`Captain Maren Holt`, `npc_crew_captain`) was already Saltreach. New `VoiceAccentTests`.
- **New sounds** (`SfxKind` appended: `Rumble`, `Collapse`, `Repair`, `Plank`, `ChainSnap`, `Place`; synth fallback for each; recordings in `Resources/Audio/Sfx/{Repair,Plank,ChainSnap,Place}`, CC0 rubberduck tools + Kenney impacts):
  - Worms breaking the sand: `Sandworm.SandBurst` → rumble and thud on every breach, out or in (cutscenes and the fight).
  - Tremors and quakes: a ground rumble (`SunscarScene.Rumble`). The totem landing: a thud.
  - Sunwell falling (`SiegeChaos`): `Collapse` for houses (pitch by size) and walls, a thud as each heap settles, and palms and stalls thud as they land.
  - 2,9: swing, hit and death on each spider.
  - Fishmen climbing out (3,2 and the tide in play): splash, then a wet slap onto the quay.
  - 3,3: tools on brass (`Repair`); clockwork clicks and the lens creaking round. 3,4: match strike and an oil "whoomph".
  - 3,9: the galleon grinding alongside (creak, thud); the plank slamming onto the rail (`Plank`). 3,10: creak and whoosh on the leap; thud and splintering boards on the landing.
  - 3,11: the blow on the keel, her timbers groaning; the boss into the sea; every arm surfacing or going under (`Kraken.SeaBurst`, also in play); the Kittiwake sinking (creak, rumble, splashes).
  - 3,12 and play: every arm slamming the deck (thud and planks); the survivor hacking at an arm (swings and hits).
  - 4,1: unlashing and setting down each object; it lands on the boards. 4,5: `ChainSnap` at the pillar, then the links clattering along the floor.
  - Found while checking: "Gather" (now a soft, quiet recording) had stood in for many sounds and was close to silent. Replaced: fishing cast (rod whip), bobber plop and bite, catch splash; pitching the tent; holy bombs and survivor crafting (cloth); fishmen eating.
  - The cart (0,3 and 1,1): hoof clops on every footfall, and the wheels creak now and then.
- **Fixes**:
  - 2,4: cutscene shake is linear, and the camera rocks as well as jolts (it was squared: a tremor moved it about 4 cm).
  - 2,8: **Sunwell's dressed houses were static-batched**, so they sank and caved in (the colliders did) while the drawn mesh stood still. The Great House did "collapse" but stayed in view. New `SiegeChaos.Breakable`, and `SunwellDresser` clears batching on all breakables (menu "Ashvale/Chapter 2/Unbatch Sunwell's breakable buildings"; 83 objects in the saved Desert scene).
  - 3,4: the match shot is from the far side of the lamp. 3,5: night forced, a big moon disc over the sea to the north, `FullMoon` and the hour reset afterwards.
  - 3,9: six fishmen ride the galleon's deck in from the fog (parented to her, removed at the end).
  - 4,1: the survivor faces what he sets down, standing 2 m clear, with the camera at his side. Cause: speakers kept being turned to the hero every frame; new `Cutscene.StopFacing`.
  - 4,2: `BuddyFisher.Faint()` (sway, knees go, falls back, bounce); the camera pulls back to show it. Afterwards an **autosave** into the current slot ("Game saved."). His death, or yours on deck, loads the last save, which is now this moment with the full two hours.
  - 4,4: chains end on Ezra's chest and spine bones, not head height.
  - 4,6: only the last chain hangs (in play the seal just broken, in the gallery any one) and snaps on screen (`ChainedHallStage.OnlyChainLeft` / `SnapChain`).
  - 4,7: Clear Water at 10:30. 4,8: `DayNightLighting.MoonBright` 1.9 for By Moonlight.
  - 4,9: `RowingPose` gives the oars to the rower amidships. Each handle sweeps through the stroke just above its oarlock, and his arms reach it (two-bone reach). The blades are flat paddles; they were 2.6 m boards rearing out of the water.
  - 0,3 and 1,1: `WagonGait`: the horse's legs swing in a walk (diagonal pairs) and the wheels roll, at the wagon's real speed.
  - 1,1: the meeting at two tables (`SR_Table`) with benches (`SR_Bench`) beside the well. Six villagers seated with the KayKit `Sit_Chair_Idle` (`SitPose`, a playable over the animator; `CinematicAssets.sitChair/table/bench`); one stands at the end, Fennick at the head. The orbit circles the table.
  - 1,5: the two stand 1.5 m apart, and the cameras are pulled back.
  - **Gallery**: a black curtain (sorting 32000) from the end of one scene until the next has been running 0.5 s, then it lifts over 0.4 s. "Loading…" shows while travelling.
- **Still primitive shapes, found while checking (models needed)**: the boarding plank (3,9 and play), the scene boat and its oars (4,8 and 4,9), the survivor's canvas bundle (4,1), the falling-debris cubes in Sunwell.
- After the user's answers: **the captain's voice raised** (`Cutscene.VoicePitch` has a by-ear table: `npc_crew_captain` 1.1, was 0.92; the dialogue window now uses the same function, so he sounds the same in both). **"The City of Adventurers" moved to the Chapter V page** (it opens the chapter, before the other session's Act 3–4 scenes).
- Checked in the gallery: Sunwell falls (the Great House and the dressed houses), Opening (table, seats, cart gait), He collapses (the faint), The City of Adventurers (oars in his hands). EditMode tests pass; saves unchanged; slot 1; editor on Title.

## 2026-10-28 — Blender: the menacing Mossfang Hollow entrance and the four Sea Chapel statues (awaiting the user's approval)
- **Hollow entrance** `Blender/tools/hollow_entrance.py` → `Blender/Hollow_Entrance.blend` (one mesh, `HE_Hollow_Entrance`, ~9.3k tris, 16.6 × 11.3 × 10.9 m; origin the middle of the threshold; the mouth 3.6 × 3.4 m, facing -Y = Unity +Z, the same way as the graybox). It has a craggy hill with broken spires round a black throat; pale fangs hanging from the lintel and rising from the floor, plus two great tusks; moss laid onto the tops by raycast; an old mine frame with a cracked post and a sagging cap; webs in the top corners; a skull and bones at the threshold; the guild's warning board with a slack chain; two iron torch baskets. Previews: `Blender/previews/hollow_entrance_{34,front,back}.png`.
- **Chapel statues** `Blender/tools/chapel_statues.py` → `Blender/Chapel_Statues.blend`: `CS_Lookout` (spyglass to his eye, knitted cap), `CS_Gunner` (linstock with its coiled match-cord, tricorn), `CS_Helmsman` (both hands on a wheel on its post, captain's tricorn, beard), `CS_Chaplain` (hooded robe, the face in shadow, an open book, a sun pendant). Weathered grey stone with lichen, on a 1.3 × 1.3 × 0.6 m plinth with a worn name plate; ~1.2–1.8k tris each; origin the plinth's middle on the floor, facing -Y (toward the compass at facing 0). Previews: `Blender/previews/chapel_statues_{front,back,close_a,close_b}.png`.
- **After approval**: export FBX (Art/Resources); the entrance replaces the graybox Cliff / Rock L / Rock R / Lintel / Mouth in Town's "Mossfang Hollow Entrance", keeping the interactable, the glow, the name plate and the spawn, with colliders for the rock. That waits until the cc-fork session is out of Town.unity. `ChapelStage.Statue` loads the statue models instead of its primitives, keeping the ids, interactables and facing logic.
- **Approved by the user (same day) and exported.** Statues: `Art/Resources/ChapelStatues/CS_{Lookout,Gunner,Helmsman,Chaplain}.fbx`, materials from `Editor/ChapelStatueSetup` (menu Ashvale/Chapter 4/Set Up Chapel Statue Materials). `ChapelStage.Statue` loads them by `StatueModels[i]`; their colliders are dropped because the root's box stays the click target; the ids, interactables and facing logic are unchanged; the primitive figure is only a fallback. Entrance: `Art/Props/Hollow/HE_Hollow_Entrance.fbx` + materials (`HE_Void` unlit). `Editor/HollowEntrancePass` (menu Ashvale/Chapter 1/Dress the Hollow Entrance) is written but **not run yet**: it hides the graybox renderers (their colliders stay), adds the model on the Wall layer with a mesh collider, and rebuilds the Town NavMesh. It waits until the cc-fork session is out of Town.unity. Shared helper `Editor/BlenderPropMaterials`. Both models checked in Unity (facing +Z, materials). EditMode **183/183**. Not checked in play: the chapel (hold floor 12).
- **Hollow entrance placed (same day).** `HollowEntrancePass` ran on Town.unity: the graybox renderers are off (their colliders stay), and "Hollow Entrance Model" is on the Wall layer with a mesh collider. Checked in play (gallery → Town at `dungeon_path`): the hero lands at the mouth, the door spot is on the NavMesh, and it looks right in the game's light. **Pitfall found:** baking the Town NavMesh in the editor stored the NavMeshData inside the scene, which made Unity write Town.unity as a **binary** file (4 MB, not diffable), and the stale bake would also have stopped `NavMeshBuilder` from baking at load. The pass now bakes nothing: Town bakes at load, as before. The scene is text again and its diff is small. Saves unchanged; remembered slot 1; editor on Title.

## 2026-10-28 — Chapter V Act 3, Ruler's Day: part 1 built (the festival calendar, entry, the speech, the four tournament fights)
- **`City/RulersDay`** holds the calendar, which is pure and tested (`RulersDayTests`). Rank A posts the festival (from `GuildJobs.Collect`, or on the next tick for a save already at rank A) and starts the main quest **`q_ch5_rulers_day`**. Day 1 is 3 days later. The Governor speaks at noon on Day 1. Day 2 is the morning after the speech: Otto at 9, Mordecai at 13, Kael at 19. Day 3 is the morning after the semi-final, with the final at 15. Nothing locks: a missed hour opens on any later morning, and an unheard speech keeps it Day 1. Entry is 500 + 250 tax via a new button on the guild board, whose notice shows the countdown, your entry, and Vaelor's reward doubled after the speech. The Drowned Gull's city tax goes 5 → 10 (the waiting days) → 15 (the festival). Prizes are 150/300/500 less a quarter for the guild and a tenth for tax, plus after the semi-final a weapon for the hero's build: the weapon in hand, else the highest attribute (`item_champions_greatsword` / `_fang` / `_staff`). The final ends at half Rennick's health (new `DuelSpec.stopAtRatio`) and sets `ch5_final_reached`; Act 4 (Ezra) starts there and isn't built yet.
- **Fighting styles:** `OttoSkills`, a front shield that turns aside 75 % of a frontal weapon blow, with a counter-cut, shield bash → overhead, charge, and Bulwark below 40 %. `MordecaiSkills`, with blink plus frost patch, Icefall root → Ice Lance, Frost Floor, and Ice Armour (soaks blows, slows whoever hits him). `KaelRematchSkills` extends `KaelSkills`, whose moves are now protected, with decoys, caltrops, and one cleanse heal. `RennickSkills`, with war cry → leap slam (stun), spinning cut, and Rally.
- **`Cinematics/RulersDayCutscenes`:** `RulersDayScene`, the shared staging (city NPCs stepped off stage, a crowd of townsfolk), and **`GovernorSpeechCutscene`**, the agreed speech word for word. She speaks outside the fountain's south rim (the basin is 28 m across), guards behind her, an arc of 18 townsfolk, the hero in the front row, and the Lowtown man with a guard turning. Cameras sit inside the stall ring. It still needs a Cutscene Gallery entry, which waits until cc-fork is out of `CutsceneGallery.cs`.
- **`Editor/VellmarkAct3`** (menu Ashvale/Chapter 5/Add Act 3 (Ruler's Day) to the open Vellmark), run on Vellmark.unity (+223 lines, text): the quest; duel bodies `DuelOtto` / `DuelMordecai` / `DuelRennick` from DuelMira, wired into `VellmarkManager.duelists`; the 3 prize weapons in the GameDatabase; **Barnaby Quill, Master of the Lists**, at the arena gate (`vm_tournament_next`); and Otto (Garrison yard), Mordecai (Lantern Gardens dock) and Rennick (at Corwin's statue on Lantern Way), who appear once the festival is announced. The people use KayKit city looks until their own models are approved: noble_f for the Governor, official, warrior_m, mage_m, warrior_b.
- **Checked in play** (Chapter5Test scene, no saving): announcement → entry → noon speech (flags, Day 2 scheduled, people and hero restored) → herald early/on time → Otto (front hit −45 vs −175 from behind; an idle hero loses and goes back to the preparation stage) → Mordecai (Icefall) → Kael (caltrops, the cleanse took him from 28 % to 40 %) → semi prize (Champion's Staff for a staff-wielding hero) → final stops at half health → quest objectives complete. No console errors. EditMode **188/188**. Saves unchanged; editor on Title.
- **Next parts:** (3) cutscenes — the festival opening, an opponent intro before each fight, Kael's Day 1 taunt, the Rennick scene after the semi-final — plus gallery entries; (4) festival dressing day by day (banners, visitors, guards, posters), the archery and strength mini-games, food stalls with buffs, the bard, the betting booth; (5) Blender models (the Governor, the herald, Otto, Mordecai, Rennick) for approval; then Act 4.
- **Part 2 (same day): the scenes around the fights.** `OpponentIntroCutscene` plays before each tournament fight's first try (new `DuelSpec.intro / introTitle / introBeat / introLine`; `DuelController.Fight` → intro → `FightNow`). The herald calls the bout; the opponent walks in through their gate and does their thing (Otto beats his shield, Mordecai traces frost runes, Kael waves to the stands, Rennick raises his sword); their name card comes up; they say a line to the hero; "Fighters — BEGIN!". In the final the Governor and two guards take their seats at the top of the stands. Cameras stay over the sand (the sand is about 9 m from the middle). `KaelTauntCutscene` plays an hour after the speech, on Day 1, out in the streets ("See you in the semi. This time I won't hold back."). `RennickTalkCutscene` plays outside the arena's west gate (`Spot vm_arena_gate`) straight after the semi-final: his father went west to a cave under a hill and never came back, and "find me at his statue before the final". At the statue his dialogue lets the hero tell what they know: Ashvale and the Mossfang Hollow, Corwin alone against the Spider Queen, and — if `queen_dead` — that the hero killed her. Flags: `ch5_kael_taunt_seen`, `ch5_rennick_talk_seen`, `ch5_rennick_told`. Checked in play: the taunt (it waits off the arrival pier, which is no district), Otto's and Kael's intros running into the fight, Rennick's scene after the semi-final. EditMode **188/188**. Stand-in looks: Rennick is warrior_b (an axe) until his model, with his father's sword, is made. Gallery entries for the five new scenes wait until cc-fork is done with `CutsceneGallery.cs`.
- **Part 3 (same day): the festival.** The bracket is **16 fighters** (the user's choice; 8 gave only three rounds). `City/TournamentBracket` is pure and tested: 16 names with ratings, the hero's path fixed (Otto → Mordecai → Kael → Rennick) for any seed, the named fighters always through, the unnamed bouts decided by the save's seed (`ch5_bracket_seed`), and odds from the ratings. `City/TournamentBetting` / `UI/BettingWindow` is the booth at the arena gate, run by Silas Penn. It's open on Day 2 for the other bouts of the round the hero fights next, one slip at a time (10/25/50/100 g), paid when the hero wins that round, less a tenth. Saved numbers: `ch5_bet_round/pick/other/stake`. The **games** (`City/FestivalGames`) cost 5 + 2 tax each and pay gold only, less a tenth. `UI/ArcheryGameWindow` (Wynn Fletcher): three targets slide across the range, 20 s, with 6/10/14 hits paying 8/20/40. `UI/StrengthGameWindow` (Hob the Anvil): press Pull! in the green zone (it narrows as you go) while Hob pushes back; win 30. **Food**: shop `shop_vm_festival` ("Mother Pell's Griddle") sells Honey Cake (+30 stamina), Spiced Sausage (+40 health over 10 s), Candied Apple (+40 stamina) and Harbour Fish Pie (+60 health over 15 s), all with hunger too. The bard **Finnegan Lark** got a dialogue: the Ruler's-glory song while the festival is on. **Dressing**: `City/FestivalDressing` (scene component) shows `Ruler's Day/Stage 1 - Announced` (street banners, Vaelor posters), `Stage 2 - The Eve` (bunting across Lantern Way and the north road, 4 more stalls) and `Stage 3 - The Festival` (the archery range and Hob's table on the open ground north-east of the square, two food stalls on the square, the bookmaker's stall and odds board at the arena gate, banners round the arena). Flags `ch5_festival_eve` (the day before Day 1) and `ch5_festival_on` (Day 1) are set by `RulersDay.Tick`. The editor (`Editor/VellmarkAct3Festival`) places every piece on the nearest clear, walkable spot (`ClearNear` / `OpenGround`) with a carving NavMeshObstacle; meshes are in `Vellmark-Festival-Meshes.asset`. People: the 4 booth keepers (on `ch5_festival_on`), 6 visitors and 4 festival guards (on `ch5_festival_eve`). **`FestivalOpeningCutscene`** ("Ruler's Day", Day 1 from 7:00, out in the streets; flag `ch5_festival_opening_seen`, and the speech waits for it): Lantern Way's bunting, the stalls, the festival ground, the herald ringing his bell (new `SfxKind.Bell`, CC0 bell_01/03 plus synth fallback) and the arena. **Fixed on the way:** the square's `vm_square_1..6` spots sat inside the fountain's basin (people stood in the water) and now sit south of its rim, in the scene and in `VellmarkBuilder`. The bunting was first turned along the street. A test caught the unnamed bouts depending on which fighter was named first. **New Blender props** (`Blender/tools/festival_props.py` → `Blender/Festival_Props.blend`, `Art/Props/Vellmark/Festival/FP_*.fbx`): archery target, wrestling table, bunting, wanted poster, odds board. **Approved by the user (same day)**; previews `Blender/previews/festival_props_*.png`. Checked in play: the dressing switches by stage, 14 festival people, archery 15 hits → +36, Hob → +27, a bet → paid, the opening cutscene end to end, no console errors. EditMode **192/192**. Saves unchanged; editor on Title.
- **Act 3 people in Blender (approved by the user the same day, in the game).** `Blender/tools/act3_people.py` re-dresses KayKit bodies on the shared V rig the way Kael was done: a recoloured copy of the base palette (`Blender/vellmark/tex/<npc>.png`) and accessories on bones in the accessory materials Unity already knows, plus a new `ice_crystal`. It saves `Blender/{Governor,Herald,Otto,Mordecai,Rennick}.blend`; previews are `Blender/previews/<npc>_34.png`.
  - **governor** (noble_f): ivory gown, gold circlet, silver collar, midnight cloak; the noble's chain is dropped, the medal kept.
  - **herald** (official): a split red/blue tabard, a navy hat with a red plume, a hand bell, a scroll.
  - **otto** (warrior_m): steel-blue plate, white trim, a kite shield with a lapis crest in place of the round one, a white plume.
  - **mordecai** (mage_m): frost-blue robes and hat, a white beard, a wooden staff with an ice crystal; the mage's staff and book are dropped.
  - **rennick** (warrior_m without the helmet): his own face and brown hair, darker steel, Hale-red cloth and cape, his father's longsword; the sword and round shield are dropped.
  - After approval: `export("<npc>")` → `Art/Chapter5/V_<npc>.fbx` + `Textures/vm_<npc>.png`; add the names (and `ice_crystal`) to `VellmarkVisualsBuilder`, run `BuildSome(...)`, then re-run Act 3 so `Look()` picks up the new prefabs for the NPCs and duel bodies; the cutscenes' actor looks too.
- **Act 3 people, in the game:** `Art/Chapter5/V_{governor,herald,otto,mordecai,rennick}.fbx` + `Textures/vm_*.png` → `Prefabs/Resources/Visuals/V5_*` (added to `VellmarkVisualsBuilder.Names`; attacks: Otto 1H slice, Mordecai spellcast, Rennick 1H chop; new accessory material `ice_crystal`). Act 3 re-run: the NPCs (herald now `Look("herald", "official")`) and the duel bodies `DuelOtto` / `DuelMordecai` / `DuelRennick` use them; the cutscenes' actors use `V5_governor`, `V5_herald`, `V5_rennick`. **Held weapons:** KayKit weapons lie along the hand bone in the rest pose (Y, top end +Y), so the staff and the longsword are built that way, not upright (they first came out sideways or upside down in the idle). The export step renames a leftover `V_<npc>_mat` first (a re-export had produced `V_mordecai_mat.001`, which Unity wouldn't match). Checked in play: all five animate in their idle with the right materials. Saves unchanged; editor on Title.


## 2026-10-28 — Chapter V, Act 4 (The Fall): parts A, B and D in code; roof route still to come
- **Ezra's attack** (`Cinematics/RulersDayFinale.cs` `EzraAttackCutscene`, "The Fall"): played from the final at Rennick's half health (`RulersDay.FightFinal` → `FinalFlag`). The gate bursts, Ezra walks in, Rennick is thrown into the wall (he lives), the Governor dies (the camera turns away), "Thank you for freeing me, friend.", a violet circle, and he's gone. The stands turn on the hero. Its end → `RulersDay.EzraAttacked()` (`ch5_ezra_attack_seen`) → the chase.
- **The chase** (`City/CityChase.cs`): run only (`SkillCaster.LockedReason`, `HeroInventory.ItemsLocked`), saving off. It follows the route spots `vm_chase_1..N` + `vm_chase_end` with a glowing marker. Guards (`enemy_c5_chase_guard`, `Data/Enemies/ChaseGuard.asset`, in `vm.jobEnemies`) spawn at 0.88× the hero's speed; they're invulnerable and deal no damage. If one reaches you, a fade puts you back at the last spot; hitting one brings more guards. A load with the Ezra flag but no capture starts the chase again.
- **The capture** (`CaptureCutscene`, "Taken"): the dead end, the guards behind, Captain Brannick Hask in front, the irons, "take everything". The next morning: the hero's wanted posters (`FestivalDressing.wanted`, group "Wanted - Act 4", 9 posters) and the herald. Then the cart out of the north gate and the "Chapter V — The Fall" title. Its end → `RulersDay.Captured()`:
  - `WorldStash.Confiscate`: gear, worn bags, bag items, quick stacks and gold go to `SaveData.confiscated` / `confiscatedGold`, for Chapter VI to decide.
  - It sets `ch5_caught` and calls `GameSession.SaveAtChapterEnd()`; that save bypasses `SaveBlockedReason`, which turns every later save away.
  - Then `StoryScreen.ShowEnding5` (statistics, including the gold taken), "Continue" → a "To be continued" card → title. Loading that save shows the card again (`RulersDay.Tick`).
- **Editor**: `Ashvale/Chapter 5/Add Act 4 (The Fall) to the open Vellmark` (`Editor/VellmarkAct4.cs`): the guard, the street route (arena west gate → north road → square → market lane, about 175 m), and the posters. Run it after Act 3, which rebuilds the dressing. `VellmarkAct3Festival.Prop` is now internal.
- **Tested in play** (`Chapter5Test_Vellmark`): the route, guard spawns, the capture cutscene, the confiscation and the card all work with no errors. The test save was refused, as it should be, and the real saves are unchanged. EditMode tests: 192/192.
- **Still to do**:
  - The roof route. Vellmark's houses all have pitched roofs and there is no natural dead end, so it needs Blender pieces for approval: flat-roofed house(s) to replace 2–3 houses in the block at x −45…−38, z 54…88; a ladder; a plank bridge; a walled yard with a barred gate as the dead end. It also needs its own small NavMesh and links with a climb/jump traversal.
  - Hask's own look (`V5_hask`; uses `V5_guard` until then).
  - A prison cart (`Visuals/PrisonCart`; the plain `Wagon` until then).
  - Cutscene Gallery entries for the Ruler's Day and Act 4 scenes, once cc-fork is done with `CutsceneGallery.cs`.
- **Act 4 roof route and models: built, waiting for approval** (same day):
  - **Pieces** (`Blender/Chase_Pieces.blend`, `Blender/tools/chase_pieces.py`): `CH_Ladder` (leans 1 m, 5.7 m; stretched to the coping in Unity), `CH_Plank` (6.6 m, three boards on cleats), `CH_YardWall`, `CH_YardGate` (round arch, barred, padlocked). In the Prop_* palette; `Prop_Rope.mat` is made on first use. Previews `chase_pieces_{front,gate,back}.png`. Not exported yet.
  - **Flat-roofed houses**: `CityKit.FlatHouse` (tarred deck, stone parapet with coping, roof hatch, chimney; `FlatRoofTop(floors)` = floors×2.6 + 0.21). Previews `flat_roofs_{se,lane}.png` (a render only, not saved).
  - **Route** (`VellmarkAct4.BuildRoofs`, runs once the pieces are exported):
    - Houses A (−44, 58.9), E, F, G and H (−40.9, 84.7) become flat-roofed, all 2 storeys.
    - A ladder up from the market lane, jumps A→E→F, the plank F→G, a step G→H, a ladder down into the alley behind H.
    - The alley's west end is shut by `CH_YardGate`: the dead end. Hask comes in from the east end (`Spot vm_chase_hask`).
    - Decks and `NavMeshLink`s ("Ladder", "Jump", "Plank") are in `City/ChaseRoofs.cs` ("Chase Roofs", outside the Vellmark root). It's baked at runtime when the chase begins; the links are off otherwise.
    - `SnapSpotsToNavMesh` skips `vm_chase_*` spots.
  - **Hask** (`Blender/Hask.blend`, `act3_people.py` `make("hask")`, base `guard`): no helmet or spear; a moustache, the captain's navy cloak, a red sash, a gold badge, an officer's sword. Previews `hask_{34,face,back}.png`. Not exported yet.
  - **Prison cart**: `PrisonWagon.fbx` re-exported with its four wheels as `hub` objects. A new `Horse_Walk.fbx` (`Blender/Horse_Walk.blend`) has the legs cut off as `leg` objects; `Horse.fbx` is untouched. Together they make `Prefabs/Resources/Visuals/PrisonCart.prefab`, so `WagonGait` turns the wheels and walks the horse.
  - **Still to do after approval**: export; run Act 4; the link crossing in `CityChase` (climb, jump arc, walking the plank, with sounds); the capture cutscene staged in the alley (Hask from the east end, the guards down the ladder); a play test.
- **Act 4 roof route: approved by the user and in the game** (same day):
  - **Exported**: `Art/Props/Vellmark/Chase/CH_{Ladder,Plank,YardWall,YardGate}.fbx` (Prop_* remapped; new `Prop_Rope.mat`) and `Art/Chapter5/V_hask.fbx` + `Textures/vm_hask.png` → `Resources/Visuals/V5_hask` (`"hask"` added to `VellmarkVisualsBuilder.Names`). `CH_YardWall` isn't placed: the alley stays open at its east end, so it can still be walked to.
  - **In Vellmark** (Act 4 re-run): 14 chase spots (5 streets, the lane ladder, 5 roofs, the alley, the end by the gate) plus `vm_chase_hask`; 5 flat-roofed houses; 6 links (2 ladders, 3 jumps of 3.3–3.6 m between landing points, the plank); the gate at the alley's west end (x −48.2, 4 m wide, carving).
  - **Crossing** (`CityChase.Cross`): the hero and the guards with `autoTraverseOffMeshLink` off.
    - Ladders: walk to the foot, climb along the lean (a wood creak every 0.32 m), over the coping.
    - Jumps: an arc 1 m over the higher roof, a swing whoosh, a thud and a step on landing.
    - The plank: a creak as it takes the weight, wooden steps.
    - `ChaseRoofs.Open/Close` at the start and end of the chase.
  - **Capture restaged in the alley**: the hero rattles the locked gate (Lever ×2) and says "Locked."; three guards come in at the open end and take places behind the captain on either side; one comes down the ladder rung by rung; Hask walks up the middle. The Grey Wagon parked at the north gate is hidden while the prison cart goes out (shown again after). The morning shots are at 7.3 h.
  - **Tested in play** (`Chapter5Test_Vellmark`, nothing saved): climbing up, A→H with two jumps and the plank, climbing down into the alley; a guard's catch reset the hero; the capture shots (gate, the men, Hask's close-up); the prison cart's horse walking and wheels turning (8 pivots). No errors.
- **Act 4 chase length** (same day): a full run measured 207 m (about 1 min 10 s), short of the agreed 2–3 minutes. The street part now loops: west through the guild quarter's lanes, down the harbour lane to Lantern Way, east along it, up to the market lane and west to the ladder. That's 305 m of streets plus the roofs, about 1¾ minutes clean; the guards' catches put a real run at 2–3 minutes. 18 chase spots. Guards are capped at 8 at once (`CityChase.MaxGuards`; the count grows by one per 3 spots reached, plus one per guard struck, up to 4 more).
- **Cutscene Gallery, CHAPTER V** (same day; `CutsceneGallery.cs`, after cc-fork; the user confirmed cc-fork won't touch the file again):
  - A sixth chapter, "Vellmark · Ruler's Day". The chapter list's spacing is now 74 px, so six chapters fit above the rule.
  - Eight entries, each with its `SeenAs` key: "Ruler's Day", "The Governor's Speech", "Kael", "Rennick", "The final: Rennick Hale" (`FinalIntro`: the herald's intro on the sand, from `Duels.RennickFinal()`), "The Fall", "Taken", and "Chapter V ending screen" (`EndingScreen5` → `StoryScreen.ShowChapterFiveEnding`, the gallery's version: back to the gallery, nothing taken, nothing saved).
  - Played from the real gallery (Title → gallery), each started then skipped: no errors; no chase after "The Fall"; nothing confiscated and `ch5_caught` not set after "Taken" and the card; the card's "Back to the gallery" works. `seen_cutscenes.json` and the saves are unchanged.
  - `GalleryTests` also reads the bout titles from `Duels.cs` (an opponent intro launches under its spec's title). Tests 192/192.

## 2026-10-28 — cc-fork's remaining review work, taken over here (the user asked): mouths and four props (built, awaiting approval)
- cc-fork was told by message to make no more edits. Its finished work stands (see "Cutscene review: sounds and quick fixes").
- **Talking mouth** (`Blender/tools/mouth.py`, built on V_hask's face in `Blender/Hask.blend`; one piece fits every KayKit head):
  - `Mouth_Closed`: full lips with a dark line between them.
  - `Mouth_Open`: lips round a dark mouth, upper and lower teeth, a tongue. Its origin is the mouth's middle, so the game can open it per syllable by scaling it.
  - Materials `mouth_dark`, `teeth`, `lips`, `tongue`. Previews `mouth_{closed,open,open_34}.png`.
  - Plan: `Mouth.fbx` in `Art/Resources/Characters`, attached to the `head` bone when a visual is made (StoryScene/OpeningCutscene/VoyageCutscenes actors, `NpcSpawner`, the hero). It opens in time with the babble syllables from `Cutscene.Say` and `DialogueWindow`.
- **Props** (`Blender/tools/cutscene_props.py` → `Blender/Cutscene_Props.blend`, sizes as the game uses them):
  - `CP_BoardingPlank`: four black boards on cleats, iron spikes at the far end, barnacles underneath; 2 × 8 m, stretched to the gap.
  - `CP_Boat`: clinker hull, keel, stem, transom, three thwarts, thole pins; 1.25 × 3.2 m.
  - `CP_Oar`: pivot at the origin; handle +0.35, loom to −1.5, flat blade to −2.2, as `RowingPose` expects.
  - `CP_Bundle`: canvas roped round an iron-bound box, a cask's end showing.
  - `CP_Debris_A/B/C`: mud bricks, a broken viga, a lump of adobe.
  - Previews `cutscene_props_{all,boat,plank,small}.png`.
- **Approved by the user and in the game** (same day):
  - **Exported**: `Art/Resources/CutsceneProps/CP_{BoardingPlank,Boat,Oar,Bundle,Debris_A,Debris_B,Debris_C}.fbx` and `Art/Resources/Characters/Mouth.fbx`. Their URP materials come from `Editor/CutscenePropSetup` (menu "Ashvale/Set Up Cutscene Prop and Mouth Materials").
  - **Props** (`Cinematics/CutsceneProps.cs`; each caller keeps its old shape if a model is missing):
    - The boarding plank in `VoyageAttack` (play) and `VoyageCutscenes` (3,9). Stretched to the gap; spikes at the Kittiwake's end.
    - The bundle in `Chapter4Cutscenes` (4,1).
    - `ShipsBoat.MakeBoat`: the hull plus an oar model on each "Oar" pivot at the thole pins, which `RowingPose` still sweeps.
    - `SiegeChaos.Chunks`: a random debris model with a box collider.
  - **Talking mouth** (`Player/TalkingMouth.cs`):
    - `Attach` puts it on any KayKit head, in the head bone's own frame: (0, −1.2414, 0) turned 270°, the same frame the V5 accessories use. The prefabs don't come in at Blender's rest pose, so a root-relative offset sat too low.
    - Attached in `StoryScene.Actor`, `OpeningCutscene`, `VoyageCutscenes`, the gallery's elder, and `NpcSpawner`, so every NPC and every cutscene actor, hero included, has one.
    - `Syllable` opens it with each babble syllable: wider for a/o than for i; closed after about 0.1 s. Called from `Cutscene.Say` (new `FindSpeaker`: actor or NPC by name, or the hero actor) and from `DialogueWindow.TickVoice` (the NPC).
  - **Checked**:
    - Close-ups of Vellmark NPCs, mouth closed and open.
    - Kael's taunt: his mouth moved with his line.
    - The four props rendered from the game code: sizes, facing, the oars on their pivots, the bundle on the back.
    - Not checked in play: the dialogue window's mouth (the same call, on the NPC), and the props inside their own scenes.
    - Saves and `seen_cutscenes.json` unchanged.

## 2026-10-28 — Chapter V full play test (Ruler's Day → the chapter's end), 2 fixes
- **How**: the user's save is in Chapter IV (on the galleon), so a copy went into empty slot 4 and was loaded from the title. `BeginChapter5` (as the Chapter IV card does) → rank B/A flags → the real flow: `RulersDay.Tick` announces, `Enter()` takes the fee (2208 → 1458 g), the clock is moved to each event, `NextFight` runs the bouts. Each bout: the herald's intro, "Enter the arena", then the opponent yields; the combat itself isn't tested. In the final Rennick was set to 48 % health.
- **All checked, in order**:
  - Day 1: the opening at 7:30, the speech at noon, Kael's taunt.
  - Day 2: rounds at 9, 13 and 19 bells, each with its intro.
  - Rennick's scene after the semi-final; the final on Day 3 at 15 bells.
  - At half health: "The Fall", then the chase: saving blocked, the roofs opened, items and skills locked; path from the sand to the first spot, 23 m.
  - The 18 route spots, then "Taken".
  - Confiscation: in the save, 24 items (including the champion's staff) and 2076 g; gold, bag, worn gear and bags empty.
  - The chapter-end save went into slot 4 (with `.bak`). Slot 1 was untouched (same hash).
  - Loading slot 4 from the title: straight to the CHAPTER V card, hero hidden, no chase, saving refused. Continue → "To be continued" → Quit to title, which shows "Chapter V · Vellmark".
- **Fixed**:
  - (1) In the speech a street lamp stood in front of the Governor's close-ups: new `RulersDayScene.ClearLamps` (the "Street Lamps" children within 4 m step aside for the scene, back on `RestoreStage`). Checked: clear shot, and her mouth talking.
  - (2) `CutsceneGallery.Play` before the game rig exists ran with no session and destroyed the gallery as if quitting to title. Play now does nothing until the rig is up.
- **Unity crashed once during the test**: lost D3D12 device (`D3D12Fence::Wait` → `CheckDeviceStatus`), a GPU/driver crash, not game code. The user restarted it.
- **Cleanup**: the test slot 4 files were deleted (made by the test); the remembered slot is back to 1; `seen_cutscenes.json` restored from the backup taken first; slot 1 save and `.bak` unchanged.

## 2026-10-28 — Chapters 0–IV play test through the gallery (3 fixes)
- **How**: every Chapter 0–IV gallery entry (0–43) played from the real gallery (Title → gallery), each skipped after 3 s. The ones with the new props or the cart were watched for 16 s with two frames saved. A temporary driver (`Dev/TmpGalleryRunner`, deleted afterwards) logged every error per entry.
- **Result**: all 44 entries play and come back to the gallery. Frames: Sunwell falls shows the new adobe debris in the rubble; By Moonlight / The City of Adventurers show the new boat with the oars in the rower's hands.
- **Fixed**:
  1. **`HE_Hollow_Entrance.fbx` wasn't Read/Write**: the Town's runtime NavMesh build logged an error in every Chapter I scene ("will work in playmode in the editor but not in player"), so a built game would leave the entrance out of the NavMesh. Its import now has `isReadable` on.
  2. **The Chapter I card in the gallery** had only "Continue to Chapter II" / "Quit to title" (Esc to get back). It now has "Back to the gallery", like the Chapter II–V cards.
  3. **`CutsceneGallery.Play`** is also ignored while the gallery is still travelling back to its scene. Started then, the scene's trip waited for a scene change that never came and the gallery stayed "Loading…". A player can't hit this (the menu is hidden while it travels), but the guard is cheap.
- Not covered: actual play in each chapter (combat, quests); this pass was the cutscenes and their scenes.
- Saves, `.bak` and `seen_cutscenes.json` unchanged; slot 1; editor on Title.

## 2026-10-28 — Release build check (1 fix)
- `Ashvale/Build/Windows Release` → `Builds/Windows/Ashvale.exe`: 14 scenes, 882 MB, 1.5 min (0.9 min the second time), no build errors.
- **Played in the build** (computer use, fullscreen):
  - The title shows the save's chapter (Chapter IV · The Galleon, the galleon backdrop).
  - Extras → gallery: release builds list only the scenes this player has seen. Chapter V shows "? ? ?" (0 of 8), Chapter IV "5 of 9". Six chapters fit on the page.
  - "The City of Adventurers": Vellmark loads and the scene plays.
  - `Player.log`: no errors or exceptions (only "[Steam] Not running through Steam").
- **Found in the build, fixed**: after "The City of Adventurers" the gallery menu took no clicks. The harbour scene ends Chapter IV by opening its card (with "Back to the gallery"), but `CutsceneGallery.Run` brought its menu up straight away, over a card that was still open and took every click (and kept `GameplayBlocked` on). `Run` now waits after each entry while `StoryScreen.IsOpen`. Checked in the editor with real click events: harbour scene → the card shows → "Back to the gallery" → the menu responds (Chapter II opens).
- **Rechecked in the build after the user minimised Unity**:
  - Waiting for the card exposed a second problem: the gallery's black curtain stayed down (a run with no scene playing) and hid the card behind "Loading…". The curtain now lifts while `StoryScreen.IsOpen`.
  - Rebuilt again and played in the `.exe`: "The City of Adventurers" → the Chapter IV card shows → "Back to the gallery" → "Back to chapters" and "Quit to title" respond.
  - Continue on slot 1 loads the galleon (day 52, night, HUD, skills), and right-click moves the hero.
  - `Player.log` has no errors.
- The build was closed by killing its process (no save on quit). Saves, `.bak` and `seen_cutscenes.json` unchanged.

## 2026-10-28 — Ashvale's south gate leaves (approved by the user, in Town)
- **Model** `Blender/tools/town_gate.py` → `Blender/Town_Gate.blend` → `Art/Props/Ashvale/Walls/AVW_Gate.fbx`:
  - Two oak leaves of vertical planks, 6 × 3.6 m.
  - Outside: three iron bands with studs and strap-hinge curls, ring pulls, an iron edge cap where the leaves meet.
  - Inside: Z-braces rising from the hinge side to the meeting edge, and a drop bar in its brackets.
  - Materials: new `AVG_Oak` / `AVG_OakDark`, and the walls' `AVW_Iron`.
- **Placed**: `TownWallDresser.Gate()`, run by the same menu ("Ashvale/Dress Town Walls (Blender kit)"). The builder's `South Gate/Gate` box keeps its BoxCollider (and the "Gate Use" doorway beside it) and stops drawing; the model is in its "Kit" child, facing south like the arch. Town re-dressed (17 parts) and saved as text.
- Checked in renders, outside and inside.
- Not changed: above the leaves the arch is open to the sky (the old box was the same height). A timber infill or a portcullis there would be a separate model. **Done later the same day: see "south gate arch infill".**

## 2026-10-28 — Ashvale's south gate arch infill (approved by the user, in Town)
- **Model** `AVW_GateInfill` (`build_infill()` in `Blender/tools/town_gate.py`, same .blend, `export(("AVW_GateInfill",))`) → `Art/Props/Ashvale/Walls/AVW_GateInfill.fbx`.
  - A dark oak lintel over the leaves (8 cm down over their top, so no light shows between them).
  - Vertical planks edge to edge up to the arch. Each plank's top follows the arch's curve and runs 8 cm into the stone.
  - Outside: an iron strap up the middle, two slanted straps, studs along the lintel.
  - Made to the arch's opening as measured in Town: 7 m wide, springing at 3 m, crown at 4.6 m (`ARCH_RX/SPRING/CROWN`). `arch_outline()` is a preview-only stand-in of the arch and is not exported.
- **Placed**: `TownWallDresser.Gate()` puts it into the same "Kit" as the leaves, from the same foot, at scale 1 (not stretched with the box). Town re-dressed (17 parts) and saved.
- Checked in Unity renders outside and inside; EditMode tests 192/192.
- The leaves (`AVW_Gate`) re-exported with their planks edge to edge (the user asked): one seam had let a thin line of light through from inside. The look is unchanged; checked in Unity from two angles inside.

## 2026-10-28 — Chapter play check: every game scene, save/load round trip (2 fixes of my own)
- **How**: a temporary driver (`Dev/TmpPlayCheck`, deleted afterwards) in each of the 12 game scenes, started from the editor (a level-1 test hero, nothing saved). It walks the hero, fights the nearest enemy within 80 m (the hero invulnerable for the check), buys the cheapest item a shop sells back and sells it, waits an hour, dies, and logs every error per step.
- **Results**:
  - Walk, shop (buy 15 g / sell back 2 g), wait (+1 h) and death-and-back (about 3 s) work in Homestead, Town, Dungeon, Desert, Canyon, Temple, Coast, Voyage, ShipHold, Vellmark and Catacombs.
  - Fights: a Skeleton Warrior (Dungeon) and a Cursed Skeleton (Temple) killed. The Canyon Crawler and the Wailing Shade were too strong for a level-1 hero in 45 s, but the fights worked.
  - In the Catacombs the nearest rats and a ghoul are behind "Secret Wall 0" (by design).
  - Waiting is refused near enemies, as designed.
  - GhostShip: the galleon's opening scene hid the hero during the check, and death there loads the last save (none in an editor session). Both come from the test setup.
- **Fixed (slips from today's prop swap)**:
  - `Chapter4Cutscenes` destroyed the bundle's Transform instead of its GameObject ("Can't destroy Transform component"), so the bundle stayed on the survivor. Now `Destroy(bundle.gameObject)`.
  - `PlankCrossing`'s glow took the "Board" scale as its size; with the model (scale 1, 1, length/8) that made a block about 1 m tall. It now uses the board mesh's size times its scale, as a thin sheet.
- **Save/load**: a copy of slot 1 in slot 4, loaded from the title (the galleon, day 52), then: move the hero, add 123 g, `SaveGame`, add 9999 g, `LoadGame`. The position and the gold come back exactly as saved. Slot 4 deleted afterwards; slot 1 remembered; saves, `.bak` and `seen_cutscenes.json` unchanged.

## 2026-10-28 — Steam achievements: 10 more (approved by the user), 26 in all
- Added to `Platform/Achievements.All`, all earned from flags the game already sets (old saves get them on load via `Achievements.Sync`):
  ACH_SALTREACH "Salt in the Blood" (ch3_arrived) · ACH_COOK "Shore Supper" (ch3_cooked — set only in Saltreach) · ACH_MOONBOUND* "Lure Snuffed" (ch3_boss_down) · ACH_CHAPTER_3* "Lost at Sea" (ch3_chapter_done) · ACH_TRIAL* "Not Bad for a Newcomer" (ch5_trial_won) · ACH_RANK_B* (ch5_rank_b) · ACH_UNBEATEN* "The Unbeaten, Beaten" (ch5_kael_beaten) · ACH_RANK_A* (ch5_rank_a) · ACH_FINALIST* (ch5_final_reached) · ACH_CHAPTER_5* "Taken" (ch5_caught). (* hidden on Steam until earned)
- **On the Steamworks site** (the user): create all 26 with these API names, names and descriptions (the list is in `Achievements.cs`), mark the hidden ones, and give each an achieved and an unachieved icon (square JPG). Icons are not made yet.
- EditMode tests pass (`AchievementTests` checks ids and that every flag is set by a script).

## 2026-10-28 — Steam achievement icons (approved by the user)
- `Blender/tools/achievement_icons.py` → `Blender/Achievement_Icons.blend`: one medallion per achievement (the `ICONS` table follows `Achievements.All`). Rim metal by weight (bronze: on the way; silver: a boss or a harder goal; gold: a chapter's end, rank A, level 40), enamel by chapter (0 green, I teal, II sand, III sea blue, IV violet, V red, levels grey). The symbols are the game's own models where one fits (house, Queen, sandworm, Tomb Warden, fish barrel, fire pit, lighthouse, wreck, boat, Captain Lich (arms lowered from the T-pose), great ghost, rowboat, job board, archery target, prison wagon); built in the script: the light burst, the sun over dunes, the guild register + quill, the Moonbound's lure and jaws, practice swords, the snapped dagger, the rank shields, the level swords + numbers, sea bands.
- Renders (512 px PNG) and the review sheet: `Blender/previews/achievements/`. `export_steam()` writes **`Steam/AchievementIcons/<ID>.jpg`** (earned) and **`<ID>_locked.jpg`** (greyed, half as bright), 256×256, for the Steamworks site (each achievement's "Achieved" / "Unachieved" icon).
- To change one: edit its `ICONS` row, `render(i)`, `sheet()`, `export_steam()`.

## 2026-10-28 — Refactor leftovers checked
- Already done earlier (2026-10-27): the builders' `Box`/`Mat` copies are one-line wrappers over `BuilderUtil` (each keeps only its own rule); the synth prewarm runs on a worker; `CombatQuery` hands out a ring of result lists (re-entrant).
- Now: `BuilderUtil.SetEmission` (used by `TownInteriorsPass` and `VellmarkBuilder`). `Batch19Pass` stored each item's original weight in its .meta with `SaveAndReimport`, which reloads the asset from disk and could drop the price just set in memory; it now writes the .meta only (`WriteImportSettingsIfDirty`). Tests 192/192.

## 2026-10-28 — Unused assets and dead scene objects removed (the user chose all four groups)
- **How it was found**: the dependency closure of every build scene + everything in a `Resources` folder + project settings; whatever under `_Game` is outside it (scripts, editor, tests, docs aside) and that no script names was a candidate. Sounds are loaded by folder (`Audio/<Sfx|Music|Ambience>/<Kind>/`): every folder matches a kind, so no sound file was unused. Resources were all in use (the debris pieces load as `CP_Debris_` + letter).
- **Deleted (483 files, about 10 MB, plus 12 emptied folders)**: about 330 Kenney kit pieces never placed (the ones whose names a script mentions were kept); 128 old materials (graybox, early interiors, furniture colours — a builder re-run makes its own again); `AVK_Beam/Foundation/Stairs`, `CH_YardWall`, `SR_FirePit`, `SR_Lighthouse` (the lighthouse is the `LH_*` pieces), the old remeshed south gate `Remesh/AV_Gate.fbx` + its material (`PrimitiveRemesh` no longer has a South Gate job; the gate is `AVW_Gate` from `TownWallDresser`), and the Chapter V `.fbm` extracted textures + `mats_c123.json`.
- **Kept on purpose**: `SR_ChairFallen`, `SR_Pew`, `SR_SchoolDesk` — not in the scene now, but `CoastBuilder.Furniture` still places them on a re-run.
- **Scenes**: 888 dead shapes (no mesh, no collider, no children, no other job) — Town 296, Coast 592 — removed; the ones listed in `HouseLevels` (roof/ground/cellar) and `BuildingInterior.roof` were taken off those lists first. Marker objects (empty points the code uses) stay.
- **Checked**: no broken reference in the 15 build scenes or 17,107 prefab / data / material objects; console clean; EditMode 192/192; played Coast (walked into a house: the roof hides) and Town (the inn's roof hides); saves and `seen_cutscenes.json` unchanged; editor on Title.
- Not changed: the build never included unused files anyway (Unity ships only what scenes and Resources reach), so the game's size is the same; the project is tidier.

## 2026-10-28 — Chapter VI planning started (no code)
- The user gave the Chapter VI base and answered most questions: `Docs/Ashvale/ashvale-chapter6-design.md` (choices marked "(default)" are still to confirm). The Rogue is **Nyx Calloway** (world story updated).
- Nyx's model (**approved 2026-10-28**; export with `export("nyx")` when Chapter VI is built): `Blender/tools/ch6_people.py` (on `act3_people.py`'s tools, base `rogue_f`) → `Blender/Nyx.blend`, previews `Blender/previews/nyx_{34,front,side,back}.png`. Not exported. Our own design; the user's reference picture (an anime character) only gave the mood.
- Same day: the design doc now has every answer (platform 30 s once a day, poison −5 %/sleep, death on the same floor, 5 zones, lamps on some floors, rats/centipedes/blind fish/bats, Old Corvin Ash, Ember (toggle) / Purge / Stillness / Rat Sense + Nyx's Shadowstep, floor 0 = kitchen + guard post + chain machine, the drain as the way out, four cutscenes). **Build plan for review**: `Docs/Ashvale/ashvale-chapter6-build-plan.md` (steps A–H; three questions at its end). No code yet.
- Same day: **prisoners** (the user: 200 × 2 at the start, looking like people fighting to survive). `Blender/tools/ch6_prisoners.py` (on `ch6_people.py`): first 12 of about 20 types — worn out, beaten, mad, killers — KayKit bases without their gear, clothes recoloured to rags (worn/mad also sallow skin and dark hair), pieces by kind (bandages, sling, black eye, crutch, shackles with broken chains, chains round the body, wild hair, beards, scars, war paint, sack mask, shiv, bone club, blanket, rag hood). Review sheet `Blender/previews/prisoners_sheet.png`; palettes in `Blender/vellmark/tex/pr_*.png`. Awaiting approval; not exported.
- Same day: **the Pit is 80 floors × 4 prisoners (320)** instead of 200 × 2 (the user). The hero's move order is now **6 → 24 → 13 → 60 → 78 → 1 → 40**; zones Ledge 1–12, Drip 13–32, Rot 33–56, Hungry 57–80, then the Bottom; food often gone by about floor 40. Both Chapter VI docs updated.
- Same day: the first 12 prisoners **approved**; 8 more made (each kind's 4th and 5th: an old priest, a fallen noble in a rag hood and shackles, a bandaged lamplighter, a bandaged soldier woman, a mad bard with a rag doll, a mad hermit, a scarred ex-guard with a bone club, a hooded killer in chains). All 20 on `Blender/previews/prisoners_sheet.png`, awaiting approval; not exported.
- Same day: the platform's load **changes every day but the amount stays nearly the same** (the user): drawn anew from floor 0's pool up to a near-fixed food total (±10 %). Both Chapter VI docs updated.
- Same day: **decor details** list added to the build plan's art section (per zone, the Bottom, floor 0, lighting and air), at the user's request.
- Same day: **all 20 prisoner types approved** by the user (`Blender/tools/ch6_prisoners.py`, `Blender/Nyx.blend`); exported to Unity when Chapter VI is built.
- Same day: the build plan's three questions answered (one scene; stand-ins in B–F, Blender in G; Chapter VI right after Chapter V's card and from Continue). The plan is ready; building waits for the user's go.

## 2026-10-28 — Chapter VI step A: the Pit simulation (built, tested; nothing in a scene yet)
- `Scripts/Pit/`:
  - `PitData` is the saved state: floors count from the top; prisoners with look, temper, health, satiety, poison and both hands; the platform's dishes in 6 sectors; the day; the hero's floor and moves.
  - `PitTuning` holds the numbers: 80 floors × 4; gas every 3 days; hero order 6-24-13-60-78-1-40; stops of 30 s; 205 portions a day ±10 %; one portion = half a stomach; −0.5 a day; starving −0.12 health a day; poison −5 % per sleep.
  - `PitWorld` holds the rules:
    - `NewPit`: temper by zone; looks match temper (the 20 prisoner types); Old Corvin Ash is one of floor 1's four.
    - `LoadPlatform`: a new mix every day, the amount nearly fixed, some food spoiled; water, now and then an antidote or a scroll.
    - `Stops`: only where someone is alive, and always at the Bottom.
    - `EatAt`: off-screen floors eat; the cruel go first and greediest; the badly poisoned take an antidote.
    - `EndDay`: hunger, starving, poison shed, the odd murder by a cruel prisoner, the desperate riding further down.
    - `Gas`: everyone alive to a random floor, the hero by the order, the Bottom never touched, Corvin stays.
    - `EffectiveMaxHealth`: max HP × (1 − poison), never below 1.
- **Tuned by simulation** (5 seeds × 40 days): the food runs out around **floor 38–39** (most days 31–44); the Pit stays at 270–320 alive.
- **New (my proposal, in the design doc)**: at each gassing the dead are carried out and new prisoners take their places. Without it the Pit fell to about 130 and then food reached the bottom.
- **Save**: `SaveData.pit` is a new optional section, kept in `GameSession.PitState`. Saved only once started; old saves load without it.
- **Tests**: `PitTests` (11) — the start, the stops, the daily load (200 days), the food line, the hero's order, the Bottom, the arrivals, poison, determinism, the save round trip, old saves. EditMode **203/203**.
- Same day: the new-arrivals rule **approved** by the user.
- Same day, step A extended (the user's new rules):
  - **The dead can be eaten**: `PrisonerData.corpseMeat`, 6 portions; it poisons. The starving prisoners eat them at night.
  - **Healing potions** on the platform.
  - **Prisoners grab items into a free hand** (by temper) and use antidotes or potions when needed, so little reaches the deep floors.
  - **A per-prisoner `reaction` to the hero**: talks, ignores, wary, attacks; weighted by temper but varied.
  - **`sadist`**: cruel for fun, hurts a floor-mate at night.
  - Re-checked: the food usually runs out at floors 41–44; the Pit stays above about 270.
  - Docs: the everyday life of prisoners, and the floor number scratched big into the wall of every floor.
  - Tests: `PitTests` now 14; EditMode **206/206**.

## 2026-10-28 — Chapter VI step B: the Pit scene, the platform, riding (built, play-checked; stand-in shapes)
- **Scene** `Scenes/Chapter6 Pit/Pit.unity` (menu "Ashvale/Build Chapter VI Pit (scene)", `Editor/PitBuilder`):
  - a dim light, linear fog, and the "Pit" root with `PitManager` + a runtime `NavMeshSurface` (children's colliders, Ground + Wall)
  - stand-in materials in `Materials/Pit`
  - in the build list; `GameSession.PitScene = "Pit"`
  - Play in it starts a throwaway game on floor 1
- **`PitRoom`** (built at runtime, one per floor, 5.5 m apart; floor 1's ground at y = 0):
  - the slab round the 4.4 × 6 m hole, with a dark rim
  - 4 walls
  - **the floor number scratched big into the back wall**: segment strokes, each end jittered, some scratched twice, the whole number tilted; seeded per floor
  - a lamp on 90 / 60 / 35 / 12 % of floors by zone
  - capsule stand-ins for the living (step D replaces them)
- **`PitPlatform`**: slab + 4 chains up out of sight. Right-click it from the hole's edge while it's at your floor, or just leaving, and the hero jumps on.
- **`PitManager`**:
  - Builds only the floors around the hero or the platform (one above, two below). Floors above are drawn as shadows only, so the camera sees in.
  - Rebuilds the NavMesh on landing.
  - Each morning at 8:00 the run begins. The floors above are worked out at once; the platform comes into view and waits 30 s at the hero's floor. Out of sight, the rest is worked out at once.
  - **Riding**: stops only where someone is alive, and at the Bottom. At a stop, a right-click on that floor steps off (hops there, back under the rig).
  - Midnight = the Pit's night (`PitWorld.EndDay`); on gassing nights the hero wakes on the next floor of the order.
  - No saving while riding (`SaveBlockedReason`). `HeroLight` treats the Pit as dark.
- **Play-checked** in the editor (stops shortened to 3 s for the test):
  - floors 2 and 3 emptied; at 8:00 the platform came down to floor 1
  - jumped on, rode 1 → 4 → 5 … → 10, passing 2 and 3
  - stepped off at floor 10 (on the NavMesh, input back, parent the rig)
  - "10" scratched on the wall
  - the night of day 3: woke on floor 6, Pit refilled to 320
- **My fixes during the check**:
  - `HeroLight` assumed a dungeon manager whenever "in a dungeon" (the Pit has none)
  - the ceiling slab hid the room from the camera
  - a jump could race the leaving platform
  - stepping off would have detached the hero from the persistent rig
- Saves and `seen_cutscenes.json` unchanged; editor on Title.
- **Still for later steps**: the floor-0 slab is only a slab (step F); the Bottom just stops the platform (the climb is step F); the prisoners are capsules (step D); the hero's hands, the sectors and eating are step C; real art is step G.

## 2026-10-28 — Chapter VI step C: two hands, the sectors, eating, thirst, poison (built, play-checked; stand-ins)
- **Decided by the user**:
  - thirst counts, with water only from the platform
  - eating is a race with the floor-mates
  - death loads the last save (the user will explain story-line saves and checkpoints later)
  - the Chapter V confiscated belongings are gone for good
- **The hands** (no inventory in the Pit):
  - `PitData.heroMain/heroOff` (saved), with the rules in `PitItems`: names; what a thing does; take one portion, a whole jug or one of anything else; weapons to the main hand, the rest to the off hand first; put down; use one.
  - `PitHero`: whether he can use it now (not at full, not a scroll he can't read yet); its effects (`HeroSurvival.Eat`, `HeroDesertNeeds.Drink`, poison, antidote, healing potion); eating that takes 2 s and stops on a hit.
  - The main hand's weapon is worn as the real weapon (`HeroInventory.TakeOffNow` new; `WearNow`).
  - `PitHandsHud`: both hands bottom left, with Use (keys 1/2) and Put down; above them a "Jump onto the platform" / "Step off here" button.
  - The inventory window doesn't open in the Pit ("No pack, no pockets…").
- **The platform's 6 sectors**: `PitPlatform` (rebuilt, no longer clickable itself) holds 6 `PitSector` colliders with today's dishes drawn on them (stand-ins).
  - Right-click a sector from the rim while it waits, or from on board, to open `PitSectorPanel`: each dish with Eat / Drink / Read and Take.
- **The race**: `PitWorld.PrisonerTakesOne` — while it waits, the floor's living take a portion every 3.5 s until fed, with a line now and then.
- **Floor items**: `PitData.floorItems` (saved). Things put down lie where they fell (`PitFloorItem`, right-click to pick up); prisoners will use these in step D.
- **Poison**: `Survival/HeroPoison` (only in the Pit).
  - Max HP is re-applied after every stat push: max × (1 − poison), never below 1.
  - −5 % each night; saved in `SurvivalData.poison` (0 in old saves).
  - HUD gauge "Poison" in the sanity slot, with a new icon `HudIcons/hud_poison.png` (generated by the builder).
- **Thirst**: `HeroDesertNeeds.ThirstOnly` while the Pit is loaded.
- **Weapons**: `Data/Items/Pit/pit_shiv` (5 dmg, 0.6 s, reach 1.2), `pit_bone_club` (7, 1.1 s), `pit_chain` (6, 0.9 s, reach 1.9). Made by the builder and in the game database.
- **Tests**: `PitTests` now 17 (hands, the race, the weapons are real); EditMode **209/209**.
- **Play-checked** in the Pit:
  - ate from a sector through the window
  - took a jug and bread into the hands; ate from the hand (food 30 → 79 %); drank (water 20 → 53 %, 3 drinks left)
  - picked a shiv up from the floor, worn as the weapon (5 dmg); put it down: weapon off, lying on the floor
  - poison: max HP 120 → 60 → 1 → 96, and +10 max HP under 20 % poison gives exactly 104
  - floor-mates fed themselves from the platform while it waited
  - saves unchanged; editor on Title
- **Not yet**:
  - reading scrolls (step E)
  - eating the dead (needs real prisoners and bodies, step D)
  - prisoners picking up floor items (step D)
  - UI art (step G)

## 2026-10-28 — Chapter VI step D: the prisoners played out, the dead, rats (built, play-checked; stand-in looks)
- **`PitPrisoner`**: the living on the hero's floor become real characters. Underneath is an enemy (`EnemyFactory` with `pit_prisoner` / `pit_killer`); killers and the armed use the stronger one.
  - **`EnemyAI.Passive`** (new): it doesn't go for the hero on sight, only when hurt. Those whose `reaction` is Attacks aren't passive.
  - **Their days**: they wander, stand, face a wall and scratch the tally.
  - **The platform**: when it stops they walk to the rim and take a portion every 3.5 s until fed; those still hungry eat the rest as it leaves.
  - **Scavenging**: the starving eat from a body; the neutral and the cruel pick up what's lying about.
  - **Cruel for fun**: they go after a floor-mate every 25–45 s. The harm is drained straight from health, so the enemy underneath stays calm.
  - **Meeting the hero**: by `reaction` — a line (friendly; Corvin has his own), keeping away (wary), a threat (attackers), muttering (the mad).
  - Their health and hunger live in `PrisonerData` (saved).
- **Death**: `alive` false, 6 portions of meat, what they held falls to the floor. The enemy's loot window is removed; the body becomes a **`PitBody`**.
  - Right-click it to eat for 2 s: it fills, it poisons.
  - Floors in view show their dead as stand-in bodies too.
- **Rats**: the existing Giant Rat, by zone (Ledge 0–1, Drip 0–1, Rot 1–3, Hungry 0–2). A killed rat is a body with one portion (poison 0.15).
- **Looks** (`PitLooks`): until step G exports the 20 approved prisoner models (`Visuals/V5_pr_*`), each wears its KayKit base (the Vellmark person it was made from), greyed. Corvin wears the old smith.
- **Builder fix (mine)**: opening the new scene in Single mode unloads assets nothing refers to yet, so the enemy definitions made just before came through empty. They're now made after the scene opens.
- Other floors in view keep capsule stand-ins. The hero's floor is played out (spawned on landing, gone when he boards).
- **Tests**: `PitTests` 18 (every look has a model; the prisoner enemies have no pack alert and no loot); EditMode 209 + 1 new, all passing.
- **Play-checked**:
  - floor 1: 4 prisoners (Corvin passive), and an attacker went for the hero
  - a killed prisoner became a body: its antidote fell to the floor, +10 XP; eating from it took food 20 → 69 % and poison 0 → 12 %
  - hungry prisoners walked to the rim and ate their fill
  - floor 45 (the Rot): 4 prisoners and 2 rats; a killed rat became a body with 1 portion
  - saves unchanged; editor on Title
- **Not yet**:
  - centipedes, blind fish and bats (Blender models for approval, step G)
  - prisoners riding the platform and jumping aboard as the hero rides past (with the climb, step F)
  - speech as on-screen messages, not bubbles (step G)

## 2026-10-28 — Chapter VI step E: the five spells, learning them, the rags (built, play-checked)
- **New spell kinds** (appended to `SkillKind`: Ember, Purge, Stillness, RatSense, Shadowstep) and fields (`manaPerSecond`, `poisonCure`, `hungerCost`, `duration`). The effects are in `Skills/PitSpells`.
  - `SkillCaster` now asks `SkillEffects.CantCast` **before** spending mana: Purge with no poison, Stillness with nobody in range, Shadowstep outside the dark or with nobody in reach — refused, with a reason, no mana spent.
  - **Ember** `skill_pit_ember` (`HeroEmber`): cast once to light, again to put out. While lit: a flickering point light, 6 fire damage a second to enemies within 2.2 m, 1.5 mana a second (about −0.75 net with this hero's regeneration). It gutters out when the mana is gone.
  - **Purge**: −10 % poison, −15 % food; 30 mana, 20 s.
  - **Stillness**: roots the enemy nearest the cursor for 4 s (range 10). Hitting a passive prisoner makes it hostile, as any blow does.
  - **Rat Sense**: for 20 s, glowing marks over everything edible in sight — the platform's dishes, the floor's things, the bodies. Green is clean, red poisoned; the dead are always red.
  - **Shadowstep** (`skill_pit_shadowstep`, Nyx teaches it in step F): only in the dark (no Ember lit, no lamp reaching you); out behind the enemy nearest the cursor, 30 × spell power, 50 % crit at ×2; range 9, 8 s.
- **Learning**:
  - Scrolls from the platform are **read** from a hand (`pit_scroll_X` → `skill_pit_X`), learned and put on the first free slot.
  - **Writing scratched on a wall** (`PitWallWriting`, about 1 floor in 5, the spell by zone): 3 s of reading, a 60 % chance to make it out, else "try again".
  - **The Pit wipes the hero's spells** when it begins (`SkillCaster.ForgetAll`, only on the first creation of the Pit state).
- **The prisoner's rags** (the user): `item_prisoner_rags` (Chest, armour 1), put on when the Pit begins. New `ItemDefinition.cannotRemove`: `Unequip` refuses, and equipping into that slot refuses (`Equipment.StuckFor`). Only the story (`WearNow`/`TakeOffNow`) changes it.
- **Old Corvin Ash** is now `EnemyAI.Peaceful` (new: never fights, even when hit) and invulnerable — Stillness had made him hostile.
- **Tests**: `PitTests` 20 (the spells exist and every scroll teaches one; the rags don't come off).
- **Play-checked**:
  - arrival wiped the spells; the rags were worn and couldn't be removed
  - read the Ember scroll from a hand → learned, on Q; Ember lit and drained mana, then went out
  - Purge refused with no poison (no mana spent); with 50 % poison it took it to 40 % and food 95 → 79 %
  - Stillness hit, and refused out of range
  - floor 57 (dark, with writing): read the wall → learned; Shadowstep came out 1.2 m behind a prisoner and killed it (strong test hero: **Shadowstep's damage to be balanced**)
  - Rat Sense: 9 green, 3 red marks
  - saves unchanged; editor on Title

## 2026-10-28 — Chapter VI step F: Corvin, the Bottom, Nyx, the climb, floor 0, the escape (built, play-checked; stand-in looks, no cutscenes)
- **Story** in `Pit/PitStory` (ids are permanent):
  - flags: `ch6_met_corvin`, `ch6_bottom_reached`, `ch6_nyx_met`, `ch6_nyx_up`, `ch6_shadowstep_taught`, `ch6_floor0`, `ch6_escaped`, `chapter6_done`
  - numbers: `ch6_nyx_poison` (starts at 100) and `ch6_nyx_food` (starts at 0)
  - quests (flag objectives, handed in on the spot): `q_ch6_bottom`, `q_ch6_nyx`, `q_ch6_escape`
- **NPCs** (stand-in looks until step G):
  - `npc_corvin` (Old Corvin Ash, floor 1, `dlg_pit_corvin`): tells you about the Bottom and starts `q_ch6_bottom`.
  - `npc_nyx` (`dlg_pit_nyx`) lies in the nest at the Bottom.
- **Feeding Nyx** happens in talk, from your hands (`nyx_feed_main` / `nyx_feed_off`, plus `nyx_status`):
  - a portion of food = +50 food, and spoiled food adds its poison
  - an antidote = −40 poison
  - water and healing potions help but don't get her up; she refuses the dead
  - each night she gets hungrier (−50) and sheds 5 poison
- **Nyx stands** at poison 0 and food 100:
  - she becomes `NyxCompanion` (follows you, rides the platform, blinks behind enemies, 45 damage, never drops below 1 HP, heals in the dark)
  - talk then teaches **Shadowstep** (`nyx_teach`)
- **The climb**: at the Bottom the platform rises fast without stopping (9 m/s), waits 6 s at floor 1 (the only place to get off), then goes on to floor 0.
- **Floor 0** (the kitchen room with a ceiling): the staff spawn (`pit_guard` ×3, `pit_cook` ×2; stats ×3 if you come alone).
  - Nyx attacks everyone on floor 0.
  - The **drain** (`PitDrain`) under the kitchen → `Escape`: the flags are set, the quest is handed in, the game saves at the chapter end, and the Chapter VI ending card shows ("THE PIT OF TEN THOUSAND STEPS" → "To be continued: Chapter VII").
- **Tests**: `PitTests` 21 (the story's quests, NPCs and talk are wired, every custom action in Nyx's talk is registered, Shadowstep exists). EditMode **213/213**.
- **Play-checked in one run**:
  - Corvin's talk started the quest
  - at the Bottom the quest was handed in and Nyx was there
  - 3 antidotes took her poison 100 → 0; 2 portions took her food 0 → 50 → 100; she stood, the companion took over, and `q_ch6_escape` became active
  - she taught Shadowstep
  - boarded at the Bottom (Nyx rode too); it rose, stopped at floor 1, then went on to floor 0
  - stepped off: the staff spawned and Nyx killed all five (hero 128 → 68 HP)
  - the drain → escaped, the chapter done, the ending card
  - saves unchanged (md5); editor on Title
- **Open** (for G/H or the user):
  - cutscenes (arrival, first platform, Nyx at the Bottom and standing up, floor 0 and the escape: the user's notes)
  - Nyx's and the prisoners' real models
  - prisoners jumping aboard the rising platform (not built)
  - Shadowstep balance
  - the rags after the escape
  - story-line saves and checkpoints (the user will explain)
  - the Pit's title backdrop and music

## 2026-10-28 — Chapter VI creatures: cave centipede, blind fish, bat (approved by the user, exported; not wired in yet)
- Built in this session (cc-fork) on the user's word, agreed with the Chapter VI session: `Blender/tools/pit_creatures.py` (reuses `ch2_creatures.py`'s helpers) → `Blender/PitCreatures.blend`; previews `Blender/previews/pit_{centipede_34,centipede_side,blindfish_34,blindfish_side,bat_34,bat_top}.png`.
  - **Centipede** (~1.2 m): 12 red-brown plates with dark seams, 24 amber legs grouped two to an animated leg (`Leg_L0–5` / `Leg_R0–5`), curved antennae, venom claws, trailing last legs as `Tail`.
  - **BlindFish** (~0.4 m, swims at z 0.1): slim, pale, skin over the eyes, pink gills, fins faced both ways; `Tail` = the caudal fin.
  - **Bat** (~1.1 m span, body at z 1.4 like the vulture): fur body, big ears, nose leaf, fangs, glowing red eyes; wings are `Leg_L0` / `Leg_R0` (arm, three fingers, membrane both ways); a small tail membrane.
- Exported to `Art/Resources/Creatures/{Centipede,BlindFish,Bat}.fbx`. `Editor/PitCreatureSetup` (menu "Ashvale/Chapter 6/Set Up Pit Creature Materials") makes `Art/Creatures/<Name> Materials` and remaps them; the bat's eyes emit.
- Checked in Unity: `CreatureVisual.Build(kind, …, modelName)` finds Body, legs (centipede 12, bat 2 wings) and Tail for all three; the colours match the renders when the enemy's tint is its own hide colour (centipede 0.55/0.30/0.18, fish 0.90/0.86/0.84, bat 0.42/0.37/0.35). Credits updated.
- **For the Chapter VI session**: enemy definitions, `creatureModel` names and zone spawns (PitManager/PitBuilder). A `CreatureKind` is still needed for each: the bat flies and flaps like the Vulture; the fish's tail should sway like the Snake's.

## 2026-10-28 — Chapter VI music: the Pit, the Bottom, the escape (the user listened and kept all three; not hooked to the scene yet)
- Written and rendered by this session (cc-fork), agreed with the Chapter VI session, following the design doc's default three tracks: `Tools/render_dark_music.py` gains `pit()`, `pit_bottom()` and `pit_escape()` (fixed seeds), plus a loudness target per piece (`Piece.lufs`, default −19).
  - **Pit** (64 s, C minor): contrabass drone, very low slow strings (Cm Ab Fm G Cm Eb/Bb Ab Gm), a bassoon walking down every 16 s, drips (high harp and celesta with echoes), and an iron toll far up the shaft at 12 s and 44 s.
  - **PitBottom** (64 s, −25 LUFS, near silence): a hum of voices over a bass drone, and a single note in the dark now and then.
  - **PitEscape** (29.1 s = 16 bars at 132 bpm, −16.5 LUFS): string and pizzicato eighths, timpani, taiko, low toms with a fill every 4 bars, brass on the changes, a rising horn line with strings an octave up from bar 9.
- `MusicKind` appended: `Pit`, `PitBottom`, `PitEscape`. Recordings in `Resources/Audio/Music/{Pit,PitBottom,PitEscape}/`, streamed, seamless loops. Synth fallbacks in `SynthClips.Music`: the cave score for the Pit and the Bottom, a C-minor pad for the escape. EditMode 213/213 (the every-music-has-a-recording test covers them). Listening page `Tools/listen_pit_music.html` (git-ignored).
- **For the Chapter VI session**: `AudioDirector` still plays `CaveDeep` in the Pit scene and on its title. Wanted: `Pit` on floors 1–80, `PitBottom` below 80, `PitEscape` from the rising platform to the end of the escape, and `Pit` for the title. The design asks for "darker and quieter the deeper you go", which a volume step per zone would give.

## 2026-10-28 — Chapter VI sounds: the Pit (assets and calls ready; the hooks are the Chapter VI session's)
- On the user's word (the real-world-sounds rule), agreed with the Chapter VI session. Three CC0 downloads with the user's OK: JaggedStone's loopable dungeon ambience (wind and drips; 94 s, seamless, made 6 dB quieter), AntumDeluge's large wings flap (cut into its three flaps), and qubodup's squeaky rat (attack, pain, death).
- New `SfxKind`s, appended after Bell: `ChainRattle` (synth: small clinks running over a grind), `WingFlap`, `Squeak` (gain 0.35), `Chitter` (rubberduck bug_01–04), `Cough` (rubberduck cough_01–03, gain 0.6), `Scratch` (synth). Each has a synth fallback. New `AmbienceKind.Pit` (the recording; the synth falls back to the cave bed).
- `Audio/PitSounds` has one call per event: the platform starting, moving (chains and winch, rationed), stopping and jolting at the Bottom; hopping on and off; scratching the wall; prisoners coughing; the gas; the drain; catching a fish; the rat, centipede and bat at idle, attack, hurt and death; bats' wingbeats.
- The exact hook points (PitManager StartRun/Descend/Reached/Leave/Hop, PitWallWriting, PitWorld.Gas, PitDrain, PitPrisoner, the creatures, the Pit ambience in AudioDirector) were sent to the Chapter VI session to add. Not play-checked yet. When this was written the project didn't compile because of that session's unfinished `PitDressing`, so the tests weren't run.

## 2026-10-28 — Chapter VI step G, part 1: the people and the Pit kit (approved, exported, in the game)
- **People**, all from the approved Blender sources, built by the same pipeline as Chapter V's people (`Blender/tools/ch6_*.py` → `Art/Chapter5/V_<name>.fbx` + `Textures/vm_<name>.png` → `Resources/Visuals/V5_<name>` via `VellmarkVisualsBuilder`):
  - Nyx and the 20 prisoner types (approved earlier); menu "Ashvale/Build Chapter VI people (Nyx, prisoners)".
  - New and approved today: `pit_guard` (charcoal uniform, red armband, studded club, keys), `pit_cook` (cap, bloodied apron, cleaver) and `corvin` (Old Corvin Ash: grey, long beard, blanket, stick), in `Blender/tools/ch6_staff.py`.
  - Wired up: `npc_nyx` → V5_nyx, `npc_corvin` → V5_corvin, enemies `pit_guard`/`pit_cook` → their prefabs (`PitBuilder` sets the same). `PitLooks` now finds every prisoner's own model.
  - The prisoners seen through the hole are their real models, not capsules; the dead lie in their own look, held in the death pose.
  - The exports run in **background Blender** (`blender -b`), so the live Blender window stays free for another session. The FBX export leaves `.fbm` texture-copy folders, which are deleted (earlier exports have none).
- **The Pit kit**: `Blender/tools/pit_kit.py` → `Blender/PitKit.blend` → `Art/Resources/PitKit/PK_*.fbx`, 65 pieces, approved by the user. Materials come from `Editor/PitKitSetup` (menu "Ashvale/Chapter 6/Set Up Pit Kit Materials", generated from the script's colour table).
  - **Structure**: floor with the worn rim, solid floor, a rough-block wall, the platform with its six sector stones, 6 m of chain (tiled up the shaft), sconce, dying lamp, candles.
  - **Decor everywhere**: beds, blanket heap, bucket, bowl, broken jug, bones, skull, bone pile, shackles, wall ring, crate, chest, boxes, puddle, moss, mushrooms.
  - **Zones**:
    - Ledge: game board, pebble altar, rag doll.
    - Drip: lime and a rag line.
    - Rot: food heap, rat hole, rat nest, barricade.
    - Hungry: stakes, blood, drag marks, a body under a sheet.
    - Bottom: black pool, chain end, rest stones, glowing fungus, belongings, Nyx's nest.
  - **Floor 0**: oven, kitchen table, guard table, chain machine, drain grate, sacks, barrels, hanging meat, pots shelf, keys board.
  - **Dishes and weapons**: stew, bread, meat, fruit, jug, the green and red vials, scroll, shiv, bone club, chain.
  - Previews are in `Blender/previews/pitkit_*.png`.
  - **Axes**: Blender's -Y comes out as Unity +Z, and Unity X is Blender's mirrored.
- **Code**:
  - `Pit/PitKit` loads and places pieces, and maps each hand-held item to its model. Cheese, fish and porridge reuse bread, meat and stew; their own models could be added later.
  - `Pit/PitDressing` dresses each floor by zone from the seed: beds, buckets, bowls, chains, moss, bones and each zone's own pieces. The Bottom and the kitchen are placed by hand.
  - `PitRoom`, `PitPlatform` and `PitFloorItem` use the kit, and keep their invisible boxes for walking and the NavMesh. Crates, chests, boxes and barricades block.
  - Without the kit, they fall back to the old shapes.
  - The scratched number and the wall writing are deeper, to show over the rough blocks.
  - **Drip lime**: the camera looks down through the ceilings, so the lime can't hang from them. It stands on the floor instead, in a puddle.
  - `PitBody.Attach` no longer uses `??` on a component (Unity's fake null).
- **Tests**: `PitTests` 22 (every kit piece the code names exists, and every look has its model). EditMode **214/214**.
- **Play-checked** with a temporary camera: floor 1, 23, 64, the Bottom and floor 0, all in the game's light. Saves unchanged (md5); editor on Title.
- **Still in step G**:
  - the creatures (centipede, blind fish, bats), being modelled in the cc-fork session; to be wired in here after approval
  - sound and music
  - the Pit title backdrop and title music
  - the gallery
  - Chapter VI achievements
  - the cutscenes (the user's notes)

## 2026-10-28 — Chapter VI step G, part 2: the creatures, the sounds and the music wired in (play-checked)
- **The creatures** (models from the cc-fork session, approved by the user; `Art/Resources/Creatures/{Centipede,BlindFish,Bat}.fbx`):
  - **`CreatureKind`**: Centipede, BlindFish and Bat are appended at the end, so saved enemy assets keep their values.
  - **Animation**:
    - the centipede walks with its legs and rolls onto its back when it dies
    - the fish's tail sways, and it flops on its side
    - the bat flaps fast like the vulture, bobs, and drops with its wings spread
  - **Enemies**: `pit_centipede` (30 HP, 7 damage) and `pit_bat` (14 HP, 4 damage, fast), made by `PitBuilder.Creature`. `PitManager` gains `centipedeDef` and `batDef`, wired in the Pit scene and by the builder.
  - **Where they live** (`PitManager.SpawnFloor`, from the day and the floor):
    - rats as before
    - centipedes: Drip 0–1, Rot 0–2, Hungry 0–1
    - bats: Hungry 0–2, Bottom 1–3
  - **Their bodies are food** (`CreatureBody`):
    - rat: meat 1, poison 0.15
    - centipede: meat 0.5, poison 0.4
    - bat: meat 0.6, poison 0.2
  - **Blind fish** (`Pit/PitFish`): one fish circles in each black pool at the Bottom (`PitRoom.Pools`, from `PitDressing.Bottom`). A right-click is a 50 % catch:
    - **caught**: `pit_blind_fish` goes into a free hand (new permanent id; food with poison 0.05, the meat model), and that pool is empty for the rest of the day
    - **missed**: the fish darts away and comes back round
    - the day's count is kept in memory only, not in the save
- **Sounds** (the cc-fork session's `Audio/PitSounds`): calls are placed at each moment.
  - the platform starting, moving, stopping, and its jolt at the Bottom
  - the hop on and off
  - the gas on a gassing night
  - reading wall writing, and prisoners scratching their tally
  - prisoners' coughs while they stand about
  - the drain
  - catching a fish
  - creature idle, attack, hurt and death sounds, and bat wings (`Pit/PitCreatureVoice`)
- **Music** (the cc-fork session's tracks):
  - In the Pit, `AudioDirector` plays `Pit` on floors 1–80, `PitBottom` at the Bottom, and `PitEscape` from the rising slab until the escape (new `PitManager.Escaping`).
  - The ambience is `AmbienceKind.Pit`, and the title with a Chapter VI save plays `Pit` too.
  - Not done: a volume step per zone ("darker and quieter the deeper you go").
- **Tests**: the kit test also checks the creature enemies and models, and that the fish is food. EditMode **214/214**.
- **Play-checked**:
  - floors 40 and 46 had rats and centipedes; the Bottom had 3 bats, 3 fish and the rats
  - a fish was caught on the first try (in hand, "Blind fish", Eat, poison 0.05)
  - the bats fly at head height and flap
  - saves unchanged (md5); editor on Title
- **Still in step G**: the Pit title backdrop, the gallery, the Chapter VI achievements, and the cutscenes (waiting for the user's notes).

## 2026-10-28 — Chapter VI step G, part 3: the title backdrop, the gallery page, 8 achievements (approved)
- **Title backdrop** (approved): `World/TitlePitBackdrop` builds the shaft for a Chapter VI save. It does not load the Pit scene, because that scene starts a game of its own.
  - Floors 1–9 of a fixed Pit (seed 6) come from `PitRoom.Build` with the kit: their dressing, scratched numbers, prisoners standing about, and lamps.
  - The platform with the day's food hangs three floors down on its chains, and black fog takes the depths.
  - `TitleScene` circles the camera high above floor 1 (radius 3, height 40), looking down the hole.
  - Without the kit, it falls back to the old plain dark title. `SavedChapter` and the title music already follow Chapter VI.
- **Gallery**: a "CHAPTER VI" page ("The Pit · eighty floors down"). Its one entry is the Chapter VI ending card, played in the Pit with "Back to the gallery".
  - The page unlocks when the card has been shown in a real game (`SeenCutscenes` key `CutsceneGallery.ChapterSixEndKey`).
  - Seven chapters now fit on the chapters page (64 px rows). The cutscenes come with the user's notes.
  - `GalleryTests` accepts this one key that no cutscene starts with.
  - Not play-checked inside the gallery.
- **Achievements** (8, all hidden, approved; `Platform/Achievements.cs`, 34 in all):

  | Id | Name | Earned by |
  |---|---|---|
  | `ACH_THROWN_IN` | Thrown In | `chapter6_started` |
  | `ACH_ROCK_BOTTOM` | Rock Bottom | `ch6_bottom_reached` |
  | `ACH_BLIND_CATCH` | Blind Catch | `ch6_fish_caught` (new, set by `PitFish`) |
  | `ACH_WHATEVER_IT_TAKES` | Whatever It Takes | `ch6_ate_dead` (new, set by `PitBody` when the body is a prisoner's, not a rat's) |
  | `ACH_WALLS` | Written on the Walls | `ch6_all_pit_spells` (new, set by `PitHero.Learn` once all four scroll spells are known) |
  | `ACH_NYX_STANDS` | Fed and Standing | `ch6_nyx_up` |
  | `ACH_SHADOWSTEP` | Behind Them | `ch6_shadowstep_taught` |
  | `ACH_CHAPTER_6` | Through the Drain | `chapter6_done` |
- **Icons** (approved): `Blender/tools/achievement_icons.py` has 8 more medallions with enamel 6, the Pit's wet slate.
  - Bronze: shackles, the blind fish, a bone pile.
  - Silver: the chain's end, a scroll, Nyx, a dagger.
  - Gold: the drain grate.
  - `import_model` now finds a character's palette texture in `Art/Chapter5/Textures` (vm_<name>.png) when the FBX points at the deleted .fbm folder.
  - `Steam/AchievementIcons` has the earned and locked JPGs for all 34. The old 26 were re-exported from the same PNGs.
  - **The user must add the 8 new achievements on the Steamworks site** (API names as above).
- **Tests**: EditMode **214/214**. Saves unchanged (md5); editor on Title (`TitleScene.DebugChapter` set back to 0).
- **Step G still open**: the cutscenes (arrival, first platform, Nyx at the Bottom and standing up, floor 0 and the escape), waiting for the user's notes. Then step H (full play test and release build).

## 2026-10-28 — Chapter VI step G, part 4: the cutscenes (the user's notes), riders, checkpoints, the staff door
- **Ten scenes** in `Cinematics/PitCutscenes.cs` (all on `PitScene : StoryScene`), all in the gallery's Chapter VI page for the user to review:

  | Scene | When it plays | What happens |
  |---|---|---|
  | **The Pit** | a new Pit | Black; he comes to on the cold stone and gets up; walls, the scratched number, the hole, the others watching; "Chapter VI · The Pit"; checkpoint |
  | **Over the Edge** | the first time he steps up to the hole | Over his shoulder, then the camera drops down the middle of the shaft (accelerating, the floors built as it passes) to the Bottom; two faint eyes; looks up at the square of light; "Gods... It doesn't end." |
  | **The First Platform** | the first time the slab stops at his floor | It comes down the shaft on its chains (the scene lowers it); the food laid out; the others looking at it |
  | **A Rider** | the first time a rider is on the slab at his floor | A prisoner riding on down |
  | **The Drip / The Rot / The Hungry / The Bottom** | the first time he is on such a floor | Orbit over the floor, the stage's name and floors, a line from him, then a **checkpoint save** (`GameSession.SaveCheckpoint`: the slot written where he stands; dying loads it; never in the gallery, test scenes or a game started from a scene) |
  | **In the Dark** | the first time he comes within 5.5 m of Nyx | Black, two violet eyes; light from his Ember, or the dying lamp by her nest catching (it burns from then on: `ch6_lamp_lit`); "...Another one. Come to finish me, or to watch?" |
  | **Nyx Stands** | when she is fed and clean (`PitManager.NyxStood`; `NyxUp` at the end makes her the companion) | She gets up on her own, stretches, eyes alight |
  | **Out** | stepping off at floor 0 with Nyx | The guards go for him; Nyx blinks from one to the next and kills all five; she kicks the staff door open (the leaf swings 92°); out, fade; then `Escape()` and the chapter card |

- **Triggers**: `Pit/PitScenes` decides, from permanent flags `ch6_seen_*`, `ch6_stage_*`, `ch6_nyx_found`, `ch6_lamp_lit`.
  - It does nothing in the gallery.
  - The arrival waits until the hero is drawn and the loading card is gone. Started in the load frame, the cutscene hid nothing and left him invisible.
- **While a scene plays**:
  - the Pit holds still: the slab, its timer and the race; `PitManager.Update` returns
  - enemies stop, and the hero can't be hurt
  - Nyx's scenes hide the creatures
  - a soft fill light follows the camera, except where the dark is the point
- **The Bottom is truly black**:
  - no glowing fungus
  - a dim sun and ambient (`PitScenes.Darkness`)
  - Nyx sits in the far corner (`NyxNest` 5.7, 5.7), her back to the walls, with glowing eyes (`PitScenes.Eyes`)
- **No carried light in the Pit** (`HeroLight`): his hands are the Pit's two hands. A test or gallery hero's torch had lit everything.
- **Riders** (the user: prisoners ride the platform; runtime only, a save keeps a rider on the floor he left):
  - At a stop in view, someone hungry (food below 0.35) may hop on; on his own floor, a live prisoner jumps aboard.
  - He rides to a later stop, 2–12 floors down, and steps off there, alive on that floor.
  - Up to two at a time. Out of sight or at night they are simply where they were going.
- **The drain is replaced by the staff door** (the user):
  - `PK_StaffDoor` is a stone porch out of floor 0's back wall, with black beyond; `PK_StaffDoorLeaf` is the plank door on its hinge. Both are approved and exported (`Blender/tools/pit_kit.py`).
  - The porch has an invisible blocking box. `PitDrain.cs` is deleted.
  - The ending card, the escape quest's text (asset and builder) and the hanging meat's spot (clear of the porch) are updated.
  - The approved achievement name "Through the Drain" is unchanged for now; the user decides.
- **Gallery**: `OnPit(floor, …)` takes a throwaway game to the Pit, onto the floor, and plays the scene. `AddTestRider` and `NearNyx` set up the rider and Nyx scenes. The seven chapters' page now has 11 Chapter VI scenes plus the card.
- **Fixed while checking**:
  - the hero actor lying ("Die" set after `Rebind`)
  - wider over-the-shoulder shots
  - the rider turns to look back at him
  - Nyx's eyes sit on her face (from the head model's bounds)
  - the Bottom's stage scene stays dark
  - the escape's first shot is high over the kitchen
  - the Chapter VI card no longer marks the gallery key from a test game. Mine had: the entry was removed from `seen_cutscenes.json`, which is byte-identical to its backup again.
- **Play-checked** (Pit scene): arrival (hero visible after), dive, first platform, rider, the Drip, the Bottom, in the dark, Nyx stands, out (staff dead, door open, card).
  - **Not watched end to end inside the gallery**: the user reviews them there.
  - EditMode **214/214**. Saves unchanged (md5); editor on Title.

- **Same day, the user**: the Chapter VI achievement `ACH_CHAPTER_6` is now **"Out the Door"** (was "Through the Drain"; the id is unchanged). Its gold medallion shows the staff door (`PK_StaffDoorLeaf`), approved; `Steam/AchievementIcons/ACH_CHAPTER_6.jpg` / `_locked.jpg` are re-exported. On Steamworks, the user enters the new name.

## 2026-10-28 — Cutscenes playing black under their sound (the user, from the gallery)
- **Cause**: a cutscene's overlay opens with its full-screen veil black (`Cutscene.BuildOverlay`, since 2026-10-18), and each scene is meant to lift it itself (`SetVeil`/`Fade`). The scenes that never did stayed black for their whole length:
  - Chapter V: Kael's taunt, the final's opponent intro, The Fall, and Taken's alley half
  - Chapter VI: every Pit scene but the arrival
  - Checks that rendered the camera into a texture never showed it (the overlay isn't in that picture). The veil's own alpha does.
- **Fix** (`Cutscene`): a scene that hasn't touched the veil within 0.35 s sees it lift by itself over 0.4 s.
  - The first frames, with actors being placed, stay hidden.
  - Scenes that set their own black start (`SetVeil`) or fade (`Fade`) are untouched.
- **Checked in the gallery**: Taken (the alley shows, veil 0.13 → 0) and The Drip (veil 0, the title over the floor). Saves and `seen_cutscenes.json` unchanged; editor on Title.

## 2026-10-28 — The Pit: light falls with depth (the user: "deeper, the light drops drastically; the Bottom pitch black")
- **Light from above** (`PitScenes.Darkness` / `LightAt`) follows the floor in view (`PitManager.ViewFloor`: riding the slab, it changes as he passes).
  - The sun's glow down the shaft, the ambient and the sky's reflections (`RenderSettings.reflectionIntensity`, which had still lit the stone) all fall steeply floor by floor:
    - floor 1: 1
    - floor 20: ~0.5
    - floor 45: ~0.2
    - the Hungry: 0.12, a trace so shapes still read
    - the Bottom: 0, pitch black
  - Changes ease in; waking on another floor or loading sets them at once (`SnapLight`).
- **Wall lamps** (`PitRoom`):
  - the Ledge: 90 %, full strength
  - the Drip: 50 %, 0.65
  - the Rot: 25 %, 0.4
  - the Hungry: none
- **The Hungry**: on 40 % of floors, a single dying lamp on the ground in a corner, a small dim pool (`PitDressing`).
- **The Bottom**: only his Ember, or the nest's lamp once lit (`NyxFoundScene`).
- **Play-checked**:
  - floor 1 lit; 20 dim; 45 dark; 64 nearly black with the number and figures faint; 70 without a lamp now has the faint trace (it was fully black before); the Bottom black
  - saves unchanged (md5); editor on Title; EditMode **214/214**
- **Open, the user**: the rooms may be a little cramped; to be decided after playing.

## 2026-10-28 — Chapter V's arena scenes fixed, Chapter VI's door smashed (the user)
- **The arena, measured**: a ring of wall about 6 m high (its inner face 8 m from the middle, its top at 5.8 m) with one way in, the gap in the north side. No stands are built. "Spot vm_arena_gate" stands outside the west wall and is not the way in; it is left as it is for the other code that uses it.
  - Duels put the opponent on the north side, so the cutscenes now use the north gap (`RulersDayScene.ArenaGateDir`).
  - **The Governor's box** was at 13 m out, which put her and the attack behind the wall, on the street. It is now on the wall top across from the gate (`ArenaWallTop`). The cameras inside the ring see it.
- **Before the quarter-final, the semi-final and the final** (`OpponentIntroCutscene`, the user: "I don't know which opponent I will face... I see when he is coming... he could talk a bit"):
  - it opens on the hero alone on the sand, watching the gate ("Who is it this time...?")
  - the herald
  - (the final: the Governor on the wall)
  - over his shoulder, the opponent walks in out of the gap, and the name card comes up with the herald's call
  - he crosses to his mark and does his beat
  - his line, then the hero's reply (new, per opponent)
  - begin
- **The fight's prep card** keeps the secret until the opponent has walked out: "Your opponent · not yet named", and a general hint. On a retry it names him and gives the fight hints (`DuelController.ShowWho`).
- **Gallery**: new entries "The quarter-final: Old Mordecai Venn" and "The semi-final: Kael Draven" beside the final. All three are staged where the fight itself puts the fighters.
- **The Fall**:
  - Ezra comes in through the north gap.
  - Rennick is thrown against the foot of the wall (7.5 m, not 9.5, which was inside the wall).
  - The Governor and her guards are on the wall top, so Ezra's leap and the blow are seen.
- **Chapter VI, "Out"**: one kick smashes the staff door off its hinges. Breaking-wood sounds (Collapse, Plank, HitCrit), a shake and splinters; it flies back into the dark beyond and is gone.
- **Checked in the gallery**: The Fall (no wall in the way: Ezra on the sand, then on the wall top) and the quarter-final intro (Mordecai out of the gap, across the sand).
  - Not watched: the semi-final and the final intros, and the door smash.
  - Saves and `seen_cutscenes.json` unchanged; editor on Title.
- **Same day, with the new depth light**: the Pit's stage scenes re-checked in the gallery. The Bottom's was black but for Nyx's eyes, and the Hungry's barely readable. The stage scenes' fill light now rises with depth (`PitStageScene.FillLight`: the Rot 1.1, the Hungry 1.4, the Bottom a faint 0.45 round the camera, the room still black). Saves and `seen_cutscenes.json` unchanged; editor on Title.

## 2026-10-28 — The Pit: music by depth, Shadowstep balanced, three dish models (for approval)
- **Music quieter with depth**: `AudioDirector.SceneMusicGain` (eased) is set by `PitScenes.Darkness` from the same depth light: the Pit track from 1.0 on floor 1 down to 0.4 in the Hungry. The Bottom's and the escape's own tracks stay at full level; it is back to 1 when the Pit is left (`PitManager.OnDestroy`).
- **Shadowstep** (it had killed anything in one blow):
  - base 30 → **16** × spell power, crit chance 0.5 → **0.35**
  - **×1.5 into an enemy not yet fighting** (`PitSpells.UnawareBonus`): an assassin's opener
  - the skill asset, the builder and the description are updated
  - Checked with spell power 1: an unaware prisoner went 45 → 23, and the second strike finished him.
- **Dish models** (built in `Blender/tools/pit_kit.py`): `PK_Dish_Cheese` (a wedge with rind and holes), `PK_Dish_Fish` (a salt fish on a board), `PK_Dish_Porridge` (a bowl, a spoon stood in it). Preview: `Blender/previews/pitkit_dishes.png`. **Approved by the user and exported** (`Art/Resources/PitKit`, materials regenerated in `PitKitSetup`); `PitKit.ItemPiece` gives cheese, salt fish and porridge their own models. EditMode 215/215.
- **Tests**: `PitTests` + the light falls with depth to black at the Bottom. EditMode **215/215**. Saves unchanged (md5); editor on Title.

## 2026-10-28 — Chapter VI step H: the full run and the release build
- **Editor run** (a game started in Vellmark, so nothing was saved): Chapter V's card → "Continue to Chapter VI" → the Pit.
  - Arrival on floor 1 by Corvin (by design; the first gassing sends him to 6).
  - The Drip's stage scene, the Bottom's stage scene, In the Dark (the lamp catches, she sits in the corner).
  - Fed her: Nyx Stands, Shadowstep taught.
  - The slab up from the Bottom with the escape music, floor 1, floor 0.
  - Out (staff dead, the door) → "Chapter VI · Complete".
  - Every scene shows a picture.
- **Fixed in the run**:
  - **The Bottom's stage scene was nearly black**; this was likely the user's "black screen and sound". Its fill light is 2.6 now: the flagstones, the rest stones and the eyes show.
  - **Nyx's eyes sat on her brows and drifted off her face when she stood.** They are lower, smaller and closer together, and they show only in the dark: they go out when the lamp is lit, flash once as she rises, and are off for the companion.
  - **At the Bottom the bright sky showed past the black room.** The Pit's camera clears to black, and `PitScenes.RestoreCamera` gives the sky back when the Pit is left.
- **Still to look at (with the user's cutscene fixes)**: the escape's shot of Nyx is crowded by the slab's chains and the counterweight.
- **Release build**: `Ashvale/Build/Windows Release` → 15 scenes, 916 MB, 1.6 min, no build errors.
  - The `.exe` reached the title (the slot 1 save: Chapter IV) and `Player.log` had no errors.
  - It was not played further: the user's desktop was in use (Edge in front), and a Chapter VI run in the build needs a Chapter VI save, which isn't made on the player's own slot.
  - Closed by killing the process.
- Saves, `.bak`, `seen_cutscenes.json` and the remembered slot (1) unchanged; editor on Title; EditMode **215/215**.

## 2026-10-28 — Mossfang Hollow: vaults with keys from below, pressure-plate secrets (the old open items)
- **The user's choices**:
  - a key that crosses floors opens a treasure room higher up
  - puzzles: pressure plates only
  - the "magic item box" is the existing **Arcane Satchel** (8 slots, weightless, no weapons/armour), kept as it is
  - no Chapter 0 chores
  - cutscene framing waits for the user's list
- **`FloorFeatures.PlaceExtras`** (Hollow only: `DungeonConfig.hollowExtras`, on in `DungeonConfig.asset`).
  - **Placed only after a floor has passed validation, from its own seed stream** (`floor:N/extras`): the cave, enemies, traps, nodes and every existing door, key, secret and chest keep their ids and cells, so older saves' floors come out as before.
  - **Vaults** (floors 1–3, 60 % each by seed, `VaultPlanned`):
    - a one-cell passage four long, dug into solid rock off a chamber, and a 3×3 room behind it with two "Vault Chests" (ids 200/201)
    - each chest is filled twice from the floor's chest table, never a trap
    - the locked door (`vault:<floor>:0`, `progress = false`) sits at the passage mouth; the dug cells touch no other open cell
  - **The key lies one floor deeper**, in a dead-end chamber reachable with the progress door opened. Its item name is "Iron Key (the vault on floor N)".
    - The floor below generates the floor above only when that floor's vault is planned (`HasVault`), so a key never opens nothing.
    - The vault door says its key isn't on this floor: "someone carried it deeper".
  - **Pressure plates**: half of the secret rooms open with a worn stone plate 7–16 cells away instead of the lever beside them (`Lever.plate`). Stepping on it plays the grinding at the wall, which opens; this is saved like the lever.
- **Tests**: `FloorFeatureTests.HollowExtras_…` over 80 seeds × 4 floors checks that:
  - existing things are unmoved, and no cell is filled in
  - dug cells are behind the vault door
  - keys and plates are reachable
  - every vault has its key below, and every key its vault

  Result: 142 vaults and 35 plates on 320 floors. EditMode **216/216**.
- **Play-checked in the Hollow (seed 1127668265)**:
  - floor 1: the plate 14 cells from the wall opened it (saved)
  - floor 2: the vault door at its passage
  - floor 3: picked up "Iron Key (the vault on floor 2)"
  - back on floor 2: the door opened, the key was used up, the opened door is remembered, two Vault Chests with different loot
  - saves unchanged (md5); editor on Title; `_Recovery/` added to `.gitignore`
- The vault door and the plate are primitive shapes like the existing locked doors and levers (Chapter I's dungeon props are still the old shapes).

## 2026-10-28: Chapter VII (The Wildwood) planned, not built
- The whole chapter was planned with the user: `ashvale-chapter7-design.md`. It covers:
  - the council cutscene (the Traveler, the Sword, the Shadow)
  - the flight through Vellmark's outskirts and across the river
  - Nyx's farewell, with the map and the letter
  - 4 regions (the road, the pines, the marsh, the old forest) with story saves
  - a search level of 1–5 stars next to food and water
  - sight cones and hiding places; 4 hunter kinds; animals; huts
  - the bounty hunter, who tracks you and is the boss of region 4 (he retreats)
  - the rogue bunker village: Nyx's-marks puzzle, the chief, picking the gear, then the map over the Greyspine toward Ashvale
- The build order (20 steps, A–E) is at the end of that doc. The user starts the build in a later session.
- Decided later the same night: the bounty hunter Varek Thorne (first named Garrick Thorne; renamed 2026-10-29 because Chapter I has Garrick the smith), the chief Maren Grau, Nyx's coded words, and that Vane is one of the four (unrevealed). Then: Claude writes the cutscene lines (the user corrects them); the title backdrop is a night forest with distant torches and the calm forest theme. Nothing is open any more.
- Edge cases decided too (see "Edge cases" in the chapter doc):
  - saving and autosave
  - the 5-star safety nets
  - the old gear is lost
  - the rags
  - killing peaceful people
  - knockouts wake after 5–6 min
  - no backtracking
  - the boss fight is Varek and his dog only
  - the gear-selection window
  - animals attack everyone

## 2026-10-29: Chapter VII build, steps A1–A2 and B3 (foundation, regions, search level)
- **Story state** (`Scripts/Wildwood/WildwoodStory.cs`). All ids are new:
  - flags: `chapter7_started` / `chapter7_done`
  - numbers: `ch7_region` (1–5), `ch7_stars` and `ch7_region_peak` (×100), `ch7_saved_at`, `ch7_deaths_at_save`
  - achievement flags: `ch7_nobody_saw`, `ch7_shook_five`, `ch7_garrick_fled`
  - quest: `q_ch7_village` ("Nyx's People")
- **Starting the chapter:**
  - `GameSession.BeginChapter7()` (scene `Wildwood`, arrival `chapter7`).
  - Chapter VI's end card now says "Continue to Chapter VII" (it still falls back to "to be continued" if the scene isn't in the build).
  - Saving after Chapter VI's end is allowed again once VII has started.
- **The rags** come off from Chapter VII: `ItemDefinition.StuckOn` = `cannotRemove` while the chapter hasn't started.
- **Title menu:**
  - The save list now says "Chapter VI" / "Chapter VII". **Bug fixed:** Pit saves used to show as "Chapter V".
  - A Chapter VII save no longer shows the Pit backdrop; the night forest comes in E19.
- **Search level:**
  - `SearchLevel` (plain C#) and `WildwoodTuning`:
    - spotted → the next whole star, then rises while seen; a found body +1, a peaceful kill +2
    - after 20 s unseen it falls (faster standing still, faster again in cover); sleeping and hiding places take stars off
    - a region change keeps half
    - campfires save only at ≤ 1 star
    - searchers 0/2/3/5/6/8, eased after 3 deaths since the last save
    - "five stars shaken off" is reported once
  - HUD: a fourth round gauge "Search" (eye icon `hud_search`, drawn in code) in the heat gauge's slot, labelled "n/5". It pulses red while someone sees you.
- **WildwoodManager:**
  - Regions are `WildwoodRegion` roots; only the hero's is active.
  - Hunters will call `ReportSeen(firstSight)` and cover sets `InCover` (step B4).
  - The stars persist in the flags, so menu saves keep them.
  - Region changes are one way, through `RegionExit` (a box checked by position: **the hero has no Rigidbody, so trigger events never fire**). The new region gets a story save at its start.
  - Campfires: `WildwoodCampfire` saves at ≤ 1 star and opens the "Hidden Camp" window (sleep until dusk/dawn, cook). `HeroRest.SleepHidden` lowers the stars by the hours slept. The service `c7_hide_sleep` is ready for bushes and huts.
- **Scene:**
  - Built by `Editor/WildwoodBuilder.cs`, menu "Ashvale/Build Chapter VII Wildwood (scene)": `Scenes/Chapter7 Wildwood/Wildwood.unity`, in the build settings.
  - 5 walled 240 m regions, 1 km apart, each with its own baked NavMesh:
    - each has a start, an exit north and 3 hidden campfires (the hamlet has none)
    - region 1: the river and the great road
    - region 3: fen pools
  - This first layout uses the Kenney nature kit; the Blender forest kit is step C.
- **Verified in play:**
  - start → region 1 with its story save; spotted → 1 star
  - campfire refuses at 3 stars, saves at 0
  - exit → region 2 with stars 4 → 2 and a save
  - menu save and load keep the place and the stars
  - death loads the last save
  - EditMode **223/223**
- **Play-test lesson:** the Title scene switches to the newest slot on load. Set the test slot after Title has loaded; the first run here overwrote slot 1, which was restored from the backup, byte-identical.

## 2026-10-29: Chapter VII step B4 (seeing, hiding, knockouts)
- **`Stealth`** (plain C# rules, tested):
  - sight cone 120°; sight range = base × daylight (night 40 %, eased through dawn 5–7 and dusk 18–20)
  - a hunter's torch shows 7 m at night; a hero carrying a light is seen from 22 m
  - rain −35 %, fog −40 %
  - cover hides the hero unless a hunter is within 2.5 m
  - awareness fills in 0.35 s up close, 1.6 s at the edge of sight (×1.5 running)
  - running is heard at 12 m, walking at 3 m (rain halves both)
  - "behind" = more than 110° off the hunter's facing
- **`HunterSenses`** (goes on a hunter's `EnemyAI`, which becomes `Passive`: no more "aggro by radius"):
  - **Spotting:** a full awareness meter means spotted. He shouts, `Notice(true)` alerts his pack, and the stars jump (`ReportSeen`). While chasing and seeing the hero, the stars keep climbing.
  - **Losing the trail:** out of sight, he goes to the **last-seen point** (new `EnemyAI.ChasePoint`; the AI used to always know where the hero was). After 7 s unseen he gives up ("Lost him...") and turns `Passive` again (new `EnemyAI.GiveUp`). **Without that, the walk home re-aggroed him at once.**
  - **Noise:** hearing the hero makes him half aware and turn to look.
  - **Bodies:** a knocked-out or dead body of his kind in his cone is found once (+1 star).
  - **Peaceful folk** never fight: spotting the hero, they shout and alert hunters within 25 m. Killing one (a hit by the hero) is +2 stars.
- **Knockouts:**
  - New `Damageable.Intercept` (first say on a blow): a hit from the hero, from behind, on an unaware hunter knocks him out instead of hurting him.
  - The AI is off and he lies down (new `CharacterAnimator.KnockDown` / `GetUp`, the Die/Revive triggers); the hero gets +30 XP.
  - He wakes after 330 s; with the hero within 30 m he shouts (+1 star).
  - One more blow while he's down kills him.
- **Cover** (`WildwoodCover`):
  - Every bush and stand of tall grass in the scene has a radius. The hero inside it, and not running, is hidden.
  - **Large bushes are thick:** a right-click opens "Thick Bush", where he can sleep (`c7_hide_sleep`).
  - The dark with no light in his hand counts as cover too, for the stars falling.
- **`SightCone`:** a fan on the ground under each hunter within 40 m, as far as he sees right now. Pale when calm, amber when wary, red when he sees the hero.
  - Not yet checked on a real screen: the MCP game view is only 500×106.
- **XP for stealth:** a knockout +30; a region left without a single star +250 (plus the "Nobody saw" flag).
- **Verified in play** (a City Guard with `HunterSenses` as a stand-in hunter):
  - spotted in the open at noon (12 m)
  - hidden in a bush 17 m away: he went to the last-seen point and lost the trail in ~7 s
  - a knockout from behind (no damage, AI off)
  - a second hunter found the body (+1 star)
  - a blow on the downed man killed him
- EditMode **226/226**. User saves byte-identical after the tests; the test slot was deleted.
- **Next: B5**, the four hunter kinds as real enemies, search parties spawned by the stars, trackers' dogs on the trail.

## 2026-10-29: Chapter VII step B5 (the hunters: kinds, patrols, search parties, dogs)
- **Hunter kinds** (`HunterKinds.cs`, `HunterSpec`), with enemy definitions in `Data/Enemies/Wildwood/ww_*` made by the builder. The looks are stand-ins from the Vellmark people until step C8's Blender models.

  | Kind | Name | HP / damage | Notes | Look |
  |---|---|---|---|---|
  | Adventurer | Bounty Hunter | 170 / 16 | | warrior |
  | Archer | Bounty Archer | 110 / 13 | ranged, 14 m | rogue_f |
  | Volunteer | Village Volunteer | 60 / 6 | a **caller**: spotting the hero, he shouts the others in (40 m) and runs | commoner |
  | Guard | Road Warden | 240 / 20 | armour 8 | guard |
  | Tracker | Tracker | 140 / 14 | | rogue_m |
  | Hound | Tracker's Hound | 70 / 10 | 5.6 speed; **nose** (smells him within 6 m, cover or not, unless he's in water) | the wolf model, brown |
  | Traveller | Traveller | – | peaceful | merchant |

  They are stronger than the hero out of the Pit, as designed. Pack alert radius 18 m.
- **`HunterPatrol`**, how a hunter moves while not chasing, at a walk (new `EnemyAI.IdleSpeedShare`, `IsIdle`, `SetHome`):
  - route loop with pauses, or a post looking down the road
  - search: combs around the last-seen place, widening to 28 m
  - trail: a dog follows `HeroTrail`
  - flee: volunteers and travellers run from the hero
  - he stops to look while half aware
  - his home follows him, so a chase given up ends near where it started
- **`SearchDirector`** (on the manager; no hunters are saved):
  - **The region's own:** each region's `PatrolMarker`s become their groups when the region begins (day-only ones only by day).
  - **Search parties by stars** (`SearchParties.Wanted`): 0/2/3/5/6/8, 60 % at night, at most 8; three deaths since the save make them fewer, at 85 % health.
    - They come in pairs by region: road = warden + volunteer or two volunteers; pines = adventurers and archers; marsh = tracker + hound; old wood = a mix.
    - They spawn 35–60 m away, off camera, with no line of sight to the hero, and search the last-known place; dogs go on the trail.
    - When the stars fall, the far, unseen ones leave one at a time.
- **The trail:**
  - `HeroTrail` (tested): a mark every 2.5 m, the last 120 kept, each fading after 240 s.
  - **Water breaks it.** `WildwoodWater` areas cover region 1's river shallows (a box) and the fen pools (ellipses).
  - The manager keeps `LastKnown` (where he was last seen).
- **Placed patrols:**
  - region 1: a warden posted at the crossroads, two wardens walking the road, two volunteers out by day
  - region 2: two adventurers, plus an adventurer and archer out by day
  - region 3: a tracker and hound
  - region 4: an adventurer and archer, a tracker and hound
- **Bug fixed during the test:** a searcher's random spot used a sphere, so its height was off by up to ±10 m. It missed the NavMesh, and the searcher stood still. Now it's a flat circle.
- **Verified in play:**
  - region 1's patrols walk their routes at a walk
  - 3 stars brought 5 searchers in out of view (55 m, off camera), and they combed toward the last-known place
  - in region 3 a hound followed a 40 m trail to the hero and attacked with its tracker; the stars rose
- EditMode **228/228**; user saves byte-identical; the test slot was deleted.
- **Open:**
  - Chapter I already has **Garrick, the smith in Ashvale**, who will meet the hero again in IX, and the bounty hunter is "Garrick Thorne". Renamed: the bounty hunter is now **Varek Thorne** (the user chose it, 2026-10-29); flag `ch7_varek_fled`.
  - The peaceful travellers and carts come with region 1's road (C10).

## 2026-10-29: Chapter VII steps B6 + 3c (hiding places, night and weather)
- **`HidingPlace`** (hollow log, hollow under a rock; the overturned cart comes with region 1's road in C10):
  - Click it, crawl in (fade and a line), an hour passes, and the stars drop by 3 (`SearchLevel.HidingPlace`).
  - **Once per place**, remembered in the save (`ch7_hid_<id>`). After that: "It's the first place they'd look now."
  - Refused while any hunter sees him or is chasing him.
  - Six per region on a loose grid (24 in all; Kenney rock and log stand-ins); the rock blocks the way.
- **`WildwoodWeather`** (on the manager):
  - **Rain** comes in seeded spells: each 6-hour block has a 30 % chance of a 2–5.5 h shower (`RainAt`, tested). The first block of the chapter (`ch7_start_hour`) is dry.
  - Rain ramps in and out. It sets `WildwoodManager.Rain` (sight −35 %, footsteps heard half as far), greys the sky (`Overcast`), closes the fog a little (`StormFog`), falls around the hero, and the rain ambience plays. Lines: "Rain... a good time to move" / "The rain eases off".
  - **The marsh** (region 3) is always in grey-green fog.
- **`RainParticles`** (VFX): the coast's rain and splashes moved into a shared helper; `CoastWeather` uses it now (same numbers).
- **`HunterTorch`:** after dusk each hunter carries a flickering warm point light (7 m, no shadows) while up. Only within 70 m of the hero, at most 6 lit a frame. Night sight: 7.2 m with a torch.
- **Sound:** the Wildwood scene now has music and ambience in `AudioDirector`: the homestead's forest music until E18's own, night or village ambience, rain over it when raining.
- **Verified in play:**
  - at night the day-only volunteers stay home and the wardens' torches burn
  - with the hero's torch put away they see 7.2 m; carrying it, 22 m
  - a hiding place at 4 stars → 1 star, +1 h, and a second try is refused
  - rain set in at the seeded hour (sky grey, fog in, a warden's sight 18 → 15.2 m at 45 % rain)
- EditMode **229/229**; user saves byte-identical; the test slot was deleted.
- Not checked in play: the marsh fog and the coast rain after the refactor (same numbers, moved code).

## 2026-10-29: Chapter VII step 4b (Nyx's map)
- **`UI/NyxMap`** (Tab in the Wildwood, or left-click the map in the bag):
  - **The sheet** is one tall page in ink on old paper, drawn in code at 600×1200: the river at the bottom, the great road (dashed), the trail through the pines, round crowns by the road, little pines, the fen's water dashes, big old trees, a dotted way north and **a red X** at the top.
  - **Nyx's notes** in the margins:
    - cross the road at night or by the culvert
    - pines: woodcutters and adventurers
    - wade the fen, the dogs lose you
    - the old wood is quiet
    - "my people"
    - the four marks (wolf · moon · raven · eye) for the door puzzle
  - **No hunters on it.** Where you are is a **red pencil circle** (22 m) that drifts up to 14 m around your real place.
  - It turns with the camera like the other maps, and the sheet slides so the circle stays in the middle of the window.
  - `OnSheet` maps each region's ±120 m to one of four bands (the hamlet is the top tip).
- **Items** (Quest, bound; `Data/Items/Wildwood`, in the GameDatabase):
  - `item_nyx_map` "Nyx's Map"
  - `item_nyx_letter` "Sealed Letter" (handed to Maren in D16)
  - Given at the chapter's first arrival until Nyx's farewell scene (D17) hands them over.
- `MapWindow`: Tab in the Wildwood opens Nyx's map.
- **Verified in play:**
  - both items in the bag at the start; Tab opens the map
  - in region 3 the circle sat in the middle of the window, at the bottom of the fen band
  - the sheet image checked at full size
- EditMode **229/229**. User saves byte-identical; the test slot was deleted.
- **Step B is done.** Next is step C (the Blender forest kit, characters, animals, the regions); Blender approvals are batched.

## 2026-10-29: Chapter VII step C7 (the Wildwood forest kit, approved and in the scene)
- **`Blender/tools/forest_kit.py`** builds **43 pieces** (`Blender/ForestKit.blend`), stylized low-poly and flat shaded, 18–364 faces each:
  - **trees:** Oak, OakB, Birch, Pine, PineYoung, DeadTree, AncientTree, Stump, FallenLog
  - **undergrowth:** Bush, BushThick, TallGrass, Fern, Reeds, Flowers, Mushrooms
  - **rocks:** Rock, RockB, Boulder, Stones
  - **hiding places:** HollowRock, HollowLog, OverturnedCart
  - **the road:** Bridge, Culvert, GuardPost, Poster (the wanted poster), Signpost, Fence
  - **the marsh:** Boardwalk, Lilypads, MarshPool, Cattails
  - **camps:** CampRing, LogPile, Chopblock, Tent
  - **the hut:** Hut (5×4 m log cabin, door at the front), HutBed, HutTable, HutShelf, HutChest, Hearth
- Run: `blender -b --factory-startup --python forest_kit.py -- build render`, then `-- export`.
- Previews: `Blender/previews/forestkit_<group>.png` and `forestkit_scene_road/pines.png`. Before showing them I fixed four of my own mistakes: the cart's parts floated apart, the log end stuck out as a flap, the tent halves didn't meet, and the scene's river was hidden. **The user approved all of it (2026-10-29).**
- **Exported** to `Art/ForestKit/FK_*.fbx`, outside Resources: the scene is built in the editor. No `.fbm` folders.
- **`Editor/ForestKitSetup`** (menu Ashvale/Chapter 7/Set Up Forest Kit Materials) makes one URP Lit material per piece of the script's **SPEC table, read straight from forest_kit.py** (a regex), so the colours can't drift apart. Smoothness = (1 − roughness) × 0.6; water 0.95. Models import without colliders.
- **`WildwoodBuilder` builds from the kit now** (the Kenney nature models are gone from Chapter VII):
  - **Trees** by region with weights:
    - road: oaks, birches
    - pines: pines
    - fen: dead trees, birches
    - old wood: ancients among oaks and pines
    - hamlet: ancients, oaks
  - Every tree has a trunk collider. Every tree except the bare dead ones also has a **canopy collider** on the Wall layer, all above head height (so walking and the hunters' sight are untouched), plus an `OcclusionGroup`: the camera's line to the hero ghosts the whole tree. Logs and stumps too.
  - **Cover:** 260 bushes, thick bushes and tall grass per region (reeds and cattails in the fen), plus ferns, flowers and mushrooms. Rocks and boulders are solid.
  - **The road:** the guard post and the wanted poster at the crossroads, a signpost, a culvert under the road, fence runs.
  - **The fen:** kit pools (scaled; their water areas match), lilies, cattails, reeds, a three-plank boardwalk across each.
  - **Campfires** are the kit's ring with a log pile.
  - **Hiding places** use the kit (rock, log; region 1 has the overturned cart), with blockers at their backs (the openings face +Z: Blender's −Y).
  - **A hut in every forest region:** solid walls with the door gap at +Z, furniture inside, `OcclusionGroup`. Loot and occupants come in C14.
- Scene 24 MB. Checked with a 1600×900 camera render: the road crossroads, a hut among pines, the fen pools with boardwalks, the old wood's giants.
- **Verified in play:**
  - the NavMesh path from region 1's start to its exit is complete (235 m)
  - standing under an oak, the camera's ray hits its canopy and the tree ghosts
  - a hunter 8 m away still sees him under the trees
- EditMode **229/229**. User saves byte-identical; the test slot was deleted.
- **Next:** C8 (the hunters', travellers', villagers', chief's and council's characters), C9 (wolf, bear, boar, snake, spider).

## 2026-10-29: Chapter VII steps C8 + C9 (the people and the animals, approved and in the game)
- **People** (`Blender/tools/ch7_people.py`, on ch6_staff → prisoners → people → act3 tools; KayKit bases, recoloured palettes, bone accessories). **13 people, approved by the user (2026-10-29)** after one round of fixes:

  | Id | Who | Look |
  |---|---|---|
  | ww_adventurer | Bounty Hunter | warrior_m, red bounty sash, rope |
  | ww_archer | Bounty Archer | rogue_f, longbow, quiver |
  | ww_volunteer | Village Volunteer | commoner_m, pitchfork |
  | ww_guard | Road Warden | the watch, an **olive tabard with a yellow band** (fix: it looked like the hunter) |
  | ww_tracker | Tracker | **warrior_b**, bearded, fur mantle, hatchet, rope (fix: it looked like the runner) |
  | ww_traveller | Traveller | merchant, backpack |
  | varek | Varek Thorne | long dark-green hooded cloak, bow on the back, quiver, scar across the cheek |
  | maren | Maren Grau | mage_m base, charcoal, grey hair and beard, scars, a dagger |
  | rogue_runner | the runner | satchel |
  | rogue_archer | the trader | plum, bow, quiver, satchel |
  | rogue_thief | the young thief | rag hood, knife |
  | council | a ruler in shadow | near-black robe to the ground, high collar |
  | messenger | messenger | grey, sealed scroll |

  - Exported to `Art/Chapter5/V_*.fbx` (`.fbm` folders deleted); prefabs `V5_*` via the new `VellmarkVisualsBuilder.Chapter7` (menu "Build Chapter VII people"); attack clips per person.
- **Animals** (`Blender/tools/ch7_animals.py`; previews `ch7_animals.png`), **approved**:
  - **Hound:** the wolf made heavier, broader muzzle, dropped ears, a leather collar with an iron ring (my own fixes: the collar first floated off, then sat on the snout).
  - **Bear:** shoulder hump, round ears, pale muzzle, claws.
  - **Boar:** bristle ridge, tusks, snout disc.
  - All three exported to `Resources/Creatures/{Hound,Bear,Boar}.fbx`. Wolf, Cobra and Spider are reused.
- **In the game:**
  - The hunters' definitions use the new looks; the hound uses its own model.
  - `HunterKind` (append): Wolf, Bear, Boar, Snake, Spider, with `HunterSpec.animal`.
  - Enemies: `ww_wolf` 75/9, `ww_bear` 380/26 (armour 4, knockback 2), `ww_boar` 130/15 (aggro 6), `ww_snake` (Fen Adder, poison), `ww_spider` (Marsh Spider, poison).
  - **`WildAnimal`:** an animal goes for whoever living is nearest (the hero or a hunter, via `AltTarget`). Animals never raise the stars.
  - **Hunters bitten by an animal turn on it** (`HunterSenses`, before damage). Volunteers and travellers run instead. While fighting a beast a hunter doesn't chase or "lose" the hero.
  - **Fix:** hunters pulled into a chase by a pack alert used to know where the hero was. They now search from where they stand.
  - `PatrolMarker.nightOnly`; `SearchDirector.SpawnAnimal`.
- **Placed animals:**
  - road: boars, a wolf pack by night
  - pines: a bear's den, boars, wolves by night
  - fen: four adders in the reeds, three spiders
  - old wood: a bear, four wolves by night, two spiders
- **Verified in play (region 2):**
  - every patrol and animal came out with its look
  - with the hero far off, the bear went for a bounty hunter 6 m away and the hunter fought back (bear 380 → 349, hunter 170 → 122); the stars stayed 0
  - a camera render showed the fight
- EditMode **229/229**. User saves byte-identical; the test slot was deleted.
- **Next:** C10–C14 (the road with carts and travellers, each region's own places, the boulder puzzle, the huts' loot and folk).

## 2026-10-29: Chapter VII steps C10–C14 (the road, the camps, the hidden door, the huts)
- **C14 huts:**
  - **`HutStash`** on each hut's chest (a container `Corpse`), fixed contents per region. **What's taken is remembered as a bitmask in the flags** (`ch7_stash_<hut id>`; bit 30 = the coins), so save/reload never refills it.
    - road: shortsword, leather boots, bread, waterskin
    - pines: boarding axe, studded vest, cooked meat, berries
    - fen: rondel dagger, leather gloves, salted fish, waterskin, a potion
    - old wood: hunting spear, leather cap, apples, potions
  - **Folk** in the road and fen huts (`PatrolMarker.sleeper` → `HunterSenses.sleeper`): asleep in bed from dusk to dawn (they see nothing, AI off, lying down). **Running within 5 m or a blow wakes them**; by day they're awake and shout if they see you.
  - **The hut bed** (`WildwoodCover`, label "Hut Bed"): sleep there when nobody who lives there is within 6 m.
- **C10 the road:**
  - **`RoadCart`:** 2 covered wagons (the game's Wagon) drive the great road to and fro and wait 10 s at the ends. Hooves and wheel creaks are heard.
  - **The carter watches ahead** (a cone, awareness like a hunter's): spotting the hero he shouts, the stars jump, and hunters within 35 m come (new public `HunterSenses.AlertAround`).
  - **Riding hidden:** right-click a cart **from behind**, unseen, and the hero climbs under the canvas. Hidden: hunters' senses skip him, the trail breaks, he counts as in cover. He gets off at the end of the road.
  - Travellers on foot by day both ways.
- **C11 the pines:** two woodcutters' camps (tent, log pile, chopping block, fire ring, stumps) with a woodcutter by day (peaceful, he shouts).
- **C13 the hidden door** (Blender, **approved**: `FK_RockHill`, `FK_DoorBoulder`, `FK_MarkPost`, `FK_MarkRing` added to forest_kit.py, group "door"; exported):
  - The hill sits at region 4's north edge, its mouth toward the start, with solid rock colliders and the boulder in the mouth (a carving `NavMeshObstacle`). Four posts with turning plates stand in a row before it, and there's a clearing for Varek's fight.
  - **`MarkPlate`:** a click turns a plate a quarter.
  - **`HiddenDoor`:** the top signs left to right must read **wolf, moon, raven, eye**. Then the boulder rolls 3.2 m aside (with a rumble), the obstacle goes, and **the way in** (region 4's exit, now inside the hill) opens. Saved as `ch7_door_open`. (Tested: `TopSign`, `Solved`.)
  - Region 4 no longer has a plain north exit.
- **Verified in play:**
  - **region 1 at night:** the hut dweller asleep in bed; took the shortsword and the coins beside him (he slept on); saved and loaded, and the chest didn't refill; climbed into a cart from behind and rode hidden (no stars, no trail); getting off left the hero on the NavMesh, visible
  - **region 1 at noon:** standing in the road ahead of a cart, the carter spotted him; stars 2.6, three wardens coming
  - **region 4:** a path to the posts, the way in blocked while shut; turning the plates to wolf-moon-raven-eye rolled the boulder (path into the hill complete); walking in took him to region 5 with its story save
- EditMode **230/230**. User saves byte-identical; the test slot was deleted.
- **Step C is done.** Next is step D: D15 Varek Thorne's boss fight, D16 the rogue hamlet (Maren, the letter, the gear picks), 16b the four new spells, D17 the cutscenes.

## 2026-10-29: Chapter VII steps D15, 16b, D16 (Varek's fight, the four spells, the hidden hamlet)
- **D15 Varek Thorne** (`VarekFight`, in region 4's clearing before the posts):
  - **Fix:** the clearing was first placed behind the hill; it is now in front of the posts.
  - Walking into the clearing (until he has fled) starts it. Varek (`ww_varek`, V5_varek, ranged, 700 HP) and his big grey hound (`ww_varek_hound`) come from the door side. An 18-piece ring of carving `NavMeshObstacle`s closes, the boss bar shows, and `WildwoodManager.BossFight` holds the stars still with no searchers.
  - He can't die (`HealthFloor` 30 %). At the floor: smoke, gone with the dog, "We'll meet again", `ch7_varek_fled`, +400 XP, the ring opens.
  - A death reloads the save, and the fight starts again.
- **16b the spells** (`Skills/WildSpells`; new `SkillKind`s MendingRain, WardOfThorns, Hailstorm, appended):
  - **Mending Rain:** heals 60 × spell power over 5 s, with glowing rain.
  - **Ward of Thorns:** `ThornWard` via `Damageable.Intercept`. An 8 s shield soaks 50 × spell power of blows; melee attackers within 3.2 m take 8.
  - **Shadow Lance:** the Lance kind, Necrotic, 45 damage, piercing, range 12.
  - **Hailstorm:** 3 s on the cursor's spot, r 4, 40 damage in ticks, slow ×0.6.
  - Data in `Data/Skills/Wildwood`, books `item_book_skill_ww_*`. **Icons are stand-in copies** of holy light, soul tether, frost lance and glacial burst until their own are drawn.
- **D16 the hamlet** (region 5, under the hill):
  - **The cavern:** a dark ring of rock 48 m across (`DayNightLighting.Underground` 0.85 while there, no rain), entered by the passage from the door. A fire in the middle; 8 torch posts with lights; a lived-in hut (nothing to search); two tents; the trader's table and shelf; Maren's three chests by the far wall.
  - **People** (`HamletPeople` spawns them; NPC assets plus dialogues, **the lines are Claude's** for the user to correct):
    - Maren Grau
    - **Tam** the runner (tells about the Greyspine)
    - **Brielle** the archer-trader (government men killed her brother)
    - **Wren** the young thief (he's seen your poster)
    - Tam, Brielle and Wren are names Claude made up.
  - **Quests:**
    - `q_ch7_village`: done on arrival; flag `ch7_hamlet_reached`
    - `q_ch7_letter` "The Sealed Letter"
    - `q_ch7_onward` "Over the Greyspine"
  - **Fixes:** the builder's quest list returned early (the new quests never reached the database), and arriving straight in region 5 came before the quest log was ready.
  - **Maren's dialogue:**
    1. "Who sent you?" (if you killed an innocent, he says "Our people don't kill the innocent" first)
    2. → "Nyx" → "Prove it" → the letter (taken) → Nyx's coded words → "It's begun, then" → the chests
    3. Leaving before choosing: "Take what you need first."
    4. With the gear taken: "Where are you going?" → home to Ashvale, "enough adventure" → over the Greyspine (the road would be shorter but you can't use roads) → **the map** (`item_greyspine_map`)
  - **`UI/HamletGearWindow`:**
    - choose **2 of 4 spellbooks, 1 of 4 weapons** (sabre, mace, rondel dagger, ember staff), **1 of 3 kits** (fighter's, rogue's, mage's: four pieces each)
    - food and water come with it; Confirm is final (`ch7_gear_taken`)
    - **a Soldier's Pack (8 slots) is put on first** if a bag slot is free (he lost his bags in Vellmark), so it all fits; else it says how many places are missing (new `HeroInventory.WearBagNow`)
  - **The end:** `chapter7_done`, the chapter-end save, the **Chapter VII card**, then "to be continued: Chapter VIII". A Chapter VII end save shows the card again on load, and further saves are blocked.
- **Verified in play:**
  - **Varek:** the fight started in the clearing (boss bar, stars still); beaten to the floor, he fled; flag set, XP given, ring open
  - **spells on a bounty hunter:** Shadow Lance 62; hail ticking and slowing ×0.6; the rain healing; the ward soaking a 20-damage blow
  - **the hamlet:** four people out, the first quest handed in; Maren's real dialogue run through (letter taken, the chests opened, "take what you need first"); the pack put on and the gear in it; the last talk gave the map and the card, and the chapter is done
- EditMode **230/230**. User saves byte-identical; the test slot was deleted.
- **Next: D17**, the cutscenes:
  - the council
  - the posters
  - the flight across the river
  - Nyx's farewell
  - three region transitions with Varek reading the signs
  - the boss's arrival
  - the rock door
  - Maren reading the letter
  - the farewell
  - and all of them in the gallery

## 2026-10-29: Chapter VII step D17 (the cutscenes)
- **`Scripts/Cinematics/WildwoodCutscenes.cs`** (new). Base class `WildScene : StoryScene`: while a scene plays, the forest's enemies hold still and the hero can't be hurt. The lines are Claude's, for the user to correct.
  - **The opening** (played once a game on the first arrival in region 1; flag `ch7_opening_seen`; each scene starts the next):
    1. **The Council** (`CouncilScene`): a stone hall with columns and high windows (the builder's switched-off set `Cutscene Sets/Council Hall` at x −2000, built from the town and dungeon kits). A long table with a ring of candles, cold moonlight. Four rulers as dark shapes, no faces. Two messengers come in: the Sword is free and the Governor dead; the Shadow is out of the Pit. "Then the plan changes. Find them. All three."
    2. **Wanted** (`WantedScene`): at the crossroads poster on the road (the user's choice), travellers reading it and wardens on the road. Title: "Every road. Every post."
    3. **Across the River** (`FlightScene`): by night, the hero and Nyx wade the river at region 1's south edge, with torches on the bank, and hide under the trees.
    4. **Nyx's Map** (`NyxFarewellScene`): at first light she hands over the map and the letter, gives the coded words, and leaves. Then the title "Chapter VII · The Wildwood".
  - **The Pinewood / The Fenmire / The Old Wood** (`RegionScene`): played on arriving in regions 2–4 (`WildwoodManager.NextRegion`, after the region's save). A look round the region, then Varek Thorne and his hound reading the tracks the hero left.
  - **Varek Thorne** (`VarekArrivalScene`): `VarekFight` now plays it when the hero enters the clearing; the fight begins when it ends. This replaced the old message line.
  - **The Door in the Hill** (`DoorOpenScene`): the camera watches the boulder roll aside (`HiddenDoor.Open`; the two old messages were removed).
  - **The Letter** (`MarenLetterScene`): Maren's "read" choice (the coded words) now ends the dialogue with `c7_letter`. He burns the letter in his scene, and its end opens the chests window. The old "words" dialogue node was removed; its text is in the scene.
  - **Over the Greyspine** (`HamletFarewellScene`): `c7_leave` plays the farewell (the back way, up into the cold), and its end does the chapter end (`HamletStory.EndChapter`: the map, the Done flag, the save, the card).
- **The gallery:** a **Chapter VII page** with 12 entries (the 11 scenes plus the chapter card). It uses a new loader, `OnWildwood(region, place, play)`: the right region, Varek's fight off, the door shut or open as needed, the hero placed. `HiddenDoor.Replay()` lets the gallery roll the boulder again. All the `SeenAs` keys are added, and `GalleryTests` now knows the region scenes start with their region's name.
- **Checked in play** (test slot 4, and the gallery run through):
  - the opening chain through to the title, with the flag set and the hour override cleared
  - the region 2 scene
  - Varek's scene and then the fight
  - the door scene
  - the letter scene, then the chests window
  - the farewell, then the card
  - all 12 gallery entries
  - shots fixed after looking: faces too close (these characters' big heads need ~3.5 m), the poster's face was on its +Z side, the river scene sat outside the region, the rulers are now dark shapes, a messenger shot showed the back of his head, and a "collection modified" error when holding the enemies
- EditMode **230/230**. User saves byte-identical (slot 1, `.bak`, `seen_cutscenes.json` restored from the backup); the test slot was deleted.
- **Open for the user:**
  - read and correct the lines
  - the poster shows the kit's plain "face" shape, not the hero's portrait
  - Maren holds no letter model (the burning is a few small flame bursts)
- **Next: step E:**
  - forest music rising with the stars, and life sounds
  - the title backdrop (night forest with torches)
  - 4 achievements + medallions
  - a balance play test

## 2026-10-29: Chapter VII step E (music, forest sounds, title backdrop, achievements)
- **Downloads** (all with the user's OK, kept outside the repo in the session's scratchpad): FluidSynth 2.6.1 and FluidR3Mono_GM.sf3 again (MuseScore v3.6.2; the `master` path is now an HTML page), plus five CC0 OpenGameArt packs (credited in `Art/CREDITS.md`).
- **The forest's music** (`Tools/render_dark_music.py`, `forest(level)`, seed 3201): E minor at 76 bpm, 16 bars (50.5 s). All three tracks play the same base note for note (low strings and drone, harp, an alto flute line, a far horn), so the layers cross-fade cleanly.
  - `Wildwood`: the base alone. Plays at 0–1 stars, in the hamlet, and on the title.
  - `WildwoodTense`: adds a cello eighth-note pulse, a high string tremolo and a low drum. Plays at 2–3 stars.
  - `WildwoodHunt`: adds taiko, timpani, tom fills and brass on the changes. Plays at 4–5 stars and in Varek's fight.
  - The tense and hunt tracks are rendered at the calm track's gain (`Piece.gain_of`), so the base doesn't jump when a layer comes in.
  - `MusicKind` appended: `Wildwood`, `WildwoodTense`, `WildwoodHunt`, with synth fallbacks.
  - `Wildwood/WildwoodMusic` (plain C#, tested) picks the layer. A layer comes in at once and drops out only after 8 s below its stars.
  - `AudioDirector` changes between the three at the same point in the loop (`timeSamples`). Checked in play: the layers were 1 sample apart.
- **The forest's sounds:**
  - **Ambience:** `AmbienceKind.Forest` by day (Spring Spring's birds and wind, made seamless, −27 LUFS) and `ForestNight` (Wolfgang_'s crickets loop). Rain still covers everything; the hamlet keeps the village bed.
  - **New `SfxKind`s**, appended:
    - `Bark`: rubberduck ×2.
    - `Howl`: rubberduck.
    - `TwigSnap`: rubberduck's wood cracking ×4, high-passed.
    - `Owl`: synthesised, a tawny owl's hoots.
    - `Horn`: two French horn calls rendered with FluidSynth.
    - `WaterFlow`: rubberduck's flowing-water loop.
  - **`Audio/WaterSound`** (new): a rectangular water source heard from its nearest bank (a positional loop, the 3 nearest play). The river in region 1 has one.
  - **`Audio/Footsteps`** in the Wildwood:
    - wading splashes instead of a step
    - on grass or dirt a twig snaps sometimes: 4 % of steps walking, 20 % running
  - **`HunterSenses`:** a hound barks when it spots the hero and bays every 2.5–5 s on the chase. It no longer "shouts" words.
  - **`HunterTorch`:** a lit torch crackles (`FireSound`).
  - **`Wildwood/ForestSounds`** (new, on the manager):
    - owls at night, not in the rain
    - wolves howling at night from the region's real wolves
    - a farm dog far off by the road at 0–1 stars
    - the hunters' horn from the nearest hunter when the search climbs to a new star from 2 up (30 s cooldown)
    - in the hamlet, low murmurs from its people
  - **The hamlet's** hearth and 8 torches crackle.
- **Title backdrop** (`WildwoodBuilder.BuildTitle`, menu "Ashvale/Build Chapter VII title backdrop (scene)" → `Scenes/Chapter7 Wildwood/WildwoodTitle.unity`, in the build settings):
  - the pinewood round a small clearing, with a cold moonlight
  - three hunters (guard, tracker, volunteer) walking their rounds with flickering torches (`World/TitleTorchWalker`, scenery only)
  - `TitleScene` loads it for a Chapter VII save: night fog, the camera low among the trunks
  - Music: the calm forest theme; ambience: the night crickets
  - `TitleScene.SavedChapter()` now returns 7
- **Achievements** (4, all hidden; `Platform/Achievements.cs`, 38 in all):

  | Id | Name | Earned by |
  |---|---|---|
  | `ACH_NOBODY_SAW` | Nobody Saw | `ch7_nobody_saw` |
  | `ACH_FIVE_STARS` | Shook Them Off | `ch7_shook_five` |
  | `ACH_BOUNTY_HUNTER` | Not Today, Varek | `ch7_varek_fled` |
  | `ACH_CHAPTER_7` | The Wildwood | `chapter7_done` |

  - **Medallions** in `Blender/tools/achievement_icons.py`, enamel 7 (deep pine). Rendered to `Blender/previews/achievements/` (`sheet_ch7.png`), **approved by the user**:
    - silver: a thick bush by moonlight
    - silver: five gold stars in an arc
    - silver: Varek Thorne
    - gold: an ancient tree
  - `Steam/AchievementIcons` has the earned and locked JPGs for all 38 (the other 34 re-exported byte-identical). **The user must add the 4 new achievements on the Steamworks site** (API names as above).
- **Checked in play** (test slot 4):
  - calm music, day ambience and the river by the start
  - 2 stars → the tense layer, and the horn
  - 4 stars → the hunt layer, in sync
  - night → the crickets
  - the hamlet: calm music after the delay, the hearth crackling, the murmurs
  - the title backdrop with `DebugChapter = 7` (set back to 0)
- EditMode **231/231**. User saves byte-identical; the test slot was deleted; the editor is on Title.
- **Not done:** the full 2–3 hour balance play of the chapter (step 20) is a hand play-through, left to the user. The automated checks covered stars, saves, Varek, the door and the hamlet (steps B–D).

## 2026-10-29: Chapter VII balance pass (step 20, the measured part)
- **Measured:**
  - **Region lengths.** Start to exit is 221–235 m on the NavMesh: about 52 s walking (4.5 m/s), about 33 s running (7.2 m/s).
  - **A straight walk** (test slot 4) through regions 1 and 2. A level-1 hero (120 HP) was seen at the road and hunted up to 5 stars, but was never hit and reached the exit. The hunters move at 3.8–4.1 m/s: slower than the hero walking.
  - **Paper model** (the real HeroConfig; a hero at levels 30–45 with 3 attribute points a level, the rags and a Pit weapon). The Pit takes all his spells, and the Chapter VII books come only at the hamlet.
    - One hunter cost 5–10 % HP; the 8-strong 5-star party kills him.
    - Varek: about 12 s for a mage (Ember at 0 mana every 0.5 s) or about 23 s for a fighter, costing 25–50 % HP.
- **The user's choices, all done:**
  1. **The hunters run you down.** `EnemyAI.ChaseSpeedShare` (new; its pace in a fight or a chase) is set by `HunterSenses.Configure` to `WildwoodTuning.chaseSpeed` = 1.6, giving about 6.5 m/s: faster than the hero walking, slower than him running. Hounds, animals, the peaceful and callers keep 1.
  2. **Hounds 5.6 → 7.6 m/s** (faster than a running man), damage 10 → 14.
  3. **The way out is watched:**
     - `RegionExit` won't take him while a hunter is chasing within 45 m (`HunterSenses.HeroChased`). The message: "They're right behind you… shake them off first."
     - At 4+ stars, `SearchDirector` posts a pair at the exit (`SearchParties.ExitWatch`: two wardens on the road, an adventurer and an archer elsewhere). They are brought in out of view and more than 25 m from the hero, and leave unseen at 2 stars or fewer.
  4. **Varek 700 → 1000 HP**, his hound 140 → 200. He still flees at 30 %.
  5. **The hunters' damage ×1.4:**

     | Hunter | Damage |
     |---|---|
     | adventurer | 16 → 22 |
     | archer | 13 → 18 |
     | volunteer | 6 → 8 |
     | warden | 20 → 28 |
     | tracker | 14 → 20 |

- **Checked in play** (test slot 4):
  - a chasing adventurer ran at 6.6 m/s and closed from 10 to 3.5 m; the archer stopped to shoot
  - standing in the region 3 exit at 5 stars with two chasing, he stayed in region 3
  - with the chasers far off he went through
  - the exit watch (adventurer + archer) stood at the exit
- EditMode **232/232** (new `TheHunt_RunsYouDown_AndWatchesTheWayOut`). User saves byte-identical (`seen_cutscenes.json` restored from the backup); the test slot was deleted; the editor is on Title.
- **Still for the user:** the full hand play-through for feel (how hard the chases are now, whether the exit block ever traps a player with no way to shake them; the hiding places and water are the way out).
- **Noticed, not changed:**
  - Maren's weapons (sabre 11, mace 10) are on the Pit's tier, low for a hero of level 30+; Chapter VIII may need a better tier.
  - Ember (the Pit's 0-mana spell) is very strong for a high-Intelligence hero; it is Chapter VI's tuning.

## 2026-10-29: Chapter VII, the fen fire (the user's idea; design doc "The fen fire")
- **The event:** a night hunting party's camp on the way north through the fen (region 3, local (0, −30); `WildwoodBuilder.FenFireCamp`: camp ring, log pile, tent, stumps).
  - The first time the hero is within 40 m after dark, **`FenFireScene`** plays. The party argues (east or north?), the warden waves his torch, stumbles, and it drops into the dry reeds. "Stamp it out!" "Leave it — RUN!" They scatter, and the fen goes up.
  - By day nothing happens there. The scene is on the gallery's Chapter VII page ("The Fen Fire"; loader `NearFenCamp`).
- **`Wildwood/FireGrid`** (plain C#, seeded, fixed 0.25 s steps):
  - 2 m cells over the band x −60..60, z −36..40.
  - Fuels: none (the pools), grass, reeds, trees.
  - Spread: neighbours light by chance: downwind (north) ×2.2, upwind ×0.3, diagonals less.
  - Each cell burns for a while, then is burnt for good.
  - Tuned so the front runs about 1.6 m/s through grass. Burn times: reeds 12 s, grass 18 s, trees 55 s.
- **`Wildwood/FenFire`** (scene-saved on region 3):
  - Builds the fuels from the region: `WildwoodWater` is no fuel, tree trunks are trees, `WildwoodCover` is reeds.
  - Starts the scene and the fire, and hurts:
    - flames 22 % of the hero's health a second (none while wading)
    - thick smoke chokes after 4 s (1 %/s, stamina, coughing) and hides him from eyes farther than 4 m
    - anyone caught in it burns, with no stars and no "innocent" for the hero
  - Burnt out with the hero alive, `ch7_fen_burned` is set. A load re-runs the same seeded fire to its end and lays out the burnt ground. Dying before that, it starts again the next night.
- **While it burns:**
  - Every hunter and animal within 40 m of the flames runs from them (`HunterSenses.RunFromFire`, `WildAnimal`) and attacks nobody.
  - A hunter who sees the hero shouts once ("…Forget him, the fire's coming! RUN!"), and the stars rise at half the rate.
  - No search parties and no exit watch are sent.
  - The screen fog thickens brown-grey in the smoke (`WildwoodWeather`).
- **`Wildwood/FenFireLook`** (added at runtime):
  - **Flames** (the flame sheet, tall in the trees, low in the grass), smoke drifting north, embers, smoulder on the burnt cells for 30 s.
  - **4 flickering lights** at the flames nearest the hero.
  - **Ash ground:** one mesh of the burnt cells.
  - **Burnt objects:** bushes, grass and reeds burn away with their cover; trees go black. A "Charred" model is shown if the builder placed one (`CharredTwin`, once the models are exported); otherwise the tree is darkened.
  - **The party's campfire** at the camp by night before the fall.
  - **Sound** (the user's ask): the roar from the nearest flames, growing with the fire; 6 crackle voices at the nearest burning places; wood snapping and trunks creaking; a tree crashing down when one burns through; the reeds' rush as they catch nearby.
  - **New `SfxKind`s:** `FireRoar`, `FireCrackle`, `TreeCreak`, `TreeFall`, `WoodSnap` (recordings in `Resources/Audio/Sfx`, synth fallbacks).
- **Achievement:** `ACH_THROUGH_FIRE` "Through the Fire" (hidden; `ch7_fen_burned`).
- **Blender, approved by the user and exported** (`Art/ForestKit/FK_Charred*.fbx`, the kit's materials; the scene rebuilt with 59 "Charred" twins in the band; `Steam/AchievementIcons/ACH_THROUGH_FIRE.jpg` + `_locked`; checked in play: a loaded game with the fen burned shows the charred trees and the ash). **The user adds `ACH_THROUGH_FIRE` on Steamworks.**
  - `forest_kit.py` group "burnt": `FK_CharredDeadTree`, `FK_CharredBirch` (top snapped, lying at its foot), `FK_CharredPineYoung`, `FK_CharredOakB`, each with ash at its foot. Previews: `Blender/previews/forestkit_charred_pairs.png`, `forestkit_burnt.png`.
  - The "Through the Fire" medallion (a fen dead tree in flames; new extra "blaze"): `Blender/previews/achievements/ACH_THROUGH_FIRE.png`.
- **Balance test** (in play and with the real fen's fuel map):
  - The first version burned out in about 1 min 40 s and opened the straight way after 57 s. The burn times were raised. Now the whole band burns about 3 min 6 s, the front reaches the band's north edge in 49 s, and the straight way north opens after about 70 s.
  - The front stands up to 46 m deep on the straight line. Running through 27 m of it costs about 80 % of his health; walking kills.
  - The sides burn out to x ±60 in about 60 s: going round on the flanks works before that.
  - About 600–800 cells burning at the peak ran at about 117 fps in the editor.
  - Also checked in play: the scene, the flames, smoke and ash, the sounds, a hunter killed by the fire raising no stars, no search parties during the fire, and the flag set at the end.
- **Tests:** new `FenFireTests` (the same fire twice, water stops it, downwind further and it burns out, the front's speed in grass). EditMode **236/236**. User saves byte-identical (`seen_cutscenes.json` restored from the backup); the test slot was deleted; the editor is on Title.

## 2026-10-29: Chapter VII, a full run-through (the user asked for a review)
- **The whole chapter in test slot 4**, from the start of the chapter to the Chapter VII card. Each cutscene was skipped with the game's own skip; the hero was made invulnerable while being chased.
  - **The opening:** skipping each of the four scenes still chains to the next; the hall is switched off, the hour override cleared, the "seen" flag set, control back, the map and the letter in the bag.
  - **Region 1:** walked straight; seen at the road, five stars, four on his heels. The exit stayed shut while they chased, then opened once they were gone.
  - **Region 2:** passed.
  - **Region 3 at night:** the fen fire's scene played at 40 m from the camp. The hero waited south of the band; the straight way opened after about 71 s, and he walked north through the ash (lost about 15 HP to smoke and edges). At most about 1 050 cells burned at once, at about 110 fps; one hunter died in the fire, raising no stars.
  - **Region 4:** skipping Varek's scene starts the fight (1000 HP, flees at 300). Fled flag set, the music drops after the delay. The door puzzle solved, the door scene played, the way in opened.
  - **The hamlet:** Maren's real dialogue: "Nyx", the letter, the words, then the letter scene. Skipping it still opens the chests, and the gear choice confirmed. The last talk ("Home… Over the mountains"), then the farewell scene, then the chapter end: the Greyspine map, the quest turned in, the card.
  - **No errors or warnings** in the console for the whole run.
- **Two bugs found and fixed:**
  1. **Smoke far from the fire.** Outside the band, the smoke was read as if the hero stood on its edge: 34 m south (upwind) he had full smoke, so he coughed, the screen went dark, and he was hidden from the hunters. Now it thins with the distance outside the band: gone 8 m to the south (upwind), 14 m to the sides, 30 m to the north (downwind). Checked: 0 at 34 m south.
  2. **Leaving while it burns.** Going on north while the fen still burned never set `ch7_fen_burned`, so the "Through the Fire" achievement was missed. Now leaving the region alive while it burns counts as living through it (`FenFire.OnDisable`). Checked: the flag is set on arriving in region 4.
- User saves byte-identical (`seen_cutscenes.json` restored from the backup); the test slot was deleted; the editor is on Title.

## 2026-10-29: Chapter VII, wind in the trees (the user's choice after asking whether the trees are primitive)
- **The user asked** whether the forests' trees are primitive. They aren't Unity primitives: they are the approved Blender kit (`forest_kit.py`). But they are very simple (a young pine is 44 faces, the oaks about 160–170). Offered more detailed models, more variants, or wind; **the user chose wind.**
- **`Shaders/WindLit.shader` ("Ashvale/Wind Lit") + `Shaders/AshvaleWind.hlsl`.** The same inputs and passes as URP Lit (`LitInput`, `LitForwardPass`, `ShadowCasterPass`, `DepthOnlyPass`, `LitDepthNormalsPass`), so the lighting, shadows and fog are unchanged. Each pass's vertex is moved by the wind first.
  - **Reckoned in world space,** so it works with static batching: the forest stands at y = 0. The phase changes slowly across the ground, so a tree sways as one; the shadows sway with it.
  - **Trunks** (bark, birch, char) don't move below 1.5 m, so logs and stumps stay put, and lean about 2.2 cm per metre above that.
  - **`_WIND_FLEX`** (leaves, needles, grass, reeds, ferns, flowers) also bends the low growth and makes the leaves flutter.
- **`Wildwood/FoliageWind`:** the global `_AshvaleWind` (direction toward the north-east, strength, gusts). A breeze by default, the title's night forest included. `WildwoodWeather` drives it from the rain: up to 2.3× stronger and gustier.
- **`ForestKitSetup`** now switches the trunk and foliage materials to the shader (menu "Ashvale/Chapter 7/Set Up Forest Kit Materials"). Stone, planks, canvas and the rest stay URP Lit.
- **Checked in play** (test slot 4, the pinewood):
  - the shader compiles with no messages and all 4 passes
  - the scene looks as before
  - side shots half a second apart show the birch crown and the pine branches swaying, their shadows with them
- EditMode **236/236**. User saves byte-identical; the test slot was deleted; the editor is on Title.

## 2026-10-29: the cutscene gallery shows Chapter VII, and its chapter list scrolls
- **The user:** "there are no Chapter VII cutscenes in the gallery". The entries were there, but the chapter list (`ChapterNames`, `ChapterSubs`) stopped at VI, so its page had no button.
- **The user:** "make it scroll, there will be 12 chapters in all". The chapter page is now a `UIScroll` list.
  - It has all 13 places, Chapter 0 to XII. VII reads "The Wildwood · hunted to the Greyspine".
  - VIII–XII show "? ? ?" and "Not reached yet" until they have scenes. Their subtitles are filled in when each chapter is made.
  - On opening, the list scrolls so the furthest chapter reached is in view.
  - The panel stays at 700 px.
- **Checked in play:** the chapter page builds with all 13 places (content 996 px, view 470 px), scrolled to Chapter VII with its 13 scenes. User saves byte-identical; the editor is on Title.

## 2026-10-29: the fen fire scene shows the torch fall
- The user said the fen fire scene never showed the torch dropping. The warden now holds a real torch (`HeldGear.Dress(..., "item_torch")`). At the drop it leaves his hand and flies a 0.75 s arc into the reeds at `FenFire.IgnitePoint`, then lies there. The camera watches from north of the drop. Five flares go up, then `fire.Ignite()`. The party's campfire keeps burning while the fire runs.

## 2026-10-29: Chapter VII, green ground (the user: "lots of bushes and grass on the ground, not a plain forest")
- **13 new models** in `forest_kit.py`, group "ground" (previews approved): FK_GrassTuft, GrassWild, GrassPatch, Clover, Shrub, ShrubLow, BerryBush, Blueberry, Heather, Bracken, Sedge, MossPatch, Sapling. New SPEC colours: berry, heather, blueberry, clover, sedge, moss_light. All sway (ForestKitSetup `Flex`).
  - Single-sided blades (Grass, GrassDry, Fern, Reed, Sedge, Clover) render both sides: the Wind Lit shader has a new `_Cull` property.
  - The wind materials have GPU instancing on.
- **`Wildwood/GroundGrowth`**: the plants are drawn with `Graphics.RenderMeshInstanced`, so there are no GameObjects or merged meshes.
  - Each region stores its plants as a float array (x, z, yaw, scale, kind).
  - Plants are culled in 24 m chunks: only chunks within 45 m (plus the camera's height) and in view are drawn.
  - Decoration only: no colliders, no cover.
- **`WildwoodBuilder.Growth`** (new partial file, called at the end of `Trees`, so the title backdrop gets growth too): patches of 3–8 plants of one kind, thicker where a slow noise says so.
  - Plants keep off the paths, the clearings and the fen's pools.
  - About 18–21k plants per region.
  - The mix per region: the road has meadow grass and clover; the pines have heather, blueberries and moss; the fen has sedge; the old wood has bracken, moss and saplings.
- **Fire**: `FenFireLook.Strip` calls `GroundGrowth.Burn(cell)`, so the growth in a burning cell goes, and a loaded burnt fen has none.
- Cost (road region, in-game camera): about +700k triangles. Checked in play; EditMode 236/236.

## 2026-10-29: review sheets rebuilt, with a new models page
- The user asked for one place to review every model.
- `ReviewSheetsRunner` now also writes **`models.html`**: every model file in `Art/` (717), from the front and at 3/4. Shots are JPG and grouped by chapter and kit.
- Characters are now grouped for Chapters V–VII too (`npc_c5_*`, `npc_hamlet*`).
- **New rule (working rules + memory): rebuild the sheets at the end of every chapter.**
- The run captured 192 characters, 74 enemies, 717 models and 17 UI shots. Two Chapter VI NPCs (Killer, Prisoner) have no model in the booth. The sheets total 38 MB. Saves unchanged.

## 2026-10-29: Chapter VIII planned; building started (step 1, the test slope)
- **Design:** `ashvale-chapter8-design.md` (the user's base, all questions closed). **Build order:** `ashvale-chapter8-build-plan.md`.
- **`Editor/MountainTextureBaker`** (menu "Ashvale/Chapter 8/Bake Mountain Textures") bakes procedural terrain textures in colour: withered grass, grey rock, snow (`Art/Textures/Mountain`).
- **`Editor/GreyspineBuilder`** (menu "Ashvale/Chapter 8/Build test slope (scene)") builds `Scenes/Chapter8 Greyspine/TestSlope.unity`:
  - a 240 m terrain rising from 2 m to about 127 m, with ridges, a peak, a 9 m cliff band in the east and a winding way up in the west;
  - grass, then rock on slopes over 30–40°, then snow above about 46 m (sheer rock holds none);
  - forest-kit pines, dead trees and rocks; falling snow.
- **Gotcha:** terrain alphamaps written before the scene is saved are lost. `Paint()` re-applies them after the save.
- **Checked:**
  - NavMesh: walkable from the bottom up the west to 92 m in the snow; the land above the east cliff band is unreachable, as gear gates will need.
  - Renders from above and from the game camera's angle.
- **Found:**
  - On steep ground the iso camera can sit behind a ridge, so the regions need wide walkable valleys and terraces, or a camera that lifts.
  - Rock on sheer faces stretches (terrain UVs); a triplanar or cliff-mesh fix is a later step.
  - The pines are the Wildwood's: the snowy and withered trees come from the Greyspine kit (step 4).

## 2026-10-29: Chapter VIII, steps 2–3 and the scene skeleton (the user: "work without stopping, no approvals for this chapter")
- **The cold:**
  - `Survival/MountainWeather` (plain, tested; `MountainWeatherTests`):
    - °C from altitude (0.65 per 100 m), hour and day: +4 °C at 14:00, −9 °C at 03:00, days −5..+3;
    - snow: light snow +1 °C, a blizzard +3 °C;
    - how the air feels to the body (8 °C fine .. −22 °C the worst);
    - wetness: water soaks, snow wets slowly, a fire, a roof or the open air dries; being wet makes the cold colder and faster.
  - `Mountain/MountainClimate`, one per region:
    - altitude = the region's base + scene height × 8;
    - snow rolled every 3 game hours (more blizzards higher up);
    - a blizzard brings a white `StormFog`, snow driven sideways by the camera and slower walking (`Slow`; goggles help).
  - `Mountain/WarmthSource` (fires warm and dry), `Survival/HeroWetness` (added to the hero).
  - `HeroDesertNeeds` now also runs in the mountains on its cold side; `Hero` speed × `MountainClimate.Slow`.
  - **HUD:** two new gauges, **Outside °C** (thermometer) and **Wet** (shown only while wet), with new icons `hud_thermo` and `hud_wet`.
- **His own campfire:**
  - Items `item_sticks` and `item_flint` (`ItemDefinition.firestarter`). Using the flint with 3 sticks lights `Mountain/MadeCampfire` (Resources/Mountain/MadeCampfire prefab: the kit's stone ring):
    - flames, embers, a light and a crackle;
    - it warms and dries;
    - sitting at it saves;
    - it burns 4 min, then dies down.
  - Sticks come from `StickPile`s near the way and grow back after a day. A frozen traveller's pack (`FoundItem`, flag `ch8_found_start_pack`) near the start holds flint and 3 sticks.
- **The scene:** `GreyspineBuilder.Regions` (menu "Ashvale/Build Chapter VIII Greyspine (scene)") builds `Scenes/Chapter8 Greyspine/Greyspine.unity`:
  - four 320 m terrain regions: 1 the Grey Foothills, 2 the High Pass (first snow), 3 the Snowfields (a flat shelf for Emberfall), 4 the High Crossing (two 11 m walls for the gear);
  - mountain walls round the edges, a winding way up;
  - `RegionPass`es both ways, entries from below and above, a climate per region;
  - kit trees and rocks, NavMesh per region.
- **Code:**
  - `GreyspineManager` (regions both ways, a story save on every arrival), `GreyspineStory` (ids), `GreyspineRegion`.
  - `GameSession.BeginChapter8`; the Chapter VII card's Continue now starts Chapter VIII.
  - The title: `SavedChapter` 8, with a backdrop slot (`GreyspineTitle`, still to be built).
  - Quest `q_ch8_crossing` "Over the Greyspine".
- **Played (slot 4, then deleted):**
  - Chapter VIII starts in region 1 at 8.6 °C.
  - In region 3 at night in a blizzard it's −6 °C, the gauges show, and the blizzard whites out the view.
  - The pack gives flint and sticks. The fire lights; standing by it dries him.
  - Every region's way is walkable end to end; region 4 is blocked by its walls, as intended.
  - Saves unchanged.
- **Still to do in this chapter:** the build plan's steps 4–11.

## 2026-10-29: Chapter VIII, step 4 (the Greyspine kit) and step 6 (Emberfall and its people)
- **Blender `Blender/tools/greyspine_kit.py`** (36 pieces, exported to `Art/GreyspineKit`; it loads `forest_kit.py`'s helpers, and its own colours sit in `GK_SPEC`):
  - **nature:** snow-covered pines (young and grown), a snowy dead tree, the crystal-withered tree and shrub, dead grass, snow rock and boulder, an ice rock, a snow drift, a traveller's pack, a stick bundle;
  - **village:** a two-storey house, a small house, the mage tower, the smithy, a stall, a well, a lamp post, a brazier, a palisade run, the gate, a bench, a woodpile;
  - **mine:** the mouth, a support frame, rails, a cart, iron/silver/crystal ore veins, glowstone, a hanging lamp, a bunk, chains, crates.
- **`Editor/GreyspineKitSetup`** (menu "Ashvale/Chapter 8/Set Up Greyspine Kit Materials"):
  - 74 materials from both SPEC tables;
  - glowing lamp glass, glowstone and crystal;
  - wind on the bark, the pine needles and the snow on the trees (`snow_tree`; the snow on roofs and rocks stays still).
- **The regions are dressed with the kit:** snowy pines above the snowline; withered trees, shrubs and dead grass where the crystal's blight lies (noise); stick piles use the bundle; the start pack uses the pack model.
- **Emberfall** (`GreyspineBuilder.Emberfall`):
  - a log wall all round with two gates where the way comes in and out;
  - 13 buildings round the square, facing the well: houses, the tower, the smithy; anything on the way through is skipped;
  - stalls, lamp posts and braziers (they light, flicker and crackle, and the braziers warm), woodpiles;
  - **his house:** the forest kit's walk-in cabin with colliders, a bed (`c8_house_bed`: sleep and save), a hearth (cook, warm, light), a chest (the storage) and a `ShelterZone` (inside: no cold, he dries).
- **Making things:** `Mountain/EmberfallCrafts` (plain table) and `UI/EmberfallCraftWindow` (service `c8_craft_<who>`):
  - **what each makes:** the furrier makes fur hat, mittens, boots and cloak, and the yeti cloak; the smith makes the iron pickaxe, ice axe, crampons and pitons; the gear-maker makes rope, snow goggles and the gas mask;
  - **materials and fee:** each recipe takes materials plus a fee for the work;
  - **selling:** each one buys their own kind (furs, ore, glowstone); the mage buys crystal.
- **Items** (`Data/Items/Greyspine`):
  - the pelts, silver ore, crystal shard, blue crystal and glowstone (iron ore is Chapter I's);
  - the fur clothes, wool cap and cloak, snow goggles, the miner's hat (a light, oil);
  - ice axe, crampons, rope, pitons and gas mask (carried travel gear);
  - stone and iron pickaxes (two-handed);
  - Vaelor's medallion and map (quest items), Bram's mountain map.
- **People** (`EmberfallPeople`, spawned at spots; `GreyspineBuilder.People`; the lines are Claude's, to be checked):
  - Wren Morne (gives the house; the medallion quest; the secret-room trigger);
  - Bram Coldwater (the manifest quest, the mountain map for 40 g, the mine's story);
  - Hilde Varn, Odran Kell and Sefa Lind (the crafts);
  - Master Ilvane (buys crystal; the crystal "a lens" for magic; taught Vaelor);
  - refugees Tomas (a burned village) and Agna (once a prisoner in the mine).
- **Quests:** `q_ch8_manifest` (done when all manifest items are carried or worn: `GreyspineManager` checks), `q_ch8_mine`, `q_ch8_medallion`.
- **Played:** all 8 people appear in the Snowfields, and the furrier's window opens. Saves unchanged. EditMode 243/243.
- **For the user:**
  - Chapter VII's hamlet already has a "Wren" (the young thief, `npc_hamlet` thief). Rename one?
  - Chapter VII's Maren gives a map "over the Greyspine" (`item_greyspine_map`), while Chapter VIII says only Vaelor's map knows the safe way down. Read Maren's as the way up to Emberfall?
- **Next:** the mine scene (step 7), creatures (8), climbing gates and the descent, cutscenes, music and the title backdrop (9–10), balance and the run-through (11).

## 2026-10-29: Chapter VIII, step 7 (the old mine), first pass
- **`GreyspineBuilder.Mine`** (menu "Ashvale/Chapter 8/Build the Old Mine (scene)") builds `Scenes/Chapter8 Greyspine/GreyspineMine.unity` on the expedition dungeon (like the catacombs):
  - `dungeonId` "mine", 5 levels, a cold ambient (−0.3);
  - the Greyspine kit's timbers, carts, crates, bunks, chains, rails, iron veins and glowstone as wall dressing;
  - warm lamplight; the quest `q_ch8_mine` starts on the first visit.
- **Enemies** (`Data/Enemies/Greyspine`, copied from existing ones):
  - Crystal Beetle (scarab, violet; drops crystal shards), Mine Spider and Poisoned Rat (both poison), Shade of a Prisoner;
  - **the Crystal Golem** (golem, violet, ×2.4, 1400 HP; drops **Vaelor's medallion**, crystal shards and silver ore) as the last level's boss.
  - A chest loot table holds shards, lantern oil and glowstone.
- **The mine's mouth** (GK_MineMouth, ×1.3) stands in the Snowfields east of Emberfall. `MineEntrance` saves first, then goes down; dying in the mine loads that save, by the village. The way out lands at the mouth (`GreyspineRegion.entries[2]`, arrival `mine_exit`).
- **Gotcha:** opening a scene in a builder unloads assets nothing in it refers to yet, so `BuildMine` loads the config, the boss and the decor again after `OpenScene`.
- **Played:** into the mine from the Snowfields. Level 1 builds dark (the hero's own light only), with spiders and rats. Saves unchanged.
- **Still for the mine:**
  - the design's hand-built levels, which are generated for now;
  - ore veins to dig with the pickaxes (stone: iron and glowstone; iron: silver and shards);
  - the miner's hat light, gas pockets (the gas mask), rock falls;
  - the incident after the golem (the charges, the fall to level 6, no teleport);
  - level 6 (water, swimming, wet and cold, fires, blind creatures, cave-ins, treasure, the waterfall out to entry 3).

## 2026-10-29: Chapter VIII, mining, the miner's hat, Emberfall's trader
- **`Mountain/OreVein`** (prefabs `Resources/Mountain/Vein_Iron|Silver|Crystal|Glowstone`) and **`Mountain/MineFeatures`** (in the mine scene) place seeded veins against each level's walls:
  - which veins: iron and glowstone up top; silver and crystal deeper down;
  - digging: a pickaxe in the hands, a few strikes with stone chips and the ring of the pick (`HitPhysical`, high pitch);
  - the noise brings any monster within 14 m;
  - what it takes: a stone pick cuts iron and glowstone; silver and crystal need iron ("your stone pick just bounces off");
  - glowstone and crystal veins glow until dug.
- **The pickaxe takes both hands** (`Equipment.KeepsLight`): a torch or lantern still goes beside a staff or a great weapon, but not beside a pickaxe.
- **The miner's hat** (`HeroInventory.HeadLamp`): a helmet with a light is the carried light when the off-hand holds none, and it burns lantern oil like a lantern.
- **Emberfall's trader:** Gerd Ashby (`npc_c8_gerd`, shop `shop_c8_trader`, at the stalls). He sells the stone pickaxe, the miner's hat, lantern oil, flint, bread, meat, torches, and the wool cap and cloak, which are dear.
- **Played:** with the iron pick and the hat equipped, a glowstone vein on level 1 gave 1 glowstone. Saves unchanged.

## 2026-10-29: Chapter VIII, step 8 (the mountain's animals)
- **`Mountain/MountainSpawner`**, one per region (like the desert's): packs come in 34–60 m from the hero, more at night, go away when he's far, and never come inside Emberfall's wall.
- **Animals** (`Data/Enemies/Greyspine`; the Wildwood's beasts recoloured for now, so their own models are still to do):
  - Snow Wolf (from the wolf, white; wolf pelt);
  - Mountain Ram (**the boar's model for now**; fleece);
  - Mountain Cat (jackal; cat pelt);
  - Grey Bear (bear pelt);
  - Poisoned Mountain Mouse (rat, poison);
  - **the Yeti** (the bear ×1.9, white, 900 HP; 2–3 yeti fur).
- **Per region:** 1 wolves, rams, mice (cats at night); 2 adds cats and a rare bear; 3 wolves, cats, bears; 4 wolves, cats and the yeti.
- **Played:** wolves and a ram come in round the start of region 1. Saves unchanged.

## 2026-10-29: Chapter VIII, step 5 (the gear gates) and the chapter's end
- **`Mountain/ClimbPoint`** (pairs, both ways): with the gear in the pack, a fade and climbing sounds take him to the other end. Without it, it says only what he sees; there are no warnings (the design).
  - Regions 1–3: a **rope** shortcut between two bends of the way.
  - Region 4: each of the two 11 m **ice walls** needs the **ice axe and crampons**, up and down.
- **`Mountain/FinalDescent`**, "The Far Edge" at region 4's north end:
  - it needs **rope, pitons and Vaelor's map**; without the map: "you'd need to know the line someone's already found";
  - with all three it marks `chapter8_done`, hands in `q_ch8_crossing`, saves at the chapter end and shows **Chapter VIII's card** (`StoryScreen.ShowEnding8`; Continue goes to "To be continued: IX").
- **Played:** region 4 with the gear: up the first ice wall; from the top of the second wall the edge is walkable. The edge refuses without the map; with the map the chapter ends and the card shows. Slot 4 deleted, saves unchanged.
- **Still to do in this chapter:**
  - the cutscenes (entering, first snow, Emberfall and Wren, the golem, the cave-in, the waterfall, the secret room, the map, leaving, the climb, the descent, Ashvale burned) and the gallery page;
  - the secret-room scene (`c8_secret_room`) giving Vaelor's map;
  - the mine's incident and level 6;
  - music and the title backdrop;
  - thin ice and avalanches, ice fishing, tracks in the snow, the gas mask's use;
  - the animals' own models, the balance pass and the run-through, and the review sheets.

## 2026-10-29: Chapter VIII, the secret room (the twist) and the gallery
- **`Cinematics/GreyspineCutscenes`:**
  - **`GreyScene`** base: the animals hold still and the hero can't be hurt.
  - **`SecretRoomScene`** (id `c8_secret_room`, from Wren's medallion line via `StoryCutscenes.Play`):
    - inside his house by the hearth, candlelight, the camera inside the door;
    - Wren: the room under the boards; the burned towns; the Three never burned anything, they got people out; Emberfall hid them; Vaelor's drafts of the way down; the line running on west to Ashvale ("planning to go there for years"); keep the medallion for him;
    - **Finish (also on skip):** `ch8_medallion_brought`, **Vaelor's map** into the pack, `ch8_map_given`.
- **Gallery:** a Chapter VIII page (`OnGreyspine`): "The Secret Room" and the Chapter VIII ending screen. Chapter VIII's subtitle: "The Greyspine · over the mountains in winter".
- **Played:** the scene frames Wren by the hearth and the hero to the side; skipping still gives the map. Saves unchanged (`seen_cutscenes.json` restored).
- **For the user:** Wren uses the `V5_mage_f` look for now, which has a moustache. She needs her own model.

## 2026-10-29: Chapter VIII, music and the title backdrop
- **Music** (`Tools/render_dark_music.py` `mountains(night)`; FluidSynth and FluidR3Mono as before) → `Resources/Audio/Music/Greyspine|GreyspineNight`:
  - D lydian at 56 bpm, 16 bars (68.6 s loops) of wide open chords;
  - slow strings and a warm pad, a harp ringing like ice now and then, a lone flute far away (by night a soft choir instead);
  - "calm, a small man in a big wild land".
  - New `MusicKind.Greyspine`/`GreyspineNight` with synth fallbacks.
- **`AudioDirector`:**
  - the Greyspine plays day/night music with the wind bed (no night insects up in the snow);
  - the mine plays the cave music (deep from level 3, boss music when the golem fights);
  - the title plays Greyspine music for a Chapter VIII save.
- **Title backdrop** (`GreyspineBuilder.Title`, menu "Ashvale/Chapter 8/Build title backdrop (scene)", `Scenes/Chapter8 Greyspine/GreyspineTitle.unity`):
  - a snowfield ringed by peaks, snowy pines, falling snow;
  - Emberfall across it (tower, houses with lit windows, the wall and gate);
  - `TitleScene.LoadGreyspine` circles high over the flat.
- **Checked:**
  - with `DebugChapter` 8 the backdrop loads;
  - camera fixes: the orbit first went outside the terrain and into a hill, so it now stays over the flat;
  - `DebugChapter` set back to 0;
  - EditMode 243/243.

## 2026-10-29: Chapter VIII, the mine incident and level 6 (the caves)
- **`MineIncident`** (on the mine's DungeonManager): when the crystal golem (`c8_crystal_golem`) dies it marks `MineCleared`, the hall hums, the government's charges thump (shake, dust), the way caves in and the floor gives way; then travel to `GreyspineCaves` (arrival `caves_fall`). After that the mine has only levels 1–4 (for digging).
- **`GreyspineCaves`** (`GreyspineBuilder.Caves`, menu "Ashvale/Chapter 8/Build the caves under the mine (scene)", in build settings):
  - bare-rock terrain (`Shape.rock`), a winding river way, six deep pools across it (`WildwoodWater` + running-water sound: wade, get soaked, dry by a fire);
  - 40 blue crystal / glowstone lights along the walls, grey light down the hole at the landing, stick piles;
  - 4 finds (`FoundItem` `caves_1..4`): blue crystal, an old miner's pack (oil, silver), river crates;
  - blind cave fish, rock crawlers, bats (`MountainSpawner`);
  - **`CavesManager`**: places the hero at the landing, clear "weather", dark camera background, saves on arrival (death restarts level 6); the scroll doesn't work here;
  - **`WaterfallExit`** at the far end: jump in, soaked, out at the lake in the Snowfields near Emberfall (`lake_exit`, entry 3).
- Greyspine rebuilt (the lake and entry 3 in region 3) and the mine rebuilt (with `MineIncident`).
- **Checked in play (slot 4, saves restored and compared):** golem kill → cave-in → caves landing (saves, climate clear) → path landing→waterfall on the NavMesh → waterfall → the lake in region 3. EditMode 243/243.
- **Still to do for VIII:** the remaining cutscenes (entering, first snow, Emberfall + Wren, golem wakes, cave-in, waterfall, leaving, climb/descent, Ashvale burned), mage spells, gas pockets + gas mask, rock falls, thin ice / avalanches / ice fishing / tracks, own models (Wren, ram, snow animals, yeti), hand-built mine levels, balance, full run-through, review sheets.

## 2026-10-29: Chapter VIII, the cutscenes, the mine chart, big mine levels, spells, hazards, winter extras, own models
- **The user's answers (2026-10-29):**
  - **Names:** Wren Morne (the sister) keeps her name. Chapter VII's hamlet thief is renamed **Sorrel** (display name and dialogue only; id `npc_hamlet_thief` unchanged).
  - **Maps:** there is only one map of the mountains, Maren's (`item_greyspine_map`, its text now just a map of the Greyspine). Bram no longer sells one (`item_bram_mountain_map` and the flag stay for old saves). Vaelor's map is only an item that the descent needs; the way-down scene shows him using it.
  - **New: a miner's chart and big maze-like mine levels** (the user: "like real mines, branching, a labyrinth, long walks with nothing").
- **Nine new cutscenes** (`Cinematics/GreyspineJourneyScenes.cs`, `GreyScene` base; all in the gallery, Chapter VIII page):
  - "Into the Mountains" (first arrival, `ch8_scene_entry`)
  - "First Snow" (first time on the high pass; it then keeps snowing via `MountainClimate.BeginSnow`)
  - "Emberfall" (first walk in: the town, then Wren)
  - "The Crystal Golem" (16 m from it on level 5, `ch8_scene_golem`)
  - "The Cave-in" (after the golem; it travels to the caves even if skipped)
  - "The Waterfall" (the caves' exit)
  - "Leaving Emberfall" (the first move to the high crossing once the map is given, `ch8_left_emberfall`)
  - "The Way Down" (the descent on the ropes along Vaelor's line)
  - "Ashvale Burned" (smoke over the valley, then the chapter card)
  - Gallery helpers: `OnMine` (level 5 via `EnterFloorForTest`, the golem), `OnWaterfall` (the caves), `NearEmberfall`, `NearEdge`. `GalleryTests` needs literal names in `Launch<>`.
- **The high crossing's far end is now a real drop** (`Shape.dropNorth`), so the way-down scene goes over a cliff, not into the ground.
- **The miner's chart** (`item_mine_chart`, made by Sefa the gear-maker: wolf pelt + iron ore + 25 g; Bram tells you to get one):
  - while carried in the mine it draws the cells around you as you walk (`MineChart`, `DungeonManager.IsMine`);
  - what's drawn is kept between trips and in the save (`GameSession.MineChart`, `SaveData.mineChart`, empty in older saves);
  - Tab in the mine opens it (`MapWindow` mine mode: the current level drawn large, the other levels as a row with their percentages; only the way up and down marked). Without it: "Sefa can make you a miner's chart".
- **Big branching mine levels:**
  - `DungeonConfig_Mine` is 120×120 cells (240 m), 17–20 small chambers 11 cells apart, long 3-cell tunnels, loops 0.3: a branching maze (the 5 layouts were checked as images);
  - the mine now has 5 different levels (`DungeonManager.GeneratedLayout`: the mine no longer reuses the 4th layout for the 5th);
  - about twice the ore veins; packs 6–12, chests 2–4.
- **Hazards in the mine:**
  - `GasPocket`: bad air on levels 2–5 (2, 4, 6, 8 pockets) — a yellow-grey haze that hisses, poisons, and the gas mask keeps it out;
  - `RockFalls`: every 35–80 s near the hero a creak, grit and a warning ring, then rock (28 damage and a short stun inside it).
- **The tower's spells** (spellbooks from Master Ilvane for blue crystal, shards and a fee; `GreyspineBuilder.Spells`):
  - **Warmth Aura** (new `SkillKind.WarmthAura`, `Mountain/WarmthAura`): campfire warmth and drying for 60 s, an amber glow;
  - **Ice Spike** (Lance, ice, slows);
  - **Frozen Ground** (Nova, ice, roots).
- **Winter extras** (`GreyspineBuilder.Winter`):
  - **thin ice** on a frozen pond on the high pass (`ThinIce`: groans and cracks, gives way after ~4.5 s, the hero is soaked and hurt, it refreezes after 2 min);
  - **an ice hole** on a frozen pond in the Snowfields (a `FishingSpot`, pond catch; Gerd now sells a fishing rod);
  - **avalanches** (`AvalancheZone`, 2 on the pass, 3 on the crossing: a crack, a roar, warning rings, then the snow; caught means damage, stun, slow and wet; more often in a blizzard);
  - **tracks** in the snow (`TrackTrail`: prints off the way; look at them to learn the animal; at their end its pack, once a day; only where there's snow);
  - ponds are level basins in the terrain (`Shape.ponds`), with no trees on them.
- **Own models** (no approval stops for Chapter VIII; renders in `Blender/previews/ch8_animals.png`, `ch8_people.png`):
  - **Wren Morne** `V5_wren` (`Blender/tools/ch8_people.py`: commoner_f without the headscarf and apron, deep blue, a lapis cloak, a satchel, a blue crystal; menu "Ashvale/Chapter 8/Build Chapter VIII people (Wren)");
  - **Ram, MountainCat, Yeti** (`Blender/tools/ch8_animals.py` → `Resources/Creatures`, `creatureModel`); the snow wolf, grey bear and mouse stay recoloured.
- **Fixes:**
  - the caves' camera background (no day/night system there, so `CavesManager` sets it dark and gives it back);
  - the map window's null-state check;
  - the arrival id used for the way-in scene;
  - the Emberfall over-shoulder camera.
- **Checked in play** (slot 4; saves compared byte-identical, the seen-cutscenes file restored):
  - **scenes:** the way-in scene starts by itself; first snow; Emberfall + Wren; leaving → region 4; the way down → Ashvale burned → the card;
  - **mine:** the 120×120 level loads; the chart draws and the window shows it;
  - **winter:** thin ice breaks and the hero is in the water; tracks drawn (47 prints); avalanche zones placed;
  - **models:** Wren, the ram, the cat and the yeti in the game.
- **Not yet:** the hand-built special mine levels (replaced for now by the big generated maze levels the user asked for); a full run-through of the chapter; balance; the review sheets rebuild.
- **Review sheets rebuilt** (Chapter VIII sections on the characters and models pages; enemies under Enemies/Greyspine). Saves untouched.

## 2026-10-29: Chapter VIII run-through and balance
- **Balance:** Chapter VIII's enemies were weaker than Chapter VII's (VII's bear 380 HP, VIII's grey bear 240; the mine's creatures 18–60 HP against VII's hunters at 110–240). Now ×1.3–1.8:
  - **Animals:** snow wolf 95/13, ram 110/14, mountain cat 85/15, grey bear 420/28, poisoned mouse 30/7, **yeti 1600/42**.
  - **Mine:** poisoned rat 40/9, mine spider 70/12, crystal beetle 90/12, shade 110/16, **crystal golem 2600/34** (armour 16).
  - **Caves:** blind fish 55/12, cave bat 35/8, rock crawler 95/15.
  - XP raised to match.
- **Cold (checked, unchanged):** foothill nights only bite if you're wet. The Snowfields' nights and the high crossing need the furs and fires.
- **Economy (checked, unchanged):** Bram's list costs 305 g in fees, plus the materials. One or two trips into the mine for iron and silver (9 and 22 g each) pay for it. The spellbooks (60–120 g) and the chart (25 g) come on top.
- **A story-breaking bug fixed:** Vaelor's medallion was in the golem's loot, and the cave-in came 2.5 s later, so an unlooted medallion was lost for good.
  - Now `MineIncident.GiveMedallion` puts it straight into the pack (with a line), and the cave-in waits about 10 s so the rest can be looted.
  - The caves also hand it over on arrival if it's somehow still missing.
  - The medallion is out of `Loot_c8_golem`.
- **Frozen ponds looked like water:** the pool has two materials (rim and water) and only the first became ice. Now both are.
- **Animal tracks led onto cliffs** (regions 2–4):
  - a trail now goes only as far as the ground stays walkable;
  - the pack appears at the nearest walkable spot to the den (`NavMesh` within 15 m).
- **Checked in play** (slot 4 or started in the scene, saves byte-identical):
  - **mine:** gas on level 3 poisons; the rock fall drops; on level 5 the golem-wakes scene starts by itself at 12 m; the golem's death → the cave-in → the caves;
  - **avalanche:** caught in it 120 → 89 HP, plus a stun and a slowdown;
  - **ice hole:** fishing starts, the bobber lands in the hole;
  - **every region walked on its NavMesh:**
    - region 1: everything reachable;
    - region 2: passes, climbs, thin ice, tracks and dens reachable;
    - region 3: 22 places including all NPCs, the ice hole and the lake entry; the mine door ends 1.9 m short, inside its 3.2 m reach;
    - region 4: between the ice walls each stretch is walkable, the far edge from the top of the second wall.
- EditMode **243/243**. The Title scene is open.

## 2026-10-29: Chapter VIII played through in one run; quest hand-in fixed
- **Bug: two side quests never paid out.** "Bram's Manifest" and "Our Mother's Medallion" completed by flag, but nothing handed them in (no dialogue does, and they weren't self-handed). They are now in `QuestFlow.SelfHandIn`: done = handed in, reward given. Wren's medallion choice also starts its quest first, so it pays even if you never asked about her brother.
- **The whole chapter in one session (slot 4, saves byte-identical afterwards), all checked:**
  - **Start:** the crossing quest is active.
  - **Bram's list:** worn or carried → `ManifestDone` → handed in.
  - **The mine:** level 5 → the golem → "The Silent Mine" handed in, the medallion in the pack → the cave-in (about 10 s later) → the caves (saved).
  - **The way out:** the waterfall → the lake, region 3.
  - **Wren:** the medallion quest handed in → the secret room → Vaelor's map.
  - **The crossing:** "Leaving Emberfall" → region 4 → both ice walls climbed with the gear → the far edge → "The Way Down" (now down a real rock face) → "Ashvale Burned" → the chapter card; the crossing quest is handed in and `chapter8_done` set.
- **Noted:** with the starting bag (12 slots) Bram's full list doesn't fit unless the clothes are worn. That's normal play (you wear them), but worth knowing.
- **Noted for later:** "Ashvale Burned" shows smoke columns rising out of the haze beyond the cliff, not the burned town itself (that town is Chapter IX's to build).
- **Not measured:** a fight with a real Chapter VII-end hero (no such save on this PC: slot 1 is in Chapter IV). The numbers: golem 2600 HP (2.6× Varek), armour 16 = 24 % less physical damage, 34 a hit; yeti 1600/42.
- EditMode **243/243**. The Title scene is open.

## 2026-10-29: Chapter VIII, the build plan's last pieces
Compared the build plan with what's built. Added what was missing:
- **Snow underfoot:** a new `SfxKind.StepSnow` (append; a soft thump with a run of tiny crunches). `Footsteps.ByName` maps "snow"/"drift" to it, so the terrain's Snow layer and the snowdrifts crunch.
- **Ice without crampons:** `IceSheet` on every frozen pond. Standing on the ice without crampons halves his speed (`MountainClimate.Slow`), with a warning the first time; with crampons there's no slowdown (and a line saying so). A broken thin-ice sheet stops counting as ice. Slowed on thin ice, he stays on it longer, so it breaks sooner.
- **The mine levels' own character** (`MineFeatures`, `Resources/Mountain`):
  - **level 2:** 6 prisoners' barracks in the chambers (`Mine_Barracks`: three bunks, chains, crates, a hanging lamp);
  - **level 4:** 6 poisoned pools (`Mine_PoisonPool`: a violet glowing pool; wading soaks you and `PoisonWater` poisons; the gas mask doesn't help);
  - level 3 already had the crystal and glowstone veins.
- **Cave-ins on level 6:** `RockFalls` now also works in the caves (`CavesManager` adds it; every ~55 s).
- **Already done** (checked): glowstone is "take it or leave it as a light" (the veins glow until you dig them).
- **Checked in play** (slot 4, saves byte-identical):
  - on the pass's frozen pond the speed is ×0.50 without crampons, ×1.00 with;
  - the Snow layer gives `StepSnow`;
  - level 2 has 6 barracks (rendered);
  - level 4 has 6 pools: the hero is in the water and poisoned (rendered);
  - the caves' rock fall fires.
- EditMode **243/243**. The Title scene is open.

## 2026-10-29: Chapter VIII fight balance (measured)
- **How it was measured:**
  - the hero at level 45 (`BossTest.SetLevel`'s attribute curve): 956 HP, Maren's Duelist's Sabre (11), 20.7 per hit, a 0.56 s swing, 28 % crit;
  - **melee only, no potions or spells** (the hard case);
  - in play he attacks his target through `PlayerCombat`'s target (set in code, re-aimed at the nearest enemy each check), at normal speed, timed by game seconds;
  - the region spawner was off during the test, slot 4, saves byte-identical afterwards.

  | Fight | Time | Hero HP lost | Verdict |
  |---|---|---|---|
  | Grey bear (420/28) | under 20 s | 155 (16 %) | fine |
  | Snow wolves ×3 (95/13) | about 15 s | 136 (14 %) | fine |
  | Yeti 1600/42 (before) | (he'd lose) | yeti −29/s, hero −17/s: he dies with the yeti on about 150 | too hard without potions |
  | **Yeti 1300/36** (now) | about 45 s | about 630 (66 %) | the most dangerous beast, beatable |
  | Golem 2600/34 (before, level 5) | about 100 s | about 750 | too long, a slog |
  | **Golem 2000/38** (now) | about 77 s | about 60 % | a proper boss; quicker with spells |
- The hero deals 24–29 HP a second in practice (walking up, swing wind-ups, armour), not the theoretical 45.
- **Noted:** at level 45 Maren's sabre is a weak weapon. The game has no Chapter VIII weapon tier yet (only the two pickaxes: stone 7, iron 13).
- EditMode **243/243**. The Title scene is open.

## 2026-10-29: Chapter VIII weapon tier (the user: "add it")
- **Four weapons** (ids permanent; `EmberfallCrafts` + `GreyspineBuilder.Items`; not random-rarity, durability 100):

  | Item | Who makes it | Role | Damage / swing | Requirement, bonus | Recipe |
  |---|---|---|---|---|---|
  | `item_c8_greyspine_sword` Greyspine Broadsword | Odran | Warrior, 1H | 18 / 1.0 s | Str 20, +3 Str | 4 iron + 2 silver, 80 g |
  | `item_c8_silver_sabre` Silver Sabre | Odran | Rogue, 1H | 13 / 0.62 s | Dex 20, +5 % crit | 3 silver + 1 iron, 80 g |
  | `item_c8_mountain_axe` Mountain War Axe | Odran | Warrior, 2H | 26 / 1.3 s | Str 24 | 6 iron + 1 silver, 90 g |
  | `item_c8_crystal_staff` Blue Crystal Staff | Master Ilvane | Mage, 2H | 9 / 1.0 s | Int 20, +35 % spell power, +40 mana | 3 blue crystal + 2 shards, 110 g |

  - About 1.5× Maren's sabre for a level-45 hero (theoretically 42/s against about 61–65/s). Still below Chapter V's champion prizes, which were confiscated.
  - The first draft was 21/15/30, almost 1.9×; I lowered it.
- **Held models** (`Blender/tools/ch8_weapons.py` → `Resources/HeldWeapons/<itemId>.fbx`; preview `Blender/previews/ch8_weapons.png`): the four weapons and both pickaxes (which until now showed as a plain generic blade).
  - `HeldGear.Build` now takes `Resources/HeldWeapons/<id>` first, at real size with the grip at the origin, with its own tilt per type (`ModelPitch`); the crystal staff gets a small blue light.
- **An old bug fixed:** the hero's KayKit body has a knife in its hand slot (`V_hero_Knife`) that stayed visible beside every weapon. `HeldGear.Dress` now hides `*_Knife` under `handslot*` while there's a weapon in the hand.
- **Checked in play** (level-45 hero, slot 4, saves byte-identical):
  - the broadsword in the hand from the side and the front (rendered); the knife is gone;
  - the yeti (1300/36) with the broadsword: −40 HP/s for it, −15 HP/s for the hero, so about 32 s and about half his HP (with Maren's sabre it was about 45 s and 66 %).
- EditMode **243/243**. The Title scene is open.

## 2026-10-29: Chapter IX planned with the user (no code)
- **The base and the answers:** `Docs/Ashvale/ashvale-chapter9-design.md`.
  - The council scene and the "fourth villain" montage, the road to a damaged Ashvale, the love interest (Elin or Lira, as in the save) as the Traveller's apprentice and a government spy;
  - the Hollow again (Chapter I's layout, far stronger, level 5 collapsed); the Traveller as a boss (the medallion falls at 30 % of his HP);
  - the betrayal and a big, clever army assault, then her chain-magic fight; a 3-day flight at 5 stars;
  - the hero's home as the revolutionaries' base, a four-way group dialogue, mage training, the teleport to the horizon.
- **The build plan:** `Docs/Ashvale/ashvale-chapter9-build-plan.md`. **Not started: the user says when.**
- **Queue from Chapter VIII** (in the build plan, step 0):
  1. **The last scene changed to "Time to Go Home"** (no burned Ashvale). Written into `GreyspineJourneyScenes.cs` (`TimeToGoHomeScene`), `CutsceneGallery.cs` and a comment in `FinalDescent.cs`, but **not compiled or tested**. The user then said to fix nothing for now.
  2. **Chapter VIII balance:** the user expects a hero of about **level 90** in Chapter VIII (the measurements were at 45), so it needs redoing.
- `ashvale-world-story.md` IX row updated; memory: the IX base is given, X+ waits.

## 2026-10-30: Chapter VIII queue done (the last scene, the level-90 balance)
- **"Time to Go Home"** (`TimeToGoHomeScene`) replaces "Ashvale Burned" as Chapter VIII's last scene: at the foot of the face he unrolls Vaelor's map and looks west, "Time to go home." Then the card. The gallery entry is renamed.
  - Checked in play: it runs and leads into the card; the camera was pulled back so the head doesn't fill the frame.
- **Rebalanced for a hero of about level 90:**
  - **Measured** (`BossTest.SetLevel` curve), level 90 against 45: HP 1811 against 956 (×1.9), damage per second ×2.1 (sabre 89 against 42; broadsword 126 against 61).
  - **Every Chapter VIII enemy:** `GreyspineBuilder` `HeroLevelHp = 2.1`, `HeroLevelDamage = 1.9`, rounded. E.g. snow wolf 199/25, grey bear 882/53, yeti 2730/68, golem 4200/72.
  - **The hazards ×1.9:** rock fall 55, avalanche 57, gas 13/s, poisoned water 10/s, thin ice 15.
  - **Checked:** a level-90 hero with the broadsword against the yeti: about 30 s, about 40 % of his HP lost (at level 45 it was about half).

## 2026-10-30: Chapter IX started: the frame, the opening, the Westlands roads
- **The frame:**
  - `HomecomingStory` holds the ids: flags, quests `q_ch9_home/below/escape/training`, the regions, the arrivals.
  - `GameSession.BeginChapter9`, the title's chapter check, StoryScreen's VIII→IX→X links, SelfHandIn for the four quests.
  - The save list labels saves "Chapter VIII" and "Chapter IX". Chapter VIII saves used to show "Chapter VII".
- **Data** (menu "Ashvale/Chapter 9/Build data"): the four quests and Vaelor's **Fold the Air**.
  - `SkillKind.Fold` and `FoldSpell`: about a second after casting, he stands at the cursor, but only on ground he could walk to.
  - Cost: 90 mana, 6 s cooldown, 22 m range. Its book is `item_book_skill_c9_fold`.
  - **Not play-tested yet.**
- **The opening** (`HomecomingScenes.cs`):
  - "The Fourth Villain": the council names him publicly and has a plan for the Traveller.
  - "The News Goes Round": the montage through Vellmark, the crossroads with Maren, Emberfall (Bram and Wren), the Saltreach lighthouse and Sunwell rebuilt.
  - It plays once, on the first arrival in the meadows. Both scenes are on the gallery's Chapter IX page.
- **The Westlands** (`WildwoodBuilder.Westlands.cs`, menu "Ashvale/Chapter 9/Build Westlands (scene)"): Chapter VII's systems in chapter-9 mode (`WildwoodManager.chapter = 9`), with five regions:
  1. **The Western Meadows:** the cart road, a wardens' post with a poster, volunteers, refugees and their camp.
  2. **The Empty Farmsteads:** three abandoned farms with fields, wells and carts. The exit leads to `AshvaleRuins`; until that scene exists, a message says so.
  3. **The Ashwood:** dense, with army sweeps.
  4. **The Long River:** a wide wadeable river across the region, and a bridge held by soldiers.
  5. **The Lake Shore:** a lake to the east. The exit leads home (Homestead, `ch9_home`).
- **Hunters, level 80–90** (`Data/Enemies/Westlands`):
  - Chapter VII's kinds ×2.1 HP and ×1.9 damage. The road warden is 500/53.
  - New `HunterKind`s (appended): Soldier 560/55, ArmyArcher 300/46, BattleMage 380/60 (fire).
  - `SearchParties.PartyNine`/`ExitWatchNine`: wardens and volunteers to Ashvale; army squads, trackers with hounds and bounty hunters in the flight.
  - The animals use Chapter VIII's numbers.
  - **The army uses stand-in looks** (V5_guard, V5_warrior_m, V5_mage_m) until step 15's models.
- **Region-5 guards:** Chapter VII's region 5 is the hamlet, but in IX it is the lake shore. ForestSounds, the weather and the music now check `WildwoodStory.Ch9`. The music reuses the Wildwood's tracks until step 14.
- **Checked in play** (slot 4, saves byte-identical, `seen_cutscenes.json` restored):
  - The council and the montage play.
  - The NavMesh runs from start to exit in all five regions.
  - The regions use the `c9_` definitions.
  - The flight pins five stars.
  - Wading the river at 23:00 sets `ch9_lost_them` and unpins the stars.
- **Fixed after the test:**
  - The farmsteads' wardens and the refugees started right beside the hero's start, so the stars rose at once. They now start mid-road.
  - Vellmark and the lighthouse shots were re-framed; the blocky stand-in villagers became V5_commoner models.
- EditMode **244/244** (new: `SearchParties_ChapterNine_WardensWestThenTheArmyInTheFlight`). The Title scene is open.
- **Still to do for IX:**
  - the title backdrop;
  - `AshvaleRuins` with her, the Hollow revisit and the Traveller boss;
  - the betrayal and the assault, her fight;
  - the Traveller as a companion in the flight;
  - home as the base;
  - music, models, balance and a full run-through.

## 2026-10-30: Chapter IX: damaged Ashvale, the Hollow again, the Traveller
- **Ashvale in ruins** (`HomecomingBuilder.Ruins.cs`, menu "Ashvale/Chapter 9/Build Ashvale in ruins (scene)"): `Scenes/Chapter9 Ashvale/AshvaleRuins.unity` is built from a copy of Chapter I's Town scene.
  - **Damage:**
    - nobody lives there: no residents, spots or trade;
    - the house name signs are hidden, and the market stalls knocked over;
    - four buildings have fallen in (House 1, House 3, Hobb's Barn, General Trader): wall stumps, burnt beams, rubble, ash, smoke (`RuinSmoke`);
    - the standing buildings are scorched.
  - **Supplies:** four "left behind" crates (`HutStash`, ids `c9_ashvale_*`) with food, water, potions and torches.
  - **The Hollow's mouth:** half buried. It opens on `ch9_down_hollow`.
  - **The south gate** shows a message only.
- **`AshvaleRuins`** (the scene's manager):
  - places the hero for each arrival (`ch9_from_road`, `dungeon_path`, a load); hunger and thirst are on;
  - she stands at the Hollow (`npc_c9_elin`/`npc_c9_lira`, by the save's romance) until the betrayal;
  - story saves: on arrival, and after she sends him down.
  - Music: Ashvale's own tune, no voices.
- **Scenes** (`AshvaleAgainScenes.cs`, all in the gallery):
  - "Ashvale Again": the arrival, the camera over the fallen houses;
  - "At the Hollow's Mouth": meeting her; she sends him down. Her quest `q_ch9_below` starts.
  - "The One Who Digs": the Traveller's intro;
  - "The Medallion": at 30 % of his HP lost, the medallion falls and Vaelor knows his mother's medallion from Wren.
- **The Hollow in IX** (`DungeonManager.Ninth.cs`):
  - the same five floors from Chapter I's seed, everything there again (the state starts over once: `ch9_hollow_fresh`);
  - Chapter I's monsters as `c9_*`: ×3.5 HP, ×2.8 damage, ×3 XP (e.g. rat 112, captain 630, golem 1820);
  - on floors 1–4: the hero's memory lines, and the Traveller's cold camp with a note (`HollowTrace`);
  - floor 5: the collapsed hall (rubble, lights, no webs);
  - up: to AshvaleRuins. A death in the dungeon leads back there too.
- **The Traveller** (`TravellerFight` + `TravellerSkills`; `c9_traveller` has 4,000 HP and fire bolts):
  - **fire geysers:** 5 circles, 2 s, 420 damage;
  - **"Closer!":** pulls the hero into a circle at 1.15 s;
  - **the shield:** 16,000 for 10 s, shown on the boss bar;
  - **teleport:** 1 s.
  - **The medallion** falls at 70 % of his HP: Vaelor (`npc_c9_vaelor`, Aldric's look) then stands there to talk.
  - **Dying in his fight:** back at the arena's mouth, "Prepare yourself", a 60-second countdown, the fight again.
- **Vaelor's talk** (`dlg_c9_vaelor`):
  - what he's digging for, Aldric, his apprentice (her medallion hint), the posters;
  - then he teaches **Fold the Air**: the book is given and `ch9_talked_vaelor` is set.
  - The dialogue window shows three answers at most, so each question disappears once asked.
- **Dialogue text** now accepts `{love}` (Elin or Lira).
- **The new tier for levels 80–90** (`HomecomingBuilder.Hollow.cs`, menu "Ashvale/Chapter 9/Build the Hollow (data)"):
  - Runeblade of the Deep, Mossfang, Bone Golem Maul, Rootheart Staff;
  - the Deepguard helm, hauberk, gauntlets and boots; the Rootweave Robe.
  - They appear in the `c9` loot and the chests (`Loot_c9_Chest`, `Loot_c9_ChestRich`).
  - Stand-in icons and no held models yet (step 15).
- **Checked in play** (slot 4, level 90, saves byte-identical, `seen_cutscenes.json` restored):
  - the road arrival, the meeting, her quest and save;
  - floor 1's `c9` monsters and its camp;
  - floor 5: the intro, the geysers, the shield on the bar, "Prepare yourself" after dying, the medallion at 30 %;
  - Vaelor's whole talk gives the book;
  - the way up returns to the ruins with her there.
  - Fixes after the test: the meeting's camera (side two-shots), the hall lit from the front, no webs, the intro's camera.
- EditMode **246/246** (new: `HomecomingTests`). The Title scene is open.
- **Not yet:**
  - the betrayal and the assault (step 7), her fight (8), the Traveller as a companion in the flight;
  - home as the base (10), the title backdrop, music, models;
  - the fight's balance with real gear (the test hero had starter gear: the geysers hurt a lot when you stand still).

## 2026-10-30: Chapter IX: the betrayal, the assault, her fight, into the flight
- **The flow** (`AshvaleRuins`): back up from the Hollow with Vaelor (`VaelorCompanion` joins).
  1. "Thank You, Hero" (the betrayal; `ch9_betrayed`);
  2. the assault (`AshvaleAssault`; `ch9_broke_out`);
  3. "She Stands in the Way", then her fight (`HerFight`);
  4. "Vane Sees Everything" (`ch9_her_dead`);
  5. "The Invitation" (`ch9_invited`, quest `q_ch9_escape`): to the Westlands (`ch9_flight`, region 3, five stars), with Vaelor beside him in regions 3–5.
  - Each step resumes where it was after a load. No saving during the assault or her fight; the last save is Vaelor's talk.
- **The assault** (`AshvaleAssault`):
  - 100 men come in squads (3 soldiers in front, 2 archers behind, a mage on a flank every second squad) by the way in farthest from the hero, at most 22 alive at once;
  - the boss bar shows the count down;
  - the commander (`c9_commander`, 3,500 HP, Captain rally aura) holds the south gate with 3 guards;
  - with him dead, enemy damage ×0.85 ("no clear orders");
  - with him dead and 60 down, the far ones fall back and leave and the near ones fight on; when none are left, her scene.
  - Dying: back at the Hollow's mouth, everything again in 3 s.
- **`BattleMageSkills`** (friendly fire):
  - a fireball (3 m, 1.3 s) only when no army soldier is within 4.5 m of the hero; otherwise they heal their worst-hurt (25 %).
  - The fireball hurts everyone: the hero, Vaelor, their own men.
- **`CommanderSkills`:** leap and slam (stun 1.2 s), a horn (heals his men 20 %), a shield wall (6 s; nothing from in front gets through).
- **`BurningHouse`** (on every standing building in the ruins):
  - a fireball on a house sets it alight for 50 s: flames, light, crackling, smoke;
  - it hurts everyone in or against it (28 per 0.5 s), then the house stands charred.
- **Her fight** (`c9_her_elin` / `c9_her_lira`, 6,000 HP, holy bolts; `HerSkills`):
  - a light blast;
  - from 40 % of her HP lost: chain magic — golden chains along the ground (root 2.6 s), a chain lash, a 2,500 light shield.
  - Dying: her scene and her fight again.
- **`VaelorCompanion`:**
  - follows; fire bolts (95, every 1.3 s); a geyser every 11 s under a knot of enemies (260);
  - he can't die: down 5 s, then up at half HP; the army doesn't aim at him, but fire hurts him.
- **Found in passing and fixed:** the save check refused every save once `chapter7_done` was set. That would have blocked all of Chapter VIII and IX. Now it applies only until the next chapter starts (the same for `chapter8_done`).
- **The gallery:** 4 new scenes.
- **Checked in play** (slot 4, level 90, saves byte-identical, `seen_cutscenes.json` restored):
  - the betrayal, the assault running (squads, the commander's horn), death → the assault restarts;
  - the commander dead + 60 → the retreat → her scene → her fight, chain magic at 40 %;
  - her death → the invitation → the Westlands region 3 at five stars with Vaelor.
  - Also: a fireball on the inn sets it burning and the flames hurt.
  - Fixed after the test: two cameras that were too close.
- **Not checked:** the balance of a whole assault fought by hand (only forced through), the mages' fireball timing in a real fight, Vaelor's fighting in the flight.
- EditMode **248/248**. The Title scene is open.

## 2026-10-30: Chapter IX people models (army, her battle-mage look); awaiting the user's approval
- **`Blender/tools/ch9_people.py`** (on ch7_people.py's tools, run headless with `Blender/Nyx.blend`). The sheet is `Blender/previews/ch9_people.png`.
  - `c9_soldier` (warrior_m): a white surcoat with a gold hem, and Vane's eye in a ring on the breast.
  - `c9_army_archer` (rogue_f): the same surcoat, a longbow and a quiver.
  - `c9_battle_mage` (mage_m): a long white robe, a white-and-gold collar, the eye.
  - `c9_commander` (warrior_m): the surcoat, a long gold cape, a white plume.
  - `c9_elin_mage` / `c9_lira_mage` (Chapter I's Elin / Lira): the basket, scarf or ledger dropped; white over the palette, a long white cape, golden chains of light on both forearms, the eye at the throat.
- **Exported** to `Art/Chapter5/V_c9_*.fbx` + `Textures/vm_c9_*.png`. The `.fbm` folders Blender wrote were removed.
- **Prefabs:** `Prefabs/Resources/Visuals/V5_c9_*` (menu "Ashvale/Chapter 9/Build Chapter IX people").
- **In use:**
  - the Westlands' army definitions;
  - the commander and her fight;
  - the betrayal scene's soldiers;
  - "She Stands in the Way": the girl swaps to the battle-mage model when she throws off her cloak; her death scene uses it too.
- **Still in step 15:** the ruin pieces, the base's props, held models and icons for the 80–90 tier.

## 2026-10-30: Chapter IX: home as the base, the table talk, the lessons, the end
- **The homestead in a Chapter IX save:** `HomesteadManager` hands the scene to `Homecoming.HomeBase` (Chapter 0's tutorial stays out).
  - Arrival `ch9_home`, at the road. `ch9_reached_home` completes `q_ch9_escape`. Saved on arrival.
  - The dressing: `Blender/tools/base_props.py` → `Art/Resources/HomeBase/HB_*`.
    - a map spread on the kitchen table, with a candle light;
    - a map board with letters and red string on the wall;
    - crates inside and in the yard, sacks by the fence, someone's bedroll on his bed.
  - Ezra (`npc_c9_ezra`), Nyx (`npc_c9_nyx`) and Vaelor at the table. Ezra and Nyx have short talks.
- **Scenes** (in the gallery):
  - "Home, Sweet Base": sacks on his fence; "you'll know where the good cups are"; "sit down, we can talk".
  - "Feet on the Table": Ezra leaning back, Nyx's eyes in the dark corner, "Hello, farm boy".
  - "The Horizon": all four out through the gate, Vaelor's circle, the white light, the empty road.
- **The table talk** (`UI.TableTalkWindow`, a new window; lines in `Homecoming.TableTalk`):
  - topics: who the revolutionaries are, the government, how Ezra and Nyx were caught;
  - "What happens now?" opens after the first two; "I'm with you." closes it, sets `ch9_table_talk` and starts `q_ch9_training`.
  - Each topic is a flag, so a load resumes. The talk can be reopened through Vaelor ("Sit with them.").
- **Vaelor's lessons** (`VaelorLessons`; picked through his talk). The hero can't drop below 1 HP; a failed lesson starts over; each pass saves.
  - **The fold course:** 5 marks round the homestead, in order. The clock is 72 % of the running time along the NavMesh, so the hero has to fold. It needs Fold the Air learned.
  - **The duel:** Vaelor (`c9_vaelor_duel`, 4,000 HP, his geysers, shield and blinks) on the road; the hero wins at half his HP.
  - **Focus:** a 6 m ring between the fire pit and the pond, 45 s, 5 illusions (`c9_illusion`, the ghost's look). Their blows drain mana instead of HP. Fail if mana drops under 3 % or he steps out.
  - After all three: "Let's go" → "The Horizon" → `ch9_teleported`, `chapter9_done`, `SaveAtChapterEnd`, the Chapter IX card (text corrected).
- **The title for a Chapter IX save:** AshvaleRuins as the backdrop in the evening, the camera circling the square and the fallen houses; Ashvale's night tune.
  - The title menu's chapter line now knows VII, VIII and IX. Before this, VII and VIII showed "Chapter I".
- **Checked in play** (slot 4, saves byte-identical, `seen_cutscenes.json` restored, the remembered slot back to 1):
  - the arrival, the table scene, all six topics of the talk to the training quest;
  - the duel won at half; focus failing when he steps out;
  - the course: all 5 marks reachable, passed;
  - set off → the horizon → the card; the title backdrop with the Chapter IX save.
- **Not checked:** the lessons played by hand (the course's clock, the focus balance at level 90: about 2,000 mana against 27 per illusion hit).
- EditMode **250/250**. The Title scene is open.

## 2026-10-30: Chapter IX models: Ashvale's ruin pieces, the 80–90 weapons and their icons
- **`Blender/tools/ruin_pieces.py`** → `Art/Props/Ashvale/Ruins/`:
  - `AVR_WallStump` / `AVR_WallStumpLow`: 2 m runs of stone wall broken off ragged, soot on the top blocks, fallen blocks at the foot;
  - `AVR_BurntBeam`: a charred beam with a splintered end;
  - `AVR_Rubble`: a heap of blocks, roof tiles and a snapped plank;
  - `AVR_CharredPost`: a burnt corner post with a crossbeam stub.
  - `HomecomingBuilder.Ruins` now builds the fallen houses from them, with colliders, instead of cut-down town walls and forest logs.
- **`Blender/tools/ch9_weapons.py`** (`Blender/Ch9_Weapons.blend`). Held models are in `Art/Resources/HeldWeapons/item_c9_*.fbx` and picked up by `HeldGear` by item id.
  - Runeblade of the Deep (glowing blue runes), Mossfang (a curved tooth, moss in its groove), Bone Golem Maul, Rootheart Staff (a green crystal in root tendrils; a green light in the hand).
  - `HeldGear`: the knife held at 70°, the maul at 30°.
- **Icons:** `icons()` renders each weapon as the game's white silhouette with a dark outline (128 px) → `Art/Resources/Icons/item_c9_*.png`. The data builder imports them as sprites and the four items use them.
  - The Deepguard armour and the Rootweave Robe keep the existing armour icons (no worn models for this tier).
- Previews: `Blender/previews/ruin_pieces.png`, `ch9_weapons.png`. The ruins, and the weapons in the hand, were checked in Unity.
- EditMode **250/250**. The Title scene is open.

## 2026-10-30: Chapter IX music, balance, review sheets
- **Music** (`SynthClips`, appended `MusicKind`s):
  - `AshvaleRuined`: Ashvale's day tune in C minor at half the pace, for the ruined town and the Chapter IX title.
  - `Assault`: drums under a hard minor line, for the assault, the Traveller and her fight.
  - Both rendered with real instruments (`Tools/render_music.py`, FluidSynth + FluidR3Mono as before): `AshvaleRuined` with strings and a warm pad under an oboe; `Assault` with strings and brass, taiko on the beats, a trumpet lead. Written to `Resources/Audio/Music/AshvaleRuined|Assault/`.
  - The rest by reuse, as the design asked:
    - the roads: the Wildwood's layers by the stars (calm at 0, the hunt at 5 in the flight);
    - the Hollow: Chapter I's cave music;
    - the homestead camp: Chapter 0's.
- **Balance, measured at level 90 with the Greyspine broadsword:**
  - **The Traveller** (the hero standing still, hitting him): after 28 s he had lost 680 of the 1,200 the medallion needs, and the hero was down to 13 %. Too punishing. Now:
    - a geyser is ×4.5 his bolt (was ×6), `TravellerSkills.GeyserShare`;
    - his bolts are 60 (were 70);
    - he blinks away every 6 s when you're close (was 4).
  - **Her** (with Vaelor fighting too): she would have fallen in about 35 s and hardly hurt the hero. Now 9,000 HP and 85 damage (were 6,000 / 70).
  - The commander and the assault as a whole were not measured by hand.
- **Review sheets rebuilt** ("Ashvale/Build Review Sheets", `Docs/Ashvale/Sheets/`). Now included:
  - every `c9_*` enemy (the army, the Hollow's monsters, the Traveller, her, the duel's Vaelor, the illusions);
  - the Chapter IX people (Vaelor, Ezra and Nyx at the base, Elin/Lira) and the Deepguard/Rootweave gear on the hero;
  - in models.html: the ruin pieces (AVR_*), the base's props (HB_*) and the four weapons.
- **Chapter IX is complete as built.** Not done: a single full run-through by hand (3–4 h). The pieces were play-tested section by section, mostly forced through.
- EditMode **250/250**. The Title scene is open.

## 2026-10-30: Chapter IX checks: Fold the Air, the assault, the Hollow
- **Fold the Air, play-tested:**
  - learnt and put on Q; cast 15 m ahead in the ruined square, and about 1 s later the hero stood 15.7 m on, mana spent;
  - a spot past the town wall is refused ("The air won't fold to there...") at no cost.
  - Its cost is now **300 mana** (was 90, only 4 % of a level-90 hero's 2,089; the design says it drinks a lot).
- **The assault, measured** (level 90, the broadsword, the nearest soldier as target, the hero kept at 1 HP):
  - **As built:** about 115 damage a second at the hero from ~20 at once, one kill in 13 s. Hopeless.
  - **Now:**
    - at most **10 alive** (was 22), a squad every **5 s** (was 3);
    - each squad: 3 soldiers, **1 archer** (was 2), a mage **every third** squad (was every second);
    - the army's blows **×0.45** while the commander lives and **×0.35** after (was 1 and 0.85; `AshvaleAssault.Ordered`/`Broken`);
    - soldier 380 HP, army archer 240, battle mage 300 (were 560/300/380; the flight's squads share these).
  - **Result:** the sword alone, no spells or potions, about 45 HP a second lost (70 when crowded), a kill every 6–7 s. Hard; a player using area spells, potions, Vaelor and the houses should break them in about 5–6 minutes. Worth checking in the user's own play-through.
- **The Hollow, floor 3:** a pack of 3 takes about 50 HP a second; a skeleton warrior (217) falls in two swings; the ghost ignores the sword (as in Chapter I: it needs magic). Left as it is.
- EditMode **250/250**. The Title scene is open; saves byte-identical, the remembered slot 1.

## 2026-10-30: Chapter IX checks: the opening montage, the flight
- **The montage re-watched** (all five places):
  - Vellmark: the crier by the poster, the townsfolk listening, framed well now.
  - **The crossroads:** the shot of Maren was from behind her head. She now turns toward the camera with the notice.
  - Emberfall: fine.
  - The lighthouse: framed well now (the tower behind them, the sea).
  - **Sunwell:** its villagers wore Ashvale's clothes. They now wear the desert robes and head-wraps (`DesertPeople`), as Chapter II's people do.
- **The flight checked** (Westlands region 3 straight from the invitation, level 90, the broadsword):
  - five stars pinned; the army's squads, trackers and hounds; Vaelor follows and fights (a hound and two others down in the first ~20 s).
  - At full strength a squad of 4–5 took about 65 HP a second from the hero (dead in under 30 s), with three regions of it ahead.
  - Now `WildwoodManager.FlightDamage` = **×0.6** on the enemies' blows while the five stars are pinned. It ends with the river by night, on leaving the scene and outside the flight.
- **Not checked:** the road wardens of regions 1–2 against level 90 (Chapter VII's hunters ×2.1 HP / ×1.9 damage, the same scaling as Chapter VIII's beasts).
- EditMode **250/250**. The Title scene is open; saves byte-identical, the remembered slot 1.
- **Road wardens checked** (region 1, level 90, the broadsword): a warden (500 HP) falls in about 8 s and costs the hero ~170 HP. The fight raised the stars to 2. On the road the danger is the search that follows, as in Chapter VII. Left as it is.
- **Montage, re-watched:**
  - Sunwell's people in head-wraps and robes, confirmed.
  - Maren's shot was still unreadable: the camera was 2.6 m from her with a narrow lens, so her head filled the frame. Now a wider shot from about 4.5 m, low on her and the notice. (Not re-watched after this last change.)
- EditMode **250/250**. The Title scene is open; saves byte-identical, the remembered slot 1.

## 2026-10-30: older open items, review sheets
- **Review sheets:** `ReviewSheetsRunner` now also captures the Chapter VII, VIII and IX ending cards (`ui/ending7-9.jpg`) and the table talk window (`ui/table_talk.jpg`, `ui/table_talk_line.jpg`). The sheets were rebuilt; models.html already had all of IX's models.
- **Closed old items:**
  - The Pit's music gets quieter the deeper you go: already done (`AudioDirector.SceneMusicGain`, set by `Pit.PitScenes`).
  - The coast rain after the Chapter VII refactor: `RainParticles` has the same numbers as the old `CoastWeather.EnsureParticles`, line for line.
  - The marsh fog was checked in play (test slot 4): region 3 gets grey-green fog (StormFog 0.75, overcast 0.5, fog end about 56 m).
- **Still open (needs the user):**
  - Steam achievements for Chapters VIII and IX (names, and adding them on Steamworks).
  - The sight cones were never checked on a real screen.
- User saves byte-identical; the test slot was deleted; the slot is 1.

## 2026-10-30: Steam achievements for Chapters VIII and IX
- The user chose the names; all are hidden until earned, like VI and VII. Ten new entries in `Platform/Achievements.cs`:
  - **Chapter VIII:**
    - `ACH_PACKED` "Packed for the Peak" (`ch8_manifest_done`)
    - `ACH_EMBERFALL` "Emberfall" (`ch8_reached_emberfall`)
    - `ACH_SILENT_MINE` "The Silent Mine" (`ch8_mine_cleared`)
    - `ACH_GOLEM_KEPT` "What the Golem Kept" (`ch8_medallion_brought`)
    - `ACH_CHAPTER_8` "The Greyspine" (`chapter8_done`)
  - **Chapter IX:**
    - `ACH_RECOGNISED` "Recognised" (`ch9_medallion_fell`)
    - `ACH_BROKE_THROUGH` "Broke Through" (`ch9_broke_out`)
    - `ACH_LOST_AT_RIVER` "Lost Them at the River" (`ch9_lost_them`)
    - `ACH_VAELORS_PUPIL` "Vaelor's Pupil" (a new flag `ch9_trained_all`, set by `HomeBase.Passed` with the third lesson)
    - `ACH_CHAPTER_9` "Ashvale Again" (`chapter9_done`)
  - Her death at the gate deliberately has no achievement.
- **Icons:** `Blender/tools/achievement_icons.py` has new enamels (8: Greyspine ice slate; 10: Chapter IX ash and ember) and these new pieces:
  - an `amulet` symbol (Vaelor's medallion with its chain broken)
  - a `bowlfire` extra (flames in Emberfall's brazier)
  - Rendered to `Blender/previews/achievements/` (`sheet_ch8_9.png`). **Approved by the user**; exported with `export_steam()` to `Steam/AchievementIcons` (earned and `_locked` JPGs, 256 px).
- **The user still has to** create the ten achievements on Steamworks with the same API names.
- EditMode **250/250**.

## 2026-10-30: balance with real Chapter IX gear; potions by share of max
- **Measured** (level 90, the Runeblade and the full Deepguard set: hit 79 against the broadsword's 59, armour 24 = −32 % physical damage; slot 4, the same driver as before):
  - **The assault:** about 50 HP a second lost with 8 soldiers around him (most of it physical; the mages' fire is small). A soldier (380 HP, 16 armour) falls in about 3.5 s of swinging.
  - **The flight** (region 3, ×0.6 while pinned, with Vaelor): a squad of about 9 went down for 283 HP. Fine.
  - **The real problem was healing:** at level 90 it didn't grow with the hero. The health potion gave 40 HP (of 1,811), the regen draught 60, natural regeneration 3.6 a second. Only Life Drain and Mending Rain (× spell power) scale.
- **Fixed (the user chose "potions by % of max HP"):**
  - `ItemDefinition.restoreHealthShare` / `restoreManaShare` (new fields) and `HealthFor` / `ManaFor`: a potion restores the larger of its flat amount and its share of the max.
  - Used by `HeroInventory.ConsumeCore` (instant and over time) and shown in `ItemTooltip` for the current hero.
  - Shares set: minor health potion **15 %**, minor mana potion **15 %**, regen draught **20 %** over 10 s.
  - Results: level 1 = 40 HP (as before), level 10 = 44, level 25 = 86, level 90 = 272 (draught 362, mana potion 313).
  - Food and other items are unchanged. Old saves are unaffected (item ids are unchanged).
- Checked in play: a level-90 hero at 500 HP drinks a potion and has 772.
- New test `Potions_HealTheLargerOfFlatAndShare`; EditMode **251/251**. Saves byte-identical; slot 1; Title open.
- **Pitfall for probes:** destroying a meter object while its `Damaged` lambda is still subscribed throws inside the event and stops later handlers. Guard the lambda (`if (meter == null) return;`) and never destroy it mid-test.

## 2026-10-30: release build check
- `Ashvale/Build/Windows Release` → `Builds/Windows/Ashvale.exe`: **23 scenes, 1,127 MB, 3.7 min**, no build errors. All story scenes are in Build Settings, including Westlands and AshvaleRuins.
- Launched three times, up to the title only (no clicks; saves byte-identical after; the process was killed, so nothing was saved on quit). It shows the save's chapter (Chapter IV · The Galleon, level 44). `Player.log` has no errors (only "[Steam] Not running through Steam").
- **Colours inverted under DirectX 12 (fixed below).** With Unity 6's default (automatic, D3D12) the whole picture, UI included, came out as a negative: gold text blue, the dark panel pale, the night sea sand-coloured. This showed in two kinds of screenshot. With `-force-d3d11` it is correct.
  - Nothing in the project inverts colours (`SanityScreen` only darkens, warps and blurs). The 10-28 build was correct on D3D12 on the same PC.
  - The Windows Magnifier was running (full-screen mode, 100 %) and is the main suspect.
  - **Fixed (the user chose "make DX11 default"):** Player Settings → Windows graphics APIs are no longer automatic. **Direct3D 11 first, Direct3D 12 as fallback** (`ProjectSettings.asset`).
  - Rebuilt (23 scenes, 1,127 MB, 1.4 min) and launched with no flags: Direct3D 11.0, correct colours, the log clean, saves byte-identical. The Magnifier was left as it was.
- `Builds/Windows/Ashvale_BurstDebugInformation_DoNotShip` must not be uploaded to Steam.

## 2026-10-30: smoke test of every story scene (1 fix)
- **The test:** in the editor (slot 4, the hero invulnerable after the first scenes), each story scene was loaded in turn at its chapter's arrival, cutscenes skipped, about 8 s each, catching every error and exception.
  - Scenes: Homestead, Town, Dungeon, Desert, Coast, Voyage, GhostShip, ShipHold, Vellmark, Pit, Wildwood, Greyspine, Westlands, AshvaleRuins.
  - Only the Pit had errors.
- **Fixed: Pit cutscenes threw "Collection was modified"** (`PitScene.Start`, `PitCutscenes.cs`).
  - The loop that holds the creatures still switched each one off, and switching an enemy off removes it from `EnemyAI.All`. So the loop broke after the first creature, and the rest kept moving through the scene.
  - It now loops over a copy. Checked: the arrival scene holds all 3 creatures, no errors.
  - The other 23 loops over `EnemyAI.All` were checked: none switches an enemy off inside the loop (`Destroy` is deferred, so it's safe).
- **Not a bug:** dying on the Coast after a bare travel from the Desert woke the hero in Sunwell. That's the Chapter II checkpoint; in real play `BeginChapter3` clears it.
- EditMode **251/251**. Saves byte-identical; slot 1; Title open.

## 2026-10-30 · Chapters XI–XII planning: the Capital's island map (approved)
- Story change (world-story rows X–XII): X = the Revolutionary Camp; XI = the assault part one (infiltration and taking positions through three walls, each better guarded with stronger enemies); XII = the governors, their lieutenants, and the final fight with the true ruler, a woman (Aurelian Vane is a puppet).
- **Approved by the user:** the hand-drawn island map `Docs/Ashvale/Maps/capital_island_map.png` (+ `.svg`; drawn by `Maps/capital_map.py`, stdlib Python, rendered with headless Chrome). It is drawn so the game can use it as its in-game map.
  - An island about 600 m across (smaller than Vellmark) in a lake, reachable only by boat (the Ferry Landing → the harbour, the Barge Quay → the Supply Gate).
  - Ring I, the city (the Harbour Wall; Water Gate S, Supply Gate E): Market Square, Temple of the Dawn, Warehouses, Fish Market, Harbour, four districts.
  - Ring II, the garrison (the Iron Wall; Iron Gate S): Barracks, Mage Towers, Arsenal, Kennels, Prison, Drill Yard, Stables.
  - Ring III, the gardens (the Golden Wall; Golden Gate S): Hedge Maze, Fountains, Chapel, an avenue to the Keep.
  - Patrols and guard posts get denser towards the centre.
  - Names are placeholders (The Capital, the Crown Mere, the districts).
- **Approved:** the keep's floors, from the bottom:
  - cisterns and canals
  - the great hall
  - floor 1, the war governor
  - floor 2, the treasury and law governor
  - floor 3, the magic governor
  - the throne hall
- **Proposed lieutenants:** champion knight, inquisitor, battle-mage.
- **Still to plan:** Chapter X (the camp), the enemies of each ring, and the design doc. The build happens in the other session once the user says planning is done.

## 2026-10-30: compiler warnings cleaned up
- **The build's warnings:**
  - `KeyBindings`: obsolete `Key.IMESelected` (still skipped while rebinding, inside `#pragma warning disable CS0618`).
  - Unused fields removed: `MapWindow.mapScale`, `AudioDirector.musicTarget`, `BossBar.shownPhase`.
- **The full compile's warnings:**
  - `PlacedLight.light` hid `Component.light`; renamed to `lamp` (private, not serialized).
  - `TempleStairsPass` no longer sets the obsolete `NavigationStatic`; the NavMeshSurface collects by layer.
  - `VellmarkBuilder`: an unused `placed` variable removed.
- The project now compiles with no warnings; EditMode **251/251**.
- **2026-10-30, the Keep's sketches (approved by the user):** `Maps/Keep/plan_0..5_*.png` (floor plans) and `view_0..5_*.png` (eye-level ink views), drawn by `Maps/keep_plans.py` and `Maps/keep_views.py` (shared helpers in `Maps/sketch_kit.py`). The levels, from the bottom:
  - the cisterns: a quiet way in through the lake inlet
  - the Great Hall: the Great Doors, or up from the Kitchens
  - the War floor: the Champion Knight in the Hall of Banners, the War Governor at the council table
  - the Law floor: the Inquisitor in Interrogation, the Archives' maze, the governor in the Courtroom, an optional Vault behind a secret door
  - the Magic floor: the Battle-Mage in the Crystal Chamber, the governor in the Observatory
  - the Throne Hall: Aurelian Vane, then the true ruler from the Sanctum behind the throne
- **2026-10-30, Chapter X planned with the user:** `ashvale-chapter10-design.md`.
  - **The camp:** a jungle camp about 1 km up in the trees, led by Bram Coldwater, with the Three and eight rebels.
  - **The planning, played:**
    - 3 phases, about 10 errands;
    - Vaelor's Ember quest (an upgrade for those who already have Ember);
    - spars with the Three (whoever loses 50 % HP first);
    - the plans table, a book of the `Maps/` sheets.
  - **The end:** the night of the fire, then a hard 2–3 min fall, then a river.
  - **Also decided:** the governors' and lieutenants' names; the government scene goes before Chapter IX's teleport.
  - **Not built yet.**

## 2026-10-30: Chapter X build started (step 0, the frame, the canopy scene)
- **The build plan:** `Docs/Ashvale/ashvale-chapter10-build-plan.md`, **approved by the user**. Also answered: the spider and the bat reuse Chapter I's and VI's models; Aldren's note can be opened (at a cost); the Blender models get one batched approval at the end (stand-ins until then).
- **Step 0, Chapter IX's War Council** (`Cinematics/WarCouncilScene.cs`, set in `KeepWarSet.cs`):
  - Stroud, Graive, Mire, a messenger and the silent woman's silhouette at the Keep's War floor table (stand-in looks: `V5_c9_commander`, `V5_official`, `V5_c9_battle_mage`, `V5_messenger`, `V5_noble_f` in shadow; the set uses `Resources/Keep/KW_*` once modelled).
  - Plays from `HomeBase.SetOff` before "The Horizon" (flag `ch10_war_council_seen`); a save that ended IX first sees it at Chapter X's start. In the gallery's Chapter IX page. Checked in the gallery (cameras reframed twice; `cs.SpeakersKeepFacing` so nobody turns to the absent hero).
- **The frame:** `Canopy/CanopyStory.cs` (all ids), `GameSession.BeginChapter10`, `CanopyScene = "Canopy"`; the IX card's Continue goes to X; a save at IX's end shows the IX card again on load; saving is blocked between IX's end and X's start and after X's end; the title knows Chapter X (`TitleScene.SaveInChapter10`, the subtitle, the save list).
- **The scene** (menu "Ashvale/Chapter 10/Build Canopy (scene)", `Editor/CanopyBuilder.cs`, layout in `Canopy/CanopyMap.cs`): six camp trees with decks at y 1000, 8 rope bridges (`BridgeSway`: they roll with the wind and slow the hero to ×0.65 in a gale, via `Hero` speed), the lookout at 1026 by a ladder, the rope lift to the middle branches (958), the dark storeroom (`DarkRoom`), the deep band (914) down a vine ladder, 70 far trees and the floor 1 km down. Stand-in shapes (art rule: replaced by the Blender kit).
  - `LinkJumper` crosses the links by name: "Jump" (an arc over a branch gap, can't miss), "Ladder", "Lift".
  - `CanopyManager`: arrival, story saves, the camera's far plane 2,600 m, the light falling with depth (`DayNightLighting.Underground` from `CanopyMap.Shade`).
  - `CanopyWeather`: six-hour blocks of rain (up to very heavy) and wind from the seed; no fog; `ForceStorm` for the fire night. The audio director plays the rain over the forest there (music is a stand-in until the music step).
  - `CanopyBuilder.CheckReach()`: every camp deck, the lookout, the lift foot, the storeroom, the ape/boar/bat trees, the Hollow middle and deep: all reachable.
- Checked in play (slot 4): the scene loads, the hero stands on the Command deck. Saves byte-identical (the gallery run had marked `seen_cutscenes.json`; restored from the backup).
- EditMode **251/251**.
- **Next:** people and routines, services, the plans book; the errands; Ember; creatures; spars; the fire night and the fall; cutscenes; the Blender batch; music, title backdrop, achievements; balance and the full run.

## 2026-10-30: Chapter X, the camp played end to end (stand-in looks)
- **People** (`Editor/CanopyBuilder.People.cs`, menu "Ashvale/Chapter 10/Build data"; the scene builder runs it too): Bram, the Three, Garrick, Dora, Aldren, Fenn, Merrow, Kip, Tomas, Agna (`npc_c10_*`), each with a routine on the day clock (spots in `CanopyBuilder.Camp.cs`), lines and stories (Claude's, for the user to correct). Stand-in looks from existing models until the Blender batch.
- **The errands** (`Canopy/CanopyErrands.cs`): 11 quests `q_ch10_*` (all self hand-in), 3 phases.
  - Phase 1: meet everyone (`ch10_met_<name>`), Dora's five boar haunches, Aldren's sealed note to Merrow (it can be broken open from the bag: `ch10_note_opened`, Merrow notices, Aldren stays cold), Garrick ("You're Alive").
  - Phase 2: Fenn's resin (a pickup on the howler tree) and Tomas's rope; Agna's three bat wings → her charm; the news chain Aldren → Fenn → Vaelor → Bram; Vaelor's three glow-fungus (pickups in the deep band) → the Ember book → light the dark storeroom for 3 s.
  - Phase 3: Bram calls the council (before dusk the clock moves to 17:30) → "The Plan" (the plan pages shown over the scene) → the evening.
  - Each phase starts with a save.
- **Ember:** `item_book_skill_c10_ember` teaches the Pit's `skill_pit_ember`; read by someone who knows it, it sets `ch10_ember_upgraded` (`HeroEmber`: light 7 → 11 m, singe 2.2 → 3 m, mana ×0.6).
- **The plans table** (`PlansTable`, `UI/PlansBookWindow`): the 13 approved sheets, copied to `Art/Resources/Plans`.
- **Services:** Garrick's armoury (the IX tier; repairs and upgrades), Merrow's potions, Dora's kitchen, the hammock (sleep and save; on the night after the council it sleeps only until the horn).
- **Creatures** (`CanopyBuilder.Creatures.cs`, `Canopy/CanopyCreatures.cs`): climbing boar, tree viper, howler ape (throws), giant bird, giant bat (night), web spider (poison), giant moth; 9 dens that fill out of sight and stay emptied for the day. Stand-in models (the spider and bat reused, as the user chose).
- **Spars** (`Canopy/Spar.cs`): conditions per person and once a day; they walk to the ring, "Prepare yourself" 15 s, then a fight to 50 % on either side (`HealthFloor`); a win gives 2,500 XP and `ch10_spar_won_*`.
- **The fire night** (`Canopy/FireNight.cs`, `Cinematics/FireNightScenes.cs`): from 23:00 after the council: "The Night" (a forced storm dying down) → about a minute through the burning camp to the Training Tree (flames hurt 5 %/0.5 s, burning boards) → "The Tree Leans" (checkpoint `ch10_fall_started`, saved) → **the fall** (`Canopy/TreeFall.cs`): the lean with crates in lanes, then branches that glow for 1.2 s (time ×0.35) and must be clicked, ropes to grab and let go, debris rings, the low canopy (0.95 s windows), the river; the Three jump on their own; a miss or the fire = the fall starts over. → "The River" → `chapter10_done`, the Chapter X card ("to be continued in Chapter XI").
- **Gallery:** Chapter X's page (6 scenes) and the War Council on IX's page.
- **Checked in play** (slot 4, saves byte-identical after): one run from BeginChapter10 through every phase, the council, the fire night, the fall (test autopilot `TreeFall.AutoPlay`), the river and the card. Fixed after it: the dark storeroom (bounds check, fully dark inside), the plan pages over the scene, the fall lit by the fire (no depth shade), the river scene's light, the fall lengthened to about 2½ minutes.
- EditMode **257/257** (new `CanopyTests`).

## 2026-10-30: Chapter X models, first pass (awaiting the user's one batched approval; nothing exported)
- `Blender/tools/canopy_kit.py` (`Blender/CanopyKit.blend`): 29 canopy pieces (CK_*: trunk, crowns, branch, burnt branch, vines, glow-fungus, web, deck, rail, rope bridge, ladder, lift basket, huts, mess hall, lookout, brazier, thatch, plans table, hammock, kitchen fire, armoury rack, healer's shelf, boat hull, rope coil, resin pot, rain barrel, lantern) and 8 Keep War-floor pieces (KW_*). Sheets: `Blender/previews/forestkit_canopy_tree|camp|props|deck.png`, `forestkit_keep.png`. Export goes to `Art/Canopy` and `Art/Resources/Keep` (the War Council set picks KW_* up by itself).
- `Blender/tools/ch10_people.py` (on ch9_people.py, run with `Blender/Nyx.blend`): Dora, Aldren, Fenn, Merrow, Kip, Stroud, Graive, Mire, the silhouette. Sheet `Blender/previews/ch10_people.png`. Known: Merrow's veil doesn't show yet.
- `Blender/tools/ch10_animals.py` (`Blender/Ch10_Animals.blend`): HowlerApe, GiantMoth. Sheet `Blender/previews/ch10_animals.png`. The boar, viper, bird, bat and spider reuse existing models.
- Also fixed: the river scene (a burning tree line across the water, front light, reframed shots).

## 2026-10-30: Chapter X finished as built (models in, music, title, achievements)
- **Models approved by the user (one batch) and exported:** `Art/Canopy/CK_*` (29), `Art/Resources/Keep/KW_*` (8), people `Art/Chapter5/V_c10_*` → prefabs `V5_c10_*` (menu "Ashvale/Chapter 10/Build Chapter X people"), creatures `Creatures/HowlerApe`, `GiantMoth`.
  - `Editor/CanopyKitSetup.cs` makes the kit's materials from the scripts' colour tables (the FBX colours came in washed out) and remaps; the scene builder runs it.
  - `CanopyBuilder` lays the kit over its collider shapes (the shapes stay as colliders, hidden): trunks, decks, rails, bridges, branches, crowns, lookout, ladder, lift basket, vines, fungus, the storeroom and Vaelor's hut, the camp's props, the far jungle. Roofs (thatch, mess hall) have Wall-layer colliders for the camera's fader. `CheckReach()` all ok, every spot on the NavMesh.
  - The NPCs, the War Council (Stroud, Graive, Mire, the silhouette) and "The Plan" use the new people; the ape and moth their own models.
- **Music** (user: four new tracks): `MusicKind.Canopy` (marimba and flute over strings), `CanopyNight` (pan flute over a warm pad), `LowBranches` (strings, taiko, bassoon), `TreeFall` (strings, brass, taiko, trumpet); tunes in `SynthClips`, rendered by `Tools/render_music.py` (FluidSynth 2.6.1 + FluidR3Mono_GM.sf3, downloaded with the user's OK to `C:\Tools\music`, outside the repo). The audio director plays the camp's by day/night, the low branches' below the decks, the fall's from the fire night to the river. `Tools/listen_music.html` regenerated. **The user hasn't listened yet.**
- **Title backdrop** (user: camp at dusk in rain): `TitleScene.LoadCanopy`, the camera circling the Command deck at 18:24, rain forced at 0.6; music Canopy, rain ambience. Title debug chapter 10 is now Chapter X (the homestead moved to 100).
- **Achievements:** six added first, then replaced by the final design's five (see the next section).
- Review sheets: IX and X now have their own sections (IX's people had been filed under Chapter I); models.html lists the canopy kit and the Keep pieces; the Chapter X card is captured.
- EditMode **257/257**.
- **Not done / not checked:** a full hand-played run (everything was driven, the fall by the test autopilot); balance at level 90–95 by hand (numbers set from Chapter VIII/IX's scaling, the spars and fall damage untuned); the achievement icons; `CityChase` still has its own link crossing (the plan's shared `LinkJumper` refactor was skipped to leave Chapter V untouched).

## 2026-10-30: Chapter X, the final design's changes ("Answers, part 4"; build plan §15, approved by the user)
- (A hold came from the planning session mid-build; the user then declared the design final. Everything built before
  the hold was kept; §15 lists what the final design changed, and the user approved building it.)
- **Ways between levels:** spiral stairs outside the Command and Mess decks down to their rings (`CanopyBuilder.Ways.cs`, about 26°, kit tread `CK_StairStep`), a rope ladder down the Armoury trunk, and two one-way zip lines (Mess → Bat Tree, Training → Old Fig; "Zip" links, `LinkJumper` rides them, anchor `CK_ZipAnchor`). Both new pieces approved and exported. Play-checked: a zip ride lands in the low branches; both stairs walkable top to bottom.
- **The Water Gate choice:** after "The Plan" Bram asks who leads the distraction: `ch10_gate_aldren` / `ch10_gate_fenn` / `ch10_gate_bram` (for Chapter XI). The evening quest and the fire night wait for it. Play-checked.
- **Spars at full power:** Ezra 14,000 HP / 125, Nyx 10,500 / 95 (poison 22/s), Vaelor `c10_spar_vaelor` 9,000 / 80 with his duel skills. XP only. Not measured by hand.
- **Arrival at dusk:** `BeginChapter10` moves the clock to 18:30.
- **Achievements, five:** `ACH_ONE_OF_US` "One of Us" (`ch10_phase2`), `ACH_BESTED_VILLAIN` "Bested a Villain" (`ch10_spar_won_any`), `ACH_LIGHT_IN_DARK` "Light in the Dark" (`ch10_ember_learned`, set when Vaelor's book teaches or upgrades Ember), `ACH_LONG_WAY_DOWN` "Long Way Down" (`ch10_fall_done`), `ACH_CHAPTER_10` "The Camp in the Canopy". Icons (enamel 11, canopy green) **approved**, exported to `Steam/AchievementIcons`. **The user still has to add the five on Steamworks.**
- **Music, warm:** day = melodic toms (hand drums), flute, strings; night = a campfire tune (nylon guitar, recorder, warm pad); the fire and the low branches as before. Re-rendered. **Not listened to yet** (`Tools/listen_music.html`).
- **Title:** the camp at dusk, dry (no rain), forest ambience.
- EditMode **257/257**. Saves byte-identical (the remembered slot 1).

## 2026-10-30: Chapter X play test (planning session; nothing changed in the project)
- **How it was played:**
  - from the user's slot 4 save, through the title;
  - saving and cutscene marks off for the run (`StartedInScene`, `SeenCutscenes.UseFile` to a temp file);
  - War Council, arrival, walking the camp (bridges ok), the plans book (ok), a real spar with Ezra, the fire night
    (walked by hand), the fall (autopilot), the river and the end card.
- **Result:** no console errors. All saves byte-identical. The remembered slot was set back to 1 (the run had moved it
  to 4). The editor is on Title.
- **Problems found:**
  1. **Primitives in finished content:**
     - the fire night's flames are glowing Cubes (`FireNight.Flame`);
     - the board warnings are Cylinders;
     - the whole fall set (`TreeFall`) is Cube slabs, Sphere crowns and a Plane river on black;
     - there is no tree that leans or falls, and no sense of height.
  2. **War Council:** `KW_Table` is 1.32 m tall. Every speaker is hidden behind it up to the chin, the room is bare and
     very dark, and Stroud's closed helm hides his face.
  3. **Camp camera:** the kit trunks (`CK_Trunk`, Default layer, no collider) never fade. The hidden Wall-layer
     collider shapes fade instead, so the trunks often block half the screen.
  4. **Spars are far too hard.**
     - Ezra: 14,000 HP / 125 damage.
     - The hero with Chapter IX gear: 1,811 HP and about 90 DPS on him.
     - Result: the hero was down to 50 % after about 25 s, with Ezra at 88 %.
     - A win would need about 5× the damage.
  5. **Darkness:** the arrival's "look down" shot, "The Night" and the fall's low canopy are nearly black. Nothing reads.
  6. **The river:** four dry characters on a flat brown plane among bare poles. No visible river, no burning camp above.
  7. **Arrival:**
     - one character floats mid-air in a shot;
     - the hero hides Bram's face;
     - it rains, though the design says a dusk arrival with orange light.
- **Not tested by hand:** the errands, creature fights, zip lines, Ember book and storeroom, the gate choice, the
  fall's manual clicking.

## 2026-10-30: Chapter X play-test fixes (the seven problems from the play test)
1. **No primitives in the fire night and the fall:**
   - New `Canopy/CanopyFire` gives real flames, embers and dark smoke with the fen fire's particles, a light and the crackle.
   - It's used on the fire night's decks, the falling boards, the fall's branches and crowns, the River's burning canopy and the War Council's sconces.
   - Warnings are the game's telegraphs (`BossTelegraphs.Circle/Strip/Patch`).
   - The fall is built from the canopy kit:
     - the branches;
     - burning barrels in the lanes;
     - giant trunks streaming past from the floor up;
     - crowns all the way down, the high ones burning;
     - the falling tree itself under the deck, leaning with it;
     - vines for the ropes;
     - a dark river between banks of undergrowth.
   - Nothing stands on the camera's side.
   - The kit moved to `Art/Resources/Canopy` (Unity's move, references kept) so runtime code can load it.
2. **The War Council:**
   - Kit pieces now stand on the floor; the table had been placed at the stand-in's centre, 0.42 m too high.
   - The floor is tiled.
   - Torch sconces, a stronger fill and the ring lamp light the hall.
   - Stroud no longer wears his helm, sword or shield indoors (`ch10_people.py`, re-exported).
3. **The camp camera:** `CanopyBuilder.Skin` groups each kit piece with its hidden collider shape under an `OcclusionGroup`, so the visible trunk is what fades.
4. **The spars:** Ezra 7,000 HP / 55, Nyx 5,500 / 42 (poison 9), Vaelor 5,000 / 38. The play test measured 14,000 / 125 as hopeless. **Not re-measured by hand.**
5. **Darkness:**
   - The arrival gets a low dusk sun.
   - "The Night" forces 23:20, a full moon and a near fire glow rising, with real fires on the trunks below.
   - The fall gets a bright night, a fire light from below and a glow that follows the hero.
6. **"The River":**
   - Dark water in front of them, a mud bank, undergrowth on both banks, giant trunks.
   - The burning crowns sit lower, in frame.
   - Ezra and Vaelor are still wading out, and water drips off all four.
7. **The arrival:**
   - It's dry dusk: no rain in the scene, then six dry hours (`ch10_dry_until`).
   - Actors stand on the deck (ground raycast).
   - Bram's welcome is shot over the hero's shoulder.
- Checked in the gallery or play (test slot 3, deleted after): the War Council (faces above the table, the hall lit), the look over the edge, Bram's shot, the river set, the fall's lean and branches.
- Also found while checking:
  - stacked flames burned out to white, so they're now tinted and capped;
  - the fall's light now follows the hero, so he reads at night;
  - a frame hitch longer than a click window counted as a miss, so the windows now count at most 0.1 s per frame.
- EditMode **257/257**. Saves byte-identical, slot 4 (the user's Chapter X start) included. The Title scene is open.
- **Not re-checked by hand:** the spars at the new numbers, the fall played by clicking, and "The Night" after its forced night hour.

## 2026-10-30: Chapter VIII, the mine's levels drawn by hand
- **The user chose hand-built levels** over the generated mazes: as big as the mazes (120 x 120 cells, 240 m, branching, long empty walks), with the design's five levels.
- **`Dungeon/MineFloors`:** five hand-drawn plans, the same rock in every save.
  - Chambers are square-cut rooms or natural caverns with a fixed unevenness. Drifts are straight, 3 cells wide, with right-angle turns.
  - The save's monsters, chests and safe zone are placed by the usual passes (`CaveGenerator.PlaceContent`, now `internal`).
  - Plans:
    1. **The Old Works:** shaft foot, lamp room, haulage junction, timber yard, pony stables, weighing room, flooded sump, foreman's office, glowstone grotto, the winze.
    2. **The Prisoners' Barracks:** guard post, parade drift, barracks A–C, mess hall, kitchen, punishment cells, infirmary, burial pit, warden's quarters, chain store, the prisoners' escape tunnel (it breaks into the burial pit), lift cage.
    3. **The Crystal Shafts:** sorting hall, the crystal cathedral, the vein, blasting store, drill hall, shafts A/B, survey room, washing pits, dead crystal grove.
    4. **The Poisoned Lakes:** pump house, settling pond, the dead garden, the green and black lakes, the leak, fungus hollow, pipe gallery, valve room, still pool.
    5. **The Deep Shaft:** scaffold gallery, rope store, hanging platforms, the crack, the last camp, charge store, shades' and bone galleries, antechamber, **the Great Hall** (the golem in its middle; no packs or chests in it).
  - Walk from the way in to the way out: 156–186 cells (310–370 m).
  - `DungeonManager.GeneratedLayout` uses it for the mine. The HUD shows "Mine N · <name>" (`FloorLabel`).
- **Story places:** `Mountain/MineFeatures` puts each room's piece in its middle (`Places`: room name → `Resources/Mountain/Place_*`). The lakes are the poisoned pool sized to the cavern, its poison and wading scaled with it. This replaces the random barracks and pools of the generated levels.
- **New models** (`Blender/tools/mine_pieces.py`, `Blender/Mine_Pieces.blend`, approved by the user) → `Art/Props/Mine`:
  - `MK_CrystalCluster`, `MK_Pipes`, `MK_Scaffold`, `MK_ChargeCrates`, `MK_GlowFungus`, `MK_Trough`, `MK_LiftCage`.
  - Materials and the 37 `Place_*` prefabs come from `Editor/MineStoryPlaces` (menu "Ashvale/Chapter 8/Build the mine's story places"), with the Greyspine, Pit and home-base kits. The crystal and the fungi glow.
- **Old saves:** a miner's chart drawn on the old levels is started over once (`MineChart.HandDrawnFlag` = `ch8_chart_hand_drawn`). Nothing else changes (the mine's own state is fresh on every visit).
- **Tests:** `MineFloorsTests` (6):
  - valid for 20 saves;
  - the same rock in every save;
  - every chamber reachable, no closed pockets, a long walk;
  - the stairs set into a wall;
  - every story place is a real room and is built;
  - the golem's hall holds the golem alone.
- **Checked in play** (slot 4): levels 1–5 load with their places and no errors.
  - Level 1: 15 places. Level 2: 16. Level 3: 16. Level 4: 10 + 4 lakes. Level 5: 13.
  - The golem stands in the middle of the hall, nothing else in it.
  - Fixed on the way: the timber yard used the kit's snowed-on woodpiles; the burial pit's bones were too small.
- The old `Mine_Barracks` prefab is no longer used (kept). The cave-in after the golem (`MineIncident`) is unchanged.
- EditMode **263/263**. Saves byte-identical; slot 1; Title open.

## 2026-10-30: Chapter XI planned (design + build plan; nothing built)
- `ashvale-chapter11-design.md`: the whole chapter agreed with the user in question rounds. It covers:
  - the government scene with the ruler's face, and the dead (Dora, Tomas, Agna, Merrow);
  - the river, two jungle days, the ridge, the reed camp, a scouting day;
  - the assault at dusk in the rain: four timed missions (Nyx, Ezra, Vaelor, the hero) with rewinds and crossings;
  - the Iron Gate, and the 4-against-3 wardens' fight with switching. XI ends at the Golden Gate.
  - Also agreed: music, the title backdrop, achievements, gear, saves.
- `ashvale-chapter11-build-plan.md`: the build plan, **approved by the user 2026-10-30** (with its Proposed items). The new systems built
  first: `PartyControl` (playing as the Three), `MissionClock`, `NightRewind`.

## 2026-10-30: Chapter XI, build step 1 (the assault's new systems, on a test map)
- New `Scripts/Assault/`:
  - `AssaultStory` (ids);
  - `PartyKit` and `PartyControl` (playing as the Three by lending the hero's body; the save never holds a kit);
  - `StageClock` and `MissionClock` (the stage clock);
  - `MissionRun` (timed stages, a restart on a time-out, death or being seen, a save after each mission);
  - `ReachPoint`;
  - `AssaultNight`, `AssaultNightRunner` and `NightRewind` (the four missions in order, the rewind and its cards).
- `GameSession`: saving is refused while one of the Three is played; the captured state is always the hero's own;
  loading drops a lent state; a death in a mission restarts its stage.
- Test map: `Scenes/Tests/AssaultTest.unity` (menu "Ashvale/Chapter 11/Build Assault Test (scene)"). Driven end to
  end; the saves were unchanged.
- Details: build plan §17. **Review stop for the user** before step 2.

## 2026-10-30: Chapter XI, build step 2 (the chapter's frame)
- `AssaultStory` arrivals; `GameSession` Jungle / Shore / Capital scene names and `BeginChapter11` (23:30, `q_ch11`).
- Chapter X's card continues into XI once the Jungle scene exists; until then "To be continued", as before. Fixed: the
  "saved at the end of Chapter …" line named V for chapter XI.
- Chapter XI's card (`ShowEnding11`), the title's "Chapter XI · The Assault" label and slot label, the gallery's line,
  and the end-of-chapter save block.
- Details: build plan §18.

## 2026-10-31: Chapter XI built end to end (steps 3–12; models approved by the user)
- **Steps 3–8** (build plan §19–§23): the government scenes ("My Lady", "The Bell"); the Jungle (two regions, the
  march clock, fever, camps and camp talk, dens, the ridge); the Shore (the cold camp, three spyglass spots, far wall
  patrols); the Capital (`CapitalShape`, the sewer, Nyx's, Ezra's, Vaelor's and the hero's missions, the Iron Gate,
  the Bell, the wardens' fight, the Golden Gate, the XI card). Scenes in `Scenes/Chapter11 Jungle/`. 14 gallery scenes.
- **Steps 9–11** (build plan §24): 12 people, 7 creatures, 4 weapons and a spyglass in Blender; the Capital gear tier
  (9 items, loot on the guards; the wardens drop the cuirass, the staff and the needle); the XI title backdrop (the
  shore at dusk in the rain, no music); 6 achievements with icons; the music listening page.
- **Fixed for every chapter:** `CreatureVisual` now finds Blender-numbered parts ("Body.006"). Nine creature models had
  never appeared in play (XI's seven; X's giant moth and howler ape): primitive stand-ins, or nothing for the
  bat/centipede kinds. Test `EveryCreatureModel_HasABodyTheVisualFinds_EvenWithBlendersNumbering`.
- **Tested:** all flows driven in play earlier (jungle → shore → the four missions → the wardens → the card); this
  pass also checked the new flags (Nyx seen/unseen, the Three clean, the sewer slow/swift), the wardens' three drops,
  the shore's tripods, the XI title. Review sheets rebuilt (no problems apart from the old Killer/Prisoner entries).
  EditMode **275/275**. Saves byte-identical (md5); editor left on Title.
- **Approved by the user (2026-10-31, one batch):** `Blender/previews/ch11_people.png`, `ch11_animals.png`,
  `ch11_weapons.png`, `ch11_props.png`, `achievements/sheet_ch11.png`. Still the user's: the Steamworks achievement entries.
- **Stand-ins / known limits:** no jungle or sewer kit (Wildwood kit, boxes, city kit); the Three's skills on existing
  spell kinds; the archer drops a rogue's needle, not a bow (no hero bow exists); in the wardens' fight 1/2 switch
  people, so potions on 1/2 aren't usable there.

## 2026-10-31: Chapter XI's scenes made committable (every new file under 10 MB)
- The user couldn't commit: Capital.unity was 110 MB, Jungle.unity 107 MB, Shore.unity 70 MB (GitHub's limit is
  100 MB; the user's rule since today: **new files under 10 MB**; older big files stay as they are).
- Why: the Capital's generated city meshes were stored inside each scene; the jungle's ~6,900 kit pieces and its
  140,000 grass spots too.
- Fix, in the builders (rebuilt all three scenes):
  - `Editor/MeshBank.cs`: the city kit's combined meshes go into `<Scene>-Meshes-N.asset` files, a new file before
    one passes 7 MB; each mesh is packed first (half-precision normals and tangents, no second UV set — nothing is
    lightmapped — 16-bit indices when they fit). `CapitalShape.Bank` is set by the Jungle, Shore and Capital builders.
  - `Editor/ScenePacker.cs` + `World/ScatterData.cs` + `World/SceneScatter.cs`: the plain kit pieces (a model placed as
    it is, nothing referring to it) go into `<Scene>-Scatter.asset` and are laid back out on load (execution order
    -10000, before anything else's Awake), with their OcclusionGroup and collider children. In the editor they show as
    a preview that is never saved. Pieces anything refers to stay in the scene.
  - `Wildwood/GrowthPlants.cs`: the jungle's grass lists in `Jungle-Growth-N.asset` (`GroundGrowth.source`).
- Now: Capital.unity 3.0 MB, Jungle.unity 3.7 MB, Shore.unity 1.7 MB; the biggest new file 7.4 MB. Test
  `ChapterElevensSceneFiles_StayUnderTenMegabytes`.
- Checked in play: the jungle (all 6,902 pieces and 2,026 occlusion groups back, the grass), the Capital (558 bank
  meshes, the stone and normal maps right, the missions' stages, guards and the wardens' rewards; Nyx's mission run
  through), the XI title on the shore. EditMode **276/276**. Saves unchanged; editor on Title.
- **Measured (editor, play mode, 150 frames at four spots on day 1's route):** the packed pieces are no longer
  static-batched. As they are now: render 6.6–7.7 ms a frame, 620–860 batches. The same moment with the pieces
  static-batched as before (`StaticBatchingUtility.Combine` at runtime): render 8.4–12.4 ms, 560–600 batches. So the
  new way is a little faster (the SRP batcher and GPU instancing handle the many identical kit pieces better than the
  combined meshes). Not measured in a standalone build.

## 2026-10-31: Chapters X and XI: scene check and release build
- **The scene check** (editor, test slot 4, the hero invulnerable, every error and exception caught). Clean in every scene:
  - **Canopy:** the arrival on the Command deck, then the middle branches (lift foot) and the deep band (the Dark Hollow): 20 creatures in their dens.
  - **Jungle:** ashore on the sandbank (river arrival), then along day 1's route: 18 creatures.
  - **Shore:** the reed camp.
  - **Capital:** the split.
- **Release build** (`Ashvale/Build/Windows Release`): **27 scenes, 1,257 MB, 2.5 min**, no build errors. Launched with no flags up to the title (Direct3D 11): no errors in `Player.log`, closed by killing the process (nothing saved).
  - The log has one renderer note: "A non-multisampled texture being bound to a multisampled sampler". Not an error, and nothing visible at the title. Not looked into.
- **About the DirectX 12 "negative" of 2026-10-30:** today the Windows Magnifier was on and a computer-use screenshot of the whole desktop came out colour-inverted too. So the inverted DX12 picture was most likely the Magnifier's invert reaching the captures, not the game. Direct3D 11 stays the default (it does no harm).
- Saves byte-identical; slot 1; Title open. Unity had been closed; it was reopened on MJ3D for this (the user clicked the "running as administrator" dialog).
- **Still not done for XI:** a run by hand (everything so far was driven), and frame timing in a standalone build.

## 2026-10-31: Chapter IV fixes: the galleon's music and her deck planks
- **Music (the user: "a very annoying buzzing"):** the GhostShip track (galleon, hold, IV title and scenes, `Tools/render_dark_music.py` `ghost()`) had a contrabass drone on D1 (MIDI 26, about 37 Hz, mostly rasp through the soundfont) and a cello a semitone above D2 beating against it.
  - Now slow strings on D2 and D3, with a soft warm pad an open fifth above, and no rub.
  - The tremolo chords, the out-of-tune music box and the far wails are unchanged.
  - Re-rendered to `Resources/Audio/Music/GhostShip/music_ghost_ship.ogg` (FluidSynth in `C:\Tools\music`). **The user hasn't listened yet** (`Tools/listen_music.html`).
- **Deck planks only amidships (the user):**
  - Cause: the model's seams (`Deco_Fronts`, 19 strips every 0.75 m) are flat at one height (1.61 m). The main deck has a sheer that curves up toward bow and stern, so the strips sank under the boards except in the low middle. The forecastle, stern castle and poop had none.
  - Fix: `ShipRig.AddDeckSeams` (galleon only). When the ship is set up it casts rays down every 0.35 m along the same lanes onto each walkable deck (main deck, forecastle, stern castle, poop). It lays strips 4 cm wide that follow the real surface, in the model's black. The model itself is unchanged.
  - Each face has its own vertices with an up normal. A first try shared them between both faces: the normals cancelled to zero and the NaN lighting whited out the whole title through the bloom.
- Checked in play on the IV title: seams over every deck, seen from above and from the title camera.
- EditMode **276/276**. Saves byte-identical; slot 1; Title open.

## 2026-10-31: Chapter IV: the buddy pours out a lantern
- **The user:** with a lantern, the buddy can turn it into lantern oil, as much as was in it, and the lantern is gone.
- `BuddyCraftWindow`: a new recipe "Lantern Oil (pour out a lantern)" (key `drainlantern`).
  - It shows only while you carry an oil lamp holding at least one whole flask (in the bag or in hand).
  - He takes the fullest one, and you get its whole flasks of `item_lantern_oil`. One flask is `ItemDefinition.OilSeconds` (60 s) of light, the same measure as refilling.
  - The lantern is gone, with any part of a flask left in it. No bottles are needed. Not while he's hungry (like his other work).
  - A full storm lantern (1,800 s) gives 30 flasks.
- Test `PouringOutALantern_GivesItsWholeFlasks`. Checked in play on the galleon: a half-full storm lantern → 15 flasks, the lantern gone.
- **The test overwrote the user's slot 1** (15:28): slot 4 had been set in the first call after Play, before the Title finished, and the galleon's arrival save went to slot 1. Restored at once from the backup (`ashvale_save.json` and `.bak` byte-identical again, original dates kept). The overwritten copy is kept in the session's scratchpad. The play-test rule in memory now says: re-check `ActiveSlot == 4` in the same call as every travel.
- EditMode **277/277**. Slot 1 remembered; Title open.

## 2026-10-31: Chapter IV: the water filter takes seawater when full
- **The user:** filter seawater even when the filter is full, to get the salt.
- `ServiceWindow` (the Water Filter): "Pour in seawater" now works with the barrel full (8/8 drinks): "(barrel full: for the salt)".
  - The clean water runs over the rim and stays at 8, while the bucket's 1–5 pinches of salt still settle on the cloth. You keep the empty bucket.
  - Only a cloth clogged with salt (40) still stops it.
- Checked in play on the galleon (slot 4, the user's slot 1 files set read-only during the test): with 8/8 water the action is enabled; after it, water 8, salt 5, the bucket used.
- **Slot 1 changes earlier today (15:28 and 15:40):** both times the written game was the user's own (level 44, the clock 8–9 game hours past the 10-24 save), not the test session. Most likely the user was playing Chapter IV in the same editor. The files were reverted to the 10-24 backup before this was understood; both written versions are kept in the session scratchpad (`overwritten_by_test_20261031`, `…b`). **The user chose the 15:40 version: slot 1 and its `.bak` are that game again** (original dates kept; it may hold one seawater bucket the test added).

## 2026-10-31: Chapter IV bug: holy bombs never went off under the Chaplain
- **The user (playing the Still Hall):** the boss walked straight over the bombs.
- **Cause:** `HolyBomb.Update` only set itself off for `EnemyAI`s tagged Ghost and for `SilentGhost`s. The great ghost (`GreatGhost`) is neither, so a bomb under him never fired. The blast itself does hit him (`Detonate` → `GreatGhost.Hit`), so he could only be hurt by a bomb some other spirit had set off.
- **Fix:** the bomb also checks `GreatGhost.Current`, within `HolyBomb.BossTrigger` = 2 m (his radius added to the 1.1 m trigger).
- While the user was still playing, a temporary in-session hook (no recompile) did the same; it gave the user's game its first hit (1/5).
- Checked in play (slot 4; the user's slot files read-only during the test, byte-identical after): floor 8, a bomb set before him, he drifts onto it → it goes off by itself, hits 1.
- EditMode **277/277**. Slot 1 remembered; Title open.

## 2026-10-31: Chapter IV: the crewmate's collapse (four changes the user asked for)
1. **Collapse while you're in the hold:** his life used to stop while you were below and be caught up on your return, so he could faint and die unnoticed.
   - Now a `BuddyLife` in "below decks" mode is added to the hold scene (`sceneLoaded`, `ShipHold`, once the camp is up). It runs his life on, and when he collapses it warns you down there: "Up on deck, your crewmate has collapsed … about X h Y min before it's too late" (once per collapse, `c4_bfaint_warned`).
   - The faint scene plays when you're back on deck, as before.
2. **Much more time:** `DeathHours` 2 → **8** game hours before he dies unfed. The mercy after his death scene's reload is 30 → 60 min.
3. **Faster bites while he's down:** `FishingGame.CrewmateStarving`. While he lies unfed the wait for a bite is 1.2–3 s (was 2.5–8 s × how fished-out the spot is). The day's catch limit and the "wary fish" note don't apply.
4. **Food handed to him while he's down was stuck:** it went into his pack, and the feed window only offered your bag.
   - Now food handed over in the trade window while he's down goes straight into him (`BuddyLife.FeedFromHisThings`).
   - The feed window also lists the food he carries: "(his: N)".
- Checked in play (slot 4, the user's slot files read-only, byte-identical after):
  - starved, he collapsed with 7.5 h left and the faint scene played;
  - the bites were fast;
  - the feed window listed "Grilled Herring (his: 1)";
  - feeding from his things worked;
  - in the hold the below-decks life started and the warning came.
- EditMode **277/277**. Slot 1 remembered; Title open.

## 2026-10-31: Chapter IV: the crewmate's craft list scrolls; the boat quest explained
- **The user:** with many maps to make, the craft list ran down out of the window.
  - `BuddyCraftWindow`'s recipe list is now a `UIScroll` (292 px high, his lines below it at 330). The scrolled height is set only when the number of recipes changes, so clicking a recipe doesn't jump back to the top.
  - Checked in play: with 14 recipes the list stays in the window, scrolls to the last chart, and the gold scrollbar shows.
- **"The boat quest isn't given":** the user's save already has `q_c4_boat` active (the fog scene seen, Ezra on deck). What the user was missing:
  - 10 planks, pried from the 3 chalk-marked loose-plank spots on deck;
  - 3 more sailcloth (has 3 of 6; from the hold's dead and chests);
  - pitch: 11 in the deck chests, 0 in the bag.
  - The recipe "A Boat with Oars" is in the crewmate's Make list.
- EditMode **277/277**. Saves byte-identical; slot 1; Title open.

## 2026-10-31: Chapter IV: Ezra's hunger (he died even after being "fed")
The user fed Jory, but Ezra (a separate hunger system, `EzraLife` in `Ghost/ShipEscape.cs`) was the one dying, with no gauge and no warning below decks.
- `EzraLife`: death 8 h after he collapses (was 2 h), `MercyAfterReload` (the save loaded after his death leaves him at least 1 h), `MinutesLeft`, `FaintSeenKey = "c4_efaint_seen"` (new flag; no ids renamed).
- His hunger runs below decks too (`BuddyLife.UpdateAway` simulates him); his collapse is told in the hold and his death kills you there.
- New `Cinematics.EzraFaintCutscene` ("Ezra Collapses", `Chapter4Ending.cs`): he sways and falls by the deckhouse (or is found lying there), then an autosave. Played by `GhostShipManager.EzraFaintScene` once per collapse. In the Cutscene Gallery as "Ezra collapses".
- HUD (`UI/SurvivalHud.cs`): an "Ezra" food gauge from his escort on (it shows DOWN while he's collapsed).
- `FishingGame.CrewmateStarving` also counts Ezra down (faster bites).
- Follow-up (same day, from the user's play): collapsed, Ezra still talked normally and couldn't be fed.
  - New flag `c4_ezra_down` (kept in step with `c4_edown` by `EzraLife`). `dlg_c4_ezra` has a new first entry node, `down`: "Feed him... / Not now."
  - New service `c4_ezra_feed` (`ServiceWindow`) lists food from your bag and from what the crewmate carries (`EzraLife.Feed(def, fromCrewmate)`). "Here — eat something." opens it too; the `c4_ezra_eat` action stays registered.
  - The HUD gauge shows from `c4_ezra_free` until `c4_escaped`.
  - Play-tested on slot 4; EditMode 277/277.
- Second follow-up: `Ghost/BuddyNeedsPanel` also shows Ezra at the top of the screen (name, food, "collapsed — feed him! (time left)") while you talk to him, or stand by him when he's down. The corner HUD gauge was hidden under the dialogue window.

## 2026-10-31: Chapter IV: the Chaplain kills, the rosary wakes him, Ezra's things, Hal's catch you can see
- **The Chaplain** (`Ghost/GreatGhost.cs`): standing in his light drains sanity as before. Once sanity is gone (`HeroSanity.Broken`), it drains HP: `LightKillPerSecond = 0.1` of max HP per second (about 10 s), with a warning every 4 s.
- **The rosary**: `RelicPedestal` lets you take it while he walks, and `GreatGhost.Charge()` sends him straight at you. Play-tested on hold floor 8 (slot 4): HP fell ~9.5 % a second at 0 sanity, and lifting the rosary sent him 38 m across the hall to catch you.
- **Ezra's things**:
  - new `WorldStash.Ezra` and `SaveData.ezraItems` (empty in older saves);
  - `BuddyTradeWindow` serves `c4_ezra_trade` ("What have you got on you?" in `dlg_c4_ezra`'s deck node), with his food gauge only;
  - food handed over while he's hungry (≤ `EzraLife.HungryAt` 0.6) or down is eaten at once, otherwise stored;
  - `EzraLife.EatOwn` makes him eat his own things in `Simulate` when hungry;
  - the feed window lists his own things too ("his: N").
- **Hal's catch** (`BuddyFisher.Land`, `BuddyLife.Caught` event, fired only for catches under 30 game min old): the float bobs and goes under, he strikes, the fish (`FishingGame.BuildFish`, now public static) arcs from the water into his hands, flaps, and goes into his basket. No catch scene while he's away (cooking, a stroll, bed).
- Play-tested the trade window, self-feeding and the catch on slot 4. EditMode 277/277.

## 2026-10-31: Chapter V: the parting, the city's taxes, townsfolk you can talk to, the market and the Map of Vellmark
- **The parting** (`Cinematics/PartingCutscene.cs`, "Separate Ways", in the Gallery as "Separate ways"):
  - plays on arriving in Vellmark for a game that came through Chapter IV (`Escape.EscapedFlag`) and hasn't seen it (new flag `ch5_parted`): the first arrival, or the next load for a game already in the city (the user, 2026-10-31). Started from `VellmarkManager.Start`, before the first save.
  - The crewmate (named from the save, e.g. Hal) is done with the sea and wants a desk (a clerk, a civil servant). Ezra has a hundred years of unfinished business, but first wants to enjoy being free. They row on together in the boat; you stay on the pier.
  - **The crewmate comes back in Chapter XII** (the user, 2026-10-31; how is not planned yet).
- **Taxes, Vellmark only** (`Economy/CityTax.cs`, `CityTax.Active` set by `VellmarkManager`):
  - buying: Food Duty 8 %, Physic Duty 10 %, Arms Levy 18 %, Book Excise 25 %, Market Toll 12 %;
  - repairs and upgrades: Works Tax 10 %; selling: Trade Levy 30 % off the top;
  - always written out, e.g. "33 g (30 g + 3 g Food Duty)" or "9 g (14 g − 5 g Trade Levy 30%)";
  - the flat fees now name their tax: Harbour Dues, Lodging Tax, Trial Levy, Arena Levy, Amusement Tax (dialogue assets and `VellmarkAct1` patched).
  - `HeroTrading.BuyPrice` / `SellPrice` / `RepairCost` include the tax; `BuyBase` / `SellBase` / `RepairBase` are the trader's own prices.
- **Townsfolk** (`City/TownTalk.cs`):
  - every Vellmark NPC without a scripted talk can be spoken to (`NpcBrain.FallbackTalk` and `NpcBrain.Talk`; `DialogueWindow` uses `npc.Talk`);
  - each has a stable manner: Silent (walks on), Curt, Helpful, MapMarker, Unhelpful. Guards always answer and know the way; visitors rarely do;
  - "Can you tell me the way?" is paged over four nodes: an inn (the nearest), the Guild, where my quest wants me (Talk objective or giver), the market and the map seller, the Arena, a smithy, the harbour, the Cathedral and Magistracy;
  - answers give a compass direction, paces, "past the statue" and the district, or "don't know" / "won't help"; map-markers pin it on your map (flags `vm_pin_<place>`, `_x`, `_z`);
  - "What's the news in town?" gives one of 10 rumours, changing by day.
- **The market** (`Editor/VellmarkMarket.cs`, menu "Ashvale/Chapter 5/Build the market stalls", run it again after "Build Vellmark"): the 7 stallholders get titles and shops `shop_vm_stall_0..6`:
  - 0 Hob Pennywort, Cartographer: the Map of Vellmark;
  - 1 Marla Finch, Greengrocer;
  - 2 Dorrin Vale, Rag-and-Bone Man: buys anything;
  - 3 Isolde Crane, Herbalist;
  - 4 Pell Marrow, Tinker;
  - 5 Wenna Tallow, Chandler;
  - 6 Gaspard Rook, Second-hand Arms.
- **The Map of Vellmark** (`item_vellmark_map`, off hand, 100 g + 12 g Market Toll):
  - `City/VellmarkChart.cs` paints the chart from `VellmarkMap`; the editor bakes it to `Art/Resources/Maps/Vellmark.png`;
  - `UI/VellmarkMapWindow.cs` (Tab in the city) shows the landmarks, districts, gates, you and the pins;
  - the minimap has a city mode while the map is held.
- **Spells** can be changed anywhere in Vellmark except during the chase (`SkillAssignPanel.InTown`, the user's request).
- Tests: `VellmarkCityTests` (5). EditMode 282/282.
- Play-tested on slot 4: the parting, silent and helpful townsfolk, pins, stall taxes on buying and selling, the map, the minimap, spell swapping. Ezra's close-up was re-aimed after the test (Hal blocked it) and not re-checked on screen.

## 2026-10-31: Each chapter's own statistics, and the end-of-game screen
- `Save/GameStatistics.cs` keeps a record for each chapter, 0 (the Quiet Life) to XII (`ChapterStatsData`, saved as `StatisticsData.chapters`; empty in older saves).
  - `StartChapter(n)` in every `BeginChapterN`, plus Chapter I on a new game without the homestead. It closes any earlier chapter left open, such as 0, which has no card.
  - `EndChapter(n, quests)` is called on the chapter's closing card, once, and never from the gallery.
  - `ChapterSeconds(n)` is the real time played (the existing `PlaySeconds`, which counts while not paused).
- Older saves: loading starts the current chapter's record at that moment (`partial`, shown with a "+"). Chapter II's old baseline (`Ch2*`) counts as its start.
- `GameSession.CurrentChapter()` reads the chapter from the story flags.
- **Every chapter card** (I–XI, and III's "to be continued") shows "Time on this chapter" (`StoryScreen.TimeRow`). Cards that didn't count quests now count the chapter's log.
- **End of the game**: `StoryScreen.ShowGameComplete()`, which Chapter XII's last card must call.
  - It closes XII and shows the totals (time, days, enemies, deaths, gold, quests, level) and every chapter's time, kills, deaths and quests in two columns.
  - Checked on screen with sample numbers.
- Tests: `ChapterStatsTests` (3). EditMode 285/285.

## 2026-10-31: Chapter XII planned with the user (design only; nothing built)
- `ashvale-chapter12-design.md`, in question rounds. The route:
  1. the gardens at dawn (the Royal Guard, a captain at the doors);
  2. the Great Hall in waves;
  3. the War floor: Stroud solo, Ezra vs Caddoc in a cutscene;
  4. the Law floor: the crewmate found in the archives, Graive solo, Nyx vs Severine;
  5. the Magic floor: the hero vs Kestrel, then Mire;
  6. the Throne: Vane falls; the crewmate opens the Sanctum alone and is burned to ash.
- **The final fight, Morwen Aldane:**
  - the Sceptre of Shades: ten shadow bosses from earlier chapters, all at once, each tied to a black-flame pillar that
    shields her;
  - phase 2: the Ember of Night amulet makes her monstrous;
  - the setup scene: Nyx's strike, and she loses an eye; Ezra holds her in the black flames;
  - the last move: the sword Gravesong accepts the hero; mash clicks through the amulet;
  - her past seen through her hand on his head;
  - the crown; Ezra dies;
  - the news montage; the cemetery (named graves; Ezra, Vaelor, Wren there);
  - the hero and Nyx on a cliff at sunset.
- **Needs changes elsewhere:**
  - Chapter XI (built): Vaelor dies breaking the Iron Gate ward, before the wardens;
  - "World Government" becomes the Crown of Aldane / Crown Council in the shown text.
- **2026-10-31, the hero's epithet (agreed with the user, not built):** chosen at the Vellmark guild registration.
  - One word, free text; "the" is always added.
  - It never changes; old saves get "the Fourth".
  - It is used from Chapter V on: wanted posters and bounties, government scenes, NPC talk, story cards and the ending.
  - Details are in `ashvale-chapter12-design.md` ("The hero's epithet"). It touches every chapter from V on.

## 2026-10-31: Chapter XII build plan written (waiting for the user's approval; nothing built)
- `ashvale-chapter12-build-plan.md`:
  - **Part A:** Chapter XI's change. Vaelor is burned out by the ward and dies in "The Traveller's Last Fold" at the Iron Gate. Three fight the wardens (keys 1–3). Old saves get a new flag, `ch11_vaelor_fell`.
  - **Part B:** Chapter XII. The Keep and Epilogue scenes; the gardens; the Great Hall; the three governors' floors; Vane; the Clerk; the ten shadow bosses tied to pillars; the Ember of Night; the Opening; Gravesong's mash; her past in 3D; the crown and Ezra; the montage, the cemetery and the cliff; the credits; the end of the save.
  - It also covers music (7 tracks), the title backdrops, 7 achievements, the rename, and the epithet as a dependency.
- The user answered the four open questions (all four recommendations): Level 4 at 1.6×, his death as a memory for saves at XI's end, the rename for proper names only, and the montage as sets in one scene. The whole plan still needs the user's approval.

## 2026-10-31: The hero's epithet (game-wide; agreed with the user)
- **Choosing it:** at the Vellmark guild, "Sign me up." registers him (rank E as before), then **The Guild Ledger** window
  (`UI/EpithetWindow.cs`) opens: "the [____]", a live "Kael the Wolf" preview, and **Sign the ledger** (a second press
  confirms; it can't be changed). The clerk's talk waits hidden behind it (`DialogueWindow` holds while
  `EpithetWindow.Pending`). The window has no X, and Esc neither closes it nor pauses. Gameplay keys are blocked while typing.
  Signing plays the pen.
- **Rules** (`World/HeroEpithet.cs`): one word, letters A–Z only, 3–12. The first letter is made capital, the rest small.
  A typed "the" is dropped. Refused: "the", the Three's names (Traveller/Traveler/Shadow/Sword), and a built-in word
  list (whole words, plus a few unambiguous roots, so "Peacock" and "Assassin" pass).
- **Save:** new `SaveData.heroEpithet` (the word alone), held in `GameSession.Epithet` (`SignEpithet`, set once).
  On load, an empty one in a save past the Vellmark guild (`ch5_registered`, or chapter VI or later) becomes **"Fourth"**.
  A new game starts empty.
- **Tokens:** `{epithet}` = "the Wolf", `{Epithet}` = "The Wolf". They are filled everywhere `{name}` is:
  `StoryScene.N`, `DialogueWindow.Fill` (lines and answers), `TableTalkWindow`, and `SpeechBubble`.
  In code, use `HeroEpithet.Lower` / `Upper`. The Chapter XII session was told the token names.
- **Lines rewritten** (approved by the user; "both": the government keeps "the fourth villain" as its label, and the
  epithet is his name in it):
  - V: the Ruler's Day herald ("Wanted — Kael, the Wolf, the Champion's Opponent…"), and the guild clerk greets him by it.
  - VII: Varek's two "Traveler"s, the reader at the wanted post, and one hunter shout.
  - IX: the council ("Name him. The Wolf. The fourth villain."), the crier, Maren, Bram, the lighthouse traveller,
    Vaelor's "posters" line, and the War Council messenger and Mire.
  - X: Bram's arrival scene and dialogue, and Kip.
  - XI: Graive ("Not the Wolf.").
  - Kept as they were: the gallery titles and keys "The Fourth Villain", IX's card subtitle, and the council member
    speaking as "The fourth".
- **Tests:** `HeroEpithetTests` (6 tests).
- **Play-tested 2026-10-31** on a copy of the user's slot 1 (Vellmark, not yet registered) in slot 4:
  - "Sign me up." opens the ledger over the hidden talk, with game keys blocked.
  - "sword" and "ox" are refused; Close and Esc don't dismiss it.
  - Two presses sign "Wolf"; a second signing is refused.
  - The talk resumes, and the clerk greets "The Wolf. Rank E means…".
  - The save writes `heroEpithet: "Wolf"`.
  - With the field blanked, a registered save loads as "the Fourth", and the ledger doesn't reopen.
  - Afterwards: slot 4 deleted, slot 1 and its `.bak` unchanged, `seen_cutscenes.json` restored, Title open.

## 2026-11-01: Chapter XII built end to end, and Chapter XI's change (Vaelor dies at the Iron Gate)
- **Approved by the user (2026-10-31, "Approve it").** Details: build plan §20.
- **Chapter XI:**
  - The ward burns Vaelor out. He dies in "The Traveller's Last Fold", a new gallery scene.
  - Three fight the wardens (keys 1–3, 34,000 health each); three push the Golden Gate open.
  - The new flag `ch11_vaelor_fell`. Old saves see his death before the wardens, or as a memory when XII opens.
- **Chapter XII:**
  - Two scenes, `Scenes/Chapter12 Keep/Keep.unity` and `Epilogue.unity`, from builders under the menu "Ashvale/Chapter 12".
  - The route: the gardens at dawn, the Great Hall, then the War, Law and Magic floors and the Throne.
  - Morwen Aldane's fight: ten shadow bosses tied to pillars, the Ember of Night, the Opening, Gravesong's mash.
  - Her past in 3D, the crown, Ezra's death, the save before the epilogue.
  - The epilogue: the news, the cemetery and the cliff, then the credits and the end screen.
  - Also: 20 cutscenes in the gallery, 10 rendered music tracks, the title backdrops, 7 achievements and the rename.
- **Blender: approved by the user (2026-11-01, "Approve the renders"):**
  - `Blender/previews/ch12_people.png` (12 people), `ch12_props.png` (13 props and weapons), `achievements/sheet_ch12.png`.
  - Already exported and in the game; nothing left to swap.
- EditMode **304/304**. Driven end to end on test slot 4; the user's saves were byte-identical, and the editor was left on Title.
- **Still yours:** the Steamworks entries for the 7 achievements, and a run by hand.

## 2026-11-01: Chapter XII: no blocky people left (the user)
The user: no blocky stand-in person anywhere in the game, cutscenes especially; a place's people are that region's own models.
The tinted Kenney mini-villager (`VillagerVisual`) is gone from every Chapter XII scene:
- **The News** (`EpilogueScenes.cs`): `Crowd(looks, i, …)` now takes each place's own looks, untinted.
  - Vellmark: commoners, the merchant, the lamplighter, the bard, the beggar.
  - Rebels: the Wildwood `V5_ww_*` set. The missing `V5_c10_rebel_a` is no longer asked for.
  - Saltreach: fishermen and sailors. Emberfall: commoners, mages, the merchant, `rogue_f`.
  - The Pit: six of the `V5_pr_*` prisoners. Sunwell: `c2_talo/yara/mesa/pell`.
- **Her past** (`ThroneFinaleScenes.cs`):
  - the village: `V5_official` as the tax collector, `V5_commoner_m` as the farmer, `V5_commoner_f` at 0.7 as the child (shown smaller, as Morwen the girl is);
  - the crypt's "old bones": `V5_skeleton_warrior/archer`;
  - the old council: `V5_council` and `V5_noble_m/f`.
- **The Keep**: the paymaster at the Counting House is `V5_official` (builder + the saved scene).
- No new models were needed. EditMode 304/304. Checked in the gallery (Morwen, The News) on test slot 4; saves byte-identical, slot 1, Title open.

## 2026-11-01: every chapter checked for blocky people (the user: "check the chapters")
All scenes, prefabs and data were searched for the Kenney mini-figures (`VillagerVisual`, `HeroVisual`, `OrcVisual`, the raw `character-human/orc.fbx`). Every cutscene name passed to `Villager()` was resolved against the visuals table, and every NPC definition was checked.
Named people, every NPC, the desert scenes (Sunwell's own people) and the Pit's prisoners already had real models. Fixed:
- **Chapter I, the orb incident** (`IncidentCutscenes.cs`): the crowd's 4 nameless "Villager" mini-figures are now Ashvale's own Tobin, Pip, Brannoc and Ahrin.
- **Enemies on the mini bodies** (data + `HoldBuilder` so a rebuild keeps them):
  - Skeleton Captain (I/II; IX's copy too): `V5_skeleton_warrior`. Cursed Skeleton (II): `V5_skeleton_archer`, a light gold tint.
  - Drowned Deckhand (IV): `V5_sailor`, greyed with weed by `SeaDress`. Plague Sailor (IV): `V5_sailor`, a light sick tint.
  - Drowned Bosun (IV): `V5_warrior_b`, greyed, weed and chain. Bilge Lurker (IV): the fishmen's `AnglerVisual`.
  - `SeaDress` now also finds the KayKit `chest` bone.
- Left as they are (not people, or approved): the fishmen's `AnglerVisual` (orc rig under Blender angler parts) and the fallbacks in `NpcSpawner`/`PitLooks`/`CharacterVisuals`, which nothing reaches now.
- EditMode 304/304. Checked in play: the incident from the gallery, a lineup of the six enemies. Saves byte-identical, slot 1, Title open.

## 2026-11-01: the Map of Vellmark reads better, and tracked quests point the way (the user)
- **Slot 1 reset to Chapter V's start** (the user asked): `ch5_arrived`, `ch5_harbour_paid`, `ch5_parted` and "Salt and Coin" removed, the 15 g fee given back, the hero put on the arrival pier (spawn `chapter5`) at 8:30. A backup of the old save sits in the session's scratchpad (`savebak_v5`).
- **Tab map (`VellmarkMapWindow`)**: no names on the paper any more except the districts'. Every landmark is outlined, and pointing at it shows a small sign (the item tooltip's look, 18 pt) with its name and district; it also names gates, the square, the harbour, the river, pins and districts. Your marker is big, white-ringed, pulsing and labelled "You".
- **Quest tracking**: click an open quest in the log (J) to track it, and click again to stop. Several can be tracked at once; each is saved as the flag `qtrack_<questId>`. Tracked quests get a gold mark on the Tab map, and while the map of Vellmark is in the bag a gold arrow at the screen's edge (`UI/QuestCompass`, added to VellmarkManager at runtime) shows the quest's name and the distance in metres. When the place is on screen, the arrow sits over it; within 4 m it goes away.
- **Where a quest sends you** (`City/QuestWaypoint`): each Chapter V step's flag maps to an NPC, job site, NPC spot, the nearest inn or the statue. A finished quest points to its giver. **Only Vellmark for now.** Elsewhere, tracking is kept but the log says the way shows only in Vellmark; other chapters need their own step → place table.
- EditMode tests 304/304. Checked in the Chapter V test scene: arrows, the log click, map outlines and the hover sign.

## 2026-11-01 (later): Vellmark: wide streets, building interiors, harbour guard, market hours, compass (the user)
- **Quest arrows**: click an arrow (left mouse) and the hero walks there himself; any click to move or a target of your own takes the walk back. While you're outside a big building the place is in, the arrow sits over its door ("· the door"); otherwise it sits over the person's head (`QuestWaypoint.Approach`, `VellmarkMap.Entrance`).
- **Compass** (`UI/CompassRose`, spawns itself like the minimap): N/E/S/W in the bottom-right corner, turning with the camera (Z/X); it moves up above the minimap while that's showing. Hidden on the title screen and in cutscenes.
- **Harbour guard** (`npc_c5_pier_guard`, Act 1; `City/HarbourGate`, added by VellmarkManager): a carving NavMesh line across the arrival pier, 3 m short of the quay, until `ch5_harbour_paid`. Quint takes the fee, or writes it on the debt when your purse is short (as before). Walk up to the line and the guard says why.
- **Market** (`VellmarkBuilder`): the stall spots no longer form one roaming cluster (the stallholders used to drift from stall to stall every 8–20 s). Each keeper sells 7–20 with two fixed breaks (fetching stock, then a bite at the Crown & Anchor) staggered so about five in eight are selling at any hour (`MarketBreakA`). On the festival's days (`RulersDay.Phase.Day1+`) nobody takes a break (`City/MarketHours` via the new `NpcBrain.AdjustSchedule` hook). New 8th stall `vm_stall_7` → `npc_c5_merchant_7` **Tilda Crumb, Cook**, "Tilda's Hot Food": cooked meat, spiced sausage, fish pie, cooked cod and herring, bread, hot tea (`VellmarkMarket`).
- **Wide streets** (`VellmarkMap.MainStreets` = the 6 old roads + an **avenue from every landmark's door** to the nearest road it can reach without crossing water or another building, made in the static constructor; `RoadCount`). Houses keep 5 m off a main street (was 3.8), and the cobbles are painted wider. Two new house rules: a street's dead end keeps 8 m clear (`caps`), and every house keeps the patch in front of its door clear (`DoorFront`/`KeepDoorClear`), so no house is built with its door against a wall. The city now has 259 houses (was 372). The five houses The Fall's roof chase runs over are pinned where they always stood (`VellmarkBuilder.ChaseHouses`).
- **Interiors** (`Scenes/Chapter5 Vellmark/VellmarkInteriors.unity`, built by `Editor/VellmarkInteriorsBuilder`, menu "Ashvale/Chapter 5/Build the Vellmark interiors"; runtime `City/VellmarkInteriors`): a room each for the three inns, the Sovereign Hotel, Rook's Rest, the Cathedral, City Hall, the Magistracy, the warehouses, the smithy and the Guild's hall, furnished from the Saltreach furniture set (fires crackle). Walls between the camera and you fade (`BuildingInterior`). A `Doorway` at each building in the city (`AddDoors`, called by the Vellmark builder: "Interior Doors") loads `in_<id>`; the room's door goes back to `out_<id>` in front of it. The music keeps the district's tune; the title list says "Vellmark, indoors". NPCs have not moved inside: the people you deal with still stand at the doors.
- **Rebuild order for Vellmark** (all of these were run today): Build Vellmark Scene (it runs Acts 1, 2, 2B and the interior doors), then Act 3, Act 4, Build the market stalls (it bakes the chart too), then `TreeSwap.Vellmark()` and `PrimitiveRemesh` Belfry + Sea Gate Chain, then save. A save that stood where a house stands now is put on the nearest street (`VellmarkManager`, 25 m).
- **Same day, after the user's play**: Hettie Brine (`npc_c5_innkeeper`) now keeps the Drowned Gull from behind its counter **inside** (spot `vm_inn_counter`, spawned by the interiors scene's `NpcSpawner`). She's out of the street spawner (`VellmarkInteriors.IndoorHosts`; Act 1 drops such people from the city's residents). The rule from the user: a place a quest sends you always has its person; with no quest a room may be empty. "Spend a night at the Drowned Gull" now points at Hettie (the inn's door from the street). The compass needle is one red arrow to N (the pale south half read as an arrow to the south). Quest-arrow labels are rebuilt only when they change, and the job-site lookup no longer rescans the scene on every miss. Walking measured smooth in the test scene (9–12 ms a frame, no GC spikes); the stutter the user saw may have been my editor work (tests, builds) running while they played.
- **People in every room, and the way always clear** (the user: an empty building looks like a scam; always make clear where to get the next quest or how to do it). Each of the 11 rooms has its keeper and one or two guests, always there (new `npc_c5_in_*`, made by `VellmarkInteriorsBuilder.People`, spawned by the interiors scene's `NpcSpawner`): Agatha Brewer and Grizel Hart keeping the other two inns, the hotel's concierge, Mags at Rook's Rest, Brother Anselm in the Cathedral, the records clerk at City Hall, the court scribe and bailiff, the warehouse foreman and porter, Kit Ember at the forge, Old Brannagh in the Guild's hall, and others. They talk through TownTalk (registered indoors too). Indoors they always help, ask "Where should I go next?" first, and give directions from their building's door. The city's people are known indoors by their schedules: the builder bakes the residents and spot positions into `VellmarkInteriors`.
- `TownTalk.QuestTarget` now uses the quest's current step (`QuestWaypoint.Where`). With nothing on it uses `VellmarkStory.NextLead` (Quint until the fee is paid, then Odile Sparrow), and the quest log (J) says "Nothing on right now. Next: …".
- **Chapter V chain**: after the night at the Drowned Gull, "Rank E" starts by itself. Odile goes straight on from registering to offering the trial (`offer_now`). "Not now" leaves **"The Trial, Later"** (`q_ch5_talk_trial`: talk to Odile; it starts again each time you turn her down). Winning the trial leads to **"The Job Board"** (`q_ch5_job_board`, flag `ch5_board_seen`, set when you use the board). The board is never empty: before rank C, or when there's nothing to take or collect, it pins a note, **"A Note on the Board"** (see Odile, `q_ch5_see_clerk`) or **"The Levy"** (see Vesna Crane while the levy is owing, `q_ch5_see_vesna`). The "talk to …" quests hand themselves in as soon as you speak to that person (`VellmarkStory.OnQuest`). All of these are new ids.

## 2026-11-01: a backlog file
- `ashvale-backlog.md` gathers the waiting work in one list: the interiors plan (waiting for the go-ahead), voice-over, the Steamworks achievements, hand play-throughs, music to listen to, unmeasured balance, standalone timing, and older polish.
- **Rooms' ways out** (the user: in the Guild a click kept catching the door): the exit used to be a 3 m tall box just inside the door, and the camera's ray to any floor point near the door passed through it. Now it's a flat mat on the threshold beyond the door (`Way Out`, 0.12 m high), and `Doorway.exactClickOnly` (new) takes such doors out of `CursorPick`'s near-miss forgiveness. The city's building doors have the flag too. Checked: 0 of 140 floor clicks near the Guild hall's door picked it, from all four camera turns; a click on the threshold leaves from each of them. The Guild hall is bigger: 26 × 18 m (was 20 × 14).
- **Odile Sparrow moved into the Guild's hall** (the user: in the Guild there was no one to get a quest from): she stands at the clerk's desk (`vm_guild_desk`, `VellmarkInteriors.IndoorHosts`), out of the street spawner; Old Brannagh moved aside. Texts now say "in the Guild's hall"; the arrows and the townsfolk point to the hall's door (`CityDoorOf` for someone inside). `VellmarkStory.CatchUp()` (on arrival in the city or a room) starts "Rank E" for a game that slept at the Drowned Gull before the chain existed (the user's own save). **Vellmark's own Blender interior set is still to do** (the rooms use Saltreach's furniture; the user: not now).
- **City folk go into the big buildings** (the user: they crowded the doors, the rooms being another scene). `City/BuildingVisits` + the new `NpcBrain.EntersBuilding` hook: someone whose schedule spot is a landmark's door (`vm_<room>_door`) goes in there, gone from the street like folk going home. The exceptions are guards on duty (off duty they go in too) and Lord Varne on the Magistracy steps. `VellmarkInteriors.Visits()` (every 3 s) puts whoever's day has them in a building right now into its room, each at a free place, and takes them away when their day moves on. Checked at 21:12: 14 had gone in, and the Broken Blade held the guild's nine adventurers, Vesna and two off-duty guards; the sailors were in the Drowned Gull, the bard in the Crown & Anchor, Father Orrin in the Cathedral.
- **Fix: registering in the Guild's hall did nothing** (the user: "why can't I register, I have gold"). `VellmarkStory`'s dialogue actions (`vm_register`, the trial, the levy, the harbour, the trial-later…) were registered only by `VellmarkManager`, i.e. in the city scene, and Odile now stands in the interiors scene. `VellmarkInteriors` now registers and unregisters them too. (Registration is free; gold had nothing to do with it.) In the user's running session the actions were switched on by hand; the code takes over from the next recompile.
- **A job board in the Guild's hall** (the user won the trial and found no board where Odile sends you): the hall's JobBoard prop now carries a `GuildBoard`, so it opens the same job board window as the one in the yard (checked in play: the four C jobs). Odile says the board's "on the wall there".
- **Fix: expedition dungeons kept nothing through a save** (the user: loaded in the catacombs, everything had reset, the gate with its key was back and they were shut behind it). Only the Hollow and the galleon's hold kept a `DungeonState`; the catacombs, temple, canyon and mine made a new one on every entry. Now `GameSession.Expeditions` (by dungeon id) keeps them, and the save stores them (`SaveData.expeditionIds` / `expeditions`, new and empty in older saves). On a load: as you left it. On a new trip down: the dead walk again, but doors, keys and chests stay (as in the hold), and the boss stays dead by its `_cleared` flag. A save from before this has no state to restore, so its hero starts at that floor's stairs up rather than behind a gate shut again. Tests: `ExpeditionSaveTests`.
- **Chapter IV's things stay in Chapter IV** (the user): the catacombs' ghouls were cloned from the Rag Man and dropped its galleon loot (salt tea, ship's pitch, the ship's key, Chapter IV skill books and drowned gear). They now have their own `Loot_c5_Ghoul` (bones, a minor potion, torch, tallow, a bottle, cave herb, a teleport scroll, plain gear at 8 %; `VellmarkAct2.GhoulLoot`). `ChapterItems` now also removes the galleon's consumables once Chapter V starts (salt tea, holy bombs, pitch, planks); it runs again for saves past the old purge (`Version = 2`, flag `items_purged_ch<n>_v2`). Chapter IV gear you wear is kept. Tests: `ChapterFourItemsTests`.
- **Fix: the Scroll of Teleportation from the catacombs went to Chapter II** (the user). Every expedition other than the hold and the mine fell through to the Sunscar's Sunwell. A dungeon whose exit is Vellmark (the catacombs) now sends you to its exit there (the graveyard, `catacombs_exit`). The user's running game was taken back to the catacombs' floor-2 campfire by hand; its state had kept (floor 1 cleared, the gate open, 15 of 23 dead on floor 2).
- **Quest arrows: sharper, and none missing** (the user: sometimes off, sometimes none). A step's target can now be a chain tried in turn (`a|b`): "Fog Runners" points at Ada Rook once she's there and at the smugglers' landing until then (it used to show nothing), and "Grey Wagons" works the same way with Corra Flint and the wagon. Someone who has gone into a big building (BuildingVisits) is shown at that building's door. The way into a building is now its real door ("Door <id>" under Interior Doors): for the Guild that's the hall's door at the back of the yard, not the yard gate. Checked in play: Rank E points at the hall door (0, 104.7); Fog Runners at the landing, Bell Tower at the tower door, Below the Graves at the catacombs gate, the River job at the fishing dock.

## 2026-11-01 (evening): backlog jobs 13–30 in one go (the user's go-ahead)
- **13 + 21, plain NPCs talk** (`World/FolkTalk`, `DialogueRunner.Folk` / `FolkAnswer`): in the towns (Ashvale, Sunwell, Saltreach, Emberfall, the canopy camp, Vellmark and its rooms) every authored talk gets "Something else...": the way to the current quest step (Vellmark through `TownTalk`, elsewhere a compass direction to the step's NPC), the town's news (5 rumours each), idle lines with no quest on. **Folk shops** (`Editor/FolkTradeBuilder`, menu "Ashvale/Folk: shops for the towns' traders", run once): Hobb, Tobin, Elin, Old Pim, Talo, Gerd, Hilde (`shop_folk_*`).
- **14, the finished story**: a save with `GameEnd.IsComplete` shows "Story complete · played time · Level" on the title and in the slot list; it can't be loaded, only deleted or overwritten.
- **15, trade sounds** (`Audio/WindowSounds`, new SfxKinds ShopFood…Pour, synthesised): buying by item kind, selling coins, repair/upgrade, refusal; the service windows' choices (sleep, hot food, feeding, salts, whetstone, pouring).
- **16, Nyx with her wounded eye**: the scarred model was already made in Chapter XII (`Art/Chapter5/V_c12_nyx_scarred.fbx`); shown to the user as `Blender/previews/c12_nyx_scarred_34.png` + a face close-up `c12_nyx_scarred_face.png`. **Approved by the user as it is** (the cut scar stays, the eye shut).
- **17, Vellmark's room music** (append-only MusicKinds VmInn, VmHotel, VmFlophouse, VmCathedral, VmHall, VmWorks, VmGuildHall; recipes in `SynthClips.Music`, rendered with FluidSynth by `Tools/render_music.py` to `Resources/Audio/Music/<Kind>/`): `AudioDirector.RoomMusic(roomId)` picks one by `VellmarkInteriors.RoomId` (inns, hotel, flophouse, cathedral, hall + magistracy, smithy + warehouses, the Guild). **Approved by the user** after listening in `Tools/listen_vellmark_rooms.html` (git-ignored).
- **18, HDRI skies** (`World/SkyDome`, `Shaders/SkyBlend.shader`, `Editor/SkyImport`, `Resources/Sky/*.hdr` + `Ashvale Sky.mat`): 8 Poly Haven pure skies (CC0, 2k, downloaded with the user's OK). Each open-air scene has a day sky by mood (fair, desert, sea, overcast, misty); a dawn or dusk sky at the low sun, a night sky after dark, blended from `DayNightLighting.Apply`. Each HDRI has its own exposure (they differ up to 15x). The horizon fades into the fog colour, wider with clouds, storms and blinding rain. The camera goes to Skybox only while nothing is underground and no cutscene owns the camera, and is handed back to its solid colour otherwise. Checked in renders, not yet in a play-through.
- **19, the Arena's gates** (`CityKit.Arena(yaw)`): solid wall pieces and a gate facing the Guild, NavMesh rebaked.
- **20, people's sounds** (all CC0 from OpenGameArt, downloaded with the user's OK, in `Art/CREDITS.md`): `Ambience/Crowd` in Vellmark's streets by day, `Ambience/Tavern` in the inns, the flophouse and the Guild's hall, `Sfx/Laugh` and the existing coughs from someone near the hero every 14–32 s in towns (`Audio/PeopleSounds`), `Sfx/Greet` ("hm?") when you click someone. Footsteps already existed.
- **22, keep five** (`UI/KeepFiveWindow`, `WorldStash.PitCache`, `SaveData.pitCache`): when taken at the Ruler's Day, pick up to 5 things (worn gear too); they come back in Chapter VII (`ChapterItems.Tick`, after `WildwoodStory.Started`). Tested on the title: max 5, "Keep these" returns them. `PitCacheTests`.
- **23, planks**: −4 % speed each (at most −30 %), no running with 5+, can't be dropped in the hold, deck piles never expire. **24, passing out**: underfed = death; fed = wake where you fell at half energy. **25, the scroll** goes to the current chapter's town. **26**: Vellmark counts as town for fatigue. **27**: Odile pays finished jobs; the board shows "See Odile". **28/29**: one arrow per tracked quest. **30**: the belfry walk 5.5 m wide, gargoyles in waves of two.
- EditMode tests 310/310. A full play-through of the skies and the people's sounds was not done: the auto-mode guard refused making a test save slot, so the user's slot was left untouched.

## 2026-11-01 (late): right-click a map to walk there (the user)
- `UI/MapWalk`: right-click a spot on a map and the hero walks there himself, or as near as the ground allows (the nearest walkable point within 3–45 m; if no path reaches it, the end of the closest path, with a message). Walking yourself takes over at once. Messages when there's no ground or no way.
- Hooked in every map that shows where you are: the Map of Vellmark, the Sunscar map, Tobias's Saltreach sketch, Nyx's Wildwood map (another part of the wood: walks to this part's edge that way; in the hamlet it only says you're there), the Hollow / mine map (the floor you're on; another floor says so), the Hold Chart book (the deck you're on), and the round minimap (its disc now takes clicks, only the round part). Not Captain Holt's world chart (there's no walking across the sea).
- Compiles; EditMode tests 310/310. Not tried by hand in play (no test save slot this session).

## 2026-11-02: first trailer (cutscenes session)
- **Trailer v1** (90 s, 1080p30): `C:\Users\Administrator\Videos\Ashvale\ashvale_trailer_v1.mp4` (not in the repo). It's cut from Cutscene Gallery scenes of every chapter, with Cinzel title cards ("A Quiet Life", "Until the Sky Fell", "Across Sand and Sea", "Hunted to the Ends of the World", "Four Against the Throne"), the ASHVALE + "Coming to Steam" end card, and music Title → Wardens → FinalTheme. No gameplay footage yet.
- **Unity Recorder 5.1.7** added (`com.unity.recorder`, free, official). Recording was driven from MCP `execute_code` (no project script): it plays gallery entries by title, records each with a MovieRecorder, and hides the SKIP button and subtitles. The cut scripts and picks list are next to the video.
- **Found while recording** (not fixed):
  - **Gallery clock:** the gallery keeps the time of day between scenes. "The Fen Fire" sets 23:00, so Ruler's Day, The Fall, First Snow and The Way Down then play at night. **Fixed the same day:** `CutsceneGallery` stores the time of day it opened at (`startMinute`) and `ResetClock()` sets it again before each entry, so a scene that wants night (the Fen Fire) still sets its own. Checked in the gallery: Fen Fire 23:00, then Ruler's Day 08:05, then First Snow 08:03. EditMode 310/310 (the dungeon sweep's timing check failed once under load at 295 ms and passed on a rerun at 65 ms).
  - **Boxy hero:** in Greyspine (The Way Down) and the canopy, the hero's torso is a plain box. This breaks the "no blocky people" rule.
  - **The Ridge:** shows only fog and grass, not the Crown Mere, the island or the Keep.
  - **"She Stands in the Way":** for about 3 s the camera is inside a body.
  - **Ruler's Day:** no crowd in the streets.
  - **The Tree Leans:** without the night storm it plays as plain day.
  - **The Opening:** waits for the Gravesong clicks, so a gallery "Play all" stalls there.
- Saves byte-identical, slot 1, Title open.

## 2026-11-02: the world prologue planned (planning session; design only, nothing built)
- `ashvale-prologue-plan.md`: a ~80 s intro (first planned at 2 min) before Chapter 0, text cards over 3D shots, no voice.
- The user's base: four councillors shared Aldane around an empty throne; violet-crystal experiments made the three
  artefacts (Sceptre of Shades, Ember of Night, Gravesong, which rejects her hand); an unknown hooded figure overthrew
  the council in one night and sat on the throne. She is never shown or named; the player will take her for Vane.
- Shots: the world flight (plains, mountains, desert, sea, Vellmark, jungle, the Capital), the four councillors, the
  experiments, the coup, the new ruler → ASHVALE → Chapter 0.
- Order agreed: the prologue first, the final trailer after (trailer v1 exists).
- Card text chosen by the user (seven cards, incl. "And between their borders, the people went hungry.").
- Music chosen: a new track "Prologue" (the title theme, warm → thin and lonely → a low drone with a hint of Morwen's
  theme); silence at the violet gleam, then one heavy chord on ASHVALE.
- Web research on good intros (short, mystery over explanation, repeat clues 2–3 times, skippable): the user chose to
  echo the prologue's clues in the game (proposed places in the plan's "Echoes in the game").
- Length cut to ~80 s. The same intro is Steam's promo: the second trailer ("Story trailer") after a gameplay
  trailer; a 3 s cold open from the coup; the world flight in 2–3 s cuts; the Steam version adds 10–15 s of gameplay
  flashes before ASHVALE and a "Wishlist on Steam" card. In the game it ends on ASHVALE → Chapter 0.
- Open: building it (Cutscenes session, on the user's word); planning trailer v2 (gameplay).

## 2026-11-02: Steam trailer v2 planned (planning session; design only, nothing built)
- `ashvale-trailer-plan.md`: the gameplay trailer, Steam's first video. The Story trailer (the prologue's Steam
  version) comes second.
- The user's choices:
  - ~90 s, footage only from Chapters 0–VIII (no IX+, no Morwen, no deaths);
  - no text but the end card (ASHVALE + Wishlist on Steam);
  - the user plays and Unity Recorder records;
  - a new "Trailer" track on the title theme.
- Shot order: the core loop at once (Mossfang Hollow), the loop again (Sunscar), one place per shot for variety, then
  the bosses and big moments.
- Before recording, fix the boxy hero torso in the Greyspine and canopy scenes.
- **Later the same day (the user):**
  - trailer v2 waits until the game is finished;
  - the intro is built now by the Cutscenes session, with as much unique content as possible: a new world scene for
    the flight, new councillors, chairs, workshop and hooded figure;
  - reused: the Throne Hall (XII), the "Her past" village (XII), the crystal mine (VIII) and the three artefacts (XII);
  - the details are in the prologue plan's "What is new and what is reused".

## 2026-11-02: the world prologue (cutscenes session; Docs/Ashvale/ashvale-prologue-plan.md)
- **What it is:** ~87 s before Chapter 0's opening, text cards over 3D shots, no voice. It plays on every new game, can be skipped, and is on the Cutscene Gallery's Chapter 0 page as "Aldane (the prologue)" (SeenAs key "Aldane").
  - **Beats** (they follow the music's clock): the cold open; the world at dawn in seven cuts; the councillors, the empty throne and the hungry village; the mine, the workshop and the three artefacts (Gravesong flares at the reaching hand); the coup by night; the hooded figure on the throne, its violet gleam; then silence and ASHVALE.
  - **The seven card texts** are the plan's final ones.
  - **The figure** is never shown or named.
- **User's choices (2026-11-02):** a new "Prologue" scene; the councillors get no names for now; one approval stop for the models and the music; the Steam "Story trailer" comes later.
- **New models, approved by the user in one batch:**
  - **People:** `Blender/tools/prologue_people.py`, run with Nyx.blend, on the Chapter XII tools. It makes `V5_c0p_councillor_plains/_mountains/_sands/_sea` and `V5_c0p_hooded`. The figure's face is a black void; its violet gleam is the `A_c0p_hooded_gleam` child, off until the throne. Menu "Ashvale/Prologue/Build the prologue's people".
  - **Props:** `Blender/tools/prologue_props.py` makes `Art/Resources/Prologue/PRP_*`: the four high chairs (each part of the land's colour and crest), the workbench, the burnt bench, the tool rack, the crucible, the cracked crystal, the scorch mark, the shelf of jars, the cloth table, the cobweb and the dust sheet.
  - **The world:** `Blender/tools/prologue_world.py` makes `PRW_*`: the whole land of Aldane as one model, 800 × 560 m, laid out as on the world map. Its pieces are Land (seven ground materials), Water, Forests, Jungle, Towns (Ashvale, the cottage, the Hollow, Sunwell, Saltreach, Vellmark, the Pit), Capital (the island, three walls, the Keep), Ship, and `PRW_Mark_<Place>` empties. In Unity, Blender +X/+Y come in as −X/−Z; the scene uses the marks, so this doesn't matter.
  - **Previews:** `Blender/previews/prologue_people.png`, `prologue_props_small.png`, `prologue_world_sheet.png`.
- **Music:** `Tools/render_prologue_music.py` makes `Resources/Audio/Music/Prologue/music_prologue.ogg`, one 87 s piece rendered with FluidSynth like the others. It is not a MusicKind: the scene plays it itself so that the shots stay in time.
- **Scene** "Ashvale/Prologue/Build the Prologue scene" (`Editor/WildwoodBuilder.Prologue.cs`) builds `Scenes/Prologue/Prologue.unity` and adds it to the Build Settings.
  - The world is at the origin, with a dawn sun, three ships on the Pale Sea, and the councillors' four spots on the map itself (the plains by the lake, the Greyspine's foot, the dunes by Sunwell, the shore by Saltreach).
  - Past the fog: the Throne Hall long ago (Chapter XII's hall pieces, dusty, the four chairs below the dais), the village and the mine as in "Her past", and the new workshop.
  - `Cinematics/PrologueStage` holds the marks and starts the scene on a new game. `Cinematics/PrologueScene` is the cutscene itself.
  - **Other code changes:** `Cutscene.Card()` (a line of narration low on the picture); `GameSession.PrologueScene` / `ArrivePrologue`; `BeginNewGame` now travels to the prologue first, and `PrologueStage` opens Chapter 0 when it ends or is skipped (flag `prologue_seen`); no saving in the prologue.
- **Checked:**
  - In the gallery, recorded twice. The fixes after the first take: a dawn sky, the camera kept out of the figure's back and out of the crystals, and ASHVALE drawn over black.
  - A new game on test slot 4: Title → the prologue → SKIP → the homestead and "Nothing Ever Happens Here".
  - EditMode tests. The saves stayed byte-identical: the user's slot files were read-only during the test, and `seen_cutscenes.json` (which the test marked "Aldane") was restored from the backup. Slot 1 is active, Title is open.
- **Not done yet:**
  - The Steam "Story trailer" (the user: later).
  - The gameplay flashes.
  - The "echoes" in the chapters (each needs the user's OK and the chapter's session).
  - A full watch of the final cut by the user.

## 2026-11-04: backlog job 37, the world story's stale text fixed (Story line planning; docs only)
- `ashvale-world-story.md`: "The spine" now says Vane is only a puppet and Morwen Aldane is the final foe (Chapter XII's
  stale "final fight (Vane)" note trimmed too); open question 3 marked decided (Nyx Calloway, a stolen government
  secret); in "Proposed ideas" the razed-Ashvale and Lira-plant ideas are struck through with what Chapter IX decided.
- Job 37 removed from `ashvale-backlog.md`. No code or scenes touched.

## 2026-11-04 (later): the world story's other stale spots fixed (Story line planning; docs only; the user: "Yes, fix them")
- `ashvale-world-story.md`: Chapter 0 row (own horse and cart, no carriage; the homestead becomes the base in IX);
  VIII row ("Time to go home" instead of "Ashvale burned"); the map and route (the canopy camp W of the Capital
  instead of a NW fortress); "Proposed ideas" (X fortress and Ch 0 carriage struck through); open questions 1, 4 and 5
  marked decided, 7 trimmed. Still open: 2 (is the hero special), 7 (the home's name), the fishing-rod callback, and
  the Saltreach/quartermaster ideas.

## 2026-11-04: backlog jobs 38, 9, 10, 12 (backlog session)
- **38, shader warm-up:** `Shader.WarmupAllShaders` raised "incompatible keyword space" asserts on every URP shader
  (Unlit/Baked Lit/Lit/Wind Lit/Particles), as seen in the editor on DX11. `UI/LoadingScreen` now warms up the recorded
  collection `Art/Resources/ShaderWarmup.shadervariants` (`LoadingScreen.WarmupCollection`), 24 variants a frame behind
  the boot card, still only on DX11/OpenGL.
  - New `Editor/ShaderWarmupRecorder` with the menu **Ashvale › Shader Warm-up**:
    - **Save Tracked Variants** writes what the editor drew this session and merges it with what was saved before;
    - **Clear Tracked Variants** clears the editor's list (the saved file stays).
  - First save: 131 shaders, 245 variants. Warm-up of all of them: 0 errors, 0 warnings.
  - A variant not in the file still compiles the first time it is drawn.
  - Left: check a standalone DX11 build's `Player.log`; re-save after long play-throughs.
  - The first warm-up in the editor compiles the missing variants, which froze the editor for about a minute. A player
    build has them precompiled.
- **9:** already done on 2026-10-27 (`SynthClips.BakeAll` on a worker).
- **10:** dropped (the user: leave Chapter V's `CityChase` as it is).
- **12:** `Assets/Screenshots` (94 files) went to the Recycle Bin; it was already git-ignored.
- Handed to other sessions (the user's choice): 1, interiors → Chapter V; 31–36 → cutscenes; 37 → Story line planning
  (done there).
- EditMode tests: 310/310 pass.

## 2026-11-04: backlog 31–36 done (cutscenes session; the user's go-ahead via the backlog session, confirmed here)
- **31, the hero's worn gear as real models.** Every hat, helmet, mask, coat, robe, cloak, glove, boot and pendant (62 items) was simple Unity shapes; now each is a Blender model.
  - The tool is `Blender/tools/worn_gear.py`, run with Nyx.blend. It builds each piece round the hero's own KayKit body and parents it to the bones it moves with: head, chest, hips, upperarm, hand, lowerleg, foot.
  - The colours are each item's icon colour (`worn_gear_items.json`, read from Data/Items).
  - Previews: `Blender/previews/worn_{heads,torsos,hands,feet,faces,necks}.png`. Approved by the user.
  - The models are in `Art/Resources/Worn/<item id>.fbx`.
  - `Player/WornGearVisuals.Dress` now moves each piece onto the same KayKit bone of the body it dresses. The pieces keep their place on the bone, and the materials are turned into the game's lit ones (colour, metal, glow).
  - The old shapes remain only as a fallback, for a Kenney body or an item without a model.
  - Checked in play: six heroes in full outfits, front and back.
  - **For a new worn item:** add it to `worn_gear_items.json` (or re-run the JSON step) and to the slot's builder in `worn_gear.py`, then run `export_item("<id>")`.
- **32, "The Ridge"** now shows the Capital on its island. The scene turned the fog off, but `DayNightLighting` turned it back on every frame.
  - New `DayNightLighting.FogOff`, which `Cutscene.Restore` clears.
  - The last shot no longer stands in Vaelor.
- **33, "She Stands in the Way":** Vaelor's shot is now filmed from in front of him, not from inside him.
- **34, "Ruler's Day":** the opening has its own festival people: 16 walking up Lantern Way from the harbour, a crowd round the square's stalls and another at the games. The gallery dresses Vellmark for the festival scenes (Ruler's Day → Taken) with the festival flags, and plain for the harbour and the parting.
- **35, "The Tree Leans"** sets its own night, wherever it plays: 23:30, the moon behind the storm, rain, and the fire climbing the trunks below with its light coming up. On its end it hands back to the fall.
- **36, "The Opening":** in the gallery the Gravesong clicks happen by themselves, so the scene and "Play all" run through. In the game nothing changed.
- **Checked:** all five scenes recorded from the gallery. EditMode 313/314: the one failure, `NpcSchedules_NameSpotsThatExist`, is the Chapter V session's new `npc_c5_vis_*` visitors, whose spots (`vm_vis_away`, the room doors) aren't in a built scene yet. It has nothing to do with these changes. Saves byte-identical, Title open, slot 1.

## 2026-11-04: backlog job 8, creature skins (backlog session; triplanar, the user's choice over Blender UV bakes)
- The creatures' metaball and skin bodies have no UVs, so their detail is projected in model space on three axes:
  - new shader `Shaders/CreatureLit.shader` ("Ashvale/Creature Lit"), URP Lit lighting, shadows and fog;
  - `_BaseMap` = grey detail ×2 × `_BaseColor`; `_BaseMap_ST.x` = tiles per unit; `_OcclusionStrength` = detail
    strength; `_BumpMap` / `_BumpScale` = whiteout-blended normals. The Lit CBUFFER is kept.
- `Editor/CreatureTextureBaker` (**Ashvale › Bake Creature Textures**) bakes linear 512² tiles into
  `Art/Textures/Creatures/`: Fur (strands and clumps), Chitin (plates and seams), Stone, Scale (domed rows) and Hide
  (wrinkles and pores).
- `Editor/CreatureSkins` (**Ashvale › Apply Creature Skins**, idempotent):
  - classifies each FBX slot by name; a colour patch (Dark, Pale, Spot, Band, Belly...) takes the model's main skin;
  - makes `Art/Creatures/Skins/<model>/<slot>.mat` with the slot's own name, colour and shine;
  - remaps the FBX slot to it, with tiling scaled by model size.
  - Result: 36 models, 87 slots. Eyes, teeth, claws, marks, wings, fins and ghost Ecto stay plain. The 4 Chapter IV
    prefabs are untouched.
- Slot names are unchanged, so `CreatureVisual`'s tint by name, the Ghost swap, the sandworm and the cutscenes keep
  working; every place that loads the FBX gets the skin.
- Before / after sheet: `Docs/Ashvale/Sheets/creature_skins.html`. **Approved by the user (2026-11-04).**
- EditMode tests: 313/314 in this session's run. The one failure, `NpcSchedules_NameSpotsThatExist` (the npc_c5_vis_*
  spots), came from the Chapter V interiors work in progress. That session had already fixed it (scene rebuilt 16:39),
  and its own run passed 314/314.
- Note for every session: this editor has "Recompile and continue playing" on. Don't change scripts while another
  session is in Play mode.

## 2026-11-04: Vellmark's interiors, each building its own (backlog job 1, Vellmark part; Chapter V session)
The user's go-ahead came through the backlog session. Decided with the user (also in `ashvale-interiors-plan.md`):
- one Vellmark base set plus each building's own pieces;
- the shells are Blender too;
- visitors walk in and out;
- some doors keep hours with a "closed" message, and the inns never close.
- **Blender** (`Blender/Vellmark_Interiors.blend`, made by `Blender/tools/vellmark_interiors.py` + `vellmark_furniture.py`;
  authored in Unity coordinates, exported to `Art/Chapter5/Interiors/`):
  - **11 shells** (`Shells/VI_Shell_<room>.fbx`: `_Floor`, `_WallN/W/E/S`, `_Door`). Each has its own floor (planks, flags,
    marble or slate checker), walls (plaster, brick, stone, damp), pointed-arch windows with stained glass, timber frames,
    columns or pilasters, the door's arched frame and a door leaf.
  - **72 pieces** (`VI_*.fbx`):
    - the base set: chair, table, round table, bench, stool, candelabrum, chandelier, shelf, rug, barrel, crate, wall lamp;
    - the Drowned Gull: barrel tables, a plank bar on barrels, a fish-smoke hearth, nets, ship's lanterns;
    - the Crown & Anchor: a carved bar, long tables, a spit hearth, a keg rack;
    - the Broken Blade: an iron-bound bar, a boar trophy, a weapon rack, an arm-wrestling table, a notice board;
    - the Sovereign: a gilded desk, the key board, velvet armchair and sofa, a chandelier, the portrait of Aurelian Vane,
      plants, a side table;
    - Rook's Rest: pallets, a broken stove, the keeper's cage, a drip bucket, a crate table;
    - the Cathedral: pews, the altar, the tide-bell, the shell font, votive candles, a lectern;
    - City Hall: a counter with a grille, clerks' desks, ledger shelves, the queue posts, the tax notices;
    - the Magistracy: the raised bench, the dock, public benches, the scribe's desk, the witness stand;
    - the warehouses: crate stacks, sacks, the hoist, a tally desk, rope, a hand cart;
    - the smithy: the forge with bellows, an anvil, a quench trough, blade and horseshoe racks, a grindstone;
    - the Guild: the great quest board (ranks E→S), the registration desk with the Ledger, the map table, the trophy wall,
      leather armchairs.
  - URP materials: `Art/Chapter5/Interiors/Materials/VI_*` (the palette is in the builder).
- **Unity** (`Editor/VellmarkInteriorsBuilder`, menu "Build the Vellmark interiors"; it now also remaps the materials):
  - Every room is laid out again with its own pieces. The colliders are invisible boxes.
  - Fires crackle and give light; candle and lamp lights are added.
  - The wall fade uses the shell's walls, and the door fades with the south wall.
  - The guild hall's board still opens the job board (`GuildBoard`).
  - Hettie's and Odile's spots are unchanged.
  - A few of the indoor folk moved to stand clear of the new pieces (same ids).
- **Visitors** (34 new `npc_c5_vis_*`, 3–4 per building, with their own hours):
  - Who comes when: sailors at the Gull in the evening, petitioners in City Hall's queue by day, lodgers at Rook's Rest at
    night, adventurers at the Blade late, worshippers at prayer times...
  - Their schedules name `vm_vis_<room>` (in) and `vm_vis_away`.
  - `VellmarkInteriors` walks anyone who arrives while you're there in from the door to a free visit spot
    (`vm_vis_<room>_<n>`: beside a table, in a pew, in the queue). When their time is up, they walk out and the door
    sounds. Anyone already there when you come in is standing at their place.
  - The city folk who go into a building (BuildingVisits) now walk in and out the same way.
  - They talk through TownTalk, like the staff.
- **Opening hours** (`City/OpeningHours`, through the new hook `Doorway.Locked`, registered by VellmarkManager):
  - City Hall and the Magistracy 8–18, the Smithy 7–20, the Warehouses 6–20, the Cathedral 6–22, the Guild's hall 7–23.
  - The three inns, the Sovereign and Rook's Rest are always open.
  - A shut door rattles its latch and says e.g. "City Hall is closed. Opens at 8:00."
  - It opens anyway when a quest you have on points inside (`QuestWaypoint.Where`), so a quest never sticks.
- Tests: `VellmarkInteriorsTests` (4). EditMode 314/314.
- Renders for the user's approval, all in one batch: `Blender/previews/vi_kit_*.png` (pieces), `vi_shell_*.png`
  (shells in Blender), `vi_room_*.png` (each furnished room in Unity, from the game's camera side).
  **Approved by the user** (2026-11-04), as they are. Sheet: `Docs/Ashvale/Sheets/vellmark_interiors.html`.
- **Play-tested** (a copy of slot 1 in slot 4; the user's saves were backed up and kept read-only, and they compare
  unchanged; slot 4 was deleted afterwards):
  - At 2:38, City Hall, the Smithy, the Cathedral and the Guild said they were closed; the Drowned Gull was open.
  - With "A Note on the Board" active (see Odile), the Guild opened and City Hall stayed shut.
  - In the Gull at 19:00: the 3 staff, 4 city folk and 3 visitors stood at their places.
  - At 20:00 Corny Haig came in at the door and walked to his place.
  - At 21:00 Walt Brine walked out and was gone.
  - The visitors talk (TownTalk).
  - The closed message now reads "The Smithy is closed…", "City Hall is closed…".
- **Next:** the audit of every other chapter's interiors (backlog job 1, part 2), one chapter at a time, with that
  chapter's session.

## 2026-11-04: animation review (planning session; nothing changed)
- The user asked for a careful review of every animation, in gameplay and in cutscenes: realistic, and clear at a glance.
- The findings are in `ashvale-backlog.md` as jobs 39–49.
- The main ones:
  - everyone runs: the Run threshold is 0.75 m/s, and townsfolk walk at 1.9 m/s;
  - feet slide: no playback speed is matched to the movement;
  - one Interact clip stands in for about 25 actions;
  - every fall is the backward Death_A, and getting up snaps in 0.2 s;
  - sitting snaps, and the chair pose floats by campfires;
  - no body movement for spells, items, pickups or hits;
  - one attack for every weapon.
- Checked in code and data, with the key clips viewed in Unity. No play mode was run and the saves weren't touched;
  Title is open.
- **Checked in play the same day** (the Vellmark and Spider Queen test scenes, test slot 4):
  - the user's save files were set read-only for the test, and were byte-identical afterwards;
  - slot 1 was set again and Title was left open.
- What it confirmed:
  - townsfolk run at 1.9 m/s;
  - grounded feet slide (the hero about 2.1 m/s at 4.4 m/s, the townsfolk about 0.9 m/s);
  - the sword twists up to 129° in the hand during an attack;
  - the cobra slides as a stiff coil, and the wolves' legs are stiff sticks.
- Backlog 40, 45 and 48 were updated with these results.

## 2026-11-04: animations fixed (backlog 39–48; the user: "eik taisyti")
The user's order: fix everything KayKit clips can do; the new clips come later, made in Blender; work in one go.

**The shared moves** (`Editor/KayKitAnimations`, menu "Ashvale/Animation/Upgrade every KayKit character"):
- 148 of the 151 KayKit people had 12–14 clips each, bound to their own rig root.
- Now one shared library of 39 clips at `Art/Animations/KayKit` (25 MB, keys thinned):
  - made from V_c1_elin's full set, bound to a rig root named `Rig`;
  - every bone's rotation and offset, the same curves on every KayKit body;
  - each body's Idle now stands its toes where its own old Idle did, to within 1 mm, and the walk to within 7 mm
    (`ToeGap` guards this on rebuilds).
- Every V5 prefab's rig root was renamed to `Rig`, and every controller was rebuilt in place (the same assets).
- The new states:
  - walk and run with `MoveScale`;
  - an attack per weapon (`AttackKind` 0–7);
  - sit down and stand up on a chair or on the ground;
  - fall back (Die), fall forward (DieB), lie down, get up (`Lie_StandUp`);
  - Hit, Cast, CastLong, UseItem, PickUp, Dodge, Chop.
- `VellmarkVisualsBuilder.Rigged` runs the upgrade after each rebuild.
- Left as they were: Kael, Mira and Ysolde (other skeletons) and the Chapter IV rigs.

**CharacterAnimator:**
- Run starts at 1.8 m/s.
- Each clip plays at the body's own pace: the clip's ground speed (Walking_A 0.62, Running_A 3.10 m/s at BodyScale)
  × `MoveScale`.
- A flinch when hurt, the attack chosen by the weapon, a cast with each skill (`SkillCaster.Casting`), a use-item move
  (`HeroInventory.Consumed`).
- Picking up from the ground and reaching for other things (`PlayerInteraction` → `UseThing`); none for people, doors
  and stairs.
- A stale Revive or Stand is cleared.
- Townsfolk walk at 1.4 m/s (was 1.9).

**The held weapon:** `GripAligner.followHand` on KayKit hands. The hold is set once at rest, then it turns with the hand,
and there is no extra chop.

**Cutscenes** (`Player/AnimCue` fires a trigger with a fallback for older controllers):
- `Walk()` turns smoothly, and a quick hop backwards is a Dodge.
- Flowers are laid low (PickUp), and the crown is picked up off the floor.
- Ezra falls forward (DieB). Vaelor lies down (LieDown). Ezra and the hero drop down beside the dying (SitFloor).
- Crouching by the fire and Varek reading the ground (SitFloor). Nyx sits on the Pit's floor (no lowered chair pose).
- The pickaxes swing (Chop). Wren lifts the boards (PickUp). The map comes out of the pack (UseItem).
- Nyx's "stretch" Cheer is gone.
- `SitPose` uses the actor's own sit clip (the shared one bound to one rig only).

**Creatures** (`CreatureVisual`):
- a swinging leg lifts off the ground;
- snakes, and the crocodile built as one, wind from side to side.

**Checked:**
- EditMode 319/319 (the new `CharacterAnimationTests`, 5).
- Review sheet: `Docs/Ashvale/Sheets/animations_2026-11-04.png`, the hero in the new moves. Each row has six frames:
  sit on the ground, sit on a chair, lie down, get up, fall forward, pick up, use an item, cast, 2H chop, tool chop,
  dodge back, flinch.
- In play (Vellmark test scene, test slot 4, the user's saves read-only and byte-identical after, slot 1, Title open):
  - the walking townsfolk are in Walk (before, all ran);
  - the hero's run plays at ×1.41 and the townsfolk's walk at ×2.26, which matches their speed;
  - the sword turns 0° against the hand during an attack (was 129°);
  - with a staff the attack is a spellcast;
  - the wolf's legs lift, and the cobra winds.
- The foot-slide measurement in play stayed noisy, so it is not used as proof.
- Not done: the cutscenes were not watched one by one (backlog 53).
- What's left: backlog 49–53 (Blender clips for hugging, crying and the rest; a rigged snake; two-part creature legs;
  the Chapter IV rigs; watching the cutscenes).
- **Approved by the user (2026-11-04, "Approve")**: the new moves as shown on the review sheet.

## 2026-11-05: Chapter V bug: the chase began far from the arena (Chapter V session; found in the user's game)
- Found in the user's game: after Ezra's attack in the final, the city chase began with the hero at (798.7, −7.3), off the NavMesh, about 600 m
  from the chase's first light. "Caught" sent him back there, so the chase couldn't be played. The game coding session
  rescued that game by hand.
- **Two fixes:**
  - `CityChase.Start` puts the hero in the arena, where Ezra's attack stands him (`StartPlace`), unless he is already
    in the ring. The chase's start and every "Caught" reset are there.
  - On a load, `VellmarkManager.Update` used to run `RulersDay.Tick` a frame before its `Start` placed the hero. The
    chase began, then the load moved the hero to the save's spot, or to the pier when that spot had no NavMesh. The
    ticks now wait until the hero has been placed (`placed`).
- Play-tested on slot 4: a copy of slot 1 with the attack's flags and the hero saved at (798.7, −7.3). The load
  starts the chase with the hero in the arena at (39.5, 112.5), on the NavMesh, and the reset point is the same. The
  user's saves were read-only during the test and compare unchanged; slot 4 was deleted. EditMode 319/319.
- The user's slot 1 itself (saved 22:16, in a Vellmark building) has no attack flags, so its next load doesn't start the
  chase.
- **Same day, the user: "take away the quest arrow and make it so you follow an arrow, not a point":**
  - While the chase runs, the tracked quests' arrows step aside. One gold arrow, the quest arrow's look, labelled
    "Run" and the metres, points at the next chase spot. It sits over the spot when the spot is on screen, and at the
    screen's edge otherwise. It isn't clickable to walk.
  - Implemented as `UI.QuestCompass.Leading` / `LeadAt` / `LeadTitle`, set by `CityChase.ShowMarker` and cleared by
    `StopLeading` (the end, `Finish`, `OnDestroy`). It shows even without the map of Vellmark.
  - The glowing ground patch and its light are gone. The opening line now says "follow the arrow".
  - Play-tested on slot 4: the chase started in the arena with one "Run · 20 m" arrow, no quest arrows and no glow.
    At the first spot the arrow moved on to the next. EditMode 319/319; the user's saves compare unchanged.
- **Later the same evening (the user), stopped mid-way, to continue tomorrow:**
  - **No tiring in the chase** (the user: "when the guards are chasing"; a collapse there killed the hero and the
    tournament came round again). `Survival.HeroSurvival.FatigueHeld` is set by `CityChase.Start` and cleared by
    `StopLeading`; hunger goes on as usual.
  - **A roof spot looked unreachable:** the user stood on the ground under the roofs while spot 10 was up on them.
    Every spot is on the NavMesh and each one is reachable from the one before. The hero had come down off the roofs
    and the chase didn't notice. Their game was helped by hand: the hero was put at the ladder's foot (spot 9).
  - **The arrow now finds the ladder** (the user's choice over an automatic reset): with the next spot on another
    level (more than 2.5 m up or down), it points at the ladder end on your own level that you reach soonest by
    NavMesh path, labelled "Climb" or "Down".
  - 2026-11-06: EditMode 319/319. Play-tested on slot 4:
    - during the chase `FatigueHeld` is on and fatigue stood still (0.129 → 0.129);
    - with the hero on the street under the roofs and spot 10 up on them, the arrow read "Climb" and pointed at the
      ladder's foot (-40.9, 52.9).
    The user's saves compare unchanged; slot 4 was deleted.

## 2026-11-06: Chapter V: Ruler's Day's market and games, a dark night city, no tournament spoilers, a bigger job board (Chapter V session; the user's list)
- **The chase:** fatigue is set to half when it starts and held there (the user: "let it stay at 50").
- **Night** (`VellmarkBuilder`, `CityKit.Lamp`, and the Vellmark scene patched directly):
  - the moon is 0.08 → 0.03 and the night ambient (0.03, 0.035, 0.06) → (0.012, 0.014, 0.026), so the city's edges
    go dark;
  - the 113 street lamps are 3.6 → 4.6 bright and reach 13 → 15 m, so the streets are pools of light.
  - Forward+ (no per-object light limit) was already on.
- **No spoilers:** the Ruler's Day quest steps no longer name your opponents ("Day 2, 9 bells: Round One (the herald at the
  arena gate names your opponent)", "…the quarter-final", "…the semi-final", "Day 3, 15 bells: the final"). After the
  semi-final, the message no longer names Rennick. Changed in the asset and in `VellmarkAct3`.
- **Job board** (`UI/JobBoardWindow`): 840 wide (was 600), rows 124 high, text 19 pt (was 14), buttons 18 pt.
- **Ruler's Day market** (`Editor/VellmarkFestivalMerchants`, called by `VellmarkAct3Festival`):
  - The square's ring has 14 stalls, and 8 of them have stallholders. The festival used to add 6 stalls squeezed in behind the ring
    (the user: "random, behind other stalls"). Those are gone.
  - Now the festival's sellers keep the ring's 6 empty stalls, so on Ruler's Day all 14 are kept (play-checked):
    - Mother Pell's griddle;
    - **Corvo Lir**, swordsmith of Port Lir: Lir Longsword (26 dmg, Str +4), Corsair's Sabre (16, crit 6 %, Dex +2),
      Tidecaller Staff (mana +40, regen +0.8);
    - **Ingrid Highmoor**, armourer: Scale Hauberk (armour 11, HP +30), Plumed Helm (5), Gauntlets (4, Str +2), Riding
      Boots (4, Dex +2);
    - **Esmé Faraday**, jeweller: Lion Amulet (Str +3, Vit +3), Moonstone Pendant (Int +4, mana +30), Hawk's-Eye Charm
      (Dex +3, crit 3 %);
    - **Aldous Fen**, alchemist: Greater Healing / Mana Draughts and others;
    - **Hassan Saffar**, spice trader: spiced wine, fig cake, saffron bread, dates, tea.
  - The gear is one step above anything else sold in Vellmark, a little under the semi-final's prizes. It costs
    480–900 g, and the weapons need 12 of their role's attribute. All new ids (`item_c5_fest_*`, `item_fest_*`,
    `shop_vm_fest_*`, `npc_c5_fest_*`).
  - **Blender models** for the 10 pieces of gear:
    - worn: `worn_gear.py` + `worn_gear_items.json` → `Art/Resources/Worn/item_c5_fest_*.fbx`; previews
      `Blender/previews/fest_worn_*.png`;
    - held: `Blender/tools/c5_fest_weapons.py` → `Art/Resources/HeldWeapons/`; preview `c5_fest_weapons.png`.
    - **Approved by the user** (2026-11-06), as they are.
- **Games:**
  - The result no longer vanishes as a small toast. It stays big over the game for 4.5 s ("YOU WIN!" / "NO PRIZE",
    what you scored, what it takes to win), with a cheer and coins or a groan (`FestivalGames.Result`).
  - **A third game: Nimble Nell's cups** (`UI/ShellGameWindow`, action `vm_shell`, `npc_c5_cups`). You find the pea in
    three rounds, each faster than the last. You can take your winnings after any round: 9, 18, or the 45 g purse.
  - Her stall is north of the games, clear of the market ring.
- **Crowds:**
  - `NpcSpot.spread` (new) is a place several people share. Each stands somewhere of their own round it, the same each
    time (`NpcBrain.SpotPos`).
  - `Editor/VellmarkCrowds` sets the spread on shared street spots (not homes, doors, stalls or work spots).
  - The festival's visitors now watch the games from `vm_fest_crowd` (3.5 m spread), not from the keepers' own spots.
    Play-checked: the six stood apart.
- Rebuilt with "Add Act 3 (Ruler's Day) to the open Vellmark". The user's saves were read-only during the tests and
  compare unchanged. EditMode 319/319.
- **Not play-tested:** the games' new result screen, Nell's cups, and how the night looks out at the city's edge (only one
  street was checked at night).
- **Later the same day (the user): the chase.**
  - Nothing can be used while it runs: no talking, no job board, no doors. It says "No time — run!", through the new
    hook `Interaction.PlayerInteraction.Refuse`, which `CityChase` sets and clears.
  - **Hunger too stands still at 50 %** (`HeroSurvival.FatigueHeld` now holds both). Nothing builds or recovers while
    it's on.
  - **A story save when the chase starts** (`SaveCheckpoint`, "Game saved"): the hero is in the arena with the attack's
    flag set, so a load or a death starts the chase again, not the final. Every other save stays off while it runs.
  - Play-tested on slot 4: the slot was saved at the chase's start in the arena with `ch5_ezra_attack_seen`; fatigue and
    food stood at 0.500; talking to Mira was refused with "No time — run!". EditMode 319/319; the user's saves compare
    unchanged; slot 4 was deleted.
- **Same day, later (the user: "I can't climb up"):** at the chase's first ladder (spot 9 → 10, onto the roofs) the hero
  stood at the ladder's foot and never went up. A click on the roof most likely doesn't reach it as walkable ground. The
  user's game was helped by hand: the hero was put on the roof at the ladder's top.
  - **The fix is written but parked** (`scratchpad/ladder/CityChase.fixed.cs`), because the user was in Play mode with
    "Recompile and continue playing" on. At a ladder's end on your level, with the next spot on the other level, the
    hero climbs by himself (`CityChase.ClimbIfAtLadder` / `Climb`: the same hand-over-hand path as the links, input held,
    no catching halfway up).
  - Installed after the user stopped.
  - **When you're caught, the clock goes back too** (the user): the time you reached the last spot is kept
    (`safeMinutes`) and restored with the position.
  - Play-tested on slot 4: walking to spot 9 (the ladder's foot) climbed the hero onto the roofs by himself. The arrow
    then read "Run" to spot 10. Two hours added and a catch set the clock back to the spot's time, and he climbed again
    from the foot. A guard followed onto the roofs (crossing a jump towards him). EditMode 319/319; the user's saves
    compare unchanged; slot 4 was deleted.
  - The route after the climb (the user asked): spots 10–15 across the roofs (two jumps and the plank), 16 down the far
    ladder into the alley, 17 the end, where Captain Hask waits (the capture and Chapter V's end).
- **Later (the user): the end of the chase, and the final.**
  - **The five things are hidden before the capture plays**, not after it. At the last spot the guards are taken away,
    so they used to keep swinging while you chose. The Keep-Five window opens, and the capture scene plays once you
    choose (`CityChase.TheEnd` → `RulersDay.KeepForThePit`). `RulersDay.Captured` then uses that choice and doesn't ask
    again.
  - **Moving at the start of a Ruler's Day bout:** the herald's intro starts the fight from its own ending. The base
    cutscene then put back the input-held state it had found from the preparation stage, and cleared the fight music,
    so the hero stood still until Esc. `DuelController.AfterTheIntro` now frees input and starts the Boss music once
    the intro has really ended.
  - Play-tested on slot 4:
    - the final's intro, skipped, left input free with the Boss music;
    - reaching the chase's last spot opened the Keep-Five window with no enemy active and no scene yet;
    - "Keep these" played the capture, then the chapter's end card, without a second window.
  - EditMode 319/319; the user's saves compare unchanged; slot 4 was deleted.
  - Noticed: the user's slot 1 is now at Chapter V's end (`ch5_caught`).

## 2026-11-06: Chapter VI: the prisoner's full set (Chapter VI session; the user)
The user: the prisoner's rags must show on the hero and in the inventory as a full prisoner set, and none of it comes off.
- **Every slot he can wear except the two hands** (those stay free for the Pit's hands: weapons, the lamp, food). The user approved the list, then the models.
  - Helmet `item_prisoner_head_rag`, Face `item_prisoner_mouth_rag`, Chest `item_prisoner_rags` (as before).
  - Gloves `item_prisoner_manacles` (rusted cuffs, a few links of the snapped chain), Boots `item_prisoner_foot_wraps`.
  - Amulet `item_prisoner_tag` (a tin plate with his number), Rings `item_prisoner_twine_ring` + `item_prisoner_nail_ring`.
  - All `cannotRemove` (stuck in the Pit; from Chapter VII they come off like the rags, unchanged), value 0, armour 0–1, light.
  - The ids are new and permanent. `PitItems.PrisonerSet` lists them.
- **Items:** `PitBuilder.MakeRags` makes all eight (`MakeSetPiece`). It has its own menu, "Ashvale/Chapter VI/Make the prisoner's set (items)", so the Pit scene needn't be rebuilt. Assets are in `Data/Items/Pit`, added to `GameDatabase`.
- **Dressing** (`PitManager.DressAsPrisoner`):
  - Thrown in: whatever else is in those slots comes off, and the whole set goes on.
  - Loading a Pit save from before the set (not escaped): only the missing pieces go on, into empty slots.
- **Models:** `Blender/tools/worn_gear.py` (new branches in hat/face/glove/boot/neck) and `worn_gear_items.json` give 5 new `Art/Resources/Worn/*.fbx`. The rings have no model, like every ring.
  - Previews: `Blender/previews/worn_pit_set_{34,front,back}.png` and `worn_pit_item_prisoner_*.png`.
- **Not done:** no icons. The slots show the short labels (HR, MR, RG, MN, FW, NO, TW, NL), as the rags always did.
- **Checked:**
  - A test game on slot 4, thrown into the Pit: all 8 slots filled and stuck; 38 model pieces on the hero; the character window shows them all.
  - EditMode 320/320 (new `PitTests.ThePrisonersSet_FillsEverySlotButTheHands_AndNoneComesOff`).
  - Saves are byte-identical (they were read-only during the test). Slot 4 deleted, slot 1 set, Title open.

## 2026-11-06 (later): Chapter VI fixes from the user's play: the hidden hero, auto-save, hands and pockets, icons, darker scenes
- **The black Pit (the user's game):**
  - Chapter V's end hides the hero (`RulersDay.ShowEnd`, "in the cart"), and "Continue to Chapter VI" travelled with him hidden.
  - In the Pit `Hero.Current` was null, so the Pit took no spells (the old Q W E R stayed), gave no rags, saved nothing (the title stayed on Chapter V), and the camera showed black.
  - Fix: `PitManager.Awake` → `WakeHiddenHero()`: the hidden hero wakes, with his agent off until he's placed.
- **Auto-save at once:** a new Pit saves as soon as it's set up (`PitScenes.Checkpoint()` before the arrival scene). The title then shows Chapter VI (checked: `SavedChapter() == 6` right after).
- **The head rag sat over the eyes, and the nose poked through the mouth rag** (seen in a close-up). Both are refitted (`worn_gear.py`) and re-exported; face close-ups are in `Blender/previews/worn_pit_face*.png`.
- **Icons, all new and drawn by `Blender/tools/pit_icons.py`** (signed-distance shapes, no downloads, the user's wish: one style, none repeated). `PitTests` checks that each exists and none is shared.
  - The 5 Pit spells, in the badge style (they were white squares).
  - The 8 set pieces, in the item style.
  - 19 Pit things: 7 dishes, the blind fish, the meat from the dead, the jug, the antidote, the healing potion, 4 scrolls each with its own mark, and the shiv, bone club and chain.
  - Contact sheet: `Blender/previews/pit_icons.png`.
- **Hands and pockets** (the user: the old panel is "ugly UI", the hands are the C window's Main/Off, the two quick slots are pockets, no more slots; the user's answers):
  - New `UI/HandsOverride` (`HandPlace` Main/Off/Pocket1/Pocket2, `IHands`). While it's set, the C window's Weapon/Off-hand slots and the HUD's two quick slots show those places.
  - Click uses the thing, right click puts it down, drag moves it (a swap). A weapon stays in the main hand.
  - Keys 1 / 2 use the pockets (`HeroInventory` leaves them alone in the Pit).
  - `PitHandsHud` now implements `IHands` and keeps only the board button. The old panel is gone.
  - `PitThings` makes run-time item definitions so the Pit's things can be drawn: name, tooltip, icon.
  - Data: `PitData.heroPocket1/2` (new fields; older saves load with empty pockets).
  - `PitItems.Take` order: a weapon goes to the main hand; anything else to a free pocket, then the off hand, then the main hand. Also new: `Move`, `Drop(place)`, `UseOne(place)`.
  - Nyx gets two more choices: "Give her what's in my first/second pocket" (`nyx_feed_pocket1/2`; builder + `dlg_pit_nyx.asset`).
- **The scenes' light falls with depth** (the user: "deeper, less and less light; at the bottom completely dark"):
  - `PitScene.FillLight` = 0.9 × (`PitScenes.LightAt`)², following the floor in view. It is 0 at the Bottom.
  - The stage scenes' extra light (Bottom 2.6, Hungry 1.4, Rot 1.1, from 2026-10-28) is gone. At the Bottom only Nyx's eyes, the nest lamp and Ember light the scene.
  - Not yet watched at the Bottom.
- **Checked** on a copy of the user's own slot (Chapter V's end) in slot 4: card → Continue → Pit.
  - The hero is visible and in the full set, the spells are gone, the save was written at once (title chapter 6), and the old panel is gone.
  - The C window shows the set and the hands; the quick slots show the pockets. Take, swap, refused weapon move and put down all work.
  - Drinking was interrupted by a rat's bites, as designed.
  - EditMode: the full run was 320/321 (the one failure was the Nyx-actions test, which needed the two new choices); after that fix `PitTests` 25/25.
  - The user's saves are byte-identical (read-only during the tests); slot 4 deleted, slot 1 set, Title open.

## 2026-11-06 (evening): Chapter VI: a loot window, hover info, Save & Quit's blank frame (the user)
- **Save & Quit showed "no cameras rendering" for a moment**, in every chapter. `QuitToTitle` destroyed the rig and its camera in the same frame as `LoadScene(Title)`, and the title takes a moment to load. A black "Loading Camera" now holds the screen until the next scene is in (`GameSession.BlackUntilLoaded`).
- **`Pit/PitLootPanel`**, the Pit's loot window, laid out like the game's `LootWindow`. It replaces `PitSectorPanel` (deleted).
  - Each row has the icon, name and count, a button to eat, drink or read the thing where it lies, and Take. Clicking the row or the icon also takes it. Take all sits at the bottom.
  - It opens at:
    - a platform sector (walked up to, or clicked riding);
    - a body (right-click: its meat, which can be eaten or cut off to carry, plus what fell from its hands within 1.3 m);
    - a thing on the floor when more lies there (with one alone, the click still just picks it up).
  - It closes when out of reach, or when a body or floor spot is empty.
  - `PitBody`: `Interact` opens the window; also `EatHere`, `CutMeat`, `PoisonPerPortion`.
  - Unchanged: the "ate the dead" mark comes only from eating at the body, not from carried meat (a rat's meat is the same item).
- **Hover shows the numbers** (`PitThings.Tell`; the user chose to always show the poison):
  - portions, and +50 % food per portion;
  - drinks, and +35 % water per drink;
  - the antidote's 40 % and the healing potion's 50 %;
  - the spell a scroll teaches;
  - "Clean." or "Gone off: +X % poison each".
  - New `ItemDefinition.plainTooltip` (run-time only) drops the weight, price and bag-click lines for the Pit's things.
- **Checked** on a copy of the user's slot 1 (a Pit save) in slot 4:
  - Three things on the floor opened "On the Floor" with Eat/Read/Take; the tooltip read "3 portions. Each: +50 % food. Gone off: +12 % poison".
  - Take all filled both pockets and both hands (the scroll stayed: no room).
  - Quit to title: the loading camera went once the title was in.
  - Noticed (a test artefact, not a bug): loading a save in the same frame as `CreateRig` lets the starting kit (padded tunic, torch) land after the load. The real Continue waits two frames.
  - The user's saves are byte-identical; slot 4 deleted, slot 1 set, Title open.

## 2026-11-06 (night): Chapter VI: bigger floors, and the title goes down the shaft (the user)
- **Every floor is bigger.** The user asked for the walls to move out by as much again as they stood from the hole, and chose a square room.
  - `PitRoom.RoomHalf` 7 → 11.4: the room is 22.8 m (was 14); the gap to the walls is 9.2 / 8.4 m (was 4.8 / 4). The hole and the platform are unchanged.
  - Spots laid out for the old room spread with it (`PitRoom.Spread`, ×11.4/7): the kitchen tables and light, the guards' and cooks' spots, the default arrival spot, the stand-in figures.
  - Spots against a wall are now measured from `RoomHalf`: Nyx's nest (RH − 1.3 in the corner), the ovens, sacks, barrels, hanging meat, candles, sconces, wall writing, the dressing's wall spots, stakes, bodies, pools.
  - The kit (`Blender/tools/pit_kit.py`, `RH = 11.4`): the flagstone grid is generated out to the walls (`_lines`) instead of the old fixed ±7 list. `PK_Floor`, `PK_FloorSolid` and `PK_Wall` were re-exported, approved by the user (previews: `Blender/previews/pitkit_room_big_*.png`). `Blender/PitKit.blend` was rebuilt.
  - Saves: floor items' and prisoners' positions are room-local, so they still lie inside the room. The Bottom's pools are laid out again from the seed.
  - Checked in play: the NavMesh covers ±10.8 m on floor 1; floor 0 and the Bottom were looked at from above.
- **The title (a Chapter VI save)** uses new `World/TitlePitDescent`.
  - The camera goes down the middle of the hole at 5 s a floor (about 6 min 45 s to the Bottom), looking down and turning slowly.
  - At the Bottom it holds 3 s over the resting platform, then rises to the top in 12 s (eased), holds 2 s, and the loop starts again.
  - Floors are built as it passes (two above, four below) and taken down behind it.
  - The light falls with depth on the game's own curve (ambient, sky reflections, any sun). The backdrop's ambient is Flat: the sky's ambient had lit the Bottom.
  - Checked: about 135–160 fps; the Bottom is black; the climb ends over floor 1.
  - `TitlePitBackdrop.Build(cam)` no longer builds 1–9 or hangs the platform at floor 4: the platform rests at the Bottom. `TitleScene` leaves the camera alone (`driven`).
- The user's saves are byte-identical; slot 4 deleted, slot 1 set, Title open.
- EditMode 322/322.

## 2026-11-06 (late night): Chapter VI: Corvin tells how the slab and the gas go (the user)
- `dlg_pit_corvin` (builder and asset) gets a new node, `slab`. It says the slab comes every morning, waits half a minute at each floor where someone breathes, and at the bottom shakes and comes back up fast without stopping.
- The gas line now says that every third night everyone on every floor sleeps and wakes on another floor, with new faces.
- You can ask from the first talk ("When does the food come?", "When does it come?") and from later talks ("When does the slab come?", "Tell me about the gas again.").
- The questions don't loop back to `out` once you've met him (`FlagNotSet ch6_met_corvin`), so the quest isn't started twice.
- The numbers follow `PitTuning` (stopSeconds 30, moveEveryDays 3) and `PlatformHour` 8. `PitTests` 26/26.
- **Found (asked the user):** riding the slab down is safe now. Riders stand still, the floors it stops at only have stand-ins, and nothing attacks a rider. Only hunger and thirst count.

## 2026-11-06 (later still): Chapter VI: taps, Corvin's rope, beds, shorter stops when riding (the user)
- **Taps** (`PitTap`, `PitWorld.HasTap/TapSpot`):
  - On about one floor in four (45 % in the Drip, 20 % elsewhere), on the east or west wall. Never on the Bottom or floor 0. Fixed by the seed, on its own stream.
  - The tap always runs. A mouthful gives +35 % water and `PitTuning.tapPoison` 0.08 poison.
  - Sound: `WaterSound` (the flowing loop), quiet and close.
  - Model `PK_Tap` (`pit_kit.py`): a rusted pipe and valve, a pale stream, a stone trough, rust and moss. Exported; materials set by "Set Up Pit Kit Materials".
- **Corvin's rope** (`PitManager.Rope.cs`, `PitRopeEnd`, item `pit_rope`, `PitUse.Rope`, `PitData.ropeFloor/ropeX/ropeZ`). Three separate acts, as the user asked:
  1. Use it from a hand or pocket: he walks to the nearest edge and throws the hook over the rim. The rope hangs to the floor below and leaves his hands.
  2. Right-click the hook: he climbs down (about 4 s, creaks) and swings onto the floor below.
  3. Right-click the rope's end down there: two tugs, the hook falls beside him, and the rope goes back to a pocket or hand (or the floor). Until then it hangs, so he can fight first.
  - Moves: the hero controller's `RopeThrow`/`RopeClimb`/`RopeTug` when they exist. **The user will download Mixamo clips** (throwing, climbing down, pulling) into Downloads. Until then the moves fall back to Attack/Interact/Chop.
  - Corvin trades it for 2 portions of food: the "That rope on your belt…" choice (`FlagNotSet ch6_got_rope`), node `rope`, action `corvin_rope` → `PitStory.TradeRope`.
  - The icon `pit_rope` is in `pit_icons.py`.
  - Models `PK_Grapple`, `PK_RopeHang`, `PK_RopeCoil`: previews `Blender/previews/pitkit_rope_*.png`. **Awaiting the user's approval, not exported.** Until then `PitTests.TheKit_…` fails on `PK_RopeCoil`.
- **Beds** (`PitBed`, `PitManager.Bed.cs`, `PitWorld.HasBed/BedX`, `HeroRest.SleepInPit`):
  - On about one floor in six (Ledge 30 %, Drip 20 %, Rot 12 %, Hungry 8 %), the head against the south wall.
  - He sleeps to dawn, or 6 h by day. That is `HiddenSleep`, without the "enemies too close" check: someone is always near down there.
  - If the platform runs during the sleep, there is a 40 % chance a floor-mate (the cruel, the attacker, the starving first) comes for him. He sleeps only part of the time, the first blow lands, he comes to in 1 s, gets out of the bed and can fight.
  - Model `PK_Bed` (preview `pitkit_bed_34.png`): **awaiting approval, not exported.**
- **Shorter stops while riding** (the user chose it over gassing every 5 days): `PitTuning.riderStopSeconds` 8 at every floor while he rides; the Bottom keeps the 30 s to step off.
  - The math: a floor cost ~32 s, so a ride from floor 1 took ~42 real minutes against 45 between gassings. Now it is ~13 min.
  - The gas order (6 → 24 → 13 → 60 → 78 → 1 → 40) is unchanged.
- Not played in the game yet: taps, rope, beds, and standing on a loaded platform (the user asked; the hero is placed, not blocked by the dishes, but may stand in them).

## 2026-11-06 (end of day): Chapter VI: models in, a rare weapon on the slab, the gassed wake-up scene (the user)
- **Approved and exported:** `PK_Grapple`, `PK_RopeHang`, `PK_RopeCoil`, `PK_Bed` (materials remapped by "Set Up Pit Kit Materials").
- **Played** on a copy of the user's slot 1 (a Pit save) in slot 4:
  - The rope: hooked on floor 1's west rim, climbed to floor 2, tugged down; the rope came back to the main hand.
  - The bed (floor 4): 15:36 → 21:42 by day, "a little rested". A forced ambush: the first blow (−8 HP), the attacker hostile at his side, control back.
  - The tap (floor 6): water 0.56 → 0.89, poison 0.48 → 0.56. A first try was spoiled by a hostile prisoner's hit, as designed.
  - Boarding a full slab (56 dishes) works: the dishes are only looks and don't block him, but he stands among them.
- **A rare weapon on the slab** (the user): `PitTuning.weaponChance` 0.2, at most one a load, on its own seed stream (`pit/load-weapon:`).
  - Floors above grab it, a weapon into a free main hand and the rest into the off hand (`PitWorld.EatAt`). A killed prisoner drops it as before.
  - Some prisoners are still armed from the start.
- **`PitWokenScene` ("Gassed")**, after each gassing that moves him: black, he lies where the gas dropped him, coughs, gets up, turns to the wall, and the camera finds the floor's number ("Another floor. Twenty-four."). A few seconds, no title.
  - It is in the gallery's Chapter VI page, after "The Pit" (`OnPit(24, …)`). Played from `PitManager` at the night's gas.
- **The gas order** (the user): the hero arrives on floor 1, and each gassing then wakes him on **60 → 30 → 73 → 6**, again and again. Floor 1 never comes back. `PitTuning.heroOrder = { 60, 30, 73, 6 }` (was 6, 24, 13, 60, 78, 1, 40). The design doc, the build plan and `PitTests` were updated.
- "Gassed" has its gallery key (`SeenAs`). EditMode: the full run was 323/324 (the missing key); after the fix, Gallery + Pit 30/30.
- Not played: the "Gassed" scene itself (only compiled and in the gallery list).
- **Floor-mates grab off the slab on his own floor too** (the user): `PitWorld.Grabbable/PrisonerGrabs` (weapon into a free main hand; potion, antidote or scroll into the off hand; `grabChance` by temper).
  - The walkers (`PitPrisoner`, Doing.Platform) grab once fed. They also go to the slab for a thing they'd take, not only for food. A weapon makes them say "This is mine now."
  - The unseen floor-mates (`PitManager.Race`) grab when they don't eat.
  - Off-screen floors (`EatAt`) use the same rule.
- EditMode **324/324** after the grab change.
- **Numbers the user asked for (simulated with `PitWorld`, 3 seeds × 30 days):**
  - The food runs out at about floor **40** on average (28–64 a day; the first day ~60).
  - Top floors (1–12) with at least one prisoner who attacks on sight: ~2.9 of 12 in a new Pit, **~7.5 of 12 after three gassings**. The gas scatters everyone over all 80 floors with their tempers, so the cruel from the deep end up near the top. That is why floor 1 attacked the user at once. Asked the user whether to keep it.
- **The gas sends prisoners by temper** (the user: "kind at the top"). `PitWorld.FloorFor(temper)` picks a zone by `TemperOdds` × the zone's floors, then any floor in it. It replaces the even scatter in `Gas()`.
  - The same simulation now gives 1.9 of 12 top floors with an attacker after three gassings (was 7.5; a new Pit has 2.9). Food still runs out at ~40.
  - In an existing save the prisoners keep their floors until the next gassing.
  - New test `AfterTheGas_TheKindStayNearTheTop_TheCruelGoDeep`. `PitTests` 29/29.
- **"Gassed" watched** in a game on a copy of slot 1 (floor 30).
  - The first shot was too close: the hero's foot wraps filled the frame. It now stands back and above his side (right × 3.8, up 2.6), the whole of him on the stone.
  - The second shot, over his shoulder, finds "30" on the wall: "Another floor. 30.".
  - On a first visit to a zone, the stage scene ("The Drip") follows it.
  - Through the gallery it played under the loading veil for most of its length; in the game it shows whole.
- **Mixamo:** opened in the built-in browser (non-essential cookies declined). It needs an Adobe sign-in that only the user can do; the animations are not downloaded yet.
- **Mixamo rope animations, downloaded and on the hero** (the user signed in; I downloaded them):
  - The clips are Throwing, Climbing Down Wall and Pulling A Rope. The FBX files are in the user's Downloads and are not in the repo.
  - `Blender/tools/mixamo_retarget.py` retargets them onto V_c1_elin's KayKit rig. Each mapped bone gets its Mixamo bone's world-space change from rest. The hips travel is scaled to the KayKit legs; the climb has no travel, because the game moves him.
  - The result is exported to `Art/Animations/KayKit/Source/V_kaykit_extra.fbx` (Generic) and gives three clips: Rope_Throw 5.6 s, Rope_Climb 2.0 s (a loop), Rope_Tug 14.7 s.
  - `Editor/KayKitAnimations`: `ExtraClips` adds them to the shared library. A controller that has them gets RopeThrow / RopeClimb (loop) / RopeTug states, entered from AnyState by trigger and left on Stand.
  - Only `Upgrade("hero")` was run (V_hero.controller). Other characters get the states on the next "Upgrade every KayKit character", and they don't use them.
  - Seen in a game on a copy of slot 1: the throw leans out over the rim with the arm forward; the climb crouches with the hands up the rope; the tug is a two-handed pull. The rags stay on the bones.
  - Not looked at closely: how the poses read at full speed inside the acts (the throw shows only its first 0.9 s before Stand, and the tug 1.1 s).
- EditMode **325/325** after the Mixamo clips.

## 2026-11-06 (night): Mixamo moves for the cutscenes, on everyone (the user)
- **The ask:** cutscene deaths fell over stiff "like trees", people barely moved, and KayKit moves were too simple or missing. Scope chosen by the user: everyone in the cutscenes; the new moves are **for cutscenes only** (gameplay keeps the KayKit moves and every old trigger); bad chibi poses are fixed in Blender, never swapped for another clip.
- **Why the trees:** most cutscene deaths fired `Die` (KayKit Death_A, a straight-backed fall), and several scenes tipped the whole body with a rotation tween: Ezra's faint (Ch IV ending), the fisher's `BuddyFisher.Faint`, the hero flat in the sand (`ChapterTwoOpening`, Ch II "Back on your feet"), Ren thrown at the wall, the guards and Lady Dorr (`RulersDayFinale`).
- **37 Mixamo clips** (downloaded "without skin", 30 fps, kept in the user's `Downloads/Ashvale_Mixamo/Mx_*.fbx`, not in the repo), approved by the user from side-by-side videos (KayKit left, Mixamo right, on the hero):
  - downs: DeathBack, DeathForward, DeathKnees, DeathSide, DeathFlyBack, DeathLying, Faint, KnockDown; lying: LieHurt, Sleep; up: GetUpBack, GetUpFront; hits: HitHead, HitBody;
  - kneeling: KneelDown, KneelIdle, KneelInspect, Pray, KneelUp; seated: SitIdle, SitTalk;
  - standing loops: Talk, Argue, Dizzy, LookAround, Cry, Think, Wave; gestures: Angry, Bow, Charge, Clap, No, Yes, Point, Relief, Salute.
- **`Blender/tools/mixamo_retarget.py`** now takes every `Ashvale_Mixamo/Mx_*.fbx` beside the rope clips (the rope clips are untouched). Chibi fixes, done in Blender per frame:
  - **head clashes**: an arm whose hand, hand bone or forearm is inside the head (the head mesh's box as a rounded superellipsoid, ×1.18 for the fist) swings at the shoulder 2° at a time until it rests on the surface (the boxer's guard in the hits and get-ups, clapping, crying, thinking, the salute);
  - **`ARM_LIFT`**: the wave's upper arm is turned once (chest-relative, so the motion stays) so the hand waves beside the head, not at the mouth;
  - **`TRIM`**: the get-ups keep only the rise (they lay still for 2–4 s and then held a guard).
- **`Editor/KayKitAnimations`**: the moves are `Player.CutsceneMoves` (runtime list, names `Mx_*`); each is a state and a trigger of the same name. Downs hold until `Revive` (→ GetUpBack, or GetUpFront after a face-down fall); lying and kneeling/seated/standing loops run until `Stand` (or walking off); hits and gestures return to idle. Menu **Ashvale › Animation › Add the cutscene moves (Mixamo) to everyone** rebuilds the clips in place from the FBX and every controller (~20 min, Unity looks frozen meanwhile).
  - The 148 KayKit people got it through the normal upgrade.
  - **Others** (`KayKitAnimations.Others`): Ezra and the Chapter IV crew (Bone Corsair, Musketeer, Captain Lich, Plank Corpse) keep their own controllers and gameplay states; their own clips were rebound to the common `Rig` name (`Art/Animations/KayKit/Own/`) and their prefabs' rig root renamed `Rig`. Kael, Mira and Ysolde have the same rig exported at 1/100: same treatment, plus a scaled copy of the 37 clips (`Art/Animations/KayKit/Small/`).
- **Cutscenes** (each falls back to the old KayKit trigger on a controller without the move, via `AnimCue.Fire` / new `AnimCue.Pose` / `AnimCue.HasState`):
  - deaths varied: Nyx's silent guard (knees), the dead knights at the night gate and Vane (posed already down), the council (prologue and Morwen's flashback: back/side/knees/forward in turn), the crypt bones, Morwen (knees), Ezra's last fall (side), Caddoc (knees), Severine (back); hits: Prologue reach (head), Ashvale assault (body);
  - Vaelor folds down with Faint; Ezra (Ch IV) sways Dizzy then Faints; the fisher's faint is Dizzy → Faint, and `BuddyFisher.Lying` holds the faint's last frame (re-posed if the animator restarts) instead of tipping the model;
  - the hero lies hurt and gets up (`ChapterTwoOpening`, Ch II "Back on your feet", the Pit's two wake-ups), with sand/hand sounds;
  - Ruler's Day: Ren is thrown back (DeathFlyBack, the clip carries the last 0.5 m), the guards are knocked down, Lady Dorr falls back;
  - **every line**: `Cutscene.Say` makes a speaker who stands in plain Idle talk with the hands (Argue when the line ends in "!"), and stands again when the line ends (also on a skip).
- Tests: `CharacterAnimationTests.EveryBodyOnTheRig_HasTheCutsceneMoves` (every body on the rig has all 37 states/triggers, and a death's curves find every bone); "upgraded" now excludes the three 1/100 rigs (they keep their own 9 moves).
- **Every gallery cutscene played** (2026-11-07 night, all 148 entries chapter by chapter, empty slot 4, the user's slot 1 read-only and byte-identical afterwards; stills from each scene's camera every second):
  - errors only in Chapter XII "The Clerk": `ShadowHost.RisePillars` starts coroutines on inactive "Shadow Pillar 1–10" (10 errors; `ShadowHost.cs` untouched since 2026-11-01, not from this work, left as a follow-up);
  - fixed while watching: a body posed lying needs `Animator.Rebind()` first (`AnimCue.Pose`); shots of someone who fell now aim at `StoryScene.Body()` (between hips and head: the Mixamo falls carry the body ~0.5–1 m); Ezra's last fall measures where he lies before the hero and Nyx walk to him; the Pit wake-ups lie in the fall-back's last frame (as the KayKit fall lay, so the shots still find him);
  - note: two mid-play domain reloads (script edits during Play) broke the watcher; edit scripts only outside Play mode.
- EditMode **326/326** (2026-11-07, after the play test fixes).

## 2026-11-06: Quick slots show nothing when empty
- `HUD` and `InventoryWindow` draw a quick slot's icon only while it holds something.
- `HeroInventory.ForgetIfGone` empties a slot whose stack ran out when none of that kind is left in the bags. Saves load spent slots empty too.
- Why: a spent holy bomb's icon sat on key 1 all through Chapter V.
- Compiled clean. My own EditMode run was stopped; the Chapter V session's later run passed 319/319.

## 2026-11-07: the hero's hands show what they hold; Corvin's rope needs a free place; the gas is a surprise (Chapter VI, the user)
- **The hero's model shows exactly what his hands hold, in every chapter.** An empty hand holds nothing: the KayKit body's own knife no longer shows on the hero.
  - `HeldGear.Dress(…, knifeWhenUnarmed)`; other people keep their knife.
- **In the Pit the hands hold the Pit's own things** (`HeldGear.Hold/StopHolding`, `PitHero.SyncHands` from `PitManager.HandsChanged`, stopped in `PitManager.OnDestroy`).
  - The Pit kit's model of each thing (`PitKit.Held(id)`: size and how it's held).
  - Weapons are held along their length. Flat things (the rope's coil, a loaf, a plate) are stood on edge facing front and hang under the fist, because a chibi fist (~0.2 m) swallowed them. Jugs and vials hang upright.
  - Pockets don't show.
- **Corvin's rope** goes into a free hand first (main, off), then a pocket (`PitItems.HandsFirst`).
  - With no place free even after paying the two portions (`PitStory.RoomForRope`), he keeps it and the food: "Your hands are full and so are your pockets."
  - It never lands on the floor any more. The tugged-down rope also goes hands first; it still falls at his feet when every place is full.
  - Test `CorvinsRope_GoesToAFreeHandFirst_AndOnlyWhenThereIsRoom`.
- **Nobody tells of the gas any more**:
  - Corvin's `gas` node and every choice leading to it are gone. "Before the gas comes round again" became "while the two of you still can". "The guards don't gas the bottom" is gone from his lines and from the quest "The Bottom".
  - The prisoners' "Three days, then the sweet smell" became "The slab doesn't wait for you. Nothing down here does."
  - Changed in `PitBuilder` and in `dlg_pit_corvin.asset` / `q_ch6_bottom.asset`. The "Gassed" scene and the wake-up message are unchanged.
- The C window works in the Pit; the user had pressed A.
- Played on a copy of slot 1: the rope hangs from the right hand facing front, the bread from the left. No knife with empty hands.
- EditMode **327/327**.

## 2026-11-07: tiredness in the Pit; sleeping on the floor (Chapter VI, the user)
- **The bug:** in the Pit fatigue stayed at 100 % rested. `HeroSurvival` counts every place without a dungeon, coast, ghost ship or city manager as a town, and in a town tiredness falls.
- **Now:** `HeroSurvival.NoRestHere` (the Pit sets it) means tiredness only builds and only sleep takes it off.
  - `HeroSurvival.FatigueRateScale` = the config's seconds to collapse ÷ the Pit's day (420/900 ≈ 0.47), so collapse comes in about one Pit day at the usual rate. Vitality slows it as everywhere: the test hero, Vitality 40, needs about two days.
  - Both are reset when the Pit ends (`PitManager.OnDestroy`).
  - Collapse works as elsewhere: he wakes where he fell, half spent, or dies if he was starving too.
- **Sleeping on the floor** (the user chose: the stone anywhere, a bed best): a "Sleep on the floor" button in the board button's place.
  - It shows only when he's at least 35 % tired, on a floor (not riding), and nobody is after him within 10 m. Quiet floor-mates standing about don't stop it (`PitManager.CanSleepHere`, `FightNear`).
  - It sleeps like a bed (to dawn by night, 6 h by day) with the same ambush rule, but takes off only 60 % of the tiredness a bed would (`FloorSleepQuality`; `HeroRest.SleepInPit(…, quality)`).
- **Fixed:** after sleeping (bed or floor) the hero stayed lying, because lying gets up on `Revive`, not `Stand`. `InBed` now fires Revive.
- Played on a copy of slot 1: at 3 a.m. with fatigue 80 % he slept on the stone to dawn and woke at 60 %, got up (Lie_StandUp → Idle), and fatigue built again. With a prisoner attacking, the sleep wasn't allowed.
- EditMode **327/327**.

## 2026-11-07: a click on the ground sends him where it was clicked (Chapter VI, the user)
- **The bug:** a click on his own floor sometimes sent the hero somewhere else. The camera looks down through the floor above, so that floor's things (bed, tap, wall writing, a body) caught the cursor ray first. The same happened with the floor below's things, seen through the hole. `CursorPick` took the click for "go to that thing".
  - In one view, 21 of 194 clicks went to the bed one floor up and one to the tap one floor down.
- **Fix:** `PitManager.ClickableOnly(floor)`, run after every `BuildAround` and after hooking the rope, enables Interactable-layer colliders only on his own floor. The platform's sectors are not part of the rooms and stay clickable.
- Checked on a copy of slot 1 from three spots (the room's middle and two far corners), with a grid of clicks over the screen: no pick on another floor, every ground click lands where clicked.
- EditMode **327/327**.

## 2026-11-07: poison stops healing; sleep mends 1 % an hour everywhere (the user)
- **Poisoned** (any poison, in the Pit, where poison counts; `HeroPoison.Poisoned`):
  - health does not come back by itself (HP regeneration 0);
  - mana and stamina come back at half the rate (`PoisonedRegen` 0.5);
  - max mana and max stamina are lowered as max health always was: max × (1 − poison), never below 1;
  - all of it comes back the moment the poison is gone. Set in `HeroPoison.Apply`, re-applied after the hero's stats are pushed.
- **Sleep in the whole game** (the user: "all of the game"): health comes back only **1 % of max health per hour slept** (`HeroRest.SleepHealPerHour`, `SleepMend`), so a full 8-hour night gives 8 %.
  - Applies to inns, the tent, beds, the Pit's beds and floor, and naps.
  - Mana and stamina still fill as before.
  - A sleep ambush (`ambushDamage`) is still never lethal; it used to land on a full health bar, now it's capped at the health he has minus 1.
  - Story full-heals (fights restarted, chapter starts, level-ups) are not sleep and are unchanged.
- Played on a copy of slot 1 in the Pit at 50 % poison:
  - HP regen 0, mana 2/s (was 4), stamina 1/s (was 2); max mana 993 of 1985 and max stamina 100 of 200.
  - 2.5 h asleep on the floor: 200 → 213 HP of 535 (≈1 %/h).
  - An antidote to 0 put everything back (1070 HP, regen 2.25/s).
- Searched the dialogues and scripts for lines promising that sleep heals: none found.
- EditMode **327/327**.

## 2026-11-07: the gas while he sleeps (Chapter VI bug the user hit)
- **What the user saw:** they slept on the floor, the night was a gassing night (day 3), and they woke to "The Hungry" (floor 60 is the first of the hero's order) without understanding why, since the gas is no longer foretold.
- **The bug:** `PitManager.Night()` put the sleeper on his new floor, and then `InBed` "got him up" at the spot (or bed) of the old floor. The save said floor 60 while the hero stood at floor 28's height, between the floors.
- **Fixes:**
  - `InBed` remembers the floor he lay down on. If he wakes on another one, he only gets up where Night() put him: no ambush, no placing.
  - On load (`PitManager.Start`), a saved spot more than half a floor off his floor's height puts him on his floor near the same x/z (`PlaceOnFloor`). The user's slot 1 save loads him on floor 60 without touching the file.
- **Checked** with a copy of the user's slot 1:
  - it loads on floor 60, on the NavMesh;
  - sleeping on the stone at 21:30 with the gas due at midnight, he woke on floor 30 (the next in the order) at floor 30's height, the "Gassed" scene played, and then he could walk.
- **My mistake:** I recompiled while the user was playing in the editor (a domain reload under their running game) and briefly set their save files read-only during that session. Before a play test, check that the editor isn't in Play mode.
- EditMode **327/327**.

## 2026-11-07: the Pit changes more (the user's picks; steps 1–3 of 7)
The user found the Pit "the same over and over". Their picks, in order (people first): talk; hunger changes moods and
prisoners remember; prisoner skills and tougher depths; more weapons (Blender); floor variety (Blender); rumours,
lean/feast runs, prisoners reacting to Nyx, Corvin's fate, Nyx talking.

**1. Talk** (`PitTalk`, `PitManager.Talk`):
- The **left** mouse button talks and the **right** still walks and attacks. There are no on-screen buttons.
- A left click on a prisoner walks the hero over and opens the usual talk panel, through the new `UI.TalkToEvent`: `DialogueWindow` now also takes speakers that aren't town NPCs. On Corvin or Nyx it opens their own talk. A hostile prisoner only threatens.
- The graph is built at runtime per prisoner (`dlg_pit_prisoner`). The title shows their mood ("Floor 60 · hard-eyed, sick").
- **"What's it like down here?"**: a rumour of the depth, with more about the woman at the Bottom the deeper it's told (four tiers). Plus a tip about the floor: a dangerous floor-mate, the tap, a bed, the next floor's. During a lean or feast run, word of it. Nothing about the gas.
- **"Let's deal."**: offers that make sense now (at most 2, plus "Never mind"):
  - give a portion: they eat it, and the favour rises;
  - their off-hand thing for one of his: food for anything that isn't food; for food, water or a cure; the cruel want two portions;
  - ask for a bite: the kind will share when they have food to spare, a neutral one only if they like him.
- Prisoners stop and face him while talking.

**2. Moods and memory:**
- `PrisonerData.favour` (new field, saved): feeding +2 (+1 for the cruel), a fair trade +1, being hurt by him −3, a theft −2. It travels with them through the gas.
  - favour ≤ −3: attacks on sight; ≥ +3: leaves him be (not the sadists).
- `PitWorld.Moods()` each night, from how the day went:
  - starving neutrals turn against everyone (35 % a night);
  - starving kind ones turn wary (30 %);
  - well-fed attackers calm down (50 %, the cruel 20 %, never the sadists);
  - well-fed wary kind ones talk again.
- **Lean and feast runs** (`PitWorld.SeasonOf`): 4-day runs; lean (×0.6, 30 %), normal (40 %) or a feast (×1.4, 30 %), averaging as before. The first day of a lean or feast run shouts down from above.

**3. Skills and depth:**
- `PitWorld.Toughness(floor)`: health and blows ×1.0 on floor 1 up to ×1.8 on floor 80.
- `PitWorld.SkillOf(p)`, worked out from seed/id/temper/depth/hands, nothing new saved. `PrisonerSkills` (an `EnemySkillSet`), every move telegraphed:
  - **Brawler**, RUSH: a charge along a red strip, knockback;
  - **Chain** (whoever holds a chain), SWEEP: a ring;
  - **Poisoner** (the Rot and deeper), SPIT: a ring at his feet, +6 % poison;
  - **Thief**, SNATCH: a thing from a pocket or the off hand (never the weapon), then runs; killing them drops it;
  - **Mad**, a dark bolt; half drop a scroll when they die.
  - The kind have none. One sample Pit: None 145, Mad 48, Poisoner 40, Brawler 33, Chain 31, Thief 23.
- Played on a copy of slot 1:
  - talking to a cruel prisoner on floor 60: deal, give stew, favour +1, a rumour;
  - floor 60's prisoners had 96 HP (60 × 1.6) and one skill each;
  - the poisoner's spit hit (poison 10 → 16 %).
- Tests: `Seasons_LeanAndFeast_AverageAboutNormal`, `Hunger_TurnsTheNeutralAgainstEveryone_AFullStomachCalms`, `PrisonerSkills_FitWhoTheyAre_AndTheDeepAreTougher`. `DailyLoad_…` now allows for the season.
- EditMode **330/330** (`NpcSchedules_NameSpotsThatExist` had timed out twice under a slow editor; it passed in the full run).
- **Next:** 4. the weapons (bone spear, chain-flail, glass knife, pot-lid shield) in Blender for approval; 5. floor variety (Blender); 6. prisoners reacting to Nyx, Corvin's fate, Nyx talking.

## 2026-11-07: new Pit weapons (step 4; models approved by the user)
- **Models** in `Blender/tools/pit_kit.py`, group "arms", the kit's low-poly style. Previews in `Blender/previews/pitkit_arms*.png`. Exported to `Art/Resources/PitKit/`; two new materials in `PitKitSetup` (PK_GlassShard, PK_StoneHead):
  - `PK_BoneSpear`: two lashed bones, a ground point, ~1.3 m;
  - `PK_ChainFlail`: stick, chain, a stone in rope;
  - `PK_GlassKnife`: a shard with a rag grip;
  - `PK_PotLid`: a dented iron lid, knob and rag strap.
- **Items** (`PitBuilder.MakeWeapons`, new permanent ids, in the GameDatabase); stats as the user approved:
  - `pit_glass_knife`: 6 dmg, 0.55 s, 1.1 m reach, 30 % of blows bleed (2/s for 4 s): new `ItemDefinition.bleedChance/bleedPerSecond/bleedSeconds`, used by `PlayerCombat.Strike`;
  - `pit_bone_spear`: 8 dmg, 1.2 s, 2.3 m;
  - `pit_chain_flail`: 10 dmg, 1.5 s, 1.9 m;
  - `pit_pot_lid`: off hand, not a weapon; held in the off hand it takes a quarter off every blow (new `Damageable.DamageTakenFactor`, set by `PitHero.SyncHands`, reset when the Pit ends).
- **Where they come from** (the user: carried by prisoners and traded, never on the platform):
  - `PitWorld.Weapons` now has all six. `PlatformWeapons` (the old three) is what the slab brings.
  - `ArmFor(floor)` weights the heavy ones deeper.
  - A new prisoner (not cruel) keeps a spare in the off hand 10 % of the time: a pot lid, or a weapon (its own seed stream).
  - Talk → "Let's deal": a spare weapon or the lid goes for two portions of food.
- Icons from `pit_icons.py` (the glass knife redrawn broad and jagged, so it isn't another thin diagonal like the spear), imported as sprites. Held in the hand through `PitKit.Held`.
- Played on a copy of slot 1: spear in the main hand (worn as the weapon, 8 dmg, 2.3 m), lid in the off hand (`DamageTakenFactor` 0.75), both visible in his hands with their own materials.
- Test `NewArms_CarriedAndTraded_NeverOnThePlatform_HeavierDeep`; the icons test now includes the lid.
- Not checked in play: a prisoner offering a spare (saves made before today have none; new prisoners come with the gas), and the knife's bleed on a hit.
- EditMode **331/331**.

## 2026-11-07: special floors, the first prisoner's diary, Corvin's fate, Nyx on the way up (steps 5–6; the user pre-approved everything, models included)
- **Models** (`pit_kit.py`, group "floors"; previews in `Blender/previews/pitkit_floors.png`), exported to `Art/Resources/PitKit`, with new materials PK_Flood and PK_Scratch:
  - `PK_FloodWater`: a sheet over the whole room round the hole, with floating straw and splinters (its open faces forced upward, or from above it vanished);
  - `PK_Rubble`, `PK_FallenBlock`, `PK_WallCrack`;
  - `PK_Shrine`: stacked stones, candles, bone offerings, a rag figure, a hung cloth, a mat;
  - `PK_HangCage`, `PK_HangCageEmpty`, `PK_HangCageOpen`;
  - `PK_DiaryScratches`.
- **Special floors** (`PitWorld.KindOf`, about 1 in 8, by zone: the Drip floods, the Ledge keeps shrines, the Hungry hangs cages; floor 1 and the Bottom always plain). Built by `PitFloors.Dress` after the usual dressing:
  - **Flooded:** the hero wades at 0.7 speed (`PitHero.WaterSlow`, in `Hero`'s speed), with splashing steps (`Footsteps`). Such a floor always has a tap.
  - **Collapsed:** two rubble heaps and a block, each blocking. A split wall whose rubble hides something, once (`PitStash`, `PitWorld.StashOf`: a potion, an antidote, a weapon or a lid; `PitData.stashesFound`).
  - **Shrine:** against the far wall by the number, candlelit. Praying (`PitShrine`), once a day: +5 % max HP, −5 % poison (`PitData.lastPrayDay`). Half the cruel sent there by the gas are sent on.
  - **Cages:** three or four hanging cages with bones. On ~70 % of these floors someone is alive in one (`PitCage`), calling out. Wrenching the door open lets him out (`PitWorld.FreeCaged`): a kind prisoner with favour +6 who gives a gift; the cage stays open (`PitData.cagesOpened`).
- **The first prisoner's diary** (`PitDiary`): Ansel's 11 entries on floors 3, 10, 18 … 74 and the Bottom, on an east wall, read in the talk panel ("Scratched into the wall · n of 11").
  - The story runs from setting out for the Bottom, through losing his friend Tam, to finding Nyx and teaching her.
  - Reading all eleven leaves a healing potion and an antidote at the reader's feet (`ch6_diary_all`).
- **Corvin's fate** (`PitData.corvinFed`, `PitWorld.CorvinAges`):
  - Never fed by the hero, he is weak from day 2: his talk opens on it (flag `ch6_corvin_weak`).
  - He dies from day 11, never in front of the hero.
  - Fed once ("Here, have something to eat.": `PitStory.FeedCorvin`), he lives. Once, because the gas never brings the hero back to floor 1.
  - Gone: his belongings by the wall, his rope on the floor if he still had it, a message the first time.
  - His talk is rebuilt from `PitBuilder.Corvin()`.
- **Nyx at his side:**
  - Prisoners who see her react once: the kind fear her or beg to come along; the neutral turn wary; half the cruel turn hostile ("the guards would pay for her").
  - She talks on the way up (`PitManager.NyxTalk`): a line on each new floor (its kind, Ansel's marks, the zone), and now and then about herself.
- **Played on a copy of slot 1:**
  - floor 3: the shrine by the far wall, candlelit; prayer +29 HP and −5 % poison; Ansel's first entry read in the panel;
  - floor 37: the live cage; opened, a kind prisoner joined the floor and the gift dropped;
  - floor 51: the stash dug out (a shiv);
  - floor 16: the water visible, wading at 0.7 (3.15 of 4.5), the tap there.
  - Not seen in play: Nyx's lines and the prisoners' reactions to her (that save's Nyx is still at the Bottom), Corvin dying (it needs days passing off floor 1).
- Tests: `SpecialFloors_AboutOneInEight_FloodedHaveWater_TheDiaryRunsToTheBottom`, `ACagedPrisonerLetOut_IsKindAndOwesTheHero`, `OldCorvin_DiesUnfed_NeverInFrontOfTheHero_FeedingKeepsHimAlive`.
- EditMode **334/334**.

## 2026-11-07: the rest of the Pit plan checked in play, and a trade fix
- Checked in play on a copy of slot 1 (slot 4, deleted after; saves' hashes the same):
  - the glass knife bleeds on 16 of 40 blows (30 % set);
  - Corvin, never fed: weak from the first night, dies in the night after day 11 while the hero is off floor 1; on floor 1 his belongings lie by the wall (no rope there, the hero already had it);
  - Nyx up (flags set for the test): she speaks on a new floor, kills the attackers; a cruel prisoner who saw her "Hm. Not today.", a kind one "Take me with you. Please. I can carry things." Prisoners already fighting don't stop to react (by design).
- **Fix (`PitTalk.OnTrade`):** a prisoner's spare weapon could never be traded while the hero held a weapon (weapons go in the main hand only, so the deal undid itself: "Your hands are full"). Now the hero's weapon goes to them as their spare, and the offer says so ("Your Bone spear for two portions of my Grey stew and my Bone club?"). Checked: spear in hand and worn, the prisoner holds the club, two portions paid.

## 2026-11-07: a death in the Pit is shown; lights in the dark; the number held (the user)
- **Death in the Pit** (the user took one for the gas: no scene, just standing somewhere earlier). It loads the last save as before, but now `GameSession.AfterDeath` sets `RewindReason = PitDeathReason` and `PitManager.Start` shows it ("Everything goes black. You come to on the stone, aching: they left you for dead.") and plays the wake-up scene in its new form, `PitWokenScene.PlayAfterDeath()`: "...Still breathing. They left me for dead." / "Still sixty. Get up." Checked in play on a copy of slot 1.
- **The wake-up scene holds the wall number 3 s** before it ends (the user). It is the only Pit scene that ends on the number.
- **Lights in the dark** (`Pit/PitLights.cs`, new Blender pieces in `pit_kit.py` group "lights": `PK_WallLamp`, `PK_WallFungus`, `PK_HandLamp`; preview `Blender/previews/pitkit_lights.png`):
  - **the deeper, the fewer** (the user): all three fall with the depth (`PitLights.Depth`, 0 on floor 1 to 1 above the Bottom);
  - wall lamps on brackets: about 2–3 near the top down to 0–1 deep, flickering (`LampFlicker`);
  - glowing fungus in wall cracks (teal): none on the Ledge (it needs the wet), then about 1–2 falling to 0–1;
  - the floor's candle stubs burn faintly;
  - some prisoners carry their own lamp in the left hand (`PitLights.CarriesLamp`, fixed by the seed: `LampChance` 30 % on floor 1 down to 3 % deep; never Corvin or at the Bottom), also on the floors seen down the hole.
  - The Bottom stays dark. URP lights per object is 4, so lights stay few and small.
  - Checked in play on floor 60 (before the depth rule). EditMode 335/335, then PitTests 38/38 after it. Test: `PrisonersLamps_SomeCarryOne_AlwaysTheSameOnes_NeverCorvinOrAtTheBottom`.
- **The gas wake-up scene after sleeping** (the user: it must play when he wakes after the gas): it was lost when he had lain down himself (floor or bed), because the sleep held the screen. `Night()` now sets `wokenPending`, and `PitManager.Update` plays `PitWokenScene` as soon as no sleep, scene or talk holds the screen; the sleep's own "get up" is skipped then (the scene gets him up). Its last shot is pulled back (RoomHalf − 7 m, 46°) so the whole number is in frame for the 3 s hold. Checked in play: slept on floor 60 at 23:00, gassed, the scene on floor 30 ending on the whole "30".
- **The platform's lamp** (the user: a lamp over the slab to light what's on it): `PK_PlatformLamp` (pit_kit.py "lights"; preview `Blender/previews/pitkit_platform_lamp.png`). Two iron bars are crossed between the four chains 3 m up, and an iron cage lantern hangs on a short chain from their ring. `PitPlatform.Build` hangs it and adds a warm point light (3, range 6.5, flickering) 1.9 m over the top. Checked in play on floor 60: the food on all six stones reads in the dark.
- **When the next gas comes** (the user): once the hero has been gassed once (`PitWorld.GasSeen`, `lastMoveDay > 0`), a line under the clock (`SurvivalHud` "Next Gas", from `PitManager.NextGasLine`) reads e.g. "Next gas in 1 d 15 h  (Day 82, 00:00)". `PitWorld.NightsToGas` counts the midnights. It is hidden on floor 0, at the Bottom and before the first gas. Checked in play on a copy of slot 1. Test `NextGas_IsKnownOnceItHasCome_AndCountsTheNightsRight`. (The hero's gas order stays 60 → 30 → 73 → 6 → 60…)

## 2026-11-07: the gas reshapes people; Ember on floor 30; Rat Sense on his floor only (the user)
- **The gas scatters everyone at random** (`PitWorld.Gas`, no longer by temper; a cruel one sent to a shrine floor is sent on half the time). Then `Settle` changes them:
  - the Pit's wear: one step crueller with `AngerChance(gases)` = 3 % × gassings so far (`GasesSoFar` = lastMoveDay / 3), at most 40 %;
  - then the floor: Ledge 35 % one step kinder, Rot 30 % crueller, Hungry 40 % crueller and 25 % go mad (`PrisonerData.mad`, a new field: mad look, `SkillOf` → Mad);
  - a changed temper redraws how they meet the hero; their favour stays.
  - Checked in play on a copy of slot 1, one gassing: kind 60 → 58, neutral 123 → 116, cruel 117 → 146, 21 gone mad, at most 9 on a floor.
  - Test `AfterTheGas_TheyScatterAnywhere_TheTopCalms_TheHungryMaddens_AndAllGrowCrueller` (replaces the old by-temper test).
- **Ember cut into floor 30's wall** (the user: a mage needs a fighting spell): `PitWorld.EmberFloor` = 30, the second of the hero's gas floors. It shows only once the gas has woken him there (`GassedTo`); before that floor 30 keeps its usual writing, if any. Checked in play: after the gas, the writing on floor 30 is `skill_pit_ember`. Test `EmberOnFloor30_OnlyOnceTheGasHasBroughtHimThere`.
- **Rat Sense** marks only his own floor: the slab only when it stands at his floor or he rides it, and floor items by their floor (it used to reach 20 m, through the hole to the floor above).
- **Rat Sense shows what the floor-mates carry** (the user): a mark over the head (2.3 m) of anyone on his floor holding something to eat or drink, red for a dead man's meat and green for anything else (prisoners' things keep no spoilage). It now marks only edible or drinkable things (`Edible`: PitUse Eat or Drink): the slab's and the floor's weapons, scrolls and cures had been marked green too. Checked in play on floor 62 (copy of slot 1): stew green, dead man's meat red, a spear unmarked.

## 2026-11-07: ropes both ways, prisoners' ropes, stacks of four (the user)
- **Stacks:** a hand or pocket holds up to 4 of the same thing (`PitItems.MaxStack`, `Stacks`). Taking onto a place with the same thing (both spoilt or both clean) adds to it. Weapons and the water jug don't stack. `UseUpOne` takes one from a stack (a rope hooked). A deal undone gives back the whole payment (`Take(..., whole)`).
- **The rope, both ways:** using it walks him to the nearest rim and shows ▲ ▼ ✕ above his head (`PitRopeChoice`).
  - ▼: the hook over this rim and straight down it; the rope hangs, as before (two tugs below to take it back).
  - ▲: the throw, the hook over the rim of the floor above, a slower climb up, over the edge, and the rope hauled up after him into a free hand (or at his feet).
  - No ▲ on floor 1 (no rope to floor 0: that way out is the story's); ▲ from the Bottom is allowed; a blow ends the choosing.
- **Prisoners' ropes** (`PrisonerData.rope`): about 3 % own one (7 % in the Drip and Rot), never Corvin. An older save gets its ropes dealt once on load (`PitData.ropesDealt`). A coil shows in their left hand unless they carry a lamp.
  - The dead drop it where they fall (`PitWorld.DropRope`).
  - The kind, or a neutral one who likes him (favour ≥ 2), sell it for two portions ("Your rope for two portions of my …?").
  - A thief who snatches his rope keeps it as his own.
- **Ropes left don't vanish** (the user): his hanging rope, once he is off those two floors, and ropes lying on floors, are taken by someone there, 50 % a night, and become theirs.
- **They use them:** each night the hungry (satiety < 0.35) climb a floor up and the cruel go a floor down, 25 % (50 % onto the hero's floor). Never onto floor 0, never to the Bottom.
  - By day (`PitManager.PrisonerRopes`, every 1.5–3 min) one of his floor-mates may hook a rope and climb out of sight, up or down, or a cruel one from the floor above comes down a rope onto his floor, for him.
- Checked in play on a copy of slot 1:
  - 18 prisoners got ropes;
  - ▲ from 61 to 60, rope back in hand; ▼ from 60 to 61, rope hanging from 60;
  - a hungry one climbed out of sight 62 → 61; a cruel one came down 61 → 62 and went for him.
- Tests: `Hands_StackTheSameThingUpToFour_NotWeapons_NotSpoiltWithClean`, `Ropes_SomePrisonersOwnOne_LeftRopesGetTaken_TheyClimb_AndTheDeadDropTheirs`; the older hands test was updated to stacking.

## 2026-11-07: time speed, cures for the deep, the poison gives health back, the slab cuts ropes (the user)
- **Time speed** (`Core/GameSpeed.cs`): a button top right in the Pit under the next-gas line, "Time ×1/×2/×3/×5", each click the next. It speeds the clock (`GameSession`) and the needs (`HeroSurvival`, `HeroDesertNeeds`) only. The hero, fights, the platform's movement and its stops keep their pace.
  - Back to ×1 when he goes to sleep, on the gas, on a death (scene reload) and when leaving the Pit.
  - Also back to ×1 when the slab sets off, and whenever the moving slab is within two floors above him (the user: so it isn't missed).
  - Floors above eat out of sight as before, unaffected. Checked in play: ×2 gives 3.2 game minutes a second (×1 is 1.6).
- **The platform's stops while riding are 30 s** (`riderStopSeconds` was 8).
- **Cures for the deep** (the user, at floor 61 on max poison):
  - the slab carries 6–10 antidotes and 5–8 healing potions a day, and 25 % of days a **pure antidote** (`pit_antidote_pure`, all the poison; gold vial `PK_Vial_Gold`; icon);
  - prisoners take a cure only when poisoned, a potion only when hurt (≤ 80 %), up to four of one kind (`PrisonerData.offCount`; `PitWorld.AddOff`, `TakeOff`, `OffCount`), so plenty reach the deep;
  - Rot and Hungry prisoners carry 1–4 antidotes (25 %, 35 %), 6 % a pure one (`GiveCures`; an older save gets them once on load, `curesDealt`; 74 in the user's save). They drop all of it when they die.
  - **Bitter moss** (`pit_bitter_moss`, 15 % of the poison) grows in a wet seam on the west wall of about half the Rot and Hungry floors (`PK_BitterMoss`, `PitMoss`, `HasMoss`). Right-click to tear off a fistful (`PK_MossBunch`); once a day a floor, it grows back overnight (`mossPicked`).
- **The poison gives back what it locked** (the user: 400 of 500, cured, is 900 of 1000): `HeroPoison.GiveBack` adds to health, mana and stamina what the lower poison unlocks; what was lost stays lost. Never on a dead hero, nor on a load. Checked in play: 16/21 at 98 % poison → 551/556 at 48 % → 1065/1070 clean.
- **The slab cuts a rope he's on** (the user): climbing up or down while the moving slab passes his height, the rope is sheared, he falls, and it's a death ("The slab tore through the rope. You fell — and everything went black."; the wake-up scene: "...The rope. The slab came down on it."). Not play-tested (timing).
- Tests: `Cures_ManyOnTheSlab_TakenByNeed_StackedToFour_TheDeepCarrySome_MossDown_ThePureTakesAll`, `TimeSpeed_CyclesOneTwoThreeFive_AndBack`; the older grab test now poisons its taker.
- **×10 added** to the time speed (the user): ×1 → ×2 → ×3 → ×5 → ×10 → ×1. PitTests 44/44.
- **Waking from a death** (the user, everywhere): food, water and energy at half as before, now **health at 75 %** (was full) and **the poison halved** (was as saved); mana and stamina full (`GameSession.WakeAfterDeath`, `DeathHealth`, `DeathPoison`). Checked in play on a copy of slot 1: poison 98 % → 49 %, health 409/546.
- **More Pit fixes (the user):**
  - the wake-up scene moves any prisoner within 2.5 m of him 3.5 m away first (he woke inside one);
  - things put down lie untouched 60 game minutes (`FloorItemData.droppedAt`, `PitManager.LongDown`). Then a prisoner goes for one only if they need it (food when hungry, a cure when poisoned, a potion when hurt, a weapon with a free hand, a rope when they have none, water), or anything if cruel, and if it fits their hand (stacks of four); they take one at a time. Checked in play: a dropped stew untouched for the wait, then taken by a cruel floor-mate;
  - Ember costs **50 mana a second** (was 1.5; asset and PitBuilder);
  - the Ember writing is on floor 30 **always**, not only after the gas (the test is renamed `EmberOnFloor30_GassedToIsKnown`);
  - bars never show current over max (1001 / 1000 came from a fractional max under poison: `UIBar.Set` caps the shown current).

## 2026-11-07: Nyx's care in a window, her health, her scene tells the way out (the user)
- **Her needs, as Chapter IV shows the survivor's and Ezra's** (`Pit/PitNyxNeeds.cs`): her name and three round gauges at the top (food, poison, **health**: new `hud_health` icon drawn by `PitBuilder.MakeHealthIcon`). They update live while he's by her at the Bottom (or her window or talk is open), until she's up.
- **Giving things in a window, not talk choices** (`Pit/PitNyxPanel.cs`): "Let me see what you need." in her talk (`nyx_window`; dialogue asset and PitBuilder) opens a window with a line on how she is and a "Give" button for each hand and pocket (the four "give her what's in my …" choices are gone). Esc, the cross or walking off closes it.
  - Food: half a stomach a portion.
  - Antidotes take their own share (`CureOf`: pure all, moss 15 %).
  - A healing potion now adds 50 health.
- **Her health** (`ch6_nyx_health`, starts at 1): she mends in the dark on her own once she's clean and has food in her, about 8 game hours from nothing (`PitStory.NyxMends`, by the clock, so the time speed hurries it).
- **She stands** (`CheckUp`) when clean, fed to half or more and whole, with him at the Bottom.
- **Her scene** (`NyxStandsScene`, in the gallery as before) now ends with the way out: the slab turns at the bottom and goes up fast and stops for nobody, they ride it past the top into the kitchen, "Leave the guards to me. You keep up." In a new two-shot from the room's side. The scene also moves his stand-in to her side first (fed from in front of her, he had stood in the camera's way).
- Checked in play on a copy of slot 1 (the user is at the Bottom with her):
  - the gauges and the window at 0 / 100 / 1;
  - a pure antidote and two stews → 100 / 0 / 1 at once;
  - 4 h → health 54, 8 h → 100 → she stood, her scene played with the way out.
  - The opening close-up of her is dark (her hood), as before.
- **2026-11-08 (the user):**
  - her window is icons now: the four things he holds (both hands and both pockets) as item slots with their counts, a label under each, and a click gives it (`PitNyxPanel` with `ItemSlotView`; the text list is gone);
  - the next-gas line shows at the Bottom too (it had been hidden there, which looked like it vanished after talking to Nyx).
  - Checked in play on a copy of slot 1: the icons show, and a click on the pure antidote took her poison 100 → 0 (2 left).

## 2026-11-08: escape music only with Nyx, several ropes, time speed on floor 1, Ember's crackle (the user)
- **The rising music** (`MusicKind.PitEscape`) only when riding the slab up **with Nyx on her feet** (`PitManager.Escaping`); floor 0's part is unchanged.
- **Several of his ropes can hang** (`PitData.hung`, a list of `HungRope`; an older save's `ropeFloor` moves into it on load):
  - a second rope hooks anywhere one isn't already hanging from that rim (no more "your other rope still hangs");
  - `ropeNotes` keeps the floors where he left them, and while he holds no rope a line top right (under the time button) reads "Your ropes: floors 1, 80";
  - prisoners still take left ropes (each one, 50 % a night, when he's away);
  - when he comes to a noted floor and it's gone: "Your rope is gone from floor N. Someone's taken it." and the note goes. Tugging one down clears its note.
- **Time speed on floor 1**: the "slab near" reset now only acts while the slab comes down (it stood at floor 0 after a run, one floor above, and kept undoing the speed).
- **Ember's crackle** lives on the flame (`FireSound` on the glow): it stops the moment it's put out (the one-shot fireplace recording had played on).
- Checked in play on a copy of slot 1:
  - ×3 held on floor 1;
  - with one rope hanging from 80, a second was hooked on floor 1 and climbed down, and the line read "Your ropes: floors 1, 80";
  - Ember's sound playing while lit, stopped on putting it out.
- PitTests 44/44 (the rope test now covers two ropes and the old-save move).
- **Nyx's thirst; the slab leaves 12 s after he boards** (2026-11-08, the user):
  - she has water too (`ch6_nyx_water`, a gauge with the water icon). Water and food start at 1 % and never show below (`NyxFood`/`NyxWater` floor at 1). Each sip of a jug gives her 35;
  - she mends only with food and water at 25 % or more (`NyxMendsFrom`), and stands with both at 50 % or more, clean and whole. The night takes from her water as from her food;
  - once he's on the slab at a stop it leaves in **12 s** (`BoardedLeaveSeconds`; the 30 s stops while riding stay);
  - checked in play on a copy of slot 1: food 1, water 1 → water 71 after two sips; boarded at a stop, 8.8 s left 3.2 s later.
- **Spells can be set anywhere in the Pit** (2026-11-08, the user: Chapter VI is not a dungeon): `SkillAssignPanel.InTown` is true while `PitManager.Current` exists, so which spell sits on Q/W/E/R can be changed there. Checked in play at the Bottom.

## 2026-11-08: the user's list for Chapters V–VII went into the backlog (planning session; nothing built)
- The user's notes were clarified in question rounds and written as jobs 54–67 in `ashvale-backlog.md`:
  - V: the dice den side quest; a manacling-and-escape cutscene before the chase; a new capture cutscene.
  - VI: the opening (the Council in shadow, Hask's cart, the blow to the head); talking with prisoners; stronger
    prisoners by depth; no attacks in or 3 s after cutscenes; attacks on the platform; music per floor zone; the stop
    times (12 / 30 / 8 s); the gas order 60 → 30 → 73 → 6 → 78 → random; Nyx climbing aboard; floor 0 seen from the
    platform, and the escape scene starting when it stops.
  - VII: a real night on the title backdrop, a fixed 45° camera over a road with travellers, the Greyspine on the
    horizon.
- New story fact for Story line planning: Ezra killed Vellmark's governor on Ruler's Day.

## 2026-11-08: Chapter VII's council: messenger 1 changed (Story line planning; docs only)
- The user's choice (via Planning, backlog job 57): Chapter VI now opens with the Crown Council talking about Ezra's
  escape and the Governor's killing, so in Chapter VII's opening council messenger 1 says "the Sword is still not found"
  and messenger 2 (the Shadow out of the Pit, with the hero) stays the shock. `ashvale-chapter7-design.md`, "Story and
  cutscenes" 1, updated. The built VII council scene still needs this change (Chapter VII session, with job 57).

## 2026-11-08: Chapter VI backlog 57, 58, 60, 61, 63–66 (Chapter VI session)
- **57, the opening:** `Cinematics/PitOpeningScenes.cs`:
  - `PitCouncilScene` ("The Crown Council", four rulers in shadow, the same seats as VII's): the governor dead on
    Ruler's Day, the Sword gone through "a circle, the Traveller's work", `{Epithet}` sent to the Pit.
  - `PitRideScene` ("The Ride In"): Hask walks the prison cart up to one small stone house; the hero's privy joke,
    "the house is only the lid"; a guard's cudgel, black.
  - A new Pit runs council → ride → `PitArrivalScene` (`PitScenes.ArriveWhenShown`, new flag `ch6_seen_opening`; each
    scene starts the next only once the last has ended). Both are in the Gallery.
  - Sets: the menu "Ashvale/Chapter 6/Build Opening Sets" (`Editor/PitOpeningSets.cs`) puts "Opening Sets" in Pit.unity
    (Council Hall at x −4000, Prison Road at x −4200, both off). New Blender pieces in `pit_kit.py`, group "outside":
    PK_PrisonHouse, PK_RoadDirt, PK_GroundPatch, PK_Hillock, PK_DeadTree (+ mud, grass_dry, slate, bark materials).
- **58:** `Pit/PitLines.cs`: each prisoner has 2–4 lines of their own (why here, the Pit, Nyx, the Bottom, the Crown),
  bitter deep down, fixed by id; "Go on." walks through them, then rumours. Talk never changes attacking.
- **60:** `EnemyAI.HeldOffByScene`: in the Pit nobody attacks for 3 s after a cutscene (`Cutscene.JustPlayed`).
- **61:** prisoners of the floors where the slab stops with him aboard are spawned and can attack him.
- **63:** rider stops: 12 s; 30 s if he's hurt during the stop; after 5 calm stops in a row, 8 s.
- **64:** gas order 60 → 30 → 73 → 6 → 78, then a random floor (never the one he's on). Old saves go on from there.
- **65:** Nyx jumps onto the slab (an arc), no teleport.
- **66:** floor 0 is drawn as the slab rises to it; with Nyx the escape scene starts 1.5 s after the slab stops there.
- Tests: two new Pit tests (gas order, prisoner lines); the gas-order test updated. Pit/Gallery tests pass except
  "The Irons" (another session's Gallery entry, no SeenAs key). Opening scenes play-checked from the Gallery (saves
  backed up, md5 the same, slot 4 removed). 60/61/63/65/66 not play-checked by hand.
- **59** (later the same day, the Balancing session's numbers): a step per zone on top of `Toughness(floor)`,
  `PitTuning.zoneHealth` {1.25, 1.40, 1.60, 2.00} and `zoneDamage` {1.25, 1.35, 1.50, 1.75} (the Bottom as the Hungry),
  zone bounds from `PitWorld.Zone`; `HealthFactor`/`DamageFactor` used in `PitPrisoner` (rounded, min 1). Floor 80:
  ×3.6 health, ×3.15 damage. Test `Prisoners_GetStrongerByZone_OnTopOfTheDepthCurve`.
- **The ride in, matched to Chapter V's new "Taken"**: night (a cold moon, the lamp at the door), the hero bare-handed
  and unarmoured, his chains rattling as the cart rolls.
- Still open: 62 (11 CC0 candidates in `Docs/Ashvale/MusicCandidates/`, not to be committed; the user listens and
  picks 7).

## 2026-11-08: backlog 49, 52, 53: own moves, shared moves for everyone, cutscenes watched (Cutscenes session)
- **49, own moves:** nine keyframed moves on the KayKit rig in Blender (`Blender/tools/own_moves.py`, built into
  `V_kaykit_extra.fbx` by `mixamo_retarget.py`). They are Mx_TakeHand, Mx_Hug, Mx_HoldBehind, Mx_HandOverEye,
  Mx_CloakOff, Mx_Fish, Mx_Carry, Mx_Swim and Mx_ClimbUp. The user approved them; they are in
  `Player.CutsceneMoves` (46 moves now). Used in:
  - the cemetery (take hand, then the hug);
  - the news (the mourners cry, the pullers tug the rope);
  - the Throne (Nyx's hand over her eye, Ezra holding Morwen from behind);
  - She Stands in the Way (the cloak comes off);
  - the Chapter IV buddy fisher (fishes when idle, `BuddyFisher.holdingRod`).
- **52:** `KayKitAnimations.AddSharedMoves` gives the Chapter IV rigs and Kael, Mira and Ysolde the shared triggers
  (Cheer, Hit, Cast, PickUp, Sit, LieDown and so on) beside their own Idle/Walk/Attack/Die. It also gives them the
  cutscene moves.
- **The editor hang, and the batch runner:**
  - The first "add the cutscene moves to everyone" run held the editor for ~1.5 h: `RemoveState` records undo, and
    the stack overflowed. The user restarted Unity.
  - Now `Undo.ClearAll()` runs before each controller.
  - New `KayKitAnimations.AddCutsceneMovesBatch(size)` (menu: Cutscene moves: next batch of 10 / start the batches
    over) does a few bodies per editor call and resumes from `Library/AshvaleCutsceneMovesDone.txt`.
  - Ran in 14 batches (1 × 5, then × 12) of 20–55 s each, with 0 failures; 156 controllers checked to have Mx_Hug,
    Mx_CloakOff and Mx_Swim.
- **53 (partly):** nine gallery scenes recorded and watched (The Cemetery, The News, The Opening, She Stands in the
  Way, Ezra, The ghost ship, Ezra collapses, Kael, the semi-final). Two cameras fixed and re-recorded:
  - the cemetery hug: the camera sat inside their heads; it now stands back and to the side;
  - Kael at the stall (Ruler's Day): the camera stood behind Kael's hood; it is now over the hero's shoulder.

  Later the same day, ten more were watched: The Secret Room, The Way Down, The Crown, The Traveller's Last Fold,
  Across the River, Nyx's Map, The Old Wood, The Fen Fire, He collapses and The Fall. Two more cameras were fixed:
  - The Crown: the hero walked into the low crown shot to pick it up; a side shot now comes first;
  - The Traveller's Last Fold: "Nyx lays his cloak over him" showed only the gate's walls; the camera is now back on
    Vaelor, and Nyx bends to lay the cloak.

  Backlog 53 is done.
- EditMode 342/343 after the first fixes: the one failure is "The Irons" (another session's new Gallery entry, no
  SeenAs key). After the Crown/Fold fixes (rerun once the editor was reopened): again 342/343, the same failure. Saves backed up and md5-identical; slot pref set back to 1.

## 2026-11-08: backlog 50–51, the slithering cobra and creature knees (backlog session; the user: "perduok daryti", 50–51 kept here)
- **50, the cobra:** a new model made in Blender, `Blender/Cobra_Slither.blend`, exported over `Art/Resources/Creatures/Cobra.fbx`
  (the old one is in git).
  - The body: 2.4 m, 6.4k tris. The back two-thirds lie on the ground; the neck rears 0.65 m with a teardrop hood; the
    head has eyes, fangs and a forked tongue.
  - Same slot names (Hide_Cobra, Mark_Cobra, Belly_Cobra, Eye_Snake, Fang, Tongue), so the skins and the tint stay.
  - The rig: a root bone "Body" (the existing bob, lunge and rear move it), Spine_1–11 to the tail tip, Neck_1–4 and
    Head. Each vertex is weighted along the spine.
  - `CreatureVisual.Slither` sends a travelling wave down the Spine bones (5° standing, up to 17° moving, smaller while
    rearing) and sways the neck a little against it. A creature without Spine bones winds as before.
  - Used by the Desert Cobra, the tree viper (c10) and the Wildwood snake.
  - `LocalBounds` now also reads skinned meshes, so the death fall still works.
- **51, knees:** `Editor/CreatureKneeSplitter` (an AssetPostprocessor on `Art/Resources/Creatures/*.fbx`, version 2):
  - cuts every `Leg_L*` / `Leg_R*` at 45 % from the hip into a new "_Thigh" mesh and a child "Knee" (pivot at the knee);
  - triangles across the cut are kept on both halves; claws below the knee move to the Knee;
  - skips Bat, Vulture, GiantMoth, GiantMosquito and ChainedGhost;
  - 244 leg parts, none empty. The FBX files themselves are unchanged.
  - Version 1 changed the imported mesh in place and lost the thighs; fixed the same hour.
  - `CreatureVisual` finds each Knee and its bend axis (foot back and a little up, whatever way the leg hangs). It bends
    them up to 40° with the step lift, and folds them 55° in the death fall.
- Review sheet: `Docs/Ashvale/Sheets/creature_motion.html` (rest / mid-step stills for 23 models). **Approved by the
  user (2026-11-08).**
- **Play-tested live (2026-11-08):**
  - A cobra, a wolf and a spider were built with `CreatureVisual.Build` on the Title scene and walked at 2.2 m/s; no game
    was loaded and nothing saved.
  - The cobra runs a clear S-wave with its head up. The wolf's knees bend in step (about 28° on alternate legs) with
    the paws tucked back. The spider's legs bend at the arch.
  - Killed: the wolf falls on its side with its knees folded; the cobra flops sideways and stops.
  - The saves (backed up, set read-only) were byte-identical afterwards. Title is open and the slot is 1.
  - Test note: a Rigidbody mover needs interpolation, or `CreatureVisual` reads zero speed on frames between physics
    steps. In the game the NavMeshAgent's velocity is used.
- EditMode tests: 342/343. The one failure (`GalleryTests`, "The Irons" has no SeenAs key) is Chapter V's job 55 in
  progress; it was reported to that session.
- Blender is shared by every session: work in your own new file, and ask the session that has it open first.

## Chapter V: Bones, The Irons, Taken (backlog 54–56, 2026-11-08)
- **54, the dice den "Bones"** (a Rookery cellar, open 20:00–06:00):
  - The city side: `Editor/VellmarkBonesBuilder.cs` (menu "Ashvale/Chapter 5/Add the Bones cellar door to the open
    Vellmark"; the interiors door menu calls it too) places:
    - the cellar door (`VI_BonesCellarDoor`) with a lantern, a few metres from the Black Market's door, at (−117, −53);
    - the out spawn and the doorman "Grub" (`npc_c5_bones_doorman`). His spot is `vm_bones_door`, 19:30–06:30; by
      day he is "asleep at home" at the nearest Rookery house door. He is in `BuildingVisits.StayOutside`, because his
      spot's name looks like a building door.
  - Closed by day: `OpeningHours` (hours over midnight now work), with the message "The cellar door's barred…".
  - The room: `bones` (12×9, `Kind.Den`) in the interiors builder, using its own VI_Bones* models.
    - The boss Vesper Kine sells your own table for 150 g. The dealers are Old Coll and Two-Thumbs Tilly.
    - Visitors: Lucky Mags, Fenn Doyle and Master Sorrel.
    - Three tables (`BonesTable`); the corner one is "yours".
  - The game: `City/BonesGame.cs` (rules and the dawn) and `UI/BonesTableWindow.cs` (the table screen).
    - You and the house each throw 2 dice; the higher total wins, and a tie goes to the house.
    - After your throw: raise (the stake doubles), stay, or fold (you lose half). Stakes are 1–500 g.
    - The camera sits at the table and the hero's own model is hidden while he sits. The dealer and 0–2 gamblers sit
      round the felt. The dice tumble and land on their faces; coin piles show the stake.
    - At your own table you are the house: you put up a pot, and gamblers with different personalities sit down one
      by one.
    - Dawn: the Cathedral bells at 06:00 bring a warning. The Watch raids at 06:15: all the gold you carry is taken, a
      50 g fine goes on your debt (paid to Vesna Crane), and you're put out in the street.
  - Quest "Try Your Luck" (`q_ch5_try_your_luck`):
    - It starts from the townsfolk's news ("Anywhere a body can try their luck?"), or when you walk in.
    - Its steps are visiting and playing a round; the waypoint is `vm_bones_door`.
- **55, "The Irons"** (`Cinematics/ArenaIronsCutscene.cs`, in the Gallery):
  - Right after Ezra's attack, the guards come over the barrier and get the irons on the hero's wrists.
  - He swings the chain, puts one guard down and runs out through the gate.
  - `RulersDay.EzraAttacked` → the irons scene → `RulersDay.ChaseBegins()` → the chase. The chase message says why
    there are no spells and no bag.
- **56, "Taken" rewritten** (`CaptureCutscene` in `RulersDayFinale.cs`):
  - The locked gate at the dead end; then a key turns, and Captain Hask stands in it.
  - The Watch fills the open end, and one guard comes down the ladder. The hero is held in a ring of spears and chained
    wrists and ankles; his gear is taken.
  - A "That night" card follows. The hero is marched by lantern-light to the prisoners' cart in the street, and it rolls
    off to the Pit.
  - Then come the morning poster and the "Chapter V / The Fall" title. The old north-gate cart shot is gone.
  - Hand-off agreed with the Chapter VI session: its ride opens at night, chained, no gear.
- **Play-tested on slot 4** (slot 1 read-only; afterwards slot 1, its .bak and seen_cutscenes were byte-identical,
  slot 4 deleted, ActiveSlot 1, Title open):
  - the door, Grub and the room; a full round (raise); the bells and the raid (gold 880 → 0, debt +50, out in the
    street);
  - The Irons into the chase;
  - Taken, three passes with camera fixes (the first cut was blocked by the big heads, a wall and the cart roof).
- EditMode tests: 344/344. **Renders approved by the user (2026-11-09, "patvirtinu")**: the Bones kit
  (`Blender/previews/vi_kit_bones.png`, `vi_kit_bones_small.png`) and the shell (`vi_shell_bones.png`).

## 2026-11-08: Chapter VII's council (from backlog 57) and the title backdrop (backlog 67)
- **The council** (`CouncilScene` in `WildwoodCutscenes.cs`; the user's choices):
  - The council thinks the Traveler is in the Pit: "In the Pit, where he belongs. Ten thousand steps down; he'll never
    see the sun again." Then "That thread is tied. The plan holds."
  - Messenger 1: "The Sword is still not found. Not a trace of him since Ruler's Day." Chapter VI's new council
    already has his escape, so it isn't news here.
  - Messenger 2 stays the shock: the Shadow is out, "And {epithet} went out with her." Then "How? Who let this
    happen?…", and the head's "Then the plan changes…" as before.
  - The four seats and the shadow colour are unchanged, so Chapter VI's council can match them.
  - The gallery subtitle and `ashvale-chapter7-design.md` were updated to match.
- **The title backdrop** (`Editor/WildwoodBuilder.Title.cs`, menu "Ashvale/Build Chapter VII title backdrop
  (scene)"; the old `BuildTitle` was removed from `WildwoodBuilder.cs`):
  - **Why the trees glowed:** the Title scene's ambient mode is Skybox with the default daytime sky, so the dark
    night colour was ignored. `TitleScene.LoadWildwood` now sets a flat ambient and reflections at 0.12.
    `SkyDome.TitleSky` (new) puts the night HDRI behind the backdrop.
  - **Fixed camera** (`WildwoodTitleView`): 40 m up, about 20° down, FOV 62, no sway (`TitleScene.fixedView`).
    - The user chose this over 45° (at 45° the horizon falls out of the frame).
    - It is turned 20° left, so the road sits in the part of the screen the menu leaves free.
  - **The great road** runs through the middle toward the horizon. Forest on both sides: about 4,200 trees near
    (broadleaves by the road, pines deeper), about 2,600 far pines out to the mountains' feet, and ground growth
    (`GroundGrowth.extraRange`, new, drawn 150 m further). A signpost, a guard post with the poster, and a fence by
    the road.
  - **On the road** (`World/TitleRoadTraveller`, new; walks the road to and fro):
    - two covered wagons with lanterns (hooves and wheels heard)
    - two road wardens, one with a torch
    - a traveller with a lantern
    - a tracker with a torch and his hound
  - **The Greyspine:** a faceted ridge band 1.4–2.6 km off, up to about 330 m (`Art/Meshes/WildwoodTitleGreyspine.asset`;
    rock and snow materials, with a faint glow on the snow so it shows in the haze). Fog runs 70–3600 m.
  - `TitleTorchWalker` (the old backdrop's walker) is no longer used.
- **Checked in play** (`DebugChapter = 7`, then set back to 0):
  - the title backdrop: night, travellers' lights moving on the road, the snowy ridges under the night sky;
  - the council from the gallery: it plays, and `{epithet}` fills in.
- EditMode **344/344**. The user's saves are byte-identical. The editor is on Title.

## Interiors audit, Chapter I: Ashvale's own furniture (backlog 1, 2026-11-09)
- **What was borrowed** (a scan of Town.unity's five walk-in buildings: the Inn, the Adventurers' Guild, the
  Blacksmith, the Alchemist and the General Trader):
  - Saltreach furniture fitted on the shell boxes: SR_Counter in all five, SR_Table ×2 and SR_Fireplace in the Inn,
    SR_Bench and SR_Painting (the notice board) in the Guild;
  - 66 Kenney pieces in the Interior Decor: tables, chairs, barrels, chests, pots, potions, shields, swords, spears,
    banners, lanterns and stall-benches.
  - The walls, floors and roofs are already Ashvale's own kit (AVK_*), and the decor groups are AV_* (furniture.py).
- **Now Ashvale's own:** `Blender/tools/av_interiors_own.py` (24 pieces, `Art/Props/Ashvale/Interiors/Own/AV_Own*.fbx`;
  .blend `Blender/Ashvale_Interiors_Own.blend`):
  - Every building has its own counter:
    - the Inn's honey-pine bar with a brass foot-rail and taps;
    - the Guild's navy desk with gold trim, the crest and a leather writing top;
    - the Blacksmith's iron-strapped oak slab with horseshoes;
    - the Alchemist's plum counter with gold moon and star inlays;
    - the Trader's green counter of drawers.
  - The Inn's X-legged tables and fieldstone hearth (oak mantel, plates, a crane); the Guild's cushioned bench and its
    hooded notice board.
  - In Kenney's places: barrel, ladder-back chair, chest, clay pot, flask, round and town-guard shields, sword, spear,
    low table, the Guild's banner (crossed swords), red and green wall banners, a hanging lantern and a plank bench.
- **The swap:** `Editor/AshvaleOwnInteriors.cs` (menu "Ashvale/Chapter 1/Own interiors: replace the borrowed
  furniture in the open Town"; it can run again).
  - The big pieces are fitted to the shell boxes, which keep their colliders. Counters and the desk face the door;
    the hearth, bench and board face into the room.
  - Each Kenney piece is replaced by its counterpart, fitted into the same bounds; a collider it had moves across.
    Wall decor still hides with its wall.
  - The Kenney objects stay switched off and tagged EditorOnly, so builds strip them.
  - Result: 10 shell pieces and 66 Kenney pieces. Town.unity is saved; checked by rendering each room from above.
- **Chapter IX's AshvaleRuins** (a copy of the town) is not touched; the user decided it gets its own set in its turn.
- Renders for the batch approval at the end: `Blender/previews/av_own_counters.png`, `av_own_room.png`,
  `av_own_small.png`, `av_own_arms.png`.

## The prison cart: no crystal (2026-11-09)
- At the user's choice ("Pašalinti"), the glowing violet crystal bands on the crates inside the cart are gone. The
  Chapter VI session had spotted them in "Taken" and the Pit ride. The cart keeps its lantern light (the Taken scene's).
- `Blender/PrisonWagon.blend`: the 18 Prop_Crystal faces are deleted and the slot is dropped.
  `Art/Props/Vellmark/PrisonWagon.fbx` is re-exported; its geometry, hubs and pivots match the old FBX exactly
  (compared in Blender), minus the crystal.
- `Resources/Visuals/PrisonCart.prefab` (used by "Taken" and `PitOpeningScenes`) needs no change.
- Vellmark's parked Grey Wagon uses the FBX's meshes with its own material list. Its Prop_Crystal entry is removed,
  so the seal keeps its colour; Vellmark.unity is saved.
- Checked by rendering the cart from both sides: no violet. Pit.unity holds no cart.
- Town's NavMesh is baked when the scene loads (Level/NavMeshBuilder), so the furniture swap needs no editor bake.

## Interiors audit, Chapters II and III (backlog 1, 2026-11-09)
- **Chapter II (Sunscar): nothing to change** (the user agreed to skip it). There are no walk-in buildings: Sunwell's
  houses are seen from outside only, and the Temple and the Canyon are dungeons built at runtime. The dungeons'
  shared prop kit (Resources/Props, Kenney-based) is a separate matter, left for later.
- **Chapter III (Saltreach):** its houses already use its own SR_* furniture and SRK_* kit. Three things fixed in
  Coast.unity:
  - **The Warehouses and the Sea Chapel** were walled with Ashvale's church-stone kit (141 pieces). They now use
    Saltreach's own sea stone: SRK_StoneWall, SRK_StoneWallWindow (Saltreach's square window, teal shutters),
    SRK_StoneWallFill and SRK_GableStone (`Blender/tools/sr_own_pieces.py`, .blend `Blender/Saltreach_Own_Pieces.blend`).
    They are swapped at the same transforms, and the hide lists follow. `TownKitDresser.Path` now picks the SRK stone
    for Saltreach's buildings. The chapel's AVK_Belfry is still Ashvale's (it was not on the list).
  - **The Town Hall's** long table, two benches, notice board, five notices and cold hearth were plain cubes. They are
    now SR_LongTable, SR_LongBench, SR_NoticeBoard, SR_Notice and the existing SR_Fireplace, each fitted to its box;
    the boxes keep their colliders.
  - **75 fallen chairs** in the houses were still their cube stand-ins: their boxes sit one level deeper, so
    `FurnitureSwap` had missed them. It now finds them and puts SR_ChairFallen in.
    - Also fixed in `FurnitureSwap`: a rerun used to destroy every model already swapped in and never put it back
      (the destroyed reference read as null). That had never been saved: it was caught on a scratch run here, and the
      scene was reloaded before the real run.
  - Tool: `Editor/SaltreachOwnPass.cs` (menu "Ashvale/Chapter 3/Own pieces: …"); the shared box fitting is in
    `Editor/PieceFit.cs`.
  - Checked: no AVK wall left in Coast; no empty references in any hide list. Renders: the Warehouse inside and out,
    the Town Hall, the chapel, the smokehouse.
- EditMode 344/344. Renders for the batch approval at the end: `Blender/previews/sr_own_stone.png`, `sr_own_hall.png`.

## Interiors audit, Chapters IV and V (backlog 1, 2026-11-09)
- **Chapter IV (the galleon):** it has no furniture borrowed from another chapter. The hold is a dungeon built at
  runtime, and many of its props are runtime primitives: about 115 CreatePrimitive sites in Scripts/Ghost (the
  tent, the roaster, the filter, the deckhouse, braziers, chains, the throne, coffins, the chapel's things…).
  **The user handed that to the Chapter IV session** ("tegul IV sesija daro"); the brief was sent to it.
- **Chapter V (Vellmark):** the 11 interiors and Bones are already its own (VI_). The Catacombs (the guild job's
  crypt) were dressed with six Kenney MiniDungeon pieces through `DungeonManager.styleDecor`. They now have their own
  six, at the same sizes (`Blender/tools/vellmark_catacombs.py`, .blend `Blender/Vellmark_Catacombs.blend` →
  `Art/Chapter5/Interiors/VI_Cata*.fbx`, Vellmark's VI_ materials): a crypt pillar with a skull niche, a burial urn,
  a heap of bones, fallen grave slabs, timber shoring and an ossuary box.
  - Catacombs.unity is saved with them, and `VellmarkAct2` (the crypt's builder) picks them, falling back to Kenney.
  - Checked by rendering them in Unity with their materials.
  - Note: av_interiors_own.py and vellmark_interiors.py both define `OUT`. When run together, the first export went
    to the wrong folder; it was moved in Unity (guids kept), and the script now has its own `CATA_OUT`.
- Render for the batch approval: `Blender/previews/vi_catacombs_own.png`.

## 2026-11-09: Chapter IV: the galleon's own props (backlog 1 follow-up), and the new camp tent everywhere
- **The user** (through the Chapter V session's interiors audit): replace Chapter IV's runtime primitive props with Blender
  models in the galleon's style. Asked first:
  - the hold gets its own set, replacing the shared Kenney kit there only (other dungeons unchanged);
  - the tent is renewed **everywhere** (`CampTent.BuildModel`: Chapter II's camp, its cutscene, and the galleon's deck);
  - glows and effects stay runtime (flames, embers, drain motes, breath, the bomb's salt ring, fog, rune rings, bars);
  - the deckhouse becomes a full model.
- **Blender:** `Blender/tools/c4_galleon_props.py` (uses vellmark_interiors.py's P builder), .blend `Blender/Galleon_Props.blend`.
  68 FBX → `Art/Resources/Galleon/GL_*.fbx` and `Art/Resources/Camp/Camp_Tent|Camp_FireRing.fbx`.
  - The palette is the galleon's own (GL_*: drowned grey-brown oak, tar, rust, verdigris, sailcloth, salt, bone).
  - The tent has its own CT_* materials.
  - The dead sailor (the frights' hanged and fallen body) is skinned (Skin + Subsurf), not blocky.
- **Unity:** `Editor/GalleonPropsBuilder.cs` (menu "Ashvale/Chapter 4/Set up the galleon's prop models").
  - URP materials in `Art/Chapter4/PropMaterials` (lamp/rune glass glows; deckhouse boards emit 0.25 as before).
  - Imports with no colliders, rig or animation.
  - Runtime loading goes through the new `World/PropModels.cs` (Local / Place / Swap / Part).
  - Every caller keeps its old primitives only as a fallback when a model is missing.
- **Swapped in:**
  - **The deck** (`GhostProps`, `GhostShipManager`, `BuddyFisher`, `HolyBomb`, `ShipEscape`): roaster, filter, rope bucket,
    the deckhouse, its two sea-chests, the black stairs' coaming, the rail rod, the float, holy bombs, the loose planks,
    the boat's davits.
    - The deckhouse is five pieces (walls and roof) registered in `BuildingInterior`, so the cutaway still hides them.
    - Its old wall boxes stay as colliders only.
  - **The hold** (`ShipHoldDress`, `DungeonManager.Hold/Props`, `FrightTrap`): ribs, knees, beam stubs, wall lanterns
    (lit or dead), cannons with ports, kegs, hammocks, shot, crates, barrels, sacks, rope coils, hanging chains, rotten
    timbers, sunken crates, skulls, weed, chart pages, the ladder, hatches (open and nailed), the salt circle and its
    lantern, the nailed stairway.
    - Hold only (`IsHold`): sea-chests (now turned together with their padlock), ship's keys, and barred gates with
      timber bars, beam and padlock.
    - The frights: the plank, the cabin door, its lantern (goes dark through `PropModels.Swap`), the porthole, the dead
      sailor, the gallows rope.
  - **The halls:**
    - Chained Hall: braziers, chain links, shackles, branch stairs.
    - Chapel: carpet with the compass rose (north red), braziers, plates (a separate face lights up), tables, letters,
      the hook, the open chest, the powder crates.
    - Dead decks: shelves and jars.
    - Captain's hall: coffins and bones, mast stumps, capstans, the bone throne.
    - Relic pedestals; the hiding cabinets; the Still Hall's cargo stacks and chest.
- **Seeds:** the hold's dressing draws the same random numbers in the same order as before, so a deck keeps its layout.
- **Checked:**
  - EditMode **344/344**.
  - Play test on slot 4 (the user's slot 1 read-only during it, byte-identical after; slot 4 deleted; slot 1 remembered;
    Title open). The deck with the camp up, then hold floors 1, 2, 3, 4, 5, 8, 9, 11, 12.
  - Model counts per floor; no console errors. Screens: the camp, the deckhouse, the poop stairs, the gun deck, the
    Chained Hall, the Still Hall, the Captain on his throne, the chapel.
  - The desert tent with its fire built in edit mode (tent, fire ring, embers, light).
- **Approved by the user (2026-11-09)**; the renders are in `Blender/previews/`: `gl_deck_service`, `gl_deck_rig`, `gl_deckhouse`, `gl_camp_tent`,
  `gl_hold_hatches`, `gl_hold_frame`, `gl_hold_gundeck`, `gl_hold_cargo`, `gl_hold_frights`, `gl_hold_gate`,
  `gl_halls_chapel`, `gl_halls_dead`, `gl_halls_relics`, `gl_halls_big`.
- **Not done (not asked, left for the user):**
  - The Chained Hall's architecture is still primitives: pillars with iron bands, the grand stairs, the gallery and
    balusters (`Dungeon/ChainedHall.cs`, walkable geometry).
  - The sea enemies' dress is too: weed strands, chains, tricorn braids (`AI/SeaDress.cs`, shared enemy code).

## Interiors audit, Chapter VI: the Crown Council Hall's own set (backlog 1, 2026-11-09)
- **The Pit itself** uses Chapter VI's own PitKit. **The Council Hall** set was the borrowed part: it is in Pit.unity
  (Opening Sets, `PitOpeningSets`) and also in Wildwood.unity (VII) and Westlands.unity (IX)
  (`WildwoodBuilder.CouncilHall`). It was built from Ashvale's stone kit (floor, walls, windows), Ashvale's guild
  candle ring and alchemist candlesticks, and Kenney's column, table and banner.
- The user chose one set of the Keep's own for all three: `Blender/tools/crown_hall.py` (.blend
  `Blender/Crown_Hall.blend`) → `Art/Props/CrownKeep/CK_*.fbx`, shared materials in `CrownKeep/Materials`.
  - The walls are pale Keep granite with a dark dado and a gilt rail; the windows are tall and round-headed with
    leaded blue glass. The floor is a marble chequer.
  - Fluted columns with gilt bands; the Crown's crimson banner with a gold crown on both faces; a black-oak council
    table with a crimson runner; a crown of candles; tall iron candlesticks.
  - Same pivots and proportions as the pieces they replace.
- `Editor/CouncilHallOwnPass.cs` (menu "Ashvale/Council Hall: its own pieces (open scene)") swapped 106 pieces in
  each scene, in place. Both builders now use CK pieces (`CouncilHallOwnPass.Dir`).
- **Fixed in passing:** the hall's two banners hung behind the back wall, so they never showed (Kenney's did the
  same). They now hang inward (z 8.0, no turn), in the builders and in all three scenes.
- Checked by rendering the hall from inside (Westlands and Pit). The VI, VII and IX sessions were told.
- Renders for the batch approval: `Blender/previews/ck_hall_furniture.png`, `ck_hall_walls.png`.
- **Chapter VII (the Wildwood), checked 2026-11-09: nothing more to change.** Wildwood.unity and WildwoodTitle.unity
  have no walk-in interiors (no BuildingInterior or HouseLevels). The only indoor set, the Council Hall, got the CK_
  pieces above. Noted, though outside this audit:
  - the regions' roads, river and ground are plain cubes and planes with materials (Wildwood: 3+3 roads, a river,
    5 grounds; the title backdrop: 27 road cubes and a ground plane);
  - the shared `Props/Wagon.fbx`.

## Interiors audit, Chapter VIII: Emberfall's own cabin (backlog 1, 2026-11-09)
- The Greyspine's only walk-in interior, **the hero's house in Emberfall** (`GreyspineBuilder.Emberfall.HeroHouse`),
  was Chapter VII's forest-kit log hut with its bed, hearth and chest (FK_Hut, FK_HutBed, FK_Hearth, FK_HutChest).
- It now has the Greyspine's own: `Blender/tools/gk_cabin.py` (loads greyspine_kit.py; .blend
  `Blender/Greyspine_Cabin.blend`) → `Art/GreyspineKit/GK_Cabin`, `GK_CabinBed`, `GK_CabinHearth`, `GK_CabinChest`.
  - The cabin has a fieldstone footing, cold plaster in dark timber framing, a steep snowy slate roof, and a stone
    chimney over the hearth. Its envelope is the old one's: inside 5 x 4 m, the door gap in the same wall.
  - The bed is a box bed with a fur. The hearth is stone with a slate mantel, a crane and a pot. The chest is
    iron-bound with straps and a rolled blanket.
  - Only existing FK_ material names are used, so `GreyspineKitSetup` maps them onto the kit's materials.
- They were swapped in Greyspine.unity with `ReplacePrefabAssetOfPrefabInstance`, which keeps everything added under
  them: the wall blocks, the bed, hearth and chest services, the hearth's light and warmth, and the shelter zone.
  The root keeps its name "His House" (GreyspineCutscenes finds it by name). The builder uses the GK pieces.
- The trees, rocks and marsh pools outside (FK_Pine, FK_Rock, FK_Boulder, FK_MarshPool) are the forest kit's too,
  but they are outside and not part of this audit. The mine's decor is already GK.
- Checked by renders: the cabin outside and in, in the village. Renders for the batch approval:
  `Blender/previews/gk_cabin_out.png`, `gk_cabin_in.png`, `forestkit_cabin.png`.

## 2026-11-09: Chapter VII's council rulers are true silhouettes
- **The user** ("yes, hide the faces"): in the close shot at the table's head the ruler's face showed, against the design's
  "only silhouettes, never faces".
- **`CouncilScene.Silhouette`** (`WildwoodCutscenes.cs`) draws every part of each ruler in one flat unlit near-black
  (URP Unlit, owned by the ruler through `RuntimeAssetOwner`), so no light shapes the eyes or nose. Only the outline
  shows against the candles and the windows. A darker tint alone wasn't enough: the eyes and nose are geometry.
- Checked in the gallery after Chapter V's CK_ set swap: all four are black shapes in the wide shots and in the head's
  close shot. The new banners are not in this scene's frames.
- EditMode **344/344**. The user's saves are byte-identical. The editor is on Title.
- Chapter VI's opening council (`PitOpeningScenes`) and Chapter IX's (`HomecomingScenes`) use the same `V5_council` and
  tint, so their faces still show; their sessions were told.

## 2026-11-09: Chapter IX's council: only silhouettes (the user)
- The user chose the same treatment as Chapter VII's council: the four rulers in `CouncilNineScene`
  (`Cinematics/HomecomingScenes.cs`, "Name him… the fourth villain") are drawn in one flat unlit near-black.
- No copy of the code: `CouncilScene.Silhouette` (`WildwoodCutscenes.cs`) is now `internal static`, and IX calls it.
- Compiles; EditMode **344/344**. Not watched in the gallery yet: Chapter V's session had AshvaleRuins open in the
  editor, so no Play mode was started. The same call already shows only black shapes in Chapter VII's council.

## Interiors audit, Chapter IX: Ashvale's furniture, damaged (backlog 1, 2026-11-09)
- **AshvaleRuins.unity** has the same five walk-in interiors as Chapter I's Town, a copy, with Saltreach's and
  Kenney's furniture. Westlands has no interiors (its Council Hall got the CK_ set, see Chapter VI).
- The design says Ashvale is "damaged, not burned". **The user chose** Ashvale's own furniture, the same AV_Own pieces
  Chapter I now uses (it is the same town), damaged:
  - `AshvaleOwnInteriors` puts them in: 10 shell pieces and 66 in Kenney's places.
  - `Editor/AshvaleRuinsDamage.cs` (menu "Ashvale/Chapter 9/Ruins: Ashvale's furniture, damaged (open
    AshvaleRuins)"), seeded per building:
    - it knocks 7 loose pieces onto their sides (chairs, stall benches, pots, bottles; nothing with a collider);
    - it lays a heap of rubble, a tumble of broken planks and a scorch mark in each room (15 pieces;
      `Blender/tools/av_ruin_debris.py` → `AV_RuinRubble`, `AV_RuinPlanks`, `AV_RuinScorch`). They keep 1.9 m from
      people's spots and service points and clear of the door line and anything standing, and have no colliders.
  - Re-runs: AshvaleOwnInteriors also removes knocked pieces, and the damage pass leaves a room it has already
    knocked about alone.
- The buildings that are ruins from outside (e.g. the General Trader) keep their interior objects as they were (off
  or hidden); the pass doesn't care.
- Checked: no empty references in the walls lists; renders of the Inn and the Blacksmith. Render of the debris for
  the batch approval: `Blender/previews/av_ruin_debris.png`.
- **Chapter X (the Canopy), checked 2026-11-09:** no borrowed interiors; the huts, the mess hall and their furniture
  are the Canopy kit's own (CK_ in Art/Resources/Canopy). The few *visible* primitives were **handed to the Chapter X
  session (the user)**: 8 ring posts, the lantern glass, glow fungus, the Howler resin, the zip posts and lines, the
  lift rope, the storeroom floor and walk, 4 stair landings and the jungle floor plane.
  - Note: the Crown Keep set (Art/Props/CrownKeep) also uses the CK_ prefix. The names don't collide, but the two
    are different sets.
- **Chapter XI (Jungle, Shore, the Capital), checked 2026-11-09:** no building interiors. The Capital's sewer (the
  only indoor space) is built of visible primitive cubes (walls, channels, walkways, vaults, grate bars) and borrows
  Chapter X's CK_GlowFungus ×3. The guards' bodies are capsule stand-ins, and the island, ground and water are planes.
  **All of it was handed to the Chapter XI session (the user).**
- **Chapter XII (the Keep), checked 2026-11-09:** the Keep's inside is still partly stand-ins (plane floors, box walls;
  KP_/KW_ pieces where approved). It borrows Chapter X's CK_Brazier and Kenney's stairs, wall-door, chest and cart.
  **Handed to the Chapter XII session (the user)**, with a note to keep the Keep and the Crown Council Hall's CK_ set
  in step. The History Sets' pieces from other chapters show those very places, so they stay.

### The interiors audit: summary (2026-11-09)
| Chapter | Result |
|---|---|
| 0 Homestead | the house and cellar are its own (HS_*), but it has 4 Kenney chests and primitive cubes (176 in the scene, not yet sorted into visible and colliders); waiting for the user's decision |
| I Ashvale | own furniture (24 AV_Own models), Kenney and Saltreach out |
| II Sunscar | no interiors (skipped, the user) |
| III Saltreach | sea-stone walls, Town Hall furniture and fallen chairs: own models |
| IV Galleon | runtime primitives handed to the Chapter IV session |
| V Vellmark | interiors already own; the Catacombs' decor made own |
| VI Pit | the Crown Council Hall gets the CK_ Keep set (also in VII and IX) |
| VII Wildwood | nothing more |
| VIII Greyspine | Emberfall's cabin, bed, hearth and chest made own |
| IX Ashvale ruins | Ashvale's furniture, damaged |
| X Canopy | own; visible primitives handed to the Chapter X session |
| XI Jungle/Capital | sewer primitives, borrowed fungus and guard stand-ins handed to the Chapter XI session |
| XII Keep | borrowed brazier, stairs, door, chest and cart, and the stand-ins, handed to the Chapter XII session |

## 2026-11-09: Chapter X, the canopy's last primitives made from Blender models (from the interiors audit)
- **New kit pieces** (`Blender/tools/canopy_kit_extra.py`, its own `Blender/CanopyKitExtra.blend`; **approved by the user in one batch**, exported to `Art/Resources/Canopy`):
  - `CK_RingPost` (spar-ring post with rope lashing and a red cloth);
  - `CK_Rope` (10 m of twisted rope, stretched for the zip lines and the lift);
  - `CK_ZipPost` (a zip line's foot post with the line tied off and a stopping sack);
  - `CK_Boardwalk` (1 m of planks, tiled over plank walks);
  - `CK_ResinLump` (amber resin in lifted bark, a soft glow);
  - `CK_JungleFloor` (200 m of forest floor: low hills, mud, litter and moss, giant roots, thickets).
- Previews: `Blender/previews/forestkit_canopy_extra*.png`. `CanopyKitSetup` now also reads the new script's colours (`amber` glows).
- **Swapped in `CanopyBuilder`**; each one falls back to the old shape if its FBX is missing:
  - the 8 ring posts;
  - the lantern's floating "Lantern Glass" sphere is gone (`CK_Lantern` has its own glass; the light sits at it);
  - the resin and 3 glow-fungus pickups are now an empty clickable object (collider radius 0.75) holding `CK_ResinLump` / `CK_GlowFungus`, facing out from the bark;
  - zip lines and the lift rope are `CK_Rope` (`Rope` helper);
  - the zip posts are `CK_ZipPost`;
  - the storeroom floor, the storeroom walk and the 4 stair landings are `CK_Boardwalk` tiles (`Boards` helper; the shapes stay as colliders, hidden);
  - the Jungle Floor plane is now 5 x 5 tiles of `CK_JungleFloor` at 4x (4 km, like the plane).
- Canopy rebuilt ("Ashvale/Chapter 10/Build Canopy (scene)"): **0 visible primitives**. Checked in editor renders: ring, resin, zip post, storeroom and the floor from above.
  - Found: the floor's ground sheet had faces pointing down, so it was invisible in Unity. Fixed in the script.
- Not played by hand (the pickups' click range at the new radius, the zip ride).
- **Also fixed:** the scene build runs "Build data", which rewrote `dlg_c10_bram` / `dlg_c10_kip` back to "The fourth villain"
  (the epithet pass had changed only the assets). `CanopyBuilder.People.cs` now says `{Epithet}` in both lines.
  The rebuild also gave the Canopy item assets their newer default fields (harmless).
- EditMode: full run 343/344, the one failure being that epithet line. After the fix, `HeroEpithetTests` and `CanopyTests` pass
  (12/12). The Title scene is open.

## 2026-11-09: Chapter XII: the Keep has its own models (the interiors audit, backlog 1; the user)
- Handed over by the Chapter V session. The user chose: **new Keep-only walls and floors** (not the Crown Council Hall's CK_ set), **Ashvale's AV_ furniture replaced too**, all modelled in one go with renders approved together at the end.
- **`Blender/tools/ch12_keep_kit.py`** (built on forest_kit.py; `Blender/Ch12_KeepKit.blend`; exported to `Art/Resources/Keep`), in the Crown Council Hall's palette (pale granite in ashlar over a dark dado, marble, black oak, crimson and gold), 33 pieces:
  - shell: `KW_WallBay` (4 m, both faces dressed), `KW_WallPier` (fluted, at corners and door jambs), `KW_DoorArch` (over every 3 m door), `KW_FloorHall`, `KW_FloorDark`, `KW_CaveFloor`, `KW_LawnTile`, `KW_MeadowTile`, `KW_GravelTile` (the avenue), `KW_LaneTile`, `KW_Runner`, `KW_Hedge`, `KW_CityGround`;
  - props: `KW_Brazier`, `KW_Stairs` and `KW_GrandStair` (each climbing to a dark stairwell in a dressed stair tower), `KW_Chest`, `KW_Cart`, `KW_WardCrystal`, `KW_CrystalShards`, `KW_Dais`, `KW_Balcony`, `KW_GardenUrn`;
  - furniture: `KW_ArchiveShelf`/`B`, `KW_ClerkDesk`, `KW_ArmourStand`, `KW_GoldHoard`, `KW_PayCounter`, `KW_RuneTable`, `KW_SanctumDesk`, `KW_JudgeBench`, `KW_CourtPew`.
  - Colours: the `keep_*` keys in the script's table; `CanopyKitSetup` now reads this script too (glow for keep_ember/flame/violet/crystal). The Keep builder runs it.
- **`WildwoodBuilder.Keep.cs`**: `Floor` = a box collider + tiles; `Wall` = one collider + OcclusionGroup per run, bays scaled to fit, piers deduplicated, arches over gaps; `KStrip` (runners, avenue, lane), `Hedge`, `Piece` (a model with an offset collider). Gone from the Keep: Chapter X's CK_Brazier, Kenney's stairs/wall-door/chest/cart, the Ashvale AV_ furniture, the mine's crystal cluster (also the Ward/Growing Crystal enemies' look), the city kit's walls, plinths and benches, and every plane/cube floor, strip and hedge. The Great Hall's runner now stops at the Grand Staircase (foot at z 15.4, the stairs' point moved there).
- Left as they were: the gardens' Golden Wall, trees, fountain, chapel and the Keep's front (the Capital's own kit from Chapter XI, the same island); in the history sets the village's shacks/crates/trees, the crypt's walls and graves and the mine's GK/FK/MK pieces (past places). The palace history set now uses the Keep's walls.
- **The Epilogue builder is unchanged** (its sets still lay textured planes; `KeepMaterials` and a `Floor(…, Material)` overload are kept for it). **The Prologue builder** (its long-ago Throne Hall, village, mine, workshop) was switched to the same Keep pieces so it compiles; its scene was **not rebuilt**.
- Keep.unity rebuilt: 2071 pieces packed. Checked in editor shots: the Great Hall, War, Law, Magic, the Throne, the gardens.
- **Fixed (was there before; the old NavMesh gave the same):** several neighbouring rooms stood 2–4 m apart with no floor between their doors, so the hero could not walk from an arrival to Stroud (War), Graive or the crewmate's desk (Law), Kestrel (Magic) or Morwen (the Throne), nor reach three of the four stair points. The user chose to join them: `DoorPassages` (run after the rooms) lays a passage of dark flags, walled on both sides, from each door to the next room's floor, or a 2.5 m landing where nothing is near (the stairs' feet); 21 passages. NavMesh checked: every arrival reaches its stairs, the bosses' spots, the crewmate's desk and the door behind the throne (the Vault only once its ledger wall opens, as designed).
- EditMode **344/344**. No play test (only the scene and NavMesh were checked in the editor); the Title scene is open.
- **Renders approved by the user (2026-11-09)**: `Blender/previews/ch12_keep_shell.png`, `ch12_keep_props.png`, `ch12_keep_furniture.png`, `ch12_keep_hall.png`, `ch12_keep_throne.png`, `ch12_keep_gardens.png`.

## 2026-11-09: Chapter XI has its own models (the interiors audit, backlog 1; the user)
- The user's scope: all of Chapter XI. The guards' capsules hidden in the editor too; outdoor planes (ground, the lake) stay planes, but the cube and cylinder surfaces become models; the ward and the flood become a model plus an effect.
- **New kit** `Blender/tools/assault_kit.py` → `Blender/AssaultKit.blend`, 61 pieces exported to `Art/Resources/Assault` (`AK_*`). Materials come from `Editor/AssaultKitSetup.cs` (menu "Ashvale/Chapter 11/Set Up Assault Kit Materials", also run by the XI builders). Leaves and grass sway (Wind Lit) and are double-sided; the veil is see-through; the runes and crystals glow.
- **Jungle:** kapok giants (trunk, crown, lianas), strangler figs, rubber trees, cecropias and palms in place of Wildwood/canopy trees. Undergrowth: monstera, banana, elephant ear, heliconia, papyrus, rot log, fallen trunk, bracket fungus, moss rock. The ground's growth is the kit's seven kinds. Ruins are carved pillars, blocks and stones (no more Keep columns). Also: the ridge's basalt outcrop, the camps (spit, seat logs, firewood), the cache, the fever leaf. The trail and the river are mud patches and river reaches; the sandbank, the swamp pools and the island are kit pieces.
- **Shore:** the cold camp, the lean-to, the drift log, the spyglass rock and log, the outfall arch, the old pier, papyrus and rushes, the jungle edge from the kit, the mud edge, the island.
- **Capital:**
  - The sewer is 4 m tunnel pieces along each leg, plus the shaft (rungs against an end wall), two end walls, two grates, two valves (new at the valve spots), the powder keg and the flood water. It is walked and walled by invisible boxes (`Hidden`).
  - Outside: the Water Gate portcullis, the ward veil with the new `Assault/WardPulse` (it breathes), mana crystals, ward stones, the street drain, the winch, the harbour mud, the outfall, the pier and the reeds.
  - **Bug fixed:** the Watch guards (two Spearmen, the Crossbowman, the Bell Guard) were placed from the bare Enemy prefab and were **capsules in play**. `Watcher` now dresses them like `EnemyFactory`: their model and animator, the capsule and Facing hidden, the strike ring sized and hidden until a wind-up.
- Removed: the six materials nothing uses any more (`JG Mud`, `JG River`, `CP Sewer Stone`, `CP Sewer Water`, `CP Iron`, `CP Ward`). Still planes, as agreed: the jungle and shore ground, the Island Ground and Crown Mere.
- Jungle, Shore and Capital rebuilt. Every file is under 10 MB.
- Checked in editor renders: the sewer, the shaft, the ward, the Water Gate, a guard, the trail, the camps, the shore camp, the outfall.
- EditMode **344/344**.
- **Play test (2026-11-09):** test slot 4. The user's slot 1, its `.bak` and `seen_cutscenes.json` were read-only during the test and byte-identical after it; slot 4 never written; slot 1 remembered; Title open.
  - **Found and fixed: the sewer could not be seen.** The game camera is about 15 m above the hero, and it looked onto the tunnel's roof. The old primitive vault had the same flaw, which the earlier driven runs never noticed.
  - Fix: the tunnel's walls, vault and rib, the shaft and the end walls are now single-sided faces turned inward (`face_in` / `arch_in` / `finish_open` in `assault_kit.py`). The camera above looks through the roof and the near wall, a cutaway.
  - Shadow-only lids (`ShadowLid`) over each leg keep the sky's light out.
  - The flood water became one piece per flooded leg, wall to wall, in place of a 70 × 120 m sheet that showed outside the tunnel.
  - Seen in play: the hero at the shaft from the game camera; stage 2's water rising; the ward pulsing (its glow and see-through level change); the jungle's ground growth by the sandbank.
- EditMode **344/344** after the fixes.
- **Approved by the user (2026-11-09, one batch):** `Blender/previews/ch11kit_trees.png`, `ch11kit_under.png`, `ch11kit_growth.png`, `ch11kit_camp.png`, `ch11kit_shore.png`, `ch11kit_ground.png`, `ch11kit_sewer.png`, `ch11kit_capital.png`, plus views `ch11kit_jungle_view.png`, `ch11kit_sewer_view.png`.

## 2026-11-10: Chapter VII rebuilt on hills: bigger regions, tasks, stars that matter (backlog 68–73)
The user played Chapter VII: the regions were too small (about 230 m from start to exit: he could run through), five
stars changed nothing, the map's edges were a void, and there was no food or water in the forest. He chose: regions
about 700 m on real hilly terrain, a chain of mandatory tasks in each, no arrows. The plan, the user's decisions and
the step-by-step progress are in **`ashvale-chapter7-rebuild-plan.md`**. Short version:

- **The ground** (`Wildwood/WildwoodMap`, `WildwoodBuilder.Hills.cs`): regions 1–4 are 1120 m terrains (700 m to walk
  in, forest and rising hills round it, so no void). Rivers and clefts are cut into the ground. Trees, bushes and
  rocks are data drawn instanced (`ForestStand`, about 15–25 thousand a region; real colliders and cover only near
  the hero); the ground's growth is grown at run time (`WildGrowth`). The hamlet (region 5) is unchanged.
- **Old saves:** a save made on the old flat regions starts its region again (`ch7_layout`). No id was renamed.
- **The stars** (`StarTiers`): searchers 0/2/4/6/9/12 and up to 1.6x stronger; archers from 2 stars; runners as fast
  as the hero and more hounds from 3; from 3 stars word of where he is reaches them every 20/10/5 s; they search
  longer and wider; high stars fall slowly, and at 5 not at all while he moves.
- **Hiding places** carry a closed-eye mark seen through the trees (`HidingMark`), also on Nyx's map.
- **Food and water:** a drop mark at any water to drink and fill (`WaterEdge`; the fen's water is foul unless boiled at
  a camp), berries and mushrooms to pick (`ForageSpot`; pale caps poison), raw meat on boars, bears and wolves, six
  supply chests, three huts a region.
- **The tasks** (`WildTasks`, `Scripts/Wildwood/Tasks/`; quests `q_ch7_river`, `_post`, `_ropebridge`, `_barricade`,
  `_eelcatcher`, `_bog`, `_bells`, `_marks`): each appears when he reaches its obstacle.
  1. Cross the Alder (the deer's ford, or a raft: rope from the hut); pass the bridge's bar in a road warden's cap,
     tabard, gloves and boots (taken from a warden knocked out or killed unseen).
  2. Mend the rope bridge (planks and rope from the southern camp); open the barricade (a honeycomb laid near the
     camp brings the bear, and the men flee).
  3. Bring Ysbet the eel-catcher fenwort from the mere's island; cross the bog by her stakes (off them the bog takes
     5 % health a second; the hunt won't follow).
  4. Cut Varek's three bell lines; find Nyx's four carved marks (the door's plates refuse until both are done).
- **Nyx's map** is drawn from the new regions, with new notes as hints.
- **New ids:** flags `ch7_layout`, `ch7_river_crossed`, `ch7_post_passed`, `ch7_bridge_mended`,
  `ch7_barricade_passed`, `ch7_barricade_open`, `ch7_herb_given`, `ch7_path_known`, `ch7_bog_crossed`,
  `ch7_bells_down`, `ch7_bell_<n>`, `ch7_marks_found`, `ch7_mark_<n>`, `ch7_raft_built`, `ch7_raft_north`,
  `ch7_warden_gear`, `ch7_got_<id>`, `ch7_forage_<id>`; items `item_coil_rope`, `item_plank_bundle`,
  `item_honeycomb`, `item_fenwort`, `item_warden_cap/_tabard/_gloves/_boots`, `item_forest_mushrooms`,
  `item_pale_caps`; enemy `ww_runner`; NPC `npc_ch7_eelcatcher`; hunter kinds `Runner`, `Deer` (appended).
- **Checked in play** (test slot 4, each time deleted after): the terrain, the stand and the growth; five stars (12
  searchers, 1.6x, runners, word of him every 5 s); the marks; the raft; the disguise and the bar (0 stars); the
  bridge mended; the bear opening the barricade; the bog and Ysbet's turn; the bells and marks and the door's
  refusal. EditMode **347/347** (three new tests). The user's saves are byte-identical. The editor is on Title.
- **Not finished** (the backlog's Chapter VII note has the list): the Blender models (everything new stands as a
  forest-kit stand-in), the deer, the dell's traps, recorded sounds, the cutscenes on the new ground, the review
  sheets, a full hand run, balance.
- **Gotchas:** the NavMesh pathfinder returns a partial path for ways over about 450 m; `ForestStand`/`WildGrowth`
  cull against `Camera.main`; `GameSession.BeginNewGame` now starts the Prologue (for a test, `CreateRig()` then
  `BeginChapter7()`); a region's task watchers wait 2 s after the region wakes (the hero is placed a frame later).

### 2026-11-10 (evening): Chapter VII's own models for the rebuild

Approved by the user and exported: the forest kit's new "tasks" group (raft, gate posts and bar, rope bridge whole and
broken, palisade and its gate, wild hive, plank stack, rope coil, fenwort, rag stake, bell post and cord, four mark
stones), the Deer, the bounty runner (`V5_ww_runner`), Ysbet the eel-catcher (`V5_ww_eelcatcher`), and the road warden's
cap, tabard, gloves and boots as worn models. All kit stand-ins in `WildwoodBuilder.Tasks.cs` are replaced, deer herds
placed (they bolt from the hero: `WildAnimal.ShyWithin`), the Wildwood scene rebuilt. Details and what is left:
`ashvale-chapter7-rebuild-plan.md`.

Later the same night: play-tested (gear on the hero, deer, the bar, the raft; the rope coil moved out of the hut's wall);
ten new item icons (`ch7_icons.py`), Varek's six snares in the dell (`Snare.cs`, a hazard, not a task: the user), and
truer sounds for the tasks (bells, bees, chain, planks, the bear). EditMode tests pass.

Then the twelve cutscenes checked on the hills: scene actors are now held on the terrain (`WildScene.OnForestGround`),
and a real bug fixed: a bell line rang when the hero was *put* across it (a loaded game north of the dell gave 4.5 stars
and a watch at the door); only a walked step counts now (`BellLine.IsStep`).
The review sheets (`Docs/Ashvale/Sheets`) were rebuilt for the whole game afterwards.

From the user's own play the same night: the Alder could be walked across anywhere (the no-walking volumes were on a
layer the NavMesh bake skips; fixed, the scene rebuilt), and hiding places are now hidden in real time with sleep as a
choice of hours, not a forced hour behind a black screen (`HidingPlace.cs`). The day forest bed lost its owl-like
synth notes, the forest's animal calls keep to day and night (`ForestSounds.cs`), and the river's loop is long and smooth.
Then: all stars cross into the next region, spells can be changed anywhere in the Wildwood, far more to forage, the
hunters drop food, coin and (rarely) skill books, carts and people are heard only close by, and the Chapter VII title
camera drifts toward the mountains.
Later still: a new cutscene, "The Bridge Post" (in the gallery), gives the post's task; a knocked-out man can be
searched and stays alive; archers can hit a man on the bridge (rail walls removed, projectiles follow hilly ground);
and a region's way out is shut while he has any star.

### 2026-11-12: Chapter VII: the bar's warden, a stutter fixed

The Cleft bridge's bar is lifted by its warden with his own hands (he walks to it, lifts, holds, lowers, goes back);
with no warden left the hero lifts it. Walking with the button held on an unreachable spot no longer searches the
whole NavMesh a dozen times a second (`PlayerMovement.ClickReachable`, shared by every chapter).
Later the same day: walking hitches spread over frames (ground growth, stand colliders), pitch-black nights with a full
moon one night in six (`DayNightLighting.OwnBlackness`, shared code with new optional fields), a livelier pinewood,
hints and marks for food and water, four new notes on Nyx's map, and an idle for scene animals (`BeastIdle`).
The fen and the old wood got the same look for empty stretches (more patrols and animals by their paths; the bog's
belt and Varek's dell stay quiet on purpose).
2026-11-13: a loaded save could not walk at night (one path-finding queue, a wolf round across a ravine: the forest
now does 5000 path steps a frame, `WildwoodManager.PathIterations`, and the rounds were checked leg by leg); Chapter
VII's title rides 5 m over the road with nature's sounds only; Nyx shows Shadowstep on a searcher in "Across the
River" (and teaches it to a hero who never learned it) and leaves alone in shadow steps; scenes at night are moonlit.
Later that day: the two cutters' camps drawn on Nyx's map; about 60 people in each region (`WildwoodBuilder.Crowd`);
he tires in Chapter VII's wood (it counted as a town); the warden's gear holds at any distance while no star is up and
he is told when it works; the top messages wrap and long ones stay longer (`Toasts`, shared by every chapter); the full
moon rises and sets instead of switching.
That evening: the region exits reach the region's edge; the fen fire burns in fingers with lanes between
(`FireGrid.Fingers`) and its smoke keeps within 20 m; by night a torch's light gives him away at once and the man
whistles the others in; Chapter VII's hounds stand off and bay instead of biting; four springs (pines, old wood) on
the ground and on Nyx's map; hunters carry water and torches more often. New sound: `SfxKind.Whistle`.
Later still: the fen fire burns right across the fen in fifteen fans with lanes between (`Fuel.Peat`, the fire's band
600 m wide); the bog bites once every 1.5 s and says what it is; a tracked Chapter VII quest has an arrow (`WildWay`,
on `QuestCompass`: the old "no arrows" rule now holds only for untracked tasks).
2026-11-14: 150 people a region by day and 80 by night (`WildwoodBuilder.PeopleByDay`); Chapter VII's hunters never
turn back and run themselves out of breath (`EnemyAI.NoLeash`, `SpeedShare`: new shared fields, off by default); a
hiding place works in a chase unless he is seen going in; a downed man's mates notice; scenes at the game's hour are
no longer moonlit (their people carry torches); the fen has springs and its pools can't be drunk from. Whole game: a
torch or lantern can sit on a quick key (1 / 2) and is taken out and put away with it (`HeroInventory.QuickLight`).
The same day: the stars draw the region's own people in (a search zone that closes with every star, shown on Nyx's
map as a second ring; `StarTiers.ZoneRadius`, `HunterPatrol.draw`).
A play-through of the day's work found that no crown ever faded between the camera and the hero (the wind shader can't
blend): `ForestStand`'s see-through copies now use the plain lit shader. Play tests are run with the editor muted
(`EditorUtility.audioMasterMute`), by the user's rule of 2026-11-14.
The walking lag with 150 people a region was measured with the profiler and mended (`HunterSenses.Bodies`, `Animal`,
`ThinkEvery`; `ForageMark`; `WildAnimal`); Chapter VII's tasks are followed by the arrow from the start.

## 2026-11-14 (afternoon): water and hiding marks always seen, night sight without a light, the eel-catcher's house

- Water marks (springs and the nearest drinkable water) and hiding marks are shown from any distance in the region
  (`WaterMark`, `WaterEdge.SeenFrom`, `HidingMark.ShowWithin`).
- By night a hero with no light is seen at 18 % of the daylight range in Chapter VII (`Stealth.UnlitNightShare`).
- **The eel-catcher's house (the fen) can be entered**: 10 x 8 m inside, new models `FK_EelHouse`, `FK_HutDoor`,
  `FK_WaterButt` (approved). `EelDoor`: opens only with 0 stars (else "Locked: barred from inside..."), never while a
  hunter is within 12 m, shuts behind him; a NavMeshLink over the threshold exists only while it is open, so no NPC
  can get in. Inside he is safe and the game saves (spot 39); water butt (Fountain service), larder once (`hut_eel`),
  a spare bed. `OcclusionGroup.Only(renderers)` is new and shared: a group may name the renderers that fade (the
  house's shell), so furniture under the same parent stays solid. `WildGrowth` grows nothing within 7.5 m of the house.
- Play-tested (door, save, way in and out, refusal with stars); the larder, the butt and the bed were not tried by hand.
- Review sheets still to rebuild at the chapter's end with the three new models.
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

## 2026-11-15: the loading card comes up the moment Load is pressed (whole game)

- The user: "when I start the game and press Load it fades a little and looks as if it has frozen: the loading screen
  should come sooner if it is loading the world". The title faded to black, then built the game rig, read the save
  and only at the scene change did the rig's loading card appear: a bare black screen that hitched.
- `LoadingScreen.Cover()` (new): the title puts the card up at once on Load or New Game (`TitleMenu.StartGame`), waits
  until it is opaque, and only then creates the rig and loads. The card learns the place's name when the scene change
  starts, goes once the scene has settled, and removes itself (after a minute at the latest); the rig's own card stays
  down while it is up. The card now also names Vellmark, the Pit, the Wildwood and the Greyspine (they read "ASHVALE").
- Played with a copy of the user's save: card up straight away, "THE WILDWOOD", gone once in the world, input back.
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

## 2026-11-16: hounds, the bog's dotted trail, people per region, the old wood's arrows and list, Varek without a fight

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

## 2026-11-16: Chapter VIII: cooking at his own fire, mountain springs, an arrow to the traveller's pack (the user)
- **His own campfire cooks** (the user: "at a campfire you lit yourself you must be able to cook"). Right-clicking a
  `MadeCampfire` now opens a window (`MadeCampfire.Service` = `c8_made_fire`, a case in `UI/ServiceWindow`): "Sit by the
  fire (save)" (what the click used to do) and "Cook raw food (n)" (`HeroRest.CookAll`, as at the hearth). The window
  closes when the fire burns down.
- **Springs** (the user: "the mountains must have springs to fill up with water"; clean and poisoned ones, "you look
  which one you drink from"). Until now the only water in the chapter was Emberfall's well.
  - Models: `Blender/tools/gk_spring.py` (loads greyspine_kit.py; headless `-- build render export`; preview
    `Blender/previews/gk_spring.png`) → `Art/GreyspineKit/GK_Spring`, `GK_SpringPoisoned`. Clean: blue water, moss,
    icicles, green at the edge. Poisoned: violet water, crystal dust, glowing shards, dead grass. Two new colours in
    `GK_SPEC` (`spring_water`, `spring_water_bad`); "Set Up Greyspine Kit Materials" was run again (87 materials).
    No approval stop (Chapter VIII's standing rule); the user sees the preview after.
  - `Mountain/MountainSpring` (service `c8_spring`, window "Mountain Spring"): clean → drink, fill the waterskins.
    Poisoned → drinking gives 15 % water and poison 10/s for 8 s (`ch8_drank_bad_spring` on the first time); he
    refuses to fill a skin there. Nothing says which is which but the look and the window's description.
  - `Editor/GreyspineBuilder.Springs.cs`: three per region at the way's edge (further off the slopes are too steep),
    the basin toward the way, a solid outcrop (carving obstacle), a quiet `WaterSound`. Foothills 1 clean + 2
    poisoned, High Pass 2 + 1, Snowfields 2 + 1 (below and above Emberfall's shelf), High Crossing 3 clean (above the
    mine). Part of the scene build, and menu "Ashvale/Chapter 8/Add the springs (scene)" adds them to the scene as it
    stands (run; Greyspine.unity saved; safe to run again).
- **An arrow to the frozen traveller's pack** (the user: "add an arrow to the pack too"): `GreyspineManager` adds a
  `QuestCompass` and leads it ("A traveller's pack") in the foothills until the pack is taken, while he carries no flint.
- **Sticks:** the user asked for stick piles in the High Crossing; it already has 12 (regions 26 / 20 / 12 / 12; my
  question to the user wrongly said none). Nothing changed.
- **Checked in play** (slot 4, deleted after; saves read-only during the test and byte-identical; slot 1 remembered):
  the arrow is up at the chapter's start and gone once the pack is taken; the fire's window opens, 3 raw meat cooked,
  sitting saves; the poisoned spring's window opens and drinking gives the warning. Not checked by hand: a clean
  spring's Drink/Fill buttons (they call the fountain's own `DrinkHere`/`FillHere`), the trickle's sound by ear.
- EditMode **348/348**. The Title scene is open, the editor unmuted.

## 2026-11-16 (later): Chapter VIII: nothing could be clicked; the flint is kept (the user)
- **Bug: the traveller's pack couldn't be taken** (the user), and with it **every click target in Chapter VIII**. The
  builders gave them trigger colliders, and `Player.CursorPick` ignores triggers: the pack, the stick piles, the
  springs, the mine's door, the ore veins, the climbs, the far edge, the tracks, the ice hole, the caves' finds and
  waterfall, the hero's own campfire, and Emberfall's services (hearth, bed, chest, well) never answered a click.
  Earlier checks called `Interact` from code, so it was never seen.
  - The builders now make them solid (13 colliders in `GreyspineBuilder.*`; the hero is a NavMesh agent with no
    rigidbody, so a solid collider on the Interactable layer doesn't stop him; Chapter VII's hidden camps do the same).
    Walk-in triggers (`RegionPass`, `ShelterZone`) stay triggers.
  - `Editor/GreyspineBuilder.Clicks.cs`, menu "Ashvale/Chapter 8/Make click targets solid (scenes, prefabs)" (run; safe
    to run again): Greyspine.unity 106, GreyspineCaves.unity 17, the prefabs MadeCampfire and Vein_Iron/Silver/
    Crystal/Glowstone 1 each. GreyspineMine.unity had none (only the mountain's own types are touched there: the scene
    began as a copy of Chapter I's dungeon).
  - **Gotcha for new content:** a click target needs a non-trigger collider on the Interactable layer.
- **A lead's arrow no longer takes clicks** (`UI/QuestCompass`): a leading arrow (the pack's, Chapter VII's tasks, the
  city chase) isn't a button, so its image and label no longer block a click on what stands under them. Tracked
  quests' arrows stay clickable.
- **The flint and steel can't be dropped** (the user: "the flint, like a quest item, can't be dropped"):
  `ItemDefinition.IsBoundQuestItem` is true for a `firestarter` through Chapter VIII (`item_flint` → 8 in the chapter
  table), so it can't be dropped, stored or sold (`ShopDefinition.Buys`). It stays a consumable: used from the bag as before.
- **Checked in play** (slot 4, deleted; saves read-only during the test, byte-identical after; slot 1 remembered): the
  cursor's ray finds the pack, a stick pile, a spring and his own fire; nothing of the UI lies over the pack with its
  arrow up; `PlayerInteraction` walked him to the pack and took it, the arrow went; dropping the flint is refused;
  using it still lights a fire. Not clicked one by one: the mine's door, the veins, the climbs, Emberfall's services
  (same fix, counted by the menu's log).
- EditMode **348/348**. The Title scene is open, the editor unmuted.

## 2026-11-16 (evening): Chapter VIII: the arrow leads on, a map of the Greyspine on Tab, Nyx's map left behind (the user)
- **The arrow leads on after the pack** (the user: "after the pack the arrow didn't come back"). `GreyspineManager`
  (`NextStep`, twice a second) leads `QuestCompass` for the crossing quest: foothills and high pass → "The way up" (the
  pass north); the Snowfields → "Emberfall" (Wren, before the village is reached) → "Wren Morne" → "The old mine" →
  "Wren Morne" (mine cleared or the medallion carried) → "The high crossing" (Vaelor's map given); the high crossing →
  "The far edge". The quest is followed from the first moment (flag `ch8_way_told`, said once); clicking it in the
  log (J) stops and starts the arrow (`QuestWaypoint.IsTracked`). The pack's arrow still comes first.
- **Tab opens a map of the Greyspine** (the user: "I got the map but Tab doesn't work": Maren's `item_greyspine_map`
  had no window; Tab said "The map only makes sense underground"). New `UI/GreyspineMap` (Tab, or left-click the
  item): a tall inked sheet like Nyx's, the four regions as four bands, the way dashed through them, peaks, a red
  arrow where each region is left; marked from the scene each time it opens: Emberfall, the old mine, the springs,
  the frozen ponds, the rope climbs and ice walls, the far edge. A red ring shows where he is (exactly); it turns
  with the camera, and a right-click walks him there (`MapWalk`). Without the map: "You have no map of the Greyspine."
  In the caves under the mine Tab now says nobody ever mapped them.
  - `Mountain/GreyspineWay`: the way's line per region, one table for the map and the builder (`Shapes()` reads it; the
    numbers are the ones it had).
- **Nyx's map is left behind** (the user: "Nyx's map, if no longer used, must go from the inventory"): removed from
  the pack on every arrival in the Greyspine (`GreyspineManager.LeaveNyxMapBehind`), so older Chapter VIII saves lose it
  too. The item id stays. Not changed: the Westlands roads of Chapter IX run on the Wildwood's manager, where Tab still
  asks for Nyx's map and now says he has none.
- **Checked in play** (slot 4, deleted; saves read-only during the test, byte-identical after; slot 1 remembered): a
  hero given both maps arrives without Nyx's; after the pack the arrow reads "The way up" at the north pass; on the
  Snowfields "Emberfall", then with the flags set "The old mine", "Wren Morne", "The high crossing"; the map opens with
  its marks and the ring (seen). Not checked: the map on the regions above the foothills, a right-click walk on it.
- EditMode **348/348**. The Title scene is open, the editor unmuted.

## 2026-11-16 (night): Chapter VIII: the user's play notes (cold, fatigue, poison, wolves, Wren, tales) and woodcutting
All from the user's own play of the chapter the same day.
- **Snow doesn't wet him** (the user: only water does: thin ice, wading). `MountainWeather.WetStep`: falling snow neither
  wets nor dries; the snow-wetting constants are gone (test renamed `Water_Soaks_AFireDries_SnowDoesNotWet`).
- **Colder** (the user: "I walked to the town without lighting a fire once"; chose "one fire before the town"; "the
  third region without warm clothes is very cold"). `MountainWeather`: lapse 0.65 → **1 °C per 100 m**, `Freezing` -22 →
  **-10 °C**. Before, nothing below the high crossing's nights could harm him (the body heads for an equilibrium, and it
  never reached the danger line). Now by the numbers: foothills fine by day, bitter at night; the high pass 0.25–0.55
  at midday, 0.5–0.75 morning and evening; the Snowfields 0.55–0.7 at midday and into the danger line (0.9) morning
  and evening without warm clothes (seen in play: -5.1 °C, ambient -0.73 at about 09:30); the high crossing 0.9–1.0 by
  day without the furs (lethal), about 0.35 in the full fur kit. **Not played end to end at level 90**: the user's run
  will say whether it's "one fire".
- **He tires all through the chapter** (the user: "fatigue doesn't fall; it must, the whole chapter"): the mountains
  counted as a town (tiredness only mended). `GreyspineManager.Tiring()` (and the caves): `NoRestHere`, the Wildwood's
  `TiringScale` (rested to collapsing in about a game day); only sleep takes it off: his bed in Emberfall, and
  **"Sleep by the fire (2 h)"** in his own campfire's window (the user's choice; `MadeCampfire.SleepHours`).
- **The violet springs** (the user: "I filled up with poisoned water, which shouldn't have been possible; make it so
  that filling poisons my whole waterskin; poison 80 a second for 5 s, 400 in all"): `MountainSpring.PoisonPerSecond`
  80 × 5 s. Filling there is allowed now and spoils every waterskin (`HeroInventory.PoisonDrinks`,
  `ItemInstance.PoisonedTag` in the item's saved `Tag`; shown as "… (violet water)"); drinking from such a skin
  poisons the same; filling at clean water rinses it. (How he filled one before was not found: the window refused it.)
- **Fewer wolves at night**: `MountainSpawner.nightBudget` 10 → 7, wolf packs 2–3 (the crossing 2–4), wolves a little
  rarer in every region. **The grey bear drops raw meat** (2–4) with its pelt.
- **Wren stays after the arrival scene** (the user: "a person came up in the cutscene; after it they vanish"): the
  scene's Wren was a double. Now the real Wren stands where the scene left her and walks back to her place
  (`EmberfallPeople.WalkBackFrom`, called from `EmberfallArrivalScene.Finish`, on a skip too).
- **Emberfall's people have twenty tales each** (the user: "an NPC must have a big base of things to tell, and seldom
  repeat"): `Mountain/EmberfallTales` (9 people × 20, Claude's lines, to be read by the user), told through "Heard any
  news?" (`FolkTalk.News`); one not yet told each time, kept in the save (`ch8_tales_<npc id>`, a bit per tale), a new
  round only when all are told and never with the one just heard. `EmberfallTalesTests` (2).
- **Woodcutting** (the user: an axe someone makes; fell trees for logs; carry them to the village and split them there;
  a log weighs 15 kg and gives 6 pieces; 2 pieces light a fire; the village has one block; the tree falls, he swings,
  with sounds; wood is traded, firewood dear):
  - Items (ids permanent): `item_c8_felling_axe` (Odran: 2 iron ore + 25 g; two-handed, in the hands like the picks;
    held model), `item_c8_log` (15 kg, stacks to 4), `item_c8_firewood` (0.9 kg, value 9). Gerd sells sticks and
    firewood (6–12 of each) and buys both. A campfire takes 3 sticks, or 2 firewood when there aren't 3 sticks.
  - `Mountain/FellableTree` on every grown tree (GK_SnowPine, GK_SnowDeadTree, GK_WitheredTree, FK_Pine: **991** in the
    scene; a solid trunk to click): 5 strokes (the attack swing, `SfxKind.WoodChop`, chips), the trunk creaks, a copy
    of the tree's model falls away from him (the scene's tree is static), the crash, then a stump and 1–2 logs
    (`LogPickup`; Resources/Mountain/TreeStump, LogPickup). Felled trees stand again when the region is loaded anew
    (not saved).
  - `Mountain/ChoppingBlock` in Emberfall (east of the square): a log in the pack → 3 strokes → 6 firewood.
  - Models: `Blender/tools/gk_wood.py` → GK_Stump, GK_Log, GK_ChopBlock, and the held `item_c8_felling_axe`
    (previews `gk_wood.png`, `gk_felling_axe.png`; no approval stop, Chapter VIII's rule).
  - `CharacterAnimator.Swing()` (new, public): one attack swing outside a fight; the ore veins use it too (he stood
    still while the pick rang). **There is no chopping clip of its own**: it is the two-handed attack swing.
  - Menu "Ashvale/Chapter 8/Add woodcutting (items, prefabs, scene)" (run): items, the trader's stock, the prefabs,
    the trees, the block, and the spawners' packs and the bear's loot brought up to date.
- **Snow underfoot** (the user: "a more realistic sound of walking through snow"): `StepSnow` now plays recordings: the
  five Kenney snow footsteps already in the project (filed under StepSand) copied to `Resources/Audio/Sfx/StepSnow`.
- **Checked in play** (slot 4, deleted; saves read-only during the test, byte-identical after; slot 1 remembered):
  tiring is on (scale 0.47) and energy falls; with the axe a pine comes down and leaves a stump and two logs (seen);
  both logs taken; a skin filled at a violet spring reads "(violet water)", clean water rinses it, drinking from it
  works; the arrival scene skipped, Wren stands 5 m from him and walks home; the block is found by the cursor and
  gives 6 firewood for a log; with no sticks the flint lights a fire for 2 firewood; twenty tales from Bram with no
  repeat. **Not checked:** sleeping by the fire, the swing's look and all sounds by ear, the bear's loot, buying wood
  from Gerd, the cold over a whole climb.
- EditMode **350/350**. The Title scene is open, the editor unmuted.

## 2026-11-16 (late night): Chapter VIII: the chop move, heavier logs, stamina for the axe, a full click check
- **A chopping move** (the user said yes to a Mixamo clip): not done with Mixamo. The earlier Mixamo source files are no
  longer in the user's Downloads (the retarget script rebuilds `V_kaykit_extra.fbx` from all of them, so one new clip
  can't be added without them), and Mixamo needs the user's Adobe sign-in. The rig already has a tool move: the
  controller's **`Chop`** state (KayKit's overhead chop, 1.04 s, "a tool at work: a pickaxe, an axe, a hammer").
  `CharacterAnimator.Swing()` now fires `Chop` (an attack swing only on a body without it); a stroke is
  `ChopSeconds` 1.0 s with the blow at `ChopLands` 0.45 s (felling, splitting, digging ore). Seen in play: the hero's
  animator is in `Chop` during the strokes.
- **Logs** (the user): a felled tree gives **2–3** (grown pines 3, dead and withered trees 2), and a log weighs **30 kg**
  (first 15). The felling axe is two-handed (it was: `twoHanded`, checked).
- **Every stroke of the axe costs stamina** (the user): `FellableTree.StrokeStamina` 10 a stroke (a tree 50, a log 30);
  out of breath he leans on the axe until it comes back, and can't start winded.
- The hearth in his house said "The inn's big fireplace. Tobin lets guests cook here." (Chapter I's text): it has its
  own line in the Greyspine now.
- **Checked in play by the real route** (the cursor's pick → `PlayerInteraction` walks him there → the thing is used;
  slot 4, deleted; saves read-only, byte-identical after): a stick pile gives 3 sticks; a clean spring's window opens
  and its Drink and Fill buttons fill him and the skin; a pine 26 m off is walked to and felled (`Chop` playing);
  the fire's window: "Sleep by the fire (2 h)" took fatigue 0.60 → 0.36 and the clock 9.8 → 12.1; a spot of the map
  maps back to the same ground and `MapWalk` walks there; **on the Snowfields the cursor finds all 23 things to click**
  (bed, hearth, chest, well, chopping block, the 9 people, the mine's door, 2 climbs, the ice hole, 2 tracks, 3
  springs); the block gives 6 firewood for a log. Assets read back: the bear's loot (pelt + 2–4 raw meat), Gerd's
  stock (sticks 1 g, firewood 9 g) and that he buys sticks, the smith's felling-axe recipe, 5 snow-step recordings.
- **Not checked:** the stamina cost in play (added after the run), the mine and the caves in play, all sounds by ear.
- **Asked by the user, not started:** skill books of several kinds to be found in the dungeon, new ones, never the
  same twice (two questions were put; the answer came as a message this session had not read yet).

## 2026-11-16 (after midnight): Chapter VIII: the mine's skill books, and where skills may be changed
- **Six new skills found only in the old mine** (the user: "in the dungeon you should sometimes get skill books of
  several kinds, new ones"; six, two per class; from chests and the golem; "10 % in a chest, more with Luck: 10 Luck
  +2 %; they may repeat, a spare can be sold in the town"). `Mountain/MineBooks` (ids permanent, `skill_c8m_*`):
  | Skill | For | Kind | Numbers |
  |---|---|---|---|
  | Rockbreaker | fighter | Nova, physical | 300, r 4.2, stun 1.2 s, knockback; 35 mana, 10 s |
  | Tunnel Rush | fighter | Blink | 10 m; 22 mana, 7 s |
  | Crystal Lance | mage | Lance, spirit | 260 through a line, slow ×0.5 for 3 s; 30 mana, 6 s |
  | Cave-in | mage | Meteor, physical | 420, r 4.5, stun 1.5 s after 1.2 s; 48 mana, 16 s |
  | Chokedust | rogue | Nova, no damage | r 5, stun 2.6 s; 28 mana, 14 s |
  | Bloodletter | rogue | Drain, physical | 320 at 3 m, heals 35 % of it; 20 mana, 5 s |
  Each is one of the game's existing skill kinds with its own numbers (no new runtime skill code), set for a hero of
  about level 90 by the Chapter XI class skills' scale; **not measured in a fight**. Books "Miner's Book: …", 220 g,
  stack 3. Icons are copies of older skills' (stand-ins).
  - **Chests:** `DungeonManager.Props` asks `MineBooks.MaybeAdd` for every mine chest that isn't a trap: `Chance(luck)`
    = 10 % + 2 % for every full ten points of Luck (the hero's Luck when the level is built; the roll is the chest's
    own seed, so a chest holds the same thing until looted). Any of the six, repeats allowed.
  - **The golem** always gives one, straight into the pack with the medallion (`MineIncident` → `GiveGolemBook`).
- **A healing book sold in the village** (the user: "one skill book that isn't in the dungeon is sold in the village,
  only very dear; a healing one"): **Hearthglow** (`skill_c8m_hearthglow`, HolyLight kind: heals 520, harms undead and
  ghosts round him for 140; 55 mana, 18 s), in Gerd's stock at **1,800 g**.
- **Where skills may be changed** (the user): anywhere in the foothills, the high pass and the high crossing; on the
  Snowfields only inside Emberfall (`GreyspineManager.SkillsChangeHere`, `SkillAssignPanel.InTown`). Until now they
  couldn't be changed anywhere in the Greyspine. Not in the mine or the caves (dungeons, as before).
- Tests: `MineBooksTests` (2). Assets read back: the seven books, their prices, kinds and icons, Gerd's stock.
  **Not checked in play:** a chest holding a book, the golem's book, the skills cast, the skill-change rule.
- EditMode **352/352** (with the stamina change and the books). The Title scene is open, the editor unmuted.

## 2026-11-17: Chapter VIII: colder again (the user: "yes, colder")
- At 1 °C per 100 m an average midday still let him reach Emberfall with no fire (the body's cold stops at a limit set
  by the air and his clothes, and by day that limit stayed under the danger line below the high crossing).
- `MountainWeather`: **1.4 °C per 100 m**, `SeaLevelCelsius` 15.5 (so the foothills stay as they were); `Freezing` stays
  -10 °C. The limit the cold climbs to, on an average day (day offset -1), dry, read back from the code:
  | Place | 14:00 | 08:00 / 20:00 | 02:00 |
  |---|---|---|---|
  | Foothills, middle | +6 °C · 10 % | +2 °C · 32 % | -7 °C · 82 % |
  | High Pass, middle | -3 °C · 60 % | -7 °C · 82 % | -16 °C · 100 % |
  | High Pass, top | -6 °C · 77 % | -10 °C · 100 % | 100 % |
  | Snowfields, low | -8 °C · 88 % | 100 % | 100 % |
  | Emberfall's height | -9 °C · 97 % | 100 % | 100 % |
  | High Crossing | -20 °C · 100 % | 100 % | 100 % |
  Danger (slow, HP lost) from 90 %, death at 100 %. In Gerd's wool (cap + cloak) the limit is ×0.83 (never over 83 %);
  in the four furs ×0.36 (never over 36 %). From nothing to 90 % takes about 3 min 20 s where the limit is 100 %, to
  death about 4 min; soaked, up to three times faster.
- `MountainWeatherTests` pass (7). Not played: the climb itself.

## 2026-11-17: Chapter VIII: the cold has no cap (the user)
- **The user's rule:** "the cold must have no cap. The colder it is, the faster the cold rises. Warm clothes only slow
  its rising." Until now the body headed for a limit set by the air and his clothes and stopped there (the desert's
  model): in the furs it never passed 36 %, however cold it was, so with the furs the cold was simply switched off.
- **Now, out of doors in the mountains** (`MountainWeather.ColdStep`, used by `HeroDesertNeeds` when a
  `MountainClimate` is there, he isn't sheltered and no place overrides the air): the cold only rises, at
  `Severity(°C)` × (1 − protection) × wet rate ÷ `SecondsToFreeze` (300 s): severity is 0 at +8 °C, 1 at −10 °C and
  goes on up with no ceiling; protection is capped at 0.9 (clothes slow, never stop); wet is up to ×3 and adds 0.35 of
  severity even in mild air. It comes down only by a fire (40 s from frozen to warm), under a roof (as before), or
  slowly in air of +8 °C or more. Danger (slow, HP lost) still from 90 %, death at 100 %. The desert, the mine (its own
  fixed air) and every other place are unchanged.
- **Minutes from warm to frozen**, dry, an average day (read back from the code):
  | Place | Hour, air | No warm clothes | Wool (cap + cloak) | The four furs | Furs with the yeti cloak |
  |---|---|---|---|---|---|
  | Foothills | 14:00, +6 °C | 50 | 60 | 137 | 275 |
  | Foothills | 08:00, +2 °C | 15.5 | 18.6 | 43 | 86 |
  | Foothills | 02:00, −7 °C | 6.1 | 7.3 | 17 | 34 |
  | High Pass | 14:00, −3 °C | 8.3 | 10 | 23 | 46 |
  | High Pass | 02:00, −16 °C | 3.8 | 4.6 | 10.5 | 21 |
  | Emberfall's height | 14:00, −9 °C | 5.2 | 6.2 | 14 | 29 |
  | Emberfall's height | 02:00, −22 °C | 3.0 | 3.6 | 8.2 | 16.5 |
  | High Crossing | 14:00, −20 °C | 3.3 | 3.9 | 9.1 | 18 |
  | High Crossing | 02:00, −33 °C | 2.2 | 2.7 | 6.2 | 12 |
  Soaked, with no warm clothes, at Emberfall's height by day: 76 s.
- So even in the full furs the high crossing needs a fire about every 9 minutes by day (18 in the yeti cloak): the
  crossing's stick piles (12), carried sticks or firewood matter now. **Not played.**
- Test: `MountainWeatherTests.TheCold_HasNoCeiling_ColderIsFaster_AndClothesOnlySlowIt`.
- EditMode **353/353**. The Title scene is open, the editor unmuted.
- **Wet (the user, 2026-11-17: "soaked: ×4"):** `MountainWeather.ColdRate` is 1 dry .. **4** soaked (was 3), rising evenly
  with the wetness. At Emberfall's height by day with no warm clothes: dry 310 s, half wet 105 s, soaked 57 s.
  `MountainWeatherTests` 8/8 (the full suite not rerun for this one number).

## 2026-11-17: Chapter VIII: Emberfall rebuilt (bigger northern houses, a guest house, tents, people's days), the crossing's list
All the user's, from his play of the chapter.
- **Bigger houses** (the user: "the village's houses should be bigger"; new models): `Blender/tools/gk_emberfall2.py` →
  `GK_Longhouse` (11 × 6.5 m) and `GK_Hall` (8.5 × 6 m): fieldstone footing, log walls, a very steep roof under snow,
  crossed gable beams with carved heads, a porch. Nine stand now in two rings (inner r 30, outer r 38; a house whose
  place is on the way through is skipped, as before), with the tower and the smithy. Previews
  `gk_emberfall_houses.png`, `gk_guesthouse_parts.png` (no approval stop: Chapter VIII's rule).
- **The guest house** (the user: "a house where I could sleep for a price, like a guest house, with a hearth"; "then
  that house is the paid one, and I must be able to walk into it"; "inside, its own design, a northern one"): the hero's
  free cabin is gone. In its place (the root still named "His House": the secret-room scene finds it; Wren's lines say
  it was her family's house) a log hall, 9 × 6 m inside, in parts (`GK_Guest_Base`, four walls, roof, bed, table,
  chest) under a `BuildingInterior`, so the roof and the walls toward the camera lift away inside. A long central
  hearth (warms, cooks), three box beds, a long table, shields and antlers, a chest (the storage). **A night costs
  25 g** (`GreyspineStory.GuestHouseFee`; no gold: the window says so and the sleep buttons are off).
  - **Bug found:** the bed's window (`c8_house_bed`) had its case in `ServiceWindow` but was never let through the
    window's filter, so the old cabin's bed never opened either. Fixed.
- **Tents for stalls** (the user: "not stalls but tents or awnings they stand in, because it's cold"): `GK_TraderTent`
  (hide on an A-frame, a counter across the mouth) at the three stalls' places, each with a small brazier inside
  (light, warmth). Hilde, Gerd and Sefa stand behind their counters.
- **The people's days** (the user: "NPCs have their own ways, who does what at which hour; they go into their houses
  and often sleep there at night, so they aren't about"): the nine now have `NpcDefinition.schedule`s on `NpcSpot`s
  (`EmberfallPeople.WorkSpot/FireA/FireB/HomeSpot`): work from 6–9 in the morning, the square's braziers from 16–19,
  home at 20–22 (indoors: gone from the street, as in the other towns; Ilvane keeps to his tower from 17). They are
  spawned through their schedules (they were stand-ins that never walked).
  - **They feel the cold** (the user: "the NPCs must have the same logic, that they're cold and want to warm up, but I
    needn't see it"): `EmberfallPeople.Cold` (an `NpcBrain.AdjustSchedule` hook; rule `ColdPlace`): those who work in
    the open (Bram, Tomas, Agna) go indoors in a blizzard and stand at a brazier first on a morning under −12 °C. The
    tents, smithy and tower have fires; the two mages carry their own warmth.
- "Ashvale/Chapter 8/Rebuild Emberfall (scene)" (`GreyspineBuilder.RebuildEmberfall`, run): the village's root is made
  anew and the Snowfields' walking mesh baked again (`NavMesh-Greyspine-3.asset`).
- **Falling asleep in the open kills** (the user): a collapse from tiredness out of doors in the mountains, away from
  a burning fire, is death by cold. **By a fire** he sleeps two hours and wakes (the user, the same day).
- **Warm clothes cost twice the pelts**: hat 2 wolf, mittens 2 cat, boots 4 fleece, cloak 2 bear + 4 wolf, yeti cloak
  4 yeti + 2 bear. **Checked:** Gerd sells nothing the craftspeople make; the flint can't be sold (his `Buys` refuses
  it); his stock is renewed every 3 days as before (`refreshDays`).
- **Wood:** a felled tree also gives **10 sticks** (into the pack); **firewood weighs 2.5 kg** (six from a log: 15 kg).
- **The climbing gear's makings** (the user: the gear the chapter needs can be made, "but only from what the golem boss
  drops, and an item for doing the last main quest"; chosen: the ice axe and the crampons; a new item from Wren):
  `item_c8_heart_shard` (two, with the medallion when the golem dies) and `item_c8_morne_irons` (Vaelor's old
  climbing irons: two, with his map in the secret room). The ice axe and the crampons each need 3 iron, one shard, one
  irons. Both are quest items until Chapter VIII ends. A save made after the golem or the map still gets them
  (`GreyspineManager.CatchUpMakings`, flags `ch8_heart_shards_given`, `ch8_morne_irons_given`).
- **Bram is Emberfall's headman**, and the list is a main quest with lines to tick (the user: "the village's headman
  says, when you ask him about the way home, that the gear is a must; then a main quest appears, to gather the gear,
  warm clothes and so many pieces of firewood"; "a main quest like Chapter II's, a to-do list"): asking Bram "I'm
  trying to get home" gives his warning and **"What the Crossing Takes"** (`q_ch8_manifest`, the same id, now main):
  ten lines (fur hat, mittens, boots, cloak or the yeti's, rope, goggles, pitons, ice axe, crampons, 12 firewood),
  each a flag (`ch8_got_<item id>`) `GreyspineManager` sets when he carries or wears the thing. Nothing is taken when
  it's done.
- **Checked in play** (slot 4, deleted; saves read-only during the test, byte-identical after; slot 1 remembered): by
  day in a blizzard the traders stand in their tents, the smith at his forge, Wren by the guest house, and Bram and
  the two refugees are indoors; inside the guest house the roof and near walls are off and no cold; the bed's window
  opens, 2 h cost 25 g (60 → 35); with a fur hat and 12 firewood two of the quest's ten lines are ticked; a hero
  with the mine already cleared gets the two shards; at 23:20 everyone has left for home and goes in at their doors.
  **Not checked:** the secret-room scene in the new hall, Bram's new lines in a talk, a morning's walk out again,
  crafting the ice axe, the collapse rules, the tree's sticks, a whole evening at the braziers.
- EditMode **353/353**. The Title scene is open, the editor unmuted.

## 2026-11-17 (later): Chapter VIII: the unchecked things played, and the user's next notes
- **Played what was left unchecked** (the user: "go and check"; slot 4, deleted; saves read-only, byte-identical):
  - **The secret room in the new hall: wrong.** The game's `BuildingInterior` lifted the roof and the walls toward the
    scene's camera, so the shot looked out at the snow, and a post stood in front of the hero. **Fixed:**
    `BuildingInterior.keepWhole` (set by `SecretRoomScene`, cleared at its end) keeps the hall whole for the shot, and
    the two stand between the long hearth and the door, the camera over the table. Seen again: right.
  - Its end gives the map and the two climbing irons; with the mine cleared the two shards are in the pack; the
    smith's window makes the **ice axe and the crampons** (3 iron + a shard + irons each; all used up).
  - **Bram** opens with the headman's line; "I'm trying to get home. Over the mountains." gives his warning; "Thank
    you" starts **"What the Crossing Takes"** (main, active).
  - A snow pine felled: **3 logs, 10 sticks**, stamina spent on the strokes (100 → 67).
  - **By a fire, tired out: he sleeps 2 h and wakes** (22.6 → 0.7, energy half). **In the open: he dies.** Found: "by a
    fire" was read twice in the collapse (a fire going out between gave six hours' sleep in the snow): read once now.
  - **Night and morning:** at 22:30 everyone walks home (1.4 m/s, a path found for each); by 10:00 all are out again;
    at −15 °C Bram and the two refugees stand at the braziers first, the others are at work.
- **Clothes wear** (the user, changing his mind: "clothes must wear with time, and more when something does physical
  damage"): Chapter VIII's clothes had no durability at all. The fur and wool clothes and the goggles now have 100, and
  the game's own cloth rule does the rest (`HeroInventory.Wear`: `clothLifeHours` 240 game hours worn, and every
  physical blow tears each piece). Saved pieces load whole (the save held −1 for them).
- **Clothes come straight off the cold; the mine is milder** (the user: "in the mines it's warmer, so mittens and a hat
  are enough not to get cold; so you can choose which clothes, to make up about the warmth a place asks; every piece
  gives its own share"): `MountainWeather.ColdPerSecond` is now `max(0, severity + wet − protection)` (it was
  severity × (1 − protection)): in mild cold enough clothes stop it altogether, in hard cold they only slow it.
  The old mine has the same rule in its own air, `MineCelsius` 4.1 °C on every level (severity 0.22: a fur hat 0.12 and
  mittens 0.10 cover it exactly; its safe corners and fires warm him); it had a fixed capped −0.3. Minutes from warm
  to frozen, dry, an average day (no warm clothes / wool 0.17 / hat + mittens 0.22 / the four furs 0.64 / furs with
  the yeti cloak 0.82; "never" = warm enough):
  | Place | Air | none | wool | hat + mittens | furs | yeti |
  |---|---|---|---|---|---|---|
  | The mine | +4 °C | 23 | 96 | never | never | never |
  | Foothills, 14:00 | +6 °C | 50 | never | never | never | never |
  | Foothills, 02:00 | −7 °C | 6.1 | 7.7 | 8.3 | 27 | never (1500) |
  | High Pass, 14:00 | −3 °C | 8.3 | 11.7 | 13.2 | never | never |
  | High Pass, 02:00 | −16 °C | 3.8 | 4.3 | 4.5 | 7.3 | 10 |
  | Emberfall's height, 14:00 | −9 °C | 5.2 | 6.3 | 6.7 | 15.3 | 34 |
  | Emberfall's height, 02:00 | −22 °C | 3.0 | 3.3 | 3.4 | 4.8 | 5.8 |
  | High Crossing, 14:00 | −20 °C | 3.3 | 3.7 | 3.8 | 5.6 | 7.0 |
  | High Crossing, 02:00 | −33 °C | 2.2 | 2.4 | 2.5 | 3.1 | 3.5 |
  **The mine's cold was not played.** The crossing in the furs is harder than under the old rule (5.6 min, was 9).
- **The village's braziers go out at night** (the user: "at night the fires in the village are out, but you can throw a
  stick or a piece of firewood on and it catches"): `Mountain/VillageBrazier` on the square's two and the three in the
  tents: out from 22:00 to 06:00 (no light, warmth or crackle); a right-click feeds one from the pack: a stick burns
  90 s, a piece of firewood 300 s. Seen: 5 of 5 out at 23:00, a stick relights one.
- **A fire burns as long as its wood** (the user: "sticks burn shorter in a fire, a fire of split wood burns longer"),
  and **the flint asks what to build it of** (the user: 2 pieces of firewood / a piece and 2 sticks / 3 sticks):
  striking the flint opens "Build a Fire" (`MadeCampfire.LightService`, `Recipes`, `BurnFor`: a stick 50 s, a piece
  of firewood 240 s): 8 min, 5.5 min, 2.5 min. Seen: the window, the mixed fire lit (340 s), the wood taken.
- **The mine's monsters don't all come back on going down again** (the user: "they come back with time; over 3 days
  all of them"): the mine no longer wakes its dead on every trip. `DungeonState.RegrowOver` (3 game days,
  `DungeonManager.MineRegrowDays`): a floor's dead return evenly over the three days after the latest kill there
  (`FloorDiff.lastKillDay`, saved; older saves count as killed yesterday), what's owed at each visit. The other
  expeditions and the Hollow are unchanged. Test `RegrowTests.TheMinesDead_ComeBackOverThreeDays_NotOnComingDownAgain`.
  **Not played** (the mine wasn't entered in this session).
- EditMode **354/354**. The Title scene is open, the editor unmuted.

## 2026-11-17 (evening): Chapter VIII: a fire warms by distance; the picks and the axe wear
- **A fire warms more the nearer he stands** (the user: "the closer you are to the fire the warmer; walking away, it
  warms less and less"): `WarmthSource.Heat` / `HeatAt`: all of a fire's heat within 30 % of its radius, falling
  evenly to none at the radius (a campfire of 3.5 m: 100 % to 1 m, 82 % at 1.5 m, 61 % at 2 m, 41 % at 2.5 m, 20 % at
  3 m). `MountainClimate.FireHeat` carries it; `MountainWeather.ColdStep` takes it as a share: that share of the fire
  warms him and the rest of the cold still gets at him, so at the edge of its light in hard frost the cold still wins,
  slowly. He dries faster the nearer too. The warmth aura and a dungeon's safe corner count as full heat. "By a fire"
  for sleeping and for the collapse is still any heat at all.
- **The picks and the felling axe wear** (the user: "the pickaxe and the axe must have durability too"): 100
  durability (they had none); every blow in a fight and now every stroke of work takes `weaponWearPerHit` (0.5: about
  200 strokes, forty trees). A tool that breaks mid-work stops the work (the tree stands, the vein keeps its ore).
  **Gerd mends** now (`shop_c8_trader.repairs`): nobody in Emberfall repaired anything, and clothes and tools wear.
- Tests: the weather test covers the heat's fall-off. **Not played.**
- EditMode: the full run had 353/354 (one new assertion of mine in the weather test had the wrong numbers: at 20 % of a fire's heat in −20 °C the fire still wins; corrected to 10 % at −30 °C); the weather tests then 8/8. The Title scene is open.

## 2026-11-17 (night): two-handed weapons take both hands, in every chapter (the user, from the Chapter VIII session)
- **The user:** "when you hold a two-hand weapon, the off-hand slot must go"; asked whether for the tools only or for
  every two-handed weapon, he chose **every two-handed weapon in the game**.
- `Items/Equipment.KeepsLight` is now always false: nothing is held beside a two-handed weapon. Until now a torch or a
  lantern could be held beside a staff or a great weapon (not beside a pickaxe). Equipping a two-hander puts whatever
  the other hand held back in the pack; equipping an off-hand item puts the two-hander away. `Equipment.TwoHandsFull`.
- `UI/CharacterWindow`: with a two-hander held the Off-hand slot and its caption aren't shown (not in the Pit, where
  the two slots are his hands).
- A save with a light held beside a two-hander: the light goes back into the pack on the first frame
  (`HeroInventory.Wear` LateUpdate), with a line saying so.
- **For the other chapters' sessions:** a mage with a staff can no longer carry a lantern in the dark (the Hollow, the
  hold, the catacombs). Light with both hands full: the miner's hat (Chapter VIII), a light set down, a light spell.
  Not checked: how that plays in those chapters.
- Seen in play (slot 4, deleted; saves byte-identical): a hero with a shortsword and a torch takes the felling axe:
  the torch goes to the pack, the Off-hand slot is gone from the character window; equipping the torch puts the axe
  away.
- A test run after this failed once (353/354): drying by a fire took its strength from a shared static the play test had left low. Replaced by a parameter (`MountainWeather.WetStep(..., fireHeat, ...)`, never under a quarter of full drying). EditMode **354/354** after. The Title scene is open, the editor unmuted.

## 2026-11-17 (late): Chapter VIII: sleeping by a village brazier
- **The user:** "when I throw firewood on the fire I must be able to sleep too." A burning brazier in Emberfall now
  opens a window (`VillageBrazier.Service` = `c8_brazier`, a case in `ServiceWindow`): **"Sleep by the fire (2 h)"**
  (as by his own fire: it saves), and, while it burns on wood he put on it at night, "Put a stick on it" (+90 s) and
  "Put a piece of firewood on it" (+300 s). An unlit one is fed with the first click (a stick first, as before) and
  then opens the same window. By day the village's own fire can be slept by too.
- Asked and answered: the guest house is never locked and has no keeper to ask: he walks in at any hour, and the
  bed's 25 g is paid at the bed.
- Seen in play (slot 4, deleted; saves byte-identical): at 23:00 a brazier is out; walked to and used, it takes a
  piece of firewood (3 → 2), burns, and its window shows the three choices; the sleep took 23.3 → 1.4 and tiredness
  0.60 → 0.35. The EditMode suite was not rerun for this (354/354 before it; it compiles).

## 2026-11-17 (night): Chapter VIII: the guest house's hearth, homes at night, death, the hearth scroll, Emberfall in winter clothes
All from the user's play. Seen in play on slot 4 (deleted each time; his saves byte-identical after each run).
- **The guest house's hearth is his to feed** (`Mountain/GuestHearth`, on the hall's "Hearth"; service `c8_guest_hearth`):
  nobody keeps it. A stick is 2 points, a piece of firewood 3; it burns as long as a campfire of the same wood. While it
  burns the hall is warm and he can cook; warming there is free. **The bed (25 g) is refused unless the hearth is laid for
  the night: 6 points = three sticks, two pieces of firewood, or one and two.** The sleep burns it down.
  Played: cold hall at 21:00, one stick → "too small a fire", every sleep button off; two firewood more → slept to 06:12,
  160 → 135 g, hearth out.
- **Under a roof it is always warmer than outside, but not warm** (`MountainClimate.ColdRoof`, `RoofCelsius` = +10 °C;
  `ShelterZone.hearth`): no snow, no wind, and the cold still builds in the milder air until the hearth burns (-14.7 → -4.7).
- **Iron ore at the trader only now and then**: 1–3 lumps, a 20 % chance at each restock (three days). The mine is the way.
- **Homes** (`Mountain/HomeLife`, one at each of the nine home doors): a window light from 16:30 to midnight and 06:00–08:00;
  **from 00:00 to 06:00 every house is dark and silent**; otherwise, while one of the village's people is indoors there, a
  voice comes through the wall now and then (a word, a laugh, a cough), heard within 13 m. Played: 9 lit at 22:48, 0 at 01:42.
- **Death** (the user: "he always comes to in the village; all progress is gone, as in Chapters I and II"; asked: before
  Emberfall → the chapter's start; a fire of his own is no checkpoint): `GameSession.greyspineHome` (saved as
  `greyspineHomeJson`, carried in checkpoint saves too) is taken as he steps out of Emberfall's palisade, dropped while he
  is inside (`GreyspineManager.HomeCheckpoint`). Dying in the Greyspine, the mine or the caves restores flags, quests, the
  hero, the mine and its chart to that moment and wakes him on the square (`ArriveGreyspineFell`); before he has reached
  Emberfall it is the moment the climb began, at the foot of the mountains. Inside the village: the last save, as before.
  Played both: 60 g → +500 → died on the Foothills → 60 g at the start; 100 g leaving the village → +900 g and 5 ore →
  died → on the square with 100 g and no ore.
- **Scroll of the Hearth** (`item_c8_scroll_emberfall`, 150 g; Gerd stocks 1–2; 12 % of the mine's chests, seeded): read
  by any burning fire in the mountains, or by a safe corner's fire in the mine, it sets him on Emberfall's square
  (`ArriveGreyspineScroll`; any teleport scroll read in the mine now does, where it used to set him at the mine's mouth).
  Not before he has been to Emberfall, not in the caves. The user wrote "to the Chapter VII village": taken as this
  chapter's (each chapter's scroll goes to its own town). Played from the Foothills by a lit campfire.
- **Emberfall's people dressed for the cold** (`Blender/tools/ch8_people.py`, sheet `Blender/previews/ch8_people.png`;
  "not every one needs every warm thing": each a few pieces of their own): Bram (fur hat, capelet, coat, mittens, boots,
  rope), Hilde (red hood trimmed in white fur, white capelet), Odran (fur cap and collar, apron and hammer kept), Sefa
  (knitted cap, scarf, mittens), Ilvane (his mage's hat and staff kept; fur collar, blue cloak, mittens), Gerd (grey fur
  hat and coat, ochre scarf), Tomas (cap, red scarf, mittens, leg wraps), Agna (grey hood, shawl), Wren (fur collar,
  mittens, boots added). New visuals `V5_c8_*` (menu "Ashvale/Chapter 8/Build Chapter VIII people"); Bram's Chapter X
  look is untouched. Not shown to the user before export (Chapter VIII: no approval stops).
- EditMode 356/356 (rerun after everything above).

## 2026-11-17 (evening): Chapter VIII: the blizzard as a storm, the guest house's door, the tents closed
Three of these came through the Chapter VII session (the user chose to pass them on), two straight from him.
- **Plain snow never slows him** (`MountainClimate.SnowSlow`): only a blizzard does, 0.5 without goggles (was 0.6), 0.85
  with them. Plain snow leaves him his sight too.
- **The blizzard is a storm of its own, by the sandstorm's rule** (asked by the Chapter VII session: "like the
  sandstorm"): `MountainClimate.RollStorm` from the world seed, 30 % a day, starting 06:00–20:00, six hours to two days
  long, said as it comes ("A blizzard rolls down off the peaks!") and goes; it closes in at the sandstorm's speed, full
  storm fog (goggles 0.3), far thicker flakes. Between blizzards each three-hour stretch is clear or plain snow. No
  blizzards where the region had none (the foothills, the caves). Emberfall's open-air workers go home for it, as before.
- **Snow is warmer air** (the user: "when it snows it is warmer, in a blizzard warmer still, as in the real world"): it
  already was (+1 / +3 °C); now +3 / +6 so it can be felt.
- **The guest house can be walked into, and has a door**: the doorway was a 1.3 m gap the walking mesh couldn't pass
  (agent radius 0.5; found by the Chapter VII session). A `NavMeshLink` "Way In" over the threshold, and a plank door
  (`GK_Guest_Door`, own model, hinged at its edge; `Mountain/GuestDoor`) that swings in when he or one of the village's
  people is within 2.3 m and falls shut after. It lifts away with the front wall while he is inside.
- **Nobody walks through the traders' tents**: thin blocks at the feet of both hides; the tent is closed to the walking
  mesh all round, and its trader goes in by a link of area `EmberfallPeople.StaffArea` (5) that the hero's agent leaves
  out while he is in the Greyspine (`GreyspineManager`).
- Seen in play (slot 4, deleted; saves byte-identical): path from 9 m outside to 1.5 m inside the hall complete, walked,
  door open at -100°; plain snow: slow 1, fog 0; blizzard: slow 0.5, fog 1; the three tents: hero's path in partial,
  round them 10.3 m for 8 m straight, the traders' complete and all three standing behind their counters at 08:30.
- The door's preview is in `Blender/previews/gk_guesthouse_parts.png` (not shown before export: Chapter VIII, no stops).
- EditMode 357/357.

## 2026-11-17 (late evening): Chapter VIII: the guest house set right
The user, from his own screenshot: "there's no room at all to walk"; "the hearth by a wall, so it shows: now it looks as
if I'd lit a campfire in the middle of the room"; "the chest must have 16 slots" ("it was very big"); "make the
fireplace show, not only the flame".
- **The floor is free**: the long fire pit and the four carved posts are gone from `GK_Guest_Base` (a rag rug in the
  middle instead); two beds, not three. Walkable now from the door across the hall and between the furniture.
- **A stone fireplace on the wall** (`GK_Guest_Fireplace`, own model: hearthstone, rough stone jambs, lintel, a timber
  mantel with pots, logs on fire-dogs in ash, a kettle on a crane, split wood stacked by it; its chimney is in
  `GK_Guest_Roof` and lifts away with the roof). `GuestHearth` now shows the fire itself: flames and sparks on the logs
  while it burns, nothing while it's out, besides the glow. The traveller's bed is by the fire.
- Note for the kit: in Unity the guest-house pieces have Blender's X flipped (`GK_Guest_WallLeft` stands at +X). The
  first build put the fire logic on the other wall from the model (the user's last screenshot: a flame by the bed);
  the builder now places the hearth, its block, the bed, table and chest to match the model.
- **The chest holds 16** in the Greyspine (`StorageWindow.GuestChestSlots`; the guild's 36 elsewhere). It is still the
  game's one storage chest: anything already stored past 16 still shows and can be taken out, nothing is hidden.
- Seen in play (slot 4, deleted; saves byte-identical): walked in from 8 m outside to the hall's middle; hearth fed with
  two firewood, fire burning inside the fireplace (close render); chest window "Stored (0 / 16)", 16 slots.
- EditMode 357/357.

## 2026-11-17 (night): Chapter VIII: Gerd's shelf: one piece of wool, refreshed in old saves
The user: "fix the save: the man still sells the axe, and of warm clothes he must have only one of some, not furs".
Asked: the "axe" was the stone pickaxe (the only one for sale; his save holds no axe of any kind) and it stays at
Gerd's; warm clothes: one piece of wool per restock; and his save's shelf to change at once.
- `StockEntry.oneOf` (shared Economy code, new optional field): entries with the same name are one choice, exactly one
  of them on the shelf after each restock, drawn from a draw of its own (no other entry's roll changes). Gerd: the wool
  cap or the wool cloak, one. Furs never (Hilde makes them).
- `ShopDefinition.stockVersion` / `ShopState.StockVersion` / `ShopData.stockVersion` (saved; 0 in older saves and every
  other shop): a shelf rolled under an older list is rolled again on the next visit. Gerd's list is version 2.
- Checked on a copy of his save (slot 4, deleted; his files byte-identical): saved shelf day 104 v0 with the cap and the
  cloak → on opening, day 105 v2: one wool cap, plus the wood, the scroll and the healing book that list had gained.
- EditMode 358/358.

## 2026-11-17 (night): 0 HP is always a death (all chapters), hurt sounds from thirst and cold
The user, dying of thirst in Emberfall: his HP stood at 0 / 1106, he didn't die, and the well's window wouldn't open
("couldn't fill water at the well"; it opens fine alive); "hunger/thirst at 0 must make sounds that I'm taking damage";
"check this doesn't happen in every chapter"; "make sure future chapters can't have this 0 HP problem".
- **The cause** (shared code, every chapter with thirst or cold: II, III, VIII, and wherever `OverrideAmbient` is used):
  `HeroDesertNeeds` drained the health straight and then called `Damageable.Kill()`, which returned at once because he
  was no longer "alive" — so no death was ever told. The same pattern in Chapter IV's Great Ghost light and the Pit's
  prisoner torment (VI).
- **`Damageable.Suffer(amount, show)`**: harm with no blow (past armour, keeps `HealthFloor`/`Invulnerable`); shows the red
  number and the hurt cry, and dies when it empties him. Thirst and freezing/heat now hurt through it (a cry each
  second); the Great Ghost and the prisoners too (quietly).
- **The safety net for every chapter, the future ones included**: deaths are told once through `SignalDeath`; `Kill()`
  also kills someone already drained to 0; and `Damageable.Update` tells the death the next frame for anything that
  reaches 0 HP any other way. Coming back above 0 (revive, load) re-arms it. Tests: `DeathAtZeroTests` (3).
- Hunger has no damage stage: at 0 % satiety he starves to death at once (as before), with the death sound.
- Seen in play on a copy of his save (slot 4, deleted; his files byte-identical): HP 55, water 0 → he died (deaths
  50 → 51) and came to at the last save with 830 HP; water 0 again: 4 hurt cries in 4 s, HP 761 → 682.
- Cold (and heat) at the danger line hurt through the same path, with the same cry each second (the user asked for it too). EditMode 361/361.

## 2026-11-17 (night): Chapter VIII: own icons for the sticks, the firewood and the log
The user: "the sticks and the firewood must have different pictures" (all three used Chapter I's driftwood icon).
`Blender/tools/ch8_icons.py` (the Pit icons' style, sheet `Blender/previews/ch8_icons.png`): Dry Sticks a tied bundle of
twigs, Firewood three quartered billets with their year rings, Log a trunk with its sawn end. Installed to
`Art/Resources/Icons/item_sticks.png`, `item_c8_firewood.png`, `item_c8_log.png` (imported as the other icons); the
builder points the three items at them (only their icon lines changed). Not shown before install (Chapter VIII: no stops).

## 2026-11-17 (night): Chapter VIII: Emberfall's fires are lit by its people
The user: "the village's fires don't light themselves: some NPCs must light them all". Asked: each trader lights his
own tent's brazier, the square's by someone; at night they burn out by themselves, "but not at the same time".
- `VillageBrazier.keeper` (an NPC id): out from its own burning-out hour (22:00 + a share of 1.5 h from where it stands,
  `Stagger`) till its keeper comes within 3.5 m after 06:00 and lights it (a crackle and a flare if the hero is near).
  Arriving after 08:30 to a brazier never seen this morning counts it lit long since. No keeper: lights itself (old way).
  Fed with his own wood at night, as before.
- Keepers (builder): Hilde, Gerd, Sefa their own tents' (lit as each comes to work at 08:00); the square's two by Tomas,
  whose day now starts with a round: 06:00 the first brazier, 06:24 the second, then his work at 07:00.
- Seen in play (slot 4, deleted; saves byte-identical): at 05:56 all five out; Tomas lit the first at ~06:14, the second
  at ~06:50; Hilde at 08:10, Sefa at 08:40, Gerd at ~08:48; that night 22:26 and 22:19 out first, all out by 23:24.
- EditMode 362/362.

## 2026-11-17 (night): Chapter VIII: Emberfall's fires are lit by its people
The user: "the village's fires don't light themselves; some NPCs must light them all". Asked: each trader lights his own
tent's brazier, the square's two are Tomas's; at night "they burn out by themselves, but not all at the same time".
- `VillageBrazier.keeper` (an NpcDefinition id, set by the builder: Hilde, Gerd, Sefa for the three tents; Tomas for the
  square's two): from 06:00 an out brazier waits for its keeper; when he stands within 3.5 m (out of doors) it catches,
  with a snap and a flare if the hero is near. It burns till its own hour: 22:00 plus up to 1.5 h, set by where it
  stands (`Stagger`), so they go out one by one. A brazier with no keeper lights itself at dawn as before. Arriving
  after 08:30 the hero finds them already lit; before that, they wait for their keepers. His own stick or firewood
  still lights one at any hour.
- Tomas's day starts with a round: 06:00 the first square brazier, 06:24 the second, then his wood-carrying at 07:00.
- Seen in play (slot 4; his saves byte-identical): at 05:56 all five out; Tomas lit the first at 06:14 and the second
  at 06:52; Hilde, Sefa and Gerd lit theirs as each reached the tent (08:10–08:46). Out-hours of the five: 22:11–23:16;
  at 22:26 two were out, three still burning. (The editor's play stopped by itself before the last look at 23:20.)

## 2026-11-17 (night): Chapter VIII: Bram lends money; Emberfall's people put talk off when they're going home
**Loans** (the user: "an NPC who lends money, up to 250, 50 at a time; borrow 50, give back 60, at most 300; nobody
crafts while you don't pay your debts"; asked: Bram; paid back 60 at a time; all Emberfall crafters refuse):
- `Mountain/EmberfallLoans`: the debt is a number flag `ch8_debt_loans` (loans of 50 g, each owed as 60 g, at most 5),
  so it saves and a death that turns the chapter back turns it back too. Bram's talk has "I need money. Will the village
  lend?" → window "The Village's Chest" (service `c8_lender`): Borrow 50…250 g (as far as the slate allows), Pay back
  60 g, Pay back all of it. While anything is owed, `EmberfallCraftWindow.Make` refuses ("You owe Bram … g. Nobody here
  makes you anything till that's paid."); selling to the crafters and Gerd's shop still work.
- Played: 60 g → borrow 150 (owe 180) → a further 150 refused (over 250) → borrow 100 (owe 300, 310 g) → pay back 60
  (owe 240); Odran refused to make anything.
**Late** (the user: "NPCs going home because it's late: you can talk to them and stop them, but they say it's late, talk
tomorrow"; asked: Emberfall only; a quest matters more): `NpcBrain.NotNow` (new hook, null everywhere else) set by
`EmberfallPeople.Late`: a villager whose hour is "home" stops, turns to the hero for 2.5 s, says a line ("It's late, and
I'm frozen to the bone. Talk to me tomorrow." …; in a blizzard "In this? I'm getting indoors…") and walks on. He talks as
usual if he has business: Wren always; Bram before the crossing's list or while the hero owes the village; anyone with a
quest of his Available or ready to hand in. Played at 20:24: Tomas and Agna said it, Bram (owed) talked; Tomas stopped
and went home after.

## 2026-11-17 (night): Chapter VIII: a death always wakes him in Emberfall, by day
The user: "if the player dies he always appears in the village, by day". Asked: the next morning at 08:00 always; dying
inside the village loses nothing.
- `GameSession.NextMorning` / `WakeHour` (08:00 of the next day, even if he died at seven in the morning). A death out
  of the village rewinds to the moment he left Emberfall (as before) and wakes him on the square at 08:00 the next day;
  before Emberfall, at the mountains' foot at 08:00.
- A death **inside** Emberfall (thirst, a cold hall) no longer loads the last save: he keeps everything, is carried in
  ("They found you and carried you in…") and wakes on the square at 08:00 the next day.
- `VillageBrazier.LitByHour`: the square's braziers count as lit for a hero who arrives after 07:00 (Tomas's round is
  over by then; a wake at 08:00 found them out all day), a tent's after 08:30.
- Played (slot 4, deleted; saves byte-identical): died inside the village at 23:00 day 2 with 460 g → day 3 08:12 on the
  square, 460 g kept; from outside the gate → day 2 08:12, rewound (60 g), all five braziers lit.
- EditMode 364/364 (with the braziers' keepers, the loans and the late word).

## 2026-11-17 (night): Chapter VIII: the mine's mouth opened
The user: "I can't get into the mine"; "the opening must show: now it's just a rock with no way in, the rails run into
a wall" (his screenshot).
- **Why he couldn't get in**: the mouth's solid block stood in front of the portal, over the rails (the kit's front is
  Blender's -Y = Unity's +Z, and the block was put on the wrong side), so the nearest he could stand was ~4.4 m from a
  door that answered within 3.2 m.
- **GK_MineMouth rebuilt** (`greyspine_kit.py`): the rock in three masses round a real opening, and a tunnel you can see
  into: walls, roof and floor going back 5 m, two timber frames inside, the rails running in, a heap of spoil, the black
  of the deep at the end. (The whole kit was re-exported: the other pieces are unchanged.)
- `GreyspineBuilder.MouthBlocks`: solid rock either side and over the opening, the tunnel's far end solid, the opening
  open; the click target fills the opening. `MineEntrance.InteractRange` 5.5 m. Menu "Ashvale/Chapter 8/Open the mine's
  mouth (scene)" redoes it in the scene and bakes the Snowfields' walking mesh again (run).
- Played on a copy of his save (slot 4, deleted; his files byte-identical): the path from 9 m out to the portal is
  complete; the click took him into the mine; the portal, its dark and the rails going in show by day.
- EditMode 364/364.

## 2026-11-17 (night): Chapter VIII: the picks' own icons; no un-diggable glowstones in the mine
The user: "why is the pickaxe icon like an axe?"; "how do I mine the glowing stones? my save stands by one".
- **Icons** (`Blender/tools/ch8_icons.py`, sheet `previews/ch8_icons.png`): the Stone Pickaxe (a stone head lashed on),
  the Iron Pickaxe (a long curved head) and the Felling Axe (one broad bit) each have their own; all three used to share
  Chapter IV's boarding-axe icon (`GreyspineBuilder.Items` Pick() now uses the item's own id).
- **The glowstone in his save was a decoration**: the mine's decorations included `GK_OreIron` and `GK_Glowstone`, the
  same models as the veins, but nothing to dig. Dropped from the decorations (builder, and `styleDecor` in
  `GreyspineMine.unity` itself); only veins look like ore now. A vein is dug with a pickaxe in the hands (iron ore and
  glowstone: stone or iron; silver and crystal: iron).
- Checked on a copy of his save (slot 4, deleted; his files byte-identical): level 1, 0 decorative ore/glowstone left, 17
  veins; with a stone pickaxe in hand the nearest glowstone vein gave one glowstone (1 → 2). His hero held a shortsword.
- EditMode 364/364.

## 2026-11-17 (night): Chapter VIII: a lantern at Gerd's, loot from every monster, glinting veins
The user: "the village must sell a lantern: there's oil but no lanterns"; "the monsters must drop some loot, they give
nothing"; "ores must plainly show they can be mined". Asked: the plain Lantern; glints and a hover label.
- **Gerd** stocks one `item_lantern` at every restock (`shop_c8_trader` stock version 3: saved shelves roll again).
- **Loot** (`GreyspineBuilder.Mine`/`.Caves`, the loot assets updated in place): the mine's beetle (crystal shard 40 %,
  chitin), spider (silk, chitin), rat (bones, sometimes a lump of iron ore), the prisoner's shade (ectoplasm, spirit
  dust, lantern oil, a few coins up to 12 g), the mouse (bones); under the mine the blind fish (raw meat, bones), the
  rock crawler (chitin, sometimes a crystal shard), the bat (bat wings). The open-air animals already left pelts, meat
  and fur. All of it sells.
- **Veins** (`OreVein`): glints of the ore's colour wink over every vein until it's dug (iron copper-orange, silver
  white, crystal violet, glowstone blue); `Mountain/VeinHover` shows "<ore> vein — Dig it with a (iron) pickaxe in your
  hands." under the mouse.
- Played on a copy of his save (slot 4, deleted; his files byte-identical): outdoors 6 wolves → a pelt each; in the mine
  12 kills → 11 with loot (bones, silk, chitin, iron ore); 17 veins, all glinting; the label reads "Iron Ore vein / Dig it
  with a pickaxe in your hands." The glints were then made bigger and brighter (they were faint in the mine's dark).
- EditMode 364/364.

## 2026-11-17 (night): dungeon decorations are solid (all dungeons)
The user: "I can walk straight through the dungeon's decorations". Shared code (`DungeonManager.Props.SpawnDecorations`,
every generated dungeon: the Hollow, the Sunscar's, the catacombs, the old mine...): each decoration now carves its
place out of the walking mesh (`Solidify`: a carving NavMeshObstacle the size of what it shows, ×0.8; banners on the
wall and pebble-small things excepted), and a decoration is only placed where at least 7 of the 8 cells round it are open
floor, so none stands in a corridor's mouth and no way is ever shut (the random draws are kept, so the floors are laid
out as before, less the narrow spots). Checked in the mine on a copy of his save (slot 4, deleted; saves
byte-identical): floor 1's 3 decorations all solid, no walking mesh under them, stairs to stairs still a complete path.
- EditMode 364/364.

## 2026-11-17 (night): Chapter VIII: glowcaps, a colder deep, wet traps, ore that falls, the mine's thermometer
From the user's play in the mine (asked as noted).
- **Glowcaps** ("can I dig these with the iron pickaxe?" — the glowing fungus of the "Glowstone Grotto"/"Fungus Hollow"
  rooms; asked: picked by hand): `Mountain/GlowcapPatch` is put on every `*GlowFungus` of a mine place by
  `MineFeatures`: a click, he kneels, and gets 2 (3 from the big clump) `item_c8_glowcap` ("Glowcap", 8 g, own icon in
  `ch8_icons.py`); Ilvane buys them at 9 g; the clump goes dark for the visit. Played: 3 picked (his own bag was full:
  "No room in your bags").
- **Colder the deeper** (asked: −2 °C a level): `MountainWeather.MineCelsiusAt(level)` = 4.1 °C − 2 per level below the
  first (level 5: −3.9 °C); the body's cold in the mine uses it.
- **The thermometer stays in the mine** ("the temperature icon must stay in the dungeon"): the HUD's °C gauge shows the
  mine's air by level, and the wetness gauge shows there too.
- **Every trap in the mine douses him** (asked: all the mine's traps; then "a random +20–70 %"): `Trap.Douse` — ice-cold
  water out of the rock, wetness +20…70 % on top of what he had, a splash; the wet makes the cold bite harder
  (`HeroDesertNeeds` now counts wetness in the mine, `HeroWetness` runs there and dries by a fire or a safe corner).
- **Dug ore falls at his feet** ("the items must drop on the ground and be taken from a window like the loot window"):
  `OreVein` drops its ore as a `DroppedPile` (the loot window) instead of into the bag.
- Played on a copy of his save (slot 4, deleted; saves byte-identical): HUD "4°C" on level 1; a douse took him 0 → 100 %
  (before the 20–70 % change) and his body cold went −0.66 → −0.72 in a few seconds; a glowstone vein left a pile of 1
  glowstone 1.3 m away, the bag unchanged.
- EditMode 364/364.
- The user then asked for 4, 0, -4, -8, -12 °C by level: `MineColderPerLevel` 4 (checked: L1 4, L2 0, L3 -4, L4 -8, L5 -12 °C).

## 2026-11-17 (night): Chapter VIII: a fire in the mine; the sound of a trap's water
The user: "let me light a fire in the dungeon"; "after a trap there must be the sound of water pouring over you".
- `HeroInventory.CanLightHere`: the flint now works in the old mine too (it's cold there, colder the deeper); the fire's
  warmth (`WarmthSource`) and its drying count there as in the open.
- `Audio/WaterPour` (new): a splash and then ~2.4 s of running water (the recorded water-flow), fading; `Trap.Douse` plays
  it over him.
- Played on a copy of his save (slot 4, deleted; saves byte-identical): in the mine 3 sticks and the flint made a fire
  (heat 0.86 beside it); a trap's douse played the pour (and wet him 36 %, inside the 20–70 %).
- EditMode 364/364.

## 2026-11-17 (night): Chapter VIII: the scroll only underground; slower drying; a wetness icon of its own
- **Scroll of the Hearth** (the user: "in the dungeon the scroll can be used anywhere, but not outside"; asked: the mine
  only, other chapters' dungeons keep the safe-corner rule): read anywhere in the old mine it takes him to Emberfall's
  square; out in the mountains it no longer works at all ("…it won't take hold: it's for the deep places"). Its
  description says so. Played on a copy of his save: mine level 2, not in a safe corner → read, on the square.
- **Wetness dries slowly** ("wetness must not dry quickly"): soaked to dry ≈ 2 min right by a fire (was 25 s), 8 min under
  a roof (was 2), 30 min in the cold open air or the mine (was under 7) (`MountainWeather.Dry*PerSecond`).
- **Its own icon** ("other than the thirst's water drop"): `hud_wet` is now a dripping shirt (three drops from the hem),
  drawn by `GreyspineBuilder.MakeHudIcons` (menu "Ashvale/Chapter 8/Redraw the wetness icon").

## 2026-11-17 (late night): Chapter VIII: fires burn while he sleeps; the cold of a faint; woken by the village; wet means no warming
From the user, one after another while playing.
- **A sleep burns the fire down** ("the fire's life must get shorter if I slept by it"): `Mountain/FireClock` (the game's
  clock told in real seconds at the normal pace) now times his campfires, the braziers fed with his wood and the guest
  hall's hearth, so the hours of a sleep or a faint burn them. (2 game hours = 75 real seconds: a day is 15 minutes.)
- **The cold of a faint** ("while you're passed out the cold rises as much as it would have in that time and takes your
  health; if you live you wake and can save yourself, otherwise you die"): `HeroDesertNeeds.SleepInCold` runs the faint's
  hours second by second (6 h in the open, 2 by a fire; mountains, the mine, a cold hall): the cold builds as it would,
  the fire beside him counts only while it still burns (`FireLeftAt`), at the danger line it takes health; if it kills
  him that's a death, else he wakes (warned if he's at the danger line). The faint in the open no longer kills outright.
- **The village wakes him** ("if you fall asleep just before the fire is put out, they wake you before the NPC goes to
  bed and puts it out"): asleep by a brazier (its window's sleep, or a faint) that goes out sooner than the sleep ends,
  the sleep ends then, and its keeper shakes him awake ("Up you get. The fire's going out for the night…").
  `VillageBrazier.HoursLeft`, `KeeperName`, `WakeLine`.
- **Wet, he doesn't warm** ("the cold doesn't start to come down until the wetness is fully 0; but the cold can still
  rise"): `MountainWeather.ColdStep` never lowers the cold while wetness > 0. Test `WetThrough_HeWarmsNot_ButStillGetsColder`.
- Played (slot 4, deleted; saves byte-identical): asleep by Sefa's brazier at 21:42 (0.49 h left) → woken at 22:19; a
  faint by a fresh stick fire at 22:31 → woke 04:39 alive (cold −0.37), the fire burned out meanwhile. (That faint ran
  6 h, not 2: the fire had been lit the same moment and wasn't yet counted; a fire lit as he falls counts now.)
- EditMode 365/365.

## 2026-11-17 (late night): Chapter VIII: glowcaps worth picking
The user: "I must be able to sell the glow mushrooms"; "pelts sell for a good price, wood pays well too"; asked: the
glowcap was too cheap. Checked on a copy of his save (7 glowcaps): Gerd already bought them (they were in his sell list)
and Ilvane too. The glowcap is now worth 18 g (was 8), Ilvane pays 15 g (was 9), beside a wolf pelt at 14 g and
firewood at 9 g.

## 2026-11-17 (late night): Chapter VIII: the miner's hat's cone of light; more veins deeper, and dug ones stay dug
- **Miner's Hat** (the user: "a hat that gives light in the shape of a cone, refilled with oil, lasting as long as a
  lantern"; it was already sold by Gerd and burned oil): `HeroLight` now throws a spot cone (62°, tipped down 28°, 1.8×
  the reach) ahead from his brow while the light he carries is the head lamp, with only a little spill round him; the
  hat burns 1800 s on a fill (the storm lantern's), range 11, and takes lantern oil as before. Seen in the mine: spot on,
  reach 19.8 m, spill 5 m.
- **More veins the deeper** ("going deeper there are more and more veins"): 17, 24, 32, 38, 44 on the five levels
  (`MineFeatures.VeinsFor`), the deep ones mostly silver and crystal. The user then: "quite a lot on levels 4–5".
- **Dug veins don't come back** ("the veins don't regrow"): `FloorDiff.dugVeins` (saved as `dugVeins` in each floor's data;
  none in older saves) records each dug vein by its place in the floor's list; they aren't placed again. Played (slot 4,
  deleted; saves byte-identical): dug vein #2 on level 1 → out of the mine and back in → 16 veins, #2 gone.
- EditMode 365/365.

## 2026-11-17 (late night): Chapter VIII: nights that fall and lift by degrees
The user: "the night is brighter than the dawn; it looks as if someone just switched the light off; make the night as
dark as dawn, darkening and lightening by degrees; no full moon". The cause: at night the light jumped to a moon high
overhead (45°) lighting the snow full on, and at sunrise back to a sun on the horizon.
- `DayNightLighting.gradualNights` (new option, on for the Greyspine scene; other scenes unchanged): the night light
  stays low (8°) where the sun set, or where it will rise, so there's no jump; it is brightest at dusk and at first light
  and sinks over `nightFallHours` (2.5 h) to `deepNight` (70 %) in the dead of the night, then climbs again before dawn
  (`NightGlow`); no full moon over the mountains (a cutscene's forced hour keeps its own). Builder sets it too.
- Checked: sun/ambient by hour 20:00 0.58/0.049 → 22:00 0.13/0.044 → 01:00 0.13/0.042 → 06:00 0.18/0.060 → 06:30
  0.51/0.212; screen brightness at 23:00 and 04:00 0.083, at 06:15 0.126 (slot 4, deleted; saves byte-identical).
- EditMode 365/365.

## 2026-11-18: Chapter VIII: prices, the borrow hint, an old axe, the night's wolves, felled trees into a pile
From the user's play, one after another (asked as noted).
- **Prices**: a night at the guest house 5 g (was 25); the Scroll of the Hearth 25 g at Gerd's (value 10, was 150);
  pelts dearer at Hilde's (wolf 22, cat 25, ram fleece 16, bear 60, yeti 140; their values the same); what the monsters
  leave sells for 10–20 g in Emberfall (asked: "pelts dearer still, monster loot 10–20"): Hilde bat wings 12, bones 10;
  Sefa spider silk 16, chitin 14; Ilvane ectoplasm 20, spirit dust 18 (the shared items' own values untouched).
- **Bought warm clothes cost more than making them** ("buying mustn't be cheaper than selling the pelts it takes"): the
  wool cloak is worth 120 (300 g at Gerd's) against the fur cloak's 268 g of pelts and fee; the wool cap's 100 g already
  beat the fur hat's 64. Test `BuyingWarmClothes_CostsMore_ThanTheirPeltsSoldAndTheFee`.
- **"You can borrow"** ("if you can't afford something, a message always says you can borrow"): `EmberfallLoans.Hint` is
  added in the Greyspine and the mine to every not-enough-gold message (shop, repairs, the crafters' fees, the bed, the
  chest) while Bram would still lend.
- **An old axe in the guest house's chest** (asked: that chest): `item_c8_old_axe` "Old Felling Axe", durability 6 (a
  tree is 5 strokes at 0.5): two trees and it breaks in the third. Put into the chest (the game's storage) once, the first
  time the Greyspine loads (`ch8_old_axe_stored`); the felling axe's own model. Played on a copy of his save: in the
  chest; tree 1 6→3.5, tree 2 →1.0, broke in tree 3.
- **Wolves by night** (asked: "the fire makes no difference; they don't come into the village, but camping outside it,
  the further out the more often they attack in the night"): `MountainSpawner` by night allows 1 pack near the palisade
  rising to all 7 at 260 m out (`NightFar`), and waits 40 s between packs near the village down to 1.5 s far out; regions
  with no village count as far. Test `NightAttacks_GrowWithTheDistanceFromTheVillage`.
- **A felled tree leaves a pile** ("a felled tree must have a loot window too, and you gather the logs"): its logs and
  its 10 sticks go into a `DroppedPile` by the trunk (the loot window); the logs lying along the fall are only to look at
  now. Played: a pile of 3 logs and 10 sticks, nothing in the bag till taken.

## 2026-11-18 (later): Chapter VIII: piles stay, shop prices in the tooltip, stick piles, smashing the mine's woodwork
- **Piles in the Greyspine stay for good** ("logs left lying never vanish"): `WorldStash.KeepsPiles` now covers the
  Greyspine and `KeepsPilesForGood` (Greyspine, ghost ship) skips the 24 h expiry, both on restore and in `DroppedPile.Update`.
- **Shop tooltip shows the real price** ("wood's buy and sell prices are the same": the tooltip showed the bare value on the
  shelf and in the bag alike): with a shop open, `ShopWindow.Current.PriceLine` puts "Buy for N g" on the shelf, "Sells for
  N g (each)" or "<keeper> doesn't buy it" in the bag. The prices themselves were already apart (firewood 22/3, log 50/6, sticks 2/0).
- **Stick piles plain to see** (`StickPile`): the bundle 1.6x bigger and lifted, a 1 m click sphere, warm glints while
  there's wood, and a hover label "Dry sticks" (`VeinHover` now labels stick piles and woodwork too).
- **Smash the mine's woodwork bare-handed** (new `Mountain/SmashableWood.cs`; user's answers: a few blows with stamina, by
  size into a pile, stays broken): 3 blows at 10 stamina each (`CharacterAnimator.Strike`), the noise draws enemies within
  16 m, then it's gone and its firewood lies in a loot pile. Firewood: lift cage 3; tables, bunks, carts, scaffolds, mine
  supports 2; crates, boxes, benches, troughs 1 (the supports and lift cage on the user's picture). Wired in
  `MineFeatures` (story places, numbered in order) and the mine's random decor (`DungeonManager.SpawnDecorations`, keys from
  100000); kept per floor in `FloorDiff.smashedWood` / `FloorSaveData.smashedWood` (new list, old saves load empty).
  Played: a guard table → 2 firewood pile, stays smashed after floor 2 and back. Test `MineWoodwork_GivesFirewoodBySize_AndNothingElseBreaks`.

## 2026-11-18: two-handed weapons held across both hands (every chapter)
The user: "a two-handed weapon is carried diagonally across both hands, seen on the model"; asked, "all, in every chapter".
- `Player/TwoHandPose` (new; on the visual's Animator object, added and removed by `HeldGear.Dress` for any weapon whose
  `CharacterAnimator.AttackKindFor` is `TwoHanded`: great swords, war axes and hammers, the felling axe, the pickaxes; not
  staves, spears or bows): while the body is in Idle, Walk or Run it lays the arms of KayKit's two-handed stance over
  the clip (shoulders to hand slots, 12 bones) and turns the weapon so it runs from the right fist through the left,
  rising on the slant to the left shoulder, leaning a little out from the chest. A swing, a cast, a fall or a sit lets
  go (0.18 s blend) and the old one-handed hold comes back for the full-body clips.
- The stance is baked by bone name into `Resources/HeldModels` (`twoHandBones`, `twoHandRotations`, the first frame of
  `2H_Melee_Idle` from `V_c1_aldric.fbx`): the hero's own FBX has no such clip, and clips bind by rig path, which differs
  per body; by name it fits every V-rig body (the hero, cutscene actors, NPCs dressed with a two-hander).
- Seen in play (slot 4, deleted; saves byte-identical) with the felling axe: standing, the axe across the body, head by the
  left shoulder; running, both arms stay on it.
- EditMode 368/368.

## 2026-11-18: the Old Felling Axe's icon
The user: "give that old axe an icon" (`item_c8_old_axe`, the worn axe in the guest house's chest, had none).
`Blender/tools/ch8_icons.py` `g_old_axe`: the felling axe's shape with a chipped bit and a cracked haft bound with wire;
installed as `Art/Resources/Icons/item_c8_old_axe.png` (imported as the other icons) and set on the item (the builder's
`Pick` already looks for an icon named after the id). Sheet: `Blender/previews/ch8_icons.png` (7th).

## 2026-11-18: goggles and the felling axe at Gerd's
The user: "make the goggles and the axe buyable"; asked: at Gerd's, dear; the Felling Axe (not the old one).
- Gerd's shelf always has one pair of Snow Goggles and one Felling Axe, 175 g each (the shop's usual price for their worth
  of 70; made by Sefa and Odran they cost about 70 and 45 in makings and fee). Making them stays as it was.
- The flint had slipped into a comment when the lantern was added to the list (another session, 2026-11-17): Gerd
  stopped selling flint. Put back.
- `stockVersion` 4: saved shelves are rolled again on the next visit. A roll now holds 16 of the 24 places.

## 2026-11-18: the guest house's chest free; a blizzard is milder in the village; 200 g back
- **The chest** (the user: "11 firewood, but I could put only 6 in"; then "the fee is only for the bed; I can put what I
  like in the chest"): every click stored one piece and paid the 5 g fee each time, so his gold ran out. Now the fee is
  for a new stack only (the guild's chest elsewhere), and in the Greyspine (the guest house's chest) there is no fee at
  all (`StorageWindow.Fee`). Played: 11 firewood in, one at a time, gold unchanged.
- **A blizzard inside Emberfall** ("in the village the snow falls thick, but a smaller debuff than outside; outside as it
  is"): inside the palisade 40 % of the slowing and of the storm fog (`MountainClimate.VillageShare`): slow 0.80, fog
  0.40 against 0.50 and 1.00 just outside. The falling snow is as thick.
- **200 g added to his save** (asked: "give my money back" for the chest fees and the monster loot he sold before the
  2026-11-18 price change; the game keeps no record of either; he chose 200 g, written into his save once): slot 1's
  `inventory.gold` 33 → 233, nothing else in the file changed; the file before it kept in the scratchpad
  (`save_before_refund.json`). Checked it loads (on a copy in slot 4). His explicit request; the standing rule is still
  never to touch his saves.
- EditMode 368/368.

## 2026-11-18: nothing sells for 0 g; overweight tires by how far over; no lantern at Gerd's
- **Least prices, every chapter** (the user: "I can't be selling items for 0 gold; food is always worth something, even
  from other chapters; even sticks are bought for 0; every item must have some value"): a trader pays 30 % of worth, so 36
  cheap things (sticks, bread, berries, mushrooms, the Pit's rags, buckets, bottles...) sold for 0. `Pricing.MinSell`: 1 g,
  food 2 g; `BuyPrice` never at or under it. Test `EverythingSellsForSomething_FoodForMore_AndNeverBuysAsCheap`.
- **Overweight fatigue** (asked: by the excess): `HeroSurvival.OverweightFatigue` ×(1 + 2 × share over), at most ×3:
  10 % over ×1.2, 25 % ×1.5, 50 % ×2. Was a flat ×1.5. Test `Overweight_TiresByHowFarOver`.
- **The overweight slow in the guest house** (he says it goes away there): measured in play with 101 kg of a 30 kg limit,
  walking outside and inside the hall: 1.80 m/s both (4.5 × 0.40); nothing found yet. Asked him what he sees.
- **Gerd: no lantern** ("take the lantern out of the shop, keep only the miner's hat"): off the list; the oil stays (the
  hat's lamp burns it). `stockVersion` 5.
- EditMode 370/370.

## 2026-11-18: a miner's hat put back into his save
The user: "the miner's hat has no durability, it works like a lantern: run dry it only stops shining; damage didn't wear
it" and then "put the miner's hat back into my save, and full". His slot 1 had no hat at all (not worn, not in the bag
or the chest); how it went is not known (a light is never removed by the wear rules, and an oil lamp run dry stays).
A Miner's Hat, oil full (100), written into an empty bag slot (5) of slot 1, nothing else changed; the file before it
kept in the scratchpad (`save_before_hat/`). Checked on a copy (slot 4): it loads in the bag, worn it is his head lamp.
Asked whether the hat should also wear like the other clothes (time and blows) with its oil kept apart: "keep it as
is" (it wears only by burning oil).
- Then (the user): "the miner's hat works like a lantern, only less oil fits; it doesn't wear at all, the bar shows how
  much oil is in it". Half the storm lantern's: a full hat burns 15 min (`burnSeconds` 900, was 1800); a flask still
  gives a minute (6.7 of its 100). The amount was asked and not answered: half was the proposal.
- And "a flask of oil adds 3 min": `ItemDefinition.secondsPerFlask` (new, 0 = the usual minute; `FlaskSeconds`), used by
  the refill and by the buddy's oil count; the hat 180 s: five flasks fill it. Every other lamp unchanged.
  EditMode 370/370.

## 2026-11-18: the miner's hat's icon; splitting needs an axe; in debt you still sell
- **Miner's hat icon** ("it looks like bones": it had the harbourmaster's cap's): `ch8_icons.py` `g_miner_hat`, a round
  cap with a brim and an oil lamp on the front; `Icons/item_miner_hat.png`, set on the item and in the builder.
- **The chopping block needs an axe in his hands** ("you can't split firewood without an axe in your hands"): refused
  with a word on where to get one; the block no longer "has an axe standing in it". His axe wears at each stroke, as at a
  tree (if it breaks, the log stays whole).
- **In debt** ("if you owe, nobody makes you anything, but you can sell materials to everyone"): already so; played to
  be sure: owing Bram 60 g, Hilde bought a wolf pelt (110 → 132 g) and refused to make anything.
- Seen in play (slot 4, deleted; saves byte-identical): no axe → refused, log kept; felling axe in hand → 6 firewood,
  the axe 1.000 → 0.985.
- EditMode 370/370.

## 2026-11-18: Emberfall's chain of jobs; the crossing quest comes last
The user: take out the quest that is just "go to the end" (Bram's to-do list stays); tasks from the people (logs,
materials from the mine...) for XP and good money, since everything here is dear. Asked: not side quests, "all main, a
chain, one after another"; the last quest (the crossing) "appears when all the main missions are done", its arrow with it.
- `Mountain/EmberfallJobs` (8 main quests `q_ch8_job_1..8`, Collect, each `requires` the one before; builder
  `GreyspineBuilder.Jobs.cs`, talk added to each giver's greeting: "Need a hand with anything?" when the one before is
  turned in, a reminder while it runs, "I've brought it." when it's in the pack, which hands it over and pays):
  Tomas 3 logs 90 g/300 XP; Agna 12 firewood 80/300; Gerd 5 glowstone 110/400; Odran 6 iron ore 120/500; Hilde 4 wolf
  pelts 140/500; Sefa 5 spider silk 120/600; Odran 3 silver ore 150/700; Ilvane 3 blue crystals 180/800.
- **"Over the Greyspine"** (`q_ch8_crossing`): no longer given on arrival; `GreyspineManager.CrossingCheck` gives it once
  Bram's list is done, Wren has the medallion and the eight jobs are turned in (a word says the way is open), and takes it
  out of an older save's log until then. The leading arrow belongs to it, so it too comes then. Ids unchanged.
- Played on a copy of his save (slot 4, deleted; his files byte-identical): the crossing left his log; Tomas's job taken,
  3 logs → complete, handed over: +90 g, logs gone; Agna's then on offer, Gerd's not yet. Test `EmberfallJobsTests`.
- EditMode 371/371.

## 2026-11-18 (evening): clothes don't wear; hunger hurts; "speak with..." between the jobs; pelts at Gerd's
- **Clothes don't wear after all** (the user): `HeroConfig` `clothLifeHours` 0 and `clothHitWear` 0 (no wear from time or
  blows, every chapter). Armour, jewellery, magic gear and tools as before.
- **Hunger hurts, with a cry** ("when hunger takes damage there must be a sound"; asked how, no answer, did the proposal):
  at 0 % satiety `HeroSurvival.StarveTick` takes 2 % of max HP a second through `Damageable.Suffer` (red number, hurt cry),
  "You starved to death." when it empties him. Was an instant death at 0. Every chapter.
- **"Speak with X" before each job** ("after a mission, a mini quest to talk to the next NPC, who gives the next quest, so
  you can follow whom to talk to"): `q_ch8_jobtalk_1..8` (main, a Talk objective, handed in by itself), given by
  `GreyspineManager.JobTalkCheck` (the first once Emberfall is reached, each next when the job before is handed in;
  `EmberfallJobs.TalkDue`), tracked from the start; the gold arrow leads to that person (`JobLead`), and to the giver when a
  job's things are all in the pack. Played on a copy of his save: job 2 handed in → "Speak with Gerd" active and the arrow
  on him → his talk opened → done; job 3 then on offer.
- **Pelts at Gerd's now and then** ("sometimes hard to find the animals you need"): wolf 35 %, ram fleece 30 %, cat 25 %,
  bear 15 % a restock, 1–2 each. `stockVersion` 6.
- **Can't walk after waking from death**: not reproduced on a copy of his 20:16 save: died in the village (loaded the save)
  and outside it (back to the village): both times walking, agent on the mesh, nothing rooting him. Asked for details.
- **Asked: violet crystal on levels 1–2; gas "400 a second"**: shards come from chests on every level (40 %) and from the
  crystal beetles from level 2 (40 %); crystal veins from level 3; the gas mask (Sefa) takes one shard. A gas pocket
  measured 9–13 HP a second on its own (`GasPocket` 13/s poison); the 400 not found yet.
- **Ilvane "missing"**: his day was 09:00–17:00, at home in the tower otherwise (seen at 08:12 inside). Not changed; asked.
- EditMode 371/371.

## 2026-11-18 (night): animals at random places; a fire lasts one sleep; village sounds stay in the village
- **Animals** ("they mustn't spawn in the same places; at random places"): the packs round him were already random; the
  ones at a track trail's end (`TrackTrail`) came to the same den every day. Now each day somewhere else, 10–35 m round it.
- **His own fire** ("I can sleep and sleep by it and it never goes out": two pieces burned 480 s, 13 game hours; asked:
  "one sleep"): `MadeCampfire` sticks 37.5 s, firewood 112.5 s by the game's clock (an hour is 37.5 s): three sticks ≈ 1 h,
  two pieces ≈ 3 h, one piece and two sticks ≈ 2.2 h. The village braziers burn a piece the same (`VillageBrazier`), and
  the guest house's hearth (`BurnFor`).
- **Village sounds outside** ("I heard the doors outside the town"): sounds played at a place were half 2D (heard anywhere).
  `EmberfallPeople.Heard(at, range)`: in the Greyspine only inside the palisade, and within range; used by the villagers'
  doors (`NpcBrain.GoInside`, 22 m anywhere else in the game), the voices through house walls and the guest house's door.
- **His save's clothes put back to full** ("take the clothes' durability off my save", clothes no longer wear): the wool
  cap 43 → 100 and the snow goggles 99.5 → 100 in slot 1, nothing else; the file before kept in the scratchpad
  (`save_before_clothes/`). It was rewritten compact (the same data, no indentation); checked it loads (copy in slot 4).
- EditMode 371/371 (before the wolves below).
- **Wolves hunt by night, within a scent** ("wolves must move actively by night, toward me, but only sense me from a
  certain distance, not start for me from the whole region"): `MountainSpawner` by night sets every live wolf within
  `NightSense` 45 m of him to chase (the pack with it); further off they wait where they are. By day, as before (they
  notice him only at their own short sight range). Packs still come in 34–60 m round him, by night fewer near the
  palisade (1 pack, 40 s apart) and more far out (up to 7, 1.5 s apart). Not tried in play.
- EditMode 371/371 (with the wolves).
- **The mine's gas takes 400 a second** (the user: "the gas must take 400 damage a second"; an earlier "the gas takes 400
  a second" was a wish, not a complaint): `GasPocket.PoisonPerSecond` 400 (was 13), lingering 1 s after he's out of it.
  The gas mask still keeps it out. Not tried in play.
- **Crystal before the gas on level 2** ("a vein or two before the gas on level 2: the gas is deadly, I must have the
  mask by then"): `MineFeatures` puts 2 crystal veins at the wall spots nearest level 2's way in (numbered after the
  level's own, so veins dug in older saves keep their numbers) and keeps the bad air 20 cells (40 m) from the way in.
  Seen in play (slot 4, deleted; saves byte-identical): crystals 12 and 18 m from the stairs, gas at 78 and 218 m, the
  path to both clear of it. They want an iron pick, as every crystal vein.
  EditMode 371/371.
- **Blue crystal kept and light** ("blue crystal can't be dropped, and they're light crystals"; there are only seven, in
  the caves): `item_blue_crystal` is kept like a quest item through Chapter VIII (`ItemDefinition.questChapters` now also
  binds a few non-quest items listed there): no dropping, storing, selling to shops or losing; still used in Ilvane's
  books, his job and his own buying. Weight 0.02 kg (was 0.3).
- EditMode 371/371 (with the blue crystal).
- **Gas from violet crystal** ("digging violet crystals there can be gas traps: gas there for 10 min, the crystal falls
  out and I can pick it up; not the first two on level 2 by the way in"; asked: 1 in 4, ten real minutes): `OreVein` on a
  dug violet crystal vein, 25 %: a `GasPocket` (400 a second, the mask keeps it out) at the vein for 600 s, with a hiss
  and a warning; the shard lies at his feet as always. Never at level 2's two veins by the way in
  (`MineFeatures.IsEarlyCrystal`). Not tried in play; test added.
  EditMode 372/372.
- **The healing book at Gerd's 500 g** ("the skill book should cost 500, not 1000"; in his save it was 4500): Hearthglow's
  worth 200 (was 1800): 500 g at Gerd's at the starting Luck, less with more Luck. It heals 520 HP (more with spell
  power) and burns undead and ghosts within 5 m for 140 holy; 55 mana, 18 s between casts.
- **Hearthglow burns every enemy** ("make it a damage spell, I'll have to fight the boss"; asked: keep the healing, hit
  everyone): `damagesTags` = `SkillEffects.AllCreatures` (every bit set: the holy light hits whatever enemy is within 5 m,
  140 holy × spell power; other holy lights keep their own tags). Still heals 520. Description reworded. Not tried in play.
  EditMode 372/372.
- **The miner's hat throws its light harder on a full fill** ("x3 brighter and 2x the range; as it is now it should shine
  when the fuel is nearly out"): `HeroLight` head lamp: cone and spill range × lerp(1, 2, oil), cone brightness × lerp(1,
  3, oil); at an empty fill as before (and the old gutter below half). Not seen lit in play (the lamp lights in the dark
  and underground; the test hero was out by day).
  EditMode 372/372.

## 2026-11-18 — Chapter VIII: fire-limited sleep, cloak icons, more gas, 2 s mine traps
- **Sleep by a fire is capped by the fire** (`ServiceWindow.sleepCap`): the guest-house bed and the own campfire offer only the hours the fire still has (`GuestHearth.HoursLeft`, `MadeCampfire.HoursLeft`); "until dawn" is refused if dawn is further off than the fire lasts. The hearth no longer burns out at once after a sleep; it burns for its own time.
- **Cloak icons**: `item_fur_cloak` (also on `item_yeti_cloak`) and `item_wool_cloak` drawn in `Blender/tools/ch8_icons.py`; the scarf keeps its own.
- **Gas**: a 7 m pocket (`MineFeatures.StairsGasRadius`) round level 2's stairs down and level 3's stairs up (the mask is a must to reach level 3); `GasPocketsFor(floor) = (floor-1)*3` (was *2); the crystal golem always carries a 5 m pocket (`MineIncident`, gone when it dies).
- **Mine traps** (`Trap.warnSeconds/lingerSeconds`, set for `IsMine` in `DungeonManager.Props`): all hidden, 2 s warning to step off, then the trap holds 3 s more (≈5 s in all) and catches anyone who walks into it (once).
- Tests: `EmberfallJobsTests` gas counts and trap timing.

## 2026-11-19 — Chapter VIII: the guest-house hearth wants a night's wood
- `GuestHearth`: a point is an hour of fire; stick 1, firewood 3, `NightPoints = 9` (nine sticks or three pieces of firewood; was 3 sticks or 2 pieces). `PointsNow` = what was laid less what has burned (an hour's grace).
- The guest bed opens only when the hearth is `LaidForTheNight`; then every sleep length is allowed (no fire cap there). `KeepThrough(h)` keeps the hall warm through the sleep and takes the hours slept off the wood.

## 2026-11-19 — Chapter VIII: trees stay felled, gas mask worn, pause on top
- `FellableTree`: a felled tree is marked in the save (`ch8_felled_<x*10>_<z*10>`) and comes back as a stump only, for good. The decorative logs lying by the stump vanish once the logs are taken out of their pile.
- Gas mask (`item_gas_mask`): now Armor, `EquipSlot.Face`, not travel gear; `GasPocket.MaskOn` counts it only worn on the face (shares the slot with the snow goggles).
- `PauseMenu` canvas order 50 → `PauseOrder = 970` (over maps 300, prompts 400, overlays 950; under loading 980).
- Miner hat "can't take it off": not reproduced (a click on the Helmet slot in the Character window puts it back in the pack); the user confirmed 2026-11-19 it works.

## 2026-11-19 — Dungeon maps show both ends; the mine's miners' crates
- `MapWindow.PlaceIcons`: once a level has any explored cell (`diff.explored.Count > 0`), both its stairs (up/portal and down) are marked, in every dungeon (the user: "always show the start and the end if you've been there"; on Mine 2 the way down sits in gas and wasn't drawn).
- The old mine's chests are **Miner's Crates**: new Blender piece `GK_MinerCrate` (`Blender/tools/gk_crate.py`, preview `Blender/previews/gk_miner_crate.png`), prefab `Art/Resources/Mountain/MinerCrate.prefab` (built in `GreyspineBuilder.MakeWoodPrefabs`), used by `DungeonManager.Props` when `IsMine` (`MinerCratePath`).
- `Loot_c8_mine_chest`: lantern oil 55 %, bread 50 %, cooked meat 30 %, waterskin 50 %, 0–30 g (crystal shards and glowstone no longer in chests). `MineBooks.ChestChance` 10 % → 1/6 (+2 % per 10 Luck); the hearth scroll chance unchanged.
- Checked on a copy of the user's save in slot 4: Mine 2 had three crates (bread, meat, oil, waterskin, gold).

## 2026-11-19 — Map exit only once reached; oil 10; felled trees and dens survive a death
- `MapWindow`: the way in is marked once he has been on a level; the way down only once he has reached it (the user took back "both ends").
- Gerd's lantern oil: always 10 (`stockVersion` 7).
- A Greyspine death rewinds the flags to the moment he left Emberfall; felled trees (`FellableTree.FlagPrefix`) and the day a trail's animal was out (`TrackTrail.DayPrefix`, new, saved per trail) now survive it (`StoryFlags.Starting`). A trail's animal comes once a day even across loads (it came again on every region load: "the bear by the village keeps coming back").
- UI "broken everywhere": at 1920x1080 the Character, Inventory and Pause windows looked right on a copy of the user's save; waiting on a screenshot from the user.

## 2026-11-19 — Shop and crafting text kept inside its boxes
- New `UIFactory.FitInside(text, minSize)`: wraps, truncates and best-fits a line into its rect (UIFactory.Text still overflows by default; only these lines changed).
- `ShopWindow`: the greeting (590 px, shrinks), both tab labels, and the info line (now 630 x 44 at y 404, two lines: a price with the loan hint ran over the gold and out of the window). `StorageWindow` info the same. `EmberfallCraftWindow` info moved up to y 448 (it sat on the window's bottom edge) and fits.
- Checked on a copy of the user's save (slot 4, with two loans): Gerd's shop hovering the 500 g book, Odran's window with a long refusal, Bram's chest window, toasts.

## 2026-11-19 — Two-handers seen on the hero, trousers slot, oil, wolves, sticks, cold ring
- **Two-handed weapons** (`TwoHandPose`): the slant was worked out from `transform.root` (the game's root object, facing the world's +Z), so the weapon leaned the world's way, often up into the hero's big head or behind him. Now from the `Hero` (or the visual's parent for actors). Checked all 10 two-handers on the hero: all show across the body except `item_c12_stroud_hammer`, which has no held model (falls back to a plain stick: Chapter XII follow-up).
- **Legs slot**: `EquipSlot.Legs`, `WornSlot.Legs` (both appended; `Equipment.SlotCount` 11), "Trousers" in the Character window between gloves and boots. New `item_c8_fur_trousers` (cold 0.12, armour 2; furrier: 2 wolf pelts + 2 ram fleece + 30 g), own icon. No worn visual yet.
- **Gas mask**: own icon (`item_gas_mask`, ch8_icons.py); it doesn't stop the blizzard (no `stormProtection`; only goggles).
- **Lantern oil** (shared item): value 12 → 3 (8 g in a shop at 2.5×), weight 0.1 → 0.7 (also Chapter III's 20-flask quest: 14 kg).
- **Wolves**: `MountainSpawner.NightSense` 45 → 150 m.
- **Sticks** (`StickPile`): reappear under another standing tree within 45 m of their first place (and somewhere new on every region load).
- **Cold ring** (`SurvivalHud`): "OK" only at 0 % (was under 15 %), full ring from 99.5 %; frost vignette (`TemperatureVignette.ShowFrom`) from 70 % (was 95 %), fading in from 20 %.
- **Storage window**: the header line fits (it ran out of the window).
- Wet ring in the mine checked: shows (60 %) after a soak.

## 2026-11-19: Stroud's War-Hammer has its held model (Chapter XII; found by the Chapter VIII session)
- `item_c12_stroud_hammer` had no `Resources/HeldWeapons` model, so in the hero's hands it was a plain grey stick.
- `Blender/tools/ch12_stroud_hammer.py` (ch12_props.py's palette and helpers; `Blender/Ch12_StroudHammer.blend`): "a head like an anvil on a steel haft", a black-steel anvil head with a flat striking face, a horn and the Crown's gold mark on both cheeks, langets, a steel haft with a two-handed dark leather grip between gold bands, a crimson cord and a capped butt. The grip is at the origin, up +Z, 1.6 m long. Exported to `Art/Resources/HeldWeapons/item_c12_stroud_hammer.fbx`; preview `Blender/previews/ch12_stroud_hammer.png` (**approved by the user, 2026-11-19**).
- Seen on the hero in play (slot 4 rig on the Title, nothing saved): held across the body by `TwoHandPose`, the head by the left shoulder, from the front and the side. Saves byte-identical, slot 1 active, the Title open, sound unmuted.
- Its icon is still the shared `item_iron_warhammer`.

## 2026-11-19 — Traps back in the old mine (1 s warning, they soak)
- The mine's levels have had **no traps** since they were hand-drawn (`MineFloors.Build` never placed any; the 2026-11-17/18 trap work only fired in other dungeons). The user ("when a trap hits me no wet ring shows"; asked: bring the traps back): `FloorFeatures.PlaceTrapsOnly` (traps alone, off stairs, chests and monsters), called by `MineFloors.AddTraps` from the save's seed on levels 1–4 (none in the golem's level). The config's 2–4 per level, +1 a level deeper, gas from level 3.
- Mine traps stay hidden (plates not drawn); a circle shows; it strikes after `Trap.MineWarning` = 1 s (was 2) and holds `MineLinger` = 4 s (5 s in all), and every hit soaks (`Douse`).
- Checked on a copy of the user's save (slot 4): Mine 1 had 3 traps; standing on one, the circle came, it struck after 1 s, and the wet ring showed 60 %.
- The ring-then-strike the user saw before was the monsters' own attacks (spiders' venom pools, beetles' slams), which don't wet.

## 2026-11-19 — Tower books from the mine's finds, map walk only where drawn, mine packs move, dark slows, snow greys the sky
- **Ilvane's books** no longer want the blue crystal (found only at the chapter's end): Warmth Aura 3 violet shards + 2 glowstone + 2 ectoplasm; Ice Spike 4 violet + 2 glowcap + 2 spirit dust; Frozen Ground 5 violet + 2 glowcap + 3 ectoplasm. The Blue Crystal Staff still wants blue.
- **Craft window**: 600 high; the message line moved under the third row of sell buttons ("Sold 6x Ectoplasm" sat on them).
- **Map walk** (`MapWalk.Known`): in a dungeon a right-click walks only to a drawn cell (or one next to it); the black is refused ("You haven't been there.").
- **Mine packs** (`DungeonManager.PackOffsets`): like the hold's, the packs stand somewhere new each time a mine level is entered (never at the stairs, never in the golem's hall).
- **Dark slows** (new `Mountain.DarkSlow`, in `Hero` speed): in the mine, and on the mountain at night outside Emberfall, with no lit light (torch, or a lamp/hat with oil) and no fire or safe camp near, the hero walks at half pace.
- **Overcast while it snows** (`MountainClimate`): `DayNightLighting.Overcast` eases to 0.6 in light snow and 1 in a blizzard (sun dimmed, sky and ambient greyed), back to clear after; reset when the region goes.
- Tests: EmberfallJobsTests (dark slow, overcast, no blue in the tower's books).

## 2026-11-23 — Gas off the rock, frying sound, two firewood a night, wet ring in the caves, boss bar colours, chart kept through death, the golem's moves
- **Gas**: the deeper levels' pockets go only on cells with open drift 2 cells all round (`MineFeatures.Clear`/`GasClearance`); a dug crystal's gas sits on the walkable ground in front of the vein; the haze's spawn circle 0.55 of the radius (was 0.8). The user: "gas can't be in the wall".
- **Cooking**: new `SfxKind.Sizzle` (synth: a hiss with fat popping, appended), played whenever food is cooked (`HeroRest.CookAll`).
- **Guest-house hearth**: `NightPoints` 9 → 6: two pieces of firewood (or six sticks) warm the hall for any length of sleep.
- **Wetness in the caves under the mine**: `HeroWetness` runs there too (the river soaks), and the HUD shows the ring (`HeroWetness.Active`).
- **Boss bar** (`BossBar.ColourFor`): green while healthy, yellow from half, orange from a quarter, red the last tenth (pulsing).
- **Death in the mountains/mine/caves** no longer rewinds the miner's chart (what was drawn stays).
- **The crystal golem** has moves now (new `Mountain.GolemSkills`, attached by id in `EnemySkillSet.Attach`): a telegraphed crystal slam round itself, shard spikes bursting under the hero from afar; cracked under 60 % (roar, its gas breath spreads ×1.3, a charge across the hall, spikes three at once with one where he's heading); breaking under 25 % (faster, breath ×1.6, a ring of shards after each slam). Checked on a copy of the user's save: it attacks with its moves and the bar shows; without the mask the golem's breath kills in seconds.
- Open question to the user: dying in the caves still rewinds to leaving Emberfall (the golem comes back); not changed.

## 2026-11-23 — Cave water wets, wading, no fires in water
- **Cave pools** (`GreyspineCaves.unity` + `GreyspineBuilder.Caves`): each `WildwoodWater` now covers the whole visible pool (`PoolHalf` 16.5 x 5 m, was 13.6 x 4.35); the waterfall's pool got its own (`LakeHalf` 9.5 x 4). Checked on a copy of the user's save: standing in Pool 1 the wet ring showed 100 %.
- **Wading** (new `Player.HeroWading`, added by `Hero`): in wadeable water the body sinks 0.45 m (by deltas, so other moves of the body still work), a splash on stepping in and out, rings spreading while moving; the wading steps' splash louder (0.22 → 0.42).
- **No campfire in water**: refused if the fire's spot (1.4 m ahead) is in any water, not only when he stands in it.
- **The reported crash** (lighting a fire in the caves after the second golem kill): not reproduced (a fire lit fine on a copy of the save in the caves); nothing in the editor log. A fire placed in the water is now refused.

## 2026-11-23 — Coming down into the caves: into water, cold kept
- `GreyspineCaves.unity` (+ builder): a pool under the hole (`Landing Pool`, `LandingHalf` 9.5 x 5.3, its own FK_MarshPool water and sound); on arriving by the fall (not on a load), `CavesManager` soaks him through, splashes, and says so.
- The user: "before killing the boss my cold was higher; it mustn't restart". Checked on a copy of his save: body at -0.6 in the mine, the golem's death event, the cave-in, the travel to the caves: -0.66 in the caves (kept, and going on cooling). What does reset it is a death out there (the rewind to leaving Emberfall restores the body as it was then); asked the user if that's where he saw it.

## 2026-11-23 — The caves a little colder than the mine's last level
- `MountainWeather.CavesCelsius` = mine level 5 (-11.9 °C) - 2 = -13.9 °C, the same day and night; `CavesManager` sets it through the new `MountainClimate.ForcedCelsius` (cleared when the caves go). The caves' air used to come from the region's altitude (about 0 °C).

## 2026-11-23 — The golem's gifts lie in its body; the cave-in waits
- `MineIncident.Run`: the medallion (if not had), one of the mine's books (`GolemBookGiven`, new flag) and the two heart shards (`ShardsGiven`) go into the golem's own loot with its crystal and ore, not the pack (the user: "a loot window; once the medallion and the rest are taken, the cave-in begins"). The cave-in starts only once the body is emptied (and he has the medallion), then marks both flags.
- Safety: arriving in the caves still hands over the medallion, the book (if `GolemBookGiven` isn't set) and the shards (once), for a save made between the death and the emptying.
- Checked on a copy of the user's save (golem alive again in memory): its body held 3 crystal shards, 3 silver ore, the medallion, a book (Chokedust) and 2 heart shards; 13 s later nothing had happened; after taking all, the cave-in scene began.

## 2026-11-23 — Wetness slower in, faster out by a fire; warm clothes warm quicker
- `MountainWeather.SoakPerSecond` 0.5 → 1/12 (wading soaks him through in about 12 s, was 2 s; a fall into the caves' pool still soaks at once).
- `DryByFirePerSecond` 1/120 → 1/40 (three times faster: dry from soaked in 40 s right by a fire).
- `WarmFaster(protection)` = 1 + 0.5 x protection: the warming by a fire and in mild air goes up to 1.5x in the warmest gear; only when dry (wet, he still doesn't warm).

## 2026-11-24 — Every spell its own icon and effect (Ice Spike first)
The user (via the Game coding session; standing rule in memory `unique-spell-icons-effects`): Chapter VIII's Ice Spike looked exactly like the lightning bolts. Every spell must have its own icon and its own VFX, never reused, not a recolour.
- **Audit** (all 50 SkillDefinitions): 9 groups shared one icon file byte-for-byte (21 spells; the builders copy a stand-in icon when none exists), and many shared a kind's one stock effect (every plain Lance drew `SpellVfx.Bolt`, a lightning bolt; 8 novas the same burst; 3 dashes the blink; 4 drains the shadow thread; Hailstorm drew its hail as lightning bolts; Radiance's pillar was a bolt).
- **Icons**: 21 new glyphs (`Blender/tools/spell_icons_unique.py`, pit_icons spell badge; preview `Blender/previews/spell_icons_unique.png`), installed in `Art/Resources/SkillIcons`: charge, tunnel rush, fold, poison cut, bloodletter, ice spike, crystal lance, shadow lance, hearthglow, mending rain, war cry, hailstorm, ground slam, frozen ground, rockbreaker, smoke, chokedust, soul tether, portal shield, cave-in, warmth aura. A hash check now finds no two spells with the same icon. The user approved the sheet (2026-11-24).
- **Effects**: new `VFX/SpellLooks.cs` (+ `FadeLight`, `MoteFlight`), picked by spell id, hooked into `SkillEffects` (Lance, Nova, Chain, Blink, Meteor, Drain, HolyLight, SunPillar) and `WildSpells` (Hailstorm, Ward). Ice Spike: a flying ice spear (stretched shards, frost motes, mist, light) bursting in a frost ring, splinters and flakes; Frost Lance: ice crystals growing along a ray; Crystal Lance: violet spikes out of the floor; Salt Lance: a salt-grain spray; Shadow Lance: a black smoke spear; novas: ground slam (fiery cracks, dust, chips), smoke bomb, war cry (three shockwaves), frozen ground (rime sheet, ice spikes), chokedust, rockbreaker, lamplight; drains: poison cut, bloodletter, soul tether; dashes: charge (fire streak), tunnel rush (dust and stones); Hearthglow (ember ring); cave-in (falling stones, no burning rock), Drowned Bell (water rings, spray, bell); Corposant (St Elmo's fire); Portal Shield (violet rings); Hailstorm (hailstones); Radiance (a light column). Checked in play (slow motion) in the caves.
- The Chapter VII session had briefly started the same job and overwrote the icon script's preview; restored (it changed nothing under MJ3D/Assets).
- Also (same day): Mending Rain drew its rain as lightning bolts → `SpellLooks.HealingRain` (glowing drops, ripples, a green-gold shimmer); Fold the Air used the stock blink → `SpellLooks.FoldAir` (a violet seam folding shut and opening, swirling air). Every hero spell now has its own effect.
- **Not done (follow-up):** enemy and companion moves still borrow `SpellVfx.Bolt`/`Blink` for things that aren't lightning: `ArmySkills` (mend), `HerSkills` (gold strip), `TravellerSkills` (violet), `VaelorCompanion` (fire), `Throne/KeepBossSkills`, `MorwenBoss`, `BalconyShooter`, and the Chapter IV/XII cutscene bolts; fireball_1 and spiritbolt share the projectile trail code (tinted).

## 2026-11-24 — Chapter VIII caves: pitch black, river water, cave fish; no fishing rods
- **Pitch black (level 6, the caves)**: the caves have no DayNightLighting, so the scene's flat ambient (0.12/0.14/0.2), the faint sun and the sky reflections lit the whole gorge. `CavesManager.Start` now sets ambient black, reflection intensity 0, black fog/background and switches the directional light off; only crystals, glowstone, fires and the hero's own light show the way (`Underground` = 1).
- **"In water" on dry rock**: the cave pools' boxes (33×10 m) reach into the gorge's rock banks (more than half of each box was dry stone, up to 30 m above the surface). New `WildwoodWater.dryAbove` (opt-in, metres): ground higher than surface + that is not water, for `Contains` and `Nearest` (a 1 m wet grid, built lazily from `Terrain.activeTerrain`). Cave pools use `GreyspineBuilder.PoolDryAbove` = 0.3; checked: 0 rock cells counted wet.
- **Water from the pools**: `CavesManager` calls `WaterEdge.Ensure`, so the drop mark leads to the nearest pool and opens drink / fill the waterskin. River pools are labelled "the river".
- **Fish are food**: Blind Cave Fish drop `item_c8_cave_fish_raw` (90 %, was raw meat), which cooks into `item_c8_cave_fish_cooked` (hunger 0.22, like trout). Own icons (pale/white recolour of the herring icons).
- **No fishing rods in Chapter VIII**: off Gerd's stock (`shop_c8_trader`); the Snowfields pond's ice hole and fishing spot removed (the pond stays frozen; builder flag `IceFishing` = false). Old rods in saves still load.
- Not done (asked): the caves' darkness doesn't yet slow the hero without a light by day (`DarkSlow` applies there only at night).

## 2026-11-24 (later) — Level 6 rebuilt: a kilometre of underground river; the lake and falls moved to the Foothills
The user: "level 6 all water, only islets where the crystals are, here and there planks"; "longer, many more monsters";
"the sides a cave with a roof, oval-ish and uneven, not mountains"; "no going round the water by the edges: steep at once";
"blue crystals couldn't be mined; mined, a crystal stops glowing"; "a lake with a waterfall at the start of Chapter VIII:
through the whole cave you come down that waterfall into the pond; not deep; once unlocked you can climb up back into level 6"
(unlocked = fallen into the caves once); "reset me into the cave".
- **`GreyspineBuilder.BuildCaves` rewritten** (`GreyspineBuilder.Caves.cs`): a 1000 m winding river (`CaveX(z)`, width ~18–33 m),
  terrain strip 260 × 1000 m (`Terrain-Greyspine-6`), rock at +60 m outside the walls so the sides rise at once (no navmesh path
  round the water; the spawner can't reach the top). A procedural vaulted rock shell (`CaveWalls_*.asset`, faces inward: the roof
  and near wall are back faces from the camera, so only the far wall shows, rising and curving over), `CaveRock.mat`.
  River surface ribbons (`CaveRiver_*.asset`, the forest pool water), 49 `WildwoodWater` boxes with `dryAbove` 0.3.
  22 islets with 31 mineable blue crystals (`GK_CaveCrystal`, point light; `OreVein` ore Blue Cave Crystal, tier 1, 2 each),
  driftwood (StickPile) on most, plank walks (`GK_CavePlanks`, walkable deck colliders) between two of every three.
  Finds `caves_2`, `caves_3` (ids kept) + new `caves_5`. Spawner: budget 12 (was 6), packs bigger. Path landing → falls 1034 m.
- **Crystals**: `OreVein.persistId` (story flag, stays dug for good) and `dugModel` (`GK_CaveCrystalMined`, dull stumps); dug: light off.
- **Water on planks/islets**: `WildwoodWater.Contains` is false above surface + `dryAbove` (on the planks). `WaterEdge` hides its mark
  while he stands in a `dryAbove` water (it sat on his head the whole way); he drinks from an islet or the planks.
- **Lake + falls moved** from the Snowfields (below Emberfall; deleted there) to the **Foothills**, west of the way near the start
  (`Shape.lake`, a level basin; `LakeFalls` builder): `GK_WaterfallCliff` on the pond's north side, spray, roar, shallow pond
  (wadeable), entry 3 of region 1 (`GreyspineManager`: from the lake → Foothills). Scene patched in place (heights round the lake,
  16 trees/sticks removed, 11 reseated, region 1 navmesh rebaked).
- **Way back in**: `LakeFalls` (Scripts/Mountain) beside the falls → `CavesManager.BackArrival` ("caves_back") at `backIn`, near the
  caves' falls; open once `CavesManager.Reached` ("c8_caves_reached", set on any arrival in the caves) or, for older saves,
  `MineIncident.GolemBookGiven`. Checkpoint saved on coming back in.
- New Blender kit `Blender/tools/gk_cave.py`: GK_CavePlanks, GK_CaveCrystal, GK_CaveCrystalMined, GK_WaterfallCliff (preview
  `Blender/previews/forestkit_cave.png`); colours in `greyspine_kit.py` GK_SPEC; `CaveCrystal` glow in `GreyspineKitSetup`.
- Tested in play: landing, islets/planks, mining (flag, dull model, light off, loot pile), falls → Foothills pond, climb back in.
  The user's slot 1 was moved into the caves at the landing (backup in the session scratchpad, savebak_1124c).
- Note: with 12 blind creatures at once the river is dangerous (a test hero went down fast); tune if the user finds it too much.

## 2026-11-24 (evening) — Caves at -10 °C, warming crystal auras, campfire opens on an exact click only
- **Caves -10 °C** (the user: "make the cave -10"): `MountainWeather.CavesCelsius` is now a constant -10 (was the golem's level -2 = -14);
  `CavesColderThanMine` removed; the EmberfallJobs test checks -10.
- **Blue crystals warm** ("an aura that warms more than a campfire"; "mined, the aura is gone"; "the aura should be visible"):
  new `CrystalAura` (Scripts/Mountain) on every cave crystal, with a `WarmthSource` of `power` 1.6 over 5 m (`isFire` false, so a
  campfire can still be lit beside it). `WarmthSource.Heat` now multiplies by `power`; `MountainWeather.ColdStep` warms by the heat
  over 1 too, `WetStep` dries by it. Seen: motes drifting up, a soft glow on the ground and rings swelling to its edge.
  `OreVein.ShowDug` → `CrystalAura.GoOut()` (warmth off, the glow fades). Builder and the caves scene both have it (31 crystals).
- **Campfire window only on a click on the fire** ("otherwise it's very hard to stand close to the fire"): `CursorPick`'s near-miss
  sphere cast skips `MadeCampfire` and `WildwoodCampfire`; only an exact ray hit picks them.
- Tested in play (slot 4): -10 °C, heat 1.14 beside a crystal, aura visible; a click 0.9 m beside the fire no longer picks it.

## 2026-11-24 (night) — Stuck in the falls' pond fixed; the caves' water mark clicks only on the drop
- **Couldn't leave the pond under the falls** (the user's save stood in it): the cliff's rock collider was set 2.6 m *in front* of
  `GK_WaterfallCliff` (its front is +Z), over the pond, and the navmesh round the arrival spot was cut off. Now behind the face
  (`LakeFalls` builder: center z -2.6); scene patched, region 1 navmesh rebaked. Checked: the user's spot, entry 3 and the climb
  point all path out to the way; walked out in play.
- **Caves' water mark too easy to hit** ("if I light a fire I can't click on it"): `WaterEdge.ExactOnly` (a `dryAbove` water):
  its collider is just the drop (0.4 × its size, at the drop) and `CursorPick` gives it no near misses. Checked: a fire lit right
  beside the mark is picked by a click on it.

## 2026-11-24 (late) — Emberfall: no animals inside, people where their hour says after a sleep, a full bag said plainly
- **"Can't craft at the mage: am I in debt?"** No debt (`ch8_debt_loans` 0) and every material there: the bag was full (24/24),
  and "No room in your bags." showed only in the window's own small line. Now also a warning on the screen (sell, or the guest
  house chest), and the fee line says "Your bags are full" in red before he tries (`EmberfallCraftWindow`).
- **Animals never come into Emberfall**: `MountainSpawner.KeepOut` each frame: any of its animals inside `safeRadius` (palisade + 6 m)
  gets a home 14 m outside and turns back (`EnemyAI.GoBackHome`, new); wolves no longer scent him by night while he's inside.
  Tested: two wolves set down in the square walked out past 45 m in 8 s.
- **After a night slept through, nobody walks to bed at dawn**: `NpcBrain` notices the clock jumping more than `JumpMinutes` (45)
  between two looks and puts everyone where their hour says at once (`Arrive`: their spot, indoors, in bed or up), also those
  still on the way to the same spot, and wakes the sleepers straight up. All chapters' townsfolk. Tested: 21:30 → 08:00, all nine
  of Emberfall's people at their morning spots.

## 2026-11-24 (later still) — Quiet nights, Bram's list ticks only what you hold, no firewood on it, Vaelor's map icon
- **No voices from people gone to bed** ("people make no sound at night till 6 once they're asleep: I hear laughing"):
  `HomeLife.Heard` is silent from `AsleepFrom` 20:00 (everyone's home hour in Emberfall is 20–22; the tower's mage, home from 17,
  still talks till 20) to 06:00; `PeopleSounds` never picks someone indoors or asleep. Test updated (22:00 silent, 18:00 heard).
- **Bram's list (q_ch8_manifest)**: a line is ticked only while the thing is carried or worn; sold or dropped, the line opens
  again (`QuestLog.OnKeyCleared`, new; the flag is cleared), and the list is done only when all of it is held at once.
  Tested: a rope ticked, taken away → open again within the 2 s check.
- **Firewood off the list**: the objective, the quest text and Bram's line about "a dozen pieces" removed (builder and assets);
  old saves' counts still load (it was the last line).
- **Vaelor's Map** had the medallion's (captain's compass) icon: its own magic map icon (`ch8_icons.py g_vaelor_map`: a rolled sheet,
  peaks, a dotted route, a rune circle, sparks), tinted violet.

## 2026-11-24 (night, later) — The yeti's lair; Yeti-Fur Trousers
- **The yeti always in its lair** ("make it always be there; the NPC who makes clothes can say it's in region 4; dead, back after
  5 days"; "the first kill drops enough fur for the yeti item"): new `YetiLair` (Scripts/Mountain) on the High Crossing, between the
  two ice walls, 16 m off the way at z 0 (`GreyspineBuilder.YetiLairIn`: snow boulders round a hollow). One yeti, spawned when
  he's not within 40 m (or as the region opens); killed → `ch8_yeti_killed_day`, back `RespawnDays` 5 later. The first body is
  topped up to `FirstFur` 4 Yeti Fur (`ch8_yeti_first_kill`). Taken out of region 4's random packs (scene and builder).
  Tested: present on arrival, reachable from the way past the first wall (17–70 m), killed → 4 furs, none on day +4, back on day +5.
- **Hilde says where**: her talk has "Where would I find a yeti?" (`GreyspineBuilder.Crafter` takes an extra question;
  `dlg_c8_furrier` rebuilt).
- **Yeti-Fur Cloak → Yeti-Fur Trousers** ("it's like trousers: change the icon and the name"): same id `item_yeti_cloak` (saves),
  now the Legs slot, cold 0.2 (fur trousers 0.12), armour 4, its own icon (`ch8_icons.py g_yeti_trousers`: shaggy locks, a ragged
  fringe at the cuffs). Hilde's recipe renamed; it no longer stands in for the fur cloak on Bram's list ("A fur cloak (Hilde)").
  A save with the old cloak worn on the chest puts it on the legs when loaded.

## 2026-11-24 (night, last) — A yeti kill counts only once carried home
- The user: "if I kill it but die on the way, what was killed must come back, here the yeti". The Greyspine death rewind goes back
  to the snapshot taken leaving Emberfall, but a snapshot taken after a kill (the user's save: killed day 140, the home snapshot
  of day 141 already had it) kept the yeti dead. Now `YetiLair` sets `ch8_yeti_kill_pending` (1 first kill, 2 later) with the
  kill; it's cleared only when he's inside Emberfall alive (`GreyspineManager.HomeCheckpoint` → `YetiLair.KillCarriedHome`).
  Any Greyspine/mine/caves death (both the rewind and the "carried in" branch) calls `YetiLair.UndoUnsafeKill`: the kill day
  (and, for the first, the first-kill flag with its full body of fur) is undone, so the yeti stands in its lair again.
- Tested (slot 4): kill → die → killed 0, pending 0, first-kill unset; kill → walk into the square → pending 0, kill kept.
- The user's own save still has the old kill (day 140, no pending): the yeti is back on day 145 unless the save is changed.
- (same evening) On the user's yes, the user's slot 1 save had `ch8_yeti_killed_day#140` taken out (flags and the home snapshot;
  `ch8_yeti_first_kill` kept, the 6 furs already in hand stay). Checked through a slot 4 copy: loads, the yeti stands in its lair.
  Backup in the session scratchpad (savebak_1124k).

## 2026-11-24 (end) — No more wool cap and cloak; old wool becomes fur
- The user: "only the fur hat and cloak remain; the wool cap and cloak don't exist; where I have wool, make it fur; keep the
  fur hat and cloak as they were to get". Gerd no longer stocks them (`shop_c8_trader`, builder). The item ids stay in the
  database; `GameStateMapper.Retired` maps `item_wool_cap` → `item_fur_hat`, `item_wool_cloak` → `item_fur_cloak` for every
  saved item (bag, worn, storage, piles, the home snapshot…); a shop's saved stock just drops them. Fur stays Hilde's to make.
  (`item_wool_wrap`, Chapter II's, is another item: untouched.) Test added in EmberfallJobsTests.
- Checked with a slot 4 copy of the user's save: the hero's wool cap and cloak load as the Fur Hat and Fur Cloak.

## 2026-11-25 — Crampons made on the fur boots; the climb up to the High Crossing
(Asked through the Game coding session.)
- **Crampons need the winter boots, and are one item with them**: Odran's recipe now takes the Fur Boots too
  (+ 3 iron ore, a heart-crystal shard, Vaelor's climbing irons, 45 g) and gives **Fur Boots with Crampons** (id kept:
  `item_crampons`): worn on the feet (Boots), cold 0.12 like the fur boots, armour 2.5, no longer bag gear. The craft window
  counts and takes what he's wearing too (bag first) and, if the boots came off his feet, puts the new ones straight back on
  (`EmberfallCraftWindow.Have/Take`). Bram's list: "Crampons on your fur boots (Odran: …)", and the crampon boots also tick
  "Fur boots". Ice still only needs them carried or worn.
  Own icon (`ch8_icons.py g_crampon_boots`) and worn model (`worn_gear.py`: the fur boots + a steel frame, spikes under the
  sole and at the toe, two straps; `worn_gear_items.json`; `Art/Resources/Worn/item_crampons.fbx`).
- **Climbing up into region 4**: `GreyspineManager.Change` plays the climbing move (`CutsceneMoves.ClimbUp`, Mixamo) for 2.4 s
  with scraping sounds before the fade, then 1.6 s over the edge on to the crossing, then "Stand" (`ClimbsInto`: only going up
  into the Crossing). Tested: climbing state on both legs, back on his feet with control after.
- Tested with a slot 4 copy: wearing fur boots → made → wearing "Fur Boots with Crampons", no fur boots left over.
- Art: `Blender/previews/ch8_icons/item_crampons.png`, `Blender/previews/worn_item_crampons.png` — approved by the user (2026-11-25).

## 2026-11-25: the Pit's music by zone (backlog 2, was 62; Chapter VI session, the user let it pick)
- Six CC0 tracks from `Docs/Ashvale/MusicCandidates/`, chosen by measured brightness (spectral centroid) and feel,
  loudness-matched to the game's music (-19 LUFS; the Bottom -23), import `normalize` off so the match holds:
  - floor 0 (the guards): *Cage of the Cryptid* (Joth) → `Music/PitFloor0`
  - Ledge 1–12: *Dungeon Ambience* (yd) → `Music/PitLedge`
  - Drip 13–32: *Dark Cavern Ambient*, loop (Paul Wortmann) → `Music/PitDrip`
  - Rot 33–56: *The Surreal Truth* (Joth) → `Music/PitRot`
  - Hungry 57–80: *The Depths of Hell* (Joth) → `Music/PitHungry`
  - below 80: *Searching* (OGA node 10684) → `Music/PitBelow`
- New MusicKinds appended: `PitFloor0, PitLedge, PitDrip, PitRot, PitHungry, PitBelow`; `AudioDirector.PitMusic`
  picks by the floor in view (`PitWorld.Zone`); the escape keeps `PitEscape`; the Pit title backdrop keeps `Pit`.
  Synth fallbacks map to the old Pit/PitBottom scores. Test `Music_OneTrackPerZone_DarkerTheDeeper`.
- The design's zones are 5 counting the Bottom, so with floor 0 that makes 6 tracks, not 7.
- Not picked: *Loopable Dungeon Ambience* (already the Pit's ambience bed), *Infestation…* and *Final Captain's Log*
  (bright sci-fi), *Horror Cliche* (spare). **The user listened and kept all six (2026-11-25)**; job removed from the
  backlog, the rest renumbered; the candidates folder deleted.

## 2026-11-25: the interiors audit's renders approved (backlog 3)
- Review page `Docs/Ashvale/Sheets/interiors_audit.html` (its in-game shots in `Sheets/interiors_audit/`). The user
  approved all 10 items as they are ("Approve all"):
  - Chapter I: `av_own_counters`, `av_own_room`, `av_own_small`, `av_own_arms`;
  - Chapter III: `sr_own_stone`, `sr_own_hall`;
  - Chapter V: `vi_catacombs_own`;
  - the Crown Council Hall: `ck_hall_furniture`, `ck_hall_walls`;
  - Chapter IX: `av_ruin_debris`.
- Not shown, because nothing uses them any more: Emberfall's GK_Cabin* (the guest house of 2026-11-17 replaced the
  cabin).
- The work handed to Chapters IV, X, XI and XII was done and approved on 2026-11-09. Still open: Chapter 0
  (Homestead), with 4 Kenney chests and 176 primitive cubes not yet sorted; waiting for the user.

## 2026-11-25: Chapter 0's own chest (interiors audit, backlog 3)
- The user: "Yes, do Chapter 0". Checked Homestead.unity in the editor: of its primitives, only flat surfaces are
  drawn (Ground/Grass plane, Yard Path, Road x3, the pond's shore and water). Every other cube is a collider or a
  hidden stand-in under a Blender prop (HomesteadDressing, PrimitiveRemesh's HS_* pieces). Kept as is, like the
  other chapters' ground surfaces.
- The one borrowed interior piece was Grandmother's chest in the cellar (Kenney chest from `Dungeon.KitProps`).
  New `Blender/tools/hs_gran_chest.py` → `Art/Props/Homestead/HS_GranChest.fbx` (Blender/Homestead_Chest.blend):
  an old painted dowry chest, faded green-blue boards, folk flowers, domed lid, iron straps and corners, a lock
  plate with a brass keyhole, side handles, worn feet. Its colours are in `HomesteadDressing.Palette` (HS_Chest*).
- `HomesteadBuilder`: the cellar chest loads HS_GranChest (scale 0.85, faces the ladder; the Kenney chest and the
  box are fallbacks). The saved scene: the chest object keeps its HomesteadThing ("chest") and its collider (resized
  to the model, 0.97 x 0.85 x 0.64); the Kenney model is kept switched off as EditorOnly, the new one is
  "Model [own]".
- Outdoors Homestead still uses Kenney nature (trees, fence_simple, bushes, rocks, logs); that was never part of
  the interiors audit.
- Not play-tested (the interaction is unchanged: same object, id and range).
- **Approved by the user** ("Approve", 2026-11-25). With that, backlog job 3 (the interiors' batch approval, was 1) is
  done and off the backlog; the open jobs were numbered again (3–13, was 4–14).


## 2026-11-25: Choose your hero from 10 (backlog 1, was 74)
The user's decisions (2026-11-25): 5 men and 5 women; today's hero is man #1; all ten on today's hero's own body
(the KayKit Rogue body on the shared V rig), so every move, cutscene and the 62 worn-gear models fit them unchanged;
the player types the name; one New Game screen; pronouns follow the hero's sex in all text, the romance line stays;
each hero has a synth voice of their own now (real voices at the voice-over stage).
- **Models** (`Blender/tools/heroes.py`, approved by the user from `Blender/previews/heroes_{34,face,back}.png`):
  hero_02–hero_10 = V_hero re-coloured cell by cell (hair, skin, coat, leather, trousers of the 8×8 palette) plus hair
  and beard pieces on the head bone. Men: 2 black hair + short beard, 3 blond + moustache, 4 curls + full beard,
  5 red hair + red beard. Women (lashes): 6 black braid, 7 blonde ponytail, 8 auburn bun + freckles, 9 curls,
  10 silver long hair. Exported to `Art/Chapter5/V_hero_NN.fbx` + `Textures/vm_hero_NN.png`; prefabs
  `Resources/Visuals/V5_hero_NN` by **Ashvale › Build the ten heroes (choose your hero)**
  (`VellmarkVisualsBuilder.Heroes`; hair colours in its accessory table). Portraits `Art/Resources/HeroPortraits/hero_NN.png`
  (`portraits()` in the tool).
- **How a look goes on** (`Player/HeroLooks`): the hero's body (V5_hero) is re-skinned, not swapped: its renderers take
  the look prefab's materials and the look's pieces (`A_hero_NN_*`) are copied onto the same bones. Nothing that holds
  the animator or bones changes. Crown pieces ("hairtop", the curls) hide under a hat or helmet
  (`WornGearVisuals.Dress` → `HeroLooks.HatOn`). Used by the in-game hero (`GameSession.SetHeroLook` /
  `DressHeroLook`, which re-caches the hit flash), every StoryScene hero actor, the Opening (not Corwin), the party
  body (Chapter XI), the title's finished-game couple and the New Game preview.
- **Save**: `SaveData.heroLook` (int; 0 in old saves = the hero as he always was). Nothing renamed.
  `GameSession.BeginNewGame(name, look)`; the old one-argument call starts look 0.
- **Pronouns** (`World/HeroPronouns`, filled inside `HeroEpithet.Fill`, so everywhere {name}/{epithet} are filled):
  `{he} {him} {his} {hers} {himself}`, a capital gives a capital (`{He}`), all capitals shout (`{HIM}`), and the
  nouns `{man} {men} {lad} {lads} {boy} {son} {sir} {brother} {mister} {fellow} {king} {lord} {husband} {father}
  {nephew} {grandson} {gentleman}`. **Rule for every session from now on: lines about the hero use the tokens.**
  New fills: toasts (`Toasts.OnMessage`), the quest window, the gallery notes. Converted about 80 lines across the
  chapters' cutscenes, toasts, the Wildwood hunters, dialogue assets with their builders (`dlg_fennick`,
  `dlg_keeper`, `dlg_pit_corvin`, `dlg_ch7_thief`, `dlg_ch7_maren`, `dlg_c10_kip`, `q_ch7_post`). Reports per slice in
  the shared notes folder (pronouns-*.md). Left as they are (generic sayings): Emberfall's "you want to know a man…",
  Stroud's "better men than you", Kael's comedian line, Vaelor's "farm boys".
- **Voices** (`Audio/VoiceAccent`): accents `HeroBase` (11) … 20, one shape per look; look 0 is exactly the old
  Ashvale voice; the women's are higher (f0 190–240). `ForSpeaker` gives the hero `VoiceAccent.Hero()`.
- **Title**: New Game shows ◀ MAN 1 / 5 ▶ (arrows, A/D, or the buttons) over the name box; the chosen body turns beside
  the panel (`UI/HeroPreview`, its own camera on layer 31 into a RenderTexture). Continue's save line and every save
  slot show the save's hero portrait.
- **Cutscene Gallery**: starts with the hero of the save the title follows; a Hero ◀ ▶ row with the portrait on the
  chapters page changes it.
- Tests: `HeroChoiceTests` (7).

## 2026-11-25: release build and shader warm-up check (Publishment, backlog job "Shader warm-up")
- **Release build** (`Ashvale/Build/Windows Release`): **31 scenes, 1,477 MB, 13.5 min**, no build errors. Built
  with every session out of the editor; Chapter IX's Westlands and AshvaleRuins were rebuilt *after* it, so the build
  has their older versions. Shader warnings only from Unity packages (URP FallbackLoading, Recorder, probe volumes).
- **Launched with no flags** up to the title (no clicks), then the process was killed (nothing saved on quit):
  Direct3D 11.0 (D3D12 refused by Unity's device filter on the Intel UHD 630), `Player.log` 35 lines with **no
  errors, no "incompatible keyword space", no shader or variant messages**; only "[Steam] Not running through Steam".
  The boot warm-up of `ShaderWarmup.shadervariants` raised nothing.
- **Picture:** the title (Chapter IX backdrop, the dusk HDRI sky through `Ashvale Sky.mat`) has no pink or missing
  materials. The Windows Magnifier was running in inverted-colour mode again, so the screenshot came out as a
  negative; inverted back it is correct (gold title, green trees, orange sky).
- Saves: slots 1 and `.bak`, `seen_cutscenes.json` and the slot pref (1) byte-identical before and after.
  `ashvale_save_4.json` (present at 08:16) was Chapter VIII's play-test copy of slot 1, made at 08:13 and removed
  by its test's `SaveSystem.Delete(4)`; never a user slot, not restored.
- **Left:** re-run *Ashvale › Shader Warm-up › Save Tracked Variants* after long editor play-throughs (still in the
  backlog). `Builds/Windows/Ashvale_BurstDebugInformation_DoNotShip` must not go to Steam.

## 2026-11-25: Chapter IX: the user's six notes (edges, stars, the arrival, beds, her shops, the map)
- **Region edges** (`WildwoodBuilder.Westlands.WestBelt`): each Westlands region has a 110 m belt past its edge: a
  ground ring rising into hills of up to 30 m (`Westlands-Belt-<n>.asset`), with trees on it. There are no colliders;
  the edge walls still keep him in. Along the Long River a valley is left open and the water runs on into it. No more
  black at the edge.
- **Stars at a crossing** (`RegionExit.StarsRefuse(stars, ch7, ninthRoad)`): on the two roads to Ashvale (regions
  1–2), no crossing with any star, with the message "You can't go on while they're searching for you (the stars)…".
  The flight (3–5) is as before: only a close chase blocks.
- **The arrival** (`AshvaleRuins`, `HomecomingBuilder.RuinsHer.cs`): the south gate is broken open (its leaf is gone),
  with a burnt beam and rubble beside it. A 22 m stretch of walkable road lies outside it, with invisible edges; the old
  gate doorway now stands at the road's end ("Nothing back that way now…"). He arrives on that road (`ch9_from_road` at
  24, -58). `ch9_reached_ashvale` and the arrival cutscene come only when he walks north past the gate line. A save
  made outside the gate still has the arrival to come.
- **Beds** (`WildwoodBuilder.SolidBed`): the hut bed (`FK_HutBed`) has a wall box sized from its mesh, in the hut
  builder that Chapter IX and Chapter VII share, and in the eel-catcher's hut. Westlands is rebuilt; Chapter VII's
  scenes get it on their next rebuild (that session was told). Ruined Ashvale has no beds.
- **Her, the only shopkeeper** (`Homecoming/HerErrands`, `Homecoming/KeptCounter`,
  `HomecomingBuilder.Shops.cs`, menu "Ashvale/Chapter 9/Build her shops and her day (data)"):
  - Until they meet she stands on the road inside the gate (`c9_her_road`). The meeting plays there; the betrayal
    keeps the Hollow's mouth (`AshvaleRuins.hollowSpot`).
  - After the meeting she keeps her own day: the square, the well, the guild and the road (6:30); a meal at the inn
    (12:00); about again (13:30); the Hollow's mouth (18:30); asleep on a bedroll (`HB_Bedroll`) in the inn (21:30).
  - The alchemist's and the smithy's counters are `KeptCounter`s: locked, with a message, unless she stands behind
    them. Her talk adds "I need to buy a few things" → the alchemist's or the smithy. She walks there and he goes
    with her. The shop opens when he reaches the counter, under her name. When he walks off (14 m for 4 s), or leaves
    it shut for 90 s, she goes back to her day.
  - New shops (new ids): `shop_c9_alchemist_elin/_lira` (potions, regen, stamina, **the Hollow map**, and sometimes
    the Rootheart Staff and the Rootweave Robe) and `shop_c9_smith_elin/_lira` (the 80–90 weapons and the Deepguard
    set, torches, repairs).
- **The map**: the Hollow map (`item_hollow_map`) is sold only at her alchemist's counter. Before this it was only on
  Chapter I's trader shelf, which is under the fallen General Trader.
- **Checked in play** (slot 4, then deleted; the user's saves byte-identical; the editor muted, then unmuted):
  - he arrives outside the gate, and the arrival plays as he walks through;
  - the meeting plays on the road, and after it she goes to the inn at noon;
  - the smithy: she walks behind the counter, and the shop opens with Lira's name;
  - walking off sends her back to her day, and at night she sleeps on the bedroll;
  - the Westlands edges show ground and trees;
  - a star keeps him in region 1 at the exit.
  - Not watched: the alchemist in play (data checked); the new message itself on screen.
- **Roads past the edge** (the user, same day): every road that leaves a region runs on through the belt to its far
  side ("Road On"), down a flat valley of its own (the hills fall away within 22 m of it, no trees on it). 8 roads.
  Seen in play: region 1's road runs on north past the edge.
- EditMode **384/384** (new: `HomecomingTests.Roads_StarsShutTheWay_…`). The Title scene is open.

## 2026-11-25 — A health bar over every monster (backlog session)
The user: "there must be a health bar above every monster in the whole game"; bosses keep their boss bar too. Asked and
answered: **always when near** (calm or fighting, also those fighting an ally), and **as today** (name, red bar with
"cur / max", the yellow wind-up mark), the same for every monster.
- `UI/EnemyHealthBars` (on GameRoot, so every chapter): every living `EnemyAI` within 28 m gets the bar, no longer only
  one chasing the hero. Left out: `Peaceful` ones (Old Corvin Ash, Chapter VII's travellers) and friendly bodies. A calm
  one behind a wall gets none (a Wall-layer line from the hero, cached 0.25 s per monster); one after the hero always
  shows. Night: only within the hero's light, as before. Cutscenes hide the HUD canvas and the bars with it. Wild
  animals (deer, boar) are EnemyAI and get bars too.
- Monsters that aren't an EnemyAI join through `EnemyHealthBars.Track(body, name, barAt, shown)`: the sandworm (over its
  head while it is out of the sand; the boss bar stays), the siege's sand mounds, the kraken's mortal arms (their own
  red world-space bar is gone; shown while risen in the fight) and the Spider Queen's egg sacs. The Chaplain (Chapter
  IV, five holy bombs, no Damageable) through `TrackScripted`: his bar shows the bombs he can still take ("3 / 5").
- **Bug found and fixed:** `EnemyAI.Visible` looked at the first MeshRenderer, which for creature-model enemies is the
  graybox body EnemyFactory switches off, so the Giant Rat (and others like it) read as hidden: no bar even when it
  attacked, and the Chapter IV ship escape and the voyage crew skipped them too. It now counts any of the body's
  renderers (not the wind-up ring, effects or name plates, which stay on when a house hides its other floors).
- Test `EnemyHealthBarTests`: GameRoot carries the bars; every script that puts something on the Enemy layer by hand
  also calls `EnemyHealthBars.Track` (so a new hand-made monster can't be forgotten); tracked ones drop out when
  destroyed or untracked. EditMode 384/384.
- Play-tested (slot 4, muted, the user's saves read-only and byte-identical after): dungeon top floor, 7 monsters near
  the hero all with bars (4 Giant Rats attacking, 2 Skeleton Warriors and a Skeleton Archer calm at 13–19 m), and an
  egg sac spawned beside him showed "110 / 150 Egg Sac". Not seen in play: the sandworm, the mounds, the kraken and the
  Chaplain (the first three use the egg sac's `Track` path; the Chaplain's `TrackScripted` is only covered by the
  test).
- Files: `UI/EnemyHealthBars.cs`, `AI/EnemyAI.cs`, `Desert/Sandworm.cs`, `Desert/SandMound.cs`, `Voyage/Kraken.cs`,
  `Dungeon/BossArena.cs`, `Ghost/GreatGhost.cs`, `Tests/EditMode/EnemyHealthBarTests.cs`.

## 2026-11-26: Chapter IX: water from the wells; the old maps gone
- **Wells** (the user: "from the well I should be able to fill water and drink"): Ashvale's well in the square and
  the three farm wells on the roads each have a water point (`WildwoodBuilder.WellWater`): the fountain's window
  titled "The Well", with Drink and Fill your waterskin. It is a `ServicePoint` with the new `label` field
  (`ServicePoint.WellLabel`), which is passed on in `ServiceRequestedEvent.label`. Both scenes are rebuilt. Only
  `item_refill_waterskin` can be filled; the plain `item_waterskin` is a drink.
- **Old maps** (the user: "the old maps must go"): `ChapterItems` now counts chapters up to XII (it stopped at V) and
  owns the later maps: `item_vellmark_map` (V), `item_nyx_map` (VII), and `item_greyspine_map`,
  `item_bram_mountain_map`, `item_mine_chart` and `item_vaelor_map` (VIII). `Version` 3, so a save already in Chapter
  IX (or later) is cleaned once on load. This applies to every chapter from VI on: each one drops the earlier
  chapters' listed items.
- Checked in play (slot 4, then deleted; the user's saves, newer since yesterday, backed up again and byte-identical):
  - four old maps were gone on arrival in ruined Ashvale, and the waterskin stayed;
  - the well opens "The Well", and an empty refillable waterskin filled.
- New test `HomecomingTests.OldMaps_GoByChapterNine_TheirOwnChapterKeepsThem`.
- EditMode **385/385**. The Title scene is open.

## 2026-11-26 (later): Chapter IX: the lost cave key, the flint, selling to her
- **The cave key vanished** (the user: "I took a cave key somewhere, it vanished from the inventory, now I can't pass the
  gate"). The cause was the morning's purge (`ChapterItems` v3): it counted Chapter IX and removed Chapter I's
  `item_dungeon_key`, which the Hollow's floor gates use again in IX.
  - `ChapterItems.AlsoIn`: `item_dungeon_key` and `item_hollow_map` are kept in Chapter IX and go in X.
  - `DungeonManager.ReturnLostKeys` (Chapter IX's Hollow): a floor key he took, whose gate is still shut and which is
    in neither his pack nor the storage, lies where he found it again, with a message. Vault keys are skipped.
  - Checked in play: on floor 1 the key was marked taken but not carried; re-entering the floor put it back.
- **The flint can be sold** (the user): `ItemDefinition.IsBoundQuestItem` read `GameSession.Chapter`, which only counts
  to III, so the flint (bound through VIII) and the other chapter-bound story items were bound for good. It now uses
  `ChapterItems.Current` (chapters up to XII). Checked: in IX the flint is free and her counters buy it.
- **She buys everything** (the user: "I must be able to sell all items to Elin"): both of her shops buy any category
  (`buys` empty); bound story items still can't be sold.
- **Torches**: the alchemist's counter sells them too (the smithy already did). `stockVersion` 1, so shelves rolled
  before are rolled again.
- The user's own save (in IX, down the Hollow, already purged) gets its key back the next time he enters that floor.
- EditMode **385/385**; the user's saves byte-identical (backed up again: changed at 12:02). The Title scene is open.

## 2026-11-26 (afternoon): Chapter IX: thirst in the Hollow, the keys on every floor, many torches
- **Thirst kept in the Hollow** (the user: "in the cave the water need disappears"). Ruined Ashvale turns
  `HeroDesertNeeds.ThirstOnly` on, and Chapter IX's Hollow didn't. `DungeonManager` now turns it on in the Hollow when
  `Ninth`, and off on leaving. Checked on floors 1–4: the need stays on.
- **Keys checked on every floor** (slot 4, a fresh Hollow):
  - floor 1: only a vault door (`vault:1:0`); its key lay on floor 2, was carried up, and opened it (the key was spent);
  - floor 3: nothing locked;
  - floor 4: the floor key was taken and opened its gate.
  - Layouts are per game, so the user's floors differ, but every key and gate goes through the same code.
- **Torches** (the user: "Elin must sell many torches, not one at a time"): an `always` shelf entry puts one stack on
  the shelf, and a torch's stack is 1, so both shelves showed a single torch. Her torch entries are now ordinary
  entries with chance 1, 12–18 each, every torch in its own slot. `stockVersion` 3. Rolled: 13–17 torches per shelf,
  and the map is still on the alchemist's.
- Not changed: other shops' `always` entries of items that don't stack still show one (not Chapter IX's).
- EditMode **385/385**; the user's saves byte-identical (backed up again: changed at 12:33). The Title scene is open.

## 2026-11-26 (later): Chapter IX: Vaelor climbs up through the Hollow with you (the user)
- Before this, after his talk on floor 5 ("Lead the way — I'm right behind you") Vaelor stayed there, and was at the
  hero's side again only in Ashvale.
- `TravellerFight.WalksUp` (talked to him, and no betrayal yet):
  - On floor 5 the fight's Vaelor gets `VaelorCompanion` once the talk is closed. He follows, fights with fire bolts
    and geysers, and can't die (as in the assault).
  - On floors 1–4 `DungeonManager` brings him out beside the hero on every floor entered
    (`VaelorCompanion.Join(…, ownParent: true)`: a fresh one under the new floor's props, since the old floor's are
    destroyed only at the frame's end).
- Checked in play (slot 4, then deleted; the user's saves, changed at 14:40, backed up again and byte-identical):
  - floor 1: Vaelor beside the hero on arrival;
  - floor 2: one Vaelor, following;
  - floor 5: one Vaelor, following after the talk.
- EditMode **385/385**. The Title scene is open.

## 2026-11-26 (evening): health bars in the dark, Vaelor's fold, the flight's hunt, the way-on arrow, no looting mid-fight
- **Health bars in the dark** (the user; the scope he chose: every dark place, every chapter): `NightNames` counts
  underground as night at every hour (any `DungeonManager` scene and the caves). Monster bars and name plates show
  only within the light's reach (a little beyond it), or 6 m without a light. Checked in the Hollow at noon: range
  13 m with a torch; none of the 15 monsters further off had a bar.
- **Vaelor's fold**: when he jumps to the hero's side (more than 3 m away: the catch-up beyond 18 m, a reused
  companion), it plays Fold the Air's own look (`SpellLooks.FoldAir`) and a sound. Checked: from 30 m he was at the
  hero's side within a second. The effect itself was not seen (a tree crown covered the shot).
- **The flight's hunt** (the user's choice: 16, every 5 s): while the five stars are pinned (`WildwoodManager.FlightHunt`,
  until the river by night), 16 searchers are out at once (it was 8). Word of where he is reaches them every 5 s,
  within 4 m (`WordGetsRound`, as at Chapter VII's five stars; not while he hides). Checked: 16 out, word 2 s old.
- **The way-on arrow** (`Homecoming/NinthWay`, the user's choice: all of IX's roads): on every Westlands region the
  compass's leading arrow points at the region's way out: "The way on", "Ashvale" from the farmsteads, "Home" from
  the lake shore. Checked: "The way on, 220 m" in the Ashwood.
- **No loot window mid-fight** (the user: "when guards attack and die, there must be no window to take their loot";
  his choice: hold it back while a fight is on, in all of Chapter IX): `Corpse.Interact` → `HomecomingStory.LootWaits`.
  In Chapter IX, a fallen monster's body opens nothing while any monster after him is within 25 m ("Not now — the
  rest are still coming…", at most every 4 s); once it's over, bodies are searched as usual. Chests are unaffected.
  Checked: with a hunter on him the body stayed shut; with none it opened.
- New test `HomecomingTests.TheWayOn_FlightHunt_LootWaitsOutsideChapterNine`. Saves byte-identical (backed up again:
  changed at 15:00).
- EditMode **386/386**. The Title scene is open.
