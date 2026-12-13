using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Napolitan.Core.Data;
using Napolitan.Core.Engine;
using Napolitan.Core.Upgrade;
using Napolitan.FX;

namespace Napolitan.UI
{
    public class OfficeUpgradeUIController : MonoBehaviour
    {
        [Header("타이틀 사원증 & 매점/공지")]
        [SerializeField] private TMP_Text txtTitleCareerBar;
        [SerializeField] private Button btnOpenShop;
        [SerializeField] private Button btnOpenNotice;

        [SerializeField] private GameObject modalShop;
        [SerializeField] private TMP_Text txtShopMoney;
        [SerializeField] private TMP_Text txtShopFeedback;
        [SerializeField] private Transform shopListRoot;
        [SerializeField] private Button btnCloseShop;

        [SerializeField] private GameObject modalNotice;
        [SerializeField] private TMP_Text txtNoticeBody;
        [SerializeField] private Button btnCloseNotice;

        [Header("인게임 보급품 & 바디캠 연동")]
        [SerializeField] private BodycamNightVisionController bodycamNvg;
        [SerializeField] private Button btnOpenSupplies;
        [SerializeField] private GameObject modalSupplies;
        [SerializeField] private Transform supplyListRoot;
        [SerializeField] private TMP_Text txtSupplyStatus;
        [SerializeField] private Button btnCloseSupplies;

        [Header("퇴근 성과 평가 명세서 모달")]
        [SerializeField] private GameObject modalEvaluation;
        [SerializeField] private TMP_Text txtEvalHeader;
        [SerializeField] private TMP_Text txtEvalBody;
        [SerializeField] private Button btnCloseEvaluation;

        [Header("공용 버튼 프리팹")]
        [SerializeField] private Button itemButtonPrefab;

        private GameEngine _activeEngine;
        private NapolitanFxController _fx;
        private readonly List<string> _sessionClues = new List<string>();
        private bool _runHasBattery;
        private bool _runHasEnergy;
        private bool _runHasHighlighter;
        private bool _runHasEarplug;
        private bool _runHasFakeId;

        private void Awake()
        {
            _fx = FindAnyObjectByType<NapolitanFxController>();
            BindButtons();
            if (bodycamNvg != null)
                bodycamNvg.OnAnomalyDiscovered += HandleAnomalyDiscovered;
        }

        private void Start()
        {
            RefreshTitleCareerBar();
        }

        private void BindButtons()
        {
            if (btnOpenShop != null) btnOpenShop.onClick.AddListener(() => { _fx?.PlaySfx("sfx_click"); OpenShopModal(); });
            if (btnCloseShop != null) btnCloseShop.onClick.AddListener(() => { _fx?.PlaySfx("sfx_click"); modalShop.SetActive(false); RefreshTitleCareerBar(); });

            if (btnOpenNotice != null) btnOpenNotice.onClick.AddListener(() => { _fx?.PlaySfx("sfx_click"); OpenNoticeModal(); });
            if (btnCloseNotice != null) btnCloseNotice.onClick.AddListener(() => { _fx?.PlaySfx("sfx_click"); modalNotice.SetActive(false); });

            if (btnOpenSupplies != null) btnOpenSupplies.onClick.AddListener(() => { _fx?.PlaySfx("sfx_click"); OpenSuppliesModal(); });
            if (btnCloseSupplies != null) btnCloseSupplies.onClick.AddListener(() => { _fx?.PlaySfx("sfx_click"); modalSupplies.SetActive(false); });

            if (btnCloseEvaluation != null) btnCloseEvaluation.onClick.AddListener(() => { _fx?.PlaySfx("sfx_ink"); modalEvaluation.SetActive(false); RefreshTitleCareerBar(); });
        }

        public void RefreshTitleCareerBar()
        {
            if (txtTitleCareerBar == null) return;
            var rk = OfficeCareerManager.CurrentRank;
            var p = OfficeCareerManager.Profile;
            txtTitleCareerBar.text = $"  ■ 직급: <b>{rk.title}</b> (EXP {p.totalExp})  |  보유 수당: <color=#FDE68A><b>₩{p.money:N0}</b></color>  |  증거 {p.discoveredAnomalies.Count}건";
        }

        // ─── 인게임 라이프사이클 훅 (InGameUIController에서 호출) ───
        public void OnRunStarted(GameEngine engine)
        {
            _activeEngine = engine;
            _sessionClues.Clear();

            // 출근 시 패시브 보급품 자동 장착 (보유 중이면 이번 출근에 1개 소모하여 적용)
            _runHasBattery = OfficeCareerManager.ConsumeItem("SHOP_BATTERY");
            _runHasEnergy = OfficeCareerManager.ConsumeItem("SHOP_ENERGY");
            _runHasHighlighter = OfficeCareerManager.ConsumeItem("SHOP_HIGHLIGHTER");
            _runHasEarplug = OfficeCareerManager.ConsumeItem("SHOP_EARPLUG");
            _runHasFakeId = OfficeCareerManager.ConsumeItem("SHOP_FAKE_ID");

            if (_runHasEnergy && _activeEngine?.State != null)
            {
                _activeEngine.State.ap += 15;
            }

            if (bodycamNvg != null)
                bodycamNvg.BeginRunSession(_runHasBattery, _runHasEnergy);
        }

        public void OnRoomChanged(string themeID, string roomID, string roomName, int visitCount)
        {
            if (bodycamNvg != null)
                bodycamNvg.SetRoomContext(themeID, roomID, roomName, visitCount);
        }

        public bool HasHighlighterActive => _runHasHighlighter;

        /// <summary>
        /// 기존 인수인계서(Modal_Rulebook) 하단에 [전임자 포스트잇] + [바디캠 현장 증거] 섹션 자동 추가
        /// </summary>
        public string BuildTrustCrossCheckFooter(string themeID)
        {
            var sb = new StringBuilder();
            sb.AppendLine("\n<color=#FDE68A><b>━━ [전임자 포스트잇 (비공식)] ━━</b></color>");
            foreach (var memo in OfficeCareerManager.GetPredecessorMemos(themeID))
                sb.AppendLine($"<color=#FEF08A>• {memo}</color>");

            sb.AppendLine("\n<color=#4ADE80><b>━━ [바디캠 현장 채집 증거] ━━</b></color>");
            if (_sessionClues.Count == 0)
                sb.AppendLine("<color=#94A3B8>• 확보된 증거 없음 (바디캠 화면을 길게 눌러 야간투시 스캔)</color>");
            else
                foreach (var c in _sessionClues)
                    sb.AppendLine($"<color=#86EFAC>• {c}</color>");

            if (_runHasHighlighter)
                sb.AppendLine("\n<color=#F87171>※ [빨간 형광펜 적용 중] 오염·변질이 감지된 규정이 별도 표시됩니다.</color>");

            return sb.ToString();
        }

        public void OnRunEnded(GameEngine engine, EndingRow ending)
        {
            if (engine == null || ending == null) return;
            var st = engine.State;
            int anomalies = bodycamNvg != null ? bodycamNvg.SessionAnomaliesCount : _sessionClues.Count;

            var res = OfficeCareerManager.EvaluateAndRewardRun(
                engine.Bundle.themeID,
                ending.grade,
                ending.title,
                st.ap,
                st.mutatedRules != null ? st.mutatedRules.Count : 0,
                st.logs != null ? st.logs.Count : 0,
                anomalies,
                _runHasFakeId,
                _runHasEarplug
            );

            ShowEvaluationModal(res);
        }

        private void HandleAnomalyDiscovered(string key, string clueText)
        {
            if (!_sessionClues.Contains(clueText))
                _sessionClues.Add(clueText);
        }

        // ─── 모달 UI 갱신 ───
        private void OpenShopModal()
        {
            txtShopFeedback.text = "외근 전 필요한 보급품을 구매하세요. (패시브 장비는 다음 출근 시 자동 지참)";
            RebuildShopList();
            modalShop.SetActive(true);
        }

        private void RebuildShopList()
        {
            txtShopMoney.text = $"보유 수당: <color=#FDE68A><b>₩{OfficeCareerManager.Profile.money:N0}</b></color>  |  직급: {OfficeCareerManager.CurrentRank.title}";
            ClearChildren(shopListRoot);

            foreach (var item in OfficeCareerManager.ShopCatalog)
            {
                var btn = Instantiate(itemButtonPrefab, shopListRoot);
                bool unlocked = OfficeCareerManager.Profile.rankIndex >= item.requiredRank;
                int owned = OfficeCareerManager.GetItemCount(item.id);
                string lockTag = unlocked ? $"₩{item.price:N0}" : $"[{OfficeCareerManager.Ranks[item.requiredRank].title} 해금]";

                btn.interactable = unlocked && OfficeCareerManager.Profile.money >= item.price;
                btn.GetComponentInChildren<TMP_Text>().text =
                    $"<b>{item.name}</b> ({lockTag})  <color=#4ADE80>[보유 {owned}]</color>\n<size=23><color=#CBD5E1>{item.desc}</color></size>";

                string capturedId = item.id;
                btn.onClick.AddListener(() =>
                {
                    bool ok = OfficeCareerManager.TryBuyItem(capturedId, out string msg);
                    _fx?.PlaySfx(ok ? "sfx_ink" : "sfx_alert");
                    txtShopFeedback.text = ok ? $"<color=#4ADE80>{msg}</color>" : $"<color=#F87171>{msg}</color>";
                    RebuildShopList();
                    RefreshTitleCareerBar();
                });
            }
        }

        private void OpenNoticeModal()
        {
            var sb = new StringBuilder();
            foreach (var n in OfficeCareerManager.Profile.noticeHistory)
                sb.AppendLine($"• {n}\n");
            txtNoticeBody.text = sb.ToString();
            modalNotice.SetActive(true);
        }

        private void OpenSuppliesModal()
        {
            ClearChildren(supplyListRoot);
            var sb = new StringBuilder("<b>[이번 외근 자동 지참 장비]</b>\n");
            sb.AppendLine(_runHasBattery ? "• 알카라인 예비 배터리 (야간투시 효율 2배)" : "• 예비 배터리 미지참");
            if (_runHasEnergy) sb.AppendLine("• 타우린 야근 앰플 (시작 정신력 +15 적용됨)");
            if (_runHasHighlighter) sb.AppendLine("• 빨간 형광펜 (변질 수칙 자동 마킹 활성)");
            if (_runHasEarplug) sb.AppendLine("• 방음 귀마개 (수당 +15% 활성)");
            if (_runHasFakeId) sb.AppendLine("• 전임자 사원증 사본 (산재 면책 보험 활성)");
            txtSupplyStatus.text = sb.ToString();

            int coffeeCnt = OfficeCareerManager.GetItemCount("SHOP_COFFEE");
            var btn = Instantiate(itemButtonPrefab, supplyListRoot);
            btn.interactable = coffeeCnt > 0 && _activeEngine != null;
            btn.GetComponentInChildren<TMP_Text>().text =
                $"<b>[사용] 맥심 믹스커피 마시기</b> (정신력 +20)  <color=#FDE68A>[보유 {coffeeCnt}개]</color>";
            btn.onClick.AddListener(() =>
            {
                if (OfficeCareerManager.ConsumeItem("SHOP_COFFEE") && _activeEngine?.State != null)
                {
                    _activeEngine.State.ap += 20;
                    _fx?.PlaySfx("sfx_click");
                    modalSupplies.SetActive(false);
                    var inGame = FindAnyObjectByType<InGameUIController>();
                    if (inGame != null) inGame.SendMessage("RefreshAllUI", SendMessageOptions.DontRequireReceiver);
                }
            });

            modalSupplies.SetActive(true);
        }

        private void ShowEvaluationModal(EvaluationResult r)
        {
            if (modalEvaluation == null) return;
            _fx?.PlaySfx("sfx_ink");

            txtEvalHeader.text = $"[인사평가 {r.hrGrade}등급]  총점 {r.totalScore} / 100";
            var sb = new StringBuilder();
            sb.AppendLine($"• 임무 완수 ({r.endingTitle}) : <b>{r.scoreCompletion} / 20</b>");
            sb.AppendLine($"• 정신력 관리 : <b>{r.scoreSanity} / 20</b>");
            sb.AppendLine($"• 수칙 준수율 : <b>{r.scoreCompliance} / 20</b>");
            sb.AppendLine($"• 현장 증거 확보 : <b>{r.scoreEvidence} / 20</b>");
            sb.AppendLine($"• 보고서 정확도 : <b>{r.scoreAccuracy} / 20</b>");
            sb.AppendLine($"\n<color=#FDE68A><b>■ 정산 수당: +₩{r.earnedMoney:N0}  |  인사 점수: +{r.earnedExp} EXP</b></color>");
            if (r.promoted)
                sb.AppendLine($"<color=#4ADE80><b>★ 승진 발령: [{r.newRankTitle}] 취임 축하드립니다!</b></color>");
            sb.AppendLine($"\n<i>{r.bossComment}</i>");

            txtEvalBody.text = sb.ToString();
            modalEvaluation.SetActive(true);
        }

        private void ClearChildren(Transform root)
        {
            for (int i = root.childCount - 1; i >= 0; i--)
                Destroy(root.GetChild(i).gameObject);
        }
    }
}