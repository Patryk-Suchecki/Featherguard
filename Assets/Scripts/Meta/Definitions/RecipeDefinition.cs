using System;
using Featherguard.Battle;
using UnityEngine;
using UnityEngine.Serialization;

namespace Featherguard.Meta
{
    [Serializable]
    public class Ingredient
    {
        public MaterialDefinition material;
        [Min(1)] public int amount = 1;
    }

    [CreateAssetMenu(menuName = "Featherguard/Recipe")]
    public class RecipeDefinition : ScriptableObject
    {
        [Tooltip("What it makes: a potion or a piece of equipment.")]
        [FormerlySerializedAs("potion")] public ItemDefinition product;
        public Ingredient[] ingredients = new Ingredient[0];
        [Tooltip("Known without its schematic.")]
        public bool knownFromStart;
    }
}
