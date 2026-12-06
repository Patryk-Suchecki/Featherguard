using System;

namespace Featherguard.Battle
{
    public enum StatType { Damage, CritChance, CritDamage, MaxHealth, Healing, DamageTaken, Lifesteal, RageGain, CritChanceTaken, HealingTaken }

    [Serializable]
    public class StatModifier
    {
        public StatType stat;
        public float add;
        public float multiply;

        public StatModifier() { }

        public StatModifier(StatType stat, float add = 0f, float multiply = 0f)
        {
            this.stat = stat;
            this.add = add;
            this.multiply = multiply;
        }

        public StatModifier Clone() => new(stat, add, multiply);

        public string Summary
        {
            get
            {
                double value = Math.Round((add != 0f ? add : multiply) * 100f);
                return $"{(value < 0 ? "−" : "+")}{Math.Abs(value)}% {Name}";
            }
        }

        string Name => stat switch
        {
            StatType.CritChance => "crit chance",
            StatType.CritDamage => "crit damage",
            StatType.MaxHealth => "max health",
            StatType.Healing => "healing",
            StatType.DamageTaken => "damage taken",
            StatType.Lifesteal => "lifesteal",
            StatType.RageGain => "Rage gain",
            StatType.CritChanceTaken => "crit chance taken",
            StatType.HealingTaken => "healing received",
            _ => "damage",
        };
    }
}
