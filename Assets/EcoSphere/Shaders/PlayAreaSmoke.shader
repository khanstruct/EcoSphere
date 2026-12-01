Shader "EcoSphere/Play Area Smoke"
{
    // Smoke on the outer side of the play area's walls. The mesh's first UV samples the smoke art; the second UV carries
    // "outwardness" (0 on the wall, 1 at the smoke's reach) so drifting noise bends only the outer edge and the inner edge
    // stays crisp. Vertex color alpha fades the side smoke out toward the bottom of the walls. The art is white; _Color tints.
    Properties
    {
        _MainTex("Smoke",2D)="white"{}
        _NoiseTex("Noise",2D)="gray"{}
        _Color("Tint",Color)=(.62,.38,1,1)
        _Waver("Waver (smoke UVs)",Range(0,.3))=.08
        _NoiseScale("Noise scale",Float)=1.5
        _Drift("Drift (noise UVs per second)",Vector)=(.03,.06,0,0)
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
        Pass
        {
            Cull Off ZWrite Off ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_NoiseTex); SAMPLER(sampler_NoiseTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST; float4 _Color; float _Waver; float _NoiseScale; float4 _Drift;
            CBUFFER_END
            struct Attributes{float4 positionOS:POSITION;float2 uv:TEXCOORD0;float2 outward:TEXCOORD1;float4 color:COLOR;};
            struct Varyings{float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;float2 outward:TEXCOORD1;float4 color:COLOR;};
            Varyings Vert(Attributes input)
            {
                Varyings o;o.positionCS=TransformObjectToHClip(input.positionOS.xyz);
                o.uv=input.uv;o.outward=input.outward;o.color=input.color;return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                float2 flow=_Drift.xy*_Time.y;
                float2 n=float2(SAMPLE_TEXTURE2D(_NoiseTex,sampler_NoiseTex,i.uv*_NoiseScale+flow).r,
                                SAMPLE_TEXTURE2D(_NoiseTex,sampler_NoiseTex,i.uv*_NoiseScale*1.37+float2(.31,.57)-flow).r)-.5;
                // Still at the wall, freer outward.
                float freedom=smoothstep(0,.6,saturate(i.outward.x));
                half4 smoke=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv+n*2*_Waver*freedom);
                // The art's thin fringe pixels are black; where the smoke is thin the tint alone sets the color, so no dark rims.
                half3 shade=lerp(1,smoke.rgb,smoothstep(.1,.5,smoke.a));
                return half4(_Color.rgb*shade,smoke.a*_Color.a*i.color.a);
            }
            ENDHLSL
        }
    }
}
