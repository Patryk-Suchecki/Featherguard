using System;
using System.Collections.Generic;
using System.Linq;

namespace Featherguard.Battle
{
    public readonly struct DamageOutcome
    {
        public readonly int Dealt;
        public readonly int Absorbed;

        public DamageOutcome(int dealt, int absorbed)
        {
            Dealt = dealt;
            Absorbed = absorbed;
        }
    }

    public sealed class BattleUnit
    {
        readonly StatBlock stats;
        readonly HashSet<ItemTrait> spent = new();
        AbilitySet learned;
        BattleUnit chosenTarget;
        int turnsCharged;

        public UnitDefinition Definition { get; }
        public Team Team => Definition.team;
        public int Slot { get; }
        public int SlotSize => Definition.slotSize;
        public int Level { get; internal set; } = 1;
        public int Health { get; private set; }
        public int MaxHealth => Math.Max(1, (int)Math.Round(Stat(StatType.MaxHealth)));
        public float HealthFraction => (float)Health / MaxHealth;
        public bool IsAlive => Health > 0;
        public AbilityDefinition Attack => learned != null ? learned.Attack : Definition.attack;
        public AbilityDefinition Support => learned != null ? learned.Support : Definition.support;
        public AbilityDefinition Special => learned != null ? learned.Special : Definition.special;
        public IReadOnlyList<TalentDefinition> Talents { get; private set; } = Array.Empty<TalentDefinition>();
        public bool HasActed { get; internal set; }
        public int ExtraActions { get; internal set; }
        public bool LostTurn { get; private set; }
        public int TurnsTaken { get; internal set; }
        public int SpecialWait { get; internal set; }
        public int ActionsLeftThisTurn { get; internal set; }
        public bool Enraged { get; internal set; }
        public AbilityDefinition Charged { get; private set; }
        public int StrikesIn => turnsCharged == 0 ? 0 : Charged.chargeTurns - turnsCharged + 1;
        public BattleUnit AimedAt => turnsCharged == 0 || Charged.TargetsAll ? null : TauntedBy ?? ChosenTarget;
        public BattleUnit ChosenTarget => chosenTarget != null && chosenTarget.IsAlive ? chosenTarget : null;
        public IReadOnlyList<ItemTrait> Traits { get; private set; } = Array.Empty<ItemTrait>();
        public StatusContainer Statuses { get; } = new();
        public IReadOnlyList<ActiveStatus> ActiveStatuses => Statuses.All;
        public bool SkipsTurn => Statuses.Any(s => s.SkipsTurn);
        public bool ForcesTargeting => Statuses.Any(s => s.ForcesTargeting);
        public BattleUnit TauntedBy => Statuses.All.Where(s => s.Definition.AimsAtSource).Select(s => s.SourceUnit).FirstOrDefault(u => u != null && u.IsAlive);
        public bool Hidden => Statuses.Any(s => s.Hides);
        public bool OffField => Statuses.Any(s => s.LeavesField);
        public bool ActsLast => Statuses.Any(s => s.ActsLast);
        public bool CanAct => IsAlive && !HasActed;

        public event Action Changed;

        public BattleUnit(UnitDefinition definition, StatBlock statBlock, int slot)
        {
            Definition = definition;
            stats = statBlock;
            Slot = slot;
            SpecialWait = definition.ai.firstSpecialAfter;
            Health = MaxHealth;
            Statuses.Changed += NotifyChanged;
        }

        public float Stat(StatType stat) => stats.Get(stat, Statuses.Modifiers);

        public void AddModifier(StatModifier modifier)
        {
            stats.Add(modifier);
            Health = Math.Min(Health, MaxHealth);
            NotifyChanged();
        }

        public void AddTraits(IEnumerable<ItemTrait> traits)
        {
            Traits = traits.Where(t => t != null).ToList();
            foreach (var modifier in Traits.SelectMany(t => t.Modifiers))
                AddModifier(modifier);
        }

        internal void Learn(IReadOnlyList<TalentDefinition> talents)
        {
            if (talents.Count == 0) return;
            Talents = talents;
            learned = new AbilitySet(Definition, talents);
            AddTraits(Traits.Concat(talents.SelectMany(t => t.traits)));
        }

        internal void BeginTurn()
        {
            ExtraActions = 0;
            LostTurn = SkipsTurn;
            HasActed = LostTurn;
        }

        internal void SpendAction()
        {
            if (ExtraActions > 0) ExtraActions--;
            else HasActed = true;
        }

        internal void GiveAction()
        {
            if (HasActed) HasActed = false;
            else ExtraActions++;
        }

        internal void RegainTurn()
        {
            if (!LostTurn || SkipsTurn) return;
            LostTurn = false;
            HasActed = false;
        }

        public bool Spend(ItemTrait trait) => spent.Add(trait);

        public void SetHealth(int value)
        {
            Health = Math.Clamp(value, 0, MaxHealth);
            NotifyChanged();
        }

        internal void AimAt(BattleUnit target)
        {
            chosenTarget = target;
            NotifyChanged();
        }

        internal bool FinishCharging(AbilityDefinition ability)
        {
            if (Charged != ability) turnsCharged = 0;
            Charged = ability;
            bool ready = turnsCharged >= ability.chargeTurns;
            turnsCharged = ready ? 0 : turnsCharged + 1;
            NotifyChanged();
            return ready;
        }

        public DamageOutcome TakeDamage(float amount)
        {
            int total = Math.Max(0, (int)Math.Round(amount * Stat(StatType.DamageTaken)));
            int absorbed = Statuses.Absorb(total);
            int dealt = Math.Min(total - absorbed, Health);
            Health -= dealt;
            NotifyChanged();
            return new DamageOutcome(dealt, absorbed);
        }

        public int ApplyHeal(int amount)
        {
            if (!IsAlive) return 0;
            amount = Math.Clamp(amount, 0, MaxHealth - Health);
            Health += amount;
            NotifyChanged();
            return amount;
        }

        public UnitSnapshot Snapshot() => new()
        {
            Health = Health,
            MaxHealth = MaxHealth,
            StrikesIn = StrikesIn,
            AimedAt = AimedAt,
            Statuses = Statuses.All.Select(s => new StatusSnapshot(s.Definition, s.Turns, s.Stacks, s.Points)).ToList(),
        };

        void NotifyChanged() => Changed?.Invoke();
    }
}
