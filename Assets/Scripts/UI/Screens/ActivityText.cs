using Featherguard.Meta;
using UnityEngine;

namespace Featherguard.UI
{
    public static class ActivityText
    {
        public static string TypeName(ActivityType type) => type switch
        {
            ActivityType.SingleFight => "Single fight",
            ActivityType.WavesFight => "Waves fight",
            ActivityType.PuzzleFight => "Puzzle fight",
            ActivityType.EliteFight => "Elite fight",
            _ => "Boss fight",
        };

        public static string Describe(ActivityType type, int waves) => type == ActivityType.WavesFight ? $"{TypeName(type)}   ·   {waves} waves" : TypeName(type);

        public static string UnlockName(UnlockKind unlock) => unlock switch
        {
            UnlockKind.Schematic => "Schematic",
            UnlockKind.Hero => "New hero",
            UnlockKind.Building => "Stronghold building",
            _ => "",
        };

        public static string Unlocked(ActivityDefinition activity) => activity.unlock switch
        {
            UnlockKind.Schematic => $"Schematic learned: {activity.schematic.product.displayName}",
            UnlockKind.Hero => $"{activity.hero.displayName} joins you",
            UnlockKind.Building => $"Rebuilt: {BuildingName(activity.building)}",
            _ => null,
        };

        public static string BuildingName(Building building) => building == Building.WiseWomansHut ? "Wise Woman's Hut" : building.ToString();

        public static Color RatingColor(ThreatRating rating) => rating switch
        {
            ThreatRating.Easy => new Color(0.55f, 0.85f, 0.5f),
            ThreatRating.Even => Color.white,
            ThreatRating.Dangerous => new Color(1f, 0.62f, 0.3f),
            _ => new Color(1f, 0.35f, 0.3f),
        };
    }
}
