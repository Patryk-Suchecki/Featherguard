using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Featherguard.EditorTools
{
    public sealed class EnvironmentModels
    {
        const string ToonShader = "Featherguard/Toon";
        const string LeafShader = "Featherguard/Toon Leaves";
        const float LeafCutoff = 0.45f;
        const float OpenOutlineOffset = 2f;
        const string PlainSuffix = "Plain";

        static readonly Color ToonShadow = new(0.38f, 0.38f, 0.48f);
        static readonly Quaternion ImportTurn = Quaternion.Euler(90f, 0f, 0f);

        readonly string folder;
        readonly IReadOnlyDictionary<string, string> leafTextures;
        readonly ICollection<string> openSurfaces;
        readonly float? outlineWidth;

        public EnvironmentModels(string folder, IReadOnlyDictionary<string, string> leafTextures, ICollection<string> openSurfaces, float? outlineWidth = null)
        {
            this.folder = folder;
            this.leafTextures = leafTextures;
            this.openSurfaces = openSurfaces;
            this.outlineWidth = outlineWidth;
        }

        public string Materials => $"{folder}/Materials";

        public GameObject Instance(Transform parent, string name, Quaternion rotation, float scale, bool outlined = true)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{folder}/{name}.fbx");
            if (prefab == null) throw new InvalidOperationException($"Featherguard: {folder}/{name}.fbx is missing.");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = rotation * ImportTurn;
            instance.transform.localScale = Vector3.one * scale;
            var material = ToonMaterial(prefab.GetComponentInChildren<Renderer>().sharedMaterial.name, outlined);
            foreach (var renderer in instance.GetComponentsInChildren<Renderer>())
                renderer.sharedMaterial = material;
            return instance;
        }

        Material ToonMaterial(string name, bool outlined)
        {
            string path = outlined ? $"{Materials}/{name}.mat" : $"{Materials}/{name}{PlainSuffix}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Seeder.EnsureFolder(Materials);
                material = new Material(Shader.Find(ToonShader));
                AssetDatabase.CreateAsset(material, path);
            }
            bool leaves = leafTextures.TryGetValue(name, out string leafTexture);
            string texture = leaves ? leafTexture : $"{folder}/Textures/{name}_Albedo.png";
            material.shader = Shader.Find(ToonShader);
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texture));
            material.SetColor("_BaseColor", Color.white);
            material.SetColor("_ShadowColor", ToonShadow);
            if (leaves) Leaves(material, texture);
            else OpenSurface(material, openSurfaces.Contains(name));
            if (!outlined) material.SetFloat("_OutlineWidth", 0f);
            else if (outlineWidth.HasValue) material.SetFloat("_OutlineWidth", outlineWidth.Value);
            EditorUtility.SetDirty(material);
            return material;
        }

        static void OpenSurface(Material material, bool open)
        {
            material.SetFloat("_Cull", (float)(open ? CullMode.Off : CullMode.Back));
            material.SetFloat("_OutlineDepthOffset", open ? OpenOutlineOffset : 0f);
        }

        static void Leaves(Material material, string texture)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(texture);
            if (!importer.alphaIsTransparency)
            {
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
            material.shader = Shader.Find(LeafShader);
            material.SetFloat("_Cutoff", LeafCutoff);
        }
    }
}
