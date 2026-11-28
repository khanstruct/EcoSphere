Shader "EcoSphere/Planet Aurora"
{
    Properties
    {
        _Intensity("Intensity (driven by the Aurora stat)",Range(0,2))=0
        _AuroraTime("Animation time (driven, holds while paused)",Float)=0
        _Latitude("Ring latitude (|sin| of latitude)",Range(.4,.98))=.8
        _Width("Ribbon width",Range(.01,.2))=.05
        _Speed("Shimmer speed",Range(0,4))=1
        _Low("Lower edge color",Color)=(.25,1,.55,1)
        _High("Upper edge color",Color)=(.6,.35,1,1)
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
            CBUFFER_START(UnityPerMaterial)
                float _Intensity,_AuroraTime,_Latitude,_Width,_Speed;
                float4 _Low,_High;
            CBUFFER_END
            struct Attributes{float4 positionOS:POSITION;};
            struct Varyings{float4 positionCS:SV_POSITION;float3 direction:TEXCOORD0;};
            Varyings Vert(Attributes input)
            {
                Varyings o;o.positionCS=TransformObjectToHClip(input.positionOS.xyz);o.direction=input.positionOS.xyz;return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                float3 n=normalize(i.direction);
                float lon=atan2(n.z,n.x),t=_AuroraTime*_Speed;
                // Wavy rings around both poles: two slow waves bend the ring, a fast one ripples its curtains.
                float wave=sin(lon*6+t*.7)*.035+sin(lon*11-t*1.3)*.02;
                float ring=_Latitude+wave;
                float offset=abs(n.y)-ring;
                float ribbon=exp(-offset*offset/(_Width*_Width));
                float curtain=.55+.45*sin(lon*31+t*2.1+sin(lon*5+t*.4)*2);
                float3 color=lerp(_Low.rgb,_High.rgb,saturate(offset/_Width*.5+.5));
                return half4(color*ribbon*curtain*_Intensity,1);
            }
            ENDHLSL
        }
    }
}
