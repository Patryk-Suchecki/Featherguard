using System;
using System.Collections.Generic;
using System.Linq;
using Featherguard.Core;

namespace Featherguard.Meta
{
    public sealed class RewardTable
    {
        static readonly RewardKind[] Kinds = (RewardKind[])Enum.GetValues(typeof(RewardKind));

        readonly RewardConfig config;
        readonly MaterialConfig materials;
        readonly IReadOnlyList<EquipmentDefinition> loot;

        public RewardTable(RewardConfig config, MaterialConfig materials, IReadOnlyList<EquipmentDefinition> loot)
        {
            this.config = config;
            this.materials = materials;
            this.loot = loot;
        }

        public int Slots(ActivityDefinition activity) => activity.HasUnlock ? 0 : ByType(config.slotsByType, activity.type);

        public int Exp(ActivityDefinition activity, bool story, float daringMultiplier) =>
            activity.HasUnlock ? 0 : Round(SideExp(activity) * (story ? config.storyExp : 1f) * daringMultiplier);

        public FightReward Roll(ActivityDefinition activity, bool story, float daringMultiplier, IRandomSource random)
        {
            if (activity.HasUnlock) return FightReward.None;
            var slots = new List<RewardSlot>();
            for (int i = Slots(activity); i > 0; i--)
            {
                var kinds = Kinds.Where(k => CanHold(k, activity, slots)).ToList();
                if (kinds.Count == 0) break;
                slots.Add(Fill(WeightedRandom.Pick(kinds, k => Weight(k, daringMultiplier), random), activity, daringMultiplier, random));
            }
            return new FightReward(Exp(activity, story, daringMultiplier), slots);
        }

        bool CanHold(RewardKind kind, ActivityDefinition activity, IReadOnlyList<RewardSlot> filled) => kind switch
        {
            RewardKind.ExpBoost => filled.All(s => s.Kind != kind),
            RewardKind.Loot => filled.All(s => s.Kind != kind) && LootOf(activity).Count > 0,
            RewardKind.Materials => MaterialRewards.CanDrop(activity, materials),
            _ => true,
        };

        float Weight(RewardKind kind, float daringMultiplier) => kind switch
        {
            RewardKind.Gold => config.goldWeight,
            RewardKind.Materials => config.materialsWeight,
            RewardKind.ExpBoost => config.expBoostWeight,
            _ => config.lootWeight * daringMultiplier,
        };

        RewardSlot Fill(RewardKind kind, ActivityDefinition activity, float daringMultiplier, IRandomSource random)
        {
            switch (kind)
            {
                case RewardKind.Materials:
                    var stack = MaterialRewards.Roll(activity, daringMultiplier, materials, random);
                    return RewardSlot.Materials(stack.Material, stack.Count);
                case RewardKind.ExpBoost:
                    return RewardSlot.ExpBoost(Round(SideExp(activity) * config.expBoost * daringMultiplier));
                case RewardKind.Loot:
                    return RewardSlot.Loot(WeightedRandom.Pick(LootOf(activity), LootWeight, random));
                default:
                    return RewardSlot.Gold(Round((config.gold + config.goldPerThreat * (activity.threat - 1)) * daringMultiplier));
            }
        }

        IReadOnlyList<EquipmentDefinition> LootOf(ActivityDefinition activity)
        {
            bool rarest = activity.type is ActivityType.EliteFight or ActivityType.BossFight;
            return loot.Where(i => LootWeight(i) > 0f && (rarest || i.rarity <= config.rarestOrdinaryLoot)).ToList();
        }

        float LootWeight(EquipmentDefinition item)
        {
            int rarity = (int)item.rarity;
            return rarity < config.lootByRarity.Length ? config.lootByRarity[rarity] / loot.Count(i => i.rarity == item.rarity) : 0f;
        }

        float SideExp(ActivityDefinition activity) => ByType(config.expByType, activity.type) * (1f + config.expPerThreat * (activity.threat - 1));

        static int ByType(IReadOnlyList<int> values, ActivityType type) => (int)type < values.Count ? values[(int)type] : 1;

        static int Round(float amount) => (int)Math.Round(amount, MidpointRounding.AwayFromZero);
    }
}
