# Ashvale – Chapter XII build plan: The Assault, part two: The Throne (2026-10-31)

From `ashvale-chapter12-design.md`. Everything agreed there is binding. Where an earlier part of the design conflicts
with "The user's revision, 2026-10-31" and the later answers, the revision wins: Vaelor dies in XI (so nobody loses an
arm), the last move is a mouse mash (not "hold to push"), and phase 2 has no injury scenes along the way.
**Approved by the user, 2026-10-31 ("Approve it"), with its Proposed items. Building started 2026-10-31.**
Items marked **Proposed** are Claude's choices for the user to confirm or change.
The hero is about level 100 here (the end of XI, after the wardens' XP).

**The user's answers, 2026-10-31** (these settle the plan's four questions):
- **The Throne Hall:** Level 4 is built at 1.6× the sheet's scale, with the same layout (§2).
- **Saves at XI's end:** Chapter XII opens with "The Traveller's Last Fold" as a memory (§A3).
- **The rename:** proper names only. "World Government" becomes "the Crown Council", and "Government Soldier" becomes
  "Crown Soldier". Plain "the government" stays (§13).
- **The montage:** compact sets in the Epilogue scene, with no loading between shots (§9a).

Two parts:
- **A**: the change to Chapter XI (already built): Vaelor dies breaking the Iron Gate's ward.
- **B**: Chapter XII itself, from the gardens at dawn to the cliff at sunset and the end of the game.

Not in this plan: **the hero's epithet** (the design's "The hero's epithet"). That is a separate, game-wide task. XII
only depends on it for a few lines (§B13).

---

# Part A: Chapter XI, Vaelor's death

## A1. What changes in the story
- **The ward's price:** the third ward stone breaks, and the Mage Towers' ward runs back up into Vaelor. It burns him
  out from the inside: violet fire in his veins, and his mana gone.
- **The meeting at the Iron Gate:**
  - he folds down to the gate one last time;
  - he lands badly and folds down onto the stones;
  - he dies in their arms.
  - Ezra still drops the gate behind them.
- **Three fight the wardens**: the hero, Ezra and Nyx.
- **Three push the Golden Gate open** onto the gardens. The ruler is at the window, as before.

## A2. The scenes and the fight (files that exist today)
| What | Where | The change |
|---|---|---|
| Vaelor's mission end | `Assault/VaelorMission.cs` (stage 3, the ward stones) | After the third stone: a short burn moment. Violet fire runs up his arms, he staggers and hides it ("It's done. Go."). The mission still ends when the ward breaks. |
| "Through the Iron Gate" | `Cinematics/AssaultNightScenes.cs` `ThroughTheIronGateScene` | Unchanged up to Nyx's drop. The rest moves to a new scene (below). |
| **New: "The Traveller's Last Fold"** (Proposed name) | same file, new class | His portal opens badly, flickering. He stumbles out, burned, and folds down at the gate. The three hold him. He gets a few last words: the ward, Wren, "finish it". He dies. Ezra closes his eyes, then drops the gate in anger ("Let the rest of them knock"). Nyx lays his cloak over him in the gatehouse's shelter. The three turn to the Golden Wall. |
| "The Bell" | `AssaultGovernmentScenes.cs` `TheBellScene` | Mire adds that the Towers' ward burns whatever breaks it: "The Traveller will not be folding anywhere again." |
| "The Wardens" | `TheWardensScene` | "Four rats in the rain" becomes "Three rats in the rain. Wasn't there a fourth?" |
| The wardens' fight | `Assault/WardensFight.cs`, `PartyBody.cs` | Three bodies: keys **1** the hero, **2** Ezra, **3** Nyx, Tab for the next. Key 4 and Vaelor's portrait are gone. Matches: Ezra takes the knight, Nyx the archer, and the hero's AI body the mage (the Lightbinder) whenever the player is in someone else. Balance: Vaelor's share of the damage is gone, so the wardens' health drops (Proposed: 42,000 → about 34,000 each), measured with the balance test. |
| "The Golden Gate" | `TheGoldenGateScene` | Three actors. Ezra's line becomes "Together, then. The three of us." Vaelor's line "The gardens. And the Keep." moves to Nyx. |
| The gallery | `CutsceneGallery.cs` | The new entry, and "Through the Iron Gate"'s description changes ("…and Vaelor out of the air, burning"). |
| The design doc | `ashvale-chapter11-design.md` | A dated section "The user's change, 2026-10-31": Vaelor dies, three fight the wardens. |

## A3. Old saves (ids never change)
- A new flag: `ch11_vaelor_fell` (set by "The Traveller's Last Fold"). No id is renamed or removed.
- **A save from before the Iron Gate** plays the new version as it comes.
- **A save made before the wardens' fight** (`ch11_alarm_seen` set) skips "Through the Iron Gate" today
  (`CapitalManager`). If `ch11_vaelor_fell` is missing, "The Traveller's Last Fold" plays first, then the wardens.
- **A save at XI's end** (`chapter11_done` without `ch11_vaelor_fell`): the player saw Vaelor alive at the Golden Gate.
  **Proposed:** Chapter XII opens with "The Traveller's Last Fold" as a memory ("The night before…"), then dawn in the
  gardens. This is one of the questions at the end.
- The XI achievements stay as they are. "Like Clockwork" still counts Vaelor's mission.
- **Tests:** the flag; the three old-save cases above; the fight with three bodies (keys 1–3, no Vaelor body).

---

# Part B: Chapter XII

## 0. What already exists to build on
| Need in XII | Existing system | From |
|---|---|---|
| Ezra and Nyx fighting beside the hero | `PartyBody` (AI bodies), `NyxCompanion`, the Three's skills (`Data/Skills/Capital`) | IX–XI |
| Boss fights, phases, telegraphs, the bar | `BossPhaseLogic`, `BossTelegraphs`, `EnemySkillSet`, `UI/BossBar` | all |
| Waves of guards | `MissionWaves` | XI |
| The governors and the ruler | the people `V5_c10_stroud`, `_graive`, `_mire`, `V5_c11_ruler`; `KeepWarSet`; `GovernmentLooks` | IX–XI |
| The ten bosses' models | Spider Queen (I); `Sandworm` and Giant Snake (II); the Moonbound (III); the Chaplain and `CaptainLich` (IV); the Crystal Golem (VIII); `V5_c9_commander` and the apprentice (`V5_c9_elin_mage` / `_lira_mage`, whichever the save has) (IX); `V5_c11_warden_knight` (XI) | I–XI |
| The crewmate | `HarbourCutscene.SavedBuddyId` (the save's crewmate), the parting where he goes to a desk | IV–V |
| The Water Gate leader | `CanopyStory.GateAldren` / `GateFenn` / `GateBram` | X |
| The dead of X, Wren | `V5_c10_dora`, `_merrow` and others; `V5_wren` | VIII, X |
| Vane's statue | the Vellmark statue | V |
| The Capital, the Golden Wall, the Keep's outside | `CapitalShape`, `CapitalLayout` | XI |
| Big scenes that stay committable | `MeshBank`, `ScenePacker`, `SceneScatter` (every new file under 10 MB) | XI |
| The end of the game | `StoryScreen.ShowGameComplete()`, the per-chapter statistics | 2026-10-31 |
| The Steam achievements | `Platform/Achievements.cs`, `achievement_icons.py` | VIII–XI |

**New systems XII needs** (the risky part, built and tested first):
1. **The shadow host** (`ShadowHost` + `ShadowPillar`): ten bosses at once, each tied to a pillar, and the pillars
   feeding her shield.
2. **The last move** (`GravesongMash`): the mouse mash against her resistance.
3. **The end of the save** (`GameEnd`): the auto-save before the epilogue, then no saving, and the slot marked as
   finished.

## 1. The chapter's frame
- **`ThroneStory`** (Proposed name) holds every id. **All ids are new and permanent.**
  - Flags:
    - `chapter12_started`, `chapter12_done`, `game_complete`;
    - `ch12_gardens_done`, `ch12_doors_open`, `ch12_hall_cleared`;
    - `ch12_stroud`, `ch12_caddoc_seen`;
    - `ch12_crewmate_found`, `ch12_graive`, `ch12_severine_seen`, `ch12_vault_opened`;
    - `ch12_kestrel`, `ch12_mire`;
    - `ch12_vane`, `ch12_clerk_seen`, `ch12_shadows_down`, `ch12_amulet`, `ch12_last_move`, `ch12_history_seen`,
      `ch12_crown`, `ch12_ezra_fell`;
    - `ch12_epilogue_saved`, `ch12_credits_seen`.
  - Arrivals: `ch12_gardens`, `ch12_great_hall`, `ch12_war`, `ch12_law`, `ch12_magic`, `ch12_throne`, `ch12_epilogue`.
  - Items: `item_c12_gravesong`, `item_c12_crown` (§11), `item_c12_vault_key`, the drops (§10).
- **`GameSession.BeginChapter12`:** XI's card → XII. Its "To be continued · Chapter XII" becomes Continue. The clock
  is set to dawn (05:40). The quest log is cleared except `q_ch12`, and the hero travels to the Keep at
  `ch12_gardens`.
- **The title:** the chapter check, and the save list's "Chapter XII · The Throne"; a finished save reads "The End"
  (§14).
- **The gallery's Chapter XII page.**
- **Saves (checkpoints):**
  - at the gardens' start;
  - after the Great Hall;
  - on arriving at each floor;
  - before the Throne Hall;
  - at the start of the final fight.
  - Dying restarts from the last checkpoint.
  - **Proposed:** dying in phase 2 restarts phase 2 (held in memory, not a save), so the player doesn't redo the ten
    shadows.

## 2. Scenes
Two new scenes, each built by its own builder (menu "Ashvale/Chapter 12/…"), packed with `MeshBank` /
`ScenePacker` so every file stays under 10 MB:

| Scene | Builder | What is in it |
|---|---|---|
| `Chapter12 Keep/Keep.unity` | `KeepBuilder` | The gardens (the avenue, the hedge maze and the chapel at the sides, the balconies, the Great Doors), and the Keep inside: the Great Hall, then Levels 1–4 from the approved sheets. The history sets stand off to one side (§8). |
| `Chapter12 Keep/Epilogue.unity` | `EpilogueBuilder` | The montage's places (§9), the cemetery, the cliff at sunset. |

- **The Keep follows the approved sheets** (`Maps/Keep/plan_1`–`plan_5`, `view_*`). Level 0, the Cisterns, is not on
  the agreed route, so it is not built (**Proposed**).
- **The floors** stand side by side in the scene (as the dungeon floors do), and the stairs are travel points with a
  fade. This keeps the camera and the occlusion simple. **Proposed.**
- **The Throne Hall's size:** on the sheet the hall is about 13 × 32 m. That is too small for three fighters and ten
  shadow bosses (the Spider Queen, the sandworm, the golem). **Proposed:** build Level 4 at about 1.6× the sheet's
  scale (a hall of about 21 × 52 m), with the same layout. This is one of the questions at the end.
- **Light:** dawn in the gardens; warm lamps and grey morning light from the windows inside; the rose window behind
  the throne; violet and black for the shadows.

## 3. The gardens at dawn, and the Great Hall
- **"Dawn in the Gardens"** (cutscene): the rain stops and the sky goes grey, then gold. The three walk up the avenue,
  and the Royal Guard forms up.
  - For a save that never saw it, "The Traveller's Last Fold" plays first, as a memory (§A3).
- **The avenue fight:**
  - Royal Guard halberdiers in white and gold, in pairs and squares;
  - crossbowmen on the Keep's balconies (`MissionWaves`-style spawns, telegraphed bolts);
  - the hedge maze and the chapel at the sides hold optional loot.
  - Ezra and Nyx fight beside the hero as AI (`PartyBody`). **The player controls only the hero.** They go down and
    get up again, as in XI.
- **The captain at the Great Doors** (a mini-boss, Proposed: "Captain Orrin Vell of the Royal Guard"): a halberd, a
  sweep, a shield bash, and calls for the crossbows. When he falls, Ezra smashes the Great Doors in ("The Great Doors",
  cutscene).
- **The Great Hall:** the guard pours in from the guard hall and the quarters in **waves** (Proposed: 3 waves, the
  last with a sergeant). Clear them to reach the Grand Staircase.

## 4. Level 1, War: Marshal Garran Stroud
- **"The War Council"** (cutscene): Stroud at the council table. Ezra sees Ser Caddoc in the Hall of Banners: "He's
  mine." They split.
- **Stroud, solo** (the hero alone):
  - heavy plate and a war-hammer: ground smashes, a charge, the table as cover;
  - he calls soldiers in from the Elite Barracks (waves at his health marks);
  - a battle-cry buff on himself and his men (telegraphed, broken by a stun or a hit to his back).
- **After he falls: "Ezra and Caddoc"** (cutscene, 20–40 s). The duel in the Hall of Banners; Ezra wins.
- Drop: one piece of XII's gear (§10).

## 5. Level 2, Treasury and Law: the archives, Lord Chancellor Cassius Graive
- **The archives** (the patrolled shelf maze from the sheet): the crewmate at a desk ("The Archives", cutscene).
  - He is the save's own crewmate (`SavedBuddyId`), in a clerk's coat.
  - He tells them **who she is and where**: Morwen Aldane, the last of the House of Aldane, behind the throne in the
    Sanctum. Only a clerk's key opens it, and only he has one.
  - He comes along, staying behind them.
- **The Vault** (optional, a secret door, as on the sheet): the crewmate shows the way. It holds gold, a chest and the
  record of the crystal shipments (lore). **Proposed.**
- **The Counting House:** a frightened paymaster buys the creature parts kept from XI and sells potions. This is the
  one trader in XII (**Proposed**; XI kept the parts "for XII").
- **"The Court"** (cutscene): Graive judges the hero from the bench. Nyx sees Mother Severine in the Interrogation
  rooms and goes for her.
- **Graive, solo:** no weapon, law magic:
  - **"Verdict" marks**: a circle closes on the hero; if he is still inside when it ends, chains hold him for a moment;
  - **a court of spectral jurors**: summoned spirits that cast while he hides behind the bench; kill them to break his
    shield.
- **After he falls: "Nyx and Severine"** (cutscene, 20–40 s): chains and brand against daggers; Nyx wins.

## 6. Level 3, Magic: Kestrel Dunne, then Archmagister Lucan Mire
- **"The Stairs"** (cutscene): battle-mages come up from below; Ezra and Nyx hold the stairs, and the hero goes on
  alone.
- **Kestrel Dunne** (the hero's own fight, in the Crystal Chamber): young and fast, violet lightning, blinks. The
  crystals in the room shield her until they are broken (the sheet's note).
- **Mire** (under the Observatory's dome; the stars turn with the fight):
  - violet crystal spells;
  - crystals grow from the floor and fire at the hero;
  - he hides behind them, so the hero has to break them to reach him.
  - When he falls, the Wardstones go dark and the way to the Throne opens (the sheet's note).

## 7. Level 4, the Throne
### 7a. Aurelian Vane
- He fights from the throne behind the Royal Guard and falls fast.
- **"The Face"** (cutscene): he begs. He was only the face; he never chose anything. They leave him alive (Proposed:
  Nyx ties him to the throne's foot; the epilogue shows him led away).
- The door behind the throne won't open.

### 7b. "The Clerk" (cutscene, the design's order)
1. The crewmate unlocks the Sanctum's secret door and goes in alone. The others hide by the door.
2. He speaks formally: news about the government, the present situation, a report.
3. She lets him talk, then sees he is babbling and making it up.
4. She burns him with the black flames. Only ashes are left.
5. The hero, Ezra and Nyx burst in.
6. She walks out of the Sanctum into the Throne Hall, raising the **Sceptre of Shades**. The ten **pillars** rise
   along the hall's columns, black flames on top, and her **shield** forms.
7. The bosses come up out of the shadows, all ten at once.
8. The fight begins.

### 7c. Phase 1: the shadow host (`ShadowHost`, `ShadowPillar`)
- **The ten shadows**, all at once (the user):
  1. the Giant Spider Queen (I);
  2. the great sandworm (II): it breaks up out of shadow pools in the floor;
  3. the Giant Snake (II);
  4. the Moonbound (III): it swims through the air;
  5. the Chaplain (IV);
  6. the Captain, the lich (IV);
  7. the Crystal Golem (VIII);
  8. the Commander (IX);
  9. the apprentice spy, with chain magic (IX); she wears whichever face the save's apprentice had;
  10. the Golden Knight, a Golden Gate warden (XI).
- **How they look:** each is its original model in a shadow form: black, a violet rim light, black flames licking off
  it. No new models are needed (the `ShadowForm` material and VFX).
- **How they fight:** each has 2–3 of its own signature moves, on `EnemySkillSet` and `BossTelegraphs` (the Queen's
  poison spit and lunge, the worm's eruption, the Chaplain's light, the lich's bolts, the golem's slam, the apprentice's
  chains…). **Proposed:** the original phase scripts aren't reused, because they need their own arenas.
- **Readable with ten at once** (Proposed):
  - an **attack-token rule**: at most three shadows attack the hero at the same moment, and the rest go for Ezra and
    Nyx or circle;
  - every telegraph is shown clearly;
  - the boss bar shows her shield, with ten notches, plus the nearest shadow's own bar.
- **Stronger than the originals** (the design), tuned with the balance test at level 100.
- **The pillars:** each shadow is tied to one pillar. When a shadow falls, its pillar **cracks and collapses** (stone,
  black flame going out, a real-world crash), and her shield weakens one notch.
- **Morwen in phase 1:** she stands behind her shield and never uses her own hands. The sceptre lifts and points.
  **Proposed:** now and then a mind-control flash on Ezra or Nyx (a moment where they stand dazed).
- Ezra and Nyx are AI, and they are clever: they dodge telegraphs and pick their moments (`PartyBody` with dodging
  added).

### 7d. Phase 2: the Ember of Night
- When the last pillar falls and the three close in: **"The Ember of Night"** (cutscene). She activates the amulet,
  black fire pours out of it, and she becomes **somewhat monstrous**: taller, the robe turning to black flame, violet
  crystal growing through her hands.
- **A hard fight against all three** (her own theme): black-flame waves, crystal spears, a grab, a mind-control pull.
  **No injury scenes along the way** (the user).
- At a fixed health mark (Proposed: 15 %), never left to chance: **"The Opening"** (cutscene):
  1. Nyx makes a shadow strike to draw her attention, and hurts her.
  2. She counters at once and tries to finish Nyx. She catches only the eye; Nyx jumps back. **Nyx loses an eye.**
     From here on Nyx wears her scarred model with that eye shut.
  3. Ezra jumps her from behind and holds her with all his strength, so she can't use her hands.
  4. She blazes with black flames, which burn Ezra terribly. He holds on.
  5. Gravesong lies where it fell from her hand (or hangs at her side). It calls to the hero.

### 7e. The last move: Gravesong (`GravesongMash`)
- The sword **accepts the hero**.
- The prompt: **click the mouse many times**. Her resistance pushes back, and the blade goes in a little with each
  click.
  - **Proposed:** it can't be lost. If the player stops, the blade slowly slides back out until clicking starts again.
    Gamepad: the attack button.
- The blade goes through **the Ember of Night** and through her, and **all her magic is cancelled**. Music: silence.

### 7f. Her past: "Morwen" (the 3D history scenes, §8)
- Pierced, she puts her hand on the hero's head, more a side effect of the spell than an attack. The hero sees her
  past (§8).
- When it ends, she falls and dies.

### 7g. The crown, and Ezra
- **"The Crown"** (cutscene): her crown falls and rolls. The hero picks it up and puts it on: "Okay. It's time for us
  to do all this: to change this life, our land."
- **"Ezra"** (cutscene, the crown comes first, as the user decided):
  - Ezra is burned all over, burned through, and coughing;
  - he smiles at the crown;
  - he stumbles and falls on his side;
  - his last words: thanks for the whole journey, for what they lived through, for the goals they reached, and that
    they should go on;
  - he dies.
  - Only Nyx (one eye) and the hero are left standing.
- **The auto-save** (§14), then the epilogue.

## 8. The history scenes in 3D (her past)
Real scenes, played in sets built off to the side of the Keep scene, with a violet "memory" grade, her voice over
them, and the hero's view. **Proposed** beats (the lines are written while building):
1. **Her youth:** a girl of the House of Aldane in the old kingdom's half-ruined palace. Her family was pushed aside
   long ago. She sees the old government's tax men take a village's winter bread.
2. **Her goals:** a young woman with the old kingdom's carvings (the ones seen in XI's ruins). She means to end the
   hunger and the petty wars, and to make one land out of many.
3. **The crypts:** she raises the old kingdom's bones with weak necromancy. They are slow undead, they crumble, and
   she fails.
4. **The crystals:** the violet crystals (the VIII mine). Her magic becomes strong; the shadows come.
5. **The coup:** the shadows sweep the old council out of this same Throne Hall. She sets Aurelian Vane on the throne
   as the face, founds the Crown Council, and keeps her hand on every mind she needs.
6. **The wrong paths:** the Pit, the bounties, Ashvale burned. Her intentions were good, but she chose control.
- The hero takes it to heart: the same goals, by other means (his line in "The Crown").
- **Sets:** the palace ruin, the crypt, the mine, and the Throne Hall as it was. They reuse the kits where they fit
  (VIII's mine, XI's ruins, the Keep).
- **New people:** Morwen as a girl, as a young woman, and at about forty; the old council (Proposed: noble robes on
  existing people).

## 9. The epilogue (`Epilogue.unity`)
### 9a. The news montage
- **Proposed:** each place is a compact set in the Epilogue scene, built from that chapter's own kit, so the montage
  runs without loading screens. The other way, loading each real scene for a few seconds, is one of the questions.
- The shots:
  1. bells, riders and runners: the news travels;
  2. **Vellmark**: the believers weep, and Aurelian Vane's statue is pulled down;
  3. **Saltreach** and **Emberfall** (VIII): people come out; the rebels celebrate;
  4. **the Pit and the prisons**: the doors open, and the prisoners walk out into the light;
  5. **the desert, Sunwell** (II).
  - Proposed: Vane led away in chains, in one shot.

### 9b. The cemetery
- Many plain graves: the rebels, the dead from the prisons, the good characters.
- **Named graves:**
  - Chapter X's dead: Dora, Tomas, Agna, Merrow;
  - the Water Gate leader (the save's choice in X: Aldren, Fenn or Bram; Aldren in saves without one);
  - the crewmate's empty grave (only ashes were left), with his name from the save.
- The two walk past the graves toward the horizon.
- At the very end, apart from the others but side by side: **Ezra's and Vaelor's graves**. **Wren** is at her
  brother's.
- Nyx and the hero lay flowers, and look at the horizon.
- Nyx just stands there. The hero takes her hand and hugs her; Nyx cries and leans into him, among the graves.
- They walk out of the cemetery.

### 9c. The cliff at sunset
- The two on a rock, a cliff in the mountains, looking at the horizon in warm light over the land, leaning on each
  other. A little romance.
- **The credits** start over it (**Proposed:** a rolling credits screen from the title's Credits content: MJStudio,
  the free assets, the fonts, the tools).
- After the credits: `StoryScreen.ShowGameComplete()` (every chapter's numbers), then the title.

## 10. Gear
- **Proposed:** a small last tier, one step above XI's Capital gear, since the game ends soon after:
  - Stroud: a war-hammer; Graive: a robe; Kestrel: a staff; Mire: an amulet. One piece each, boss drops.
  - The Royal Guard drop potions and gold, and rarely a piece.
- **Gravesong** (`item_c12_gravesong`): taken at the last move, kept in the pre-epilogue save. **Proposed:** a
  legendary sword that uses the hero's highest attribute, whatever his role ("it has a will of its own").
- **The crown** (`item_c12_crown`): a head-slot item he wears in the epilogue. **Proposed.**

## 11. Models (Blender, in the game's style; renders for the user's approval in one batch at the end)
- **The Keep kit:**
  - walls, floors, columns, doors, the Great Doors (whole and smashed), the Grand Staircase, balconies;
  - the war council room (from `KeepWarSet`), the Hall of Banners, the courtroom bench and benches, the archive
    shelves, the Vault's door, the Observatory's dome and its telescope, the throne, the rose window, the Sanctum.
- **The gardens kit:** the avenue, hedges and the hedge maze, the chapel, statues, fountains, the Keep's front with
  its balconies.
- **The pillars:** a black-flame pillar, whole, cracked and collapsed (one model, ten placements).
- **People:**
  - the Royal Guard halberdier, the captain at the doors;
  - Ser Caddoc, Mother Severine, Kestrel Dunne;
  - Aurelian Vane in person;
  - the spectral juror;
  - Morwen's monstrous form (phase 2);
  - **Nyx with the scarred face** (one eye shut), used from "The Opening" to the end;
  - **Ezra burned** (Proposed: a charred material on his model, with smoke, not a new mesh);
  - the crewmate's clerk coat, for each crewmate the save can have;
  - the history: Morwen as a girl, a young woman and at about forty; the old council.
  - The XI crossbowman is reused on the balconies.
- **Props:** Gravesong, the Sceptre of Shades, the Ember of Night, the crown, grave markers and named headstones, a
  bouquet, the cliff's rock, ropes on Vane's statue.
- **No new boss models:** the ten shadows use their originals in shadow form.
- **Stand-ins until the batch is approved** (as in X and XI), all replaced before "done". **No cube fires and no
  primitive props:** every fire is real VFX, and every falling or breaking thing is a model.

## 12. Cutscenes (all into the gallery, Chapter XII's page)
1. (XI) The Traveller's Last Fold.
2. Dawn in the Gardens.
3. The Great Doors.
4. The War Council.
5. Ezra and Caddoc.
6. The Archives.
7. The Court.
8. Nyx and Severine.
9. The Stairs.
10. The Face.
11. The Clerk.
12. The Ember of Night.
13. The Opening.
14. Gravesong.
15. Morwen (her past).
16. The Crown.
17. Ezra.
18. The News.
19. The Cemetery.
20. The Cliff.
- **Real-world sounds** in every one, and in play: halberds and crossbow bolts, the Great Doors splintering, armour,
  the war-hammer on stone, chains, paper and the archive's shelves, crystal growing and shattering, the pillars
  cracking and crashing, black flames roaring, the crown hitting the floor and rolling, the blade going in, ash
  falling, bells, cheering, the statue's crash, prison doors, gravel underfoot, flowers set down, wind on the cliff.

## 13. The rename, and the epithet dependency
- **"World Government" → "the Crown of Aldane" / "the Crown Council"**, in the shown text only. Ids, class names and
  flags stay.
  - Today the literal "World Government" appears once in shown text (the town crier, `HomecomingScenes.cs`), and the
    enemy name "Government Soldier" (`c9_soldier`) once. Proposed: "the Crown Council" and "Crown Soldier".
  - Plain "the government" appears in about 34 files. **Proposed:** it stays, since it is still a government. This
    is one of the questions.
  - A test scans the shown strings (code and assets) for "World Government".
  - The docs get a note on the new names. Earlier design text stays as written.
- **The hero's epithet** (a separate task) is a **dependency for the ending lines**: the news montage, the cemetery,
  and the governors' and Morwen's lines.
  - **Proposed:** these lines are written with the hero's name now, and each place that should use the epithet is
    marked in the code (`// epithet:`), so the epithet task can swap them in.

## 14. Saving at the end
- **The auto-save:** right after "Ezra", before the epilogue (`ch12_epilogue_saved`). It holds Gravesong and the
  crown. Loading it replays the epilogue (the design).
- **After the credits the save ends:**
  - saving is blocked from the epilogue on ("The story is over");
  - after the credits, that same slot gets `game_complete` and nothing else changes;
  - **Proposed:** the slot then reads "The End". Loading it replays the epilogue from the auto-save.
  - To play on, the player loads an older save.
- The user's saves are never touched by tests (§17).

## 15. Music (FluidSynth, as before; the user listens before they stay)
New `MusicKind`s, appended only:
- **`Keep`**: the floors, grand and tense, with organ, low choir pads and timpani. **Proposed:** one piece in layers
  that rise floor by floor (as the Wildwood's three layers do); the gardens and the Great Hall use the first layer.
- **`ShadowHost`**: phase 1, a dark choir and drums.
- **`Morwen`**: phase 2, her own theme, broken and fast. **Silence** at the last move.
- **`EzraFarewell`**: Ezra's death, quiet, a slow version of the Three's theme (strings, solo flute). **Proposed:**
  the game has no separate Three's theme yet, so the motif is written here and used slow; the user hears it first.
- **`Montage`**: hopeful, rising strings, with the warm Canopy tune returning.
- **`Cemetery`**: piano and strings, sad and soft.
- **`FinalTheme`**: the full title theme, warm, for the cliff and the credits.
- The history scenes: **Proposed:** a slow, low version of `Morwen`.

## 16. The title backdrop, achievements
- **The title backdrop (Proposed):**
  - **a save in XII:** the gardens at dawn, the Keep rising behind the avenue, the gold light coming up; a still
    camera with a slow sway; the first layer of `Keep`.
  - **a finished save ("The End"):** the cliff at sunset, the two figures small against the light; `FinalTheme`.
- **Achievements**, hidden until earned (names **Proposed**):

  | Id | Name | When |
  |---|---|---|
  | `ACH_GREAT_DOORS` | "Uninvited" | the Royal Guard's captain falls and the Great Doors break |
  | `ACH_THREE_SEATS` | "Three Empty Seats" | Stroud, Graive and Mire beaten |
  | `ACH_CROWNS_PURSE` | "The Crown's Purse" | the Vault opened (optional) |
  | `ACH_TEN_SHADOWS` | "Ten Shadows" | every pillar down in one try (no death in phase 1) |
  | `ACH_GRAVESONG` | "Gravesong" | the last move |
  | `ACH_CHAPTER_12` | "The Throne" | `chapter12_done` |
  | `ACH_THE_END` | "The Long Road" | the credits seen: the whole story |

  - Steam icons from `achievement_icons.py`. The Steamworks entries are the user's to add.

## 17. Order of work
1. **Part A, Chapter XI's change:** the burn moment, "The Traveller's Last Fold", the Bell's line, the wardens with
   three, the Golden Gate, the gallery, the design doc, the old-save cases. Tests, then a driven run of XI's end.
2. **The new systems on a test map:** `ShadowHost` / `ShadowPillar` (the token rule, pillars ↔ shield),
   `GravesongMash`, `GameEnd` (the auto-save, the blocked saving, the finished slot). EditMode tests first.
3. The frame (§1): ids, `BeginChapter12`, the title, the XI card → XII, the gallery page, the checkpoints, the rename.
4. The Keep scene skeleton: the gardens, the Great Hall, Levels 1–4 (Level 4 at the agreed scale), NavMesh, the
   floors' travel points.
5. The gardens and the Great Hall: the guard, the crossbows, the captain, the waves; Ezra and Nyx as AI.
6. The floors in order: War (Stroud), Law (the archives, the crewmate, the Vault, the trader, Graive), Magic
   (Kestrel, Mire); the lieutenants' duel scenes.
7. The Throne: Vane, the Clerk, phase 1 with the ten shadows, phase 2, the Opening, the mash.
8. The history sets and "Morwen".
9. The crown, Ezra, the auto-save; the Epilogue scene (the montage, the cemetery, the cliff), the credits, the game's
   end.
10. The cutscenes' polish and every real-world sound.
11. Blender: the kits, the people, the props. **One batched approval**, then export and swap the stand-ins.
12. Music, the title backdrops, the achievements and their icons.
13. Balance at level 100 (the paper model and driven fights), the whole chapter end to end from a Chapter XI save, the
    review sheets (with models.html), the dev status, a commit message.
- **Proposed:** no review stops along the way, as in XI (work without stopping). The Blender renders and the music
  come to the user in one batch at the end.

## 18. Done means
- Chapter XI's change and Chapter XII play end to end (from an XI save, and from a save at XI's end).
- Every new cutscene is in the Cutscene Gallery.
- EditMode tests all pass. New ones cover:
  - the ids, and XI's old-save cases;
  - the wardens' fight with three;
  - the shadow host (ten tied to ten pillars, the shield's notches, the token rule);
  - the mash;
  - the epilogue's auto-save holding Gravesong, the blocked saving, the finished slot;
  - the crewmate's and the Water Gate leader's names from the save;
  - no "World Government" in the shown text;
  - the title's labels for XII and "The End";
  - the scene files under 10 MB.
- The user's saves are backed up before every play test and byte-identical after; the remembered slot points at a real
  slot; the editor is left on Title.
- The dev status is updated, and a commit message suggested. No push.

## 19. Size and risk
- **About the size of XI:** two scenes, about 30 new models (more kit pieces, fewer creatures), 20 cutscenes, 7
  music tracks.
- **The risks:**
  - **Ten bosses at once:** readability and frame time. The token rule and the shadow form (one shared material,
    pooled VFX) are built and measured first.
  - **The Throne Hall's size** (the question below).
  - **Ezra and Nyx dodging** well enough to look clever: an extension of `PartyBody`.
  - **The end of the save:** it must never damage the slot. It is tested on a test slot only.

## 20. Built (2026-10-31 – 11-01), steps 1–13 in one go
- **Part A, Chapter XI:** the ward's price at the end of Vaelor's mission (`VaelorMission.WardsPrice`); "Through the Iron
  Gate" now ends on "Where's the Traveller?"; the new **"The Traveller's Last Fold"** (`TravellersLastFoldScene`, also
  told as a memory in the Keep's gardens); Mire's line in "The Bell"; "Three rats in the rain"; the wardens' fight with
  three (keys 1–3, Tab; the hero's body takes the Lightbinder; 34,000 each); "The Golden Gate" with three. Flag
  `ch11_vaelor_fell`; `CapitalManager` plays his death first for a save made before the wardens; the design doc §16.
- **Code (`Scripts/Throne/`):** `ThroneStory` (ids), `ShadowHostLogic` + `MashLogic` (pure), `GameEnd`, `KeepManager`,
  `KeepPoint`, `KeepAlly` (Ezra and Nyx: share-of-health blows, they read `TelegraphAnim.Live` and step out),
  `KeepCrewmate`, `BalconyShooter`, `KeepBossSkills` (captain, Stroud, Graive + jurors, Kestrel, Mire + crystals, Vane),
  `ShadowForm`, `ShadowPillar`, `ShadowBoss` (ten kinds, the token rule), `ShadowHost` (phases, retry per phase),
  `MorwenBoss`, `GravesongMash`, `ThroneProps`, `EpilogueManager`, `EpilogueGraves`; `UI/CreditsRoll`.
- **Cutscenes (20, all in the gallery's Chapter XII page):** `ThroneScenes.cs`, `ThroneFinaleScenes.cs`,
  `EpilogueScenes.cs`. "The War Council" is named **"The Marshal"** (IX already has a "War Council").
- **Scenes:** `Editor/WildwoodBuilder.Keep.cs` → `Scenes/Chapter12 Keep/Keep.unity` (gardens, Great Hall, Levels 1–4,
  Level 4 at 1.6×, the history sets); `WildwoodBuilder.Epilogue.cs` → `Epilogue.unity`. All files under 10 MB.
- **Frame:** `BeginChapter12` (dawn, 06:12), `CurrentChapter` 12, the XI card's Continue, saving blocked after the
  pre-epilogue save, the title (a XII save: the gardens at dawn, `Keep` music; a finished save: "The End", the cliff,
  `FinalTheme`), 7 achievements, the rename ("By order of the Crown Council!", "Crown Soldier").
- **Gravesong:** `ItemDefinition.bestAttribute` (it scales with the highest of Str/Dex/Int).
- **Music:** 10 tracks rendered with FluidSynth (`Keep`, `KeepRising`, `KeepSummit`, `ShadowHost`, `Morwen`,
  `MorwenPast`, `EzraFarewell`, `Montage` on the Canopy's tune, `Cemetery`, `FinalTheme` on the title's chords);
  `Tools/listen_music.html` regenerated (65 tracks).
- **Models (Blender, approved by the user 2026-11-01):** `Blender/tools/ch12_people.py` → 12 people
  (`previews/ch12_people.png`); `ch12_props.py` → Gravesong, the Sceptre, the pillar's three drums, the Great Doors whole
  and smashed, the throne, the rose window, the crown, the Ember of Night, the crystal spike, the bouquet
  (`previews/ch12_props.png`); achievement icons (`previews/achievements/sheet_ch12.png`). **Exported already** so the
  chapter could be tested with them; approved as they are.
- **Tested:** EditMode 304/304 (new `ThroneTests` 11, 3 more in `AssaultTests`). Driven in play from a level-100 test
  game: the memory → dawn → the avenue's waves and the captain → the doors → the hall → Stroud and Caddoc → the archives,
  the Vault, the court, Severine → Kestrel and Mire → Vane, the Clerk → the ten shadows (pillars falling, the shield's
  notches, three on the hero) → the Ember → the Opening and the mash → her past → the crown → Ezra → the save before the
  epilogue (Gravesong and the crown in it) → the news, the cemetery, the cliff, the credits → the end screen, the slot
  marked "The End", saving blocked. XI's end from a save before the wardens: his death, three against three, switching,
  the Golden Gate. The user's saves were byte-identical after.
- **Not done / limits:** no clerk's-coat models (the crewmate wears his own look); no Observatory dome model (open
  sky); the Keep's walls are Vellmark's city kit and its stairs Kenney's; balance from the measured level-90 numbers,
  not a hand play-through; the shadows' and Morwen's moves were only watched briefly; not every camera shot re-checked
  after the framing fixes.
