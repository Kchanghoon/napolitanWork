using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Napolitan.UI
{
    public class ModalScrollFixer : MonoBehaviour
    {
        private Coroutine _co;

        private void OnEnable()
        {
            if (_co != null) StopCoroutine(_co);
            _co = StartCoroutine(CoRebuildAndReset());
        }

        private IEnumerator CoRebuildAndReset()
        {
            ApplyFixOnce();
            yield return null;
            ApplyFixOnce();
            yield return new WaitForEndOfFrame();
            ApplyFixOnce();
            _co = null;
        }

        public void ApplyFixOnce()
        {
            var scrolls = GetComponentsInChildren<ScrollRect>(true);
            for (int i = 0; i < scrolls.Length; i++)
            {
                var sr = scrolls[i];
                if (sr == null || sr.content == null) continue;

                var vlg = sr.content.GetComponent<VerticalLayoutGroup>();
                if (vlg != null)
                {
                    if (vlg.padding.left < 32) vlg.padding.left = 32;
                    if (vlg.padding.right < 32) vlg.padding.right = 32;
                    if (vlg.padding.top < 26) vlg.padding.top = 26;
                    if (vlg.padding.bottom < 26) vlg.padding.bottom = 26;
                    vlg.childControlWidth = true;
                    vlg.childControlHeight = true;
                    vlg.childForceExpandWidth = true;
                    vlg.childForceExpandHeight = false;
                }

                for (int c = 0; c < sr.content.childCount; c++)
                {
                    var childCsf = sr.content.GetChild(c).GetComponent<ContentSizeFitter>();
                    if (childCsf != null) Destroy(childCsf);
                }

                var texts = sr.content.GetComponentsInChildren<TMP_Text>(true);
                for (int t = 0; t < texts.Length; t++)
                {
                    texts[t].textWrappingMode = TextWrappingModes.Normal;
                    if (texts[t].margin.x < 6f)
                        texts[t].margin = new Vector4(6f, 4f, 6f, 4f);
                }

                LayoutRebuilder.ForceRebuildLayoutImmediate(sr.content);
                Canvas.ForceUpdateCanvases();
                sr.content.anchoredPosition = Vector2.zero;
                sr.verticalNormalizedPosition = 1f;
            }
        }
    }
}
