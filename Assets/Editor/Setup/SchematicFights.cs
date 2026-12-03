using System;
using System.Linq;
using Featherguard.Battle;
using Featherguard.Meta;
using UnityEditor;

namespace Featherguard.EditorTools
{
    public static class SchematicFights
    {
        public static void Add(Seeder seeder, WorldDefinition world, RecipeDefinition recipe, string landId, int availableAfter, string name)
        {
            var land = world.lands.First(l => l != null && l.name == landId);
            var fight = seeder.Seed<ActivityDefinition>($"{ContentPaths.Activities}/Schematic{recipe.name}.asset", a =>
            {
                a.displayName = name;
                a.type = ActivityType.SingleFight;
                a.threat = Math.Min(10, 1 + availableAfter * 9 / Math.Max(1, world.storyMissions.Length - 1));
                a.availableAfter = availableAfter;
                a.reward = RewardKind.Schematic;
            }, a =>
            {
                a.land = land;
                a.schematic = recipe;
                if (a.encounter == null)
                    a.encounter = AssetDatabase.LoadAssetAtPath<EncounterDefinition>($"{ContentPaths.Encounters}/Battle0{Math.Min(availableAfter / 3, 7) + 1}.asset");
            });
            if (land.sideActivities.Contains(fight)) return;
            land.sideActivities = land.sideActivities.Append(fight).ToArray();
            EditorUtility.SetDirty(land);
        }
    }
}
