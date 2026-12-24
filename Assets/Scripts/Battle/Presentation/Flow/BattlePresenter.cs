using System;
using System.Collections;
using System.Collections.Generic;
using Featherguard.Feedback;
using UnityEngine;

namespace Featherguard.Battle.Presentation
{
    public sealed class BattlePresenter
    {
        readonly BattleEventRouter router;
        readonly UnitStage stage;
        readonly ActionPlayback actions;

        public RageMeter Rage { get; }
        public IEnumerable<UnitView> Views => stage.Views;

        public event Action<UnitView> UnitDefeated
        {
            add => stage.UnitDefeated += value;
            remove => stage.UnitDefeated -= value;
        }

        public BattlePresenter(BattlePresentationConfig config, UnitViewFactory factory, BattleVisuals visuals, IBattleView view, ICombatFeedback feedback, MonoBehaviour host, RageMeter rage)
        {
            Rage = new RageMeter(rage.Max, rage.Value);
            router = new BattleEventRouter(host);
            stage = new UnitStage(config, factory, visuals.Statuses, view, feedback, host);
            stage.Register(router);
            new BattleAnnouncer(config, view, feedback, stage, Rage).Register(router);
            actions = new ActionPlayback(config, visuals, view, feedback, host, stage, router);
            actions.Register();
            new PotionPlayback(config, view, feedback, stage).Register(router);
        }

        public UnitView ViewOf(BattleUnit unit) => stage.ViewOf(unit);

        public IEnumerator WindUp(EnemyWindup windup, IEnumerable<BattleUnit> targets) => actions.WindUp(windup, targets);

        public IEnumerator Play(IReadOnlyList<BattleEvent> events) => router.Play(events);
    }
}
