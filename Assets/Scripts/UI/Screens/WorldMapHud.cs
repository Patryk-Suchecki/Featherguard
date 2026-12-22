using System;
using System.Collections.Generic;
using Featherguard.Meta;
using UnityEngine;

namespace Featherguard.UI
{
    public sealed class MapLand
    {
        public string Name;
        public bool Open;
        public int StoryWon;
        public Transform LabelAnchor;
        public Transform PointerAnchor;
        public IReadOnlyList<MapActivity> Activities;
    }

    public sealed class MapActivity
    {
        public string Name;
        public ActivityType Type;
        public bool Story;
        public bool Unlock;
        public Action Select;
    }

    public class WorldMapHud : MonoBehaviour
    {
        const float PopTime = 0.2f;
        const float PopFrom = 0.9f;
        const int CampSize = 68;

        static readonly Vector2 CampArea = new(300f, 120f);

        readonly List<LandCallout> callouts = new();
        Camera sceneCamera;
        Transform campAnchor;
        RectTransform camp;
        Canvas canvas;

        public void Init(Camera camera, IReadOnlyList<MapLand> lands, string campName, Transform campAnchor, Action onCamp)
        {
            sceneCamera = camera;
            this.campAnchor = campAnchor;
            var root = ScreenCanvas.Create("WorldMapHUD");
            canvas = root.GetComponent<Canvas>();

            var layer = Ui.Stretch("Lands", root);
            foreach (var land in lands)
                callouts.Add(land.Open ? new LandCallout(layer, land) : null);

            camp = Ui.Rect(campName, layer, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, CampArea);
            Ui.Button(camp, Color.clear, () => onCamp());
            Ui.Title(Ui.Stretch("Name", camp), campName, CampSize);
            LateUpdate();
        }

        public void SetVisible(bool visible) => canvas.enabled = visible;

        public void Point(int land)
        {
            if (callouts[land] != null) StartCoroutine(Tweens.Pop(callouts[land].Root, PopTime, PopFrom));
        }

        void LateUpdate()
        {
            if (sceneCamera == null) return;
            camp.anchoredPosition = OnCanvas(campAnchor);
            foreach (var callout in callouts)
                callout?.Place(OnCanvas(callout.Land.LabelAnchor), OnCanvas(callout.Land.PointerAnchor));
        }

        Vector2 OnCanvas(Transform anchor) => (Vector2)sceneCamera.WorldToScreenPoint(anchor.position) / canvas.scaleFactor;
    }
}
