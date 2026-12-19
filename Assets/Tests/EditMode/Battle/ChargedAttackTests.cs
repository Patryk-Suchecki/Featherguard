using System.Collections.Generic;
using System.Linq;
using Featherguard.Battle;
using NUnit.Framework;
using UnityEngine;

namespace Featherguard.Tests
{
    public class ChargedAttackTests
    {
        static AbilityDefinition Strike(int power, int chargeTurns = 0)
        {
            var ability = ScriptableObject.CreateInstance<AbilityDefinition>();
            ability.effects = new AbilityEffect[] { new DamageEffect { power = power } };
            ability.chargeTurns = chargeTurns;
            return ability;
        }

        static UnitDefinition Unit(Team team, AbilityDefinition attack)
        {
            var unit = ScriptableObject.CreateInstance<UnitDefinition>();
            unit.team = team;
            unit.maxHealth = 1000;
            unit.attack = attack;
            return unit;
        }

        static BattleModel Battle(UnitDefinition enemy, bool awaitBlocks = false)
        {
            var rules = ScriptableObject.CreateInstance<BattleRules>();
            rules.baseCritChance = 0f;
            rules.damageVariance = 0f;
            var encounter = ScriptableObject.CreateInstance<EncounterDefinition>();
            encounter.waves = new[] { new EncounterDefinition.Wave { enemies = new[] { enemy } } };
            var setup = new BattleSetup
            {
                Encounter = encounter,
                Heroes = new List<HeroLoadout> { new() { Definition = Unit(Team.Heroes, Strike(1)) } },
                AwaitBlocks = awaitBlocks,
            };
            var model = new BattleModel(setup, rules, new FakeRandom(0.5f));
            model.Start();
            return model;
        }

        static IReadOnlyList<BattleEvent> PlayTurn(BattleModel model)
        {
            var hero = model.Heroes[0];
            return model.Act(hero, hero.Definition.attack, model.Enemies[0]);
        }

        static void StunEnemy(BattleModel model)
        {
            var stun = ScriptableObject.CreateInstance<StatusDefinition>();
            stun.harmful = true;
            stun.behaviours = new StatusBehaviour[] { new SkipTurn() };
            model.State.ApplyStatus(Team.Heroes, model.Enemies[0], new StatusApplication { status = stun, turns = 1 });
        }

        [Test]
        public void AChargedAttack_LandsAfterItsChargingTurnsAndStartsOver()
        {
            var model = Battle(Unit(Team.Enemies, Strike(200, 3)));
            var health = new List<int>();

            for (int turn = 0; turn < 8; turn++)
            {
                PlayTurn(model);
                health.Add(model.Heroes[0].Health);
            }

            Assert.AreEqual(new[] { 1000, 1000, 1000, 800, 800, 800, 800, 600 }, health);
        }

        [Test]
        public void ACharge_CountsDownToTheStrike()
        {
            var model = Battle(Unit(Team.Enemies, Strike(200, 3)));
            var announced = new List<int>();
            var shown = new List<int>();

            for (int turn = 0; turn < 4; turn++)
            {
                announced.AddRange(PlayTurn(model).OfType<Charging>().Select(e => e.StrikesIn));
                shown.Add(model.Enemies[0].Snapshot().StrikesIn);
            }

            Assert.AreEqual(new[] { 3, 2, 1 }, announced);
            Assert.AreEqual(new[] { 3, 2, 1, 0 }, shown);
        }

        [Test]
        public void AStunnedEnemy_KeepsItsChargeButDoesNotBuildIt()
        {
            var model = Battle(Unit(Team.Enemies, Strike(200, 3)));
            PlayTurn(model);

            StunEnemy(model);
            PlayTurn(model);
            Assert.AreEqual(3, model.Enemies[0].StrikesIn);

            PlayTurn(model);
            Assert.AreEqual(2, model.Enemies[0].StrikesIn);
        }

        [Test]
        public void OnlyTheStrike_WaitsForABlock()
        {
            var model = Battle(Unit(Team.Enemies, Strike(200, 1)), awaitBlocks: true);

            PlayTurn(model);
            Assert.IsTrue(model.AwaitingInput);

            PlayTurn(model);
            Assert.IsTrue(model.AwaitingBlock);
        }

        [Test]
        public void Charging_TakesTheWholeTurnOfAnEnemyWithSeveralActions()
        {
            var enemy = Unit(Team.Enemies, Strike(200, 2));
            enemy.ai.actionsPerTurn = 2;
            var model = Battle(enemy);

            var events = PlayTurn(model);

            Assert.AreEqual(1, events.OfType<Charging>().Count());
            Assert.AreEqual(2, model.Enemies[0].StrikesIn);
        }

        [Test]
        public void TheSummary_TellsHowLongTheAttackCharges()
        {
            Assert.AreEqual("One enemy: 200 damage. Charges for 3 turns first.", Strike(200, 3).Summary);
        }
    }
}
