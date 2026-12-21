using Featherguard.Meta;
using NUnit.Framework;
using UnityEngine;

namespace Featherguard.Tests
{
    public class StrongholdBuildingsTests
    {
        static StrongholdBuildings Create(ISaveStore store) =>
            new MetaProgression(ScriptableObject.CreateInstance<MetaConfig>(), store).CreateBuildings();

        [Test]
        public void NewGame_HasEveryBuildingLocked()
        {
            var buildings = Create(new MemorySaveStore());

            foreach (var building in buildings.All)
                Assert.IsFalse(buildings.IsUnlocked(building), building.ToString());
        }

        [Test]
        public void Unlock_OpensOnlyThatBuildingAndIsSaved()
        {
            var store = new MemorySaveStore();

            Assert.IsTrue(Create(store).Unlock(Building.Forge));

            var loaded = Create(store);
            Assert.IsTrue(loaded.IsUnlocked(Building.Forge));
            Assert.IsFalse(loaded.IsUnlocked(Building.Shop));
            Assert.IsFalse(loaded.Unlock(Building.Forge));
        }

        [Test]
        public void UnlockAll_OpensEveryBuilding()
        {
            var buildings = Create(new MemorySaveStore());

            buildings.UnlockAll();

            foreach (var building in buildings.All)
                Assert.IsTrue(buildings.IsUnlocked(building), building.ToString());
        }

        [Test]
        public void RuinAll_LocksEveryBuildingAndIsSaved()
        {
            var store = new MemorySaveStore();
            Create(store).UnlockAll();

            Create(store).RuinAll();

            var loaded = Create(store);
            foreach (var building in loaded.All)
                Assert.IsFalse(loaded.IsUnlocked(building), building.ToString());
        }
    }
}
