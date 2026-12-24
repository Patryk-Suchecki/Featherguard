using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Featherguard.Feedback;
using UnityEngine;

namespace Featherguard.Battle.Presentation
{
    public sealed class UnitStage
    {
        static readonly Color DustColor = new(0.78f, 0.68f, 0.5f, 0.75f);

        readonly BattlePresentationConfig config;
        readonly UnitViewFactory factory;
        readonly VisualsLibrary<StatusDefinition, StatusVisuals> statuses;
        readonly IUnitListView view;
        readonly ICombatFeedback feedback;
        readonly MonoBehaviour host;
        readonly Dictionary<BattleUnit, UnitView> views = new();

        public IEnumerable<UnitView> Views => views.Values;

        public event Action<UnitView> UnitDefeated;

        public UnitStage(BattlePresentationConfig config, UnitViewFactory factory, VisualsLibrary<StatusDefinition, StatusVisuals> statuses, IUnitListView view, ICombatFeedback feedback, MonoBehaviour host)
        {
            this.config = config;
            this.factory = factory;
            this.statuses = statuses;
            this.view = view;
            this.feedback = feedback;
            this.host = host;
        }

        public UnitView ViewOf(BattleUnit unit) => unit != null && views.TryGetValue(unit, out var unitView) ? unitView : null;

        public void Register(BattleEventRouter router)
        {
            router.On<UnitSpawned>(Spawn);
            router.OnInstant<UnitRemoved>(Remove);
            router.OnInstant<UnitChanged>(e => ViewOf(e.Unit)?.Show(e.State, e.State.Statuses.Select(s => statuses.Of(s.Definition).sink).DefaultIfEmpty().Max()));
            router.OnInstant<Died>(ShowDeath);
        }

        IEnumerator Spawn(UnitSpawned e)
        {
            var home = config.SlotPosition(e.Unit.Team, e.Unit.Slot, e.Unit.SlotSize);
            var unitView = factory.Create(e.Unit, e.State, home + Vector3.up * config.spawnHeight);
            unitView.HomePosition = home;
            views[e.Unit] = unitView;
            view.UnitAdded(unitView);
            host.StartCoroutine(DropIn(unitView));
            yield return BattleEventRouter.Wait(e.Summoned ? config.summonInterval : config.spawnInterval);
        }

        IEnumerator DropIn(UnitView unit)
        {
            unit.Ring.ShowBase(false);
            feedback.Play(SfxId.Whoosh, 0.5f);
            yield return UnitMotion.DropTo(unit.transform, unit.HomePosition, config.dropTime);
            unit.Ring.ShowBase(true);
            feedback.Play(SfxId.Smash, 0.4f);
            feedback.Dust(unit.HomePosition, DustColor, unit.Radius * 1.3f);
            feedback.Shake(0.05f, 0.15f);
            yield return UnitMotion.Squash(unit.transform);
        }

        void Remove(UnitRemoved e)
        {
            var unitView = ViewOf(e.Unit);
            if (unitView == null) return;
            views.Remove(e.Unit);
            view.UnitRemoved(unitView);
            host.StartCoroutine(UnitMotion.SinkAndDestroy(unitView.transform));
        }

        void ShowDeath(Died e)
        {
            var unit = ViewOf(e.Unit);
            if (unit == null) return;
            unit.Animator.Play("Death", 0.04f);
            unit.Ring.Hide();
            feedback.Play(SfxId.Death);
            UnitDefeated?.Invoke(unit);
        }
    }
}
