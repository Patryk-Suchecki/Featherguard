using System;
using System.Collections.Generic;
using System.Linq;
using Featherguard.Battle;

namespace Featherguard.Meta
{
    public sealed class TalentBook
    {
        readonly HeroProgressionConfig config;
        readonly HeroLevels levels;
        readonly SaveData data;
        readonly ISaveStore store;

        public TalentBook(HeroProgressionConfig config, HeroLevels levels, SaveData data, ISaveStore store)
        {
            this.config = config;
            this.levels = levels;
            this.data = data;
            this.store = store;
        }

        public int TierCount(UnitDefinition hero) => Math.Min(hero.talents.Length, config.talentLevels.Length);

        public int LevelOf(int tier) => config.talentLevels[tier];

        public bool IsOpen(UnitDefinition hero, int tier) => levels.Level(hero) >= LevelOf(tier);

        public TalentDefinition Picked(UnitDefinition hero, int tier)
        {
            var picked = Entry(hero)?.picked;
            return picked == null ? null : hero.talents[tier].options.FirstOrDefault(t => picked.Contains(t.name));
        }

        public IReadOnlyList<TalentDefinition> Active(UnitDefinition hero) => OpenTiers(hero).Select(t => Picked(hero, t)).Where(t => t != null).ToList();

        public int Unpicked(UnitDefinition hero) => OpenTiers(hero).Count(t => Picked(hero, t) == null);

        public bool OpensTier(LevelGain gain) =>
            Enumerable.Range(0, TierCount(gain.Hero)).Any(t => LevelOf(t) > gain.Before.Level && LevelOf(t) <= gain.After.Level);

        public bool Pick(UnitDefinition hero, TalentDefinition talent)
        {
            int tier = TierOf(hero, talent);
            if (tier < 0 || !IsOpen(hero, tier)) return false;
            var entry = Entry(hero);
            if (entry == null) data.talents.Add(entry = new HeroTalents { hero = hero.name });
            entry.picked.RemoveAll(id => hero.talents[tier].options.Any(t => t.name == id));
            entry.picked.Add(talent.name);
            store.Save(data);
            return true;
        }

        public int TierOf(UnitDefinition hero, TalentDefinition talent)
        {
            for (int tier = 0; tier < TierCount(hero); tier++)
                if (hero.talents[tier].options.Contains(talent))
                    return tier;
            return -1;
        }

        public void ForgetAll()
        {
            data.talents.Clear();
            store.Save(data);
        }

        public HeroLoadout Teach(HeroLoadout loadout)
        {
            var taught = loadout.Copy();
            taught.Talents = Active(loadout.Definition);
            return taught;
        }

        IEnumerable<int> OpenTiers(UnitDefinition hero) => Enumerable.Range(0, TierCount(hero)).Where(t => IsOpen(hero, t));

        HeroTalents Entry(UnitDefinition hero) => data.talents.FirstOrDefault(t => t.hero == hero.name);
    }
}
