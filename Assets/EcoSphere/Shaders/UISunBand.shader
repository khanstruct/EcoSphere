Shader "EcoSphere/UI/Sun Band"
{
    // The UI version of EcoSphere/Sun Band (same look) for SunBandGraphic on the System screen, Galaxy map and sun popups:
    // UI depth test, stencil and clipping like the other UI shaders.
    Properties
    {
        [PerRendererData] _MainTex("Albedo",2D)="white"{}
        _EmissionMask("Emission mask",2D)="black"{}
        _GlowColor("Glow",Color)=(1,.8,.4,1)
        _GlowStrength("Glow strength",Float)=1.6
        _Speed("Speed (turns per second)",Float)=.02
        _StencilComp ("Stencil Comparison",Float)=8
        _Stencil ("Stencil ID",Float)=0
        _StencilOp ("Stencil Operation",Float)=0
        _StencilWriteMask ("Stencil Write Mask",Float)=255
        _StencilReadMask ("Stencil Read Mask",Float)=255
        _ColorMask ("Color Mask",Float)=15
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            struct appdata {float4 vertex:POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
            struct v2f {float4 vertex:SV_POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;float2 localPosition:TEXCOORD1;};
            sampler2D _MainTex,_EmissionMask;
            float4 _GlowColor,_ClipRect;float _GlowStrength,_Speed;
            v2f vert(appdata v){v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.color=v.color;o.uv=v.uv;o.localPosition=v.vertex.xy;return o;}
            fixed4 frag(v2f i):SV_Target
            {
                float2 uv=float2(i.uv.x+_Time.y*_Speed,i.uv.y);
                fixed4 albedo=tex2D(_MainTex,uv);
                fixed lit=tex2D(_EmissionMask,uv).r;
                fixed pulse=.8+.2*sin(_Time.y*1.7+uv.x*.9);
                fixed4 c=fixed4(albedo.rgb*i.color.rgb+lit*_GlowColor.rgb*_GlowStrength*pulse,albedo.a*i.color.a);
                #ifdef UNITY_UI_CLIP_RECT
                c.a*=UnityGet2DClipping(i.localPosition,_ClipRect);
                #endif
                return c;
            }
            ENDCG
        }
    }
}
