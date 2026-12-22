Shader "NinelifeCat/Gym Hand Drawn Outline"
{
 Properties {
 _OutlineColor ("Outline Color（描边颜色）", Color) = (0,0,0,1)
 _OutlineWidth ("Outline Width (pixels)（描边宽度，像素）",Range(0,8))=3
 _Pressure ("Pressure Variation（笔压粗细变化）",Range(0,0.75))=0.45
 _NoiseAmount ("Edge Roughness (pixels)（边缘粗糙幅度，像素）",Range(0,2))=0.6
 _NoiseScale ("Grain Frequency（噪声起伏密度）",Range(1,30))=12
 _Frequency ("Stroke Frequency（笔触粗细变化频率）",Range(0.5,6))=2
 }
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" }
 Pass {
 Tags { "LightMode"="GymMask" }
 Cull Back ZWrite Off ZTest LEqual Offset -1, -1
 HLSLPROGRAM
 #pragma vertex VertMask
 #pragma fragment FragMask
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 float4 VertMask(float3 p:POSITION):SV_POSITION { return TransformObjectToHClip(p); }
 half4 FragMask():SV_Target { return 1; }
 ENDHLSL
 }
 Pass {
 Tags { "LightMode"="GymInk" }
 Cull Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
 HLSLPROGRAM
 #pragma vertex Vert
 #pragma fragment Ink
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
 float4 _OutlineColor;
 float _OutlineWidth, _Pressure, _Frequency, _NoiseAmount, _NoiseScale;
 float4 _GymInkCenter;
 half InkMask(float2 uv) { return SAMPLE_TEXTURE2D_X_LOD(_BlitTexture,sampler_LinearClamp,uv,0).r; }
 float Hash(float2 p) { return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453); }
 float Noise(float2 p) {
 float2 a=floor(p), f=frac(p); f=f*f*(3-2*f);
 return lerp(lerp(Hash(a),Hash(a+float2(1,0)),f.x),lerp(Hash(a+float2(0,1)),Hash(a+1),f.x),f.y)*2-1;
 }
 half4 Ink(Varyings i):SV_Target {
 float2 uv=i.texcoord;
 float2 delta=(uv-_GymInkCenter.xy)*_ScaledScreenParams.xy;
 clip(_GymInkCenter.z-max(abs(delta.x),abs(delta.y)));
 float center=InkMask(uv);
 clip(0.999-center);
 // Bridge subpixel gaps between adjoining parts.
 float2 px=1.5/_ScaledScreenParams.xy;
 float bridge=max(min(InkMask(uv+float2(px.x,0)),InkMask(uv-float2(px.x,0))),min(InkMask(uv+float2(0,px.y)),InkMask(uv-float2(0,px.y))));
 clip(0.49-bridge);
 float2 p=delta*_Frequency/max(_GymInkCenter.w,1);
 float pressure=0.68*sin(p.x*2.1+p.y*1.2)+0.32*sin(p.y*3.2-p.x*1.4+1.1);
 float2 grain=delta/max(_GymInkCenter.w,1)*_NoiseScale;
 float roughness=Noise(grain)*0.72+Noise(grain*2.17+7.3)*0.28;
 float width=max(0.35,_OutlineWidth*(1+_Pressure*pressure)+_NoiseAmount*roughness);
 float coverage=0;
 [unroll] for(int k=0;k<24;k++){
 float a=k*0.26179939;
 float2 d=float2(cos(a),sin(a))/_ScaledScreenParams.xy;
 coverage=max(coverage,InkMask(uv+d*width));
 coverage=max(coverage,InkMask(uv+d*width*0.52));
 }
 return half4(_OutlineColor.rgb,_OutlineColor.a*coverage*(1-center)*saturate(width));
 }
 ENDHLSL
 }
 }
}