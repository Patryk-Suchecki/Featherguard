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

        WorldProgress world;
        HeroRoster roster;
        PreparationHud hud;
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
            world.ClearChoice();
            Leave(GameScenes.WorldMap, SfxId.Whoosh);
        }

        void ChangeParty()
        {
            if (leaving) return;
            Leave(GameScenes.Stronghold, SfxId.Whoosh);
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
            Leave(GameScenes.Battle, SfxId.Rage);
        }

        void Leave(string scene, SfxId sound)
        {
            leaving = true;
            FeedbackHub.Ui(sound);
            SceneManager.LoadScene(scene);
        }
    }
}
