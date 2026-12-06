using UnityEngine;

namespace Featherguard.Meta
{
    [CreateAssetMenu(menuName = "Featherguard/Equipment Config")]
    public class EquipmentConfig : ScriptableObject
    {
        [Tooltip("Every item's recipe, in the order the Forge lists them.")]
        public RecipeDefinition[] recipes = new RecipeDefinition[0];
        [Tooltip("The most items forged at once.")]
        [Min(1)] public int maxForge = 3;
    }
}
