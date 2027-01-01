// The sandstorm, drawn as a real body of dust: marched through at a quarter of the size, then laid over the picture along the edges of things.
Shader "Hidden/SB/Storm"
{
    Properties { _MainTex ("", 2D) = "white" {} }
    CGINCLUDE
    #include "UnityCG.cginc"
    #include "Storm.cginc"
    sampler2D _MainTex, _Low; float4 _MainTex_TexelSize, _Low_TexelSize, _CamPos; sampler2D_float _CameraDepthTexture; float4x4 _CamToWorld; float _Ground, _Shake, _Thin;
    struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
    v2f vert (appdata_img v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord; return o; }
    float Eye (float2 uv) { return LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture, float4(uv, 0, 0))); }
    float3 Ray (float2 uv) { float2 p = uv * 2 - 1; return mul((float3x3)_CamToWorld, float3(p.x / unity_CameraProjection._m00, p.y / unity_CameraProjection._m11, -1)); }
    float4 fragMarch (v2f i) : SV_Target
    {
        float3 r = Ray(i.uv); float l = length(r), d = Eye(i.uv); float far = d > _ProjectionParams.z * 0.98 ? 1e5 : d * l; r /= l;
        float2 px = floor(i.uv * _ScreenParams.xy) + _Shake * 5.588238; float j = frac(52.9829189 * frac(dot(px, float2(0.06711056, 0.00583715))));
        return st_march(_CamPos.xyz, r, far, j, _Ground);
    }
    float4 fragLay (v2f i) : SV_Target
    {
        float4 c = tex2D(_MainTex, i.uv); float d = Eye(i.uv); float2 t = _Low_TexelSize.xy, q = i.uv / t - 0.5, b = floor(q), f = q - b; float4 s = 0; float w = 0;
        [unroll] for (int y = 0; y < 2; y++) [unroll] for (int x = 0; x < 2; x++) { float2 u = (b + float2(x, y) + 0.5) * t; float e = Eye(u), k = (x ? f.x : 1 - f.x) * (y ? f.y : 1 - f.y) + 0.001; k *= 1 / (0.02 + abs(e - d) / max(min(e, d), 0.5)); s += tex2Dlod(_Low, float4(u, 0, 0)) * k; w += k; }
        s /= w; return float4(c.rgb * s.a + s.rgb, c.a);
    }
    // takes the grain of the steps out of the small picture
    float4 fragSoft (v2f i) : SV_Target
    {
        float2 t = _MainTex_TexelSize.xy; float d = Eye(i.uv); float4 s = 0; float w = 0;
        [unroll] for (int y = -1; y <= 2; y++) [unroll] for (int x = -1; x <= 2; x++) { float2 u = i.uv + (float2(x, y) - 0.5) * t; float e = Eye(u), k = 1 / (0.05 + abs(e - d) / max(min(e, d), 0.5)); s += tex2Dlod(_MainTex, float4(u, 0, 0)) * k; w += k; }
        return s / w;
    }
    ENDCG
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass { CGPROGRAM
               #pragma vertex vert
               #pragma fragment fragMarch
               #pragma target 3.5
               ENDCG }
        Pass { CGPROGRAM
               #pragma vertex vert
               #pragma fragment fragLay
               #pragma target 3.5
               ENDCG }
        Pass { CGPROGRAM
               #pragma vertex vert
               #pragma fragment fragSoft
               #pragma target 3.5
               ENDCG }
    }
}
