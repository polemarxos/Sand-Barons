Shader "SB/Ghost"
{
    Properties { _Color ("", Color) = (.3,1,.5,.4) }
    SubShader { Tags { "Queue"="Transparent+5" } Blend SrcAlpha OneMinusSrcAlpha ZWrite Off
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "SB.cginc"
            float4 _Bend, _Slope;
            float4 _Color; struct v2f { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 w : TEXCOORD1; };
            v2f vert (appdata_base v) { v2f o; sb_belt(_Bend, _Slope, v.vertex, v.normal); o.pos = UnityObjectToClipPos(v.vertex); o.n = UnityObjectToWorldNormal(v.normal); o.w = mul(unity_ObjectToWorld, v.vertex).xyz; return o; }
            float4 frag (v2f i) : SV_Target { float f = 1 - abs(dot(normalize(i.n), normalize(_WorldSpaceCameraPos - i.w))); return float4(_Color.rgb * (0.7 + f), _Color.a * (0.45 + f * 0.8 + 0.1 * sin(i.w.y * 40 + _Time.y * 5))); }
            ENDCG } }
}
