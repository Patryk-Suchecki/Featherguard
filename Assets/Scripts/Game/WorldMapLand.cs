using Featherguard.Meta;
using UnityEngine;

namespace Featherguard.Game
{
    public class WorldMapLand : MonoBehaviour
    {
        [SerializeField] LandDefinition land;
        [SerializeField] Transform labelAnchor;
        [SerializeField] Transform arenaAnchor;
        [SerializeField] GameObject lockedCover;

        public LandDefinition Land => land;
        public Transform LabelAnchor => labelAnchor != null ? labelAnchor : transform;
        public Transform ArenaAnchor => arenaAnchor != null ? arenaAnchor : transform;

        public void SetOpen(bool open)
        {
            if (lockedCover != null) lockedCover.SetActive(!open);
        }
    }
}
