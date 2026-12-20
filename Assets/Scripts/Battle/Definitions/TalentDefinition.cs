using System;
using System.Linq;
using Featherguard.Core;
using UnityEngine;

namespace Featherguard.Battle
{
    [CreateAssetMenu(menuName = "Featherguard/Talent")]
    public class TalentDefinition : ScriptableObject
    {
        public string displayName;
        [TextArea] public string description;
        [Tooltip("What it changes in the hero's abilities. Several talents can change the same ability.")]
        [SerializeReference, SubclassSelector] public AbilityChange[] changes = new AbilityChange[0];
        [Tooltip("What it does on its own, like the traits of equipment.")]
        [SerializeReference, SubclassSelector] public ItemTrait[] traits = new ItemTrait[0];
    }

    [Serializable]
    public class TalentTier
    {
        [Tooltip("The player picks one of these.")]
        public TalentDefinition[] options = new TalentDefinition[0];
    }

    public enum AbilitySlot { Attack, Support, Rage }

    [Serializable]
    public abstract class AbilityChange
    {
        public AbilitySlot slot;

        public abstract void Apply(AbilityDefinition ability);
    }

    [Serializable]
    public sealed class ChangeHits : AbilityChange
    {
        [Min(1)] public int hits = 2;
        [Tooltip("Part of the normal damage every hit deals.")]
        [Min(0f)] public float hitDamage = 0.8f;

        public override void Apply(AbilityDefinition ability)
        {
            ability.hits = hits;
            ability.hitDamage = hitDamage;
        }
    }

    [Serializable]
    public sealed class HitRandomEnemies : AbilityChange
    {
        [Min(1)] public int count = 3;

        public override void Apply(AbilityDefinition ability)
        {
            ability.target = AbilityTarget.AllEnemies;
            ability.randomTargets = count;
        }
    }

    [Serializable]
    public sealed class FocusOneAlly : AbilityChange
    {
        [Tooltip("The status the ability gives to every ally.")]
        public StatusDefinition replaced;
        [Tooltip("The status one ally gets instead.")]
        public StatusDefinition status;

        public override void Apply(AbilityDefinition ability)
        {
            ability.target = AbilityTarget.Ally;
            foreach (var effect in ability.effects.OfType<ApplyStatusEffect>())
                if (effect.application.status == replaced)
                    effect.application.status = status;
        }
    }

    [Serializable]
    public sealed class AddEffects : AbilityChange
    {
        [SerializeReference, SubclassSelector] public AbilityEffect[] effects = new AbilityEffect[0];

        public override void Apply(AbilityDefinition ability) => ability.effects = ability.effects.Concat(effects).ToArray();
    }

    [Serializable]
    public sealed class ReplaceEffects : AbilityChange
    {
        [SerializeReference, SubclassSelector] public AbilityEffect[] effects = new AbilityEffect[0];
        [Tooltip("The user can no longer choose themself.")]
        public bool othersOnly;

        public override void Apply(AbilityDefinition ability)
        {
            ability.effects = effects.ToArray();
            ability.othersOnly = othersOnly;
        }
    }

    [Serializable]
    public sealed class ChangeChain : AbilityChange
    {
        [Tooltip("Added to the part of the hit each jump keeps (0.2 = 60% becomes 80%).")]
        [Range(0f, 1f)] public float extraFalloff;
        [Tooltip("Extra jumps to enemies it has already hit.")]
        [Min(0)] public int returnJumps;

        public override void Apply(AbilityDefinition ability)
        {
            foreach (var chain in ability.effects.OfType<ChainDamageEffect>())
            {
                chain.falloff = Math.Min(1f, chain.falloff + extraFalloff);
                chain.returnJumps += returnJumps;
            }
        }
    }
}
