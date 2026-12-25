
Shader "Custom/URP/BilateralGradient"
{
    Properties
    {
        [HDR] _EdgeColor ("Edge Color", Color) = (0.3, 0.5, 1, 1)

        _EdgeWidth ("Edge Width", Range(0.01, 1)) = 0.5
        _Falloff ("Falloff", Range(0.1, 5)) = 2
        _Strength ("Gradient Strength", Range(0, 1)) = 1
        _Opacity ("Opacity", Range(0, 1)) = 1
        _Side ("Side (0 = Left, 1 = Right)", Range(0, 1)) = 0
        _VerticalFade ("Top/Bottom Fade", Range(0.001, 0.5)) = 0.45
        _SideMargin ("Side Margin (fades outwards)", Range(0.001, 0.45)) = 0.127

        // UI masking support
        [HideInInspector] _CenterColor ("Center Color", Color) = (1, 1, 1, 1)
        [HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
        [HideInInspector] _Stencil ("Stencil ID", Float) = 0
        [HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
        [HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
        [HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
        [HideInInspector] _ColorMask ("Color Mask", Float) = 15

        [HideInInspector] _MainTex ("Sprite Texture", 2D) = "white" {}
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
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
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "BilateralGradient"

            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _EdgeColor;
                half4 _CenterColor;

                float _EdgeWidth;
                float _Falloff;
                float _Strength;
                float _Opacity;
                float _Side;
                float _VerticalFade;
                float _SideMargin;
            CBUFFER_END

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            float4 _MainTex_ST;
            float4 _ClipRect;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                float4 positionSS : TEXCOORD1;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;

                output.positionHCS = TransformObjectToHClip(
                    input.positionOS.xyz
                );

                output.positionSS = input.positionOS;
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                output.color = input.color;

                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // The rect is the grid plus a margin on both sides, x runs 0-1 across the grid itself.
                float x = saturate((input.uv.x - _SideMargin) / (1.0 - 2.0 * _SideMargin));

                float leftGradient = pow(
                    saturate(1.0 - x / _EdgeWidth),
                    _Falloff
                );

                float rightGradient = pow(
                    saturate(1.0 - (1.0 - x) / _EdgeWidth),
                    _Falloff
                );

                // Determine which edge contributes more.
                float leftWeight = leftGradient * (1.0 - _Side);
                float rightWeight = rightGradient * _Side;

                // Combine edge contributions.
                float totalWeight = max(leftWeight, rightWeight);

                // Blend edge colors independently of alpha.
                half3 edgeRGB = (
                    _EdgeColor.rgb * leftWeight +
                    _EdgeColor.rgb * rightWeight
                ) / max(leftWeight + rightWeight, 0.0001);

                // Gradient opacity is independent of center color alpha.
                float edgeAlpha = saturate(totalWeight);

                // Apply gradient strength.
                edgeAlpha *= _Strength;

                // Fade out towards the top/bottom of the grid, and outwards past its sides.
                float2 edgeDistance = min(input.uv, 1.0 - input.uv);
                edgeAlpha *= smoothstep(0.0, _VerticalFade, edgeDistance.y);
                float sideFade = saturate(edgeDistance.x / _SideMargin);
                edgeAlpha *= sideFade * sideFade;

                half4 finalColor;
                finalColor.rgb = edgeRGB;
                finalColor.a = edgeAlpha * _Opacity;

                // Texture and vertex color support.
                half4 texColor = SAMPLE_TEXTURE2D(
                    _MainTex,
                    sampler_MainTex,
                    input.uv
                );

                finalColor.rgb *= texColor.rgb * input.color.rgb;
                finalColor.a *= texColor.a * input.color.a;

                #ifdef UNITY_UI_CLIP_RECT
                    float2 inside = step(
                        _ClipRect.xy,
                        input.positionSS.xy
                    ) * step(
                        input.positionSS.xy,
                        _ClipRect.zw
                    );

                    finalColor.a *= inside.x * inside.y;
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                    clip(finalColor.a - 0.001);
                #endif

                return finalColor;
            }

            ENDHLSL
        }
    }
}
