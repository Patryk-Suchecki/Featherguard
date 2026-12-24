using System.Collections.Generic;
using System.Linq;
using Featherguard.Battle;
using Featherguard.Meta;
using UnityEditor;

namespace Featherguard.EditorTools
{
    public static class WorldCatalog
    {
        static readonly (string Id, string Name)[] LandRows =
        {
            ("RyeFields", "Rye Fields"),
            ("Marshes", "Marshes"),
            ("BaldMountain", "Bald Mountain"),
            ("OldForest", "Old Forest"),
            ("Nav", "Nav"),
        };

        static readonly string[] StoryOrder =
        {
            "RyeFields", "RyeFields", "Marshes", "RyeFields", "Marshes",
            "BaldMountain", "Marshes", "BaldMountain", "RyeFields", "BaldMountain",
            "OldForest", "RyeFields", "Marshes", "OldForest", "Nav",
            "BaldMountain", "Marshes", "OldForest", "Nav", "OldForest",
            "BaldMountain", "Nav", "OldForest", "Nav", "Nav",
        };

        static readonly Dictionary<string, string> Bosses = new()
        {
            ["RyeFields"] = "Lady Midday",
            ["Marshes"] = "Water Maiden",
            ["BaldMountain"] = "Dragoness",
            ["OldForest"] = "Lady Leshy",
            ["Nav"] = "Boss of Nav",
        };

        static readonly (string Id, string Land, int Threat)[] TestFights =
        {
            ("TestBoundary", "RyeFields", 1),
            ("TestStubble", "RyeFields", 2),
            ("TestNoon", "RyeFields", 2),
            ("TestGrave", "RyeFields", 3),
            ("TestHighwaymen", "RyeFields", 3),
            ("TestSack", "RyeFields", 4),
            ("TestFullMoon", "RyeFields", 5),
            ("TestHarvest", "RyeFields", 6),
            ("TestLights", "Marshes", 1),
            ("TestJetty", "Marshes", 2),
            ("TestBrew", "Marshes", 2),
            ("TestReeds", "Marshes", 3),
            ("TestYarn", "Marshes", 3),
            ("TestSouls", "Marshes", 4),
            ("TestBargain", "Marshes", 5),
            ("TestBlackWater", "Marshes", 6),
        };

        public static WorldDefinition Build(Seeder seeder)
        {
            var encounters = Enumerable.Range(1, 9).Select(i => Encounter($"Battle0{i}")).ToArray();
            var elite = Encounter("BiesPack") ?? encounters[3];
            var lands = LandRows.ToDictionary(row => row.Id, row => seeder.Seed<LandDefinition>($"{ContentPaths.Lands}/{row.Id}.asset", land =>
            {
                land.displayName = row.Name;
            }));

            var story = new List<ActivityDefinition>();
            for (int i = 0; i < StoryOrder.Length; i++)
            {
                string landId = StoryOrder[i];
                bool boss = StoryOrder.Skip(i + 1).All(id => id != landId);
                int threat = 1 + i * 9 / (StoryOrder.Length - 1);
                var own = boss ? null : Encounter($"Story{i + 1:00}");
                var encounter = boss ? encounters[8] : own ?? encounters[System.Math.Min(i / 3, 7)];
                var type = boss ? ActivityType.BossFight : own != null && own.waves.Length > 1 ? ActivityType.WavesFight : ActivityType.SingleFight;
                string name = boss ? Bosses[landId] : $"Story {i + 1}";
                story.Add(Activity($"Story{i + 1:00}", name, type, lands[landId], encounter, threat, 0));
            }

            int firstStory(string landId) => System.Array.IndexOf(StoryOrder, landId);
            foreach (var (landId, land) in lands)
            {
                int opens = firstStory(landId);
                int baseThreat = 1 + opens * 9 / (StoryOrder.Length - 1);
                int bossAfter = System.Array.LastIndexOf(StoryOrder, landId) + 1;
                if (land.sideActivities != null && land.sideActivities.Length > 0) continue;
                land.sideActivities = new[]
                {
                    Activity($"{landId}Single", $"{land.displayName} Skirmish", ActivityType.SingleFight, land, encounters[System.Math.Min(opens / 3, 7)], baseThreat, opens),
                    Activity($"{landId}Waves", $"{land.displayName} Ambush", ActivityType.WavesFight, land, encounters[System.Math.Min(opens / 3 + 2, 7)], baseThreat + 1, opens),
                    Activity($"{landId}Puzzle", $"{land.displayName} Riddle", ActivityType.PuzzleFight, land, encounters[System.Math.Min(opens / 3 + 1, 7)], baseThreat, opens),
                    Activity($"{landId}Elite", $"{land.displayName} Elite", ActivityType.EliteFight, land, elite, baseThreat + 2, opens + 1),
                    Activity($"{landId}Boss", $"{Bosses[landId]} Returns", ActivityType.BossFight, land, encounters[8], System.Math.Min(10, baseThreat + 3), bossAfter),
                };
                EditorUtility.SetDirty(land);
            }

            var testFights = TestFights.Select(row => (row.Id, row.Land, row.Threat, Encounter: Encounter(row.Id)))
                .Select(row => Activity(row.Id, row.Encounter.displayName, row.Encounter.waves.Length > 1 ? ActivityType.WavesFight : ActivityType.SingleFight, lands[row.Land], row.Encounter, row.Threat, 0))
                .ToArray();

            AddBuildingFight(seeder, lands["RyeFields"], Building.WiseWomansHut, "Wise Woman's Garden", Encounter("WiseWomansGarden"), 1, 0);

            ActivityDefinition Activity(string id, string name, ActivityType type, LandDefinition land, EncounterDefinition encounter, int threat, int availableAfter) =>
                seeder.Seed<ActivityDefinition>($"{ContentPaths.Activities}/{id}.asset", a =>
                {
                    a.displayName = name;
                    a.type = type;
                    a.threat = threat;
                    a.availableAfter = availableAfter;
                }, a =>
                {
                    a.land = land;
                    if (a.encounter == null) a.encounter = encounter;
                });

            return seeder.Seed<WorldDefinition>($"{ContentPaths.World}/WorldDefinition.asset", world =>
            {
                world.lands = LandRows.Select(row => lands[row.Id]).ToArray();
                world.storyMissions = story.ToArray();
            }, world => world.testFights = world.testFights.Where(a => a != null).Union(testFights).ToArray());
        }

        static void AddBuildingFight(Seeder seeder, LandDefinition land, Building building, string name, EncounterDefinition encounter, int threat, int availableAfter)
        {
            var fight = seeder.Seed<ActivityDefinition>($"{ContentPaths.Activities}/Building{building}.asset", a =>
            {
                a.displayName = name;
                a.type = ActivityType.SingleFight;
                a.threat = threat;
                a.availableAfter = availableAfter;
                a.unlock = UnlockKind.Building;
                a.building = building;
            }, a =>
            {
                a.land = land;
                if (a.encounter == null) a.encounter = encounter;
            });
            if (land.sideActivities.Contains(fight)) return;
            land.sideActivities = land.sideActivities.Append(fight).ToArray();
            EditorUtility.SetDirty(land);
        }

        static EncounterDefinition Encounter(string id) => AssetDatabase.LoadAssetAtPath<EncounterDefinition>($"{ContentPaths.Encounters}/{id}.asset");
    }
}
