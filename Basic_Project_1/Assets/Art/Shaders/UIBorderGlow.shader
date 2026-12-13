// UI 테두리 빛 셰이더. Image 사각형의 UV(0~1)로 둥근 사각형 외곽선을 그리고, 선 안쪽으로 번지는 빛과 둘레를 따라 도는 빛(_Phase)·반짝임 노이즈(_Shimmer)를 더한다.
// 크기를 알아야 두께를 px로 그릴 수 있어 _Size(사각형 크기 px)는 스크립트(BorderGlowUI)가 인스턴스마다 넣는다. 시간도 스크립트가 unscaled time으로 돌려 _Phase·_Clock에 넣는다.
// 합성: 가산(RGB), 알파는 One One으로 더한다. 불투명 UI 위에서는 이미 알파 1이라 변화가 없고, 투명 창 배경 위에서는 곱해진 알파 그대로 남아 창 투명도를 깨지 않는다.
Shader "Custom/UIBorderGlow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        _Size ("Rect Size (px) - set by script", Vector) = (100,100,0,0)
        _Thickness ("Line Thickness (px)", Float) = 4
        _Radius ("Corner Radius (px)", Float) = 6
        _Glow ("Glow Falloff (px)", Float) = 10
        _GlowStrength ("Glow Strength", Range(0,1)) = 0.5
        _Intensity ("Intensity", Float) = 1

        _Phase ("Travel Head Position (0-1) - set by script", Float) = 0
        _TravelLength ("Travel Length (fraction of perimeter, 0 = none)", Range(0,1)) = 0.2
        _BaseAlpha ("Base Outline Alpha", Range(0,1)) = 0.25

        _Shimmer ("Shimmer Amount", Range(0,1)) = 0
        _ShimmerFreq ("Shimmer Frequency (per px)", Float) = 0.15
        _ShimmerSpeed ("Shimmer Speed", Float) = 12
        _Clock ("Clock (s) - set by script", Float) = 0

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha One, One One
        ColorMask [_ColorMask]

        Pass
        {
            Name "Default"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            fixed4 _Color;
            float4 _ClipRect;
            float4 _Size;
            float _Thickness;
            float _Radius;
            float _Glow;
            float _GlowStrength;
            float _Intensity;
            float _Phase;
            float _TravelLength;
            float _BaseAlpha;
            float _Shimmer;
            float _ShimmerFreq;
            float _ShimmerSpeed;
            float _Clock;

            v2f vert(appdata_t v)
            {
                v2f OUT;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.worldPosition = v.vertex;
                OUT.vertex = UnityObjectToClipPos(OUT.worldPosition);
                OUT.uv = v.texcoord;
                OUT.color = v.color * _Color;
                return OUT;
            }

            // 가운데 기준 둥근 사각형 거리(안쪽이 음수). h = 반 크기, r = 모서리 반지름
            float sdRoundBox(float2 p, float2 h, float r)
            {
                float2 q = abs(p) - h + r;
                return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - r;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                float2 size = max(_Size.xy, 1.0);
                float2 h = size * 0.5;
                float2 p = (IN.uv - 0.5) * size;

                // 선: 바깥 가장자리에서 _Thickness 안쪽까지의 띠(1px 안티앨리어싱)
                float r = min(_Radius, min(h.x, h.y));
                float d = sdRoundBox(p, h, r);
                float thick = max(_Thickness, 0.5);
                float sd = abs(d + thick * 0.5) - thick * 0.5;
                float stroke = 1.0 - smoothstep(-0.5, 0.5, sd);
                float glow = _Glow > 0.001 ? pow(saturate(1.0 - max(sd, 0.0) / _Glow), 2.0) : 0.0;
                float shape = saturate(stroke + glow * _GlowStrength);

                // 둘레 위치 s(왼쪽 위 → 오른쪽 → 아래 → 왼쪽, 시계 방향), 가장 가까운 변으로 투영
                float2 a = h - abs(p);
                float s;
                if (a.y < a.x)
                    s = p.y > 0.0 ? (p.x + h.x) : (size.x + size.y + (h.x - p.x));
                else
                    s = p.x > 0.0 ? (size.x + (h.y - p.y)) : (2.0 * size.x + size.y + (p.y + h.y));
                float t = s / (2.0 * (size.x + size.y));

                // 도는 빛: 머리(_Phase)에서 가장 밝고 뒤로 갈수록 옅어진다. 길이 0이면 빛 없이 _BaseAlpha만 남는다
                float trail = frac(_Phase - t + 1.0);
                float lit = _TravelLength > 0.0001 ? pow(saturate(1.0 - trail / _TravelLength), 2.0) : 0.0;
                float brightness = lerp(_BaseAlpha, 1.0, lit);

                // 반짝임: 둘레를 따라 서로 다른 속도로 움직이는 사인 두 개의 곱
                float n = sin(s * _ShimmerFreq + _Clock * _ShimmerSpeed) * sin(s * _ShimmerFreq * 0.37 - _Clock * _ShimmerSpeed * 0.71);
                float shimmer = max(1.0 + _Shimmer * n, 0.0);

                fixed4 color = IN.color;
                color.a *= saturate(shape * brightness * shimmer * _Intensity);

                #ifdef UNITY_UI_CLIP_RECT
                color.a *= UnityGet2DClipping(IN.worldPosition.xy, _ClipRect);
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a - 0.001);
                #endif

                return color;
            }
            ENDCG
        }
    }
}
