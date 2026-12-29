// A whirlwind: a funnel of dust that turns, seen through at its rim. uv.x runs round it, uv.y up.
Shader "SB/Twister"
{
    Properties { _K ("", Range(0,1)) = 1 _Sun ("", Vector) = (0,1,0,0) _Tint ("", Color) = (.8,.55,.33,1) _Layer ("", Float) = 0 _Lean ("", Vector) = (0,0,0,0) }
    SubShader
    {
        Tags { "Queue"="Transparent-20" "RenderType"="Transparent" } Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            float _K, _Layer; float4 _Sun, _Tint, _Lean;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 n : TEXCOORD1; float3 v : TEXCOORD2; UNITY_FOG_COORDS(3) };
            float h2 (float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            // noise that closes after "w" steps in x
            float vn (float2 p, float w) { float2 i = floor(p), f = p - i; i.y = fmod(i.y + 65536, 64); f = f * f * (3 - 2 * f); float a = fmod(i.x + w * 64, w), b = fmod(i.x + 1 + w * 64, w); return lerp(lerp(h2(float2(a, i.y)), h2(float2(b, i.y)), f.x), lerp(h2(float2(a, fmod(i.y + 1, 64))), h2(float2(b, fmod(i.y + 1, 64))), f.x), f.y); }
            v2f vert (appdata_full v)
            {
                v2f o; float h = v.texcoord.y, t = _Time.y; float3 p = v.vertex.xyz; float2 off = _Lean.xy * h * h + float2(sin(t * 1.1 + h * 5), cos(t * 0.9 + h * 4.3)) * 1.5 * h; p.xz *= 1 + 0.10 * sin(t * 2.3 + h * 11 + _Layer); p.xz += off;
                float4 wp = mul(unity_ObjectToWorld, float4(p, 1)); o.pos = mul(UNITY_MATRIX_VP, wp); o.uv = v.texcoord.xy; o.n = UnityObjectToWorldNormal(v.normal); o.v = normalize(_WorldSpaceCameraPos - wp.xyz); UNITY_TRANSFER_FOG(o, o.pos); return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float t = fmod(_Time.y, 640), h = i.uv.y; float2 p = float2(i.uv.x + h * 1.9 - frac(t * 0.55) - _Layer * 0.37, h); float a = vn(float2(p.x * 7, p.y * 9 - t * 1.2 + _Layer * 13), 7) * 0.5 + vn(float2(p.x * 17, p.y * 22 - t * 2.1), 17) * 0.32 + vn(float2(p.x * 41, p.y * 47 - t * 3), 41) * 0.18;
                float edge = abs(dot(normalize(i.n), i.v)); float al = smoothstep(0.02, 0.55, edge) * smoothstep(0.30, 0.68, a + 0.20 * (1 - h)) * smoothstep(1, 0.62, h) * smoothstep(0, 0.03, h);
                float lit = 0.42 + 0.42 * saturate(dot(normalize(i.n), _Sun.xyz) * 0.6 + 0.4) + 0.45 * (a - 0.5); float3 c = _Tint.rgb * lit; fixed4 r = fixed4(c, al * _K * 0.92); UNITY_APPLY_FOG(i.fogCoord, r); return r;
            }
            ENDCG
        }
    }
}
