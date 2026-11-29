#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

public static class CharacterSelectionSceneBuilder
{
    [MenuItem("Tools/Pawlse/Build Character Selection Scene")]
    public static void BuildScene()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/CharacterSelection.unity", OpenSceneMode.Single);

        // Clear existing root objects so we build a clean hierarchy
        foreach (var root in scene.GetRootGameObjects())
        {
            Object.DestroyImmediate(root);
        }

        // Load sprites
        Sprite bgSprite = LoadSingleSprite("Assets/UI/CharacterSelection/CharacterSelection_BG.png");
        Sprite headerSprite = LoadSingleSprite("Assets/UI/CharacterSelection/Header_ChooseHero.png");
        Sprite boyCardSprite = LoadSingleSprite("Assets/UI/CharacterSelection/Card_Boy.png");
        Sprite girlCardSprite = LoadSingleSprite("Assets/UI/CharacterSelection/Card_Girl.png");
        Sprite goldBtnBlank = LoadSingleSprite("Assets/UI/CharacterSelection/Btn_Gold_Blank.png");
        Sprite brownBtnBlank = LoadSingleSprite("Assets/UI/CharacterSelection/Btn_Brown_Blank.png");

        // Load sliced sprites from Dialogue sheet
        Object[] dialogueSheetAssets = AssetDatabase.LoadAllAssetsAtPath(
            "Assets/UI/DIalogue/Gemini_Generated_Image_2ku7wz2ku7wz2ku7-removebg-preview.png");
        Sprite dialogueBoxSprite = FindSubSprite(dialogueSheetAssets, "Gemini_Generated_Image_2ku7wz2ku7wz2ku7-removebg-preview_0");
        Sprite boyPortraitSprite = FindSubSprite(dialogueSheetAssets, "Gemini_Generated_Image_2ku7wz2ku7wz2ku7-removebg-preview_8");
        Sprite girlPortraitSprite = FindSubSprite(dialogueSheetAssets, "Gemini_Generated_Image_2ku7wz2ku7wz2ku7-removebg-preview_9");
        Sprite dogPortraitSprite = FindSubSprite(dialogueSheetAssets, "Gemini_Generated_Image_2ku7wz2ku7wz2ku7-removebg-preview_10");

        NPCDialogue introDialogueAsset = AssetDatabase.LoadAssetAtPath<NPCDialogue>(
            "Assets/NPC/CharacterSelectionDialogue.asset");
        TMP_FontAsset fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");

        // 1. Main Camera
        GameObject camObj = new GameObject("Main Camera");
        camObj.tag = "MainCamera";
        Camera cam = camObj.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.15f, 0.22f, 0.35f, 1f);
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        camObj.transform.position = new Vector3(0f, 0f, -10f);
        camObj.AddComponent<AudioListener>();
        camObj.AddComponent<UniversalAdditionalCameraData>();

        // 2. Global Light 2D
        GameObject lightObj = new GameObject("Global Light 2D");
        Light2D light2D = lightObj.AddComponent<Light2D>();
        light2D.lightType = Light2D.LightType.Global;
        light2D.intensity = 1f;

        // 3. EventSystem
        GameObject eventSystemObj = new GameObject("EventSystem");
        eventSystemObj.AddComponent<EventSystem>();
        eventSystemObj.AddComponent<InputSystemUIInputModule>();

        // 4. Canvas (Screen Space - Overlay, Scale With Screen Size 1920x1080)
        GameObject canvasObj = new GameObject("Canvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        canvasObj.AddComponent<GraphicRaycaster>();

        // 4a. Full-Screen Background Image
        GameObject bgObj = CreateUIObject("Background", canvasObj.transform);
        RectTransform bgRect = bgObj.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;
        Image bgImage = bgObj.AddComponent<Image>();
        bgImage.sprite = bgSprite;
        bgImage.color = Color.white;
        bgImage.preserveAspect = false;

        // Subtle vignette/tint backing behind UI so cards and text pop cleanly
        GameObject tintObj = CreateUIObject("BackgroundTint", canvasObj.transform);
        RectTransform tintRect = tintObj.GetComponent<RectTransform>();
        tintRect.anchorMin = Vector2.zero;
        tintRect.anchorMax = Vector2.one;
        tintRect.offsetMin = Vector2.zero;
        tintRect.offsetMax = Vector2.zero;
        Image tintImage = tintObj.AddComponent<Image>();
        tintImage.color = new Color(0.05f, 0.08f, 0.14f, 0.25f);
        tintImage.raycastTarget = false;

        // 4b. Header Banner ("CHOOSE YOUR RESCUE HERO")
        GameObject headerObj = CreateUIObject("HeaderBanner", canvasObj.transform);
        RectTransform headerRect = headerObj.GetComponent<RectTransform>();
        headerRect.anchorMin = new Vector2(0.5f, 1f);
        headerRect.anchorMax = new Vector2(0.5f, 1f);
        headerRect.pivot = new Vector2(0.5f, 1f);
        headerRect.anchoredPosition = new Vector2(0f, -24f);
        headerRect.sizeDelta = new Vector2(1050f, 92f);
        Image headerImage = headerObj.AddComponent<Image>();
        headerImage.sprite = headerSprite;
        headerImage.preserveAspect = true;
        headerImage.raycastTarget = false;

        // 4c. Instruction Banner Pill ("Select the character you want to use throughout your rescue adventure.")
        GameObject instructionPanelObj = CreateUIObject("InstructionBanner", canvasObj.transform);
        RectTransform instructionPanelRect = instructionPanelObj.GetComponent<RectTransform>();
        instructionPanelRect.anchorMin = new Vector2(0.5f, 1f);
        instructionPanelRect.anchorMax = new Vector2(0.5f, 1f);
        instructionPanelRect.pivot = new Vector2(0.5f, 1f);
        instructionPanelRect.anchoredPosition = new Vector2(0f, -124f);
        instructionPanelRect.sizeDelta = new Vector2(1180f, 58f);
        Image instructionPanelImg = instructionPanelObj.AddComponent<Image>();
        instructionPanelImg.color = new Color(0.14f, 0.09f, 0.05f, 0.82f);
        Outline instructionOutline = instructionPanelObj.AddComponent<Outline>();
        instructionOutline.effectColor = new Color(0.95f, 0.72f, 0.24f, 0.9f);
        instructionOutline.effectDistance = new Vector2(2f, -2f);

        TextMeshProUGUI instructionText = CreateTMPText(
            "InstructionText",
            instructionPanelObj.transform,
            fontAsset,
            "Select the character you want to use throughout your rescue adventure.",
            28f,
            new Color(1f, 0.96f, 0.84f, 1f),
            TextAlignmentOptions.Center,
            FontStyles.Bold);
        StretchFull(instructionText.rectTransform, 16f, 6f);

        // 4d. Character Selection Container (Boy & Girl Cards + Confirm Character Button)
        GameObject selectionContainer = CreateUIObject("SelectionContainer", canvasObj.transform);
        RectTransform selRect = selectionContainer.GetComponent<RectTransform>();
        selRect.anchorMin = new Vector2(0.5f, 0.5f);
        selRect.anchorMax = new Vector2(0.5f, 0.5f);
        selRect.pivot = new Vector2(0.5f, 0.5f);
        selRect.anchoredPosition = new Vector2(0f, 35f);
        selRect.sizeDelta = new Vector2(1100f, 560f);
        CanvasGroup selectionCanvasGroup = selectionContainer.AddComponent<CanvasGroup>();

        // BOY Card Column
        GameObject boyContainer = CreateUIObject("BoyColumn", selectionContainer.transform);
        RectTransform boyColRect = boyContainer.GetComponent<RectTransform>();
        boyColRect.anchorMin = new Vector2(0.5f, 0.5f);
        boyColRect.anchorMax = new Vector2(0.5f, 0.5f);
        boyColRect.pivot = new Vector2(0.5f, 0.5f);
        boyColRect.anchoredPosition = new Vector2(-240f, 45f);
        boyColRect.sizeDelta = new Vector2(320f, 430f);

        GameObject boyCardObj = CreateUIObject("BoyCardButton", boyContainer.transform);
        RectTransform boyCardRect = boyCardObj.GetComponent<RectTransform>();
        boyCardRect.anchorMin = new Vector2(0.5f, 1f);
        boyCardRect.anchorMax = new Vector2(0.5f, 1f);
        boyCardRect.pivot = new Vector2(0.5f, 1f);
        boyCardRect.anchoredPosition = new Vector2(0f, 0f);
        boyCardRect.sizeDelta = new Vector2(260f, 355f);
        Image boyCardImg = boyCardObj.AddComponent<Image>();
        boyCardImg.sprite = boyCardSprite;
        boyCardImg.preserveAspect = true;
        Button boyCardBtn = boyCardObj.AddComponent<Button>();
        boyCardBtn.targetGraphic = boyCardImg;
        Outline boyOutline = boyCardObj.AddComponent<Outline>();
        boyOutline.effectColor = new Color(1f, 0.84f, 0.18f, 1f);
        boyOutline.effectDistance = new Vector2(6f, -6f);
        boyOutline.enabled = false;

        GameObject boySelectBtnObj = CreateUIObject("BoySelectButton", boyContainer.transform);
        RectTransform boySelectBtnRect = boySelectBtnObj.GetComponent<RectTransform>();
        boySelectBtnRect.anchorMin = new Vector2(0.5f, 0f);
        boySelectBtnRect.anchorMax = new Vector2(0.5f, 0f);
        boySelectBtnRect.pivot = new Vector2(0.5f, 0f);
        boySelectBtnRect.anchoredPosition = new Vector2(0f, 0f);
        boySelectBtnRect.sizeDelta = new Vector2(220f, 62f);
        Image boySelectBtnImg = boySelectBtnObj.AddComponent<Image>();
        boySelectBtnImg.sprite = brownBtnBlank;
        boySelectBtnImg.preserveAspect = false;
        Button boySelectBtn = boySelectBtnObj.AddComponent<Button>();
        boySelectBtn.targetGraphic = boySelectBtnImg;
        TextMeshProUGUI boySelectBtnLabel = CreateTMPText(
            "Label",
            boySelectBtnObj.transform,
            fontAsset,
            "SELECT BOY",
            24f,
            new Color(1f, 0.92f, 0.65f, 1f),
            TextAlignmentOptions.Center,
            FontStyles.Bold);
        StretchFull(boySelectBtnLabel.rectTransform, 8f, 4f);

        // GIRL Card Column
        GameObject girlContainer = CreateUIObject("GirlColumn", selectionContainer.transform);
        RectTransform girlColRect = girlContainer.GetComponent<RectTransform>();
        girlColRect.anchorMin = new Vector2(0.5f, 0.5f);
        girlColRect.anchorMax = new Vector2(0.5f, 0.5f);
        girlColRect.pivot = new Vector2(0.5f, 0.5f);
        girlColRect.anchoredPosition = new Vector2(240f, 45f);
        girlColRect.sizeDelta = new Vector2(320f, 430f);

        GameObject girlCardObj = CreateUIObject("GirlCardButton", girlContainer.transform);
        RectTransform girlCardRect = girlCardObj.GetComponent<RectTransform>();
        girlCardRect.anchorMin = new Vector2(0.5f, 1f);
        girlCardRect.anchorMax = new Vector2(0.5f, 1f);
        girlCardRect.pivot = new Vector2(0.5f, 1f);
        girlCardRect.anchoredPosition = new Vector2(0f, 0f);
        girlCardRect.sizeDelta = new Vector2(260f, 355f);
        Image girlCardImg = girlCardObj.AddComponent<Image>();
        girlCardImg.sprite = girlCardSprite;
        girlCardImg.preserveAspect = true;
        Button girlCardBtn = girlCardObj.AddComponent<Button>();
        girlCardBtn.targetGraphic = girlCardImg;
        Outline girlOutline = girlCardObj.AddComponent<Outline>();
        girlOutline.effectColor = new Color(1f, 0.84f, 0.18f, 1f);
        girlOutline.effectDistance = new Vector2(6f, -6f);
        girlOutline.enabled = false;

        GameObject girlSelectBtnObj = CreateUIObject("GirlSelectButton", girlContainer.transform);
        RectTransform girlSelectBtnRect = girlSelectBtnObj.GetComponent<RectTransform>();
        girlSelectBtnRect.anchorMin = new Vector2(0.5f, 0f);
        girlSelectBtnRect.anchorMax = new Vector2(0.5f, 0f);
        girlSelectBtnRect.pivot = new Vector2(0.5f, 0f);
        girlSelectBtnRect.anchoredPosition = new Vector2(0f, 0f);
        girlSelectBtnRect.sizeDelta = new Vector2(220f, 62f);
        Image girlSelectBtnImg = girlSelectBtnObj.AddComponent<Image>();
        girlSelectBtnImg.sprite = brownBtnBlank;
        girlSelectBtnImg.preserveAspect = false;
        Button girlSelectBtn = girlSelectBtnObj.AddComponent<Button>();
        girlSelectBtn.targetGraphic = girlSelectBtnImg;
        TextMeshProUGUI girlSelectBtnLabel = CreateTMPText(
            "Label",
            girlSelectBtnObj.transform,
            fontAsset,
            "SELECT GIRL",
            24f,
            new Color(1f, 0.92f, 0.65f, 1f),
            TextAlignmentOptions.Center,
            FontStyles.Bold);
        StretchFull(girlSelectBtnLabel.rectTransform, 8f, 4f);

        // Selected Status Text
        GameObject statusObj = CreateUIObject("SelectedStatusText", selectionContainer.transform);
        RectTransform statusRect = statusObj.GetComponent<RectTransform>();
        statusRect.anchorMin = new Vector2(0.5f, 0f);
        statusRect.anchorMax = new Vector2(0.5f, 0f);
        statusRect.pivot = new Vector2(0.5f, 0f);
        statusRect.anchoredPosition = new Vector2(0f, 76f);
        statusRect.sizeDelta = new Vector2(800f, 38f);
        TextMeshProUGUI selectedStatusTMP = statusObj.AddComponent<TextMeshProUGUI>();
        selectedStatusTMP.font = fontAsset;
        selectedStatusTMP.text = "Please read the introduction below first.";
        selectedStatusTMP.fontSize = 23f;
        selectedStatusTMP.fontStyle = FontStyles.Bold;
        selectedStatusTMP.color = new Color(1f, 0.95f, 0.75f, 1f);
        selectedStatusTMP.alignment = TextAlignmentOptions.Center;
        Outline statusShadow = statusObj.AddComponent<Outline>();
        statusShadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
        statusShadow.effectDistance = new Vector2(2f, -2f);

        // Confirm Character Button ("Confirm Character")
        GameObject confirmBtnObj = CreateUIObject("ConfirmCharacterButton", selectionContainer.transform);
        RectTransform confirmBtnRect = confirmBtnObj.GetComponent<RectTransform>();
        confirmBtnRect.anchorMin = new Vector2(0.5f, 0f);
        confirmBtnRect.anchorMax = new Vector2(0.5f, 0f);
        confirmBtnRect.pivot = new Vector2(0.5f, 0f);
        confirmBtnRect.anchoredPosition = new Vector2(0f, 0f);
        confirmBtnRect.sizeDelta = new Vector2(360f, 72f);
        Image confirmBtnImg = confirmBtnObj.AddComponent<Image>();
        confirmBtnImg.sprite = goldBtnBlank;
        confirmBtnImg.preserveAspect = false;
        Button confirmBtn = confirmBtnObj.AddComponent<Button>();
        confirmBtn.targetGraphic = confirmBtnImg;
        confirmBtn.interactable = false;

        TextMeshProUGUI confirmBtnTMP = CreateTMPText(
            "ConfirmButtonText",
            confirmBtnObj.transform,
            fontAsset,
            "Confirm Character",
            28f,
            new Color(0.22f, 0.11f, 0.02f, 1f),
            TextAlignmentOptions.Center,
            FontStyles.Bold);
        StretchFull(confirmBtnTMP.rectTransform, 12f, 6f);

        // 4e. Bottom Dialogue Panel
        GameObject dialoguePanelObj = CreateUIObject("DialoguePanel", canvasObj.transform);
        RectTransform dialoguePanelRect = dialoguePanelObj.GetComponent<RectTransform>();
        dialoguePanelRect.anchorMin = new Vector2(0.5f, 0f);
        dialoguePanelRect.anchorMax = new Vector2(0.5f, 0f);
        dialoguePanelRect.pivot = new Vector2(0.5f, 0f);
        dialoguePanelRect.anchoredPosition = new Vector2(0f, 18f);
        dialoguePanelRect.sizeDelta = new Vector2(1460f, 220f);
        Image dialoguePanelImg = dialoguePanelObj.AddComponent<Image>();
        if (dialogueBoxSprite != null)
        {
            dialoguePanelImg.sprite = dialogueBoxSprite;
            dialoguePanelImg.color = Color.white;
        }
        else
        {
            dialoguePanelImg.color = new Color(0.95f, 0.92f, 0.85f, 0.97f);
        }

        // Also allow clicking the dialogue panel itself to advance dialogue
        Button dialoguePanelClickBtn = dialoguePanelObj.AddComponent<Button>();
        dialoguePanelClickBtn.transition = Selectable.Transition.None;

        // Portrait inside Dialogue Panel
        GameObject portraitObj = CreateUIObject("PortraitImage", dialoguePanelObj.transform);
        RectTransform portraitRect = portraitObj.GetComponent<RectTransform>();
        portraitRect.anchorMin = new Vector2(0f, 0.5f);
        portraitRect.anchorMax = new Vector2(0f, 0.5f);
        portraitRect.pivot = new Vector2(0f, 0.5f);
        portraitRect.anchoredPosition = new Vector2(36f, 0f);
        portraitRect.sizeDelta = new Vector2(148f, 148f);
        Image portraitImg = portraitObj.AddComponent<Image>();
        portraitImg.sprite = dogPortraitSprite != null ? dogPortraitSprite : boyPortraitSprite;
        portraitImg.preserveAspect = true;
        portraitImg.raycastTarget = false;

        // Speaker Name Header inside Dialogue Panel
        GameObject speakerObj = CreateUIObject("SpeakerNameText", dialoguePanelObj.transform);
        RectTransform speakerRect = speakerObj.GetComponent<RectTransform>();
        speakerRect.anchorMin = new Vector2(0f, 1f);
        speakerRect.anchorMax = new Vector2(1f, 1f);
        speakerRect.pivot = new Vector2(0.5f, 1f);
        speakerRect.offsetMin = new Vector2(210f, -54f);
        speakerRect.offsetMax = new Vector2(-210f, -14f);
        TextMeshProUGUI speakerTMP = speakerObj.AddComponent<TextMeshProUGUI>();
        speakerTMP.font = fontAsset;
        speakerTMP.text = "PAWLSE Rescue Community";
        speakerTMP.fontSize = 26f;
        speakerTMP.fontStyle = FontStyles.Bold;
        speakerTMP.color = new Color(0.42f, 0.22f, 0.08f, 1f);
        speakerTMP.alignment = TextAlignmentOptions.Left;
        speakerTMP.raycastTarget = false;

        // Dialogue Body Text inside Dialogue Panel
        GameObject dialogueTextObj = CreateUIObject("DialogueText", dialoguePanelObj.transform);
        RectTransform dialogueTextRect = dialogueTextObj.GetComponent<RectTransform>();
        dialogueTextRect.anchorMin = Vector2.zero;
        dialogueTextRect.anchorMax = Vector2.one;
        dialogueTextRect.offsetMin = new Vector2(210f, 24f);
        dialogueTextRect.offsetMax = new Vector2(-220f, -56f);
        TextMeshProUGUI dialogueTMP = dialogueTextObj.AddComponent<TextMeshProUGUI>();
        dialogueTMP.font = fontAsset;
        dialogueTMP.text = "Before beginning your adventure, you must choose your character. You will become a volunteer of the PAWLSE animal rescue community. Your responsibility is to help stray animals, respond to rescue reports, and make the park a safer place for every animal.";
        dialogueTMP.fontSize = 25f;
        dialogueTMP.fontStyle = FontStyles.Normal;
        dialogueTMP.color = new Color(0.18f, 0.12f, 0.06f, 1f);
        dialogueTMP.alignment = TextAlignmentOptions.TopLeft;
        dialogueTMP.textWrappingMode = TextWrappingModes.Normal;
        dialogueTMP.raycastTarget = false;

        // Next / Continue Button inside Dialogue Panel
        GameObject continueBtnObj = CreateUIObject("ContinueDialogueButton", dialoguePanelObj.transform);
        RectTransform continueBtnRect = continueBtnObj.GetComponent<RectTransform>();
        continueBtnRect.anchorMin = new Vector2(1f, 0f);
        continueBtnRect.anchorMax = new Vector2(1f, 0f);
        continueBtnRect.pivot = new Vector2(1f, 0f);
        continueBtnRect.anchoredPosition = new Vector2(-28f, 22f);
        continueBtnRect.sizeDelta = new Vector2(170f, 54f);
        Image continueBtnImg = continueBtnObj.AddComponent<Image>();
        continueBtnImg.sprite = goldBtnBlank;
        Button continueBtn = continueBtnObj.AddComponent<Button>();
        continueBtn.targetGraphic = continueBtnImg;

        TextMeshProUGUI continueBtnLabel = CreateTMPText(
            "ContinueLabel",
            continueBtnObj.transform,
            fontAsset,
            "Next",
            22f,
            new Color(0.22f, 0.11f, 0.02f, 1f),
            TextAlignmentOptions.Center,
            FontStyles.Bold);
        StretchFull(continueBtnLabel.rectTransform, 6f, 4f);

        // 5. CharacterSelectionManager Controller
        GameObject managerObj = new GameObject("CharacterSelectionManager");
        CharacterSelectionManager manager = managerObj.AddComponent<CharacterSelectionManager>();

        SerializedObject so = new SerializedObject(manager);
        so.FindProperty("introDialogueData").objectReferenceValue = introDialogueAsset;
        so.FindProperty("introDialogueText").stringValue =
            "Before beginning your adventure, you must choose your character. You will become a volunteer of the PAWLSE animal rescue community. Your responsibility is to help stray animals, respond to rescue reports, and make the park a safer place for every animal.";
        so.FindProperty("selectionPromptText").stringValue =
            "Select the character you want to use throughout your rescue adventure.";
        so.FindProperty("speakerName").stringValue = "PAWLSE Rescue Community";
        so.FindProperty("typingSpeed").floatValue = 0.025f;

        so.FindProperty("dialoguePanel").objectReferenceValue = dialoguePanelObj;
        so.FindProperty("dialogueText").objectReferenceValue = dialogueTMP;
        so.FindProperty("speakerNameText").objectReferenceValue = speakerTMP;
        so.FindProperty("portraitImage").objectReferenceValue = portraitImg;
        so.FindProperty("continueDialogueButton").objectReferenceValue = continueBtn;
        so.FindProperty("continueButtonLabel").objectReferenceValue = continueBtnLabel;

        so.FindProperty("selectionContainer").objectReferenceValue = selectionContainer;
        so.FindProperty("selectionCanvasGroup").objectReferenceValue = selectionCanvasGroup;
        so.FindProperty("instructionBannerText").objectReferenceValue = instructionText;
        so.FindProperty("selectedStatusText").objectReferenceValue = selectedStatusTMP;

        so.FindProperty("boyCardButton").objectReferenceValue = boyCardBtn;
        so.FindProperty("boySelectButton").objectReferenceValue = boySelectBtn;
        so.FindProperty("girlCardButton").objectReferenceValue = girlCardBtn;
        so.FindProperty("girlSelectButton").objectReferenceValue = girlSelectBtn;
        so.FindProperty("boyCardImage").objectReferenceValue = boyCardImg;
        so.FindProperty("girlCardImage").objectReferenceValue = girlCardImg;
        so.FindProperty("boySelectionOutline").objectReferenceValue = boyOutline;
        so.FindProperty("girlSelectionOutline").objectReferenceValue = girlOutline;
        so.FindProperty("boySelectButtonText").objectReferenceValue = boySelectBtnLabel;
        so.FindProperty("girlSelectButtonText").objectReferenceValue = girlSelectBtnLabel;

        so.FindProperty("defaultPortrait").objectReferenceValue = dogPortraitSprite;
        so.FindProperty("boyPortrait").objectReferenceValue = boyPortraitSprite;
        so.FindProperty("girlPortrait").objectReferenceValue = girlPortraitSprite;

        so.FindProperty("confirmCharacterButton").objectReferenceValue = confirmBtn;
        so.FindProperty("confirmButtonText").objectReferenceValue = confirmBtnTMP;
        so.FindProperty("nextSceneName").stringValue = "GameScreen";
        so.ApplyModifiedPropertiesWithoutUndo();

        // Wire persistent onClick listeners for Inspector visibility as well
        UnityEditor.Events.UnityEventTools.AddPersistentListener(boyCardBtn.onClick, manager.SelectBoy);
        UnityEditor.Events.UnityEventTools.AddPersistentListener(boySelectBtn.onClick, manager.SelectBoy);
        UnityEditor.Events.UnityEventTools.AddPersistentListener(girlCardBtn.onClick, manager.SelectGirl);
        UnityEditor.Events.UnityEventTools.AddPersistentListener(girlSelectBtn.onClick, manager.SelectGirl);
        UnityEditor.Events.UnityEventTools.AddPersistentListener(confirmBtn.onClick, manager.ConfirmCharacter);
        UnityEditor.Events.UnityEventTools.AddPersistentListener(continueBtn.onClick, manager.OnContinueDialogueClicked);
        UnityEditor.Events.UnityEventTools.AddPersistentListener(dialoguePanelClickBtn.onClick, manager.OnContinueDialogueClicked);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("CharacterSelection scene built and saved successfully!");
    }

    private static Sprite LoadSingleSprite(string assetPath)
    {
        Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        if (s != null) return s;
        Object[] all = AssetDatabase.LoadAllAssetsAtPath(assetPath);
        return all.OfType<Sprite>().FirstOrDefault();
    }

    private static Sprite FindSubSprite(Object[] assets, string name)
    {
        if (assets == null) return null;
        return assets.OfType<Sprite>().FirstOrDefault(s => s.name == name);
    }

    private static GameObject CreateUIObject(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(parent, false);
        return go;
    }

    private static TextMeshProUGUI CreateTMPText(
        string name,
        Transform parent,
        TMP_FontAsset font,
        string text,
        float fontSize,
        Color color,
        TextAlignmentOptions alignment,
        FontStyles style)
    {
        GameObject go = CreateUIObject(name, parent);
        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.font = font;
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.fontStyle = style;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static void StretchFull(RectTransform rt, float padX, float padY)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(padX, padY);
        rt.offsetMax = new Vector2(-padX, -padY);
    }
}
#endif
