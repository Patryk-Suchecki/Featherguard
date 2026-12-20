using Featherguard.Battle;
using Featherguard.Meta;
using NUnit.Framework;
using UnityEngine;

namespace Featherguard.Tests
{
    public class RewardDeliveryTests
    {
        MemorySaveStore store;
        UnitDefinition[] heroes;
        MaterialDefinition flax;
        EquipmentDefinition sword;
        RecipeDefinition recipe;
        MetaProgression meta;
        RewardDelivery delivery;

        static T Named<T>(string name) where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            asset.name = name;
            return asset;
        }

        MetaProgression Load() => new(ScriptableObject.CreateInstance<MetaConfig>(), store);

        Armoury Armoury(MetaProgression from) => new(new[] { sword }, from.Data, store);

        MaterialStorage Storage(MetaProgression from) => new(new[] { flax }, from.Data, store);

        static HeroLevels Levels(MetaProgression from) => from.CreateLevels(ScriptableObject.CreateInstance<HeroProgressionConfig>());

        HeroRoster Roster(MetaProgression from) => from.CreateRoster(heroes, 3, 4);

        [SetUp]
        public void SetUp()
        {
            store = new MemorySaveStore();
            heroes = new[] { Named<UnitDefinition>("A"), Named<UnitDefinition>("B"), Named<UnitDefinition>("C"), Named<UnitDefinition>("D") };
            flax = Named<MaterialDefinition>("Flax");
            sword = Named<EquipmentDefinition>("Sword");
            recipe = Named<RecipeDefinition>("Recipe");
            meta = Load();
            delivery = new RewardDelivery(meta.CreateWallet(), Storage(meta), Armoury(meta), Levels(meta), new RecipeBook(new[] { recipe }, meta.Data, store), Roster(meta), meta.CreateBuildings());
        }

        [Test]
        public void Rewards_AreSaved()
        {
            delivery.Give(new FightReward(10, new[] { RewardSlot.Gold(25), RewardSlot.Materials(flax, 3), RewardSlot.Loot(sword) }), heroes[..3]);

            var loaded = Load();
            Assert.AreEqual(25, loaded.CreateWallet().Gold);
            Assert.AreEqual(3, Storage(loaded).Count(flax));
            Assert.AreEqual(1, Armoury(loaded).Count(sword));
        }

        [Test]
        public void Exp_GoesToTheHeroesWhoFoughtWithTheBoost()
        {
            delivery.Give(new FightReward(10, new[] { RewardSlot.ExpBoost(20) }), heroes[..3]);
            delivery.Give(new FightReward(10, new RewardSlot[0]), heroes[..1]);

            var levels = Levels(Load());
            Assert.AreEqual(40, levels.Progress(heroes[0]).Exp);
            Assert.AreEqual(30, levels.Progress(heroes[2]).Exp);
            Assert.AreEqual(0, levels.Progress(heroes[3]).Exp);
        }

        [Test]
        public void Unlocks_AreSaved()
        {
            var fight = ScriptableObject.CreateInstance<ActivityDefinition>();
            fight.schematic = recipe;
            fight.hero = heroes[3];
            fight.building = Building.Tavern;
            foreach (var unlock in new[] { UnlockKind.Schematic, UnlockKind.Hero, UnlockKind.Building })
            {
                fight.unlock = unlock;
                delivery.Unlock(fight);
            }

            var loaded = Load();
            Assert.IsTrue(RecipeBook.IsKnown(recipe, loaded.Data));
            Assert.IsTrue(Roster(loaded).HasJoined(heroes[3]));
            Assert.IsTrue(loaded.CreateBuildings().IsUnlocked(Building.Tavern));
            Assert.IsFalse(loaded.CreateBuildings().IsUnlocked(Building.Forge));
        }
    }
}
