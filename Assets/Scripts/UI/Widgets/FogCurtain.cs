using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Featherguard.UI
{
    public class FogCurtain : MonoBehaviour
    {
        const int SortingOrder = 900;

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

        public void Cover(float duration) => FadeTo(1f, duration);

        public void Clear(float duration) => FadeTo(0f, duration);

        void FadeTo(float alpha, float duration)
        {
            if (fade != null) StopCoroutine(fade);
            fade = StartCoroutine(Fade(alpha, duration));
        }

        IEnumerator Fade(float target, float duration)
        {
            float start = fog.color.a;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / duration)
            {
                Set(Mathf.Lerp(start, target, Mathf.SmoothStep(0f, 1f, t)));
                yield return null;
            }
            Set(target);
            fade = null;
            if (target <= 0f) Destroy(gameObject);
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
