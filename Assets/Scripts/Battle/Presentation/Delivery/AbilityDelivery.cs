using System;
using System.Collections;
using System.Collections.Generic;
using Featherguard.Feedback;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace Featherguard.Battle.Presentation
{
    public readonly struct Strike
    {
        public readonly UnitView Target;
        public readonly Action Land;

        public Strike(UnitView target, Action land)
        {
            Target = target;
            Land = land;
        }
    }

    public sealed class DeliveryContext
    {
        public UnitView Actor;
        public IReadOnlyList<UnitView> Targets;
        public AbilityDefinition Ability;
        public AbilityVisuals Visuals;
        public ICombatFeedback Feedback;
        public MonoBehaviour Host;
        public Action<int, UnitView> Impact;
        public IReadOnlyList<Strike> Strikes;
        public bool WoundUp;
    }

    [Serializable, MovedFrom(true, sourceAssembly: "Featherguard")]
    public abstract class AbilityDelivery
    {
        const float FollowThrough = 0.2f;

        public abstract IEnumerator Deliver(DeliveryContext context);

        public IEnumerator WindUp(DeliveryContext context, float lead)
        {
            yield return Approach(context);
            ShowBlade(context);
            yield return context.Actor.Animator.SwingUntilBeforeHit(context.Visuals.animationState, lead, () => Graze(context));
            context.WoundUp = true;
        }

        protected virtual IEnumerator Approach(DeliveryContext context)
        {
            yield break;
        }

        protected IEnumerator Swing(DeliveryContext context)
        {
            if (!context.WoundUp)
            {
                yield return Approach(context);
                ShowBlade(context);
                context.Actor.Animator.Swing(context.Visuals.animationState, () => Graze(context));
            }
            yield return context.Actor.Animator.UntilHitFrame();
        }

        protected virtual void Graze(DeliveryContext context) { }

        protected virtual Blade Trailing(Blade blade) => blade;

        void ShowBlade(DeliveryContext context)
        {
            if (context.Visuals.bladeTrail && context.Actor.Blade is { } blade)
                context.Feedback.BladeTrail(Trailing(blade), context.Visuals.fxColor, context.Actor.Animator.HitTime(context.Visuals.animationState) + FollowThrough);
        }
    }

    [Serializable, MovedFrom(true, sourceAssembly: "Featherguard")]
    public sealed class InstantDelivery : AbilityDelivery
    {
        const float ShakeTime = 0.35f;

        [Tooltip("How far the camera shakes when the ability goes off, in metres. 0: it stays still.")]
        [Min(0f)] public float shake;

        public override IEnumerator Deliver(DeliveryContext context)
        {
            yield return Swing(context);
            context.Feedback.Play(context.Visuals.castSound);
            context.Feedback.PlayImpactEffect(context.Visuals.castEffect, context.Actor.Center, context.Actor.transform.position, Vector3.up, context.Actor.Radius);
            if (shake > 0f) context.Feedback.Shake(shake, ShakeTime);
            for (int hit = 0; hit < context.Ability.hits; hit++)
                foreach (var target in context.Targets)
                    context.Impact(hit, target);
        }
    }

    [Serializable, MovedFrom(true, sourceAssembly: "Featherguard")]
    public sealed class MeleeDelivery : AbilityDelivery
    {
        public float approachTime = 0.3f;
        public float approachHop = 0.55f;
        public float returnTime = 0.32f;
        public float returnHop = 0.45f;
        public float hitInterval = 0.15f;
        public float recovery = 0.4f;
        public float reach = 0.3f;
        [Tooltip("How far the cuts before the main hit push the target back.")]
        public float grazeKnockback = 0.12f;
        [Tooltip("Turns the actor straight at the target for the attack, instead of keeping its stance towards the camera.")]
        public bool faceTarget;

        protected override IEnumerator Approach(DeliveryContext context)
        {
            if (context.Targets.Count == 0) yield break;
            var actor = context.Actor;
            var victim = context.Targets[0];
            var strike = victim.transform.position - actor.Facing * (victim.Radius + actor.Radius + reach);
            context.Feedback.Play(SfxId.Whoosh, 0.6f);
            yield return UnitMotion.HopTo(actor.transform, strike, approachTime, approachHop, faceTarget ? Quaternion.LookRotation(actor.Facing) : null);
        }

        protected override void Graze(DeliveryContext context)
        {
            var actor = context.Actor;
            var victim = context.Targets[0];
            if (victim == null || !victim.IsAlive) return;
            context.Feedback.Play(context.Visuals.castSound, 0.8f);
            context.Feedback.Graze(victim.Center - actor.Facing * victim.Radius * 0.7f + Vector3.back * victim.Radius, context.Visuals.fxColor);
            victim.Reaction.Flash();
            victim.Reaction.Knockback(actor.Facing, grazeKnockback);
            victim.Animator.Play("Hit");
        }

        public override IEnumerator Deliver(DeliveryContext context)
        {
            if (context.Targets.Count == 0) yield break;
            var actor = context.Actor;
            yield return Swing(context);
            context.Feedback.Play(context.Visuals.castSound);
            for (int i = 0; i < context.Ability.hits; i++)
            {
                foreach (var target in context.Targets)
                    context.Impact(i, target);
                if (i < context.Ability.hits - 1)
                    yield return new WaitForSeconds(hitInterval);
            }
            yield return new WaitForSeconds(recovery);
            yield return UnitMotion.HopTo(actor.transform, actor.HomePosition, returnTime, returnHop, actor.HomeRotation);
        }
    }

    [Serializable, MovedFrom(true, sourceAssembly: "Featherguard")]
    public sealed class ProjectileDelivery : AbilityDelivery
    {
        [Tooltip("Model to fly. When empty, a particle trail is used.")]
        public GameObject prefab;
        public float speed = 10f;
        public float arc = 0.05f;
        public bool orientAlongPath;
        public float volleyInterval = 0.12f;
        public float spread = 0.12f;

        public override IEnumerator Deliver(DeliveryContext context)
        {
            yield return Swing(context);
            var flights = new List<Coroutine>();
            for (int i = 0; i < context.Ability.hits; i++)
            {
                context.Feedback.Play(context.Visuals.castSound);
                foreach (var target in context.Targets)
                    flights.Add(context.Host.StartCoroutine(Fly(context, target, i)));
                yield return new WaitForSeconds(volleyInterval);
            }
            foreach (var flight in flights)
                yield return flight;
        }

        IEnumerator Fly(DeliveryContext context, UnitView target, int hit)
        {
            var actor = context.Actor;
            Vector3 from = actor.Center + actor.Facing * 0.45f;
            Vector3 to = target.Center + UnityEngine.Random.insideUnitSphere * spread;

            Transform projectile;
            ParticleSystem trail = null;
            if (prefab != null)
            {
                projectile = UnityEngine.Object.Instantiate(prefab).transform;
            }
            else
            {
                projectile = new GameObject("Projectile").transform;
                trail = context.Feedback.Trail(projectile, context.Visuals.fxColor);
            }
            projectile.position = from;

            float distance = Vector3.Distance(from, to);
            float duration = distance / Mathf.Max(0.01f, speed);
            float height = distance * arc;
            Vector3 previous = from;
            for (float t = 0f; t < 1f; t += Time.deltaTime / duration)
            {
                Vector3 position = Vector3.Lerp(from, to, t) + Vector3.up * height * 4f * t * (1f - t);
                projectile.position = position;
                if (orientAlongPath && position != previous)
                    projectile.rotation = Quaternion.LookRotation(previous - position);
                previous = position;
                yield return null;
            }

            if (trail != null)
                context.Feedback.Release(trail);
            UnityEngine.Object.Destroy(projectile.gameObject);
            context.Impact(hit, target);
        }
    }
}
