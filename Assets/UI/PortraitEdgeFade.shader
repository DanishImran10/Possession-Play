
Shader "Custom/UI/PortraitEdgeFade"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}

        _Color ("Tint", Color) = (1,1,1,1)

        _HexRadius ("Hex Radius (of Image Height)", Float) = 0.433
        _HexCenterY ("Hex Center Y", Float) = 0.54

        _ImageAspect ("Image Aspect Ratio", Float) = 1

        // Required for Unity UI Mask compatibility.
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255

        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)]
        _UseUIAlphaClip ("Use Alpha Clip", Float) = 0

        // Used by Unity UI clipping.
        _ClipRect ("Clip Rect", Vector) = (-32767,-32767,32767,32767)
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
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM

            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            sampler2D _MainTex;
            fixed4 _Color;
            fixed4 _TextureSampleAdd;

            float4 _ClipRect;

            float _HexRadius;
            float _HexCenterY;

            float _ImageAspect;

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
            };

            v2f vert(appdata_t v)
            {
                v2f o;

                o.worldPosition = v.vertex;
                o.vertex = UnityObjectToClipPos(v.vertex);

                o.uv = v.texcoord;
                o.color = v.color * _Color;

                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // Sample the original portrait.
                fixed4 color =
                    (tex2D(_MainTex, i.uv) + _TextureSampleAdd)
                    * i.color;

            // Pointy-top hexagon mask, measured in units of the image height.
            float2 hexPoint = abs((i.uv - float2(0.5, _HexCenterY)) * float2(_ImageAspect, 1.0));

            float hexDistance = max(
                hexPoint.x,
                hexPoint.x * 0.5 + hexPoint.y * 0.8660254
            ) - _HexRadius * 0.8660254;

            float edgeFade = saturate(0.5 - hexDistance / max(fwidth(hexDistance), 0.0001));

            color.a *= edgeFade;

                // Preserve Unity UI RectMask2D clipping.
                #ifdef UNITY_UI_CLIP_RECT
                    color.a *= UnityGet2DClipping(
                        i.worldPosition.xy,
                        _ClipRect
                    );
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
