using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Napolitan.Core.Data;
using Napolitan.Core.Engine;

namespace Napolitan.Core.DSL
{
    public enum EffectType
    {
        ApAdd, ApSub, TimeAdd, MistakeAdd,
        Give, Take, Log, SetFlag, ClearFlag,
        StatusAdd, StatusSub, Draw, End, Mutate, Ui
    }

    public readonly struct EffectOp
    {
        public readonly EffectType Type;
        public readonly string TargetId;
        public readonly int Amount;

        public EffectOp(EffectType type, string targetId = "", int amount = 0)
        {
            Type = type;
            TargetId = targetId;
            Amount = amount;
        }
    }

    public static class EffectParser
    {
        private static readonly Regex NumRegex = new Regex(@"^(AP|TIME|MISTAKE)\s*(\+=|-=)\s*(\d+)$", RegexOptions.Compiled);
        private static readonly Regex CmdRegex = new Regex(@"^(GIVE|TAKE|LOG|SET|CLEAR|STATUS\+|STATUS-|DRAW|END|MUTATE|UI)\s*:\s*([A-Z0-9_]+)$", RegexOptions.Compiled);

        public static List<EffectOp> Parse(string effectStr)
        {
            var ops = new List<EffectOp>();
            if (string.IsNullOrWhiteSpace(effectStr))
                return ops;

            var parts = effectStr.Split(';');
            foreach (var raw in parts)
            {
                string part = raw.Trim();
                if (string.IsNullOrEmpty(part)) continue;

                var mNum = NumRegex.Match(part);
                if (mNum.Success)
                {
                    string varName = mNum.Groups[1].Value;
                    string op = mNum.Groups[2].Value;
                    int val = int.Parse(mNum.Groups[3].Value);

                    if (varName == "TIME" && op == "-=")
                        throw new Exception("[EffectParser] TIME-= 금지 규칙 위반");
                    if (varName == "MISTAKE" && op == "-=")
                        throw new Exception("[EffectParser] MISTAKE-= 금지 규칙 위반");

                    EffectType type = (varName, op) switch
                    {
                        ("AP", "+=") => EffectType.ApAdd,
                        ("AP", "-=") => EffectType.ApSub,
                        ("TIME", "+=") => EffectType.TimeAdd,
                        ("MISTAKE", "+=") => EffectType.MistakeAdd,
                        _ => throw new Exception($"[EffectParser] 지원하지 않는 수치 연산: {part}")
                    };
                    ops.Add(new EffectOp(type, "", val));
                    continue;
                }

                var mCmd = CmdRegex.Match(part);
                if (mCmd.Success)
                {
                    string cmd = mCmd.Groups[1].Value;
                    string arg = mCmd.Groups[2].Value;

                    EffectType type = cmd switch
                    {
                        "GIVE" => EffectType.Give,
                        "TAKE" => EffectType.Take,
                        "LOG" => EffectType.Log,
                        "SET" => EffectType.SetFlag,
                        "CLEAR" => EffectType.ClearFlag,
                        "STATUS+" => EffectType.StatusAdd,
                        "STATUS-" => EffectType.StatusSub,
                        "DRAW" => EffectType.Draw,
                        "END" => EffectType.End,
                        "MUTATE" => EffectType.Mutate,
                        "UI" => EffectType.Ui,
                        _ => throw new Exception($"[EffectParser] 알 수 없는 명령: {part}")
                    };
                    ops.Add(new EffectOp(type, arg, 1));
                    continue;
                }

                throw new Exception($"[EffectParser] 해석 불가 효과식: '{part}'");
            }

            return ops;
        }
    }

    public static class TextFormatter
    {
        private static readonly Regex TokenRegex = new Regex(@"\{([a-z]+)(?::([A-Z0-9_]+))?\}", RegexOptions.Compiled);

        // 기본 색상 팔레트 (추후 환경설정의 색약 모드에 따라 교체 가능)
        public static string RedHexColor = "#E63946";
        public static string YellowHexColor = "#F4A261";

        /// <summary>
        /// 본문 내 동적 토큰 치환 및 커스텀 태그를 TextMeshPro RichText로 변환
        /// </summary>
        public static string Format(string rawText, RunState state, ThemeBundle bundle)
        {
            if (string.IsNullOrEmpty(rawText))
                return string.Empty;

            // 1. 토큰 치환: {n}, {ap}, {time}, {mistake}, {rule:ID}, {item:ID}
            string result = TokenRegex.Replace(rawText, match =>
            {
                string key = match.Groups[1].Value;
                string arg = match.Groups[2].Value;

                switch (key)
                {
                    case "n":
                        return state.lastSystemValue.ToString();
                    case "ap":
                        return state.ap.ToString();
                    case "time":
                        return state.FormatTime();
                    case "mistake":
                        return state.mistake.ToString();
                    case "rule":
                        int idx = state.activeRules.IndexOf(arg);
                        return idx >= 0 ? (idx + 1).ToString() : "?";
                    case "item":
                        return bundle.ItemMap.TryGetValue(arg, out var item) ? item.name : arg;
                    default:
                        return match.Value;
                }
            });

            // 2. 커스텀 태그 -> TMP RichText 변환 (<red>, <yellow>, <glitch>)
            result = result.Replace("<red>", $"<color={RedHexColor}>").Replace("</red>", "</color>");
            result = result.Replace("<yellow>", $"<color={YellowHexColor}>").Replace("</yellow>", "</color>");
            result = result.Replace("<glitch>", $"<color={RedHexColor}><b>").Replace("</glitch>", "</b></color>");

            return result;
        }
    }
}