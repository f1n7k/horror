using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;
using Yohaku;

public sealed class YohakuImporter : AssetPostprocessor
{
    private const string Root = "Assets/YOHaku";
    private const string SourceRoot = "models_claudeSonnet5-5";

    private void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(Root + "/", StringComparison.Ordinal)) return;
        var importer = (ModelImporter)assetImporter;
        importer.importCameras = false;
        importer.importLights = false;
        bool listener = assetPath.Contains("/Listener/");
        importer.generateSecondaryUV = !listener;
        importer.animationType = listener ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
        if (listener)
        {
            importer.importAnimation = true;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        }
    }

    private void OnPreprocessAnimation()
    {
        if (!assetPath.StartsWith(Root + "/", StringComparison.Ordinal) || !assetPath.Contains("/Listener/")) return;
        var importer = (ModelImporter)assetImporter;
        var clips = importer.defaultClipAnimations;
        foreach (var clip in clips)
        {
            string[] parts = clip.takeName.Split('|');
            clip.name = parts[parts.Length - 1];
            clip.loopTime = clip.name != "Lunge" && clip.name != "StandOver";
        }
        importer.clipAnimations = clips;
    }

    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Root + "/", StringComparison.Ordinal)) return;
        var importer = (TextureImporter)assetImporter;
        if (assetPath.EndsWith("_Normal.png", StringComparison.OrdinalIgnoreCase))
            importer.textureType = TextureImporterType.NormalMap;
        if (assetPath.EndsWith("_MetallicSmoothness.png", StringComparison.OrdinalIgnoreCase))
            importer.sRGBTexture = false;

        importer.maxTextureSize = assetPath.Contains("/Listener/") ? 2048 : 1024;
        var ios = importer.GetPlatformTextureSettings("iPhone");
        ios.overridden = true;
        ios.maxTextureSize = importer.maxTextureSize;
        ios.format = TextureImporterFormat.ASTC_6x6;
        importer.SetPlatformTextureSettings(ios);
    }

    [MenuItem("YOHaku/1. Import Claude Models And Textures")]
    public static void ImportClaudeModels()
    {
        CopyModelSet("Station", "YOHaku_Station_Blockout.fbx");
        CopyModelSet("Listener", "YOHaku_Listener.fbx");
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        Debug.Log("YŌHAKU: Claude FBX models and texture sets copied into Assets/YOHaku.");
    }

    private static void CopyModelSet(string name, string modelFile)
    {
        string source = Path.Combine(SourceRoot, name);
        string destination = Root + "/" + name;
        string sourceModel = Path.Combine(source, modelFile);
        if (!File.Exists(sourceModel))
            throw new FileNotFoundException("Missing generated model: " + sourceModel);

        Directory.CreateDirectory(destination);
        File.Copy(sourceModel, destination + "/" + modelFile, true);

        string sourceTextures = Path.Combine(source, "Textures");
        if (!Directory.Exists(sourceTextures))
            throw new DirectoryNotFoundException("Missing texture folder: " + sourceTextures);

        string destinationTextures = destination + "/Textures";
        Directory.CreateDirectory(destinationTextures);
        foreach (string sourceFile in Directory.GetFiles(sourceTextures, "*", SearchOption.AllDirectories))
        {
            string relativePath = sourceFile.Substring(sourceTextures.Length)
                .TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string destinationFile = Path.Combine(destinationTextures, relativePath);
            string destinationFolder = Path.GetDirectoryName(destinationFile);
            if (!string.IsNullOrEmpty(destinationFolder)) Directory.CreateDirectory(destinationFolder);
            File.Copy(sourceFile, destinationFile, true);
        }
    }

    private static Texture2D LoadTexture(string directory, string name) =>
        AssetDatabase.LoadAssetAtPath<Texture2D>($"{directory}/Textures/{name}.png");

    private static Material CreateMaterial(string directory, string name)
    {
        string materialPath = $"{directory}/Materials/{name}.mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (existing != null) return existing;

        Directory.CreateDirectory($"{directory}/Materials");
        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        if (shader == null) throw new InvalidOperationException("No compatible Lit shader found.");

        var material = new Material(shader) { name = name };
        var baseMap = LoadTexture(directory, name + "_BaseColor");
        var normal = LoadTexture(directory, name + "_Normal");
        var metallic = LoadTexture(directory, name + "_MetallicSmoothness");

        if (baseMap != null)
        {
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", baseMap);
            else material.SetTexture("_MainTex", baseMap);
        }
        if (normal != null && material.HasProperty("_BumpMap"))
        {
            material.SetTexture("_BumpMap", normal);
            material.EnableKeyword("_NORMALMAP");
        }
        if (metallic != null && material.HasProperty("_MetallicGlossMap"))
        {
            material.SetTexture("_MetallicGlossMap", metallic);
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
            material.SetFloat("_Metallic", 1f);
            material.SetFloat("_Smoothness", 1f);
        }

        Color? tint = name switch
        {
            "LampCool" => new Color(.59f, .88f, 1f),
            "LampRed" => new Color(1f, .16f, .1f),
            "LampAmber" => new Color(1f, .65f, .24f),
            "ListenerEye" => new Color(.55f, .53f, .5f),
            "ListenerPupil" => new Color(.03f, .02f, .02f),
            "ListenerTeeth" => new Color(.6f, .55f, .42f),
            _ => null
        };
        if (tint.HasValue && material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", tint.Value);

        if (name.StartsWith("Lamp", StringComparison.Ordinal) || name == "Screen")
        {
            material.EnableKeyword("_EMISSION");
            if (name == "Screen" && baseMap != null) material.SetTexture("_EmissionMap", baseMap);
            Color glow = tint ?? Color.white;
            if (material.HasProperty("_EmissionColor")) material.SetColor("_EmissionColor", glow * (name == "Screen" ? 1.2f : 3f));
        }
        if (name == "ListenerEye" && material.HasProperty("_Smoothness"))
            material.SetFloat("_Smoothness", .92f);
        if (name == "GlassFrost" && material.HasProperty("_Surface"))
        {
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Smoothness", .85f);
            material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
        }

        AssetDatabase.CreateAsset(material, materialPath);
        return material;
    }

    private static void RemapMaterials(GameObject instance, string directory)
    {
        foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
        {
            renderer.sharedMaterials = renderer.sharedMaterials.Select(material =>
                material == null ? null : CreateMaterial(directory, material.name.Split('.')[0])).ToArray();
        }
    }

    private static void EnsureInteractionCollider(Transform target)
    {
        if (target.GetComponent<Collider>() != null ||
            target.GetComponentsInChildren<Collider>(true).Length > 0) return;

        var renderers = target.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return;

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);

        var scale = target.lossyScale;
        var collider = target.gameObject.AddComponent<BoxCollider>();
        collider.center = target.InverseTransformPoint(bounds.center);
        collider.size = new Vector3(
            bounds.size.x / Mathf.Max(Mathf.Abs(scale.x), .0001f),
            bounds.size.y / Mathf.Max(Mathf.Abs(scale.y), .0001f),
            bounds.size.z / Mathf.Max(Mathf.Abs(scale.z), .0001f));
    }

    private static void ConfigureStationInteractions(GameObject instance)
    {
        foreach (var target in instance.GetComponentsInChildren<Transform>(true))
        {
            string name = target.name;
            if (name.StartsWith("Door_", StringComparison.Ordinal))
            {
                EnsureInteractionCollider(target);
                var door = target.GetComponent<YohakuDoor>();
                if (door == null) door = target.gameObject.AddComponent<YohakuDoor>();
                var interactable = target.GetComponent<YohakuInteractable>();
                if (interactable == null) interactable = target.gameObject.AddComponent<YohakuInteractable>();
                interactable.Configure(YohakuInteractionKind.Door, "OPEN / CLOSE " + name.Replace("Door_", "").Replace("_", " "), -1, door);
            }
            else if (name.StartsWith("Interact_Lever_", StringComparison.Ordinal))
            {
                EnsureInteractionCollider(target);
                string suffix = name.Substring("Interact_Lever_".Length);
                if (!int.TryParse(suffix, out int index)) continue;
                var interactable = target.GetComponent<YohakuInteractable>();
                if (interactable == null) interactable = target.gameObject.AddComponent<YohakuInteractable>();
                interactable.Configure(YohakuInteractionKind.Breaker, "ENGAGE BREAKER " + (index + 1), index);
            }
            else if (name == "Generator_Diesel")
            {
                EnsureInteractionCollider(target);
                var interactable = target.GetComponent<YohakuInteractable>();
                if (interactable == null) interactable = target.gameObject.AddComponent<YohakuInteractable>();
                interactable.Configure(YohakuInteractionKind.Generator, "START DIESEL GENERATOR");
            }
            else if (name == "Interact_Radio")
            {
                EnsureInteractionCollider(target);
                var interactable = target.GetComponent<YohakuInteractable>();
                if (interactable == null) interactable = target.gameObject.AddComponent<YohakuInteractable>();
                interactable.Configure(YohakuInteractionKind.Radio, "SEND EMERGENCY TRANSMISSION");
            }
            else if (name.StartsWith("Interact_Battery_", StringComparison.Ordinal))
            {
                EnsureInteractionCollider(target);
                var interactable = target.GetComponent<YohakuInteractable>();
                if (interactable == null) interactable = target.gameObject.AddComponent<YohakuInteractable>();
                interactable.Configure(YohakuInteractionKind.Battery, "COLLECT FLASHLIGHT BATTERY");
            }
        }
    }

    [MenuItem("YOHaku/2. Build Station Prefab")]
    public static void BuildStation()
    {
        const string directory = Root + "/Station";
        string modelPath = directory + "/YOHaku_Station_Blockout.fbx";
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        if (model == null) throw new FileNotFoundException("Import Claude Models And Textures first: " + modelPath);

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
        instance.name = "YOHaku_Station";

        foreach (var transform in instance.GetComponentsInChildren<Transform>(true).ToArray())
        {
            string name = transform.name;
            if (name.StartsWith("COL_", StringComparison.Ordinal))
            {
                var filter = transform.GetComponent<MeshFilter>();
                var renderer = transform.GetComponent<MeshRenderer>();
                if (transform.GetComponent<Collider>() == null)
                {
                    var collider = transform.gameObject.AddComponent<BoxCollider>();
                    if (filter != null && filter.sharedMesh != null)
                    {
                        collider.center = filter.sharedMesh.bounds.center;
                        collider.size = filter.sharedMesh.bounds.size;
                    }
                    else
                    {
                        collider.center = Vector3.zero;
                        collider.size = Vector3.one * .5f;
                    }
                }
                if (renderer != null) UnityEngine.Object.DestroyImmediate(renderer);
                if (filter != null) UnityEngine.Object.DestroyImmediate(filter);
            }
            else if (name == "Ground_Snow" && transform.GetComponent<Collider>() == null)
            {
                var filter = transform.GetComponent<MeshFilter>();
                if (filter != null && filter.sharedMesh != null)
                    transform.gameObject.AddComponent<MeshCollider>();
            }

            if (name.StartsWith("LIGHT_", StringComparison.Ordinal))
            {
                var lightObject = new GameObject("RuntimeLight");
                lightObject.transform.SetParent(transform, false);
                var light = lightObject.AddComponent<Light>();
                bool red = name.Contains("_Red_");
                bool amber = name.Contains("_Amber_");
                light.type = LightType.Point;
                light.range = 7f;
                light.intensity = red ? 2.5f : 3.5f;
                light.color = red ? new Color(1f, .12f, .08f) :
                    amber ? new Color(1f, .6f, .25f) : new Color(.5f, .78f, 1f);
                light.shadows = LightShadows.None;
            }

            var lod0 = transform.Find(name + "_LOD0");
            var lod1 = transform.Find(name + "_LOD1");
            if (lod0 != null && lod1 != null && transform.GetComponent<LODGroup>() == null)
            {
                var r0 = lod0.GetComponent<Renderer>();
                var r1 = lod1.GetComponent<Renderer>();
                if (r0 != null && r1 != null)
                {
                    var group = transform.gameObject.AddComponent<LODGroup>();
                    group.SetLODs(new[] { new LOD(.12f, new[] { r0 }), new LOD(.01f, new[] { r1 }) });
                    group.RecalculateBounds();
                }
            }

            bool moving = name.StartsWith("Door_", StringComparison.Ordinal) ||
                          name.StartsWith("Interact_", StringComparison.Ordinal) ||
                          name.StartsWith("Chair_", StringComparison.Ordinal);
            bool insideMoving = transform.GetComponentsInParent<Transform>(true).Any(parent =>
                parent.name.StartsWith("Door_", StringComparison.Ordinal) ||
                parent.name.StartsWith("Interact_", StringComparison.Ordinal) ||
                parent.name.StartsWith("Chair_", StringComparison.Ordinal));
            if (!moving && !insideMoving)
                GameObjectUtility.SetStaticEditorFlags(transform.gameObject,
                    StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.OccluderStatic);
        }

        RemapMaterials(instance, directory);
        ConfigureStationInteractions(instance);
        string prefabPath = directory + "/YOHaku_Station.prefab";
        PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
        UnityEngine.Object.DestroyImmediate(instance);
        AssetDatabase.SaveAssets();
        Debug.Log("YŌHAKU: Station prefab built at " + prefabPath);
    }

    [MenuItem("YOHaku/3. Build Listener Prefab And Animator")]
    public static void BuildListener()
    {
        const string directory = Root + "/Listener";
        string modelPath = directory + "/YOHaku_Listener.fbx";
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        if (model == null) throw new FileNotFoundException("Import Claude Models And Textures first: " + modelPath);

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
        instance.name = "YOHaku_Listener";
        RemapMaterials(instance, directory);

        string controllerPath = directory + "/Listener.controller";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if (controller == null)
            controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        else
        {
            foreach (var layer in controller.layers)
                foreach (var state in layer.stateMachine.states)
                    layer.stateMachine.RemoveState(state.state);
        }

        var stateMachine = controller.layers[0].stateMachine;
        AnimationClip[] clips = AssetDatabase.LoadAllAssetsAtPath(modelPath)
            .OfType<AnimationClip>()
            .Where(clip => !clip.name.StartsWith("__", StringComparison.Ordinal))
            .OrderBy(clip => clip.name, StringComparer.Ordinal)
            .ToArray();

        foreach (var clip in clips)
        {
            var state = stateMachine.AddState(clip.name);
            state.motion = clip;
            if (clip.name == "Idle") stateMachine.defaultState = state;
        }
        if (clips.Length == 0)
            Debug.LogWarning("YŌHAKU: Listener FBX imported without animation clips. Check Model Importer settings.");

        var animator = instance.GetComponent<Animator>();
        if (animator == null) animator = instance.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;

        var lodRenderers = instance.GetComponentsInChildren<Renderer>(true)
            .OrderBy(renderer => renderer.name, StringComparer.Ordinal).ToArray();
        var lodGroup = instance.GetComponent<LODGroup>();
        if (lodGroup == null) lodGroup = instance.AddComponent<LODGroup>();
        if (lodRenderers.Length >= 2)
        {
            lodGroup.SetLODs(new[] { new LOD(.25f, new[] { lodRenderers[0] }), new LOD(.01f, lodRenderers.Skip(1).ToArray()) });
            lodGroup.RecalculateBounds();
        }

        string prefabPath = directory + "/YOHaku_Listener.prefab";
        PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
        UnityEngine.Object.DestroyImmediate(instance);
        AssetDatabase.SaveAssets();
        Debug.Log($"YŌHAKU: Listener prefab built with {clips.Length} animation clips at {prefabPath}");
    }
}
