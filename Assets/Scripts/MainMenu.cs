using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    public const string SaveExistsKey = "SaveExists";
    public const string IsLoadingSaveKey = "IsLoadingSave";
    public const string MasterVolumeKey = "MasterVolume";
    public const string AudioMutedKey = "AudioMuted";
    public const string FullscreenKey = "Fullscreen";

    [Header("Scene Configuration")]
    [Tooltip("The opening cutscene / intro scene for New Game")]
    [SerializeField] private string nextSceneName = "OpeningScene";
    [Tooltip("The gameplay scene for Load Game")]
    [SerializeField] private string gameSceneName = "GameScreen";

    [Header("Optional Pre-built Modal Panels (Auto-created if left empty)")]
    [SerializeField] private GameObject howToPlayPanel;
    [SerializeField] private GameObject optionsPanel;
    [SerializeField] private GameObject quitConfirmPanel;
    [SerializeField] private GameObject noSaveNoticePanel;

    [Header("UI Styling Assets (Optional)")]
    [SerializeField] private Canvas targetCanvas;
    [SerializeField] private Sprite goldButtonSprite;
    [SerializeField] private Sprite brownButtonSprite;
    [SerializeField] private Sprite dogIconSprite;
    [SerializeField] private Sprite pawIconSprite;
    [SerializeField] private TMP_FontAsset uiFont;

    [Header("Quit Confirmation Copy")]
    [SerializeField] private string quitTitle = "LEAVE THE SHELTER?";
    [TextArea(2, 4)]
    [SerializeField] private string quitMessage = "Are you sure you want to quit?\nThe strays will miss you.";

    // Runtime references for Options controls
    private Slider masterVolumeSlider;
    private TMP_Text masterVolumeValueText;
    private Toggle muteToggle;
    private Toggle fullscreenToggle;
    private bool isUpdatingOptionsUI;

    // Color palette matching Pawlse: Rescue Hero's wooden & gold pixel-art UI
    private static readonly Color BackdropColor = new Color(0.05f, 0.04f, 0.07f, 0.72f);
    private static readonly Color OuterBorderColor = new Color(0.24f, 0.11f, 0.04f, 1f);
    private static readonly Color GoldTrimColor = new Color(0.95f, 0.74f, 0.25f, 1f);
    private static readonly Color WoodPanelColor = new Color(0.36f, 0.20f, 0.10f, 0.98f);
    private static readonly Color InnerCardColor = new Color(0.25f, 0.13f, 0.06f, 0.92f);
    private static readonly Color TitleTextColor = new Color(1f, 0.87f, 0.42f, 1f);
    private static readonly Color BodyTextColor = new Color(0.98f, 0.94f, 0.86f, 1f);
    private static readonly Color AccentTextColor = new Color(1f, 0.80f, 0.34f, 1f);
    private static readonly Color GoldBtnTextColor = new Color(0.24f, 0.11f, 0.03f, 1f);
    private static readonly Color BrownBtnTextColor = new Color(1f, 0.89f, 0.56f, 1f);

    private void Awake()
    {
        ApplySavedSettings();

        if (targetCanvas == null)
        {
            GameObject canvasObj = GameObject.Find("Canvas");
            if (canvasObj != null)
            {
                targetCanvas = canvasObj.GetComponent<Canvas>();
            }
            if (targetCanvas == null)
            {
                targetCanvas = FindAnyObjectByType<Canvas>();
            }
        }

        if (uiFont == null)
        {
            uiFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            if (uiFont == null)
            {
                uiFont = TMP_Settings.defaultFontAsset;
            }
        }

        EnsureModalPanelsExist();
        CloseAllModals();
    }

    private void Update()
    {
        // Allow pressing Escape to close any open modal dialog
        if (Input.GetKeyDown(KeyCode.Escape) && IsAnyModalOpen())
        {
            CloseAllModals();
        }
    }

    // -------------------------------------------------------------------------
    // Main Title Screen Button Callbacks
    // -------------------------------------------------------------------------

    public void OnNewGameClicked()
    {
        CloseAllModals();
        PlayerPrefs.SetInt(IsLoadingSaveKey, 0);
        PlayerPrefs.Save();

        LoadSceneWithTransition(nextSceneName);
    }

    public void OnLoadGameClicked()
    {
        CloseAllModals();

        if (!HasSavedGame())
        {
            if (noSaveNoticePanel != null)
            {
                noSaveNoticePanel.SetActive(true);
                noSaveNoticePanel.transform.SetAsLastSibling();
            }
            return;
        }

        PlayerPrefs.SetInt(IsLoadingSaveKey, 1);
        PlayerPrefs.Save();

        LoadSceneWithTransition(gameSceneName);
    }

    public void OnHowToPlayClicked()
    {
        CloseAllModals();
        if (howToPlayPanel != null)
        {
            howToPlayPanel.SetActive(true);
            howToPlayPanel.transform.SetAsLastSibling();
        }
    }

    public void OnOptionsClicked()
    {
        CloseAllModals();
        RefreshOptionsUI();
        if (optionsPanel != null)
        {
            optionsPanel.SetActive(true);
            optionsPanel.transform.SetAsLastSibling();
        }
    }

    public void OnQuitClicked()
    {
        CloseAllModals();
        if (quitConfirmPanel != null)
        {
            quitConfirmPanel.SetActive(true);
            quitConfirmPanel.transform.SetAsLastSibling();
        }
        else
        {
            ConfirmQuit();
        }
    }

    public void ConfirmQuit()
    {
        Debug.Log("[MainMenu] Game Quit confirmed by player.");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void CancelQuit()
    {
        CloseAllModals();
    }

    public void CloseAllModals()
    {
        if (howToPlayPanel != null) howToPlayPanel.SetActive(false);
        if (optionsPanel != null) optionsPanel.SetActive(false);
        if (quitConfirmPanel != null) quitConfirmPanel.SetActive(false);
        if (noSaveNoticePanel != null) noSaveNoticePanel.SetActive(false);
    }

    public bool IsAnyModalOpen()
    {
        return (howToPlayPanel != null && howToPlayPanel.activeSelf) ||
               (optionsPanel != null && optionsPanel.activeSelf) ||
               (quitConfirmPanel != null && quitConfirmPanel.activeSelf) ||
               (noSaveNoticePanel != null && noSaveNoticePanel.activeSelf);
    }

    public static bool HasSavedGame()
    {
        return PlayerPrefs.GetInt(SaveExistsKey, 0) == 1 ||
               PlayerPrefs.HasKey(PlayerCharacterLoader.SelectedCharacterKey);
    }

    private void LoadSceneWithTransition(string sceneName)
    {
        if (LoadingManager.Instance != null)
        {
            LoadingManager.Instance.LoadScene(sceneName);
        }
        else
        {
            SceneManager.LoadScene(sceneName);
        }
    }

    // -------------------------------------------------------------------------
    // Options & Persisted Settings
    // -------------------------------------------------------------------------

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void InitializeSavedSettingsOnBoot()
    {
        ApplySavedSettings();
    }

    public static void ApplySavedSettings()
    {
        float savedVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MasterVolumeKey, 1f));
        bool isMuted = PlayerPrefs.GetInt(AudioMutedKey, 0) == 1;
        AudioListener.volume = isMuted ? 0f : savedVolume;

        if (PlayerPrefs.HasKey(FullscreenKey))
        {
            bool wantsFullscreen = PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) == 1;
            Screen.fullScreen = wantsFullscreen;
        }
    }

    private void RefreshOptionsUI()
    {
        isUpdatingOptionsUI = true;

        float savedVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MasterVolumeKey, 1f));
        bool isMuted = PlayerPrefs.GetInt(AudioMutedKey, 0) == 1;
        bool isFullscreen = PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) == 1;

        if (masterVolumeSlider != null)
        {
            masterVolumeSlider.SetValueWithoutNotify(savedVolume);
        }

        if (masterVolumeValueText != null)
        {
            masterVolumeValueText.text = isMuted ? "MUTED" : $"{Mathf.RoundToInt(savedVolume * 100f)}%";
        }

        if (muteToggle != null)
        {
            muteToggle.SetIsOnWithoutNotify(isMuted);
        }

        if (fullscreenToggle != null)
        {
            fullscreenToggle.SetIsOnWithoutNotify(isFullscreen);
        }

        isUpdatingOptionsUI = false;
    }

    private void OnMasterVolumeChanged(float value)
    {
        if (isUpdatingOptionsUI) return;

        float clamped = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(MasterVolumeKey, clamped);

        // Moving the slider above 0 automatically unmutes
        if (clamped > 0.001f && PlayerPrefs.GetInt(AudioMutedKey, 0) == 1)
        {
            PlayerPrefs.SetInt(AudioMutedKey, 0);
            if (muteToggle != null) muteToggle.SetIsOnWithoutNotify(false);
        }

        PlayerPrefs.Save();
        ApplySavedSettings();

        if (masterVolumeValueText != null)
        {
            bool isMuted = PlayerPrefs.GetInt(AudioMutedKey, 0) == 1;
            masterVolumeValueText.text = isMuted ? "MUTED" : $"{Mathf.RoundToInt(clamped * 100f)}%";
        }
    }

    private void OnMuteToggled(bool muted)
    {
        if (isUpdatingOptionsUI) return;

        PlayerPrefs.SetInt(AudioMutedKey, muted ? 1 : 0);
        PlayerPrefs.Save();
        ApplySavedSettings();

        if (masterVolumeValueText != null)
        {
            float savedVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MasterVolumeKey, 1f));
            masterVolumeValueText.text = muted ? "MUTED" : $"{Mathf.RoundToInt(savedVolume * 100f)}%";
        }
    }

    private void OnFullscreenToggled(bool fullscreen)
    {
        if (isUpdatingOptionsUI) return;

        PlayerPrefs.SetInt(FullscreenKey, fullscreen ? 1 : 0);
        PlayerPrefs.Save();
        Screen.fullScreen = fullscreen;
    }

    private void OnResetOptionsClicked()
    {
        PlayerPrefs.SetFloat(MasterVolumeKey, 1f);
        PlayerPrefs.SetInt(AudioMutedKey, 0);
        PlayerPrefs.SetInt(FullscreenKey, 1);
        PlayerPrefs.Save();
        ApplySavedSettings();
        RefreshOptionsUI();
    }

    // -------------------------------------------------------------------------
    // Modal Popup Builders (Wood & Gold Pixel-Art Theme)
    // -------------------------------------------------------------------------

    private void EnsureModalPanelsExist()
    {
        if (targetCanvas == null)
        {
            Debug.LogWarning("[MainMenu] No Canvas found; cannot build modal panels.");
            return;
        }

        if (howToPlayPanel == null)
        {
            howToPlayPanel = BuildHowToPlayPanel(targetCanvas.transform);
        }

        if (optionsPanel == null)
        {
            optionsPanel = BuildOptionsPanel(targetCanvas.transform);
        }

        if (quitConfirmPanel == null)
        {
            quitConfirmPanel = BuildQuitConfirmPanel(targetCanvas.transform);
        }

        if (noSaveNoticePanel == null)
        {
            noSaveNoticePanel = BuildNoSaveNoticePanel(targetCanvas.transform);
        }
    }

    private GameObject BuildModalBase(Transform parent, string panelName, Vector2 boxSize, string headerTitle, out RectTransform contentArea)
    {
        // Full-screen dimmed backdrop (blocks clicks behind the modal)
        GameObject backdrop = CreateUIObject(panelName, parent);
        RectTransform backdropRT = backdrop.GetComponent<RectTransform>();
        backdropRT.anchorMin = Vector2.zero;
        backdropRT.anchorMax = Vector2.one;
        backdropRT.offsetMin = Vector2.zero;
        backdropRT.offsetMax = Vector2.zero;

        Image backdropImg = backdrop.AddComponent<Image>();
        backdropImg.color = BackdropColor;
        backdropImg.raycastTarget = true;

        // Clicking outside the modal box closes it
        Button backdropBtn = backdrop.AddComponent<Button>();
        backdropBtn.transition = Selectable.Transition.None;
        backdropBtn.onClick.AddListener(CloseAllModals);

        // Outer dark border frame
        GameObject outerFrame = CreateUIObject("DialogFrameOuter", backdrop.transform);
        RectTransform outerRT = outerFrame.GetComponent<RectTransform>();
        outerRT.anchorMin = new Vector2(0.5f, 0.5f);
        outerRT.anchorMax = new Vector2(0.5f, 0.5f);
        outerRT.pivot = new Vector2(0.5f, 0.5f);
        outerRT.sizeDelta = boxSize + new Vector2(20f, 20f);
        outerRT.anchoredPosition = Vector2.zero;
        Image outerImg = outerFrame.AddComponent<Image>();
        outerImg.color = OuterBorderColor;
        outerImg.raycastTarget = true; // Absorbs clicks inside the dialog

        // Gold trim layer
        GameObject goldTrim = CreateUIObject("DialogFrameGold", outerFrame.transform);
        RectTransform goldRT = goldTrim.GetComponent<RectTransform>();
        goldRT.anchorMin = Vector2.zero;
        goldRT.anchorMax = Vector2.one;
        goldRT.offsetMin = new Vector2(6f, 6f);
        goldRT.offsetMax = new Vector2(-6f, -6f);
        Image goldImg = goldTrim.AddComponent<Image>();
        goldImg.color = GoldTrimColor;
        goldImg.raycastTarget = false;

        // Warm wooden interior panel
        GameObject woodPanel = CreateUIObject("DialogPanel", goldTrim.transform);
        RectTransform woodRT = woodPanel.GetComponent<RectTransform>();
        woodRT.anchorMin = Vector2.zero;
        woodRT.anchorMax = Vector2.one;
        woodRT.offsetMin = new Vector2(6f, 6f);
        woodRT.offsetMax = new Vector2(-6f, -6f);
        Image woodImg = woodPanel.AddComponent<Image>();
        woodImg.color = WoodPanelColor;
        woodImg.raycastTarget = true;

        // Header banner bar
        GameObject headerBar = CreateUIObject("HeaderBar", woodPanel.transform);
        RectTransform headerRT = headerBar.GetComponent<RectTransform>();
        headerRT.anchorMin = new Vector2(0f, 1f);
        headerRT.anchorMax = new Vector2(1f, 1f);
        headerRT.pivot = new Vector2(0.5f, 1f);
        headerRT.anchoredPosition = new Vector2(0f, -14f);
        headerRT.sizeDelta = new Vector2(-36f, 66f);
        Image headerBg = headerBar.AddComponent<Image>();
        headerBg.color = InnerCardColor;
        headerBg.raycastTarget = false;

        // Optional paw accent on header left
        if (pawIconSprite != null)
        {
            GameObject pawObj = CreateUIObject("HeaderPawIcon", headerBar.transform);
            RectTransform pawRT = pawObj.GetComponent<RectTransform>();
            pawRT.anchorMin = new Vector2(0f, 0.5f);
            pawRT.anchorMax = new Vector2(0f, 0.5f);
            pawRT.pivot = new Vector2(0f, 0.5f);
            pawRT.anchoredPosition = new Vector2(16f, 0f);
            pawRT.sizeDelta = new Vector2(44f, 44f);
            Image pawImg = pawObj.AddComponent<Image>();
            pawImg.sprite = pawIconSprite;
            pawImg.preserveAspect = true;
            pawImg.raycastTarget = false;
        }

        // Header title text
        TMP_Text titleTMP = CreateText("HeaderTitle", headerBar.transform, headerTitle, 34f, FontStyles.Bold, TitleTextColor, TextAlignmentOptions.Center);
        RectTransform titleRT = titleTMP.rectTransform;
        titleRT.anchorMin = Vector2.zero;
        titleRT.anchorMax = Vector2.one;
        titleRT.offsetMin = new Vector2(64f, 4f);
        titleRT.offsetMax = new Vector2(-64f, -4f);

        // Content container below header
        GameObject contentObj = CreateUIObject("ContentArea", woodPanel.transform);
        contentArea = contentObj.GetComponent<RectTransform>();
        contentArea.anchorMin = Vector2.zero;
        contentArea.anchorMax = Vector2.one;
        contentArea.offsetMin = new Vector2(28f, 24f);
        contentArea.offsetMax = new Vector2(-28f, -94f);

        return backdrop;
    }

    private GameObject BuildHowToPlayPanel(Transform parent)
    {
        GameObject panel = BuildModalBase(parent, "HowToPlayPanel", new Vector2(820f, 560f), "HOW TO PLAY", out RectTransform content);

        // Instructions container card
        GameObject card = CreateUIObject("InstructionsCard", content);
        RectTransform cardRT = card.GetComponent<RectTransform>();
        cardRT.anchorMin = new Vector2(0f, 0f);
        cardRT.anchorMax = new Vector2(1f, 1f);
        cardRT.offsetMin = new Vector2(0f, 92f);
        cardRT.offsetMax = new Vector2(0f, -6f);
        Image cardBg = card.AddComponent<Image>();
        cardBg.color = InnerCardColor;
        cardBg.raycastTarget = false;

        string instructions =
            "<color=#FFD059><b>MOVE AROUND</b></color>\n" +
            "Press <b>A / D</b> or <b>Left / Right Arrow</b> keys to explore the neighborhood and park.\n\n" +
            "<color=#FFD059><b>COLLECT DOG TREATS</b></color>\n" +
            "Walk over glowing bone treats scattered along the ground to fill your rescue pouch.\n\n" +
            "<color=#FFD059><b>CALM AGGRESSIVE STRAYS</b></color>\n" +
            "Approach a frightened stray carefully and press <b>E</b> to offer a treat and earn their trust.\n\n" +
            "<color=#FFD059><b>TALK & RESCUE</b></color>\n" +
            "Check on animals and shelter volunteers to help make the park safe for every stray!";

        TMP_Text bodyText = CreateText("InstructionsText", card.transform, instructions, 23f, FontStyles.Normal, BodyTextColor, TextAlignmentOptions.MidlineLeft);
        RectTransform bodyRT = bodyText.rectTransform;
        bodyRT.anchorMin = Vector2.zero;
        bodyRT.anchorMax = Vector2.one;
        bodyRT.offsetMin = new Vector2(28f, 16f);
        bodyRT.offsetMax = new Vector2(-28f, -16f);
        bodyText.textWrappingMode = TextWrappingModes.Normal;

        // Close button
        CreateStyledButton("CloseHowToPlayBtn", content, "GOT IT!", true, new Vector2(240f, 68f), new Vector2(0f, 40f), CloseAllModals, isBottomAnchored: true);

        return panel;
    }

    private GameObject BuildOptionsPanel(Transform parent)
    {
        GameObject panel = BuildModalBase(parent, "OptionsPanel", new Vector2(760f, 500f), "OPTIONS", out RectTransform content);

        // Settings container card
        GameObject card = CreateUIObject("SettingsCard", content);
        RectTransform cardRT = card.GetComponent<RectTransform>();
        cardRT.anchorMin = new Vector2(0f, 0f);
        cardRT.anchorMax = new Vector2(1f, 1f);
        cardRT.offsetMin = new Vector2(0f, 92f);
        cardRT.offsetMax = new Vector2(0f, -6f);
        Image cardBg = card.AddComponent<Image>();
        cardBg.color = InnerCardColor;
        cardBg.raycastTarget = false;

        // Row 1: Master Volume Slider
        GameObject volRow = CreateUIObject("VolumeRow", card.transform);
        RectTransform volRT = volRow.GetComponent<RectTransform>();
        volRT.anchorMin = new Vector2(0f, 1f);
        volRT.anchorMax = new Vector2(1f, 1f);
        volRT.pivot = new Vector2(0.5f, 1f);
        volRT.anchoredPosition = new Vector2(0f, -34f);
        volRT.sizeDelta = new Vector2(-56f, 64f);

        TMP_Text volLabel = CreateText("VolumeLabel", volRow.transform, "Master Volume", 26f, FontStyles.Bold, BodyTextColor, TextAlignmentOptions.MidlineLeft);
        RectTransform volLabelRT = volLabel.rectTransform;
        volLabelRT.anchorMin = new Vector2(0f, 0f);
        volLabelRT.anchorMax = new Vector2(0.38f, 1f);
        volLabelRT.offsetMin = Vector2.zero;
        volLabelRT.offsetMax = Vector2.zero;

        masterVolumeSlider = CreateStyledSlider("MasterVolumeSlider", volRow.transform, new Vector2(0.40f, 0.5f), new Vector2(0.82f, 0.5f), 28f);
        masterVolumeSlider.minValue = 0f;
        masterVolumeSlider.maxValue = 1f;
        masterVolumeSlider.onValueChanged.AddListener(OnMasterVolumeChanged);

        masterVolumeValueText = CreateText("VolumeValue", volRow.transform, "100%", 24f, FontStyles.Bold, AccentTextColor, TextAlignmentOptions.MidlineRight);
        RectTransform volValRT = masterVolumeValueText.rectTransform;
        volValRT.anchorMin = new Vector2(0.84f, 0f);
        volValRT.anchorMax = new Vector2(1f, 1f);
        volValRT.offsetMin = Vector2.zero;
        volValRT.offsetMax = Vector2.zero;

        // Row 2: Mute Audio Toggle
        muteToggle = CreateOptionToggleRow(card.transform, "MuteRow", "Mute All Audio", -124f, OnMuteToggled);

        // Row 3: Fullscreen Toggle
        fullscreenToggle = CreateOptionToggleRow(card.transform, "FullscreenRow", "Fullscreen Mode", -202f, OnFullscreenToggled);

        // Bottom buttons: Reset Defaults + Back
        CreateStyledButton("ResetOptionsBtn", content, "RESET", false, new Vector2(210f, 66f), new Vector2(-130f, 40f), OnResetOptionsClicked, isBottomAnchored: true);
        CreateStyledButton("CloseOptionsBtn", content, "DONE", true, new Vector2(210f, 66f), new Vector2(130f, 40f), CloseAllModals, isBottomAnchored: true);

        RefreshOptionsUI();
        return panel;
    }

    private GameObject BuildQuitConfirmPanel(Transform parent)
    {
        GameObject panel = BuildModalBase(parent, "QuitConfirmPanel", new Vector2(700f, 420f), quitTitle, out RectTransform content);

        // Message card
        GameObject card = CreateUIObject("QuitCard", content);
        RectTransform cardRT = card.GetComponent<RectTransform>();
        cardRT.anchorMin = new Vector2(0f, 0f);
        cardRT.anchorMax = new Vector2(1f, 1f);
        cardRT.offsetMin = new Vector2(0f, 96f);
        cardRT.offsetMax = new Vector2(0f, -6f);
        Image cardBg = card.AddComponent<Image>();
        cardBg.color = InnerCardColor;
        cardBg.raycastTarget = false;

        float textTopOffset = -18f;

        // Cute dog sprite above the message if available
        if (dogIconSprite != null)
        {
            GameObject dogObj = CreateUIObject("SadStrayIcon", card.transform);
            RectTransform dogRT = dogObj.GetComponent<RectTransform>();
            dogRT.anchorMin = new Vector2(0.5f, 1f);
            dogRT.anchorMax = new Vector2(0.5f, 1f);
            dogRT.pivot = new Vector2(0.5f, 1f);
            dogRT.anchoredPosition = new Vector2(0f, -14f);
            dogRT.sizeDelta = new Vector2(104f, 84f);
            Image dogImg = dogObj.AddComponent<Image>();
            dogImg.sprite = dogIconSprite;
            dogImg.preserveAspect = true;
            dogImg.raycastTarget = false;

            textTopOffset = -100f;
        }

        TMP_Text msgText = CreateText("QuitMessageText", card.transform, quitMessage, 28f, FontStyles.Bold, BodyTextColor, TextAlignmentOptions.Center);
        RectTransform msgRT = msgText.rectTransform;
        msgRT.anchorMin = Vector2.zero;
        msgRT.anchorMax = Vector2.one;
        msgRT.offsetMin = new Vector2(28f, 14f);
        msgRT.offsetMax = new Vector2(-28f, textTopOffset);
        msgText.textWrappingMode = TextWrappingModes.Normal;

        // Action buttons: Stay (Gold / primary) & Yes, Quit (Brown / secondary)
        CreateStyledButton("StayButton", content, "STAY", true, new Vector2(230f, 68f), new Vector2(-135f, 40f), CancelQuit, isBottomAnchored: true);
        CreateStyledButton("ConfirmQuitButton", content, "YES, QUIT", false, new Vector2(230f, 68f), new Vector2(135f, 40f), ConfirmQuit, isBottomAnchored: true);

        return panel;
    }

    private GameObject BuildNoSaveNoticePanel(Transform parent)
    {
        GameObject panel = BuildModalBase(parent, "NoSaveNoticePanel", new Vector2(680f, 360f), "NO SAVED GAME", out RectTransform content);

        GameObject card = CreateUIObject("NoticeCard", content);
        RectTransform cardRT = card.GetComponent<RectTransform>();
        cardRT.anchorMin = new Vector2(0f, 0f);
        cardRT.anchorMax = new Vector2(1f, 1f);
        cardRT.offsetMin = new Vector2(0f, 96f);
        cardRT.offsetMax = new Vector2(0f, -6f);
        Image cardBg = card.AddComponent<Image>();
        cardBg.color = InnerCardColor;
        cardBg.raycastTarget = false;

        TMP_Text msgText = CreateText(
            "NoSaveMessageText",
            card.transform,
            "No saved adventure was found yet!\nStart a New Game to begin rescuing strays.",
            26f,
            FontStyles.Normal,
            BodyTextColor,
            TextAlignmentOptions.Center);
        RectTransform msgRT = msgText.rectTransform;
        msgRT.anchorMin = Vector2.zero;
        msgRT.anchorMax = Vector2.one;
        msgRT.offsetMin = new Vector2(28f, 16f);
        msgRT.offsetMax = new Vector2(-28f, -16f);
        msgText.textWrappingMode = TextWrappingModes.Normal;

        CreateStyledButton("StartNewFromNoticeBtn", content, "NEW GAME", true, new Vector2(230f, 66f), new Vector2(-132f, 40f), OnNewGameClicked, isBottomAnchored: true);
        CreateStyledButton("CloseNoticeBtn", content, "BACK", false, new Vector2(230f, 66f), new Vector2(132f, 40f), CloseAllModals, isBottomAnchored: true);

        return panel;
    }

    // -------------------------------------------------------------------------
    // UI Primitive Helpers
    // -------------------------------------------------------------------------

    private GameObject CreateUIObject(string objName, Transform parent)
    {
        GameObject go = new GameObject(objName, typeof(RectTransform));
        go.layer = 5; // UI Layer
        go.transform.SetParent(parent, false);
        return go;
    }

    private TMP_Text CreateText(string objName, Transform parent, string text, float fontSize, FontStyles style, Color color, TextAlignmentOptions alignment)
    {
        GameObject go = CreateUIObject(objName, parent);
        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        if (uiFont != null) tmp.font = uiFont;
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.raycastTarget = false;
        return tmp;
    }

    private Button CreateStyledButton(string objName, Transform parent, string label, bool useGoldStyle, Vector2 size, Vector2 position, UnityEngine.Events.UnityAction onClick, bool isBottomAnchored = false)
    {
        GameObject btnObj = CreateUIObject(objName, parent);
        RectTransform rt = btnObj.GetComponent<RectTransform>();
        if (isBottomAnchored)
        {
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
        }
        else
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
        }
        rt.sizeDelta = size;
        rt.anchoredPosition = position;

        Image img = btnObj.AddComponent<Image>();
        Sprite btnSprite = useGoldStyle ? goldButtonSprite : brownButtonSprite;
        if (btnSprite != null)
        {
            img.sprite = btnSprite;
            img.type = Image.Type.Simple;
            img.color = Color.white;
        }
        else
        {
            img.color = useGoldStyle ? GoldTrimColor : new Color(0.45f, 0.25f, 0.13f, 1f);
            Outline outline = btnObj.AddComponent<Outline>();
            outline.effectColor = OuterBorderColor;
            outline.effectDistance = new Vector2(3f, -3f);
        }

        Button btn = btnObj.AddComponent<Button>();
        btn.targetGraphic = img;
        ColorBlock colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.0f, 0.96f, 0.85f, 1f);
        colors.pressedColor = new Color(0.82f, 0.78f, 0.72f, 1f);
        colors.selectedColor = colors.highlightedColor;
        colors.fadeDuration = 0.08f;
        btn.colors = colors;
        btn.onClick.AddListener(onClick);

        TMP_Text labelTMP = CreateText("Label", btnObj.transform, label, 26f, FontStyles.Bold, useGoldStyle ? GoldBtnTextColor : BrownBtnTextColor, TextAlignmentOptions.Center);
        RectTransform labelRT = labelTMP.rectTransform;
        labelRT.anchorMin = Vector2.zero;
        labelRT.anchorMax = Vector2.one;
        labelRT.offsetMin = new Vector2(10f, 4f);
        labelRT.offsetMax = new Vector2(-10f, -4f);

        return btn;
    }

    private Slider CreateStyledSlider(string objName, Transform parent, Vector2 anchorMin, Vector2 anchorMax, float height)
    {
        GameObject sliderObj = CreateUIObject(objName, parent);
        RectTransform rt = sliderObj.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(0f, height);
        rt.anchoredPosition = Vector2.zero;

        // Track background
        GameObject bgObj = CreateUIObject("Background", sliderObj.transform);
        RectTransform bgRT = bgObj.GetComponent<RectTransform>();
        bgRT.anchorMin = new Vector2(0f, 0.25f);
        bgRT.anchorMax = new Vector2(1f, 0.75f);
        bgRT.offsetMin = Vector2.zero;
        bgRT.offsetMax = Vector2.zero;
        Image bgImg = bgObj.AddComponent<Image>();
        bgImg.color = new Color(0.14f, 0.08f, 0.04f, 1f);

        // Fill area
        GameObject fillArea = CreateUIObject("Fill Area", sliderObj.transform);
        RectTransform fillAreaRT = fillArea.GetComponent<RectTransform>();
        fillAreaRT.anchorMin = new Vector2(0f, 0.25f);
        fillAreaRT.anchorMax = new Vector2(1f, 0.75f);
        fillAreaRT.offsetMin = new Vector2(4f, 2f);
        fillAreaRT.offsetMax = new Vector2(-4f, -2f);

        GameObject fillObj = CreateUIObject("Fill", fillArea.transform);
        RectTransform fillRT = fillObj.GetComponent<RectTransform>();
        fillRT.anchorMin = Vector2.zero;
        fillRT.anchorMax = Vector2.one;
        fillRT.offsetMin = Vector2.zero;
        fillRT.offsetMax = Vector2.zero;
        Image fillImg = fillObj.AddComponent<Image>();
        fillImg.color = new Color(0.32f, 0.82f, 0.28f, 1f); // Matches Pawlse green progress bar

        // Handle area
        GameObject handleArea = CreateUIObject("Handle Slide Area", sliderObj.transform);
        RectTransform handleAreaRT = handleArea.GetComponent<RectTransform>();
        handleAreaRT.anchorMin = Vector2.zero;
        handleAreaRT.anchorMax = Vector2.one;
        handleAreaRT.offsetMin = new Vector2(12f, 0f);
        handleAreaRT.offsetMax = new Vector2(-12f, 0f);

        GameObject handleObj = CreateUIObject("Handle", handleArea.transform);
        RectTransform handleRT = handleObj.GetComponent<RectTransform>();
        handleRT.sizeDelta = new Vector2(26f, height + 4f);
        Image handleImg = handleObj.AddComponent<Image>();
        handleImg.color = GoldTrimColor;
        Outline handleOutline = handleObj.AddComponent<Outline>();
        handleOutline.effectColor = OuterBorderColor;
        handleOutline.effectDistance = new Vector2(2f, -2f);

        Slider slider = sliderObj.AddComponent<Slider>();
        slider.fillRect = fillRT;
        slider.handleRect = handleRT;
        slider.targetGraphic = handleImg;
        slider.direction = Slider.Direction.LeftToRight;
        return slider;
    }

    private Toggle CreateOptionToggleRow(Transform parent, string rowName, string labelText, float posY, UnityEngine.Events.UnityAction<bool> onChanged)
    {
        GameObject row = CreateUIObject(rowName, parent);
        RectTransform rowRT = row.GetComponent<RectTransform>();
        rowRT.anchorMin = new Vector2(0f, 1f);
        rowRT.anchorMax = new Vector2(1f, 1f);
        rowRT.pivot = new Vector2(0.5f, 1f);
        rowRT.anchoredPosition = new Vector2(0f, posY);
        rowRT.sizeDelta = new Vector2(-56f, 56f);

        TMP_Text label = CreateText("Label", row.transform, labelText, 26f, FontStyles.Bold, BodyTextColor, TextAlignmentOptions.MidlineLeft);
        RectTransform labelRT = label.rectTransform;
        labelRT.anchorMin = new Vector2(0f, 0f);
        labelRT.anchorMax = new Vector2(0.75f, 1f);
        labelRT.offsetMin = Vector2.zero;
        labelRT.offsetMax = Vector2.zero;

        // Toggle box on right
        GameObject toggleObj = CreateUIObject("Toggle", row.transform);
        RectTransform toggleRT = toggleObj.GetComponent<RectTransform>();
        toggleRT.anchorMin = new Vector2(1f, 0.5f);
        toggleRT.anchorMax = new Vector2(1f, 0.5f);
        toggleRT.pivot = new Vector2(1f, 0.5f);
        toggleRT.sizeDelta = new Vector2(44f, 44f);
        toggleRT.anchoredPosition = Vector2.zero;

        Image boxBg = toggleObj.AddComponent<Image>();
        boxBg.color = new Color(0.14f, 0.08f, 0.04f, 1f);
        Outline boxOutline = toggleObj.AddComponent<Outline>();
        boxOutline.effectColor = GoldTrimColor;
        boxOutline.effectDistance = new Vector2(2f, -2f);

        GameObject checkObj = CreateUIObject("Checkmark", toggleObj.transform);
        RectTransform checkRT = checkObj.GetComponent<RectTransform>();
        checkRT.anchorMin = Vector2.zero;
        checkRT.anchorMax = Vector2.one;
        checkRT.offsetMin = new Vector2(8f, 8f);
        checkRT.offsetMax = new Vector2(-8f, -8f);
        Image checkImg = checkObj.AddComponent<Image>();
        checkImg.color = GoldTrimColor;

        Toggle toggle = toggleObj.AddComponent<Toggle>();
        toggle.targetGraphic = boxBg;
        toggle.graphic = checkImg;
        toggle.onValueChanged.AddListener(onChanged);

        return toggle;
    }
}
