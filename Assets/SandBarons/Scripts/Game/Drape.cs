using System.Collections.Generic; using UnityEngine;
namespace SandBarons
{
    /// <summary>Cloth that moves: the skirt of the coat and the end of the scarf. Points on threads, pulled by weight, wind and the steps of whoever wears them.</summary>
    public class Drape : MonoBehaviour
    {
        class Sheet { public int C, R; public Vector3[] p, was, hung; public float down; public float[] wide; public Transform on; public Mesh m; public GameObject g; public Vector3[] v, n; public bool round; }
        Model suit; readonly List<Sheet> sh = new List<Sheet>(); Transform hips, chest; readonly Transform[] leg = new Transform[2], shin = new Transform[2]; bool ready; float acc; Vector3 last; public float Reach { get; private set; }
        public static void On(Model s) { if (s.GetComponent<Drape>()) return; var d = s.gameObject.AddComponent<Drape>(); d.suit = s; }
        void Hang(string mat, Transform on, int C, int R, float down, bool round, System.Func<int, Vector3> at)
        {
            var s = new Sheet { C = C, R = R, on = on, down = down, round = round, p = new Vector3[C * R], was = new Vector3[C * R], hung = new Vector3[C], wide = new float[C], v = new Vector3[C * R * 2], n = new Vector3[C * R * 2] }; for (int i = 0; i < C; i++) s.hung[i] = at(i); for (int i = 0; i < C - 1; i++) s.wide[i] = Vector3.Distance(s.hung[i], s.hung[i + 1]);
            s.g = new GameObject(mat); s.g.layer = gameObject.layer; s.g.transform.SetParent(transform, false); s.m = new Mesh(); s.m.MarkDynamic(); var t = new List<int>(); int o = C * R; for (int j = 0; j < R - 1; j++) for (int i = 0; i < C - 1; i++) { int a = j * C + i, b = a + 1, c = a + C, d = c + 1; t.AddRange(new[] { a, c, b, b, c, d, a + o, b + o, c + o, b + o, d + o, c + o }); }
            // the hems close the two sides
            void Hem(int a, int b) { t.AddRange(new[] { a, a + o, b, b, a + o, b + o, a, b, a + o, b, b + o, a + o }); } for (int i = 0; i < C - 1; i++) Hem((R - 1) * C + i, (R - 1) * C + i + 1); for (int j = 0; j < R - 1; j++) { Hem(j * C, j * C + C); Hem(j * C + C - 1, j * C + 2 * C - 1); }
            var col = new Color32[C * R * 2]; for (int i = 0; i < col.Length; i++) { int j = i % o / C; col[i] = new Color32((byte)(i < o ? 170 + 85 * j / (R - 1) : 120), 20, 0, 255); } s.m.vertices = s.v; s.m.colors32 = col; s.m.triangles = t.ToArray(); s.g.AddComponent<MeshFilter>().sharedMesh = s.m; Material mt = Mats.Get(mat); foreach (var r in suit.GetComponentsInChildren<MeshRenderer>(true)) if (r.name == mat) { mt = r.sharedMaterial; break; } s.g.AddComponent<MeshRenderer>().sharedMaterial = mt; sh.Add(s);
        }
        void Setup()
        {
            ready = true; hips = suit.P("hips"); chest = suit.P("chest"); for (int i = 0; i < 2; i++) { leg[i] = suit.P(i == 0 ? "legL" : "legR"); shin[i] = suit.P(i == 0 ? "shinL" : "shinR"); }
            Hang("cloth", hips, 19, 8, .47f, true, i => { float a = (28 + 304f * i / 18) * Mathf.Deg2Rad; return new Vector3(Mathf.Sin(a) * .158f, .045f, Mathf.Cos(a) * .118f - .004f); });
            Hang("wrap", chest, 4, 10, .56f, false, i => new Vector3(-.045f - .035f * i, .345f + .006f * i, .150f - .020f * i));
            foreach (var s in sh) Drop(s); last = transform.position;
        }
        void Drop(Sheet s) { for (int j = 0; j < s.R; j++) for (int i = 0; i < s.C; i++) { var a = s.on.TransformPoint(s.hung[i]); var o = s.round ? s.on.TransformDirection(new Vector3(s.hung[i].x, 0, s.hung[i].z).normalized) : s.on.forward * .3f; s.p[j * s.C + i] = s.was[j * s.C + i] = a + (Vector3.down + o * .25f) * (s.down * j / (s.R - 1)); } }
        static Vector3 Off(Vector3 p, Vector3 a, Vector3 b, float r) { var ab = b - a; float k = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(1e-5f, ab.sqrMagnitude)); var d = p - (a + ab * k); float l = d.magnitude; return l < r && l > 1e-5f ? p + d * ((r - l) / l) : p; }
        void LateUpdate()
        {
            if (!suit || !Game.I) return; if (!ready) Setup(); var at = transform.position; bool doll = gameObject.layer == 30; var cam = Game.I.cam.transform.position; if (!doll && (at - cam).sqrMagnitude > 1600) { last = at; return; }
            if ((at - last).sqrMagnitude > 1.5f) foreach (var s in sh) Drop(s); last = at; bool still = doll || World.Below(at.y) || World.InTent(at.x, at.z); float w = still ? 0 : .5f + Env.Wind * 3.4f + Env.Storm * 9; acc = Mathf.Min(acc + Time.deltaTime, .05f); const float H = 1 / 60f;
            while (acc >= H) { acc -= H; foreach (var s in sh) Step(s, H, w); } foreach (var s in sh) Show(s);
        }
        void Step(Sheet s, float h, float wind)
        {
            float T = Time.time, seg = s.down / (s.R - 1); int C = s.C; var air = new Vector3(Rules.WindX, .10f, Rules.WindZ) * wind;
            for (int j = 1; j < s.R; j++) for (int i = 0; i < C; i++)
            {
                int q = j * C + i; var p = s.p[q]; var v = (p - s.was[q]) * .972f; s.was[q] = p; var l = s.p[j * C + Mathf.Max(0, i - 1)]; var r = s.p[j * C + Mathf.Min(C - 1, i + 1)]; var n = Vector3.Cross(r - l, s.p[q - C] - p); float a = n.magnitude; n = a > 1e-6f ? n / a : Vector3.forward;
                float g = Mathf.PerlinNoise(p.x * 2.1f + T * 2.6f + j * .3f, p.z * 2.1f + i * .23f - T * 1.7f); var rel = air * (.35f + 1.3f * g) - v / h * .55f; var push = n * Vector3.Dot(rel, n) * (s.round ? 1.1f : 2.6f) + rel * .22f; s.p[q] = p + v + (Vector3.down * 9.8f + push * (.4f + .6f * j / (s.R - 1))) * (h * h);
            }
            for (int i = 0; i < C; i++) s.p[i] = s.was[i] = s.on.TransformPoint(s.hung[i]);
            Vector3 c0 = chest.TransformPoint(new Vector3(0, .02f, .01f)), c1 = chest.TransformPoint(new Vector3(0, .30f, .012f)), h0 = hips.TransformPoint(new Vector3(0, -.02f, 0));
            for (int it = 0; it < 4; it++)
            {
                for (int j = 1; j < s.R; j++) for (int i = 0; i < C; i++) { int q = j * C + i; Pull(s, q - C, q, seg, j == 1); if (i > 0) Pull(s, q - 1, q, s.wide[i - 1] * (s.round ? 1 + .55f * j / (s.R - 1) : 1), false); if (j > 1 && it == 0) Bow(s, q - 2 * C, q, seg * 1.55f); }
                for (int j = 1; j < s.R; j++) for (int i = 0; i < C; i++) { int q = j * C + i; var p = s.p[q]; if (s.round) { for (int k = 0; k < 2; k++) { var a = leg[k].position; var b = shin[k].position; p = Off(p, a, b, .112f); p = Off(p, b, b + shin[k].TransformDirection(Vector3.down) * .3f, .095f); } p = Off(p, h0, h0 + Vector3.up * .01f, .125f); } else { p = Off(p, c0, c1, .152f); p = Off(p, h0, c0, .158f); } s.p[q] = p; }
            }
        }
        static void Pull(Sheet s, int a, int b, float len, bool held) { var d = s.p[b] - s.p[a]; float l = d.magnitude; if (l < 1e-6f) return; d *= (l - len) / l; if (held) s.p[b] -= d; else { s.p[a] += d * .5f; s.p[b] -= d * .5f; } }
        static void Bow(Sheet s, int a, int b, float least) { var d = s.p[b] - s.p[a]; float l = d.magnitude; if (l >= least || l < 1e-6f) return; s.p[b] += d * ((least - l) / l * .5f); }
        void Show(Sheet s)
        {
            int C = s.C, o = C * s.R; var t = s.g.transform; for (int j = 0; j < s.R; j++) for (int i = 0; i < C; i++) { int q = j * C + i; var x = s.p[j * C + Mathf.Min(C - 1, i + 1)] - s.p[j * C + Mathf.Max(0, i - 1)]; var y = s.p[Mathf.Min(s.R - 1, j + 1) * C + i] - s.p[Mathf.Max(0, j - 1) * C + i]; var n = Vector3.Cross(y, x).normalized; s.v[q] = t.InverseTransformPoint(s.p[q] + n * .005f); s.v[q + o] = t.InverseTransformPoint(s.p[q] - n * .004f); n = t.InverseTransformDirection(n); s.n[q] = n; s.n[q + o] = -n; }
            s.m.vertices = s.v; s.m.normals = s.n; s.m.RecalculateBounds(); var e = s.p[o - C / 2 - 1]; Reach = s.round ? Reach : Vector3.Distance(e, s.p[C / 2]);
        }
        void OnDestroy() { foreach (var s in sh) Destroy(s.m); }
    }
}
