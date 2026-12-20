using System;
using System.IO;
using UnityEngine;

namespace Featherguard.EditorTools
{
    public static class SceneLayout
    {
        public static T Load<T>(string path) where T : class =>
            File.Exists(path) ? JsonUtility.FromJson<T>(File.ReadAllText(path)) : null;

        public static Vector3 Point(float[] values) => new(values[0], values[1], values[2]);
    }

    [Serializable]
    public sealed class CameraPlacement
    {
        public float[] position;
        public float[] forward;
        public float[] up;
        public float fieldOfView;
    }

    [Serializable]
    public sealed class ModelPlacement
    {
        public string name;
        public float[] position;
        public float yaw;
        public float scale = 1f;
        public float height;
        public string place;
    }

    [Serializable]
    public sealed class LightPlacement
    {
        public string name;
        public string group;
        public float[] position;
        public float[] color;
        public float energy;
    }

    [Serializable]
    public sealed class EffectPlacement
    {
        public string name;
        public string kind;
        public string group;
        public float[] position;
        public float size = 1f;
        public float[] extent;
        public string land;
    }
}
