using UnityEngine;
using UnityEngine.UI;

namespace Noctal
{
    [RequireComponent(typeof(Image))]
    public sealed class FinalBossHealthBar : MonoBehaviour
    {
        [SerializeField] private Sprite[] appearance;
        [SerializeField] private Sprite frame;
        [SerializeField] private Image fill;
        private Image border;
        private NoctalEnemy boss;
        private float started;
        private const float FrameDuration = .14f;
        public float DisplayedHealth => fill.fillAmount;
        public bool IsAppearing => border.sprite != frame;

        public void Begin(NoctalEnemy enemy)
        {
            boss = enemy;
            border = GetComponent<Image>();
            started = Time.time;
            border.sprite = appearance[0];
            fill.fillAmount = 0;
        }

        private void LateUpdate()
        {
            if (boss == null) return;
            float elapsed = Time.time - started;
            int index = (int)(elapsed / FrameDuration);
            border.sprite = index < appearance.Length ? appearance[index] : frame;
            float reveal = Mathf.Clamp01((elapsed - appearance.Length * FrameDuration) / .4f);
            fill.fillAmount = reveal * boss.Health / boss.maximumHealth;
        }

        private void OnEnable() => OnRectTransformDimensionsChange();

        private void OnRectTransformDimensionsChange()
        {
            // Leave the play area clear even when a wide viewport crops the floor.
            var rect = (RectTransform)transform;
            if (!(rect.parent is RectTransform canvas)) return;
            float pixel = canvas.rect.width / 320f;
            float floor = canvas.rect.height - 120f * pixel;
            float scale = Mathf.Clamp(floor / 31f, pixel * .5f, pixel);
            rect.localScale = new Vector3(scale, scale, 1f);
            rect.anchoredPosition = Vector2.up * (4f * scale);
        }
    }
}
