using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Persistent full-screen fade transition manager (0.35s fade out -> load scene -> spawn placement -> 0.35s fade in).
/// Temporarily pauses PlayerMovement during transitions and warps Cinemachine cleanly without camera whip.
/// </summary>
public class SceneTransitionManager : MonoBehaviour
{
    public static SceneTransitionManager Instance { get; private set; }

    [Header("Fade Settings")]
    [SerializeField] private float fadeOutDuration = 0.35f;
    [SerializeField] private float fadeInDuration = 0.35f;
    [SerializeField] private Color fadeColor = Color.black;

    private Canvas fadeCanvas;
    private CanvasGroup fadeCanvasGroup;
    private bool isTransitioning;

    public bool IsTransitioning => isTransitioning;

    public static SceneTransitionManager EnsureInstance()
    {
        if (Instance != null)
        {
            return Instance;
        }

        SceneTransitionManager existing = Object.FindAnyObjectByType<SceneTransitionManager>();
        if (existing != null)
        {
            Instance = existing;
            DontDestroyOnLoad(existing.gameObject);
            existing.EnsureFadeOverlay();
            return existing;
        }

        GameObject go = new GameObject("SceneTransitionManager");
        Instance = go.AddComponent<SceneTransitionManager>();
        DontDestroyOnLoad(go);
        return Instance;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        EnsureFadeOverlay();
    }

    public bool TransitionToScene(string targetSceneName, string targetSpawnId = "", PlayerMovement activePlayer = null)
    {
        if (isTransitioning || string.IsNullOrEmpty(targetSceneName))
        {
            return false;
        }

        if (!Application.CanStreamedLevelBeLoaded(targetSceneName))
        {
            Debug.LogWarning($"[SceneTransitionManager] Scene '{targetSceneName}' is not in Unity Build Settings yet! Run 'Tools > Pawlse > Build Shelter Scenes & Register Build Settings' in Unity Editor.");
            return false;
        }

        EnsureFadeOverlay();
        StartCoroutine(TransitionRoutine(targetSceneName, targetSpawnId, activePlayer));
        return true;
    }

    private IEnumerator TransitionRoutine(string targetSceneName, string targetSpawnId, PlayerMovement departingPlayer)
    {
        isTransitioning = true;

        // 1. Pause player movement cleanly
        if (departingPlayer == null)
        {
            departingPlayer = Object.FindAnyObjectByType<PlayerMovement>();
        }
        if (departingPlayer != null)
        {
            departingPlayer.SetMovementEnabled(false);
        }

        // 2. Smooth 0.35s fade-out to black
        yield return FadeCanvasRoutine(0f, 1f, fadeOutDuration);

        // 3. Load target scene
        AsyncOperation loadOp = SceneManager.LoadSceneAsync(targetSceneName, LoadSceneMode.Single);
        if (loadOp != null)
        {
            while (!loadOp.isDone)
            {
                yield return null;
            }
        }

        // Wait one frame for Awake/Start and runtime scene setup
        yield return null;

        // 4. Locate player in destination scene, keep movement paused, and move to matching SceneSpawnPoint
        PlayerMovement arrivingPlayer = Object.FindAnyObjectByType<PlayerMovement>();
        if (arrivingPlayer != null)
        {
            arrivingPlayer.SetMovementEnabled(false);
            PlacePlayerAtSpawnPoint(arrivingPlayer, targetSpawnId);
        }

        // Wait one physics/camera frame so Cinemachine confiner settles cleanly while screen is still black
        yield return null;

        // 5. Smooth 0.35s fade-in from black
        yield return FadeCanvasRoutine(1f, 0f, fadeInDuration);

        // 6. Resume player movement
        if (arrivingPlayer != null)
        {
            arrivingPlayer.SetMovementEnabled(true);
        }

        isTransitioning = false;
    }

    private static void PlacePlayerAtSpawnPoint(PlayerMovement player, string targetSpawnId)
    {
        if (player == null || string.IsNullOrEmpty(targetSpawnId))
        {
            return;
        }

        SceneSpawnPoint[] spawnPoints = Object.FindObjectsByType<SceneSpawnPoint>();
        SceneSpawnPoint match = null;
        foreach (SceneSpawnPoint sp in spawnPoints)
        {
            if (sp != null && string.Equals(sp.SpawnId, targetSpawnId, System.StringComparison.OrdinalIgnoreCase))
            {
                match = sp;
                break;
            }
        }

        if (match == null)
        {
            return;
        }

        Vector3 oldPos = player.transform.position;
        Vector3 newPos = match.transform.position;
        player.transform.position = newPos;

        Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
        }

        SpriteRenderer sr = player.GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            sr.flipX = !match.FaceRight;
        }

        // Notify CinemachineCamera of warp so it snaps cleanly without panning across the scene
        CinemachineCamera cmCam = Object.FindAnyObjectByType<CinemachineCamera>();
        if (cmCam != null)
        {
            cmCam.OnTargetObjectWarped(player.transform, newPos - oldPos);
        }
    }

    private IEnumerator FadeCanvasRoutine(float fromAlpha, float toAlpha, float duration)
    {
        EnsureFadeOverlay();
        fadeCanvas.gameObject.SetActive(true);
        fadeCanvasGroup.blocksRaycasts = true;
        fadeCanvasGroup.alpha = fromAlpha;

        float elapsed = 0f;
        float dur = Mathf.Max(0.01f, duration);
        while (elapsed < dur)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / dur);
            fadeCanvasGroup.alpha = Mathf.Lerp(fromAlpha, toAlpha, t);
            yield return null;
        }

        fadeCanvasGroup.alpha = toAlpha;
        if (Mathf.Approximately(toAlpha, 0f))
        {
            fadeCanvasGroup.blocksRaycasts = false;
            fadeCanvas.gameObject.SetActive(false);
        }
    }

    private void EnsureFadeOverlay()
    {
        if (fadeCanvas != null && fadeCanvasGroup != null)
        {
            return;
        }

        GameObject canvasGo = new GameObject("FadeTransitionCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);

        fadeCanvas = canvasGo.GetComponent<Canvas>();
        fadeCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        fadeCanvas.sortingOrder = 999;

        CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        GameObject imgGo = new GameObject("BlackFadeOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        imgGo.transform.SetParent(canvasGo.transform, false);

        RectTransform rt = imgGo.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        Image img = imgGo.GetComponent<Image>();
        img.color = fadeColor;
        img.raycastTarget = true;

        fadeCanvasGroup = imgGo.GetComponent<CanvasGroup>();
        fadeCanvasGroup.alpha = 0f;
        fadeCanvasGroup.blocksRaycasts = false;

        canvasGo.SetActive(false);
    }
}
