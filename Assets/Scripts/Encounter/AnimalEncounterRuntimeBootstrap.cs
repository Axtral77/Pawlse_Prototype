using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Ensures the Animal Encounter system works automatically at runtime in GameScreen even if
/// the Editor setup menu item has not been run yet. If the scene is already wired via
/// Tools > Pawlse > Setup Animal Encounter System, this bootstrap does nothing (no duplicates).
/// </summary>
public static class AnimalEncounterRuntimeBootstrap
{
    private static bool subscribed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void InitializeOnLoad()
    {
        if (!subscribed)
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            subscribed = true;
        }

        EnsureEncounterSystemInActiveScene();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        EnsureEncounterSystemInActiveScene();
    }

    private static void EnsureEncounterSystemInActiveScene()
    {
        // Only activate in gameplay scenes that have stray animals (DogAggression) and a Player
        DogAggression[] dogs = Object.FindObjectsByType<DogAggression>();
        if (dogs == null || dogs.Length == 0)
        {
            return;
        }

        // Ensure wide extended-foreground park background, ground collider, boundary walls,
        // Cinemachine confiner, and #1E331A camera fallback color are active immediately on Play
        ParkBoundsController.EnsureWideParkSetup();

        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            return;
        }

        // Ensure Canvas uses Pixel Perfect + ScaleWithScreenSize (1920x1080, Match=0.5) for crisp text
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

        // 1. Ensure EncounterUIManager exists
        EncounterUIManager uiManager = Object.FindAnyObjectByType<EncounterUIManager>(FindObjectsInactive.Include);
        if (uiManager == null)
        {
            TMP_FontAsset font = Resources.Load<TMP_FontAsset>(EncounterUIManager.SharedPixelFontResourcePath);
            if (font == null)
            {
                font = FindSceneFontAsset();
            }
            uiManager = EncounterUIBuilder.BuildBottomDialogueUI(canvas.transform, font);
        }

        // 2. Ensure AnimalEncounterManager + sub-managers exist
        AnimalEncounterManager encounterManager = Object.FindAnyObjectByType<AnimalEncounterManager>();
        if (encounterManager == null)
        {
            GameObject systemGo = new GameObject("EncounterSystem");
            RescueDecisionManager decision = systemGo.AddComponent<RescueDecisionManager>();
            TrustManager trust = systemGo.AddComponent<TrustManager>();
            RescueCompletionManager completion = systemGo.AddComponent<RescueCompletionManager>();
            systemGo.AddComponent<RescueCutsceneController>();
            encounterManager = systemGo.AddComponent<AnimalEncounterManager>();

            TreatCounter treatCounter = TreatCounter.Instance != null
                ? TreatCounter.Instance
                : Object.FindAnyObjectByType<TreatCounter>();
            CinemachineCamera cmCam = Object.FindAnyObjectByType<CinemachineCamera>();

            encounterManager.Configure(uiManager, decision, trust, completion, treatCounter, cmCam);
        }

        // 3. Ensure every stray dog in the scene has AnimalBehaviorController + AnimalEncounterTrigger
        AnimalData runtimeMiloData = null;
        RuntimeAnimatorController sharedDogController = FindSharedDogController(dogs);
        AudioClip sharedGrowlClip = FindSharedDogGrowlClip(dogs);

        foreach (DogAggression dog in dogs)
        {
            if (dog == null) continue;

            GameObject dogGo = dog.gameObject;
            if (dogGo.GetComponent<AnimalEncounterTrigger>() != null)
            {
                continue;
            }

            SpriteRenderer sr = dogGo.GetComponent<SpriteRenderer>();
            Animator anim = dogGo.GetComponent<Animator>();
            if (anim == null && sharedDogController != null)
            {
                anim = dogGo.AddComponent<Animator>();
                anim.runtimeAnimatorController = sharedDogController;
            }

            AudioSource audio = dogGo.GetComponent<AudioSource>();
            if (audio == null)
            {
                audio = dogGo.AddComponent<AudioSource>();
                audio.playOnAwake = false;
                audio.spatialBlend = 0f;
            }

            if (runtimeMiloData == null)
            {
                runtimeMiloData = ScriptableObject.CreateInstance<AnimalData>();
                Sprite portrait = Resources.Load<Sprite>("UI/Encounter/Portrait_Dog");
                if (portrait == null && sr != null)
                {
                    portrait = sr.sprite;
                }
                EncounterContentFactory.PopulateMiloData(runtimeMiloData, portrait, sharedGrowlClip);
            }

            Transform warningChild = dogGo.transform.Find("WarningIndicator");
            AnimalBehaviorController behavior = dogGo.GetComponent<AnimalBehaviorController>();
            if (behavior == null)
            {
                behavior = dogGo.AddComponent<AnimalBehaviorController>();
            }
            behavior.Configure(
                anim: anim,
                sr: sr,
                agg: dog,
                audio: audio,
                warning: warningChild != null ? warningChild.gameObject : null,
                vocalization: sharedGrowlClip,
                facesRightByDefault: true);

            AnimalEncounterTrigger trigger = dogGo.AddComponent<AnimalEncounterTrigger>();
            trigger.Configure(runtimeMiloData, behavior, encounterManager, onlyOnce: true);
        }

        Debug.Log("[AnimalEncounterRuntimeBootstrap] Animal Encounter System active in scene.");
    }

    private static TMP_FontAsset FindSceneFontAsset()
    {
        TMP_Text existingText = Object.FindAnyObjectByType<TMP_Text>();
        if (existingText != null && existingText.font != null)
        {
            return existingText.font;
        }

        return TMP_Settings.defaultFontAsset;
    }

    private static RuntimeAnimatorController FindSharedDogController(DogAggression[] dogs)
    {
        foreach (DogAggression dog in dogs)
        {
            if (dog == null) continue;
            Animator anim = dog.GetComponent<Animator>();
            if (anim != null && anim.runtimeAnimatorController != null)
            {
                return anim.runtimeAnimatorController;
            }
        }
        return null;
    }

    private static AudioClip FindSharedDogGrowlClip(DogAggression[] dogs)
    {
        foreach (DogAggression dog in dogs)
        {
            if (dog == null) continue;
            NPC_DOG npc = dog.GetComponent<NPC_DOG>();
            if (npc != null && npc.dialogueData != null && npc.dialogueData.voiceSound != null)
            {
                return npc.dialogueData.voiceSound;
            }
        }
        return null;
    }
}
