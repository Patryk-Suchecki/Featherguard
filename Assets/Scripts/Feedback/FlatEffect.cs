using UnityEngine;

namespace Featherguard.Feedback
{
    public abstract class FlatEffect : MonoBehaviour
    {
        float duration;

        protected FlatMesh Shape { get; private set; }
        protected Camera View { get; private set; }
        protected float Age { get; private set; }
        protected virtual float Step => Time.deltaTime;
        protected float Progress => Mathf.Clamp01(Age / duration);

        protected static T Spawn<T>(string name, Vector3 position, float seconds, Material material, Camera view, int sortingOrder) where T : FlatEffect
        {
            var go = new GameObject(name);
            go.transform.position = position;
            var effect = go.AddComponent<T>();
            effect.duration = Mathf.Max(0.01f, seconds);
            effect.View = view;
            effect.Shape = new FlatMesh(go, material, sortingOrder);
            return effect;
        }

        protected abstract void Draw();

        protected void Redraw()
        {
            Shape.Clear();
            Draw();
            Shape.Apply();
        }

        protected static float Hold(float progress, float from, float to) => 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, progress));

        void LateUpdate()
        {
            Age += Step;
            if (Age >= duration || View == null)
            {
                Destroy(gameObject);
                return;
            }
            Redraw();
        }

        protected virtual void OnDestroy() => Shape?.Dispose();
    }
}
