using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Napolitan.Core.Data;
using Napolitan.Core.Engine;

namespace Napolitan.Core.DSL
{
    public static class CondEvaluator
    {
        private enum TokType { Op, Time, Num, Id, LParen, RParen, Not, And, Or, Colon, End }

        private readonly struct Token
        {
            public readonly TokType Type;
            public readonly string StrVal;
            public readonly int IntVal;

            public Token(TokType type, string strVal = "", int intVal = 0)
            {
                Type = type;
                StrVal = strVal;
                IntVal = intVal;
            }
        }

        private static readonly Regex TokenRegex = new Regex(
            @"\G\s*(?:(>=|<=|==|!=|>|<)|(\d{1,2}:\d{2})|(\d+)|([A-Z][A-Z0-9_]*)|(.))",
            RegexOptions.Compiled);

        private static readonly HashSet<string> CondVars = new HashSet<string>
        {
            "AP", "TIME", "MISTAKE", "MOVES", "ROUTE_N"
        };

        private static readonly HashSet<string> CondFuncs = new HashSet<string>
        {
            "HAS", "LOG", "FLAG", "STATUS", "VISITS", "IN", "ENTER", "SEEN", "RULE", "MUT", "POOL"
        };

        private static readonly HashSet<string> CmpAllowedFuncs = new HashSet<string>
        {
            "STATUS", "VISITS", "POOL"
        };

        public static bool Evaluate(string expr, RunState state, ThemeBundle bundle)
        {
            if (string.IsNullOrWhiteSpace(expr))
                return true;

            var tokens = Tokenize(expr);
            int pos = 0;
            bool result = ParseOr(tokens, ref pos, state, bundle);

            if (tokens[pos].Type != TokType.End)
                throw new Exception($"[CondEvaluator] 조건식 끝에 남는 토큰: '{tokens[pos].StrVal}' in '{expr}'");

            return result;
        }

        private static List<Token> Tokenize(string src)
        {
            var list = new List<Token>();
            int pos = 0;
            src = src.Trim();

            while (pos < src.Length)
            {
                var m = TokenRegex.Match(src, pos);
                if (!m.Success)
                    throw new Exception($"[CondEvaluator] 해석 불가 문자: {src.Substring(pos)}");

                pos = m.Index + m.Length;

                if (m.Groups[1].Success) list.Add(new Token(TokType.Op, m.Groups[1].Value));
                else if (m.Groups[2].Success) list.Add(new Token(TokType.Time, m.Groups[2].Value, ParseTimeToMinutes(m.Groups[2].Value)));
                else if (m.Groups[3].Success) list.Add(new Token(TokType.Num, m.Groups[3].Value, int.Parse(m.Groups[3].Value)));
                else if (m.Groups[4].Success) list.Add(new Token(TokType.Id, m.Groups[4].Value));
                else if (m.Groups[5].Success)
                {
                    char ch = m.Groups[5].Value[0];
                    if (char.IsWhiteSpace(ch)) continue;
                    switch (ch)
                    {
                        case '(': list.Add(new Token(TokType.LParen, "(")); break;
                        case ')': list.Add(new Token(TokType.RParen, ")")); break;
                        case '!': list.Add(new Token(TokType.Not, "!")); break;
                        case '&': list.Add(new Token(TokType.And, "&")); break;
                        case '|': list.Add(new Token(TokType.Or, "|")); break;
                        case ':': list.Add(new Token(TokType.Colon, ":")); break;
                        default: throw new Exception($"[CondEvaluator] 허용되지 않는 문자 '{ch}' in '{src}'");
                    }
                }
            }

            list.Add(new Token(TokType.End));
            return list;
        }

        private static bool ParseOr(List<Token> toks, ref int pos, RunState st, ThemeBundle b)
        {
            bool left = ParseAnd(toks, ref pos, st, b);
            while (toks[pos].Type == TokType.Or)
            {
                pos++;
                bool right = ParseAnd(toks, ref pos, st, b);
                left = left || right; // 단락 평가(Short-circuit) 대신 구문 검증을 위해 끝까지 파싱
            }
            return left;
        }

        private static bool ParseAnd(List<Token> toks, ref int pos, RunState st, ThemeBundle b)
        {
            bool left = ParseUnary(toks, ref pos, st, b);
            while (toks[pos].Type == TokType.And)
            {
                pos++;
                bool right = ParseUnary(toks, ref pos, st, b);
                left = left && right;
            }
            return left;
        }

        private static bool ParseUnary(List<Token> toks, ref int pos, RunState st, ThemeBundle b)
        {
            if (toks[pos].Type == TokType.Not)
            {
                pos++;
                return !ParseUnary(toks, ref pos, st, b);
            }
            if (toks[pos].Type == TokType.LParen)
            {
                pos++;
                bool val = ParseOr(toks, ref pos, st, b);
                if (toks[pos].Type != TokType.RParen)
                    throw new Exception("[CondEvaluator] 닫는 괄호 ')' 누락");
                pos++;
                return val;
            }
            return ParseAtom(toks, ref pos, st, b);
        }

        private static bool ParseAtom(List<Token> toks, ref int pos, RunState st, ThemeBundle b)
        {
            if (toks[pos].Type != TokType.Id)
                throw new Exception($"[CondEvaluator] 식별자가 필요하지만 '{toks[pos].StrVal}' 발견");

            string name = toks[pos++].StrVal;

            if (name == "TRUE") return true;
            if (name == "FALSE") return false;

            if (CondVars.Contains(name))
            {
                if (toks[pos].Type != TokType.Op)
                    throw new Exception($"[CondEvaluator] {name} 뒤에 비교연산자 필요");
                string op = toks[pos++].StrVal;

                int targetVal;
                if (name == "TIME")
                {
                    if (toks[pos].Type != TokType.Time)
                        throw new Exception("[CondEvaluator] TIME 비교값은 HH:MM 형식이어야 함");
                    targetVal = toks[pos++].IntVal;
                }
                else
                {
                    if (toks[pos].Type != TokType.Num)
                        throw new Exception($"[CondEvaluator] {name} 비교값은 정수여야 함");
                    targetVal = toks[pos++].IntVal;
                }

                int currentVal = name switch
                {
                    "AP" => st.ap,
                    "TIME" => st.time,
                    "MISTAKE" => st.mistake,
                    "MOVES" => st.moves,
                    "ROUTE_N" => st.routeN,
                    _ => 0
                };
                return Compare(currentVal, op, targetVal);
            }

            if (CondFuncs.Contains(name))
            {
                if (toks[pos].Type != TokType.Colon)
                    throw new Exception($"[CondEvaluator] {name} 뒤에 ':' 필요");
                pos++;

                if (toks[pos].Type != TokType.Id)
                    throw new Exception($"[CondEvaluator] {name}: 뒤에 대상 ID 필요");
                string arg = toks[pos++].StrVal;

                string op = ">=";
                int targetVal = 1;
                bool hasExplicitCmp = false;

                if (toks[pos].Type == TokType.Op)
                {
                    if (!CmpAllowedFuncs.Contains(name))
                        throw new Exception($"[CondEvaluator] {name}: 는 비교연산을 사용할 수 없음");
                    op = toks[pos++].StrVal;
                    if (toks[pos].Type != TokType.Num)
                        throw new Exception($"[CondEvaluator] {name} 비교값은 정수여야 함");
                    targetVal = toks[pos++].IntVal;
                    hasExplicitCmp = true;
                }

                return name switch
                {
                    "HAS" => st.items.Contains(arg),
                    "LOG" => st.logs.Contains(arg),
                    "FLAG" => st.flags.Contains(arg),
                    "IN" => st.currentRoom == arg,
                    "ENTER" => st.justEnteredRoom == arg,
                    "SEEN" => st.seen.Contains(arg),
                    "RULE" => st.activeRules.Contains(arg),
                    "MUT" => st.mutatedRules.Contains(arg),
                    "STATUS" => Compare(st.GetStatus(arg), hasExplicitCmp ? op : ">=", hasExplicitCmp ? targetVal : 1),
                    "VISITS" => Compare(st.GetVisits(arg), hasExplicitCmp ? op : ">=", hasExplicitCmp ? targetVal : 1),
                    "POOL" => Compare(CountAvailablePoolEntries(arg, st, b), hasExplicitCmp ? op : ">=", hasExplicitCmp ? targetVal : 1),
                    _ => false
                };
            }

            throw new Exception($"[CondEvaluator] 알 수 없는 조건 이름 '{name}'");
        }

        /// <summary>
        /// 풀(Pool)에서 현재 조건(cond)을 만족하는 유효 후보 수를 재귀적으로 계산
        /// </summary>
        public static int CountAvailablePoolEntries(string poolID, RunState st, ThemeBundle bundle)
        {
            if (bundle == null || !bundle.PoolEntriesMap.TryGetValue(poolID, out var entries))
                return 0;

            int validCount = 0;
            foreach (var entry in entries)
            {
                if (!Evaluate(entry.cond, st, bundle))
                    continue;

                // 하위 풀(PL_) 참조인 경우, 하위 풀의 유효 후보가 1개 이상일 때만 유효
                if (bundle.PoolEntriesMap.ContainsKey(entry.entryID))
                {
                    if (CountAvailablePoolEntries(entry.entryID, st, bundle) > 0)
                        validCount++;
                }
                else
                {
                    validCount++;
                }
            }
            return validCount;
        }

        private static bool Compare(int a, string op, int b) => op switch
        {
            ">=" => a >= b,
            "<=" => a <= b,
            ">" => a > b,
            "<" => a < b,
            "==" => a == b,
            "!=" => a != b,
            _ => false
        };

        public static int ParseTimeToMinutes(string hhmm)
        {
            var parts = hhmm.Split(':');
            return int.Parse(parts[0]) * 60 + int.Parse(parts[1]);
        }
    }
}