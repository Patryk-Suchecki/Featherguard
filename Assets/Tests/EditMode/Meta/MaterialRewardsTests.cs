using Featherguard.Meta;
using NUnit.Framework;
using UnityEngine;

namespace Featherguard.Tests
{
    public class MaterialRewardsTests
    {
        LandDefinition land;
        MaterialDefinition common;
        MaterialDefinition uncommon;
        MaterialDefinition rare;
        MaterialDefinition otherLand;
        MaterialDefinition epic;
        MaterialDefinition legendary;
        MaterialConfig config;
        ActivityDefinition activity;

        MaterialDefinition Material(MaterialRarity rarity, LandDefinition from)
        {
            var material = ScriptableObject.CreateInstance<MaterialDefinition>();
            material.rarity = rarity;
            material.land = from;
            return material;
        }

        [SetUp]
        public void SetUp()
        {
            land = ScriptableObject.CreateInstance<LandDefinition>();
            common = Material(MaterialRarity.Common, land);
            uncommon = Material(MaterialRarity.Uncommon, land);
            rare = Material(MaterialRarity.Rare, land);
            otherLand = Material(MaterialRarity.Common, ScriptableObject.CreateInstance<LandDefinition>());
            epic = Material(MaterialRarity.Epic, null);
            legendary = Material(MaterialRarity.Legendary, null);
            config = ScriptableObject.CreateInstance<MaterialConfig>();
            config.materials = new[] { otherLand, common, uncommon, rare, epic, legendary };
            activity = ScriptableObject.CreateInstance<ActivityDefinition>();
            activity.land = land;
            activity.type = ActivityType.SingleFight;
            activity.threat = 1;
        }

        [Test]
        public void ASlot_HoldsOneMaterialOfTheLandInItsRarityAmount()
        {
            var stack = MaterialRewards.Roll(activity, 1f, config, new FakeRandom(0.5f));

            Assert.AreSame(common, stack.Material);
            Assert.AreEqual(config.amountByRarity[(int)MaterialRarity.Common], stack.Count);
        }

        [Test]
        public void Daring_MultipliesTheAmount()
        {
            Assert.AreEqual(5, MaterialRewards.Roll(activity, 1.5f, config, new FakeRandom(0.5f)).Count);
        }

        [Test]
        public void AHighRoll_GivesTheLandsRareMaterial()
        {
            var stack = MaterialRewards.Roll(activity, 1f, config, new FakeRandom(0.99f));

            Assert.AreSame(rare, stack.Material);
            Assert.AreEqual(1, stack.Count);
        }

        [Test]
        public void HigherThreat_RaisesTheUncommonAndRareWeights()
        {
            Assert.AreEqual(config.commonWeight, MaterialRewards.Weight(MaterialRarity.Common, 5, config));
            Assert.AreEqual(config.uncommonWeight + 4 * config.uncommonPerThreat, MaterialRewards.Weight(MaterialRarity.Uncommon, 5, config));
            Assert.AreEqual(config.rareWeight + 4 * config.rarePerThreat, MaterialRewards.Weight(MaterialRarity.Rare, 5, config));
        }

        [Test]
        public void ALowUniversalRoll_GivesAnEpicOrLegendaryMaterialInstead()
        {
            Assert.AreSame(legendary, MaterialRewards.Roll(activity, 1f, config, new FakeRandom(0f)).Material);
            Assert.AreSame(epic, MaterialRewards.Roll(activity, 1f, config, new FakeRandom(0f, 0.5f)).Material);
        }
    }
}
