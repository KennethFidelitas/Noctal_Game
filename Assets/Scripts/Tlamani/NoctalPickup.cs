using UnityEngine;
namespace Noctal
{
    public sealed class NoctalPickup : MonoBehaviour
    {
        public enum PickupKind { Energy, Health, Anima }
        public PickupKind kind;
        public float amount = 35, rechargeSeconds;
        [SerializeField] private Sprite[] idle, absorption;
        private SpriteRenderer animal;
        private float availableAt;
        private bool consumed;
        public bool IsAvailable => !consumed;
        private Renderer[] visuals;
        private void Awake()
        {
            visuals = GetComponentsInChildren<Renderer>();
            if (kind == PickupKind.Anima) animal = GetComponent<SpriteRenderer>();
        }
        private void Update()
        {
            if (!consumed && animal != null && idle != null && idle.Length > 0)
                animal.sprite = idle[(int)(Time.time * 5f) % idle.Length];
            if (consumed && rechargeSeconds > 0 && Time.time >= availableAt) ResetPickup();
        }
        private void OnTriggerEnter2D(Collider2D other) => TryCollect(other.GetComponent<TlamaniAbilities>());
        private void OnTriggerStay2D(Collider2D other) => TryCollect(other.GetComponent<TlamaniAbilities>());
        public bool TryCollect(TlamaniAbilities player)
        {
            if (consumed || player == null || player.GetComponent<TlamaniVitals>().IsDead) return false;
            if (kind == PickupKind.Energy && player.Energy >= player.MaximumEnergy) return false;
            if (kind == PickupKind.Health && player.GetComponent<TlamaniVitals>().Health >= player.GetComponent<TlamaniVitals>().MaximumHealth) return false;
            if (kind == PickupKind.Anima && (player.PumaUnlocked || !player.TransformationAllowed)) return false;
            NoctalAudio.Play(kind.ToString());
            consumed = true; availableAt = Time.time + rechargeSeconds;
            if (kind == PickupKind.Anima)
            {
                player.UnlockPuma();
                if (animal != null && absorption != null && absorption.Length > 0)
                {
                    StartCoroutine(Absorb(player.transform));
                    return true;
                }
            }
            else if (kind == PickupKind.Health) player.GetComponent<TlamaniVitals>().Heal(Mathf.RoundToInt(amount));
            else player.AddEnergy(amount);
            foreach (var visual in visuals) visual.enabled = false;
            return true;
        }
        private System.Collections.IEnumerator Absorb(Transform player)
        {
            Vector3 start = transform.position;
            animal.sortingOrder = 16;
            const float duration = .65f;
            for (float elapsed = 0; elapsed < duration && player != null; elapsed += Time.deltaTime)
            {
                float t = elapsed / duration;
                transform.position = Vector3.Lerp(start, player.position, Mathf.SmoothStep(0, 1, t))
                    + Vector3.up * (Mathf.Sin(Mathf.PI * t) * .85f);
                animal.sprite = absorption[Mathf.Min((int)(t * absorption.Length), absorption.Length - 1)];
                transform.localScale = Vector3.one * Mathf.Lerp(1.2f, .45f, t);
                yield return null;
            }
            HideCollectedAnima();
        }

        public void HideCollectedAnima()
        {
            consumed = true;
            gameObject.SetActive(false);
        }

        public void ResetPickup()
        {
            if (kind == PickupKind.Anima && consumed) return;
            consumed = false;
            if (visuals == null) visuals = GetComponentsInChildren<Renderer>();
            foreach (var visual in visuals) visual.enabled = true;
        }
    }
}
