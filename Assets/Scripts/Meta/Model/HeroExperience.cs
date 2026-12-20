using System.Collections.Generic;
using System.Linq;
using Featherguard.Battle;

namespace Featherguard.Meta
{
    public sealed class HeroExperience
    {
        readonly SaveData data;
        readonly ISaveStore store;

        public HeroExperience(SaveData data, ISaveStore store)
        {
            this.data = data;
            this.store = store;
        }

        public int Of(UnitDefinition hero) => Entry(hero)?.count ?? 0;

        public void Add(IEnumerable<UnitDefinition> heroes, int exp)
        {
            if (exp <= 0) return;
            foreach (var hero in heroes)
            {
                var entry = Entry(hero);
                if (entry == null) data.experience.Add(entry = new ItemCount { id = hero.name });
                entry.count += exp;
            }
            store.Save(data);
        }

        ItemCount Entry(UnitDefinition hero) => data.experience.FirstOrDefault(e => e.id == hero.name);
    }
}
