// Leaves, blades and dry grass: thin, so the sun shines through them; no two alike; they move with the wind.
Shader "SB/Leaf"
{
    Properties { _Color ("", Color) = (.2,.3,.1,1) _Dry ("", Color) = (.5,.42,.2,1) _Sway ("", Float) = 1 _Thru ("", Float) = 1 _Emit ("", Color) = (0,0,0,0) _Age ("", Vector) = (0,0,0,0) }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Leaf fullforwardshadows vertex:vert addshadow noforwardadd
        #pragma multi_compile_instancing
        #pragma target 3.5
        #include "SB.cginc"
        fixed4 _Color, _Dry; float _Sway, _Thru, _Wind;
        struct Input { float3 op; float3 wp; float4 color : COLOR; float rnd; float3 lit; };
        struct LO { fixed3 Albedo; fixed3 Normal; half3 Emission; fixed Alpha; half Occ; half Thru; };
        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o); float3 ob = float3(unity_ObjectToWorld._m03, unity_ObjectToWorld._m13, unity_ObjectToWorld._m23), p = v.vertex.xyz; o.op = p; o.rnd = frac(ob.x * 7.13 + ob.z * 3.71);
            float t = _Time.y, far = length(p.xz), arm = (min(p.y, 0.5) * 0.09 + far * 0.026) * _Sway, w = 0.16 + _Wind;
            float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz; float gust = sb_noise(wp.xz * 0.16 - float2(0.8, 0.6) * t * (0.9 + 1.6 * _Wind)) , fl = sin(t * (5 + 7 * _Wind) + p.x * 9 + p.z * 7 + o.rnd * 40) * 0.35 + sin(t * (8.3 + 9 * _Wind) + p.y * 11 + p.x * 13) * 0.2;
            wp += float3(0.8, -0.18, 0.6) * arm * w * (gust * 2.4 - 0.25) + float3(-0.6, 0.5, 0.8) * arm * w * fl; v.vertex = mul(unity_WorldToObject, float4(wp, 1)); o.wp = wp; o.lit = sb_lamps(wp, UnityObjectToWorldNormal(v.normal), 0.1, 0.5 * _Thru);
        }
        half4 LightingLeaf (LO s, half3 V, UnityGI gi)
        {
            half3 L = gi.light.dir; half nl = dot(s.Normal, L), f = saturate(nl * 0.9 + 0.1), b = saturate(-nl * 0.8 + 0.25) * s.Thru; half3 H = normalize(L + V); half sp = pow(saturate(dot(s.Normal, H)), 22) * 0.10;
            half3 thru = s.Albedo * s.Albedo * half3(3.6, 3.7, 1.7); half4 c; c.rgb = s.Albedo * (gi.light.color * f + gi.indirect.diffuse * s.Occ) + gi.light.color * (thru * b * (0.55 + 0.9 * pow(saturate(dot(-V, L)), 3)) + sp); c.a = 1; return c;
        }
        void LightingLeaf_GI (LO s, UnityGIInput data, inout UnityGI gi) { gi = UnityGlobalIllumination(data, 1, s.Normal); }
        void surf (Input IN, inout LO o)
        {
            float a = sb_noise(IN.op.xz * 6 + IN.op.y * 5 + IN.rnd * 30), b = sb_noise(IN.op.xy * 31 + IN.op.z * 27), r = frac(IN.rnd * 91.7); float3 c = lerp(_Color.rgb, _Dry.rgb, saturate((a - 0.55) * 1.7 + (r - 0.5) * 0.35)); c *= 0.72 + 0.56 * b * (0.7 + 0.6 * a);
            float3 d = ddx(IN.wp), e = ddy(IN.wp); o.Albedo = c; o.Normal = float3(0, 0, 1); o.Occ = IN.color.r; o.Thru = _Thru; o.Emission = c * IN.lit; o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
