using System;
using System.Collections.Generic;
using System.Linq;
using Featherguard.Battle;
using Featherguard.Core;

namespace Featherguard.Meta
{
    public sealed class MetaProgression
    {
        readonly ISaveStore store;

        public MetaConfig Config { get; }
        public SaveData Data { get; }

        public MetaProgression(MetaConfig config, ISaveStore store)
        {
            Config = config;
            this.store = store;
            Data = store.Load();
        }

        public WorldProgress CreateWorld(WorldDefinition world, IRandomSource random, Func<float> partyStrength = null) => new(world, Data, store, random, partyStrength);

        public HeroRoster CreateRoster(IReadOnlyList<UnitDefinition> heroes, int starting, int seats) => new(heroes, starting, seats, Data, store);

        public StrongholdBuildings CreateBuildings() => new(Data, store);

        public Wallet CreateWallet() => new(Data, store);

        public HeroLevels CreateLevels(HeroProgressionConfig progression) => new(progression, Data, store);

        public TalentBook CreateTalents(HeroProgressionConfig progression) => new(progression, CreateLevels(progression), Data, store);

        public MaterialStorage CreateStorage(MaterialConfig materials) => new(materials != null ? materials.materials : new MaterialDefinition[0], Data, store);

        public PotionBag CreatePotionBag(PotionConfig potions) => new(Recipes(potions).Select(r => r.product).OfType<PotionDefinition>().ToList(), Data, store);

        public RecipeBook CreateRecipeBook(PotionConfig potions) => new(Recipes(potions), Data, store);

        public RecipeBook CreateRecipeBook(EquipmentConfig equipment) => new(Recipes(equipment), Data, store);

        public Armoury CreateArmoury(EquipmentConfig equipment) => new(Recipes(equipment).Select(r => r.product).OfType<EquipmentDefinition>().ToList(), Data, store);

        public PotionLoadout CreateLoadout(PotionConfig potions) => new(CreatePotionBag(potions), potions != null ? potions.battleSlots : 0, Data, store);

        static RecipeDefinition[] Recipes(PotionConfig potions) => Existing(potions != null ? potions.recipes : null);

        static RecipeDefinition[] Recipes(EquipmentConfig equipment) => Existing(equipment != null ? equipment.recipes : null);

        static RecipeDefinition[] Existing(RecipeDefinition[] recipes) => recipes != null ? recipes.Where(r => r != null).ToArray() : new RecipeDefinition[0];
    }
}
