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
1. **Shader warm-up** (was 38, then 4; Publishment). The full warm-up was replaced with a recorded shader-variant
   collection (2026-11-04). The standalone DX11 build check is **done** (2026-11-25: `Player.log` clean, see the dev
   status). One thing is left:
   - After long play-throughs, run **Ashvale › Shader Warm-up › Save Tracked Variants** again, so the collection covers
     more chapters.

## For the user to do
2. **Steamworks** (was 3): create the achievements made since the last upload: Chapters VIII–IX (10), X (5), XI (6) and
   XII (7), with the same API names.
3. **Hand play-throughs** (was 4). Chapters IX, X, XI and XII were only driven or forced through by the build sessions.
   Each needs one run by hand: feel, difficulty, bugs. Also still to see in a real play-through: the HDRI skies and the
   people's sounds (from 2026-11-01).
4. **Chapter VII by hand** (left from the rebuild, 2026-11-10; was 68–73): one full run of the chapter, and its balance.
   The rebuild itself (food and water, hiding-place marks, the stars, the map's edges, 700 m regions, the mandatory
   tasks) is built; see `ashvale-chapter7-rebuild-plan.md`.
5. **Listen to the music** (was 5): the Chapter X tracks (and later ones) in `Tools/listen_music.html` were never heard.

## Checks never done by hand
6. **Balance at level 90–95** (was 6):
   - Chapter IX's assault, the commander and Vaelor's lessons;
   - Chapter VII's road wardens against level 90;
   - Chapter X's spars and fall damage (fixed after the play test, not re-measured by hand);
   - Chapter XI's clocks and the wardens (34,000 HP each);
   - Chapter XII's ten shadow bosses at once, the governors, and Morwen.
7. **Frame timing in a standalone build** for Chapters X and XI (was 7; only measured in the editor).

## Polish
8. A game-wide **difficulty option** before Steam (was 10; agreed as its own task in Chapter XI's design).
9. **Skill point balance** (the user, 2026-11-18). Balance the points the hero gets at each level up
    (`pointsPerLevel`, `startingAttribute`) and what they buy, across the whole game. Open question to settle with the
    user first: which points exactly (the attribute points, the skill upgrades, or both) and what feels wrong today.
10. **Item and model review** (the user, 2026-11-18). Go through the game's items and models. Open question to settle
    with the user first: what the review looks for (looks and style, stand-ins or borrowed pieces, icons that match the
    model, names and stats) and whether it ends in a review sheet (`Docs/Ashvale/Sheets`) for the user to go through.
11. **The game's wiki** (the user, 2026-11-18). Make a wiki for Ashvale. Open questions to settle with the user first:
    where it lives (a website, Steam guides, or in the game), what it covers (items, creatures, characters, places,
    quests, skills) and how much of the story it may give away.

## Done or removed (old numbers; the details are in the dev status)
- 2026-11-25: a health bar over every monster in the game (ordered straight away by the user, never numbered here;
  backlog session).
- 2026-11-25: 3 (the interiors' batch approval, was 1): all renders approved, Chapter 0's own chest too.
- 2026-11-18: 2 (the Kokoro TTS voice-over) was taken off the backlog by the user.
- 2026-11-10: 68–73, the Chapter VII rebuild (what is left is job 6 above).
- 2026-11-08: 49–61 and 63–67 (animations, the creature cobra and knees, Chapters V–VII and floor 0).
- 2026-11-04: 8 (creature skins, approved), 9 (already done 2026-10-27), 10 (dropped by the user), 12 (old screenshots
  removed), 31–36 (trailer v1 findings), 39–48 (animations, KayKit clips).
- 2026-11-01: 13–30.
