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
   - **Audit of the other chapters handed to the Chapter V session, 2026-11-08.**
   - **Vellmark done 2026-11-04** (Chapter V session; see the dev status): 11 shells and 72 pieces, visitors, opening
     hours. The user approved the renders; play-tested the same day. Still open:
     the audit of the other chapters' interiors.
   - **Chapter I (Ashvale) done 2026-11-09** (Chapter V session): its own counters for all five buildings, the Inn's
     tables and hearth, the Guild's bench and board, and its own pieces in place of 66 Kenney ones (24 Blender models,
     `AshvaleOwnInteriors`). The walls, floors and roofs were already Ashvale's own kit. Renders wait for the batch
     approval. Chapter IX's ruins get their own set later (the user).    - **Chapters II and III done 2026-11-09** (Chapter V session). Chapter II has no walk-in interiors (skipped, the
     user). Chapter III: the Warehouses and the chapel get Saltreach's own sea-stone walls instead of Ashvale's, the
     Town Hall gets models instead of boxes, and 75 fallen chairs get their model. EditMode 344/344.
   - **Chapters IV and V done 2026-11-09.** IV: the runtime primitive props were handed to the Chapter IV session (the
     user). V: the Catacombs get their own six decor pieces in place of Kenney's.
   - **Chapter VI done 2026-11-09:** the Crown Council Hall set (in the Pit, Wildwood and Westlands scenes) gets the
     Keep's own CK_ pieces instead of Ashvale's and Kenney's; its banners now hang inside.
   - **Chapter VII checked 2026-11-09:** it has no interiors beyond the Council Hall (done).
   - **Chapter VIII done 2026-11-09:** the hero's house in Emberfall gets its own Greyspine cabin, bed, hearth and
     chest instead of the forest kit's.
   - **Chapter IX done 2026-11-09:** the ruined Ashvale's five interiors get Ashvale's own furniture, damaged
     (knocked-over pieces, rubble, broken planks, scorch marks).
   - **Chapter X checked 2026-11-09:** no borrowed interiors; its visible primitives were handed to the Chapter X
     session (the user).
   - **Chapter XI checked 2026-11-09:** no building interiors. The Capital's primitive sewer, its borrowed glow fungus
     and the guards' stand-ins were handed to the Chapter XI session (the user).
   - **Chapter XII checked 2026-11-09:** its borrowed pieces and stand-ins were handed to the Chapter XII session.
   - **The audit is done (2026-11-09).** Still open: the renders for the batch approval (listed in the dev status),
     and the work handed to the Chapter IV, X, XI and XII sessions.
2. **Voice-over** (memory rule): only at the very end, once the whole story's text is final. Kokoro TTS is recommended.

## Done 2026-11-01
Jobs 13–30 were done in one go (see the dev status, 2026-11-01). The user approved Nyx's wounded eye (16) and the room
music (17) as they are. Still to see in a real play-through: the HDRI skies (18) and the people's sounds (20).

## Found, to fix (2026-11-02)
Jobs 31–36 (the trailer v1 findings) were done on 2026-11-04 by the cutscenes session; see the dev status.

From the planning session (2026-11-02):
38. **Shader warm-up** (handed to Publishment 2026-11-08; **postponed by the user the same day, nothing built**)**:** the full warm-up was replaced with a recorded shader-variant collection (2026-11-04; see the dev
    status). Two things are left:
    - Check by hand that a standalone DX11 build's `Player.log` is clean.
    - After long play-throughs, run **Ashvale › Shader Warm-up › Save Tracked Variants** again, so the collection covers
      more chapters.

## Animations: realistic and clear at a glance (review 2026-11-04; 39–48 fixed the same day)
**Handed out 2026-11-08** (the user: "perduok daryti"): 49, 52, 53 → Cutscenes; 50, 51 → the backlog session.
Found by the planning session's review: the code, the data and the clips in Unity, then checked in play. **Jobs 39–48
were fixed on 2026-11-04 with KayKit clips** (the user's order; see the dev status, "Animations fixed"). Left:

49. **Done 2026-11-08** (Cutscenes): nine own Blender moves (take hand, hug, hold from behind, hand over the eye, the cloak
    off, fishing, carrying, swimming, climbing up; the user approved them) on every body, used in the cemetery, the news,
    the Throne, Ashvale's assault and the Chapter IV buddy fisher. See the dev status.
50. **Built 2026-11-08** (backlog session): a new cobra made in Blender (`Blender/Cobra_Slither.blend` → `Cobra.fbx`), with
    11 spine bones on the ground and a rearing neck with the hood; `CreatureVisual.Slither` runs a wave down it.
    **Approved by the user 2026-11-08** (`Sheets/creature_motion.html`); play-tested live the same day.
51. **Built 2026-11-08** (backlog session): `Editor/CreatureKneeSplitter` cuts every legged creature's legs at the knee on
    import (26 models; wings and ghost arms stay whole); `CreatureVisual` bends the knees in step and folds them in a
    fall. **Approved by the user 2026-11-08** (same sheet).
52. **Done 2026-11-08** (Cutscenes): the Chapter IV rigs and Kael, Mira and Ysolde have the shared moves and the
    cutscene moves beside their own.
53. **Done 2026-11-08** (Cutscenes): 19 scenes with the new moves were recorded and watched: The Cemetery, The News,
    The Opening, She Stands in the Way, Ezra, The ghost ship, Ezra collapses, Kael, the semi-final, The Secret Room,
    The Way Down, The Crown, The Traveller's Last Fold, Across the River, Nyx's Map, The Old Wood, The Fen Fire,
    He collapses and The Fall. Four cameras were fixed: the cemetery hug, Kael at the stall, the crown being picked up,
    and Vaelor under Nyx's cloak. The other ~130 gallery scenes were not rewatched (picked by a code search for the new moves; the prologue's
    pickaxe and Wildwood's region cards with Varek sitting were not recorded).

## Chapters V–VII and floor 0 (the user's list, 2026-11-08; clarified with the planning session)
**Handed out 2026-11-08** (the user: "perduok daryti"): 54–56 → Chapter V; 57–66 → Chapter VI (VII's council change →
Chapter VII); 67 → Chapter VII.
**Chapter V:**
54. **Done 2026-11-08** (Chapter V; play-tested, EditMode 344/344; the Bones renders approved by the user 2026-11-09). **The dice den, as designed** (`ashvale-chapter5-story.md`, "Dice den"):
    - "Bones" in a Rookery basement, with a doorman, open at night;
    - 2 dice against the house, raise / stay / fold, ties to the house;
    - the full table screen with 3D dice and seated NPCs; your own table for a fee.

    It opens as a side quest:
    - townsfolk mention the place in their talk;
    - the quest "Try Your Luck" (new id) sends you there.
55. **Done 2026-11-08** (Chapter V: "The Irons", in the Gallery). **A cutscene after the tournament, before the chase.** The guards put manacles on the hero, he gets free and runs,
    and the chase begins. The player sees why the chase starts and why the hero's hands (skills, items) are locked.
56. **Done 2026-11-08** (Chapter V: "Taken" rewritten, ends in the cart at night; hand-off agreed with Chapter VI). **A new, clear capture cutscene** at the chase's end:
    - the dead end, with Captain Brannick Hask blocking the way and guards from both sides;
    - the hero is brought down and manacled;
    - he is marched to the prisoners' cart, which rolls off toward the Pit.

**Chapter VI** (the Pit):
62. **Background music for each floor zone.** Each of the design's 5 depth zones gets its own track, darker the deeper
    it goes, plus its own for floor 0 and the Bottom. New MusicKinds are appended to the end, and the user listens
    before they go in.
    *(2026-11-08: 11 CC0 candidates downloaded to `Docs/Ashvale/MusicCandidates/` (not to be committed); waiting for the
    user to listen and pick 7.)*

**Chapter VII:**
- **Done 2026-11-08** (Chapter VII, from 57): the opening council's messenger 1 now says "the Sword is still not
  found"; the council thinks the Traveler is in the Pit, and messenger 2 (the Shadow out, {epithet} with her) is the
  shock. Same four seats and shadows.
67. **Done 2026-11-08** (Chapter VII; the user chose a ~20° tilt instead of 45°, so the horizon stays in view; EditMode
    344/344). **The title backdrop for a Chapter VII save:**
    - the trees now glow as if it were day at night: make it a real night;
    - a **fixed camera** at a 45° angle over the forest, not moving;
    - a road through the middle, with NPCs travelling along it, and forest on both sides;
    - the mountains of Chapter VIII (the Greyspine) on the horizon.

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
