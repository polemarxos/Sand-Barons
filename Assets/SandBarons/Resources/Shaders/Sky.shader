Shader "SB/Sky"
{
    Properties { _Tex ("", 2D) = "gray" {} }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" } Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "SB.cginc"
            sampler2D _Tex; half4 _Tex_HDR; float4 _SunDir; float4 _FogCol;
            struct v2f { float4 pos : SV_POSITION; float3 d : TEXCOORD0; };
            v2f vert (float4 v : POSITION) { v2f o; o.pos = UnityObjectToClipPos(v); o.d = v.xyz; return o; }
            float3 moon (float3 d, float3 m, float r, float3 col, float3 sky)
            {
                float c = dot(d, m); if (c < cos(r * 1.02)) return sky; float3 x = normalize(cross(float3(0, 1, 0), m)), y = cross(m, x); float2 q = float2(dot(d, x), dot(d, y)) / sin(r); float l = dot(q, q);
                float3 n = normalize(x * q.x + y * q.y - m * sqrt(saturate(1 - l))); float li = saturate(dot(n, _SunDir.xyz) * 1.2 + 0.05); float s = 0.7 + 0.5 * sb_noise(q * 3 + 4) * sb_noise(q * 9) ;
                float a = smoothstep(1.02, 0.97, l); return lerp(sky, sky * 0.9 + col * li * s, a);   // the bright air stays in front of it, as with our own moon by day
            }
            half4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.d); float2 uv = float2(atan2(d.x, d.z) / 6.2831853 + 0.5, 0.5 + asin(clamp(d.y, -0.02, 1)) / 3.14159265);
                float3 c = min(tex2Dlod(_Tex, float4(uv, 0, 0)).rgb, 30); c = c * float3(1.06, 0.94, 0.80) * 1.15;
                c = moon(d, normalize(float3(-0.72, 0.42, 0.62)), 0.085, float3(0.55, 0.42, 0.33), c); c = moon(d, normalize(float3(-0.42, 0.55, 0.72)), 0.028, float3(0.6, 0.6, 0.62), c);
                float haze = exp(-max(d.y, 0) * 11); c = lerp(c, _FogCol.rgb, haze * 0.92); return half4(c, 1);
            }
            ENDCG
        }
    }
}
