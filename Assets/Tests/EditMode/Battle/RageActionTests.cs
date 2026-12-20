using System.Linq;
using Featherguard.Battle;
using NUnit.Framework;
using UnityEngine;

namespace Featherguard.Tests
{
    public class RageActionTests
    {
        static BattleState State()
        {
            var rules = ScriptableObject.CreateInstance<BattleRules>();
            rules.baseCritChance = 0f;
            rules.damageVariance = 0f;
            return new BattleState(rules, new FakeRandom(0.5f), new BattleLog(), 0f);
        }

        static AbilityDefinition Ability(params AbilityEffect[] effects)
        {
            var ability = ScriptableObject.CreateInstance<AbilityDefinition>();
            ability.target = AbilityTarget.Enemy;
            ability.effects = effects;
            return ability;
        }

        static AbilityDefinition Strike() => Ability(new DamageEffect { power = 20 });

        static BattleUnit Spawn(BattleState state, Team team, AbilityDefinition attack = null, AbilityDefinition special = null)
        {
            var unit = ScriptableObject.CreateInstance<UnitDefinition>();
            unit.team = team;
            unit.maxHealth = 100;
            unit.attack = attack;
            unit.special = special;
            return state.Spawn(unit, 0, Enumerable.Empty<StatModifier>(), null);
        }

        static void Use(BattleState state, BattleUnit actor, AbilityDefinition ability, BattleUnit target, TimingResult timing = TimingResult.Miss) =>
            new ActionResolver(state).Execute(actor, ability, target, ActionTiming.ForAttack(timing));

        [Test]
        public void DamageOfARageAction_GivesNoRageButLaterAttacksDo()
        {
            var state = State();
            var hero = Spawn(state, Team.Heroes, Strike(), Strike());
            var enemy = Spawn(state, Team.Enemies);

            Use(state, hero, hero.Definition.special, enemy);
            Assert.AreEqual(80, enemy.Health);
            Assert.AreEqual(0f, state.Rage.Value);

            Use(state, hero, hero.Definition.attack, enemy);
            Assert.AreEqual(20 * state.Rules.heroRagePerDamage, state.Rage.Value, 0.001f);
        }

        [Test]
        public void APerfectRageAction_StillGivesTheTimingRage()
        {
            var state = State();
            var hero = Spawn(state, Team.Heroes, Strike(), Strike());

            Use(state, hero, hero.Definition.special, Spawn(state, Team.Enemies), TimingResult.Perfect);

            Assert.AreEqual(state.Rules.perfectTimingRage, state.Rage.Value, 0.001f);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void DamageOverTime_GivesRageOnlyWhenNoRageActionAppliedIt(bool byRage)
        {
            var state = State();
            var bleed = ScriptableObject.CreateInstance<StatusDefinition>();
            bleed.behaviours = new StatusBehaviour[] { new DamageOverTime() };
            var cut = Ability(new ApplyStatusEffect { application = new StatusApplication { status = bleed, turns = 3, potency = 6 } });
            var hero = Spawn(state, Team.Heroes, cut, cut);
            if (!byRage) hero.Definition.special = null;
            var enemy = Spawn(state, Team.Enemies);

            Use(state, hero, cut, enemy);
            state.DamageOverTime(enemy, enemy.ActiveStatuses[0]);

            Assert.AreEqual(94, enemy.Health);
            Assert.AreEqual(byRage ? 0f : 6 * state.Rules.heroRagePerDamage, state.Rage.Value, 0.001f);
        }

        [Test]
        public void AnEnemySpecial_StillGivesThePartyRage()
        {
            var state = State();
            var enemy = Spawn(state, Team.Enemies, Strike(), Strike());

            Use(state, enemy, enemy.Definition.special, Spawn(state, Team.Heroes));

            Assert.AreEqual(20 * state.Rules.enemyRagePerDamage, state.Rage.Value, 0.001f);
        }
    }
}
