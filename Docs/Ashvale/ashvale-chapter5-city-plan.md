# Ashvale – Chapter V: Vellmark, the City of Adventurers – city layout plan (draft v3, 2026-10-24)

Planning only, nothing built yet. Later: build gothic houses/buildings in Blender (modular kit), assemble in Unity.

## Build order (decided 2026-10-24)
1. **New characters first** (Blender): one base body (male + female) with one shared skeleton → user approves style/proportions.
2. 3–4 trial NPCs from the base (e.g. guard, merchant, adventurer, townswoman) → user approves.
3. Skeleton + basic animations (idle, walk, talk) tested in Unity; all NPCs share the animations.
4. Then the Vellmark modular building kit, the city itself, and NPC behaviour — built to the approved character scale.

## Characters (decided 2026-10-24)
- New models are used **from Chapter V (Vellmark) onward**. Chapters I–IV keep the old block characters for now.
- Style: **stylized low-poly** (simple shapes, clean colours; Albion Online / Valheim feel).
- Proportions: **realistic** (~7 heads tall).
- **The hero also gets a new model** from the same base, matching the NPC style.
- Many NPCs from one base: swap clothes, hair, colours, accessories.

## The hero: visible equipment (decided 2026-10-24)
- The hero always wears exactly what is equipped. Changing an item (e.g. a hat) changes that piece on the hero's model.
- Every wearable item needs its own 3D piece fitted to the shared skeleton (head/hat, chest, legs, feet, hands, cloak, weapon, shield/off-hand, back item).
- Same modular clothing system as the NPCs, so hero items and NPC outfits share parts.
- Exact slot list to confirm against the existing inventory/equipment system.

## Outfits show role and status (user requirement 2026-10-24)
Every NPC must be readable at a glance from their clothes: adventurer or ordinary person, which class, which social status. Adventurer parties walking together show their mix of classes clearly.

**Readability rules:** silhouette first (hat/hood/helmet shape, cloak, robe vs trousers, weapon on back), then colour family, then details. Each role gets one signature shape that reads from game-camera distance.

### Adventurers (class outfits) — three classes (decided 2026-10-24)
Same class = same outfit, **colour varies** so nobody looks like a clone. The three classes mirror the three legendary "villains" (Warrior, Mage, Rogue).
| Class | Signature look | Colour family |
|---|---|---|
| Warrior | Plate/mail chest, pauldrons, helmet or bare head, big sword/axe + shield on back | Steel grey + red |
| Mage | Long robe, wide hood or pointed hat, staff with glowing tip, book at the belt | Deep blue / purple + gold trim |
| Rogue / assassin | Hood + face mask, tight leather, daggers on hips, short cape | Black / charcoal + dark red |

**Guild rank badge:** bronze / silver / gold badge on the chest shows each adventurer's guild rank.

### City people (status)
| Status | Look |
|---|---|
| Poor (Rookery, beggars) | Patched, faded rags, barefoot or wrapped feet, no hat or torn hood |
| Commoners (workers, townsfolk) | Simple tunic/dress, apron, plain cap or headscarf, muted earthy colours |
| Merchants | Cleaner clothes, colourful vest/sash, coin purse, hat with feather |
| Nobles (High Ward) | Rich fabrics, high collars, long coats/gowns, jewellery, deep saturated colours |
| Government officials (Magistracy) | Dark uniform-like robes with Aurelian Vane's emblem, chain of office |

### Professions (own signature item)
- **City guard / garrison**: helmet, tabard with the city crest, spear/halberd — all guards identical (government uniform).
- **Sailor**: striped shirt, bandana, rolled trousers. **Fisherman**: oilskin hat, rod/net.
- **Smith**: leather apron, bare arms, hammer. **Priest**: black/grey cassock. **Lamplighter**: long pole with a flame, lantern.
- **Bard**: bright patchwork clothes, lute, feathered hat. **Black-market dealer**: hooded, dark, items under the coat.

### Production note
- One base body + modular clothing pieces (torso, legs, feet, hands, head/hair, cloak, hat/helmet, back item, belt items) all fitted to the same skeleton, so outfits are mix-and-match and share animations.
- Colour via material/palette swaps so one outfit gives many variants.

## Name
- The city is **Vellmark**, known as the City of Adventurers. (Replaces the old placeholder "Port Vell".)

## Hard rule from the user
- Every house is a **whole** building. No half-cut houses or house fragments anywhere (map edges, district edges, walls, streets). Houses sit fully inside their plot.

## Style
- Gothic: dark slate roofs, steep gables, pointed arches, stone + dark timber, narrow tall houses.
- Large city, **fully enclosed by a defensive stone wall** with towers — including the sea side: the harbor bay is closed by two breakwater arms with a **sea gate** between towers (chain/portcullis). River passes under the wall through water gates.
- Organic, not geometric: curving streets, irregular squares and district edges, a hill, a river, parks and groves.
- Main streets lined with street lamps that light up at night.

## Layout (west = sea, north = road to the Pit / Wildwood)
| District | Where | Contents |
|---|---|---|
| Harbor | West, in a walled bay | Sea gate, lighthouse on the north breakwater, 3 piers (middle = **arrival pier**), warehouses, fish market, harbor inn, ship chandler. |
| Market Square + Old Town | Centre | **Huge irregular market square** with stalls and the ruler's statue; **Cathedral** on the north side (with the climbable **bell tower**); **City Hall** next to it on the east; market inn. |
| Guild Quarter | North | **Adventurers' Guild** (big, courtyard, corner towers), **arena** (tournaments), training yard, smithy, guild inn, armourer/bowyer, alchemist. North gate → the Pit. |
| Crown Hill + High Ward (fancy / noble quarter) | East, on a hill | Manors with gardens on the slopes; on the hilltop **the Magistracy** — the city government building (World Government seat in the city); **Garrison** beside it; grand hotel; jeweller/enchanter, tailor. East gate. |
| Lantern Gardens | South-centre | Park with trees, pond, paths; the river runs through it; **fishing dock**. |
| Lowtown | South | Poorer, dense, crooked alleys; graveyard, **catacombs** entrance, pawnbroker. South gate. |
| The Rookery (slums) | South-west outskirts, by the river mouth and the wall | Shacks, flophouse inn, **black market**. |

## The ruler
- **High Sovereign Aurelian Vane** — supreme ruler of the World Government; the hero kills him at the end of the game.

## Statues
- **Statue of High Sovereign Aurelian Vane** — huge, in the centre of **Market Square** on the fountain base; the whole city lives under it. Payoff: pulled down when Vellmark is freed late in the game (Ch XI/XII), before the final fight.
- **Avenue of Heroes** — Lantern Way (arrival pier → Market Square) lined with statues of famous adventurers between the lamps; more in the Adventurers' Guild courtyard.
  - A statue of **Corwin Hale** (Ch I adventurer who never came back).
  - One statue with its name chiselled off and face smashed — secretly one of the three "villains" before the government branded them traitors (twist hint).
  - An empty plinth "for the next legend" (can become the hero's).

## Atmosphere (chosen 2026-10-24)
- **Wanted posters** — at the end of Ch V the hero's face is on every board.
- **Lamplighter at dusk** — NPC lights the street lamps one by one.
- **Monster trophies** — dragon skull above the Guild gate; kraken tentacle hung in the harbor (from the Ch III fight).
- **Memorial wall** by the cathedral — names of adventurers who never returned, incl. Corwin Hale.
- **Guild rank board** on the square — city adventurer ranking, the hero climbs it.
- **Bard on the square** — sings legends, later about the hero.
- **Adventurer NPC parties** — set out / return from quests, boast in inns; each party member wears their class outfit.
- **Weather and bells** — morning sea fog, rain on cobblestones, cathedral bells marking hours, crows, gargoyles.
- **Festival: Ruler's Day + Guild tournament** — the city celebrates Aurelian Vane in front of his statue, with the guild's arena tournament as part of the festival.

## Extra features (chosen 2026-10-24)
- **Climbable bell tower** (cathedral) — view over the whole city, fast-travel point.
- **Rooftop running** — the player can move across the roofs (fits the Rogue later). Roofs must be built walkable/connected in the modular kit.
- Not chosen for now: sewers dungeon, bridge with houses.

## River
- Enters under the east wall, winds past Crown Hill, through Lantern Gardens and Lowtown, past the Rookery, and out under the shore wall into the sea.
- Bridges: **Old Bridge** (south road), a park bridge, a High Ward bridge, a Lowtown footbridge.
- **Fishing**: fishing dock in Lantern Gardens + fishing from bridges (callback to the Ch 0 fishing rod).

## Inns (where the hero can stay)
- Harbor inn (sailors), Market inn, Guild inn (adventurers), Grand hotel (High Ward, expensive), Rookery flophouse (cheap).

## Themed shops
- Harbor: ship chandler, fishmonger. Guild Quarter: armourer/bowyer, alchemist, map-maker, smithy. High Ward: jeweller/enchanter, tailor. Lowtown: pawnbroker. Rookery: black market. Market Square: food/general stalls, traveling merchants.

## Main streets (lamp-lit)
- Lantern Way (Avenue of Heroes): arrival pier → Market Square. North road: square → Guild Quarter → North gate. East road via Crown Hill → East gate. South road: square → Old Bridge → South gate. Hill road: City Hall → the Magistracy. Quay road along the harbor.

## Story hooks
- Arrival at the harbor (Kittiwake / ghost galleon aftermath).
- Guild: banked Ch II rank points pay off; the tournament in the arena during the festival.
- **Climax (decided): Ezra attacks during Ruler's Day**, in the middle of the festival in front of Aurelian Vane's statue. The hero is identified as the one who freed him; the garrison arrests him → taken through the North gate to the Pit. Wanted posters go up.
