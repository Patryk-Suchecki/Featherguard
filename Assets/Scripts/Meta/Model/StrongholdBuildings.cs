using System;
using System.Collections.Generic;

namespace Featherguard.Meta
{
    public enum Building { Forge, WiseWomansHut, Tavern, Shop }

    public sealed class StrongholdBuildings
    {
        readonly SaveData data;
        readonly ISaveStore store;

        public IReadOnlyList<Building> All { get; } = (Building[])Enum.GetValues(typeof(Building));

        public StrongholdBuildings(SaveData data, ISaveStore store)
        {
            this.data = data;
            this.store = store;
        }

        public static bool IsUnlocked(Building building, SaveData data) => data.buildings.Contains(building.ToString());

        public bool IsUnlocked(Building building) => IsUnlocked(building, data);

        public bool Unlock(Building building)
        {
            if (IsUnlocked(building)) return false;
            data.buildings.Add(building.ToString());
            store.Save(data);
            return true;
        }

        public void UnlockAll()
        {
            foreach (var building in All)
                Unlock(building);
        }

        public void RuinAll()
        {
            data.buildings.Clear();
            store.Save(data);
        }
    }
}
