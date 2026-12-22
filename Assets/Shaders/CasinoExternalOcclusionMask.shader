Shader "NineLives/External Occlusion Mask"
{
 Properties {_BaseMap("Alpha Texture",2D)="white"{} _Cutoff("Alpha Cutoff",Range(0,1))=.1 _SilhouetteColor("Color",Color)=(1,0,0,.8)}
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent+39" "RenderType"="Transparent"}
 Pass {Tags {"LightMode"="SRPDefaultUnlit"} ZWrite Off ZTest LEqual Cull Back ColorMask 0 Offset -1,-1
 Stencil {Ref 16 ReadMask 16 WriteMask 16 Comp Always Pass Replace}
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