using Featherguard.Core;
using Featherguard.Meta;
using UnityEngine.SceneManagement;

namespace Featherguard.Game
{
    public static class SceneTravel
    {
        public const float FlightTime = 0.7f;
        public const float CoverTime = 0.55f;
        public const float ClearTime = 0.6f;

        static bool travelling;
        static LandDefinition origin;

        public static void Load(string scene, LandDefinition from = null)
        {
            travelling = true;
            origin = from;
            GameClock.Paused = false;
            SceneManager.LoadScene(scene);
        }

        public static bool Arrive() => Arrive(out _);

        public static bool Arrive(out LandDefinition from)
        {
            bool arriving = travelling;
            from = origin;
            travelling = false;
            origin = null;
            return arriving;
        }
    }
}
