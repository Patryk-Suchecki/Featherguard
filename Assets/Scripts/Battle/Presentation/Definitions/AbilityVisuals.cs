using Featherguard.Core;
using Featherguard.Feedback;
using UnityEngine;

namespace Featherguard.Battle.Presentation
{
    [CreateAssetMenu(menuName = "Featherguard/Ability Visuals")]
    public class AbilityVisuals : ScriptableObject, IVisualsFor<AbilityDefinition>
    {
        [Tooltip("The ability these visuals belong to.")]
        public AbilityDefinition ability;
        [Tooltip("Animator state the actor plays.")]
        public string animationState = "Attack";
        [Tooltip("Stronger hitstop, shake and knockback.")]
        public bool heavy;
        [Tooltip("Seconds the game freezes when the hit lands. 0: as long as the weight of the hit asks for.")]
        [Min(0f)] public float hitstop;
        [Tooltip("Draws a trail behind the weapon while the actor swings it.")]
        public bool bladeTrail;
        public Color fxColor = Color.white;
        public SfxId castSound;
        public SfxId impactSound;
        [SerializeReference, SubclassSelector] public AbilityDelivery delivery = new InstantDelivery();
        [Tooltip("Optional effect drawn on the target when a hit lands.")]
        [SerializeReference, SubclassSelector] public ImpactEffect impactEffect;
        [Tooltip("Optional effect drawn on the actor when it casts; only instant abilities play it.")]
        [SerializeReference, SubclassSelector] public ImpactEffect castEffect;
        [Tooltip("How the player times this ability. Empty: the attack ring.")]
        [SerializeReference, SubclassSelector] public TimingGesture gesture;

        public AbilityDefinition Definition => ability;
    }
}
