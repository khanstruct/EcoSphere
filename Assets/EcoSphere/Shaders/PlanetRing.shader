// The planetary ring (PlanetRing): the grayscale ring art on a flat quad, tinted and faded per planet through _Color (rgb tint,
// a opacity). Alpha blended and two-sided; it writes no depth, so the opaque globe hides the ring's far half behind it.
Shader "EcoSphere/Planet Ring"
{
    Properties
    {
        _MainTex("Ring", 2D) = "white" {}
        _Color("Tint (a: opacity)", Color) = (1,1,1,1)
        _Brightness("Brightness", Range(0,2)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+5" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Name "Ring"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Color;
                half _Brightness;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                return output;
            }
            half4 Fragment(Varyings input) : SV_Target
            {
                half4 ring = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                return half4(ring.rgb * _Color.rgb * _Brightness, ring.a * _Color.a);
            }
            ENDHLSL
        }
    }
}
