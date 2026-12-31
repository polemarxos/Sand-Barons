// Table mountains far away. They have their own haze, so that they stay as pale shapes long after the dunes are lost in the dust.
Shader "SB/Cliff"
{
    Properties { _Rock ("", 2D) = "gray" {} _RockN ("", 2D) = "bump" {} _Sand ("", 2D) = "gray" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Lambert vertex:vert finalcolor:haze nofog noshadow nolightmap
        #pragma target 3.5
        #include "SB.cginc"
        sampler2D _Rock, _RockN, _Sand; float4 _HazeCol; float _HazeK;
        struct Input { float3 wp; float3 wn; float4 color : COLOR; };
        void vert (inout appdata_full v, out Input o) { UNITY_INITIALIZE_OUTPUT(Input, o); o.wp = mul(unity_ObjectToWorld, v.vertex).xyz; o.wn = UnityObjectToWorldNormal(v.normal); v.tangent = float4(1, 0, 0, -1); }
        void surf (Input IN, inout SurfaceOutput o)
        {
            float3 p = IN.wp, n = normalize(IN.wn), w = pow(abs(n), 4); w /= w.x + w.y + w.z; float3 c = 0; float k1 = 0.021, k2 = 0.0063;
            c += (tex2D(_Rock, p.zy * k1).rgb * 0.6 + tex2D(_Rock, p.zy * k2).rgb * 0.4) * w.x + (tex2D(_Rock, p.xy * k1).rgb * 0.6 + tex2D(_Rock, p.xy * k2).rgb * 0.4) * w.z + tex2D(_Rock, p.xz * k1).rgb * w.y; float l = dot(c, float3(.3, .6, .1)) / 0.12;
            float y = p.y + sb_noise(p.xz / 60) * 9, s1 = sb_noise(float2(y * 0.13, 3)), s2 = sb_noise(float2(y * 0.55, 9)), s3 = sb_noise(float2(y * 1.7, 5)); float3 band = lerp(float3(0.42, 0.205, 0.115), float3(0.60, 0.39, 0.245), s1); band = lerp(band, float3(0.30, 0.135, 0.085), smoothstep(0.55, 0.8, s2) * 0.7); band *= 0.86 + 0.28 * s3;
            float flat_ = smoothstep(0.55, 0.80, n.y); c = band * lerp(0.55, 1.35, saturate(l * 0.55)); c = lerp(c, float3(0.62, 0.42, 0.25) * (0.8 + 0.4 * sb_noise(p.xz / 9)), flat_ * 0.85); o.Albedo = c * IN.color.r; o.Alpha = 1;
        }
        void haze (Input IN, SurfaceOutput o, inout fixed4 color)
        {
            float d = length(IN.wp - _WorldSpaceCameraPos); float h = max(IN.wp.y - 4, 0); float a = 1 - exp(-d * 0.00095 * _HazeK * (0.75 + 1.1 * exp(-h / 26))); color.rgb = lerp(color.rgb, unity_FogColor.rgb, saturate(max(a, _HazeCol.a)));
            #ifdef UNITY_PASS_FORWARDADD
            color.rgb = 0;
            #endif
        }
        ENDCG
    }
}
