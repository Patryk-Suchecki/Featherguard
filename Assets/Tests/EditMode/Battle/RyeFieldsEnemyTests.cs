using System.Collections.Generic;
using System.Linq;
using Featherguard.Battle;
using NUnit.Framework;
using UnityEngine;

namespace Featherguard.Tests
{
    public class RyeFieldsEnemyTests
    {
        static AbilityDefinition Ability(AbilityTarget target, params AbilityEffect[] effects)
        {
            var ability = ScriptableObject.CreateInstance<AbilityDefinition>();
            ability.target = target;
            ability.effects = effects;
            return ability;
        }

        static AbilityDefinition Hit(int power) => Ability(AbilityTarget.Enemy, new DamageEffect { power = power });

        static StatusDefinition Status(params StatusBehaviour[] behaviours)
        {
            var status = ScriptableObject.CreateInstance<StatusDefinition>();
            status.harmful = true;
            status.behaviours = behaviours;
            return status;
        }

        static StatusDefinition Sack() => Status(new SkipTurn(), new Hide(), new LeaveField(), new EndWithSource());

        static UnitDefinition Unit(Team team, int health, AbilityDefinition attack)
        {
            var unit = ScriptableObject.CreateInstance<UnitDefinition>();
            unit.team = team;
            unit.maxHealth = health;
            unit.attack = attack;
            return unit;
        }

        static UnitDefinition Enemy(AbilityDefinition special, int every, int firstAfter = 0, int health = 1000)
        {
            var enemy = Unit(Team.Enemies, health, Hit(1));
            enemy.special = special;
            enemy.ai.specialEvery = every;
            enemy.ai.firstSpecialAfter = firstAfter;
            return enemy;
        }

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
                events.AddRange(model.Act(hero, hero.Attack, model.Enemies.Living.First()));
            return events;
        }

        static int Uses(IEnumerable<BattleEvent> events, AbilityDefinition ability) => events.OfType<ActionPerformed>().Count(a => a.Ability == ability);

        [Test]
        public void Heat_HurtsOnlyHeroesWithoutAShield()
        {
            var heat = Ability(AbilityTarget.AllEnemies, new UnshieldedDamageEffect { power = 26 });
            var model = Battle(2, Enemy(heat, 3));
            model.State.GrantShield(Team.Heroes, model.Heroes[0], Status(new AbsorbDamage()), 2, 1);

            PlayTurn(model);

            Assert.AreEqual(1000, model.Heroes[0].Health);
            Assert.AreEqual(1, model.Heroes[0].Statuses.ShieldPoints);
            Assert.AreEqual(974, model.Heroes[1].Health);
        }

        [Test]
        public void AChargedSpecial_IsAnnouncedATurnAheadAndComesBackEveryThirdTurn()
        {
            var heat = Ability(AbilityTarget.AllEnemies, new UnshieldedDamageEffect { power = 26 });
            heat.chargeTurns = 1;
            var model = Battle(1, Enemy(heat, 2, 1));

            var turns = Enumerable.Range(0, 6).Select(_ => PlayTurn(model)).ToList();

            Assert.AreEqual(new[] { 0, 1, 0, 0, 1, 0 }, turns.Select(t => t.OfType<Charging>().Count()).ToArray());
            Assert.AreEqual(new[] { 0, 0, 1, 0, 0, 1 }, turns.Select(t => Uses(t, heat)).ToArray());
        }

        [Test]
        public void FirstSpecialAfter_DelaysTheFirstSpecial()
        {
            var special = Ability(AbilityTarget.AllAllies);
            var model = Battle(1, Enemy(special, 3, 2));

            Assert.AreEqual(new[] { 0, 0, 1, 0, 0, 1 }, Enumerable.Range(0, 6).Select(_ => Uses(PlayTurn(model), special)).ToArray());
        }

        [Test]
        public void ACall_BringsOneAllyWhoActsFromTheNextTurn()
        {
            var ally = Unit(Team.Enemies, 50, Hit(5));
            var call = Ability(AbilityTarget.Self, new SummonEffect { unit = ally });
            var model = Battle(1, Enemy(call, 3));

            var events = PlayTurn(model);

            Assert.AreEqual(2, model.Enemies.Living.Count());
            Assert.AreEqual(1, events.OfType<ActionPerformed>().Single(a => a.Ability == call).Aftermath.OfType<UnitSpawned>().Count(s => s.Summoned));
            Assert.AreEqual(0, Uses(events, ally.attack));
            Assert.AreEqual(1, Uses(PlayTurn(model), ally.attack));
        }

        [Test]
        public void ACallWithNoRoom_BecomesAnAttack()
        {
            var ally = Unit(Team.Enemies, 50, Hit(5));
            var call = Ability(AbilityTarget.Self, new SummonEffect { unit = ally });
            var caller = Enemy(call, 1);
            var model = Battle(1, caller, ally, ally, ally, ally);

            var events = PlayTurn(model);

            Assert.AreEqual(0, Uses(events, call));
            Assert.AreEqual(1, Uses(events, caller.attack));
            Assert.AreEqual(5, model.Enemies.Count);
        }

        [Test]
        public void ACapturedHero_LosesTwoTurnsAndNoEnemyAttackReachesHim()
        {
            var sack = Sack();
            var capture = Ability(AbilityTarget.Enemy, new CaptureEffect { status = sack, turns = 2 });
            var sweep = Unit(Team.Enemies, 1000, Ability(AbilityTarget.AllEnemies, new DamageEffect { power = 20 }));
            var model = Battle(2, Enemy(capture, 9), sweep);

            PlayTurn(model);
            var captive = model.Heroes.Single(h => h.OffField);
            var other = model.Heroes.Single(h => !h.OffField);
            Assert.IsFalse(captive.CanAct);

            PlayTurn(model);
            Assert.IsFalse(captive.CanAct);
            Assert.AreEqual(1000, captive.Health);

            PlayTurn(model);
            Assert.IsTrue(captive.CanAct);
            Assert.IsFalse(captive.OffField);
            Assert.Less(other.Health, 1000);
        }

        [Test]
        public void KillingTheCaptor_FreesTheHeroWhoActsAtOnce()
        {
            var capture = Ability(AbilityTarget.Enemy, new CaptureEffect { status = Sack(), turns = 2 });
            var model = Battle(2, Enemy(capture, 9), Unit(Team.Enemies, 1000, Hit(1)));
            PlayTurn(model);
            var captive = model.Heroes.Single(h => h.OffField);
            model.Enemies[0].SetHealth(1);

            var events = model.Act(model.Heroes.Single(h => h != captive), model.Heroes[0].Attack, model.Enemies[0]);

            Assert.IsFalse(captive.OffField);
            Assert.IsTrue(model.CanCommand(captive));
            Assert.IsTrue(events.OfType<ActionPerformed>().First().Impacts[0].Outcomes.OfType<Freed>().Any(f => f.Unit == captive));
        }

        [Test]
        public void KillingAnotherEnemy_DoesNotFreeTheHero()
        {
            var capture = Ability(AbilityTarget.Enemy, new CaptureEffect { status = Sack(), turns = 2 });
            var model = Battle(3, Enemy(capture, 9), Unit(Team.Enemies, 1000, Hit(1)));
            PlayTurn(model);
            model.Enemies[1].SetHealth(1);

            model.Act(model.Heroes.First(model.CanCommand), model.Heroes[0].Attack, model.Enemies[1]);

            Assert.AreEqual(1, model.Heroes.Count(h => h.OffField));
        }

        [Test]
        public void TheLastHeroOnTheField_IsNeverCaptured()
        {
            var capture = Ability(AbilityTarget.Enemy, new CaptureEffect { status = Sack(), turns = 2 });
            var model = Battle(2, Enemy(capture, 9), Enemy(capture, 9));

            var events = PlayTurn(model);

            Assert.AreEqual(1, Uses(events, capture));
            Assert.AreEqual(1, model.Heroes.Count(h => h.OffField));
        }

        [Test]
        public void ABreathlessHero_GivesNoRageForHisHits()
        {
            var breathless = Status(new ModifyStats { modifiers = new[] { new StatModifier(StatType.RageGain, multiply: -1f) } });
            var model = Battle(2, Unit(Team.Enemies, 1000, Hit(0)));
            model.State.ApplyStatus(Team.Enemies, model.Heroes[0], new StatusApplication { status = breathless, turns = 2 });

            model.Act(model.Heroes[0], model.Heroes[0].Attack, model.Enemies[0]);
            Assert.AreEqual(0f, model.Rage.Value, 0.001f);

            model.Act(model.Heroes[1], model.Heroes[1].Attack, model.Enemies[0]);
            Assert.AreEqual(10 * model.State.Rules.heroRagePerDamage, model.Rage.Value, 0.001f);
        }

        [Test]
        public void ADrain_HealsOnlyForTheDamageThatReachesHealth()
        {
            var drainer = Unit(Team.Enemies, 200, Ability(AbilityTarget.Enemy, new DrainEffect { power = 26, heal = 1f }));
            var model = Battle(1, drainer);
            model.State.GrantShield(Team.Heroes, model.Heroes[0], Status(new AbsorbDamage()), 1, 20);

            PlayTurn(model);
            Assert.AreEqual(196, model.Enemies[0].Health);

            PlayTurn(model);
            Assert.AreEqual(200, model.Enemies[0].Health);
        }
    }
}
