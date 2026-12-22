using System;
using System.Collections.Generic;
using System.Linq;
using Featherguard.Core;

namespace Featherguard.Battle
{
    public enum BattlePhase { NotStarted, AwaitingInput, AwaitingBlock, Finished }

    public sealed class BattleModel
    {
        const int MaxSteps = 10000;

        readonly BattleSetup setup;
        readonly BattleLog log = new();
        readonly ActionResolver resolver;
        readonly StatusTicker ticker;
        readonly WaveSpawner waves;
        readonly BossPhases bosses;
        readonly EnemyTurn enemyTurn;
        readonly PotionResolver potions;

        public BattleState State { get; }
        public RageMeter Rage => State.Rage;
        public Squad Heroes => State.Heroes;
        public Squad Enemies => State.Enemies;
        public BattlePhase Phase { get; private set; }
        public bool AwaitingInput => Phase == BattlePhase.AwaitingInput;
        public bool AwaitingBlock => Phase == BattlePhase.AwaitingBlock;
        public bool IsFinished => Phase == BattlePhase.Finished;
        public int Turn { get; private set; }
        public BattleResult Result { get; private set; }
        public PotionPouch Potions { get; }

        public event Action<BattleUnit> EnemyKilled;
        public event Action<PotionDefinition> PotionSpent;

        public BattleModel(BattleSetup setup, BattleRules rules, IRandomSource random, IEnemyBrain brain = null)
        {
            this.setup = setup;
            State = new BattleState(rules, random, log, setup.StartRage);
            State.UnitKilled += unit =>
            {
                if (unit.Team == Team.Enemies) EnemyKilled?.Invoke(unit);
            };
            resolver = new ActionResolver(State);
            ticker = new StatusTicker(State);
            waves = new WaveSpawner(State, setup);
            State.Summoner = waves;
            bosses = new BossPhases(State, waves);
            enemyTurn = new EnemyTurn(State, resolver, ticker, bosses, brain ?? new DefaultEnemyBrain(random), log, setup.AwaitBlocks);
            potions = new PotionResolver(State);
            Potions = new PotionPouch(setup.Potions);
        }

        public IReadOnlyList<BattleEvent> Start()
        {
            if (Phase != BattlePhase.NotStarted) throw new InvalidOperationException("Battle already started.");
            for (int i = 0; i < setup.Heroes.Count && i < State.Rules.heroSlotCount; i++)
            {
                var loadout = setup.Heroes[i];
                State.Spawn(loadout.Definition, i, loadout.Modifiers, loadout.Health, traits: loadout.Traits, level: loadout.Level, talents: loadout.Talents);
            }
            waves.SpawnNext();
            BeginPlayerTurn();
            State.StartTraits();
            Advance();
            return log.Flush();
        }

        public IEnumerable<AbilityDefinition> AbilitiesOf(BattleUnit hero)
        {
            if (hero.Attack != null) yield return hero.Attack;
            if (hero.Support != null) yield return hero.Support;
            if (hero.Special != null && Rage.Ready) yield return hero.Special;
        }

        public bool CanCommand(BattleUnit hero) => AwaitingInput && hero != null && hero.Team == Team.Heroes && hero.CanAct;

        public bool CanUse(BattleUnit hero, AbilityDefinition ability, BattleUnit target)
        {
            if (!CanCommand(hero) || ability == null || !AbilitiesOf(hero).Contains(ability)) return false;
            return ability.TargetsAll || Targeting.IsValid(hero, ability, target, State.AlliesOf(hero), State.OpponentsOf(hero));
        }

        public bool IsBlockedByTaunt(BattleUnit hero, AbilityDefinition ability, BattleUnit target) =>
            CanCommand(hero) && ability != null && AbilitiesOf(hero).Contains(ability) && Targeting.IsBlockedByTaunt(hero, ability, target, State.OpponentsOf(hero));

        public IEnumerable<BattleUnit> Candidates(BattleUnit hero, AbilityDefinition ability) =>
            Targeting.Candidates(hero, ability, State.AlliesOf(hero), State.OpponentsOf(hero));

        public bool IsTimed(BattleUnit hero, AbilityDefinition ability) =>
            hero != null && ability != null && (ability.alwaysTimed || ability.IsDamaging && ability != hero.Special);

        public IReadOnlyList<BattleEvent> Act(BattleUnit hero, AbilityDefinition ability, BattleUnit target, TimingResult timing = TimingResult.Miss)
        {
            if (!CanUse(hero, ability, target)) return Array.Empty<BattleEvent>();
            if (ability == hero.Special)
                State.ConsumeRage();
            hero.SpendAction();
            resolver.Execute(hero, ability, target, IsTimed(hero, ability) ? ActionTiming.ForAttack(timing) : ActionTiming.None);
            bosses.Check();
            Advance();
            return log.Flush();
        }

        public bool CanUsePotion(PotionDefinition potion, BattleUnit target) =>
            AwaitingInput && potion != null && Potions.Count(potion) > 0 && PotionTargeting.IsValid(potion, target, Heroes, Enemies);

        public IEnumerable<BattleUnit> PotionCandidates(PotionDefinition potion) =>
            potion != null ? PotionTargeting.Candidates(potion, Heroes, Enemies) : Enumerable.Empty<BattleUnit>();

        public IReadOnlyList<BattleEvent> UsePotion(PotionDefinition potion, BattleUnit target)
        {
            if (!CanUsePotion(potion, target)) return Array.Empty<BattleEvent>();
            Potions.Take(potion);
            PotionSpent?.Invoke(potion);
            potions.Use(potion, target);
            bosses.Check();
            Advance();
            return log.Flush();
        }

        public IReadOnlyList<BattleEvent> Block(TimingResult timing)
        {
            if (!AwaitingBlock) return Array.Empty<BattleEvent>();
            enemyTurn.Block(timing);
            Advance();
            return log.Flush();
        }

        public IReadOnlyList<BattleEvent> SkipWave()
        {
            if (!AwaitingInput) return Array.Empty<BattleEvent>();
            foreach (var enemy in Enemies.Living.ToList())
                State.Fell(enemy);
            Advance();
            return log.Flush();
        }

        public IReadOnlyList<BattleEvent> End(bool victory)
        {
            if (IsFinished || Phase == BattlePhase.NotStarted) return Array.Empty<BattleEvent>();
            Finish(victory);
            return log.Flush();
        }

        void Advance()
        {
            for (int step = 0; step < MaxSteps; step++)
            {
                if (enemyTurn.Active)
                {
                    if (enemyTurn.Continue())
                    {
                        Phase = BattlePhase.AwaitingBlock;
                        return;
                    }
                    if (CheckFinished()) return;
                    if (!Enemies.AnyAlive)
                        waves.SpawnNext();
                    BeginPlayerTurn();
                    continue;
                }

                if (Enemies.AnyAlive && Heroes.Any(h => h.CanAct))
                {
                    Phase = BattlePhase.AwaitingInput;
                    return;
                }

                ticker.EndTurn(Heroes);
                if (CheckFinished()) return;
                if (!Enemies.AnyAlive)
                {
                    waves.SpawnNext();
                    BeginPlayerTurn();
                    continue;
                }

                enemyTurn.Begin();
            }
            throw new InvalidOperationException("Battle did not reach a decision point.");
        }

        void BeginPlayerTurn()
        {
            Turn++;
            log.Emit(new TurnStarted { Team = Team.Heroes });
            ticker.BeginTurn(Heroes);
            foreach (var hero in Heroes)
                hero.BeginTurn();
        }

        bool CheckFinished()
        {
            bool defeat = !Heroes.AnyAlive;
            bool victory = !defeat && !Enemies.AnyAlive && !waves.HasNextWave;
            if (!defeat && !victory) return false;
            Finish(victory);
            return true;
        }

        void Finish(bool victory)
        {
            Phase = BattlePhase.Finished;
            Result = new BattleResult { Victory = victory, Heroes = Heroes.Snapshot() };
            log.Emit(new BattleEnded { Victory = victory });
        }
    }
}
