Shader "NineLives/BreakableCracks" {
Properties { _CrackTex("Crack Stage",2D)="black"{} }
SubShader {
 Tags { "Queue"="Overlay" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
 Pass {
 ZWrite Off ZTest LEqual Cull Off
 Blend SrcAlpha OneMinusSrcAlpha
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 TEXTURE2D(_CrackTex); SAMPLER(sampler_CrackTex);
 float3 _HitPoint, _HitNormal, _HitTangent, _HitBitangent;
 float _CrackRadius, _CrackDepth;
 struct V { float4 pos:SV_POSITION; float3 world:TEXCOORD0; float3 normal:TEXCOORD1; };
 V vert(float3 p:POSITION,float3 n:NORMAL){
 V o; o.world=TransformObjectToWorld(p);o.normal=TransformObjectToWorldNormal(n);o.pos=TransformWorldToHClip(o.world);
 #if UNITY_REVERSED_Z
 o.pos.z+=.0005*o.pos.w;
 #else
 o.pos.z-=.0005*o.pos.w;
 #endif
 return o;
 }
 half4 frag(V i):SV_Target {
 float3 offset=i.world-_HitPoint;
 float2 plane=float2(dot(offset,_HitTangent),dot(offset,_HitBitangent));
 clip(.5-max(abs(plane.x),abs(plane.y))/_CrackRadius);
 clip(_CrackDepth-abs(dot(offset,_HitNormal)));
 float3 face=normalize(cross(ddx(i.world),ddy(i.world)));
 clip(abs(dot(face,normalize(_HitNormal)))-.65);
 return SAMPLE_TEXTURE2D(_CrackTex,sampler_CrackTex,plane/_CrackRadius*.5+.5);
 }
 ENDHLSL
 }
}
}