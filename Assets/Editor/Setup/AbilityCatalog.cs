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
            AbilityDelivery Magic() => new ProjectileDelivery { speed = 10f, arc = 0.05f };
            AbilityDelivery Instant() => new InstantDelivery();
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
                int hits = 1, bool heavy = false, ImpactEffect impactEffect = null, TimingGesture gesture = null, bool alwaysTimed = false, int charge = 0, params AbilityEffect[] effects)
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
                    v.fxColor = color;
                    v.castSound = cast;
                    v.impactSound = impact;
                    v.impactEffect = impactEffect;
                    v.gesture = gesture;
                }, v => v.ability = ability));
            }

            void AddHeroes()
            {
                var amber = new Color(1f, 0.72f, 0.25f);
                var leaf = new Color(0.45f, 0.95f, 0.45f);
                var thorn = new Color(0.5f, 0.78f, 0.3f);
                var storm = new Color(0.55f, 0.78f, 1f);

                Add("WarriorAttack", "Sword Cut", AbilityTarget.Enemy, Melee, "Attack", Spark, SfxId.Slash, SfxId.Hit,
                    gesture: new SlashGesture { angle = 0f, closeTime = 0.9f, tolerance = 40f },
                    effects: new[] { Damage(30), Status("Bleed", 3, 5, perfect: true) });
                Add("WarriorSupport", "War Shout", AbilityTarget.AllAllies, Instant, "Cast", new Color(1f, 0.6f, 0.2f), SfxId.Rage, SfxId.Buff,
                    gesture: new SeriesGesture { count = 2, interval = 0.5f, approach = 0.9f }, alwaysTimed: true,
                    effects: new[] { Status("Empower", 2), Status("Empower", 3, perfect: true) });
                Add("WarriorSpecial", "Hero's Blow", AbilityTarget.Enemy, Melee, "Attack", new Color(1f, 0.7f, 0.25f), SfxId.Slash, SfxId.Smash, heavy: true,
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

                Add("ThornWardenAttack", "Thorn Lash", AbilityTarget.Enemy, Melee, "Attack", thorn, SfxId.Slash, SfxId.Hit,
                    gesture: new RingGesture { closeTime = 0.8f },
                    effects: new[] { Damage(16), Status("Taunted"), Status("Weaken", perfect: true) });
                Add("ThornWardenSupport", "Thorn Guard", AbilityTarget.Ally, Instant, "Cast", thorn, SfxId.None, SfxId.Shield,
                    gesture: new TraceGesture { shape = GestureShape.Thorns, size = 300f, timeLimit = 2.2f, tolerance = 55f }, alwaysTimed: true,
                    effects: new[] { Status("Thorns", 2, 8), Status("Shield", potency: 20, perfect: true) });
                Add("ThornWardenSpecial", "Bramble Wall", AbilityTarget.AllAllies, Instant, "Cast", thorn, SfxId.None, SfxId.Shield, heavy: true,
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

                Add("ThundercallerAttack", "Chain Lightning", AbilityTarget.Enemy, Magic, "Attack", storm, SfxId.Magic, SfxId.Hit,
                    gesture: new SeriesGesture { count = 3, interval = 0.32f, approach = 0.75f },
                    effects: new[] { new ChainDamageEffect { power = 22, falloff = 0.6f }, Status("Stun", chance: 0.5f, perfect: true) });
                Add("ThundercallerSupport", "Call of Thunder", AbilityTarget.Ally, Instant, "Cast", storm, SfxId.Magic, SfxId.Buff,
                    gesture: new SpinGesture { turns = 2, timeLimit = 2f }, alwaysTimed: true,
                    effects: new OrderAttackEffect());
                Add("ThundercallerSpecial", "Perun's Storm", AbilityTarget.AllEnemies, Magic, "Attack", storm, SfxId.Magic, SfxId.Smash, heavy: true,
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

            void AddRyeFields()
            {
                var grain = new Color(0.95f, 0.8f, 0.35f);
                var heat = new Color(1f, 0.82f, 0.35f);
                var blood = new Color(0.75f, 0.1f, 0.12f);
                var poppy = new Color(0.8f, 0.2f, 0.22f);

                Add("PolevikAttack", "Boundary Stone", AbilityTarget.Enemy, Magic, "Attack", new Color(0.7f, 0.66f, 0.55f), SfxId.Whoosh, SfxId.Hit, effects: Damage(14));
                Add("PolevikSupport", "Ripe Ears", AbilityTarget.Ally, Instant, "Cast", grain, SfxId.None, SfxId.Heal, effects: Heal(40));
                Add("WerewolfAttack", "Rend", AbilityTarget.Enemy, Melee, "Attack", Ember, SfxId.Slash, SfxId.Smash, heavy: true, effects: Damage(32));
                Add("RyeCroneAttack", "Iron Hand", AbilityTarget.Enemy, Melee, "Attack", Spark, SfxId.Slash, SfxId.Hit, effects: Damage(20));
                Add("RyeCroneSpecial", "Noon Heat", AbilityTarget.AllEnemies, Instant, "Cast", heat, SfxId.Magic, SfxId.Smash, heavy: true, charge: 1, effects: new UnshieldedDamageEffect { power = 26 });
                Add("DusiolekAttack", "Crushing Weight", AbilityTarget.Enemy, Melee, "Attack", poppy, SfxId.Whoosh, SfxId.Smash, effects: new[] { Damage(16), Status("Breathless", 2) });
                Add("WapierzAttack", "Blood Drain", AbilityTarget.Enemy, Melee, "Attack", blood, SfxId.Slash, SfxId.Hit, effects: new DrainEffect { power = 26, heal = 1f });
                Add("BebokAttack", "Sack Swing", AbilityTarget.Enemy, Melee, "Attack", Spark, SfxId.Slash, SfxId.Smash, heavy: true, effects: Damage(24));
                Add("BebokSpecial", "Into the Sack", AbilityTarget.Enemy, Melee, "Attack", new Color(0.55f, 0.42f, 0.25f), SfxId.Whoosh, SfxId.Smash, effects: new CaptureEffect { status = statuses["Sacked"], turns = 2 });
                Add("BanditAttack", "Cudgel", AbilityTarget.Enemy, Melee, "Attack", Spark, SfxId.Slash, SfxId.Hit, effects: Damage(18));
                Add("BanditSpecial", "Whistle", AbilityTarget.Self, Instant, "Cast", grain, SfxId.Whoosh, SfxId.Buff, effects: new SummonEffect());
            }

            void AddMarshes()
            {
                var water = new Color(0.35f, 0.6f, 0.65f);
                var wisp = new Color(0.56f, 0.88f, 0.78f);
                var venom = new Color(0.5f, 0.75f, 0.2f);
                var song = new Color(0.7f, 0.7f, 1f);

                Add("DrownedManAttack", "Cold Grip", AbilityTarget.Enemy, Melee, "Attack", water, SfxId.Whoosh, SfxId.Smash, effects: Damage(26));
                Add("DrownedManSpecial", "Under the Water", AbilityTarget.Self, Instant, "Cast", water, SfxId.Whoosh, SfxId.Magic, effects: new DiveEffect { status = statuses["Submerged"] });
                Add("WispAttack", "Cold Flame", AbilityTarget.Enemy, Magic, "Attack", wisp, SfxId.Magic, SfxId.Hit, effects: new[] { Damage(16), Status("Astray") });
                Add("BogHagAttack", "Poison Brew", AbilityTarget.Enemy, Magic, "Attack", venom, SfxId.Magic, SfxId.Hit, effects: new[] { Damage(14), Status("Poison", 3, 8) });
                Add("BogHagSpecial", "Bog Miasma", AbilityTarget.AllEnemies, Instant, "Cast", venom, SfxId.Magic, SfxId.Magic, effects: Status("Weaken", 2));
                Add("RusalkaAttack", "Drowning Touch", AbilityTarget.Enemy, Melee, "Attack", water, SfxId.Slash, SfxId.Hit, effects: Damage(22));
                Add("RusalkaSpecial", "Song from the Deep", AbilityTarget.Enemy, Instant, "Cast", song, SfxId.Magic, SfxId.Buff, charge: 1, effects: Status("Asleep", 2));
                Add("KikimoraAttack", "Unravel", AbilityTarget.Enemy, Melee, "Attack", new Color(0.8f, 0.75f, 0.65f), SfxId.Slash, SfxId.Hit, effects: new[] { new UnravelEffect(), Damage(26) });
                Add("RokitaAttack", "Lantern Staff", AbilityTarget.Enemy, Melee, "Attack", Ember, SfxId.Slash, SfxId.Smash, heavy: true, effects: Damage(26));
                Add("RokitaSpecial", "Devil's Bargain", AbilityTarget.Enemy, Instant, "Cast", Ember, SfxId.Rage, SfxId.Buff, effects: Status("Bargain", 2));
                Add("WodnikAttack", "Undertow", AbilityTarget.Enemy, Melee, "Attack", water, SfxId.Whoosh, SfxId.Smash, heavy: true, effects: Damage(38));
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
            AddRyeFields();
            AddMarshes();
            AddHeroes();
            return (abilities, visuals.ToArray());
        }
    }
}
