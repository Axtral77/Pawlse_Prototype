using Unity.Cinemachine;
using UnityEngine;

/// <summary>
/// Manages the wide extended-foreground park background (Park_Wide_BG), full-width ground collider,
/// invisible left/right movement walls, clean 2D orthographic camera & CinemachineConfiner2D bounds,
/// and deep forest green fallback color.
/// </summary>
public class ParkBoundsController : MonoBehaviour
{
    public const string ParkWideResourcePath = "Environment/Park_Wide_BG";
    public static readonly Color DeepForestGreenFallback = new Color32(0x1E, 0x33, 0x1A, 0xFF);

    [Header("2D Camera Settings")]
    [SerializeField] private float defaultOrthoSize = 5.5f;
    [SerializeField] private Vector3 followOffset2D = new Vector3(0f, 0.6f, -10f);

    [Header("Wide Park Layout")]
    [SerializeField] private SpriteRenderer parkBackgroundRenderer;
    [SerializeField] private float targetWorldWidth = 75.52f;
    [SerializeField] private float parkCenterX = 9.0f;
    [Tooltip("World Y where player and stray animal feet walk along the stone path.")]
    [SerializeField] private float walkingPathSurfaceY = -4.55f;
    [Tooltip("Normalized vertical position of stone path center from bottom of Park_Wide_BG (0..1).")]
    [SerializeField] private float pathCenterNormalizedFromBottom = 0.315f;

    [Header("Computed World Bounds")]
    [SerializeField] private float minX = -28.76f;
    [SerializeField] private float maxX = 46.76f;
    [SerializeField] private float minY = -11.24f;
    [SerializeField] private float maxY = 10.00f;

    private Camera cachedMainCam;
    private CinemachineCamera cachedCmCam;

    public float MinX => minX;
    public float MaxX => maxX;
    public float MinY => minY;
    public float MaxY => maxY;
    public float WalkingPathSurfaceY => walkingPathSurfaceY;

    public static ParkBoundsController EnsureWideParkSetup(Sprite overrideParkSprite = null)
    {
        Sprite parkSprite = overrideParkSprite != null
            ? overrideParkSprite
            : Resources.Load<Sprite>(ParkWideResourcePath);

        ParkBoundsController controller = Object.FindAnyObjectByType<ParkBoundsController>();
        if (controller == null)
        {
            GameObject ctrlGo = GameObject.Find("ParkEnvironmentBounds");
            if (ctrlGo == null)
            {
                ctrlGo = new GameObject("ParkEnvironmentBounds");
            }
            ctrlGo.transform.position = Vector3.zero;
            ctrlGo.transform.rotation = Quaternion.identity;
            ctrlGo.transform.localScale = Vector3.one;

            controller = ctrlGo.GetComponent<ParkBoundsController>();
            if (controller == null)
            {
                controller = ctrlGo.AddComponent<ParkBoundsController>();
            }
        }

        controller.ApplySetup(parkSprite);
        return controller;
    }

    private void LateUpdate()
    {
        // Safety guard: keep 2D orthographic camera strictly un-rotated & undistorted
        if (cachedCmCam != null && cachedCmCam.transform.rotation != Quaternion.identity)
        {
            cachedCmCam.transform.rotation = Quaternion.identity;
        }

        if (cachedMainCam != null)
        {
            if (cachedMainCam.transform.rotation != Quaternion.identity)
                cachedMainCam.transform.rotation = Quaternion.identity;

            if (!cachedMainCam.orthographic)
                cachedMainCam.orthographic = true;
        }
    }

    public void ApplySetup(Sprite parkSprite)
    {
        // 0. Reset Main Camera & CinemachineCamera to clean 2D Orthographic (removes 3D X-pitch distortion!)
        ResetCameraAndCinemachine2D();

        // 1. Place / update Park_Wide_BG SpriteRenderer with strictly UNIFORM scale (localScale.x == localScale.y)
        GameObject bgGo = GameObject.Find("Park_Wide_BG");
        if (bgGo == null)
        {
            bgGo = new GameObject("Park_Wide_BG");
        }

        SpriteRenderer sr = bgGo.GetComponent<SpriteRenderer>();
        if (sr == null)
        {
            sr = bgGo.AddComponent<SpriteRenderer>();
        }

        if (parkSprite != null)
        {
            sr.sprite = parkSprite;
            if (parkSprite.texture != null)
            {
                parkSprite.texture.filterMode = FilterMode.Point;
            }
        }

        sr.sortingOrder = -19;
        sr.color = Color.white;

        // Compute uniform scale from actual sprite bounds so aspect ratio is NEVER squished or stretched
        float spriteW = sr.sprite != null ? sr.sprite.bounds.size.x : 64f;
        float spriteH = sr.sprite != null ? sr.sprite.bounds.size.y : 18f;
        float uniformScale = spriteW > 0.001f ? targetWorldWidth / spriteW : 1.18f;

        float finalWidth = spriteW * uniformScale;
        float finalHeight = spriteH * uniformScale;

        // Align stone walking path center directly to walkingPathSurfaceY (-4.55)
        float pathOffsetBelowCenter = (0.5f - pathCenterNormalizedFromBottom) * finalHeight;
        float centerY = walkingPathSurfaceY + pathOffsetBelowCenter;

        bgGo.transform.position = new Vector3(parkCenterX, centerY, 0f);
        bgGo.transform.rotation = Quaternion.identity;
        bgGo.transform.localScale = new Vector3(uniformScale, uniformScale, 1f);
        parkBackgroundRenderer = sr;

        // Record true world bounds of Park_Wide_BG
        minX = parkCenterX - (finalWidth * 0.5f);
        maxX = parkCenterX + (finalWidth * 0.5f);
        minY = centerY - (finalHeight * 0.5f);
        maxY = centerY + (finalHeight * 0.5f);

        // 2. Non-destructively disable legacy tiled park panels & hide old grass strip visuals
        if (sr.sprite != null)
        {
            DisableLegacyObject("Park_1_0");
            DisableLegacyObject("Park_2_0");
            DisableLegacyObject("Park_3_0");
            DisableLegacyObject("Park_4_0");

            HideLegacyGrassVisual("Grass_0");
            HideLegacyGrassVisual("Grass_0 (1)");
            HideLegacyGrassVisual("Grass_0 (2)");
            HideLegacyGrassVisual("Grass_0 (3)");
        }

        // 3. Full-width solid walking floor collider aligned to walkingPathSurfaceY
        SetupGroundCollider();

        // 4. Invisible left & right boundary walls at full Park_Wide_BG edges
        SetupBoundaryWall("ParkBoundaryWall_Left", minX + 0.35f, centerY, finalHeight + 6f);
        SetupBoundaryWall("ParkBoundaryWall_Right", maxX - 0.35f, centerY, finalHeight + 6f);

        // 5. Configure PlayerMovement horizontal bounds so player walks smoothly end-to-end
        PlayerMovement player = Object.FindAnyObjectByType<PlayerMovement>();
        if (player != null)
        {
            player.SetHorizontalBounds(minX + 1.0f, maxX - 1.0f);
        }

        // 6. Configure CinemachineConfiner2D to confine the un-rotated 2D camera cleanly inside Park_Wide_BG
        SetupCinemachineConfiner();

        // 7. Wire far-right park exit to ShelterExterior & return spawn point
        SetupParkToShelterExit();
    }

    private void SetupParkToShelterExit()
    {
        // Far-right exit trigger leading to ShelterExterior
        Transform existingExit = transform.Find("ParkToShelterExit");
        GameObject exitGo = existingExit != null ? existingExit.gameObject : new GameObject("ParkToShelterExit");
        exitGo.transform.SetParent(transform, false);
        exitGo.transform.position = new Vector3(maxX - 2.4f, walkingPathSurfaceY + 2.4f, 0f);
        exitGo.transform.rotation = Quaternion.identity;
        exitGo.transform.localScale = Vector3.one;

        BoxCollider2D exitBox = exitGo.GetComponent<BoxCollider2D>();
        if (exitBox == null) exitBox = exitGo.AddComponent<BoxCollider2D>();
        exitBox.isTrigger = true;
        exitBox.size = new Vector2(3.6f, 5.4f);

        ShelterDoorTrigger doorTrigger = exitGo.GetComponent<ShelterDoorTrigger>();
        if (doorTrigger == null) doorTrigger = exitGo.AddComponent<ShelterDoorTrigger>();
        doorTrigger.Configure(
            sceneName: "ShelterExterior",
            spawnId: "FromPark",
            prompt: "[E] Animal Shelter  >",
            localPromptOffset: new Vector3(0f, 3.1f, 0f),
            autoTriggerOnWalkIn: false);

        // Return spawn point when player steps back from ShelterExterior to GameScreen
        Transform existingSpawn = transform.Find("Spawn_FromShelterExterior");
        GameObject spawnGo = existingSpawn != null ? existingSpawn.gameObject : new GameObject("Spawn_FromShelterExterior");
        spawnGo.transform.SetParent(transform, false);
        spawnGo.transform.position = new Vector3(maxX - 4.5f, walkingPathSurfaceY + 2.0f, 0f);
        SceneSpawnPoint spawnPoint = spawnGo.GetComponent<SceneSpawnPoint>();
        if (spawnPoint == null) spawnPoint = spawnGo.AddComponent<SceneSpawnPoint>();
        spawnPoint.Configure("FromShelterExterior", shouldFaceRight: false);
    }

    private void ResetCameraAndCinemachine2D()
    {
        // Reset Main Camera to pure 2D Orthographic
        cachedMainCam = Camera.main != null ? Camera.main : Object.FindAnyObjectByType<Camera>();
        if (cachedMainCam != null)
        {
            cachedMainCam.orthographic = true;
            cachedMainCam.orthographicSize = defaultOrthoSize;
            cachedMainCam.rect = new Rect(0f, 0f, 1f, 1f);
            cachedMainCam.backgroundColor = DeepForestGreenFallback;
            cachedMainCam.ResetProjectionMatrix();
            cachedMainCam.ResetAspect();

            cachedMainCam.transform.position = new Vector3(0f, 0f, -10f);
            cachedMainCam.transform.rotation = Quaternion.identity;
            cachedMainCam.transform.localScale = Vector3.one;
        }

        // Reset CinemachineCamera to pure 2D Orthographic and disable 3D CinemachineRotationComposer
        // (CinemachineRotationComposer pitches a 2D camera in 3D, creating a pitch feedback loop with Confiner2D!)
        cachedCmCam = Object.FindAnyObjectByType<CinemachineCamera>();
        if (cachedCmCam != null)
        {
            cachedCmCam.transform.rotation = Quaternion.identity;
            cachedCmCam.transform.localScale = Vector3.one;

            // Disable 3D Aim RotationComposer so the 2D camera ALWAYS looks straight at the XY plane (0, 0, 0)
            CinemachineRotationComposer rotComposer = cachedCmCam.GetComponent<CinemachineRotationComposer>();
            if (rotComposer != null)
            {
                rotComposer.enabled = false;
            }

            // Use clean 2D CinemachineFollow offset instead of 3D rotation framing
            CinemachineFollow follow = cachedCmCam.GetComponent<CinemachineFollow>();
            if (follow != null)
            {
                follow.FollowOffset = followOffset2D;
            }

            var lens = cachedCmCam.Lens;
            lens.ModeOverride = LensSettings.OverrideModes.Orthographic;
            lens.OrthographicSize = defaultOrthoSize;
            lens.Dutch = 0f;
            cachedCmCam.Lens = lens;
        }
    }

    /// <summary>
    /// Clamps a target camera focus position so the camera viewport never shows empty space
    /// past the extended grass foreground (minY), sky (maxY), or left/right park edges.
    /// </summary>
    public Vector3 ClampCameraPosition(Vector3 desiredPos, float orthoHalfHeight, float aspect)
    {
        float halfH = Mathf.Max(0.1f, orthoHalfHeight);
        float halfW = halfH * Mathf.Max(0.5f, aspect);

        float clampedX;
        if (maxX - minX <= halfW * 2f)
        {
            clampedX = (minX + maxX) * 0.5f;
        }
        else
        {
            clampedX = Mathf.Clamp(desiredPos.x, minX + halfW, maxX - halfW);
        }

        float clampedY;
        if (maxY - minY <= halfH * 2f)
        {
            clampedY = (minY + maxY) * 0.5f;
        }
        else
        {
            clampedY = Mathf.Clamp(desiredPos.y, minY + halfH, maxY - halfH);
        }

        return new Vector3(clampedX, clampedY, desiredPos.z);
    }

    private void SetupGroundCollider()
    {
        Transform existing = transform.Find("ParkGroundCollider");
        GameObject groundGo = existing != null ? existing.gameObject : new GameObject("ParkGroundCollider");
        groundGo.transform.SetParent(transform, false);

        float totalW = (maxX - minX) + 4f;
        const float colliderThickness = 3.0f;
        groundGo.transform.position = new Vector3((minX + maxX) * 0.5f, walkingPathSurfaceY - (colliderThickness * 0.5f), 0f);
        groundGo.transform.rotation = Quaternion.identity;
        groundGo.transform.localScale = Vector3.one;

        BoxCollider2D box = groundGo.GetComponent<BoxCollider2D>();
        if (box == null) box = groundGo.AddComponent<BoxCollider2D>();
        box.isTrigger = false;
        box.size = new Vector2(totalW, colliderThickness);
        box.offset = Vector2.zero;
    }

    private void SetupBoundaryWall(string wallName, float worldX, float centerY, float height)
    {
        Transform existing = transform.Find(wallName);
        GameObject wallGo = existing != null ? existing.gameObject : new GameObject(wallName);
        wallGo.transform.SetParent(transform, false);
        wallGo.transform.position = new Vector3(worldX, centerY, 0f);
        wallGo.transform.rotation = Quaternion.identity;
        wallGo.transform.localScale = Vector3.one;

        BoxCollider2D box = wallGo.GetComponent<BoxCollider2D>();
        if (box == null) box = wallGo.AddComponent<BoxCollider2D>();
        box.isTrigger = false;
        box.size = new Vector2(1.0f, height);
        box.offset = Vector2.zero;
    }

    private void SetupCinemachineConfiner()
    {
        Transform existing = transform.Find("ParkCameraBounds");
        GameObject boundsGo = existing != null ? existing.gameObject : new GameObject("ParkCameraBounds");
        boundsGo.transform.SetParent(transform, false);
        boundsGo.transform.position = Vector3.zero;
        boundsGo.transform.rotation = Quaternion.identity;
        boundsGo.transform.localScale = Vector3.one;
        boundsGo.layer = LayerMask.NameToLayer("Ignore Raycast");

        PolygonCollider2D poly = boundsGo.GetComponent<PolygonCollider2D>();
        if (poly == null) poly = boundsGo.AddComponent<PolygonCollider2D>();
        poly.isTrigger = true;
        poly.SetPath(0, new Vector2[]
        {
            new Vector2(minX, minY),
            new Vector2(maxX, minY),
            new Vector2(maxX, maxY),
            new Vector2(minX, maxY)
        });

        CinemachineCamera cmCam = cachedCmCam != null ? cachedCmCam : Object.FindAnyObjectByType<CinemachineCamera>();
        if (cmCam != null)
        {
            CinemachineConfiner2D confiner = cmCam.GetComponent<CinemachineConfiner2D>();
            if (confiner == null)
            {
                confiner = cmCam.gameObject.AddComponent<CinemachineConfiner2D>();
            }
            confiner.BoundingShape2D = poly;
            confiner.Damping = 0f;
            confiner.InvalidateBoundingShapeCache();
        }
    }

    private static void DisableLegacyObject(string objectName)
    {
        GameObject go = GameObject.Find(objectName);
        if (go != null)
        {
            go.SetActive(false);
        }
    }

    private static void HideLegacyGrassVisual(string objectName)
    {
        GameObject go = GameObject.Find(objectName);
        if (go != null)
        {
            SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                sr.enabled = false;
            }
        }
    }
}
