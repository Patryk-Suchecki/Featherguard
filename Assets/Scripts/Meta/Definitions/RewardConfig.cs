using UnityEngine;

namespace Featherguard.Meta
{
    [CreateAssetMenu(menuName = "Featherguard/Reward Config")]
    public class RewardConfig : ScriptableObject
    {
        [Header("Reward slots")]
        [Tooltip("How many reward slots a win fills, by activity type: Single, Waves, Puzzle, Elite, Boss.")]
        public int[] slotsByType = { 2, 3, 2, 3, 4 };
        [Tooltip("How often a slot holds gold, compared with the other weights.")]
        [Min(0f)] public float goldWeight = 47f;
        [Min(0f)] public float materialsWeight = 38f;
        [Tooltip("At most one per fight.")]
        [Min(0f)] public float expBoostWeight = 13f;
        [Tooltip("A piece of equipment, at most one per fight. Daring multiplies this weight.")]
        [Min(0f)] public float lootWeight = 2f;

        [Header("Gold in one slot")]
        [Min(0)] public int gold = 10;
        [Tooltip("Added for every threat level above 1.")]
        [Min(0)] public int goldPerThreat = 5;

        [Header("EXP for each hero who fought")]
        [Tooltip("What a side activity gives, by activity type: Single, Waves, Puzzle, Elite, Boss.")]
        public int[] expByType = { 10, 15, 10, 20, 30 };
        [Tooltip("Extra share of the EXP for every threat level above 1.")]
        [Min(0f)] public float expPerThreat = 0.2f;
        [Tooltip("A story mission gives this many times the EXP of a side activity.")]
        [Min(1f)] public float storyExp = 4f;
        [Tooltip("An EXP boost adds this many times the EXP of a side activity.")]
        [Min(0f)] public float expBoost = 2f;

        [Header("Loot")]
        [Tooltip("Weights of the loot's rarity: Common, Uncommon, Rare, Epic, Legendary.")]
        public float[] lootByRarity = { 70f, 24f, 5f, 1f, 0f };
        [Tooltip("Rarer loot than this only comes from Elite and Boss fights.")]
        public MaterialRarity rarestOrdinaryLoot = MaterialRarity.Rare;
    }
}
