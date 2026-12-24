using System;
using System.Linq;
using Featherguard.Battle;
using Featherguard.Battle.Presentation;
using Featherguard.Core;
using Featherguard.Meta;
using Featherguard.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Featherguard.Game
{
    public static class DebugTools
    {
        static readonly int[] ItemAmounts = { 1, 5, 10 };
        static readonly int[] ExpAmounts = { 50, 200, 1000 };

        static DebugMenu menu;
        static BattleController battle;

        public static void Install(GameConfig config)
        {
            if (menu != null || !Debug.isDebugBuild) return;
            menu = DebugMenu.Create(
                new[]
                {
                    new DebugSection("Battle",
                        new DebugAction("Win battle", () => battle.End(true), available: InBattle),
                        new DebugAction("Skip wave", () => battle.SkipWave(), available: () => InBattle() && battle.CanSkipWave),
                        new DebugAction("Start a fight", StartFights(config))),
                    new DebugSection("Heroes",
                        new DebugAction("Unlock a hero", UnlockHeroes(config)),
                        new DebugAction("Unlock all heroes", () => Unlock(() => SavedGame.Roster(config).JoinAll()), confirm: true),
                        new DebugAction("Add hero EXP", AddExp(config)),
                        new DebugAction("Level up a hero", LevelUp(config)),
                        new DebugAction("Set every hero's level", SetLevels(config)),
                        new DebugAction("Give a talent", GiveTalents(config)),
                        new DebugAction("Reset talents", () => ChangeLevels(() => SavedGame.Talents(config).ForgetAll()), confirm: true, keepOpen: true)),
                },
                new[]
                {
                    new DebugSection("Items",
                        new DebugAction("Add 100 gold", () => SavedGame.Wallet(config).Add(100), keepOpen: true),
                        new DebugAction("Empty the wallet", () => SavedGame.Wallet(config).Clear(), confirm: true, keepOpen: true),
                        new DebugAction("Add materials", AddMaterials(config)),
                        new DebugAction("Wipe storage", () => SavedGame.Storage(config).Clear(), confirm: true, keepOpen: true),
                        new DebugAction("Add potions", AddPotions(config)),
                        new DebugAction("Empty potion bag", () => SavedGame.Potions(config).Clear(), confirm: true, keepOpen: true),
                        new DebugAction("Add equipment", AddEquipment(config)),
                        new DebugAction("Empty the armoury", () => SavedGame.Armoury(config).Clear(), confirm: true, keepOpen: true)),
                },
                new[]
                {
                    new DebugSection("Schematics",
                        new DebugAction("Learn a potion schematic", LearnSchematics(() => SavedGame.Recipes(config))),
                        new DebugAction("Learn an item schematic", LearnSchematics(() => SavedGame.ItemRecipes(config))),
                        new DebugAction("Learn all schematics", () => LearnAll(config), confirm: true, keepOpen: true),
                        new DebugAction("Reset schematics", () => SavedGame.Recipes(config).ForgetAll(), confirm: true, keepOpen: true)),
                    new DebugSection("World",
                        new DebugAction("Reroll side activities", () => RerollSideActivities(config)),
                        new DebugAction("Open all lands", () => OpenAllLands(config), confirm: true),
                        new DebugAction("Unlock a building", UnlockBuildings(config)),
                        new DebugAction("Unlock all buildings", () => Unlock(() => SavedGame.Buildings(config).UnlockAll()), confirm: true),
                        new DebugAction("Ruin all buildings", () => Unlock(() => SavedGame.Buildings(config).RuinAll()), confirm: true)),
                    new DebugSection("Save",
                        new DebugAction("Reset all progress", () => ResetProgress(config), confirm: true)),
                });
        }

        static DebugAction[] AddMaterials(GameConfig config) =>
            SavedGame.Storage(config).All
                .Select(m => new DebugAction(m.displayName, ItemAmounts, amount => SavedGame.Storage(config).Add(m, amount), Ui.Sprite(m.name)))
                .ToArray();

        static DebugAction[] AddPotions(GameConfig config) =>
            SavedGame.Potions(config).All
                .Select(p => new DebugAction(p.displayName, ItemAmounts, amount => SavedGame.Potions(config).Add(p, amount), Ui.Sprite(p.name)))
                .ToArray();

        static DebugAction[] AddEquipment(GameConfig config) =>
            SavedGame.Armoury(config).All
                .Select(i => new DebugAction(i.displayName, () => SavedGame.Armoury(config).Add(i, 1), keepOpen: true, icon: Ui.Sprite(i.name)))
                .ToArray();

        static DebugAction[] LearnSchematics(Func<RecipeBook> book) =>
            book().All
                .Where(r => !r.knownFromStart && r.product != null)
                .Select(r => new DebugAction(r.product.displayName, () => book().Learn(r), available: () => !book().Knows(r), keepOpen: true, icon: Ui.Sprite(r.product.name)))
                .ToArray();

        static DebugAction[] UnlockHeroes(GameConfig config) =>
            SavedGame.Roster(config).All.Skip(config.startingHeroes)
                .Select(h => new DebugAction(h.displayName, () => Unlock(() => SavedGame.Roster(config).Join(h)), available: () => !SavedGame.Roster(config).HasJoined(h), keepOpen: true))
                .ToArray();

        static DebugAction[] AddExp(GameConfig config) =>
            SavedGame.Roster(config).All
                .Select(h => new DebugAction(h.displayName, ExpAmounts, exp => ChangeLevels(() => SavedGame.Levels(config).Add(new[] { h }, exp)), available: () => CanLevel(config, h)))
                .ToArray();

        static DebugAction[] LevelUp(GameConfig config) =>
            SavedGame.Roster(config).All
                .Select(h => new DebugAction(h.displayName, () => ChangeLevels(() => SavedGame.Levels(config).SetLevel(h, SavedGame.Levels(config).Level(h) + 1)), available: () => CanLevel(config, h), keepOpen: true))
                .ToArray();

        static DebugAction[] SetLevels(GameConfig config) =>
            Enumerable.Range(1, config.progression.maxLevel)
                .Select(level => new DebugAction($"Level {level}", () => ChangeLevels(() => SetEveryLevel(config, level)), keepOpen: true))
                .ToArray();

        static DebugAction[] GiveTalents(GameConfig config) =>
            SavedGame.Roster(config).All
                .SelectMany(h => h.talents.SelectMany(t => t.options).Select(t => new DebugAction($"{h.displayName}: {t.displayName}", () => ChangeLevels(() => GiveTalent(config, h, t)),
                    available: () => SavedGame.Roster(config).HasJoined(h) && !SavedGame.Talents(config).Active(h).Contains(t), keepOpen: true)))
                .ToArray();

        static void GiveTalent(GameConfig config, UnitDefinition hero, TalentDefinition talent)
        {
            var talents = SavedGame.Talents(config);
            int needed = talents.LevelOf(talents.TierOf(hero, talent));
            var levels = SavedGame.Levels(config);
            if (levels.Level(hero) < needed) levels.SetLevel(hero, needed);
            talents.Pick(hero, talent);
        }

        static void SetEveryLevel(GameConfig config, int level)
        {
            foreach (var hero in SavedGame.Roster(config).All)
                SavedGame.Levels(config).SetLevel(hero, level);
        }

        static bool CanLevel(GameConfig config, UnitDefinition hero) =>
            SavedGame.Roster(config).HasJoined(hero) && SavedGame.Levels(config).Level(hero) < SavedGame.Levels(config).MaxLevel;

        static void ChangeLevels(Action change)
        {
            change();
            string scene = SceneManager.GetActiveScene().name;
            if (scene != GameScenes.Battle) Load(scene);
        }

        static DebugAction[] StartFights(GameConfig config) =>
            config.world.lands
                .Select(land => new DebugAction(land.displayName, config.world.storyMissions
                    .Select((mission, i) => (activity: mission, label: MainQuestLabel(mission, i)))
                    .Where(row => row.activity.land == land)
                    .Concat(land.sideActivities.Where(a => a != null).Select(a => (activity: a, label: a.displayName)))
                    .Select(row => new DebugAction(row.label, () => StartFight(config, row.activity)))
                    .ToArray()))
                .Append(new DebugAction("Test fights", config.world.testFights
                    .Where(a => a != null)
                    .GroupBy(a => a.land)
                    .Select(land => new DebugAction(land.Key.displayName, land
                        .Select(a => new DebugAction($"{a.displayName} (threat {a.threat})", () => StartFight(config, a)))
                        .ToArray()))
                    .ToArray()))
                .ToArray();

        static string MainQuestLabel(ActivityDefinition mission, int index) =>
            mission.displayName == $"Story {index + 1}" ? $"Main quest {index + 1}" : $"Main quest {index + 1}: {mission.displayName}";

        static void StartFight(GameConfig config, ActivityDefinition activity)
        {
            SavedGame.World(config).ChooseAnywhere(activity);
            Load(GameScenes.Preparation);
        }

        static DebugAction[] UnlockBuildings(GameConfig config) =>
            SavedGame.Buildings(config).All
                .Select(b => new DebugAction(ActivityText.BuildingName(b), () => Unlock(() => SavedGame.Buildings(config).Unlock(b)), available: () => !SavedGame.Buildings(config).IsUnlocked(b), keepOpen: true))
                .ToArray();

        static void LearnAll(GameConfig config)
        {
            SavedGame.Recipes(config).LearnAll();
            SavedGame.ItemRecipes(config).LearnAll();
        }

        public static void Track(BattleController controller) => battle = controller;

        static bool InBattle() => battle != null && !battle.Model.IsFinished;

        static void ResetProgress(GameConfig config)
        {
            SavedGame.ResetProgress(config);
            Load(GameScenes.Stronghold);
        }

        static void RerollSideActivities(GameConfig config)
        {
            SavedGame.World(config).Reroll();
            if (SceneManager.GetActiveScene().name == GameScenes.WorldMap) Load(GameScenes.WorldMap);
        }

        static void OpenAllLands(GameConfig config)
        {
            SavedGame.World(config).OpenAllLands();
            if (SceneManager.GetActiveScene().name == GameScenes.WorldMap) Load(GameScenes.WorldMap);
        }

        static void Unlock(Action unlock)
        {
            unlock();
            if (SceneManager.GetActiveScene().name == GameScenes.Stronghold) Load(GameScenes.Stronghold);
        }

        static void Load(string scene)
        {
            GameClock.Paused = false;
            SceneManager.LoadScene(scene);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnLoad() => battle = null;
    }
}
