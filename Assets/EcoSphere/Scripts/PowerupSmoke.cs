using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        // Real shots: an alien breakaway (Xenosphere) awards a Laser into storage, not into this level's slots (setup assigned
        // none); storage holds any number.
        internal IEnumerator CheckPowerupAward()
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Power-ups: "+message);}
            var catalog=PowerupCatalog.Current;var profile=GameServices.Profile;var laser=catalog.Get("laser");
            Expect(infestation && infestation.breakawayPowerup==laser,"the level carries the aliens, whose breakaway awards the Laser");
            Expect(powerupFrames.Count==profile.PowerupSlots() && profile.Powerups.Count==0,"one frame per owned slot, nothing stored yet");
            foreach(var frame in powerupFrames)Expect(frame.transform.position.x<gun.position.x && frame.sprite==catalog.emptySlot,"slots sit left of the cannon, empty (red) when setup assigned nothing");
            CaptureGameplay("Powerup-empty.png");
            CheckAddedChambers();
            while(!ready || projectile || armBusy)yield return null;
            // A Fire match cuts loose a Stone and two infested Stones hanging from it, well away from where the shot lands (so its
            // attachment knocks no alien off): the Xenosphere breakaway awards the Laser. (Stone awards nothing itself; Void would
            // award its Suppress, Ice its Stasis and Water its Mirror Shot.)
            SetTestBoard("Power-up test",(0,-1,SphereIds.Fire,false),(1,-1,SphereIds.Fire,false),(-1,-1,SphereIds.Stone,false),(-2,-1,SphereIds.Stone,true),(-2,0,SphereIds.Stone,true),(1,0,SphereIds.Water,false),(0,1,SphereIds.Stone,false));
            yield return RealShot(SphereIds.Fire,new Vector2Int(1,-1));
            while(!ready)yield return null;
            Expect(PowerupsAwarded==1 && profile.PowerupCount("laser")==1,"the alien breakaway stores a Laser (awarded "+PowerupsAwarded+")");
            foreach(var frame in powerupFrames)Expect(frame.sprite==catalog.emptySlot,"an earned power-up goes to storage, not this level's slots");
            for(int i=0;i<3;i++)profile.GrantPowerup(laser);
            Expect(profile.PowerupCount("laser")==4,"storage holds any number of power-ups");
        }

        // Owned chamber upgrades (DEV owns both) add chambers to the world's one, in a single row to the right of the cannon that
        // shrinks evenly to stay inside rowRightLimit; each held sphere sits in its frame at the row's scale.
        void CheckAddedChambers()
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Ammo chambers: "+message);}
            int expected=GameServices.Profile.AmmoChambers(preparedWorld.rules);
            Expect(preparedWorld.rules.ammoChambers==1 && expected==3 && ChamberCount==3 && chamberFrames.Count==3 && chamberSpheres.Count==3,
                "DEV owns both chamber upgrades: the world's chamber plus two ("+ChamberCount+" built, "+expected+" expected)");
            float baseX=chamberRoot.position.x,scale=chamberStyle.ChamberScale(3);
            Expect(scale<1 && scale>.5f,"three chambers shrink to fit ("+scale.ToString("0.00")+")");
            for(int i=0;i<3;i++)
            {
                var frame=chamberFrames[i];
                Expect(frame.transform.position.x>gun.position.x && (i==0 || frame.transform.position.x>chamberFrames[i-1].transform.position.x),"chamber "+(i+1)+" sits right of the one before it");
                Expect(Mathf.Abs(frame.bounds.size.x-chamberStyle.ChamberWidth(3))<.01f,"chamber "+(i+1)+" is drawn at the row's width");
                Expect(((Vector2)chamberSpheres[i].transform.position-(Vector2)frame.transform.position).magnitude<.05f &&
                    Mathf.Abs(chamberSpheres[i].transform.localScale.x-chamberStyle.sphereScale*scale)<1e-3f,"chamber "+(i+1)+"'s sphere sits in its frame at the row's scale");
                float join=chamberStyle.ChamberJoin(3);
                if(i>0)Expect(Mathf.Abs(frame.transform.position.x-chamberFrames[i-1].transform.position.x-(chamberStyle.ChamberWidth(3)-join))<.01f &&
                    join>chamberStyle.connectorOverlap*scale && join<=chamberStyle.maxConnectorOverlap*scale+1e-4f,"chamber "+(i+1)+"'s pipe tucks further into the one before it");
            }
            Expect(chamberFrames[2].bounds.max.x<=baseX+chamberStyle.rowRightLimit+.01f && chamberStyle.rowRightLimit<=GameplayGeometry.Right+.2f,"the row ends inside the right edge");
            // The full slot row (DEV owns every slot) ends as far left of the cannon as the chamber row ends right of it.
            Expect(powerupFrames.Count==PowerupCatalog.Current.maximumSlots,"every slot is shown");
            float slotsLeft=float.MaxValue;foreach(var slot in powerupFrames)slotsLeft=Mathf.Min(slotsLeft,slot.bounds.center.x-slot.bounds.size.x*PowerupCatalog.Current.frameVisibleFraction*.5f);
            float leftGap=baseX-slotsLeft,rightGap=chamberFrames[2].bounds.max.x-baseX;
            Expect(Mathf.Abs(leftGap-rightGap)<.02f,"the chamber row ends as far right ("+rightGap.ToString("0.00")+") as the slot row ends left ("+leftGap.ToString("0.00")+")");
            CaptureGameplay("Chambers-three-phone.png");CaptureGameplay("Chambers-three-wide.png",1600,900);
        }

        // Real clicks: setup put two Lasers in the first two slots. Clicking the first loads it and spends one from storage, leaving
        // the other in its slot; the sphere it displaced is the next shot after the Laser fires.
        internal IEnumerator CheckAssignedPowerups(int stored)
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Power-ups: "+message);}
            var catalog=PowerupCatalog.Current;var profile=GameServices.Profile;
            Expect(slotPowerups.Length==powerupFrames.Count && slotPowerups[0]=="laser" && slotPowerups[1]=="laser" && slotPowerups[2]==null,"the level's slots hold setup's assignment, two copies of the Laser");
            Expect(powerupFrames[0].sprite==catalog.fullSlot && powerupFrames[1].sprite==catalog.fullSlot && powerupFrames[2].sprite==catalog.emptySlot &&
                powerupSpheres[0] && powerupSpheres[1] && !powerupSpheres[2],"assigned slots show their sphere in the green frame");
            Expect(profile.PowerupCount("laser")==stored,"assigning spends nothing");
            while(!ready || projectile || armBusy)yield return null;
            int displaced=loadedType;var displacedSphere=loaded;
            Expect(Definition(displaced).Matchable,"an ordinary sphere is loaded before the power-up");
            Expect(ChamberCount>0,"the level has an ammo chamber for the displaced sphere");
            var chambersBefore=new System.Collections.Generic.List<int>(ChamberTypes);
            yield return ClickWorld(powerupFrames[0].transform.position);
            // The cannon's sphere slides into the first chamber and each chamber's sphere moves one place back; the last one waits behind the line.
            Expect(ChamberTypes[0]==displaced && chamberSpheres[0]==displacedSphere,"the displaced sphere moves into the first chamber");
            for(int i=1;i<ChamberCount;i++)Expect(ChamberTypes[i]==chambersBefore[i-1],"chamber "+i+"'s sphere moves back one place");
            Expect(ammoRing.Line.Count==ChamberCount+1 && ammoRing.Line[ChamberCount]==chambersBefore[ChamberCount-1],"the last chamber's sphere waits behind the line");
            yield return new WaitForSeconds(chamberStyle.turnDuration+.1f);
            Expect(((Vector2)chamberSpheres[0].transform.position-(Vector2)chamberFrames[0].transform.position).magnitude<.05f,"the displaced sphere settles in the first chamber");
            Expect(loadedType==SphereIds.Laser && ready && slotPowerups[0]==null && powerupFrames[0].sprite==catalog.emptySlot && profile.PowerupCount("laser")==stored-1 &&
                slotPowerups[1]=="laser" && powerupFrames[1].sprite==catalog.fullSlot,
                "clicking a slot loads its Laser without firing and spends it from storage (loaded "+Definition(loadedType).displayName+", stored "+profile.PowerupCount("laser")+")");
            CaptureGameplay("Powerup-loaded.png");
            // Power-ups never enter the chambers. Choosing the second slot's Laser returns the loaded one to the first slot and to
            // storage; the line, which already holds the displaced sphere, doesn't move. The chamber won't swap a loaded power-up out.
            var lineLoaded=new System.Collections.Generic.List<int>(ammoRing.Line);
            yield return ClickWorld(powerupFrames[1].transform.position);
            Expect(loadedType==SphereIds.Laser && LoadedPowerupSlot==1 && slotPowerups[0]=="laser" && powerupFrames[0].sprite==catalog.fullSlot && powerupSpheres[0] &&
                slotPowerups[1]==null && powerupFrames[1].sprite==catalog.emptySlot && profile.PowerupCount("laser")==stored-1,
                "choosing another power-up returns the loaded one to its slot and storage (stored "+profile.PowerupCount("laser")+")");
            Expect(System.Linq.Enumerable.SequenceEqual(ammoRing.Line,lineLoaded) && chamberSpheres[0]==displacedSphere,"the replaced power-up never enters the chambers; the line stays as it was");
            foreach(int type in ammoRing.Line)Expect(Definition(type).AmmoEligible,"only ammo spheres in the line");
            yield return new WaitForSeconds(chamberStyle.turnDuration+.1f);
            yield return ClickWorld(chamberFrames[0].transform.position);
            Expect(loadedType==SphereIds.Laser && System.Linq.Enumerable.SequenceEqual(ammoRing.Line,lineLoaded),"the chamber won't swap a loaded power-up into the line");
            // Clicking an empty slot with a power-up loaded puts it back there (and in storage); the displaced sphere returns to the
            // cannon, each chamber's sphere moves forward one place and the one that waited behind the line comes back into the last.
            yield return ClickWorld(powerupFrames[2].transform.position);
            Expect(!PowerupLoaded && loadedType==displaced && loaded==displacedSphere && slotPowerups[0]=="laser" && slotPowerups[1]==null && slotPowerups[2]=="laser" &&
                powerupFrames[2].sprite==catalog.fullSlot && powerupSpheres[2] && profile.PowerupCount("laser")==stored,
                "an empty slot clicked takes the loaded power-up back, and the displaced "+Definition(displaced).displayName+" returns to the cannon (loaded "+Definition(loadedType).displayName+")");
            Expect(System.Linq.Enumerable.SequenceEqual(ChamberTypes,chambersBefore) && ammoRing.Line.Count==ChamberCount,"the chambers are as they were before the power-up loaded");
            yield return new WaitForSeconds(chamberStyle.turnDuration+.1f);
            Expect(((Vector2)loaded.transform.position-(Vector2)gun.TransformPoint(LoadedLocal)).magnitude<.05f && chamberSpheres[ChamberCount-1] &&
                ((Vector2)chamberSpheres[ChamberCount-1].transform.position-(Vector2)chamberFrames[ChamberCount-1].transform.position).magnitude<.05f,
                "the displaced sphere settles back in the cannon and the last chamber is filled again");
            CaptureGameplay("Powerup-put-back.png");
            yield return ClickWorld(powerupFrames[2].transform.position);   // load it again, then put it back in its own (now empty) slot
            Expect(LoadedPowerupSlot==2 && System.Linq.Enumerable.SequenceEqual(ammoRing.Line,lineLoaded),"loading it again pushes the same sphere back into the line");
            yield return ClickWorld(powerupFrames[1].transform.position);
            Expect(!PowerupLoaded && loadedType==displaced && slotPowerups[1]=="laser" && slotPowerups[2]==null && profile.PowerupCount("laser")==stored,"its own empty slot takes it back too");
            yield return new WaitForSeconds(chamberStyle.turnDuration+.1f);
            yield return ClickWorld(powerupFrames[0].transform.position);   // back as before: the first slot's Laser loaded, the second's waiting
            yield return new WaitForSeconds(chamberStyle.turnDuration+.1f);
            Expect(LoadedPowerupSlot==0 && slotPowerups[0]==null && slotPowerups[1]=="laser" && profile.PowerupCount("laser")==stored-1 &&
                System.Linq.Enumerable.SequenceEqual(ammoRing.Line,lineLoaded),"switching back loads the first slot's Laser again, the second returned");
            yield return RealShot(SphereIds.Laser,new Vector2Int(1,0));
            while(!ready && !complete && !failed)yield return null;
            LaserSphere fired=null;
            foreach(var sphere in visuals.Values)if(sphere.TryGetComponent<LaserSphere>(out var found))fired=found;
            Expect(fired && Quaternion.Angle(fired.mechanism.localRotation,fired.MechanismRotation)<.01f,"the fired Laser attaches facing its (random) direction");
            Expect(loadedType==displaced,"the displaced "+Definition(displaced).displayName+" is the next shot (got "+Definition(loadedType).displayName+")");
            Expect(ChamberTypes[ChamberCount-1]==chambersBefore[ChamberCount-1] && ammoRing.Line.Count==ChamberCount,"the sphere that waited behind the line comes forward into the last chamber");
        }

        // Real clicks and a real shot: setup put a Bomb in the first slot. Fired just right of a Laser hanging below the core, it
        // attaches between the Laser and an infested Water and explodes. Exactly the spheres touching it go (the alien knocked off),
        // giving no points or elements; the Fire that hung from the infested Water falls away as an ordinary breakaway, and the rest stays.
        internal IEnumerator CheckBomb()
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Bomb: "+message);}
            var profile=GameServices.Profile;var effect=Definition(SphereIds.Bomb).blast;
            Expect(slotPowerups[0]=="bomb" && powerupSpheres[0],"the level's first slot holds setup's Bomb");
            while(!ready || projectile || armBusy)yield return null;
            Vector2Int laserCell=new Vector2Int(1,-2),infestedCell=new Vector2Int(2,-2),hanging=new Vector2Int(3,-2),farInfested=new Vector2Int(0,-2),farHanging=new Vector2Int(-1,-2);
            SetTestBoard("Bomb test",(1,0,SphereIds.Fire,false),(0,1,SphereIds.Fire,false),(-1,1,SphereIds.Fire,false),(-1,0,SphereIds.Fire,false),
                (0,-1,SphereIds.Water,false),(1,-1,SphereIds.Water,false),(1,-2,SphereIds.Laser,false),(0,-2,SphereIds.Water,true),(2,-2,SphereIds.Water,true),
                (-1,-2,SphereIds.Fire,false),(3,-2,SphereIds.Fire,false));
            yield return ClickWorld(powerupFrames[0].transform.position);
            Expect(loadedType==SphereIds.Bomb && slotPowerups[0]==null && profile.PowerupCount("bomb")==0,"clicking the slot loads the Bomb and spends it");
            var before=new Dictionary<Vector2Int,int>(board.Cells);var totalsBefore=(double[])totals.Clone();int scoreBefore=score;
            var played=new List<AudioClip>();levelAudio.EffectPlayed+=played.Add;
            yield return RealShotAt(SphereIds.Bomb,()=>visuals[laserCell].transform.position+Vector3.right*Radius*.5f*cluster.lossyScale.x);
            levelAudio.EffectPlayed-=played.Add;
            Expect(LastBlastCell.HasValue && !board.Cells.ContainsKey(LastBlastCell.Value),"the Bomb attached and destroyed itself");
            var touching=new HashSet<Vector2Int>{LastBlastCell.Value};
            foreach(var direction in BoardRules.Directions)if(before.ContainsKey(LastBlastCell.Value+direction))touching.Add(LastBlastCell.Value+direction);
            Expect(LastBlasted.SetEquals(touching),"the blast destroys the Bomb and exactly the spheres touching it");
            Expect(LastBlasted.Contains(laserCell) && LastBlasted.Contains(infestedCell),"the Laser and the infested Water beside the Bomb are destroyed (blasted "+string.Join(" ",LastBlasted)+")");
            foreach(var cell in LastBlasted)Expect(!board.Cells.ContainsKey(cell) && !visuals.ContainsKey(cell) && !board.Infested.Contains(cell),"blasted spheres leave the board, aliens and all");
            Expect(!board.Cells.ContainsKey(hanging),"the Fire hanging from the infested Water falls away");
            Expect(board.Infested.Contains(farInfested) && board.Cells.ContainsKey(farHanging) && board.Cells.Count==before.Count-(LastBlasted.Count-1)-1,
                "spheres out of reach stay");
            // Only the breakaway gives anything.
            var expected=(double[])totalsBefore.Clone();int expectedScore=scoreBefore;
            foreach(var cell in before.Keys)
                if(!LastBlasted.Contains(cell) && !board.Cells.ContainsKey(cell)){Definition(before[cell]).AddContributions(expected,ElementScoring.Breakaway);expectedScore+=ElementScoring.Breakaway;}
            Expect(score==expectedScore,"blasted spheres give no points; the breakaway scores as usual (score "+score+", expected "+expectedScore+")");
            for(int i=0;i<totals.Length;i++)Expect(Math.Abs(totals[i]-expected[i])<1e-6,"blasted spheres give no elements; the breakaway's do ("+(ElementId)i+")");
            // The explosion: its sound, and its frames drawn so the first frame's fireball is a little smaller than a sphere.
            Expect(played.Contains(effect.sound),"the explosion sound plays");
            Expect(LastBlastEffect && Mathf.Abs(LastBlastEffect.bounds.size.x/(Radius*2*cluster.lossyScale.x)-effect.diameters)<.01f,"each frame is drawn "+effect.diameters.ToString("0.0")+" spheres wide");
            yield return new WaitForSeconds(effect.Duration*.35f);
            CaptureGameplay("Bomb-blast.png");
            yield return new WaitForSeconds(effect.Duration);
            Expect(!LastBlastEffect,"the explosion is gone once its frames have played");
            while(!ready && !complete && !failed)yield return null;
            Expect(ready && !failed,"the turn goes on after the blast");
        }

        // Real clicks and shots: setup put a Landmine in the first slot. Fired below the core it waits there; a Water shot landing beside
        // it sets it off: the landmine sound, its face flashing four times, then the Bomb's explosion, sound and rules.
        internal IEnumerator CheckLandmine()
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Landmine: "+message);}
            const int L=SphereIds.Landmine,F=SphereIds.Fire,A=SphereIds.Water;
            chaos=null;smog=null;iceAge=null;bloom=null;
            var mine=Definition(L);var effect=mine.blast;
            Expect(slotPowerups[0]=="landmine","setup's Landmine is in the first slot");
            while(!ready || projectile || armBusy)yield return null;
            SetTestBoard("Landmine test",(1,0,F,false),(0,1,F,false),(-1,1,F,false),(-1,0,F,false),(0,-1,A,false),(1,-1,A,false));
            yield return ClickWorld(powerupFrames[0].transform.position);
            Expect(loadedType==L && slotPowerups[0]==null,"clicking the slot loads the Landmine");
            var lastBlast=LastBlastCell;int triggered=LandminesTriggered;
            yield return RealShotAt(L,()=>cluster.TransformPoint(BoardRules.Position(new Vector2Int(1,-2))));
            while(!ready && !failed)yield return null;
            Vector2Int? placed=null;foreach(var cell in board.Cells)if(cell.Value==L)placed=cell.Key;
            Expect(placed.HasValue && board.Cells.Count==7 && LandminesTriggered==triggered && LastBlastCell==lastBlast,"it attaches and waits, unexploded");
            CaptureGameplay("Landmine-placed.png");

            var played=new List<AudioClip>();levelAudio.EffectPlayed+=played.Add;
            var before=new Dictionary<Vector2Int,int>(board.Cells);int scoreBefore=score;var totalsBefore=(double[])totals.Clone();int flashes=FuseFlashesShown;
            yield return RealShotAt(A,()=>visuals[placed.Value].transform.position+Vector3.right*Radius*.4f*cluster.lossyScale.x);
            Expect(LandminesTriggered==triggered+1 && played.Contains(mine.fuseSound) && !played.Contains(effect.sound),"a shot landing beside it sets it off: the landmine sound first");
            SpriteRenderer lit=null;
            for(float t=0;t<mine.fuseSound.length && !lit;t+=Time.deltaTime)
            {
                yield return null;
                foreach(var flash in visuals[placed.Value].GetComponentsInChildren<SpriteRenderer>())if(flash.name=="Fuse flash" && flash.enabled)lit=flash;
            }
            Expect(lit && lit.sprite==mine.fuseFlash && Mathf.Abs(lit.bounds.size.x-visuals[placed.Value].GetComponent<SphereAppearance>().icon.GetComponent<SpriteRenderer>().bounds.size.x)<.001f,
                "its gold face lights up over the badge");
            CaptureGameplay("Landmine-flash.png");
            while(LastBlastCell!=placed && !failed)yield return null;
            Expect(FuseFlashesShown==flashes+mine.fuseFlashes,"the face flashed "+mine.fuseFlashes+" times before it exploded (got "+(FuseFlashesShown-flashes)+")");
            Expect(played.IndexOf(effect.sound)>played.IndexOf(mine.fuseSound),"the explosion sound follows the landmine sound");
            var touching=new HashSet<Vector2Int>{placed.Value};
            foreach(var direction in BoardRules.Directions)if(board.Cells.ContainsKey(placed.Value+direction) || before.ContainsKey(placed.Value+direction) || LastBlasted.Contains(placed.Value+direction))touching.Add(placed.Value+direction);
            touching.RemoveWhere(cell=>cell==Vector2Int.zero);
            Expect(LastBlasted.SetEquals(touching),"it destroys itself and every sphere touching it, the shot included ("+string.Join(" ",LastBlasted)+")");
            foreach(var cell in LastBlasted)Expect(!board.Cells.ContainsKey(cell),"blasted spheres leave the board");
            Expect(score==scoreBefore,"blasted spheres give no points");
            for(int i=0;i<totals.Length;i++)Expect(Math.Abs(totals[i]-totalsBefore[i])<1e-9,"blasted spheres give no elements ("+(ElementId)i+")");
            yield return new WaitForSeconds(effect.Duration*.35f);
            CaptureGameplay("Landmine-blast.png");
            while(!ready && !complete && !failed)yield return null;
            levelAudio.EffectPlayed-=played.Add;
            Expect(ready && !failed,"the turn goes on after the blast");
            foreach(int type in ElementTypes())Expect(type!=L,"the Landmine is never chosen as ammo");
        }

        // Real clicks and shots: setup put a Time Bomb in the first slot. Fired below the core it shows an orange 3 on its face and
        // counts down one per later shot (not the one it attached on); after the third it explodes by the Bomb's rules, two rings wide.
        internal IEnumerator CheckTimeBomb()
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Time Bomb: "+message);}
            const int T=SphereIds.TimeBomb,A=SphereIds.Water;
            chaos=null;smog=null;iceAge=null;bloom=null;
            var bomb=Definition(T);var effect=bomb.blast;
            Expect(slotPowerups[0]=="time-bomb","setup's Time Bomb is in the first slot");
            while(!ready || projectile || armBusy)yield return null;
            SetTestBoard("Time Bomb test",(1,0,A,false),(0,1,A,false),(-1,1,A,false),(-1,0,A,false),(0,-1,A,false),(1,-1,A,false),
                (2,0,A,false),(0,2,A,false),(-2,2,A,false),(-2,0,A,false),(2,-2,A,false),(-1,-1,A,false));
            yield return ClickWorld(powerupFrames[0].transform.position);
            Expect(loadedType==T && slotPowerups[0]==null,"clicking the slot loads the Time Bomb");
            Expect(loaded.GetComponent<TurnCountdown>() && loaded.GetComponent<TurnCountdown>().digits.text=="3","the loaded Time Bomb shows its 3");
            yield return RealShotAt(T,()=>cluster.TransformPoint(BoardRules.Position(new Vector2Int(0,-2))));
            while(!ready && !failed)yield return null;
            Vector2Int? placed=null;foreach(var cell in board.Cells)if(cell.Value==T)placed=cell.Key;
            Expect(placed.HasValue,"it attaches and waits");
            var countdown=visuals[placed.Value].GetComponent<TurnCountdown>();
            yield return null;
            Expect(countdown && countdown.turns==3 && countdown.digits.text=="3" && countdown.digits.color==bomb.countdownColor && countdown.digits.enabled,
                "its face shows an orange 3 (the turn it attached on doesn't count)");
            Expect(Quaternion.Angle(countdown.digits.transform.rotation,Quaternion.identity)<.01f,"the digits stay upright");
            CaptureGameplay("TimeBomb-placed.png");
            // Three more shots, of types that never match here; each ticks the countdown at the turn's end.
            int[] shotsAfter={SphereIds.Ice,SphereIds.Void,SphereIds.Fire};
            var played=new List<AudioClip>();levelAudio.EffectPlayed+=played.Add;
            for(int i=0;i<3;i++)
            {
                played.Clear();
                yield return RealShotAt(shotsAfter[i],()=>coreSphere.transform.position);
                if(i<2)
                {
                    while(!ready && !failed)yield return null;
                    Expect(board.Cells.TryGetValue(placed.Value,out int still) && still==T && countdown.turns==2-i && countdown.digits.text==(2-i).ToString(),
                        "after shot "+(i+1)+" it shows "+(2-i));
                }
            }
            while(LastBlastCell!=placed && !failed)yield return null;
            Expect(played.Contains(effect.sound),"the explosion sound plays");
            int Distance(Vector2Int a,Vector2Int b){var d=a-b;return (Mathf.Abs(d.x)+Mathf.Abs(d.y)+Mathf.Abs(d.x+d.y))/2;}
            foreach(var cell in LastBlasted)Expect(Distance(cell,placed.Value)<=2 && cell!=Vector2Int.zero,"it destroys only within two rings ("+cell+")");
            bool reachedSecondRing=false;foreach(var cell in LastBlasted)reachedSecondRing|=Distance(cell,placed.Value)==2;
            Expect(LastBlasted.Contains(placed.Value) && reachedSecondRing,"it destroys itself and reaches the second ring ("+string.Join(" ",LastBlasted)+")");
            foreach(var cell in board.Cells.Keys)Expect(Distance(cell,placed.Value)>2,"nothing within two rings survives ("+cell+")");
            Expect(LastBlastEffect && Mathf.Abs(LastBlastEffect.bounds.size.x/(Radius*2*cluster.lossyScale.x)-effect.diameters*2)<.01f,"the explosion is drawn twice the Bomb's width");
            yield return new WaitForSeconds(effect.Duration*.35f);
            CaptureGameplay("TimeBomb-blast.png");
            while(!ready && !complete && !failed)yield return null;
            levelAudio.EffectPlayed-=played.Add;
            Expect((ready || complete) && !failed,"the turn goes on after the blast");
        }

        // Real clicks and a real shot: setup put a Plasma Beam in the first slot. In the cannon two copies of its swirl turn opposite
        // ways; the aim guide is one straight line. Fired, the sphere stays in the cannon while a beam (thin, growing for half a second,
        // then shrinking away over the rest of its sound) destroys every sphere in its line for nothing; the Ice that hung from the
        // beamed Fire falls away and scores as a breakaway.
        internal IEnumerator CheckPlasmaBeam()
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Plasma Beam: "+message);}
            const int P=SphereIds.PlasmaBeam,A=SphereIds.Water;
            chaos=null;smog=null;iceAge=null;bloom=null;
            var beam=Definition(P);
            Expect(slotPowerups[0]=="plasma-beam","setup's Plasma Beam is in the first slot");
            while(!ready || projectile || armBusy)yield return null;
            var target=new Vector2Int(1,-2);var hanging=new Vector2Int(0,-2);
            SetTestBoard("Plasma Beam test",(1,0,A,false),(0,1,A,false),(-1,1,A,false),(-1,0,A,false),(1,-1,A,false),(1,-2,SphereIds.Fire,false),(0,-2,SphereIds.Ice,false));
            yield return ClickWorld(powerupFrames[0].transform.position);
            Expect(loadedType==P && slotPowerups[0]==null,"clicking the slot loads the Plasma Beam");
            var appearance=loaded.GetComponent<SphereAppearance>();
            Expect(appearance.icon && appearance.twin && appearance.twin.GetComponent<SpriteRenderer>().sprite==beam.icon,"the cannon shows two copies of the swirl");
            Quaternion iconStart=appearance.icon.rotation,twinStart=appearance.twin.rotation;
            yield return new WaitForSeconds(.3f);
            Expect(appearance.icon.rotation.eulerAngles.z>180 && appearance.twin.rotation.eulerAngles.z<180 && Quaternion.Angle(iconStart,appearance.icon.rotation)>5 &&
                Quaternion.Angle(twinStart,appearance.twin.rotation)>5,"one copy turns clockwise, the other counterclockwise");
            CaptureGameplay("PlasmaBeam-loaded.png");

            var before=new Dictionary<Vector2Int,int>(board.Cells);int scoreBefore=score;var totalsBefore=(double[])totals.Clone();
            var played=new List<AudioClip>();levelAudio.EffectPlayed+=played.Add;
            var cannonSphere=loaded;
            yield return AimRealShotAt(P,()=>cluster.TransformPoint(BoardRules.Position(target)));
            yield return null;
            Expect(aim.enabled && aim.positionCount==2,"the aim guide is one straight line");
            cannonSphere=loaded;int fired=BeamsFired;
            yield return ClickToFire();
            Expect(BeamsFired==fired+1 && !projectile && loaded==cannonSphere && loaded,"firing sends a beam; the sphere stays in the cannon");
            Expect(played.Contains(beam.beamSound),"the plasma-beam sound plays");
            var line=LastBeamLine;float widest=beam.beamWidth*Radius*2;
            Expect(line && line.positionCount==2,"the beam is one straight line (no ricochet)");
            float early=line.startWidth;
            yield return new WaitForSeconds(beam.beamGrowSeconds-.05f);
            Expect(line && early<widest*.35f && line.startWidth>widest*.85f,"it starts thin and grows for half a second ("+early.ToString("0.000")+" -> "+line.startWidth.ToString("0.000")+")");
            CaptureGameplay("PlasmaBeam-fire.png");
            yield return new WaitForSeconds((beam.beamSound.length-beam.beamGrowSeconds)*.5f);
            Expect(line && line.startWidth<widest*.8f,"then it shrinks");
            yield return new WaitForSeconds(beam.beamSound.length*.5f);
            Expect(!line,"it is gone once its sound has played");
            // Its reach: from the muzzle, straight, to the core, a wall or the ceiling.
            Vector2 start=LastBeamStart,end=LastBeamEnd,heading=(end-start).normalized;
            bool atCore=CoreCenter.HasValue && Vector2.Distance(end,CoreCenter.Value)<Radius*2.05f;
            Expect(atCore || Mathf.Abs(end.x-Left)<.01f || Mathf.Abs(end.x-Right)<.01f || Mathf.Abs(end.y-Top)<.01f,"it stops at the core, a wall or the ceiling ("+end+")");
            // Every sphere in its line goes; spheres clear of it stay (cells right at the edge of its reach are left to the rule).
            foreach(var cell in before.Keys)
            {
                Vector2 centre=cluster.TransformPoint(BoardRules.Position(cell));float along=Vector2.Dot(centre-start,heading);
                float off=Mathf.Abs(heading.x*(centre-start).y-heading.y*(centre-start).x);
                bool inLine=along>0 && along<(end-start).magnitude+Radius;
                if(inLine && off<Radius*.95f)Expect(LastBeamed.Contains(cell),"the sphere at "+cell+" in the beam's line is destroyed");
                if(!inLine || off>Radius*1.1f)Expect(!LastBeamed.Contains(cell),"the sphere at "+cell+" clear of the beam is not destroyed");
            }
            Expect(LastBeamed.Contains(target) && !board.Cells.ContainsKey(target),"the Fire it was aimed at is destroyed");
            Expect(!LastBeamed.Contains(hanging) && !board.Cells.ContainsKey(hanging),"the Ice hanging from it falls away");
            var expected=(double[])totalsBefore.Clone();int expectedScore=scoreBefore;
            foreach(var cell in before.Keys)
                if(!LastBeamed.Contains(cell) && !board.Cells.ContainsKey(cell)){Definition(before[cell]).AddContributions(expected,ElementScoring.Breakaway);expectedScore+=ElementScoring.Breakaway;}
            Expect(score==expectedScore,"beamed spheres give no points; the breakaway scores as usual (score "+score+", expected "+expectedScore+")");
            for(int i=0;i<totals.Length;i++)Expect(Math.Abs(totals[i]-expected[i])<1e-6,"beamed spheres give no elements; the breakaway's do ("+(ElementId)i+")");
            while(!ready && !complete && !failed)yield return null;
            levelAudio.EffectPlayed-=played.Add;
            Expect(ready && !failed && loadedType!=P && !cannonSphere,"the Plasma Beam is spent and the turn goes on");
        }

        // Real clicks and real shots: setup put an Arc Beam in the first slot. Its badge flickers through its three pictures at random
        // angles, silently, in the slot and in the cannon; loading it crackles once. Fired at a Fire pair below the core, the shot
        // settles as Fire (the type it was heading at) and matches the pair, scoring as Fire, while the Water it may also touch stays
        // (it takes one type only); then it is gone, and blue-and-white arcs leap from where it was to each remaining lone Fire, each
        // to the electricity sound. The lone Fires go for nothing, and the Ice that hung from one falls away and scores. A second Arc
        // Beam at the bare core, with no type to take, fizzles.
        internal IEnumerator CheckArcBeam()
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Arc Beam: "+message);}
            const int X=SphereIds.ArcBeam,F=SphereIds.Fire,A=SphereIds.Water;
            chaos=null;smog=null;iceAge=null;bloom=null;
            var arc=Definition(X);
            Expect(slotPowerups[0]=="arc-beam" && powerupSpheres[0],"setup's Arc Beam is in the first slot");
            while(!ready || projectile || armBusy)yield return null;
            var pair=new[]{new Vector2Int(1,-2),new Vector2Int(1,-1)};var lone=new[]{new Vector2Int(-1,1),new Vector2Int(-1,-1)};var hanging=new Vector2Int(-2,2);
            SetTestBoard("Arc Beam test",(1,0,A,false),(0,1,A,false),(-1,0,A,false),(0,-1,A,false),(1,-1,F,false),(1,-2,F,false),(-1,1,F,false),(-1,-1,F,false),(-2,2,SphereIds.Ice,false));
            // In the slot it flickers, silently.
            var played=new List<AudioClip>();levelAudio.EffectPlayed+=played.Add;
            int Electricity()=>played.FindAll(clip=>clip==arc.arcSound).Count;
            var slotted=powerupSpheres[0].GetComponent<SphereAppearance>();int slotFrames=slotted.FramesShown;
            yield return new WaitForSeconds(.6f);
            Expect(slotted.flicker!=null && slotted.FramesShown>=slotFrames+3 && Electricity()==0,"in its slot the badge flickers without a sound");
            int loads=LoadSoundsPlayed;
            yield return ClickWorld(powerupFrames[0].transform.position);
            Expect(loadedType==X && slotPowerups[0]==null,"clicking the slot loads the Arc Beam");
            Expect(LoadSoundsPlayed==loads+1 && Electricity()==1,"loading it plays the electricity sound once");
            // In the cannon: random pictures at random angles, with no more sound.
            yield return new WaitForSeconds(chamberStyle.turnDuration+.05f);
            var appearance=loaded.GetComponent<SphereAppearance>();var icon=appearance.icon.GetComponent<SpriteRenderer>();
            var sprites=new HashSet<Sprite>();var angles=new List<float>();int framesBefore=appearance.FramesShown;played.Clear();
            for(float t=0;t<1.2f;t+=Time.deltaTime)
            {
                yield return null;
                Expect(Array.IndexOf(arc.badgeFrames,icon.sprite)>=0,"it only ever shows its own spark pictures");
                sprites.Add(icon.sprite);angles.Add(appearance.icon.eulerAngles.z);
            }
            int shown=appearance.FramesShown-framesBefore;
            Expect(shown>=6,"the pictures change rapidly ("+shown+" in 1.2 s)");
            Expect(sprites.Count==arc.badgeFrames.Length,"it cycles through all three pictures");
            float spread=0;foreach(float angle in angles)spread=Mathf.Max(spread,Mathf.Abs(Mathf.DeltaAngle(angles[0],angle)));
            Expect(spread>30,"each picture appears at a random angle");
            Expect(Electricity()==0,"new pictures in the cannon play no sound ("+Electricity()+" for "+shown+" pictures)");
            CaptureGameplay("ArcBeam-loaded.png");

            // The strike.
            var before=new Dictionary<Vector2Int,int>(board.Cells);int scoreBefore=score;var totalsBefore=(double[])totals.Clone();
            int shots=ArcShots;bool sawArcs=false;
            yield return AimRealShotAt(X,()=>cluster.TransformPoint(BoardRules.Position(pair[0])));
            played.Clear();
            yield return ClickToFire();
            while(ArcShots==shots)yield return null;
            Expect(LastArcHit.HasValue && Array.IndexOf(pair,LastArcHit.Value)>=0,"it hit the Fire pair ("+LastArcHit+")");
            Expect(LastArcType==F && LastArcLanding.HasValue && LastArcMatch>=3,"it settles as Fire and matches the Fire pair (type "+LastArcType+", match "+LastArcMatch+")");
            foreach(var cell in pair)Expect(!board.Cells.ContainsKey(cell),"the matched Fire at "+cell+" is gone");
            Expect(!projectile && !board.Cells.ContainsValue(X) && !board.Cells.ContainsKey(LastArcLanding.Value),"the shot is destroyed once its match has resolved");
            Vector2 source=cluster.TransformPoint(BoardRules.Position(LastArcLanding.Value));   // its match took the Fire it hit, so the arcs leap from where it was
            var struckLone=new List<Vector2Int>();foreach(var cell in lone)if(board.Cells.ContainsKey(cell))struckLone.Add(cell);
            int matchedLone=lone.Length-struckLone.Count;
            while(LiveArcs.Count<struckLone.Count && struckLone.TrueForAll(cell=>board.Cells.ContainsKey(cell)))yield return null;
            if(struckLone.Count>0 && LiveArcs.Count>=struckLone.Count)
            {
                sawArcs=true;
                foreach(var line in LiveArcs)
                {
                    Expect(Vector2.Distance(line.GetPosition(0),source)<.01f,"each arc leaps from where the shot was");
                    Expect(line.startColor.b>line.startColor.r && line.startColor.b>line.startColor.g,"the arcs glow blue");
                }
                var cores=new List<LineRenderer>();foreach(var renderer in GetComponentsInChildren<LineRenderer>())if(renderer.name=="Arc core")cores.Add(renderer);
                Expect(cores.Count>=struckLone.Count && cores.TrueForAll(core=>core.startColor.r>.85f && core.startColor.g>.85f && core.startColor.b>.85f),"with white cores");
                CaptureGameplay("ArcBeam-strike.png");
            }
            Expect(sawArcs,"an arc leaps to each lone Fire, their arcs crackling together");
            while(!ready && !complete && !failed)yield return null;
            Expect(Electricity()==1+struckLone.Count,"the electricity sounds once for the hit and once for each struck sphere ("+Electricity()+" for "+struckLone.Count+" struck)");
            Expect(LastArced.SetEquals(struckLone),"exactly the remaining lone Fires are struck ("+string.Join(",",LastArced)+")");
            Expect(LastArcMatch==3+matchedLone,"the match is the pair, the shot and any lone Fire it also touched ("+LastArcMatch+")");
            foreach(var cell in lone)Expect(!board.Cells.ContainsKey(cell),"the lone Fire at "+cell+" is gone");
            foreach(var cell in before.Keys)if(before[cell]==A)Expect(board.Cells.ContainsKey(cell),"the Water at "+cell+" stays: the shot matches only Fire");
            Expect(!board.Cells.ContainsKey(hanging),"the Ice hanging from a lone Fire falls away");
            var expected=(double[])totalsBefore.Clone();
            for(int i=0;i<LastArcMatch;i++)Definition(F).AddContributions(expected,ElementScoring.MatchRate(LastArcMatch));   // the shot counts as Fire
            Definition(SphereIds.Ice).AddContributions(expected,ElementScoring.Breakaway);
            Expect(score==scoreBefore+LastArcMatch*ElementScoring.MatchRate(LastArcMatch)+ElementScoring.Breakaway,"the match scores as Fire, struck spheres give nothing, the breakaway scores as usual (score "+score+")");
            for(int i=0;i<totals.Length;i++)Expect(Math.Abs(totals[i]-expected[i])<1e-6,"the match gives Fire's elements, struck spheres none, the breakaway its own ("+(ElementId)i+")");
            Expect(ready && !failed && loadedType!=X,"the Arc Beam is spent and the turn goes on");

            var matchStruck=(match:LastArcMatch,struck:LastArced.Count);
            // Hitting the bare core, with nothing touching to take a type from: the shot fizzles to a single spark.
            SetTestBoard("Arc Beam fizzle",(0,1,A,false),(-1,1,A,false));
            int fizzles=ArcFizzles;int count=board.Cells.Count;
            yield return AimRealShotAt(X,()=>cluster.TransformPoint(Vector3.zero));
            played.Clear();
            yield return ClickToFire();
            while(!ready && !complete && !failed)yield return null;
            Expect(Electricity()==1,"a fizzle sounds once, for the hit");
            Expect(ArcFizzles==fizzles+1 && LastArcType==-1 && LastArced.Count==0 && board.Cells.Count==count,"an Arc Beam with no type to take fizzles, destroying nothing");
            levelAudio.EffectPlayed-=played.Add;
            Debug.Log($"ECOSPHERE_ARC: {shown} pictures in 1.2 s across {sprites.Count} frames; settled as Fire and matched {matchStruck.match}, then struck {matchStruck.struck} lone Fires");
        }

        // Real clicks and real shots: setup put two Time Warps and a Laser in the slots. (Chaos, Smog, Ice Age and Bloom are held
        // still; Depletion is switched on with a known count.)
        // 1. Before any shot the watches show 12 o'clock, dimmed: there is nothing to undo, and clicking one asks nothing.
        // 2. A Fire shot matches two Fires and cuts an Ice loose while the cluster turns; the hour hands move on an hour. The Laser
        //    is then loaded (spent from storage): that is the round's power-up, so the watches dim. Put back, the round is free again.
        // 3. Clicking a Time Warp asks "Activate Time Warp?" with the clock ticking (the game paused); Cancel changes nothing.
        // 4. Confirmed: the time-warp sound plays, the minute hand turns backwards and the hour hand back while the shot plays out in
        //    reverse, and the level is as it was when the shot was fired: board, score, elements, shots, Depletion, the cluster's
        //    turn, the cannon, chambers, slots and storage. The Time Warp is spent.
        // 5. The other Time Warp can't rewind again at once; after the next shot it can, undoing that shot.
        internal IEnumerator CheckTimeWarp()
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Time Warp: "+message);}
            const int F=SphereIds.Fire,I=SphereIds.Ice,A=SphereIds.Water;
            chaos=null;smog=null;iceAge=null;bloom=null;
            var catalog=PowerupCatalog.Current;var warp=catalog.Get("time-warp");var profile=GameServices.Profile;
            int first=Array.IndexOf(slotPowerups,"time-warp"),second=Array.LastIndexOf(slotPowerups,"time-warp"),laserSlot=Array.IndexOf(slotPowerups,"laser");
            Expect(first>=0 && second>first && laserSlot>=0,"setup's two Time Warps and Laser are in the slots");
            Transform Hand(int slot,string name)=>powerupSpheres[slot].transform.Find(name);
            float Degrees(Transform hand)=>Mathf.DeltaAngle(0,hand.localEulerAngles.z);
            var face=powerupSpheres[first].GetComponent<SpriteRenderer>();
            Expect(face && face.sprite==warp.icon && Hand(first,"Hour hand") && Hand(first,"Minute hand") && powerupFrames[first].sprite==catalog.fullSlot,
                "its slot shows the pocket watch with both hands, in the green frame");
            Expect(Hand(first,"Hour hand").GetComponent<SpriteRenderer>().sortingOrder>face.sortingOrder,"the hands are drawn over the watch");
            while(!ready || projectile || armBusy)yield return null;
            yield return null;
            Expect(Mathf.Abs(Degrees(Hand(first,"Hour hand"))+warp.hourDegreesPerShot*shots)<1 && Mathf.Abs(Degrees(Hand(first,"Minute hand")))<1,"the watch shows the shots fired so far, the minute hand at 12");

            // 1. Nothing to undo yet.
            Expect(face.color==catalog.unavailableTint,"with no shot to undo, the watch is dimmed");
            yield return ClickWorld(powerupFrames[first].transform.position);
            Expect(!LevelPopupOpen && slotPowerups[first]=="time-warp","clicking it asks nothing");

            // 2. The shot to undo, then the Laser loaded.
            SetTestBoard("Time Warp test",(0,-1,F,false),(1,-1,F,false),(2,-2,I,false),(-1,0,A,false),(0,1,I,false),(-1,1,I,false));
            var previousDepletion=depletion;depletion=CatalogDepletion();ShotsLeft=20;ShotsGivenBack=0;
            yield return AimRealShotAt(F,()=>cluster.TransformPoint(BoardRules.Position(new Vector2Int(0,-1))));
            rotationDegrees=24;
            var cells=new Dictionary<Vector2Int,int>(board.Cells);var elements=(double[])totals.Clone();
            int scoreBefore=score,shotsBefore=shots,typeBefore=loadedType;float spinBefore=spinAngle;var line=new List<int>(ammoRing.Line);
            var stored=new List<string>(profile.Powerups);
            yield return ClickToFire();
            while(!ready && !complete && !failed)yield return null;
            Expect(!complete && !failed && lastMatch==3 && lastRelease==1 && score>scoreBefore && ShotsLeft==20,"the shot matches three Fires and cuts the Ice loose (a shot back)");
            Expect(!Mathf.Approximately(spinAngle,spinBefore) && LastShotRecording!=null && LastShotRecording.Finished && LastShotRecording.Frames>10,"the cluster turned; the shot was filmed ("+LastShotRecording?.Frames+" frames)");
            yield return new WaitForSeconds(.4f);
            Expect(Mathf.Abs(Degrees(Hand(first,"Hour hand"))+warp.hourDegreesPerShot*shots)<1 && Mathf.Abs(Degrees(Hand(second,"Hour hand"))+warp.hourDegreesPerShot*shots)<1,"each watch's hour hand moved on an hour");
            Expect(face.color==Color.white,"with a shot to undo, the watch is bright");
            yield return ClickWorld(powerupFrames[laserSlot].transform.position);
            yield return new WaitForSeconds(chamberStyle.turnDuration+.1f);
            Expect(loadedType==SphereIds.Laser && profile.PowerupCount("laser")==stored.FindAll(id=>id=="laser").Count-1,"the Laser loads, spent from storage");
            CaptureGameplay("TimeWarp-before.png");
            yield return null;
            Expect(ActivatedThisRound && face.color==catalog.unavailableTint,"with the Laser loaded this round, the watches dim: one power-up a round");
            yield return ClickWorld(powerupFrames[first].transform.position);
            Expect(!LevelPopupOpen && slotPowerups[first]=="time-warp","clicking one asks nothing");
            yield return ClickWorld(powerupFrames[laserSlot].transform.position);
            yield return new WaitForSeconds(chamberStyle.turnDuration+.1f);
            yield return null;
            Expect(!PowerupLoaded && slotPowerups[laserSlot]=="laser" && profile.PowerupCount("laser")==stored.FindAll(id=>id=="laser").Count && !ActivatedThisRound && face.color==Color.white,
                "the Laser put back goes to storage and frees the round: the watch is bright again");
            int typeAfter=loadedType;

            // 3. Asked, and cancelled.
            int shotsAfter=shots;
            yield return ClickWorld(powerupFrames[first].transform.position);
            Expect(LevelPopupOpen && ConfirmPopup.Message==warp.confirmPrompt && ConfirmPopup.CancelButton.gameObject.activeInHierarchy && ConfirmPopup.ContinueButton.gameObject.activeInHierarchy,
                "clicking it asks \""+warp.confirmPrompt+"\" with Cancel and Confirm");
            Expect(ConfirmPopup.ContinueButton.GetComponent<CelestialButton>().label.text=="Confirm" && ConfirmPopup.CancelButton.GetComponent<CelestialButton>().label.text=="Cancel","the buttons read Cancel and Confirm");
            Expect(levelAudio.Looping==warp.promptLoop && warp.promptLoop.name=="clock-ticking" && Time.timeScale==0,"the clock ticks while it asks, the game paused");
            yield return new WaitForSecondsRealtime(.2f);
            ExpectCentredPopup(warp.confirmPrompt,"Cancel","Confirm","Time Warp");
            CaptureGameplay("TimeWarp-confirm.png");
            yield return PointerTestInput.ClickUI(null,ConfirmPopup.CancelButton.transform,"Time Warp Cancel");
            Expect(!LevelPopupOpen && levelAudio.Looping==null && Time.timeScale>0,"Cancel closes it; the ticking stops and the game goes on");
            Expect(slotPowerups[first]=="time-warp" && shots==shotsAfter && loadedType==typeAfter && Rewinds==0,"nothing is undone or spent");

            // 4. Confirmed.
            var played=new List<AudioClip>();levelAudio.EffectPlayed+=played.Add;
            yield return ClickWorld(powerupFrames[first].transform.position);
            Expect(LevelPopupOpen,"asked again");
            yield return PointerTestInput.ClickUI(null,ConfirmPopup.ContinueButton.transform,"Time Warp Confirm");
            Expect(!LevelPopupOpen && levelAudio.Looping==null,"Confirm closes it and the ticking stops");
            yield return null;
            Expect(Rewinding && played.Contains(warp.useSound) && warp.useSound.name=="time-warp" && !ready,"the time-warp sound plays as time rewinds");
            // Through the rewind: the hands turn back, and late in it the fired sphere reappears and flies back toward the cannon.
            var home=gun.TransformPoint(LoadedLocal);float farthest=0,lastMinute=0,started=Time.time;bool backwards=true,rolling=false,captured=false;
            while(Rewinding)
            {
                float minute=Degrees(Hand(first,"Minute hand")),hour=Degrees(Hand(first,"Hour hand"));
                float turned=Mathf.Repeat(minute,360);if(turned+1<lastMinute)backwards=false;lastMinute=turned;
                if(hour>-warp.hourDegreesPerShot*shotsAfter+1 && hour<-warp.hourDegreesPerShot*(shotsAfter-1)-1)rolling=true;
                if(loaded && loaded.activeSelf && loaded.transform.parent==transform)
                {
                    float away=Vector3.Distance(loaded.transform.position,home);farthest=Mathf.Max(farthest,away);
                    if(!captured && away>1.2f){CaptureGameplay("TimeWarp-rewinding.png");captured=true;}
                }
                yield return null;
            }
            Expect(backwards && lastMinute>270,"the minute hand turned counterclockwise all the way round");
            Expect(rolling,"the hour hand rolled back an hour meanwhile");
            Expect(farthest>2 && captured,"the fired sphere flew back toward the cannon (from "+farthest.ToString("0.0")+" away)");
            Expect(Mathf.Abs(Time.time-started-warp.rewindSeconds)<.3f,"in "+warp.rewindSeconds+" s");
            levelAudio.EffectPlayed-=played.Add;
            Expect(ready && Rewinds==1,"time has rewound");
            Expect(board.Cells.Count==cells.Count,"the board has its "+cells.Count+" spheres again ("+board.Cells.Count+")");
            foreach(var cell in cells)
            {
                Expect(board.Cells.TryGetValue(cell.Key,out int type) && type==cell.Value,"the "+Definition(cell.Value).displayName+" at "+cell.Key+" is back");
                var sphere=visuals[cell.Key];
                Expect(sphere && sphere.activeSelf && sphere.transform.parent==cluster && Vector3.Distance(sphere.transform.localPosition,(Vector3)BoardRules.Position(cell.Key))<1e-3f,"and in its place ("+cell.Key+")");
            }
            Expect(visuals.Count==cells.Count,"no other spheres remain");
            Expect(score==scoreBefore && shots==shotsBefore && ShotsLeft==20 && ShotsGivenBack==0,"score, shots and Depletion's count are as they were");
            for(int i=0;i<totals.Length;i++)Expect(Math.Abs(totals[i]-elements[i])<1e-9,"the elements are as they were ("+(ElementId)i+")");
            Expect(Mathf.Approximately(spinAngle,spinBefore) && Quaternion.Angle(cluster.rotation,Quaternion.Euler(0,0,spinBefore))<.01f,"the cluster has turned back");
            Expect(loadedType==typeBefore && loaded && loaded.transform.parent==gun && Vector3.Distance(loaded.transform.localPosition,LoadedLocal)<1e-3f && System.Linq.Enumerable.SequenceEqual(ammoRing.Line,line),
                "the fired "+Definition(typeBefore).displayName+" is back in the cannon, the chambers as they were");
            Expect(slotPowerups[laserSlot]=="laser" && powerupSpheres[laserSlot] && !PowerupLoaded,"the Laser is in its slot");
            var spent=new List<string>(stored);spent.Remove("time-warp");
            Expect(System.Linq.Enumerable.SequenceEqual(profile.Powerups,spent),"storage is as it was, less the Time Warp");
            Expect(slotPowerups[first]==null && powerupFrames[first].sprite==catalog.emptySlot,"the Time Warp is spent from its slot");
            yield return null;
            Expect(Mathf.Abs(Degrees(Hand(second,"Hour hand"))+warp.hourDegreesPerShot*shots)<1 && Mathf.Abs(Degrees(Hand(second,"Minute hand")))<1,"the other watch's hour hand is back an hour, its minute hand at 12");
            CaptureGameplay("TimeWarp-after.png");

            // 5. The cooldown.
            var other=powerupSpheres[second].GetComponent<SpriteRenderer>();
            Expect(other.color==catalog.unavailableTint && warp.cooldownShots==1,"right after a Time Warp the other is dimmed");
            yield return ClickWorld(powerupFrames[second].transform.position);
            Expect(!LevelPopupOpen && Rewinds==1,"clicking it asks nothing: no rewinding twice in a row");
            var beforeNext=new Dictionary<Vector2Int,int>(board.Cells);int shotsBeforeNext=shots;
            yield return RealShotAt(I,()=>cluster.TransformPoint(BoardRules.Position(new Vector2Int(0,1))));
            while(!ready)yield return null;
            yield return null;
            Expect(other.color==Color.white && board.Cells.Count==beforeNext.Count+1,"after the next shot it brightens");
            yield return ClickWorld(powerupFrames[second].transform.position);
            Expect(LevelPopupOpen,"and asks");
            yield return PointerTestInput.ClickUI(null,ConfirmPopup.ContinueButton.transform,"Time Warp Confirm");
            yield return null;
            while(Rewinding)yield return null;
            Expect(Rewinds==2 && shots==shotsBeforeNext && board.Cells.Count==beforeNext.Count && slotPowerups[second]==null,"confirmed, it undoes that shot");
            foreach(var cell in beforeNext)Expect(board.Cells.TryGetValue(cell.Key,out int type) && type==cell.Value,"the board is as it was before that shot ("+cell.Key+")");
            depletion=previousDepletion;
            Debug.Log($"ECOSPHERE_TIME_WARP: rewound {cells.Count} spheres, then the shot after it with the second Time Warp");
        }

        // Real clicks and real shots: setup put two Mirror Shots and a Plasma Beam in the slots. (Chaos, Smog, Ice Age and Bloom are held
        // still; Depletion is switched on with a known count.)
        // 1. Clicking a Mirror Shot loads it beside the cannon's ammo, displacing nothing: the ammo shows as two smaller copies side by
        //    side, and the Mirror Shot is spent from storage. Its own (now empty) slot takes it back, leaving the ammo single.
        // 2. Loaded again, a chamber swap still swaps the ammo, and the new ammo shows copied.
        // 3. Choosing the Plasma Beam sends the Mirror Shot back to its slot and loads the beam as usual; choosing the other Mirror
        //    Shot then sends the beam back, its displaced ammo returning to the cannon, copied.
        // 4. Fired at a ring of Fire, two full-size Waters leave the cannon touching, across the aim, and land side by side in the same
        //    moment. One shot is spent.
        // 5. The other Mirror Shot, firing Waters at that Water pair: the four match together, both copies clearing with the pair.
        internal IEnumerator CheckMirrorShot()
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Mirror Shot: "+message);}
            const int F=SphereIds.Fire,A=SphereIds.Water;
            chaos=null;smog=null;iceAge=null;bloom=null;
            var catalog=PowerupCatalog.Current;var mirror=catalog.Get("mirror-shot");var profile=GameServices.Profile;
            int first=Array.IndexOf(slotPowerups,"mirror-shot"),second=Array.LastIndexOf(slotPowerups,"mirror-shot"),beam=Array.IndexOf(slotPowerups,"plasma-beam");
            Expect(first>=0 && second>first && beam>=0,"setup's two Mirror Shots and Plasma Beam are in the slots");
            Expect(mirror.category==PowerupCategory.Gear && mirror.CopiesAmmo,"the Mirror Shot is Gear that copies the cannon's ammo");
            var held=powerupSpheres[first].GetComponent<SpriteRenderer>();
            Expect(held && held.sprite==mirror.icon && powerupFrames[first].sprite==catalog.fullSlot,"its slot shows its icon in the green frame");
            Expect(held.bounds.size.x<=powerupFrames[first].bounds.size.x,"the icon fits its frame");
            while(!ready || projectile || armBusy)yield return null;
            SetTestBoard("Mirror Shot test",(1,0,F,false),(0,1,F,false),(-1,1,F,false),(-1,0,F,false),(0,-1,F,false),(1,-1,F,false));
            int stored=profile.PowerupCount("mirror-shot"),beamsStored=profile.PowerupCount("plasma-beam");
            void ExpectCopied(string when)
            {
                Expect(CannonCopies.Count==2 && loaded,"the cannon shows two copies "+when);
                var left=CannonCopies[0].transform;var right=CannonCopies[1].transform;
                Expect(left.parent==loaded.transform && right.parent==loaded.transform,"the copies ride with the loaded sphere "+when);
                foreach(var copy in CannonCopies)Expect(copy.name.EndsWith(Definition(loadedType).displayName),"both are copies of the loaded "+Definition(loadedType).displayName+" "+when);
                Expect(Mathf.Approximately(left.localScale.x,mirror.cannonCopyScale) && Mathf.Abs(Vector3.Distance(left.localPosition,right.localPosition)-Radius*2*mirror.cannonCopyScale)<1e-4f,
                    "smaller, side by side and touching "+when);
                foreach(Transform part in loaded.transform)Expect(part==left || part==right || !part.gameObject.activeSelf,"the loaded sphere itself is hidden behind its copies "+when);
            }
            void ExpectSingle(GameObject sphere,string when)
            {
                Expect(sphere.GetComponent<SphereAppearance>().surface.gameObject.activeSelf,"the sphere shows single "+when);
                foreach(Transform part in sphere.transform)Expect(!part.name.StartsWith("Copied") || !part.gameObject.activeSelf,"no copies remain "+when);
            }

            // 1. Loaded beside the ammo, then back to its slot.
            int ammo=loadedType;var ammoSphere=loaded;var chambers=new List<int>(ChamberTypes);var line=new List<int>(ammoRing.Line);
            yield return ClickWorld(powerupFrames[first].transform.position);
            Expect(PowerupLoaded && LoadedPowerupSlot==first && slotPowerups[first]==null && powerupFrames[first].sprite==catalog.emptySlot && profile.PowerupCount("mirror-shot")==stored-1,
                "clicking its slot loads the Mirror Shot and spends it from storage");
            Expect(loadedType==ammo && loaded==ammoSphere && System.Linq.Enumerable.SequenceEqual(ChamberTypes,chambers) && System.Linq.Enumerable.SequenceEqual(ammoRing.Line,line),
                "it displaces nothing: the ammo stays in the cannon and the chambers don't move");
            yield return null;ExpectCopied("once it is loaded");
            CaptureGameplay("MirrorShot-loaded.png");
            yield return ClickWorld(powerupFrames[first].transform.position);
            Expect(!PowerupLoaded && slotPowerups[first]=="mirror-shot" && powerupSpheres[first] && profile.PowerupCount("mirror-shot")==stored && loadedType==ammo && loaded==ammoSphere,
                "its empty slot takes it back into storage, leaving the ammo");
            yield return null;
            Expect(CannonCopies.Count==0,"back in its slot, the cannon shows its one sphere");ExpectSingle(loaded,"once it is back");

            // 2. Loaded again, the chamber swaps the ammo it copies.
            yield return ClickWorld(powerupFrames[first].transform.position);
            Expect(ChamberCount>0,"the level has a chamber to swap with");
            int incoming=ChamberTypes[0];var swappedOut=loaded;
            yield return ClickWorld(chamberFrames[0].transform.position);
            yield return new WaitForSeconds(chamberStyle.turnDuration+.1f);
            Expect(PowerupLoaded && LoadedPowerupSlot==first && loadedType==incoming && loaded!=swappedOut,"a chamber swap swaps the ammo, the Mirror Shot staying loaded");
            ExpectCopied("after a chamber swap");ExpectSingle(swappedOut,"in the chamber it was swapped into");

            // 3. Another power-up chosen replaces it; it replaces another power-up.
            ammo=loadedType;ammoSphere=loaded;
            yield return ClickWorld(powerupFrames[beam].transform.position);
            yield return new WaitForSeconds(chamberStyle.turnDuration+.1f);
            Expect(loadedType==SphereIds.PlasmaBeam && LoadedPowerupSlot==beam && profile.PowerupCount("plasma-beam")==beamsStored-1,"choosing the Plasma Beam loads it");
            Expect(slotPowerups[first]=="mirror-shot" && profile.PowerupCount("mirror-shot")==stored,"the Mirror Shot goes back to its slot and storage");
            Expect(ChamberTypes[0]==ammo && CannonCopies.Count==0,"the beam displaced the ammo into the first chamber as usual, and shows single");
            yield return ClickWorld(powerupFrames[second].transform.position);
            yield return new WaitForSeconds(chamberStyle.turnDuration+.1f);
            Expect(LoadedPowerupSlot==second && slotPowerups[second]==null && profile.PowerupCount("mirror-shot")==stored-1,"choosing the second Mirror Shot loads it");
            Expect(slotPowerups[beam]=="plasma-beam" && powerupSpheres[beam] && profile.PowerupCount("plasma-beam")==beamsStored,"the Plasma Beam goes back to its slot and storage");
            Expect(loadedType==ammo && loaded==ammoSphere,"the ammo the beam displaced returns to the cannon ("+Definition(loadedType).displayName+")");
            ExpectCopied("after replacing the Plasma Beam");
            CaptureGameplay("MirrorShot-replaced-beam.png");

            // 4. The shot.
            var previousDepletion=depletion;depletion=CatalogDepletion();ShotsLeft=20;
            var before=new Dictionary<Vector2Int,int>(board.Cells);int formations=FormationsFired,followers=FormationFollowers,shotsBefore=shots;
            yield return AimRealShotAt(A,()=>cluster.TransformPoint(BoardRules.Position(new Vector2Int(0,-1))));
            yield return null;ExpectCopied("for the shot");
            yield return ClickToFire();
            Expect(FormationsFired==formations+1 && Formation.Count==2,"firing sends out two copies");
            var one=Formation[0].transform;var other=Formation[1].transform;
            Expect(Mathf.Approximately(one.localScale.x,1) && Mathf.Approximately(other.localScale.x,1),"at full size once fired");
            Vector2 apart=other.position-one.position;
            Expect(Mathf.Abs(apart.magnitude-Radius*2)<1e-3f && Mathf.Abs(Vector2.Dot(apart.normalized,direction.normalized))<1e-3f,"conjoined: touching, side by side across the aim");
            Expect(!PowerupLoaded && slotPowerups[second]==null && profile.PowerupCount("mirror-shot")==stored-1,"the Mirror Shot is spent");
            Expect(shots==shotsBefore+1 && ShotsLeft==19,"the pair is one shot on a limited-ammo world (left "+ShotsLeft+")");
            yield return new WaitForSeconds(.08f);
            CaptureGameplay("MirrorShot-flight.png");
            while(!ready && !complete && !failed)yield return null;
            Expect(FormationFollowers==followers,"the second copy landed with the first rather than flying on");
            var added=new List<Vector2Int>();
            foreach(var cell in board.Cells)if(!before.ContainsKey(cell.Key)){Expect(cell.Value==A,"only Waters were added");added.Add(cell.Key);}
            Expect(added.Count==2,"both Waters attach ("+added.Count+")");
            Expect(Array.IndexOf(BoardRules.Directions,added[1]-added[0])>=0,"the two Waters land side by side ("+added[0]+", "+added[1]+")");
            Expect(ShotsLeft==19 && ready && !failed && CannonCopies.Count==0,"still one shot spent; the next shot is single and the turn goes on");
            CaptureGameplay("MirrorShot-landed.png");

            // 5. Conjoined copies match together.
            while(!ready || projectile || armBusy)yield return null;
            yield return ClickWorld(powerupFrames[first].transform.position);
            Expect(PowerupLoaded && LoadedPowerupSlot==first,"the other Mirror Shot loads");
            var pair=new List<Vector2Int>(added);int matchedBefore=matchedCount;
            yield return AimRealShotAt(A,()=>((Vector2)cluster.TransformPoint(BoardRules.Position(pair[0]))+(Vector2)cluster.TransformPoint(BoardRules.Position(pair[1])))*.5f);
            yield return null;ExpectCopied("for the matching shot");
            yield return ClickToFire();
            while(!ready && !complete && !failed)yield return null;
            int waters=0;foreach(var cell in board.Cells)if(cell.Value==A)waters++;
            Expect(matchedCount-matchedBefore==4 && waters==0,"both copies match with the Water pair (matched "+(matchedCount-matchedBefore)+", Waters left "+waters+")");
            CaptureGameplay("MirrorShot-matched.png");
            depletion=previousDepletion;
            Debug.Log($"ECOSPHERE_MIRROR: pair landed at {added[0]} and {added[1]}");
        }

        // Real clicks and shots: setup put two Prismatic Shots in the first slots. (Chaos, Smog, Ice Age and Bloom are held still.)
        // 1. Fired up between a Fire pair below the core, it matches them; only the two Fires score and give elements, at a three-match's rate.
        // 2. Fired between a lone Fire and a lone Water, it matches nothing and stays as a wild card, and it is never offered as ammo.
        // 3. A Fire shot beside it matches the lone Fire through it, taking it along. Its gem turns clockwise throughout.
        internal IEnumerator CheckPrismatic()
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Prismatic Shot: "+message);}
            const int W=SphereIds.Prismatic,F=SphereIds.Fire,A=SphereIds.Water,I=SphereIds.Ice;
            chaos=null;smog=null;iceAge=null;bloom=null;
            Expect(slotPowerups[0]=="prismatic-shot" && slotPowerups[1]=="prismatic-shot","setup's two Prismatic Shots are in the first slots");
            var below=new Vector2Int(1,-2);int threeRate=ElementScoring.MatchRate(3);
            int WildcardsOnBoard(){int count=0;foreach(var cell in board.Cells)if(cell.Value==W)count++;return count;}
            void ExpectGain(double[] totalsBefore,int scoreBefore,int fires,string message)
            {
                var expected=(double[])totalsBefore.Clone();for(int i=0;i<fires;i++)Definition(F).AddContributions(expected,threeRate);
                Expect(score==scoreBefore+fires*threeRate,message+" (score "+(score-scoreBefore)+")");
                for(int i=0;i<totals.Length;i++)Expect(Math.Abs(totals[i]-expected[i])<1e-6,message+" ("+(ElementId)i+")");
            }

            // 1. A match: the Prismatic and the Fire pair go; only the Fires give anything.
            while(!ready || projectile || armBusy)yield return null;
            SetTestBoard("Prismatic match",(1,0,A,false),(0,1,I,false),(-1,1,A,false),(-1,0,I,false),(0,-1,F,false),(1,-1,F,false));
            yield return ClickWorld(powerupFrames[0].transform.position);
            Expect(loadedType==W && slotPowerups[0]==null,"clicking the slot loads the Prismatic Shot");
            var held=loaded.GetComponent<SphereAppearance>().icon;Quaternion start=held.rotation;
            yield return new WaitForSeconds(.3f);
            Expect(held.rotation.eulerAngles.z>180 && Quaternion.Angle(start,held.rotation)>5,"its gem turns clockwise in the cannon");
            var totalsBefore=(double[])totals.Clone();int scoreBefore=score;
            yield return RealShotAt(W,()=>cluster.TransformPoint(BoardRules.Position(below)));
            Expect(!board.Cells.ContainsKey(new Vector2Int(0,-1)) && !board.Cells.ContainsKey(new Vector2Int(1,-1)) && WildcardsOnBoard()==0 && board.Cells.Count==4,
                "Fire + Prismatic + Fire match, and the Prismatic goes with them");
            ExpectGain(totalsBefore,scoreBefore,2,"only the two Fires score and give elements, at a three-match's rate");
            Expect(!resolutionSpherePoints.ContainsKey(W),"the Prismatic adds no voice points");
            while(!ready && !failed)yield return null;

            // 2. No match: it stays as a wild card and is never ammo.
            SetTestBoard("Prismatic stays",(1,0,I,false),(0,1,A,false),(-1,1,I,false),(-1,0,A,false),(0,-1,F,false),(1,-1,A,false));
            yield return ClickWorld(powerupFrames[1].transform.position);
            Expect(loadedType==W,"the second slot loads the other Prismatic Shot");
            totalsBefore=(double[])totals.Clone();scoreBefore=score;
            yield return RealShotAt(W,()=>cluster.TransformPoint(BoardRules.Position(below)));
            Expect(WildcardsOnBoard()==1 && board.Cells.Count==7,"with no three to make, the Prismatic stays as a wild card");
            ExpectGain(totalsBefore,scoreBefore,0,"a Prismatic that matches nothing gives nothing");
            Vector2Int wild=default;foreach(var cell in board.Cells)if(cell.Value==W)wild=cell.Key;
            var badge=visuals[wild].GetComponent<SphereAppearance>().icon;start=badge.rotation;
            while(!ready && !failed)yield return null;
            foreach(int type in ElementTypes())Expect(type!=W,"the Prismatic is never chosen as ammo");
            Expect(loadedType!=W && (ChamberTypes==null || System.Linq.Enumerable.All(ChamberTypes,type=>type!=W)),"the cannon and chamber never load it");
            Expect(Quaternion.Angle(start,badge.rotation)>5,"its gem keeps turning on the board");
            CaptureGameplay("Prismatic-wildcard.png");

            // 3. A Fire shot beside it matches the lone Fire through it.
            totalsBefore=(double[])totals.Clone();scoreBefore=score;
            yield return RealShotAt(F,()=>visuals[wild].transform.position+Vector3.left*Radius*.5f*cluster.lossyScale.x);
            Expect(WildcardsOnBoard()==0 && !board.Cells.ContainsKey(new Vector2Int(0,-1)) && board.Cells.Count==5,
                "a Fire shot beside the wild card matches the lone Fire through it, and the wild card goes too");
            ExpectGain(totalsBefore,scoreBefore,2,"the shot and the lone Fire score at a three-match's rate; the wild card gives nothing");
            while(!ready && !failed)yield return null;
        }

        internal IEnumerator CheckMorph()
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Morph: "+message);}
            const int M=SphereIds.Morph,F=SphereIds.Fire,A=SphereIds.Water,I=SphereIds.Ice,W=SphereIds.Prismatic;
            chaos=null;smog=null;iceAge=null;bloom=null;
            var morph=Definition(M);var fire=new Vector2Int(1,-1);int threeRate=ElementScoring.MatchRate(3);
            var played=new List<AudioClip>();levelAudio.EffectPlayed+=played.Add;
            Vector3 At(Vector2Int cell)=>cluster.TransformPoint(BoardRules.Position(cell));
            int MorphsOnBoard(){int count=0;foreach(var cell in board.Cells)if(cell.Value==M)count++;return count;}
            Expect(slotPowerups[0]=="morph","setup's Morph is in the first slot");

            // 1. It becomes the Fire it hits and matches the Fire pair as a Fire: three Fires score and give elements.
            while(!ready || projectile || armBusy)yield return null;
            SetTestBoard("Morph match",(1,0,A,false),(0,1,I,false),(-1,1,A,false),(-1,0,I,false),(0,-1,A,false),(1,-1,F,false),(2,-1,F,false));
            yield return ClickWorld(powerupFrames[0].transform.position);
            Expect(loadedType==M && slotPowerups[0]==null,"clicking the slot loads the Morph");
            var held=loaded.GetComponent<SphereAppearance>().icon;Quaternion start=held.rotation;
            yield return new WaitForSeconds(.3f);
            Expect(held.rotation.eulerAngles.z>180 && Quaternion.Angle(start,held.rotation)>5,"its badge turns clockwise in the cannon");
            CaptureGameplay("Morph-loaded.png");
            var totalsBefore=(double[])totals.Clone();int scoreBefore=score;played.Clear();
            yield return RealShotAt(M,()=>At(fire));
            Expect(LastMorphType==F && LastMorphSource==fire,"it becomes the Fire it was heading at");
            Expect(played.Contains(morph.morphSound),"the morph sound plays");
            Expect(!board.Cells.ContainsKey(fire) && !board.Cells.ContainsKey(new Vector2Int(2,-1)) && MorphsOnBoard()==0 && board.Cells.Count==5,
                "as a Fire it matches the Fire pair");
            var expected=(double[])totalsBefore.Clone();for(int i=0;i<3;i++)Definition(F).AddContributions(expected,threeRate);
            Expect(score==scoreBefore+3*threeRate,"three Fires score at a three-match's rate (score "+(score-scoreBefore)+")");
            for(int i=0;i<totals.Length;i++)Expect(Math.Abs(totals[i]-expected[i])<1e-6,"three Fires give their elements ("+(ElementId)i+")");
            while(!ready && !failed)yield return null;

            // 2. No match: it stays as a Fire, drawn as one.
            SetTestBoard("Morph stays",(1,0,A,false),(0,1,I,false),(-1,1,A,false),(-1,0,I,false),(0,-1,A,false),(1,-1,F,false));
            yield return RealShotAt(M,()=>At(fire));
            Vector2Int? changed=null;foreach(var cell in board.Cells)if(cell.Value==F && cell.Key!=fire)changed=cell.Key;
            Expect(changed.HasValue && LastMorphType==F && MorphsOnBoard()==0 && board.Cells.Count==7,"with no three to make it stays, as a Fire");
            var icon=visuals[changed.Value].GetComponent<SphereAppearance>().icon.GetComponent<SpriteRenderer>().sprite;
            Expect(icon==Definition(F).icon && visuals[changed.Value].GetComponent<SphereAppearance>().definition==Definition(F),"it shows Fire's surface and icon");
            CaptureGameplay("Morph-changed.png");
            while(!ready && !failed)yield return null;

            // 3. Only power-ups to touch: it crumbles away with sandfall, giving nothing.
            SetTestBoard("Morph fails",(1,0,W,false),(0,1,W,false),(-1,1,W,false),(-1,0,W,false),(0,-1,W,false),(1,-1,W,false),(-1,2,F,false));
            int failures=MorphFailures;scoreBefore=score;totalsBefore=(double[])totals.Clone();played.Clear();
            yield return RealShotAt(M,()=>At(fire));
            Expect(MorphFailures==failures+1 && LastMorphSource==null && MorphsOnBoard()==0 && board.Cells.Count==7,"touching only power-ups it disappears");
            Expect(played.Contains(morph.morphFailSound) && !played.Contains(morph.morphSound),"it plays sandfall, not the morph sound");
            Expect(score==scoreBefore,"it scores nothing");
            for(int i=0;i<totals.Length;i++)Expect(Math.Abs(totals[i]-totalsBefore[i])<1e-9,"it gives nothing ("+(ElementId)i+")");
            while(!ready && !failed)yield return null;
            foreach(int type in ElementTypes())Expect(type!=M,"the Morph is never chosen as ammo");
            levelAudio.EffectPlayed-=played.Add;
        }

        IEnumerator ClickWorld(Vector3 world)
        {
            var mouse=PointerTestInput.PrepareMouse();
            Vector2 point=view.WorldToScreenPoint(world);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=point});yield return null;yield return null;
            InputSystem.QueueStateEvent(mouse,new MouseState{position=point,buttons=1});yield return null;yield return null;
            InputSystem.QueueStateEvent(mouse,new MouseState{position=point});yield return null;yield return null;
        }
    }

    // Run with PowerupTools.Smoke and -powerupSmoke (DEV mode: three slots; DEV is switched off where ownership matters).
    public sealed class PowerupSmoke : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod]
        static void Launch(){if(LaunchFlags.Has("-powerupSmoke"))new GameObject("Power-up checks").AddComponent<PowerupSmoke>();}
        static void Expect(bool value,string message){if(!value)throw new Exception("Power-ups: "+message);}

        // Opens a planet's setup from the System screen.
        static IEnumerator OpenSetup(int planet)
        {
            var system=FindAnyObjectByType<SystemView>();system.DismissIntroductionForSmoke();yield return null;
            system.OpenPlanet(planet);yield return null;yield return null;
            var prep=FindAnyObjectByType<LevelPrepView>();prep.DismissSetupTutorialForSmoke();
            yield return new WaitForSeconds(.3f);
            Expect(prep.PowerupSlotFrames.Count==GameServices.Profile.PowerupSlots(),"setup shows one power-up slot per owned slot");
            // Each sphere tile shows its recipe circles (DEV: all filled).
            foreach(var circles in FindObjectsByType<RecipeCircles>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                Expect(circles.GoldCircles.Count>=1 && circles.GreenCircle && circles.FilledGold==circles.GoldCircles.Count && circles.GreenCircle.Filled,"setup tiles show every circle filled in DEV");
            Expect(FindObjectsByType<RecipeCircles>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length>0,"setup tiles show recipe circles");
        }
        static IEnumerator Click(LevelPrepView prep,Transform target,string label)=>PointerTestInput.ClickUI(prep.PrepCamera,target,label);
        static IEnumerator ClickTab(LevelPrepView prep,string title)
        {
            var tab=prep.CollectionPanel.Find("Category tabs/Tab list/"+title+" tab");
            Expect(tab,"the "+title+" tab is shown");
            yield return Click(prep,tab,title+" tab");
        }
        // Chooses power-ups the way spheres are chosen, with real clicks: the Powerups tab switches the collection to the stored
        // power-ups (All, Ammo, Gear, Events); each click on a tile adds another stored copy to the first empty slot, and once
        // every stored copy is chosen the next click takes them all out (with a slot still free). Clicking a slot empties it.
        static IEnumerator ChoosePowerups(LevelPrepView prep,int stored)
        {
            Expect(prep.CollectionView==SetupCollectionView.Spheres,"setup opens on the spheres");
            yield return Click(prep,prep.ViewTab(SetupCollectionView.Powerups).transform,"Powerups tab");
            Expect(prep.CollectionView==SetupCollectionView.Powerups && prep.ViewTab(SetupCollectionView.Powerups).GetComponentInChildren<TMPro.TMP_Text>().text=="Powerups","the Powerups tab switches the list");
            Expect(prep.PowerupTileIds.Count==1 && prep.PowerupTileIds[0]=="laser" && prep.PowerupTiles[0].GetComponentInChildren<TMPro.TMP_Text>().text.EndsWith("×"+stored),
                "the list shows each stored power-up with its count");
            Expect(PowerupCatalog.Current.Get("laser").category==PowerupCategory.Ammo,"the Laser is Ammo");
            yield return ClickTab(prep,"Gear");
            Expect(prep.SelectedPowerupCategory==PowerupCategory.Gear && !prep.PowerupTiles[0].gameObject.activeInHierarchy,"Gear hides the Laser");
            yield return ClickTab(prep,"Ammo");
            Expect(prep.SelectedPowerupCategory==PowerupCategory.Ammo && prep.PowerupTiles[0].gameObject.activeInHierarchy,"Ammo shows the Laser");
            Expect(stored==2 && prep.PowerupSlotFrames.Count>stored,"the check has a slot more than the stored Lasers");
            var check=prep.PowerupTiles[0].transform.Find("Selected check");var count=check.Find("Chosen count").GetComponent<TMPro.TMP_Text>();
            yield return Click(prep,prep.PowerupTiles[0].transform,"Laser tile");
            Expect(prep.AssignedPowerups[0]=="laser" && prep.AssignedPowerups[1]==null && check.gameObject.activeSelf && count.text=="","a tile goes to the first empty slot and shows its check");
            yield return Click(prep,prep.PowerupTiles[0].transform,"Laser tile");
            Expect(prep.AssignedPowerups[0]=="laser" && prep.AssignedPowerups[1]=="laser" && prep.AssignedPowerups[2]==null && count.text=="×2","clicking again adds a second copy, counted beside the check");
            yield return Click(prep,prep.PowerupTiles[0].transform,"Laser tile");
            Expect(prep.ChosenCount("laser")==0 && !check.gameObject.activeSelf,"with every stored copy chosen, the next click takes them all out (a slot is still free)");
            yield return Click(prep,prep.PowerupTiles[0].transform,"Laser tile");
            yield return Click(prep,prep.PowerupSlotFrames[0].transform,"power-up slot 1");
            Expect(prep.AssignedPowerups[0]==null && prep.PowerupSlotFrames[0].sprite==PowerupCatalog.Current.emptySlot,"clicking a filled slot empties it");
            yield return Click(prep,prep.PowerupTiles[0].transform,"Laser tile");
            yield return Click(prep,prep.PowerupTiles[0].transform,"Laser tile");
            Expect(prep.AssignedPowerups[0]=="laser" && prep.AssignedPowerups[1]=="laser" && prep.AssignedPowerups[2]==null && prep.PowerupSlotFrames[1].sprite==PowerupCatalog.Current.fullSlot,"setup holds the assignment");
            CapturePrep(prep,"Powerup-setup.png");
            yield return Click(prep,prep.ViewTab(SetupCollectionView.Spheres).transform,"Spheres tab");
            Expect(prep.CollectionView==SetupCollectionView.Spheres && prep.SelectedCategory==null,"the Spheres tab switches back to All spheres");
            // Switching views rebuilds previews while others (the first tiles, the chosen power-ups) live on. However many are made,
            // no two live previews may share a stage (a shared stage drew a power-up's badge over the Air tile).
            void ExpectOwnStages(string view)
            {
                var stages=new HashSet<Vector3>();int live=0;
                foreach(var preview in FindObjectsByType<SpherePreview>(FindObjectsSortMode.None))
                    if(preview.StagePosition is Vector3 position){live++;Expect(stages.Add(position),"in "+view+", each live sphere preview renders its own stage ("+preview.name+" shares one after "+SpherePreview.Created+" made)");}
                Expect(live>0,"the "+view+" view has previews");
            }
            while(SpherePreview.Created<=350)
            {
                yield return Click(prep,prep.ViewTab(SetupCollectionView.Powerups).transform,"Powerups tab");yield return null;ExpectOwnStages("Powerups");
                yield return Click(prep,prep.ViewTab(SetupCollectionView.Spheres).transform,"Spheres tab");yield return null;ExpectOwnStages("Spheres");
            }
            CapturePrep(prep,"Powerup-spheres-again.png");
        }
        // A stored power-up or a newly owned sphere puts a red dot on its tile and on its list's tab (Spheres or Powerups). Each mark
        // lasts, through switching lists and leaving setup, until its own tile is clicked.
        static int TileIndex(LevelPrepView prep,string id){for(int i=0;i<prep.PowerupTileIds.Count;i++)if(prep.PowerupTileIds[i]==id)return i;return -1;}
        static IEnumerator CheckNewPowerupDots()
        {
            var profile=GameServices.Profile;var catalog=PowerupCatalog.Current;
            bool TileDot(LevelPrepView prep,string id){int index=TileIndex(prep,id);return index>=0 && prep.TileMarked(prep.PowerupTiles[index]);}
            const SetupCollectionView Powerups=SetupCollectionView.Powerups,Spheres=SetupCollectionView.Spheres;
            profile.Active.powerups.Clear();profile.ClearNewPowerups();
            Expect(!profile.HasNewPowerups,"nothing is new once cleared");
            // DEV's starting stock (and a bare storage change) isn't new: only an award is.
            profile.Active.powerups.Add("laser");
            Expect(profile.GrantPowerup(catalog.Get("bomb")) && profile.GrantPowerup(catalog.Get("morph")) && profile.IsNewPowerup("bomb") && !profile.IsNewPowerup("laser"),
                "storing a Bomb and a Morph marks them new; the Laser already held is not");

            yield return OpenSetup(2);var prep=FindAnyObjectByType<LevelPrepView>();
            Expect(prep.TabMarked(Powerups) && !prep.TabMarked(Spheres) && prep.CollectionView==Spheres,"the Powerups tab has a red dot; the Spheres tab none");
            CapturePrep(prep,"Powerup-new-dot-tab.png");
            yield return Click(prep,prep.ViewTab(Powerups).transform,"Powerups tab");
            Expect(TileDot(prep,"bomb") && TileDot(prep,"morph") && !TileDot(prep,"laser") && prep.TabMarked(Powerups),"the new tiles have dots, the Laser's none; looking keeps the tab's dot");
            Expect(profile.IsNewPowerup("bomb"),"looking alone clears nothing");
            CapturePrep(prep,"Powerup-new-dot-tiles.png");
            yield return Click(prep,prep.PowerupTiles[TileIndex(prep,"laser")].transform,"Laser tile");
            Expect(TileDot(prep,"bomb") && prep.TabMarked(Powerups),"clicking an unmarked power-up keeps the dots");
            yield return Click(prep,prep.PowerupTiles[TileIndex(prep,"bomb")].transform,"Bomb tile");
            Expect(!TileDot(prep,"bomb") && TileDot(prep,"morph") && prep.TabMarked(Powerups) && !profile.IsNewPowerup("bomb") && profile.IsNewPowerup("morph"),
                "clicking the Bomb clears only its own mark");
            yield return Click(prep,prep.ViewTab(Spheres).transform,"Spheres tab");
            yield return Click(prep,prep.ViewTab(Powerups).transform,"Powerups tab");
            Expect(TileDot(prep,"morph") && prep.TabMarked(Powerups),"switching lists keeps the Morph's mark");
            yield return BackToSystem();

            yield return OpenSetup(2);prep=FindAnyObjectByType<LevelPrepView>();
            Expect(prep.TabMarked(Powerups) && profile.IsNewPowerup("morph") && !profile.IsNewPowerup("bomb"),"leaving setup keeps the unclicked Morph's mark");
            yield return Click(prep,prep.ViewTab(Powerups).transform,"Powerups tab");
            yield return Click(prep,prep.PowerupTiles[TileIndex(prep,"morph")].transform,"Morph tile");
            Expect(prep.MarkedTileCount==0 && !prep.TabMarked(Powerups) && !profile.HasNewPowerups,"clicking the last marked power-up clears the tab's dot");
            yield return BackToSystem();
            yield return OpenSetup(2);prep=FindAnyObjectByType<LevelPrepView>();
            Expect(!prep.TabMarked(Powerups) && prep.MarkedTileCount==0,"cleared marks stay cleared");
            yield return BackToSystem();
            profile.Active.powerups.Clear();

            // A sphere the profile gains is marked the same way, on its tile and the Spheres tab, until its tile is clicked. DEV already
            // owns every sphere, so the gain's mark is recorded directly (ProfileSaveCheck covers a real unlock marking it). The
            // first tile is used, so it is in view without scrolling.
            profile.Active.newSpheres.Clear();
            yield return OpenSetup(2);prep=FindAnyObjectByType<LevelPrepView>();
            int sphere=prep.SphereTileIds[0];string name=SphereCatalog.Current.Get(sphere).displayName;
            Expect(!prep.TabMarked(Spheres) && prep.MarkedTileCount==0,"no sphere is marked before one is gained");
            yield return BackToSystem();
            profile.Active.newSpheres.Add(sphere);
            yield return OpenSetup(2);prep=FindAnyObjectByType<LevelPrepView>();
            var tile=prep.SphereTile(sphere);
            Expect(tile && prep.TileMarked(tile) && prep.TabMarked(Spheres) && prep.MarkedTileCount==1,"the new "+name+" tile and the Spheres tab have red dots");
            CapturePrep(prep,"Sphere-new-dot.png");
            yield return Click(prep,prep.ViewTab(Powerups).transform,"Powerups tab");
            yield return Click(prep,prep.ViewTab(Spheres).transform,"Spheres tab");
            Expect(prep.TileMarked(tile) && prep.TabMarked(Spheres),"switching lists keeps the sphere's mark");
            yield return Click(prep,tile.transform,name+" tile");
            Expect(!prep.TileMarked(tile) && !prep.TabMarked(Spheres) && !profile.IsNewSphere(sphere) && prep.Selected.Contains(sphere),"clicking the "+name+" tile chooses it and clears its marks");
            yield return BackToSystem();
        }
        static IEnumerator Begin(LevelPrepView prep)
        {
            prep.ChooseForTest(SphereIds.Fire,SphereIds.Water,SphereIds.Ice,SphereIds.Void);
            Expect(prep.Begin.interactable,"setup cannot begin");
            yield return Click(prep,prep.Begin.transform,"Begin");
            for(float t=0;t<1.5f;t+=Time.deltaTime)yield return null;
        }
        static IEnumerator BackToSystem()
        {
            GameServices.UI.ShowSystem();for(int i=0;i<4 || !FindAnyObjectByType<SystemView>();i++)yield return null;
        }

        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);yield return null;yield return null;
            var profile=GameServices.Profile;
            foreach(var powerup in PowerupCatalog.Current.powerups)Expect(profile.PowerupCount(powerup.id)>=1,"DEV begins with one of each power-up ("+powerup.displayName+")");
            profile.Active.powerups.Clear();
            var record=WorldLevels.Get(1,3);if(!record.modifiers.Contains("alien-infestation"))record.modifiers.Add("alien-infestation");

            // 1. Nothing stored: the picker says so; the level starts with empty slots; the alien breakaway stores a Laser.
            yield return OpenSetup(3);
            var prep=FindAnyObjectByType<LevelPrepView>();
            yield return Click(prep,prep.PowerupSlotFrames[0].transform,"power-up slot 1");
            Expect(prep.CollectionView==SetupCollectionView.Powerups && prep.PowerupTiles.Count==0 &&
                prep.CollectionPanel.Find("Collection viewport/Powerup list/Collection note").GetComponent<TMPro.TMP_Text>().text=="No power-ups stored yet",
                "an empty slot opens the power-up list, which says nothing is stored");
            yield return Click(prep,prep.ViewTab(SetupCollectionView.Spheres).transform,"Spheres tab");
            Expect(prep.CollectionView==SetupCollectionView.Spheres && prep.AssignedPowerups[0]==null,"View Spheres goes back; the slot stays empty");
            yield return Begin(prep);
            yield return FindAnyObjectByType<EcoSpherePrototype>().CheckPowerupAward();

            // 2. Choose both stored Lasers in setup; firing one spends it, the other stays stored. Each copy fills a storage slot.
            yield return BackToSystem();
            profile.Active.powerups.RemoveRange(2,profile.Active.powerups.Count-2);
            Expect(profile.Powerups.Count==2 && profile.PowerupCount("laser")==2,"two stored Lasers take two storage slots");
            yield return OpenSetup(2);prep=FindAnyObjectByType<LevelPrepView>();
            yield return ChoosePowerups(prep,2);
            yield return Begin(prep);
            yield return FindAnyObjectByType<EcoSpherePrototype>().CheckAssignedPowerups(2);
            yield return BackToSystem();
            Expect(profile.PowerupCount("laser")==1,"the Lasers not fired stay in storage (stored "+profile.PowerupCount("laser")+")");

            // 2b. Choose a Bomb in setup; in the level it explodes as it attaches.
            profile.Active.powerups.Clear();Expect(profile.GrantPowerup(PowerupCatalog.Current.Get("bomb")),"storage takes a Bomb");
            yield return OpenSetup(2);prep=FindAnyObjectByType<LevelPrepView>();
            yield return Click(prep,prep.ViewTab(SetupCollectionView.Powerups).transform,"Powerups tab");
            Expect(prep.PowerupTileIds.Count==1 && prep.PowerupTileIds[0]=="bomb" && PowerupCatalog.Current.Get("bomb").category==PowerupCategory.Ammo,"the list shows the stored Bomb, an Ammo power-up");
            yield return Click(prep,prep.PowerupTiles[0].transform,"Bomb tile");
            Expect(prep.AssignedPowerups[0]=="bomb","the Bomb goes in the first slot");
            CapturePrep(prep,"Bomb-setup.png");
            yield return Begin(prep);
            yield return FindAnyObjectByType<EcoSpherePrototype>().CheckBomb();
            yield return BackToSystem();

            // 2b'. Choose a Landmine in setup; in the level it waits until a shot lands beside it.
            profile.Active.powerups.Clear();Expect(profile.GrantPowerup(PowerupCatalog.Current.Get("landmine")),"storage takes a Landmine");
            yield return OpenSetup(2);prep=FindAnyObjectByType<LevelPrepView>();
            yield return Click(prep,prep.ViewTab(SetupCollectionView.Powerups).transform,"Powerups tab");
            Expect(prep.PowerupTileIds.Count==1 && prep.PowerupTileIds[0]=="landmine","the list shows the stored Landmine");
            yield return Click(prep,prep.PowerupTiles[0].transform,"Landmine tile");
            Expect(prep.AssignedPowerups[0]=="landmine","the Landmine goes in the first slot");
            yield return Begin(prep);
            yield return FindAnyObjectByType<EcoSpherePrototype>().CheckLandmine();
            yield return BackToSystem();

            // 2b''. Choose a Time Bomb in setup; in the level it counts down three shots and explodes two rings wide.
            profile.Active.powerups.Clear();Expect(profile.GrantPowerup(PowerupCatalog.Current.Get("time-bomb")),"storage takes a Time Bomb");
            yield return OpenSetup(2);prep=FindAnyObjectByType<LevelPrepView>();
            yield return Click(prep,prep.ViewTab(SetupCollectionView.Powerups).transform,"Powerups tab");
            Expect(prep.PowerupTileIds.Count==1 && prep.PowerupTileIds[0]=="time-bomb","the list shows the stored Time Bomb");
            yield return Click(prep,prep.PowerupTiles[0].transform,"Time Bomb tile");
            Expect(prep.AssignedPowerups[0]=="time-bomb","the Time Bomb goes in the first slot");
            yield return Begin(prep);
            yield return FindAnyObjectByType<EcoSpherePrototype>().CheckTimeBomb();
            yield return BackToSystem();

            // 2b'''. Choose a Plasma Beam in setup; in the level it fires a straight beam from the cannon.
            profile.Active.powerups.Clear();Expect(profile.GrantPowerup(PowerupCatalog.Current.Get("plasma-beam")),"storage takes a Plasma Beam");
            yield return OpenSetup(2);prep=FindAnyObjectByType<LevelPrepView>();
            yield return Click(prep,prep.ViewTab(SetupCollectionView.Powerups).transform,"Powerups tab");
            Expect(prep.PowerupTileIds.Count==1 && prep.PowerupTileIds[0]=="plasma-beam","the list shows the stored Plasma Beam");
            yield return Click(prep,prep.PowerupTiles[0].transform,"Plasma Beam tile");
            Expect(prep.AssignedPowerups[0]=="plasma-beam","the Plasma Beam goes in the first slot");
            CapturePrep(prep,"PlasmaBeam-setup.png");
            yield return Begin(prep);
            yield return FindAnyObjectByType<EcoSpherePrototype>().CheckPlasmaBeam();
            yield return BackToSystem();

            // 2b''''. Choose an Arc Beam in setup; in the level it flickers and strikes every lone sphere of the type it hits.
            profile.Active.powerups.Clear();Expect(profile.GrantPowerup(PowerupCatalog.Current.Get("arc-beam")),"storage takes an Arc Beam");
            yield return OpenSetup(2);prep=FindAnyObjectByType<LevelPrepView>();
            yield return Click(prep,prep.ViewTab(SetupCollectionView.Powerups).transform,"Powerups tab");
            Expect(prep.PowerupTileIds.Count==1 && prep.PowerupTileIds[0]=="arc-beam","the list shows the stored Arc Beam");
            yield return Click(prep,prep.PowerupTiles[0].transform,"Arc Beam tile");
            Expect(prep.AssignedPowerups[0]=="arc-beam","the Arc Beam goes in the first slot");
            CapturePrep(prep,"ArcBeam-setup.png");
            yield return Begin(prep);
            yield return FindAnyObjectByType<EcoSpherePrototype>().CheckArcBeam();
            yield return BackToSystem();

            // 2e. Choose two Mirror Shots and a Plasma Beam in setup; in the level a Mirror Shot loads beside the ammo and copies it.
            profile.Active.powerups.Clear();
            for(int i=0;i<2;i++)Expect(profile.GrantPowerup(PowerupCatalog.Current.Get("mirror-shot")),"storage takes a Mirror Shot");
            Expect(profile.GrantPowerup(PowerupCatalog.Current.Get("plasma-beam")),"storage takes a Plasma Beam");
            yield return OpenSetup(2);prep=FindAnyObjectByType<LevelPrepView>();
            yield return Click(prep,prep.ViewTab(SetupCollectionView.Powerups).transform,"Powerups tab");
            int mirrorTile=-1,beamTile=-1;
            for(int i=0;i<prep.PowerupTileIds.Count;i++){if(prep.PowerupTileIds[i]=="mirror-shot")mirrorTile=i;if(prep.PowerupTileIds[i]=="plasma-beam")beamTile=i;}
            Expect(mirrorTile>=0 && beamTile>=0,"the list shows the stored Mirror Shots and Plasma Beam");
            yield return ClickTab(prep,"Gear");
            Expect(prep.PowerupTiles[mirrorTile].gameObject.activeInHierarchy && !prep.PowerupTiles[beamTile].gameObject.activeInHierarchy,"the Gear tab lists the Mirror Shots, not the Plasma Beam");
            yield return Click(prep,prep.PowerupTiles[mirrorTile].transform,"Mirror Shot tile");
            yield return Click(prep,prep.PowerupTiles[mirrorTile].transform,"Mirror Shot tile");
            yield return ClickTab(prep,"Ammo");
            Expect(!prep.PowerupTiles[mirrorTile].gameObject.activeInHierarchy && prep.PowerupTiles[beamTile].gameObject.activeInHierarchy,"the Ammo tab lists the Plasma Beam, not the Mirror Shots");
            yield return Click(prep,prep.PowerupTiles[beamTile].transform,"Plasma Beam tile");
            Expect(prep.AssignedPowerups[0]=="mirror-shot" && prep.AssignedPowerups[1]=="mirror-shot" && prep.AssignedPowerups[2]=="plasma-beam","both Mirror Shots and the Plasma Beam go in the slots");
            CapturePrep(prep,"MirrorShot-setup.png");
            yield return Begin(prep);
            yield return FindAnyObjectByType<EcoSpherePrototype>().CheckMirrorShot();
            yield return BackToSystem();

            // 2f. Choose two Time Warps (Events) and a Laser in setup; in the level a Time Warp undoes the last shot.
            profile.Active.powerups.Clear();
            for(int i=0;i<2;i++)Expect(profile.GrantPowerup(PowerupCatalog.Current.Get("time-warp")),"storage takes a Time Warp");
            Expect(profile.GrantPowerup(PowerupCatalog.Current.Get("laser")),"storage takes a Laser");
            yield return OpenSetup(2);prep=FindAnyObjectByType<LevelPrepView>();
            yield return Click(prep,prep.ViewTab(SetupCollectionView.Powerups).transform,"Powerups tab");
            int warpTile=-1,laserTile=-1;
            for(int i=0;i<prep.PowerupTileIds.Count;i++){if(prep.PowerupTileIds[i]=="time-warp")warpTile=i;if(prep.PowerupTileIds[i]=="laser")laserTile=i;}
            Expect(warpTile>=0 && laserTile>=0,"the list shows the stored Time Warps and Laser");
            yield return ClickTab(prep,"Events");
            Expect(prep.PowerupTiles[warpTile].gameObject.activeInHierarchy && !prep.PowerupTiles[laserTile].gameObject.activeInHierarchy,"the Events tab lists the Time Warp, not the Laser");
            Expect(prep.PowerupTiles[warpTile].transform.Find("Rotating sphere/Hour hand") && prep.PowerupTiles[warpTile].transform.Find("Rotating sphere/Minute hand"),"its tile shows the watch with its hands");
            yield return Click(prep,prep.PowerupTiles[warpTile].transform,"Time Warp tile");
            yield return Click(prep,prep.PowerupTiles[warpTile].transform,"Time Warp tile");
            yield return ClickTab(prep,"Ammo");
            yield return Click(prep,prep.PowerupTiles[laserTile].transform,"Laser tile");
            Expect(prep.AssignedPowerups[0]=="time-warp" && prep.AssignedPowerups[1]=="time-warp" && prep.AssignedPowerups[2]=="laser","both Time Warps and the Laser go in the slots");
            CapturePrep(prep,"TimeWarp-setup.png");
            yield return Begin(prep);
            yield return FindAnyObjectByType<EcoSpherePrototype>().CheckTimeWarp();
            yield return BackToSystem();

            // 2g. Choose a Stasis (an Event) in setup, on a world with a Defense Grid and an Eclipse; in the level it holds them still.
            profile.Active.powerups.Clear();
            Expect(profile.GrantPowerup(PowerupCatalog.Current.Get("stasis")),"storage takes a Stasis");
            var stasisWorld=WorldLevels.Get(1,3);var worldModifiers=new List<string>(stasisWorld.modifiers);
            stasisWorld.modifiers.Clear();stasisWorld.modifiers.AddRange(new[]{"defense-grid","eclipse"});WorldModifierRules.Apply(stasisWorld,WorldCatalog.Current);
            yield return OpenSetup(3);prep=FindAnyObjectByType<LevelPrepView>();
            yield return Click(prep,prep.ViewTab(SetupCollectionView.Powerups).transform,"Powerups tab");
            yield return ClickTab(prep,"Events");
            Expect(prep.PowerupTileIds.Count==1 && prep.PowerupTileIds[0]=="stasis" && prep.PowerupTiles[0].gameObject.activeInHierarchy,"the Events tab lists the stored Stasis");
            yield return Click(prep,prep.PowerupTiles[0].transform,"Stasis tile");
            Expect(prep.AssignedPowerups[0]=="stasis","the Stasis goes in the first slot");
            CapturePrep(prep,"Stasis-setup.png");
            yield return Begin(prep);
            yield return FindAnyObjectByType<EcoSpherePrototype>().CheckStasis();
            yield return BackToSystem();

            // 2h. Choose a Resupply and a Laser in setup, on a world with Depletion; in the level the Resupply redraws the ammo and gives shots.
            profile.Active.powerups.Clear();
            Expect(profile.GrantPowerup(PowerupCatalog.Current.Get("resupply")),"storage takes a Resupply");
            Expect(profile.GrantPowerup(PowerupCatalog.Current.Get("laser")),"storage takes a Laser");
            stasisWorld.modifiers.Clear();stasisWorld.modifiers.Add("depletion");WorldModifierRules.Apply(stasisWorld,WorldCatalog.Current);
            yield return OpenSetup(3);prep=FindAnyObjectByType<LevelPrepView>();
            yield return Click(prep,prep.ViewTab(SetupCollectionView.Powerups).transform,"Powerups tab");
            int resupplyTile=-1;laserTile=-1;
            for(int i=0;i<prep.PowerupTileIds.Count;i++){if(prep.PowerupTileIds[i]=="resupply")resupplyTile=i;if(prep.PowerupTileIds[i]=="laser")laserTile=i;}
            Expect(resupplyTile>=0 && laserTile>=0,"the list shows the stored Resupply and Laser");
            yield return ClickTab(prep,"Events");
            Expect(resupplyTile>=0 && prep.PowerupTiles[resupplyTile].gameObject.activeInHierarchy && !prep.PowerupTiles[laserTile].gameObject.activeInHierarchy,"the Events tab lists the Resupply, not the Laser");
            yield return Click(prep,prep.PowerupTiles[resupplyTile].transform,"Resupply tile");
            yield return ClickTab(prep,"Ammo");
            yield return Click(prep,prep.PowerupTiles[laserTile].transform,"Laser tile");
            Expect(prep.AssignedPowerups[0]=="resupply" && prep.AssignedPowerups[1]=="laser","the Resupply and the Laser go in the slots");
            CapturePrep(prep,"Resupply-setup.png");
            yield return Begin(prep);
            yield return FindAnyObjectByType<EcoSpherePrototype>().CheckResupply();
            yield return BackToSystem();

            // 2i. Choose two Orbits in setup, on a world with Ice Age, Smog and an Eclipse; in the level one passes a round without a shot.
            profile.Active.powerups.Clear();
            for(int i=0;i<2;i++)Expect(profile.GrantPowerup(PowerupCatalog.Current.Get("orbit")),"storage takes an Orbit");
            stasisWorld.modifiers.Clear();stasisWorld.modifiers.AddRange(new[]{"ice-age","smog","eclipse"});WorldModifierRules.Apply(stasisWorld,WorldCatalog.Current);
            yield return OpenSetup(3);prep=FindAnyObjectByType<LevelPrepView>();
            yield return Click(prep,prep.ViewTab(SetupCollectionView.Powerups).transform,"Powerups tab");
            yield return ClickTab(prep,"Events");
            Expect(prep.PowerupTileIds.Count==1 && prep.PowerupTileIds[0]=="orbit" && prep.PowerupTiles[0].gameObject.activeInHierarchy,"the Events tab lists the stored Orbits");
            Expect(prep.PowerupTiles[0].transform.Find("Rotating sphere/Orbiter") && prep.PowerupTiles[0].transform.Find("Rotating sphere/Icon"),"its tile shows the planet in front of the sun and moon");
            yield return Click(prep,prep.PowerupTiles[0].transform,"Orbit tile");
            yield return Click(prep,prep.PowerupTiles[0].transform,"Orbit tile");
            Expect(prep.AssignedPowerups[0]=="orbit" && prep.AssignedPowerups[1]=="orbit","both Orbits go in the slots");
            CapturePrep(prep,"Orbit-setup.png");
            yield return Begin(prep);
            yield return FindAnyObjectByType<EcoSpherePrototype>().CheckOrbit();
            yield return BackToSystem();

            // 2k. Choose a Wormhole in setup; in the level its portals carry a shot from above the cannon to the top for 3 rounds.
            profile.Active.powerups.Clear();Expect(profile.GrantPowerup(PowerupCatalog.Current.Get("wormhole")),"storage takes a Wormhole");
            stasisWorld.modifiers.Clear();WorldModifierRules.Apply(stasisWorld,WorldCatalog.Current);
            yield return OpenSetup(3);prep=FindAnyObjectByType<LevelPrepView>();
            yield return Click(prep,prep.ViewTab(SetupCollectionView.Powerups).transform,"Powerups tab");
            yield return ClickTab(prep,"Events");
            Expect(prep.PowerupTileIds.Count==1 && prep.PowerupTileIds[0]=="wormhole" && prep.PowerupTiles[0].gameObject.activeInHierarchy,"the Events tab lists the stored Wormhole");
            yield return Click(prep,prep.PowerupTiles[0].transform,"Wormhole tile");
            Expect(prep.AssignedPowerups[0]=="wormhole","the Wormhole goes in the first slot");
            CapturePrep(prep,"Wormhole-setup.png");
            yield return Begin(prep);
            yield return FindAnyObjectByType<EcoSpherePrototype>().CheckWormhole();
            yield return BackToSystem();

            // 2l. On a Starfall world the Wormhole can't be used.
            profile.Active.powerups.Clear();Expect(profile.GrantPowerup(PowerupCatalog.Current.Get("wormhole")),"storage takes a Wormhole");
            stasisWorld.modifiers.Clear();stasisWorld.modifiers.Add("starfall");WorldModifierRules.Apply(stasisWorld,WorldCatalog.Current);
            yield return OpenSetup(3);prep=FindAnyObjectByType<LevelPrepView>();
            yield return Click(prep,prep.ViewTab(SetupCollectionView.Powerups).transform,"Powerups tab");
            yield return ClickTab(prep,"Events");
            yield return Click(prep,prep.PowerupTiles[0].transform,"Wormhole tile");
            Expect(prep.AssignedPowerups[0]=="wormhole","the Wormhole goes in the first slot");
            yield return Begin(prep);
            yield return FindAnyObjectByType<EcoSpherePrototype>().CheckWormholeUnsuited();
            yield return BackToSystem();

            // 2m. Choose Illuminate in setup, on a world with Dark Matter, an Eclipse and Smog; in the level it lights the level for 3 rounds.
            profile.Active.powerups.Clear();Expect(profile.GrantPowerup(PowerupCatalog.Current.Get("illuminate")),"storage takes an Illuminate");
            stasisWorld.modifiers.Clear();stasisWorld.modifiers.AddRange(new[]{"dark-matter","eclipse","smog"});WorldModifierRules.Apply(stasisWorld,WorldCatalog.Current);
            yield return OpenSetup(3);prep=FindAnyObjectByType<LevelPrepView>();
            yield return Click(prep,prep.ViewTab(SetupCollectionView.Powerups).transform,"Powerups tab");
            yield return ClickTab(prep,"Events");
            Expect(prep.PowerupTileIds.Count==1 && prep.PowerupTileIds[0]=="illuminate" && prep.PowerupTiles[0].gameObject.activeInHierarchy,"the Events tab lists the stored Illuminate");
            yield return Click(prep,prep.PowerupTiles[0].transform,"Illuminate tile");
            Expect(prep.AssignedPowerups[0]=="illuminate","Illuminate goes in the first slot");
            CapturePrep(prep,"Illuminate-setup.png");
            yield return Begin(prep);
            yield return FindAnyObjectByType<EcoSpherePrototype>().CheckIlluminate();
            yield return BackToSystem();

            // 2n. Choose three Scopes in setup (the Gear tab), on a Dark Matter world; in the level they raise the targeting a step each.
            profile.Active.powerups.Clear();
            for(int i=0;i<3;i++)Expect(profile.GrantPowerup(PowerupCatalog.Current.Get("scope")),"storage takes a Scope");
            stasisWorld.modifiers.Clear();stasisWorld.modifiers.Add("dark-matter");WorldModifierRules.Apply(stasisWorld,WorldCatalog.Current);
            yield return OpenSetup(3);prep=FindAnyObjectByType<LevelPrepView>();
            yield return Click(prep,prep.ViewTab(SetupCollectionView.Powerups).transform,"Powerups tab");
            yield return ClickTab(prep,"Gear");
            Expect(prep.PowerupTileIds.Count==1 && prep.PowerupTileIds[0]=="scope" && prep.PowerupTiles[0].gameObject.activeInHierarchy,"the Gear tab lists the stored Scopes");
            for(int i=0;i<3;i++)yield return Click(prep,prep.PowerupTiles[0].transform,"Scope tile");
            Expect(prep.AssignedPowerups[0]=="scope" && prep.AssignedPowerups[1]=="scope" && prep.AssignedPowerups[2]=="scope","the three Scopes go in the slots");
            CapturePrep(prep,"Scope-setup.png");
            yield return Begin(prep);
            yield return FindAnyObjectByType<EcoSpherePrototype>().CheckScope();
            yield return BackToSystem();

            // 2o. Choose a Needle Shot and a Mirror Shot in setup (the Gear tab); in the level the needle shrinks the shot so it slips into
            // a gap in the cluster, and a Mirror Shot used in a later round of it fires two needle-sized copies.
            profile.Active.powerups.Clear();Expect(profile.GrantPowerup(PowerupCatalog.Current.Get("needle-shot")),"storage takes a Needle Shot");
            Expect(profile.GrantPowerup(PowerupCatalog.Current.Get("mirror-shot")),"storage takes a Mirror Shot");
            stasisWorld.modifiers.Clear();WorldModifierRules.Apply(stasisWorld,WorldCatalog.Current);
            yield return OpenSetup(3);prep=FindAnyObjectByType<LevelPrepView>();
            yield return Click(prep,prep.ViewTab(SetupCollectionView.Powerups).transform,"Powerups tab");
            yield return ClickTab(prep,"Gear");
            int needleTile=-1,copiesTile=-1;
            for(int i=0;i<prep.PowerupTileIds.Count;i++){if(prep.PowerupTileIds[i]=="needle-shot")needleTile=i;if(prep.PowerupTileIds[i]=="mirror-shot")copiesTile=i;}
            Expect(prep.PowerupTileIds.Count==2 && needleTile>=0 && copiesTile>=0 && prep.PowerupTiles[needleTile].gameObject.activeInHierarchy &&
                prep.PowerupTiles[copiesTile].gameObject.activeInHierarchy,"the Gear tab lists the stored Needle Shot and Mirror Shot");
            yield return Click(prep,prep.PowerupTiles[needleTile].transform,"Needle Shot tile");
            yield return Click(prep,prep.PowerupTiles[copiesTile].transform,"Mirror Shot tile");
            Expect(prep.AssignedPowerups[0]=="needle-shot" && prep.AssignedPowerups[1]=="mirror-shot","the Needle Shot goes in the first slot, the Mirror Shot in the second");
            CapturePrep(prep,"Needle-setup.png");
            yield return Begin(prep);
            yield return FindAnyObjectByType<EcoSpherePrototype>().CheckNeedleShot();
            yield return BackToSystem();

            // 2p. Choose Transmute in setup (the Gear tab); in the level each sphere a shot meets becomes the shot's type.
            profile.Active.powerups.Clear();Expect(profile.GrantPowerup(PowerupCatalog.Current.Get("transmute")),"storage takes a Transmute");
            stasisWorld.modifiers.Clear();stasisWorld.modifiers.AddRange(new[]{"smog","alien-infestation"});WorldModifierRules.Apply(stasisWorld,WorldCatalog.Current);
            yield return OpenSetup(3);prep=FindAnyObjectByType<LevelPrepView>();
            yield return Click(prep,prep.ViewTab(SetupCollectionView.Powerups).transform,"Powerups tab");
            yield return ClickTab(prep,"Gear");
            Expect(prep.PowerupTileIds.Count==1 && prep.PowerupTileIds[0]=="transmute" && prep.PowerupTiles[0].gameObject.activeInHierarchy,"the Gear tab lists the stored Transmute");
            yield return Click(prep,prep.PowerupTiles[0].transform,"Transmute tile");
            Expect(prep.AssignedPowerups[0]=="transmute","Transmute goes in the first slot");
            CapturePrep(prep,"Transmute-setup.png");
            yield return Begin(prep);
            yield return FindAnyObjectByType<EcoSpherePrototype>().CheckTransmute();
            yield return BackToSystem();

            // 2r. Choose the Magnetic Shot in setup (the Gear tab); in the level its shot is pulled toward its own type.
            profile.Active.powerups.Clear();Expect(profile.GrantPowerup(PowerupCatalog.Current.Get("magnetic-shot")),"storage takes a Magnetic Shot");
            stasisWorld.modifiers.Clear();WorldModifierRules.Apply(stasisWorld,WorldCatalog.Current);
            yield return OpenSetup(3);prep=FindAnyObjectByType<LevelPrepView>();
            yield return Click(prep,prep.ViewTab(SetupCollectionView.Powerups).transform,"Powerups tab");
            yield return ClickTab(prep,"Gear");
            Expect(prep.PowerupTileIds.Count==1 && prep.PowerupTileIds[0]=="magnetic-shot" && prep.PowerupTiles[0].gameObject.activeInHierarchy,"the Gear tab lists the stored Magnetic Shot");
            yield return Click(prep,prep.PowerupTiles[0].transform,"Magnetic Shot tile");
            Expect(prep.AssignedPowerups[0]=="magnetic-shot","the Magnetic Shot goes in the first slot");
            CapturePrep(prep,"Magnetic-setup.png");
            yield return Begin(prep);
            yield return FindAnyObjectByType<EcoSpherePrototype>().CheckMagneticShot();
            yield return BackToSystem();

            // 2q. Choose Amplify, Suppress and Siphon in setup (the Gear tab); in the level each changes the elements its shot earns.
            profile.Active.powerups.Clear();
            foreach(var id in new[]{"amplify","suppress","siphon"})Expect(profile.GrantPowerup(PowerupCatalog.Current.Get(id)),"storage takes "+id);
            stasisWorld.modifiers.Clear();WorldModifierRules.Apply(stasisWorld,WorldCatalog.Current);
            yield return OpenSetup(3);prep=FindAnyObjectByType<LevelPrepView>();
            yield return Click(prep,prep.ViewTab(SetupCollectionView.Powerups).transform,"Powerups tab");
            yield return ClickTab(prep,"Gear");
            Expect(prep.PowerupTileIds.Count==3,"the Gear tab lists the three stored element shots");
            foreach(var id in new[]{"amplify","suppress","siphon"})
            {
                int tile=-1;for(int t=0;t<prep.PowerupTileIds.Count;t++)if(prep.PowerupTileIds[t]==id)tile=t;
                Expect(tile>=0 && prep.PowerupTiles[tile].gameObject.activeInHierarchy,"the Gear tab lists "+id);
                yield return Click(prep,prep.PowerupTiles[tile].transform,id+" tile");
            }
            Expect(prep.AssignedPowerups[0]=="amplify" && prep.AssignedPowerups[1]=="suppress" && prep.AssignedPowerups[2]=="siphon","Amplify, Suppress and Siphon fill the first three slots");
            prep.ExpectTilesDescribed();   // each power-up's description beside its icon
            CapturePrep(prep,"ElementShots-setup.png");
            yield return Begin(prep);
            yield return FindAnyObjectByType<EcoSpherePrototype>().CheckElementShots();
            yield return BackToSystem();

            // 2j. Choose a Seed in setup, on a world with Smog and Ice Age; in the level its roots convert three spheres to the shot's type.
            profile.Active.powerups.Clear();Expect(profile.GrantPowerup(PowerupCatalog.Current.Get("seed")),"storage takes a Seed");
            stasisWorld.modifiers.Clear();stasisWorld.modifiers.AddRange(new[]{"smog","ice-age"});WorldModifierRules.Apply(stasisWorld,WorldCatalog.Current);
            yield return OpenSetup(3);prep=FindAnyObjectByType<LevelPrepView>();
            yield return Click(prep,prep.ViewTab(SetupCollectionView.Powerups).transform,"Powerups tab");
            yield return ClickTab(prep,"Gear");
            Expect(prep.PowerupTileIds.Count==1 && prep.PowerupTileIds[0]=="seed" && prep.PowerupTiles[0].gameObject.activeInHierarchy,"the Gear tab lists the stored Seed");
            yield return Click(prep,prep.PowerupTiles[0].transform,"Seed tile");
            Expect(prep.AssignedPowerups[0]=="seed","the Seed goes in the first slot");
            CapturePrep(prep,"Seed-setup.png");
            yield return Begin(prep);
            yield return FindAnyObjectByType<EcoSpherePrototype>().CheckSeed();
            yield return BackToSystem();
            stasisWorld.modifiers.Clear();stasisWorld.modifiers.AddRange(worldModifiers);WorldModifierRules.Apply(stasisWorld,WorldCatalog.Current);

            // 2c. Choose two Prismatic Shots in setup; in the level they match as any type or stay as wild cards.
            profile.Active.powerups.Clear();
            for(int i=0;i<2;i++)Expect(profile.GrantPowerup(PowerupCatalog.Current.Get("prismatic-shot")),"storage takes a Prismatic Shot");
            yield return OpenSetup(2);prep=FindAnyObjectByType<LevelPrepView>();
            yield return Click(prep,prep.ViewTab(SetupCollectionView.Powerups).transform,"Powerups tab");
            Expect(prep.PowerupTileIds.Count==1 && prep.PowerupTileIds[0]=="prismatic-shot","the list shows the stored Prismatic Shots");
            yield return Click(prep,prep.PowerupTiles[0].transform,"Prismatic Shot tile");
            yield return Click(prep,prep.PowerupTiles[0].transform,"Prismatic Shot tile");
            Expect(prep.AssignedPowerups[0]=="prismatic-shot" && prep.AssignedPowerups[1]=="prismatic-shot","both copies go in the first slots");
            CapturePrep(prep,"Prismatic-setup.png");
            yield return Begin(prep);
            yield return FindAnyObjectByType<EcoSpherePrototype>().CheckPrismatic();
            yield return BackToSystem();

            // 2d. Choose a Morph in setup; in the level it becomes the sphere it hits, or crumbles away beside power-ups alone.
            profile.Active.powerups.Clear();Expect(profile.GrantPowerup(PowerupCatalog.Current.Get("morph")),"storage takes a Morph");
            yield return OpenSetup(2);prep=FindAnyObjectByType<LevelPrepView>();
            yield return Click(prep,prep.ViewTab(SetupCollectionView.Powerups).transform,"Powerups tab");
            Expect(prep.PowerupTileIds.Count==1 && prep.PowerupTileIds[0]=="morph","the list shows the stored Morph");
            yield return Click(prep,prep.PowerupTiles[0].transform,"Morph tile");
            Expect(prep.AssignedPowerups[0]=="morph","the Morph goes in the first slot");
            CapturePrep(prep,"Morph-setup.png");
            yield return Begin(prep);
            yield return FindAnyObjectByType<EcoSpherePrototype>().CheckMorph();
            yield return BackToSystem();

            // 2f. Red dots for newly stored power-ups, cleared by real clicks.
            yield return CheckNewPowerupDots();

            // 3. Tools + Tools discovers a power-up slot upgrade (outside DEV), adding a slot; Results announces it as an upgrade.
            var settings=Resources.Load<DevelopmentSettings>("DevelopmentSettings");bool previousDev=settings.devModeEnabled;
            var tools=PowerupCatalog.Current.upgrades.Find(u=>u.first==ElementId.Tools);
            try
            {
                settings.devModeEnabled=false;profile.Active.unlockedUpgrades.Clear();
                Expect(profile.PowerupSlots()==1,"outside DEV a new player has one slot");
                // Storage: one slot per sphere with all its recipes found; a power-up earned with storage full is lost.
                profile.Active.powerups.Clear();
                int storage=profile.PowerupStorage;var laserPowerup=PowerupCatalog.Current.Get("laser");
                for(int i=0;i<storage;i++)Expect(profile.GrantPowerup(laserPowerup),"storage takes up to "+storage);
                Expect(!profile.GrantPowerup(laserPowerup) && profile.Powerups.Count==storage,"a power-up earned with storage full is lost");
                profile.Active.powerups.Clear();
                var totals=new double[ElementComposition.Capacity];totals[(int)ElementId.Tools]=900;totals[(int)ElementId.Fire]=100;
                var result=GameServices.Progress.Complete(3,1,-.02f,0,null,totals);
                Expect(result.anomalies.Contains(tools.id) && profile.Active.unlockedUpgrades.Contains(tools.id) && profile.PowerupSlots()==2,"a Tools-majority world discovers the slot upgrade and adds a slot");
                var again=GameServices.Progress.Complete(3,4,-.02f,0,null,totals);
                Expect(!again.anomalies.Contains(tools.id),"an upgrade is discovered only once");
                // Undiscovered again for the Results check: a fresh world discovers it and becomes the pending result.
                profile.Active.unlockedUpgrades.Remove(tools.id);
                result=GameServices.Progress.Complete(3,2,-.02f,0,null,totals);
                Expect(result.anomalies.Contains(tools.id),"the Results check needs a fresh discovery");
            }
            finally{settings.devModeEnabled=previousDev;}
            SceneManager.LoadScene("Results");yield return new WaitForSecondsRealtime(.6f);
            var results=FindAnyObjectByType<ResultsView>();
            float deadline=Time.realtimeSinceStartup+40;
            while(results.ShownAnomaly==null && Time.realtimeSinceStartup<deadline)
            {
                if(results.OkButton && results.OkButton.interactable && results.OkButton.gameObject.activeInHierarchy)results.OkButton.onClick.Invoke();
                yield return null;
            }
            Expect(results.ShownAnomaly==tools,"Results announces the slot upgrade");
            Expect(GameObject.Find("Anomaly title").GetComponent<TMPro.TMP_Text>().text=="Upgrade" && GameObject.Find("Anomaly image").GetComponent<UnityEngine.UI.Image>().sprite==tools.image &&
                GameObject.Find("Anomaly description").GetComponent<TMPro.TMP_Text>().text=="Additional Powerup Slot Added" && !GameObject.Find("Anomaly name"),
                "the panel is headed Upgrade, shows the power-up chamber, and reads Additional Powerup Slot Added beneath");
            Expect(results.AnomalyPlayCount==1,"the upgrade voice plays");
            yield return new WaitForSecondsRealtime(.4f);
            CaptureResults(results,"Powerup-upgrade.png");
            yield return PointerTestInput.ClickUI(results.View,results.AnomalyButton.transform,"the upgrade's Continue");
            yield return new WaitForSecondsRealtime(.5f);
            Expect(results.Settled && results.ContinueButton.interactable,"dismissing the upgrade unlocks Continue");

            // 4. Recipe circles: Mud + Lightning discovers Life (its first circle); later Mud + Spirit is a new recipe for owned
            // Life, announced on Results as "New Recipe Found" with its second circle filling.
            var life=SphereCatalog.Current.Get(SphereIds.Life);
            try
            {
                settings.devModeEnabled=false;
                profile.Active.unlockedSpheres.Remove(SphereIds.Life);profile.Active.foundRecipes.Clear();
                var totals=new double[ElementComposition.Capacity];totals[(int)ElementId.Mud]=600;totals[(int)ElementId.Lightning]=600;
                var first=GameServices.Progress.Complete(3,3,-.02f,0,null,totals);
                Expect(first.discoveryDetails.Exists(d=>d.sphereId==SphereIds.Life && d.kind==DiscoveryKind.Recipe) && RecipeProgress.GoldFilled(profile.Active,life)==1,"Mud + Lightning discovers Life and fills one circle");
                totals=new double[ElementComposition.Capacity];totals[(int)ElementId.Mud]=600;totals[(int)ElementId.Spirit]=600;
                var second=GameServices.Progress.Complete(3,0,-.02f,0,null,totals);
                Expect(second.discoveryDetails.Exists(d=>d.sphereId==SphereIds.Life && d.kind==DiscoveryKind.NewRecipe) && RecipeProgress.GoldFilled(profile.Active,life)==2,
                    "Mud + Spirit is a new recipe for owned Life and fills its second circle");
            }
            finally{settings.devModeEnabled=previousDev;}
            settings.devModeEnabled=false;   // before Results draws the circles: DEV shows every circle filled
            SceneManager.LoadScene("Results");yield return new WaitForSecondsRealtime(.6f);
            results=FindAnyObjectByType<ResultsView>();
            deadline=Time.realtimeSinceStartup+40;
            while(results.RevealPhase!=DiscoveryRevealPhase.Ready && Time.realtimeSinceStartup<deadline)yield return null;
            try
            {
                Expect(GameObject.Find("Discovery title").GetComponent<TMPro.TMP_Text>().text=="New Recipe Found" && results.RevealCircles.gameObject.activeSelf &&
                    results.RevealCircles.GoldCircles.Count==RecipeProgress.GoldCircles(life) && results.RevealCircles.FilledGold==2,"Results shows New Recipe Found with Life's circles filling to 2 (title '"+GameObject.Find("Discovery title").GetComponent<TMPro.TMP_Text>().text+
                    "', circles shown "+results.RevealCircles.gameObject.activeSelf+", "+results.RevealCircles.GoldCircles.Count+" of "+RecipeProgress.GoldCircles(life)+", filled "+results.RevealCircles.FilledGold+")");
                Expect(results.RevealCircles.Flares>=1,"the newly filled circle flares");
                Expect(results.LastAnnouncement==GameAudioSettings.Current.newRecipe && results.LastAnnouncement.name=="new-recipe","New Recipe Found announces with the new-recipe voice");
            }
            finally{settings.devModeEnabled=previousDev;}
            CaptureResults(results,"Recipe-circles-results.png");
            Debug.Log("ECOSPHERE_POWERUP_PASSED: recipe circles on setup tiles and Results (New Recipe Found); storage capped by completed spheres, extras lost; setup chooses them like spheres (View Powerups, category tabs, tiles and slots) by real clicks; firing spends one, unused stay stored; Tools + Tools adds a slot once, announced as an upgrade on Results");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }

        static void CaptureResults(ResultsView results,string file)
        {
            var camera=results.View;var target=new RenderTexture(900,1600,24);var previous=camera.targetTexture;camera.targetTexture=target;results.Reflow();
            Canvas.ForceUpdateCanvases();
            foreach(var preview in FindObjectsByType<SpherePreview>(FindObjectsSortMode.None))if(preview.PreviewCamera)preview.PreviewCamera.Render();
            camera.Render();var old=RenderTexture.active;RenderTexture.active=target;
            var pixels=new Texture2D(900,1600,TextureFormat.RGB24,false);pixels.ReadPixels(new Rect(0,0,900,1600),0,0);pixels.Apply();RenderTexture.active=old;
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.dataPath,"../Logs/"+file),pixels.EncodeToPNG());
            camera.targetTexture=previous;results.Reflow();target.Release();Destroy(target);Destroy(pixels);
        }
        static void CapturePrep(LevelPrepView prep,string file)
        {
            var camera=prep.PrepCamera;var target=new RenderTexture(900,1600,24);var previous=camera.targetTexture;camera.targetTexture=target;prep.Reflow();
            Canvas.ForceUpdateCanvases();
            foreach(var preview in FindObjectsByType<SpherePreview>(FindObjectsSortMode.None))if(preview.PreviewCamera)preview.PreviewCamera.Render();
            camera.Render();var old=RenderTexture.active;RenderTexture.active=target;
            var pixels=new Texture2D(900,1600,TextureFormat.RGB24,false);pixels.ReadPixels(new Rect(0,0,900,1600),0,0);pixels.Apply();RenderTexture.active=old;
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.dataPath,"../Logs/"+file),pixels.EncodeToPNG());
            camera.targetTexture=previous;prep.Reflow();target.Release();Destroy(target);Destroy(pixels);
        }
    }
}
