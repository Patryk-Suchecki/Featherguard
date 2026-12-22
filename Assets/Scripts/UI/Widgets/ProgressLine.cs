using UnityEngine;
using UnityEngine.UI;

namespace Featherguard.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ProgressLine : MaskableGraphic
    {
        const float HalfWidth = 7f;
        const float Border = 2f;
        const float Feather = 1.5f;

        static readonly Color BorderColor = new(0.24f, 0.15f, 0.04f);
        static readonly Color EmptyColor = Color.black;
        static readonly Color FillColor = new(0.93f, 0.05f, 0.04f);

        Vector2 tip;
        Vector2 corner;
        Vector2 end;
        float fraction;

        public static ProgressLine Create(RectTransform parent, Vector2 tip, Vector2 corner, Vector2 end, float fraction)
        {
            var line = Ui.Rect("Progress", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero).gameObject.AddComponent<ProgressLine>();
            line.raycastTarget = false;
            line.tip = tip;
            line.corner = corner;
            line.end = end;
            line.fraction = Mathf.Clamp01(fraction);
            line.SetVerticesDirty();
            return line;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var first = (corner - tip).normalized;
            var last = (end - corner).normalized;
            float outer = HalfWidth + Border;
            var clear = new Color(BorderColor.r, BorderColor.g, BorderColor.b, 0f);
            var (outerTip, outerEnd) = (tip - first * Border, end + last * Border);
            Band(mesh, outerTip, outerEnd, -outer - Feather, -outer, clear, BorderColor);
            Band(mesh, outerTip, outerEnd, outer, outer + Feather, BorderColor, clear);
            Band(mesh, outerTip, outerEnd, -outer, outer, BorderColor, BorderColor);
            Band(mesh, tip, end, -HalfWidth, HalfWidth, EmptyColor, EmptyColor);

            float tail = (corner - tip).magnitude;
            float filled = (tail + (end - corner).magnitude) * fraction;
            if (filled <= 0f) return;
            if (filled <= tail) Quad(mesh, tip, tip + first * filled, Normal(first), Normal(first), -HalfWidth, HalfWidth, FillColor, FillColor);
            else Band(mesh, tip, corner + last * (filled - tail), -HalfWidth, HalfWidth, FillColor, FillColor);
        }

        void Band(VertexHelper mesh, Vector2 from, Vector2 to, float low, float high, Color lowColor, Color highColor)
        {
            var before = Normal((corner - from).normalized);
            var after = Normal((to - corner).normalized);
            var miter = (before + after).normalized;
            miter /= Vector2.Dot(miter, before);
            Quad(mesh, from, corner, before, miter, low, high, lowColor, highColor);
            Quad(mesh, corner, to, miter, after, low, high, lowColor, highColor);
        }

        void Quad(VertexHelper mesh, Vector2 from, Vector2 to, Vector2 fromSide, Vector2 toSide, float low, float high, Color lowColor, Color highColor)
        {
            int index = mesh.currentVertCount;
            mesh.AddVert(from + fromSide * low, lowColor * color, Vector2.zero);
            mesh.AddVert(from + fromSide * high, highColor * color, Vector2.zero);
            mesh.AddVert(to + toSide * high, highColor * color, Vector2.zero);
            mesh.AddVert(to + toSide * low, lowColor * color, Vector2.zero);
            mesh.AddTriangle(index, index + 1, index + 2);
            mesh.AddTriangle(index, index + 2, index + 3);
        }

        static Vector2 Normal(Vector2 direction) => new(-direction.y, direction.x);
    }
}
