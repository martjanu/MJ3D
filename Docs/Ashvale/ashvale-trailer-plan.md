# Ashvale – Steam trailers (planned with the user 2026-11-02; design only, nothing built)

**On hold (the user, 2026-11-02): trailer v2 is made once the whole game is finished.** The intro is built first.

Steam's page gets two videos:
1. **Trailer v2, the gameplay trailer**: the first video on the page (this doc).
2. **The Story trailer**: the world prologue's Steam version (`ashvale-prologue-plan.md`).

Trailer v1 (2026-11-02, cut from the Cutscene Gallery, no gameplay) stays as a draft. It is not uploaded.

## What the research says (web, 2026-11-02)
- **Valve:** the first trailer on the page should be mostly **gameplay**, seen from the player's view.
- **Steam autoplays it muted.** It must read without sound.
- **The first 5–10 s decide** whether people keep watching. No logos, no slow pans, no footage without the player acting.
- **60–90 s.** Hold each shot 3–5 s, because people skip along the progress bar looking for gameplay.
- **Start with the core loop.** Then show variety (places, abilities, enemies), then the big "content" shots from the
  midpoint on. Don't repeat any one thing more than about three times.
- **HUD on.** Make it clear what the player is doing in every shot.
- Steam builds a micro-trailer from six 1-second clips taken from across the video, so every stretch needs a striking
  moment.

## Decisions (the user, 2026-11-02)
- About **90 s**, 1080p (60 fps for gameplay).
- **Footage only from Chapters 0–VIII.** Nothing from IX on:
  - no burned Ashvale;
  - no camp, assault, Keep or Morwen;
  - no deaths;
  - nothing showing that Aldric is Vaelor.
- **No text except the end card:** ASHVALE + "Wishlist on Steam".
- **The user plays the footage** and Unity Recorder records it. The Cutscenes session sets up the recorder and a test
  save at each spot (the user's saves backed up and restored, as always).
- **Music: a new "Trailer" track** built on the title theme, rising:
  - calm at the start;
  - drums under the bosses;
  - one hit on ASHVALE.

  It is cut to the picture, rendered like the others with FluidSynth, and the user listens to it and approves it. It is
  only for the video, so no MusicKind is needed unless the game uses it too.

## Shot plan (draft, ~90 s, shots 3–5 s)
**A. The core loop, at once (0–15 s): Mossfang Hollow, Chapter I.**
- The hero walks into a cave room, and spiders swarm in.
- A sword combo, then a Fireball (Q), with hit-stop and damage numbers.
- Loot drops and is picked up, and a level-up glows.

**B. The loop again, somewhere else (15–30 s): the Sunscar temple or canyon, Chapter II.**
- Skills on the bar, a dodge, a key opens a door, a chest.

**C. Variety: one place per shot (30–55 s).**
- Chapter 0: dawn at the lake, the rod's line in the water.
- Chapter I: Ashvale's square, the guild board.
- Chapter II: crossing the desert in the heat.
- Chapter III: Saltreach's coast at night, fishmen.
- Chapter III: the Kittiwake at sea.
- Chapter IV: the ghost galleon's hold by lantern, the survival bars.
- Chapter V: Vellmark's streets and market.
- Chapter VI: the Pit's shaft.
- Chapter VII: the Wildwood while hunted (the search stars).
- Chapter VIII: the Greyspine in snow (the thermometer).

**D. The big moments, rising (55–82 s).**
- Bosses: the Giant Spider Queen, the sandworm bursting from the sand, the kraken's arms on the deck, the Crystal Golem.
- Vellmark: the arena tournament's crowd, gargoyle waves on the belfry.
- Companions fighting beside the hero (Ezra, Nyx), only where the story has them in Chapters IV–VIII.

**E. The end (82–90 s).** One hard hit → black → **ASHVALE** → "Wishlist on Steam".

## Before recording
- **The boxy hero torso** seen in the Greyspine and canopy scenes (trailer v1 findings) must be fixed before any
  Greyspine footage.
- Pick the spots and make one test save for each, with the hero's gear looking good (no starter rags in the late shots).
- Hide the editor/debug overlays. Keep the game HUD on.

## Open
- The exact shots, once the user has played and recorded the candidates (record more than needed, then cut).
- The Trailer track: render it and have the user listen.
- Who cuts the video. Trailer v1 was cut by the Cutscenes session with scripts.
