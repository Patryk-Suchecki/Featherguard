using System;
using System.Collections.Generic;
using UnityEngine;

namespace Featherguard.EditorTools
{
    public static class SceneEffects
    {
        const float CandleTowardsCamera = 0.03f;
        const float HearthScale = 0.4f;
        const float MapFlameHeight = 1.2f;

        static readonly Color EmberTint = new(2.6f, 0.9f, 0.25f, 1f);
        static readonly Color GlowTint = new(1.6f, 0.75f, 0.3f, 0.5f);
        static readonly Color SmokeTint = new(0.5f, 0.5f, 0.55f, 0.4f);
        static readonly Color WispTint = new(0.5f, 1.6f, 1.4f, 1f);
        static readonly Color MistTint = new(0.55f, 0.6f, 0.7f, 0.18f);
        static readonly Color LanternTint = new(1.8f, 1.1f, 0.45f, 0.7f);
        static readonly Color DragonTint = new(2.4f, 0.8f, 0.2f, 0.8f);
        static readonly Color ForestTint = new(0.5f, 1.8f, 0.5f, 0.6f);
        static readonly Color GhostTint = new(0.9f, 1.2f, 1.5f, 0.7f);

        static readonly Color WispCore = new(1.1f, 1.7f, 1.5f, 1f);
        static readonly Color WispMiddle = new(0.2f, 1.2f, 0.95f, 1f);
        static readonly Color WispEdge = new(0.03f, 0.55f, 0.5f, 1f);
        static readonly Color WispOutline = new(0.02f, 0.14f, 0.16f, 1f);
        static readonly Color WispGlowTint = new(0.25f, 1.2f, 0.95f, 0.55f);
        static readonly Color WindowTint = new(3f, 2f, 0.9f, 1f);
        static readonly Color CursedTint = new(0.5f, 0.25f, 0.95f, 0.07f);
        static readonly Color GroundGlowTint = new(0.75f, 0.4f, 1.5f, 0.5f);

        static readonly Dictionary<string, Action<Transform, EffectPlacement, string>> Builders = new()
        {
            ["Hearth"] = Hearth,
            ["Embers"] = Embers,
            ["Candle"] = Candle,
            ["Smoke"] = Smoke,
            ["Wisps"] = Wisps,
            ["Mist"] = Mist,
            ["Campfire"] = MapCampfire,
            ["Lantern"] = MapLantern,
            ["DragonFire"] = MapDragonFire,
            ["ForestGlow"] = MapForestGlow,
            ["MarshWisps"] = MapWisps,
            ["NavGhost"] = MapGhost,
            ["GroundMist"] = MapMist,
            ["Haze"] = Haze,
            ["Wisp"] = Wisp,
            ["CursedMist"] = CursedMist,
            ["GroundGlow"] = GroundGlow,
            ["Window"] = Window,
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
                    Debug.LogWarning($"Featherguard: unknown effect kind '{effect.kind}' on {effect.name}.");
                    continue;
                }
                var place = new GameObject(effect.name).transform;
                place.SetParent(root, false);
                place.position = SceneLayout.Point(effect.position);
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

        static void MapCampfire(Transform place, EffectPlacement effect, string materials) =>
            CampfireEffect.Create(place, materials, effect.extent[1] / MapFlameHeight, 4f);

        static void MapLantern(Transform place, EffectPlacement effect, string materials) =>
            Glow(place, $"{materials}/LanternGlow.mat", LanternTint, effect.extent[0] * 2.5f);

        static void MapDragonFire(Transform place, EffectPlacement effect, string materials)
        {
            var flame = EffectParts.Flame($"{materials}/DragonFlame.mat", CandleTowardsCamera);
            EffectParts.FlameQuad(place, flame, Vector3.zero, new Vector2(effect.extent[0], effect.extent[1]));
            Glow(place, $"{materials}/DragonGlow.mat", DragonTint, effect.extent[1] * 1.6f);
        }

        static void MapForestGlow(Transform place, EffectPlacement effect, string materials)
        {
            Glow(place, $"{materials}/ForestGlow.mat", ForestTint, effect.extent[0] * 1.6f);
            Drift(place, EffectParts.Additive($"{materials}/ForestWisp.mat", EffectParts.Dot, ForestTint), Extent(effect), 6, effect.extent[0] * 0.12f);
        }

        static void MapWisps(Transform place, EffectPlacement effect, string materials) =>
            Drift(place, EffectParts.Additive($"{materials}/Wisp.mat", EffectParts.Dot, WispTint), Extent(effect), 14, effect.extent[1] * 0.45f);

        static void MapGhost(Transform place, EffectPlacement effect, string materials)
        {
            Glow(place, $"{materials}/GhostGlow.mat", GhostTint, effect.extent[1]);
            Drift(place, EffectParts.Additive($"{materials}/GhostWisp.mat", EffectParts.Dot, GhostTint), Extent(effect), 4, effect.extent[0] * 0.2f);
        }

        static void MapMist(Transform place, EffectPlacement effect, string materials) =>
            DriftingMist(place, Extent(effect), EffectParts.Blended($"{materials}/Mist.mat", EffectParts.Dot, MistTint));

        static void CursedMist(Transform place, EffectPlacement effect, string materials) =>
            DriftingMist(place, Extent(effect), EffectParts.Additive($"{materials}/CursedMist.mat", EffectParts.Dot, CursedTint));

        static void Window(Transform place, EffectPlacement effect, string materials)
        {
            Glow(place, $"{materials}/WindowGlow.mat", LanternTint, 3f * effect.size);
            Glow(place, $"{materials}/WindowLight.mat", WindowTint, effect.size);
        }

        static void GroundGlow(Transform place, EffectPlacement effect, string materials) =>
            EffectParts.GroundQuad(place, EffectParts.Additive($"{materials}/GroundGlow.mat", EffectParts.Dot, GroundGlowTint), new Vector2(effect.extent[0], effect.extent[2]));

        static void Wisp(Transform place, EffectPlacement effect, string materials)
        {
            var flame = EffectParts.Flame($"{materials}/WispFlame.mat", CandleTowardsCamera);
            flame.SetColor("_CoreColor", WispCore);
            flame.SetColor("_MiddleColor", WispMiddle);
            flame.SetColor("_EdgeColor", WispEdge);
            flame.SetColor("_OutlineColor", WispOutline);
            EffectParts.FlameQuad(place, flame, new Vector3(0f, -0.4f, 0f) * effect.size, new Vector2(0.55f, 0.95f) * effect.size);
            Glow(place, $"{materials}/WispGlow.mat", WispGlowTint, 2.6f * effect.size);
            Drift(place, EffectParts.Additive($"{materials}/Wisp.mat", EffectParts.Dot, WispTint), new Vector3(1.6f, 1.2f, 1.2f) * effect.size, 5, 0.12f * effect.size);
        }

        static void DriftingMist(Transform place, Vector3 extent, Material material)
        {
            var system = EffectParts.Emitter(place, "Mist", material);
            var main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(14f, 20f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(extent.x * 0.5f, extent.x * 0.8f);
            main.maxParticles = 12;
            var emission = system.emission;
            emission.rateOverTime = 0.5f;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = extent;
            var velocity = system.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(extent.x * 0.01f, extent.x * 0.025f);
            velocity.y = new ParticleSystem.MinMaxCurve(0f, 0f);
            velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            EffectParts.Fade(system, 0.3f, 0.6f);
        }

        static void Haze(Transform place, EffectPlacement effect, string materials) =>
            EffectParts.HazeQuad(place, EffectParts.Asset($"{materials}/Haze.mat", Shader.Find(EffectParts.HazeShader)), new Vector2(effect.extent[0], effect.extent[1]));

        static Vector3 Extent(EffectPlacement effect) => SceneLayout.Point(effect.extent);

        static void Glow(Transform place, string material, Color tint, float size)
        {
            var system = EffectParts.Emitter(place, "Glow", EffectParts.Additive(material, EffectParts.Dot, tint));
            var main = system.main;
            main.duration = 1f;
            main.startLifetime = 1f;
            main.startSpeed = 0f;
            main.startSize = size;
            main.maxParticles = 1;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var emission = system.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });
            var shape = system.shape;
            shape.enabled = false;
        }

        static void Drift(Transform place, Material material, Vector3 box, int count, float size)
        {
            var system = EffectParts.Emitter(place, "Wisps", material);
            var main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(size * 0.2f, size * 0.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.7f, size * 1.3f);
            main.maxParticles = count;
            var emission = system.emission;
            emission.rateOverTime = count / 5.5f;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = box;
            var noise = system.noise;
            noise.enabled = true;
            noise.strength = size * 2f;
            noise.frequency = 0.25f;
            noise.scrollSpeed = 0.2f;
            EffectParts.Fade(system, 0.25f, 0.7f);
        }
    }
}
