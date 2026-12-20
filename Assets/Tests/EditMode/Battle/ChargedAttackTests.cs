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

        static UnitDefinition Unit(Team team, AbilityDefinition attack, int health = 1000)
        {
            var unit = ScriptableObject.CreateInstance<UnitDefinition>();
            unit.team = team;
            unit.maxHealth = health;
            unit.attack = attack;
            return unit;
        }

        static BattleModel Battle(UnitDefinition enemy, bool awaitBlocks = false, params UnitDefinition[] heroes)
        {
            if (heroes.Length == 0) heroes = new[] { Unit(Team.Heroes, Strike(1)) };
            var rules = ScriptableObject.CreateInstance<BattleRules>();
            rules.baseCritChance = 0f;
            rules.damageVariance = 0f;
            var encounter = ScriptableObject.CreateInstance<EncounterDefinition>();
            encounter.waves = new[] { new EncounterDefinition.Wave { enemies = new[] { enemy } } };
            var setup = new BattleSetup
            {
                Encounter = encounter,
                Heroes = heroes.Select(h => new HeroLoadout { Definition = h }).ToList(),
                AwaitBlocks = awaitBlocks,
            };
            var model = new BattleModel(setup, rules, new FakeRandom(0.5f));
            model.Start();
            return model;
        }

        static IReadOnlyList<BattleEvent> PlayTurn(BattleModel model)
        {
            var events = new List<BattleEvent>();
            foreach (var hero in model.Heroes.Where(model.CanCommand).ToList())
                events.AddRange(model.Act(hero, hero.Definition.attack, model.Enemies[0]));
            return events;
        }

        static void Taunt(BattleModel model, BattleUnit taunter)
        {
            var taunted = ScriptableObject.CreateInstance<StatusDefinition>();
            taunted.harmful = true;
            taunted.behaviours = new StatusBehaviour[] { new AimAtSource() };
            model.State.TryApplyStatus(taunter, model.Enemies[0], new StatusApplication { status = taunted, turns = 1 });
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

        [Test]
        public void TheTarget_IsChosenWhenTheChargeStartsAndTakesTheStrike()
        {
            var model = Battle(Unit(Team.Enemies, Strike(200, 2)), false, Unit(Team.Heroes, Strike(1)), Unit(Team.Heroes, Strike(1)));

            var announced = PlayTurn(model).OfType<Charging>().Single().Target;
            Assert.IsNotNull(announced);
            Assert.AreEqual(announced, model.Enemies[0].Snapshot().AimedAt);
            PlayTurn(model);
            Assert.AreEqual(announced, model.Enemies[0].AimedAt);
            PlayTurn(model);

            Assert.AreEqual(800, announced.Health);
            Assert.IsNull(model.Enemies[0].AimedAt);
        }

        [Test]
        public void ATaunt_MovesTheAimUntilItWearsOff()
        {
            var model = Battle(Unit(Team.Enemies, Strike(200, 3)), false, Unit(Team.Heroes, Strike(1)), Unit(Team.Heroes, Strike(1)));
            PlayTurn(model);
            var enemy = model.Enemies[0];
            var chosen = enemy.AimedAt;
            var taunter = model.Heroes.First(h => h != chosen);

            Taunt(model, taunter);
            Assert.AreEqual(taunter, enemy.Snapshot().AimedAt);
            PlayTurn(model);

            Assert.AreEqual(chosen, enemy.Snapshot().AimedAt);
        }

        [Test]
        public void ATauntBeforeTheStrike_TakesTheHit()
        {
            var model = Battle(Unit(Team.Enemies, Strike(200, 1)), false, Unit(Team.Heroes, Strike(1)), Unit(Team.Heroes, Strike(1)));
            PlayTurn(model);
            var chosen = model.Enemies[0].AimedAt;
            var taunter = model.Heroes.First(h => h != chosen);

            Taunt(model, taunter);
            PlayTurn(model);

            Assert.AreEqual(1000, chosen.Health);
            Assert.AreEqual(800, taunter.Health);
        }

        [Test]
        public void ATauntFromBeforeTheCharge_DoesNotReplaceTheChosenTarget()
        {
            var model = Battle(Unit(Team.Enemies, Strike(200, 3)), false, Unit(Team.Heroes, Strike(1), 5000), Unit(Team.Heroes, Strike(1), 100));
            var taunter = model.Heroes[0];
            Taunt(model, taunter);

            Assert.AreEqual(taunter, PlayTurn(model).OfType<Charging>().Single().Target);

            Assert.AreEqual(model.Heroes[1], model.Enemies[0].AimedAt);
        }

        [Test]
        public void AFallenTarget_IsReplacedAtOnce()
        {
            var model = Battle(Unit(Team.Enemies, Strike(200, 3)), false, Unit(Team.Heroes, Strike(1)), Unit(Team.Heroes, Strike(1)));
            PlayTurn(model);
            var chosen = model.Enemies[0].AimedAt;

            model.State.DealDamage(Team.Enemies, chosen, 5000);

            Assert.AreEqual(model.Heroes.Single(h => h.IsAlive), model.Enemies[0].Snapshot().AimedAt);
        }
    }
}
