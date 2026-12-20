using Featherguard.Meta;
using UnityEngine;

namespace Featherguard.Game
{
    public class BattleBackdrop : MonoBehaviour
    {
        [Tooltip("The land whose battles are fought here.")]
        [SerializeField] LandDefinition land;
        [SerializeField] Material sky;
        [SerializeField] Color fogColor = Color.grey;
        [SerializeField, Min(0f)] float fogStart = 18f;
        [SerializeField, Min(0f)] float fogEnd = 125f;

        public LandDefinition Land => land;

        public void Show(Camera camera)
        {
            RenderSettings.skybox = sky;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogStartDistance = fogStart;
            RenderSettings.fogEndDistance = fogEnd;
            camera.clearFlags = CameraClearFlags.Skybox;
        }
    }
}
