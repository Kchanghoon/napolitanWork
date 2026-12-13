using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Napolitan.FX
{
    public class NapolitanFxController : MonoBehaviour
    {
        [Header("연출 타겟 UI")]
        [SerializeField] private RectTransform shakeTarget;      // SafeAreaPanel
        [SerializeField] private Image screenOverlay;            // 최상단 전체 화면 오버레이
        [SerializeField] private TMP_Text txtTime;               // 상단 시계 텍스트 (CLOCK_GOLD용)

        [Header("오디오 소스")]
        [SerializeField] private AudioSource bgmSource;
        [SerializeField] private AudioSource sfxSource;

        private Vector2 _originPos;
        private bool _isBgmMuted;
        public bool IsTypeSlow { get; private set; }

        void Awake()
        {
            if (shakeTarget != null)
                _originPos = shakeTarget.anchoredPosition;

            if (screenOverlay != null)
            {
                screenOverlay.color = new Color(0, 0, 0, 0);
                screenOverlay.raycastTarget = false;
            }
        }

        public static bool IsPointerPressedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                return true;
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
                return true;
            return false;
#else
            return Input.GetMouseButtonDown(0);
#endif
        }

        public void PlayThemeBgm(string themeID)
        {
            if (bgmSource == null) return;
            var clip = Resources.Load<AudioClip>($"Themes/{themeID}/Audio/bgm_main");
            if (clip != null)
            {
                bgmSource.clip = clip;
                bgmSource.loop = true;
                bgmSource.mute = false;
                _isBgmMuted = false;
                bgmSource.Play();
            }
        }

        public void PlaySfx(string sfxName)
        {
            if (sfxSource == null || string.IsNullOrEmpty(sfxName)) return;
            var clip = Resources.Load<AudioClip>($"Common/Audio/{sfxName}");
            if (clip != null)
                sfxSource.PlayOneShot(clip);
        }

        public void ExecuteFxList(List<string> fxList)
        {
            IsTypeSlow = false;
            if (fxList == null || fxList.Count == 0) return;

            foreach (string raw in fxList)
            {
                string fx = raw.Trim().ToUpperInvariant();
                switch (fx)
                {
                    case "GLITCH":
                        StartCoroutine(CoGlitch());
                        PlaySfx("sfx_glitch");
                        break;
                    case "SHAKE":
                        StartCoroutine(CoShake(0.45f, 18f));
                        break;
                    case "RED_FLASH":
                        StartCoroutine(CoFlash(new Color(0.85f, 0.05f, 0.08f, 0.55f), 0.35f));
                        break;
                    case "YELLOW_LIGHT":
                        StartCoroutine(CoFlash(new Color(1.0f, 0.92f, 0.55f, 0.45f), 1.2f));
                        break;
                    case "FADE_BLACK":
                        StartCoroutine(CoFadeBlack(1.0f));
                        break;
                    case "BGM_MUTE":
                        if (bgmSource != null)
                        {
                            _isBgmMuted = true;
                            bgmSource.mute = true;
                        }
                        break;
                    case "CLOCK_GOLD":
                        if (txtTime != null)
                            txtTime.color = new Color(1.0f, 0.84f, 0.25f, 1f);
                        break;
                    case "TYPE_SLOW":
                        IsTypeSlow = true;
                        break;
                    case "INK_SFX":
                        PlaySfx("sfx_ink");
                        break;
                    case "PEN_SFX":
                        PlaySfx("sfx_pen");
                        break;
                }
            }
        }

        public void ResetOverlays()
        {
            IsTypeSlow = false;
            if (screenOverlay != null)
                screenOverlay.color = new Color(0, 0, 0, 0);
            if (txtTime != null)
                txtTime.color = new Color(0.90f, 0.30f, 0.34f, 1f);
            if (bgmSource != null && _isBgmMuted)
            {
                _isBgmMuted = false;
                bgmSource.mute = false;
            }
        }

        private IEnumerator CoShake(float duration, float magnitude)
        {
            if (shakeTarget == null) yield break;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                float x = Random.Range(-1f, 1f) * magnitude;
                float y = Random.Range(-1f, 1f) * magnitude;
                shakeTarget.anchoredPosition = _originPos + new Vector2(x, y);
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            shakeTarget.anchoredPosition = _originPos;
        }

        private IEnumerator CoGlitch()
        {
            if (shakeTarget == null) yield break;
            for (int i = 0; i < 6; i++)
            {
                shakeTarget.anchoredPosition = _originPos + new Vector2(Random.Range(-28f, 28f), 0f);
                if (screenOverlay != null)
                    screenOverlay.color = (i % 2 == 0) ? new Color(1f, 0.1f, 0.2f, 0.20f) : new Color(0.1f, 0.9f, 1f, 0.16f);
                yield return new WaitForSecondsRealtime(0.04f);
            }
            shakeTarget.anchoredPosition = _originPos;
            if (screenOverlay != null)
                screenOverlay.color = new Color(0, 0, 0, 0);
        }

        private IEnumerator CoFlash(Color flashColor, float duration)
        {
            if (screenOverlay == null) yield break;
            screenOverlay.color = flashColor;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                float alpha = Mathf.Lerp(flashColor.a, 0f, elapsed / duration);
                screenOverlay.color = new Color(flashColor.r, flashColor.g, flashColor.b, alpha);
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            screenOverlay.color = new Color(0, 0, 0, 0);
        }

        private IEnumerator CoFadeBlack(float duration)
        {
            if (screenOverlay == null) yield break;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                float alpha = Mathf.Lerp(0f, 1f, elapsed / duration);
                screenOverlay.color = new Color(0f, 0f, 0f, alpha);
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            screenOverlay.color = Color.black;
        }
    }
}