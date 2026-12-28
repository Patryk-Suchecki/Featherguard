using System.Collections;
using UnityEngine;

namespace Featherguard.Battle.Presentation
{
    public static class UnitMotion
    {
        public static IEnumerator HopTo(Transform target, Vector3 destination, float duration, float height, Quaternion? facing = null)
        {
            Vector3 start = target.position;
            var from = target.rotation;
            var to = facing ?? from;
            for (float t = 0f; t < 1f; t += Time.deltaTime / duration)
            {
                float eased = Mathf.SmoothStep(0f, 1f, t);
                target.position = Vector3.Lerp(start, destination, eased) + Vector3.up * height * 4f * t * (1f - t);
                target.rotation = Quaternion.Slerp(from, to, eased);
                yield return null;
            }
            target.SetPositionAndRotation(destination, to);
        }

        public static IEnumerator DropTo(Transform target, Vector3 destination, float duration)
        {
            Vector3 start = target.position;
            for (float t = 0f; t < 1f; t += Time.deltaTime / duration)
            {
                target.position = Vector3.Lerp(start, destination, t * t);
                yield return null;
            }
            target.position = destination;
        }

        public static IEnumerator Squash(Transform target, float duration = 0.22f, float depth = 0.25f)
        {
            for (float t = 0f; t < 1f; t += Time.deltaTime / duration)
            {
                float squash = depth * Mathf.Sin(t * Mathf.PI);
                target.localScale = new Vector3(1f + squash * 0.5f, 1f - squash, 1f + squash * 0.5f);
                yield return null;
            }
            target.localScale = Vector3.one;
        }

        public static IEnumerator SinkAndDestroy(Transform target, float duration = 0.6f, float depth = 1.2f)
        {
            Vector3 start = target.position;
            for (float t = 0f; t < 1f; t += Time.deltaTime / duration)
            {
                target.position = start + Vector3.down * t * depth;
                yield return null;
            }
            Object.Destroy(target.gameObject);
        }
    }
}
