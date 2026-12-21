using System.Collections;
using System.Linq;
using UnityEngine;

namespace Featherguard.Game
{
    public enum StrongholdPlaceKind { Forge, WiseWomansHut, SacredOak, Tavern, Shop, Camp, Embark }

    public class StrongholdPlace : MonoBehaviour
    {
        const float PulseTime = 0.18f;
        const float PulseScale = 1.07f;
        const float HighlightWidth = 0.9f;

        static readonly Color HighlightColor = new(1f, 0.78f, 0.32f);
        static readonly int OutlineColor = Shader.PropertyToID("_OutlineColor");
        static readonly int OutlineWidth = Shader.PropertyToID("_OutlineWidth");

        [SerializeField] StrongholdPlaceKind kind;
        [SerializeField] string displayName;
        [SerializeField] Transform labelAnchor;

        Coroutine pulse;
        Renderer[] outlined;
        MaterialPropertyBlock block;
        bool highlighted;

        public StrongholdPlaceKind Kind => kind;
        public string DisplayName => displayName;
        public Transform LabelAnchor => labelAnchor != null ? labelAnchor : transform;

        public void SetHighlight(bool on)
        {
            if (on == highlighted) return;
            highlighted = on;
            outlined ??= GetComponentsInChildren<Renderer>(true).Where(r => r.sharedMaterial != null && r.sharedMaterial.HasProperty(OutlineWidth) && r.sharedMaterial.GetFloat(OutlineWidth) > 0f).ToArray();
            block ??= new MaterialPropertyBlock();
            foreach (var renderer in outlined)
            {
                renderer.GetPropertyBlock(block);
                if (on)
                {
                    block.SetColor(OutlineColor, HighlightColor);
                    block.SetFloat(OutlineWidth, HighlightWidth);
                    renderer.SetPropertyBlock(block);
                }
                else renderer.SetPropertyBlock(null);
            }
        }

        public void Pulse()
        {
            if (pulse != null) StopCoroutine(pulse);
            pulse = StartCoroutine(PulseRoutine());
        }

        IEnumerator PulseRoutine()
        {
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / PulseTime)
            {
                transform.localScale = Vector3.one * Mathf.Lerp(PulseScale, 1f, t);
                yield return null;
            }
            transform.localScale = Vector3.one;
        }
    }
}
