using System;
using System.Collections;
using Featherguard.Feedback;
using UnityEngine;

namespace Featherguard.Battle.Presentation
{
    [Serializable]
    public abstract class BrambleDelivery : AbilityDelivery
    {
        const float ShakeTime = 0.4f;
        const float RunnerTail = 0.6f;

        [Tooltip("How far the camera shakes when the brambles burst out, in metres.")]
        [Min(0f)] public float shake = 0.08f;
        [Tooltip("Seconds the vines need to reach an ally.")]
        [Min(0f)] public float reachTime = 0.2f;
        [Tooltip("How long the thorns stand around an ally, in seconds.")]
        [Min(0.1f)] public float standTime = 1.6f;
        [Tooltip("How high the thorns climb up an ally, as a share of its height.")]
        [Range(0.1f, 1f)] public float coilHeight = 0.72f;
        public Color core = new(0.83f, 0.73f, 0.42f);
        public Color edge = new(0.11f, 0.19f, 0.025f);
        public Color outline = new(0.012f, 0.016f, 0.008f);

        protected ShardColors Colors => new(core, edge, outline);

        public override IEnumerator Deliver(DeliveryContext context)
        {
            var actor = context.Actor;
            yield return Swing(context);
            context.Feedback.Play(context.Visuals.castSound);
            context.Feedback.PlayImpactEffect(context.Visuals.castEffect, actor.Center, actor.HomePosition, Vector3.up, actor.Radius);
            context.Feedback.Shake(shake, ShakeTime);
            foreach (var target in context.Targets)
                if (target != actor)
                    context.Feedback.Brambles.Runner(actor.HomePosition, target.HomePosition, 0.07f, Colors, reachTime + RunnerTail);
            yield return new WaitForSeconds(reachTime);
            for (int hit = 0; hit < context.Ability.hits; hit++)
                foreach (var target in context.Targets)
                {
                    Protect(context, target);
                    context.Impact(hit, target);
                }
            yield return new WaitForSeconds(standTime * 0.5f);
        }

        protected virtual void Protect(DeliveryContext context, UnitView target)
        {
            context.Feedback.Brambles.Coil(target.HomePosition, target.Radius * 1.2f, target.Height * coilHeight, Colors, standTime);
            context.Feedback.Brambles.Leaves(target.HomePosition, target.Radius * 1.6f, Colors, standTime * 0.8f);
        }
    }

    [Serializable]
    public sealed class ThornGuardDelivery : BrambleDelivery { }

    [Serializable]
    public sealed class BrambleWallDelivery : BrambleDelivery
    {
        [Tooltip("Height of the hedge in front of an ally, in metres.")]
        [Min(0.1f)] public float hedgeHeight = 1f;
        [Tooltip("Distance from the ally to the hedge, as a multiple of its radius.")]
        [Min(0f)] public float hedgeDistance = 1.9f;

        protected override void Protect(DeliveryContext context, UnitView target)
        {
            base.Protect(context, target);
            context.Feedback.Brambles.Hedge(target.HomePosition + target.Facing * target.Radius * hedgeDistance, target.Facing, target.Radius * 3.4f, hedgeHeight, Colors, standTime);
        }

        protected override void Graze(DeliveryContext context)
        {
            var actor = context.Actor;
            var contact = actor.Blade is { } club ? club.Bone.TransformPoint(club.Tip * 0.8f) : actor.Center;
            context.Feedback.Play(SfxId.Block);
            context.Feedback.Graze(contact, context.Visuals.fxColor);
        }
    }
}
