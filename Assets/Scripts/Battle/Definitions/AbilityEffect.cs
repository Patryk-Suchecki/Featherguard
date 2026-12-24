using System;
using System.Linq;
using Featherguard.Core;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace Featherguard.Battle
{
    public readonly struct EffectContext
    {
        public readonly BattleState State;
        public readonly BattleUnit Actor;
        public readonly BattleUnit Target;
        public readonly AbilityDefinition Ability;
        public readonly ActionTiming Timing;

        public EffectContext(BattleState state, BattleUnit actor, BattleUnit target, AbilityDefinition ability, ActionTiming timing = default)
        {
            State = state;
            Actor = actor;
            Target = target;
            Ability = ability;
            Timing = timing;
        }
    }

    [Serializable]
    public abstract class AbilityEffect
    {
        public virtual bool AppliesPerTarget => true;
        public virtual bool Damages => false;
        public virtual bool Heals => false;
        public virtual int ExpectedDamage => 0;
        public virtual StatusDefinition StatusOnTarget => null;
        public abstract string Summary { get; }
        public virtual bool WorksNow(BattleState state, BattleUnit actor) => true;
        public abstract void Apply(in EffectContext context);
    }

    [Serializable, MovedFrom(true, sourceAssembly: "Featherguard")]
    public sealed class DamageEffect : AbilityEffect
    {
        [Min(0)] public int power = 20;

        public override bool Damages => true;
        public override int ExpectedDamage => power;
        public override string Summary => $"{power} damage";

        public override void Apply(in EffectContext context) => context.State.DealDamage(context.Actor, context.Target, power, context.Ability, context.Timing);
    }

    [Serializable, MovedFrom(true, sourceAssembly: "Featherguard")]
    public sealed class HealEffect : AbilityEffect
    {
        [Min(0)] public int power = 30;
        [Tooltip("Optional: healing beyond full health becomes this absorbing status.")]
        public StatusDefinition overflowShield;
        [Min(1)] public int overflowShieldTurns = 2;

        public override bool Heals => true;
        public override string Summary => overflowShield != null ? $"heals {power}; healing past full health becomes a Shield for {overflowShieldTurns} turns" : $"heals {power}";

        public override void Apply(in EffectContext context)
        {
            int overflow = context.State.Heal(context.Actor, context.Target, power, context.Ability, context.Timing);
            if (overflowShield != null)
                context.State.GrantShield(context.Actor, context.Target, overflowShield, overflowShieldTurns, overflow);
        }
    }

    [Serializable]
    public sealed class ChainDamageEffect : AbilityEffect
    {
        [Min(0)] public int power = 20;
        [Tooltip("Each jump to the next enemy keeps this fraction of the previous hit's power.")]
        [Range(0f, 1f)] public float falloff = 0.6f;
        [Tooltip("Extra jumps to enemies it has already hit.")]
        [Min(0)] public int returnJumps;

        public override bool Damages => true;
        public override int ExpectedDamage => power;
        public override string Summary => $"{power} damage, then jumps to every other enemy{(returnJumps > 0 ? $" and {returnJumps} more times to enemies already hit" : "")}, keeping {Math.Round(falloff * 100f)}% of the hit each time";

        public override void Apply(in EffectContext context)
        {
            var state = context.State;
            var first = context.Target;
            var path = state.OpponentsOf(context.Actor).Living.Where(u => u != first).OrderBy(u => u.Slot).Prepend(first).ToList();
            state.DealDamage(context.Actor, first, power, context.Ability, context.Timing);
            float jump = power;
            int position = 0;
            for (int jumps = path.Count - 1 + returnJumps; jumps > 0; jumps--)
            {
                jump *= falloff;
                int hit = (int)Math.Round(jump);
                if (hit <= 0 || !context.Actor.IsAlive || !path.Any(u => u.IsAlive)) break;
                do position = (position + 1) % path.Count;
                while (!path[position].IsAlive);
                state.DealDamage(context.Actor, path[position], hit, context.Ability, context.Timing);
            }
        }
    }

    [Serializable]
    public sealed class PerfectTimingEffect : AbilityEffect
    {
        [Tooltip("Applied only when the player times the action perfectly.")]
        [SerializeReference, SubclassSelector] public AbilityEffect effect;

        public override bool AppliesPerTarget => effect == null || effect.AppliesPerTarget;
        public override string Summary => effect != null ? $"on a perfect timing, {effect.Summary}" : "";

        public override void Apply(in EffectContext context)
        {
            if (effect != null && context.Timing.AttackPerfect)
                effect.Apply(context);
        }
    }

    [Serializable, MovedFrom(true, sourceAssembly: "Featherguard")]
    public sealed class ApplyStatusEffect : AbilityEffect
    {
        public StatusApplication application = new();

        public override bool AppliesPerTarget => !application.onSelf;
        public override StatusDefinition StatusOnTarget => application.onSelf ? null : application.status;
        public override string Summary => application.Summary;

        public override void Apply(in EffectContext context)
        {
            var recipient = application.onSelf ? context.Actor : context.Target;
            context.State.TryApplyStatus(context.Actor, recipient, application, context.Timing);
        }
    }

    [Serializable]
    public sealed class CleanseEffect : AbilityEffect
    {
        public override string Summary => "removes every harmful status";

        public override void Apply(in EffectContext context) => context.State.Cleanse(context.Target);
    }

    [Serializable]
    public sealed class RampingDamageEffect : AbilityEffect
    {
        [Min(0)] public int power = 20;
        [Tooltip("Extra damage at the edge of death; at full health there is none (1 = +100%).")]
        [Min(0f)] public float maxBonus = 1f;

        public override bool Damages => true;
        public override int ExpectedDamage => power;
        public override string Summary => $"{power} damage, up to +{Math.Round(maxBonus * 100f)}% as his health falls";

        public override void Apply(in EffectContext context)
        {
            float bonus = 1f + (1f - context.Actor.HealthFraction) * maxBonus;
            context.State.DealDamage(context.Actor, context.Target, (int)Math.Round(power * bonus), context.Ability, context.Timing);
        }
    }

    [Serializable]
    public sealed class ShieldBashEffect : AbilityEffect
    {
        [Min(0)] public int power = 12;
        [Tooltip("Part of the attacker's current Shield points added to the damage.")]
        [Min(0f)] public float shieldShare = 0.5f;

        public override bool Damages => true;
        public override int ExpectedDamage => power;
        public override string Summary => $"{power} damage plus {Math.Round(shieldShare * 100f)}% of his Shield";

        public override void Apply(in EffectContext context) =>
            context.State.DealDamage(context.Actor, context.Target, (int)Math.Round(power + context.Actor.Statuses.ShieldPoints * shieldShare), context.Ability, context.Timing);
    }

    [Serializable]
    public sealed class HealthCostEffect : AbilityEffect
    {
        [Tooltip("Part of max health it costs; it never takes the last point.")]
        [Range(0f, 1f)] public float fraction = 0.15f;

        public override bool AppliesPerTarget => false;
        public override string Summary => $"costs {Math.Round(fraction * 100f)}% of max health";

        public override void Apply(in EffectContext context) => context.State.PayHealth(context.Actor, (int)Math.Round(context.Actor.MaxHealth * fraction));
    }

    [Serializable]
    public sealed class DrainEffect : AbilityEffect
    {
        [Min(0)] public int power = 60;
        [Tooltip("Part of the damage dealt that heals the attacker.")]
        [Range(0f, 1f)] public float heal = 0.5f;

        public override bool Damages => true;
        public override int ExpectedDamage => power;
        public override string Summary => $"{power} damage; heals for {Math.Round(heal * 100f)}% of it";

        public override void Apply(in EffectContext context)
        {
            int dealt = context.State.DealDamage(context.Actor, context.Target, power, context.Ability, context.Timing);
            context.State.Restore(context.Actor, (int)Math.Round(dealt * heal));
        }
    }

    [Serializable]
    public sealed class CritOnStatusEffect : AbilityEffect
    {
        [Min(0)] public int power = 40;
        [Tooltip("Only targets with this status are hit, always as a critical hit.")]
        public StatusDefinition status;

        public override bool Damages => true;
        public override int ExpectedDamage => power;
        public override string Summary => $"a sure crit for {power} on targets with {(status != null ? status.displayName : "a status")}";

        public override void Apply(in EffectContext context)
        {
            if (context.Target.Statuses.Has(status))
                context.State.DealDamage(context.Actor, context.Target, power, context.Ability, context.Timing, true);
        }
    }

    [Serializable]
    public sealed class UnshieldedDamageEffect : AbilityEffect
    {
        [Tooltip("A target with any Shield points takes nothing.")]
        [Min(0)] public int power = 20;

        public override bool Damages => true;
        public override int ExpectedDamage => power;
        public override string Summary => $"{power} damage to targets without a Shield";

        public override void Apply(in EffectContext context)
        {
            if (context.Target.Statuses.ShieldPoints <= 0)
                context.State.DealDamage(context.Actor, context.Target, power, context.Ability, context.Timing);
        }
    }

    [Serializable]
    public sealed class SummonEffect : AbilityEffect
    {
        [Tooltip("The enemy that joins the fight when it has room.")]
        public UnitDefinition unit;

        public override bool AppliesPerTarget => false;
        public override string Summary => $"calls {(unit != null ? unit.displayName : "an ally")} into a free place";
        public override bool WorksNow(BattleState state, BattleUnit actor) => unit != null && state.HasRoomFor(unit);
        public override void Apply(in EffectContext context) => context.State.Summon(unit);
    }

    [Serializable]
    public sealed class CaptureEffect : AbilityEffect
    {
        [Tooltip("The status of a captured target. Never used on the last opponent who still stands in the fight.")]
        public StatusDefinition status;
        [Min(1)] public int turns = 2;

        public override StatusDefinition StatusOnTarget => status;
        public override string Summary => $"{Application.Summary}, or until its captor falls";
        public override bool WorksNow(BattleState state, BattleUnit actor) => state.OpponentsOf(actor).Living.Count(u => !u.OffField) > 1;
        public override void Apply(in EffectContext context) => context.State.TryApplyStatus(context.Actor, context.Target, Application, context.Timing);

        StatusApplication Application => new() { status = status, turns = turns };
    }

    [Serializable]
    public sealed class DiveEffect : AbilityEffect
    {
        [Tooltip("The status of a diver. Never used by the last one its opponents can still aim at.")]
        public StatusDefinition status;
        [Min(1)] public int turns = 1;

        public override string Summary => Application.Summary;
        public override bool WorksNow(BattleState state, BattleUnit actor) => state.AlliesOf(actor).Living.Any(u => u != actor && !u.Hidden);
        public override void Apply(in EffectContext context) => context.State.TryApplyStatus(context.Actor, context.Actor, Application, context.Timing);

        StatusApplication Application => new() { status = status, turns = turns, onSelf = true };
    }

    [Serializable]
    public sealed class UnravelEffect : AbilityEffect
    {
        public override string Summary => "removes the Shield and every other helpful status";

        public override void Apply(in EffectContext context) => context.State.Unravel(context.Target);
    }

    [Serializable]
    public sealed class OrderAttackEffect : AbilityEffect
    {
        [Min(1)] public int times = 1;

        public override string Summary => $"attacks a random enemy {(times > 1 ? $"{times} times " : "")}at once, with the timing of this action";

        public override void Apply(in EffectContext context)
        {
            for (int i = 0; i < times; i++)
                context.State.OrderAttack(context.Target, context.Timing);
        }
    }

    [Serializable]
    public sealed class ExtraTurnEffect : AbilityEffect
    {
        public override string Summary => "gets another action this turn";

        public override void Apply(in EffectContext context) => context.State.GiveAction(context.Target);
    }

    [Serializable]
    public sealed class WakeEffect : AbilityEffect
    {
        [Tooltip("The status to remove, for example Stun.")]
        public StatusDefinition status;

        public override string Summary => $"removes {(status != null ? status.displayName : "a status")} and gives the lost action back";

        public override void Apply(in EffectContext context) => context.State.Wake(context.Target, status);
    }
}
