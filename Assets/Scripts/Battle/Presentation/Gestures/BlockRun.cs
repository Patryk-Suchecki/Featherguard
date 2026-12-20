using UnityEngine;

namespace Featherguard.Battle.Presentation
{
    public sealed class BlockRun : GestureRun
    {
        const float LabelHeight = 190f;
        const int LabelSize = 84;

        readonly float duration;
        readonly float perfectAt;
        readonly float perfectWindow;

        public BlockRun(float duration, float perfectAt, float perfectWindow)
        {
            this.duration = duration;
            this.perfectAt = Mathf.Min(perfectAt, duration);
            this.perfectWindow = perfectWindow;
        }

        public override bool AtTarget => true;

        protected override void Step(in GestureSample input)
        {
            if (input.Pressed) Finish(Mathf.Abs(Time - perfectAt) <= perfectWindow ? TimingResult.Perfect : TimingResult.Good);
            else if (Time >= duration) Finish(TimingResult.Miss);
        }

        public override void Draw(GestureSketch sketch)
        {
            sketch.Circle(Vector2.zero, RingRun.Radius, SketchTone.Target);
            sketch.Circle(Vector2.zero, RingRun.Radius * (1f + RingRun.Growth * Mathf.Clamp01(1f - Time / perfectAt)), SketchTone.Cue);
            sketch.Label(Vector2.up * LabelHeight, "BLOCK!", LabelSize, SketchTone.Guide);
        }
    }
}
