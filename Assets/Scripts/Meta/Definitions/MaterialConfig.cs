using UnityEngine;

namespace Featherguard.Meta
{
    [CreateAssetMenu(menuName = "Featherguard/Material Config")]
    public class MaterialConfig : ScriptableObject
    {
        [Tooltip("Every material, in the order the Storage lists them.")]
        public MaterialDefinition[] materials = new MaterialDefinition[0];

        [Header("A reward slot with materials")]
        [Tooltip("How many of the material a slot holds: Common, Uncommon, Rare, Epic, Legendary.")]
        public int[] amountByRarity = { 3, 2, 1, 1, 1 };
        [Min(0f)] public float commonWeight = 70f;
        [Min(0f)] public float uncommonWeight = 25f;
        [Min(0f)] public float rareWeight = 5f;
        [Tooltip("Added to the Uncommon weight for every threat level above 1.")]
        [Min(0f)] public float uncommonPerThreat = 3f;
        [Tooltip("Added to the Rare weight for every threat level above 1.")]
        [Min(0f)] public float rarePerThreat = 1.5f;
        [Tooltip("Chance that the slot holds a universal Epic material instead of the land's own.")]
        [Range(0f, 1f)] public float epicChance = 0.02f;
        [Tooltip("Chance that the slot holds a universal Legendary material instead.")]
        [Range(0f, 1f)] public float legendaryChance = 0.003f;
    }
}
