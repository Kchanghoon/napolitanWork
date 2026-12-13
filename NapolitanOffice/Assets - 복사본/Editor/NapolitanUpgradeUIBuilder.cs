#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Napolitan.UI;

public static class NapolitanUpgradeUIBuilder
{
    private static readonly Color ColHeaderBlue = new Color(0.09f, 0.24f, 0.42f, 0.98f);
    private static readonly Color ColWinBg = new Color(0.07f, 0.09f, 0.12f, 0.97f);
    private static readonly Color ColBtnShop = new Color(0.16f, 0.24f, 0.18f, 0.96f);
    private static readonly Color ColBtnNotice = new Color(0.14f, 0.18f, 0.26f, 0.96f);
    private static readonly Color ColBorderSteel = new Color(0.38f, 0.48f, 0.60f, 0.75f);
    private static readonly Color ColTextMain = new Color(0.94f, 0.95f, 0.97f, 1.00f);

    [MenuItem("Napolitan/Build Office Upgrade UI (Step 6)")]
    public static void BuildUpgradeUI()
    {
        var canvasGo = GameObject.Find("NapolitanCanvas");
        if (canvasGo == null)
        {
            Debug.LogError("[NapolitanUpgradeUIBuilder] 먼저 Step 3(Build InGame UI)와 Step 5(Build Title & Meta UI)를 실행해 주세요.");
            return;
        }

        var safePanel = canvasGo.transform.Find("SafeAreaPanel");
        var titleRoot = safePanel.Find("TitleRootPanel");
        var visualStage = safePanel.Find("VisualStagePanel");
        var btnPrefab = AssetDatabase.LoadAssetAtPath<Button>("Assets/Prefabs/UI/ActionButtonPrefab.prefab");

        if (titleRoot == null || visualStage == null)
        {
            Debug.LogError("[NapolitanUpgradeUIBuilder] TitleRootPanel 또는 VisualStagePanel을 찾을 수 없습니다.");
            return;
        }

        // 중복 생성 방지 (기존 업그레이드 오브젝트 정리)
        DestroyIfExists(titleRoot, "CareerStatusBar");
        DestroyIfExists(titleRoot, "OfficeUtilityRow");
        DestroyIfExists(titleRoot, "Modal_Shop");
        DestroyIfExists(titleRoot, "Modal_Notice");
        DestroyIfExists(visualStage, "Img_HiddenAnomaly");
        DestroyIfExists(visualStage, "Img_NightVisionOverlay");
        DestroyIfExists(visualStage, "Txt_NvgStatus");
        DestroyIfExists(visualStage, "Txt_WhisperOverlay");
        DestroyIfExists(safePanel, "Btn_FieldSupplies");
        DestroyIfExists(safePanel, "Modal_Supplies");
        DestroyIfExists(safePanel, "Modal_Evaluation");

        // ── 1) 타이틀: 사원증 직급/수당 바 + 매점/사내공지 버튼 ──
        var careerBar = CreatePanel(titleRoot, "CareerStatusBar", new Color(0.05f, 0.08f, 0.12f, 0.92f));
        careerBar.anchorMin = new Vector2(0, 1); careerBar.anchorMax = new Vector2(1, 1);
        careerBar.pivot = new Vector2(0.5f, 1); careerBar.sizeDelta = new Vector2(0, 56);
        careerBar.anchoredPosition = new Vector2(0, -72);
        AddOutline(careerBar.gameObject);
        var txtCareer = CreateText(careerBar, "Txt_Career", "  ■ 직급: 수습 인턴  |  보유 수당: ₩15,000", 22, TextAlignmentOptions.Left);
        SetStretch(txtCareer.rectTransform, 16, 4, 16, 4);

        var utilRow = CreatePanel(titleRoot, "OfficeUtilityRow", Color.clear);
        utilRow.anchorMin = new Vector2(0.06f, 0.445f);
        utilRow.anchorMax = new Vector2(0.94f, 0.505f);
        utilRow.offsetMin = Vector2.zero; utilRow.offsetMax = Vector2.zero;
        var hlg = utilRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 18; hlg.childControlWidth = true; hlg.childControlHeight = true;
        hlg.childForceExpandWidth = true; hlg.childForceExpandHeight = true;

        var btnShop = CreateBtn(utilRow, "Btn_Shop", "■ 사내 매점 (외근 보급품 구매)", ColBtnShop, 25);
        var btnNotice = CreateBtn(utilRow, "Btn_Notice", "■ 사내 공지 & 인사발령", ColBtnNotice, 25);

        // ── 2) 인게임 바디캠: 터치·홀드 야간투시 & 숨은 실루엣 레이어 ──
        var vsImg = visualStage.GetComponent<Image>();
        if (vsImg != null) vsImg.raycastTarget = true; // 터치/홀드 이벤트 수신 활성화

        var nvgCtrl = visualStage.GetComponent<BodycamNightVisionController>();
        if (nvgCtrl == null) nvgCtrl = visualStage.gameObject.AddComponent<BodycamNightVisionController>();

        var anomalyGo = new GameObject("Img_HiddenAnomaly", typeof(RectTransform), typeof(Image));
        anomalyGo.transform.SetParent(visualStage, false);
        SetStretch(anomalyGo.GetComponent<RectTransform>(), 0, 0, 0, 0);
        var imgAnomaly = anomalyGo.GetComponent<Image>();
        imgAnomaly.color = new Color(0.01f, 0.02f, 0.02f, 0f);
        imgAnomaly.preserveAspect = true;
        imgAnomaly.raycastTarget = false;

        var nvgGo = new GameObject("Img_NightVisionOverlay", typeof(RectTransform), typeof(Image));
        nvgGo.transform.SetParent(visualStage, false);
        SetStretch(nvgGo.GetComponent<RectTransform>(), 0, 0, 0, 0);
        var imgNvg = nvgGo.GetComponent<Image>();
        imgNvg.color = new Color(0.08f, 0.82f, 0.36f, 0.28f);
        imgNvg.raycastTarget = false;
        nvgGo.SetActive(false);

        var txtNvg = CreateText(visualStage, "Txt_NvgStatus", "화면 꾹 눌러 야간투시 | BAT 100%", 21, TextAlignmentOptions.Right);
        txtNvg.color = new Color(0.75f, 0.95f, 0.82f, 1f);
        txtNvg.raycastTarget = false;
        txtNvg.rectTransform.anchorMin = new Vector2(0.45f, 1); txtNvg.rectTransform.anchorMax = new Vector2(1, 1);
        txtNvg.rectTransform.pivot = new Vector2(1, 1); txtNvg.rectTransform.sizeDelta = new Vector2(0, 44);
        txtNvg.rectTransform.anchoredPosition = new Vector2(-18, -2);

        var txtWhisper = CreateText(visualStage, "Txt_WhisperOverlay", "", 24, TextAlignmentOptions.Center);
        txtWhisper.raycastTarget = false;
        txtWhisper.rectTransform.anchorMin = new Vector2(0.05f, 0); txtWhisper.rectTransform.anchorMax = new Vector2(0.95f, 0);
        txtWhisper.rectTransform.pivot = new Vector2(0.5f, 0); txtWhisper.rectTransform.sizeDelta = new Vector2(0, 68);
        txtWhisper.rectTransform.anchoredPosition = new Vector2(0, 14);
        txtWhisper.gameObject.SetActive(false);

        var nvgSo = new SerializedObject(nvgCtrl);
        nvgSo.FindProperty("imgNightVisionOverlay").objectReferenceValue = imgNvg;
        nvgSo.FindProperty("imgHiddenAnomaly").objectReferenceValue = imgAnomaly;
        nvgSo.FindProperty("txtNvgStatus").objectReferenceValue = txtNvg;
        nvgSo.FindProperty("txtWhisperOverlay").objectReferenceValue = txtWhisper;
        nvgSo.ApplyModifiedPropertiesWithoutUndo();

        // ── 3) 인게임 보급품 퀵버튼 (바디캠 우측 하단) ──
        var btnSupplies = CreateBtn(safePanel, "Btn_FieldSupplies", "☕ 보급품", ColBtnShop, 23);
        var supRt = btnSupplies.GetComponent<RectTransform>();
        supRt.anchorMin = new Vector2(1, 1); supRt.anchorMax = new Vector2(1, 1);
        supRt.pivot = new Vector2(1, 1); supRt.sizeDelta = new Vector2(150, 56);
        supRt.anchoredPosition = new Vector2(-16, -600);

        // ── 4) 신규 모달 4종 (매점 / 사내공지 / 현장 보급품 / 퇴근 성과 평가) ──
        var (mShop, txtShopMoney, txtShopFb, shopRoot, bCloseShop) = CreateShopModal(titleRoot);
        var (mNotice, txtNotice, bCloseNotice) = CreateSimpleModal(titleRoot, "Modal_Notice", "사내 공지 및 인사발령 게시판", "확인");
        var (mSup, txtSupStatus, supRoot, bCloseSup) = CreateSupplyModal(safePanel);
        var (mEval, txtEvalHead, txtEvalBody, bCloseEval) = CreateEvalModal(safePanel);

        // 1) 모든 타이틀 모달을 최상단 렌더링 순서로 정렬 (매점/공지 버튼이 모달 위로 뚫고 나오는 문제 해결)
        string[] titleModalNames =
        {
            "Modal_ThemeSelect", "Modal_Dex", "Modal_LastRun",
            "Modal_Settings", "Modal_Shop", "Modal_Notice"
        };

        foreach (var modalName in titleModalNames)
        {
            var m = titleRoot.Find(modalName);
            if (m == null) continue;
            m.SetAsLastSibling();

            // 2) 모달 내부 Scroll Content 패딩 보강 및 자식 ContentSizeFitter 충돌 제거 (글자 시작 부분 잘림 해결)
            var content = m.Find("Win/Scroll/Viewport/Content");
            if (content != null)
            {
                var vlg = content.GetComponent<VerticalLayoutGroup>();
                if (vlg != null)
                {
                    vlg.padding = new RectOffset(28, 28, 24, 24);
                    vlg.childControlWidth = true;
                    vlg.childControlHeight = true;
                    vlg.childForceExpandWidth = true;
                    vlg.childForceExpandHeight = false;
                }

                for (int i = 0; i < content.childCount; i++)
                {
                    var childCsf = content.GetChild(i).GetComponent<ContentSizeFitter>();
                    if (childCsf != null) Object.DestroyImmediate(childCsf);
                }
            }
        }
        // TitleRootPanel이 항상 최상단에 유지되도록 인덱스 정렬 (Modal_Evaluation은 엔딩 위에 뜨게 최상위 유지)
        titleRoot.SetAsLastSibling();
        mEval.transform.SetAsLastSibling();

        // ── 5) OfficeUpgradeUIController 부착 및 바인딩 ──
        var upgCtrl = canvasGo.GetComponent<OfficeUpgradeUIController>();
        if (upgCtrl == null) upgCtrl = canvasGo.AddComponent<OfficeUpgradeUIController>();

        var so = new SerializedObject(upgCtrl);
        so.FindProperty("txtTitleCareerBar").objectReferenceValue = txtCareer;
        so.FindProperty("btnOpenShop").objectReferenceValue = btnShop;
        so.FindProperty("btnOpenNotice").objectReferenceValue = btnNotice;

        so.FindProperty("modalShop").objectReferenceValue = mShop;
        so.FindProperty("txtShopMoney").objectReferenceValue = txtShopMoney;
        so.FindProperty("txtShopFeedback").objectReferenceValue = txtShopFb;
        so.FindProperty("shopListRoot").objectReferenceValue = shopRoot;
        so.FindProperty("btnCloseShop").objectReferenceValue = bCloseShop;

        so.FindProperty("modalNotice").objectReferenceValue = mNotice;
        so.FindProperty("txtNoticeBody").objectReferenceValue = txtNotice;
        so.FindProperty("btnCloseNotice").objectReferenceValue = bCloseNotice;

        so.FindProperty("bodycamNvg").objectReferenceValue = nvgCtrl;
        so.FindProperty("btnOpenSupplies").objectReferenceValue = btnSupplies;
        so.FindProperty("modalSupplies").objectReferenceValue = mSup;
        so.FindProperty("supplyListRoot").objectReferenceValue = supRoot;
        so.FindProperty("txtSupplyStatus").objectReferenceValue = txtSupStatus;
        so.FindProperty("btnCloseSupplies").objectReferenceValue = bCloseSup;

        so.FindProperty("modalEvaluation").objectReferenceValue = mEval;
        so.FindProperty("txtEvalHeader").objectReferenceValue = txtEvalHead;
        so.FindProperty("txtEvalBody").objectReferenceValue = txtEvalBody;
        so.FindProperty("btnCloseEvaluation").objectReferenceValue = bCloseEval;
        so.FindProperty("itemButtonPrefab").objectReferenceValue = btnPrefab;
        so.ApplyModifiedPropertiesWithoutUndo();

        Debug.Log("<color=#4ADE80>[NapolitanUpgradeUIBuilder] Step 6 사내 매점 + 직급 + 바디캠 야간투시 + 성과 평가 UI 빌드 완료!</color>");
    }

    private static void DestroyIfExists(Transform parent, string name)
    {
        var t = parent.Find(name);
        if (t != null) Undo.DestroyObjectImmediate(t.gameObject);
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

    private static void AddOutline(GameObject go)
    {
        var o = go.AddComponent<Outline>();
        o.effectColor = ColBorderSteel;
        o.effectDistance = new Vector2(1.5f, -1.5f);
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

    private static Button CreateBtn(Transform p, string n, string label, Color bg, float fontSize)
    {
        var go = new GameObject(n, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(p, false);
        go.GetComponent<Image>().color = bg;
        AddOutline(go);
        var t = CreateText(go.transform, "Label", label, fontSize, TextAlignmentOptions.Center);
        t.fontStyle = FontStyles.Bold; t.raycastTarget = false;
        SetStretch(t.rectTransform, 12, 6, 12, 6);
        return go.GetComponent<Button>();
    }

    private static (GameObject, RectTransform, Button) CreateBaseModal(Transform p, string name, string title, string closeTxt)
    {
        var dim = CreatePanel(p, name, new Color(0, 0, 0, 0.88f)); SetStretch(dim, 0, 0, 0, 0);
        var box = CreatePanel(dim, "Win", ColWinBg); SetStretch(box, 44, 150, 44, 150);
        AddOutline(box.gameObject);

        var header = CreatePanel(box, "Header", ColHeaderBlue);
        header.anchorMin = new Vector2(0, 1); header.anchorMax = new Vector2(1, 1);
        header.pivot = new Vector2(0.5f, 1); header.sizeDelta = new Vector2(0, 92);
        var tt = CreateText(header, "Title", title, 32, TextAlignmentOptions.Left);
        tt.fontStyle = FontStyles.Bold; SetStretch(tt.rectTransform, 28, 6, 28, 6);

        var cb = CreateBtn(box, "Btn_Close", closeTxt, new Color(0.14f, 0.19f, 0.26f, 1f), 28);
        var cbr = cb.GetComponent<RectTransform>();
        cbr.anchorMin = new Vector2(0.18f, 0); cbr.anchorMax = new Vector2(0.82f, 0);
        cbr.pivot = new Vector2(0.5f, 0); cbr.sizeDelta = new Vector2(0, 88); cbr.anchoredPosition = new Vector2(0, 22);

        dim.gameObject.SetActive(false);
        return (dim.gameObject, box, cb);
    }

    private static RectTransform CreateScrollContent(Transform parent, float topOffset, float bottomOffset)
    {
        var sv = new GameObject("Scroll", typeof(RectTransform), typeof(ScrollRect));
        sv.transform.SetParent(parent, false);
        SetStretch(sv.GetComponent<RectTransform>(), 24, bottomOffset, 24, topOffset);
        var vp = CreatePanel(sv.transform, "Viewport", Color.clear); SetStretch(vp, 0, 0, 0, 0);
        vp.gameObject.AddComponent<RectMask2D>();
        var ct = CreatePanel(vp, "Content", Color.clear);
        ct.anchorMin = new Vector2(0, 1); ct.anchorMax = new Vector2(1, 1); ct.pivot = new Vector2(0.5f, 1);
        var vlg = ct.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 14; vlg.childControlWidth = true; vlg.childControlHeight = true; vlg.childForceExpandWidth = true;
        ct.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var sr = sv.GetComponent<ScrollRect>(); sr.viewport = vp; sr.content = ct; sr.horizontal = false;
        return ct;
    }

    private static (GameObject, TMP_Text, TMP_Text, RectTransform, Button) CreateShopModal(Transform p)
    {
        var (dim, box, cb) = CreateBaseModal(p, "Modal_Shop", "사내 매점 — 외근 보급품 신청", "매점 닫기");
        var money = CreateText(box, "Txt_Money", "보유 수당: ₩15,000", 26, TextAlignmentOptions.Left);
        money.rectTransform.anchorMin = new Vector2(0, 1); money.rectTransform.anchorMax = new Vector2(1, 1);
        money.rectTransform.pivot = new Vector2(0.5f, 1); money.rectTransform.sizeDelta = new Vector2(0, 48);
        money.rectTransform.anchoredPosition = new Vector2(28, -104);

        var fb = CreateText(box, "Txt_Feedback", "", 23, TextAlignmentOptions.Left);
        fb.rectTransform.anchorMin = new Vector2(0, 1); fb.rectTransform.anchorMax = new Vector2(1, 1);
        fb.rectTransform.pivot = new Vector2(0.5f, 1); fb.rectTransform.sizeDelta = new Vector2(0, 56);
        fb.rectTransform.anchoredPosition = new Vector2(28, -154);

        var ct = CreateScrollContent(box, 220, 128);
        return (dim, money, fb, ct, cb);
    }

    private static (GameObject, TMP_Text, Button) CreateSimpleModal(Transform p, string name, string title, string closeTxt)
    {
        var (dim, box, cb) = CreateBaseModal(p, name, title, closeTxt);
        var ct = CreateScrollContent(box, 110, 128);
        var body = CreateText(ct, "Txt_Body", "", 27, TextAlignmentOptions.TopLeft);
        body.lineSpacing = 12f;
        body.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        return (dim, body, cb);
    }

    private static (GameObject, TMP_Text, RectTransform, Button) CreateSupplyModal(Transform p)
    {
        var (dim, box, cb) = CreateBaseModal(p, "Modal_Supplies", "외근 보급품 (매점 지참물)", "닫기");
        var status = CreateText(box, "Txt_Status", "", 25, TextAlignmentOptions.TopLeft);
        status.rectTransform.anchorMin = new Vector2(0, 0.55f); status.rectTransform.anchorMax = new Vector2(1, 1);
        status.rectTransform.offsetMin = new Vector2(28, 10); status.rectTransform.offsetMax = new Vector2(-28, -110);

        var ct = CreateScrollContent(box, 520, 128);
        return (dim, status, ct, cb);
    }

    private static (GameObject, TMP_Text, TMP_Text, Button) CreateEvalModal(Transform p)
    {
        var (dim, box, cb) = CreateBaseModal(p, "Modal_Evaluation", "인사과 외근 성과 평가 명세서", "수당 수령 및 확인");
        var head = CreateText(box, "Txt_Head", "[인사평가 A등급]", 34, TextAlignmentOptions.Center);
        head.fontStyle = FontStyles.Bold; head.color = new Color(0.98f, 0.85f, 0.45f, 1f);
        head.rectTransform.anchorMin = new Vector2(0, 1); head.rectTransform.anchorMax = new Vector2(1, 1);
        head.rectTransform.pivot = new Vector2(0.5f, 1); head.rectTransform.sizeDelta = new Vector2(0, 64);
        head.rectTransform.anchoredPosition = new Vector2(0, -108);

        var ct = CreateScrollContent(box, 185, 128);
        var body = CreateText(ct, "Txt_Body", "", 28, TextAlignmentOptions.TopLeft);
        body.lineSpacing = 14f;
        body.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        return (dim, head, body, cb);
    }
}
#endif