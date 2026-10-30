# Ashvale – Chapter IX build plan: Ashvale Again (2026-10-29)

From `ashvale-chapter9-design.md` (all questions answered). **Nothing is built until the user says so.**

## 0. First, the queue from Chapter VIII
- **Chapter VIII's last scene:** "Time to Go Home" (down off the mountain, the map, "time to go home") instead of "Ashvale Burned".
  - Already in the files; compile, play it, check the gallery.
- **Chapter VIII balance for a hero of about level 90:**
  - the animals, the mine, the caves, the golem and the yeti;
  - the Chapter VIII weapon tier and the Emberfall spells too;
  - measure again in fights.

## 1. The chapter's frame
- `GameSession.BeginChapter9` (from the Chapter VIII card's Continue), `NinthStory` flags, quests (ids permanent).
- The title backdrop: damaged Ashvale in the evening, smoke; sad Ashvale music.
- The Chapter IX card at the end; the gallery's Chapter IX page.

## 2. The opening
- **The council scene** (VII's council room): the fourth villain is named; "our agent in Ashvale"; they have a plan to catch the Traveller.
- **The montage** of the old places, each a short shot with its own place and people:
  - **Vellmark:** posters on the square, criers;
  - **the Wildwood:** notices on the posts, Maren reading;
  - **Emberfall:** laughter, Wren;
  - **Saltreach:** a traveller bringing the news to Tobias at the lighthouse;
  - **Sunwell:** rebuilt beside its ruins, a fresh look to the scene.

## 3. The road to Ashvale (2 regions, 2 days)
- On Chapter VII's systems:
  - search stars, patrols and travellers;
  - day and night, rain;
  - hunger and thirst;
  - your own campfires (VIII) and saves on region change.
- Region 1: meadows and lanes at the foot of the Greyspine. Region 2: little villages and empty farmsteads.
  - Refugees from Ashvale (some from Chapter I) on the way.
  - Animals.
- Dying: the two days start over.

## 4. Ashvale, damaged (Chapter I's town scene)
- A damaged variant of Chapter I's Ashvale:
  - some houses in ruins, scorched walls, rubble;
  - no people; some buildings whole;
  - food, water, potions and torches to gather; no trade;
  - the Hollow's way in damaged but working.
- **Cutscenes:**
  - arriving;
  - meeting her by the dungeon (Elin or Lira, whoever the save loved).
- **Her quest:** "someone has been digging at the bottom for days".
- Saves: arriving, and at the dungeon entrance.

## 5. Mossfang Hollow again (Chapter I's layout)
- The same five floors and maps.
- **The monsters:** Chapter I's kinds, made far stronger for levels 80–90.
- **New loot:** a new weapon and armour tier, 80–90.
- **Story on levels 1–4:** the Traveller's camps and notes; Chapter I memories (short lines).
- **Level 5 collapsed:**
  - the boss intro (he turns on you at once);
  - the fight;
  - at **30 % of his HP lost**, the medallion falls (cutscene) and the recognition;
  - the talk (main quest);
  - **the teleport spellbook.**
- **The Traveller as a boss:**
  - fire-geyser circles (five, two seconds);
  - a magic shield (10 s, a huge extra bar on his health);
  - a teleport (one second);
  - a spatial pull into a circle.
- Dying against him: back to the meeting, "Prepare yourself", a minute to get ready, then the fight.
- Dying elsewhere in the dungeon: back to Ashvale.

## 6. The new teleport spell
- **Activate:** one second later he's at the mouse cursor. Only onto walkable NavMesh.
- **Cost:** a lot of mana.
- EditMode tests for the rules.

## 7. The betrayal and the assault
- **Cutscene:** the government's army at the dungeon mouth; her "thank you, hero".
- **One big, clever fight** (about 100 men):
  - soldiers in front, archers in the middle, mages on the flanks;
  - **friendly-fire-aware AI:** archers shoot while the soldiers are on you; mages cast when they've pulled back or you hide;
  - mages buff their own when not attacking.
- **Burning houses:** fireballs set houses alight; fire and smoke hurt everyone. You can hide in and behind buildings.
- **The Traveller fights at your side.**
- **The commander outside the walls:**
  - a leap and slam, a horn (buffs his men), a shield wall;
  - the Traveller says to kill him first;
  - with him dead the formations break.
- **The way out:** with the commander dead and about 60 % of the rest down, they pull back; the near ones still fight; you cut your way out.
- Dying: the assault starts over.

## 8. Her fight
- **Cutscene:** she stands in the way.
- **The fight:** plain spells, then **chain magic from 40 % of her HP lost** (golden chains that bind, blasts, shields).
- **Her look:** throws off her clothes for a white-and-gold battle mage's outfit: new models for both girls.
- **Her death:** "You'll lose anyway. Vane sees everything."
- Dying: her fight starts over.

## 9. The invitation and the flight (3 regions, 3 days, 5 stars)
- **Cutscene:** the Traveller's invitation. Why they walk: his mana is spent and comes back slowly.
- **Three regions:** woods, a river, the lake shore.
- **5 stars all the time:**
  - army squads and bounty hunters;
  - you can loot the dead (gold, items, food, water, torches).
- **The Traveller as a companion:** follows, fights, casts; he can't die (goes down and gets up).
- **The end of the flight:** wade the river by night; the dogs lose the scent and the stars drop. Then on to the home.
- Dying: the three days start over.

## 10. Home: the base, the talk, the training
- **Chapter 0's homestead as the revolutionaries' base:**
  - maps, letters, crates, a table of plans; the bed taken; sacks by the fence;
  - **cutscenes:** arriving (funny), then Ezra with his feet on the table and Nyx's eyes in the dark.
- **A group dialogue window (new UI):**
  - Ezra, Nyx and Vaelor (names, voices); topics to ask about: the government, Ezra's capture (it was her chain magic), Nyx's capture, who the revolutionaries are, the plans for X;
  - serious, with humour; it ends with "I'm with you".
- **Training camp (only with Vaelor for now):**
  - a teleport obstacle course;
  - a friendly duel down to a set HP;
  - mana and concentration (hold a shield or aura while illusions attack);
  - no dying here;
  - Ezra and Nyx are about and can be talked to.
- **The last cutscene:**
  - all four out through the fence onto the road;
  - Vaelor's magic circle, the teleport;
  - the horizon. The end, the Chapter IX card.
- Saves: arriving home, and the camp.
- Music: the road calm; Ashvale and the dungeon Chapter I's; the fights with drums; the flight tense; the camp Chapter 0's calm.

## 11. Models (Blender, in the game's style)
- The government army: soldier, archer, battle mage, commander (new uniform).
- Elin's and Lira's battle-mage look.
- Ashvale's ruin pieces (broken walls, burnt beams, rubble).
- The base's props (maps, crates, plan table).
- The new weapon and armour tier, 80–90.
- Ezra, Nyx and Vaelor (Aldric) already exist.

## 12. Balance, the full run-through, the review sheets
- Measured for a level-80–90 hero, as for VIII.
- The whole chapter played in one run.
- Then the review sheets (with models.html) at the chapter's end.
