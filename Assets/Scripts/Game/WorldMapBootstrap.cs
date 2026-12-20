using System;
using System.Collections.Generic;
using System.Linq;
using Featherguard.Core;
using Featherguard.Feedback;
using Featherguard.Meta;
using Featherguard.UI;
using UnityEngine;

namespace Featherguard.Game
{
    public class WorldMapBootstrap : MonoBehaviour
    {
        [SerializeField] GameConfig config;
        [SerializeField] Camera sceneCamera;
        [SerializeField] WorldMapLand[] lands;

        const float TapDistance = 100f;
        const float CloseUp = 0.3f;

        WorldProgress world;
        IScreenGestures gestures;
        WorldMapHud hud;
        CameraFlight flight;
        Pose overview;
        bool leaving;

        void Start()
        {
            GameClock.Paused = false;
            DynamicGI.UpdateEnvironment();
            var feedback = gameObject.AddComponent<FeedbackHub>();
            feedback.Init(config.sounds, sceneCamera, null, config.particleMaterial, config.feedback);
            Ui.Sprites = config.ui;
            DebugTools.Install(config);
            world = SavedGame.World(config);
            if (world.Chosen != null) world.ClearChoice();

            foreach (var land in lands)
                land.SetOpen(world.IsOpen(land.Land));
            gestures = new PointerGestures(0f);
            hud = gameObject.AddComponent<WorldMapHud>();
            hud.Init(sceneCamera, lands.Select(DescribeLand).ToList(), StartingLand(), world.StoryWon, world.StoryCount, SavedGame.Wallet(config).Gold, Back);

            overview = new Pose(sceneCamera.transform.position, sceneCamera.transform.rotation);
            flight = gameObject.AddComponent<CameraFlight>();
            flight.Init(sceneCamera.transform, SceneTravel.FlightTime);
            if (SceneTravel.Arrive(out var origin)) ArriveFrom(origin);
        }

        Pose OverStronghold()
        {
            var forward = overview.rotation * Vector3.forward;
            return Over(overview.position - forward * (overview.position.y / forward.y));
        }

        Pose OverLand(WorldMapLand land) => Over(Vector3.Lerp(land.LabelAnchor.position, land.ActivitiesAnchor.position, 0.5f));

        Pose Over(Vector3 focus) => new(Vector3.Lerp(focus, overview.position, CloseUp), overview.rotation);

        void ArriveFrom(LandDefinition origin)
        {
            var land = lands.FirstOrDefault(l => l.Land == origin);
            hud.SetVisible(false);
            flight.Jump(land != null ? OverLand(land) : OverStronghold());
            FogCurtain.Create(covering: true).Clear(SceneTravel.ClearTime);
            flight.Fly(overview, () => hud.SetVisible(true));
        }

        void Update()
        {
            if (leaving || hud == null || flight.Flying) return;
            var gesture = gestures.Read(holds: false);
            if (gesture.Kind != GestureKind.Tap) return;
            if (!Physics.Raycast(sceneCamera.ScreenPointToRay(gesture.Position), out var hit, TapDistance)) return;
            int land = Array.IndexOf(lands, hit.collider.GetComponentInParent<WorldMapLand>());
            if (land < 0) return;
            if (world.IsOpen(lands[land].Land))
            {
                FeedbackHub.Ui(SfxId.Click);
                hud.Select(land);
            }
            else
            {
                FeedbackHub.Ui(SfxId.Tick);
                hud.Refuse(land);
            }
        }

        int StartingLand()
        {
            int story = world.NextStory != null ? Array.FindIndex(lands, l => l.Land == world.NextStory.land) : -1;
            return story >= 0 ? story : Array.FindIndex(lands, l => world.IsOpen(l.Land));
        }

        MapLand DescribeLand(WorldMapLand land)
        {
            bool open = world.IsOpen(land.Land);
            return new MapLand
            {
                Name = land.Land.displayName,
                Open = open,
                StoryWon = world.StoryWonIn(land.Land),
                StoryTotal = world.StoryCountIn(land.Land),
                LabelAnchor = land.LabelAnchor,
                ActivitiesAnchor = land.ActivitiesAnchor,
                Activities = open ? world.ActivitiesIn(land.Land).Select(DescribeActivity).ToList() : new List<MapActivity>(),
            };
        }

        MapActivity DescribeActivity(ActivityDefinition activity) => new()
        {
            Name = activity.displayName,
            Type = activity.type,
            Story = world.IsStoryMission(activity),
            Rating = world.Rate(activity),
            Unlock = activity.HasUnlock,
            Select = () => Prepare(activity),
        };

        void Prepare(ActivityDefinition activity)
        {
            if (leaving || !world.Choose(activity)) return;
            leaving = true;
            Depart(OverLand(lands.First(l => l.Land == activity.land)), GameScenes.Preparation);
        }

        void Back()
        {
            if (leaving) return;
            leaving = true;
            Depart(OverStronghold(), GameScenes.Stronghold);
        }

        void Depart(Pose towards, string scene)
        {
            FeedbackHub.Ui(SfxId.Whoosh);
            hud.SetVisible(false);
            FogCurtain.Create(covering: false).Cover(SceneTravel.CoverTime);
            flight.Fly(towards, () => SceneTravel.Load(scene));
        }
    }
}
