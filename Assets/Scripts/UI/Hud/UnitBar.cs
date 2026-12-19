using Featherguard.Battle;
using Featherguard.Battle.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace Featherguard.UI
{
    public class UnitBar : MonoBehaviour
    {
        static readonly Color EnemyFill = new(0.92f, 0.32f, 0.26f);
        static readonly Color HeroFill = new(0.35f, 0.85f, 0.4f);
        static readonly Color ChargeColor = new(1f, 0.72f, 0.2f);

        UnitView unit;
        Camera view;
        RectTransform rect;
        RectTransform fill;
        Text health;
        Text charge;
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

            bar.charge = Ui.Label(Ui.Rect("Charge", rect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(260f, 34f)), "", 28, TextAnchor.LowerCenter, ChargeColor);

            unit.Changed += bar.Refresh;
            bar.Refresh();
            return bar;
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
            charge.text = unit.StrikesIn > 0 ? $"Strikes in {unit.StrikesIn}" : "";
            charge.rectTransform.anchoredPosition = new Vector2(0f, unit.Statuses.Count > 0 ? 124f : 64f);
        }
    }
}
