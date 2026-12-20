using System;
using System.Linq;
using Featherguard.Battle.Presentation;
using Featherguard.Core;
using Featherguard.Feedback;
using Featherguard.Meta;
using Featherguard.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Featherguard.Game
{
    public class PreparationBootstrap : MonoBehaviour
    {
        [SerializeField] GameConfig config;
        [SerializeField] Camera sceneCamera;
        [SerializeField] Transform[] heroSpots;
        [SerializeField] Transform[] enemySpots;

        static readonly Vector3 Behind = new(-2.1f, 1.2f, -3.5f);
        static readonly Vector3 DownTheRoad = new(2.6f, -0.6f, 3.8f);

        WorldProgress world;
        HeroRoster roster;
        PreparationHud hud;
        CameraFlight flight;
        Pose view;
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
            var activity = world.Chosen;
            if (activity == null)
            {
                leaving = true;
                SceneManager.LoadScene(GameScenes.WorldMap);
                return;
            }
            roster = SavedGame.Roster(config);
            PlaceUnits(activity);

            var levels = SavedGame.Levels(config);
            var rating = world.Rate(activity);
            bool story = world.IsStoryMission(activity);
            var rewards = SavedGame.Rewards(config);
            hud = gameObject.AddComponent<PreparationHud>();
            hud.Init(new PreparationInfo
            {
                Name = activity.displayName,
                Story = story,
                Type = activity.type,
                Waves = ActivityBattle.Waves(activity),
                Land = activity.land.displayName,
                Rating = rating,
                Daring = world.IsDaring(rating) && !activity.HasUnlock,
                Unlock = activity.unlock,
                Exp = rewards.Exp(activity, story, world.DaringMultiplier(rating)),
                RewardSlots = rewards.Slots(activity),
                Party = roster.Party.Select(h => $"{h.displayName} {levels.Level(h)}").ToList(),
                PartyComplete = roster.IsPartyComplete,
                Potions = PotionText(),
            }, Back, ChangeParty, OpenPotions, Fight);

            view = new Pose(sceneCamera.transform.position, sceneCamera.transform.rotation);
            flight = gameObject.AddComponent<CameraFlight>();
            flight.Init(sceneCamera.transform, SceneTravel.FlightTime);
            if (SceneTravel.Arrive()) ArriveOnTheRoad();
        }

        Pose Aside(Vector3 offset) => new(view.position + offset, view.rotation);

        void ArriveOnTheRoad()
        {
            hud.SetVisible(false);
            flight.Jump(Aside(Behind));
            FogCurtain.Create(covering: true).Clear(SceneTravel.ClearTime);
            flight.Fly(view, () => hud.SetVisible(true));
        }

        void PlaceUnits(ActivityDefinition activity)
        {
            var units = new BattleVisuals(config.presentation).Units;
            var party = roster.Party;
            for (int i = 0; i < party.Count && i < heroSpots.Length; i++)
                UnitModels.Place(units.Of(party[i]), heroSpots[i], Vector3.right);
            var wave = activity.encounter.waves.FirstOrDefault();
            if (wave == null) return;
            for (int i = 0; i < wave.enemies.Length && i < enemySpots.Length; i++)
                UnitModels.Place(units.Of(wave.enemies[i]), enemySpots[i], Vector3.left);
        }

        void Back()
        {
            if (leaving) return;
            var land = world.Chosen.land;
            world.ClearChoice();
            Depart(Behind, SfxId.Whoosh, () => SceneTravel.Load(GameScenes.WorldMap, land));
        }

        void ChangeParty()
        {
            if (leaving) return;
            leaving = true;
            FeedbackHub.Ui(SfxId.Whoosh);
            SceneManager.LoadScene(GameScenes.Stronghold);
        }

        void OpenPotions()
        {
            if (leaving) return;
            FeedbackHub.Ui(SfxId.Click);
            PotionPickerView.Build(hud.OpenPicker(), SavedGame.Potions(config), SavedGame.Loadout(config), () => hud.SetPotions(PotionText()), hud.ClosePicker);
        }

        string PotionText() =>
            string.Join(", ", SavedGame.Loadout(config).Picked.Select(s => s.Count > 1 ? $"{s.Potion.displayName} ×{s.Count}" : s.Potion.displayName));

        void Fight()
        {
            if (leaving) return;
            if (!roster.IsPartyComplete)
            {
                hud.Toast($"Pick {HeroRoster.PartySize} heroes in the Camp first");
                return;
            }
            Depart(DownTheRoad, SfxId.Rage, () => SceneTravel.Load(GameScenes.Battle));
        }

        void Depart(Vector3 offset, SfxId sound, Action arrived)
        {
            leaving = true;
            FeedbackHub.Ui(sound);
            hud.SetVisible(false);
            FogCurtain.Create(covering: false).Cover(SceneTravel.CoverTime);
            flight.Fly(Aside(offset), arrived);
        }
    }
}
