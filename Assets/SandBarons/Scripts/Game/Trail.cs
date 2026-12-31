using System.Collections.Generic; using UnityEngine;
namespace SandBarons
{
    /// <summary>0.18: the tracks that lead to something buried, and what lies there.</summary>
    public partial class Views
    {
        readonly List<Stamp> old = new List<Stamp>(); int oldSeed = -1; float oldFade; Model buried; int buriedOf = -1; readonly List<GameObject> opened = new List<GameObject>(); static readonly float[] Lean = { 3, 0, 2, 2, 5, 13, 3, 9, 8, 0 };
        public int TrailMarks => old.Count;
        void Old(int kind, float t, float side, float yaw, float wide, float len, float power, float ahead = 0)
        {
            w.TrailAt(t, out float x, out float z); float sn = Mathf.Sin(yaw * Mathf.Deg2Rad), cs = Mathf.Cos(yaw * Mathf.Deg2Rad); x += cs * side + sn * ahead; z += -sn * side + cs * ahead; if (Mathf.Abs(x) > 158 || Mathf.Abs(z) > 158) return; float y = w.f.Height(x, z); if (y - w.f.Rock(x, z) < .05f || w.At(Mathf.FloorToInt(x), Mathf.FloorToInt(z)) != null) return;
            old.Add(new Stamp { kind = (byte)kind, x = x, z = z, y = y, yaw = yaw * Mathf.Deg2Rad, w = wide, l = len, power = power, t = Time.time, life = 1e9f });
        }
        float Way(float t) { w.TrailAt(Mathf.Max(0, t - .004f), out float ax, out float az); w.TrailAt(Mathf.Min(1, t + .004f), out float bx, out float bz); return Mathf.Atan2(bx - ax, bz - az) * Mathf.Rad2Deg; }
        void TrailTick(float dt)
        {
            SinkAlong(dt); int now = w.trOn == 1 ? w.trSeed * 10 + w.trWhat : -1; if (now != oldSeed)
            {
                oldSeed = now; old.Clear(); pressAll[0] = pressAll[1] = true; if (buried) { Destroy(buried.gameObject); buried = null; } if (now < 0) return; oldFade = w.trFade; float l = 0, px = w.trX0, pz = w.trZ0; for (int i = 1; i <= 80; i++) { w.TrailAt(i / 80f, out float x, out float z); l += Mathf.Sqrt((x - px) * (x - px) + (z - pz) * (z - pz)); px = x; pz = z; }
                void Steps(int kind, float stride, float gauge, float wide, float len, float power, float side, float from, float to) { int n = Mathf.FloorToInt((to - from) * l / stride); for (int i = 0; i < n; i++) { float t = from + (i + .5f) * stride / l, h = Hash(w.trSeed + i, kind + 7), s = (i & 1) == 0 ? 1 : -1; float y = Way(t); Old(kind, t, side + s * gauge + (h - .5f) * .05f, y + s * 7 + (h - .5f) * 12, wide * -s, len, power * (.75f + .25f * h)); } }
                float end = 1 - 1.2f / l; switch (w.trKind)
                {
                    case World.TBoots: Steps(Boot, .74f, .095f, .085f, .18f, 1, 0, 0, end); break;
                    case World.TCamels: for (int c = 0; c < 3; c++) { Steps(Pad2, .62f, .20f, .125f, .15f, 1, -.7f + c * .75f, c * .02f, end - c * .012f); } Steps(Boot, .74f, .09f, .085f, .18f, .9f, 1.7f, 0, end); break;
                    case World.TFox: Steps(Paw, .36f, .055f, .055f, .065f, 1, 0, 0, end); break;
                    case World.TDrag: { int n = Mathf.CeilToInt(end * l / .5f); for (int i = 0; i < n; i++) Old(Drag, (i + .5f) * .5f / l, 0, Way((i + .5f) * .5f / l), .34f, .27f, 1); Steps(Boot, .60f, .11f, .085f, .18f, 1, .62f, 0, end); Steps(Boot, .60f, .11f, .085f, .18f, 1, -.62f, .004f, end); break; }
                    default: { int n = Mathf.CeilToInt(end * l / .42f); for (int i = 0; i < n; i++) { float t = (i + .5f) * .42f / l; Old(Drag, t, Mathf.Sin(i * .55f) * .28f, Way(t) + Mathf.Cos(i * .55f) * 20, .46f, .26f, 1); } break; }
                }
                float yaw = Way(.99f); buried = Model.Make("secret" + w.trWhat, transform); buriedOf = w.trWhat; buried.transform.SetPositionAndRotation(new Vector3(w.trX, w.trY, w.trZ), Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(Lean[w.trWhat] * .5f, 0, Lean[w.trWhat]));
            }
            if (now < 0) return; if (Mathf.Abs(w.trFade - oldFade) > .06f) { oldFade = w.trFade; pressAll[0] = pressAll[1] = true; }
        }
        float sinkT; /// <summary>Whoever digs below it lets it sink along.</summary>
        void SinkAlong(float dt) { sinkT -= dt; if (sinkT > 0) return; sinkT = .1f; void One(Transform t, float top) { var p = t.position; float h = 0; for (int i = 0; i < 4; i++) h = Mathf.Max(h - (i == 0 ? 1e4f : 0), w.f.Height(p.x + (i < 2 ? i * 1.2f - .6f : 0), p.z + (i > 1 ? i * 1.2f - 3 : 0))); float y = Mathf.Min(top, h + .02f); if (y < p.y - .005f) t.position = new Vector3(p.x, Mathf.Max(y, p.y - .12f), p.z); } if (buried) One(buried.transform, w.trY); foreach (var g in opened) if (g) One(g.transform, g.transform.position.y); }
        /// <summary>What was opened stays where it is.</summary>
        public void SecretOpened() { if (!buried) return; opened.Add(buried.gameObject); buried = null; if (opened.Count > 6) { Destroy(opened[0]); opened.RemoveAt(0); } }
        void EndTrail() { old.Clear(); oldSeed = -1; if (buried) Destroy(buried.gameObject); buried = null; foreach (var g in opened) if (g) Destroy(g); opened.Clear(); }
    }
}
