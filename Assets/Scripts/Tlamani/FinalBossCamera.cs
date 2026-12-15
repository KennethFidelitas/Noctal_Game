using UnityEngine;

namespace Noctal
{
    [ExecuteAlways, RequireComponent(typeof(Camera))]
    public sealed class FinalBossCamera : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer backdrop, wall, lowerFloor;
        [SerializeField] private Transform cornices;
        private Camera view;
        private float lastAspect;

        private void OnEnable()
        {
            view = GetComponent<Camera>();
            lastAspect = 0;
            LateUpdate();
        }

        private void LateUpdate()
        {
            if (!backdrop || !wall || !lowerFloor || !cornices || view.aspect <= 0) return;
            if (view.aspect == lastAspect) return;
            lastAspect = view.aspect;
            Bounds art = backdrop.bounds;
            float height = art.size.x / view.aspect;
            // Leave room for the 116 px jump, trimming the underside of the floor first.
            float pixel = 1f / backdrop.sprite.pixelsPerUnit;
            float floorDepth = Mathf.Clamp(height - 120 * pixel, 0, art.min.y - lowerFloor.bounds.min.y);
            float bottom = art.min.y - floorDepth;
            float top = bottom + height;
            view.orthographicSize = height * .5f;
            transform.position = new Vector3(art.center.x, bottom + height * .5f, transform.position.z);

            // Repeat complete rows so the brick pattern stays anchored to the ground.
            float row = wall.sprite.bounds.size.y;
            float wallHeight = Mathf.Ceil((top - art.min.y) / row) * row;
            wall.size = new Vector2(art.size.x, wallHeight);
            wall.transform.position = new Vector3(art.center.x, art.min.y + wallHeight * .5f, wall.transform.position.z);
            cornices.position = new Vector3(art.min.x, top - 148 * pixel, cornices.position.z);
        }
    }
}
