using System.Collections.Generic;
using System.Linq;
using Featherguard.Core;
using UnityEngine;

namespace Featherguard.Battle
{
    public enum AbilityTarget { Enemy, AllEnemies, Ally, AllAllies }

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

        public bool TargetsEnemies => target is AbilityTarget.Enemy or AbilityTarget.AllEnemies;
        public bool TargetsAll => target is AbilityTarget.AllEnemies or AbilityTarget.AllAllies;
        public bool IsDamaging => effects.Any(e => e.Damages);
        public bool Heals => effects.Any(e => e.Heals);
        public bool HasDirectImpact => effects.Any(e => e.Damages || e.Heals);
        public int ExpectedDamage => effects.Sum(e => e.ExpectedDamage);
        public IEnumerable<StatusDefinition> StatusesOnTarget => effects.Select(e => e.StatusOnTarget).Where(s => s != null);

        public string TargetText => target switch
        {
            AbilityTarget.Enemy => "One enemy",
            AbilityTarget.AllEnemies => "Every enemy",
            AbilityTarget.Ally => "One ally",
            _ => "Every ally",
        };

        public string Summary
        {
            get
            {
                var parts = effects.Where(e => e != null).Select(e => e.Summary).Where(s => !string.IsNullOrEmpty(s));
                string text = $"{TargetText}: {string.Join("; ", parts)}";
                text = hits > 1 ? $"{text}, {hits} hits." : $"{text}.";
                return chargeTurns > 0 ? $"{text} Charges for {chargeTurns} {(chargeTurns == 1 ? "turn" : "turns")} first." : text;
            }
        }
    }
}
