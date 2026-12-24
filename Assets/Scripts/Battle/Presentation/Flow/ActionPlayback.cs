using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Featherguard.Feedback;
using UnityEngine;

namespace Featherguard.Battle.Presentation
{
    public sealed class ActionPlayback
    {
        const string CleansedText = "Cleansed";
        const string EvadedText = "Dodged!";
        const string FreedText = "Free!";
        const string MisledText = "Led astray!";
        const string WokenText = "Awake!";
        const string UnravelledText = "Unravelled!";
        const string ActionGivenText = "Acts again!";

        readonly BattlePresentationConfig config;
        readonly BattleVisuals visuals;
        readonly IBattleView view;
        readonly ICombatFeedback feedback;
        readonly MonoBehaviour host;
        readonly UnitStage stage;
        readonly BattleEventRouter router;
        DeliveryContext windup;

        public ActionPlayback(BattlePresentationConfig config, BattleVisuals visuals, IBattleView view, ICombatFeedback feedback, MonoBehaviour host, UnitStage stage, BattleEventRouter router)
        {
            this.config = config;
            this.visuals = visuals;
            this.view = view;
            this.feedback = feedback;
            this.host = host;
            this.stage = stage;
            this.router = router;
        }

        public void Register()
        {
            router.On<ActionPerformed>(Perform);
            router.OnInstant<Damaged>(ShowDamage);
            router.OnInstant<Healed>(ShowHeal);
            router.OnInstant<StatusApplied>(ShowStatus);
            router.On<StatusTicked>(Tick);
            router.On<Stunned>(Stun);
            router.OnInstant<Cleansed>(ShowCleanse);
            router.OnInstant<Evaded>(ShowEvade);
            router.OnInstant<ActionGiven>(ShowActionGiven);
            router.OnInstant<Freed>(e => ShowWord(e.Unit, FreedText, PopupKind.Heal));
            router.OnInstant<Woken>(e => ShowWord(e.Unit, WokenText, PopupKind.Heal));
            router.OnInstant<Misled>(e => ShowWord(e.Unit, MisledText, PopupKind.Buff));
            router.OnInstant<Unravelled>(e => ShowWord(e.Unit, UnravelledText, PopupKind.Buff));
        }

        public IEnumerator WindUp(EnemyWindup e, IEnumerable<BattleUnit> targets)
        {
            var actor = stage.ViewOf(e.Actor);
            var look = visuals.LookOf(e.Ability);
            if (actor == null || look.delivery == null) yield break;
            if (e.Ability == e.Actor.Special) yield return Announce(e.Ability);
            actor.Surface();
            windup = ContextOf(actor, e.Ability, look, targets);
            yield return look.delivery.WindUp(windup, config.blockLead);
        }

        IEnumerator Announce(AbilityDefinition ability)
        {
            view.Callout(ability.displayName);
            feedback.Play(SfxId.Rage);
            yield return BattleEventRouter.Wait(config.specialWindup);
        }

        DeliveryContext ContextOf(UnitView actor, AbilityDefinition ability, AbilityVisuals look, IEnumerable<BattleUnit> targets) => new()
        {
            Actor = actor,
            Targets = targets.Select(stage.ViewOf).Where(v => v != null).ToList(),
            Ability = ability,
            Visuals = look,
            Feedback = feedback,
            Host = host,
        };

        IEnumerator Perform(ActionPerformed e)
        {
            var actor = stage.ViewOf(e.Actor);
            var ability = e.Ability;
            var look = visuals.LookOf(ability);
            var context = windup;
            windup = null;
            if (context == null || context.Actor != actor || context.Ability != ability)
            {
                if (e.Special) yield return Announce(ability);
                if (actor != null && ability.IsDamaging) actor.Surface();
                context = null;
            }

            var pending = e.Impacts.ToList();
            void Land(int hit, UnitView target)
            {
                if (target == null) return;
                int index = pending.FindIndex(i => i.Hit == hit && stage.ViewOf(i.Target) == target);
                if (index < 0) return;
                var impact = pending[index];
                pending.RemoveAt(index);
                if (!ability.HasDirectImpact)
                {
                    feedback.Rise(target.transform.position, look.fxColor, target.Radius);
                    feedback.Play(look.impactSound);
                }
                router.PlayInstant(impact.Outcomes);
            }

            if (actor != null && look.delivery != null)
            {
                context ??= ContextOf(actor, ability, look, e.Targets);
                context.Impact = Land;
                yield return look.delivery.Deliver(context);
            }
            foreach (var impact in pending.ToList())
            {
                pending.Remove(impact);
                router.PlayInstant(impact.Outcomes);
            }
            router.PlayInstant(e.Aftermath);

            yield return BattleEventRouter.Wait(config.afterAction);
            if (e.Actor.Team == Team.Enemies)
                yield return BattleEventRouter.Wait(config.betweenEnemyActions);
        }

        void ShowDamage(Damaged e)
        {
            var target = stage.ViewOf(e.Target);
            var source = stage.ViewOf(e.Source);
            if (target == null) return;
            var look = visuals.LookOf(e.Ability);
            bool heavy = look.heavy || e.Critical;
            var facing = source != null ? source.Facing : -target.Facing;
            var contact = target.Center - facing * target.Radius * 0.7f + Vector3.back * target.Radius;
            feedback.Impact(contact, look.fxColor, heavy);
            feedback.PlayImpactEffect(look.impactEffect, contact, facing, target.Radius);
            feedback.Play(look.impactSound);
            target.Reaction.Flash();
            target.Reaction.Knockback(facing, heavy ? config.heavyKnockback : config.lightKnockback);
            view.Popup(target.Top, e.Critical ? $"{e.Amount}!" : e.Amount.ToString(), e.Critical ? PopupKind.Crit : PopupKind.Damage);
            ShowAbsorbed(target, e.Absorbed);
            if (target.IsAlive) target.Animator.Play("Hit");
        }

        void ShowHeal(Healed e)
        {
            var target = stage.ViewOf(e.Target);
            if (target == null) return;
            if (e.Ability != null)
            {
                var look = visuals.LookOf(e.Ability);
                feedback.Rise(target.transform.position, look.fxColor, target.Radius);
                feedback.Play(look.impactSound);
            }
            view.Popup(target.Top, $"+{e.Amount}", PopupKind.Heal);
        }

        void ShowStatus(StatusApplied e)
        {
            var target = stage.ViewOf(e.Target);
            if (target != null)
                view.Popup(target.Top + Vector3.up * 0.35f, e.Status.announcement, PopupKind.Buff);
        }

        IEnumerator Tick(StatusTicked e)
        {
            var unit = stage.ViewOf(e.Unit);
            if (unit == null) yield break;
            unit.Reaction.Flash();
            feedback.Rise(unit.transform.position, visuals.Statuses.Of(e.Status).tint, unit.Radius);
            feedback.Play(SfxId.Hit, 0.5f);
            view.Popup(unit.Top, e.Amount.ToString(), PopupKind.Damage);
            ShowAbsorbed(unit, e.Absorbed);
            if (unit.IsAlive) unit.Animator.Play("Hit");
            yield return BattleEventRouter.Wait(config.statusTickInterval);
        }

        IEnumerator Stun(Stunned e)
        {
            var unit = stage.ViewOf(e.Unit);
            if (unit == null) yield break;
            view.Popup(unit.Top, e.Status.announcement, PopupKind.Buff);
            yield return BattleEventRouter.Wait(config.stunnedInterval);
        }

        void ShowAbsorbed(UnitView unit, int absorbed)
        {
            if (absorbed > 0)
                view.Popup(unit.Top + Vector3.up * 0.35f, $"({absorbed})", PopupKind.Buff);
        }

        void ShowEvade(Evaded e)
        {
            var unit = stage.ViewOf(e.Target);
            if (unit == null) return;
            feedback.Play(SfxId.Whoosh);
            view.Popup(unit.Top, EvadedText, PopupKind.Buff);
        }

        void ShowActionGiven(ActionGiven e)
        {
            var unit = stage.ViewOf(e.Unit);
            if (unit != null)
                view.Popup(unit.Top + Vector3.up * 0.35f, ActionGivenText, PopupKind.Buff);
        }

        void ShowWord(BattleUnit owner, string word, PopupKind kind)
        {
            var unit = stage.ViewOf(owner);
            if (unit != null)
                view.Popup(unit.Top + Vector3.up * 0.35f, word, kind);
        }

        void ShowCleanse(Cleansed e)
        {
            var unit = stage.ViewOf(e.Unit);
            if (unit != null)
                view.Popup(unit.Top + Vector3.up * 0.35f, CleansedText, PopupKind.Heal);
        }
    }
}
