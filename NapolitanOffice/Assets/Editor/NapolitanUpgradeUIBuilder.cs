#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Napolitan.UI;

public static class NapolitanUpgradeUIBuilder
{
    private static readonly Color ColWinBg       = new Color(0.06f, 0.08f, 0.12f, 0.97f);
    private static readonly Color ColBtnShop     = new Color(0.12f, 0.22f, 0.17f, 0.96f);
    private static readonly Color ColBtnDark     = new Color(0.11f, 0.15f, 0.21f, 0.96f);
    private static readonly Color ColBorderSteel = new Color(0.38f, 0.48f, 0.62f, 0.78f);
    private static readonly Color ColTextMain    = new Color(0.95f, 0.96f, 0.98f, 1.00f);
    private static readonly Color ColTagGreen    = new Color(0.32f, 0.84f, 0.60f, 1.00f);
    private static readonly Color ColTagAmber    = new Color(0.96f, 0.74f, 0.28f, 1.00f);
    private static readonly Color ColTagBlue     = new Color(0.34f, 0.72f, 0.98f, 1.00f);
    private static readonly Color ColAlertRed    = new Color(0.94f, 0.34f, 0.38f, 1.00f);

    [MenuItem("Napolitan/★ Apply Patch 02 (All-in-One Upgrade)", false, 1)]
    public static void ApplyPatch02AllInOne()
    {
        NapolitanTextureAutoImporter.ReimportAllGameImages();
        NapolitanUIBuilder.BuildAll();
        NapolitanMetaUIBuilder.BuildMetaUI();
        BuildUpgradeUI();
        Debug.Log("<color=#4ADE80><b>[Napolitan Patch 02] 이슈 1~7 전체 수정 + 타이틀 개편 + 2D 평면도 + 인영 스냅샷 + 수칙 일관성 + 이미지 자동 임포트 완료! Ctrl+S로 씬을 저장하세요.</b></color>");
    }

    [MenuItem("Napolitan/Build Office Upgrade UI (Step 6)")]
    public static void BuildUpgradeUI()
    {
        var canvasGo = GameObject.Find("NapolitanCanvas");
        if (canvasGo == null)
        {
            Debug.LogError("[NapolitanUpgradeUIBuilder] 먼저 'Napolitan > Build InGame UI (1080x1920)'와 Step 5를 실행해 주세요.");
            return;
        }

        var safePanel = canvasGo.transform.Find("SafeAreaPanel");
        var titleRoot = safePanel.Find("TitleRootPanel");
        var visualStage = safePanel.Find("VisualStagePanel");
        var shopPrefab = AssetDatabase.LoadAssetAtPath<Button>("Assets/Prefabs/UI/ShopItemButtonPrefab.prefab");
        if (shopPrefab == null)
            shopPrefab = AssetDatabase.LoadAssetAtPath<Button>("Assets/Prefabs/UI/ActionButtonPrefab.prefab");

        if (titleRoot == null || visualStage == null)
        {
            Debug.LogError("[NapolitanUpgradeUIBuilder] TitleRootPanel 또는 VisualStagePanel을 찾을 수 없습니다.");
            return;
        }

        // 이전 Step 6 생성 오브젝트 정리
        DestroyIfExists(titleRoot, "Modal_Shop");
        DestroyIfExists(titleRoot, "Modal_Notice");
        DestroyIfExists(visualStage, "Img_HiddenAnomaly");
        DestroyIfExists(visualStage, "Img_NightVisionOverlay");
        DestroyIfExists(visualStage, "Txt_NvgStatus");
        DestroyIfExists(visualStage, "Txt_WhisperOverlay");
        DestroyIfExists(visualStage, "Btn_FieldSupplies");
        DestroyIfExists(visualStage, "Btn_ReplaySnapshot");
        DestroyIfExists(visualStage, "CaptureSnapshotPanel");
        DestroyIfExists(safePanel, "Btn_FieldSupplies"); // 구버전 SafeAreaPanel 직속 버튼 제거 (이슈 3 해결)
        DestroyIfExists(safePanel, "Modal_Supplies");
        DestroyIfExists(safePanel, "Modal_Evaluation");

        // 1) 타이틀 콘솔 내부 버튼/사원증 조회 (Patch 02 NapolitanMetaUIBuilder에서 통합 생성됨)
        TMP_Text txtCareer = null;
        Button btnShop = null;
        Button btnNotice = null;

        var console = titleRoot.Find("TitleConsolePanel");
        if (console != null)
        {
            var cTxt = console.Find("CareerStatusBar/Txt_Career");
            if (cTxt != null) txtCareer = cTxt.GetComponent<TMP_Text>();
            var sBtn = console.Find("SubMenuGrid/Btn_Shop");
            if (sBtn != null) btnShop = sBtn.GetComponent<Button>();
            var nBtn = console.Find("SubMenuGrid/Btn_Notice");
            if (nBtn != null) btnNotice = nBtn.GetComponent<Button>();
        }

        // 2) 인게임 바디캠: 야간투시 + 숨은 인영 + 스냅샷 뷰어 + 보급품 버튼 (VisualStagePanel 내부에 배치 -> 팝업창 위로 절대 안 뚫고 나옴!)
        var vsImg = visualStage.GetComponent<Image>();
        if (vsImg != null) vsImg.raycastTarget = true;

        var nvgCtrl = visualStage.GetComponent<BodycamNightVisionController>();
        if (nvgCtrl == null) nvgCtrl = visualStage.gameObject.AddComponent<BodycamNightVisionController>();

        var anomalyGo = new GameObject("Img_HiddenAnomaly", typeof(RectTransform), typeof(Image));
        anomalyGo.transform.SetParent(visualStage, false);
        SetStretch(anomalyGo.GetComponent<RectTransform>(), 0, 0, 0, 0);
        var imgAnomaly = anomalyGo.GetComponent<Image>();
        imgAnomaly.sprite = Resources.Load<Sprite>("UI/silhouette_default");
        imgAnomaly.color = new Color(1f, 1f, 1f, 0f);
        imgAnomaly.preserveAspect = false;
        imgAnomaly.raycastTarget = false;

        var nvgGo = new GameObject("Img_NightVisionOverlay", typeof(RectTransform), typeof(Image));
        nvgGo.transform.SetParent(visualStage, false);
        SetStretch(nvgGo.GetComponent<RectTransform>(), 0, 0, 0, 0);
        var imgNvg = nvgGo.GetComponent<Image>();
        var nvgSpr = Resources.Load<Sprite>("UI/overlay_nvg_grain");
        imgNvg.sprite = nvgSpr;
        imgNvg.color = nvgSpr != null ? new Color(1f, 1f, 1f, 0.72f) : new Color(0.08f, 0.82f, 0.36f, 0.28f);
        imgNvg.raycastTarget = false;
        nvgGo.SetActive(false);

        var txtNvg = CreateText(visualStage, "Txt_NvgStatus", "꾹 눌러 야간투시 | BAT 100%", 20, TextAlignmentOptions.Right);
        txtNvg.color = new Color(0.75f, 0.96f, 0.82f, 1f);
        txtNvg.raycastTarget = false;
        txtNvg.rectTransform.anchorMin = new Vector2(0.45f, 1); txtNvg.rectTransform.anchorMax = new Vector2(1, 1);
        txtNvg.rectTransform.pivot = new Vector2(1, 1);
        txtNvg.rectTransform.offsetMin = new Vector2(0, -44);
        txtNvg.rectTransform.offsetMax = new Vector2(-18, -2);

        var txtWhisper = CreateText(visualStage, "Txt_WhisperOverlay", "", 22, TextAlignmentOptions.Center);
        txtWhisper.raycastTarget = false;
        txtWhisper.rectTransform.anchorMin = new Vector2(0.18f, 0); txtWhisper.rectTransform.anchorMax = new Vector2(0.82f, 0);
        txtWhisper.rectTransform.pivot = new Vector2(0.5f, 0);
        txtWhisper.rectTransform.offsetMin = new Vector2(0, 12);
        txtWhisper.rectTransform.offsetMax = new Vector2(0, 66);
        txtWhisper.gameObject.SetActive(false);

        // [이슈 3 해결] 보급품 퀵버튼을 VisualStagePanel 내부 우측 하단에 배치
        var btnSupplies = CreateBtn(visualStage, "Btn_FieldSupplies", "[+] 보급품", ColBtnShop, 22);
        var supRt = btnSupplies.GetComponent<RectTransform>();
        supRt.anchorMin = new Vector2(1, 0); supRt.anchorMax = new Vector2(1, 0);
        supRt.pivot = new Vector2(1, 0); supRt.sizeDelta = new Vector2(156, 52);
        supRt.anchoredPosition = new Vector2(-14, 12);

        // [이슈 7 해결] 좌측 하단 [REC] 녹화사진 재열람 버튼 + 인영 녹화 스냅샷 패널
        var btnReplaySnap = CreateBtn(visualStage, "Btn_ReplaySnapshot", "[REC] 녹화사진", new Color(0.12f, 0.24f, 0.16f, 0.95f), 21);
        var repRt = btnReplaySnap.GetComponent<RectTransform>();
        repRt.anchorMin = new Vector2(0, 0); repRt.anchorMax = new Vector2(0, 0);
        repRt.pivot = new Vector2(0, 0); repRt.sizeDelta = new Vector2(176, 52);
        repRt.anchoredPosition = new Vector2(14, 12);
        btnReplaySnap.gameObject.SetActive(false);

        var snapPanel = CreatePanel(visualStage, "CaptureSnapshotPanel", new Color(0.02f, 0.04f, 0.03f, 0.96f));
        SetStretch(snapPanel, 0, 0, 0, 0);
        var snapBtn = snapPanel.gameObject.AddComponent<Button>();

        var snapPhotoGo = new GameObject("Img_CapturedPhoto", typeof(RectTransform), typeof(Image));
        snapPhotoGo.transform.SetParent(snapPanel, false);
        SetStretch(snapPhotoGo.GetComponent<RectTransform>(), 8, 52, 8, 8);
        var imgSnapPhoto = snapPhotoGo.GetComponent<Image>();
        imgSnapPhoto.preserveAspect = true;
        imgSnapPhoto.raycastTarget = false;

        var capBar = CreatePanel(snapPanel, "CaptionBar", new Color(0.03f, 0.05f, 0.04f, 0.92f));
        capBar.anchorMin = new Vector2(0, 0); capBar.anchorMax = new Vector2(1, 0);
        capBar.pivot = new Vector2(0.5f, 0); capBar.sizeDelta = new Vector2(0, 48);
        capBar.GetComponent<Image>().raycastTarget = false;

        var txtSnapCap = CreateText(capBar, "Txt_CapturedCaption", "● REC CAPTURED — 검은 인영 녹화 사진 (탭하여 닫기)", 21, TextAlignmentOptions.Center);
        txtSnapCap.raycastTarget = false;
        SetStretch(txtSnapCap.rectTransform, 14, 4, 14, 4);
        snapPanel.gameObject.SetActive(false);

        var nvgSo = new SerializedObject(nvgCtrl);
        nvgSo.FindProperty("imgNightVisionOverlay").objectReferenceValue = imgNvg;
        nvgSo.FindProperty("imgHiddenAnomaly").objectReferenceValue = imgAnomaly;
        nvgSo.FindProperty("txtNvgStatus").objectReferenceValue = txtNvg;
        nvgSo.FindProperty("txtWhisperOverlay").objectReferenceValue = txtWhisper;
        nvgSo.FindProperty("captureSnapshotPanel").objectReferenceValue = snapPanel.gameObject;
        nvgSo.FindProperty("imgCapturedPhoto").objectReferenceValue = imgSnapPhoto;
        nvgSo.FindProperty("txtCapturedCaption").objectReferenceValue = txtSnapCap;
        nvgSo.FindProperty("btnCloseSnapshot").objectReferenceValue = snapBtn;
        nvgSo.FindProperty("btnReplaySnapshot").objectReferenceValue = btnReplaySnap;
        nvgSo.ApplyModifiedPropertiesWithoutUndo();

        // 3) 신규 모달 4종 (정돈된 다크 프레임 + ModalScrollFixer + offsetMin/Max 정렬)
        var (mShop, txtShopMoney, txtShopFb, shopRoot, bCloseShop) = CreateShopModal(titleRoot);
        var (mNotice, txtNotice, bCloseNotice) = CreateSimpleModal(titleRoot, "Modal_Notice", "INTRANET // HR ANNOUNCEMENTS", "사내 공지 및 인사발령 게시판", "확인", ColTagBlue);
        var (mSup, txtSupStatus, supRoot, bCloseSup) = CreateSupplyModal(safePanel);
        var (mEval, txtEvalHead, txtEvalBody, bCloseEval) = CreateEvalModal(safePanel);

        // 4) [Z-Order 엄격 정렬] 인게임 모달이 항상 VisualStagePanel보다 위에 렌더링되도록 고정
        string[] inGameOrder =
        {
            "TopHudPanel", "VisualStagePanel", "NarrativePanel", "BottomControlPanel", "ScreenOverlay",
            "Modal_Rulebook", "Modal_Map", "Modal_Bag", "Modal_Supplies", "Modal_Ending", "Modal_Evaluation",
            "TitleRootPanel"
        };
        foreach (var nm in inGameOrder)
        {
            var t = safePanel.Find(nm);
            if (t != null) t.SetAsLastSibling();
        }

        // 타이틀 모달 6종을 TitleRootPanel 최상단 렌더링 순서로 정렬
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
            if (m.GetComponent<ModalScrollFixer>() == null)
                m.gameObject.AddComponent<ModalScrollFixer>();
        }

        // 5) Modal_Settings 내 글자 크기 컨트롤 조회
        Slider slFont = null;
        TMP_Text txtFontPreview = null;
        Button btnFontS = null, btnFontN = null, btnFontL = null;
        var setContent = titleRoot.Find("Modal_Settings/Win/Scroll/Viewport/Content");
        if (setContent != null)
        {
            var sf = setContent.Find("Slider_FontScale");
            if (sf != null) slFont = sf.GetComponent<Slider>();
            var fp = setContent.Find("Txt_FontPreview");
            if (fp != null) txtFontPreview = fp.GetComponent<TMP_Text>();
            var bs = setContent.Find("FontPresetRow/Btn_FontSmall");
            if (bs != null) btnFontS = bs.GetComponent<Button>();
            var bn = setContent.Find("FontPresetRow/Btn_FontNormal");
            if (bn != null) btnFontN = bn.GetComponent<Button>();
            var bl = setContent.Find("FontPresetRow/Btn_FontLarge");
            if (bl != null) btnFontL = bl.GetComponent<Button>();
        }

        // 6) OfficeUpgradeUIController 부착 및 바인딩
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

        so.FindProperty("sliderFontScale").objectReferenceValue = slFont;
        so.FindProperty("txtFontScalePreview").objectReferenceValue = txtFontPreview;
        so.FindProperty("btnFontSmall").objectReferenceValue = btnFontS;
        so.FindProperty("btnFontNormal").objectReferenceValue = btnFontN;
        so.FindProperty("btnFontLarge").objectReferenceValue = btnFontL;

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
        so.FindProperty("itemButtonPrefab").objectReferenceValue = shopPrefab;
        so.ApplyModifiedPropertiesWithoutUndo();

        Debug.Log("<color=#4ADE80>[NapolitanUpgradeUIBuilder] Patch 02 Step 6 업그레이드(보급품 레이어 수정 + 인영 스냅샷 + 매점 카드 정렬) 완료!</color>");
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

    private static void AddOutline(GameObject go)
    {
        var o = go.AddComponent<Outline>();
        o.effectColor = ColBorderSteel; o.effectDistance = new Vector2(1.5f, -1.5f);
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
        var img = go.GetComponent<Image>();
        img.color = bg;
        var spr = Resources.Load<Sprite>("UI/btn_metal_dark");
        if (spr != null) { img.sprite = spr; img.type = Image.Type.Sliced; }
        AddOutline(go);
        var t = CreateText(go.transform, "Label", label, fontSize, TextAlignmentOptions.Center);
        t.fontStyle = FontStyles.Bold; t.raycastTarget = false;
        SetStretch(t.rectTransform, 10, 4, 10, 4);
        return go.GetComponent<Button>();
    }

    private static (GameObject, RectTransform, Button) CreateBaseModal(Transform p, string name, string codeTag, string title, string closeTxt, Color accent)
    {
        var dim = CreatePanel(p, name, new Color(0, 0, 0, 0.90f)); SetStretch(dim, 0, 0, 0, 0);
        dim.gameObject.AddComponent<ModalScrollFixer>();

        var box = CreatePanel(dim, "Win", ColWinBg);
        ApplyNineSlice(box.gameObject, "UI/panel_modal_frame");
        SetStretch(box, 42, 135, 42, 135);

        var header = CreatePanel(box, "Header", new Color(0.06f, 0.10f, 0.16f, 0.98f));
        header.anchorMin = new Vector2(0, 1); header.anchorMax = new Vector2(1, 1);
        header.pivot = new Vector2(0.5f, 1); header.sizeDelta = new Vector2(0, 108);

        var topLine = CreatePanel(header, "AccentLine", accent);
        topLine.anchorMin = new Vector2(0, 1); topLine.anchorMax = new Vector2(1, 1);
        topLine.pivot = new Vector2(0.5f, 1); topLine.sizeDelta = new Vector2(0, 5);

        var code = CreateText(header, "CodeTag", codeTag, 18, TextAlignmentOptions.Left);
        code.color = accent;
        code.rectTransform.anchorMin = new Vector2(0, 1); code.rectTransform.anchorMax = new Vector2(1, 1);
        code.rectTransform.pivot = new Vector2(0.5f, 1);
        code.rectTransform.offsetMin = new Vector2(34, -40);
        code.rectTransform.offsetMax = new Vector2(-34, -14);

        var tt = CreateText(header, "Title", title, 32, TextAlignmentOptions.Left);
        tt.fontStyle = FontStyles.Bold;
        tt.rectTransform.anchorMin = new Vector2(0, 0); tt.rectTransform.anchorMax = new Vector2(1, 0);
        tt.rectTransform.pivot = new Vector2(0.5f, 0);
        tt.rectTransform.offsetMin = new Vector2(34, 14);
        tt.rectTransform.offsetMax = new Vector2(-34, 62);

        var cb = CreateBtn(box, "Btn_Close", closeTxt, ColBtnDark, 28);
        var cbr = cb.GetComponent<RectTransform>();
        cbr.anchorMin = new Vector2(0.18f, 0); cbr.anchorMax = new Vector2(0.82f, 0);
        cbr.pivot = new Vector2(0.5f, 0); cbr.sizeDelta = new Vector2(0, 88); cbr.anchoredPosition = new Vector2(0, 24);

        dim.gameObject.SetActive(false);
        return (dim.gameObject, box, cb);
    }

    private static RectTransform CreateScrollContent(Transform parent, float topOffset, float bottomOffset)
    {
        var sv = new GameObject("Scroll", typeof(RectTransform), typeof(ScrollRect));
        sv.transform.SetParent(parent, false);
        SetStretch(sv.GetComponent<RectTransform>(), 16, bottomOffset, 16, topOffset);
        var vp = CreatePanel(sv.transform, "Viewport", Color.clear); SetStretch(vp, 0, 0, 0, 0);
        vp.gameObject.AddComponent<RectMask2D>();
        var ct = CreatePanel(vp, "Content", Color.clear);
        ct.anchorMin = new Vector2(0, 1); ct.anchorMax = new Vector2(1, 1); ct.pivot = new Vector2(0.5f, 1);
        ct.offsetMin = Vector2.zero; ct.offsetMax = Vector2.zero;
        var vlg = ct.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(32, 32, 24, 24);
        vlg.spacing = 16; vlg.childControlWidth = true; vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true; vlg.childForceExpandHeight = false;
        ct.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var sr = sv.GetComponent<ScrollRect>();
        sr.viewport = vp; sr.content = ct; sr.horizontal = false; sr.movementType = ScrollRect.MovementType.Clamped;
        return ct;
    }

    private static (GameObject, TMP_Text, TMP_Text, RectTransform, Button) CreateShopModal(Transform p)
    {
        var (dim, box, cb) = CreateBaseModal(p, "Modal_Shop", "SUPPLY-DEPOT // FIELD REQUISITION", "사내 매점 — 외근 보급품 신청", "매점 닫기", ColTagGreen);

        var money = CreateText(box, "Txt_Money", "보유 수당: ₩15,000", 26, TextAlignmentOptions.Left);
        money.rectTransform.anchorMin = new Vector2(0, 1); money.rectTransform.anchorMax = new Vector2(1, 1);
        money.rectTransform.pivot = new Vector2(0.5f, 1);
        money.rectTransform.offsetMin = new Vector2(34, -162);
        money.rectTransform.offsetMax = new Vector2(-34, -118);

        var fb = CreateText(box, "Txt_Feedback", "", 22, TextAlignmentOptions.Left);
        fb.color = new Color(0.74f, 0.82f, 0.90f, 1f);
        fb.rectTransform.anchorMin = new Vector2(0, 1); fb.rectTransform.anchorMax = new Vector2(1, 1);
        fb.rectTransform.pivot = new Vector2(0.5f, 1);
        fb.rectTransform.offsetMin = new Vector2(34, -222);
        fb.rectTransform.offsetMax = new Vector2(-34, -166);

        var ct = CreateScrollContent(box, 232, 132);
        return (dim, money, fb, ct, cb);
    }

    private static (GameObject, TMP_Text, Button) CreateSimpleModal(Transform p, string name, string codeTag, string title, string closeTxt, Color accent)
    {
        var (dim, box, cb) = CreateBaseModal(p, name, codeTag, title, closeTxt, accent);
        var ct = CreateScrollContent(box, 120, 132);
        var body = CreateText(ct, "Txt_Body", "", 27, TextAlignmentOptions.TopLeft);
        body.lineSpacing = 12f;
        body.margin = new Vector4(6f, 4f, 6f, 4f);
        return (dim, body, cb);
    }

    private static (GameObject, TMP_Text, RectTransform, Button) CreateSupplyModal(Transform p)
    {
        var (dim, box, cb) = CreateBaseModal(p, "Modal_Supplies", "FIELD-PACK // CONSUMABLES", "외근 보급품 (매점 지참물)", "닫기", ColTagGreen);
        var status = CreateText(box, "Txt_Status", "", 25, TextAlignmentOptions.TopLeft);
        status.lineSpacing = 10f;
        status.rectTransform.anchorMin = new Vector2(0, 0.56f); status.rectTransform.anchorMax = new Vector2(1, 1);
        status.rectTransform.offsetMin = new Vector2(34, 12);
        status.rectTransform.offsetMax = new Vector2(-34, -122);

        var ct = CreateScrollContent(box, 520, 132);
        return (dim, status, ct, cb);
    }

    private static (GameObject, TMP_Text, TMP_Text, Button) CreateEvalModal(Transform p)
    {
        var (dim, box, cb) = CreateBaseModal(p, "Modal_Evaluation", "HR-EVALUATION // PERFORMANCE REVIEW", "인사과 외근 성과 평가 명세서", "수당 수령 및 확인", ColTagAmber);
        var head = CreateText(box, "Txt_Head", "[인사평가 A등급]", 34, TextAlignmentOptions.Center);
        head.fontStyle = FontStyles.Bold; head.color = new Color(0.98f, 0.85f, 0.45f, 1f);
        head.rectTransform.anchorMin = new Vector2(0, 1); head.rectTransform.anchorMax = new Vector2(1, 1);
        head.rectTransform.pivot = new Vector2(0.5f, 1);
        head.rectTransform.offsetMin = new Vector2(34, -184);
        head.rectTransform.offsetMax = new Vector2(-34, -120);

        var ct = CreateScrollContent(box, 196, 132);
        var body = CreateText(ct, "Txt_Body", "", 28, TextAlignmentOptions.TopLeft);
        body.lineSpacing = 14f;
        body.margin = new Vector4(6f, 4f, 6f, 4f);
        return (dim, head, body, cb);
    }
}
#endif
