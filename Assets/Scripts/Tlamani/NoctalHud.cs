using UnityEngine;
using UnityEngine.UI;
namespace Noctal
{
    public sealed class NoctalHud : MonoBehaviour
    {
        public TlamaniVitals player;
        public NoctalLevel level;
        public Text health, energy, room, hint, boss, overlay;
        [SerializeField] private NoctalVitalsHud vitalsHud;

        private void Update()
        {
            if (player == null || level == null || !player.TryGetComponent(out TlamaniAbilities abilities)) return;
            string form = !abilities.TransformationAllowed ? "" : abilities.IsPuma ? "ÁNIMA · JAGUAR" : abilities.PumaUnlocked ? "Q · TRANSFORMAR" : "ÁNIMA POR DESCUBRIR";
            if (vitalsHud != null)
            {
                vitalsHud.Refresh(player, abilities);
                energy.text = form;
            }
            else
            {
                health.text = "VIDA  " + player.Health + " / " + player.MaximumHealth;
                energy.text = "LUZ  " + Mathf.CeilToInt(abilities.Energy) + " / " + abilities.MaximumEnergy + "\n" + form;
            }
            room.text = level.roomNames[level.Room];
            hint.text = Time.unscaledTime < abilities.HintUntil ? abilities.Hint : level.roomHints[level.Room];
            boss.text = level.Room == 4 && !level.BossDefeated && level.boss != null ? "LLANTHU  " + level.boss.Health + " / " + level.boss.maximumHealth +
                (level.boss.IsPhaseTwo ? "  ·  FASE II" : "  ·  FASE I") + (level.boss.IsExposed ? "\nVULNERABLE A LOS GOLPES" : "\nROMPE SU DEFENSA CON LUZ") : "";
            overlay.text = level.Won && level.boss != null && level.boss.kind == NoctalEnemy.EnemyKind.Xolopitemac ? "LLANTHU DERROTADO\nR para reintentar  ·  Esc para salir" :
                level.Won ? "TEMPLO PURIFICADO\nTenebris ha sido sellado.\nR: volver a probar" :
                "";
        }
    }
}
