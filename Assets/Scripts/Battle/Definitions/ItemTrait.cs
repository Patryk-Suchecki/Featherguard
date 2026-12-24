using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Featherguard.Battle
{
    [Serializable]
    public abstract class ItemTrait
    {
        public abstract string Summary { get; }
        public virtual IEnumerable<StatModifier> Modifiers => Array.Empty<StatModifier>();
        public virtual void OnBattleStart(BattleState state, BattleUnit owner) { }
        public virtual void OnAttackHit(BattleState state, BattleUnit owner, BattleUnit target) { }
        public virtual void OnHitTaken(BattleState state, BattleUnit owner, BattleUnit attacker) { }
        public virtual void OnHeal(BattleState state, BattleUnit owner, BattleUnit target, int overflow) { }
        public virtual void OnAllyFallen(BattleState state, BattleUnit owner, BattleUnit ally) { }
        public virtual void OnStatusGiven(BattleState state, BattleUnit owner, BattleUnit target, StatusDefinition status) { }
        public virtual void OnRetaliated(BattleState state, BattleUnit owner, BattleUnit attacker, StatusDefinition status, int dealt) { }
        public virtual int ExtraTurns(StatusDefinition status) => 0;
        public virtual bool Resists(BattleUnit owner, StatusDefinition status) => false;

        protected static string Percent(float fraction) => $"{Math.Round(fraction * 100f)}%";
        protected static string Turns(int turns) => turns == 1 ? "1 turn" : $"{turns} turns";
    }

    [Serializable]
    public sealed class StatTrait : ItemTrait
    {
        public StatModifier[] modifiers = new StatModifier[0];

        public override IEnumerable<StatModifier> Modifiers => modifiers;
        public override string Summary => string.Join(", ", modifiers.Select(m => m.Summary));
    }

    [Serializable]
    public sealed class StartStatusTrait : ItemTrait
    {
        public StatusApplication application = new();

        public override string Summary => $"starts the battle with {application.status.displayName} for {Turns(application.turns)}";
        public override void OnBattleStart(BattleState state, BattleUnit owner) => state.ApplyStatus(owner.Team, owner, application);
    }

    [Serializable]
    public sealed class AttackStatusTrait : ItemTrait
    {
        public StatusApplication application = new();

        public override string Summary => application.chance < 1f
            ? $"attacks have a {Percent(application.chance)} chance to apply {application.status.displayName}"
            : $"every attack applies {application.status.displayName}";

        public override void OnAttackHit(BattleState state, BattleUnit owner, BattleUnit target) => state.TryApplyStatus(owner, target, application);
    }

    [Serializable]
    public sealed class StripStatusTrait : ItemTrait
    {
        public StatusDefinition status;

        public override string Summary => $"attacks strip the target's {status.displayName}";
        public override void OnAttackHit(BattleState state, BattleUnit owner, BattleUnit target) => state.RemoveStatus(target, status);
    }

    [Serializable]
    public sealed class LongerStatusTrait : ItemTrait
    {
        public StatusDefinition status;
        [Min(1)] public int turns = 1;

        public override string Summary => $"{status.displayName} lasts {Turns(turns)} longer";
        public override int ExtraTurns(StatusDefinition applied) => applied == status ? turns : 0;
    }

    [Serializable]
    public sealed class TauntShieldTrait : ItemTrait
    {
        public StatusDefinition shield;
        [Tooltip("Shield points as a part of max health.")]
        [Range(0f, 1f)] public float fraction = 0.05f;

        public override string Summary => $"a hit from an enemy taunted by the wearer gives a {shield.displayName} of {Percent(fraction)} of max health";

        public override void OnHitTaken(BattleState state, BattleUnit owner, BattleUnit attacker)
        {
            if (attacker.TauntedBy == owner)
                state.GrantShield(owner.Team, owner, shield, 1, (int)Math.Round(owner.MaxHealth * fraction));
        }
    }

    [Serializable]
    public sealed class HealCleanseTrait : ItemTrait
    {
        public override string Summary => "a heal removes one harmful status";

        public override void OnHeal(BattleState state, BattleUnit owner, BattleUnit target, int overflow) =>
            state.RemoveStatus(target, target.ActiveStatuses.Select(s => s.Definition).FirstOrDefault(s => s.harmful));
    }

    [Serializable]
    public sealed class OverflowShieldTrait : ItemTrait
    {
        public StatusDefinition shield;
        [Min(1)] public int turns = 2;

        public override string Summary => $"healing past full health becomes a {shield.displayName}";
        public override void OnHeal(BattleState state, BattleUnit owner, BattleUnit target, int overflow) => state.GrantShield(owner.Team, target, shield, turns, overflow);
    }

    [Serializable]
    public sealed class ReviveAllyTrait : ItemTrait
    {
        [Range(0f, 1f)] public float fraction = 0.2f;

        public override string Summary => $"once per battle, the first ally to fall returns with {Percent(fraction)} of max health";

        public override void OnAllyFallen(BattleState state, BattleUnit owner, BattleUnit ally)
        {
            if (owner.Spend(this)) state.Revive(ally, fraction);
        }
    }

    [Serializable]
    public sealed class SoulKeeperTrait : ItemTrait
    {
        [Tooltip("Health restored for every ally who falls.")]
        [Min(0)] public int heal = 60;
        [Tooltip("Extra damage for the rest of the fight for every ally who falls (0.2 = +20%).")]
        [Min(0f)] public float damageBonus = 0.2f;

        public override string Summary => $"every ally who falls heals him for {heal} and gives him +{Percent(damageBonus)} damage";

        public override void OnAllyFallen(BattleState state, BattleUnit owner, BattleUnit ally)
        {
            if (!owner.IsAlive) return;
            state.Log.Emit(new SoulTaken { Unit = owner, Soul = ally });
            owner.AddModifier(new StatModifier(StatType.Damage, multiply: damageBonus));
            state.Restore(owner, heal);
        }
    }

    [Serializable]
    public sealed class ResistStatusTrait : ItemTrait
    {
        public StatusDefinition status;

        public override string Summary => $"the first {status.displayName} does not work";
        public override bool Resists(BattleUnit owner, StatusDefinition applied) => applied == status && owner.Spend(this);
    }

    [Serializable]
    public sealed class StatusShieldTrait : ItemTrait
    {
        [Tooltip("Giving an ally this status also gives the Shield.")]
        public StatusDefinition status;
        public StatusDefinition shield;
        [Min(1)] public int turns = 1;
        [Min(0)] public int points = 10;

        public override string Summary => $"{status.displayName} also give a {shield.displayName} of {points} for {Turns(turns)}";

        public override void OnStatusGiven(BattleState state, BattleUnit owner, BattleUnit target, StatusDefinition given)
        {
            if (given == status) state.GrantShield(owner, target, shield, turns, points);
        }
    }

    [Serializable]
    public sealed class RetaliationHealTrait : ItemTrait
    {
        public StatusDefinition status;
        [Tooltip("Part of the damage dealt back that heals the hero who gave the status.")]
        [Range(0f, 1f)] public float share = 1f;

        public override string Summary => $"heals for {Percent(share)} of the damage dealt by {status.displayName}";

        public override void OnRetaliated(BattleState state, BattleUnit owner, BattleUnit attacker, StatusDefinition by, int dealt)
        {
            if (by == status) state.Restore(owner, (int)Math.Round(dealt * share));
        }
    }

    [Serializable]
    public sealed class RetaliationStatusTrait : ItemTrait
    {
        public StatusDefinition status;
        [Range(0f, 1f)] public float chance = 0.2f;
        [Tooltip("One of these, picked at random.")]
        public StatusApplication[] applications = new StatusApplication[0];

        public override string Summary => $"{status.displayName} have a {Percent(chance)} chance to apply {string.Join(" or ", applications.Select(a => a.status.displayName))} to the attacker";

        public override void OnRetaliated(BattleState state, BattleUnit owner, BattleUnit attacker, StatusDefinition by, int dealt)
        {
            if (by == status && state.Random.Value < chance)
                state.StrikeBack(owner, attacker, applications[state.Random.Range(0, applications.Length)]);
        }
    }
}
