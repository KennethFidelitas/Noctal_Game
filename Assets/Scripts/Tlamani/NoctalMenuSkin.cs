using UnityEngine;

namespace Noctal
{
    public sealed class NoctalMenuSkin
    {
        public readonly Texture2D temple = Resources.Load<Texture2D>("Marca/EntradaTemplo");
        public readonly Texture2D logo = Resources.Load<Texture2D>("Marca/Noctal-Logotipo");
        public readonly Texture2D emblem = Resources.Load<Texture2D>("Marca/Noctal-Isotipo");
        public readonly Font font = Resources.Load<Font>("Marca/PressStart2P-Regular");
    }
}