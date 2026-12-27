using System;
using UnityEngine;

namespace Featherguard.Feedback
{
    [Serializable]
    public sealed class ShatterEffect : ImpactEffect
    {
        [Min(1)] public int shards = 22;
        [Tooltip("Fastest shard, in metres per second.")]
        [Min(0.1f)] public float speed = 7f;
        [Tooltip("Longest shard, in metres.")]
        [Min(0.01f)] public float shardSize = 0.3f;
        [Tooltip("How far the ring on the ground spreads, as a multiple of the target's radius.")]
        [Min(0.1f)] public float ringReach = 4.2f;
        [Tooltip("Length of the vertical cut, as a multiple of the target's radius.")]
        [Min(0.1f)] public float cutLength = 5f;
        [Min(0.01f)] public float cutWidth = 0.18f;
        public Color core = new(1f, 0.95f, 0.75f);
        public Color edge = new(1f, 0.55f, 0.12f);
        public Color outline = new(0.07f, 0.05f, 0.06f);
        [Min(0.05f)] public float duration = 0.6f;

        public override void Play(in ImpactContext context)
        {
            var camera = context.Camera;
            if (camera == null) return;

            var up = camera.transform.up;
            var lean = context.Facing * 0.25f;
            var half = (up - lean).normalized * (cutLength * context.TargetRadius * 0.5f);
            SlashMark.Spawn(new SlashShape(context.Point + half, context.Point - half, context.Facing * 0.35f, cutWidth, core, edge, outline, duration * 0.75f),
                context.Material, camera.transform.forward);
            ShardBurst.Spawn(context.Point, context.Facing, shards, speed, shardSize, new ShardColors(core, edge, outline), duration, context.Material, camera.transform);
            GroundRing.Spawn(context.Ground, ringReach * context.TargetRadius, new ShardColors(core, edge, outline), duration, context.Material);
        }
    }
}
