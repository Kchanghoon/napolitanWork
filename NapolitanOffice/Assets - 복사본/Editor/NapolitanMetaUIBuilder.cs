#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Napolitan.UI;

public static class NapolitanMetaUIBuilder
{
    // 90년대 관공서/사내 그룹웨어 + 오피스 호러 팔레트
    private static readonly Color ColWinBg = new Color(0.08f, 0.10f, 0.13f, 0.92f);
    private static readonly Color ColHeaderBlue = new Color(0.09f, 0.24f, 0.42f, 0.98f);
    private static readonly Color ColCardBg = new Color(0.11f, 0.13f, 0.17f, 0.94f);
    private static readonly Color ColDispatchBg = new Color(0.22f, 0.09f, 0.11f, 0.96f);
    private static readonly Color ColBevelLight = new Color(0.45f, 0.55f, 0.68f, 0.65f);
    private static readonly Color ColBevelDark = new Color(0.02f, 0.03f, 0.04f, 0.90f);
    private static readonly Color ColTextMain = new Color(0.94f, 0.95f, 0.97f, 1.00f);
    private static readonly Color ColTextSub = new Color(0.65f, 0.73f, 0.82f, 1.00f);
    private static readonly Color ColAlertRed = new Color(0.95f, 0.35f, 0.38f, 1.00f);
    private static readonly Color ColTagGreen = new Color(0.30f, 0.80f, 0.58f, 1.00f);
    private static readonly Color ColTagAmber = new Color(0.96f, 0.72f, 0.28f, 1.00f);
    private static readonly Color ColTagBlue = new Color(0.36f, 0.68f, 0.96f, 1.00f);

    [MenuItem("Napolitan/Build Title & Meta UI (Step 5)")]
    public static void BuildMetaUI()
    {
        var canvasGo = GameObject.Find("NapolitanCanvas");
        if (canvasGo == null)
        {
            Debug.LogError("[NapolitanMetaUIBuilder] 먼저 'Napolitan > Build InGame UI (1080x1920)'를 실행하세요.");
            return;
        }

        var safePanel = canvasGo.transform.Find("SafeAreaPanel");
        var inGameCtrl = canvasGo.GetComponent<InGameUIController>();
        var btnPrefab = AssetDatabase.LoadAssetAtPath<Button>("Assets/Prefabs/UI/ActionButtonPrefab.prefab");

        // 기존 배경 이미지 보존
        Sprite savedBgSprite = null;
        var oldTitle = safePanel.Find("TitleRootPanel");
        if (oldTitle != null)
        {
            var oldImg = oldTitle.GetComponent<Image>();
            if (oldImg != null) savedBgSprite = oldImg.sprite;
            Undo.DestroyObjectImmediate(oldTitle.gameObject);
        }

        var titleRoot = CreatePanel(safePanel, "TitleRootPanel", savedBgSprite != null ? Color.white : new Color(0.04f, 0.05f, 0.07f, 1f));
        SetStretch(titleRoot, 0, 0, 0, 0);
        if (savedBgSprite != null)
        {
            var bgImg = titleRoot.GetComponent<Image>();
            bgImg.sprite = savedBgSprite;
            bgImg.preserveAspect = true;
        }

        // 하단부만 살짝 어둡게 눌러주는 비네팅 (중앙 모니터 배경은 선명하게 노출)
        var dimOverlay = CreatePanel(titleRoot, "BgReadabilityTint", new Color(0.02f, 0.03f, 0.05f, 0.25f));
        SetStretch(dimOverlay, 0, 0, 0, 0);
        dimOverlay.GetComponent<Image>().raycastTarget = false;

        // ── 1) 최상단 사내 그룹웨어 상태바 ──
        var sysBar = CreatePanel(titleRoot, "IntranetTopBar", ColHeaderBlue);
        sysBar.anchorMin = new Vector2(0, 1); sysBar.anchorMax = new Vector2(1, 1);
        sysBar.pivot = new Vector2(0.5f, 1); sysBar.sizeDelta = new Vector2(0, 72);
        AddBevel(sysBar.gameObject);

        var sysTxt = CreateText(sysBar, "Txt_SysStatus", "  ■ (주)나폴리탄 특수환경관리공단  |  현장대응 3팀 (연차: 0일)", 23, TextAlignmentOptions.Left);
        SetStretch(sysTxt.rectTransform, 20, 4, 20, 4);

        // ── 2) 상단 타이틀 윈도우 카드 (컴팩트하게 줄여 배경 모니터 시야 확보) ──
        var headerCard = CreatePanel(titleRoot, "CompanyHeaderCard", ColWinBg);
        headerCard.anchorMin = new Vector2(0.06f, 1); headerCard.anchorMax = new Vector2(0.94f, 1);
        headerCard.pivot = new Vector2(0.5f, 1); headerCard.sizeDelta = new Vector2(0, 240);
        headerCard.anchoredPosition = new Vector2(0, -104);
        AddBevel(headerCard.gameObject);

        var badgeTag = CreateText(headerCard, "Txt_BadgeTag", "● 근태 시스템 접속됨  |  야간 외근 배차 대기 중", 23, TextAlignmentOptions.Left);
        badgeTag.color = ColTagGreen;
        badgeTag.rectTransform.anchorMin = new Vector2(0, 1); badgeTag.rectTransform.anchorMax = new Vector2(1, 1);
        badgeTag.rectTransform.pivot = new Vector2(0.5f, 1); badgeTag.rectTransform.sizeDelta = new Vector2(0, 44);
        badgeTag.rectTransform.anchoredPosition = new Vector2(32, -20);

        var logo = CreateText(headerCard, "Txt_MainLogo", "특수현장 외근일지", 60, TextAlignmentOptions.Left);
        logo.fontStyle = FontStyles.Bold;
        logo.rectTransform.anchorMin = new Vector2(0, 1); logo.rectTransform.anchorMax = new Vector2(1, 1);
        logo.rectTransform.pivot = new Vector2(0.5f, 1); logo.rectTransform.sizeDelta = new Vector2(0, 86);
        logo.rectTransform.anchoredPosition = new Vector2(32, -68);

        var sub = CreateText(headerCard, "Txt_SubLogo", "※ 안전수칙 미준수 시 산재 처리 및 야간수당 지급이 제한됩니다.", 23, TextAlignmentOptions.Left);
        sub.color = ColAlertRed;
        sub.rectTransform.anchorMin = new Vector2(0, 1); sub.rectTransform.anchorMax = new Vector2(1, 1);
        sub.rectTransform.pivot = new Vector2(0.5f, 1); sub.rectTransform.sizeDelta = new Vector2(0, 56);
        sub.rectTransform.anchoredPosition = new Vector2(32, -162);

        // ── 3) 하단 업무 단말기 도크 (메인 배차 카드 1개 + 2x2 그리드 버튼 4개) ──
        var dockArea = CreatePanel(titleRoot, "OfficeActionDock", Color.clear);
        dockArea.anchorMin = new Vector2(0.06f, 0.06f);
        dockArea.anchorMax = new Vector2(0.94f, 0.43f);
        dockArea.offsetMin = Vector2.zero;
        dockArea.offsetMax = Vector2.zero;

        // [메인 Hero 버튼] 금일 야간 외근지 선택 (상단 전체 폭, 2줄 구성 + [NEW] 배지)
        var btnNew = CreateHeroDispatchBtn(dockArea);
        var newRt = btnNew.GetComponent<RectTransform>();
        newRt.anchorMin = new Vector2(0, 0.64f);
        newRt.anchorMax = new Vector2(1, 1.0f);
        newRt.offsetMin = Vector2.zero;
        newRt.offsetMax = Vector2.zero;

        // [하단 2x2 그리드 컨테이너] 나머지 4개 메뉴를 2열 카드 타일로 배치
        var gridBox = CreatePanel(dockArea, "SubMenuGrid", Color.clear);
        gridBox.anchorMin = new Vector2(0, 0);
        gridBox.anchorMax = new Vector2(1, 0.60f);
        gridBox.offsetMin = Vector2.zero;
        gridBox.offsetMax = Vector2.zero;

        var glg = gridBox.gameObject.AddComponent<GridLayoutGroup>();
        glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        glg.constraintCount = 2;
        glg.spacing = new Vector2(18, 18);
        glg.cellSize = new Vector2(466, 195);

        // 1) 이어하기 타일
        var (btnCont, txtCont) = CreateTileCardBtn(gridBox, "Btn_Continue",
            "DOC-01 // 임시저장", "외근 일지 이어쓰기", ColTagGreen);

        // 2) 엔딩 도감 타일
        var (btnDex, _) = CreateTileCardBtn(gridBox, "Btn_Dex",
            "HR-LOG // 인사기록", "사건사고 기록부", ColTagAmber);

        // 3) 이전 결과 요약 타일
        var (btnLast, _) = CreateTileCardBtn(gridBox, "Btn_LastRun",
            "RPT-99 // 결재서류", "직전 외근 보고서", ColAlertRed);

        // 4) 환경설정 타일
        var (btnSet, _) = CreateTileCardBtn(gridBox, "Btn_Settings",
            "SYS-CFG // 단말설정", "출력 및 화면 설정", ColTagBlue);

        // ── 4) 메타 모달 4종 ──
        var (mTheme, themeRoot, bCloseTheme) = CreateScrollModal(titleRoot, "Modal_ThemeSelect", "금일 야간 외근 배차 목록", "창 닫기");
        var (mDex, dexProg, dexBody, bCloseDex) = CreateDexModal(titleRoot);
        var (mLast, lastBody, bCloseLast) = CreateSimpleTextModal(titleRoot, "Modal_LastRun", "직전 외근 결과 보고서", "결재 확인");
        var (mSet, slSpeed, tgColor, bReset, bCloseSet) = CreateSettingsModal(titleRoot);

        // ── 5) MetaUIController 바인딩 ──
        var metaCtrl = canvasGo.GetComponent<MetaUIController>();
        if (metaCtrl == null) metaCtrl = canvasGo.AddComponent<MetaUIController>();

        var so = new SerializedObject(metaCtrl);
        so.FindProperty("titleRootPanel").objectReferenceValue = titleRoot.gameObject;
        so.FindProperty("inGameUI").objectReferenceValue = inGameCtrl;
        so.FindProperty("btnContinueRun").objectReferenceValue = btnCont;
        so.FindProperty("txtContinueInfo").objectReferenceValue = txtCont;
        so.FindProperty("btnOpenThemeSelect").objectReferenceValue = btnNew;
        so.FindProperty("btnOpenDex").objectReferenceValue = btnDex;
        so.FindProperty("btnOpenLastRun").objectReferenceValue = btnLast;
        so.FindProperty("btnOpenSettings").objectReferenceValue = btnSet;

        so.FindProperty("modalThemeSelect").objectReferenceValue = mTheme;
        so.FindProperty("themeListRoot").objectReferenceValue = themeRoot;
        so.FindProperty("themeCardPrefab").objectReferenceValue = btnPrefab;
        so.FindProperty("btnCloseThemeSelect").objectReferenceValue = bCloseTheme;

        so.FindProperty("modalDex").objectReferenceValue = mDex;
        so.FindProperty("txtDexProgress").objectReferenceValue = dexProg;
        so.FindProperty("txtDexBody").objectReferenceValue = dexBody;
        so.FindProperty("btnCloseDex").objectReferenceValue = bCloseDex;

        so.FindProperty("modalLastRun").objectReferenceValue = mLast;
        so.FindProperty("txtLastRunBody").objectReferenceValue = lastBody;
        so.FindProperty("btnCloseLastRun").objectReferenceValue = bCloseLast;

        so.FindProperty("modalSettings").objectReferenceValue = mSet;
        so.FindProperty("sliderSpeed").objectReferenceValue = slSpeed;
        so.FindProperty("toggleColorblind").objectReferenceValue = tgColor;
        so.FindProperty("btnResetSave").objectReferenceValue = bReset;
        so.FindProperty("btnCloseSettings").objectReferenceValue = bCloseSet;
        so.ApplyModifiedPropertiesWithoutUndo();

        Debug.Log("<color=#4ADE80>[NapolitanMetaUIBuilder] 입체 베벨 + 배차 카드 + 2x2 사내 단말기 타일 버튼 개편 완료!</color>");
    }

    // ─── 커스텀 오피스 버튼 빌더 ───
    private static Button CreateHeroDispatchBtn(Transform parent)
    {
        var go = new GameObject("Btn_NewRun", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        go.GetComponent<Image>().color = ColDispatchBg;
        AddBevel(go);

        // 좌측 강조 스트라이프 바
        var strip = CreatePanel(go.transform, "AccentStrip", ColAlertRed);
        strip.anchorMin = new Vector2(0, 0); strip.anchorMax = new Vector2(0, 1);
        strip.pivot = new Vector2(0, 0.5f); strip.sizeDelta = new Vector2(14, 0);

        // 우측 [긴급배차] 배지 박스
        var badge = CreatePanel(go.transform, "UrgentBadge", ColAlertRed);
        badge.anchorMin = new Vector2(1, 0.5f); badge.anchorMax = new Vector2(1, 0.5f);
        badge.pivot = new Vector2(1, 0.5f); badge.sizeDelta = new Vector2(160, 54);
        badge.anchoredPosition = new Vector2(-28, 0);
        var bTxt = CreateText(badge, "Txt_Badge", "출근 / 배차 ▸", 24, TextAlignmentOptions.Center);
        bTxt.fontStyle = FontStyles.Bold;
        bTxt.raycastTarget = false;
        SetStretch(bTxt.rectTransform, 4, 4, 4, 4);

        // 상단 소제목
        var sub = CreateText(go.transform, "SubLabel", "[DISPATCH-00] 현장대응 3팀 야간 당직 할당 (야간수당 1.5배)", 23, TextAlignmentOptions.Left);
        sub.color = ColTagAmber;
        sub.raycastTarget = false;
        sub.rectTransform.anchorMin = new Vector2(0, 1); sub.rectTransform.anchorMax = new Vector2(1, 1);
        sub.rectTransform.pivot = new Vector2(0.5f, 1); sub.rectTransform.sizeDelta = new Vector2(0, 42);
        sub.rectTransform.anchoredPosition = new Vector2(36, -24);

        // 하단 메인 타이틀
        var main = CreateText(go.transform, "MainLabel", "금일 야간 외근지 선택", 38, TextAlignmentOptions.Left);
        main.fontStyle = FontStyles.Bold;
        main.raycastTarget = false;
        main.rectTransform.anchorMin = new Vector2(0, 0); main.rectTransform.anchorMax = new Vector2(1, 0);
        main.rectTransform.pivot = new Vector2(0.5f, 0); main.rectTransform.sizeDelta = new Vector2(0, 64);
        main.rectTransform.anchoredPosition = new Vector2(36, 22);

        return go.GetComponent<Button>();
    }

    private static (Button, TMP_Text) CreateTileCardBtn(Transform parent, string name, string codeTag, string title, Color accentColor)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        go.GetComponent<Image>().color = ColCardBg;
        AddBevel(go);

        // 상단 컬러 인덱스 탭 바
        var topStrip = CreatePanel(go.transform, "TopColorTab", accentColor);
        topStrip.anchorMin = new Vector2(0, 1); topStrip.anchorMax = new Vector2(1, 1);
        topStrip.pivot = new Vector2(0.5f, 1); topStrip.sizeDelta = new Vector2(0, 8);

        // 좌측 상단 문서 코드
        var codeTxt = CreateText(go.transform, "CodeTag", codeTag, 21, TextAlignmentOptions.Left);
        codeTxt.color = accentColor;
        codeTxt.raycastTarget = false;
        codeTxt.rectTransform.anchorMin = new Vector2(0, 1); codeTxt.rectTransform.anchorMax = new Vector2(1, 1);
        codeTxt.rectTransform.pivot = new Vector2(0.5f, 1); codeTxt.rectTransform.sizeDelta = new Vector2(0, 40);
        codeTxt.rectTransform.anchoredPosition = new Vector2(24, -22);

        // 중앙 메인 기능명 (MetaUIController가 이어하기 문구를 갱신하는 타겟)
        var mainTxt = CreateText(go.transform, "Label", title, 28, TextAlignmentOptions.Left);
        mainTxt.fontStyle = FontStyles.Bold;
        mainTxt.raycastTarget = false;
        SetStretch(mainTxt.rectTransform, 24, 24, 24, 66);

        return (go.GetComponent<Button>(), mainTxt);
    }

    // ─── 공통 헬퍼 ───
    private static RectTransform CreatePanel(Transform p, string n, Color c)
    {
        var go = new GameObject(n, typeof(RectTransform));
        go.transform.SetParent(p, false);
        if (c.a > 0f) go.AddComponent<Image>().color = c;
        return go.GetComponent<RectTransform>();
    }

    private static void SetStretch(RectTransform rt, float l, float b, float r, float t)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t);
    }

    // 90년대 Windows 스타일 입체 베벨 테두리 (밝은 외곽선 + 어두운 그림자)
    private static void AddBevel(GameObject go)
    {
        var o = go.AddComponent<Outline>();
        o.effectColor = ColBevelLight;
        o.effectDistance = new Vector2(1.5f, -1.5f);

        var s = go.AddComponent<Shadow>();
        s.effectColor = ColBevelDark;
        s.effectDistance = new Vector2(4f, -5f);
    }

    private static TMP_Text CreateText(Transform p, string n, string txt, float sz, TextAlignmentOptions al)
    {
        var go = new GameObject(n, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(p, false);
        var tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = txt; tmp.fontSize = sz; tmp.alignment = al;
        tmp.color = ColTextMain; tmp.textWrappingMode = TextWrappingModes.Normal;
        return tmp;
    }

    private static Button CreateModalBtn(Transform p, string n, string label, Color bg)
    {
        var go = new GameObject(n, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(p, false);
        go.GetComponent<Image>().color = bg;
        AddBevel(go);

        var t = CreateText(go.transform, "Label", label, 30, TextAlignmentOptions.Center);
        t.raycastTarget = false;
        SetStretch(t.rectTransform, 16, 8, 16, 8);
        return go.GetComponent<Button>();
    }

    private static (GameObject, RectTransform, Button) CreateScrollModal(Transform p, string n, string title, string closeTxt)
    {
        var dim = CreatePanel(p, n, new Color(0, 0, 0, 0.88f)); SetStretch(dim, 0, 0, 0, 0);
        var box = CreatePanel(dim, "Win", new Color(0.07f, 0.09f, 0.12f, 0.98f)); SetStretch(box, 50, 190, 50, 190);
        AddBevel(box.gameObject);

        var header = CreatePanel(box, "WinHeader", ColHeaderBlue);
        header.anchorMin = new Vector2(0, 1); header.anchorMax = new Vector2(1, 1);
        header.pivot = new Vector2(0.5f, 1); header.sizeDelta = new Vector2(0, 96);
        header.anchoredPosition = Vector2.zero;

        var tt = CreateText(header, "Title", title, 34, TextAlignmentOptions.Left);
        tt.fontStyle = FontStyles.Bold;
        SetStretch(tt.rectTransform, 32, 8, 32, 8);

        var sv = new GameObject("Scroll", typeof(RectTransform), typeof(ScrollRect));
        sv.transform.SetParent(box, false);
        SetStretch(sv.GetComponent<RectTransform>(), 24, 130, 24, 116);
        var vp = CreatePanel(sv.transform, "Viewport", Color.clear); SetStretch(vp, 0, 0, 0, 0);
        vp.gameObject.AddComponent<RectMask2D>();
        var ct = CreatePanel(vp, "Content", Color.clear);
        ct.anchorMin = new Vector2(0, 1); ct.anchorMax = new Vector2(1, 1); ct.pivot = new Vector2(0.5f, 1);
        var vlg = ct.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 18; vlg.childControlWidth = true; vlg.childControlHeight = true; vlg.childForceExpandWidth = true;
        ct.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var sr = sv.GetComponent<ScrollRect>(); sr.viewport = vp; sr.content = ct; sr.horizontal = false;

        var cb = CreateModalBtn(box, "Btn_Close", closeTxt, new Color(0.14f, 0.18f, 0.24f, 1f));
        var cbr = cb.GetComponent<RectTransform>();
        cbr.anchorMin = new Vector2(0.2f, 0); cbr.anchorMax = new Vector2(0.8f, 0); cbr.pivot = new Vector2(0.5f, 0);
        cbr.sizeDelta = new Vector2(0, 90); cbr.anchoredPosition = new Vector2(0, 22);
        dim.gameObject.SetActive(false);
        return (dim.gameObject, ct, cb);
    }

    private static (GameObject, TMP_Text, TMP_Text, Button) CreateDexModal(Transform p)
    {
        var (dim, ct, cb) = CreateScrollModal(p, "Modal_Dex", "인사과 사건사고 기록부 (도감)", "기록부 닫기");
        var prog = CreateText(ct, "Txt_Progress", "기록 열람률 0 / 0", 30, TextAlignmentOptions.Center);
        prog.color = new Color(0.98f, 0.85f, 0.45f, 1f);
        prog.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var body = CreateText(ct, "Txt_Body", "", 28, TextAlignmentOptions.TopLeft);
        body.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        return (dim, prog, body, cb);
    }

    private static (GameObject, TMP_Text, Button) CreateSimpleTextModal(Transform p, string n, string title, string closeTxt)
    {
        var (dim, ct, cb) = CreateScrollModal(p, n, title, closeTxt);
        var body = CreateText(ct, "Txt_Body", "", 30, TextAlignmentOptions.TopLeft);
        body.lineSpacing = 14f;
        body.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        return (dim, body, cb);
    }

    private static (GameObject, Slider, Toggle, Button, Button) CreateSettingsModal(Transform p)
    {
        var (dim, ct, cb) = CreateScrollModal(p, "Modal_Settings", "업무 단말기 환경설정", "설정 저장");
        CreateText(ct, "Lbl_Spd", "보고서 출력 지연 시간 (왼쪽: 빠름 / 오른쪽: 느림)", 28, TextAlignmentOptions.Left)
            .gameObject.AddComponent<LayoutElement>().preferredHeight = 45;

        var slGo = new GameObject("Slider_Speed", typeof(RectTransform), typeof(Image), typeof(Slider), typeof(LayoutElement));
        slGo.transform.SetParent(ct, false);
        slGo.GetComponent<Image>().color = new Color(0.2f, 0.22f, 0.26f, 1f);
        slGo.GetComponent<LayoutElement>().preferredHeight = 50;
        var sl = slGo.GetComponent<Slider>(); sl.minValue = 0.005f; sl.maxValue = 0.04f; sl.value = 0.02f;

        var tgGo = new GameObject("Toggle_Colorblind", typeof(RectTransform), typeof(Image), typeof(Toggle), typeof(LayoutElement));
        tgGo.transform.SetParent(ct, false);
        tgGo.GetComponent<Image>().color = new Color(0.16f, 0.18f, 0.22f, 1f);
        tgGo.GetComponent<LayoutElement>().preferredHeight = 80;
        var tg = tgGo.GetComponent<Toggle>();
        var tgTxt = CreateText(tgGo.transform, "Label", "  [체크] 색약 접근성 모드 (고대비 강조색)", 28, TextAlignmentOptions.Left);
        SetStretch(tgTxt.rectTransform, 16, 8, 16, 8);

        var resetBtn = CreateModalBtn(ct, "Btn_Reset", "모든 근무 기록 및 도감 초기화", new Color(0.35f, 0.10f, 0.12f, 1f));
        resetBtn.gameObject.AddComponent<LayoutElement>().preferredHeight = 85;

        return (dim, sl, tg, resetBtn, cb);
    }
}
#endif