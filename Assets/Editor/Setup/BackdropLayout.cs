using System;

namespace Featherguard.EditorTools
{
    [Serializable]
    public sealed class BackdropLayout
    {
        public BackdropSun sun;
        public BackdropModel[] models;
        public EffectPlacement[] effects;
        public CameraPlacement camera;
    }

    [Serializable]
    public sealed class BackdropSun
    {
        public float[] forward;
        public float[] color;
        public float[] disc;
        public float radius;
    }

    [Serializable]
    public sealed class BackdropModel
    {
        public string name;
        public float[] position;
        public float yaw;
        public float pitch;
        public float scale = 1f;
        public bool outline = true;
        public bool shimmer;
    }
}
