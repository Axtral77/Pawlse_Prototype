using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class LoadingManager : MonoBehaviour
{
    private static LoadingManager _instance;
    public static LoadingManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = Object.FindAnyObjectByType<LoadingManager>();
                if (_instance == null)
                {
                    GameObject prefab = Resources.Load<GameObject>("LoadingScreen");
                    if (prefab != null)
                    {
                        GameObject go = Instantiate(prefab);
                        _instance = go.GetComponent<LoadingManager>();
                    }
                }
            }
            return _instance;
        }
        private set { _instance = value; }
    }

    [Header("UI Panels & Canvas")]
    [Tooltip("Root GameObject for the loading screen overlay")]
    [SerializeField] private GameObject loadingScreenPanel;
    [Tooltip("CanvasGroup on the loading screen panel for fade transitions")]
    [SerializeField] private CanvasGroup loadingCanvasGroup;

    [Header("Transition Settings")]
    [Tooltip("Duration in seconds for fade in and fade out")]
    [SerializeField] private float fadeDuration = 0.35f;
    [Tooltip("Minimum time in seconds to show the loading screen for smooth animations")]
    [SerializeField] private float minLoadingTime = 2.2f;

    [Header("Running Dog Animation (Top / Hero)")]
    [SerializeField] private Image runningDogImage;
    [SerializeField] private Sprite[] runningDogSprites;
    [SerializeField] private float dogAnimFPS = 8f;

    [Header("Loading Text Animation")]
    [SerializeField] private Image loadingTextImage;
    [SerializeField] private Sprite[] loadingTextSprites;
    [SerializeField] private float textAnimFPS = 3f;
    [SerializeField] private TextMeshProUGUI progressPercentText;

    [Header("Loading Bar Progression (5 Frames)")]
    [SerializeField] private Image loadingBarImage;
    [SerializeField] private Sprite[] loadingBarSprites;

    [Header("Running Puppy on Loading Bar")]
    [SerializeField] private RectTransform puppyOnBarTransform;
    [SerializeField] private Image puppyOnBarImage;
    [SerializeField] private Sprite[] puppySprites;
    [SerializeField] private float puppyAnimFPS = 8f;
    [SerializeField] private float puppyBarStartX = -96f;
    [SerializeField] private float puppyBarEndX = 68f;
    [Tooltip("If true, dynamically calculates start/end bounds to keep puppy exactly on the bar regardless of resolution or aspect ratio")]
    [SerializeField] private bool autoCalculateBarBounds = true;

    [Header("Rotating Paw Loading Icon")]
    [SerializeField] private Image pawIconImage;
    [SerializeField] private Sprite[] pawIconSprites;
    [SerializeField] private float pawAnimFPS = 6f;

    private Coroutine activeLoadRoutine;
    private bool isLoading = false;

    private void Awake()
    {
        Application.runInBackground = true;

        if (Instance == null)
        {
            Instance = this;
            // Persist across scene loads
            if (transform.parent != null)
            {
                transform.SetParent(null);
            }
            DontDestroyOnLoad(gameObject);
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        if (loadingCanvasGroup == null && loadingScreenPanel != null)
        {
            loadingCanvasGroup = loadingScreenPanel.GetComponent<CanvasGroup>();
        }

        if (loadingScreenPanel != null)
        {
            if (loadingCanvasGroup != null)
            {
                loadingCanvasGroup.alpha = 0f;
                loadingCanvasGroup.blocksRaycasts = false;
            }
            loadingScreenPanel.SetActive(false);
        }
    }

    /// <summary>
    /// Loads the target scene asynchronously displaying the stylized loading transition.
    /// </summary>
    public void LoadScene(string sceneName)
    {
        LoadSceneAsync(sceneName);
    }

    /// <summary>
    /// Loads the target scene asynchronously displaying the stylized loading transition.
    /// </summary>
    public void LoadSceneAsync(string sceneName)
    {
        if (isLoading)
        {
            Debug.LogWarning($"[LoadingManager] Already loading a scene. Ignoring request to load '{sceneName}'.");
            return;
        }

        if (activeLoadRoutine != null)
        {
            StopCoroutine(activeLoadRoutine);
        }

        activeLoadRoutine = StartCoroutine(LoadSceneSequence(sceneName));
    }

    private IEnumerator LoadSceneSequence(string sceneName)
    {
        isLoading = true;

        // 1. Activate panel and prepare for fade-in
        if (loadingScreenPanel != null)
        {
            loadingScreenPanel.SetActive(true);
        }

        if (loadingCanvasGroup != null)
        {
            loadingCanvasGroup.alpha = 0f;
            loadingCanvasGroup.blocksRaycasts = true;
        }

        // 2. Fade In
        float elapsedFade = 0f;
        while (elapsedFade < fadeDuration)
        {
            elapsedFade += Time.unscaledDeltaTime;
            if (loadingCanvasGroup != null)
            {
                loadingCanvasGroup.alpha = Mathf.Clamp01(elapsedFade / fadeDuration);
            }
            yield return null;
        }
        if (loadingCanvasGroup != null)
        {
            loadingCanvasGroup.alpha = 1f;
        }

        // 3. Start asynchronous loading
        AsyncOperation asyncOp = SceneManager.LoadSceneAsync(sceneName);
        if (asyncOp == null)
        {
            Debug.LogError($"[LoadingManager] Failed to start async load for scene: '{sceneName}'. Make sure it is added to Build Settings!");
            isLoading = false;
            if (loadingScreenPanel != null) loadingScreenPanel.SetActive(false);
            yield break;
        }

        asyncOp.allowSceneActivation = false;

        float timer = 0f;
        float displayedProgress = 0f;
        float lastDisplayedProgress = 0f;

        // Animation timers
        float dogAnimTimer = 0f;
        int dogFrame = 0;

        float textAnimTimer = 0f;
        int textFrame = 0;

        float puppyAnimTimer = 0f;
        int puppyFrame = 0;

        float pawAnimTimer = 0f;
        int pawFrame = 0;

        // 4. Loading loop
        while (!asyncOp.isDone)
        {
            timer += Time.unscaledDeltaTime;

            // Unity async progress: 0.0 to 0.9 represents scene loading, 0.9 is fully loaded in memory.
            float realProgress = Mathf.Clamp01(asyncOp.progress / 0.9f);
            // Minimum time progress to ensure transition isn't an instant flash
            float timeProgress = minLoadingTime > 0.01f ? Mathf.Clamp01(timer / minLoadingTime) : 1f;

            // Target progress is bounded by both real load progress and minimum time
            float targetProgress = Mathf.Min(realProgress, timeProgress);
            displayedProgress = Mathf.MoveTowards(displayedProgress, targetProgress, Time.unscaledDeltaTime * 1.5f);

            bool isBarFilling = (displayedProgress > lastDisplayedProgress + 0.0001f) && (displayedProgress < 0.999f);
            lastDisplayedProgress = displayedProgress;

            // Update UI & Sprites
            UpdateLoadingBar(displayedProgress);
            UpdateProgressText(displayedProgress);

            // Animate sprites
            AnimateSprites(ref dogAnimTimer, ref dogFrame,
                           ref textAnimTimer, ref textFrame,
                           ref puppyAnimTimer, ref puppyFrame,
                           ref pawAnimTimer, ref pawFrame,
                           displayedProgress, isBarFilling);

            // Check if load is complete and minimum duration has elapsed
            if (asyncOp.progress >= 0.9f && timer >= minLoadingTime && displayedProgress >= 0.99f)
            {
                // Ensure 100% is displayed and puppy settles at final position
                UpdateLoadingBar(1f);
                UpdateProgressText(1f);
                if (puppyOnBarImage != null && puppySprites != null && puppySprites.Length > 0 && puppySprites[0] != null)
                {
                    puppyOnBarImage.sprite = puppySprites[0];
                }
                yield return new WaitForSecondsRealtime(0.25f);
                asyncOp.allowSceneActivation = true;
            }

            yield return null;
        }

        // Wait a frame for new scene to settle
        yield return null;

        // 5. Fade Out over the loaded scene
        elapsedFade = 0f;
        while (elapsedFade < fadeDuration)
        {
            elapsedFade += Time.unscaledDeltaTime;
            if (loadingCanvasGroup != null)
            {
                loadingCanvasGroup.alpha = Mathf.Clamp01(1f - (elapsedFade / fadeDuration));
            }
            yield return null;
        }

        if (loadingCanvasGroup != null)
        {
            loadingCanvasGroup.alpha = 0f;
            loadingCanvasGroup.blocksRaycasts = false;
        }

        if (loadingScreenPanel != null)
        {
            loadingScreenPanel.SetActive(false);
        }

        isLoading = false;
        activeLoadRoutine = null;
    }

    /// <summary>
    /// Computes the exact start and end horizontal positions for the puppy on the loading bar
    /// based on the bar's actual rendered dimensions.
    /// </summary>
    public void GetBarFillBounds(out float startX, out float endX)
    {
        if (autoCalculateBarBounds && loadingBarImage != null)
        {
            RectTransform barRT = loadingBarImage.rectTransform;
            Rect r = barRT.rect;
            float renderedWidth = r.width;

            // If preserveAspect is enabled, calculate the actual rendered width within the RectTransform
            if (loadingBarImage.preserveAspect && loadingBarImage.sprite != null)
            {
                float spriteAspect = loadingBarImage.sprite.rect.width / Mathf.Max(loadingBarImage.sprite.rect.height, 1f);
                float rectAspect = r.width / Mathf.Max(r.height, 1f);
                if (rectAspect > spriteAspect)
                {
                    renderedWidth = r.height * spriteAspect;
                }
            }

            // In the 180x84 loading bar sprite:
            // Center is at 0.
            // Inner green fill begins at x=20 (-70px from center 90) -> -70f / 180f = -0.38889f of rendered width
            // Inner green fill ends at x=160 (+70px from center 90)  -> +70f / 180f = +0.38889f of rendered width
            // Outer wooden right border is at x=177 (+87px from center 90) -> +0.48333f of rendered width
            float fillLeft = renderedWidth * -0.38889f;
            float fillRight = renderedWidth * 0.38889f;

            // Offset for the puppy so its nose/front stays right at the fill edge and never exceeds the bar
            float puppyOffset = 28f;
            if (puppyOnBarTransform != null)
            {
                puppyOffset = Mathf.Clamp(puppyOnBarTransform.rect.width * 0.35f, 15f, 35f);
            }

            startX = fillLeft;
            endX = fillRight - puppyOffset;
            return;
        }

        startX = puppyBarStartX;
        endX = puppyBarEndX;
    }

    private void UpdateLoadingBar(float progress)
    {
        if (loadingBarImage != null && loadingBarSprites != null && loadingBarSprites.Length > 0)
        {
            // Map 0..1 smoothly across available bar sprites (e.g. 5 progression frames)
            // Using (Length - 1) with RoundToInt ensures 100% frame (4) only appears when progress is actually near 100%
            int index = Mathf.Clamp(Mathf.RoundToInt(progress * (loadingBarSprites.Length - 1)), 0, loadingBarSprites.Length - 1);
            if (loadingBarSprites[index] != null)
            {
                loadingBarImage.sprite = loadingBarSprites[index];
            }
        }

        // Move puppy across the loading bar strictly following the fill
        if (puppyOnBarTransform != null)
        {
            GetBarFillBounds(out float startX, out float endX);
            Vector2 pos = puppyOnBarTransform.anchoredPosition;
            pos.x = Mathf.Lerp(startX, endX, Mathf.Clamp01(progress));
            puppyOnBarTransform.anchoredPosition = pos;
        }
    }

    private void UpdateProgressText(float progress)
    {
        if (progressPercentText != null)
        {
            progressPercentText.text = $"{Mathf.RoundToInt(progress * 100f)}%";
        }
    }

    private void AnimateSprites(ref float dogTimer, ref int dogFrame,
                                ref float textTimer, ref int textFrame,
                                ref float puppyTimer, ref int puppyFrame,
                                ref float pawTimer, ref int pawFrame,
                                float progress, bool isFilling)
    {
        // 1. Running Hero Dog (DO NOT TOUCH - exactly as instructed)
        if (runningDogImage != null && runningDogSprites != null && runningDogSprites.Length > 0)
        {
            dogTimer += Time.unscaledDeltaTime;
            if (dogTimer >= 1f / dogAnimFPS)
            {
                dogTimer = 0f;
                dogFrame = (dogFrame + 1) % runningDogSprites.Length;
                if (runningDogSprites[dogFrame] != null)
                {
                    runningDogImage.sprite = runningDogSprites[dogFrame];
                }
            }
        }

        // 2. Loading Text (animated dots)
        if (loadingTextImage != null && loadingTextSprites != null && loadingTextSprites.Length > 0)
        {
            textTimer += Time.unscaledDeltaTime;
            if (textTimer >= 1f / textAnimFPS)
            {
                textTimer = 0f;
                textFrame = (textFrame + 1) % loadingTextSprites.Length;
                if (loadingTextSprites[textFrame] != null)
                {
                    loadingTextImage.sprite = loadingTextSprites[textFrame];
                }
            }
        }

        // 3. Puppy Running on Bar - follows the filling of the bar!
        if (puppyOnBarImage != null && puppySprites != null && puppySprites.Length > 0)
        {
            // Only play running leg animation while the bar is actively filling up
            if (isFilling && progress < 0.999f)
            {
                puppyTimer += Time.unscaledDeltaTime;
                if (puppyTimer >= 1f / puppyAnimFPS)
                {
                    puppyTimer = 0f;
                    puppyFrame = (puppyFrame + 1) % puppySprites.Length;
                    if (puppySprites[puppyFrame] != null)
                    {
                        puppyOnBarImage.sprite = puppySprites[puppyFrame];
                    }
                }
            }
            else
            {
                // When bar is stationary or 100% full, hold standing pose on the bar
                puppyFrame = 0;
                if (puppySprites[0] != null)
                {
                    puppyOnBarImage.sprite = puppySprites[0];
                }
            }
        }

        // 4. Rotating Paw Icon
        if (pawIconImage != null && pawIconSprites != null && pawIconSprites.Length > 0)
        {
            pawTimer += Time.unscaledDeltaTime;
            if (pawTimer >= 1f / pawAnimFPS)
            {
                pawTimer = 0f;
                pawFrame = (pawFrame + 1) % pawIconSprites.Length;
                if (pawIconSprites[pawFrame] != null)
                {
                    pawIconImage.sprite = pawIconSprites[pawFrame];
                }
            }
        }
    }
}
