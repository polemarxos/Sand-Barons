// The little desert on the map table: coloured from above like the map, with fine grains of its own.
Shader "SB/Relief"
{
    Properties { _MainTex ("", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard addshadow
        #pragma target 3.0
        #include "SB.cginc"
        sampler2D _MainTex; struct Input { float2 uv_MainTex; };
        void surf (Input IN, inout SurfaceOutputStandard o) { float2 p = IN.uv_MainTex; float3 c = tex2D(_MainTex, p).rgb; float g = sb_noise(p * 900) * 0.6 + sb_noise(p * 2300) * 0.4; o.Albedo = c * c * (0.52 + 0.30 * g); o.Smoothness = 0.12; o.Metallic = 0; o.Normal = normalize(float3(g - 0.5, sb_noise(p * 900 + 7) - 0.5, 3)); o.Alpha = 1; }
        ENDCG
    }
    FallBack "Diffuse"
}
