// Everything built: colour + projected grime. Vertex colour: r = baked shade, g = worn edge.
Shader "SB/Machine"
{
    Properties
    {
        _Color ("Colour", Color) = (1,1,1,1) _Tex ("Detail", 2D) = "gray" {} _Nor ("Normal", 2D) = "bump" {} _Rgh ("Roughness", 2D) = "gray" {}
        _Scale ("Scale", Float) = 0.6 _Detail ("Detail strength", Float) = 0.6 _TexCol ("Texture colour", Float) = 0 _Bump ("Bump", Float) = 0.6
        _Metal ("Metal", Float) = 0 _Smooth ("Smooth", Float) = 0.5 _Wear ("Wear", Float) = 1 _WearCol ("Wear colour", Color) = (.45,.43,.40,1) _Dust ("Dust", Float) = 0.6
        _Mean ("", Float) = 0.3 _Emit ("Glow", Color) = (0,0,0,0) _Scroll ("Scroll", Float) = 0 _Grain ("Grains", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert addshadow
        #pragma multi_compile_instancing
        #pragma target 3.5
        #include "SB.cginc"
        fixed4 _Color, _WearCol; sampler2D _Tex, _Nor, _Rgh; float _Scale, _Detail, _TexCol, _Bump, _Metal, _Smooth, _Wear, _Dust, _Scroll, _Mean, _Grain; float4 _Emit;
        UNITY_INSTANCING_BUFFER_START(P) UNITY_DEFINE_INSTANCED_PROP(float4, _Tint) UNITY_DEFINE_INSTANCED_PROP(float4, _Bend) UNITY_DEFINE_INSTANCED_PROP(float4, _Slope) UNITY_DEFINE_INSTANCED_PROP(float4, _Age) UNITY_INSTANCING_BUFFER_END(P)
        struct Input { float3 op; float3 on; float3 wn; float4 color : COLOR; };
        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o); o.op = v.vertex.xyz; o.on = v.normal; float3 a = abs(v.normal); sb_belt(UNITY_ACCESS_INSTANCED_PROP(P, _Bend), UNITY_ACCESS_INSTANCED_PROP(P, _Slope), v.vertex, v.normal); o.wn = UnityObjectToWorldNormal(v.normal);
            float3 t = a.y > a.x && a.y > a.z ? float3(1, 0, 0) : a.x > a.z ? float3(0, 0, 1) : float3(1, 0, 0); v.tangent = float4(normalize(t - v.normal * dot(t, v.normal)), -1);
        }
        float4 tri (sampler2D s, float3 p, float3 w) { return tex2D(s, p.zy) * w.x + tex2D(s, p.xz) * w.y + tex2D(s, p.xy) * w.z; }
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float3 p = IN.op * _Scale; p.z -= _Scroll * _Time.y * _Scale * (UNITY_ACCESS_INSTANCED_PROP(P, _Slope).w > 0.5 ? UNITY_ACCESS_INSTANCED_PROP(P, _Bend).w : 1); float3 w = pow(abs(IN.on), 6); w /= dot(w, 1);
            float3 t = tri(_Tex, p, w).rgb; float g = saturate(dot(t, 0.333) / _Mean * 0.5); float3 n = UnpackNormal(tri(_Nor, p, w)); float r = tri(_Rgh, p, w).r;
            float3 base = lerp(_Color.rgb * lerp(1, saturate(g * 2.1), _Detail), t * _Color.rgb * 2, _TexCol);
            float worn = saturate((IN.color.g * 1.5 + (0.40 - g) * 1.1 - 0.20) * 3) * _Wear;
            float4 age = UNITY_ACCESS_INSTANCED_PROP(P, _Age); float3 ap = IN.op + age.z; float an = 0;
            if (age.x + age.y > 0.01)
            {
                an = sb_noise(ap.xz * 1.7 + ap.y * 1.3) * 0.6 + sb_noise(ap.xy * 5.1 + ap.z * 3.7) * 0.4;   // the same patches from every side
                float chip = smoothstep(0.80 - 0.30 * age.y, 0.86 - 0.26 * age.y, an * 0.7 + (0.45 - g) * 0.5 + IN.color.g * 0.45) * step(0.02, age.y) * saturate(_Wear * 2);
                float drip = smoothstep(0.62, 0.85, sb_noise(float2((ap.x + ap.z) * 6.3, ap.y * 0.7))) * smoothstep(0.35, 0.7, an) * age.y * (1 - abs(IN.wn.y)) * saturate(_Wear * 2);
                float3 rust = lerp(float3(0.20, 0.075, 0.030), float3(0.36, 0.155, 0.055), g); base = lerp(base, rust, saturate(chip * 0.92 + drip * 0.55)); worn *= 1 - chip; g = lerp(g, 0.35, chip);
            }
            base = lerp(base, _WearCol.rgb * (0.6 + g), worn); float metal = lerp(_Metal, 0.85, worn);
            float dust = saturate((IN.wn.y - 0.35) * 1.5) * _Dust * saturate(sb_noise(IN.op.xz * 2.3 + IN.op.y) * 1.5 - 0.15 + (1 - IN.color.r) * 0.4) * 0.7 + (1 - IN.color.r) * 0.16 * _Dust;
            dust += age.x * saturate(-0.08 + saturate(IN.wn.y * 1.1) * 0.75 + (an - 0.45) * 2.4 + (1 - IN.color.r) * 0.55) * 0.85 * (0.25 + 0.75 * saturate(_Dust * 1.5));
            dust = saturate(dust); base = lerp(base, float3(0.66, 0.46, 0.29), dust * 0.75);
            if (_Grain > 0.5) { float gg = 0; float3 an = abs(IN.on); float2 gp = an.y > 0.6 ? IN.op.xz : an.x > an.z ? IN.op.zy : IN.op.xy; sb_grains(gp + 40, 1, base, n.xy, gg); r -= gg; }
            #ifdef INSTANCING_ON
            float4 tn = UNITY_ACCESS_INSTANCED_PROP(P, _Tint); base = lerp(base, tn.rgb, tn.a);
            #endif
            o.Albedo = base; o.Normal = normalize(float3(n.xy * _Bump, max(n.z, 0.2))); o.Metallic = metal * (1 - dust); o.Smoothness = saturate(lerp(_Smooth * (1.35 - r * 0.7), 0.1, dust)); o.Occlusion = IN.color.r; o.Emission = _Emit.rgb * _Emit.a; o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
