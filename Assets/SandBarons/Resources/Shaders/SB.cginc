#ifndef SB_INC
#define SB_INC
float sb_hash (float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
float sb_noise (float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(sb_hash(i), sb_hash(i + float2(1, 0)), f.x), lerp(sb_hash(i + float2(0, 1)), sb_hash(i + float2(1, 1)), f.x), f.y); }

// Clouds: one flat layer 600 m up, the same for the sky and for the shadows on the ground. at = metres on that layer
float _Cloud; float4 _CloudAt;
float sb_fbm (float2 p, int o) { float a = 0.5, s = 0; for (int k = 0; k < o; k++) { s += a * sb_noise(p); p = float2(p.x * 1.6 - p.y * 1.2, p.x * 1.2 + p.y * 1.6) + float2(3.1, 7.7); a *= 0.5; } return s; }
float sb_cloud (float2 at, int o) { float2 p = at / 520 + _CloudAt.xy; float q = sb_fbm(p * 0.35, 3), n = sb_fbm(p + q * 0.6, o); return smoothstep(1 - _Cloud, 1.30 - _Cloud, n * 0.75 + q * 0.35); }

// Single grains of sand: three sizes, each fades out when it gets smaller than a pixel. rgb = colour (1 on average), n = tilt, gl = sparkle
float _Grains, _Fine; float4 sb_h4 (float2 c) { float4 p = frac(float4(c.xyxy) * float4(0.1031, 0.1030, 0.0973, 0.1099)); p += dot(p, p.wzxy + 33.33); return frac((p.xxyz + p.yzzw) * p.zywx); }
void sb_layer (float2 p, float wq, float per4, float2 off, float amount, inout float3 col, inout float2 n, inout float gl)
{
    float a = saturate(1.7 - wq * per4 * 0.55) * amount; if (a <= 0) return;
    // the nearest of four scattered grains, turned so no two layers line up
    float2 q = float2(p.x * off.x - p.y * off.y, p.x * off.y + p.y * off.x) * per4 * 0.25, b = floor(q - 0.5); float d = 9; float2 f = 0; float4 h = 0;
    for (int i = 0; i < 4; i++) { float2 c = b + float2(i & 1, i >> 1); float4 k = sb_h4(c + 517.3); float2 g = q - c - 0.5 - (k.xy - 0.5) * 0.75; g *= float2(0.8 + k.y * 0.45, 0.8 + k.x * 0.45); float e = length(g) / (0.40 + 0.24 * k.w); if (e < d) { d = e; f = g / (0.40 + 0.24 * k.w); h = k; } }
    float m = saturate((1 - d) * 4);
    float3 tint = h.z < 0.13 ? float3(1.42, 1.44, 1.42) : h.z < 0.23 ? float3(0.52, 0.46, 0.44) : h.z < 0.42 ? float3(1.18, 0.94, 0.70) : lerp(float3(0.84, 0.82, 0.80), float3(1.16, 1.12, 1.06), h.w);
    col = lerp(col, col * lerp(float3(0.50, 0.46, 0.44), tint * (1.12 - 0.22 * d * d), m), a); n = lerp(n, n * 0.5 + f * m * 1.05, a); gl = max(gl, step(0.975, h.z) * saturate(1 - d) * a * 0.4);
}
void sb_grains (float2 p, float k, inout float3 col, inout float2 n, inout float gl)
{
    float2 fw = fwidth(p); float wq = max(fw.x, fw.y) * (1 - 0.45 * _Fine); if (_Grains * k <= 0.01) return; k *= _Grains; sb_layer(p, wq, 500, float2(0.91, 0.4146), k, col, n, gl); sb_layer(p.yx, wq, 900, float2(0.6, 0.8), k * 0.7, col, n, gl); sb_layer(p, wq, 1700, float2(0.28, 0.96), k * 0.6, col, n, gl);
    // here and there a small stone
    float a = saturate(1.5 - wq * 57) * k; if (a > 0) { float2 q = frac(p * 0.25 + 0.57) * 104, c = floor(q); float4 h = sb_h4(c + 311); if (h.z > 0.93) { float2 f = q - c - 0.5 - (h.xy - 0.5) * 0.5; float r = 0.10 + 0.16 * h.w * h.w; f.x *= 0.7 + h.y * 0.5; float d = length(f) / r, m = saturate((1 - d) * 6) * a, sh = saturate((1 - length(f + float2(0.03, 0.02)) / (r * 1.35)) * 3) * a; col *= 1 - sh * 0.35 * (1 - m); col = lerp(col, col * lerp(float3(0.62, 0.60, 0.60), float3(1.25, 1.15, 1.0), h.x), m); n = lerp(n, f / r * 1.2, m); } }
}

// Belts: one straight model bent in the vertex shader. bend = height at the start, at the end, -1/0/1 where loads come in from, is it moving; slope = slopes at both ends, lift in the middle, 1 = bend at all
void sb_belt (float4 bend, float4 slope, inout float4 v, inout float3 n)
{
    if (slope.w < 0.5) return; float s = v.z + 0.5, t = saturate(s), x = v.x, k = bend.z; float3 p, f, r;
    if (abs(k) < 0.5 || s >= 1) { p = float3(x, 0, s - 0.5); f = float3(0, 0, 1); r = float3(1, 0, 0); }
    else { float q = x * k, a = t * 1.5707963, c = cos(a), g = sin(a), d = 0.5 - q; p = float3(0.5 - d * g, 0, 0.5 - d * c); f = float3(-c, 0, g); r = float3(g, 0, c); if (s < 0) p.x -= s; p.x *= k; f.x *= k; r *= k; r.x *= k; }
    float a2 = t * t, a3 = a2 * t, h = bend.x * (2 * a3 - 3 * a2 + 1) + slope.x * (a3 - 2 * a2 + t) + bend.y * (3 * a2 - 2 * a3) + slope.y * (a3 - a2) + slope.z * 16 * a2 * (1 - t) * (1 - t);
    float dh = bend.x * (6 * a2 - 6 * t) + slope.x * (3 * a2 - 4 * t + 1) + bend.y * (6 * t - 6 * a2) + slope.y * (3 * a2 - 2 * t) + slope.z * 32 * t * (1 - t) * (1 - 2 * t); if (abs(k) > 0.5) dh /= 0.785;
    h += (s < 0 ? s * slope.x : 0) + (s > 1 ? (s - 1) * slope.y : 0); v.xyz = p + float3(0, v.y + h, 0); n = normalize(r * n.x + float3(0, n.y, 0) + f * (n.z - n.y * dh) + float3(0, n.z * dh * 0.5, 0));
}

// What is drawn in many copies at once gets no light from lamps, so the nearest ones are handed over here (Lamps.cs).
// P: place and range, C: colour (linear) and the cosine of half the cone, D: where a spot points and 1 for a spot
float4 _LampP[8], _LampC[8], _LampD[8]; float _LampN;
float3 sb_lamps (float3 wp, float3 n, float wrap, float thru)
{
    float3 sum = 0; if (_LampN < 0.5) return 0; for (int i = 0; i < 8; i++)
    {
        if (i >= (int)_LampN) break; float3 d = _LampP[i].xyz - wp; float q = dot(d, d) / (_LampP[i].w * _LampP[i].w); if (q >= 1) continue; d = normalize(d); float a = saturate((1 - q) * (1 - q)) / (1 + 25 * q);
        if (_LampD[i].w > 0.5) { float c = dot(-d, _LampD[i].xyz); a *= smoothstep(_LampC[i].w, lerp(_LampC[i].w, 1, 0.6), c); } float nl = dot(n, d); sum += _LampC[i].rgb * a * (saturate(nl * (1 - wrap) + wrap) + saturate(-nl) * thru);
    }
    return sum;
}
#endif
