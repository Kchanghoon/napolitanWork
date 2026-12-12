using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Napolitan.Core.Data;
using Napolitan.Core.Engine;
using Napolitan.Core.DSL;

namespace Napolitan.UI
{
    public class InGameUIController : MonoBehaviour
    {
        [Header("상단 HUD")]
        [SerializeField] private TMP_Text txtRoomName;
        [SerializeField] private TMP_Text txtTime;
        [SerializeField] private TMP_Text txtAp;
        [SerializeField] private Button btnRulebook;
        [SerializeField] private Button btnMap;
        [SerializeField] private Button btnBag;

        [Header("중앙 무대 & 로그")]
        [SerializeField] private Image imgBackground;
        [SerializeField] private ScrollRect scrollNarrative;
        [SerializeField] private Transform logContentRoot;
        [SerializeField] private TMP_Text logLinePrefab;

        [Header("하단 조작부")]
        [SerializeField] private GameObject choiceGroup;
        [SerializeField] private Transform choiceListRoot;
        [SerializeField] private GameObject idleActionGroup;
        [SerializeField] private Transform actionListRoot;
        [SerializeField] private Button btnQuickMove;
        [SerializeField] private Button actionButtonPrefab;

        [Header("모달 팝업 4종")]
        [SerializeField] private GameObject modalRulebook;
        [SerializeField] private TMP_Text txtRulebookBody;
        [SerializeField] private Button btnCloseRulebook;

        [SerializeField] private GameObject modalMap;
        [SerializeField] private Transform mapDestListRoot;
        [SerializeField] private Button btnCloseMap;

        [SerializeField] private GameObject modalBag;
        [SerializeField] private TMP_Text txtBagLogs;
        [SerializeField] private Transform bagItemListRoot;
        [SerializeField] private Button btnCloseBag;

        [SerializeField] private GameObject modalEnding;
        [SerializeField] private TMP_Text txtEndingTitle;
        [SerializeField] private TMP_Text txtEndingBody;
        [SerializeField] private TMP_Text txtEndingFooter;
        [SerializeField] private Button btnRestart;

        private GameEngine _engine;

        public void BindEngine(GameEngine engine)
        {
            _engine = engine;

            _engine.OnTextOutput += HandleTextOutput;
            _engine.OnStateUpdated += RefreshAllUI;
            _engine.OnRuleMutated += HandleRuleMutated;
            _engine.OnGameEnded += HandleGameEnded;

            BindStaticButtons();
            RefreshAllUI();
        }

        private void BindStaticButtons()
        {
            btnRulebook.onClick.RemoveAllListeners();
            btnRulebook.onClick.AddListener(OpenRulebookModal);

            btnCloseRulebook.onClick.RemoveAllListeners();
            btnCloseRulebook.onClick.AddListener(CloseRulebookModal);

            btnMap.onClick.RemoveAllListeners();
            btnMap.onClick.AddListener(OpenMapModal);

            btnQuickMove.onClick.RemoveAllListeners();
            btnQuickMove.onClick.AddListener(OpenMapModal);

            btnCloseMap.onClick.RemoveAllListeners();
            btnCloseMap.onClick.AddListener(() => modalMap.SetActive(false));

            btnBag.onClick.RemoveAllListeners();
            btnBag.onClick.AddListener(OpenBagModal);

            btnCloseBag.onClick.RemoveAllListeners();
            btnCloseBag.onClick.AddListener(() => modalBag.SetActive(false));

            btnRestart.onClick.RemoveAllListeners();
            btnRestart.onClick.AddListener(() =>
            {
                ClearLogs();
                modalEnding.SetActive(false);
                _engine.StartNewGame();
            });
        }

        private void HandleTextOutput(RenderedTextLine line)
        {
            var item = Instantiate(logLinePrefab, logContentRoot);
            item.text = line.Style switch
            {
                "SYSTEM" => $"<color=#94A3B8>{line.Text}</color>",
                "LOG" => $"<color=#FDE68A><i>{line.Text}</i></color>",
                "CHOICE_RESULT" => $"<color=#CBD5E1>▸ {line.Text}</color>",
                _ => line.Text
            };

            StartCoroutine(ScrollToBottomNextFrame());
        }

        private IEnumerator ScrollToBottomNextFrame()
        {
            yield return null;
            Canvas.ForceUpdateCanvases();
            scrollNarrative.verticalNormalizedPosition = 0f;
        }

        private void HandleRuleMutated(string ruleID)
        {
            if (modalRulebook.activeSelf)
                RenderRulebookText();
        }

        private void RefreshAllUI()
        {
            if (_engine == null || _engine.State == null) return;
            var st = _engine.State;
            var bundle = _engine.Bundle;

            // 1. 상단 HUD 갱신
            if (bundle.RoomMap.TryGetValue(st.currentRoom, out var room))
            {
                txtRoomName.text = room.name;
                UpdateRoomBackground(room.bg);
            }
            txtTime.text = st.FormatTime();
            txtAp.text = $"AP {st.ap}/{bundle.theme.apMax}";

            // 2. 엔진 강제 UI 대기 처리 (예: 오프닝 UI:RULEBOOK)
            if (_engine.Phase == EnginePhase.AwaitingUi)
            {
                if (_engine.PendingUiCommand == "RULEBOOK")
                    OpenRulebookModal();
                else if (_engine.PendingUiCommand == "MAP")
                    OpenMapModal();
            }

            // 3. 하단 조작부 분기 (선택지 vs 일반 행동)
            bool isChoice = _engine.Phase == EnginePhase.AwaitingChoice;
            choiceGroup.SetActive(isChoice);
            idleActionGroup.SetActive(!isChoice && _engine.Phase == EnginePhase.Idle);

            if (isChoice)
                RebuildChoiceButtons();
            else if (_engine.Phase == EnginePhase.Idle)
                RebuildActionButtons();
        }

        private void RebuildChoiceButtons()
        {
            ClearChildren(choiceListRoot);
            foreach (var ch in _engine.CurrentChoices)
            {
                var btn = Instantiate(actionButtonPrefab, choiceListRoot);
                btn.GetComponentInChildren<TMP_Text>().text = ch.label;
                string capturedId = ch.choiceID;
                btn.onClick.AddListener(() => _engine.SelectChoice(capturedId));
            }
        }

        private void RebuildActionButtons()
        {
            ClearChildren(actionListRoot);
            var actions = _engine.GetAvailableActions();
            foreach (var act in actions)
            {
                var btn = Instantiate(actionButtonPrefab, actionListRoot);
                bool enabled = _engine.IsActionEnabled(act);
                btn.interactable = enabled;

                string costSuffix = string.IsNullOrEmpty(act.cost) ? "" : $" ({act.cost})";
                btn.GetComponentInChildren<TMP_Text>().text = $"{act.label}{costSuffix}";

                string capturedId = act.actionID;
                btn.onClick.AddListener(() => _engine.ExecuteAction(capturedId));
            }
        }

        // ─────────────────────────────────────────────────────────────
        // 모달 팝업 제어
        // ─────────────────────────────────────────────────────────────
        private void OpenRulebookModal()
        {
            RenderRulebookText();
            modalRulebook.SetActive(true);
        }

        private void CloseRulebookModal()
        {
            modalRulebook.SetActive(false);
            if (_engine.Phase == EnginePhase.AwaitingUi && _engine.PendingUiCommand == "RULEBOOK")
                _engine.CompletePendingUi();
        }

        private void RenderRulebookText()
        {
            var sb = new StringBuilder();
            var st = _engine.State;
            var bundle = _engine.Bundle;

            for (int i = 0; i < st.activeRules.Count; i++)
            {
                string rId = st.activeRules[i];
                if (!bundle.RuleMap.TryGetValue(rId, out var rule)) continue;

                bool isMutated = st.mutatedRules.Contains(rId);
                string rawBody = isMutated && !string.IsNullOrEmpty(rule.mutText) ? rule.mutText : rule.text;
                string formatted = TextFormatter.Format(rawBody, st, bundle);

                sb.AppendLine($"<b>{i + 1}.</b> {formatted}\n");
            }
            txtRulebookBody.text = sb.ToString();
        }

        private void OpenMapModal()
        {
            ClearChildren(mapDestListRoot);
            var dests = _engine.GetAvailableDestinations();
            foreach (var room in dests)
            {
                var btn = Instantiate(actionButtonPrefab, mapDestListRoot);
                int visits = _engine.State.GetVisits(room.roomID);
                string tag = visits == 0 ? " [미탐색]" : $" [방문 {visits}회]";
                btn.GetComponentInChildren<TMP_Text>().text = $"{room.name}{tag}";

                string capturedRoomId = room.roomID;
                btn.onClick.AddListener(() =>
                {
                    modalMap.SetActive(false);
                    if (_engine.Phase == EnginePhase.AwaitingUi && _engine.PendingUiCommand == "MAP")
                        _engine.CompletePendingUi();
                    _engine.MoveTo(capturedRoomId);
                });
            }
            modalMap.SetActive(true);
        }

        private void OpenBagModal()
        {
            ClearChildren(bagItemListRoot);
            var st = _engine.State;
            var bundle = _engine.Bundle;

            // 보유 아이템 목록
            foreach (var itemId in st.items)
            {
                if (!bundle.ItemMap.TryGetValue(itemId, out var item)) continue;
                var btn = Instantiate(actionButtonPrefab, bagItemListRoot);
                bool canUse = item.usable == true;
                btn.interactable = canUse;
                btn.GetComponentInChildren<TMP_Text>().text = canUse
                    ? $"[사용] {item.name} - {item.desc}"
                    : $"{item.name} - {item.desc}";

                if (canUse)
                {
                    string capturedId = itemId;
                    btn.onClick.AddListener(() =>
                    {
                        modalBag.SetActive(false);
                        _engine.UseItem(capturedId);
                    });
                }
            }

            // 수집한 흔적(LOG / TRACE) 목록
            var sb = new StringBuilder();
            foreach (var logId in st.logs)
            {
                if (bundle.TagMap.TryGetValue(logId, out var tag))
                    sb.AppendLine($"• <b>{tag.name}</b>: {tag.desc}");
            }
            txtBagLogs.text = sb.Length > 0 ? sb.ToString() : "수집한 단서나 흔적이 없습니다.";
            modalBag.SetActive(true);
        }

        private void HandleGameEnded(EndingRow ending)
        {
            txtEndingTitle.text = $"[{ending.grade}] {ending.title}";
            txtEndingBody.text = ending.body;
            txtEndingFooter.text = $"{ending.lastLine}\n\n{ending.sysText}\n<color=#FDE68A>{ending.resultHint}</color>";
            modalEnding.SetActive(true);
        }

        private void UpdateRoomBackground(string bgKey)
        {
            if (imgBackground == null || string.IsNullOrEmpty(bgKey)) return;
            var sprite = Resources.Load<Sprite>($"Themes/{_engine.Bundle.themeID}/BG/{bgKey}");
            if (sprite != null)
                imgBackground.sprite = sprite;
        }

        private void ClearLogs() => ClearChildren(logContentRoot);

        private void ClearChildren(Transform root)
        {
            for (int i = root.childCount - 1; i >= 0; i--)
                Destroy(root.GetChild(i).gameObject);
        }
    }
}