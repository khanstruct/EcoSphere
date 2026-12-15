using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        // A Continuous Rotation world, with a Time Warp, a Stasis and an Orbit in its slots (real clicks and real shots):
        // 1. No per-round turn: the cluster turns steadily on its own, at its rate.
        // 2. A real shot lands while it turns, and the round adds no turn of its own.
        // 3. Time Warp: the cluster spins three quarters of a turn backwards while the shot rewinds, then turns on from there.
        // 4. Stasis: the cluster stops, through the shots it lasts, and turns again once it ends.
        // 5. Orbit (a real click): the round it passes speeds the turn up for a moment, then it settles back to its rate.
        // 6. A sphere the turn swings into an edge loses the level.
        internal IEnumerator CheckContinuousRotation()
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Continuous Rotation: "+message);}
            var rotation=continuousRotation;var catalog=PowerupCatalog.Current;
            Expect(rotation && Mathf.Approximately(rotationDegrees,0),"the world spins continuously and has no per-round turn");
            float rate=rotation.degreesPerSecond;
            Func<Vector3> Core=()=>coreSphere.transform.position;
            IEnumerator Shoot()
            {
                yield return AimRealShotAt(SphereIds.Fire,Core);
                yield return ClickToFire();
                while(!ready && !complete && !failed)yield return null;
                Expect(!complete && !failed,"the level goes on");
            }
            while(!ready || projectile || armBusy)yield return null;

            // 1. The steady turn.
            float from=spinAngle,started=Time.time;
            yield return new WaitForSeconds(1.5f);
            float turned=spinAngle-from,expected=rate*(Time.time-started);
            Expect(Mathf.Abs(turned-expected)<Mathf.Abs(rate)*.15f && Mathf.Abs(Mathf.DeltaAngle(cluster.eulerAngles.z,spinAngle))<.01f,
                "it turns "+rate+"° a second on its own ("+turned.ToString("0.0")+"° in "+(Time.time-started).ToString("0.0")+" s)");
            CaptureGameplay("ContinuousRotation.png");

            // 2. A real shot while it turns: it lands, and the round adds nothing to the steady turn.
            int cellsBefore=board.Cells.Count;from=spinAngle;started=Time.time;
            yield return Shoot();
            turned=spinAngle-from;expected=rate*(Time.time-started);
            Expect(shots>0 && (board.Cells.Count!=cellsBefore || lastMatch>0),"the shot lands on the turning cluster");
            Expect(Mathf.Abs(turned-expected)<Mathf.Abs(rate)*.3f+1,"no per-round turn: "+turned.ToString("0.0")+"° over the shot, "+expected.ToString("0.0")+"° from the steady turn");

            // 3. Time Warp: three quarters of a turn backwards while the shot rewinds.
            int warpSlot=Array.IndexOf(slotPowerups,"time-warp");var warp=catalog.Get("time-warp");
            Expect(warpSlot>=0,"setup's Time Warp is in a slot");
            yield return ClickWorld(powerupFrames[warpSlot].transform.position);
            Expect(LevelPopupOpen && Time.timeScale==0,"it asks first, the game paused");
            float paused=spinAngle;yield return new WaitForSecondsRealtime(.3f);
            Expect(spinAngle==paused,"the cluster waits while the game is paused");
            yield return PointerTestInput.ClickUI(null,ConfirmPopup.ContinueButton.transform,"Time Warp Confirm");
            yield return null;
            Expect(Rewinding,"time rewinds");
            float back=Mathf.Sign(rate)*360*rotation.rewindTurns,furthest=0;bool captured=false;started=Time.time;
            // What is seen: the sphere farthest out on the cluster sweeps the whole backwards spin on screen.
            GameObject watched=null;float far=0;Vector2Int watchedCell=default;
            foreach(var entry in visuals)if(entry.Value && BoardRules.Position(entry.Key).magnitude>far){far=BoardRules.Position(entry.Key).magnitude;watched=entry.Value;watchedCell=entry.Key;}
            float Bearing()=>Mathf.Atan2(watched.transform.position.y-cluster.position.y,watched.transform.position.x-cluster.position.x)*Mathf.Rad2Deg;
            float swept=0,bearing=Bearing();
            while(Rewinding)
            {
                if(watched.activeInHierarchy){float now=Bearing();swept+=Mathf.DeltaAngle(bearing,now);bearing=now;}
                furthest=Mathf.Max(furthest,(paused-spinAngle)*Mathf.Sign(rate));
                if(!captured && furthest>back*.4f*Mathf.Sign(rate)){CaptureGameplay("ContinuousRotation-rewind.png");captured=true;}
                yield return null;
            }
            float rewound=(paused-spinAngle)*Mathf.Sign(rate);
            Expect(ready && Mathf.Abs(rewound-Mathf.Abs(back))<Mathf.Abs(rate)*.2f+1 && furthest<=Mathf.Abs(back)+1,
                "it spun "+rewound.ToString("0")+"° backwards while the shot rewound ("+Mathf.Abs(back)+"° expected) in "+(Time.time-started).ToString("0.00")+" s");
            Expect(Mathf.Abs(Time.time-started-warp.rewindSeconds)<.3f,"quickly: over the rewind's "+warp.rewindSeconds+" s");
            swept+=Mathf.DeltaAngle(bearing,Bearing());
            Expect(Mathf.Abs(-swept*Mathf.Sign(rate)-Mathf.Abs(back))<12,"on screen the cluster's spheres swept "+(-swept*Mathf.Sign(rate)).ToString("0")+"° backwards ("+Mathf.Abs(back)+"° expected)");
            Expect(Vector2.Distance(watched.transform.position,cluster.TransformPoint(BoardRules.Position(watchedCell)))<.01f,"and end exactly in their cells");
            from=spinAngle;yield return new WaitForSeconds(.5f);
            Expect((spinAngle-from)*Mathf.Sign(rate)>Mathf.Abs(rate)*.3f,"then it turns on from there");

            // 4. Stasis holds it still through the shots it lasts (a shot first: the Time Warp was this round's one power-up).
            yield return Shoot();
            int stasisSlot=Array.IndexOf(slotPowerups,"stasis");var stasis=catalog.Get("stasis");
            Expect(stasisSlot>=0,"setup's Stasis is in a slot");
            yield return ClickWorld(powerupFrames[stasisSlot].transform.position);
            Expect(LevelPopupOpen,"Stasis asks first");
            yield return PointerTestInput.ClickUI(null,ConfirmPopup.ContinueButton.transform,"Stasis Confirm");
            yield return null;
            Expect(LevelFrozen,"Stasis starts");
            float held=spinAngle;
            yield return new WaitForSeconds(1f);
            Expect(spinAngle==held && Mathf.Abs(Mathf.DeltaAngle(cluster.eulerAngles.z,held))<.01f,"Stasis freezes the rotation");
            for(int i=0;i<stasis.activeTurns && LevelFrozen;i++)
            {
                yield return Shoot();
                if(LevelFrozen)Expect(spinAngle==held,"still frozen after shot "+(i+1));
            }
            Expect(!LevelFrozen,"Stasis has ended");
            from=spinAngle;yield return new WaitForSeconds(.6f);
            Expect((spinAngle-from)*Mathf.Sign(rate)>Mathf.Abs(rate)*.4f,"once it ends, the cluster turns again");

            // 5. Orbit speeds it up for a moment: over passedRoundSeconds it eases up to passedRoundSpeedup times its rate and back.
            yield return Shoot();   // a new round for a power-up
            int orbitSlot=Array.IndexOf(slotPowerups,"orbit");
            Expect(orbitSlot>=0,"setup's Orbit is in a slot");
            float burst=rotation.passedRoundSeconds,extra=Mathf.Abs(rate)*burst*(rotation.passedRoundSpeedup-1)*2/Mathf.PI;
            from=spinAngle;float began=Time.time,peak=0;
            yield return ClickWorld(powerupFrames[orbitSlot].transform.position);
            Expect(Orbits==1 && !ready,"clicking the Orbit passes a round");
            while(!ready && !failed){peak=Mathf.Max(peak,spinBoost);yield return null;}
            Expect(!failed,"the level goes on");
            float boosted=(spinAngle-from)*Mathf.Sign(rate),usual=Mathf.Abs(rate)*(Time.time-began);
            Expect(peak>rotation.passedRoundSpeedup*.9f && Mathf.Abs(boosted-usual-extra)<extra*.25f,
                "the Orbit's round turned it "+boosted.ToString("0")+"°: "+extra.ToString("0")+"° more than its usual "+usual.ToString("0")+"° (peak "+peak.ToString("0.0")+"x)");
            Expect(spinBoost==1,"then it settles back");
            from=spinAngle;yield return new WaitForSeconds(1f);
            Expect(Mathf.Abs((spinAngle-from)*Mathf.Sign(rate)-Mathf.Abs(rate))<Mathf.Abs(rate)*.15f,"back at its usual rate");

            // 6. The turn swinging a sphere into an edge loses the level: a lone sphere far out, a few degrees short of a wall.
            while(!ready || projectile || armBusy)yield return null;
            Vector2Int cell=default;float losing=0;bool found=false;
            float Lead(float target)=>target-Mathf.Sign(rate)*2;   // two degrees before it touches
            for(int q=-12;q<=12 && !found;q++)
                for(int r=-12;r<=12 && !found;r++)
                {
                    var candidate=new Vector2Int(q,r);if(candidate==Vector2Int.zero)continue;
                    board.Cells.Clear();board.Cells[candidate]=SphereIds.Fire;
                    for(float a=0;a<360 && !found;a+=1)
                    {
                        float angle=spinAngle+Mathf.Sign(rate)*a;
                        if(!CheckGameOver(true,angle))continue;
                        if(a>=6 && !CheckGameOver(true,Lead(angle))){cell=candidate;losing=angle;found=true;}
                        break;
                    }
                }
            Expect(found,"a cell that is safe now but the turn swings into an edge");
            SetTestBoard("Continuous rotation edge",(cell.x,cell.y,SphereIds.Fire,false));
            spinAngle=Lead(losing);cluster.rotation=Quaternion.Euler(0,0,spinAngle);
            Expect(!failed && !CheckGameOver(true,spinAngle),"safe a moment before");
            float deadline=Time.time+4/Mathf.Abs(rate)+1;
            while(!failed && Time.time<deadline)yield return null;
            Expect(failed,"swung into the edge, the level is lost");
            float stopped=spinAngle;yield return new WaitForSeconds(.3f);
            Expect(spinAngle==stopped,"and the cluster stops turning");
        }
    }

    public sealed class ContinuousRotationSmoke : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod]
        static void Launch(){if(LaunchFlags.Has("-continuousRotationSmoke"))new GameObject("Continuous rotation checks").AddComponent<ContinuousRotationSmoke>();}
        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);yield return null;yield return null;
            var world=TestWorlds.Plain(1,3,"Continuous Rotation");
            world.modifiers.Add("continuous-rotation");WorldModifierRules.Apply(world,WorldCatalog.Current);
            var profile=GameServices.Profile;profile.Active.powerups.Clear();
            foreach(var id in new[]{"time-warp","stasis","orbit"})if(!profile.GrantPowerup(PowerupCatalog.Current.Get(id)))throw new Exception("Continuous Rotation: storage takes a "+id);
            FindAnyObjectByType<SystemView>().OpenPlanet(3);yield return null;yield return null;
            var prep=FindAnyObjectByType<LevelPrepView>();prep.ChooseForTest(SphereIds.Fire,SphereIds.Void,SphereIds.Stone,SphereIds.Water);
            prep.AddPowerup("time-warp");prep.AddPowerup("stasis");prep.AddPowerup("orbit");
            if(!prep.Begin.interactable)throw new Exception("Continuous Rotation: setup cannot begin");
            prep.Begin.onClick.Invoke();yield return null;yield return null;
            var game=FindAnyObjectByType<EcoSpherePrototype>();
            for(float t=0;t<1.5f;t+=Time.deltaTime)yield return null;
            yield return game.CheckContinuousRotation();
            Debug.Log("ECOSPHERE_CONTINUOUS_ROTATION_PASSED: steady turn at its rate with no per-round turn, a real shot lands while it turns, Time Warp spins it 3/4 of a turn backwards, Stasis freezes it through its shots, an Orbit speeds it up for a moment, an edge it swings into loses the level");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }
    }
}
