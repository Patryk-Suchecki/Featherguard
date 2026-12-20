using UnityEngine;

namespace Featherguard.Battle.Presentation
{
    [CreateAssetMenu(menuName = "Featherguard/Battle Presentation")]
    public class BattlePresentationConfig : ScriptableObject
    {
        [Header("Visuals")]
        [Tooltip("How each ability looks and sounds; abilities without an entry use plain defaults.")]
        public AbilityVisuals[] abilities = new AbilityVisuals[0];
        [Tooltip("Model, portrait and animator of each unit.")]
        public UnitVisuals[] units = new UnitVisuals[0];
        [Tooltip("Icon and colour of each status.")]
        public StatusVisuals[] statuses = new StatusVisuals[0];

        [Header("Formation")]
        public Vector3[] heroSlots = { new(-2.3f, 0f, 0.45f), new(-3.7f, 0f, -0.55f), new(-5.0f, 0f, 0.6f) };
        [Tooltip("Places of the enemy slots in the order they fill: two in front, three behind. An enemy that takes several slots stands in the middle of them.")]
        public Vector3[] enemySlots = { new(1.2f, 0f, 2.2f), new(0.8f, 0f, -1.3f), new(4.2f, 0f, 0.6f), new(2.9f, 0f, -2f), new(4.2f, 0f, 3.3f) };
        [Tooltip("How high above its place a unit starts falling when it enters.")]
        [Min(0f)] public float spawnHeight = 8f;
        public float heroYaw = 115f;

        [Header("Hits")]
        public float lightKnockback = 0.22f;
        public float heavyKnockback = 0.4f;

        [Header("Timing")]
        public float enemyTurnDelay = 0.8f;
        public float betweenEnemyActions = 0.2f;
        public float afterAction = 0.35f;
        public float specialWindup = 0.5f;
        public float waveDelay = 0.6f;
        [Tooltip("Seconds a unit falls when it enters.")]
        [Min(0.05f)] public float dropTime = 0.45f;
        public float spawnInterval = 0.18f;
        public float summonInterval = 0.25f;
        public float afterSpawn = 0.8f;
        public float statusTickInterval = 0.35f;
        public float stunnedInterval = 0.25f;
        public float enrageHold = 0.9f;
        public float chargeHold = 1.1f;
        public float endDelay = 0.6f;
        [Tooltip("Seconds between a won battle and the rewards.")]
        [Min(0f)] public float afterVictory = 0.8f;

        [Header("Timing prompts")]
        [Tooltip("Attack gestures and the block. Off: every attack and block resolves as Miss and enemy turns don't wait.")]
        public bool timingPrompts = true;
        [Tooltip("Seconds from the ring appearing to the moment it meets the target circle.")]
        [Min(0.1f)] public float attackRingTime = 0.8f;
        [Tooltip("Seconds of slow motion before an enemy hit lands, in which a tap on the hero blocks it.")]
        [Min(0.2f)] public float blockTime = 0.6f;
        [Tooltip("How much of the swing plays during the slow motion, in seconds at normal speed.")]
        [Min(0.02f)] public float blockLead = 0.09f;
        [Tooltip("Seconds from the start of the slow motion to the perfect moment, when the ring meets its target.")]
        [Min(0.1f)] public float blockPerfectAt = 0.42f;
        [Tooltip("A tap this close to the perfect moment, in seconds, is a perfect block; any other tap in time is a good one.")]
        [Min(0f)] public float blockPerfectWindow = 0.07f;

        [Header("Selection")]
        [Tooltip("Ring under every unit by class; a hero shows it only while it can still act this turn.")]
        public Color warriorBase = new(1f, 0.82f, 0.15f, 1f);
        public Color defenderBase = new(0.3f, 0.55f, 1f, 1f);
        public Color mageBase = new(0.68f, 0.38f, 1f, 1f);
        public Color supportBase = new(0.35f, 0.9f, 0.4f, 1f);
        public Color enemyBase = new(1f, 0.25f, 0.2f, 1f);
        [Tooltip("Base for a hero without a class.")]
        public Color noClassBase = new(0.85f, 0.85f, 0.85f, 1f);
        [Tooltip("Ring under the target the dragged hero is over.")]
        public Color hoverRing = new(1f, 1f, 1f, 1f);
        [Tooltip("Tap tolerance around units as a fraction of screen height.")]
        [Range(0f, 0.3f)] public float tapTolerance = 0.12f;
        [Tooltip("How long a unit or potion is held still before its info shows, in seconds.")]
        [Range(0.1f, 2f)] public float holdToInspect = 0.45f;

        public float BlockSpeed => Mathf.Clamp(blockLead / blockTime, 0.01f, 1f);

        public Color BaseColor(UnitDefinition unit) => unit.team == Team.Enemies ? enemyBase : unit.heroClass switch
        {
            HeroClass.Warrior => warriorBase,
            HeroClass.Defender => defenderBase,
            HeroClass.Mage => mageBase,
            HeroClass.Support => supportBase,
            _ => noClassBase,
        };

        public Vector3 SlotPosition(Team team, int slot, int size = 1)
        {
            var slots = team == Team.Heroes ? heroSlots : enemySlots;
            if (slots.Length == 0) return Vector3.zero;
            var sum = Vector3.zero;
            for (int i = slot; i < slot + size; i++)
                sum += slots[Mathf.Clamp(i, 0, slots.Length - 1)];
            return sum / size;
        }
    }
}
