using System.Collections.Generic;
using System.Linq;

namespace Featherguard.Battle.Presentation
{
    public sealed class ImpactPart
    {
        public int Hit;
        public BattleUnit Target;
        public BattleUnit Struck;
        public readonly List<BattleEvent> Outcomes = new();
    }

    public sealed class ImpactQueue
    {
        readonly List<ImpactPart> parts;

        public ImpactQueue(IEnumerable<Impact> impacts) => parts = impacts.SelectMany(Split).ToList();

        public IReadOnlyList<ImpactPart> Waiting => parts.ToList();

        public bool Take(ImpactPart part) => parts.Remove(part);

        public List<ImpactPart> Take(int hit, BattleUnit target)
        {
            var taken = parts.Where(p => p.Hit == hit && p.Target == target).ToList();
            parts.RemoveAll(taken.Contains);
            return taken;
        }

        static IEnumerable<ImpactPart> Split(Impact impact)
        {
            var part = new ImpactPart { Hit = impact.Hit, Target = impact.Target, Struck = impact.Target };
            bool struck = false;
            foreach (var outcome in impact.Outcomes)
            {
                var next = StruckBy(outcome);
                if (next != null)
                {
                    if (struck)
                    {
                        yield return part;
                        part = new ImpactPart { Hit = impact.Hit, Target = impact.Target };
                    }
                    part.Struck = next;
                    struck = true;
                }
                part.Outcomes.Add(outcome);
            }
            yield return part;
        }

        static BattleUnit StruckBy(BattleEvent outcome) => outcome switch
        {
            Damaged damaged => damaged.Target,
            Evaded evaded => evaded.Target,
            _ => null,
        };
    }
}
