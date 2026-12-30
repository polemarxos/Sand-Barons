// Still black water in a cave: you see the ground near the shore, further out only the dark, with lights that glitter on it.
Shader "SB/Lake"
{
    Properties { _Shallow ("", Color) = (.05,.30,.30,1) _Deep ("", Color) = (.004,.022,.030,1) }
    SubShader
    {
        Tags { "Queue"="Transparent+4" "RenderType"="Transparent" } Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "SB.cginc"
            fixed4 _Shallow, _Deep; UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture); float4 _LakeL[8], _LakeC[8], _LakeW[4];
            struct v2f { float4 pos : SV_POSITION; float3 wp : TEXCOORD0; float4 sp : TEXCOORD1; };
            v2f vert (float4 v : POSITION) { v2f o; o.pos = UnityObjectToClipPos(v); o.wp = mul(unity_ObjectToWorld, v).xyz; o.sp = ComputeScreenPos(o.pos); o.sp.z = -UnityObjectToViewPos(v).z; return o; }
            float Waves (float2 p) { float t = _Time.y; float h = sb_noise(p * .9 + t * .16) * .5 + sb_noise(p * 2.3 - t * .24) * .25 + sb_noise(p * 6.1 + float2(t, -t) * .4) * .07; for (int i = 0; i < 4; i++) { float2 d = p - _LakeW[i].xy; float l = length(d), r = _LakeW[i].z; h += _LakeW[i].w * sin((l - r) * 5) * exp(-abs(l - r) * 1.6) * .35; } return h; }
            half4 frag (v2f i) : SV_Target
            {
                float3 v = _WorldSpaceCameraPos - i.wp; float far = length(v); v /= far; float e = .06 + far * .004, h = Waves(i.wp.xz); float3 n = normalize(float3(h - Waves(i.wp.xz + float2(e, 0)), e * 5.5, h - Waves(i.wp.xz + float2(0, e))));
                float seen = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture, UNITY_PROJ_COORD(i.sp))), through = max(0, seen - i.sp.z) * far / max(i.sp.z, .01), deep = saturate(1 - exp(-through * .55)); float fr = .03 + .97 * pow(1 - saturate(dot(n, v)), 5);
                float3 c = lerp(_Shallow.rgb * .35, _Deep.rgb, deep); float3 r = reflect(-v, n);
                for (int k = 0; k < 8; k++) { float3 d = _LakeL[k].xyz - i.wp; float l = length(d); if (_LakeL[k].w <= 0) continue; d /= l; float at = saturate(1 - l / (_LakeL[k].w * 2.6)); c += _LakeC[k].rgb * at * (pow(saturate(dot(r, d)), 260) * 9 + pow(saturate(dot(r, d)), 24) * .22 + _Shallow.rgb * .25 * at * at * (1 - deep * .6)); }
                float edge = saturate(1 - through * 3.2); c += _Shallow.rgb * edge * (.35 + .65 * sb_noise(i.wp.xz * 7 + _Time.y * .5)) * .5; c += fr * float3(.012, .030, .034);
                return half4(c, saturate(.35 + deep * .65 + fr) * saturate(through * 14));
            }
            ENDCG
        }
    }
}
