#ifndef SB_INC
#define SB_INC
float sb_hash (float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
float sb_noise (float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(sb_hash(i), sb_hash(i + float2(1, 0)), f.x), lerp(sb_hash(i + float2(0, 1)), sb_hash(i + float2(1, 1)), f.x), f.y); }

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
#endif
