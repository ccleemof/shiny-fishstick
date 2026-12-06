Shader "Custom/Unlit/Merge"
{
    Properties
    {
        _MainTex   ("Main",   2D) = "white" {}
        _SecondTex ("Second", 2D) = "white" {}
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
        }

        LOD 200

        Pass
        {
            Cull Off
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM

            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"

            Texture2D<float4> _MainTex;
            Texture2D<float4> _SecondTex;

            float4 _MainTex_ST;
            float4 _MainTex_TexelSize;
            float4 _SecondTex_TexelSize;

            struct Vertex_Stage_Input
            {
                float4 pos : POSITION;
                float2 uv  : TEXCOORD0;
            };

            struct Vertex_Stage_Output
            {
                float4 pos : SV_POSITION;
                float2 uv  : TEXCOORD0;
            };

            Vertex_Stage_Output vert(Vertex_Stage_Input v)
            {
                Vertex_Stage_Output o;

                o.pos = mul(
                    UNITY_MATRIX_VP,
                    mul(UNITY_MATRIX_M, v.pos)
                );

                o.uv = v.uv * _MainTex_ST.xy + _MainTex_ST.zw;

                return o;
            }

            // keep coordinates inside [0, 1)
            float2 WrapUV(float2 uv)
            {
                return frac(uv);
            }

            int2 GetTexelCoord(
                float2 uv,
                float2 texelSize,
                float2 textureSize
            )
            {
                // Convert normalized UV to an actual integer texel.
                float2 p = floor(
                    WrapUV(uv) / max(texelSize, float2(1e-8, 1e-8))
                );

                return int2(
                    clamp(p.x, 0.0, textureSize.x - 1.0),
                    clamp(p.y, 0.0, textureSize.y - 1.0)
                );
            }

            float4 frag(Vertex_Stage_Output i) : SV_TARGET
            {
                uint mainWidth;
                uint mainHeight;

                uint secondWidth;
                uint secondHeight;

                _MainTex.GetDimensions(
                    mainWidth,
                    mainHeight
                );

                _SecondTex.GetDimensions(
                    secondWidth,
                    secondHeight
                );

                float2 mainSize = float2(
                    mainWidth,
                    mainHeight
                );

                float2 secondSize = float2(
                    secondWidth,
                    secondHeight
                );

                // Undo ST so we can determine which original
                // MainTex texel this fragment belongs to.
                float2 scale = max(
                    abs(_MainTex_ST.xy),
                    float2(1e-8, 1e-8)
                );

                float2 sourceUV =
                    (i.uv - _MainTex_ST.zw) / scale;

                // Exact main texture texel.
                float2 mainPixelF = floor(
                    WrapUV(sourceUV) * mainSize
                );

                int2 mainPixel = int2(
                    clamp(mainPixelF.x, 0.0, mainSize.x - 1.0),
                    clamp(mainPixelF.y, 0.0, mainSize.y - 1.0)
                );

                // exact mip 0 lookup
                float4 tint = _MainTex.Load(
                    int3(mainPixel, 0)
                );

                // Position inside the current MainTex pixel.
                float2 cellUV = frac(
                    WrapUV(sourceUV) * mainSize
                );

                // Map that pixel-local coordinate into SecondTex.
                float2 secondPixelF = floor(
                    cellUV * secondSize
                );

                int2 secondPixel = int2(
                    clamp(secondPixelF.x, 0.0, secondSize.x - 1.0),
                    clamp(secondPixelF.y, 0.0, secondSize.y - 1.0)
                );

                float4 second = _SecondTex.Load(
                    int3(secondPixel, 0)
                );

                return tint * second;
            }

            ENDHLSL
        }
    }
}