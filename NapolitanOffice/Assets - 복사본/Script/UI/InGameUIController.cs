using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Napolitan.Core.Data;
using Napolitan.Core.Engine;
using Napolitan.Core.DSL;
using Napolitan.FX;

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
        [SerializeField] private Image imgCutscene;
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

        [Header("Step 4: 연출 & 미디어")]
        [SerializeField] private NapolitanFxController fxController;
        [SerializeField] private float defaultCharDelay = 0.02f;

        private GameEngine _engine;
        private Coroutine _typingCoroutine;
        private TMP_Text _activeTypingTarget;
        private string _activeFullText;

        public void BindEngine(GameEngine engine)
        {
            if (_engine != null)
            {
                _engine.OnTextOutput -= HandleTextOutput;
                _engine.OnStateUpdated -= RefreshAllUI;
                _engine.OnRuleMutated -= HandleRuleMutated;
                _engine.OnGameEnded -= HandleGameEnded;
            }

            _engine = engine;
            ClearLogs();

            _engine.OnTextOutput += HandleTextOutput;
            _engine.OnStateUpdated += RefreshAllUI;
            _engine.OnRuleMutated += HandleRuleMutated;
            _engine.OnGameEnded += HandleGameEnded;

            BindStaticButtons();

            if (fxController != null)
            {
                fxController.ResetOverlays();
                fxController.PlayThemeBgm(engine.Bundle.themeID);
            }
            if (imgCutscene != null)
                imgCutscene.gameObject.SetActive(false);
            FindAnyObjectByType<OfficeUpgradeUIController>()?.OnRunStarted(_engine);
            RefreshAllUI();
        }

        private void BindStaticButtons()
        {
            btnRulebook.onClick.RemoveAllListeners();
            btnRulebook.onClick.AddListener(() => { fxController?.PlaySfx("sfx_click"); OpenRulebookModal(); });

            btnCloseRulebook.onClick.RemoveAllListeners();
            btnCloseRulebook.onClick.AddListener(() => { fxController?.PlaySfx("sfx_click"); CloseRulebookModal(); });

            btnMap.onClick.RemoveAllListeners();
            btnMap.onClick.AddListener(() => { fxController?.PlaySfx("sfx_click"); OpenMapModal(); });

            btnQuickMove.onClick.RemoveAllListeners();
            btnQuickMove.onClick.AddListener(() => { fxController?.PlaySfx("sfx_click"); OpenMapModal(); });

            btnCloseMap.onClick.RemoveAllListeners();
            btnCloseMap.onClick.AddListener(() => { fxController?.PlaySfx("sfx_click"); modalMap.SetActive(false); });

            btnBag.onClick.RemoveAllListeners();
            btnBag.onClick.AddListener(() => { fxController?.PlaySfx("sfx_click"); OpenBagModal(); });

            btnCloseBag.onClick.RemoveAllListeners();
            btnCloseBag.onClick.AddListener(() => { fxController?.PlaySfx("sfx_click"); modalBag.SetActive(false); });

            btnRestart.onClick.RemoveAllListeners();
            btnRestart.onClick.AddListener(() =>
            {
                fxController?.PlaySfx("sfx_click");
                fxController?.ResetOverlays();
                if (imgCutscene != null) imgCutscene.gameObject.SetActive(false);
                ClearLogs();
                modalEnding.SetActive(false);

                var meta = FindAnyObjectByType<MetaUIController>();
                if (meta != null)
                {
                    meta.ShowTitleScreen();
                }
                else
                {
                    _engine.StartNewGame();
                    fxController?.PlayThemeBgm(_engine.Bundle.themeID);
                }
            });
        }

        private void HandleTextOutput(RenderedTextLine line)
        {
            // 1. FX 연출 실행
            if (fxController != null && line.Fx != null && line.Fx.Count > 0)
                fxController.ExecuteFxList(line.Fx);

            // 2. 컷신(CUT) 노드 여부 확인 후 이미지 전환
            if (imgCutscene != null && _engine.CurrentScript != null)
            {
                if (line.Style == "CUT")
                {
                    var cutSprite = Resources.Load<Sprite>($"Themes/{_engine.Bundle.themeID}/CUT/{_engine.CurrentScript.scriptID}");
                    imgCutscene.sprite = cutSprite;
                    imgCutscene.gameObject.SetActive(cutSprite != null);
                }
                else
                {
                    imgCutscene.gameObject.SetActive(false);
                }
            }

            // 3. 텍스트 포맷팅 및 타자기 효과 출력
            string formatted = line.Style switch
            {
                "SYSTEM" => $"<color=#94A3B8>{line.Text}</color>",
                "LOG" => $"<color=#FDE68A><i>{line.Text}</i></color>",
                "CHOICE_RESULT" => $"<color=#CBD5E1>▸ {line.Text}</color>",
                _ => line.Text
            };

            var item = Instantiate(logLinePrefab, logContentRoot);
            if (_typingCoroutine != null && _activeTypingTarget != null)
            {
                StopCoroutine(_typingCoroutine);
                _activeTypingTarget.text = _activeFullText;
                _activeTypingTarget.maxVisibleCharacters = int.MaxValue;
            }

            _activeTypingTarget = item;
            _activeFullText = formatted;
            _typingCoroutine = StartCoroutine(CoTypeText(item, formatted));
        }

        private IEnumerator CoTypeText(TMP_Text target, string richText)
        {
            target.text = richText;
            target.ForceMeshUpdate();
            int totalChars = target.textInfo.characterCount;
            target.maxVisibleCharacters = 0;

            float delay = (fxController != null && fxController.IsTypeSlow) ? defaultCharDelay * 2.8f : defaultCharDelay;

            for (int i = 1; i <= totalChars; i++)
            {
                if (NapolitanFxController.IsPointerPressedThisFrame())
                {
                    target.maxVisibleCharacters = totalChars;
                    break;
                }
                target.maxVisibleCharacters = i;
                if (i % 4 == 0) Canvas.ForceUpdateCanvases();
                scrollNarrative.verticalNormalizedPosition = 0f;
                yield return new WaitForSecondsRealtime(delay);
            }

            target.maxVisibleCharacters = int.MaxValue;
            _typingCoroutine = null;
            yield return ScrollToBottomNextFrame();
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

            if (bundle.RoomMap.TryGetValue(st.currentRoom, out var room))
            {
                txtRoomName.text = $"현장: {room.name}";
                UpdateRoomBackground(room.bg);
                FindAnyObjectByType<OfficeUpgradeUIController>()?.OnRoomChanged(bundle.themeID, st.currentRoom, room.name, st.GetVisits(st.currentRoom));
            }
            txtTime.text = st.FormatTime();
            txtAp.text = $"정신력 {_engine.State.ap}";
            if (_engine.Phase == EnginePhase.AwaitingUi)
            {
                if (_engine.PendingUiCommand == "RULEBOOK")
                    OpenRulebookModal();
                else if (_engine.PendingUiCommand == "MAP")
                    OpenMapModal();
            }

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
                btn.onClick.AddListener(() =>
                {
                    fxController?.PlaySfx("sfx_click");
                    _engine.SelectChoice(capturedId);
                });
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
                btn.onClick.AddListener(() =>
                {
                    fxController?.PlaySfx("sfx_click");
                    _engine.ExecuteAction(capturedId);
                });
            }
        }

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
            var upg = FindAnyObjectByType<OfficeUpgradeUIController>();

            for (int i = 0; i < st.activeRules.Count; i++)
            {
                string rId = st.activeRules[i];
                if (!bundle.RuleMap.TryGetValue(rId, out var rule)) continue;

                bool isMutated = st.mutatedRules.Contains(rId);
                string rawBody = isMutated && !string.IsNullOrEmpty(rule.mutText) ? rule.mutText : rule.text;
                string formatted = TextFormatter.Format(rawBody, st, bundle);
                string mutTag = (isMutated && upg != null && upg.HasHighlighterActive) ? "<color=#F87171>[오염 의심]</color> " : "";
                sb.AppendLine($"<b>{i + 1}.</b> {mutTag}{formatted}\n");

            }
            if (upg != null) sb.Append(upg.BuildTrustCrossCheckFooter(bundle.themeID));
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
                    fxController?.PlaySfx("sfx_click");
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
                        fxController?.PlaySfx("sfx_click");
                        modalBag.SetActive(false);
                        _engine.UseItem(capturedId);
                    });
                }
            }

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
            fxController?.ExecuteFxList(ending.fx);
            txtEndingTitle.text = $"[{ending.grade}] {ending.title}";
            txtEndingBody.text = ending.body;
            txtEndingFooter.text = $"{ending.lastLine}\n\n{ending.sysText}\n<color=#FDE68A>{ending.resultHint}</color>";
            modalEnding.SetActive(true);
            FindAnyObjectByType<OfficeUpgradeUIController>()?.OnRunEnded(_engine, ending);
        }

        private void UpdateRoomBackground(string bgKey)
        {
            if (imgBackground == null) return;
            string themeID = _engine.Bundle.themeID;

            Sprite sprite = null;
            if (!string.IsNullOrEmpty(bgKey))
                sprite = Resources.Load<Sprite>($"Themes/{themeID}/BG/{bgKey}");
            if (sprite == null)
                sprite = Resources.Load<Sprite>($"Themes/{themeID}/BG/{_engine.State.currentRoom}");

            imgBackground.sprite = sprite;
            imgBackground.enabled = (sprite != null);
        }

        private void ClearLogs() => ClearChildren(logContentRoot);

        private void ClearChildren(Transform root)
        {
            for (int i = root.childCount - 1; i >= 0; i--)
                Destroy(root.GetChild(i).gameObject);
        }
    }
}