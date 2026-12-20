using System.Linq;
using Featherguard.Battle;
using Featherguard.Meta;
using NUnit.Framework;
using UnityEngine;

namespace Featherguard.Tests
{
    public class HeroLevelsTests
    {
        HeroProgressionConfig config;
        MemorySaveStore store;
        UnitDefinition hero;
        UnitDefinition other;
        HeroLevels levels;

        static UnitDefinition Hero(string name)
        {
            var hero = ScriptableObject.CreateInstance<UnitDefinition>();
            hero.name = name;
            return hero;
        }

        HeroLevels Load() => new MetaProgression(ScriptableObject.CreateInstance<MetaConfig>(), store).CreateLevels(config);

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<HeroProgressionConfig>();
            store = new MemorySaveStore();
            hero = Hero("A");
            other = Hero("B");
            levels = Load();
        }

        [Test]
        public void ANewHero_IsLevelOneWithoutBonuses()
        {
            Assert.AreEqual(1, levels.Level(hero));
            Assert.AreEqual(100, levels.Progress(hero).Needed);
            Assert.IsEmpty(levels.Bonuses(hero));
        }

        [TestCase(99, 1, 99)]
        [TestCase(100, 2, 0)]
        [TestCase(299, 2, 199)]
        [TestCase(300, 3, 0)]
        [TestCase(650, 4, 50)]
        public void Exp_RaisesTheLevelAtEachThreshold(int exp, int level, int left)
        {
            levels.Add(new[] { hero }, exp);

            Assert.AreEqual(level, levels.Level(hero));
            Assert.AreEqual(left, levels.Progress(hero).Exp);
        }

        [Test]
        public void AGain_TellsTheLevelBeforeAndAfter()
        {
            levels.Add(new[] { hero }, 60);

            var gain = levels.Add(new[] { hero }, 300).Single();

            Assert.AreSame(hero, gain.Hero);
            Assert.AreEqual(1, gain.Before.Level);
            Assert.AreEqual(60, gain.Before.Exp);
            Assert.AreEqual(3, gain.After.Level);
            Assert.AreEqual(60, gain.After.Exp);
        }

        [Test]
        public void TheLevel_StopsAtTheCap()
        {
            levels.Add(new[] { hero }, 100000);

            Assert.AreEqual(9, levels.Level(hero));
            Assert.IsTrue(levels.Progress(hero).IsMax);
            Assert.AreEqual(1f, levels.Progress(hero).Fraction);

            config.maxLevel = 10;
            Assert.AreEqual(0, levels.Progress(hero).Exp);
        }

        [Test]
        public void LevelsAreSavedPerHero()
        {
            levels.Add(new[] { hero }, 320);

            Assert.AreEqual(3, Load().Level(hero));
            Assert.AreEqual(1, Load().Level(other));
        }

        [TestCase(1)]
        [TestCase(5)]
        [TestCase(9)]
        public void SetLevel_PutsTheHeroAtTheStartOfTheLevel(int level)
        {
            levels.Add(new[] { hero }, 777);

            levels.SetLevel(hero, level);

            Assert.AreEqual(level, levels.Level(hero));
            Assert.AreEqual(0, levels.Progress(hero).Exp);
        }

        [Test]
        public void SetLevel_StaysWithinOneAndTheCap()
        {
            levels.SetLevel(hero, 0);
            Assert.AreEqual(1, levels.Level(hero));

            levels.SetLevel(hero, 20);
            Assert.AreEqual(9, levels.Level(hero));
        }

        [Test]
        public void Average_IsTheMeanLevelOfTheParty()
        {
            levels.SetLevel(hero, 4);

            Assert.AreEqual(2.5f, levels.Average(new[] { hero, other }));
            Assert.AreEqual(1f, levels.Average(new UnitDefinition[0]));
        }

        [Test]
        public void ATrainedHero_HasMoreHealthAndDamageInBattle()
        {
            hero.maxHealth = 100;
            levels.SetLevel(hero, 6);

            var loadout = levels.Train(new HeroLoadout { Definition = hero, Modifiers = new[] { new StatModifier(StatType.Damage, multiply: 0.1f) } });
            var unit = new BattleUnit(hero, new StatBlock(hero.maxHealth, 0f, 0f), 0);
            foreach (var modifier in loadout.Modifiers) unit.AddModifier(modifier);

            Assert.AreEqual(6, loadout.Level);
            Assert.AreEqual(130, unit.MaxHealth);
            Assert.AreEqual(1.4f, unit.Stat(StatType.Damage), 0.001f);
        }
    }
}
