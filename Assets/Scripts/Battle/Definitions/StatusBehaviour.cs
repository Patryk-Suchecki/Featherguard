using System;
using System.Collections.Generic;
using UnityEngine;

namespace Featherguard.Battle
{
    [Serializable]
    public abstract class StatusBehaviour
    {
        public virtual IEnumerable<StatModifier> Modifiers => Array.Empty<StatModifier>();
        public virtual bool DealsDamageOverTime => false;
        public virtual bool SkipsTurn => false;
        public virtual bool ForcesTargeting => false;
        public virtual bool AimsAtSource => false;
        public virtual bool AbsorbsDamage => false;
        public virtual bool ActsLast => false;
        public virtual bool ConsumedOnAttack => false;
        public virtual bool ConsumedByCriticalHit => false;
        public virtual bool Retaliates => false;
        public virtual bool Evades => false;
        public virtual bool Hides => false;
        public virtual bool LeavesField => false;
        public virtual bool EndsWithSource => false;
        public virtual bool Misdirects => false;
        public virtual bool ConsumedByDamage => false;
        public virtual int ShatterDamage => 0;
        public virtual IEnumerable<StatusApplication> RetaliationStatuses => Array.Empty<StatusApplication>();
        public virtual bool Blocks(StatusDefinition status) => false;
    }

    [Serializable]
    public sealed class BlockStatuses : StatusBehaviour
    {
        [Tooltip("Blocks every harmful status.")]
        public bool harmful;
        [Tooltip("Blocks these statuses.")]
        public StatusDefinition[] statuses = new StatusDefinition[0];

        public override bool Blocks(StatusDefinition status) => status != null && (harmful && status.harmful || Array.IndexOf(statuses, status) >= 0);
    }

    [Serializable]
    public sealed class Retaliate : StatusBehaviour
    {
        [Tooltip("Optional status put on each attacker, for example a chance to Stun.")]
        public StatusApplication onAttacker = new();

        public override bool Retaliates => true;
        public override IEnumerable<StatusApplication> RetaliationStatuses =>
            onAttacker != null && onAttacker.status != null ? new[] { onAttacker } : Array.Empty<StatusApplication>();
    }

    [Serializable]
    public sealed class Evade : StatusBehaviour
    {
        public override bool Evades => true;
    }

    [Serializable]
    public sealed class Hide : StatusBehaviour
    {
        public override bool Hides => true;
    }

    [Serializable]
    public sealed class LeaveField : StatusBehaviour
    {
        public override bool LeavesField => true;
    }

    [Serializable]
    public sealed class EndWithSource : StatusBehaviour
    {
        public override bool EndsWithSource => true;
    }

    [Serializable]
    public sealed class Misdirect : StatusBehaviour
    {
        public override bool Misdirects => true;
    }

    [Serializable]
    public sealed class ConsumeOnDamage : StatusBehaviour
    {
        public override bool ConsumedByDamage => true;
    }

    [Serializable]
    public sealed class ShatterBack : StatusBehaviour
    {
        [Tooltip("Damage the attacker takes when an enemy hit breaks this Shield.")]
        [Min(0)] public int damage = 20;

        public override int ShatterDamage => damage;
    }

    [Serializable]
    public sealed class ModifyStats : StatusBehaviour
    {
        [Tooltip("Applied to the owner's stats while the status is on.")]
        public StatModifier[] modifiers = new StatModifier[0];

        public override IEnumerable<StatModifier> Modifiers => modifiers;
    }

    [Serializable]
    public sealed class DamageOverTime : StatusBehaviour
    {
        public override bool DealsDamageOverTime => true;
    }

    [Serializable]
    public sealed class SkipTurn : StatusBehaviour
    {
        public override bool SkipsTurn => true;
    }

    [Serializable]
    public sealed class ForceTargeting : StatusBehaviour
    {
        public override bool ForcesTargeting => true;
    }

    [Serializable]
    public sealed class AimAtSource : StatusBehaviour
    {
        public override bool AimsAtSource => true;
    }

    [Serializable]
    public sealed class AbsorbDamage : StatusBehaviour
    {
        public override bool AbsorbsDamage => true;
    }

    [Serializable]
    public sealed class ActLast : StatusBehaviour
    {
        public override bool ActsLast => true;
    }

    [Serializable]
    public sealed class ConsumeOnAttack : StatusBehaviour
    {
        public override bool ConsumedOnAttack => true;
    }

    [Serializable]
    public sealed class ConsumeOnCriticalHit : StatusBehaviour
    {
        public override bool ConsumedByCriticalHit => true;
    }
}
