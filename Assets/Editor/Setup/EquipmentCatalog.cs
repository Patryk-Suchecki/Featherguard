using System.Collections.Generic;
using System.Linq;
using Featherguard.Battle;
using Featherguard.Meta;

namespace Featherguard.EditorTools
{
    public static class EquipmentCatalog
    {
        static readonly float[] BonusByRarity = { 0.05f, 0.1f, 0.15f, 0.2f, 0.25f };

        sealed class Row
        {
            public string Id;
            public string Name;
            public HeroClass Class;
            public MaterialRarity Rarity;
            public ItemTrait[] Traits = new ItemTrait[0];
            public (string Material, int Amount)[] Recipe;
            public string Land;
            public int AvailableAfter;
            public string Fight;
        }

        public static EquipmentConfig Build(Seeder seeder, IReadOnlyDictionary<string, StatusDefinition> statuses, MaterialConfig materials, WorldDefinition world)
        {
            StatusApplication Status(string id, int turns, int potency = 0, float chance = 1f) => new() { status = statuses[id], turns = turns, potency = potency, chance = chance };
            ItemTrait Attack(string id, int turns, int potency = 0, float chance = 1f) => new AttackStatusTrait { application = Status(id, turns, potency, chance) };
            ItemTrait Start(string id, int turns, int potency = 0) => new StartStatusTrait { application = Status(id, turns, potency) };
            ItemTrait Stats(params StatModifier[] modifiers) => new StatTrait { modifiers = modifiers };
            ItemTrait[] With(params ItemTrait[] traits) => traits;
            (string, int)[] Cost(params (string, int)[] recipe) => recipe;

            var rows = new[]
            {
                new Row { Id = "IronSabre", Name = "Iron Sabre", Class = HeroClass.Warrior, Rarity = MaterialRarity.Common, Recipe = Cost(("Flax", 2), ("WolfPelt", 1)) },
                new Row { Id = "WolfToothSabre", Name = "Wolf-Tooth Sabre", Class = HeroClass.Warrior, Rarity = MaterialRarity.Uncommon, Traits = With(Attack("Bleed", 3, 5, 0.2f)),
                    Recipe = Cost(("WolfPelt", 3), ("Flax", 2)), Land = "RyeFields", AvailableAfter = 0, Fight = "Old Boundary Stone" },
                new Row { Id = "HarvestSickle", Name = "Harvest Sickle", Class = HeroClass.Warrior, Rarity = MaterialRarity.Rare, Traits = With(Stats(new StatModifier(StatType.CritChance, add: 0.08f), new StatModifier(StatType.CritDamage, add: 0.25f))),
                    Recipe = Cost(("LastSheaf", 2), ("MountainOre", 1)), Land = "RyeFields", AvailableAfter = 8, Fight = "Stubble Fields" },
                new Row { Id = "BrimstoneAxe", Name = "Brimstone Axe", Class = HeroClass.Warrior, Rarity = MaterialRarity.Epic, Traits = With(Attack("Burn", 2, 5)),
                    Recipe = Cost(("FirebirdFeather", 1), ("Brimstone", 4)), Land = "BaldMountain", AvailableAfter = 21, Fight = "Cinder Gorge" },

                new Row { Id = "OakCudgel", Name = "Oak Cudgel", Class = HeroClass.Defender, Rarity = MaterialRarity.Common, Recipe = Cost(("Flax", 1), ("WolfPelt", 2)) },
                new Row { Id = "BrambleClub", Name = "Bramble Club", Class = HeroClass.Defender, Rarity = MaterialRarity.Uncommon, Traits = With(Start("Thorns", 2, 8)),
                    Recipe = Cost(("YewWood", 3), ("TinderFungus", 1)), Land = "OldForest", AvailableAfter = 11, Fight = "Thicket Gate" },
                new Row { Id = "BellMace", Name = "Bell Mace", Class = HeroClass.Defender, Rarity = MaterialRarity.Rare, Traits = With(Attack("Stun", 1, chance: 0.15f), new LongerStatusTrait { status = statuses["Taunted"] }),
                    Recipe = Cost(("MountainOre", 3), ("Brimstone", 2)), Land = "BaldMountain", AvailableAfter = 7, Fight = "Broken Stair" },
                new Row { Id = "MountainMaul", Name = "Mountain Maul", Class = HeroClass.Defender, Rarity = MaterialRarity.Epic, Traits = With(new TauntShieldTrait { shield = statuses["Shield"] }),
                    Recipe = Cost(("SerpentKingsCrown", 1), ("MountainOre", 4)), Land = "BaldMountain", AvailableAfter = 22, Fight = "Giant's Table" },

                new Row { Id = "YewStaff", Name = "Yew Staff", Class = HeroClass.Mage, Rarity = MaterialRarity.Common, Recipe = Cost(("Flax", 3), ("WolfPelt", 1)) },
                new Row { Id = "WispLantern", Name = "Wisp Lantern", Class = HeroClass.Mage, Rarity = MaterialRarity.Uncommon, Traits = With(Attack("Mark", 1, chance: 0.2f)),
                    Recipe = Cost(("WispInAJar", 1), ("MarshHerbs", 2)), Land = "Marshes", AvailableAfter = 4, Fight = "Lost Causeway" },
                new Row { Id = "ThunderstoneRod", Name = "Thunderstone Rod", Class = HeroClass.Mage, Rarity = MaterialRarity.Rare, Traits = With(Stats(new StatModifier(StatType.Damage, multiply: 0.1f)), new StripStatusTrait { status = statuses["Shield"] }),
                    Recipe = Cost(("Thunderstone", 2), ("MountainOre", 1)), Land = "BaldMountain", AvailableAfter = 8, Fight = "Split Pine" },
                new Row { Id = "FirebirdWand", Name = "Firebird Wand", Class = HeroClass.Mage, Rarity = MaterialRarity.Epic, Traits = With(Attack("Burn", 2, 5)),
                    Recipe = Cost(("FirebirdFeather", 1), ("YewWood", 4)), Land = "RyeFields", AvailableAfter = 13, Fight = "Orchard Ruins" },

                new Row { Id = "LindenCenser", Name = "Linden Censer", Class = HeroClass.Support, Rarity = MaterialRarity.Common, Recipe = Cost(("Flax", 4)) },
                new Row { Id = "HerbCenser", Name = "Herb Censer", Class = HeroClass.Support, Rarity = MaterialRarity.Uncommon, Traits = With(Stats(new StatModifier(StatType.Healing, multiply: 0.1f)), new HealCleanseTrait()),
                    Recipe = Cost(("MarshHerbs", 3), ("Amber", 1)), Land = "Marshes", AvailableAfter = 3, Fight = "Sunken Chapel" },
                new Row { Id = "AmberRosary", Name = "Amber Rosary", Class = HeroClass.Support, Rarity = MaterialRarity.Rare, Traits = With(new OverflowShieldTrait { shield = statuses["Shield"] }),
                    Recipe = Cost(("Amber", 3), ("MarshHerbs", 2)), Land = "Marshes", AvailableAfter = 5, Fight = "Pilgrims' Dyke" },
                new Row { Id = "DeadWaterPhial", Name = "Dead Water Phial", Class = HeroClass.Support, Rarity = MaterialRarity.Epic, Traits = With(new ReviveAllyTrait()),
                    Recipe = Cost(("DeadWater", 1), ("Amber", 3)), Land = "Marshes", AvailableAfter = 18, Fight = "Weir Cottage" },

                new Row { Id = "ClayAmulet", Name = "Clay Amulet", Rarity = MaterialRarity.Common, Recipe = Cost(("Flax", 1), ("WolfPelt", 1)) },
                new Row { Id = "LinenCharm", Name = "Linen Charm", Rarity = MaterialRarity.Common, Recipe = Cost(("Flax", 3)) },
                new Row { Id = "WolfPeltCloak", Name = "Wolf-Pelt Cloak", Rarity = MaterialRarity.Uncommon, Traits = With(Stats(new StatModifier(StatType.DamageTaken, multiply: -0.05f))),
                    Recipe = Cost(("WolfPelt", 3), ("Flax", 3)), Land = "RyeFields", AvailableAfter = 1, Fight = "Shepherd's Hollow" },
                new Row { Id = "StrawDoll", Name = "Straw Doll", Rarity = MaterialRarity.Uncommon, Traits = With(new ResistStatusTrait { status = statuses["Stun"] }),
                    Recipe = Cost(("LastSheaf", 1), ("Flax", 3)), Land = "RyeFields", AvailableAfter = 2, Fight = "Empty Threshing Floor" },
                new Row { Id = "AmberNecklace", Name = "Amber Necklace", Rarity = MaterialRarity.Rare, Traits = With(Stats(new StatModifier(StatType.RageGain, multiply: 0.1f), new StatModifier(StatType.CritChance, add: 0.05f))),
                    Recipe = Cost(("Amber", 3), ("Flax", 2)), Land = "Marshes", AvailableAfter = 7, Fight = "Toll Bridge" },
                new Row { Id = "RosettePendant", Name = "Rosette Pendant", Rarity = MaterialRarity.Rare, Traits = With(Stats(new StatModifier(StatType.HealingTaken, multiply: 0.15f), new StatModifier(StatType.MaxHealth, multiply: 0.05f))),
                    Recipe = Cost(("OldOakHeartwood", 1), ("YewWood", 2)), Land = "OldForest", AvailableAfter = 12, Fight = "Ring of Stumps" },
                new Row { Id = "SerpentRing", Name = "Serpent Ring", Rarity = MaterialRarity.Epic, Traits = With(Stats(new StatModifier(StatType.Lifesteal, add: 0.1f))),
                    Recipe = Cost(("SerpentKingsCrown", 1), ("Amber", 3)), Land = "Marshes", AvailableAfter = 19, Fight = "Reed Islet" },
                new Row { Id = "KupalaWreath", Name = "Kupala Wreath", Rarity = MaterialRarity.Epic, Traits = With(Start("Warded", 1)),
                    Recipe = Cost(("KupalaDew", 1), ("MarshHerbs", 3)), Land = "OldForest", AvailableAfter = 23, Fight = "Moonlit Clearing" },
            };

            Seeder.EnsureFolder(ContentPaths.Equipment);
            var material = materials.materials.Where(m => m != null).ToDictionary(m => m.name);
            var recipes = new List<RecipeDefinition>();
            foreach (var row in rows)
            {
                var item = seeder.Seed<EquipmentDefinition>($"{ContentPaths.Equipment}/{row.Id}.asset", e =>
                {
                    e.displayName = row.Name;
                    e.slot = row.Class == HeroClass.None ? EquipmentSlot.Artifact : EquipmentSlot.Weapon;
                    e.heroClass = row.Class;
                    e.rarity = row.Rarity;
                    e.bonus = BonusByRarity[(int)row.Rarity];
                    e.traits = row.Traits;
                });
                var recipe = seeder.Seed<RecipeDefinition>($"{ContentPaths.Recipes}/{row.Id}.asset", r =>
                {
                    r.ingredients = row.Recipe.Select(i => new Ingredient { material = material[i.Material], amount = i.Amount }).ToArray();
                    r.knownFromStart = row.Land == null;
                }, r => r.product = item);
                recipes.Add(recipe);
                if (row.Land != null) SchematicFights.Add(seeder, world, recipe, row.Land, row.AvailableAfter, row.Fight);
            }
            return seeder.Seed<EquipmentConfig>($"{ContentPaths.Data}/EquipmentConfig.asset", null, c => c.recipes = recipes.ToArray());
        }
    }
}
