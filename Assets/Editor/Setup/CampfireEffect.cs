using UnityEngine;

namespace Featherguard.EditorTools
{
    public static class CampfireEffect
    {
        const float BaseHeight = 0.08f;
        const float TowardsCamera = 0.14f;

        static readonly (Vector2 Offset, Vector2 Size)[] Tongues =
        {
            (new Vector2(0f, 0f), new Vector2(0.8f, 1.12f)),
            (new Vector2(-0.2f, 0.12f), new Vector2(0.6f, 0.76f)),
            (new Vector2(0.2f, 0.06f), new Vector2(0.64f, 0.88f)),
        };
        static readonly Color SparkTint = new(3f, 1.4f, 0.4f, 1f);

        public static Transform Create(Transform parent, string materialFolder, float scale = 1f, float sparkRate = 7f)
        {
            var root = new GameObject("Fire").transform;
            root.SetParent(parent, false);
            var flame = EffectParts.Flame($"{materialFolder}/Flame.mat", TowardsCamera);
            foreach (var (offset, size) in Tongues)
                EffectParts.FlameQuad(root, flame, new Vector3(offset.x, BaseHeight, offset.y) * scale, size * scale);
            Sparks(root, EffectParts.Additive($"{materialFolder}/Spark.mat", EffectParts.Dot, SparkTint), scale, sparkRate);
            return root;
        }

        static void Sparks(Transform root, Material material, float scale, float rate)
        {
            var system = EffectParts.Emitter(root, "Sparks", material);
            var main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1f * scale, 2.2f * scale);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.14f);
            main.maxParticles = 30;
            var emission = system.emission;
            emission.rateOverTime = rate;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 10f;
            shape.radius = 0.5f * scale;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            var noise = system.noise;
            noise.enabled = true;
            noise.strength = 0.4f;
            noise.frequency = 0.4f;
            EffectParts.Fade(system, 0.05f, 0.4f);
        }
    }
}
