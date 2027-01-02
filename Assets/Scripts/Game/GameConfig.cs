using Featherguard.Battle;
using Featherguard.Battle.Presentation;
using Featherguard.Feedback;
using Featherguard.Meta;
using Featherguard.UI;
using UnityEngine;

namespace Featherguard.Game
{
    [CreateAssetMenu(menuName = "Featherguard/Game Config")]
    public class GameConfig : ScriptableObject
    {
        [Header("Content")]
        [Tooltip("Every hero of the game. The first ones are there from the start; the others are locked until they join.")]
        public UnitDefinition[] heroes;
        [Tooltip("How many heroes of the list have joined when a new game starts.")]
        [Min(3)] public int startingHeroes = 3;
        [Tooltip("Fixed seats at the campfire; seats without a hero stay empty until one joins.")]
        [Min(3)] public int campSeats = 12;
        [Tooltip("Lands, story order and side activities of the world map.")]
        public WorldDefinition world;
        public BattleRules rules;
        public MetaConfig meta;
        [Tooltip("The level cap, the EXP curve and what a level gives.")]
        public HeroProgressionConfig progression;
        [Tooltip("What winning a fight gives: EXP and the reward slots.")]
        public RewardConfig rewards;
        [Tooltip("Every material, and how much of them a reward slot holds.")]
        public MaterialConfig materials;
        [Tooltip("Every potion recipe, brewing and how many potions go into a battle.")]
        public PotionConfig potions;
        [Tooltip("Every weapon and artifact recipe of the Forge.")]
        public EquipmentConfig equipment;

        [Header("Presentation")]
        public BattlePresentationConfig presentation;
        public Material flashMaterial;
        public Material particleMaterial;
        public Material ringMaterial;
        [Tooltip("The clouds that cover the sky during Perun's Storm.")]
        public Material stormMaterial;
        [Tooltip("Template for unit materials: toon bands, shadow colour and outline. Each unit keeps its own texture and colour.")]
        public Material toonMaterial;
        public AudioClip[] sounds;
        public UiSprites ui;
        public FeedbackTuning feedback = new();
    }
}
