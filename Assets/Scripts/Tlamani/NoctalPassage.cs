using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Noctal
{
    internal sealed class NoctalPassage
    {
        private readonly Canvas canvas;
        private readonly CanvasGroup curtain;
        private float entranceShade;

        private NoctalPassage(Canvas canvas, CanvasGroup curtain, bool arrived)
        {
            this.canvas = canvas;
            this.curtain = curtain;
            entranceShade = arrived ? 1f : 0f;
            SetShade(entranceShade);
        }

        public static NoctalPassage Create(bool arrived)
        {
            var layer = new GameObject("Oscuridad del túnel", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            var canvas = layer.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 31500;
            var curtain = layer.GetComponent<CanvasGroup>();
            curtain.blocksRaycasts = false;
            curtain.interactable = false;

            var dark = new GameObject("Oscuridad", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)dark.transform;
            rect.SetParent(layer.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var image = dark.GetComponent<Image>();
            image.color = Color.black;
            image.raycastTarget = false;
            return new NoctalPassage(canvas, curtain, arrived);
        }

        public void UpdateShade(float approachShade)
        {
            entranceShade = Mathf.MoveTowards(entranceShade, 0f, Time.deltaTime / .9f);
            SetShade(Mathf.Max(entranceShade, approachShade));
        }

        public IEnumerator Close(Action loadScene)
        {
            const float duration = .32f;
            float initial = curtain.alpha;
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                SetShade(Mathf.SmoothStep(initial, 1f, elapsed / duration));
                yield return null;
            }

            SetShade(1f);
            yield return null;
            loadScene();
        }

        private void SetShade(float shade)
        {
            if (curtain.alpha != shade) curtain.alpha = shade;
            bool visible = shade > 0f;
            if (canvas.enabled != visible) canvas.enabled = visible;
        }
    }
}
