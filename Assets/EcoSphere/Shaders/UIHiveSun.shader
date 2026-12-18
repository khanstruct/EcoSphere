Shader "EcoSphere/UI/Hive Sun"
{
    // The Brood World standing where a sun would: a lit sphere of dark rock and violet ribs that turns slowly (the surface and
    // its relief turn together under a fixed light), cavities that glow green and pulse on their own, and the animated sun's
    // turning corona around it. Drawn on a quad (UI Image or SpriteRenderer) like every sun, with the same disc (_DiscRadius),
    // so the System slot, the Galaxy map and the level's low arch treat it as any sun. Maps are equirectangular.
    // From SunAppearance: coronaColor tints the corona and rim, coreColor is the cavities' glow, surfaceSpeed is turns per second,
    // surfaceContrast scales the relief, and coronaSpeed / coronaStrength / glowStrength drive the corona as on a sun.
    Properties
    {
        [PerRendererData] _MainTex ("Sprite (unused)",2D)="white" {}
        _Color ("Tint",Color)=(1,1,1,1)
        _AlbedoTex ("Albedo (rock and ribs)",2D)="gray" {}
        _HeightTex ("Height (ribs raised, cavities low)",2D)="gray" {}
        _RoughnessTex ("Roughness (dark = glossy chitin)",2D)="white" {}
        _EmissionTex ("Emission mask (glowing cavities)",2D)="black" {}
        _PlasmaTex ("Plasma mask (tiling: corona flicker, pulse phases)",2D)="gray" {}
        _CoronaTex ("Corona mask",2D)="black" {}
        _CoreColor ("Cavity glow",Color)=(.55,1,.2,1)
        _SurfaceColor ("Unused (shared sun appearance)",Color)=(1,1,1,1)
        _SpotColor ("Unused (shared sun appearance)",Color)=(0,0,0,1)
        _CoronaColor ("Corona and rim",Color)=(.5,.92,.16,1)
        _DiscRadius ("Disc radius (0-1 of image)",Range(.2,.8))=.475
        _Eclipse ("Eclipse (0 none, 1 total: black body, corona only)",Range(0,1))=0
        _SurfaceSpeed ("Spin (turns per second)",Float)=.008
        _SurfaceContrast ("Relief strength",Float)=1
        _LightDirection ("Light direction (view space, toward the light)",Vector)=(-.45,.55,.7,0)
        _Ambient ("Ambient light",Range(0,1))=.16
        _Specular ("Specular on glossy chitin",Range(0,2))=.6
        _EmissionStrength ("Cavity glow strength",Range(0,4))=1.8
        _PulseSpeed ("Cavity pulse speed (radians per second)",Float)=1.6
        _CoronaSpeed ("Corona turn speed",Float)=.02
        _CoronaStrength ("Corona strength",Float)=1.2
        _GlowStrength ("Glow strength",Float)=.8
        _CoronaExtent ("Corona extent (1 = full mask)",Range(.1,1))=1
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
        // Premultiplied output, as the animated sun: the glow adds light over the starfield without a dark fringe.
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            struct appdata {float4 vertex:POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
            struct v2f {float4 vertex:SV_POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;float2 localPosition:TEXCOORD1;};
            sampler2D _AlbedoTex,_HeightTex,_RoughnessTex,_EmissionTex,_PlasmaTex,_CoronaTex;
            float4 _HeightTex_TexelSize;
            float4 _Color,_ClipRect,_CoreColor,_CoronaColor,_LightDirection;
            float _DiscRadius,_Eclipse,_SurfaceSpeed,_SurfaceContrast,_Ambient,_Specular,_EmissionStrength,_PulseSpeed;
            float _CoronaSpeed,_CoronaStrength,_GlowStrength,_CoronaExtent;

            v2f vert(appdata v)
            {
                v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.color=v.color*_Color;
                o.uv=v.uv;o.localPosition=v.vertex.xy;return o;
            }
            float2 Rotate(float2 p,float a){float s=sin(a),c=cos(a);return float2(c*p.x-s*p.y,s*p.x+c*p.y);}

            half4 frag(v2f i):SV_Target
            {
                const float TAU=6.2831853;
                float t=_Time.y;
                float2 p=i.uv*2-1;
                float r=length(p);

                // The sphere under this pixel, in view space (x right, y up, z toward the viewer).
                float2 s=p/_DiscRadius;
                float z=sqrt(saturate(1-dot(s,s)));
                float3 n=normalize(float3(s,z));
                float latitude=asin(clamp(n.y,-1,1));
                float viewLongitude=atan2(n.x,n.z);
                // The surface turns about the vertical axis; the light stays put, so ribs and their shading turn together.
                float u=frac(viewLongitude/TAU+.5+t*_SurfaceSpeed);
                float v=latitude/UNITY_PI+.5;
                float2 uv=float2(u,v);
                // Mip derivatives across the longitude seam: take the short way round so no line shows where u wraps.
                float2 dx=ddx(uv),dy=ddy(uv);dx.x-=round(dx.x);dy.x-=round(dy.x);

                float3 albedo=tex2Dgrad(_AlbedoTex,uv,dx,dy).rgb;
                float roughness=tex2Dgrad(_RoughnessTex,uv,dx,dy).r;
                float emission=tex2Dgrad(_EmissionTex,uv,dx,dy).r;
                // Relief: the height map's slope tilts the normal along the surface's east and north directions.
                float2 texel=_HeightTex_TexelSize.xy*1.5;
                float he=tex2Dgrad(_HeightTex,uv+float2(texel.x,0),dx,dy).r,hw=tex2Dgrad(_HeightTex,uv-float2(texel.x,0),dx,dy).r;
                float hn=tex2Dgrad(_HeightTex,uv+float2(0,texel.y),dx,dy).r,hs=tex2Dgrad(_HeightTex,uv-float2(0,texel.y),dx,dy).r;
                float3 east=float3(cos(viewLongitude),0,-sin(viewLongitude));
                float3 north=normalize(cross(n,east));
                float3 bumped=normalize(n-_SurfaceContrast*((he-hw)*east+(hn-hs)*north)*2);

                float3 light=normalize(_LightDirection.xyz);
                float diffuse=saturate(dot(bumped,light));
                float3 halfway=normalize(light+float3(0,0,1));
                float gloss=1-roughness;
                float specular=pow(saturate(dot(bumped,halfway)),lerp(6,48,gloss))*gloss*_Specular*step(0,dot(n,light));
                float3 surface=albedo*(_Ambient+diffuse*(1-_Ambient))+specular*float3(.85,.75,1);
                // Each cavity pulses on its own: the pulse phase follows a slow noise across the surface.
                float phase=tex2Dgrad(_PlasmaTex,uv*float2(2,1),dx*float2(2,1),dy*float2(2,1)).r*TAU*2;
                float pulse=.45+.55*(.5+.5*sin(t*_PulseSpeed+phase));
                surface+=_CoreColor.rgb*emission*_EmissionStrength*pulse;
                surface*=lerp(.5,1,pow(z,.35));                   // the limb falls into shadow
                surface+=_CoronaColor.rgb*pow(1-z,5)*.6;          // a thin hive-green rim
                float disc=1-smoothstep(_DiscRadius-.006,_DiscRadius+.004,r);

                // Corona and glow as the animated sun draws them, around the disc.
                float2 cp=r>.0001 ? p/r*(_DiscRadius+max(r-_DiscRadius,0)/_CoronaExtent) : p;
                float c1=tex2D(_CoronaTex,Rotate(cp,t*_CoronaSpeed)*.5+.5).r;
                float c2=tex2D(_CoronaTex,Rotate(cp,-t*_CoronaSpeed*.7)*.5*1.02+.5).r;
                float2 dir=r>.0001 ? p/r : float2(0,1);
                float flicker=tex2D(_PlasmaTex,p*.7-dir*t*_CoronaSpeed*3).r;
                float corona=(c1*.6+c2*.4)*lerp(.55,1.45,flicker);
                float outside=smoothstep(_DiscRadius-.012,_DiscRadius+.006,r);
                float glow=exp(-max(r-_DiscRadius,0)*9/_CoronaExtent)*_GlowStrength;
                float edgeFade=1-smoothstep(.62,.98,r);
                float3 halo=_CoronaColor.rgb*(corona*_CoronaStrength+glow)*outside*edgeFade;

                float3 rgb=surface*disc*(1-_Eclipse)+halo;
                half4 color=half4(rgb*i.color.rgb,disc)*i.color.a;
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
