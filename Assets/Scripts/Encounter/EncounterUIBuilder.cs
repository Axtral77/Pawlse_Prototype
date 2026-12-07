using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds the cozy 16-bit pixel-art bottom Encounter Dialogue Box:
/// - Compact height (1320 x 356) so both player and stray animal stay fully visible above it
/// - De-cluttered: no duplicate MILO header, no duplicate treat counter, no tiny cramped disclaimer
/// - Centered Animal Status sidebar (Milo primary focus) + subtle vertical divider + generous padding
/// - Compact Boy/Girl portrait badge neatly inside the top-left "You" speaker tab
/// - Dynamic status banner with Preserve Aspect icon
/// - High-contrast [A]/[B]/[C] choice buttons with key badges, wood borders, gold hover & hand cursor
/// - Shared pixel-art TMP Font Asset support with crisp dark drop-shadow underlay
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
        mat.name = fontAsset.name + " - Crisp Pixel DropShadow";
        mat.EnableKeyword("UNDERLAY_ON");
        if (mat.HasProperty("_UnderlayColor"))
            mat.SetColor("_UnderlayColor", new Color(0.05f, 0.02f, 0.01f, 0.90f));
        if (mat.HasProperty("_UnderlayOffsetX"))
            mat.SetFloat("_UnderlayOffsetX", 0.65f);
        if (mat.HasProperty("_UnderlayOffsetY"))
            mat.SetFloat("_UnderlayOffsetY", -0.80f);
        if (mat.HasProperty("_UnderlayDilate"))
            mat.SetFloat("_UnderlayDilate", 0.08f);
        if (mat.HasProperty("_UnderlaySoftness"))
            mat.SetFloat("_UnderlaySoftness", 0.0f); // Zero softness for crisp 16-bit readability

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
        Color darkEspressoBg = new Color(0.20f, 0.12f, 0.10f, 0.98f);
        Color innerSubPanelBg = new Color(0.15f, 0.09f, 0.07f, 0.92f);
        Color tanWoodBorder = new Color(0.82f, 0.65f, 0.45f, 1f);
        Color dividerLineColor = new Color(0.84f, 0.67f, 0.47f, 0.35f);
        Color creamWhiteText = new Color(1.00f, 0.97f, 0.92f, 1f);
        Color mutedTanText = new Color(0.84f, 0.73f, 0.58f, 1f);
        Color warmGoldHeader = new Color(0.98f, 0.80f, 0.36f, 1f);
        Color warningBannerBg = new Color(0.68f, 0.16f, 0.14f, 0.98f);
        Color darkInkText = new Color(0.15f, 0.08f, 0.06f, 1f);

        // Compact bottom-anchored container (1320 x 356, y = 16) leaving generous viewport above for player + animal
        GameObject rootGo = CreateUIObject("AnimalEncounterUI", canvasTransform);
        RectTransform rootRect = rootGo.GetComponent<RectTransform>();
        rootRect.anchorMin = new Vector2(0.5f, 0f);
        rootRect.anchorMax = new Vector2(0.5f, 0f);
        rootRect.pivot = new Vector2(0.5f, 0f);
        rootRect.anchoredPosition = new Vector2(0f, 16f);
        rootRect.sizeDelta = new Vector2(1320f, 356f);
        CanvasGroup canvasGroup = rootGo.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 1f;

        // =====================================================================
        // TOP FLOATING TABS (Speaker "You" w/ Hero Mini-Icon | Dynamic Status Banner | Step Counter)
        // =====================================================================

        // 1. "You" Speaker Tab with compact chosen Boy/Girl mini portrait
        GameObject speakerTabGo = CreateUIObject("SpeakerTab", rootGo.transform);
        RectTransform stRect = speakerTabGo.GetComponent<RectTransform>();
        stRect.anchorMin = new Vector2(0f, 1f);
        stRect.anchorMax = new Vector2(0f, 1f);
        stRect.pivot = new Vector2(0f, 1f);
        stRect.anchoredPosition = new Vector2(18f, 0f);
        stRect.sizeDelta = new Vector2(154f, 44f);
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
            "You", 20f, FontStyles.Bold, creamWhiteText, TextAlignmentOptions.MidlineLeft);
        RectTransform sttRect = speakerTabText.rectTransform;
        sttRect.anchorMin = Vector2.zero;
        sttRect.anchorMax = Vector2.one;
        sttRect.offsetMin = new Vector2(52f, 0f);
        sttRect.offsetMax = new Vector2(-10f, 0f);

        // 2. Dynamic Status Banner Pill (center, color & icon change with animal comfort state!)
        GameObject warningBanner = CreateUIObject("WarningBanner", rootGo.transform);
        RectTransform warnRect = warningBanner.GetComponent<RectTransform>();
        warnRect.anchorMin = new Vector2(0.5f, 1f);
        warnRect.anchorMax = new Vector2(0.5f, 1f);
        warnRect.pivot = new Vector2(0.5f, 1f);
        warnRect.anchoredPosition = new Vector2(-6f, -2f);
        warnRect.sizeDelta = new Vector2(780f, 40f);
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
        wiRect.sizeDelta = new Vector2(28f, 28f); // Square aspect-safe box + preserveAspect = true
        Image warnIconImg = warnIconGo.AddComponent<Image>();
        warnIconImg.sprite = warningIconSprite;
        warnIconImg.preserveAspect = true;
        warnIconImg.raycastTarget = false;

        TMP_Text warningText = CreateTMP("WarningText", warningBanner.transform, resolvedFont, crispShadowMat,
            "Warning! Aggressive stray animal ahead", 19f, FontStyles.Bold, creamWhiteText, TextAlignmentOptions.Center);
        StretchWithPadding(warningText.rectTransform, 48f, 18f, 0f, 0f);

        // 3. Clean Step Counter Pill (top-right — NO duplicate treat counter!)
        GameObject stepTab = CreateUIObject("StepCounterTab", rootGo.transform);
        RectTransform stepTabRect = stepTab.GetComponent<RectTransform>();
        stepTabRect.anchorMin = new Vector2(1f, 1f);
        stepTabRect.anchorMax = new Vector2(1f, 1f);
        stepTabRect.pivot = new Vector2(1f, 1f);
        stepTabRect.anchoredPosition = new Vector2(-18f, 0f);
        stepTabRect.sizeDelta = new Vector2(168f, 44f);
        Image stepTabImg = stepTab.AddComponent<Image>();
        ApplyBoxSpriteOrFallback(stepTabImg, speakerTabSprite, darkEspressoBg);

        TMP_Text stageProgressText = CreateTMP("StageProgressText", stepTab.transform, resolvedFont, crispShadowMat,
            "Step 1 / 5", 19f, FontStyles.Bold, warmGoldHeader, TextAlignmentOptions.Center);
        StretchFull(stageProgressText.rectTransform);

        // =====================================================================
        // MAIN WOOD-FRAMED DIALOGUE BOX (Compact 316px body below floating tabs)
        // =====================================================================
        GameObject mainFrameGo = CreateUIObject("MainDialogueFrame", rootGo.transform);
        RectTransform mfRect = mainFrameGo.GetComponent<RectTransform>();
        mfRect.anchorMin = Vector2.zero;
        mfRect.anchorMax = Vector2.one;
        mfRect.offsetMin = Vector2.zero;
        mfRect.offsetMax = new Vector2(0f, -40f);

        Image mfImg = mainFrameGo.AddComponent<Image>();
        ApplyBoxSpriteOrFallback(mfImg, boxFrameSprite, darkEspressoBg);
        if (boxFrameSprite == null)
        {
            Outline frameOutline = mainFrameGo.AddComponent<Outline>();
            frameOutline.effectColor = tanWoodBorder;
            frameOutline.effectDistance = new Vector2(4f, -4f);
        }

        GameObject stageContent = CreateUIObject("StageContentRoot", mainFrameGo.transform);
        StretchWithPadding(stageContent.GetComponent<RectTransform>(), 24f, 24f, 18f, 18f);

        // =====================================================================
        // LEFT COLUMN: Focused, Centered Animal Status Card (292px wide)
        // =====================================================================
        GameObject leftColumn = CreateUIObject("AnimalStatusColumn", stageContent.transform);
        RectTransform lcRect = leftColumn.GetComponent<RectTransform>();
        lcRect.anchorMin = new Vector2(0f, 0f);
        lcRect.anchorMax = new Vector2(0f, 1f);
        lcRect.pivot = new Vector2(0f, 0.5f);
        lcRect.anchoredPosition = Vector2.zero;
        lcRect.sizeDelta = new Vector2(292f, 0f);

        Image lcBg = leftColumn.AddComponent<Image>();
        lcBg.color = innerSubPanelBg;

        // Centered Primary Animal Portrait (larger, clean focal point!)
        GameObject animalPortraitFrame = CreateUIObject("AnimalPortraitBox", leftColumn.transform);
        RectTransform apfRect = animalPortraitFrame.GetComponent<RectTransform>();
        apfRect.anchorMin = new Vector2(0.5f, 1f);
        apfRect.anchorMax = new Vector2(0.5f, 1f);
        apfRect.pivot = new Vector2(0.5f, 1f);
        apfRect.anchoredPosition = new Vector2(0f, -12f);
        apfRect.sizeDelta = new Vector2(104f, 104f);
        Image apfImg = animalPortraitFrame.AddComponent<Image>();
        ApplyBoxSpriteOrFallback(apfImg, portraitBoxSprite, tanWoodBorder);

        GameObject animalPortraitGo = CreateUIObject("AnimalPortraitImage", animalPortraitFrame.transform);
        StretchWithPadding(animalPortraitGo.GetComponent<RectTransform>(), 9f, 9f, 9f, 9f);
        Image animalPortraitImg = animalPortraitGo.AddComponent<Image>();
        animalPortraitImg.preserveAspect = true;

        // Animal Name + Species (centered cleanly below portrait)
        TMP_Text animalNameText = CreateTMP("AnimalName", leftColumn.transform, resolvedFont, crispShadowMat,
            "MILO", 22f, FontStyles.Bold, warmGoldHeader, TextAlignmentOptions.Center);
        RectTransform anRect = animalNameText.rectTransform;
        anRect.anchorMin = new Vector2(0f, 1f);
        anRect.anchorMax = new Vector2(1f, 1f);
        anRect.pivot = new Vector2(0.5f, 1f);
        anRect.anchoredPosition = new Vector2(0f, -120f);
        anRect.sizeDelta = new Vector2(-16f, 26f);

        TMP_Text animalSpeciesText = CreateTMP("AnimalSpecies", leftColumn.transform, resolvedFont, crispShadowMat,
            "Stray Dog", 17f, FontStyles.Normal, mutedTanText, TextAlignmentOptions.Center);
        RectTransform asRect = animalSpeciesText.rectTransform;
        asRect.anchorMin = new Vector2(0f, 1f);
        asRect.anchorMax = new Vector2(1f, 1f);
        asRect.pivot = new Vector2(0.5f, 1f);
        asRect.anchoredPosition = new Vector2(0f, -145f);
        asRect.sizeDelta = new Vector2(-16f, 22f);

        // Concise Behavior Cue (readable 16.5pt, never cramped)
        TMP_Text behaviorCueText = CreateTMP("BehaviorCueText", leftColumn.transform, resolvedFont, crispShadowMat,
            "Growling • Backing away", 16.5f, FontStyles.Bold, new Color(1.00f, 0.76f, 0.58f, 1f), TextAlignmentOptions.Center);
        RectTransform bcRect = behaviorCueText.rectTransform;
        bcRect.anchorMin = new Vector2(0f, 1f);
        bcRect.anchorMax = new Vector2(1f, 1f);
        bcRect.pivot = new Vector2(0.5f, 1f);
        bcRect.anchoredPosition = new Vector2(0f, -172f);
        bcRect.sizeDelta = new Vector2(-20f, 38f);
        behaviorCueText.textWrappingMode = TextWrappingModes.Normal;

        // Comfort / Trust Gauge (bottom of sidebar — clean, readable, NO cramped tiny footnote!)
        GameObject trustContainer = CreateUIObject("TrustContainer", leftColumn.transform);
        RectTransform trustRect = trustContainer.GetComponent<RectTransform>();
        trustRect.anchorMin = new Vector2(0f, 0f);
        trustRect.anchorMax = new Vector2(1f, 0f);
        trustRect.pivot = new Vector2(0.5f, 0f);
        trustRect.anchoredPosition = new Vector2(0f, 10f);
        trustRect.sizeDelta = new Vector2(-24f, 64f);

        TMP_Text trustLabel = CreateTMP("TrustStateLabel", trustContainer.transform, resolvedFont, crispShadowMat,
            "COMFORT: FEARFUL", 16.5f, FontStyles.Bold, creamWhiteText, TextAlignmentOptions.TopLeft);
        RectTransform tlRect = trustLabel.rectTransform;
        tlRect.anchorMin = new Vector2(0f, 1f);
        tlRect.anchorMax = new Vector2(1f, 1f);
        tlRect.pivot = new Vector2(0.5f, 1f);
        tlRect.anchoredPosition = Vector2.zero;
        tlRect.sizeDelta = new Vector2(0f, 22f);

        // 4 Pixel Hearts (aligned right on same row as bar, or clean row above bar)
        GameObject heartsRow = CreateUIObject("TrustHeartsRow", trustContainer.transform);
        RectTransform hrRect = heartsRow.GetComponent<RectTransform>();
        hrRect.anchorMin = new Vector2(0f, 1f);
        hrRect.anchorMax = new Vector2(1f, 1f);
        hrRect.pivot = new Vector2(0.5f, 1f);
        hrRect.anchoredPosition = new Vector2(0f, -24f);
        hrRect.sizeDelta = new Vector2(0f, 22f);
        HorizontalLayoutGroup hlg = heartsRow.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 8f;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        Image[] heartImages = new Image[4];
        for (int i = 0; i < 4; i++)
        {
            GameObject heartGo = CreateUIObject($"TrustHeart_{i + 1}", heartsRow.transform);
            heartGo.GetComponent<RectTransform>().sizeDelta = new Vector2(22f, 20f);
            Image heartImg = heartGo.AddComponent<Image>();
            heartImg.preserveAspect = true;
            heartImg.sprite = i == 0 ? heartFullSprite : heartEmptySprite;
            heartImages[i] = heartImg;
        }

        // Smooth Comfort Bar
        GameObject trustBarBgGo = CreateUIObject("TrustBarBg", trustContainer.transform);
        RectTransform tbbRect = trustBarBgGo.GetComponent<RectTransform>();
        tbbRect.anchorMin = new Vector2(0f, 0f);
        tbbRect.anchorMax = new Vector2(1f, 0f);
        tbbRect.pivot = new Vector2(0.5f, 0f);
        tbbRect.anchoredPosition = Vector2.zero;
        tbbRect.sizeDelta = new Vector2(0f, 14f);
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
        // SUBTLE VERTICAL DIVIDER LINE (Generous padding between Left & Right)
        // =====================================================================
        GameObject dividerGo = CreateUIObject("VerticalDivider", stageContent.transform);
        RectTransform divRect = dividerGo.GetComponent<RectTransform>();
        divRect.anchorMin = new Vector2(0f, 0f);
        divRect.anchorMax = new Vector2(0f, 1f);
        divRect.pivot = new Vector2(0.5f, 0.5f);
        divRect.anchoredPosition = new Vector2(310f, 0f);
        divRect.sizeDelta = new Vector2(2f, -16f);
        Image divImg = dividerGo.AddComponent<Image>();
        divImg.color = dividerLineColor;

        // =====================================================================
        // RIGHT COLUMN: Stage Header + Typewriter Prompt + High-Contrast Choices
        // =====================================================================
        GameObject rightColumn = CreateUIObject("RightDialogueColumn", stageContent.transform);
        RectTransform rcRect = rightColumn.GetComponent<RectTransform>();
        rcRect.anchorMin = Vector2.zero;
        rcRect.anchorMax = Vector2.one;
        rcRect.offsetMin = new Vector2(328f, 0f);
        rcRect.offsetMax = Vector2.zero;

        // Warm Gold Step Header (NO duplicate animal name on right!)
        TMP_Text stageHeaderText = CreateTMP("StageHeaderText", rightColumn.transform, resolvedFont, crispShadowMat,
            "RESCUE STEP 1: OBSERVE", 22f, FontStyles.Bold, warmGoldHeader, TextAlignmentOptions.TopLeft);
        RectTransform shRect = stageHeaderText.rectTransform;
        shRect.anchorMin = new Vector2(0f, 1f);
        shRect.anchorMax = new Vector2(1f, 1f);
        shRect.pivot = new Vector2(0.5f, 1f);
        shRect.offsetMin = new Vector2(6f, -30f);
        shRect.offsetMax = new Vector2(-6f, 0f);

        // Prompt Panel
        GameObject promptBox = CreateUIObject("PromptBox", rightColumn.transform);
        RectTransform pBoxRect = promptBox.GetComponent<RectTransform>();
        pBoxRect.anchorMin = new Vector2(0f, 1f);
        pBoxRect.anchorMax = new Vector2(1f, 1f);
        pBoxRect.pivot = new Vector2(0.5f, 1f);
        pBoxRect.anchoredPosition = new Vector2(0f, -34f);
        pBoxRect.sizeDelta = new Vector2(0f, 76f);
        Image pBoxBg = promptBox.AddComponent<Image>();
        pBoxBg.color = innerSubPanelBg;

        TMP_Text promptBodyText = CreateTMP("PromptBodyText", promptBox.transform, resolvedFont, crispShadowMat,
            "You encountered an unfamiliar dog. It is growling and backing away. What should you do first?",
            21f, FontStyles.Normal, creamWhiteText, TextAlignmentOptions.MidlineLeft);
        StretchWithPadding(promptBodyText.rectTransform, 16f, 16f, 6f, 6f);
        promptBodyText.textWrappingMode = TextWrappingModes.Normal;

        // High-Contrast Choice Buttons Container (bottom 162px)
        GameObject choicesContainer = CreateUIObject("ChoicesContainer", rightColumn.transform);
        RectTransform ccRect = choicesContainer.GetComponent<RectTransform>();
        ccRect.anchorMin = new Vector2(0f, 0f);
        ccRect.anchorMax = new Vector2(1f, 0f);
        ccRect.pivot = new Vector2(0.5f, 0f);
        ccRect.anchoredPosition = Vector2.zero;
        ccRect.sizeDelta = new Vector2(0f, 162f);

        VerticalLayoutGroup vlg = choicesContainer.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 8f;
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

            // Outer crisp tan/wood border frame (highlights bright gold-tan on hover!)
            GameObject btnGo = CreateUIObject($"ChoiceButton_{keyChar}", choicesContainer.transform);
            Image borderImg = btnGo.AddComponent<Image>();
            borderImg.color = new Color(0.72f, 0.55f, 0.37f, 0.92f);

            // Inner high-contrast medium-brown button fill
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

            // Left Pixel Pointing Hand Cursor (shows on hover/selection!)
            GameObject pointerGo = CreateUIObject("HandPointer", innerBarGo.transform);
            RectTransform ptrRect = pointerGo.GetComponent<RectTransform>();
            ptrRect.anchorMin = new Vector2(0f, 0.5f);
            ptrRect.anchorMax = new Vector2(0f, 0.5f);
            ptrRect.pivot = new Vector2(0f, 0.5f);
            ptrRect.anchoredPosition = new Vector2(10f, 0f);
            ptrRect.sizeDelta = new Vector2(28f, 24f);
            Image ptrImg = pointerGo.AddComponent<Image>();
            ptrImg.sprite = handPointerSprite;
            ptrImg.preserveAspect = true;
            ptrImg.raycastTarget = false;
            ptrImg.enabled = false;

            // Content container that shifts +6px right smoothly on hover/selection
            GameObject shiftGroupGo = CreateUIObject("ChoiceContentShift", innerBarGo.transform);
            RectTransform sgRect = shiftGroupGo.GetComponent<RectTransform>();
            sgRect.anchorMin = Vector2.zero;
            sgRect.anchorMax = Vector2.one;
            sgRect.offsetMin = new Vector2(44f, 0f);
            sgRect.offsetMax = new Vector2(-14f, 0f);

            // Crisp A / B / C Key Badge Pill
            GameObject keyBadgeGo = CreateUIObject("KeyBadge", shiftGroupGo.transform);
            RectTransform kbRect = keyBadgeGo.GetComponent<RectTransform>();
            kbRect.anchorMin = new Vector2(0f, 0.5f);
            kbRect.anchorMax = new Vector2(0f, 0.5f);
            kbRect.pivot = new Vector2(0f, 0.5f);
            kbRect.anchoredPosition = new Vector2(0f, 0f);
            kbRect.sizeDelta = new Vector2(32f, 30f);
            Image kbImg = keyBadgeGo.AddComponent<Image>();
            kbImg.color = new Color(0.20f, 0.12f, 0.09f, 1f);

            Outline kbOutline = keyBadgeGo.AddComponent<Outline>();
            kbOutline.effectColor = new Color(0.84f, 0.67f, 0.45f, 0.85f);
            kbOutline.effectDistance = new Vector2(1.5f, -1.5f);

            TMP_Text kbText = CreateTMP("KeyLetter", keyBadgeGo.transform, resolvedFont, crispShadowMat,
                keyChar.ToString(), 18f, FontStyles.Bold, warmGoldHeader, TextAlignmentOptions.Center);
            StretchFull(kbText.rectTransform);

            // Choice Text Label
            TMP_Text btnText = CreateTMP("Label", shiftGroupGo.transform, resolvedFont, crispShadowMat,
                "Choice option", 19.5f, FontStyles.Bold, creamWhiteText, TextAlignmentOptions.MidlineLeft);
            RectTransform btRect = btnText.rectTransform;
            btRect.anchorMin = Vector2.zero;
            btRect.anchorMax = Vector2.one;
            btRect.offsetMin = new Vector2(44f, 2f);
            btRect.offsetMax = new Vector2(0f, -2f);
            btnText.textWrappingMode = TextWrappingModes.Normal;

            EncounterChoiceHoverHighlight hover = btnGo.AddComponent<EncounterChoiceHoverHighlight>();
            hover.Configure(btn, barImg, borderImg, kbImg, kbText, ptrImg, sgRect, btnText);

            choiceButtons[i] = btn;
            choiceTexts[i] = btnText;
            choiceBadgeTexts[i] = kbText;
        }

        // Feedback Container (swaps cleanly in place of choices)
        GameObject feedbackContainer = CreateUIObject("FeedbackContainer", rightColumn.transform);
        RectTransform fcRect = feedbackContainer.GetComponent<RectTransform>();
        fcRect.anchorMin = new Vector2(0f, 0f);
        fcRect.anchorMax = new Vector2(1f, 0f);
        fcRect.pivot = new Vector2(0.5f, 0f);
        fcRect.anchoredPosition = Vector2.zero;
        fcRect.sizeDelta = new Vector2(0f, 162f);
        Image feedbackBg = feedbackContainer.AddComponent<Image>();
        feedbackBg.color = new Color(0.15f, 0.31f, 0.20f, 0.98f);

        GameObject fbIconGo = CreateUIObject("FeedbackStatusIcon", feedbackContainer.transform);
        RectTransform fbiRect = fbIconGo.GetComponent<RectTransform>();
        fbiRect.anchorMin = new Vector2(0f, 1f);
        fbiRect.anchorMax = new Vector2(0f, 1f);
        fbiRect.pivot = new Vector2(0f, 1f);
        fbiRect.anchoredPosition = new Vector2(16f, -12f);
        fbiRect.sizeDelta = new Vector2(28f, 28f);
        Image fbIconImg = fbIconGo.AddComponent<Image>();
        fbIconImg.sprite = checkIconSprite;
        fbIconImg.preserveAspect = true;

        TMP_Text feedbackTitle = CreateTMP("FeedbackTitle", feedbackContainer.transform, resolvedFont, crispShadowMat,
            "Great Decision!", 21f, FontStyles.Bold, new Color(0.66f, 0.97f, 0.69f, 1f), TextAlignmentOptions.TopLeft);
        RectTransform ftRect = feedbackTitle.rectTransform;
        ftRect.anchorMin = new Vector2(0f, 1f);
        ftRect.anchorMax = new Vector2(1f, 1f);
        ftRect.pivot = new Vector2(0.5f, 1f);
        ftRect.offsetMin = new Vector2(54f, -40f);
        ftRect.offsetMax = new Vector2(-16f, -10f);

        TMP_Text feedbackBody = CreateTMP("FeedbackBody", feedbackContainer.transform, resolvedFont, crispShadowMat,
            "Educational explanation appears here.", 18.5f, FontStyles.Normal, creamWhiteText, TextAlignmentOptions.TopLeft);
        RectTransform fbRect = feedbackBody.rectTransform;
        fbRect.anchorMin = Vector2.zero;
        fbRect.anchorMax = Vector2.one;
        fbRect.offsetMin = new Vector2(18f, 54f);
        fbRect.offsetMax = new Vector2(-18f, -44f);
        feedbackBody.textWrappingMode = TextWrappingModes.Normal;

        GameObject fbBtnGo = CreateUIObject("FeedbackActionButton", feedbackContainer.transform);
        RectTransform fbBtnRect = fbBtnGo.GetComponent<RectTransform>();
        fbBtnRect.anchorMin = new Vector2(1f, 0f);
        fbBtnRect.anchorMax = new Vector2(1f, 0f);
        fbBtnRect.pivot = new Vector2(1f, 0f);
        fbBtnRect.anchoredPosition = new Vector2(-14f, 10f);
        fbBtnRect.sizeDelta = new Vector2(210f, 42f);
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
            "Continue  >", 19f, FontStyles.Bold, darkInkText, TextAlignmentOptions.Center);
        StretchFull(feedbackActionBtnText.rectTransform);

        feedbackContainer.SetActive(false);

        // =====================================================================
        // COMPLETION PANEL (Selected Boy/Girl Hero + Rescued Animal side-by-side)
        // =====================================================================
        GameObject completionPanel = CreateUIObject("CompletionPanelRoot", mainFrameGo.transform);
        StretchWithPadding(completionPanel.GetComponent<RectTransform>(), 24f, 24f, 18f, 18f);
        Image compBg = completionPanel.AddComponent<Image>();
        compBg.color = innerSubPanelBg;

        GameObject compHeroFrame = CreateUIObject("CompletionHeroPortraitBox", completionPanel.transform);
        RectTransform chfRect = compHeroFrame.GetComponent<RectTransform>();
        chfRect.anchorMin = new Vector2(0f, 0.5f);
        chfRect.anchorMax = new Vector2(0f, 0.5f);
        chfRect.pivot = new Vector2(0f, 0.5f);
        chfRect.anchoredPosition = new Vector2(30f, 0f);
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
            hbRect.anchoredPosition = new Vector2(174f, 0f);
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
        cafRect.anchoredPosition = new Vector2(220f, 0f);
        cafRect.sizeDelta = new Vector2(132f, 132f);
        Image cafImg = compAnimalFrame.AddComponent<Image>();
        ApplyBoxSpriteOrFallback(cafImg, portraitBoxSprite, tanWoodBorder);

        GameObject compPortraitGo = CreateUIObject("CompletionPortrait", compAnimalFrame.transform);
        StretchWithPadding(compPortraitGo.GetComponent<RectTransform>(), 10f, 10f, 10f, 10f);
        Image compPortraitImg = compPortraitGo.AddComponent<Image>();
        compPortraitImg.preserveAspect = true;

        TMP_Text compTitleText = CreateTMP("CompletionTitle", completionPanel.transform, resolvedFont, crispShadowMat,
            "RESCUE SUCCESSFUL!", 32f, FontStyles.Bold, new Color(0.66f, 0.97f, 0.69f, 1f), TextAlignmentOptions.TopLeft);
        RectTransform ctRect = compTitleText.rectTransform;
        ctRect.anchorMin = new Vector2(0f, 1f);
        ctRect.anchorMax = new Vector2(1f, 1f);
        ctRect.pivot = new Vector2(0f, 1f);
        ctRect.offsetMin = new Vector2(382f, -72f);
        ctRect.offsetMax = new Vector2(-28f, -24f);

        TMP_Text compMessageText = CreateTMP("CompletionMessage", completionPanel.transform, resolvedFont, crispShadowMat,
            "Milo has been safely assisted and added to the PAWLSE shelter collection.",
            21f, FontStyles.Normal, creamWhiteText, TextAlignmentOptions.TopLeft);
        RectTransform cmRect = compMessageText.rectTransform;
        cmRect.anchorMin = new Vector2(0f, 1f);
        cmRect.anchorMax = new Vector2(1f, 1f);
        cmRect.pivot = new Vector2(0f, 1f);
        cmRect.offsetMin = new Vector2(382f, -156f);
        cmRect.offsetMax = new Vector2(-28f, -80f);
        compMessageText.textWrappingMode = TextWrappingModes.Normal;

        TMP_Text compCollectionText = CreateTMP("CompletionCollectionText", completionPanel.transform, resolvedFont, crispShadowMat,
            "PAWLSE Shelter Collection: 1 Animal Assisted",
            19f, FontStyles.Bold, warmGoldHeader, TextAlignmentOptions.BottomLeft);
        RectTransform colRect = compCollectionText.rectTransform;
        colRect.anchorMin = new Vector2(0f, 0f);
        colRect.anchorMax = new Vector2(0.72f, 0f);
        colRect.pivot = new Vector2(0f, 0f);
        colRect.offsetMin = new Vector2(382f, 28f);
        colRect.offsetMax = new Vector2(0f, 62f);

        GameObject compBtnGo = CreateUIObject("CompletionContinueButton", completionPanel.transform);
        RectTransform cbRect = compBtnGo.GetComponent<RectTransform>();
        cbRect.anchorMin = new Vector2(1f, 0f);
        cbRect.anchorMax = new Vector2(1f, 0f);
        cbRect.pivot = new Vector2(1f, 0f);
        cbRect.anchoredPosition = new Vector2(-24f, 20f);
        cbRect.sizeDelta = new Vector2(260f, 50f);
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
            "Continue Exploring", 20f, FontStyles.Bold, darkInkText, TextAlignmentOptions.Center);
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
        return go;
    }

    private static TMP_Text CreateTMP(
        string name,
        Transform parent,
        TMP_FontAsset font,
        Material sharedMaterial,
        string text,
        float fontSize,
        FontStyles style,
        Color color,
        TextAlignmentOptions alignment)
    {
        GameObject go = CreateUIObject(name, parent);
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
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
    }
}
