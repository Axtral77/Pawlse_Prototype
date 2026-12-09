#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class AnimalEncounterSetupTool
{
    private const string EncounterAssetsFolder = "Assets/ScriptableObjects/Encounters";
    private const string MiloAssetPath = EncounterAssetsFolder + "/MiloEncounterData.asset";
    private const string LunaAssetPath = EncounterAssetsFolder + "/LunaEncounterData.asset";
    private const string GameScreenPath = "Assets/Scenes/GameScreen.unity";
    private const string PixelFontsFolder = "Assets/Resources/Fonts";
    private const string PixelFontAssetPath = PixelFontsFolder + "/PixelFont SDF.asset";

    [MenuItem("Tools/Pawlse/Create Crisp Pixel TMP Font (From Resources/Fonts)")]
    public static void CreateCrispPixelTmpFontFromTtf()
    {
        EnsureFolderExists("Assets/Resources");
        EnsureFolderExists(PixelFontsFolder);

        string[] fontGuids = AssetDatabase.FindAssets("t:Font", new[] { PixelFontsFolder });
        if (fontGuids == null || fontGuids.Length == 0)
        {
            EditorUtility.DisplayDialog(
                "No Pixel Font Found",
                "Drop any pixel-art .ttf or .otf font (e.g. PressStart2P.ttf, PixelOperator.ttf, or VT323.ttf) into:\n\nAssets/Resources/Fonts/\n\nThen run this menu item again to generate a crisp Point-filtered PixelFont SDF.asset automatically!",
                "OK");
            return;
        }

        string fontPath = AssetDatabase.GUIDToAssetPath(fontGuids[0]);
        Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(fontPath);
        if (sourceFont == null)
        {
            Debug.LogError($"[AnimalEncounterSetupTool] Failed to load Font at {fontPath}");
            return;
        }

        TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(
            sourceFont,
            48,
            4,
            UnityEngine.TextCore.LowLevel.GlyphRenderMode.RASTER_HINTED,
            1024,
            1024);

        if (fontAsset == null)
        {
            Debug.LogError("[AnimalEncounterSetupTool] Failed to generate TMP_FontAsset.");
            return;
        }

        if (fontAsset.atlasTexture != null)
        {
            fontAsset.atlasTexture.filterMode = FilterMode.Point;
        }

        if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(PixelFontAssetPath) != null)
        {
            AssetDatabase.DeleteAsset(PixelFontAssetPath);
        }

        AssetDatabase.CreateAsset(fontAsset, PixelFontAssetPath);
        if (fontAsset.atlasTexture != null)
        {
            fontAsset.atlasTexture.name = "PixelFont Atlas";
            AssetDatabase.AddObjectToAsset(fontAsset.atlasTexture, fontAsset);
        }
        if (fontAsset.material != null)
        {
            fontAsset.material.name = "PixelFont Material";
            AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[AnimalEncounterSetupTool] Created crisp Point-filtered pixel TMP font at {PixelFontAssetPath} from {fontPath}. Re-run 'Tools > Pawlse > Setup Animal Encounter System' (or press Play) to apply it everywhere!");
    }

    [MenuItem("Tools/Pawlse/Setup Wide Park Background & Bounds")]
    public static void SetupWideParkBackgroundAndBounds()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        var scene = EditorSceneManager.OpenScene(GameScreenPath, OpenSceneMode.Single);
        ApplyWideParkSetupInOpenScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[AnimalEncounterSetupTool] Park_Wide_BG, ground collider, boundary walls, CinemachineConfiner2D, and #1E331A camera fallback saved to GameScreen.unity.");
    }

    private static void ApplyWideParkSetupInOpenScene()
    {
        // Enforce crisp pixel-art import settings on Park_Wide_BG.png
        string[] parkPaths = new[]
        {
            "Assets/Character/Park_Wide_BG.png",
            "Assets/Resources/Environment/Park_Wide_BG.png"
        };
        foreach (string p in parkPaths)
        {
            TextureImporter ti = AssetImporter.GetAtPath(p) as TextureImporter;
            if (ti != null)
            {
                bool changed = ti.textureType != TextureImporterType.Sprite ||
                               ti.spriteImportMode != SpriteImportMode.Single ||
                               ti.filterMode != FilterMode.Point ||
                               ti.textureCompression != TextureImporterCompression.Uncompressed ||
                               !Mathf.Approximately(ti.spritePixelsPerUnit, 16f);
                if (changed)
                {
                    ti.textureType = TextureImporterType.Sprite;
                    ti.spriteImportMode = SpriteImportMode.Single;
                    ti.filterMode = FilterMode.Point;
                    ti.textureCompression = TextureImporterCompression.Uncompressed;
                    ti.spritePixelsPerUnit = 16f;
                    ti.maxTextureSize = 2048;
                    ti.mipmapEnabled = false;
                    ti.SaveAndReimport();
                }
            }
        }

        Sprite parkSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Character/Park_Wide_BG.png");
        if (parkSprite == null)
        {
            parkSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Environment/Park_Wide_BG.png");
        }

        ParkBoundsController.EnsureWideParkSetup(parkSprite);
    }

    [MenuItem("Tools/Pawlse/Setup Animal Encounter System")]
    public static void SetupEncounterSystemInGameScreen()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        EnsureFolderExists("Assets/ScriptableObjects");
        EnsureFolderExists(EncounterAssetsFolder);

        AnimalData miloData = CreateOrUpdateMiloData();
        CreateOrUpdateLunaData();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        var scene = EditorSceneManager.OpenScene(GameScreenPath, OpenSceneMode.Single);

        // 0. Ensure Park_Wide_BG, full-width ground, boundary walls, Cinemachine confiner & #1E331A camera fallback
        ApplyWideParkSetupInOpenScene();

        Canvas canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("[AnimalEncounterSetupTool] Could not find Canvas in GameScreen.unity!");
            return;
        }

        canvas.pixelPerfect = true;
        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler != null)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
        }

        // Size down the top-right TreatCounter_HUD by ~22% using integer sizeDelta (keeping localScale = (1,1,1) for crisp text)
        Transform treatHud = canvas.transform.Find("TreatCounter_HUD");
        if (treatHud != null)
        {
            RectTransform hudRect = treatHud.GetComponent<RectTransform>();
            if (hudRect != null)
            {
                hudRect.localScale = Vector3.one;
                hudRect.sizeDelta = new Vector2(294f, 116f);
                hudRect.anchoredPosition = new Vector2(-28f, -24f);
            }
            Transform countTf = treatHud.Find("TreatCountText");
            if (countTf != null)
            {
                RectTransform countRect = countTf.GetComponent<RectTransform>();
                if (countRect != null)
                {
                    countRect.localScale = Vector3.one;
                    countRect.anchoredPosition = new Vector2(52f, 2f);
                    countRect.sizeDelta = new Vector2(150f, 48f);
                }
                TMP_Text countTxt = countTf.GetComponent<TMP_Text>();
                if (countTxt != null)
                {
                    countTxt.fontSize = 36;
                }
            }
        }

        // Load shared pixel TMP font if available in Assets/Resources/Fonts/PixelFont SDF.asset, else fallback
        TMP_FontAsset fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            "Assets/Resources/Fonts/PixelFont SDF.asset");
        if (fontAsset == null)
        {
            fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        }
        Sprite goldBtnSprite = AssetDatabase.LoadAssetAtPath<Sprite>(
            "Assets/UI/CharacterSelection/Btn_Gold_Blank.png");
        Sprite brownBtnSprite = AssetDatabase.LoadAssetAtPath<Sprite>(
            "Assets/UI/CharacterSelection/Btn_Brown_Blank.png");
        Sprite treatBadgeSprite = AssetDatabase.LoadAssetAtPath<Sprite>(
            "Assets/UI/TreatCounter/TreatCounter_Badge.png");
        Sprite whiteFillSprite = GetOrCreateWhiteSprite();

        // 1. Build bottom-anchored Encounter Dialogue UI under Canvas
        EncounterUIManager uiManager = EncounterUIBuilder.BuildBottomDialogueUI(
            canvas.transform,
            fontAsset,
            goldBtnSprite,
            brownBtnSprite,
            treatBadgeSprite,
            whiteFillSprite);
        EditorUtility.SetDirty(uiManager);

        // 2. Create or update EncounterSystem GameObject
        GameObject systemGo = GameObject.Find("EncounterSystem");
        if (systemGo == null)
        {
            systemGo = new GameObject("EncounterSystem");
        }

        RescueDecisionManager decisionManager = GetOrAddComponent<RescueDecisionManager>(systemGo);
        TrustManager trustManager = GetOrAddComponent<TrustManager>(systemGo);
        RescueCompletionManager completionManager = GetOrAddComponent<RescueCompletionManager>(systemGo);
        RescueCutsceneController cutsceneController = GetOrAddComponent<RescueCutsceneController>(systemGo);
        AnimalEncounterManager encounterManager = GetOrAddComponent<AnimalEncounterManager>(systemGo);

        TreatCounter treatCounter = UnityEngine.Object.FindAnyObjectByType<TreatCounter>();
        CinemachineCamera cmCam = UnityEngine.Object.FindAnyObjectByType<CinemachineCamera>();

        SerializedObject managerSO = new SerializedObject(encounterManager);
        managerSO.FindProperty("uiManager").objectReferenceValue = uiManager;
        managerSO.FindProperty("decisionManager").objectReferenceValue = decisionManager;
        managerSO.FindProperty("trustManager").objectReferenceValue = trustManager;
        managerSO.FindProperty("completionManager").objectReferenceValue = completionManager;
        managerSO.FindProperty("treatCounter").objectReferenceValue = treatCounter;
        managerSO.FindProperty("cutsceneController").objectReferenceValue = cutsceneController;
        managerSO.FindProperty("cinemachineCamera").objectReferenceValue = cmCam;
        managerSO.ApplyModifiedPropertiesWithoutUndo();

        // 3. Wire existing dogs in GameScreen.unity
        RuntimeAnimatorController dogAnimController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
            "Assets/Animations/Dog_BG_Calm.controller");
        AudioClip growlClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/NPC/Dog_Growl_Audio.mp3");

        WireDogGameObject("Dog_BG_2", miloData, encounterManager, dogAnimController, growlClip);
        WireDogGameObject("Dog_BG_Calm", miloData, encounterManager, dogAnimController, growlClip);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log("[AnimalEncounterSetupTool] Setup complete! Created Milo & Luna data assets, built bottom Encounter Dialogue UI, and wired GameScreen.unity.");
    }

    private static void WireDogGameObject(
        string objectName,
        AnimalData animalData,
        AnimalEncounterManager encounterManager,
        RuntimeAnimatorController dogAnimController,
        AudioClip growlClip)
    {
        GameObject dogGo = GameObject.Find(objectName);
        if (dogGo == null)
        {
            Debug.LogWarning($"[AnimalEncounterSetupTool] Dog GameObject '{objectName}' not found in GameScreen.");
            return;
        }

        Animator anim = dogGo.GetComponent<Animator>();
        if (anim == null)
        {
            anim = dogGo.AddComponent<Animator>();
        }
        if (anim.runtimeAnimatorController == null && dogAnimController != null)
        {
            anim.runtimeAnimatorController = dogAnimController;
        }

        DogAggression aggression = dogGo.GetComponent<DogAggression>();
        if (aggression != null)
        {
            SerializedObject aggSO = new SerializedObject(aggression);
            if (aggSO.FindProperty("dogAnimator").objectReferenceValue == null)
            {
                aggSO.FindProperty("dogAnimator").objectReferenceValue = anim;
                aggSO.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        AudioSource audio = GetOrAddComponent<AudioSource>(dogGo);
        audio.playOnAwake = false;
        audio.spatialBlend = 0f;

        CircleCollider2D col = dogGo.GetComponent<CircleCollider2D>();
        if (col == null)
        {
            col = dogGo.AddComponent<CircleCollider2D>();
            col.radius = 5f;
        }
        col.isTrigger = true;

        AnimalBehaviorController behavior = GetOrAddComponent<AnimalBehaviorController>(dogGo);
        Transform warningChild = dogGo.transform.Find("WarningIndicator");
        SerializedObject behSO = new SerializedObject(behavior);
        behSO.FindProperty("animator").objectReferenceValue = anim;
        behSO.FindProperty("spriteRenderer").objectReferenceValue = dogGo.GetComponent<SpriteRenderer>();
        behSO.FindProperty("dogAggression").objectReferenceValue = aggression;
        behSO.FindProperty("audioSource").objectReferenceValue = audio;
        behSO.FindProperty("warningIndicator").objectReferenceValue = warningChild != null ? warningChild.gameObject : null;
        behSO.FindProperty("spriteFacesRightByDefault").boolValue = true;
        behSO.FindProperty("defaultVocalizationClip").objectReferenceValue = growlClip;
        behSO.ApplyModifiedPropertiesWithoutUndo();

        AnimalEncounterTrigger trigger = GetOrAddComponent<AnimalEncounterTrigger>(dogGo);
        SerializedObject trigSO = new SerializedObject(trigger);
        trigSO.FindProperty("animalData").objectReferenceValue = animalData;
        trigSO.FindProperty("behaviorController").objectReferenceValue = behavior;
        trigSO.FindProperty("encounterManager").objectReferenceValue = encounterManager;
        trigSO.FindProperty("triggerOnce").boolValue = true;
        trigSO.ApplyModifiedPropertiesWithoutUndo();
    }

    private static AnimalData CreateOrUpdateMiloData()
    {
        AnimalData data = AssetDatabase.LoadAssetAtPath<AnimalData>(MiloAssetPath);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<AnimalData>();
            AssetDatabase.CreateAsset(data, MiloAssetPath);
        }

        Sprite dogPortrait = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/UI/Encounter/Portrait_Dog.png");
        if (dogPortrait == null)
        {
            UnityEngine.Object[] dialogueSprites = AssetDatabase.LoadAllAssetsAtPath(
                "Assets/UI/DIalogue/Gemini_Generated_Image_2ku7wz2ku7wz2ku7-removebg-preview.png");
            dogPortrait = FindSubSprite(dialogueSprites, "Gemini_Generated_Image_2ku7wz2ku7wz2ku7-removebg-preview_10");
        }
        AudioClip growlClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/NPC/Dog_Growl_Audio.mp3");

        EncounterContentFactory.PopulateMiloData(data, dogPortrait, growlClip);
        EditorUtility.SetDirty(data);
        return data;
    }

    private static AnimalData CreateOrUpdateLunaData()
    {
        AnimalData data = AssetDatabase.LoadAssetAtPath<AnimalData>(LunaAssetPath);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<AnimalData>();
            AssetDatabase.CreateAsset(data, LunaAssetPath);
        }

        EncounterContentFactory.PopulateLunaData(data);
        EditorUtility.SetDirty(data);
        return data;
    }

    // -------------------------------------------------------------------------
    // AUTOMATED PHASE 5 VERIFICATION SUITE
    // -------------------------------------------------------------------------
    [MenuItem("Tools/Pawlse/Run Encounter Verification Tests")]
    public static void RunEncounterVerificationTests()
    {
        EditorSceneManager.OpenScene(GameScreenPath, OpenSceneMode.Single);
        int passed = 0;
        int failed = 0;

        void Assert(bool condition, string testName)
        {
            if (condition)
            {
                passed++;
                Debug.Log($"[PASS] {testName}");
            }
            else
            {
                failed++;
                Debug.LogError($"[FAIL] {testName}");
            }
        }

        try
        {
            AnimalEncounterManager manager = UnityEngine.Object.FindAnyObjectByType<AnimalEncounterManager>();
            TreatCounter treatCounter = UnityEngine.Object.FindAnyObjectByType<TreatCounter>();
            PlayerMovement player = UnityEngine.Object.FindAnyObjectByType<PlayerMovement>();
            GameObject miloGo = GameObject.Find("Dog_BG_2");
            GameObject secondDogGo = GameObject.Find("Dog_BG_Calm");
            AnimalEncounterTrigger miloTrigger = miloGo != null ? miloGo.GetComponent<AnimalEncounterTrigger>() : null;
            AnimalEncounterTrigger secondTrigger = secondDogGo != null ? secondDogGo.GetComponent<AnimalEncounterTrigger>() : null;
            AnimalData lunaData = AssetDatabase.LoadAssetAtPath<AnimalData>(LunaAssetPath);

            Assert(manager != null && treatCounter != null && player != null && miloTrigger != null && secondTrigger != null && lunaData != null,
                "0. Scene references and Milo/Luna assets exist (run Setup Animal Encounter System first)");

            if (manager == null || treatCounter == null || player == null || miloTrigger == null)
            {
                return;
            }

            manager.EnsureDependencies();
            manager.Completion.ClearSessionRescues();
            treatCounter.AddTreat(3);
            Assert(treatCounter.Treats == 3, "Setup: Player has 3 treats");

            bool started = miloTrigger.TryStartEncounter(player);
            Assert(started && manager.IsEncounterActive, "1. Player successfully encounters Milo");
            Assert(!player.CanMove, "2. Player movement pauses during encounter");
            Assert(!miloTrigger.TryStartEncounter(player), "2b. Duplicate trigger is prevented");

            manager.SelectChoice(0);
            AnimalBehaviorController miloBehavior = miloGo.GetComponent<AnimalBehaviorController>();
            Assert(miloBehavior.LastReaction == AnimalReactionType.BackAway, "4a. Wrong choice triggers BackAway reaction");
            manager.ContinueFromFeedback();
            Assert(manager.CurrentStageIndex == 0, "4b. Wrong choice allows retry on same stage");

            manager.SelectChoice(1);
            Assert(manager.Trust.CurrentState == TrustState.Cautious, "6a. Trust updates Fearful -> Cautious");
            manager.ContinueFromFeedback();
            Assert(manager.CurrentStageIndex == 1, "3. Correct answer advances to Stage 2 (Read The Signs)");

            manager.SelectChoice(1);
            manager.ContinueFromFeedback();
            Assert(manager.CurrentStageIndex == 2, "3b. Stage 2 advances to Stage 3 (Gain Trust)");

            int treatsBefore = treatCounter.Treats;
            manager.SelectChoice(1);
            Assert(treatCounter.Treats == treatsBefore - 1, "5. Treat inventory decreases by 1 (3 -> 2)");
            Assert(manager.Trust.CurrentState == TrustState.CalmingDown, "6b. Trust updates Cautious -> CalmingDown");
            manager.ContinueFromFeedback();
            Assert(manager.CurrentStageIndex == 3, "3c. Stage 3 advances to Stage 4 (Be Patient)");

            manager.SelectChoice(2);
            Assert(manager.Trust.CurrentState == TrustState.MoreComfortable, "6c. Trust updates CalmingDown -> MoreComfortable");
            manager.ContinueFromFeedback();
            Assert(manager.CurrentStageIndex == 4, "3d. Stage 4 advances to Stage 5 (Help Safely)");

            manager.SelectChoice(2);
            manager.ContinueFromFeedback();
            Assert(manager.Completion.IsRescued("milo_dog") && manager.Completion.RescuedCount == 1, "8. Milo added to PAWLSE shelter collection");

            manager.FinishEncounter();
            Assert(!manager.IsEncounterActive && player.CanMove, "9. Player movement resumes after completion");
            Assert(miloTrigger.IsCompleted && !miloTrigger.TryStartEncounter(player), "9b. Completed Milo trigger will not re-trigger");

            int treatsBeforeLuna = treatCounter.Treats;
            bool lunaStarted = manager.StartEncounter(null, lunaData, null, player);
            Assert(lunaStarted && !manager.Trust.IsTrustApplicable, "7a. Injured animal (Luna) disables trust-building gauge");
            Assert(!player.CanMove, "7b. Player movement pauses for Luna encounter");

            manager.SelectChoice(1); manager.ContinueFromFeedback();
            manager.SelectChoice(1); manager.ContinueFromFeedback();
            manager.SelectChoice(1); manager.ContinueFromFeedback();
            Assert(treatCounter.Treats == treatsBeforeLuna, "7c. Luna encounter does not force treat consumption");
            Assert(manager.Completion.IsRescued("luna_cat") && manager.Completion.RescuedCount == 2, "7d. Luna rescue completes in 3 stages and joins collection");
            manager.FinishEncounter();
            Assert(player.CanMove, "7e. Player movement resumes after Luna encounter");

            bool secondStarted = secondTrigger.TryStartEncounter(player);
            Assert(secondStarted && manager.IsEncounterActive && !secondTrigger.IsCompleted, "10. Independent second animal encounter triggers cleanly");
        }
        finally
        {
            EditorSceneManager.OpenScene(GameScreenPath, OpenSceneMode.Single);
        }

        Debug.Log($"[EncounterVerificationTests] SUMMARY: {passed} passed, {failed} failed.");
        if (failed > 0)
        {
            throw new Exception($"Encounter verification failed: {failed} test(s) failed.");
        }
    }

    private static Sprite GetOrCreateWhiteSprite()
    {
        const string whiteTexPath = "Assets/UI/TreatCounter/UI_WhiteFill.png";
        Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(whiteTexPath);
        if (existing != null) return existing;

        Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        Color[] pixels = Enumerable.Repeat(Color.white, 16).ToArray();
        tex.SetPixels(pixels);
        tex.Apply();
        File.WriteAllBytes(whiteTexPath, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(whiteTexPath, ImportAssetOptions.ForceUpdate);
        TextureImporter ti = AssetImporter.GetAtPath(whiteTexPath) as TextureImporter;
        if (ti != null)
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.filterMode = FilterMode.Point;
            ti.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(whiteTexPath);
    }

    private static void EnsureFolderExists(string assetFolderPath)
    {
        if (!AssetDatabase.IsValidFolder(assetFolderPath))
        {
            string parent = Path.GetDirectoryName(assetFolderPath).Replace("\\", "/");
            string name = Path.GetFileName(assetFolderPath);
            AssetDatabase.CreateFolder(parent, name);
        }
    }

    private static T GetOrAddComponent<T>(GameObject go) where T : Component
    {
        T comp = go.GetComponent<T>();
        return comp != null ? comp : go.AddComponent<T>();
    }

    private static Sprite FindSubSprite(UnityEngine.Object[] assets, string spriteName)
    {
        if (assets == null) return null;
        foreach (UnityEngine.Object obj in assets)
        {
            if (obj is Sprite sprite && sprite.name == spriteName)
            {
                return sprite;
            }
        }
        return null;
    }
}
#endif
