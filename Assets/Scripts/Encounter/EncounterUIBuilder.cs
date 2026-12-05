using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds a clean, bottom-anchored pixel-art-styled Animal Encounter dialogue box under a Canvas.
/// Keeps the player and animal clearly visible above the dialogue panel and works in both Editor and Runtime.
/// </summary>
public static class EncounterUIBuilder
{
    private static Sprite cachedWhiteSprite;

    public static EncounterUIManager BuildBottomDialogueUI(
        Transform canvasTransform,
        TMP_FontAsset fontAsset = null,
        Sprite goldBtnSprite = null,
        Sprite brownBtnSprite = null,
        Sprite treatBadgeSprite = null,
        Sprite whiteFillSprite = null)
    {
        if (canvasTransform == null)
        {
            return null;
        }

        // Remove any previous instance so we never duplicate UI
        Transform existing = canvasTransform.Find("AnimalEncounterUI");
        if (existing != null)
        {
            if (Application.isPlaying)
                Object.Destroy(existing.gameObject);
            else
                Object.DestroyImmediate(existing.gameObject);
        }

        if (fontAsset == null)
        {
            fontAsset = TMP_Settings.defaultFontAsset;
        }

        Sprite fillSprite = whiteFillSprite != null ? whiteFillSprite : GetRuntimeWhiteSprite();

        // Warm pixel-art PAWLSE palette
        Color outerBorderColor = new Color(0.20f, 0.11f, 0.08f, 0.99f);
        Color innerFrameColor = new Color(0.86f, 0.72f, 0.49f, 1f);
        Color parchmentBgColor = new Color(0.96f, 0.92f, 0.84f, 0.98f);
        Color headerBarColor = new Color(0.28f, 0.16f, 0.11f, 1f);
        Color warningBgColor = new Color(0.76f, 0.18f, 0.15f, 1f);
        Color darkInkColor = new Color(0.18f, 0.11f, 0.08f, 1f);
        Color mutedInkColor = new Color(0.42f, 0.28f, 0.20f, 1f);
        Color goldAccentColor = new Color(0.98f, 0.85f, 0.45f, 1f);

        // Root container anchored at bottom-center beneath the player and animal (no full-screen dark scrim)
        GameObject rootGo = CreateUIObject("AnimalEncounterUI", canvasTransform);
        RectTransform rootRect = rootGo.GetComponent<RectTransform>();
        rootRect.anchorMin = new Vector2(0.5f, 0f);
        rootRect.anchorMax = new Vector2(0.5f, 0f);
        rootRect.pivot = new Vector2(0.5f, 0f);
        rootRect.anchoredPosition = new Vector2(0f, 20f);
        rootRect.sizeDelta = new Vector2(1420f, 430f);

        // Outer Dark Wood Border
        Image outerImg = rootGo.AddComponent<Image>();
        outerImg.color = outerBorderColor;

        // Inner Gold Trim
        GameObject cardTrim = CreateUIObject("GoldTrim", rootGo.transform);
        StretchWithPadding(cardTrim.GetComponent<RectTransform>(), 6f, 6f, 6f, 6f);
        Image trimImg = cardTrim.AddComponent<Image>();
        trimImg.color = innerFrameColor;

        // Parchment Surface
        GameObject cardSurface = CreateUIObject("ParchmentSurface", cardTrim.transform);
        StretchWithPadding(cardSurface.GetComponent<RectTransform>(), 4f, 4f, 4f, 4f);
        Image surfaceImg = cardSurface.AddComponent<Image>();
        surfaceImg.color = parchmentBgColor;

        // 1. Warning Banner (top strip, 38px)
        GameObject warningBanner = CreateUIObject("WarningBanner", cardSurface.transform);
        RectTransform warnRect = warningBanner.GetComponent<RectTransform>();
        warnRect.anchorMin = new Vector2(0f, 1f);
        warnRect.anchorMax = new Vector2(1f, 1f);
        warnRect.pivot = new Vector2(0.5f, 1f);
        warnRect.anchoredPosition = Vector2.zero;
        warnRect.sizeDelta = new Vector2(0f, 38f);
        Image warnImg = warningBanner.AddComponent<Image>();
        warnImg.color = warningBgColor;

        TMP_Text warningText = CreateTMP("WarningText", warningBanner.transform, fontAsset,
            "Warning! Aggressive stray animal ahead", 22f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
        StretchFull(warningText.rectTransform);

        // 2. Header Bar (below warning banner, 42px)
        GameObject headerBar = CreateUIObject("HeaderBar", cardSurface.transform);
        RectTransform headerRect = headerBar.GetComponent<RectTransform>();
        headerRect.anchorMin = new Vector2(0f, 1f);
        headerRect.anchorMax = new Vector2(1f, 1f);
        headerRect.pivot = new Vector2(0.5f, 1f);
        headerRect.anchoredPosition = new Vector2(0f, -38f);
        headerRect.sizeDelta = new Vector2(0f, 42f);
        Image headerImg = headerBar.AddComponent<Image>();
        headerImg.color = headerBarColor;

        TMP_Text headerTitle = CreateTMP("HeaderTitle", headerBar.transform, fontAsset,
            "ANIMAL ENCOUNTER", 21f, FontStyles.Bold, goldAccentColor, TextAlignmentOptions.MidlineLeft);
        RectTransform htRect = headerTitle.rectTransform;
        htRect.anchorMin = new Vector2(0f, 0f);
        htRect.anchorMax = new Vector2(0.45f, 1f);
        htRect.offsetMin = new Vector2(20f, 0f);
        htRect.offsetMax = Vector2.zero;

        TMP_Text stageProgressText = CreateTMP("StageProgressText", headerBar.transform, fontAsset,
            "Step 1 / 5", 19f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
        RectTransform spRect = stageProgressText.rectTransform;
        spRect.anchorMin = new Vector2(0.40f, 0f);
        spRect.anchorMax = new Vector2(0.65f, 1f);
        spRect.offsetMin = Vector2.zero;
        spRect.offsetMax = Vector2.zero;

        // Treat Badge (right side of header)
        GameObject treatPill = CreateUIObject("TreatBadge", headerBar.transform);
        RectTransform treatPillRect = treatPill.GetComponent<RectTransform>();
        treatPillRect.anchorMin = new Vector2(1f, 0.5f);
        treatPillRect.anchorMax = new Vector2(1f, 0.5f);
        treatPillRect.pivot = new Vector2(1f, 0.5f);
        treatPillRect.anchoredPosition = new Vector2(-14f, 0f);
        treatPillRect.sizeDelta = new Vector2(178f, 32f);
        Image treatPillBg = treatPill.AddComponent<Image>();
        treatPillBg.color = new Color(0.18f, 0.10f, 0.07f, 1f);

        if (treatBadgeSprite != null)
        {
            GameObject boneIconGo = CreateUIObject("BoneIcon", treatPill.transform);
            RectTransform boneRect = boneIconGo.GetComponent<RectTransform>();
            boneRect.anchorMin = new Vector2(0f, 0.5f);
            boneRect.anchorMax = new Vector2(0f, 0.5f);
            boneRect.pivot = new Vector2(0f, 0.5f);
            boneRect.anchoredPosition = new Vector2(6f, 0f);
            boneRect.sizeDelta = new Vector2(26f, 26f);
            Image boneImg = boneIconGo.AddComponent<Image>();
            boneImg.sprite = treatBadgeSprite;
            boneImg.preserveAspect = true;
        }

        TMP_Text treatCountText = CreateTMP("TreatCountBadgeText", treatPill.transform, fontAsset,
            "Treats: 0", 18f, FontStyles.Bold, Color.white, TextAlignmentOptions.MidlineLeft);
        RectTransform tctRect = treatCountText.rectTransform;
        tctRect.anchorMin = Vector2.zero;
        tctRect.anchorMax = Vector2.one;
        tctRect.offsetMin = new Vector2(treatBadgeSprite != null ? 38f : 14f, 0f);
        tctRect.offsetMax = new Vector2(-8f, 0f);

        // 3. Stage Content Root (split into Left Profile Sidebar + Right Dialogue & Choices)
        GameObject stageContent = CreateUIObject("StageContentRoot", cardSurface.transform);
        RectTransform stageContentRect = stageContent.GetComponent<RectTransform>();
        stageContentRect.anchorMin = Vector2.zero;
        stageContentRect.anchorMax = Vector2.one;
        stageContentRect.offsetMin = new Vector2(16f, 12f);
        stageContentRect.offsetMax = new Vector2(-16f, -88f);

        // 3a. Left Sidebar: Animal Portrait, Name, Species, Behavior Cue, Trust Gauge (320px wide)
        GameObject leftPanel = CreateUIObject("AnimalProfilePanel", stageContent.transform);
        RectTransform lpRect = leftPanel.GetComponent<RectTransform>();
        lpRect.anchorMin = new Vector2(0f, 0f);
        lpRect.anchorMax = new Vector2(0f, 1f);
        lpRect.pivot = new Vector2(0f, 0.5f);
        lpRect.anchoredPosition = Vector2.zero;
        lpRect.sizeDelta = new Vector2(330f, 0f);
        Image lpBg = leftPanel.AddComponent<Image>();
        lpBg.color = new Color(0.90f, 0.84f, 0.72f, 1f);

        // Portrait Frame (top-left inside sidebar)
        GameObject portraitFrame = CreateUIObject("PortraitFrame", leftPanel.transform);
        RectTransform pfRect = portraitFrame.GetComponent<RectTransform>();
        pfRect.anchorMin = new Vector2(0f, 1f);
        pfRect.anchorMax = new Vector2(0f, 1f);
        pfRect.pivot = new Vector2(0f, 1f);
        pfRect.anchoredPosition = new Vector2(12f, -12f);
        pfRect.sizeDelta = new Vector2(92f, 92f);
        Image pfBg = portraitFrame.AddComponent<Image>();
        pfBg.color = outerBorderColor;

        GameObject portraitGo = CreateUIObject("AnimalPortrait", portraitFrame.transform);
        StretchWithPadding(portraitGo.GetComponent<RectTransform>(), 4f, 4f, 4f, 4f);
        Image portraitImg = portraitGo.AddComponent<Image>();
        portraitImg.preserveAspect = true;
        portraitImg.color = Color.white;

        TMP_Text animalNameText = CreateTMP("AnimalName", leftPanel.transform, fontAsset,
            "MILO", 26f, FontStyles.Bold, darkInkColor, TextAlignmentOptions.TopLeft);
        RectTransform anRect = animalNameText.rectTransform;
        anRect.anchorMin = new Vector2(0f, 1f);
        anRect.anchorMax = new Vector2(1f, 1f);
        anRect.pivot = new Vector2(0f, 1f);
        anRect.offsetMin = new Vector2(114f, -46f);
        anRect.offsetMax = new Vector2(-10f, -14f);

        TMP_Text animalSpeciesText = CreateTMP("AnimalSpecies", leftPanel.transform, fontAsset,
            "Stray Dog", 18f, FontStyles.Italic, mutedInkColor, TextAlignmentOptions.TopLeft);
        RectTransform asRect = animalSpeciesText.rectTransform;
        asRect.anchorMin = new Vector2(0f, 1f);
        asRect.anchorMax = new Vector2(1f, 1f);
        asRect.pivot = new Vector2(0f, 1f);
        asRect.offsetMin = new Vector2(114f, -76f);
        asRect.offsetMax = new Vector2(-10f, -48f);

        TMP_Text behaviorCueText = CreateTMP("BehaviorCueText", leftPanel.transform, fontAsset,
            "Growling • Backing away", 16f, FontStyles.Bold, new Color(0.58f, 0.20f, 0.14f, 1f), TextAlignmentOptions.TopLeft);
        RectTransform bcRect = behaviorCueText.rectTransform;
        bcRect.anchorMin = new Vector2(0f, 1f);
        bcRect.anchorMax = new Vector2(1f, 1f);
        bcRect.pivot = new Vector2(0.5f, 1f);
        bcRect.offsetMin = new Vector2(12f, -175f);
        bcRect.offsetMax = new Vector2(-12f, -114f);
        behaviorCueText.textWrappingMode = TextWrappingModes.Normal;

        // Trust Container (bottom of sidebar)
        GameObject trustContainer = CreateUIObject("TrustContainer", leftPanel.transform);
        RectTransform trustRect = trustContainer.GetComponent<RectTransform>();
        trustRect.anchorMin = new Vector2(0f, 0f);
        trustRect.anchorMax = new Vector2(1f, 0f);
        trustRect.pivot = new Vector2(0.5f, 0f);
        trustRect.anchoredPosition = new Vector2(0f, 10f);
        trustRect.sizeDelta = new Vector2(-24f, 96f);

        TMP_Text trustLabel = CreateTMP("TrustStateLabel", trustContainer.transform, fontAsset,
            "COMFORT LEVEL: FEARFUL", 15f, FontStyles.Bold, darkInkColor, TextAlignmentOptions.TopLeft);
        RectTransform tlRect = trustLabel.rectTransform;
        tlRect.anchorMin = new Vector2(0f, 1f);
        tlRect.anchorMax = new Vector2(1f, 1f);
        tlRect.pivot = new Vector2(0.5f, 1f);
        tlRect.anchoredPosition = Vector2.zero;
        tlRect.sizeDelta = new Vector2(0f, 22f);

        GameObject trustBarBgGo = CreateUIObject("TrustBarBg", trustContainer.transform);
        RectTransform tbbRect = trustBarBgGo.GetComponent<RectTransform>();
        tbbRect.anchorMin = new Vector2(0f, 1f);
        tbbRect.anchorMax = new Vector2(1f, 1f);
        tbbRect.pivot = new Vector2(0.5f, 1f);
        tbbRect.anchoredPosition = new Vector2(0f, -25f);
        tbbRect.sizeDelta = new Vector2(0f, 20f);
        Image tbbImg = trustBarBgGo.AddComponent<Image>();
        tbbImg.color = new Color(0.24f, 0.16f, 0.13f, 1f);

        GameObject trustFillGo = CreateUIObject("TrustBarFill", trustBarBgGo.transform);
        StretchWithPadding(trustFillGo.GetComponent<RectTransform>(), 3f, 3f, 3f, 3f);
        Image trustFillImg = trustFillGo.AddComponent<Image>();
        trustFillImg.sprite = fillSprite;
        trustFillImg.type = Image.Type.Filled;
        trustFillImg.fillMethod = Image.FillMethod.Horizontal;
        trustFillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
        trustFillImg.fillAmount = 0.25f;
        trustFillImg.color = TrustManager.GetStateColor(TrustState.Fearful);

        TMP_Text trustDisclaimer = CreateTMP("TrustDisclaimer", trustContainer.transform, fontAsset,
            "Guide only — never force contact with an unfamiliar stray.", 12.5f, FontStyles.Italic, mutedInkColor, TextAlignmentOptions.TopLeft);
        RectTransform tdRect = trustDisclaimer.rectTransform;
        tdRect.anchorMin = new Vector2(0f, 0f);
        tdRect.anchorMax = new Vector2(1f, 0f);
        tdRect.pivot = new Vector2(0.5f, 0f);
        tdRect.anchoredPosition = Vector2.zero;
        tdRect.sizeDelta = new Vector2(0f, 44f);
        trustDisclaimer.textWrappingMode = TextWrappingModes.Normal;

        // 3b. Right Panel: Stage Header + Prompt + Choices / Feedback
        GameObject rightPanel = CreateUIObject("DialogueAndChoicesPanel", stageContent.transform);
        RectTransform rpRect = rightPanel.GetComponent<RectTransform>();
        rpRect.anchorMin = Vector2.zero;
        rpRect.anchorMax = Vector2.one;
        rpRect.offsetMin = new Vector2(346f, 0f);
        rpRect.offsetMax = Vector2.zero;

        // Stage Prompt Box (top 116px of Right Panel)
        GameObject stageBox = CreateUIObject("StagePromptBox", rightPanel.transform);
        RectTransform sbRect = stageBox.GetComponent<RectTransform>();
        sbRect.anchorMin = new Vector2(0f, 1f);
        sbRect.anchorMax = new Vector2(1f, 1f);
        sbRect.pivot = new Vector2(0.5f, 1f);
        sbRect.anchoredPosition = Vector2.zero;
        sbRect.sizeDelta = new Vector2(0f, 114f);
        Image sbImg = stageBox.AddComponent<Image>();
        sbImg.color = new Color(1f, 0.98f, 0.93f, 0.96f);

        TMP_Text stageHeaderText = CreateTMP("StageHeaderText", stageBox.transform, fontAsset,
            "RESCUE STEP 1: OBSERVE", 22f, FontStyles.Bold, new Color(0.58f, 0.25f, 0.10f, 1f), TextAlignmentOptions.TopLeft);
        RectTransform shRect = stageHeaderText.rectTransform;
        shRect.anchorMin = new Vector2(0f, 1f);
        shRect.anchorMax = new Vector2(1f, 1f);
        shRect.pivot = new Vector2(0.5f, 1f);
        shRect.offsetMin = new Vector2(16f, -38f);
        shRect.offsetMax = new Vector2(-16f, -8f);

        TMP_Text promptBodyText = CreateTMP("PromptBodyText", stageBox.transform, fontAsset,
            "You encountered an unfamiliar dog. It is growling and backing away. What should you do first?",
            21f, FontStyles.Normal, darkInkColor, TextAlignmentOptions.TopLeft);
        RectTransform pbRect = promptBodyText.rectTransform;
        pbRect.anchorMin = Vector2.zero;
        pbRect.anchorMax = Vector2.one;
        pbRect.offsetMin = new Vector2(16f, 8f);
        pbRect.offsetMax = new Vector2(-16f, -40f);
        promptBodyText.textWrappingMode = TextWrappingModes.Normal;

        // Choices Container (bottom 186px of Right Panel)
        GameObject choicesContainer = CreateUIObject("ChoicesContainer", rightPanel.transform);
        RectTransform ccRect = choicesContainer.GetComponent<RectTransform>();
        ccRect.anchorMin = new Vector2(0f, 0f);
        ccRect.anchorMax = new Vector2(1f, 0f);
        ccRect.pivot = new Vector2(0.5f, 0f);
        ccRect.anchoredPosition = Vector2.zero;
        ccRect.sizeDelta = new Vector2(0f, 186f);

        VerticalLayoutGroup vlg = choicesContainer.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 8f;
        vlg.childAlignment = TextAnchor.MiddleCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = true;

        Button[] choiceButtons = new Button[3];
        TMP_Text[] choiceTexts = new TMP_Text[3];
        for (int i = 0; i < 3; i++)
        {
            GameObject btnGo = CreateUIObject($"ChoiceButton_{(char)('A' + i)}", choicesContainer.transform);
            Image btnImg = btnGo.AddComponent<Image>();
            if (brownBtnSprite != null)
            {
                btnImg.sprite = brownBtnSprite;
                btnImg.type = Image.Type.Simple;
                btnImg.color = Color.white;
            }
            else
            {
                btnImg.color = new Color(0.32f, 0.19f, 0.13f, 1f);
            }

            Button btn = btnGo.AddComponent<Button>();
            ColorBlock colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.10f, 1.03f, 0.88f, 1f);
            colors.pressedColor = new Color(0.84f, 0.78f, 0.70f, 1f);
            colors.disabledColor = new Color(0.65f, 0.65f, 0.65f, 0.85f);
            btn.colors = colors;

            TMP_Text btnText = CreateTMP("Label", btnGo.transform, fontAsset,
                $"[{(char)('A' + i)}]  Choice option", 20f, FontStyles.Bold, Color.white, TextAlignmentOptions.MidlineLeft);
            StretchWithPadding(btnText.rectTransform, 24f, 20f, 4f, 4f);
            btnText.textWrappingMode = TextWrappingModes.Normal;

            choiceButtons[i] = btn;
            choiceTexts[i] = btnText;
        }

        // Feedback Container (same area as ChoicesContainer)
        GameObject feedbackContainer = CreateUIObject("FeedbackContainer", rightPanel.transform);
        RectTransform fcRect = feedbackContainer.GetComponent<RectTransform>();
        fcRect.anchorMin = new Vector2(0f, 0f);
        fcRect.anchorMax = new Vector2(1f, 0f);
        fcRect.pivot = new Vector2(0.5f, 0f);
        fcRect.anchoredPosition = Vector2.zero;
        fcRect.sizeDelta = new Vector2(0f, 186f);
        Image feedbackBg = feedbackContainer.AddComponent<Image>();
        feedbackBg.color = new Color(0.16f, 0.36f, 0.22f, 0.96f);

        TMP_Text feedbackTitle = CreateTMP("FeedbackTitle", feedbackContainer.transform, fontAsset,
            "Great Decision!", 23f, FontStyles.Bold, new Color(0.68f, 1f, 0.74f, 1f), TextAlignmentOptions.TopLeft);
        RectTransform ftRect = feedbackTitle.rectTransform;
        ftRect.anchorMin = new Vector2(0f, 1f);
        ftRect.anchorMax = new Vector2(1f, 1f);
        ftRect.pivot = new Vector2(0.5f, 1f);
        ftRect.offsetMin = new Vector2(18f, -40f);
        ftRect.offsetMax = new Vector2(-18f, -10f);

        TMP_Text feedbackBody = CreateTMP("FeedbackBody", feedbackContainer.transform, fontAsset,
            "Educational explanation appears here.", 19f, FontStyles.Normal, Color.white, TextAlignmentOptions.TopLeft);
        RectTransform fbRect = feedbackBody.rectTransform;
        fbRect.anchorMin = Vector2.zero;
        fbRect.anchorMax = Vector2.one;
        fbRect.offsetMin = new Vector2(18f, 60f);
        fbRect.offsetMax = new Vector2(-18f, -44f);
        feedbackBody.textWrappingMode = TextWrappingModes.Normal;

        GameObject fbBtnGo = CreateUIObject("FeedbackActionButton", feedbackContainer.transform);
        RectTransform fbBtnRect = fbBtnGo.GetComponent<RectTransform>();
        fbBtnRect.anchorMin = new Vector2(1f, 0f);
        fbBtnRect.anchorMax = new Vector2(1f, 0f);
        fbBtnRect.pivot = new Vector2(1f, 0f);
        fbBtnRect.anchoredPosition = new Vector2(-16f, 10f);
        fbBtnRect.sizeDelta = new Vector2(220f, 46f);
        Image fbBtnImg = fbBtnGo.AddComponent<Image>();
        if (goldBtnSprite != null)
        {
            fbBtnImg.sprite = goldBtnSprite;
            fbBtnImg.color = Color.white;
        }
        else
        {
            fbBtnImg.color = new Color(0.86f, 0.64f, 0.20f, 1f);
        }
        Button feedbackActionBtn = fbBtnGo.AddComponent<Button>();

        TMP_Text feedbackActionBtnText = CreateTMP("ButtonText", fbBtnGo.transform, fontAsset,
            "Continue  >", 20f, FontStyles.Bold, darkInkColor, TextAlignmentOptions.Center);
        StretchFull(feedbackActionBtnText.rectTransform);

        feedbackContainer.SetActive(false);

        // 4. Completion Panel Root (fits cleanly inside the bottom dialogue card)
        GameObject completionPanel = CreateUIObject("CompletionPanelRoot", cardSurface.transform);
        RectTransform compRect = completionPanel.GetComponent<RectTransform>();
        compRect.anchorMin = Vector2.zero;
        compRect.anchorMax = Vector2.one;
        compRect.offsetMin = new Vector2(20f, 14f);
        compRect.offsetMax = new Vector2(-20f, -88f);
        Image compBg = completionPanel.AddComponent<Image>();
        compBg.color = new Color(0.95f, 0.90f, 0.78f, 1f);

        GameObject compPortraitFrame = CreateUIObject("CompletionPortraitFrame", completionPanel.transform);
        RectTransform cpfRect = compPortraitFrame.GetComponent<RectTransform>();
        cpfRect.anchorMin = new Vector2(0f, 0.5f);
        cpfRect.anchorMax = new Vector2(0f, 0.5f);
        cpfRect.pivot = new Vector2(0f, 0.5f);
        cpfRect.anchoredPosition = new Vector2(44f, 0f);
        cpfRect.sizeDelta = new Vector2(160f, 160f);
        Image cpfBg = compPortraitFrame.AddComponent<Image>();
        cpfBg.color = outerBorderColor;

        GameObject compPortraitGo = CreateUIObject("CompletionPortrait", compPortraitFrame.transform);
        StretchWithPadding(compPortraitGo.GetComponent<RectTransform>(), 6f, 6f, 6f, 6f);
        Image compPortraitImg = compPortraitGo.AddComponent<Image>();
        compPortraitImg.preserveAspect = true;

        TMP_Text compTitleText = CreateTMP("CompletionTitle", completionPanel.transform, fontAsset,
            "RESCUE SUCCESSFUL!", 36f, FontStyles.Bold, new Color(0.16f, 0.48f, 0.22f, 1f), TextAlignmentOptions.TopLeft);
        RectTransform ctRect = compTitleText.rectTransform;
        ctRect.anchorMin = new Vector2(0f, 1f);
        ctRect.anchorMax = new Vector2(1f, 1f);
        ctRect.pivot = new Vector2(0f, 1f);
        ctRect.offsetMin = new Vector2(236f, -76f);
        ctRect.offsetMax = new Vector2(-28f, -24f);

        TMP_Text compMessageText = CreateTMP("CompletionMessage", completionPanel.transform, fontAsset,
            "Milo has been safely assisted and added to the PAWLSE shelter collection.",
            23f, FontStyles.Normal, darkInkColor, TextAlignmentOptions.TopLeft);
        RectTransform cmRect = compMessageText.rectTransform;
        cmRect.anchorMin = new Vector2(0f, 1f);
        cmRect.anchorMax = new Vector2(1f, 1f);
        cmRect.pivot = new Vector2(0f, 1f);
        cmRect.offsetMin = new Vector2(236f, -158f);
        cmRect.offsetMax = new Vector2(-28f, -82f);
        compMessageText.textWrappingMode = TextWrappingModes.Normal;

        TMP_Text compCollectionText = CreateTMP("CompletionCollectionText", completionPanel.transform, fontAsset,
            "PAWLSE Shelter Collection: 1 Animal Assisted",
            20f, FontStyles.Bold, mutedInkColor, TextAlignmentOptions.BottomLeft);
        RectTransform colRect = compCollectionText.rectTransform;
        colRect.anchorMin = new Vector2(0f, 0f);
        colRect.anchorMax = new Vector2(0.65f, 0f);
        colRect.pivot = new Vector2(0f, 0f);
        colRect.offsetMin = new Vector2(236f, 34f);
        colRect.offsetMax = new Vector2(0f, 70f);

        GameObject compBtnGo = CreateUIObject("CompletionContinueButton", completionPanel.transform);
        RectTransform cbRect = compBtnGo.GetComponent<RectTransform>();
        cbRect.anchorMin = new Vector2(1f, 0f);
        cbRect.anchorMax = new Vector2(1f, 0f);
        cbRect.pivot = new Vector2(1f, 0f);
        cbRect.anchoredPosition = new Vector2(-28f, 24f);
        cbRect.sizeDelta = new Vector2(290f, 58f);
        Image compBtnImg = compBtnGo.AddComponent<Image>();
        if (goldBtnSprite != null)
        {
            compBtnImg.sprite = goldBtnSprite;
            compBtnImg.color = Color.white;
        }
        else
        {
            compBtnImg.color = new Color(0.86f, 0.64f, 0.20f, 1f);
        }
        Button compContinueBtn = compBtnGo.AddComponent<Button>();

        TMP_Text compBtnText = CreateTMP("ButtonText", compBtnGo.transform, fontAsset,
            "Continue Exploring", 22f, FontStyles.Bold, darkInkColor, TextAlignmentOptions.Center);
        StretchFull(compBtnText.rectTransform);

        completionPanel.SetActive(false);

        // Attach EncounterUIManager to EncounterUIController so it stays active while rootGo toggles
        GameObject controllerGo = GameObject.Find("EncounterUIController");
        if (controllerGo == null)
        {
            controllerGo = new GameObject("EncounterUIController");
        }
        EncounterUIManager uiMgr = controllerGo.GetComponent<EncounterUIManager>();
        if (uiMgr == null)
        {
            uiMgr = controllerGo.AddComponent<EncounterUIManager>();
        }

        uiMgr.ConfigureReferences(
            root: rootGo,
            stageRoot: stageContent,
            completionRoot: completionPanel,
            warnRoot: warningBanner,
            warnText: warningText,
            headerTitle: headerTitle,
            treatBadgeText: treatCountText,
            portraitImg: portraitImg,
            nameText: animalNameText,
            speciesText: animalSpeciesText,
            cueText: behaviorCueText,
            trustRoot: trustContainer,
            trustFill: trustFillImg,
            trustLabel: trustLabel,
            trustDisclaimer: trustDisclaimer,
            stageHeader: stageHeaderText,
            stageProgress: stageProgressText,
            promptBody: promptBodyText,
            choicesRoot: choicesContainer,
            buttons: choiceButtons,
            buttonTexts: choiceTexts,
            feedbackRoot: feedbackContainer,
            feedbackBg: feedbackBg,
            fbTitle: feedbackTitle,
            fbBody: feedbackBody,
            fbActionBtn: feedbackActionBtn,
            fbActionBtnText: feedbackActionBtnText,
            compPortrait: compPortraitImg,
            compTitle: compTitleText,
            compMessage: compMessageText,
            compCollection: compCollectionText,
            compContinueBtn: compContinueBtn);

        return uiMgr;
    }

    private static Sprite GetRuntimeWhiteSprite()
    {
        if (cachedWhiteSprite != null)
        {
            return cachedWhiteSprite;
        }

        Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[16];
        for (int i = 0; i < pixels.Length; i++)
        {
            pixels[i] = Color.white;
        }
        tex.SetPixels(pixels);
        tex.Apply();
        cachedWhiteSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
        return cachedWhiteSprite;
    }

    private static GameObject CreateUIObject(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
        go.transform.SetParent(parent, false);
        return go;
    }

    private static TMP_Text CreateTMP(
        string name,
        Transform parent,
        TMP_FontAsset font,
        string text,
        float fontSize,
        FontStyles style,
        Color color,
        TextAlignmentOptions alignment)
    {
        GameObject go = CreateUIObject(name, parent);
        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static void StretchFull(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void StretchWithPadding(RectTransform rect, float left, float right, float top, float bottom)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
    }
}
