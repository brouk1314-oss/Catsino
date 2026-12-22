Shader "NineLives/Gacha Glow"
{
    Properties
    {
        _GlowColor("Glow Color",Color)=(.4,.9,1,1)
        _GlowIntensity("Intensity",Float)=.3
        _RimPower("Soft Edge",Float)=2.4
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent"}
        Pass
        {
            Blend SrcAlpha One
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A {float4 positionOS:POSITION;float3 normalOS:NORMAL;};
            struct V {float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;float3 normalWS:TEXCOORD1;};
            CBUFFER_START(UnityPerMaterial)
            half4 _GlowColor;float _GlowIntensity;float _RimPower;
            CBUFFER_END
            V Vert(A i){V o;o.positionWS=TransformObjectToWorld(i.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.positionWS);o.normalWS=TransformObjectToWorldNormal(i.normalOS);return o;}
            half4 Frag(V i):SV_Target
            {
                float rim=pow(saturate(1-abs(dot(normalize(i.normalWS),normalize(GetWorldSpaceViewDir(i.positionWS))))),_RimPower);
                return half4(_GlowColor.rgb,saturate(rim*_GlowIntensity)*_GlowColor.a);
            }
            ENDHLSL
        }
    }
}
