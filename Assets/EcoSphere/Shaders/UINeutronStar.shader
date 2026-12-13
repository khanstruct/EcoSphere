Shader "EcoSphere/UI/Neutron Star"
{
    // A small, spinning neutron star for a UI Image or a SpriteRenderer: the surface texture wrapped onto a turning globe,
    // a halo ring hugging it and two beams sweeping around it, both turning. At random moments the star (with its halo)
    // jumps larger for a fraction of a second and settles back. _Seed (set per view by SunView) keeps several neutron stars
    // on one screen from pulsing together. Colors and speeds come from the sun type's SunAppearance.
    Properties
    {
        [PerRendererData] _MainTex ("Sprite (unused)",2D)="white" {}
        _Color ("Tint",Color)=(1,1,1,1)
        _SurfaceTex ("Surface (equirectangular)",2D)="white" {}
        _HaloTex ("Halo ring",2D)="black" {}
        _BeamTex ("Beams",2D)="black" {}
        _DiscRadius ("Star radius (0-1 of image; the same property as the animated sun's disc)",Range(.05,.5))=.2
        _HaloInner ("Halo image's ring inner edge (0-1 of its half-width)",Range(.1,.9))=.375
        _HaloFit ("Where that edge sits (fraction of the star radius; under 1 tucks it under the limb)",Range(.7,1.1))=.9
        _BeamReach ("Beam length (0-1 of image)",Range(.2,1))=.98
        _BeamImageReach ("Beam image's tip (0-1 of its half-height)",Range(.2,1))=.9
        _CoreColor ("Surface tint",Color)=(1,1,1,1)
        _SurfaceColor ("Rim glow",Color)=(.6,.9,1,1)
        _CoronaColor ("Halo and beam tint",Color)=(1,1,1,1)
        _SpotColor ("Unused",Color)=(0,0,0,1)
        _SurfaceSpeed ("Spin (turns per second)",Float)=.12
        _CoronaSpeed ("Beam sweep (turns per second)",Float)=.08
        _HaloSpeed ("Halo turn (turns per second, opposite)",Float)=.03
        _SurfaceContrast ("Rim glow strength",Float)=1
        _CoronaStrength ("Beam strength",Float)=1.2
        _GlowStrength ("Halo strength",Float)=1
        _PulseScale ("Pulse size",Range(1,2))=1.35
        _PulseSeconds ("Pulse length (seconds)",Range(.05,1))=.22
        _PulseSlot ("Pulse slot (seconds)",Range(.1,5))=.5
        _PulseChance ("Chance of a pulse per slot",Range(0,1))=.3
        _Seed ("Per-view seed",Float)=0
        _StencilComp ("Stencil Comparison",Float)=8
        _Stencil ("Stencil ID",Float)=0
        _StencilOp ("Stencil Operation",Float)=0
        _StencilWriteMask ("Stencil Write Mask",Float)=255
        _StencilReadMask ("Stencil Read Mask",Float)=255
        _ColorMask ("Color Mask",Float)=15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip",Float)=0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            struct appdata {float4 vertex:POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
            struct v2f {float4 vertex:SV_POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;float2 localPosition:TEXCOORD1;};
            sampler2D _SurfaceTex,_HaloTex,_BeamTex;
            float4 _Color,_ClipRect,_CoreColor,_SurfaceColor,_CoronaColor;
            float _DiscRadius,_HaloInner,_HaloFit,_BeamReach,_BeamImageReach,_SurfaceSpeed,_CoronaSpeed,_HaloSpeed,_SurfaceContrast,_CoronaStrength,_GlowStrength;
            float _PulseScale,_PulseSeconds,_PulseSlot,_PulseChance,_Seed;
            static const float TAU=6.2831853,PI=3.1415927;

            v2f vert(appdata v)
            {
                v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.color=v.color*_Color;
                o.uv=v.uv;o.localPosition=v.vertex.xy;return o;
            }
            float2 Rotate(float2 p,float a){float s=sin(a),c=cos(a);return float2(c*p.x-s*p.y,s*p.x+c*p.y);}
            float Hash(float n){return frac(sin(n*12.9898+_Seed*78.233)*43758.5453);}
            // An image centred on the star, `extent` its half-width in image units (0-1), turned by `angle`; transparent outside.
            float4 Centered(sampler2D tex,float2 p,float extent,float angle)
            {
                float2 q=Rotate(p,angle)/extent;
                if(abs(q.x)>=1 || abs(q.y)>=1) return 0;
                return tex2Dlod(tex,float4(q*.5+.5,0,0));
            }
            // 0 most of the time; at random slots it jumps to 1 and eases back to 0 over _PulseSeconds.
            float Pulse(float t)
            {
                float time=t+_Seed*17.31;
                float slot=floor(time/_PulseSlot);
                if(Hash(slot)>=_PulseChance) return 0;
                float local=time-slot*_PulseSlot;
                float span=min(_PulseSeconds,_PulseSlot);
                return smoothstep(0,.025,local)*(1-smoothstep(span*.35,span,local));
            }

            half4 frag(v2f i):SV_Target
            {
                float t=_Time.y;
                float2 p=i.uv*2-1;
                float r=length(p);
                float pulse=Pulse(t);
                float radius=_DiscRadius*lerp(1,_PulseScale,pulse);

                // Beams sweep around behind the star; their gap is hidden by the disc.
                float4 beams=Centered(_BeamTex,p,_BeamReach/_BeamImageReach,-t*_CoronaSpeed*TAU);
                float3 rgb=beams.rgb*beams.a*_CoronaColor.rgb*_CoronaStrength;
                float alpha=0;

                // The halo hugs the star (its ring's inner edge just under the limb, so no dark seam shows), so it grows with a pulse.
                float4 halo=Centered(_HaloTex,p,radius*_HaloFit/_HaloInner,t*_HaloSpeed*TAU);
                rgb+=halo.rgb*halo.a*_CoronaColor.rgb*_GlowStrength*(1+pulse*.6);

                // The globe: the surface texture wrapped around a sphere turning about its vertical axis.
                float2 s=p/radius;
                float d=dot(s,s);
                if(d<1)
                {
                    float z=sqrt(1-d);
                    float u=frac(atan2(s.x,z)/TAU+.5+t*_SurfaceSpeed);
                    float v=asin(clamp(s.y,-1,1))/PI+.5;
                    float3 surface=tex2Dlod(_SurfaceTex,float4(u,v,0,0)).rgb*_CoreColor.rgb*(1+pulse*.35);
                    surface+=_SurfaceColor.rgb*pow(1-z,3)*_SurfaceContrast;          // bright rim
                    float edge=1-smoothstep(.96,1,sqrt(d));                         // soft limb, no hard pixel edge
                    rgb=lerp(rgb,surface,edge);
                    alpha=edge;
                }

                float edgeFade=1-smoothstep(.9,1,r);                                // radial, so no square edge shows
                half4 color=half4(rgb*edgeFade*i.color.rgb,alpha)*i.color.a;
                #ifdef UNITY_UI_CLIP_RECT
                color*=UnityGet2DClipping(i.localPosition,_ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a-.001);
                #endif
                return color;
            }
            ENDCG
        }
    }
}
