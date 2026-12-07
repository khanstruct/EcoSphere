using System.Collections.Generic;
using System.Linq;
using UnityEditor;

namespace EcoSphere.Editor
{
    // The one place that says how the build's scenes begin: the game opens on the title, then the Galaxy map, then the
    // System screen. Scene tools register their scene here instead of each moving itself to the front.
    public static class BuildSceneOrder
    {
        public static readonly string[] Opening = { TitleTools.ScenePath, GalaxyTools.ScenePath, SystemSceneTools.ScenePath };

        // Adds the scene if missing (enabled), then puts the opening scenes first in their order; the rest keep theirs.
        public static void Register(string path)
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            var entry = scenes.Find(scene => scene.path == path);
            if (entry == null) scenes.Add(new EditorBuildSettingsScene(path, true)); else entry.enabled = true;
            var front = new List<EditorBuildSettingsScene>();
            foreach (string opening in Opening)
            {
                var found = scenes.Find(scene => scene.path == opening);
                if (found != null) { scenes.Remove(found); front.Add(found); }
            }
            EditorBuildSettings.scenes = front.Concat(scenes).ToArray();
        }
    }
}
