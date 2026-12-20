# Side Activities

Part of system 2, world progression (see [`world-progression.md`](world-progression.md)), which says where side activities appear (rules 8–12) and how threat and Daring work (rules 13–17). This spec covers how a side activity is built, how its threat follows the story, how the map draws it and what it rewards.

## 1. Goal

Side activities are the player's answer to "the next story mission is too hard", and the only source of a land's materials. After every win the player should see a real choice on the map: a safe fight, an even one and sometimes a risky one, and those that unlock something should stand out. A land the story has left behind should stay worth visiting, and the player should never be left with only fights they cannot win.

## 2. Concepts

- **Side activity template:** an entry in a land's pool: type, encounter, `availableAfter`, and optionally an unlock. It has no fixed threat. Data: `ActivityDefinition` in `LandDefinition.sideActivities`.
- **Offer:** a template drawn onto the map, with a rolled **threat level**. Offers are what the save keeps.
- **World level:** the threat level of the next story mission (10 once the story is complete). Side activities follow it.
- **Land floor:** the threat level of the land's first story mission. A land's offers are never easier than that.
- **Threat offset:** how far an offer's threat is from the world level, rolled per offer.
- **Reward slot:** one place in the rewards of a win, holding gold, materials, an EXP boost or loot (equipment).
- **Unlock:** a schematic, a hero or a Stronghold building. A fight with an unlock gives nothing else.
- **Daring multiplier:** how much more a win pays at a harder threat rating.

## 3. Rules

### Threat

1. An offer's threat = world level + threat offset + type bonus, at least the land floor, clamped to 1–10.
2. The offset is rolled per offer from a weighted table (starting numbers below), so most offers are near the world level and a few are easier or harder.
3. Type bonus: Single and Waves +0, Elite +1, a returning Boss +2.
4. An offer's enemies get stronger with every threat level above their encounter's base threat (more health and damage per level, set in `WorldDefinition`). An encounter's base threat is the threat it was built for.
5. Story missions keep the fixed threat from their data; only side activities scale.

### The draw

6. The number of places per land (1–3, world progression rule 8) is drawn by weight, most often 2.
7. Each place draws a template from the land's pool by type weight. Types with nothing drawable are skipped. Puzzle fights are not drawn until their spec exists.
8. A land never shows two offers of the same type at once.
9. The encounter that was just won is not drawn again in its land on the next reroll.
10. **Map-wide guarantees**, checked after every draw against the current party strength:
    - at least one side offer is rated Easy or Even; if none is, the offer with the lowest threat is lowered until it is (not below 1);
    - at most one offer is rated Madness; any other Madness offer is lowered to Dangerous.
11. Every win rerolls all offers (world progression rule 10). The draw uses `IRandomSource`, and the offers are saved (rule 12).

### Rewards

12. **Every ordinary fight gives EXP** to the 3 heroes who fought ([`party.md`](party.md)). A side activity gives little of it.
13. **It also fills reward slots**, more of them for a harder type. Each slot is drawn by weight after the win: gold, materials, an EXP boost or, very rarely, loot. At most one EXP boost and one loot per fight.
14. **Amount and rarity grow with the threat level:**
    - EXP and gold: a base amount that grows with the threat level; EXP also depends on the type;
    - EXP boost: adds a multiple of a side activity's EXP;
    - materials: one of the land's Common, Uncommon or Rare materials, with a better chance of a rarer kind at a higher threat. A slot can rarely hold a universal Epic or Legendary material instead ([GDD](../GDD.md#equipment-forge-and-economy)), in any land;
    - loot: one item by rarity. Epic and Legendary loot only come from Elites and Bosses.
15. **Daring multiplier** on top of rule 14: Easy and Even ×1, Dangerous ×1.5, Madness ×2. It multiplies the amount of EXP, gold and materials, and the chance of loot. It never affects unlocks.
16. **A fight with an unlock gives only the unlock**: no EXP and no slots. It is set by hand on the template. Once won, the template leaves the pool for good ([`potions.md`](potions.md) for schematics).
17. **Story missions** reward the same way, with much more EXP, and always advance the story. They can carry an unlock too. Their threat is fixed, and the Daring multiplier applies to their rewards the same way.

### Pacing target

18. Balance aims at this: a player who wins about one side activity between story missions keeps the next story mission at Even. One who skips side activities finds it Dangerous within a few missions; one who plays more finds it Easy. Hero levels (cap 10) and the story's threat (1–10) rise together.

## 4. Edge cases

- **The party changes after the draw:** ratings are recalculated (world progression), but offers are not redrawn, so the guarantees of rule 10 can stop holding until the next win. The Daring multiplier uses the rating at the start of the battle.
- **A land's pool has only one drawable type:** the land shows one side offer.
- **An unlock template is drawn but lost:** it stays on the map like any lost activity and can come back after the next reroll.
- **The story is complete:** the world level stays at 10, so offers sit at threat 8–10, and returning Bosses keep coming back.
- **An offer saved by an older version** without a threat: it is drawn again.
- **The guarantees cannot be met** (every open land's floor is too high for the party): the easiest offer is shown anyway, and the defeat screen's tips point the player to their party.

## 5. Connections

- **World progression:** this spec replaces the fixed threat of side activities and sets what a win gives (rules 17–19 there point here).
- **Main quest:** the story missions' threat curve sets the world level.
- **Party:** party strength gives the rating; EXP rewards go to the fighters.
- **Combat:** the battle setup scales enemy health and damage by the offer's threat (`ActivityBattle`).
- **Economy and equipment:** gold, materials, loot and schematics go to the save and the Storage. A land's own materials are only found in that land, so every land stays worth visiting; the universal Epic and Legendary ones can come from any land.

## 6. Feedback

- **Map marker:** every activity has the same button. The type's icon tells the kind of fight, the rating stands under it as a coloured word (Easy, Even, Dangerous, Madness), and a shiny badge marks a fight with an unlock. The rewards themselves are not shown on the map.
- **Preparation screen:** the threat rating, the EXP, the number of reward slots and what they can hold, or the kind of unlock; the Daring multiplier when it applies.
- **Victory screen:** the EXP, then the slots filled one after another, with the multiplier when earned; or the unlock alone. Level-ups follow when the fight gave EXP.
- **After a win:** the old offers fade and the new ones drop in one land at a time, so the reroll reads.
- The guarantees are not shown: the player just always finds something they can win.

## 7. Starting numbers

| Value | Number | Where |
|---|---|---|
| Places per land | 1: 25%, 2: 50%, 3: 25% | `WorldDefinition.placeWeights` |
| Threat offset | −2: 15%, −1: 20%, 0: 30%, +1: 20%, +2: 10%, +3: 5% | `WorldDefinition.threatOffsets` |
| Type weights | Single 35, Waves 35, Elite 20, returning Boss 10 | `WorldDefinition.typeWeights` |
| Type bonus to threat | Elite +1, returning Boss +2 | `WorldDefinition` |
| Enemy growth per threat level | +15% health, +10% damage | `WorldDefinition.threatHealthStep`, `threatDamageStep` |
| Reward slots | Single and Puzzle 2, Waves and Elite 3, Boss 4 | `RewardConfig.slotsByType` |
| Slot weights | gold 47, materials 38, EXP boost 13, loot 2 | `RewardConfig` |
| Gold in a slot | 10, +5 per threat level above 1 | `RewardConfig` |
| EXP per hero | Single and Puzzle 10, Waves 15, Elite 20, Boss 30; +20% per threat level above 1 | `RewardConfig` |
| EXP of a story mission | ×4 | `RewardConfig.storyExp` |
| EXP boost | +2 times the EXP of the side activity | `RewardConfig.expBoost` |
| Materials in a slot | Common 3, Uncommon 2, Rare and above 1 | `MaterialConfig.amountByRarity` |
| Loot rarity | Common 70, Uncommon 24, Rare 5, Epic 1 (Elite and Boss only) | `RewardConfig.lootByRarity` |
| Daring multiplier | Easy and Even ×1, Dangerous ×1.5, Madness ×2 | `WorldDefinition.daringMultipliers` |

The EXP numbers are first guesses until the party levels spec sets the level curve.

## 8. Done when

EditMode tests on the world progress model:
- an offer's threat follows rule 1 and stays within the land floor and 1–10;
- offsets, place counts, types and reward slots follow their weights with a fixed `FakeRandom`;
- a land never shows the same type twice, and the encounter just won is not drawn again there;
- after a draw at least one offer is Easy or Even and at most one is Madness;
- story missions keep their fixed threat;
- enemy health and damage grow per threat level above the encounter's base;
- every win grants EXP and fills the slots of its type, or gives only its unlock;
- a template with an unlock leaves the pool once the unlock is owned;
- gold and EXP follow the threat, and the Daring multiplier is ×1, ×1.5 and ×2 by rating, never on unlocks;
- offers with their threat are saved and restored; old ones without it are drawn again.

## 9. Open questions

- How Puzzle fights play and when they join the draw.
- The level curve, and the EXP amounts that fit it (party levels).
- Which fights unlock heroes and buildings, and in which lands.
