using System;
using System.Collections;
using System.Linq;
using UnityEngine;

namespace Featherguard.Battle.Presentation
{
    [RequireComponent(typeof(Animator))]
    public class UnitAnimator : MonoBehaviour
    {
        const string HipsBone = "hips";
        const float StandingSway = 0.05f;

        Animator animator;
        Transform hips;
        float standingHips;

        bool struck;
        float swingEnds;
        Action cut;

        public float Rise => hips != null ? Mathf.Max(0f, HipsHeight - standingHips - StandingSway) : 0f;

        float HipsHeight => transform.parent.InverseTransformPoint(hips.position).y;

        void Awake()
        {
            animator = GetComponent<Animator>();
            hips = GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == HipsBone);
            if (hips != null) standingHips = HipsHeight;
        }

        public void Play(string state, float fade = 0.06f) => animator.CrossFadeInFixedTime(state, fade);

        public void OnHitFrame() => struck = true;

        public void OnCutFrame() => cut?.Invoke();

        public float ClipLength(string state)
        {
            var clip = Clip(state);
            return clip != null ? clip.length : 0.8f;
        }

        public float HitTime(string state)
        {
            var hit = Clip(state)?.events.FirstOrDefault(e => e.functionName == nameof(OnHitFrame));
            return hit?.time ?? 0f;
        }

        AnimationClip Clip(string state) => animator.runtimeAnimatorController.animationClips.FirstOrDefault(c => c.name == state);

        public void Swing(string state, Action onCut = null)
        {
            cut = onCut;
            struck = false;
            swingEnds = Time.time + ClipLength(state) + 0.2f;
            Play(state);
        }

        public IEnumerator UntilHitFrame()
        {
            while (!struck && Time.time < swingEnds)
                yield return null;
        }

        public IEnumerator SwingUntilBeforeHit(string state, float lead, Action onCut = null)
        {
            Swing(state, onCut);
            float stop = Time.time + HitTime(state) - lead;
            while (!struck && Time.time < stop)
                yield return null;
        }
    }
}
