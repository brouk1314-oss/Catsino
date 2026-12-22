Shader "NinelifeCat/Room Rule Glow"
{
    Properties
    {
        [HDR] _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Mode ("0 Solid, 1 Spark, 2 Shield, 3 Flame", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                float _Mode;
            CBUFFER_END
            struct Attributes { float3 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 positionWS : TEXCOORD2; half4 color : COLOR; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half4 tint = _Tint;
                if (_Mode > 1.5 && _Mode < 2.5)
                {
                    float rim = saturate(1 - abs(dot(normalize(i.normalWS), GetWorldSpaceNormalizeViewDir(i.positionWS))));
                    tint.a *= .07 + pow(rim, 2.5) * .93;
                    tint.rgb *= 1.4;
                }
                else
                {
                    tint *= i.color;
                    if (_Mode > 2.5)
                    {
                        float height = saturate(i.uv.y);
                        float sway = sin(height * 9 + _Time.y * 10 + i.positionWS.x * 3) * .12 * height;
                        float edge = abs((i.uv.x - .5) * 2 + sway) / max(.06, 1 - height);
                        tint.a *= saturate((1 - edge) * 3) * sin(height * 3.14159);
                        tint.rgb *= lerp(half3(1.5, 1.4, .6), half3(1, .2, .01), height);
                    }
                    else if (_Mode > .5)
                    {
                        float2 p = (i.uv - .5) * 2;
                        float glow = saturate(1 - dot(p, p));
                        tint.a *= glow * glow;
                    }
                }
                tint.a = saturate(tint.a);
                return tint;
            }
            ENDHLSL
        }
    }
}
