using System.Collections.Generic;
using System.Linq;
using Featherguard.Battle;
using NUnit.Framework;
using UnityEngine;

namespace Featherguard.Tests
{
    public class OrderedAttackTests
    {
        static BattleState State(float random = 0.5f)
        {
            var rules = ScriptableObject.CreateInstance<BattleRules>();
            rules.baseCritChance = 0f;
            rules.damageVariance = 0f;
            return new BattleState(rules, new FakeRandom(random), new BattleLog(), 0f);
        }

        static BattleUnit Spawn(BattleState state, Team team, AbilityDefinition attack = null)
        {
            var unit = ScriptableObject.CreateInstance<UnitDefinition>();
            unit.team = team;
            unit.maxHealth = 100;
            unit.attack = attack;
            return state.Spawn(unit, team == Team.Heroes ? state.Heroes.Count : state.Enemies.Count, Enumerable.Empty<StatModifier>(), null);
        }

        static AbilityDefinition Ability(AbilityTarget target, params AbilityEffect[] effects)
        {
            var ability = ScriptableObject.CreateInstance<AbilityDefinition>();
            ability.target = target;
            ability.effects = effects;
            return ability;
        }

        static AbilityDefinition Strike() => Ability(AbilityTarget.Enemy, new DamageEffect { power = 20 });

        static void Order(BattleState state, BattleUnit actor, BattleUnit ally, TimingResult timing = TimingResult.Miss)
        {
            var call = Ability(AbilityTarget.Ally, new OrderAttackEffect());
            call.alwaysTimed = true;
            new ActionResolver(state).Execute(actor, call, ally, ActionTiming.ForAttack(timing));
        }

        static List<ActionPerformed> Actions(BattleState state) => state.Log.Flush().OfType<ActionPerformed>().ToList();

        [TestCase(0f, 0)]
        [TestCase(0.5f, 1)]
        [TestCase(0.99f, 2)]
        public void AnOrderedAttack_HitsOneRandomEnemy(float random, int expected)
        {
            var state = State(random);
            var mage = Spawn(state, Team.Heroes);
            var ally = Spawn(state, Team.Heroes, Strike());
            var enemies = new[] { Spawn(state, Team.Enemies), Spawn(state, Team.Enemies), Spawn(state, Team.Enemies) };

            Order(state, mage, ally);

            for (int i = 0; i < enemies.Length; i++)
                Assert.AreEqual(i == expected ? 80 : 100, enemies[i].Health);
        }

        [Test]
        public void AnOrderedAttack_IsTheAlliesOwnActionAndLeavesItsTurn()
        {
            var state = State();
            var mage = Spawn(state, Team.Heroes);
            var strike = Strike();
            var ally = Spawn(state, Team.Heroes, strike);
            Spawn(state, Team.Enemies);

            Order(state, mage, ally);

            var actions = Actions(state);
            Assert.AreEqual(2, actions.Count);
            Assert.AreEqual(mage, actions[0].Actor);
            Assert.AreEqual(ally, actions[1].Actor);
            Assert.AreEqual(strike, actions[1].Ability);
            Assert.IsTrue(ally.CanAct);
        }

        [Test]
        public void AHero_CanOrderItself()
        {
            var state = State();
            var mage = Spawn(state, Team.Heroes, Strike());
            var enemy = Spawn(state, Team.Enemies);

            Order(state, mage, mage);

            Assert.AreEqual(80, enemy.Health);
        }

        [Test]
        public void AnOrderedAttack_MustHitATauntingEnemy()
        {
            var state = State(0f);
            var mage = Spawn(state, Team.Heroes);
            var ally = Spawn(state, Team.Heroes, Strike());
            var first = Spawn(state, Team.Enemies);
            var taunting = Spawn(state, Team.Enemies);
            var taunt = ScriptableObject.CreateInstance<StatusDefinition>();
            taunt.behaviours = new StatusBehaviour[] { new ForceTargeting() };
            state.ApplyStatus(Team.Enemies, taunting, new StatusApplication { status = taunt, turns = 1 });

            Order(state, mage, ally);

            Assert.AreEqual(100, first.Health);
            Assert.AreEqual(80, taunting.Health);
        }

        [Test]
        public void APerfectOrder_StrengthensTheAttackAndGivesRageOnce()
        {
            var state = State();
            var mage = Spawn(state, Team.Heroes);
            var ally = Spawn(state, Team.Heroes, Strike());
            var enemy = Spawn(state, Team.Enemies);

            Order(state, mage, ally, TimingResult.Perfect);

            int dealt = Mathf.RoundToInt(20 * (1f + state.Rules.perfectAttackBonus));
            Assert.AreEqual(100 - dealt, enemy.Health);
            Assert.AreEqual(state.Rules.perfectTimingRage + dealt * state.Rules.heroRagePerDamage, state.Rage.Value, 0.01f);
        }

        [Test]
        public void AnOrder_WithoutAnAttackOrAnEnemy_DoesNothing()
        {
            var state = State();
            var mage = Spawn(state, Team.Heroes);
            var ally = Spawn(state, Team.Heroes, Strike());

            Order(state, mage, ally);
            Order(state, mage, mage);

            Assert.AreEqual(2, Actions(state).Count);
        }
    }
}
