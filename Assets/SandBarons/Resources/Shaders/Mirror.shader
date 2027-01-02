// The tall mirror in the tent: shows what its own camera sees (Views16.cs), a little greenish and worn at the rim.
Shader "SB/Mirror"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "SB.cginc"
            sampler2D _MirT; float _MirOn; struct v2f { float4 pos : SV_POSITION; float4 sp : TEXCOORD0; float2 uv : TEXCOORD1; };
            v2f vert (appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.sp = ComputeScreenPos(o.pos); o.uv = v.texcoord.xy; return o; }
            half4 frag (v2f i) : SV_Target
            {
                float3 dull = unity_AmbientSky.rgb * 0.10 + 0.02, c = lerp(dull, tex2Dproj(_MirT, UNITY_PROJ_COORD(i.sp)).rgb, _MirOn); float2 e = min(i.uv, 1 - i.uv) * float2(0.56, 1.5); float rim = 1 - smoothstep(0.0, 0.05, min(e.x, e.y) + (sb_noise(i.uv * float2(9, 22)) - 0.5) * 0.05);
                return half4(lerp(c * float3(0.90, 0.95, 0.92), dull * float3(0.9, 0.75, 0.55), rim * 0.75), 1);
            }
            ENDCG
        }
    }
}
