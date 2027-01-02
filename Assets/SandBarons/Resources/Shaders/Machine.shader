// Everything built, worn or alive: photographed materials wrapped round the model from three sides, with what years of
// work leave behind. Vertex colour: r = baked shade, g = worn edge.
Shader "SB/Machine"
{
    Properties
    {
        _Color ("Colour", Color) = (1,1,1,1) _Tex ("Detail", 2D) = "gray" {} _Nor ("Normal", 2D) = "bump" {} _Rgh ("Roughness", 2D) = "gray" {}
        _Scale ("Scale", Float) = 0.6 _Detail ("Detail strength", Float) = 0.6 _TexCol ("Texture colour", Float) = 0 _Bump ("Bump", Float) = 0.6
        _Metal ("Metal", Float) = 0 _Smooth ("Smooth", Float) = 0.5 _Wear ("Wear", Float) = 1 _WearCol ("Wear colour", Color) = (.45,.43,.40,1) _Dust ("Dust", Float) = 0.6
        _Gain ("Brightness of the texture", Float) = 1 _Mean ("", Float) = 0.3 _Emit ("Glow", Color) = (0,0,0,0) _Scroll ("Scroll", Float) = 0 _Grain ("Grains", Float) = 0
        _Seam ("Metres between the seams of the plates", Float) = 0 _Fold ("Folds of cloth", Float) = 0 _Fuzz ("Light in the fibres", Float) = 0 _Oil ("Grease and runs", Float) = 0 _Brush ("Brushed metal", Float) = 0 _Skin ("Living skin", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert addshadow finalcolor:fin
        #pragma multi_compile_instancing
        #pragma target 3.5
        #include "SB.cginc"
        fixed4 _Color, _WearCol; sampler2D _Tex, _Nor, _Rgh, _Flake, _FlakeN; float _Scale, _Detail, _TexCol, _Bump, _Metal, _Smooth, _Wear, _Dust, _Scroll, _Mean, _Grain, _Seam, _Fold, _Fuzz, _Oil, _Brush, _Rich, _Gain, _Skin, _SbNight; float4 _Emit;
        UNITY_INSTANCING_BUFFER_START(P) UNITY_DEFINE_INSTANCED_PROP(float4, _Tint) UNITY_DEFINE_INSTANCED_PROP(float4, _Bend) UNITY_DEFINE_INSTANCED_PROP(float4, _Slope) UNITY_DEFINE_INSTANCED_PROP(float4, _Age) UNITY_INSTANCING_BUFFER_END(P)
        struct Input { float3 op; float3 on; float3 wn; float3 worldPos; float4 color : COLOR; };
        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o); o.op = v.vertex.xyz; o.on = v.normal; float3 a = abs(v.normal); sb_belt(UNITY_ACCESS_INSTANCED_PROP(P, _Bend), UNITY_ACCESS_INSTANCED_PROP(P, _Slope), v.vertex, v.normal); o.wn = UnityObjectToWorldNormal(v.normal);
            float3 t = a.y > a.x && a.y > a.z ? float3(1, 0, 0) : a.x > a.z ? float3(0, 0, 1) : float3(1, 0, 0); v.tangent = float4(normalize(t - v.normal * dot(t, v.normal)), -1);
        }
        float4 tri (sampler2D s, float3 p, float3 w) { return tex2D(s, p.zy) * w.x + tex2D(s, p.xz) * w.y + tex2D(s, p.xy) * w.z; }
        // noise in space: the same patches from every side
        float sb_n3 (float3 p) { return sb_noise(p.xz + p.y * 0.73) * 0.5 + sb_noise(p.xy * 1.13 + p.z * 0.61 + 7.7) * 0.5; }
        // at night the eye sees no colour in what a metal mirrors: no blue spades
        void fin (Input IN, SurfaceOutputStandard o, inout fixed4 c) { float l = dot(c.rgb, float3(0.35, 0.50, 0.15)); c.rgb = lerp(c.rgb, l * float3(0.96, 1.0, 1.07), o.Metallic * _SbNight * 0.8); }
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float3 ob = float3(unity_ObjectToWorld._m03, unity_ObjectToWorld._m13, unity_ObjectToWorld._m23), op = IN.op, N = normalize(IN.on + 1e-5), an = abs(N);
            float3 p = op * _Scale; p.z -= _Scroll * _Time.y * _Scale * (UNITY_ACCESS_INSTANCED_PROP(P, _Slope).w > 0.5 ? UNITY_ACCESS_INSTANCED_PROP(P, _Bend).w : 1); float3 w = pow(an, 6); w /= dot(w, 1);
            float dist = distance(IN.worldPos, _WorldSpaceCameraPos), near = saturate(1.35 - dist / 16) * _Rich;
            float3 t = tri(_Tex, p, w).rgb; float g = saturate(dot(t, 0.333) / _Mean * 0.5); float3 n = UnpackNormal(tri(_Nor, p, w)); float r = tri(_Rgh, p, w).r; n.xy *= _Bump;
            float3 base = lerp(_Color.rgb * lerp(1, saturate(g * 2.1), _Detail), min(t * _Color.rgb * 2 * _Gain, 0.62), _TexCol); float metal = _Metal, gls = _Smooth * (1.35 - r * 0.7), H = 0, occ = IN.color.r;
            float2 q = an.y > an.x && an.y > an.z ? op.xz : an.x > an.z ? op.zy : op.xy; float px = max(fwidth(q.x), fwidth(q.y)) + 1e-5;   // the flat side we look at, in metres, and how big a pixel is there
            if (_Rich > 0.01)
            {
                // no two sheets are painted quite alike
                base *= 0.95 + 0.10 * sb_hash(floor(ob.xz * 1.7) + 3.1); base *= 0.91 + 0.18 * sb_n3(op * 0.9 + 5);
                if (_Seam > 0.01)
                {
                    // plates with a gap between them, a row of rivets along it
                    float2 c = abs(frac(q / _Seam + 0.5) - 0.5) * _Seam; float d = min(c.x, c.y), flat1 = smoothstep(0.76, 0.86, max(an.x, max(an.y, an.z))), fade = saturate(1.6 - px / 0.006) * flat1; float gap = (1 - smoothstep(0.0022, 0.0050 + px, d)) * fade; H -= gap * 0.0035; base *= 1 - gap * 0.72; occ *= 1 - gap * 0.5;
                    float2 e = c.x < c.y ? float2(c.x, q.y) : float2(c.y, q.x); float2 rv = float2(e.x - 0.035, (frac(e.y / 0.13) - 0.5) * 0.13); float rl = length(rv), rk = saturate(1.7 - px / 0.0045) * flat1; H += (1 - smoothstep(0.0045, 0.0085, rl)) * 0.0028 * rk; base *= 1 - smoothstep(0.0075, 0.0095, rl) * (1 - smoothstep(0.0105, 0.0150, rl)) * 0.30 * rk;
                    H += (sb_noise(q * 1.9 + 3) - 0.5) * 0.0035;   // sheet metal is never quite flat
                }
                if (_Fold > 0.01)
                {
                    // cloth hangs in folds, long ones down and small creases across
                    float f1 = sb_noise(float2((op.x + op.z) * 13 + sb_noise(op.xy * 3) * 2.5, op.y * 2.6 + op.z)), f2 = sb_noise(float2(op.y * 21 + sb_noise(op.xz * 9) * 3, (op.x - op.z) * 7)); float f = f1 * 0.65 + f2 * 0.35; H += (f - 0.5) * 0.011 * _Fold; base *= 1 - (1 - smoothstep(0.18, 0.52, f)) * 0.30 * saturate(_Fold);
                }
                if (_Skin > 0.01)
                {
                    // skin: blood under it in patches, freckles of the sun, pores and fine lines, a little shine where it is smooth
                    float mo = sb_n3(op * 23), fr = smoothstep(0.66, 0.80, sb_n3(op * 210 + 3)) * smoothstep(0.45, 0.65, sb_n3(op * 15 + 9)), po = sb_n3(op * 620), li = sb_noise(float2(op.y * 260 + sb_noise(op.xz * 40) * 3, (op.x + op.z) * 38)); base *= lerp(float3(1.06, 0.97, 0.92), float3(0.93, 1.00, 1.03), mo); base *= 1 - fr * 0.16; float nk = saturate(1.5 - px * 900) * _Skin; H += ((po - 0.5) * 0.00022 + (li - 0.5) * 0.00030) * nk; base *= 1 + (po - 0.5) * 0.14 * nk; gls += (mo - 0.5) * 0.16; base *= lerp(float3(0.90, 0.74, 0.66), 1, saturate(occ * 1.5));   // light that comes back out of a fold is red
                }
                if (_Brush > 0.01) { float b = sb_noise(float2(q.x * 7, q.y * 420)) * 0.6 + sb_noise(float2(q.x * 19 + 4, q.y * 900)) * 0.4; float bk = saturate(1.6 - px * 260) * _Brush; gls += (b - 0.5) * 0.30 * bk; base *= 1 + (b - 0.5) * 0.22 * bk; }
            }
            // worn edges: first the paint goes, under it the primer, then the bare metal
            float fine = _Rich > 0.01 ? sb_n3(op * 31) * 0.55 + sb_n3(op * 87) * 0.45 : 0.5, bare = IN.color.g * 1.30 + (0.40 - g) * 0.9 + (fine - 0.5) * 1.15 - 0.42;
            float worn = lerp(saturate((IN.color.g * 1.5 + (0.40 - g) * 1.1 - 0.20) * 3), smoothstep(0.02, 0.10, bare), _Rich) * _Wear, prim = saturate(smoothstep(-0.13, -0.05, bare) - worn) * _Wear * _Rich * step(0.01, 0.6 - _Metal);
            float4 age = UNITY_ACCESS_INSTANCED_PROP(P, _Age); float3 ap = op + age.z; float nn = 0, chip = 0;
            if (age.x + age.y > 0.01)
            {
                nn = sb_noise(ap.xz * 1.7 + ap.y * 1.3) * 0.6 + sb_noise(ap.xy * 5.1 + ap.z * 3.7) * 0.4;
                chip = smoothstep(0.80 - 0.30 * age.y, 0.86 - 0.26 * age.y, nn * 0.7 + (0.45 - g) * 0.5 + (fine - 0.5) * 0.35 + IN.color.g * 0.45) * step(0.02, age.y) * saturate(_Wear * 2);
                float drip = smoothstep(0.62, 0.85, sb_noise(float2((ap.x + ap.z) * 6.3, ap.y * 0.7))) * smoothstep(0.35, 0.7, nn) * age.y * (1 - abs(IN.wn.y)) * saturate(_Wear * 2);
                float3 rust = tri(_Flake, op * 1.3, w).rgb * float3(2.0, 2.2, 2.3); base = lerp(base, rust, saturate(chip * 0.95 + drip * 0.55)); n.xy = lerp(n.xy, UnpackNormal(tri(_FlakeN, op * 1.3, w)).xy * 1.3, chip); H -= chip * 0.0007 * near; gls = lerp(gls, 0.16, chip); metal *= 1 - chip; worn *= 1 - chip; prim *= 1 - chip; g = lerp(g, 0.35, chip);
            }
            base = lerp(base, float3(0.115, 0.085, 0.070) * (0.7 + 0.6 * g), prim * 0.85); gls = lerp(gls, 0.18, prim); base = lerp(base, _WearCol.rgb * (0.55 + g), worn); metal = lerp(metal, 0.88, worn); gls = lerp(gls, 0.52, worn * _Rich); H -= (worn + prim * 0.5) * 0.0004 * near * step(0.05, _Wear);
            if (_Wear > 0.05 && near > 0.01)
            {
                // scratches: thin, straight, mostly along the work
                float2 s1 = float2(q.x * 0.94 + q.y * 0.34, q.y * 0.94 - q.x * 0.34), s2 = float2(q.x * 0.5 - q.y * 0.87, q.y * 0.5 + q.x * 0.87); float sc = smoothstep(0.955, 0.985, sb_noise(float2(s1.x * 5, s1.y * 260))) * smoothstep(0.45, 0.7, sb_noise(s1 * 3.1)) + smoothstep(0.965, 0.99, sb_noise(float2(s2.x * 8 + 3, s2.y * 330))) * smoothstep(0.5, 0.75, sb_noise(s2 * 4.3 + 9));
                sc = saturate(sc) * near * saturate(1.5 - px * 420) * saturate(_Wear); base = lerp(base, _WearCol.rgb * 0.9, sc * 0.55); gls = lerp(gls, 0.45, sc * 0.6);
            }
            if (_Oil > 0.01 && _Rich > 0.01)
            {
                // grease gathers in the corners, dirty water has run down the sides
                float ru = sb_noise(float2((op.x + op.z * 1.31) * 11, op.y * 0.55 + ob.x)) * 0.6 + sb_noise(float2((op.x - op.z) * 29, op.y * 1.3)) * 0.4; ru = smoothstep(0.52, 0.80, ru) * (1 - an.y) * smoothstep(0.30, 0.65, sb_n3(op * 1.4 + 11)); float gr = saturate((1 - IN.color.r) * 1.5 - 0.18 + (sb_n3(op * 4.7) - 0.5) * 0.7);
                base *= 1 - (ru * 0.42 + gr * 0.45) * _Oil; gls = lerp(gls, 0.62, gr * 0.5 * _Oil); gls *= 1 - ru * 0.35 * _Oil;
            }
            float dust = saturate((IN.wn.y - 0.35) * 1.5) * _Dust * saturate(sb_noise(op.xz * 2.3 + op.y) * 1.5 - 0.15 + (1 - IN.color.r) * 0.4 + (fine - 0.5) * 0.5) * 0.7 + (1 - IN.color.r) * 0.16 * _Dust;
            dust += age.x * saturate(-0.08 + saturate(IN.wn.y * 1.1) * 0.75 + (nn - 0.45) * 2.4 + (1 - IN.color.r) * 0.55) * 0.85 * (0.25 + 0.75 * saturate(_Dust * 1.5));
            dust = saturate(dust); base = lerp(base, float3(0.60, 0.42, 0.265), dust * 0.75); n.xy *= 1 - dust * 0.6; metal *= 1 - dust; gls = lerp(gls, 0.08, dust);
            if (_Grain > 0.5) { float gg = 0; sb_grains((an.y > 0.6 ? op.xz : an.x > an.z ? op.zy : op.xy) + 40, 1, base, n.xy, gg); gls += gg; }
            // the heights above turned into a tilt of the surface
            if (_Rich > 0.01 && _Seam + _Fold + _Skin > 0.01)
            {
                float3 dx = ddx(op), dy = ddy(op), r1 = cross(dy, N), r2 = cross(N, dx); float det = dot(dx, r1); float3 gd = sign(det) * (ddx(H) * r1 + ddy(H) * r2) / max(abs(det), 1e-9);
                float3 T = an.y > an.x && an.y > an.z ? float3(1, 0, 0) : an.x > an.z ? float3(0, 0, 1) : float3(1, 0, 0); T = normalize(T - N * dot(T, N)); float3 B = -cross(N, T); n.xy -= clamp(float2(dot(gd, T), dot(gd, B)), -1.2, 1.2) * _Rich;
            }
            #ifdef INSTANCING_ON
            float4 tn = UNITY_ACCESS_INSTANCED_PROP(P, _Tint); base = lerp(base, tn.rgb, tn.a);
            #endif
            float bl = max(base.r, max(base.g, base.b)); if (bl > 0.34) base *= (0.34 + 0.13 * (1 - exp(-(bl - 0.34) * 2.4))) / bl;   // nothing in the sun is as white as paper: keeps its weave and colour
            o.Albedo = base; o.Normal = normalize(float3(n.xy, max(n.z, 0.2))); o.Metallic = saturate(metal); o.Smoothness = saturate(gls); o.Occlusion = occ; o.Emission = _Emit.rgb * _Emit.a; o.Alpha = 1;
            if (_Skin > 0.01) { float3 vd = normalize(_WorldSpaceCameraPos - IN.worldPos); float edge = 1 - saturate(dot(vd, IN.wn)); o.Emission += base * float3(1.0, 0.50, 0.34) * (unity_AmbientSky.rgb * 0.10 + _LightColor0.rgb * 0.035) * (0.35 + edge) * occ * _Skin; }
            if (_Fuzz > 0.01) { float rim = 1 - saturate(dot(normalize(_WorldSpaceCameraPos - IN.worldPos), IN.wn)); o.Emission += base * (unity_AmbientSky.rgb * 0.5 + _LightColor0.rgb * 0.16) * rim * rim * rim * _Fuzz * occ; }
        }
        ENDCG
    }
    FallBack "Diffuse"
}
