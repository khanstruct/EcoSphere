using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EcoSphere.Editor
{
    public static class MenuMusicTools
    {
        public const string MenuTrack = "Assets/EcoSphere/Audio/system-background.mp3", TitleTrack = "Assets/EcoSphere/Audio/ecosphere-title.mp3";
        // Each menu scene and the track its music entry plays; scenes sharing a track keep it playing between them.
        static readonly (string scene, string track)[] Scenes =
        {
            (TitleTools.ScenePath, TitleTrack), (ProfileTools.ScenePath, TitleTrack), (GalaxyTools.ScenePath, MenuTrack), (SystemSceneTools.ScenePath, MenuTrack), (LevelPrepTools.ScenePath, MenuTrack), (CatalogueTools.ScenePath, MenuTrack),
        };
        public static string TrackFor(string scenePath) { foreach (var entry in Scenes) if (entry.scene == scenePath) return entry.track; return MenuTrack; }

        // Gives the open scene its music entry, playing the track listed for it.
        public static void Configure() => Configure(TrackFor(EditorSceneManager.GetActiveScene().path));
        public static void Configure(string track)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(track);
            if (!clip) throw new Exception("Missing menu music " + track);
            foreach (var source in UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
                if (source.clip == clip) UnityEngine.Object.DestroyImmediate(source);
            var music = UnityEngine.Object.FindAnyObjectByType<MenuMusic>();
            if (!music) music = new GameObject("Menu Music").AddComponent<MenuMusic>();
            music.clip = clip;
            music.volume = .18f;
            EditorUtility.SetDirty(music);
        }

        [MenuItem("EcoSphere/Setup Continuous Menu Music")]
        public static void Setup()
        {
            foreach (var (path, track) in Scenes)
            {
                var scene = EditorSceneManager.OpenScene(path);
                Configure(track);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("ECOSPHERE_CONTINUOUS_MUSIC_CONFIGURED");
        }

        // -menuMusicSmoke: starts on the Title.
        public static void Smoke()
        {
            Setup();
            EditorSceneManager.OpenScene(TitleTools.ScenePath);
            EditorApplication.isPlaying = true;
        }
    }
}
