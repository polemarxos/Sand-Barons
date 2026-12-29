// Light that hangs in dusty air round a lamp. Drawn from the inside of a ball round the lit space, a few steps along each view ray.
Shader "SB/Beam"
{
    SubShader
    {
        Tags { "Queue"="Transparent+20" "RenderType"="Transparent" } Blend One One ZWrite Off ZTest Always Cull Front
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "SB.cginc"
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture); float4 _At, _Dir, _Ball, _Col; float _Wind;
            struct v2f { float4 pos : SV_POSITION; float4 sp : TEXCOORD0; float3 wp : TEXCOORD1; };
            v2f vert (float4 v : POSITION) { v2f o; o.wp = mul(unity_ObjectToWorld, v).xyz; o.pos = UnityObjectToClipPos(v); o.sp = ComputeScreenPos(o.pos); o.sp.z = -UnityObjectToViewPos(v).z; return o; }
            // _At.w = range, _Dir.w = cosine of the half angle (-2 = all round), _Ball = the ball
            half4 frag (v2f i) : SV_Target
            {
                float3 ro = _WorldSpaceCameraPos, rd = i.wp - ro; float len = length(rd); rd /= len; float seen = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture, UNITY_PROJ_COORD(i.sp))) * len / max(i.sp.z, 0.01);
                float3 oc = ro - _Ball.xyz; float b = dot(oc, rd), q = b * b - dot(oc, oc) + _Ball.w * _Ball.w; if (q <= 0) return 0; q = sqrt(q); float t0 = max(0.15, -b - q), t1 = min(seen, -b + q); if (t1 <= t0) return 0;
                const int S = 14; float st = (t1 - t0) / S, j = frac(52.9829189 * frac(dot(i.pos.xy, float2(0.06711056, 0.00583715)))), sum = 0;
                for (int k = 0; k < S; k++)
                {
                    float3 p = ro + rd * (t0 + (k + j) * st), d = p - _At.xyz; float l = length(d) + 1e-3, f = saturate(1 - l / _At.w); f *= f / (0.35 + l * l * 0.30); if (_Dir.w > -1.5) f *= smoothstep(_Dir.w, lerp(_Dir.w, 1, 0.55), dot(d / l, _Dir.xyz)) * saturate(l * 1.4);
                    if (f > 0.0005) { float2 w = float2(_Time.y * (0.35 + 2.4 * _Wind), _Time.y * 0.2); f *= 0.35 + 1.3 * sb_noise(p.xz * 0.55 - w + p.y * 0.7) * (0.5 + sb_noise(float2(p.x + p.z, p.y) * 1.7 - w * 1.6)); }
                    sum += f;
                }
                return half4(_Col.rgb * 2.2 * (1 - exp(-sum * st * 0.42)), 0);
            }
            ENDCG
        }
    }
}
