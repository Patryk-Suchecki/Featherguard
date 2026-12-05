using System;
using System.Collections.Generic;
using UnityEngine;

namespace Featherguard.EditorTools
{
    public static class StrongholdEffects
    {
        const float CandleTowardsCamera = 0.03f;
        const float HearthScale = 0.4f;

        static readonly Color EmberTint = new(2.6f, 0.9f, 0.25f, 1f);
        static readonly Color GlowTint = new(1.6f, 0.75f, 0.3f, 0.5f);
        static readonly Color SmokeTint = new(0.5f, 0.5f, 0.55f, 0.4f);
        static readonly Color WispTint = new(0.5f, 1.6f, 1.4f, 1f);
        static readonly Color MistTint = new(0.55f, 0.6f, 0.7f, 0.18f);

        static readonly Dictionary<string, Action<Transform, EffectPlacement, string>> Builders = new()
        {
            ["Hearth"] = Hearth,
            ["Embers"] = Embers,
            ["Candle"] = Candle,
            ["Smoke"] = Smoke,
            ["Wisps"] = Wisps,
            ["Mist"] = Mist,
        };

        public static void Create(Transform parent, IEnumerable<EffectPlacement> effects, string materials)
        {
            if (effects == null) return;
            var root = new GameObject("Effects").transform;
            root.SetParent(parent, false);
            foreach (var effect in effects)
            {
                if (!Builders.TryGetValue(effect.kind, out var build))
                {
                    Debug.LogWarning($"Featherguard: unknown Stronghold effect kind '{effect.kind}' on {effect.name}.");
                    continue;
                }
                var place = new GameObject(effect.name).transform;
                place.SetParent(root, false);
                place.position = StrongholdLayout.Point(effect.position);
                build(place, effect, materials);
            }
        }

        static void Hearth(Transform place, EffectPlacement effect, string materials) =>
            CampfireEffect.Create(place, materials, HearthScale * effect.size, 3f);

        static void Embers(Transform place, EffectPlacement effect, string materials)
        {
            var system = EffectParts.Emitter(place, "Embers", EffectParts.Additive($"{materials}/Ember.mat", EffectParts.Dot, EmberTint));
            var main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.1f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
            main.maxParticles = 40;
            var emission = system.emission;
            emission.rateOverTime = 22f;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.55f * effect.size;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            EffectParts.Fade(system, 0.2f, 0.5f);
        }

        static void Candle(Transform place, EffectPlacement effect, string materials)
        {
            var flame = EffectParts.Flame($"{materials}/CandleFlame.mat", CandleTowardsCamera);
            EffectParts.FlameQuad(place, flame, Vector3.zero, new Vector2(0.07f, 0.13f) * effect.size);
            var system = EffectParts.Emitter(place, "Glow", EffectParts.Additive($"{materials}/CandleGlow.mat", EffectParts.Dot, GlowTint));
            var main = system.main;
            main.duration = 1f;
            main.startLifetime = 1f;
            main.startSpeed = 0f;
            main.startSize = 0.3f * effect.size;
            main.maxParticles = 1;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var emission = system.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });
            var shape = system.shape;
            shape.enabled = false;
            system.transform.localPosition = Vector3.up * 0.06f * effect.size;
        }

        static void Smoke(Transform place, EffectPlacement effect, string materials)
        {
            var system = EffectParts.Emitter(place, "Smoke", EffectParts.Blended($"{materials}/Smoke.mat", EffectParts.Dot, SmokeTint));
            var main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 0.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.6f, 0.9f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.maxParticles = 40;
            var emission = system.emission;
            emission.rateOverTime = 3.5f;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 6f;
            shape.radius = 0.15f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            var velocity = system.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
            velocity.y = new ParticleSystem.MinMaxCurve(0f, 0f);
            velocity.z = new ParticleSystem.MinMaxCurve(0.1f, 0.2f);
            var noise = system.noise;
            noise.enabled = true;
            noise.strength = 0.25f;
            noise.frequency = 0.3f;
            EffectParts.Grow(system, 1f, 4f * effect.size);
            EffectParts.Fade(system, 0.15f, 0.35f);
        }

        static void Wisps(Transform place, EffectPlacement effect, string materials)
        {
            var system = EffectParts.Emitter(place, "Wisps", EffectParts.Additive($"{materials}/Wisp.mat", EffectParts.Dot, WispTint));
            var main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.15f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.32f);
            main.maxParticles = 12;
            var emission = system.emission;
            emission.rateOverTime = 1.4f;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(4f, 0.8f, 3f) * effect.size;
            var noise = system.noise;
            noise.enabled = true;
            noise.strength = 0.6f;
            noise.frequency = 0.25f;
            noise.scrollSpeed = 0.2f;
            EffectParts.Fade(system, 0.25f, 0.7f);
        }

        static void Mist(Transform place, EffectPlacement effect, string materials)
        {
            var system = EffectParts.Emitter(place, "Mist", EffectParts.Blended($"{materials}/Mist.mat", EffectParts.Dot, MistTint));
            var main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(14f, 20f);
            main.startSpeed = 0f;
            main.startSize3D = true;
            main.startSizeX = new ParticleSystem.MinMaxCurve(6f * effect.size, 10f * effect.size);
            main.startSizeY = new ParticleSystem.MinMaxCurve(1f, 1.5f);
            main.startSizeZ = 1f;
            main.maxParticles = 30;
            var emission = system.emission;
            emission.rateOverTime = 1f;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(8f, 0f, 6f) * effect.size;
            var velocity = system.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(0.08f, 0.2f);
            velocity.y = new ParticleSystem.MinMaxCurve(0f, 0f);
            velocity.z = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);
            EffectParts.Fade(system, 0.3f, 0.6f);
        }
    }
}
