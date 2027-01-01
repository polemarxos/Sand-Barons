using System.Collections.Generic; using UnityEngine; using UnityEngine.Rendering;
namespace SandBarons
{
    /// <summary>Real holes in the ground where the caves begin, and the ropes that hang in them.</summary>
    public partial class Views
    {
        readonly Vector4[] holeAt = new Vector4[12], holeY = new Vector4[12]; float holeT; Transform rope;
        void Mouths(float dt)
        {
            holeT -= dt; if (holeT > 0) return; holeT = .2f; int n = 0; foreach (var c in w.caves) { if (c.pyr || n >= 12 || !w.Open(c)) continue; holeAt[n] = new Vector4(c.x, c.z, c.hull ? 1.75f : c.tomb ? 1.62f : 1.74f, c.tomb ? 1 : 0); holeY[n] = new Vector4(c.y + (c.tomb ? .95f : .6f), c.tomb || c.hull ? 0 : c.y, Mathf.Sin(c.yaw * Mathf.Deg2Rad), Mathf.Cos(c.yaw * Mathf.Deg2Rad)); n++; }
            Shader.SetGlobalVectorArray("_Holes", holeAt); Shader.SetGlobalVectorArray("_HoleY", holeY); Shader.SetGlobalFloat("_HoleN", n);
        }
        /// <summary>The rope down from the roof, "high" above the floor, with its loose end on the ground.</summary>
        void Rope(Transform on, Quaternion rot, float high)
        {
            var r = Model.Make("caverope", on); rope = r.transform; rope.SetPositionAndRotation(Ladder + Vector3.up * high, rot); var e = Model.Make("ropeend", on); e.transform.SetPositionAndRotation(Ladder, rot);
        }
        void Sway() { if (!rope) return; float t = Time.time; rope.rotation = Quaternion.Euler(Mathf.Sin(t * .9f) * .35f, rope.eulerAngles.y, Mathf.Sin(t * .73f + 1) * .3f); }
        /// <summary>The shaft in the roof of a cave. The roof itself is cut open by its shader (_Vent), this begins where it is cut.</summary>
        void Chimney(Cave c, float high, int s0)
        {
            const int A = 44; var v = new List<Vector3>(); var t = new List<int>(); var col = new List<Color32>(); float top = Ladder.y + high + 2.1f; var R = new[] { 2.7f, 1.56f, 1.44f, 1.34f, 1.42f, 1.24f, 1.20f, 1.32f, 1.16f, 1.10f }; int B = R.Length;
            for (int j = 0; j < B; j++) for (int i = 0; i <= A; i++)
            {
                float a = (i % A) * Mathf.PI * 2 / A, n = (Field.Noise(Mathf.Cos(a) * 2.1f + 7, Mathf.Sin(a) * 2.1f + 7, s0 + 31) - .5f) * .5f + (Field.Noise(Mathf.Cos(a) * 5 + 7, Mathf.Sin(a) * 5 + j * .7f, s0 + 33) - .5f) * .22f, r = R[j] + n * Mathf.Min(1, Mathf.Max(0, j - 1) * .6f), x = c.SX + Mathf.Cos(a) * r, z = c.SZ + Mathf.Sin(a) * r, u = Mathf.Max(0, j - 1) / (B - 2f);
                float rough = (Field.Noise(x * 1.9f, z * 1.9f, s0 + 1) - .5f) * .30f + (Field.Noise(x * 4.3f, z * 4.3f, s0 + 3) - .5f) * .13f, y = c.Roof(x, z) + rough * 1.6f + (j == 0 ? .10f : .02f); if (j > 1) { float y0 = c.Roof(c.SX + Mathf.Cos(a) * 1.5f, c.SZ + Mathf.Sin(a) * 1.5f); y = Mathf.Lerp(y0, top, Mathf.Pow(u, .9f)) + n * .3f * (1 - u); }
                v.Add(new Vector3(x, y, z)); col.Add(new Color32((byte)(255 * Mathf.Lerp(.55f, 1, u)), 255, 0, 255));
            }
            for (int j = 0; j < B - 1; j++) for (int i = 0; i < A; i++) { int a = j * (A + 1) + i, e = a + A + 1; t.Add(a); t.Add(a + 1); t.Add(e); t.Add(a + 1); t.Add(e + 1); t.Add(e); }
            void Show(string n, string mat, List<Vector3> p, List<int> q, List<Color32> k) { var m = new Mesh { name = n }; m.SetVertices(p); m.SetTriangles(q, 0); m.SetColors(k); m.RecalculateNormals(); m.RecalculateBounds(); var g = new GameObject(n); g.transform.SetParent(caveGo.transform, false); g.AddComponent<OwnMesh>(); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Mats.Get(mat); r.shadowCastingMode = ShadowCastingMode.Off; }
            Show("chimney", "cave", v, t, col); var d = new List<Vector3> { new Vector3(c.SX, top - .05f, c.SZ) }; var dt = new List<int>(); var dc = new List<Color32> { new Color32(255, 0, 0, 255) }; for (int i = 0; i <= A; i++) { float a = i * Mathf.PI * 2 / A; d.Add(d[0] + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 1.7f); dc.Add(dc[0]); if (i > 0) { dt.Add(0); dt.Add(i); dt.Add(i + 1); } } Show("sky", "skylight", d, dt, dc); SkyHole();
            Shader.SetGlobalVector("_Vent", new Vector4(c.SX, c.SZ, 1.5f, Ladder.y + 1.5f));
        }
        static Material skyM;
        /// <summary>Daylight, or the night sky, at the top of the shaft.</summary>
        static void SkyHole() { if (!skyM) skyM = Mats.Get("skylight"); var c = Color.Lerp(new Color(.10f, .14f, .26f), new Color(.80f, .90f, 1f), Env.DayK); skyM.SetColor("_Emit", new Color(c.r, c.g, c.b, Mathf.Lerp(.25f, 2.6f, Env.DayK))); }
    }
}
