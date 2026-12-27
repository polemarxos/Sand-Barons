Shader "SB/Glass"
{
    Properties { _Color ("", Color) = (.6,.85,.9,.25) _Emit ("", Color) = (0,0,0,0) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        CGPROGRAM
        #pragma surface surf Standard alpha:premul
        #pragma target 3.0
        fixed4 _Color; float4 _Emit; struct Input { float3 viewDir; };
        void surf (Input IN, inout SurfaceOutputStandard o) { float f = pow(1 - saturate(dot(normalize(IN.viewDir), o.Normal)), 3); o.Albedo = _Color.rgb; o.Metallic = 0; o.Smoothness = 0.95; o.Alpha = saturate(_Color.a + f * 0.5); o.Emission = _Emit.rgb * _Emit.a * (0.4 + f); }
        ENDCG
    }
}
