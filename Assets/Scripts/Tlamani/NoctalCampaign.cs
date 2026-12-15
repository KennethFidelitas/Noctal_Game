using UnityEngine;
using UnityEngine.SceneManagement;

namespace Noctal
{
    public static class NoctalCampaign
    {
        public const string Entry = "V2_Entry";
        const string RoomKey = "Noctal.Room", FormKey = "Noctal.Anima";
        public static bool HasSave => PlayerPrefs.HasKey(RoomKey);
        static bool restoring;
        public static bool SkipTitle { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { restoring = SkipTitle = false; }

        public static void StartGame(bool resume)
        {
            if (resume && !HasSave) return;
            restoring = resume;
            SkipTitle = true;
            if (!resume) Save(0, false);
            Time.timeScale = 1;
            SceneManager.LoadScene(Entry);
        }

        public static void ReturnToMenu()
        {
            SkipTitle = true;
            Time.timeScale = 1;
            SceneManager.LoadScene("MainMenu");
        }

        public static void Save(int room, bool unlocked)
        {
            PlayerPrefs.SetInt(RoomKey, room);
            PlayerPrefs.SetInt(FormKey, unlocked ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static void Restore(NoctalLevel level)
        {
            if (!restoring || level.gameObject.scene.name != Entry) return;
            restoring = false;
            level.RestoreRoom(PlayerPrefs.GetInt(RoomKey), PlayerPrefs.GetInt(FormKey) == 1);
        }
    }
}