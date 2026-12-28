// The front of a giant storm: a wall of dust that rolls towards the camp.
Shader "SB/Haboob"
{
    Properties { _K ("", Range(0,1)) = 1 _Sun ("", Vector) = (0,1,0,0) _Tint ("", Color) = (.6,.4,.25,1) _Haze ("", Color) = (.8,.65,.5,1) _HazeK ("", Range(0,1)) = .3 _Layer ("", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent-40" "RenderType"="Transparent" } Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float _K, _HazeK, _Layer; float4 _Sun, _Tint, _Haze;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 n : TEXCOORD1; };
            float h2 (float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float vn (float2 p) { float2 i = floor(p), f = p - i; f = f * f * (3 - 2 * f); return lerp(lerp(h2(i), h2(i + float2(1, 0)), f.x), lerp(h2(i + float2(0, 1)), h2(i + 1), f.x), f.y); }
            float fbm (float2 p) { float a = 0, w = .5; for (int k = 0; k < 5; k++) { a += w * vn(p); p = p * 2.03 + 17.3; w *= .5; } return a; }
            // billows: round heads with dark folds between them
            float puffs (float2 p) { float t = _Time.y * 0.05; float2 q = p + float2(fbm(p * 1.3 + t), fbm(p * 1.3 - t + 9)) * 0.55; float a = 0, w = .55; for (int k = 0; k < 4; k++) { a += w * (1 - abs(vn(q + float2(0, -t * (2 + k))) * 2 - 1)); q = q * 2.1 + 5.7; w *= .5; } return a; }
            v2f vert (appdata_full v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; o.n = UnityObjectToWorldNormal(v.normal); return o; }
            fixed4 frag (v2f i) : SV_Target
            {
                float2 p = float2(i.uv.x * 26 + _Layer * 7.7, i.uv.y * 3.2); float a = puffs(p), b = puffs(p + float2(0.06, 0.09)); float lit = saturate(0.5 + (a - b) * 3.2 * (0.5 + 0.5 * _Sun.y)) ; float deep = smoothstep(0.25, 0.85, a);
                float top = 0.62 + 0.30 * fbm(float2(i.uv.x * 9 + _Layer * 3, _Layer)) + 0.16 * a; float al = smoothstep(top, top - 0.16, i.uv.y) * smoothstep(0, 0.10, i.uv.x) * smoothstep(1, 0.90, i.uv.x);
                float3 c = _Tint.rgb * (0.30 + 0.75 * deep * lit + 0.35 * i.uv.y); c = lerp(c, _Haze.rgb, _HazeK); return fixed4(c, al * _K);
            }
            ENDCG
        }
    }
}
