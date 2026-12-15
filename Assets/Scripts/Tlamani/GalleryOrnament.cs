using UnityEngine;

namespace Noctal
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class GalleryOrnament : MonoBehaviour
    {
        [SerializeField] private Sprite[] frames;
        [SerializeField, Min(0.1f)] private float framesPerSecond = 8f;
        [SerializeField, Range(0f, 1f)] private float phase;
        private SpriteRenderer art;

        private void Awake() => art = GetComponent<SpriteRenderer>();

        private void Update()
        {
            if (frames == null || frames.Length == 0 || !art.isVisible) return;
            int frame = Mathf.FloorToInt(Time.time * framesPerSecond + phase * frames.Length);
            Sprite sprite = frames[frame % frames.Length];
            if (art.sprite != sprite) art.sprite = sprite;
        }
    }
}
