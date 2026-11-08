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

## Chapters V–VII and floor 0 (the user's list, 2026-11-08; clarified with the planning session)
**Chapter V:**
54. **The dice den, as designed** (`ashvale-chapter5-story.md`, "Dice den"):
    - "Bones" in a Rookery basement, with a doorman, open at night;
    - 2 dice against the house, raise / stay / fold, ties to the house;
    - the full table screen with 3D dice and seated NPCs; your own table for a fee.

    It opens as a side quest:
    - townsfolk mention the place in their talk;
    - the quest "Try Your Luck" (new id) sends you there.
55. **A cutscene after the tournament, before the chase.** The guards put manacles on the hero, he gets free and runs,
    and the chase begins. The player sees why the chase starts and why the hero's hands (skills, items) are locked.
56. **A new, clear capture cutscene** at the chase's end:
    - the dead end, with Captain Brannick Hask blocking the way and guards from both sides;
    - the hero is brought down and manacled;
    - he is marched to the prisoners' cart, which rolls off toward the Pit.

**Chapter VI** (the Pit):
57. **The opening, in three parts:**
    - **The Crown Council, in shadow:** the representatives, faces unseen, talk about Ezra's escape and his killing of
      Vellmark's governor on Ruler's Day. They are worried about how to catch him again: at least the one who freed him
      has been thrown into prison.
    - **The ride:** Hask carries the manacled hero in the cart. Coming closer, the prison building looks small, and the
      hero jokes that it's tiny. Hask corrects him: don't underestimate it.
    - Right by the building a guard hits him over the head with something hard, and the screen goes black.
    - It goes on into the existing waking-up cutscene in the Pit.
    - The Gallery gets the new scenes.
    - **Story** (checked by Story line planning, 2026-11-08): it fits Chapter V. Ezra kills Lady Seraphine Dorr, the
      governor, in her box at the tournament final, thanks the hero and leaves through a teleport circle. Details:
      - the council calls Ezra "the Sword", and the hero by his epithet (`{epithet}`, known from the guild ledger);
      - one line about the circle ("a circle, the Traveller's work");
      - the same four seats and shadows as Chapter VII's council.
    - **Chapter VII's council changes too** (the user, 2026-11-08): its first messenger no longer brings Ezra's escape
      and the governor's death as news; he says "the Sword is still not found". The second messenger (the Shadow out
      of the Pit, and the hero with her) stays the shock.
58. **Talking with prisoners.** Every prisoner has 2–4 short lines:
    - why they're here, rumours about the Pit, Nyx, the Bottom and the government;
    - friendlier near the top, bitter deep down.

    Talking never changes whether someone attacks.
59. **Stronger prisoners, by depth:** about +25 % health and damage near the top, rising to +75–100 % in the deepest
    zone. The Balancing session sets the exact numbers.
60. **No attacks during cutscenes.** While a cutscene plays, no prisoner or NPC attacks, aims at or chooses the hero as a
    target. For 3 s after it ends they still hold off.
61. **Prisoners can attack the hero on the platform.** While he rides or stands on the platform, prisoners on the
    floors it stops at or passes can attack him.
62. **Background music for each floor zone.** Each of the design's 5 depth zones gets its own track, darker the deeper
    it goes, plus its own for floor 0 and the Bottom. New MusicKinds are appended to the end, and the user listens
    before they go in.
63. **The platform's stop times:**
    - with the hero on board, it leaves after **12 s**;
    - if anyone attacks him during the stop, the stop lasts **30 s**;
    - after **5 floors in a row** riding down with no attack, the stops shorten to **8 s**, until he is attacked again.

    The 12 s on boarding was already added on 2026-11-08 (`BoardedLeaveSeconds`). Check how it fits with the rest.
64. **The gas order:** `60 → 30 → 73 → 6`, then **78** (not 60 again), and **after 78 a random floor** every time.
    - Today: `PitTuning.heroOrder = { 60, 30, 73, 6 }`, repeating.
    - Old saves must keep working.
65. **Nyx climbs onto the platform** with a move (a jump or a climb up), instead of teleporting onto it.
66. **Floor 0:**
    - **Seen from the platform:** when you ride up, floor 0 must be drawn as it comes into view, with its guards and
      what's going on there. Today it isn't drawn until you arrive.
    - **Alone:** the guards stay as they are: they attack at once and kill you in one hit (by design). The only change
      is that you see them coming.
    - **With Nyx:** the escape cutscene starts **when the platform stops** at floor 0, after you have seen the floor and
      the guards. Today it starts at once.

**Chapter VII:**
67. **The title backdrop for a Chapter VII save:**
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
