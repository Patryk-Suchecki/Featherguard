using UnityEngine;

namespace Featherguard.UI
{
    public sealed class LandCallout
    {
        const float LineLength = 376f;
        const float NameHeight = 84f;
        const float NameY = 12f;
        const float ButtonSize = 92f;
        const float ButtonStep = 112f;
        const float ButtonsY = -26f;
        const float ButtonBorder = 7f;
        const float BadgeSize = 46f;
        const int NameSize = 60;
        const int EmptySize = 36;

        static readonly Vector2 Tail = new(-90f, -92f);
        static readonly Color FillColor = new(0.08f, 0.085f, 0.11f, 1f);
        static readonly Color FrameColor = new(0.62f, 0.53f, 0.38f);

        public MapLand Land { get; }
        public RectTransform Root { get; }

        public LandCallout(RectTransform layer, MapLand land)
        {
            Land = land;
            Root = Ui.Rect(land.Name, layer, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(LineLength, 0f));
            var corner = new Vector2(-LineLength / 2f, 0f);
            ProgressLine.Create(Root, corner + Tail, corner, new Vector2(LineLength / 2f, 0f), (float)land.StoryWon / land.StoryTotal);
            Ui.Title(Ui.Rect("Name", Root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), new Vector2(0f, NameY), new Vector2(LineLength, NameHeight)), land.Name, NameSize);

            for (int i = 0; i < land.Activities.Count; i++)
                ActivityButton(land.Activities[i], Spread(i, land.Activities.Count, ButtonStep));
            if (land.Activities.Count == 0)
                Ui.Title(Ui.Rect("Empty", Root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), new Vector2(0f, ButtonsY), new Vector2(LineLength, 50f)), "Not here...", EmptySize);
        }

        public void Place(Vector2 position) => Root.anchoredPosition = position;

        static float Spread(int index, int count, float step) => (index - (count - 1) / 2f) * step;

        void ActivityButton(MapActivity activity, float x)
        {
            var button = Ui.Rect(activity.Name, Root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), new Vector2(x, ButtonsY), Vector2.one * ButtonSize);
            Ui.Button(button, FrameColor, () => activity.Select());
            Ui.Panel(Ui.Stretch("Fill", button, ButtonBorder), FillColor);
            Ui.Icon(button, ActivityLook.TypeSprite(activity.Type), Vector2.zero, ButtonSize * 0.72f);
            if (activity.Story) Ui.Icon(button, ActivityLook.StorySprite, new Vector2(4f, -4f), BadgeSize, anchor: new Vector2(0f, 1f));
            if (activity.Unlock) ActivityLook.UnlockBadge(button, new Vector2(-4f, -4f), BadgeSize, Vector2.one);
        }
    }
}
