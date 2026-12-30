using System.Collections.Generic; using UnityEngine;
namespace SandBarons
{
    /// <summary>0.13: the cableway, a dune that comes down, dust and rust on machines, birds on the ground, the film of the desert.</summary>
    public partial class Views
    {
        // ---------------- cableway
        class Line10 { public Rope r; public GameObject go; public MeshFilter mf; public Mesh mesh; public Model[] bucket; public int[] kind; public float ya = -99, yb, s; public readonly List<Vector2> sup = new List<Vector2>(); public Model[] head = new Model[2]; }
        readonly Dictionary<int, Line10> lines10 = new Dictionary<int, Line10>();
        static float Sag(float L) => Mathf.Min(1.5f, L * L * .0013f);
        /// <summary>How high the rope hangs, d metres from its first station.</summary>
        static float RopeY(Line10 v, float d) { var s = v.sup; for (int i = 1; i < s.Count; i++) if (d <= s[i].x || i == s.Count - 1) { float L = Mathf.Max(.1f, s[i].x - s[i - 1].x), k = Mathf.Clamp01((d - s[i - 1].x) / L); return Mathf.Lerp(s[i - 1].y, s[i].y, k) - Sag(L) * 4 * k * (1 - k); } return 0; }
        const float WheelR = SandBarons.Rope.Side;
        /// <summary>A place on the loop: straight there, round the wheel, straight back.</summary>
        static Vector3 OnRope(Line10 v, float q)
        {
            var r = v.r; q = Mathf.Repeat(q, r.Loop); bool back = q >= r.len; float d = back ? 2 * r.len - q : q; var dir = new Vector3(r.bx - r.ax, 0, r.bz - r.az) / r.len; var side = new Vector3(dir.z, 0, -dir.x); float along, off, sg = back ? -1 : 1; const float e = WheelR;
            if (d < e) { float a = d / e * Mathf.PI / 2; along = -Mathf.Cos(a) * e; off = Mathf.Sin(a) * e; }
            else if (d > r.len - e) { float a = (r.len - d) / e * Mathf.PI / 2; along = r.len + Mathf.Cos(a) * e; off = Mathf.Sin(a) * e; }
            else { along = (d - e) / (r.len - 2 * e) * r.len; off = e; }
            var p = new Vector3(r.ax, 0, r.az) + dir * along + side * (off * sg); p.y = RopeY(v, Mathf.Clamp(along, 0, r.len)); return p;
        }
        Line10 HangUp(Rope r)
        {
            var v = new Line10 { r = r, s = r.s, go = new GameObject("cableway"), bucket = new Model[r.Count], kind = new int[r.Count] }; v.go.transform.SetParent(transform, false); var dir = new Vector3(r.bx - r.ax, 0, r.bz - r.az) / r.len; var rot = Quaternion.LookRotation(dir);
            for (int i = 0; i < r.pd.Length; i++) { var at = new Vector3(r.ax, r.py[i], r.az) + dir * r.pd[i]; var m = Model.Make("pylon", v.go.transform); m.transform.SetPositionAndRotation(at, rot); float low = w.f.Rock(at.x, at.z) - .5f; for (float y = r.py[i] - .5f; y > low && y > r.py[i] - 41; y -= 4) Model.Make("mast", v.go.transform).transform.SetPositionAndRotation(new Vector3(at.x, y, at.z), rot); }
            for (int i = 0; i < r.Count; i++) { v.bucket[i] = Model.Make("skip", v.go.transform); v.kind[i] = -1; } var g = new GameObject("rope"); g.transform.SetParent(v.go.transform, false); v.mf = g.AddComponent<MeshFilter>(); v.mesh = new Mesh(); v.mf.sharedMesh = v.mesh; g.AddComponent<MeshRenderer>().sharedMaterial = Mats.Get("dark"); return v;
        }
        /// <summary>The steel rope as one thin tube round the whole loop.</summary>
        void Spin(Line10 v)
        {
            var r = v.r; var p = new List<Vector3>(); float q = 0; while (q < r.Loop) { p.Add(OnRope(v, q)); float d = q >= r.len ? 2 * r.len - q : q; q += d < 2 || d > r.len - 2 ? .12f : 1.5f; } int n = p.Count; var ve = new List<Vector3>(); var no = new List<Vector3>(); var t = new List<int>(); var c = new List<Color32>(); const int K = 5;
            for (int i = 0; i < n; i++) { var f = (p[(i + 1) % n] - p[(i + n - 1) % n]).normalized; var x = Vector3.Cross(Vector3.up, f).normalized; var y = Vector3.Cross(f, x); for (int k = 0; k < K; k++) { float a = k * Mathf.PI * 2 / K; var o = x * Mathf.Cos(a) + y * Mathf.Sin(a); ve.Add(p[i] + o * .028f); no.Add(o); c.Add(new Color32(255, 30, 0, 255)); int A = i * K + k, B = i * K + (k + 1) % K, C = ((i + 1) % n) * K + k, D = ((i + 1) % n) * K + (k + 1) % K; t.Add(A); t.Add(C); t.Add(B); t.Add(B); t.Add(C); t.Add(D); } }
            var m = v.mesh; m.Clear(); m.SetVertices(ve); m.SetNormals(no); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateBounds();
        }
        public Vector3 BucketAt(int rope, int k) { foreach (var v in lines10.Values) if (v.r.id == rope) return v.bucket[k % v.bucket.Length].transform.position; return Vector3.zero; }
        void Cableways(Vector3 cam, float dt)
        {
            foreach (var r in w.ropes) if (!r.bore) if (!lines10.TryGetValue(r.id, out var have) || have.r != r) { if (have != null) CutDown(have); lines10[r.id] = HangUp(r); } gone.Clear(); foreach (var q in lines10) if (!w.ropes.Contains(q.Value.r)) gone.Add(q.Key); foreach (int k in gone) { CutDown(lines10[k]); lines10.Remove(k); }
            foreach (var v in lines10.Values)
            {
                var r = v.r; if (!w.byId.TryGetValue(r.a, out var a) || !w.byId.TryGetValue(r.b, out var bb)) continue; float ya = a.y + World.RopeTop, yb = bb.y + World.RopeTop; if (Mathf.Abs(ya - v.ya) + Mathf.Abs(yb - v.yb) > .04f) { v.ya = ya; v.yb = yb; v.sup.Clear(); v.sup.Add(new Vector2(0, ya)); for (int i = 0; i < r.pd.Length; i++) v.sup.Add(new Vector2(r.pd[i], r.py[i] + .1f)); v.sup.Add(new Vector2(r.len, yb)); Spin(v); }
                bool run = a.on && bb.on; if (run) v.s += SandBarons.Rope.Speed * Mathf.Min(1, w.PowerRatio) * dt; float off = Mathf.Repeat(r.s - v.s + r.Loop * 1.5f, r.Loop) - r.Loop * .5f; v.s = Mathf.Abs(off) > 3 ? r.s : v.s + off * Mathf.Min(1, dt * 4);
                float yaw = Mathf.Atan2(r.bx - r.ax, r.bz - r.az) * Mathf.Rad2Deg; for (int e = 0; e < 2; e++) if (b.TryGetValue(e == 0 ? r.a : r.b, out var st)) { var h = st.m.P("head"); h.rotation = Quaternion.Euler(0, yaw + (e == 0 ? 0 : 180), 0); st.m.P("wheel").Rotate(0, run ? dt * SandBarons.Rope.Speed / WheelR * -Mathf.Rad2Deg : 0, 0, Space.Self); }
                for (int k = 0; k < v.bucket.Length; k++)
                {
                    float at = r.At(k, v.s); var p = OnRope(v, at); var f = OnRope(v, at + .2f) - p; var m = v.bucket[k]; float sway = Mathf.Sin(Time.time * 1.7f + k * 2.1f) * (1.2f + 5 * Env.Storm); m.transform.SetPositionAndRotation(p, Quaternion.LookRotation(new Vector3(f.x, 0, f.z)) * Quaternion.Euler(sway * .6f, 0, sway)); int n = r.n[k], kd = n > 0 ? r.item[k] : 0;
                    if (kd != v.kind[k]) { if (v.kind[k] > 0 && kd == 0 && (p - cam).sqrMagnitude < 2500) dust.Fall(p + Vector3.down * 1.5f, SandCol[Mathf.Clamp(v.kind[k], 1, 3)], 40, Vector3.down * 1.5f); v.kind[k] = kd; m.P("fill").gameObject.SetActive(kd > 0); if (kd > 0) m.Dye("sand", SandCol[Mathf.Clamp(kd, 1, 3)]); } if (kd > 0) { float full = Mathf.Clamp01(n / 24f); m.P("fill").localScale = new Vector3(1, .75f + .6f * full, 1); }
                }
            }
        }
        void CutDown(Line10 v) { Destroy(v.mesh); Destroy(v.go); }

        // ---------------- a dune comes down
        float dustSl; void Avalanche(Vector3 cam, float dt)
        {
            Ground.Rush = w.slides.Count > 0; foreach (var s in w.slides)
            {
                dustSl += dt * (s.runs ? 70 : 9); while (dustSl > 1) { dustSl -= 1; float a = Random.Range(-1f, 1f) * SandBarons.Slide.R * .9f, d = s.runs ? Random.Range(-10f, 10f + 5 * Mathf.Clamp01((s.t - SandBarons.Slide.Warn) / 3)) : Random.Range(-9f, -6f); float x = s.x + s.dx * d + s.dz * a, z = s.z + s.dz * d - s.dx * a; var p = new Vector3(x, w.f.Height(x, z), z); if (s.runs) { dust.Puff(p + Vector3.up * .3f, Random.Range(1.2f, 3f), 1, 1.1f); if (Random.value < .5f) dust.Fall(p + Vector3.up * .25f, SandCol[1], 6, new Vector3(s.dx, .2f, s.dz) * 4); } else { dust.Fall(p + Vector3.up * .1f, SandCol[1], 8, new Vector3(s.dx, 0, s.dz) * 1.6f); if (Random.value < .4f) dust.Puff(p, .6f, 1, .3f); } }
            }
        }

        // ---------------- age: dust, then rust
        static readonly int Age = Shader.PropertyToID("_Age"); MaterialPropertyBlock agePb; int ageTurn;
        void Aging()
        {
            ageTurn++; if (agePb == null) agePb = new MaterialPropertyBlock(); foreach (var v in b.Values) { var o = v.b; if (o.kind == BKind.Belt || (o.id + ageTurn) % 24 != 0 && v.aged >= 0) continue; float d = o.kind == BKind.Tree || o.kind == BKind.Charge ? 0 : w.Dirt(o), k = o.kind == BKind.Tree ? 0 : w.Wear(o); int q = 1 + (int)(d * 24) + 32 * (int)(k * 24); if (q == v.aged) continue; v.aged = q; Old(v.m, d + .55f * o.silt, k, o.id); }
            foreach (var c in w.cars) { if (!cars.TryGetValue(c.id, out var m) || m.m == null) continue; if (!carDirt.TryGetValue(c.id, out var q)) q = new Vector4(.15f, c.x, c.z, -1); float mv = Mathf.Abs(c.x - q.y) + Mathf.Abs(c.z - q.z); if (mv < 20) q.x += mv / 2600; q.x += Env.Storm * Time.deltaTime / 90; if (w.Blown(c.x, c.z) || Washed(c.x, c.z)) q.x -= Time.deltaTime * .25f; q.x = Mathf.Clamp01(q.x); q.y = c.x; q.z = c.z; if (Mathf.Abs(q.w - q.x) > .04f) { q.w = q.x; Old(m.m, q.x, q.x * .35f, c.id); } carDirt[c.id] = q; }
        }
        readonly Dictionary<int, Vector4> carDirt = new Dictionary<int, Vector4>(); bool Washed(float x, float z) { foreach (var o in w.list) if (o.kind == BKind.Well && o.on && (o.CX - x) * (o.CX - x) + (o.CZ - z) * (o.CZ - z) < 81) return true; return false; }
        public void TestDirt(int car, float d) { carDirt[car] = new Vector4(d, 0, 0, -1); }
        void Old(Model m, float dirt, float wear, int seed) { agePb.Clear(); agePb.SetVector(Age, new Vector4(dirt, wear, seed * .37f % 9, 0)); foreach (var r in m.GetComponentsInChildren<MeshRenderer>(true)) if (r.name != "heap" && r.name != "sand" && r.name != "redsand" && r.name != "blacksand") r.SetPropertyBlock(agePb); }

        // ---------------- birds that sit on the sand and fly up when somebody comes
        class Flock { public Vector3 at; public float up; public readonly Bird[] b = new Bird[7]; } class Bird { public Model m; public Vector3 p, to, from; public float t = 9, len = 1, wait, ph, yaw; public bool fly; }
        readonly List<Flock> flocks = new List<Flock>(); readonly System.Random birdR = new System.Random(8);
        bool Perch(float x, float z) => Mathf.Abs(x) < 145 && Mathf.Abs(z) < 145 && w.At(Mathf.FloorToInt(x), Mathf.FloorToInt(z)) == null && w.Quick(x, z) <= 0;
        void Settle(Flock f, bool now)
        {
            Vector3 c = f.at; for (int k = 0; k < 20; k++) { float a = (float)birdR.NextDouble() * 6.283f, d = now ? 25 + (float)birdR.NextDouble() * 100 : 45 + (float)birdR.NextDouble() * 35; c = now ? new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d) : f.at + new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d); if (Perch(c.x, c.z)) break; } c.x = Mathf.Clamp(c.x, -144, 144); c.z = Mathf.Clamp(c.z, -144, 144);
            f.at = c; for (int i = 0; i < f.b.Length; i++) { var q = f.b[i]; float a = i * 2.4f, d = .8f + i * .55f; var to = c + new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d); q.from = q.p; q.to = to; q.wait = now ? 0 : i * .09f; q.t = now ? 9 : 0; q.fly = !now; q.len = now ? 1 : Vector3.Distance(q.p, to) / 11 + 1; if (now) { q.p = to; q.p.y = w.f.Height(to.x, to.z); q.yaw = i * 77; } }
        }
        void Birds(Vector3 cam, float dt)
        {
            bool day = Env.DayK > .2f && Env.Storm < .3f && !World.Below(cam.y); while (flocks.Count < 6) { var f = new Flock(); flocks.Add(f); for (int i = 0; i < f.b.Length; i++) f.b[i] = new Bird { m = Model.Make("grouse", transform), ph = i * 1.3f }; Settle(f, true); }
            foreach (var f in flocks)
            {
                f.up -= dt; float near = 1e9f; foreach (var p in w.players.Values) near = Mathf.Min(near, (p.x - f.at.x) * (p.x - f.at.x) + (p.z - f.at.z) * (p.z - f.at.z) - (p.veh > 0 ? 500 : 0)); if (day && near < 150 && f.up <= 0 && !World.Below(cam.y)) { f.up = 7; Settle(f, false); if ((f.b[0].p - cam).sqrMagnitude < 3600) Game.I.sfx.At("flap", f.b[0].p, .8f); }
                bool show = day && (f.b[0].p - cam).sqrMagnitude < 16000; foreach (var q in f.b)
                {
                    if (q.m.gameObject.activeSelf != show) q.m.gameObject.SetActive(show); if (q.fly) { q.wait -= dt; if (q.wait < 0) q.t += dt / q.len; } var t = q.m.transform; Transform L = q.m.P("wingL"), R = q.m.P("wingR"), hd = q.m.P("head");
                    if (q.fly && q.t > 0 && q.t < 1) { float k = q.t, e = Mathf.SmoothStep(0, 1, k), hi = Mathf.Sin(Mathf.PI * Mathf.Pow(k, .7f)); var was = q.p; q.p = Vector3.Lerp(q.from, q.to, e); q.p.y = Mathf.Lerp(w.f.Height(q.from.x, q.from.z), w.f.Height(q.to.x, q.to.z), e) + hi * (9 + q.ph * .5f); q.p.y = Mathf.Max(q.p.y, w.f.Height(q.p.x, q.p.z) + .05f); var mv = q.p - was; if (mv.sqrMagnitude > 1e-6f) q.yaw = Mathf.LerpAngle(q.yaw, Mathf.Atan2(mv.x, mv.z) * Mathf.Rad2Deg, dt * 8); float fl = Mathf.Sin(Time.time * 34 + q.ph) * (k > .85f ? 25 : 55); if (show) { t.SetPositionAndRotation(q.p, Quaternion.Euler(Mathf.Lerp(-28, 16, k), q.yaw, 0)); L.localRotation = Quaternion.Euler(0, 0, -fl - 8); R.localRotation = Quaternion.Euler(0, 0, fl + 8); L.localScale = R.localScale = Vector3.one; hd.localRotation = Quaternion.identity; } }
                    else { if (q.fly && q.t >= 1) { q.fly = false; q.p = q.to; } if (!show) continue; q.p.y = w.f.Height(q.p.x, q.p.z); float c = Mathf.Repeat(Time.time * .35f + q.ph, 5); if (c < .8f && Perch(q.p.x, q.p.z)) { q.yaw += dt * 70 * Mathf.Sin(q.ph * 5 + Time.time * .2f); q.p += Quaternion.Euler(0, q.yaw, 0) * Vector3.forward * dt * .35f; } float peck = c > 2 && c < 3.4f ? Mathf.Max(0, Mathf.Sin((c - 2) * 13)) * 55 : 0; t.SetPositionAndRotation(q.p + Vector3.up * (c < .8f ? Mathf.Abs(Mathf.Sin(c * 24)) * .012f : 0), Quaternion.Euler(peck * .35f, q.yaw, 0)); hd.localRotation = Quaternion.Euler(peck, c > 3.4f ? Mathf.Sin(c * 3) * 50 : 0, 0); L.localRotation = Quaternion.Euler(0, 72, 0); R.localRotation = Quaternion.Euler(0, -72, 0); L.localScale = R.localScale = new Vector3(.55f, 1, .7f); }
                }
            }
        }
        public Vector3 FlockAt(int i) => flocks[i].b[0].p;

        // ---------------- the film of the desert
        GameObject filmG; Mesh filmM; Vector3[] fv; Color32[] fc; float[] fRock, fDeep; float filmT, filmLen; int filmMask; float filmShadow; const int FN = 161; readonly List<Matrix4x4> huts = new List<Matrix4x4>(); static Mesh hutM; Material hutMat; public bool FilmOn { get; private set; } public float FilmK => Mathf.Clamp01(filmT / Mathf.Max(.1f, filmLen)); public bool FilmDone => filmT > filmLen + 1.5f; public float FilmTime, FilmLeft;
        public bool FilmReady => w != null && w.film.shots.Count > 5;
        public void FilmStart()
        {
            if (FilmOn) FilmStop(); w.film.Take(w); FilmOn = true; filmT = -1; filmLen = Mathf.Clamp(6 + w.film.shots.Count * .28f, 8, 42); int n = FN * FN; if (fv == null) { fv = new Vector3[n]; fc = new Color32[n]; fRock = new float[n]; fDeep = new float[n]; } var f = w.f;
            for (int j = 0; j < FN; j++) for (int i = 0; i < FN; i++) { int q = Mathf.Min(Field.Cells, j * 4) * Field.N + Mathf.Min(Field.Cells, i * 4), k = j * FN + i; fRock[k] = f.rock[q]; fDeep[k] = Mathf.Max(0, f.first[q] - f.rock[q]); fv[k] = new Vector3(i * 2 - 160, f.first[q], j * 2 - 160); }
            filmG = new GameObject("film"); filmG.layer = 9; filmM = new Mesh(); filmM.MarkDynamic(); var t = new int[(FN - 1) * (FN - 1) * 6]; int o = 0; for (int j = 0; j < FN - 1; j++) for (int i = 0; i < FN - 1; i++) { int a = j * FN + i; t[o++] = a; t[o++] = a + FN; t[o++] = a + FN + 1; t[o++] = a; t[o++] = a + FN + 1; t[o++] = a + 1; }
            filmM.vertices = fv; filmM.triangles = t; filmG.AddComponent<MeshFilter>().sharedMesh = filmM; filmG.AddComponent<MeshRenderer>().sharedMaterial = Ground.Mat; if (!hutM) { hutM = Turn(1.25f, -.5f, 1.25f, 1.5f, 1.25f, 1.5f, 0, 2.3f); } if (!hutMat) { hutMat = new Material(Mats.Get("paint")) { enableInstancing = true }; }
            var cam = Game.I.cam; filmMask = cam.cullingMask; cam.cullingMask = 1 << 9 | 1 << 8; filmShadow = QualitySettings.shadowDistance; QualitySettings.shadowDistance = 520; Game.I.ground.gameObject.SetActive(false);
        }
        public void FilmStop() { if (!FilmOn) return; FilmOn = false; if (w.film.shots.Count > 1) w.film.shots.RemoveAt(w.film.shots.Count - 1); Destroy(filmG); Destroy(filmM); Game.I.cam.cullingMask = filmMask; QualitySettings.shadowDistance = filmShadow; Game.I.ground.gameObject.SetActive(true); }
        public void FilmAt(float k) => filmT = filmLen * k;
        /// <summary>Called after everything else has moved: takes the camera and shows the desert of that hour.</summary>
        public void FilmTick(float dt)
        {
            if (!FilmOn) return; filmT += dt; var sh = w.film.shots; float x = FilmK * (sh.Count - 1); int a = Mathf.Min(sh.Count - 1, (int)x), z = Mathf.Min(sh.Count - 1, a + 1); float u = x - a; var A = sh[a]; var Z = sh[z]; FilmTime = Mathf.Lerp(A.time, Z.time, u); FilmLeft = Mathf.Lerp(A.left, Z.left, u); const int N = Film.N;
            for (int j = 0; j < FN; j++)
            {
                float gz = Mathf.Clamp(j * .5f - .5f, 0, N - 1); int z0 = (int)gz, z1 = Mathf.Min(N - 1, z0 + 1); float kz = gz - z0; for (int i = 0; i < FN; i++)
                {
                    float gx = Mathf.Clamp(i * .5f - .5f, 0, N - 1); int x0 = (int)gx, x1 = Mathf.Min(N - 1, x0 + 1); float kx = gx - x0; int p = z0 * N + x0, q = z0 * N + x1, r = z1 * N + x0, s = z1 * N + x1; float va = Mathf.Lerp(Mathf.Lerp(A.sand[p], A.sand[q], kx), Mathf.Lerp(A.sand[r], A.sand[s], kx), kz), vz = Mathf.Lerp(Mathf.Lerp(Z.sand[p], Z.sand[q], kx), Mathf.Lerp(Z.sand[r], Z.sand[s], kx), kz); int k = j * FN + i;
                    float left = Mathf.Lerp(va, vz, u) / 128, d = fDeep[k] * left; fv[k].y = fRock[k] + d; float worth = 1 + Mathf.Clamp01(1.05f - left) * Mathf.Clamp01(fDeep[k] / 3) * 3.5f; fc[k] = new Color32((byte)(255 * Mathf.Clamp01(1 - d / .4f)), (byte)(255 * Mathf.Clamp01((1 - left) * .4f)), 255, Field.G(worth));
                }
            }
            filmM.vertices = fv; filmM.colors32 = fc; filmM.RecalculateNormals(); filmM.RecalculateBounds(); huts.Clear(); var B = u < .5f ? A : Z; for (int c = 0; c < N * N && huts.Count < 1000; c++) if ((B.built[c >> 3] >> (c & 7) & 1) != 0) { float X = (c % N + .5f) * Film.Cell - 160, Y = (c / N + .5f) * Film.Cell - 160; int k = Mathf.RoundToInt((Y + 160) / 2) * FN + Mathf.RoundToInt((X + 160) / 2); huts.Add(Matrix4x4.Translate(new Vector3(X, fv[k].y, Y))); } if (huts.Count > 0) Graphics.DrawMeshInstanced(hutM, 0, hutMat, huts, null, UnityEngine.Rendering.ShadowCastingMode.On, true, 9);
            RenderSettings.fogDensity *= .30f; Env.sun.intensity *= .72f; RenderSettings.ambientSkyColor *= .8f; RenderSettings.ambientEquatorColor *= .8f; float an = (-150 + 115 * Mathf.SmoothStep(0, 1, Mathf.Clamp01(filmT / (filmLen + 3)))) * Mathf.Deg2Rad, far = Mathf.Lerp(236, 200, FilmK); var cam = Game.I.cam.transform; cam.position = new Vector3(Mathf.Sin(an) * far, 104, Mathf.Cos(an) * far); cam.rotation = Quaternion.LookRotation(new Vector3(0, 8, 0) - cam.position);
        }

        void Tick10(Vector3 cam, float dt) { Cableways(cam, dt); Avalanche(cam, dt); Aging(); Birds(cam, dt); }
        void End10() { FilmStop(); foreach (var v in lines10.Values) CutDown(v); lines10.Clear(); foreach (var f in flocks) foreach (var q in f.b) if (q.m) Destroy(q.m.gameObject); flocks.Clear(); carDirt.Clear(); }
    }
}
