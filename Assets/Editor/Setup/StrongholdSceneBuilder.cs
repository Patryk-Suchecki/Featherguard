using System.Collections.Generic;
using System.Linq;
using Featherguard.Game;
using Featherguard.Meta;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Featherguard.EditorTools
{
    public sealed class StrongholdSceneBuilder
    {
        const string Models = ContentPaths.Environment + "/Stronghold";
        const string LayoutPath = Models + "/Stronghold.layout.json";
        const string Materials = Models + "/Materials";
        const string StumpModel = "Stump";
        const string RuinSuffix = "Ruined";
        const string GroundModel = "Ground";
        const string FireGroup = "Fire";
        const float SeatInFront = 0.6f;
        const float LabelGap = 0.25f;
        const float LabelMaxHeight = 6f;
        const float NearCamera = 10f;
        const float NearLabelHeight = 0.85f;
        const float FarClip = 800f;
        const float MoonIntensity = 1.4f;
        const float FogDensity = 0.003f;
        const float SkyRotation = 90f;
        const string SkyTexture = Models + "/Textures/Sky_Panorama.png";
        const float Saturation = -12f;

        static readonly Color Horizon = new(0.34f, 0.39f, 0.49f);
        static readonly Color Moonlight = new(0.72f, 0.74f, 0.86f);
        static readonly Color ColorFilter = new(1f, 0.97f, 0.94f);

        static readonly Dictionary<string, (StrongholdPlaceKind Kind, string Name)> Places = new()
        {
            ["Forge"] = (StrongholdPlaceKind.Forge, "Forge"),
            ["WiseWomansHut"] = (StrongholdPlaceKind.WiseWomansHut, "Wise Woman's Hut"),
            ["SacredOak"] = (StrongholdPlaceKind.SacredOak, "Sacred Oak"),
            ["Tavern"] = (StrongholdPlaceKind.Tavern, "Tavern"),
            ["Shop"] = (StrongholdPlaceKind.Shop, "Shop"),
            ["Camp"] = (StrongholdPlaceKind.Camp, "Campfire"),
            ["Embark"] = (StrongholdPlaceKind.Embark, "Signpost"),
        };

        static readonly Dictionary<string, (Building Building, string Group)> Buildings = new()
        {
            ["Forge"] = (Building.Forge, "Forge"),
            ["WiseWomansHut"] = (Building.WiseWomansHut, "Hut"),
            ["Tavern"] = (Building.Tavern, "Tavern"),
            ["Shop"] = (Building.Shop, "Shop"),
        };

        static readonly EnvironmentModels Environment = new(Models,
            new Dictionary<string, string> { ["SacredOakCrown"] = Models + "/Textures/SacredOakCrown_Albedo.png" },
            new HashSet<string> { "Shop", "Tavern" });

        static readonly Dictionary<string, float> Flicker = new() { [FireGroup] = 0.35f, ["Forge"] = 0.3f };

        Vector3 campfirePosition;

        [MenuItem("Featherguard/Rebuild Stronghold Scene")]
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

        public static void Build(GameConfig config) => new StrongholdSceneBuilder().Create(config);

        StrongholdSceneBuilder() { }

        void Create(GameConfig config)
        {
            var layout = SceneLayout.Load<StrongholdLayout>(LayoutPath);
            if (layout == null)
            {
                Debug.LogError($"Featherguard: {LayoutPath} is missing. Export it from the camp scene in Blender.");
                return;
            }

            string configPath = AssetDatabase.GetAssetPath(config);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            config = AssetDatabase.LoadAssetAtPath<GameConfig>(configPath);
            campfirePosition = SceneLayout.Point(layout.campfire);
            NightScene.PostFX(ContentPaths.StrongholdPostProfile);
            WarmPostFX();
            var moon = NightScene.ConfigureLighting();
            moon.intensity = MoonIntensity;
            moon.color = Moonlight;
            RenderSettings.fogColor = Horizon;
            RenderSettings.fogDensity = FogDensity;
            RenderSettings.skybox = SkyMaterial();
            var camera = Camera(layout.camera);

            var world = new GameObject("World").transform;
            Transform campfire = null;
            foreach (var model in layout.models.Where(m => m.name != StumpModel))
            {
                var root = Model(world, model, camera.transform.position);
                if (model.place == "Camp") campfire = root;
            }
            var lights = new GameObject("Lights").transform;
            lights.SetParent(world, false);
            foreach (var light in layout.lights)
                Light(lights, light);
            Flame(campfire, lights.Find(layout.lights.First(l => l.group == FireGroup).name));
            SceneEffects.Create(world, layout.effects, Materials);
            foreach (var model in layout.models.Where(m => m.place != null && Buildings.ContainsKey(m.place)))
                Ruin(world, model, layout);
            var seats = Seats(world, SeatPlacements(world, layout.seats, campfirePosition, config.campSeats), layout.models.First(m => m.name == StumpModel));

            var bootstrap = new GameObject("Game").AddComponent<StrongholdBootstrap>();
            var serialized = new SerializedObject(bootstrap);
            serialized.FindProperty("config").objectReferenceValue = config;
            serialized.FindProperty("sceneCamera").objectReferenceValue = camera;
            serialized.FindProperty("campfire").objectReferenceValue = campfire;
            serialized.FindProperty("campView").objectReferenceValue = CampView(world);
            var seatsProperty = serialized.FindProperty("seats");
            seatsProperty.arraySize = seats.Length;
            for (int i = 0; i < seats.Length; i++)
                seatsProperty.GetArrayElementAtIndex(i).objectReferenceValue = seats[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Seeder.EnsureFolder(System.IO.Path.GetDirectoryName(ContentPaths.StrongholdScene));
            EditorSceneManager.SaveScene(scene, ContentPaths.StrongholdScene);
            BuildScenes.Register();
            AssetDatabase.SaveAssets();
        }

        static Camera Camera(CameraPlacement placement)
        {
            var position = SceneLayout.Point(placement.position);
            var forward = SceneLayout.Point(placement.forward);
            var camera = NightScene.CreateCamera(position, position + forward, placement.fieldOfView);
            camera.transform.rotation = Quaternion.LookRotation(forward, SceneLayout.Point(placement.up));
            camera.farClipPlane = FarClip;
            camera.clearFlags = CameraClearFlags.Skybox;
            return camera;
        }

        static Material SkyMaterial()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(SkyTexture);
            if (importer.mipmapEnabled || importer.maxTextureSize != 4096 || importer.wrapModeV != TextureWrapMode.Clamp)
            {
                importer.mipmapEnabled = false;
                importer.maxTextureSize = 4096;
                importer.wrapModeU = TextureWrapMode.Repeat;
                importer.wrapModeV = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }
            string path = $"{Materials}/Sky.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Seeder.EnsureFolder(Materials);
                material = new Material(Shader.Find("Skybox/Panoramic"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = Shader.Find("Skybox/Panoramic");
            material.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(SkyTexture));
            material.SetFloat("_Mapping", 1f);
            material.SetFloat("_ImageType", 0f);
            material.SetFloat("_Rotation", SkyRotation);
            EditorUtility.SetDirty(material);
            return material;
        }

        static Transform Model(Transform world, ModelPlacement placement, Vector3 camera)
        {
            bool tappable = placement.place != null && Places.ContainsKey(placement.place);
            var root = tappable
                ? Place(world, placement, Places[placement.place].Kind, Places[placement.place].Name)
                : Group(world, placement.name, SceneLayout.Point(placement.position));
            Environment.Instance(root, placement.name, Quaternion.Euler(0f, placement.yaw, 0f), placement.scale);
            if (tappable)
            {
                NightScene.FitCollider(root, placement.place == "Camp" ? 3.2f : 0f);
                PlaceLabel(root, camera);
            }
            return root;
        }

        static void Ruin(Transform world, ModelPlacement placement, StrongholdLayout layout)
        {
            var (building, group) = Buildings[placement.place];
            var root = world.Find(Places[placement.place].Name);
            var parts = root.GetComponentsInChildren<Renderer>().Select(r => r.gameObject)
                .Concat(layout.lights.Where(l => l.group == group).Select(l => world.Find($"Lights/{l.name}").gameObject))
                .Concat(layout.effects.Where(e => e.group == group).Select(e => world.Find($"Effects/{e.name}").gameObject))
                .ToArray();
            var ruin = Environment.Instance(root, placement.name + RuinSuffix, Quaternion.Euler(0f, placement.yaw, 0f), placement.scale);
            ruin.SetActive(false);

            var serialized = new SerializedObject(root.gameObject.AddComponent<StrongholdBuilding>());
            serialized.FindProperty("building").enumValueIndex = (int)building;
            serialized.FindProperty("ruin").objectReferenceValue = ruin;
            var partsProperty = serialized.FindProperty("unlockedParts");
            partsProperty.arraySize = parts.Length;
            for (int i = 0; i < parts.Length; i++)
                partsProperty.GetArrayElementAtIndex(i).objectReferenceValue = parts[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static Transform Group(Transform parent, string name, Vector3 position)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            group.position = position;
            return group;
        }

        static void WarmPostFX()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ContentPaths.StrongholdPostProfile);
            if (profile == null || !profile.TryGet<ColorAdjustments>(out var color)) return;
            color.saturation.Override(Saturation);
            color.colorFilter.Override(ColorFilter);
            EditorUtility.SetDirty(profile);
        }

        void Flame(Transform campfire, Transform fireLight)
        {
            var flame = CampfireEffect.Create(campfire, Materials);
            var flickering = fireLight != null ? fireLight.GetComponent<FlickeringLight>() : null;
            if (flickering == null) return;
            var serialized = new SerializedObject(flickering);
            serialized.FindProperty("flame").objectReferenceValue = flame;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static List<SeatPlacement> SeatPlacements(Transform world, SeatPlacement[] layout, Vector3 fire, int count)
        {
            var ground = world.Find(GroundModel);
            var probes = ground != null
                ? ground.GetComponentsInChildren<MeshFilter>().Select(f => f.gameObject.AddComponent<MeshCollider>()).ToList()
                : new List<MeshCollider>();
            Physics.SyncTransforms();
            float HeightAt(float x, float z) => Physics.RaycastAll(new Vector3(x, fire.y + 20f, z), Vector3.down, 40f)
                .Where(hit => probes.Contains(hit.collider))
                .Select(hit => hit.point.y)
                .DefaultIfEmpty(fire.y)
                .Max();
            var seats = CampSeatArc.Extend(layout, fire, count, HeightAt);
            foreach (var probe in probes)
                Object.DestroyImmediate(probe);
            return seats;
        }

        static CampSeat[] Seats(Transform world, IEnumerable<SeatPlacement> placements, ModelPlacement stump)
        {
            var party = new GameObject("Seats").transform;
            party.SetParent(world, false);
            return placements.Select((placement, i) =>
            {
                var rotation = Quaternion.Euler(0f, placement.yaw, 0f);
                var seat = new GameObject($"Seat {i + 1}").transform;
                seat.SetParent(party, false);
                seat.SetPositionAndRotation(SceneLayout.Point(placement.position) + rotation * Vector3.forward * SeatInFront, rotation);
                var model = Environment.Instance(seat, StumpModel, Quaternion.identity, stump.scale);
                model.transform.localPosition = Vector3.back * SeatInFront;
                var collider = seat.gameObject.AddComponent<CapsuleCollider>();
                collider.center = Vector3.up * 0.8f;
                collider.height = 1.7f;
                collider.radius = 0.6f;
                var label = new GameObject("Label").transform;
                label.SetParent(seat, false);
                label.localPosition = Vector3.up * 2.1f;
                var component = new SerializedObject(seat.gameObject.AddComponent<CampSeat>());
                component.FindProperty("index").intValue = i;
                component.FindProperty("labelAnchor").objectReferenceValue = label;
                component.ApplyModifiedPropertiesWithoutUndo();
                return seat.GetComponent<CampSeat>();
            }).ToArray();
        }

        static void Light(Transform parent, LightPlacement placement)
        {
            var color = placement.group == FireGroup ? NightScene.WarmLight : new Color(placement.color[0], placement.color[1], placement.color[2]);
            float intensity = Mathf.Clamp(placement.energy / 30f, 2f, 12f);
            float range = Mathf.Clamp(8f + placement.energy / 20f, 8f, 24f);
            float flicker = Flicker.TryGetValue(placement.group, out float value) ? value : 0.1f;
            NightScene.Lamp(parent, placement.name, SceneLayout.Point(placement.position) - Vector3.up * 0.2f, color, intensity, range, null, flicker);
        }

        Transform CampView(Transform world)
        {
            var view = new GameObject("Camp View").transform;
            view.SetParent(world, false);
            view.position = campfirePosition + new Vector3(0f, 4.6f, -6.8f);
            view.rotation = Quaternion.LookRotation(campfirePosition + new Vector3(0f, 0.9f, 1.6f) - view.position);
            return view;
        }

        static void PlaceLabel(Transform root, Vector3 camera)
        {
            var renderers = root.GetComponentsInChildren<MeshRenderer>();
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers)
                bounds.Encapsulate(renderer.bounds);
            float height = Vector3.Distance(camera, bounds.center) < NearCamera
                ? bounds.min.y + bounds.size.y * NearLabelHeight
                : Mathf.Min(bounds.max.y, bounds.min.y + LabelMaxHeight) + LabelGap;
            root.Find("Label").position = new Vector3(bounds.center.x, height, bounds.center.z);
        }

        static Transform Place(Transform world, ModelPlacement placement, StrongholdPlaceKind kind, string displayName)
        {
            var root = Group(world, displayName, SceneLayout.Point(placement.position));
            var label = new GameObject("Label").transform;
            label.SetParent(root, false);
            var place = new SerializedObject(root.gameObject.AddComponent<StrongholdPlace>());
            place.FindProperty("kind").enumValueIndex = (int)kind;
            place.FindProperty("displayName").stringValue = displayName;
            place.FindProperty("labelAnchor").objectReferenceValue = label;
            place.ApplyModifiedPropertiesWithoutUndo();
            return root;
        }
    }
}
