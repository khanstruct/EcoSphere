using UnityEditor;
using UnityEditor.SceneManagement;
namespace EcoSphere.Editor
{
    public static class DysonSmokeTools
    {
        // Run with -dysonSmoke (DEV mode): configures the catalog, then opens the System screen.
        public static void Smoke() { WorldCatalogTools.Configure(); EditorSceneManager.OpenScene(SystemSceneTools.ScenePath); EditorApplication.isPlaying = true; }
    }
}
