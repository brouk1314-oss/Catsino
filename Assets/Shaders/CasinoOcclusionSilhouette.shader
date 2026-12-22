Shader "NineLives/Occlusion Silhouette"
{
 Properties {_BaseMap("Alpha Texture",2D)="white"{} _Cutoff("Alpha Cutoff",Range(0,1))=.1 _SilhouetteColor("Color",Color)=(1,0,0,.8)}
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent+41" "RenderType"="Transparent"}
 Pass {Tags {"LightMode"="SRPDefaultUnlit"} ZWrite Off ZTest Greater Cull Back Blend SrcAlpha OneMinusSrcAlpha
 Stencil {Ref 16 ReadMask 24 WriteMask 0 Comp Equal Pass Keep}
 HLSLPROGRAM
#pragma vertex Vert
#pragma fragment Frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
struct A {float4 positionOS:POSITION;float2 uv:TEXCOORD0;};
struct V {float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;};
TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
CBUFFER_START(UnityPerMaterial)
float4 _BaseMap_ST;half4 _SilhouetteColor;half _Cutoff;
CBUFFER_END
V Vert(A i){V o;o.positionCS=TransformObjectToHClip(i.positionOS.xyz);o.uv=i.uv*_BaseMap_ST.xy+_BaseMap_ST.zw;return o;}
half4 Frag(V i):SV_Target {clip(SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).a-_Cutoff);return _SilhouetteColor;}
ENDHLSL
 } }
}