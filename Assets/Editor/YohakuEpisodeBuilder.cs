using System;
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
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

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
        var survival = player.GetComponent<ColdAndHeartbeat>();
        if (survival == null) survival = player.AddComponent<ColdAndHeartbeat>();
        var viewCamera = player.GetComponentInChildren<Camera>(true);
        if (viewCamera == null) throw new InvalidOperationException("PlayerCamera was not found under Player.");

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
        director.Configure(listenerAI, player.transform, movement, survival);

        var interactor = player.GetComponent<YohakuPlayerInteractor>();
        if (interactor == null) interactor = player.AddComponent<YohakuPlayerInteractor>();
        interactor.Configure(viewCamera, director);

        CreateInteriorZone();
        CreateExitZone(director);

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(ScenePath, true)
        };
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Debug.Log("YŌHAKU playable episode assembled. Start Play Mode: engage three generator breakers, transmit from the Operations radio, then escape outside.");
        EditorUtility.DisplayDialog("YŌHAKU", "Playable episode assembled.\n\n1. Engage all three breakers in Generator.\n2. Use the radio in Operations.\n3. Escape outside while avoiding the Listener.\n\nDesktop: WASD + right mouse button + E. Mobile: left joystick + right-side look + INTERACT.", "Let's play");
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
                name == "Episode_Exit_Zone";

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