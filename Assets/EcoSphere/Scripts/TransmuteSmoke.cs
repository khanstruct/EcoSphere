using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        // Real clicks and real shots, on a world with smog and an alien infestation: setup put Transmute in the first slot. A small
        // Water cluster with a Crystal on its lower left. Transmute lasts one shot, so each melt below clicks a fresh one (put back
        // in the slot from storage after the first).
        // 1. Clicking Transmute (no prompt) lasts 1 round, spent from storage; the loaded sphere wears the ring upright, centred on
        //    it and sized to fit around it, drawn with its channel gradient, which turns.
        // 2. A Fire shot at the cluster settles where the full targeting line says, but stays nowhere: to the transmute sound it melts
        //    into every sphere it touches, each turning to Fire, and nothing matches (the board keeps its count). The Water it is
        //    aimed at is infested and smogged (real alien and smog art): it changes under its alien and smog, which stay. Then
        //    Transmute has ended: its slot is empty and the next loaded sphere has no ring.
        // 3. Two Fires below the core: a Fire shot touching them still melts and never matches; they stay Fire.
        // 4. A melt into a Laser sphere on the board, which becomes Fire. Then, without Transmute, a Fire shot settles as usual.
        internal IEnumerator CheckTransmute()
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Transmute: "+message);}
            const int W=SphereIds.Water,F=SphereIds.Fire,C=SphereIds.Crystal;
            var transmute=PowerupCatalog.Current.Get("transmute");var profile=GameServices.Profile;
            Expect(transmute && slotPowerups[0]=="transmute","setup's Transmute is in the first slot");
            var water=new Vector2Int(0,-1);
            IEnumerator Reset(int aimedAt=W,bool hazards=false)
            {
                while(!ready || projectile || armBusy || ringTurn!=null || Melting)yield return null;
                rotationDegrees=0;yield return null;
                SetTestBoard("Transmute test",(0,-1,aimedAt,hazards),(1,-1,W,false),(-1,0,W,false),(1,0,W,false),(-1,1,W,false),(0,1,W,false),(-1,-1,C,false),(-2,1,W,false));
                if(hazards)
                {
                    Expect(infestation && smog,"the world has aliens and smog");
                    CreateAlien(water);board.Smogged.Add(water);CoverWithSmog(water,false);
                }
                yield return null;
            }
            // A fresh Transmute in the first slot (from storage), clicked.
            IEnumerator Activate()
            {
                if(slotPowerups[0]!="transmute"){Expect(profile.GrantPowerup(transmute),"storage takes another Transmute");AssignPowerups(new[]{"transmute"});}
                int held=profile.PowerupCount("transmute");
                yield return ClickWorld(powerupFrames[0].transform.position);yield return null;
                Expect(!LevelPopupOpen && TurnsLeftIn(0)==transmute.activeTurns && profile.PowerupCount("transmute")==held-1,"clicking Transmute asks nothing; it lasts "+transmute.activeTurns+" round, spent from storage");
            }
            Vector3 At(Vector2Int cell)=>cluster.TransformPoint(BoardRules.Position(cell));
            // An aim whose first contact is the sphere in `cell`: the middle of the run of such aims across its row.
            Vector3 AimFirstMeeting(Vector2Int cell)
            {
                Vector3 centre=At(cell);int bestStart=0,bestLength=0,runStart=0,runLength=0;const int Steps=200;const float Span=1.5f;
                for(int i=0;i<=Steps;i++)
                {
                    AimAt(centre+Vector3.right*(-Span+2*Span*i/Steps));
                    collisionSnapshot.Refresh(board.Cells.Keys,cluster.localToWorldMatrix,CoreCenter);
                    var contact=ProjectileSimulation.Sweep(loaded.transform.position,direction,40,PlayBounds,collisionSnapshot.Centers,ShotReach);
                    bool meets=contact.Kind==ShotContactKind.Sphere && collisionSnapshot.CellAt(contact.SphereIndex)==cell;
                    if(meets){if(runLength==0)runStart=i;runLength++;if(runLength>bestLength){bestLength=runLength;bestStart=runStart;}}else runLength=0;
                }
                Expect(bestLength>0,"some straight aim meets "+cell+" first");
                return centre+Vector3.right*(-Span+2*Span*(bestStart+bestLength/2)/(float)Steps);
            }
            // Where the full targeting line says the loaded shot settles.
            Vector2Int Predicted()
            {
                collisionSnapshot.Refresh(board.Cells.Keys,cluster.localToWorldMatrix,CoreCenter);
                TraceFullAim(loaded.transform.position,direction);
                Expect(PredictedLanding.HasValue,"the full targeting line sees the shot settle");
                return PredictedLanding.Value;
            }
            var played=new List<AudioClip>();levelAudio.EffectPlayed+=played.Add;

            // 1. Transmute.
            yield return Reset();
            Expect(transmute.activeTurns==1,"Transmute lasts one shot");
            yield return Activate();
            Vector3 intoWater=AimFirstMeeting(water);
            yield return AimRealShotAt(F,()=>intoWater);yield return null;
            var ring=ShotOverlayOn(loaded,transmute);
            Expect(ring && ring.sprite==transmute.shotOverlay && ring.sharedMaterial==transmute.shotOverlayMaterial && ring.sharedMaterial.shader.name=="EcoSphere/Channel Gradient","the loaded sphere wears the ring, drawn with its channel gradient");
            Expect(Vector2.Distance(ring.transform.position,loaded.transform.position)<.01f && Quaternion.Angle(ring.transform.rotation,Quaternion.identity)<.5f,"centred on it and upright");
            float ringWidth=ring.sprite.bounds.size.x*ring.transform.lossyScale.x,sphereDiameter=loaded.transform.lossyScale.x*Radius*2;
            Expect(Mathf.Abs(ringWidth/sphereDiameter-transmute.shotOverlayDiameters)<.05f,"sized to fit around it ("+(ringWidth/sphereDiameter).ToString("0.00")+" diameters)");
            CaptureGameplay("Transmute-loaded.png");
            yield return new WaitForSeconds(.4f);
            CaptureGameplay("Transmute-loaded-later.png");   // the gradient has turned

            // 2. The melt.
            IEnumerator MeltInto(string label,bool capture)
            {
                var landing=Predicted();
                var touched=new List<Vector2Int>();var changing=new List<Vector2Int>();
                foreach(var offset in BoardRules.Directions)if(MeltsInto(landing+offset)){touched.Add(landing+offset);if(board.Cells[landing+offset]!=F)changing.Add(landing+offset);}
                Expect(touched.Contains(water),label+": the shot will touch "+water);
                var infested=new HashSet<Vector2Int>(board.Infested);var smogged=new HashSet<Vector2Int>(board.Smogged);
                int cells=board.Cells.Count,melts=Melts,matched=matchedCount,lostBefore=lost;played.Clear();
                yield return ClickToFire();
                yield return null;
                if(capture && projectile && ShotOverlayOn(projectile,transmute))
                {
                    Expect(Quaternion.Angle(ShotOverlayOn(projectile,transmute).transform.rotation,Quaternion.identity)<.5f,"in flight the ring rides on the shot, upright");
                    for(int i=0;i<3 && projectile;i++)yield return null;
                    if(projectile)CaptureGameplay("Transmute-flight.png");
                }
                while(projectile)yield return null;
                Expect(Melting && LastLandingCell==landing,label+": the shot settled where the full line said ("+landing+"), and melts");
                Expect(played.Contains(transmute.transmuteSound) && transmute.transmuteSound.name=="transmute",label+": to the transmute sound");
                if(capture)for(int frame=1;frame<=3;frame++){yield return new WaitForSeconds(transmute.meltSeconds*.22f);if(Melting)CaptureGameplay("Transmute-melting-"+frame+".png");}
                while(Melting)yield return null;
                while(!ready)yield return null;
                Expect(Melts==melts+1 && !board.Cells.ContainsKey(landing) && !visuals.ContainsKey(landing),label+": the shot stays nowhere");
                Expect(slotPowerups[0]==null && !LastingWith(p=>p.TransmutesTarget),label+": Transmute has ended with its shot");
                foreach(var cell in touched)Expect(board.Cells[cell]==F && visuals[cell] && (!changing.Contains(cell) || visuals[cell].name.StartsWith(Definition(F).displayName)) &&
                    Mathf.Approximately(visuals[cell].transform.localScale.x,1),label+": "+cell+" it touched is Fire now");
                Expect(new HashSet<Vector2Int>(LastTransmuted).SetEquals(changing),label+": it changed exactly the spheres it touched that weren't Fire ("+changing.Count+")");
                Expect(infested.IsSubsetOf(board.Infested) && smogged.IsSubsetOf(board.Smogged),label+": aliens and smog stay where they were");
                foreach(var cell in changing)
                {
                    if(infested.Contains(cell))Expect(aliens.TryGetValue(cell,out var alien) && alien && alien.transform.parent==visuals[cell].transform,label+": "+cell+"'s alien rides on its new sphere");
                    if(smogged.Contains(cell) && smog)Expect(smogCovers.TryGetValue(cell,out var cover) && cover && cover.transform.parent==visuals[cell].transform,label+": "+cell+"'s smog covers its new sphere");
                }
                Expect(board.Cells.Count==cells && lastMatch==0 && matchedCount==matched && lost==lostBefore,label+": nothing matched; the board keeps its "+cells+" spheres");
                foreach(var part in FindObjectsByType<Transform>(FindObjectsSortMode.None))Expect(!part.name.StartsWith("Melting"),label+": the melting shot is gone");
            }
            // 2. The melt, into an infested, smogged Water (Transmute already clicked in step 1).
            yield return Reset(W,true);
            Expect(board.Infested.Contains(water) && board.Smogged.Contains(water),"the aimed-at Water is infested and smogged");
            yield return AimRealShotAt(F,()=>intoWater);
            yield return MeltInto("the first melt",true);
            Expect(board.Cells[water]==F && board.Infested.Contains(water) && board.Smogged.Contains(water),"the infested, smogged Water is Fire under its alien and smog");
            CaptureGameplay("Transmute-after.png");
            yield return AimRealShotAt(F,()=>intoWater);yield return null;
            Expect(!ShotOverlayOn(loaded),"after its shot the loaded sphere has no ring");

            // 3. Touching Fire: still a melt, never a match.
            yield return Reset();
            SetTestBoard("Transmute into Fire",(0,-1,F,false),(1,-1,F,false),(-1,1,W,false),(0,1,W,false),(-1,0,W,false));yield return null;
            yield return Activate();
            yield return AimRealShotAt(F,()=>intoWater);
            yield return MeltInto("the melt beside Fire",false);
            Expect(board.Cells[water]==F && board.Cells[new Vector2Int(1,-1)]==F,"the Fires stay, unmatched");

            // 4. Its third round, into a Laser sphere on the board; then it ends.
            yield return Reset(LaserType);
            Expect(Definition(board.Cells[water]).role!=SphereRole.Core && !Definition(LaserType).AmmoEligible,"a Laser sphere on the board (power-up ammo)");
            yield return Activate();
            yield return AimRealShotAt(F,()=>intoWater);
            yield return MeltInto("the third round's melt",false);
            Expect(board.Cells[water]==F && !visuals[water].GetComponentInChildren<LaserSphere>(),"the Laser sphere became a plain Fire");
            int meltsBefore;
            yield return Reset();
            yield return AimRealShotAt(F,()=>intoWater);yield return null;
            Expect(!ShotOverlayOn(loaded),"the loaded sphere has no ring");
            var normal=Predicted();int before=board.Cells.Count;meltsBefore=Melts;
            yield return ClickToFire();
            while(projectile)yield return null;
            while(!ready)yield return null;
            Expect(Melts==meltsBefore && board.Cells.TryGetValue(normal,out int stayed) && stayed==F && board.Cells.Count==before+1,"a Fire shot settles on the cluster as usual");
            levelAudio.EffectPlayed-=played.Add;
            Debug.Log("ECOSPHERE_TRANSMUTE: Transmute (one shot, no prompt) put its turning gradient ring on the loaded sphere; a Fire shot settled where the full line said and melted "+
                "into the spheres it touched, turning them to Fire with no match, an infested, smogged Water changing under its alien and smog (both carried over), then Transmute ended; "+
                "beside Fire it still melted unmatched; a Laser sphere on the board became Fire; without it a shot settled as usual");
        }
    }
}
