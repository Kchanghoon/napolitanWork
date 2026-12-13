using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Napolitan.Core.Data;
using Napolitan.Core.Engine;
using Napolitan.Core.Save;

namespace Napolitan.UI
{
    public class MetaUIController : MonoBehaviour
    {
        [Header("메인 패널 전환")]
        [SerializeField] private GameObject titleRootPanel;       // 타이틀 화면 전체
        [SerializeField] private InGameUIController inGameUI;     // 인게임 UI 컨트롤러

        [Header("타이틀 메인 버튼")]
        [SerializeField] private Button btnContinueRun;           // 이어하기 (자동세이브 있을 때만 활성)
        [SerializeField] private TMP_Text txtContinueInfo;
        [SerializeField] private Button btnOpenThemeSelect;       // 새 근무 시작
        [SerializeField] private Button btnOpenDex;               // 엔딩 도감
        [SerializeField] private Button btnOpenLastRun;           // 직전 근무 요약
        [SerializeField] private Button btnOpenSettings;          // 환경설정

        [Header("메타 모달 4종")]
        [SerializeField] private GameObject modalThemeSelect;
        [SerializeField] private Transform themeListRoot;
        [SerializeField] private Button themeCardPrefab;
        [SerializeField] private Button btnCloseThemeSelect;

        [SerializeField] private GameObject modalDex;
        [SerializeField] private TMP_Text txtDexProgress;
        [SerializeField] private TMP_Text txtDexBody;
        [SerializeField] private Button btnCloseDex;

        [SerializeField] private GameObject modalLastRun;
        [SerializeField] private TMP_Text txtLastRunBody;
        [SerializeField] private Button btnCloseLastRun;

        [SerializeField] private GameObject modalSettings;
        [SerializeField] private Slider sliderSpeed;
        [SerializeField] private Toggle toggleColorblind;
        [SerializeField] private Button btnResetSave;
        [SerializeField] private Button btnCloseSettings;

        private ThemeRepository _repo;
        private GameEngine _activeEngine;

        void Start()
        {
            MetaSaveManager.LoadProfile();
            _repo = new ThemeRepository();
            _repo.LoadAllThemes();

            BindTitleButtons();
            ShowTitleScreen();
        }

        private void BindTitleButtons()
        {
            btnContinueRun.onClick.AddListener(OnClickContinue);
            btnOpenThemeSelect.onClick.AddListener(OpenThemeSelectModal);
            btnCloseThemeSelect.onClick.AddListener(() => modalThemeSelect.SetActive(false));

            btnOpenDex.onClick.AddListener(OpenDexModal);
            btnCloseDex.onClick.AddListener(() => modalDex.SetActive(false));

            btnOpenLastRun.onClick.AddListener(OpenLastRunModal);
            btnCloseLastRun.onClick.AddListener(() => modalLastRun.SetActive(false));

            btnOpenSettings.onClick.AddListener(OpenSettingsModal);
            btnCloseSettings.onClick.AddListener(SaveAndCloseSettings);
            btnResetSave.onClick.AddListener(OnClickResetAllData);
        }

        public void ShowTitleScreen()
        {
            titleRootPanel.SetActive(true);
            RefreshContinueButton();
        }

        private void RefreshContinueButton()
        {
            bool hasSave = MetaSaveManager.HasAutoSave();
            btnContinueRun.interactable = hasSave;

            if (hasSave)
            {
                var saved = MetaSaveManager.LoadAutoRun();
                if (saved != null && _repo.GetTheme(saved.themeID) is ThemeBundle b)
                {
                    txtContinueInfo.text = $"{b.theme.title}\n<size=22><color=#94A3B8>이어쓰기 ({saved.FormatTime()})</color></size>";
                }
                else
                {
                    txtContinueInfo.text = "외근 일지 이어쓰기";
                }
            }
            else
            {
                txtContinueInfo.text = "미결재 일지 없음";
            }
        }
        // ─── 1. 테마 선택 및 새 게임 시작 ───
        private void OpenThemeSelectModal()
        {
            for (int i = themeListRoot.childCount - 1; i >= 0; i--)
                Destroy(themeListRoot.GetChild(i).gameObject);

            foreach (var bundle in _repo.GetAllThemes())
            {
                var btn = Instantiate(themeCardPrefab, themeListRoot);
                int totalEnd = bundle.tables.Endings.Count;
                int unlocked = 0;
                foreach (var e in bundle.tables.Endings)
                    if (MetaSaveManager.Profile.unlockedEndings.Contains(e.endingID)) unlocked++;

                btn.GetComponentInChildren<TMP_Text>().text =
                    $"<b>{bundle.theme.title}</b>\n<size=24><color=#94A3B8>{bundle.theme.subtitle}  |  엔딩 {unlocked}/{totalEnd}</color></size>";

                string capturedThemeId = bundle.themeID;
                btn.onClick.AddListener(() =>
                {
                    modalThemeSelect.SetActive(false);
                    StartThemeRun(capturedThemeId, null);
                });
            }
            modalThemeSelect.SetActive(true);
        }

        private void OnClickContinue()
        {
            var saved = MetaSaveManager.LoadAutoRun();
            if (saved == null) return;
            StartThemeRun(saved.themeID, saved);
        }

        private void StartThemeRun(string themeID, RunState resumeState)
        {
            var bundle = _repo.GetTheme(themeID);
            if (bundle == null) return;

            titleRootPanel.SetActive(false);

            _activeEngine = new GameEngine(bundle);
            inGameUI.BindEngine(_activeEngine);

            // 매 턴 상태 갱신 시 자동 세이브, 엔딩 도달 시 도감 해금
            _activeEngine.OnStateUpdated += () =>
            {
                if (_activeEngine.Phase == EnginePhase.Idle)
                    MetaSaveManager.SaveAutoRun(_activeEngine.State);
            };
            _activeEngine.OnGameEnded += ending =>
            {
                MetaSaveManager.RecordEndingReached(bundle, _activeEngine.State, ending);
            };

            if (resumeState != null)
            {
                _activeEngine.LoadFromSave(resumeState);
            }
            else
            {
                _activeEngine.StartNewGame();
            }
        }

        // ─── 2. 엔딩 도감 ───
        private void OpenDexModal()
        {
            var sb = new StringBuilder();
            int totalAll = 0;
            int unlockedAll = 0;

            foreach (var bundle in _repo.GetAllThemes())
            {
                sb.AppendLine($"<color=#E63946><b>■ {bundle.theme.title}</b></color>");
                var sorted = new List<EndingRow>(bundle.tables.Endings);
                sorted.Sort((a, b) => a.order.CompareTo(b.order));

                foreach (var end in sorted)
                {
                    totalAll++;
                    bool isOpen = MetaSaveManager.Profile.unlockedEndings.Contains(end.endingID);
                    if (isOpen)
                    {
                        unlockedAll++;
                        sb.AppendLine($"  <b>[{end.grade}] {end.title}</b>");
                        sb.AppendLine($"  <size=25><color=#CBD5E1>{end.lastLine}</color></size>\n");
                    }
                    else
                    {
                        sb.AppendLine($"  <color=#64748B>[???] 미확인 엔딩</color>");
                        sb.AppendLine($"  <size=24><color=#94A3B8>힌트: {end.dexHint}</color></size>\n");
                    }
                }
            }

            txtDexProgress.text = $"수집률 {unlockedAll} / {totalAll}";
            txtDexBody.text = sb.ToString();
            modalDex.SetActive(true);
        }

        // ─── 3. 이전 판 결과 요약 ───
        private void OpenLastRunModal()
        {
            var last = MetaSaveManager.Profile.lastRun;
            if (last == null)
            {
                txtLastRunBody.text = "아직 완료된 근무 기록이 없습니다.\n첫 번째 야간 근무를 마친 뒤 다시 확인해 주세요.";
            }
            else
            {
                txtLastRunBody.text =
                    $"<b>근무지:</b> {last.themeTitle}\n" +
                    $"<b>일시:</b> {last.playedAt}\n" +
                    $"<b>도달 엔딩:</b> <color=#E63946>[{last.endingGrade}] {last.endingTitle}</color>\n\n" +
                    $"<b>최종 시각:</b> {last.finalTime}\n" +
                    $"<b>총 이동 횟수:</b> {last.movesCount}회\n" +
                    $"<b>수칙 위반(실수):</b> {last.mistakeCount}회\n\n" +
                    $"<b>사후 평가:</b>\n<color=#FDE68A>{last.resultHint}</color>";
            }
            modalLastRun.SetActive(true);
        }

        // ─── 4. 환경설정 ───
        private void OpenSettingsModal()
        {
            var s = MetaSaveManager.Profile.settings;
            sliderSpeed.value = s.charDelay;
            toggleColorblind.isOn = s.colorblindMode;
            modalSettings.SetActive(true);
        }

        private void SaveAndCloseSettings()
        {
            var s = MetaSaveManager.Profile.settings;
            s.charDelay = sliderSpeed.value;
            s.colorblindMode = toggleColorblind.isOn;

            MetaSaveManager.ApplySettingsToRuntime(s);
            MetaSaveManager.SaveProfile();
            modalSettings.SetActive(false);
        }

        private void OnClickResetAllData()
        {
            MetaSaveManager.ClearAutoSave();
            MetaSaveManager.Profile.unlockedEndings.Clear();
            MetaSaveManager.Profile.lastRun = null;
            MetaSaveManager.SaveProfile();
            RefreshContinueButton();
            modalSettings.SetActive(false);
        }
    }
    /*
     * MetaUIController는 게임 엔진과 UI를 연결하는 역할을 수행합니다.
     * - 타이틀 화면에서 테마 선택, 이어하기, 도감, 직전 근무 요약, 환경설정 등을 처리합니다.
     * - GameEngine과 InGameUIController를 바인딩하여 실제 게임 플레이를 시작하고 상태를 관리합니다.
     * - MetaSaveManager를 통해 자동 세이브 및 엔딩 도달 기록을 관리합니다.
     * InGameUIController.cs의 엔딩 모달 btnRestart 버튼이 타이틀로 돌아가도록 하려면 FindObjectOfType<MetaUIController>()?.ShowTitleScreen();를 호출하도록 연결하면 됩니다. 
    또한 ThemeRepository.cs에 public IEnumerable<ThemeBundle> GetAllThemes() => _themes.Values; 메서드 한 줄이 없다면 추가해 주세요.
     */
}