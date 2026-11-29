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
            Expect(standings.CanSelfCombine(ElementId.Fire) && standings.Percentage(ElementId.Fire)==60,"strict majority");
            totals[(int)ElementId.Stone]=15; standings.Update(totals,order);
            Expect(standings.Rank(ElementId.Water)==3 && standings.Rank(ElementId.Stone)==4,"incumbent third must retain a tie");
            totals[(int)ElementId.Stone]=16; standings.Update(totals,order);
            Expect(standings.Rank(ElementId.Stone)==3 && standings.Rank(ElementId.Water)==4,"strictly larger challenger must take third");
            totals[(int)ElementId.Water]=16; standings.Update(totals,order);
            Expect(standings.Rank(ElementId.Stone)==3,"new incumbent must retain a later tie");
            totals[(int)ElementId.Water]=17; standings.Update(totals,order);
            Expect(standings.Rank(ElementId.Water)==3,"overtaken incumbent must yield");
            Array.Clear(totals,0,totals.Length); totals[(int)ElementId.Fire]=500; totals[(int)ElementId.Void]=500;
            standings.Update(totals,order);
            Expect(!standings.CanSelfCombine(ElementId.Fire),"exactly 50 percent is not a self-pair");
            totals[(int)ElementId.Fire]=501; totals[(int)ElementId.Void]=499; standings.Update(totals,order);
            Expect(standings.CanSelfCombine(ElementId.Fire),"just over 50 percent must permit a self-pair");
            totals[(int)ElementId.Fire]=totals[(int)ElementId.Void]=int.MaxValue; standings.Update(totals,order);
            Expect(standings.Total==2L*int.MaxValue && !standings.CanSelfCombine(ElementId.Fire),"majority math must not overflow");
            // The pair rule: a world's two highest elements, each with at least the floor share, make its one pair recipe;
            // a clear majority also makes its self-pair, so both can unlock from one world.
            var scoring = ScoringSettings.Current; double floor = scoring.RecipeFloorPercent;   // 15% by default
            Array.Clear(totals,0,totals.Length);
            totals[(int)ElementId.Fire]=3000; totals[(int)ElementId.Void]=900; totals[(int)ElementId.Water]=800; totals[(int)ElementId.Stone]=700;
            standings.Update(totals,order);
            var possible = new[] { ElementId.Fire,ElementId.Void,ElementId.Water,ElementId.Stone }; int eligible=0;
            for (int i=0;i<possible.Length;i++) for (int j=i;j<possible.Length;j++)
                if (ElementRecipeBook.Qualifies(new ElementRecipe { first=possible[i],second=possible[j] },standings)) eligible++;
            Expect(eligible==2 && ElementRecipeBook.Qualifies(new ElementRecipe { first=ElementId.Fire,second=ElementId.Void },standings) &&
                ElementRecipeBook.Qualifies(new ElementRecipe { first=ElementId.Fire,second=ElementId.Fire },standings),"the top pair and the majority self-pair both qualify, nothing else");
            Expect(!ElementRecipeBook.Qualifies(new ElementRecipe { first=ElementId.Fire,second=ElementId.Stone },standings) &&
                !ElementRecipeBook.Qualifies(new ElementRecipe { first=ElementId.Void,second=ElementId.Water },standings),"only the two leaders make a pair");
            var fractional = new double[totals.Length];
            fractional[(int)ElementId.Fire]=500.25; fractional[(int)ElementId.Void]=499.75;
            standings.Update(fractional,order);
            Expect(standings.CanSelfCombine(ElementId.Fire),"fractional majority must not be truncated before ranking");
            Array.Clear(fractional,0,fractional.Length);
            fractional[(int)ElementId.Fire]=350; fractional[(int)ElementId.Void]=340; fractional[(int)ElementId.Water]=310;
            standings.Update(fractional,order);
            Expect(standings.IsLeading(ElementId.Fire) && standings.IsLeading(ElementId.Void) && !standings.IsLeading(ElementId.Water),"the top two lead; the third does not, however close");
            // No point minimum: tiny totals with the same shares qualify the same way.
            for (int i=0;i<fractional.Length;i++) fractional[i]/=1000;
            standings.Update(fractional,order);
            Expect(ElementRecipeBook.Qualifies(new ElementRecipe { first=ElementId.Fire,second=ElementId.Void },standings),"shares alone decide, whatever the point totals");
            fractional[(int)ElementId.Fire]=fractional[(int)ElementId.Void]=fractional[(int)ElementId.Water]=1;
            standings.Update(fractional,order);
            Expect(standings.IsLeading(ElementId.Fire) && standings.IsLeading(ElementId.Void) && !standings.IsLeading(ElementId.Water),"an equal split keeps the incumbents as leaders");
            // The floor: second place below it makes no pair (exactly the floor qualifies).
            Array.Clear(fractional,0,fractional.Length);
            fractional[(int)ElementId.Water]=100-floor-10; fractional[(int)ElementId.Fire]=floor; fractional[(int)ElementId.Void]=6; fractional[(int)ElementId.Stone]=4;
            standings.Update(fractional,order,4);
            Expect(standings.IsLeading(ElementId.Fire) && ElementRecipeBook.Qualifies(new ElementRecipe { first=ElementId.Water,second=ElementId.Fire },standings),"exactly the floor qualifies the second leader");
            fractional[(int)ElementId.Fire]=floor-.001; fractional[(int)ElementId.Water]+=.001; standings.Update(fractional,order,4);
            Expect(!standings.IsLeading(ElementId.Fire) && !ElementRecipeBook.Qualifies(new ElementRecipe { first=ElementId.Water,second=ElementId.Fire },standings) &&
                ElementRecipeBook.Qualifies(new ElementRecipe { first=ElementId.Water,second=ElementId.Water },standings),"below the floor the pair fails, while a dominant leader still self-pairs");
            double self4 = scoring.SelfPercent(4);    // 40% by default
            Array.Clear(fractional,0,fractional.Length);
            fractional[(int)ElementId.Fire]=self4; fractional[(int)ElementId.Void]=100-self4;
            standings.Update(fractional,order,4);
            Expect(!standings.CanSelfCombine(ElementId.Fire),"exactly the four-bar self threshold is not a self-pair");
            fractional[(int)ElementId.Fire]=self4+.01; fractional[(int)ElementId.Void]=100-self4-.01; standings.Update(fractional,order,4);
            Expect(standings.CanSelfCombine(ElementId.Fire) && standings.ChannelCount==4,"bars with zero points still count toward the threshold");
            standings.Update(fractional,order);
            Expect(standings.ChannelCount==2 && !standings.CanSelfCombine(ElementId.Fire),"without a bar count, only elements with points count");
            SphereCatalog.Current.Validate();
            Debug.Log("ECOSPHERE_ELEMENT_STANDINGS_CHECKS_PASSED "+checks+": distinct totals, stable incumbent ties, strict majority, overflow safety and shared recipe eligibility");
        }
        public static void ConfigureAndValidate() { SphereCatalogTools.Configure(); Validate(); }
        public static void Smoke()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(FirstTutorialTools.ScenePath);
            EditorApplication.isPlaying = true;
        }
    }
}
