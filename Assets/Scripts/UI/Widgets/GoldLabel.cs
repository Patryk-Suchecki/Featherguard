using UnityEngine;

namespace Featherguard.UI
{
    public static class GoldLabel
    {
        static readonly Color PanelColor = new(0.05f, 0.05f, 0.08f, 0.8f);

        public static void Create(RectTransform parent, int gold, Vector2 anchor, Vector2 position)
        {
            var panel = Ui.Rect("Gold", parent, anchor, anchor, position, new Vector2(230f, 68f));
            Ui.Panel(panel, PanelColor);
            Ui.Icon(panel, "Coin", new Vector2(42f, 0f), 48f, anchor: new Vector2(0f, 0.5f));
            var label = Ui.Stretch("Amount", panel);
            label.offsetMin = new Vector2(80f, 0f);
            Ui.Label(label, gold.ToString(), 34, TextAnchor.MiddleLeft, Ui.GoldColor);
        }
    }
}
