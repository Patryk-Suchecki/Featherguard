# Equipment and Forge

System 3 of the other systems (see [`README.md`](README.md)). The GDD covers it in "Equipment, forge and economy". This spec covers the first version: 24 items, forging them, storing them and wearing them. Sets, Legendary items, Salvage, loot and the shop come later.

## 1. Goal

Equipment is where most of a hero's power comes from, and it should change how a hero plays, not only the numbers. The player fights for materials, turns them into a weapon or an artifact at the Forge, and decides who wears it.

## 2. Concepts

- **Item** (`EquipmentDefinition`): a weapon or an artifact with a rarity, a main bonus and, from Uncommon up, a trait.
- **Weapon:** adds damage; made for one class (`HeroClass`).
- **Artifact:** adds max health; fits every hero.
- **Trait** (`ItemTrait`): what an item does in battle besides its main bonus.
- **Armoury:** every item the player owns, with its count, and who wears what; saved with the rest of the progress.
- **Recipe and schematic:** as for potions ([`potions.md`](potions.md)): a recipe lists the materials, a schematic unlocks it for good.

## 3. Rules

### Items

1. Rarities are the same five as for materials. The first version has Common to Epic items; Legendary ones come with the sets.
2. The main bonus grows with the rarity: 5%, 10%, 15% and 20%. A weapon adds it to damage, an artifact to max health.
3. Common items have no trait; every higher rarity has the trait listed here:

    | Class | Common | Uncommon | Rare | Epic |
    |---|---|---|---|---|
    | Warrior | Iron Sabre | Wolf-Tooth Sabre: attacks have a 20% chance to apply Bleed | Harvest Sickle: +8% crit chance, +25% crit damage | Brimstone Axe: every attack applies Burn |
    | Defender | Oak Cudgel | Bramble Club: starts the battle with Thorns for 2 turns | Bell Mace: attacks have a 15% chance to Stun; Taunt lasts a turn longer | Mountain Maul: a hit from an enemy taunted by the wearer gives a Shield of 5% of max health |
    | Mage | Yew Staff | Wisp Lantern: attacks have a 20% chance to apply Mark | Thunderstone Rod: +10% damage; attacks strip the target's Shield | Firebird Wand: every attack applies Burn |
    | Support | Linden Censer | Herb Censer: +10% healing; a heal removes one harmful status | Amber Rosary: healing past full health becomes a Shield | Dead Water Phial: once per battle, the first ally to fall returns with 20% of max health |
    | Any (artifacts) | Clay Amulet, Linen Charm | Wolf-Pelt Cloak: −5% damage taken. Straw Doll: the first Stun does not work | Amber Necklace: +10% Rage gain, +5% crit chance. Rosette Pendant: +15% healing received, +5% max health | Serpent Ring: 10% lifesteal. Kupala Wreath: starts the battle with Warded for 1 turn |

4. "Attacks" means the hero's Attack ability, not the Rage action.

### Forging

5. The Forge lists every item. An item whose schematic the player lacks is locked; **Common items are known from the start**.
6. Picking an item shows its bonus and trait, the count owned, and every ingredient with the amount owned and needed.
7. **Forge** is available while the materials cover it; it takes them and adds the item to the armoury. The same item can be forged more than once, for several heroes.
8. Forging has no minigame and costs no gold for now. The gold cost comes with the economy spec.

### Schematics

9. Every Uncommon, Rare and Epic item has its own schematic and one schematic fight, under the same rules as the potions: the fight joins a land's pool at a story threshold, only says that the reward is a schematic, and never comes back once its schematic is learned.

### Wearing items

10. A hero has two slots: a weapon of their class and an artifact.
11. Items are put on and taken off in the hero's details in the Camp, never during a battle.
12. One copy of an item is worn by one hero at a time. A copy another hero wears must be taken off first.
13. The items work in every battle until they are changed.

## 4. Edge cases

- **A saved item no longer exists:** it is dropped from the armoury and from the hero who wore it.
- **Two copies, three heroes:** the item is offered only while a free copy is left.
- **Several items with the same status:** the status follows its own stacking rules ([`combat/statuses.md`](combat/statuses.md)).
- **The wearer of the Dead Water Phial falls first:** nobody returns; the Phial only answers another ally's fall.

## 5. Connections

- **Materials and Storage:** recipes take materials; the Storage gets an Equipment tab.
- **Side activities:** 18 more schematic fights join the lands' pools.
- **Battle:** `HeroLoadout` carries the items' stat modifiers and traits; the battle model asks the traits at fixed moments (battle start, attack hit, damage taken, healing, an ally's fall, a status being applied).
- **Later:** the minimum hero level from the GDD comes with hero levels; sets and Legendary items with the boss rewards.

## 6. Feedback

- **Forge:** the same screen as the Wise Woman's Hut, with the icon's frame showing the rarity.
- **Hero details:** the worn weapon and artifact with their bonuses, and a list of fitting items to change them.
- **Battle info on hold:** a hero's item traits under the statuses.

## 7. Starting numbers

Bonuses and chances are in rule 2 and 3 and live in the item assets (`Assets/Data/Equipment`); recipes live in `Assets/Data/Recipes`. Common items only need Rye Fields materials, so every class can forge a weapon from the start.

## 8. Done when

- forging takes the materials and adds the item; a locked recipe or missing materials stop it;
- a weapon only fits its class, and a copy is worn by one hero at a time;
- worn items and the armoury survive a restart;
- the main bonus and every trait work in a headless battle.

## 9. Open questions

- The forging minigame, and whether it affects the item.
- How Salvage pays out.
- Whether 32 schematic fights crowd out the other side activities, and if so whether they should be drawn less often.
