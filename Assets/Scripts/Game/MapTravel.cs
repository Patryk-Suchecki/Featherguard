namespace Featherguard.Game
{
    public static class MapTravel
    {
        public const float FlightTime = 0.7f;
        public const float CoverTime = 0.55f;
        public const float ClearTime = 0.6f;

        static bool travelling;

        public static void Begin() => travelling = true;

        public static bool Arrive()
        {
            bool arriving = travelling;
            travelling = false;
            return arriving;
        }
    }
}
