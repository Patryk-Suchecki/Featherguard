using System;
using System.Collections.Generic;
using System.Linq;
using Featherguard.Core;
using Featherguard.Feedback;
using Featherguard.Meta;
using Featherguard.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Featherguard.Game
{
    public class WorldMapBootstrap : MonoBehaviour
    {
        [SerializeField] GameConfig config;
        [SerializeField] Camera sceneCamera;
        [SerializeField] WorldMapLand[] lands;

        const float TapDistance = 100f;

        WorldProgress world;
        IScreenGestures gestures;
        WorldMapHud hud;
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
            hud.Init(sceneCamera, lands.Select(DescribeLand).ToList(), StartingLand(), world.StoryWon, world.StoryCount, Back);
        }

        void Update()
        {
            if (leaving || hud == null) return;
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
            Reward = activity.reward,
            Select = () => Prepare(activity),
        };

        void Prepare(ActivityDefinition activity)
        {
            if (leaving || !world.Choose(activity)) return;
            leaving = true;
            FeedbackHub.Ui(SfxId.Whoosh);
            SceneManager.LoadScene(GameScenes.Preparation);
        }

        void Back()
        {
            if (leaving) return;
            leaving = true;
            FeedbackHub.Ui(SfxId.Whoosh);
            SceneManager.LoadScene(GameScenes.Stronghold);
        }
    }
}
