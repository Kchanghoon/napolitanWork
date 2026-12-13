#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Napolitan.UI;

public static class NapolitanMetaUIBuilder
{
    private static readonly Color ColWinBg       = new Color(0.06f, 0.08f, 0.12f, 0.96f);
    private static readonly Color ColCardBg      = new Color(0.10f, 0.14f, 0.19f, 0.94f);
    private static readonly Color ColDispatchBg  = new Color(0.28f, 0.09f, 0.12f, 0.96f);
    private static readonly Color ColBevelLight  = new Color(0.42f, 0.54f, 0.68f, 0.65f);
    private static readonly Color ColBevelDark   = new Color(0.02f, 0.03f, 0.04f, 0.90f);
    private static readonly Color ColTextMain    = new Color(0.95f, 0.96f, 0.98f, 1.00f);
    private static readonly Color ColTextMuted   = new Color(0.68f, 0.76f, 0.84f, 1.00f);
    private static readonly Color ColAlertRed    = new Color(0.94f, 0.34f, 0.38f, 1.00f);
    private static readonly Color ColTagGreen    = new Color(0.32f, 0.84f, 0.60f, 1.00f);
    private static readonly Color ColTagAmber    = new Color(0.96f, 0.74f, 0.28f, 1.00f);
    private static readonly Color ColTagBlue     = new Color(0.34f, 0.72f, 0.98f, 1.00f);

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

        var oldTitle = safePanel.Find("TitleRootPanel");
        if (oldTitle != null) Undo.DestroyObjectImmediate(oldTitle.gameObject);

        // 1) 풀블리드 배경: 사진 2 스타일의 우천 심야 공단 본사 배경 우선 로드
        Sprite bgSprite = Resources.Load<Sprite>("UI/bg_title_office");
        if (bgSprite == null)
        {
            string preservedPath = SessionState.GetString("Napolitan_PreservedTitleBgPath", "");
            if (!string.IsNullOrEmpty(preservedPath))
                bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>(preservedPath);
        }

        var titleRoot = CreatePanel(safePanel, "TitleRootPanel", bgSprite != null ? Color.white : new Color(0.04f, 0.05f, 0.08f, 1f));
        SetStretch(titleRoot, 0, 0, 0, 0);
        if (bgSprite != null)
        {
            var bgImg = titleRoot.GetComponent<Image>();
            bgImg.sprite = bgSprite;
            bgImg.preserveAspect = false;
        }

        // 상단/하단만 부드럽게 눌러 배경 본사 건물을 시원하게 살려주는 그라데이션 오버레이
        var vigSpr = Resources.Load<Sprite>("UI/overlay_title_vignette");
        var dimOverlay = CreatePanel(titleRoot, "BgReadabilityTint", vigSpr != null ? Color.white : new Color(0.02f, 0.03f, 0.05f, 0.35f));
        SetStretch(dimOverlay, 0, 0, 0, 0);
        if (vigSpr != null) dimOverlay.GetComponent<Image>().sprite = vigSpr;
        dimOverlay.GetComponent<Image>().raycastTarget = false;

        // ── 2) 상단 클린 코퍼레이트 브랜드 헤더 (불투명 네모 박스 제거 — 사진 2 스타일) ──
        var brandHeader = CreatePanel(titleRoot, "CorporateBrandHeader", Color.clear);
        brandHeader.anchorMin = new Vector2(0, 1); brandHeader.anchorMax = new Vector2(1, 1);
        brandHeader.pivot = new Vector2(0.5f, 1); brandHeader.sizeDelta = new Vector2(0, 210);
        brandHeader.anchoredPosition = new Vector2(0, -34);

        // 좌측 [N] 공단 엠블럼 배지
        var emblem = CreatePanel(brandHeader, "CorpEmblem", new Color(0.08f, 0.13f, 0.20f, 0.88f));
        emblem.anchorMin = new Vector2(0, 1); emblem.anchorMax = new Vector2(0, 1);
        emblem.pivot = new Vector2(0, 1); emblem.sizeDelta = new Vector2(96, 96);
        emblem.anchoredPosition = new Vector2(46, -16);
        AddOutline(emblem.gameObject, new Color(0.75f, 0.85f, 0.96f, 0.85f));
        var embTxt = CreateText(emblem, "Txt_N", "N", 56, TextAlignmentOptions.Center);
        embTxt.fontStyle = FontStyles.Bold;
        SetStretch(embTxt.rectTransform, 0, 0, 0, 0);

        // 공단명 & 영문 서브타이틀
        var corpName = CreateText(brandHeader, "Txt_CorpName", "(주)나폴리탄\n특수환경관리공단", 36, TextAlignmentOptions.Left);
        corpName.fontStyle = FontStyles.Bold;
        corpName.lineSpacing = -4f;
        corpName.rectTransform.anchorMin = new Vector2(0, 1); corpName.rectTransform.anchorMax = new Vector2(0.75f, 1);
        corpName.rectTransform.pivot = new Vector2(0, 1);
        corpName.rectTransform.offsetMin = new Vector2(160, -112);
        corpName.rectTransform.offsetMax = new Vector2(-10, -14);

        var corpEng = CreateText(brandHeader, "Txt_CorpEng", "NAPOLITAN SPECIAL ENVIRONMENT MANAGEMENT CORP.", 15, TextAlignmentOptions.Left);
        corpEng.color = ColTextMuted;
        corpEng.characterSpacing = 1.5f;
        corpEng.rectTransform.anchorMin = new Vector2(0, 1); corpEng.rectTransform.anchorMax = new Vector2(1, 1);
        corpEng.rectTransform.pivot = new Vector2(0, 1);
        corpEng.rectTransform.offsetMin = new Vector2(48, -148);
        corpEng.rectTransform.offsetMax = new Vector2(-48, -120);

        // 우상단 감성 태그라인
        var motto = CreateText(brandHeader, "Txt_Motto", "오늘도, 무사히.", 26, TextAlignmentOptions.Right);
        motto.color = new Color(0.84f, 0.90f, 0.96f, 0.92f);
        motto.rectTransform.anchorMin = new Vector2(0.55f, 1); motto.rectTransform.anchorMax = new Vector2(1, 1);
        motto.rectTransform.pivot = new Vector2(1, 1);
        motto.rectTransform.offsetMin = new Vector2(0, -64);
        motto.rectTransform.offsetMax = new Vector2(-46, -22);

        // ── 3) 하단 통합 다크 글래스 업무 콘솔 (y: 0.04 ~ 0.54, 중앙 본사 건물 완전 노출) ──
        var console = CreatePanel(titleRoot, "TitleConsolePanel", new Color(0.05f, 0.08f, 0.12f, 0.88f));
        ApplyNineSlice(console.gameObject, "UI/panel_glass_dark");
        console.anchorMin = new Vector2(0.05f, 0.045f);
        console.anchorMax = new Vector2(0.95f, 0.545f);
        console.offsetMin = Vector2.zero; console.offsetMax = Vector2.zero;

        // 콘솔 헤더: 타이틀 + 상태 문구
        var mainTitle = CreateText(console, "Txt_MainLogo", "특수현장 외근일지", 50, TextAlignmentOptions.Center);
        mainTitle.fontStyle = FontStyles.Bold;
        mainTitle.rectTransform.anchorMin = new Vector2(0, 1); mainTitle.rectTransform.anchorMax = new Vector2(1, 1);
        mainTitle.rectTransform.pivot = new Vector2(0.5f, 1);
        mainTitle.rectTransform.offsetMin = new Vector2(28, -88);
        mainTitle.rectTransform.offsetMax = new Vector2(-28, -22);

        var subTitle = CreateText(console, "Txt_SubLogo", "긴급배차가 도착했습니다. 안전수칙 미준수 시 산재 처리가 제한됩니다.", 21, TextAlignmentOptions.Center);
        subTitle.color = ColTextMuted;
        subTitle.rectTransform.anchorMin = new Vector2(0, 1); subTitle.rectTransform.anchorMax = new Vector2(1, 1);
        subTitle.rectTransform.pivot = new Vector2(0.5f, 1);
        subTitle.rectTransform.offsetMin = new Vector2(28, -124);
        subTitle.rectTransform.offsetMax = new Vector2(-28, -90);

        // 콘솔 내부 슬림 사원증/수당 스트립 (OfficeUpgradeUIController가 바인딩)
        var careerStrip = CreatePanel(console, "CareerStatusBar", new Color(0.04f, 0.07f, 0.11f, 0.92f));
        careerStrip.anchorMin = new Vector2(0, 1); careerStrip.anchorMax = new Vector2(1, 1);
        careerStrip.pivot = new Vector2(0.5f, 1);
        careerStrip.offsetMin = new Vector2(28, -184);
        careerStrip.offsetMax = new Vector2(-28, -134);
        AddOutline(careerStrip.gameObject, new Color(0.28f, 0.38f, 0.50f, 0.65f));
        var txtCareer = CreateText(careerStrip, "Txt_Career", "직급 수습 인턴 (EXP 0)  |  수당 ₩15,000  |  증거 0건", 22, TextAlignmentOptions.Center);
        SetStretch(txtCareer.rectTransform, 14, 4, 14, 4);

        // [Hero 버튼] 긴급배차: 금일 야간 외근지 선택
        var btnNew = CreateHeroDispatchBtn(console);
        var newRt = btnNew.GetComponent<RectTransform>();
        newRt.anchorMin = new Vector2(0, 1); newRt.anchorMax = new Vector2(1, 1);
        newRt.pivot = new Vector2(0.5f, 1);
        newRt.offsetMin = new Vector2(28, -328);
        newRt.offsetMax = new Vector2(-28, -200);

        // [슬림 이어쓰기 버튼]
        var (btnCont, txtCont) = CreateSlimContinueBtn(console);
        var contRt = btnCont.GetComponent<RectTransform>();
        contRt.anchorMin = new Vector2(0, 1); contRt.anchorMax = new Vector2(1, 1);
        contRt.pivot = new Vector2(0.5f, 1);
        contRt.offsetMin = new Vector2(28, -422);
        contRt.offsetMax = new Vector2(-28, -342);

        // [2x2 정돈된 사내 유틸리티 그리드: 사건사고 기록부 / 직전 보고서 / 사내 매점 / 사내 공지]
        var gridBox = CreatePanel(console, "SubMenuGrid", Color.clear);
        gridBox.anchorMin = new Vector2(0, 0); gridBox.anchorMax = new Vector2(1, 1);
        gridBox.offsetMin = new Vector2(28, 128);
        gridBox.offsetMax = new Vector2(-28, -438);

        var glg = gridBox.gameObject.AddComponent<GridLayoutGroup>();
        glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        glg.constraintCount = 2;
        glg.spacing = new Vector2(18, 18);
        glg.cellSize = new Vector2(449, 178);

        var (btnDex, _)    = CreateTileCardBtn(gridBox, "Btn_Dex",     "HR-LOG // 인사기록",   "사건사고 기록부", ColTagAmber);
        var (btnLast, _)   = CreateTileCardBtn(gridBox, "Btn_LastRun", "RPT-99 // 결재서류",   "직전 외근 보고서", ColAlertRed);
        var (btnShop, _)   = CreateTileCardBtn(gridBox, "Btn_Shop",    "SUP-01 // 사내매점",   "외근 보급품 구매", ColTagGreen);
        var (btnNotice, _) = CreateTileCardBtn(gridBox, "Btn_Notice",  "INT-02 // 공지사항",   "사내 공지 & 발령", ColTagBlue);

        // [하단 환경설정 슬림바]
        var btnSet = CreateModalBtn(console, "Btn_Settings", "SYS-CFG  |  단말기 환경설정 (출력 속도 · 글자 크기 · 접근성)", new Color(0.11f, 0.15f, 0.21f, 0.96f));
        var setRt = btnSet.GetComponent<RectTransform>();
        setRt.anchorMin = new Vector2(0, 0); setRt.anchorMax = new Vector2(1, 0);
        setRt.pivot = new Vector2(0.5f, 0);
        setRt.offsetMin = new Vector2(28, 30);
        setRt.offsetMax = new Vector2(-28, 110);

        // 최하단 저작권/버전 라인
        var verTxt = CreateText(titleRoot, "Txt_FooterVer", "Ver. 1.2.0 (Patch 02)   —   나폴리탄, 그 이름 아래, 또 다른 현장이 시작됩니다", 18, TextAlignmentOptions.Center);
        verTxt.color = new Color(0.60f, 0.68f, 0.78f, 0.85f);
        verTxt.rectTransform.anchorMin = new Vector2(0, 0); verTxt.rectTransform.anchorMax = new Vector2(1, 0);
        verTxt.rectTransform.pivot = new Vector2(0.5f, 0);
        verTxt.rectTransform.offsetMin = new Vector2(24, 18);
        verTxt.rectTransform.offsetMax = new Vector2(-24, 54);

        // ── 4) 메타 모달 4종 (정렬·잘림 완전 해결 + ModalScrollFixer 부착) ──
        var (mTheme, themeRoot, bCloseTheme) = CreateScrollModal(titleRoot, "Modal_ThemeSelect", "DISPATCH // FIELD ASSIGNMENT", "금일 야간 외근 배차 목록", "창 닫기", ColAlertRed);
        var (mDex, dexProg, dexBody, bCloseDex) = CreateDexModal(titleRoot);
        var (mLast, lastBody, bCloseLast) = CreateSimpleTextModal(titleRoot, "Modal_LastRun", "REPORT // PREVIOUS SHIFT", "직전 외근 결과 보고서", "결재 확인", ColTagAmber);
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

        Debug.Log("<color=#4ADE80>[NapolitanMetaUIBuilder] Patch 02 타이틀 전면 개편(사진 2 톤) + 모달 잘림/정렬 수정 완료!</color>");
    }

    private static void ApplyNineSlice(GameObject go, string resourcePath)
    {
        var spr = Resources.Load<Sprite>(resourcePath);
        if (spr == null) return;
        var img = go.GetComponent<Image>();
        if (img == null) return;
        img.sprite = spr;
        img.type = Image.Type.Sliced;
        img.color = Color.white;
    }

    private static Button CreateHeroDispatchBtn(Transform parent)
    {
        var go = new GameObject("Btn_NewRun", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        go.GetComponent<Image>().color = ColDispatchBg;
        ApplyNineSlice(go, "UI/btn_metal_alert");
        AddBevel(go);

        var strip = CreatePanel(go.transform, "AccentStrip", ColAlertRed);
        strip.anchorMin = new Vector2(0, 0); strip.anchorMax = new Vector2(0, 1);
        strip.pivot = new Vector2(0, 0.5f); strip.sizeDelta = new Vector2(10, 0);

        var badge = CreatePanel(go.transform, "UrgentBadge", new Color(0.76f, 0.18f, 0.22f, 0.96f));
        badge.anchorMin = new Vector2(1, 0.5f); badge.anchorMax = new Vector2(1, 0.5f);
        badge.pivot = new Vector2(1, 0.5f); badge.sizeDelta = new Vector2(168, 56);
        badge.anchoredPosition = new Vector2(-24, 0);
        var bTxt = CreateText(badge, "Txt_Badge", "배차 확정 ▸", 24, TextAlignmentOptions.Center);
        bTxt.fontStyle = FontStyles.Bold; bTxt.raycastTarget = false;
        SetStretch(bTxt.rectTransform, 6, 4, 6, 4);

        var sub = CreateText(go.transform, "SubLabel", "▲ 긴급배차  |  현장대응 3팀 야간 당직 (수당 1.5배)", 21, TextAlignmentOptions.Left);
        sub.color = ColTagAmber; sub.raycastTarget = false;
        sub.rectTransform.anchorMin = new Vector2(0, 1); sub.rectTransform.anchorMax = new Vector2(1, 1);
        sub.rectTransform.pivot = new Vector2(0.5f, 1);
        sub.rectTransform.offsetMin = new Vector2(30, -56);
        sub.rectTransform.offsetMax = new Vector2(-204, -18);

        var main = CreateText(go.transform, "MainLabel", "금일 야간 외근지 선택", 35, TextAlignmentOptions.Left);
        main.fontStyle = FontStyles.Bold; main.raycastTarget = false;
        main.rectTransform.anchorMin = new Vector2(0, 0); main.rectTransform.anchorMax = new Vector2(1, 0);
        main.rectTransform.pivot = new Vector2(0.5f, 0);
        main.rectTransform.offsetMin = new Vector2(30, 18);
        main.rectTransform.offsetMax = new Vector2(-204, 72);

        return go.GetComponent<Button>();
    }

    private static (Button, TMP_Text) CreateSlimContinueBtn(Transform parent)
    {
        var go = new GameObject("Btn_Continue", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        go.GetComponent<Image>().color = ColCardBg;
        ApplyNineSlice(go, "UI/btn_metal_dark");
        AddBevel(go);

        var strip = CreatePanel(go.transform, "AccentStrip", ColTagGreen);
        strip.anchorMin = new Vector2(0, 0); strip.anchorMax = new Vector2(0, 1);
        strip.pivot = new Vector2(0, 0.5f); strip.sizeDelta = new Vector2(8, 0);

        var txt = CreateText(go.transform, "Label", "▸ [임시저장] 작성 중인 외근 일지 이어쓰기", 26, TextAlignmentOptions.Left);
        txt.fontStyle = FontStyles.Bold; txt.raycastTarget = false;
        SetStretch(txt.rectTransform, 28, 8, 24, 8);

        return (go.GetComponent<Button>(), txt);
    }

    private static (Button, TMP_Text) CreateTileCardBtn(Transform parent, string name, string codeTag, string title, Color accentColor)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        go.GetComponent<Image>().color = ColCardBg;
        ApplyNineSlice(go, "UI/btn_metal_dark");
        AddBevel(go);

        var topStrip = CreatePanel(go.transform, "TopColorTab", accentColor);
        topStrip.anchorMin = new Vector2(0, 1); topStrip.anchorMax = new Vector2(1, 1);
        topStrip.pivot = new Vector2(0.5f, 1); topStrip.sizeDelta = new Vector2(0, 6);

        var codeTxt = CreateText(go.transform, "CodeTag", codeTag, 20, TextAlignmentOptions.Left);
        codeTxt.color = accentColor; codeTxt.raycastTarget = false;
        codeTxt.rectTransform.anchorMin = new Vector2(0, 1); codeTxt.rectTransform.anchorMax = new Vector2(1, 1);
        codeTxt.rectTransform.pivot = new Vector2(0.5f, 1);
        codeTxt.rectTransform.offsetMin = new Vector2(26, -58);
        codeTxt.rectTransform.offsetMax = new Vector2(-20, -22);

        var mainTxt = CreateText(go.transform, "Label", title, 28, TextAlignmentOptions.Left);
        mainTxt.fontStyle = FontStyles.Bold; mainTxt.raycastTarget = false;
        SetStretch(mainTxt.rectTransform, 26, 22, 22, 66);

        return (go.GetComponent<Button>(), mainTxt);
    }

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

    private static void AddOutline(GameObject go, Color col)
    {
        var o = go.AddComponent<Outline>();
        o.effectColor = col; o.effectDistance = new Vector2(1.5f, -1.5f);
    }

    private static void AddBevel(GameObject go)
    {
        var o = go.AddComponent<Outline>();
        o.effectColor = ColBevelLight; o.effectDistance = new Vector2(1.5f, -1.5f);
        var s = go.AddComponent<Shadow>();
        s.effectColor = ColBevelDark; s.effectDistance = new Vector2(4f, -5f);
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
        ApplyNineSlice(go, "UI/btn_metal_dark");
        AddBevel(go);

        var t = CreateText(go.transform, "Label", label, 25, TextAlignmentOptions.Center);
        t.fontStyle = FontStyles.Bold; t.raycastTarget = false;
        SetStretch(t.rectTransform, 16, 6, 16, 6);
        return go.GetComponent<Button>();
    }

    private static (GameObject, RectTransform, Button) CreateScrollModal(Transform p, string n, string codeTag, string title, string closeTxt, Color accentColor)
    {
        var dim = CreatePanel(p, n, new Color(0, 0, 0, 0.90f)); SetStretch(dim, 0, 0, 0, 0);
        dim.gameObject.AddComponent<ModalScrollFixer>();

        var box = CreatePanel(dim, "Win", ColWinBg);
        ApplyNineSlice(box.gameObject, "UI/panel_modal_frame");
        SetStretch(box, 42, 145, 42, 145);

        var header = CreatePanel(box, "WinHeader", new Color(0.06f, 0.10f, 0.16f, 0.98f));
        header.anchorMin = new Vector2(0, 1); header.anchorMax = new Vector2(1, 1);
        header.pivot = new Vector2(0.5f, 1); header.sizeDelta = new Vector2(0, 108);

        var topLine = CreatePanel(header, "AccentLine", accentColor);
        topLine.anchorMin = new Vector2(0, 1); topLine.anchorMax = new Vector2(1, 1);
        topLine.pivot = new Vector2(0.5f, 1); topLine.sizeDelta = new Vector2(0, 5);

        var code = CreateText(header, "CodeTag", codeTag, 18, TextAlignmentOptions.Left);
        code.color = accentColor;
        code.rectTransform.anchorMin = new Vector2(0, 1); code.rectTransform.anchorMax = new Vector2(1, 1);
        code.rectTransform.pivot = new Vector2(0.5f, 1);
        code.rectTransform.offsetMin = new Vector2(34, -40);
        code.rectTransform.offsetMax = new Vector2(-34, -14);

        var tt = CreateText(header, "Title", title, 33, TextAlignmentOptions.Left);
        tt.fontStyle = FontStyles.Bold;
        tt.rectTransform.anchorMin = new Vector2(0, 0); tt.rectTransform.anchorMax = new Vector2(1, 0);
        tt.rectTransform.pivot = new Vector2(0.5f, 0);
        tt.rectTransform.offsetMin = new Vector2(34, 14);
        tt.rectTransform.offsetMax = new Vector2(-34, 62);

        var sv = new GameObject("Scroll", typeof(RectTransform), typeof(ScrollRect));
        sv.transform.SetParent(box, false);
        SetStretch(sv.GetComponent<RectTransform>(), 16, 134, 16, 118);

        var vp = CreatePanel(sv.transform, "Viewport", Color.clear); SetStretch(vp, 0, 0, 0, 0);
        vp.gameObject.AddComponent<RectMask2D>();

        var ct = CreatePanel(vp, "Content", Color.clear);
        ct.anchorMin = new Vector2(0, 1); ct.anchorMax = new Vector2(1, 1); ct.pivot = new Vector2(0.5f, 1);
        ct.offsetMin = Vector2.zero; ct.offsetMax = Vector2.zero;

        var vlg = ct.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(34, 34, 28, 28);
        vlg.spacing = 18;
        vlg.childControlWidth = true; vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true; vlg.childForceExpandHeight = false;
        ct.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var sr = sv.GetComponent<ScrollRect>();
        sr.viewport = vp; sr.content = ct; sr.horizontal = false; sr.movementType = ScrollRect.MovementType.Clamped;

        var cb = CreateModalBtn(box, "Btn_Close", closeTxt, new Color(0.14f, 0.19f, 0.26f, 1f));
        var cbr = cb.GetComponent<RectTransform>();
        cbr.anchorMin = new Vector2(0.18f, 0); cbr.anchorMax = new Vector2(0.82f, 0); cbr.pivot = new Vector2(0.5f, 0);
        cbr.sizeDelta = new Vector2(0, 88); cbr.anchoredPosition = new Vector2(0, 24);
        dim.gameObject.SetActive(false);
        return (dim.gameObject, ct, cb);
    }

    private static (GameObject, TMP_Text, TMP_Text, Button) CreateDexModal(Transform p)
    {
        var (dim, ct, cb) = CreateScrollModal(p, "Modal_Dex", "HR-ARCHIVE // INCIDENT CODEX", "인사과 사건사고 기록부 (도감)", "기록부 닫기", ColTagAmber);
        var prog = CreateText(ct, "Txt_Progress", "기록 열람률 0 / 0", 30, TextAlignmentOptions.Left);
        prog.fontStyle = FontStyles.Bold;
        prog.color = new Color(0.98f, 0.85f, 0.45f, 1f);
        prog.margin = new Vector4(6f, 4f, 6f, 4f);

        var body = CreateText(ct, "Txt_Body", "", 27, TextAlignmentOptions.TopLeft);
        body.lineSpacing = 14f;
        body.margin = new Vector4(6f, 4f, 6f, 4f);
        return (dim, prog, body, cb);
    }

    private static (GameObject, TMP_Text, Button) CreateSimpleTextModal(Transform p, string n, string codeTag, string title, string closeTxt, Color accent)
    {
        var (dim, ct, cb) = CreateScrollModal(p, n, codeTag, title, closeTxt, accent);
        var body = CreateText(ct, "Txt_Body", "", 29, TextAlignmentOptions.TopLeft);
        body.lineSpacing = 14f;
        body.margin = new Vector4(6f, 4f, 6f, 4f);
        return (dim, body, cb);
    }

    private static Slider CreateVisibleSlider(Transform parent, string name, float min, float max, float val)
    {
        var slGo = new GameObject(name, typeof(RectTransform), typeof(Slider), typeof(LayoutElement));
        slGo.transform.SetParent(parent, false);
        slGo.GetComponent<LayoutElement>().preferredHeight = 56;

        var bg = CreatePanel(slGo.transform, "Background", new Color(0.18f, 0.21f, 0.26f, 1f));
        SetStretch(bg, 0, 16, 0, 16);

        var fillArea = CreatePanel(slGo.transform, "Fill Area", Color.clear);
        SetStretch(fillArea, 6, 16, 6, 16);
        var fill = CreatePanel(fillArea, "Fill", new Color(0.32f, 0.68f, 0.94f, 1f));
        SetStretch(fill, 0, 0, 0, 0);

        var handleArea = CreatePanel(slGo.transform, "Handle Slide Area", Color.clear);
        SetStretch(handleArea, 18, 0, 18, 0);
        var handle = CreatePanel(handleArea, "Handle", new Color(0.95f, 0.97f, 1f, 1f));
        handle.sizeDelta = new Vector2(36, 48);

        var sl = slGo.GetComponent<Slider>();
        sl.fillRect = fill; sl.handleRect = handle; sl.targetGraphic = handle.GetComponent<Image>();
        sl.minValue = min; sl.maxValue = max; sl.value = val;
        return sl;
    }

    private static (GameObject, Slider, Toggle, Button, Button) CreateSettingsModal(Transform p)
    {
        var (dim, ct, cb) = CreateScrollModal(p, "Modal_Settings", "SYS-CONFIG // TERMINAL PREFERENCES", "업무 단말기 환경설정", "설정 저장", ColTagBlue);

        CreateText(ct, "Lbl_Spd", "보고서 타자기 출력 속도 (왼쪽: 빠름 / 오른쪽: 느림)", 26, TextAlignmentOptions.Left)
            .gameObject.AddComponent<LayoutElement>().preferredHeight = 42;
        var sl = CreateVisibleSlider(ct, "Slider_Speed", 0.005f, 0.04f, 0.02f);

        CreateText(ct, "Lbl_FontScale", "보고서 및 UI 글자 크기 배율 (80% ~ 135%)", 26, TextAlignmentOptions.Left)
            .gameObject.AddComponent<LayoutElement>().preferredHeight = 42;
        CreateVisibleSlider(ct, "Slider_FontScale", 0.80f, 1.35f, 1.00f);

        var presetRow = CreatePanel(ct, "FontPresetRow", Color.clear);
        presetRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 74;
        var phlg = presetRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        phlg.spacing = 12; phlg.childControlWidth = true; phlg.childControlHeight = true;
        phlg.childForceExpandWidth = true; phlg.childForceExpandHeight = true;
        CreateModalBtn(presetRow, "Btn_FontSmall",  "작게 (85%)",  new Color(0.14f, 0.17f, 0.22f, 1f));
        CreateModalBtn(presetRow, "Btn_FontNormal", "기본 (100%)", new Color(0.16f, 0.24f, 0.34f, 1f));
        CreateModalBtn(presetRow, "Btn_FontLarge",  "크게 (122%)", new Color(0.14f, 0.17f, 0.22f, 1f));

        var preview = CreateText(ct, "Txt_FontPreview", "현재 글자 배율: <b>100%</b>  (미리보기: 야간 수칙을 반드시 준수하십시오)", 25, TextAlignmentOptions.Left);
        preview.color = new Color(0.98f, 0.86f, 0.45f, 1f);
        preview.gameObject.AddComponent<LayoutElement>().preferredHeight = 72;

        var tgGo = new GameObject("Toggle_Colorblind", typeof(RectTransform), typeof(Image), typeof(Toggle), typeof(LayoutElement));
        tgGo.transform.SetParent(ct, false);
        tgGo.GetComponent<Image>().color = new Color(0.14f, 0.18f, 0.23f, 1f);
        tgGo.GetComponent<LayoutElement>().preferredHeight = 78;
        var tg = tgGo.GetComponent<Toggle>();
        var tgTxt = CreateText(tgGo.transform, "Label", "  [체크] 색약 접근성 모드 (고대비 강조색)", 26, TextAlignmentOptions.Left);
        SetStretch(tgTxt.rectTransform, 18, 6, 18, 6);

        var resetBtn = CreateModalBtn(ct, "Btn_Reset", "모든 근무 기록 및 도감 초기화", new Color(0.35f, 0.10f, 0.12f, 1f));
        resetBtn.gameObject.AddComponent<LayoutElement>().preferredHeight = 82;

        return (dim, sl, tg, resetBtn, cb);
    }
}
#endif
