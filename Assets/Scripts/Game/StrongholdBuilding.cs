using Featherguard.Meta;
using UnityEngine;

namespace Featherguard.Game
{
    [RequireComponent(typeof(StrongholdPlace))]
    public class StrongholdBuilding : MonoBehaviour
    {
        [SerializeField] Building building;
        [SerializeField] GameObject ruin;
        [SerializeField] GameObject[] unlockedParts;

        public Building Building => building;

        public void Show(bool unlocked)
        {
            ruin.SetActive(!unlocked);
            foreach (var part in unlockedParts)
                part.SetActive(unlocked);
        }
    }
}
