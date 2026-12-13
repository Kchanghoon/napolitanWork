using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Newtonsoft.Json;
using Napolitan.Core.Data;
using Napolitan.Core.Engine;

namespace Napolitan.Core.Upgrade
{
    [Serializable]
    public class ShopItemDef
    {
        public string id;
        public string name;
        public int price;
        public int requiredRank;
        public bool isFieldUsable;
        public string desc;
    }

    [Serializable]
    public class RankDef
    {
        public int index;
        public string title;
        public int minExp;
        public float wageMultiplier;
        public string perkDesc;
    }

    [Serializable]
    public class EvaluationResult
    {
        public string themeID;
        public string endingTitle;
        public int mistakeCount;
        public int scoreCompletion;
        public int scoreSanity;
        public int scoreCompliance;
        public int scoreEvidence;
        public int scoreAccuracy;
        public int totalScore;
        public string hrGrade;
        public int earnedMoney;
        public int earnedExp;
        public bool promoted;
        public string newRankTitle;
        public string bossComment;
    }

    [Serializable]
    public class OfficeCareerProfile
    {
        public int money = 15000;
        public int totalExp = 0;
        public int rankIndex = 0;
        public int totalRuns = 0;
        public float fontScale = 1.0f;
        public Dictionary<string, int> ownedItems = new Dictionary<string, int>();
        public List<string> discoveredAnomalies = new List<string>();
        public List<string> noticeHistory = new List<string>();
    }

    public static class OfficeCareerManager
    {
        private static string SavePath => Path.Combine(Application.persistentDataPath, "office_career.json");
        private static OfficeCareerProfile _profile;

        public static event Action<float> OnFontScaleChanged;

        public static OfficeCareerProfile Profile
        {
            get
            {
                if (_profile == null) Load();
                return _profile;
            }
        }

        public static float FontScale => Mathf.Clamp(Profile.fontScale, 0.80f, 1.35f);

        public static void SetFontScale(float scale)
        {
            float clamped = Mathf.Clamp(scale, 0.80f, 1.35f);
            Profile.fontScale = clamped;
            Save();
            OnFontScaleChanged?.Invoke(clamped);
        }

        public static readonly List<RankDef> Ranks = new List<RankDef>
        {
            new RankDef { index = 0, title = "수습 인턴", minExp = 0,    wageMultiplier = 1.00f, perkDesc = "기본 매점 및 1단계 인수인계 열람" },
            new RankDef { index = 1, title = "현장 사원", minExp = 250,  wageMultiplier = 1.15f, perkDesc = "수당 1.15배 / 중급 보급품·사내 공지 해금" },
            new RankDef { index = 2, title = "외근 대리", minExp = 650,  wageMultiplier = 1.30f, perkDesc = "수당 1.30배 / 고급 보급품·야간투시 효율 +20%" },
            new RankDef { index = 3, title = "특수 과장", minExp = 1200, wageMultiplier = 1.50f, perkDesc = "수당 1.50배 / 전임자 기밀 메모 전면 열람" },
            new RankDef { index = 4, title = "대응 팀장", minExp = 2000, wageMultiplier = 1.80f, perkDesc = "수당 1.80배 / 전 구역 이상 신호 감도 상승" }
        };

        public static readonly List<ShopItemDef> ShopCatalog = new List<ShopItemDef>
        {
            new ShopItemDef { id = "SHOP_COFFEE",      name = "맥심 믹스커피 (3포)",      price = 8000,  requiredRank = 0, isFieldUsable = true,  desc = "[현장 사용] 정신력(AP) +20 즉시 회복" },
            new ShopItemDef { id = "SHOP_BATTERY",     name = "알카라인 예비 배터리",     price = 12000, requiredRank = 0, isFieldUsable = false, desc = "[출근 지참] 바디캠 야간투시 소모량 50% 감소" },
            new ShopItemDef { id = "SHOP_ENERGY",      name = "타우린 야근 앰플",         price = 18000, requiredRank = 1, isFieldUsable = false, desc = "[출근 지참] 시작 정신력 +15 (화면 노이즈 소폭 증가)" },
            new ShopItemDef { id = "SHOP_HIGHLIGHTER", name = "빨간 형광펜 & 수정테이프", price = 22000, requiredRank = 1, isFieldUsable = false, desc = "[출근 지참] 인수인계서 내 변질 수칙에 [오염 의심] 마킹" },
            new ShopItemDef { id = "SHOP_EARPLUG",     name = "3M 산업용 방음 귀마개",    price = 25000, requiredRank = 2, isFieldUsable = false, desc = "[출근 지참] 이상현상 채집 보너스 수당 +15%" },
            new ShopItemDef { id = "SHOP_FAKE_ID",     name = "전임자 사원증 사본",       price = 40000, requiredRank = 2, isFieldUsable = false, desc = "[출근 지참] 배드엔딩(산재) 시 감봉 면제 & 위로금 ₩15,000" }
        };

        public static RankDef CurrentRank => Ranks[Mathf.Clamp(Profile.rankIndex, 0, Ranks.Count - 1)];

        public static void Load()
        {
            if (File.Exists(SavePath))
            {
                try
                {
                    _profile = JsonConvert.DeserializeObject<OfficeCareerProfile>(File.ReadAllText(SavePath));
                }
                catch
                {
                    _profile = new OfficeCareerProfile();
                }
            }
            if (_profile == null) _profile = new OfficeCareerProfile();
            if (_profile.fontScale < 0.7f || _profile.fontScale > 1.5f) _profile.fontScale = 1.0f;
            if (_profile.ownedItems == null) _profile.ownedItems = new Dictionary<string, int>();
            if (_profile.discoveredAnomalies == null) _profile.discoveredAnomalies = new List<string>();
            if (_profile.noticeHistory == null || _profile.noticeHistory.Count == 0)
            {
                _profile.noticeHistory = new List<string>
                {
                    "[인사팀 공지] 야간 외근 시 바디캠 화면을 길게 누르면 야간투시(NVG) 모드가 활성화되며 숨은 인영을 녹화할 수 있습니다.",
                    "[총무팀 공지] 시설 평면도(2D 청사진)에서 인접 구역을 직접 터치해 이동할 수 있습니다.",
                    "[전산팀 공지] 단말기 환경설정에서 보고서 글자 크기 배율(80%~135%)을 실시간 조정할 수 있습니다."
                };
            }
        }

        public static void Save()
        {
            try
            {
                File.WriteAllText(SavePath, JsonConvert.SerializeObject(Profile, Formatting.Indented));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[OfficeCareerManager] 저장 실패: {e.Message}");
            }
        }

        public static void ResetCareer()
        {
            float keepFont = FontScale;
            _profile = new OfficeCareerProfile { fontScale = keepFont };
            Save();
        }

        public static int GetItemCount(string itemId)
        {
            return Profile.ownedItems.TryGetValue(itemId, out int cnt) ? cnt : 0;
        }

        public static bool HasItem(string itemId) => GetItemCount(itemId) > 0;

        public static bool TryBuyItem(string itemId, out string message)
        {
            var item = ShopCatalog.FirstOrDefault(x => x.id == itemId);
            if (item == null) { message = "존재하지 않는 보급품입니다."; return false; }
            if (Profile.rankIndex < item.requiredRank)
            {
                message = $"'{Ranks[item.requiredRank].title}' 직급 이상부터 구매 가능합니다.";
                return false;
            }
            if (Profile.money < item.price)
            {
                message = "보유 수당이 부족합니다.";
                return false;
            }

            Profile.money -= item.price;
            Profile.ownedItems[itemId] = GetItemCount(itemId) + 1;
            Save();
            message = $"[{item.name}] 구매 완료! (보유: {Profile.ownedItems[itemId]}개)";
            return true;
        }

        public static bool ConsumeItem(string itemId)
        {
            int cnt = GetItemCount(itemId);
            if (cnt <= 0) return false;
            Profile.ownedItems[itemId] = cnt - 1;
            Save();
            return true;
        }

        public static bool RegisterAnomaly(string anomalyKey)
        {
            if (string.IsNullOrEmpty(anomalyKey)) return false;
            if (!Profile.discoveredAnomalies.Contains(anomalyKey))
            {
                Profile.discoveredAnomalies.Add(anomalyKey);
                Save();
                return true;
            }
            return false;
        }

        public static List<string> GetPredecessorMemos(RunState state, ThemeBundle bundle)
        {
            return RuleConsistencyGuard.BuildActiveRulePredecessorMemos(state, bundle, Profile.rankIndex);
        }

        public static List<string> GetPredecessorMemos(string themeID)
        {
            return new List<string>
            {
                "인수인계서에 적힌 항목과 바디캠 야간투시(화면 길게 누르기)로 확보한 증거를 반드시 대조하며 이동하라."
            };
        }

        public static EvaluationResult EvaluateAndRewardRun(
            string themeID,
            string endingGrade,
            string endingTitle,
            int remainingAp,
            int apMax,
            int mistakeCount,
            int mutatedRuleCount,
            int collectedLogsCount,
            int sessionAnomaliesFound,
            bool hadFakeId,
            bool hadEarplug)
        {
            string upperGrade = (endingGrade ?? "C").ToUpperInvariant();
            bool isBadEnding = upperGrade.Contains("BAD") || upperGrade == "F" || upperGrade == "D";
            bool isTrueOrHappy = upperGrade.Contains("TRUE") || upperGrade.Contains("GOOD") || upperGrade == "S" || upperGrade == "A";

            float apRatio = apMax > 0 ? Mathf.Clamp01((float)remainingAp / apMax) : Mathf.Clamp01(remainingAp / 100f);

            int sComp = isTrueOrHappy ? 20 : (isBadEnding ? 4 : 13);
            int sSanity = Mathf.Clamp(Mathf.RoundToInt(apRatio * 20f), 2, 20);
            int sCompliance = Mathf.Clamp(20 - (mistakeCount * 5) - (mutatedRuleCount * 2) - (isBadEnding ? 4 : 0), 2, 20);
            int sEvidence = Mathf.Clamp((collectedLogsCount * 4) + (sessionAnomaliesFound * 6), 2, 20);
            int sAccuracy = Mathf.Clamp((isBadEnding ? 6 : 15) + (sessionAnomaliesFound * 3) - (mistakeCount * 2), 2, 20);

            int total = sComp + sSanity + sCompliance + sEvidence + sAccuracy;
            string hrGrade = total >= 88 ? "S" : total >= 72 ? "A" : total >= 55 ? "B" : total >= 38 ? "C" : "F";

            float mult = CurrentRank.wageMultiplier * (hadEarplug ? 1.15f : 1.0f);
            int basePay = Mathf.RoundToInt((6000 + total * 180 + sessionAnomaliesFound * 2500) * mult);
            int expGain = Mathf.RoundToInt(40 + total * 1.4f + sessionAnomaliesFound * 25);

            string comment;
            if (isBadEnding && hadFakeId)
            {
                basePay += 15000;
                comment = "인사팀: 현장 사고 기록이 전임자 명의로 처리되었습니다. 감봉 면제 및 위로금 ₩15,000 지급.";
            }
            else if (hrGrade == "S" || hrGrade == "A")
            {
                comment = $"팀장 코멘트: 수칙 위반 {mistakeCount}건으로 현장을 깔끔히 마무리했군. 다음 분기 진급 추천서에 올려두지.";
            }
            else if (hrGrade == "B")
            {
                comment = "팀장 코멘트: 무난한 외근이었어. 다음엔 바디캠 야간투시로 이상 증거를 조금 더 챙겨오게.";
            }
            else
            {
                comment = $"인사팀 경고: 수칙 위반 {mistakeCount}건 및 시말서 누적 주의. 야간수당 일부가 기물 파손비로 공제되었습니다.";
            }

            Profile.totalRuns++;
            Profile.money += basePay;
            Profile.totalExp += expGain;

            int prevRank = Profile.rankIndex;
            for (int i = Ranks.Count - 1; i >= 0; i--)
            {
                if (Profile.totalExp >= Ranks[i].minExp)
                {
                    Profile.rankIndex = i;
                    break;
                }
            }
            bool promoted = Profile.rankIndex > prevRank;

            string notice = $"[근무기록 #{Profile.totalRuns}] {themeID} 외근 결과 '{hrGrade}등급' (위반 {mistakeCount}건 / {endingTitle}) — 수당 ₩{basePay:N0} 정산.";
            Profile.noticeHistory.Insert(0, notice);
            if (promoted)
            {
                Profile.noticeHistory.Insert(0, $"[인사발령] 축하합니다! '{Ranks[Profile.rankIndex].title}'(으)로 승진했습니다. ({Ranks[Profile.rankIndex].perkDesc})");
            }
            if (Profile.noticeHistory.Count > 14)
                Profile.noticeHistory.RemoveRange(14, Profile.noticeHistory.Count - 14);

            Save();

            return new EvaluationResult
            {
                themeID = themeID,
                endingTitle = endingTitle,
                mistakeCount = mistakeCount,
                scoreCompletion = sComp,
                scoreSanity = sSanity,
                scoreCompliance = sCompliance,
                scoreEvidence = sEvidence,
                scoreAccuracy = sAccuracy,
                totalScore = total,
                hrGrade = hrGrade,
                earnedMoney = basePay,
                earnedExp = expGain,
                promoted = promoted,
                newRankTitle = CurrentRank.title,
                bossComment = comment
            };
        }
    }
}
