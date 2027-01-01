using System.Collections.Generic; using UnityEngine; using UnityEngine.Rendering;
namespace SandBarons
{
    /// <summary>0.19: what makes the caves, the tombs and the ship look old: sand that came in, light from above, dust in the air, painted walls.</summary>
    public partial class Views
    {
        readonly List<(Vector3 at, float low)> leaks = new List<(Vector3, float)>(); ParticleSystem motes; Material shaftM; Texture2D shaftT; GameObject shaft; float moteT;
        /// <summary>One heap after the other, soft at the rim, all in one skin.</summary>
        void Heaps(List<(Vector3 p, float r, float h, float along, float ang)> l, Transform on)
        {
            var v = new List<Vector3>(); var t = new List<int>(); var c = new List<Color32>(); const int A = 22, B = 7; foreach (var q in l)
            {
                int o = v.Count; float s = q.p.x * 1.7f + q.p.z * .9f, ca = Mathf.Cos(q.ang), sa = Mathf.Sin(q.ang); v.Add(q.p + Vector3.up * q.h); c.Add(new Color32(255, 0, 0, 255)); for (int j = 1; j <= B; j++) for (int i = 0; i < A; i++) { float u = j / (float)B, a = i * Mathf.PI * 2 / A, rr = q.r * u * (.82f + .42f * Mathf.PerlinNoise(s + Mathf.Cos(a) * 1.3f + 5, s + Mathf.Sin(a) * 1.3f + 5)), x = Mathf.Cos(a) * rr * q.along, z = Mathf.Sin(a) * rr, h = q.h * Mathf.Pow(Mathf.Max(0, Mathf.Cos(u * Mathf.PI * .5f)), 1.35f) * (.85f + .3f * Mathf.PerlinNoise(s + x * 2.2f + 9, z * 2.2f + 9)) - (j == B ? .03f : 0); v.Add(q.p + new Vector3(x * ca - z * sa, h, x * sa + z * ca)); c.Add(new Color32((byte)(255 * Mathf.Lerp(1, .62f, u * u * u)), 0, 0, 255)); }
                for (int i = 0; i < A; i++) { int b = (i + 1) % A; t.Add(o); t.Add(o + 1 + b); t.Add(o + 1 + i); for (int j = 0; j < B - 1; j++) { int e = o + 1 + j * A; t.Add(e + i); t.Add(e + b); t.Add(e + A + i); t.Add(e + b); t.Add(e + A + b); t.Add(e + A + i); } }
            }
            if (v.Count == 0) return; var at0 = l[0].p; for (int i = 0; i < v.Count; i++) v[i] -= at0; var m = new Mesh { indexFormat = IndexFormat.UInt32, name = "drift" }; m.SetVertices(v); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); var g = new GameObject("drift"); g.transform.SetParent(on, false); g.transform.position = at0; g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterial = Mats.Get("sand");
        }
        /// <summary>A strip of the painted procession along a wall, from a to b, h high.</summary>
        static void Fresco(Vector3 a, Vector3 b, float h, Vector3 n, Transform on, int seed)
        {
            float len = (b - a).magnitude; if (len < .5f || h < .5f) return; float u = len / (h * 8), u0 = seed * .37f % 1; var m = new Mesh { name = "fresco" }; bool flip = Vector3.Dot(Vector3.Cross(Vector3.up, b - a), n) < 0; if (flip) { var q = a; a = b; b = q; } m.SetVertices(new List<Vector3> { a, a + Vector3.up * h, b + Vector3.up * h, b }); m.SetNormals(new List<Vector3> { n, n, n, n }); m.SetUVs(0, new List<Vector2> { new Vector2(u0, 0), new Vector2(u0, 1), new Vector2(u0 + u, 1), new Vector2(u0 + u, 0) }); byte k = (byte)(seed * 23 % 200); var c = new Color32(255, k, 0, 255); m.SetColors(new List<Color32> { c, c, c, c }); m.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0); m.RecalculateBounds();
            var g = new GameObject("fresco"); g.transform.SetParent(on, false); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Mats.Get("fresco"); r.shadowCastingMode = ShadowCastingMode.Off;
        }
        /// <summary>Sand, bones, jars and light for the place he has just climbed into. Only for the eye: nothing here stops anybody.</summary>
        void Dress(Cave c)
        {
            leaks.Clear(); var go = caveGo.transform; var r = new System.Random(c.id * 97 + w.f.Seed); float R(float a, float b) => a + (b - a) * (float)r.NextDouble(); var l = new List<(Vector3, float, float, float, float)>(); void Put(string n, Vector3 p, float k, float lie = 0) { var m = Model.Make(n, go); m.transform.SetPositionAndRotation(p, Quaternion.Euler(lie, r.Next(360), 0)); m.transform.localScale = Vector3.one * k; }
            Vector3 P(float s, float a, float y) { c.At(s, a, out float x, out float z); return new Vector3(x, Cave.Depth + y, z); }
            if (c.tomb)
            {
                float dir = Mathf.Atan2((P(1, 0, 0) - P(0, 0, 0)).z, (P(1, 0, 0) - P(0, 0, 0)).x); for (int k = 0; k < Cave.Halls.Length; k++) { var q = Cave.Halls[k]; foreach (int side in new[] { -1, 1 }) for (float s = q.a + .4f; s < q.b - .3f; s += R(.7f, 2.4f)) { float wd = R(.35f, q.w > 3 ? 1.1f : .6f); l.Add((P(s, side * (q.w - .05f), 0), wd, wd * R(.22f, .42f), R(1.1f, 2.1f), dir)); } if (q.w > 3) { foreach (int e in new[] { -1, 1 }) foreach (int side in new[] { -1, 1 }) { float s = e < 0 ? q.a + .3f : q.b - .3f; l.Add((P(s, side * (q.w - .25f), 0), R(1.0f, 1.7f), R(.45f, .85f), 1.1f, dir)); } for (int i = 0; i < (k == 0 ? 3 : 5); i++) { float s = R(q.a + .7f, q.b - .7f); int side = r.Next(2) * 2 - 1; Put("jar", P(s, side * (q.w - R(.35f, .7f)), i % 3 == 2 ? .10f : 0), R(.8f, 1.5f), i % 3 == 2 ? 82 : 0); } } }
                leaks.Add((P(-19.4f, 2.2f, 4.0f), Cave.Depth)); leaks.Add((P(2.6f, -3.6f, 5.0f), Cave.Depth)); leaks.Add((P(18.4f, 3.4f, 5.4f), Cave.Depth)); foreach (var q in leaks) l.Add((new Vector3(q.at.x, Cave.Depth, q.at.z), 1.25f, .62f, 1, 0));
            }
            else if (c.pyr) { PyrDress(c, l, Put, P, r); Heaps(l, go); return; }
            else if (c.hull)
            {
                int N = Cave.Plan[0].Length, M = Cave.Plan.Length; bool Open(int i, int j) => Cave.Spot(i, j) != '#'; for (int i = 0; i < N; i++) for (int j = 0; j < M; j++) { if (!Open(i, j)) continue; float s = Cave.PlanS + i + .5f, a = 3.5f - j; bool e = !Open(i - 1, j) || !Open(i + 1, j), f = !Open(i, j - 1) || !Open(i, j + 1); if (!e && !f) continue; if (r.NextDouble() < (e && f ? .75 : .22)) { float ds = !Open(i + 1, j) ? .4f : !Open(i - 1, j) ? -.4f : 0, da = !Open(i, j - 1) ? .4f : !Open(i, j + 1) ? -.4f : 0; float k = e && f ? R(.8f, 1.4f) : R(.4f, .8f); l.Add((P(s + ds, a + da, 0), k, k * R(.30f, .48f), 1.2f, R(0, 6))); } }
                foreach (var (s, a, h) in new[] { (-1.6f, -2.9f, 4.55f), (6.6f, 2.9f, 4.55f), (-15.5f, 3.1f, 3.5f), (16.2f, -3.0f, 2.55f) }) { leaks.Add((P(s, a, h), Cave.Depth)); l.Add((P(s, a, 0), 1.35f, .72f, 1, 0)); }
            }
            else
            {
                for (int k = 0, n = 0; n < 900 && k < (c.lake ? 26 : 16); n++) { float x = c.ox + R(-1, 1) * Cave.Half, z = c.z + R(-1, 1) * Cave.Half, d = c.Wall(x, z); if (d < .25f || d > 1.3f || c.lake && c.Floor(x, z) < Cave.Water + .1f || new Vector2(x - c.SX, z - c.SZ).magnitude < 1.4f) continue; k++; float q = R(.5f, 1.2f); l.Add((new Vector3(x, c.Floor(x, z) - .05f, z), q, q * R(.2f, .36f), 1.3f, R(0, 6))); if (k % 4 == 0) Put("stone" + (1 + r.Next(4)), new Vector3(x, c.Floor(x, z), z), R(.3f, .8f)); }
                for (int k = 0, n = 0; n < 400 && k < 3; n++) { float x = c.ox + R(-1, 1) * Cave.Half, z = c.z + R(-1, 1) * Cave.Half; if (c.Wall(x, z) < .9f || c.lake && c.Floor(x, z) < Cave.Water + .1f || new Vector2(x - c.SX, z - c.SZ).magnitude < 3) continue; k++; leaks.Add((new Vector3(x, c.Roof(x, z) - .05f, z), c.Floor(x, z))); l.Add((new Vector3(x, c.Floor(x, z) - .04f, z), 1.0f, .42f, 1, 0)); }
            }
            Heaps(l, go); Shaft(go, Ladder + (c.tomb || c.hull ? Vector3.zero : Vector3.up * .02f), c.tomb ? 4.1f : c.hull ? 4.5f : Mathf.Min(5, c.Roof(c.SX, c.SZ) - Ladder.y));
        }
        /// <summary>Daylight that falls in where the ladder goes up.</summary>
        void Shaft(Transform on, Vector3 at, float h)
        {
            if (!shaftM) { shaftT = new Texture2D(64, 64, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp }; for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) { float u = x / 31.5f - 1, v = y / 63f; float a = Mathf.Pow(Mathf.Clamp01(1 - Mathf.Abs(u)), 1.6f) * Mathf.SmoothStep(0, 1, v * 2.2f) * Mathf.Lerp(.55f, 1, v) * (.72f + .28f * Mathf.PerlinNoise(u * 5 + 9, 3)); shaftT.SetPixel(x, y, new Color(1, 1, 1, a)); } shaftT.Apply(); shaftM = new Material(Resources.Load<Shader>("Shaders/Dust")) { mainTexture = shaftT }; shaftM.SetFloat("_Soft", .5f); }
            var v3 = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); for (int k = 0; k < 5; k++) { var d = Quaternion.Euler(0, k * 36, 0) * Vector3.right; int o = v3.Count; v3.Add(-d * 1.15f); v3.Add(d * 1.15f); v3.Add(d * .55f + Vector3.up * h); v3.Add(-d * .55f + Vector3.up * h); uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(0, 1)); t.AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 }); }
            var m = new Mesh { name = "shaft" }; m.SetVertices(v3); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds(); shaft = new GameObject("shaft"); shaft.transform.SetParent(on, false); shaft.transform.position = at; shaft.AddComponent<MeshFilter>().sharedMesh = m; var r = shaft.AddComponent<MeshRenderer>(); r.sharedMaterial = shaftM; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; shaftDay = -1;
        }
        float shaftDay = -1;
        /// <summary>Dust that hangs in the light, sand that trickles from the roof.</summary>
        void Air2(Vector3 cam, float dt, Cave c)
        {
            Sway(); if (shaft && Mathf.Abs(shaftDay - Env.DayK) > .02f) { shaftDay = Env.DayK; SkyHole(); var m = shaft.GetComponent<MeshFilter>().sharedMesh; var col = new Color[m.vertexCount]; var k = Color.Lerp(new Color(.32f, .42f, .70f, .035f), new Color(1, .86f, .62f, .115f), Env.DayK); for (int i = 0; i < col.Length; i++) col[i] = k; m.colors = col; }
            foreach (var q in leaks) if ((q.at - cam).sqrMagnitude < 200) { if (Random.value < dt * 26) Trickle(q.at, q.at.y - q.low); if (Random.value < dt * 1.6f) dust.Puff(new Vector3(q.at.x, q.low + .5f, q.at.z), .30f, 1, .10f); }
            if (PostFx.quality == 0) return; if (!motes) { motes = Dust.Extra(transform, "motes", 420); } moteT += dt * (c.lake ? 34 : 46); while (moteT > 1) { moteT--; var p = cam + Random.insideUnitSphere * 6; float near = 9; Color lit = new Color(.10f, .085f, .07f); for (int i = 0; i < caveL.Count && i < 4; i++) if (caveL[i].enabled) { float d = Vector3.Distance(p, caveL[i].transform.position); if (d < near) { near = d; lit = caveL[i].color * Mathf.Clamp01(1.15f - d / caveL[i].range) * .8f; } } lit.a = .75f; motes.Emit(new ParticleSystem.EmitParams { position = p, velocity = new Vector3(Random.Range(-.05f, .05f), Random.Range(-.05f, .02f), Random.Range(-.05f, .05f)), startSize = Random.Range(.008f, .022f), startLifetime = Random.Range(4f, 8f), startColor = lit }, 1); }
        }
        void Trickle(Vector3 p, float h) { float t = Mathf.Sqrt(2 * Mathf.Max(.3f, h) / 9.8f); motes2 = motes2 ? motes2 : Dust.Extra(transform, "trickle", 900); for (int i = 0; i < 5; i++) { var r = Random.insideUnitSphere * .05f; float b = Random.Range(.30f, .55f); motes2.Emit(new ParticleSystem.EmitParams { position = p + new Vector3(r.x, -Random.value * .2f, r.z), velocity = new Vector3(r.x * .8f, -.2f, r.z * .8f), startSize = Random.Range(.012f, .030f), startLifetime = t, startColor = new Color(b * 1.1f, b * .78f, b * .50f, 1) }, 1); } }
        ParticleSystem motes2;
    }
    public partial class Dust
    {
        /// <summary>One more kind of fine grains, small and sharp.</summary>
        public static ParticleSystem Extra(Transform on, string n, int max) { var p = Make(on, n, n == "trickle" ? 1 : 0, max); var s = p.sizeOverLifetime; s.enabled = false; var dot = new Texture2D(16, 16, TextureFormat.RGBA32, true); for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++) { float a = x / 7.5f - 1, b = y / 7.5f - 1; dot.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01((1 - Mathf.Sqrt(a * a + b * b)) * 2.2f))); } dot.Apply(); var m = new Material(Resources.Load<Shader>("Shaders/Dust")) { mainTexture = dot }; m.SetFloat("_Soft", .02f); p.GetComponent<ParticleSystemRenderer>().sharedMaterial = m; return p; }
    }
}
