using Featherguard.Meta;
using UnityEngine;

namespace Featherguard.UI
{
    public static class RewardTile
    {
        public static readonly Color ExpColor = new(0.5f, 0.76f, 1f);

        static readonly Color CellColor = new(0.14f, 0.13f, 0.16f, 1f);
        static readonly Color HiddenColor = new(0.6f, 0.58f, 0.54f);

        public static RectTransform Create(RectTransform parent, RewardSlot slot, Vector2 position, float size)
        {
            var cell = Cell(parent, position, size);
            Ui.Icon(cell, Sprite(slot), Vector2.zero, size * 0.8f);
            Ui.Wrapped(Ui.Rect("Text", cell, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(size * 1.5f, 60f)),
                Text(slot), 26, TextAnchor.UpperCenter, TextColor(slot));
            return cell;
        }

        public static void Hidden(RectTransform parent, Vector2 position, float size, Vector2 anchor) =>
            Ui.Label(Ui.Stretch("Label", Cell(parent, position, size, anchor)), "?", Mathf.RoundToInt(size * 0.55f), TextAnchor.MiddleCenter, HiddenColor);

        static RectTransform Cell(RectTransform parent, Vector2 position, float size, Vector2? anchor = null)
        {
            var cell = Ui.Rect("Slot", parent, anchor ?? new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, Vector2.one * size);
            Ui.Panel(cell, CellColor);
            return cell;
        }

        static string Sprite(RewardSlot slot) => slot.Kind switch
        {
            RewardKind.Gold => "Coin",
            RewardKind.Materials => slot.Material.name,
            RewardKind.ExpBoost => "ExpBoost",
            _ => slot.Item.name,
        };

        static string Text(RewardSlot slot) => slot.Kind switch
        {
            RewardKind.Gold => $"{slot.Count} gold",
            RewardKind.Materials => $"{slot.Count} × {slot.Material.displayName}",
            RewardKind.ExpBoost => $"+{slot.Count} EXP",
            _ => slot.Item.displayName,
        };

        static Color TextColor(RewardSlot slot) => slot.Kind switch
        {
            RewardKind.Gold => Ui.GoldColor,
            RewardKind.Materials => MaterialTile.RarityColor(slot.Material.rarity),
            RewardKind.ExpBoost => ExpColor,
            _ => MaterialTile.RarityColor(slot.Item.rarity),
        };
    }
}
