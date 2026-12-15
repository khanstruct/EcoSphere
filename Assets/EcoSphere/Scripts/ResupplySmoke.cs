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
        // 1. The Laser is loaded, its displaced Water waiting in chamber 0. That is the round's power-up: the Resupply is dimmed and
        //    clicking it does nothing. Put back, the Laser frees the round and the Water returns to the cannon.
        // 2. Clicking the Resupply asks nothing: its sound plays, it is spent from its slot and storage, the counter gains 5 shots with
        //    a "+5", and the cannon and every chamber are drawn again (all Fire, growing into place).
        // 3. Now the Laser is dimmed for the round, and clicking it does nothing.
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
            yield return null;
            Expect(face.color==catalog.unavailableTint,"with the Laser loaded this round, the Resupply is dimmed: one power-up a round");
            yield return ClickWorld(powerupFrames[slot].transform.position);
            Expect(Rerolls==0 && slotPowerups[slot]=="resupply" && ShotsLeft==10,"clicking it does nothing");
            yield return ClickWorld(powerupFrames[laserSlot].transform.position);   // its empty slot takes the Laser back
            yield return new WaitForSeconds(chamberStyle.turnDuration+.1f);
            yield return null;
            Expect(!PowerupLoaded && loadedType==W && face.color==Color.white,"put back, the Laser frees the round: Water in the cannon, the Resupply bright");

            // 2. Resupplied.
            var played=new List<AudioClip>();levelAudio.EffectPlayed+=played.Add;
            int stored=profile.PowerupCount("resupply");
            yield return ClickWorld(powerupFrames[slot].transform.position);
            Expect(!LevelPopupOpen && Rerolls==1,"clicking it resupplies at once, asking nothing");
            Expect(played.Contains(resupply.useSound) && resupply.useSound.name=="resupply" && !played.Contains(depletion.reloadSound),"the resupply sound plays (alone)");
            Expect(slotPowerups[slot]==null && !powerupSpheres[slot] && powerupFrames[slot].sprite==catalog.emptySlot && profile.PowerupCount("resupply")==stored-1,"it is spent from its slot and storage");
            Expect(ShotsLeft==15 && ShotsGivenBack==5 && shotCounter.text=="15","the counter gains "+resupply.restoresShots+" shots ("+ShotsLeft+")");
            Expect(loadedType==F,"the cannon's sphere is drawn again too ("+Definition(loadedType).displayName+")");
            foreach(int type in ammoRing.Line)Expect(type==F,"every chamber is drawn again, from the board's Fire ("+Definition(type).displayName+")");
            yield return new WaitForSeconds(chamberStyle.turnDuration*.4f);
            CaptureGameplay("Resupply-arriving.png");
            yield return new WaitForSeconds(chamberStyle.turnDuration);
            for(int i=0;i<ammoRing.ChamberCount;i++)
            {
                var sphere=chamberSpheres[i];
                Expect(sphere && sphere.name.Contains(Definition(F).displayName) && Mathf.Abs(sphere.transform.localScale.x-SlotScale(i+1))<1e-3f &&
                    Vector3.Distance(sphere.transform.localPosition,SlotLocal(i+1))<1e-3f,"chamber "+(i+1)+" shows its new Fire, in place");
            }
            CaptureGameplay("Resupply-after.png");

            Expect(loaded && loaded.transform.parent==gun && loaded.name=="Loaded "+Definition(F).displayName && Vector3.Distance(loaded.transform.localPosition,LoadedLocal)<1e-3f,"the new Fire sits in the cannon");

            // 3. The Laser, dimmed for the round.
            Expect(ActivatedThisRound,"the Resupply was the round's power-up");
            yield return ClickWorld(powerupFrames[laserSlot].transform.position);
            yield return new WaitForSeconds(chamberStyle.turnDuration+.1f);
            Expect(!PowerupLoaded && loadedType==F && slotPowerups[laserSlot]=="laser","clicking the Laser does nothing: one power-up a round");
            levelAudio.EffectPlayed-=played.Add;
            Debug.Log($"ECOSPHERE_RESUPPLY: {ammoRing.ChamberCount} chambers and the cannon drawn again, {ShotsGivenBack} shots given");
        }
    }
}
