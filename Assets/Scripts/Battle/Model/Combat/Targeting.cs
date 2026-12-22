using System.Collections.Generic;
using System.Linq;
using Featherguard.Core;

namespace Featherguard.Battle
{
    public static class Targeting
    {
        public static List<BattleUnit> Forced(BattleUnit actor, Squad opponents)
        {
            var taunter = actor.TauntedBy;
            return taunter != null && taunter.Team == opponents.Team ? new List<BattleUnit> { taunter } : opponents.Taunting.ToList();
        }

        public static IEnumerable<BattleUnit> Candidates(BattleUnit actor, AbilityDefinition ability, Squad allies, Squad opponents)
        {
            if (ability.target == AbilityTarget.Self) return new[] { actor };
            if (!ability.TargetsEnemies) return ability.othersOnly ? allies.Living.Where(u => u != actor) : allies.Living;
            if (ability.TargetsAll) return opponents.OnField;
            var forced = Forced(actor, opponents);
            return forced.Count > 0 ? forced : opponents.Targetable;
        }

        public static bool IsValid(BattleUnit actor, AbilityDefinition ability, BattleUnit target, Squad allies, Squad opponents) =>
            target != null && target.IsAlive && Candidates(actor, ability, allies, opponents).Contains(target);

        public static bool IsBlockedByTaunt(BattleUnit actor, AbilityDefinition ability, BattleUnit target, Squad opponents)
        {
            if (!ability.TargetsEnemies || ability.TargetsAll || target == null || !target.IsAlive || target.Team != opponents.Team) return false;
            var forced = Forced(actor, opponents);
            return forced.Count > 0 && !forced.Contains(target);
        }

        public static List<BattleUnit> Resolve(AbilityDefinition ability, BattleUnit chosen, Squad allies, Squad opponents, IRandomSource random)
        {
            if (ability.TargetsAll)
            {
                var all = (ability.TargetsEnemies ? opponents.OnField : allies.Living).ToList();
                while (ability.randomTargets > 0 && all.Count > ability.randomTargets)
                    all.RemoveAt(random.Range(0, all.Count));
                return all;
            }
            return chosen != null && chosen.IsAlive ? new List<BattleUnit> { chosen } : new List<BattleUnit>();
        }
    }
}
