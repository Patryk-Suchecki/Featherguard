using System;

namespace Featherguard.EditorTools
{
    [Serializable]
    public sealed class StrongholdLayout
    {
        public CameraPlacement camera;
        public float[] campfire;
        public ModelPlacement[] models;
        public SeatPlacement[] seats;
        public LightPlacement[] lights;
        public EffectPlacement[] effects;
    }

    [Serializable]
    public sealed class SeatPlacement
    {
        public float[] position;
        public float yaw;
    }
}
