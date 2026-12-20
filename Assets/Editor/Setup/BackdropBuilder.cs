using System;
using System.Collections.Generic;
using System.Linq;
using Featherguard.Game;
using Featherguard.Meta;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Featherguard.EditorTools
{
    public static class BackdropBuilder
    {
        const string ShimmerShader = "Featherguard/Toon Shimmer";
        const string SkyShader = "Featherguard/Hazy Sky";
        const float OutlineWidth = 0.2f;
        const float VolumePriority = 1f;

        static readonly Dictionary<string, string> NoLeaves = new();
        static readonly HashSet<string> NoOpenSurfaces = new();

        static readonly Dictionary<string, BackdropLook> Looks = new()
        {
            ["RyeFields"] = new BackdropLook
            {
                Horizon = new Color(0.80f, 0.79f, 0.66f),
                SkyTop = new Color(0.62f, 0.68f, 0.655f),
                Fog = new Color(0.62f, 0.66f, 0.6f),
                SunDisc = new Color(1.7f, 1.4f, 0.75f),
                Haze = new Color(0.83f, 0.82f, 0.7f, 0.6f),
                LightIntensity = 1.15f,
                Saturation = 4f,
                Contrast = 6f,
                Exposure = 0.28f,
            },
        };

        public static BattleBackdrop[] Build(IEnumerable<LandDefinition> lands) =>
            lands.Where(l => l != null && Looks.ContainsKey(l.name)).Select(l => Build(l, Looks[l.name])).ToArray();

        static BattleBackdrop Build(LandDefinition land, BackdropLook look)
        {
            string folder = $"{ContentPaths.Environment}/{land.name}";
            string layoutPath = $"{folder}/{land.name}.layout.json";
            var layout = SceneLayout.Load<BackdropLayout>(layoutPath);
            if (layout == null) throw new InvalidOperationException($"Featherguard: {layoutPath} is missing.");

            var models = new EnvironmentModels(folder, NoLeaves, NoOpenSurfaces, OutlineWidth);
            var root = new GameObject($"{land.name}Backdrop");
            foreach (var model in layout.models)
                Model(root.transform, model, models);
            KeyLight(root.transform, layout.sun, look);
            PostFX(root.transform, $"Assets/Settings/{land.name}PostFX.asset", look);
            SceneEffects.Create(root.transform, layout.effects, models.Materials);
            TintHaze(root, look.Haze);

            var serialized = new SerializedObject(root.AddComponent<BattleBackdrop>());
            serialized.FindProperty("land").objectReferenceValue = land;
            serialized.FindProperty("sky").objectReferenceValue = Sky($"{models.Materials}/Sky.mat", layout, look);
            serialized.FindProperty("fogColor").colorValue = look.Fog;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{folder}/{land.name}Backdrop.prefab");
            UnityEngine.Object.DestroyImmediate(root);
            return prefab.GetComponent<BattleBackdrop>();
        }

        static void Model(Transform parent, BackdropModel model, EnvironmentModels models)
        {
            var place = new GameObject(model.name).transform;
            place.SetParent(parent, false);
            place.localPosition = SceneLayout.Point(model.position);
            bool outlined = model.outline || model.shimmer;
            var renderer = models.Instance(place, model.name, Quaternion.Euler(model.pitch, model.yaw, 0f), model.scale, outlined).GetComponentInChildren<Renderer>();
            if (!model.shimmer) return;
            renderer.sharedMaterial = Shimmer(models.Materials, renderer.sharedMaterial);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        static Material Shimmer(string folder, Material source)
        {
            var material = EffectParts.Asset($"{folder}/{source.name}Shimmer.mat", Shader.Find(ShimmerShader));
            material.SetTexture("_BaseMap", source.GetTexture("_BaseMap"));
            material.SetColor("_ShadowColor", source.GetColor("_ShadowColor"));
            return material;
        }

        static void KeyLight(Transform parent, BackdropSun sun, BackdropLook look)
        {
            var light = new GameObject("Sun").AddComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.rotation = Quaternion.LookRotation(SceneLayout.Point(sun.forward));
            light.type = LightType.Directional;
            light.color = new Color(sun.color[0], sun.color[1], sun.color[2]);
            light.intensity = look.LightIntensity;
            light.shadows = LightShadows.Hard;
        }

        static Material Sky(string path, BackdropLayout layout, BackdropLook look)
        {
            var toSun = SceneLayout.Point(layout.sun.disc) - SceneLayout.Point(layout.camera.position);
            var material = EffectParts.Asset(path, Shader.Find(SkyShader));
            material.SetColor("_HorizonColor", look.Horizon);
            material.SetColor("_TopColor", look.SkyTop);
            material.SetColor("_SunColor", look.SunDisc);
            material.SetVector("_SunDirection", toSun.normalized);
            material.SetFloat("_SunRadius", layout.sun.radius / toSun.magnitude);
            return material;
        }

        static void TintHaze(GameObject root, Color tint)
        {
            foreach (var renderer in root.GetComponentsInChildren<Renderer>().Where(r => r.sharedMaterial.shader.name == EffectParts.HazeShader))
                renderer.sharedMaterial.SetColor("_BaseColor", tint);
        }

        static void PostFX(Transform parent, string path, BackdropLook look)
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }
            if (!profile.TryGet<ColorAdjustments>(out var color))
            {
                color = profile.Add<ColorAdjustments>();
                color.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(color, profile);
            }
            color.saturation.Override(look.Saturation);
            color.contrast.Override(look.Contrast);
            color.postExposure.Override(look.Exposure);
            EditorUtility.SetDirty(color);
            EditorUtility.SetDirty(profile);

            var volume = new GameObject("PostFX").AddComponent<Volume>();
            volume.transform.SetParent(parent, false);
            volume.isGlobal = true;
            volume.priority = VolumePriority;
            volume.sharedProfile = profile;
        }
    }
}
