using System;
using System.Collections.Generic;
using System.Linq;
using Featherguard.Core;

namespace Featherguard.Battle
{
    public sealed class BattleState
    {
        readonly Queue<(BattleUnit Unit, ActionTiming Timing)> orders = new();

        public BattleRules Rules { get; }
        public IRandomSource Random { get; }
        public BattleLog Log { get; }
        public RageMeter Rage { get; }
        internal bool InRageAction { get; set; }
        internal ISummoner Summoner { get; set; }
        public Squad Heroes { get; } = new(Team.Heroes);
        public Squad Enemies { get; } = new(Team.Enemies);

        public event Action<BattleUnit> UnitKilled;
        public event Action<BattleUnit> UnitHid;

        public BattleState(BattleRules rules, IRandomSource random, BattleLog log, float startRage)
        {
            Rules = rules;
            Random = random;
            Log = log;
            Rage = new RageMeter(rules.maxRage, startRage);
        }

        public Squad AlliesOf(BattleUnit unit) => unit.Team == Team.Heroes ? Heroes : Enemies;
        public Squad OpponentsOf(BattleUnit unit) => unit.Team == Team.Heroes ? Enemies : Heroes;

        public BattleUnit Spawn(UnitDefinition definition, int slot, IEnumerable<StatModifier> modifiers, int? health, bool summoned = false, IEnumerable<ItemTrait> traits = null, int level = 1, IReadOnlyList<TalentDefinition> talents = null)
        {
            var unit = new BattleUnit(definition, new StatBlock(definition.maxHealth, Rules.baseCritChance, Rules.baseCritDamage), slot);
            foreach (var modifier in modifiers)
                unit.AddModifier(modifier);
            if (definition.traits.Length > 0) traits = definition.traits.Concat(traits ?? Enumerable.Empty<ItemTrait>());
            if (definition.extraCritChance > 0f) unit.AddModifier(new StatModifier(StatType.CritChance, add: definition.extraCritChance));
            unit.Level = level;
            if (traits != null) unit.AddTraits(traits);
            if (talents != null) unit.Learn(talents);
            unit.SetHealth(health ?? unit.MaxHealth);
            unit.Changed += () => Log.Emit(new UnitChanged { Unit = unit, State = unit.Snapshot() });
            (unit.Team == Team.Heroes ? Heroes : Enemies).Add(unit);
            Log.Emit(new UnitSpawned { Unit = unit, State = unit.Snapshot(), Summoned = summoned });
            return unit;
        }

        public bool HasRoomFor(UnitDefinition definition) => Summoner != null && Summoner.HasRoomFor(definition);

        public bool Summon(UnitDefinition definition) => Summoner != null && Summoner.TrySummon(definition);

        public void OrderAttack(BattleUnit unit, ActionTiming timing) => orders.Enqueue((unit, timing));

        internal bool TryTakeOrder(out (BattleUnit Unit, ActionTiming Timing) order) => orders.TryDequeue(out order);

        public void StartTraits()
        {
            foreach (var hero in Heroes.Living.ToList())
            foreach (var trait in hero.Traits)
                trait.OnBattleStart(this, hero);
        }

        public void Remove(BattleUnit unit)
        {
            if (AlliesOf(unit).Remove(unit))
                Log.Emit(new UnitRemoved { Unit = unit });
        }

        public void AddRage(float amount)
        {
            bool wasReady = Rage.Ready;
            float before = Rage.Value;
            Rage.Add(amount);
            if (Rage.Value != before)
                Log.Emit(new RageChanged { Value = Rage.Value, Max = Rage.Max, BecameReady = !wasReady && Rage.Ready });
        }

        public void ConsumeRage()
        {
            Rage.Consume();
            Log.Emit(new RageChanged { Value = Rage.Value, Max = Rage.Max });
        }

        public int DealDamage(BattleUnit actor, BattleUnit target, int power, AbilityDefinition ability, ActionTiming timing = default, bool sureCrit = false)
        {
            if (!target.IsAlive) return 0;
            if (actor.Team != target.Team && target.Statuses.Any(s => s.Evades))
            {
                Log.Emit(new Evaded { Source = actor, Target = target });
                Retaliate(target, actor);
                target.Statuses.RemoveWhere(s => s.Evades);
                return 0;
            }
            float multiplier = (ability != null ? ability.hitDamage : 1f) * actor.Stat(StatType.Damage) * timing.DamageMultiplier(Rules);
            var roll = DamageCalculator.Roll(power, multiplier, sureCrit ? 1f : actor.Stat(StatType.CritChance) + target.Stat(StatType.CritChanceTaken), actor.Stat(StatType.CritDamage), Rules.damageVariance, Random);
            var shattering = target.Statuses.Shattering;
            var outcome = target.TakeDamage(roll.Amount);
            int dealt = outcome.Dealt;
            Log.Emit(new Damaged { Source = actor, Target = target, Ability = ability, Amount = dealt, Absorbed = outcome.Absorbed, Critical = roll.Critical });
            WakeFrom(target, outcome);
            if (!InRageAction) AddRage(dealt * (actor.Team == Team.Heroes ? Rules.heroRagePerDamage * actor.Stat(StatType.RageGain) : Rules.enemyRagePerDamage));
            if (roll.Critical && target.IsAlive)
                target.Statuses.RemoveWhere(s => s.ConsumedByCriticalHit);

            float lifesteal = actor.Stat(StatType.Lifesteal);
            if (lifesteal > 0f && actor.IsAlive)
            {
                int stolen = actor.ApplyHeal(Received(actor, dealt * lifesteal));
                if (stolen > 0) Log.Emit(new Healed { Target = actor, Amount = stolen });
            }
            if (actor != target && actor.Team != target.Team)
            {
                Retaliate(target, actor);
                Shatter(target, actor, shattering);
            }
            AskTraits(actor, target, ability);
            KillIfDead(target);
            return dealt;
        }

        public int Heal(BattleUnit actor, BattleUnit target, int power, AbilityDefinition ability, ActionTiming timing = default)
        {
            if (!target.IsAlive) return 0;
            int amount = Received(target, DamageCalculator.Heal(power, actor.Stat(StatType.Healing) * timing.SupportMultiplier(Rules)));
            int healed = target.ApplyHeal(amount);
            Log.Emit(new Healed { Target = target, Ability = ability, Amount = healed });
            int overflow = Math.Max(0, amount - healed);
            foreach (var trait in actor.Traits)
                trait.OnHeal(this, actor, target, overflow);
            return overflow;
        }

        public void TryApplyStatus(BattleUnit actor, BattleUnit target, StatusApplication application, ActionTiming timing = default)
        {
            if (application.status == null || !target.IsAlive || target.Statuses.Blocks(application.status)) return;
            if (application.condition == StatusCondition.PerfectTiming && timing.Attack != TimingResult.Perfect) return;
            if (Random.Value > application.chance) return;
            if (Resists(target, application.status)) return;
            int extra = actor.Traits.Sum(t => t.ExtraTurns(application.status));
            if (extra > 0) application = application.Longer(extra);
            int points = application.status.AbsorbsDamage ? (int)Math.Round(application.potency * actor.Stat(StatType.Healing) * timing.SupportMultiplier(Rules)) : 0;
            target.Statuses.Apply(application, target.Team == actor.Team, actor.Team, points, actor, InRageAction);
            Log.Emit(new StatusApplied { Target = target, Status = application.status });
            if (application.status.Hides) UnitHid?.Invoke(target);
            foreach (var trait in actor.Traits)
                trait.OnStatusGiven(this, actor, target, application.status);
        }

        public void GrantShield(BattleUnit actor, BattleUnit target, StatusDefinition shield, int turns, int points) =>
            GrantShield(actor.Team, target, shield, turns, points);

        public void GrantShield(Team source, BattleUnit target, StatusDefinition shield, int turns, int points)
        {
            if (shield == null || points <= 0 || !target.IsAlive) return;
            var application = new StatusApplication { status = shield, turns = turns };
            target.Statuses.Apply(application, target.Team == source, source, points);
            Log.Emit(new StatusApplied { Target = target, Status = shield });
        }

        public void ApplyStatus(Team source, BattleUnit target, StatusApplication application)
        {
            if (application.status == null || !target.IsAlive || target.Statuses.Blocks(application.status) || Resists(target, application.status)) return;
            target.Statuses.Apply(application, target.Team == source, source, application.potency);
            Log.Emit(new StatusApplied { Target = target, Status = application.status });
        }

        public void DealDamage(Team source, BattleUnit target, int power)
        {
            if (!target.IsAlive) return;
            var outcome = target.TakeDamage(power);
            Log.Emit(new Damaged { Target = target, Amount = outcome.Dealt, Absorbed = outcome.Absorbed });
            WakeFrom(target, outcome);
            if (!InRageAction) AddRage(outcome.Dealt * (source == Team.Heroes ? Rules.heroRagePerDamage : Rules.enemyRagePerDamage));
            KillIfDead(target);
        }

        public void PayHealth(BattleUnit unit, int cost)
        {
            if (!unit.IsAlive || cost <= 0) return;
            int paid = Math.Min(cost, unit.Health - 1);
            if (paid <= 0) return;
            unit.SetHealth(unit.Health - paid);
            Log.Emit(new Damaged { Target = unit, Amount = paid });
        }

        public void Restore(BattleUnit unit, int amount)
        {
            if (!unit.IsAlive || amount <= 0) return;
            int healed = unit.ApplyHeal(Received(unit, amount));
            if (healed > 0) Log.Emit(new Healed { Target = unit, Amount = healed });
        }

        public void HealPercent(BattleUnit target, float fraction)
        {
            if (!target.IsAlive) return;
            int healed = target.ApplyHeal(Received(target, target.MaxHealth * fraction));
            Log.Emit(new Healed { Target = target, Amount = healed });
        }

        public void Revive(BattleUnit unit, float fraction)
        {
            if (unit.IsAlive) return;
            unit.SetHealth(Math.Max(1, (int)Math.Round(unit.MaxHealth * fraction)));
            Log.Emit(new Revived { Unit = unit });
        }

        void Retaliate(BattleUnit holder, BattleUnit attacker)
        {
            int power = holder.Statuses.Potency(s => s.Retaliates);
            if (power <= 0 || !attacker.IsAlive) return;
            var outcome = attacker.TakeDamage(power);
            Log.Emit(new Damaged { Source = holder, Target = attacker, Amount = outcome.Dealt, Absorbed = outcome.Absorbed });
            foreach (var application in holder.Statuses.RetaliationStatuses)
                if (Random.Value <= application.chance)
                    StrikeBack(holder, attacker, application);
            foreach (var status in holder.ActiveStatuses.Where(s => s.Definition.Retaliates && s.SourceUnit != null && s.SourceUnit.IsAlive).ToList())
            foreach (var trait in status.SourceUnit.Traits)
                trait.OnRetaliated(this, status.SourceUnit, attacker, status.Definition, Math.Min(outcome.Dealt, status.DamagePerTurn));
            KillIfDead(attacker);
        }

        public void StrikeBack(BattleUnit source, BattleUnit attacker, StatusApplication application)
        {
            if (!attacker.IsAlive || application.status == null || attacker.Statuses.Blocks(application.status) || Resists(attacker, application.status)) return;
            attacker.Statuses.Apply(application, true, source.Team, sourceUnit: source);
            Log.Emit(new StatusApplied { Target = attacker, Status = application.status });
        }

        public void GiveAction(BattleUnit unit)
        {
            if (!unit.IsAlive || unit.SkipsTurn) return;
            unit.GiveAction();
            Log.Emit(new ActionGiven { Unit = unit });
        }

        public void Wake(BattleUnit unit, StatusDefinition status)
        {
            RemoveStatus(unit, status);
            unit.RegainTurn();
        }

        void Shatter(BattleUnit holder, BattleUnit attacker, IEnumerable<StatusDefinition> before)
        {
            int power = before.Where(s => !holder.Statuses.Has(s)).Sum(s => s.ShatterDamage);
            if (power <= 0 || !attacker.IsAlive) return;
            var outcome = attacker.TakeDamage(power);
            Log.Emit(new Damaged { Source = holder, Target = attacker, Amount = outcome.Dealt, Absorbed = outcome.Absorbed });
            KillIfDead(attacker);
        }

        public void DamageOverTime(BattleUnit unit, ActiveStatus status)
        {
            if (!unit.IsAlive) return;
            var outcome = unit.TakeDamage(status.DamagePerTurn);
            Log.Emit(new StatusTicked { Unit = unit, Status = status.Definition, Amount = outcome.Dealt, Absorbed = outcome.Absorbed });
            WakeFrom(unit, outcome);
            if (!status.FromRage) AddRage(outcome.Dealt * (status.Source == Team.Heroes ? Rules.heroRagePerDamage : Rules.enemyRagePerDamage));
            KillIfDead(unit);
        }

        public void RemoveStatus(BattleUnit unit, StatusDefinition status)
        {
            if (status == null || !unit.IsAlive || !unit.Statuses.Has(status)) return;
            unit.Statuses.RemoveWhere(s => s == status);
            Log.Emit(new Cleansed { Unit = unit });
        }

        public void Cleanse(BattleUnit unit)
        {
            if (!unit.IsAlive || !unit.Statuses.Any(s => s.harmful)) return;
            unit.Statuses.RemoveWhere(s => s.harmful);
            Log.Emit(new Cleansed { Unit = unit });
        }

        public void Unravel(BattleUnit unit)
        {
            if (!unit.IsAlive || !unit.Statuses.Any(s => !s.harmful)) return;
            unit.Statuses.RemoveWhere(s => !s.harmful);
            Log.Emit(new Unravelled { Unit = unit });
        }

        void WakeFrom(BattleUnit unit, DamageOutcome hit)
        {
            if (!unit.IsAlive || hit.Dealt <= 0 || !unit.Statuses.Any(s => s.ConsumedByDamage)) return;
            unit.Statuses.RemoveWhere(s => s.ConsumedByDamage);
            Log.Emit(new Woken { Unit = unit });
        }

        void AskTraits(BattleUnit actor, BattleUnit target, AbilityDefinition ability)
        {
            if (actor.Team == target.Team || !target.IsAlive) return;
            foreach (var trait in target.Traits)
                trait.OnHitTaken(this, target, actor);
            if (!actor.IsAlive || ability == null || ability != actor.Attack) return;
            foreach (var trait in actor.Traits)
                trait.OnAttackHit(this, actor, target);
        }

        static bool Resists(BattleUnit target, StatusDefinition status) => target.Traits.Any(t => t.Resists(target, status));

        static int Received(BattleUnit target, float healing) => (int)Math.Round(healing * target.Stat(StatType.HealingTaken));

        public void Fell(BattleUnit unit)
        {
            if (!unit.IsAlive) return;
            unit.SetHealth(0);
            KillIfDead(unit);
        }

        void FreeCaptivesOf(BattleUnit captor)
        {
            foreach (var captive in OpponentsOf(captor).Living.ToList())
            {
                var held = captive.ActiveStatuses.Where(s => s.Definition.EndsWithSource && s.SourceUnit == captor).Select(s => s.Definition).ToList();
                if (held.Count == 0) continue;
                captive.Statuses.RemoveWhere(held.Contains);
                captive.RegainTurn();
                Log.Emit(new Freed { Unit = captive });
            }
        }

        void KillIfDead(BattleUnit unit)
        {
            if (unit.IsAlive) return;
            unit.Statuses.Clear();
            Log.Emit(new Died { Unit = unit });
            FreeCaptivesOf(unit);
            UnitKilled?.Invoke(unit);
            foreach (var ally in AlliesOf(unit).Living.ToList())
            foreach (var trait in ally.Traits)
                trait.OnAllyFallen(this, ally, unit);
        }
    }
}
