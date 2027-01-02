using System.Collections.Generic;
using Featherguard.Core;
using UnityEngine;

namespace Featherguard.Feedback
{
    public sealed class Crackle : FlatEffect
    {
        const float FlickerTime = 0.06f;
        const int Kinks = 4;
        const float GlowRange = 3.5f;
        const float GlowStrength = 4f;

        readonly List<List<Vector3>> sparks = new();
        Transform anchor;
        Vector3 offset;
        Vector2 size;
        ShardColors colors;
        float nextFlicker;
        int count;
        bool gathers;
        Light glow;

        protected override float Step => gathers ? base.Step : Time.unscaledDeltaTime * GameClock.Scale;

        public static void Spawn(Transform anchor, Vector3 offset, Vector2 size, int sparks, bool gathers, in ShardColors colors, float seconds, Material material, Camera view)
        {
            var crackle = Spawn<Crackle>("Crackle", anchor.TransformPoint(offset), seconds, material, view, FlatLayers.Lightning);
            crackle.anchor = anchor;
            crackle.offset = offset;
            crackle.size = size;
            crackle.count = sparks;
            crackle.gathers = gathers;
            crackle.colors = colors;
            if (gathers) crackle.Shine(view);
            crackle.Redraw();
        }

        protected override void Draw()
        {
            if (anchor == null) return;
            transform.position = anchor.TransformPoint(offset);
            if (Age >= nextFlicker)
            {
                nextFlicker = Age + FlickerTime;
                Scatter();
            }
            float strength = gathers ? Mathf.Lerp(0.35f, 1f, Progress) : Hold(Progress, 0.5f, 1f);
            if (glow != null) glow.intensity = GlowStrength * strength;
            Band(0.09f * strength, colors.Outline, 0f);
            Band(0.055f * strength, colors.Edge, 0.02f);
            Band(0.024f * strength, colors.Core, 0.04f);
        }

        void Shine(Camera view)
        {
            glow = new GameObject("Glow").AddComponent<Light>();
            glow.transform.SetParent(transform, false);
            glow.transform.localPosition = view.transform.forward * -0.5f;
            glow.type = LightType.Point;
            glow.color = colors.Edge;
            glow.range = GlowRange;
            glow.shadows = LightShadows.None;
        }

        void Band(float width, Color color, float lift)
        {
            var normal = View.transform.forward;
            foreach (var spark in sparks)
                Shape.Strip(spark, t => width * Mathf.Sin(Mathf.PI * Mathf.Lerp(0.15f, 1f, t)), normal, color, normal * -(lift + size.x * 0.5f));
        }

        void Scatter()
        {
            sparks.Clear();
            var right = View.transform.right;
            var up = View.transform.up;
            float reach = gathers ? Mathf.Lerp(1.5f, 1f, Progress) : 1f;
            for (int i = 0; i < count; i++)
            {
                float angle = (i + Random.value) * Mathf.PI * 2f / count;
                float sweep = Random.Range(0.5f, 1.1f) * (Random.value < 0.5f ? 1f : -1f);
                var spark = new List<Vector3>();
                for (int k = 0; k <= Kinks; k++)
                {
                    float a = angle + sweep * k / Kinks;
                    float r = reach * Random.Range(0.72f, 1.2f);
                    spark.Add(right * (Mathf.Cos(a) * size.x * r) + up * (Mathf.Sin(a) * size.y * r));
                }
                sparks.Add(spark);
            }
        }
    }
}
