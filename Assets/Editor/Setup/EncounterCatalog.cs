using System.Collections.Generic;
using System.Linq;
using Featherguard.Battle;

namespace Featherguard.EditorTools
{
    public static class EncounterCatalog
    {
        public static void Build(Seeder seeder, IReadOnlyDictionary<string, UnitDefinition> units)
        {
            Encounters(seeder, units);
            TestEncounters(seeder, units);
        }

        static void Encounters(Seeder seeder, IReadOnlyDictionary<string, UnitDefinition> u)
        {
            var g = u["Grunt"];
            var s = u["Shaman"];
            var b = u["Brute"];
            var c = u["Chieftain"];
            var p = u["Spitter"];
            var t = u["Guard"];
            var w = u["Wolf"];
            var k = u["Klobuk"];
            var z = u["Skrzat"];

            void Add(string id, string name, float health, float damage, bool boss, params UnitDefinition[][] waves) =>
                seeder.Seed<EncounterDefinition>($"{ContentPaths.Encounters}/{id}.asset", e =>
                {
                    e.displayName = name;
                    e.enemyHealth = health;
                    e.enemyDamage = damage;
                    e.boss = boss;
                    e.waves = waves.Select(wave => new EncounterDefinition.Wave { enemies = wave }).ToArray();
                });

            Add("Battle01", "Forest Edge", 1f, 1f, false, new[] { g, g });
            Add("Battle02", "Woodland Path", 1f, 1f, false, new[] { g, s, g });
            Add("Battle03", "Old Oak", 1f, 1f, false, new[] { g, g }, new[] { s, g });
            Add("Battle04", "Windfall", 1.05f, 1f, false, new[] { g, b, p });
            Add("Battle05", "Misty Ravine", 1.1f, 1.05f, false, new[] { p, t, s }, new[] { g, b });
            Add("Battle06", "Marsh", 1.15f, 1.1f, false, new[] { p, s, p }, new[] { g, t, g });
            Add("Battle07", "Stone Ford", 1.2f, 1.1f, false, new[] { b, t, b }, new[] { s, p });
            Add("Battle08", "Lizard Camp", 1.3f, 1.15f, false, new[] { t, s, b }, new[] { p, b, g });
            Add("Battle09", "Chieftain", 1.3f, 1.15f, true, new[] { g, t, g }, new[] { p, c, s });
            Add("Story01", "Wolves in the Rye", 1f, 1f, false, new[] { w, w, w, w, w });
            Add("Story02", "The Stolen Grain", 1f, 1f, false, new[] { w, w, w }, new[] { k });
            Add("WiseWomansGarden", "Wise Woman's Garden", 1f, 1f, false, new[] { w, w, z });
        }

        static void TestEncounters(Seeder seeder, IReadOnlyDictionary<string, UnitDefinition> u)
        {
            void Add(string id, string name, params UnitDefinition[] enemies) => AddWaves(id, name, enemies);

            void AddWaves(string id, string name, params UnitDefinition[][] waves) =>
                seeder.Seed<EncounterDefinition>($"{ContentPaths.Encounters}/{id}.asset", e =>
                {
                    e.displayName = name;
                    e.waves = waves.Select(wave => new EncounterDefinition.Wave { enemies = wave }).ToArray();
                });

            Add("BiesTest", "Bies (test)", u["Bies"]);
            Add("BiesPack", "Bies and Wolves (test)", u["Wolf"], u["Bies"], u["Wolf"]);
            Add("TestBoundary", "Boundary Strip", u["Bandit"], u["Bandit"], u["Polevik"]);
            Add("TestStubble", "Howl in the Stubble", u["Werewolf"], u["Werewolf"], u["Dusiolek"]);
            Add("TestNoon", "Noon in the Rye", u["RyeCrone"], u["RyeCrone"], u["Skrzat"], u["Polevik"]);
            Add("TestGrave", "The Open Grave", u["Wapierz"], u["Wapierz"], u["Wapierz"], u["Dusiolek"]);
            AddWaves("TestHighwaymen", "Highwaymen", new[] { u["Bandit"], u["Bandit"], u["Bandit"] }, new[] { u["Werewolf"], u["Werewolf"], u["Bandit"] });
            Add("TestSack", "The Bogeyman's Sack", u["Bebok"], u["Skrzat"], u["Wapierz"], u["Polevik"]);
            Add("TestFullMoon", "Full Moon", u["Werewolf"], u["Wolf"], u["Wolf"], u["RyeCrone"], u["Polevik"]);
            AddWaves("TestHarvest", "Black Harvest", new[] { u["Bandit"], u["Bandit"], u["Dusiolek"] }, new[] { u["Bebok"], u["RyeCrone"], u["Polevik"] }, new[] { u["Bies"], u["Wapierz"], u["Werewolf"] });
            Add("TestLights", "Lights over the Bog", u["Wisp"], u["DrownedMan"], u["Wisp"]);
            Add("TestJetty", "The Old Jetty", u["DrownedMan"], u["DrownedMan"], u["DrownedMan"], u["Wisp"]);
            Add("TestBrew", "Brewing Day", u["BogHag"], u["BogHag"], u["BogHag"], u["Wisp"]);
            Add("TestReeds", "Song in the Reeds", u["DrownedMan"], u["DrownedMan"], u["Rusalka"], u["Rusalka"], u["DrownedMan"]);
            AddWaves("TestYarn", "Tangled Yarn", new[] { u["Kikimora"], u["Kikimora"], u["Wisp"] }, new[] { u["Kikimora"], u["DrownedMan"], u["BogHag"], u["Wisp"] });
            Add("TestBargain", "A Deal with Rokita", u["Rokita"], u["Kikimora"], u["Rusalka"], u["DrownedMan"], u["Wisp"]);
            Add("TestSouls", "Souls under the Cups", u["Wodnik"], u["DrownedMan"], u["DrownedMan"], u["Kikimora"]);
            AddWaves("TestBlackWater", "The Black Water", new[] { u["DrownedMan"], u["DrownedMan"], u["Wisp"] }, new[] { u["Rokita"], u["BogHag"] }, new[] { u["Wodnik"], u["Rusalka"], u["DrownedMan"] });
        }
    }
}
