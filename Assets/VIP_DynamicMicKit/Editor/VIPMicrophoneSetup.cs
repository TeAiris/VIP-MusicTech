#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;

namespace VIP.DynamicMicKit.Editor
{
    // Editor-only asset builder. The resulting prefabs use ordinary Unity components.
    // No dependency on a particular Meta SDK assembly or a glTF importer.
    public static class VIPMicrophoneSetup
    {
        private const string Kit = "Assets/VIP_DynamicMicKit";

        [Serializable] private class MeshDocument
        {
            public int version;
            public string unit;
            public float microphoneHeight;
            public float socketY;
            public float plugTipY;
            public Part[] parts;
        }
        [Serializable] private class Part
        {
            public string name;
            public string group;
            public string material;
            public float[] vertices;
            public float[] normals;
            public float[] uv;
            public int[] triangles;
        }

        [MenuItem("Tools/VIP Microphone/1. Create Mic and Plug")]
        public static void CreateKit()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("VIP Microphone", "Exit Play mode before creating the models.", "OK");
                return;
            }
            var source = AssetDatabase.LoadAssetAtPath<TextAsset>(Kit + "/Models/MicrophoneMeshes.json");
            if (source == null)
            {
                EditorUtility.DisplayDialog("VIP Microphone", "Import the complete package into Assets/VIP_DynamicMicKit, then try again.", "OK");
                return;
            }
            MeshDocument data = JsonUtility.FromJson<MeshDocument>(source.text);
            if (data == null || data.version != 1 || data.parts == null || data.parts.Length == 0)
                throw new InvalidOperationException("The microphone mesh data is missing or unsupported.");
            Shader shader = ChooseShader();
            if (shader == null)
            {
                EditorUtility.DisplayDialog("VIP Microphone", "No supported Lit shader was found. Use a URP, Built-in, or HDRP project.", "OK");
                return;
            }
            ConfigureTextures();
            string generated = AssetDatabase.GenerateUniqueAssetPath(Kit + "/Generated");
            AssetDatabase.CreateFolder(Kit, System.IO.Path.GetFileName(generated));
            AssetDatabase.CreateFolder(generated, "Meshes");
            AssetDatabase.CreateFolder(generated, "Materials");
            var materials = MakeMaterials(generated, shader);
            var mic = new GameObject("DynamicMicrophone");
            var plug = new GameObject("XLR_FemalePlug");
            try
            {
                foreach (Part part in data.parts)
                {
                    Mesh mesh = CreateMesh(part);
                    AssetDatabase.CreateAsset(mesh, generated + "/Meshes/" + part.group + "_" + part.name + ".asset");
                    var child = new GameObject(part.name);
                    child.transform.SetParent(part.group == "Microphone" ? mic.transform : plug.transform, false);
                    child.AddComponent<MeshFilter>().sharedMesh = mesh;
                    child.AddComponent<MeshRenderer>().sharedMaterial = materials[part.material];
                }
                AddBody(mic, 0.30f);
                var bodyCollider = mic.AddComponent<CapsuleCollider>();
                bodyCollider.direction = 1;
                bodyCollider.center = new Vector3(0f, 0.066f, 0f);
                bodyCollider.radius = 0.0163f;
                bodyCollider.height = 0.132f;
                bodyCollider.isTrigger = true;
                var headCollider = mic.AddComponent<SphereCollider>();
                headCollider.center = new Vector3(0f, 0.156f, 0f);
                headCollider.radius = 0.0272f;
                headCollider.isTrigger = true;
                Marker(mic.transform, "XLRSocket", data.socketY);
                AddBody(plug, 0.045f);
                var plugCollider = plug.AddComponent<CapsuleCollider>();
                plugCollider.direction = 1;
                plugCollider.center = new Vector3(0f, -0.0045f, 0f);
                plugCollider.radius = 0.0118f;
                plugCollider.height = 0.063f;
                plugCollider.isTrigger = true;
                Marker(plug.transform, "PlugTip", data.plugTipY);

                GameObject micAsset = PrefabUtility.SaveAsPrefabAsset(mic, generated + "/DynamicMicrophone.prefab");
                GameObject plugAsset = PrefabUtility.SaveAsPrefabAsset(plug, generated + "/XLR_FemalePlug.prefab");
                if (micAsset == null || plugAsset == null)
                    throw new InvalidOperationException("Unity could not save the generated prefabs.");
                var micInstance = (GameObject)PrefabUtility.InstantiatePrefab(micAsset);
                var plugInstance = (GameObject)PrefabUtility.InstantiatePrefab(plugAsset);
                Undo.RegisterCreatedObjectUndo(micInstance, "Create VIP Microphone");
                Undo.RegisterCreatedObjectUndo(plugInstance, "Create XLR Plug");
                micInstance.transform.position = new Vector3(0f, 1.1f, 0.5f);
                plugInstance.transform.position = new Vector3(0.10f, 1.10f, 0.5f);
                Selection.objects = new UnityEngine.Object[] { micInstance, plugInstance };
                if (SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.FrameSelected();
                AssetDatabase.SaveAssets();
                Debug.Log("Created microphone and plug with materials, colliders, rigidbodies, and snap markers. Prefabs: " + generated);
                EditorUtility.DisplayDialog("Models ready", "Your microphone and plug are in the scene.\n\nTo grab one, right-click its ROOT object in the Hierarchy, then choose Interaction SDK > Add Grab Interaction.\n\nChoose Hands, fix required fields, and click Create.\n\nSee START_HERE.md in Assets/VIP_DynamicMicKit for the cable snap setup.", "OK");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(mic);
                UnityEngine.Object.DestroyImmediate(plug);
            }
        }

        private static Mesh CreateMesh(Part p)
        {
            int count = p.vertices.Length / 3;
            if (count == 0 || p.vertices.Length % 3 != 0 || p.normals.Length != count * 3 || p.uv.Length != count * 2 || p.triangles.Length % 3 != 0)
                throw new InvalidOperationException("Invalid mesh arrays: " + p.name);
            var vertices = new Vector3[count];
            var normals = new Vector3[count];
            var uv = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                vertices[i] = new Vector3(p.vertices[i * 3], p.vertices[i * 3 + 1], p.vertices[i * 3 + 2]);
                normals[i] = new Vector3(p.normals[i * 3], p.normals[i * 3 + 1], p.normals[i * 3 + 2]);
                uv[i] = new Vector2(p.uv[i * 2], p.uv[i * 2 + 1]);
            }
            foreach (int index in p.triangles)
                if (index < 0 || index >= count) throw new InvalidOperationException("Invalid triangle index: " + p.name);
            var mesh = new Mesh { name = p.name };
            if (count > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uv;
            mesh.triangles = p.triangles;
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            return mesh;
        }

        private static void AddBody(GameObject obj, float mass)
        {
            Rigidbody body = obj.AddComponent<Rigidbody>();
            body.mass = mass;
            body.useGravity = false;
            body.isKinematic = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;
        }
        private static void Marker(Transform parent, string name, float y)
        {
            var marker = new GameObject(name);
            marker.transform.SetParent(parent, false);
            marker.transform.localPosition = new Vector3(0f, y, 0f);
        }
        private static Shader ChooseShader()
        {
            var pipeline = GraphicsSettings.currentRenderPipeline;
            if (pipeline == null) return Shader.Find("Standard");
            string name = pipeline.GetType().Name;
            if (name.Contains("Universal")) return Shader.Find("Universal Render Pipeline/Lit");
            if (name.Contains("HDRender")) return Shader.Find("HDRP/Lit");
            return null;
        }
        private static void ConfigureTextures()
        {
            foreach (string filename in new[] { "Grille_Albedo.png", "Grille_Normal.png" })
            {
                var importer = AssetImporter.GetAtPath(Kit + "/Textures/" + filename) as TextureImporter;
                if (importer == null) throw new InvalidOperationException("Missing texture: " + filename);
                bool normal = filename.Contains("Normal");
                importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.sRGBTexture = !normal;
                importer.mipmapEnabled = true;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Trilinear;
                importer.anisoLevel = 4;
                importer.maxTextureSize = 512;
                importer.SaveAndReimport();
            }
        }
        private static Dictionary<string, Material> MakeMaterials(string output, Shader shader)
        {
            var result = new Dictionary<string, Material>();
            // Colors are stored in sRGB for Unity's material inspector.
            result["Body"] = MakeMaterial("Body", new Color(.21f, .23f, .25f), .30f, .60f, shader);
            result["Metal"] = MakeMaterial("Metal", new Color(.72f, .75f, .77f), .82f, .71f, shader);
            result["Grille"] = MakeMaterial("Grille", Color.white, .80f, .67f, shader);
            result["Rubber"] = MakeMaterial("Rubber", new Color(.123f, .147f, .165f), 0f, .34f, shader);
            result["Gold"] = MakeMaterial("Gold", new Color(.77f, .62f, .34f), .76f, .75f, shader);
            result["Accent"] = MakeMaterial("Accent", new Color(.17f, .52f, .54f), .42f, .66f, shader);
            var grille = result["Grille"];
            Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(Kit + "/Textures/Grille_Albedo.png");
            Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(Kit + "/Textures/Grille_Normal.png");
            foreach (string key in new[] { "_MainTex", "_BaseMap", "_BaseColorMap" })
                if (grille.HasProperty(key)) grille.SetTexture(key, albedo);
            foreach (string key in new[] { "_BumpMap", "_NormalMap" })
                if (grille.HasProperty(key)) grille.SetTexture(key, normal);
            SetFloat(grille, "_BumpScale", .65f);
            SetFloat(grille, "_NormalScale", .65f);
            grille.EnableKeyword("_NORMALMAP");
            if (shader.name == "HDRP/Lit") grille.EnableKeyword("_NORMALMAP_TANGENT_SPACE");
            foreach (var entry in result) AssetDatabase.CreateAsset(entry.Value, output + "/Materials/" + entry.Key + ".mat");
            return result;
        }
        private static Material MakeMaterial(string name, Color color, float metallic, float smoothness, Shader shader)
        {
            var material = new Material(shader) { name = name, enableInstancing = true };
            foreach (string key in new[] { "_Color", "_BaseColor" })
                if (material.HasProperty(key)) material.SetColor(key, color);
            SetFloat(material, "_Metallic", metallic);
            SetFloat(material, "_Smoothness", smoothness);
            SetFloat(material, "_Glossiness", smoothness);
            return material;
        }
        private static void SetFloat(Material material, string name, float value)
        {
            if (material.HasProperty(name)) material.SetFloat(name, value);
        }

        [MenuItem("Tools/VIP Microphone/2. Preview Selected Plug in Socket")]
        public static void PreviewConnection()
        {
            Transform socket = null, tip = null;
            Transform plug = null;
            foreach (GameObject selected in Selection.gameObjects)
            {
                if (EditorUtility.IsPersistent(selected)) continue;
                foreach (Transform child in selected.GetComponentsInChildren<Transform>(true))
                {
                    if (child.name == "XLRSocket") socket = child;
                    if (child.name == "PlugTip") { tip = child; plug = child.parent; }
                }
            }
            if (socket == null || tip == null || plug == null)
            {
                EditorUtility.DisplayDialog("Select both scene objects", "In the Hierarchy, select DynamicMicrophone and XLR_FemalePlug together, then run this command again.", "OK");
                return;
            }
            Undo.RecordObject(plug, "Preview XLR connection");
            plug.rotation = socket.rotation * Quaternion.Inverse(tip.rotation) * plug.rotation;
            plug.position += socket.position - tip.position;
            PrefabUtility.RecordPrefabInstancePropertyModifications(plug);
            Debug.Log("PlugTip aligned with XLRSocket. This is an editor preview only. Undo to separate the objects again.");
        }
    }
}
#endif
