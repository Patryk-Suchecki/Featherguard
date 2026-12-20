using System.Linq;
using Featherguard.Battle;
using Featherguard.Meta;
using NUnit.Framework;
using UnityEngine;

namespace Featherguard.Tests
{
    public class TalentBookTests
    {
        HeroProgressionConfig config;
        MemorySaveStore store;
        MetaProgression meta;
        UnitDefinition hero;

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<HeroProgressionConfig>();
            store = new MemorySaveStore();
            meta = Load();
            hero = ScriptableObject.CreateInstance<UnitDefinition>();
            hero.name = "Hero";
            hero.talents = new[] { Tier("A", "B"), Tier("C", "D"), Tier("E", "F") };
        }

        MetaProgression Load() => new(ScriptableObject.CreateInstance<MetaConfig>(), store);

        TalentBook Book => meta.CreateTalents(config);

        static TalentTier Tier(params string[] names) => new() { options = names.Select(Talent).ToArray() };

        static TalentDefinition Talent(string name)
        {
            var talent = ScriptableObject.CreateInstance<TalentDefinition>();
            talent.name = name;
            return talent;
        }

        TalentDefinition Option(int tier, int option) => hero.talents[tier].options[option];

        void Reach(int level) => meta.CreateLevels(config).SetLevel(hero, level);

        [TestCase(2, 0)]
        [TestCase(3, 1)]
        [TestCase(6, 2)]
        [TestCase(9, 3)]
        public void Tiers_OpenAtTheirLevels(int level, int open)
        {
            Reach(level);

            Assert.AreEqual(open, Book.Unpicked(hero));
            Assert.IsEmpty(Book.Active(hero));
        }

        [Test]
        public void Pick_IsRefusedBeforeTheLevel()
        {
            Reach(5);

            Assert.IsFalse(Book.Pick(hero, Option(1, 0)));
            Assert.IsEmpty(Book.Active(hero));
        }

        [Test]
        public void Pick_ReplacesTheOtherTalentOfTheTierAndIsSaved()
        {
            Reach(6);
            Book.Pick(hero, Option(0, 0));
            Book.Pick(hero, Option(1, 1));

            Assert.IsTrue(Book.Pick(hero, Option(0, 1)));

            meta = Load();
            CollectionAssert.AreEqual(new[] { "B", "D" }, Book.Active(hero).Select(t => t.name));
            Assert.AreEqual(0, Book.Unpicked(hero));
        }

        [Test]
        public void ATalentAboveTheLevel_IsNotActive()
        {
            Reach(3);
            Book.Pick(hero, Option(0, 0));

            Reach(1);
            Assert.IsEmpty(Book.Active(hero));

            Reach(3);
            Assert.AreSame(Option(0, 0), Book.Active(hero).Single());
        }

        [Test]
        public void ARemovedTalent_LeavesTheTierToPick()
        {
            Reach(3);
            Book.Pick(hero, Option(0, 0));

            hero.talents[0] = Tier("X", "Y");

            Assert.AreEqual(1, Book.Unpicked(hero));
        }

        [TestCase(250, true)]
        [TestCase(150, false)]
        public void OpensTier_TellsWhetherALevelUpGaveAChoice(int exp, bool opens)
        {
            var levels = meta.CreateLevels(config);
            levels.Add(new[] { hero }, 100);

            var gain = levels.Add(new[] { hero }, exp).Single();

            Assert.AreEqual(opens, Book.OpensTier(gain));
        }

        [Test]
        public void Teach_AddsTheActiveTalentsAndKeepsTheRest()
        {
            Reach(3);
            Book.Pick(hero, Option(0, 1));

            var loadout = Book.Teach(new HeroLoadout { Definition = hero, Level = 3, Health = 40 });

            Assert.AreSame(Option(0, 1), loadout.Talents.Single());
            Assert.AreEqual(3, loadout.Level);
            Assert.AreEqual(40, loadout.Health);
        }

        [Test]
        public void ForgetAll_ClearsEveryPick()
        {
            Reach(3);
            Book.Pick(hero, Option(0, 0));

            Book.ForgetAll();

            Assert.AreEqual(1, Book.Unpicked(hero));
        }
    }
}
