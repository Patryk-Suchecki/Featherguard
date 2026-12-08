using System;

namespace Featherguard.EditorTools
{
    [Serializable]
    public sealed class WorldMapLayout
    {
        public CameraPlacement camera;
        public ModelPlacement[] models;
        public LandPlacement[] lands;
        public LightPlacement[] lights;
        public EffectPlacement[] effects;
    }

    [Serializable]
    public sealed class LandPlacement
    {
        public string land;
        public string terrain;
        public float[] label;
        public float[] activities;
    }
}
