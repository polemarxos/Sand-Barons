// Living rock below the desert: layers, wet places that shine, drips, veins with a glint, sand that came down from above.
Shader "SB/Cave"
{
    Properties { _Tex ("", 2D) = "gray" {} _Nor ("", 2D) = "bump" {} _Cliff ("", 2D) = "gray" {} _CliffN ("", 2D) = "bump" {} _Sand ("", 2D) = "gray" {} _SandN ("", 2D) = "bump" {} _Wet ("", Float) = 1 }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert addshadow
        #pragma target 3.5
        #include "SB.cginc"
        sampler2D _Tex, _Nor, _Cliff, _CliffN, _Sand, _SandN; float _Wet; float4 _Org, _Vent; struct Input { float3 wp; float3 wn; float4 color : COLOR; };
        void vert (inout appdata_full v, out Input o) { UNITY_INITIALIZE_OUTPUT(Input, o); o.wp = mul(unity_ObjectToWorld, v.vertex).xyz - _Org.xyz; o.wn = UnityObjectToWorldNormal(v.normal); float3 a = abs(o.wn), t = a.y > a.x && a.y > a.z ? float3(1, 0, 0) : a.x > a.z ? float3(0, 0, 1) : float3(1, 0, 0); t = mul((float3x3)unity_WorldToObject, t); v.tangent = float4(normalize(t - v.normal * dot(t, v.normal)), -1); }
        float4 tri (sampler2D s, float3 p, float3 w) { return tex2D(s, p.zy) * w.x + tex2D(s, p.xz) * w.y + tex2D(s, p.xy) * w.z; }
        float n3 (float3 p) { return sb_noise(p.xz + p.y * 0.73) * 0.5 + sb_noise(p.xy * 1.13 + p.z * 0.61 + 7.7) * 0.5; }
        void surf (Input IN, inout SurfaceOutputStandard o)
        { { float3 vp = IN.wp + _Org.xyz; float2 vd = vp.xz - _Vent.xy; if (IN.wn.y < -0.15 && vp.y > _Vent.w && dot(vd, vd) < _Vent.z * _Vent.z && IN.color.a > 0.9 && IN.color.g < 0.5) discard; }
            float3 p = IN.wp, N = normalize(IN.wn), w = pow(abs(N), 5); w /= dot(w, 1); float dist = distance(p + _Org.xyz, _WorldSpaceCameraPos), near = saturate(1.5 - dist / 9);
            float3 t1 = tri(_Tex, p * 0.24, w).rgb, t2 = tri(_Cliff, p * 0.62 + 3, w).rgb; float g1 = dot(t1, 0.333) / 0.155, g2 = dot(t2, 0.333) / 0.113; float3 n = UnpackNormal(tri(_Nor, p * 0.24, w)); float3 m = UnpackNormal(tri(_CliffN, p * 0.62 + 3, w)); n.xy = n.xy * 1.35 + m.xy * 0.85;
            float big = n3(p * 0.31), y = p.y + (big - 0.5) * 2.2 + sb_noise(p.xz * 0.22) * 1.4; float3 c = lerp(float3(0.235, 0.165, 0.120), float3(0.375, 0.285, 0.205), sb_noise(float2(y * 1.1, 4))); c = lerp(c, float3(0.170, 0.115, 0.105), smoothstep(0.62, 0.78, sb_noise(float2(y * 2.7, 19)))); c = lerp(c, float3(0.42, 0.36, 0.29), smoothstep(0.70, 0.80, sb_noise(float2(y * 4.3, 41))) * 0.7); c *= lerp(0.35, 1.45, saturate(g1 * 0.55)) * lerp(0.62, 1.30, saturate(g2 * 0.55)) * (0.80 + 0.40 * big);
            // water comes down the walls in threads and stands in the hollows
            float side = 1 - smoothstep(0.55, 0.85, abs(N.y)), along = dot(p.xz, normalize(float2(-N.z, N.x) + 1e-4)); float thread = sb_noise(float2(along * 3.1, p.y * 0.22)) * 0.6 + sb_noise(float2(along * 9, p.y * 0.5 + 8)) * 0.4; float wet = saturate((n3(p * 0.45 + 30) - 0.52) * 5) * 0.85; wet = max(wet, side * smoothstep(0.60, 0.72, thread) * smoothstep(0.42, 0.60, n3(p * 0.28 + 12))); wet = saturate(wet * _Wet); c *= 1 - wet * 0.42;
            float gls = lerp(0.12 + g2 * 0.05, 0.86, wet); n.xy *= 1 - wet * 0.45; { float2 rp = float2(along * 7, p.y * 3 + _Time.y * 0.35) * side + p.xz * 6 * (1 - side); n.xy += (float2(sb_noise(rp), sb_noise(rp + 17)) - 0.5) * wet * 0.28 * near; }
            // a vein of quartz
            float v = abs(n3(p * 0.9 + 77) - 0.5), vein = (1 - smoothstep(0.0008, 0.0050, v + (g2 - 1) * 0.0016)) * smoothstep(0.54, 0.64, n3(p * 0.35 + 5)); c = lerp(c, c * 1.35 + float3(0.10, 0.095, 0.09), vein * 0.7); gls = lerp(gls, 0.70, vein); float gem = step(0.985, sb_hash(floor(p.xz * 60) + floor(p.y * 60) * 7.3)) * near; gls = max(gls, gem * 0.95); c += gem * 0.10;
            // sand on what lies flat
            float flat_ = smoothstep(0.72, 0.93, N.y + (g2 - 1) * 0.06), sn = saturate((n3(p * 0.55 + 55) * 0.7 + sb_noise(p.xz * 2.2) * 0.3 - 0.36) * 4.5) * flat_; float3 s = tex2D(_Sand, p.xz * 0.7).rgb; float3 sc = float3(0.50, 0.35, 0.22) * dot(s, float3(.3, .6, .1)) * 9.6; float2 gn = 0; float gg = 0; sb_grains(p.xz, near * sn, sc, gn, gg); c = lerp(c, sc, sn * 0.92); gls = lerp(gls, 0.05 + gg, sn); n.xy = lerp(n.xy, UnpackNormal(tex2D(_SandN, p.xz * 0.7)).xy * 0.8 + gn, sn);
            o.Albedo = min(c, 0.7); o.Normal = normalize(float3(n.xy, max(n.z, 0.25))); o.Smoothness = saturate(gls); o.Metallic = 0; o.Occlusion = IN.color.r * lerp(0.75, 1, saturate(g2)); o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
