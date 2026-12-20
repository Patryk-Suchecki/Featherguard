using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Featherguard.UI
{
    public class FogCurtain : MonoBehaviour
    {
        const int SortingOrder = 900;
        const float LongestStep = 0.05f;

        static readonly Color FogColor = new(0.1f, 0.115f, 0.17f);

        Image fog;
        Coroutine fade;

        public static FogCurtain Create(bool covering)
        {
            var root = ScreenCanvas.Create("FogCurtain");
            root.GetComponent<Canvas>().sortingOrder = SortingOrder;
            var curtain = root.gameObject.AddComponent<FogCurtain>();
            curtain.fog = Ui.Image(Ui.Stretch("Fog", root), FogColor, raycast: true);
            curtain.Set(covering ? 1f : 0f);
            return curtain;
        }

        public void Cover(float duration, Action covered = null) => FadeTo(1f, duration, covered);

        public void Clear(float duration) => FadeTo(0f, duration, () => Destroy(gameObject));

        void FadeTo(float alpha, float duration, Action done)
        {
            if (fade != null) StopCoroutine(fade);
            fade = StartCoroutine(Fade(alpha, duration, done));
        }

        IEnumerator Fade(float target, float duration, Action done)
        {
            float start = fog.color.a;
            for (float t = 0f; t < 1f; t += Mathf.Min(Time.unscaledDeltaTime, LongestStep) / duration)
            {
                Set(Mathf.Lerp(start, target, Mathf.SmoothStep(0f, 1f, t)));
                yield return null;
            }
            Set(target);
            fade = null;
            done?.Invoke();
        }

        void Set(float alpha)
        {
            var color = FogColor;
            color.a = alpha;
            fog.color = color;
            fog.raycastTarget = alpha > 0f;
        }
    }
}
