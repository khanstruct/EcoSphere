using UnityEngine;
namespace EcoSphere
{
    // The hive egg drawn over the core: its stage sprite (turning with the cluster) and, while open, two small red eyes
    // that stay upright on screen and blink every few seconds.
    public sealed class HiveEggVisual : MonoBehaviour
    {
        public Camera view;
        HiveModifierDefinition hive;
        SpriteRenderer egg;
        Transform eyes;
        System.Random random;
        float nextBlink,blinkUntil;
        static Sprite eyeSprite;
        public HiveCycle.Stage Shown {get;private set;}
        public bool EyesVisible=>eyes && eyes.gameObject.activeSelf;
        public bool Blinking=>Time.time<blinkUntil;
        public float EyeOpenness=>eyes ? eyes.localScale.y : 0;

        public void Initialize(HiveModifierDefinition definition,Camera camera,float width,int order,int seed)
        {
            hive=definition;view=camera;random=new System.Random(seed);
            egg=gameObject.AddComponent<SpriteRenderer>();egg.sortingOrder=order;
            egg.sprite=hive.closedEgg;
            transform.localScale=Vector3.one*width/(hive.closedEgg.bounds.size.x*hive.eggCanvasFraction);
            eyes=new GameObject("Hive eyes").transform;eyes.SetParent(transform,false);eyes.localPosition=new Vector3(0,0,-.01f);
            float eggWidth=hive.closedEgg.bounds.size.x*hive.eggCanvasFraction;
            foreach(float side in new[]{-1f,1f})
            {
                var eye=new GameObject("Hive eye").AddComponent<SpriteRenderer>();eye.transform.SetParent(eyes,false);
                eye.sprite=EyeSprite();eye.color=hive.eyeColor;eye.sortingOrder=order+1;
                eye.transform.localPosition=new Vector3(side*hive.eyeSpacing*.5f*eggWidth,0,0);
                eye.transform.localScale=Vector3.one*hive.eyeSize*eggWidth/eye.sprite.bounds.size.x;
            }
            ScheduleBlink();Show(HiveCycle.Stage.Closed);
        }

        public void Show(HiveCycle.Stage stage)
        {
            Shown=stage;egg.sprite=hive.EggFor(stage);
            eyes.gameObject.SetActive(stage==HiveCycle.Stage.Open);
        }

        void ScheduleBlink()=>nextBlink=Time.time+hive.blinkInterval*Mathf.Lerp(1-hive.blinkVariation,1+hive.blinkVariation,(float)random.NextDouble());

        void LateUpdate()
        {
            if(!hive)return;
            // The eyes stay level on screen while the egg turns with the cluster.
            eyes.rotation=view ? view.transform.rotation : Quaternion.identity;
            if(Time.time>=nextBlink){blinkUntil=Time.time+hive.blinkSeconds;ScheduleBlink();}
            float closed=Blinking ? Mathf.Sin(Mathf.Clamp01(1-(blinkUntil-Time.time)/hive.blinkSeconds)*Mathf.PI) : 0;
            eyes.localScale=new Vector3(1,Mathf.Max(.05f,1-closed),1);
        }

        // A soft glowing dot, made once (32px).
        static Sprite EyeSprite()
        {
            if(eyeSprite)return eyeSprite;
            const int size=32;var texture=new Texture2D(size,size,TextureFormat.RGBA32,false){name="Hive eye",wrapMode=TextureWrapMode.Clamp};
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float r=new Vector2(x+.5f-size*.5f,y+.5f-size*.5f).magnitude/(size*.5f);
                float core=1-Mathf.SmoothStep(.25f,.45f,r),glow=Mathf.Pow(Mathf.Clamp01(1-r),2)*.7f;
                // White, tinted by the eye colour: a solid pupil fading into a soft glow.
                texture.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(core+glow)));
            }
            texture.Apply();eyeSprite=Sprite.Create(texture,new Rect(0,0,size,size),new Vector2(.5f,.5f),size);
            return eyeSprite;
        }
    }
}
