#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public static class OpeningSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/OpeningScene.unity";
    private const string FontAssetPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
    private const string GoldBtnPath = "Assets/UI/CharacterSelection/Btn_Gold_Blank.png";

    [MenuItem("Tools/Pawlse/Setup Opening Scene UI")]
    public static void SetupScene()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        // Find or verify AudioSource on Narration_1
        GameObject narrationObj = GameObject.Find("Narration_1");
        AudioSource narrationAudio = narrationObj != null ? narrationObj.GetComponent<AudioSource>() : null;
        if (narrationAudio == null)
        {
            Debug.LogWarning("[OpeningSceneBuilder] 'Narration_1' AudioSource not found! Searching any AudioSource in scene...");
            narrationAudio = Object.FindAnyObjectByType<AudioSource>();
        }

        // Clean up any previously created UI or Manager objects if re-running
        GameObject oldCanvas = GameObject.Find("Canvas");
        if (oldCanvas != null) Object.DestroyImmediate(oldCanvas);

        GameObject oldEventSystem = GameObject.Find("EventSystem");
        if (oldEventSystem != null) Object.DestroyImmediate(oldEventSystem);

        GameObject oldManager = GameObject.Find("OpeningSceneManager");
        if (oldManager != null) Object.DestroyImmediate(oldManager);

        // 1. EventSystem
        GameObject eventSystemObj = new GameObject("EventSystem");
        eventSystemObj.AddComponent<EventSystem>();
        eventSystemObj.AddComponent<InputSystemUIInputModule>();

        // 2. Canvas
        GameObject canvasObj = new GameObject("Canvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 |
                                          AdditionalCanvasShaderChannels.Normal |
                                          AdditionalCanvasShaderChannels.Tangent;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasObj.AddComponent<GraphicRaycaster>();

        // Load Font & Sprite
        TMP_FontAsset fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        Sprite goldBtnSprite = AssetDatabase.LoadAssetAtPath<Sprite>(GoldBtnPath);

        // 3. Skip Hint Text (Top-Right subtle indicator)
        GameObject hintObj = new GameObject("SkipHintText");
        hintObj.transform.SetParent(canvasObj.transform, false);
        RectTransform hintRect = hintObj.AddComponent<RectTransform>();
        hintRect.anchorMin = new Vector2(1f, 1f);
        hintRect.anchorMax = new Vector2(1f, 1f);
        hintRect.pivot = new Vector2(1f, 1f);
        hintRect.anchoredPosition = new Vector2(-40f, -40f);
        hintRect.sizeDelta = new Vector2(350f, 40f);

        TextMeshProUGUI hintTMP = hintObj.AddComponent<TextMeshProUGUI>();
        hintTMP.font = fontAsset;
        hintTMP.text = "Press [Space] to skip";
        hintTMP.fontSize = 18f;
        hintTMP.fontStyle = FontStyles.Normal;
        hintTMP.color = new Color(1f, 1f, 1f, 0.45f);
        hintTMP.alignment = TextAlignmentOptions.Right;
        hintTMP.raycastTarget = false;

        // 4. Proceed Button Container (Bottom Center)
        GameObject containerObj = new GameObject("ProceedButtonContainer");
        containerObj.transform.SetParent(canvasObj.transform, false);
        RectTransform containerRect = containerObj.AddComponent<RectTransform>();
        containerRect.anchorMin = new Vector2(0.5f, 0f);
        containerRect.anchorMax = new Vector2(0.5f, 0f);
        containerRect.pivot = new Vector2(0.5f, 0f);
        containerRect.anchoredPosition = new Vector2(0f, 60f);
        containerRect.sizeDelta = new Vector2(320f, 75f);

        CanvasGroup canvasGroup = containerObj.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        // 5. Proceed Button
        GameObject buttonObj = new GameObject("ProceedButton");
        buttonObj.transform.SetParent(containerObj.transform, false);
        RectTransform buttonRect = buttonObj.AddComponent<RectTransform>();
        buttonRect.anchorMin = Vector2.zero;
        buttonRect.anchorMax = Vector2.one;
        buttonRect.offsetMin = Vector2.zero;
        buttonRect.offsetMax = Vector2.zero;

        Image buttonImg = buttonObj.AddComponent<Image>();
        buttonImg.sprite = goldBtnSprite;
        buttonImg.type = Image.Type.Simple;
        buttonImg.preserveAspect = false;

        Button button = buttonObj.AddComponent<Button>();
        button.targetGraphic = buttonImg;
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.94f, 0.8f, 1f);
        colors.pressedColor = new Color(0.85f, 0.72f, 0.55f, 1f);
        colors.selectedColor = Color.white;
        colors.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.5f);
        button.colors = colors;

        // Subtle Drop Shadow under Button
        Shadow shadow = buttonObj.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.4f);
        shadow.effectDistance = new Vector2(2f, -3f);

        // 6. Button Label
        GameObject labelObj = new GameObject("ButtonLabel");
        labelObj.transform.SetParent(buttonObj.transform, false);
        RectTransform labelRect = labelObj.AddComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(10f, 4f);
        labelRect.offsetMax = new Vector2(-10f, -4f);

        TextMeshProUGUI labelTMP = labelObj.AddComponent<TextMeshProUGUI>();
        labelTMP.font = fontAsset;
        labelTMP.text = "Continue  ▶";
        labelTMP.fontSize = 26f;
        labelTMP.fontStyle = FontStyles.Bold;
        labelTMP.color = new Color(0.22f, 0.11f, 0.02f, 1f);
        labelTMP.alignment = TextAlignmentOptions.Center;
        labelTMP.raycastTarget = false;

        // 7. OpeningSceneManager GameObject with OpeningSceneController
        GameObject managerObj = new GameObject("OpeningSceneManager");
        OpeningSceneController controller = managerObj.AddComponent<OpeningSceneController>();

        SerializedObject so = new SerializedObject(controller);
        so.FindProperty("narrationAudio").objectReferenceValue = narrationAudio;
        so.FindProperty("safetyTimeoutSeconds").floatValue = 35f;
        so.FindProperty("buttonCanvasGroup").objectReferenceValue = canvasGroup;
        so.FindProperty("proceedButton").objectReferenceValue = button;
        so.FindProperty("buttonLabel").objectReferenceValue = labelTMP;
        so.FindProperty("hintText").objectReferenceValue = hintTMP;
        so.FindProperty("targetSceneName").stringValue = "CharacterSelection";
        so.FindProperty("buttonText").stringValue = "Continue  ▶";
        so.FindProperty("fadeInDuration").floatValue = 0.5f;
        so.FindProperty("allowSkipAudio").boolValue = true;
        so.ApplyModifiedPropertiesWithoutUndo();

        // Wire persistent onClick listener
        UnityEditor.Events.UnityEventTools.AddPersistentListener(button.onClick, controller.OnProceedClicked);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log("[OpeningSceneBuilder] Opening scene successfully configured with proceed button and audio completion trigger!");
    }
}
#endif
