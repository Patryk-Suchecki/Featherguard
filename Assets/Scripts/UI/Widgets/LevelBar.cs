using System.Collections;
using Featherguard.Feedback;
using Featherguard.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace Featherguard.UI
{
    public sealed class LevelBar
    {
        const float FillTime = 0.5f;

        static readonly Color FillColor = new(0.24f, 0.5f, 0.86f);

        readonly RectTransform fill;
        readonly Text label;

        LevelBar(RectTransform fill, Text label)
        {
            this.fill = fill;
            this.label = label;
        }

        public static LevelBar Create(RectTransform rect, LevelProgress progress)
        {
            Ui.Bar(rect, Vector2.zero, rect.sizeDelta, FillColor, out var fill);
            var bar = new LevelBar(fill, Ui.Label(Ui.Stretch("Exp", rect), "", Mathf.RoundToInt(rect.sizeDelta.y * 0.5f), TextAnchor.MiddleCenter, Color.white));
            bar.Show(progress);
            return bar;
        }

        public static IEnumerator Grow(LevelBar bar, Text level, LevelGain gain)
        {
            float from = gain.Before.Fraction;
            for (int l = gain.Before.Level; l <= gain.After.Level; l++)
            {
                float to = l == gain.After.Level ? gain.After.Fraction : 1f;
                for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / FillTime)
                {
                    if (bar.fill == null) yield break;
                    Ui.SetFill(bar.fill, Mathf.Lerp(from, to, t));
                    yield return null;
                }
                from = 0f;
                if (l == gain.After.Level) break;
                if (level == null) yield break;
                level.text = LevelUp(gain, l + 1);
                level.color = Ui.GoldColor;
                FeedbackHub.Ui(SfxId.Buff);
                yield return Tweens.Pop(level.rectTransform, from: 1.35f);
            }
            if (bar.fill != null) bar.Show(gain.After);
        }

        static string LevelUp(LevelGain gain, int level) => $"{gain.Hero.displayName}   ·   Level {level}!";

        void Show(LevelProgress progress)
        {
            Ui.SetFill(fill, progress.Fraction);
            label.text = progress.IsMax ? "Max level" : $"{progress.Exp} / {progress.Needed} EXP";
        }
    }
}
