using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        // Real clicks and real shots on a world with a Defense Grid and an Eclipse: setup put a Stasis in the first slot. (Chaos, Smog,
        // Ice Age and Bloom are held still; the cluster turns 24° a shot; the drone is held aside, out of the shots' way, except
        // where it is watched.)
        // 1. The slot shows the pause sign. A first shot brings the eclipse's dark.
        // 2. Clicked, it asks "Activate Stasis?" in the middle of the screen, in silence, the game paused; Confirm plays the stasis
        //    sound and the slot turns to the empty sphere with a 3 over it, drawn in the pause sign's color.
        // 3. The drone, let go, stays where it is.
        // 4. Three shots (the first a match): each scores as usual, but the cluster doesn't turn, the Time Bomb doesn't count down
        //    and the dark stays; the 3 counts down to 1, then the Stasis leaves its slot to the stasis-end sound.
        // 5. The next shot turns the cluster, the Time Bomb counts down, the eclipse's light returns and the drone moves again.
        internal IEnumerator CheckStasis()
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Stasis: "+message);}
            const int F=SphereIds.Fire,I=SphereIds.Ice,A=SphereIds.Water,V=SphereIds.Void,T=SphereIds.TimeBomb;
            chaos=null;smog=null;iceAge=null;bloom=null;
            var catalog=PowerupCatalog.Current;var stasis=catalog.Get("stasis");var profile=GameServices.Profile;
            int slot=Array.IndexOf(slotPowerups,"stasis");
            Expect(slot>=0 && eclipse && drones.Count>0,"setup's Stasis is in a slot, on a world with an Eclipse and a drone");
            var drone=drones[0];
            void HoldAside(){drone.Held=true;drone.transform.position=new Vector3(Left+drone.BodyRadius+.05f,drone.transform.position.y,drone.transform.position.z);}
            var played=new List<AudioClip>();levelAudio.EffectPlayed+=played.Add;
            IEnumerator Shoot(int type,Func<Vector3> at)
            {
                yield return AimRealShotAt(type,at);rotationDegrees=24;
                yield return ClickToFire();
                while(!ready && !complete && !failed)yield return null;
                Expect(!complete && !failed,"the level goes on");
                yield return null;
            }
            Func<Vector3> Core=()=>coreSphere.transform.position;
            while(!ready || projectile || armBusy)yield return null;
            HoldAside();
            var face=powerupSpheres[slot].GetComponent<SpriteRenderer>();
            Expect(face && face.sprite==stasis.icon && face.color==Color.white && !face.transform.Find("Turns left"),"its slot shows the pause sign, ready to use");

            // 1. Into the dark.
            yield return Shoot(V,Core);
            Expect(EclipseBlind,"after the first shot the eclipse darkens the next");
            SetTestBoard("Stasis test",(0,-1,F,false),(1,-1,F,false),(2,-2,I,false),(-1,0,A,false),(0,1,I,false),(-1,1,T,false));
            var bomb=visuals[new Vector2Int(-1,1)].GetComponent<TurnCountdown>();int bombTurns=bomb.turns;

            // 2. Asked in silence, then confirmed.
            played.Clear();
            yield return ClickWorld(powerupFrames[slot].transform.position);
            Expect(LevelPopupOpen && levelAudio.Looping==null && Time.timeScale==0,"clicking it asks, with no sound, the game paused");
            yield return new WaitForSecondsRealtime(.2f);
            ExpectCentredPopup(stasis.confirmPrompt,"Cancel","Confirm","Stasis");
            Expect(stasis.confirmPrompt=="Activate Stasis?","it asks \"Activate Stasis?\"");
            CaptureGameplay("Stasis-confirm.png");
            yield return PointerTestInput.ClickUI(null,levelPopup.ContinueButton.transform,"Stasis Confirm");
            yield return null;
            Expect(!LevelPopupOpen && Time.timeScale>0 && LevelFrozen && LastingSlot==slot && LastingTurns==stasis.activeTurns,"Confirm starts it: "+stasis.activeTurns+" turns");
            Expect(played.Contains(stasis.useSound) && stasis.useSound.name=="stasis","the stasis sound plays");
            Expect(profile.PowerupCount("stasis")==0 && slotPowerups[slot]=="stasis","it is spent from storage, and stays in its slot while it lasts");
            face=powerupSpheres[slot].GetComponent<SpriteRenderer>();
            var turns=face.transform.Find("Turns left").GetComponent<TMPro.TextMeshPro>();
            Expect(face.sprite==stasis.activeIcon && face.color==Color.white && turns.text=="3" && turns.color==stasis.turnsColor && turns.sortingOrder>face.sortingOrder,
                "the slot shows the empty sphere, bright, with a 3 over it in the pause sign's color");
            Vector2 centre=face.transform.TransformPoint(new Vector3(stasis.turnsCenter.x*face.sprite.bounds.size.x,stasis.turnsCenter.y*face.sprite.bounds.size.y,0));
            Expect(Vector2.Distance(turns.transform.position,centre)<.001f,"the 3 sits on the sphere");
            yield return ClickWorld(powerupFrames[slot].transform.position);
            Expect(!LevelPopupOpen && LastingTurns==stasis.activeTurns,"clicking it again asks nothing");

            // 3. The drone, let go, stays put.
            drone.Held=false;Vector2 still=drone.Position;int moves=drone.Moves;
            yield return new WaitForSeconds(1.5f);
            Expect(drone.Frozen && Vector2.Distance(drone.Position,still)<1e-4f && drone.Moves==moves,"the drone stops where it is");
            CaptureGameplay("Stasis-active.png");

            // 4. Three shots, the level held still.
            float spin=spinAngle;played.Clear();
            int before=score;
            yield return Shoot(F,()=>cluster.TransformPoint(BoardRules.Position(new Vector2Int(0,-1))));
            Expect(lastMatch==3 && lastRelease==1 && score>before,"a shot in Stasis still matches and cuts spheres loose");
            Expect(Mathf.Approximately(spinAngle,spin) && bomb.turns==bombTurns && EclipseBlind && LastingTurns==2 && turns.text=="2","the cluster stays, the Time Bomb waits, the dark stays; 2 turns left");
            Expect(Vector2.Distance(drone.Position,still)<1e-4f,"the drone hasn't moved");
            yield return Shoot(V,Core);
            Expect(Mathf.Approximately(spinAngle,spin) && bomb.turns==bombTurns && EclipseBlind && turns.text=="1","the second shot: still held, 1 turn left");
            yield return Shoot(V,Core);
            Expect(!LevelFrozen && LastingSlot<0 && slotPowerups[slot]==null && !powerupSpheres[slot] && powerupFrames[slot].sprite==catalog.emptySlot,"after the third it leaves its slot");
            Expect(played.Contains(stasis.endSound) && stasis.endSound.name=="stasis-end","to the stasis-end sound");
            Expect(Mathf.Approximately(spinAngle,spin) && bomb.turns==bombTurns && EclipseBlind,"its last turn was held too, and the dark it found is still due");
            Expect(!drone.Frozen,"the drone is free again");
            CaptureGameplay("Stasis-ended.png");

            // 5. The level moves again.
            HoldAside();
            yield return Shoot(I,Core);
            Expect(Mathf.Approximately(Mathf.DeltaAngle(spin,spinAngle),24) && bomb.turns==bombTurns-1 && !EclipseBlind,"the next shot turns the cluster, the Time Bomb counts down and the light returns");
            drone.Held=false;moves=drone.Moves;
            for(float t=0;t<4 && drone.Moves==moves;t+=Time.deltaTime)yield return null;
            Expect(drone.Moves>moves,"the drone patrols again");
            levelAudio.EffectPlayed-=played.Add;
            Debug.Log("ECOSPHERE_STASIS: three shots held the rotation, the Time Bomb, the eclipse and the drone, then the level moved again");
        }
    }
}
