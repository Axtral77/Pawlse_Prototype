#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Builds ShelterExterior.unity and ShelterInterior.unity with crisp pixel-art sprites,
/// flat ground/floor colliders, left/right boundary walls, CinemachineConfiner2D bounds,
/// Player (matching GameScreen Boy/Girl setup), ShelterDoorTrigger ([E] Enter/Exit Shelter),
/// SceneSpawnPoints, and registers GameScreen, ShelterExterior, and ShelterInterior in Build Settings.
/// </summary>
public static class ShelterSceneBuilder
{
    private const string ExteriorScenePath = "Assets/Scenes/ShelterExterior.unity";
    private const string InteriorScenePath = "Assets/Scenes/ShelterInterior.unity";
    private const string GameScreenScenePath = "Assets/Scenes/GameScreen.unity";
    private const float FloorSurfaceY = -4.55f;

    [MenuItem("Tools/Pawlse/Build Shelter Scenes & Register Build Settings")]
    public static void BuildShelterScenesAndRegisterBuildSettings()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        // 1. Enforce crisp pixel-art import settings on Shelter_Exterior & Shelter_Interior
        Sprite exteriorSprite = LoadAndConfigureShelterSprite("Shelter_Exterior");
        Sprite interiorSprite = LoadAndConfigureShelterSprite("Shelter_Interior");

        if (exteriorSprite == null)
        {
            Debug.LogWarning("[ShelterSceneBuilder] Shelter_Exterior sprite not found in Assets/Sprites/.");
        }
        if (interiorSprite == null)
        {
            Debug.LogWarning("[ShelterSceneBuilder] Shelter_Interior sprite not found in Assets/Sprites/ yet. Creating ShelterInterior scene with a properly sized placeholder background — drop Shelter_Interior.png/.jpg into Assets/Sprites/ and re-run this menu item to bind it!");
        }

        // 2. Build ShelterExterior.unity
        BuildShelterExteriorScene(exteriorSprite);

        // 3. Build ShelterInterior.unity
        BuildShelterInteriorScene(interiorSprite);

        // 4. Register all scenes (including GameScreen, ShelterExterior, ShelterInterior) in Build Settings
        RegisterBuildSettingsScenes();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("[ShelterSceneBuilder] Successfully built ShelterExterior.unity & ShelterInterior.unity and registered scenes in Build Settings!");
    }

    private static void BuildShelterExteriorScene(Sprite exteriorSprite)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        Color forestGreen = new Color32(0x1E, 0x33, 0x1A, 0xFF);
        CreateBase2DSceneObjects(forestGreen, out Camera mainCam, out CinemachineCamera cmCam);

        // Background: Shelter_Exterior (1024x576 @ PPU 26 -> 39.38 x 22.15 world units)
        float width = exteriorSprite != null ? exteriorSprite.bounds.size.x : 39.38f;
        float height = exteriorSprite != null ? exteriorSprite.bounds.size.y : 22.15f;

        // Dirt path is centered at ~11.5% from image bottom -> align dirt path cleanly to FloorSurfaceY (-4.55)
        float pathNormFromBottom = 0.115f;
        float centerY = FloorSurfaceY + (0.5f - pathNormFromBottom) * height;

        GameObject bgGo = new GameObject("Shelter_Exterior");
        bgGo.transform.position = new Vector3(0f, centerY, 0f);
        bgGo.transform.localScale = Vector3.one;
        SpriteRenderer bgSr = bgGo.AddComponent<SpriteRenderer>();
        bgSr.sprite = exteriorSprite;
        bgSr.sortingOrder = -10;

        float minX = -width * 0.5f;
        float maxX = width * 0.5f;
        float minY = centerY - height * 0.5f;
        float maxY = centerY + height * 0.5f;

        // Environment colliders & camera confiner
        GameObject envRoot = new GameObject("ShelterEnvironment");
        CreateFloorCollider(envRoot.transform, "DirtPathGroundFloor", minX, maxX, FloorSurfaceY);
        CreateWallCollider(envRoot.transform, "BoundaryWall_Left", minX + 0.35f, centerY, height + 6f);
        CreateWallCollider(envRoot.transform, "BoundaryWall_Right", maxX - 0.35f, centerY, height + 6f);
        PolygonCollider2D boundsPoly = CreateCameraBoundsPolygon(envRoot.transform, "ShelterCameraBounds", minX, maxX, minY, maxY);

        // Player (matches GameScreen Boy/Girl setup, starts on left path walking toward house)
        GameObject playerGo = CreatePlayerObject(new Vector3(minX + 5.2f, FloorSurfaceY + 2.0f, 0f), faceRight: true);
        BindCinemachineToPlayer(cmCam, playerGo.transform, boundsPoly, new Vector3(0f, 1.0f, -10f), 5.5f);

        // ShelterSceneController
        ShelterSceneController sceneCtrl = envRoot.AddComponent<ShelterSceneController>();
        sceneCtrl.Configure(bgSr, boundsPoly, minX, maxX, minY, maxY, 5.5f, forestGreen, new Vector3(0f, 1.0f, -10f));

        // Interactable ShelterDoorTrigger centered under the double wooden doors & "ANIMAL SHELTER" sign,
        // extending down onto the dirt walkway so the player triggers it while walking left/right.
        GameObject doorGo = new GameObject("ShelterDoorTrigger");
        doorGo.transform.position = new Vector3(0f, FloorSurfaceY + 2.4f, 0f);
        BoxCollider2D doorBox = doorGo.AddComponent<BoxCollider2D>();
        doorBox.isTrigger = true;
        doorBox.size = new Vector2(4.4f, 5.4f);
        ShelterDoorTrigger doorTrigger = doorGo.AddComponent<ShelterDoorTrigger>();
        doorTrigger.Configure(
            sceneName: "ShelterInterior",
            spawnId: "InteriorEntrance",
            prompt: "[E] Enter Shelter",
            localPromptOffset: new Vector3(0f, 3.2f, 0f),
            autoTriggerOnWalkIn: false);

        // Far-left return trigger back to GameScreen park
        GameObject parkReturnGo = new GameObject("ReturnToParkTrigger");
        parkReturnGo.transform.position = new Vector3(minX + 2.0f, FloorSurfaceY + 2.4f, 0f);
        BoxCollider2D returnBox = parkReturnGo.AddComponent<BoxCollider2D>();
        returnBox.isTrigger = true;
        returnBox.size = new Vector2(3.2f, 5.4f);
        ShelterDoorTrigger returnTrigger = parkReturnGo.AddComponent<ShelterDoorTrigger>();
        returnTrigger.Configure(
            sceneName: "GameScreen",
            spawnId: "FromShelterExterior",
            prompt: "<  [E] Return to Park",
            localPromptOffset: new Vector3(0.6f, 3.0f, 0f),
            autoTriggerOnWalkIn: false);

        // Named spawn points
        CreateSpawnPoint("Spawn_FromPark", new Vector3(minX + 5.2f, FloorSurfaceY + 2.0f, 0f), faceRight: true);
        CreateSpawnPoint("Spawn_FromShelterInterior", new Vector3(0f, FloorSurfaceY + 2.0f, 0f), faceRight: true);

        EditorSceneManager.SaveScene(scene, ExteriorScenePath);
    }

    private static void BuildShelterInteriorScene(Sprite interiorSprite)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        Color cozyLobbyDark = new Color32(0x23, 0x18, 0x13, 0xFF);
        CreateBase2DSceneObjects(cozyLobbyDark, out Camera mainCam, out CinemachineCamera cmCam);

        float width = interiorSprite != null ? interiorSprite.bounds.size.x : 39.38f;
        float height = interiorSprite != null ? interiorSprite.bounds.size.y : 22.15f;

        // Tiled lobby floor near bottom (~12% from image bottom) aligned to FloorSurfaceY (-4.55)
        float floorNormFromBottom = 0.12f;
        float centerY = FloorSurfaceY + (0.5f - floorNormFromBottom) * height;

        GameObject bgGo = new GameObject("Shelter_Interior");
        bgGo.transform.position = new Vector3(0f, centerY, 0f);
        bgGo.transform.localScale = Vector3.one;
        SpriteRenderer bgSr = bgGo.AddComponent<SpriteRenderer>();
        bgSr.sprite = interiorSprite;
        bgSr.sortingOrder = -10;

        float minX = -width * 0.5f;
        float maxX = width * 0.5f;
        float minY = centerY - height * 0.5f;
        float maxY = centerY + height * 0.5f;

        // Environment colliders & camera confiner clamped to interior edges
        GameObject envRoot = new GameObject("ShelterInteriorEnvironment");
        CreateFloorCollider(envRoot.transform, "LobbyTiledFloor", minX, maxX, FloorSurfaceY);
        CreateWallCollider(envRoot.transform, "BoundaryWall_Left", minX + 0.45f, centerY, height + 6f);
        CreateWallCollider(envRoot.transform, "BoundaryWall_Right", maxX - 0.45f, centerY, height + 6f);
        PolygonCollider2D boundsPoly = CreateCameraBoundsPolygon(envRoot.transform, "InteriorCameraBounds", minX, maxX, minY, maxY);

        // Spawn Player right in front of the double glass entrance doors on the far left of the lobby, facing right
        float entranceX = minX + 5.2f;
        GameObject playerGo = CreatePlayerObject(new Vector3(entranceX, FloorSurfaceY + 2.0f, 0f), faceRight: true);
        BindCinemachineToPlayer(cmCam, playerGo.transform, boundsPoly, new Vector3(0f, 1.0f, -10f), 5.5f);

        ShelterSceneController sceneCtrl = envRoot.AddComponent<ShelterSceneController>();
        sceneCtrl.Configure(bgSr, boundsPoly, minX, maxX, minY, maxY, 5.5f, cozyLobbyDark, new Vector3(0f, 1.0f, -10f));

        // Matching [E] Exit Shelter door trigger on the far-left interior glass doors
        GameObject exitDoorGo = new GameObject("ExitShelterDoorTrigger");
        exitDoorGo.transform.position = new Vector3(minX + 3.8f, FloorSurfaceY + 2.4f, 0f);
        BoxCollider2D exitBox = exitDoorGo.AddComponent<BoxCollider2D>();
        exitBox.isTrigger = true;
        exitBox.size = new Vector2(4.2f, 5.4f);
        ShelterDoorTrigger exitTrigger = exitDoorGo.AddComponent<ShelterDoorTrigger>();
        exitTrigger.Configure(
            sceneName: "ShelterExterior",
            spawnId: "FromShelterInterior",
            prompt: "[E] Exit Shelter",
            localPromptOffset: new Vector3(0f, 3.2f, 0f),
            autoTriggerOnWalkIn: false);

        // Named spawn point right inside the entrance doors facing right toward the reception desk
        CreateSpawnPoint("Spawn_InteriorEntrance", new Vector3(entranceX, FloorSurfaceY + 2.0f, 0f), faceRight: true);

        EditorSceneManager.SaveScene(scene, InteriorScenePath);
    }

    private static void RegisterBuildSettingsScenes()
    {
        string[] desiredPaths = new[]
        {
            "Assets/Scenes/TitleScreen.unity",
            "Assets/Scenes/OpeningScene.unity",
            "Assets/Scenes/CharacterSelection.unity",
            GameScreenScenePath,
            ExteriorScenePath,
            InteriorScenePath
        };

        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        foreach (string path in desiredPaths)
        {
            if (!File.Exists(path)) continue;
            bool alreadyInList = scenes.Any(s => string.Equals(s.path, path, System.StringComparison.OrdinalIgnoreCase));
            if (!alreadyInList)
            {
                scenes.Add(new EditorBuildSettingsScene(path, true));
            }
            else
            {
                for (int i = 0; i < scenes.Count; i++)
                {
                    if (string.Equals(scenes[i].path, path, System.StringComparison.OrdinalIgnoreCase))
                    {
                        scenes[i].enabled = true;
                    }
                }
            }
        }

        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static Sprite LoadAndConfigureShelterSprite(string baseName)
    {
        string[] candidates = new[]
        {
            $"Assets/Sprites/{baseName}.png",
            $"Assets/Sprites/{baseName}.jpg",
            $"Assets/Sprites/{baseName}.jpeg",
            $"Assets/Resources/Sprites/{baseName}.png"
        };

        string foundPath = null;
        foreach (string c in candidates)
        {
            if (File.Exists(c))
            {
                foundPath = c;
                break;
            }
        }

        if (string.IsNullOrEmpty(foundPath))
        {
            return null;
        }

        AssetDatabase.ImportAsset(foundPath, ImportAssetOptions.ForceUpdate);
        TextureImporter ti = AssetImporter.GetAtPath(foundPath) as TextureImporter;
        if (ti != null)
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = 26f;
            ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.maxTextureSize = 2048;
            ti.mipmapEnabled = false;
            ti.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(foundPath);
    }

    private static void CreateBase2DSceneObjects(Color bgColor, out Camera mainCam, out CinemachineCamera cmCam)
    {
        // Main Camera
        GameObject camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.transform.position = new Vector3(0f, 0f, -10f);
        mainCam = camGo.AddComponent<Camera>();
        mainCam.clearFlags = CameraClearFlags.SolidColor;
        mainCam.backgroundColor = bgColor;
        mainCam.orthographic = true;
        mainCam.orthographicSize = 5.5f;
        camGo.AddComponent<AudioListener>();
        camGo.AddComponent<UniversalAdditionalCameraData>();
        camGo.AddComponent<CinemachineBrain>();

        // CinemachineCamera (pure 2D Orthographic, zero rotation)
        GameObject cmGo = new GameObject("CinemachineCamera");
        cmGo.transform.position = new Vector3(0f, 0f, -10f);
        cmCam = cmGo.AddComponent<CinemachineCamera>();
        var lens = cmCam.Lens;
        lens.ModeOverride = LensSettings.OverrideModes.Orthographic;
        lens.OrthographicSize = 5.5f;
        lens.Dutch = 0f;
        cmCam.Lens = lens;

        // Global Light 2D
        GameObject lightGo = new GameObject("Global Light 2D");
        Light2D light = lightGo.AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Global;
        light.intensity = 1f;

        // EventSystem
        GameObject esGo = new GameObject("EventSystem");
        esGo.AddComponent<EventSystem>();
        esGo.AddComponent<InputSystemUIInputModule>();
    }

    private static GameObject CreatePlayerObject(Vector3 spawnPos, bool faceRight)
    {
        GameObject playerGo = new GameObject("Player");
        playerGo.tag = "Player";
        playerGo.transform.position = spawnPos;
        playerGo.transform.localScale = new Vector3(0.9606f, 0.9796f, 1f);

        SpriteRenderer sr = playerGo.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 2;
        sr.flipX = !faceRight;

        Animator anim = playerGo.AddComponent<Animator>();

        CapsuleCollider2D col = playerGo.AddComponent<CapsuleCollider2D>();
        col.size = new Vector2(1.75f, 4.0f);
        col.direction = CapsuleDirection2D.Vertical;

        Rigidbody2D rb = playerGo.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 1f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;

        PlayerMovement movement = playerGo.AddComponent<PlayerMovement>();
        SerializedObject moveSO = new SerializedObject(movement);
        moveSO.FindProperty("speed").floatValue = 5f;
        moveSO.FindProperty("spriteRenderer").objectReferenceValue = sr;
        moveSO.FindProperty("animator").objectReferenceValue = anim;
        moveSO.FindProperty("rb").objectReferenceValue = rb;
        moveSO.ApplyModifiedPropertiesWithoutUndo();

        // Wire PlayerCharacterLoader with Boy & Girl assets (matching GameScreen)
        RuntimeAnimatorController boyCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animations/_PlayerAnim.controller");
        RuntimeAnimatorController girlCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animations/Girl_PlayerAnim.controller");
        Sprite boySprite = AssetDatabase.LoadAllAssetsAtPath("Assets/Character/Boy_Character_Sheet.png").OfType<Sprite>().FirstOrDefault();
        Sprite girlSprite = AssetDatabase.LoadAllAssetsAtPath("Assets/Character/Girl_Character_Sheet.png").OfType<Sprite>().FirstOrDefault();

        if (boySprite != null) sr.sprite = boySprite;
        if (boyCtrl != null) anim.runtimeAnimatorController = boyCtrl;

        PlayerCharacterLoader loader = playerGo.AddComponent<PlayerCharacterLoader>();
        SerializedObject loaderSO = new SerializedObject(loader);
        loaderSO.FindProperty("spriteRenderer").objectReferenceValue = sr;
        loaderSO.FindProperty("animator").objectReferenceValue = anim;
        loaderSO.FindProperty("boyDefaultSprite").objectReferenceValue = boySprite;
        loaderSO.FindProperty("boyAnimatorController").objectReferenceValue = boyCtrl;
        loaderSO.FindProperty("girlDefaultSprite").objectReferenceValue = girlSprite;
        loaderSO.FindProperty("girlAnimatorController").objectReferenceValue = girlCtrl;
        loaderSO.ApplyModifiedPropertiesWithoutUndo();

        return playerGo;
    }

    private static void BindCinemachineToPlayer(
        CinemachineCamera cmCam,
        Transform playerTransform,
        PolygonCollider2D boundsPoly,
        Vector3 followOffset,
        float orthoSize)
    {
        var target = cmCam.Target;
        target.TrackingTarget = playerTransform;
        cmCam.Target = target;

        CinemachineFollow follow = cmCam.gameObject.AddComponent<CinemachineFollow>();
        follow.FollowOffset = followOffset;

        CinemachineConfiner2D confiner = cmCam.gameObject.AddComponent<CinemachineConfiner2D>();
        confiner.BoundingShape2D = boundsPoly;
        confiner.Damping = 0f;

        var lens = cmCam.Lens;
        lens.ModeOverride = LensSettings.OverrideModes.Orthographic;
        lens.OrthographicSize = orthoSize;
        cmCam.Lens = lens;
    }

    private static void CreateFloorCollider(Transform parent, string name, float minX, float maxX, float surfaceY)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        const float thickness = 3.0f;
        go.transform.position = new Vector3((minX + maxX) * 0.5f, surfaceY - thickness * 0.5f, 0f);
        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.size = new Vector2((maxX - minX) + 4f, thickness);
    }

    private static void CreateWallCollider(Transform parent, string name, float xPos, float centerY, float height)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(xPos, centerY, 0f);
        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.size = new Vector2(1.0f, height);
    }

    private static PolygonCollider2D CreateCameraBoundsPolygon(
        Transform parent, string name, float minX, float maxX, float minY, float maxY)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.layer = LayerMask.NameToLayer("Ignore Raycast");
        PolygonCollider2D poly = go.AddComponent<PolygonCollider2D>();
        poly.isTrigger = true;
        poly.SetPath(0, new Vector2[]
        {
            new Vector2(minX, minY),
            new Vector2(maxX, minY),
            new Vector2(maxX, maxY),
            new Vector2(minX, maxY)
        });
        return poly;
    }

    private static void CreateSpawnPoint(string name, Vector3 position, bool faceRight)
    {
        GameObject go = new GameObject(name);
        go.transform.position = position;
        SceneSpawnPoint sp = go.AddComponent<SceneSpawnPoint>();
        sp.Configure(name.Replace("Spawn_", string.Empty), faceRight);
    }
}
#endif
