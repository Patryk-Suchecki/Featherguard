using System.Linq;
using Featherguard.Battle;
using NUnit.Framework;
using UnityEngine;

namespace Featherguard.Tests
{
    public class DefenderArchetypeTests
    {
        static BattleState State()
        {
            var rules = ScriptableObject.CreateInstance<BattleRules>();
            rules.baseCritChance = 0f;
            rules.damageVariance = 0f;
            return new BattleState(rules, new FakeRandom(0.5f), new BattleLog(), 0f);
        }

        static BattleUnit Spawn(BattleState state, Team team)
        {
            var unit = ScriptableObject.CreateInstance<UnitDefinition>();
            unit.team = team;
            unit.maxHealth = 100;
            return state.Spawn(unit, team == Team.Heroes ? state.Heroes.Count : state.Enemies.Count, Enumerable.Empty<StatModifier>(), null);
        }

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

        static void Act(BattleState state, BattleUnit actor, AbilityDefinition ability, BattleUnit target) =>
            new ActionResolver(state).Execute(actor, ability, target, ActionTiming.ForAttack(TimingResult.Miss));

        [Test]
        public void ShieldBash_AddsAShareOfTheAttackersShield()
        {
            var state = State();
            var shielder = Spawn(state, Team.Heroes);
            var enemy = Spawn(state, Team.Enemies);
            state.GrantShield(shielder, shielder, Status(new AbsorbDamage()), 1, 40);

            Act(state, shielder, Ability(AbilityTarget.Enemy, new ShieldBashEffect { power = 12, shieldShare = 0.5f }), enemy);

            Assert.AreEqual(100 - 32, enemy.Health);
        }

        [Test]
        public void ShieldBash_WithoutAShield_DealsItsPower()
        {
            var state = State();
            var shielder = Spawn(state, Team.Heroes);
            var enemy = Spawn(state, Team.Enemies);

            Act(state, shielder, Ability(AbilityTarget.Enemy, new ShieldBashEffect { power = 12, shieldShare = 0.5f }), enemy);

            Assert.AreEqual(100 - 12, enemy.Health);
        }

        [Test]
        public void IronWall_BrokenByAnEnemyHit_HurtsTheAttacker()
        {
            var state = State();
            var ironWall = Status(new AbsorbDamage(), new ShatterBack { damage = 20 });
            var hero = Spawn(state, Team.Heroes);
            var enemy = Spawn(state, Team.Enemies);
            state.GrantShield(hero, hero, ironWall, 1, 10);

            Act(state, enemy, Ability(AbilityTarget.Enemy, new DamageEffect { power = 30 }), hero);

            Assert.IsFalse(hero.Statuses.Has(ironWall));
            Assert.AreEqual(100 - 20, hero.Health);
            Assert.AreEqual(100 - 20, enemy.Health);
        }

        [Test]
        public void IronWall_ThatHolds_DoesNotHurtTheAttacker()
        {
            var state = State();
            var ironWall = Status(new AbsorbDamage(), new ShatterBack { damage = 20 });
            var hero = Spawn(state, Team.Heroes);
            var enemy = Spawn(state, Team.Enemies);
            state.GrantShield(hero, hero, ironWall, 1, 50);

            Act(state, enemy, Ability(AbilityTarget.Enemy, new DamageEffect { power = 30 }), hero);

            Assert.IsTrue(hero.Statuses.Has(ironWall));
            Assert.AreEqual(100, hero.Health);
            Assert.AreEqual(100, enemy.Health);
        }

        [Test]
        public void AShieldWithoutShatterBack_BreaksQuietly()
        {
            var state = State();
            var hero = Spawn(state, Team.Heroes);
            var enemy = Spawn(state, Team.Enemies);
            state.GrantShield(hero, hero, Status(new AbsorbDamage()), 1, 10);

            Act(state, enemy, Ability(AbilityTarget.Enemy, new DamageEffect { power = 30 }), hero);

            Assert.AreEqual(100, enemy.Health);
        }
    }
}
