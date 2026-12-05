using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Manages the visual Encounter UI panel: animal info, warning banner, trust indicator,
/// treat count display, decision buttons, educational feedback, and rescue completion overlay.
/// </summary>
public class EncounterUIManager : MonoBehaviour
{
    [Header("Root Containers")]
    [SerializeField] private GameObject encounterRoot;
    [SerializeField] private GameObject stageContentRoot;
    [SerializeField] private GameObject completionPanelRoot;

    [Header("Warning & Header")]
    [SerializeField] private GameObject warningBannerRoot;
    [SerializeField] private TMP_Text warningBannerText;
    [SerializeField] private TMP_Text headerTitleText;
    [SerializeField] private TMP_Text treatCountBadgeText;

    [Header("Animal Profile")]
    [SerializeField] private Image animalPortraitImage;
    [SerializeField] private TMP_Text animalNameText;
    [SerializeField] private TMP_Text animalSpeciesText;
    [SerializeField] private TMP_Text behaviorCueText;

    [Header("Trust Progression UI")]
    [SerializeField] private GameObject trustContainerRoot;
    [SerializeField] private Image trustFillImage;
    [SerializeField] private TMP_Text trustStateLabelText;
    [SerializeField] private TMP_Text trustDisclaimerText;

    [Header("Stage Prompt")]
    [SerializeField] private TMP_Text stageHeaderText;
    [SerializeField] private TMP_Text stageProgressText;
    [SerializeField] private TMP_Text promptBodyText;

    [Header("Decision Choices")]
    [SerializeField] private GameObject choicesContainerRoot;
    [SerializeField] private Button[] choiceButtons;
    [SerializeField] private TMP_Text[] choiceButtonTexts;

    [Header("Educational Feedback")]
    [SerializeField] private GameObject feedbackContainerRoot;
    [SerializeField] private Image feedbackBackgroundImage;
    [SerializeField] private TMP_Text feedbackTitleText;
    [SerializeField] private TMP_Text feedbackBodyText;
    [SerializeField] private Button feedbackActionButton;
    [SerializeField] private TMP_Text feedbackActionButtonText;

    [Header("Completion Panel")]
    [SerializeField] private Image completionPortraitImage;
    [SerializeField] private TMP_Text completionTitleText;
    [SerializeField] private TMP_Text completionMessageText;
    [SerializeField] private TMP_Text completionCollectionText;
    [SerializeField] private Button completionContinueButton;

    [Header("Theme Colors")]
    [SerializeField] private Color correctFeedbackBgColor = new Color(0.16f, 0.36f, 0.22f, 0.96f);
    [SerializeField] private Color incorrectFeedbackBgColor = new Color(0.45f, 0.19f, 0.16f, 0.96f);
    [SerializeField] private Color correctTitleColor = new Color(0.68f, 1f, 0.74f, 1f);
    [SerializeField] private Color incorrectTitleColor = new Color(1f, 0.80f, 0.56f, 1f);

    public event Action<int> OnChoiceClicked;
    public event Action OnFeedbackContinueClicked;
    public event Action OnCompletionContinueClicked;

    private bool listenersBound;

    public void ConfigureReferences(
        GameObject root,
        GameObject stageRoot,
        GameObject completionRoot,
        GameObject warnRoot,
        TMP_Text warnText,
        TMP_Text headerTitle,
        TMP_Text treatBadgeText,
        Image portraitImg,
        TMP_Text nameText,
        TMP_Text speciesText,
        TMP_Text cueText,
        GameObject trustRoot,
        Image trustFill,
        TMP_Text trustLabel,
        TMP_Text trustDisclaimer,
        TMP_Text stageHeader,
        TMP_Text stageProgress,
        TMP_Text promptBody,
        GameObject choicesRoot,
        Button[] buttons,
        TMP_Text[] buttonTexts,
        GameObject feedbackRoot,
        Image feedbackBg,
        TMP_Text fbTitle,
        TMP_Text fbBody,
        Button fbActionBtn,
        TMP_Text fbActionBtnText,
        Image compPortrait,
        TMP_Text compTitle,
        TMP_Text compMessage,
        TMP_Text compCollection,
        Button compContinueBtn)
    {
        encounterRoot = root;
        stageContentRoot = stageRoot;
        completionPanelRoot = completionRoot;
        warningBannerRoot = warnRoot;
        warningBannerText = warnText;
        headerTitleText = headerTitle;
        treatCountBadgeText = treatBadgeText;
        animalPortraitImage = portraitImg;
        animalNameText = nameText;
        animalSpeciesText = speciesText;
        behaviorCueText = cueText;
        trustContainerRoot = trustRoot;
        trustFillImage = trustFill;
        trustStateLabelText = trustLabel;
        trustDisclaimerText = trustDisclaimer;
        stageHeaderText = stageHeader;
        stageProgressText = stageProgress;
        promptBodyText = promptBody;
        choicesContainerRoot = choicesRoot;
        choiceButtons = buttons;
        choiceButtonTexts = buttonTexts;
        feedbackContainerRoot = feedbackRoot;
        feedbackBackgroundImage = feedbackBg;
        feedbackTitleText = fbTitle;
        feedbackBodyText = fbBody;
        feedbackActionButton = fbActionBtn;
        feedbackActionButtonText = fbActionBtnText;
        completionPortraitImage = compPortrait;
        completionTitleText = compTitle;
        completionMessageText = compMessage;
        completionCollectionText = compCollection;
        completionContinueButton = compContinueBtn;

        listenersBound = false;
        BindButtonListeners();
        HideAll();
    }

    private void Awake()
    {
        BindButtonListeners();
        HideAll();
    }

    public void BindButtonListeners()
    {
        if (listenersBound)
        {
            return;
        }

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
        BindButtonListeners();

        if (encounterRoot != null)
            encounterRoot.SetActive(true);

        if (stageContentRoot != null)
            stageContentRoot.SetActive(true);

        if (completionPanelRoot != null)
            completionPanelRoot.SetActive(false);

        if (headerTitleText != null)
            headerTitleText.text = "ANIMAL ENCOUNTER";

        if (warningBannerRoot != null)
        {
            bool showWarn = animalData != null && animalData.showWarningBanner && !string.IsNullOrEmpty(animalData.warningBannerText);
            warningBannerRoot.SetActive(showWarn);
            if (showWarn && warningBannerText != null)
            {
                warningBannerText.text = animalData.warningBannerText;
            }
        }

        if (animalData != null)
        {
            if (animalNameText != null)
                animalNameText.text = animalData.animalName.ToUpperInvariant();

            if (animalSpeciesText != null)
                animalSpeciesText.text = animalData.speciesSubtitle;

            if (animalPortraitImage != null)
            {
                animalPortraitImage.sprite = animalData.portraitSprite;
                animalPortraitImage.enabled = animalData.portraitSprite != null;
            }
        }

        UpdateTreatCount(currentTreats);
        UpdateTrustIndicator(trustState, trustProgress, showTrust);
    }

    public void ShowStage(RescueStageData stage, int stageIndex, int totalStages, int currentTreats, bool encounterUsesTrust)
    {
        if (stage == null)
        {
            return;
        }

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
            promptBodyText.text = formattedPrompt;
        }

        if (trustContainerRoot != null)
        {
            trustContainerRoot.SetActive(encounterUsesTrust && stage.showTrustIndicator);
        }

        // Populate choice buttons
        if (choiceButtons != null)
        {
            int choiceCount = stage.choices != null ? stage.choices.Length : 0;
            for (int i = 0; i < choiceButtons.Length; i++)
            {
                Button btn = choiceButtons[i];
                if (btn == null)
                {
                    continue;
                }

                bool hasChoice = i < choiceCount && stage.choices[i] != null;
                btn.gameObject.SetActive(hasChoice);
                btn.interactable = hasChoice;

                if (hasChoice && choiceButtonTexts != null && i < choiceButtonTexts.Length && choiceButtonTexts[i] != null)
                {
                    RescueChoiceData choice = stage.choices[i];
                    string label = string.IsNullOrEmpty(choice.choiceLabel) ? ((char)('A' + i)).ToString() : choice.choiceLabel;
                    choiceButtonTexts[i].text = $"[{label}]  {choice.choiceText}";
                }
            }
        }
    }

    public void SetChoiceButtonsInteractable(bool interactable)
    {
        if (choiceButtons == null)
        {
            return;
        }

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
        SetChoiceButtonsInteractable(false);

        if (choicesContainerRoot != null)
            choicesContainerRoot.SetActive(false);

        if (feedbackContainerRoot != null)
            feedbackContainerRoot.SetActive(true);

        if (feedbackBackgroundImage != null)
            feedbackBackgroundImage.color = result.isCorrect ? correctFeedbackBgColor : incorrectFeedbackBgColor;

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
        if (stageContentRoot != null)
            stageContentRoot.SetActive(false);

        if (feedbackContainerRoot != null)
            feedbackContainerRoot.SetActive(false);

        if (choicesContainerRoot != null)
            choicesContainerRoot.SetActive(false);

        if (warningBannerRoot != null)
            warningBannerRoot.SetActive(false);

        if (completionPanelRoot != null)
            completionPanelRoot.SetActive(true);

        if (completionPortraitImage != null && animalData != null)
        {
            completionPortraitImage.sprite = animalData.portraitSprite;
            completionPortraitImage.enabled = animalData.portraitSprite != null;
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
            treatCountBadgeText.text = $"Treats: {treatCount}";
        }
    }

    public void UpdateTrustIndicator(TrustState state, float normalizedProgress, bool applicable)
    {
        if (trustContainerRoot != null)
        {
            trustContainerRoot.SetActive(applicable);
        }

        if (!applicable)
        {
            return;
        }

        if (trustFillImage != null)
        {
            trustFillImage.fillAmount = Mathf.Clamp01(normalizedProgress);
            trustFillImage.color = TrustManager.GetStateColor(state);
        }

        if (trustStateLabelText != null)
        {
            trustStateLabelText.text = $"COMFORT LEVEL: {TrustManager.GetDisplayLabel(state)}";
        }

        if (trustDisclaimerText != null)
        {
            trustDisclaimerText.text = "Comfort gauge is a guide only — never force contact with a stray animal.";
        }
    }

    public void HideAll()
    {
        if (encounterRoot != null)
            encounterRoot.SetActive(false);
    }

    private void HandleChoiceClick(int choiceIndex)
    {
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
