using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        // Real shots and clicks: an alien breakaway (Xenosphere) awards the Laser into the first slot; slots cap at three;
        // clicking a slot loads its Laser, and the sphere it displaced is the next shot after the Laser fires.
        internal IEnumerator CheckPowerups()
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Power-ups: "+message);}
            var catalog=PowerupCatalog.Current;var profile=GameServices.Profile;var laser=catalog.Get("laser");
            Expect(infestation && infestation.breakawayPowerup==laser,"the level carries the aliens, whose breakaway awards the Laser");
            Expect(powerupFrames.Count==catalog.maximumHeld && profile.Powerups.Count==0,"three empty slots to start");
            foreach(var frame in powerupFrames)Expect(frame.transform.position.x<gun.position.x && frame.sprite==catalog.emptySlot,"slots sit left of the cannon, with the red empty frame");
            CaptureGameplay("Powerup-empty.png");
            while(!ready || projectile || armBusy)yield return null;

            // A Fire match cuts loose a Water and two infested Waters hanging from it, well away from where the shot lands (so its
            // attachment knocks no alien off): the Xenosphere breakaway awards the Laser.
            SetTestBoard("Power-up test",(0,-1,SphereIds.Fire,false),(1,-1,SphereIds.Fire,false),(-1,-1,SphereIds.Water,false),(-2,-1,SphereIds.Water,true),(-2,0,SphereIds.Water,true),(1,0,SphereIds.Water,false),(0,1,SphereIds.Ice,false));
            yield return RealShot(SphereIds.Fire,new Vector2Int(1,-1));
            while(!ready)yield return null;
            Expect(PowerupsAwarded==1 && profile.Powerups.Count==1 && profile.Powerups[0]=="laser","the alien breakaway awards a Laser (awarded "+PowerupsAwarded+")");
            Expect(powerupSpheres[0] && powerupFrames[0].sprite==catalog.fullSlot && powerupFrames[1].sprite==catalog.emptySlot && powerupSpheres[0].GetComponentInChildren<LaserSphere>(true),
                "the first slot shows the held Laser in the green frame; the others stay red");
            CaptureGameplay("Powerup-held.png");

            // Three at most: further awards are lost while the slots are full.
            Expect(profile.GrantPowerup(laser) && profile.GrantPowerup(laser) && !profile.GrantPowerup(laser) && profile.Powerups.Count==3,"slots hold three; a fourth award is lost");
            yield return null;
            foreach(var sphere in powerupSpheres)Expect(sphere,"each full slot shows its power-up");

            // A real click on a slot loads its Laser; the displaced sphere becomes the next shot.
            int displaced=loadedType;
            Expect(Definition(displaced).Matchable,"an ordinary sphere is loaded before the power-up");
            yield return ClickWorld(powerupFrames[1].transform.position);
            Expect(loadedType==SphereIds.Laser && profile.Powerups.Count==2 && ready,"clicking a slot loads its Laser without firing (loaded "+Definition(loadedType).displayName+", held "+profile.Powerups.Count+", ready "+ready+")");
            CaptureGameplay("Powerup-loaded.png");
            yield return RealShot(SphereIds.Laser,new Vector2Int(1,0));
            while(!ready && !complete && !failed)yield return null;
            LaserSphere fired=null;
            foreach(var sphere in visuals.Values)if(sphere.TryGetComponent<LaserSphere>(out var found))fired=found;
            Expect(fired && Quaternion.Angle(fired.mechanism.localRotation,fired.MechanismRotation)<.01f,"the fired Laser attaches facing its (random) direction");
            Expect(loadedType==displaced,"the displaced "+Definition(displaced).displayName+" is the next shot (got "+Definition(loadedType).displayName+")");
            Debug.Log("ECOSPHERE_POWERUPS: alien breakaway awarded a Laser; three slots; a real click loaded it and the displaced sphere came next");
        }

        IEnumerator ClickWorld(Vector3 world)
        {
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var mouse=Mouse.current ?? InputSystem.AddDevice<Mouse>();
            Vector2 point=view.WorldToScreenPoint(world);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=point});yield return null;yield return null;
            InputSystem.QueueStateEvent(mouse,new MouseState{position=point,buttons=1});yield return null;yield return null;
            InputSystem.QueueStateEvent(mouse,new MouseState{position=point});yield return null;yield return null;
        }
    }

    public sealed class PowerupSmoke : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod]
        static void Launch(){if(LaunchFlags.Has("-powerupSmoke"))new GameObject("Power-up checks").AddComponent<PowerupSmoke>();}
        static IEnumerator Open(int planet)
        {
            FindAnyObjectByType<SystemView>().OpenPlanet(planet);yield return null;yield return null;
            var prep=FindAnyObjectByType<LevelPrepView>();foreach(int id in new[]{SphereIds.Fire,SphereIds.Water,SphereIds.Ice,SphereIds.Void})prep.AddSphere(id);
            if(!prep.Begin.interactable)throw new Exception("Power-ups: setup cannot begin");
            prep.Begin.onClick.Invoke();yield return null;yield return null;
            for(float t=0;t<1.5f;t+=Time.deltaTime)yield return null;
        }
        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);yield return null;yield return null;
            var record=WorldLevels.Get(1,3);if(!record.modifiers.Contains("alien-infestation"))record.modifiers.Add("alien-infestation");
            yield return Open(3);
            yield return FindAnyObjectByType<EcoSpherePrototype>().CheckPowerups();
            // Held power-ups carry over: back to the System screen and into another level, the two left are still shown.
            GameServices.UI.ShowSystem();for(int i=0;i<4 || !FindAnyObjectByType<SystemView>();i++)yield return null;
            FindAnyObjectByType<SystemView>().DismissIntroductionForSmoke();yield return null;
            yield return Open(2);
            var game=FindAnyObjectByType<EcoSpherePrototype>();
            if(GameServices.Profile.Powerups.Count!=2 || !game.PowerupSpheres[0] || !game.PowerupSpheres[1] || game.PowerupSpheres[2])throw new Exception("Power-ups: held power-ups must carry over to the next level");
            Debug.Log("ECOSPHERE_POWERUP_PASSED: Xenosphere awards the Laser; three slots left of the cannon; clicking loads it and the displaced sphere comes next; held power-ups carry over between levels");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }
    }
}
