using System;
using System.Collections.Generic;
using Napolitan.Core.Data;

namespace Napolitan.Core.Engine
{
    [Serializable]
    public class RunState
    {
        public string themeID;
        public int seed;

        // 핵심 수치 변수
        public int ap;
        public int time;       // 분 단위 (예: 01:00 = 60, SCHOOL 02:00 = 1560)
        public int mistake;
        public int moves;
        public int routeN;

        // 공간 및 방문 이력
        public string currentRoom;
        public string justEnteredRoom; // Step 6 진입 변질 검사 전용 (ENTER:방)
        public Dictionary<string, int> visits = new Dictionary<string, int>();

        // 컬렉션 상태
        public HashSet<string> items = new HashSet<string>();
        public HashSet<string> logs = new HashSet<string>();
        public HashSet<string> flags = new HashSet<string>();
        public Dictionary<string, int> status = new Dictionary<string, int>();
        public HashSet<string> seen = new HashSet<string>();

        // 수칙 및 랜덤 풀
        public List<string> activeRules = new List<string>();     // 이번 판 출제된 수칙 ID 순서대로
        public HashSet<string> mutatedRules = new HashSet<string>(); // 변질된 수칙 + 추가된 FAKE 수칙
        public Dictionary<string, List<string>> shuffleBags = new Dictionary<string, List<string>>();
        public Dictionary<string, string> lastDrawn = new Dictionary<string, string>(); // 셔플 백 직전 항목 중복 방지용
        public HashSet<string> onceUsedActions = new HashSet<string>();

        // 직전 시스템 수치 ({n} 토큰 치환용)
        public int lastSystemValue;

        // UI 및 판정 보조용 (세이브 호환)
        public bool isRulebookUnlocked = true;

        public RunState() { }

        public RunState(ThemeBundle bundle, int seed)
        {
            this.themeID = bundle.themeID;
            this.seed = seed;

            var cfg = bundle.theme;
            this.ap = cfg.apStart;
            this.time = cfg.startTime;
            this.mistake = 0;
            this.moves = 0;
            this.routeN = 0;

            this.currentRoom = cfg.startRoom;
            this.visits[cfg.startRoom] = 1;
        }

        public int GetVisits(string roomID) => visits.TryGetValue(roomID, out int v) ? v : 0;
        public int GetStatus(string tagID) => status.TryGetValue(tagID, out int v) ? v : 0;

        /// <summary>
        /// 내부 분(min) 단위를 화면 표시용 HH:MM 문자열로 변환 (24시간 주기)
        /// </summary>
        public string FormatTime()
        {
            int totalMins = time % (24 * 60);
            if (totalMins < 0) totalMins += 24 * 60;
            int h = totalMins / 60;
            int m = totalMins % 60;
            return $"{h:00}:{m:00}";
        }
    }
}