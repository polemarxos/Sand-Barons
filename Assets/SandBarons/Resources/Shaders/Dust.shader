// Lit-looking soft particles without a light pass; fades where it meets the ground.
Shader "SB/Dust"
{
    Properties { _MainTex ("", 2D) = "white" {} _Soft ("", Float) = 1 _Power ("", Float) = 1 }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" } Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex; float _Soft, _Power; UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            struct a { float4 v : POSITION; fixed4 c : COLOR; float2 uv : TEXCOORD0; }; struct v2f { float4 pos : SV_POSITION; fixed4 c : COLOR; float2 uv : TEXCOORD0; float4 sp : TEXCOORD1; };
            v2f vert (a i) { v2f o; o.pos = UnityObjectToClipPos(i.v); o.c = i.c; o.uv = i.uv; o.sp = ComputeScreenPos(o.pos); o.sp.z = -UnityObjectToViewPos(i.v).z; return o; }
            fixed4 frag (v2f i) : SV_Target { float z = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture, UNITY_PROJ_COORD(i.sp))); fixed4 c = i.c; c.a *= tex2D(_MainTex, i.uv).a * saturate((z - i.sp.z) / _Soft) * saturate(i.sp.z * 0.8 - 0.3); c.rgb *= _Power; return c; }
            ENDCG
        }
    }
}
