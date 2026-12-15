using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        // Real clicks and real shots: setup put Amplify, Suppress and Siphon in the first three slots. Each round the same small
        // board: two Voids below the core in a Water cluster, and a Void shot (a sphere with its own glow) matching them.
        // 1. Without a power-up: the elements the match earns (the baseline); the loaded Void wears its own glow.
        // 2. Each power-up in turn: clicking it asks nothing and lasts one shot, spent from storage; the loaded Void glows in the
        //    power-up's colour in place of its own glow, and so does the shot in flight. The same match then earns twice the
        //    baseline (Amplify), nothing (Suppress) or takes it away (Siphon: with one element's total below what it takes, that
        //    total stops at zero). Points are as usual. Then the power-up has ended, and the next loaded Void has its own glow back.
        internal IEnumerator CheckElementShots()
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Element shots: "+message);}
            const int W=SphereIds.Water,V=SphereIds.Void;
            var profile=GameServices.Profile;var ids=new[]{"amplify","suppress","siphon"};
            for(int i=0;i<ids.Length;i++)Expect(slotPowerups[i]==ids[i],"setup's "+ids[i]+" is in slot "+(i+1));
            Expect(Definition(V).glowStrength>0,"Void has a glow of its own");
            IEnumerator Reset()
            {
                while(!ready || projectile || armBusy || ringTurn!=null)yield return null;
                rotationDegrees=0;yield return null;
                SetTestBoard("Element shot test",(0,-1,V,false),(1,-1,V,false),(-1,0,W,false),(1,0,W,false),(-1,1,W,false),(0,1,W,false),(-1,-1,W,false),(2,-1,W,false));
                yield return null;
            }
            Transform OwnGlow(GameObject sphere)=>sphere.GetComponent<SphereAppearance>().glow;
            double[] Snapshot()=>(double[])Elements.Totals.Clone();
            // One Void shot at the Voids; the elements it changed, element by element.
            double[] delta=null;int scored=0;
            IEnumerator Shoot(PowerupDefinition glowing,string capture)
            {
                yield return AimRealShot(V,new Vector2Int(0,-1));yield return null;
                if(glowing)
                {
                    var glow=AmmoGlowOn(loaded);
                    Expect(glow && glow.parent==loaded.transform && glow.name==AmmoGlowName && glow.gameObject.activeInHierarchy,glowing.displayName+": the loaded Void glows");
                    var shown=glow.GetComponent<SpriteRenderer>().color;
                    Expect(Mathf.Abs(shown.r-glowing.ammoGlowColor.r)<.01f && Mathf.Abs(shown.g-glowing.ammoGlowColor.g)<.01f && Mathf.Abs(shown.b-glowing.ammoGlowColor.b)<.01f,glowing.displayName+": in its colour");
                    Expect(OwnGlow(loaded) && !OwnGlow(loaded).gameObject.activeSelf,glowing.displayName+": its own glow is replaced, not added to");
                    CaptureGameplay(capture);
                }
                else Expect(!AmmoGlowOn(loaded) && OwnGlow(loaded) && OwnGlow(loaded).gameObject.activeSelf,"the loaded Void wears its own glow");
                var before=Snapshot();int scoreBefore=score;
                yield return ClickToFire();yield return null;
                if(glowing && projectile)Expect(AmmoGlowOn(projectile),glowing.displayName+": the shot glows in flight");
                while(projectile)yield return null;
                while(!ready)yield return null;
                Expect(lastMatch>=3,"the Void shot matched the Voids ("+lastMatch+")");
                var after=Snapshot();delta=new double[after.Length];
                for(int e=0;e<after.Length;e++)delta[e]=after[e]-before[e];
                scored=score-scoreBefore;
            }
            bool Near(double a,double b)=>Math.Abs(a-b)<1e-6*Math.Max(1,Math.Abs(b));

            // 1. The baseline.
            yield return Reset();
            yield return Shoot(null,null);
            var baseline=delta;int baseScore=scored;var earned=new List<int>();
            Expect(levelAudio.LastResolveClip==levelAudio.match,"the plain match plays the usual match sound");
            for(int e=0;e<baseline.Length;e++)if(baseline[e]>0)earned.Add(e);
            Expect(earned.Count>0 && baseScore>0,"the plain match earns elements and points");

            // 2. Each power-up.
            for(int i=0;i<ids.Length;i++)
            {
                var powerup=PowerupCatalog.Current.Get(ids[i]);
                yield return Reset();
                int held=profile.PowerupCount(ids[i]);
                yield return ClickWorld(powerupFrames[i].transform.position);yield return null;
                Expect(!LevelPopupOpen && TurnsLeftIn(i)==1 && profile.PowerupCount(ids[i])==held-1,powerup.displayName+": clicking it asks nothing; it lasts one shot, spent from storage");
                double[] start=null;
                if(powerup.elementFactor<0)   // Siphon: one element below what it takes, the others well above
                {
                    for(int k=0;k<earned.Count;k++)Elements.Totals[earned[k]]=k==0 ? baseline[earned[k]]*.5 : baseline[earned[k]]*3;
                    start=Snapshot();
                }
                yield return Shoot(powerup,"ElementShot-"+ids[i]+".png");
                Expect(powerup.resolveSound && levelAudio.LastResolveClip==powerup.resolveSound,powerup.displayName+": its match plays "+(powerup.resolveSound?powerup.resolveSound.name:"its sound")+" instead of the match sound");
                for(int e=0;e<baseline.Length;e++)
                {
                    double expected=baseline[e]*powerup.elementFactor;
                    if(start!=null && start[e]+expected<0)expected=-start[e];   // stops at zero
                    Expect(Near(delta[e],expected),powerup.displayName+": element "+(ElementId)e+" changed by "+delta[e]+", expected "+expected);
                }
                if(start!=null)Expect(Elements.Totals[earned[0]]==0,"Siphon: the total below what it takes stops at zero");
                Expect(scored==baseScore,powerup.displayName+": points as usual ("+scored+")");
                Expect(slotPowerups[i]==null && ShotElementFactor==1 && !LastingWith(p=>p.ChangesElements),powerup.displayName+": it has ended with its shot");
                Expect(loaded && !AmmoGlowOn(loaded) && (!OwnGlow(loaded) || OwnGlow(loaded).gameObject.activeSelf),powerup.displayName+": the next loaded sphere has no power-up glow");
                yield return AimRealShotAt(V,()=>cluster.TransformPoint(BoardRules.Position(new Vector2Int(0,-1))));yield return null;   // the Voids are gone
                Expect(!AmmoGlowOn(loaded) && OwnGlow(loaded) && OwnGlow(loaded).gameObject.activeSelf,powerup.displayName+": a Void loaded after it wears its own glow");
            }
            Debug.Log("ECOSPHERE_ELEMENT_SHOTS: Amplify, Suppress and Siphon (one shot each, no prompt) glowed the loaded Void green, yellow and purple in place of its own glow; "+
                "the same match earned twice, none and minus its elements (an element's total stopping at zero), points unchanged; each ended with its shot");
        }
    }
}
