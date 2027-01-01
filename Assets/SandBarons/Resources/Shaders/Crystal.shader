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
            // clear stone: what you see in it is the sky and the ground behind, bent by every face its own way, with clouds and a few cracks inside
            float3 face = floor(N * 7 + 0.5); float h1 = sb_hash(face.xy + face.z * 3.7), h2 = sb_hash(face.zy + face.x * 5.1); float3 rd = refract(-V, N, 0.64); float bend = rd.y + (h1 - 0.5) * 0.9 + (sb_noise(IN.op.xy * 1.1 - IN.ov.xy * 0.6 + h2 * 9) - 0.5) * 0.5;
            float3 sky = unity_AmbientSky.rgb * float3(0.95, 1.05, 1.15), gnd = unity_AmbientGround.rgb * 0.75, env = lerp(gnd, sky, smoothstep(-0.55, 0.35, bend)); float crack = pow(saturate(1 - abs(sb_noise(IN.op.zy * 1.6 - IN.ov.zy * 0.35 + IN.op.x * 1.3) - 0.5) * 22), 2) * smoothstep(0.45, 0.7, sb_noise(IN.op.xz * 2.1 + 3));
            float milk = smoothstep(0.45, 0.85, sb_noise(IN.op.xy * 1.3 - IN.ov.xy * 0.25 + 7)) * 0.5 + smoothstep(0.30, 0.0, frac(IN.op.y * 0.02 + 0.5) - 0.5 + 0.1) * 0.25; float thru = pow(saturate(dot(-V, normalize(_WorldSpaceLightPos0.xyz)) * 0.5 + 0.5), 5) * saturate(_WorldSpaceLightPos0.y * 4);
            float3 tint = lerp(_Deep.rgb * 1.6, _Color.rgb, saturate(0.45 + 0.35 * h2 + rim * 0.5)); o.Albedo = lerp(_Deep.rgb * 0.35, float3(0.50, 0.55, 0.57) * (_Color.rgb + 0.35), saturate(milk * 0.45 + crack * 0.35)); o.Metallic = 0; o.Smoothness = _Smooth; o.Occlusion = lerp(1, IN.color.r, 0.6);
            env = lerp(dot(env, 0.333).xxx, env, 0.5); o.Emission = env * tint * (0.62 + 0.25 * rim) * lerp(0.55, 1, IN.color.r) * (1 - milk * 0.4) + _LightColor0.rgb * _Color.rgb * thru * 0.35 + _Color.rgb * _Glow * (0.6 + crack); o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
