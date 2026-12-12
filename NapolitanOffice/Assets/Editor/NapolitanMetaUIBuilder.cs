#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Napolitan.UI;

public static class NapolitanMetaUIBuilder
{
    [MenuItem("Napolitan/Build Title & Meta UI (Step 5)")]
    public static void BuildMetaUI()
    {
        var canvasGo = GameObject.Find("NapolitanCanvas");
        if (canvasGo == null)
        {
            Debug.LogError("[NapolitanMetaUIBuilder] 먼저 'Napolitan > Build InGame UI (1080x1920)'를 실행해 NapolitanCanvas를 생성하세요.");
            return;
        }

        var safePanel = canvasGo.transform.Find("SafeAreaPanel");
        var inGameCtrl = canvasGo.GetComponent<InGameUIController>();
        var btnPrefab = AssetDatabase.LoadAssetAtPath<Button>("Assets/Prefabs/UI/ActionButtonPrefab.prefab");

        // 기존 TitleRootPanel 교체
        var oldTitle = safePanel.Find("TitleRootPanel");
        if (oldTitle != null) Undo.DestroyObjectImmediate(oldTitle.gameObject);

        var titleRoot = CreatePanel(safePanel, "TitleRootPanel", new Color(0.02f, 0.025f, 0.035f, 1f));
        SetStretch(titleRoot, 0, 0, 0, 0);

        // 타이틀 로고 & 부제
        var logo = CreateText(titleRoot, "Txt_MainLogo", "나폴리탄\n야간 근무 일지", 68, TextAlignmentOptions.Center);
        logo.fontStyle = FontStyles.Bold;
        logo.color = new Color(0.90f, 0.30f, 0.34f, 1f);
        logo.rectTransform.anchorMin = new Vector2(0, 1);
        logo.rectTransform.anchorMax = new Vector2(1, 1);
        logo.rectTransform.pivot = new Vector2(0.5f, 1);
        logo.rectTransform.sizeDelta = new Vector2(0, 260);
        logo.rectTransform.anchoredPosition = new Vector2(0, -180);

        var sub = CreateText(titleRoot, "Txt_SubLogo", "수칙을 어기지 마십시오. 절대.", 28, TextAlignmentOptions.Center);
        sub.color = new Color(0.60f, 0.64f, 0.70f, 1f);
        sub.rectTransform.anchorMin = new Vector2(0, 1);
        sub.rectTransform.anchorMax = new Vector2(1, 1);
        sub.rectTransform.pivot = new Vector2(0.5f, 1);
        sub.rectTransform.sizeDelta = new Vector2(0, 60);
        sub.rectTransform.anchoredPosition = new Vector2(0, -450);

        // 중앙 메뉴 버튼 그룹
        var menuBox = CreatePanel(titleRoot, "MenuButtons", Color.clear);
        menuBox.anchorMin = new Vector2(0.12f, 0.22f);
        menuBox.anchorMax = new Vector2(0.88f, 0.62f);
        menuBox.offsetMin = Vector2.zero;
        menuBox.offsetMax = Vector2.zero;

        var vlg = menuBox.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 22;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = true;

        var btnCont = CreateBtn(menuBox, "Btn_Continue", "이어하기", new Color(0.14f, 0.17f, 0.22f, 1f));
        var txtCont = btnCont.GetComponentInChildren<TMP_Text>();
        var btnNew = CreateBtn(menuBox, "Btn_NewRun", "새 근무 시작 (테마 선택)", new Color(0.28f, 0.11f, 0.13f, 1f));
        var btnDex = CreateBtn(menuBox, "Btn_Dex", "엔딩 도감", new Color(0.12f, 0.14f, 0.17f, 1f));
        var btnLast = CreateBtn(menuBox, "Btn_LastRun", "이전 근무 결과 요약", new Color(0.12f, 0.14f, 0.17f, 1f));
        var btnSet = CreateBtn(menuBox, "Btn_Settings", "환경설정", new Color(0.12f, 0.14f, 0.17f, 1f));

        // 메타 모달 4종 생성
        var (mTheme, themeRoot, bCloseTheme) = CreateScrollModal(titleRoot, "Modal_ThemeSelect", "근무지(테마) 선택", "닫기");
        var (mDex, dexProg, dexBody, bCloseDex) = CreateDexModal(titleRoot);
        var (mLast, lastBody, bCloseLast) = CreateSimpleTextModal(titleRoot, "Modal_LastRun", "이전 근무 결과 요약", "확인");
        var (mSet, slSpeed, tgColor, bReset, bCloseSet) = CreateSettingsModal(titleRoot);

        // MetaUIController 부착 및 바인딩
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

        Debug.Log("<color=#4ADE80>[NapolitanMetaUIBuilder] Step 5 타이틀/테마선택/도감/설정 UI가 모두 생성 및 연결되었습니다!</color>");
    }

    // ─── UI 헬퍼 ───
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

    private static TMP_Text CreateText(Transform p, string n, string txt, float sz, TextAlignmentOptions al)
    {
        var go = new GameObject(n, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(p, false);
        var tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = txt; tmp.fontSize = sz; tmp.alignment = al;
        tmp.color = Color.white; tmp.textWrappingMode = TextWrappingModes.Normal;
        return tmp;
    }

    private static Button CreateBtn(Transform p, string n, string label, Color bg)
    {
        var go = new GameObject(n, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(p, false);
        go.GetComponent<Image>().color = bg;
        var t = CreateText(go.transform, "Label", label, 32, TextAlignmentOptions.Center);
        t.raycastTarget = false;
        SetStretch(t.rectTransform, 16, 8, 16, 8);
        return go.GetComponent<Button>();
    }

    private static (GameObject, RectTransform, Button) CreateScrollModal(Transform p, string n, string title, string closeTxt)
    {
        var dim = CreatePanel(p, n, new Color(0, 0, 0, 0.9f)); SetStretch(dim, 0, 0, 0, 0);
        var box = CreatePanel(dim, "Win", new Color(0.08f, 0.09f, 0.11f, 1f)); SetStretch(box, 50, 200, 50, 200);
        var tt = CreateText(box, "Title", title, 38, TextAlignmentOptions.Center);
        tt.rectTransform.anchorMin = new Vector2(0, 1); tt.rectTransform.anchorMax = new Vector2(1, 1);
        tt.rectTransform.pivot = new Vector2(0.5f, 1); tt.rectTransform.sizeDelta = new Vector2(0, 90);
        tt.rectTransform.anchoredPosition = new Vector2(0, -20);

        var sv = new GameObject("Scroll", typeof(RectTransform), typeof(ScrollRect));
        sv.transform.SetParent(box, false);
        SetStretch(sv.GetComponent<RectTransform>(), 24, 130, 24, 120);
        var vp = CreatePanel(sv.transform, "Viewport", Color.clear); SetStretch(vp, 0, 0, 0, 0);
        vp.gameObject.AddComponent<RectMask2D>();
        var ct = CreatePanel(vp, "Content", Color.clear);
        ct.anchorMin = new Vector2(0, 1); ct.anchorMax = new Vector2(1, 1); ct.pivot = new Vector2(0.5f, 1);
        var vlg = ct.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 18; vlg.childControlWidth = true; vlg.childControlHeight = true; vlg.childForceExpandWidth = true;
        ct.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var sr = sv.GetComponent<ScrollRect>(); sr.viewport = vp; sr.content = ct; sr.horizontal = false;

        var cb = CreateBtn(box, "Btn_Close", closeTxt, new Color(0.15f, 0.17f, 0.22f, 1f));
        var cbr = cb.GetComponent<RectTransform>();
        cbr.anchorMin = new Vector2(0.2f, 0); cbr.anchorMax = new Vector2(0.8f, 0); cbr.pivot = new Vector2(0.5f, 0);
        cbr.sizeDelta = new Vector2(0, 90); cbr.anchoredPosition = new Vector2(0, 22);
        dim.gameObject.SetActive(false);
        return (dim.gameObject, ct, cb);
    }

    private static (GameObject, TMP_Text, TMP_Text, Button) CreateDexModal(Transform p)
    {
        var (dim, ct, cb) = CreateScrollModal(p, "Modal_Dex", "엔딩 도감", "닫기");
        var prog = CreateText(ct, "Txt_Progress", "수집률 0 / 0", 30, TextAlignmentOptions.Center);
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
        var (dim, ct, cb) = CreateScrollModal(p, "Modal_Settings", "환경설정", "저장 후 닫기");
        CreateText(ct, "Lbl_Spd", "텍스트 출력 지연 시간 (왼쪽: 빠름 / 오른쪽: 느림)", 28, TextAlignmentOptions.Left)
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

        var resetBtn = CreateBtn(ct, "Btn_Reset", "모든 세이브 및 도감 초기화", new Color(0.35f, 0.10f, 0.12f, 1f));
        resetBtn.gameObject.AddComponent<LayoutElement>().preferredHeight = 85;

        return (dim, sl, tg, resetBtn, cb);
    }
}
#endif