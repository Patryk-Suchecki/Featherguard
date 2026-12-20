using UnityEngine;

namespace Featherguard.Battle.Presentation
{
    public interface ITimingInput
    {
        float FrameTime { get; }
        Vector2 Pointer { get; }
        GestureSample Sample();
    }
}
