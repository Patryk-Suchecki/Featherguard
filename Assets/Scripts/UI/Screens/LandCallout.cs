using UnityEngine;

namespace Featherguard.UI
{
    public sealed class LandCallout
    {
        const float LineLength = 344f;
        const float LineWidth = 5f;
        const float NameHeight = 84f;
        const float StarSize = 60f;
        const float StarStep = 72f;
        const float NameY = 8f;
        const float StarsY = 126f;
        const float ButtonSize = 92f;
        const float ButtonStep = 112f;
        const float ButtonsY = -20f;
        const float ButtonBorder = 7f;
        const float BadgeSize = 46f;
        const int NameSize = 66;
        const int EmptySize = 38;

        static readonly Color FillColor = new(0.08f, 0.085f, 0.11f, 1f);
        static readonly Color FrameColor = new(0.62f, 0.53f, 0.38f);

        readonly RectTransform leader;

        public MapLand Land { get; }
        public RectTransform Root { get; }

        public LandCallout(RectTransform layer, MapLand land)
        {
            Land = land;
            Root = Ui.Rect(land.Name, layer, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(LineLength, LineWidth));
            Ui.Image(Root, Color.white);
            leader = Ui.Rect("Leader", Root, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(0f, LineWidth));
            Ui.Image(leader, Color.white);
            Ui.Title(Ui.Rect("Name", Root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), new Vector2(0f, NameY), new Vector2(LineLength, NameHeight)), land.Name, NameSize);

            for (int i = 0; i < land.StoryWon; i++)
                Ui.Icon(Root, "Star", new Vector2(Spread(i, land.StoryWon, StarStep), StarsY), StarSize);
            for (int i = 0; i < land.Activities.Count; i++)
                ActivityButton(land.Activities[i], Spread(i, land.Activities.Count, ButtonStep));
            if (land.Activities.Count == 0)
                Ui.Title(Ui.Rect("Empty", Root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), new Vector2(0f, ButtonsY), new Vector2(LineLength, 50f)), "Not here...", EmptySize);
        }

        public void Place(Vector2 line, Vector2 target)
        {
            Root.anchoredPosition = line;
            var corner = new Vector2(Mathf.Sign(target.x - line.x) * (LineLength - LineWidth) / 2f, 0f);
            var reach = target - line - corner;
            leader.anchoredPosition = corner;
            leader.sizeDelta = new Vector2(reach.magnitude, LineWidth);
            leader.localRotation = Quaternion.FromToRotation(Vector3.right, reach);
        }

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
