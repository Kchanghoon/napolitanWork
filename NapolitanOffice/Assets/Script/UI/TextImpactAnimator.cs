using System.Collections;
using UnityEngine;
using TMPro;

namespace Napolitan.UI
{
    public enum TextImpactType
    {
        None,
        WrongChoice,   // 잘못된 선택: 빨간색 플래시 + 강한 좌우 흔들림 + 미세 글리치
        SuddenEvent    // 돌발 이벤트: 스케일 팝 + 전자 노이즈 떨림 + 경고 점멸
    }

    /// <summary>
    /// 로그 텍스트 라인 개별 이펙트 애니메이터 (잘못된 선택 / 돌발 이벤트 전용)
    /// </summary>
    public class TextImpactAnimator : MonoBehaviour
    {
        private TMP_Text _tmp;
        private RectTransform _rt;
        private Coroutine _co;

        private void Awake()
        {
            _tmp = GetComponent<TMP_Text>();
            _rt = GetComponent<RectTransform>();
        }

        public void Play(TextImpactType type)
        {
            if (type == TextImpactType.None) return;
            if (_tmp == null) _tmp = GetComponent<TMP_Text>();
            if (_rt == null) _rt = GetComponent<RectTransform>();

            if (_co != null) StopCoroutine(_co);
            _co = StartCoroutine(type == TextImpactType.WrongChoice ? CoWrongChoice() : CoSuddenEvent());
        }

        private IEnumerator CoWrongChoice()
        {
            Color dangerRed = new Color(1.0f, 0.24f, 0.30f, 1f);
            Color flashWhite = new Color(1.0f, 0.78f, 0.78f, 1f);

            float duration = 0.65f;
            float elapsed = 0f;
            Vector4 origMargin = _tmp != null ? _tmp.margin : Vector4.zero;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = elapsed / duration;
                float damp = 1f - t;

                if (_tmp != null)
                {
                    float jitterX = Mathf.Sin(elapsed * 85f) * 14f * damp;
                    float jitterY = Mathf.Cos(elapsed * 62f) * 3f * damp;
                    _tmp.margin = new Vector4(origMargin.x + jitterX, origMargin.y + jitterY, origMargin.z - jitterX, origMargin.w);
                    _tmp.color = Color.Lerp(flashWhite, dangerRed, Mathf.PingPong(elapsed * 14f, 1f) * damp + (1f - damp));
                }
                yield return null;
            }

            if (_tmp != null)
            {
                _tmp.margin = origMargin;
                _tmp.color = dangerRed;
            }
            _co = null;
        }

        private IEnumerator CoSuddenEvent()
        {
            Color baseCol = _tmp != null ? _tmp.color : Color.white;
            Color warnAmber = new Color(1.0f, 0.84f, 0.32f, 1f);
            Vector4 origMargin = _tmp != null ? _tmp.margin : Vector4.zero;

            float duration = 0.85f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = elapsed / duration;
                float damp = 1f - t;

                // 초반 팝-인 스케일 + 불규칙 글리치 스파이크
                float scalePop = 1f + Mathf.Sin(Mathf.Clamp01(t * 3.5f) * Mathf.PI) * 0.06f * damp;
                if (_rt != null)
                    _rt.localScale = new Vector3(scalePop, scalePop, 1f);

                if (_tmp != null)
                {
                    float spike = (Random.value > 0.72f) ? Random.Range(-10f, 10f) * damp : 0f;
                    _tmp.margin = new Vector4(origMargin.x + spike, origMargin.y, origMargin.z - spike, origMargin.w);
                    float flicker = (Random.value > 0.82f && damp > 0.25f) ? 0.45f : 1f;
                    Color c = Color.Lerp(baseCol, warnAmber, damp * 0.7f);
                    c.a = flicker;
                    _tmp.color = c;
                }
                yield return null;
            }

            if (_rt != null) _rt.localScale = Vector3.one;
            if (_tmp != null)
            {
                _tmp.margin = origMargin;
                baseCol.a = 1f;
                _tmp.color = baseCol;
            }
            _co = null;
        }
    }
}
