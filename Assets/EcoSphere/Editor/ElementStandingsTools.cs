using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace EcoSphere.Editor
{
    public static class ElementStandingsTools
    {
        [MenuItem("EcoSphere/Validate Element Standings")]
        public static void Validate()
        {
            int checks = 0;
            void Expect(bool value,string message) { if (!value) throw new Exception("Element standings: "+message); checks++; }
            var totals = new int[Enum.GetValues(typeof(ElementId)).Length];
            var standings = new ElementStandings();
            var order = new[] { ElementId.Fire,ElementId.Void,ElementId.Water,ElementId.Stone,ElementId.Fire };
            standings.Update(totals,order);
            Expect(standings.Total == 0 && standings.Ranked.Count == 0 && !standings.CanSelfCombine(ElementId.Fire),"zero resources must not produce leaders or self-pairs");
            totals[(int)ElementId.Fire]=60; totals[(int)ElementId.Void]=25; totals[(int)ElementId.Water]=15;
            standings.Update(totals,order);
            Expect(standings.Total == 100 && standings.Rank(ElementId.Fire)==1 && standings.Rank(ElementId.Water)==3,"unique element totals/ranks");
            Expect(standings.CanSelfCombine(ElementId.Fire) && standings.Percentage(ElementId.Fire)==60,"over the self-match line");
            totals[(int)ElementId.Stone]=15; standings.Update(totals,order);
            Expect(standings.Rank(ElementId.Water)==3 && standings.Rank(ElementId.Stone)==4,"incumbent third must retain a tie");
            totals[(int)ElementId.Stone]=16; standings.Update(totals,order);
            Expect(standings.Rank(ElementId.Stone)==3 && standings.Rank(ElementId.Water)==4,"strictly larger challenger must take third");
            totals[(int)ElementId.Water]=16; standings.Update(totals,order);
            Expect(standings.Rank(ElementId.Stone)==3,"new incumbent must retain a later tie");
            totals[(int)ElementId.Water]=17; standings.Update(totals,order);
            Expect(standings.Rank(ElementId.Water)==3,"overtaken incumbent must yield");
            // The self-match line is a fixed share (ScoringSettings.selfMatchPercent, 40%): strictly above it, an element combines with itself.
            var scoring = ScoringSettings.Current; double self = scoring.SelfPercent;
            Array.Clear(totals,0,totals.Length); totals[(int)ElementId.Fire]=(int)(self*10); totals[(int)ElementId.Void]=1000-(int)(self*10);
            standings.Update(totals,order);
            Expect(!standings.CanSelfCombine(ElementId.Fire) && standings.CanSelfCombine(ElementId.Void),"exactly the self-match line is not a self-pair; above it is");
            totals[(int)ElementId.Fire]=(int)(self*10)+1; totals[(int)ElementId.Void]=1000-(int)(self*10)-1; standings.Update(totals,order);
            Expect(standings.CanSelfCombine(ElementId.Fire) && standings.CanSelfCombine(ElementId.Void),"two elements over the line both self-match (up to two per level)");
            totals[(int)ElementId.Fire]=totals[(int)ElementId.Void]=int.MaxValue; standings.Update(totals,order);
            Expect(standings.Total==2L*int.MaxValue && standings.CanSelfCombine(ElementId.Fire),"self-match math must not overflow");
            // The pair rule: a world's two highest elements always make its one pair, whatever their shares (no floor, no fallback);
            // self-pairs over the line unlock alongside it.
            Array.Clear(totals,0,totals.Length);
            totals[(int)ElementId.Fire]=3000; totals[(int)ElementId.Void]=900; totals[(int)ElementId.Water]=800; totals[(int)ElementId.Stone]=700;
            standings.Update(totals,order);
            var possible = new[] { ElementId.Fire,ElementId.Void,ElementId.Water,ElementId.Stone }; int eligible=0;
            for (int i=0;i<possible.Length;i++) for (int j=i;j<possible.Length;j++)
                if (ElementRecipeBook.Qualifies(new ElementRecipe { first=possible[i],second=possible[j] },standings)) eligible++;
            Expect(eligible==2 && ElementRecipeBook.Qualifies(new ElementRecipe { first=ElementId.Fire,second=ElementId.Void },standings) &&
                ElementRecipeBook.Qualifies(new ElementRecipe { first=ElementId.Fire,second=ElementId.Fire },standings),"the top pair and the self-pair over the line both qualify, nothing else");
            Expect(!ElementRecipeBook.Qualifies(new ElementRecipe { first=ElementId.Fire,second=ElementId.Stone },standings) &&
                !ElementRecipeBook.Qualifies(new ElementRecipe { first=ElementId.Void,second=ElementId.Water },standings),"only the two leaders make a pair");
            var fractional = new double[totals.Length];
            fractional[(int)ElementId.Fire]=self*10+.25; fractional[(int)ElementId.Void]=1000-self*10-.25;
            standings.Update(fractional,order);
            Expect(standings.CanSelfCombine(ElementId.Fire),"a fractional share over the line must not be truncated before ranking");
            Array.Clear(fractional,0,fractional.Length);
            fractional[(int)ElementId.Fire]=350; fractional[(int)ElementId.Void]=340; fractional[(int)ElementId.Water]=310;
            standings.Update(fractional,order);
            Expect(standings.IsLeading(ElementId.Fire) && standings.IsLeading(ElementId.Void) && !standings.IsLeading(ElementId.Water),"the top two lead; the third does not, however close");
            Expect(!standings.CanSelfCombine(ElementId.Fire),"nothing over the line, no self-pair");
            // No point minimum: tiny totals with the same shares qualify the same way.
            for (int i=0;i<fractional.Length;i++) fractional[i]/=1000;
            standings.Update(fractional,order);
            Expect(ElementRecipeBook.Qualifies(new ElementRecipe { first=ElementId.Fire,second=ElementId.Void },standings),"shares alone decide, whatever the point totals");
            fractional[(int)ElementId.Fire]=fractional[(int)ElementId.Void]=fractional[(int)ElementId.Water]=1;
            standings.Update(fractional,order);
            Expect(standings.IsLeading(ElementId.Fire) && standings.IsLeading(ElementId.Void) && !standings.IsLeading(ElementId.Water),"an equal split keeps the incumbents as leaders");
            // No floor: however small the second element's share, the top two make the pair.
            Array.Clear(fractional,0,fractional.Length);
            fractional[(int)ElementId.Water]=89; fractional[(int)ElementId.Fire]=5; fractional[(int)ElementId.Void]=4; fractional[(int)ElementId.Stone]=2;
            standings.Update(fractional,order,4);
            Expect(standings.IsLeading(ElementId.Fire) && ElementRecipeBook.Qualifies(new ElementRecipe { first=ElementId.Water,second=ElementId.Fire },standings) &&
                ElementRecipeBook.Qualifies(new ElementRecipe { first=ElementId.Water,second=ElementId.Water },standings) &&
                !ElementRecipeBook.Qualifies(new ElementRecipe { first=ElementId.Water,second=ElementId.Void },standings),"a 5% second leader still makes the pair, and nothing falls back to third");
            // One element alone has no pair.
            Array.Clear(fractional,0,fractional.Length); fractional[(int)ElementId.Fire]=100; standings.Update(fractional,order);
            Expect(!standings.IsLeading(ElementId.Void) && !ElementRecipeBook.Qualifies(new ElementRecipe { first=ElementId.Fire,second=ElementId.Void },standings),"an element with no points never leads");
            // Before self-matches unlock (too few spheres owned), only the pair combines.
            Array.Clear(fractional,0,fractional.Length); fractional[(int)ElementId.Fire]=70; fractional[(int)ElementId.Void]=30;
            var locked = new ElementStandings { SelfMatchesEnabled = false }; locked.Update(fractional,order);
            Expect(!locked.CanSelfCombine(ElementId.Fire) && ElementRecipeBook.Qualifies(new ElementRecipe { first=ElementId.Fire,second=ElementId.Void },locked),"locked self-matches leave the pair");
            Expect(!scoring.SelfMatchesUnlocked(scoring.selfMatchMinimumOwnedSpheres-1) && scoring.SelfMatchesUnlocked(scoring.selfMatchMinimumOwnedSpheres),"self-matches unlock at the owned-sphere minimum");
            // At most maximumSelfMatches per level, the highest first, even under a low world line.
            Array.Clear(fractional,0,fractional.Length); fractional[(int)ElementId.Fire]=31; fractional[(int)ElementId.Void]=30; fractional[(int)ElementId.Water]=29; fractional[(int)ElementId.Stone]=10;
            var low = new ElementStandings { SelfPercentOverride = 20 }; low.Update(fractional,order);
            int selfPairs=0; foreach (var element in possible) if (low.CanSelfCombine(element)) selfPairs++;
            Expect(selfPairs==scoring.maximumSelfMatches && low.CanSelfCombine(ElementId.Fire) && !low.CanSelfCombine(ElementId.Water),"no more than the maximum self-matches, the highest first");
            SphereCatalog.Current.Validate();
            Debug.Log("ECOSPHERE_ELEMENT_STANDINGS_CHECKS_PASSED "+checks+": distinct totals, stable incumbent ties, fixed self-match line, top-two pairs without a floor, locked and capped self-matches");
        }
        public static void ConfigureAndValidate() { SphereCatalogTools.Configure(); Validate(); }
        public static void Smoke()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(FirstTutorialTools.ScenePath);
            EditorApplication.isPlaying = true;
        }
    }
}
