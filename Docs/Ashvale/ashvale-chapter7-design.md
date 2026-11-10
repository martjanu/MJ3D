# Ashvale – Chapter VII: The Wildwood (design, agreed with the user 2026-10-28)

Planning only; no code yet. Every answer below is the user's. The work list at the end is the build order.

## Rebuilt 2026-11-10 (read this first)
The user played the chapter and changed its shape (backlog 68–73). What is below still holds for the story, the
cutscenes, the hunters, the fen fire, the boss and the hamlet, **but these parts are replaced**:
- **The regions** are about 700 × 700 m on real hills, with forest on to the horizon and a barrier at the edge.
- **Every region is a chain of mandatory tasks**, with no arrows and no map marks: the Alder and the bridge's post;
  Splitrock's rope bridge and the woodcutters' barricade; the eel-catcher and the bog's safe path; Varek's bells and
  Nyx's four marks.
- **The stars matter**: more, stronger and smarter searchers with every star (up to 12; runners instead of riders).
- **Hiding places are marked**; **food and water** can be found in the forest.

The decisions, the architecture and the progress: **`ashvale-chapter7-rebuild-plan.md`**.

## The point of the chapter
**The player must feel hunted.** The hero has just come out of the Pit: weak, in rags, with only the Pit's spells, almost
no gear. The forest is full of people looking for him and they are **stronger than him**: they hit hard, some shoot, and
they never come alone. Fighting them is possible but usually means death, so the way to play is **to avoid everyone and
get through as quietly as possible**.

**Goal**: reach the hidden rogue village (Nyx's people), deep in the old forest. Then the chief sends the hero over the
Greyspine mountains (VIII) toward home, Ashvale (IX).

Length: **~2–3 hours** (each region ~30–40 min, the village ~20 min).

## Starting state
- The Pit's spells only (Ember, Shadowstep, ...), the rags (already removable), whatever the huts give him.
- Hunger, thirst, day and night: **as in the other chapters**.
- Death = normal death: back to the last **campfire** (or the region's start).
- **Campfires**: 2–3 hidden campfire spots per region. Sitting at one saves the game, but only at 0–1 stars.
- **Sleeping**: time runs normally. At a campfire, in an empty hut or in a very thick bush you can sleep and skip hours;
  food and water drop meanwhile.
- **XP**: from animals and fights, and also from places passed unseen and from knockouts, so hiding pays.

## Story and cutscenes (in order)
1. **The council** (opens the chapter). A stone hall: a long black table, a candelabrum in the middle, tall windows
   with strips of moonlight, four high chairs; only silhouettes, never faces.
   - They talk of their plans, without spoiling anything. "The Traveler" (the hero) is in the Pit, they think, and
     will never come out. (Changed by the user 2026-11-08: he was caught at the end of Chapter V, so "still not caught"
     no longer fits; this makes messenger 2 the shock.)
   - Messenger 1: "the Sword" (Ezra) is still not found. (Changed by the user 2026-11-08: Chapter VI now opens with
     this council already talking about Ezra's escape and the Governor's killing on Ruler's Day, so it isn't news here.
     See backlog job 57.)
   - Seconds later, messenger 2, the shock: "the Shadow" (Nyx) is out of the Pit, and the one who freed the Sword
     ({epithet}) escaped with her. Confusion: how could this happen? "Plans change. They must be taken back."
   - No names, only titles. **High Sovereign Aurelian Vane is one of the four** at the table, but nothing shows it;
     the player learns it later.
   - Ezra appears only in this talk in Chapter VII; he comes back later.
2. **The world after**: Vellmark with the watch on patrol and people at the hero's **wanted poster**.
3. **The flight**: the hero and Nyx slip through Vellmark's outskirts at night, cross the river and run into the forest.
   A travel montage in pieces ends in the dark of the forest, hidden.
4. **Nyx's farewell** (before region 1): she gives him the **map** and a **sealed letter**: "These are my people. Go
   there; I have business of my own. They'll give you shelter, clothes, things, whatever you need, and someone who'll
   tell you how to travel on safely." She leaves. Gameplay starts, alone.
5. **Region transitions** (×3): a short scene and a story save, showing the next region; then **the bounty hunter**
   reads his signs ("he was here... he went that way").
6. **The boss** at the end of region 4 (see below).
7. **The rock door opens** (the puzzle is solved): the way into the village.
8. **The chief reads the letter.**
9. **The farewell from the village** (the end of the chapter).

Every new cutscene goes into the Cutscene Gallery (Chapter VII page).

## The four regions (one after another; a scene and a story save between them)
1. **The river bank and the forest's edge, with the great road.** The road must be crossed.
2. **Thick pine forest with woodcutters' camps.**
3. **Marshes and fog** (dogs lose the scent; snakes and spiders).
4. **The old deep forest**, where the village is hidden; the boss fight with the bounty hunter.

## The great road
- **Carts and merchants** (hooves and wheels are heard). Whoever sees the hero shouts for the guard.
- **It has to be crossed**: wait for a gap between carts, or go under it through a culvert or over the bridge.
- **Guard posts** at the bridge and the crossroads, with the bounty posters.
- **Hide in a cart**: climb into the back of one and ride a stretch unseen.

## The hunters
- **Adventurers**: bounty-hunter groups of 2–4.
- **Village volunteers**: weak but many; when they see you, they run to call the others.
- **Guards**: strong, on the road and at the bridges.
- **Trackers with dogs**: the dogs follow your trail; water breaks it.
- All of them can be fought, but it's dangerous: they hit hard, some shoot, and they come in groups.

## Seeing and hiding
- Hunters have a **sight cone** (visible). In bushes, tall grass and darkness you are unseen; running makes noise
  (branches crack underfoot).
- Once seen: they shout, attack and call others; you can run and hide again.
- **Knockouts**: from behind (or with Shadowstep) the hero can silently knock out a hunter who hasn't noticed him; no
  stars while nobody finds the body. Killing is allowed too, but a found body raises the level by 1.
- **Day, night and weather**:
  - **Day** is busy: many adventurers and hunters.
  - **Night, rain and fog** are the time to travel: fewer people, shorter sight, rain covers footsteps. Hunters carry
    torches at night (they see less far, and you see them from far away). Ember works, but it shows you from far away too.
  - The marshes are always foggy.
- **The map (Tab)**: Nyx's hand-drawn map, with the direction, a few landmarks and an X at the village. Your position is
  only approximate, and enemies aren't shown.

## The search level (stars)
- A **third bar next to food and water: the search level, 1–5 stars.**
- Being seen raises it. The higher it is, the more searchers spawn and walk around you, closer to where you are.
- **Lying low** lowers it: stop, rest, don't travel; over time the searchers lose track of where exactly you are.
- **Hiding places** (a hollow tree, a cave under a rock, an overturned cart): crawl in with a short scene, and the
  level drops a lot (once per hiding place). The user's example: at 5 stars you find a special rock and crawl under it.
- **Water** breaks the trail; the dogs lose it.
- **A region change halves the stars** (4 → 2).
- Bushes and grass: the level falls faster while nobody sees you.

## Huts
- **Weapons and gear**: simple weapons (axe, knife, bow) and clothes to replace the rags.
- **Food and water.**
- **Occupants**: sometimes somebody is home, asleep (you can steal) or awake (they raise the search level).
- **Rest**: in an empty hut you can sleep, and the search level drops.

## Animals
- **Wolves**: packs, mostly at night.
- **A bear**: strong, alone; lure it to the hunters and it attacks them (wolves too: animals attack everyone).
- **Boars**: charge if you come too close.
- **Snakes and spiders**: in the marshes.

## The bounty hunter (the chapter's recurring enemy)
- **Varek Thorne**, a famous bounty hunter from Vellmark's guild, not a government man: he hunts for money and glory
  (maybe he saw the hero at the tournament). Tall, in a long dark-green hooded cloak, a bow on his back, a scar across
  his cheek, a huge grey dog at his side. Calm and slow; he speaks quietly.
- Like a detective: in every region transition scene he finds the hero's signs and works out which way he went. The
  player must always feel he is coming.
- **The boss of region 4**: when his health falls to about 30 % he retreats (smoke, his dog) with "We'll meet again."
  He comes back in later chapters.

## The village (a rogue bunker)
- **The entrance puzzle: Nyx's marks.** Four symbols are drawn on the edge of Nyx's map (wolf, moon, raven, eye). Around
  the boulder stand four old posts with rotating ring plates. Turn them to the right order and the boulder slides away.
- Inside: **a cave-sized rogue hamlet** lit by torches. Assassins, rogues, archers; their own supplies; everything says
  "rogue".
- **The old rogue chief, Maren Grau**: a scarred former assassin. Main quest: talk to him, give him Nyx's letter and say
  the coded words she told you. He reads the letter by candlelight, decodes it and understands everything.
- **Nyx's coded words**: *"The cage is empty. He holds the key. Three will knock at the high door."* The hero doesn't
  understand them. For Maren they mean: Nyx is free, this man freed her, and the three (the Sword, the Shadow and
  him) will gather and strike the World Government when the time comes. This foreshadows the twist in VIII.
- **A few rogues** staying there for now, each with a reason to be there:
  - **The runner** carries food and news between hideouts, knows the forest paths and tells you about the Greyspine.
  - **The archer** is also the trader (arrows, poisons, food). Government men killed her brother.
  - **A young thief** fled Vellmark. He has seen your poster and admires you, quietly.
- **Then he opens the chests** for the journey:
  - **2 skillbooks of 4 new mage books** (warrior and rogue books come later). Only here, and they are meant for the
    mountains (VIII), not for this chapter:
    - **Mending Rain** (heal): a glowing rain falls on you for 5 s and heals.
    - **Ward of Thorns** (support): an 8 s shield that soaks damage and hurts attackers in melee.
    - **Shadow Lance** (single target): a black spear that flies straight through and hits one target hard.
    - **Hailstorm** (area): hail beats down on a chosen area for 3 s, damaging and slowing.
  - **1 weapon**
  - **a full set of clothes and armour**
  - **food and water**
- **The end of the chapter**:
  - Packed, you talk to the chief again. He asks if you really want to go. You tell him your goal: **Ashvale**, your
    home. You've had enough adventure and want your quiet life back; too much has gone wrong.
  - He explains: the next stage is all mountains. A normal road would make the trip much shorter, but you can't travel
    normal roads, so you'll go over **the Greyspine**. It's longer, but the journey will do you good.
  - He gives you **a map of the safe way over the mountains** to Ashvale. → Chapter VIII.

## Sound and music (everything that would sound in reality sounds)
- **Dark forest music** with tension; it rises with the search level (drums at 4–5 stars).
- **Forest life**:
  - birds by day; owls and crickets at night
  - streams, wind in the trees
  - branches cracking underfoot, louder when running
  - dogs barking in the distance, the hunters' horn
  - cart wheels, hooves, the river
- The village: torch crackle and voices (no separate music theme).

## The fen fire (added 2026-10-29, the user's idea)
To add tension in region 3 (the Fenmire), a night hunting party drops a torch, the fen catches fire and it spreads. The
hero has to go round it, get into the water and wait, or find some other shelter until it burns out.
- **Where and when**: at a fixed place on the way through the fen, between the start and the exit. It happens **only at
  night**: by day the place is just the night party's camp. When the hero is there (or within about 40 m) after dark,
  the cutscene plays.
- **The cutscene**: the night party at their fire. One of them stumbles (or they argue) and a torch falls into the dry
  reeds. They can't put it out; they run. The fire takes hold.
- **The fire**: a front spreading through the dry ground quickly (about 1.5–2 m/s in dry grass and reeds, slower
  among the trees). It doesn't cross the larger waters. Behind the front there are flames, then smouldering embers.
  - **What's left**: a burnt-out zone. The trees are charred and bare, there is ash and embers, and the bushes and grass
    are gone, so there are fewer places to hide.
  - **Out**: it goes out by itself.
  - **Kept for good**: once it has burned out (and the hero lived), the burnt zone stays in the save.
- **Danger**:
  - **Flames**: standing in them hurts a lot (about 22 % HP a second: running through the front costs about half his health, walking kills; balance, 2026-10-29). Next to them it is hot but harmless. In the
    water (knee-deep or more) he is safe.
  - **Smoke**: drifting clouds cut what can be seen, both on screen and by the hunters (inside the smoke he is almost
    invisible). Staying long in thick smoke slowly costs health and stamina (coughing).
- **Hunters and animals**:
  - Everyone, people and animals alike, flees the fire for the water and the region's edges. Nobody attacks.
  - If they see the hero they still shout, so the stars rise, but at half the usual rate.
  - When the fire is out, the search goes on as normal.
- **Death**: dying in the fire returns him to the region's start (or the last campfire), and the fire hasn't happened
  yet: it starts again the next night at the same place.
- **Sound** (the user: "burning trees must sound; many things burning and crackling"):
  - the fire's roar from afar, growing as the front comes closer
  - each burning tree and bush crackling on its own (positional; the nearest ones play)
  - single events: branches popping, resin bursting, a tree crashing down
  - the reeds' fast dry rustle as they catch
  - the hunters' shouts as they flee; animals squealing and running
- **Look**: flames on the trees, grass and reeds; embers flying; thick drifting smoke that sometimes cuts visibility; the
  glow of the fire on the night.
- **Decided by the user (2026-10-29)**:
  - **How big**: a band across the path, about 100–120 m wide, between the hero and the exit.
  - **Who can die**: anyone caught in it, hunters and animals too. Those deaths add no stars and don't count
    as innocents the hero killed.
  - **Achievement**: a hidden "Through the Fire": survive the fen fire (one more medallion).
  - **Models**: charred fen trees, a burnt stump and ash patches in Blender (with the user's approval), and the
    night party's camp from the forest kit.
  - **Sound sources** (downloaded with the user's OK): AntumDeluge's crackling fire, Department64's creaking tree,
    kheetor's falling tree, rubberduck's breaking wood. The roar is built from PagDev's fireplace, layered and pitched
    down, with a synthesised rumble.

## Decided at the end (2026-10-28)
- **Cutscene lines: Claude writes them**, and the user corrects whatever doesn't fit.
- **The title menu for a Chapter VII save** (changed by the user 2026-11-08, backlog 67): a real night, seen from a
  fixed camera high over the forest, about 25° down (the user's choice, so the horizon stays in view). The great road
  runs through the middle, with travellers on it: wagons with lanterns, wardens with torches, a traveller with a
  lantern, a tracker and his hound. Forest on both sides; the Greyspine's snowy ridges on the horizon under the stars.
  The music is the forest theme (its calm part, without the drums).

## Edge cases (decided 2026-10-28)
- **Saving**: autosave happens only at campfires (0–1 stars). A normal save from the menu returns you to the same place
  with the same stars. A forced shutdown saves nothing, so you go back to the last autosave.
- **Not getting stuck at 5 stars**:
  - at most 6–8 hunters around you at once, and they never spawn in your view
  - a hiding place within about a minute's walk anywhere in a region
  - after 3 deaths at the same place, slightly fewer and weaker hunters
- **The old gear** (taken at the arrest in Vellmark) is **lost for good**; the hero starts from nothing.
- **The prison rags** can't be taken off in the Pit. Once outside you can drop them at once, or keep wearing them until
  you find real armour.
- **Peaceful people** (merchants, carters, hut folk) can be attacked and killed, but it costs **+2 stars** at once, and
  Maren remarks on it in the village ("Our people don't kill the innocent."). No other consequences.
- **Knocked-out hunters** wake after about **5–6 minutes**, shout and add +1 star if you're still near.
- **No going back**: regions only go forward.
- **The boss fight**: **Varek and his dog** only. The arena closes, and stars don't matter during the fight.
- **The village picks** are a **selection window** (2 books, 1 weapon, an outfit, then Confirm), not a free chest. They
  can't be changed or gamed.
- **Maren won't let you leave** before you've taken your gear ("Take what you need first.").
- **Wolves and the bear attack everyone**, hunters included, and you can use that.

## Achievements
- **Chapter end**: reach the village ("The Wildwood").
- **Nobody saw**: clear a region without a single star.
- **Five stars**: survive 5 stars and drop back to 0.
- **The bounty hunter**: make him retreat.

## Work list (the build order)
Each step ends with the EditMode tests, a play test (saves backed up) and a dev-status note. Blender models need the
user's approval before export (batched).

**A. Foundation**
1. Chapter VII scene(s) and the story state: chapter id, flags, quests (new ids only), the start from the end of Chapter VI.
2. Region structure: 4 regions with a story save at each start; death returns to the region start.

**B. Core systems**
3. **Search level** (0–5 stars): the HUD bar next to food and water; rising when seen and on a found body, falling when hidden, lying low or in water; halved at a region change; saved.
3b. **Campfires and sleeping**: saves at 0–1 stars, sleep in a thick bush, an empty hut or at a campfire to skip hours; death returns to the last campfire.
3c. **Day, night and weather**: busier days, quiet nights with torch-carrying hunters, rain (covers footsteps, shortens sight), fog in the marsh.
4. **Seeing and hiding**: hunter sight cones (drawn), cover in bushes and grass and darkness, running noise, alerting others; silent knockouts from behind; XP for stealth.
4b. **Nyx's map** (Tab): the hand-drawn map with an approximate position.
5. **The hunter AI**: patrols and search parties that spawn by the stars and walk toward your last known place; four kinds (adventurers, volunteers, guards, trackers with dogs; the dogs follow your trail).
6. **Hiding places**: hollow tree, cave under a rock, overturned cart (a short scene, the level drops); water breaks the trail.

**C. World content**
7. **Blender kit for the forest**: trees for each region, bushes, tall grass, rocks, a hut kit, cart and horse, a bridge and culvert, guard post, poster, marsh pieces, hiding places.
8. **Characters**: hunters (4 kinds), the bounty hunter, the dog, merchants and carters, the rogue villagers, the chief, the council silhouettes and messengers.
9. **Animals**: wolf, bear, boar, snake, spider (models + AI; the bear attacks hunters too).
10. **Region 1**: the river, the edge of the forest and the great road (carts with traffic, the posts, hiding in a cart).
11. **Region 2**: pine forest, the woodcutters' camps.
12. **Region 3**: marshes and fog.
13. **Region 4**: the old forest, the boss arena, the boulder and the puzzle.
14. **Huts**: loot, occupants (asleep or awake), resting.

**D. Story**
15. **The bounty hunter boss** (retreats at ~30 %).
16. **The rogue village**: the hamlet, the chief, the 3 rogues (runner, archer/trader, thief), the letter and coded words quest, the chests with limited picks (2 of 4 new skillbooks, 1 weapon, a full outfit, food and water), the closing talk and the map.
16b. **The 4 new skills**: Mending Rain, Ward of Thorns, Shadow Lance, Hailstorm (data, VFX, sounds, skillbook items).
17. **Cutscenes**: the council, the posters, the flight, Nyx's farewell, 3 region transitions with the bounty hunter, the boss, the rock door, the chief and the letter, the farewell. All of them into the gallery.

**E. Polish**
18. **Sound and music**: forest music rising with the stars, the forest sounds, the road sounds.
19. **Title backdrop and music** for a Chapter VII save, the 4 achievements (+ medallion icons), the Chapter VII end card.
20. **Balance** play test of the whole chapter (~2–3 h).
