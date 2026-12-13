using System;
using UnityEditor;
using UnityEngine;
namespace EcoSphere.Editor
{
    // The planetary ring material, its art, and checks on the Dust profile that draws it and the elements that tint it.
    // The ring art is the one runtime texture allowed past 256px (the user authorized it to keep the thin bands sharp): up to RingMaxSize.
    public static class PlanetRingTools
    {
        const string MaterialPath="Assets/EcoSphere/Art/Planets/planet-ring.mat";
        const string TexturePath="Assets/EcoSphere/Art/Planets/planetary-ring-grayscale-v1.png";
        public const int RingMaxSize=2048;
        public const string ArtMarker="/Planets/planetary-ring-";   // GameArtImportRules: the authorized size exception and flat-art import
        static Texture2D ImportRing()
        {
            // GameArtImportRules sets its import (size exception, clamped, unrounded); reimporting applies it.
            var importer=(TextureImporter)AssetImporter.GetAtPath(TexturePath) ?? throw new Exception("Missing ring art "+TexturePath);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
        }
        // Where the art's band starts and ends along its middle row, as a share of the half-width.
        static (float inner,float outer) MeasureBand()
        {
            var bytes=System.IO.File.ReadAllBytes(TexturePath);var art=new Texture2D(2,2);art.LoadImage(bytes);
            try
            {
                int y=art.height/2,half=art.width/2,first=-1,last=-1;
                for(int x=half;x<art.width;x++)if(art.GetPixel(x,y).a>.04f){if(first<0)first=x-half;last=x-half;}
                if(first<0)throw new Exception("The ring art has no band");
                return (first/(float)half,last/(float)half);
            }
            finally{UnityEngine.Object.DestroyImmediate(art);}
        }
        public static void Configure()
        {
            var shader=Shader.Find("EcoSphere/Planet Ring");
            if(!shader || ShaderUtil.ShaderHasError(shader))throw new Exception("Planet ring shader failed");
            var material=AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if(!material){material=new Material(shader){name="Planet ring"};AssetDatabase.CreateAsset(material,MaterialPath);}
            material.shader=shader;material.SetTexture("_MainTex",ImportRing());
            EditorUtility.SetDirty(material);
            var style=PlanetVisualStyle.Current;style.ringMaterial=material;
            (style.ringInnerFraction,style.ringOuterFraction)=MeasureBand();
            EditorUtility.SetDirty(style);
            AssetDatabase.SaveAssets();
            Validate();
        }
        public static void Validate()
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Planet ring: "+message);}
            var style=PlanetVisualStyle.Current;
            Expect(style.ringMaterial && style.ringMaterial.shader.name=="EcoSphere/Planet Ring","the ring material must use the ring shader");
            var art=style.ringMaterial.GetTexture("_MainTex");
            Expect(art && art.name=="planetary-ring-grayscale-v1" && art.wrapModeU==TextureWrapMode.Clamp && art.wrapModeV==TextureWrapMode.Clamp,"the ring material must wear the clamped ring art");
            Expect(GameArtImportRules.MaxSize(TexturePath)==RingMaxSize,"the ring art's size exception must be registered in GameArtImportRules");
            Expect(Mathf.Max(art.width,art.height)<=RingMaxSize && Mathf.Max(art.width,art.height)>256,"the ring art keeps its full size (over 256px, at most "+RingMaxSize+"): "+art.width+"px");
            Expect(style.ringInnerFraction>0 && style.ringOuterFraction>style.ringInnerFraction,"the ring band must be measured from the art");
            Expect(.5f*style.ringSize*style.ringInnerFraction>.55f,"the ring's inner edge must clear the globe and its atmosphere");
            Expect(style.ringTiltDegrees.x>=20 && style.ringTiltDegrees.y<=80 && style.ringTiltDegrees.x<=style.ringTiltDegrees.y,"the ring must never be seen edge-on or quite face-on");
            Expect(style.ringFullAt>0 && style.ringOpacity>0 && style.ringAppearSeconds>=2,"the ring must fade in slowly");
            // Every seed's orientation stays within the tilt range: the ring's face always shows the camera at least cos(max tilt).
            for(int seed=-500;seed<500;seed+=7)
            {
                float facing=Mathf.Abs(Vector3.Dot(PlanetRing.OrientationFor(seed,style)*Vector3.back,Vector3.back));
                Expect(facing>=Mathf.Cos(style.ringTiltDegrees.y*Mathf.Deg2Rad)-1e-4f && facing<=Mathf.Cos(style.ringTiltDegrees.x*Mathf.Deg2Rad)+1e-4f,"seed "+seed+" tilts the ring out of range");
            }
            PlanetStats Sample(params (ElementId element,double points)[] parts)
            {
                var totals=new double[ElementComposition.Capacity];foreach(var part in parts)totals[(int)part.element]=part.points;
                return PlanetStatCalculator.Evaluate(totals);
            }
            var catalog=PlanetStatCatalog.Current;
            foreach(var profile in catalog.elements)
                Expect(profile.effects.Exists(e=>e.stat==PlanetStat.Ring && e.amount>0)==(profile.element==ElementId.Dust),"only Dust draws the ring ("+profile.element+")");
            Expect(Sample((ElementId.Stone,2000)).Ring==0,"a world without Dust has no ring");
            var dust=Sample((ElementId.Dust,250),(ElementId.Stone,1750));
            Expect(dust.Ring>.15f && dust.Ring<style.ringFullAt*1.2f,"one Dust sphere among four shows a partial ring ("+dust.Ring+")");
            foreach(var profile in catalog.elements)
                Expect(profile.effects.Exists(e=>e.stat==PlanetStat.RingVisibility && e.amount>0)==(profile.element==ElementId.Gravity),"only Gravity makes the ring more visible ("+profile.element+")");
            Expect(Sample((ElementId.Gravity,1000),(ElementId.Stone,1000)).Ring==0,"Gravity alone draws no ring");
            var gravity=Sample((ElementId.Dust,250),(ElementId.Gravity,500),(ElementId.Stone,1250));
            float Opacity(PlanetStats stats)=>Mathf.Clamp01(stats.Ring*(1+stats.RingVisibility*style.ringVisibilityBoost)/style.ringFullAt);
            Expect(gravity.RingVisibility>0 && Opacity(gravity)>Opacity(dust)*1.3f,"Gravity makes a Dust ring more visible ("+Opacity(dust)+" -> "+Opacity(gravity)+")");
            var dustTint=dust.AppliedTint(PlanetColorTrait.Ring);
            Expect(dustTint.a>0 && dustTint.b>dustTint.g && dustTint.r>dustTint.g && Mathf.Min(dustTint.r,dustTint.g,dustTint.b)>.75f,"Dust tints the ring a pale purple ("+dustTint+")");
            var cloudsBefore=Sample((ElementId.Stone,1000),(ElementId.Air,1000));var cloudsAfter=Sample((ElementId.Stone,750),(ElementId.Air,1000),(ElementId.Dust,250));
            Expect(cloudsAfter[PlanetStat.CloudDarkness]>cloudsBefore[PlanetStat.CloudDarkness] && cloudsAfter[PlanetStat.CloudCover]>cloudsBefore[PlanetStat.CloudCover]-1e-4f,"Dust must darken the clouds and add a little cover");
            Color Ring(ElementId element)=>Sample((ElementId.Dust,600),(element,600),(ElementId.Stone,800)).AppliedTint(PlanetColorTrait.Ring);
            var ice=Ring(ElementId.Ice);var fire=Ring(ElementId.Fire);var plasma=Ring(ElementId.Plasma);var sun=Ring(ElementId.Sunlight);
            Expect(ice.b>=ice.r && ice.b>dustTint.b-1e-3f && ice.g>dustTint.g,"Ice turns the ring blue-white ("+ice+")");
            Expect(fire.r>fire.g+.2f && fire.r>fire.b+.2f && plasma.r>plasma.g+.2f && plasma.r>plasma.b+.2f,"Fire and Plasma turn the ring red ("+fire+", "+plasma+")");
            Expect(sun.r>sun.g && sun.g>sun.b+.1f,"Sunlight turns the ring orange ("+sun+")");
            Debug.Log("ECOSPHERE_PLANET_RING_DATA_PASSED: ring material and "+art.width+"px art, band "+style.ringInnerFraction.ToString("0.00")+"-"+style.ringOuterFraction.ToString("0.00")+
                ", tilts "+style.ringTiltDegrees+", one Dust sphere of four gives Ring "+dust.Ring.ToString("0.00")+"; Dust purple, Ice blue-white, Fire/Plasma red, Sunlight orange");
        }
    }
}
