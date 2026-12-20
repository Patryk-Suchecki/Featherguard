using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Featherguard.UI
{
    public sealed class DebugAction
    {
        public readonly string Label;
        public readonly Action Run;
        public readonly bool Confirm;
        public readonly bool KeepOpen;
        public readonly Sprite Icon;
        public readonly IReadOnlyList<DebugAction> Children;
        public readonly IReadOnlyList<int> Amounts;
        public readonly Action<int> RunAmount;
        readonly Func<bool> available;

        public DebugAction(string label, Action run, bool confirm = false, Func<bool> available = null, bool keepOpen = false, Sprite icon = null)
        {
            Label = label;
            Run = run;
            Confirm = confirm;
            KeepOpen = keepOpen;
            Icon = icon;
            this.available = available;
        }

        public DebugAction(string label, IReadOnlyList<DebugAction> children)
        {
            Label = label;
            Children = children;
        }

        public DebugAction(string label, IReadOnlyList<int> amounts, Action<int> runAmount, Sprite icon = null, Func<bool> available = null)
        {
            Label = label;
            Amounts = amounts;
            RunAmount = runAmount;
            this.available = available;
            KeepOpen = true;
            Icon = icon;
        }

        public bool IsAvailable => available == null || available();
    }

    public sealed class DebugSection
    {
        public readonly string Title;
        public readonly IReadOnlyList<DebugAction> Actions;

        public DebugSection(string title, params DebugAction[] actions)
        {
            Title = title;
            Actions = actions;
        }
    }

    public class DebugMenu : MonoBehaviour
    {
        const int SortingOrder = 1000;
        const float IconSize = 30f;
        const float RowHeight = 84f;
        const float GridRowHeight = 64f;
        const float RowGap = 12f;
        const int GridFrom = 9;
        const float ColumnWidth = 370f;
        const float ColumnGap = 20f;
        const float HeaderHeight = 44f;

        static readonly Color IconColor = new(1f, 1f, 1f, 0.12f);
        static readonly Color IconTextColor = new(1f, 1f, 1f, 0.35f);
        static readonly Color PanelColor = new(0.04f, 0.04f, 0.06f, 0.95f);
        static readonly Color ButtonColor = new(0.16f, 0.17f, 0.22f, 1f);
        static readonly Color ConfirmColor = new(0.62f, 0.18f, 0.14f, 1f);
        static readonly Color TextColor = new(0.9f, 0.86f, 0.78f);
        static readonly Color UnavailableColor = new(0.5f, 0.5f, 0.55f);
        static readonly Color HeaderColor = new(0.95f, 0.75f, 0.35f);
        static readonly Color StatusColor = new(0.6f, 0.86f, 0.5f);
        static readonly Color RowColor = new(0.1f, 0.11f, 0.15f, 1f);

        readonly List<(DebugAction Action, Button Button, Text Label)> rows = new();
        readonly DebugAction back = new("< Back", (Action)null);
        IReadOnlyList<DebugSection>[] columns;
        RectTransform safe;
        GameObject panel;
        Text status;
        DebugAction pending;

        public static DebugMenu Create(params IReadOnlyList<DebugSection>[] columns)
        {
            var root = ScreenCanvas.Create("Debug Menu");
            root.GetComponent<Canvas>().sortingOrder = SortingOrder;
            if (Application.isPlaying) DontDestroyOnLoad(root.gameObject);
            var menu = root.gameObject.AddComponent<DebugMenu>();
            menu.Build(root, columns);
            return menu;
        }

        void Build(RectTransform root, IReadOnlyList<DebugSection>[] columns)
        {
            this.columns = columns;
            safe = SafeArea.Create(root);
            var icon = Ui.Rect("Debug", safe, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(2f, -2f), Vector2.one * IconSize);
            Ui.Sliced(icon, "RoundRect", IconColor, raycast: true);
            icon.gameObject.AddComponent<Button>().onClick.AddListener(Toggle);
            Ui.Label(Ui.Stretch("Label", icon), "dbg", 12, TextAnchor.MiddleCenter, IconTextColor);
        }

        void Toggle()
        {
            if (panel != null) Close();
            else OpenRoot();
        }

        void Close()
        {
            if (panel != null) Destroy(panel);
            panel = null;
            pending = null;
            rows.Clear();
        }

        void OpenRoot()
        {
            Close();
            float HeightOf(IEnumerable<DebugSection> sections) => sections.Sum(s => HeaderHeight + s.Actions.Count * (GridRowHeight + RowGap));
            float width = 40f + columns.Length * ColumnWidth + (columns.Length - 1) * ColumnGap;
            var rect = OpenPanel("Debug", width, columns.Max(HeightOf));
            for (int i = 0; i < columns.Length; i++)
            {
                float x = -width / 2f + 20f + ColumnWidth / 2f + i * (ColumnWidth + ColumnGap);
                float y = -100f;
                foreach (var section in columns[i])
                {
                    Ui.Label(Ui.Rect($"{section.Title} Header", rect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(x, y), new Vector2(ColumnWidth, HeaderHeight)),
                        section.Title, 26, TextAnchor.MiddleLeft, HeaderColor);
                    y -= HeaderHeight;
                    foreach (var action in section.Actions)
                    {
                        Row(rect, action, x, y, ColumnWidth, GridRowHeight);
                        y -= GridRowHeight + RowGap;
                    }
                }
            }
            Refresh();
        }

        void OpenGroup(DebugAction group)
        {
            Close();
            var actions = group.Children;
            bool grid = actions.Count >= GridFrom;
            int lineLength = grid ? 2 : 1;
            float rowHeight = grid ? GridRowHeight : RowHeight;
            float width = grid ? (actions.Any(a => a.Amounts != null) ? 1080f : 780f) : 560f;
            int lines = (actions.Count + lineLength - 1) / lineLength + 1;
            var rect = OpenPanel(group.Label, width, lines * (rowHeight + RowGap));

            float y = -100f;
            float inner = width - 40f;
            Row(rect, back, 0f, y, inner, rowHeight);
            y -= rowHeight + RowGap;
            float cell = (inner - (lineLength - 1) * RowGap) / lineLength;
            for (int i = 0; i < actions.Count; i++)
            {
                float x = -inner / 2f + cell / 2f + i % lineLength * (cell + RowGap);
                Row(rect, actions[i], x, y - i / lineLength * (rowHeight + RowGap), cell, rowHeight);
            }
            Refresh();
        }

        RectTransform OpenPanel(string title, float width, float contentHeight)
        {
            var rect = Ui.Rect("Panel", safe, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(IconSize + 10f, -2f), new Vector2(width, 112f + contentHeight));
            Ui.Panel(rect, PanelColor, raycast: true);
            Ui.Label(Ui.Rect("Title", rect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(width - 40f, 50f)),
                title, 36, TextAnchor.MiddleCenter, TextColor);
            status = Ui.Label(Ui.Rect("Status", rect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(width - 40f, 30f)),
                "", 22, TextAnchor.MiddleCenter, StatusColor);
            panel = rect.gameObject;
            return rect;
        }

        void Row(RectTransform parent, DebugAction action, float x, float y, float width, float height)
        {
            var rect = Ui.Rect(action.Label, parent, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(x, y), new Vector2(width, height));
            var button = action.Amounts == null ? Ui.Button(rect, ButtonColor, () => Press(action)) : null;
            if (button == null) Ui.Panel(rect, RowColor);
            var label = Ui.Label(Ui.Stretch("Label", rect), action.Children != null ? $"{action.Label} >" : action.Label,
                height < RowHeight ? 24 : 30, action.Icon != null ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter, TextColor);
            if (action.Icon != null)
            {
                var icon = Ui.Image(Ui.Rect("Icon", rect, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(6f, 0f), Vector2.one * (height - 8f)), Color.white);
                icon.sprite = action.Icon;
                icon.preserveAspect = true;
                label.rectTransform.offsetMin = new Vector2(height + 6f, 0f);
            }
            if (button == null)
            {
                AmountButtons(rect, action, height, label);
                return;
            }
            rows.Add((action, button, label));
        }

        void AmountButtons(RectTransform row, DebugAction action, float height, Text label)
        {
            const float width = 68f;
            const float gap = 6f;
            int count = action.Amounts.Count;
            for (int i = 0; i < count; i++)
            {
                int amount = action.Amounts[i];
                var rect = Ui.Rect($"x{amount}", row, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-gap - (count - 1 - i) * (width + gap), 0f), new Vector2(width, height - 12f));
                var button = Ui.Button(rect, ButtonColor, () => PressAmount(action, amount));
                rows.Add((action, button, Ui.Label(Ui.Stretch("Label", rect), $"x{amount}", 22, TextAnchor.MiddleCenter, TextColor)));
            }
            label.rectTransform.offsetMax = new Vector2(-(count * (width + gap) + gap), 0f);
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 16;
            label.resizeTextMaxSize = label.fontSize;
        }

        void PressAmount(DebugAction action, int amount)
        {
            Disarm();
            status.text = $"Done: +{amount} {action.Label}";
            action.RunAmount(amount);
            Refresh();
        }

        void Refresh()
        {
            foreach (var row in rows)
            {
                bool available = row.Action.IsAvailable;
                row.Button.interactable = available;
                row.Label.color = available ? TextColor : UnavailableColor;
            }
        }

        void Press(DebugAction action)
        {
            if (action == back)
            {
                OpenRoot();
                return;
            }
            if (!action.IsAvailable) return;
            if (action.Children != null)
            {
                OpenGroup(action);
                return;
            }
            if (action.Confirm && pending != action)
            {
                Disarm();
                pending = action;
                Show(action, $"Tap again: {action.Label}", ConfirmColor);
                return;
            }
            Disarm();
            if (action.KeepOpen) status.text = $"Done: {action.Label}";
            else Close();
            action.Run();
            if (action.KeepOpen) Refresh();
        }

        void Disarm()
        {
            if (pending != null) Show(pending, pending.Label, ButtonColor);
            pending = null;
        }

        void Show(DebugAction action, string text, Color color)
        {
            foreach (var row in rows)
            {
                if (row.Action != action) continue;
                row.Label.text = text;
                row.Button.image.color = color;
            }
        }
    }
}
