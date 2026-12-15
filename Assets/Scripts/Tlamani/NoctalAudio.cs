using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Noctal
{
    public sealed class NoctalAudio : MonoBehaviour
    {
        private static NoctalAudio current;
        private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        private readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();
        private AudioSource music, previous, effects, beam;
        private TlamaniAbilities abilities;
        private TlamaniVitals vitals;
        private string scene;
        private const float MusicVolume = .26f;
        private const float EffectsVolume = .58f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (current == null) new GameObject("Noctal Audio").AddComponent<NoctalAudio>();
        }

        private AudioSource Source(bool loop)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.volume = 0;
            return source;
        }

        private void Awake()
        {
            current = this;
            DontDestroyOnLoad(gameObject);
            music = Source(true);
            previous = Source(true);
            effects = Source(false);
            effects.volume = EffectsVolume * NoctalSettings.Effects;
            beam = Source(true);
            beam.clip = Clip("Beam");
            SceneManager.activeSceneChanged += SceneChanged;
            SceneChanged(default, SceneManager.GetActiveScene());
        }

        private void OnDestroy()
        {
            SceneManager.activeSceneChanged -= SceneChanged;
            if (current == this) current = null;
        }

        private void SceneChanged(Scene oldScene, Scene next)
        {
            scene = next.name;
            abilities = FindObjectOfType<TlamaniAbilities>();
            vitals = FindObjectOfType<TlamaniVitals>();
            beam.Stop();
            beam.volume = 0;
            if (scene == "GameOver") Play("Death");
        }

        private AudioClip Clip(string key)
        {
            if (!clips.TryGetValue(key, out var clip))
            {
                clips[key] = clip = Resources.Load<AudioClip>("NoctalAudio/" + key);
                if (clip == null) Debug.LogWarning("Audio ausente: " + key);
            }
            return clip;
        }

        public static void Play(string key, float gain = .65f)
        {
            if (current == null) return;
            float now = Time.unscaledTime;
            if (current.lastPlayed.TryGetValue(key, out var last) && now - last < .055f) return;
            current.lastPlayed[key] = now;
            var clip = current.Clip(key);
            if (clip != null) current.effects.PlayOneShot(clip, gain);
        }

        private string Theme(NoctalLevel level)
        {
            switch (scene)
            {
                case "MainMenu": case "Intro": case "GameOver": return "Moon";
                case "Final_Boss": return level != null && level.boss != null && level.boss.IsPhaseTwo ? "Llanthu" : "Siege";
                case "Enemies_Room": return "Hunt";
                case "Galería_Luz": return "Light";
                case "Mecanicas_Noctal": case NoctalCampaign.Entry:
                    if (level == null) break;
                    if (level.Room >= 4 && !level.BossDefeated) return "Eclipse";
                    if (level.Room == 2) return "Hunt";
                    if (level.Room == 1 || level.Room >= 3) return "Light";
                    break;
            }
            return "Temple";
        }

        private void LateUpdate()
        {
            var level = NoctalLevel.Instance;
            bool ended = (level != null && level.Won) || (vitals != null && vitals.IsDead);
            bool paused = Time.timeScale == 0;
            var track = Clip(Theme(level));
            if (music.clip != track)
            {
                (previous, music) = (music, previous);
                if (music.clip != track)
                {
                    music.Stop();
                    music.volume = 0;
                    music.clip = track;
                }
                if (track != null && !music.isPlaying) music.Play();
            }
            float dt = Time.unscaledDeltaTime;
            effects.volume = EffectsVolume * NoctalSettings.Effects;
            float target = (ended ? 0 : paused || scene == "GameOver" ? .07f : MusicVolume) * NoctalSettings.Music;
            music.volume = Mathf.MoveTowards(music.volume, target, dt * (ended ? .8f : .24f));
            previous.volume = Mathf.MoveTowards(previous.volume, 0, dt * .32f);
            if (previous.volume == 0 && previous.isPlaying) previous.Stop();

            bool active = !paused && !ended && abilities != null && abilities.isActiveAndEnabled && abilities.IsLighting;
            if (active && !beam.isPlaying) beam.Play();
            beam.volume = Mathf.MoveTowards(beam.volume, active ? .18f * NoctalSettings.Effects : 0, dt * 3);
            if (!active && beam.volume == 0 && beam.isPlaying) beam.Stop();
        }
    }
}
