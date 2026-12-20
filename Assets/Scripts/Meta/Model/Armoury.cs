using System.Collections.Generic;
using System.Linq;
using Featherguard.Battle;

namespace Featherguard.Meta
{
    public sealed class Armoury : IItemStore
    {
        static readonly EquipmentSlot[] Slots = { EquipmentSlot.Weapon, EquipmentSlot.Artifact };

        readonly SaveData data;
        readonly ISaveStore store;

        public Armoury(IReadOnlyList<EquipmentDefinition> items, SaveData data, ISaveStore store)
        {
            All = items;
            this.data = data;
            this.store = store;
        }

        public IReadOnlyList<EquipmentDefinition> All { get; }

        public IReadOnlyList<EquipmentDefinition> Owned => All.Where(i => Count(i) > 0).ToList();

        public int Count(ItemDefinition item) => Entry(item)?.count ?? 0;

        public int Free(EquipmentDefinition item) => Count(item) - Wearers(item).Count;

        public IReadOnlyList<string> Wearers(EquipmentDefinition item) => data.gear.Where(g => g.Item(item.slot) == item.name).Select(g => g.hero).ToList();

        public void Add(ItemDefinition item, int count)
        {
            if (item == null || count <= 0) return;
            var entry = Entry(item);
            if (entry == null) data.equipment.Add(entry = new ItemCount { id = item.name });
            entry.count += count;
            store.Save(data);
        }

        public void Clear()
        {
            data.equipment.Clear();
            data.gear.Clear();
            store.Save(data);
        }

        public EquipmentDefinition Worn(UnitDefinition hero, EquipmentSlot slot)
        {
            string id = Gear(hero)?.Item(slot);
            return string.IsNullOrEmpty(id) ? null : Owned.FirstOrDefault(i => i.name == id && i.slot == slot && i.Fits(hero));
        }

        public IReadOnlyList<EquipmentDefinition> Options(UnitDefinition hero, EquipmentSlot slot) =>
            Owned.Where(i => i.slot == slot && i.Fits(hero) && (Free(i) > 0 || Worn(hero, slot) == i)).ToList();

        public bool Equip(UnitDefinition hero, EquipmentDefinition item)
        {
            if (item == null || !Options(hero, item.slot).Contains(item)) return false;
            Set(hero, item.slot, item.name);
            return true;
        }

        public void Unequip(UnitDefinition hero, EquipmentSlot slot) => Set(hero, slot, "");

        public HeroLoadout Dress(HeroLoadout loadout)
        {
            var worn = Slots.Select(slot => Worn(loadout.Definition, slot)).Where(i => i != null).ToList();
            return new HeroLoadout
            {
                Definition = loadout.Definition,
                Level = loadout.Level,
                Health = loadout.Health,
                Modifiers = loadout.Modifiers.Concat(worn.Select(i => i.Bonus)).ToList(),
                Traits = loadout.Traits.Concat(worn.SelectMany(i => i.Traits)).ToList(),
            };
        }

        void Set(UnitDefinition hero, EquipmentSlot slot, string id)
        {
            var gear = Gear(hero);
            if (gear == null) data.gear.Add(gear = new HeroGear { hero = hero.name });
            gear.Set(slot, id);
            store.Save(data);
        }

        HeroGear Gear(UnitDefinition hero) => data.gear.FirstOrDefault(g => g.hero == hero.name);

        ItemCount Entry(ItemDefinition item) => item == null ? null : data.equipment.FirstOrDefault(e => e.id == item.name);
    }
}
