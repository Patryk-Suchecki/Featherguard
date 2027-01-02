using System.Collections.Generic;
using UnityEngine;

namespace Featherguard.Feedback
{
    public sealed class Brambles : FlatEffect
    {
        const float ThornSpacing = 0.13f;
        const int LeafEvery = 3;
        const float WitherFrom = 0.78f;
        const float GroundLift = 0.04f;

        static readonly Color Autumn = new(0.42f, 0.045f, 0.015f);

        readonly struct Vine
        {
            public readonly Vector3[] Points;
            public readonly float Start;
            public readonly float GrowTime;
            public readonly float Width;
            public readonly bool Flat;

            public Vine(Vector3[] points, float start, float growTime, float width, bool flat = false)
            {
                Points = points;
                Start = start;
                GrowTime = growTime;
                Width = width;
                Flat = flat;
            }
        }

        readonly List<Vine> vines = new();
        readonly List<Vector3> grown = new();
        ShardColors colors;

        public static void Runner(Vector3 from, Vector3 to, float width, in ShardColors colors, float seconds, Material material, Camera view)
        {
            var bramble = Create(from, colors, seconds, material, view);
            var path = to - from;
            var side = Vector3.Cross(Vector3.up, path.normalized);
            const int steps = 28;
            for (int strand = 0; strand < 2; strand++)
            {
                var points = new Vector3[steps + 1];
                float phase = strand * Mathf.PI;
                for (int i = 0; i <= steps; i++)
                {
                    float t = i / (float)steps;
                    float sway = Mathf.Sin(t * Mathf.PI * 5f + phase) * 0.11f * Mathf.Sin(t * Mathf.PI);
                    points[i] = path * t + side * sway + Vector3.up * (GroundLift + 0.01f * strand);
                }
                bramble.vines.Add(new Vine(points, 0f, seconds * 0.3f, width, true));
            }
            bramble.Redraw();
        }

        public static void Coil(Vector3 ground, float radius, float height, in ShardColors colors, float seconds, Material material, Camera view)
        {
            var bramble = Create(ground, colors, seconds, material, view);
            const int steps = 60;
            for (int strand = 0; strand < 3; strand++)
            {
                var points = new Vector3[steps + 1];
                float turns = (strand == 1 ? -1f : 1f) * Random.Range(1.05f, 1.35f);
                float start = strand * Mathf.PI * 2f / 3f + Random.Range(-0.4f, 0.4f);
                float phase = Random.Range(0f, Mathf.PI * 2f);
                float top = height * Random.Range(0.8f, 1.05f);
                for (int i = 0; i <= steps; i++)
                {
                    float t = i / (float)steps;
                    float angle = start + t * turns * Mathf.PI * 2f + 0.25f * Mathf.Sin(t * 9f + phase);
                    float reach = radius * (Mathf.Lerp(1.45f, 0.9f, Mathf.Sqrt(t)) + 0.09f * Mathf.Sin(t * 14f + phase));
                    float rise = Mathf.Pow(t, 1.25f) + 0.045f * Mathf.Sin(t * 17f + phase) * t;
                    points[i] = new Vector3(Mathf.Cos(angle) * reach, GroundLift + top * rise, Mathf.Sin(angle) * reach);
                }
                bramble.vines.Add(new Vine(points, strand * 0.07f, 0.4f, strand == 0 ? 0.095f : 0.07f));
            }
            bramble.Redraw();
        }

        public static void Hedge(Vector3 ground, Vector3 facing, float length, float height, in ShardColors colors, float seconds, Material material, Camera view)
        {
            var bramble = Create(ground, colors, seconds, material, view);
            var along = Vector3.Cross(Vector3.up, facing).normalized;
            const int stems = 9;
            const int steps = 20;
            for (int i = 0; i < stems; i++)
            {
                float place = i / (stems - 1f) - 0.5f;
                float lean = (i % 2 == 0 ? 1f : -1f) * Random.Range(0.3f, 0.6f);
                float tall = height * Random.Range(0.7f, 1.1f) * (1f - 0.8f * place * place);
                float curl = Random.Range(-0.1f, 0.34f) * height;
                float phase = Random.Range(0f, Mathf.PI * 2f);
                var root = along * (place * length) + facing * Random.Range(-0.12f, 0.12f);
                var points = new Vector3[steps + 1];
                for (int k = 0; k <= steps; k++)
                {
                    float t = k / (float)steps;
                    float twist = 0.07f * Mathf.Sin(t * 9f + phase) * t;
                    points[k] = root + along * (lean * t * t + twist) + facing * (curl * t * t + twist) + Vector3.up * (tall * Mathf.Sin(t * Mathf.PI * 0.62f));
                }
                bramble.vines.Add(new Vine(points, Mathf.Abs(place) * 0.18f + Random.Range(0f, 0.05f), 0.26f, Random.Range(0.055f, 0.1f)));
            }
            bramble.Redraw();
        }

        static Brambles Create(Vector3 ground, in ShardColors colors, float seconds, Material material, Camera view)
        {
            var bramble = Spawn<Brambles>("Brambles", ground, seconds, material, view, 0);
            bramble.colors = colors;
            return bramble;
        }

        protected override void Draw()
        {
            float alive = Hold(Progress, WitherFrom, 1f);
            foreach (var vine in vines)
            {
                float t = Mathf.Clamp01((Age - vine.Start) / vine.GrowTime);
                if (t <= 0f) continue;
                Grow(vine.Points, (1f - Mathf.Pow(1f - t, 2.5f)) * alive);
                DrawVine(vine, vine.Width * Mathf.Sqrt(alive));
            }
        }

        void Grow(Vector3[] points, float share)
        {
            grown.Clear();
            float end = share * (points.Length - 1);
            int whole = Mathf.FloorToInt(end);
            for (int i = 0; i <= whole; i++) grown.Add(points[i]);
            if (whole < points.Length - 1 && end > whole) grown.Add(Vector3.Lerp(points[whole], points[whole + 1], end - whole));
        }

        void DrawVine(in Vine vine, float width)
        {
            if (grown.Count < 2) return;
            var normal = vine.Flat ? Vector3.up : -View.transform.forward;
            Thorns(normal, width);
            Shape.Strip(grown, u => Taper(u) * width * 1.75f, normal, colors.Outline, normal * 0.004f);
            Shape.Strip(grown, u => Taper(u) * width, normal, colors.Edge, normal * 0.01f);
            Shape.Strip(grown, u => Taper(u) * width * 0.28f, normal, Color.Lerp(colors.Edge, colors.Core, 0.3f), normal * 0.016f);
        }

        void Thorns(Vector3 normal, float width)
        {
            float travelled = 0f;
            int count = 0;
            for (int i = 1; i < grown.Count; i++)
            {
                var step = grown[i] - grown[i - 1];
                travelled += step.magnitude;
                if (travelled < ThornSpacing) continue;
                travelled = 0f;
                float taper = Taper(i / (grown.Count - 1f));
                var along = step.normalized;
                var outward = Vector3.Cross(along, normal).normalized * (count++ % 2 == 0 ? 1f : -1f);
                var spike = (outward + along * 0.45f).normalized;
                var across = Vector3.Cross(spike, normal).normalized;
                float size = width * 1.05f * Mathf.Max(0.4f, taper);
                var center = grown[i] + outward * width * 0.5f * taper;
                if (count % LeafEvery == 0)
                    Leaf(grown[i] - outward * width * 0.9f, (along - outward * 1.2f).normalized, normal, width * 1.5f, count % (LeafEvery * 2) == 0 ? Autumn : colors.Edge);
                Shape.Diamond(center + normal * 0.002f, across * size * 0.5f, spike * size * 1.25f, colors.Outline);
                Shape.Diamond(center + normal * 0.008f, across * size * 0.26f, spike * size, colors.Core);
            }
        }

        void Leaf(Vector3 center, Vector3 along, Vector3 normal, float size, Color color)
        {
            var across = Vector3.Cross(along, normal).normalized;
            Shape.Diamond(center + normal * 0.018f, across * size * 0.56f, along * size * 1.05f, colors.Outline);
            Shape.Diamond(center + normal * 0.022f, across * size * 0.36f, along * size * 0.8f, color);
        }

        static float Taper(float along) => Mathf.Lerp(1f, 0.2f, along * along) * Mathf.Lerp(0.35f, 1f, along / 0.12f);
    }
}
