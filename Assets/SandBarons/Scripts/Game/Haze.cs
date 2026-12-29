using UnityEngine; using UnityEngine.Rendering;
namespace SandBarons
{
    /// <summary>The dust that a lamp lights up in the dark. Thin in calm air, thick in wind and storm.</summary>
    public class Haze : MonoBehaviour
    {
        static Mesh ball; static Material mat; Light l; MeshRenderer r; Transform t; MaterialPropertyBlock mp; public float Much = 1; static readonly int At = Shader.PropertyToID("_At"), Dir = Shader.PropertyToID("_Dir"), Ball = Shader.PropertyToID("_Ball"), Col = Shader.PropertyToID("_Col");
        public static void On(Light l, float much = 1) { var h = l.gameObject.AddComponent<Haze>(); h.l = l; h.Much = much; }
        void LateUpdate()
        {
            if (!l) return; bool on = l.enabled && l.intensity > .05f && PostFx.quality > 0 && !Env.Under && Env.DayK < .6f; if (on && !r) Make(); if (!r) return; if (r.enabled != on) r.enabled = on; if (!on) return;
            bool spot = l.type == LightType.Spot; var p = l.transform.position; var d = l.transform.forward; float reach = Mathf.Min(l.range, spot ? 22 : 13), half = l.spotAngle * .5f * Mathf.Deg2Rad, rad = spot ? reach * .5f * Mathf.Max(1, Mathf.Sqrt(1 + 4 * Mathf.Pow(Mathf.Tan(half), 2)) * .8f) : reach; var mid = spot ? p + d * reach * .5f : p;
            t.position = mid; t.rotation = Quaternion.identity; var s = l.transform.lossyScale; t.localScale = new Vector3(2.06f * rad / s.x, 2.06f * rad / s.y, 2.06f * rad / s.z); float thick = (.018f + .06f * Env.Wind + .10f * Env.Storm) * (1 - Env.DayK) * Much; var c = l.color.linear * (l.intensity * thick * (spot ? .55f : .30f));
            mp.SetVector(At, new Vector4(p.x, p.y, p.z, reach)); mp.SetVector(Dir, new Vector4(d.x, d.y, d.z, spot ? Mathf.Cos(half) : -2)); mp.SetVector(Ball, new Vector4(mid.x, mid.y, mid.z, rad)); mp.SetVector(Col, new Vector4(c.r, c.g, c.b, 1)); r.SetPropertyBlock(mp);
        }
        void Make()
        {
            if (!mat) mat = new Material(Resources.Load<Shader>("Shaders/Beam")); if (!ball) ball = Sphere(); var g = new GameObject("haze"); g.layer = 1; t = g.transform; t.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = ball; r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; mp = new MaterialPropertyBlock();
        }
        static Mesh Sphere()
        {
            const int A = 16, B = 10; var v = new Vector3[(A + 1) * (B + 1)]; var i = new int[A * B * 6]; int o = 0; for (int y = 0; y <= B; y++) for (int x = 0; x <= A; x++) { float a = x * Mathf.PI * 2 / A, b = y * Mathf.PI / B; v[y * (A + 1) + x] = new Vector3(Mathf.Sin(b) * Mathf.Cos(a), Mathf.Cos(b), Mathf.Sin(b) * Mathf.Sin(a)) * .53f; }
            for (int y = 0; y < B; y++) for (int x = 0; x < A; x++) { int a = y * (A + 1) + x, c = a + A + 1; i[o++] = a; i[o++] = a + 1; i[o++] = c; i[o++] = a + 1; i[o++] = c + 1; i[o++] = c; } var m = new Mesh { name = "ball", vertices = v, triangles = i }; m.RecalculateBounds(); return m;
        }
    }
}
