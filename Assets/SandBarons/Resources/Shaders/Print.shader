// Presses a shape into the map of footprints: red = how deep, green = the rim that is pushed up. uv: -1..1 across and along; z = kind, w = strength.
Shader "SB/Print"
{
    SubShader
    {
        Pass
        {
            Cull Off ZWrite Off ZTest Always BlendOp Max Blend One One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            struct a { float4 v : POSITION; float4 uv : TEXCOORD0; float4 c : COLOR; }; struct v2f { float4 pos : SV_POSITION; float4 uv : TEXCOORD0; float2 ph : TEXCOORD1; };
            v2f vert (a i) { v2f o; o.pos = float4(i.v.x * 2 - 1, (i.v.y * 2 - 1) * _ProjectionParams.x, 0.5, 1); o.uv = i.uv; o.ph = i.c.rg; return o; }
            float el (float2 p, float2 c, float2 r) { return length((p - c) / r); }   // 1 on the edge of an ellipse
            float2 press (float d, float soft) { return float2(1 - smoothstep(1 - soft, 1, d), smoothstep(0.86, 1.04, d) * (1 - smoothstep(1.06, 1.42, d))); }
            float2 both (float2 a, float2 b) { return float2(max(a.x, b.x), max(a.y, b.y) ); }
            float4 frag (v2f i) : SV_Target
            {
                float2 p = i.uv.xy; int k = (int)(i.uv.z + 0.5); float2 r = 0;
                if (k == 0) { r = both(press(el(p, float2(0.04, 0.34), float2(0.50, 0.46)), 0.22), press(el(p, float2(-0.02, -0.52), float2(0.38, 0.32)), 0.22)); r = both(r, press(el(p, float2(0.02, -0.12), float2(0.28, 0.40)), 0.4) * float2(0.62, 1)); r.x *= 0.72 + 0.28 * smoothstep(0.25, 0.5, abs(frac(p.y * 4.2 + abs(p.x) * 0.8) - 0.5) * 2) + 0.12 * saturate(p.y); }              // boot: ball, heel, bars of the sole
                else if (k == 1) { r = both(press(el(p, float2(-0.30, 0.02), float2(0.36, 0.72)), 0.45), press(el(p, float2(0.30, 0.02), float2(0.36, 0.72)), 0.45)); r = both(r, press(el(p, float2(0, -0.12), float2(0.56, 0.58)), 0.5) * float2(0.8, 1)); }                                                        // the soft two toes of a camel
                else if (k == 2) { r = press(el(p, float2(0, -0.28), float2(0.40, 0.34)), 0.4); r = both(r, press(el(p, float2(-0.52, 0.16), float2(0.20, 0.30)), 0.4)); r = both(r, press(el(p, float2(-0.19, 0.48), float2(0.19, 0.30)), 0.4)); r = both(r, press(el(p, float2(0.19, 0.48), float2(0.19, 0.30)), 0.4)); r = both(r, press(el(p, float2(0.52, 0.16), float2(0.20, 0.30)), 0.4)); }   // paw
                else if (k == 3 || k == 4)
                {
                    float ax = abs(p.x), v = i.ph.x * 64 + p.y * 0.5 * i.uv.w; float body = 1 - smoothstep(0.74, 0.80, ax), t;
                    if (k == 4) t = 0.55 + 0.45 * smoothstep(0.35, 0.60, abs(frac(v / 0.21) * 2 - 1)); else { float c = frac((v + ax * 0.10) / 0.16); t = 0.60 + 0.40 * smoothstep(0.30, 0.55, abs(c * 2 - 1)) * step(0.07, ax); }   // crawler bars, tyre tread
                    r = float2(body * t, smoothstep(0.72, 0.84, ax) * (1 - smoothstep(0.86, 1.0, ax))); return float4(r * 0.9 * saturate(i.ph.y) * (1 - smoothstep(0.62, 1.0, abs(p.y))), 0, 1);   // the ends run into the next piece
                }
                else if (k == 5) r = press(length(p) * 1.15, 0.8);                                                                                      // the prick of a leg
                else if (k == 6) r = press(length(p) * 1.05, 0.95) * float2(1, 0.7);                                                                      // something heavy lay here
                else { float ax = abs(p.x); r = float2(1 - smoothstep(0.25, 0.70, ax), smoothstep(0.55, 0.75, ax) * (1 - smoothstep(0.78, 1, ax))); r *= 0.8; }    // dragged over the ground
                return float4(r * saturate(i.uv.w), 0, 1);
            }
            ENDCG
        }
    }
}
