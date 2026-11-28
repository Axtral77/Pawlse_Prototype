using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class NPC_DOG : MonoBehaviour, IInteractable
{
    [Header("Data")]
    public NPCDialogue dialogueData;

    [Header("UI Elements")]
    public GameObject dialoguePanel;
    public TMP_Text dialogue;
    public TMP_Text nameText;
    public Image portraitImage;

    private int dialogueIndex;
    private bool isTyping;
    private bool isDialogueActive;

    public bool CanInteract()
    {
        return !isDialogueActive;
    }

    public void Interact()
    {
        if (dialogueData == null)
            return;

        // If dialogue is already showing, clicking interact advances the text
        if (isDialogueActive)
        {
            NextLine();
        }
        else
        {
            StartDialogue();
        }
    }

    private void StartDialogue()
    {
        isDialogueActive = true;
        dialogueIndex = 0;

        if (nameText != null)
            nameText.SetText(dialogueData.NPCname);

        if (portraitImage != null && dialogueData.npcPortrait != null)
            portraitImage.sprite = dialogueData.npcPortrait;

        if (dialoguePanel != null)
            dialoguePanel.SetActive(true);

        StartCoroutine(TypeLine());
    }

    public void NextLine()
    {
        // 1. If currently typing out letters, finish the current line immediately
        if (isTyping)
        {
            StopAllCoroutines();
            dialogue.SetText(dialogueData.dialogueLines[dialogueIndex]);
            isTyping = false;
        }
        // 2. Otherwise move to the next line if available
        else if (++dialogueIndex < dialogueData.dialogueLines.Length)
        {
            StartCoroutine(TypeLine());
        }
        // 3. No more lines left; close dialogue
        else
        {
            EndDialogue();
        }
    }

    public void EndDialogue()
    {
        StopAllCoroutines();
        isDialogueActive = false;
        isTyping = false;

        if (dialogue != null)
            dialogue.SetText("");

        if (dialoguePanel != null)
            dialoguePanel.SetActive(false);
    }

    private IEnumerator TypeLine()
    {
        isTyping = true;
        dialogue.SetText("");

        // Type out character by character
        foreach (char letter in dialogueData.dialogueLines[dialogueIndex])
        {
            dialogue.text += letter;
            yield return new WaitForSeconds(dialogueData.typingSpeed);
        }

        isTyping = false;

        // Check if this specific line is marked to auto-progress
        if (dialogueData.autoProgressLines != null &&
            dialogueData.autoProgressLines.Length > dialogueIndex &&
            dialogueData.autoProgressLines[dialogueIndex])
        {
            yield return new WaitForSeconds(dialogueData.autoProgressDelay);
            NextLine();
        }
    }
}