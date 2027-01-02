using System.Collections.Generic;
using UnityEngine;

namespace Featherguard.Feedback
{
    public readonly struct ShardColors
    {
        public readonly Color Core;
        public readonly Color Edge;
        public readonly Color Outline;

        public ShardColors(Color core, Color edge, Color outline)
        {
            Core = core;
            Edge = edge;
            Outline = outline;
        }
    }

    public class ShardBurst : MonoBehaviour
    {
        const float Gravity = 9f;
        const float HeadStart = 0.05f;

        struct Shard
        {
            public Vector3 Velocity;
            public float Length;
            public float Angle;
            public float Spin;
            public bool Bright;
        }

        readonly List<Vector3> vertices = new();
        readonly List<Color> tints = new();
        readonly List<int> triangles = new();
        Shard[] shards;
        ShardColors colors;
        Transform view;
        Mesh mesh;
        float duration;
        float age = HeadStart;

        public static void Spawn(Vector3 point, Vector3 facing, int count, float speed, float size, in ShardColors colors, float duration, Material material, Transform view)
        {
            var go = new GameObject("Shards");
            go.transform.position = point;
            var burst = go.AddComponent<ShardBurst>();
            burst.colors = colors;
            burst.view = view;
            burst.duration = duration;
            burst.shards = new Shard[count];
            for (int i = 0; i < count; i++)
            {
                var direction = (Random.onUnitSphere + facing * 0.6f + Vector3.up * 0.5f).normalized;
                burst.shards[i] = new Shard
                {
                    Velocity = direction * Random.Range(speed * 0.35f, speed),
                    Length = Random.Range(size * 0.4f, size),
                    Angle = Random.Range(0f, 360f),
                    Spin = Random.Range(-540f, 540f),
                    Bright = i % 3 == 0,
                };
            }
            burst.mesh = new Mesh { name = "Shards" };
            burst.mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = burst.mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = FlatLayers.Shapes;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            burst.Rebuild();
        }

        void Update()
        {
            age += Time.deltaTime;
            if (age >= duration || view == null)
            {
                Destroy(gameObject);
                return;
            }
            Rebuild();
        }

        void OnDestroy() => Destroy(mesh);

        void Rebuild()
        {
            float scale = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(duration * 0.4f, duration, age));
            vertices.Clear();
            tints.Clear();
            triangles.Clear();
            foreach (var shard in shards)
            {
                var center = shard.Velocity * age + Vector3.down * (0.5f * Gravity * age * age);
                var turn = view.rotation * Quaternion.Euler(0f, 0f, shard.Angle + shard.Spin * age);
                AddShard(center, turn, shard.Length * scale * 1.45f, colors.Outline, 0f);
                AddShard(center, turn, shard.Length * scale, shard.Bright ? colors.Core : colors.Edge, 0.01f);
            }
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetColors(tints);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
        }

        void AddShard(Vector3 center, Quaternion turn, float length, Color color, float lift)
        {
            int first = vertices.Count;
            center -= view.forward * lift;
            vertices.Add(center + turn * new Vector3(0f, length * 0.6f));
            vertices.Add(center + turn * new Vector3(length * 0.24f, -length * 0.1f));
            vertices.Add(center + turn * new Vector3(0f, -length * 0.4f));
            vertices.Add(center + turn * new Vector3(-length * 0.18f, 0f));
            for (int i = 0; i < 4; i++) tints.Add(color);
            triangles.Add(first);
            triangles.Add(first + 1);
            triangles.Add(first + 2);
            triangles.Add(first);
            triangles.Add(first + 2);
            triangles.Add(first + 3);
        }
    }
}
