using System.Collections.Generic; using UnityEngine; using UnityEngine.Rendering;
namespace SandBarons
{
    /// <summary>What is solid in the picture, sand that runs down by itself, tracks in the sand.</summary>
    public partial class Views
    {
        public void Around(float x, float z, float r, Near n)
        {
            foreach (var g in scenery) { if (!g) continue; var p = g.transform.position; if (Mathf.Abs(p.x - x) > r + 9 || Mathf.Abs(p.z - z) > r + 9) continue; var m = g.GetComponent<Model>(); if (!m || m.kind == "cavemouth" || m.kind == "shiphatch" || m.kind == "lostship") continue; var s = Solids.Of(g, m.kind); if (Mathf.Abs(p.x - x) < r + s.radius && Mathf.Abs(p.z - z) < r + s.radius) n.l.Add((s, p, null, g.transform)); }
            LegsNear(x, z, r, n); if (plants != null) foreach (var m in plants[2].at) { float X = m.m03, Z = m.m23; if (Mathf.Abs(X - x) < r && Mathf.Abs(Z - z) < r) n.rounds.Add(new Near.Round { x = X, z = Z, r = .2f, lo = m.m13, hi = m.m13 + 3 }); }
            foreach (var t in w.tracks) for (int i = 4; i < t.x.Length; i += 4) { if (Mathf.Abs(t.x[i] - x) > r || Mathf.Abs(t.z[i] - z) > r || i * t.Step < 8.5f || t.len - i * t.Step < 8.5f) continue; float y = t.Y(i); if (y - w.f.Height(t.x[i], t.z[i]) < .8f) continue; float dx = t.x[Mathf.Min(t.x.Length - 1, i + 1)] - t.x[i - 1], dz = t.z[Mathf.Min(t.x.Length - 1, i + 1)] - t.z[i - 1], d = Mathf.Sqrt(dx * dx + dz * dz); foreach (float o in new[] { -.85f, .85f }) n.rounds.Add(new Near.Round { x = t.x[i] + dz / d * o, z = t.z[i] - dx / d * o, r = .14f, lo = -99, hi = y }); }
        }
        Light tentLamp; Transform tentFlag;
        /// <summary>Home: a big tent with an open front, and a lantern in it at night.</summary>
        void Tent()
        {
World.TentLv = w.tentSize; tentIs = w.tentSize; foreach (var o in w.list) if (Mathf.Abs(o.CX - World.TentX) < TX + .2f + o.W * .5f && Mathf.Abs(o.CZ - World.TentZ) < TX + .2f + o.D * .5f) { World.TentLocal(o.CX, o.CZ, out float oa, out float ob); if (Mathf.Abs(oa) < TX + o.W * .4f && Mathf.Abs(ob) < TZ + o.D * .4f) return; }   // someone has built here in an older desert
            var m = Model.Make(tentIs == 0 ? "tent" : "tent" + tentIs, transform); m.gameObject.name = "city"; m.transform.SetPositionAndRotation(new Vector3(World.TentX, w.f.Height(World.TentX, World.TentZ), World.TentZ), Quaternion.Euler(0, World.TentYaw, 0)); scenery.Add(m.gameObject); tentAt = m.transform; Furnish(); Stuff(); tentFlag = m.P("flag"); tentLamp = new GameObject("lantern").AddComponent<Light>(); tentLamp.transform.SetParent(m.transform, false); tentLamp.transform.localPosition = new Vector3(0, 2.0f, .1f); tentLamp.type = LightType.Point; tentLamp.range = 5.6f + TX; tentLamp.color = new Color(1, .74f, .42f); tentLamp.shadows = LightShadows.None; tentLamp.renderMode = LightRenderMode.ForcePixel;
        }
        void TentTick() { if (tentAt) { float y = w.f.Height(World.TentX, World.TentZ); var p = tentAt.position; if (Mathf.Abs(p.y - y) > .002f) tentAt.position = new Vector3(p.x, Mathf.Abs(p.y - y) > 2 ? y : Mathf.MoveTowards(p.y, y, Time.deltaTime * .5f), p.z); } if (tentLamp) tentLamp.intensity = (1.1f + 1.0f * (1 - Env.DayK)) * (.95f + .05f * Mathf.Sin(Time.time * 7)); if (tentFlag) tentFlag.localRotation = Quaternion.Euler(0, 40 + Mathf.Sin(Time.time * 2.3f) * 9 * (1 + Env.Storm), 0); }
        public bool TrainHit(Vector3 p) { foreach (var v in trains.Values) for (int i = 0; i < 3; i++) { var d = p - v.at[i]; if (d.sqrMagnitude > 12) continue; var l = Quaternion.Inverse(v.rot[i]) * d; if (Mathf.Abs(l.x) < .95f && Mathf.Abs(l.z) < (i == 0 ? 2f : 1.3f) && l.y > 0 && l.y < 2.4f) return true; } return false; }
        /// <summary>Moves someone out of a worm's body and out of the arm of a digger.</summary>
        public bool Bodies(ref Vector3 p)
        {
            bool hit = false; foreach (var o in w.worms) if (worms.TryGetValue(o.id, out var v) && (new Vector2(o.x - p.x, o.z - p.z)).sqrMagnitude < 1600) for (int i = 6; i < v.Mid.Length; i += 4) { var c = v.Mid[i]; float r = v.Rad[i] * .92f + .28f, dy = Mathf.Abs(p.y + .9f - c.y); if (dy > r + .5f) continue; float rr = r * r - Mathf.Max(0, dy - .7f) * Mathf.Max(0, dy - .7f); var d = new Vector2(p.x - c.x, p.z - c.z); if (d.sqrMagnitude >= rr || rr <= 0) continue; d = d.sqrMagnitude < 1e-4f ? Vector2.right : d.normalized; float k = Mathf.Sqrt(rr); p.x = c.x + d.x * k; p.z = c.z + d.y * k; hit = true; }
            foreach (var v in b.Values) { if (v.b.kind != BKind.Digger || Mathf.Abs(v.b.CX - p.x) > 9 || Mathf.Abs(v.b.CZ - p.z) > 9) continue; Vector3 a = v.m.P("arm").position, e = v.m.P("wheel").position, d = e - a; float t = Mathf.Clamp01(Vector3.Dot(new Vector3(p.x - a.x, 0, p.z - a.z), new Vector3(d.x, 0, d.z)) / Mathf.Max(.1f, d.x * d.x + d.z * d.z)); var q = a + d * t; if (q.y > p.y + 1.85f || q.y < p.y - .5f) continue; float r = t > .93f ? .85f : .5f; var s = new Vector2(p.x - q.x, p.z - q.z); if (s.sqrMagnitude >= r * r) continue; s = s.sqrMagnitude < 1e-4f ? Vector2.right : s.normalized * r; p.x = q.x + s.x; p.z = q.z + s.y; hit = true; }
            foreach (var a in av.Values) { if (a.p.veh != 0 || a.p.ride != 0 || a.p.id == Game.I.myId || Mathf.Abs(a.p.y - p.y) > 1.7f) continue; var s = new Vector2(p.x - a.p.x, p.z - a.p.z); if (s.sqrMagnitude > .3f || s.sqrMagnitude < 1e-5f) continue; s = s.normalized * .55f; p.x = a.p.x + s.x; p.z = a.p.z + s.y; hit = true; }
            return hit;
        }

        // ---------------- sand that runs
        float[] hWas; byte[] runB; Texture2D runT; int[] hAt; int scan; float scanT; public float Running; public Vector3 RunAt; readonly List<(int i, float d)> run = new List<(int, float)>();
        byte[] runS; readonly int[] runH = new int[97 * 97];
        /// <summary>The marks stand cell by cell; spread out, or they show as squares on the slope.</summary>
        void Soften(int cx, int cz, int R)
        {
            const int S = 97, N = Field.N; if (runS == null) runS = new byte[N * N]; else System.Array.Clear(runS, 0, runS.Length); int x0 = cx - 48, z0 = cz - 48; for (int j = 0; j < S; j++) for (int i = 0; i < S; i++) { int z = z0 + j, s = 0; if (z >= 0 && z < N && Mathf.Abs(z - cz) <= R) for (int a = -2; a <= 2; a++) { int x = x0 + i + a; if (x >= 0 && x < N && Mathf.Abs(x - cx) <= R) s += runB[z * N + x] * (a == 0 ? 6 : a == 1 || a == -1 ? 4 : 1); } runH[j * S + i] = s; }
            for (int j = 0; j < S; j++) for (int i = 0; i < S; i++) { int x = x0 + i, z = z0 + j; if (x < 0 || z < 0 || x >= N || z >= N) continue; int s = 0; for (int a = -2; a <= 2; a++) { int q = j + a; if (q >= 0 && q < S) s += runH[q * S + i] * (a == 0 ? 6 : a == 1 || a == -1 ? 4 : 1); } runS[z * N + x] = (byte)Mathf.Min(255, s >> 8); }
        }
        /// <summary>Looks where the slopes near the camera are sinking by themselves and lets grains and dust run down there, whoever or whatever took the sand away.</summary>
        void Slides(Vector3 cam, float dt)
        {
            Running = Mathf.MoveTowards(Running, 0, dt * .9f); scanT -= dt; if (World.Below(cam.y)) return; const int R = 44; if (scanT <= 0)
            {
                scanT = .13f; scan++; if (hWas == null) { hWas = new float[Field.N * Field.N]; hAt = new int[Field.N * Field.N]; runB = new byte[Field.N * Field.N]; runT = new Texture2D(Field.N, Field.N, TextureFormat.R8, false, true) { wrapMode = TextureWrapMode.Clamp }; Shader.SetGlobalTexture("_RunT", runT); } run.Clear(); int cx = Field.CellX(cam.x), cz = Field.CellX(cam.z); float sum = 0; var at = Vector3.zero; var h = w.f.h;
                for (int z = Mathf.Max(1, cz - R); z <= Mathf.Min(Field.N - 2, cz + R); z++) for (int x = Mathf.Max(1, cx - R); x <= Mathf.Min(Field.N - 2, cx + R); x++)
                {
                    int i = z * Field.N + x; float v = h[i], d = hWas[i] - v; bool old = hAt[i] == scan - 1; hWas[i] = v; hAt[i] = scan; runB[i] = !old ? (byte)0 : (byte)(runB[i] * 200 >> 8); if (!old || d < .0012f || d > .6f) continue; float gx = h[i - 1] - h[i + 1], gz = h[i - Field.N] - h[i + Field.N]; if (gx * gx + gz * gz < .21f) continue; run.Add((i, d)); int much = 90 + (int)(d * 9000); for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) { int j = i + a + b * Field.N, m = Mathf.Min(255, a == 0 && b == 0 ? much : much * 2 / 3); if (runB[j] < m) runB[j] = (byte)m; } sum += d; at += new Vector3(x, 0, z) * d;
                }
                Soften(cx, cz, R); runT.SetPixelData(runS, 0); runT.Apply(false); if (sum > 0) { at /= sum; var p = new Vector3(at.x * Field.Size - Field.Half, 0, at.z * Field.Size - Field.Half); p.y = w.f.Height(p.x, p.z); RunAt = p; Running = Mathf.Max(Running, Mathf.Clamp01(.12f + sum * 1.6f)); }
            }
            if (run.Count == 0) return; float want = Mathf.Min(26, 3 + run.Count * .35f) * dt * 60 * (PostFx.quality == 0 ? .3f : 1); int n = (int)want + (Random.value < want % 1 ? 1 : 0);
            for (int k = 0; k < n; k++) { var (i, d) = run[Random.Range(0, run.Count)]; if (Random.value > .45f + d * 40) continue; float x = i % Field.N * Field.Size - Field.Half + Random.Range(-.3f, .3f), z = i / Field.N * Field.Size - Field.Half + Random.Range(-.3f, .3f); var p = new Vector3(x, w.f.Height(x, z), z); if ((p - cam).sqrMagnitude > 700) continue; var q = new Vector3(w.f.Height(x - .4f, z) - w.f.Height(x + .4f, z), 0, w.f.Height(x, z - .4f) - w.f.Height(x, z + .4f)) / .8f; dust.Run(p, new Vector3(q.x, -q.sqrMagnitude, q.z), Mathf.Clamp01(d * 25)); }
        }

        // ---------------- machines full of storm sand
        /// <summary>Sand lies on and round a machine that a storm has filled.</summary>
        void Silted(BView v)
        {
            float k = v.b.silt; if (v.b.y - w.f.Height(v.b.CX, v.b.CZ) > .5f) k = 0;   // on legs: nothing for it to lie on
            bool same = Mathf.Abs(k - v.silt) < .02f && (k > 0) == (v.silt > 0); if (same && (k <= .01f || Time.time < v.heapIn)) return; float lies = v.b.y * 3 + v.b.CX + v.b.CZ * 7; if (k > .01f) { float a = v.b.W * .5f + .7f, d = v.b.D * .5f + .7f; for (int i = 0; i < 9; i++) if (i != 4) lies += w.f.Height(v.b.CX + (i % 3 - 1) * a, v.b.CZ + (i / 3 - 1) * d) * (1 + i * .37f); }
            v.heapIn = Time.time + ((new Vector3(v.b.CX, v.b.y, v.b.CZ) - Game.I.cam.transform.position).sqrMagnitude < 2500 ? .5f : 3); if (same && Mathf.Abs(lies - v.lies) < .03f) return; v.lies = lies; if (!same) v.aged = -1; v.silt = k;
            if (!v.heap) { if (k <= 0) return; v.heap = new GameObject("heap").transform; v.heap.SetParent(v.m.transform, true); v.heap.gameObject.layer = 8; v.heap.gameObject.AddComponent<OwnMesh>(); v.heap.gameObject.AddComponent<MeshFilter>().sharedMesh = new Mesh { name = "drift" }; v.heap.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Ground.Mat; } v.heap.gameObject.SetActive(k > .01f); if (k <= .01f) return;
            // the drift is real ground: it grows out of the sand round the machine, higher on the side of the wind, and runs out to nothing
            var f = w.f; var at = new Vector3(v.b.CX, 0, v.b.CZ); v.heap.SetPositionAndRotation(at, Quaternion.identity); var ps = v.heap.parent.lossyScale; v.heap.localScale = new Vector3(1 / ps.x, 1 / ps.y, 1 / ps.z); bool side = (v.b.rot & 1) == 1; float hw = (side ? v.b.Def.d : v.b.Def.w) * .5f, hd = (side ? v.b.Def.w : v.b.Def.d) * .5f, far = 1.1f + .9f * k, top = .22f + .62f * k; const int N = 26; var vs = new Vector3[(N + 1) * (N + 1)]; var cs = new Color32[vs.Length]; var ts = new List<int>();
            for (int j = 0; j <= N; j++) for (int i = 0; i <= N; i++)
            {
                float x = (i / (float)N * 2 - 1) * (hw + far), z = (j / (float)N * 2 - 1) * (hd + far), X = at.x + x, Z = at.z + z; float g = f.Height(X, Z), ox = Mathf.Max(0, Mathf.Abs(x) - hw * .75f) / (far + hw * .25f), oz = Mathf.Max(0, Mathf.Abs(z) - hd * .75f) / (far + hd * .25f), o = Mathf.Clamp01(Mathf.Sqrt(ox * ox + oz * oz) * (1 + .5f * (Mathf.PerlinNoise(X * .9f + 50, Z * .9f + 50) - .5f))); float lee = (x * Rules.WindX + z * Rules.WindZ) / (hw + hd + far), h = top * Mathf.Pow(1 - o, 1.6f) * (.82f - .38f * lee) * (.80f + .40f * Mathf.PerlinNoise(X * .55f + 9, Z * .55f + 9)); int q = Field.CellX(Z) * Field.N + Field.CellX(X);
                vs[j * (N + 1) + i] = new Vector3(x, Drift(g, v.b.y, Mathf.Max(Mathf.Abs(x) - hw, Mathf.Abs(z) - hd)) + h - .05f * o - .012f, z); cs[j * (N + 1) + i] = new Color32(0, 0, 255, Field.G(f.Top(Mathf.Clamp(q, 0, Field.N * Field.N - 1)))); if (i < N && j < N) { int a = j * (N + 1) + i; ts.Add(a); ts.Add(a + N + 1); ts.Add(a + 1); ts.Add(a + 1); ts.Add(a + N + 1); ts.Add(a + N + 2); }
            }
            var m = v.heap.GetComponent<MeshFilter>().sharedMesh; m.Clear(); m.vertices = vs; m.colors32 = cs; m.triangles = ts.ToArray(); m.RecalculateNormals(); m.RecalculateBounds();
        }
        /// <summary>The floor of a drift: on the pad of the machine, and beside it down to the sand as steep as sand lies, never through the air.</summary>
        static float Drift(float g, float y, float off) => off <= 0 ? Mathf.Max(g, y - .02f) : y - g > .7f ? g : Mathf.Max(g, y - .02f - off * .75f);
        public void Sparks(Vector3 p) { for (int i = 0; i < 9; i++) dust.Hit(p); }

        // the links of the bulldozer's tracks go round
        static Mesh link; static Material linkMat; readonly List<Matrix4x4> links = new List<Matrix4x4>(); const float LoopL = 2.60f, LoopR = .44f; public const float LoopLen = 2 * LoopL + 2 * Mathf.PI * LoopR;
        void Links(Transform t, float side, float at)
        {
            const int N = 37; for (int i = 0; i < N; i++)
            {
                float s = Mathf.Repeat(at + i * LoopLen / N, LoopLen), y, z, a; if (s < LoopL) { z = 1.25f - s; y = 0; a = 180; } else if (s < LoopL + Mathf.PI * LoopR) { float q = (s - LoopL) / LoopR; z = -1.35f - Mathf.Sin(q) * LoopR; y = LoopR - Mathf.Cos(q) * LoopR; a = 180 + q * Mathf.Rad2Deg; } else if (s < 2 * LoopL + Mathf.PI * LoopR) { z = -1.35f + (s - LoopL - Mathf.PI * LoopR); y = 2 * LoopR; a = 0; } else { float q = (s - 2 * LoopL - Mathf.PI * LoopR) / LoopR; z = 1.25f + Mathf.Sin(q) * LoopR; y = LoopR + Mathf.Cos(q) * LoopR; a = q * Mathf.Rad2Deg; }
                links.Add(t.localToWorldMatrix * Matrix4x4.TRS(new Vector3(side * 1.08f, y, z), Quaternion.Euler(a, 0, 0), Vector3.one));
            }
        }
        void DrawLinks() { if (links.Count == 0) return; if (!link) link = Model.MeshOf("tracklink", "dark"); if (!linkMat) { linkMat = new Material(Mats.Get("dark")) { enableInstancing = true }; } var m = linkMat; if (link && m) for (int k = 0; k < links.Count; k += 1023) { int n = Mathf.Min(1023, links.Count - k); links.CopyTo(k, buf, 0, n); Graphics.DrawMeshInstanced(link, 0, m, buf, n, null, ShadowCastingMode.On, true); } links.Clear(); }
        void End5() { EndPrints(); run.Clear(); if (hAt != null) System.Array.Clear(hAt, 0, hAt.Length); scan = 2; Running = 0; if (runB != null) { System.Array.Clear(runB, 0, runB.Length); runT.SetPixelData(runB, 0); runT.Apply(false); } Solids.Forget(); Game.I.garage.Clear(); }
    }
}
