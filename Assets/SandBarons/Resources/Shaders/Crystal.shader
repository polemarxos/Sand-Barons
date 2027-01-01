// Crystals and desert glass: clear rims, veins that lie deeper than the surface, light that shines through against the sun. Vertex colour: r = baked shade.
Shader "SB/Crystal"
{
    Properties { _Color ("", Color) = (.3,.7,.9,1) _Deep ("", Color) = (.02,.08,.16,1) _Glow ("", Float) = .1 _Size ("", Float) = 1 _Smooth ("", Float) = .93 }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert addshadow
        #pragma target 3.5
        #include "SB.cginc"
        fixed4 _Color, _Deep; float _Glow, _Size, _Smooth;
        struct Input { float3 op; float3 wn; float3 wp; float3 ov; float4 color : COLOR; };
        void vert (inout appdata_full v, out Input o) { UNITY_INITIALIZE_OUTPUT(Input, o); o.op = v.vertex.xyz * _Size; o.wn = UnityObjectToWorldNormal(v.normal); o.wp = mul(unity_ObjectToWorld, v.vertex).xyz; o.ov = normalize(ObjSpaceViewDir(v.vertex)); }
        float vein (float3 p) { float a = sb_noise(p.xy * 2.3 + p.z * 1.7), b = sb_noise(p.zy * 3.1 + p.x * 1.3 + 9); return pow(saturate(1 - abs(a - 0.5) * 5), 3) * 0.7 + pow(saturate(1 - abs(b - 0.5) * 6), 3) * 0.5; }
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float3 V = normalize(_WorldSpaceCameraPos - IN.wp), N = normalize(IN.wn); float nv = saturate(dot(N, V)), rim = pow(1 - nv, 2.5);
            float v1 = vein(IN.op - IN.ov * 0.10), v2 = vein(IN.op * 1.7 - IN.ov * 0.45 + 5), cloudy = sb_noise(IN.op.xz * 1.4 + IN.op.y * 0.9);
            float3 c = lerp(_Deep.rgb, _Color.rgb, saturate(0.25 + 0.55 * cloudy + rim * 0.6)); c += _Color.rgb * (v1 * 0.22 + v2 * 0.16); float3 fr = sb_noise(IN.op.xy * 9 + IN.op.z * 7) * sb_noise(IN.op.zy * 21 + 3); c = lerp(c, float3(0.62, 0.66, 0.66), saturate(fr * 0.8 + smoothstep(0.35, -0.1, IN.op.y) * 0.35));
            float lum = dot(unity_AmbientSky.rgb, 0.333), thru = pow(saturate(dot(-V, normalize(_WorldSpaceLightPos0.xyz)) * 0.5 + 0.5), 4) * saturate(_WorldSpaceLightPos0.y * 4);
            o.Albedo = c * 0.55; o.Metallic = 0; o.Smoothness = _Smooth - cloudy * 0.12; o.Occlusion = lerp(1, IN.color.r, 0.7);
            o.Emission = _Color.rgb * ((v1 * 0.12 + v2 * 0.10 + rim * 0.30 + thru * 0.60) * lum * lerp(0.6, 1, IN.color.r) + _Glow * (0.5 + 0.4 * v1 + 0.3 * v2)); o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
