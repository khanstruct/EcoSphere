Shader "EcoSphere/Planet Aurora"
{
    // An irregular ring of curtains around a (slightly tilted) magnetic pole, drawn on a transparent shell just above the
    // planet. The curtain mask wraps around the pole: its bright lower edge sits on the equatorward side of the ring and its
    // streaks rise poleward. Two drifting distortion samples make the curtains advance, recede and break apart.
    Properties
    {
        [NoScaleOffset] _CurtainMask("Curtain mask (u: around the ring, v: up the curtain)",2D)="black"{}
        [NoScaleOffset] _DistortionMask("Distortion noise (tileable)",2D)="gray"{}
        _Intensity("Intensity (driven by the Aurora stat)",Range(0,3))=0
        _Reach("Reach (driven): 0 a small oval, 1 its widest",Range(0,1))=1
        _Layer("Layer (driven): 0 lower shell, 1 upper",Range(0,1))=0
        _AuroraTime("Animation time (driven, holds while paused)",Float)=0
        [Header(Shape)]
        _InnerColatitude("Oval edge at the smallest reach (degrees from the pole)",Range(5,60))=17
        _OuterColatitude("Oval edge at the widest reach (degrees from the pole)",Range(5,60))=30
        _BandHeight("Curtain height (degrees)",Range(2,40))=22
        _Tilt("Magnetic axis tilt (degrees)",Range(0,30))=12
        _Repeats("Curtain repeats around the ring",Range(1,8))=3
        _South("Southern aurora strength",Range(0,1))=1
        [Header(Motion)]
        _Drift("Drift around the pole",Range(0,.2))=.02
        _Advance("Advance and recede (degrees)",Range(0,15))=6
        _Breakup("Brightness breakup",Range(0,1))=.7
        _Surge("Surge toward the equator (degrees)",Range(0,15))=8
        _SurgeSpeed("Surge speed",Range(0,3))=.6
        [IntRange] _SurgeWaves("Surge waves around the ring (whole numbers keep the ring seamless)",Range(0,5))=2
        [Header(Color)]
        _Green("Lower edge (green)",Color)=(.42,1,.58,1)
        _Red("Upper reaches (red)",Color)=(1,.28,.34,1)
        _Highlight("Bright folds (near white)",Color)=(.92,1,.95,1)
        _RedShift("How far red reaches down",Range(0,1))=.4
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent-5" "RenderType"="Transparent"}
        Pass
        {
            Cull Back ZWrite Off ZTest LEqual
            Blend One One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_CurtainMask);SAMPLER(sampler_CurtainMask);
            TEXTURE2D(_DistortionMask);SAMPLER(sampler_DistortionMask);
            CBUFFER_START(UnityPerMaterial)
                float _Intensity,_Reach,_Layer,_AuroraTime;
                float _InnerColatitude,_OuterColatitude,_BandHeight,_Tilt,_Repeats,_South;
                float _Drift,_Advance,_Breakup,_RedShift,_Surge,_SurgeSpeed,_SurgeWaves;
                float4 _Green,_Red,_Highlight;
            CBUFFER_END
            struct Attributes{float4 positionOS:POSITION;};
            struct Varyings{float4 positionCS:SV_POSITION;float3 direction:TEXCOORD0;};
            Varyings Vert(Attributes input)
            {
                Varyings o;o.positionCS=TransformObjectToHClip(input.positionOS.xyz);o.direction=input.positionOS.xyz;return o;
            }
            float Distort(float2 uv){return SAMPLE_TEXTURE2D(_DistortionMask,sampler_DistortionMask,uv).r;}

            // One polar oval around `axis` (the north or south magnetic pole). Returns premultiplied additive color.
            float3 Oval(float3 n,float3 axis,float3 east,float seed)
            {
                float3 north=cross(axis,east);
                float colatitude=degrees(acos(clamp(dot(n,axis),-1,1)));
                float around=atan2(dot(n,north),dot(n,east))/(2*PI)+.5;   // 0..1 around the pole
                float t=_AuroraTime;
                // Two independent drifts: one sweeps around the pole, the other wanders slowly the other way.
                float sweep=Distort(float2(around*_Repeats+t*_Drift+seed,colatitude/60+t*.013));
                float wander=Distort(float2(around*_Repeats*2.3-t*_Drift*.37+seed*1.7,colatitude/45-t*.008));
                // Surges: waves travel around the ring, each washing the curtains toward the equator and then receding;
                // the noise keeps neighbouring waves out of step, and a slow breath swells and settles the whole oval.
                float surge=saturate(sin(t*_SurgeSpeed*2*PI*.25-around*2*PI*_SurgeWaves+sweep*3)*.5+.5+.4*sin(t*.31+seed*5));
                float edge=lerp(_InnerColatitude,_OuterColatitude,_Reach)+(sweep-.5)*2*_Advance+surge*_Surge;
                // h: 0 at the curtain's lower (equatorward) edge, rising poleward to 1 at the top of the curtain.
                float height=_BandHeight*(1+_Layer*.35);
                float h=(edge-colatitude)/height;
                if(h<-.2 || h>1.2)return 0;
                float u=around*_Repeats+(wander-.5)*.18+t*_Drift*.5+seed;
                // The mask's bright lower edge sits about a third of the way up the image; the upper shell shows more streak.
                float v=.3+h*.62+_Layer*.08;
                float curtain=SAMPLE_TEXTURE2D(_CurtainMask,sampler_CurtainMask,float2(u,v)).r;
                float breakup=lerp(1,saturate(wander*1.6-.15),_Breakup)*lerp(.7,1.2,surge);   // a surge brightens as it pushes out
                float glow=curtain*breakup;
                // Color: green along the lower edge, red higher up (red reaches further down as the slow balance drifts),
                // and near-white only in the brightest folds.
                float balance=saturate(_RedShift+.12*sin(t*.07+seed*3)+_Layer*.3);   // the upper shell leans red, like real aurora tops
                float redness=saturate(smoothstep(.1,1.1-balance*.9,h)*balance*1.4);
                float3 color=lerp(_Green.rgb,_Red.rgb,redness);
                color=lerp(color,_Highlight.rgb,smoothstep(.72,1,glow*lerp(1,.6,_Layer)));
                return color*glow*lerp(1,.5,redness);   // red tops glow fainter than the green curtains below them
            }
            half4 Frag(Varyings i):SV_Target
            {
                float3 n=normalize(i.direction);
                float tilt=radians(_Tilt);
                float3 axis=normalize(float3(0,cos(tilt),sin(tilt)));
                float3 east=float3(1,0,0);
                float3 light=Oval(n,axis,east,0)+_South*Oval(n,-axis,-east,.37);
                float layer=lerp(1,.45,_Layer);
                // Additive glow: alpha follows the light so preview render targets (premultiplied, see UI/Planet Preview) show it
                // as a glow over space. An alpha of 1 here made the whole shell an opaque black halo in Results/System previews.
                float3 glow=light*_Intensity*layer;
                return half4(glow,saturate(max(glow.r,max(glow.g,glow.b))));
            }
            ENDHLSL
        }
    }
}
