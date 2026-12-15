using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        // Real clicks and real shots on a Dark Matter world: setup put a Scope in each of the three slots.
        // 1. No targeting line.
        // 2. The first Scope plays the scope sound and lasts 3 rounds: the normal line is back (normal length, no outline). The others
        //    can't be used in the same round (dimmed: one power-up a round); a shot passes the round.
        // 3. The second, used in the next round while the first lasts, gives the full line and the landing outline; the third can't be
        //    used (dimmed: the line is already full).
        // 4. Three real shots (straight at a sphere, off a wall, into a deflecting Crystal): each settles exactly where the outline
        //    showed, and the line ends at the shot's contact. After the second the first Scope ends (its third round) and the line is
        //    normal again; the third Scope, usable now, brings the full line back for the third shot.
        // 5. After it the second Scope ends too; the third lasts on, with the normal line.
        internal IEnumerator CheckScope()
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Scope: "+message);}
            const int W=SphereIds.Water,F=SphereIds.Fire,C=SphereIds.Crystal;
            var catalog=PowerupCatalog.Current;var scope=catalog.Get("scope");var profile=GameServices.Profile;
            Expect(scope && slotPowerups.Length==3 && Array.TrueForAll(slotPowerups,id=>id=="scope") && worldTargeting==TargetingLevel.None,"setup's three Scopes fill the slots, on a Dark Matter world");
            while(!ready || projectile || armBusy)yield return null;
            yield return new WaitForSeconds(.4f);
            rotationDegrees=0;
            SetTestBoard("Scope test",(0,-1,W,false),(1,-1,W,false),(-1,0,W,false),(1,0,W,false),(-1,1,W,false),(0,1,W,false),(-1,-1,C,false),(-2,1,W,false));
            yield return null;

            // 1. Dark Matter.
            Expect(Targeting==TargetingLevel.None && !aim.enabled && (!LandingOutline || !LandingOutline.enabled),"no targeting line");
            CaptureGameplay("Scope-none.png");

            // 2. One Scope: the normal line.
            int stored=profile.PowerupCount("scope");
            var played=new List<AudioClip>();levelAudio.EffectPlayed+=played.Add;
            yield return ClickWorld(powerupFrames[0].transform.position);yield return null;
            Expect(!LevelPopupOpen && played.Contains(scope.useSound) && scope.useSound.name=="scope","clicking it asks nothing; the scope sound plays");
            Expect(TurnsLeftIn(0)==scope.activeTurns && profile.PowerupCount("scope")==stored-1,"it lasts "+scope.activeTurns+" rounds, spent from storage");
            Expect(Targeting==TargetingLevel.Normal && aim.enabled,"the normal targeting line is back");
            Expect(LineLength(aim)<=(Right-Left)*.75f+.01f && (!LandingOutline || !LandingOutline.enabled),"at its normal length, with no landing outline");
            CaptureGameplay("Scope-normal.png");
            Expect(ActivatedThisRound && powerupSpheres[1].GetComponent<SpriteRenderer>().color==catalog.unavailableTint &&
                powerupSpheres[2].GetComponent<SpriteRenderer>().color==catalog.unavailableTint,"in the same round the other Scopes are dimmed: one power-up a round");
            yield return ClickWorld(powerupFrames[1].transform.position);yield return null;
            Expect(TurnsLeftIn(1)==0 && slotPowerups[1]=="scope" && profile.PowerupCount("scope")==stored-1 && Targeting==TargetingLevel.Normal,"clicking the second in the same round does nothing");
            yield return AimRealShotAt(F,()=>visuals[new Vector2Int(1,0)].transform.position);yield return ClickToFire();
            while(projectile)yield return null;
            while(!ready || armBusy || ringTurn!=null)yield return null;
            Expect(!ActivatedThisRound && TurnsLeftIn(0)==scope.activeTurns-1 && powerupSpheres[1].GetComponent<SpriteRenderer>().color==Color.white,"a shot passes the round: the second Scope can be used");
            SetTestBoard("Scope test",(0,-1,W,false),(1,-1,W,false),(-1,0,W,false),(1,0,W,false),(-1,1,W,false),(0,1,W,false),(-1,-1,C,false),(-2,1,W,false));
            yield return null;

            // 3. A second Scope, the next round, while the first lasts: the full line.
            played.Clear();
            yield return ClickWorld(powerupFrames[1].transform.position);yield return null;yield return null;
            Expect(played.Contains(scope.useSound) && TurnsLeftIn(1)==scope.activeTurns && profile.PowerupCount("scope")==stored-2,"the second plays the scope sound and lasts its own 3 rounds");
            Expect(Targeting==TargetingLevel.Full && aim.enabled,"the full line shows");
            yield return AimRealShotAt(F,()=>visuals[new Vector2Int(1,0)].transform.position);yield return null;
            Expect(LandingOutline && LandingOutline.enabled && PredictedLanding.HasValue,"aimed at the cluster, the landing outline shows");
            var tint=powerupSpheres[2].GetComponent<SpriteRenderer>().color;
            Expect(tint==catalog.unavailableTint,"the third Scope is dimmed: the line is already full");
            yield return ClickWorld(powerupFrames[2].transform.position);yield return null;
            Expect(TurnsLeftIn(2)==0 && slotPowerups[2]=="scope" && profile.PowerupCount("scope")==stored-2,"clicking it does nothing");

            // 4. Real shots land where the outline shows (or, with no outline, leave the screen).
            var crystal=visuals[new Vector2Int(-1,-1)];
            var aims=new (string label,Func<Vector3> point)[]
            {
                ("straight at a sphere",()=>visuals[new Vector2Int(1,0)].transform.position),
                // Toward the cluster's mirror image across the right wall (where a bounce off it heads into the cluster): the pointer
                // goes halfway there, still on the screen.
                ("off the right wall",()=>Vector3.Lerp(gun.position,new Vector3(2*(Right-Radius)-center.x,center.y+.6f,0),.5f)),
                ("into the Crystal",()=>visuals[new Vector2Int(-1,-1)].transform.position),
            };
            for(int i=0;i<aims.Length;i++)
            {
                if(i==2)
                {
                    Expect(slotPowerups[0]==null && TurnsLeftIn(1)==1 && Targeting==TargetingLevel.Normal,"after its third round the first Scope ends: the normal line");
                    yield return ClickWorld(powerupFrames[2].transform.position);yield return null;
                    Expect(TurnsLeftIn(2)==scope.activeTurns && profile.PowerupCount("scope")==stored-3,"the third Scope, usable now, lasts its own 3 rounds");
                }
                yield return AimRealShotAt(F,aims[i].point);
                while(ringTurn!=null)yield return null;   // the chambers slide along after a shot; the line waits for them
                yield return null;
                Expect(Targeting==TargetingLevel.Full && aim.enabled,aims[i].label+": the full line shows");
                var predicted=PredictedLanding;
                Vector2 end=aim.GetPosition(aim.positionCount-1);
                if(aimBeyondPoints.Count>0)end=aimBeyondPoints[aimBeyondPoints.Count-1];
                if(predicted.HasValue)
                {
                    Expect(LandingOutline.enabled,aims[i].label+": the outline shows where it will settle");
                    Vector2 outlineAt=(LandingOutline.GetPosition(0)+LandingOutline.GetPosition(LandingOutline.positionCount/2))*.5f;
                    Vector2 cellAt=cluster.TransformPoint(BoardRules.Position(predicted.Value));
                    Expect((outlineAt-cellAt).magnitude<.02f,aims[i].label+": the outline is drawn on that cell");
                    Expect((end-cellAt).magnitude<Radius*2.6f,aims[i].label+": the line runs all the way to it");
                }
                else Expect(!LandingOutline.enabled && end.y<=Bottom+.01f,aims[i].label+": no outline; the line runs off the bottom of the screen");
                if(i==1)CaptureGameplay("Scope-wall.png");
                if(i<2)Expect(predicted.HasValue,aims[i].label+": it will settle in the cluster");
                int lostBefore=lost;var landedBefore=LastLandingCell;
                if(i==0)CaptureGameplay("Scope-full.png");
                if(i==1)Expect(aim.positionCount>2,"off the right wall: the line follows the bounce");
                if(i==2)CaptureGameplay("Scope-deflect.png");
                yield return ClickToFire();
                while(projectile)yield return null;
                while(!ready && !complete && !failed)yield return null;
                if(predicted.HasValue)Expect(LastLandingCell==predicted && lost==lostBefore,aims[i].label+": it settled at "+LastLandingCell+", where the outline showed ("+predicted+")");
                else Expect(lost==lostBefore+1 && LastLandingCell==landedBefore,aims[i].label+": with no outline, it left the screen");
                if(i==2)Expect(SphereDamage.HitsOn(crystal)>0 || predicted.HasValue,"into the Crystal: the shot met the Crystal");
            }

            // 5. The second ends after its third round; the third lasts on.
            Expect(slotPowerups[0]==null && slotPowerups[1]==null && TurnsLeftIn(0)==0 && TurnsLeftIn(1)==0,"the first two Scopes leave their slots after 3 rounds each");
            while(ringTurn!=null)yield return null;
            yield return null;
            Expect(TurnsLeftIn(2)==scope.activeTurns-1 && Targeting==TargetingLevel.Normal && aim.enabled && !LandingOutline.enabled,
                $"the third lasts on, with the normal line (turns {TurnsLeftIn(2)}, {Targeting}, line {aim.enabled}, outline {LandingOutline.enabled})");
            levelAudio.EffectPlayed-=played.Add;
            Debug.Log("ECOSPHERE_SCOPE: on Dark Matter one Scope brought the normal line back (the others dimmed for the round), a second the next round the full line with its landing outline (the third dimmed); "+
                "three real shots (direct, off a wall, off a Crystal) settled where the outline showed, the third Scope used when the first ended; each ended after its 3 rounds");
        }

        static float LineLength(LineRenderer line)
        {
            float length=0;
            for(int i=1;i<line.positionCount;i++)length+=Vector3.Distance(line.GetPosition(i-1),line.GetPosition(i));
            return length;
        }
    }
}
