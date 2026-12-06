Shader "Custom/GUI/TextShader_WithDepthCulling"
{
    Properties
    {
        _MainTex ("Font Texture", 2D) = "white" {}
        _Color   ("Text Color",    Color) = (1,1,1,1)
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
        }

        // normal alpha blending for the font
        Blend SrcAlpha OneMinusSrcAlpha

        // let the text be hidden by geometry in front of it
        ZWrite Off
        ZTest LEqual
        Cull Off

        LOD 200

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0

            float4x4 unity_ObjectToWorld;
            float4x4 unity_MatrixVP;
            float4 _MainTex_ST;

            struct Vertex_Stage_Input
            {
                float4 pos : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Vertex_Stage_Output
            {
                float2 uv : TEXCOORD0;
                float4 pos : SV_POSITION;
            };

            Vertex_Stage_Output vert(Vertex_Stage_Input v)
            {
                Vertex_Stage_Output o;

                o.uv = (v.uv * _MainTex_ST.xy) + _MainTex_ST.zw;
                o.pos = mul(unity_MatrixVP, mul(unity_ObjectToWorld, v.pos));

                return o;
            }

            Texture2D<float4> _MainTex;
            SamplerState sampler_MainTex;
            float4 _Color;

            struct Fragment_Stage_Input
            {
                float2 uv : TEXCOORD0;
            };

            float4 frag(Fragment_Stage_Input i) : SV_TARGET
            {
                // texture contains the font shape, color just tints it
                return _MainTex.Sample(sampler_MainTex, i.uv) * _Color;
            }
            ENDHLSL
        }
    }

    Fallback "UI/Default"
}