using System.Linq;
using Featherguard.Battle;
using Featherguard.Meta;
using NUnit.Framework;
using UnityEngine;

namespace Featherguard.Tests
{
    public class ArmouryTests
    {
        UnitDefinition warrior;
        UnitDefinition mage;
        EquipmentDefinition sabre;
        EquipmentDefinition amulet;
        MaterialDefinition flax;
        EquipmentConfig config;
        MemorySaveStore store;
        MetaProgression meta;
        Armoury armoury;

        static T Named<T>(string name) where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            asset.name = name;
            return asset;
        }

        static UnitDefinition Hero(string name, HeroClass heroClass)
        {
            var hero = Named<UnitDefinition>(name);
            hero.heroClass = heroClass;
            return hero;
        }

        RecipeDefinition Recipe(EquipmentDefinition item)
        {
            var recipe = Named<RecipeDefinition>(item.name);
            recipe.product = item;
            recipe.knownFromStart = true;
            recipe.ingredients = new[] { new Ingredient { material = flax, amount = 2 } };
            return recipe;
        }

        [SetUp]
        public void SetUp()
        {
            warrior = Hero("Warrior", HeroClass.Warrior);
            mage = Hero("Mage", HeroClass.Mage);
            flax = Named<MaterialDefinition>("Flax");
            sabre = Named<EquipmentDefinition>("IronSabre");
            sabre.heroClass = HeroClass.Warrior;
            sabre.bonus = 0.1f;
            sabre.traits = new ItemTrait[] { new HealCleanseTrait() };
            amulet = Named<EquipmentDefinition>("ClayAmulet");
            amulet.slot = EquipmentSlot.Artifact;
            config = ScriptableObject.CreateInstance<EquipmentConfig>();
            config.recipes = new[] { Recipe(sabre), Recipe(amulet) };
            store = new MemorySaveStore();
            meta = new MetaProgression(ScriptableObject.CreateInstance<MetaConfig>(), store);
            armoury = meta.CreateArmoury(config);
        }

        [Test]
        public void Forging_TakesTheMaterialsAndAddsTheItem()
        {
            var materials = ScriptableObject.CreateInstance<MaterialConfig>();
            materials.materials = new[] { flax };
            var storage = meta.CreateStorage(materials);
            storage.Add(flax, 3);
            var forge = new Workshop(meta.CreateRecipeBook(config), storage, armoury, 3);

            Assert.IsTrue(forge.Craft(config.recipes[0], 1));
            Assert.IsFalse(forge.Craft(config.recipes[0], 1));

            Assert.AreEqual(1, storage.Count(flax));
            Assert.AreEqual(1, armoury.Count(sabre));
        }

        [Test]
        public void AWeapon_OnlyFitsItsClassAndAnArtifactFitsEveryone()
        {
            armoury.Add(sabre, 1);
            armoury.Add(amulet, 1);

            Assert.IsFalse(armoury.Equip(mage, sabre));
            Assert.IsTrue(armoury.Equip(warrior, sabre));
            Assert.IsTrue(armoury.Equip(mage, amulet));
        }

        [Test]
        public void ACopy_IsWornByOneHeroAtATime()
        {
            armoury.Add(amulet, 1);
            Assert.IsTrue(armoury.Equip(warrior, amulet));
            Assert.IsFalse(armoury.Equip(mage, amulet));

            armoury.Unequip(warrior, EquipmentSlot.Artifact);
            Assert.IsTrue(armoury.Equip(mage, amulet));
        }

        [Test]
        public void WornItems_ReachTheBattleAndSurviveARestart()
        {
            armoury.Add(sabre, 1);
            armoury.Add(amulet, 1);
            armoury.Equip(warrior, sabre);
            armoury.Equip(warrior, amulet);

            var loadout = new MetaProgression(ScriptableObject.CreateInstance<MetaConfig>(), store).CreateArmoury(config).Dress(new HeroLoadout { Definition = warrior });

            CollectionAssert.AreEqual(new[] { StatType.Damage, StatType.MaxHealth }, loadout.Modifiers.Select(m => m.stat));
            Assert.AreEqual(1, loadout.Traits.Count);
        }

        [Test]
        public void Equipment_AddsToTheLoadoutAndKeepsWhatWasThere()
        {
            armoury.Add(sabre, 1);
            armoury.Equip(warrior, sabre);
            var earlier = new StatModifier(StatType.CritChance, add: 0.1f);
            var trait = new OverflowShieldTrait();

            var loadout = armoury.Dress(new HeroLoadout { Definition = warrior, Health = 40, Modifiers = new[] { earlier }, Traits = new ItemTrait[] { trait } });

            Assert.AreEqual(40, loadout.Health);
            Assert.AreEqual(new[] { earlier, sabre.Bonus }.Select(m => m.stat), loadout.Modifiers.Select(m => m.stat));
            Assert.AreSame(trait, loadout.Traits[0]);
            Assert.AreEqual(2, loadout.Traits.Count);
        }

        [Test]
        public void AnItemThatIsGone_IsNotWorn()
        {
            armoury.Add(sabre, 1);
            armoury.Equip(warrior, sabre);

            armoury.Clear();

            Assert.IsNull(armoury.Worn(warrior, EquipmentSlot.Weapon));
            Assert.AreEqual(0, armoury.Dress(new HeroLoadout { Definition = warrior }).Modifiers.Count);
        }
    }
}
