using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Yohaku;

public static class YohakuEpisodeBuilder
{
    private const string ScenePath = "Assets/Scenes/YOHaku_Prototype.unity";
    private const string StationPrefabPath = "Assets/YOHaku/Station/YOHaku_Station.prefab";
    private const string ListenerPrefabPath = "Assets/YOHaku/Listener/YOHaku_Listener.prefab";

    [MenuItem("YOHaku/4. Assemble Playable Episode")]
    public static void AssemblePlayableEpisode()
    {
        AssemblePlayableEpisodeCore(true);
    }

    public static void AssemblePlayableEpisodeForBuild()
    {
        AssemblePlayableEpisodeCore(false);
    }

    private static void AssemblePlayableEpisodeCore(bool interactive)
    {
        if (interactive && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        // The gameplay scripts use the legacy key API and GUI key-event fallback.
        PlayerSettings.activeInputHandler = PlayerSettings.ActiveInputHandler.Both;

        var stationPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(StationPrefabPath);
        var listenerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ListenerPrefabPath);
        if (stationPrefab == null || listenerPrefab == null)
            throw new InvalidOperationException("Build both Claude prefabs first: YOHaku/2 and YOHaku/3.");

        if (!System.IO.File.Exists(ScenePath))
            throw new InvalidOperationException("Generate the prototype scene first: YOHaku/Generate Prototype Scene.");

        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Scene scene = SceneManager.GetActiveScene();
        RemoveOldPrototypeObjects(scene);

        var station = PrefabUtility.InstantiatePrefab(stationPrefab) as GameObject;
        if (station == null) throw new InvalidOperationException("Could not instantiate station prefab.");
        station.name = "YOHaku_Station_Runtime";
        station.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        EnsureRuntimeDoorInteractions(station);

        Transform playerSpawn = FindDeep(station.transform, "SPAWN_Player");
        Transform listenerSpawn = FindDeep(station.transform, "SPAWN_Listener");
        if (playerSpawn == null || listenerSpawn == null)
            throw new InvalidOperationException("Station FBX must contain SPAWN_Player and SPAWN_Listener markers.");

        var player = GameObject.FindWithTag("Player");
        if (player == null) player = GameObject.Find("Player");
        if (player == null) throw new InvalidOperationException("Player object was not found in the prototype scene.");

        player.transform.SetPositionAndRotation(playerSpawn.position, playerSpawn.rotation);
        var movement = player.GetComponent<TouchFirstPersonController>();
        if (movement == null) movement = player.AddComponent<TouchFirstPersonController>();
        var footsteps = player.GetComponent<YohakuFootstepAudio>();
        if (footsteps == null) footsteps = player.AddComponent<YohakuFootstepAudio>();
        var survival = player.GetComponent<ColdAndHeartbeat>();
        if (survival == null) survival = player.AddComponent<ColdAndHeartbeat>();
        var viewCamera = player.GetComponentInChildren<Camera>(true);
        if (viewCamera == null) throw new InvalidOperationException("PlayerCamera was not found under Player.");
        var flashlight = viewCamera.GetComponentInChildren<Light>(true);
        var batterySystem = player.GetComponent<YohakuFlashlightBattery>();
        if (batterySystem == null) batterySystem = player.AddComponent<YohakuFlashlightBattery>();

        var directorObject = new GameObject("YOHaku_GameDirector");
        var director = directorObject.AddComponent<YohakuGameDirector>();

        var listener = PrefabUtility.InstantiatePrefab(listenerPrefab) as GameObject;
        if (listener == null) throw new InvalidOperationException("Could not instantiate Listener prefab.");
        listener.name = "YOHaku_Listener_Runtime";
        listener.transform.SetPositionAndRotation(listenerSpawn.position, listenerSpawn.rotation);

        var creatureController = listener.GetComponent<CharacterController>();
        if (creatureController == null) creatureController = listener.AddComponent<CharacterController>();
        creatureController.height = 2.35f;
        creatureController.radius = .34f;
        creatureController.center = new Vector3(0f, 1.175f, 0f);
        creatureController.stepOffset = .28f;
        creatureController.slopeLimit = 45f;

        var listenerAI = listener.GetComponent<YohakuListenerAI>();
        if (listenerAI == null) listenerAI = listener.AddComponent<YohakuListenerAI>();
        listenerAI.Configure(player.transform, director);
        listenerAI.SetNavigation(CreateNavigationGraph());
        batterySystem.Configure(flashlight, director, movement);
        var weather = player.GetComponent<YohakuPolarWeather>();
        if (weather == null) weather = player.AddComponent<YohakuPolarWeather>();
        weather.Configure(player.transform);
        director.Configure(listenerAI, player.transform, movement, survival, batterySystem);

        var interactor = player.GetComponent<YohakuPlayerInteractor>();
        if (interactor == null) interactor = player.AddComponent<YohakuPlayerInteractor>();
        interactor.Configure(viewCamera, director);

        movement.enabled = false;
        survival.enabled = false;
        var music = UnityEngine.Object.FindFirstObjectByType<YohakuMusicDirector>();
        var menuObject = new GameObject("YOHaku_MainMenu");
        var menu = menuObject.AddComponent<YohakuMainMenu>();
        menu.Configure(director, movement, survival, music);

        CreateInteriorZone();
        CreateExitZone(director);

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(ScenePath, true)
        };
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Debug.Log("YŌHAKU playable episode assembled. Start Play Mode: engage three generator breakers, start the diesel generator, transmit from Operations, then escape outside.");
        if (interactive)
            EditorUtility.DisplayDialog("YŌHAKU", "Playable episode assembled.\n\n1. Engage all three breakers in Generator.\n2. Start the diesel generator.\n3. Send an emergency transmission from Operations.\n4. Escape outside while avoiding the Listener.\n\nDesktop: WASD + right mouse button + E. Mobile: left joystick + right-side look + INTERACT.", "Let's play");
    }


    private static void EnsureRuntimeDoorInteractions(GameObject station)
    {
        if (station == null) return;
        foreach (Transform target in station.GetComponentsInChildren<Transform>(true))
        {
            if (target.name.StartsWith("Door_", StringComparison.Ordinal))
                ConfigureDoorTarget(target);
        }
    }

    [MenuItem("YOHaku/5. Repair Door Links In Current Scene")]
    public static void RepairDoorLinksInCurrentScene()
    {
        int repaired = 0;
        foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            foreach (Transform target in root.GetComponentsInChildren<Transform>(true))
            {
                if (!target.name.StartsWith("Door_", StringComparison.Ordinal)) continue;
                ConfigureDoorTarget(target);
                repaired++;
            }
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Debug.Log($"YŌHAKU: checked and linked {repaired} door objects in the open scene.");
        EditorUtility.DisplayDialog("YŌHAKU", $"Проверено дверей: {repaired}.\\nДля каждой двери назначена YohakuDoor и ссылка в YohakuInteractive. Сцена сохранена.", "OK");
    }

    private static void ConfigureDoorTarget(Transform target)
    {
        var door = target.GetComponent<YohakuDoor>();
        if (door == null) door = target.gameObject.AddComponent<YohakuDoor>();

        var interactable = target.GetComponent<YohakuInteractable>();
        if (interactable == null) interactable = target.gameObject.AddComponent<YohakuInteractable>();
        interactable.Configure(YohakuInteractionKind.Door,
            "ОТКРЫТЬ / ЗАКРЫТЬ", -1, door);

        if (target.GetComponent<Collider>() == null &&
            target.GetComponentsInChildren<Collider>(true).Length == 0)
        {
            var renderers = target.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length > 0)
            {
                Bounds bounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
                var collider = target.gameObject.AddComponent<BoxCollider>();
                collider.center = target.InverseTransformPoint(bounds.center);
                Vector3 scale = target.lossyScale;
                collider.size = new Vector3(
                    bounds.size.x / Mathf.Max(Mathf.Abs(scale.x), .0001f),
                    bounds.size.y / Mathf.Max(Mathf.Abs(scale.y), .0001f),
                    bounds.size.z / Mathf.Max(Mathf.Abs(scale.z), .0001f));
            }
        }

        EditorUtility.SetDirty(target.gameObject);
        EditorUtility.SetDirty(door);
        EditorUtility.SetDirty(interactable);
    }

    private static YohakuWaypointNode[] CreateNavigationGraph()
    {
        var root = new GameObject("Listener_Navigation");
        var nodes = new Dictionary<string, YohakuWaypointNode>();

        void Add(string id, Vector3 position)
        {
            var point = new GameObject("NAV_" + id);
            point.transform.SetParent(root.transform, false);
            point.transform.position = position;
            nodes.Add(id, point.AddComponent<YohakuWaypointNode>());
        }

        void Link(string a, string b)
        {
            nodes[a].Connect(nodes[b]);
            nodes[b].Connect(nodes[a]);
        }

        Add("Generator_Room", new Vector3(-14f, 0f, 23f));
        Add("Generator_Door_Inside", new Vector3(-14f, 0f, 16.4f));
        Add("Generator_Door_Hall", new Vector3(-14f, 0f, 13.5f));
        Add("Corridor_West", new Vector3(-10f, 0f, 13.5f));
        Add("Corridor_Center", new Vector3(0f, 0f, 13.5f));
        Add("Corridor_East", new Vector3(10f, 0f, 13.5f));

        Add("Operator_Door_Hall", new Vector3(-4f, 0f, 13.5f));
        Add("Operator_Door_Inside", new Vector3(-4f, 0f, 16.5f));
        Add("Operator_Room", new Vector3(-5.6f, 0f, 23f));

        Add("Storage_Door_Hall", new Vector3(15f, 0f, 13.5f));
        Add("Storage_Door_Inside", new Vector3(15f, 0f, 16.5f));
        Add("Storage_Room", new Vector3(15f, 0f, 23f));

        Add("Medical_Door_Hall", new Vector3(-15f, 0f, 12.8f));
        Add("Medical_Door_Inside", new Vector3(-15f, 0f, 10.8f));
        Add("Medical_Room", new Vector3(-15f, 0f, 6f));
        Add("Research_Door_Hall", new Vector3(15f, 0f, 12.8f));
        Add("Research_Door_Inside", new Vector3(15f, 0f, 10.8f));
        Add("Research_Room", new Vector3(15f, 0f, 6f));

        Add("Lobby", new Vector3(0f, 0f, 8.5f));
        Add("Airlock_Inner", new Vector3(0f, 0f, 4.7f));
        Add("Airlock_Outer", new Vector3(0f, 0f, .8f));
        Add("Exterior", new Vector3(0f, -.9f, -4f));

        Link("Generator_Room", "Generator_Door_Inside");
        Link("Generator_Door_Inside", "Generator_Door_Hall");
        Link("Generator_Door_Hall", "Corridor_West");
        Link("Corridor_West", "Corridor_Center");
        Link("Corridor_Center", "Corridor_East");

        Link("Corridor_West", "Operator_Door_Hall");
        Link("Operator_Door_Hall", "Operator_Door_Inside");
        Link("Operator_Door_Inside", "Operator_Room");

        Link("Corridor_East", "Storage_Door_Hall");
        Link("Storage_Door_Hall", "Storage_Door_Inside");
        Link("Storage_Door_Inside", "Storage_Room");

        Link("Corridor_West", "Medical_Door_Hall");
        Link("Medical_Door_Hall", "Medical_Door_Inside");
        Link("Medical_Door_Inside", "Medical_Room");

        Link("Corridor_East", "Research_Door_Hall");
        Link("Research_Door_Hall", "Research_Door_Inside");
        Link("Research_Door_Inside", "Research_Room");

        Link("Corridor_Center", "Lobby");
        Link("Lobby", "Airlock_Inner");
        Link("Airlock_Inner", "Airlock_Outer");
        Link("Airlock_Outer", "Exterior");

        return nodes.Values.ToArray();
    }

    private static void RemoveOldPrototypeObjects(Scene scene)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            string name = root.name;
            bool oldBlockout = name.EndsWith("_Blockout", StringComparison.Ordinal) ||
                name.StartsWith("Station_Wall_", StringComparison.Ordinal) ||
                name.StartsWith("Station_Front_", StringComparison.Ordinal) ||
                name.StartsWith("Partition_", StringComparison.Ordinal) ||
                name == "Door_Entrance_Opened" ||
                name == "Zone_Interior_Ambience" ||
                name == "YOHaku_Station" ||
                name == "YOHaku_Station_Runtime" ||
                name == "YOHaku_Listener" ||
                name == "YOHaku_Listener_Runtime" ||
                name == "YOHaku_GameDirector" ||
                name == "Episode_Exit_Zone" ||
                name == "Listener_Navigation" ||
                name == "YOHaku_MainMenu";

            if (oldBlockout) UnityEngine.Object.DestroyImmediate(root);
        }
    }

    private static Transform FindDeep(Transform root, string targetName)
    {
        if (root.name == targetName) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            var found = FindDeep(root.GetChild(i), targetName);
            if (found != null) return found;
        }
        return null;
    }

    private static void CreateInteriorZone()
    {
        var zone = new GameObject("Zone_Interior_Ambience");
        zone.transform.position = new Vector3(0f, 1.25f, 15f);
        var collider = zone.AddComponent<BoxCollider>();
        collider.isTrigger = true;
        collider.size = new Vector3(41f, 3.5f, 30f);
        zone.AddComponent<AmbienceZone>();
    }

    private static void CreateExitZone(YohakuGameDirector director)
    {
        var exit = new GameObject("Episode_Exit_Zone");
        exit.transform.position = new Vector3(0f, -.15f, -3.4f);
        var collider = exit.AddComponent<BoxCollider>();
        collider.isTrigger = true;
        collider.size = new Vector3(8f, 3f, 3.2f);
        exit.AddComponent<YohakuExtractionZone>().Configure(director);
    }
}