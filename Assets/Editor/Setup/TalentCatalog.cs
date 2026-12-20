using System.Collections.Generic;
using Featherguard.Battle;
using UnityEngine;

namespace Featherguard.EditorTools
{
    public static class TalentCatalog
    {
        public static Dictionary<string, TalentTier[]> Build(Seeder seeder, IReadOnlyDictionary<string, StatusDefinition> statuses)
        {
            TalentDefinition Talent(string id, string name, string description, AbilityChange[] changes = null, ItemTrait[] traits = null) =>
                seeder.Seed<TalentDefinition>($"{ContentPaths.Talents}/{id}.asset", t =>
                {
                    t.displayName = name;
                    t.description = description;
                    t.changes = changes ?? new AbilityChange[0];
                    t.traits = traits ?? new ItemTrait[0];
                });
            AbilityChange[] Change(AbilityChange change) => new[] { change };
            ItemTrait[] Trait(ItemTrait trait) => new[] { trait };
            ItemTrait Stat(StatType stat, float multiply) => new StatTrait { modifiers = new[] { new StatModifier(stat, multiply: multiply) } };
            StatusApplication Status(string id, int turns = 1, int potency = 0, bool onSelf = false) => new() { status = statuses[id], turns = turns, potency = potency, onSelf = onSelf };
            TalentTier Tier(TalentDefinition first, TalentDefinition second) => new() { options = new[] { first, second } };

            return new Dictionary<string, TalentTier[]>
            {
                ["Warrior"] = new[]
                {
                    Tier(
                        Talent("WarriorDoubleCut", "Double Cut", "Sword Cut hits twice, each hit for 80% damage.",
                            Change(new ChangeHits { slot = AbilitySlot.Attack, hits = 2, hitDamage = 0.8f })),
                        Talent("WarriorFrenzy", "Frenzy", "Hero's Blow hits 3 random enemies instead of one.",
                            Change(new HitRandomEnemies { slot = AbilitySlot.Rage, count = 3 }))),
                    Tier(
                        Talent("WarriorCallToArms", "Call to Arms", "War Shout inspires one ally instead of the whole party: +60% damage instead of +25%.",
                            Change(new FocusOneAlly { slot = AbilitySlot.Support, replaced = statuses["Empower"], status = statuses["Inspired"] })),
                        Talent("WarriorOnYourFeet", "On Your Feet", "War Shout also wakes Stunned allies, who can act at once, and protects the party from Stun for 1 turn.",
                            Change(new AddEffects
                            {
                                slot = AbilitySlot.Support,
                                effects = new AbilityEffect[] { new WakeEffect { status = statuses["Stun"] }, new ApplyStatusEffect { application = Status("Grounded") } },
                            }))),
                    Tier(
                        Talent("WarriorStrongArm", "Strong Arm", "+20% damage.", traits: Trait(Stat(StatType.Damage, 0.2f))),
                        Talent("WarriorHardenedBody", "Hardened Body", "+20% max health.", traits: Trait(Stat(StatType.MaxHealth, 0.2f)))),
                },
                ["ThornWarden"] = new[]
                {
                    Tier(
                        Talent("ThornWardenLongTaunt", "Stubborn Root", "Taunted lasts 1 turn longer.",
                            traits: Trait(new LongerStatusTrait { status = statuses["Taunted"], turns = 1 })),
                        Talent("ThornWardenLongThorns", "Living Thorns", "Thorns last 1 turn longer.",
                            traits: Trait(new LongerStatusTrait { status = statuses["Thorns"], turns = 1 }))),
                    Tier(
                        Talent("ThornWardenOldOak", "Old Oak", "+30% max health.", traits: Trait(Stat(StatType.MaxHealth, 0.3f))),
                        Talent("ThornWardenBarkSkin", "Bark Skin", "Thorns also give a Shield of 10 for 1 turn.",
                            traits: Trait(new StatusShieldTrait { status = statuses["Thorns"], shield = statuses["Shield"], turns = 1, points = 10 }))),
                    Tier(
                        Talent("ThornWardenBloodSap", "Blood Sap", "Damage dealt by his Thorns heals Wynn, whoever wears them.",
                            traits: Trait(new RetaliationHealTrait { status = statuses["Thorns"], share = 1f })),
                        Talent("ThornWardenBarbedThorns", "Barbed Thorns", "His Thorns have a 20% chance to Bleed or Stun the attacker.",
                            traits: Trait(new RetaliationStatusTrait { status = statuses["Thorns"], chance = 0.2f, applications = new[] { Status("Bleed", 3, 5), Status("Stun") } }))),
                },
                ["Thundercaller"] = new[]
                {
                    Tier(
                        Talent("ThundercallerConductor", "Conductor", "Every jump of Chain Lightning keeps 80% of the hit instead of 60%.",
                            Change(new ChangeChain { slot = AbilitySlot.Attack, extraFalloff = 0.2f })),
                        Talent("ThundercallerBreakingStorm", "Breaking Storm", "Perun's Storm leaves enemies Broken for 2 turns: they take 25% more damage.",
                            Change(new AddEffects { slot = AbilitySlot.Rage, effects = new AbilityEffect[] { new ApplyStatusEffect { application = Status("Broken", 2) } } }))),
                    Tier(
                        Talent("ThundercallerSecondWind", "Second Wind", "Call of Thunder gives another hero one more action this turn instead of the attack. Reina cannot choose herself.",
                            Change(new ReplaceEffects { slot = AbilitySlot.Support, effects = new AbilityEffect[] { new ExtraTurnEffect() }, othersOnly = true })),
                        Talent("ThundercallerDoubleCall", "Double Call", "The hero Call of Thunder picks attacks twice, each time a random enemy.",
                            Change(new ReplaceEffects { slot = AbilitySlot.Support, effects = new AbilityEffect[] { new OrderAttackEffect { times = 2 } } }))),
                    Tier(
                        Talent("ThundercallerReturningBolt", "Returning Bolt", "Chain Lightning jumps 2 more times, to enemies it has already hit.",
                            Change(new ChangeChain { slot = AbilitySlot.Attack, returnJumps = 2 })),
                        Talent("ThundercallerStormVeil", "Storm Veil", "After Call of Thunder enemies cannot target Reina until her next turn. Attacks on the whole party still hit her, and so does everything when she stands alone.",
                            Change(new AddEffects { slot = AbilitySlot.Support, effects = new AbilityEffect[] { new ApplyStatusEffect { application = Status("Veiled", onSelf: true) } } }))),
                },
            };
        }
    }
}
