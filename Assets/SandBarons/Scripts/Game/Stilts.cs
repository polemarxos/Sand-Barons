using System.Collections.Generic; using UnityEngine;
namespace SandBarons
{
    /// <summary>The legs of machines and belts that stand higher than the sand, because something buried carries them.</summary>
    public partial class Views
    {
        class Stand { public GameObject g; public float sign; public readonly List<Vector3> at = new List<Vector3>(); public float top, wait; } readonly Dictionary<int, Stand> stands = new Dictionary<int, Stand>(); readonly List<int> legless = new List<int>();
        float Foot(float x, float z) => Mathf.Max(w.f.Height(x, z), w.Bear(x, z));
        void KillStand(Stand l) { if (!l.g) return; var f = l.g.GetComponent<MeshFilter>(); if (f.sharedMesh) Destroy(f.sharedMesh); Destroy(l.g); }
        void EndStands() { foreach (var l in stands.Values) KillStand(l); stands.Clear(); }
        void Stilts()
        {
            legless.Clear(); foreach (var k in stands.Keys) if (!w.byId.TryGetValue(k, out var o) || o.hold <= World.NoHold) legless.Add(k); foreach (int k in legless) { KillStand(stands[k]); stands.Remove(k); }
            foreach (var v in b.Values)
            {
                var o = v.b; if (o.hold <= World.NoHold) continue; if (!stands.TryGetValue(o.id, out var l)) stands[o.id] = l = new Stand(); if (Time.time < l.wait) continue; l.wait = Time.time + .9f + (o.id & 7) * .05f;
                bool belt = o.kind == BKind.Belt; float top = belt ? v.shape.y + v.shape.H(.5f) + .10f : o.y - .02f; l.at.Clear(); float gap = 0, sign = top * 3 + o.rot + o.CX * 5 + o.CZ * 11;
                void P(float x, float z) { float y = Foot(x, z); l.at.Add(new Vector3(x, y, z)); gap = Mathf.Max(gap, top - y); sign += y * (1 + l.at.Count * .3f); }
                if (belt) { if ((o.x + o.z & 1) == 0) { float sx = World.DZ(o.rot) * .37f, sz = World.DX(o.rot) * .37f; P(o.CX + sx, o.CZ + sz); P(o.CX - sx, o.CZ - sz); } }
                else { int nx = Mathf.Max(1, Mathf.RoundToInt(o.W / 2.6f)), nz = Mathf.Max(1, Mathf.RoundToInt(o.D / 2.6f)); float ex = o.W * .5f - .16f, ez = o.D * .5f - .16f; for (int j = 0; j <= nz; j++) for (int i = 0; i <= nx; i++) P(o.CX + Mathf.Lerp(-ex, ex, i / (float)nx), o.CZ + Mathf.Lerp(-ez, ez, j / (float)nz)); }
                l.top = top; bool want = gap > (belt ? .42f : .12f); if (l.g && l.g.activeSelf != want) l.g.SetActive(want); if (!want) { l.at.Clear(); l.sign = -1e9f; continue; } if (Mathf.Abs(sign - l.sign) < .08f) continue; l.sign = sign;
                if (!l.g) { l.g = new GameObject("legs"); l.g.transform.SetParent(transform, false); l.g.AddComponent<MeshFilter>(); l.g.AddComponent<MeshRenderer>().sharedMaterial = Mats.Get("dark"); }
                var q = new Bits(); void Brace(Vector3 a, Vector3 c)
                {
                    a.y = Mathf.Max(a.y, c.y) + .15f; c.y = a.y; var s = Vector3.Cross(Vector3.up, c - a).normalized; for (float y = top - .2f; y - a.y > .7f; y -= 1.7f) { float d = Mathf.Max(a.y, y - 1.6f); q.Bar(new Vector3(a.x, y, a.z), new Vector3(c.x, d, c.z), s, .05f, .05f); q.Bar(new Vector3(c.x, y, c.z) + s * .05f, new Vector3(a.x, d, a.z) + s * .05f, s, .05f, .05f); }
                }
                if (belt) { var f = new Vector3(World.DX(o.rot), 0, World.DZ(o.rot)); foreach (var p in l.at) if (top - p.y > .3f) q.Bar(new Vector3(p.x, top, p.z), p - Vector3.up * .25f, f, .08f, .08f); Brace(l.at[0], l.at[1]); var m = (l.at[0] + l.at[1]) * .5f; q.Bar(new Vector3(l.at[0].x, top, l.at[0].z), new Vector3(l.at[1].x, top, l.at[1].z), f, .08f, .08f); l.at.Clear(); }   // you walk through below a belt
                else
                {
                    int nx = Mathf.Max(1, Mathf.RoundToInt(o.W / 2.6f)), nz = Mathf.Max(1, Mathf.RoundToInt(o.D / 2.6f)); foreach (var p in l.at) if (top - p.y > .1f) q.Bar(new Vector3(p.x, top, p.z), p - Vector3.up * .25f, Vector3.right, .16f, .16f);
                    for (int j = 0; j <= nz; j++) for (int i = 0; i <= nx; i++) { int k = j * (nx + 1) + i; if (i < nx && (j == 0 || j == nz)) Brace(l.at[k], l.at[k + 1]); if (j < nz && (i == 0 || i == nx)) Brace(l.at[k], l.at[k + nx + 1]); }
                    q.Bar(new Vector3(o.CX, top, o.z), new Vector3(o.CX, top, o.z + o.D), Vector3.right, o.W, .12f);   // the deck it stands on
                }
                var mf = l.g.GetComponent<MeshFilter>(); if (mf.sharedMesh) Destroy(mf.sharedMesh); mf.sharedMesh = q.Make();
            }
        }
        void LegsNear(float x, float z, float r, Near n) { foreach (var l in stands.Values) if (l.g && l.g.activeSelf) foreach (var p in l.at) if (Mathf.Abs(p.x - x) < r && Mathf.Abs(p.z - z) < r) n.rounds.Add(new Near.Round { x = p.x, z = p.z, r = .11f, lo = p.y - .3f, hi = l.top }); }
    }
}
