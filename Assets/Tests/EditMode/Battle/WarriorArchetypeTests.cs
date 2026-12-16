using System.Collections.Generic;
using System.Linq;
using Featherguard.Battle;
using Featherguard.Battle.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace Featherguard.Tests
{
    public class WarriorArchetypeTests
    {
        static BattleState State(float baseCrit = 0f)
        {
            var rules = ScriptableObject.CreateInstance<BattleRules>();
            rules.baseCritChance = baseCrit;
            rules.baseCritDamage = 1.5f;
            rules.damageVariance = 0f;
            return new BattleState(rules, new FakeRandom(0.5f), new BattleLog(), 0f);
        }

        static UnitDefinition Unit(Team team, int health = 100, float extraCrit = 0f)
        {
            var unit = ScriptableObject.CreateInstance<UnitDefinition>();
            unit.team = team;
            unit.maxHealth = health;
            unit.extraCritChance = extraCrit;
            return unit;
        }

        static BattleUnit Spawn(BattleState state, Team team, int health = 100, int? current = null) =>
            state.Spawn(Unit(team, health), team == Team.Heroes ? state.Heroes.Count : state.Enemies.Count, Enumerable.Empty<StatModifier>(), current);

        static AbilityDefinition Ability(AbilityTarget target, params AbilityEffect[] effects)
        {
            var ability = ScriptableObject.CreateInstance<AbilityDefinition>();
            ability.target = target;
            ability.effects = effects;
            return ability;
        }

        static StatusDefinition Status(params StatusBehaviour[] behaviours)
        {
            var status = ScriptableObject.CreateInstance<StatusDefinition>();
            status.behaviours = behaviours;
            return status;
        }

        static IEnumerable<BattleEvent> Outcomes(BattleState state) =>
            state.Log.Flush().OfType<ActionPerformed>().SelectMany(a => a.Impacts).SelectMany(i => i.Outcomes);

        static void Act(BattleState state, BattleUnit actor, AbilityDefinition ability, BattleUnit target) =>
            new ActionResolver(state).Execute(actor, ability, target, ActionTiming.ForAttack(TimingResult.Miss));

        [TestCase(100, 20)]
        [TestCase(50, 30)]
        [TestCase(10, 38)]
        public void RampingDamage_GrowsAsTheAttackerLosesHealth(int attackerHealth, int expected)
        {
            var state = State();
            var berserker = Spawn(state, Team.Heroes, 100, attackerHealth);
            var enemy = Spawn(state, Team.Enemies);

            Act(state, berserker, Ability(AbilityTarget.Enemy, new RampingDamageEffect { power = 20, maxBonus = 1f }), enemy);

            Assert.AreEqual(100 - expected, enemy.Health);
        }

        [TestCase(100, 85)]
        [TestCase(10, 1)]
        public void HealthCost_TakesAShareOfMaxHealthButNeverTheLastPoint(int health, int expected)
        {
            var state = State();
            var berserker = Spawn(state, Team.Heroes, 100, health);

            Act(state, berserker, Ability(AbilityTarget.Self, new HealthCostEffect { fraction = 0.15f }), berserker);

            Assert.AreEqual(expected, berserker.Health);
            Assert.IsTrue(berserker.IsAlive);
        }

        [Test]
        public void SelfAbility_AlwaysLandsOnTheActor()
        {
            var state = State();
            var oath = Status(new ModifyStats { modifiers = new[] { new StatModifier(StatType.Damage, multiply: 0.5f) } });
            var berserker = Spawn(state, Team.Heroes);
            var ally = Spawn(state, Team.Heroes);

            Act(state, berserker, Ability(AbilityTarget.Self, new ApplyStatusEffect { application = new StatusApplication { status = oath, turns = 2 } }), ally);

            Assert.IsTrue(berserker.Statuses.Has(oath));
            Assert.IsFalse(ally.Statuses.Has(oath));
            Assert.AreEqual(1.5f, berserker.Stat(StatType.Damage), 0.001f);
        }

        [Test]
        public void SelfAbility_IsUsedByTappingTheHero()
        {
            var state = State();
            var self = Ability(AbilityTarget.Self);
            var definition = Unit(Team.Heroes);
            definition.support = self;
            var hero = state.Spawn(definition, 0, Enumerable.Empty<StatModifier>(), null);
            var ally = Spawn(state, Team.Heroes);

            Assert.IsTrue(CommandIntent.TryResolve(hero, null, false, false, out var ability, out var target));
            Assert.AreEqual(self, ability);
            Assert.AreEqual(hero, target);
            Assert.IsFalse(CommandIntent.TryResolve(hero, ally, true, false, out _, out _));
        }

        [Test]
        public void Drain_HealsTheAttackerForPartOfTheDamage()
        {
            var state = State();
            var berserker = Spawn(state, Team.Heroes, 100, 50);
            var enemy = Spawn(state, Team.Enemies);

            Act(state, berserker, Ability(AbilityTarget.Enemy, new DrainEffect { power = 40, heal = 0.5f }), enemy);

            Assert.AreEqual(60, enemy.Health);
            Assert.AreEqual(70, berserker.Health);
        }

        [Test]
        public void CritOnStatus_CritsOnlyTheTargetsWithTheStatus()
        {
            var state = State();
            var bleed = Status(new DamageOverTime());
            var assassin = Spawn(state, Team.Heroes);
            var bleeding = Spawn(state, Team.Enemies);
            var clean = Spawn(state, Team.Enemies);
            state.TryApplyStatus(assassin, bleeding, new StatusApplication { status = bleed, turns = 3, potency = 5 });

            Act(state, assassin, Ability(AbilityTarget.AllEnemies, new CritOnStatusEffect { power = 20, status = bleed }), null);

            Assert.AreEqual(70, bleeding.Health);
            Assert.AreEqual(100, clean.Health);
            Assert.IsTrue(Outcomes(state).OfType<Damaged>().Single(d => d.Target == bleeding).Critical);
        }

        [Test]
        public void Shadow_DodgesTheNextAttackCountersAndIsSpent()
        {
            var state = State();
            var shadow = Status(new Evade(), new Retaliate());
            var assassin = Spawn(state, Team.Heroes);
            var ally = Spawn(state, Team.Heroes);
            var enemy = Spawn(state, Team.Enemies);
            state.TryApplyStatus(assassin, ally, new StatusApplication { status = shadow, turns = 1, potency = 15 });
            var claws = Ability(AbilityTarget.Enemy, new DamageEffect { power = 30 });

            Act(state, enemy, claws, ally);

            Assert.AreEqual(100, ally.Health);
            Assert.AreEqual(85, enemy.Health);
            Assert.IsFalse(ally.Statuses.Has(shadow));
            Assert.IsTrue(Outcomes(state).OfType<Evaded>().Any(e => e.Target == ally));

            Act(state, enemy, claws, ally);

            Assert.AreEqual(70, ally.Health);
        }

        [Test]
        public void ExtraCritChance_AddsToTheBaseCrit()
        {
            var state = State(0.05f);
            var assassin = state.Spawn(Unit(Team.Heroes, extraCrit: 0.05f), 0, Enumerable.Empty<StatModifier>(), null);
            var fighter = Spawn(state, Team.Heroes);

            Assert.AreEqual(0.1f, assassin.Stat(StatType.CritChance), 0.001f);
            Assert.AreEqual(0.05f, fighter.Stat(StatType.CritChance), 0.001f);
        }
    }
}
