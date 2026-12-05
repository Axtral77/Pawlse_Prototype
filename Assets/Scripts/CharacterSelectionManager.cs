using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class CharacterSelectionManager : MonoBehaviour
{
    public enum CharacterType
    {
        None = -1,
        Boy = 0,
        Girl = 1
    }

    [Header("Dialogue Configuration")]
    [SerializeField] private NPCDialogue introDialogueData;
    [TextArea(3, 6)]
    [SerializeField] private string introDialogueText =
        "Before beginning your adventure, you must choose your character. You will become a volunteer of the PAWLSE animal rescue community. Your responsibility is to help stray animals, respond to rescue reports, and make the park a safer place for every animal.";
    [TextArea(2, 4)]
    [SerializeField] private string selectionPromptText =
        "Select the character you want to use throughout your rescue adventure.";
    [SerializeField] private string speakerName = "PAWLSE Rescue Community";
    [SerializeField] private float typingSpeed = 0.025f;

    [Header("Dialogue UI References")]
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private TMP_Text dialogueText;
    [SerializeField] private TMP_Text speakerNameText;
    [SerializeField] private Image portraitImage;
    [SerializeField] private Button continueDialogueButton;
    [SerializeField] private TMP_Text continueButtonLabel;

    [Header("Character Selection UI References")]
    [SerializeField] private GameObject selectionContainer;
    [SerializeField] private CanvasGroup selectionCanvasGroup;
    [SerializeField] private TMP_Text instructionBannerText;
    [SerializeField] private TMP_Text selectedStatusText;
    [SerializeField] private Button boyCardButton;
    [SerializeField] private Button boySelectButton;
    [SerializeField] private Button girlCardButton;
    [SerializeField] private Button girlSelectButton;
    [SerializeField] private Image boyCardImage;
    [SerializeField] private Image girlCardImage;
    [SerializeField] private Outline boySelectionOutline;
    [SerializeField] private Outline girlSelectionOutline;
    [SerializeField] private TMP_Text boySelectButtonText;
    [SerializeField] private TMP_Text girlSelectButtonText;

    [Header("Portraits (Optional)")]
    [SerializeField] private Sprite defaultPortrait;
    [SerializeField] private Sprite boyPortrait;
    [SerializeField] private Sprite girlPortrait;

    [Header("Confirm & Navigation")]
    [SerializeField] private Button confirmCharacterButton;
    [SerializeField] private TMP_Text confirmButtonText;
    [SerializeField] private string nextSceneName = "GameScreen";

    private CharacterType selectedCharacter = CharacterType.None;
    private int dialogueStepIndex;
    private bool isTyping;
    private bool isSelectionUnlocked;
    private string currentTargetLine = "";
    private Coroutine typingCoroutine;

    private static readonly Color SelectedCardTint = new Color(1f, 1f, 1f, 1f);
    private static readonly Color UnselectedCardTint = new Color(0.78f, 0.78f, 0.82f, 0.92f);
    private static readonly Color LockedCardTint = new Color(0.55f, 0.55f, 0.6f, 0.65f);
    private static readonly Color HighlightOutlineColor = new Color(1f, 0.84f, 0.18f, 1f);

    private void Awake()
    {
        if (boyCardButton != null)
        {
            boyCardButton.onClick.RemoveListener(SelectBoy);
            boyCardButton.onClick.AddListener(SelectBoy);
        }

        if (boySelectButton != null)
        {
            boySelectButton.onClick.RemoveListener(SelectBoy);
            boySelectButton.onClick.AddListener(SelectBoy);
        }

        if (girlCardButton != null)
        {
            girlCardButton.onClick.RemoveListener(SelectGirl);
            girlCardButton.onClick.AddListener(SelectGirl);
        }

        if (girlSelectButton != null)
        {
            girlSelectButton.onClick.RemoveListener(SelectGirl);
            girlSelectButton.onClick.AddListener(SelectGirl);
        }

        if (confirmCharacterButton != null)
        {
            confirmCharacterButton.onClick.RemoveListener(ConfirmCharacter);
            confirmCharacterButton.onClick.AddListener(ConfirmCharacter);
        }

        if (continueDialogueButton != null)
        {
            continueDialogueButton.onClick.RemoveListener(OnContinueDialogueClicked);
            continueDialogueButton.onClick.AddListener(OnContinueDialogueClicked);
        }
    }

    private void Start()
    {
        selectedCharacter = CharacterType.None;
        dialogueStepIndex = 0;
        isSelectionUnlocked = false;

        if (introDialogueData != null)
        {
            if (!string.IsNullOrEmpty(introDialogueData.NPCname))
            {
                speakerName = introDialogueData.NPCname;
            }
            if (introDialogueData.dialogueLines != null && introDialogueData.dialogueLines.Length >= 1 &&
                !string.IsNullOrEmpty(introDialogueData.dialogueLines[0]))
            {
                introDialogueText = introDialogueData.dialogueLines[0];
            }
            if (introDialogueData.dialogueLines != null && introDialogueData.dialogueLines.Length >= 2 &&
                !string.IsNullOrEmpty(introDialogueData.dialogueLines[1]))
            {
                selectionPromptText = introDialogueData.dialogueLines[1];
            }
            if (introDialogueData.npcPortrait != null && defaultPortrait == null)
            {
                defaultPortrait = introDialogueData.npcPortrait;
            }
        }

        SetSelectionUIInteractable(false);
        UpdateConfirmButtonState();

        if (instructionBannerText != null)
        {
            instructionBannerText.text = "Listen to the PAWLSE introduction to begin...";
        }

        if (selectedStatusText != null)
        {
            selectedStatusText.text = "Please read the introduction below first.";
        }

        StartIntroDialogue();
    }

    private void Update()
    {
        // Allow advancing the intro dialogue using keyboard shortcuts
        if (!isSelectionUnlocked || isTyping)
        {
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.E))
            {
                OnContinueDialogueClicked();
            }
        }
    }

    private void StartIntroDialogue()
    {
        dialogueStepIndex = 0;

        if (dialoguePanel != null)
        {
            dialoguePanel.SetActive(true);
        }

        if (speakerNameText != null)
        {
            speakerNameText.text = speakerName;
        }

        if (portraitImage != null && defaultPortrait != null)
        {
            portraitImage.sprite = defaultPortrait;
        }

        if (continueDialogueButton != null)
        {
            continueDialogueButton.gameObject.SetActive(true);
        }

        if (continueButtonLabel != null)
        {
            continueButtonLabel.text = "Next";
        }

        ShowDialogueLine(introDialogueText);
    }

    private void ShowDialogueLine(string line)
    {
        currentTargetLine = line;

        if (typingCoroutine != null)
        {
            StopCoroutine(typingCoroutine);
        }

        typingCoroutine = StartCoroutine(TypeLineRoutine(line));
    }

    private IEnumerator TypeLineRoutine(string line)
    {
        isTyping = true;

        if (dialogueText != null)
        {
            dialogueText.text = "";
        }

        float delay = Mathf.Max(0.005f, typingSpeed);
        foreach (char letter in line)
        {
            if (dialogueText != null)
            {
                dialogueText.text += letter;
            }
            yield return new WaitForSeconds(delay);
        }

        isTyping = false;
        typingCoroutine = null;
    }

    public void OnContinueDialogueClicked()
    {
        // 1. If currently typing, complete the current text immediately
        if (isTyping)
        {
            if (typingCoroutine != null)
            {
                StopCoroutine(typingCoroutine);
                typingCoroutine = null;
            }

            isTyping = false;
            if (dialogueText != null)
            {
                dialogueText.text = currentTargetLine;
            }
            return;
        }

        // 2. Advance from Step 0 (Intro Dialogue) to Step 1 (Selection Prompt + Unlock Character Selection)
        if (dialogueStepIndex == 0)
        {
            dialogueStepIndex = 1;
            UnlockCharacterSelection();
            ShowDialogueLine(selectionPromptText);

            if (continueButtonLabel != null)
            {
                continueButtonLabel.text = "Choose Hero";
            }
        }
        else
        {
            // Already on selection prompt; ensure selection is unlocked
            if (!isSelectionUnlocked)
            {
                UnlockCharacterSelection();
            }

            if (continueDialogueButton != null)
            {
                continueDialogueButton.gameObject.SetActive(false);
            }
        }
    }

    private void UnlockCharacterSelection()
    {
        isSelectionUnlocked = true;

        if (instructionBannerText != null)
        {
            instructionBannerText.text = selectionPromptText;
        }

        if (selectedStatusText != null)
        {
            selectedStatusText.text = "Choose BOY or GIRL below, then click Confirm Character.";
        }

        SetSelectionUIInteractable(true);
        UpdateCardVisuals();
        UpdateConfirmButtonState();
    }

    private void SetSelectionUIInteractable(bool interactable)
    {
        if (selectionContainer != null)
        {
            selectionContainer.SetActive(true);
        }

        if (selectionCanvasGroup != null)
        {
            selectionCanvasGroup.interactable = interactable;
            selectionCanvasGroup.blocksRaycasts = interactable;
            selectionCanvasGroup.alpha = interactable ? 1f : 0.45f;
        }

        if (boyCardButton != null) boyCardButton.interactable = interactable;
        if (boySelectButton != null) boySelectButton.interactable = interactable;
        if (girlCardButton != null) girlCardButton.interactable = interactable;
        if (girlSelectButton != null) girlSelectButton.interactable = interactable;

        if (!interactable)
        {
            if (boyCardImage != null) boyCardImage.color = LockedCardTint;
            if (girlCardImage != null) girlCardImage.color = LockedCardTint;
            if (boySelectionOutline != null) boySelectionOutline.enabled = false;
            if (girlSelectionOutline != null) girlSelectionOutline.enabled = false;
        }
    }

    public void SelectBoy()
    {
        if (!isSelectionUnlocked)
            return;

        selectedCharacter = CharacterType.Boy;

        if (portraitImage != null && boyPortrait != null)
        {
            portraitImage.sprite = boyPortrait;
        }

        if (selectedStatusText != null)
        {
            selectedStatusText.text = "Selected Character: BOY — Click 'Confirm Character' to begin!";
        }

        if (dialogueText != null && !isTyping)
        {
            dialogueText.text = selectionPromptText + " (Selected: BOY)";
        }

        if (continueDialogueButton != null)
        {
            continueDialogueButton.gameObject.SetActive(false);
        }

        UpdateCardVisuals();
        UpdateConfirmButtonState();
    }

    public void SelectGirl()
    {
        if (!isSelectionUnlocked)
            return;

        selectedCharacter = CharacterType.Girl;

        if (portraitImage != null && girlPortrait != null)
        {
            portraitImage.sprite = girlPortrait;
        }

        if (selectedStatusText != null)
        {
            selectedStatusText.text = "Selected Character: GIRL — Click 'Confirm Character' to begin!";
        }

        if (dialogueText != null && !isTyping)
        {
            dialogueText.text = selectionPromptText + " (Selected: GIRL)";
        }

        if (continueDialogueButton != null)
        {
            continueDialogueButton.gameObject.SetActive(false);
        }

        UpdateCardVisuals();
        UpdateConfirmButtonState();
    }

    private void UpdateCardVisuals()
    {
        bool boySelected = selectedCharacter == CharacterType.Boy;
        bool girlSelected = selectedCharacter == CharacterType.Girl;
        bool anySelected = boySelected || girlSelected;

        if (boyCardImage != null)
        {
            boyCardImage.color = !anySelected || boySelected ? SelectedCardTint : UnselectedCardTint;
            boyCardImage.transform.localScale = boySelected ? new Vector3(1.06f, 1.06f, 1f) : Vector3.one;
        }

        if (girlCardImage != null)
        {
            girlCardImage.color = !anySelected || girlSelected ? SelectedCardTint : UnselectedCardTint;
            girlCardImage.transform.localScale = girlSelected ? new Vector3(1.06f, 1.06f, 1f) : Vector3.one;
        }

        if (boySelectionOutline != null)
        {
            boySelectionOutline.enabled = boySelected;
            boySelectionOutline.effectColor = HighlightOutlineColor;
        }

        if (girlSelectionOutline != null)
        {
            girlSelectionOutline.enabled = girlSelected;
            girlSelectionOutline.effectColor = HighlightOutlineColor;
        }

        if (boySelectButtonText != null)
        {
            boySelectButtonText.text = boySelected ? "SELECTED" : "SELECT BOY";
        }

        if (girlSelectButtonText != null)
        {
            girlSelectButtonText.text = girlSelected ? "SELECTED" : "SELECT GIRL";
        }
    }

    private void UpdateConfirmButtonState()
    {
        bool canConfirm = isSelectionUnlocked && selectedCharacter != CharacterType.None;

        if (confirmCharacterButton != null)
        {
            confirmCharacterButton.interactable = canConfirm;
        }

        if (confirmButtonText != null)
        {
            confirmButtonText.text = "Confirm Character";
            confirmButtonText.color = canConfirm
                ? new Color(0.22f, 0.11f, 0.02f, 1f)
                : new Color(0.22f, 0.11f, 0.02f, 0.55f);
        }
    }

    public void ConfirmCharacter()
    {
        if (!isSelectionUnlocked || selectedCharacter == CharacterType.None)
            return;

        string chosenGender = selectedCharacter == CharacterType.Girl ? "Girl" : "Boy";
        PlayerPrefs.SetString("SelectedCharacter", chosenGender);
        PlayerPrefs.SetInt("SelectedCharacterIndex", (int)selectedCharacter);
        PlayerPrefs.SetInt(MainMenu.SaveExistsKey, 1);
        PlayerPrefs.Save();

        Debug.Log($"Character confirmed: {chosenGender}. Loading scene: {nextSceneName}");

        if (LoadingManager.Instance != null)
        {
            LoadingManager.Instance.LoadScene(nextSceneName);
        }
        else
        {
            SceneManager.LoadScene(nextSceneName);
        }
    }
}
