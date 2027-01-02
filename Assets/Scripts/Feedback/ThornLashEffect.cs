using System;
using UnityEngine;

namespace Featherguard.Feedback
{
    [Serializable]
    public sealed class ThornLashEffect : ImpactEffect
    {
        [Tooltip("The cut and the splinters of the blow.")]
        public ShatterEffect blow = new();
        [Tooltip("Height of the thorns that catch the target, as a multiple of its radius. 0: no thorns.")]
        [Min(0f)] public float thorns = 2.2f;
        [Tooltip("How long the thorns hold the target, in seconds.")]
        [Min(0.1f)] public float holdTime = 0.9f;

        public override void Play(in ImpactContext context)
        {
            blow.Play(context);
            if (thorns > 0f && context.Camera != null)
                Brambles.Coil(context.Ground, context.TargetRadius * 1.15f, context.TargetRadius * thorns, new ShardColors(blow.core, blow.edge, blow.outline), holdTime, context.Material, context.Camera);
        }
    }
}
