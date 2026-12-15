using UnityEngine;
using UnityEngine.SceneManagement;

namespace Noctal
{
    [DefaultExecutionOrder(-100)]
    public sealed class NoctalMenu : MonoBehaviour
    {
        public enum Page { Playing, Title, Main, Pause, Death, Options, Controls, Credits, Confirm }
        public Page Current { get; private set; }
        public int Selected { get; private set; }
        static NoctalMenu active;
        int consumedFrame = -1;
        public static bool BlocksGameplay => active != null &&
            (active.Current != Page.Playing || active.consumedFrame == Time.frameCount);

        NoctalLevel level;
        TlamaniVitals vitals;
        NoctalMenuView view;
        Vector2 pointer;
        float nextMove;
        Vector2Int lastAxis;
        bool CanSelect(int i) => Current != Page.Main || i != 1 || NoctalCampaign.HasSave;

        [SerializeField] GameObject titlePreview;

        // Play desde el editor puede cargar la escena inicial en modo aditivo.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void CheckInitialScene()
        {
            if (SceneManager.GetActiveScene().name == "MainMenu" || NoctalLevel.Instance != null)
                EnsureLoaded();
        }

        internal static void EnsureLoaded()
        {
            if (active != null) return;
            new GameObject("Noctal UI", typeof(RectTransform)).AddComponent<NoctalMenu>();
        }

        void Awake()
        {
            active = this;
            if (titlePreview != null) titlePreview.SetActive(false);
            level = NoctalLevel.Instance;
            view = gameObject.AddComponent<NoctalMenuView>();
            if (level != null)
            {
                vitals = level.player.GetComponent<TlamaniVitals>();
                Show(Page.Playing);
            }
            else Show(NoctalCampaign.SkipTitle ? Page.Main : Page.Title);
        }

        void OnDestroy()
        {
            if (active == this) active = null;
        }

        void Show(Page page, int row = 0)
        {
            if (Current == Page.Options) PlayerPrefs.Save();
            Current = page;
            Selected = row;
            consumedFrame = Time.frameCount;
            pointer = Input.mousePosition;
            view.Display(page, level, row);
        }

        void Update()
        {
            bool escape = Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton7);
            if (level != null)
            {
                if (Current == Page.Death && !vitals.IsDead)
                {
                    Show(Page.Playing);
                    return;
                }
                if (vitals.IsDead && Current != Page.Death)
                {
                    Time.timeScale = 0;
                    Show(Page.Death);
                    return;
                }
                if (level.Won)
                {
                    if (escape) NoctalCampaign.ReturnToMenu();
                    return;
                }
                if (Current == Page.Playing)
                {
                    if (escape || level.Paused) Pause();
                    return;
                }
                if (Current != Page.Death && !level.Paused)
                {
                    Show(Page.Playing);
                    return;
                }
                if (Current == Page.Death && Input.GetKeyDown(KeyCode.R)) { Retry(); return; }
            }
            if (Current == Page.Title)
            {
                if (Input.anyKeyDown) Activate();
                return;
            }
            if (escape || Input.GetKeyDown(KeyCode.JoystickButton1)) { Back(); return; }

            Vector2 mouse = Input.mousePosition;
            bool click = Input.GetMouseButtonDown(0);
            if (mouse != pointer || click)
            {
                pointer = mouse;
                int hit = view.Hit(mouse, out int direction);
                if (hit >= 0 && CanSelect(hit))
                {
                    Select(hit);
                    if (click) { Activate(direction); return; }
                }
            }
            float x = Input.GetAxisRaw("Horizontal"), y = Input.GetAxisRaw("Vertical");
            var axis = new Vector2Int(Mathf.Abs(x) > .55f ? (int)Mathf.Sign(x) : 0,
                                      Mathf.Abs(y) > .55f ? (int)Mathf.Sign(y) : 0);
            if (axis != Vector2Int.zero && (axis != lastAxis || Time.unscaledTime >= nextMove))
            {
                nextMove = Time.unscaledTime + (axis == lastAxis ? .15f : .38f);
                if (axis.y != 0) Navigate(-axis.y);
                else if (Current == Page.Options && Selected < 4) Activate(axis.x);
            }
            lastAxis = axis;
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) ||
                Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.JoystickButton0)) Activate();
        }

        public void Pause()
        {
            if (Current != Page.Playing || level.Won || vitals.IsDead) return;
            if (!level.Paused) level.TogglePause();
            if (level.Paused) Show(Page.Pause);
        }

        void Select(int i)
        {
            if (i == Selected) return;
            Selected = i;
            view.Highlight(i);
            NoctalAudio.Play("Select", .3f);
        }

        public void Navigate(int direction)
        {
            int count = view.Count;
            if (count == 0) return;
            int i = Selected;
            do i = (i + direction + count) % count; while (!CanSelect(i));
            Select(i);
        }

        void Retry()
        {
            level.Retry();
            Show(Page.Playing);
        }

        public void Back()
        {
            switch (Current)
            {
                case Page.Main: Show(Page.Title); break;
                case Page.Pause:
                    if (level.Paused) level.TogglePause();
                    Show(Page.Playing);
                    break;
                case Page.Options: Show(level == null ? Page.Main : Page.Pause, level == null ? 2 : 1); break;
                case Page.Controls: Show(Page.Pause, 2); break;
                case Page.Credits: Show(Page.Main, 3); break;
                case Page.Confirm: Show(Page.Main); break;
            }
        }

        public void Activate(int direction = 1)
        {
            if (!CanSelect(Selected)) return;
            NoctalAudio.Play("Select");
            switch (Current)
            {
                case Page.Title: Show(Page.Main); break;
                case Page.Main:
                    switch (Selected)
                    {
                        case 0:
                            if (NoctalCampaign.HasSave) Show(Page.Confirm);
                            else NoctalCampaign.StartGame(false);
                            break;
                        case 1: NoctalCampaign.StartGame(true); break;
                        case 2: Show(Page.Options); break;
                        case 3: Show(Page.Credits); break;
                        case 4:
#if UNITY_EDITOR
                            UnityEditor.EditorApplication.isPlaying = false;
#else
                            Application.Quit();
#endif
                            break;
                    }
                    break;
                case Page.Confirm:
                    if (Selected == 1) NoctalCampaign.StartGame(false);
                    else Back();
                    break;
                case Page.Pause:
                    if (Selected == 0) Back();
                    else if (Selected == 1) Show(Page.Options);
                    else if (Selected == 2) Show(Page.Controls);
                    else NoctalCampaign.ReturnToMenu();
                    break;
                case Page.Death:
                    if (Selected == 0) Retry();
                    else NoctalCampaign.ReturnToMenu();
                    break;
                case Page.Options:
                    if (Selected == 5) Back();
                    else { NoctalSettings.Adjust(Selected, direction); view.RefreshOptions(); }
                    break;
                default: Back(); break;
            }
        }
    }
}
