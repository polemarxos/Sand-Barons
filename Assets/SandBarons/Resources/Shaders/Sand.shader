// The desert. Vertex colour: r = how thin the sand is over the rock, g = freshly dug, b = open sky.
Shader "SB/Sand"
{
    Properties { _Sand ("", 2D) = "white" {} _SandN ("", 2D) = "bump" {} _Dune ("", 2D) = "white" {} _DuneN ("", 2D) = "bump" {} _Bed ("", 2D) = "white" {} _BedN ("", 2D) = "bump" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Dune fullforwardshadows vertex:vert addshadow
        #pragma target 3.5
        #include "SB.cginc"
        sampler2D _RunT, _Green, _Land, _Sand, _SandN, _Dune, _DuneN, _Bed, _BedN; float4 _Cam;
        struct Input { float3 wp; float4 color : COLOR; float3 wn; };
        struct SO { fixed3 Albedo; fixed3 Normal; half3 Emission; half Rough; half Glint; fixed Alpha; half Occ; };
        void vert (inout appdata_full v, out Input o) { UNITY_INITIALIZE_OUTPUT(Input, o); o.wp = mul(unity_ObjectToWorld, v.vertex).xyz; o.wn = UnityObjectToWorldNormal(v.normal); v.tangent = float4(1, 0, 0, -1); }
        // sand scatters: soft at the edge of light, a little warm glow against the sun, tiny glints
        half4 LightingDune (SO s, half3 V, UnityGI gi)
        {
            half3 L = gi.light.dir, H = normalize(L + V); half nl = dot(s.Normal, L);
            half d = saturate(nl * 0.86 + 0.14); d = lerp(saturate(nl), d, 0.7);
            half rim = pow(1 - saturate(dot(s.Normal, V)), 4) * saturate(dot(-V, L) * 0.5 + 0.5) * 0.22;
            half sp = pow(saturate(dot(s.Normal, H)), 24) * 0.10 * (1 - s.Rough) + s.Glint * pow(saturate(dot(s.Normal, H)), 8) * 2.2;
            half3 amb = gi.indirect.diffuse;
            #ifdef UNITY_PASS_FORWARDBASE
            amb = max(amb, lerp(unity_AmbientGround.rgb, unity_AmbientSky.rgb, s.Normal.y * 0.5 + 0.5) * 0.85);   // many lamps on one piece of ground can push the sum below zero
            #endif
            half4 c; c.rgb = s.Albedo * (gi.light.color * (d + rim) + amb * s.Occ) + gi.light.color * sp * saturate(nl * 3); c.a = 1; return c;
        }
        void LightingDune_GI (SO s, UnityGIInput data, inout UnityGI gi) { gi = UnityGlobalIllumination(data, 1, s.Normal); }
        // noise smeared along the slope: threads of sand
        float sb_run (float2 p, float2 d) { float v = 0; for (int i = 0; i < 5; i++) { float2 q = p + d * (i - 2) * 0.11; v += sb_noise(q * 17) * 0.6 + sb_noise(q * 41) * 0.4; } return v * 0.2; }
        void surf (Input IN, inout SO o)
        {
            float2 p = IN.wp.xz; float dist = distance(IN.wp, _WorldSpaceCameraPos); float farK = saturate((dist - 12) / 60);
            float macro = sb_noise(p / 23) * 0.6 + sb_noise(p / 7.3) * 0.4;
            fixed3 a = tex2D(_Sand, p * 0.42).rgb, b = tex2D(_Dune, p * 0.043).rgb; float dug = IN.color.g, bare = IN.color.r;
            half la = dot(a, half3(.3, .6, .1)), lb = dot(b, half3(.3, .6, .1));
            float shade = lerp(la * 2.05, 1, farK * 0.8) * lerp(0.86, 1.12, macro) * lerp(1, lb * 2.1, 0.35);
            float3 light = float3(0.74, 0.50, 0.305), deep = float3(0.56, 0.335, 0.185);
            float4 land = tex2D(_Land, p / 1024 + 0.5); float3 col = lerp(light, deep, saturate(dug * 0.55 + (1 - macro) * 0.4)) * shade * land.rgb * 2;
            half3 n = UnpackNormal(tex2D(_SandN, p * 0.42)); n.xy *= 0.8 * (1 - farK * 0.7);
            // wind ripples run along the slope, fade where people have dug
            float2 q = p + (sb_noise(p * 0.35) - 0.5) * 2.4; float w = q.x * 0.78 + q.y * 0.62, br = sb_noise(p * float2(0.9, 0.7) + 9);
            float rip = cos(w * 26 + br * 5), amp = saturate(1.1 - dug * 2) * smoothstep(0.25, 0.6, sb_noise(p / 9 + 3)) * saturate(1 - dist / 42) * saturate((IN.wn.y - 0.8) * 7);
            n.xy += float2(0.78, 0.62) * rip * 0.20 * amp; col *= 1 + 0.05 * sin(w * 26 + br * 5) * amp;
            fixed3 rk = tex2D(_Bed, p * 0.31).rgb; half3 rn = UnpackNormal(tex2D(_BedN, p * 0.31)); float hgt = dot(rk, 0.33);
            float k = smoothstep(0.35, 0.62, bare + ((hgt - 0.35) * 0.5 + (sb_noise(p * 3.1) - 0.5) * 0.55) * step(0.02, bare) * (1 - bare * bare)); col = lerp(col, rk * float3(0.62, 0.47, 0.37) * lerp(1, land.rgb * 2, 0.7), k); n = lerp(n, rn * float3(1.4, 1.4, 1), k);
            // grass where water has reached bare rock
            float gr = tex2D(_Green, p / 320 + 0.5).r; if (gr > 0.01) { float gn = sb_noise(p * 1.3 + 7), gf = sb_noise(p * 9) * 0.5 + sb_noise(p * 31) * 0.5; gr = smoothstep(0.25, 0.75, gr * 1.35 - 0.35 + (gn - 0.5) * 0.9 + (gf - 0.5) * 0.35) * smoothstep(0.25, 0.8, bare); float3 gc = lerp(float3(0.045, 0.075, 0.018), float3(0.155, 0.175, 0.05), gf * 0.75 + (gn - 0.5) * 0.5) * (0.75 + 0.5 * gf); col = lerp(col, gc, gr); n.xy = lerp(n.xy, float2(sb_noise(p * 23) - 0.5, sb_noise(p * 23 + 40) - 0.5) * 1.1, gr); k = max(k, gr); }
            // sand that is running: threads of it stream down the slope
            float run = tex2D(_RunT, (p + 160.25) / 320.5).r; if (run > 0.01) { float2 dn = normalize(IN.wn.xz + 1e-4); float t = _Time.y * 0.8, h0 = frac(t), h1 = frac(t + 0.5), s = lerp(sb_run(p - dn * h0 * 1.3, dn), sb_run(p - dn * h1 * 1.3 + 31.7, dn), abs(h0 * 2 - 1)); run = saturate(run * 1.5) * (1 - k); float th = saturate((s - 0.5) * 3.2 + 0.5); col = lerp(col, light * land.rgb * 2 * 0.92, run * 0.30); col *= 1 + (th - 0.45) * 0.50 * run; n.xy = lerp(n.xy, n.xy * 0.4 + float2(-dn.y, dn.x) * (th - 0.5) * 0.7, run); }
            float spark = 0; sb_grains(p, 1 - k * 0.85, col, n.xy, spark); o.Albedo = col; o.Normal = normalize(n); o.Rough = lerp(0.35, 0.8, k) - (1 - land.a) * 1.6 * (1 - k); o.Occ = IN.color.b;
            float2 gq = frac(p * 0.25) * 640, g = floor(gq), gc = gq - g - 0.5; o.Glint = step(0.993, frac(sin(dot(g, float2(12.9898, 78.233))) * 43758.5453)) * saturate(1 - dot(gc, gc) * 5) * saturate(1 - dist / 5) * (1 - k); o.Glint = max(o.Glint * (1 - _Grains * 0.6), spark); o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
