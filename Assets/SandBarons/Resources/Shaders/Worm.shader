// Sandworm hide. uv: x round the body (0..1), y along it in metres. Vertex colour r = shade, g = inside of the mouth.
Shader "SB/Worm"
{
    Properties { _Tex ("Leather", 2D) = "gray" {} _Rock ("Rough", 2D) = "gray" {} _Tint ("", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" } Cull Off
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow vertex:vert
        #pragma target 3.5
        #include "SB.cginc"
        sampler2D _Tex, _Rock; float4 _Tint; float _Rich;
        struct Input { float2 uv_Tex; float4 color : COLOR; float3 wn; float3 op; float3 worldPos; };
        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o); o.wn = UnityObjectToWorldNormal(v.normal); o.op = v.vertex.xyz; float3 a = abs(v.normal), t = a.y > a.x && a.y > a.z ? float3(1, 0, 0) : a.x > a.z ? float3(0, 0, 1) : float3(1, 0, 0); v.tangent = float4(normalize(t - v.normal * dot(t, v.normal)), -1);
        }
        // noise that closes up when it has gone once round the body
        float ring (float a, float k, float y) { return lerp(sb_noise(float2(a * k, y)), sb_noise(float2((a - 1) * k, y)), a); }
        // plates of horn: x = distance to the crack, y = a number for the plate. n plates round
        float2 plates (float2 p, float n) { float2 i = floor(p), f = p - i; float a = 9, b = 9, id = 0; [unroll] for (int y = -1; y <= 1; y++) [unroll] for (int x = -1; x <= 1; x++) { float2 o = float2(x, y), c = i + o; c.x = fmod(c.x + n * 4, n); float2 h = float2(sb_hash(c + 2.3), sb_hash(c + 7.9)) * 0.8 + 0.1; float d = length(o + h - f); if (d < a) { b = a; a = d; id = sb_hash(c + 5.1); } else b = min(b, d); } return float2(b - a, id); }
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float a = IN.uv_Tex.x, y = IN.uv_Tex.y, in_ = IN.color.g, up = IN.wn.y; float dist = distance(IN.worldPos, _WorldSpaceCameraPos), near = saturate(1.6 - dist / 45);
            float warp = (ring(a, 9, y * 0.5) - 0.5) * 0.16, s = frac((y + warp) / 1.1), edge = min(s, 1 - s) * 1.1, groove = 1 - smoothstep(0.02, 0.17, edge), fold = 1 - smoothstep(0.0, 0.05, abs(s - 0.36 + (ring(a, 14, y) - 0.5) * 0.06) * 1.1), fold2 = 1 - smoothstep(0.0, 0.04, abs(s - 0.68 + (ring(a, 11, y + 4) - 0.5) * 0.07) * 1.1);
            float3 lt = tex2D(_Tex, float2(a * 6, y * 0.68)).rgb, lf = tex2D(_Tex, float2(a * 17, y * 1.93)).rgb, rk = tex2D(_Rock, float2(a * 3, y * 0.34)).rgb; float g = min(dot(lt, 0.333) * 8.3, 1), g2 = min(dot(lf, 0.333) * 8.3, 1), r = min(dot(rk, 0.333) * 3.5, 1);
            float back = smoothstep(-0.10, 0.62, up + (ring(a, 7, y * 0.8) - 0.5) * 0.35), belly = smoothstep(0.15, -0.55, up);
            float2 pl = plates(float2(a * 16, y * 1.75), 16); float horn = back * (1 - groove) * smoothstep(0.02, 0.16, pl.x), crack = back * (1 - smoothstep(0.0, 0.10, pl.x));
            // height of the skin in metres
            float H = 0.030 * horn * (0.6 + 0.6 * pl.y) - 0.070 * groove - 0.020 * fold * (1 - back * 0.5) - 0.014 * fold2 * (1 - back * 0.5) + (r - 0.4) * 0.030 + (g - 0.3) * 0.022 + (g2 - 0.3) * 0.008 * near; H += (ring(a, 96, y * 1.6) - 0.5) * 0.016 * (0.35 + groove) * near;   // small creases that run along the body
            float2 pq = float2((up - 0.02) * 1.25, (s - 0.5) * 1.1); float pit = 1 - smoothstep(0.035, 0.075, length(pq)), lip = smoothstep(0.05, 0.085, length(pq)) * (1 - smoothstep(0.10, 0.16, length(pq))); H += lip * 0.030 - pit * 0.06;   // it breathes through these
            float3 hide = lerp(float3(0.345, 0.225, 0.150), float3(0.150, 0.100, 0.072), back); hide = lerp(hide, float3(0.470, 0.345, 0.250), belly * 0.8); hide *= (0.55 + r * 1.05) * (0.72 + g * 0.95) * (0.86 + 0.28 * pl.y * back);
            hide *= 1 - groove * 0.58; hide *= 1 - crack * 0.45 * (1 - groove); hide *= 1 - (fold + fold2) * 0.22; hide *= 1 - pit * 0.88; hide = lerp(hide, hide * float3(1.35, 0.95, 0.80), lip * 0.6);
            float sc = abs(ring(a, 5, y * 0.33 + 11) - 0.5), scar = (1 - smoothstep(0.0, 0.012, sc)) * step(0.62, ring(a, 3, y * 0.21 + 30)) * (1 - belly); hide = lerp(hide, float3(0.52, 0.36, 0.28), scar * 0.65); H -= scar * 0.012;
            float occ = IN.color.r * (1 - groove * 0.45) * (1 - pit * 0.6), gls = 0.16 + g * 0.16 + horn * 0.16;
            // sand lies on the back and in the folds
            float lie = saturate(up * 1.25 - 0.20), sand = saturate((sb_noise(float2(a * 40, y * 1.7)) * 0.5 + ring(a, 13, y * 0.7 + 50) * 0.9 - 0.80 + groove * 0.50 + crack * 0.22) * 2.6) * lie; float3 sc2 = float3(0.56, 0.385, 0.235); float gg = 0; float2 gn = 0; if (near > 0.01) sb_grains(float2(a * 8.8, y) + 9, near, sc2, gn, gg);
            hide *= _Tint.rgb; hide = lerp(hide, sc2 * 0.86, sand * 0.88); H += sand * 0.016; gls = lerp(gls, 0.06, sand);
            if (in_ > 0.02)
            {
                float d = saturate(in_ * 1.25 - 0.22); float rib = sin(a * 6.2831853 * 26 + sin(y * 9) * 0.7), f2 = sb_noise(float2(a * 60, y * 7)); H = rib * 0.022 + f2 * 0.030 + sin(y * 17 + f2 * 2) * 0.012;
                hide = lerp(float3(0.44, 0.115, 0.085), float3(0.115, 0.018, 0.018), saturate(d * 1.5)) * (0.70 + 0.45 * f2) * (0.85 + 0.15 * rib); hide = lerp(hide, float3(0.008, 0.002, 0.002), saturate(d * 1.9 - 0.85)); gls = 0.80 - f2 * 0.25; occ = IN.color.r * (1 - d * 0.6);
            }
            if (_Rich > 0.01)
            {
                float3 N = normalize(IN.wn), an = abs(N), dx = ddx(IN.op), dy = ddy(IN.op), r1 = cross(dy, N), r2 = cross(N, dx); float det = dot(dx, r1); float3 gd = sign(det) * (ddx(H) * r1 + ddy(H) * r2) / max(abs(det), 1e-9); float3 T = an.y > an.x && an.y > an.z ? float3(1, 0, 0) : an.x > an.z ? float3(0, 0, 1) : float3(1, 0, 0); T = normalize(T - N * dot(T, N)); float3 B = -cross(N, T); float2 nn = clamp(float2(dot(gd, T), dot(gd, B)), -1.3, 1.3) * saturate(2.2 - dist / 40); o.Normal = normalize(float3(-nn, 1));
            }
            o.Albedo = saturate(hide) * IN.color.r; o.Smoothness = saturate(gls + gg); o.Metallic = 0; o.Occlusion = occ; o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
