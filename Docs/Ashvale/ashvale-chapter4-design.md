# Ashvale – Chapter IV design: the ghost galleon

Approved with the user on 2026-10-23. Storyline beats come later; this covers the dungeon and sanity.

## The galleon (done earlier)
Deck = safe zone, fog always, pitch-black nights, buddy fishing (BuddyLife), tent (sleep/save), mana roaster, water filter, empty deckhouse with black foggy stairs going down.

## The Hold Below (dungeon)
- Enter: the black stairs in the deckhouse — fog swallows the screen, a pull and a creak, you wake in the ship's belly (scene `ShipHold`). Generated from the save's seed (stays the same for the save). Stairs up to the deck at any time.
- Shape: long, narrow, bigger than the model. ~150–180 m bow to stern, 20–30 m wide. Central gangway, side rooms (cabins, holds, galley, gun deck), bulkheads with doors, narrow passages between the ribs (loops), hatch + ladder to the next floor.
- **3 floors** (before the mini-boss, which comes later): 1 Gun Deck (cannons, hammocks), 2 Orlop / cargo (crates, barrels, chains), 3 Bilge (ankle-deep black water, rotten ribs, deepest dark).
- Light: pitch black. Some old lanterns still burn weakly, many are out. Own torch/lantern needed; placed lanterns allowed.
- Content: chests, keys + locked doors, a salt-circle safe corner (lantern) per floor.
- **Death: like Mossfang** — restore the snapshot from before entering.

## Enemies (sea + spooky; scaled to just after the Kittiwake). Every enemy has a fear aura that drains sanity.
| Enemy | Behaviour | Tier | Aura |
|---|---|---|---|
| Drowned Deckhand | grey waterlogged sailor, slow, hard hits, packs of 3–4 | basic | small |
| Bone Corsair | pirate skeleton, cutlass + tricorn, fast | medium | small |
| Bone Musketeer | pirate skeleton with flintlock, ranged, slow reload | medium | small |
| Wailing Shade | ghost through walls; wail −6 at once; physical ½ dmg | medium | large |
| Rag Man | sailcloth-and-rope scarecrow; **moves only when not watched** (off screen or unlit); jumps you close up | strong | very large |
| Bilge Lurker | fishman under the water (floor 3), lunges out | medium | medium |
| Elites | Drowned Bosun, Captain's Shade | elite | large |
Floor 1: Deckhands, Corsairs, Shades. Floor 2: + Musketeers, first Rag Man. Floor 3: + Lurkers, more Rag Men, elites.

## Fright traps (no damage, sanity only; not on the deck)
Plank gives way −8 · corpse falls from a hatch −12 · door slams + lantern goes out −5 · face in a porthole −8 · ghost runs through you −10 · hanged sailor swings out −12. Each: sound sting + short camera jolt.

## Sanity (Chapter IV only)
- 0–100, fourth round gauge.
- Drains: fright traps, enemy auras, standing in total darkness without a light.
- **Restores: sleeping in the tent (+40), cooked food (+3), Salt Tea consumable (+20).**
- <50: colours drain toward grey (near black-and-white) with a sickly tint in the light, no yellow→blue jump.
- <30: view closes in — dark edges, can't see far, even on deck.
- <15: everything "flows" — the picture ripples/swims; no camera spin or shake.
- 0: no death. Heavy blur; phantoms come through the walls (killable, no XP/loot) until sanity is back to ≥10; again at 0.
- Test scene Chapter4Test_Sanity: a dungeon floor with every trap, a panel with a slider, 50/30/15/0 buttons, spawn buttons per enemy.

## The Chained Hall and the three branches (approved 2026-10-23)
- Below deck 3: grand stairs down into a big hall; four pillars, a chained man in the middle (chains siphon his strength — visible drain + frost on him). Cutscene on arrival. Friendly: says the ship's quartermaster sealed him here; wants revenge; asks you to break the four seals. No hint yet that he's the main villain. His real name = the villain's name (to choose).
- The hall before the pillars is a safe zone: skills can be swapped, teleport scrolls work (Ch4 target: the deck camp).
- Main quest: four seal-breakers. One is carried by the surviving crewman (by accident). Three are at the ends of three branches (stairs down from the hall):
  1. Undead branch — a lich at the far end of a long hall, ship to ship; curses (damage + sanity), raises dead from the planks; shadow creatures at low sanity; sanity potions; secret shelf rooms with loot.
  2. Stealth branch — spirit ghosts nothing can hurt; patrols with sight; hide (cabinets, behind cargo); seen = chased slowly, sanity drains per chaser; 3 layers deep, no safe zone, out and back alive. Holy bombs: drop from inventory as mines; a ghost stepping on one is destroyed in a small radius (one blast also destroys nearby bombs). Boss: a big, beautiful ghost (Blender) with patrol patterns and phases; ~5 bombs; if it sees you it kills you. The seal-breaker lies under it.
  3. Puzzle branch — a ship's chapel: statues round the walls, a round carpet in the centre, coloured lights; letters and a statue holding a manuscript (click → page zooms on screen) give the clues. No mini-boss.

### Decisions (2026-10-23)
- Villain: **Ezra Holloway** (introduces himself by his real name; no hint yet he's the main villain).
- Models: Blender, screenshots for approval before export (replace the primitive hauntings too).
- Teleport scroll in Chapter IV: hall/safe zone → deck tent, and from the deck back down to the hall.
- Order: the hall comes right after deck 3 (the nailed hatch becomes the grand stairs). Build the hall + quest first, then Blender models.
- Seal-breakers = four crew relics: **Bosun's Whistle** (the crewmate has it — ask him once the quest starts; if he's dead, take it from his body), **Captain's Compass** (the lich), **Chaplain's Rosary** (the stealth ghost), **Gunner's Flint** (the puzzle chapel).
- Puzzle: the chapel sequence as proposed (3 coloured glasses → braziers by the verse → turn the statues → 4 compass plates in order; mistakes reset + whisper −5).
- Stealth: hiding spots (cabinets/barrels) AND dark behind cargo; an eye meter fills as a ghost notices you. 3 layers + the big ghost.
- Undead: 2 generated decks (with secret shelf rooms) + the lich's long hall. Undead: skeletons, the drowned, corpses crawling out of the planks, bone hounds, plague sailors (burst into a sanity cloud), shadow creatures at low sanity.
- Holy bombs: the crewmate makes them from **salt + lantern oil + cloth**. No separate sanity potion (Salt Tea is enough).
- Stealth branch addition (2026-10-23): the ghosts react to light — curious, they drift toward any light near them. The smaller your light, the less attention you draw from everything in the stealth branch.
- Water on the galleon (2026-10-23): the crewmate rigs a rope and bucket at the rail — haul up a bucket of seawater, pour it into the filter, then drink or fill your waterskin from the filter (you keep the empty bucket). He gives you a waterskin at the start of the chapter (he keeps one for himself); lose it and there's no other.

### As built (2026-10-23)
- Hold floors: 1–3 decks · 4 Chained Hall · Silent Stair 5–7 (generated, ghosts only) + 8 Still Hall (great ghost, rosary) · Dead Men's Stair 9–10 (generated, undead packs, shelf rooms) + 11 Captain's Hall (lich, compass) · Chapel Stair 12 (puzzle, flint). No safe zones on the silent floors or in the halls; salt circles on the decks and the dead decks.
- Chapel clues: three letters (Lookout: where the glasses are; Helmsman: turn the statues to the compass; Gunner: walk the rose N, E, S, W) and the Chaplain's manuscript (the verse: red Lookout, blue Gunner, gold Helmsman, Chaplain dark; faces to the compass; walk the watch in order). Shoving the powder crates frees the blue glass.
- The Captain (lich, shown just as "The Captain" — no name given yet) sits on his throne; his bolts and howl cost sanity as well as health (curse once a second at most).
