#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public static class TitleScreenBuilder
{
    private const string ScenePath = "Assets/Scenes/TitleScreen.unity";
    private const string BgPath = "Assets/Updated_BG.jpg";
    private const string NewGameBtnPath = "Assets/UI/TitlePage/NewGame_Button.jpg";
    private const string LoadGameBtnPath = "Assets/UI/TitlePage/LoadGame_Button.jpg";
    private const string HowToPlayBtnPath = "Assets/UI/TitlePage/HowToPlay_Button.jpg";
    private const string OptionsBtnPath = "Assets/UI/TitlePage/Option_Button.jpg";
    private const string QuitBtnPath = "Assets/UI/TitlePage/Quit_Button.jpg";

    private const string GoldBtnPath = "Assets/UI/CharacterSelection/Btn_Gold_Blank.png";
    private const string BrownBtnPath = "Assets/UI/CharacterSelection/Btn_Brown_Blank.png";
    private const string DogIconPath = "Assets/UI/Loading/dog_run_0.png";
    private const string PawIconPath = "Assets/UI/Loading/paw_icon_0.png";

    [MenuItem("Tools/Pawlse/Setup Title Screen Buttons")]
    public static void SetupTitleScreen()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        // Remove legacy non-clickable world-space sprite buttons if any exist
        DestroyIfExists("Updated_BG_0");
        DestroyIfExists("HowToPlay_Button_0");
        DestroyIfExists("Option_Button_0");
        DestroyIfExists("Quit_Button_0");

        // Ensure MenuController
        GameObject controllerObj = GameObject.Find("MenuController");
        if (controllerObj == null)
        {
            controllerObj = new GameObject("MenuController");
        }
        MainMenu menu = controllerObj.GetComponent<MainMenu>();
        if (menu == null)
        {
            menu = controllerObj.AddComponent<MainMenu>();
        }

        // Ensure Canvas
        GameObject canvasObj = GameObject.Find("Canvas");
        if (canvasObj == null)
        {
            canvasObj = new GameObject("Canvas");
            canvasObj.layer = 5;
            Canvas c = canvasObj.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObj.AddComponent<CanvasScaler>();
            canvasObj.AddComponent<GraphicRaycaster>();
        }

        Canvas canvas = canvasObj.GetComponent<Canvas>();
        CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        // Rebuild Canvas children cleanly
        for (int i = canvasObj.transform.childCount - 1; i >= 0; i--)
        {
            Object.DestroyImmediate(canvasObj.transform.GetChild(i).gameObject);
        }

        // Background
        GameObject bgObj = new GameObject("Background", typeof(RectTransform));
        bgObj.layer = 5;
        bgObj.transform.SetParent(canvasObj.transform, false);
        RectTransform bgRT = bgObj.GetComponent<RectTransform>();
        bgRT.anchorMin = Vector2.zero;
        bgRT.anchorMax = Vector2.one;
        bgRT.offsetMin = Vector2.zero;
        bgRT.offsetMax = Vector2.zero;
        Image bgImg = bgObj.AddComponent<Image>();
        bgImg.sprite = LoadFirstSprite(BgPath);
        bgImg.raycastTarget = false;

        // Create all 5 interactive buttons aligned with Updated_BG.jpg
        CreateMenuButton(canvasObj.transform, "NewGame", LoadFirstSprite(NewGameBtnPath), new Vector2(0.7558f, 0.7813f), new Vector2(0.9342f, 0.8698f), menu.OnNewGameClicked);
        CreateMenuButton(canvasObj.transform, "LoadGame", LoadFirstSprite(LoadGameBtnPath), new Vector2(0.7558f, 0.6764f), new Vector2(0.9342f, 0.7650f), menu.OnLoadGameClicked);
        CreateMenuButton(canvasObj.transform, "HowToPlay", LoadFirstSprite(HowToPlayBtnPath), new Vector2(0.7558f, 0.5710f), new Vector2(0.9342f, 0.6595f), menu.OnHowToPlayClicked);
        CreateMenuButton(canvasObj.transform, "Options", LoadFirstSprite(OptionsBtnPath), new Vector2(0.7558f, 0.4661f), new Vector2(0.9342f, 0.5547f), menu.OnOptionsClicked);
        CreateMenuButton(canvasObj.transform, "Quit", LoadFirstSprite(QuitBtnPath), new Vector2(0.7558f, 0.3613f), new Vector2(0.9342f, 0.4499f), menu.OnQuitClicked);

        // Assign styling references on MainMenu
        SerializedObject so = new SerializedObject(menu);
        so.FindProperty("targetCanvas").objectReferenceValue = canvas;
        so.FindProperty("goldButtonSprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(GoldBtnPath);
        so.FindProperty("brownButtonSprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(BrownBtnPath);
        so.FindProperty("dogIconSprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(DogIconPath);
        so.FindProperty("pawIconSprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(PawIconPath);
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[TitleScreenBuilder] TitleScreen buttons and MainMenu references configured and saved!");
    }

    private static void CreateMenuButton(Transform parent, string name, Sprite sprite, Vector2 anchorMin, Vector2 anchorMax, UnityAction callback)
    {
        GameObject btnObj = new GameObject(name, typeof(RectTransform));
        btnObj.layer = 5;
        btnObj.transform.SetParent(parent, false);

        RectTransform rt = btnObj.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        Image img = btnObj.AddComponent<Image>();
        img.sprite = sprite;
        img.color = Color.white;
        img.raycastTarget = true;

        Button btn = btnObj.AddComponent<Button>();
        btn.targetGraphic = img;
        ColorBlock colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.95f, 0.82f, 1f);
        colors.pressedColor = new Color(0.784f, 0.725f, 0.647f, 1f);
        colors.selectedColor = colors.highlightedColor;
        colors.fadeDuration = 0.08f;
        btn.colors = colors;

        UnityEventTools.AddPersistentListener(btn.onClick, callback);
    }

    private static Sprite LoadFirstSprite(string assetPath)
    {
        Sprite single = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        if (single != null) return single;

        Object[] all = AssetDatabase.LoadAllAssetsAtPath(assetPath);
        foreach (Object obj in all)
        {
            if (obj is Sprite sprite)
            {
                return sprite;
            }
        }
        return null;
    }

    private static void DestroyIfExists(string name)
    {
        GameObject obj = GameObject.Find(name);
        if (obj != null)
        {
            Object.DestroyImmediate(obj);
        }
    }
}
#endif
