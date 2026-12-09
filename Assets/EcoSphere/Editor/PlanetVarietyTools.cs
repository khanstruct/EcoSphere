using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace EcoSphere.Editor
{
    // Secondary element effects (PlanetStatCatalog.SeedSecondaryEffects) and the Temperature/SurfaceWater responses that let them
    // add up. Configure seeds them into PlanetStatCatalog.asset without touching other tuning; Validate checks the spread of planet
    // types over random six-sphere loadouts from the real sphere catalog.
    public static class PlanetVarietyTools
    {
        static readonly PlanetStat[] TunedResponses={PlanetStat.Temperature,PlanetStat.SurfaceWater};
        public static void Configure()
        {
            var catalog=PlanetStatCatalog.Current;
            catalog.SeedSecondaryEffects();
            var defaults=PlanetStatCatalog.DefaultResponses();
            foreach(var stat in TunedResponses)
            {
                var authored=defaults.Find(x=>x.stat==stat);var response=catalog.responses.Find(x=>x.stat==stat);
                response.contributionForFullEffect=authored.contributionForFullEffect;response.negativeContributionForFullEffect=authored.negativeContributionForFullEffect;
            }
            catalog.NotifyChanged();EditorUtility.SetDirty(catalog);
            PlanetColorTools.Configure();   // reseeds every tint, including the secondary ones, saves and checks colors
            AssetDatabase.SaveAssets();
            Validate();
        }
        public static void Validate()
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Planet variety: "+message);}
            var catalog=PlanetStatCatalog.Current;
            foreach(var stat in TunedResponses)
            {
                var authored=PlanetStatCatalog.DefaultResponses().Find(x=>x.stat==stat);var response=catalog.responses.Find(x=>x.stat==stat);
                Expect(Mathf.Approximately(response.contributionForFullEffect,authored.contributionForFullEffect),stat+" response is not the authored default");
            }
            const int Worlds=4000;
            var spheres=PlanetVariety.ElementSpheres();var random=new System.Random(1);
            var types=new Dictionary<string,int>();int frozen=0,hot=0,ocean=0,wet=0,aurora=0,rainbow=0,moons=0,tinted=0;
            for(int i=0;i<Worlds;i++)
            {
                var stats=PlanetStatCalculator.Evaluate(PlanetVariety.Sample(random,spheres).totals);
                var type=PlanetVariety.Archetype(stats);types[type]=types.TryGetValue(type,out int n) ? n+1 : 1;
                if(stats.IceCoverage>.5f)frozen++;if(stats.TemperatureFahrenheit>110)hot++;
                if(stats.LiquidWater>.5f)ocean++;if(stats.LiquidWater>.15f)wet++;
                if(stats.Aurora>.1f)aurora++;if(stats.RainbowPotential>.05f)rainbow++;if(stats.Moons>=.1f)moons++;
                if(stats[PlanetColorTrait.Land].a>.15f || stats[PlanetColorTrait.Water].a>.15f)tinted++;
            }
            float Share(int count)=>count/(float)Worlds;
            var ranked=types.OrderByDescending(x=>x.Value).ToList();
            string summary=$"top {ranked[0].Key} {Share(ranked[0].Value):P0}; frozen {Share(frozen):P1}, hot {Share(hot):P1}, liquid water {Share(wet):P0}, oceans {Share(ocean):P1}, "+
                $"aurora {Share(aurora):P0}, rainbow {Share(rainbow):P0}, moons {Share(moons):P0}, tinted {Share(tinted):P0}; "+string.Join(", ",ranked.Take(8).Select(x=>x.Key+" "+Share(x.Value).ToString("P0")));
            Expect(Share(ranked[0].Value)<.35f,"one planet type dominates random loadouts: "+summary);
            Expect(ranked.Count(x=>Share(x.Value)>=.02f)>=8,"too few common planet types: "+summary);
            Expect(Share(frozen)>.01f && Share(hot)>.03f && Share(ocean)>.03f && Share(wet)>.2f,"climate and water extremes must occur without planning: "+summary);
            Expect(Share(aurora)>.1f && Share(rainbow)>.1f && Share(moons)>.05f && Share(tinted)>.2f,"secondary extras must show up often: "+summary);
            // Main elements stay dominant: a full sphere of the main source outweighs any one secondary element's sphere.
            float Heat(ElementId element)=>PlanetStatCalculator.Evaluate(Points((element,1000))).Temperature;
            Expect(Heat(ElementId.Sunlight)>=Heat(ElementId.Cactus) && Heat(ElementId.Fire)>Heat(ElementId.Industry) && Heat(ElementId.Ice)<Heat(ElementId.Void) && Heat(ElementId.Ice)<Heat(ElementId.Glacier),"main heat sources must lead their stat");
            // Half shares, beside Sound (no planet effect), so a pure world's saturation can't hide the order.
            float Water(ElementId element)=>PlanetStatCalculator.Evaluate(Points((element,500),(ElementId.Sound,500))).SurfaceWater;
            Expect(Water(ElementId.Water)>Water(ElementId.Island) && Water(ElementId.Water)>Water(ElementId.Fish) && Water(ElementId.Ocean)>Water(ElementId.Plankton),"main water sources must lead their stat");
            Debug.Log("ECOSPHERE_PLANET_VARIETY_PASSED: "+summary);
        }
        static double[] Points(params (ElementId element,double amount)[] parts)
        {
            var totals=new double[ElementComposition.Capacity];foreach(var part in parts)totals[(int)part.element]+=part.amount;return totals;
        }
        public static void Smoke(){EditorSceneManager.OpenScene(TestLevelTools.ScenePath);EditorApplication.isPlaying=true;}
        public static void ConfigureAndSmoke(){Configure();Smoke();}
        // Configure, then every planet data check the secondary effects and responses can affect; reports all failures at once.
        public static void ConfigureAndCheckAll()
        {
            Configure();
            var failures=new List<string>();
            foreach(var (name,check) in new (string,Action)[]{("stats",PlanetStatChecks.Validate),("responses",PlanetResponseTools.Validate),("colors",PlanetColorTools.Validate),
                ("foliage",FoliageTools.Configure),("clouds",CloudTools.Validate),("city lights",CityLightTools.Validate),("rainbows",PlanetRainbowTools.Validate),
                ("moons",PlanetMoonTools.Validate),("aurora",PlanetAuroraTools.Validate),("refactor",RefactorChecks.Validate)})
                try{check();}catch(Exception e){failures.Add(name+": "+e.Message);}
            if(failures.Count>0)throw new Exception("Planet checks failed:\n"+string.Join("\n",failures));
            Debug.Log("ECOSPHERE_PLANET_VARIETY_ALL_CHECKS_PASSED");
        }
    }
}
