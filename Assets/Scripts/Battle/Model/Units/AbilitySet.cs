using System.Collections.Generic;

namespace Featherguard.Battle
{
    public sealed class AbilitySet
    {
        public AbilityDefinition Attack { get; private set; }
        public AbilityDefinition Support { get; private set; }
        public AbilityDefinition Special { get; private set; }

        public AbilitySet(UnitDefinition unit, IEnumerable<TalentDefinition> talents)
        {
            Attack = unit.attack;
            Support = unit.support;
            Special = unit.special;
            foreach (var talent in talents)
            foreach (var change in talent.changes)
                Apply(change);
        }

        void Apply(AbilityChange change)
        {
            switch (change.slot)
            {
                case AbilitySlot.Attack: Attack = Changed(Attack, change); break;
                case AbilitySlot.Support: Support = Changed(Support, change); break;
                default: Special = Changed(Special, change); break;
            }
        }

        static AbilityDefinition Changed(AbilityDefinition ability, AbilityChange change)
        {
            if (ability == null) return null;
            var changed = ability.Copy();
            change.Apply(changed);
            return changed;
        }
    }
}
