using System.IO;
using Featherguard.Core;
using Featherguard.Meta;
using UnityEngine;

namespace Featherguard.Game
{
    public static class SavedGame
    {
        static MetaProgression meta;

        public static MetaProgression Meta(GameConfig config) =>
            meta ??= new MetaProgression(config.meta, Store(config));

        public static HeroRoster Roster(GameConfig config) => Meta(config).CreateRoster(config.heroes, config.startingHeroes, config.campSeats);

        public static WorldProgress World(GameConfig config) => Meta(config).CreateWorld(config.world, UnityRandomSource.Shared, () => Levels(config).Average(Roster(config).Party));

        public static StrongholdBuildings Buildings(GameConfig config) => Meta(config).CreateBuildings();

        public static Wallet Wallet(GameConfig config) => Meta(config).CreateWallet();

        public static HeroLevels Levels(GameConfig config) => Meta(config).CreateLevels(config.progression);

        public static TalentBook Talents(GameConfig config) => Meta(config).CreateTalents(config.progression);

        public static RewardTable Rewards(GameConfig config) => new(config.rewards, config.materials, Armoury(config).All);

        public static RewardDelivery Delivery(GameConfig config) =>
            new(Wallet(config), Storage(config), Armoury(config), Levels(config), Recipes(config), Roster(config), Buildings(config));

        public static MaterialStorage Storage(GameConfig config) => Meta(config).CreateStorage(config.materials);

        public static PotionBag Potions(GameConfig config) => Meta(config).CreatePotionBag(config.potions);

        public static RecipeBook Recipes(GameConfig config) => Meta(config).CreateRecipeBook(config.potions);

        public static RecipeBook ItemRecipes(GameConfig config) => Meta(config).CreateRecipeBook(config.equipment);

        public static PotionLoadout Loadout(GameConfig config) => Meta(config).CreateLoadout(config.potions);

        public static Armoury Armoury(GameConfig config) => Meta(config).CreateArmoury(config.equipment);

        public static Workshop Brewery(GameConfig config) =>
            new(Recipes(config), Storage(config), Potions(config), config.potions != null ? config.potions.maxBrew : 1);

        public static Workshop Forge(GameConfig config) =>
            new(ItemRecipes(config), Storage(config), Armoury(config), config.equipment != null ? config.equipment.maxForge : 1);

        public static void ResetProgress(GameConfig config)
        {
            Store(config).Save(new SaveData());
            meta = null;
        }

        static ISaveStore Store(GameConfig config) => new JsonFileSaveStore(Path.Combine(Application.persistentDataPath, config.meta.saveFileName));

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnLoad() => meta = null;
    }
}
