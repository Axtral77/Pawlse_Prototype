using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Controls the opening cutscene flow: monitors narration audio playback,
/// reveals the proceed button upon completion (or skip), and transitions
/// to the Character Selection scene.
/// </summary>
public class OpeningSceneController : MonoBehaviour
{
    [Header("Audio Settings")]
    [Tooltip("The narration audio source to monitor. If unassigned, will search for Narration_1.")]
    [SerializeField] private AudioSource narrationAudio;

    [Tooltip("Fallback safety timeout in seconds in case audio playback state is not detected.")]
    [SerializeField] private float safetyTimeoutSeconds = 35f;

    [Header("UI References")]
    [Tooltip("CanvasGroup controlling the proceed button fade-in and interaction.")]
    [SerializeField] private CanvasGroup buttonCanvasGroup;

    [Tooltip("The button displayed after audio finishes.")]
    [SerializeField] private Button proceedButton;

    [Tooltip("Text on the proceed button.")]
    [SerializeField] private TMP_Text buttonLabel;

    [Tooltip("Optional hint text (e.g., skip instruction during playback).")]
    [SerializeField] private TMP_Text hintText;

    [Header("Navigation Configuration")]
    [Tooltip("Target scene to load upon clicking the button.")]
    [SerializeField] private string targetSceneName = "CharacterSelection";

    [Tooltip("Label displayed on the proceed button.")]
    [SerializeField] private string buttonText = "Continue  ▶";

    [Tooltip("Duration in seconds for the button to fade in.")]
    [SerializeField] private float fadeInDuration = 0.5f;

    [Header("Quality of Life")]
    [Tooltip("Allow pressing Space, Enter, or Escape to skip waiting for narration during playback/testing.")]
    [SerializeField] private bool allowSkipAudio = true;

    private bool hasCompleted = false;
    private bool isTransitioning = false;
    private Coroutine monitorCoroutine;

    private void Awake()
    {
        // Auto-resolve narration audio if unassigned
        if (narrationAudio == null)
        {
            GameObject narrationObj = GameObject.Find("Narration_1");
            if (narrationObj != null)
            {
                narrationAudio = narrationObj.GetComponent<AudioSource>();
            }
            if (narrationAudio == null)
            {
                narrationAudio = Object.FindAnyObjectByType<AudioSource>();
            }
        }

        // Configure button text
        if (buttonLabel != null && !string.IsNullOrEmpty(buttonText))
        {
            buttonLabel.text = buttonText;
        }

        // Configure hint text for skip
        if (hintText != null)
        {
            hintText.text = allowSkipAudio ? "Press [Space] to skip narration" : "";
        }

        // Initial state: button hidden & non-interactable
        if (buttonCanvasGroup != null)
        {
            buttonCanvasGroup.alpha = 0f;
            buttonCanvasGroup.interactable = false;
            buttonCanvasGroup.blocksRaycasts = false;
        }

        if (proceedButton != null)
        {
            proceedButton.interactable = false;
            proceedButton.onClick.RemoveListener(OnProceedClicked);
            proceedButton.onClick.AddListener(OnProceedClicked);
            proceedButton.gameObject.SetActive(false);
        }
    }

    private void Start()
    {
        monitorCoroutine = StartCoroutine(MonitorAudioRoutine());
    }

    private void Update()
    {
        bool skipTriggered = IsSkipKeyPressed();

        // Skip audio before completion if enabled
        if (allowSkipAudio && !hasCompleted && skipTriggered)
        {
            Debug.Log("[OpeningSceneController] Narration skipped by user input.");
            if (narrationAudio != null && narrationAudio.isPlaying)
            {
                narrationAudio.Stop();
            }
            if (monitorCoroutine != null)
            {
                StopCoroutine(monitorCoroutine);
            }
            ShowProceedButton();
            return;
        }

        // Press Space or Enter to proceed once button is shown
        if (hasCompleted && !isTransitioning && skipTriggered)
        {
            OnProceedClicked();
        }
    }

    private bool IsSkipKeyPressed()
    {
#if ENABLE_INPUT_SYSTEM
        if (UnityEngine.InputSystem.Keyboard.current != null)
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb.spaceKey.wasPressedThisFrame ||
                kb.escapeKey.wasPressedThisFrame ||
                kb.enterKey.wasPressedThisFrame ||
                kb.numpadEnterKey.wasPressedThisFrame)
            {
                return true;
            }
        }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Space) ||
            Input.GetKeyDown(KeyCode.Escape) ||
            Input.GetKeyDown(KeyCode.Return) ||
            Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            return true;
        }
#endif
        return false;
    }

    private IEnumerator MonitorAudioRoutine()
    {
        // 1. Allow up to 2 seconds for AudioSource to begin playback (in case PlayOnAwake buffers)
        float startupTimer = 0f;
        while (narrationAudio != null && !narrationAudio.isPlaying && startupTimer < 2.0f)
        {
            startupTimer += Time.deltaTime;
            yield return null;
        }

        // Determine safety timeout dynamically based on clip length if available
        float maxTimeout = (narrationAudio != null && narrationAudio.clip != null)
            ? (narrationAudio.clip.length + 3f)
            : safetyTimeoutSeconds;

        // 2. Wait while the audio is playing
        float elapsedTimer = 0f;
        if (narrationAudio != null && narrationAudio.isPlaying)
        {
            while (narrationAudio != null && narrationAudio.isPlaying && elapsedTimer < maxTimeout)
            {
                elapsedTimer += Time.deltaTime;
                yield return null;
            }
        }
        else if (narrationAudio != null && narrationAudio.clip != null)
        {
            // Fallback: wait for clip duration
            yield return new WaitForSeconds(narrationAudio.clip.length);
        }
        else
        {
            // Safe fallback if audio source is missing
            yield return new WaitForSeconds(2.0f);
        }

        ShowProceedButton();
    }

    /// <summary>
    /// Displays the proceed button with a smooth fade-in animation.
    /// </summary>
    public void ShowProceedButton()
    {
        if (hasCompleted) return;
        hasCompleted = true;

        if (hintText != null)
        {
            hintText.text = "Click to proceed or press [Space]";
        }

        if (proceedButton != null)
        {
            proceedButton.gameObject.SetActive(true);
        }

        StartCoroutine(FadeInButtonSequence());
    }

    private IEnumerator FadeInButtonSequence()
    {
        if (buttonCanvasGroup != null)
        {
            float elapsed = 0f;
            buttonCanvasGroup.alpha = 0f;
            buttonCanvasGroup.interactable = false;
            buttonCanvasGroup.blocksRaycasts = false;

            while (elapsed < fadeInDuration)
            {
                elapsed += Time.deltaTime;
                buttonCanvasGroup.alpha = Mathf.Clamp01(elapsed / fadeInDuration);
                yield return null;
            }

            buttonCanvasGroup.alpha = 1f;
            buttonCanvasGroup.interactable = true;
            buttonCanvasGroup.blocksRaycasts = true;
        }

        if (proceedButton != null)
        {
            proceedButton.interactable = true;
        }

        StartCoroutine(ButtonPulseAnimation());
    }

    private IEnumerator ButtonPulseAnimation()
    {
        if (proceedButton == null) yield break;

        Transform btnTransform = proceedButton.transform;
        Vector3 baseScale = Vector3.one;

        while (!isTransitioning)
        {
            float pulse = 1f + Mathf.Sin(Time.time * 3f) * 0.035f;
            btnTransform.localScale = baseScale * pulse;
            yield return null;
        }
    }

    /// <summary>
    /// Called when the player clicks the proceed button or presses Space/Enter.
    /// </summary>
    public void OnProceedClicked()
    {
        if (isTransitioning) return;
        isTransitioning = true;

        if (proceedButton != null)
        {
            proceedButton.interactable = false;
        }

        Debug.Log($"[OpeningSceneController] Proceeding to scene: '{targetSceneName}'");

        if (LoadingManager.Instance != null)
        {
            LoadingManager.Instance.LoadScene(targetSceneName);
        }
        else
        {
            SceneManager.LoadScene(targetSceneName);
        }
    }
}
