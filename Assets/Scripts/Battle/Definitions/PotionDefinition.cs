using System.Linq;
using Featherguard.Core;
using UnityEngine;

namespace Featherguard.Battle
{
    public enum PotionTarget { Hero, FallenHero, AllHeroes, Enemy, AllEnemies }

    [CreateAssetMenu(menuName = "Featherguard/Potion")]
    public class PotionDefinition : ItemDefinition
    {
        [TextArea] public string description;
        public PotionTarget target;
        [SerializeReference, SubclassSelector] public PotionEffect[] effects = new PotionEffect[0];

        public override string Text => description;
        public bool TargetsEnemies => target is PotionTarget.Enemy or PotionTarget.AllEnemies;
        public bool TargetsAll => target is PotionTarget.AllHeroes or PotionTarget.AllEnemies;
        public bool TargetsFallen => target == PotionTarget.FallenHero || effects.Any(e => e != null && e.Revives);

        public string TargetText => target switch
        {
            PotionTarget.Hero => "One hero",
            PotionTarget.FallenHero => "One fallen hero",
            PotionTarget.AllHeroes => "Every hero",
            PotionTarget.Enemy => "One enemy",
            _ => "Every enemy",
        };
    }
}
