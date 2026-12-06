Shader "Custom/Shine"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        
        _ShineTex("Shine Texture", 2D) = "white" {}
        _ShineIntensity("Shine Intensity", Range(0, 1)) = 0
        _ShineDisplacement("Shine Displacement", Range(0, 2)) = 0
        _ShineRotation("Shine Rotation Angle", Range(0,180)) = 0
        _ShineSpeed("Shine Speed", Float) = 1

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
            "CanUseMultipleObjects"="True"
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
            #pragma target 2.0
            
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
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 texcoord  : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            
            sampler2D _MainTex;
            fixed4 _Color;
            fixed4 _TextureSampleAdd;
            float4 _ClipRect;
            float4 _MainTex_ST;
            
            sampler2D _ShineTex;
            float _ShineIntensity;
            float _ShineDisplacement;
            float _ShineRotation;
            float _ShineSpeed;
            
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
            
            fixed4 frag(v2f IN) : SV_Target
            {
                half4 color1 = (tex2D(_MainTex, IN.texcoord) + _TextureSampleAdd) * IN.color;
                
                float sinX = sin((_ShineRotation * 3.14159265359) / 180);
                float cosX = cos((_ShineRotation * 3.14159265359) / 180);
                float2x2 rotationMatrix = float2x2(cosX, -sinX, sinX, cosX);
                
                float2 shineUV = mul(IN.texcoord.xy, rotationMatrix);

                float timeOffset = _Time.y * _ShineSpeed;
                
                float2 finalShineUV = shineUV + _ShineDisplacement;
                finalShineUV.x += timeOffset;
                
                float4 color2 = tex2D(_ShineTex, finalShineUV);
                
                // fade edge so no abrupt cut when looping
                float edgeFade = smoothstep(0.0, 0.15, IN.texcoord.x) * smoothstep(1.0, 0.85, IN.texcoord.x);
                color2.a *= edgeFade;

                // soften alpha transition
                color2.a = smoothstep(0.0, 1.0, color2.a);

                color1 = lerp(color1, (color2 * color1.a) + color1, color2.a * _ShineIntensity);
                
                #ifdef UNITY_UI_CLIP_RECT
                color1.a *= UnityGet2DClipping(IN.worldPosition.xy, _ClipRect);
                #endif
                
                #ifdef UNITY_UI_ALPHACLIP
                clip (color1.a - 0.001);
                #endif
                
                return color1;
            }
            ENDCG
        }
    }
}