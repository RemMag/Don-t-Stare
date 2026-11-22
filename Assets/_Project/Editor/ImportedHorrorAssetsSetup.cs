using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

/// <summary>Assigns the imported dungeon and creature prefabs to the procedural maze controller.</summary>
public static class ImportedHorrorAssetsSetup
{
    private const string DungeonRoot = "Assets/_ImportedAssets/Decrepit Dungeon LITE/";
    private const string FootstepRoot = "Assets/_ImportedAssets/Footsteps - Essentials/";
    private const string ScreamsRoot = "Assets/_ImportedAssets/Libraries/Mangled_Screams_free/Sounds/";
    private const string ZombieUrpMaterialPath = "Assets/_Project/Art/Materials/M_Zombie_Mutant_URP.mat";

    [MenuItem("Tools/Don't Stare!/Configure Horror UI Theme")]
    private static void ConfigureUiThemeOnly()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Horror UI Theme", "Stop Play mode before configuring the scene.", "OK");
            return;
        }

        GameUIController gameUI = Object.FindFirstObjectByType<GameUIController>();
        if (gameUI == null)
        {
            EditorUtility.DisplayDialog("Horror UI Theme",
                "Open the gameplay scene and make sure its GameUI object is active.", "OK");
            return;
        }

        ConfigureHorrorUiTheme(gameUI);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorUtility.DisplayDialog("Horror UI Theme",
            "The Fog theme, its prefabs, and every sprite in the PSX Horror UI pack are assigned. Save the scene to keep the setup.",
            "OK");
    }

    [MenuItem("Tools/Don't Stare!/Configure Imported Horror Assets")]
    private static void ConfigureImportedAssets()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Imported Horror Assets", "Stop Play mode before configuring the scene.", "OK");
            return;
        }

        GameUIController gameUI = Object.FindFirstObjectByType<GameUIController>();
        if (gameUI == null)
        {
            EditorUtility.DisplayDialog("Imported Horror Assets",
                "Open the gameplay scene and make sure its GameUI object is active.", "OK");
            return;
        }

        ProceduralMazeController maze = gameUI.GetComponent<ProceduralMazeController>();
        if (maze == null)
        {
            maze = Undo.AddComponent<ProceduralMazeController>(gameUI.gameObject);
        }

        Material zombieUrpMaterial = CreateZombieUrpMaterial();
        SerializedObject serializedMaze = new SerializedObject(maze);
        SetInt(serializedMaze, "mazeWidth", 20);
        SetInt(serializedMaze, "mazeHeight", 20);
        SetFloat(serializedMaze, "tileSize", 2.05f);
        SetFloat(serializedMaze, "wallHeight", 3.2f);
        SetInt(serializedMaze, "roomCount", 8);
        SetInt(serializedMaze, "maximumRoomCells", 6);
        SetInt(serializedMaze, "extraRouteLoops", 12);
        SetInt(serializedMaze, "widenedPassageCount", 5);
        SetFloat(serializedMaze, "retroSaturation", -38f);
        SetFloat(serializedMaze, "retroContrast", 16f);
        SetFloat(serializedMaze, "retroFilmGrain", 0.015f);
        SetFloat(serializedMaze, "retroVignette", 0.08f);
        SetAsset(serializedMaze, "dungeonWallMaterial", DungeonRoot + "Materials/Stone_A.mat");
        SetAssetArray(serializedMaze, "wallVariationMaterials", new[]
        {
            DungeonRoot + "Materials/Bricks.mat",
            DungeonRoot + "Materials/Metal_A.mat"
        });
        SetAsset(serializedMaze, "dungeonFloorMaterial", DungeonRoot + "Materials/Cement_A.mat");
        SetAsset(serializedMaze, "metalFloorMaterial", DungeonRoot + "Materials/Metal_A.mat");
        SetAsset(serializedMaze, "woodFloorMaterial", DungeonRoot + "Materials/Wood_A.mat");
        SetAsset(serializedMaze, "dungeonRoofMaterial", DungeonRoot + "Materials/M_Black.mat");
        SetAsset(serializedMaze, "dungeonCeilingPrefab", DungeonRoot + "Prefabs/Walls/Ceiling.prefab");

        SetAsset(serializedMaze, "medusaVisualPrefab",
            "Assets/_ImportedAssets/Demon Horror Creature with Weapon/Prefabs/Demon_default.prefab");
        SetAsset(serializedMaze, "shyGhostVisualPrefab", "Assets/_ImportedAssets/Zombie_Mutant/prefab/SKM_Zombie_Mutant.prefab");
        SetAsset(serializedMaze, "attentionSeekerVisualPrefab",
            "Assets/_ImportedAssets/MonsterMutant 7/Prefab/Base mesh MonsterMutant7 skin2.prefab");
        SetAsset(serializedMaze, "weepingAngelVisualPrefab", "Assets/_ImportedAssets/Cursed Priest/Prefab/Priest.prefab");
        if (zombieUrpMaterial != null)
        {
            SerializedProperty zombieMaterialProperty = serializedMaze.FindProperty("zombieMutantUrpMaterial");
            if (zombieMaterialProperty != null)
            {
                zombieMaterialProperty.objectReferenceValue = zombieUrpMaterial;
            }
        }
        SetAsset(serializedMaze, "storageBoxPrefab", "Assets/_ImportedAssets/Objects/Boxes and pallets/Box.prefab");
        SetAsset(serializedMaze, "openedStorageBoxPrefab", "Assets/_ImportedAssets/Objects/Boxes and pallets/BoxOpened.prefab");
        SetFloat(serializedMaze, "supplyCrateFlashlightRecharge", 0.22f);

        string[] decorationPaths =
        {
            DungeonRoot + "Prefabs/Props/Barrel.prefab",
            DungeonRoot + "Prefabs/Props/Crate_A.prefab",
            DungeonRoot + "Prefabs/Props/Crate_B.prefab",
            DungeonRoot + "Prefabs/Props/Crate_C.prefab",
            DungeonRoot + "Prefabs/Props/Cell_Seat.prefab",
            DungeonRoot + "Prefabs/Props/Candles.prefab",
            DungeonRoot + "Prefabs/Props/Bucket.prefab",
            DungeonRoot + "Prefabs/Props/Stool_A_Broken.prefab",
            DungeonRoot + "Prefabs/Props/Table_A.prefab",
            DungeonRoot + "Prefabs/Props/Table_B.prefab",
            DungeonRoot + "Prefabs/Props/Arch_Gate.prefab",
            DungeonRoot + "Prefabs/Props/Floor_Cage.prefab",
            DungeonRoot + "Prefabs/Props/Tunnel_Grate_Broken.prefab",
            "Assets/_ImportedAssets/Objects/Boxes and pallets/Pallet.prefab",
            "Assets/_ImportedAssets/Objects/Boxes and pallets/PalletCovered.prefab",
            "Assets/_ImportedAssets/Objects/Boxes and pallets/Box.prefab",
            "Assets/_ImportedAssets/Objects/Boxes and pallets/BoxOpened.prefab",
            "Assets/_ImportedAssets/Objects/Boxes and pallets/BoxSmall.prefab",
            "Assets/_ImportedAssets/Garbage Heap/Prefab/Mus_1.prefab",
            "Assets/_ImportedAssets/Garbage Heap/Prefab/Mus_2.prefab",
            "Assets/_ImportedAssets/Garbage Heap/Prefab/Mus_3.prefab",
            "Assets/_ImportedAssets/Garbage Heap/Prefab/Mus_4.prefab"
        };
        SerializedProperty decorations = serializedMaze.FindProperty("roomDecorationPrefabs");
        decorations.arraySize = decorationPaths.Length;
        for (int i = 0; i < decorationPaths.Length; i++)
        {
            decorations.GetArrayElementAtIndex(i).objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GameObject>(decorationPaths[i]);
        }

        serializedMaze.ApplyModifiedProperties();
        EditorUtility.SetDirty(maze);
        ConfigureHorrorUiTheme(gameUI);
        ConfigurePlayerStealthComponents();
        ConfigureAudioAssets();
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

        EditorUtility.DisplayDialog("Imported Horror Assets",
            "Facility maze settings, retro image treatment, dungeon, storage, and rubbish props, an interactable flashlight supply crate, the URP-safe zombie material, player stealth sensors, four creature models, ambience, and surface footsteps are assigned. " +
            "Monster detection uses distinct cues from the imported Mangled Screams pack. The PSX Horror UI theme is assigned to the menu, pause screen, inventory, and radar terminal. " +
            "Save the scene, then press Play and choose Play in the game menu.", "OK");
    }

    private static void ConfigureHorrorUiTheme(GameUIController gameUI)
    {
        SerializedObject serializedUi = new SerializedObject(gameUI);
        SetAsset(serializedUi, "psxUiTheme", "Assets/_ImportedAssets/PSXHorrorUIFree/Themes/Fog.asset");
        SetSpriteArray(serializedUi, "psxUiSprites", "Assets/_ImportedAssets/PSXHorrorUIFree/Sprites");
        serializedUi.ApplyModifiedProperties();
        EditorUtility.SetDirty(gameUI);
    }

    private static void SetSpriteArray(SerializedObject target, string propertyName, string folder)
    {
        SerializedProperty array = target.FindProperty(propertyName);
        if (array == null)
        {
            Debug.LogWarning("Could not find UI sprite collection '" + propertyName + "'.");
            return;
        }

        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { folder });
        List<Sprite> sprites = new List<Sprite>(guids.Length);
        HashSet<string> seenPaths = new HashSet<string>();
        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            if (!seenPaths.Add(path)) continue;
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
            for (int assetIndex = 0; assetIndex < assets.Length; assetIndex++)
            {
                if (assets[assetIndex] is Sprite sprite) sprites.Add(sprite);
            }
        }

        sprites.Sort((left, right) => string.Compare(left.name, right.name,
            System.StringComparison.OrdinalIgnoreCase));
        array.arraySize = sprites.Count;
        for (int i = 0; i < sprites.Count; i++)
            array.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];

        if (sprites.Count == 0)
            Debug.LogWarning("No sprites were found in the PSX Horror UI folder '" + folder + "'.");
    }

    private static Material CreateZombieUrpMaterial()
    {
        Shader urpLitShader = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLitShader == null)
        {
            Debug.LogError("Could not find the URP Lit shader for the zombie's replacement material.");
            return null;
        }

        if (!AssetDatabase.IsValidFolder("Assets/_Project/Art"))
        {
            AssetDatabase.CreateFolder("Assets/_Project", "Art");
        }

        if (!AssetDatabase.IsValidFolder("Assets/_Project/Art/Materials"))
        {
            AssetDatabase.CreateFolder("Assets/_Project/Art", "Materials");
        }

        Material material = AssetDatabase.LoadAssetAtPath<Material>(ZombieUrpMaterialPath);
        if (material == null)
        {
            material = new Material(urpLitShader)
            {
                name = "M_Zombie_Mutant_URP",
                enableInstancing = true
            };
            AssetDatabase.CreateAsset(material, ZombieUrpMaterialPath);
        }
        else
        {
            material.shader = urpLitShader;
        }

        Texture2D bodyColor = AssetDatabase.LoadAssetAtPath<Texture2D>(
            "Assets/_ImportedAssets/Zombie_Mutant/textures/body/T_Body_BaseColor.png");
        Texture2D bodyNormal = AssetDatabase.LoadAssetAtPath<Texture2D>(
            "Assets/_ImportedAssets/Zombie_Mutant/textures/body/T_Body_Normal.png");

        if (bodyColor != null)
        {
            material.SetTexture("_BaseMap", bodyColor);
            material.SetColor("_BaseColor", Color.white);
        }

        if (bodyNormal != null)
        {
            material.SetTexture("_BumpMap", bodyNormal);
            material.EnableKeyword("_NORMALMAP");
        }

        material.SetFloat("_Metallic", 0f);
        material.SetFloat("_Smoothness", 0.18f);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void ConfigureAudioAssets()
    {
        AudioManager audio = Object.FindFirstObjectByType<AudioManager>();
        if (audio == null)
        {
            Debug.LogWarning("Could not configure imported audio: no AudioManager exists in the open scene.");
            return;
        }

        SerializedObject serializedAudio = new SerializedObject(audio);
        SetAsset(serializedAudio, "ambientLoop", "Assets/_ImportedAssets/Horror Ambient Album - 060319/2. Dungeon Chamber.wav");
        SetAssetArray(serializedAudio, "alternateAmbienceLoops", new[]
        {
            "Assets/_ImportedAssets/Horror Ambient Album - 060319/3. Asylum.wav",
            "Assets/_ImportedAssets/Horror Ambient Album - 060319/7. Sewer Ground.wav",
            "Assets/_ImportedAssets/free horror ambience 2/ha-undercurrent2.wav",
            "Assets/_ImportedAssets/free horror ambience 2/ha-backrooms.wav"
        });
        SetAsset(serializedAudio, "monsterDetectionScreech", ScreamsRoot + "sb_voxpat_monster screech.wav");
        SetAsset(serializedAudio, "medusaDetectionScreech", ScreamsRoot + "sb_voxpat_demonoid hate.wav");
        SetAsset(serializedAudio, "shyGhostDetectionScreech", ScreamsRoot + "sb_voxpat_whispering fear.wav");
        SetAsset(serializedAudio, "attentionSeekerDetectionScreech", ScreamsRoot + "sb_voxpat_monstrous beast.wav");
        SetAsset(serializedAudio, "weepingAngelDetectionScreech", ScreamsRoot + "sb_voxpat_winged creature.wav");
        SetAsset(serializedAudio, "medusaEncounter", ScreamsRoot + "sb_voxpat_angry zombie.wav");
        SetAsset(serializedAudio, "ghostEncounter", ScreamsRoot + "sb_voxpat_voices.wav");
        SetAsset(serializedAudio, "attentionSeekerActivation", ScreamsRoot + "sb_voxpat_berzerk.wav");
        SetAsset(serializedAudio, "weepingAngelMovement", ScreamsRoot + "sb_voxpat_hate breath.wav");

        string[] materialNames = { "Tile", "Metal", "Wood" };
        SerializedProperty sets = serializedAudio.FindProperty("footstepAudioSets");
        if (sets != null)
        {
            sets.arraySize = materialNames.Length;
            for (int i = 0; i < materialNames.Length; i++)
            {
                SerializedProperty set = sets.GetArrayElementAtIndex(i);
                set.FindPropertyRelative("surface").enumValueIndex = i;
                AudioClip[] walking = FindFootsteps(materialNames[i], "Walk");
                AudioClip[] running = FindFootsteps(materialNames[i], "Run");
                SetClipArray(set.FindPropertyRelative("walkingClips"), walking);
                SetClipArray(set.FindPropertyRelative("runningClips"), running);
                if (i == 0 && walking.Length > 0)
                {
                    serializedAudio.FindProperty("playerFootstep").objectReferenceValue = walking[0];
                }
            }
        }

        serializedAudio.ApplyModifiedProperties();
        EditorUtility.SetDirty(audio);
    }

    private static void ConfigurePlayerStealthComponents()
    {
        PlayerController player = Object.FindFirstObjectByType<PlayerController>();
        if (player == null)
        {
            Debug.LogWarning("Could not add stealth sensors: no active PlayerController exists in the open scene.");
            return;
        }

        if (player.GetComponent<NoiseEmitter>() == null)
            Undo.AddComponent<NoiseEmitter>(player.gameObject);
        if (player.GetComponent<PlayerVisibility>() == null)
            Undo.AddComponent<PlayerVisibility>(player.gameObject);
        EditorUtility.SetDirty(player.gameObject);
    }

    private static AudioClip[] FindFootsteps(string surface, string gait)
    {
        string folder = FootstepRoot + "Footsteps_" + surface;
        string expectedFolder = "Footsteps_" + surface + "_" + gait;
        string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { folder });
        System.Collections.Generic.List<AudioClip> clips = new System.Collections.Generic.List<AudioClip>();
        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            if (!path.Contains("/" + expectedFolder + "/") || !path.EndsWith(".wav", System.StringComparison.OrdinalIgnoreCase))
                continue;
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip != null) clips.Add(clip);
        }

        clips.Sort((left, right) => string.Compare(left.name, right.name, System.StringComparison.Ordinal));
        return clips.ToArray();
    }

    private static void SetClipArray(SerializedProperty array, AudioClip[] clips)
    {
        if (array == null) return;
        array.arraySize = clips.Length;
        for (int i = 0; i < clips.Length; i++)
            array.GetArrayElementAtIndex(i).objectReferenceValue = clips[i];
    }

    private static void SetAssetArray(SerializedObject target, string propertyName, string[] assetPaths)
    {
        SerializedProperty array = target.FindProperty(propertyName);
        if (array == null) return;
        array.arraySize = assetPaths.Length;
        for (int i = 0; i < assetPaths.Length; i++)
            array.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<Object>(assetPaths[i]);
    }

    private static void SetInt(SerializedObject target, string propertyName, int value)
    {
        SerializedProperty property = target.FindProperty(propertyName);
        if (property != null) property.intValue = value;
    }

    private static void SetFloat(SerializedObject target, string propertyName, float value)
    {
        SerializedProperty property = target.FindProperty(propertyName);
        if (property != null) property.floatValue = value;
    }

    private static void SetAsset(SerializedObject target, string propertyName, string assetPath)
    {
        SerializedProperty property = target.FindProperty(propertyName);
        if (property == null)
        {
            Debug.LogWarning("Could not find maze setting '" + propertyName + "'.");
            return;
        }

        Object asset = AssetDatabase.LoadAssetAtPath<Object>(assetPath);
        if (asset == null)
        {
            Debug.LogWarning("Could not find imported asset at '" + assetPath + "'.");
            return;
        }

        property.objectReferenceValue = asset;
    }
}
