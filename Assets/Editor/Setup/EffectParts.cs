using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Featherguard.EditorTools
{
    public static class EffectParts
    {
        const string ParticleShader = "Universal Render Pipeline/Particles/Unlit";
        public const string HazeShader = "Featherguard/Ground Haze";
        const string FlameShader = "Featherguard/Toon Flame";
        const string DotSource = ContentPaths.Materials + "/Particle.mat";

        public static Texture Dot
        {
            get
            {
                var dot = AssetDatabase.LoadAssetAtPath<Material>(DotSource);
                return dot != null ? dot.mainTexture : null;
            }
        }

        public static ParticleSystem Emitter(Transform root, string name, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            var system = go.AddComponent<ParticleSystem>();
            var main = system.main;
            main.loop = true;
            main.prewarm = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return system;
        }

        public static void Fade(ParticleSystem system, float fadeIn, float fadeOutFrom)
        {
            var color = system.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, fadeIn), new GradientAlphaKey(1f, fadeOutFrom), new GradientAlphaKey(0f, 1f) });
            color.color = gradient;
        }

        public static void Grow(ParticleSystem system, float from, float to)
        {
            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, from, 1f, to));
        }

        public static Material Additive(string path, Texture texture, Color tint) =>
            Particles(path, texture, tint, BlendMode.One);

        public static Material Blended(string path, Texture texture, Color tint) =>
            Particles(path, texture, tint, BlendMode.OneMinusSrcAlpha);

        public static Material Flame(string path, float towardsCamera)
        {
            var shader = Shader.Find(FlameShader);
            var material = Load(path, shader);
            material.shader = shader;
            material.SetFloat("_Forward", towardsCamera);
            EditorUtility.SetDirty(material);
            return material;
        }

        public static void FlameQuad(Transform root, Material material, Vector3 position, Vector2 size) => Quad(root, "Flame", material, position, size);

        static Transform Quad(Transform root, string name, Material material, Vector3 position, Vector2 size)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.name = name;
            quad.transform.SetParent(root, false);
            quad.transform.localPosition = position + Vector3.up * size.y * 0.5f;
            quad.transform.localScale = new Vector3(size.x, size.y, 1f);
            var renderer = quad.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return quad.transform;
        }

        public static void GroundQuad(Transform root, Material material, Vector2 size)
        {
            var quad = Quad(root, "Ground Glow", material, Vector3.zero, size);
            quad.localPosition = Vector3.zero;
            quad.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }

        public static void HazeQuad(Transform root, Material material, Vector2 size) => Quad(root, "Haze", material, Vector3.zero, size);

        public static Material Asset(string path, Shader shader)
        {
            var material = Load(path, shader);
            material.shader = shader;
            EditorUtility.SetDirty(material);
            return material;
        }

        static Material Particles(string path, Texture texture, Color tint, BlendMode destination)
        {
            var shader = Shader.Find(ParticleShader);
            var material = Load(path, shader);
            material.shader = shader;
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", tint);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", destination == BlendMode.One ? 2f : 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)destination);
            material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)destination);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            material.SetOverrideTag("RenderType", "Transparent");
            EditorUtility.SetDirty(material);
            return material;
        }

        static Material Load(string path, Shader shader)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            Seeder.EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
