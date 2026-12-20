using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Featherguard.Battle;
using Featherguard.Feedback;
using Featherguard.Meta;
using UnityEngine;

namespace Featherguard.UI
{
    public sealed class VictoryInfo
    {
        public string Activity;
        public string Text;
        public FightReward Reward = FightReward.None;
        public IReadOnlyList<LevelGain> Heroes = Array.Empty<LevelGain>();
        public IReadOnlyList<UnitDefinition> NewTalents = Array.Empty<UnitDefinition>();
        public string UnlockSprite;
        public string Progress;
    }

    public static class ActivityResultScreen
    {
        const float TileSize = 150f;
        const float HeroRowHeight = 100f;
        const float TalentRowHeight = 36f;
        const float FirstReveal = 0.35f;
        const float RevealGap = 0.25f;

        static readonly Color DefeatColor = new(1f, 0.38f, 0.32f);

        public static void ShowVictory(BattleHud hud, VictoryInfo info, Action onContinue)
        {
            int slots = info.Reward.Slots.Count;
            bool tall = slots > 0 || info.UnlockSprite != null;
            float height = (tall ? 860f : 640f) + (info.Heroes.Count > 0 ? HeroRowHeight : 0f) + (info.NewTalents.Count > 0 ? TalentRowHeight : 0f);
            var box = Open(hud, "Crown", "VICTORY", Ui.GoldColor, info.Activity, height);
            float y = height / 2f - 330f;
            Ui.Label(Ui.Centered("Reward", box, new Vector2(0f, y), new Vector2(1000f, 60f)), info.Text, 44, TextAnchor.MiddleCenter, info.Reward.Exp > 0 ? RewardTile.ExpColor : Ui.GoldColor);
            if (info.Heroes.Count > 0)
            {
                y -= HeroRowHeight - 10f;
                HeroRow(hud, box, info, y);
                if (info.NewTalents.Count > 0) y -= TalentRowHeight;
            }
            if (tall) y -= 50f + TileSize / 2f;
            if (info.UnlockSprite != null) UnlockTile(box, info.UnlockSprite, y);
            for (int i = 0; i < slots; i++)
            {
                var tile = RewardTile.Create(box, info.Reward.Slots[i], new Vector2((i - (slots - 1) / 2f) * TileSize * 1.6f, y), TileSize);
                hud.StartCoroutine(Reveal(tile, FirstReveal + i * RevealGap));
            }
            if (!string.IsNullOrEmpty(info.Progress))
                Ui.Label(Ui.Centered("Progress", box, new Vector2(0f, -height / 2f + 208f), new Vector2(1000f, 50f)), info.Progress, 30, TextAnchor.MiddleCenter, Color.white);
            Ui.TextButton(box, "World map", new Vector2(0f, -height / 2f + 110f), new Vector2(480f, 120f), Ui.GoColor, () => onContinue());
        }

        static void HeroRow(BattleHud hud, RectTransform box, VictoryInfo info, float y)
        {
            var heroes = info.Heroes;
            for (int i = 0; i < heroes.Count; i++)
            {
                var gain = heroes[i];
                float x = (i - (heroes.Count - 1) / 2f) * 345f;
                var level = Ui.Label(Ui.Centered("Hero", box, new Vector2(x, y + 24f), new Vector2(330f, 40f)), $"{gain.Hero.displayName}   ·   Level {gain.Before.Level}", 28, TextAnchor.MiddleCenter, Color.white);
                var bar = LevelBar.Create(Ui.Centered("Level", box, new Vector2(x, y - 16f), new Vector2(310f, 34f)), gain.Before);
                hud.StartCoroutine(LevelBar.Grow(bar, level, gain));
                if (info.NewTalents.Contains(gain.Hero))
                    Ui.Label(Ui.Centered("Talent", box, new Vector2(x, y - 54f), new Vector2(340f, 34f)), "New talent: pick it in the Camp", 22, TextAnchor.MiddleCenter, Ui.GoldColor);
            }
        }

        static void UnlockTile(RectTransform box, string sprite, float y)
        {
            Ui.Icon(box, sprite, new Vector2(0f, y - 20f), TileSize * 1.25f);
            if (sprite != ActivityLook.UnlockSprite) ActivityLook.UnlockBadge(box, new Vector2(TileSize * 0.6f, y + TileSize * 0.45f), 70f);
        }

        static IEnumerator Reveal(RectTransform tile, float delay)
        {
            tile.localScale = Vector3.zero;
            yield return new WaitForSecondsRealtime(delay);
            if (tile == null) yield break;
            FeedbackHub.Ui(SfxId.Click);
            yield return Tweens.Pop(tile);
        }

        public static void ShowDefeat(BattleHud hud, string activity, string rating, Action onRetry, Action onMap)
        {
            var box = Open(hud, "Skull", "DEFEAT", DefeatColor, activity);
            Ui.Label(Ui.Centered("Rating", box, new Vector2(0f, -10f), new Vector2(1000f, 50f)), $"Threat: {rating}   ·   No rewards", 36, TextAnchor.MiddleCenter, Color.white);
            Ui.Label(Ui.Centered("Tip", box, new Vector2(0f, -70f), new Vector2(1000f, 44f)),
                "Try another party, or grow stronger in easier activities first", 28, TextAnchor.MiddleCenter, new Color(0.75f, 0.75f, 0.8f));
            Ui.TextButton(box, "Retry", new Vector2(-260f, -210f), new Vector2(440f, 120f), Ui.RiskColor, () => onRetry());
            Ui.TextButton(box, "World map", new Vector2(260f, -210f), new Vector2(440f, 120f), Ui.NeutralColor, () => onMap());
        }

        static RectTransform Open(BattleHud hud, string icon, string title, Color color, string activity, float height = 640f)
        {
            hud.SetHudVisible(false);
            var root = hud.OpenOverlay("ActivityResult").Content;
            var box = Ui.Centered("Box", root, Vector2.zero, new Vector2(1100f, height));
            Ui.Panel(box, Ui.PanelColor);
            float top = height / 2f;
            Ui.Icon(box, icon, new Vector2(0f, top - 80f), 130f);
            Ui.Label(Ui.Centered("Title", box, new Vector2(0f, top - 190f), new Vector2(1000f, 110f)), title, 86, TextAnchor.MiddleCenter, color);
            Ui.Label(Ui.Centered("Activity", box, new Vector2(0f, top - 260f), new Vector2(1000f, 50f)), activity, 36, TextAnchor.MiddleCenter, Color.white);
            return box;
        }
    }
}
