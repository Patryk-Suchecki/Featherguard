using System.Collections.Generic;
using Featherguard.Battle;

namespace Featherguard.Meta
{
    public sealed class RewardDelivery
    {
        readonly Wallet wallet;
        readonly MaterialStorage storage;
        readonly Armoury armoury;
        readonly HeroExperience experience;
        readonly RecipeBook recipes;
        readonly HeroRoster roster;
        readonly StrongholdBuildings buildings;

        public RewardDelivery(Wallet wallet, MaterialStorage storage, Armoury armoury, HeroExperience experience, RecipeBook recipes, HeroRoster roster, StrongholdBuildings buildings)
        {
            this.wallet = wallet;
            this.storage = storage;
            this.armoury = armoury;
            this.experience = experience;
            this.recipes = recipes;
            this.roster = roster;
            this.buildings = buildings;
        }

        public void Give(FightReward reward, IEnumerable<UnitDefinition> fighters)
        {
            int exp = reward.Exp;
            foreach (var slot in reward.Slots)
            {
                switch (slot.Kind)
                {
                    case RewardKind.Gold: wallet.Add(slot.Count); break;
                    case RewardKind.Materials: storage.Add(slot.Material, slot.Count); break;
                    case RewardKind.ExpBoost: exp += slot.Count; break;
                    case RewardKind.Loot: armoury.Add(slot.Item, slot.Count); break;
                }
            }
            experience.Add(fighters, exp);
        }

        public void Unlock(ActivityDefinition activity)
        {
            switch (activity.unlock)
            {
                case UnlockKind.Schematic: recipes.Learn(activity.schematic); break;
                case UnlockKind.Hero: roster.Join(activity.hero); break;
                case UnlockKind.Building: buildings.Unlock(activity.building); break;
            }
        }
    }
}
