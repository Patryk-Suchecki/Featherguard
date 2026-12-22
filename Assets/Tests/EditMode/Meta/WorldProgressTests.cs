using System.Linq;
using Featherguard.Battle;
using Featherguard.Meta;
using NUnit.Framework;
using UnityEngine;

namespace Featherguard.Tests
{
    public class WorldProgressTests
    {
        LandDefinition fields;
        LandDefinition marshes;
        LandDefinition mountain;
        ActivityDefinition[] story;
        WorldDefinition world;
        MemorySaveStore store;
        MetaProgression meta;

        static LandDefinition Land(string name)
        {
            var land = ScriptableObject.CreateInstance<LandDefinition>();
            land.name = name;
            return land;
        }

        static ActivityDefinition Activity(string name, LandDefinition land, ActivityType type = ActivityType.SingleFight, int threat = 1, int availableAfter = 0)
        {
            var activity = ScriptableObject.CreateInstance<ActivityDefinition>();
            activity.name = name;
            activity.land = land;
            activity.type = type;
            activity.threat = threat;
            activity.availableAfter = availableAfter;
            return activity;
        }

        [SetUp]
        public void SetUp()
        {
            fields = Land("Fields");
            marshes = Land("Marshes");
            mountain = Land("Mountain");
            story = new[]
            {
                Activity("S1", fields), Activity("S2", fields), Activity("S3", marshes),
                Activity("S4", fields, ActivityType.BossFight), Activity("S5", mountain),
            };
            fields.sideActivities = new[]
            {
                Activity("F1", fields), Activity("F2", fields, ActivityType.WavesFight), Activity("F3", fields, ActivityType.EliteFight),
                Activity("FLate", fields, availableAfter: 3), Activity("FBoss", fields, ActivityType.BossFight),
            };
            marshes.sideActivities = new[] { Activity("M1", marshes), Activity("M2", marshes) };
            mountain.sideActivities = new[] { Activity("Mt1", mountain) };
            world = ScriptableObject.CreateInstance<WorldDefinition>();
            world.lands = new[] { fields, marshes, mountain };
            world.storyMissions = story;
            store = new MemorySaveStore();
            meta = new MetaProgression(ScriptableObject.CreateInstance<MetaConfig>(), store);
        }

        WorldProgress Create(params float[] rolls) => meta.CreateWorld(world, new FakeRandom(0f, rolls));

        [Test]
        public void NewWorld_HasOnlyTheFirstLandOpenAndTheFirstStoryMissionNext()
        {
            var progress = Create();

            Assert.AreSame(story[0], progress.NextStory);
            Assert.IsTrue(progress.IsOpen(fields));
            Assert.IsFalse(progress.IsOpen(marshes));
            Assert.IsFalse(progress.IsOpen(mountain));
        }

        [Test]
        public void WinningTheNextStoryMission_AdvancesTheStory()
        {
            var progress = Create();

            progress.Win(story[0]);

            Assert.AreSame(story[1], progress.NextStory);
            Assert.AreEqual(1, progress.StoryWon);
        }

        [Test]
        public void WinningASideActivity_DoesNotAdvanceTheStory()
        {
            var progress = Create();

            progress.Win(fields.sideActivities[0]);

            Assert.AreSame(story[0], progress.NextStory);
        }

        [Test]
        public void ALand_OpensWhenTheNextStoryMissionIsInItAndStaysOpen()
        {
            var progress = Create();
            progress.Win(story[0]);
            Assert.IsFalse(progress.IsOpen(marshes));

            progress.Win(story[1]);
            Assert.IsTrue(progress.IsOpen(marshes));

            progress.Win(story[2]);
            Assert.IsTrue(progress.IsOpen(marshes));
        }

        [Test]
        public void OpeningAllLands_WinsTheStoryOnlyUntilTheLastLandOpens()
        {
            var progress = Create();

            progress.OpenAllLands();

            Assert.IsTrue(world.lands.All(progress.IsOpen));
            Assert.AreSame(story[4], progress.NextStory);
            Assert.IsNull(progress.Chosen);
        }

        [Test]
        public void ALandWithTheStoryMission_CountsItAsOneOfItsPlaces()
        {
            var progress = Create(0.99f);

            var activities = progress.ActivitiesIn(fields);

            Assert.AreEqual(3, activities.Count);
            Assert.AreSame(story[0], activities[0]);
        }

        [Test]
        public void TheMap_AlwaysHasASideActivity_EvenWhenTheStoryMissionTakesTheOnlyPlace()
        {
            var progress = Create(0f);

            var activities = progress.ActivitiesIn(fields);

            Assert.AreEqual(2, activities.Count);
            Assert.AreSame(story[0], activities[0]);
            Assert.IsFalse(progress.IsStoryMission(activities[1]));
        }

        [Test]
        public void TheMap_HasNoSideActivity_OnlyWhenNoneCanBeDrawn()
        {
            fields.sideActivities = new ActivityDefinition[0];

            var progress = Create(0.99f);

            CollectionAssert.AreEqual(new[] { story[0] }, progress.ActivitiesIn(fields).ToList());
        }

        [Test]
        public void ASavedMapWithoutSideActivities_IsDrawnAgain()
        {
            Create(0f);
            meta.Data.world.offers.ForEach(offer => offer.activities.Clear());
            store.Save(meta.Data);

            var reloaded = new MetaProgression(meta.Config, store).CreateWorld(world, new FakeRandom(0f));

            Assert.AreEqual(2, reloaded.ActivitiesIn(fields).Count);
        }

        [Test]
        public void ASchematicFight_LeavesThePoolOnceItsSchematicIsLearned()
        {
            var recipe = ScriptableObject.CreateInstance<RecipeDefinition>();
            recipe.name = "Recipe";
            var fight = Activity("Schematic", fields);
            fight.unlock = UnlockKind.Schematic;
            fight.schematic = recipe;
            fields.sideActivities = new[] { fight };
            var config = ScriptableObject.CreateInstance<PotionConfig>();
            config.recipes = new[] { recipe };
            var progress = meta.CreateWorld(world, new FakeRandom(0.99f));
            CollectionAssert.Contains(progress.ActivitiesIn(fields).ToList(), fight);

            meta.CreateRecipeBook(config).Learn(recipe);
            progress.Reroll();

            CollectionAssert.DoesNotContain(progress.ActivitiesIn(fields).ToList(), fight);
        }

        [Test]
        public void AHeroOrBuildingFight_LeavesThePoolOnceItsUnlockIsOwned()
        {
            var hero = ScriptableObject.CreateInstance<UnitDefinition>();
            hero.name = "Hero";
            var heroFight = Activity("HeroFight", fields);
            heroFight.unlock = UnlockKind.Hero;
            heroFight.hero = hero;
            var buildingFight = Activity("BuildingFight", fields);
            buildingFight.unlock = UnlockKind.Building;
            buildingFight.building = Building.Tavern;
            fields.sideActivities = new[] { heroFight, buildingFight };
            var progress = meta.CreateWorld(world, new FakeRandom(0.99f));
            CollectionAssert.IsSubsetOf(fields.sideActivities, progress.ActivitiesIn(fields).ToList());

            meta.Data.heroes.Add(hero.name);
            meta.CreateBuildings().Unlock(Building.Tavern);
            progress.Reroll();

            CollectionAssert.AreEqual(new[] { progress.NextStory }, progress.ActivitiesIn(fields).ToList());
        }

        [Test]
        public void SideActivities_RespectAvailableAfterAndTheBossRule()
        {
            var progress = meta.CreateWorld(world, new FakeRandom(0.99f));
            for (int i = 0; i < 20; i++)
            {
                progress.Reroll();
                var drawn = progress.ActivitiesIn(fields).ToList();
                CollectionAssert.DoesNotContain(drawn, fields.sideActivities[3]);
                CollectionAssert.DoesNotContain(drawn, fields.sideActivities[4]);
            }
        }

        [Test]
        public void ABeatenBoss_CanReturnAsASideActivity()
        {
            var progress = meta.CreateWorld(world, new FakeRandom(0.99f));
            foreach (var mission in story.Take(4))
                progress.Win(mission);

            Assert.IsTrue(progress.IsBossBeaten(fields));
            var drawable = Enumerable.Range(0, 30).SelectMany(_ => { progress.Reroll(); return progress.ActivitiesIn(fields); }).Distinct().ToList();
            CollectionAssert.Contains(drawable, fields.sideActivities[4]);
            CollectionAssert.Contains(drawable, fields.sideActivities[3]);
        }

        [Test]
        public void SideActivities_NeverRepeatOnTheMap()
        {
            var progress = Create(0.99f);
            progress.Win(story[0]);
            progress.Win(story[1]);

            var all = progress.Lands.SelectMany(progress.ActivitiesIn).ToList();

            Assert.AreEqual(all.Count, all.Distinct().Count());
        }

        [Test]
        public void Winning_RerollsTheSideActivities()
        {
            var progress = Create(0.99f, 0f, 0f, 0.99f, 0.99f, 0.99f);
            var before = progress.ActivitiesIn(fields).ToList();

            progress.Win(fields.sideActivities[0]);

            CollectionAssert.AreNotEqual(before, progress.ActivitiesIn(fields));
        }

        [Test]
        public void ThreatRating_FollowsThePartyStrength()
        {
            float strength = 1f;
            var progress = meta.CreateWorld(world, new FakeRandom(0f), () => strength);
            var activity = Activity("A", fields, threat: 5);
            Assert.AreEqual(ThreatRating.Madness, progress.Rate(activity));

            strength = 5f;
            Assert.AreEqual(ThreatRating.Even, progress.Rate(activity));
        }

        [Test]
        public void ThreatRating_FollowsTheThresholds()
        {
            var progress = Create();
            var activity = Activity("A", fields, threat: 5);

            Assert.AreEqual(ThreatRating.Easy, progress.Rate(activity, 7f));
            Assert.AreEqual(ThreatRating.Even, progress.Rate(activity, 4f));
            Assert.AreEqual(ThreatRating.Even, progress.Rate(activity, 6f));
            Assert.AreEqual(ThreatRating.Dangerous, progress.Rate(activity, 3f));
            Assert.AreEqual(ThreatRating.Madness, progress.Rate(activity, 1f));
        }

        [Test]
        public void Daring_AppliesOnlyAtDangerousOrMadness()
        {
            var progress = Create();

            Assert.AreEqual(1f, progress.DaringMultiplier(ThreatRating.Even));
            Assert.AreEqual(1.5f, progress.DaringMultiplier(ThreatRating.Dangerous));
            Assert.AreEqual(1.5f, progress.DaringMultiplier(ThreatRating.Madness));
        }

        [Test]
        public void ProgressAndSideActivities_AreSavedAndRestored()
        {
            var progress = Create(0.99f);
            progress.Win(story[0]);
            progress.Win(story[1]);
            var shown = progress.Lands.ToDictionary(l => l, l => progress.ActivitiesIn(l).ToList());

            var reloaded = new MetaProgression(meta.Config, store).CreateWorld(world, new FakeRandom(0f));

            Assert.AreEqual(2, reloaded.StoryWon);
            foreach (var land in progress.Lands)
                CollectionAssert.AreEqual(shown[land], reloaded.ActivitiesIn(land));
        }

        [Test]
        public void SavedSideActivitiesThatNoLongerExist_AreDrawnAgain()
        {
            var progress = Create(0.99f);
            meta.Data.world.offers[0].activities.Add("Removed");
            store.Save(meta.Data);

            var reloaded = new MetaProgression(meta.Config, store).CreateWorld(world, new FakeRandom(0f));

            Assert.IsTrue(reloaded.ActivitiesIn(fields).All(a => a != null));
            Assert.AreEqual(2, reloaded.ActivitiesIn(fields).Count);
        }

        [Test]
        public void ChosenActivity_IsSavedAndRestored()
        {
            var progress = Create(0.99f);

            Assert.IsTrue(progress.Choose(story[0]));

            var reloaded = new MetaProgression(meta.Config, store).CreateWorld(world, new FakeRandom(0f));
            Assert.AreSame(story[0], reloaded.Chosen);
        }

        [Test]
        public void AnActivityNotOnTheMap_CannotBeChosen()
        {
            var progress = Create();

            Assert.IsFalse(progress.Choose(story[2]));
            Assert.IsFalse(progress.Choose(marshes.sideActivities[0]));
            Assert.IsNull(progress.Chosen);
        }

        [Test]
        public void Winning_ClearsTheChoice()
        {
            var progress = Create();
            progress.Choose(story[0]);

            progress.Win(story[0]);

            Assert.IsNull(progress.Chosen);
        }

        [Test]
        public void ClearingTheChoice_IsSaved()
        {
            var progress = Create();
            progress.Choose(story[0]);

            progress.ClearChoice();

            var reloaded = new MetaProgression(meta.Config, store).CreateWorld(world, new FakeRandom(0f));
            Assert.IsNull(reloaded.Chosen);
        }

        [Test]
        public void ASavedChoiceNoLongerOnTheMap_IsDropped()
        {
            Create();
            meta.Data.world.chosen = "Removed";
            store.Save(meta.Data);

            var reloaded = new MetaProgression(meta.Config, store).CreateWorld(world, new FakeRandom(0f));

            Assert.IsNull(reloaded.Chosen);
        }

        [Test]
        public void AFightChosenAnywhere_IsKeptAfterReloadEvenOffTheMap()
        {
            var progress = Create(0f);
            var mountainFight = mountain.sideActivities[0];

            progress.ChooseAnywhere(mountainFight);

            var reloaded = new MetaProgression(meta.Config, store).CreateWorld(world, new FakeRandom(0f));
            Assert.AreSame(mountainFight, reloaded.Chosen);
        }

        [Test]
        public void ATestFight_StaysChosenAfterALoadButIsNeverOnTheMap()
        {
            var testFight = Activity("Test", fields);
            world.testFights = new[] { testFight };
            var progress = Create(0.99f);

            progress.ChooseAnywhere(testFight);

            CollectionAssert.DoesNotContain(progress.ActivitiesIn(fields), testFight);
            var reloaded = new MetaProgression(meta.Config, store).CreateWorld(world, new FakeRandom(0f));
            Assert.AreSame(testFight, reloaded.Chosen);
        }

        [Test]
        public void WinningALaterStoryMissionChosenAnywhere_DoesNotAdvanceTheStory()
        {
            var progress = Create(0f);

            progress.ChooseAnywhere(story[3]);
            progress.Win(story[3]);

            Assert.AreEqual(0, progress.StoryWon);
            Assert.IsNull(progress.Chosen);
        }

        [Test]
        public void ChoosingOnTheMapAfterAFightChosenAnywhere_DropsTheOffMapFlag()
        {
            var progress = Create(0f);
            progress.ChooseAnywhere(mountain.sideActivities[0]);

            Assert.IsTrue(progress.Choose(story[0]));

            Assert.IsFalse(meta.Data.world.chosenOffMap);
        }
    }
}
