using UnityEngine;

namespace Noctal
{
    [RequireComponent(typeof(Xolopitemac))]
    public sealed class LlanthuPhaseTwo : MonoBehaviour
    {
        public enum Stage { Dormant, Fade, Eye, Body, Idle, Spikes, Shields, Orbs, Opening, Vulnerable, Recover, Death, Finished }
        public Stage Current { get; private set; }
        public bool Active => Current != Stage.Dormant;
        public bool Exposed => Current == Stage.Vulnerable && hurtTime <= 0 && elapsed < vulnerableSeconds;
        public bool LightWindow => Current == Stage.Orbs && EyeFrame >= 4 && EyeFrame < 21;

        [Header("Escenario")]
        public SpriteRenderer wall, background, fountain;
        public Sprite blackTile, darkFountain, idleEye, shell;
        public FinalBossHealthBar healthBar;
        [Header("Llanthu")]
        public SpriteRenderer armor, eye, core;
        public Sprite[] eyeIntro, bodyIntro, spikeEye, shieldEye, orbEye;
        public Sprite[] opening, splitArmor, vulnerable, hurt, recovery, death;
        public Sprite orb;
        [Min(1)] public float vulnerableSeconds = 5.5f;
        [Min(1)] public float silenceSeconds = 2.4f;

        private NoctalEnemy enemy;
        private Xolopitemac first;
        private CapsuleCollider2D hitbox;
        private Sprite bricks, oldFountain;
        private Vector2 originalSize;
        private float elapsed, hurtTime;
        private int fired;
        private Stage nextAttack;
        private const float EyeFrameTime = .17f;
        private int EyeFrame => (int)(elapsed / EyeFrameTime);
        private readonly SpriteRenderer[] spheres = new SpriteRenderer[5];
        private readonly Vector2[] velocities = new Vector2[5];
        private Vector2 center;
        private Camera view;
        private float lastScale;

        internal void ResetPhase(NoctalEnemy owner)
        {
            if (enemy == null)
            {
                enemy = owner;
                first = GetComponent<Xolopitemac>();
                hitbox = GetComponent<CapsuleCollider2D>();
                originalSize = hitbox.size;
                bricks = wall.sprite;
                oldFountain = fountain.sprite;
                view = Camera.main;
                for (int i = 0; i < spheres.Length; i++)
                {
                    var ball = new GameObject("Esfera " + i).AddComponent<SpriteRenderer>();
                    ball.transform.SetParent(transform, false);
                    ball.sortingOrder = 14;
                    ball.sprite = orb;
                    spheres[i] = ball;
                }
            }
            lastScale = 0;
            Current = Stage.Dormant;
            hitbox.direction = CapsuleDirection2D.Vertical;
            hitbox.size = originalSize;
            wall.sprite = bricks;
            wall.color = background.color = fountain.color = Color.white;
            background.enabled = true;
            fountain.sprite = oldFountain;
            armor.enabled = eye.enabled = core.enabled = false;
            ClearSpheres();
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F2)) RestartPhaseTwoForTesting();
        }

        public void RestartPhaseTwoForTesting()
        {
            var level = NoctalLevel.Instance;
            if (level == null || level.boss != enemy || level.Paused) return;
            level.Retry();
            PrepareArena();
            ShowDarkArena();
            armor.enabled = true;
            Enter(Stage.Idle);
            UpdateLayout();
        }
#endif

        internal void TransformBoss()
        {
            PrepareArena();
            Enter(Stage.Fade);
            NoctalAudio.Play("BossShatter", .9f);
        }

        private void PrepareArena()
        {
            first.StopFirstPhase();
            hitbox.enabled = false;
            center = new Vector2((first.westPile.position.x + first.eastPile.position.x) * .5f, 0);
            GetComponent<Rigidbody2D>().position = center;
            nextAttack = Stage.Spikes;
        }

        private void ShowDarkArena()
        {
            wall.sprite = blackTile;
            wall.color = Color.white;
            background.enabled = false;
            fountain.sprite = darkFountain;
            fountain.color = Color.white;
        }

        private void Enter(Stage stage)
        {
            Current = stage;
            elapsed = 0;
            fired = 0;
            switch (stage)
            {
                case Stage.Eye:
                    ShowDarkArena();
                    eye.enabled = true;
                    eye.sprite = eyeIntro[0];
                    NoctalAudio.Play("BossIris", .9f);
                    break;
                case Stage.Body:
                    eye.sprite = idleEye;
                    armor.enabled = true;
                    armor.sprite = bodyIntro[0];
                    enemy.RefillPhase();
                    healthBar.Begin(enemy);
                    NoctalAudio.Play("BossRise");
                    break;
                case Stage.Idle:
                    armor.sprite = shell;
                    eye.enabled = true;
                    eye.sprite = idleEye;
                    break;
                case Stage.Spikes:
                case Stage.Shields:
                case Stage.Orbs:
                    NoctalAudio.Play("BossPulse");
                    break;
                case Stage.Opening:
                    nextAttack = Stage.Spikes;
                    ClearSpheres();
                    eye.enabled = false;
                    armor.sprite = opening[0];
                    hitbox.enabled = false;
                    NoctalAudio.Play("BossShatter", .9f);
                    break;
                case Stage.Vulnerable:
                    hurtTime = 0;
                    core.enabled = true;
                    core.sprite = vulnerable[0];
                    armor.sprite = splitArmor[0];
                    NoctalAudio.Play("Weak");
                    break;
                case Stage.Recover:
                    core.enabled = false;
                    hitbox.enabled = false;
                    armor.sprite = recovery[0];
                    NoctalAudio.Play("BossRise");
                    break;
                case Stage.Death:
                    ClearSpheres();
                    hitbox.enabled = core.enabled = eye.enabled = false;
                    armor.sprite = death[0];
                    NoctalAudio.Play("BossRuin", 1f);
                    break;
                case Stage.Finished:
                    armor.enabled = false;
                    NoctalLevel.Instance.DefeatBoss();
                    break;
            }
        }

        internal void Illuminate()
        {
            if (LightWindow) Enter(Stage.Opening);
        }

        internal void Hit()
        {
            if (enemy.Health == 0) Enter(Stage.Death);
            else
            {
                hurtTime = hurt.Length * .075f;
                core.sprite = hurt[0];
            }
        }

        private void FixedUpdate()
        {
            if (!Active || Current == Stage.Finished || !enemy.behaviorEnabled || enemy.target == null || enemy.target.IsDead) return;
            float dt = Time.fixedDeltaTime;
            elapsed += dt;
            UpdateLayout();
            var bounds = enemy.target.GetComponent<Collider2D>().bounds;
            UpdateSpheres(bounds, dt);
            Tick(bounds, dt);
        }

        // Keep the entire silhouette above the fountain on wide screens.
        private void UpdateLayout()
        {
            float top = view.transform.position.y + view.orthographicSize;
            float scale = Mathf.Min(1, (top * 24 - 21) / 126f);
            bool open = Current == Stage.Vulnerable;
            bool needsCollider = open || Current == Stage.Orbs;
            if (scale == lastScale && needsCollider == hitbox.enabled) return;
            lastScale = scale;
            float eyeY = (21 + 57 * scale) / 24f;
            armor.transform.localPosition = Vector3.up * ((21 + 63 * scale) / 24f);
            eye.transform.localPosition = core.transform.localPosition = Vector3.up * eyeY;
            armor.transform.localScale = eye.transform.localScale = core.transform.localScale = Vector3.one * scale;
            if (needsCollider)
            {
                hitbox.direction = open ? CapsuleDirection2D.Vertical : CapsuleDirection2D.Horizontal;
                hitbox.size = (open ? new Vector2(1.2f, 1.65f) : new Vector2(2.1f, 1.1f)) * scale;
                hitbox.offset = Vector2.up * eyeY;
                hitbox.enabled = true;
            }
        }

        private void Tick(Bounds bounds, float dt)
        {
            switch (Current)
            {
                case Stage.Fade:
                    float fade = Mathf.SmoothStep(0, 1, elapsed / (silenceSeconds * .85f));
                    wall.color = Color.Lerp(Color.white, Color.black, fade);
                    background.color = new Color(1, 1, 1, 1 - fade);
                    fountain.color = Color.Lerp(Color.white, Color.black, 1 - Mathf.Abs(2 * fade - 1));
                    if (fade >= .5f) fountain.sprite = darkFountain;
                    if (elapsed >= silenceSeconds) Enter(Stage.Eye);
                    break;
                case Stage.Eye:
                    if (Animate(eye, eyeIntro, .115f)) Enter(Stage.Body);
                    break;
                case Stage.Body:
                    if (Animate(armor, bodyIntro, .16f)) Enter(Stage.Idle);
                    break;
                case Stage.Idle:
                    if (elapsed > 1.25f) Enter(nextAttack);
                    break;
                case Stage.Spikes:
                case Stage.Shields:
                case Stage.Orbs:
                    Attack(bounds, eye.transform.localPosition.y);
                    break;
                case Stage.Opening:
                    if (Animate(armor, opening, .115f)) Enter(Stage.Vulnerable);
                    break;
                case Stage.Vulnerable:
                    armor.sprite = splitArmor[(int)(elapsed * 10) % splitArmor.Length];
                    hurtTime -= dt;
                    if (hurtTime > 0) core.sprite = hurt[hurt.Length - Mathf.CeilToInt(hurtTime / .075f)];
                    else if (elapsed >= vulnerableSeconds) Enter(Stage.Recover);
                    else core.sprite = vulnerable[(int)(elapsed * 8) % vulnerable.Length];
                    break;
                case Stage.Recover:
                    if (Animate(armor, recovery, .11f)) Enter(Stage.Idle);
                    break;
                case Stage.Death:
                    if (Animate(armor, death, .15f)) Enter(Stage.Finished);
                    break;
            }
        }

        private bool Animate(SpriteRenderer target, Sprite[] frames, float duration)
        {
            int index = (int)(elapsed / duration);
            if (index >= frames.Length) return true;
            target.sprite = frames[index];
            return false;
        }

        private void Attack(Bounds player, float eyeY)
        {
            var frames = Current == Stage.Spikes ? spikeEye : Current == Stage.Shields ? shieldEye : orbEye;
            if (Animate(eye, frames, EyeFrameTime))
            {
                nextAttack = Current == Stage.Spikes ? Stage.Shields : Current == Stage.Shields ? Stage.Orbs : Stage.Spikes;
                hitbox.enabled = false;
                Enter(Stage.Idle);
                return;
            }
            float age = elapsed - 4 * EyeFrameTime;
            if (age < 0) return;
            if (Current == Stage.Spikes)
            {
                const float interval = .55f;
                if (fired < 5 && age >= fired * interval)
                {
                    fired++;
                    NoctalAudio.Play("BossTremor", .76f);
                }
                first.AlternateSpikes(player, age, interval, 5);
            }
            else if (Current == Stage.Shields)
            {
                if (fired < 2 && age >= .15f + fired * 1.4f)
                {
                    first.FirePair(fired++);
                    NoctalAudio.Play("BossRazor", .85f);
                }
            }
            else if (fired < spheres.Length && age >= .16f + fired * .59f)
            {
                var ball = spheres[fired];
                ball.transform.localPosition = Vector3.up * eyeY;
                velocities[fired++] = ((Vector2)player.center - (center + Vector2.up * eyeY)).normalized * 4.6f;
                ball.enabled = true;
                NoctalAudio.Play("BossOrb", .8f);
            }
        }

        private void ClearSpheres()
        {
            foreach (var ball in spheres) ball.enabled = false;
        }

        private void UpdateSpheres(Bounds player, float dt)
        {
            for (int i = 0; i < spheres.Length; i++)
            {
                var ball = spheres[i];
                if (!ball.enabled) continue;
                ball.transform.position += (Vector3)(velocities[i] * dt);
                if (ball.bounds.Intersects(player))
                {
                    enemy.target.TakeDamage(1);
                    ball.enabled = false;
                }
                else if (ball.transform.position.y > 7 || Physics2D.OverlapPoint(ball.transform.position, NoctalLayers.WorldMask))
                    ball.enabled = false;
            }
        }
    }
}
