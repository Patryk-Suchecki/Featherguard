using System.Collections.Generic;
using UnityEngine;

namespace Featherguard.Feedback
{
    public sealed class ThunderSign : FlatEffect
    {
        const int Petals = 6;
        const int ArcSteps = 12;
        const int RingSteps = 40;
        const float Lift = 0.035f;
        const float OpenTime = 0.22f;
        const float TurnSpeed = 35f;

        readonly List<Vector3[]> lines = new();
        ShardColors colors;
        float radius;

        public static void Spawn(Vector3 ground, float radius, in ShardColors colors, float seconds, Material material, Camera view)
        {
            var sign = Spawn<ThunderSign>("Thunder Sign", ground, seconds, material, view, FlatLayers.Ground);
            sign.colors = colors;
            sign.radius = radius;
            sign.Trace();
            sign.Redraw();
        }

        protected override void Draw()
        {
            float open = Mathf.Clamp01(Age / OpenTime);
            float scale = Mathf.LerpUnclamped(0.2f, 1f, 1f + 2.2f * Mathf.Pow(open - 1f, 3f) + 1.2f * Mathf.Pow(open - 1f, 2f));
            transform.SetPositionAndRotation(transform.position, Quaternion.Euler(0f, TurnSpeed * Age, 0f));
            transform.localScale = new Vector3(scale, 1f, scale);
            float width = radius * 0.075f * Hold(Progress, 0.65f, 1f);
            Band(width * 1.9f, colors.Outline, Lift);
            Band(width, colors.Edge, Lift + 0.006f);
            Band(width * 0.4f, colors.Core, Lift + 0.012f);
        }

        void Band(float width, Color color, float height)
        {
            foreach (var line in lines)
                Shape.Strip(line, _ => width, Vector3.up, color, Vector3.up * height);
        }

        void Trace()
        {
            lines.Add(Arc(Vector3.zero, radius * 1.18f, 0f, 360f, RingSteps));
            for (int i = 0; i < Petals; i++)
            {
                float angle = i * 360f / Petals;
                lines.Add(Arc(Point(radius, angle), radius, angle + 120f, angle + 240f, ArcSteps));
            }
        }

        static Vector3[] Arc(Vector3 center, float radius, float from, float to, int steps)
        {
            var points = new Vector3[steps + 1];
            for (int i = 0; i <= steps; i++)
                points[i] = center + Point(radius, Mathf.Lerp(from, to, i / (float)steps));
            return points;
        }

        static Vector3 Point(float radius, float degrees) =>
            new(Mathf.Cos(degrees * Mathf.Deg2Rad) * radius, 0f, Mathf.Sin(degrees * Mathf.Deg2Rad) * radius);
    }
}
