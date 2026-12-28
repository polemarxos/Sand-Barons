// Wheel and track marks: they make the lit sand below darker in the grooves and a little brighter on the ridges.
Shader "SB/Track"
{
    SubShader
    {
        Tags { "Queue"="Geometry+20" "RenderType"="Transparent" } Blend DstColor SrcColor ZWrite Off Cull Off Offset -2, -2
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            struct a { float4 v : POSITION; float4 c : COLOR; float3 uv : TEXCOORD0; }; struct v2f { float4 pos : SV_POSITION; float a : TEXCOORD1; float3 uv : TEXCOORD0; float d : TEXCOORD2; };
            v2f vert (a i) { v2f o; o.pos = UnityObjectToClipPos(i.v); o.a = i.c.a; o.uv = i.uv; o.d = -UnityObjectToViewPos(i.v).z; return o; }
            float4 frag (v2f i) : SV_Target
            {
                float x = i.uv.x * 2 - 1, ax = abs(x), v = i.uv.y, k; float edge = smoothstep(1, .86, ax), rim = smoothstep(.70, .84, ax) * edge;
                if (i.uv.z > .5) k = -.20 - .26 * smoothstep(.3, .7, abs(frac(v / .21) * 2 - 1));                                  // bars of a crawler track
                else { float c = frac((v + ax * .10) / .16); k = -.15 - .27 * smoothstep(.30, .55, abs(c * 2 - 1)) * step(.07, ax) * step(ax, .72); }   // tyre tread
                float far = saturate(1.35 - i.d / 38); k = lerp(-.24, k, far) * edge + rim * .20; return float4((.5 + .5 * k * i.a).xxx, 1);
            }
            ENDCG
        }
    }
}
