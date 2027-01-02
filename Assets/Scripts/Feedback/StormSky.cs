using UnityEngine;
using UnityEngine.Rendering;

namespace Featherguard.Feedback
{
    public sealed class StormSky : FlatEffect
    {
        const float NightDepth = 5f;
        const float SkyDepth = 62f;
        const float SkyFloor = 0.03f;
        const float SkyCeiling = 1.02f;
        const float CloudWidth = 0.75f;
        const float GatherTime = 0.8f;
        const float ClearTime = 0.7f;
        const float FlashFade = 6f;
        const float Darkness = 0.5f;

        static readonly Color Night = new(0.004f, 0.007f, 0.04f);
        static readonly int AgeId = Shader.PropertyToID("_Age");
        static readonly int GatheredId = Shader.PropertyToID("_Gathered");
        static readonly int AspectId = Shader.PropertyToID("_Aspect");
        static readonly int FlashXId = Shader.PropertyToID("_FlashX");
        static readonly int FlashId = Shader.PropertyToID("_Flash");

        Material clouds;
        float seconds;
        float flash;
        float nextFlicker = 0.5f;

        public static StormSky Spawn(float seconds, Material flat, Material stormClouds, Camera view)
        {
            var sky = Spawn<StormSky>("Storm Sky", view.transform.position, seconds, flat, view, FlatLayers.Clouds);
            sky.transform.SetParent(view.transform, false);
            sky.transform.localPosition = Vector3.zero;
            sky.seconds = seconds;
            sky.clouds = new Material(stormClouds);
            sky.Hang();
            sky.Redraw();
            return sky;
        }

        public void Flash(Vector3 point)
        {
            flash = 1f;
            clouds.SetFloat(FlashXId, View.WorldToViewportPoint(point).x);
        }

        protected override void Draw()
        {
            if (Age >= nextFlicker && flash < 0.1f)
            {
                nextFlicker = Age + Random.Range(0.2f, 0.45f);
                flash = Random.Range(0.3f, 0.6f);
                clouds.SetFloat(FlashXId, Random.value);
            }
            flash = Mathf.Max(0f, flash - Time.deltaTime * FlashFade * Mathf.Max(0.3f, flash));
            float gathered = Mathf.SmoothStep(0f, 1f, Age / GatherTime) * Mathf.SmoothStep(0f, 1f, (seconds - Age) / ClearTime);
            clouds.SetFloat(AgeId, Age);
            clouds.SetFloat(GatheredId, gathered);
            clouds.SetFloat(FlashId, flash);

            var night = Night;
            night.a = Darkness * gathered * (1f - 0.7f * flash);
            float half = HalfHeight(NightDepth) * 1.2f;
            Shape.Quad(Vector3.forward * NightDepth, Vector3.right * half * View.aspect, Vector3.up * half, night);
        }

        void Hang()
        {
            var ahead = Vector3.ProjectOnPlane(View.transform.forward, Vector3.up).normalized;
            float floor = View.WorldToViewportPoint(View.transform.position + ahead * View.farClipPlane).y - SkyFloor;
            float height = (SkyCeiling - floor) * HalfHeight(SkyDepth) * 2f;
            float width = HalfHeight(SkyDepth) * 2f * View.aspect;

            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Clouds";
            Destroy(quad.GetComponent<Collider>());
            quad.transform.SetParent(transform, false);
            quad.transform.localPosition = new Vector3(0f, (floor + SkyCeiling - 1f) * HalfHeight(SkyDepth), SkyDepth);
            quad.transform.localScale = new Vector3(width * 1.02f, height, 1f);
            clouds.SetFloat(AspectId, width / height * CloudWidth);
            var renderer = quad.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = clouds;
            renderer.sortingOrder = FlatLayers.Clouds;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        float HalfHeight(float depth) => depth * Mathf.Tan(View.fieldOfView * 0.5f * Mathf.Deg2Rad);

        protected override void OnDestroy()
        {
            base.OnDestroy();
            Destroy(clouds);
        }
    }
}
