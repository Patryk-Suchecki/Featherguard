using System;
using UnityEngine;

namespace Featherguard.Feedback
{
    [Serializable]
    public sealed class ShatterEffect : ImpactEffect
    {
        [Min(0)] public int shards = 22;
        [Tooltip("Fastest shard, in metres per second.")]
        [Min(0.1f)] public float speed = 7f;
        [Tooltip("Longest shard, in metres.")]
        [Min(0.01f)] public float shardSize = 0.3f;
        [Tooltip("How far the ring on the ground spreads, as a multiple of the target's radius. 0: no ring.")]
        [Min(0f)] public float ringReach = 4.2f;
        [Tooltip("Length of the cut, as a multiple of the target's radius. 0: no cut.")]
        [Min(0f)] public float cutLength = 5f;
        [Tooltip("Lean of the cut: 0 falls straight down, 90 runs level in the direction of the swing.")]
        [Range(0f, 90f)] public float cutAngle = 14f;
        [Min(0.01f)] public float cutWidth = 0.18f;
        public Color core = new(1f, 0.95f, 0.75f);
        public Color edge = new(1f, 0.55f, 0.12f);
        public Color outline = new(0.07f, 0.05f, 0.06f);
        [Min(0.05f)] public float duration = 0.6f;

        public override void Play(in ImpactContext context)
        {
            var camera = context.Camera;
            if (camera == null) return;

            var colors = new ShardColors(core, edge, outline);
            if (cutLength > 0f) Cut(context, camera.transform);
            if (shards > 0) ShardBurst.Spawn(context.Point, context.Facing, shards, speed, shardSize, colors, duration, context.Material, camera.transform);
            if (ringReach > 0f) GroundRing.Spawn(context.Ground, ringReach * context.TargetRadius, colors, duration, context.Material);
        }

        void Cut(in ImpactContext context, Transform view)
        {
            float radians = cutAngle * Mathf.Deg2Rad;
            float length = cutLength * context.TargetRadius;
            var back = view.up * Mathf.Cos(radians) - context.Facing * Mathf.Sin(radians);
            var bulge = context.Facing * Mathf.Cos(radians) + view.up * Mathf.Sin(radians);
            SlashMark.Spawn(new SlashShape(context.Point + back * length * 0.5f, context.Point - back * length * 0.5f, bulge * length * 0.16f, cutWidth, core, edge, outline, duration * 0.75f),
                context.Material, view.forward);
        }
    }
}
