using UnityEngine;

namespace Featherguard.Battle
{
    public abstract class ItemDefinition : ScriptableObject
    {
        public string displayName;

        public abstract string Text { get; }
    }
}
