// The whole sky in one formula: sun, two moons, stars, haze and the storm.
Shader "SB/Sky"
{
    Properties { _X ("", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" } Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "SB.cginc"
            float4 _SunDir, _FogCol; float _DayK, _LowK, _Storm;
            struct v2f { float4 pos : SV_POSITION; float3 d : TEXCOORD0; };
            v2f vert (float4 v : POSITION) { v2f o; o.pos = UnityObjectToClipPos(v); o.d = v.xyz; return o; }
            float3 moon (float3 d, float3 m, float r, float3 col, float3 sky, float bright)
            {
                float c = dot(d, m); if (c < cos(r * 1.02)) return sky; float3 x = normalize(cross(float3(0, 1, 0), m)), y = cross(m, x); float2 q = float2(dot(d, x), dot(d, y)) / sin(r); float l = dot(q, q);
                float3 n = normalize(x * q.x + y * q.y - m * sqrt(saturate(1 - l))); float li = saturate(dot(n, normalize(_SunDir.xyz + m * -0.35)) * 1.3 + 0.12); float s = 0.62 + 0.75 * sb_noise(q * 3 + 4) * sb_noise(q * 9);
                return lerp(sky, sky * lerp(0.15, 0.95, _DayK) + col * li * s * bright, smoothstep(1.02, 0.97, l));
            }
            half4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.d); float up = saturate(d.y); float s = dot(d, _SunDir.xyz);
                float3 zen = lerp(float3(0.0035, 0.006, 0.017), float3(0.105, 0.225, 0.47), _DayK), mid = lerp(float3(0.008, 0.012, 0.028), float3(0.34, 0.45, 0.60), _DayK);
                float3 c = lerp(mid, zen, pow(up, 0.55)); float side = s * 0.5 + 0.5;
                c += float3(0.95, 0.33, 0.10) * _LowK * pow(side, 3) * exp(-up * 4.5) * 0.9; c += float3(0.42, 0.20, 0.30) * _LowK * (1 - side) * exp(-up * 6) * 0.35;
                float vis = step(-0.03, _SunDir.y) ; c += lerp(float3(1, 0.5, 0.22), float3(1, 0.86, 0.66), saturate(_SunDir.y * 2.5)) * vis * (pow(saturate(s), 14) * 0.24 + pow(saturate(s), 180) * 0.8 + smoothstep(0.99965, 0.99985, s) * 26);
                // stars: one chance in each cell of a cube laid round the sky
                float night = saturate(1 - _DayK * 2.2 - _LowK * 0.5); if (night > 0.01 && d.y > 0)
                {
                    float3 a = abs(d); float2 uv = a.x > a.y && a.x > a.z ? d.yz / a.x + 3 : a.y > a.z ? d.xz / a.y + 7 : d.xy / a.z + 11; float band = pow(saturate(1 - abs(dot(d, normalize(float3(0.55, 0.35, -0.75)))) * 2.4), 2);
                    float2 g = uv * 95, id = floor(g), f = frac(g) - 0.5; float h = sb_hash(id + 0.5), h2 = sb_hash(id + 17.3); float2 o = float2(h2, frac(h2 * 37.1)) * 0.6 - 0.3; float lim = 0.955 - band * 0.09;
                    float st = h > lim ? smoothstep(0.17, 0.0, length(f - o)) * pow((h - lim) / (1 - lim), 2.5) * (0.75 + 0.25 * sin(_Time.y * (2 + h2 * 5) + h2 * 60)) : 0;
                    c += (st * 1.6 * lerp(float3(0.75, 0.85, 1.15), float3(1.15, 0.9, 0.7), h2) + band * (0.010 + 0.022 * sb_noise(uv * 6) * sb_noise(uv * 17)) * float3(0.75, 0.8, 1.05)) * night * saturate(d.y * 6);
                }
                float mb = lerp(1.15, 0.8, _DayK); c = moon(d, normalize(float3(-0.72, 0.42, 0.62)), 0.085, float3(0.55, 0.42, 0.33), c, mb); c = moon(d, normalize(float3(-0.42, 0.55, 0.72)), 0.028, float3(0.6, 0.6, 0.62), c, mb);
                if (d.y > 0.015 && _Cloud > 0.02)
                {
                    float2 at = _WorldSpaceCameraPos.xz + d.xz / max(d.y, 0.03) * 600, to = normalize(_SunDir.xz + 1e-4) * 95; float cl = sb_cloud(at, 6) * smoothstep(0.02, 0.20, d.y);
                    if (cl > 0.004)
                    {
                        float thick = sb_cloud(at + to, 4), li = saturate(1.08 - thick * 0.62), sun = pow(saturate(s), 6); float3 day = lerp(float3(0.42, 0.47, 0.56), float3(1.02, 0.98, 0.93), li), warm = lerp(float3(0.30, 0.19, 0.22), float3(1.25, 0.56, 0.26), li * (0.35 + 0.65 * side)), nig = float3(0.016, 0.021, 0.036) * (0.5 + li);
                        float3 cc = lerp(nig, lerp(day, warm, _LowK * 0.85), _DayK) + float3(1, 0.8, 0.55) * sun * (1 - cl) * 0.6 * _DayK; c = lerp(c, cc, cl * 0.93);
                    }
                }
                c = lerp(c, _FogCol.rgb, exp(-max(d.y, 0) * 11) * 0.92); float bill = 0.8 + 0.4 * sb_noise(float2(atan2(d.x, d.z) * 3, d.y * 5) + _Time.y * 0.4); c = lerp(c, _FogCol.rgb * bill, _Storm * saturate(1.08 - up * 0.35));
                return half4(c, 1);
            }
            ENDCG
        }
    }
}
