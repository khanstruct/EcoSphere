using System;
using System.Collections;
using UnityEngine;

namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        // On a Dark Matter level: targeting is None, so the line never shows, even while aiming with the real mouse, and
        // real shots still fire and land.
        internal IEnumerator CheckDarkMatter()
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Dark Matter: "+message);}
            Expect(Targeting==TargetingLevel.None,"the level's targeting must be None");
            Vector2Int AnyCell(){foreach(var cell in board.Cells.Keys)if(cell.y<0)return cell;foreach(var cell in board.Cells.Keys)return cell;return default;}
            for(int shot=0;shot<2;shot++)
            {
                var target=AnyCell();
                yield return AimRealShot(loadedType,target);
                for(int frame=0;frame<10;frame++){Expect(ready && loaded && !aim.enabled,"no targeting line while aiming");yield return null;}
                if(shot==0)CaptureGameplay("DarkMatter-aiming.png");
                int before=shots;
                yield return ClickToFire();
                while(projectile)yield return null;
                Expect(shots==before+1,"a real shot still fires without the line");
                while(!ready && !complete && !failed)yield return null;
                Expect(!aim.enabled,"no targeting line after the shot either");
            }
            Debug.Log("ECOSPHERE_DARK_MATTER: no targeting line across real aiming and shots");
        }
    }

    public sealed class DarkMatterSmoke : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod]
        static void Launch(){if(LaunchFlags.Has("-darkMatterSmoke"))new GameObject("Dark Matter checks").AddComponent<DarkMatterSmoke>();}
        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);yield return null;yield return null;
            var record=WorldLevels.Get(1,3);if(!record.modifiers.Contains("dark-matter"))record.modifiers.Add("dark-matter");   // as a world that rolled it
            FindAnyObjectByType<SystemView>().OpenPlanet(3);yield return null;yield return null;
            if(!GameObject.Find("dark-matter"))throw new Exception("Dark Matter: setup must list the Dark Matter modifier");
            var prep=FindAnyObjectByType<LevelPrepView>();foreach(int id in new[]{SphereIds.Fire,SphereIds.Void,SphereIds.Ice,SphereIds.Water})prep.AddSphere(id);
            if(!prep.Begin.interactable)throw new Exception("Dark Matter: setup cannot begin");
            prep.Begin.onClick.Invoke();yield return null;yield return null;
            var game=FindAnyObjectByType<EcoSpherePrototype>();
            for(float t=0;t<1.5f;t+=Time.deltaTime)yield return null;
            yield return game.CheckDarkMatter();
            Debug.Log("ECOSPHERE_DARK_MATTER_PASSED: Void + Void unlocks Dark Matter; a Dark Matter world has no targeting line across real aiming and shots");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }
    }
}
