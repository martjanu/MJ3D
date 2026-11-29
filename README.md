<div align="center">

<img src="Docs/Media/banner.jpg" alt="Ashvale title screen: a walled village at sunset" width="100%">

# ASHVALE

**A story-driven 3D action-RPG about a quiet man who just wanted to go home.**

*Thirteen chapters · one long road · a land that won't leave him alone.*

`Unity 6.3 LTS` · `URP` · `PC (Steam)` · `In development by MJStudio`

</div>

---

## The story

You live alone in a log cabin by a forest pond. You chop wood, fish, and keep the wolves away from your horse. Then you drive your cart to the village of **Ashvale**, and nothing is ever quiet again.

A strange orb, a teleport you never asked for, and a long road back. You cross a sun-scorched desert and a salt-stained port. You board a ghost galleon adrift in the fog and wander a walled city of adventurers on its festival day. Then come a prison cut ten thousand steps into the rock, a hunted run through the Wildwood and a winter crossing of the Greyspine mountains. Somewhere along the way you learn who really rules the land of Aldane, and what they did to make you their villain.

<div align="center">
<img src="Docs/Media/ch0-homestead.jpg" width="49%" alt="Chapter 0: the homestead by the pond">
<img src="Docs/Media/ch1-ashvale.jpg" width="49%" alt="Chapter I: Ashvale at sunset">
</div>

## A world in chapters

Every chapter is its own place, with its own people, models, music and rules.

| | Chapter | Where |
|---|---|---|
| 0 | **The Quiet Life** | A homestead in a forest clearing. The tutorial: one day, one night, one morning. |
| I | **Ashvale** | Your home village and the Mossfang Hollow beneath it. |
| II | **The Sunscar** | A desert, the oasis town of Sunwell, a buried temple. |
| III | **Saltreach** | A fishing port with a bad secret, then a voyage across the Pale Sea. |
| IV | **The Ghost Galleon** | Adrift on a haunted ship in the fog. Food, light and sanity run low. |
| V | **Vellmark** | The City of Adventurers: the guild, the market and Ruler's Day. |
| VI | **The Pit of Ten Thousand Steps** | A prison carved down into the rock. Each level is worse. |
| VII | **The Wildwood** | On the run through four forest regions with a price on your head. |
| VIII | **The Greyspine** | A winter mountain crossing to a mage town in the snow. |
| IX | **Ashvale Again** | Home, but not as you left it. |
| X | **The Canopy** | A camp a kilometre up in the jungle trees. |
| XI–XII | **The Assault** | Three walls, a Keep and a throne. |

<div align="center">
<img src="Docs/Media/ch2-sunscar.jpg" width="49%" alt="Chapter II: Sunwell in the Sunscar desert">
<img src="Docs/Media/ch3-saltreach.jpg" width="49%" alt="Chapter III: the port of Saltreach">
<img src="Docs/Media/ch4-galleon.jpg" width="49%" alt="Chapter IV: the ghost galleon in the fog">
<img src="Docs/Media/ch5-vellmark.jpg" width="49%" alt="Chapter V: the city of Vellmark">
</div>

## What you do

- **Fight in real time.** Click to move and attack, and cast spells from your hotbar. Every spell has its own icon and effect. Bosses each fight their own way.
- **Survive.** Hunger, thirst, sleep and cold. You fish, hunt, cook, barter and keep a buddy fed when things go wrong.
- **Live in the world.** It runs on a day and night clock. Townsfolk talk, shops tax you in the city, guards hunt you by search stars, and bounty hunters follow your trail.
- **Climb the ranks.** Take guild jobs, fight in the arena tournament, and level your hero, gear and spellbook.
- **Watch it unfold.** The story is told in fully staged in-engine cutscenes, and every one you've seen goes into the Cutscene Gallery.
- **Steam-ready.** The game has achievements, four save slots, per-chapter play-time statistics, and a title screen that shows the chapter your save is in.

<div align="center">
<img src="Docs/Media/party.jpg" width="49%" alt="Three travellers on a wooden bridge">
<img src="Docs/Media/cutscene-tracker.jpg" width="49%" alt="Cutscene: a hooded tracker and a wolf in the forest">
<img src="Docs/Media/gameplay-bridge.jpg" width="49%" alt="Gameplay: crossing a rope bridge over a gorge, with the HUD">
<img src="Docs/Media/gameplay-loot.jpg" width="49%" alt="Gameplay: looting a knocked-out road warden">
</div>

<div align="center">
<img src="Docs/Media/cutscene-villagers.jpg" width="49%" alt="Cutscene: villagers gossip by a wanted board">
<img src="Docs/Media/ch7-wildwood.jpg" width="49%" alt="Chapter VII: a forest road at night">
<img src="Docs/Media/ch9-ashvale-again.jpg" width="49%" alt="Chapter IX: Ashvale's walls and fields">
<img src="Docs/Media/ch10-canopy.jpg" width="49%" alt="Chapter X: rope bridges in the jungle canopy">
</div>

<div align="center">
<img src="Docs/Media/ch11-capital.jpg" width="98%" alt="Chapter XI: the Capital across the reeds and the lake">
</div>

## Made by hand

- **The models are original.** The characters, creatures, buildings and props are modelled in **Blender** in one stylised low-poly look. Each chapter gets its own pieces.
- **The music is the game's own.** The tunes are written for Ashvale and rendered with real instruments. Sound effects are free CC0 recordings.
- **Only free assets are used,** from Kenney, KayKit, Poly Haven, Mixamo, OpenGameArt (CC0), game-icons.net and Google Fonts (OFL). The full list is in [`CREDITS.md`](MJ3D/Assets/_Game/Art/CREDITS.md).

## Under the hood

| | |
|---|---|
| Engine | Unity 6.3 LTS (6000.3), Universal Render Pipeline |
| Input | New Input System, rebindable |
| AI | AI Navigation 2 (NavMesh) |
| UI | uGUI |
| Code | ~170k lines of C# in `Ashvale.Runtime` / `Ashvale.Editor`, with 380+ EditMode tests |
| Platform | Windows PC, Steamworks.NET |

```
MJ3D/        the Unity project (code in Assets/_Game)
Blender/     model sources
Docs/        design docs, review sheets, media
Steam/       store and achievement art
```

---

<div align="center">

**Ashvale** © MJStudio. All rights reserved.
Coming to Steam.

</div>
