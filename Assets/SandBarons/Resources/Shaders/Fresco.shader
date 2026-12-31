// Paint on old plaster. Where the plaster has fallen off, the stone of the wall behind shows.
Shader "SB/Fresco"
{
    Properties { _Tex ("", 2D) = "white" {} _Stone ("", 2D) = "gray" {} }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        CGPROGRAM
        #pragma surface surf Standard alphatest:_Zero vertex:vert
        #pragma target 3.0
        #include "SB.cginc"
        sampler2D _Tex, _Stone; struct Input { float2 uv_Tex; float3 worldPos; float4 color : COLOR; };
        void vert (inout appdata_full v) { float3 t = abs(v.normal.x) > abs(v.normal.z) ? float3(0, 0, 1) : float3(1, 0, 0); v.tangent = float4(t, -1); }
        float hold (float2 q) { float n = sb_noise(q * 1.3) * 0.50 + sb_noise(q * 3.7 + 9) * 0.28 + sb_noise(q * 11 + 4) * 0.15 + sb_noise(q * 31) * 0.07; return n; }
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float2 uv = IN.uv_Tex, q = float2(uv.x * 8, uv.y) + IN.color.g * 37; float h = hold(q), rim = min(uv.y, 1 - uv.y); h += smoothstep(0.05, 0.0, rim) * 0.12 - 0.02; float cut = 0.655; clip(cut - h);
            float3 c = tex2D(_Tex, uv).rgb; float g = min(dot(tex2D(_Stone, q * 0.9).rgb, 0.333) * 4.2, 1); c *= 0.70 + g * 0.9; float worn = smoothstep(0.42, 0.66, sb_noise(q * 2.3 + 60) * 0.6 + sb_noise(q * 9 + 3) * 0.4); c = lerp(c, float3(0.46, 0.36, 0.235) * (0.7 + g), worn * 0.50); float edge = smoothstep(cut - 0.045, cut, h); c = lerp(c, float3(0.52, 0.43, 0.31), edge * 0.7);
            float e = 0.03; float3 n = float3(hold(q + float2(e, 0)) - h, hold(q + float2(0, e)) - h, 0) * 2.2; o.Normal = normalize(float3(-n.x * (0.25 + edge * 2), -n.y * (0.25 + edge * 2), 1)); o.Albedo = c * 0.82; o.Smoothness = 0.10 + 0.12 * (1 - worn); o.Metallic = 0; o.Occlusion = 1; o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
