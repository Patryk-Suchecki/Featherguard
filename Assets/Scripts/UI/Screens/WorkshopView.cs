using System;
using System.Linq;
using Featherguard.Feedback;
using Featherguard.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace Featherguard.UI
{
    public sealed class WorkshopLook
    {
        public string Title;
        public string Action;
        public int Columns;
        public Vector2 Cell;
        public float Tile;
        public bool NameBeside;

        public static readonly WorkshopLook Hut = new() { Title = "Wise Woman's Hut", Action = "Brew", Columns = 5, Cell = new Vector2(156f, 196f), Tile = 118f };
        public static readonly WorkshopLook Forge = new() { Title = "Forge", Action = "Forge", Columns = 4, Cell = new Vector2(202f, 122f), Tile = 92f, NameBeside = true };
    }

    public sealed class WorkshopView
    {
        const float GridCentre = -358f;
        const float DetailsX = 430f;

        static readonly Color PanelColor = new(0.09f, 0.08f, 0.1f, 1f);
        static readonly Color CellColor = new(0.14f, 0.13f, 0.16f, 1f);
        static readonly Color SelectedColor = new(0.55f, 0.45f, 0.2f, 1f);
        static readonly Color LockedIconColor = new(0.1f, 0.1f, 0.12f, 1f);
        static readonly Color ButtonColor = new(0.16f, 0.17f, 0.22f, 1f);
        static readonly Color TextColor = new(0.9f, 0.86f, 0.78f);
        static readonly Color MutedColor = new(0.66f, 0.66f, 0.7f);
        static readonly Color ShortColor = new(1f, 0.45f, 0.38f);

        readonly RectTransform panel;
        readonly WorkshopLook look;
        readonly Workshop workshop;
        RectTransform body;
        RecipeDefinition selected;
        int count = 1;

        WorkshopView(RectTransform panel, WorkshopLook look, Workshop workshop)
        {
            this.panel = panel;
            this.look = look;
            this.workshop = workshop;
            selected = workshop.Recipes.FirstOrDefault();
        }

        public static void Build(RectTransform content, WorkshopLook look, Workshop workshop, Action onClose)
        {
            var panel = Ui.Centered(look.Title, content, Vector2.zero, new Vector2(1640f, 920f));
            Ui.Panel(panel, PanelColor, true);
            Ui.Label(Ui.Rect("Title", panel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(900f, 70f)),
                look.Title, 60, TextAnchor.MiddleCenter, Ui.GoldColor);
            var back = Ui.Rect("Back", panel, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -28f), new Vector2(200f, 76f));
            Ui.Button(back, ButtonColor, () => onClose());
            Ui.Label(Ui.Stretch("Label", back), "Back", 32, TextAnchor.MiddleCenter, Color.white);
            new WorkshopView(panel, look, workshop).Redraw();
        }

        void Redraw()
        {
            if (body != null) UnityEngine.Object.Destroy(body.gameObject);
            body = Ui.Stretch("Body", panel);
            var recipes = workshop.Recipes;
            int rows = (recipes.Count + look.Columns - 1) / look.Columns;
            float left = GridCentre - (look.Columns - 1) * look.Cell.x / 2f;
            float top = (rows - 1) * look.Cell.y / 2f - 50f;
            for (int i = 0; i < recipes.Count; i++)
                Cell(recipes[i], new Vector2(left + i % look.Columns * look.Cell.x, top - i / look.Columns * look.Cell.y));
            if (selected != null) Details(selected);
        }

        void Cell(RecipeDefinition recipe, Vector2 position)
        {
            bool known = workshop.Knows(recipe);
            var size = look.Cell - Vector2.one * 10f;
            var cell = Ui.Centered(recipe.name, body, position, size);
            Ui.Button(cell, recipe == selected ? SelectedColor : CellColor, () => Select(recipe));
            var tilePosition = look.NameBeside ? new Vector2(-size.x / 2f + look.Tile / 2f + 6f, 0f) : new Vector2(0f, 22f);
            var tile = ItemTile.Create(cell, recipe.product.name, workshop.Owned(recipe), tilePosition, look.Tile);
            if (!known) tile.GetComponentInChildren<Image>().color = LockedIconColor;
            var name = look.NameBeside
                ? Ui.Centered("Name", cell, new Vector2(look.Tile / 2f + 2f, 0f), new Vector2(size.x - look.Tile - 16f, size.y - 8f))
                : Ui.Centered("Name", cell, new Vector2(0f, -68f), new Vector2(size.x - 4f, 50f));
            Ui.Wrapped(name, known ? recipe.product.displayName : "Locked", look.NameBeside ? 17 : 20, TextAnchor.MiddleCenter, known ? TextColor : MutedColor);
        }

        void Details(RecipeDefinition recipe)
        {
            bool known = workshop.Knows(recipe);
            Text(known ? recipe.product.displayName : "Unknown recipe", 46, Ui.GoldColor, 300f, 60f);
            if (!known)
            {
                Text("Win its schematic fight on the world map to learn this recipe.", 30, MutedColor, 200f, 110f);
                return;
            }
            Text(recipe.product.Text, 28, Color.white, 216f, 104f);
            Text($"Owned: {workshop.Owned(recipe)}", 30, TextColor, 140f, 44f);

            for (int i = 0; i < recipe.ingredients.Length; i++)
            {
                var ingredient = recipe.ingredients[i];
                float y = 60f - i * 96f;
                MaterialTile.Create(body, ingredient.material, 0, new Vector2(DetailsX - 250f, y), 84f);
                int owned = workshop.Available(ingredient.material);
                int needed = ingredient.amount * count;
                Ui.Label(Ui.Centered("Ingredient", body, new Vector2(DetailsX + 60f, y), new Vector2(520f, 50f)),
                    $"{ingredient.material.displayName}   {owned} / {needed}", 30, TextAnchor.MiddleLeft, owned >= needed ? TextColor : ShortColor);
            }

            float row = -320f;
            Step("−", new Vector2(DetailsX - 260f, row), () => SetCount(count - 1));
            Ui.Label(Ui.Centered("Count", body, new Vector2(DetailsX - 170f, row), new Vector2(90f, 80f)), count.ToString(), 44, TextAnchor.MiddleCenter, Color.white);
            Step("+", new Vector2(DetailsX - 80f, row), () => SetCount(count + 1));
            var craft = Ui.Centered(look.Action, body, new Vector2(DetailsX + 190f, row), new Vector2(280f, 96f));
            Ui.Button(craft, Ui.GoColor, () => Craft(recipe)).interactable = workshop.CanCraft(recipe, count);
            Ui.Label(Ui.Stretch("Label", craft), look.Action, 42, TextAnchor.MiddleCenter, Color.white);
        }

        void Text(string text, int size, Color color, float y, float height) =>
            Ui.Wrapped(Ui.Centered("Text", body, new Vector2(DetailsX, y), new Vector2(680f, height)), text, size, TextAnchor.MiddleLeft, color);

        void Step(string label, Vector2 position, Action onClick)
        {
            var rect = Ui.Centered(label, body, position, new Vector2(84f, 84f));
            Ui.Button(rect, ButtonColor, () => onClick());
            Ui.Label(Ui.Stretch("Label", rect), label, 48, TextAnchor.MiddleCenter, Color.white);
        }

        void Select(RecipeDefinition recipe)
        {
            FeedbackHub.Ui(SfxId.Click);
            selected = recipe;
            count = 1;
            Redraw();
        }

        void SetCount(int value)
        {
            FeedbackHub.Ui(SfxId.Click);
            count = Mathf.Clamp(value, 1, workshop.MaxAtOnce);
            Redraw();
        }

        void Craft(RecipeDefinition recipe)
        {
            if (!workshop.Craft(recipe, count)) return;
            FeedbackHub.Ui(SfxId.Buff);
            count = 1;
            Redraw();
        }
    }
}
