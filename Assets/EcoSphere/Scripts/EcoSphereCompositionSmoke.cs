using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        bool CompositionTesting => LaunchFlags.Has("-compositionSmoke");
        IEnumerator CompositionSmokeRun()
        {
            yield return new WaitForSeconds(.3f);
            void Expect(bool value,string message) { if (!value) throw new Exception("Composition: "+message); }
            // These checks are about the shared self line (ScoringSettings.selfMatchPercent). This scene is Genesis Alpha, whose own
            // line (WorldRules.selfPercent, 75%) would override it and which can't self-match yet (too few spheres owned), so use the
            // shared line with self-matches on here.
            preparedWorld.rules.selfPercent=0; composition.SelfMatchesEnabled=true;
            Expect(!displayedElements.Contains(ElementId.Stone),"unselected natural element has a channel");
            totals[(int)ElementId.Fire]=12; totals[(int)ElementId.Void]=12; totals[(int)ElementId.Stone]=1000;
            UpdateVisualizer();
            Expect(composition.Total==24 && !composition.IsLeading(ElementId.Stone) && !composition.CanSelfCombine(ElementId.Fire),"natural-only element diluted composition or entered standings");
            displayedElements.Clear();
            foreach (int id in new[] { SphereIds.Fire,SphereIds.Void,SphereIds.Sunlight,SphereIds.Stone }) IncludeElements(Definition(id));
            var duplicate = ScriptableObject.CreateInstance<SphereDefinition>(); duplicate.id=SphereIds.Ice;
            duplicate.contributions.Add(new ElementContribution(ElementId.Fire,2)); IncludeElements(duplicate); Destroy(duplicate);
            Array.Clear(totals,0,totals.Length);
            totals[(int)ElementId.Fire]=600; totals[(int)ElementId.Void]=250; totals[(int)ElementId.Sunlight]=100; totals[(int)ElementId.Stone]=50;
            visualizerScale=0;
            for (int i=0;i<shown.Length;i++) shown[i]=(float)totals[i];
            UpdateVisualizer(); yield return null;
            Expect(composition.Total==1000 && energyBars.Count==4,"shared elements must have one channel regardless of contribution weight or source");
            Expect(energyBars[0].Leading && !energyBars[3].Leading,"element flare did not follow its standings");
            for(int i=0;i<energyBars.Count;i++)Expect(energyBars[i].color==Catalog.ElementAppearance(displayedElements[i]).color,"bar did not use namesake color");
            Expect(!resourcePanel.Find("Source sphere"),"obsolete source-sphere labels remain");
            Expect(energyBars[0].SelfCombination && composition.CanSelfCombine(ElementId.Fire),"majority indicator");
            Expect(energyBars[0].SelfCombination && !energyBars[1].SelfCombination,"tinted background or incorrect self flare");
            Expect(energyBars[0].material==visualizerStyle.energyMaterial && resourceValues.Count==displayedElements.Count,"shared texture or steady value marker missing");
            Vector2 firstPosition=resourceValues[0].anchoredPosition;
            float firstHeight=energyBars[0].rectTransform.sizeDelta.y;
            Expect(Mathf.Abs(energyBars[0].rectTransform.sizeDelta.y/maximumBarHeight-.85f)<.04f,"leader must occupy about 85 percent of available height");
            float oldHeight=energyBars[0].rectTransform.sizeDelta.y;
            // A world without recipe discoveries (e.g. Genesis Beta) shows no flares or recipe guides.
            preparedWorld.rules.recipeDiscoveries=false; UpdateVisualizer();
            Expect(!energyBars.Exists(bar=>bar.Leading || bar.SelfCombination) && !selfLine.gameObject.activeSelf,"a world without recipes must suppress every flare and guide");
            preparedWorld.rules.recipeDiscoveries=true; composition.SelfMatchesEnabled=false; UpdateVisualizer();
            Expect(!energyBars.Exists(bar=>bar.SelfCombination) && energyBars[0].Leading && !selfLine.gameObject.activeSelf,"before self-matches unlock, the pair still flares but no self flare or line shows");
            composition.SelfMatchesEnabled=true;
            Expect(Mathf.Abs(energyBars[0].rectTransform.sizeDelta.y-oldHeight)<.1f,"disabling recipes must not shrink the visualizer");
            preparedWorld.rules.recipeDiscoveries=true; UpdateVisualizer();
            CaptureComposition("majority");
            yield return new WaitForSeconds(.5f); UpdateVisualizer();
            Expect(resourceValues[0].anchoredPosition==firstPosition && Mathf.Abs(energyBars[0].rectTransform.sizeDelta.y-firstHeight)<4.1f,"pulse moved the true value marker or exceeded its bound");
            CaptureComposition("majority-motion");
            totals[(int)ElementId.Fire]=60; totals[(int)ElementId.Void]=25; totals[(int)ElementId.Sunlight]=10; totals[(int)ElementId.Stone]=5;
            UpdateVisualizer();
            Expect(energyBars[0].Leading && energyBars[0].SelfCombination,"shares alone decide: a small total with a large share must flare");
            // The self-match line is a fixed share (ScoringSettings.selfMatchPercent, 40%); exactly at it is not a self-pair.
            double selfShare=composition.SelfPercent*10; // of a 1000-point total
            totals[(int)ElementId.Fire]=selfShare; totals[(int)ElementId.Void]=300; totals[(int)ElementId.Sunlight]=(1000-selfShare-300)*.5; totals[(int)ElementId.Stone]=(1000-selfShare-300)*.5; UpdateVisualizer();
            Expect(composition.ChannelCount==4 && !energyBars[0].SelfCombination && !composition.CanSelfCombine(ElementId.Fire),"exactly the self-match line retained the self marker");
            Expect(!composition.IsLeading(ElementId.Sunlight) && !composition.IsLeading(ElementId.Stone),"minority ingredients must not qualify through their rank");
            CaptureComposition("exact-half");
            totals[(int)ElementId.Stone]=101; UpdateVisualizer();
            Expect(!composition.IsLeading(ElementId.Stone) && !energyBars[2].Leading,"overtaking third must not bypass the recipe share rule");
            totals[(int)ElementId.Fire]=3000; totals[(int)ElementId.Void]=900; totals[(int)ElementId.Sunlight]=800; totals[(int)ElementId.Stone]=700;
            UpdateVisualizer();
            Expect(!energyBars[2].Leading && !energyBars[3].Leading,"ingredients under the recipe share must not flare even above the minimum");
            foreach (int groupCount in new[] { 4,5 })
            {
                displayedElements.Clear();
                int[] sources={SphereIds.Fire,SphereIds.Void,SphereIds.Sunlight,SphereIds.Ice,SphereIds.Stone};
                for(int group=0;group<groupCount;group++)
                {
                    var sample=ScriptableObject.CreateInstance<SphereDefinition>(); sample.id=sources[group];
                    for(int unit=0;unit<4;unit++)sample.contributions.Add(new ElementContribution((ElementId)(10+group*4+unit),1));
                    IncludeElements(sample); Destroy(sample);
                }
                UpdateVisualizer(); yield return null;
                for(int i=0;i<shown.Length;i++) shown[i]=(float)totals[i];
                UpdateVisualizer();
                Expect(energyBars.Count==groupCount*4,"dense distinct-element count");
                CaptureComposition("dense-"+(groupCount*4));
                for(int i=0;i<energyBars.Count;i++)
                {
                    RectTransform rect=energyBars[i].rectTransform;
                    Expect(rect.sizeDelta.x<=visualizerStyle.maximumBarWidth && rect.anchoredPosition.x-rect.sizeDelta.x*.5f>=-resourcePanel.sizeDelta.x*.5f+20 && rect.anchoredPosition.x+rect.sizeDelta.x*.5f<=resourcePanel.sizeDelta.x*.5f-20,"dense bar exceeded its panel or width limit");
                    if(i>0) Expect(rect.anchoredPosition.x-rect.sizeDelta.x*.5f>energyBars[i-1].rectTransform.anchoredPosition.x+energyBars[i-1].rectTransform.sizeDelta.x*.5f,"dense bars overlapped");
                }
            }
            var book=Catalog.recipeBook; var original=book.recipes; var scoring=ScoringSettings.Current; int ownedForSelf=scoring.selfMatchMinimumOwnedSpheres;
            try
            {
                scoring.selfMatchMinimumOwnedSpheres=0;   // completion's self-match gate follows the profile's owned spheres; open it here
                book.recipes=new List<ElementRecipe> { new ElementRecipe { first=ElementId.Fire,second=ElementId.Fire,output=Definition(SphereIds.Ice) } };
                var gains=new double[totals.Length]; gains[(int)ElementId.Fire]=400; gains[(int)ElementId.Void]=600;
                var equal=GameServices.Progress.Complete(9,0,-.02f,0,null,gains);
                Expect(!equal.discoveries.Contains(SphereIds.Ice),"a self-recipe unlocked exactly at the 40 percent line");
                gains[(int)ElementId.Fire]=401; gains[(int)ElementId.Void]=599;
                var majority=GameServices.Progress.Complete(9,1,-.02f,0,null,gains);
                Expect(majority.discoveries.Contains(SphereIds.Ice),"authored self-recipe did not unlock above 40 percent, as the second element");
                // Bonus points raise the saved score and stars but never change which recipes qualify.
                gains[(int)ElementId.Fire]=400; gains[(int)ElementId.Void]=600;
                var bonus=GameServices.Progress.Complete(9,2,-.02f,0,null,gains,null,0,300);
                Expect(bonus.world.score==1300 && WorldLevels.Get(9,2).highestScore==1300,"bonus points missing from the saved level score");
                Expect(!bonus.discoveries.Contains(SphereIds.Ice),"bonus points changed recipe eligibility");
            }
            finally { book.recipes=original; scoring.selfMatchMinimumOwnedSpheres=ownedForSelf; }
            Debug.Log("ECOSPHERE_COMPOSITION_SMOKE_PASSED: live highlights, percentages, duplicate channels, incumbent ties, fixed self-match line, locked self-matches and actual self-recipe unlock");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }
        void CaptureComposition(string name)
        {
            foreach (var size in new[] { new Vector2Int(900,1600),new Vector2Int(1600,900) })
            {
                var target=new RenderTexture(size.x,size.y,24); target.Create(); SetPreviewTarget(target); RenderPresentation();
                var old=RenderTexture.active; RenderTexture.active=target;
                var pixels=new Texture2D(size.x,size.y,TextureFormat.RGB24,false); pixels.ReadPixels(new Rect(0,0,size.x,size.y),0,0); pixels.Apply();
                File.WriteAllBytes(Path.Combine(Application.dataPath,"../Logs/Composition-"+name+"-"+size.x+"x"+size.y+".png"),pixels.EncodeToPNG());
                RenderTexture.active=old; SetPreviewTarget(null); target.Release(); Destroy(target); Destroy(pixels);
            }
        }
    }
}
