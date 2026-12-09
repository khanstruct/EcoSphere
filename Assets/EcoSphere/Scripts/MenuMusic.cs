using UnityEngine;
using UnityEngine.SceneManagement;

namespace EcoSphere
{
    // A menu scene's music entry. The first entry plays its track, looping, and survives scene changes. A later scene's entry
    // with the same track defers to it (playback continues where it was); one with a different track takes over (the old track
    // stops). A scene with no entry (gameplay) stops the music.
    public sealed class MenuMusic : MonoBehaviour
    {
        static MenuMusic instance;
        public AudioClip clip;
        [Range(0, 1)] public float volume = .18f;
        public AudioSource Source { get; private set; }
        // Set when the scene being loaded has its own entry: entries wake before sceneLoaded fires.
        bool claimed;

        void Awake()
        {
            if (instance && instance != this)
            {
                if (instance.clip == clip) { instance.claimed = true; Destroy(gameObject); return; }
                instance.Retire();
            }
            instance = this; claimed = true;
            DontDestroyOnLoad(gameObject);
            Source = GameServices.Audio.CreateSource(gameObject,"Menu music",AudioChannel.Music,volume);
            Source.playOnAwake = false;
            Source.clip = clip;

            Source.loop = true;
            Source.spatialBlend = 0;
            Source.priority = 160;
            if (clip) Source.Play();
            SceneManager.sceneLoaded += SceneLoaded;
        }

        void SceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (claimed) { claimed = false; return; }
            Retire();
        }

        void Retire()
        {
            SceneManager.sceneLoaded -= SceneLoaded;
            if (Source) Source.Stop();
            if (instance == this) instance = null;
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            SceneManager.sceneLoaded -= SceneLoaded;
            if (instance == this) instance = null;
        }
    }
}
