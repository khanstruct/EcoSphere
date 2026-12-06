using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        // Real shots: an alien breakaway (Xenosphere) awards a Laser into storage, not into this level's slots (setup assigned
        // none); storage holds any number.
        internal IEnumerator CheckPowerupAward()
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Power-ups: "+message);}
            var catalog=PowerupCatalog.Current;var profile=GameServices.Profile;var laser=catalog.Get("laser");
            Expect(infestation && infestation.breakawayPowerup==laser,"the level carries the aliens, whose breakaway awards the Laser");
            Expect(powerupFrames.Count==profile.PowerupSlots() && profile.Powerups.Count==0,"one frame per owned slot, nothing stored yet");
            foreach(var frame in powerupFrames)Expect(frame.transform.position.x<gun.position.x && frame.sprite==catalog.emptySlot,"slots sit left of the cannon, empty (red) when setup assigned nothing");
            CaptureGameplay("Powerup-empty.png");
            while(!ready || projectile || armBusy)yield return null;
            // A Fire match cuts loose a Water and two infested Waters hanging from it, well away from where the shot lands (so its
            // attachment knocks no alien off): the Xenosphere breakaway awards the Laser.
            SetTestBoard("Power-up test",(0,-1,SphereIds.Fire,false),(1,-1,SphereIds.Fire,false),(-1,-1,SphereIds.Water,false),(-2,-1,SphereIds.Water,true),(-2,0,SphereIds.Water,true),(1,0,SphereIds.Water,false),(0,1,SphereIds.Ice,false));
            yield return RealShot(SphereIds.Fire,new Vector2Int(1,-1));
            while(!ready)yield return null;
            Expect(PowerupsAwarded==1 && profile.PowerupCount("laser")==1,"the alien breakaway stores a Laser (awarded "+PowerupsAwarded+")");
            foreach(var frame in powerupFrames)Expect(frame.sprite==catalog.emptySlot,"an earned power-up goes to storage, not this level's slots");
            for(int i=0;i<3;i++)profile.GrantPowerup(laser);
            Expect(profile.PowerupCount("laser")==4,"storage holds any number of power-ups");
        }

        // Real clicks: setup assigned Lasers to the first two slots. Clicking one loads it and spends it from storage; the sphere
        // it displaced is the next shot after the Laser fires.
        internal IEnumerator CheckAssignedPowerups(int stored)
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Power-ups: "+message);}
            var catalog=PowerupCatalog.Current;var profile=GameServices.Profile;
            Expect(slotPowerups.Length==powerupFrames.Count && slotPowerups[0]=="laser" && slotPowerups[1]=="laser" && slotPowerups[2]==null,"the level's slots hold setup's assignment");
            Expect(powerupFrames[0].sprite==catalog.fullSlot && powerupFrames[1].sprite==catalog.fullSlot && powerupFrames[2].sprite==catalog.emptySlot &&
                powerupSpheres[0] && powerupSpheres[1] && !powerupSpheres[2],"assigned slots show their sphere in the green frame");
            Expect(profile.PowerupCount("laser")==stored,"assigning spends nothing");
            while(!ready || projectile || armBusy)yield return null;
            int displaced=loadedType;
            Expect(Definition(displaced).Matchable,"an ordinary sphere is loaded before the power-up");
            yield return ClickWorld(powerupFrames[1].transform.position);
            Expect(loadedType==SphereIds.Laser && ready && slotPowerups[1]==null && powerupFrames[1].sprite==catalog.emptySlot && profile.PowerupCount("laser")==stored-1,
                "clicking a slot loads its Laser without firing and spends it from storage (loaded "+Definition(loadedType).displayName+", stored "+profile.PowerupCount("laser")+")");
            CaptureGameplay("Powerup-loaded.png");
            yield return RealShot(SphereIds.Laser,new Vector2Int(1,0));
            while(!ready && !complete && !failed)yield return null;
            LaserSphere fired=null;
            foreach(var sphere in visuals.Values)if(sphere.TryGetComponent<LaserSphere>(out var found))fired=found;
            Expect(fired && Quaternion.Angle(fired.mechanism.localRotation,fired.MechanismRotation)<.01f,"the fired Laser attaches facing its (random) direction");
            Expect(loadedType==displaced,"the displaced "+Definition(displaced).displayName+" is the next shot (got "+Definition(loadedType).displayName+")");
        }

        IEnumerator ClickWorld(Vector3 world)
        {
            var mouse=PointerTestInput.PrepareMouse();
            Vector2 point=view.WorldToScreenPoint(world);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=point});yield return null;yield return null;
            InputSystem.QueueStateEvent(mouse,new MouseState{position=point,buttons=1});yield return null;yield return null;
            InputSystem.QueueStateEvent(mouse,new MouseState{position=point});yield return null;yield return null;
        }
    }

    // Run with PowerupTools.Smoke and -powerupSmoke (DEV mode: three slots; DEV is switched off where ownership matters).
    public sealed class PowerupSmoke : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod]
        static void Launch(){if(LaunchFlags.Has("-powerupSmoke"))new GameObject("Power-up checks").AddComponent<PowerupSmoke>();}
        static void Expect(bool value,string message){if(!value)throw new Exception("Power-ups: "+message);}

        // Opens a planet's setup from the System screen.
        static IEnumerator OpenSetup(int planet)
        {
            var system=FindAnyObjectByType<SystemView>();system.DismissIntroductionForSmoke();yield return null;
            system.OpenPlanet(planet);yield return null;yield return null;
            var prep=FindAnyObjectByType<LevelPrepView>();prep.DismissSetupTutorialForSmoke();
            yield return new WaitForSeconds(.3f);
            Expect(prep.PowerupSlotFrames.Count==GameServices.Profile.PowerupSlots(),"setup shows one power-up slot per owned slot");
            // Each sphere tile shows its recipe circles (DEV: all filled).
            foreach(var circles in FindObjectsByType<RecipeCircles>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                Expect(circles.GoldCircles.Count>=1 && circles.RedCircle && circles.FilledGold==circles.GoldCircles.Count && circles.RedCircle.Filled,"setup tiles show every circle filled in DEV");
            Expect(FindObjectsByType<RecipeCircles>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length>0,"setup tiles show recipe circles");
        }
        static IEnumerator Click(LevelPrepView prep,Transform target,string label)=>PointerTestInput.ClickUI(prep.PrepCamera,target,label);
        // Assigns through the setup UI with real clicks: open the slot's picker, choose the option.
        static IEnumerator Assign(LevelPrepView prep,int slot,string option,int expectedFree)
        {
            yield return Click(prep,prep.PowerupSlotFrames[slot].transform,"power-up slot "+(slot+1));
            Expect(prep.PowerupPickerOpen,"clicking a slot opens the power-up picker");
            var choice=prep.PowerupPickerList.Find(option);
            Expect(choice,"the picker offers "+option);
            if(expectedFree>0)Expect(choice.GetComponentInChildren<TMPro.TMP_Text>().text.EndsWith("×"+expectedFree),"the picker shows how many are free ("+choice.GetComponentInChildren<TMPro.TMP_Text>().text+")");
            yield return Click(prep,choice,option);
            Expect(!prep.PowerupPickerOpen,"choosing closes the picker");
        }
        static IEnumerator Begin(LevelPrepView prep)
        {
            foreach(int id in new[]{SphereIds.Fire,SphereIds.Water,SphereIds.Ice,SphereIds.Void})prep.AddSphere(id);
            Expect(prep.Begin.interactable,"setup cannot begin");
            yield return Click(prep,prep.Begin.transform,"Begin");
            for(float t=0;t<1.5f;t+=Time.deltaTime)yield return null;
        }
        static IEnumerator BackToSystem()
        {
            GameServices.UI.ShowSystem();for(int i=0;i<4 || !FindAnyObjectByType<SystemView>();i++)yield return null;
        }

        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);yield return null;yield return null;
            var profile=GameServices.Profile;profile.Active.powerups.Clear();
            var record=WorldLevels.Get(1,3);if(!record.modifiers.Contains("alien-infestation"))record.modifiers.Add("alien-infestation");

            // 1. Nothing stored: the picker says so; the level starts with empty slots; the alien breakaway stores a Laser.
            yield return OpenSetup(3);
            var prep=FindAnyObjectByType<LevelPrepView>();
            yield return Click(prep,prep.PowerupSlotFrames[0].transform,"power-up slot 1");
            Expect(prep.PowerupPickerOpen && prep.PowerupPickerList.Find("No power-ups") && !prep.PowerupPickerList.Find("Pick laser"),"with nothing stored the picker says so");
            yield return Click(prep,prep.PowerupPickerList.Find("Cancel"),"Cancel");
            Expect(!prep.PowerupPickerOpen && prep.AssignedPowerups[0]==null,"Cancel closes the picker and leaves the slot empty");
            yield return Begin(prep);
            yield return FindAnyObjectByType<EcoSpherePrototype>().CheckPowerupAward();

            // 2. Assign two of the four stored Lasers in setup; firing one spends it, the other stays stored.
            yield return BackToSystem();
            yield return OpenSetup(2);prep=FindAnyObjectByType<LevelPrepView>();
            yield return Assign(prep,0,"Pick laser",4);
            yield return Assign(prep,1,"Pick laser",3);
            Expect(prep.AssignedPowerups[0]=="laser" && prep.AssignedPowerups[1]=="laser" && prep.AssignedPowerups[2]==null,"setup holds the assignment");
            Expect(prep.PowerupSlotFrames[0].sprite==PowerupCatalog.Current.fullSlot && prep.PowerupSlotFrames[2].sprite==PowerupCatalog.Current.emptySlot,"assigned setup slots show the green frame");
            CapturePrep(prep,"Powerup-setup.png");
            yield return Begin(prep);
            yield return FindAnyObjectByType<EcoSpherePrototype>().CheckAssignedPowerups(4);
            yield return BackToSystem();
            Expect(profile.PowerupCount("laser")==3,"the unused assigned Laser stays in storage (stored "+profile.PowerupCount("laser")+")");

            // 3. Tools + Tools discovers a power-up slot upgrade (outside DEV), adding a slot; Results announces it as an upgrade.
            var settings=Resources.Load<DevelopmentSettings>("DevelopmentSettings");bool previousDev=settings.devModeEnabled;
            var tools=PowerupCatalog.Current.slotUpgrades.Find(u=>u.first==ElementId.Tools);
            try
            {
                settings.devModeEnabled=false;profile.Active.unlockedUpgrades.Clear();
                Expect(profile.PowerupSlots()==1,"outside DEV a new player has one slot");
                // Storage: one slot per sphere with all its recipes found; a power-up earned with storage full is lost.
                profile.Active.powerups.Clear();
                int storage=profile.PowerupStorage;var laserPowerup=PowerupCatalog.Current.Get("laser");
                for(int i=0;i<storage;i++)Expect(profile.GrantPowerup(laserPowerup),"storage takes up to "+storage);
                Expect(!profile.GrantPowerup(laserPowerup) && profile.Powerups.Count==storage,"a power-up earned with storage full is lost");
                profile.Active.powerups.Clear();
                var totals=new double[ElementComposition.Capacity];totals[(int)ElementId.Tools]=900;totals[(int)ElementId.Fire]=100;
                var result=GameServices.Progress.Complete(3,1,-.02f,0,null,totals);
                Expect(result.anomalies.Contains(tools.id) && profile.Active.unlockedUpgrades.Contains(tools.id) && profile.PowerupSlots()==2,"a Tools-majority world discovers the slot upgrade and adds a slot");
                var again=GameServices.Progress.Complete(3,4,-.02f,0,null,totals);
                Expect(!again.anomalies.Contains(tools.id),"an upgrade is discovered only once");
                // Undiscovered again for the Results check: a fresh world discovers it and becomes the pending result.
                profile.Active.unlockedUpgrades.Remove(tools.id);
                result=GameServices.Progress.Complete(3,2,-.02f,0,null,totals);
                Expect(result.anomalies.Contains(tools.id),"the Results check needs a fresh discovery");
            }
            finally{settings.devModeEnabled=previousDev;}
            SceneManager.LoadScene("Results");yield return new WaitForSecondsRealtime(.6f);
            var results=FindAnyObjectByType<ResultsView>();
            float deadline=Time.realtimeSinceStartup+40;
            while(results.ShownAnomaly==null && Time.realtimeSinceStartup<deadline)
            {
                if(results.OkButton && results.OkButton.interactable && results.OkButton.gameObject.activeInHierarchy)results.OkButton.onClick.Invoke();
                yield return null;
            }
            Expect(results.ShownAnomaly==tools,"Results announces the slot upgrade");
            Expect(GameObject.Find("Anomaly title").GetComponent<TMPro.TMP_Text>().text=="Upgrade" && GameObject.Find("Anomaly image").GetComponent<UnityEngine.UI.Image>().sprite==tools.image &&
                GameObject.Find("Anomaly description").GetComponent<TMPro.TMP_Text>().text=="Additional Powerup Slot Added" && !GameObject.Find("Anomaly name"),
                "the panel is headed Upgrade, shows the power-up chamber, and reads Additional Powerup Slot Added beneath");
            Expect(results.AnomalyPlayCount==1,"the upgrade voice plays");
            yield return new WaitForSecondsRealtime(.4f);
            CaptureResults(results,"Powerup-upgrade.png");
            yield return PointerTestInput.ClickUI(results.View,results.AnomalyButton.transform,"the upgrade's Continue");
            yield return new WaitForSecondsRealtime(.5f);
            Expect(results.Settled && results.ContinueButton.interactable,"dismissing the upgrade unlocks Continue");

            // 4. Recipe circles: Mud + Lightning discovers Life (its first circle); later Mud + Spirit is a new recipe for owned
            // Life, announced on Results as "New Recipe Found" with its second circle filling.
            var life=SphereCatalog.Current.Get(SphereIds.Life);
            try
            {
                settings.devModeEnabled=false;
                profile.Active.unlockedSpheres.Remove(SphereIds.Life);profile.Active.foundRecipes.Clear();
                var totals=new double[ElementComposition.Capacity];totals[(int)ElementId.Mud]=600;totals[(int)ElementId.Lightning]=600;
                var first=GameServices.Progress.Complete(3,3,-.02f,0,null,totals);
                Expect(first.discoveryDetails.Exists(d=>d.sphereId==SphereIds.Life && d.kind==DiscoveryKind.Recipe) && RecipeProgress.GoldFilled(profile.Active,life)==1,"Mud + Lightning discovers Life and fills one circle");
                totals=new double[ElementComposition.Capacity];totals[(int)ElementId.Mud]=600;totals[(int)ElementId.Spirit]=600;
                var second=GameServices.Progress.Complete(3,0,-.02f,0,null,totals);
                Expect(second.discoveryDetails.Exists(d=>d.sphereId==SphereIds.Life && d.kind==DiscoveryKind.NewRecipe) && RecipeProgress.GoldFilled(profile.Active,life)==2,
                    "Mud + Spirit is a new recipe for owned Life and fills its second circle");
            }
            finally{settings.devModeEnabled=previousDev;}
            SceneManager.LoadScene("Results");yield return new WaitForSecondsRealtime(.6f);
            results=FindAnyObjectByType<ResultsView>();
            deadline=Time.realtimeSinceStartup+40;
            while(results.RevealPhase!=DiscoveryRevealPhase.Ready && Time.realtimeSinceStartup<deadline)yield return null;
            settings.devModeEnabled=false;
            try
            {
                Expect(GameObject.Find("Discovery title").GetComponent<TMPro.TMP_Text>().text=="New Recipe Found" && results.RevealCircles.gameObject.activeSelf &&
                    results.RevealCircles.GoldCircles.Count==RecipeProgress.GoldCircles(life) && results.RevealCircles.FilledGold==2,"Results shows New Recipe Found with Life's circles filling to 2");
                Expect(results.RevealCircles.Flares>=1,"the newly filled circle flares");
                Expect(results.LastAnnouncement==GameAudioSettings.Current.newRecipe && results.LastAnnouncement.name=="new-recipe","New Recipe Found announces with the new-recipe voice");
            }
            finally{settings.devModeEnabled=previousDev;}
            CaptureResults(results,"Recipe-circles-results.png");
            Debug.Log("ECOSPHERE_POWERUP_PASSED: recipe circles on setup tiles and Results (New Recipe Found); storage capped by completed spheres, extras lost; setup assigns them to slots by real clicks; firing spends one, unused stay stored; Tools + Tools adds a slot once, announced as an upgrade on Results");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }

        static void CaptureResults(ResultsView results,string file)
        {
            var camera=results.View;var target=new RenderTexture(900,1600,24);var previous=camera.targetTexture;camera.targetTexture=target;results.Reflow();
            Canvas.ForceUpdateCanvases();
            foreach(var preview in FindObjectsByType<SpherePreview>(FindObjectsSortMode.None))if(preview.PreviewCamera)preview.PreviewCamera.Render();
            camera.Render();var old=RenderTexture.active;RenderTexture.active=target;
            var pixels=new Texture2D(900,1600,TextureFormat.RGB24,false);pixels.ReadPixels(new Rect(0,0,900,1600),0,0);pixels.Apply();RenderTexture.active=old;
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.dataPath,"../Logs/"+file),pixels.EncodeToPNG());
            camera.targetTexture=previous;results.Reflow();target.Release();Destroy(target);Destroy(pixels);
        }
        static void CapturePrep(LevelPrepView prep,string file)
        {
            var camera=prep.PrepCamera;var target=new RenderTexture(900,1600,24);var previous=camera.targetTexture;camera.targetTexture=target;prep.Reflow();
            Canvas.ForceUpdateCanvases();
            foreach(var preview in FindObjectsByType<SpherePreview>(FindObjectsSortMode.None))if(preview.PreviewCamera)preview.PreviewCamera.Render();
            camera.Render();var old=RenderTexture.active;RenderTexture.active=target;
            var pixels=new Texture2D(900,1600,TextureFormat.RGB24,false);pixels.ReadPixels(new Rect(0,0,900,1600),0,0);pixels.Apply();RenderTexture.active=old;
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.dataPath,"../Logs/"+file),pixels.EncodeToPNG());
            camera.targetTexture=previous;prep.Reflow();target.Release();Destroy(target);Destroy(pixels);
        }
    }
}
