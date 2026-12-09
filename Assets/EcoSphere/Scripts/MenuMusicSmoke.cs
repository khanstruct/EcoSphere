using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace EcoSphere
{
    public sealed class MenuMusicSmoke : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod]
        static void Launch()
        {
            if(LaunchFlags.Has("-menuMusicSmoke"))
                new GameObject("Menu music checks").AddComponent<MenuMusicSmoke>();
        }
        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);
            yield return new WaitForSecondsRealtime(.5f);
            // The Title loops its own track; Play (through the button's pointer click) switches to the menu track in the Galaxy.
            var music=FindAnyObjectByType<MenuMusic>();
            if(!music || !music.Source.isPlaying || !music.Source.loop || music.Source.clip.name!="ecosphere-title")throw new System.Exception("Title music not looping ecosphere-title");
            var title=music;
            var play=FindAnyObjectByType<TitleView>().PlayButton.gameObject;
            UnityEngine.EventSystems.ExecuteEvents.Execute(play,new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current){button=UnityEngine.EventSystems.PointerEventData.InputButton.Left},UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
            yield return new WaitForSecondsRealtime(.6f);
            music=FindAnyObjectByType<MenuMusic>();
            if(SceneManager.GetActiveScene().name!=SceneNavigation.GalaxyScene || title || FindObjectsByType<MenuMusic>(FindObjectsSortMode.None).Length!=1 || !music.Source.isPlaying || music.Source.clip.name!="system-background")
                throw new System.Exception("Play did not switch the title music to the menu track in the Galaxy");
            var galaxyMusic=music;
            SceneManager.LoadScene(SceneNavigation.SystemScene);
            yield return new WaitForSecondsRealtime(.5f);
            FindAnyObjectByType<SystemView>().DismissIntroductionForSmoke(); yield return null;
            music=FindAnyObjectByType<MenuMusic>();
            if(music!=galaxyMusic || !music.Source.isPlaying || !music.Source.loop)throw new System.Exception("Menu music did not continue from the Galaxy into System");
            var originalSource=music.Source;
            music.Source.timeSamples=Mathf.Min(music.Source.clip.samples/2,music.Source.clip.frequency*3);
            int before=music.Source.timeSamples;
            FindAnyObjectByType<SystemView>().OpenPlanet(0);
            yield return new WaitForSecondsRealtime(.4f);
            FindAnyObjectByType<LevelPrepView>()?.DismissSetupTutorialForSmoke();
            if(!music || FindObjectsByType<MenuMusic>(FindObjectsSortMode.None).Length!=1 || music.Source!=originalSource || music.Source.timeSamples<before)
                throw new System.Exception("Music restarted or duplicated entering prep");
            before=music.Source.timeSamples;
            GameObject.Find("Back").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return new WaitForSeconds(.4f);
            if(!music || FindObjectsByType<MenuMusic>(FindObjectsSortMode.None).Length!=1 || music.Source!=originalSource || music.Source.timeSamples<before)
                throw new System.Exception("Music restarted or duplicated returning to System");
            SceneManager.LoadScene("FirstLight");
            yield return null; yield return null;
            if(FindAnyObjectByType<MenuMusic>())throw new System.Exception("Menu music leaked into gameplay");
            SceneManager.LoadScene("LevelPrep");
            yield return new WaitForSeconds(.4f);
            music=FindAnyObjectByType<MenuMusic>();
            if(!music || !music.Source.isPlaying)throw new System.Exception("Direct prep entry did not start music");
            Debug.Log("ECOSPHERE_MENU_MUSIC_PASSED: title track loops and Play switches to the menu track; same source and playback position across System/Prep/Back, no duplicates, gameplay cleanup, direct prep entry.");
            #if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
            #endif
        }
    }
}
