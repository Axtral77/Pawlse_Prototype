using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Manages the cozy 16-bit pixel-art Encounter Dialogue UI:
/// - Shared pixel-art TMP font asset with crisp dark drop-shadow underlay
/// - Dynamic status banner color/icon/message reflecting animal comfort level
/// - Clean left animal status column + compact Boy/Girl hero display
/// - High-contrast [A]/[B]/[C] interactive choice buttons
/// - Lightweight UI juice: slide-up/fade-in open, fast prompt typewriter, smooth comfort bar lerp, heart pop
/// </summary>
public class EncounterUIManager : MonoBehaviour
{
    public const string SharedPixelFontResourcePath = "Fonts/PixelFont SDF";

    [Header("Shared Typography")]
    [Tooltip("Assign a pixel-art TMP Font Asset here, or place one at Assets/Resources/Fonts/PixelFont SDF.asset.")]
    [SerializeField] private TMP_FontAsset encounterFontAsset;

    [Header("Root Containers")]
    [SerializeField] private GameObject encounterRoot;
    [SerializeField] private CanvasGroup encounterCanvasGroup;
    [SerializeField] private GameObject stageContentRoot;
    [SerializeField] private GameObject completionPanelRoot;

    [Header("Dynamic Status Banner & Header")]
    [SerializeField] private GameObject warningBannerRoot;
    [SerializeField] private Image warningBannerBackground;
    [SerializeField] private Image warningBannerIconImage;
    [SerializeField] private TMP_Text warningBannerText;
    [SerializeField] private TMP_Text speakerTabText;
    [SerializeField] private TMP_Text headerTitleText; // Kept optional/null-safe for Inspector compatibility
    [SerializeField] private TMP_Text treatCountBadgeText; // Kept optional/null-safe for Inspector compatibility

    [Header("Player Character Portrait (Boy / Girl)")]
    [SerializeField] private Image playerPortraitImage;
    [SerializeField] private Sprite boyPortraitSprite;
    [SerializeField] private Sprite girlPortraitSprite;

    [Header("Animal Profile")]
    [SerializeField] private Image animalPortraitImage;
    [SerializeField] private TMP_Text animalNameText;
    [SerializeField] private TMP_Text animalSpeciesText;
    [SerializeField] private TMP_Text behaviorCueText;

    [Header("Trust Progression UI")]
    [SerializeField] private GameObject trustContainerRoot;
    [SerializeField] private Image trustFillImage;
    [SerializeField] private TMP_Text trustStateLabelText;
    [SerializeField] private TMP_Text trustDisclaimerText; // Optional/null-safe
    [SerializeField] private Image[] trustHeartImages;
    [SerializeField] private Sprite heartFullSprite;
    [SerializeField] private Sprite heartEmptySprite;

    [Header("Stage Prompt")]
    [SerializeField] private TMP_Text stageHeaderText;
    [SerializeField] private TMP_Text stageProgressText;
    [SerializeField] private TMP_Text promptBodyText;

    [Header("Decision Choices")]
    [SerializeField] private GameObject choicesContainerRoot;
    [SerializeField] private Button[] choiceButtons;
    [SerializeField] private TMP_Text[] choiceButtonTexts;
    [SerializeField] private TMP_Text[] choiceBadgeTexts;

    [Header("Educational Feedback")]
    [SerializeField] private GameObject feedbackContainerRoot;
    [SerializeField] private Image feedbackBackgroundImage;
    [SerializeField] private Image feedbackStatusIconImage;
    [SerializeField] private Sprite checkIconSprite;
    [SerializeField] private Sprite warningIconSprite;
    [SerializeField] private TMP_Text feedbackTitleText;
    [SerializeField] private TMP_Text feedbackBodyText;
    [SerializeField] private Button feedbackActionButton;
    [SerializeField] private TMP_Text feedbackActionButtonText;

    [Header("Completion Panel")]
    [SerializeField] private Image completionPlayerPortraitImage;
    [SerializeField] private Image completionPortraitImage;
    [SerializeField] private TMP_Text completionTitleText;
    [SerializeField] private TMP_Text completionMessageText;
    [SerializeField] private TMP_Text completionCollectionText;
    [SerializeField] private Button completionContinueButton;

    [Header("Dynamic Banner & Feedback Colors")]
    [SerializeField] private Color bannerFearfulColor = new Color(0.68f, 0.16f, 0.14f, 0.98f);     // Crimson red
    [SerializeField] private Color bannerCautiousColor = new Color(0.72f, 0.45f, 0.12f, 0.98f);    // Warm amber/ochre
    [SerializeField] private Color bannerCalmColor = new Color(0.24f, 0.47f, 0.31f, 0.98f);        // Soft sage-green
    [SerializeField] private Color correctFeedbackBgColor = new Color(0.15f, 0.31f, 0.20f, 0.98f);
    [SerializeField] private Color incorrectFeedbackBgColor = new Color(0.42f, 0.17f, 0.14f, 0.98f);
    [SerializeField] private Color correctTitleColor = new Color(0.66f, 0.97f, 0.69f, 1f);
    [SerializeField] private Color incorrectTitleColor = new Color(1.00f, 0.80f, 0.50f, 1f);

    [Header("UI Juice Settings")]
    [SerializeField] private float openAnimDuration = 0.24f;
    [SerializeField] private float openSlideOffsetY = -36f;
    [SerializeField] private float typewriterCharsPerSecond = 72f;
    [SerializeField] private float trustLerpDuration = 0.35f;
    [SerializeField] private float heartPopDuration = 0.26f;

    public event Action<int> OnChoiceClicked;
    public event Action OnFeedbackContinueClicked;
    public event Action OnCompletionContinueClicked;

    private bool listenersBound;
    private AnimalData currentAnimalData;
    private Vector2 baseRootAnchoredPos;
    private bool baseRootPosCaptured;
    private int lastFilledHeartCount = -1;

    private Coroutine openAnimCoroutine;
    private Coroutine typewriterCoroutine;
    private Coroutine trustLerpCoroutine;
    private Coroutine heartPopCoroutine;

    public void ConfigureReferences(
        TMP_FontAsset sharedFont,
        GameObject root,
        CanvasGroup canvasGroup,
        GameObject stageRoot,
        GameObject completionRoot,
        GameObject warnRoot,
        Image warnBg,
        Image warnIconImg,
        TMP_Text warnText,
        TMP_Text speakerTab,
        TMP_Text headerTitle,
        TMP_Text treatBadgeText,
        Image playerPortrait,
        Sprite boyPortrait,
        Sprite girlPortrait,
        Image portraitImg,
        TMP_Text nameText,
        TMP_Text speciesText,
        TMP_Text cueText,
        GameObject trustRoot,
        Image trustFill,
        TMP_Text trustLabel,
        TMP_Text trustDisclaimer,
        Image[] trustHearts,
        Sprite heartFull,
        Sprite heartEmpty,
        TMP_Text stageHeader,
        TMP_Text stageProgress,
        TMP_Text promptBody,
        GameObject choicesRoot,
        Button[] buttons,
        TMP_Text[] buttonTexts,
        TMP_Text[] badgeTexts,
        GameObject feedbackRoot,
        Image feedbackBg,
        Image feedbackIcon,
        Sprite checkIcon,
        Sprite warnIcon,
        TMP_Text fbTitle,
        TMP_Text fbBody,
        Button fbActionBtn,
        TMP_Text fbActionBtnText,
        Image compPlayerPortrait,
        Image compPortrait,
        TMP_Text compTitle,
        TMP_Text compMessage,
        TMP_Text compCollection,
        Button compContinueBtn)
    {
        encounterFontAsset = sharedFont;
        encounterRoot = root;
        encounterCanvasGroup = canvasGroup;
        stageContentRoot = stageRoot;
        completionPanelRoot = completionRoot;
        warningBannerRoot = warnRoot;
        warningBannerBackground = warnBg;
        warningBannerIconImage = warnIconImg;
        warningBannerText = warnText;
        speakerTabText = speakerTab;
        headerTitleText = headerTitle;
        treatCountBadgeText = treatBadgeText;
        playerPortraitImage = playerPortrait;
        boyPortraitSprite = boyPortrait;
        girlPortraitSprite = girlPortrait;
        animalPortraitImage = portraitImg;
        animalNameText = nameText;
        animalSpeciesText = speciesText;
        behaviorCueText = cueText;
        trustContainerRoot = trustRoot;
        trustFillImage = trustFill;
        trustStateLabelText = trustLabel;
        trustDisclaimerText = trustDisclaimer;
        trustHeartImages = trustHearts;
        heartFullSprite = heartFull;
        heartEmptySprite = heartEmpty;
        stageHeaderText = stageHeader;
        stageProgressText = stageProgress;
        promptBodyText = promptBody;
        choicesContainerRoot = choicesRoot;
        choiceButtons = buttons;
        choiceButtonTexts = buttonTexts;
        choiceBadgeTexts = badgeTexts;
        feedbackContainerRoot = feedbackRoot;
        feedbackBackgroundImage = feedbackBg;
        feedbackStatusIconImage = feedbackIcon;
        checkIconSprite = checkIcon;
        warningIconSprite = warnIcon;
        feedbackTitleText = fbTitle;
        feedbackBodyText = fbBody;
        feedbackActionButton = fbActionBtn;
        feedbackActionButtonText = fbActionBtnText;
        completionPlayerPortraitImage = compPlayerPortrait;
        completionPortraitImage = compPortrait;
        completionTitleText = compTitle;
        completionMessageText = compMessage;
        completionCollectionText = compCollection;
        completionContinueButton = compContinueBtn;

        CaptureBaseRootPosition();
        listenersBound = false;
        BindButtonListeners();
        HideAll();
    }

    private void Awake()
    {
        EnsureDefaultSpritesLoaded();
        ApplySharedFontIfAvailable();
        CaptureBaseRootPosition();
        BindButtonListeners();
        HideAll();
    }

    private void OnDisable()
    {
        StopAllUiAnimations();
    }

    public void BindButtonListeners()
    {
        if (listenersBound) return;

        if (choiceButtons != null)
        {
            for (int i = 0; i < choiceButtons.Length; i++)
            {
                int capturedIndex = i;
                if (choiceButtons[i] != null)
                {
                    choiceButtons[i].onClick.RemoveAllListeners();
                    choiceButtons[i].onClick.AddListener(() => HandleChoiceClick(capturedIndex));
                }
            }
        }

        if (feedbackActionButton != null)
        {
            feedbackActionButton.onClick.RemoveAllListeners();
            feedbackActionButton.onClick.AddListener(HandleFeedbackActionClick);
        }

        if (completionContinueButton != null)
        {
            completionContinueButton.onClick.RemoveAllListeners();
            completionContinueButton.onClick.AddListener(HandleCompletionContinueClick);
        }

        listenersBound = true;
    }

    public void ShowEncounter(AnimalData animalData, int currentTreats, TrustState trustState, float trustProgress, bool showTrust)
    {
        currentAnimalData = animalData;
        lastFilledHeartCount = -1;

        EnsureDefaultSpritesLoaded();
        ApplySharedFontIfAvailable();
        BindButtonListeners();
        RefreshSelectedPlayerPortrait();
        CaptureBaseRootPosition();

        if (encounterRoot != null)
            encounterRoot.SetActive(true);

        if (stageContentRoot != null)
            stageContentRoot.SetActive(true);

        if (completionPanelRoot != null)
            completionPanelRoot.SetActive(false);

        if (speakerTabText != null)
            speakerTabText.text = "You";

        if (headerTitleText != null)
            headerTitleText.gameObject.SetActive(false); // De-cluttered: animal name lives once in left card

        if (animalData != null)
        {
            if (animalNameText != null)
                animalNameText.text = animalData.animalName.ToUpperInvariant();

            if (animalSpeciesText != null)
                animalSpeciesText.text = animalData.speciesSubtitle;

            if (animalPortraitImage != null)
            {
                Sprite animalSprite = animalData.portraitSprite != null
                    ? animalData.portraitSprite
                    : Resources.Load<Sprite>("UI/Encounter/Portrait_Dog");
                animalPortraitImage.sprite = animalSprite;
                animalPortraitImage.preserveAspect = true;
                animalPortraitImage.enabled = animalSprite != null;
            }
        }

        UpdateTreatCount(currentTreats);
        UpdateTrustIndicatorInternal(trustState, trustProgress, showTrust, animate: false);
        UpdateStatusBanner(trustState, showTrust);

        PlayOpenSlideAndFade();
    }

    public void ShowStage(RescueStageData stage, int stageIndex, int totalStages, int currentTreats, bool encounterUsesTrust)
    {
        if (stage == null) return;

        RefreshSelectedPlayerPortrait();

        if (stageContentRoot != null)
            stageContentRoot.SetActive(true);

        if (completionPanelRoot != null)
            completionPanelRoot.SetActive(false);

        if (feedbackContainerRoot != null)
            feedbackContainerRoot.SetActive(false);

        if (choicesContainerRoot != null)
            choicesContainerRoot.SetActive(true);

        if (stageHeaderText != null)
            stageHeaderText.text = stage.stageHeader;

        if (stageProgressText != null)
            stageProgressText.text = $"Step {stageIndex + 1} / {Mathf.Max(1, totalStages)}";

        if (behaviorCueText != null)
        {
            behaviorCueText.text = stage.behaviorCueSummary;
            behaviorCueText.gameObject.SetActive(!string.IsNullOrEmpty(stage.behaviorCueSummary));
        }

        if (promptBodyText != null)
        {
            string formattedPrompt = string.IsNullOrEmpty(stage.promptText)
                ? string.Empty
                : stage.promptText.Replace("{treats}", currentTreats.ToString());
            PlayPromptTypewriter(formattedPrompt);
        }

        if (trustContainerRoot != null)
        {
            trustContainerRoot.SetActive(encounterUsesTrust && stage.showTrustIndicator);
        }

        if (choiceButtons != null)
        {
            int choiceCount = stage.choices != null ? stage.choices.Length : 0;
            for (int i = 0; i < choiceButtons.Length; i++)
            {
                Button btn = choiceButtons[i];
                if (btn == null) continue;

                bool hasChoice = i < choiceCount && stage.choices[i] != null;
                btn.gameObject.SetActive(hasChoice);
                btn.interactable = hasChoice;

                EncounterChoiceHoverHighlight hover = btn.GetComponent<EncounterChoiceHoverHighlight>();
                if (hover != null)
                {
                    hover.SetHighlighted(false, immediate: true);
                }

                if (hasChoice)
                {
                    RescueChoiceData choice = stage.choices[i];
                    string label = string.IsNullOrEmpty(choice.choiceLabel) ? ((char)('A' + i)).ToString() : choice.choiceLabel;
                    string treatTag = choice.consumesTreat ? "  (-1 Treat)" : string.Empty;

                    if (choiceBadgeTexts != null && i < choiceBadgeTexts.Length && choiceBadgeTexts[i] != null)
                    {
                        choiceBadgeTexts[i].text = label;
                    }

                    if (choiceButtonTexts != null && i < choiceButtonTexts.Length && choiceButtonTexts[i] != null)
                    {
                        bool hasSeparateBadge = choiceBadgeTexts != null && i < choiceBadgeTexts.Length && choiceBadgeTexts[i] != null;
                        choiceButtonTexts[i].text = hasSeparateBadge
                            ? $"{choice.choiceText}{treatTag}"
                            : $"[{label}]  {choice.choiceText}{treatTag}";
                    }
                }
            }
        }
    }

    public void SetChoiceButtonsInteractable(bool interactable)
    {
        if (choiceButtons == null) return;

        foreach (Button btn in choiceButtons)
        {
            if (btn != null)
            {
                btn.interactable = interactable;
            }
        }
    }

    public void ShowFeedback(RescueDecisionResult result)
    {
        FinishPromptTypewriterImmediately();
        SetChoiceButtonsInteractable(false);

        if (choicesContainerRoot != null)
            choicesContainerRoot.SetActive(false);

        if (feedbackContainerRoot != null)
            feedbackContainerRoot.SetActive(true);

        if (feedbackBackgroundImage != null)
            feedbackBackgroundImage.color = result.isCorrect ? correctFeedbackBgColor : incorrectFeedbackBgColor;

        if (feedbackStatusIconImage != null)
        {
            Sprite icon = result.isCorrect ? checkIconSprite : warningIconSprite;
            feedbackStatusIconImage.sprite = icon;
            feedbackStatusIconImage.preserveAspect = true;
            feedbackStatusIconImage.enabled = icon != null;
        }

        if (feedbackTitleText != null)
        {
            feedbackTitleText.text = result.feedbackTitle;
            feedbackTitleText.color = result.isCorrect ? correctTitleColor : incorrectTitleColor;
        }

        if (feedbackBodyText != null)
        {
            feedbackBodyText.text = result.feedbackMessage;
        }

        if (feedbackActionButtonText != null)
        {
            feedbackActionButtonText.text = result.isCorrect ? "Continue  >" : "Try Again";
        }

        if (feedbackActionButton != null)
        {
            feedbackActionButton.interactable = true;
        }
    }

    public void ShowCompletion(AnimalData animalData, int totalRescuedCount)
    {
        FinishPromptTypewriterImmediately();
        EnsureDefaultSpritesLoaded();
        RefreshSelectedPlayerPortrait();

        if (stageContentRoot != null)
            stageContentRoot.SetActive(false);

        if (feedbackContainerRoot != null)
            feedbackContainerRoot.SetActive(false);

        if (choicesContainerRoot != null)
            choicesContainerRoot.SetActive(false);

        // Turn top banner sage-green celebration state
        if (warningBannerRoot != null)
        {
            warningBannerRoot.SetActive(true);
            if (warningBannerBackground != null) warningBannerBackground.color = bannerCalmColor;
            if (warningBannerIconImage != null)
            {
                warningBannerIconImage.sprite = checkIconSprite;
                warningBannerIconImage.preserveAspect = true;
                warningBannerIconImage.color = Color.white;
                warningBannerIconImage.enabled = checkIconSprite != null;
            }
            if (warningBannerText != null)
            {
                string name = animalData != null ? animalData.animalName : "Animal";
                warningBannerText.text = $"{name} is safe & assisted — Rescue Complete!";
            }
        }

        if (completionPanelRoot != null)
            completionPanelRoot.SetActive(true);

        if (completionPlayerPortraitImage != null)
        {
            Sprite selectedHero = GetSelectedPlayerPortrait();
            completionPlayerPortraitImage.sprite = selectedHero;
            completionPlayerPortraitImage.preserveAspect = true;
            completionPlayerPortraitImage.enabled = selectedHero != null;
        }

        if (completionPortraitImage != null && animalData != null)
        {
            Sprite animalSprite = animalData.portraitSprite != null
                ? animalData.portraitSprite
                : Resources.Load<Sprite>("UI/Encounter/Portrait_Dog");
            completionPortraitImage.sprite = animalSprite;
            completionPortraitImage.preserveAspect = true;
            completionPortraitImage.enabled = animalSprite != null;
        }

        if (completionTitleText != null)
        {
            completionTitleText.text = animalData != null && !string.IsNullOrEmpty(animalData.rescueSuccessTitle)
                ? animalData.rescueSuccessTitle
                : "RESCUE SUCCESSFUL!";
        }

        if (completionMessageText != null)
        {
            completionMessageText.text = animalData != null && !string.IsNullOrEmpty(animalData.rescueSuccessMessage)
                ? animalData.rescueSuccessMessage
                : "The stray animal has been safely assisted and added to the PAWLSE shelter collection.";
        }

        if (completionCollectionText != null)
        {
            completionCollectionText.text = $"PAWLSE Shelter Collection: {totalRescuedCount} Animal{(totalRescuedCount == 1 ? "" : "s")} Assisted";
        }

        if (completionContinueButton != null)
        {
            completionContinueButton.interactable = true;
        }
    }

    public void UpdateTreatCount(int treatCount)
    {
        if (treatCountBadgeText != null)
        {
            treatCountBadgeText.text = $"x {treatCount:D3}";
        }
    }

    public void UpdateTrustIndicator(TrustState state, float normalizedProgress, bool applicable)
    {
        UpdateTrustIndicatorInternal(state, normalizedProgress, applicable, animate: true);
        UpdateStatusBanner(state, applicable);
    }

    public void HideAll()
    {
        StopAllUiAnimations();

        if (encounterRoot != null)
            encounterRoot.SetActive(false);
    }

    /// <summary>
    /// Dynamically updates top status banner color, icon (Preserve Aspect), and message
    /// based on the animal's current comfort level:
    /// Fearful/Aggressive -> Crimson Red, Cautious/Calming Down -> Warm Amber/Ochre, More Comfortable -> Soft Sage-Green.
    /// </summary>
    private void UpdateStatusBanner(TrustState state, bool trustApplicable)
    {
        if (warningBannerRoot == null) return;

        bool shouldShow = currentAnimalData == null || currentAnimalData.showWarningBanner;
        warningBannerRoot.SetActive(shouldShow);
        if (!shouldShow) return;

        string animalName = currentAnimalData != null && !string.IsNullOrEmpty(currentAnimalData.animalName)
            ? currentAnimalData.animalName
            : "The animal";

        // Injured / highly defensive animals always keep the crimson warning banner until rescued
        bool isSpecialInjured = !trustApplicable ||
            (currentAnimalData != null && currentAnimalData.encounterProfile == EncounterProfileType.InjuredOrHighlyDefensive);

        Color targetBg;
        Sprite targetIcon;
        Color targetIconTint = Color.white;
        string targetMessage;

        if (isSpecialInjured || state == TrustState.Fearful)
        {
            targetBg = bannerFearfulColor;
            targetIcon = warningIconSprite;
            targetMessage = currentAnimalData != null && !string.IsNullOrEmpty(currentAnimalData.warningBannerText)
                ? currentAnimalData.warningBannerText
                : "Warning! Aggressive stray animal ahead";
        }
        else if (state == TrustState.Cautious)
        {
            targetBg = bannerCautiousColor;
            targetIcon = warningIconSprite;
            targetIconTint = new Color(1f, 0.94f, 0.78f, 1f);
            targetMessage = $"{animalName} is cautious — stay calm & keep a safe distance";
        }
        else if (state == TrustState.CalmingDown)
        {
            targetBg = bannerCautiousColor;
            targetIcon = warningIconSprite;
            targetIconTint = new Color(1f, 0.94f, 0.78f, 1f);
            targetMessage = $"{animalName} is calming down — remain patient & gentle";
        }
        else // TrustState.MoreComfortable
        {
            targetBg = bannerCalmColor;
            targetIcon = checkIconSprite != null ? checkIconSprite : warningIconSprite;
            targetMessage = $"{animalName} is calmer & more comfortable — help safely";
        }

        if (warningBannerBackground != null)
            warningBannerBackground.color = targetBg;

        if (warningBannerIconImage != null)
        {
            warningBannerIconImage.sprite = targetIcon;
            warningBannerIconImage.preserveAspect = true;
            warningBannerIconImage.color = targetIconTint;
            warningBannerIconImage.enabled = targetIcon != null;
        }

        if (warningBannerText != null)
            warningBannerText.text = targetMessage;
    }

    private void UpdateTrustIndicatorInternal(TrustState state, float normalizedProgress, bool applicable, bool animate)
    {
        if (trustContainerRoot != null)
        {
            trustContainerRoot.SetActive(applicable);
        }

        if (!applicable) return;

        float targetFill = Mathf.Clamp01(normalizedProgress);
        Color targetColor = TrustManager.GetStateColor(state);

        if (trustFillImage != null)
        {
            if (animate && Application.isPlaying && gameObject.activeInHierarchy)
            {
                if (trustLerpCoroutine != null) StopCoroutine(trustLerpCoroutine);
                trustLerpCoroutine = StartCoroutine(LerpTrustBarRoutine(targetFill, targetColor));
            }
            else
            {
                trustFillImage.fillAmount = targetFill;
                trustFillImage.color = targetColor;
            }
        }

        if (trustStateLabelText != null)
        {
            trustStateLabelText.text = TrustManager.GetDisplayLabel(state);
            trustStateLabelText.color = targetColor;
        }

        if (trustHeartImages != null && trustHeartImages.Length > 0)
        {
            int filledHearts = (int)state + 1;
            bool comfortIncreased = animate && lastFilledHeartCount >= 0 && filledHearts > lastFilledHeartCount;
            int prevCount = lastFilledHeartCount;
            lastFilledHeartCount = filledHearts;

            for (int i = 0; i < trustHeartImages.Length; i++)
            {
                Image heartImg = trustHeartImages[i];
                if (heartImg == null) continue;
                bool isFull = i < filledHearts;
                heartImg.preserveAspect = true;
                if (heartFullSprite != null && heartEmptySprite != null)
                {
                    heartImg.sprite = isFull ? heartFullSprite : heartEmptySprite;
                    heartImg.color = Color.white;
                }
                else
                {
                    heartImg.color = isFull
                        ? new Color(0.92f, 0.28f, 0.24f, 1f)
                        : new Color(0.45f, 0.24f, 0.22f, 0.65f);
                }
            }

            if (comfortIncreased && Application.isPlaying && gameObject.activeInHierarchy)
            {
                if (heartPopCoroutine != null) StopCoroutine(heartPopCoroutine);
                heartPopCoroutine = StartCoroutine(PopGainedHeartsRoutine(prevCount, filledHearts));
            }
        }
    }

    // -------------------------------------------------------------------------
    // LIGHTWEIGHT UI JUICE COROUTINES
    // -------------------------------------------------------------------------
    private void PlayOpenSlideAndFade()
    {
        if (encounterRoot == null) return;

        RectTransform rt = encounterRoot.GetComponent<RectTransform>();
        if (!Application.isPlaying || !gameObject.activeInHierarchy)
        {
            if (encounterCanvasGroup != null) encounterCanvasGroup.alpha = 1f;
            if (rt != null && baseRootPosCaptured) rt.anchoredPosition = baseRootAnchoredPos;
            return;
        }

        if (openAnimCoroutine != null) StopCoroutine(openAnimCoroutine);
        openAnimCoroutine = StartCoroutine(OpenSlideFadeRoutine(rt));
    }

    private IEnumerator OpenSlideFadeRoutine(RectTransform rt)
    {
        Vector2 startPos = baseRootAnchoredPos + new Vector2(0f, openSlideOffsetY);
        float elapsed = 0f;

        if (encounterCanvasGroup != null) encounterCanvasGroup.alpha = 0f;
        if (rt != null) rt.anchoredPosition = startPos;

        while (elapsed < openAnimDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, openAnimDuration));
            float eased = 1f - Mathf.Pow(1f - t, 3f); // Smooth ease-out cubic

            if (encounterCanvasGroup != null) encounterCanvasGroup.alpha = eased;
            if (rt != null) rt.anchoredPosition = Vector2.Lerp(startPos, baseRootAnchoredPos, eased);
            yield return null;
        }

        if (encounterCanvasGroup != null) encounterCanvasGroup.alpha = 1f;
        if (rt != null) rt.anchoredPosition = baseRootAnchoredPos;
        openAnimCoroutine = null;
    }

    private void PlayPromptTypewriter(string fullText)
    {
        if (promptBodyText == null) return;

        if (typewriterCoroutine != null)
        {
            StopCoroutine(typewriterCoroutine);
            typewriterCoroutine = null;
        }

        promptBodyText.text = fullText;

        if (!Application.isPlaying || !gameObject.activeInHierarchy || string.IsNullOrEmpty(fullText))
        {
            promptBodyText.maxVisibleCharacters = int.MaxValue;
            return;
        }

        typewriterCoroutine = StartCoroutine(TypewriterRoutine(fullText.Length));
    }

    private void FinishPromptTypewriterImmediately()
    {
        if (typewriterCoroutine != null)
        {
            StopCoroutine(typewriterCoroutine);
            typewriterCoroutine = null;
        }

        if (promptBodyText != null)
        {
            promptBodyText.maxVisibleCharacters = int.MaxValue;
        }
    }

    private IEnumerator TypewriterRoutine(int totalChars)
    {
        promptBodyText.maxVisibleCharacters = 0;
        float visible = 0f;
        float cps = Mathf.Max(20f, typewriterCharsPerSecond);

        while (visible < totalChars)
        {
            visible += Time.unscaledDeltaTime * cps;
            promptBodyText.maxVisibleCharacters = Mathf.Clamp(Mathf.FloorToInt(visible), 0, totalChars);
            yield return null;
        }

        promptBodyText.maxVisibleCharacters = int.MaxValue;
        typewriterCoroutine = null;
    }

    private IEnumerator LerpTrustBarRoutine(float targetFill, Color targetColor)
    {
        float startFill = trustFillImage.fillAmount;
        Color startColor = trustFillImage.color;
        float elapsed = 0f;

        while (elapsed < trustLerpDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, trustLerpDuration));
            float eased = 1f - Mathf.Pow(1f - t, 2f);

            trustFillImage.fillAmount = Mathf.Lerp(startFill, targetFill, eased);
            trustFillImage.color = Color.Lerp(startColor, targetColor, eased);
            yield return null;
        }

        trustFillImage.fillAmount = targetFill;
        trustFillImage.color = targetColor;
        trustLerpCoroutine = null;
    }

    private IEnumerator PopGainedHeartsRoutine(int fromCount, int toCount)
    {
        int startIdx = Mathf.Max(0, fromCount);
        int endIdx = Mathf.Min(toCount, trustHeartImages.Length);
        float elapsed = 0f;

        while (elapsed < heartPopDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, heartPopDuration));
            float scale = 1f + Mathf.Sin(t * Mathf.PI) * 0.38f;

            for (int i = startIdx; i < endIdx; i++)
            {
                if (trustHeartImages[i] != null)
                {
                    trustHeartImages[i].rectTransform.localScale = new Vector3(scale, scale, 1f);
                }
            }
            yield return null;
        }

        for (int i = 0; i < trustHeartImages.Length; i++)
        {
            if (trustHeartImages[i] != null)
            {
                trustHeartImages[i].rectTransform.localScale = Vector3.one;
            }
        }

        heartPopCoroutine = null;
    }

    private void StopAllUiAnimations()
    {
        if (openAnimCoroutine != null) { StopCoroutine(openAnimCoroutine); openAnimCoroutine = null; }
        if (typewriterCoroutine != null) { StopCoroutine(typewriterCoroutine); typewriterCoroutine = null; }
        if (trustLerpCoroutine != null) { StopCoroutine(trustLerpCoroutine); trustLerpCoroutine = null; }
        if (heartPopCoroutine != null) { StopCoroutine(heartPopCoroutine); heartPopCoroutine = null; }
    }

    private void CaptureBaseRootPosition()
    {
        if (!baseRootPosCaptured && encounterRoot != null)
        {
            RectTransform rt = encounterRoot.GetComponent<RectTransform>();
            if (rt != null)
            {
                baseRootAnchoredPos = rt.anchoredPosition;
                baseRootPosCaptured = true;
            }
        }
    }

    private void ApplySharedFontIfAvailable()
    {
        if (encounterFontAsset == null)
        {
            encounterFontAsset = Resources.Load<TMP_FontAsset>(SharedPixelFontResourcePath);
        }

        if (encounterFontAsset == null || encounterRoot == null)
        {
            return;
        }

        TMP_Text[] allTexts = encounterRoot.GetComponentsInChildren<TMP_Text>(true);
        Material shadowMat = EncounterUIBuilder.GetOrCreateCrispDropShadowMaterial(encounterFontAsset);
        foreach (TMP_Text txt in allTexts)
        {
            if (txt == null) continue;
            txt.font = encounterFontAsset;
            if (shadowMat != null)
            {
                txt.fontSharedMaterial = shadowMat;
            }
        }
    }

    private void RefreshSelectedPlayerPortrait()
    {
        Sprite heroSprite = GetSelectedPlayerPortrait();
        if (playerPortraitImage != null)
        {
            playerPortraitImage.sprite = heroSprite;
            playerPortraitImage.preserveAspect = true;
            playerPortraitImage.enabled = heroSprite != null;
        }
    }

    private Sprite GetSelectedPlayerPortrait()
    {
        return PlayerCharacterLoader.IsGirlSelected() ? girlPortraitSprite : boyPortraitSprite;
    }

    private void EnsureDefaultSpritesLoaded()
    {
        if (boyPortraitSprite == null)
            boyPortraitSprite = Resources.Load<Sprite>("UI/Encounter/Portrait_Boy");

        if (girlPortraitSprite == null)
            girlPortraitSprite = Resources.Load<Sprite>("UI/Encounter/Portrait_Girl");

        if (heartFullSprite == null)
            heartFullSprite = Resources.Load<Sprite>("UI/Encounter/Icon_Heart_Full");

        if (heartEmptySprite == null)
            heartEmptySprite = Resources.Load<Sprite>("UI/Encounter/Icon_Heart_Empty");

        if (checkIconSprite == null)
            checkIconSprite = Resources.Load<Sprite>("UI/Encounter/Icon_Check");

        if (warningIconSprite == null)
            warningIconSprite = Resources.Load<Sprite>("UI/Encounter/Icon_Warning");
    }

    private void HandleChoiceClick(int choiceIndex)
    {
        FinishPromptTypewriterImmediately();
        SetChoiceButtonsInteractable(false);
        OnChoiceClicked?.Invoke(choiceIndex);
    }

    private void HandleFeedbackActionClick()
    {
        if (feedbackActionButton != null)
            feedbackActionButton.interactable = false;

        OnFeedbackContinueClicked?.Invoke();
    }

    private void HandleCompletionContinueClick()
    {
        if (completionContinueButton != null)
            completionContinueButton.interactable = false;

        OnCompletionContinueClicked?.Invoke();
    }
}
