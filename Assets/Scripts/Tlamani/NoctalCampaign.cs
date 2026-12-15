using UnityEngine;
using UnityEngine.SceneManagement;

namespace Noctal
{
    public static class NoctalCampaign
    {
        public const string Entry = "V2_Entry";
        const string SceneKey = "Noctal.Scene", RoomKey = "Noctal.Room", FormKey = "Noctal.Anima";
        static string SavedScene => PlayerPrefs.GetString(SceneKey, Entry);
        public static bool HasSave => PlayerPrefs.HasKey(RoomKey) && Application.CanStreamedLevelBeLoaded(SavedScene);
        static bool restoring;
        public static bool SkipTitle { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { restoring = SkipTitle = false; }

        public static void StartGame(bool resume)
        {
            if (resume && !HasSave) return;
            restoring = resume;
            SkipTitle = true;
            if (!resume) Save(Entry, 0, false);
            Time.timeScale = 1;
            SceneManager.LoadScene(resume ? SavedScene : Entry);
        }

        public static void ReturnToMenu()
        {
            var level = NoctalLevel.Instance;
            if (level != null && !level.Won)
                Save(level.gameObject.scene.name, level.Room, level.player.GetComponent<TlamaniAbilities>().PumaUnlocked);
            SkipTitle = true;
            Time.timeScale = 1;
            SceneManager.LoadScene("MainMenu");
        }

        public static void Save(string scene, int room, bool unlocked)
        {
            PlayerPrefs.SetString(SceneKey, scene);
            PlayerPrefs.SetInt(RoomKey, room);
            PlayerPrefs.SetInt(FormKey, unlocked ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static void Restore(NoctalLevel level)
        {
            if (!restoring || level.gameObject.scene.name != SavedScene) return;
            restoring = false;
            level.RestoreRoom(PlayerPrefs.GetInt(RoomKey), PlayerPrefs.GetInt(FormKey) == 1);
        }
    }
}
