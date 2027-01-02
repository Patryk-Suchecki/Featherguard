using System.Collections.Generic;
using System.Linq;
using Featherguard.Battle;
using Featherguard.Battle.Presentation;
using Featherguard.Feedback;
using UnityEngine;

namespace Featherguard.EditorTools
{
    public static class AbilityCatalog
    {
        static readonly Color Spark = new(1f, 0.62f, 0.15f);
        static readonly Color Ember = new(1f, 0.45f, 0.1f);

        public static (Dictionary<string, AbilityDefinition> Abilities, AbilityVisuals[] Visuals) Build(Seeder seeder, IReadOnlyDictionary<string, StatusDefinition> statuses)
        {
            AbilityDelivery Melee() => new MeleeDelivery();
            AbilityDelivery Blow(float recovery) => new MeleeDelivery { recovery = recovery, faceTarget = true };
            AbilityDelivery Cut() => new MeleeDelivery { faceTarget = true };
            AbilityDelivery Shout() => new InstantDelivery { shake = 0.1f };
            AbilityDelivery Magic() => new ProjectileDelivery { speed = 10f, arc = 0.05f };
            AbilityDelivery Instant() => new InstantDelivery();
            ImpactEffect Thunder(ShatterEffect effect)
            {
                effect.core = new Color(0.92f, 0.97f, 1f);
                effect.edge = new Color(0.11f, 0.42f, 1f);
                effect.outline = new Color(0.01f, 0.008f, 0.05f);
                return effect;
            }
            ShatterEffect Splinters(ShatterEffect effect)
            {
                effect.core = new Color(0.83f, 0.73f, 0.42f);
                effect.edge = new Color(0.11f, 0.19f, 0.025f);
                effect.outline = new Color(0.012f, 0.016f, 0.008f);
                return effect;
            }
            AbilityEffect Damage(int power) => new DamageEffect { power = power };
            AbilityEffect Heal(int power) => new HealEffect { power = power };
            AbilityEffect Status(string id, int turns = 1, int potency = 0, float chance = 1f, bool onSelf = false, bool perfect = false) => new ApplyStatusEffect
            {
                application = new StatusApplication
                {
                    status = statuses[id], turns = turns, potency = potency, chance = chance, onSelf = onSelf,
                    condition = perfect ? StatusCondition.PerfectTiming : StatusCondition.Always,
                },
            };

            var abilities = new Dictionary<string, AbilityDefinition>();
            var visuals = new List<AbilityVisuals>();

            void Add(string id, string name, AbilityTarget target, System.Func<AbilityDelivery> delivery, string state, Color color, SfxId cast, SfxId impact,
                int hits = 1, bool heavy = false, float hitstop = 0f, bool bladeTrail = false, ImpactEffect impactEffect = null, ImpactEffect castEffect = null, TimingGesture gesture = null, bool alwaysTimed = false, int charge = 0, params AbilityEffect[] effects)
            {
                var ability = seeder.Seed<AbilityDefinition>($"{ContentPaths.Abilities}/{id}.asset", a =>
                {
                    a.displayName = name;
                    a.target = target;
                    a.hits = hits;
                    a.effects = effects.ToArray();
                    a.alwaysTimed = alwaysTimed;
                    a.chargeTurns = charge;
                });
                abilities[id] = ability;
                visuals.Add(seeder.Seed<AbilityVisuals>($"{ContentPaths.AbilityVisuals}/{id}.asset", v =>
                {
                    v.delivery = delivery();
                    v.animationState = state;
                    v.heavy = heavy;
                    v.hitstop = hitstop;
                    v.bladeTrail = bladeTrail;
                    v.fxColor = color;
                    v.castSound = cast;
                    v.impactSound = impact;
                    v.impactEffect = impactEffect;
                    v.castEffect = castEffect;
                    v.gesture = gesture;
                }, v => v.ability = ability));
            }

            void AddHeroes()
            {
                var amber = new Color(1f, 0.72f, 0.25f);
                var leaf = new Color(0.45f, 0.95f, 0.45f);
                var thorn = new Color(0.3f, 0.55f, 0.12f);
                var storm = new Color(0.55f, 0.78f, 1f);

                Add("WarriorAttack", "Sword Cut", AbilityTarget.Enemy, Cut, "Attack", Spark, SfxId.Slash, SfxId.Hit, hitstop: 0.13f, bladeTrail: true,
                    impactEffect: new ShatterEffect { shards = 10, speed = 5f, shardSize = 0.2f, ringReach = 0f, cutLength = 3.4f, cutAngle = 72f, cutWidth = 0.12f, duration = 0.45f },
                    gesture: new SlashGesture { angle = 0f, closeTime = 0.9f, tolerance = 40f },
                    effects: new[] { Damage(30), Status("Bleed", 3, 5, perfect: true) });
                Add("WarriorSupport", "War Shout", AbilityTarget.AllAllies, Shout, "Cast", new Color(1f, 0.6f, 0.2f), SfxId.Rage, SfxId.Buff,
                    castEffect: new ShatterEffect { shards = 16, speed = 5.5f, shardSize = 0.22f, ringReach = 7f, cutLength = 0f, duration = 0.75f },
                    gesture: new SeriesGesture { count = 2, interval = 0.5f, approach = 0.9f }, alwaysTimed: true,
                    effects: new[] { Status("Empower", 2), Status("Empower", 3, perfect: true) });
                Add("WarriorSpecial", "Hero's Blow", AbilityTarget.Enemy, () => Blow(0.95f), "Rage", new Color(1f, 0.7f, 0.25f), SfxId.Slash, SfxId.Smash, heavy: true, hitstop: 0.24f, bladeTrail: true, impactEffect: new ShatterEffect(),
                    gesture: new SequenceGesture
                    {
                        windowScale = 0.85f,
                        steps = new TimingGesture[]
                        {
                            new SlashGesture { angle = 0f, closeTime = 0.8f, tolerance = 35f },
                            new SlashGesture { angle = 135f, closeTime = 0.8f, tolerance = 35f },
                            new SlashGesture { angle = 270f, closeTime = 0.8f, tolerance = 35f },
                        },
                    }, alwaysTimed: true,
                    effects: new[] { Damage(85), Status("Stun", perfect: true) });

                Add("ThornWardenAttack", "Thorn Lash", AbilityTarget.Enemy, Cut, "Attack", thorn, SfxId.Whoosh, SfxId.Smash, hitstop: 0.13f, bladeTrail: true,
                    impactEffect: new ThornLashEffect { blow = Splinters(new ShatterEffect { shards = 14, speed = 5.5f, shardSize = 0.22f, ringReach = 2.6f, cutLength = 3.2f, cutAngle = 50f, cutWidth = 0.14f, duration = 0.5f }) },
                    gesture: new RingGesture { closeTime = 0.8f },
                    effects: new[] { Damage(16), Status("Taunted"), Status("Weaken", perfect: true) });
                Add("ThornWardenSupport", "Thorn Guard", AbilityTarget.Ally, () => new ThornGuardDelivery(), "Cast", thorn, SfxId.Magic, SfxId.Shield,
                    castEffect: Splinters(new ShatterEffect { shards = 14, speed = 4.5f, shardSize = 0.2f, ringReach = 4.5f, cutLength = 0f, duration = 0.6f }),
                    gesture: new TraceGesture { shape = GestureShape.Thorns, size = 300f, timeLimit = 2.2f, tolerance = 55f }, alwaysTimed: true,
                    effects: new[] { Status("Thorns", 2, 8), Status("Shield", potency: 20, perfect: true) });
                Add("ThornWardenSpecial", "Bramble Wall", AbilityTarget.AllAllies, () => new BrambleWallDelivery { shake = 0.2f, standTime = 2f, coilHeight = 0.5f }, "Rage", thorn, SfxId.Smash, SfxId.Shield, heavy: true, bladeTrail: true,
                    castEffect: Splinters(new ShatterEffect { shards = 24, speed = 6.5f, shardSize = 0.28f, ringReach = 8f, cutLength = 0f, duration = 0.75f }),
                    gesture: new SequenceGesture
                    {
                        windowScale = 0.85f,
                        steps = new TimingGesture[]
                        {
                            new TraceGesture { shape = GestureShape.Shield, size = 260f, timeLimit = 2f, tolerance = 50f },
                            new RingGesture { closeTime = 0.7f },
                        },
                    }, alwaysTimed: true,
                    effects: new[] { Status("Thorns", 2, 20), Status("Thorns", 3, 20, perfect: true) });

                Add("HealerAttack", "Amber Spark", AbilityTarget.Enemy, Magic, "Attack", amber, SfxId.Magic, SfxId.Hit,
                    gesture: new ChargeGesture { fillTime = 1.1f, zone = 0.8f },
                    effects: new[] { Damage(14), Status("Mark", perfect: true) });
                Add("HealerSupport", "Oak Blessing", AbilityTarget.Ally, Instant, "Cast", leaf, SfxId.None, SfxId.Heal,
                    gesture: new GuideGesture { shape = GestureShape.Wave, size = 320f, travelTime = 1.5f, tolerance = 70f }, alwaysTimed: true,
                    effects: new AbilityEffect[] { new HealEffect { power = 40, overflowShield = statuses["Shield"] }, new PerfectTimingEffect { effect = new CleanseEffect() } });
                Add("HealerSpecial", "Grace of the Oak", AbilityTarget.AllAllies, Instant, "Cast", leaf, SfxId.None, SfxId.Heal, heavy: true,
                    gesture: new SignGesture { shape = GestureShape.Circle, size = 230f, showTime = 0.9f, drawTime = 2.5f }, alwaysTimed: true,
                    effects: new[] { Heal(45), new CleanseEffect(), Status("Shield", potency: 25, perfect: true) });

                Add("ThundercallerAttack", "Chain Lightning", AbilityTarget.Enemy, () => new ChainLightningDelivery(), "Attack", storm, SfxId.Magic, SfxId.Hit, hitstop: 0.07f, bladeTrail: true,
                    impactEffect: Thunder(new ShatterEffect { shards = 12, speed = 5f, shardSize = 0.2f, ringReach = 2.6f, cutLength = 0f, duration = 0.45f }),
                    gesture: new SeriesGesture { count = 3, interval = 0.32f, approach = 0.75f },
                    effects: new[] { new ChainDamageEffect { power = 22, falloff = 0.6f }, Status("Stun", chance: 0.5f, perfect: true) });
                Add("ThundercallerSupport", "Call of Thunder", AbilityTarget.Ally, () => new ThunderCallDelivery(), "Cast", storm, SfxId.Magic, SfxId.Buff,
                    castEffect: Thunder(new ShatterEffect { shards = 16, speed = 5f, shardSize = 0.2f, ringReach = 5f, cutLength = 0f, duration = 0.6f }),
                    gesture: new SpinGesture { turns = 2, timeLimit = 2f }, alwaysTimed: true,
                    effects: new OrderAttackEffect());
                Add("ThundercallerSpecial", "Perun's Storm", AbilityTarget.AllEnemies, () => new ThunderStormDelivery(), "Rage", storm, SfxId.Magic, SfxId.Smash, heavy: true, hitstop: 0.12f, bladeTrail: true,
                    impactEffect: Thunder(new ShatterEffect { shards = 20, ringReach = 3.6f, cutLength = 0f }),
                    castEffect: Thunder(new ShatterEffect { shards = 18, speed = 6f, shardSize = 0.24f, ringReach = 9f, cutLength = 0f, duration = 0.7f }),
                    gesture: new SignGesture { shape = GestureShape.Lightning, size = 260f, showTime = 0.8f, drawTime = 2.2f, goodScore = 0.82f, perfectScore = 0.91f }, alwaysTimed: true,
                    effects: new[] { Damage(50), Status("Stun", perfect: true) });

                var blood = new Color(0.75f, 0.1f, 0.12f);
                var shadow = new Color(0.45f, 0.3f, 0.7f);

                Add("BerserkerAttack", "Reckless Axe", AbilityTarget.Enemy, Melee, "Attack", blood, SfxId.Slash, SfxId.Hit,
                    gesture: new SlashGesture { angle = 315f, closeTime = 0.85f, tolerance = 40f },
                    effects: new AbilityEffect[] { new RampingDamageEffect { power = 26, maxBonus = 1f }, Status("Bleed", 2, 5, perfect: true) });
                Add("BerserkerSupport", "Blood Oath", AbilityTarget.Ally, Instant, "Cast", blood, SfxId.Rage, SfxId.Buff,
                    gesture: new ChargeGesture { fillTime = 1f, zone = 0.8f }, alwaysTimed: true,
                    effects: new AbilityEffect[] { new HealthCostEffect { fraction = 0.15f }, Status("Oath", 2), Status("Oath", 3, perfect: true) });
                Add("BerserkerSpecial", "Blood Feast", AbilityTarget.Enemy, Melee, "Attack", blood, SfxId.Slash, SfxId.Smash, heavy: true,
                    gesture: new SequenceGesture
                    {
                        windowScale = 0.85f,
                        steps = new TimingGesture[]
                        {
                            new SlashGesture { angle = 315f, closeTime = 0.8f, tolerance = 35f },
                            new SlashGesture { angle = 45f, closeTime = 0.8f, tolerance = 35f },
                            new RingGesture { closeTime = 0.7f },
                        },
                    }, alwaysTimed: true,
                    effects: new AbilityEffect[] { new DrainEffect { power = 75, heal = 0.5f }, Status("Weaken", perfect: true) });

                Add("AssassinAttack", "Bleeding Edge", AbilityTarget.Enemy, Melee, "Attack", blood, SfxId.Slash, SfxId.Hit,
                    gesture: new SlashGesture { angle = 180f, closeTime = 0.7f, tolerance = 35f },
                    effects: new[] { Damage(14), Status("Bleed", 3, 6), Status("Mark", perfect: true) });
                Add("AssassinSupport", "Shadow", AbilityTarget.Ally, Instant, "Cast", shadow, SfxId.Whoosh, SfxId.Buff,
                    gesture: new GuideGesture { shape = GestureShape.Arc, size = 300f, travelTime = 1.3f, tolerance = 65f }, alwaysTimed: true,
                    effects: new[] { Status("Shadow", 1, 20), Status("Empower", perfect: true) });
                Add("AssassinSpecial", "Red Harvest", AbilityTarget.AllEnemies, Instant, "Attack", blood, SfxId.Slash, SfxId.Smash, heavy: true,
                    gesture: new SeriesGesture { count = 4, interval = 0.28f, approach = 0.7f }, alwaysTimed: true,
                    effects: new AbilityEffect[] { new CritOnStatusEffect { power = 45, status = statuses["Bleed"] }, Status("Bleed", 3, 6, perfect: true) });

                var steel = new Color(0.6f, 0.68f, 0.8f);

                Add("ShielderAttack", "Shield Bash", AbilityTarget.Enemy, Melee, "Attack", steel, SfxId.Slash, SfxId.Smash,
                    gesture: new ChargeGesture { fillTime = 0.9f, zone = 0.8f },
                    effects: new AbilityEffect[] { new ShieldBashEffect { power = 12, shieldShare = 0.5f }, Status("Shield", potency: 10, onSelf: true, perfect: true) });
                Add("ShielderSupport", "Guard", AbilityTarget.Ally, Instant, "Cast", steel, SfxId.None, SfxId.Shield,
                    gesture: new TraceGesture { shape = GestureShape.Shield, size = 280f, timeLimit = 2f, tolerance = 55f }, alwaysTimed: true,
                    effects: new[] { Status("Shield", potency: 30), Status("Shield", potency: 15, onSelf: true, perfect: true) });
                Add("ShielderSpecial", "Iron Wall", AbilityTarget.AllAllies, Instant, "Cast", steel, SfxId.Shield, SfxId.Shield, heavy: true,
                    gesture: new SequenceGesture
                    {
                        windowScale = 0.85f,
                        steps = new TimingGesture[]
                        {
                            new TraceGesture { shape = GestureShape.Shield, size = 260f, timeLimit = 2f, tolerance = 50f },
                            new ChargeGesture { fillTime = 0.9f, zone = 0.8f },
                        },
                    }, alwaysTimed: true,
                    effects: new[] { Status("IronWall", 1, 35), Status("IronWall", 2, 35, perfect: true) });
            }

            Add("GruntAttack", "Club", AbilityTarget.Enemy, Melee, "Attack", Spark, SfxId.Slash, SfxId.Hit, effects: Damage(15));
            Add("ShamanAttack", "Hex", AbilityTarget.Enemy, Magic, "Attack", new Color(0.8f, 0.4f, 1f), SfxId.Magic, SfxId.Hit, effects: new[] { Damage(12), Status("Weaken", chance: 0.5f) });
            Add("ShamanSupport", "Dark Mending", AbilityTarget.Ally, Instant, "Cast", new Color(0.8f, 0.45f, 1f), SfxId.None, SfxId.Heal, effects: Heal(25));
            Add("BruteAttack", "Crush", AbilityTarget.Enemy, Melee, "Attack", Spark, SfxId.Slash, SfxId.Smash, heavy: true, effects: new[] { Damage(26), Status("Stun", chance: 0.25f) });
            Add("SpitterAttack", "Venom", AbilityTarget.Enemy, Magic, "Attack", new Color(0.5f, 1f, 0.2f), SfxId.Magic, SfxId.Hit, effects: new[] { Damage(9), Status("Poison", 2, 6, 0.7f) });
            Add("GuardAttack", "Spear Thrust", AbilityTarget.Enemy, Melee, "Attack", Spark, SfxId.Slash, SfxId.Hit, effects: Damage(14));
            Add("GuardSupport", "Shield Wall", AbilityTarget.Ally, Instant, "Cast", new Color(0.45f, 0.7f, 1f), SfxId.None, SfxId.Shield, effects: new[] { Status("Shield", potency: 30), Status("Taunt", onSelf: true) });
            Add("ChieftainSpecial", "Earthquake", AbilityTarget.AllEnemies, Instant, "Attack", new Color(1f, 0.45f, 0.15f), SfxId.Smash, SfxId.Smash, heavy: true, effects: new[] { Damage(22), Status("Weaken", chance: 0.5f) });
            Add("ChieftainAttack", "Chieftain's Wrath", AbilityTarget.Enemy, Melee, "Attack", Spark, SfxId.Slash, SfxId.Smash, heavy: true, effects: new[] { Damage(34), Status("Stun", chance: 0.35f) });
            Add("BiesAttack", "Rending Claws", AbilityTarget.Enemy, Melee, "Attack", Ember, SfxId.Slash, SfxId.Smash, heavy: true, impactEffect: new ClawSlashEffect(), effects: new[] { Damage(24), Status("Bleed", 3, 6) });
            Add("BiesSpecial", "Howl", AbilityTarget.AllEnemies, Instant, "Cast", Ember, SfxId.Rage, SfxId.Magic, heavy: true, effects: Status("Weaken"));
            Add("WolfAttack", "Bite", AbilityTarget.Enemy, Melee, "Attack", Ember, SfxId.Slash, SfxId.Hit, effects: Damage(42));
            Add("WolfSpecial", "Pack Howl", AbilityTarget.AllAllies, Instant, "Cast", Ember, SfxId.Rage, SfxId.Buff, effects: Status("Empower"));
            Add("KlobukAttack", "Grain Thresher", AbilityTarget.Enemy, Melee, "Attack", new Color(1f, 0.72f, 0.2f), SfxId.Rage, SfxId.Smash, heavy: true, charge: 3, effects: Damage(150));
            Add("SkrzatAttack", "Dizzy Knock", AbilityTarget.Enemy, Melee, "Attack", new Color(0.85f, 0.75f, 0.45f), SfxId.Slash, SfxId.Hit, effects: new[] { Damage(12), Status("Stun") });
            AddHeroes();
            return (abilities, visuals.ToArray());
        }
    }
}
