Shader "EcoSphere/Planet Rainbow"
{
    // Up to three circular rainbows on a thin atmospheric shell, drawn without textures. Each _BowN is
    // (longitude, latitude, angular radius, intensity) in radians, placed in the same drifting frame as the clouds
    // (_Drift, the clouds' phase), so they move with the cloud layer. Additive; they fade on the planet's night side and
    // in the night look (_PlanetNight: the Results night view and Eclipse).
    Properties
    {
        _BandWidth("Band width (share of the radius)",Range(.05,.6))=.3
        _InnerSoftness("Inner edge fade (share of the band)",Range(.05,1))=.4
        _OuterFade("Outer edge fade, reaching past the circle (share of the band)",Range(.1,3))=1.2
        _InnerGlow("Faint glow inside the circle",Range(0,.5))=.05
        _Saturation("Color saturation",Range(0,1))=.8
        _NightFade("Light needed to show (sun-facing)",Range(0,1))=.35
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _BandWidth,_InnerSoftness,_OuterFade,_InnerGlow,_Saturation,_NightFade;
            CBUFFER_END
            float4 _Bow0,_Bow1,_Bow2;
            float _Drift;
            float _PlanetNight;   // 0 day .. 1 night (Results night view, Eclipse): rainbows need daylight
            struct Attributes{float4 positionOS:POSITION;float3 normalOS:NORMAL;float2 uv:TEXCOORD0;};
            struct Varyings{float4 positionCS:SV_POSITION;float3 normalWS:TEXCOORD0;float2 uv:TEXCOORD1;float3 positionWS:TEXCOORD2;};
            Varyings Vert(Attributes input)
            {
                Varyings o;o.positionCS=TransformObjectToHClip(input.positionOS.xyz);o.positionWS=TransformObjectToWorld(input.positionOS.xyz);
                o.normalWS=TransformObjectToWorldNormal(input.normalOS);o.uv=input.uv;return o;
            }
            float3 Direction(float longitude,float latitude){return float3(cos(latitude)*cos(longitude),sin(latitude),cos(latitude)*sin(longitude));}
            float3 Spectrum(float hue){return saturate(abs(frac(hue+float3(0,2.0/3,1.0/3))*6-3)-1);}
            // One rainbow: spectral bands just inside its circle (red outside, violet inside), a soft inner edge and a long fade
            // out past the circle so there is no hard rim, plus a faint inner glow.
            float3 Bow(float3 here,float4 bow)
            {
                if(bow.w<=0 || bow.z<=0)return 0;
                float t=acos(clamp(dot(here,Direction(bow.x,bow.y)),-1,1))/bow.z;   // 1 on the circle
                float b=(t-(1-_BandWidth))/_BandWidth;                              // 0 inner edge, 1 outer edge of the bands
                float band=smoothstep(0,_InnerSoftness,b)*(1-smoothstep(_InnerSoftness*.6,1+_OuterFade,b));
                float3 color=lerp(1,Spectrum(.78*(1-saturate(b))),_Saturation);
                float glow=_InnerGlow*(1-smoothstep(.2,1,t));
                return (color*band+glow)*bow.w;
            }
            half4 Frag(Varyings i):SV_Target
            {
                // The shell's own longitude/latitude, shifted like the cloud mask (uv + drift).
                float longitude=frac(i.uv.x+_Drift)*6.2831853,latitude=(i.uv.y-.5)*3.1415927;
                float3 here=Direction(longitude,latitude);
                float3 rgb=Bow(here,_Bow0)+Bow(here,_Bow1)+Bow(here,_Bow2);
                // Only where sunlight reaches: fades across the terminator, and in the night look.
                Light light=GetMainLight();
                float3 normal=normalize(i.normalWS);
                float lit=smoothstep(0,_NightFade,dot(normal,light.direction));
                float brightness=dot(light.color,float3(.299,.587,.114));
                float facing=smoothstep(0,.25,saturate(dot(normal,GetWorldSpaceNormalizeViewDir(i.positionWS))));
                rgb*=lit*saturate(brightness)*saturate(1-_PlanetNight)*facing;
                return half4(rgb,0);
            }
            ENDHLSL
        }
    }
}
