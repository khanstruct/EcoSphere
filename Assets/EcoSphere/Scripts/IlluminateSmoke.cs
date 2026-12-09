using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        // Real clicks and real shots on a world with Dark Matter, an Eclipse and Smog: setup put Illuminate in the first slot.
        // 1. Its slot shows the bulb off; there is no targeting line and the spheres under smog are hidden.
        // 2. Clicking it asks nothing: the illuminate sound plays and the bulb lights, 3 rounds left. The targeting line is back
        //    (normal, no more) and the spheres under smog show through a haze: their clouds behind them, billowing out around them,
        //    and the dense smog still over them, thinned.
        // 3. Shots go on: the eclipse's blind turn comes but the screen stays light.
        // 4. After the third round the deluminate sound plays and it leaves its slot: no targeting line, the smog covers its spheres again.
        internal IEnumerator CheckIlluminate()
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Illuminate: "+message);}
            const int W=SphereIds.Water,V=SphereIds.Void,F=SphereIds.Fire,I=SphereIds.Ice;
            var catalog=PowerupCatalog.Current;var illuminate=catalog.Get("illuminate");var profile=GameServices.Profile;
            int slot=Array.IndexOf(slotPowerups,"illuminate");
            Expect(slot>=0 && illuminate && smog && eclipse && worldTargeting==TargetingLevel.None,"setup's Illuminate is in a slot, on a world with Dark Matter, an Eclipse and Smog");
            while(!ready || projectile || armBusy)yield return null;
            yield return new WaitForSeconds(.4f);
            rotationDegrees=0;

            // 1. Before.
            SetTestBoard("Illuminate test",(1,0,W,false),(0,1,F,false),(-1,1,I,false),(-1,0,W,false),(0,-1,W,false),(1,-1,W,false));
            var covered=new[]{new Vector2Int(0,1),new Vector2Int(-1,1)};
            foreach(var cell in covered){board.Smogged.Add(cell);CoverWithSmog(cell,false);}
            yield return null;
            bool Shows(Vector2Int cell)=>visuals[cell].GetComponent<SphereAppearance>().surface.GetComponent<Renderer>().enabled;
            Expect(powerupSpheres[slot].GetComponent<SpriteRenderer>().sprite==illuminate.icon && illuminate.icon.texture.name=="illuminate-off-v1","its slot shows the bulb off");
            Expect(Targeting==TargetingLevel.None && !aim.enabled,"Dark Matter: no targeting line");
            foreach(var cell in covered)Expect(!Shows(cell),"the sphere under smog at "+cell+" is hidden");
            CaptureGameplay("Illuminate-before.png");

            // 2. Lit.
            int stored=profile.PowerupCount("illuminate");
            var played=new List<AudioClip>();levelAudio.EffectPlayed+=played.Add;
            yield return ClickWorld(powerupFrames[slot].transform.position);
            Expect(!LevelPopupOpen && played.Contains(illuminate.useSound) && illuminate.useSound.name=="illuminate","clicking it asks nothing; the illuminate sound plays");
            Expect(powerupSpheres[slot].GetComponent<SpriteRenderer>().sprite==illuminate.activeIcon && illuminate.activeIcon.texture.name=="illuminate-on-v1","the bulb lights");
            Expect(TurnsLeftIn(slot)==illuminate.activeTurns && profile.PowerupCount("illuminate")==stored-1,"it lasts "+illuminate.activeTurns+" rounds, spent from storage");
            Expect(Targeting==TargetingLevel.Normal,"the targeting line is back to normal");
            yield return new WaitForSeconds(smog.revealSeconds+.15f);
            Expect(aim.enabled,"the targeting line shows");
            foreach(var cell in covered)
            {
                var cover=smogCovers[cell];
                var clouds=Array.FindAll(cover.GetComponentsInChildren<SpriteRenderer>(),part=>part!=cover.Dense);
                Expect(Shows(cell) && cover.Revealing,"the sphere under smog at "+cell+" shows");
                var surface=visuals[cell].GetComponent<SphereAppearance>().surface.GetComponent<Renderer>();
                Expect(Mathf.Abs(cover.HazeOf(surface)-smog.revealedDensity)<.02f,"through a haze: its colours drawn "+smog.revealedDensity*100+"% toward the smog's ("+cover.HazeOf(surface).ToString("0.00")+")");
                Expect(clouds.Length>0 && Array.TrueForAll(clouds,cloud=>cloud.enabled && cloud.color.a>.5f && cloud.sortingOrder<4 && cloud.transform.position.z>visuals[cell].transform.position.z),
                    "its clouds are behind it, drawn under its icon");
                Expect(cover.Dense.sortingOrder>=SmogOrder && cover.transform.position.z<visuals[cell].transform.position.z && Mathf.Abs(cover.Dense.color.a-smog.baseColor.a*smog.revealedDensity)<.01f,
                    "the dense smog stays over it at "+smog.revealedDensity*100+"% ("+cover.Dense.color.a.ToString("0.00")+")");
            }
            CaptureGameplay("Illuminate-lit.png");

            // 3. The eclipse holds off.
            bool blindAndLight=false;
            foreach(int type in new[]{V,F})
            {
                yield return RealShotAt(type,()=>coreSphere.transform.position);
                while(!ready && !complete && !failed)yield return null;
                yield return new WaitForSeconds(eclipse.fadeSeconds+.1f);
                Expect(!complete && !failed,"the level goes on");
                Expect(EclipseBlind==eclipse.IsBlind(LevelRounds),"the eclipse's cycle counts on");
                if(EclipseBlind){Expect(EclipseDarkness==0 && !eclipseShade.enabled,"its blind turn comes but the screen stays light");blindAndLight=true;CaptureGameplay("Illuminate-eclipse.png");}
                foreach(var cell in covered)if(board.Smogged.Contains(cell))Expect(Shows(cell),"spheres under smog keep showing");
            }
            Expect(blindAndLight && TurnsLeftIn(slot)==1,"an eclipse turn passed in the light; 1 round left");

            // 4. It ends.
            played.Clear();
            yield return RealShotAt(V,()=>coreSphere.transform.position);
            while(!ready && !complete && !failed)yield return null;
            Expect(played.Contains(illuminate.endSound) && illuminate.endSound.name=="deluminate","after the third round the deluminate sound plays");
            Expect(slotPowerups[slot]==null && TurnsLeftIn(slot)==0 && powerupFrames[slot].sprite==catalog.emptySlot,"and it leaves its slot");
            Expect(Targeting==TargetingLevel.None,"the targeting line goes again");
            yield return new WaitForSeconds(smog.revealSeconds+.15f);
            Expect(!aim.enabled,"no targeting line");
            foreach(var cell in covered)if(board.Smogged.Contains(cell))Expect(!Shows(cell) && Mathf.Approximately(smogCovers[cell].Dense.color.a,smog.baseColor.a) && smogCovers[cell].HazeOf(visuals[cell].GetComponent<SphereAppearance>().surface.GetComponent<Renderer>())==0,
                "the smog covers its sphere again, its colours restored underneath");
            levelAudio.EffectPlayed-=played.Add;
            Debug.Log("ECOSPHERE_ILLUMINATE: the bulb lit for 3 rounds: the targeting line came back, smogged spheres showed with their smog behind them, an eclipse turn stayed light; then it went dark again");
        }
    }
}
