using System.Linq;
using Featherguard.Battle;
using Featherguard.Battle.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace Featherguard.Tests
{
    public class EnemySlotTests
    {
        static UnitDefinition Enemy(int slotSize = 1)
        {
            var enemy = ScriptableObject.CreateInstance<UnitDefinition>();
            enemy.team = Team.Enemies;
            enemy.slotSize = slotSize;
            return enemy;
        }

        static BattleState State() =>
            new(ScriptableObject.CreateInstance<BattleRules>(), new FakeRandom(0.5f), new BattleLog(), 0f);

        static WaveSpawner Spawner(BattleState state, params UnitDefinition[] wave)
        {
            var encounter = ScriptableObject.CreateInstance<EncounterDefinition>();
            encounter.waves = new[] { new EncounterDefinition.Wave { enemies = wave } };
            var spawner = new WaveSpawner(state, new BattleSetup { Encounter = encounter });
            spawner.SpawnNext();
            return spawner;
        }

        static int[] Slots(BattleState state) => state.Enemies.Select(e => e.Slot).ToArray();

        [Test]
        public void Wave_FillsFiveSlotsFrontToBack()
        {
            var state = State();

            Spawner(state, Enumerable.Range(0, 6).Select(_ => Enemy()).ToArray());

            Assert.AreEqual(new[] { 0, 1, 2, 3, 4 }, Slots(state));
        }

        [Test]
        public void Wave_BigEnemyTakesNeighbouringSlots()
        {
            var state = State();

            Spawner(state, Enemy(), Enemy(3), Enemy());

            Assert.AreEqual(new[] { 0, 1, 4 }, Slots(state));
        }

        [Test]
        public void Wave_LeavesOutAnEnemyThatDoesNotFit()
        {
            var state = State();

            Spawner(state, Enemy(3), Enemy(3), Enemy(2));

            Assert.AreEqual(new[] { 0, 3 }, Slots(state));
            Assert.AreEqual(new[] { 3, 2 }, state.Enemies.Select(e => e.SlotSize).ToArray());
        }

        [Test]
        public void Summon_NeedsEnoughNeighbouringFreeSlots()
        {
            var state = State();
            var spawner = Spawner(state, Enemy(), Enemy(), Enemy(), Enemy());
            state.Enemies[1].TakeDamage(1000);

            Assert.IsFalse(spawner.TrySummon(Enemy(2)));
            Assert.IsTrue(spawner.TrySummon(Enemy()));
            Assert.AreEqual(1, state.Enemies.Last().Slot);
        }

        [Test]
        public void Summon_ReplacesEveryFallenEnemyInItsSlots()
        {
            var state = State();
            var spawner = Spawner(state, Enemy(), Enemy(), Enemy(), Enemy(), Enemy());
            state.Enemies[1].TakeDamage(1000);
            state.Enemies[2].TakeDamage(1000);

            Assert.IsTrue(spawner.TrySummon(Enemy(2)));

            Assert.AreEqual(new[] { 0, 3, 4, 1 }, Slots(state));
            Assert.IsTrue(state.Enemies.All(e => e.IsAlive));
        }

        [Test]
        public void Summon_FitsIntoTheSlotsOfAFallenBigEnemy()
        {
            var state = State();
            var spawner = Spawner(state, Enemy(3), Enemy(2));
            state.Enemies[0].TakeDamage(1000);

            Assert.IsTrue(spawner.TrySummon(Enemy()));
            Assert.IsTrue(spawner.TrySummon(Enemy(2)));
            Assert.IsFalse(spawner.TrySummon(Enemy()));
            Assert.AreEqual(new[] { 3, 0, 1 }, Slots(state));
        }

        [Test]
        public void SlotPosition_PutsABigEnemyInTheMiddleOfItsSlots()
        {
            var config = ScriptableObject.CreateInstance<BattlePresentationConfig>();
            config.enemySlots = new[] { new Vector3(1f, 0f, 1f), new Vector3(2f, 0f, -1f), new Vector3(3f, 0f, 1f) };

            Assert.AreEqual(new Vector3(2.5f, 0f, 0f), config.SlotPosition(Team.Enemies, 1, 2));
            Assert.AreEqual(new Vector3(3f, 0f, 1f), config.SlotPosition(Team.Enemies, 2));
        }
    }
}
