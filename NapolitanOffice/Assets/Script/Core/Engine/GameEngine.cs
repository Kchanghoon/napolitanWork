using System;
using System.Collections.Generic;
using System.Linq;
using Napolitan.Core.Data;
using Napolitan.Core.DSL;

namespace Napolitan.Core.Engine
{
    public enum EnginePhase
    {
        Idle,               // 플레이어 행동/이동 입력 대기
        AwaitingChoice,     // ENCOUNTER 선택지 입력 대기
        AwaitingUi,         // UI:RULEBOOK / UI:MAP 팝업 닫힘 대기
        Ended               // 엔딩 도달
    }

    public class RenderedTextLine
    {
        public string Style;    // NARR, SYSTEM, LOG, CUT, CHOICE_RESULT
        public string Text;
        public List<string> Fx;
    }

    public class GameEngine
    {
        public ThemeBundle Bundle { get; }
        public RunState State { get; private set; }
        public EnginePhase Phase { get; private set; } = EnginePhase.Idle;

        public ScriptRow CurrentScript { get; private set; }
        public List<ChoiceRow> CurrentChoices { get; private set; } = new List<ChoiceRow>();
        public EndingRow ReachedEnding { get; private set; }
        public string PendingUiCommand { get; private set; }

        // UI 및 봇 시뮬레이터가 구독할 출력 이벤트
        public event Action<RenderedTextLine> OnTextOutput;
        public event Action<string> OnRuleMutated;     // 변질된 ruleID 전달
        public event Action<EndingRow> OnGameEnded;
        public event Action OnStateUpdated;

        private Random _rng;
        private PoolDrawer _drawer;
        private string _queuedEndingId;

        // 노드 실행 후 이어질 대기열 (Continuations)
        private readonly Queue<Action> _postNodeQueue = new Queue<Action>();

        public GameEngine(ThemeBundle bundle)
        {
            Bundle = bundle;
        }

        // ─────────────────────────────────────────────────────────────
        // 1. 게임 시작 & 세이브 복원
        // ─────────────────────────────────────────────────────────────
        public void StartNewGame(int? customSeed = null)
        {
            int seed = customSeed ?? Environment.TickCount;
            _rng = new Random(seed);
            State = new RunState(Bundle, seed);
            _drawer = new PoolDrawer(Bundle, State, _rng);
            Phase = EnginePhase.Idle;
            _queuedEndingId = null;
            ReachedEnding = null;
            _postNodeQueue.Clear();

            RollInitialRules();
            OnStateUpdated?.Invoke();

            // startScript 재생
            PlayScriptById(Bundle.theme.startScript);
        }

        public void LoadFromSave(RunState savedState)
        {
            State = savedState;
            _rng = new Random(savedState.seed + savedState.moves * 31 + savedState.seen.Count);
            _drawer = new PoolDrawer(Bundle, State, _rng);
            Phase = EnginePhase.Idle;
            OnStateUpdated?.Invoke();
        }

        private void RollInitialRules()
        {
            var cfg = Bundle.theme;
            var fixedRules = Bundle.tables.Rules.Where(r => r.category == "FIXED").Select(r => r.ruleID).ToList();
            var poolRules = Bundle.tables.Rules.Where(r => r.category == "POOL").ToList();

            List<RuleRow> chosenPool = null;
            for (int attempt = 0; attempt < 2000; attempt++)
            {
                var shuffled = poolRules.OrderBy(_ => _rng.Next()).Take(cfg.randomCount).ToList();

                // 슬롯 상한 검사
                var slotCounts = new Dictionary<string, int>();
                bool slotOk = true;
                foreach (var r in shuffled)
                {
                    if (string.IsNullOrEmpty(r.slot)) continue;
                    slotCounts[r.slot] = slotCounts.GetValueOrDefault(r.slot, 0) + 1;
                    int cap = (cfg.slotCaps != null && cfg.slotCaps.TryGetValue(r.slot, out int c)) ? c : 1;
                    if (slotCounts[r.slot] > cap) { slotOk = false; break; }
                }
                if (!slotOk) continue;

                // SILENT + MISTAKE>=1 최소 포함 수 검사
                int s1Count = shuffled.Count(r =>
                    r.mutType == "SILENT" &&
                    (r.mutCond ?? "").Replace(" ", "") == "MISTAKE>=1");
                if (s1Count < cfg.minSilentS1) continue;

                chosenPool = shuffled;
                break;
            }

            if (chosenPool == null)
                chosenPool = poolRules.Take(cfg.randomCount).ToList();

            var combined = new List<string>(fixedRules);
            combined.AddRange(chosenPool.Select(r => r.ruleID));

            // 출제 수칙 순서 섞기
            State.activeRules = combined.OrderBy(_ => _rng.Next()).ToList();
        }

        // ─────────────────────────────────────────────────────────────
        // 2. 플레이어 액션 API (이동 / 행동 / 아이템 / 선택지 / UI 완료)
        // ─────────────────────────────────────────────────────────────
        public List<RoomRow> GetAvailableDestinations()
        {
            if (!Bundle.RoomMap.TryGetValue(State.currentRoom, out var curRoom) || curRoom.connections == null)
                return new List<RoomRow>();

            bool hasFullMap = State.items.Any(id =>
                Bundle.ItemMap.TryGetValue(id, out var it) && it.mapReveal == "FULL");

            var result = new List<RoomRow>();
            foreach (var nextId in curRoom.connections)
            {
                if (!Bundle.RoomMap.TryGetValue(nextId, out var nextRoom)) continue;
                if (nextRoom.layer == "HIDDEN" && !hasFullMap && !CondEvaluator.Evaluate(nextRoom.enterCond, State, Bundle))
                    continue;
                if (!CondEvaluator.Evaluate(nextRoom.enterCond, State, Bundle))
                    continue;
                result.Add(nextRoom);
            }
            return result;
        }

        public List<ActionRow> GetAvailableActions()
        {
            if (!Bundle.RoomActionsMap.TryGetValue(State.currentRoom, out var actions))
                return new List<ActionRow>();

            var visible = new List<ActionRow>();
            foreach (var a in actions)
            {
                if (a.repeat == "ONCE" && State.onceUsedActions.Contains(a.actionID))
                    continue;
                if (!CondEvaluator.Evaluate(a.showCond, State, Bundle))
                    continue;
                visible.Add(a);
            }
            return visible;
        }

        public bool IsActionEnabled(ActionRow action)
        {
            return CondEvaluator.Evaluate(action.enableCond, State, Bundle);
        }

        /// <summary>
        /// 이동 턴 실행 (설계서 A-1 3항 10단계 파이프라인)
        /// </summary>
        public void MoveTo(string targetRoomID)
        {
            if (Phase != EnginePhase.Idle) return;

            bool isFirstVisit = State.GetVisits(targetRoomID) == 0;
            State.moves += 1;
            State.routeN = isFirstVisit ? 0 : State.routeN + 1;
            State.time += Bundle.theme.moveTime;
            State.currentRoom = targetRoomID;
            State.visits[targetRoomID] = State.GetVisits(targetRoomID) + 1;

            OnStateUpdated?.Invoke();

            // 5단계: 이동 이벤트 (MOVE_RULE 우선, 아니면 재방문 Route 테이블)
            _postNodeQueue.Clear();
            _postNodeQueue.Enqueue(() => Step6_EnterMutationsAndNarrative(targetRoomID));

            bool isMoveRuleTurn = Bundle.theme.moveRuleAt != null && Bundle.theme.moveRuleAt.Contains(State.moves);
            if (isMoveRuleTurn)
            {
                var moveRuleNode = Bundle.tables.Scripts.FirstOrDefault(s =>
                    s.trigger == "MOVE_RULE" &&
                    !State.seen.Contains(s.scriptID) &&
                    RuleConsistencyGuard.IsScriptAllowedByActiveRules(s, State, Bundle) &&
                    CondEvaluator.Evaluate(s.cond, State, Bundle));

                if (moveRuleNode != null)
                {
                    if (State.routeN >= 4)
                        ApplyRouteCostOnly();

                    PlayScriptNode(moveRuleNode);
                    return;
                }
            }

            if (!isFirstVisit && Bundle.tables.Route.Count > 0)
            {
                int idx = Math.Min(State.routeN, Bundle.tables.Route.Count) - 1;
                if (idx >= 0)
                {
                    var routeRow = Bundle.tables.Route[idx];
                    if (routeRow.warn == true)
                        TriggerHook("ROUTE_WARN");

                    if (routeRow.cost > 0)
                    {
                        State.ap = Math.Max(0, State.ap - routeRow.cost);
                        State.lastSystemValue = routeRow.cost;
                        TriggerHook("ROUTE_COST");
                        if (CheckCheckpoint()) return;
                    }

                    if (_rng.Next(100) < routeRow.chance && !string.IsNullOrEmpty(routeRow.poolID))
                    {
                        string drawnId = RuleConsistencyGuard.DrawConsistentScript(_drawer, routeRow.poolID, State, Bundle);
                        if (!string.IsNullOrEmpty(drawnId))
                        {
                            PlayScriptById(drawnId);
                            return;
                        }
                    }
                }
            }

            DrainNextStep();
        }

        private void ApplyRouteCostOnly()
        {
            if (Bundle.tables.Route.Count == 0) return;
            int idx = Math.Min(State.routeN, Bundle.tables.Route.Count) - 1;
            if (idx < 0) return;
            int cost = Bundle.tables.Route[idx].cost;
            if (cost > 0)
            {
                State.ap = Math.Max(0, State.ap - cost);
                State.lastSystemValue = cost;
                TriggerHook("ROUTE_COST");
            }
        }

        private void Step6_EnterMutationsAndNarrative(string roomID)
        {
            // 6단계: 진입 변질 검사 (ENTER:방 조건이 이 순간만 참)
            State.justEnteredRoom = roomID;
            CheckRuleMutations(enterContext: true);
            State.justEnteredRoom = null;

            if (CheckCheckpoint()) return;

            // 7단계: 진입 서술 (priority 가장 큰 1개)
            _postNodeQueue.Enqueue(() => Step8_MoveEndAndGlobal());

            var enterNode = Bundle.tables.Scripts
                .Where(s => s.trigger == "ENTER" && s.roomID == roomID && RuleConsistencyGuard.IsScriptAllowedByActiveRules(s, State, Bundle) && CondEvaluator.Evaluate(s.cond, State, Bundle))
                .OrderByDescending(s => s.priority ?? 0)
                .FirstOrDefault();

            if (enterNode != null)
            {
                PlayScriptNode(enterNode);
            }
            else
            {
                if (Bundle.RoomMap.TryGetValue(roomID, out var room) && !string.IsNullOrEmpty(room.shortDesc))
                {
                    EmitText("NARR", room.shortDesc, null);
                }
                DrainNextStep();
            }
        }

        private void Step8_MoveEndAndGlobal()
        {
            // 8단계: MOVE_END 훅 (물 자국 문장 등)
            TriggerHook("MOVE_END");
            if (CheckCheckpoint()) return;

            // 9단계: GLOBAL 검사 후 10단계 대기 전환
            RunGlobalChecks(() =>
            {
                Phase = EnginePhase.Idle;
                OnStateUpdated?.Invoke();
            });
        }

        /// <summary>
        /// 행동 턴 실행 (설계서 A-1 4항)
        /// </summary>
        public void ExecuteAction(string actionID)
        {
            if (Phase != EnginePhase.Idle) return;
            if (!Bundle.ActionMap.TryGetValue(actionID, out var action)) return;
            if (!IsActionEnabled(action)) return;

            if (action.repeat == "ONCE")
                State.onceUsedActions.Add(actionID);

            if (!string.IsNullOrEmpty(action.cost))
            {
                ApplyEffects(action.cost);
                if (CheckCheckpoint()) return;
            }

            _postNodeQueue.Clear();
            _postNodeQueue.Enqueue(() =>
            {
                RunGlobalChecks(() =>
                {
                    Phase = EnginePhase.Idle;
                    OnStateUpdated?.Invoke();
                });
            });

            PlayFirstMatch(action.scripts);
        }

        /// <summary>
        /// 인벤토리 아이템 사용
        /// </summary>
        public void UseItem(string itemID)
        {
            if (Phase != EnginePhase.Idle) return;
            if (!State.items.Contains(itemID)) return;
            if (!Bundle.ItemMap.TryGetValue(itemID, out var item) || item.usable != true) return;

            if (!string.IsNullOrEmpty(item.useEffect))
                ApplyEffects(item.useEffect);

            if (item.consumeOnUse == true)
                State.items.Remove(itemID);

            OnStateUpdated?.Invoke();
            if (CheckCheckpoint()) return;

            RunGlobalChecks(() =>
            {
                Phase = EnginePhase.Idle;
                OnStateUpdated?.Invoke();
            });
        }

        /// <summary>
        /// ENCOUNTER 선택지 선택 처리
        /// </summary>
        public void SelectChoice(string choiceID)
        {
            if (Phase != EnginePhase.AwaitingChoice) return;
            var choice = CurrentChoices.FirstOrDefault(c => c.choiceID == choiceID);
            if (choice == null) return;

            State.seen.Add(choice.choiceID);

            // 결과 서술(+Appends) 출력
            string resultFormatted = ComposeTextWithAppends(choice.choiceID, choice.resultText);
            if (!string.IsNullOrEmpty(resultFormatted))
                EmitText("CHOICE_RESULT", resultFormatted, null);

            if (!string.IsNullOrEmpty(choice.effect))
                ApplyEffects(choice.effect);

            OnStateUpdated?.Invoke();
            if (CheckCheckpoint()) return;

            if (choice.flow == "RETURN")
            {
                // 선택한 항목을 숨기고 같은 선택지 다시 표시
                CurrentChoices.RemoveAll(c => c.choiceID == choiceID);
                if (CurrentChoices.Count > 0)
                {
                    Phase = EnginePhase.AwaitingChoice;
                    OnStateUpdated?.Invoke();
                    return;
                }
            }

            CurrentChoices.Clear();
            Phase = EnginePhase.Idle;
            PlayFirstMatch(choice.next);
        }

        /// <summary>
        /// UI:RULEBOOK / UI:MAP 팝업을 플레이어가 닫았을 때 호출
        /// </summary>
        public void CompletePendingUi()
        {
            if (Phase != EnginePhase.AwaitingUi) return;
            PendingUiCommand = null;
            Phase = EnginePhase.Idle;

            var finishedNode = CurrentScript;
            if (finishedNode != null)
                ContinueAfterNode(finishedNode);
            else
                DrainNextStep();
        }

        // ─────────────────────────────────────────────────────────────
        // 3. 노드 재생 및 흐름 제어 (PlayNode)
        // ─────────────────────────────────────────────────────────────
        private void PlayFirstMatch(List<string> candidates)
        {
            if (candidates != null)
            {
                foreach (var sid in candidates)
                {
                    if (!Bundle.ScriptMap.TryGetValue(sid, out var node)) continue;
                    if (RuleConsistencyGuard.IsScriptAllowedByActiveRules(node, State, Bundle) && CondEvaluator.Evaluate(node.cond, State, Bundle))
                    {
                        PlayScriptNode(node);
                        return;
                    }
                }
            }
            DrainNextStep();
        }

        public void PlayScriptById(string scriptID)
        {
            if (string.IsNullOrEmpty(scriptID) || !Bundle.ScriptMap.TryGetValue(scriptID, out var node))
            {
                DrainNextStep();
                return;
            }
            PlayScriptNode(node);
        }

        private void PlayScriptNode(ScriptRow node)
        {
            CurrentScript = node;
            State.seen.Add(node.scriptID);

            if (node.kind != "SILENT")
            {
                string composed = ComposeTextWithAppends(node.scriptID, node.text);
                if (!string.IsNullOrEmpty(composed))
                    EmitText(node.kind, composed, node.fx);
            }

            bool waitUi = false;
            if (!string.IsNullOrEmpty(node.effect))
            {
                waitUi = ApplyEffects(node.effect);
            }

            OnStateUpdated?.Invoke();
            if (CheckCheckpoint()) return;

            if (waitUi)
            {
                Phase = EnginePhase.AwaitingUi;
                OnStateUpdated?.Invoke();
                return;
            }

            ContinueAfterNode(node);
        }

        private void ContinueAfterNode(ScriptRow node)
        {
            // 선택지가 있는 노드(ENCOUNTER) 처리
            if (Bundle.ScriptChoicesMap.TryGetValue(node.scriptID, out var allChoices) && allChoices.Count > 0)
            {
                var visible = allChoices
                    .Where(c => CondEvaluator.Evaluate(c.showCond, State, Bundle))
                    .ToList();

                if (visible.Count > 0)
                {
                    bool shouldShuffle = node.shuffle ?? true;
                    CurrentChoices = shouldShuffle
                        ? visible.OrderBy(_ => _rng.Next()).ToList()
                        : visible;

                    Phase = EnginePhase.AwaitingChoice;
                    OnStateUpdated?.Invoke();
                    return;
                }
            }

            // DRAW 효과가 있는 경우 추첨된 노드로 흐름 이동
            if (!string.IsNullOrEmpty(node.effect) && node.effect.Contains("DRAW:"))
            {
                var drawOp = EffectParser.Parse(node.effect).FirstOrDefault(o => o.Type == EffectType.Draw);
                if (!string.IsNullOrEmpty(drawOp.TargetId))
                {
                    string drawnId = RuleConsistencyGuard.DrawConsistentScript(_drawer, drawOp.TargetId, State, Bundle);
                    PlayScriptById(drawnId);
                    return;
                }
            }

            // 일반 next first-match
            PlayFirstMatch(node.next);
        }

        private void DrainNextStep()
        {
            if (_postNodeQueue.Count > 0)
            {
                var nextAction = _postNodeQueue.Dequeue();
                nextAction?.Invoke();
            }
            else
            {
                Phase = EnginePhase.Idle;
                OnStateUpdated?.Invoke();
            }
        }

        private void RunGlobalChecks(Action onComplete)
        {
            var globalNode = Bundle.tables.Scripts
                .Where(s => s.trigger == "GLOBAL" && RuleConsistencyGuard.IsScriptAllowedByActiveRules(s, State, Bundle) && CondEvaluator.Evaluate(s.cond, State, Bundle))
                .OrderByDescending(s => s.priority ?? 0)
                .FirstOrDefault();

            if (globalNode != null)
            {
                _postNodeQueue.Enqueue(() => RunGlobalChecks(onComplete));
                PlayScriptNode(globalNode);
            }
            else
            {
                onComplete?.Invoke();
            }
        }

        // ─────────────────────────────────────────────────────────────
        // 4. 효과식 적용, 실수 처리, 변질 및 체크포인트
        // ─────────────────────────────────────────────────────────────
        private bool ApplyEffects(string effectStr)
        {
            bool triggeredUiWait = false;
            var ops = EffectParser.Parse(effectStr);

            foreach (var op in ops)
            {
                switch (op.Type)
                {
                    case EffectType.ApAdd:
                        State.ap = Math.Min(Bundle.theme.apMax, State.ap + op.Amount);
                        break;
                    case EffectType.ApSub:
                        State.ap = Math.Max(0, State.ap - op.Amount);
                        break;
                    case EffectType.TimeAdd:
                        State.time += op.Amount;
                        break;
                    case EffectType.MistakeAdd:
                        for (int i = 0; i < op.Amount; i++)
                            HandleSingleMistake();
                        break;
                    case EffectType.Give:
                        State.items.Add(op.TargetId);
                        break;
                    case EffectType.Take:
                        State.items.Remove(op.TargetId);
                        break;
                    case EffectType.Log:
                        State.logs.Add(op.TargetId);
                        if (Bundle.TagMap.TryGetValue(op.TargetId, out var tag) && !string.IsNullOrEmpty(tag.toast))
                            EmitText("SYSTEM", $"📋 {tag.toast}", null);
                        break;
                    case EffectType.SetFlag:
                        State.flags.Add(op.TargetId);
                        break;
                    case EffectType.ClearFlag:
                        State.flags.Remove(op.TargetId);
                        break;
                    case EffectType.StatusAdd:
                        State.status[op.TargetId] = State.GetStatus(op.TargetId) + 1;
                        break;
                    case EffectType.StatusSub:
                        State.status[op.TargetId] = Math.Max(0, State.GetStatus(op.TargetId) - 1);
                        break;
                    case EffectType.End:
                        _queuedEndingId = op.TargetId;
                        break;
                    case EffectType.Mutate:
                        MutateRule(op.TargetId);
                        break;
                    case EffectType.Ui:
                        PendingUiCommand = op.TargetId;
                        triggeredUiWait = true;
                        break;
                }
            }
            return triggeredUiWait;
        }

        private void HandleSingleMistake()
        {
            State.mistake += 1;
            var penalties = Bundle.theme.mistakePenalty;
            int idx = Math.Min(State.mistake, penalties.Count) - 1;
            int penalty = idx >= 0 ? penalties[idx] : 0;

            State.ap = Math.Max(0, State.ap - penalty);
            State.lastSystemValue = penalty;

            TriggerHook("MISTAKE");
            CheckRuleMutations(enterContext: false);
        }

        private void CheckRuleMutations(bool enterContext)
        {
            foreach (var rule in Bundle.tables.Rules)
            {
                if (rule.mutType == "NONE" || string.IsNullOrEmpty(rule.mutCond)) continue;
                if (State.mutatedRules.Contains(rule.ruleID)) continue;

                // 출제된 수칙이거나 FAKE 카테고리인 경우만 대상
                if (rule.category != "FAKE" && !State.activeRules.Contains(rule.ruleID)) continue;

                bool hasEnterToken = rule.mutCond.Contains("ENTER:");
                if (enterContext != hasEnterToken) continue;

                if (CondEvaluator.Evaluate(rule.mutCond, State, Bundle))
                {
                    MutateRule(rule.ruleID);
                }
            }
        }

        private void MutateRule(string ruleID)
        {
            if (State.mutatedRules.Contains(ruleID)) return;
            State.mutatedRules.Add(ruleID);

            if (!Bundle.RuleMap.TryGetValue(ruleID, out var rule)) return;

            if (rule.category == "FAKE" && !State.activeRules.Contains(ruleID))
                State.activeRules.Add(ruleID);

            OnRuleMutated?.Invoke(ruleID);

            // SILENT 변질은 무음 교체, 그 외는 전용 mutScript 또는 MUTATE_LOUD 훅 재생
            if (rule.mutType != "SILENT")
            {
                if (!string.IsNullOrEmpty(rule.mutScript) && Bundle.ScriptMap.TryGetValue(rule.mutScript, out var ms))
                {
                    EmitText(ms.kind, TextFormatter.Format(ms.text, State, Bundle), ms.fx);
                }
                else
                {
                    TriggerHook("MUTATE_LOUD");
                }
            }
        }

        private void TriggerHook(string hookName)
        {
            var hookNodes = Bundle.tables.Scripts
                .Where(s => s.trigger == "HOOK" && s.hook == hookName && RuleConsistencyGuard.IsScriptAllowedByActiveRules(s, State, Bundle) && CondEvaluator.Evaluate(s.cond, State, Bundle))
                .OrderByDescending(s => s.priority ?? 0)
                .ToList();

            foreach (var hn in hookNodes)
            {
                State.seen.Add(hn.scriptID);
                if (hn.kind != "SILENT")
                {
                    string txt = ComposeTextWithAppends(hn.scriptID, hn.text);
                    if (!string.IsNullOrEmpty(txt))
                        EmitText(hn.kind, txt, hn.fx);
                }
                if (!string.IsNullOrEmpty(hn.effect))
                {
                    // DRAW 효과가 있는 훅 (예: THR_WET_HOOK)
                    if (hn.effect.Contains("DRAW:"))
                    {
                        var drawOp = EffectParser.Parse(hn.effect).FirstOrDefault(o => o.Type == EffectType.Draw);
                        string drawnId = RuleConsistencyGuard.DrawConsistentScript(_drawer, drawOp.TargetId, State, Bundle);
                        if (!string.IsNullOrEmpty(drawnId) && Bundle.ScriptMap.TryGetValue(drawnId, out var dn))
                        {
                            EmitText(dn.kind, TextFormatter.Format(dn.text, State, Bundle), dn.fx);
                        }
                    }
                    else
                    {
                        ApplyEffects(hn.effect);
                    }
                }
            }
        }

        private bool CheckCheckpoint()
        {
            if (Phase == EnginePhase.Ended) return true;

            EndingRow ending = null;
            if (!string.IsNullOrEmpty(_queuedEndingId))
            {
                Bundle.EndingMap.TryGetValue(_queuedEndingId, out ending);
            }
            else
            {
                ending = Bundle.tables.Endings
                    .Where(e => !string.IsNullOrEmpty(e.autoCond) && CondEvaluator.Evaluate(e.autoCond, State, Bundle))
                    .OrderBy(e => e.order)
                    .FirstOrDefault();
            }

            if (ending != null)
            {
                ReachedEnding = ending;
                Phase = EnginePhase.Ended;
                OnGameEnded?.Invoke(ending);
                OnStateUpdated?.Invoke();
                return true;
            }
            return false;
        }

        private string ComposeTextWithAppends(string targetID, string baseText)
        {
            var lines = new List<string>();
            if (Bundle.TargetAppendsMap.TryGetValue(targetID, out var appends))
            {
                foreach (var ap in appends.Where(a => a.position == "PRE" && CondEvaluator.Evaluate(a.cond, State, Bundle)))
                    lines.Add(TextFormatter.Format(ap.text, State, Bundle));
            }

            if (!string.IsNullOrEmpty(baseText))
                lines.Add(TextFormatter.Format(baseText, State, Bundle));

            if (Bundle.TargetAppendsMap.TryGetValue(targetID, out appends))
            {
                foreach (var ap in appends.Where(a => a.position == "POST" && CondEvaluator.Evaluate(a.cond, State, Bundle)))
                    lines.Add(TextFormatter.Format(ap.text, State, Bundle));
            }

            return string.Join("\n", lines);
        }

        private void EmitText(string style, string text, List<string> fx)
        {
            OnTextOutput?.Invoke(new RenderedTextLine
            {
                Style = style,
                Text = text,
                Fx = fx
            });
        }
    }
}