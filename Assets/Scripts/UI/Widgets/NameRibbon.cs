using UnityEngine;
using UnityEngine.UI;

namespace Featherguard.UI
{
    public static class NameRibbon
    {
        const int LastStage = 5;
        const float Height = 180f;
        const float ShortWidth = 490f;
        const float LongWidth = 600f;
        const float ShortNameWidth = 270f;
        const float NameY = 2f;
        const int NameSize = 52;
        const float InkWeight = 0.7f;

        static readonly Color InkColor = new(0.05f, 0.03f, 0.02f);

        public static void Create(RectTransform parent, Vector2 position, string name, float damage)
        {
            int stage = Stage(damage);
            var ribbon = Ui.Centered("Ribbon", parent, position, new Vector2(ShortWidth, Height));
            var image = Ui.Image(ribbon, Color.white);
            var label = Ui.Title(Ui.Centered("Name", ribbon, new Vector2(0f, NameY), new Vector2(ShortWidth, Height)), name, NameSize);
            label.color = InkColor;
            var outline = label.GetComponent<Outline>();
            outline.effectColor = InkColor;
            outline.effectDistance = Vector2.one * InkWeight;

            bool isLong = label.preferredWidth > ShortNameWidth;
            image.sprite = Ui.Sprite((isLong ? "RibbonLong" : "Ribbon") + stage);
            if (isLong) ribbon.sizeDelta = new Vector2(LongWidth, Height);
        }

        static int Stage(float damage) => Mathf.RoundToInt(Mathf.Clamp01(damage) * LastStage);
    }
}
