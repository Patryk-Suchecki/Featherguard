using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Featherguard.Battle;
using Featherguard.Core;
using Featherguard.Meta;
using Featherguard.UI;
using UnityEngine;

namespace Featherguard.Game
{
    public sealed class ActivityFlow
    {
        readonly BattleHud hud;
        readonly WorldProgress world;
        readonly ActivityDefinition activity;
        readonly IReadOnlyList<UnitDefinition> party;
        readonly float afterVictory;
        readonly RewardTable rewards;
        readonly RewardDelivery delivery;
        readonly TalentBook talents;
        readonly IRandomSource random;

        public ActivityFlow(BattleHud hud, WorldProgress world, ActivityDefinition activity, IReadOnlyList<UnitDefinition> party, float afterVictory, RewardTable rewards, RewardDelivery delivery, TalentBook talents, IRandomSource random)
        {
            this.hud = hud;
            this.world = world;
            this.activity = activity;
            this.party = party;
            this.afterVictory = afterVictory;
            this.rewards = rewards;
            this.delivery = delivery;
            this.talents = talents;
            this.random = random;
        }

        public IEnumerator Conclude(BattleResult result)
        {
            var rating = world.Rate(activity);
            if (!result.Victory)
            {
                ActivityResultScreen.ShowDefeat(hud, activity.displayName, rating.ToString(), Retry, Abandon);
                yield break;
            }
            bool story = world.IsStoryMission(activity);
            var reward = rewards.Roll(activity, story, world.DaringMultiplier(rating), random);
            var gains = delivery.Give(reward, party);
            delivery.Unlock(activity);
            world.Win(activity);
            yield return new WaitForSeconds(afterVictory);
            ActivityResultScreen.ShowVictory(hud, new VictoryInfo
            {
                Activity = activity.displayName,
                Text = activity.HasUnlock ? ActivityText.Unlocked(activity) : $"+{reward.Exp} EXP for each hero{(world.IsDaring(rating) ? "   ·   Daring +50%" : "")}",
                Reward = reward,
                Heroes = gains,
                NewTalents = gains.Where(talents.OpensTier).Select(g => g.Hero).ToList(),
                UnlockSprite = UnlockSprite(),
                Progress = !story ? null : world.IsStoryComplete ? "The story is complete" : $"Story missions {world.StoryWon} / {world.StoryCount}",
            }, ReturnToMap);
        }

        string UnlockSprite() => activity.unlock switch
        {
            UnlockKind.None => null,
            UnlockKind.Schematic => activity.schematic.product.name,
            _ => ActivityLook.UnlockSprite,
        };

        public void Abandon()
        {
            world.ClearChoice();
            ReturnToMap();
        }

        void ReturnToMap() => Leave(() => SceneTravel.Load(GameScenes.WorldMap, activity.land));

        static void Retry() => Leave(() => SceneTravel.Load(GameScenes.Preparation));

        static void Leave(Action covered)
        {
            GameClock.Paused = true;
            FogCurtain.Create(covering: false).Cover(SceneTravel.CoverTime, covered);
        }
    }
}
