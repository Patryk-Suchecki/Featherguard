using System;

namespace Featherguard.EditorTools
{
    [Serializable]
    public sealed class PreparationLayout
    {
        public CameraPlacement camera;
        public PreparationModel[] models;
        public LightPlacement[] lights;
        public EffectPlacement[] effects;
    }

    [Serializable]
    public sealed class PreparationModel
    {
        public string name;
        public string kit;
        public float[] position;
        public float yaw;
        public float pitch;
        public float scale = 1f;
        public bool outline = true;
    }
}
