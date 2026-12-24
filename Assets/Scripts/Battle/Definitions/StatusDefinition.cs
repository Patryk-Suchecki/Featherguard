using System;
using System.Collections.Generic;
using System.Linq;
using Featherguard.Core;
using UnityEngine;

namespace Featherguard.Battle
{
    public enum StatusStacking { Refresh, Stack }

    public enum StatusCondition { Always, PerfectTiming }

    [CreateAssetMenu(menuName = "Featherguard/Status")]
    public class StatusDefinition : ScriptableObject
    {
        public string displayName;
        public string announcement;
        [Tooltip("Removed by a cleanse.")]
        public bool harmful;
        [Tooltip("Refresh keeps one instance; Stack adds a stack up to the maximum on each application.")]
        public StatusStacking stacking;
        [Min(1)] public int maxStacks = 1;
        [SerializeReference, SubclassSelector] public StatusBehaviour[] behaviours = new StatusBehaviour[0];

        public IEnumerable<StatModifier> Modifiers => behaviours.Where(b => b != null).SelectMany(b => b.Modifiers);
        public bool DealsDamageOverTime => Any(b => b.DealsDamageOverTime);
        public bool SkipsTurn => Any(b => b.SkipsTurn);
        public bool ForcesTargeting => Any(b => b.ForcesTargeting);
        public bool AimsAtSource => Any(b => b.AimsAtSource);
        public bool AbsorbsDamage => Any(b => b.AbsorbsDamage);
        public bool ActsLast => Any(b => b.ActsLast);
        public bool ConsumedOnAttack => Any(b => b.ConsumedOnAttack);
        public bool ConsumedByCriticalHit => Any(b => b.ConsumedByCriticalHit);
        public bool Retaliates => Any(b => b.Retaliates);
        public bool Evades => Any(b => b.Evades);
        public bool Hides => Any(b => b.Hides);
        public bool LeavesField => Any(b => b.LeavesField);
        public bool EndsWithSource => Any(b => b.EndsWithSource);
        public bool Misdirects => Any(b => b.Misdirects);
        public bool ConsumedByDamage => Any(b => b.ConsumedByDamage);
        public int ShatterDamage => behaviours.Where(b => b != null).Sum(b => b.ShatterDamage);
        public IEnumerable<StatusApplication> RetaliationStatuses => behaviours.Where(b => b != null).SelectMany(b => b.RetaliationStatuses);
        public bool Blocks(StatusDefinition status) => Any(b => b.Blocks(status));
        public int StackLimit => stacking == StatusStacking.Stack ? Math.Max(1, maxStacks) : 1;

        bool Any(Func<StatusBehaviour, bool> predicate) => behaviours.Any(b => b != null && predicate(b));
    }

    [Serializable]
    public class StatusApplication
    {
        public StatusDefinition status;
        [Min(1)] public int turns = 1;
        [Tooltip("Damage per turn for damage over time; base points for an absorbing Shield; damage returned to each attacker for retaliation.")]
        [Min(0)] public int potency;
        [Range(0f, 1f)] public float chance = 1f;
        public bool onSelf;
        [Tooltip("PerfectTiming: only applied when the action's attack timing is Perfect.")]
        public StatusCondition condition;

        public StatusApplication Longer(int extra) => new() { status = status, turns = turns + extra, potency = potency, chance = chance, onSelf = onSelf, condition = condition };

        public string Summary
        {
            get
            {
                if (status == null) return "";
                string text = $"{(onSelf ? "gives itself" : "applies")} {status.displayName} for {turns} {(turns == 1 ? "turn" : "turns")}";
                if (status.DealsDamageOverTime && potency > 0) text += $" ({potency} damage a turn)";
                else if (status.AbsorbsDamage && potency > 0) text += $" ({potency} points)";
                if (chance < 1f) text += $", {Math.Round(chance * 100f)}% chance";
                if (condition == StatusCondition.PerfectTiming) text += " on a perfect timing";
                return text;
            }
        }
    }
}
