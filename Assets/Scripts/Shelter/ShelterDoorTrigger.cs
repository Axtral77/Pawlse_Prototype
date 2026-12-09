using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Interactable 2D door/exit trigger implementing IInteractable.
/// Shows a crisp floating world-space prompt (e.g. "[E] Enter Shelter" or "[E] Exit Shelter")
/// when the player walks into the trigger zone and transitions scenes smoothly via SceneTransitionManager.
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public class ShelterDoorTrigger : MonoBehaviour, IInteractable
{
    [Header("Transition Destination")]
    [SerializeField] private string targetSceneName = "ShelterInterior";
    [SerializeField] private string targetSpawnId = "InteriorEntrance";
    [Tooltip("If true, walking into the trigger transitions immediately (useful for park edges). If false, player presses E.")]
    [SerializeField] private bool triggerOnWalkIn;

    [Header("Floating Interaction Prompt")]
    [SerializeField] private string promptText = "[E] Enter Shelter";
    [SerializeField] private Vector3 promptLocalOffset = new Vector3(0f, 3.0f, 0f);
    [SerializeField] private GameObject customPromptObject;
    [SerializeField] private float bobAmplitude = 0.08f;
    [SerializeField] private float bobSpeed = 3.2f;

    private bool playerInRange;
    private PlayerMovement nearbyPlayer;
    private GameObject runtimePromptObject;
    private Vector3 promptBaseLocalPos;

    public string TargetSceneName => targetSceneName;
    public string TargetSpawnId => targetSpawnId;

    public void Configure(
        string sceneName,
        string spawnId,
        string prompt,
        Vector3 localPromptOffset,
        bool autoTriggerOnWalkIn = false)
    {
        targetSceneName = sceneName;
        targetSpawnId = spawnId;
        promptText = prompt;
        promptLocalOffset = localPromptOffset;
        triggerOnWalkIn = autoTriggerOnWalkIn;
    }

    private void Awake()
    {
        BoxCollider2D box = GetComponent<BoxCollider2D>();
        if (box != null)
        {
            box.isTrigger = true;
        }
    }

    private void Start()
    {
        EnsurePromptExists();
        SetPromptVisible(false);
    }

    private void Update()
    {
        if (!playerInRange)
        {
            return;
        }

        // Gentle vertical bob for the floating prompt
        GameObject activePrompt = GetActivePromptObject();
        if (activePrompt != null && activePrompt.activeSelf)
        {
            float bobY = Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
            activePrompt.transform.localPosition = promptBaseLocalPos + new Vector3(0f, bobY, 0f);
        }

        if (!triggerOnWalkIn && Input.GetKeyDown(KeyCode.E) && CanInteract())
        {
            Interact();
        }
    }

    public bool CanInteract()
    {
        if (!playerInRange) return false;
        if (SceneTransitionManager.Instance != null && SceneTransitionManager.Instance.IsTransitioning) return false;
        if (AnimalEncounterManager.Instance != null && AnimalEncounterManager.Instance.IsEncounterActive) return false;
        return !string.IsNullOrEmpty(targetSceneName);
    }

    public void Interact()
    {
        if (!CanInteract()) return;

        SetPromptVisible(false);
        SceneTransitionManager.EnsureInstance().TransitionToScene(targetSceneName, targetSpawnId, nearbyPlayer);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        playerInRange = true;
        nearbyPlayer = other.GetComponent<PlayerMovement>();

        if (triggerOnWalkIn)
        {
            if (CanInteract())
            {
                Interact();
            }
        }
        else
        {
            EnsurePromptExists();
            SetPromptVisible(true);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        playerInRange = false;
        nearbyPlayer = null;
        SetPromptVisible(false);
    }

    private GameObject GetActivePromptObject()
    {
        return customPromptObject != null ? customPromptObject : runtimePromptObject;
    }

    private void SetPromptVisible(bool visible)
    {
        GameObject prompt = GetActivePromptObject();
        if (prompt != null)
        {
            prompt.SetActive(visible);
        }
    }

    private void EnsurePromptExists()
    {
        if (customPromptObject != null)
        {
            promptBaseLocalPos = customPromptObject.transform.localPosition;
            return;
        }

        if (runtimePromptObject != null)
        {
            return;
        }

        // Build a crisp cozy world-space floating prompt pill: dark wood + tan border + gold/cream text
        GameObject canvasGo = new GameObject("FloatingDoorPrompt", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasGo.transform.SetParent(transform, false);
        canvasGo.transform.localPosition = promptLocalOffset;
        canvasGo.transform.localRotation = Quaternion.identity;
        canvasGo.transform.localScale = new Vector3(0.014f, 0.014f, 1f);

        Canvas worldCanvas = canvasGo.GetComponent<Canvas>();
        worldCanvas.renderMode = RenderMode.WorldSpace;
        worldCanvas.sortingLayerName = "Default";
        worldCanvas.sortingOrder = 50;

        RectTransform canvasRt = canvasGo.GetComponent<RectTransform>();
        canvasRt.sizeDelta = new Vector2(320f, 64f);

        // Outer tan wood border
        GameObject borderGo = new GameObject("Border", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        borderGo.transform.SetParent(canvasGo.transform, false);
        RectTransform borderRt = borderGo.GetComponent<RectTransform>();
        borderRt.anchorMin = Vector2.zero;
        borderRt.anchorMax = Vector2.one;
        borderRt.offsetMin = Vector2.zero;
        borderRt.offsetMax = Vector2.zero;
        Image borderImg = borderGo.GetComponent<Image>();
        borderImg.color = new Color(0.86f, 0.70f, 0.44f, 1f);

        // Inner espresso fill
        GameObject bgGo = new GameObject("Fill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        bgGo.transform.SetParent(borderGo.transform, false);
        RectTransform bgRt = bgGo.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = new Vector2(4f, 4f);
        bgRt.offsetMax = new Vector2(-4f, -4f);
        Image bgImg = bgGo.GetComponent<Image>();
        bgImg.color = new Color(0.18f, 0.11f, 0.08f, 0.96f);

        // Crisp TMP text
        GameObject txtGo = new GameObject("PromptLabel", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        txtGo.transform.SetParent(bgGo.transform, false);
        RectTransform txtRt = txtGo.GetComponent<RectTransform>();
        txtRt.anchorMin = Vector2.zero;
        txtRt.anchorMax = Vector2.one;
        txtRt.offsetMin = new Vector2(12f, 4f);
        txtRt.offsetMax = new Vector2(-12f, -4f);

        TextMeshProUGUI tmp = txtGo.GetComponent<TextMeshProUGUI>();
        TMP_FontAsset sharedFont = Resources.Load<TMP_FontAsset>(EncounterUIManager.SharedPixelFontResourcePath);
        if (sharedFont != null)
        {
            tmp.font = sharedFont;
        }
        else if (TMP_Settings.defaultFontAsset != null)
        {
            tmp.font = TMP_Settings.defaultFontAsset;
        }

        tmp.text = promptText;
        tmp.fontSize = 26;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = new Color(1.00f, 0.95f, 0.84f, 1f);
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;

        runtimePromptObject = canvasGo;
        promptBaseLocalPos = promptLocalOffset;
        runtimePromptObject.SetActive(false);
    }
}
