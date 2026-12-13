#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using Napolitan.UI;
using Napolitan.FX;

public static class NapolitanUIBuilder
{
    private const string PREFAB_DIR = "Assets/Prefabs/UI";

    private static readonly Color ColBgDeep      = new Color(0.03f, 0.04f, 0.06f, 1.00f);
    private static readonly Color ColWinBg       = new Color(0.06f, 0.08f, 0.11f, 0.97f);
    private static readonly Color ColHeaderDark  = new Color(0.07f, 0.12f, 0.19f, 1.00f);
    private static readonly Color ColBtnNormal   = new Color(0.11f, 0.15f, 0.21f, 1.00f);
    private static readonly Color ColBtnAccent   = new Color(0.28f, 0.10f, 0.13f, 1.00f);
    private static readonly Color ColBorderSteel = new Color(0.36f, 0.48f, 0.62f, 0.78f);
    private static readonly Color ColTextMain    = new Color(0.93f, 0.95f, 0.97f, 1.00f);
    private static readonly Color ColTextDark    = new Color(0.12f, 0.11f, 0.10f, 1.00f);
    private static readonly Color ColTextAccent  = new Color(0.95f, 0.34f, 0.38f, 1.00f);
    private static readonly Color ColCamGreen    = new Color(0.42f, 0.88f, 0.64f, 1.00f);
    private static readonly Color ColClockGold   = new Color(0.99f, 0.86f, 0.34f, 1.00f);
    private static readonly Color ColCyanAccent  = new Color(0.24f, 0.74f, 0.96f, 1.00f);

    [MenuItem("Napolitan/Build InGame UI (1080x1920)")]
    public static void BuildAll()
    {
        EnsureFolder(PREFAB_DIR);

        TMP_Text logPrefab = CreateLogLinePrefab();
        Button btnPrefab = CreateActionButtonPrefab();
        CreateShopItemButtonPrefab();

        if (Object.FindAnyObjectByType<EventSystem>() == null)
        {
            var esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            Undo.RegisterCreatedObjectUndo(esGo, "Create EventSystem");
        }

        Sprite preservedTitleBg = null;
        var oldCanvas = GameObject.Find("NapolitanCanvas");
        if (oldCanvas != null)
        {
            var oldTitle = oldCanvas.transform.Find("SafeAreaPanel/TitleRootPanel");
            if (oldTitle != null && oldTitle.GetComponent<Image>() != null)
                preservedTitleBg = oldTitle.GetComponent<Image>().sprite;
            Undo.DestroyObjectImmediate(oldCanvas);
        }

        var canvasGo = new GameObject("NapolitanCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(canvasGo, "Create NapolitanCanvas");

        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;

        var controller = canvasGo.AddComponent<InGameUIController>();

        var safePanel = CreatePanel(canvasGo.transform, "SafeAreaPanel", ColBgDeep);
        SetStretch(safePanel, 0, 0, 0, 0);
        safePanel.gameObject.AddComponent<SafeAreaFitter>();

        // ── 1) 상단 2단 오피스 HUD (Height: 176px — 클린 대형 시계 + 행동 그래프 + 3종 메뉴) ──
        var topHud = CreatePanel(safePanel, "TopHudPanel", ColHeaderDark);
        topHud.anchorMin = new Vector2(0, 1); topHud.anchorMax = new Vector2(1, 1);
        topHud.pivot = new Vector2(0.5f, 1); topHud.sizeDelta = new Vector2(0, 176);
        AddOutline(topHud.gameObject, ColBorderSteel);

        var clockBox = CreatePanel(topHud, "ClockBezelPanel", new Color(0.04f, 0.06f, 0.09f, 1f));
        ApplyNineSlice(clockBox.gameObject, "UI/panel_clock_bezel");
        clockBox.anchorMin = new Vector2(0, 1); clockBox.anchorMax = new Vector2(0, 1);
        clockBox.pivot = new Vector2(0, 1);
        clockBox.sizeDelta = new Vector2(246, 94);
        clockBox.anchoredPosition = new Vector2(20, -12);

        var clockTag = CreateText(clockBox, "Txt_ClockTag", "NIGHT SHIFT CLOCK", 14, TextAlignmentOptions.Center);
        clockTag.color = new Color(0.58f, 0.70f, 0.82f, 0.92f);
        clockTag.rectTransform.anchorMin = new Vector2(0, 1); clockTag.rectTransform.anchorMax = new Vector2(1, 1);
        clockTag.rectTransform.pivot = new Vector2(0.5f, 1); clockTag.rectTransform.sizeDelta = new Vector2(0, 22);
        clockTag.rectTransform.anchoredPosition = new Vector2(0, -8);

        var txtTime = CreateText(clockBox, "Txt_Time", "01:00", 46, TextAlignmentOptions.Center);
        txtTime.color = ColClockGold;
        txtTime.fontStyle = FontStyles.Bold;
        txtTime.characterSpacing = 4f;
        SetStretch(txtTime.rectTransform, 10, 8, 10, 26);

        var txtRoom = CreateText(topHud, "Txt_RoomName", "현장: 경비실", 30, TextAlignmentOptions.Left);
        txtRoom.fontStyle = FontStyles.Bold;
        txtRoom.rectTransform.anchorMin = new Vector2(0, 1); txtRoom.rectTransform.anchorMax = new Vector2(1, 1);
        txtRoom.rectTransform.pivot = new Vector2(0, 1);
        txtRoom.rectTransform.offsetMin = new Vector2(284, -58);
        txtRoom.rectTransform.offsetMax = new Vector2(-20, -12);

        var btnRow = CreatePanel(topHud, "HudQuickButtons", Color.clear);
        btnRow.anchorMin = new Vector2(0, 1); btnRow.anchorMax = new Vector2(1, 1);
        btnRow.pivot = new Vector2(0, 1);
        btnRow.offsetMin = new Vector2(284, -108);
        btnRow.offsetMax = new Vector2(-20, -60);
        var btnHlg = btnRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        btnHlg.spacing = 10; btnHlg.childControlWidth = true; btnHlg.childControlHeight = true;
        btnHlg.childForceExpandWidth = true; btnHlg.childForceExpandHeight = true;

        var btnRule = CreateInlineButton(btnRow, "Btn_Rulebook", "인수인계서", 23, ColBtnAccent, "UI/btn_metal_alert");
        var btnMap  = CreateInlineButton(btnRow, "Btn_Map", "시설 평면도", 23, ColBtnNormal, "UI/btn_metal_dark");
        var btnBag  = CreateInlineButton(btnRow, "Btn_Bag", "외근 가방", 23, ColBtnNormal, "UI/btn_metal_dark");

        var gaugeRow = CreatePanel(topHud, "ApGaugeRow", new Color(0.04f, 0.06f, 0.09f, 0.98f));
        gaugeRow.anchorMin = new Vector2(0, 0); gaugeRow.anchorMax = new Vector2(1, 0);
        gaugeRow.pivot = new Vector2(0.5f, 0); gaugeRow.sizeDelta = new Vector2(0, 56);

        var txtAp = CreateText(gaugeRow, "Txt_Ap", "정신력 100/100", 23, TextAlignmentOptions.Left);
        txtAp.fontStyle = FontStyles.Bold;
        txtAp.rectTransform.anchorMin = new Vector2(0, 0); txtAp.rectTransform.anchorMax = new Vector2(0, 1);
        txtAp.rectTransform.pivot = new Vector2(0, 0.5f);
        txtAp.rectTransform.sizeDelta = new Vector2(215, 0);
        txtAp.rectTransform.anchoredPosition = new Vector2(22, 0);

        var barFrame = CreatePanel(gaugeRow, "ApBarFrame", new Color(0.08f, 0.11f, 0.15f, 1f));
        ApplyNineSlice(barFrame.gameObject, "UI/gauge_bar_frame");
        barFrame.anchorMin = new Vector2(0, 0.5f); barFrame.anchorMax = new Vector2(1, 0.5f);
        barFrame.pivot = new Vector2(0.5f, 0.5f);
        barFrame.offsetMin = new Vector2(242, -16);
        barFrame.offsetMax = new Vector2(-106, 16);

        var trailGo = new GameObject("Img_Trail", typeof(RectTransform), typeof(Image));
        trailGo.transform.SetParent(barFrame, false);
        SetStretch(trailGo.GetComponent<RectTransform>(), 4, 4, 4, 4);
        var imgTrail = trailGo.GetComponent<Image>();
        imgTrail.sprite = Resources.Load<Sprite>("UI/gauge_bar_fill");
        imgTrail.type = Image.Type.Filled;
        imgTrail.fillMethod = Image.FillMethod.Horizontal;
        imgTrail.color = new Color(0.95f, 0.32f, 0.35f, 0.45f);

        var fillGo = new GameObject("Img_Fill", typeof(RectTransform), typeof(Image));
        fillGo.transform.SetParent(barFrame, false);
        SetStretch(fillGo.GetComponent<RectTransform>(), 4, 4, 4, 4);
        var imgFill = fillGo.GetComponent<Image>();
        imgFill.sprite = Resources.Load<Sprite>("UI/gauge_bar_fill");
        imgFill.type = Image.Type.Filled;
        imgFill.fillMethod = Image.FillMethod.Horizontal;
        imgFill.color = new Color(0.24f, 0.82f, 0.62f, 1f);

        var txtDelta = CreateText(gaugeRow, "Txt_ApDelta", "", 22, TextAlignmentOptions.Right);
        txtDelta.fontStyle = FontStyles.Bold;
        txtDelta.rectTransform.anchorMin = new Vector2(1, 0); txtDelta.rectTransform.anchorMax = new Vector2(1, 1);
        txtDelta.rectTransform.pivot = new Vector2(1, 0.5f);
        txtDelta.rectTransform.sizeDelta = new Vector2(88, 0);
        txtDelta.rectTransform.anchoredPosition = new Vector2(-16, 0);

        var gaugeView = gaugeRow.gameObject.AddComponent<ActionGaugeGraphView>();
        var gSo = new SerializedObject(gaugeView);
        SetProp(gSo, "imgFillBar", imgFill);
        SetProp(gSo, "imgTrailBar", imgTrail);
        SetProp(gSo, "txtValue", txtAp);
        SetProp(gSo, "txtDelta", txtDelta);
        gSo.ApplyModifiedPropertiesWithoutUndo();

        // ── 2) 현장 바디캠 비주얼 스테이지 (Top 176px 아래 ~ 높이 520px) ──
        var visualStage = CreatePanel(safePanel, "VisualStagePanel", new Color(0.02f, 0.03f, 0.04f, 1f));
        visualStage.anchorMin = new Vector2(0, 1); visualStage.anchorMax = new Vector2(1, 1);
        visualStage.pivot = new Vector2(0.5f, 1); visualStage.sizeDelta = new Vector2(0, 520);
        visualStage.anchoredPosition = new Vector2(0, -176);
        AddOutline(visualStage.gameObject, ColBorderSteel);

        var bgGo = new GameObject("Img_Background", typeof(RectTransform), typeof(Image));
        bgGo.transform.SetParent(visualStage, false);
        SetStretch(bgGo.GetComponent<RectTransform>(), 0, 0, 0, 0);
        var imgBg = bgGo.GetComponent<Image>();
        imgBg.color = Color.white;
        imgBg.preserveAspect = false;
        imgBg.raycastTarget = false;

        var cutGo = new GameObject("Img_Cutscene", typeof(RectTransform), typeof(Image));
        cutGo.transform.SetParent(visualStage, false);
        SetStretch(cutGo.GetComponent<RectTransform>(), 0, 0, 0, 0);
        var imgCut = cutGo.GetComponent<Image>();
        imgCut.preserveAspect = true;
        imgCut.raycastTarget = false;
        cutGo.SetActive(false);

        var crtSpr = Resources.Load<Sprite>("UI/overlay_crt_scanlines");
        if (crtSpr != null)
        {
            var crtGo = new GameObject("Overlay_CRT", typeof(RectTransform), typeof(Image));
            crtGo.transform.SetParent(visualStage, false);
            SetStretch(crtGo.GetComponent<RectTransform>(), 0, 0, 0, 0);
            var crtImg = crtGo.GetComponent<Image>();
            crtImg.sprite = crtSpr;
            crtImg.color = new Color(1f, 1f, 1f, 0.65f);
            crtImg.raycastTarget = false;
        }

        var camBadge = CreatePanel(visualStage, "BodycamOsdBar", new Color(0.03f, 0.04f, 0.06f, 0.72f));
        camBadge.anchorMin = new Vector2(0, 1); camBadge.anchorMax = new Vector2(1, 1);
        camBadge.pivot = new Vector2(0.5f, 1); camBadge.sizeDelta = new Vector2(0, 44);
        camBadge.GetComponent<Image>().raycastTarget = false;

        var camTxt = CreateText(camBadge, "Txt_CamOsd", "  ● BODYCAM REC  |  특수환경관리공단 현장 단말", 21, TextAlignmentOptions.Left);
        camTxt.color = ColCamGreen;
        camTxt.raycastTarget = false;
        SetStretch(camTxt.rectTransform, 14, 2, 260, 2);

        // ── 3) 중앙 현장 로그 영역 (Top 696px ~ Bottom 468px) ──
        var logPanel = CreatePanel(safePanel, "NarrativePanel", new Color(0.05f, 0.06f, 0.08f, 1f));
        SetStretch(logPanel, 0, 468, 0, 696);

        var (scrollLog, logContent) = CreateScrollView(logPanel, "Scroll_NarrativeLog", 22, new RectOffset(34, 34, 24, 24));
        SetStretch(scrollLog.GetComponent<RectTransform>(), 0, 0, 0, 0);

        // ── 4) 하단 조작부 (Height: 468px) ──
        var bottomPanel = CreatePanel(safePanel, "BottomControlPanel", ColWinBg);
        bottomPanel.anchorMin = new Vector2(0, 0); bottomPanel.anchorMax = new Vector2(1, 0);
        bottomPanel.pivot = new Vector2(0.5f, 0); bottomPanel.sizeDelta = new Vector2(0, 468);
        AddOutline(bottomPanel.gameObject, ColBorderSteel);

        var choiceGroup = CreatePanel(bottomPanel, "ChoiceGroup", Color.clear);
        SetStretch(choiceGroup, 28, 20, 28, 20);
        var choiceVlg = choiceGroup.gameObject.AddComponent<VerticalLayoutGroup>();
        choiceVlg.spacing = 14; choiceVlg.childAlignment = TextAnchor.MiddleCenter;
        choiceVlg.childControlWidth = true; choiceVlg.childControlHeight = true;
        choiceVlg.childForceExpandWidth = true; choiceVlg.childForceExpandHeight = false;
        choiceGroup.gameObject.SetActive(false);

        var idleGroup = CreatePanel(bottomPanel, "IdleActionGroup", Color.clear);
        SetStretch(idleGroup, 28, 20, 28, 20);

        var (scrollAct, actContent) = CreateScrollView(idleGroup, "Scroll_Actions", 14, new RectOffset(0, 0, 0, 8));
        SetStretch(scrollAct.GetComponent<RectTransform>(), 0, 114, 0, 0);

        var btnQuickMove = CreateInlineButton(idleGroup, "Btn_QuickMove", "▸ [시설 평면도] 다른 현장 구역으로 이동하기", 28, ColBtnAccent, "UI/btn_metal_alert");
        var qmRect = btnQuickMove.GetComponent<RectTransform>();
        qmRect.anchorMin = new Vector2(0, 0); qmRect.anchorMax = new Vector2(1, 0);
        qmRect.pivot = new Vector2(0.5f, 0); qmRect.sizeDelta = new Vector2(0, 96);

        // ── 5) FX 오버레이 (모든 모달 아래에 위치) ──
        var overlayGo = new GameObject("ScreenOverlay", typeof(RectTransform), typeof(Image));
        overlayGo.transform.SetParent(safePanel, false);
        SetStretch(overlayGo.GetComponent<RectTransform>(), 0, 0, 0, 0);
        var overlayImg = overlayGo.GetComponent<Image>();
        overlayImg.color = new Color(0, 0, 0, 0);
        overlayImg.raycastTarget = false;

        // ── 6) 모달 팝업 4종 (2D 청사진 평면도 + 종이 수칙서 + 정돈된 다크 단말기 모달) ──
        var (modalRule, ruleBody, btnCloseRule) = CreatePaperRulebookModal(safePanel);
        var (modalMap, blueprintView, btnCloseMap) = CreateBlueprintMapModal(safePanel);
        var (modalBag, bagItemRoot, txtBagLogs, btnCloseBag) = CreateBagModal(safePanel);
        var (modalEnd, endTitle, endBody, endFooter, btnRestart) = CreateEndingModal(safePanel);

        // ── 7) NapolitanFxController ──
        var fxCtrl = canvasGo.AddComponent<NapolitanFxController>();
        var bgmSrc = canvasGo.AddComponent<AudioSource>();
        bgmSrc.loop = true; bgmSrc.volume = 0.42f;
        var sfxSrc = canvasGo.AddComponent<AudioSource>();
        sfxSrc.volume = 0.85f;

        var fxSo = new SerializedObject(fxCtrl);
        SetProp(fxSo, "shakeTarget", safePanel);
        SetProp(fxSo, "screenOverlay", overlayImg);
        SetProp(fxSo, "txtTime", txtTime);
        SetProp(fxSo, "bgmSource", bgmSrc);
        SetProp(fxSo, "sfxSource", sfxSrc);
        fxSo.ApplyModifiedPropertiesWithoutUndo();

        // ── 8) InGameUIController 슬롯 바인딩 ──
        var so = new SerializedObject(controller);
        SetProp(so, "txtRoomName", txtRoom);
        SetProp(so, "txtTime", txtTime);
        SetProp(so, "txtAp", txtAp);
        SetProp(so, "apGaugeGraph", gaugeView);
        SetProp(so, "btnRulebook", btnRule);
        SetProp(so, "btnMap", btnMap);
        SetProp(so, "btnBag", btnBag);

        SetProp(so, "imgBackground", imgBg);
        SetProp(so, "imgCutscene", imgCut);
        SetProp(so, "scrollNarrative", scrollLog);
        SetProp(so, "logContentRoot", logContent);
        SetProp(so, "logLinePrefab", logPrefab);

        SetProp(so, "choiceGroup", choiceGroup.gameObject);
        SetProp(so, "choiceListRoot", choiceGroup);
        SetProp(so, "idleActionGroup", idleGroup.gameObject);
        SetProp(so, "actionListRoot", actContent);
        SetProp(so, "btnQuickMove", btnQuickMove);
        SetProp(so, "actionButtonPrefab", btnPrefab);

        SetProp(so, "modalRulebook", modalRule);
        SetProp(so, "txtRulebookBody", ruleBody);
        SetProp(so, "btnCloseRulebook", btnCloseRule);

        SetProp(so, "modalMap", modalMap);
        SetProp(so, "blueprintMapView", blueprintView);
        SetProp(so, "btnCloseMap", btnCloseMap);

        SetProp(so, "modalBag", modalBag);
        SetProp(so, "txtBagLogs", txtBagLogs);
        SetProp(so, "bagItemListRoot", bagItemRoot);
        SetProp(so, "btnCloseBag", btnCloseBag);

        SetProp(so, "modalEnding", modalEnd);
        SetProp(so, "txtEndingTitle", endTitle);
        SetProp(so, "txtEndingBody", endBody);
        SetProp(so, "txtEndingFooter", endFooter);
        SetProp(so, "btnRestart", btnRestart);

        SetProp(so, "fxController", fxCtrl);
        so.ApplyModifiedPropertiesWithoutUndo();

        if (preservedTitleBg != null)
            SessionState.SetString("Napolitan_PreservedTitleBgPath", AssetDatabase.GetAssetPath(preservedTitleBg));

        Selection.activeGameObject = canvasGo;
        Debug.Log("<color=#4ADE80>[NapolitanUIBuilder] Patch 02 인게임 UI (클린 시계 + 2D 청사진 평면도 + 정돈된 모달) 빌드 완료!</color>");
    }

    private static void SetProp(SerializedObject so, string propName, Object value)
    {
        var prop = so.FindProperty(propName);
        if (prop != null) prop.objectReferenceValue = value;
    }

    private static void ApplyNineSlice(GameObject go, string resourcePath)
    {
        if (string.IsNullOrEmpty(resourcePath)) return;
        var spr = Resources.Load<Sprite>(resourcePath);
        if (spr == null) return;
        var img = go.GetComponent<Image>();
        if (img == null) return;
        img.sprite = spr;
        img.type = Image.Type.Sliced;
        img.color = Color.white;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string[] parts = path.Split('/');
        string cur = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = $"{cur}/{parts[i]}";
            if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(cur, parts[i]);
            cur = next;
        }
    }

    private static TMP_Text CreateLogLinePrefab()
    {
        var go = new GameObject("LogLinePrefab", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(TextImpactAnimator));
        var tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.fontSize = 31;
        tmp.lineSpacing = 16f;
        tmp.color = ColTextMain;
        tmp.alignment = TextAlignmentOptions.TopLeft;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.raycastTarget = false;

        string path = $"{PREFAB_DIR}/LogLinePrefab.prefab";
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab.GetComponent<TMP_Text>();
    }

    private static Button CreateActionButtonPrefab()
    {
        var go = new GameObject("ActionButtonPrefab", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        go.GetComponent<Image>().color = ColBtnNormal;
        ApplyNineSlice(go, "UI/btn_metal_dark");
        AddOutline(go, ColBorderSteel);

        var le = go.GetComponent<LayoutElement>();
        le.minHeight = 98; le.preferredHeight = 98; le.flexibleWidth = 1f;

        var txt = CreateText(go.transform, "Label", "▸ 선택지 항목", 28, TextAlignmentOptions.Left);
        txt.raycastTarget = false;
        SetStretch(txt.rectTransform, 30, 10, 26, 10);

        string path = $"{PREFAB_DIR}/ActionButtonPrefab.prefab";
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab.GetComponent<Button>();
    }

    private static Button CreateShopItemButtonPrefab()
    {
        var go = new GameObject("ShopItemButtonPrefab", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        go.GetComponent<Image>().color = ColBtnNormal;
        ApplyNineSlice(go, "UI/btn_metal_dark");
        AddOutline(go, ColBorderSteel);

        var le = go.GetComponent<LayoutElement>();
        le.minHeight = 142; le.preferredHeight = 142; le.flexibleWidth = 1f;

        var txt = CreateText(go.transform, "Label", "보급품 항목", 27, TextAlignmentOptions.Left);
        txt.lineSpacing = 8f;
        txt.raycastTarget = false;
        SetStretch(txt.rectTransform, 32, 16, 28, 16);

        string path = $"{PREFAB_DIR}/ShopItemButtonPrefab.prefab";
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab.GetComponent<Button>();
    }

    private static RectTransform CreatePanel(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        if (color.a > 0f) go.AddComponent<Image>().color = color;
        return go.GetComponent<RectTransform>();
    }

    private static void SetStretch(RectTransform rt, float left, float bottom, float right, float top)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(left, bottom); rt.offsetMax = new Vector2(-right, -top);
    }

    private static void AddOutline(GameObject go, Color color)
    {
        var outline = go.AddComponent<Outline>();
        outline.effectColor = color;
        outline.effectDistance = new Vector2(1.5f, -1.5f);
    }

    private static TMP_Text CreateText(Transform parent, string name, string content, float size, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = content; tmp.fontSize = size; tmp.alignment = align;
        tmp.color = ColTextMain; tmp.textWrappingMode = TextWrappingModes.Normal;
        return tmp;
    }

    private static Button CreateInlineButton(Transform parent, string name, string label, float fontSize, Color bgColor, string nineSlicePath = null)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        go.GetComponent<Image>().color = bgColor;
        ApplyNineSlice(go, nineSlicePath);
        AddOutline(go, ColBorderSteel);

        var txt = CreateText(go.transform, "Label", label, fontSize, TextAlignmentOptions.Center);
        txt.fontStyle = FontStyles.Bold;
        txt.raycastTarget = false;
        SetStretch(txt.rectTransform, 10, 6, 10, 6);
        return go.GetComponent<Button>();
    }

    private static (ScrollRect, RectTransform) CreateScrollView(Transform parent, string name, float spacing, RectOffset padding)
    {
        var svGo = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(ScrollRect));
        svGo.transform.SetParent(parent, false);
        svGo.GetComponent<Image>().color = new Color(0, 0, 0, 0.01f);

        var sr = svGo.GetComponent<ScrollRect>();
        sr.horizontal = false; sr.vertical = true;
        sr.movementType = ScrollRect.MovementType.Clamped; sr.scrollSensitivity = 35f;

        var vp = CreatePanel(svGo.transform, "Viewport", Color.clear);
        SetStretch(vp, 0, 0, 0, 0);
        vp.gameObject.AddComponent<RectMask2D>();

        var content = CreatePanel(vp, "Content", Color.clear);
        content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1);
        content.pivot = new Vector2(0.5f, 1); content.sizeDelta = Vector2.zero;

        var vlg = content.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.padding = padding; vlg.spacing = spacing;
        vlg.childControlWidth = true; vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true; vlg.childForceExpandHeight = false;

        var csf = content.gameObject.AddComponent<ContentSizeFitter>();
        csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        sr.viewport = vp; sr.content = content;
        return (sr, content);
    }

    private static void AddWindowHeader(RectTransform box, string codeTag, string title, Color accentColor)
    {
        var header = CreatePanel(box, "WinHeader", new Color(0.06f, 0.10f, 0.16f, 0.98f));
        header.anchorMin = new Vector2(0, 1); header.anchorMax = new Vector2(1, 1);
        header.pivot = new Vector2(0.5f, 1); header.sizeDelta = new Vector2(0, 104);

        var topLine = CreatePanel(header, "AccentLine", accentColor);
        topLine.anchorMin = new Vector2(0, 1); topLine.anchorMax = new Vector2(1, 1);
        topLine.pivot = new Vector2(0.5f, 1); topLine.sizeDelta = new Vector2(0, 5);

        var code = CreateText(header, "CodeTag", codeTag, 18, TextAlignmentOptions.Left);
        code.color = accentColor;
        code.rectTransform.anchorMin = new Vector2(0, 1); code.rectTransform.anchorMax = new Vector2(1, 1);
        code.rectTransform.pivot = new Vector2(0.5f, 1);
        code.rectTransform.offsetMin = new Vector2(32, -40);
        code.rectTransform.offsetMax = new Vector2(-32, -12);

        var tTitle = CreateText(header, "Title", title, 32, TextAlignmentOptions.Left);
        tTitle.fontStyle = FontStyles.Bold;
        tTitle.rectTransform.anchorMin = new Vector2(0, 0); tTitle.rectTransform.anchorMax = new Vector2(1, 0);
        tTitle.rectTransform.pivot = new Vector2(0.5f, 0);
        tTitle.rectTransform.offsetMin = new Vector2(32, 12);
        tTitle.rectTransform.offsetMax = new Vector2(-32, 58);
    }

    private static (GameObject, TMP_Text, Button) CreatePaperRulebookModal(Transform parent)
    {
        var dim = CreatePanel(parent, "Modal_Rulebook", new Color(0, 0, 0, 0.88f));
        SetStretch(dim, 0, 0, 0, 0);
        dim.gameObject.AddComponent<ModalScrollFixer>();

        var box = CreatePanel(dim, "Window", new Color(0.92f, 0.90f, 0.85f, 1f));
        ApplyNineSlice(box.gameObject, "UI/bg_paper_modal");
        SetStretch(box, 44, 130, 44, 130);
        AddOutline(box.gameObject, new Color(0.28f, 0.25f, 0.21f, 0.9f));
        AddWindowHeader(box, "CONFIDENTIAL // FIELD SAFETY PROTOCOL", "현장 안전수칙 인수인계서 (대외비)", ColTextAccent);

        var (sr, content) = CreateScrollView(box, "Scroll_Body", 14, new RectOffset(36, 36, 26, 26));
        SetStretch(sr.GetComponent<RectTransform>(), 16, 134, 16, 114);

        var bodyTxt = CreateText(content, "BodyText", "", 30, TextAlignmentOptions.TopLeft);
        bodyTxt.color = ColTextDark;
        bodyTxt.lineSpacing = 14f;

        var closeBtn = CreateInlineButton(box, "Btn_Close", "숙지 완료 (창 닫기)", 29, ColBtnAccent, "UI/btn_metal_alert");
        var cbRect = closeBtn.GetComponent<RectTransform>();
        cbRect.anchorMin = new Vector2(0.16f, 0); cbRect.anchorMax = new Vector2(0.84f, 0);
        cbRect.pivot = new Vector2(0.5f, 0); cbRect.sizeDelta = new Vector2(0, 90); cbRect.anchoredPosition = new Vector2(0, 24);

        dim.gameObject.SetActive(false);
        return (dim.gameObject, bodyTxt, closeBtn);
    }

    private static (GameObject, FacilityBlueprintMapView, Button) CreateBlueprintMapModal(Transform parent)
    {
        var dim = CreatePanel(parent, "Modal_Map", new Color(0, 0, 0, 0.90f));
        SetStretch(dim, 0, 0, 0, 0);

        var box = CreatePanel(dim, "Window", ColWinBg);
        ApplyNineSlice(box.gameObject, "UI/panel_modal_frame");
        SetStretch(box, 40, 120, 40, 120);
        AddWindowHeader(box, "BLUEPRINT-MAP // 2D FACILITY FLOORPLAN", "시설 평면도 — 이동할 구역을 터치하세요", ColCyanAccent);

        var infoTxt = CreateText(box, "Txt_MapInfo", "현재 위치: 경비실  |  이동 가능 구역: 1곳", 24, TextAlignmentOptions.Left);
        infoTxt.rectTransform.anchorMin = new Vector2(0, 1); infoTxt.rectTransform.anchorMax = new Vector2(1, 1);
        infoTxt.rectTransform.pivot = new Vector2(0.5f, 1);
        infoTxt.rectTransform.offsetMin = new Vector2(32, -162);
        infoTxt.rectTransform.offsetMax = new Vector2(-32, -114);

        // 2D 청사진 지도 보드
        var board = CreatePanel(box, "BlueprintBoard", new Color(0.04f, 0.10f, 0.16f, 1f));
        var gridSpr = Resources.Load<Sprite>("UI/bg_blueprint_grid");
        if (gridSpr != null)
        {
            var bImg = board.GetComponent<Image>();
            bImg.sprite = gridSpr;
            bImg.color = Color.white;
        }
        SetStretch(board, 28, 194, 28, 170);
        AddOutline(board.gameObject, new Color(0.24f, 0.62f, 0.84f, 0.72f));

        var legendTxt = CreateText(box, "Txt_MapLegend", "● 현재 위치   ■ 이동 가능(터치)   □ 인접 외   ▲ 인영 기록", 21, TextAlignmentOptions.Center);
        legendTxt.rectTransform.anchorMin = new Vector2(0, 0); legendTxt.rectTransform.anchorMax = new Vector2(1, 0);
        legendTxt.rectTransform.pivot = new Vector2(0.5f, 0);
        legendTxt.rectTransform.offsetMin = new Vector2(24, 128);
        legendTxt.rectTransform.offsetMax = new Vector2(-24, 180);

        var closeBtn = CreateInlineButton(box, "Btn_Close", "평면도 닫기", 29, ColBtnNormal, "UI/btn_metal_dark");
        var cbRect = closeBtn.GetComponent<RectTransform>();
        cbRect.anchorMin = new Vector2(0.20f, 0); cbRect.anchorMax = new Vector2(0.80f, 0);
        cbRect.pivot = new Vector2(0.5f, 0); cbRect.sizeDelta = new Vector2(0, 88); cbRect.anchoredPosition = new Vector2(0, 24);

        var mapView = dim.gameObject.AddComponent<FacilityBlueprintMapView>();
        var mSo = new SerializedObject(mapView);
        SetProp(mSo, "mapBoardRoot", board);
        SetProp(mSo, "txtMapHeaderInfo", infoTxt);
        SetProp(mSo, "txtMapLegend", legendTxt);
        mSo.ApplyModifiedPropertiesWithoutUndo();

        dim.gameObject.SetActive(false);
        return (dim.gameObject, mapView, closeBtn);
    }

    private static (GameObject, RectTransform, TMP_Text, Button) CreateBagModal(Transform parent)
    {
        var dim = CreatePanel(parent, "Modal_Bag", new Color(0, 0, 0, 0.88f));
        SetStretch(dim, 0, 0, 0, 0);
        dim.gameObject.AddComponent<ModalScrollFixer>();

        var box = CreatePanel(dim, "Window", ColWinBg);
        ApplyNineSlice(box.gameObject, "UI/panel_modal_frame");
        SetStretch(box, 44, 140, 44, 140);
        AddWindowHeader(box, "FIELD-KIT // EQUIPMENT & EVIDENCE", "외근 가방 — 지급 장비 및 단서", ColCamGreen);

        var (srItems, itemRoot) = CreateScrollView(box, "Scroll_Items", 14, new RectOffset(28, 28, 20, 20));
        srItems.GetComponent<RectTransform>().anchorMin = new Vector2(0, 0.46f);
        srItems.GetComponent<RectTransform>().anchorMax = new Vector2(1, 1);
        srItems.GetComponent<RectTransform>().offsetMin = new Vector2(16, 10);
        srItems.GetComponent<RectTransform>().offsetMax = new Vector2(-16, -112);

        var (srLogs, logRoot) = CreateScrollView(box, "Scroll_Logs", 10, new RectOffset(28, 28, 20, 20));
        srLogs.GetComponent<RectTransform>().anchorMin = new Vector2(0, 0);
        srLogs.GetComponent<RectTransform>().anchorMax = new Vector2(1, 0.46f);
        srLogs.GetComponent<RectTransform>().offsetMin = new Vector2(16, 128);
        srLogs.GetComponent<RectTransform>().offsetMax = new Vector2(-16, -10);

        var txtLogs = CreateText(logRoot, "Txt_BagLogs", "", 28, TextAlignmentOptions.TopLeft);

        var closeBtn = CreateInlineButton(box, "Btn_Close", "가방 닫기", 29, ColBtnNormal, "UI/btn_metal_dark");
        var cbRect = closeBtn.GetComponent<RectTransform>();
        cbRect.anchorMin = new Vector2(0.20f, 0); cbRect.anchorMax = new Vector2(0.80f, 0);
        cbRect.pivot = new Vector2(0.5f, 0); cbRect.sizeDelta = new Vector2(0, 88); cbRect.anchoredPosition = new Vector2(0, 22);

        dim.gameObject.SetActive(false);
        return (dim.gameObject, itemRoot, txtLogs, closeBtn);
    }

    private static (GameObject, TMP_Text, TMP_Text, TMP_Text, Button) CreateEndingModal(Transform parent)
    {
        var dim = CreatePanel(parent, "Modal_Ending", new Color(0.01f, 0.02f, 0.03f, 0.96f));
        SetStretch(dim, 0, 0, 0, 0);
        dim.gameObject.AddComponent<ModalScrollFixer>();

        var box = CreatePanel(dim, "Window", ColWinBg);
        ApplyNineSlice(box.gameObject, "UI/panel_modal_frame");
        SetStretch(box, 44, 110, 44, 110);
        AddWindowHeader(box, "HR-REPORT // INCIDENT CLOSURE", "외근 결과 보고서 (인사과 제출용)", ColTextAccent);

        var (sr, content) = CreateScrollView(box, "Scroll_Ending", 22, new RectOffset(34, 34, 26, 26));
        SetStretch(sr.GetComponent<RectTransform>(), 16, 144, 16, 114);

        var tTitle = CreateText(content, "Txt_EndingTitle", "[판정 결과] 제목", 38, TextAlignmentOptions.Left);
        tTitle.fontStyle = FontStyles.Bold; tTitle.color = ColTextAccent;

        var tBody = CreateText(content, "Txt_EndingBody", "", 30, TextAlignmentOptions.TopLeft);
        tBody.lineSpacing = 15f;

        var tFooter = CreateText(content, "Txt_EndingFooter", "", 27, TextAlignmentOptions.TopLeft);
        tFooter.lineSpacing = 13f;

        var restartBtn = CreateInlineButton(box, "Btn_Restart", "결재 완료 및 본사 복귀", 30, ColBtnNormal, "UI/btn_metal_dark");
        var rbRect = restartBtn.GetComponent<RectTransform>();
        rbRect.anchorMin = new Vector2(0.14f, 0); rbRect.anchorMax = new Vector2(0.86f, 0);
        rbRect.pivot = new Vector2(0.5f, 0); rbRect.sizeDelta = new Vector2(0, 94); rbRect.anchoredPosition = new Vector2(0, 24);

        dim.gameObject.SetActive(false);
        return (dim.gameObject, tTitle, tBody, tFooter, restartBtn);
    }
}
#endif
