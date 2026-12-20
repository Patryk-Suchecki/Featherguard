using System;
using System.Collections.Generic;
using System.Linq;
using Featherguard.Battle;

namespace Featherguard.Meta
{
    public readonly struct LevelProgress
    {
        public readonly int Level;
        public readonly int Exp;
        public readonly int Needed;

        public LevelProgress(int level, int exp, int needed)
        {
            Level = level;
            Exp = exp;
            Needed = needed;
        }

        public bool IsMax => Needed == 0;
        public float Fraction => IsMax ? 1f : (float)Exp / Needed;
    }

    public sealed class LevelGain
    {
        public UnitDefinition Hero { get; }
        public LevelProgress Before { get; }
        public LevelProgress After { get; }

        public LevelGain(UnitDefinition hero, LevelProgress before, LevelProgress after)
        {
            Hero = hero;
            Before = before;
            After = after;
        }
    }

    public sealed class HeroLevels
    {
        readonly HeroProgressionConfig config;
        readonly SaveData data;
        readonly ISaveStore store;

        public HeroLevels(HeroProgressionConfig config, SaveData data, ISaveStore store)
        {
            this.config = config;
            this.data = data;
            this.store = store;
        }

        public int MaxLevel => config.maxLevel;

        public int Level(UnitDefinition hero) => Progress(hero).Level;

        public LevelProgress Progress(UnitDefinition hero)
        {
            int level = 1;
            int exp = Entry(hero)?.count ?? 0;
            while (level < config.maxLevel && exp >= config.ExpToNext(level))
                exp -= config.ExpToNext(level++);
            return level < config.maxLevel ? new LevelProgress(level, exp, config.ExpToNext(level)) : new LevelProgress(level, 0, 0);
        }

        public float Average(IReadOnlyList<UnitDefinition> heroes) => heroes.Count > 0 ? (float)heroes.Average(Level) : 1f;

        public IReadOnlyList<LevelGain> Add(IEnumerable<UnitDefinition> heroes, int exp)
        {
            var gains = new List<LevelGain>();
            if (exp <= 0) return gains;
            foreach (var hero in heroes)
            {
                var before = Progress(hero);
                SetExp(hero, (Entry(hero)?.count ?? 0) + exp);
                gains.Add(new LevelGain(hero, before, Progress(hero)));
            }
            store.Save(data);
            return gains;
        }

        public void SetLevel(UnitDefinition hero, int level)
        {
            SetExp(hero, TotalFor(level));
            store.Save(data);
        }

        public IReadOnlyList<StatModifier> Bonuses(UnitDefinition hero)
        {
            int steps = Level(hero) - 1;
            return steps == 0
                ? Array.Empty<StatModifier>()
                : new[] { new StatModifier(StatType.MaxHealth, multiply: steps * config.healthPerLevel), new StatModifier(StatType.Damage, multiply: steps * config.damagePerLevel) };
        }

        public HeroLoadout Train(HeroLoadout loadout) => new()
        {
            Definition = loadout.Definition,
            Level = Level(loadout.Definition),
            Health = loadout.Health,
            Modifiers = loadout.Modifiers.Concat(Bonuses(loadout.Definition)).ToList(),
            Traits = loadout.Traits,
        };

        void SetExp(UnitDefinition hero, int total)
        {
            var entry = Entry(hero);
            if (entry == null) data.experience.Add(entry = new ItemCount { id = hero.name });
            entry.count = Math.Min(total, TotalFor(config.maxLevel));
        }

        int TotalFor(int level) => Enumerable.Range(1, Math.Clamp(level, 1, config.maxLevel) - 1).Sum(config.ExpToNext);

        ItemCount Entry(UnitDefinition hero) => data.experience.FirstOrDefault(e => e.id == hero.name);
    }
}
