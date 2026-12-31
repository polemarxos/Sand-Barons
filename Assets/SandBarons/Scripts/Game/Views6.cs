using System.Collections.Generic; using UnityEngine; using UnityEngine.Rendering;
namespace SandBarons
{
    /// <summary>What came with 0.8: the front of the giant storm, tombs with their traps, people of the city, the inside of the tent, the truck and the giant digger.</summary>
    public partial class Views
    {
        // ---------------- the giant storm comes over the horizon
        GameObject front; readonly List<Material> frontM = new List<Material>();
        /// <summary>How far away the wall of dust is, or -1. It needs two minutes from the horizon to the camp.</summary>
        public float FrontAt => w == null ? -1 : w.giant && w.storm > 0 ? w.storm > 92 ? 0 : -1 : w.GiantNext && w.stormIn < 120 && w.ending == 0 ? 60 + w.stormIn * 13 : -1;
        void Front(Vector3 cam)
        {
            float d = FrontAt; if (d < 0 || World.Below(cam.y)) { if (front) front.SetActive(false); return; }
            if (!front)
            {
                front = new GameObject("storm front"); front.transform.SetParent(transform, false); for (int l = 0; l < 3; l++)
                {
                    var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>(); const int A = 64, B = 14; for (int j = 0; j <= B; j++) for (int i = 0; i <= A; i++) { float a = (i / (float)A - .5f) * 2.5f, k = j / (float)B, r = 1 + .10f * Mathf.Sin(k * 3.1f) - .05f * l; v.Add(new Vector3(Mathf.Sin(a) * 1500 * r, k * (340 - 70 * l) - 25, Mathf.Cos(a) * 1500 * r - 1500 + (l - 1) * 35)); n.Add(new Vector3(-Mathf.Sin(a), .3f, -Mathf.Cos(a)).normalized); u.Add(new Vector2(i / (float)A, k)); }
                    for (int j = 0; j < B; j++) for (int i = 0; i < A; i++) { int q = j * (A + 1) + i; t.Add(q); t.Add(q + A + 1); t.Add(q + 1); t.Add(q + 1); t.Add(q + A + 1); t.Add(q + A + 2); }
                    var m = new Mesh(); m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, u); m.SetTriangles(t, 0); m.bounds = new Bounds(Vector3.zero, Vector3.one * 8000); var g = new GameObject("layer"); g.transform.SetParent(front.transform, false); g.AddComponent<MeshFilter>().sharedMesh = m; var mt = new Material(Resources.Load<Shader>("Shaders/Haboob")); mt.SetFloat("_Layer", l); mt.renderQueue = 2958 + 2 - l; frontM.Add(mt); var r2 = g.AddComponent<MeshRenderer>(); r2.sharedMaterial = mt; r2.shadowCastingMode = ShadowCastingMode.Off; r2.receiveShadows = false;
                }
            }
            front.SetActive(true); var wind = new Vector3(Rules.WindX, 0, Rules.WindZ); front.transform.SetPositionAndRotation(new Vector3(cam.x, 0, cam.z) * .5f - wind * d, Quaternion.LookRotation(-wind)); float day = Env.DayK, hz = Mathf.Clamp01(d / 2600) * .75f; var tint = Color.Lerp(new Color(.045f, .035f, .035f), new Color(.62f, .39f, .22f), day); foreach (var m in frontM) { m.SetVector("_Sun", Env.SunDir); m.SetColor("_Tint", tint); m.SetColor("_Haze", RenderSettings.fogColor.linear); m.SetFloat("_HazeK", hz); m.SetFloat("_K", d < 1 ? 1 - Env.Storm : 1); }
        }

        // ---------------- tombs
        readonly List<(Cave.Trap t, Transform m)> traps = new List<(Cave.Trap, Transform)>(); readonly List<Vector3> torches = new List<Vector3>();
        static Mesh stoneM; void TombHall(Cave c)
        {
            caveGo = new GameObject("tomb"); caveGo.transform.SetParent(transform, false); traps.Clear(); torches.Clear(); shrooms.Clear(); var go = caveGo.transform; Bits wall = new Bits(), floor = new Bits(), gold = new Bits(), blue = new Bits(); wall.vary = .30f; floor.vary = .24f; float y0 = Cave.Depth; Vector3 P(float s, float l, float y) { c.At(s, l, out float x, out float z); return new Vector3(x, y0 + y, z); } var fw = (P(1, 0, 0) - P(0, 0, 0)).normalized; var sd = (P(0, 1, 0) - P(0, 0, 0)).normalized; var rn = new System.Random(c.id * 7 + w.f.Seed);
            // box from a to b along the way: middle side "l", wide "wd", top "y", high "h"
            void Slab(Bits b, float a, float e, float l, float wd, float y, float h) { b.Bar(P(a, l, y), P(e, l, y), sd, wd, h); }
            for (int k = 0; k < Cave.Halls.Length; k++)
            {
                var q = Cave.Halls[k]; float a = k == 0 ? q.a : Mathf.Max(q.a, q.w > 3 ? q.a : Cave.Halls[k - 1].b), b = q.w > 3 ? q.b : Cave.Halls[k + 1].a; if (q.w > 3 && k > 0) a = q.a; bool big = q.w > 3;
                for (float s = a; s < b - .01f; s += 1.45f) for (float l = -q.w; l < q.w - .01f; l += q.w * 2 / Mathf.Ceil(q.w * 2 / 1.45f)) { float wd = q.w * 2 / Mathf.Ceil(q.w * 2 / 1.45f); Slab(floor, s + .015f, Mathf.Min(b, s + 1.45f) - .015f, l + wd / 2, wd - .03f, .0f - .012f * (float)rn.NextDouble(), .3f); } Slab(floor, a - .3f, b + .3f, 0, q.w * 2 + .6f, -.06f, .2f);
                Slab(floor, a, b, 0, q.w * 2 + .8f, q.h + .5f, .5f); for (float s = a + .6f; s < b; s += 2.4f) Slab(wall, s, s + .45f, 0, q.w * 2, q.h, .28f);
                foreach (int side in new[] { -1, 1 }) { int rows = Mathf.CeilToInt(q.h / .8f); for (int j = 0; j < rows; j++) { float h = q.h / rows; for (float s = a - (j % 2) * .7f; s < b; s += 1.4f) { float s0 = Mathf.Max(a, s), s1 = Mathf.Min(b, s + 1.4f); if (s1 - s0 < .05f) continue; Slab(wall, s0 + .012f, s1 - .012f, side * (q.w + .3f - .02f * (float)rn.NextDouble()), .6f, (j + 1) * h - .012f, h - .024f); } } Fresco(P(a + (k == 0 ? .1f : .35f), side * (q.w - .022f), 1.58f), P(b - .35f, side * (q.w - .022f), 1.58f), Mathf.Min(1.15f, q.h - 1.95f), -sd * side, go, k * 2 + (side > 0 ? 1 : 0)); Slab(gold, a, b, side * (q.w - .012f), .05f, 1.55f, .06f); Slab(blue, a, b, side * (q.w - .008f), .04f, 1.47f, .16f); Slab(gold, a, b, side * (q.w - .012f), .05f, 1.28f, .06f); for (float s = a + .35f; s < b - .3f; s += .7f) Slab(gold, s, s + .22f, side * (q.w - .016f), .05f, 1.44f, .10f); }
                if (!big) continue; foreach (int end in new[] { 0, 1 }) { float s = end == 0 ? a - .3f : b + .3f; bool open = end == 0 ? k > 0 : k < Cave.Halls.Length - 1; float gap = open ? 1.9f : 0; if (!open) wall.Bar(P(s - .3f, 0, q.h), P(s + .3f, 0, q.h), sd, q.w * 2 + 1.2f, q.h + .2f); else { foreach (int side in new[] { -1, 1 }) wall.Bar(P(s - .3f, side * (gap + (q.w - gap) / 2 + .15f), q.h), P(s + .3f, side * (gap + (q.w - gap) / 2 + .15f), q.h), sd, q.w - gap + .3f, q.h + .2f); wall.Bar(P(s - .3f, 0, q.h), P(s + .3f, 0, q.h), sd, gap * 2, q.h - 3.2f); gold.Bar(P(s - .32f, 0, 3.34f), P(s + .32f, 0, 3.34f), sd, gap * 2 + .5f, .12f); } }
                foreach (int side in new[] { -1, 1 }) foreach (float s in k == 0 ? new[] { -21f } : new[] { a + 2.2f, b - 2.2f }) { float l = side * (q.w - 1.25f); if (k > 0) { wall.Bar(P(s - .55f, l, .35f), P(s + .55f, l, .35f), sd, 1.1f, .4f); wall.Bar(P(s - .36f, l, q.h - .4f), P(s + .36f, l, q.h - .4f), sd, .72f, q.h - .7f); wall.Bar(P(s - .55f, l, q.h), P(s + .55f, l, q.h), sd, 1.1f, .42f); foreach (float y in new[] { .75f, 2.0f, q.h - .7f }) gold.Bar(P(s - .39f, l, y), P(s + .39f, l, y), sd, .78f, .09f); } Torch(P(s, side * (q.w - .02f), 1.9f), -sd * side); }
            }
            foreach (float s in new[] { -10.8f, 10.4f }) foreach (int side in new[] { -1, 1 }) Torch(P(s + side, side * 1.88f, 1.9f), -sd * side);
            void Torch(Vector3 at, Vector3 to) { var m = Model.Make("torch", go); m.transform.SetPositionAndRotation(at, Quaternion.LookRotation(to)); torches.Add(at + to * .3f + Vector3.up * .8f); }
            foreach (var (bt, mt) in new[] { (wall, "tomb"), (floor, "tombfloor"), (gold, "gold"), (blue, "blue") }) bt.Put(mt, go, P(0, 0, 0));
            var la = Model.Make("caveladder", go); la.transform.position = Ladder; la.transform.rotation = Quaternion.LookRotation(fw); var sa = Model.Make("sarcophagus", go); sa.transform.SetPositionAndRotation(P(Cave.GoldS, 0, 0), Quaternion.LookRotation(sd)); foreach (int side in new[] { -1, 1 }) { var st = Model.Make("statue", go); st.transform.SetPositionAndRotation(P(24.2f, side * 3.6f, 0), Quaternion.LookRotation(-fw)); st.transform.localScale = Vector3.one * .92f; }
            Dress(c); foreach (var t in c.traps) { var m = Model.Make(t.kind == 0 ? "spikes" : "blade", go); m.transform.SetPositionAndRotation(P(t.s, 0, t.kind == 0 ? .0f : 3.1f), Quaternion.LookRotation(fw)); traps.Add((t, t.kind == 0 ? m.P("body") : m.transform)); }
        }
        float clack; void TombTick(float dt)
        {
            if (cave == null || !cave.tomb) return; var fw = Quaternion.Euler(0, cave.Dir, 0); foreach (var (t, m) in traps) { float v = Cave.State(t, w.time); if (t.kind == 0) m.localPosition = new Vector3(m.localPosition.x, -.92f + .92f * v, m.localPosition.z); else m.rotation = fw * Quaternion.Euler(0, 0, -Mathf.Asin(Mathf.Clamp(v * 1.75f / 2.45f, -1, 1)) * Mathf.Rad2Deg); }
            clack -= dt; if (clack < 0) foreach (var (t, m) in traps) { float v = Cave.State(t, w.time), v2 = Cave.State(t, w.time + dt * 1.5f); bool hit = t.kind == 0 ? v < .1f && v2 > .1f : v < 0 && v2 >= 0; if (hit && (m.position - Game.I.cam.transform.position).sqrMagnitude < 90) { clack = .12f; Game.I.sfx.At(t.kind == 0 ? "clang" : "dig", m.position, .35f); break; } } foreach (var p in torches) if (Random.value < dt * 2.5f && (p - Game.I.cam.transform.position).sqrMagnitude < 200) dust.Spark(p);
        }

        // ---------------- the people of the city
        class Dweller { public Avatar a; public Player p; public GameObject torch; public int prop; } readonly Dictionary<int, Dweller> folk = new Dictionary<int, Dweller>(); readonly List<Light> folkL = new List<Light>(); float folkT; readonly List<Dweller> byNear = new List<Dweller>();
        static float Hash(int a, int b) { unchecked { uint h = (uint)(a * 374761393 + b * 668265263); h = (h ^ h >> 13) * 1274126177; return (h ^ h >> 16) % 10000 / 10000f; } }
        /// <summary>Where someone of house i is now: he strolls round his house, stands, and strolls on. The same on every PC.</summary>
        public Vector3 DwellerAt(int i, out float yaw, out bool stands)
        {
            var q = w.props[i]; float r = q.r + 1.5f, T = 11, tt = w.time + i * 3.7f; int n = Mathf.FloorToInt(tt / T); float u = tt / T - n; float A(int k) => Front(q) + (Hash(i, k) - .5f) * 2.4f; bool waits = w.jobBy == i && w.job == 0; float a0 = A(n), a1 = A(n + 1), k2 = Mathf.Clamp01(u / .62f); k2 = k2 * k2 * (3 - 2 * k2); float a = waits ? Front(q) : Mathf.Lerp(a0, a1, k2); stands = waits || u > .62f; float x = q.x + Mathf.Cos(a) * r, z = q.z + Mathf.Sin(a) * r; float dir = Mathf.Sign(a1 - a0); yaw = stands ? 90 - a * Mathf.Rad2Deg : 90 - (a + dir * Mathf.PI / 2) * Mathf.Rad2Deg; return new Vector3(x, w.f.Height(x, z), z);
        }
        static float Front(Prop q) => (90 - q.yaw) * Mathf.Deg2Rad;
        void People(Vector3 cam, float dt)
        {
            folkT -= dt; bool slow = folkT < 0; if (slow) folkT = .5f; if (slow) { for (int i = 0; i < w.props.Count && i < 64; i++) { bool want = w.Lives(i) && (new Vector2(w.props[i].x - cam.x, w.props[i].z - cam.z)).sqrMagnitude < 90 * 90 && !World.Below(cam.y); if (want && !folk.ContainsKey(i)) { var at = DwellerAt(i, out float yw, out _); var p = new Player { id = 1000 + i, x = at.x, y = at.y, z = at.z, yaw = yw, look = Looks.Pack((int)(Hash(i, 91) * 12), new[] { 0, 1, 4, 7, 3, 5 }[(int)(Hash(i, 92) * 6)], 0) }; var a = new GameObject("dweller " + i).AddComponent<Avatar>(); a.transform.SetParent(transform, false); a.w = w; a.plain = true; a.dust = dust; a.face = 1 + (int)(Hash(i, 93) * 4) % 4; float jb = Hash(i, 94); a.job = a.face == 2 ? (jb < .65f ? 2 : jb < .85f ? 1 : 4) : jb < .4f ? 1 : jb < .75f ? 3 : 4; a.Init(p); var q = w.props[i]; var t = Model.Make("torch", transform); var f = new Vector3(Mathf.Cos(Front(q)), 0, Mathf.Sin(Front(q))); float wall = q.kind == 0 ? 1.92f : q.kind == 1 ? 1.62f : 2.9f; t.transform.SetPositionAndRotation(new Vector3(q.x, q.y + 1.55f, q.z) + f * wall + Vector3.Cross(Vector3.up, f) * .95f, Quaternion.LookRotation(f)); folk[i] = new Dweller { a = a, p = p, torch = t.gameObject, prop = i }; } else if (!want && folk.TryGetValue(i, out var d)) { Destroy(d.a.gameObject); Destroy(d.torch); folk.Remove(i); } } }
            byNear.Clear(); foreach (var d in folk.Values) { var at = DwellerAt(d.prop, out float yw, out bool st); var me = Game.I.ctl.pos; float md = new Vector2(me.x - at.x, me.z - at.z).magnitude; if (st && md < 7) yw = Mathf.Atan2(me.x - at.x, me.z - at.z) * Mathf.Rad2Deg; d.p.x = at.x; d.p.y = at.y; d.p.z = at.z; d.p.yaw = yw; d.p.pitch = 0; d.a.stand = st; d.a.wave = w.jobBy == d.prop && w.job == 0 && md < 22; d.a.Tick(dt); bool lit = Env.DayK < .5f; foreach (var r in d.torch.GetComponentsInChildren<MeshRenderer>()) if (r.name == "glow") r.enabled = lit; if (lit) byNear.Add(d); }
            byNear.Sort((x, y) => (x.torch.transform.position - cam).sqrMagnitude.CompareTo((y.torch.transform.position - cam).sqrMagnitude)); int max = PostFx.quality == 0 ? 2 : 5; while (folkL.Count < max) { var l = new GameObject("house light").AddComponent<Light>(); l.transform.SetParent(transform, false); l.type = LightType.Point; l.shadows = LightShadows.None; l.renderMode = LightRenderMode.ForcePixel; l.range = 10; l.color = new Color(1, .62f, .28f); folkL.Add(l); } for (int i = 0; i < folkL.Count; i++) { bool on = i < max && i < byNear.Count; folkL[i].enabled = on; if (on) { folkL[i].transform.position = byNear[i].torch.transform.TransformPoint(new Vector3(0, .9f, .45f)); folkL[i].intensity = 1.9f * (1 - Env.DayK) * (.92f + .08f * Mathf.Sin(Time.time * 9 + i * 2)); } }
        }

        // ---------------- inside the tent
        public Transform tentAt; Transform shelfAt; int shelfN = -1; public static readonly Vector3 BedAt = new Vector3(-2.5f, .5f, -1.4f), ChestAt = new Vector3(2.75f, .6f, -.9f); GameObject chestHeap;
        void Furnish() { var s = Model.Make("shelf", tentAt); s.transform.localPosition = new Vector3(-.62f, 0, -2.45f); shelfAt = s.transform; shelfN = -1; chestHeap = new GameObject("chest sand"); chestHeap.transform.SetParent(tentAt, false); chestHeap.transform.localPosition = new Vector3(2.75f, .93f, -.85f); chestHeap.AddComponent<MeshFilter>().sharedMesh = Lump(1, 1, 8); chestHeap.AddComponent<MeshRenderer>().sharedMaterial = Mats.Get("sand"); }
        /// <summary>The finds of the crew stand on the shelf: relics on the boards, golden masks on top.</summary>
        void Shelf() { if (!shelfAt) return; chestHeap.SetActive(w.chest > 0); float k = w.chest / (float)World.ChestMax; chestHeap.transform.localScale = new Vector3(.33f, .06f + .32f * k, .25f); int n = Mathf.Min(12, w.relics) + 100 * Mathf.Min(3, w.golds); if (n == shelfN) return; shelfN = n; for (int i = shelfAt.childCount - 1; i >= 0; i--) if (shelfAt.GetChild(i).name == "find") Destroy(shelfAt.GetChild(i).gameObject); void Put(string m, Vector3 p, float s, float yw) { var q = Model.Make(m, shelfAt); q.name = "find"; q.transform.localPosition = p; q.transform.localScale = Vector3.one * s; q.transform.localRotation = Quaternion.Euler(0, yw, 0); } for (int i = 0; i < n % 100; i++) Put("find_relic", new Vector3(-.78f + i % 4 * .52f, new[] { 1.325f, .745f, .145f }[i / 4], .02f), .58f, i * 40); for (int i = 0; i < n / 100; i++) Put("find_gold", new Vector3((i - (n / 100 - 1) * .5f) * .62f, 1.905f, .02f), .62f, 0); }

        // ---------------- the giant digger
        class TitanView { public Model m; public float arm, tip, spin, y; public Vector3 pos; public Quaternion rot; } readonly Dictionary<int, TitanView> titans = new Dictionary<int, TitanView>();
        void Titans(float dt)
        {
            gone.Clear(); foreach (int k in titans.Keys) if (!w.cars.Exists(c => c.id == k)) gone.Add(k); foreach (int k in gone) { Destroy(titans[k].m.gameObject); titans.Remove(k); }
            foreach (var c in w.cars)
            {
                if (c.kind != VKind.Titan) continue; if (!titans.TryGetValue(c.id, out var v)) { v = titans[c.id] = new TitanView { m = Model.Make("titan", transform), pos = new Vector3(c.x, w.f.Height(c.x, c.z), c.z), rot = Quaternion.Euler(0, c.yaw, 0) }; v.m.P("wheel").SetParent(v.m.P("arm"), true); v.m.P("arm").SetParent(v.m.P("turret"), true); }
                float s = Mathf.Sin(c.yaw * Mathf.Deg2Rad), q = Mathf.Cos(c.yaw * Mathf.Deg2Rad); float H(float a, float b) => w.f.Height(c.x + s * a + q * b, c.z + q * a - s * b); float f = Mathf.Max(H(4, 3.3f), H(4, -3.3f)), k2 = Mathf.Max(H(-4, 3.3f), H(-4, -3.3f)), l = Mathf.Max(H(3, -3.3f), H(-3, -3.3f)), r = Mathf.Max(H(3, 3.3f), H(-3, 3.3f)); var to = new Vector3(c.x, (f + k2) * .5f, c.z); v.pos = (to - v.pos).sqrMagnitude > 200 ? to : Vector3.Lerp(v.pos, to, 1 - Mathf.Exp(-dt * 2.5f)); v.rot = Quaternion.Slerp(v.rot, Quaternion.Euler(Mathf.Clamp(-Mathf.Atan2(f - k2, 8) * Mathf.Rad2Deg, -9, 9), c.yaw, Mathf.Clamp(Mathf.Atan2(r - l, 6.6f) * Mathf.Rad2Deg, -7, 7)), 1 - Mathf.Exp(-dt * 1.5f)); v.m.transform.SetPositionAndRotation(v.pos + Vector3.up * Mathf.Sin(Time.time * 41) * .004f, v.rot);
                bool dig = c.busy == 1; v.arm = Mathf.Lerp(v.arm, c.steer, 1 - Mathf.Exp(-dt * 2)); v.m.P("turret").localRotation = Quaternion.Euler(0, v.arm, 0); var wh = v.m.P("wheel"); var arm = v.m.P("arm"); var hub = wh.position; float ground = w.f.Height(hub.x, hub.z) + (dig ? 2.3f : 3.6f); v.tip = Mathf.Clamp(v.tip + Mathf.Clamp((hub.y - ground) * 4, -8, 8) * dt, -16, 20); arm.localRotation = Quaternion.Euler(v.tip, 0, 0); v.spin = Mathf.MoveTowards(v.spin, dig ? 52 : 6, dt * 18); wh.Rotate(v.spin * dt, 0, 0, Space.Self);
                float cd = (hub - Game.I.cam.transform.position).sqrMagnitude; if (cd > 160 * 160) continue; if (dig) { if (Random.value < dt * 16) dust.Puff(hub + Random.insideUnitSphere * 1.6f + Vector3.down * 1.6f, 3.2f, 1, 1.1f); if (cd < 3600 && Random.value < dt * 40) dust.Grains(hub + new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 2.4f), Random.Range(-1f, 1f)), 14, 1.6f, Vector3.down, .9f); } if (c.speed > .3f && Random.value < dt * 9) dust.Puff(v.pos + v.rot * new Vector3(Random.value < .5f ? 3.3f : -3.3f, .3f, Random.Range(-4.5f, 4.5f)), 1.8f, 1, .5f); if (Random.value < dt * 7) dust.Smoke(v.m.P("turret").TransformPoint(new Vector3(Random.value < .5f ? 1.2f : -1.2f, 4.5f, -2.7f)));
            }
        }
        /// <summary>Is a point inside the tracks or the body of a giant digger?</summary>
        public bool InTitan(Vector3 p) { foreach (var v in titans.Values) { var l = Quaternion.Inverse(v.rot) * (p - v.pos); if (Mathf.Abs(l.x) < 4.2f && Mathf.Abs(l.z) < 5.7f && l.y < 7) return true; } return false; }

        void Tick6(Vector3 cam, float dt) { Front(cam); TombTick(dt); People(cam, dt); Titans(dt); if (tentAt && Time.frameCount % 20 == 0) Shelf(); }
        void End6() { foreach (var d in folk.Values) { Destroy(d.a.gameObject); Destroy(d.torch); } folk.Clear(); foreach (var l in folkL) l.enabled = false; foreach (var v in titans.Values) Destroy(v.m.gameObject); titans.Clear(); if (front) front.SetActive(false); tentAt = shelfAt = null; traps.Clear(); torches.Clear(); }
    }
}
