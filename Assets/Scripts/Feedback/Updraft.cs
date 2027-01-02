using UnityEngine;

namespace Featherguard.Feedback
{
    public sealed class Updraft : FlatEffect
    {
        const int Shards = 26;
        const float RiseTime = 0.75f;
        const float Height = 2.1f;
        const float Turns = 0.8f;

        struct Shard
        {
            public float Start;
            public float Angle;
            public float Reach;
            public float Size;
            public bool Bright;
        }

        readonly Shard[] shards = new Shard[Shards];
        ShardColors colors;
        float radius;

        public static void Spawn(Vector3 ground, float radius, in ShardColors colors, float seconds, Material material, Camera view)
        {
            var draft = Spawn<Updraft>("Updraft", ground, seconds, material, view, FlatLayers.Lightning);
            draft.colors = colors;
            draft.radius = radius;
            float last = Mathf.Max(0f, seconds - RiseTime);
            for (int i = 0; i < Shards; i++)
                draft.shards[i] = new Shard
                {
                    Start = last * i / Shards,
                    Angle = Random.Range(0f, Mathf.PI * 2f),
                    Reach = Random.Range(0.6f, 1.15f),
                    Size = Random.Range(0.05f, 0.12f),
                    Bright = i % 3 == 0,
                };
            draft.Redraw();
        }

        protected override void Draw()
        {
            var right = View.transform.right;
            var up = View.transform.up;
            foreach (var shard in shards)
            {
                float t = (Age - shard.Start) / RiseTime;
                if (t <= 0f || t >= 1f) continue;
                float angle = shard.Angle + Turns * Mathf.PI * 2f * t;
                float reach = radius * shard.Reach * Mathf.Lerp(1f, 0.55f, t);
                var center = new Vector3(Mathf.Cos(angle) * reach, Height * t * t, Mathf.Sin(angle) * reach);
                float size = shard.Size * Mathf.Sin(Mathf.PI * t);
                Shape.Diamond(center, right * size * 0.85f, up * size * 1.9f, colors.Outline);
                Shape.Diamond(center - View.transform.forward * 0.01f, right * size * 0.5f, up * size * 1.4f, shard.Bright ? colors.Core : colors.Edge);
            }
        }
    }
}
