using UnityEngine;

namespace Featherguard.Core
{
    public static class GameClock
    {
        static bool paused;
        static float speed = 1f;

        public static bool Paused
        {
            get => paused;
            set
            {
                paused = value;
                Time.timeScale = Scale;
            }
        }

        public static float Speed
        {
            get => speed;
            set
            {
                speed = value;
                Time.timeScale = Scale;
            }
        }

        public static float Scale => paused ? 0f : speed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Reset()
        {
            paused = false;
            speed = 1f;
        }
    }
}
