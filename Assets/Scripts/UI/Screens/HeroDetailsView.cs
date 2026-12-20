using System;
using System.Collections.Generic;
using System.Linq;
using Featherguard.Battle;
using Featherguard.Feedback;
using Featherguard.Meta;
using UnityEngine;

namespace Featherguard.UI
{
    public sealed class HeroDetailsView
    {
        const int PickerColumns = 3;

        static readonly Color PanelColor = new(0.09f, 0.08f, 0.1f, 1f);
        static readonly Color CellColor = new(0.14f, 0.13f, 0.16f, 1f);
        static readonly Color WornColor = new(0.32f, 0.27f, 0.14f, 1f);
        static readonly Color ButtonColor = new(0.16f, 0.17f, 0.22f, 1f);
        static readonly Color NameColor = new(1f, 0.8f, 0.42f);
        static readonly Color LabelColor = new(0.78f, 0.76f, 0.72f);
        static readonly Color MutedColor = new(0.6f, 0.6f, 0.62f);

        readonly RectTransform panel;
        readonly UnitDefinition hero;
        readonly bool inParty;
        readonly Armoury armoury;
        readonly HeroLevels levels;
        RectTransform body;

        HeroDetailsView(RectTransform panel, UnitDefinition hero, bool inParty, Armoury armoury, HeroLevels levels)
        {
            this.panel = panel;
            this.hero = hero;
            this.inParty = inParty;
            this.armoury = armoury;
            this.levels = levels;
        }

        public static void Build(RectTransform content, UnitDefinition hero, bool inParty, Armoury armoury, HeroLevels levels)
        {
            var panel = Ui.Centered("Panel", content, Vector2.zero, new Vector2(1240f, 800f));
            Ui.Panel(panel, PanelColor, true);
            new HeroDetailsView(panel, hero, inParty, armoury, levels).ShowHero();
        }

        void ShowHero()
        {
            Clear();
            Ui.Label(Ui.Rect("Name", body, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -32f), new Vector2(800f, 70f)), hero.displayName, 60, TextAnchor.MiddleLeft, NameColor);
            Ui.Label(Ui.Rect("Party", body, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-48f, -46f), new Vector2(300f, 44f)),
                inParty ? "In party" : "Resting", 32, TextAnchor.MiddleRight, inParty ? NameColor : LabelColor);
            ShowLevel();
            Line(1, "Attack", Name(hero.attack), Color.white);
            Line(2, "Support", Name(hero.support), Color.white);
            Line(3, "Rage", Name(hero.special), Color.white);
            Slot(EquipmentSlot.Weapon, -400f);
            Slot(EquipmentSlot.Artifact, -560f);
            Ui.Label(Ui.Rect("Close", body, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(900f, 36f)), "Tap outside to close", 26, TextAnchor.MiddleCenter, MutedColor);
        }

        void ShowLevel()
        {
            var progress = levels.Progress(hero);
            var bonuses = levels.Bonuses(hero);
            Line(0, "Level", progress.Level.ToString(), NameColor);
            LevelBar.Create(Ui.Rect("Exp", body, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(430f, -124f), new Vector2(400f, 44f)), progress);
            if (bonuses.Count > 0)
                Ui.Label(Ui.Rect("Bonuses", body, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-48f, -122f), new Vector2(330f, 48f)),
                    string.Join("\n", bonuses.Select(b => b.Summary)), 23, TextAnchor.MiddleRight, LabelColor);
        }

        void Slot(EquipmentSlot slot, float y)
        {
            var item = armoury.Worn(hero, slot);
            var row = Ui.Rect(slot.ToString(), body, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, y), new Vector2(1160f, 144f));
            Ui.Panel(row, CellColor);
            if (item != null) ItemTile.Create(row, item.name, 0, new Vector2(74f, 0f), 116f, new Vector2(0f, 0.5f));
            Ui.Label(Ui.Rect("Title", row, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(152f, -14f), new Vector2(700f, 40f)),
                item != null ? item.displayName : $"No {slot.ToString().ToLowerInvariant()}", 32, TextAnchor.MiddleLeft, item != null ? MaterialTile.RarityColor(item.rarity) : MutedColor);
            if (item != null)
                Ui.Wrapped(Ui.Rect("Text", row, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(152f, -56f), new Vector2(760f, 80f)), item.Text, 24, TextAnchor.UpperLeft, Color.white);
            Button(row, $"Change {slot}", "Change", new Vector2(1f, 0.5f), new Vector2(-20f, 0f), () => ShowPicker(slot));
        }

        void ShowPicker(EquipmentSlot slot)
        {
            Clear();
            Ui.Label(Ui.Rect("Title", body, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -32f), new Vector2(700f, 70f)), $"{hero.displayName}: {slot}", 44, TextAnchor.MiddleCenter, NameColor);
            Button(body, "Back", "Back", new Vector2(0f, 1f), new Vector2(28f, -28f), ShowHero);
            if (armoury.Worn(hero, slot) != null)
                Button(body, "Take off", "Take off", new Vector2(1f, 1f), new Vector2(-28f, -28f), () => armoury.Unequip(hero, slot), ShowHero);

            IReadOnlyList<EquipmentDefinition> options = armoury.Options(hero, slot);
            if (options.Count == 0)
                Ui.Wrapped(Ui.Centered("Empty", body, Vector2.zero, new Vector2(900f, 120f)), "Nothing that fits. Forge something in the Forge, or take it off another hero.", 32, TextAnchor.MiddleCenter, MutedColor);
            for (int i = 0; i < options.Count; i++)
                Option(options[i], new Vector2((i % PickerColumns - 1) * 390f, 170f - i / PickerColumns * 150f));
        }

        void Option(EquipmentDefinition item, Vector2 position)
        {
            var cell = Ui.Centered(item.name, body, position, new Vector2(380f, 140f));
            Ui.Button(cell, armoury.Worn(hero, item.slot) == item ? WornColor : CellColor, () =>
            {
                FeedbackHub.Ui(SfxId.Buff);
                armoury.Equip(hero, item);
                ShowHero();
            });
            ItemTile.Create(cell, item.name, armoury.Count(item), new Vector2(64f, 0f), 108f, new Vector2(0f, 0.5f));
            Ui.Wrapped(Ui.Rect("Name", cell, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(128f, -8f), new Vector2(244f, 30f)), item.displayName, 22, TextAnchor.MiddleLeft, MaterialTile.RarityColor(item.rarity));
            Ui.Wrapped(Ui.Rect("Text", cell, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(128f, -40f), new Vector2(244f, 94f)), item.Text, 17, TextAnchor.UpperLeft, Color.white);
        }

        void Clear()
        {
            if (body != null) UnityEngine.Object.Destroy(body.gameObject);
            body = Ui.Stretch("Body", panel);
        }

        void Line(int row, string title, string value, Color valueColor)
        {
            float y = -122f - row * 60f;
            Ui.Label(Ui.Rect(title, body, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, y), new Vector2(300f, 48f)), title, 34, TextAnchor.MiddleLeft, LabelColor);
            Ui.Label(Ui.Rect($"{title} Value", body, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(360f, y), new Vector2(690f, 48f)), value, 34, TextAnchor.MiddleLeft, valueColor);
        }

        static string Name(AbilityDefinition ability) => ability != null ? ability.displayName : "–";

        static void Button(RectTransform parent, string name, string label, Vector2 anchor, Vector2 position, params Action[] onClick)
        {
            var rect = Ui.Rect(name, parent, anchor, anchor, position, new Vector2(200f, 76f));
            Ui.Button(rect, ButtonColor, () =>
            {
                FeedbackHub.Ui(SfxId.Click);
                foreach (var action in onClick) action();
            });
            Ui.Label(Ui.Stretch("Label", rect), label, 32, TextAnchor.MiddleCenter, Color.white);
        }
    }
}
