using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Noctal
{
    public sealed class NoctalVitalsHud : MonoBehaviour
    {
        [SerializeField] private Image frame;
        [SerializeField] private Sprite emptyFrame;
        [SerializeField] private Sprite detailedFrame;
        [SerializeField] private Sprite emptyHeart;
        [SerializeField] private Sprite fullHeart;
        [SerializeField] private Image energyFill;

        private const int DetailedFrameCapacity = 5;
        private readonly List<Image> hearts = new List<Image>();
        private int displayedCapacity;
        private float displayedHealth = -1;

        public void Refresh(TlamaniVitals vitals, TlamaniAbilities abilities)
        {
            int capacity = vitals.MaximumHealth;
            if (displayedCapacity != capacity) LayoutHearts(capacity);
            if (displayedHealth != vitals.Health)
            {
                for (int i = 0; i < capacity; i++)
                    hearts[i].fillAmount = Mathf.Clamp01(vitals.Health - i);
                displayedHealth = vitals.Health;
            }

            energyFill.fillAmount = abilities.MaximumEnergy > 0f ? abilities.Energy / abilities.MaximumEnergy : 0f;
        }

        private void LayoutHearts(int capacity)
        {
            bool useDetailedFrame = capacity == DetailedFrameCapacity;
            frame.sprite = useDetailedFrame ? detailedFrame : emptyFrame;
            while (hearts.Count < capacity)
            {
                var slot = new GameObject($"Corazón {hearts.Count + 1}", typeof(RectTransform), typeof(Image));
                slot.transform.SetParent(frame.transform, false);
                var background = slot.GetComponent<Image>();
                background.sprite = emptyHeart;
                background.raycastTarget = false;
                var fill = new GameObject("Vida", typeof(RectTransform), typeof(Image));
                fill.transform.SetParent(slot.transform, false);
                var image = fill.GetComponent<Image>();
                image.sprite = fullHeart;
                image.raycastTarget = false;
                image.type = Image.Type.Filled;
                image.fillMethod = Image.FillMethod.Horizontal;
                image.fillOrigin = (int)Image.OriginHorizontal.Left;
                image.rectTransform.anchorMin = Vector2.zero;
                image.rectTransform.anchorMax = Vector2.one;
                image.rectTransform.offsetMin = image.rectTransform.offsetMax = Vector2.zero;
                hearts.Add(image);
            }

            // The usable strip on the 64×23 frame is 40 source pixels wide.
            float unitsPerPixel = frame.rectTransform.rect.width / 64f;
            float pitch = Mathf.Min(8f, 40f / capacity);
            float scale = useDetailedFrame ? 1f : Mathf.Min(1f, pitch / 9.5f);
            for (int i = 0; i < hearts.Count; i++)
            {
                Image heart = hearts[i];
                heart.transform.parent.gameObject.SetActive(i < capacity);
                RectTransform rect = (RectTransform)heart.transform.parent;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
                rect.anchoredPosition = new Vector2(i * pitch, -7f - (8f - 8f * scale) * 0.5f) * unitsPerPixel;
                rect.sizeDelta = new Vector2(9f, 8f) * (scale * unitsPerPixel);
            }
            displayedCapacity = capacity;
            displayedHealth = -1;
        }
    }
}
