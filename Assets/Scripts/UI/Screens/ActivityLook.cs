using Featherguard.Meta;
using UnityEngine;

namespace Featherguard.UI
{
    public static class ActivityLook
    {
        public const string StorySprite = "Flag";
        public const string UnlockSprite = "Unlock";

        public static string TypeSprite(ActivityType type) => type switch
        {
            ActivityType.SingleFight => "FightSingle",
            ActivityType.WavesFight => "FightWaves",
            ActivityType.PuzzleFight => "FightPuzzle",
            ActivityType.EliteFight => "FightElite",
            _ => "FightBoss",
        };

        public static void UnlockBadge(RectTransform parent, Vector2 position, float size, Vector2? anchor = null) =>
            Pulser.Attach(Ui.Icon(parent, UnlockSprite, position, size, anchor: anchor), 4f, 0.14f);
    }
}
