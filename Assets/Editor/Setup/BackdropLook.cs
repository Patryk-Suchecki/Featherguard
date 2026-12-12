using UnityEngine;

namespace Featherguard.EditorTools
{
    public sealed class BackdropLook
    {
        public Color Horizon { get; set; }
        public Color SkyTop { get; set; }
        public Color Fog { get; set; }
        public Color SunDisc { get; set; }
        public Color Haze { get; set; }
        public float LightIntensity { get; set; }
        public float Saturation { get; set; }
        public float Contrast { get; set; }
        public float Exposure { get; set; }
    }
}
