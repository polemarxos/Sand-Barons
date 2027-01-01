#ifndef SB_STORM
#define SB_STORM
sampler3D _StNoise;
// The sandstorm as a body of dust in the air: a wall with rolling heads that comes over the desert, and the streaming air inside it.
float4 _StAt;     // xy = towards where the wind comes from, z = how far the front still is from the middle of the map, w = time
float4 _StBody;   // x = height of the wall, y = how much of it there is, z = how much the air streams round the eye, w = day
float4 _StSun, _StSunC, _StSky, _StDust;
#define NS(p) tex3Dlod(_StNoise, float4(p, 0))
// how much dust hangs at a point of the wall. fine = 0 leaves the small curls out
float st_body (float3 p, float fine)
{
    float2 up = _StAt.xy; float s = dot(p.xz, up) - _StAt.z, l = p.x * up.y - p.z * up.x, H = _StBody.x;
    float k = H / 340; float3 q = float3(s, p.y, l) / k;
    q.x -= q.z * q.z * 0.00016;                                           // it comes as a wide bow
    float lob = NS(float3(q.z * 0.00105, 0.31, _StAt.w * 0.0006)).r, lob2 = NS(float3(q.z * 0.0034, 0.77, _StAt.w * 0.0013)).r;
    lob = 1 - (1 - lob) * (1 - lob) * 1.35; lob2 = 1 - (1 - lob2) * (1 - lob2) * 1.35;   // round heads
    q.x += (lob - 0.5) * 260 + (lob2 - 0.5) * 90;
    float top = 340 * (0.70 + 0.34 * lob + 0.14 * (lob2 - 0.5));
    float y = q.y / top, nose = 26 * sin(saturate(y * 2.4) * 3.1416) - 95 * y * y;      // the foot drags, the chest hangs over, the head lies back
    float in_ = q.x + nose, d = min(in_ / 70, (1 - y) * 2.6 ); if (d < -0.8) return 0;
    float3 w = float3(q.x * 0.9, q.y + _StAt.w * 5.5, q.z); w.y -= in_ * 0.25; float n = NS(w * 0.0034 + float3(_StAt.w * 0.004, 0, 0)).r;
    float e = n * 1.22 + NS(w * 0.0105 + 0.37).r * 0.62; if (fine > 0.5) e += (NS(w * 0.034 + float3(0, _StAt.w * 0.012, 0.2)).g - 0.5) * 0.34;
    float v = saturate((d + e - 1.14) * 3.2); return v * v * saturate(q.y * 0.2 + 1);
}
// the air inside: gusts that run with the wind, thick over the ground
float st_air (float3 p, float ground)
{
    float2 up = _StAt.xy; float s = dot(p.xz, up) + _StAt.w * 15, l = p.x * up.y - p.z * up.x, h = p.y - ground;
    float a = NS(float3(s * 0.011, p.y * 0.022 + _StAt.w * 0.02, l * 0.019)).r, b = NS(float3(s * 0.035 + _StAt.w * 0.11, h * 0.075, l * 0.075)).g, c = NS(float3(s * 0.0031, 0.4, l * 0.0055)).r;
    float low = exp(-max(h, 0) * 0.55); return (0.16 + 2.1 * smoothstep(0.38, 0.72, a) + 1.0 * (b - 0.40)) * (0.45 + 1.1 * c) + low * 2.8 * smoothstep(0.42, 0.72, b);
}
float st_ph (float c, float g) { float q = 1 + g * g - 2 * g * c; return (1 - g * g) / (q * sqrt(q)); }
// eye, direction, how far it is clear; gives back light and what shines through
float4 st_march (float3 o, float3 r, float far, float jit, float ground)
{
    float3 sum = float3(0, 0, 0); float T = 1; float c = dot(r, _StSun.xyz); float ph = 0.55 + 0.30 * st_ph(c, 0.55) + 0.12 * st_ph(c, 0.86);
    if (_StBody.z > 0.01)
    {
        float t = 0.4 + jit * 0.9, st = 1.0; float end = min(far, 130);
        [loop] for (int i = 0; i < 26; i++)
        {
            if (t > end || T < 0.02) break; float3 p = o + r * t; float a = max(st_air(p, ground), 0) * 0.030 * _StBody.z, e = exp(-a * st);
            float h = saturate((p.y - ground) / 40); float3 li = _StSunC.rgb * _StSun.w * ph * (0.34 + 0.45 * h) + _StSky.rgb * (0.72 + 0.4 * h); sum += T * (1 - e) * li * _StDust.rgb; T *= e; t += st; st *= 1.13;
        }
    }
    if (_StBody.y > 0.01)
    {
        float2 up = _StAt.xy; float k = _StBody.x / 340, vs = dot(r.xz, up), s0 = dot(o.xz, up) - _StAt.z + 260 * k, t0 = 0, t1 = min(far, 6000);
        if (abs(vs) > 1e-4) { float ta = -s0 / vs; if (s0 < 0) { if (vs <= 0) t1 = -1; t0 = max(t0, ta); } else if (vs < 0) t1 = min(t1, ta); } else if (s0 < 0) t1 = -1;
        float H = 430 * k; if (r.y > 1e-4) t1 = min(t1, (H - o.y) / r.y); if (r.y < -1e-4) t1 = min(t1, (ground - 30 - o.y) / r.y);
        if (t1 > t0)
        {
            float st = (7 + t0 * 0.008) * k * 1.6, t = t0 + jit * st; float3 L = _StSun.xyz;
            [loop] for (int i = 0; i < 60; i++)
            {
                if (t > t1 || T < 0.015) break; float3 p = o + r * t; float a = st_body(p, 1);
                if (a > 0.004)
                {
                    float sh = st_body(p + L * 16 * k, 1) * 16 + st_body(p + L * 42 * k, 0) * 30 + st_body(p + L * 95 * k, 0) * 62; sh *= 0.042; float h = saturate(p.y / (330 * k));
                    float lit = exp(-sh) * 0.86 + exp(-sh * 0.25) * 0.20; float pow_ = 1 - 0.55 * exp(-a * 3.2);
                    float open = 1 - 0.78 * st_body(p + float3(-up.x * 0.6, 0.8, -up.y * 0.6) * 24 * k, 0);
                    float3 li = _StSunC.rgb * lit * pow_ * ph * 1.35 + _StSky.rgb * open * (0.16 + 0.80 * h);
                    float e = exp(-a * 0.060 * st / k); float hz = 1 - exp(-t * 0.00020); float3 col = lerp(li * _StDust.rgb * lerp(float3(0.58, 0.50, 0.44), float3(1, 1, 1), smoothstep(0.0, 0.7, h)), _StSky.rgb * 0.62 + _StSunC.rgb * 0.16, hz);
                    sum += T * (1 - e) * col * _StBody.y; T *= lerp(1, e, _StBody.y); t += st * (a > 0.5 ? 0.8 : 1); st *= 1.02;
                }
                else t += st * 1.25;
            }
        }
    }
    return float4(sum, T);
}
#endif
