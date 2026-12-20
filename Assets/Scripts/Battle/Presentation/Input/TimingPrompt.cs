using System;
using System.Collections;
using Featherguard.Core;
using Featherguard.Feedback;
using UnityEngine;

namespace Featherguard.Battle.Presentation
{
    public sealed class TimingPrompt
    {
        readonly BattlePresentationConfig config;
        readonly ITimingCueView cues;
        readonly IPopupView view;
        readonly ISoundPlayer sounds;
        readonly ITimingInput input;
        readonly TimingJudge judge;

        public TimingPrompt(BattlePresentationConfig config, TimingJudge judge, ITimingCueView cues, IPopupView view, ISoundPlayer sounds, ITimingInput input)
        {
            this.config = config;
            this.judge = judge;
            this.cues = cues;
            this.view = view;
            this.sounds = sounds;
            this.input = input;
        }

        public IEnumerator Perform(TimingGesture gesture, Vector3 world, Action<TimingResult> done)
        {
            var run = (gesture ?? new RingGesture { closeTime = config.attackRingTime }).Start(judge);
            yield return Play(run, world, input.Sample);
            Announce(world, run.Result, "PERFECT!", "GOOD", SfxId.Click);
            done(run.Result);
        }

        public IEnumerator Block(Vector3 world, Func<Vector2, bool> onHero, Action<TimingResult> done)
        {
            GestureSample TapOnHero()
            {
                var sample = input.Sample();
                bool tapped = sample.Pressed && (sample.FromKey || onHero(input.Pointer));
                return new GestureSample(tapped, sample.Held, sample.Released, sample.Position, sample.FromKey);
            }

            var run = new BlockRun(config.blockTime, config.blockPerfectAt, config.blockPerfectWindow);
            GameClock.Speed = config.BlockSpeed;
            yield return Play(run, world, TapOnHero);
            GameClock.Speed = 1f;
            Announce(world, run.Result, "PERFECT BLOCK!", "BLOCK", SfxId.Block);
            done(run.Result);
        }

        IEnumerator Play(GestureRun run, Vector3 world, Func<GestureSample> read)
        {
            var sketch = new GestureSketch();
            yield return null;
            while (!run.Finished)
            {
                float frame = input.FrameTime;
                if (frame > 0f) run.Tick(frame, read());
                while (run.TryTakeCue(out var part))
                    if (!run.Finished) PlayPart(part);
                sketch.Clear(run.AtTarget ? world : null);
                run.Draw(sketch);
                cues.ShowGesture(sketch);
                yield return null;
            }
            cues.HideTimingCue();
        }

        void PlayPart(TimingResult part)
        {
            if (part != TimingResult.Miss) sounds.Play(part == TimingResult.Perfect ? SfxId.Buff : SfxId.Click);
        }

        void Announce(Vector3 world, TimingResult result, string perfect, string good, SfxId success)
        {
            if (result == TimingResult.Miss) return;
            bool isPerfect = result == TimingResult.Perfect;
            view.Popup(world, isPerfect ? perfect : good, isPerfect ? PopupKind.Crit : PopupKind.Buff);
            sounds.Play(success);
            if (isPerfect) sounds.Play(SfxId.Perfect, 1f, 0f);
        }
    }
}
