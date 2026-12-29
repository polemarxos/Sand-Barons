// Takes the place of Unity's own step that turns the sun's shadow map into a picture: the edge is as wide as the sun is low, the same in metres near and far, and shadows end softly in the distance.
Shader "SB/SoftShadow"
{
    Properties { _ShadowMapTexture ("", any) = "" {} }
    CGINCLUDE
    #include "UnityCG.cginc"
    UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture); UNITY_DECLARE_SHADOWMAP(_ShadowMapTexture); float4 _SbSun; float _SbEdge, _SbReach;
    struct a { float4 v : POSITION; float2 uv : TEXCOORD0; float3 ray : TEXCOORD1; };
    struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 ray : TEXCOORD1; };
    v2f vert (a i) { v2f o; o.pos = UnityObjectToClipPos(i.v); o.uv = i.uv; o.ray = i.ray; return o; }
    float shade (float3 w, int c)
    {
        float3 s = mul(unity_WorldToShadow[c], float4(w, 1)).xyz; return UNITY_SAMPLE_SHADOW(_ShadowMapTexture, s);
    }
    fixed4 look (v2f i, int S)
    {
        float raw = SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, i.uv), d = Linear01Depth(raw); if (d > 0.9999) return 1; float3 v = i.ray * d; float3 w = mul(unity_CameraToWorld, float4(v, 1)).xyz;
        float3 d0 = w - unity_ShadowSplitSpheres[0].xyz, d1 = w - unity_ShadowSplitSpheres[1].xyz, d2 = w - unity_ShadowSplitSpheres[2].xyz, d3 = w - unity_ShadowSplitSpheres[3].xyz;
        float4 q = float4(dot(d0, d0), dot(d1, d1), dot(d2, d2), dot(d3, d3)); int c = q.x < unity_ShadowSplitSqRadii.x ? 0 : q.y < unity_ShadowSplitSqRadii.y ? 1 : q.z < unity_ShadowSplitSqRadii.z ? 2 : q.w < unity_ShadowSplitSqRadii.w ? 3 : 4; if (c > 3) return 1;
        float3 L = _SbSun.xyz, n = cross(ddy(w), ddx(w)); n *= dot(n, _WorldSpaceCameraPos - w) < 0 ? -1 : 1; n = normalize(n + 1e-7); float e = _SbEdge * (1 + 0.5 * c), nl = saturate(dot(n, L));
        w += n * e * (0.35 + 0.65 * (1 - nl)) + L * 0.02 * (1 + c); float3 X = normalize(cross(L, float3(0.31, 0.2, 0.93))), Y = cross(L, X); float an = 6.2831853 * frac(52.9829189 * frac(dot(i.pos.xy, float2(0.06711056, 0.00583715)))), sum = 0;
        for (int k = 0; k < S; k++) { float r = sqrt((k + 0.5) / S) * e, t = an + k * 2.3999632; sum += shade(w + (X * cos(t) + Y * sin(t)) * r, c); }
        float s = lerp(_LightShadowData.r, 1, sum / S); return lerp(s, 1, saturate((length(v) / _SbReach - 0.8) * 5));
    }
    fixed4 frag (v2f i) : SV_Target { return look(i, 16); }
    ENDCG
    SubShader { Tags { "ShadowmapFilter"="HardShadow" } Pass { ZWrite Off ZTest Always Cull Off
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #pragma target 3.5
        #pragma multi_compile_shadowcollector
        ENDCG } }
    SubShader { Tags { "ShadowmapFilter"="HardShadow_FORCE_INV_PROJECTION_IN_PS" } Pass { ZWrite Off ZTest Always Cull Off
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #pragma target 3.5
        #pragma multi_compile_shadowcollector
        ENDCG } }
    SubShader { Tags { "ShadowmapFilter"="PCF_SOFT" } Pass { ZWrite Off ZTest Always Cull Off
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #pragma target 3.5
        #pragma multi_compile_shadowcollector
        ENDCG } }
    SubShader { Tags { "ShadowmapFilter"="PCF_SOFT_FORCE_INV_PROJECTION_IN_PS" } Pass { ZWrite Off ZTest Always Cull Off
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #pragma target 3.5
        #pragma multi_compile_shadowcollector
        ENDCG } }
    Fallback Off
}
