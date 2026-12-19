using System;
using System.Collections.Generic;
using System.Linq;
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

        static readonly Dictionary<Building, string> BuildingNames = new()
        {
            [Building.Forge] = "Forge",
            [Building.WiseWomansHut] = "Wise Woman's Hut",
            [Building.Tavern] = "Tavern",
            [Building.Shop] = "Shop",
        };

        static DebugMenu menu;
        static BattleController battle;

        public static void Install(GameConfig config)
        {
            if (menu != null || !Debug.isDebugBuild) return;
            menu = DebugMenu.Create(new[]
            {
                new DebugAction("Win battle", () => battle.End(true), available: InBattle),
                new DebugAction("Add materials", AddMaterials(config)),
                new DebugAction("Wipe storage", () => SavedGame.Storage(config).Clear(), confirm: true, keepOpen: true),
                new DebugAction("Add potions", AddPotions(config)),
                new DebugAction("Learn a potion schematic", LearnSchematics(() => SavedGame.Recipes(config))),
                new DebugAction("Learn an item schematic", LearnSchematics(() => SavedGame.ItemRecipes(config))),
                new DebugAction("Learn all schematics", () => LearnAll(config), confirm: true, keepOpen: true),
                new DebugAction("Reset schematics", () => SavedGame.Recipes(config).ForgetAll(), confirm: true, keepOpen: true),
                new DebugAction("Empty potion bag", () => SavedGame.Potions(config).Clear(), confirm: true, keepOpen: true),
                new DebugAction("Add equipment", AddEquipment(config)),
                new DebugAction("Empty the armoury", () => SavedGame.Armoury(config).Clear(), confirm: true, keepOpen: true),
                new DebugAction("Reroll side activities", () => RerollSideActivities(config)),
                new DebugAction("Open all lands", () => OpenAllLands(config), confirm: true),
                new DebugAction("Unlock a hero", UnlockHeroes(config)),
                new DebugAction("Unlock all heroes", () => Unlock(() => SavedGame.Roster(config).JoinAll()), confirm: true),
                new DebugAction("Unlock a building", UnlockBuildings(config)),
                new DebugAction("Unlock all buildings", () => Unlock(() => SavedGame.Buildings(config).UnlockAll()), confirm: true),
                new DebugAction("Reset all progress", () => ResetProgress(config), confirm: true),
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

        static DebugAction[] UnlockBuildings(GameConfig config) =>
            SavedGame.Buildings(config).All
                .Select(b => new DebugAction(BuildingNames[b], () => Unlock(() => SavedGame.Buildings(config).Unlock(b)), available: () => !SavedGame.Buildings(config).IsUnlocked(b), keepOpen: true))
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
