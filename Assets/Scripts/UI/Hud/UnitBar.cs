using Featherguard.Battle;
using Featherguard.Battle.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace Featherguard.UI
{
    public class UnitBar : MonoBehaviour
    {
        const float ThreatSize = 60f;

        static readonly Color EnemyFill = new(0.92f, 0.32f, 0.26f);
        static readonly Color HeroFill = new(0.35f, 0.85f, 0.4f);
        static readonly Color ChargeColor = new(1f, 0.72f, 0.2f);
        static readonly Color ThreatColor = new(0.85f, 0.12f, 0.1f);

        UnitView unit;
        Camera view;
        RectTransform rect;
        RectTransform fill;
        Text health;
        Text charge;
        RectTransform threat;
        Text threatTurns;
        RectTransform statusRow;
        VisualsLibrary<StatusDefinition, StatusVisuals> statusVisuals;
        CanvasGroup group;

        public static UnitBar Create(UnitView unit, RectTransform parent, Camera view, VisualsLibrary<StatusDefinition, StatusVisuals> statusVisuals)
        {
            var rect = Ui.Rect(unit.Definition.displayName, parent, Vector2.zero, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(220f, 110f));
            var bar = rect.gameObject.AddComponent<UnitBar>();
            bar.unit = unit;
            bar.view = view;
            bar.statusVisuals = statusVisuals;
            bar.rect = rect;
            bar.group = rect.gameObject.AddComponent<CanvasGroup>();
            bar.group.blocksRaycasts = false;

            var name = Ui.Rect("Name", rect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(220f, 30f));
            Ui.Label(name, unit.Definition.displayName, 26, TextAnchor.LowerCenter, Color.white);
            Ui.Bar(rect, Vector2.zero, new Vector2(160f, 30f), unit.Team == Team.Heroes ? HeroFill : EnemyFill, out bar.fill);
            var background = (RectTransform)bar.fill.parent;
            background.anchorMin = background.anchorMax = new Vector2(0.5f, 0f);
            background.pivot = new Vector2(0.5f, 0f);
            background.anchoredPosition = Vector2.zero;
            bar.health = Ui.Label(Ui.Stretch("Health", background), "", 22, TextAnchor.MiddleCenter, Color.white);
            bar.statusRow = Ui.Rect("Status", rect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 68f), new Vector2(220f, 52f));

            bar.charge = Ui.Label(Ui.Rect("Charge", rect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(340f, 34f)), "", 28, TextAnchor.LowerCenter, ChargeColor);
            bar.threat = Ui.Rect("Threat", rect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, Vector2.one * ThreatSize);
            Ui.Icon(bar.threat, "Circle", Vector2.zero, ThreatSize, ThreatColor);
            Ui.Icon(bar.threat, "Skull", Vector2.zero, ThreatSize * 0.74f);
            var badge = Ui.Rect("Turns", bar.threat, new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), new Vector2(-4f, 6f), Vector2.one * ThreatSize * 0.5f);
            Ui.Image(badge, Color.black).sprite = Ui.Sprite("Circle");
            bar.threatTurns = Ui.Label(Ui.Stretch("Label", badge), "", 24, TextAnchor.MiddleCenter, ChargeColor);
            bar.ShowThreat(0);

            unit.Changed += bar.Refresh;
            bar.Refresh();
            return bar;
        }

        public void ShowThreat(int strikesIn)
        {
            threat.gameObject.SetActive(strikesIn > 0);
            threatTurns.text = strikesIn.ToString();
        }

        void OnDestroy()
        {
            if (unit != null)
                unit.Changed -= Refresh;
        }

        void LateUpdate()
        {
            if (unit == null)
            {
                Destroy(gameObject);
                return;
            }
            rect.position = view.WorldToScreenPoint(unit.Top);
            group.alpha = unit.IsAlive ? 1f : 0f;
        }

        void Refresh()
        {
            Ui.SetFill(fill, unit.HealthFraction);
            health.text = $"{unit.Health}/{unit.MaxHealth}";
            StatusIconRow.Build(statusRow, unit.Statuses, statusVisuals, 50f, true);
            charge.text = unit.StrikesIn > 0 ? $"Strikes {(unit.AimedAt != null ? unit.AimedAt.Definition.displayName : "all")} in {unit.StrikesIn}" : "";
            float above = unit.Statuses.Count > 0 ? 124f : 64f;
            charge.rectTransform.anchoredPosition = new Vector2(0f, above);
            threat.anchoredPosition = new Vector2(0f, above);
        }
    }
}
