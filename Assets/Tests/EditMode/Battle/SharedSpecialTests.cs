using System.Collections.Generic;
using System.Linq;
using Featherguard.Battle;
using NUnit.Framework;
using UnityEngine;

namespace Featherguard.Tests
{
    public class SharedSpecialTests
    {
        static AbilityDefinition Ability(AbilityTarget target, params AbilityEffect[] effects)
        {
            var ability = ScriptableObject.CreateInstance<AbilityDefinition>();
            ability.target = target;
            ability.effects = effects;
            return ability;
        }

        static UnitDefinition Unit(Team team, AbilityDefinition attack)
        {
            var unit = ScriptableObject.CreateInstance<UnitDefinition>();
            unit.team = team;
            unit.maxHealth = 1000;
            unit.attack = attack;
            return unit;
        }

        static int[] HowlsPerTurn(bool shared)
        {
            var bite = Ability(AbilityTarget.Enemy, new DamageEffect { power = 1 });
            var wolf = Unit(Team.Enemies, bite);
            wolf.special = Ability(AbilityTarget.AllAllies);
            wolf.ai.specialEvery = 3;
            wolf.ai.sharedSpecial = shared;
            var encounter = ScriptableObject.CreateInstance<EncounterDefinition>();
            encounter.waves = new[] { new EncounterDefinition.Wave { enemies = new[] { wolf, wolf, wolf } } };
            var hero = Unit(Team.Heroes, bite);
            var setup = new BattleSetup { Encounter = encounter, Heroes = new List<HeroLoadout> { new() { Definition = hero } } };
            var model = new BattleModel(setup, ScriptableObject.CreateInstance<BattleRules>(), new FakeRandom(0.5f));
            model.Start();
            return Enumerable.Range(0, 7)
                .Select(_ => model.Act(model.Heroes[0], bite, model.Enemies[0]).OfType<ActionPerformed>().Count(a => a.Ability == wolf.special))
                .ToArray();
        }

        [Test]
        public void ASharedSpecial_IsUsedByOneAllyPerCycle() =>
            Assert.AreEqual(new[] { 1, 0, 0, 1, 0, 0, 1 }, HowlsPerTurn(true));

        [Test]
        public void ASpecialThatIsNotShared_IsUsedByEveryAlly() =>
            Assert.AreEqual(new[] { 3, 0, 0, 3, 0, 0, 3 }, HowlsPerTurn(false));
    }
}
