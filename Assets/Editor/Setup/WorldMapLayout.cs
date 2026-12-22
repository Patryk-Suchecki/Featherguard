using System;

namespace Featherguard.EditorTools
{
    [Serializable]
    public sealed class WorldMapLayout
    {
        public CameraPlacement camera;
        public ModelPlacement[] models;
        public LandPlacement[] lands;
        public StrongholdPlacement stronghold;
        public LightPlacement[] lights;
        public EffectPlacement[] effects;
    }

    [Serializable]
    public sealed class LandPlacement
    {
        public string land;
        public string terrain;
        public float[] label;
        public float[] pointer;
    }

    [Serializable]
    public sealed class StrongholdPlacement
    {
        public string terrain;
        public float[] label;
    }
}
