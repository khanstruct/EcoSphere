using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        // Real clicks and real shots: setup put a Wormhole in the first slot.
        // 1. The portal rules (ShotPortal): a shot crossing either portal from below, within its opening, leaves the other from below,
        //    heading down; one beside the opening, or heading down, flies on.
        // 2. Clicking the slot asks nothing: the wormhole sound plays, it shows 3 rounds left and two portals open, tilted to face down
        //    and spinning, one above the cannon and one at the top of the play area.
        // 3. Aimed straight up, the aim line runs into the lower portal and on from the upper one. The shot goes through (the
        //    pass-through sound) and lands on top of the cluster, coming down; 2 rounds left.
        // 4. Two more shots: after the third round the portals close and the Wormhole leaves its slot.
        internal IEnumerator CheckWormhole()
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Wormhole: "+message);}
            const int W=SphereIds.Water,V=SphereIds.Void,F=SphereIds.Fire;
            var catalog=PowerupCatalog.Current;var wormhole=catalog.Get("wormhole");var profile=GameServices.Profile;
            int slot=Array.IndexOf(slotPowerups,"wormhole");
            Expect(slot>=0 && wormhole && wormhole.OpensPortals && !starfall,"setup's Wormhole is in a slot, on a world without Starfall");

            // 1. The portal rules.
            var pair=new List<ShotPortal>{new ShotPortal(new Vector2(0,-3),1,1),new ShotPortal(new Vector2(.5f,5),1,0)};
            var open=new ShotBounds(-10,10,10,-10);
            var up=new Vector2(.2f,1).normalized;
            var into=ProjectileSimulation.Sweep(new Vector2(0,-4),up,20,open,null,0,null,pair);
            var heading=up;var exit=ShotPortal.Through(pair,into.SphereIndex,new Vector2(0,-4)+up*into.Distance,ref heading);
            Expect(into.Kind==ShotContactKind.Portal && into.SphereIndex==0 && Mathf.Abs(exit.x-(.5f+up.x*into.Distance))<1e-4f && exit.y<5 && exit.y>4.99f &&
                Mathf.Approximately(heading.x,up.x) && Mathf.Approximately(heading.y,-up.y),"a shot into the lower portal leaves the upper one at the same offset, heading down");
            var back=ProjectileSimulation.Sweep(new Vector2(.5f,4),Vector2.up,20,open,null,0,null,pair);
            Expect(back.Kind==ShotContactKind.Portal && back.SphereIndex==1 && pair[back.SphereIndex].Exit==0,"it works both ways: into the upper portal, out of the lower one");
            var beside=ProjectileSimulation.Sweep(new Vector2(-1.2f,-4),Vector2.up,20,open,null,0,null,pair);
            var down=ProjectileSimulation.Sweep(new Vector2(0,-2),Vector2.down,20,open,null,0,null,pair);
            Expect(beside.Kind!=ShotContactKind.Portal && down.Kind!=ShotContactKind.Portal,"a shot beside the opening, or coming down onto a portal, flies on");
            var beyond=new List<Vector2>();
            ProjectileSimulation.Trace(new Vector2(0,-4),Vector2.up,20,open,null,0,new List<Vector2>(),null,null,pair,beyond);
            Expect(beyond.Count>=2 && Mathf.Abs(beyond[0].y-5)<.01f && beyond[1].y<beyond[0].y,"the traced path goes on from the far portal");

            // 2. Opening the portals.
            while(!ready || projectile || armBusy)yield return null;
            yield return new WaitForSeconds(.4f);
            Expect(powerupSpheres[slot] && powerupSpheres[slot].GetComponent<SpriteRenderer>().sprite==wormhole.icon && Portals==null,"its slot shows the wormhole; no portals yet");
            SetTestBoard("Wormhole test",(1,0,W,false),(0,1,W,false),(-1,1,W,false),(-1,0,W,false),(0,-1,W,false),(1,-1,W,false));
            int stored=profile.PowerupCount("wormhole");
            var played=new List<AudioClip>();levelAudio.EffectPlayed+=played.Add;
            yield return ClickWorld(powerupFrames[slot].transform.position);
            Expect(!LevelPopupOpen && played.Contains(wormhole.useSound) && wormhole.useSound.name=="wormhole","clicking it asks nothing; the wormhole sound plays");
            Expect(TurnsLeftIn(slot)==wormhole.activeTurns && profile.PowerupCount("wormhole")==stored-1 && slotPowerups[slot]=="wormhole","it lasts "+wormhole.activeTurns+" rounds, shown in its slot, spent from storage");
            var turns=powerupSpheres[slot].transform.Find(TurnsLeftName)?.GetComponent<TMPro.TextMeshPro>();
            Expect(turns && turns.text=="3","its slot shows 3");
            Expect(Portals!=null && Portals.Count==2 && PortalVisuals.Count==2,"two portals open");
            var lower=Portals[0];var upper=Portals[1];
            Expect(lower.Center.y>loaded.transform.position.y && lower.Center.y<coreSphere.transform.position.y-Radius*6 && Mathf.Abs(lower.Center.x-gun.position.x)<.01f,"one a little above the cannon");
            Expect(upper.Center.y>coreSphere.transform.position.y+Radius*6 && upper.Center.y<Top,"the other at the top of the play area, above the cluster");
            Expect(PortalVisuals[0].localScale.x<.4f && PortalVisuals[1].localScale.x<.4f,"they start as points ("+PortalVisuals[0].localScale.x.ToString("0.00")+")");
            yield return new WaitForSeconds(wormhole.portalFormSeconds*.3f);
            float growing=PortalVisuals[0].localScale.x;
            Expect(growing>.2f && growing<1.2f,"and grow out ("+growing.ToString("0.00")+")");
            CaptureGameplay("Wormhole-forming.png");
            yield return new WaitForSeconds(wormhole.portalFormSeconds*.7f+.1f);
            Expect(Mathf.Approximately(PortalVisuals[0].localScale.x,1) && Mathf.Approximately(PortalVisuals[1].localScale.x,1),"into their full size");
            var face=PortalVisuals[0].GetComponentInChildren<SpriteRenderer>();
            float width=face.transform.lossyScale.x*face.sprite.bounds.size.x;
            float squash=Mathf.Abs((face.transform.parent.rotation*Vector3.up).y);   // how tall its face looks, as a share of its width
            Expect(face.sprite==wormhole.portal && Mathf.Abs(width-Radius*2*wormhole.portalDiameters)<.05f && Mathf.Abs(squash-Mathf.Cos(wormhole.portalTiltDegrees*Mathf.Deg2Rad))<.01f && squash<.5f,
                "each portal is drawn "+wormhole.portalDiameters+" spheres wide, tilted to a slant ("+width.ToString("0.00")+" wide, "+squash.ToString("0.00")+" tall)");
            Expect((face.transform.parent.rotation*Vector3.back).y<-.5f,"its tilt faces it down");
            var upperFace=PortalVisuals[1].GetComponentInChildren<SpriteRenderer>().transform;
            float spin=face.transform.localEulerAngles.z,upperSpin=upperFace.localEulerAngles.z;yield return new WaitForSeconds(.2f);
            float turned=Mathf.DeltaAngle(spin,face.transform.localEulerAngles.z),upperTurned=Mathf.DeltaAngle(upperSpin,upperFace.localEulerAngles.z);
            Expect(Mathf.Abs(turned)>5 && Mathf.Abs(upperTurned)>5 && upperTurned<0 && turned>0,"they spin, the upper one clockwise and the lower one the other way");

            // 3. Through the wormhole.
            yield return AimRealShotAt(V,()=>new Vector3(gun.position.x,lower.Center.y+1,0));
            yield return null;yield return null;
            Expect(aimBeyond.enabled && aimBeyondPoints.Count>=2 && Mathf.Abs(aimBeyondPoints[0].y-upper.Center.y)<.01f && aimBeyondPoints[1].y<aimBeyondPoints[0].y,
                "aimed into the lower portal, the aim line goes on from the upper one, heading down");
            CaptureGameplay("Wormhole-aim.png");
            var before=new HashSet<Vector2Int>(board.Cells.Keys);int passes=PortalPasses;played.Clear();
            yield return ClickToFire();
            while(projectile)yield return null;
            Vector2Int landed=default;foreach(var cell in board.Cells.Keys)if(!before.Contains(cell))landed=cell;
            Expect(PortalPasses==passes+1 && played.Contains(wormhole.passSound),"the shot goes through, to the pass-through sound");
            Expect(board.Cells.ContainsKey(landed) && visuals[landed].transform.position.y>coreSphere.transform.position.y+Radius,"it comes down onto the top of the cluster ("+landed+")");
            while(!ready && !complete && !failed)yield return null;
            Expect(TurnsLeftIn(slot)==2 && turns && turns.text=="2","2 rounds left");
            CaptureGameplay("Wormhole-after-shot.png");

            // 4. It closes after its third round.
            yield return RealShotAt(F,()=>new Vector3(Right,coreSphere.transform.position.y,0));
            while(!ready && !complete && !failed)yield return null;
            Expect(TurnsLeftIn(slot)==1 && Portals!=null,"1 round left");
            yield return RealShotAt(F,()=>new Vector3(Left,coreSphere.transform.position.y,0));
            while(!ready && !complete && !failed)yield return null;
            Expect(!complete && !failed,"the level goes on");
            Expect(Portals==null && slotPowerups[slot]==null && TurnsLeftIn(slot)==0 && powerupFrames[slot].sprite==catalog.emptySlot,"after the third round the portals close and it leaves its slot");
            yield return new WaitForSeconds(.5f);
            Expect(PortalVisuals.Count==0 && transform.Find("Wormhole portal")==null,"the portals are gone");
            levelAudio.EffectPlayed-=played.Add;
            Debug.Log($"ECOSPHERE_WORMHOLE: two portals opened for 3 rounds; a shot went in above the cannon and came down onto {landed} from the top; then they closed");
        }

        // On a Starfall world the Wormhole's slot is dimmed and clicking it does nothing.
        internal IEnumerator CheckWormholeUnsuited()
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Wormhole on Starfall: "+message);}
            var catalog=PowerupCatalog.Current;var profile=GameServices.Profile;
            int slot=Array.IndexOf(slotPowerups,"wormhole");
            Expect(slot>=0 && starfall,"setup's Wormhole is in a slot, on a Starfall world");
            while(!ready || projectile || armBusy)yield return null;
            yield return new WaitForSeconds(.4f);
            Expect(powerupSpheres[slot].GetComponent<SpriteRenderer>().color==catalog.unavailableTint,"its slot is dimmed");
            int stored=profile.PowerupCount("wormhole");
            yield return ClickWorld(powerupFrames[slot].transform.position);
            yield return null;
            Expect(Portals==null && TurnsLeftIn(slot)==0 && profile.PowerupCount("wormhole")==stored && slotPowerups[slot]=="wormhole","clicking it does nothing");
            Debug.Log("ECOSPHERE_WORMHOLE_STARFALL: the Wormhole stays dimmed and unused on a Starfall world");
        }
    }
}
