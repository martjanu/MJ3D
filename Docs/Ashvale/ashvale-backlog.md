# Ashvale – backlog

The work that is waiting. Gathered 2026-11-01 from the dev status and the plans. Newest first within each group.
When a job is done, remove it here and add a dated section to `ashvale-dev-status.md`.

**Rule (the user, 2026-11-01):**
- Jobs in this backlog are **never taken up automatically**. A session starts a backlog job only when the user tells it
  to.
- Adding to the backlog, or asking questions about a job, is fine.

## Waiting for the user's go-ahead
1. **Interiors: every chapter its own** (planned 2026-11-01): `ashvale-interiors-plan.md`.
   - Vellmark first: 11 buildings, each in its own gothic style, modelled in Blender. Today they use the Saltreach set.
   - Inside: staff, plus visitors who come and go by the clock and can be talked to.
   - Then audit every other chapter's interiors and give each its own set. Ashvale today reuses Saltreach counters and
     tables.
   - Renders are approved in one batch at the end. **The user will say when to start.**
2. **Voice-over** (memory rule): only at the very end, once the whole story's text is final. Kokoro TTS is recommended.

## Done 2026-11-01
Jobs 13–30 were done in one go (see the dev status, 2026-11-01). The user approved Nyx's wounded eye (16) and the room
music (17) as they are. Still to see in a real play-through: the HDRI skies (18) and the people's sounds (20).

## Found, to fix (2026-11-02)
From the trailer v1 recording (cutscenes session, 2026-11-02; the gallery clock was fixed the same day):
31. **The boxy hero:** in the Greyspine ("The Way Down") and the canopy, the hero's torso is a plain box. This breaks the
    "no blocky people" rule. Fix it before any Greyspine footage for the trailer.
32. **"The Ridge"** shows only fog and grass, not the Crown Mere, the island or the Keep.
33. **"She Stands in the Way":** the camera is inside a body for about 3 s.
34. **"Ruler's Day":** no crowd in the streets.
35. **"The Tree Leans":** without the night storm it plays as plain day (at least from the gallery).
36. **"The Opening"** waits for the Gravesong clicks, so the gallery's "Play all" stalls there.

From the planning session (2026-11-02):
37. **Stale story text** in `ashvale-world-story.md` (for Story line planning):
    - "The spine" still says the hero kills Vane at the end; now Vane is a puppet and Morwen Aldane is the final foe;
    - open question 3 (the Rogue's name and crime) is answered: Nyx Calloway, a stolen government secret;
    - "Proposed ideas" still lists things Chapter IX decided otherwise (Ashvale damaged, not razed; the betrayer is the
      Traveller's apprentice).
38. **Shader warm-up errors:** Unity logs `WarmupAllShaders` keyword-space errors (Wind Lit vs URP Lit). They come from
    `LoadingScreen.Boot()`, which since the DX12 crash fix runs the warm-up only on DX11/OpenGL. Check that a Steam
    build on DX11 is clean, and replace the full warm-up with a shader-variant collection if needed.

## For the user to do
3. **Steamworks:** create the achievements made since the last upload: Chapters VIII–IX (10), X (5), XI (6) and XII (7),
   with the same API names.
4. **Hand play-throughs.** Chapters IX, X, XI and XII were only driven or forced through by the build sessions. Each
   needs one run by hand: feel, difficulty, bugs.
5. **Listen to the music:** the Chapter X tracks (and later ones) in `Tools/listen_music.html` were never heard.

## Checks never done by hand
6. **Balance at level 90–95:**
   - Chapter IX's assault, the commander and Vaelor's lessons;
   - Chapter VII's road wardens against level 90;
   - Chapter X's spars and fall damage (fixed after the play test, not re-measured by hand);
   - Chapter XI's clocks and the wardens (34,000 HP each);
   - Chapter XII's ten shadow bosses at once, the governors, and Morwen.
7. **Frame timing in a standalone build** for Chapters X and XI (only measured in the editor).

## Polish (older)
8. Creature textures and normal maps; creatures are smooth flat-coloured builds.
9. Threading the synth music prewarm: each track takes about 0.7–1.3 s on the main thread at the title screen.
10. `CityChase` keeps its own link crossing; the shared `LinkJumper` refactor was skipped to leave Chapter V untouched.
11. A game-wide **difficulty option** before Steam (agreed as its own task in Chapter XI's design).
12. `Assets/Screenshots` holds old test screenshots (git-ignore or delete them).
