using UnityEngine;

namespace Featherguard.UI
{
    public sealed class LandCallout
    {
        const float Width = 376f;
        const float RibbonY = 44f;
        const float ButtonSize = 92f;
        const float ButtonStep = 112f;
        const float ButtonsY = -26f;
        const float ButtonBorder = 7f;
        const float StoryBorder = 10f;
        const float BadgeSize = 46f;
        const int EmptySize = 36;

        static readonly Color FillColor = new(0.08f, 0.085f, 0.11f, 1f);
        static readonly Color FrameColor = new(0.62f, 0.53f, 0.38f);
        static readonly Color StoryFrameColor = new(0.85f, 0.1f, 0.08f);

        public MapLand Land { get; }
        public RectTransform Root { get; }

        public LandCallout(RectTransform layer, MapLand land)
        {
            Land = land;
            Root = Ui.Rect(land.Name, layer, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Width, 0f));
            NameRibbon.Create(Root, new Vector2(0f, RibbonY), land.Name, (float)land.StoryWon / land.StoryTotal);

            for (int i = 0; i < land.Activities.Count; i++)
                ActivityButton(land.Activities[i], Spread(i, land.Activities.Count, ButtonStep));
            if (land.Activities.Count == 0)
                Ui.Title(Ui.Rect("Empty", Root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), new Vector2(0f, ButtonsY), new Vector2(Width, 50f)), "Not here...", EmptySize);
        }

        public void Place(Vector2 position) => Root.anchoredPosition = position;

        static float Spread(int index, int count, float step) => (index - (count - 1) / 2f) * step;

        void ActivityButton(MapActivity activity, float x)
        {
            var button = Ui.Rect(activity.Name, Root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), new Vector2(x, ButtonsY), Vector2.one * ButtonSize);
            Ui.Button(button, activity.Story ? StoryFrameColor : FrameColor, () => activity.Select());
            Ui.Panel(Ui.Stretch("Fill", button, activity.Story ? StoryBorder : ButtonBorder), FillColor);
            Ui.Icon(button, ActivityLook.TypeSprite(activity.Type), Vector2.zero, ButtonSize * 0.72f);
            if (activity.Unlock) ActivityLook.UnlockBadge(button, new Vector2(-4f, -4f), BadgeSize, Vector2.one);
        }
    }
}
