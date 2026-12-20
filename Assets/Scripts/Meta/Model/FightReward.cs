using System;
using System.Collections.Generic;

namespace Featherguard.Meta
{
    public enum RewardKind { Gold, Materials, ExpBoost, Loot }

    public readonly struct RewardSlot
    {
        public readonly RewardKind Kind;
        public readonly int Count;
        public readonly MaterialDefinition Material;
        public readonly EquipmentDefinition Item;

        RewardSlot(RewardKind kind, int count, MaterialDefinition material = null, EquipmentDefinition item = null)
        {
            Kind = kind;
            Count = count;
            Material = material;
            Item = item;
        }

        public static RewardSlot Gold(int amount) => new(RewardKind.Gold, amount);
        public static RewardSlot ExpBoost(int exp) => new(RewardKind.ExpBoost, exp);
        public static RewardSlot Materials(MaterialDefinition material, int count) => new(RewardKind.Materials, count, material: material);
        public static RewardSlot Loot(EquipmentDefinition item) => new(RewardKind.Loot, 1, item: item);
    }

    public sealed class FightReward
    {
        public static readonly FightReward None = new(0, Array.Empty<RewardSlot>());

        public int Exp { get; }
        public IReadOnlyList<RewardSlot> Slots { get; }

        public FightReward(int exp, IReadOnlyList<RewardSlot> slots)
        {
            Exp = exp;
            Slots = slots;
        }
    }
}
