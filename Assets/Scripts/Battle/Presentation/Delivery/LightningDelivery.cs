using System;
using System.Collections;
using Featherguard.Feedback;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Featherguard.Battle.Presentation
{
    [Serializable]
    public abstract class LightningDelivery : AbilityDelivery
    {
        const float GatherTail = 0.1f;

        [Tooltip("Width of a bolt, in metres.")]
        [Min(0.01f)] public float width = 0.1f;
        [Tooltip("How long one bolt stays, in seconds.")]
        [Min(0.05f)] public float boltTime = 0.4f;
        [Tooltip("Where the lightning leaves the weapon: 0 at the grip, 1 at its far end, below 0 on the other side of the hand.")]
        [Range(-1f, 1f)] public float source = -0.58f;
        public Color core = new(0.92f, 0.97f, 1f);
        public Color edge = new(0.11f, 0.42f, 1f);
        public Color outline = new(0.01f, 0.008f, 0.05f);

        protected ShardColors Colors => new(core, edge, outline);

        protected override Blade Trailing(Blade blade) => new(blade.Bone, blade.Tip * source * 0.5f, blade.Tip * source * 1.2f);

        protected static Vector3 Ground(UnitView unit) => unit.HomePosition;

        protected Vector3 Source(DeliveryContext context) =>
            context.Actor.Blade is { } blade ? blade.Bone.TransformPoint(blade.Tip * source) : context.Actor.Top;

        protected void Gather(DeliveryContext context, float seconds)
        {
            if (context.Actor.Blade is { } blade)
                context.Feedback.Storm.Gather(blade.Bone, blade.Tip * source, 0.17f, Colors, seconds + GatherTail);
        }

        protected void Electrify(DeliveryContext context, UnitView unit, float seconds) =>
            context.Feedback.Storm.Electrify(unit.transform, Vector3.up * unit.Height * 0.5f, new Vector2(unit.Radius * 1.15f, unit.Height * 0.48f), Colors, seconds);

        protected void Bolt(DeliveryContext context, Vector3 from, Vector3 to, float scale = 1f) =>
            context.Feedback.Storm.Bolt(from, to, width * scale, Colors, boltTime);
    }

    [Serializable]
    public sealed class ChainLightningDelivery : LightningDelivery
    {
        [Tooltip("Seconds between two jumps.")]
        [Min(0f)] public float jumpTime = 0.1f;
        [Tooltip("Each jump keeps this part of the bolt's width.")]
        [Range(0.1f, 1f)] public float thinning = 0.85f;

        public override IEnumerator Deliver(DeliveryContext context)
        {
            Gather(context, context.Actor.Animator.HitTime(context.Visuals.animationState));
            yield return Swing(context);
            float scale = 1f;
            UnitView last = null;
            foreach (var strike in context.Strikes)
            {
                context.Feedback.Play(context.Visuals.castSound, scale);
                Bolt(context, last == null ? Source(context) : last.Center, strike.Target.Center, scale);
                Electrify(context, strike.Target, 0.55f);
                strike.Land();
                last = strike.Target;
                scale *= thinning;
                yield return new WaitForSeconds(jumpTime);
            }
        }
    }

    [Serializable]
    public sealed class ThunderCallDelivery : LightningDelivery
    {
        const float ShakeTime = 0.3f;

        [Min(0f)] public float shake = 0.12f;
        [Tooltip("Seconds from the thunderbolt to the spark that jumps to the ally.")]
        [Min(0f)] public float passTime = 0.2f;
        [Tooltip("How long the sign under the ally glows, in seconds.")]
        [Min(0.1f)] public float signTime = 1.5f;

        public override IEnumerator Deliver(DeliveryContext context)
        {
            var actor = context.Actor;
            var storm = context.Feedback.Storm;
            float hitTime = actor.Animator.HitTime(context.Visuals.animationState);
            Gather(context, hitTime);
            yield return Swing(context);
            var source = Source(context);
            Bolt(context, storm.SkyAbove(source), source, 1.5f);
            context.Feedback.Play(context.Visuals.castSound);
            context.Feedback.PlayImpactEffect(context.Visuals.castEffect, source, Ground(actor), Vector3.up, actor.Radius);
            context.Feedback.Shake(shake, ShakeTime);
            yield return new WaitForSeconds(passTime);
            foreach (var target in context.Targets)
            {
                if (target != actor) Bolt(context, Source(context), target.Center);
                storm.Sign(Ground(target), target.Radius * 2.3f, Colors, signTime);
                Electrify(context, target, signTime * 0.7f);
                for (int hit = 0; hit < context.Ability.hits; hit++)
                    context.Impact(hit, target);
            }
            yield return new WaitForSeconds(passTime);
        }
    }

    [Serializable]
    public sealed class ThunderStormDelivery : LightningDelivery
    {
        const float ShakeTime = 0.5f;
        const float SkyTail = 1.1f;
        const float GatherShare = 0.55f;

        [Min(0f)] public float shake = 0.2f;
        [Tooltip("Seconds between the thunderbolts that fall on two enemies.")]
        [Min(0f)] public float strikeInterval = 0.13f;
        [Tooltip("Thunderbolts that fall around the enemies after the ones that hit them.")]
        [Min(0)] public int strays = 4;
        [Min(0f)] public float strayInterval = 0.08f;

        public override IEnumerator Deliver(DeliveryContext context)
        {
            var actor = context.Actor;
            var storm = context.Feedback.Storm;
            float hitTime = actor.Animator.HitTime(context.Visuals.animationState);
            storm.Sky(hitTime + context.Targets.Count * strikeInterval + strays * strayInterval + SkyTail);
            storm.Sign(Ground(actor), actor.Radius * 3f, Colors, hitTime + 0.5f);
            storm.Updraft(Ground(actor), actor.Radius * 2.2f, Colors, hitTime);
            Gather(context, hitTime);
            var gathering = context.Host.StartCoroutine(DrawFromTheSky(context, hitTime * GatherShare));
            yield return Swing(context);
            context.Host.StopCoroutine(gathering);

            storm.Flash(actor.Center);
            context.Feedback.PlayImpactEffect(context.Visuals.castEffect, actor.Center, Ground(actor), Vector3.up, actor.Radius);
            context.Feedback.Shake(shake, ShakeTime);
            for (int hit = 0; hit < context.Ability.hits; hit++)
                foreach (var target in context.Targets)
                {
                    context.Feedback.Play(context.Visuals.castSound);
                    Bolt(context, storm.SkyAbove(target.Center), Ground(target), 1.9f);
                    Electrify(context, target, 0.8f);
                    storm.Flash(target.Center);
                    context.Impact(hit, target);
                    yield return new WaitForSeconds(strikeInterval);
                }
            for (int i = 0; i < strays && context.Targets.Count > 0; i++)
            {
                var near = Ground(context.Targets[i % context.Targets.Count]);
                var ground = near + new Vector3(Random.Range(-1.3f, 1.3f), 0f, Random.Range(-0.3f, 1f));
                Bolt(context, storm.SkyAbove(ground), ground, 0.9f);
                context.Feedback.Burst(ground, edge, 8, 4f, 0.16f);
                yield return new WaitForSeconds(strayInterval);
            }
            yield return new WaitForSeconds(boltTime);
        }

        IEnumerator DrawFromTheSky(DeliveryContext context, float delay)
        {
            yield return new WaitForSeconds(delay);
            for (int i = 0; i < 3; i++)
            {
                var source = Source(context);
                Bolt(context, context.Feedback.Storm.SkyAbove(source), source, 0.9f + 0.3f * i);
                context.Feedback.Storm.Flash(source);
                context.Feedback.Play(context.Visuals.castSound, 0.6f);
                yield return new WaitForSeconds(0.17f);
            }
        }
    }
}
