using System.Collections.Generic;
using UnityEngine;

namespace Featherguard.Feedback
{
    public class GroundRing : MonoBehaviour
    {
        const int Segments = 48;
        const float Lift = 0.03f;
        const float HeadStart = 0.06f;

        readonly List<Vector3> vertices = new();
        readonly List<Color> tints = new();
        readonly List<int> triangles = new();
        ShardColors colors;
        Mesh mesh;
        float reach;
        float duration;
        float age;

        public static void Spawn(Vector3 ground, float reach, in ShardColors colors, float duration, Material material)
        {
            var go = new GameObject("Ground Ring");
            go.transform.position = ground;
            var ring = go.AddComponent<GroundRing>();
            ring.colors = colors;
            ring.reach = reach;
            ring.duration = duration;
            ring.age = duration * HeadStart;
            ring.mesh = new Mesh { name = "Ground Ring" };
            ring.mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = ring.mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = FlatLayers.Ground;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            ring.Rebuild();
        }

        void Update()
        {
            age += Time.deltaTime;
            if (age >= duration)
            {
                Destroy(gameObject);
                return;
            }
            Rebuild();
        }

        void OnDestroy() => Destroy(mesh);

        void Rebuild()
        {
            float t = age / duration;
            float radius = reach * (1f - Mathf.Pow(1f - t, 3f));
            float width = reach * 0.2f * (1f - t);
            vertices.Clear();
            tints.Clear();
            triangles.Clear();
            AddBand(radius, width * 1.5f, colors.Outline, Lift);
            AddBand(radius, width, colors.Edge, Lift + 0.01f);
            AddBand(radius, width * 0.4f, colors.Core, Lift + 0.02f);
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetColors(tints);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
        }

        void AddBand(float radius, float width, Color color, float height)
        {
            int first = vertices.Count;
            for (int i = 0; i <= Segments; i++)
            {
                float angle = i * Mathf.PI * 2f / Segments;
                var outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                float jag = i % 2 == 0 ? 0.5f : 0.8f;
                vertices.Add(outward * Mathf.Max(0f, radius - width * 0.5f) + Vector3.up * height);
                vertices.Add(outward * (radius + width * jag) + Vector3.up * height);
                tints.Add(color);
                tints.Add(color);
                if (i == 0) continue;
                int a = first + (i - 1) * 2;
                triangles.Add(a);
                triangles.Add(a + 2);
                triangles.Add(a + 1);
                triangles.Add(a + 1);
                triangles.Add(a + 2);
                triangles.Add(a + 3);
            }
        }
    }
}
