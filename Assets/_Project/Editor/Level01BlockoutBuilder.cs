using UnityEditor;
using UnityEditor.SceneManagement;
using Unity.AI.Navigation;
using Unity.AI.Navigation.Editor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>Builds a simple first level from Unity primitives in the active scene.</summary>
public static class Level01BlockoutBuilder
{
    private const string GeneratedRootName = "Level01_Blockout";

    [MenuItem("Tools/Don't Stare!/Setup Monster Navigation")]
    private static void SetupMonsterNavigation()
    {
        int ignoreRaycastLayer = LayerMask.NameToLayer("Ignore Raycast");
        if (ignoreRaycastLayer < 0)
        {
            EditorUtility.DisplayDialog("Monster Navigation", "Unity's Ignore Raycast layer is missing.", "OK");
            return;
        }

        PlayerController[] players = Object.FindObjectsByType<PlayerController>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < players.Length; i++)
        {
            SetLayerRecursively(players[i].transform, ignoreRaycastLayer);
        }

        Monster[] monsters = Object.FindObjectsByType<Monster>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < monsters.Length; i++)
        {
            SetLayerRecursively(monsters[i].transform, ignoreRaycastLayer);
            if (monsters[i].GetComponent<NavMeshAgent>() == null)
            {
                Undo.AddComponent<NavMeshAgent>(monsters[i].gameObject);
            }
        }

        NavMeshSurface surface = Object.FindFirstObjectByType<NavMeshSurface>();
        if (surface == null)
        {
            GameObject navigationObject = new GameObject("Monster Navigation");
            Undo.RegisterCreatedObjectUndo(navigationObject, "Create monster navigation");
            surface = Undo.AddComponent<NavMeshSurface>(navigationObject);
        }

        Undo.RecordObject(surface, "Configure monster navigation");
        surface.collectObjects = CollectObjects.All;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.layerMask = ~(1 << ignoreRaycastLayer);
        NavMeshAssetManager.instance.StartBakingSurfaces(new UnityEngine.Object[] { surface });
        EditorUtility.SetDirty(surface);

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("Started baking NavMesh navigation for roaming monsters. Wait for the bake to finish, then save the scene.", surface);
    }

    [MenuItem("Tools/Don't Stare!/Apply Horror Lighting Preset")]
    private static void ApplyHorrorLightingPreset()
    {
        Light directionalLight = null;
        Light[] lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
        for (int i = 0; i < lights.Length; i++)
        {
            if (lights[i].type == LightType.Directional)
            {
                directionalLight = lights[i];
                break;
            }
        }

        if (directionalLight == null)
        {
            EditorUtility.DisplayDialog("Horror Lighting", "No Directional Light was found in the active scene.", "OK");
            return;
        }

        Undo.RecordObject(directionalLight, "Apply horror lighting preset");
        directionalLight.color = new Color(0.58f, 0.68f, 0.86f);
        directionalLight.intensity = 0.65f;
        directionalLight.shadowStrength = 0.8f;
        EditorUtility.SetDirty(directionalLight);

        // URP does not render the legacy RenderSettings fog, so atmosphere comes from
        // lower ambient light and the cool directional light instead.
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.075f, 0.09f, 0.13f);
        RenderSettings.ambientEquatorColor = new Color(0.04f, 0.05f, 0.075f);
        RenderSettings.ambientGroundColor = new Color(0.012f, 0.016f, 0.025f);
        RenderSettings.ambientIntensity = 0.55f;
        RenderSettings.reflectionIntensity = 0.35f;

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("Applied cool, low ambient lighting. Review the Game view and save the scene to keep it.", directionalLight);
    }

    [MenuItem("Tools/Don't Stare!/Add UI and Audio Support")]
    private static void AddUiAndAudioSupport()
    {
        EnsureSupportObjects();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("Added missing GameUI and AudioManager objects to the active scene. Save the scene to keep them.");
    }

    [MenuItem("Tools/Don't Stare!/Build Level 01 Blockout")]
    private static void BuildLevel01()
    {
        PlayerController player = Object.FindFirstObjectByType<PlayerController>();
        GameManager gameManager = Object.FindFirstObjectByType<GameManager>();
        if (player == null || gameManager == null)
        {
            EditorUtility.DisplayDialog(
                "Cannot Build Level 01",
                "The active scene needs a Player with PlayerController and a GameManager before the blockout can be built.",
                "OK");
            return;
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Build Level 01 Blockout");

        GameObject oldRoot = GameObject.Find(GeneratedRootName);
        if (oldRoot != null)
        {
            Undo.DestroyObjectImmediate(oldRoot);
        }

        GameObject root = new GameObject(GeneratedRootName);
        Undo.RegisterCreatedObjectUndo(root, "Create Level 01 Blockout");

        CreateCorridorWalls(root.transform);
        CreateCheckpoint(root.transform, new Vector3(4f, 0f, 8f), "Checkpoint 01");
        CreateExit(root.transform, new Vector3(9.25f, 0f, 8f));
        PlaceMedusa();
        PlacePlayer(player);
        EnsureSupportObjects();
        DisableTestObjects();

        Selection.activeGameObject = root;
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Undo.CollapseUndoOperations(undoGroup);

        Debug.Log("Built Level 01 blockout. Save the scene to keep the generated layout.", root);
    }

    private static void CreateCorridorWalls(Transform parent)
    {
        // Outer boundary keeps the player inside the blockout area.
        CreateWall(parent, "OuterWall_Left", new Vector3(-4f, 1.25f, 5f), new Vector3(0.5f, 2.5f, 14f));
        CreateWall(parent, "OuterWall_Right", new Vector3(12f, 1.25f, 5f), new Vector3(0.5f, 2.5f, 14f));
        CreateWall(parent, "OuterWall_Far", new Vector3(4f, 1.25f, 12f), new Vector3(16.5f, 2.5f, 0.5f));
        CreateWall(parent, "OuterWall_Start", new Vector3(4f, 1.25f, -2f), new Vector3(16.5f, 2.5f, 0.5f));

        // The player walks forward, then must turn right at the closed end.
        CreateWall(parent, "Hall_Left", new Vector3(-2.25f, 1.25f, 4f), new Vector3(0.5f, 2.5f, 12f));
        CreateWall(parent, "Hall_Right", new Vector3(2.25f, 1.25f, 2.25f), new Vector3(0.5f, 2.5f, 6.5f));
        CreateWall(parent, "Hall_DeadEnd", new Vector3(0f, 1.25f, 8f), new Vector3(4.5f, 2.5f, 0.5f));

        // The second corridor leads east toward the visible exit marker.
        CreateWall(parent, "TurnHall_Near", new Vector3(6.25f, 1.25f, 5.75f), new Vector3(8f, 2.5f, 0.5f));
        CreateWall(parent, "TurnHall_Far", new Vector3(6.25f, 1.25f, 10.25f), new Vector3(8f, 2.5f, 0.5f));
        CreateWall(parent, "TurnHall_End", new Vector3(10.25f, 1.25f, 8f), new Vector3(0.5f, 2.5f, 4.5f));
    }

    private static GameObject CreateWall(Transform parent, string name, Vector3 position, Vector3 scale)
    {
        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = name;
        wall.transform.SetParent(parent);
        wall.transform.SetPositionAndRotation(position, Quaternion.identity);
        wall.transform.localScale = scale;
        Undo.RegisterCreatedObjectUndo(wall, "Create maze wall");
        return wall;
    }

    private static void SetLayerRecursively(Transform root, int layer)
    {
        Undo.RecordObject(root.gameObject, "Exclude moving actors from NavMesh bake");
        root.gameObject.layer = layer;
        for (int i = 0; i < root.childCount; i++)
        {
            SetLayerRecursively(root.GetChild(i), layer);
        }
    }

    private static void CreateCheckpoint(Transform parent, Vector3 position, string checkpointName)
    {
        GameObject checkpointObject = new GameObject(checkpointName);
        checkpointObject.transform.SetParent(parent);
        checkpointObject.transform.position = position;
        Undo.RegisterCreatedObjectUndo(checkpointObject, "Create checkpoint");

        BoxCollider trigger = Undo.AddComponent<BoxCollider>(checkpointObject);
        trigger.isTrigger = true;
        trigger.center = new Vector3(0f, 1f, 0f);
        trigger.size = new Vector3(2.5f, 2f, 3f);

        Checkpoint checkpoint = Undo.AddComponent<Checkpoint>(checkpointObject);
        SerializedObject serializedCheckpoint = new SerializedObject(checkpoint);
        serializedCheckpoint.FindProperty("checkpointName").stringValue = checkpointName;
        serializedCheckpoint.FindProperty("progressValue").floatValue = 0.65f;
        serializedCheckpoint.ApplyModifiedPropertiesWithoutUndo();

        GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        marker.name = "CheckpointMarker";
        marker.transform.SetParent(checkpointObject.transform);
        marker.transform.localPosition = new Vector3(0f, 0.5f, 0f);
        marker.transform.localScale = new Vector3(0.45f, 0.5f, 0.45f);
        Collider markerCollider = marker.GetComponent<Collider>();
        if (markerCollider != null)
        {
            Object.DestroyImmediate(markerCollider);
        }

        Undo.RegisterCreatedObjectUndo(marker, "Create checkpoint marker");
    }

    private static void CreateExit(Transform parent, Vector3 position)
    {
        GameObject exitObject = new GameObject("LevelExit");
        exitObject.transform.SetParent(parent);
        exitObject.transform.position = position;
        Undo.RegisterCreatedObjectUndo(exitObject, "Create level exit");

        BoxCollider trigger = Undo.AddComponent<BoxCollider>(exitObject);
        trigger.isTrigger = true;
        trigger.center = new Vector3(0f, 1f, 0f);
        trigger.size = new Vector3(1.5f, 2f, 2.5f);
        Undo.AddComponent<LevelExit>(exitObject);

        GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        marker.name = "ExitMarker";
        marker.transform.SetParent(exitObject.transform);
        marker.transform.localPosition = new Vector3(0f, 1f, 0f);
        marker.transform.localScale = new Vector3(0.8f, 1f, 0.8f);
        Collider markerCollider = marker.GetComponent<Collider>();
        if (markerCollider != null)
        {
            Object.DestroyImmediate(markerCollider);
        }

        Undo.RegisterCreatedObjectUndo(marker, "Create exit marker");
    }

    private static void PlaceMedusa()
    {
        Medusa medusa = Object.FindFirstObjectByType<Medusa>();
        if (medusa == null)
        {
            GameObject medusaObject = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            medusaObject.name = "Medusa";
            Undo.RegisterCreatedObjectUndo(medusaObject, "Create Medusa placeholder");
            medusa = Undo.AddComponent<Medusa>(medusaObject);

            SerializedObject serializedMedusa = new SerializedObject(medusa);
            serializedMedusa.FindProperty("gazeOffset").vector3Value = new Vector3(0f, 0.6f, 0f);
            serializedMedusa.ApplyModifiedPropertiesWithoutUndo();
        }

        Undo.RecordObject(medusa.transform, "Place Medusa");
        medusa.transform.SetPositionAndRotation(new Vector3(0f, 1f, 4.5f), Quaternion.identity);

        SerializedObject serializedExistingMedusa = new SerializedObject(medusa);
        serializedExistingMedusa.FindProperty("gazeOffset").vector3Value = new Vector3(0f, 0.6f, 0f);
        serializedExistingMedusa.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void PlacePlayer(PlayerController player)
    {
        Undo.RecordObject(player.transform, "Place player at level start");
        player.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
    }

    private static void DisableTestObjects()
    {
        GameObject testWall = GameObject.Find("TestWall");
        if (testWall != null)
        {
            Undo.RecordObject(testWall, "Disable test wall");
            testWall.SetActive(false);
        }

        GazeTestTarget testTarget = Object.FindFirstObjectByType<GazeTestTarget>();
        if (testTarget != null)
        {
            Undo.RecordObject(testTarget.gameObject, "Disable gaze test target");
            testTarget.gameObject.SetActive(false);
        }

        DisableLaterMonster<ShyGhost>();
        DisableLaterMonster<AttentionSeeker>();
        DisableLaterMonster<WeepingAngel>();
    }

    private static void EnsureSupportObjects()
    {
        if (Object.FindFirstObjectByType<GameUIController>() == null)
        {
            GameObject uiObject = new GameObject("GameUI");
            Undo.RegisterCreatedObjectUndo(uiObject, "Create game UI");
            Undo.AddComponent<GameUIController>(uiObject);
        }

        if (Object.FindFirstObjectByType<AudioManager>() == null)
        {
            GameObject audioObject = new GameObject("AudioManager");
            Undo.RegisterCreatedObjectUndo(audioObject, "Create audio manager");
            Undo.AddComponent<AudioManager>(audioObject);
        }
    }

    private static void DisableLaterMonster<T>() where T : Monster
    {
        T monster = Object.FindFirstObjectByType<T>();
        if (monster != null)
        {
            Undo.RecordObject(monster.gameObject, "Disable later level monster");
            monster.gameObject.SetActive(false);
        }
    }
}
