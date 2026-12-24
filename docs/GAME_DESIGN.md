# Featherguard – Game Design

Source of truth for what is in the game **now**. The agreed target design is [`GDD.md`](GDD.md). The numbers come from the data assets in `Assets/Data` (seeded by `Assets/Editor/Setup/*Catalog.cs`). Whenever a PR changes content or rules, update this file in the same PR.

## Pillars

- Short turn-based battles: a party of three heroes against waves of enemies (the bird and lizard art of the prototype stands in until their own is made).
- A loop of Stronghold → world map → battle preparation → battle, following the story across the lands (see Game flow).
- Built for mobile: landscape, touch, one-handed tapping.

## Battle

- **Turns:** every battle starts with the player's turn, then the enemy turn, and so on.
  - On the player's turn every living, non-stunned hero acts once, in any order. Units stand on a ring coloured by their class: Warrior yellow, Defender blue, Mage purple, Support green, enemies red (`BattlePresentationConfig`). Enemies always have theirs; a hero shows its ring only while it can still act this turn and loses it as soon as its action is chosen. Drag a hero onto an enemy to attack it, or onto an ally to use the support ability on that ally; tapping a hero uses its support on itself (or on the party, for a party support). While dragging, a dotted arrow follows the finger; only the valid target under the finger is highlighted, with a white ring, and the arrow turns red over an enemy and green over an ally. Dropping anywhere else does nothing.
  - The Rage button arms Rage once the meter is full; the next hero dragged onto a target, or tapped when its Rage hits every enemy or ally, uses its Rage action.
  - There are no hero cards: each hero has a health and status bar above its head, like the enemies.
  - When the **Rage** meter is full, the selected hero can use its special instead.
  - The turn ends when every hero has acted. Enemies then act one by one in the order they entered the battle (summons last); stunned enemies skip.
- **Rage (`BattleRules`):**
  - one meter shared by the party, max 100;
  - it starts every battle at 0;
  - it fills by 0.45 per point of damage a hero deals (× that hero's RageGain) and by 0.25 per point of damage the enemies deal to the party;
  - the damage of a hero special gives no Rage, and neither does damage over time from a status it applied (the +10 for a Perfect still counts);
  - a hero special consumes the whole meter. Enemy specials do not use the meter.
- **Damage:** power × attacker's Damage stat × timing × random 90–110%, then crit (5% base chance plus the hero's own extra chance, `UnitDefinition.extraCritChance`, and the target's CritChanceTaken, ×1.5 base damage; some abilities always crit), then × the target's DamageTaken stat, rounded once. A Shield soaks what it can; the rest is taken from health. Lifesteal heals the attacker by that share of the damage that reached health. Rage only counts damage that reached health.
- **Healing:** power × the healer's Healing stat. No randomness and no crits; it cannot exceed max HP or revive a fallen unit.
- **Statuses:**
  - a status is a list of behaviours (`StatusBehaviour`): stat modifiers, damage over time, skip turn, force targeting, absorb damage, act last, consumed on attack, consumed by a critical hit;
  - damage over time and stuns resolve at the start of the owner's turn, so poison can kill a unit before it acts; damage over time is potency × stacks, cannot crit or be blocked, is multiplied by DamageTaken, is soaked by Shield and gives Rage to the side that applied it;
  - a status applied by the owner's own side lasts through the owner's next turn; one applied by the opponent ticks down at the end of the owner's turn;
  - reapplying keeps the stronger duration and potency; a stacking status (Burn) also adds a stack up to its maximum;
  - Shield points are the application's potency × the caster's Healing stat; reapplying keeps the larger value, and the Shield leaves at 0 points;
  - an application can require a perfect attack timing (`StatusCondition.PerfectTiming`);
  - a cleanse (`CleanseEffect`) removes harmful statuses; death clears all statuses; heroes keep theirs between waves;
  - enemies with an act-last status (Freeze) act after the other enemies.
- **Attack timing:** an attack can carry a timing result. Good gives +25% damage and Perfect +50% damage on every hit plus +10 Rage once for the action (`BattleRules`); Miss is normal damage. Support, healing and the Rage action ignore it unless the ability is `alwaysTimed`; then Good adds +20% and Perfect +40% to its healing and Shield points, and its damage gets the attack bonus. Effects wrapped in `PerfectTimingEffect` (or status applications with `PerfectTiming`) only happen on a perfect result. A gesture asks for the timing (see Presentation) until #19 brings the final battle screen.
- **Retaliation:** a status with `Retaliate` (Thorns, Sparks) returns its potency as damage to every opponent hit that lands on its owner, and can put a status on the attacker (Sparks: 30% Stun). An attacker killed this way stops its remaining hits.
- **Chain damage:** `ChainDamageEffect` hits the target, then every other enemy in slot order, each jump keeping 60% of the previous hit.
- **Ordered attack:** `OrderAttackEffect` makes the target use its own attack on a random enemy right after the action, also while Stunned and when it has already acted. A taunting enemy must be hit first. The attack gets the timing bonus of the order, but the +10 Rage for a Perfect counts once.
- **Overflow healing:** a `HealEffect` with `overflowShield` turns healing beyond full health into Shield points for 2 turns.
- **Block timing:** with `BattleSetup.AwaitBlocks` the enemy turn stops before each damaging enemy action (an `EnemyWindup` event) and `Block` resolves it: Good removes 30% and Perfect 60% of the damage for every hero hit, and Perfect adds +10 Rage once. Enemy actions without damage resolve at once. The game turns it on together with the temporary timing prompts.
- **Taunt:** Wynn puts Taunted on the one enemy he hits (`AimAtSource`): in its next turn its single-target attacks must target him, and it attacks instead of healing or buffing its allies. The other enemies choose freely. It ends early if Wynn falls; the last hero to taunt an enemy wins. The Shieldbearer has the other kind, Taunt on itself (`ForceTargeting`): every hero must target it. Neither affects abilities that hit all enemies, so a taunted boss still uses those.
- **Waves:** an encounter can have several waves. When the last enemy of a wave falls, the next wave enters and a new player turn starts.
- **Enemy slots:** the enemy side has 5 slots (`BattleRules.enemySlotCount`), filled in order: 1 (upper) and 2 (lower) in front, then 3 (middle), 4 (bottom) and 5 (top) behind them (`BattlePresentationConfig.enemySlots`). An enemy takes `UnitDefinition.slotSize` neighbouring slots (1 for most, 2 for the Kłobuk, the Bebok and the Wodnik) and stands in the middle of them. An enemy that does not fit is left out of the wave. A summoned enemy needs enough neighbouring slots with no living enemy in them, or it does not appear.
- **Summoning:** `SummonEffect` brings an enemy into a free slot; it acts from the next enemy turn.
- **Capture:** `CaptureEffect` puts a hero In the Sack: they skip their turns, and enemy attacks, also those on the whole party, cannot reach them while another hero stands. When the captor dies the hero is free at once and can act in that turn. The last hero on the field is never captured. Allies' abilities and potions still reach a captured hero, and damage over time goes on.
- **Heat:** `UnshieldedDamageEffect` does nothing to a target with any Shield points and does not use the Shield up.
- **Diving:** `DiveEffect` puts an enemy Submerged: single-target abilities and single-target potions cannot choose it, abilities that hit every enemy still reach it. Its next attack deals +80% damage and brings it up. The last enemy that heroes can still aim at never dives.
- **Led astray:** the next damaging single-target ability of a hero who is Led Astray hits another random enemy instead of the chosen one. With no other enemy to hit it lands as chosen.
- **Sleep:** a hero who is Asleep skips their turns until damage reaches their health; damage a Shield soaks up does not wake them. Damage over time wakes them before their turn, so they can act in it. Enemies choose a sleeping hero less often (`EnemyAiProfile.sleeperWeight`, 0.25).
- **Unravelling:** `UnravelEffect` removes a Shield and every other helpful status before the damage of the same ability.
- **Enemy traits:** `UnitDefinition.traits` gives a unit an `ItemTrait` of its own. `SoulKeeperTrait` heals its owner and raises its damage for the rest of the fight each time an ally falls.
- **Enemy AI:**
  - acts once per enemy turn, Elites twice (`actionsPerTurn`); a special that is due replaces the last action of the turn;
  - uses its special on its first turn, or after `EnemyAiProfile.firstSpecialAfter` turns, and then every N turns (Chieftain: N = 3); it attacks instead when the special can do nothing (`AbilityEffect.WorksNow`), such as a call with no free slot;
  - heals the most wounded ally below 60% HP (75% chance) or buffs an ally that lacks the buff (45% chance);
  - otherwise attacks, preferring wounded heroes and heroes it can finish;
  - must attack the hero who taunted it, and does not help its allies while Taunted.

### Heroes

| Hero | HP | Attack | Support | Special (full rage) |
|---|---|---|---|---|
| Egon | 140 | Sword Cut – melee, 30 dmg; perfect: Bleed (5/turn, 3 turns) | War Shout – Empower on the party for 2 turns; perfect: 3 turns | Hero's Blow – melee, 85 dmg, heavy; perfect: Stun |
| Wynn | 165 | Thorn Lash – melee, 16 dmg + Taunted on the target for 1 turn; perfect: Weaken | Thorn Guard – Thorns (8) on an ally for 2 turns; perfect: Shield (20) | Bramble Wall – Thorns (20) on the party for 2 turns; perfect: 3 turns |
| Healer | 110 | Amber Spark – magic bolt, 14 dmg; perfect: Mark | Oak Blessing – heal 40, overflow becomes Shield; perfect: cleanse | Grace of the Oak – heal 45 and cleanse the party; perfect: party Shield (25) |
| Reina | 100 | Chain Lightning – 22 dmg, jumps to every other enemy at 60% each jump; perfect: 50% Stun | Call of Thunder – an ally or herself attacks a random enemy at once and keeps its own action; her timing counts for that attack | Perun's Storm – all enemies, 50 dmg; perfect: Stun all |
| Berserker | 125 | Reckless Axe – melee, 26 dmg, up to +100% as his health falls (the bonus grows with the share of health lost); perfect: Bleed (5/turn, 2 turns) | Blood Oath – costs him 15% of max health (never the last point), Blood Oath (+50% damage) on an ally or himself for 2 turns; perfect: 3 turns | Blood Feast – melee, 75 dmg, heals him for half the damage dealt, heavy; perfect: Weaken |
| Assassin | 95 | Bleeding Edge – melee, 14 dmg + Bleed (6/turn, 3 turns); perfect: Mark. Crit chance 10% (base 5% + 5%) | Shadow – on an ally for 1 turn: the next enemy hit on it misses and it counters for 20; perfect: Empower | Red Harvest – a sure crit for 45 on every Bleeding enemy, the others are untouched; perfect: Bleed (6/turn, 3 turns) on all |
| Shielder | 150 | Shield Bash – melee, 12 dmg plus half his current Shield points; perfect: Shield (10) on himself | Guard – Shield (30) on an ally; perfect: Shield (15) on himself too | Iron Wall – Iron Wall (35) on the party for 1 turn: a Shield that hurts the attacker for 20 when an enemy hit breaks it; perfect: 2 turns |

Every hero has a class (`UnitDefinition.heroClass`): Egon (the Fighter), the Berserker and the Assassin are Warriors (the three Warrior archetypes), Wynn (the Taunter) and the Shielder are Defenders, the Healer a Support and Reina a Mage (the AoE Mage).

The first three heroes have names of their own; their asset ids stay as they were so saves keep them:

| Hero | Archetype | Who | Asset id |
|---|---|---|---|
| Egon | Fighter | a young soldier in medium armour | `Warrior` |
| Wynn | Taunter | an elderly druid from distant lands | `ThornWarden` |
| Reina | AoE Mage | a sorceress from a village, tied to Perun | `Thundercaller` |

The seven heroes come from the new roster and are the only heroes of the game. A new game starts with Egon, Wynn and Reina (`GameConfig.startingHeroes`, the first 3 of `GameConfig.heroes`); the others are locked until they join. Nothing in the game unlocks a hero yet, only the debug menu. Egon, Wynn and Reina have their own placeholder models (`Egon`, `Wynn`, `Reina`) until the hand-made ones are ready. The other four still use the bird prototype's models, portraits and animators (the Berserker and the Shielder the Knight, the Assassin the Archer, the Healer the Owl); the prototype heroes themselves (Robin, Jay and the Owl) are gone. Each hero action has its own gesture:

| Hero | Attack | Support | Rage |
|---|---|---|---|
| Egon | Slash to the right | Series of 2 rings | 3 Slashes: right, up-left, down |
| Wynn | Ring | Trace a thorn line | Trace a shield, then a Ring |
| Healer | Charge: hold, release in the gold | Guide the light along a wave | Draw a circle from memory |
| Reina | Series of 3 rings | Spin twice | Draw a lightning sign from memory |
| Berserker | Slash down-right | Charge: hold, release in the gold | Slashes down-right and up-right, then a Ring |
| Assassin | Slash to the left, fast | Guide the shadow along an arc | Series of 4 quick rings |
| Shielder | Charge: hold, release in the gold | Trace a shield | Trace a shield, then a Charge |

### Enemies

| Enemy | HP | Abilities |
|---|---|---|
| Thug (Grunt) | 80 | Club – melee 15 |
| Shaman | 70 | Hex – bolt 12, 50% Weaken; Dark Mending – heal 25 |
| Brute | 170 | Crush – melee 26, heavy, 25% Stun |
| Spitter | 65 | Venom – bolt 9, 70% Poison (6/turn, 2 turns) |
| Shieldbearer (Guard) | 110 | Spear Thrust – melee 14; Shield Wall – Shield (30) on an ally + Taunt on self |

Each encounter also scales enemy HP and damage, as listed in the Encounters section.

**Bies (test encounters and the map's Elite fights):** the first hand-made 3D character, the Rye Fields elite of the target design. 260 HP. An Elite: two actions per enemy turn. Rending Claws – melee 24, heavy, Bleed (6 per turn, 3 turns). On its first turn and every 3rd turn after, Howl (Weaken on all heroes) replaces its second action. Howl is a placeholder until Sic the Pack and the Wolves exist. It only appears in the `BiesTest` encounter; to fight it in the editor, select `Assets/Data/Encounters/BiesTest` and run **Featherguard > Test Encounter > Use Selected**; every battle in the editor then uses that encounter until **Featherguard > Test Encounter > Clear**. The choice is stored only on your machine, never in the repo, and builds ignore it.

**Wolf (the first story mission, test encounters and the map's Elite fights):** the Bies' pack and the first hand-made quadruped. 140 HP. Bite – melee 42. On the first turn and every 3rd turn after, one Wolf uses Pack Howl (Empower on all its allies, the Bies included) instead of the Bite; the Wolves share its wait (`EnemyAiProfile.sharedSpecial`), so the others keep biting. Placeholders until Sic the Pack and the enemy archetypes exist. The `BiesPack` encounter puts a Wolf and the Bies in front and the second Wolf behind them (wave order Wolf, Bies, Wolf); pick it the same way as `BiesTest`.

**Skrzat (the Wise Woman's Garden):** a small house spirit, the first enemy that stuns every time. 100 HP. Dizzy Knock – melee 12 – always stuns the hero it hits for a turn. It uses the Thug's model as a placeholder (scaled down), and the numbers are a first guess.

**Kłobuk (the second story mission):** a huge, bedraggled black hen that steals grain. 800 HP, takes two enemy slots. It spends 3 turns charging and on the 4th uses Grain Thresher – melee 150, heavy – on one hero, then starts charging again. It picks its target when it starts charging and keeps it. Each charging turn shows a callout, its bar says who it strikes and when ("Strikes Reina in 2"), and the target carries a skull with the same countdown. A Taunt moves the aim to the taunter; when the Taunt wears off the aim goes back to the first target, so only a Taunt in the last turn before the strike moves the hit. If the target falls first, it picks another at once. The hit can be blocked like any other. Stun holds the countdown for a turn and does not reset it. Charging is a rule of the ability (`AbilityDefinition.chargeTurns`), so any enemy ability can use it; a charging turn takes all the enemy's actions. The model is a placeholder and the numbers are a first guess.

**New Rye Fields enemies (test fights only):** seven enemies with their own roles. None of them is in a mission or on the map yet. They use scaled models of other enemies as placeholders, and the numbers are a first guess.

| Enemy | HP | Slots | Abilities | How to beat it |
|---|---|---|---|---|
| Polevik, the spirit of the field boundary | 110 | 1 | Boundary Stone – ranged 14; Ripe Ears – heals its most wounded ally below 60% HP for 40 (75% chance) | Kill it first, Stun it or Taunt it: a taunted enemy does not heal |
| Werewolf | 220 | 1 | Rend – melee 32, heavy; at 50% HP it goes berserk once: +50% damage for the rest of the fight | Bring it just above half, then finish it with one strong hit; Weaken it, block it |
| Rye Crone, a phantom of the rye who serves Lady Midday | 150 | 1 | Iron Hand – melee 20; Noon Heat – 26 to every hero without a Shield, every 3rd turn from the 3rd one, announced a turn ahead | Any Shield, even of 1 point, stops the heat whole; kill or Stun her while she gathers it |
| Dusiołek, a small demon that sits on a sleeper's chest | 120 | 1 | Crushing Weight – melee 16 and Breathless for 2 turns | Hit with the heroes who can breathe, cleanse, or Taunt it onto a hero whose hits matter least for Rage |
| Wąpierz, a villager who left his grave | 170 | 1 | Blood Drain – melee 26, heals itself for all the health it took | Shields and perfect blocks leave it nothing to heal from |
| Bebok, the bogeyman with a sack | 320 | 2 | Sack Swing – melee 24, heavy; Into the Sack – on its 2nd turn and every 4th after, puts a hero In the Sack for 2 turns | Kill it: the hero comes out and acts at once. A cleanse also lets them out. A Taunt decides who gets caught |
| Bandit | 100 | 1 | Cudgel – melee 18; Whistle – on its 3rd turn and every 3rd after, calls another Bandit | Kill them fast. The Bandits share the wait, so one whistles at a time, and with no free slot they attack instead |

**Marshes enemies (test fights only):** seven more, on the same terms: no missions, placeholder models, numbers that are a first guess.

| Enemy | HP | Slots | Abilities | How to beat it |
|---|---|---|---|---|
| Drowned Man | 160 | 1 | Cold Grip – melee 26; Under the Water – on its 2nd turn and every 3rd after, dives, and its next attack deals +80% | Attacks on every enemy reach it under the water; Shield, block or Taunt the hit it comes up with |
| Will-o'-the-Wisp | 80 | 1 | Cold Flame – ranged 16 and Led Astray for 1 turn | Kill it first, cleanse, use attacks on every enemy, or waste the lost hit on a weak attack |
| Bog Hag | 140 | 1 | Poison Brew – ranged 14 and Poison 8 for 3 turns; Bog Miasma – on her 2nd turn and every 3rd after, Weaken on every hero for 2 turns | Cleanse, and kill her early |
| Rusalka, a drowned maiden | 130 | 1 | Drowning Touch – melee 22; Song from the Deep – every 3rd turn, announced a turn ahead, puts one hero to sleep for 2 turns | Kill or Stun her before she sings; a Taunt turns the song on the taunter; cleanse the sleeper |
| Kikimora, a thin spirit of the house and the bog | 130 | 1 | Unravel – strips every helpful status from the hero, then melee 26 | Do not Shield a hero she can reach, or Taunt her onto one without a Shield |
| Rokita, the devil of the bogs | 320 | 1 | Two actions a turn. Lantern Staff – melee 26, heavy; Devil's Bargain – on his 2nd turn and every 3rd after, one hero deals and takes 50% more damage for 2 turns | Use the bargain: hit hard with that hero while a Shield or a Taunt covers them |
| Wodnik, who keeps drowned souls under cups | 380 | 2 | Undertow – melee 38, heavy; for every ally who falls he heals 60 and deals +20% damage to the end of the fight | Kill him before the others, or bring the others down together |

### Boss: Chieftain

- 460 HP.
- Chieftain's Wrath: melee 34, heavy, 35% Stun.
- On its first turn and every 3rd turn after, Earthquake: hits all heroes for 22, 50% Weaken.
- At 50% HP it enrages once: +40% damage and summons two Thugs into free enemy slots. If the slots are taken, fewer or no Thugs appear.

### Statuses

| Status | Effect |
|---|---|
| Shield | Soaks damage up to its points |
| Empower | +25% damage |
| Poison | Takes the potency as damage at the start of the owner's turn (harmful) |
| Stun | Skips the turn (harmful) |
| Weaken | −30% damage (harmful) |
| Taunt | Opponents' single-target abilities must target this unit |
| Taunted | The owner's single-target attacks must target the unit that applied it (harmful) |
| Bleed | Takes the potency as damage at the start of the owner's turn (harmful) |
| Burn | The same, potency × stacks, up to 5 stacks (harmful) |
| Freeze | +30% damage taken; an enemy acts last (harmful) |
| Curse | −30% damage (harmful) |
| Mark | +50 points of crit chance against the owner, gone after the first crit it takes (harmful) |
| Thorns | Every hit the owner takes returns the potency as damage to the attacker |
| Sparks | Like Thorns, plus a 30% chance to Stun the attacker |
| Blood Oath | +50% damage |
| Shadow | The next enemy hit on the owner misses, the owner counters for the potency, then Shadow ends |
| Iron Wall | A Shield; when an enemy hit breaks it, the attacker takes 20 damage (`ShatterBack`) |
| Inspired | +60% damage |
| Broken | +25% damage taken (harmful) |
| Veiled | Enemies cannot choose the owner as the target of a single-target attack, unless nobody else stands (`Hide`) |
| Breathless | The owner's hits give no Rage; the +10 for a Perfect and damage over time still count (harmful) |
| In the Sack | Skips the turn, off the field; ends when the enemy who applied it dies (`LeaveField`, `EndWithSource`) (harmful) |
| Submerged | Cannot be chosen by single-target abilities, +80% damage, ends with its owner's attack |
| Led Astray | The owner's next single-target attack hits another enemy (`Misdirect`) (harmful) |
| Asleep | Skips the turn; damage that reaches health ends it (`ConsumeOnDamage`) (harmful) |
| Devil's Bargain | +50% damage dealt and +50% damage taken (harmful) |

The default duration is 1 turn unless stated otherwise. Bleed is used by the Bies; Burn, Freeze, Curse, Mark and Sparks exist for the reworked heroes and enemies and use placeholder icons until their own are drawn. The rules follow `docs/design/combat/statuses.md`.

## Encounters

Nine encounters (`Assets/Data/Encounters`, seeded by `EncounterCatalog`) are placeholders for the activities on the world map:

| # | Name | Waves | Enemy HP × / dmg × |
|---|---|---|---|
| 1 | Forest Edge | Thug, Thug | 1.0 / 1.0 |
| 2 | Woodland Path | Thug, Shaman, Thug | 1.0 / 1.0 |
| 3 | Old Oak | Thug, Thug → Shaman, Thug | 1.0 / 1.0 |
| 4 | Windfall | Thug, Brute, Spitter | 1.05 / 1.0 |
| 5 | Misty Ravine | Spitter, Shieldbearer, Shaman → Thug, Brute | 1.1 / 1.05 |
| 6 | Marsh | Spitter, Shaman, Spitter → Thug, Shieldbearer, Thug | 1.15 / 1.1 |
| 7 | Stone Ford | Brute, Shieldbearer, Brute → Shaman, Spitter | 1.2 / 1.1 |
| 8 | Lizard Camp | Shieldbearer, Shaman, Brute → Spitter, Brute, Thug | 1.3 / 1.15 |
| 9 | Chieftain (boss) | Thug, Shieldbearer, Thug → Spitter, Chieftain, Shaman | 1.3 / 1.15 |

Story missions get their own encounters one by one; an encounter named like the mission (`Story01`) replaces its placeholder:

| Mission | Name | Waves | Enemy HP × / dmg × |
|---|---|---|---|
| 1 | Wolves in the Rye | Wolf, Wolf, Wolf, Wolf, Wolf | 1.0 / 1.0 |
| 2 | The Stolen Grain | Wolf, Wolf, Wolf → Kłobuk | 1.0 / 1.0 |

Side activities with their own encounter:

| Activity | Land | Waves | Enemy HP × / dmg × |
|---|---|---|---|
| Wise Woman's Garden | Rye Fields | Wolf, Wolf, Skrzat | 1.0 / 1.0 |

Test fights, only in the debug menu (**Start a fight** > **Test fights** > the land), never on the map. They are listed in `WorldDefinition.testFights` and all use enemy HP and damage × 1.0. In the Rye Fields:

| Test fight | Threat | Waves | What it tries |
|---|---|---|---|
| Boundary Strip | 1 | Bandit, Bandit, Polevik | the healer and the whistle |
| Howl in the Stubble | 2 | Werewolf, Werewolf, Dusiołek | berserk enemies while Rage is choked |
| Noon in the Rye | 2 | Rye Crone, Rye Crone, Skrzat, Polevik | Shields against the heat |
| The Open Grave | 3 | Wąpierz, Wąpierz, Wąpierz, Dusiołek | focused damage against drains |
| Highwaymen | 3 | Bandit, Bandit, Bandit → Werewolf, Werewolf, Bandit | killing before help comes |
| The Bogeyman's Sack | 4 | Bebok, Skrzat, Wąpierz, Polevik | fighting a hero short |
| Full Moon | 5 | Werewolf, Wolf, Wolf, Rye Crone, Polevik | all 5 slots at once |
| Black Harvest | 6 | Bandit, Bandit, Dusiołek → Bebok, Rye Crone, Polevik → Bies, Wąpierz, Werewolf | a long fight for levelled heroes |

In the Marshes, which have no backdrop of their own yet:

| Test fight | Threat | Waves | What it tries |
|---|---|---|---|
| Lights over the Bog | 1 | Wisp, Drowned Man, Wisp | being led astray |
| The Old Jetty | 2 | Drowned Man, Drowned Man, Drowned Man, Wisp | targets that dive in turns |
| Brewing Day | 2 | Bog Hag, Bog Hag, Bog Hag, Wisp | Poison and Weaken |
| Song in the Reeds | 3 | Drowned Man, Drowned Man, Rusalka, Rusalka, Drowned Man | stopping the songs behind a front line |
| Tangled Yarn | 3 | Kikimora, Kikimora, Wisp → Kikimora, Drowned Man, Bog Hag, Wisp | fighting without Shields |
| Souls under the Cups | 4 | Wodnik, Drowned Man, Drowned Man, Kikimora | whom to kill first |
| A Deal with Rokita | 5 | Rokita, Kikimora, Rusalka, Drowned Man, Wisp | using the bargain |
| The Black Water | 6 | Drowned Man, Drowned Man, Wisp → Rokita, Bog Hag → Wodnik, Rusalka, Drowned Man | a long fight for levelled heroes |

Winning one counts like a side activity: it gives the usual rewards and draws the map's side activities again.

## Game flow

- **Start:** the game opens on the Stronghold, its own scene (`Stronghold.unity`, the main screen). It is a 3D camp at night seen at eye level from the road by the signpost, with the forest and mountains behind it, a palisade, a dead tree and graves. Lanterns, glowing windows, the forge fire, a green glow at the Wise Woman's Hut, candles under the Sacred Oak and wisps over the graves light it, and the party stands around the campfire. The Forge, Wise Woman's Hut, Tavern and Shop start in ruins, dark and without smoke; tapping a ruined one only says it is in ruins. Winning the Wise Woman's Garden, a Rye Fields side activity open from the start (threat 1), rebuilds the Wise Woman's Hut; the other buildings are unlocked only by the debug menu for now, which can also ruin them all again. The Sacred Oak, the campfire and the signpost never change. The unlocked buildings are kept in the save (`StrongholdBuildings`). The places have no name labels: the place under the mouse, or under the finger while it presses, gets a thick gold outline instead of the black one (`StrongholdPlace.SetHighlight`). The player taps a place: once unlocked, the Wise Woman's Hut opens brewing (see Potions) and the Forge opens forging (see Equipment); the Sacred Oak, Tavern and Shop say "coming soon" for now, as does the Settings button. Tapping the signpost (**Embark**) opens the world map; Embark needs a full party.
- **Debug menu:** in development builds and the editor, a faint "dbg" button in the top-left corner of every screen opens a debug menu. Its main list is sorted into Battle, Heroes, Items, Schematics, World and Save. **Win battle** (only during a battle) ends the battle at once as a victory, **Skip wave** (only while the player can give orders) kills every enemy of the current wave, so the next wave comes in, or wins the battle after the last one, **Start a fight** lists the lands and, in each, its main quests and side activities: picking one chooses it even when it is not on the map (or its land is still locked) and opens its battle preparation; **Test fights** at the end of the list holds, by land, the fights made for trying enemies out; winning a later main quest this way does not advance the story, **Add 100 gold**, **Empty the wallet** (a second tap confirms), **Add materials** opens a list of every material with its icon and x1, x5 and x10 buttons that add that many to the Storage, **Wipe storage** (a second tap confirms) empties it, **Add potions** opens a list of every potion with x1, x5 and x10 buttons that add that many to the potion bag, **Learn a potion schematic** and **Learn an item schematic** list what has a schematic and learn the one tapped (learned ones are greyed out), **Learn all schematics** (a second tap confirms) unlocks every recipe, **Reset schematics** (a second tap confirms) forgets every learned schematic, **Empty potion bag** (a second tap confirms) empties it, **Add equipment** adds one of the tapped item, **Empty the armoury** (a second tap confirms) removes every item and takes it off the heroes, **Reroll side activities** draws the map's side activities again, **Open all lands** (a second tap confirms) wins story missions until every land is open, **Unlock a hero** lists the locked heroes and unlocks the one tapped (unlocked ones are greyed out), **Unlock all heroes** (a second tap confirms) unlocks them all, **Add hero EXP** lists the heroes with x50, x200 and x1000 buttons, **Level up a hero** raises the hero tapped by one level, **Set every hero's level** sets all heroes to the level picked, locked ones included, **Give a talent** gives a hero the talent tapped and raises their level if it is too low, **Reset talents** (a second tap confirms) forgets every pick (outside a battle, changing levels or talents reloads the screen; in a battle it counts from the next one), **Unlock a building** lists the buildings in ruins and unlocks the one tapped, **Unlock all buildings** (a second tap confirms) unlocks them all, and **Reset all progress** (a second tap confirms) wipes the save, which locks heroes and buildings again, and returns to the Stronghold. Unlocking in the Stronghold reloads it. Release builds have no debug menu.
- **Camp:** tapping the campfire (or a hero at it) flies the camera to the fire. Twelve seats (`GameConfig.campSeats`), room for the whole roster, stand in a horseshoe around the fire: the six from the Stronghold layout behind it, then the arc goes on to both sides at the same spacing (`CampSeatArc`). They hold the heroes who have joined, the starting ones first and then in the order they joined, the layout seats first, then alternately left and right; the other seats are empty, "not joined yet". Tapping a hero moves them into or out of the party of 3; a fourth is refused. Holding a hero shows their abilities, with the level "coming soon", and their weapon and artifact with **Change** (what fits and is free) and **Take off**. **Potions** opens the potion bag with each potion's icon, count and name. **Storage** has two tabs: the materials the player owns, with their icons, counts and names, and the equipment, with how many copies are worn. The party is saved (first 3 heroes by default) and goes into every activity battle. **Back** returns to the Stronghold. Rules: [`design/party.md`](design/party.md). The models, their textures and their layout (`Stronghold.layout.json`) come from the camp scene in Blender, converted at real size, so the heroes sit at the campfire at their normal scale; the campfire burns with a banded toon flame (`Featherguard/Toon Flame`), sparks and embers, and the toon shader takes the point lights of the fire, forge, windows and lanterns. The effects are placed by the layout's `effects` list and built by `StrongholdEffects`: a small fire in the forge hearth, smoke from the forge chimney, candle flames at the Sacred Oak's shrine and in the lanterns, wisps over the graves and low ground mist.
- **World map:** its own scene (`WorldMap.unity`), one modelled valley at night seen from high above by a fixed camera. The Stronghold sits on a hill in the middle, with a road to each of the five lands, ending in an oval arena like the land's battlefield: Rye Fields front left, Marshes front right, Bald Mountain back left, Old Forest back right and, beyond the Smorodina and the Kalinov Bridge, Nav. The scene is built from `Assets/Art/Environment/WorldMap/WorldMap.layout.json`: the terrain and landmark models, the camera, the campfire and lantern lights, the effects (campfire, dragon fire, the forest's green glow, marsh wisps, Nav's ghost light, ground mist) and, per land, where its name and its activity buttons sit. The layout is in metres and the scene places it at one tenth of that size. A land opens when the story reaches it; until then mist covers it and its name says Locked, while an open land shows its story progress. Tapping an open land picks it, and the map starts on the land of the next story mission; tapping a locked land only nudges its name. The picked land shows its 1 to 3 activities as buttons under its name. They all look the same: an icon tells the kind of fight (crossed swords single, three skulls waves, puzzle piece puzzle, horned skull Elite, crowned skull boss), a flag marks the **Main quest**, a pulsing golden star marks a fight that unlocks something, and the threat rating against the party stands under the button. A legend in the corner lists the icons, and the gold owned is in the top right corner. The next story mission takes one of those places as the Main quest. The map always offers at least one side activity: when none was drawn (the story mission took the only place), one is drawn from all open lands. Schematic fights come from `PotionCatalog`. Side activities are drawn again after every won mission. Tapping an activity opens its battle preparation. **Back** returns to the Stronghold. Between the two scenes the camera flies up from the Stronghold into night fog and comes out of it above the map, and the same way back; input and the interface wait until the flight ends. Lands and activities live in `Assets/Data/World` with placeholder encounters. Rules: [`design/world-progression.md`](design/world-progression.md).
- **Battle preparation:** its own scene (`Preparation.unity`): the party stands on a muddy night road facing the first wave of the activity. The heroes' side on the left is lit by a lantern on a post beside a signpost, the enemies' side on the right by a violet glow on the road; a wisp floats between them, with dead trees, graves and ground mist around. Under a full moon the distance holds a hamlet with lit windows, wattle fences, stooks and a scarecrow (`Assets/Art/Environment/Preparation`, with props of the Stronghold and the Rye Fields). A panel shows the activity, its kind (with the number of waves for a waves fight), the land, the threat rating with Daring, the reward (the EXP and the number of reward slots, or what kind of unlock it is), the party and the potions picked. **Change party** opens the Camp straight away, and **Back** in the Camp returns to the same preparation. **Potions** lists the owned potions with − and +: up to 3 potions (`PotionConfig.battleSlots`, several of one kind allowed) go into the battle. The pick is saved and shrinks when potions run out. **Fight** needs a full party and starts the battle with the activity's encounter and the party. **Back** returns to the map. The chosen activity is saved, so the flow survives a restart.
- **Activity battles:** a win advances the story when it was the Main quest, draws the side activities again and shows the victory screen with the EXP and the filled reward slots, or with the unlock. A loss grants nothing; **Retry** returns to the preparation and **World map** to the map. Leaving from the pause menu returns to the map.
- **Fight rewards (`RewardConfig`, `RewardTable`):** every ordinary fight gives EXP to each of the three heroes who fought and fills reward slots. What is in the slots is drawn after the win.
  - **EXP:** 10 for a single or puzzle fight, 15 for waves, 20 for an Elite, 30 for a boss, +20% per threat level above 1; a story mission gives 4 times as much. It raises the heroes' levels.
  - **Slots:** 2 for a single or puzzle fight, 3 for waves or an Elite, 4 for a boss. A slot holds gold (weight 47), materials (38), an EXP boost (13) or loot (2); at most one EXP boost and one loot per fight.
  - **Gold:** 10, +5 per threat level above 1. It is saved and shown on the map and in the Storage; nothing costs gold yet.
  - **EXP boost:** adds twice the EXP of a side activity, also after a story mission.
  - **Loot:** one random weapon or artifact by rarity (70 / 24 / 5, Epic 1 and only from an Elite or a boss).
  - **Daring:** 1.5 times the EXP, gold and materials, and the weight of loot.
  - **Unlocks:** a fight can unlock one schematic, hero or Stronghold building instead (`ActivityDefinition.unlock`). It gives nothing else, no EXP either, and leaves the pool once its unlock is owned. Only schematic fights exist for now.
- **Hero levels (`HeroProgressionConfig`, `HeroLevels`):** every hero has their own level from 1 to 9. The next level costs 100 EXP times the current one (100 from 1 to 2, 800 from 8 to 9, 3600 in all); EXP beyond the cap is not kept. Every level above 1 gives +6% max health and +6% damage, added to the bonuses of equipment. Heroes who did not fight earn nothing. The victory screen fills each hero's EXP bar and shows level-ups; the level is also under the hero's name in the Camp, in the hero's details with the bar and the bonuses, in the preparation and in the battle info. The threat rating compares a fight with the average level of the party.
- **Talents (`TalentDefinition`, `TalentBook`):** at levels 3, 6 and 9 (`HeroProgressionConfig.talentLevels`) the player picks one of two talents for the hero. Nothing is active until the player picks. The pick is made in the hero's details in the Camp (hold a hero, then **Talents**), can be changed there for free and is saved. A golden star marks a hero with a talent to pick, and the victory screen says when a level-up opened one. The battle info lists the hero's talents and shows the abilities as the talents change them. Talents that change the same ability work together, and add to the bonuses of levels and equipment. Only Egon, Wynn and Reina have talents so far:

  | Hero | Level | First talent | Second talent |
  |---|---|---|---|
  | Egon | 3 | **Double Cut:** Sword Cut hits twice at 80% damage | **Frenzy:** Hero's Blow hits 3 different random enemies (fewer when fewer are left), each for the full damage |
  | Egon | 6 | **Call to Arms:** War Shout gives one hero Inspired (+60% damage) instead of Empower (+25%) on the party | **On Your Feet:** War Shout also removes Stun, gives the lost action back and gives Grounded (no Stun) for 1 turn |
  | Egon | 9 | **Strong Arm:** +20% damage | **Hardened Body:** +20% max health |
  | Wynn | 3 | **Stubborn Root:** Taunted lasts 1 turn longer | **Living Thorns:** Thorns last 1 turn longer |
  | Wynn | 6 | **Old Oak:** +30% max health | **Bark Skin:** Thorns also give a Shield of 10 for 1 turn (the 20 of a perfect Thorn Guard replaces it) |
  | Wynn | 9 | **Blood Sap:** the damage his Thorns deal heals him, whoever wears them | **Barbed Thorns:** his Thorns have a 20% chance to put Bleed (5/turn, 3 turns) or Stun (1 turn) on the attacker |
  | Reina | 3 | **Conductor:** every jump of Chain Lightning keeps 80% instead of 60% | **Breaking Storm:** Perun's Storm also puts Broken (+25% damage taken) on every enemy for 2 turns |
  | Reina | 6 | **Second Wind:** Call of Thunder gives another hero one more action this turn instead of the attack; not Reina herself, and it does nothing for a Stunned hero | **Double Call:** the hero Call of Thunder picks attacks a random enemy twice |
  | Reina | 9 | **Returning Bolt:** Chain Lightning jumps 2 more times, to enemies it has already hit (also to a lone one) | **Storm Veil:** Call of Thunder also gives Reina Veiled for the enemies' next turn: single-target attacks cannot choose her, and a charged strike aimed at her picks someone else. Attacks on the whole party still hit her, and so does everything when she is the last one standing |
- **Materials:** 22 materials (`Assets/Data/Materials`, seeded by `MaterialCatalog`), each with its icon in its rarity frame: three per land (Common, Uncommon, Rare) and four Epic and three Legendary ones that drop in any land. A reward slot with materials holds one of the land's: 3 of a Common, 2 of an Uncommon or 1 of a Rare one, by weight (70 / 25 / 5, Uncommon and Rare rising with the threat level). It has a 2% chance of a universal Epic one and a 0.3% chance of a Legendary one instead. The numbers live in `MaterialConfig`.
- **Potions:** 15 potions (`Assets/Data/Potions`) and their recipes (`Assets/Data/Recipes`), seeded by `PotionCatalog` from [`design/potions.md`](design/potions.md); potions have no rarity. Tapping the Wise Woman's Hut opens brewing: a grid of every potion, where a recipe not learned yet is dark and Locked. Picking a potion shows its effect, how many the player owns, and each ingredient with the amount owned and needed for the chosen count; − and + choose 1 to 10 (`PotionConfig.maxBrew`), and **Brew** takes the materials and adds the potions to the bag. Recipes cost no gold yet. The Healing Draught is known from the start..
- **Potions in battle:** the picked potions sit in a tile in the lower left corner with their counts. During the player's turn a potion is dragged from the tile onto its target with the same arrow as a hero; its valid targets light up (living heroes, fallen heroes, every hero or every enemy, by the potion), and letting go anywhere else cancels. Using one is an extra action: it uses no hero's action, does not end the turn, has no timing prompt, and several can be used in one turn. A used potion leaves the bag at once, so it is spent even if the battle is lost; unused ones stay. Effects: heal a share of max health, remove every harmful status or one status, apply a status (Mark, Weaken, Burn, Warded blocks harmful statuses, Grounded blocks Stun, Might +30% damage, Hallowed blocks Burn, from Gromnica Light), a Shield of a share of max health, flat damage, Rage, and reviving a fallen hero, who can act in that turn.
- **Info on hold:** during the player's turn, holding a hero or an enemy still for 0.45 s (`BattlePresentationConfig.holdToInspect`) shows a panel at the top with its name, health, statuses and what its attack, skill and Rage (or an enemy's special) do. Holding a potion in the tile shows its effect, its target and how many are left, at any time. The texts of abilities are built from their effects, so they follow the data. The panel hides on release; a hold never uses the hero's skill, and a held potion is only used if it is then dropped on a target. With a mouse, the right button does the same at once: right-click and hold a unit or a potion to see the panel, and right-click a hero in the Camp to open their details. A right click never selects, drags or uses anything.
- **Equipment:** 24 items (`Assets/Data/Equipment`, seeded by `EquipmentCatalog` from [`design/equipment.md`](design/equipment.md)): 4 weapons per class (+5 / 10 / 15 / 20% damage by rarity) and 8 artifacts (the same for max health), Common to Epic; every item above Common has a trait (`ItemTrait`). Tapping the **Forge** in the Stronghold opens the same screen as the Wise Woman's Hut: it takes materials and adds the item to the armoury, up to 3 at once, with no minigame and no gold cost. Common items are known from the start; each of the other 18 has its own schematic fight. A hero wears one weapon of their class and one artifact, one copy per hero; they are changed in the hero's details in the Camp and work in every battle. The battle info of a hero lists the traits.
- **Schematic fights:** every other potion has one schematic fight, a single fight among its land's side activities from a story threshold (`ActivityDefinition.schematic`, `availableAfter`): Cleansing Brew, Wolf's Fury and Sheaf Ward in the Rye Fields from the start, Wisp Oil and Bog Mist in the Marshes after mission 3, Fire Flask and Storm Draught on Bald Mountain after 6, Heartwood Brew in the Old Forest after 11, Gromnica Light in Nav after 15, and the potions of Epic and Legendary materials after their lands' bosses (Firebird Draught 12, Dead Water Tincture 17, Kupala Dew Elixir 21, Living Water 23, Fern Flower Elixir 25). The map only shows that the fight unlocks something and the preparation that it is a schematic; the victory screen names the recipe learned. A fight whose schematic is learned never comes back.
- **Travel between scenes:** the camera flies towards the place and dark fog covers the cut (`SceneTravel`, `FogCurtain`, `CameraFlight`): from the Stronghold to the map, from the map down into the land of the picked activity, from preparation down the road, and into the battle, where the camera sinks over the battlefield before the units drop in. Back from preparation, and after a battle, the map opens over that land and rises to the overview. Changing the party from preparation cuts straight to the Camp.
- **Entering the battle (placeholder):** heroes, then enemies, summons and new waves drop from above one after another, squash on landing and raise dust. `spawnHeight`, `dropTime` and `spawnInterval` in `BattlePresentationConfig` set the height, the fall and the pace.
- **Battle backdrops:** an activity's battle is fought in front of its land's backdrop, a prefab with a `BattleBackdrop` component that also sets the sky, the fog, the key light and the colour grading. The Rye Fields have one: the clearing in the rye at noon, with a hazy sun, haze over the far field and a heat shimmer on the far field, trees and hills. The other lands, and test encounters without an activity, use the prototype arena until theirs is made. **Rebuild Battle Scene** builds every backdrop from `Assets/Art/Environment/<Land>/<Land>.layout.json` (`BackdropBuilder`, with the colours per land in its `Looks`).
- **Battle without an activity:** pressing Play in the Battle scene with no chosen activity opens the world map, unless a test encounter is set (**Featherguard > Test Encounter**), which the battle then fights. A test encounter also replaces the encounter of any activity battle in the editor.
- **Save:** `featherguard_save.json` in the persistent data path keeps the party, the story progress, the chosen activity, the map's side activities, the gold, the EXP and talents of every hero, the materials in the Storage, the potion bag, the learned schematics, the equipment and who wears it.

## Presentation

- **Visuals:** low-poly characters, generated procedurally in Blender, with animations Idle, Attack, Cast, Hit, Death and Victory. Portraits are rendered from the same models.
- **Toon shading:** every unit is drawn with the `Featherguard/Toon` shader: flat light bands, a cool shadow colour and a dark outline. The settings live in `Assets/Art/Materials/Toon.mat`; each unit keeps its own texture and colour.
- **Impact effects:** an ability can draw an extra effect on the target when its hit lands (`AbilityVisuals.impactEffect`). The Bies' Rending Claws draws three ember claw slashes with a dark outline that cut in, hold and fade within about 0.35 s; their shape and colours are tuned on its AbilityVisuals asset.
- **Timing prompts (temporary, `BattlePresentationConfig.timingPrompts`):** every timed hero action plays the gesture on its `AbilityVisuals.gesture`. Without one, it shows a white ring shrinking onto a gold circle on the target for 0.8 s; a tap anywhere or Space is judged against the moment they meet: within 0.06 s Perfect, within 0.15 s Good, otherwise Miss (windows in `BattleRules`, scaled by the gesture's `windowScale`). The other gestures play in a panel in the middle of the screen:
  - **Ring:** the ring above.
  - **Series:** numbered rings at different places, each tapped as it closes; Space works too.
  - **Slash:** swipe through the gold gate in the arrow's direction as the ring closes.
  - **Charge:** hold (or hold Space), release with the bar in the gold zone; holding too long is a Miss.
  - **Trace:** draw along the shown line from the gold dot; judged by how much of the line is covered and how far the stroke strays.
  - **Guide:** hold the light and follow it along the path; judged by the share of time the finger stays on it.
  - **Spin:** circle around the centre the given number of times; Perfect within 65% of the time limit.
  - **Sign:** a sign is shown, then drawn from memory; judged by a stroke matcher against the sign.
  - **Sequence:** several gestures in a row; Perfect only if every step is Perfect, Good if at least 60% of the steps hit.
  - Series and Sequence are judged the same way over their parts. Gesture logic is plain C# (`GestureRun` subclasses) drawn through a `GestureSketch` by the HUD.

  Before each damaging enemy hit the enemy leaps to its target (a ranged one stays in its place) and swings; just before the hit lands time slows down for 0.6 s, a ring closes on the hero and BLOCK! shows above it. Tapping the attacked hero in that time is a good block, within 0.07 s of the ring closing a perfect one; taps elsewhere or earlier do nothing, and when the action hits several heroes any of them can be tapped. The tap ends the slow motion and the hit lands (`BlockRun`, `GameClock.Speed`). GOOD / PERFECT! (or BLOCK / PERFECT BLOCK!) pops up over the unit, with a placeholder sound from `SfxSynth`: a click for a good action, a metal clank for any block, and a bright chime on top of either for a perfect result. With the switch off, every attack and block is a Miss and enemy turns don't wait.
- **Icons and sounds:** procedural, generated by `IconFactory` and `SfxSynth`.
- **Timing:** feedback timings live in `BattlePresentationConfig.asset`. Hitstop, camera shake and popups are configured in `GameConfig.feedback`.
- **UI:** landscape, 1920×1080 reference resolution, safe area, generous tap tolerance, pause menu with sound toggle and an option to leave the battle for the world map.

