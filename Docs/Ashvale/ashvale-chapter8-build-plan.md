# Ashvale – Chapter VIII build plan

Written 2026-10-29 from `ashvale-chapter8-design.md`, after the user said planning is done and work can start. It
covers how the Greyspine is built on the systems the game already has, in what order, and what to check after each
step. The design's "proposed" points (the mine levels, the mining dangers, why he goes in) are taken as the plan
unless the user says otherwise.

## The shape of it
- **One new scene, `Chapter8 Greyspine/Greyspine.unity`**, like the Wildwood: the regions sit side by side far apart
  (1000 m), and the manager turns on only the hero's.
  - Regions: 1 the foothills, 2 the high pass, 3 the snowy plateau with **Emberfall**, 4 the high crossing.
  - Unlike Chapter VII, the region exits work **both ways** (`RegionExit` with a way back).
- **The mine is its own scene**, `Chapter8 Greyspine/Mine.unity`: hand-built levels 1–5, the boss hall, and level 6.
  It is reached from region 3.
- **Real mountains**: Unity Terrain per region, as in the desert, the coast and Vellmark, but much steeper and higher.
  NavMesh on the slopes. Cliffs are blocked walls, opened by gear.
- Old saves keep loading: only new ids, flags, items and quests are added.

## 1. The test slope (first, the user sees it before the regions)
- A small piece of mountain: terrain about 120 m, from green foothill to snow.
- Check the camera on steep ground (no hill hiding the hero, it doesn't clip into the slope), NavMesh walking up and
  down, the snow (white terrain layer, falling snow, snow on the trees), and the wind and snow sounds.
- Shown to the user with screenshots before the four regions are built.

## 2. The cold, wetness, the thermometer (plain C#, tests first)
- `MountainClimate`: the outside temperature in °C from height + time of day + the day's weather (very cold nights;
  days vary) + the weather state (clear / light snow / blizzard; **warmer in a blizzard**).
- Body cold reuses the desert's body-temperature system (`HeroDesertNeeds`, its cold side): 90 % slows him and costs HP,
  100 % kills him. Clothes' warmth, campfires and shelter push back.
- **Wetness** 0..1: water, thin ice and wet snow raise it; a fire, the warmth aura and time dry it. Being wet multiplies
  how fast he gets cold.
- **The HUD**: a 4th gauge, the thermometer (°C), beside water and food; a wetness drop on it.
- **Blizzards**: visibility (fog + snow particles), walking slower, the wind's sound. Light snow vs a whiteout.
- EditMode tests: the temperature by height/time/weather, wetness up and down, cold rates wet vs dry, blizzard warmth.

## 3. His own campfire
- Sticks (gathered outdoors) + flint (found or bought) → a campfire anywhere outdoors. It warms, dries and burns out
  after a while. He can save at it (as in Chapter VII). It crackles.

## 4. The four regions (terrain, nature, places)
- Region 1: the foothills, green turning grey; the guarded road to the left as scenery; withered woods.
- Region 2: the snowline; the first snow scene; the thermometer appears.
- Region 3: the snowy plateau, frozen lakes (ice fishing, thin ice), Emberfall, the mine's mouth.
- Region 4: the high crossing; walls, drops and ice that need the gear; avalanches; the yeti; the final descent.
- Dead nature from the crystal: dead plants, poisoned ponds and streams (a poison on drinking), poisoned mice.
  Snow-covered normal trees higher up. Tracks in the snow.
- Models: a Blender "Greyspine kit" in the game's style (rocks, cliffs, dead and snowy trees, mine props, Emberfall's
  houses). Preview renders for the user before export; no primitive stand-ins.

## 5. Climbing gear and the gates
- Rope: shortcuts and caves in regions 1–3. Ice axe + crampons: ice walls. Without crampons he slips and moves very
  slowly on ice. Ropes and pitons: the drops in region 4. Snow goggles: blizzard sight.
- No warning signs: the player finds out by himself (the design).

## 6. Emberfall
- His own house (bed, hearth, chest; sleeping restores fatigue; a story save).
- The craftspeople, each with their own trade (`BuddyCraftWindow`-style: materials + a fee for the work); each buys
  their own kind of materials for gold. Bram Coldwater sells the mountain map and gives the manifest as an optional
  to-do quest. The mages teach the warmth aura and ice spells.
- Wren Morne, Vaelor's sister; the refugees; the lore spread through the village; the medallion quest.

## 7. The mine
- Two pickaxes (stone: iron and glowstone; iron: silver and crystal shards), two-handed, for digging and fighting.
- The miner's hat (a head lamp refilled with lantern oil), the gas mask, glowstone (take it or leave it as a light).
- Levels 1–5: the old works, the prisoners' barracks, the crystal shafts, the poisoned lakes, the deep shaft.
  Gas pockets, rock falls, noise waking the monsters. Safe zones on the levels; none in the boss hall.
- The crystal golem; it drops Vaelor's medallion. Then the charges, the cave-in, the fall to level 6.
- Level 6: the clean natural caves, swim / wade / soaked / fire / dry; blind creatures that hunt by sound; cave-ins
  behind him; treasure; out along the river and through the waterfall into the lake near Emberfall.
- Death: back to the village's last story save (everything since lost); on level 6, level 6 starts over.

## 8. Creatures
- Mountain animals (snow wolves, rams, a bear, mountain cats; their furs), poisoned creatures, mine monsters
  (crystal beetles, cave spiders, shades), level 6's blind creatures, the yeti, the golem. Blender models, approved first.

## 9. Story, cutscenes, the end
- Cutscenes: entering the mountains, the first snow, arriving in Emberfall and meeting Wren, the golem wakes, the
  cave-in and the fall, the waterfall, the secret room (the twist), the map, leaving Emberfall, the climb and the
  descent, Ashvale burned. Each one into the Cutscene Gallery's Chapter VIII page.
- Chapter VII's farewell leads into Chapter VIII (`BeginChapter8`); the title menu shows a Chapter VIII save
  (the wide mountains with Emberfall far off, the calm music).

## 10. Music and sound
- Calm, quiet nature music (small man, big wild land). Wind, snow, blizzards, snow crunching, ice creaking, the fire,
  the waterfall, the mine's drips and echoes.

## 11. Balance, the full run-through, the review sheets
- A balance pass and a whole-chapter run-through, as in Chapter VII. Then the review sheets (with models.html) for the
  chapter's end.
