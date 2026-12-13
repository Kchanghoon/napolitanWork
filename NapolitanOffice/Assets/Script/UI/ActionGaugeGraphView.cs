using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Napolitan.UI
{
    /// <summary>
    /// 정신력/행동 수치(AP)를 실시간 가로 그래프 바 + 10칸 세그먼트 + 변화량(-/+) 배지로 표현
    /// </summary>
    public class ActionGaugeGraphView : MonoBehaviour
    {
        [SerializeField] private Image imgFillBar;
        [SerializeField] private Image imgTrailBar;
        [SerializeField] private TMP_Text txtValue;
        [SerializeField] private TMP_Text txtDelta;

        [Header("상태별 색상")]
        [SerializeField] private Color colSafe = new Color(0.24f, 0.82f, 0.62f, 1f);
        [SerializeField] private Color colWarn = new Color(0.96f, 0.74f, 0.24f, 1f);
        [SerializeField] private Color colDanger = new Color(0.95f, 0.24f, 0.30f, 1f);

        private float _targetRatio = 1f;
        private float _displayRatio = 1f;
        private float _trailRatio = 1f;
        private int _lastAp = -1;
        private float _deltaTimer = 0f;

        public void SetValue(int currentAp, int maxAp)
        {
            int safeMax = Mathf.Max(1, maxAp);
            int clamped = Mathf.Clamp(currentAp, 0, safeMax);
            _targetRatio = (float)clamped / safeMax;

            if (txtValue != null)
                txtValue.text = $"정신력 {clamped}/{safeMax}";

            if (_lastAp >= 0 && _lastAp != clamped && txtDelta != null)
            {
                int diff = clamped - _lastAp;
                txtDelta.text = diff > 0 ? $"<color=#4ADE80>+{diff}</color>" : $"<color=#FF4D5A>{diff}</color>";
                txtDelta.gameObject.SetActive(true);
                _deltaTimer = 2.2f;
            }
            else if (_lastAp < 0)
            {
                _displayRatio = _targetRatio;
                _trailRatio = _targetRatio;
                if (txtDelta != null) txtDelta.gameObject.SetActive(false);
            }

            _lastAp = clamped;
            ApplyFillImmediate();
        }

        public void ResetTracker()
        {
            _lastAp = -1;
            _deltaTimer = 0f;
            if (txtDelta != null) txtDelta.gameObject.SetActive(false);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _displayRatio = Mathf.Lerp(_displayRatio, _targetRatio, dt * 10f);
            _trailRatio = Mathf.MoveTowards(_trailRatio, _targetRatio, dt * 0.35f);

            ApplyFillImmediate();

            if (_deltaTimer > 0f && txtDelta != null)
            {
                _deltaTimer -= dt;
                if (_deltaTimer <= 0f)
                    txtDelta.gameObject.SetActive(false);
            }
        }

        private void ApplyFillImmediate()
        {
            Color targetColor = _targetRatio >= 0.6f ? colSafe : (_targetRatio >= 0.3f ? colWarn : colDanger);

            // 위험 구간(30% 미만) 펄스 점멸
            if (_targetRatio < 0.3f)
            {
                float pulse = 0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 8f);
                targetColor = Color.Lerp(targetColor, Color.white, (1f - pulse) * 0.35f);
            }

            if (imgFillBar != null)
            {
                imgFillBar.fillAmount = _displayRatio;
                imgFillBar.color = targetColor;
            }
            if (imgTrailBar != null)
            {
                imgTrailBar.fillAmount = Mathf.Max(_trailRatio, _displayRatio);
            }
        }
    }
}
