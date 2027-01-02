// Coat of an animal: the body is drawn again and again, a little larger each time, and only the hairs are kept.
Shader "SB/Fur"
{
    Properties { _Color ("", Color) = (.5,.35,.2,1) _Len ("", Float) = .02 _Dense ("", Float) = 420 _Shell ("", Float) = 0 }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        CGPROGRAM
        #pragma surface surf Fur vertex:vert noforwardadd
        #pragma multi_compile_instancing
        #pragma target 3.5
        #include "SB.cginc"
        fixed4 _Color; float _Len, _Dense, _Wind; UNITY_INSTANCING_BUFFER_START(P) UNITY_DEFINE_INSTANCED_PROP(float, _Shell) UNITY_INSTANCING_BUFFER_END(P)
        struct Input { float3 op; float3 on; float3 lit; float4 color : COLOR; };
        struct FO { fixed3 Albedo; fixed3 Normal; half3 Emission; fixed Alpha; half Occ; half Tip; };
        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o); float h = UNITY_ACCESS_INSTANCED_PROP(P, _Shell); o.op = v.vertex.xyz; o.on = v.normal; float3 dn = mul((float3x3)unity_WorldToObject, float3(0.8 * _Wind * sin(_Time.y * 7 + v.vertex.y * 9) * 0.5, -1, 0)); float long_ = _Len * (0.65 + 0.9 * sb_noise(v.vertex.yz * 5 + v.vertex.x * 3));
            v.vertex.xyz += (v.normal * h + dn * h * h * 0.75) * long_; v.normal = normalize(v.normal + dn * h * 0.5); o.lit = sb_lamps(mul(unity_ObjectToWorld, v.vertex).xyz, UnityObjectToWorldNormal(v.normal), 0.25, 0);
        }
        half4 LightingFur (FO s, half3 V, UnityGI gi)
        {
            half3 L = gi.light.dir; half nl = saturate(dot(s.Normal, L) * 0.75 + 0.25); half rim = pow(1 - saturate(dot(s.Normal, V)), 3) * saturate(dot(-V, L) * 0.5 + 0.6) * s.Tip; half4 c; c.rgb = s.Albedo * (gi.light.color * (nl + rim * 1.1) + gi.indirect.diffuse * s.Occ); c.a = 1; return c;
        }
        void LightingFur_GI (FO s, UnityGIInput data, inout UnityGI gi) { gi = UnityGlobalIllumination(data, 1, s.Normal); }
        // every hair leans back along the body, and a little to the side with its neighbours
        float hair (float3 op, float3 on, float h, out float id, out float cl, out float px)
        {
            float3 a = abs(normalize(on)); float2 q, d; if (a.y > a.x && a.y > a.z) { q = op.xz; d = float2(0, 1); } else if (a.x > a.z) { q = op.zy; d = float2(0.86, 0.5); } else { q = op.xy; d = float2(0, 1); } float fine = _Dense * 1.15; px = max(fwidth(q.x), fwidth(q.y)) * fine;
            cl = sb_noise(q * 30) * 0.6 + sb_noise(q * 75) * 0.4; d = normalize(d + float2(-d.y, d.x) * ((sb_noise(q * 11 + 3) - 0.5) * 1.1 + (cl - 0.5) * 0.5)); q += d * h * h * _Len * 1.5 + float2(-d.y, d.x) * (cl - 0.5) * 0.010 * h * h;
            float2 p = q * fine, i = floor(p), f = p - i - 0.5; float4 k = sb_h4(i + 91.7); id = k.w; f -= (k.xy - 0.5) * 0.5; return step(h, k.z * 0.6 + 0.4) * step(length(f), 0.56 * (1.05 - h * 0.62));
        }
        void surf (Input IN, inout FO o)
        {
            float h = UNITY_ACCESS_INSTANCED_PROP(P, _Shell); float id, cl, px, k = hair(IN.op, IN.on, h, id, cl, px); k = lerp(k, step(h, 0.35 + 0.65 * cl), saturate(px * 0.7 - 1)); clip(max(k, step(h, 0.05)) - 0.5);   // the lowest layer is the dark skin between the hairs
           
            float patch_ = sb_noise(IN.op.zy * 3.1 + IN.op.x * 2); o.Albedo = _Color.rgb * (0.30 + 0.95 * h) * (0.62 + 0.76 * id) * (0.82 + 0.36 * patch_) * (0.85 + 0.3 * cl); o.Normal = float3(0, 0, 1); o.Occ = IN.color.r * (0.45 + 0.55 * h); o.Tip = h; o.Emission = o.Albedo * IN.lit / (1 + 0.35 * max(IN.lit.r, IN.lit.b)) * (0.10 + 0.14 * h); o.Alpha = 1;
        }
        ENDCG
    }
}
