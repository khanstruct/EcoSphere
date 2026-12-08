using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        // Real clicks on a Depletion world: setup put a Resupply and a Laser in the slots. The board holds only Fire, and the cannon
        // and chambers are given Water (which the line would only replace at the next load).
        // 1. The Laser is loaded, its displaced Water waiting in chamber 0.
        // 2. Clicking the Resupply asks nothing: its sound plays, it is spent from its slot and storage, the counter gains 5 shots with
        //    a "+5", and every chamber is drawn again (all Fire, growing into place) while the Laser stays in the cannon.
        // 3. With plain ammo in the cannon a second Resupply (granted for the check) redraws the cannon too.
        internal IEnumerator CheckResupply()
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Resupply: "+message);}
            const int F=SphereIds.Fire,W=SphereIds.Water;
            chaos=null;smog=null;iceAge=null;bloom=null;
            var catalog=PowerupCatalog.Current;var resupply=catalog.Get("resupply");var profile=GameServices.Profile;
            int slot=Array.IndexOf(slotPowerups,"resupply"),laserSlot=Array.IndexOf(slotPowerups,"laser");
            Expect(slot>=0 && laserSlot>=0 && depletion && shotCounter,"setup's Resupply and Laser are in the slots, on a world with limited shots");
            var face=powerupSpheres[slot].GetComponent<SpriteRenderer>();
            Expect(face && face.sprite==resupply.icon && face.color==Color.white,"its slot shows the ammo crate, ready to use");
            while(!ready || projectile || armBusy)yield return null;
            SetTestBoard("Resupply test",(1,0,F,false),(0,1,F,false),(-1,1,F,false),(-1,0,F,false),(0,-1,F,false),(1,-1,F,false));
            // Water everywhere the ammo is held.
            FinishRingTurn();
            if(loaded)Destroy(loaded);loaded=null;foreach(var sphere in chamberSpheres)if(sphere)Destroy(sphere);
            var water=new List<int>();for(int i=0;i<ammoRing.ChamberCount;i++)water.Add(W);
            ammoRing.Restore(water);loadedType=W;
            var order=new List<GameObject>{null};for(int i=0;i<ammoRing.ChamberCount;i++)order.Add(null);
            ArrangeRing(order);
            yield return new WaitForSeconds(chamberStyle.turnDuration+.1f);
            Expect(ammoRing.ChamberCount>0,"the cannon has chambers");

            // 1. The Laser, loaded.
            yield return ClickWorld(powerupFrames[laserSlot].transform.position);
            yield return new WaitForSeconds(chamberStyle.turnDuration+.1f);
            Expect(loadedType==SphereIds.Laser && ammoRing.Line[0]==W,"the Laser loads, its Water waiting in chamber 0");
            ShotsLeft=10;ShotsGivenBack=0;ShowShots();
            CaptureGameplay("Resupply-before.png");

            // 2. Resupplied.
            var played=new List<AudioClip>();levelAudio.EffectPlayed+=played.Add;
            int stored=profile.PowerupCount("resupply");
            yield return ClickWorld(powerupFrames[slot].transform.position);
            Expect(!LevelPopupOpen && Rerolls==1,"clicking it resupplies at once, asking nothing");
            Expect(played.Contains(resupply.useSound) && resupply.useSound.name=="resupply" && !played.Contains(depletion.reloadSound),"the resupply sound plays (alone)");
            Expect(slotPowerups[slot]==null && !powerupSpheres[slot] && powerupFrames[slot].sprite==catalog.emptySlot && profile.PowerupCount("resupply")==stored-1,"it is spent from its slot and storage");
            Expect(ShotsLeft==15 && ShotsGivenBack==5 && shotCounter.text=="15","the counter gains "+resupply.restoresShots+" shots ("+ShotsLeft+")");
            Expect(loadedType==SphereIds.Laser && loaded && loaded.transform.parent==gun,"the Laser stays in the cannon");
            foreach(int type in ammoRing.Line)Expect(type==F,"every chamber is drawn again, from the board's Fire ("+Definition(type).displayName+")");
            yield return new WaitForSeconds(chamberStyle.turnDuration*.4f);
            CaptureGameplay("Resupply-arriving.png");
            yield return new WaitForSeconds(chamberStyle.turnDuration);
            for(int i=0;i<ammoRing.ChamberCount;i++)
            {
                var sphere=chamberSpheres[i];
                Expect(sphere && sphere.name.Contains(Definition(F).displayName) && Mathf.Abs(sphere.transform.localScale.x-chamberStyle.sphereScale)<1e-3f &&
                    Vector3.Distance(sphere.transform.localPosition,SlotLocal(i+1))<1e-3f,"chamber "+(i+1)+" shows its new Fire, in place");
            }
            CaptureGameplay("Resupply-after.png");

            // 3. Plain ammo in the cannon is drawn again too.
            Expect(profile.GrantPowerup(resupply),"storage takes another Resupply");
            slotPowerups[slot]="resupply";RefreshPowerupSlots();
            yield return ClickWorld(powerupFrames[laserSlot].transform.position);   // its empty slot takes the Laser back
            yield return new WaitForSeconds(chamberStyle.turnDuration+.1f);
            if(loaded)Destroy(loaded);loadedType=W;loaded=MakeSphere("Loaded "+Definition(W).displayName,W,gun,LoadedLocal);
            Expect(!PowerupLoaded,"the Laser is back in its slot, Water in the cannon");
            yield return ClickWorld(powerupFrames[slot].transform.position);
            Expect(Rerolls==2 && loadedType==F && ShotsLeft==20,"a second Resupply draws the cannon's sphere again too ("+Definition(loadedType).displayName+")");
            yield return new WaitForSeconds(chamberStyle.turnDuration+.1f);
            Expect(loaded && loaded.transform.parent==gun && loaded.name=="Loaded "+Definition(F).displayName && Vector3.Distance(loaded.transform.localPosition,LoadedLocal)<1e-3f,"the new Fire sits in the cannon");
            levelAudio.EffectPlayed-=played.Add;
            Debug.Log($"ECOSPHERE_RESUPPLY: {ammoRing.ChamberCount} chambers and the cannon drawn again, {ShotsGivenBack} shots given");
        }
    }
}
