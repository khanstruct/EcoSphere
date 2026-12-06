Shader "EcoSphere/Sun Band"
{
    // A band circling a star (SunBandStyle): the panel albedo tiles along the band and scrolls by _Speed turns per second; the
    // emission mask's lights glow in _GlowColor (the star's corona) with a slow pulse. Vertex color dims the far half. Works on
    // UI graphics and world meshes alike.
    Properties
    {
        _MainTex("Albedo",2D)="white"{}
        _EmissionMask("Emission mask",2D)="black"{}
        _GlowColor("Glow",Color)=(1,.8,.4,1)
        _GlowStrength("Glow strength",Float)=1.6
        _Speed("Speed (turns per second)",Float)=.02
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="False"}
        Pass
        {
            Cull Off ZWrite Off ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_EmissionMask); SAMPLER(sampler_EmissionMask);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST; float4 _GlowColor; float _GlowStrength; float _Speed;
            CBUFFER_END
            struct Attributes{float4 positionOS:POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
            struct Varyings{float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
            Varyings Vert(Attributes input)
            {
                Varyings o;o.positionCS=TransformObjectToHClip(input.positionOS.xyz);o.uv=input.uv;o.color=input.color;return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                float2 uv=float2(i.uv.x+_Time.y*_Speed,i.uv.y);
                half4 albedo=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv);
                half lit=SAMPLE_TEXTURE2D(_EmissionMask,sampler_EmissionMask,uv).r;
                half pulse=.8+.2*sin(_Time.y*1.7+uv.x*.9);
                half3 rgb=albedo.rgb*i.color.rgb+lit*_GlowColor.rgb*_GlowStrength*pulse;
                return half4(rgb,albedo.a*i.color.a);
            }
            ENDHLSL
        }
    }
}
