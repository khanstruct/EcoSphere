using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        // Real clicks and a real shot on a world with Smog and Ice Age: setup put a Seed in the first slot.
        // 1. The roots' path rules (RootRules) on small boards: toward the core by default; drawn to a sphere of the seed's type two
        //    cells away, crossing it without converting; stopping at three conversions or when nothing is left to reach.
        // 2. Clicking the slot loads the Seed onto the cannon's ammo: the roots overlay wraps the loaded sphere, two spheres wide.
        // 3. A Fire shot lands below the core, beside an infested sphere, a snowball, a natural sphere and a Time Bomb (never
        //    converted) and a smog-covered Water sphere. Roots grow from it about a second a sphere, the roots loop playing, converting
        //    three Water spheres (the smog released, revealing its sphere) and passing over the others; the loop stops the moment they
        //    stop; then the Fire spheres match.
        internal IEnumerator CheckSeed()
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Seed: "+message);}
            const int F=SphereIds.Fire,W=SphereIds.Water,T=SphereIds.TimeBomb;
            var catalog=PowerupCatalog.Current;var seed=catalog.Get("seed");var profile=GameServices.Profile;
            int slot=Array.IndexOf(slotPowerups,"seed");
            Expect(slot>=0 && smog && iceAge && seed && seed.GrowsRoots,"setup's Seed is in a slot, on a world with Smog and Ice Age");

            // 1. The path rules.
            List<RootStep> Plan(Func<Vector2Int,bool> convertible,params (int x,int y,int type)[] cells)
            {
                var rules=new BoardRules();
                foreach(var c in cells)rules.Cells[new Vector2Int(c.x,c.y)]=c.type;
                return RootRules.Plan(rules,new Vector2Int(3,0),F,3,2,convertible);
            }
            string Path(List<RootStep> steps){var parts=new List<string>();foreach(var step in steps)parts.Add(step.Cell+(step.Converts?"":" crossed"));return string.Join(", ",parts);}
            bool Matches(List<RootStep> steps,params (int x,int y,bool converts)[] expected)
            {
                if(steps.Count!=expected.Length)return false;
                for(int i=0;i<steps.Count;i++)if(steps[i].Cell!=new Vector2Int(expected[i].x,expected[i].y) || steps[i].Converts!=expected[i].converts)return false;
                return true;
            }
            var any=new Func<Vector2Int,bool>(_=>true);
            var straight=Plan(any,(3,0,F),(2,0,W),(2,1,W),(3,-1,W),(1,0,W),(0,1,W));
            Expect(Matches(straight,(2,0,true),(1,0,true),(0,1,true)),"by default the roots head for the core and stop after three conversions: "+Path(straight));
            var drawn=Plan(any,(3,0,F),(2,0,W),(2,1,W),(3,-1,W),(1,0,W),(0,1,W),(3,-2,F),(2,-1,W),(1,-1,W));
            Expect(Matches(drawn,(3,-1,true),(3,-2,false),(2,-1,true),(1,0,true)),"a Fire sphere two cells away draws the roots, which cross it and go on toward the core: "+Path(drawn));
            var blocked=new HashSet<Vector2Int>{new Vector2Int(1,0)};
            var stopped=Plan(cell=>!blocked.Contains(cell),(3,0,F),(2,0,W),(1,0,W));
            Expect(Matches(stopped,(2,0,true)),"with nothing left to reach without going back, the roots stop: "+Path(stopped));

            // 2. Loading the Seed.
            while(!ready || projectile || armBusy)yield return null;
            yield return new WaitForSeconds(.4f);
            Expect(powerupSpheres[slot] && powerupSpheres[slot].GetComponent<SpriteRenderer>().sprite==seed.icon,"its slot shows the seedling");
            int stored=profile.PowerupCount("seed");
            yield return ClickWorld(powerupFrames[slot].transform.position);
            yield return null;
            Expect(PowerupLoaded && LoadedPowerupSlot==slot && LoadedRoots && LoadedRoots.transform.parent==loaded.transform,"clicking it puts the roots on the loaded sphere");
            var overlay=LoadedRoots.GetComponent<SpriteRenderer>();
            float width=overlay.transform.localScale.x*overlay.sprite.bounds.size.x;
            Expect(overlay.sprite==seed.rootsOverlay && Mathf.Abs(width-Radius*2*seed.rootsOverlayDiameters)<.01f && overlay.transform.localPosition.x==0 && overlay.transform.localPosition.y==0,
                "the roots overlay is "+seed.rootsOverlayDiameters+" spheres wide, centred on it ("+width+")");
            Expect(profile.PowerupCount("seed")==stored-1,"the Seed is spent from storage as it loads");

            // 3. The roots grow.
            // The shot lands at (1,-2), below the core (a shot clears aliens and smog beside it, so those wait along the roots' way).
            // Nearest the core the roots would take the Time Bomb, then the infested sphere, then the snowball: each is passed over.
            SetTestBoard("Seed test",(0,-1,T,false),(1,-1,W,false),(1,0,W,true),(2,-1,W,false),(2,0,W,false),(3,-1,W,false),(3,-2,W,false));
            var bombCell=new Vector2Int(0,-1);var infested=new Vector2Int(1,0);var smogged=new Vector2Int(2,-1);var snowball=new Vector2Int(2,0);var naturalCell=new Vector2Int(3,-1);
            board.Smogged.Add(smogged);CoverWithSmog(smogged,false);
            board.Snowballs.Add(snowball);FreezeIntoSnowball(snowball);
            var natural=new NaturalSpherePlacement{sphereId=W,cell=naturalCell};preparedWorld.naturalSpheres.Add(natural);
            var excluded=new[]{infested,snowball,bombCell,naturalCell};
            var standIn=catalog.Get("orbit").useSound;var loop=seed.rootsLoop;seed.rootsLoop=loop ? loop : standIn;   // seed-roots, or a stand-in until it is added
            int bursts=SmogBursts,grown=RootsGrown,converted=RootConversions;
            yield return AimRealShotAt(F,()=>coreSphere.transform.position);
            Expect(LoadedRoots && LoadedRoots.transform.parent==loaded.transform,"the roots follow the cannon's sphere");
            CaptureGameplay("Seed-loaded.png");
            yield return ClickToFire();
            while(projectile)yield return null;
            float start=Time.time;
            Expect(RootsGrowing && RootsGrown==grown+1,"the seeded shot grows roots as it attaches");
            Expect(levelAudio.Looping==seed.rootsLoop,"the roots loop plays while they grow");
            yield return new WaitForSeconds(seed.rootSecondsPerStep*1.5f);
            CaptureGameplay("Seed-growing.png");
            while(RootsGrowing){Expect(levelAudio.Looping==seed.rootsLoop,"the loop keeps playing while the roots grow");yield return null;}
            float seconds=Time.time-start;
            Expect(levelAudio.Looping==null,"the loop stops the moment the roots stop");
            int conversions=0;foreach(var step in LastRoots)if(step.Converts)conversions++;
            Expect(conversions==seed.rootConversions && RootConversions==converted+conversions,"the roots converted "+seed.rootConversions+" spheres: "+Path(new List<RootStep>(LastRoots)));
            Expect(Mathf.Abs(seconds-LastRoots.Count*seed.rootSecondsPerStep)<.35f,"about a second a sphere ("+seconds.ToString("0.00")+" s for "+LastRoots.Count+")");
            foreach(var cell in excluded)
                Expect(!new List<RootStep>(LastRoots).Exists(step=>step.Cell==cell) && board.Cells.ContainsKey(cell) && board.Cells[cell]!=F,
                    "the "+(cell==infested?"infested sphere":cell==snowball?"snowball":cell==bombCell?"Time Bomb":"natural sphere")+" is never converted");
            Expect(new List<RootStep>(LastRoots).Exists(step=>step.Cell==smogged) && SmogBursts>bursts && !board.Smogged.Contains(smogged),"the smog-covered sphere is converted and its smog released");
            Expect(lastMatch==conversions+1,"then the shot and its converted spheres match ("+lastMatch+")");
            yield return null;
            Expect(cluster.Find(RootsName)==null && !LoadedRoots,"the roots are gone when they stop");
            Expect(!PowerupLoaded && slotPowerups[slot]==null && powerupFrames[slot].sprite==catalog.emptySlot,"the Seed is used up");
            CaptureGameplay("Seed-after.png");
            seed.rootsLoop=loop;preparedWorld.naturalSpheres.Remove(natural);
            Debug.Log($"ECOSPHERE_SEED: roots grew {Path(new List<RootStep>(LastRoots))} in {seconds:0.00} s, past the infested, snowball, natural and Time Bomb spheres, then matched {lastMatch}");
        }
    }
}
