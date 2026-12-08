using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        // Real clicks and a real shot on a world with Ice Age, Smog and an Eclipse: setup put two Orbits in the slots. (Chaos and Bloom
        // are held still; the cluster turns 24° a round; the board holds a Time Bomb and one smog cloud.)
        // 1. Each slot shows the planet with the sun on top behind it, the moon hidden.
        // 2. Clicking one asks nothing: the orbit sound plays and a round passes without a shot: the cluster turns, the Time Bomb counts
        //    down, a sphere frosts, the smog spreads and the eclipse's dark comes, while the cannon keeps its sphere and no shot is
        //    used. Both slots' sun and moon swap places; then the used Orbit leaves its slot and storage.
        // 3. A shot passes another round: the other Orbit's sun is back on top.
        internal IEnumerator CheckOrbit()
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Orbit: "+message);}
            const int F=SphereIds.Fire,W=SphereIds.Water,V=SphereIds.Void,T=SphereIds.TimeBomb;
            chaos=null;bloom=null;
            var catalog=PowerupCatalog.Current;var orbit=catalog.Get("orbit");var profile=GameServices.Profile;
            int first=Array.IndexOf(slotPowerups,"orbit"),second=Array.LastIndexOf(slotPowerups,"orbit");
            Expect(first>=0 && second>first && iceAge && smog && eclipse,"setup's two Orbits are in the slots, on a world with Ice Age, Smog and an Eclipse");
            Transform Body(int slot)=>powerupSpheres[slot] ? powerupSpheres[slot].transform.Find("Orbiter") : null;
            // Which way up the sun is: its side of the art (left) turned by the body's rotation.
            Vector2 SunUp(int slot)=>Body(slot).rotation*Vector3.left;
            while(!ready || projectile || armBusy)yield return null;
            yield return new WaitForSeconds(.4f);
            var face=powerupSpheres[first].GetComponent<SpriteRenderer>();var body=Body(first);
            Expect(face && face.sprite==orbit.icon && body && body.GetComponent<SpriteRenderer>().sprite==orbit.orbiter && body.GetComponent<SpriteRenderer>().sortingOrder<face.sortingOrder,
                "its slot shows the planet with the sun and moon behind it");
            Expect(SunUp(first).y>.99f && SunUp(second).y>.99f,"the sun is on top, the moon hidden below");
            CaptureGameplay("Orbit-slots.png");

            SetTestBoard("Orbit test",(1,0,F,false),(0,1,W,false),(-1,1,V,false),(-1,0,F,false),(0,-1,W,false),(1,-1,T,false),(2,-1,V,false),(-2,1,W,false));
            board.Smogged.Add(new Vector2Int(0,1));CoverWithSmog(new Vector2Int(0,1),false);
            var bomb=visuals[new Vector2Int(1,-1)].GetComponent<TurnCountdown>();int bombTurns=bomb.turns;
            rotationDegrees=24;
            float spin=spinAngle;int shotsBefore=shots,frosts=Frostings+SnowballsFormed,smogged=board.Smogged.Count,stored=profile.PowerupCount("orbit"),typeBefore=loadedType;
            var cannon=loaded;bool blindBefore=EclipseBlind;
            Expect(!blindBefore && Rounds==0,"before any round, daylight");

            // 2. A round without a shot.
            var played=new List<AudioClip>();levelAudio.EffectPlayed+=played.Add;
            yield return ClickWorld(powerupFrames[first].transform.position);
            Expect(!LevelPopupOpen && Orbits==1 && played.Contains(orbit.useSound) && orbit.useSound.name=="orbit","clicking it asks nothing; the orbit sound plays and a round begins");
            Expect(!ready && slotPowerups[first]=="orbit" && profile.PowerupCount("orbit")==stored-1,"it stays in its slot while the round passes, already spent from storage");
            yield return new WaitForSeconds(.15f);
            CaptureGameplay("Orbit-turning.png");
            while(!ready && !complete && !failed)yield return null;
            Expect(!complete && !failed,"the level goes on");
            yield return new WaitForSeconds(.4f);
            Expect(Mathf.Approximately(Mathf.DeltaAngle(spin,spinAngle),24),"the cluster turned");
            Expect(bomb && bomb.turns==bombTurns-1,"the Time Bomb counted down ("+bomb.turns+")");
            Expect(Frostings+SnowballsFormed==frosts+1,"a sphere frosted over");
            Expect(board.Smogged.Count==smogged+1 && LastSmogSpread!=null,"the smog spread");
            Expect(EclipseBlind,"the eclipse moved on its cycle: the next shot is blind");
            Expect(shots==shotsBefore && loaded==cannon && loadedType==typeBefore,"no shot was used; the cannon keeps its sphere");
            Expect(slotPowerups[first]==null && !powerupSpheres[first] && powerupFrames[first].sprite==catalog.emptySlot,"then the Orbit leaves its slot");
            Expect(SunUp(second).y<-.99f,"the other Orbit's sun and moon swapped places: the moon is on top");
            CaptureGameplay("Orbit-after.png");

            // 3. A shot is a round too.
            yield return RealShotAt(V,()=>coreSphere.transform.position);
            while(!ready && !complete && !failed)yield return null;
            yield return new WaitForSeconds(.4f);
            Expect(Rounds==shotsBefore+2 && SunUp(second).y>.99f,"after a shot the sun is back on top");
            levelAudio.EffectPlayed-=played.Add;
            Debug.Log($"ECOSPHERE_ORBIT: a round passed without a shot (turned, counted down, frosted, spread smog, darkened), then a shot turned the sun and moon again");
        }
    }
}
