using UnityEditor;
using UnityEditor.SceneManagement;
namespace EcoSphere.Editor
{
    public static class BossSmokeTools
    {
        // Run with -bossSmoke (DEV mode): opens the System screen and plays BossSmoke (the boss system's layout and level).
        public static void Smoke() { EditorSceneManager.OpenScene(SystemSceneTools.ScenePath); EditorApplication.isPlaying = true; }
    }
}
