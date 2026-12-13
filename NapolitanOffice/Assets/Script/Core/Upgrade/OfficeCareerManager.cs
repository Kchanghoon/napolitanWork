using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Newtonsoft.Json;

namespace Napolitan.Core.Upgrade
{
    [Serializable]
    public class ShopItemDef
    {
        public string id;
        public string name;
        public int price;
        public int requiredRank;
        public bool isFieldUsable; // true: 현장 사용 소모품, false: 출근 시 자동 적용 패시브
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
        public int money = 15000; // 수습 입사 초기 외근비 지급
        public int totalExp = 0;
        public int rankIndex = 0;
        public int totalRuns = 0;
        public Dictionary<string, int> ownedItems = new Dictionary<string, int>();
        public List<string> discoveredAnomalies = new List<string>();
        public List<string> noticeHistory = new List<string>();
    }

    public static class OfficeCareerManager
    {
        private static string SavePath => Path.Combine(Application.persistentDataPath, "office_career.json");
        private static OfficeCareerProfile _profile;

        public static OfficeCareerProfile Profile
        {
            get
            {
                if (_profile == null) Load();
                return _profile;
            }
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
            if (_profile.ownedItems == null) _profile.ownedItems = new Dictionary<string, int>();
            if (_profile.discoveredAnomalies == null) _profile.discoveredAnomalies = new List<string>();
            if (_profile.noticeHistory == null || _profile.noticeHistory.Count == 0)
            {
                _profile.noticeHistory = new List<string>
                {
                    "[인사팀 공지] 야간 외근 시 지급된 바디캠 화면을 길게 누르면 야간투시 모드가 켜집니다.",
                    "[총무팀 공지] 전임자가 수칙서에 붙인 노란 포스트잇은 회사 공식 입장이 아닙니다. (임의 폐기 권장)"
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
            _profile = new OfficeCareerProfile();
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

        /// <summary>
        /// 4중 수칙 신뢰도: 테마와 현재 직급에 따라 해금되는 [전임자 포스트잇] 반환
        /// </summary>
        public static List<string> GetPredecessorMemos(string themeID)
        {
            var list = new List<string>();
            int rk = Profile.rankIndex;

            if (themeID == "AQUA")
            {
                list.Add("수조 유리를 손전등으로 바로 비추지 마. 바디캠 야간투시(화면 길게 누르기)로 보면 유리 뒤에 서 있는 게 먼저 보인다.");
                if (rk >= 1 || Profile.totalRuns >= 1)
                    list.Add("공식 수칙 중 '인원 확인' 조항은 믿지 마. 야간 당직은 원래 혼자야.");
                if (rk >= 3)
                    list.Add("[기밀 메모] 수질 관리실 쪽에서 젖은 발자국 소리가 들리면 절대 뒤돌아보지 말고 시말서 쓸 각오로 뛰어.");
            }
            else if (themeID == "SCHOOL")
            {
                list.Add("복도 끝 형광등이 꺼져 있어도 바디캠 야간투시를 켜봐. 아무도 없는 척 서 있는 놈이 잡힌다.");
                if (rk >= 1 || Profile.totalRuns >= 1)
                    list.Add("당직일지 3번 항목 글씨체가 어느 순간부터 바뀐다. 바뀐 뒤엔 그 조항 반대로 행동해.");
                if (rk >= 3)
                    list.Add("[기밀 메모] 2층 교실 문 작은 유리창 너머로 그림자가 보이면 출석부 확인하지 말고 바로 복귀할 것.");
            }
            else
            {
                list.Add("공식 수칙과 현장 증거가 어긋나면, 바디캠에 직접 찍힌 증거를 믿는 편이 살 확률이 높다.");
            }
            return list;
        }

        /// <summary>
        /// 퇴근 시 5대 사내 성과 평가 정산 + 승진 + 수당 지급
        /// </summary>
        public static EvaluationResult EvaluateAndRewardRun(
            string themeID,
            string endingGrade,
            string endingTitle,
            int remainingAp,
            int mutatedRuleCount,
            int collectedLogsCount,
            int sessionAnomaliesFound,
            bool hadFakeId,
            bool hadEarplug)
        {
            string upperGrade = (endingGrade ?? "C").ToUpperInvariant();
            bool isBadEnding = upperGrade.Contains("BAD") || upperGrade == "F" || upperGrade == "D";
            bool isTrueOrHappy = upperGrade.Contains("TRUE") || upperGrade.Contains("GOOD") || upperGrade == "S" || upperGrade == "A";

            int sComp = isTrueOrHappy ? 20 : (isBadEnding ? 4 : 13);
            int sSanity = Mathf.Clamp(Mathf.RoundToInt((remainingAp / 100f) * 20f), 2, 20);
            int sCompliance = Mathf.Clamp(20 - (mutatedRuleCount * 3) - (isBadEnding ? 8 : 0), 4, 20);
            int sEvidence = Mathf.Clamp((collectedLogsCount * 4) + (sessionAnomaliesFound * 6), 2, 20);
            int sAccuracy = Mathf.Clamp((isBadEnding ? 6 : 14) + (sessionAnomaliesFound * 3), 4, 20);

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
                comment = "팀장 코멘트: 기괴한 현장을 무사히 처리하고 증거까지 확보했군. 다음 분기 진급 추천서에 올려두지.";
            }
            else if (hrGrade == "B")
            {
                comment = "팀장 코멘트: 무난한 외근이었어. 다음엔 바디캠 야간투시로 이상 증거를 조금 더 챙겨오게.";
            }
            else
            {
                comment = "인사팀 경고: 수칙 위반 및 시말서 누적 주의. 야간수당 일부가 기물 파손비로 공제되었습니다.";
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

            // 사내 공지 동적 업데이트
            string notice = $"[근무기록 #{Profile.totalRuns}] {themeID} 외근 결과 '{hrGrade}등급' ({endingTitle}) — 수당 ₩{basePay:N0} 정산 완료.";
            Profile.noticeHistory.Insert(0, notice);
            if (promoted)
            {
                Profile.noticeHistory.Insert(0, $"[인사발령] 축하합니다! '{Ranks[Profile.rankIndex].title}'(으)로 승진했습니다. ({Ranks[Profile.rankIndex].perkDesc})");
            }
            if (Profile.noticeHistory.Count > 12)
                Profile.noticeHistory.RemoveRange(12, Profile.noticeHistory.Count - 12);

            Save();

            return new EvaluationResult
            {
                themeID = themeID,
                endingTitle = endingTitle,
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