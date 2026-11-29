Shader "EcoSphere/Eclipse Shade"
{
    // A black plane between the cluster and the cannon during an eclipse. It draws before other transparent sprites and
    // writes depth, so everything behind it (background, planet, cluster spheres and their icons) stays dark, while the
    // cannon, ammo, aim line, shot in flight and the eclipsed sun (all nearer the camera) draw over it.
    Properties
    {
        _Darkness("Darkness (driven)",Range(0,1))=0
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent-100" "RenderType"="Transparent" "IgnoreProjector"="True"}
        Pass
        {
            Cull Off ZWrite On ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Darkness;
            CBUFFER_END
            struct Attributes{float4 positionOS:POSITION;};
            struct Varyings{float4 positionCS:SV_POSITION;};
            Varyings Vert(Attributes input){Varyings o;o.positionCS=TransformObjectToHClip(input.positionOS.xyz);return o;}
            half4 Frag(Varyings i):SV_Target{return half4(0,0,0,_Darkness);}
            ENDHLSL
        }
    }
}
