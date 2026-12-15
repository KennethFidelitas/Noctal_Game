using System.Collections.Generic;
using UnityEngine;

namespace Noctal
{
    public static class NoctalSettings
    {
        public static float Music { get; private set; }
        public static float Effects { get; private set; }
        public static float Brightness { get; private set; }
        static readonly List<Vector2Int> sizes = new List<Vector2Int>();
        public static bool Fullscreen { get; private set; }
        static int index;
        public static string ResolutionLabel => $"{sizes[index].x} x {sizes[index].y}";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Load()
        {
            Music = Mathf.Clamp01(PlayerPrefs.GetFloat("Noctal.Music", 1));
            Effects = Mathf.Clamp01(PlayerPrefs.GetFloat("Noctal.Effects", 1));
            Brightness = Mathf.Clamp01(PlayerPrefs.GetFloat("Noctal.Brightness", .5f));
            Fullscreen = PlayerPrefs.GetInt("Noctal.Fullscreen", Screen.fullScreen ? 1 : 0) != 0;
            sizes.Clear();
            var desktop = Screen.currentResolution;
            foreach (var r in Screen.resolutions)
            {
                var size = new Vector2Int(r.width, r.height);
                if (r.width >= 800 && r.height >= 450 && !sizes.Contains(size)) sizes.Add(size);
            }
            foreach (int w in new [] { 960, 1280, 1600, 1920 })
            {
                var size = new Vector2Int(w, w * 9 / 16);
                if (w <= desktop.width && size.y <= desktop.height && !sizes.Contains(size)) sizes.Add(size);
            }
            var current = new Vector2Int(Screen.width, Screen.height);
            if (!sizes.Contains(current)) sizes.Add(current);
            sizes.Sort((a,b) => a.x == b.x ? a.y.CompareTo(b.y) : a.x.CompareTo(b.x));
            index = sizes.IndexOf(new Vector2Int(PlayerPrefs.GetInt("Noctal.Width"), PlayerPrefs.GetInt("Noctal.Height")));
            if (index < 0) index = sizes.IndexOf(current);
            if (PlayerPrefs.HasKey("Noctal.Width") || PlayerPrefs.HasKey("Noctal.Fullscreen")) ApplyResolution();
        }

        static void ApplyResolution()
        {
            var size = sizes[index];
            Screen.SetResolution(size.x, size.y, Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        }

        public static void Adjust(int row, int direction)
        {
            float delta = direction * .05f;
            switch (row)
            {
                case 0: PlayerPrefs.SetFloat("Noctal.Music", Music = Mathf.Clamp01(Music + delta)); break;
                case 1: PlayerPrefs.SetFloat("Noctal.Effects", Effects = Mathf.Clamp01(Effects + delta)); break;
                case 2:
                    index = (index + direction + sizes.Count) % sizes.Count;
                    PlayerPrefs.SetInt("Noctal.Width", sizes[index].x);
                    PlayerPrefs.SetInt("Noctal.Height", sizes[index].y);
                    ApplyResolution();
                    break;
                case 3: PlayerPrefs.SetFloat("Noctal.Brightness", Brightness = Mathf.Clamp01(Brightness + delta)); break;
                case 4:
                    Fullscreen = !Fullscreen;
                    PlayerPrefs.SetInt("Noctal.Fullscreen", Fullscreen ? 1 : 0);
                    ApplyResolution();
                    break;
            }
        }
    }
}