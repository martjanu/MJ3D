# Ashvale – backlog

The work that is waiting. Gathered 2026-11-01 from the dev status and the plans.

**Rules (the user):**
- Jobs in this backlog are **never taken up automatically**. A session starts a backlog job only when the user tells it
  to (2026-11-01).
- Adding to the backlog, or asking questions about a job, is fine.
- **The open jobs are always numbered from 1** (2026-11-18). When a job is done, remove it here, add a dated section
  to `ashvale-dev-status.md`, and number the rest again from 1. A new job takes the next number. The dev status and
  older notes use the old numbers; "(was N)" gives each job's old one.

## Waiting for the user
1. **Choose your hero from 10** (the user, 2026-11-18; was 74). When a new game is started, the player picks the hero
   from 10 characters: **5 men and 5 women**, each its own model made in Blender in the game's style (renders approved
   by the user before export). **Every one has its own, unique voice.**
   Open questions to settle with the user before it starts:
   - The story, cutscenes and dialogue call the hero "he" / "him" (and the epithet, the `{love}` placeholder and the
     romance lines assume a man). For the 5 women, these need a pronoun choice that runs through all 13 chapters'
     text.
   - The cutscenes and the Mixamo / own moves are set up on today's hero body. Every one of the 10 must play them
     (shared rig or retarget).
   - "Unique voices": today the hero speaks through the synth voice (`VoiceAccent`, a pitch per speaker). Does each
     character get its own synth voice now, or 10 distinct TTS voices in a later voice-over?
   - Old saves must still load: a save without a choice gets today's hero (a new save field, nothing renamed).
   - The title menu, the save slots and the Cutscene Gallery show the chosen hero.
2. **The Pit's music for each floor zone** (Chapter VI; was 62). Each of the design's 5 depth zones gets its own track,
   darker the deeper it goes, plus its own for floor 0 and the Bottom. New MusicKinds are appended to the end, and the
   user listens before they go in. 11 CC0 candidates are in `Docs/Ashvale/MusicCandidates/` (not to be committed);
   **the user picks 7.**
3. **Interiors: the batch approval** (was 1; plan `ashvale-interiors-plan.md`). Vellmark (approved) and the audit of
   every other chapter are done (Chapter V session, 2026-11-04 and 2026-11-09; see the dev status). Still open:
   - the user approves the renders in one batch (listed in the dev status; Chapter I's in
     `Blender/previews/av_own_*.png`);
   - the primitives and borrowed pieces handed to the Chapter IV, X, XI and XII sessions;
   - Chapter IX's ruins get their own set later (the user).
4. **Shader warm-up** (was 38; handed to Publishment 2026-11-08, **postponed by the user the same day**). The full
   warm-up was replaced with a recorded shader-variant collection (2026-11-04). Two things are left:
   - Check by hand that a standalone DX11 build's `Player.log` is clean.
   - After long play-throughs, run **Ashvale › Shader Warm-up › Save Tracked Variants** again, so the collection covers
     more chapters.

## For the user to do
5. **Steamworks** (was 3): create the achievements made since the last upload: Chapters VIII–IX (10), X (5), XI (6) and
   XII (7), with the same API names.
6. **Hand play-throughs** (was 4). Chapters IX, X, XI and XII were only driven or forced through by the build sessions.
   Each needs one run by hand: feel, difficulty, bugs. Also still to see in a real play-through: the HDRI skies and the
   people's sounds (from 2026-11-01).
7. **Chapter VII by hand** (left from the rebuild, 2026-11-10; was 68–73): one full run of the chapter, and its balance.
   The rebuild itself (food and water, hiding-place marks, the stars, the map's edges, 700 m regions, the mandatory
   tasks) is built; see `ashvale-chapter7-rebuild-plan.md`.
8. **Listen to the music** (was 5): the Chapter X tracks (and later ones) in `Tools/listen_music.html` were never heard.

## Checks never done by hand
9. **Balance at level 90–95** (was 6):
   - Chapter IX's assault, the commander and Vaelor's lessons;
   - Chapter VII's road wardens against level 90;
   - Chapter X's spars and fall damage (fixed after the play test, not re-measured by hand);
   - Chapter XI's clocks and the wardens (34,000 HP each);
   - Chapter XII's ten shadow bosses at once, the governors, and Morwen.
10. **Frame timing in a standalone build** for Chapters X and XI (was 7; only measured in the editor).

## Polish
11. A game-wide **difficulty option** before Steam (was 11; agreed as its own task in Chapter XI's design).
12. **Skill point balance** (the user, 2026-11-18). Balance the points the hero gets at each level up
    (`pointsPerLevel`, `startingAttribute`) and what they buy, across the whole game. Open question to settle with the
    user first: which points exactly (the attribute points, the skill upgrades, or both) and what feels wrong today.
13. **Item and model review** (the user, 2026-11-18). Go through the game's items and models. Open question to settle
    with the user first: what the review looks for (looks and style, stand-ins or borrowed pieces, icons that match the
    model, names and stats) and whether it ends in a review sheet (`Docs/Ashvale/Sheets`) for the user to go through.
14. **The game's wiki** (the user, 2026-11-18). Make a wiki for Ashvale. Open questions to settle with the user first:
    where it lives (a website, Steam guides, or in the game), what it covers (items, creatures, characters, places,
    quests, skills) and how much of the story it may give away.

## Done or removed (old numbers; the details are in the dev status)
- 2026-11-18: 2 (the Kokoro TTS voice-over) was taken off the backlog by the user.
- 2026-11-10: 68–73, the Chapter VII rebuild (what is left is job 7 above).
- 2026-11-08: 49–61 and 63–67 (animations, the creature cobra and knees, Chapters V–VII and floor 0).
- 2026-11-04: 8 (creature skins, approved), 9 (already done 2026-10-27), 10 (dropped by the user), 12 (old screenshots
  removed), 31–36 (trailer v1 findings), 39–48 (animations, KayKit clips).
- 2026-11-01: 13–30.
