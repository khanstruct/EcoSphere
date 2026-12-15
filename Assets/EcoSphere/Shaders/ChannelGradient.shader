// A sprite whose channels (white in _ChannelMask) glow with a two-colour gradient turning around the sprite's centre: the
// Transmute power-up's ring over the shot (PowerupDefinition.shotOverlayMaterial). The mask is lined up on the sprite by
// _MaskScale (about the texture's middle) and _MaskOffset (in texels); the gradient's centre is _Center (uv). The gradient repeats
// _Cycles times around the circle and turns _TurnsPerSecond times a second, clockwise; the sprite's own shading shows through it.
Shader "EcoSphere/Channel Gradient"
{
    Properties
    {
        [PerRendererData] _MainTex("Sprite",2D)="white" {}
        _ChannelMask("Channel mask (white: channel)",2D)="black" {}
        _MaskScale("Mask scale",Float)=1
        _MaskOffset("Mask offset (texels)",Vector)=(0,0,0,0)
        _Center("Gradient centre (uv)",Vector)=(.5,.5,0,0)
        _ColorA("First colour",Color)=(.2,.95,1,1)
        _ColorB("Second colour",Color)=(.55,.15,.95,1)
        _Cycles("Gradients around the circle",Float)=3
        _TurnsPerSecond("Turns a second (clockwise)",Float)=.25
        _Shade("Sprite shading through the colour",Range(0,2))=1.1
        _Lift("Colour lift",Range(0,1))=.35
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
            TEXTURE2D(_ChannelMask);SAMPLER(sampler_ChannelMask);
            float4 _ChannelMask_TexelSize;
            CBUFFER_START(UnityPerMaterial)
                half4 _ColorA,_ColorB;
                float4 _MaskOffset,_Center;
                float _MaskScale,_Cycles,_TurnsPerSecond,_Shade,_Lift;
            CBUFFER_END
            struct Attributes {float4 positionOS:POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;};
            struct Varyings {float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;};
            Varyings Vert(Attributes input){Varyings o;o.positionCS=TransformObjectToHClip(input.positionOS.xyz);o.uv=input.uv;o.color=input.color;return o;}
            half4 Frag(Varyings input):SV_Target
            {
                half4 ring=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,input.uv);
                // The mask is drawn _MaskScale times larger about the middle and moved by _MaskOffset texels (y down, as in the image).
                float2 offset=_MaskOffset.xy*_ChannelMask_TexelSize.xy*float2(1,-1);
                float2 maskUv=(input.uv-.5-offset)/_MaskScale+.5;
                half channel=SAMPLE_TEXTURE2D(_ChannelMask,sampler_ChannelMask,maskUv).r;
                float2 fromCenter=input.uv-_Center.xy;
                float around=atan2(fromCenter.y,fromCenter.x)/(2*PI);   // counterclockwise
                float t=frac(around*_Cycles+_Time.y*_TurnsPerSecond*_Cycles);   // rising with time: the pattern turns clockwise
                half k=.5-.5*cos(2*PI*t);
                half3 colour=lerp(_ColorA.rgb,_ColorB.rgb,k);
                half shade=dot(ring.rgb,half3(.3333,.3333,.3333));
                half3 fill=saturate(colour*(_Lift+_Shade*shade));
                half3 rgb=lerp(ring.rgb,fill,channel);
                return half4(rgb,ring.a)*input.color;
            }
            ENDHLSL
        }
    }
}
