using System;
using System.Collections.Generic;
using System.Linq;
using Featherguard.Core;

namespace Featherguard.Meta
{
    public static class MaterialRewards
    {
        public static bool CanDrop(ActivityDefinition activity, MaterialConfig config) => config.materials.Any(m => m != null && m.land == activity.land);

        public static MaterialStack Roll(ActivityDefinition activity, float daringMultiplier, MaterialConfig config, IRandomSource random)
        {
            var material = Universal(MaterialRarity.Legendary, config.legendaryChance * daringMultiplier, config, random)
                ?? Universal(MaterialRarity.Epic, config.epicChance * daringMultiplier, config, random)
                ?? OfLand(activity, config, random);
            return new MaterialStack(material, (int)Math.Round(Amount(material.rarity, config) * daringMultiplier, MidpointRounding.AwayFromZero));
        }

        public static float Weight(MaterialRarity rarity, int threat, MaterialConfig config)
        {
            int above = Math.Max(0, threat - 1);
            return rarity switch
            {
                MaterialRarity.Common => config.commonWeight,
                MaterialRarity.Uncommon => config.uncommonWeight + config.uncommonPerThreat * above,
                MaterialRarity.Rare => config.rareWeight + config.rarePerThreat * above,
                _ => 0f,
            };
        }

        static int Amount(MaterialRarity rarity, MaterialConfig config)
        {
            int index = (int)rarity;
            return index < config.amountByRarity.Length ? config.amountByRarity[index] : 1;
        }

        static MaterialDefinition OfLand(ActivityDefinition activity, MaterialConfig config, IRandomSource random)
        {
            var own = config.materials.Where(m => m != null && m.land == activity.land).ToList();
            var rarities = own.Select(m => m.rarity).Distinct().OrderBy(r => r).ToList();
            var rarity = WeightedRandom.Pick(rarities, r => Weight(r, activity.threat, config), random);
            return WeightedRandom.PickUniform(own.Where(m => m.rarity == rarity).ToList(), random);
        }

        static MaterialDefinition Universal(MaterialRarity rarity, float chance, MaterialConfig config, IRandomSource random)
        {
            if (random.Value >= chance) return null;
            var options = config.materials.Where(m => m != null && m.land == null && m.rarity == rarity).ToList();
            return options.Count > 0 ? WeightedRandom.PickUniform(options, random) : null;
        }
    }
}
