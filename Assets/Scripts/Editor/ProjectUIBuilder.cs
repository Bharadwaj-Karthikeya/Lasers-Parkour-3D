using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public static class ProjectUIBuilder
{
    private static readonly Color SimplePanelBg = new Color(0.15f, 0.15f, 0.15f, 0.80f);
    private static readonly Color SimpleCardBg = new Color(0.22f, 0.22f, 0.22f, 0.90f);
    private static readonly Color SimpleButtonBg = new Color(0.86f, 0.86f, 0.86f, 1f);
    private static readonly Color SimpleButtonDarkBg = new Color(0.28f, 0.28f, 0.28f, 1f);

    public static void EnsureEventSystem()
    {
        if (Object.FindFirstObjectByType<EventSystem>() != null)
            return;

        GameObject es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();
    }

    public static void BuildLevelHUD(PlayerInventory inventory)
    {
        EnsureEventSystem();

        GameObject canvasObj = CreateCanvas("LevelHUDCanvas", 10);

        // 1. Radiation Overlay Tint (simple flat red/purple flash when hit by UV/XR)
        UnityEngine.UI.Image radVignette = CreateImage("RadiationVignette", canvasObj.transform, new Color(1f, 0f, 0f, 0f));
        StretchFull(radVignette.rectTransform);

        // 2. Top-Left Level Info & Objective
        RectTransform infoCard = CreatePanel("LevelInfoCard", canvasObj.transform, SimplePanelBg);
        SetTopLeft(infoCard, 20f, -20f, 440f, 110f);

        TMP_Text titleTxt = CreateText("LevelTitleText", infoCard, "Level 1 - First Reflection", 20f, FontStyles.Bold, Color.white, TextAlignmentOptions.TopLeft);
        StretchMargins(titleTxt.rectTransform, 12f, 12f, 10f, 70f);

        TMP_Text objTxt = CreateText("ObjectiveText", infoCard, "Collect a mirror and redirect the beam.", 15f, FontStyles.Normal, new Color(0.9f, 0.9f, 0.9f), TextAlignmentOptions.TopLeft);
        objTxt.textWrappingMode = TextWrappingModes.Normal;
        StretchMargins(objTxt.rectTransform, 12f, 12f, 38f, 10f);

        // 3. Top-Center Target & Charging Bar
        RectTransform progCard = CreatePanel("ProgressCard", canvasObj.transform, SimplePanelBg);
        SetTopCenter(progCard, 0f, -20f, 360f, 74f);

        TMP_Text targetCountTxt = CreateText("TargetCountText", progCard, "Targets Illuminated: 0 / 1", 16f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
        StretchMargins(targetCountTxt.rectTransform, 10f, 10f, 6f, 40f);

        UnityEngine.UI.Slider progSlider = CreateSlider("ChargeSlider", progCard, new Color(0.3f, 0.3f, 0.3f), new Color(0.25f, 0.78f, 0.35f));
        SetAnchoredBox(progSlider.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(320f, 16f));

        TMP_Text progTxt = CreateText("ChargeText", progCard, "Charging: 0.0 / 3.0 s", 14f, FontStyles.Normal, Color.white, TextAlignmentOptions.Center);
        StretchMargins(progTxt.rectTransform, 10f, 10f, 48f, 2f);

        // 4. Top-Right Controls Reminder
        RectTransform ctrlCard = CreatePanel("ControlsCard", canvasObj.transform, SimplePanelBg);
        SetTopRight(ctrlCard, -20f, -20f, 250f, 182f);

        TMP_Text ctrlHeader = CreateText("ControlsHeader", ctrlCard, "Controls:", 15f, FontStyles.Bold, Color.yellow, TextAlignmentOptions.TopLeft);
        StretchMargins(ctrlHeader.rectTransform, 10f, 10f, 8f, 150f);

        TMP_Text ctrlBody = CreateText(
            "ControlsBody",
            ctrlCard,
            "WASD / Shift / Space : Move\nE : Pick Up / Re-pick\nF or Click : Place\nQ / R : Rotate Yaw\nZ / X : Tilt Up/Down\n1-6 / Scroll : Select\nV : 3rd / 1st Camera\nESC : Pause",
            14f,
            FontStyles.Normal,
            Color.white,
            TextAlignmentOptions.TopLeft
        );
        StretchMargins(ctrlBody.rectTransform, 10f, 10f, 30f, 8f);

        // 5. Radiation Warning Banner (hidden by default)
        RectTransform radPanel = CreatePanel("RadiationPanel", canvasObj.transform, new Color(0.45f, 0.05f, 0.05f, 0.90f));
        SetTopCenter(radPanel, 0f, -106f, 420f, 60f);

        TMP_Text radTxt = CreateText("RadiationWarningText", radPanel, "WARNING: RADIATION EXPOSURE", 17f, FontStyles.Bold, Color.white, TextAlignmentOptions.Top);
        StretchMargins(radTxt.rectTransform, 10f, 10f, 6f, 28f);

        UnityEngine.UI.Slider radSlider = CreateSlider("RadiationSlider", radPanel, Color.black, Color.red);
        SetAnchoredBox(radSlider.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(380f, 14f));
        radPanel.gameObject.SetActive(false);

        // 6. Center Crosshair & Simple Text Prompts
        UnityEngine.UI.Image crosshair = CreateImage("Crosshair", canvasObj.transform, Color.white);
        SetAnchoredBox(crosshair.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(6f, 6f));

        RectTransform promptBox = CreatePanel("InteractionPrompt", canvasObj.transform, SimplePanelBg);
        SetAnchoredBox(promptBox, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -44f), new Vector2(320f, 36f));
        TMP_Text promptTxt = CreateText("PromptText", promptBox, "Press E to pick up", 16f, FontStyles.Normal, Color.yellow, TextAlignmentOptions.Center);
        StretchFull(promptTxt.rectTransform);
        promptBox.gameObject.SetActive(false);

        RectTransform placeHintBox = CreatePanel("PlacementHint", canvasObj.transform, SimplePanelBg);
        SetAnchoredBox(placeHintBox, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -86f), new Vector2(460f, 34f));
        TMP_Text placeHintTxt = CreateText("PlacementHintText", placeHintBox, "[F / Click] Place | [Q/R] Rotate | [Z/X] Tilt", 14f, FontStyles.Normal, Color.white, TextAlignmentOptions.Center);
        StretchFull(placeHintTxt.rectTransform);
        placeHintBox.gameObject.SetActive(false);

        // 7. Bottom-Center Simple Hotbar
        RectTransform hotbarRoot = CreatePanel("Hotbar", canvasObj.transform, new Color(0.1f, 0.1f, 0.1f, 0.55f));
        SetBottomCenter(hotbarRoot, 0f, 20f, 620f, 84f);
        HorizontalLayoutGroup hlg = hotbarRoot.gameObject.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 8f;
        hlg.padding = new RectOffset(8, 8, 8, 8);
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = true;
        hlg.childForceExpandHeight = true;

        int slotCount = 6;
        UnityEngine.UI.Image[] slotBgs = new UnityEngine.UI.Image[slotCount];
        TMP_Text[] slotTxts = new TMP_Text[slotCount];

        for (int i = 0; i < slotCount; i++)
        {
            RectTransform slotRt = CreatePanel($"Slot_{i + 1}", hotbarRoot, new Color(0.25f, 0.25f, 0.25f, 0.85f));
            slotBgs[i] = slotRt.GetComponent<UnityEngine.UI.Image>();

            TMP_Text sTxt = CreateText("SlotText", slotRt, $"[{i + 1}]", 14f, FontStyles.Normal, Color.white, TextAlignmentOptions.Center);
            StretchMargins(sTxt.rectTransform, 4f, 4f, 4f, 4f);
            slotTxts[i] = sTxt;
        }

        HotbarUI hotbarUI = hotbarRoot.gameObject.AddComponent<HotbarUI>();
        hotbarUI.Bind(inventory, slotBgs, null, slotTxts);

        // 8. Pause Overlay
        RectTransform pauseOverlay = CreatePanel("PausePanel", canvasObj.transform, new Color(0f, 0f, 0f, 0.65f));
        StretchFull(pauseOverlay);
        RectTransform pauseCard = CreatePanel("PauseCard", pauseOverlay, SimpleCardBg);
        SetCenter(pauseCard, 380f, 360f);

        TMP_Text pauseTitle = CreateText("PauseTitle", pauseCard, "PAUSED", 30f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
        SetTopCenter(pauseTitle.rectTransform, 0f, -20f, 340f, 42f);

        UnityEngine.UI.Button resumeBtn = CreateButton("ResumeButton", pauseCard, "Resume", SimpleButtonBg, Color.black, new Vector2(0f, 56f), new Vector2(240f, 44f));
        UnityEngine.UI.Button pRestartBtn = CreateButton("PauseRestartButton", pauseCard, "Restart Level", SimpleButtonBg, Color.black, new Vector2(0f, 0f), new Vector2(240f, 44f));
        UnityEngine.UI.Button pCtrlBtn = CreateButton("PauseControlsButton", pauseCard, "Controls", SimpleButtonBg, Color.black, new Vector2(0f, -56f), new Vector2(240f, 44f));
        UnityEngine.UI.Button pMenuBtn = CreateButton("PauseMenuButton", pauseCard, "Main Menu", SimpleButtonDarkBg, Color.white, new Vector2(0f, -112f), new Vector2(240f, 44f));

        // Pause Controls Subpanel
        RectTransform pauseCtrlPanel = CreatePanel("PauseControlsPanel", pauseOverlay, SimpleCardBg);
        SetCenter(pauseCtrlPanel, 580f, 420f);
        TMP_Text pCtrlTitle = CreateText("PauseCtrlTitle", pauseCtrlPanel, "Controls & Optics", 24f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
        SetTopCenter(pCtrlTitle.rectTransform, 0f, -18f, 520f, 38f);
        TMP_Text pCtrlBody = CreateText("PauseCtrlBody", pauseCtrlPanel, GetControlsGuideText(), 16f, FontStyles.Normal, Color.white, TextAlignmentOptions.TopLeft);
        pCtrlBody.textWrappingMode = TextWrappingModes.Normal;
        StretchMargins(pCtrlBody.rectTransform, 24f, 24f, 68f, 70f);
        UnityEngine.UI.Button pCtrlBackBtn = CreateButton("PauseCtrlBackButton", pauseCtrlPanel, "Back", SimpleButtonBg, Color.black, new Vector2(0f, -165f), new Vector2(180f, 42f));
        pauseCtrlPanel.gameObject.SetActive(false);
        pauseOverlay.gameObject.SetActive(false);

        // 9. Completed Overlay
        RectTransform compOverlay = CreatePanel("CompletedPanel", canvasObj.transform, new Color(0f, 0f, 0f, 0.7f));
        StretchFull(compOverlay);
        RectTransform compCard = CreatePanel("CompletedCard", compOverlay, SimpleCardBg);
        SetCenter(compCard, 440f, 340f);

        TMP_Text compTitle = CreateText("CompletedTitle", compCard, "LEVEL COMPLETE!", 28f, FontStyles.Bold, Color.green, TextAlignmentOptions.Center);
        SetTopCenter(compTitle.rectTransform, 0f, -22f, 400f, 44f);

        TMP_Text compStats = CreateText("CompletedStats", compCard, "Time: 0.0 s", 18f, FontStyles.Normal, Color.white, TextAlignmentOptions.Center);
        SetTopCenter(compStats.rectTransform, 0f, -76f, 400f, 56f);

        UnityEngine.UI.Button nextBtn = CreateButton("NextLevelButton", compCard, "Next Level", new Color(0.25f, 0.72f, 0.35f), Color.white, new Vector2(0f, -10f), new Vector2(260f, 46f), out TMP_Text nextBtnTxt);
        UnityEngine.UI.Button cReplayBtn = CreateButton("CompleteReplayButton", compCard, "Replay Level", SimpleButtonBg, Color.black, new Vector2(0f, -68f), new Vector2(260f, 44f));
        UnityEngine.UI.Button cMenuBtn = CreateButton("CompleteMenuButton", compCard, "Main Menu", SimpleButtonDarkBg, Color.white, new Vector2(0f, -124f), new Vector2(260f, 44f));
        compOverlay.gameObject.SetActive(false);

        // 10. Failed (Radiation Death) Overlay
        RectTransform failOverlay = CreatePanel("FailedPanel", canvasObj.transform, new Color(0.2f, 0f, 0f, 0.75f));
        StretchFull(failOverlay);
        RectTransform failCard = CreatePanel("FailedCard", failOverlay, SimpleCardBg);
        SetCenter(failCard, 460f, 320f);

        TMP_Text failTitle = CreateText("FailedTitle", failCard, "RADIATION DEATH", 28f, FontStyles.Bold, Color.red, TextAlignmentOptions.Center);
        SetTopCenter(failTitle.rectTransform, 0f, -22f, 420f, 44f);

        TMP_Text failReason = CreateText("FailedReason", failCard, "Fatal Radiation Exposure.", 17f, FontStyles.Normal, Color.white, TextAlignmentOptions.Center);
        failReason.textWrappingMode = TextWrappingModes.Normal;
        SetTopCenter(failReason.rectTransform, 0f, -76f, 410f, 64f);

        UnityEngine.UI.Button fRetryBtn = CreateButton("FailRetryButton", failCard, "Restart Level", new Color(0.8f, 0.22f, 0.22f), Color.white, new Vector2(0f, -20f), new Vector2(250f, 46f));
        UnityEngine.UI.Button fMenuBtn = CreateButton("FailMenuButton", failCard, "Main Menu", SimpleButtonDarkBg, Color.white, new Vector2(0f, -78f), new Vector2(250f, 44f));
        failOverlay.gameObject.SetActive(false);

        // Bind HUD Controller
        LevelHUDController hud = canvasObj.AddComponent<LevelHUDController>();
        hud.BindReferences(
            titleTxt,
            objTxt,
            targetCountTxt,
            progSlider,
            progTxt,
            crosshair,
            promptBox.gameObject,
            promptTxt,
            placeHintBox.gameObject,
            placeHintTxt,
            radPanel.gameObject,
            radVignette,
            radSlider,
            radTxt,
            pauseOverlay.gameObject,
            pauseCtrlPanel.gameObject,
            compOverlay.gameObject,
            compTitle,
            compStats,
            nextBtn,
            nextBtnTxt,
            failOverlay.gameObject,
            failReason,
            resumeBtn,
            pRestartBtn,
            pCtrlBtn,
            pCtrlBackBtn,
            pMenuBtn,
            cReplayBtn,
            cMenuBtn,
            fRetryBtn,
            fMenuBtn
        );
    }

    public static void BuildMainMenuUI()
    {
        EnsureEventSystem();

        GameObject canvasObj = CreateCanvas("MainMenuCanvas", 0);

        // Simple centered beginner-style Menu Box
        RectTransform homePanel = CreatePanel("HomePanel", canvasObj.transform, SimplePanelBg);
        SetCenter(homePanel, 460f, 420f);

        TMP_Text gameTitle = CreateText("GameTitle", homePanel, "Just Light It Away!", 38f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
        SetTopCenter(gameTitle.rectTransform, 0f, -28f, 420f, 56f);

        TMP_Text subtitle = CreateText("Subtitle", homePanel, "Optical Parkour Puzzle", 18f, FontStyles.Normal, Color.yellow, TextAlignmentOptions.Center);
        SetTopCenter(subtitle.rectTransform, 0f, -84f, 420f, 30f);

        UnityEngine.UI.Button playBtn = CreateButton("PlayButton", homePanel, "Play", new Color(0.25f, 0.72f, 0.35f), Color.white, new Vector2(0f, 24f), new Vector2(300f, 48f), out TMP_Text playTxt);
        UnityEngine.UI.Button lvlSelectBtn = CreateButton("LevelSelectButton", homePanel, "Level Select", SimpleButtonBg, Color.black, new Vector2(0f, -38f), new Vector2(300f, 46f));
        UnityEngine.UI.Button ctrlBtn = CreateButton("ControlsButton", homePanel, "How To Play", SimpleButtonBg, Color.black, new Vector2(0f, -98f), new Vector2(300f, 46f));
        UnityEngine.UI.Button quitBtn = CreateButton("QuitButton", homePanel, "Quit", SimpleButtonDarkBg, Color.white, new Vector2(0f, -158f), new Vector2(300f, 44f));

        // Simple Level Select Panel
        RectTransform lvlPanel = CreatePanel("LevelSelectPanel", canvasObj.transform, SimpleCardBg);
        SetCenter(lvlPanel, 920f, 640f);

        TMP_Text lsTitle = CreateText("LevelSelectTitle", lvlPanel, "Select Level", 30f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
        SetTopCenter(lsTitle.rectTransform, 0f, -20f, 800f, 44f);

        RectTransform gridHolder = CreatePanel("LevelGrid", lvlPanel, new Color(0f, 0f, 0f, 0f));
        StretchMargins(gridHolder, 36f, 36f, 80f, 84f);
        GridLayoutGroup grid = gridHolder.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(400f, 96f);
        grid.spacing = new Vector2(20f, 14f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 2;
        grid.childAlignment = TextAnchor.UpperCenter;

        UnityEngine.UI.Button[] lvlBtns = new UnityEngine.UI.Button[LevelProgress.TotalLevels];
        TMP_Text[] lvlTxts = new TMP_Text[LevelProgress.TotalLevels];

        for (int i = 0; i < LevelProgress.TotalLevels; i++)
        {
            LevelMetadata meta = LevelProgress.GetMetadata(i + 1);
            lvlBtns[i] = CreateButton(
                $"LevelBtn_{i + 1}",
                gridHolder,
                $"Level {meta.Number}: {meta.Title}",
                SimpleButtonDarkBg,
                Color.white,
                Vector2.zero,
                new Vector2(400f, 96f),
                out lvlTxts[i],
                18f
            );
        }

        UnityEngine.UI.Button lvlBackBtn = CreateButton("LevelSelectBackButton", lvlPanel, "Back", SimpleButtonBg, Color.black, new Vector2(0f, -274f), new Vector2(220f, 44f));
        lvlPanel.gameObject.SetActive(false);

        // Simple Controls Panel
        RectTransform ctrlPanel = CreatePanel("ControlsPanel", canvasObj.transform, SimpleCardBg);
        SetCenter(ctrlPanel, 820f, 600f);

        TMP_Text cTitle = CreateText("ControlsTitle", ctrlPanel, "Controls & Optics", 28f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
        SetTopCenter(cTitle.rectTransform, 0f, -20f, 760f, 44f);

        TMP_Text cBody = CreateText("ControlsBody", ctrlPanel, GetControlsGuideText(), 18f, FontStyles.Normal, Color.white, TextAlignmentOptions.TopLeft);
        cBody.textWrappingMode = TextWrappingModes.Normal;
        StretchMargins(cBody.rectTransform, 36f, 36f, 76f, 84f);

        UnityEngine.UI.Button ctrlBackBtn = CreateButton("ControlsBackButton", ctrlPanel, "Back", SimpleButtonBg, Color.black, new Vector2(0f, -250f), new Vector2(220f, 44f));
        ctrlPanel.gameObject.SetActive(false);

        MainMenuController controller = canvasObj.AddComponent<MainMenuController>();
        controller.BindReferences(
            homePanel.gameObject,
            lvlPanel.gameObject,
            ctrlPanel.gameObject,
            playBtn,
            playTxt,
            lvlSelectBtn,
            ctrlBtn,
            quitBtn,
            lvlBackBtn,
            ctrlBackBtn,
            lvlBtns,
            lvlTxts
        );
    }

    private static string GetControlsGuideText()
    {
        return
            "Movement:\n" +
            "- WASD: Move | Shift: Sprint | Space: Jump\n\n" +
            "Optics:\n" +
            "- E: Pick up optical component (also works on placed optics)\n" +
            "- 1-6 or Mouse Wheel: Select component\n" +
            "- Q / R: Rotate Left / Right | Z / X: Tilt Up / Down\n" +
            "- F or Left Click: Place on any flat walkable surface\n" +
            "- V: Toggle 3rd-Person / 1st-Person camera\n" +
            "- ESC: Pause Menu\n\n" +
            "Components & Hazards:\n" +
            "- Flat & Spherical Mirrors: Reflect beams\n" +
            "- Prism: Splits White light into Red, Green, Blue, Violet\n" +
            "- Lens: Focuses beams into Focused light\n" +
            "- Filters: Pass matching color from White light\n" +
            "- UV & X-Ray Beams: Standing inside them causes radiation death!";
    }

    private static GameObject CreateCanvas(string name, int sortingOrder)
    {
        GameObject go = new GameObject(name);
        Canvas c = go.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = sortingOrder;

        CanvasScaler scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        go.AddComponent<GraphicRaycaster>();
        return go;
    }

    private static RectTransform CreatePanel(string name, Transform parent, Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        UnityEngine.UI.Image img = go.AddComponent<UnityEngine.UI.Image>();
        img.color = color;
        img.raycastTarget = false;
        return img.rectTransform;
    }

    private static UnityEngine.UI.Image CreateImage(string name, Transform parent, Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        UnityEngine.UI.Image img = go.AddComponent<UnityEngine.UI.Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    private static TMP_Text CreateText(
        string name,
        Transform parent,
        string content,
        float fontSize,
        FontStyles style,
        Color color,
        TextAlignmentOptions align)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = content;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = align;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static UnityEngine.UI.Slider CreateSlider(string name, Transform parent, Color bgColor, Color fillColor)
    {
        GameObject root = new GameObject(name);
        root.transform.SetParent(parent, false);
        root.AddComponent<RectTransform>();
        UnityEngine.UI.Slider slider = root.AddComponent<UnityEngine.UI.Slider>();
        slider.interactable = false;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 0f;

        UnityEngine.UI.Image bg = CreateImage("Background", root.transform, bgColor);
        StretchFull(bg.rectTransform);

        GameObject fillArea = new GameObject("Fill Area");
        fillArea.transform.SetParent(root.transform, false);
        RectTransform faRt = fillArea.AddComponent<RectTransform>();
        StretchFull(faRt);

        UnityEngine.UI.Image fill = CreateImage("Fill", fillArea.transform, fillColor);
        StretchFull(fill.rectTransform);

        slider.fillRect = fill.rectTransform;
        return slider;
    }

    private static UnityEngine.UI.Button CreateButton(
        string name,
        Transform parent,
        string label,
        Color bgColor,
        Color textColor,
        Vector2 anchoredPos,
        Vector2 size)
    {
        return CreateButton(name, parent, label, bgColor, textColor, anchoredPos, size, out _, 18f);
    }

    private static UnityEngine.UI.Button CreateButton(
        string name,
        Transform parent,
        string label,
        Color bgColor,
        Color textColor,
        Vector2 anchoredPos,
        Vector2 size,
        out TMP_Text labelTmp,
        float fontSize = 18f)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        UnityEngine.UI.Image img = go.AddComponent<UnityEngine.UI.Image>();
        img.color = bgColor;
        img.raycastTarget = true;

        SetAnchoredBox(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), anchoredPos, size);

        UnityEngine.UI.Button btn = go.AddComponent<UnityEngine.UI.Button>();
        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(0.9f, 0.9f, 0.9f, 1f);
        cb.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
        cb.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.7f);
        btn.colors = cb;

        labelTmp = CreateText("Label", go.transform, label, fontSize, FontStyles.Bold, textColor, TextAlignmentOptions.Center);
        StretchMargins(labelTmp.rectTransform, 8f, 8f, 4f, 4f);
        return btn;
    }

    private static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static void StretchMargins(RectTransform rt, float left, float right, float top, float bottom)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
    }

    private static void SetCenter(RectTransform rt, float width, float height)
    {
        SetAnchoredBox(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, height));
    }

    private static void SetTopLeft(RectTransform rt, float x, float y, float width, float height)
    {
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(width, height);
    }

    private static void SetTopRight(RectTransform rt, float x, float y, float width, float height)
    {
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(width, height);
    }

    private static void SetTopCenter(RectTransform rt, float x, float y, float width, float height)
    {
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(width, height);
    }

    private static void SetBottomCenter(RectTransform rt, float x, float y, float width, float height)
    {
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(width, height);
    }

    private static void SetAnchoredBox(RectTransform rt, Vector2 min, Vector2 max, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }
}
