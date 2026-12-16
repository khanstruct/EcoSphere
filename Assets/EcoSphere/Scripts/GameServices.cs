using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace EcoSphere
{
    public enum GamePhase { System, Galaxy, Setup, Playing, Completing, Rating, Results, Failed, Title, Profiles, Catalogue }
    public sealed class GameSession
    {
        public int SystemNumber=1,PlanetIndex;
        public bool ReturningToSystem;
        // Set when completing the newest system's last world offers the next system's paths; Results then opens the Galaxy,
        // which announces them once and draws the paths forward.
        public bool NewSystemAvailable;
        public GamePhase Phase {get;internal set;}
        public WorldResult PendingResults {get;internal set;}
        // DEV-only composition readouts, keyed by world, handed from the level to the Results screen.
        readonly Dictionary<string,string> devReports=new Dictionary<string,string>();
        string DevReportKey=>SystemNumber+":"+PlanetIndex;
        internal void SetDevReport(string report)=>devReports[DevReportKey]=report;
        internal bool TryGetDevReport(out string report)=>devReports.TryGetValue(DevReportKey,out report);
        int[] pendingLoadout,activeLoadout;
        public WorldRecord Planet=>GameServices.Profile.GetPlanet(SystemNumber,PlanetIndex);
        // Power-ups setup assigned to the level's slots (null = empty slot); a retry keeps the same assignment.
        string[] pendingPowerups,activePowerups;
        public void PrepareLoadout(int[] selected,string[] powerups=null){pendingLoadout=(int[])selected.Clone();pendingPowerups=powerups!=null ? (string[])powerups.Clone() : null;}
        public int[] TakeLoadout(){var result=pendingLoadout;pendingLoadout=null;if(result!=null)activeLoadout=(int[])result.Clone();return result;}
        public string[] TakePowerups(){var result=pendingPowerups;pendingPowerups=null;activePowerups=result!=null ? (string[])result.Clone() : null;return result;}
        public void PrepareRetry(){if(activeLoadout!=null)pendingLoadout=(int[])activeLoadout.Clone();if(activePowerups!=null)pendingPowerups=(string[])activePowerups.Clone();}
    }
    public sealed class PauseService
    {
        readonly HashSet<object> requests=new HashSet<object>();
        float previousScale=1;
        public bool IsPaused=>requests.Count>0;
        public void Acquire(object owner){if(requests.Contains(owner))return;if(requests.Count==0)previousScale=Time.timeScale;requests.Add(owner);Time.timeScale=0;}
        public void Release(object owner){if(!requests.Remove(owner))return;if(requests.Count==0)Time.timeScale=previousScale;}
        public void Reset(){requests.Clear();previousScale=1;Time.timeScale=1;}
    }
    public sealed class SceneNavigation
    {
        public const string SystemScene="System",GalaxyScene="Galaxy",TitleScene="Title",ProfilesScene="Profiles",CatalogueScene="Catalogue";
        public void ShowTitle(){Load(TitleScene,GamePhase.Title);}
        // The device's profiles: creating one, and later choosing whose game to play.
        public void ShowProfiles(){Load(ProfilesScene,GamePhase.Profiles);}
        public void ShowSystem(){GameServices.Session.ReturningToSystem=true;Load(SystemScene,GamePhase.System);}
        // Opens a system's System screen (from the Galaxy map).
        public void ShowSystem(int number){GameServices.Session.SystemNumber=number;ShowSystem();}
        public void ShowGalaxy(){Load(GalaxyScene,GamePhase.Galaxy);}
        // Every recipe in the game (the System screen's Collection button); Back returns to the system it came from.
        public void ShowCatalogue(){Load(CatalogueScene,GamePhase.Catalogue);}
        // Leaving Results: the Galaxy when a completed system just opened new paths, otherwise back to the system.
        public void LeaveResults(int system){if(GameServices.Session.NewSystemAvailable)ShowGalaxy();else ShowSystem(system);}
        public void ShowSetup(){Load("LevelPrep",GamePhase.Setup);}
        public void ShowResults(){Load("Results",GamePhase.Results);}
        public void Play(string scene){Load(scene,GamePhase.Playing);}
        public void Retry(){GameServices.Session.PrepareRetry();Play(SceneManager.GetActiveScene().name);}
        // Leaving the game (the title's Exit). Checks replace the handler so a click doesn't end their run.
        public Action QuitHandler=QuitGame;
        public void Quit()=>QuitHandler();
        static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying=false;
#else
            Application.Quit();
#endif
        }
        void Load(string scene,GamePhase phase){GameServices.Pause.Reset();GameServices.Session.Phase=phase;SceneManager.LoadScene(scene);}
    }
    // One composition root. Services own state; scene controllers only present/use it.
    public static class GameServices
    {
        // The current player's game progress (worlds, unlocks, power-ups).
        public static ProfileService Profile {get;private set;}=new ProfileService();
        // The players on this device: their names and profile spheres (see DeviceProfiles.cs).
        public static DeviceProfileService DeviceProfiles {get;private set;}=new DeviceProfileService();
        public static GameSession Session {get;private set;}=new GameSession();
        public static PauseService Pause {get;private set;}=new PauseService();
        public static SceneNavigation UI {get;private set;}=new SceneNavigation();
        public static PlanetProgressService Progress {get;private set;}=new PlanetProgressService();
        public static AudioService Audio {get;private set;}=new AudioService();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset()
        {
            Pause.Reset();Profile=new ProfileService();DeviceProfiles=new DeviceProfileService();Session=new GameSession();Progress=new PlanetProgressService();UI=new SceneNavigation();Audio=new AudioService();
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bootstrap(){DeviceProfiles.Load();var root=new GameObject("Game services");UnityEngine.Object.DontDestroyOnLoad(root);root.AddComponent<GameServicesHost>();}
    }
}
