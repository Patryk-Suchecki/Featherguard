using System.Collections.Generic;
using System.Linq;
using Featherguard.Core;
using UnityEngine;

namespace Featherguard.Battle
{
    public enum AbilityTarget { Enemy, AllEnemies, Ally, AllAllies, Self }

    [CreateAssetMenu(menuName = "Featherguard/Ability")]
    public class AbilityDefinition : ScriptableObject
    {
        public string displayName;
        public AbilityTarget target;
        [Min(1)] public int hits = 1;
        [SerializeReference, SubclassSelector] public AbilityEffect[] effects = new AbilityEffect[0];
        [Tooltip("Timed by the player even without damage or as the Rage action. Damaging attacks are always timed.")]
        public bool alwaysTimed;
        [Tooltip("Turns an enemy spends charging before it uses the ability (0 = at once).")]
        [Min(0)] public int chargeTurns;
        [Tooltip("Part of the normal damage every hit deals (0.8 = 80%).")]
        [Min(0f)] public float hitDamage = 1f;
        [Tooltip("With every enemy as the target, hits only this many random ones (0 = all).")]
        [Min(0)] public int randomTargets;
        [Tooltip("The user cannot choose themself.")]
        public bool othersOnly;

        AbilityDefinition original;

        public AbilityDefinition Original => original != null ? original : this;

        public bool TargetsEnemies => target is AbilityTarget.Enemy or AbilityTarget.AllEnemies;
        public bool TargetsAll => target is AbilityTarget.AllEnemies or AbilityTarget.AllAllies;
        public bool IsDamaging => effects.Any(e => e.Damages);
        public bool Heals => effects.Any(e => e.Heals);
        public bool HasDirectImpact => effects.Any(e => e.Damages || e.Heals);
        public int ExpectedDamage => Mathf.RoundToInt(effects.Sum(e => e.ExpectedDamage) * hitDamage);
        public IEnumerable<StatusDefinition> StatusesOnTarget => effects.Select(e => e.StatusOnTarget).Where(s => s != null);

        public bool WorksNow(BattleState state, BattleUnit actor) => effects.Length == 0 || effects.Any(e => e.WorksNow(state, actor));

        public AbilityDefinition Copy()
        {
            var copy = Instantiate(this);
            copy.name = name;
            copy.original = Original;
            return copy;
        }

        public string TargetText => target switch
        {
            AbilityTarget.Enemy => "One enemy",
            AbilityTarget.AllEnemies when randomTargets > 0 => $"{randomTargets} random enemies",
            AbilityTarget.AllEnemies => "Every enemy",
            AbilityTarget.Ally when othersOnly => "Another ally",
            AbilityTarget.Ally => "One ally",
            AbilityTarget.Self => "Itself",
            _ => "Every ally",
        };

        public string Summary
        {
            get
            {
                var parts = effects.Where(e => e != null).Select(e => e.Summary).Where(s => !string.IsNullOrEmpty(s));
                string text = $"{TargetText}: {string.Join("; ", parts)}";
                text = hits > 1 ? $"{text}, {hits} hits{(hitDamage != 1f ? $" at {Mathf.RoundToInt(hitDamage * 100f)}%" : "")}." : $"{text}.";
                return chargeTurns > 0 ? $"{text} Charges for {chargeTurns} {(chargeTurns == 1 ? "turn" : "turns")} first." : text;
            }
        }
    }
}
