using System.Collections.Generic;
using System.Linq;
using Featherguard.Battle;
using Featherguard.Battle.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace Featherguard.Tests
{
    public class ImpactQueueTests
    {
        readonly List<UnitDefinition> definitions = new();

        [TearDown]
        public void TearDown()
        {
            foreach (var definition in definitions) Object.DestroyImmediate(definition);
            definitions.Clear();
        }

        [Test]
        public void AChain_IsSplitIntoOneStrikePerHitUnit()
        {
            var (first, second) = (Unit(), Unit());
            var stun = new StatusApplied { Target = second };
            var queue = new ImpactQueue(new[] { Hits(first, new Damaged { Target = first }, new Damaged { Target = second }, stun) });

            Assert.That(queue.Waiting.Select(p => p.Struck), Is.EqualTo(new[] { first, second }));
            Assert.That(queue.Waiting[1].Outcomes, Does.Contain(stun));
        }

        [Test]
        public void OutcomesBeforeTheFirstHit_StayWithIt()
        {
            var unit = Unit();
            var queue = new ImpactQueue(new[] { Hits(unit, new StatusApplied { Target = unit }, new Damaged { Target = unit }) });

            Assert.That(queue.Waiting, Has.Count.EqualTo(1));
            Assert.That(queue.Waiting[0].Outcomes, Has.Count.EqualTo(2));
        }

        [Test]
        public void AnImpactWithoutDamage_IsOneStrikeOnItsTarget()
        {
            var unit = Unit();
            var queue = new ImpactQueue(new[] { Hits(unit) });

            Assert.That(queue.Waiting.Single().Struck, Is.EqualTo(unit));
        }

        [Test]
        public void TakingAHit_TakesTheWholeChainOnce()
        {
            var (first, second) = (Unit(), Unit());
            var queue = new ImpactQueue(new[] { Hits(first, new Damaged { Target = first }, new Damaged { Target = second }) });

            Assert.That(queue.Take(0, first), Has.Count.EqualTo(2));
            Assert.That(queue.Take(0, first), Is.Empty);
            Assert.That(queue.Waiting, Is.Empty);
        }

        [Test]
        public void AStrike_CanBeTakenOnlyOnce()
        {
            var unit = Unit();
            var queue = new ImpactQueue(new[] { Hits(unit, new Damaged { Target = unit }) });
            var strike = queue.Waiting[0];

            Assert.That(queue.Take(strike), Is.True);
            Assert.That(queue.Take(strike), Is.False);
        }

        static Impact Hits(BattleUnit target, params BattleEvent[] outcomes)
        {
            var impact = new Impact { Target = target };
            impact.Outcomes.AddRange(outcomes);
            return impact;
        }

        BattleUnit Unit()
        {
            var definition = ScriptableObject.CreateInstance<UnitDefinition>();
            definitions.Add(definition);
            return new BattleUnit(definition, new StatBlock(100, 0f, 0f), 0);
        }
    }
}
