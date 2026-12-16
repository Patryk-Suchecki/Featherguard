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
        [Tooltip("Heroes who have joined, in the order of their seats at the campfire.")]
        public UnitDefinition[] heroes;
        [Tooltip("Fixed seats at the campfire; seats without a hero stay empty until one joins.")]
        [Min(3)] public int campSeats = 12;
        [Tooltip("Lands, story order and side activities of the world map.")]
        public WorldDefinition world;
        public BattleRules rules;
        public MetaConfig meta;
        [Tooltip("Every material, and how fights reward them.")]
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
        [Tooltip("Template for unit materials: toon bands, shadow colour and outline. Each unit keeps its own texture and colour.")]
        public Material toonMaterial;
        public AudioClip[] sounds;
        public UiSprites ui;
        public FeedbackTuning feedback = new();
    }
}
