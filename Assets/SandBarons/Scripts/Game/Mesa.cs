using System.Collections.Generic; using UnityEngine; using UnityEngine.Rendering;
namespace SandBarons
{
    /// <summary>0.18: table mountains on the horizon: a slope of broken rock, walls with ledges, a flat top.</summary>
    public static class Mesa
    {
        static Material mat; public static void Air(float storm, float day) { if (!mat) return; mat.SetColor("_HazeCol", new Color(0, 0, 0, Mathf.Clamp01(storm * 1.6f))); mat.SetFloat("_HazeK", Mathf.Lerp(1.35f, 1, day)); }
        public static void Raise(Transform on, int seed)
        {
            if (!mat) { mat = new Material(Resources.Load<Shader>("Shaders/Cliff")); mat.SetTexture("_Rock", Mats.Tex("cliff_diff")); } var r = new System.Random(seed * 31 + 7); float R(float a, float b) => a + (b - a) * (float)r.NextDouble();
            // a few groups, with open desert between them
            float at = R(0, 6.28f); for (int g = 0; g < 5; g++) { float a = at + g * 1.2566f + R(-.25f, .25f), d = R(620, 900); int n = 2 + r.Next(3); for (int k = 0; k < n; k++) { float A = a + (k - (n - 1) * .5f) * R(.15f, .24f), D = d + R(-90, 260); bool spire = r.NextDouble() < .28; One(on, new Vector3(Mathf.Cos(A) * D, -6, Mathf.Sin(A) * D), spire ? R(16, 30) : R(60, 150), spire ? R(75, 120) : R(60, 125), r.Next(1000), spire); } }
        }
        static void One(Transform on, Vector3 at, float rad, float high, int seed, bool spire)
        {
            const int N = 72; var prof = new List<(float r, float y)>(); float talus = spire ? 2.6f : 1f + 55 / rad; prof.Add((talus * 1.05f, -.05f)); for (int i = 0; i <= 4; i++) { float t = i / 4f; prof.Add((Mathf.Lerp(talus, 1.06f, 1 - (1 - t) * (1 - t) * .55f - (1 - t) * .45f), .36f * t)); }
            int L = 9; for (int i = 0; i < L; i++) { float t = i / (L - 1f); float ledge = 1.02f - .10f * t - (i % 3 == 2 ? .035f : 0); prof.Add((ledge, .36f + .60f * t)); if (i % 3 == 2) prof.Add((ledge - .045f, .365f + .60f * t)); } prof.Add((.84f, .985f)); prof.Add((.55f, 1f)); prof.Add((0, 1.0f));
            var v = new List<Vector3>(); var c = new List<Color32>(); var tr = new List<int>(); int M = prof.Count; float Nz(float x, float y, int s) => Field.Noise(x, y, seed + s) - .5f;
            for (int j = 0; j < M; j++) for (int i = 0; i <= N; i++)
            {
                float a = i % N * Mathf.PI * 2 / N, cx = Mathf.Cos(a), cz = Mathf.Sin(a), t = prof[j].y; float big = 1 + .75f * Nz(cx * 1.3f + 7, cz * 1.3f + 7, 0) + .35f * Nz(cx * 3.1f + 9, cz * 3.1f + 9, 1), rib = Mathf.Abs(Nz(cx * 9 + 20, cz * 9 + 20, 2)) * 2; float cut = t > .34f ? .16f * rib : .05f * rib * t; float q = prof[j].r * big - cut + .03f * Nz(cx * 14 + 30, cz * 14 + t * 9 + 30, 3);
                if (prof[j].r == 0) q = 0; float y = t * high * (1 + (t > .3f ? .10f * Nz(cx * 1.1f + 40, cz * 1.1f + 40, 4) : 0)) + (t < .37f && t > 0 ? high * .10f * Nz(cx * 5 + 50, cz * 5 + 50, 5) : 0); v.Add(new Vector3(at.x + cx * q * rad, at.y + y, at.z + cz * q * rad)); c.Add(new Color32((byte)(255 * Mathf.Clamp(1.08f - .5f * rib * (t > .34f ? 1 : .3f), .55f, 1)), 0, 0, 255));
            }
            for (int j = 0; j < M - 1; j++) for (int i = 0; i < N; i++) { int a = j * (N + 1) + i, b = a + N + 1; tr.Add(a); tr.Add(b); tr.Add(a + 1); tr.Add(a + 1); tr.Add(b); tr.Add(b + 1); }
            var m = new Mesh { name = "mesa" }; m.SetVertices(v); m.SetColors(c); m.SetTriangles(tr, 0); m.RecalculateNormals(); var nn = m.normals; for (int j = 0; j < M; j++) { int a = j * (N + 1), b = a + N; nn[a] = nn[b] = (nn[a] + nn[b]).normalized; } m.normals = nn; m.RecalculateBounds();
            var g = new GameObject("mesa") { layer = 8 }; g.transform.SetParent(on, false); g.AddComponent<MeshFilter>().sharedMesh = m; var mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
        }
    }
    /// <summary>Stones, dry grass and thorn bushes that lie on the sand round the player. Where somebody digs they are gone.</summary>
    public partial class Views
    {
        struct Bit { public float x, z, y0, yaw, tilt, size; public int kind; } const int BitN = 30; const float BitCell = 2.6f; readonly Dictionary<int, Bit[]> bits = new Dictionary<int, Bit[]>(); Sort[] litter; float litterT; public int Littered;
        Bit[] BitsOf(int cx, int cz)
        {
            int key = (cx + 500) * 1000 + cz + 500; if (bits.TryGetValue(key, out var l)) return l; if (bits.Count > 9000) bits.Clear(); var q = new List<Bit>(); float X = cx * BitCell, Z = cz * BitCell; float H(int s) => Hash(key, s); float near = Mathf.Sqrt(X * X + Z * Z);
            float wild = Mathf.PerlinNoise(X / 21 + 60, Z / 21 + 30), much = Mathf.Clamp01((wild - .42f) * 3.4f) * Mathf.Clamp01((near - 7) / 14); int n = H(1) < much * .75f ? 1 + (int)(H(2) * 3.6f * much) : H(1) > .985f ? 1 : 0;
            for (int i = 0; i < n; i++) { float x = X + (H(10 + i) - .5f) * BitCell, z = Z + (H(20 + i) - .5f) * BitCell; if (Mathf.Abs(x) > 158 || Mathf.Abs(z) > 158 || new Vector2(x - World.TentX, z - World.TentZ).sqrMagnitude < 50 || !Room(x, z, 1.6f)) continue; Field.Ground(x, z, w.f.Seed, out float s, out _, w.f.Gen); float k = H(30 + i), sz = H(40 + i); int kind = k < .80f ? (int)(H(50 + i) * 4) : k < .93f ? 4 : 5; q.Add(new Bit { x = x, z = z, y0 = s, yaw = H(60 + i) * 360, tilt = H(70 + i) * 24 - 12, kind = kind, size = kind < 4 ? .07f + .75f * Mathf.Pow(sz, 5) + .10f * sz : .7f + .6f * sz }); }
            return bits[key] = q.ToArray();
        }
        void Stones(Vector3 cam, float dt)
        {
            if (litter == null) litter = new[] { Kind("stone1", true, "boulder"), Kind("stone2", true, "boulder"), Kind("stone3", true, "boulder"), Kind("stone4", true, "boulder"), Kind("drytuft", false, "drygrass"), Kind("dryshrub", true, "drywood") };
            litterT -= dt; if (litterT < 0 && !World.Below(cam.y))
            {
                litterT = .4f; foreach (var s in litter) s.at.Clear(); int r = PostFx.quality == 0 ? 12 : PostFx.quality > 2 ? BitN : 22, cx = Mathf.RoundToInt(cam.x / BitCell), cz = Mathf.RoundToInt(cam.z / BitCell); Littered = 0;
                for (int j = -r; j <= r; j++) for (int i = -r; i <= r; i++) { if (i * i + j * j > r * r) continue; foreach (var o in BitsOf(cx + i, cz + j)) { if (o.size < .16f && i * i + j * j > r * r * .3f) continue; float h = w.f.Height(o.x, o.z), up = h - o.y0; if (up < -.12f || up > o.size * .7f || w.At(Mathf.FloorToInt(o.x), Mathf.FloorToInt(o.z)) != null) continue; float e = 1 - Mathf.Clamp01((Mathf.Sqrt(i * i + j * j) - r + 4) / 4); litter[o.kind].at.Add(Matrix4x4.TRS(new Vector3(o.x, Mathf.Min(h, o.y0 + .05f) - (o.kind < 4 ? o.size * .12f : .02f), o.z), Quaternion.Euler(o.kind < 4 ? o.tilt : 0, o.yaw, 0), Vector3.one * (o.size * Mathf.Max(e, .05f)))); Littered++; } }
            }
            if (World.Below(cam.y)) return; foreach (var s in litter) for (int k = 0; k < s.at.Count; k += 1023) { int n = Mathf.Min(1023, s.at.Count - k); s.at.CopyTo(k, buf, 0, n); foreach (var p in s.parts) if (p.m) Graphics.DrawMeshInstanced(p.m, 0, p.mat, buf, n, null, s.shade ? ShadowCastingMode.On : ShadowCastingMode.Off, true); }
        }
    }
}
