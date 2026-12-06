// 스프라이트 외곽선만 그리는 셰이더. 불투명 픽셀 바깥쪽 이웃 픽셀에 정점 색(SpriteRenderer.color)으로 외곽선을 칠하고, 본체 픽셀은 비운다.
// 유닛 호버 강조용: 강조 렌더러가 몸체와 같은 스프라이트·스케일로 그려진다. 스프라이트는 Full Rect 메시여야 바깥 여백에 선이 그려진다.
Shader "Custom/SpriteOutline"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _OutlineWidth ("Outline Width (texels)", Float) = 1
        _AlphaThreshold ("Alpha Threshold", Range(0, 1)) = 0.5
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_TexelSize;
                float _OutlineWidth;
                float _AlphaThreshold;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.color = input.color;
                output.uv = input.uv;
                return output;
            }

            float AlphaAt(float2 uv)
            {
                return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).a;
            }

            half4 frag(Varyings input) : SV_Target
            {
                if (AlphaAt(input.uv) >= _AlphaThreshold) return 0;

                float2 o = _MainTex_TexelSize.xy * _OutlineWidth;
                float n = AlphaAt(input.uv + float2(o.x, 0));
                n = max(n, AlphaAt(input.uv - float2(o.x, 0)));
                n = max(n, AlphaAt(input.uv + float2(0, o.y)));
                n = max(n, AlphaAt(input.uv - float2(0, o.y)));
                n = max(n, AlphaAt(input.uv + o));
                n = max(n, AlphaAt(input.uv - o));
                n = max(n, AlphaAt(input.uv + float2(o.x, -o.y)));
                n = max(n, AlphaAt(input.uv + float2(-o.x, o.y)));

                if (n < _AlphaThreshold) return 0;
                return input.color;
            }
            ENDHLSL
        }
    }
}
