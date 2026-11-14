# Ashvale – third-party asset credits

Only free assets are used. Licences are kept next to the files.

| Asset | Author | Licence | Source | Used for |
|---|---|---|---|---|
| Cinzel (font) | Natanael Gama | SIL Open Font License 1.1 (`Resources/Fonts/OFL-Cinzel.txt`) | github.com/google/fonts | Menu titles and buttons |
| Cormorant Garamond (font) | Christian Thalmann (Catharsis Fonts) | SIL Open Font License 1.1 (`Resources/Fonts/OFL-CormorantGaramond.txt`) | github.com/google/fonts | Menu body text |

## Models
- Kenney Mini Dungeon, Fantasy Town Kit 2.0, Nature Kit (https://kenney.nl) — Creative Commons CC0. Nature kit palette retinted (Art/Kenney/Nature/Materials).
- KayKit Character Pack: Skeletons 1.0 and Adventurers 1.0 by Kay Lousberg (https://kaylousberg.com, github.com/KayKit-Game-Assets) — Creative Commons CC0 (`Art/Chapter4/Textures/LICENSE-KayKit-CC0.txt`). The Chapter IV undead (Bone Corsair, Bone Musketeer, Plank Corpse, the Captain) and Ezra Holloway are these rigs re-dressed in Blender (tricorn, bandana, musket, bicorne and coat, plank and nails, shackles, hair, frost) with the palettes recoloured to a drowned, salt-crusted look (`Art/Chapter4/Textures/*.png`); their animations are KayKit's. Source: `Blender/Chapter4_Hauntings.blend`.

## Chapter IV creatures (Art/Chapter4)
The Silent Ghost, the Chaplain (great ghost), the Rag Man scarecrow and the Bone Hound were modelled in Blender 5.2 by script for this project (`Blender/Chapter4_Hauntings.blend`). Original work, no third-party assets.

## Audio
- Music, ambience and most sound effects are synthesized at runtime by the game (Scripts/Audio/SynthClips.cs).
- Recorded sound effects in `Resources/Audio/Sfx/` (2026-10-27), all Creative Commons CC0 by Kenney (https://kenney.nl), files unchanged:
  - *RPG Audio* (https://kenney.nl/assets/rpg-audio): footstep00–09 (StepDirt), cloth1–4 + handleSmallLeather 1–2 (Pickup), handleCoins 1–2 (Coin), bookOpen / bookFlip1–2 (UiOpen), bookClose / bookPlace1 (UiClose), doorOpen_1–2 (DoorOpen), metalLatch / metalClick (Lever), creak1–3 (Creak).
  - *Impact Sounds* (https://kenney.nl/assets/impact-sounds): impactPunch_medium (HitPhysical), impactPunch_heavy (HitCrit), impactPlate_light (HurtHero), impactSoft_heavy (EnemyDie), impactSoft_medium (Gather), impactWood_heavy (Thud), footstep_grass / _concrete / _wood / _snow (StepGrass / StepStone / StepWood / StepSand).
  - *Interface Sounds* (https://kenney.nl/assets/interface-sounds): tick_001/002/004 (UiTick), select_001–004 (UiConfirm).
- Music (`Resources/Audio/Music/`, 2026-10-27): the game's own tunes (composed for Ashvale in Scripts/Audio/SynthClips.cs), rendered with real instruments by `Tools/render_music.py` using FluidSynth and the **FluidR3Mono** soundfont (MIT licence), as distributed with MuseScore (https://github.com/musescore/MuseScore/tree/main/share/sound). FluidR3 (original version) by Frank Wen, Copyright © 2000-2002; mono conversion (FluidR3Mono) by Michael Cowgill, Copyright © 2014-17. The dark pieces (the caves, the deep floors, the Temple of the Sun, the canyon, the ghost galleon) were written anew in the spirit of their synth versions and rendered the same way by `Tools/render_dark_music.py`.
- More CC0 recordings from OpenGameArt.org (2026-10-27), files unchanged:
  - *80 CC0 creature SFX* by rubberduck (https://opengameart.org/content/80-cc0-creature-sfx): roar_01–03 (BossRoar), scream_01–02 (HeroDie), eat_01–04 (Eat).
  - *100 CC0 SFX* by rubberduck (https://opengameart.org/content/100-cc0-sfx): splash_01–02 (Splash).
  - *Swishes Sound Pack* by artisticdude (https://opengameart.org/content/swishes-sound-pack): swish-5 to swish-9 (Swing).
  - *Ghost Monster Voice Moaning & Growling* by qubodup (https://opengameart.org/content/ghost-monster-voice-moaning-growling): GhostMoan01–05 (Wail).
  - *Fireplace Sound loop* by PagDev (https://opengameart.org/content/fireplace-sound-loop): fire.wav, made mono and into a seamless 24 s loop (`Resources/Audio/Sfx/Fire/fire_loop.ogg`, the fires' crackle).
  - *100 CC0 SFX* by rubberduck: tools_01–05 (Repair, 2026-10-28).
  - *100 CC0 SFX* by rubberduck: bell_01, bell_03 (Bell: the Ruler's Day herald's hand bell, 2026-10-28).
  - Kenney *Impact Sounds* (CC0, 2026-10-28): impactPlank_medium (Plank), impactMetal_heavy (ChainSnap), impactWood_light (Place).
  - Chapter VI, the Pit (2026-10-28): *Loopable Dungeon Ambience* by JaggedStone (https://opengameart.org/content/loopable-dungeon-ambience): dungeon_ambient_1.ogg, 6 dB quieter (`Resources/Audio/Ambience/Pit`). *Large Wings Flap* by AntumDeluge (https://opengameart.org/content/large-wings-flap): cut into its three flaps (WingFlap). *Squeaky Rat* by Iwan 'qubodup' Gabovitch (https://opengameart.org/content/squeaky-rat): attack, pain, death (Squeak). From rubberduck's *80 CC0 creature SFX*: bug_01–04 (Chitter), cough_01–03 (Cough).
  - Chapter VII, the Wildwood (2026-10-29), all CC0: *Birds and Wind - Ambient* by Spring Spring (https://opengameart.org/content/birds-and-wind-ambient-birds-wind-and-synth; the ambience-only version, made seamless: `Ambience/Forest`). *Crickets Ambient Noise - loopable* by Wolfgang_ (https://opengameart.org/content/crickets-ambient-noise-loopable; `Ambience/ForestNight`). From rubberduck's *80 CC0 creature SFX*: barking_01–02 (Bark), howl (Howl). From rubberduck's *100 CC0 metal and wood SFX* (https://opengameart.org/content/100-cc0-metal-and-wood-sfx): wood_cracking_01–04 (TwigSnap). From rubberduck's *30 CC0 SFX loops* (https://opengameart.org/content/30-cc0-sfx-loops): water_flowing (WaterFlow). The hunters' horn (Horn) is a French horn call rendered with FluidSynth and FluidR3Mono; the owl is synthesised. The forest's music (Wildwood, WildwoodTense, WildwoodHunt) is written for Ashvale in `Tools/render_dark_music.py` and rendered the same way.
  - Chapter VII, edits of 2026-11-10 (the user): in `Ambience/Forest` the four low synth notes that came round twice a loop (about 476 Hz at 4–8 s and 11–15 s; they read as an owl hooting by day) are notched out. `Sfx/WaterFlow` was a 1.9 s loop that sounded like a leaking pipe: it is now a 24 s seamless loop of filtered noise (made with ffmpeg) with rubberduck's recording mixed in low, at the old loudness.
  - The fen fire (2026-10-29), all CC0: *Fire Crackling* by AntumDeluge (https://opengameart.org/content/fire-crackling; FireCrackle, made seamless). *Tree Creaking* by Department64, cleaned up by AntumDeluge (https://opengameart.org/content/tree-creaking; TreeCreak). *tree chop fall thud* by kheetor (https://opengameart.org/content/tree-chop-fall-thud; TreeFall). From rubberduck's *75 CC0 breaking / falling / hit sfx* (https://opengameart.org/content/75-cc0-breaking-falling-hit-sfx): wood_breaking_01–04 (WoodSnap), wood_falling_01–02 (TreeFall, pitched down). The fire's roar (FireRoar) is built from PagDev's fireplace loop, layered and pitched down over a brown-noise rumble.
  - Chapter VII, the searchers' whistle (2026-11-14), public domain: *Human whistling* by TwoWings (Wikimedia Commons, https://commons.wikimedia.org/wiki/File:Human_whistling.ogg): made mono, trimmed and levelled; whistle_call_01 is the whole call (two short notes and a long one), whistle_call_02 the long note alone (`Resources/Audio/Sfx/Whistle`; it was a synthesised 2.5 kHz trill that read as a beep).
  - *wind1* by Luke.RUSTLTD (https://opengameart.org/content/wind1): wind1.wav (`Resources/Audio/Ambience/DesertWind`, the Sunscar by day).

## Creature models
Cave Centipede, Blind Fish and Bat (Chapter VI, `Art/Resources/Creatures/{Centipede,BlindFish,Bat}.fbx`, 2026-10-28) were modelled in Blender 5.2 by script for this project (`Blender/PitCreatures.blend`, `Blender/tools/pit_creatures.py`). Original work, no third-party assets.
Rat, Cave Spider, Spider Queen, Ghost and Bone Golem meshes (`Art/Resources/Creatures/*.fbx`) were modelled in Blender 5.2 by script (metaball bodies, skin-modifier limbs) for this project. Original work, no third-party assets.

## Icons
Item and map icons are from game-icons.net (https://game-icons.net), licensed CC BY 3.0, by Lorc, Delapouite, Willdabeast and Faithtoken. Rasterised and restyled (outline, shading) for this project.

## Particle textures (Art/Resources/VFX)
- vfx_* textures (glow, core, spark, star, ring, shard, rune circle, smoke and flame flipbooks, wisp, beam, chip): generated procedurally for Ashvale (numpy noise), no third-party assets.

## Cursors (Art/Resources/Cursors)
- Gilded arrow drawn procedurally for Ashvale. Badge/sword glyphs from game-icons.net (CC BY 3.0): broadsword, grab, swap-bag, padlock, magnifying-glass by Lorc; stairs by Delapouite; talk by Skoll; cancel by Sbed. Recoloured and outlined for this project.

## Spell icons (Art/Resources/SkillIcons)
Glyphs from game-icons.net (CC BY 3.0) by Lorc: fireball, burning-meteor, frozen-orb, snowflake-2, lightning-branches, lightning-storm, holy-symbol, sun-radiations, spark-spirit, teleport. Rasterised and styled per element (badge, glow, gold frame) for this project.

## Batch 17 icons
More game-icons.net glyphs (CC BY 3.0), restyled like the rest: kimono, desert, fur-boot, book-cover by Delapouite; cowled, book-aura, fire-ray, lightning-frequency, meteor-impact, heart-drop, ice-spear by Lorc. Used for the desert robe, Map of the Sunscar, fur-lined boots, sand veil, the Frost Nova / Holy Light books and the five Temple of the Sun spells and tomes.

## Batch 18 icons
HUD and rope glyphs from game-icons.net (CC BY 3.0): meat, sleepy, drop by Lorc; thermometer-hot, thermometer-cold, rope-coil by Delapouite. Restyled for the survival gauges and the Sun-priest's Rope.

## Batch 19 icons
Material glyphs from game-icons.net (CC BY 3.0), via the Iconify game-icons set: fangs, bandage-roll, insect-jaws, feather, dust-cloud (Lorc / Delapouite). Restyled like the other item icons for the Sandworm Tooth, Grave Linen, Crawler Chitin, Vulture Feather and Spirit Dust.

## Chapter III (Saltreach) icons
Item and spell glyphs from game-icons.net (CC BY 3.0), restyled like the rest: waterskin, fishing-pole, oil-can, old-lantern, double-fish, flatfish, eel, oyster-pearl, canned-fish, bread, outback-hat, pirate-coat, rubber-boot, coral, captain-hat-profile (Delapouite); angler-fish, fishbone, shiny-apple, harpoon-trident, spear-hook, crossed-sabres, kaleidoscope-pearls, anchor, droplet-splash, splashy-stream, wave-crest (Lorc); fish-cooked, fried-fish, whirlpool-shuriken (DarkZaitzev).

## Saltreach models (Art/Saltreach)
Lighthouse, wrecks, the quay ship, rowboat, pier pieces, fountain, fire pit, crates, barrels, fishing net, lobster pot and lantern post were modelled in Blender 5 by script for this project (source: Blender/Saltreach_props.blend). Original work, no third-party assets.

## Blender models, 2026-10-28
The Mossfang Hollow entrance (`Art/Props/Hollow`), the Sea Chapel statues (`Art/Resources/ChapelStatues`) and the Ruler's Day festival props (`Art/Props/Vellmark/Festival`: archery target, wrestling table, bunting, wanted poster, odds board) were modelled in Blender by script for this project (`Blender/tools/hollow_entrance.py`, `chapel_statues.py`, `festival_props.py`). Original work, no third-party assets.

## Sounds, skies and music, 2026-11-01
- The towns' people (2026-11-01), all CC0 from OpenGameArt.org: *Crowd Shouting/Speaking Ambience* by starninjas (https://opengameart.org/content/crowd-shoutingspeaking-ambience; mono, a seamless loop, much quieter: `Ambience/Crowd`, Vellmark's streets by day). *Background Voices* (https://opengameart.org/content/background-voices; mono, a seamless loop: `Ambience/Tavern`, the inns, the flophouse and the Guild's hall). *Group Giggling* by AuraVoice (https://opengameart.org/content/group-giggling; Laugh). *Greeting Sounds* by emopreben (https://opengameart.org/content/greeting-sounds-by-emopreben): Greeting05–07 (Greet, the "hm?" of someone you click).
- The skies (2026-11-01): HDRIs from Poly Haven (https://polyhaven.com), CC0, 2k, unchanged (`Resources/Sky`): *Kloofendal 48d Partly Cloudy (Pure Sky)*, *Kloofendal 43d Clear (Pure Sky)*, *Kloofendal Overcast (Pure Sky)*, *Kloofendal 28d Misty (Pure Sky)*, *Syferfontein 0d Clear (Pure Sky)*, *Qwantani Dawn (Pure Sky)*, *Qwantani Dusk 2 (Pure Sky)*, *Qwantani Night (Pure Sky)* by Greg Zaal and Jarod Guest.
- Vellmark's room music (2026-11-01: VmInn, VmHotel, VmFlophouse, VmCathedral, VmHall, VmWorks, VmGuildHall) is written for Ashvale in `Audio/SynthClips.cs` and rendered with FluidSynth and FluidR3Mono (`Tools/render_music.py`).
