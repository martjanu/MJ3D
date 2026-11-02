# Ashvale – The world prologue (planned with the user 2026-11-02; design only, nothing built)

A cinematic before Chapter 0 that sets up the world and raises the problem without explaining it. Planning only:
building it belongs to the Cutscenes session, once the user says so.

## What the user wants
- Show the world: the ocean, the regions, mountains, plains, the desert, Vellmark, the jungle, and the seat of power.
  A little nature, so the player gets a feel for the world. Not everything has to be shown.
- Tell, briefly:
  - Before: **four councillors** shared the land. Each ruled his own part, and **the throne stood empty**, because there
    was no single ruler. They all coexisted.
  - **Experiments with the violet crystals** at last gave three artefacts.
  - **Someone unknown** took the artefacts, overthrew all four councillors, and **sat on the empty throne**.
- Raise a problem that isn't clear yet. Later in the game it turns out the one who overthrew them is not a good person.
- **Never show who she is.**

## Decisions (the user, 2026-11-02)
- About **80 seconds** (75–90 s; changed from 2 min by the user 2026-11-02, so the prologue + Chapter 0's opening give control within ~3 min), text cards over 3D shots (Cinzel, as in the other cutscenes). No voice; voice-over only at the
  final stage.
- The old power was **the old council** (it matches the already-built "Her past" scene in Chapter XII).
- **All three artefacts** are shown being made: the Sceptre of Shades, the Ember of Night (amulet), and Gravesong, the
  sword that rejects the hand holding it (she never tamed it; in Chapter XII it accepts the hero).
- **No name for the new ruler**, only a hooded figure. The player will assume it is High Sovereign Vane (his statue and
  posters are everywhere); Chapter XII reveals that Vane was a puppet and Morwen Aldane sat behind him.
- Plays for a new game, before Chapter 0's opening; skippable; goes into the Cutscene Gallery (standing rules).

## One intro, two uses: the game and Steam (the user, 2026-11-02)
The same intro is **Steam's promotional video** and the game's opening. In the game it ends on ASHVALE and Chapter 0
starts.
- **On the Steam page it is the second trailer, the "Story trailer".** The first is a gameplay trailer, as Valve
  recommends (trailer v2, still to plan).
- **Steam autoplays muted**, so it must work without sound: the cards carry the story.
- **The first 5–10 s decide** whether people keep watching, so it opens with a **cold open** (below), never a logo or a
  slow pan.
- Steam cuts a micro-trailer from six 1-second clips taken from across the video, so every part needs striking moments.
- **Two endings:**
  - **in the game:** ASHVALE → Chapter 0;
  - **the Steam version:** 10–15 s of quick gameplay flashes from across the chapters before ASHVALE, then a
    "Wishlist on Steam" card (~95 s in all).

## What is new and what is reused (the user, 2026-11-02)
The user: as much unique content as possible in the intro, nothing copied that needn't be. Blender models in the
game's style, with the renders approved by the user in one batch before export.
- **New: one world scene for the flight.** The whole land of Aldane from above, laid out as on the world map (plains
  and the lake, the Greyspine, the Sunscar, the Pale Sea, Vellmark, the jungle, the Capital island on the Crown Mere).
  Each place reads as itself, but it is its own model, not a copy of the chapter's scene.
- **New where nothing exists yet:**
  - the **four councillors** (four distinct people; today only a generic `V5_council` exists);
  - the **four high chairs** around the empty throne;
  - the **experiment workshop** (benches, tools, broken crystals, scorch marks);
  - the **hooded figure**.
- **Reused where it already exists:**
  - the Throne Hall from Chapter XII, as it was long ago (dust, the four chairs added);
  - the village from Chapter XII's "Her past";
  - the crystal mine from Chapter VIII.
- **The three artefacts:** the same models as in Chapter XII (the Sceptre of Shades, the Ember of Night, Gravesong), so
  the player recognises them in the final fight.
- **Built by the Cutscenes session**: the models, the scene, the "Prologue" music, the Gallery entry, and the Steam
  version.

## Shots (draft, ~80 s)
The card text is **final** (chosen by the user 2026-11-02, seven cards). The shots are still a draft.

**0. Cold open (~3 s).** A flash from the coup: shadows pouring through the Keep, Gravesong's violet flare. Hard cut to
black.

**1. The world (~20 s).** Short cuts at dawn, **2–3 s each, with movement in every shot** (birds, waves, sails, smoke,
banners):
- The plains and the lake (the hero's cottage too small to notice) → the Greyspine peaks in snow → the Sunscar desert →
  the Pale Sea with sails → Vellmark's walls and spires → the jungle canopy → the Capital island on the Crown Mere,
  its three walls.
- Card: *"Aldane. A land of sea and stone, sand and forest."*

**2. Four councillors (~18 s).**
- The Throne Hall: four high chairs around **an empty throne**, dust on its steps.
- Each councillor in his own part of the land, apart from the others.
- Villages left to themselves: a tax collector at a door, thin faces (a quiet hint of her motive, not a judgement).
- Cards: *"Four councillors shared it, each to his own."* · *"And the throne stood empty."* · over the villages:
  *"And between their borders, the people went hungry."*

**3. The experiments (~18 s).**
- Violet crystals cut from deep rock (like the Greyspine mine).
- A dark workshop: hooded hands, failures, a crystal cracking, a burst of shadow, a burnt bench.
- At last three things on a cloth: the sceptre, the amulet, the sword. A hand reaches for the sword; the blade flares
  and the hand jerks back.
- Card: *"Deep in the rock, someone found a power that should have stayed buried."*

**4. The coup (~14 s).**
- Night. The hooded figure takes the three artefacts.
- Shadows pour through the Keep's halls.
- The four councillors fall, one by one (seen in shadow and silhouette, no gore).
- Card: *"In a single night, the council fell."*

**5. The new ruler (~10 s).**
- The figure climbs the steps and sits on the empty throne, face hidden in the hood.
- A violet gleam under the hood; the four chairs stand empty now.
- Card: *"Aldane had a ruler at last."*
- Black → **ASHVALE** → Chapter 0's opening at the lake.

## Music and sound (the user, 2026-11-02)
- **A new track, "Prologue"** (a new MusicKind appended at the end of the enum; rendered like the others with
  FluidSynth by `Tools/render_music.py`; the user listens and approves it before it goes in). One ~80 s piece in three
  parts that follow the shots:
  1. **The world** (shot 1): the title theme, warm and wide: flute, strings.
  2. **The councillors and the empty throne** (shot 2): the same tune, thin and lonely: fewer instruments, slower.
  3. **The experiments and the coup** (shots 3–4): a low drone with **a hint of Morwen's theme** (from `Morwen` /
     `MorwenPast`), so the player recognises it in Chapter XII.
- **The ending:** at the violet gleam on the throne the music **stops**, a moment of silence, then **one low, heavy
  chord** when ASHVALE appears.
- **Real-world sounds** (standing rule) under the music: wind on the flight, waves at the sea, the city's bells,
  pickaxes on crystal, a crystal cracking, the shadow burst, the sword's flare, doors and footsteps in the Keep, the
  councillors falling, the figure's steps up to the throne and the creak of the seat.

## Echoes in the game (the user, 2026-11-02)
Good intros repeat each key clue two or three times in different forms, so a player who missed one catches another.
The prologue's three clues come back during the game (the places below are proposals; each still needs the user's OK
and the chapter session that builds it):
- **The four councillors and the empty throne:** a faded tapestry or mural of four chairs around an empty throne
  (Vellmark's City Hall or Cathedral, Chapter V); the four empty chairs still standing in the Throne Hall (Chapter XII);
  "Her past" opens on the same empty throne.
- **The hooded figure:** an old carving or painting of a hooded figure at the throne's side (Chapter XI's ruins, or the
  Keep's archives in Chapter XII), and in "Her past" the hood finally comes down: Morwen.
- **The violet crystals and the three artefacts:** already in Saltreach's violet night, the Greyspine mine (Chapter
  VIII) and Mire's crystals (Chapter XII). In the final fight, the three artefacts on the cloth from the prologue are
  the ones she uses; Gravesong's flare at her hand repeats when it accepts the hero.

## Fits with what is built
- Chapter XII: Morwen Aldane, mind control, the three artefacts, Vane the puppet, "Her past" (village, crypts, old
  council). The intro must match that scene's look (the council models `V5_council`, `V5_noble_m/f`).
- The violet crystals: Saltreach's violet night, the Greyspine mine (Chapter VIII), Mire's crystals (Chapter XII).
- Shown names: Aldane, the Crown Council. Never "World Government".

## Open (to settle before building)
- Whether the four councillors are given names (e.g. on a later grave or in the Keep's archives).
- How "Her past" in Chapter XII should echo the intro (the same empty throne and four chairs).
