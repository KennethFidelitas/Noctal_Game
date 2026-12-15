using UnityEngine;
namespace Noctal
{
    public sealed class NoctalLevel : MonoBehaviour
    {
        public static NoctalLevel Instance { get; private set; }
        public TlamaniMotor player;
        public NoctalEnemy boss;
        [SerializeField] private bool requiresJaguarClimb;
        [SerializeField] private string nextScene;
        [SerializeField] private Rect exitArea;
        [SerializeField, Range(0f, 1f)] private float startingEnergy = 1f;
        public string[] roomNames = { "ENTRADA DEL TEMPLO", "GALERÍA DE LA LUZ", "SALA DE ENEMIGOS", "SANTUARIO CORROMPIDO", "CÁMARA DE TENEBRIS" };
        public float[] roomStarts = { 0, 20, 40, 62, 84 };
        public string[] roomHints = {
            "A/D: moverse · Espacio: saltar. Avanza por las plataformas hacia la derecha.",
            "J / clic: atacar, también en el aire. K / clic derecho: mantener luz. Los cristales recuperan energía.",
            "Pilpintu ataca en picada. El guerrero bloquea de frente: rodéalo o debilítalo con luz.",
            "Recoge el ánima del altar. Q: puma. Disipa sombras y activa el sello con luz para abrir la puerta.",
            "Llanthu resiste los golpes: ilumínalo y ataca. Tras vencerlo, sella Tenebris con la luz." };
        private NoctalEnemy[] enemies;
        private NoctalPickup[] pickups;
        private NoctalLightTarget[] lightTargets;
        private TlamaniAbilities abilities;
        private bool savedForm;
        private bool changingLevel;
        private NoctalPassage passage;
        public int Room { get; private set; }
        public bool BossDefeated { get; private set; }
        public bool Won { get; private set; }
        public bool Paused { get; private set; }
        private void Awake()
        {
            Instance = this; Time.timeScale = 1;
            Physics2D.IgnoreLayerCollision(NoctalLayers.Enemy,NoctalLayers.Player,true);
            Physics2D.IgnoreLayerCollision(NoctalLayers.Enemy,NoctalLayers.Enemy,true);
            enemies = FindObjectsOfType<NoctalEnemy>(true); pickups = FindObjectsOfType<NoctalPickup>(true);
            lightTargets = FindObjectsOfType<NoctalLightTarget>(true);
        }
        private void Start()
        {
            abilities = player.GetComponent<TlamaniAbilities>();
            abilities.SetEnergyFraction(startingEnergy);
            player.AlternateWallJumps = requiresJaguarClimb;
            NoctalMenu.EnsureLoaded();
            NoctalCampaign.Restore(this);
            bool arrivedThroughPassage = NoctalCampaign.ArrivedThroughPassage(gameObject.scene.name);
            if (arrivedThroughPassage || !string.IsNullOrEmpty(nextScene))
                passage = NoctalPassage.Create(arrivedThroughPassage);
            if (abilities.PumaUnlocked)
                foreach (var pickup in pickups)
                    if (pickup.kind == NoctalPickup.PickupKind.Anima) pickup.HideCollectedAnima();
        }
        internal void RestoreRoom(int room, bool unlocked)
        {
            Room = Mathf.Clamp(room, 0, roomStarts.Length - 1);
            // Older gallery saves can start beyond the first ascent without the pickup.
            if (unlocked || (requiresJaguarClimb && Room >= 2) || gameObject.scene.name == NoctalCampaign.Enemies)
                abilities.UnlockPuma(false);
            savedForm = unlocked;
            if (Room > 0) player.RespawnAt(RoomStart);
        }
        private Vector2 RoomStart => new Vector2(roomStarts[Room] + 1.5f, 1);
        private void Update()
        {
            if (player == null || changingLevel || Paused || Won || player.GetComponent<TlamaniVitals>().IsDead) return;
            Vector2 position = player.transform.position;
            if (passage != null)
            {
                bool canExit = !string.IsNullOrEmpty(nextScene) && (!requiresJaguarClimb || abilities.PumaUnlocked);
                bool nearPassage = canExit && position.y >= exitArea.yMin - .15f && position.y < exitArea.yMax;
                float darkness = nearPassage ? Mathf.InverseLerp(exitArea.xMin - 5f, exitArea.xMax, position.x) * .85f : 0f;
                passage.UpdateShade(darkness);
                if (canExit && exitArea.Contains(position))
                {
                    changingLevel = true;
                    player.ClearInput();
                    player.GetComponent<TlamaniKeyboard>().enabled = false;
                    abilities.CancelActions();
                    StartCoroutine(passage.Close(() => NoctalCampaign.EnterLevel(nextScene, abilities.PumaUnlocked)));
                    return;
                }
            }
            int previous = Room;
            Room = 0; for (int i = 1; i < roomStarts.Length; i++) if (player.transform.position.x >= roomStarts[i]) Room = i;
            if ((gameObject.scene.name == NoctalCampaign.Entry || NoctalCampaign.SkipTitle) &&
                (Room != previous || savedForm != abilities.PumaUnlocked))
            {
                savedForm = abilities.PumaUnlocked;
                NoctalCampaign.Save(gameObject.scene.name, Room, savedForm);
            }
            if (player.transform.position.y < -4 && !player.GetComponent<TlamaniVitals>().IsDead)
            {
                player.GetComponent<TlamaniVitals>().TakeDamage(99);
                if (!player.GetComponent<TlamaniVitals>().IsDead) player.RespawnAt(RoomStart);
            }
        }
        public void TogglePause()
        {
            if (Won || changingLevel) return;
            NoctalAudio.Play(Paused ? "Select" : "Pause");
            Paused = !Paused; Time.timeScale = Paused ? 0 : 1;
            // Sin interpolación durante la pausa, la imagen conserva la posición
            // del último paso de físicas en lugar de retroceder al anterior.
            var body = player.GetComponent<Rigidbody2D>();
            body.interpolation = Paused ? RigidbodyInterpolation2D.None : RigidbodyInterpolation2D.Interpolate;
            if (Paused) player.transform.position = body.position;
            player.ClearInput(); player.GetComponent<TlamaniAbilities>().CancelActions();
        }
        public void DefeatBoss()
        {
            BossDefeated = true;
            if (boss != null && boss.kind == NoctalEnemy.EnemyKind.Xolopitemac)
            {
                Complete();
                return;
            }
            player.GetComponent<TlamaniAbilities>().AddEnergy(100);
            player.GetComponent<TlamaniAbilities>().Notify("Llanthu derrotado. Usa la luz sobre Tenebris para purificar el templo.");
        }
        public void Complete()
        {
            NoctalAudio.Play("Victory");
            Won = true; player.ClearInput(); player.GetComponent<TlamaniAbilities>().CancelActions();
            foreach (var projectile in FindObjectsOfType<NoctalProjectile>()) Destroy(projectile.gameObject);
            player.enabled = false;
            Time.timeScale = 0;
        }
        public void Retry()
        {
            NoctalAudio.Play("Select");
            Time.timeScale = 1; Paused = Won = BossDefeated = false;
            player.GetComponent<Rigidbody2D>().interpolation = RigidbodyInterpolation2D.Interpolate;
            foreach (var projectile in FindObjectsOfType<NoctalProjectile>()) Destroy(projectile.gameObject);
            foreach (var enemy in enemies) enemy.ResetActor();
            foreach (var pickup in pickups) pickup.ResetPickup();
            foreach (var receiver in lightTargets) receiver.ResetTarget();
            player.GetComponent<TlamaniVitals>().Restore(); abilities.ResetForRetry(startingEnergy);
            player.RespawnAt(RoomStart);
        }
        private void OnDestroy() { if (Instance == this) { Instance = null; Time.timeScale = 1; } }
    }
}
