Shader "Custom/Diffuse/Lightmap"
{
    Properties
    {
        _TintColor ("TintColor", Color) = (1,1,1,1)
        _MainTex ("Base (RGB)", 2D) = "white" {}
        _LightMap ("Lightmap (RGB)", 2D) = "black" {}
        _LightIntensity ("Light Intensity", Range(0,2)) = 1
        _Cutoff ("Alpha cutoff", Range(0,1)) = 0.5
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        LOD 200

        CGPROGRAM
        // Surface shader: Unity generates ForwardBase / ForwardAdd / ShadowCaster
        // passes for us, so the object automatically reacts to every light in the
        // scene (on/off, intensity, color, multiple lights) with no manual tuning.
        // "alphatest:_Cutoff" also makes the auto-generated shadow pass respect
        // the cutout correctly.
        #pragma surface surf Lambert alphatest:_Cutoff addshadow

        sampler2D _MainTex;
        sampler2D _LightMap;
        fixed4 _TintColor;
        float _LightIntensity;

        struct Input
        {
            float2 uv_MainTex;
            float2 uv2_LightMap; // "uv2_" prefix = auto-pulled from UV channel 2
        };

        void surf (Input IN, inout SurfaceOutput o)
        {
            fixed4 col = tex2D(_MainTex, IN.uv_MainTex) * _TintColor;
            fixed4 lm = tex2D(_LightMap, IN.uv2_LightMap);

            // External lightmap modulates the surface's base reflectance.
            // Unity's Lambert lighting model then multiplies this by whatever
            // real lights (+ shadows + ambient) are actually in the scene.
            o.Albedo = col.rgb * lm.rgb * _LightIntensity;
            o.Alpha = col.a * lm.a;
        }
        ENDCG
    }

    Fallback "Transparent/Cutout/VertexLit"
}
