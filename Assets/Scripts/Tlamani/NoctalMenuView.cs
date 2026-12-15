using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Page = Noctal.NoctalMenu.Page;

namespace Noctal
{
    public sealed class NoctalMenuView : MonoBehaviour
    {
        static readonly Color Ink = new Color32(13, 12, 32, 255);
        static readonly Color Cream = new Color32(255, 239, 193, 255);
        static readonly Color Gold = new Color32(255, 201, 103, 255);
        static readonly Color Jade = new Color32(128, 231, 195, 255);
        readonly List<RawImage> buttons = new List<RawImage>();
        readonly List<Text> labels = new List<Text>();
        readonly List<RectTransform> sparks = new List<RectTransform>();
        NoctalMenuSkin skin;
        Texture2D normal, selected, disabled;
        RectTransform panel, temple, cursor;
        RawImage brightness;
        Text prompt;
        Page page;
        public int Count => buttons.Count;

        void Awake()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            brightness = Fill("Brillo", Color.clear, transform);
        }

        void EnsureMenuAssets()
        {
            if (skin != null) return;
            skin = new NoctalMenuSkin();
            normal = ButtonTexture(new Color32(26, 81, 83, 255), Jade, new Color32(11, 39, 53, 255));
            selected = ButtonTexture(Gold, Cream, new Color32(160, 79, 33, 255));
            disabled = ButtonTexture(new Color32(44, 44, 62, 255), new Color32(80, 79, 97, 255), Ink);
        }

        void OnDestroy()
        {
            Destroy(normal); Destroy(selected); Destroy(disabled);
        }

        // Bisel escalonado de tres píxeles de pantalla por texel a 720p.
        static Texture2D ButtonTexture(Color face, Color light, Color shade)
        {
            const int w = 112, h = 20;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = Mathf.Min(x, w-1-x), j = Mathf.Min(y, h-1-y);
                int edge = Mathf.Min(Mathf.Min(i, j), i+j-4);
                Color c = edge < 0 ? Color.clear : edge < 1 ? Ink :
                    y < 4 || i == 1 ? shade : y == h-2 || edge == 1 ? light : face;
                if (y == h-3 && (i >= 6 && i < 12 || i == 14)) c = Color.white;
                if (y == 4 && i > 2) c = Color.Lerp(shade, face, .5f);
                t.SetPixel(x,y,c);
            }
            t.Apply(false, true);
            return t;
        }

        RectTransform Node(string name, float x, float y, float w, float h, Transform parent = null)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent != null ? parent : panel, false);
            r.sizeDelta = new Vector2(w,h);
            r.anchoredPosition = new Vector2(x,y);
            return r;
        }

        RawImage Art(string name, Texture texture, float x, float y, float w, float h, Transform parent = null)
        {
            var img = Node(name,x,y,w,h,parent).gameObject.AddComponent<RawImage>();
            img.texture = texture;
            img.raycastTarget = false;
            return img;
        }

        RawImage Fill(string name, Color tint, Transform parent)
        {
            var img = Art(name, null, 0, 0, 0, 0, parent);
            img.rectTransform.anchorMin = Vector2.zero;
            img.rectTransform.anchorMax = Vector2.one;
            img.color = tint;
            return img;
        }

        Text Label(string caption, float y, int size, Color tint, Transform parent = null, float x = 0)
        {
            var text = Node(caption,x,y,1160,size*2+10,parent).gameObject.AddComponent<Text>();
            text.font = skin.font;
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            text.color = tint;
            text.text = caption;
            if (parent == null)
            {
                var shadow = text.gameObject.AddComponent<Shadow>();
                shadow.effectColor = Ink;
                shadow.effectDistance = new Vector2(2,-3);
            }
            return text;
        }

        void Rows(float top, params string[] names)
        {
            foreach (string name in names)
            {
                bool options = page == Page.Options;
                bool wide = options && buttons.Count < 5;
                float spacing = options ? 61 : 71;
                var b = Art(name, normal, 0, top - buttons.Count * spacing, wide ? 540 : 336, options ? 53 : 60);
                buttons.Add(b);
                labels.Add(Label(name, 3, wide ? 16 : 18, Cream, b.transform));
            }
            cursor = Node("Selección",0,0,0,0);
            for (int i = -2; i <= 2; i++)
            {
                float w = 24 - Mathf.Abs(i)*8;
                Art("Destello", null,0,i*5,w,5,cursor).color = new Color32(189,113,255,255);
            }
            Art("Centro",null,0,0,7,9,cursor).color = Color.white;
        }

        public void Highlight(int index)
        {
            for (int i = 0; i < Count; i++)
            {
                bool locked = page == Page.Main && i == 1 && !NoctalCampaign.HasSave;
                buttons[i].texture = locked ? disabled : i == index ? selected : normal;
                labels[i].color = locked ? new Color32(155,153,173,255) : i == index ? Ink : Cream;
            }
            if (Count > 0)
            {
                var rect = buttons[index].rectTransform;
                cursor.anchoredPosition = new Vector2(-rect.sizeDelta.x/2-26, rect.anchoredPosition.y);
            }
        }

        public int Hit(Vector2 mouse, out int direction)
        {
            direction = 1;
            for (int i = 0; i < Count; i++)
            {
                var r = buttons[i].rectTransform;
                if (!RectTransformUtility.RectangleContainsScreenPoint(r, mouse)) continue;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(r,mouse,null,out var point);
                direction = point.x < 0 ? -1 : 1;
                return i;
            }
            return -1;
        }

        void Background()
        {
            temple = Art("Entrada del templo",skin.temple,0,0,1280,720).rectTransform;
            var fit = temple.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = (float)skin.temple.width / skin.temple.height;
            for (int i = 0; i < 32; i++)
            {
                var spark = Art("Brasa",null,0,0,3+i%3,3+i%3,temple);
                spark.color = i%2 == 0 ? Gold : Cream;
                sparks.Add(spark.rectTransform);
            }
            Fill("Sombra",new Color(.025f,.018f,.09f,page == Page.Title ? .12f : page == Page.Main ? .29f : .79f),panel);
        }

        public void Display(Page next, NoctalLevel level, int row)
        {
            if (panel != null) { panel.gameObject.SetActive(false); Destroy(panel.gameObject); }
            buttons.Clear(); labels.Clear(); sparks.Clear();
            prompt = null;
            page = next;
            if (page == Page.Playing) return;
            EnsureMenuAssets();
            panel = Node(next.ToString(),0,0,0,0,transform);
            panel.anchorMin = Vector2.zero;
            panel.anchorMax = Vector2.one;
            if (level == null) Background();
            else Fill("Sombra", page == Page.Death ? Color.black : new Color(.018f,.015f,.075f,.78f),panel);
            switch (page)
            {
                case Page.Title:
                    Art("Noctal",skin.logo,0,28,820,820f/3);
                    prompt = Label("PULSA CUALQUIER TECLA", -240, 19, Cream);
                    break;
                case Page.Main:
                    Art("Noctal",skin.logo,0,198,570,190);
                    Rows(60,"NUEVA PARTIDA","CONTINUAR","OPCIONES","CRÉDITOS","SALIR");
                    Label("W / S   Mover      Enter / A   Aceptar", -313, 13, Cream);
                    break;
                case Page.Pause:
                    Art("Isotipo",skin.emblem,0,233,144,144);
                    Label("PAUSA",127,38,Gold);
                    Rows(35,"REANUDAR","OPCIONES","CONTROLES","MENÚ PRINCIPAL");
                    Label("Esc / Start   Reanudar",-249,14,Cream);
                    break;
                case Page.Death:
                    Label("HAS CAÍDO",199,42,Gold);
                    var portrait = level.player.GetComponent<TlamaniVisual>()?.Portrait;
                    if (portrait != null)
                    {
                        var image = Node("Tlamani",0,62,232,232).gameObject.AddComponent<Image>();
                        image.sprite = portrait;
                        image.preserveAspect = true;
                        image.color = new Color(.38f,.25f,.59f);
                        var outline = image.gameObject.AddComponent<Outline>();
                        outline.effectColor = new Color(.83f,.56f,1,1);
                        outline.effectDistance = new Vector2(2,-2);
                    }
                    Rows(-87,"REINTENTAR","MENÚ PRINCIPAL");
                    Label("Inicio de la sala",-245,14,Jade);
                    Label(level.roomNames[level.Room],-279,17,Cream);
                    break;
                case Page.Options:
                    Label("OPCIONES",235,35,Gold);
                    Rows(131,"Música","Efectos","Resolución","Brillo","Pantalla completa","VOLVER");
                    RefreshOptions();
                    Label("A / D  Ajustar     Enter  Seleccionar     Esc  Volver",-258,15,Cream);
                    break;
                case Page.Controls:
                    Label("CONTROLES",232,34,Gold);
                    Label("Mover       A / D o flechas",124,18,Cream);
                    Label("Saltar      Espacio o A    ",74,18,Cream);
                    Label("Atacar      J o clic izq.  ",24,18,Cream);
                    Label("Luz         K o clic der.  ",-26,18,Cream);
                    Label("Ánima       Q o Y          ",-76,18,Cream);
                    Label("Pausa       Esc o Start    ",-126,18,Cream);
                    Rows(-226,"VOLVER");
                    break;
                case Page.Credits:
                    Art("Isotipo",skin.emblem,0,276,132,132);
                    Label("CRÉDITOS",168,32,Gold);
                    Label("Diseño, arte y desarrollo",107,16,Jade);
                    Label("Equipo Noctal",60,20,Cream);
                    Label("Diseñador y animador",6,16,Jade);
                    Label("Alejandro Benavides Díaz",-41,20,Cream);
                    Label("Instagram  @alyco152",-88,16,Gold);
                    Label("Música y efectos   Noctal CC0",-144,16,Cream);
                    Label("Tipografía   Press Start 2P",-188,16,Cream);
                    Rows(-271,"VOLVER");
                    break;
                case Page.Confirm:
                    Label("NUEVA PARTIDA",162,30,Gold);
                    Label("Se reemplazará la partida guardada.",65,17,Cream);
                    Rows(-35,"CANCELAR","EMPEZAR");
                    break;
            }
            Highlight(row);
            brightness.transform.SetAsLastSibling();
        }

        public void RefreshOptions()
        {
            labels[0].text = $"<   MÚSICA       {NoctalSettings.Music,4:P0}   >";
            labels[1].text = $"<   EFECTOS      {NoctalSettings.Effects,4:P0}   >";
            labels[2].text = $"< RESOLUCIÓN  {NoctalSettings.ResolutionLabel} >";
            labels[3].text = $"<   BRILLO       {NoctalSettings.Brightness,4:P0}   >";
            labels[4].text = NoctalSettings.Fullscreen ? "PANTALLA COMPLETA  SÍ" : "PANTALLA COMPLETA  NO";
        }

        void LateUpdate()
        {
            float brightnessShift = NoctalSettings.Brightness - .5f;
            var tint = brightnessShift > 0 ? Color.white : Color.black;
            tint.a = Mathf.Abs(brightnessShift) * (brightnessShift > 0 ? .42f : .88f);
            brightness.color = tint;
            brightness.enabled = tint.a > .001f;
            float t = Time.unscaledTime;
            if (prompt != null) prompt.color = Color.Lerp(Gold,Cream,.5f+.5f*Mathf.Sin(t*3));
            if (sparks.Count == 0) return;
            var size = temple.rect.size;
            for (int i = 0; i < sparks.Count; i++)
            {
                float age = Mathf.Repeat(t*(.3f+.04f*(i%5))+i*.317f,1);
                float x = (i%2 == 0 ? -.312f : .312f) + .024f*Mathf.Sin(t*2+i);
                sparks[i].anchoredPosition = new Vector2(x*size.x,(-.056f + .18f*age)*size.y);
                sparks[i].localScale = Vector3.one * (1-age);
            }
        }
    }
}
