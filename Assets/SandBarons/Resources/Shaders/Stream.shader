// Sand that lies on a belt: one long heap that swells and thins out, bent like the belt below it.
// _FD how much lies at 0, 1/4, 1/2, 3/4 of the belt; _FE: at its end, how far it has moved, -, -; _FR and _FB: how much of it is red and black (x..w), the ends in _FE.zw
Shader "SB/Stream"
{
    Properties { _Sand ("", 2D) = "gray" {} _SandN ("", 2D) = "bump" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert addshadow noforwardadd
        #pragma multi_compile_instancing
        #pragma instancing_options maxcount:200
        #pragma target 3.5
        #include "SB.cginc"
        sampler2D _Sand, _SandN;
        UNITY_INSTANCING_BUFFER_START(P) UNITY_DEFINE_INSTANCED_PROP(float4, _Bend) UNITY_DEFINE_INSTANCED_PROP(float4, _Slope) UNITY_DEFINE_INSTANCED_PROP(float4, _FD) UNITY_DEFINE_INSTANCED_PROP(float4, _FE) UNITY_DEFINE_INSTANCED_PROP(float4, _FR) UNITY_DEFINE_INSTANCED_PROP(float4, _FB) UNITY_INSTANCING_BUFFER_END(P)
        struct Input { float3 lit; float3 at; float2 mix2; float thick; };
        float sb_along (float4 a, float e, float s) { s = saturate(s) * 4; float k = min(floor(s), 3), f = s - k; f = f * f * (3 - 2 * f); float x = k < 0.5 ? a.x : k < 1.5 ? a.y : k < 2.5 ? a.z : a.w, y = k < 0.5 ? a.y : k < 1.5 ? a.z : k < 2.5 ? a.w : e; return lerp(x, y, f); }
        float3 Lie (float x, float s, float4 fd, float4 fe)
        {
            float d = sb_along(fd, fe.x, s), h = 1 - exp(-d * 0.95), u = s - fe.y; float lump = sb_noise(float2(u * 7.3, x * 1.6 + 3)) * 0.6 + sb_noise(float2(u * 17, x * 4.1)) * 0.4;
            float w = 0.085 + 0.215 * h + (sb_noise(float2(u * 9, x > 0 ? 5 : 11)) - 0.5) * 0.045; float y = 0.349 + h * 0.185 * (1 - pow(abs(x), 1.8)) * (0.70 + 0.60 * lump); if (d < 0.03) y = 0.30; return float3(x * w, y, s - 0.5);
        }
        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o); float4 fd = UNITY_ACCESS_INSTANCED_PROP(P, _FD), fe = UNITY_ACCESS_INSTANCED_PROP(P, _FE); float x = v.vertex.x, s = v.vertex.z + 0.5;
            float3 p = Lie(x, s, fd, fe), a = Lie(x + 0.05, s, fd, fe) - Lie(x - 0.05, s, fd, fe), b = Lie(x, s + 0.02, fd, fe) - Lie(x, s - 0.02, fd, fe); v.vertex.xyz = p; v.normal = normalize(cross(b, a)); if (v.normal.y < 0) v.normal = -v.normal;
            o.at = float3(p.x, p.y, s - fe.y); o.mix2 = float2(sb_along(UNITY_ACCESS_INSTANCED_PROP(P, _FR), fe.z, s), sb_along(UNITY_ACCESS_INSTANCED_PROP(P, _FB), fe.w, s)); o.thick = 1 - abs(x);
            sb_belt(UNITY_ACCESS_INSTANCED_PROP(P, _Bend), UNITY_ACCESS_INSTANCED_PROP(P, _Slope), v.vertex, v.normal); v.tangent = float4(1, 0, 0, -1); o.lit = sb_lamps(mul(unity_ObjectToWorld, v.vertex).xyz, UnityObjectToWorldNormal(v.normal), 0.1, 0);
        }
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float2 p = IN.at.xz; float3 t = tex2D(_Sand, p * 0.8).rgb; float l = dot(t, float3(.3, .6, .1)) * 2.05, br = sb_noise(p * float2(14, 9)) - 0.5; float3 c = float3(0.70, 0.47, 0.285);
            c = lerp(c, float3(0.50, 0.155, 0.060), saturate(smoothstep(0.25, 0.75, IN.mix2.x + br * 0.7 * step(0.02, IN.mix2.x)))); c = lerp(c, float3(0.055, 0.048, 0.054), saturate(smoothstep(0.25, 0.75, IN.mix2.y + br * 0.7 * step(0.02, IN.mix2.y)))); c *= l * (0.88 + 0.24 * sb_noise(p * 5));
            float3 n = UnpackNormal(tex2D(_SandN, p * 0.8)); n.xy *= 0.9; float g = 0; sb_grains(p + 40, 1, c, n.xy, g); o.Albedo = c * lerp(0.72, 1, saturate(IN.thick * 5)); o.Normal = normalize(n); o.Smoothness = 0.08 + g; o.Metallic = 0; o.Emission = o.Albedo * IN.lit; o.Occlusion = lerp(0.6, 1, saturate(IN.thick * 4)); o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
