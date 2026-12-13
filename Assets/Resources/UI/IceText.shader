// UI text that looks like dark ice: the letters keep their colour, with a few thin
// light-blue cracks running through them. Used by GameUI for every Text.
// Based on Unity's UI/Default shader.
Shader "UI/IceText"
{
    Properties
    {
        [PerRendererData] _MainTex ("Font Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        _CrackColor ("Crack Color", Color) = (0.68, 0.89, 1, 1)
        _CellSize ("Crack Cell Size (px at 1080p)", Float) = 46
        _CrackWidth ("Crack Width (px at 1080p)", Float) = 1.8
        _CrackAmount ("Crack Amount (0 none, 1 all)", Range(0, 1)) = 0.5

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
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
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
            Name "Default"
        CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex        : SV_POSITION;
                fixed4 color         : COLOR;
                float2 texcoord      : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            fixed4 _Color;
            fixed4 _TextureSampleAdd;
            float4 _ClipRect;
            float4 _MainTex_ST;

            fixed4 _CrackColor;
            float _CellSize;
            float _CrackWidth;
            float _CrackAmount;

            v2f vert(appdata_t v)
            {
                v2f OUT;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.worldPosition = v.vertex;
                OUT.vertex = UnityObjectToClipPos(OUT.worldPosition);
                OUT.texcoord = TRANSFORM_TEX(v.texcoord, _MainTex);
                OUT.color = v.color * _Color;
                return OUT;
            }

            float2 Hash2(float2 p)
            {
                p = float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)));
                return frac(sin(p) * 43758.5453);
            }

            // Distance to the nearest edge between random cells (Voronoi borders),
            // and a random number for that edge, so only some edges become cracks.
            void CrackEdges(float2 p, out float edgeDistance, out float edgePick)
            {
                float2 n = floor(p);
                float2 f = frac(p);

                float2 nearestOffset = float2(0, 0);
                float2 nearestCell = float2(0, 0);
                float best = 8.0;
                for (int j = -1; j <= 1; j++)
                {
                    for (int i = -1; i <= 1; i++)
                    {
                        float2 g = float2(i, j);
                        float2 r = g + Hash2(n + g) - f;
                        float d = dot(r, r);
                        if (d < best)
                        {
                            best = d;
                            nearestOffset = r;
                            nearestCell = g;
                        }
                    }
                }

                edgeDistance = 8.0;
                float2 otherCell = n + nearestCell;
                for (int y = -2; y <= 2; y++)
                {
                    for (int x = -2; x <= 2; x++)
                    {
                        float2 g = nearestCell + float2(x, y);
                        float2 r = g + Hash2(n + g) - f;
                        float2 diff = r - nearestOffset;
                        if (dot(diff, diff) > 0.00001)
                        {
                            float d = dot(0.5 * (nearestOffset + r), normalize(diff));
                            if (d < edgeDistance)
                            {
                                edgeDistance = d;
                                otherCell = n + g;
                            }
                        }
                    }
                }

                // Same number from both sides of the edge.
                float2 pair = (n + nearestCell) + otherCell;
                edgePick = frac(sin(dot(pair, float2(12.9898, 78.233))) * 43758.5453);
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                half4 color = (tex2D(_MainTex, IN.texcoord) + _TextureSampleAdd) * IN.color;

                // Cracks are laid out in screen pixels, scaled with the screen height.
                float scale = max(_ScreenParams.y / 1080.0, 0.25);
                float cell = max(_CellSize * scale, 4.0);
                float edgeDistance;
                float edgePick;
                CrackEdges(IN.vertex.xy / cell, edgeDistance, edgePick);

                float pixels = edgeDistance * cell;
                float halfWidth = _CrackWidth * scale * 0.5;
                // Soft 1.5 px edge so the cracks are smooth lines, not jagged pixels.
                float crack = 1.0 - smoothstep(halfWidth - 0.25, halfWidth + 1.25, pixels);
                crack *= step(edgePick, _CrackAmount);

                // Only dark letters crack; the light-blue outline stays smooth.
                float darkness = 1.0 - saturate(dot(IN.color.rgb, float3(0.3, 0.59, 0.11)) * 2.0);
                color.rgb = lerp(color.rgb, _CrackColor.rgb, crack * darkness);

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
