using System.Linq;
using Featherguard.Battle;
using NUnit.Framework;
using UnityEngine;

namespace Featherguard.Tests
{
    public class TauntTests
    {
        static BattleState State() => new(ScriptableObject.CreateInstance<BattleRules>(), new FakeRandom(0.99f), new BattleLog(), 0f);

        static AbilityDefinition Ability(AbilityTarget target, AbilityEffect effect)
        {
            var ability = ScriptableObject.CreateInstance<AbilityDefinition>();
            ability.target = target;
            ability.effects = new[] { effect };
            return ability;
        }

        static BattleUnit Spawn(BattleState state, Team team, AbilityDefinition support = null)
        {
            var unit = ScriptableObject.CreateInstance<UnitDefinition>();
            unit.team = team;
            unit.maxHealth = 100;
            unit.attack = Ability(AbilityTarget.Enemy, new DamageEffect { power = 10 });
            unit.support = support;
            return state.Spawn(unit, team == Team.Heroes ? state.Heroes.Count : state.Enemies.Count, Enumerable.Empty<StatModifier>(), null);
        }

        static StatusDefinition Taunted()
        {
            var status = ScriptableObject.CreateInstance<StatusDefinition>();
            status.harmful = true;
            status.behaviours = new StatusBehaviour[] { new AimAtSource() };
            return status;
        }

        static void Taunt(BattleState state, BattleUnit hero, BattleUnit enemy, StatusDefinition status) =>
            state.TryApplyStatus(hero, enemy, new StatusApplication { status = status, turns = 1 });

        static BattleUnit VictimOf(BattleState state, BattleUnit enemy) => new DefaultEnemyBrain(new FakeRandom(0.99f)).Decide(enemy, state).Target;

        [Test]
        public void ATauntedEnemy_AttacksTheTaunterAndTheOthersChooseFreely()
        {
            var state = State();
            var taunter = Spawn(state, Team.Heroes);
            var ally = Spawn(state, Team.Heroes);
            var taunted = Spawn(state, Team.Enemies);
            var other = Spawn(state, Team.Enemies);

            Taunt(state, taunter, taunted, Taunted());

            Assert.AreEqual(taunter, VictimOf(state, taunted));
            Assert.AreEqual(ally, VictimOf(state, other));
        }

        [Test]
        public void ATauntedEnemy_AttacksInsteadOfHelpingItsAllies()
        {
            var state = State();
            var taunter = Spawn(state, Team.Heroes);
            var mend = Ability(AbilityTarget.Ally, new HealEffect { power = 10 });
            var shaman = Spawn(state, Team.Enemies, mend);
            shaman.Definition.ai.healChance = 1f;
            shaman.SetHealth(20);
            Assert.AreEqual(mend, new DefaultEnemyBrain(new FakeRandom(0f)).Decide(shaman, state).Ability);

            Taunt(state, taunter, shaman, Taunted());

            var decision = new DefaultEnemyBrain(new FakeRandom(0f)).Decide(shaman, state);
            Assert.AreEqual(shaman.Definition.attack, decision.Ability);
            Assert.AreEqual(taunter, decision.Target);
        }

        [Test]
        public void AFallenTaunter_FreesTheEnemy()
        {
            var state = State();
            var taunter = Spawn(state, Team.Heroes);
            var ally = Spawn(state, Team.Heroes);
            var enemy = Spawn(state, Team.Enemies);
            Taunt(state, taunter, enemy, Taunted());

            taunter.SetHealth(0);

            Assert.AreEqual(ally, VictimOf(state, enemy));
        }

        [Test]
        public void ATaunt_LastsThroughTheEnemysNextTurn()
        {
            var state = State();
            var taunter = Spawn(state, Team.Heroes);
            var enemy = Spawn(state, Team.Enemies);
            Taunt(state, taunter, enemy, Taunted());

            Assert.AreEqual(taunter, enemy.TauntedBy);
            enemy.Statuses.EndTurn();

            Assert.IsNull(enemy.TauntedBy);
        }

        [Test]
        public void TheLastTaunter_Wins()
        {
            var state = State();
            var first = Spawn(state, Team.Heroes);
            var second = Spawn(state, Team.Heroes);
            var enemy = Spawn(state, Team.Enemies);
            var taunted = Taunted();

            Taunt(state, second, enemy, taunted);
            Taunt(state, first, enemy, taunted);

            Assert.AreEqual(first, VictimOf(state, enemy));
        }
    }
}
