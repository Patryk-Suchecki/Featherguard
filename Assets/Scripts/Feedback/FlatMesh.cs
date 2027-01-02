using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Featherguard.Feedback
{
    public sealed class FlatMesh : IDisposable
    {
        readonly List<Vector3> vertices = new();
        readonly List<Color> tints = new();
        readonly List<int> triangles = new();
        readonly Mesh mesh;

        public FlatMesh(GameObject owner, Material material, int sortingOrder)
        {
            mesh = new Mesh { name = owner.name };
            mesh.MarkDynamic();
            owner.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = owner.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = sortingOrder;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        public void Clear()
        {
            vertices.Clear();
            tints.Clear();
            triangles.Clear();
        }

        public void Strip(IReadOnlyList<Vector3> points, Func<float, float> width, Vector3 normal, Color color, Vector3 offset = default)
        {
            if (points.Count < 2) return;
            int first = vertices.Count;
            for (int i = 0; i < points.Count; i++)
            {
                var along = points[Mathf.Min(points.Count - 1, i + 1)] - points[Mathf.Max(0, i - 1)];
                var side = Vector3.Cross(along, normal).normalized * (width(i / (points.Count - 1f)) * 0.5f);
                Add(points[i] + side + offset, color);
                Add(points[i] - side + offset, color);
                if (i == 0) continue;
                int a = first + (i - 1) * 2;
                Triangle(a, a + 2, a + 1);
                Triangle(a + 1, a + 2, a + 3);
            }
        }

        public void Disc(Vector3 center, Vector3 right, Vector3 up, Color color, int segments = 14)
        {
            int first = vertices.Count;
            Add(center, color);
            for (int i = 0; i <= segments; i++)
            {
                float angle = i * Mathf.PI * 2f / segments;
                Add(center + right * Mathf.Cos(angle) + up * Mathf.Sin(angle), color);
                if (i > 0) Triangle(first, first + i + 1, first + i);
            }
        }

        public void Diamond(Vector3 center, Vector3 right, Vector3 up, Color color)
        {
            int first = vertices.Count;
            Add(center + up, color);
            Add(center + right, color);
            Add(center - up, color);
            Add(center - right, color);
            Triangle(first, first + 1, first + 2);
            Triangle(first, first + 2, first + 3);
        }

        public void Quad(Vector3 center, Vector3 right, Vector3 up, Color color)
        {
            int first = vertices.Count;
            Add(center - right - up, color);
            Add(center - right + up, color);
            Add(center + right + up, color);
            Add(center + right - up, color);
            Triangle(first, first + 1, first + 2);
            Triangle(first, first + 2, first + 3);
        }

        public void Apply()
        {
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetColors(tints);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
        }

        public void Dispose() => Object.Destroy(mesh);

        void Add(Vector3 vertex, Color color)
        {
            vertices.Add(vertex);
            tints.Add(color);
        }

        void Triangle(int a, int b, int c)
        {
            triangles.Add(a);
            triangles.Add(b);
            triangles.Add(c);
        }
    }
}
