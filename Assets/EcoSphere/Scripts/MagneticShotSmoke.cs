using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        // Real clicks and a real shot: setup put the Magnetic Shot in the first slot. A Water cluster with two Fires on its right.
        // 1. Before it: the full targeting line's landing for a Fire shot along a sweep of aims (no field: nothing pulls it).
        // 2. Clicking it asks nothing and lasts one shot, spent from storage: the Fires now pull a Fire shot (one field source
        //    each); pale dots keep appearing around the loaded sphere and are drawn into it; the power-up hum loops.
        // 3. Along an aim whose landing the pull moves onto the Fires, a real shot bends in flight without bouncing (the dots
        //    riding on it) and settles where the targeting line now says, beside a Fire, not where it would have gone.
        // 4. Then it has ended: no dots on the next loaded sphere, the hum stopped, and nothing pulls a Fire shot.
        internal IEnumerator CheckMagneticShot()
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Magnetic Shot: "+message);}
            const int W=SphereIds.Water,F=SphereIds.Fire;
            var magnetic=PowerupCatalog.Current.Get("magnetic-shot");var profile=GameServices.Profile;
            Expect(magnetic && slotPowerups[0]=="magnetic-shot","setup's Magnetic Shot is in the first slot");
            while(!ready || projectile || armBusy || ringTurn!=null)yield return null;
            rotationDegrees=0;yield return null;
            var fires=new[]{new Vector2Int(2,-1),new Vector2Int(2,0)};
            SetTestBoard("Magnetic test",(0,-1,W,false),(1,-1,W,false),(-1,0,W,false),(1,0,W,false),(-1,1,W,false),(0,1,W,false),(-1,-1,W,false),(fires[0].x,fires[0].y,F,false),(fires[1].x,fires[1].y,F,false));
            yield return null;
            bool TouchesFire(Vector2Int cell){foreach(var fire in fires)foreach(var offset in BoardRules.Directions)if(fire+offset==cell)return true;return false;}
            const int Steps=240;const float Span=3.5f;
            Vector3 Aim(int i)=>cluster.TransformPoint(Vector3.zero)+Vector3.right*(-Span+2*Span*i/Steps);
            Vector2Int?[] Sweep()
            {
                var landings=new Vector2Int?[Steps+1];
                collisionSnapshot.Refresh(board.Cells.Keys,cluster.localToWorldMatrix,CoreCenter);
                for(int i=0;i<=Steps;i++){AimAt(Aim(i));TraceFullAim(loaded.transform.position,direction);landings[i]=PredictedLanding;}
                return landings;
            }

            // 1. Without it.
            yield return AimRealShotAt(F,()=>Aim(Steps/2));yield return null;
            Expect(FieldFor(F).IsEmpty,"before it nothing pulls a Fire shot");
            var plain=Sweep();

            // 2. The Magnetic Shot.
            int held=profile.PowerupCount("magnetic-shot");
            yield return ClickWorld(powerupFrames[0].transform.position);yield return null;
            Expect(!LevelPopupOpen && TurnsLeftIn(0)==1 && profile.PowerupCount("magnetic-shot")==held-1,"clicking it asks nothing; it lasts one shot, spent from storage");
            int waters=0;foreach(var cell in board.Cells.Values)if(cell==W)waters++;
            Expect(FieldFor(F).Count==fires.Length && FieldFor(W).Count==waters,"each Fire pulls a Fire shot ("+FieldFor(F).Count+"), each Water a Water shot ("+FieldFor(W).Count+" of "+waters+")");
            yield return new WaitForSeconds(.5f);
            var dots=MotesOn(loaded);
            Expect(dots && dots.transform.parent==loaded.transform && dots.Count>=3,"pale dots gather around the loaded sphere ("+(dots ? dots.Count : 0)+")");
            float nearest=1,farthest=0;foreach(var progress in dots.Progress){nearest=Mathf.Min(nearest,progress);farthest=Mathf.Max(farthest,progress);}
            Expect(farthest-nearest>.2f,"the dots are at different stages of being drawn in");
            Expect(levelAudio.Looping==magnetic.activeLoop && magnetic.activeLoop.name=="powerup-hum","the power-up hum loops");
            CaptureGameplay("Magnetic-loaded.png");

            // 3. The pulled shot.
            var pulled=Sweep();int chosen=-1;
            for(int i=0;i<=Steps;i++)
                if(pulled[i].HasValue && plain[i].HasValue && pulled[i]!=plain[i] && TouchesFire(pulled[i].Value) && !TouchesFire(plain[i].Value) && (chosen<0 || Mathf.Abs(i-Steps/2)<Mathf.Abs(chosen-Steps/2)))chosen=i;
            Expect(chosen>=0,"some aim the pull moves onto the Fires");
            var expected=pulled[chosen].Value;
            yield return AimRealShotAt(F,()=>Aim(chosen));yield return null;
            Expect(MotesOn(loaded),"the reloaded sphere gathers dots too");
            yield return ClickToFire();yield return null;
            Expect(projectile && MotesOn(projectile),"the dots ride on the shot");
            Vector2 launched=projectileDirection;float turned=0;
            while(projectile){turned=Mathf.Max(turned,Vector2.Angle(launched,projectileDirection));yield return null;}
            Expect(shotRicochets==0 && turned>1,"the shot bent in flight ("+turned.ToString("0.0")+" degrees) without bouncing");
            Expect(LastLandingCell==expected && TouchesFire(expected),"it settled beside a Fire at "+expected+", where the targeting line said, not "+plain[chosen]);
            CaptureGameplay("Magnetic-after.png");

            // 4. Ended.
            while(!ready)yield return null;
            yield return AimRealShotAt(F,()=>Aim(Steps/2));yield return null;
            Expect(slotPowerups[0]==null && !LastingWith(p=>p.PullsToOwnType),"it has ended with its shot");
            Expect(!MotesOn(loaded) && levelAudio.Looping!=magnetic.activeLoop,"no dots on the next loaded sphere; the hum has stopped");
            Expect(FieldFor(F).IsEmpty,"nothing pulls a Fire shot again");
            Debug.Log("ECOSPHERE_MAGNETIC: the Magnetic Shot (one shot, no prompt) drew pale dots into the loaded sphere and looped the power-up hum; each Fire pulled the Fire shot, "+
                "which bent "+turned.ToString("0.0")+" degrees in flight and settled beside a Fire at "+expected+" (not "+plain[chosen]+"), as the targeting line said; then it ended");
        }
    }
}
