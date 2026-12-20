using UnityEngine;

namespace Featherguard.Meta
{
    [CreateAssetMenu(menuName = "Featherguard/Hero Progression Config")]
    public class HeroProgressionConfig : ScriptableObject
    {
        [Min(1)] public int maxLevel = 9;
        [Tooltip("The EXP from a level to the next one is this times the level: 100 from 1 to 2, 200 from 2 to 3.")]
        [Min(1)] public int expStep = 100;
        [Tooltip("Extra share of max health for every level above 1.")]
        [Min(0f)] public float healthPerLevel = 0.06f;
        [Tooltip("Extra share of damage for every level above 1.")]
        [Min(0f)] public float damagePerLevel = 0.06f;

        [Tooltip("The levels at which a hero picks one of two talents, one for each tier of the hero.")]
        public int[] talentLevels = { 3, 6, 9 };

        public int ExpToNext(int level) => level < maxLevel ? expStep * level : 0;
    }
}
