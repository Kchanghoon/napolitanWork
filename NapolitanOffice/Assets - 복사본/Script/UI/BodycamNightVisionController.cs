using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using Napolitan.Core.Upgrade;
using Napolitan.FX;

namespace Napolitan.UI
{
    public class BodycamNightVisionController : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [Header("바디캠 야간투시 레이어")]
        [SerializeField] private Image imgNightVisionOverlay; // 녹색 야간투시 + 노이즈 오버레이
        [SerializeField] private Image imgHiddenAnomaly;      // 야간투시 홀드 시 드러나는 숨은 검은 실루엣
        [SerializeField] private TMP_Text txtNvgStatus;       // 우측 상단 배터리/스캔 상태 표시
        [SerializeField] private TMP_Text txtWhisperOverlay;  // 발견형 청각/시각 단서 자막

        [Header("밸런스 설정")]
        [SerializeField] private float baseDrainPerSec = 26f;
        [SerializeField] private float rechargePerSec = 18f;
        [SerializeField] private float scanCompleteSeconds = 1.5f;

        public event Action<string, string> OnAnomalyDiscovered;

        private bool _isHolding;
        private float _battery = 100f;
        private float _scanProgress = 0f;
        private bool _hasAnomalyInRoom;
        private bool _anomalyCapturedInRoom;
        private bool _hasBatteryItem;
        private bool _hasEnergyNoise;

        private string _currentThemeID;
        private string _currentRoomID;
        private string _currentRoomName;
        private string _currentClueText;
        private readonly HashSet<string> _sessionCapturedKeys = new HashSet<string>();

        private NapolitanFxController _fx;

        public int SessionAnomaliesCount => _sessionCapturedKeys.Count;

        private void Awake()
        {
            _fx = FindAnyObjectByType<NapolitanFxController>();
            ResetOverlaysImmediate();
        }

        public void BeginRunSession(bool hasBatteryItem, bool hasEnergyNoise)
        {
            _sessionCapturedKeys.Clear();
            _hasBatteryItem = hasBatteryItem;
            _hasEnergyNoise = hasEnergyNoise;
            _battery = 100f;
            _isHolding = false;
            ResetOverlaysImmediate();
        }

        /// <summary>
        /// 방 이동 또는 재방문 시 호출: 해당 구역에 숨은 이상현상(실루엣) 배치
        /// </summary>
        public void SetRoomContext(string themeID, string roomID, string roomName, int visitCount)
        {
            _currentThemeID = themeID;
            _currentRoomID = roomID;
            _currentRoomName = roomName;
            _isHolding = false;
            _scanProgress = 0f;

            string key = $"{themeID}_{roomID}";
            _anomalyCapturedInRoom = _sessionCapturedKeys.Contains(key);

            // 전용 숨은 실루엣 이미지(Themes/{ID}/ANOMALY/{roomID}.png)가 있으면 로드, 없으면 기본 검은 실루엣 연출 활성화
            Sprite anomalySprite = Resources.Load<Sprite>($"Themes/{themeID}/ANOMALY/{roomID}");
            bool hasRankBonus = OfficeCareerManager.Profile.rankIndex >= 4;

            // 재방문하거나 50% 확률(또는 전용 스프라이트 존재 시 100%)로 발견형 이상현상 배치
            _hasAnomalyInRoom = !_anomalyCapturedInRoom && (anomalySprite != null || visitCount >= 2 || hasRankBonus || (Mathf.Abs(roomID.GetHashCode()) % 2 == 0));

            if (imgHiddenAnomaly != null)
            {
                imgHiddenAnomaly.sprite = anomalySprite;
                imgHiddenAnomaly.color = new Color(0.02f, 0.04f, 0.03f, 0f);
                imgHiddenAnomaly.gameObject.SetActive(_hasAnomalyInRoom);
            }

            _currentClueText = BuildClueText(themeID, roomName, visitCount);
            ResetOverlaysImmediate();
            UpdateStatusText();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_battery <= 5f) return;
            _isHolding = true;
            _fx?.PlaySfx("sfx_nvg_on");
        }

        public void OnPointerUp(PointerEventData eventData) => ReleaseHold();
        public void OnPointerExit(PointerEventData eventData) => ReleaseHold();

        private void ReleaseHold()
        {
            if (!_isHolding) return;
            _isHolding = false;
            _scanProgress = 0f;
            ResetOverlaysImmediate();
            UpdateStatusText();
        }

        private void Update()
        {
            if (_isHolding)
            {
                float rankEff = OfficeCareerManager.Profile.rankIndex >= 2 ? 0.8f : 1.0f;
                float itemEff = _hasBatteryItem ? 0.5f : 1.0f;
                _battery -= baseDrainPerSec * rankEff * itemEff * Time.unscaledDeltaTime;

                if (_battery <= 0f)
                {
                    _battery = 0f;
                    ReleaseHold();
                    return;
                }

                // 야간투시 녹색 노이즈 미세 깜빡임 연출
                float noiseAmp = _hasEnergyNoise ? 0.14f : 0.06f;
                float flicker = 0.28f + Mathf.PerlinNoise(Time.unscaledTime * 22f, 0f) * noiseAmp;
                if (imgNightVisionOverlay != null)
                {
                    imgNightVisionOverlay.gameObject.SetActive(true);
                    imgNightVisionOverlay.color = new Color(0.08f, 0.82f, 0.36f, flicker);
                }

                // 숨은 이상현상 스캔 진행
                if (_hasAnomalyInRoom && !_anomalyCapturedInRoom)
                {
                    _scanProgress += Time.unscaledDeltaTime;
                    float ratio = Mathf.Clamp01(_scanProgress / scanCompleteSeconds);

                    if (imgHiddenAnomaly != null)
                    {
                        imgHiddenAnomaly.gameObject.SetActive(true);
                        // 어둠 속 검은 형체가 서서히 윤곽을 드러냄
                        imgHiddenAnomaly.color = new Color(0.01f, 0.02f, 0.02f, Mathf.Lerp(0.15f, 0.88f, ratio));
                    }

                    if (txtWhisperOverlay != null)
                    {
                        txtWhisperOverlay.gameObject.SetActive(true);
                        txtWhisperOverlay.text = $"[이상 신호 감지 중... {Mathf.RoundToInt(ratio * 100)}%] 화면을 유지하십시오";
                    }

                    if (_scanProgress >= scanCompleteSeconds)
                    {
                        CaptureAnomaly();
                    }
                }
                else if (txtWhisperOverlay != null)
                {
                    txtWhisperOverlay.gameObject.SetActive(true);
                    txtWhisperOverlay.text = _anomalyCapturedInRoom
                        ? "[NVG] 이 구역의 이상 증거는 이미 바디캠에 기록되었습니다."
                        : "[NVG] 특이 실루엣 없음 — 주변 소음만 녹음 중...";
                }
            }
            else
            {
                if (_battery < 100f)
                    _battery = Mathf.Min(100f, _battery + rechargePerSec * Time.unscaledDeltaTime);
            }

            UpdateStatusText();
        }

        private void CaptureAnomaly()
        {
            _anomalyCapturedInRoom = true;
            string key = $"{_currentThemeID}_{_currentRoomID}";
            _sessionCapturedKeys.Add(key);
            OfficeCareerManager.RegisterAnomaly(key);

            _fx?.PlaySfx("sfx_glitch");
            _fx?.PlaySfx("sfx_alert");

            if (txtWhisperOverlay != null)
            {
                txtWhisperOverlay.gameObject.SetActive(true);
                txtWhisperOverlay.text = $"<color=#FDE68A><b>[바디캠 증거 확보!]</b> {_currentClueText}</color>";
            }

            OnAnomalyDiscovered?.Invoke(key, _currentClueText);
        }

        private void ResetOverlaysImmediate()
        {
            if (imgNightVisionOverlay != null)
                imgNightVisionOverlay.gameObject.SetActive(false);
            if (imgHiddenAnomaly != null)
                imgHiddenAnomaly.color = new Color(0.01f, 0.02f, 0.02f, 0f);
            if (txtWhisperOverlay != null && !_anomalyCapturedInRoom)
                txtWhisperOverlay.gameObject.SetActive(false);
        }

        private void UpdateStatusText()
        {
            if (txtNvgStatus == null) return;
            string mode = _isHolding ? "<color=#4ADE80>NVG ON</color>" : "화면 꾹 눌러 야간투시";
            txtNvgStatus.text = $"{mode} | BAT {Mathf.RoundToInt(_battery)}%";
        }

        private string BuildClueText(string themeID, string roomName, int visits)
        {
            if (themeID == "AQUA")
                return visits >= 2
                    ? $"[{roomName}] 재방문 시 유리 너머 검은 실루엣 위치가 이전보다 가까워짐."
                    : $"[{roomName}] 좌측 어둠 속에서 사람 형태의 검은 그림자 및 젖은 숨소리 포착.";
            if (themeID == "SCHOOL")
                return visits >= 2
                    ? $"[{roomName}] 닫혀 있던 문틈 뒤로 특징 없는 검은 형체가 서 있음."
                    : $"[{roomName}] 복도 끝 음영 구역에서 움직이지 않는 검은 인영 녹화됨.";
            return $"[{roomName}] 육안으로 보이지 않던 미확인 검은 실루엣 바디캠 기록 완료.";
        }
    }
}