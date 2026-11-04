# Ashvale – interiors plan

Planned with the user on 2026-11-01. **Started 2026-11-04** (the user's go-ahead through the backlog session; Vellmark first).

## Rules (the user)
- **Every chapter has its own interiors.** Reusing models across chapters is bad practice. Even a table should look
  different in every chapter, and so should the rest of the furnishings.
- **Every building has a little style of its own**, from what the building is for, within the chapter's style.
- **Interior scenes have other NPCs too**, and others come in and go out.
- **Models are always made in Blender** (the user, 2026-11-01): no reused pieces from other chapters and no primitives.

## Today (found 2026-11-01)
- Vellmark's 11 interiors (`Editor/VellmarkInteriorsBuilder.cs`) are furnished from the **Saltreach** furniture set.
- Ashvale's interiors reuse Saltreach pieces for the counters, the inn's tables and hearth, and the guild's desk, bench
  and board (`FitShellPieces`).

## Agreed (the user, 2026-11-01)
- **Order:** Vellmark first. Then audit every chapter's interiors and give each its own set, one chapter at a time.
- **Vellmark's style: a gothic stone city.** Pointed arches, dark oak, iron fittings, stained glass, heavy carpets. Richer
  in the High Ward, worn in Lowtown.
- **NPCs inside:**
  - staff at their spots, with small routines;
  - visitors who walk in through the door, do something (drink, pray, queue) and leave;
  - busier at their own hours (inns at night, City Hall by day), and empty or closed at other times;
  - visitors can be talked to like townsfolk outside.
- **Approval:** all the Blender renders together at the end.

## Vellmark, building by building (approved)

| Building | Its look |
|---|---|
| **The Drowned Gull** (harbour inn) | low beams, nets and lanterns, barrel tables, a fish-smoke hearth |
| **The Crown & Anchor** (market inn) | respectable: long oak tables, a carved bar, a big hearth with a spit |
| **The Broken Blade** (guild inn) | an adventurers' den: trophy heads and weapons on the walls, an arm-wrestling table, a notice board |
| **The Sovereign Hotel** (Crown Hill) | marble floor, a gilded reception desk, velvet chairs, a chandelier, a portrait of Aurelian Vane |
| **Rook's Rest** (Rookery flophouse) | straw pallets in rows, a broken stove, a lockbox counter behind bars, damp walls |
| **The Cathedral of the Tides** | pews, a sea-glass window, a tide-bell, a shell-shaped font, votive candles |
| **City Hall** | clerks' desks behind a long counter, ledgers, a queue rope, tax notices, the city seal |
| **The Magistracy** | a raised judge's bench, a dock with bars, public benches, a scales emblem |
| **The Harbour Warehouses** | stacked crates and sacks, a hoist with a hook, a tally desk, rope coils, a cart |
| **The Smithy** | a forge with bellows, two anvils, a quench trough, racks of blades and horseshoes, a grinding wheel |
| **The Adventurers' Guild** | a big quest board, the registration desk (where the epithet is chosen), rank banners, a map table, a trophy wall, a lounge corner |

## Decided with the user (2026-11-04, Vellmark build)
- **Pieces:** one Vellmark base set (chair, table, bench, stool, candle stands, sconces, chandelier, shelf, rug, barrel,
  crate…; gothic dark oak and iron) shared by Vellmark's own rooms, plus 4–8 pieces each building alone has. Prefix `VI_`,
  in `Art/Chapter5/Interiors/`, made by `Blender/tools/vellmark_interiors.py`.
- **Shells too:** floors and walls are Blender models, each building its own (pointed-arch windows, beams, columns,
  door frame). Room sizes stay. The colliders stay invisible boxes.
- **Visitors walk in through the door,** go to their place (drink, pray, queue), stay a while and walk out again; busier
  at their own hours; talked to like townsfolk. The city folk who go into a building (BuildingVisits) also walk in.
- **Opening hours:** the three inns, the Sovereign Hotel and Rook's Rest never close. City Hall and the Magistracy 8–18,
  the Smithy 7–20, the Warehouses 6–20, the Cathedral 6–22, the Guild's hall 7–23. Outside those hours the door is
  **locked with a message** ("City Hall is closed. Opens at 8:00."), except when the active quest sends you to someone
  inside (then it opens and the person is there), so a quest never sticks.
