using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using Napolitan.Core.Engine;
using Napolitan.Core.Upgrade;
using Napolitan.FX;

namespace Napolitan.UI
{
    public class BodycamNightVisionController : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [Header("바디캠 야간투시 레이어")]
        [SerializeField] private Image imgNightVisionOverlay;
        [SerializeField] private Image imgHiddenAnomaly;
        [SerializeField] private TMP_Text txtNvgStatus;
        [SerializeField] private TMP_Text txtWhisperOverlay;

        [Header("Patch 02: 인영 녹화 스냅샷 뷰어")]
        [SerializeField] private GameObject captureSnapshotPanel;
        [SerializeField] private Image imgCapturedPhoto;
        [SerializeField] private TMP_Text txtCapturedCaption;
        [SerializeField] private Button btnCloseSnapshot;
        [SerializeField] private Button btnReplaySnapshot;

        [Header("밸런스 설정")]
        [SerializeField] private float baseDrainPerSec = 26f;
        [SerializeField] private float rechargePerSec = 18f;
        [SerializeField] private float scanCompleteSeconds = 1.5f;
        [SerializeField] private float snapshotHoldSeconds = 4.2f;

        public event Action<string, string> OnAnomalyDiscovered;

        private bool _isHolding;
        private float _battery = 100f;
        private float _scanProgress = 0f;
        private float _snapshotTimer = 0f;
        private bool _hasAnomalyInRoom;
        private bool _anomalyCapturedInRoom;
        private bool _hasBatteryItem;
        private bool _hasEnergyNoise;

        private string _currentThemeID;
        private string _currentRoomID;
        private string _currentRoomName;
        private string _currentClueText;
        private Sprite _currentCapturePhotoSprite;
        private readonly HashSet<string> _sessionCapturedKeys = new HashSet<string>();
        private readonly Dictionary<string, Sprite> _texSpriteCache = new Dictionary<string, Sprite>();

        private NapolitanFxController _fx;
        private Sprite _defaultSilhouette;

        public int SessionAnomaliesCount => _sessionCapturedKeys.Count;

        private void Awake()
        {
            _fx = FindAnyObjectByType<NapolitanFxController>();
            _defaultSilhouette = LoadSpriteOrTex("UI/silhouette_default");

            if (btnCloseSnapshot != null)
                btnCloseSnapshot.onClick.AddListener(HideSnapshotPanel);
            if (btnReplaySnapshot != null)
            {
                btnReplaySnapshot.onClick.AddListener(() => ShowSnapshotPanel(manualOpen: true));
                btnReplaySnapshot.gameObject.SetActive(false);
            }

            HideSnapshotPanel();
            ResetOverlaysImmediate();
        }

        public void BeginRunSession(bool hasBatteryItem, bool hasEnergyNoise)
        {
            _sessionCapturedKeys.Clear();
            _hasBatteryItem = hasBatteryItem;
            _hasEnergyNoise = hasEnergyNoise;
            _battery = 100f;
            _isHolding = false;
            HideSnapshotPanel();
            ResetOverlaysImmediate();
        }

        public void SetRoomContext(string themeID, string roomID, string roomName, int visitCount)
        {
            SetRoomContext(null, themeID, roomID, roomName, visitCount);
        }

        public void SetRoomContext(GameEngine engine, string themeID, string roomID, string roomName, int visitCount)
        {
            _currentThemeID = themeID;
            _currentRoomID = roomID;
            _currentRoomName = roomName;
            _isHolding = false;
            _scanProgress = 0f;

            string key = $"{themeID}_{roomID}";
            _anomalyCapturedInRoom = _sessionCapturedKeys.Contains(key);

            Sprite roomAnomaly = LoadAnomalySprite(themeID, roomID);
            _currentCapturePhotoSprite = roomAnomaly != null ? roomAnomaly : LoadCapturePhotoFallback(themeID);

            bool hasRankBonus = OfficeCareerManager.Profile.rankIndex >= 4;
            _hasAnomalyInRoom = !_anomalyCapturedInRoom &&
                (roomAnomaly != null || visitCount >= 2 || hasRankBonus || (Mathf.Abs(roomID.GetHashCode()) % 2 == 0));

            if (imgHiddenAnomaly != null)
            {
                imgHiddenAnomaly.sprite = _currentCapturePhotoSprite != null ? _currentCapturePhotoSprite : _defaultSilhouette;
                imgHiddenAnomaly.color = new Color(1f, 1f, 1f, 0f);
                imgHiddenAnomaly.gameObject.SetActive(_hasAnomalyInRoom);
            }

            if (btnReplaySnapshot != null)
                btnReplaySnapshot.gameObject.SetActive(_anomalyCapturedInRoom && _currentCapturePhotoSprite != null);

            _currentClueText = RuleConsistencyGuard.BuildActiveRuleAnomalyClue(
                engine != null ? engine.State : null,
                engine != null ? engine.Bundle : null,
                roomName,
                visitCount
            );

            HideSnapshotPanel();
            ResetOverlaysImmediate();
            UpdateStatusText();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (captureSnapshotPanel != null && captureSnapshotPanel.activeSelf) return;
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
            if (_snapshotTimer > 0f)
            {
                _snapshotTimer -= Time.unscaledDeltaTime;
                if (_snapshotTimer <= 0f)
                    HideSnapshotPanel();
            }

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

                float noiseAmp = _hasEnergyNoise ? 0.16f : 0.08f;
                float flicker = 0.65f + Mathf.PerlinNoise(Time.unscaledTime * 22f, 0f) * noiseAmp;
                if (imgNightVisionOverlay != null)
                {
                    imgNightVisionOverlay.gameObject.SetActive(true);
                    imgNightVisionOverlay.color = imgNightVisionOverlay.sprite != null
                        ? new Color(1f, 1f, 1f, Mathf.Clamp01(flicker))
                        : new Color(0.08f, 0.82f, 0.36f, flicker * 0.45f);
                }

                if (_hasAnomalyInRoom && !_anomalyCapturedInRoom)
                {
                    _scanProgress += Time.unscaledDeltaTime;
                    float ratio = Mathf.Clamp01(_scanProgress / scanCompleteSeconds);

                    if (imgHiddenAnomaly != null)
                    {
                        imgHiddenAnomaly.gameObject.SetActive(true);
                        imgHiddenAnomaly.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.24f, 0.96f, ratio));
                    }

                    if (txtWhisperOverlay != null)
                    {
                        txtWhisperOverlay.gameObject.SetActive(true);
                        txtWhisperOverlay.text = $"[이상 신호 감지 중... {Mathf.RoundToInt(ratio * 100)}%] 화면을 유지하십시오";
                    }

                    if (_scanProgress >= scanCompleteSeconds)
                        CaptureAnomaly();
                }
                else if (txtWhisperOverlay != null)
                {
                    txtWhisperOverlay.gameObject.SetActive(true);
                    txtWhisperOverlay.text = _anomalyCapturedInRoom
                        ? "[NVG] 이 구역의 인영 사진이 이미 녹화되었습니다."
                        : "[NVG] 특이 실루엣 없음 — 주변 소음만 녹음 중...";
                }
            }
            else if (_battery < 100f)
            {
                _battery = Mathf.Min(100f, _battery + rechargePerSec * Time.unscaledDeltaTime);
            }

            UpdateStatusText();
        }

        private void CaptureAnomaly()
        {
            _anomalyCapturedInRoom = true;
            _isHolding = false;
            _scanProgress = 0f;

            string key = $"{_currentThemeID}_{_currentRoomID}";
            _sessionCapturedKeys.Add(key);
            OfficeCareerManager.RegisterAnomaly(key);

            _fx?.PlaySfx("sfx_sudden_event");
            _fx?.PlaySfx("sfx_glitch");

            if (btnReplaySnapshot != null && _currentCapturePhotoSprite != null)
                btnReplaySnapshot.gameObject.SetActive(true);

            ShowSnapshotPanel(manualOpen: false);

            if (txtWhisperOverlay != null)
            {
                txtWhisperOverlay.gameObject.SetActive(true);
                txtWhisperOverlay.text = $"<color=#FDE68A><b>[인영 녹화 완료]</b> {_currentClueText}</color>";
            }

            OnAnomalyDiscovered?.Invoke(key, _currentClueText);
        }

        private void ShowSnapshotPanel(bool manualOpen)
        {
            if (captureSnapshotPanel == null) return;
            if (imgCapturedPhoto != null)
            {
                imgCapturedPhoto.sprite = _currentCapturePhotoSprite != null ? _currentCapturePhotoSprite : _defaultSilhouette;
                imgCapturedPhoto.color = Color.white;
                imgCapturedPhoto.enabled = imgCapturedPhoto.sprite != null;
            }
            if (txtCapturedCaption != null)
                txtCapturedCaption.text = $"<color=#4ADE80><b>● REC CAPTURED</b></color>  [{_currentRoomName}] 검은 인영 녹화 사진  (탭하여 닫기)";

            captureSnapshotPanel.SetActive(true);
            _snapshotTimer = manualOpen ? 0f : snapshotHoldSeconds;
        }

        private void HideSnapshotPanel()
        {
            _snapshotTimer = 0f;
            if (captureSnapshotPanel != null)
                captureSnapshotPanel.SetActive(false);
        }

        private Sprite LoadAnomalySprite(string themeID, string roomID)
        {
            var spr = LoadSpriteOrTex($"Themes/{themeID}/ANOMALY/{roomID}");
            if (spr != null) return spr;

            var all = Resources.LoadAll<Sprite>($"Themes/{themeID}/ANOMALY");
            if (all != null)
            {
                for (int i = 0; i < all.Length; i++)
                {
                    if (string.Equals(all[i].name, roomID, StringComparison.OrdinalIgnoreCase))
                        return all[i];
                }
            }
            return null;
        }

        private Sprite LoadCapturePhotoFallback(string themeID)
        {
            var spr = LoadSpriteOrTex($"Themes/{themeID}/ANOMALY/anomaly_capture_default");
            if (spr != null) return spr;

            var all = Resources.LoadAll<Sprite>($"Themes/{themeID}/ANOMALY");
            if (all != null && all.Length > 0) return all[0];

            spr = LoadSpriteOrTex("UI/anomaly_capture_default");
            return spr != null ? spr : _defaultSilhouette;
        }

        private Sprite LoadSpriteOrTex(string path)
        {
            var spr = Resources.Load<Sprite>(path);
            if (spr != null) return spr;

            var tex = Resources.Load<Texture2D>(path);
            if (tex == null) return null;

            if (_texSpriteCache.TryGetValue(path, out var cached) && cached != null)
                return cached;

            var created = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            created.name = tex.name;
            _texSpriteCache[path] = created;
            return created;
        }

        private void ResetOverlaysImmediate()
        {
            if (imgNightVisionOverlay != null)
                imgNightVisionOverlay.gameObject.SetActive(false);
            if (imgHiddenAnomaly != null)
                imgHiddenAnomaly.color = new Color(1f, 1f, 1f, 0f);
            if (txtWhisperOverlay != null && !_anomalyCapturedInRoom)
                txtWhisperOverlay.gameObject.SetActive(false);
        }

        private void UpdateStatusText()
        {
            if (txtNvgStatus == null) return;
            string mode = _isHolding ? "<color=#4ADE80>NVG ON</color>" : "꾹 눌러 야간투시";
            txtNvgStatus.text = $"{mode} | BAT {Mathf.RoundToInt(_battery)}%";
        }
    }
}
