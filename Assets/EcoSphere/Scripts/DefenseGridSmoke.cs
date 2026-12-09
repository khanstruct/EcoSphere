using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        // A Defense Grid level (with an Eclipse): the drone patrols between the cannon and the cluster, pausing 0.1-2 s between
        // moves of random length, speed and direction to its move sound, and spins several turns in under a second back to
        // upright. A real shot at it bounces off to its hit sound and nudges it away from the impact; the aim guide bounces off
        // it, it stops a laser beam, and in the Eclipse's darkness its eye glows red where it is.
        internal IEnumerator CheckDefenseGrid()
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Defense Grid: "+message);}
            Expect(defenseGrid && drones.Count==defenseGrid.drones && eclipse && droneGlows.Count==drones.Count,"the level carries Defense Grid (and Eclipse) with its drone and eye glow");
            var drone=drones[0];var picture=drone.GetComponent<SpriteRenderer>();
            Expect(picture.sprite==defenseGrid.droneSprite && Mathf.Abs(picture.bounds.size.x-defenseGrid.Width)<.01f,"the drone shows the defense-drone art at its width");
            while(!ready || armBusy)yield return null;
            int moveSounds=0,hitSounds=0,spinSounds=0;
            void Count(AudioClip clip){if(clip==defenseGrid.moveSound)moveSounds++;if(clip==defenseGrid.hitSound)hitSounds++;if(clip==defenseGrid.spinSound)spinSounds++;}
            levelAudio.EffectPlayed+=Count;

            // 1. Patrol: random moves and pauses, always inside the area between the cannon and the cluster.
            float cannonTop=gun.position.y+Radius*2;int moves=drone.Moves;
            var pauses=new List<float>();var speeds=new HashSet<float>();var headings=new List<Vector2>();
            Vector2 last=drone.Position;bool wasMoving=drone.Moving;float paused=0;
            for(float t=0;t<9 || drone.Moves-moves<4;t+=Time.deltaTime)
            {
                Expect(t<20,"the drone keeps moving");
                yield return null;
                var area=DroneArea();Vector2 p=drone.Position;
                Expect(p.x>=area.xMin-.01f && p.x<=area.xMax+.01f && p.y>=area.yMin-.01f && p.y<=area.yMax+.01f,"the drone stays inside its patrol area");
                Expect(p.y>cannonTop && p.y+defenseGrid.Width*.25f<LowestSphereY(),"the drone stays between the cannon and the cluster");
                if(drone.Moving){if(!wasMoving){speeds.Add(drone.LastSpeed);if(paused>0)pauses.Add(paused);paused=0;}if((p-last).sqrMagnitude>1e-6f)headings.Add((p-last).normalized);}
                else paused+=Time.deltaTime;
                wasMoving=drone.Moving;last=p;
            }
            Expect(drone.Moves-moves>=4 && moveSounds==drone.Moves-moves,"several moves, each to the move sound");
            foreach(float pause in pauses)Expect(pause>=defenseGrid.pauseSeconds.x-.05f && pause<=Mathf.Max(defenseGrid.pauseSeconds.y,defenseGrid.spinSeconds.y)+.1f,$"pauses last 0.1-2 seconds ({pause:0.00}s)");
            Expect(speeds.Count>=3,"each move picks its own speed");
            bool turned=false;foreach(var h in headings)if(Vector2.Dot(h,headings[0])<.5f)turned=true;
            Expect(turned,"moves head in different directions");
            CaptureGameplay("Defense-grid.png");

            // 2. A spin: several full turns in under a second, back to upright.
            drone.Held=true;while(drone.Spinning)yield return null;
            int spinsHeard=spinSounds;drone.SpinNow();float most=0,spin=0;
            while(drone.Spinning){spin+=Time.deltaTime;most=Mathf.Max(most,Mathf.Abs(drone.SpinAngle));yield return null;}
            Expect(most>=720-1 && spin<1,$"a spin makes several turns in under a second ({most/360:0.0} turns in {spin:0.00}s)");
            Expect(Quaternion.Angle(drone.transform.rotation,Quaternion.identity)<.01f,"the drone ends a spin upright");
            Expect(spinSounds==spinsHeard+1,"the spin plays the spin sound");

            // 3. A real shot straight at the held drone bounces off to the hit sound and nudges it away from the impact; the aim
            // guide bounced off it first.
            drone.transform.position=new Vector3(0,defenseGrid.lowestY+.8f,drone.transform.position.z);
            Vector2 before=drone.Position;int lostBefore=lost,cells=board.Cells.Count,hits=DroneHits;
            yield return AimRealShotAt(SphereIds.Stone,()=>drone.Position);
            yield return null;
            float body=defenseGrid.hitCircles[0].radius*defenseGrid.Width+Radius;
            Expect(aim.enabled && aimPoints.Count>=3 && Mathf.Abs(Vector2.Distance(aimPoints[1],before)-body)<.05f,"the aim guide bounces off the drone");
            yield return ClickToFire();
            while(projectile)yield return null;
            while(!ready)yield return null;
            Vector2 after=drone.Position;
            Expect(DroneHits==hits+1 && hitSounds==1,"the shot hits the drone once, to the hit sound");
            Expect(Mathf.Abs(after.y-before.y-defenseGrid.nudgeDistance)<.02f && Mathf.Abs(after.x-before.x)<.02f,$"the hit nudges the drone a short way away from the impact ({after-before})");
            Expect(lost==lostBefore+1 && board.Cells.Count==cells && drones.Count==1 && drone,"the shot bounces back down and is lost; the drone can't be destroyed");

            // 4. It stops a laser beam.
            float beam=LaserDistance(after+Vector2.up*2,Vector2.down);
            Expect(Mathf.Abs(beam-(2-defenseGrid.hitCircles[0].radius*defenseGrid.Width))<.01f,"a laser beam stops at the drone");

            // 5. The Eclipse darkens this turn; the eye glows red where the drone is, above the darkness.
            Expect(EclipseBlind,"the second shot is the Eclipse's blind one");
            while(EclipseDarkness<1)yield return null;
            yield return null;
            var glow=droneGlows[0];
            Expect(glow.enabled && glow.color.a>.6f && glow.color.r>.9f && glow.color.g<.3f,"the drone's eye glows red in the dark");
            Expect(Vector2.Distance(glow.transform.position,drone.Position)<.001f && glow.transform.position.z<EclipseShadeDepth && drone.transform.position.z>EclipseShadeDepth,
                "the glow sits on the eye in front of the darkness, which hides the drone itself");
            CaptureGameplay("Defense-grid-eclipse.png");

            // 6. Released, it carries on patrolling.
            drone.Held=false;moves=drone.Moves;
            for(float t=0;t<3 && drone.Moves==moves;t+=Time.deltaTime)yield return null;
            Expect(drone.Moves>moves,"after the hit the drone carries on");

            // 7. A Plasma Beam fired straight at the held drone passes on through: the drone is knocked well aside out of its path, to the hit
            //    sound, spinning silently (fewer turns than a patrol spin) as it slides, and ends upright.
            drone.Held=true;while(drone.Spinning)yield return null;
            yield return new WaitForSeconds(defenseGrid.nudgeSeconds);
            drone.transform.position=new Vector3(0,defenseGrid.lowestY+.8f,drone.transform.position.z);
            Vector2 inPath=drone.Position;int heard=hitSounds,spinsBefore=spinSounds,knocks=drone.Knocks;hits=DroneHits;
            yield return AimRealShotAt(SphereIds.PlasmaBeam,()=>drone.Position);
            yield return null;
            Expect(aim.positionCount==2 && Vector2.Distance(aimPoints[1],aimPoints[0])>Vector2.Distance(aimPoints[0],inPath)+drone.BodyRadius,"the beam's aim guide runs on through the drone");
            yield return ClickToFire();
            Vector2 start=LastBeamStart,heading=(LastBeamEnd-LastBeamStart).normalized;
            Expect(DroneHits==hits+1 && hitSounds==heard+1,"the beam hits the drone once, to the hit sound");
            Expect(Vector2.Distance(LastBeamStart,LastBeamEnd)>Vector2.Distance(LastBeamStart,inPath)+drone.BodyRadius,"the drone doesn't stop the beam");
            Expect(drone.Knocks==knocks+1 && drone.KnockSpinning && defenseGrid.knockTurns<defenseGrid.spinTurns.x,"it spins as it is knocked aside, fewer turns than a patrol spin");
            float knockTurned=0;
            for(float t=0;t<defenseGrid.knockSeconds*.5f;t+=Time.deltaTime){yield return null;knockTurned=Mathf.Max(knockTurned,Mathf.Abs(drone.SpinAngle));}
            CaptureGameplay("Defense-grid-plasma-knock.png");
            yield return new WaitForSeconds(defenseGrid.knockSeconds*.5f+.1f);
            Expect(knockTurned>90 && !drone.Spinning && Mathf.Approximately(drone.SpinAngle,0) && spinSounds==spinsBefore,"the spin is silent and ends upright (turned "+knockTurned.ToString("0")+"°)");
            float clear=Mathf.Abs(heading.x*(drone.Position-start).y-heading.y*(drone.Position-start).x);
            float halfBeam=Definition(SphereIds.PlasmaBeam).beamWidth*Radius,knocked=Vector2.Distance(inPath,drone.Position);
            Expect(clear>=drone.BodyRadius+halfBeam+defenseGrid.knockExtra*Radius*2-.01f,"the drone is knocked well to the side of the beam's path ("+clear.ToString("0.00")+" from it, moved "+knocked.ToString("0.00")+")");
            CaptureGameplay("Defense-grid-plasma.png");
            while(!ready && !complete && !failed)yield return null;
            drone.Held=false;
            levelAudio.EffectPlayed-=Count;
            Debug.Log($"ECOSPHERE_DEFENSE: {drone.Moves} moves at {speeds.Count} speeds, a {most/360:0} turn spin in {spin:0.00}s, nudged {(after-before).magnitude:0.00} by a hit; the eye glows in the Eclipse");
        }
        float LowestSphereY(){float lowest=CoreCenter.HasValue ? CoreCenter.Value.y-Radius : float.PositiveInfinity;foreach(var cell in board.Cells.Keys)lowest=Mathf.Min(lowest,cluster.TransformPoint(BoardRules.Position(cell)).y-Radius);return lowest;}
    }

    public sealed class DefenseGridSmoke : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod]
        static void Launch(){if(LaunchFlags.Has("-defenseSmoke"))new GameObject("Defense Grid checks").AddComponent<DefenseGridSmoke>();}
        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);yield return null;yield return null;
            var record=WorldLevels.Get(1,3);record.modifiers.Clear();record.modifiers.AddRange(new[]{"defense-grid","eclipse"});   // as a world that rolled both
            WorldModifierRules.Apply(record,WorldCatalog.Current);
            FindAnyObjectByType<SystemView>().OpenPlanet(3);yield return null;yield return null;
            if(!GameObject.Find("defense-grid"))throw new Exception("Defense Grid: setup must list the Defense Grid modifier");
            var prep=FindAnyObjectByType<LevelPrepView>();prep.ChooseForTest(SphereIds.Fire,SphereIds.Void,SphereIds.Ice,SphereIds.Water);
            if(!prep.Begin.interactable)throw new Exception("Defense Grid: setup cannot begin");
            prep.Begin.onClick.Invoke();yield return null;yield return null;
            var game=FindAnyObjectByType<EcoSpherePrototype>();
            for(float t=0;t<1.5f;t+=Time.deltaTime)yield return null;
            yield return game.CheckDefenseGrid();
            Debug.Log("ECOSPHERE_DEFENSE_PASSED: Robot + Robot unlocks Defense Grid levels: a patrolling, spinning, indestructible drone that shots bounce off");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }
    }
}
