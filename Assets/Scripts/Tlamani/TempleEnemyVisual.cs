using UnityEngine;

namespace Noctal
{
    [RequireComponent(typeof(NoctalEnemy), typeof(SpriteRenderer))]
    public sealed class TempleEnemyVisual : MonoBehaviour
    {
        [SerializeField] private Sprite[] movement;
        [SerializeField] private Sprite[] shooting;
        [SerializeField] private Sprite[] death;

        private NoctalEnemy enemy;
        private SpriteRenderer art;
        private NoctalEnemy.EnemyState previous;
        private float elapsed;

        private void Awake()
        {
            enemy = GetComponent<NoctalEnemy>();
            art = GetComponent<SpriteRenderer>();
        }

        private void LateUpdate()
        {
            if (enemy.State != previous)
            {
                elapsed = 0f;
                previous = enemy.State;
            }

            bool eye = enemy.kind == NoctalEnemy.EnemyKind.Nawi;
            if (!eye) art.flipX = enemy.Facing > 0;
            art.enabled = true;
            art.color = enemy.IsExposed ? Color.cyan : Color.white;
            if (enemy.IsDead)
            {
                int frame = (int)(elapsed * 10f);
                art.enabled = frame < death.Length;
                if (art.enabled) art.sprite = death[frame];
            }
            else if (enemy.State == NoctalEnemy.EnemyState.Telegraph)
            {
                if (eye && elapsed < .4f) PlayOnce(movement, elapsed / .4f);
                else PlayOnce(shooting, eye ? (elapsed - .4f) / 1.28f : elapsed / 1.13f);
            }
            else if (enemy.State == NoctalEnemy.EnemyState.Attack)
            {
                PlayOnce(shooting, eye ? (.5f + elapsed) / 1.28f : (.75f + elapsed) / 1.13f);
            }
            else if (eye)
            {
                if (enemy.State == NoctalEnemy.EnemyState.Recover) PlayOnce(shooting, (.88f + elapsed) / 1.28f);
                else art.sprite = movement[0];
            }
            else art.sprite = movement[(int)(elapsed * 9f) % movement.Length];
            elapsed += Time.deltaTime;
        }

        private void PlayOnce(Sprite[] frames, float progress)
        {
            art.sprite = frames[Mathf.Clamp((int)(progress * frames.Length), 0, frames.Length - 1)];
        }
    }
}
