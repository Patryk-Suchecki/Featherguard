using System;
using System.Collections.Generic;
using System.Linq;

namespace Featherguard.Battle
{
    public sealed class EnemyTurn
    {
        readonly BattleState state;
        readonly ActionResolver resolver;
        readonly StatusTicker ticker;
        readonly BossPhases bosses;
        readonly IEnemyBrain brain;
        readonly BattleLog log;
        readonly bool awaitBlocks;
        readonly Queue<BattleUnit> queue = new();
        BattleUnit acting;
        int actionsLeft;
        EnemyDecision? pending;

        public EnemyTurn(BattleState state, ActionResolver resolver, StatusTicker ticker, BossPhases bosses, IEnemyBrain brain, BattleLog log, bool awaitBlocks)
        {
            this.state = state;
            this.resolver = resolver;
            this.ticker = ticker;
            this.bosses = bosses;
            this.brain = brain;
            this.log = log;
            this.awaitBlocks = awaitBlocks;
            state.UnitKilled += _ => Reaim();
            state.UnitHid += _ => Reaim();
        }

        public bool Active { get; private set; }

        public void Begin()
        {
            log.Emit(new TurnStarted { Team = Team.Enemies });
            ticker.BeginTurn(state.Enemies);
            queue.Clear();
            foreach (var enemy in state.Enemies.Snapshot().OrderBy(e => e.ActsLast))
                queue.Enqueue(enemy);
            acting = null;
            Active = true;
        }

        public bool Continue()
        {
            while (true)
            {
                if (acting != null && (actionsLeft == 0 || !acting.IsAlive || !state.Heroes.AnyAlive))
                    FinishActing();
                if (acting == null && (!state.Heroes.AnyAlive || !NextActing()))
                {
                    ticker.EndTurn(state.Enemies);
                    Active = false;
                    return false;
                }

                actionsLeft--;
                acting.ActionsLeftThisTurn = actionsLeft;
                var decision = brain.Decide(acting, state);
                if (StillCharging(ref decision)) continue;
                bool hasTarget = decision.Ability.TargetsAll || decision.Target != null;
                if (awaitBlocks && decision.Ability.IsDamaging && hasTarget)
                {
                    pending = decision;
                    log.Emit(new EnemyWindup { Actor = acting, Ability = decision.Ability, Target = decision.Target });
                    return true;
                }
                Execute(decision, ActionTiming.None);
                bosses.Check();
            }
        }

        public void Block(TimingResult timing)
        {
            if (pending == null) throw new InvalidOperationException("No enemy action awaits a block.");
            var decision = pending.Value;
            pending = null;
            Execute(decision, ActionTiming.ForBlock(timing));
            bosses.Check();
        }

        bool StillCharging(ref EnemyDecision decision)
        {
            var ability = decision.Ability;
            if (ability.chargeTurns == 0) return false;
            var aimedAt = acting.AimedAt;
            if (acting.FinishCharging(ability))
            {
                if (aimedAt != null) decision = new EnemyDecision(ability, aimedAt);
                return false;
            }
            if (acting.StrikesIn == ability.chargeTurns)
                acting.AimAt(brain.ChooseTarget(acting, ability, state));
            log.Emit(new Charging { Unit = acting, Ability = ability, Target = acting.AimedAt, StrikesIn = acting.StrikesIn });
            actionsLeft = 0;
            return true;
        }

        void Reaim()
        {
            foreach (var enemy in state.Enemies.Living.Where(e => e.StrikesIn > 0).ToList())
                enemy.AimAt(enemy.ChosenTarget is { Hidden: false } target ? target : brain.ChooseTarget(enemy, enemy.Charged, state));
        }

        void Execute(EnemyDecision decision, ActionTiming timing)
        {
            if (decision.Ability == acting.Special) WaitForSpecial();
            resolver.Execute(acting, decision.Ability, decision.Target, timing);
        }

        void WaitForSpecial()
        {
            var special = acting.Special;
            foreach (var enemy in state.Enemies.Where(e => e == acting || acting.Definition.ai.sharedSpecial && e.Special == special))
                enemy.SpecialWait = enemy.Definition.ai.specialEvery;
        }

        bool NextActing()
        {
            while (queue.Count > 0)
            {
                var enemy = queue.Dequeue();
                if (!enemy.IsAlive || enemy.SkipsTurn) continue;
                acting = enemy;
                actionsLeft = Math.Max(1, enemy.Definition.ai.actionsPerTurn);
                return true;
            }
            return false;
        }

        void FinishActing()
        {
            acting.ActionsLeftThisTurn = 0;
            acting.TurnsTaken++;
            acting.SpecialWait--;
            acting = null;
        }
    }
}
