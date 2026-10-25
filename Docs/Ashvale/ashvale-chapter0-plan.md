# Ashvale – Chapter 0: The Quiet Life (tutorial) – draft plan (2026-10-25)

Planning only. Plan picture made in chat (chapter0_plan.png).

## Idea
- The hero lives alone in a small homestead deep in the forest. He's bored of the quiet life and wants to see the world.
- Chapter 0 is the **tutorial**: one day, one night, one morning. Ends when he hitches his horse to the cart and drives off → cutscene → the existing Chapter I opening (the hero arrives in Ashvale on a cart).

## Map (small, closed)
- A clearing surrounded by **dense forest on every side** — the player can't leave the map (NavMesh ends at the trees).
- **Home** (house) in a **fenced yard**: bed, pantry/stove inside; **cellar** hatch beside the house; garden beds, well, woodpile, **training dummy**; the **cart** parked by the yard gate.
- **Stable** (barn) to the north-east; **horse meadow** (fenced paddock) beside it with the horse grazing, a water trough.
- **Pond** with a small **pier** (south-west); **fire pit** on its shore for cooking.
- Apple tree, berry bush (food).
- **Wolf den** at the forest edge (south-east).
- Dirt **road to Ashvale** leaving through the forest to the south-east; blocked by a fallen log until the end.

## Decided (2026-10-25)
- **The hero stays character level 1 for all of Chapter 0** — the tutorial quests give no level-ups.
- **Skills**: the hero's skills start at skill level 1. A quest step says **"raise all your skills to 5"**; the hero has exactly enough skill points for it and **can't go past 5** in Chapter 0. Teaches the skill-levelling screen.
- **First spell**: the cellar chest holds a **Fireball** book.
- **Horse**: called with a **whistle item** used from the inventory.
- **First real fight**: **wolves at dusk** from the forest edge — they go for the **horse**; the hero must defend it.
- **Quest flow: mixed** — fixed morning → free day (chores in any order) → fixed evening/night → fixed departure.
- **Evening waits for the player**: time doesn't run out; dusk (and the wolves) comes only once the main day chores are done.

## Cutscenes (decided 2026-10-25)
1. **Opening — "Nothing ever happens here"** (start of the game, before step 1): the homestead at dawn, the forest, the pond, the horse in the meadow; the hero wakes in his bed and talks to himself: the same quiet days, alone, nothing ever happens, he needs something new in his life, new experiences. He decides: "…but first, the chores. And then — maybe it's finally time to go." → gameplay starts (step 1).
2. **Wolves at dusk** (start of Part 3, wherever the hero is): dusk falls, howling; the camera finds eyes at the forest edge, 2–3 wolves slink out and head for the **horse in the meadow**; the horse rears and panics; objective "**Protect your horse**".
   - The wolves target the horse (it has a health bar); the hero fights them off.
   - **If the horse dies → restart**: the wolves cutscene plays again and the fight restarts (checkpoint at dusk). The hero dying does the same.
3. **Departure** (end): the horse hitched, the hero climbs in, the cart rolls down the forest road toward Ashvale → Chapter I opening.

## Tutorial quest "Itchy Feet" (flow)

**Part 1 — Morning (fixed order: each step unlocks the next)**
0. Opening cutscene.
1. **Wake up** — bed. Click to move, rotate camera (Z/X), interact.
2. **Breakfast** — pantry. Eat food → hunger bar.
3. **The dark cellar** — pitch black: equip the **torch from the inventory**, open the chest.
4. **Old spellbook** — the chest holds the **Fireball** book: read it, open the spellbook (K), assign it to Q.
   - **Sharpen your skills** — raise all skills to level 5 with the skill points (cap 5).
5. **Practice** — training dummy: basic attack, then cast the spell.

**Part 2 — Day: "Chores before evening" (any order)**
After the dummy the journal shows a checklist; the player does them in any order:
- **Main (needed for evening):** catch a fish from the pier and cook it at the fire pit; take the **harness** from the stable.
- **Also:** pick apples / berries; visit the horse in the meadow.
- **Optional:** fix the fence, chop wood, look around.
- When the main chores are done → dusk falls.

**Part 3 — Evening and night (fixed)**
6. **Wolves at dusk** — cutscene, then **protect your horse** from the wolves; loot the bodies. Horse or hero dies → cutscene + fight restart.
7. **Bedtime** — sleep in the bed → energy restored.

**Part 4 — Departure morning (fixed)**
8. **Call the horse** — use the whistle in the meadow, the horse comes.
9. **Hitch and go** — lead the horse to the cart, use the harness item, climb in → **departure cutscene** → Chapter I.

## Notes / to check when building
- **Skill levels with skill points (1 → 5)**: as of the last dev-status notes, spells had no per-skill levels (stronger spells came as separate books, e.g. Fireball II). Check the code: if no skill-level system exists yet, it must be built (skill points + ranks per skill, cap 5 in Chapter 0).
- The world plan's earlier idea ("a carriage arrives for him") is replaced: the hero drives his own horse and cart.
- Existing systems to reuse: Cutscene toolkit (`Cinematics/Cutscene`), escort/protect with a health bar and rewind-on-death (Tobias' walk home in Ch III), NPC health bars.
