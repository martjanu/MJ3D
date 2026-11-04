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
   - Renders are approved in one batch at the end.
   - **Started 2026-11-04** (the user's go-ahead); handed to the Chapter V session.
   - **Vellmark done 2026-11-04** (Chapter V session; see the dev status): 11 shells and 72 pieces, visitors, opening
     hours. The user approved the renders; play-tested the same day. Still open:
     the audit of the other chapters' interiors.
2. **Voice-over** (memory rule): only at the very end, once the whole story's text is final. Kokoro TTS is recommended.

## Done 2026-11-01
Jobs 13–30 were done in one go (see the dev status, 2026-11-01). The user approved Nyx's wounded eye (16) and the room
music (17) as they are. Still to see in a real play-through: the HDRI skies (18) and the people's sounds (20).

## Found, to fix (2026-11-02)
Jobs 31–36 (the trailer v1 findings) were done on 2026-11-04 by the cutscenes session; see the dev status.

From the planning session (2026-11-02):
38. **Shader warm-up:** the full warm-up was replaced with a recorded shader-variant collection (2026-11-04; see the dev
    status). Two things are left:
    - Check by hand that a standalone DX11 build's `Player.log` is clean.
    - After long play-throughs, run **Ashvale › Shader Warm-up › Save Tracked Variants** again, so the collection covers
      more chapters.

## Animations: realistic and clear at a glance (review 2026-11-04; 39–48 fixed the same day)
Found by the planning session's review: the code, the data and the clips in Unity, then checked in play. **Jobs 39–48
were fixed on 2026-11-04 with KayKit clips** (the user's order; see the dev status, "Animations fixed"). Left:

49. **Own clips for what KayKit has no move for** (the user chose: keyframes in Blender on the KayKit rig, in the game's
    style; the renders are approved in one batch). Until then these scenes still use the reach-out "Interact" move:
    - taking Nyx's hand and the hug (the cemetery);
    - the Vellmark mourners weeping, and the rebels pulling the statue down (the news);
    - Ezra holding Morwen from behind, and Nyx's hand over her lost eye (the Throne);
    - the cloak coming off (Ashvale's assault);
    - fishing (the buddy in Chapter IV).

    Also wanted: kneeling, carrying, swimming, climbing.
50. **The snakes can't slither.** The cobra model (also the tree viper, the Wildwood snake and the shadow snake) is one
    stiff coiled piece. It now winds from side to side as it goes, but a real slither needs a new snake in Blender: a
    long body with a bone chain.
51. **Creature legs are single rigid parts.** A swinging leg is now lifted off the ground, but it can't bend at the
    knee. Two-part legs (or rigged creature models with clips) would need the creature models redone.
52. **Not on the shared moves yet:**
    - the Chapter IV rigs (Ezra's Chapter IV body, the bone corsair and musketeer, the plank corpse, the Captain lich);
    - Kael, Mira and Ysolde, who are on other skeletons.

    They keep their old controllers. Walking still works for them, but not the new moves.
53. **Watch the cutscenes again** in the gallery. They use the new moves now (flowers laid low, Ezra falling forward,
    Vaelor lying down, kneeling by the dying, crouching by the fire, the pickaxe swings), but they have not been watched
    one by one.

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
11. A game-wide **difficulty option** before Steam (agreed as its own task in Chapter XI's design).

Closed 2026-11-04:
- 9 (synth prewarm on a worker thread) had already been done on 2026-10-27.
- 10 (`CityChase` onto `LinkJumper`) was dropped: the user chose to leave Chapter V's chase as it is.
- 12: the old `Assets/Screenshots` went to the Recycle Bin (the folder was already git-ignored).
- 8: the creature skins (triplanar fur, chitin, stone, scales and hide on all 36 creature FBX) were approved by the user
  from `Sheets/creature_skins.html`.
