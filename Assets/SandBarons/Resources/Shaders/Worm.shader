// Sandworm hide. uv: x round the body, y along it in metres. Vertex colour r = shade, g = inside of the mouth.
Shader "SB/Worm"
{
    Properties { _Tex ("", 2D) = "gray" {} _Nor ("", 2D) = "bump" {} _Tint ("", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" } Cull Off
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow vertex:vert
        #pragma target 3.0
        #include "SB.cginc"
        sampler2D _Tex, _Nor; float4 _Tint; struct Input { float2 uv_Tex; float4 color : COLOR; float3 wn; };
        void vert (inout appdata_full v, out Input o) { UNITY_INITIALIZE_OUTPUT(Input, o); o.wn = UnityObjectToWorldNormal(v.normal); }
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float2 u = float2(IN.uv_Tex.x * 5, IN.uv_Tex.y * 0.45); float3 t = tex2D(_Tex, u).rgb; float g = dot(t, 0.333); float in_ = IN.color.g;
            float seg = abs(frac(IN.uv_Tex.y / 1.1) - 0.5) * 2, groove = smoothstep(0.8, 1, seg); float back = saturate(IN.wn.y * 0.5 + 0.5);
            float3 hide = lerp(float3(0.40, 0.27, 0.18), float3(0.20, 0.125, 0.085), back) * (0.45 + g * 1.4) * (1 - groove * 0.65);
            hide = lerp(hide, float3(0.56, 0.38, 0.23), saturate(IN.wn.y - 0.55) * 0.9 * sb_noise(IN.uv_Tex * float2(9, 1.2)));
            hide *= _Tint.rgb; float3 maw = lerp(float3(0.22, 0.045, 0.035), float3(0.02, 0.004, 0.004), saturate(in_ * 1.3 - 0.3));
            o.Albedo = lerp(hide, maw, step(0.02, in_)) * IN.color.r; o.Smoothness = lerp(0.18 + g * 0.2, 0.7, step(0.02, in_)); o.Metallic = 0; o.Normal = normalize(UnpackNormal(tex2D(_Nor, u)) * float3(1.3, 1.3, 1)); o.Occlusion = IN.color.r; o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
