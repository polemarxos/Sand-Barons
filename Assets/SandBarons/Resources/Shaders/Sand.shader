// The desert. Vertex colour: r = how thin the sand is over the rock, g = freshly dug, b = open sky, a = worth of the sand on top (1 light .. 6 black).
Shader "SB/Sand"
{
    Properties { _Sand ("", 2D) = "white" {} _SandN ("", 2D) = "bump" {} _Dune ("", 2D) = "white" {} _DuneN ("", 2D) = "bump" {} _Bed ("", 2D) = "white" {} _BedN ("", 2D) = "bump" {} _Grav ("", 2D) = "gray" {} _GravN ("", 2D) = "bump" {} _Floors ("", 2DArray) = "" {} _FloorsN ("", 2DArray) = "" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Dune fullforwardshadows vertex:vert addshadow
        #pragma target 3.5
        #include "SB.cginc"
        UNITY_DECLARE_TEX2DARRAY(_Floors); UNITY_DECLARE_TEX2DARRAY(_FloorsN); float _Lands;
        float _Wind, _Ultra, _StormK; float4 _Pools[9]; sampler2D _RunT, _Green, _Land; float4 _Cam;
        // one sampler for all that tiles, or there would be too many
        UNITY_DECLARE_TEX2D(_Sand); UNITY_DECLARE_TEX2D_NOSAMPLER(_SandN); UNITY_DECLARE_TEX2D_NOSAMPLER(_Dune); UNITY_DECLARE_TEX2D_NOSAMPLER(_DuneN); UNITY_DECLARE_TEX2D_NOSAMPLER(_Bed); UNITY_DECLARE_TEX2D_NOSAMPLER(_BedN); UNITY_DECLARE_TEX2D_NOSAMPLER(_Grav); UNITY_DECLARE_TEX2D_NOSAMPLER(_GravN);
        #define TS(t, uv) UNITY_SAMPLE_TEX2D_SAMPLER(t, _Sand, uv)
        UNITY_DECLARE_TEX2D(_PrintT); UNITY_DECLARE_TEX2D_NOSAMPLER(_PrintF); float4 _PrintAt, _PrintFar; float3 _SbSun;
        float4 _Holes[12]; float4 _HoleY[12]; float _HoleN;   // mouths of caves: xz and radius, height of the rock there
        struct Input { float3 wp; float4 color : COLOR; float3 wn; };
        struct SO { fixed3 Albedo; fixed3 Normal; half3 Emission; half Rough; half Glint; fixed Alpha; half Occ; half Gloss; };
        void vert (inout appdata_full v, out Input o) { UNITY_INITIALIZE_OUTPUT(Input, o); o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
            // sand slides down to the lip of a cave mouth
            [branch] if (_HoleN > 0.5) for (int hk = 0; hk < 12; hk++) { if (hk >= (int)_HoleN) break; if (abs(_HoleY[hk].y) < 0.001) continue; float hd = distance(o.wp.xz, _Holes[hk].xy); if (hd < 4) o.wp.y = min(o.wp.y, _HoleY[hk].y + 0.16 + max(0, hd - 1.75) * 0.75); } v.vertex = mul(unity_WorldToObject, float4(o.wp, 1)); o.wn = UnityObjectToWorldNormal(v.normal); v.tangent = float4(1, 0, 0, -1); }
        // sand scatters: soft at the edge of light, a little warm glow against the sun, tiny glints
        half4 LightingDune (SO s, half3 V, UnityGI gi)
        {
            half3 L = gi.light.dir, H = normalize(L + V); half nl = dot(s.Normal, L);
            half d = saturate(nl * 0.86 + 0.14); d = lerp(saturate(nl), d, 0.7);
            #ifdef UNITY_PASS_FORWARDBASE
            half lw = 1 - saturate(L.y); lw *= lw; d *= 1 + 1.25 * lw * lw;   // rough grains throw back much more of a low sun than a flat surface would
            #endif
            half rim = pow(1 - saturate(dot(s.Normal, V)), 4) * saturate(dot(-V, L) * 0.5 + 0.5) * 0.22;
            half sp = pow(saturate(dot(s.Normal, H)), 24) * 0.10 * (1 - s.Rough) + s.Glint * pow(saturate(dot(s.Normal, H)), 8) * 2.2;
            half3 amb = gi.indirect.diffuse;
            #ifdef UNITY_PASS_FORWARDBASE
            amb = max(amb, lerp(unity_AmbientGround.rgb, unity_AmbientSky.rgb, s.Normal.y * 0.5 + 0.5) * 0.85);   // many lamps on one piece of ground can push the sum below zero
            #endif
            half3 sky = 0; if (s.Gloss > 0.01) { half3 R = reflect(-V, s.Normal); half fr = 0.05 + 0.95 * pow(1 - saturate(dot(s.Normal, V)), 5); sp += pow(saturate(dot(R, L)), 260) * 7 * s.Gloss;
            #ifdef UNITY_PASS_FORWARDBASE
            sky = lerp(unity_AmbientEquator.rgb, unity_AmbientSky.rgb, saturate(R.y * 1.6)) * fr * s.Gloss * 1.5;
            #endif
            }
            half4 c; c.rgb = sky + s.Albedo * (gi.light.color * (d + rim) + amb * s.Occ) + gi.light.color * sp * saturate(nl * 3); c.a = 1; return c;
        }
        void LightingDune_GI (SO s, UnityGIInput data, inout UnityGI gi) { gi = UnityGlobalIllumination(data, 1, s.Normal); }
        // noise smeared along the slope: threads of sand
        float sb_run (float2 p, float2 d) { float v = 0; for (int i = 0; i < 5; i++) { float2 q = p + d * (i - 2) * 0.11; v += sb_noise(q * 17) * 0.6 + sb_noise(q * 41) * 0.4; } return v * 0.2; }
        // how much a point belongs to a land: 0 rift, 1 city, 2 deeps, 3 glass (the same sum as Field.Land)
        float4 sb_lands (float2 p) { float d = length(p); float2 q = p / max(d, 1) * 0.70711; return smoothstep(62, 92, d) * smoothstep(0.55, 0.86, float4(q.x + q.y, q.y - q.x, -q.x - q.y, q.x - q.y)) * _Lands; }
        // six-sided columns: xy = the middle of the cell, z = distance to the edge
        float3 sb_hex (float2 p) { float2 s = float2(1, 1.7320508), a = frac(p / s) * s - s * 0.5, b = frac((p - s * 0.5) / s) * s - s * 0.5, g = dot(a, a) < dot(b, b) ? a : b; float2 e = abs(g); return float3(p - g, 0.5 - max(dot(e, s * 0.5), e.x)); }
        // straight cracks: how far to the border between the two nearest points
        float sb_crack (float2 p) { float2 i = floor(p), f = p - i; float a = 9, b = 9; for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { float2 o = float2(x, y), h = float2(sb_hash(i + o + 2.3), sb_hash(i + o + 7.9)); float d = length(o + h - f); if (d < a) { b = a; a = d; } else b = min(b, d); } return b - a; }
        // a round mosaic in the paving of the old city
        void sb_mosaic (float2 p, inout float3 col, inout half2 n)
        {
            float2 c = floor(p / 17) , h = float2(sb_hash(c + 3.1), sb_hash(c + 8.7)), m = p - (c + 0.35 + 0.3 * h) * 17; float r = length(m), R = 2.6 + 2 * h.x; if (h.y < 0.45 || r > R) return;
            float ring = floor(r / 0.13), cnt = max(6, floor(ring * 6.283)), an = atan2(m.y, m.x) / 6.2831853 + 0.5, t = an * cnt; float2 f = float2(frac(t), frac(r / 0.13)); float2 id = float2(floor(t), ring); float edge = min(min(f.x, 1 - f.x) , min(f.y, 1 - f.y)), fade = saturate(1 - fwidth(r) * 9);
            float ray = abs(frac(an * 8) - 0.5) * 2, k = r / R; float3 cream = float3(0.52, 0.44, 0.31), blue = float3(0.045, 0.17, 0.21), red = float3(0.30, 0.075, 0.035), gold = float3(0.46, 0.27, 0.06);
            float3 a = k > 0.92 ? blue : k > 0.86 ? cream : k > 0.78 ? (frac(an * 24) < 0.5 ? red : cream) : k > 0.72 ? blue : k > 0.2 ? (ray > (k - 0.2) * 1.9 ? gold : ray > (k - 0.2) * 1.9 - 0.16 ? red : blue) : k > 0.12 ? cream : red;
            a *= 0.75 + 0.5 * sb_hash(id + c); a = lerp(a, float3(0.12, 0.09, 0.06), (1 - smoothstep(0.04, 0.12, edge)) * fade); float worn = smoothstep(0.30, 0.45, sb_noise(p * 0.9 + 5)); col = lerp(col, a * 0.8 * (0.8 + 0.4 * sb_noise(p * 6)), worn); n = lerp(n, n * 0.35, worn);
        }
        // footprints and tyre marks: height in metres at a point, from the fine map near the camera or the coarse one
        float sb_pressN (float2 q) { float2 v = UNITY_SAMPLE_TEX2D_LOD(_PrintT, q, 0).rg; return v.y * 0.020 * (1 - v.x) - v.x * 0.056; }
        float sb_pressF (float2 q) { float2 v = UNITY_SAMPLE_TEX2D_SAMPLER(_PrintF, _PrintT, q).rg; return v.y * 0.020 * (1 - v.x) - v.x * 0.056; }
        void sb_prints (float2 p, float dist, float soft, inout float3 col, inout half2 n, inout half occ)
        {
            if (_PrintAt.z < 1) return; float2 q = (p - _PrintAt.xy) / _PrintAt.z + 0.5, c = abs(q - 0.5); float in_ = saturate((0.49 - max(c.x, c.y)) * 40) * saturate(2 - dist / 11), h = 0; float2 g = 0; float sh = 0; float2 L = _SbSun.xz / max(_SbSun.y, 0.18);
            if (in_ > 0.01) { float e = _PrintAt.w, m = e * _PrintAt.z; h = sb_pressN(q); float hx = sb_pressN(q + float2(e, 0)), hz = sb_pressN(q + float2(0, e)), hX = sb_pressN(q - float2(e, 0)), hZ = sb_pressN(q - float2(0, e)); g = float2(hx - hX, hz - hZ) / (2 * m); float2 s = L * 0.020; sh = saturate((sb_pressN(q + s / _PrintAt.z) - h - 0.020) * 60) * 0.6 + saturate((sb_pressN(q + s * 0.45 / _PrintAt.z) - h - 0.009) * 90) * 0.4; h *= in_; g *= in_; sh *= in_; }
            if (in_ < 0.99 && _PrintFar.z > 1) { float2 f = (p - _PrintFar.xy) / _PrintFar.z + 0.5, d = abs(f - 0.5); float k = (1 - in_) * saturate((0.49 - max(d.x, d.y)) * 20); if (k > 0.01) { float e = _PrintFar.w, m = e * _PrintFar.z, a = sb_pressF(f), b = sb_pressF(f + float2(e, 0)), b2 = sb_pressF(f + float2(0, e)); h += a * k; g += float2(b - a, b2 - a) / m * k * 1.6; } }
            h *= soft; g *= soft; n -= clamp(g * 1.15, -1.1, 1.1); float deep = saturate(-h * 24); col *= (1 - deep * 0.26) * (1 - sh * soft * 0.42 * saturate(_SbSun.y * 6)); col *= 1 + saturate(h * 40) * 0.10; occ *= 1 - deep * 0.30;
        }
        void surf (Input IN, inout SO o)
        {
            [branch] if (_HoleN > 0.5) for (int hk = 0; hk < 12; hk++) { if (hk >= (int)_HoleN) break; float2 hd = IN.wp.xz - _Holes[hk].xy; float hr = length(hd); if (_Holes[hk].w > 0.5) { float2 cs = _HoleY[hk].zw; hr = max(abs(hd.x * cs.y - hd.y * cs.x), abs(hd.x * cs.x + hd.y * cs.y)); } if (hk < (int)_HoleN && IN.wp.y < _HoleY[hk].x && hr < _Holes[hk].z) discard; }
            float2 p = IN.wp.xz; float dist = distance(IN.wp, _WorldSpaceCameraPos); float farK = saturate((dist - 12) / 60);
            float macro = sb_noise(p / 23) * 0.6 + sb_noise(p / 7.3) * 0.4;
            fixed3 a = TS(_Sand, p * 0.42).rgb, b = TS(_Dune, p * 0.043).rgb; float dug = IN.color.g, bare = IN.color.r;
            half la = dot(a, half3(.3, .6, .1)), lb = dot(b, half3(.3, .6, .1));
            float shade = lerp(la * 2.05, 1, farK * 0.8) * lerp(0.86, 1.12, macro) * lerp(1, lb * 2.1, 0.35);
            float3 light = float3(0.70, 0.505, 0.335), deep = float3(0.52, 0.335, 0.200);
            float4 land = tex2D(_Land, p / 1024 + 0.5); float3 col = lerp(light, deep, saturate(dug * 0.55 + (1 - macro) * 0.4)) * shade * land.rgb * 2;
            half3 n = UnpackNormal(TS(_SandN, p * 0.42)); n.xy *= 0.8 * (1 - farK * 0.7); if (_Ultra > 0.5) { n.xy += UnpackNormal(TS(_SandN, p.yx * 1.63 + 0.37)).xy * 0.55 * (1 - farK) + UnpackNormal(TS(_DuneN, p * 0.13 + 0.21)).xy * 0.35; }
            // red sand lies under the light sand, black sand on the floor
            float ws = p.x * 0.8 + p.y * 0.6, wt2 = p.y * 0.8 - p.x * 0.6, w0 = IN.color.a * 5.1; float tong = sb_noise(float2(ws * 0.32, wt2 * 1.5)) * 0.40 + sb_noise(p * 0.9 + 20) * 0.25 + sb_noise(float2(ws * 1.9, wt2 * 7)) * 0.20 + sb_noise(p * 11) * 0.15; float worth = 1 + w0 + (tong - 0.5) * 2.1 * smoothstep(0.02, 0.45, w0) * (1 - 0.55 * smoothstep(3.5, 5, w0)), rd = smoothstep(1.02, 2.45, worth), bk = smoothstep(2.6, 5.2, worth); float grade = lerp(shade, 1, 0.35);
            col = lerp(col, float3(0.43, 0.185, 0.100) * grade * lerp(0.85, 1.12, tong), rd * 0.90); col = lerp(col, float3(0.050, 0.044, 0.050) * grade, bk * 0.94); col *= 1 + 0.10 * sin(IN.wp.y * 21 + sb_noise(p * 0.8) * 4) * saturate(rd * 2) * saturate((1 - IN.wn.y) * 5);
            // a side that was dug: the layers of a thousand years lie open, threads of grains hang down over them
            float wall = smoothstep(0.10, 0.20, 1 - IN.wn.y) * saturate(dug * 3) * saturate(1.5 - dist / 90) * (1 - bare);
            if (wall > 0.01)
            {
                float3 c0 = col; half2 n0 = n.xy; float steep = smoothstep(0.80, 0.62, IN.wn.y);
                float2 dn2 = normalize(IN.wn.xz + 1e-4); float down = IN.wp.y; float bend = (sb_noise(p * 0.16 + 11) - 0.5) * 1.6 + (sb_noise(p * 0.9 + 3) - 0.5) * 0.16, y = down + bend;
                float l1 = sb_noise(float2(y * 3.1, 2.5)), l2 = sb_noise(float2(y * 11, 9.5)), l3 = sb_noise(float2(y * 34, sb_noise(p * 0.8) * 2)); float band = (l1 - 0.5) * 0.85 + (l2 - 0.5) * 0.55 + (l3 - 0.5) * 0.30 * saturate(1.4 - dist / 16);
                float hang = 0; for (int wi = -2; wi <= 2; wi++) { float2 wq = p + dn2 * wi * 0.30 + float2(0.31, -0.24) * down; hang += sb_noise(wq * 1.9 + 4) * 0.12 + sb_noise(wq * 5.7) * 0.08; } float open = wall * lerp(0.72, 1, smoothstep(0.66, 0.36, hang)) * lerp(1, 0.5, saturate((dist - 25) / 60));
                col *= 1 + band * 0.80 * open; col = lerp(col, col * float3(0.80, 0.68, 0.60), smoothstep(0.60, 0.72, l1) * open * 0.7); n.xy = lerp(n.xy, n.xy * 0.5 + dn2 * band * 0.55, open); n.xy += float2(-dn2.y, dn2.x) * (hang - 0.5) * 0.45 * wall * (1 - open);
                if (IN.wn.y < 0.72) { fixed3 s1 = lerp(TS(_Sand, float2(p.x, down) * 0.42).rgb, TS(_Sand, float2(p.y, down) * 0.42).rgb, step(abs(IN.wn.z), abs(IN.wn.x))); half l0 = dot(s1, half3(.3, .6, .1)); col *= lerp(1, l0 / max(la, 0.05), saturate((0.72 - IN.wn.y) * 5)); }
                // where it stands almost upright: packed sand in beds, ledges, cracks and here and there a chute of loose grains
                if (steep > 0.01)
                {
                    float Y = down + bend + (sb_noise(p * 3.1 + down) - 0.5) * 0.10, b1 = sb_noise(float2(Y * 2.2, 2.5)), b2 = sb_noise(float2(Y * 7, 9.5)), b3 = sb_noise(float2(Y * 23, sb_noise(p * 0.8) * 2)), gr1 = sb_noise(p * 31 + down * 27) * 0.5 + sb_noise(p.yx * 67 - down * 71) * 0.5; float bd = (b1 - 0.5) * 0.9 + (b2 - 0.5) * 0.6 + (b3 - 0.5) * 0.35 * saturate(1.5 - dist / 22);
                    float led = smoothstep(0.58, 0.74, b2), crk = smoothstep(0.35, 0.65, sb_noise(p * 1.7 + down * 3.1)), chute = smoothstep(0.64, 0.84, sb_noise(p * 2.6 + down * 0.25) * 0.55 + sb_noise(p * 7.3 + down * 0.5) * 0.45) * 0.55; gr1 = lerp(0.5, gr1, saturate(1.3 - dist / 14));
                    float3 cw = c0 / max(shade, 0.2) * (1 + bd * 0.62) * (0.80 + 0.40 * gr1); cw = lerp(cw, cw * float3(0.86, 0.74, 0.65), smoothstep(0.52, 0.76, b1)); cw *= 1 - led * 0.30 * (0.5 + 0.5 * crk); cw = lerp(cw, c0 / max(shade, 0.2) * (0.94 + 0.18 * gr1), chute);
                    col = lerp(col, cw, steep); half2 nw = n0 * 0.35 + dn2 * (bd * 0.45 - led * 0.35) * (1 - chute) + (half2(gr1, sb_noise(p * 43 + down * 39)) - 0.5) * 0.5 * saturate(1.3 - dist / 14); n.xy = lerp(n.xy, nw, steep);
                }
            }
            // wind ripples run along the slope, fade where people have dug
            // long crests across the wind, sharp on the lee side; the fine ones close by, wide swells far out
            float wu = p.x * 0.8 + p.y * 0.6, wv = p.y * 0.8 - p.x * 0.6, still = saturate(1.1 - dug * 2) * saturate((IN.wn.y - 0.8) * 7);
            float ph = wu * 24 + (sb_noise(float2(wv * 0.35 + 7, wu * 0.12)) - 0.5) * 9 + (sb_noise(float2(wv * 1.3 + 3, wu * 0.5)) - 0.5) * 2.6, amp = saturate(1.4 - fwidth(wu) * 13) * (0.35 + 0.65 * smoothstep(0.25, 0.6, sb_noise(p / 9 + 3))) * still;
            float p2 = wu * 1.9 + (sb_noise(float2(wv * 0.09, wu * 0.05)) - 0.5) * 8, amp2 = saturate((dist - 8) / 25) * saturate(1.6 - dist / 140) * (0.3 + 0.7 * smoothstep(0.3, 0.6, sb_noise(p / 40))) * still;
            n.xy += float2(0.8, 0.6) * (cos(ph + 0.55 * sin(ph)) * (1 + 0.55 * cos(ph)) * 0.20 * amp + cos(p2 + 0.5 * sin(p2)) * 0.10 * amp2); col *= 1 + 0.07 * sin(ph) * amp;
            float gvm = sb_noise(p / 17 + 41) * 0.50 + sb_noise(p / 5.1 + 17) * 0.27 + sb_noise(float2(ws * 0.35, wt2 * 0.9)) * 0.14 + sb_noise(p * 1.7) * 0.09, gv = smoothstep(0.60, 0.80, gvm) * still * (1 - rd) * (1 - farK * 0.35);
            if (gv > 0.01) { fixed3 gt = TS(_Grav, p * 0.37).rgb; half gl = dot(gt, half3(.3, .6, .1)); float gh = saturate(gv * 1.5 + (gl - 0.17) * 3.2 * (1 - gv)); float cl = dot(col, float3(.3, .6, .1)); float3 gc2 = lerp(cl.xxx, col, 0.72) * lerp(1, gt / float3(0.300, 0.165, 0.078), 0.75) * 0.80; col = lerp(col, gc2, gh * 0.85); n.xy = lerp(n.xy, UnpackNormal(TS(_GravN, p * 0.37)).xy * 1.5, gh * (1 - farK * 0.6)); }
            fixed3 rk = TS(_Bed, p * 0.31).rgb; half3 rn = UnpackNormal(TS(_BedN, p * 0.31)); float hgt = dot(rk, 0.33), gloss = 0;
            float k = smoothstep(0.35, 0.62, bare + ((hgt - 0.35) * 0.5 + (sb_noise(p * 3.1) - 0.5) * 0.55) * step(0.02, bare) * (1 - bare * bare));
            float slabs = 0, hollow = 0; float3 fl = rk * float3(0.62, 0.47, 0.37) * lerp(1, land.rgb * 2, 0.7); half3 fn = rn * float3(1.4, 1.4, 1);
            if (k > 0.01)
            {
                // the old rock is no carpet: slabs with a step between them, cracks where sand has stayed, hollows worn by the wind
                float2 sq = p * 0.34 + (float2(sb_noise(p * 0.7), sb_noise(p * 0.7 + 31)) - 0.5) * 0.9; float2 ci = floor(sq); float a0 = 9, b0 = 9; float2 id0 = 0, to0 = 0; for (int yy = -1; yy <= 1; yy++) for (int xx = -1; xx <= 1; xx++) { float2 oo = ci + float2(xx, yy), hh2 = float2(sb_hash(oo + 2.3), sb_hash(oo + 7.9)), dd = oo + hh2 - sq; float ll = length(dd); if (ll < a0) { b0 = a0; a0 = ll; id0 = oo; to0 = dd; } else b0 = min(b0, ll); }
                float gap = b0 - a0 + (sb_noise(p * 5) - 0.5) * 0.07, tone = sb_hash(id0 + 4.4), ck = 1 - smoothstep(0.02, 0.09, gap), rimr = (1 - smoothstep(0.05, 0.26, gap)) * (1 - ck), fine2 = 1 - smoothstep(0.0, 0.05, sb_crack(p * 1.3 + 9) + (sb_noise(p * 0.45 + 60) - 0.38) * 0.5);
                fl *= (0.78 + 0.44 * tone) * (1 - fine2 * 0.45) * (1 + rimr * 0.22) * lerp(1, 0.8 + 0.4 * sb_noise(p * 2.1), 0.6); fn.xy += (float2(tone, sb_hash(id0 + 8.8)) - 0.5) * 0.30 - normalize(to0 + 1e-3) * rimr * 0.55; slabs = ck; hollow = smoothstep(0.50, 0.72, sb_noise(p * 0.55 + 13) * 0.65 + sb_noise(p * 2.7 + 5) * 0.35 + ck * 0.34 - (hgt - 0.3) * 0.5);
            }
            // every land has its own floor
            float4 ld = sb_lands(p); float br2 = (sb_noise(p * 0.7) - 0.5) * 0.7 + (sb_noise(p * 2.9) - 0.5) * 0.3; float home = 1 - max(max(ld.x, ld.y), max(ld.z, ld.w)); float city = step(0.5, ld.y + br2 * saturate(4 * ld.y * (1 - ld.y))), lava = step(0.5, ld.z + br2 * saturate(4 * ld.z * (1 - ld.z))), sea = step(0.5, home + br2 * saturate(4 * home * (1 - home))) * _Lands, glas = smoothstep(0.42, 0.58, ld.w + br2 * saturate(4 * ld.w * (1 - ld.w)));
            float3 uv = float3(p * 0.25, city > 0.5 ? 1 : lava > 0.5 ? 2 : 0); float any = max(sea, max(city, lava)); fixed3 fd = UNITY_SAMPLE_TEX2DARRAY(_Floors, uv).rgb; half3 fm = UnpackNormal(UNITY_SAMPLE_TEX2DARRAY(_FloorsN, uv)); fd *= lerp(0.78, 1.2, macro);
            if (k > 0.01)
            {
                if (sea > 0.5) fd = lerp(dot(fd, 0.333), fd, 0.75) * float3(0.42, 0.45, 0.50);
                if (city > 0.5) { fd *= 0.92; sb_mosaic(p, fd, fm.xy); }
                if (lava > 0.5) { float3 hx = sb_hex(p * 0.92 + (sb_noise(p * 0.6) - 0.5) * 0.35); float hh = sb_hash(hx.xy + 4), big = smoothstep(0.35, 0.55, sb_noise(p / 8 + 6)); fd = fd * 1.6 + 0.010; fd *= lerp(1, (0.65 + 0.7 * hh) * lerp(0.22, 1, smoothstep(0.015, 0.075, hx.z)), big); fm.xy += (float2(hh, sb_hash(hx.xy + 9)) - 0.5) * 0.35 * big; }
                fl = lerp(fl, fd, any); fn = lerp(fn, fm * float3(1.25, 1.25, 1), any);
                if (glas > 0.01) { float2 g2 = p * 0.33; float wv = sb_noise(g2) - 0.5, bub = sb_noise(p * 5.5), c1 = sb_crack(p * 0.21), c2 = sb_crack(p * 0.62 + 40), fr = smoothstep(0.35, 0.7, sb_noise(p * 0.13 + 9)); float3 gc = lerp(float3(0.006, 0.026, 0.021), float3(0.040, 0.082, 0.052), saturate(0.5 + wv * 1.3 + (bub - 0.5) * 0.25)); gc = lerp(gc, float3(0.20, 0.30, 0.25), (1 - smoothstep(0.0, 0.016, c1)) * 0.34 + (1 - smoothstep(0.0, 0.018, c2)) * 0.20 * fr); fl = lerp(fl, gc, glas); fn = lerp(fn, float3((sb_noise(g2 * 2 + 30) - 0.5) * 0.16, (sb_noise(g2 * 2 + 60) - 0.5) * 0.16, 1), glas); gloss = glas * k * smoothstep(0.55, 0.95, bare); }
            }
            { float3 blown = lerp(light, deep, 0.45) * shade * land.rgb * 2 * 0.86; float lie = hollow * (1 - any) * (1 - glas) + slabs * 0.35 * (1 - any) * (1 - hollow); fl = lerp(fl * (1 - slabs * 0.35 * (1 - any)), blown, saturate(lie) * 0.80); fn = lerp(fn, half3(n.xy, 1), saturate(lie) * 0.8); }
            col = lerp(col, fl, k); n = lerp(n, fn, k);
            // grass where water has reached bare rock
            float gr = tex2D(_Green, p / 320 + 0.5).r; if (gr > 0.01) { float gn = sb_noise(p * 1.3 + 7), gf = sb_noise(p * 9) * 0.5 + sb_noise(p * 31) * 0.5; gr = smoothstep(0.25, 0.75, gr * 1.35 - 0.35 + (gn - 0.5) * 0.9 + (gf - 0.5) * 0.35) * smoothstep(0.25, 0.8, bare); float3 gc = lerp(float3(0.038, 0.050, 0.018), float3(0.115, 0.118, 0.048), gf * 0.75 + (gn - 0.5) * 0.5) * (0.75 + 0.5 * gf); col = lerp(col, gc, gr); n.xy = lerp(n.xy, float2(sb_noise(p * 23) - 0.5, sb_noise(p * 23 + 40) - 0.5) * 1.1, gr); k = max(k, gr); }
            // sand that is running: threads of it stream down the slope
            float run = tex2D(_RunT, (p + 160.25) / 320.5).r; if (run > 0.01) { float2 dn = normalize(IN.wn.xz + 1e-4); float t = _Time.y * 0.8, h0 = frac(t), h1 = frac(t + 0.5), s = lerp(sb_run(p - dn * h0 * 1.3, dn), sb_run(p - dn * h1 * 1.3 + 31.7, dn), abs(h0 * 2 - 1)); run = saturate(run * 1.5) * (1 - k); float th = saturate((s - 0.5) * 3.2 + 0.5); col = lerp(col, light * land.rgb * 2 * 0.92, run * 0.22); col *= 1 + (th - 0.45) * 0.26 * run; n.xy = lerp(n.xy, n.xy * 0.6 + float2(-dn.y, dn.x) * (th - 0.5) * 0.45, run); }
            // sand that the wind drives over the ground in low streams
            if (_Wind > 0.01) { float wt = _Time.y, sw1 = (0.50 * sb_noise(float2(wu * 0.30 - wt * 1.7, wv * 2.2 + 3 * sb_noise(float2(wu * 0.35, wv * 0.5)))) + 0.30 * sb_noise(float2(wu * 0.9 - wt * 3.1, wv * 6)) + 0.20 * sb_noise(float2(wu * 5 - wt * 9, wv * 11))) * (0.55 + 0.9 * sb_noise(float2(wu * 0.09 - wt * 0.8, wv * 0.35))), far2 = saturate(1.3 - dist / 90) * saturate(dist / 3); sw1 = smoothstep(0.40, 1.05, sw1) * _Wind * far2 * saturate((IN.wn.y - 0.6) * 4) * (1 - 0.6 * k); col = lerp(col, light * land.rgb * 2 * 1.04, sw1 * lerp(0.24, 0.62, _StormK)); n.xy *= 1 - 0.25 * sw1; }
            // quicksand: wet, darker, smooth, with slow rings
            float wet = 0; for (int pi = 0; pi < 9; pi++) { float4 pl = _Pools[pi]; if (pl.w < 0.5) continue; float2 pd = p - pl.xy; float pr = length(pd) + (sb_noise(p * 0.8 + pi * 7) - 0.5) * 1.3; float pw = smoothstep(pl.z + 0.25, pl.z - 0.7, pr) * (1 - k); if (pw <= wet) continue; wet = pw; float t = _Time.y * 0.35, rg = sin(length(pd) * 5.2 - t * 5 + sb_noise(p * 1.4) * 3), sw = sb_noise(p * 0.7 + float2(t * 0.35, -t * 0.25)) * 0.6 + sb_noise(p * 2.1 - t * 0.3) * 0.4; col = lerp(col, col * float3(0.40, 0.36, 0.33) * (0.80 + 0.45 * sw), pw * 0.9); n.xy = lerp(n.xy, n.xy * 0.18 + normalize(pd + 1e-3) * rg * 0.045 + (sw - 0.5) * 0.10, pw); gloss = max(gloss, pw * 0.55 * smoothstep(0.30, 0.62, sw)); }
            half pocc = 1; sb_prints(p, dist, (1 - k) * saturate((IN.wn.y - 0.6) * 5), col, n.xy, pocc);
            float spark = 0; sb_grains(p, 1 - k * 0.85, col, n.xy, spark); o.Albedo = col; o.Normal = normalize(n); o.Rough = lerp(0.35, 0.8, k) - (1 - land.a) * 1.6 * (1 - k); o.Occ = IN.color.b * pocc; o.Gloss = gloss * (1 - saturate(gr));
            float2 gq = frac(p * 0.25) * 640, g = floor(gq), gc = gq - g - 0.5; o.Glint = step(0.993, frac(sin(dot(g, float2(12.9898, 78.233))) * 43758.5453)) * saturate(1 - dot(gc, gc) * 5) * saturate(1 - dist / 5) * (1 - k); o.Glint = max(o.Glint * (1 - _Grains * 0.6), spark); o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
