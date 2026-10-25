# Ashvale – Chapter V: Vellmark – storyline draft (2026-10-24)

Planning only. City layout, characters and atmosphere: see ashvale-chapter5-city-plan.md.

## Cast (named 2026-10-24)
| Role | Name | Notes |
|---|---|---|
| Governor of Vellmark | **Lady Seraphine Dorr** | Elegant, calculating, loved by the High Ward. Speaks under Aurelian Vane's statue on Day 1; killed by Ezra at the final. |
| B-rank guild examiner | **Mira Vesk** | Quick swordswoman who mocks newcomers; the hero's 1v1 trial (win → rank C). |
| A-rank rival | **Kael Draven** | Cocky rogue, the crowd's favourite. Duel for rank A ("The Unbeaten"), meets the hero again in the tournament. |
| City champion | **Rennick Hale** | **Son of Corwin Hale** (the Ch I adventurer who never came back; his statue stands on the Avenue of Heroes). **Warrior like his father** (Corwin's sword and style). The hero's opponent in the final. |
| Tournament round 1 | **Sir Otto Grell** | Warrior, rank A. Shield knight from the High Ward: blocks and counters. |
| Tournament quarter-final | **Old Mordecai Venn** | Mage, rank A. Ancient ice mage: slows you, freezes the arena. |
| Tax collector | **Vesna Crane** | Strict, always two guards behind her; collects the adventurer levy. |
| Guard captain | **Captain Brannick Hask** | Honest soldier who believes in the law; catches the hero at the end of the chase. |
| Rookery witness | **Grandmother Ysolde** | Old blind woman who fought beside the resistance; the deepest source of truth in the city. |

## Decided with the user (2026-10-24)
- Ranks: everyone in Vellmark starts at **E**; Chapter II guild points **do not count** (Vellmark doesn't recognise other guilds).
- Rank path: register at E → nobody believes the hero → **paid trial**: 1v1 against **Mira Vesk** (B-rank); win → straight to **C**. Then **3 jobs → B**, **3 jobs → A** → may enter the tournament.
- Tournament (Ruler's Day): only rank A may enter; **only the winner gets rank S**. Format: **3 fights + final**. The goal is to *reach* the final, not to win it.
- At the final **Ezra** (the chained Warrior from the ghost galleon) breaks in, causes chaos and **kills Lady Seraphine Dorr**, then escapes. He **thanks the hero publicly** for freeing him.
- Capture: **playable chase** through streets and rooftops that can't be won; Captain Brannick Hask catches the hero. Chapter ends with the cart to the Pit.
- Rumours of the government's dark deeds (Lowtown/Rookery): **people disappear** (to the Pit as labour), **mining a violet crystal**, **experiments on people**, **crushing resistance** (villages burned).
- Taxes: **+city tax on every price** (e.g. inn 10 + 5 tax), plus **Vesna Crane** collecting the adventurer levy. **In debt → the guild gives no jobs** until it's paid.
- **Vaelor Morne's bounty poster** on the guild board and around the city: the last of the three still free. Lowtown hopes he's never caught.
- **The Rogue**: only **one faint rumour** this chapter — "even the Shadow got caught" — no name, no details. The player meets her in the Pit.

## 1v1 fights in Chapter V (decided 2026-10-25)
Six duels, five opponents (all crafted bosses with their own skills):
| # | When | Opponent | Class | Rank |
|---|---|---|---|---|
| 1 | Act 1 · trial "Prove It" | Mira Vesk | Warrior (swordswoman) | B |
| 2 | Act 2 · "The Unbeaten" | Kael Draven | Rogue | A |
| 3 | Tournament round 1 | Sir Otto Grell | Warrior (shield, counters) | A |
| 4 | Tournament quarter-final | Old Mordecai Venn | Mage (ice, slows, freezes) | A |
| 5 | Tournament semi-final | **Kael Draven, rematch** | Rogue — stronger, new tricks, wants revenge | A |
| 6 | Tournament final | Rennick Hale | Warrior like his father | champion |
- **The final** is fought for real **until Rennick is at half HP**, then Ezra bursts in (cutscene). The player should feel they could have won.
- **Losing a duel = no death**: the hero yields and returns to the **preparation stage** before that fight (see Duel AI 11–12) to change skills and retry (the trial may cost the fee again).
- **Opponents never die either** (2026-10-25): no duel is to the death. When an opponent drops to **1 HP** they can't go lower (any hit leaves them at 1) — they kneel / yield and the fight counts as **won**. Same for the hero: at 1 HP the hero yields and the fight is lost (retry). Opponents stay alive for the story (Kael's rematch, Rennick's final).

## Duel AI — smart opponents (decided 2026-10-25)
Duel opponents must not just run at the hero like monsters. Shared behaviour:
1. **Own distance**: mage keeps far, warrior closes in, rogue circles and waits for an opening.
2. **Dodge telegraphed spells**: they step/roll out of the hero's landing circles (fireball, meteor, areas) and sidestep fast projectiles. Dodge chance by opponent: **Mira ~20 %, Otto blocks instead, Mordecai ~40 %, Kael ~50 %, Rennick ~45 %**. Reaction 0.25–0.5 s and a dodge cooldown, so they can't dodge everything.
3. **React to attacks**: parry, block or step back when the hero winds up.
4. **Punish mistakes**: get aggressive when the hero's big skills are on cooldown or mana is low.
5. **Learn during the fight**: the more the hero repeats one spell, the more often they dodge it — forces variety.
6. **Combos** of 2–3 skills: the first sets up (root, slow, stun, blind), the second deals the damage.
7. **Phases** at 66 % / 33 % HP: new combos, faster.
8. **Fair**: every combo has a tell (glowing hand, war cry, a pause) and a counter.
9. **Short lines in the fight**: taunts, phase changes, the yield line at 1 HP.
10. **No inventory in duels**: neither the hero nor the opponent can use the inventory — no potions, no food, no item swaps. Skills only.
11. **Preparation stage before every duel** (2026-10-25): the hero stands in the fighters' room / at the arena gate before the fight starts — swap skills on Q/W/E/R, change gear, read what is known about the opponent (style, a hint at their combos). The opponent prepares too (a short cutscene of them readying: Otto straps his shield, Mordecai traces runes). Press "Enter the arena" to begin.
12. **Losing → back to the preparation stage** (not a death, no reload): HP/mana full again, so the hero can change skills to counter that opponent and try again.
13. **Every opponent has one supportive skill** (fair, since the hero has heals): used sensibly (e.g. below 40 % HP or to escape a combo), on a long cooldown, with a visible tell so the hero can interrupt or punish it:
    - Mira Vesk — **Second Wind**: short heal over time while she backs off.
    - Kael Draven — **Smoke Veil**: vanishes and resets the fight distance (an escape dash).
    - Sir Otto Grell — **Bulwark**: a shield that absorbs damage for a few seconds.
    - Old Mordecai Venn — **Ice Armour**: absorbs damage and slows anyone who hits him.
    - Kael (rematch) — Smoke Veil + a short **poison-cleanse heal**.
    - Rennick Hale — **Rally**: war cry that heals a little and stuns the hero briefly if close.

| Opponent | Combos / tactics |
|---|---|
| Mira Vesk | Feint (fake lunge) → real lunge · parry your swing → riposte · hit and jump back |
| Kael Draven | Smoke → vanish → appear behind → backstab · poisoned dagger fan → dash in while you're poisoned |
| Sir Otto Grell | Shield up: blocks from the front (circle him / use spells) · hit the shield → counter · shield bash (stun) → heavy overhead · charge |
| Old Mordecai Venn | Icefall roots your feet → ice lance (big damage) · frost floor slows → he blinks away · ice wall blocks projectiles |
| Kael (rematch) | All of the above + decoy clones (which is real?), poison caltrops, reads your dodges |
| Rennick Hale | Corwin's style: war cry (buff) → leap slam → spinning cut · parries and rolls out of spells |

## Where the duels happen (decided 2026-10-25)
- **The Arena** (Guild Quarter, beside the Adventurers' Guild): an **open-air colosseum** — round sand floor, stone stands in tiers all round, sky above.
  - **Governor's box**: a raised balcony with a canopy on one side (Lady Seraphine Dorr + guards); Ezra climbs to it in the final.
  - **Two gates**: the fighters' gate (hero) and the opponents' gate; Ezra bursts in through the big gate.
  - Banners: Aurelian Vane's emblem + guild banners.
  - **Fighters' room** under the stands: wait between rounds, heal, change gear, talk to the next opponent.
  - **Crowd**: fills up as the festival goes on, packed for the final; **reacts to hits** (cheers, boos, gasps); **throws things** (flowers for the winner, rotten apples for the loser); an **announcer/herald** introduces each fighter; a **betting booth** to bet on fights between rounds (taxed).
- **Trial vs Mira Vesk**: in the **guild's training yard**, adventurers watching and laughing.
- **Kael Draven duel ("The Unbeaten")**: **in the arena, evening crowd** — Kael is the crowd's favourite, everyone's on his side.
- **Tournament (round 1 → final)**: the arena.

## Act 1 — Arrival
1. **Salt and Coin** — land at the arrival pier; harbor fee + "city tax" straight away; first inn night (10 + 5 tax). Kraken tentacle trophy in the harbor.
2. **Rank E** — register at the Adventurers' Guild. Level doesn't matter: rank E. The clerk and the adventurers laugh. The board shows **Vaelor's bounty** (the biggest reward) and the **Ruler's Day tournament** notice: rank A only, winner becomes the city's only rank S.
3. **Prove It** — pay the trial fee (+ tax). 1v1 against **Mira Vesk** in the training yard / arena, with a crowd. Win → **rank C**, first respect.

## Act 2 — From C to A (district jobs)
Guild jobs come from the districts. Each tier: a pool of 4, the player does any 3.

**C → B (pool)**
- **Harbor – Fog Runners**: smugglers at the sea gate. Twist: they smuggle food to Lowtown because people can't afford taxed bread. Choice: turn them in (reward) or let them go (Lowtown trust).
- **Old Town – The Bell Tower**: gargoyle-like creatures nest in the cathedral tower. Clearing it unlocks the climbable bell tower / fast travel.
- **Lowtown – Below the Graves**: ghouls in the catacombs. Deep inside: a hidden resistance shrine with three symbols (sword, flame, dagger) — the three "villains".
- **Lantern Gardens – What the River Brings**: something kills the fish and attacks fishers. The source upstream: violet-tinted water / crystal dust (mining hint). Fishing introduced.

**B → A (pool)**
- **High Ward – The Ledger**: recover a noble's stolen tax ledger. The ledger shows tax money going to "the deep works" and crystal shipments north.
- **Rookery – The Missing**: find people who vanished. They were taken by the garrison at night, carted north (to the Pit). Leads to **Grandmother Ysolde**.
- **North road – Grey Wagons**: attacks on wagons outside the north gate. The wagons carry chained people and sealed crates of violet crystal.
- **Guild – The Unbeaten**: duel **Kael Draven** to earn your A.

## Act 3 — Ruler's Day (3 days)
- **Day 1 – The festival**: the city fills with visitors, banners, music, stalls, the bard. Parade to the Market Square; **Lady Seraphine Dorr** speaks under **Aurelian Vane's statue**. Festival games as side activities. Tournament entry fee (+ tax!).
- **Day 2 – The tournament**: round 1 vs **Sir Otto Grell** (Warrior), quarter-final vs **Old Mordecai Venn** (Mage), semi-final vs **Kael Draven** (Rogue, rematch).
- **Day 3 – The final**: against **Rennick Hale**, Corwin Hale's son (Warrior), in front of the Governor's box — fought until he's at half HP.

## Act 4 — The fall
- Mid-final the arena gate bursts: **Ezra** breaks in, chains on his wrists, smashing everything. Chaos in the arena.
- He reaches the Governor's box and **kills Lady Seraphine Dorr**.
- Before escaping, he turns to the hero in front of the whole arena: **"Thank you for freeing me, friend."**
- The crowd and guards turn on the hero. **Playable chase** through the festival streets and over the rooftops; the net closes, **Captain Brannick Hask** catches you.
- **Ending**: the hero in chains, wanted posters with his face go up over the festival banners, the prison cart rolls out of the north gate toward **the Pit of Ten Thousand Steps**.

## Who knows what (information spread)
| Source | What they say |
|---|---|
| High Ward nobles, officials | The Ruler brought order; the three are murderers and traitors. Taxes are "the price of safety". |
| Old Town commoners | Mostly loyal, grumble about prices; "the three were monsters, everyone knows". |
| Guild staff, adventurers | Neutral, business; Vaelor's bounty is the best job in the city. |
| Harbor sailors | Ships with violet crates sail north and are never unloaded at the docks. |
| Lowtown | Crushing taxes; people disappear at night; "the three stood up for us and lost". About Vaelor: "fingers crossed they never catch him." One faint rumour: "even the Shadow got caught". |
| The Rookery – Grandmother Ysolde (most truth) | Fought beside the resistance; burned villages; "those who are taken come back… wrong" (experiments). |
| Black-market dealer | Sells information for coin; violet crystal shards for sale. |

## Taxes (feel)
- Every price shows "+ city tax" (around +50 %: inn 10 + 5).
- Guild takes a cut of every reward; trial fee and tournament entry fee also taxed.
- **Vesna Crane** collects the adventurer levy; unpaid = debt; in debt, the guild gives no jobs until it's paid.

## Money & survival (decided 2026-10-24)
Debt **only blocks guild jobs** (no interest, no confiscation by Vesna Crane). Everything else still works, so the player can never get stuck. Design idea: the official route is expensive and taxed; the unofficial one (Lowtown / Rookery) is how ordinary people survive.

**Legal (taxed)**
- **Fishing** — dock in Lantern Gardens and the bridges; sell at the harbor fish market.
- **Daily odd jobs** — simple repeatable work for an agreed fee, city tax deducted from the pay: unload a heavy cart and carry the goods, deliver goods from A to B, carry letters around the city.

**Unofficial / risky (untaxed)**
- **Rookery side jobs** — pay better, no tax, guards fine you if caught.
- **Black-market selling** — no tax, worse prices.
- **Dice den in the black market (illegal)** — blackjack dropped (too complex for a side activity); one simple dice game, "Bones", instead. Entrance: a basement door in the Rookery with a doorman; open at night.
  - **Rules**: player and house each roll **2 dice**, higher total wins, **a tie goes to the house** (the house edge). The player rolls first, sees the total, then chooses: **raise** (double the stake), **stay**, or **fold** (lose half the stake). Then the house rolls and the round resolves.
  - **Stakes**: the player chooses any amount.
  - **Play at someone else's table**: place a stake, roll, raise / stay / fold, the house rolls; play as many rounds as you like.
  - **Run your own table**: pay the den's boss a one-time fee. You need your own **pot** (your money) to cover winners; if it runs dry the table closes for the night. NPC gamblers sit down one at a time with their own stakes and character (cautious merchant folds a lot, drunk sailor always raises, rich noble bets big). Same rules reversed: they roll and choose, then you roll; ties are yours. Close the table any time and keep the earnings. No cheaters.
  - **Turn order**: the gambler always rolls first and decides; the house rolls last (at someone else's table the player rolls first; at the player's own table the NPC rolls first).
  - **Visual table screen (not text)**: the den has several tables you walk up to; sitting down switches to a full-screen table view like poker games — top-down / angled view of the table, the seated people around it, real 3D dice tumbling on the felt, each roll's total shown big above the dice, stakes as coin piles, the pot, and raise / stay / fold buttons. Stand up to return to the den.
  - **Seated characters (decided 2026-10-24)**: the real NPC models (same as in the city) sit in fixed seats; short arms are fine — **hands do not rest on the table** (no IK fitting). Animations: sitting idle, a throw (arm swing, the dice fly from the hand onto the felt and land on the result chosen by code), win / lose reactions; the dealer throws from the cup. Keep the table a bit smaller and lower so short-armed sitters look close to it. Camera angle as in the 3D mockup (bones_table_mockup.png, over the player's shoulder).
  - **Night only**: at dawn the **cathedral bells ring** as a warning. Still inside after the bells → raid: **all money carried is confiscated + a fine**.
  - No special money protection for now (keep it simple).
