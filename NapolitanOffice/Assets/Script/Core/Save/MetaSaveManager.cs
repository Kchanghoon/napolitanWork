using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Newtonsoft.Json;
using Napolitan.Core.Data;
using Napolitan.Core.Engine;
using Napolitan.Core.DSL;

namespace Napolitan.Core.Save
{
    [Serializable]
    public class GameSettingsData
    {
        public float bgmVolume = 0.8f;
        public float sfxVolume = 1.0f;
        public float charDelay = 0.02f;       // 0.01(빠름) ~ 0.035(느림)
        public bool colorblindMode = false;   // 색약 접근성 팔레트 전환
    }

    [Serializable]
    public class LastRunSummary
    {
        public string themeID;
        public string themeTitle;
        public string endingID;
        public string endingGrade;
        public string endingTitle;
        public string resultHint;
        public string finalTime;
        public int movesCount;
        public int mistakeCount;
        public string playedAt;
    }

    [Serializable]
    public class MetaProfileData
    {
        public HashSet<string> unlockedEndings = new HashSet<string>();
        public Dictionary<string, int> themePlayCounts = new Dictionary<string, int>();
        public LastRunSummary lastRun;
        public GameSettingsData settings = new GameSettingsData();
    }

    public static class MetaSaveManager
    {
        private static string ProfilePath => Path.Combine(Application.persistentDataPath, "meta_profile.json");
        private static string AutoSavePath => Path.Combine(Application.persistentDataPath, "autosave_run.json");

        public static MetaProfileData Profile { get; private set; }

        public static void LoadProfile()
        {
            if (File.Exists(ProfilePath))
            {
                try
                {
                    string json = File.ReadAllText(ProfilePath);
                    Profile = JsonConvert.DeserializeObject<MetaProfileData>(json) ?? new MetaProfileData();
                }
                catch
                {
                    Profile = new MetaProfileData();
                }
            }
            else
            {
                Profile = new MetaProfileData();
            }
            ApplySettingsToRuntime(Profile.settings);
        }

        public static void SaveProfile()
        {
            if (Profile == null) Profile = new MetaProfileData();
            string json = JsonConvert.SerializeObject(Profile, Formatting.Indented);
            File.WriteAllText(ProfilePath, json);
        }

        public static void ApplySettingsToRuntime(GameSettingsData s)
        {
            if (s == null) return;
            // 색약 모드일 경우 빨강/노랑을 고대비 청록/황금색으로 교체
            if (s.colorblindMode)
            {
                TextFormatter.RedHexColor = "#FF6B6B";
                TextFormatter.YellowHexColor = "#4ECDC4";
            }
            else
            {
                TextFormatter.RedHexColor = "#E63946";
                TextFormatter.YellowHexColor = "#F4A261";
            }
        }

        // ─── 자동 세이브 (진행 중인 판) ───
        public static bool HasAutoSave() => File.Exists(AutoSavePath);

        public static void SaveAutoRun(RunState state)
        {
            if (state == null) return;
            string json = JsonConvert.SerializeObject(state, Formatting.None);
            File.WriteAllText(AutoSavePath, json);
        }

        public static RunState LoadAutoRun()
        {
            if (!File.Exists(AutoSavePath)) return null;
            try
            {
                string json = File.ReadAllText(AutoSavePath);
                return JsonConvert.DeserializeObject<RunState>(json);
            }
            catch
            {
                return null;
            }
        }

        public static void ClearAutoSave()
        {
            if (File.Exists(AutoSavePath))
                File.Delete(AutoSavePath);
        }

        // ─── 엔딩 도달 시 영구 기록 & 이전 판 요약 갱신 ───
        public static void RecordEndingReached(ThemeBundle bundle, RunState state, EndingRow ending)
        {
            if (Profile == null) LoadProfile();

            Profile.unlockedEndings.Add(ending.endingID);
            Profile.themePlayCounts[bundle.themeID] =
                (Profile.themePlayCounts.TryGetValue(bundle.themeID, out int c) ? c : 0) + 1;

            Profile.lastRun = new LastRunSummary
            {
                themeID = bundle.themeID,
                themeTitle = bundle.theme.title,
                endingID = ending.endingID,
                endingGrade = ending.grade,
                endingTitle = ending.title,
                resultHint = ending.resultHint,
                finalTime = state.FormatTime(),
                movesCount = state.moves,
                mistakeCount = state.mistake,
                playedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm")
            };

            ClearAutoSave();
            SaveProfile();
        }
    }
}