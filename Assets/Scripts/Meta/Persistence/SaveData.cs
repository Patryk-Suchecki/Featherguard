using System;
using System.Collections.Generic;

namespace Featherguard.Meta
{
    [Serializable]
    public class SaveData
    {
        public List<string> heroes = new();
        public List<string> party = new();
        public List<string> buildings = new();
        public WorldSave world = new();
        public List<ItemCount> materials = new();
        public List<ItemCount> potions = new();
        public List<string> schematics = new();
        public List<ItemCount> battlePotions = new();
        public List<ItemCount> equipment = new();
        public List<HeroGear> gear = new();
        public int gold;
        public List<ItemCount> experience = new();
        public List<HeroTalents> talents = new();
    }

    [Serializable]
    public class WorldSave
    {
        public int storyWon;
        public string chosen = "";
        public bool chosenOffMap;
        public List<LandOffer> offers = new();
    }

    [Serializable]
    public class ItemCount
    {
        public string id;
        public int count;
    }

    [Serializable]
    public class HeroGear
    {
        public string hero;
        public string weapon = "";
        public string artifact = "";

        public string Item(EquipmentSlot slot) => slot == EquipmentSlot.Weapon ? weapon : artifact;

        public void Set(EquipmentSlot slot, string id)
        {
            if (slot == EquipmentSlot.Weapon) weapon = id;
            else artifact = id;
        }
    }

    [Serializable]
    public class HeroTalents
    {
        public string hero;
        public List<string> picked = new();
    }

    [Serializable]
    public class LandOffer
    {
        public string land;
        public List<string> activities = new();
    }
}
