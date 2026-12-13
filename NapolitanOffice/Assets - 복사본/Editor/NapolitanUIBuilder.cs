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

    // 오피스 단말기 & 현장 바디캠 컬러 팔레트
    private static readonly Color ColBgDeep = new Color(0.04f, 0.05f, 0.07f, 1.00f);
    private static readonly Color ColWinBg = new Color(0.07f, 0.09f, 0.12f, 0.98f);
    private static readonly Color ColHeaderBlue = new Color(0.11f, 0.22f, 0.36f, 1.00f);
    private static readonly Color ColBtnNormal = new Color(0.10f, 0.13f, 0.18f, 1.00f);
    private static readonly Color ColBtnAccent = new Color(0.25f, 0.10f, 0.13f, 1.00f);
    private static readonly Color ColBorderSteel = new Color(0.32f, 0.40f, 0.50f, 0.70f);
    private static readonly Color ColTextMain = new Color(0.92f, 0.94f, 0.96f, 1.00f);
    private static readonly Color ColTextAccent = new Color(0.92f, 0.32f, 0.36f, 1.00f);
    private static readonly Color ColCamGreen = new Color(0.45f, 0.85f, 0.65f, 1.00f);

    [MenuItem("Napolitan/Build InGame UI (1080x1920)")]
    public static void BuildAll()
    {
        EnsureFolder(PREFAB_DIR);

        // 1. 프리팹 2종 생성 (오피스 단말기 스타일)
        TMP_Text logPrefab = CreateLogLinePrefab();
        Button btnPrefab = CreateActionButtonPrefab();

        // 2. EventSystem 확인
        if (Object.FindAnyObjectByType<EventSystem>() == null)
        {
            var esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            Undo.RegisterCreatedObjectUndo(esGo, "Create EventSystem");
        }

        // 3. 기존 Canvas 교체 (이미 생성된 TitleRootPanel이 있다면 보존)
        var oldCanvas = GameObject.Find("NapolitanCanvas");
        if (oldCanvas != null) Undo.DestroyObjectImmediate(oldCanvas);

        var canvasGo = new GameObject("NapolitanCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(canvasGo, "Create NapolitanCanvas");

        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;

        var controller = canvasGo.AddComponent<InGameUIController>();

        // 4. SafeAreaPanel
        var safePanel = CreatePanel(canvasGo.transform, "SafeAreaPanel", ColBgDeep);
        SetStretch(safePanel, 0, 0, 0, 0);
        safePanel.gameObject.AddComponent<SafeAreaFitter>();

        // ── 1) 상단 업무 단말기 HUD 바 (Height: 120px) ──
        var topHud = CreatePanel(safePanel, "TopHudPanel", ColHeaderBlue);
        topHud.anchorMin = new Vector2(0, 1);
        topHud.anchorMax = new Vector2(1, 1);
        topHud.pivot = new Vector2(0.5f, 1);
        topHud.sizeDelta = new Vector2(0, 120);
        topHud.anchoredPosition = Vector2.zero;
        AddOutline(topHud.gameObject, ColBorderSteel);

        var hLayout = topHud.gameObject.AddComponent<HorizontalLayoutGroup>();
        hLayout.padding = new RectOffset(24, 24, 16, 16);
        hLayout.spacing = 10;
        hLayout.childAlignment = TextAnchor.MiddleCenter;
        hLayout.childControlWidth = true;
        hLayout.childControlHeight = true;
        hLayout.childForceExpandWidth = false;
        hLayout.childForceExpandHeight = true;

        var txtRoom = CreateText(topHud, "Txt_RoomName", "현장: 경비실", 30, TextAlignmentOptions.Left);
        txtRoom.fontStyle = FontStyles.Bold;
        AddLayoutElement(txtRoom.gameObject, flexibleWidth: 1.4f);

        var txtTime = CreateText(topHud, "Txt_Time", "01:00", 30, TextAlignmentOptions.Center);
        txtTime.color = new Color(0.98f, 0.85f, 0.45f, 1f);
        txtTime.fontStyle = FontStyles.Bold;
        AddLayoutElement(txtTime.gameObject, preferredWidth: 115);

        var txtAp = CreateText(topHud, "Txt_Ap", "정신력 100", 26, TextAlignmentOptions.Center);
        AddLayoutElement(txtAp.gameObject, preferredWidth: 170);

        var btnRule = CreateInlineButton(topHud, "Btn_Rulebook", "인수인계", 24, ColBtnAccent);
        AddLayoutElement(btnRule.gameObject, preferredWidth: 132);

        var btnMap = CreateInlineButton(topHud, "Btn_Map", "평면도", 24, ColBtnNormal);
        AddLayoutElement(btnMap.gameObject, preferredWidth: 112);

        var btnBag = CreateInlineButton(topHud, "Btn_Bag", "외근가방", 24, ColBtnNormal);
        AddLayoutElement(btnBag.gameObject, preferredWidth: 132);

        // ── 2) 현장 바디캠 비주얼 스테이지 (상단 120px 아래 ~ 높이 540px) ──
        var visualStage = CreatePanel(safePanel, "VisualStagePanel", new Color(0.02f, 0.03f, 0.04f, 1f));
        visualStage.anchorMin = new Vector2(0, 1);
        visualStage.anchorMax = new Vector2(1, 1);
        visualStage.pivot = new Vector2(0.5f, 1);
        visualStage.sizeDelta = new Vector2(0, 540);
        visualStage.anchoredPosition = new Vector2(0, -120);
        AddOutline(visualStage.gameObject, ColBorderSteel);

        var bgGo = new GameObject("Img_Background", typeof(RectTransform), typeof(Image));
        bgGo.transform.SetParent(visualStage, false);
        SetStretch(bgGo.GetComponent<RectTransform>(), 0, 0, 0, 0);
        var imgBg = bgGo.GetComponent<Image>();
        imgBg.color = Color.white;
        imgBg.preserveAspect = true;
        imgBg.raycastTarget = false;

        // 컷신(CUT) 전용 이미지 레이어
        var cutGo = new GameObject("Img_Cutscene", typeof(RectTransform), typeof(Image));
        cutGo.transform.SetParent(visualStage, false);
        SetStretch(cutGo.GetComponent<RectTransform>(), 0, 0, 0, 0);
        var imgCut = cutGo.GetComponent<Image>();
        imgCut.preserveAspect = true;
        imgCut.raycastTarget = false;
        cutGo.SetActive(false);

        // 바디캠 상단 OSD 오버레이 배지
        var camBadge = CreatePanel(visualStage, "BodycamOsdBar", new Color(0.03f, 0.04f, 0.06f, 0.68f));
        camBadge.anchorMin = new Vector2(0, 1);
        camBadge.anchorMax = new Vector2(1, 1);
        camBadge.pivot = new Vector2(0.5f, 1);
        camBadge.sizeDelta = new Vector2(0, 46);
        camBadge.anchoredPosition = Vector2.zero;
        camBadge.GetComponent<Image>().raycastTarget = false;

        var camTxt = CreateText(camBadge, "Txt_CamOsd", "  ● BODYCAM REC  |  특수환경관리공단 현장 기록 단말", 22, TextAlignmentOptions.Left);
        camTxt.color = ColCamGreen;
        camTxt.raycastTarget = false;
        SetStretch(camTxt.rectTransform, 16, 2, 16, 2);

        var divider = CreatePanel(visualStage, "BottomDivider", ColBorderSteel);
        divider.anchorMin = new Vector2(0, 0);
        divider.anchorMax = new Vector2(1, 0);
        divider.pivot = new Vector2(0.5f, 0);
        divider.sizeDelta = new Vector2(0, 3);

        // ── 3) 중앙 현장 로그(보고서) 영역 (Top 660px ~ Bottom 480px) ──
        var logPanel = CreatePanel(safePanel, "NarrativePanel", new Color(0.05f, 0.06f, 0.08f, 1f));
        SetStretch(logPanel, 0, 480, 0, 660);

        var (scrollLog, logContent) = CreateScrollView(logPanel, "Scroll_NarrativeLog", 24, new RectOffset(36, 36, 26, 26));
        SetStretch(scrollLog.GetComponent<RectTransform>(), 0, 0, 0, 0);

        // ── 4) 하단 업무 지시 / 선택지 패널 (Height: 480px) ──
        var bottomPanel = CreatePanel(safePanel, "BottomControlPanel", ColWinBg);
        bottomPanel.anchorMin = new Vector2(0, 0);
        bottomPanel.anchorMax = new Vector2(1, 0);
        bottomPanel.pivot = new Vector2(0.5f, 0);
        bottomPanel.sizeDelta = new Vector2(0, 480);
        bottomPanel.anchoredPosition = Vector2.zero;
        AddOutline(bottomPanel.gameObject, ColBorderSteel);

        // ChoiceGroup (선택지 모드)
        var choiceGroup = CreatePanel(bottomPanel, "ChoiceGroup", Color.clear);
        SetStretch(choiceGroup, 32, 24, 32, 24);
        var choiceVlg = choiceGroup.gameObject.AddComponent<VerticalLayoutGroup>();
        choiceVlg.spacing = 14;
        choiceVlg.childAlignment = TextAnchor.MiddleCenter;
        choiceVlg.childControlWidth = true;
        choiceVlg.childControlHeight = true;
        choiceVlg.childForceExpandWidth = true;
        choiceVlg.childForceExpandHeight = false;
        choiceGroup.gameObject.SetActive(false);

        // IdleActionGroup (일반 탐색/이동 모드)
        var idleGroup = CreatePanel(bottomPanel, "IdleActionGroup", Color.clear);
        SetStretch(idleGroup, 32, 24, 32, 24);

        var (scrollAct, actContent) = CreateScrollView(idleGroup, "Scroll_Actions", 14, new RectOffset(0, 0, 0, 8));
        SetStretch(scrollAct.GetComponent<RectTransform>(), 0, 120, 0, 0);

        var btnQuickMove = CreateInlineButton(idleGroup, "Btn_QuickMove", "▸ [구역 이동] 다른 현장 구역으로 이동하기", 29, ColBtnAccent);
        var qmRect = btnQuickMove.GetComponent<RectTransform>();
        qmRect.anchorMin = new Vector2(0, 0);
        qmRect.anchorMax = new Vector2(1, 0);
        qmRect.pivot = new Vector2(0.5f, 0);
        qmRect.sizeDelta = new Vector2(0, 100);
        qmRect.anchoredPosition = Vector2.zero;

        // ── 5) 오피스 단말기 모달 팝업 4종 ──
        var (modalRule, ruleBody, btnCloseRule) = CreateTextModal(safePanel, "Modal_Rulebook", "현장 안전수칙 인수인계서", "숙지 완료 (창 닫기)");
        var (modalMap, mapListRoot, btnCloseMap) = CreateListModal(safePanel, "Modal_Map", "시설 평면도 — 이동 구역 선택", "닫기");
        var (modalBag, bagItemRoot, txtBagLogs, btnCloseBag) = CreateBagModal(safePanel);
        var (modalEnd, endTitle, endBody, endFooter, btnRestart) = CreateEndingModal(safePanel);

        // ── 6) FX 화면 오버레이 & NapolitanFxController ──
        var overlayGo = new GameObject("ScreenOverlay", typeof(RectTransform), typeof(Image));
        overlayGo.transform.SetParent(safePanel, false);
        SetStretch(overlayGo.GetComponent<RectTransform>(), 0, 0, 0, 0);
        var overlayImg = overlayGo.GetComponent<Image>();
        overlayImg.color = new Color(0, 0, 0, 0);
        overlayImg.raycastTarget = false;

        var fxCtrl = canvasGo.AddComponent<NapolitanFxController>();
        var bgmSrc = canvasGo.AddComponent<AudioSource>();
        var sfxSrc = canvasGo.AddComponent<AudioSource>();

        var fxSo = new SerializedObject(fxCtrl);
        SetProp(fxSo, "shakeTarget", safePanel);
        SetProp(fxSo, "screenOverlay", overlayImg);
        SetProp(fxSo, "txtTime", txtTime);
        SetProp(fxSo, "bgmSource", bgmSrc);
        SetProp(fxSo, "sfxSource", sfxSrc);
        fxSo.ApplyModifiedPropertiesWithoutUndo();

        // ── 7) InGameUIController 전체 슬롯 안전 바인딩 ──
        var so = new SerializedObject(controller);
        SetProp(so, "txtRoomName", txtRoom);
        SetProp(so, "txtTime", txtTime);
        SetProp(so, "txtAp", txtAp);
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
        SetProp(so, "mapDestListRoot", mapListRoot);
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

        Selection.activeGameObject = canvasGo;
        Debug.Log("<color=#4ADE80>[NapolitanUIBuilder] 오피스 단말기 & 바디캠 톤으로 인게임 UI가 개편되었습니다! (이어서 Step 5 타이틀 빌더도 한 번 실행해 주세요)</color>");
    }

    private static void SetProp(SerializedObject so, string propName, Object value)
    {
        var prop = so.FindProperty(propName);
        if (prop != null)
            prop.objectReferenceValue = value;
        else
            Debug.LogWarning($"[NapolitanUIBuilder] '{so.targetObject.GetType().Name}'에서 '{propName}' 필드를 찾지 못해 건너뛰었습니다.");
    }

    // ───────────────────────── 헬퍼 메서드 ─────────────────────────
    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string[] parts = path.Split('/');
        string cur = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = $"{cur}/{parts[i]}";
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(cur, parts[i]);
            cur = next;
        }
    }

    private static TMP_Text CreateLogLinePrefab()
    {
        var go = new GameObject("LogLinePrefab", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(ContentSizeFitter));
        var tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.fontSize = 31;
        tmp.lineSpacing = 16f;
        tmp.color = ColTextMain;
        tmp.alignment = TextAlignmentOptions.TopLeft;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.raycastTarget = false;

        var csf = go.GetComponent<ContentSizeFitter>();
        csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        string path = $"{PREFAB_DIR}/LogLinePrefab.prefab";
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab.GetComponent<TMP_Text>();
    }

    private static Button CreateActionButtonPrefab()
    {
        var go = new GameObject("ActionButtonPrefab", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        go.GetComponent<Image>().color = ColBtnNormal;
        AddOutline(go, ColBorderSteel);

        var le = go.GetComponent<LayoutElement>();
        le.minHeight = 96;
        le.preferredHeight = 96;
        le.flexibleWidth = 1f;

        var txt = CreateText(go.transform, "Label", "▸ 선택지 항목", 28, TextAlignmentOptions.Left);
        txt.raycastTarget = false;
        SetStretch(txt.rectTransform, 28, 8, 24, 8);

        string path = $"{PREFAB_DIR}/ActionButtonPrefab.prefab";
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab.GetComponent<Button>();
    }

    private static RectTransform CreatePanel(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        if (color.a > 0f)
        {
            var img = go.AddComponent<Image>();
            img.color = color;
        }
        return go.GetComponent<RectTransform>();
    }

    private static void SetStretch(RectTransform rt, float left, float bottom, float right, float top)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
    }

    private static void AddOutline(GameObject go, Color color)
    {
        var outline = go.AddComponent<Outline>();
        outline.effectColor = color;
        outline.effectDistance = new Vector2(1.5f, -1.5f);
    }

    private static void AddLayoutElement(GameObject go, float preferredWidth = -1, float flexibleWidth = -1)
    {
        var le = go.AddComponent<LayoutElement>();
        if (preferredWidth >= 0) le.preferredWidth = preferredWidth;
        if (flexibleWidth >= 0) le.flexibleWidth = flexibleWidth;
    }

    private static TMP_Text CreateText(Transform parent, string name, string content, float size, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = content;
        tmp.fontSize = size;
        tmp.alignment = align;
        tmp.color = ColTextMain;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        return tmp;
    }

    private static Button CreateInlineButton(Transform parent, string name, string label, float fontSize, Color bgColor)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        go.GetComponent<Image>().color = bgColor;
        AddOutline(go, ColBorderSteel);

        var txt = CreateText(go.transform, "Label", label, fontSize, TextAlignmentOptions.Center);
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
        sr.horizontal = false;
        sr.vertical = true;
        sr.movementType = ScrollRect.MovementType.Clamped;
        sr.scrollSensitivity = 35f;

        var vp = CreatePanel(svGo.transform, "Viewport", Color.clear);
        SetStretch(vp, 0, 0, 0, 0);
        vp.gameObject.AddComponent<RectMask2D>();

        var content = CreatePanel(vp, "Content", Color.clear);
        content.anchorMin = new Vector2(0, 1);
        content.anchorMax = new Vector2(1, 1);
        content.pivot = new Vector2(0.5f, 1);
        content.sizeDelta = new Vector2(0, 0);

        var vlg = content.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.padding = padding;
        vlg.spacing = spacing;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        var csf = content.gameObject.AddComponent<ContentSizeFitter>();
        csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        sr.viewport = vp;
        sr.content = content;
        return (sr, content);
    }

    private static void AddWindowHeader(RectTransform box, string title, Color headerColor)
    {
        var header = CreatePanel(box, "WinHeader", headerColor);
        header.anchorMin = new Vector2(0, 1);
        header.anchorMax = new Vector2(1, 1);
        header.pivot = new Vector2(0.5f, 1);
        header.sizeDelta = new Vector2(0, 96);
        header.anchoredPosition = Vector2.zero;

        var tTitle = CreateText(header, "Title", title, 34, TextAlignmentOptions.Left);
        tTitle.fontStyle = FontStyles.Bold;
        SetStretch(tTitle.rectTransform, 32, 8, 32, 8);
    }

    private static (GameObject, TMP_Text, Button) CreateTextModal(Transform parent, string name, string title, string closeLabel)
    {
        var dim = CreatePanel(parent, name, new Color(0, 0, 0, 0.88f));
        SetStretch(dim, 0, 0, 0, 0);

        var box = CreatePanel(dim, "Window", ColWinBg);
        SetStretch(box, 50, 160, 50, 160);
        AddOutline(box.gameObject, ColBorderSteel);
        AddWindowHeader(box, title, ColHeaderBlue);

        var (sr, content) = CreateScrollView(box, "Scroll_Body", 14, new RectOffset(32, 32, 16, 16));
        SetStretch(sr.GetComponent<RectTransform>(), 20, 140, 20, 114);

        var bodyTxt = CreateText(content, "BodyText", "", 30, TextAlignmentOptions.TopLeft);
        bodyTxt.lineSpacing = 14f;
        bodyTxt.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var closeBtn = CreateInlineButton(box, "Btn_Close", closeLabel, 30, ColBtnAccent);
        var cbRect = closeBtn.GetComponent<RectTransform>();
        cbRect.anchorMin = new Vector2(0.15f, 0);
        cbRect.anchorMax = new Vector2(0.85f, 0);
        cbRect.pivot = new Vector2(0.5f, 0);
        cbRect.sizeDelta = new Vector2(0, 95);
        cbRect.anchoredPosition = new Vector2(0, 24);

        dim.gameObject.SetActive(false);
        return (dim.gameObject, bodyTxt, closeBtn);
    }

    private static (GameObject, RectTransform, Button) CreateListModal(Transform parent, string name, string title, string closeLabel)
    {
        var dim = CreatePanel(parent, name, new Color(0, 0, 0, 0.88f));
        SetStretch(dim, 0, 0, 0, 0);

        var box = CreatePanel(dim, "Window", ColWinBg);
        SetStretch(box, 50, 200, 50, 200);
        AddOutline(box.gameObject, ColBorderSteel);
        AddWindowHeader(box, title, ColHeaderBlue);

        var (sr, content) = CreateScrollView(box, "Scroll_List", 16, new RectOffset(32, 32, 16, 16));
        SetStretch(sr.GetComponent<RectTransform>(), 20, 140, 20, 114);

        var closeBtn = CreateInlineButton(box, "Btn_Close", closeLabel, 30, ColBtnNormal);
        var cbRect = closeBtn.GetComponent<RectTransform>();
        cbRect.anchorMin = new Vector2(0.2f, 0);
        cbRect.anchorMax = new Vector2(0.8f, 0);
        cbRect.pivot = new Vector2(0.5f, 0);
        cbRect.sizeDelta = new Vector2(0, 95);
        cbRect.anchoredPosition = new Vector2(0, 24);

        dim.gameObject.SetActive(false);
        return (dim.gameObject, content, closeBtn);
    }

    private static (GameObject, RectTransform, TMP_Text, Button) CreateBagModal(Transform parent)
    {
        var dim = CreatePanel(parent, "Modal_Bag", new Color(0, 0, 0, 0.88f));
        SetStretch(dim, 0, 0, 0, 0);

        var box = CreatePanel(dim, "Window", ColWinBg);
        SetStretch(box, 50, 150, 50, 150);
        AddOutline(box.gameObject, ColBorderSteel);
        AddWindowHeader(box, "외근 가방 — 지급 장비 및 단서", ColHeaderBlue);

        var (srItems, itemRoot) = CreateScrollView(box, "Scroll_Items", 14, new RectOffset(24, 24, 12, 12));
        srItems.GetComponent<RectTransform>().anchorMin = new Vector2(0, 0.45f);
        srItems.GetComponent<RectTransform>().anchorMax = new Vector2(1, 1);
        srItems.GetComponent<RectTransform>().offsetMin = new Vector2(20, 10);
        srItems.GetComponent<RectTransform>().offsetMax = new Vector2(-20, -110);

        var (srLogs, logRoot) = CreateScrollView(box, "Scroll_Logs", 10, new RectOffset(24, 24, 12, 12));
        srLogs.GetComponent<RectTransform>().anchorMin = new Vector2(0, 0);
        srLogs.GetComponent<RectTransform>().anchorMax = new Vector2(1, 0.45f);
        srLogs.GetComponent<RectTransform>().offsetMin = new Vector2(20, 135);
        srLogs.GetComponent<RectTransform>().offsetMax = new Vector2(-20, -10);

        var txtLogs = CreateText(logRoot, "Txt_BagLogs", "", 28, TextAlignmentOptions.TopLeft);
        txtLogs.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var closeBtn = CreateInlineButton(box, "Btn_Close", "가방 닫기", 30, ColBtnNormal);
        var cbRect = closeBtn.GetComponent<RectTransform>();
        cbRect.anchorMin = new Vector2(0.2f, 0);
        cbRect.anchorMax = new Vector2(0.8f, 0);
        cbRect.pivot = new Vector2(0.5f, 0);
        cbRect.sizeDelta = new Vector2(0, 90);
        cbRect.anchoredPosition = new Vector2(0, 24);

        dim.gameObject.SetActive(false);
        return (dim.gameObject, itemRoot, txtLogs, closeBtn);
    }

    private static (GameObject, TMP_Text, TMP_Text, TMP_Text, Button) CreateEndingModal(Transform parent)
    {
        var dim = CreatePanel(parent, "Modal_Ending", new Color(0.01f, 0.02f, 0.03f, 0.96f));
        SetStretch(dim, 0, 0, 0, 0);

        var box = CreatePanel(dim, "Window", ColWinBg);
        SetStretch(box, 44, 110, 44, 110);
        AddOutline(box.gameObject, ColTextAccent);
        AddWindowHeader(box, "외근 결과 보고서 (인사과 제출용)", ColBtnAccent);

        var (sr, content) = CreateScrollView(box, "Scroll_Ending", 22, new RectOffset(32, 32, 16, 16));
        SetStretch(sr.GetComponent<RectTransform>(), 20, 150, 20, 114);

        var tTitle = CreateText(content, "Txt_EndingTitle", "[판정 결과] 제목", 38, TextAlignmentOptions.Left);
        tTitle.fontStyle = FontStyles.Bold;
        tTitle.color = ColTextAccent;
        tTitle.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var tBody = CreateText(content, "Txt_EndingBody", "", 30, TextAlignmentOptions.TopLeft);
        tBody.lineSpacing = 15f;
        tBody.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var tFooter = CreateText(content, "Txt_EndingFooter", "", 27, TextAlignmentOptions.TopLeft);
        tFooter.lineSpacing = 13f;
        tFooter.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var restartBtn = CreateInlineButton(box, "Btn_Restart", "결재 완료 및 본사 복귀", 31, ColHeaderBlue);
        var rbRect = restartBtn.GetComponent<RectTransform>();
        rbRect.anchorMin = new Vector2(0.12f, 0);
        rbRect.anchorMax = new Vector2(0.88f, 0);
        rbRect.pivot = new Vector2(0.5f, 0);
        rbRect.sizeDelta = new Vector2(0, 100);
        rbRect.anchoredPosition = new Vector2(0, 26);

        dim.gameObject.SetActive(false);
        return (dim.gameObject, tTitle, tBody, tFooter, restartBtn);
    }
}
#endif