using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Mosaic
{
    public sealed class ResultFeedback : MonoBehaviour
    {
        public MosaicView view;
        public Image[] confetti;
        public float duration = 2.5f;
        public Color success = new Color32(18, 123, 86, 255);
        public Color failure = new Color32(182, 59, 52, 255);

        public void Present(bool won)
        {
            StopAllCoroutines();
            StartCoroutine(Animate(won));
        }

        private IEnumerator Animate(bool won)
        {
            Color accent = won ? success : failure;
            view.next.interactable = !won;
            for (float time = 0; time < duration; time += Time.unscaledDeltaTime)
            {
                float t = time / duration;
                float pulse = Mathf.Sin(t * Mathf.PI * 6);
                view.verdict.color = Color.Lerp(accent, view.ink, (pulse + 1) * .35f);
                view.resultSlot.localScale = Vector3.one * (1 + pulse * .04f);
                view.verdict.rectTransform.localRotation = Quaternion.Euler(0, 0, won ? 0 : pulse * 4 * (1 - t));
                for (int i = 0; i < confetti.Length; i++)
                {
                    var part = confetti[i];
                    part.enabled = won;
                    if (!won) continue;
                    float progress = Mathf.Clamp01((t - (i % 5) * .04f) * 1.2f);
                    float side = i % 2 == 0 ? 1 : -1;
                    part.rectTransform.anchoredPosition = new Vector2(
                        side * (172 - progress * (50 + i * 5 % 160)),
                        15 + (180 + i * 29 % 140) * 4 * progress * (1 - progress) - 145 * progress);
                    part.rectTransform.localRotation = Quaternion.Euler(0, 0, i * 31 + 470 * progress);
                    part.enabled = progress > 0 && progress < 1;
                }
                yield return null;
            }
            view.verdict.color = accent;
            ResetVisuals();
        }

        private void OnDisable() => ResetVisuals();

        private void ResetVisuals()
        {
            view.next.interactable = true;
            view.resultSlot.localScale = Vector3.one;
            view.verdict.rectTransform.localRotation = Quaternion.identity;
            foreach (var part in confetti) part.enabled = false;
        }
    }
}
