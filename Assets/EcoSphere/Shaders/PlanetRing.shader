// The planetary ring (PlanetRing): the grayscale ring art on a flat quad, tinted and faded per planet through _Color (rgb tint,
// a opacity). Alpha blended and two-sided; it writes no depth, so the opaque globe hides the ring's far half behind it.
// The ring belongs to the planet layer: it draws with the planet's other transparent layers (clouds, aurora, rainbow), before
// whatever sits in front of the planet, and its depth never comes nearer than the globe's front (_GlobeCenter, _GlobeRadius, set
// by PlanetRing). Its near half still crosses in front of the globe, but anything in front of the planet (the gameplay cluster,
// the Eclipse shade) stays in front of the ring as it does of the globe. Only depth changes, so the ring looks the same on screen.
Shader "EcoSphere/Planet Ring"
{
    Properties
    {
        _MainTex("Ring", 2D) = "white" {}
        _Color("Tint (a: opacity)", Color) = (1,1,1,1)
        _Brightness("Brightness", Range(0,2)) = 1
        [HideInInspector] _GlobeCenter("Globe centre (world)", Vector) = (0,0,0,0)
        [HideInInspector] _GlobeRadius("Globe radius (world; 0 leaves depth alone)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-4" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Name "Ring"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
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
                float4 _GlobeCenter;
                float _GlobeRadius;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; };
            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                return output;
            }
            // The fragment's depth, held back to the globe's front: moved along its view ray, so it stays where it is on screen.
            float RingDepth(Varyings input)
            {
                float3 view = TransformWorldToView(input.positionWS);
                if (_GlobeRadius > 0)
                {
                    float front = -TransformWorldToView(_GlobeCenter.xyz).z - _GlobeRadius * 1.01;   // just in front of it
                    float distance = -view.z;
                    if (distance < front)
                    {
                        if (unity_OrthoParams.w > .5) view.z = -front;
                        else view *= front / max(distance, 1e-4);
                    }
                }
                float4 clip = mul(UNITY_MATRIX_P, float4(view, 1));
                float depth = clip.z / clip.w;
                #if defined(SHADER_API_GLCORE) || defined(SHADER_API_GLES3)
                depth = depth * .5 + .5;
                #endif
                return depth;
            }
            half4 Fragment(Varyings input, out float depth : SV_Depth) : SV_Target
            {
                depth = RingDepth(input);
                half4 ring = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                return half4(ring.rgb * _Color.rgb * _Brightness, ring.a * _Color.a);
            }
            ENDHLSL
        }
    }
}
