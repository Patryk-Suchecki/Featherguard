using System;
using Featherguard.Feedback;
using Featherguard.Meta;
using UnityEngine;

namespace Featherguard.UI
{
    public sealed class StorageView
    {
        const int Columns = 8;
        const float Tile = 150f;
        const float CellWidth = 190f;
        const float CellHeight = 210f;

        static readonly Color PanelColor = new(0.09f, 0.08f, 0.1f, 1f);
        static readonly Color MutedColor = new(0.66f, 0.66f, 0.7f);
        static readonly Color ButtonColor = new(0.16f, 0.17f, 0.22f, 1f);
        static readonly Color OpenTabColor = new(0.55f, 0.45f, 0.2f, 1f);

        readonly RectTransform panel;
        readonly MaterialStorage materials;
        readonly Armoury armoury;
        RectTransform body;

        StorageView(RectTransform panel, MaterialStorage materials, Armoury armoury)
        {
            this.panel = panel;
            this.materials = materials;
            this.armoury = armoury;
        }

        public static void Build(RectTransform content, MaterialStorage materials, Armoury armoury, int gold, Action onClose)
        {
            var panel = Ui.Centered("Storage", content, Vector2.zero, new Vector2(1640f, 920f));
            Ui.Panel(panel, PanelColor, true);
            Ui.Label(Ui.Rect("Title", panel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(500f, 70f)),
                "Storage", 60, TextAnchor.MiddleCenter, Ui.GoldColor);
            var back = Ui.Rect("Back", panel, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -28f), new Vector2(200f, 76f));
            Ui.Button(back, ButtonColor, () => onClose());
            Ui.Label(Ui.Stretch("Label", back), "Back", 32, TextAnchor.MiddleCenter, Color.white);
            GoldLabel.Create(panel, gold, new Vector2(0f, 1f), new Vector2(252f, -32f));
            new StorageView(panel, materials, armoury).Show(equipment: false);
        }

        void Show(bool equipment)
        {
            if (body != null) UnityEngine.Object.Destroy(body.gameObject);
            body = Ui.Stretch("Body", panel);
            Tab("Materials", -274f, !equipment, () => Show(false));
            Tab("Equipment", -28f, equipment, () => Show(true));
            if (equipment) ShowEquipment();
            else ShowMaterials();
        }

        void Tab(string label, float x, bool open, Action onClick)
        {
            var tab = Ui.Rect(label, body, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(x, -28f), new Vector2(236f, 76f));
            Ui.Button(tab, open ? OpenTabColor : ButtonColor, () =>
            {
                FeedbackHub.Ui(SfxId.Click);
                onClick();
            });
            Ui.Label(Ui.Stretch("Label", tab), label, 30, TextAnchor.MiddleCenter, Color.white);
        }

        void ShowMaterials()
        {
            var owned = materials.Owned;
            if (owned.Count == 0) Empty("No materials yet. Winning fights fills the Storage.");
            for (int i = 0; i < owned.Count; i++)
                Cell(i, owned[i].Material.name, owned[i].Count, owned[i].Material.displayName, MaterialTile.RarityColor(owned[i].Material.rarity), "");
        }

        void ShowEquipment()
        {
            var owned = armoury.Owned;
            if (owned.Count == 0) Empty("No equipment yet. Forge weapons and artifacts in the Forge.");
            for (int i = 0; i < owned.Count; i++)
            {
                int worn = armoury.Wearers(owned[i]).Count;
                Cell(i, owned[i].name, armoury.Count(owned[i]), owned[i].displayName, MaterialTile.RarityColor(owned[i].rarity), worn > 0 ? $"worn: {worn}" : "");
            }
        }

        void Empty(string text) =>
            Ui.Wrapped(Ui.Centered("Empty", body, new Vector2(0f, -20f), new Vector2(1000f, 120f)), text, 34, TextAnchor.MiddleCenter, MutedColor);

        void Cell(int index, string sprite, int count, string name, Color color, string note)
        {
            var cell = new Vector2((index % Columns - (Columns - 1) / 2f) * CellWidth, 196f - index / Columns * CellHeight);
            ItemTile.Create(body, sprite, count, cell + new Vector2(0f, 18f), Tile);
            Ui.Label(Ui.Centered("Name", body, cell + new Vector2(0f, -76f), new Vector2(CellWidth, 30f)), name, 20, TextAnchor.MiddleCenter, color);
            if (note.Length > 0)
                Ui.Label(Ui.Centered("Note", body, cell + new Vector2(0f, -98f), new Vector2(CellWidth, 24f)), note, 18, TextAnchor.MiddleCenter, MutedColor);
        }
    }
}
