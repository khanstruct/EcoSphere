using System;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    [Serializable] public struct ElementColorEntry { public ElementId element; public Color color; }

    [CreateAssetMenu(menuName = "EcoSphere/Sphere Catalog")]
    public sealed class SphereCatalog : ScriptableObject
    {
        public List<SphereDefinition> spheres = new List<SphereDefinition>();
        public ElementRecipeBook recipeBook;
        public int[] openingSpheres = { SphereIds.Fire, SphereIds.Void };
        [Tooltip("Colors for elements that spheres contribute but that have no namesake sphere yet. A namesake sphere's color always wins.")]
        public List<ElementColorEntry> elementColors = new List<ElementColorEntry>();
        static SphereCatalog current;
        Dictionary<int,SphereDefinition> byId;
        Dictionary<ElementId,SphereDefinition> byNamesake;
        List<SphereDefinition> indexedSpheres;
        int indexedCount=-1;
        int indexedIdentityRevision=-1;

        public static SphereCatalog Current
        {
            get
            {
                if (!current) current = Resources.Load<SphereCatalog>("SphereCatalog");
                if (!current) throw new InvalidOperationException("Missing SphereCatalog. Run EcoSphere/Configure Sphere Catalog.");
                return current;
            }
        }
        void OnEnable()=>InvalidateIndexes();
        void OnValidate()=>InvalidateIndexes();
        void OnDisable(){if(current==this)current=null;}
        public void InvalidateIndexes(){byId=null;byNamesake=null;indexedSpheres=null;indexedCount=-1;}
        void EnsureIndexes()
        {
            if(spheres==null)throw new InvalidOperationException(name+": missing spheres");
            if(byId!=null && ReferenceEquals(indexedSpheres,spheres) && indexedCount==spheres.Count && indexedIdentityRevision==SphereDefinition.IdentityRevision)return;
            var ids=new Dictionary<int,SphereDefinition>(spheres.Count);
            var namesakes=new Dictionary<ElementId,SphereDefinition>(spheres.Count);
            foreach(var sphere in spheres)
            {
                if(!sphere || !ids.TryAdd(sphere.id,sphere))throw new InvalidOperationException("Missing or duplicate sphere definition");
                if(!sphere.HasNamesake)continue;   // e.g. Forest: adds Plant but does not represent an element
                if(!Enum.IsDefined(typeof(ElementId),sphere.namesakeElement) || !namesakes.TryAdd(sphere.namesakeElement,sphere))
                    throw new InvalidOperationException(sphere.name+": missing or duplicate namesake element");
            }
            byId=ids;byNamesake=namesakes;indexedSpheres=spheres;indexedCount=spheres.Count;
            indexedIdentityRevision=SphereDefinition.IdentityRevision;
        }
        public bool TryGet(int id,out SphereDefinition sphere){EnsureIndexes();return byId.TryGetValue(id,out sphere);}
        public SphereDefinition Get(int id) => TryGet(id,out var sphere) ? sphere : throw new InvalidOperationException("Unknown sphere ID: "+id);
        public string ElementName(ElementId element)=>element.ToString();
        // A sphere's elements on one line for players, in its own order: "Sunlight ×2, Fire ×1". Its unallocated share (Null) isn't
        // an element and isn't listed; a sphere contributing nothing gives an empty line.
        public string ContributionLine(SphereDefinition sphere)
        {
            if(!sphere || !sphere.Contributes)return "";
            var parts=new System.Collections.Generic.List<string>();
            foreach(var entry in sphere.contributions)if(entry.amount>0)parts.Add(ElementName(entry.element)+" ×"+entry.amount);
            return string.Join(", ",parts);
        }
        // Whether a sphere counts as the same type as another: the same sphere, or either is a wildcard (the Prismatic Shot).
        public bool IsWildcard(int id)=>TryGet(id,out var sphere) && sphere.MatchesAnyType;
        public bool SameType(int a,int b)=>a==b || IsWildcard(a) || IsWildcard(b);
        // The order spheres are listed in for players (setup now, the collection screen later): alphabetical by
        // display name, case-insensitive; ties fall back to ID so the order is always stable.
        public int CompareForDisplay(int first,int second)
        {
            int byName=string.Compare(Get(first).displayName,Get(second).displayName,StringComparison.OrdinalIgnoreCase);
            return byName!=0 ? byName : first.CompareTo(second);
        }
        public SphereDefinition ElementAppearance(ElementId element)
        {
            EnsureIndexes();return byNamesake.TryGetValue(element,out var sphere) ? sphere : null;
        }
        // Visualizer/reveal color for an element: its namesake sphere's color, else an authored color for
        // elements that have no sphere yet, else the color of the sphere that contributes most of it.
        public Color ElementColor(ElementId element)
        {
            var canonical=ElementAppearance(element);
            if(canonical)return canonical.color;
            foreach(var entry in elementColors)if(entry.element==element)return entry.color;
            Color color=Color.white;float bestShare=0;
            foreach(var sphere in spheres)
                foreach(var contribution in sphere.contributions)
                    if(contribution.element==element && sphere.ContributionShare(contribution)>bestShare){bestShare=sphere.ContributionShare(contribution);color=sphere.color;}
            return color;
        }
        // The element's multicolor gradient, when its namesake sphere has one (Rainbow); otherwise null (use ElementColor).
        public Gradient ElementGradient(ElementId element)
        {
            var canonical=ElementAppearance(element);
            return canonical && canonical.HasGradient ? canonical.colorGradient : null;
        }
        public AudioClip ElementVoice(ElementId element)
        {
            var canonical=ElementAppearance(element);
            if(canonical && canonical.resourceVoice)return canonical.resourceVoice;
            // Until an element gets its own sphere, use the strongest existing representative voice.
            AudioClip voice=null;float bestShare=0;
            foreach(var sphere in spheres)
                foreach(var contribution in sphere.contributions)
                    if(contribution.element==element && sphere.resourceVoice)
                    {
                        float share=(float)contribution.amount/sphere.TotalContributionUnits;
                        if(share>bestShare){bestShare=share;voice=sphere.resourceVoice;}
                    }
            return voice;
        }
        public void Validate()
        {
            InvalidateIndexes();EnsureIndexes();
            foreach(var sphere in spheres)sphere.Validate();
            if(openingSpheres==null || openingSpheres.Length!=2 || openingSpheres[0]==openingSpheres[1])
                throw new InvalidOperationException("Opening level needs two distinct spheres");
            foreach(int id in openingSpheres)
                if(!Get(id).AmmoEligible || !Get(id).availableAtStart)throw new InvalidOperationException("Invalid opening sphere");
            var colored=new HashSet<ElementId>();
            foreach(var entry in elementColors)
                if(!Enum.IsDefined(typeof(ElementId),entry.element) || !colored.Add(entry.element) || entry.color.a<=0)
                    throw new InvalidOperationException("Element colors need distinct, valid elements and visible colors");
            if(!recipeBook)throw new InvalidOperationException("Missing recipe book");
            recipeBook.Validate();
            foreach(var recipe in recipeBook.recipes)
                if(Get(recipe.output.id)!=recipe.output)throw new InvalidOperationException("Recipe output is not the catalog's sphere definition");
        }
    }
}
