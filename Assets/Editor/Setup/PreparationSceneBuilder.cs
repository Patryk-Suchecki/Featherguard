using System.Collections.Generic;
using System.Linq;
using Featherguard.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Featherguard.EditorTools
{
    public sealed class PreparationSceneBuilder
    {
        const string Kit = ContentPaths.Environment + "/Preparation";
        const string StrongholdKit = ContentPaths.Environment + "/Stronghold";
        const string RyeFieldsKit = ContentPaths.Environment + "/RyeFields";
        const string LayoutPath = Kit + "/Preparation.layout.json";
        const string SkyShader = "Featherguard/Hazy Sky";
        const float OutlineWidth = 0.2f;
        const float FarClip = 300f;
        const float FogDensity = 0.016f;
        const float MoonIntensity = 1.05f;
        const float SkyTopHeight = 0.3f;
        const string MoonTexture = Kit + "/Textures/Moon.png";
        const float MoonYaw = 47f;
        const float MoonHeight = 7.6f;
        const float MoonRadius = 0.034f;
        const float MoonGlowRadius = 0.3f;
        const float MoonGlow = 0.45f;
        const float Saturation = 4f;
        const float Exposure = 0.65f;

        static readonly Color Horizon = new(0.4f, 0.49f, 0.6f);
        static readonly Color SkyTop = new(0.2f, 0.27f, 0.38f);
        static readonly Color Fog = new(0.31f, 0.39f, 0.49f);
        static readonly Color Moonlight = new(0.66f, 0.76f, 1f);
        static readonly Color MoonDisc = new(0.95f, 0.98f, 1f);
        static readonly Color HazeTint = new(0.45f, 0.56f, 0.7f, 0.5f);
        static readonly Color ColorFilter = new(0.96f, 0.98f, 1f);
        static readonly Quaternion MoonDirection = Quaternion.Euler(48f, 40f, 0f);

        static readonly Dictionary<string, (Color Color, float Intensity, float Range, float Flicker)> Lamps = new()
        {
            ["Lantern"] = (new Color(1f, 0.76f, 0.42f), 16f, 13f, 0.12f),
            ["EnemyGlow"] = (new Color(0.55f, 0.25f, 1f), 20f, 11f, 0.15f),
            ["Wisp"] = (new Color(0.25f, 1f, 0.8f), 3f, 5f, 0.4f),
        };

        static readonly Dictionary<string, EnvironmentModels> Kits = new()
        {
            ["Preparation"] = new EnvironmentModels(Kit, new Dictionary<string, string>(), new HashSet<string>(), OutlineWidth),
            ["Stronghold"] = new EnvironmentModels(StrongholdKit, new Dictionary<string, string>(), new HashSet<string>()),
            ["RyeFields"] = new EnvironmentModels(RyeFieldsKit, new Dictionary<string, string>(), new HashSet<string>(), OutlineWidth),
        };

        static readonly Vector3[] HeroSpots = { new(-2.6f, 0f, 0f), new(-3.8f, 0f, 1.4f), new(-3.8f, 0f, -1.4f) };
        static readonly Vector3[] EnemySpots = { new(1.8f, 0f, 0f), new(3f, 0f, 1.5f), new(3f, 0f, -1.5f), new(4.2f, 0f, 0.6f), new(4.2f, 0f, -0.9f) };

        [MenuItem("Featherguard/Rebuild Preparation Scene")]
        public static void Run()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>($"{ContentPaths.Data}/GameConfig.asset");
            if (config == null)
            {
                Debug.LogError("Featherguard: GameConfig.asset is missing. Run Featherguard > Rebuild Battle Scene first.");
                return;
            }
            Build(config);
        }

        public static void Build(GameConfig config) => new PreparationSceneBuilder().Create(config);

        PreparationSceneBuilder() { }

        void Create(GameConfig config)
        {
            var layout = SceneLayout.Load<PreparationLayout>(LayoutPath);
            if (layout == null)
            {
                Debug.LogError($"Featherguard: {LayoutPath} is missing. Export it from the preparation scene in Blender.");
                return;
            }

            string configPath = AssetDatabase.GetAssetPath(config);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            config = AssetDatabase.LoadAssetAtPath<GameConfig>(configPath);
            NightScene.PostFX(ContentPaths.PreparationPostProfile);
            NightScene.Grade(ContentPaths.PreparationPostProfile, Saturation, ColorFilter, Exposure);
            Night();
            var camera = NightScene.CreateCamera(layout.camera, FarClip);

            var world = new GameObject("Road").transform;
            foreach (var model in layout.models)
                Model(world, model);
            foreach (var light in layout.lights)
            {
                var (color, intensity, range, flicker) = Lamps[light.name];
                NightScene.Lamp(world, light.name, SceneLayout.Point(light.position), color, intensity, range, null, flicker);
            }
            SceneEffects.Create(world, layout.effects, Kits["Preparation"].Materials);
            EffectParts.Asset($"{Kits["Preparation"].Materials}/Haze.mat", Shader.Find(EffectParts.HazeShader)).SetColor("_BaseColor", HazeTint);
            var heroes = Spots(world, "Hero Spots", HeroSpots);
            var enemies = Spots(world, "Enemy Spots", EnemySpots);

            var bootstrap = new GameObject("Game").AddComponent<PreparationBootstrap>();
            var serialized = new SerializedObject(bootstrap);
            serialized.FindProperty("config").objectReferenceValue = config;
            serialized.FindProperty("sceneCamera").objectReferenceValue = camera;
            SerializedArray.Set(serialized.FindProperty("heroSpots"), heroes);
            SerializedArray.Set(serialized.FindProperty("enemySpots"), enemies);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ContentPaths.PreparationScene);
            BuildScenes.Register();
            AssetDatabase.SaveAssets();
        }

        static void Night()
        {
            var moon = NightScene.ConfigureLighting();
            moon.color = Moonlight;
            moon.intensity = MoonIntensity;
            moon.transform.rotation = MoonDirection;
            RenderSettings.fogColor = Fog;
            RenderSettings.fogDensity = FogDensity;

            var sky = EffectParts.Asset($"{Kits["Preparation"].Materials}/Sky.mat", Shader.Find(SkyShader));
            sky.SetColor("_HorizonColor", Horizon);
            sky.SetColor("_TopColor", SkyTop);
            sky.SetFloat("_TopHeight", SkyTopHeight);
            sky.SetVector("_SunDirection", Quaternion.Euler(-MoonHeight, MoonYaw, 0f) * Vector3.forward);
            sky.SetTexture("_DiscMap", AssetDatabase.LoadAssetAtPath<Texture2D>(MoonTexture));
            sky.SetColor("_SunColor", MoonDisc);
            sky.SetFloat("_SunRadius", MoonRadius);
            sky.SetFloat("_GlowRadius", MoonGlowRadius);
            sky.SetFloat("_GlowStrength", MoonGlow);
            RenderSettings.skybox = sky;
        }

        static void Model(Transform world, PreparationModel model)
        {
            var place = new GameObject(model.name).transform;
            place.SetParent(world, false);
            place.localPosition = SceneLayout.Point(model.position);
            Kits[model.kit].Instance(place, model.name, Quaternion.Euler(model.pitch, model.yaw, 0f), model.scale, model.outline);
        }

        static Transform[] Spots(Transform world, string name, Vector3[] positions)
        {
            var group = new GameObject(name).transform;
            group.SetParent(world, false);
            return positions.Select((position, i) =>
            {
                var spot = new GameObject($"Spot {i + 1}").transform;
                spot.SetParent(group, false);
                spot.localPosition = position;
                return spot;
            }).ToArray();
        }
    }
}
