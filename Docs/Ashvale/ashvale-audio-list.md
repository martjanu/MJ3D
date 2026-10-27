# Ashvale — recorded-audio list

Written 2026-10-27. Status of the game's sound before the Steam release, and what to replace with real recordings.

## Where we are

- **No audio files in the project.** Every sound is synthesised at runtime by `Scripts/Audio/SynthClips.cs`:
  35 sound effects (`SfxKind`), 35 music loops (`MusicKind`), 7 ambience beds (`AmbienceKind`), plus the NPC
  "babble" voice (`Voice(accent, vowel)`, 5 vowels × the chapter accents in `VoiceAccent.cs`).
- Everything plays through `AudioDirector` (`AudioDirector.Play(SfxKind…)`, music by area/time of day, ambience by
  scene). Gameplay events reach it over the EventBus (damage, kill, death, pickup, level-up, quest, floor, boss, loot,
  chapter end); cutscenes and props call `Play` directly.
- The synth is fine for UI blips and stingers, but impacts, creatures, water, wind and voices sound like a chip-tune.
  Those are the ones worth recording.

## How to swap without breaking anything

- **Built 2026-10-27** (`Scripts/Audio/RecordedClips.cs`): drop files into `Assets/_Game/Resources/Audio/Sfx/<SfxKind>/`
  (or `Music/<MusicKind>/`, `Ambience/<AmbienceKind>/`), any number of variants; each play picks one at random, never
  the same twice running. A sound with no files keeps its synth. `RecordedClips.Gain` matches a recording's loudness to
  the synth it replaced. Import settings are set by `Editor/RecordedAudioImport.cs`.
- Import settings: SFX "Decompress On Load", mono, 44.1 kHz Vorbis q≈0.6; ambience and music "Streaming", stereo.
- Every file's source and licence goes into `Art/CREDITS.md`, as with the models.

## Sources (free only)

- **Kenney audio packs** (CC0): *RPG Audio*, *Impact Sounds*, *Interface Sounds*, *UI Audio*, *Digital Audio*.
  Covers most of the UI, pickups, coins, doors, impacts, footsteps.
- **OpenGameArt.org, CC0 filter**: creature sounds, ambience loops, some music.
- **Freesound.org, CC0 filter only**: water, wind, gulls, crickets, bells, crowd murmur, horse, creaking wood.
- *Needs your OK before use* (free but not CC0): Freesound CC-BY (needs a credit line per file), Kevin MacLeod /
  incompetech music (CC-BY), the yearly Sonniss GDC bundle (royalty-free, commercial use allowed, no credit needed).

## Done (2026-10-27)

Kenney CC0 recordings in: HitPhysical, HitCrit, HurtHero, EnemyDie, Pickup, Coin, UiTick, UiConfirm, UiOpen, UiClose,
DoorOpen, Gather, and the new footsteps (StepGrass / StepStone / StepWood / StepSand / StepDirt, `Scripts/Audio/Footsteps.cs`).
New, still synthesised (no match in the three Kenney packs): **Swing** (a whoosh on every melee swing), **Eat**, **HitMagic**.
Priority 2 from the same packs: **Lever** (metal latch / click), **Creak** (wood creaks), **Thud** (heavy wood impacts).
Left synthesised: TrapSpikes (mostly used slowed down as a ground eruption, a metal snap would not fit), Stairs, HeroDie,
BossRoar, TrapGas, Splash, Musket, Wail, Whisper, Sting, LevelUp / QuestDone / Victory — no match in these packs.
From OpenGameArt CC0 (2026-10-27): **Swing** (swishes), **BossRoar** (3 roars), **HeroDie** (2 screams), **Eat** (4),
**Splash** (2), **Wail** (5 ghost moans), and a new ambience **DesertWind** (the Sunscar by day, was silent).
Tried and dropped: Musket (the "shot" files are a short crack with no boom; the synth stays).
Still synthesised: Whisper, Sting, TrapGas, TrapSpikes, Stairs, HitMagic, LevelUp / QuestDone / Victory. Missing beds:
city crowd (no CC0 found), fire near braziers (needs positional loops).
Exact files: `Art/CREDITS.md`.

## Priority 1 — heard all the time

| Sound (enum) | Plays when | Now | Record / source |
|---|---|---|---|
| HitPhysical | any physical hit (DamageEvent), sieges, cocoons | noise burst + thump | sword/club on flesh & armour, 4 variants (Kenney Impact / RPG Audio) |
| HitCrit | critical hits, big cutscene blows, kraken | heavier burst + ring | heavier hit + metal ring, 3 variants |
| HitMagic | spell hits, holy bomb, chapel | rising tone | per school ideally (fire whoosh, frost crack, lightning zap, holy chime) — see "missing" |
| HurtHero | the hero takes damage | short falling tone | hero grunts, 4 variants (needs a voice; see voices) |
| EnemyDie | enemy killed | falling tone | generic body fall + per-creature death cry (see creatures) |
| Pickup | item picked up (19 call sites) | two-note blip | cloth/leather pickup rustle, 3 variants |
| Coin | trade, looting coins, storage | high ping | coin clink / purse (Kenney RPG Audio) |
| UiTick / UiConfirm / UiOpen / UiClose | menus, windows, fishing, skills | blips | Kenney Interface / UI Audio (wood + paper clicks suit the game) |
| DoorOpen | doors, gates, stashes (11 sites) | noise + creak | wooden door open, iron gate, chest lid: 3 separate clips |
| Gather | picking herbs, fishing, chores (13 sites) | rustle + tone | plant rustle / pick |
| Eat | eating, drinking (8 sites) | two crunches | bite/chew + gulp for drinks (2 clips) |

## Priority 2 — moments and places

| Sound (enum) | Plays when | Record / source |
|---|---|---|
| LevelUp / QuestDone / Victory | level-up, quest done, boss down | keep synth, or short recorded fanfares (lute/harp, OGA CC0). These are "game" sounds; the synth is acceptable. |
| HeroDie | the hero dies | death cry + body fall |
| BossRoar | every boss/elite entrance (42 sites) | per boss family: beast roar, undead moan, giant spider hiss, kraken bellow (4 clips) |
| Lever / TrapSpikes / TrapGas / Stairs | dungeons | lever clunk, spikes shooting up, gas hiss, footsteps on stone stairs |
| Creak / Thud / Splash | ghost ship, cutscenes (14/10/5 sites) | ship timbers creaking, heavy thud on deck, splash out of water |
| Musket | ghost ship spooks | flintlock shot |
| Wail / Whisper / Sting | ghosts, fright traps, sanity | ghost wail, whispers (needs voice), horror stinger (synth stinger may stay) |

## Priority 3 — ambience beds (loops, 30–90 s, stereo)

| Ambience | Used in | Record / source |
|---|---|---|
| Village | Ashvale, Homestead by day, cutscenes | birds + light wind, distant village life |
| Night | night in villages | crickets, owl, light wind |
| Cave | dungeons | cave room tone, water drips |
| Sea / SeaNight / SeaVoyage | Saltreach, the voyage | shore waves; calmer at night; open sea + hull creak + gulls on the voyage |
| Rain | rain weather | steady rain; a roof variant for interiors would help |

Missing beds that would lift whole chapters: **desert wind** (the Sunscar has no ambience of its own), **city crowd /
market murmur** (Vellmark, Ashvale market), **forge / fire crackle** near fires, braziers and the smithy, **harbour**
(rigging, water against piers) for Vellmark.

## Music (35 loops)

The music is composed per chapter and district in `SynthClips.Music` (chord progressions + melodies, each with its own
mode: plain major/minor in Ashvale, hijaz in the desert, dorian on the coast, G major in Vellmark). Choices:

1. **Keep the synth tunes, re-voice them**: render the same notes with sampled instruments (a free SoundFont such as
   *FluidR3 GM* (MIT) or *GeneralUser GS*) into .ogg files. Same music, real lute/flute/strings. Least risk.
2. **Replace with free recorded tracks** (OGA CC0, or Kevin MacLeod with credit). Better sound, but the chapter
   identities would change and fitting 35 slots is a lot of searching.
3. **Commission music** later (not free; outside the current rules).

Tracks by group: titles (Title, TitleDesert, TitleCoast, TitleVellmark, TitleHomestead); day/night (TownDay, TownDay2,
TownNight, DesertDay, DesertNight, CoastDay, CoastNight, VellmarkDay, VellmarkNight, HomesteadDay, HomesteadNight);
dungeons (Cave, CaveDeep, Temple, Canyon, GhostShip); fights (Boss, DesertBoss, Siege, VoyageBattle, Kraken);
travel (Crossing, Voyage, VoyageNight); Vellmark districts (VmHarbour, VmGuild, VmCrownHill, VmGardens, VmLowtown,
VmRookery).

## Missing entirely (no sound at all today)

1. **Footsteps**: the hero's are in (2026-10-27); NPCs and creatures still silent.
2. **Weapon swings**: in, synthesised whoosh (a recorded swoosh would be better); bow shots / arrow hits still missing.
3. **Spell casts** per school (fire, frost, lightning, holy, shadow) and their hits.
4. **Creature voices**: wolf howl/growl, rat squeak, spider hiss, goblin chatter, skeleton bone rattle, scorpion click,
   snake hiss, vulture cry, jackal yip, mummy groan, fishman gurgle, ghosts.
5. **Animals in the Homestead**: horse, chickens, the dog; birds in the forest.
6. **Equip / unequip**: armour clank, cloth, weapon sheath.
7. **Bells**: Vellmark's Bell Tower, the chapel; a shop door bell.
8. **Weather**: thunder with the rain.
9. **Water**: wells, fountains, the Homestead pond, the oasis pools.

## Voices

The NPC "babble" (per-chapter accents) is a deliberate style and can stay. Hero grunts (hurt, attack, death), the
ghosts' whispers and the creature cries need real voices: either free CC0 voice packs (OGA "voice" CC0 sets) or a
voice actor later.

## Suggested order

1. The lookup + fallback in `SynthClips`/`AudioDirector` (code only, no audio yet; nothing changes until files exist).
2. Priority 1 + footsteps + weapon swings from the Kenney packs (one afternoon, biggest gain).
3. Creature voices and ambience beds (Freesound/OGA CC0).
4. Decide the music route (1, 2 or 3 above).
