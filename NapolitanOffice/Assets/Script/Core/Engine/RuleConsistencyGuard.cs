using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Napolitan.Core.Data;

namespace Napolitan.Core.Engine
{
    /// <summary>
    /// 현재 회차 인수인계서(State.activeRules)에 기재된 수칙과 무관한
    /// 미출제 수칙/괴담 스크립트가 발생하지 않도록 검증하는 일관성 가드
    /// </summary>
    public static class RuleConsistencyGuard
    {
        private static readonly Regex RuleTokenRegex = new Regex(@"(?:RULE:|MUTATE:)([A-Za-z0-9_\-]+)", RegexOptions.Compiled);

        public static HashSet<string> GetInactiveRuleIds(RunState state, ThemeBundle bundle)
        {
            var inactive = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (state == null || bundle == null || bundle.tables == null || bundle.tables.Rules == null)
                return inactive;

            foreach (var r in bundle.tables.Rules)
            {
                if (string.IsNullOrEmpty(r.ruleID)) continue;
                if (r.category == "FAKE") continue;
                if (!state.activeRules.Contains(r.ruleID) && !state.mutatedRules.Contains(r.ruleID))
                    inactive.Add(r.ruleID);
            }
            return inactive;
        }

        public static bool IsScriptAllowedByActiveRules(ScriptRow script, RunState state, ThemeBundle bundle)
        {
            if (script == null || state == null || bundle == null) return true;
            if (bundle.theme != null && script.scriptID == bundle.theme.startScript) return true;

            var inactive = GetInactiveRuleIds(state, bundle);
            if (inactive.Count == 0) return true;

            if (ContainsInactiveRuleToken(script.cond, inactive)) return false;
            if (ContainsInactiveRuleToken(script.effect, inactive)) return false;

            if (bundle.tables != null && bundle.tables.Rules != null)
            {
                foreach (var rule in bundle.tables.Rules)
                {
                    if (!inactive.Contains(rule.ruleID)) continue;

                    if (!string.IsNullOrEmpty(rule.mutScript) &&
                        string.Equals(rule.mutScript, script.scriptID, StringComparison.OrdinalIgnoreCase))
                        return false;

                    if (MatchesRuleIdentifier(script.scriptID, rule.ruleID))
                        return false;
                }
            }

            return true;
        }

        public static string DrawConsistentScript(PoolDrawer drawer, string poolID, RunState state, ThemeBundle bundle, int maxRetries = 16)
        {
            if (drawer == null || string.IsNullOrEmpty(poolID)) return null;

            for (int i = 0; i < maxRetries; i++)
            {
                string drawnId = drawer.Draw(poolID);
                if (string.IsNullOrEmpty(drawnId)) return null;
                if (bundle != null && bundle.ScriptMap != null && bundle.ScriptMap.TryGetValue(drawnId, out var node))
                {
                    if (IsScriptAllowedByActiveRules(node, state, bundle))
                        return drawnId;
                }
            }
            return null;
        }

        public static List<string> BuildActiveRulePredecessorMemos(RunState state, ThemeBundle bundle, int rankIndex)
        {
            var memos = new List<string>();
            if (state == null || bundle == null || state.activeRules == null || state.activeRules.Count == 0)
            {
                memos.Add("인수인계서에 적힌 항목과 현장 바디캠 기록을 반드시 대조하며 이동하라.");
                return memos;
            }

            memos.Add("육안으로 멀쩡해 보여도 바디캠 화면을 꾹 눌러 야간투시(NVG)로 확인해. 인영이 잡히면 증거 사진으로 남는다.");

            int maxMemos = rankIndex >= 3 ? 3 : (rankIndex >= 1 ? 2 : 1);
            int added = 0;

            for (int i = 0; i < state.activeRules.Count && added < maxMemos; i++)
            {
                string rId = state.activeRules[i];
                if (!bundle.RuleMap.TryGetValue(rId, out var rule)) continue;

                int ruleNum = i + 1;
                if (rule.mutType != "NONE")
                {
                    memos.Add($"인수인계서 {ruleNum}번 수칙은 근무 도중 슬쩍 바뀔 수 있다. 처음 읽은 문장과 달라졌는지 꼭 다시 확인해.");
                    added++;
                }
                else if (added == 0)
                {
                    string snippet = rule.text != null && rule.text.Length > 26
                        ? rule.text.Substring(0, 26) + "..."
                        : (rule.text ?? "");
                    memos.Add($"이번 근무 핵심은 {ruleNum}번 수칙(\"{snippet}\")이다. 이 조항만큼은 절대 어기지 마.");
                    added++;
                }
            }

            return memos;
        }

        public static string BuildActiveRuleAnomalyClue(RunState state, ThemeBundle bundle, string roomName, int visits)
        {
            string ruleRef = "인수인계서 기재 수칙";
            if (state != null && state.activeRules != null && state.activeRules.Count > 0)
            {
                int idx = Math.Abs((roomName ?? "").GetHashCode()) % state.activeRules.Count;
                ruleRef = $"인수인계서 {idx + 1}번 수칙";
            }

            if (visits >= 2)
                return $"[{roomName}] 재방문 구역에서 검은 인영 녹화됨 — {ruleRef} 관련 이상 신호 재포착.";

            return $"[{roomName}] 바디캠 야간투시 화면에 특징 없는 검은 인영 녹화됨 — {ruleRef} 교차 확인 필요.";
        }

        private static bool ContainsInactiveRuleToken(string expr, HashSet<string> inactive)
        {
            if (string.IsNullOrEmpty(expr)) return false;
            var matches = RuleTokenRegex.Matches(expr);
            foreach (Match m in matches)
            {
                string id = m.Groups[1].Value;
                if (inactive.Contains(id)) return true;
            }
            return false;
        }

        private static bool MatchesRuleIdentifier(string scriptId, string ruleId)
        {
            if (string.IsNullOrEmpty(scriptId) || string.IsNullOrEmpty(ruleId)) return false;
            string s = scriptId.ToUpperInvariant();
            string r = ruleId.ToUpperInvariant();

            if (s == r || s.EndsWith("_" + r) || s.Contains("_" + r + "_") || s.StartsWith(r + "_"))
                return true;

            return false;
        }
    }
}
