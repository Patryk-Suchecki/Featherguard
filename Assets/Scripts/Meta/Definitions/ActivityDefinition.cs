using Featherguard.Battle;
using UnityEngine;

namespace Featherguard.Meta
{
    public enum ActivityType { SingleFight, WavesFight, PuzzleFight, EliteFight, BossFight }

    public enum UnlockKind { None, Schematic, Hero, Building }

    [CreateAssetMenu(menuName = "Featherguard/Activity")]
    public class ActivityDefinition : ScriptableObject
    {
        public string displayName;
        public ActivityType type;
        [Tooltip("The land this activity takes place in.")]
        public LandDefinition land;
        public EncounterDefinition encounter;
        [Tooltip("How hard it is, compared with the party strength to give the threat rating.")]
        [Range(1, 10)] public int threat = 1;
        [Tooltip("Side activities only: how many story missions must be won before it can be drawn.")]
        [Min(0)] public int availableAfter;
        [Tooltip("What winning it unlocks, once. A fight with an unlock gives no other reward.")]
        public UnlockKind unlock;
        [Tooltip("Schematic unlock: the recipe winning it teaches. Hidden until the fight is won.")]
        public RecipeDefinition schematic;
        [Tooltip("Hero unlock: the hero who joins.")]
        public UnitDefinition hero;
        [Tooltip("Building unlock: the Stronghold building that is rebuilt.")]
        public Building building;

        public bool HasUnlock => unlock != UnlockKind.None;
    }
}
