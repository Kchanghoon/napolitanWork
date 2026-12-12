#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using Napolitan.UI;

public static class NapolitanUIBuilder
{
    private const string PREFAB_DIR = "Assets/Prefabs/UI";

    [MenuItem("Napolitan/Build InGame UI (1080x1920)")]
    public static void BuildAll()
    {
        EnsureFolder(PREFAB_DIR);

        // 1. 프리팹 2종 자동 생성
        TMP_Text logPrefab = CreateLogLinePrefab();
        Button btnPrefab = CreateActionButtonPrefab();

        // 2. EventSystem 확인 및 생성
        if (Object.FindObjectOfType<EventSystem>() == null)
        {
            var esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            Undo.RegisterCreatedObjectUndo(esGo, "Create EventSystem");
        }

        // 3. 기존 Canvas가 있다면 정리 후 새로 생성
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
        var safePanel = CreatePanel(canvasGo.transform, "SafeAreaPanel", new Color(0.05f, 0.06f, 0.08f, 1f));
        SetStretch(safePanel, 0, 0, 0, 0);
        safePanel.gameObject.AddComponent<SafeAreaFitter>();

        // ── 1) TopHudPanel (상단 140px) ──
        var topHud = CreatePanel(safePanel, "TopHudPanel", new Color(0.09f, 0.11f, 0.14f, 0.95f));
        topHud.anchorMin = new Vector2(0, 1);
        topHud.anchorMax = new Vector2(1, 1);
        topHud.pivot = new Vector2(0.5f, 1);
        topHud.sizeDelta = new Vector2(0, 140);
        topHud.anchoredPosition = Vector2.zero;

        var hLayout = topHud.gameObject.AddComponent<HorizontalLayoutGroup>();
        hLayout.padding = new RectOffset(24, 24, 15, 15);
        hLayout.spacing = 14;
        hLayout.childAlignment = TextAnchor.MiddleCenter;
        hLayout.childForceExpandWidth = true;
        hLayout.childForceExpandHeight = true;

        var txtRoom = CreateText(topHud, "Txt_RoomName", "경비실", 30, TextAlignmentOptions.Left);
        var txtTime = CreateText(topHud, "Txt_Time", "01:00", 30, TextAlignmentOptions.Center);
        var txtAp = CreateText(topHud, "Txt_Ap", "AP 100/100", 28, TextAlignmentOptions.Center);
        var btnRule = CreateInlineButton(topHud, "Btn_Rulebook", "수칙서", 26);
        var btnMap = CreateInlineButton(topHud, "Btn_Map", "지도", 26);
        var btnBag = CreateInlineButton(topHud, "Btn_Bag", "가방", 26);

        // ── 2) MainStagePanel (중앙 영역: Top 140, Bottom 560) ──
        var mainStage = CreatePanel(safePanel, "MainStagePanel", new Color(0.04f, 0.05f, 0.07f, 1f));
        SetStretch(mainStage, 0, 560, 0, 140);

        var bgGo = new GameObject("Img_Background", typeof(RectTransform), typeof(Image));
        bgGo.transform.SetParent(mainStage, false);
        var bgRect = bgGo.GetComponent<RectTransform>();
        SetStretch(bgRect, 0, 0, 0, 0);
        var imgBg = bgGo.GetComponent<Image>();
        imgBg.color = new Color(1, 1, 1, 0.22f); // 텍스트 가독성을 위해 배경 반투명 톤다운
        imgBg.preserveAspect = true;

        var (scrollLog, logContent) = CreateScrollView(mainStage, "Scroll_NarrativeLog", 28);
        SetStretch(scrollLog.GetComponent<RectTransform>(), 20, 20, 20, 20);

        // ── 3) BottomControlPanel (하단 560px) ──
        var bottomPanel = CreatePanel(safePanel, "BottomControlPanel", new Color(0.08f, 0.09f, 0.12f, 0.98f));
        bottomPanel.anchorMin = new Vector2(0, 0);
        bottomPanel.anchorMax = new Vector2(1, 0);
        bottomPanel.pivot = new Vector2(0.5f, 0);
        bottomPanel.sizeDelta = new Vector2(0, 560);
        bottomPanel.anchoredPosition = Vector2.zero;

        // ChoiceGroup
        var choiceGroup = CreatePanel(bottomPanel, "ChoiceGroup", Color.clear);
        SetStretch(choiceGroup, 24, 24, 24, 24);
        var choiceVlg = choiceGroup.gameObject.AddComponent<VerticalLayoutGroup>();
        choiceVlg.spacing = 16;
        choiceVlg.childAlignment = TextAnchor.MiddleCenter;
        choiceVlg.childForceExpandWidth = true;
        choiceVlg.childForceExpandHeight = false;
        choiceGroup.gameObject.SetActive(false);

        // IdleActionGroup
        var idleGroup = CreatePanel(bottomPanel, "IdleActionGroup", Color.clear);
        SetStretch(idleGroup, 24, 24, 24, 24);

        var (scrollAct, actContent) = CreateScrollView(idleGroup, "Scroll_Actions", 14);
        SetStretch(scrollAct.GetComponent<RectTransform>(), 0, 130, 0, 0);

        var btnQuickMove = CreateInlineButton(idleGroup, "Btn_QuickMove", "다른 구역으로 이동하기", 32);
        var qmRect = btnQuickMove.GetComponent<RectTransform>();
        qmRect.anchorMin = new Vector2(0, 0);
        qmRect.anchorMax = new Vector2(1, 0);
        qmRect.pivot = new Vector2(0.5f, 0);
        qmRect.sizeDelta = new Vector2(0, 110);
        qmRect.anchoredPosition = Vector2.zero;
        btnQuickMove.GetComponent<Image>().color = new Color(0.18f, 0.28f, 0.42f, 1f);

        // ── 4) Modals 4종 ──
        // 4-1. 수칙서 모달
        var (modalRule, ruleBody, btnCloseRule) = CreateTextModal(safePanel, "Modal_Rulebook", "근무 수칙서", "확인 (닫기)");

        // 4-2. 지도 모달
        var (modalMap, mapListRoot, btnCloseMap) = CreateListModal(safePanel, "Modal_Map", "이동할 구역 선택", "취소");

        // 4-3. 가방(아이템/흔적) 모달
        var (modalBag, bagItemRoot, txtBagLogs, btnCloseBag) = CreateBagModal(safePanel);

        // 4-4. 엔딩 모달
        var (modalEnd, endTitle, endBody, endFooter, btnRestart) = CreateEndingModal(safePanel);

        // 5. SerializedObject를 통해 InGameUIController의 모든 슬롯 자동 연결
        var so = new SerializedObject(controller);
        so.FindProperty("txtRoomName").objectReferenceValue = txtRoom;
        so.FindProperty("txtTime").objectReferenceValue = txtTime;
        so.FindProperty("txtAp").objectReferenceValue = txtAp;
        so.FindProperty("btnRulebook").objectReferenceValue = btnRule;
        so.FindProperty("btnMap").objectReferenceValue = btnMap;
        so.FindProperty("btnBag").objectReferenceValue = btnBag;

        so.FindProperty("imgBackground").objectReferenceValue = imgBg;
        so.FindProperty("scrollNarrative").objectReferenceValue = scrollLog;
        so.FindProperty("logContentRoot").objectReferenceValue = logContent;
        so.FindProperty("logLinePrefab").objectReferenceValue = logPrefab;

        so.FindProperty("choiceGroup").objectReferenceValue = choiceGroup.gameObject;
        so.FindProperty("choiceListRoot").objectReferenceValue = choiceGroup;
        so.FindProperty("idleActionGroup").objectReferenceValue = idleGroup.gameObject;
        so.FindProperty("actionListRoot").objectReferenceValue = actContent;
        so.FindProperty("btnQuickMove").objectReferenceValue = btnQuickMove;
        so.FindProperty("actionButtonPrefab").objectReferenceValue = btnPrefab;

        so.FindProperty("modalRulebook").objectReferenceValue = modalRule;
        so.FindProperty("txtRulebookBody").objectReferenceValue = ruleBody;
        so.FindProperty("btnCloseRulebook").objectReferenceValue = btnCloseRule;

        so.FindProperty("modalMap").objectReferenceValue = modalMap;
        so.FindProperty("mapDestListRoot").objectReferenceValue = mapListRoot;
        so.FindProperty("btnCloseMap").objectReferenceValue = btnCloseMap;

        so.FindProperty("modalBag").objectReferenceValue = modalBag;
        so.FindProperty("txtBagLogs").objectReferenceValue = txtBagLogs;
        so.FindProperty("bagItemListRoot").objectReferenceValue = bagItemRoot;
        so.FindProperty("btnCloseBag").objectReferenceValue = btnCloseBag;

        so.FindProperty("modalEnding").objectReferenceValue = modalEnd;
        so.FindProperty("txtEndingTitle").objectReferenceValue = endTitle;
        so.FindProperty("txtEndingBody").objectReferenceValue = endBody;
        so.FindProperty("txtEndingFooter").objectReferenceValue = endFooter;
        so.FindProperty("btnRestart").objectReferenceValue = btnRestart;
        so.ApplyModifiedPropertiesWithoutUndo();

        Selection.activeGameObject = canvasGo;
        Debug.Log("<color=#4ADE80>[NapolitanUIBuilder] 1080x1920 인게임 UI 계층과 프리팹 2종, 슬롯 연결이 모두 완료되었습니다!</color>");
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
        var go = new GameObject("LogLinePrefab", typeof(RectTransform), typeof(TextMeshProUGUI));
        var tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.fontSize = 34;
        tmp.lineSpacing = 14f;
        tmp.color = new Color(0.93f, 0.94f, 0.96f, 1f);
        tmp.alignment = TextAlignmentOptions.TopLeft;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        string path = $"{PREFAB_DIR}/LogLinePrefab.prefab";
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab.GetComponent<TMP_Text>();
    }

    private static Button CreateActionButtonPrefab()
    {
        var go = new GameObject("ActionButtonPrefab", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        go.GetComponent<Image>().color = new Color(0.16f, 0.19f, 0.24f, 1f);
        var le = go.GetComponent<LayoutElement>();
        le.minHeight = 105;
        le.preferredHeight = 105;

        var txt = CreateText(go.transform, "Label", "선택지 버튼", 30, TextAlignmentOptions.Center);
        SetStretch(txt.rectTransform, 20, 10, 20, 10);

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

    private static TMP_Text CreateText(Transform parent, string name, string content, float size, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = content;
        tmp.fontSize = size;
        tmp.alignment = align;
        tmp.color = Color.white;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        return tmp;
    }

    private static Button CreateInlineButton(Transform parent, string name, string label, float fontSize)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        go.GetComponent<Image>().color = new Color(0.20f, 0.23f, 0.29f, 1f);

        var txt = CreateText(go.transform, "Label", label, fontSize, TextAlignmentOptions.Center);
        SetStretch(txt.rectTransform, 10, 6, 10, 6);
        return go.GetComponent<Button>();
    }

    private static (ScrollRect, RectTransform) CreateScrollView(Transform parent, string name, float spacing)
    {
        var svGo = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(ScrollRect));
        svGo.transform.SetParent(parent, false);
        svGo.GetComponent<Image>().color = new Color(0, 0, 0, 0.15f);

        var sr = svGo.GetComponent<ScrollRect>();
        sr.horizontal = false;
        sr.vertical = true;
        sr.movementType = ScrollRect.MovementType.Clamped;

        var vp = CreatePanel(svGo.transform, "Viewport", Color.white);
        SetStretch(vp, 0, 0, 0, 0);
        vp.gameObject.AddComponent<Mask>().showMaskGraphic = false;

        var content = CreatePanel(vp, "Content", Color.clear);
        content.anchorMin = new Vector2(0, 1);
        content.anchorMax = new Vector2(1, 1);
        content.pivot = new Vector2(0.5f, 1);
        content.sizeDelta = new Vector2(0, 0);

        var vlg = content.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(16, 16, 16, 16);
        vlg.spacing = spacing;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        var csf = content.gameObject.AddComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        sr.viewport = vp;
        sr.content = content;
        return (sr, content);
    }

    private static (GameObject, TMP_Text, Button) CreateTextModal(Transform parent, string name, string title, string closeLabel)
    {
        var dim = CreatePanel(parent, name, new Color(0, 0, 0, 0.85f));
        SetStretch(dim, 0, 0, 0, 0);

        var box = CreatePanel(dim, "Window", new Color(0.11f, 0.13f, 0.16f, 1f));
        SetStretch(box, 60, 180, 60, 180);

        var tTitle = CreateText(box, "Title", title, 38, TextAlignmentOptions.Center);
        tTitle.rectTransform.anchorMin = new Vector2(0, 1);
        tTitle.rectTransform.anchorMax = new Vector2(1, 1);
        tTitle.rectTransform.pivot = new Vector2(0.5f, 1);
        tTitle.rectTransform.sizeDelta = new Vector2(0, 90);
        tTitle.rectTransform.anchoredPosition = new Vector2(0, -20);

        var (sr, content) = CreateScrollView(box, "Scroll_Body", 12);
        SetStretch(sr.GetComponent<RectTransform>(), 30, 140, 30, 120);
        var bodyTxt = CreateText(content, "BodyText", "", 30, TextAlignmentOptions.TopLeft);
        bodyTxt.lineSpacing = 12f;

        var closeBtn = CreateInlineButton(box, "Btn_Close", closeLabel, 32);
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
        var dim = CreatePanel(parent, name, new Color(0, 0, 0, 0.85f));
        SetStretch(dim, 0, 0, 0, 0);

        var box = CreatePanel(dim, "Window", new Color(0.11f, 0.13f, 0.16f, 1f));
        SetStretch(box, 60, 220, 60, 220);

        var tTitle = CreateText(box, "Title", title, 38, TextAlignmentOptions.Center);
        tTitle.rectTransform.anchorMin = new Vector2(0, 1);
        tTitle.rectTransform.anchorMax = new Vector2(1, 1);
        tTitle.rectTransform.pivot = new Vector2(0.5f, 1);
        tTitle.rectTransform.sizeDelta = new Vector2(0, 90);
        tTitle.rectTransform.anchoredPosition = new Vector2(0, -20);

        var (sr, content) = CreateScrollView(box, "Scroll_List", 16);
        SetStretch(sr.GetComponent<RectTransform>(), 30, 140, 30, 120);

        var closeBtn = CreateInlineButton(box, "Btn_Close", closeLabel, 32);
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
        var dim = CreatePanel(parent, "Modal_Bag", new Color(0, 0, 0, 0.85f));
        SetStretch(dim, 0, 0, 0, 0);

        var box = CreatePanel(dim, "Window", new Color(0.11f, 0.13f, 0.16f, 1f));
        SetStretch(box, 60, 160, 60, 160);

        var tTitle = CreateText(box, "Title", "소지품 및 수집 흔적", 36, TextAlignmentOptions.Center);
        tTitle.rectTransform.anchorMin = new Vector2(0, 1);
        tTitle.rectTransform.anchorMax = new Vector2(1, 1);
        tTitle.rectTransform.pivot = new Vector2(0.5f, 1);
        tTitle.rectTransform.sizeDelta = new Vector2(0, 80);
        tTitle.rectTransform.anchoredPosition = new Vector2(0, -16);

        var (srItems, itemRoot) = CreateScrollView(box, "Scroll_Items", 14);
        srItems.GetComponent<RectTransform>().anchorMin = new Vector2(0, 0.45f);
        srItems.GetComponent<RectTransform>().anchorMax = new Vector2(1, 1);
        srItems.GetComponent<RectTransform>().offsetMin = new Vector2(30, 10);
        srItems.GetComponent<RectTransform>().offsetMax = new Vector2(-30, -105);

        var (srLogs, logRoot) = CreateScrollView(box, "Scroll_Logs", 10);
        srLogs.GetComponent<RectTransform>().anchorMin = new Vector2(0, 0);
        srLogs.GetComponent<RectTransform>().anchorMax = new Vector2(1, 0.45f);
        srLogs.GetComponent<RectTransform>().offsetMin = new Vector2(30, 135);
        srLogs.GetComponent<RectTransform>().offsetMax = new Vector2(-30, -10);

        var txtLogs = CreateText(logRoot, "Txt_BagLogs", "", 28, TextAlignmentOptions.TopLeft);

        var closeBtn = CreateInlineButton(box, "Btn_Close", "닫기", 32);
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
        var dim = CreatePanel(parent, "Modal_Ending", new Color(0.02f, 0.02f, 0.03f, 0.96f));
        SetStretch(dim, 0, 0, 0, 0);

        var box = CreatePanel(dim, "Window", new Color(0.09f, 0.10f, 0.13f, 1f));
        SetStretch(box, 50, 120, 50, 120);

        var tTitle = CreateText(box, "Txt_EndingTitle", "[ENDING] 제목", 40, TextAlignmentOptions.Center);
        tTitle.rectTransform.anchorMin = new Vector2(0, 1);
        tTitle.rectTransform.anchorMax = new Vector2(1, 1);
        tTitle.rectTransform.pivot = new Vector2(0.5f, 1);
        tTitle.rectTransform.sizeDelta = new Vector2(0, 100);
        tTitle.rectTransform.anchoredPosition = new Vector2(0, -24);

        var (sr, content) = CreateScrollView(box, "Scroll_Ending", 24);
        SetStretch(sr.GetComponent<RectTransform>(), 30, 150, 30, 130);

        var tBody = CreateText(content, "Txt_EndingBody", "", 31, TextAlignmentOptions.TopLeft);
        tBody.lineSpacing = 14f;

        var tFooter = CreateText(content, "Txt_EndingFooter", "", 28, TextAlignmentOptions.TopLeft);
        tFooter.lineSpacing = 12f;

        var restartBtn = CreateInlineButton(box, "Btn_Restart", "다시 시작하기", 34);
        var rbRect = restartBtn.GetComponent<RectTransform>();
        rbRect.anchorMin = new Vector2(0.15f, 0);
        rbRect.anchorMax = new Vector2(0.85f, 0);
        rbRect.pivot = new Vector2(0.5f, 0);
        rbRect.sizeDelta = new Vector2(0, 100);
        rbRect.anchoredPosition = new Vector2(0, 26);

        dim.gameObject.SetActive(false);
        return (dim.gameObject, tTitle, tBody, tFooter, restartBtn);
    }
}
#endif