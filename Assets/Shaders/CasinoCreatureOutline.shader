Shader "NinelifeCat/Creature Outline"
{
    Properties
    {
        _OutlineColor ("Outline Color", Color) = (0, 0, 0, 1)
        _OutlineWidth ("Outline Width (pixels)", Range(0, 8)) = 2.5
        [HideInInspector] _OutlineCenter ("Mesh Center", Vector) = (0, 0, 0, 0)
        [HideInInspector] _OutlineUseNormals ("Use Mesh Normals", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+20" }
        Pass
        {
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite Off
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _OutlineColor;
                float4 _OutlineCenter;
                float _OutlineWidth;
                float _OutlineUseNormals;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            float4 Vert(Attributes input) : SV_POSITION
            {
                float4 positionCS = TransformObjectToHClip(input.positionOS);
                // Rigid voxel meshes share a direction at each corner even across hard edges.
                float3 radialWS = TransformObjectToWorldDir(input.positionOS - _OutlineCenter.xyz, false);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                float3 directionWS = lerp(radialWS, normalWS, _OutlineUseNormals);
                float3 directionVS = mul((float3x3)GetWorldToViewMatrix(), directionWS);
                float4 directionCS = mul(GetViewToHClipMatrix(), float4(directionVS, 0));
                float2 screenSize = GetScaledScreenParams().xy;
                float2 direction = (directionCS.xy * positionCS.w - positionCS.xy * directionCS.w) * screenSize;
                float2 pixelDirection = direction * rsqrt(max(dot(direction, direction), 1e-8));
                positionCS.xy += pixelDirection * (2 * _OutlineWidth / screenSize) * positionCS.w;
                return positionCS;
            }

            half4 Frag() : SV_Target
            {
                return _OutlineColor;
            }
            ENDHLSL
        }
    }
}
