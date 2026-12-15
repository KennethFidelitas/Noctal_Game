using System;
using UnityEngine;

namespace Noctal
{
    [DefaultExecutionOrder(100)]
    public sealed class NoctalEntryParallax : MonoBehaviour
    {
        [Serializable]
        private struct Layer
        {
            public SpriteRenderer firstTile;
            [Range(0f, 1f)] public float horizontalScroll;
            public bool visibleInVoid;
        }

        [SerializeField] private Camera sceneCamera;
        [SerializeField] private TlamaniMotor player;
        [SerializeField] private Layer[] layers;
        [SerializeField] private float cameraStartX = 1.5f;
        [SerializeField] private float voidHeight = -0.75f;
        [SerializeField, Min(1f)] private float overscan = 1.28f;

        private void LateUpdate()
        {
            if (sceneCamera == null || !sceneCamera.orthographic) return;

            Vector3 cameraPosition = sceneCamera.transform.position;
            float halfHeight = sceneCamera.orthographicSize;
            float halfWidth = halfHeight * sceneCamera.aspect;
            bool inVoid = player != null && !player.IsGrounded && player.transform.position.y < voidHeight;

            foreach (Layer layer in layers)
            {
                SpriteRenderer firstTile = layer.firstTile;
                if (firstTile == null || firstTile.sprite == null) continue;
                Transform strip = firstTile.transform.parent;
                if (strip == null) continue;

                bool visible = !inVoid || layer.visibleInVoid;
                if (strip.gameObject.activeSelf != visible) strip.gameObject.SetActive(visible);
                if (!visible) continue;

                Vector3 size = firstTile.sprite.bounds.size;
                float scale = 2f * overscan * Mathf.Max(halfWidth / size.x, halfHeight / size.y);
                float tileWidth = size.x * scale;
                // The strip starts at the center of its first tile and extends to the right.
                float leftLimit = halfWidth - tileWidth * (strip.childCount - 0.5f);
                float rightLimit = tileWidth * 0.5f - halfWidth;
                float x = Mathf.Clamp(rightLimit * 0.35f + (cameraStartX - cameraPosition.x) * layer.horizontalScroll,
                    leftLimit, rightLimit);
                strip.position = new Vector3(cameraPosition.x + x, cameraPosition.y, transform.position.z);
                strip.localScale = new Vector3(scale, scale, 1f);
            }
        }
    }
}
