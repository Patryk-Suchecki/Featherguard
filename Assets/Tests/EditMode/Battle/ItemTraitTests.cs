using System.Linq;
using Featherguard.Battle;
using NUnit.Framework;
using UnityEngine;

namespace Featherguard.Tests
{
    public class ItemTraitTests
    {
        static StatusDefinition Status(string name, bool harmful = false, params StatusBehaviour[] behaviours)
        {
            var status = ScriptableObject.CreateInstance<StatusDefinition>();
            status.displayName = name;
            status.harmful = harmful;
            status.behaviours = behaviours;
            return status;
        }

        static AbilityDefinition Ability(AbilityTarget target, params AbilityEffect[] effects)
        {
            var ability = ScriptableObject.CreateInstance<AbilityDefinition>();
            ability.target = target;
            ability.effects = effects;
            return ability;
        }

        static UnitDefinition Unit(Team team, int power = 10, AbilityDefinition support = null)
        {
            var unit = ScriptableObject.CreateInstance<UnitDefinition>();
            unit.team = team;
            unit.maxHealth = 100;
            unit.attack = Ability(AbilityTarget.Enemy, new DamageEffect { power = power });
            unit.support = support;
            return unit;
        }

        static StatusApplication Apply(StatusDefinition status, int turns = 1, float chance = 1f) => new() { status = status, turns = turns, chance = chance };

        static HeroLoadout Hero(UnitDefinition definition, int? health = null, params ItemTrait[] traits) => new() { Definition = definition, Health = health, Traits = traits };

        static BattleModel Model(float roll, params HeroLoadout[] heroes)
        {
            var rules = ScriptableObject.CreateInstance<BattleRules>();
            rules.baseCritChance = 0f;
            rules.damageVariance = 0f;
            var encounter = ScriptableObject.CreateInstance<EncounterDefinition>();
            encounter.waves = new[] { new EncounterDefinition.Wave { enemies = new[] { Unit(Team.Enemies) } } };
            var model = new BattleModel(new BattleSetup { Encounter = encounter, Heroes = heroes }, rules, new FakeRandom(roll));
            model.Start();
            return model;
        }

        static void Attack(BattleModel model) => model.Act(model.Heroes[0], model.Heroes[0].Definition.attack, model.Enemies[0]);

        [Test]
        public void StatTraits_ChangeTheWearersStats()
        {
            var trait = new StatTrait { modifiers = new[] { new StatModifier(StatType.Damage, multiply: 0.5f), new StatModifier(StatType.MaxHealth, multiply: 0.1f) } };
            var model = Model(0.5f, Hero(Unit(Team.Heroes), null, trait));

            Assert.AreEqual(110, model.Heroes[0].Health);
            Attack(model);
            Assert.AreEqual(85, model.Enemies[0].Health);
            Assert.AreEqual("+50% damage, +10% max health", trait.Summary);
        }

        [Test]
        public void AStartStatus_IsOnTheWearerFromTheFirstTurn()
        {
            var thorns = Status("Thorns");

            var model = Model(0.5f, Hero(Unit(Team.Heroes), null, new StartStatusTrait { application = Apply(thorns, 2) }), Hero(Unit(Team.Heroes)));

            Assert.IsTrue(model.Heroes[0].Statuses.Has(thorns));
            Assert.IsFalse(model.Heroes[1].Statuses.Has(thorns));
        }

        [TestCase(0.1f, true)]
        [TestCase(0.5f, false)]
        public void AnAttackStatus_FollowsItsChance(float roll, bool applied)
        {
            var bleed = Status("Bleed", true);
            var model = Model(roll, Hero(Unit(Team.Heroes), null, new AttackStatusTrait { application = Apply(bleed, 3, 0.2f) }), Hero(Unit(Team.Heroes)));

            Attack(model);

            Assert.AreEqual(applied, model.Enemies[0].Statuses.Has(bleed));
        }

        [Test]
        public void AnAttackStatus_DoesNotComeFromOtherAbilities()
        {
            var bleed = Status("Bleed", true);
            var hero = Unit(Team.Heroes);
            var model = Model(0.5f, Hero(hero, null, new AttackStatusTrait { application = Apply(bleed) }));

            model.State.DealDamage(model.Heroes[0], model.Enemies[0], 10, Ability(AbilityTarget.Enemy, new DamageEffect()));

            Assert.IsFalse(model.Enemies[0].Statuses.Has(bleed));
        }

        [Test]
        public void AttacksStripAStatus()
        {
            var shield = Status("Shield", false, new AbsorbDamage());
            var model = Model(0.5f, Hero(Unit(Team.Heroes), null, new StripStatusTrait { status = shield }), Hero(Unit(Team.Heroes)));
            model.State.GrantShield(Team.Enemies, model.Enemies[0], shield, 3, 50);

            var events = model.Act(model.Heroes[0], model.Heroes[0].Definition.attack, model.Enemies[0]);

            var outcomes = events.OfType<ActionPerformed>().SelectMany(a => a.Impacts).SelectMany(i => i.Outcomes);
            Assert.IsTrue(outcomes.OfType<Cleansed>().Any(e => e.Unit == model.Enemies[0]));

            Assert.IsFalse(model.Enemies[0].Statuses.Has(shield));
            Assert.AreEqual(100, model.Enemies[0].Health);
        }

        [Test]
        public void ALongerStatus_OnlyLengthensTheWearersOwn()
        {
            var taunt = Status("Taunt", false, new ForceTargeting());
            var model = Model(0.5f, Hero(Unit(Team.Heroes), null, new LongerStatusTrait { status = taunt }), Hero(Unit(Team.Heroes)));

            model.State.TryApplyStatus(model.Heroes[0], model.Heroes[0], Apply(taunt));
            model.State.TryApplyStatus(model.Heroes[1], model.Heroes[1], Apply(taunt));

            Assert.AreEqual(2, model.Heroes[0].ActiveStatuses[0].Turns);
            Assert.AreEqual(1, model.Heroes[1].ActiveStatuses[0].Turns);
        }

        [Test]
        public void AHitFromATauntedEnemy_GivesAShield()
        {
            var taunt = Status("Taunted", true, new AimAtSource());
            var shield = Status("Shield", false, new AbsorbDamage());
            var model = Model(0.5f, Hero(Unit(Team.Heroes), null, new TauntShieldTrait { shield = shield, fraction = 0.05f }));
            var hero = model.Heroes[0];

            model.State.DealDamage(model.Enemies[0], hero, 10, null);
            Assert.IsFalse(hero.Statuses.Has(shield));

            model.State.TryApplyStatus(hero, model.Enemies[0], Apply(taunt));
            model.State.DealDamage(model.Enemies[0], hero, 10, null);
            Assert.AreEqual(5, hero.ActiveStatuses.Single(s => s.Definition == shield).Points);
        }

        [Test]
        public void AHeal_RemovesOneHarmfulStatusAndTurnsOverflowIntoAShield()
        {
            var weaken = Status("Weaken", true);
            var burn = Status("Burn", true);
            var shield = Status("Shield", false, new AbsorbDamage());
            var model = Model(0.5f, Hero(Unit(Team.Heroes), null, new HealCleanseTrait(), new OverflowShieldTrait { shield = shield }), Hero(Unit(Team.Heroes), 90));
            var ally = model.Heroes[1];
            model.State.ApplyStatus(Team.Enemies, ally, Apply(weaken, 3));
            model.State.ApplyStatus(Team.Enemies, ally, Apply(burn, 3));

            model.State.Heal(model.Heroes[0], ally, 30, null);

            Assert.AreEqual(1, ally.ActiveStatuses.Count(s => s.Definition.harmful));
            Assert.AreEqual(20, ally.ActiveStatuses.Single(s => s.Definition == shield).Points);
        }

        [Test]
        public void HealingReceived_RaisesEveryHeal()
        {
            var model = Model(0.5f, Hero(Unit(Team.Heroes), 10, new StatTrait { modifiers = new[] { new StatModifier(StatType.HealingTaken, multiply: 0.5f) } }));

            model.State.Heal(model.Heroes[0], model.Heroes[0], 20, null);
            Assert.AreEqual(40, model.Heroes[0].Health);

            model.State.HealPercent(model.Heroes[0], 0.2f);
            Assert.AreEqual(70, model.Heroes[0].Health);
        }

        [Test]
        public void TheFirstFallenAlly_ReturnsOnce()
        {
            var model = Model(0.5f, Hero(Unit(Team.Heroes), null, new ReviveAllyTrait { fraction = 0.2f }), Hero(Unit(Team.Heroes)), Hero(Unit(Team.Heroes)));

            model.State.DealDamage(Team.Enemies, model.Heroes[1], 500);
            Assert.AreEqual(20, model.Heroes[1].Health);

            model.State.DealDamage(Team.Enemies, model.Heroes[2], 500);
            Assert.AreEqual(0, model.Heroes[2].Health);
        }

        [Test]
        public void TheFirstStun_IsResisted()
        {
            var stun = Status("Stun", true, new SkipTurn());
            var model = Model(0.5f, Hero(Unit(Team.Heroes), null, new ResistStatusTrait { status = stun }));
            var hero = model.Heroes[0];

            model.State.TryApplyStatus(model.Enemies[0], hero, Apply(stun));
            Assert.IsFalse(hero.Statuses.Has(stun));

            model.State.TryApplyStatus(model.Enemies[0], hero, Apply(stun));
            Assert.IsTrue(hero.Statuses.Has(stun));
        }
    }
}
