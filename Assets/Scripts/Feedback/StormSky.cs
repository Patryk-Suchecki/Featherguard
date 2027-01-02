using UnityEngine;

namespace Featherguard.Feedback
{
    public sealed class StormSky : FlatEffect
    {
        const int Puffs = 15;
        const float Distance = 5f;
        const float GatherTime = 0.45f;
        const float ClearTime = 0.45f;
        const float FlashFade = 7f;

        static readonly Color Night = new(0.004f, 0.006f, 0.035f);
        static readonly Color FarCloud = new(0.014f, 0.018f, 0.06f);
        static readonly Color NearCloud = new(0.035f, 0.045f, 0.12f);

        readonly Vector3[] far = new Vector3[Puffs];
        readonly Vector3[] near = new Vector3[Puffs];
        ShardColors colors;
        float seconds;
        float flash;
        float nextFlicker = 0.5f;

        public static StormSky Spawn(in ShardColors colors, float seconds, Material material, Camera view)
        {
            var sky = Spawn<StormSky>("Storm Sky", view.transform.position, seconds, material, view, FlatLayers.Clouds);
            sky.transform.SetParent(view.transform, false);
            sky.transform.localPosition = Vector3.forward * Distance;
            sky.colors = colors;
            sky.seconds = seconds;
            Scatter(sky.far, 0.24f, 0.36f);
            Scatter(sky.near, 0.2f, 0.3f);
            sky.Redraw();
            return sky;
        }

        public void Flash(float strength) => flash = Mathf.Max(flash, strength);

        protected override void Draw()
        {
            if (Age >= nextFlicker)
            {
                nextFlicker = Age + Random.Range(0.25f, 0.5f);
                Flash(0.45f);
            }
            flash = Mathf.Max(0f, flash - Time.unscaledDeltaTime * FlashFade * Mathf.Max(0.3f, flash));

            float halfHeight = Distance * Mathf.Tan(View.fieldOfView * 0.5f * Mathf.Deg2Rad);
            var half = new Vector2(halfHeight * View.aspect, halfHeight);
            float gathered = Mathf.SmoothStep(0f, 1f, Age / GatherTime) * Mathf.SmoothStep(0f, 1f, (seconds - Age) / ClearTime);
            var night = Night;
            night.a = 0.42f * gathered * (1f - 0.8f * flash);
            Shape.Quad(Vector3.zero, Vector3.right * half.x * 1.2f, Vector3.up * half.y * 1.2f, night);
            float raised = (1f - gathered) * half.y * 0.75f;
            Layer(far, half, raised * 1.4f, half.y * 0.72f, Color.Lerp(FarCloud, colors.Edge, flash * 0.7f));
            Layer(near, half, raised, half.y * 0.92f, Color.Lerp(NearCloud, colors.Edge, flash * 0.35f));
        }

        void Layer(Vector3[] puffs, Vector2 half, float raised, float level, Color fill)
        {
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < puffs.Length; i++)
                {
                    var puff = puffs[i];
                    float drift = Mathf.Sin(Age * 1.3f + i) * 0.03f;
                    var center = new Vector3((puff.x + drift) * half.x, level + raised + puff.y * half.y, pass * -0.01f);
                    float radius = puff.z * half.y * (pass == 0 ? 1.09f : 1f);
                    Shape.Disc(center, Vector3.right * radius * 1.25f, Vector3.up * radius, pass == 0 ? colors.Outline : fill);
                    Shape.Quad(center + Vector3.up * half.y * 0.4f, Vector3.right * radius * 1.1f, Vector3.up * half.y * 0.4f, pass == 0 ? colors.Outline : fill);
                }
        }

        static void Scatter(Vector3[] puffs, float smallest, float largest)
        {
            for (int i = 0; i < puffs.Length; i++)
                puffs[i] = new Vector3(Mathf.Lerp(-1.1f, 1.1f, i / (puffs.Length - 1f)) + Random.Range(-0.04f, 0.04f), Random.Range(-0.05f, 0.08f), Random.Range(smallest, largest));
        }
    }
}
