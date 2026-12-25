using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Yohaku;

public static class YohakuBootstrap
{
    private const string ScenePath = "Assets/Scenes/YOHaku_Prototype.unity";
    private const string MaterialsPath = "Assets/YOHaku/Materials";

    [MenuItem("YOHaku/Generate Prototype Scene")]
    public static void CreateScene()
    {
        Directory.CreateDirectory("Assets/Scenes");
        ImportProjectAssets();

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        ConfigureRendering();
        CreateEnvironment();
        CreatePlayer();
        CreateAudio();
        CreateLighting();

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        PlayerSettings.companyName = "f1n7k";
        PlayerSettings.productName = "YŌHAKU";
        PlayerSettings.applicationIdentifier = "com.f1n7k.yohaku";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        QualitySettings.vSyncCount = 0;
        QualitySettings.antiAliasing = 2;
        AssetDatabase.SaveAssets();
        Debug.Log("YŌHAKU prototype scene generated: " + ScenePath);
    }

    private static void ImportProjectAssets()
    {
        CopyDirectoryIfPresent("Sounds/Ambience", "Assets/Resources/Sounds/Ambience");
        CopyDirectoryIfPresent("Sounds/Player", "Assets/Resources/Sounds/Player");
        CopyDirectoryIfPresent("Sounds/Footsteps", "Assets/Resources/Sounds/Footsteps");
        CopyDirectoryIfPresent("music_Gemini", "Assets/Resources/Sounds/Music");
        CopyDirectoryIfPresent("models_claudeSonnet5-5/Station/Textures", "Assets/YOHaku/Station/Textures");
        CopyDirectoryIfPresent("models_claudeSonnet5-5/Listener/Textures", "Assets/YOHaku/Listener/Textures");
        AssetDatabase.Refresh();
    }

    private static void CopyDirectoryIfPresent(string source, string destination)
    {
        if (!Directory.Exists(source)) return;

        Directory.CreateDirectory(destination);
        foreach (string sourceFile in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
        {
            string relativePath = sourceFile.Substring(source.Length)
                .TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string destinationFile = Path.Combine(destination, relativePath);
            string destinationFolder = Path.GetDirectoryName(destinationFile);
            if (!string.IsNullOrEmpty(destinationFolder)) Directory.CreateDirectory(destinationFolder);
            File.Copy(sourceFile, destinationFile, true);
        }
    }

    private static void ConfigureRendering()
    {
        Directory.CreateDirectory("Assets/YOHaku");
        var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/YOHaku/YOHaku_Renderer.asset");
        if (renderer == null)
        {
            renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(renderer, "Assets/YOHaku/YOHaku_Renderer.asset");
        }
        var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/YOHaku/YOHaku_URP.asset");
        if (pipeline == null)
        {
            pipeline = ScriptableObject.CreateInstance<UniversalRenderPipelineAsset>();
            var serialized = new SerializedObject(pipeline);
            var renderers = serialized.FindProperty("m_RendererDataList");
            if (renderers != null)
            {
                renderers.arraySize = 1;
                renderers.GetArrayElementAtIndex(0).objectReferenceValue = renderer;
            }
            var defaultIndex = serialized.FindProperty("m_DefaultRendererIndex");
            if (defaultIndex != null) defaultIndex.intValue = 0;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(pipeline, "Assets/YOHaku/YOHaku_URP.asset");
        }
        GraphicsSettings.defaultRenderPipeline = pipeline;
        QualitySettings.renderPipeline = pipeline;
    }

    private static Material MakeMaterial(string name, Color color, float metallic = 0f, float smoothness = 0.25f, bool emission = false)
    {
        Directory.CreateDirectory(MaterialsPath);
        string path = MaterialsPath + "/" + name + ".mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        var material = new Material(shader) { name = name };
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Smoothness", smoothness);
        if (emission)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * 2.2f);
        }
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static GameObject Cube(string name, Vector3 position, Vector3 scale, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.position = position;
        go.transform.localScale = scale;
        if (material != null) go.GetComponent<Renderer>().sharedMaterial = material;
        return go;
    }

    private static void CreateEnvironment()
    {
        var snow = MakeMaterial("Snow_ColdBlue", new Color(0.39f, 0.49f, 0.57f), 0.05f, 0.18f);
        var concrete = MakeMaterial("Concrete_Cold", new Color(0.20f, 0.25f, 0.29f), 0.12f, 0.28f);
        var metal = MakeMaterial("Metal_Weathered", new Color(0.12f, 0.17f, 0.21f), 0.72f, 0.55f);
        var blue = MakeMaterial("Paint_StationBlue", new Color(0.12f, 0.25f, 0.32f), 0.35f, 0.42f);
        var warning = MakeMaterial("Warning_Amber", new Color(1f, 0.37f, 0.08f), 0.1f, 0.3f, true);

        Cube("Exterior_Snowfield_Blockout", new Vector3(0, -0.45f, -9f), new Vector3(64, 0.8f, 70), snow);
        Cube("Station_Foundation_Blockout", new Vector3(0, -0.22f, 8f), new Vector3(19f, 0.35f, 19f), concrete);
        Cube("Station_Wall_Left", new Vector3(-9.4f, 2.5f, 8f), new Vector3(0.45f, 5f, 19f), blue);
        Cube("Station_Wall_Right", new Vector3(9.4f, 2.5f, 8f), new Vector3(0.45f, 5f, 19f), blue);
        Cube("Station_Wall_Back", new Vector3(0f, 2.5f, 17.4f), new Vector3(19f, 5f, 0.45f), blue);
        Cube("Station_Front_Left", new Vector3(-6.3f, 2.5f, -1.4f), new Vector3(6.8f, 5f, 0.45f), blue);
        Cube("Station_Front_Right", new Vector3(6.3f, 2.5f, -1.4f), new Vector3(6.8f, 5f, 0.45f), blue);
        Cube("Station_Front_Lintel", new Vector3(0f, 4.55f, -1.4f), new Vector3(5.8f, 0.9f, 0.45f), blue);
        Cube("Station_Roof_Blockout", new Vector3(0f, 5.15f, 8f), new Vector3(19f, 0.35f, 19f), metal);
        Cube("Partition_Generator_Left", new Vector3(3.2f, 2.2f, 10.4f), new Vector3(0.25f, 4.4f, 13f), concrete);
        Cube("Partition_Generator_Back", new Vector3(6.2f, 2.2f, 4.1f), new Vector3(6f, 4.4f, 0.25f), concrete);
        Cube("Partition_Operations", new Vector3(-4.2f, 2.2f, 13.4f), new Vector3(9.5f, 4.4f, 0.25f), concrete);
        Cube("Door_Entrance_Opened", new Vector3(3.9f, 1.45f, -1.15f), new Vector3(2.5f, 2.9f, 0.18f), metal);
        Cube("Generator_Mass_Blockout", new Vector3(5.1f, 0.8f, 8f), new Vector3(2.3f, 1.6f, 2.2f), metal);
        Cube("Control_Desk_Blockout", new Vector3(-2.2f, 0.75f, 14.8f), new Vector3(3.2f, 1.5f, 0.8f), metal);
        Cube("Warning_Panel_Blockout", new Vector3(-7.8f, 2.3f, 4.2f), new Vector3(0.12f, 0.8f, 1.2f), warning);

        var interiorZone = new GameObject("Zone_Interior_Ambience");
        interiorZone.transform.position = new Vector3(0f, 1.6f, 8f);
        var trigger = interiorZone.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(17.5f, 3.2f, 17.5f);
        interiorZone.AddComponent<AmbienceZone>();

        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.31f, 0.40f, 0.49f);
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.012f;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.24f, 0.31f, 0.39f);
    }

    private static void CreatePlayer()
    {
        var player = new GameObject("Player");
        player.tag = "Player";
        player.transform.position = new Vector3(0f, 0.15f, -13f);
        var controller = player.AddComponent<CharacterController>();
        controller.height = 1.75f;
        controller.radius = 0.3f;
        controller.center = new Vector3(0f, 0.875f, 0f);
        controller.stepOffset = 0.3f;
        controller.slopeLimit = 45f;

        var cameraObject = new GameObject("PlayerCamera");
        cameraObject.tag = "MainCamera";
        cameraObject.transform.SetParent(player.transform, false);
        cameraObject.transform.localPosition = new Vector3(0f, 1.62f, 0f);
        var camera = cameraObject.AddComponent<Camera>();
        camera.nearClipPlane = 0.045f;
        camera.farClipPlane = 100f;
        camera.fieldOfView = 78f;
        camera.allowHDR = false;
        cameraObject.AddComponent<AudioListener>();

        var lampObject = new GameObject("Flashlight");
        lampObject.transform.SetParent(cameraObject.transform, false);
        lampObject.transform.localPosition = new Vector3(0.12f, -0.12f, 0.22f);
        var lamp = lampObject.AddComponent<Light>();
        lamp.type = LightType.Spot;
        lamp.spotAngle = 78f;
        lamp.innerSpotAngle = 48f;
        lamp.range = 23f;
        lamp.intensity = 6.5f;
        lamp.color = new Color(0.73f, 0.86f, 1f);
        lamp.shadows = LightShadows.None;

        var movement = player.AddComponent<TouchFirstPersonController>();
        var survival = player.AddComponent<ColdAndHeartbeat>();
        var serializedMovement = new SerializedObject(movement);
        serializedMovement.FindProperty("cameraRoot").objectReferenceValue = cameraObject.transform;
        serializedMovement.FindProperty("flashlight").objectReferenceValue = lamp;
        serializedMovement.ApplyModifiedPropertiesWithoutUndo();
        var serializedSurvival = new SerializedObject(survival);
        serializedSurvival.FindProperty("controller").objectReferenceValue = movement;
        serializedSurvival.FindProperty("playerCamera").objectReferenceValue = camera;
        serializedSurvival.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreateAudio()
    {
        var audio = new GameObject("AudioSystems");
        audio.AddComponent<AmbienceAudioDirector>();
        audio.AddComponent<YohakuMusicDirector>();
        var hud = new GameObject("HUD");
        hud.AddComponent<YohakuHUD>();
    }

    private static void CreateLighting()
    {
        var moon = new GameObject("Moonlight").AddComponent<Light>();
        moon.type = LightType.Directional;
        moon.color = new Color(0.48f, 0.65f, 0.84f);
        moon.intensity = 0.65f;
        moon.transform.rotation = Quaternion.Euler(32f, -28f, 0f);
        moon.shadows = LightShadows.Soft;
        AddPointLight("Airlock_ColdLamp", new Vector3(0f, 3.8f, 0.4f), new Color(0.42f, 0.72f, 1f), 7f, 8f);
        AddPointLight("Lobby_AmberLamp", new Vector3(-2f, 3.5f, 7f), new Color(1f, 0.48f, 0.19f), 5f, 7f);
        AddPointLight("Generator_RedLamp", new Vector3(5.1f, 2.6f, 8f), new Color(1f, 0.08f, 0.04f), 4f, 5f);
    }

    private static void AddPointLight(string name, Vector3 position, Color color, float intensity, float range)
    {
        var go = new GameObject(name);
        go.transform.position = position;
        var light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
        light.shadows = LightShadows.None;
    }
}
