using UnityEngine;
using Noctal;

// Compatibilidad con los eventos de la escena GameOver anterior.
public class Menucontroller : MonoBehaviour
{
    public void NuevaPartida() => NoctalCampaign.StartGame(false);
    public void Salir() => Application.Quit();
    public void Reintentar() => NoctalCampaign.StartGame(NoctalCampaign.HasSave);
    public void VolverAlMenu() => NoctalCampaign.ReturnToMenu();
}