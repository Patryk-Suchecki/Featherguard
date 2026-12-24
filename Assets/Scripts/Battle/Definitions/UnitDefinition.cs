using System;
using Featherguard.Core;
using UnityEngine;

namespace Featherguard.Battle
{
    public enum Team { Heroes, Enemies }

    public enum HeroClass { None, Warrior, Defender, Mage, Support }

    [Serializable]
    public class EnemyAiProfile
    {
        [Tooltip("Actions in every enemy turn (Elites: 2).")]
        [Min(1)] public int actionsPerTurn = 1;
        [Tooltip("Use the special ability every N turns (0 = never). With several actions it replaces the last one.")]
        [Min(0)] public int specialEvery;
        [Tooltip("Turns the enemy waits after it enters before its first special (0 = uses it on its first turn).")]
        [Min(0)] public int firstSpecialAfter;
        [Tooltip("Allies with the same special share its wait: once one uses it, none of them does for that many turns.")]
        public bool sharedSpecial;
        [Range(0f, 1f)] public float supportChance = 0.45f;
        [Tooltip("Allies below this health fraction are healing candidates.")]
        [Range(0f, 1f)] public float healThreshold = 0.6f;
        [Range(0f, 1f)] public float healChance = 0.75f;
        [Tooltip("Extra targeting weight for wounded heroes.")]
        [Min(0f)] public float woundedWeight = 2f;
        [Tooltip("Targeting weight of a hero whom damage would wake up (1 = like anyone else).")]
        [Min(0f)] public float sleeperWeight = 0.25f;
        [Tooltip("Extra targeting weight for heroes the attack would finish.")]
        [Min(0f)] public float finishWeight = 3f;
    }

    [Serializable]
    public class BossProfile
    {
        [Tooltip("Health fraction that triggers the enrage phase (0 = never).")]
        [Range(0f, 1f)] public float enrageAt;
        [Tooltip("Extra damage while enraged (0.4 = +40%).")]
        [Min(0f)] public float enrageDamageBonus = 0.4f;
        public UnitDefinition[] enrageSummons = new UnitDefinition[0];
    }

    [CreateAssetMenu(menuName = "Featherguard/Unit")]
    public class UnitDefinition : ScriptableObject
    {
        public string displayName;
        public Team team;
        [Tooltip("The hero's class (Warrior, Defender, Mage or Support); None for enemies.")]
        public HeroClass heroClass;
        [Min(1)] public int maxHealth = 100;
        [Tooltip("Enemy slots the unit takes; a big enemy takes several neighbouring ones.")]
        [Min(1)] public int slotSize = 1;
        [Tooltip("Crit chance on top of the base one in BattleRules (0.05 = +5%).")]
        [Range(0f, 1f)] public float extraCritChance;
        public AbilityDefinition attack;
        public AbilityDefinition support;
        public AbilityDefinition special;
        [Tooltip("The talent choices of a hero, one tier for every talent level.")]
        public TalentTier[] talents = new TalentTier[0];
        [Tooltip("What the unit does on its own, for example when an ally falls. The start of a battle counts for heroes only.")]
        [SerializeReference, SubclassSelector] public ItemTrait[] traits = new ItemTrait[0];
        public EnemyAiProfile ai = new();
        public BossProfile boss = new();
    }
}
