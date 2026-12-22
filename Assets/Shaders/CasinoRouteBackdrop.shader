Shader "NinelifeCat/Route Backdrop"
{
    Properties
    {
        _BlurRadius ("Blur Radius (pixels)", Range(0, 6)) = 1.6
        _Brightness ("Brightness", Range(0, 1)) = 0.52
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off
        ZTest Always

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float _BlurRadius;
            half _Brightness;
        CBUFFER_END

        half3 Blur(float2 uv, float2 stepUV)
        {
            half3 color = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv).rgb * .227027;
            color += (SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv + stepUV * 1.384615).rgb +
                      SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv - stepUV * 1.384615).rgb) * .316216;
            color += (SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv + stepUV * 3.230769).rgb +
                      SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv - stepUV * 3.230769).rgb) * .070270;
            return color;
        }

        half4 Horizontal(Varyings input) : SV_Target
        {
            UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
            float2 stepUV = float2(abs(_BlitTexture_TexelSize.x) * _BlurRadius, 0);
            return half4(Blur(input.texcoord, stepUV), 1);
        }

        half4 VerticalAndDim(Varyings input) : SV_Target
        {
            UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
            float2 stepUV = float2(0, abs(_BlitTexture_TexelSize.y) * _BlurRadius);
            return half4(Blur(input.texcoord, stepUV) * _Brightness, 1);
        }
        ENDHLSL

        Pass
        {
            Name "Horizontal Blur"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Horizontal
            ENDHLSL
        }

        Pass
        {
            Name "Vertical Blur and Dim"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment VerticalAndDim
            ENDHLSL
        }
    }
}
