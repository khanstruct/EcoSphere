using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        // Real clicks and real shots: setup put a Needle Shot in the first slot and a Mirror Shot in the second. The cluster is full to its second ring but for one
        // cell at the bottom (the notch). Tracing the cluster at both sizes picks an aim where a full-size shot catches the notch's rim
        // and a half-size one reaches into it; then both are fired for real along it.
        // 1. A full-size shot fires to the cannon's sound and settles outside the notch.
        // 2. Clicking the Needle Shot (no prompt) lasts 3 rounds; the loaded sphere shrinks to half size in the cannon, wearing the
        //    needle on its ring, pointing along the aim. The Mirror Shot can't be used in the same round (dimmed: one power-up a round).
        //    Traced across the whole cluster, every needle-sized shot that meets a sphere finds a cell to settle in (none bounces off).
        // 3. The same aim fires to needle-shoot; the shot flies at half size with the needle facing its way, settles in the notch and
        //    grows back to full size without the needle.
        // 4. The next round the Mirror Shot can be used while the needle lasts: fired head-on at a solid face of the cluster, its two
        //    copies fly side by side at half size, each wearing a needle facing their way, and settle at full size without them,
        //    without bouncing off.
        // 5. A shot off the right wall: after the bounce the needle turns to face the new heading. That was its third round, so it
        //    ends: shots are full size again, in the cannon too, with no needle.
        // The needle's facing, as a direction.
        Vector2 NeedleFacing(SpriteRenderer overlay)=>overlay.transform.up;
        internal IEnumerator CheckNeedleShot()
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Needle Shot: "+message);}
            const int W=SphereIds.Water,F=SphereIds.Fire;
            var needle=PowerupCatalog.Current.Get("needle-shot");var profile=GameServices.Profile;
            var copies=PowerupCatalog.Current.Get("mirror-shot");
            Expect(needle && slotPowerups[0]=="needle-shot" && copies && slotPowerups[1]=="mirror-shot","setup's Needle Shot is in the first slot, its Mirror Shot in the second");
            var notch=new Vector2Int(1,-2);
            var cells=new List<(int,int,int,bool)>();
            for(int x=-2;x<=2;x++)for(int y=-2;y<=2;y++)
            {
                var cell=new Vector2Int(x,y);int rings=(Mathf.Abs(x)+Mathf.Abs(y)+Mathf.Abs(x+y))/2;
                if(rings>=1 && rings<=2 && cell!=notch)cells.Add((x,y,W,false));
            }
            IEnumerator Reset()
            {
                while(!ready || projectile || armBusy || ringTurn!=null)yield return null;
                rotationDegrees=0;yield return null;
                SetTestBoard("Needle test",cells.ToArray());yield return null;
            }
            // Where a straight shot aimed at `target` settles, for a shot whose centre meets a sphere's at `reach`.
            bool Settles(Vector2 target,float reach,out Vector2Int landing)
            {
                landing=default;AimAt(target);
                Vector2 origin=loaded.transform.position;
                collisionSnapshot.Refresh(board.Cells.Keys,cluster.localToWorldMatrix,CoreCenter);
                var contact=ProjectileSimulation.Sweep(origin,direction,40,new ShotBounds(-100,100,100,-100),collisionSnapshot.Centers,reach);
                if(contact.Kind!=ShotContactKind.Sphere)return false;
                var hit=collisionSnapshot.CellAt(contact.SphereIndex);
                return board.Cells.ContainsKey(hit) && TryChooseAttachCell(hit,origin+direction*contact.Distance,out landing);
            }
            int Rings(Vector2Int c)=>(Mathf.Abs(c.x)+Mathf.Abs(c.y)+Mathf.Abs(c.x+c.y))/2;

            yield return Reset();
            Vector2 notchAt=cluster.TransformPoint(BoardRules.Position(notch));
            float fullReach=Radius*2,needleReach=Radius*(1+needle.shotScale);
            // The middle of the widest run of aims along the notch's row where only the needle reaches it.
            int bestStart=0,bestLength=0,runStart=0,runLength=0;const int Steps=800;const float Span=4;
            for(int i=0;i<=Steps;i++)
            {
                var target=notchAt+Vector2.right*(-Span+2*Span*i/Steps);
                bool good=Settles(target,fullReach,out var full) && full!=notch && Settles(target,needleReach,out var small) && small==notch;
                if(good){if(runLength==0)runStart=i;runLength++;if(runLength>bestLength){bestLength=runLength;bestStart=runStart;}}else runLength=0;
            }
            Expect(bestLength>0,"some aim lets the needle into the notch where a full-size shot catches its rim");
            Vector3 aimPoint=notchAt+Vector2.right*(-Span+2*Span*(bestStart+bestLength/2)/(float)Steps);
            Settles(aimPoint,fullReach,out var fullLanding);

            // 1. Full size.
            yield return AimRealShotAt(F,()=>aimPoint);
            Expect(Mathf.Approximately(ShotScale,1) && Mathf.Approximately(loaded.transform.localScale.x,1) && !ShotOverlayOn(loaded),"before the Needle Shot the loaded sphere is full size, with no needle");
            yield return ClickToFire();
            Expect(levelAudio.LastShootClip==levelAudio.shoot,"a full-size shot fires to the cannon's sound");
            while(projectile)yield return null;
            Expect(LastLandingCell==fullLanding && fullLanding!=notch,"the full-size shot caught the notch's rim and settled at "+LastLandingCell);

            // 2. The Needle Shot.
            yield return Reset();
            int stored=profile.PowerupCount("needle-shot");
            yield return ClickWorld(powerupFrames[0].transform.position);yield return null;
            Expect(!LevelPopupOpen && TurnsLeftIn(0)==needle.activeTurns && profile.PowerupCount("needle-shot")==stored-1,"clicking it asks nothing; it lasts "+needle.activeTurns+" rounds, spent from storage");
            Expect(Mathf.Approximately(ShotScale,needle.shotScale),"shots are "+needle.shotScale+" of a sphere while it lasts");
            yield return null;
            Expect(ActivatedThisRound && powerupSpheres[1].GetComponent<SpriteRenderer>().color==PowerupCatalog.Current.unavailableTint,"the Mirror Shot is dimmed: one power-up a round");
            yield return ClickWorld(powerupFrames[1].transform.position);yield return null;
            Expect(slotPowerups[1]=="mirror-shot" && !PowerupLoaded,"clicking it in the same round does nothing");
            // Every needle-sized contact settles: aims swept across the cluster, both sides of it.
            int contacts=0;
            for(int i=0;i<=400;i++)
            {
                Vector2 target=(Vector2)cluster.position+new Vector2(-4+8*i/400f,0);
                AimAt(target);Vector2 origin=loaded.transform.position;
                collisionSnapshot.Refresh(board.Cells.Keys,cluster.localToWorldMatrix,CoreCenter);
                var contact=ProjectileSimulation.Sweep(origin,direction,40,new ShotBounds(-100,100,100,-100),collisionSnapshot.Centers,ShotReach);
                if(contact.Kind!=ShotContactKind.Sphere)continue;
                var struck=collisionSnapshot.CellAt(contact.SphereIndex);
                if(!board.Cells.ContainsKey(struck))continue;
                contacts++;
                Expect(TryChooseAttachCell(struck,origin+direction*contact.Distance,out _),"a needle-sized shot meeting "+struck+" finds a cell to settle in (aim "+i+")");
            }
            Expect(contacts>100,"the aims met the cluster ("+contacts+")");
            yield return new WaitForSeconds(.5f);
            Expect(Mathf.Abs(loaded.transform.localScale.x-needle.shotScale)<.01f,"the sphere already in the cannon shrinks to the shot's size");
            yield return AimRealShotAt(F,()=>aimPoint);
            yield return new WaitForSeconds(.5f);
            Expect(Mathf.Abs(loaded.transform.localScale.x-needle.shotScale)<.01f,"a newly loaded sphere is shown at the shot's size");
            var worn=ShotOverlayOn(loaded);
            Expect(worn && worn.sprite==needle.shotOverlay && worn.enabled && Vector2.Distance(worn.transform.position,loaded.transform.position)<.01f,"the loaded sphere wears the needle on its ring, centred on it");
            float ringWidth=worn.sprite.bounds.size.x*worn.transform.lossyScale.x,sphereDiameter=loaded.transform.lossyScale.x*Radius*2;
            Expect(Mathf.Abs(ringWidth/sphereDiameter-needle.shotOverlayDiameters)<.05f,"the ring is sized to the half-size sphere ("+(ringWidth/sphereDiameter).ToString("0.00")+" diameters)");
            Expect(Vector2.Angle(NeedleFacing(worn),direction)<1,"the needle points along the aim");
            CaptureGameplay("Needle-loaded.png");

            // 3. The same aim, at half size.
            yield return ClickToFire();
            Expect(levelAudio.LastShootClip==needle.shootSound && needle.shootSound.name=="needle-shoot","it fires to needle-shoot instead of the cannon's sound");
            var flying=projectile;float sphereWidth=visuals[new Vector2Int(0,-1)].transform.lossyScale.x;
            Expect(flying && Mathf.Abs(flying.transform.lossyScale.x/sphereWidth-needle.shotScale)<.01f,"it flies at the shot's size");
            yield return null;
            if(projectile==flying)Expect(ShotOverlayOn(flying) && Vector2.Angle(NeedleFacing(ShotOverlayOn(flying)),projectileDirection)<1 &&
                Vector2.Distance(ShotOverlayOn(flying).transform.position,flying.transform.position)<.01f,"in flight the needle rides on the shot, facing its way");
            for(int i=0;i<4 && projectile;i++)yield return null;
            if(projectile)CaptureGameplay("Needle-flight.png");
            while(projectile)yield return null;
            Expect(LastLandingCell==notch,"the needle slipped past the rim into the notch (settled at "+LastLandingCell+")");
            Expect(Rings(notch)<Rings(fullLanding),"deeper in the cluster than the full-size shot");
            Expect(Mathf.Approximately(visuals[notch].transform.localScale.x,1) && !ShotOverlayOn(visuals[notch]),"settled, it is full size again, without the needle");
            yield return Reset();
            visuals.Add(notch,MakeSphere("Needle landed",F,cluster,BoardRules.Position(notch)));board.Cells.Add(notch,F);
            CaptureGameplay("Needle-landed.png");

            // 4. The Mirror Shot, the next round, while the needle lasts.
            yield return Reset();
            Expect(!ActivatedThisRound && TurnsLeftIn(0)==needle.activeTurns-1,"a new round, the needle lasting on");
            yield return ClickWorld(powerupFrames[1].transform.position);yield return null;
            Expect(LoadedRider && slotPowerups[1]==null && ActivatedThisRound,"the Mirror Shot rides on the needle-sized ammo");
            var face=new Vector2Int(-1,-1);   // the cluster's solid lower-left face
            int cellsBefore=board.Cells.Count,lostBefore=lost;
            yield return AimRealShotAt(F,()=>visuals[face].transform.position);yield return ClickToFire();
            Expect(levelAudio.LastShootClip==needle.shootSound,"the copies fire to needle-shoot");
            yield return null;
            Expect(Formation.Count==copies.shotCopies,"the Mirror Shot fires "+copies.shotCopies+" copies");
            float apart=Vector2.Distance(Formation[0].transform.position,Formation[1].transform.position);
            Expect(Mathf.Abs(apart-ShotRadius*2)<.01f,"side by side, a half-size sphere apart ("+apart.ToString("0.00")+")");
            foreach(var copy in Formation)
            {
                var copyNeedle=copy?ShotOverlayOn(copy):null;
                Expect(copy && Mathf.Abs(copy.transform.lossyScale.x/sphereWidth-needle.shotScale)<.01f,"each copy flies at the needle's size");
                Expect(copyNeedle && Vector2.Angle(NeedleFacing(copyNeedle),projectileDirection)<1,"each copy wears a needle facing its way");
            }
            for(int i=0;i<4 && projectile;i++)yield return null;
            if(projectile)CaptureGameplay("Needle-mirror.png");
            while(projectile)yield return null;
            while(!ready || armBusy)yield return null;
            int copiesLanded=0;
            foreach(var sphere in visuals.Values)if(sphere && sphere.name.StartsWith("Copied"))copiesLanded++;
            bool bareSettled=true;
            foreach(var worn2 in shotOverlays.Keys)if(worn2!=loaded)bareSettled=false;
            Expect(shotRicochets==0 && lost==lostBefore && board.Cells.Count==cellsBefore+copies.shotCopies,"fired head-on at the cluster's face, both copies attached without bouncing off ("+shotRicochets+" bounces)");
            Expect(bareSettled && TurnsLeftIn(0)==1,"the copies settled without needles; the needle has one round left");

            // 5. Off the right wall: the needle turns to the new heading. Then one more round and it ends.
            yield return Reset();
            yield return AimRealShotAt(F,()=>new Vector3(Right-.3f,gun.position.y+2.2f,0));yield return ClickToFire();
            Expect(levelAudio.LastShootClip==needle.shootSound,"every shot while it lasts fires to needle-shoot");
            Expect(projectileDirection.x>0,"the shot heads for the right wall");
            Expect(projectile && Mathf.Abs(projectile.transform.lossyScale.x/sphereWidth-needle.shotScale)<.01f,"fired the moment it loaded, it still flies at the shot's size");
            while(projectile && projectileDirection.x>0)yield return null;
            Expect(projectile,"the shot bounced off the right wall in flight");
            var bounced=ShotOverlayOn(projectile);
            float startAngle=Vector2.Angle(NeedleFacing(bounced),projectileDirection),bouncedAt=Time.time;
            bool turned=false;
            while(projectile && !turned){turned=Vector2.Angle(NeedleFacing(bounced),projectileDirection)<1;if(!turned)yield return null;}
            Expect(turned,"after the bounce the needle turned to face the shot's new heading");
            CaptureGameplay("Needle-bounce.png");
            float turnSeconds=Time.time-bouncedAt;
            while(projectile)yield return null;
            while(!ready)yield return null;
            Expect(TurnsLeftIn(0)==0 && slotPowerups[0]==null && Mathf.Approximately(ShotScale,1),"after its third round it leaves its slot; shots are full size again");
            yield return new WaitForSeconds(.5f);
            Expect(Mathf.Approximately(loaded.transform.localScale.x,1) && !ShotOverlayOn(loaded) && shotOverlays.Count==0,"the loaded sphere grows back to full size, with no needle");
            Debug.Log("ECOSPHERE_NEEDLE: a full-size shot caught the notch's rim at "+fullLanding+"; with the Needle Shot (3 rounds, no prompt) the cannon's sphere shrank to "+
                needle.shotScale+" wearing the needle along the aim, fired to needle-shoot along the same aim, flew at that size needle first and settled in the notch at full size; "+
                "the next round a Mirror Shot fired two needle-sized copies side by side ("+copiesLanded+" settled as copies), "+
                "off the right wall the needle turned "+startAngle.ToString("0")+" degrees to the new heading in "+turnSeconds.ToString("0.00")+" s; it ended after 3 rounds");
        }
    }
}
