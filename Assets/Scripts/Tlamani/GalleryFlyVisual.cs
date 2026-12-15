using UnityEngine;

namespace Noctal
{
    [RequireComponent(typeof(NoctalEnemy), typeof(SpriteRenderer))]
    public sealed class GalleryFlyVisual : MonoBehaviour
    {
        [SerializeField] private Sprite[] flight;
        [SerializeField] private Sprite[] death;
        private NoctalEnemy enemy;
        private SpriteRenderer art;
        private float deathStarted = -1f;

        private void Awake()
        {
            enemy = GetComponent<NoctalEnemy>();
            art = GetComponent<SpriteRenderer>();
        }

        private void LateUpdate()
        {
            if (enemy.IsDead)
            {
                if (deathStarted < 0f) deathStarted = Time.time;
                int frame = Mathf.FloorToInt((Time.time - deathStarted) * 10f);
                art.enabled = frame < death.Length;
                if (art.enabled) art.sprite = death[frame];
                return;
            }

            deathStarted = -1f;
            art.enabled = true;
            art.sprite = flight[Mathf.FloorToInt(Time.time * 10f) % flight.Length];
            art.color = enemy.State == NoctalEnemy.EnemyState.Telegraph ? new Color(1f, .6f, .6f) :
                enemy.IsExposed ? Color.cyan : Color.white;
        }
    }
}
