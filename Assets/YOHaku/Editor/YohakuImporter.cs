using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

public class YohakuImporter : AssetPostprocessor
{
    private const bool Humanoid = false;
    private const string Root = "Assets/YOHaku";

    private void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(Root)) return;
        var model = (ModelImporter)assetImporter;
        model.importCameras = false;
        model.importLights = false;
        bool listener = assetPath.Contains("Listener");
        model.generateSecondaryUV = !listener;
        model.animationType = listener
            ? (Humanoid ? ModelImporterAnimationType.Human : ModelImporterAnimationType.Generic)
            : ModelImporterAnimationType.None;
    }

    private void OnPreprocessAnimation()
    {
        if (!assetPath.StartsWith(Root) || !assetPath.Contains("Listener")) return;
        var model = (ModelImporter)assetImporter;
        var clips = model.defaultClipAnimations;
        foreach (var clip in clips)
        {
            clip.name = clip.takeName.Split('|').Last();
            clip.loopTime = clip.name != "Lunge" && clip.name != "StandOver";
        }
        model.clipAnimations = clips;
    }

    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Root)) return;
        var texture = (TextureImporter)assetImporter;
        if (assetPath.EndsWith("_Normal.png")) texture.textureType = TextureImporterType.NormalMap;
        if (assetPath.EndsWith("_MetallicSmoothness.png")) texture.sRGBTexture = false;
        texture.maxTextureSize = assetPath.Contains("Listener") ? 2048 : 1024;
        var ios = texture.GetPlatformTextureSettings("iPhone");
        ios.overridden = true;
        ios.maxTextureSize = texture.maxTextureSize;
        ios.format = TextureImporterFormat.ASTC_6x6;
        texture.SetPlatformTextureSettings(ios);
    }

    private static Texture2D LoadTexture(string directory, string name) =>
        AssetDatabase.LoadAssetAtPath<Texture2D>($"{directory}/Textures/{name}.png");

    private static Material CreateMaterial(string directory, string name)
    {
        string path = $"{directory}/Materials/{name}.mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;
        Directory.CreateDirectory($"{directory}/Materials");
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var material = new Material(shader);
        var baseMap = LoadTexture(directory, name + "_BaseColor");
        if (baseMap != null)
        {
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", baseMap);
            else material.SetTexture("_MainTex", baseMap);
        }
        var normal = LoadTexture(directory, name + "_Normal");
        if (normal != null && material.HasProperty("_BumpMap"))
        {
            material.SetTexture("_BumpMap", normal);
            material.EnableKeyword("_NORMALMAP");
        }
        var metallic = LoadTexture(directory, name + "_MetallicSmoothness");
        if (metallic != null && material.HasProperty("_MetallicGlossMap"))
        {
            material.SetTexture("_MetallicGlossMap", metallic);
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
            material.SetFloat("_Smoothness", 1f);
        }
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static void Remap(GameObject instance, string directory)
    {
        foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
            renderer.sharedMaterials = renderer.sharedMaterials.Select(m => m ? CreateMaterial(directory, m.name.Split('.')[0]) : null).ToArray();
    }

    [MenuItem("YOHaku/Build Station Prefab")]
    private static void BuildStation()
    {
        const string directory = Root + "/Station";
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(directory + "/YOHaku_Station_Blockout.fbx");
        if (model == null) throw new FileNotFoundException("Station FBX has not been generated yet.");
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
        instance.name = "YOHaku_Station";
        foreach (var transform in instance.GetComponentsInChildren<Transform>(true).ToArray())
        {
            string name = transform.name;
            if (name.StartsWith("COL_"))
            {
                if (transform.GetComponent<Collider>() == null) transform.gameObject.AddComponent<BoxCollider>();
                var renderer = transform.GetComponent<MeshRenderer>();
                if (renderer != null) Object.DestroyImmediate(renderer);
                var filter = transform.GetComponent<MeshFilter>();
                if (filter != null) Object.DestroyImmediate(filter);
            }
            else if (name == "Ground_Snow" && transform.GetComponent<Collider>() == null)
                transform.gameObject.AddComponent<MeshCollider>();
        }
        Remap(instance, directory);
        PrefabUtility.SaveAsPrefabAsset(instance, directory + "/YOHaku_Station.prefab");
        Object.DestroyImmediate(instance);
    }

    [MenuItem("YOHaku/Build Listener Prefab")]
    private static void BuildListener()
    {
        const string directory = Root + "/Listener";
        string modelPath = directory + "/YOHaku_Listener.fbx";
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        if (model == null) throw new FileNotFoundException("Listener FBX has not been generated yet.");
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
        instance.name = "YOHaku_Listener";
        Remap(instance, directory);
        var animator = instance.GetComponent<Animator>();
        if (animator == null) animator = instance.AddComponent<Animator>();
        animator.applyRootMotion = false;
        PrefabUtility.SaveAsPrefabAsset(instance, directory + "/YOHaku_Listener.prefab");
        Object.DestroyImmediate(instance);
    }
}
