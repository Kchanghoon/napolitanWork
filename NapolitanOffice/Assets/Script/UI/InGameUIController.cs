using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Napolitan.Core.Data;
using Napolitan.Core.Engine;
using Napolitan.Core.DSL;
using Napolitan.Core.Save;
using Napolitan.Core.Upgrade;
using Napolitan.FX;

namespace Napolitan.UI
{
    public class InGameUIController : MonoBehaviour
    {
        [Header("상단 HUD & 시계/행동 그래프")]
        [SerializeField] private TMP_Text txtRoomName;
        [SerializeField] private TMP_Text txtTime;
        [SerializeField] private TMP_Text txtAp;
        [SerializeField] private ActionGaugeGraphView apGaugeGraph;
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

        [Header("모달 팝업 4종 & 2D 평면도")]
        [SerializeField] private GameObject modalRulebook;
        [SerializeField] private TMP_Text txtRulebookBody;
        [SerializeField] private Button btnCloseRulebook;

        [SerializeField] private GameObject modalMap;
        [SerializeField] private Transform mapDestListRoot;
        [SerializeField] private FacilityBlueprintMapView blueprintMapView;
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

        [Header("Step 4~6: 연출 & 미디어")]
        [SerializeField] private NapolitanFxController fxController;
        [SerializeField] private float defaultCharDelay = 0.02f;

        private GameEngine _engine;
        private Coroutine _typingCoroutine;
        private TMP_Text _activeTypingTarget;
        private string _activeFullText;

        private int _lastKnownMistake = 0;
        private bool _pendingWrongChoiceHighlight = false;
        private readonly List<(TMP_Text txt, float baseSize)> _scaledLogEntries = new List<(TMP_Text, float)>();
        private readonly Dictionary<string, Sprite> _runtimeSpriteCache = new Dictionary<string, Sprite>();
        private float _baseLogFontSize = 31f;
        private float _baseRuleFontSize = 30f;
        private float _clockBlinkTimer = 0f;
        private string _rawTimeFormatted = "01:00";

        private void OnEnable()
        {
            OfficeCareerManager.OnFontScaleChanged += ApplyFontScaleToAll;
        }

        private void OnDisable()
        {
            OfficeCareerManager.OnFontScaleChanged -= ApplyFontScaleToAll;
        }

        private void Start()
        {
            if (logLinePrefab != null) _baseLogFontSize = logLinePrefab.fontSize;
            if (txtRulebookBody != null) _baseRuleFontSize = txtRulebookBody.fontSize;
            ApplyFontScaleToAll(OfficeCareerManager.FontScale);
        }

        private void Update()
        {
            if (txtTime != null && !string.IsNullOrEmpty(_rawTimeFormatted) && _rawTimeFormatted.Contains(":"))
            {
                _clockBlinkTimer += Time.unscaledDeltaTime;
                if (_clockBlinkTimer >= 0.75f)
                {
                    _clockBlinkTimer = 0f;
                    bool showColon = (Mathf.FloorToInt(Time.unscaledTime * 1.3f) % 2) == 0;
                    string sep = showColon ? ":" : "<color=#7A6828>:</color>";
                    txtTime.text = _rawTimeFormatted.Replace(":", sep);
                }
            }
        }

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
            _lastKnownMistake = _engine.State != null ? _engine.State.mistake : 0;
            _pendingWrongChoiceHighlight = false;
            ClearLogs();
            if (apGaugeGraph != null) apGaugeGraph.ResetTracker();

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
            ApplyFontScaleToAll(OfficeCareerManager.FontScale);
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

        public void PushSuddenEventLog(string message)
        {
            SpawnFormattedLog($"<color=#FDE047><b>▲ [돌발 신호 포착]</b></color> {message}", TextImpactType.SuddenEvent);
        }

        private void HandleTextOutput(RenderedTextLine line)
        {
            if (fxController != null && line.Fx != null && line.Fx.Count > 0)
                fxController.ExecuteFxList(line.Fx);

            if (imgCutscene != null && _engine.CurrentScript != null)
            {
                if (line.Style == "CUT")
                {
                    var cutSprite = LoadSpriteOrTextureFallback($"Themes/{_engine.Bundle.themeID}/CUT/{_engine.CurrentScript.scriptID}");
                    imgCutscene.sprite = cutSprite;
                    imgCutscene.color = Color.white;
                    imgCutscene.gameObject.SetActive(cutSprite != null);
                }
                else
                {
                    imgCutscene.gameObject.SetActive(false);
                }
            }

            bool mistakeIncreased = _engine != null && _engine.State != null && _engine.State.mistake > _lastKnownMistake;
            bool isWrongChoice = mistakeIncreased || _pendingWrongChoiceHighlight || HasFxKeyword(line.Fx, "RED_FLASH");
            bool isSuddenEvent = !isWrongChoice && (
                line.Style == "CUT" ||
                HasFxKeyword(line.Fx, "GLITCH") ||
                HasFxKeyword(line.Fx, "SHAKE") ||
                HasFxKeyword(line.Fx, "ALARM") ||
                HasFxKeyword(line.Fx, "YELLOW_LIGHT") ||
                (line.Text != null && (line.Text.Contains("경고") || line.Text.Contains("위반") || line.Text.Contains("변질")))
            );

            if (mistakeIncreased)
            {
                _lastKnownMistake = _engine.State.mistake;
                _pendingWrongChoiceHighlight = false;
                TriggerWrongChoiceEffects();
            }
            else if (isWrongChoice && _pendingWrongChoiceHighlight)
            {
                _pendingWrongChoiceHighlight = false;
            }
            else if (isSuddenEvent)
            {
                fxController?.PlaySfx("sfx_sudden_event");
            }

            string formatted;
            TextImpactType impact = TextImpactType.None;

            if (isWrongChoice)
            {
                formatted = $"<color=#FF3B47><b>[수칙 위반 / 잘못된 선택]</b> {line.Text}</color>";
                impact = TextImpactType.WrongChoice;
            }
            else if (isSuddenEvent)
            {
                string tag = line.Style == "CUT" ? "▲ [현장 돌발 포착]" : "▲ [이상 현상 감지]";
                formatted = $"<color=#FDE047><b>{tag}</b></color>\n<color=#FFF1F2>{line.Text}</color>";
                impact = TextImpactType.SuddenEvent;
            }
            else
            {
                formatted = line.Style switch
                {
                    "SYSTEM" => $"<color=#94A3B8>{line.Text}</color>",
                    "LOG" => $"<color=#FDE68A><i>{line.Text}</i></color>",
                    "CHOICE_RESULT" => $"<color=#CBD5E1>▸ {line.Text}</color>",
                    _ => line.Text
                };
            }

            SpawnFormattedLog(formatted, impact);
        }

        private void SpawnFormattedLog(string formatted, TextImpactType impact)
        {
            var item = Instantiate(logLinePrefab, logContentRoot);
            float baseSize = _baseLogFontSize;
            item.fontSize = baseSize * OfficeCareerManager.FontScale;
            _scaledLogEntries.Add((item, baseSize));

            if (_typingCoroutine != null && _activeTypingTarget != null)
            {
                StopCoroutine(_typingCoroutine);
                _activeTypingTarget.text = _activeFullText;
                _activeTypingTarget.maxVisibleCharacters = int.MaxValue;
            }

            if (impact != TextImpactType.None)
            {
                var anim = item.GetComponent<TextImpactAnimator>();
                if (anim == null) anim = item.gameObject.AddComponent<TextImpactAnimator>();
                anim.Play(impact);
            }

            _activeTypingTarget = item;
            _activeFullText = formatted;
            _typingCoroutine = StartCoroutine(CoTypeText(item, formatted));
        }

        private void TriggerWrongChoiceEffects()
        {
            fxController?.PlaySfx("sfx_wrong_choice");
            fxController?.ExecuteFxList(new List<string> { "RED_FLASH", "SHAKE" });
        }

        private static bool HasFxKeyword(List<string> fxList, string keyword)
        {
            if (fxList == null) return false;
            for (int i = 0; i < fxList.Count; i++)
            {
                if (!string.IsNullOrEmpty(fxList[i]) && fxList[i].ToUpperInvariant().Contains(keyword))
                    return true;
            }
            return false;
        }

        private IEnumerator CoTypeText(TMP_Text target, string richText)
        {
            target.text = richText;
            target.ForceMeshUpdate();
            int totalChars = target.textInfo.characterCount;
            target.maxVisibleCharacters = 0;

            float baseDelay = MetaSaveManager.Profile?.settings?.charDelay ?? defaultCharDelay;
            float delay = (fxController != null && fxController.IsTypeSlow) ? baseDelay * 2.8f : baseDelay;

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
            fxController?.PlaySfx("sfx_sudden_event");
            fxController?.PlaySfx("sfx_glitch");
            SpawnFormattedLog("<color=#FF6B6B><b>▲ [인수인계서 변질 감지]</b> 수칙서 항목 중 일부 문구가 임의로 변경되었습니다.</color>", TextImpactType.SuddenEvent);

            if (modalRulebook.activeSelf)
                RenderRulebookText();
        }

        private void RefreshAllUI()
        {
            if (_engine == null || _engine.State == null) return;
            var st = _engine.State;
            var bundle = _engine.Bundle;

            if (st.mistake > _lastKnownMistake)
            {
                _lastKnownMistake = st.mistake;
                TriggerWrongChoiceEffects();
            }

            if (bundle.RoomMap.TryGetValue(st.currentRoom, out var room))
            {
                txtRoomName.text = $"현장: {room.name}";
                UpdateRoomBackground(room.bg);
                FindAnyObjectByType<OfficeUpgradeUIController>()?.OnRoomChanged(_engine, bundle.themeID, st.currentRoom, room.name, st.GetVisits(st.currentRoom));
            }

            _rawTimeFormatted = st.FormatTime();
            if (txtTime != null) txtTime.text = _rawTimeFormatted;

            int apMax = (bundle.theme != null && bundle.theme.apMax > 0) ? bundle.theme.apMax : 100;
            if (txtAp != null) txtAp.text = $"정신력 {st.ap}/{apMax}";
            if (apGaugeGraph != null) apGaugeGraph.SetValue(st.ap, apMax);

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
            float scale = OfficeCareerManager.FontScale;

            foreach (var ch in _engine.CurrentChoices)
            {
                var btn = Instantiate(actionButtonPrefab, choiceListRoot);
                var lbl = btn.GetComponentInChildren<TMP_Text>();
                if (lbl != null)
                {
                    lbl.text = ch.label;
                    lbl.fontSize = 28f * scale;
                }
                string capturedId = ch.choiceID;
                btn.onClick.AddListener(() =>
                {
                    fxController?.PlaySfx("sfx_click");
                    int beforeMistake = _engine.State != null ? _engine.State.mistake : 0;
                    _engine.SelectChoice(capturedId);
                    if (_engine.State != null && _engine.State.mistake > beforeMistake)
                    {
                        if (_activeTypingTarget != null && _lastKnownMistake < _engine.State.mistake)
                        {
                            _lastKnownMistake = _engine.State.mistake;
                            TriggerWrongChoiceEffects();
                            var anim = _activeTypingTarget.GetComponent<TextImpactAnimator>() ?? _activeTypingTarget.gameObject.AddComponent<TextImpactAnimator>();
                            anim.Play(TextImpactType.WrongChoice);
                        }
                    }
                });
            }
        }

        private void RebuildActionButtons()
        {
            ClearChildren(actionListRoot);
            float scale = OfficeCareerManager.FontScale;
            var actions = _engine.GetAvailableActions();

            foreach (var act in actions)
            {
                var btn = Instantiate(actionButtonPrefab, actionListRoot);
                bool enabled = _engine.IsActionEnabled(act);
                btn.interactable = enabled;

                string costSuffix = string.IsNullOrEmpty(act.cost) ? "" : $" ({act.cost})";
                var lbl = btn.GetComponentInChildren<TMP_Text>();
                if (lbl != null)
                {
                    lbl.text = $"{act.label}{costSuffix}";
                    lbl.fontSize = 28f * scale;
                }

                string capturedId = act.actionID;
                btn.onClick.AddListener(() =>
                {
                    fxController?.PlaySfx("sfx_click");
                    _engine.ExecuteAction(capturedId);
                });
            }
        }

        private void ApplyFontScaleToAll(float scale)
        {
            for (int i = _scaledLogEntries.Count - 1; i >= 0; i--)
            {
                if (_scaledLogEntries[i].txt == null)
                {
                    _scaledLogEntries.RemoveAt(i);
                    continue;
                }
                _scaledLogEntries[i].txt.fontSize = _scaledLogEntries[i].baseSize * scale;
            }

            if (txtRulebookBody != null) txtRulebookBody.fontSize = _baseRuleFontSize * scale;
            if (txtBagLogs != null) txtBagLogs.fontSize = 28f * scale;
            if (txtEndingBody != null) txtEndingBody.fontSize = 30f * scale;
            if (txtEndingFooter != null) txtEndingFooter.fontSize = 27f * scale;
        }

        private void OpenRulebookModal()
        {
            RenderRulebookText();
            modalRulebook.SetActive(true);
            ResetModalScrollTop(modalRulebook);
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
                string mutTag = (isMutated && upg != null && upg.HasHighlighterActive)
                    ? "<color=#B91C1C><b>[오염 의심]</b></color> "
                    : "";

                sb.AppendLine($"<b>{i + 1}.</b> {mutTag}{formatted}\n");
            }

            if (upg != null) sb.Append(upg.BuildTrustCrossCheckFooter(_engine));
            txtRulebookBody.text = sb.ToString();
        }

        private void OpenMapModal()
        {
            if (blueprintMapView != null)
            {
                modalMap.SetActive(true);
                blueprintMapView.RenderMap(_engine, capturedRoomId =>
                {
                    fxController?.PlaySfx("sfx_click");
                    modalMap.SetActive(false);
                    if (_engine.Phase == EnginePhase.AwaitingUi && _engine.PendingUiCommand == "MAP")
                        _engine.CompletePendingUi();
                    _engine.MoveTo(capturedRoomId);
                });
                return;
            }

            if (mapDestListRoot != null)
            {
                ClearChildren(mapDestListRoot);
                float scale = OfficeCareerManager.FontScale;
                var dests = _engine.GetAvailableDestinations();
                foreach (var room in dests)
                {
                    var btn = Instantiate(actionButtonPrefab, mapDestListRoot);
                    int visits = _engine.State.GetVisits(room.roomID);
                    string tag = visits == 0 ? " [미탐색]" : $" [방문 {visits}회]";
                    var lbl = btn.GetComponentInChildren<TMP_Text>();
                    if (lbl != null)
                    {
                        lbl.text = $"{room.name}{tag}";
                        lbl.fontSize = 28f * scale;
                    }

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
            }

            modalMap.SetActive(true);
            ResetModalScrollTop(modalMap);
        }

        private void OpenBagModal()
        {
            ClearChildren(bagItemListRoot);
            var st = _engine.State;
            var bundle = _engine.Bundle;
            float scale = OfficeCareerManager.FontScale;

            foreach (var itemId in st.items)
            {
                if (!bundle.ItemMap.TryGetValue(itemId, out var item)) continue;
                var btn = Instantiate(actionButtonPrefab, bagItemListRoot);
                bool canUse = item.usable == true;
                btn.interactable = canUse;
                var lbl = btn.GetComponentInChildren<TMP_Text>();
                if (lbl != null)
                {
                    lbl.text = canUse ? $"[사용] {item.name} - {item.desc}" : $"{item.name} - {item.desc}";
                    lbl.fontSize = 26f * scale;
                }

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
            ResetModalScrollTop(modalBag);
        }

        private void HandleGameEnded(EndingRow ending)
        {
            fxController?.ExecuteFxList(ending.fx);
            txtEndingTitle.text = $"[{ending.grade}] {ending.title}";
            txtEndingBody.text = ending.body;
            txtEndingFooter.text = $"{ending.lastLine}\n\n{ending.sysText}\n<color=#FDE68A>{ending.resultHint}</color>";
            modalEnding.SetActive(true);
            ResetModalScrollTop(modalEnding);

            FindAnyObjectByType<OfficeUpgradeUIController>()?.OnRunEnded(_engine, ending);
        }

        private void UpdateRoomBackground(string bgKey)
        {
            if (imgBackground == null || _engine == null) return;
            string themeID = _engine.Bundle.themeID;
            string roomID = _engine.State.currentRoom;
            string roomName = _engine.Bundle.RoomMap.TryGetValue(roomID, out var r) ? r.name : roomID;

            Sprite sprite = ResolveThemeSprite($"Themes/{themeID}/BG", bgKey, roomID, roomName);
            imgBackground.sprite = sprite;
            imgBackground.color = Color.white;
            imgBackground.enabled = (sprite != null);
        }

        private Sprite ResolveThemeSprite(string folder, string primaryKey, string roomID, string roomName)
        {
            if (!string.IsNullOrEmpty(primaryKey))
            {
                var exact = LoadSpriteOrTextureFallback($"{folder}/{primaryKey}");
                if (exact != null) return exact;
            }
            if (!string.IsNullOrEmpty(roomID))
            {
                var byRoom = LoadSpriteOrTextureFallback($"{folder}/{roomID}");
                if (byRoom != null) return byRoom;
            }

            var sprites = Resources.LoadAll<Sprite>(folder);
            var textures = Resources.LoadAll<Texture2D>(folder);
            var candidates = new List<Sprite>();

            if (sprites != null) candidates.AddRange(sprites);
            if (textures != null)
            {
                foreach (var tex in textures)
                {
                    bool exists = false;
                    for (int i = 0; i < candidates.Count; i++)
                    {
                        if (candidates[i].name == tex.name) { exists = true; break; }
                    }
                    if (!exists) candidates.Add(WrapTextureAsSprite(folder + "/" + tex.name, tex));
                }
            }

            if (candidates.Count == 0) return null;

            string p = (primaryKey ?? "").ToLowerInvariant();
            string rId = (roomID ?? "").ToLowerInvariant();
            string rNm = (roomName ?? "").ToLowerInvariant();

            foreach (var c in candidates)
            {
                string cn = c.name.ToLowerInvariant();
                if ((!string.IsNullOrEmpty(p) && (cn == p || cn.Contains(p) || p.Contains(cn))) ||
                    (!string.IsNullOrEmpty(rId) && (cn == rId || cn == "bg_" + rId || cn.Contains(rId))))
                    return c;
            }

            foreach (var c in candidates)
            {
                string cn = c.name.ToLowerInvariant();
                if ((rNm.Contains("경비") || rNm.Contains("관제") || rNm.Contains("보안") || rId.Contains("sec")) && (cn.Contains("security") || cn.Contains("control")))
                    return c;
                if ((rNm.Contains("로비") || rNm.Contains("매표") || rNm.Contains("입구") || rId.Contains("lob")) && cn.Contains("lobby"))
                    return c;
                if ((rNm.Contains("터널") || rNm.Contains("심해") || rId.Contains("tun")) && cn.Contains("tunnel"))
                    return c;
                if ((rNm.Contains("수조") || rNm.Contains("전시") || rId.Contains("tank")) && cn.Contains("tank"))
                    return c;
                if ((rNm.Contains("기계") || rNm.Contains("펌프") || rNm.Contains("여과") || rId.Contains("pump")) && cn.Contains("pump"))
                    return c;
                if ((rNm.Contains("복도") || rNm.Contains("현관") || rId.Contains("hall")) && cn.Contains("hallway"))
                    return c;
                if ((rNm.Contains("당직") || rNm.Contains("숙직") || rId.Contains("duty")) && cn.Contains("duty"))
                    return c;
            }

            int idx = Mathf.Abs((roomID ?? "").GetHashCode()) % candidates.Count;
            return candidates[idx];
        }

        private Sprite LoadSpriteOrTextureFallback(string resourcePath)
        {
            var spr = Resources.Load<Sprite>(resourcePath);
            if (spr != null) return spr;

            var tex = Resources.Load<Texture2D>(resourcePath);
            return tex != null ? WrapTextureAsSprite(resourcePath, tex) : null;
        }

        private Sprite WrapTextureAsSprite(string cacheKey, Texture2D tex)
        {
            if (_runtimeSpriteCache.TryGetValue(cacheKey, out var cached) && cached != null)
                return cached;
            var created = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            created.name = tex.name;
            _runtimeSpriteCache[cacheKey] = created;
            return created;
        }

        private void ResetModalScrollTop(GameObject modal)
        {
            if (modal == null) return;
            var fixer = modal.GetComponent<ModalScrollFixer>();
            if (fixer != null)
            {
                fixer.ApplyFixOnce();
                return;
            }
            var scrolls = modal.GetComponentsInChildren<ScrollRect>(true);
            Canvas.ForceUpdateCanvases();
            foreach (var sr in scrolls)
                sr.verticalNormalizedPosition = 1f;
        }

        private void ClearLogs()
        {
            _scaledLogEntries.Clear();
            ClearChildren(logContentRoot);
        }

        private void ClearChildren(Transform root)
        {
            for (int i = root.childCount - 1; i >= 0; i--)
                Destroy(root.GetChild(i).gameObject);
        }
    }
}
