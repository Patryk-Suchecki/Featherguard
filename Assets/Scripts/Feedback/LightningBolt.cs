using System.Collections.Generic;
using Featherguard.Core;
using UnityEngine;

namespace Featherguard.Feedback
{
    public sealed class LightningBolt : FlatEffect
    {
        const float FlickerTime = 0.05f;
        const float KinkLength = 0.38f;
        const float Jag = 0.3f;
        const float StrikeTime = 0.05f;
        const float GlowRange = 5f;
        const float GlowStrength = 2.4f;

        readonly List<Vector3> trunk = new();
        readonly List<List<Vector3>> branches = new();
        ShardColors colors;
        Vector3 path;
        Light glow;
        float width;
        float nextFlicker;

        protected override float Step => Time.unscaledDeltaTime * GameClock.Scale;

        public static void Spawn(Vector3 from, Vector3 to, float width, in ShardColors colors, float seconds, Material material, Camera view)
        {
            var bolt = Spawn<LightningBolt>("Lightning", from, seconds, material, view, FlatLayers.Lightning);
            bolt.path = to - from;
            bolt.width = width;
            bolt.colors = colors;
            bolt.glow = new GameObject("Glow").AddComponent<Light>();
            bolt.glow.transform.SetParent(bolt.transform, false);
            bolt.glow.transform.localPosition = bolt.path - view.transform.forward * 0.8f;
            bolt.glow.type = LightType.Point;
            bolt.glow.color = colors.Edge;
            bolt.glow.range = GlowRange;
            bolt.glow.shadows = LightShadows.None;
            bolt.Redraw();
        }

        protected override void Draw()
        {
            if (Age >= nextFlicker)
            {
                nextFlicker = Age + FlickerTime;
                Fork();
            }
            float fade = Hold(Progress, 0.45f, 1f);
            glow.intensity = GlowStrength * fade;
            int reached = Mathf.Clamp(Mathf.CeilToInt(trunk.Count * (Age + 0.02f) / StrikeTime), 2, trunk.Count);
            var visible = reached == trunk.Count ? trunk : trunk.GetRange(0, reached);
            Band(visible, 2.1f * fade, colors.Outline, 0f);
            Band(visible, 1.25f * fade, colors.Edge, 0.02f);
            Band(visible, 0.55f * fade, colors.Core, 0.04f);
        }

        void Band(List<Vector3> visible, float scale, Color color, float lift)
        {
            var normal = View.transform.forward;
            var offset = normal * -lift;
            Shape.Strip(visible, t => width * scale * Mathf.Lerp(1f, 0.55f, t), normal, color, offset);
            if (visible.Count < trunk.Count) return;
            foreach (var branch in branches)
                Shape.Strip(branch, t => width * scale * 0.6f * (1f - t), normal, color, offset);
        }

        void Fork()
        {
            Zigzag(trunk, Vector3.zero, path, Jag);
            branches.Clear();
            int count = Mathf.Clamp(Mathf.RoundToInt(path.magnitude * 0.8f), 2, 5);
            for (int i = 0; i < count; i++)
            {
                var root = trunk[Random.Range(1, trunk.Count - 1)];
                var turn = Quaternion.AngleAxis(Random.Range(25f, 55f) * (i % 2 == 0 ? 1f : -1f), View.transform.forward);
                var branch = new List<Vector3>();
                Zigzag(branch, root, root + turn * path.normalized * Random.Range(0.35f, 0.9f), Jag * 0.6f);
                branches.Add(branch);
            }
        }

        void Zigzag(List<Vector3> points, Vector3 from, Vector3 to, float jag)
        {
            points.Clear();
            var along = to - from;
            var side = Vector3.Cross(along, View.transform.forward).normalized;
            int kinks = Mathf.Clamp(Mathf.RoundToInt(along.magnitude / KinkLength), 3, 18);
            float turn = Random.value < 0.5f ? 1f : -1f;
            for (int i = 0; i <= kinks; i++)
            {
                bool end = i == 0 || i == kinks;
                float sway = end ? 0f : turn * Random.Range(0.15f, 1f) * jag * Mathf.Min(1f, along.magnitude);
                points.Add(from + along * ((i + (end ? 0f : Random.Range(-0.3f, 0.3f))) / kinks) + side * sway * 0.6f);
                turn = -turn;
            }
        }
    }
}
