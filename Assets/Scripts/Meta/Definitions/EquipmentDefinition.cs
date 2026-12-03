using System.Collections.Generic;
using System.Linq;
using Featherguard.Battle;
using Featherguard.Core;
using UnityEngine;

namespace Featherguard.Meta
{
    public enum EquipmentSlot { Weapon, Artifact }

    [CreateAssetMenu(menuName = "Featherguard/Equipment")]
    public class EquipmentDefinition : ItemDefinition
    {
        public EquipmentSlot slot;
        [Tooltip("The class a weapon is made for; None for artifacts, which fit every hero.")]
        public HeroClass heroClass;
        public MaterialRarity rarity;
        [Tooltip("The main bonus: damage for a weapon, max health for an artifact (0.1 = +10%).")]
        [Min(0f)] public float bonus = 0.05f;
        [SerializeReference, SubclassSelector] public ItemTrait[] traits = new ItemTrait[0];

        public StatModifier Bonus => new(slot == EquipmentSlot.Weapon ? StatType.Damage : StatType.MaxHealth, multiply: bonus);
        public IEnumerable<ItemTrait> Traits => traits.Where(t => t != null);
        public override string Text => string.Join("; ", Traits.Select(t => t.Summary).Prepend(Bonus.Summary)) + ".";

        public bool Fits(UnitDefinition hero) => hero != null && (heroClass == HeroClass.None || heroClass == hero.heroClass);
    }
}
