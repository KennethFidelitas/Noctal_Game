using UnityEngine;

namespace Noctal
{
    [RequireComponent(typeof(NoctalEnemy), typeof(SpriteRenderer))]
    public sealed class Xolopitemac : MonoBehaviour
    {
        public Sprite[] idle, spin, shield, jump, recover, weakLanding, weak, hurt, spikes;
        public SpriteRenderer projectile;
        [SerializeField] private FinalBossHealthBar healthBar;
        public Transform westPile, eastPile;
        public float restSeconds = 1.6f, shieldSpeed = 6f, vulnerableSeconds = 3.5f;

        private enum Action { Idle, ToPile, Volley, Jump, WeakLanding, Weak, Recover }
        private const int Shots = 4, NormalJumps = 2, Jumps = NormalJumps + 1;
        private const float ShotInterval = 1f, SpikeStep = .085f;
        private static readonly int[] JumpHeight = { 0, 42, 56, 67, 74, 76, 53, 7, 0, 0, 0 };
        private static readonly int[] SpikeHeight = { 0, 0, 32, 30, 23, 11, 0, 0, 0 };

        private NoctalEnemy enemy;
        private SpriteRenderer visual;
        private Rigidbody2D body;
        private CapsuleCollider2D capsule;
        private SpriteRenderer[] shots, wave;
        private Transform waveRoot;
        private float elapsed, origin, destination, waveAge, hurtAge;
        private int fired, landed, waveCenter;
        private bool jumpNext, impacted;
        private Action action;
        // Damage temporarily replaces the weak animation within the same exhaustion window.
        public bool IsVulnerable => action == Action.Weak && elapsed < vulnerableSeconds &&
            !enemy.IsDead && System.Array.IndexOf(weak, visual.sprite) >= 0;

        public void ResetFight()
        {
            enemy = GetComponent<NoctalEnemy>();
            if (healthBar != null) healthBar.Begin(enemy);
            visual = GetComponent<SpriteRenderer>();
            body = GetComponent<Rigidbody2D>();
            capsule = GetComponent<CapsuleCollider2D>();
            if (shots == null) CreateEffects();
            foreach (var shot in shots) shot.enabled = false;
            foreach (var spike in wave) spike.enabled = false;
            waveAge = hurtAge = float.PositiveInfinity;
            capsule.offset = Vector2.up * .68f;
            jumpNext = false;
            landed = 0;
            visual.enabled = true;
            visual.flipX = false;
            Enter(Action.Idle, idle);
        }

        private void CreateEffects()
        {
            shots = new SpriteRenderer[Shots];
            shots[0] = projectile;
            for (int i = 1; i < Shots; i++)
                shots[i] = Instantiate(projectile, transform);

            waveRoot = new GameObject("Onda de picos").transform;
            waveRoot.SetParent(transform, false);
            float spacing = spikes[0].bounds.size.x;
            int count = Mathf.RoundToInt((eastPile.position.x - westPile.position.x) / spacing) + 3;
            wave = new SpriteRenderer[count];
            for (int i = 0; i < count; i++)
            {
                var spike = new GameObject("Pico " + i).AddComponent<SpriteRenderer>();
                spike.transform.SetParent(waveRoot, false);
                spike.transform.localPosition = Vector3.right * (westPile.position.x + (i - 1) * spacing);
                spike.sortingOrder = visual.sortingOrder + 1;
                wave[i] = spike;
            }
        }

        // Keep the wave on the floor when the next jump starts.
        private void LateUpdate() => waveRoot.position = Vector3.zero;

        private void Enter(Action next, Sprite[] frames)
        {
            elapsed = 0;
            action = next;
            visual.sprite = frames[0];
        }

        public void PlayHurt()
        {
            hurtAge = 0;
            visual.sprite = hurt[0];
        }

        private void FixedUpdate()
        {
            var player = enemy.target;
            if (enemy.IsDead || player == null || player.IsDead || !enemy.behaviorEnabled) return;
            float dt = Time.fixedDeltaTime;
            elapsed += dt;
            var bounds = player.GetComponent<Collider2D>().bounds;
            UpdateShots(player, bounds, dt);
            if (enemy.IsPhaseTwo) return;
            UpdateWave(bounds, dt);
            float playerX = bounds.center.x;
            switch (action)
            {
                case Action.Idle:
                    visual.flipX = playerX > body.position.x;
                    visual.sprite = idle[(int)(elapsed * 7) % idle.Length];
                    if (elapsed < restSeconds) break;
                    if (jumpNext)
                    {
                        landed = 0;
                        origin = body.position.x;
                        destination = OppositePile(origin);
                        BeginJump();
                    }
                    else
                    {
                        origin = body.position.x;
                        // After crossing the arena the boss is already at the next pile.
                        if (landed == Jumps) BeginVolley(playerX);
                        else
                        {
                            destination = OppositePile(playerX);
                            visual.flipX = destination > origin;
                            Enter(Action.ToPile, jump);
                        }
                    }
                    break;
                case Action.ToPile:
                    // Use only the airborne frames. This hop has no ground strike.
                    MoveJump(origin, destination, Mathf.Min(7, (int)(elapsed * 12)));
                    if (elapsed >= .68f)
                    {
                        capsule.offset = Vector2.up * .68f;
                        BeginVolley(playerX);
                    }
                    break;
                case Action.Volley:
                    visual.sprite = spin[(int)(elapsed * 13) % spin.Length];
                    if (fired < Shots && elapsed >= .5f + fired * ShotInterval)
                    {
                        visual.flipX = playerX > body.position.x;
                        var shot = shots[fired++];
                        shot.flipX = visual.flipX;
                        shot.sprite = shield[0];
                        shot.transform.localPosition = Vector3.up * .58f;
                        NoctalAudio.Play("BossRazor", .8f);
                        shot.enabled = true;
                    }
                    if (elapsed >= .5f + (Shots - 1) * ShotInterval + .65f) Exhaust(true);
                    break;
                case Action.Jump:
                    int frame = Mathf.Clamp((int)((elapsed - .25f) * 10), 0, jump.Length - 1);
                    float from = Mathf.Lerp(origin, destination, landed / (float)Jumps);
                    float to = Mathf.Lerp(origin, destination, (landed + 1f) / Jumps);
                    if (frame >= 8 && !impacted)
                    {
                        NoctalAudio.Play("BossTremor", .85f);
                        impacted = true;
                        waveAge = 0;
                        waveCenter = 1 + Mathf.RoundToInt((to - westPile.position.x) / spikes[0].bounds.size.x);
                        if (Mathf.Abs(bounds.center.x - to) < .9f && bounds.min.y < 1.1f)
                            player.TakeDamage(1);
                    }
                    MoveJump(from, to, frame);
                    if (elapsed >= 1.35f)
                    {
                        landed++;
                        if (landed == Jumps) Enter(Action.WeakLanding, weakLanding);
                        else BeginJump();
                    }
                    break;
                case Action.WeakLanding:
                    if (elapsed >= weakLanding.Length * .1f) Exhaust(false);
                    else visual.sprite = weakLanding[(int)(elapsed * 10)];
                    break;
                case Action.Weak:
                    hurtAge += dt;
                    if (hurtAge < hurt.Length * .075f) visual.sprite = hurt[(int)(hurtAge / .075f)];
                    else if (elapsed >= vulnerableSeconds)
                    {
                        if (jumpNext) Enter(Action.Idle, idle);
                        else Enter(Action.Recover, recover);
                    }
                    else visual.sprite = weak[(int)(elapsed * 7) % weak.Length];
                    break;
                case Action.Recover:
                    if (elapsed >= recover.Length * .1f) Enter(Action.Idle, idle);
                    else visual.sprite = recover[(int)(elapsed * 10)];
                    break;
            }
        }

        private float OppositePile(float x) => x < (westPile.position.x + eastPile.position.x) * .5f
            ? eastPile.position.x : westPile.position.x;

        private void BeginVolley(float playerX)
        {
            fired = 0;
            visual.flipX = playerX > body.position.x;
            Enter(Action.Volley, spin);
        }

        private void BeginJump()
        {
            visual.flipX = destination > origin;
            impacted = false;
            NoctalAudio.Play("BossPulse", .64f);
            Enter(Action.Jump, jump);
        }

        private void MoveJump(float from, float to, int frame)
        {
            // The vertical arc is baked into the 24 pixels-per-unit sheet.
            visual.sprite = jump[frame];
            capsule.offset = Vector2.up * (.68f + JumpHeight[frame] / 24f);
            body.MovePosition(new Vector2(Mathf.Lerp(from, to, (action == Action.ToPile ? elapsed * 12 : (elapsed - .25f) * 10) / 7f), body.position.y));
        }

        private void Exhaust(bool followWithJumps)
        {
            jumpNext = followWithJumps;
            hurtAge = float.PositiveInfinity;
            NoctalAudio.Play("Weak");
            Enter(Action.Weak, weak);
        }

        private void UpdateShots(TlamaniVitals player, Bounds bounds, float dt)
        {
            foreach (var shot in shots)
            {
                if (!shot.enabled) continue;
                float direction = shot.flipX ? 1 : -1;
                shot.transform.position += Vector3.right * (direction * shieldSpeed * dt);
                shot.sprite = shield[(int)(elapsed * 12) % shield.Length];
                if (shot.bounds.Intersects(bounds))
                {
                    player.TakeDamage(1);
                    shot.enabled = false;
                }
                else if (Physics2D.OverlapPoint(shot.transform.position, NoctalLayers.WorldMask))
                    shot.enabled = false;
            }
        }

        internal void StopFirstPhase()
        {
            visual.enabled = false;
            foreach (var shot in shots) shot.enabled = false;
            foreach (var spike in wave) spike.enabled = false;
            waveAge = float.PositiveInfinity;
        }

        internal void FirePair(int pair)
        {
            for (int side = 0; side < 2; side++)
            {
                var shot = shots[2 * pair + side];
                shot.flipX = side == 0;
                shot.sprite = shield[0];
                shot.transform.position = (side == 0 ? westPile : eastPile).position + Vector3.up * .58f;
                shot.enabled = true;
            }
        }

        internal void AlternateSpikes(Bounds bounds, float age, float interval, int count)
        {
            // Two tiles per group give Tlamani a full body width between spikes.
            for (int i = 0; i < wave.Length; i++)
            {
                int group = i / 2 % 2;
                int pulse = group + 2 * Mathf.FloorToInt((age / interval - group) / 2);
                float local = age - pulse * interval;
                DrawSpike(i, pulse >= 0 && pulse < count ? local : -1, bounds);
            }
        }

        private void DrawSpike(int i, float age, Bounds bounds)
        {
            var spike = wave[i];
            int frame = age < .16f ? 0 : 1 + (int)((age - .16f) / .055f);
            spike.enabled = age >= 0 && frame < spikes.Length;
            if (!spike.enabled) return;
            spike.sprite = spikes[frame];
            float x = spike.transform.localPosition.x;
            if (SpikeHeight[frame] > 0 && bounds.min.y < SpikeHeight[frame] / 24f &&
                Mathf.Abs(bounds.center.x - x) < bounds.extents.x + spikes[0].bounds.size.x * .32f)
                enemy.target.TakeDamage(1);
        }

        private void UpdateWave(Bounds bounds, float dt)
        {
            if (float.IsPositiveInfinity(waveAge)) return;
            waveAge += dt;
            for (int i = 0; i < wave.Length; i++)
                DrawSpike(i, waveAge - Mathf.Abs(i - waveCenter) * SpikeStep, bounds);
            if (waveAge > wave.Length * SpikeStep + .65f) waveAge = float.PositiveInfinity;
        }
    }
}
