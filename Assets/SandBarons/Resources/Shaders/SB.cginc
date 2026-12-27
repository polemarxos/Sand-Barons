#ifndef SB_INC
#define SB_INC
float sb_hash (float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
float sb_noise (float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(sb_hash(i), sb_hash(i + float2(1, 0)), f.x), lerp(sb_hash(i + float2(0, 1)), sb_hash(i + float2(1, 1)), f.x), f.y); }
#endif
