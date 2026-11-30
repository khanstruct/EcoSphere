using UnityEngine;

namespace EcoSphere
{
    // One shared 256px alpha halo for gameplay spheres and their UI preview stages.
    public static class SphereGlow
    {
        // One shared halo per width (1 = the standard thin rim; wider spreads it softly outward), built once at 256px.
        static readonly System.Collections.Generic.Dictionary<float,Sprite> sprites=new System.Collections.Generic.Dictionary<float,Sprite>();
        static Sprite Halo(float width)
        {
            width=Mathf.Max(1,width);
            if(sprites.TryGetValue(width,out var cached) && cached)return cached;
            var texture=new Texture2D(256,256,TextureFormat.RGBA32,false) { name="Shared sphere halo x"+width,hideFlags=HideFlags.HideAndDontSave,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear };
            for(int y=0;y<256;y++)for(int x=0;x<256;x++)
            {
                float radius=new Vector2((x+.5f)/128-1,(y+.5f)/128-1).magnitude;
                // Inside the rim the falloff stays tight (the sphere covers it); outside it spreads with the width.
                float distance=(radius-.78f)/(.065f*(radius>.78f ? width : 1));
                float alpha=Mathf.Exp(-distance*distance*1.5f)*Mathf.Clamp01((1-radius)*20);
                texture.SetPixel(x,y,new Color(1,1,1,alpha));
            }
            texture.Apply(false,true);
            var made=Sprite.Create(texture,new Rect(0,0,256,256),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
            made.hideFlags=HideFlags.HideAndDontSave; sprites[width]=made; return made;
        }
        // A sphere's own glow (Void, Lava, Obsidian…), shown wherever the sphere is drawn.
        public static Transform Create(Transform parent,SphereDefinition definition,float sphereDiameter,int layer)
            =>definition ? Create(parent,definition.glowColor,definition.glowStrength,sphereDiameter,layer) : null;
        // Any halo in the shared style, e.g. a freed sphere's glow (see SphereDefinition.freedGlowColor).
        public static Transform Create(Transform parent,Color tint,float strength,float sphereDiameter,int layer,string name="Sphere glow",float width=1)
        {
            if(strength<=0)return null;
            var glow=new GameObject(name); glow.layer=layer;
            glow.transform.SetParent(parent,false); glow.transform.localPosition=new Vector3(0,0,.03f);
            var halo=Halo(width); var renderer=glow.AddComponent<SpriteRenderer>(); renderer.sprite=halo; renderer.sortingOrder=2;
            Color color=tint; color.a*=strength; renderer.color=color;
            glow.transform.localScale=Vector3.one*sphereDiameter/(.78f*halo.bounds.size.x);
            return glow.transform;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            foreach(var halo in sprites.Values)if(halo){var texture=halo.texture;Object.Destroy(halo);if(texture)Object.Destroy(texture);}
            sprites.Clear();
        }
    }
}
