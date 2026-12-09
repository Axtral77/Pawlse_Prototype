using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds a crisp, non-overlapping bottom-anchored Animal Encounter dialogue UI:
/// - Left Animal Status Card driven by VerticalLayoutGroup + explicit LayoutElement heights (zero overlap)
/// - Spacious Right Dialogue Panel with larger prompt (26pt) & choice labels (22pt), generous padding,
///   and behavior cue cleanly moved to the top-right header row
/// - Crisp typography: Canvas.pixelPerfect = true, whole-number font sizes, integer RectTransforms,
///   (1,1,1) text localScale, and tight non-blurry drop shadow underlay
/// </summary>
public static class EncounterUIBuilder
{
    private static Sprite cachedWhiteSprite;
    private static readonly Dictionary<TMP_FontAsset, Material> cachedShadowMaterials = new Dictionary<TMP_FontAsset, Material>();

    public static Material GetOrCreateCrispDropShadowMaterial(TMP_FontAsset fontAsset)
    {
        if (fontAsset == null || fontAsset.material == null)
        {
            return null;
        }

        if (cachedShadowMaterials.TryGetValue(fontAsset, out Material existing) && existing != null)
        {
            return existing;
        }

        Material mat = new Material(fontAsset.material);
        mat.name = fontAsset.name + " - Crisp DropShadow";
        mat.EnableKeyword("UNDERLAY_ON");
        if (mat.HasProperty("_FaceDilate"))
            mat.SetFloat("_FaceDilate", 0f);
        if (mat.HasProperty("_OutlineSoftness"))
            mat.SetFloat("_OutlineSoftness", 0f);
        if (mat.HasProperty("_UnderlayColor"))
            mat.SetColor("_UnderlayColor", new Color(0.04f, 0.02f, 0.01f, 0.85f));
        if (mat.HasProperty("_UnderlayOffsetX"))
            mat.SetFloat("_UnderlayOffsetX", 0.5f);
        if (mat.HasProperty("_UnderlayOffsetY"))
            mat.SetFloat("_UnderlayOffsetY", -0.5f);
        if (mat.HasProperty("_UnderlayDilate"))
            mat.SetFloat("_UnderlayDilate", 0f);
        if (mat.HasProperty("_UnderlaySoftness"))
            mat.SetFloat("_UnderlaySoftness", 0f);

        cachedShadowMaterials[fontAsset] = mat;
        return mat;
    }

    public static TMP_FontAsset ResolveSharedEncounterFont(TMP_FontAsset overrideFont = null)
    {
        if (overrideFont != null) return overrideFont;

        TMP_FontAsset pixelFont = Resources.Load<TMP_FontAsset>(EncounterUIManager.SharedPixelFontResourcePath);
        if (pixelFont != null) return pixelFont;

        return TMP_Settings.defaultFontAsset;
    }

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

        // Ensure Canvas & CanvasScaler are configured for crisp 1920x1080 rendering
        Canvas parentCanvas = canvasTransform.GetComponent<Canvas>();
        if (parentCanvas != null)
        {
            parentCanvas.pixelPerfect = true;
        }

        CanvasScaler scaler = canvasTransform.GetComponent<CanvasScaler>();
        if (scaler != null)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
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

        TMP_FontAsset resolvedFont = ResolveSharedEncounterFont(fontAsset);
        Material crispShadowMat = GetOrCreateCrispDropShadowMaterial(resolvedFont);

        // Load extracted 16-bit UI sprites & portraits
        Sprite boxFrameSprite = Resources.Load<Sprite>("UI/Encounter/Dialogue_Box_Frame");
        Sprite speakerTabSprite = Resources.Load<Sprite>("UI/Encounter/Dialogue_Speaker_Tab");
        Sprite portraitBoxSprite = Resources.Load<Sprite>("UI/Encounter/Dialogue_Portrait_Box");
        Sprite choiceBarSprite = Resources.Load<Sprite>("UI/Encounter/Dialogue_Choice_Bar");
        Sprite handPointerSprite = Resources.Load<Sprite>("UI/Encounter/Icon_Hand_Pointer");
        Sprite warningIconSprite = Resources.Load<Sprite>("UI/Encounter/Icon_Warning");
        Sprite checkIconSprite = Resources.Load<Sprite>("UI/Encounter/Icon_Check");
        Sprite heartFullSprite = Resources.Load<Sprite>("UI/Encounter/Icon_Heart_Full");
        Sprite heartEmptySprite = Resources.Load<Sprite>("UI/Encounter/Icon_Heart_Empty");
        Sprite boyPortraitSprite = Resources.Load<Sprite>("UI/Encounter/Portrait_Boy");
        Sprite girlPortraitSprite = Resources.Load<Sprite>("UI/Encounter/Portrait_Girl");

        Sprite fillSprite = whiteFillSprite != null ? whiteFillSprite : GetRuntimeWhiteSprite();

        // Cozy 16-bit color hierarchy
        Color darkEspressoBg = new Color(0.20f, 0.12f, 0.10f, 0.99f);
        Color innerSubPanelBg = new Color(0.15f, 0.09f, 0.07f, 0.94f);
        Color tanWoodBorder = new Color(0.82f, 0.65f, 0.45f, 1f);
        Color dividerLineColor = new Color(0.84f, 0.67f, 0.47f, 0.38f);
        Color creamWhiteText = new Color(1.00f, 0.97f, 0.92f, 1f);
        Color mutedTanText = new Color(0.85f, 0.74f, 0.60f, 1f);
        Color warmGoldHeader = new Color(0.98f, 0.80f, 0.36f, 1f);
        Color warningBannerBg = new Color(0.68f, 0.16f, 0.14f, 0.98f);
        Color darkInkText = new Color(0.15f, 0.08f, 0.06f, 1f);

        // Flush Bottom-Stretch container (zero bottom margin, 372px total = 44px top tabs + 328px dock)
        GameObject rootGo = CreateUIObject("AnimalEncounterUI", canvasTransform);
        RectTransform rootRect = rootGo.GetComponent<RectTransform>();
        rootRect.anchorMin = new Vector2(0f, 0f);
        rootRect.anchorMax = new Vector2(1f, 0f);
        rootRect.pivot = new Vector2(0.5f, 0f);
        rootRect.anchoredPosition = Vector2.zero;
        rootRect.sizeDelta = new Vector2(0f, 372f);
        CanvasGroup canvasGroup = rootGo.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 1f;

        // =====================================================================
        // TOP FLOATING TABS (Centered 1360px bar directly above the flush dock)
        // =====================================================================
        GameObject topTabsRow = CreateUIObject("TopTabsContainer", rootGo.transform);
        RectTransform ttrRect = topTabsRow.GetComponent<RectTransform>();
        ttrRect.anchorMin = new Vector2(0.5f, 1f);
        ttrRect.anchorMax = new Vector2(0.5f, 1f);
        ttrRect.pivot = new Vector2(0.5f, 1f);
        ttrRect.anchoredPosition = Vector2.zero;
        ttrRect.sizeDelta = new Vector2(1360f, 44f);

        // 1. "You" Speaker Tab with compact chosen Boy/Girl mini portrait
        GameObject speakerTabGo = CreateUIObject("SpeakerTab", topTabsRow.transform);
        RectTransform stRect = speakerTabGo.GetComponent<RectTransform>();
        stRect.anchorMin = new Vector2(0f, 1f);
        stRect.anchorMax = new Vector2(0f, 1f);
        stRect.pivot = new Vector2(0f, 1f);
        stRect.anchoredPosition = new Vector2(16f, 0f);
        stRect.sizeDelta = new Vector2(156f, 44f);
        Image stImg = speakerTabGo.AddComponent<Image>();
        ApplyBoxSpriteOrFallback(stImg, speakerTabSprite, darkEspressoBg);

        GameObject heroMiniFrame = CreateUIObject("HeroMiniPortraitFrame", speakerTabGo.transform);
        RectTransform hmfRect = heroMiniFrame.GetComponent<RectTransform>();
        hmfRect.anchorMin = new Vector2(0f, 0.5f);
        hmfRect.anchorMax = new Vector2(0f, 0.5f);
        hmfRect.pivot = new Vector2(0f, 0.5f);
        hmfRect.anchoredPosition = new Vector2(10f, 0f);
        hmfRect.sizeDelta = new Vector2(34f, 34f);
        Image hmfImg = heroMiniFrame.AddComponent<Image>();
        ApplyBoxSpriteOrFallback(hmfImg, portraitBoxSprite, tanWoodBorder);

        GameObject playerPortraitGo = CreateUIObject("PlayerMiniPortraitImage", heroMiniFrame.transform);
        StretchWithPadding(playerPortraitGo.GetComponent<RectTransform>(), 3f, 3f, 3f, 3f);
        Image playerPortraitImg = playerPortraitGo.AddComponent<Image>();
        playerPortraitImg.preserveAspect = true;
        playerPortraitImg.sprite = PlayerCharacterLoader.IsGirlSelected() ? girlPortraitSprite : boyPortraitSprite;

        TMP_Text speakerTabText = CreateTMP("SpeakerTabText", speakerTabGo.transform, resolvedFont, crispShadowMat,
            "You", 20, FontStyles.Bold, creamWhiteText, TextAlignmentOptions.MidlineLeft);
        RectTransform sttRect = speakerTabText.rectTransform;
        sttRect.anchorMin = Vector2.zero;
        sttRect.anchorMax = Vector2.one;
        sttRect.offsetMin = new Vector2(52f, 0f);
        sttRect.offsetMax = new Vector2(-10f, 0f);

        // 2. Dynamic Status Banner Pill (center)
        GameObject warningBanner = CreateUIObject("WarningBanner", topTabsRow.transform);
        RectTransform warnRect = warningBanner.GetComponent<RectTransform>();
        warnRect.anchorMin = new Vector2(0.5f, 1f);
        warnRect.anchorMax = new Vector2(0.5f, 1f);
        warnRect.pivot = new Vector2(0.5f, 1f);
        warnRect.anchoredPosition = new Vector2(0f, -2f);
        warnRect.sizeDelta = new Vector2(820f, 40f);
        Image warnBgImg = warningBanner.AddComponent<Image>();
        warnBgImg.color = warningBannerBg;

        Outline warnOutline = warningBanner.AddComponent<Outline>();
        warnOutline.effectColor = new Color(0.10f, 0.05f, 0.04f, 0.95f);
        warnOutline.effectDistance = new Vector2(2f, -2f);

        GameObject warnIconGo = CreateUIObject("StatusBannerIcon", warningBanner.transform);
        RectTransform wiRect = warnIconGo.GetComponent<RectTransform>();
        wiRect.anchorMin = new Vector2(0f, 0.5f);
        wiRect.anchorMax = new Vector2(0f, 0.5f);
        wiRect.pivot = new Vector2(0f, 0.5f);
        wiRect.anchoredPosition = new Vector2(14f, 0f);
        wiRect.sizeDelta = new Vector2(28f, 28f);
        Image warnIconImg = warnIconGo.AddComponent<Image>();
        warnIconImg.sprite = warningIconSprite;
        warnIconImg.preserveAspect = true;
        warnIconImg.raycastTarget = false;

        TMP_Text warningText = CreateTMP("WarningText", warningBanner.transform, resolvedFont, crispShadowMat,
            "Warning! Aggressive stray animal ahead", 20, FontStyles.Bold, creamWhiteText, TextAlignmentOptions.Center);
        StretchWithPadding(warningText.rectTransform, 48f, 18f, 0f, 0f);

        // 3. Clean Step Counter Pill (top-right — no duplicate treat counter)
        GameObject stepTab = CreateUIObject("StepCounterTab", topTabsRow.transform);
        RectTransform stepTabRect = stepTab.GetComponent<RectTransform>();
        stepTabRect.anchorMin = new Vector2(1f, 1f);
        stepTabRect.anchorMax = new Vector2(1f, 1f);
        stepTabRect.pivot = new Vector2(1f, 1f);
        stepTabRect.anchoredPosition = new Vector2(-16f, 0f);
        stepTabRect.sizeDelta = new Vector2(172f, 44f);
        Image stepTabImg = stepTab.AddComponent<Image>();
        ApplyBoxSpriteOrFallback(stepTabImg, speakerTabSprite, darkEspressoBg);

        TMP_Text stageProgressText = CreateTMP("StageProgressText", stepTab.transform, resolvedFont, crispShadowMat,
            "Step 1 / 5", 20, FontStyles.Bold, warmGoldHeader, TextAlignmentOptions.Center);
        StretchFull(stageProgressText.rectTransform);

        // =====================================================================
        // MAIN WOOD-FRAMED DIALOGUE DOCK (Flush edge-to-edge along bottom, 328px tall)
        // =====================================================================
        GameObject mainFrameGo = CreateUIObject("MainDialogueFrame", rootGo.transform);
        RectTransform mfRect = mainFrameGo.GetComponent<RectTransform>();
        mfRect.anchorMin = Vector2.zero;
        mfRect.anchorMax = Vector2.one;
        mfRect.offsetMin = Vector2.zero;
        mfRect.offsetMax = new Vector2(0f, -44f);

        Image mfImg = mainFrameGo.AddComponent<Image>();
        ApplyBoxSpriteOrFallback(mfImg, boxFrameSprite, darkEspressoBg);
        if (boxFrameSprite == null)
        {
            Outline frameOutline = mainFrameGo.AddComponent<Outline>();
            frameOutline.effectColor = tanWoodBorder;
            frameOutline.effectDistance = new Vector2(4f, -4f);
        }

        // Centered inner safe-area (1360px wide) inside the full-width bottom dock
        GameObject innerContentArea = CreateUIObject("InnerContentSafeArea", mainFrameGo.transform);
        RectTransform icaRect = innerContentArea.GetComponent<RectTransform>();
        icaRect.anchorMin = new Vector2(0.5f, 0f);
        icaRect.anchorMax = new Vector2(0.5f, 1f);
        icaRect.pivot = new Vector2(0.5f, 0.5f);
        icaRect.anchoredPosition = Vector2.zero;
        icaRect.sizeDelta = new Vector2(1360f, 0f);

        // Usable inner height: 328 - 16 (top) - 16 (bottom) = 296px
        GameObject stageContent = CreateUIObject("StageContentRoot", innerContentArea.transform);
        StretchWithPadding(stageContent.GetComponent<RectTransform>(), 24f, 24f, 16f, 16f);

        // =====================================================================
        // LEFT COLUMN: Non-Overlapping VerticalLayoutGroup Animal Profile Card (312px wide)
        // =====================================================================
        GameObject leftColumn = CreateUIObject("AnimalStatusColumn", stageContent.transform);
        RectTransform lcRect = leftColumn.GetComponent<RectTransform>();
        lcRect.anchorMin = new Vector2(0f, 0f);
        lcRect.anchorMax = new Vector2(0f, 1f);
        lcRect.pivot = new Vector2(0f, 0.5f);
        lcRect.anchoredPosition = Vector2.zero;
        lcRect.sizeDelta = new Vector2(312f, 0f);

        Image lcBg = leftColumn.AddComponent<Image>();
        lcBg.color = innerSubPanelBg;

        VerticalLayoutGroup leftVlg = leftColumn.AddComponent<VerticalLayoutGroup>();
        leftVlg.padding = new RectOffset(16, 16, 12, 12);
        leftVlg.spacing = 6f;
        leftVlg.childAlignment = TextAnchor.UpperCenter;
        leftVlg.childControlWidth = true;
        leftVlg.childControlHeight = true;
        leftVlg.childForceExpandWidth = true;
        leftVlg.childForceExpandHeight = false;

        // Row 1: Compact Centered Animal Portrait Frame (92x92)
        GameObject portraitRow = CreateUIObject("PortraitRow", leftColumn.transform);
        LayoutElement portraitRowLe = portraitRow.AddComponent<LayoutElement>();
        portraitRowLe.preferredHeight = 92f;
        portraitRowLe.minHeight = 92f;

        GameObject animalPortraitFrame = CreateUIObject("AnimalPortraitBox", portraitRow.transform);
        RectTransform apfRect = animalPortraitFrame.GetComponent<RectTransform>();
        apfRect.anchorMin = new Vector2(0.5f, 0.5f);
        apfRect.anchorMax = new Vector2(0.5f, 0.5f);
        apfRect.pivot = new Vector2(0.5f, 0.5f);
        apfRect.anchoredPosition = Vector2.zero;
        apfRect.sizeDelta = new Vector2(92f, 92f);
        Image apfImg = animalPortraitFrame.AddComponent<Image>();
        ApplyBoxSpriteOrFallback(apfImg, portraitBoxSprite, tanWoodBorder);

        GameObject animalPortraitGo = CreateUIObject("AnimalPortraitImage", animalPortraitFrame.transform);
        StretchWithPadding(animalPortraitGo.GetComponent<RectTransform>(), 8f, 8f, 8f, 8f);
        Image animalPortraitImg = animalPortraitGo.AddComponent<Image>();
        animalPortraitImg.preserveAspect = true;

        // Row 2: Animal Name (MILO) — crisp 24pt bold gold
        TMP_Text animalNameText = CreateTMP("AnimalName", leftColumn.transform, resolvedFont, crispShadowMat,
            "MILO", 24, FontStyles.Bold, warmGoldHeader, TextAlignmentOptions.Center);
        LayoutElement nameLe = animalNameText.gameObject.AddComponent<LayoutElement>();
        nameLe.preferredHeight = 30f;
        nameLe.minHeight = 30f;

        // Row 3: Species / Breed (Stray Dog) — crisp 18pt tan
        TMP_Text animalSpeciesText = CreateTMP("AnimalSpecies", leftColumn.transform, resolvedFont, crispShadowMat,
            "Stray Dog", 18, FontStyles.Normal, mutedTanText, TextAlignmentOptions.Center);
        LayoutElement speciesLe = animalSpeciesText.gameObject.AddComponent<LayoutElement>();
        speciesLe.preferredHeight = 24f;
        speciesLe.minHeight = 24f;

        // Row 4: Trust / Comfort Section (Status Label + 4 Pixel Hearts + Smooth Bar) inside its own clean VLG
        GameObject trustContainer = CreateUIObject("TrustContainer", leftColumn.transform);
        LayoutElement trustLe = trustContainer.AddComponent<LayoutElement>();
        trustLe.preferredHeight = 84f;
        trustLe.minHeight = 84f;
        trustLe.flexibleHeight = 1f;

        VerticalLayoutGroup trustVlg = trustContainer.AddComponent<VerticalLayoutGroup>();
        trustVlg.padding = new RectOffset(4, 4, 4, 2);
        trustVlg.spacing = 6f;
        trustVlg.childAlignment = TextAnchor.LowerCenter;
        trustVlg.childControlWidth = true;
        trustVlg.childControlHeight = true;
        trustVlg.childForceExpandWidth = true;
        trustVlg.childForceExpandHeight = false;

        // Concise Status Label (e.g. "FEARFUL", "CAUTIOUS", "CALMING DOWN", "MORE COMFORTABLE")
        TMP_Text trustLabel = CreateTMP("TrustStateLabel", trustContainer.transform, resolvedFont, crispShadowMat,
            "FEARFUL", 18, FontStyles.Bold, TrustManager.GetStateColor(TrustState.Fearful), TextAlignmentOptions.Center);
        LayoutElement tlLe = trustLabel.gameObject.AddComponent<LayoutElement>();
        tlLe.preferredHeight = 24f;
        tlLe.minHeight = 24f;

        // 4 Centered Pixel Hearts Row
        GameObject heartsRow = CreateUIObject("TrustHeartsRow", trustContainer.transform);
        LayoutElement hrLe = heartsRow.AddComponent<LayoutElement>();
        hrLe.preferredHeight = 26f;
        hrLe.minHeight = 26f;

        HorizontalLayoutGroup hlg = heartsRow.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 10f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        Image[] heartImages = new Image[4];
        for (int i = 0; i < 4; i++)
        {
            GameObject heartGo = CreateUIObject($"TrustHeart_{i + 1}", heartsRow.transform);
            heartGo.GetComponent<RectTransform>().sizeDelta = new Vector2(24f, 22f);
            Image heartImg = heartGo.AddComponent<Image>();
            heartImg.preserveAspect = true;
            heartImg.sprite = i == 0 ? heartFullSprite : heartEmptySprite;
            heartImages[i] = heartImg;
        }

        // Smooth Comfort Bar
        GameObject trustBarBgGo = CreateUIObject("TrustBarBg", trustContainer.transform);
        LayoutElement tbbLe = trustBarBgGo.AddComponent<LayoutElement>();
        tbbLe.preferredHeight = 14f;
        tbbLe.minHeight = 14f;
        Image tbbImg = trustBarBgGo.AddComponent<Image>();
        tbbImg.color = new Color(0.08f, 0.04f, 0.03f, 1f);

        GameObject trustFillGo = CreateUIObject("TrustBarFill", trustBarBgGo.transform);
        StretchWithPadding(trustFillGo.GetComponent<RectTransform>(), 2f, 2f, 2f, 2f);
        Image trustFillImg = trustFillGo.AddComponent<Image>();
        trustFillImg.sprite = fillSprite;
        trustFillImg.type = Image.Type.Filled;
        trustFillImg.fillMethod = Image.FillMethod.Horizontal;
        trustFillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
        trustFillImg.fillAmount = 0.25f;
        trustFillImg.color = TrustManager.GetStateColor(TrustState.Fearful);

        // =====================================================================
        // SUBTLE VERTICAL DIVIDER LINE (Between Left Profile Card & Right Dialogue Panel)
        // =====================================================================
        GameObject dividerGo = CreateUIObject("VerticalDivider", stageContent.transform);
        RectTransform divRect = dividerGo.GetComponent<RectTransform>();
        divRect.anchorMin = new Vector2(0f, 0f);
        divRect.anchorMax = new Vector2(0f, 1f);
        divRect.pivot = new Vector2(0.5f, 0.5f);
        divRect.anchoredPosition = new Vector2(328f, 0f);
        divRect.sizeDelta = new Vector2(2f, -12f);
        Image divImg = dividerGo.AddComponent<Image>();
        divImg.color = dividerLineColor;

        // =====================================================================
        // RIGHT COLUMN: Spacious Stage Header + Larger Prompt + Evenly Distributed Choices
        // =====================================================================
        GameObject rightColumn = CreateUIObject("RightDialogueColumn", stageContent.transform);
        RectTransform rcRect = rightColumn.GetComponent<RectTransform>();
        rcRect.anchorMin = Vector2.zero;
        rcRect.anchorMax = Vector2.one;
        rcRect.offsetMin = new Vector2(346f, 0f);
        rcRect.offsetMax = Vector2.zero;

        // Top Header Row: Stage Title (left, 24pt bold gold) + Behavior Cue (right, 18pt warm peach)
        GameObject headerRow = CreateUIObject("RightHeaderRow", rightColumn.transform);
        RectTransform hdrRect = headerRow.GetComponent<RectTransform>();
        hdrRect.anchorMin = new Vector2(0f, 1f);
        hdrRect.anchorMax = new Vector2(1f, 1f);
        hdrRect.pivot = new Vector2(0.5f, 1f);
        hdrRect.anchoredPosition = Vector2.zero;
        hdrRect.sizeDelta = new Vector2(0f, 32f);

        TMP_Text stageHeaderText = CreateTMP("StageHeaderText", headerRow.transform, resolvedFont, crispShadowMat,
            "RESCUE STEP 1: OBSERVE", 24, FontStyles.Bold, warmGoldHeader, TextAlignmentOptions.MidlineLeft);
        RectTransform shRect = stageHeaderText.rectTransform;
        shRect.anchorMin = new Vector2(0f, 0f);
        shRect.anchorMax = new Vector2(0.48f, 1f);
        shRect.offsetMin = new Vector2(6f, 0f);
        shRect.offsetMax = Vector2.zero;

        // Behavior cue moved cleanly from cramped left card into spacious right header!
        TMP_Text behaviorCueText = CreateTMP("BehaviorCueText", headerRow.transform, resolvedFont, crispShadowMat,
            "Growling • Backing away • Tense posture", 18, FontStyles.Bold, new Color(1.00f, 0.78f, 0.60f, 1f), TextAlignmentOptions.MidlineRight);
        RectTransform bcRect = behaviorCueText.rectTransform;
        bcRect.anchorMin = new Vector2(0.48f, 0f);
        bcRect.anchorMax = new Vector2(1f, 1f);
        bcRect.offsetMin = new Vector2(8f, 0f);
        bcRect.offsetMax = new Vector2(-6f, 0f);
        behaviorCueText.overflowMode = TextOverflowModes.Truncate;

        // Spacious Scenario Prompt Box (82px tall, 26pt bright cream-white text across 1-2 balanced lines)
        GameObject promptBox = CreateUIObject("PromptBox", rightColumn.transform);
        RectTransform pBoxRect = promptBox.GetComponent<RectTransform>();
        pBoxRect.anchorMin = new Vector2(0f, 1f);
        pBoxRect.anchorMax = new Vector2(1f, 1f);
        pBoxRect.pivot = new Vector2(0.5f, 1f);
        pBoxRect.anchoredPosition = new Vector2(0f, -36f);
        pBoxRect.sizeDelta = new Vector2(0f, 82f);
        Image pBoxBg = promptBox.AddComponent<Image>();
        pBoxBg.color = innerSubPanelBg;

        TMP_Text promptBodyText = CreateTMP("PromptBodyText", promptBox.transform, resolvedFont, crispShadowMat,
            "You encountered an unfamiliar dog. It is growling and backing away. What should you do first?",
            26, FontStyles.Normal, creamWhiteText, TextAlignmentOptions.MidlineLeft);
        StretchWithPadding(promptBodyText.rectTransform, 20f, 20f, 8f, 8f);
        promptBodyText.textWrappingMode = TextWrappingModes.Normal;
        promptBodyText.overflowMode = TextOverflowModes.Overflow;
        promptBodyText.lineSpacing = 4f;

        // Lower Two-Thirds: 3 Evenly Distributed High-Contrast Choice Buttons (170px tall -> 50px each + 10px gaps)
        GameObject choicesContainer = CreateUIObject("ChoicesContainer", rightColumn.transform);
        RectTransform ccRect = choicesContainer.GetComponent<RectTransform>();
        ccRect.anchorMin = new Vector2(0f, 0f);
        ccRect.anchorMax = new Vector2(1f, 0f);
        ccRect.pivot = new Vector2(0.5f, 0f);
        ccRect.anchoredPosition = Vector2.zero;
        ccRect.sizeDelta = new Vector2(0f, 170f);

        VerticalLayoutGroup vlg = choicesContainer.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 10f;
        vlg.childAlignment = TextAnchor.MiddleCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = true;

        Button[] choiceButtons = new Button[3];
        TMP_Text[] choiceTexts = new TMP_Text[3];
        TMP_Text[] choiceBadgeTexts = new TMP_Text[3];

        for (int i = 0; i < 3; i++)
        {
            char keyChar = (char)('A' + i);

            GameObject btnGo = CreateUIObject($"ChoiceButton_{keyChar}", choicesContainer.transform);
            Image borderImg = btnGo.AddComponent<Image>();
            borderImg.color = new Color(0.72f, 0.55f, 0.37f, 0.92f);

            GameObject innerBarGo = CreateUIObject("ChoiceBarInner", btnGo.transform);
            StretchWithPadding(innerBarGo.GetComponent<RectTransform>(), 3f, 3f, 3f, 3f);
            Image barImg = innerBarGo.AddComponent<Image>();
            if (choiceBarSprite != null)
            {
                barImg.sprite = choiceBarSprite;
                barImg.type = choiceBarSprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
                barImg.color = new Color(0.35f, 0.22f, 0.16f, 1f);
            }
            else
            {
                barImg.color = new Color(0.35f, 0.22f, 0.16f, 1f);
            }

            Button btn = btnGo.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;

            // Left Pixel Pointing Hand Cursor (shows on hover/selection)
            GameObject pointerGo = CreateUIObject("HandPointer", innerBarGo.transform);
            RectTransform ptrRect = pointerGo.GetComponent<RectTransform>();
            ptrRect.anchorMin = new Vector2(0f, 0.5f);
            ptrRect.anchorMax = new Vector2(0f, 0.5f);
            ptrRect.pivot = new Vector2(0f, 0.5f);
            ptrRect.anchoredPosition = new Vector2(12f, 0f);
            ptrRect.sizeDelta = new Vector2(28f, 24f);
            Image ptrImg = pointerGo.AddComponent<Image>();
            ptrImg.sprite = handPointerSprite;
            ptrImg.preserveAspect = true;
            ptrImg.raycastTarget = false;
            ptrImg.enabled = false;

            // Content container (generous horizontal padding, shifts +6px right on hover)
            GameObject shiftGroupGo = CreateUIObject("ChoiceContentShift", innerBarGo.transform);
            RectTransform sgRect = shiftGroupGo.GetComponent<RectTransform>();
            sgRect.anchorMin = Vector2.zero;
            sgRect.anchorMax = Vector2.one;
            sgRect.offsetMin = new Vector2(48f, 0f);
            sgRect.offsetMax = new Vector2(-20f, 0f);

            // Crisp A / B / C Key Badge Pill (36x34)
            GameObject keyBadgeGo = CreateUIObject("KeyBadge", shiftGroupGo.transform);
            RectTransform kbRect = keyBadgeGo.GetComponent<RectTransform>();
            kbRect.anchorMin = new Vector2(0f, 0.5f);
            kbRect.anchorMax = new Vector2(0f, 0.5f);
            kbRect.pivot = new Vector2(0f, 0.5f);
            kbRect.anchoredPosition = Vector2.zero;
            kbRect.sizeDelta = new Vector2(36f, 34f);
            Image kbImg = keyBadgeGo.AddComponent<Image>();
            kbImg.color = new Color(0.20f, 0.12f, 0.09f, 1f);

            Outline kbOutline = keyBadgeGo.AddComponent<Outline>();
            kbOutline.effectColor = new Color(0.84f, 0.67f, 0.45f, 0.85f);
            kbOutline.effectDistance = new Vector2(2f, -2f);

            TMP_Text kbText = CreateTMP("KeyLetter", keyBadgeGo.transform, resolvedFont, crispShadowMat,
                keyChar.ToString(), 20, FontStyles.Bold, warmGoldHeader, TextAlignmentOptions.Center);
            StretchFull(kbText.rectTransform);

            // Choice Text Label — larger 22pt crisp whole-number font with generous padding
            TMP_Text btnText = CreateTMP("Label", shiftGroupGo.transform, resolvedFont, crispShadowMat,
                "Choice option", 22, FontStyles.Bold, creamWhiteText, TextAlignmentOptions.MidlineLeft);
            RectTransform btRect = btnText.rectTransform;
            btRect.anchorMin = Vector2.zero;
            btRect.anchorMax = Vector2.one;
            btRect.offsetMin = new Vector2(52f, 4f);
            btRect.offsetMax = new Vector2(0f, -4f);
            btnText.textWrappingMode = TextWrappingModes.Normal;
            btnText.overflowMode = TextOverflowModes.Truncate;

            EncounterChoiceHoverHighlight hover = btnGo.AddComponent<EncounterChoiceHoverHighlight>();
            hover.Configure(btn, barImg, borderImg, kbImg, kbText, ptrImg, sgRect, btnText);

            choiceButtons[i] = btn;
            choiceTexts[i] = btnText;
            choiceBadgeTexts[i] = kbText;
        }

        // Feedback Container (swaps cleanly into same 170px lower slot)
        GameObject feedbackContainer = CreateUIObject("FeedbackContainer", rightColumn.transform);
        RectTransform fcRect = feedbackContainer.GetComponent<RectTransform>();
        fcRect.anchorMin = new Vector2(0f, 0f);
        fcRect.anchorMax = new Vector2(1f, 0f);
        fcRect.pivot = new Vector2(0.5f, 0f);
        fcRect.anchoredPosition = Vector2.zero;
        fcRect.sizeDelta = new Vector2(0f, 170f);
        Image feedbackBg = feedbackContainer.AddComponent<Image>();
        feedbackBg.color = new Color(0.15f, 0.31f, 0.20f, 0.98f);

        GameObject fbIconGo = CreateUIObject("FeedbackStatusIcon", feedbackContainer.transform);
        RectTransform fbiRect = fbIconGo.GetComponent<RectTransform>();
        fbiRect.anchorMin = new Vector2(0f, 1f);
        fbiRect.anchorMax = new Vector2(0f, 1f);
        fbiRect.pivot = new Vector2(0f, 1f);
        fbiRect.anchoredPosition = new Vector2(18f, -12f);
        fbiRect.sizeDelta = new Vector2(28f, 28f);
        Image fbIconImg = fbIconGo.AddComponent<Image>();
        fbIconImg.sprite = checkIconSprite;
        fbIconImg.preserveAspect = true;

        TMP_Text feedbackTitle = CreateTMP("FeedbackTitle", feedbackContainer.transform, resolvedFont, crispShadowMat,
            "Great Decision!", 24, FontStyles.Bold, new Color(0.66f, 0.97f, 0.69f, 1f), TextAlignmentOptions.TopLeft);
        RectTransform ftRect = feedbackTitle.rectTransform;
        ftRect.anchorMin = new Vector2(0f, 1f);
        ftRect.anchorMax = new Vector2(1f, 1f);
        ftRect.pivot = new Vector2(0.5f, 1f);
        ftRect.offsetMin = new Vector2(56f, -42f);
        ftRect.offsetMax = new Vector2(-18f, -10f);

        TMP_Text feedbackBody = CreateTMP("FeedbackBody", feedbackContainer.transform, resolvedFont, crispShadowMat,
            "Educational explanation appears here.", 21, FontStyles.Normal, creamWhiteText, TextAlignmentOptions.TopLeft);
        RectTransform fbRect = feedbackBody.rectTransform;
        fbRect.anchorMin = Vector2.zero;
        fbRect.anchorMax = Vector2.one;
        fbRect.offsetMin = new Vector2(20f, 56f);
        fbRect.offsetMax = new Vector2(-20f, -46f);
        feedbackBody.textWrappingMode = TextWrappingModes.Normal;
        feedbackBody.overflowMode = TextOverflowModes.Overflow;

        GameObject fbBtnGo = CreateUIObject("FeedbackActionButton", feedbackContainer.transform);
        RectTransform fbBtnRect = fbBtnGo.GetComponent<RectTransform>();
        fbBtnRect.anchorMin = new Vector2(1f, 0f);
        fbBtnRect.anchorMax = new Vector2(1f, 0f);
        fbBtnRect.pivot = new Vector2(1f, 0f);
        fbBtnRect.anchoredPosition = new Vector2(-16f, 10f);
        fbBtnRect.sizeDelta = new Vector2(220f, 44f);
        Image fbBtnImg = fbBtnGo.AddComponent<Image>();
        if (goldBtnSprite != null)
        {
            fbBtnImg.sprite = goldBtnSprite;
            fbBtnImg.color = Color.white;
        }
        else
        {
            fbBtnImg.color = new Color(0.95f, 0.74f, 0.30f, 1f);
        }
        Button feedbackActionBtn = fbBtnGo.AddComponent<Button>();

        TMP_Text feedbackActionBtnText = CreateTMP("ButtonText", fbBtnGo.transform, resolvedFont, null,
            "Continue  >", 21, FontStyles.Bold, darkInkText, TextAlignmentOptions.Center);
        StretchFull(feedbackActionBtnText.rectTransform);

        feedbackContainer.SetActive(false);

        // =====================================================================
        // COMPLETION PANEL (Selected Boy/Girl Hero + Rescued Animal side-by-side)
        // =====================================================================
        GameObject completionPanel = CreateUIObject("CompletionPanelRoot", innerContentArea.transform);
        StretchWithPadding(completionPanel.GetComponent<RectTransform>(), 24f, 24f, 16f, 16f);
        Image compBg = completionPanel.AddComponent<Image>();
        compBg.color = innerSubPanelBg;

        GameObject compHeroFrame = CreateUIObject("CompletionHeroPortraitBox", completionPanel.transform);
        RectTransform chfRect = compHeroFrame.GetComponent<RectTransform>();
        chfRect.anchorMin = new Vector2(0f, 0.5f);
        chfRect.anchorMax = new Vector2(0f, 0.5f);
        chfRect.pivot = new Vector2(0f, 0.5f);
        chfRect.anchoredPosition = new Vector2(32f, 0f);
        chfRect.sizeDelta = new Vector2(132f, 132f);
        Image chfImg = compHeroFrame.AddComponent<Image>();
        ApplyBoxSpriteOrFallback(chfImg, portraitBoxSprite, tanWoodBorder);

        GameObject compHeroGo = CreateUIObject("CompletionHeroPortrait", compHeroFrame.transform);
        StretchWithPadding(compHeroGo.GetComponent<RectTransform>(), 10f, 10f, 10f, 10f);
        Image compHeroPortraitImg = compHeroGo.AddComponent<Image>();
        compHeroPortraitImg.preserveAspect = true;

        if (heartFullSprite != null)
        {
            GameObject heartBridgeGo = CreateUIObject("CompletionHeartIcon", completionPanel.transform);
            RectTransform hbRect = heartBridgeGo.GetComponent<RectTransform>();
            hbRect.anchorMin = new Vector2(0f, 0.5f);
            hbRect.anchorMax = new Vector2(0f, 0.5f);
            hbRect.pivot = new Vector2(0f, 0.5f);
            hbRect.anchoredPosition = new Vector2(176f, 0f);
            hbRect.sizeDelta = new Vector2(34f, 32f);
            Image hbImg = heartBridgeGo.AddComponent<Image>();
            hbImg.sprite = heartFullSprite;
            hbImg.preserveAspect = true;
        }

        GameObject compAnimalFrame = CreateUIObject("CompletionAnimalPortraitBox", completionPanel.transform);
        RectTransform cafRect = compAnimalFrame.GetComponent<RectTransform>();
        cafRect.anchorMin = new Vector2(0f, 0.5f);
        cafRect.anchorMax = new Vector2(0f, 0.5f);
        cafRect.pivot = new Vector2(0f, 0.5f);
        cafRect.anchoredPosition = new Vector2(222f, 0f);
        cafRect.sizeDelta = new Vector2(132f, 132f);
        Image cafImg = compAnimalFrame.AddComponent<Image>();
        ApplyBoxSpriteOrFallback(cafImg, portraitBoxSprite, tanWoodBorder);

        GameObject compPortraitGo = CreateUIObject("CompletionPortrait", compAnimalFrame.transform);
        StretchWithPadding(compPortraitGo.GetComponent<RectTransform>(), 10f, 10f, 10f, 10f);
        Image compPortraitImg = compPortraitGo.AddComponent<Image>();
        compPortraitImg.preserveAspect = true;

        TMP_Text compTitleText = CreateTMP("CompletionTitle", completionPanel.transform, resolvedFont, crispShadowMat,
            "RESCUE SUCCESSFUL!", 34, FontStyles.Bold, new Color(0.66f, 0.97f, 0.69f, 1f), TextAlignmentOptions.TopLeft);
        RectTransform ctRect = compTitleText.rectTransform;
        ctRect.anchorMin = new Vector2(0f, 1f);
        ctRect.anchorMax = new Vector2(1f, 1f);
        ctRect.pivot = new Vector2(0f, 1f);
        ctRect.offsetMin = new Vector2(384f, -74f);
        ctRect.offsetMax = new Vector2(-28f, -24f);

        TMP_Text compMessageText = CreateTMP("CompletionMessage", completionPanel.transform, resolvedFont, crispShadowMat,
            "Milo has been safely assisted and added to the PAWLSE shelter collection.",
            24, FontStyles.Normal, creamWhiteText, TextAlignmentOptions.TopLeft);
        RectTransform cmRect = compMessageText.rectTransform;
        cmRect.anchorMin = new Vector2(0f, 1f);
        cmRect.anchorMax = new Vector2(1f, 1f);
        cmRect.pivot = new Vector2(0f, 1f);
        cmRect.offsetMin = new Vector2(384f, -168f);
        cmRect.offsetMax = new Vector2(-28f, -82f);
        compMessageText.textWrappingMode = TextWrappingModes.Normal;
        compMessageText.overflowMode = TextOverflowModes.Overflow;

        TMP_Text compCollectionText = CreateTMP("CompletionCollectionText", completionPanel.transform, resolvedFont, crispShadowMat,
            "PAWLSE Shelter Collection: 1 Animal Assisted",
            20, FontStyles.Bold, warmGoldHeader, TextAlignmentOptions.BottomLeft);
        RectTransform colRect = compCollectionText.rectTransform;
        colRect.anchorMin = new Vector2(0f, 0f);
        colRect.anchorMax = new Vector2(0.72f, 0f);
        colRect.pivot = new Vector2(0f, 0f);
        colRect.offsetMin = new Vector2(384f, 28f);
        colRect.offsetMax = new Vector2(0f, 64f);

        GameObject compBtnGo = CreateUIObject("CompletionContinueButton", completionPanel.transform);
        RectTransform cbRect = compBtnGo.GetComponent<RectTransform>();
        cbRect.anchorMin = new Vector2(1f, 0f);
        cbRect.anchorMax = new Vector2(1f, 0f);
        cbRect.pivot = new Vector2(1f, 0f);
        cbRect.anchoredPosition = new Vector2(-24f, 20f);
        cbRect.sizeDelta = new Vector2(270f, 52f);
        Image compBtnImg = compBtnGo.AddComponent<Image>();
        if (goldBtnSprite != null)
        {
            compBtnImg.sprite = goldBtnSprite;
            compBtnImg.color = Color.white;
        }
        else
        {
            compBtnImg.color = new Color(0.95f, 0.74f, 0.30f, 1f);
        }
        Button compContinueBtn = compBtnGo.AddComponent<Button>();

        TMP_Text compBtnText = CreateTMP("ButtonText", compBtnGo.transform, resolvedFont, null,
            "Continue Exploring", 22, FontStyles.Bold, darkInkText, TextAlignmentOptions.Center);
        StretchFull(compBtnText.rectTransform);

        completionPanel.SetActive(false);

        // Attach EncounterUIManager to EncounterUIController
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
            sharedFont: resolvedFont,
            root: rootGo,
            canvasGroup: canvasGroup,
            stageRoot: stageContent,
            completionRoot: completionPanel,
            warnRoot: warningBanner,
            warnBg: warnBgImg,
            warnIconImg: warnIconImg,
            warnText: warningText,
            speakerTab: speakerTabText,
            headerTitle: null,
            treatBadgeText: null,
            playerPortrait: playerPortraitImg,
            boyPortrait: boyPortraitSprite,
            girlPortrait: girlPortraitSprite,
            portraitImg: animalPortraitImg,
            nameText: animalNameText,
            speciesText: animalSpeciesText,
            cueText: behaviorCueText,
            trustRoot: trustContainer,
            trustFill: trustFillImg,
            trustLabel: trustLabel,
            trustDisclaimer: null,
            trustHearts: heartImages,
            heartFull: heartFullSprite,
            heartEmpty: heartEmptySprite,
            stageHeader: stageHeaderText,
            stageProgress: stageProgressText,
            promptBody: promptBodyText,
            choicesRoot: choicesContainer,
            buttons: choiceButtons,
            buttonTexts: choiceTexts,
            badgeTexts: choiceBadgeTexts,
            feedbackRoot: feedbackContainer,
            feedbackBg: feedbackBg,
            feedbackIcon: fbIconImg,
            checkIcon: checkIconSprite,
            warnIcon: warningIconSprite,
            fbTitle: feedbackTitle,
            fbBody: feedbackBody,
            fbActionBtn: feedbackActionBtn,
            fbActionBtnText: feedbackActionBtnText,
            compPlayerPortrait: compHeroPortraitImg,
            compPortrait: compPortraitImg,
            compTitle: compTitleText,
            compMessage: compMessageText,
            compCollection: compCollectionText,
            compContinueBtn: compContinueBtn);

        return uiMgr;
    }

    private static void ApplyBoxSpriteOrFallback(Image img, Sprite sprite, Color fallbackColor)
    {
        if (img == null) return;

        if (sprite != null)
        {
            img.sprite = sprite;
            img.type = sprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            img.color = Color.white;
        }
        else
        {
            img.color = fallbackColor;
        }
    }

    private static Sprite GetRuntimeWhiteSprite()
    {
        if (cachedWhiteSprite != null) return cachedWhiteSprite;

        Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[16];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
        tex.SetPixels(pixels);
        tex.Apply();
        cachedWhiteSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
        return cachedWhiteSprite;
    }

    private static GameObject CreateUIObject(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
        go.transform.SetParent(parent, false);
        go.transform.localScale = Vector3.one;
        return go;
    }

    private static TMP_Text CreateTMP(
        string name,
        Transform parent,
        TMP_FontAsset font,
        Material sharedMaterial,
        string text,
        int fontSize,
        FontStyles style,
        Color color,
        TextAlignmentOptions alignment)
    {
        GameObject go = CreateUIObject(name, parent);
        go.transform.localScale = Vector3.one;
        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        if (sharedMaterial != null) tmp.fontSharedMaterial = sharedMaterial;
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.extraPadding = false;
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
        rect.offsetMin = new Vector2(Mathf.Round(left), Mathf.Round(bottom));
        rect.offsetMax = new Vector2(-Mathf.Round(right), -Mathf.Round(top));
    }
}
