using System.Collections.Generic;
using System.Linq;
using Featherguard.Battle;
using NUnit.Framework;
using UnityEngine;

namespace Featherguard.Tests
{
    public class MarshesEnemyTests
    {
        static AbilityDefinition Ability(AbilityTarget target, params AbilityEffect[] effects)
        {
            var ability = ScriptableObject.CreateInstance<AbilityDefinition>();
            ability.target = target;
            ability.effects = effects;
            return ability;
        }

        static AbilityDefinition Hit(int power) => Ability(AbilityTarget.Enemy, new DamageEffect { power = power });

        static StatusDefinition Status(bool harmful, params StatusBehaviour[] behaviours)
        {
            var status = ScriptableObject.CreateInstance<StatusDefinition>();
            status.harmful = harmful;
            status.behaviours = behaviours;
            return status;
        }

        static StatusBehaviour Modify(StatType stat, float multiply) => new ModifyStats { modifiers = new[] { new StatModifier(stat, multiply: multiply) } };
        static StatusDefinition Submerged() => Status(false, new Hide(), Modify(StatType.Damage, 0.8f), new ConsumeOnAttack());
        static StatusDefinition Astray() => Status(true, new Misdirect(), new ConsumeOnAttack());
        static StatusDefinition Asleep() => Status(true, new SkipTurn(), new ConsumeOnDamage());

        static UnitDefinition Unit(Team team, int health, AbilityDefinition attack, AbilityDefinition special = null, int every = 0)
        {
            var unit = ScriptableObject.CreateInstance<UnitDefinition>();
            unit.team = team;
            unit.maxHealth = health;
            unit.attack = attack;
            unit.special = special;
            unit.ai.specialEvery = every;
            return unit;
        }

        static UnitDefinition Enemy(int power = 0) => Unit(Team.Enemies, 1000, Hit(power));

        static UnitDefinition Diver() => Unit(Team.Enemies, 1000, Hit(20), Ability(AbilityTarget.Self, new DiveEffect { status = Submerged() }), 9);

        static BattleModel Battle(int heroes, params UnitDefinition[] enemies)
        {
            var rules = ScriptableObject.CreateInstance<BattleRules>();
            rules.baseCritChance = 0f;
            rules.damageVariance = 0f;
            var encounter = ScriptableObject.CreateInstance<EncounterDefinition>();
            encounter.waves = new[] { new EncounterDefinition.Wave { enemies = enemies } };
            var hero = Unit(Team.Heroes, 1000, Hit(10));
            var setup = new BattleSetup { Encounter = encounter, Heroes = Enumerable.Range(0, heroes).Select(_ => new HeroLoadout { Definition = hero }).ToList() };
            var model = new BattleModel(setup, rules, new FakeRandom(0f));
            model.Start();
            return model;
        }

        static List<BattleEvent> PlayTurn(BattleModel model)
        {
            var events = new List<BattleEvent>();
            foreach (var hero in model.Heroes.Where(model.CanCommand).ToList())
                events.AddRange(model.Act(hero, hero.Attack, model.Candidates(hero, hero.Attack).First()));
            return events;
        }

        static void Give(BattleModel model, BattleUnit unit, StatusDefinition status, int turns = 2, int potency = 0) =>
            model.State.ApplyStatus(Team.Enemies, unit, new StatusApplication { status = status, turns = turns, potency = potency });

        [Test]
        public void ADiver_CannotBeAimedAtButAnAttackOnEveryoneReachesHim()
        {
            var model = Battle(1, Diver(), Enemy());
            PlayTurn(model);
            var hero = model.Heroes[0];
            var sweep = Ability(AbilityTarget.AllEnemies, new DamageEffect { power = 5 });

            Assert.IsTrue(model.Enemies[0].Hidden);
            Assert.IsFalse(model.CanUse(hero, hero.Attack, model.Enemies[0]));
            Assert.IsTrue(model.CanUse(hero, hero.Attack, model.Enemies[1]));
            CollectionAssert.Contains(Targeting.Resolve(sweep, null, model.Heroes, model.Enemies, new FakeRandom(0f)), model.Enemies[0]);
        }

        [Test]
        public void ADiver_ComesUpWithAStrongerHitAndCanBeAimedAtAgain()
        {
            var model = Battle(1, Diver(), Enemy());
            PlayTurn(model);

            PlayTurn(model);

            Assert.AreEqual(1000 - 36, model.Heroes[0].Health);
            Assert.IsFalse(model.Enemies[0].Hidden);
            PlayTurn(model);
            Assert.AreEqual(1000 - 36 - 20, model.Heroes[0].Health);
        }

        [Test]
        public void TheLastEnemyAboveTheWater_NeverDives()
        {
            var model = Battle(1, Diver(), Diver());

            PlayTurn(model);

            Assert.AreEqual(1, model.Enemies.Count(e => e.Hidden));
        }

        [Test]
        public void APotionForOneEnemy_CannotReachADiver()
        {
            var potion = ScriptableObject.CreateInstance<PotionDefinition>();
            potion.target = PotionTarget.Enemy;
            var model = Battle(1, Diver(), Enemy());
            PlayTurn(model);

            Assert.AreEqual(new[] { model.Enemies[1] }, PotionTargeting.Candidates(potion, model.Heroes, model.Enemies).ToArray());
        }

        [Test]
        public void AHeroLedAstray_HitsAnotherEnemyOnce()
        {
            var model = Battle(2, Enemy(), Enemy());
            var hero = model.Heroes[0];
            Give(model, hero, Astray());

            var events = model.Act(hero, hero.Attack, model.Enemies[0]);

            Assert.AreEqual(1000, model.Enemies[0].Health);
            Assert.AreEqual(990, model.Enemies[1].Health);
            Assert.AreEqual(1, events.OfType<Misled>().Count());
            Assert.AreEqual(0, hero.ActiveStatuses.Count);
        }

        [Test]
        public void AHeroLedAstray_StillHitsTheOnlyEnemy()
        {
            var model = Battle(2, Enemy());
            var hero = model.Heroes[0];
            Give(model, hero, Astray());

            var events = model.Act(hero, hero.Attack, model.Enemies[0]);

            Assert.AreEqual(990, model.Enemies[0].Health);
            Assert.AreEqual(0, events.OfType<Misled>().Count());
        }

        [Test]
        public void ASleepingHero_LosesHisTurnUntilDamageWakesHim()
        {
            var model = Battle(2, Enemy());
            var hero = model.Heroes[0];
            Give(model, hero, Asleep(), 3);
            PlayTurn(model);
            Assert.IsFalse(model.CanCommand(hero));

            model.State.DealDamage(Team.Enemies, hero, 5);

            Assert.IsFalse(hero.SkipsTurn);
            PlayTurn(model);
            Assert.IsTrue(model.CanCommand(hero));
        }

        [Test]
        public void DamageSoakedByAShield_DoesNotWakeASleepingHero()
        {
            var model = Battle(2, Enemy());
            var hero = model.Heroes[0];
            Give(model, hero, Asleep(), 3);
            model.State.GrantShield(Team.Heroes, hero, Status(false, new AbsorbDamage()), 2, 20);

            model.State.DealDamage(Team.Enemies, hero, 5);

            Assert.IsTrue(hero.SkipsTurn);
        }

        [Test]
        public void DamageOverTime_WakesASleepingHeroInTimeToAct()
        {
            var model = Battle(2, Enemy());
            var hero = model.Heroes[0];
            Give(model, hero, Asleep(), 4);
            Give(model, hero, Status(true, new DamageOverTime()), 4, 5);

            PlayTurn(model);

            Assert.IsTrue(model.CanCommand(hero));
        }

        [Test]
        public void Enemies_MostlyLeaveASleepingHeroAlone()
        {
            var model = Battle(2, Enemy(1));
            Give(model, model.Heroes[0], Asleep());
            var brain = new DefaultEnemyBrain(new FakeRandom(0.3f));

            Assert.AreSame(model.Heroes[1], brain.Decide(model.Enemies[0], model.State).Target);
        }

        [Test]
        public void Unravelling_StripsHelpfulStatusesBeforeTheHit()
        {
            var bleed = Status(true, new DamageOverTime());
            var model = Battle(1, Unit(Team.Enemies, 1000, Ability(AbilityTarget.Enemy, new UnravelEffect(), new DamageEffect { power = 18 })));
            var hero = model.Heroes[0];
            model.State.GrantShield(Team.Heroes, hero, Status(false, new AbsorbDamage()), 3, 50);
            Give(model, hero, bleed, 3);

            PlayTurn(model);

            Assert.AreEqual(982, hero.Health);
            Assert.AreEqual(0, hero.Statuses.ShieldPoints);
            Assert.IsTrue(hero.Statuses.Has(bleed));
        }

        [Test]
        public void ASoulKeeper_HealsAndHitsHarderForEveryFallenAlly()
        {
            var keeper = Enemy(100);
            keeper.traits = new ItemTrait[] { new SoulKeeperTrait { heal = 60, damageBonus = 0.2f } };
            var model = Battle(1, keeper, Enemy(), Enemy());
            model.Enemies[0].SetHealth(500);

            model.State.Fell(model.Enemies[1]);
            model.State.Fell(model.Enemies[2]);

            Assert.AreEqual(620, model.Enemies[0].Health);
            Assert.AreEqual(1.4f, model.Enemies[0].Stat(StatType.Damage), 0.001f);
        }

        [Test]
        public void AFallingSoulKeeper_TakesNoSoul()
        {
            var keeper = Enemy();
            keeper.traits = new ItemTrait[] { new SoulKeeperTrait() };
            var model = Battle(1, keeper, Enemy());

            model.State.Fell(model.Enemies[0]);
            model.State.Fell(model.Enemies[1]);

            Assert.IsFalse(model.Enemies[0].IsAlive);
        }
    }
}
