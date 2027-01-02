using System.Collections.Generic;
using UnityEngine;

namespace Featherguard.Feedback
{
    public readonly struct Blade
    {
        public readonly Transform Bone;
        public readonly Vector3 Base;
        public readonly Vector3 Tip;

        public Blade(Transform bone, Vector3 start, Vector3 tip)
        {
            Bone = bone;
            Base = start;
            Tip = tip;
        }
    }

    public class BladeTrail : MonoBehaviour
    {
        const float Lifetime = 0.2f;
        const float SlowTip = 4f;
        const float FastTip = 9f;
        const int Steps = 6;

        static readonly Color Outline = new(0.07f, 0.05f, 0.06f);
        static readonly Color Core = new(1f, 0.97f, 0.86f);

        readonly struct Sample
        {
            public readonly Vector3 Base;
            public readonly Vector3 Tip;
            public readonly float Time;
            public readonly float Strength;

            public Sample(Vector3 start, Vector3 tip, float time, float strength)
            {
                Base = start;
                Tip = tip;
                Time = time;
                Strength = strength;
            }
        }

        readonly List<Sample> samples = new();
        readonly List<Vector3> vertices = new();
        readonly List<Color> colors = new();
        readonly List<int> triangles = new();
        Blade blade;
        Color color;
        Mesh mesh;
        float ends;

        public static void Spawn(in Blade blade, Color color, float seconds, Material material)
        {
            var go = new GameObject("Blade Trail");
            var trail = go.AddComponent<BladeTrail>();
            trail.blade = blade;
            trail.color = color;
            trail.ends = Time.time + seconds;
            trail.mesh = new Mesh { name = "Blade Trail" };
            trail.mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = trail.mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = FlatLayers.Shapes;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        void LateUpdate()
        {
            if (blade.Bone == null || Time.time > ends + Lifetime)
            {
                Destroy(gameObject);
                return;
            }
            if (Time.deltaTime <= 0f) return;
            if (Time.time <= ends) Record();
            samples.RemoveAll(s => Time.time - s.Time > Lifetime);
            Rebuild();
        }

        void OnDestroy() => Destroy(mesh);

        void Record()
        {
            var tip = blade.Bone.TransformPoint(blade.Tip);
            float speed = samples.Count == 0 ? 0f : Vector3.Distance(samples[^1].Tip, tip) / Time.deltaTime;
            samples.Add(new Sample(blade.Bone.TransformPoint(blade.Base), tip, Time.time, Mathf.InverseLerp(SlowTip, FastTip, speed)));
        }

        void Rebuild()
        {
            vertices.Clear();
            colors.Clear();
            triangles.Clear();
            for (int i = 0; i < samples.Count - 1; i++)
                for (int step = i == 0 ? 0 : 1; step <= Steps; step++)
                    AddRow(i, step / (float)Steps);

            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
        }

        void AddRow(int i, float t)
        {
            var before = samples[Mathf.Max(0, i - 1)];
            var from = samples[i];
            var to = samples[i + 1];
            var after = samples[Mathf.Min(samples.Count - 1, i + 2)];
            var start = Spline(before.Base, from.Base, to.Base, after.Base, t);
            var tip = Spline(before.Tip, from.Tip, to.Tip, after.Tip, t);
            float age = (Time.time - Mathf.Lerp(from.Time, to.Time, t)) / Lifetime;
            float strength = Mathf.Lerp(from.Strength, to.Strength, t) * (1f - age);
            float width = Mathf.Sqrt(strength);

            AddPoint(start, tip, 1f - 0.85f * width, color, 0f);
            AddPoint(start, tip, 1f - 0.6f * width, color, 0.85f * strength);
            AddPoint(start, tip, 1f - 0.24f * width, color, strength);
            AddPoint(start, tip, 1f - 0.16f * width, Core, strength);
            AddPoint(start, tip, 1f - 0.05f * width, Core, strength);
            AddPoint(start, tip, 1f - 0.05f * width, Outline, strength);
            AddPoint(start, tip, 1f, Outline, strength);

            const int across = 7;
            int row = vertices.Count - across;
            if (row < across) return;
            for (int k = 0; k < across - 1; k++)
            {
                int a = row - across + k;
                int b = row + k;
                triangles.Add(a);
                triangles.Add(b);
                triangles.Add(a + 1);
                triangles.Add(a + 1);
                triangles.Add(b);
                triangles.Add(b + 1);
            }
        }

        void AddPoint(Vector3 start, Vector3 tip, float along, Color tint, float alpha)
        {
            vertices.Add(Vector3.LerpUnclamped(start, tip, along));
            tint.a = Mathf.Clamp01(alpha);
            colors.Add(tint);
        }

        static Vector3 Spline(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) =>
            0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t);
    }
}
