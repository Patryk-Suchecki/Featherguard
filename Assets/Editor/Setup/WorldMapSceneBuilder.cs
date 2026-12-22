using System.Collections.Generic;
using System.Linq;
using Featherguard.Game;
using Featherguard.Meta;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Featherguard.EditorTools
{
    public sealed class WorldMapSceneBuilder
    {
        const string Models = ContentPaths.Environment + "/WorldMap";
        const string LayoutPath = Models + "/WorldMap.layout.json";
        const string LockedMistKind = "LockedMist";
        const string TerrainPrefix = "Terrain";
        const float MapScale = 0.1f;
        const float OutlineWidth = 0.1f;
        const float MoonIntensity = 3.2f;
        const float MoonShadow = 0.6f;
        const float FogDensity = 0.006f;
        const float MistParticleSize = 2.4f;
        const float MistParticlesPerSquareUnit = 8f;
        const float MistLift = 0.35f;

        static readonly Color MistTint = new(0.46f, 0.5f, 0.6f, 1f);

        static readonly EnvironmentModels Environment = new(Models,
            new Dictionary<string, string> { ["SacredOakLeaves"] = ContentPaths.Environment + "/Stronghold/Textures/SacredOakCrown_Albedo.png" },
            new HashSet<string>(), OutlineWidth);

        readonly Dictionary<string, Transform> terrains = new();

        [MenuItem("Featherguard/Rebuild World Map Scene")]
        public static void Run()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>($"{ContentPaths.Data}/GameConfig.asset");
            if (config == null)
            {
                Debug.LogError("Featherguard: GameConfig.asset is missing. Run Featherguard > Rebuild Battle Scene first.");
                return;
            }
            config.world = WorldCatalog.Build(new Seeder(false));
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
            Build(config);
        }

        public static void Build(GameConfig config) => new WorldMapSceneBuilder().Create(config);

        WorldMapSceneBuilder() { }

        void Create(GameConfig config)
        {
            var layout = SceneLayout.Load<WorldMapLayout>(LayoutPath);
            if (layout == null)
            {
                Debug.LogError($"Featherguard: {LayoutPath} is missing. Export it from the world map scene in Blender.");
                return;
            }

            string configPath = AssetDatabase.GetAssetPath(config);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            config = AssetDatabase.LoadAssetAtPath<GameConfig>(configPath);
            NightScene.PostFX(ContentPaths.WorldMapPostProfile);
            var moon = NightScene.ConfigureLighting();
            moon.intensity = MoonIntensity;
            moon.shadowStrength = MoonShadow;
            RenderSettings.fogDensity = FogDensity;
            var camera = Camera(layout.camera);

            var map = new GameObject("Map").transform;
            foreach (var model in layout.models)
                Model(map, model);
            var lights = Group(map, "Lights", Vector3.zero);
            foreach (var light in layout.lights)
                Light(lights, light);
            SceneEffects.Create(map, layout.effects.Where(e => e.kind != LockedMistKind).Select(Scaled), Environment.Materials);
            var mists = Group(map, "Locked Mist", Vector3.zero);
            var built = config.world.lands
                .Select(definition => Land(definition, layout, mists))
                .ToArray();

            var bootstrap = new GameObject("Game").AddComponent<WorldMapBootstrap>();
            var serialized = new SerializedObject(bootstrap);
            serialized.FindProperty("config").objectReferenceValue = config;
            serialized.FindProperty("sceneCamera").objectReferenceValue = camera;
            serialized.FindProperty("camp").objectReferenceValue = Camp(layout.stronghold);
            SerializedArray.Set(serialized.FindProperty("lands"), built);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ContentPaths.WorldMapScene);
            BuildScenes.Register();
            AssetDatabase.SaveAssets();
        }

        static Vector3 Point(float[] values) => SceneLayout.Point(values) * MapScale;

        static Camera Camera(CameraPlacement placement)
        {
            var position = Point(placement.position);
            var forward = SceneLayout.Point(placement.forward);
            var camera = NightScene.CreateCamera(position, position + forward, placement.fieldOfView);
            camera.transform.rotation = Quaternion.LookRotation(forward, SceneLayout.Point(placement.up));
            return camera;
        }

        void Model(Transform map, ModelPlacement placement)
        {
            var root = Group(map, placement.name, Point(placement.position));
            bool terrain = placement.name.StartsWith(TerrainPrefix);
            var instance = Environment.Instance(root, placement.name, Quaternion.Euler(0f, placement.yaw, 0f), placement.scale * MapScale, !terrain);
            if (terrain) terrains[placement.name] = instance.transform;
        }

        static Transform Group(Transform parent, string name, Vector3 position)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            group.position = position;
            return group;
        }

        static void Light(Transform parent, LightPlacement placement)
        {
            var color = new Color(placement.color[0], placement.color[1], placement.color[2]);
            float intensity = Mathf.Clamp(placement.energy / 200f, 2.5f, 5f);
            float range = Mathf.Clamp(placement.energy / 280f, 1.5f, 3.5f);
            NightScene.Lamp(parent, placement.name, Point(placement.position) - Vector3.up * 0.2f, color, intensity, range, null, 0.3f);
        }

        static EffectPlacement Scaled(EffectPlacement effect) => new()
        {
            name = effect.name,
            kind = effect.kind,
            land = effect.land,
            size = effect.size,
            position = effect.position.Select(v => v * MapScale).ToArray(),
            extent = effect.extent.Select(v => v * MapScale).ToArray(),
        };

        WorldMapLand Land(LandDefinition definition, WorldMapLayout layout, Transform mists)
        {
            var placement = layout.lands.First(l => l.land == definition.name);
            var terrain = terrains[placement.terrain];
            var root = terrain.parent;
            var mesh = TapArea(terrain);

            var label = Group(root, "Label", Point(placement.label));
            var pointer = Group(root, "Pointer", Point(placement.pointer));
            var mist = layout.effects.First(e => e.kind == LockedMistKind && e.land == placement.land);
            var cover = LockedMist(mists, mist.name, mesh);

            var land = new SerializedObject(root.gameObject.AddComponent<WorldMapLand>());
            land.FindProperty("land").objectReferenceValue = definition;
            land.FindProperty("pointerAnchor").objectReferenceValue = pointer;
            land.FindProperty("labelAnchor").objectReferenceValue = label;
            land.FindProperty("lockedCover").objectReferenceValue = cover;
            land.ApplyModifiedPropertiesWithoutUndo();
            return root.GetComponent<WorldMapLand>();
        }

        WorldMapCamp Camp(StrongholdPlacement placement)
        {
            var terrain = terrains[placement.terrain];
            TapArea(terrain);
            var camp = terrain.parent.gameObject.AddComponent<WorldMapCamp>();
            var serialized = new SerializedObject(camp);
            serialized.FindProperty("labelAnchor").objectReferenceValue = Group(terrain.parent, "Label", Point(placement.label));
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return camp;
        }

        static MeshFilter TapArea(Transform terrain)
        {
            var mesh = terrain.GetComponentInChildren<MeshFilter>();
            mesh.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh.sharedMesh;
            return mesh;
        }

        static GameObject LockedMist(Transform parent, string name, MeshFilter terrain)
        {
            var place = Group(parent, name, terrain.transform.position + Vector3.up * MistLift);
            place.rotation = terrain.transform.rotation;
            place.localScale = terrain.transform.lossyScale;
            var bounds = terrain.GetComponent<Renderer>().bounds;
            int count = Mathf.CeilToInt(bounds.size.x * bounds.size.z * MistParticlesPerSquareUnit);

            var system = EffectParts.Emitter(place, "Mist", EffectParts.Blended($"{Environment.Materials}/LockedMist.mat", EffectParts.Dot, MistTint));
            var main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(30f, 40f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(MistParticleSize * 0.7f, MistParticleSize);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.maxParticles = count;
            main.scalingMode = ParticleSystemScalingMode.Shape;
            var emission = system.emission;
            emission.rateOverTime = count / 30f;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Mesh;
            shape.meshShapeType = ParticleSystemMeshShapeType.Triangle;
            shape.mesh = terrain.sharedMesh;
            EffectParts.Fade(system, 0.15f, 0.85f);
            return place.gameObject;
        }
    }
}
