using System.Collections.Generic;
using System.Linq;
using Featherguard.Battle;
using NUnit.Framework;
using UnityEngine;

namespace Featherguard.Tests
{
    public class TalentTests
    {
        static StatusDefinition Status(params StatusBehaviour[] behaviours)
        {
            var status = ScriptableObject.CreateInstance<StatusDefinition>();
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

        static AbilityEffect Damage(int power) => new DamageEffect { power = power };

        static AbilityEffect Give(StatusDefinition status, int turns = 1, int potency = 0, bool onSelf = false) =>
            new ApplyStatusEffect { application = new StatusApplication { status = status, turns = turns, potency = potency, onSelf = onSelf } };

        static UnitDefinition Unit(Team team, AbilityDefinition attack, AbilityDefinition support = null, AbilityDefinition special = null, int health = 1000)
        {
            var unit = ScriptableObject.CreateInstance<UnitDefinition>();
            unit.team = team;
            unit.maxHealth = health;
            unit.attack = attack;
            unit.support = support;
            unit.special = special;
            unit.ai.supportChance = 0f;
            return unit;
        }

        static TalentDefinition Talent(params AbilityChange[] changes)
        {
            var talent = ScriptableObject.CreateInstance<TalentDefinition>();
            talent.changes = changes;
            return talent;
        }

        static TalentDefinition Talent(ItemTrait trait)
        {
            var talent = ScriptableObject.CreateInstance<TalentDefinition>();
            talent.traits = new[] { trait };
            return talent;
        }

        static HeroLoadout Hero(UnitDefinition definition, params TalentDefinition[] talents) => new() { Definition = definition, Talents = talents };

        static BattleModel Model(float roll, IEnumerable<UnitDefinition> enemies, params HeroLoadout[] heroes)
        {
            var rules = ScriptableObject.CreateInstance<BattleRules>();
            rules.baseCritChance = 0f;
            rules.damageVariance = 0f;
            var encounter = ScriptableObject.CreateInstance<EncounterDefinition>();
            encounter.waves = new[] { new EncounterDefinition.Wave { enemies = enemies.ToArray() } };
            var model = new BattleModel(new BattleSetup { Encounter = encounter, Heroes = heroes, StartRage = rules.maxRage }, rules, new FakeRandom(roll));
            model.Start();
            return model;
        }

        static IEnumerable<UnitDefinition> Enemies(int count, int power = 10) =>
            Enumerable.Range(0, count).Select(_ => Unit(Team.Enemies, Ability(AbilityTarget.Enemy, Damage(power))));

        static int Lost(BattleUnit unit) => unit.MaxHealth - unit.Health;

        [Test]
        public void ChangeHits_RepeatsTheAttackWeaker()
        {
            var attack = Ability(AbilityTarget.Enemy, Damage(30));
            var model = Model(0.5f, Enemies(1), Hero(Unit(Team.Heroes, attack), Talent(new ChangeHits { hits = 2, hitDamage = 0.8f })));

            model.Act(model.Heroes[0], model.Heroes[0].Attack, model.Enemies[0]);

            Assert.AreEqual(48, Lost(model.Enemies[0]));
            Assert.AreEqual(1, attack.hits);
            Assert.AreSame(attack, model.Heroes[0].Attack.Original);
        }

        [TestCase(5, 3)]
        [TestCase(2, 2)]
        [TestCase(1, 1)]
        public void HitRandomEnemies_HitsThatManyDifferentEnemies(int enemies, int hit)
        {
            var hero = Unit(Team.Heroes, Ability(AbilityTarget.Enemy, Damage(1)), special: Ability(AbilityTarget.Enemy, Damage(50)));
            var model = Model(0.5f, Enemies(enemies), Hero(hero, Talent(new HitRandomEnemies { slot = AbilitySlot.Rage, count = 3 })));

            model.Act(model.Heroes[0], model.Heroes[0].Special, null);

            Assert.AreEqual(hit, model.Enemies.Count(e => Lost(e) == 50));
        }

        [Test]
        public void FocusOneAlly_GivesTheOtherStatusToOneHero()
        {
            var small = Status();
            var big = Status();
            var hero = Unit(Team.Heroes, Ability(AbilityTarget.Enemy, Damage(1)), Ability(AbilityTarget.AllAllies, Give(small, 2)));
            var model = Model(0.5f, Enemies(1), Hero(hero, Talent(new FocusOneAlly { slot = AbilitySlot.Support, replaced = small, status = big })), Hero(Unit(Team.Heroes, hero.attack)));

            model.Act(model.Heroes[0], model.Heroes[0].Support, model.Heroes[1]);

            Assert.IsTrue(model.Heroes[1].Statuses.Has(big));
            Assert.IsEmpty(model.Heroes[0].ActiveStatuses);
            Assert.AreSame(small, hero.support.StatusesOnTarget.Single());
        }

        [Test]
        public void Wake_GivesAStunnedHeroTheirTurnBack()
        {
            var stun = Status(new SkipTurn());
            var attack = Ability(AbilityTarget.Enemy, Damage(1));
            var shouter = Unit(Team.Heroes, attack, Ability(AbilityTarget.AllAllies, new WakeEffect { status = stun }));
            var enemy = Unit(Team.Enemies, Ability(AbilityTarget.Enemy, Damage(1), Give(stun)));
            var model = Model(0.5f, new[] { enemy }, Hero(Unit(Team.Heroes, attack)), Hero(shouter));
            var victim = model.Heroes.First();
            var other = model.Heroes[1];
            model.Act(victim, attack, model.Enemies[0]);
            model.Act(other, attack, model.Enemies[0]);
            if (!victim.SkipsTurn) (victim, other) = (other, victim);
            Assume.That(other.Support != null);
            Assert.IsFalse(model.CanCommand(victim));

            model.Act(other, other.Support, null);

            Assert.IsTrue(model.CanCommand(victim));
        }

        [Test]
        public void Wake_DoesNotLetAHeroActTwice()
        {
            var attack = Ability(AbilityTarget.Enemy, Damage(1));
            var shouter = Unit(Team.Heroes, attack, Ability(AbilityTarget.AllAllies, new WakeEffect { status = Status(new SkipTurn()) }));
            var model = Model(0.5f, Enemies(1), Hero(Unit(Team.Heroes, attack)), Hero(shouter), Hero(Unit(Team.Heroes, attack)));
            model.Act(model.Heroes[0], attack, model.Enemies[0]);

            model.Act(model.Heroes[1], shouter.support, null);

            Assert.IsFalse(model.CanCommand(model.Heroes[0]));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ExtraTurn_LetsAnotherHeroActOnceMore(bool alreadyActed)
        {
            var attack = Ability(AbilityTarget.Enemy, Damage(10));
            var caller = Unit(Team.Heroes, attack, Ability(AbilityTarget.Ally, new OrderAttackEffect()));
            var talent = Talent(new ReplaceEffects { slot = AbilitySlot.Support, effects = new AbilityEffect[] { new ExtraTurnEffect() }, othersOnly = true });
            var model = Model(0.5f, Enemies(1, 0), Hero(caller, talent), Hero(Unit(Team.Heroes, attack)), Hero(Unit(Team.Heroes, attack)));
            var (reina, ally) = (model.Heroes[0], model.Heroes[1]);
            if (alreadyActed) model.Act(ally, attack, model.Enemies[0]);
            Assert.IsFalse(model.CanUse(reina, reina.Support, reina));

            model.Act(reina, reina.Support, ally);
            while (model.CanCommand(ally)) model.Act(ally, attack, model.Enemies[0]);

            Assert.AreEqual(20, Lost(model.Enemies[0]));
        }

        [Test]
        public void OrderedAttack_CanRepeat()
        {
            var attack = Ability(AbilityTarget.Enemy, Damage(10));
            var caller = Unit(Team.Heroes, attack, Ability(AbilityTarget.Ally, new OrderAttackEffect()));
            var talent = Talent(new ReplaceEffects { slot = AbilitySlot.Support, effects = new AbilityEffect[] { new OrderAttackEffect { times = 2 } } });
            var model = Model(0.5f, Enemies(1), Hero(caller, talent), Hero(Unit(Team.Heroes, attack)));

            model.Act(model.Heroes[0], model.Heroes[0].Support, model.Heroes[1]);

            Assert.AreEqual(20, Lost(model.Enemies[0]));
            Assert.IsTrue(model.CanCommand(model.Heroes[1]));
        }

        [Test]
        public void ChainTalents_ChangeTheSameAttackTogether()
        {
            var hero = Unit(Team.Heroes, Ability(AbilityTarget.Enemy, new ChainDamageEffect { power = 100, falloff = 0.6f }));
            var model = Model(0.5f, Enemies(2), Hero(hero, Talent(new ChangeChain { extraFalloff = 0.2f }), Talent(new ChangeChain { returnJumps = 2 })));

            model.Act(model.Heroes[0], model.Heroes[0].Attack, model.Enemies[0]);

            Assert.AreEqual(100 + 64, Lost(model.Enemies[0]));
            Assert.AreEqual(80 + 51, Lost(model.Enemies[1]));
        }

        [Test]
        public void ReturningChain_HitsALoneEnemyAgain()
        {
            var hero = Unit(Team.Heroes, Ability(AbilityTarget.Enemy, new ChainDamageEffect { power = 100, falloff = 0.5f }));
            var model = Model(0.5f, Enemies(1), Hero(hero, Talent(new ChangeChain { returnJumps = 2 })));

            model.Act(model.Heroes[0], model.Heroes[0].Attack, model.Enemies[0]);

            Assert.AreEqual(175, Lost(model.Enemies[0]));
        }

        [Test]
        public void HiddenHero_IsNotTargetedUnlessAlone()
        {
            var veil = Status(new Hide());
            var attack = Ability(AbilityTarget.Enemy, Damage(0));
            var mage = Unit(Team.Heroes, attack, Ability(AbilityTarget.Ally, Give(veil, onSelf: true)));
            var enemies = Enemies(5).ToList();

            var pair = Model(0.01f, enemies, Hero(mage), Hero(Unit(Team.Heroes, attack)));
            pair.Act(pair.Heroes[0], mage.support, pair.Heroes[0]);
            pair.Act(pair.Heroes[1], attack, pair.Enemies[0]);
            Assert.AreEqual(0, Lost(pair.Heroes[0]));
            Assert.AreEqual(50, Lost(pair.Heroes[1]));

            var alone = Model(0.01f, enemies, Hero(mage));
            alone.Act(alone.Heroes[0], mage.support, alone.Heroes[0]);
            Assert.AreEqual(50, Lost(alone.Heroes[0]));
        }

        [Test]
        public void HidingHero_SendsAChargedStrikeToAnother()
        {
            var veil = Status(new Hide());
            var attack = Ability(AbilityTarget.Enemy, Damage(0));
            var mage = Unit(Team.Heroes, attack, Ability(AbilityTarget.Ally, Give(veil, onSelf: true)));
            var strike = Ability(AbilityTarget.Enemy, Damage(100));
            strike.chargeTurns = 1;
            var model = Model(0.01f, new[] { Unit(Team.Enemies, strike) }, Hero(mage), Hero(Unit(Team.Heroes, attack)));
            model.Act(model.Heroes[0], attack, model.Enemies[0]);
            model.Act(model.Heroes[1], attack, model.Enemies[0]);
            Assert.AreSame(model.Heroes[0], model.Enemies[0].AimedAt);

            model.Act(model.Heroes[0], mage.support, model.Heroes[0]);
            Assert.AreSame(model.Heroes[1], model.Enemies[0].AimedAt);
            model.Act(model.Heroes[1], attack, model.Enemies[0]);

            Assert.AreEqual(0, Lost(model.Heroes[0]));
            Assert.AreEqual(100, Lost(model.Heroes[1]));
        }

        [Test]
        public void StatusShield_ComesWithTheStatus()
        {
            var thorns = Status(new Retaliate());
            var shield = Status(new AbsorbDamage());
            var attack = Ability(AbilityTarget.Enemy, Damage(0));
            var warden = Unit(Team.Heroes, attack, Ability(AbilityTarget.Ally, Give(thorns, 2, 8)));
            var model = Model(0.5f, Enemies(1), Hero(warden, Talent(new StatusShieldTrait { status = thorns, shield = shield, points = 10 })), Hero(Unit(Team.Heroes, attack)));

            model.Act(model.Heroes[0], warden.support, model.Heroes[1]);

            Assert.AreEqual(10, model.Heroes[1].Statuses.ShieldPoints);
        }

        [Test]
        public void ThornsOnAnAlly_HealTheHeroWhoGaveThem()
        {
            var thorns = Status(new Retaliate());
            var attack = Ability(AbilityTarget.Enemy, Damage(0));
            var warden = Unit(Team.Heroes, attack, Ability(AbilityTarget.AllAllies, Give(thorns, 2, 8)));
            var setup = Hero(warden, Talent(new RetaliationHealTrait { status = thorns }));
            setup.Health = 500;
            var model = Model(0.99f, Enemies(1), setup, Hero(Unit(Team.Heroes, attack)));

            model.Act(model.Heroes[0], warden.support, null);
            model.Act(model.Heroes[1], attack, model.Enemies[0]);

            Assert.AreEqual(10, Lost(model.Heroes[1]));
            Assert.AreEqual(508, model.Heroes[0].Health);
        }

        [TestCase(0.1f, true)]
        [TestCase(0.5f, false)]
        public void ThornsCanStunTheAttackerForItsNextTurn(float roll, bool stunned)
        {
            var thorns = Status(new Retaliate());
            var stun = Status(new SkipTurn());
            var attack = Ability(AbilityTarget.Enemy, Damage(0));
            var warden = Unit(Team.Heroes, attack, Ability(AbilityTarget.Ally, Give(thorns, 2, 8)));
            var trait = new RetaliationStatusTrait { status = thorns, chance = 0.2f, applications = new[] { new StatusApplication { status = stun } } };
            var model = Model(roll, Enemies(1), Hero(warden, Talent(trait)));

            model.Act(model.Heroes[0], warden.support, model.Heroes[0]);

            Assert.AreEqual(stunned, model.Enemies[0].SkipsTurn);
        }
    }
}
