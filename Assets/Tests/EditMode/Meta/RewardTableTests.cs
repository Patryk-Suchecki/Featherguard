using System.Linq;
using Featherguard.Core;
using Featherguard.Meta;
using NUnit.Framework;
using UnityEngine;

namespace Featherguard.Tests
{
    public class RewardTableTests
    {
        RewardConfig config;
        MaterialConfig materials;
        EquipmentDefinition commonItem;
        EquipmentDefinition epicItem;
        ActivityDefinition activity;

        static EquipmentDefinition Item(MaterialRarity rarity)
        {
            var item = ScriptableObject.CreateInstance<EquipmentDefinition>();
            item.rarity = rarity;
            return item;
        }

        [SetUp]
        public void SetUp()
        {
            var land = ScriptableObject.CreateInstance<LandDefinition>();
            var flax = ScriptableObject.CreateInstance<MaterialDefinition>();
            flax.land = land;
            materials = ScriptableObject.CreateInstance<MaterialConfig>();
            materials.materials = new[] { flax };
            config = ScriptableObject.CreateInstance<RewardConfig>();
            commonItem = Item(MaterialRarity.Common);
            epicItem = Item(MaterialRarity.Epic);
            activity = ScriptableObject.CreateInstance<ActivityDefinition>();
            activity.land = land;
        }

        void Only(float gold = 0f, float materials = 0f, float expBoost = 0f, float loot = 0f)
        {
            config.goldWeight = gold;
            config.materialsWeight = materials;
            config.expBoostWeight = expBoost;
            config.lootWeight = loot;
        }

        RewardTable Table => new(config, materials, new[] { commonItem, epicItem });

        FightReward Roll(bool story = false, float daring = 1f, int seed = 1) => Table.Roll(activity, story, daring, new SeededRandomSource(seed));

        [TestCase(ActivityType.SingleFight, 2)]
        [TestCase(ActivityType.WavesFight, 3)]
        [TestCase(ActivityType.EliteFight, 3)]
        [TestCase(ActivityType.BossFight, 4)]
        public void AHarderFight_FillsMoreSlots(ActivityType type, int slots)
        {
            activity.type = type;

            Assert.AreEqual(slots, Roll().Slots.Count);
        }

        [Test]
        public void EveryOrdinaryFight_GivesExpAndAStoryMissionMore()
        {
            Assert.AreEqual(10, Roll().Exp);
            Assert.AreEqual(40, Roll(story: true).Exp);
            Assert.AreEqual(15, Roll(daring: 1.5f).Exp);
        }

        [Test]
        public void ExpAndGold_GrowWithTheThreat()
        {
            Only(gold: 1f);
            activity.threat = 6;

            var reward = Roll();

            Assert.AreEqual(20, reward.Exp);
            Assert.IsTrue(reward.Slots.All(s => s.Kind == RewardKind.Gold && s.Count == 35));
        }

        [TestCase(UnlockKind.Schematic)]
        [TestCase(UnlockKind.Hero)]
        [TestCase(UnlockKind.Building)]
        public void AFightWithAnUnlock_GivesNothingElse(UnlockKind unlock)
        {
            activity.unlock = unlock;

            var reward = Roll(story: true, daring: 1.5f);

            Assert.AreEqual(0, reward.Exp);
            Assert.IsEmpty(reward.Slots);
            Assert.AreEqual(0, Table.Slots(activity));
            Assert.AreEqual(0, Table.Exp(activity, true, 1f));
        }

        [Test]
        public void ExpBoostAndLoot_FillAtMostOneSlotEach()
        {
            activity.type = ActivityType.BossFight;
            Only(gold: 0.001f, expBoost: 100f, loot: 100f);

            for (int seed = 0; seed < 50; seed++)
            {
                var slots = Roll(seed: seed).Slots;
                Assert.AreEqual(1, slots.Count(s => s.Kind == RewardKind.ExpBoost));
                Assert.AreEqual(1, slots.Count(s => s.Kind == RewardKind.Loot));
            }
        }

        [Test]
        public void AnExpBoost_AddsTheSameForAStoryMission()
        {
            Only(expBoost: 1f);

            Assert.AreEqual(20, Roll().Slots[0].Count);
            Assert.AreEqual(20, Roll(story: true).Slots[0].Count);
        }

        [Test]
        public void EpicLoot_OnlyComesFromElitesAndBosses()
        {
            Only(loot: 1f);
            config.lootByRarity = new[] { 0.001f, 0f, 0f, 100f, 0f };

            Assert.AreSame(commonItem, Roll().Slots[0].Item);
            activity.type = ActivityType.EliteFight;
            Assert.AreSame(epicItem, Roll().Slots[0].Item);
        }

        [Test]
        public void Loot_IsVeryRare()
        {
            int loot = Enumerable.Range(0, 2000).Count(seed => Roll(seed: seed).Slots.Any(s => s.Kind == RewardKind.Loot));

            Assert.That(loot, Is.InRange(30, 140));
        }
    }
}
