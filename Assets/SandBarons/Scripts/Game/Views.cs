using System.Collections.Generic; using UnityEngine; using UnityEngine.Rendering;
namespace SandBarons
{
    /// <summary>Draws the state of the world: machines, loads on belts, worms, finds, the other players, dust.</summary>
    public partial class Views : MonoBehaviour
    {
        public World w; public float beltFrac; readonly Dictionary<int, BView> b = new Dictionary<int, BView>(); readonly Dictionary<int, WormView> worms = new Dictionary<int, WormView>(); readonly Dictionary<int, Avatar> av = new Dictionary<int, Avatar>(); Model[] finds; GameObject grain; readonly List<GameObject> scenery = new List<GameObject>();
        class BView { public int aged = -1, rot, lv, was3, was0; public float exhaust; public Transform[] scoop; public float born = 1, yawV, baseY;  public Building b; public Model m; public float spin, pow, shot, fly; public Vector3 aim, rest; public bool set; public int lampOn = -1; public float silt, lies, heapIn; public Transform heap; public Model extra; public BeltShape shape; public MeshRenderer[] all; public int before, after, beforeAt = -1, phase; }
        /// <summary>How high each machine stands, in the order of BKind. New17 checks that none is missing.</summary>
        public static readonly float[] Solid = { .4f, .8f, .36f, 2.1f, 1.25f, 2.6f, 1.5f, 1.9f, 3.9f, 4f, .34f, 2.2f, 1.6f, 4.4f, 1.05f, .37f, .52f, 1.7f, 2.1f, 2.6f, 1.7f, .42f, 1.35f, 3.4f, 1.75f, .36f, 4.2f };
        static string ModelName(BKind k) => k.ToString().ToLower();
        Dust dust; Mesh[] im; Material[] mm; readonly List<Matrix4x4>[] inst = { null, new List<Matrix4x4>(), new List<Matrix4x4>(), new List<Matrix4x4>() }; readonly Matrix4x4[] buf = new Matrix4x4[1023];

        static Mesh Lump(float r, float h, int seed)
        {
            var v = new List<Vector3>(); var t = new List<int>(); int A = 12, R = 5; v.Add(new Vector3(0, h, 0));
            for (int j = 1; j <= R; j++) for (int i = 0; i < A; i++) { float a = i * Mathf.PI * 2 / A, k = j / (float)R, n = 1 + .34f * (Mathf.PerlinNoise(i * .9f + seed, j * .7f) - .5f) * 2; v.Add(new Vector3(Mathf.Cos(a) * r * k * n, h * (1 - k * k * (.55f + .45f * k)) * (1 + .5f * (Mathf.PerlinNoise(i * 1.7f + seed, j * 1.3f + 5) - .5f) * (k < 1 ? 1 : 0)), Mathf.Sin(a) * r * k * n)); }
            for (int i = 0; i < A; i++) { t.Add(0); t.Add(1 + (i + 1) % A); t.Add(1 + i); for (int j = 0; j < R - 1; j++) { int a = 1 + j * A + i, c = 1 + j * A + (i + 1) % A; t.Add(a); t.Add(c); t.Add(a + A); t.Add(c); t.Add(c + A); t.Add(a + A); } }
            var m = new Mesh(); m.SetVertices(v); m.SetTriangles(t, 0); var c0 = new Color32[v.Count]; for (int i = 0; i < c0.Length; i++) c0[i] = new Color32(255, 0, 0, 255); m.colors32 = c0; m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }
        /// <summary>A turned shape: radius and height pairs.</summary>
        public static Mesh Turn(params float[] p)
        {
            var v = new List<Vector3>(); var t = new List<int>(); const int A = 18; for (int j = 0; j + 3 < p.Length; j += 2) { int o = v.Count; for (int i = 0; i <= A; i++) { float a = i * Mathf.PI * 2 / A; v.Add(new Vector3(Mathf.Cos(a) * p[j], p[j + 1], Mathf.Sin(a) * p[j])); v.Add(new Vector3(Mathf.Cos(a) * p[j + 2], p[j + 3], Mathf.Sin(a) * p[j + 2])); } for (int i = 0; i < A; i++) { int q = o + i * 2; t.Add(q); t.Add(q + 1); t.Add(q + 2); t.Add(q + 2); t.Add(q + 1); t.Add(q + 3); } }
            var m = new Mesh(); m.SetVertices(v); m.SetTriangles(t, 0); var c = new Color32[v.Count]; for (int i = 0; i < c.Length; i++) c[i] = new Color32(255, 0, 0, 255); m.colors32 = c; m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }
        static Mesh Pane()
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube); var s = g.GetComponent<MeshFilter>().sharedMesh; var m = new Mesh(); var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>(); foreach (float y in new[] { .02f, .055f, .09f }) { int o = v.Count; foreach (var p in s.vertices) v.Add(new Vector3(p.x * .4f, y + p.y * .022f, p.z * .19f)); n.AddRange(s.normals); foreach (int i in s.triangles) t.Add(i + o); }
            m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0); var c = new Color32[v.Count]; for (int i = 0; i < c.Length; i++) c[i] = new Color32(255, 0, 0, 255); m.colors32 = c; Destroy(g); return m;
        }

        public void Begin(World world)
        {
            End(); w = world; if (Game.I && Game.I.cam) Model.Reach(Game.I.cam, Env.sun, Mathf.Clamp(PostFx.quality, 0, 3)); if (!dust) dust = gameObject.AddComponent<Dust>(); if (im == null) { im = new[] { null, Lump(.25f, .13f, 1), Lump(.25f, .13f, 4), Lump(.25f, .13f, 7) }; mm = new[] { null, Mats.Get("sand"), Mats.Get("redsand"), Mats.Get("blacksand") }; foreach (var m in mm) if (m) m.enableInstancing = true; }
            filled = false; finds = new Model[w.finds.Count]; for (int i = 0; i < finds.Length; i++) if (!w.finds[i].taken) MakeFind(i); foreach (var c in w.caves) { if (c.pyr) continue; var m = Model.Make(c.hull ? "shiphatch" : c.tomb ? "tombmouth" : "cavemouth", transform); m.transform.position = new Vector3(c.x, c.y, c.z); m.transform.rotation = Quaternion.Euler(0, c.yaw, 0); m.name = "city"; scenery.Add(m.gameObject); }
            Tent();
            Lands(new System.Random(w.f.Seed + 11)); Wreckage(); Monument();
        }
        void MakeFind(int i)
        {
            var q = w.finds[i]; bool deep = World.Below(q.y); var m = finds[i] = Model.Make(q.kind == FindKind.Crystal ? "find_crystal" : q.kind == FindKind.Crate ? "find_crate" : q.kind == FindKind.Gem ? "find_gem" : q.kind == FindKind.Egg ? "find_egg" : q.kind == FindKind.Piece ? "find_piece" : q.kind == FindKind.Key ? "find_key" : q.kind == FindKind.Pearl ? "find_pearl" : q.kind == FindKind.Page ? "find_page" : q.kind == FindKind.Seal ? "find_seal" : q.kind == FindKind.Crown ? "find_crown" : q.kind == FindKind.Gold ? w.CaveAt(q.x, q.z)?.hull == true && deep ? "find_chest" : "find_gold" : "find_relic", transform); m.transform.position = new Vector3(q.x, q.y - (q.kind == FindKind.Gold ? 0 : q.kind == FindKind.Piece ? .10f : deep ? q.kind == FindKind.Relic ? .16f : .12f : q.kind == FindKind.Crystal ? .42f : q.kind == FindKind.Crate ? .47f : .52f), q.z); m.transform.rotation = q.kind == FindKind.Gold ? Quaternion.Euler(0, (w.CaveAt(q.x, q.z)?.Dir ?? 0) + 180, 0) : Quaternion.Euler(deep ? 0 : q.kind == FindKind.Relic ? 14 : 5, i * 77, deep ? 0 : 6); m.gameObject.SetActive(false);
        }
        public void End() { End16(); EndStands(); End15(); End11(); End10(); End9(); End4(); End5(); End6(); End7(); End8(); foreach (var v in trains.Values) KillTrack(v); trains.Clear(); if (caveGo) { Destroy(caveGo); Destroy(caveM); caveGo = null; } cave = null; foreach (var l in caveL) l.enabled = false; foreach (var v in b.Values) { Destroy(v.m.gameObject); if (v.extra) Destroy(v.extra.gameObject); } b.Clear(); sit.Clear(); foreach (var v in cars.Values) Destroy(v.m.gameObject); cars.Clear(); foreach (var v in worms.Values) v.Kill(); worms.Clear(); foreach (var a in av.Values) Destroy(a.gameObject); av.Clear(); if (finds != null) foreach (var m in finds) if (m) Destroy(m.gameObject); finds = null; if (grain) { Destroy(grain); grain = null; } foreach (var g in scenery) Destroy(g); scenery.Clear(); w = null; }

        public static void Pose(World w, Building o, Transform t)
        {
            float a = o.rot * 90; Vector3 p = new Vector3(o.CX, o.y, o.CZ);
            t.SetPositionAndRotation(p, Quaternion.Euler(0, a, 0));
        }
        /// <summary>Nothing that lies about in the desert is near.</summary>
        public bool Room(float x, float z, float r) { foreach (var g in scenery) if (g && (new Vector2(g.transform.position.x - x, g.transform.position.z - z)).sqrMagnitude < r * r) return false; return true; }
        readonly List<int> gone = new List<int>(); float slow; bool filled;
        public void Tick(float dt, Vector3 cam, int me)
        {
            if (w == null) return; if (bandPace != w.BeltPace) { bandPace = w.BeltPace; Mats.Get("band").SetFloat("_Scroll", .25f / w.BeltStep); } stepped = beltFrac < lastFrac; lastFrac = beltFrac; slow -= dt; bool s = slow < 0; if (s) slow = .25f;
            foreach (var o in w.list) if (!b.ContainsKey(o.id)) Raise(o, filled ? 0 : 1); if (s || seenLayout != w.layout) Changed();
            filled = true; gone.Clear(); foreach (var k in b.Keys) if (!w.byId.ContainsKey(k)) gone.Add(k); foreach (int k in gone) { Destroy(b[k].m.gameObject); if (b[k].extra) Destroy(b[k].extra.gameObject); b.Remove(k); }
            for (int i = 1; i < Rules.Items; i++) inst[i].Clear(); Cars(dt, me); Trains(dt); Lamps(cam, dt); Cavern(cam, dt); Robots(dt); Bolts(dt); Oasis(cam, dt); Stones(cam, dt); bool fresh = seenLayout != w.layout; seenLayout = w.layout; beltTurn = (beltTurn + 1) & 7;
            foreach (var v in b.Values)
            {
                if (w.byId.TryGetValue(v.b.id, out var cur)) v.b = cur; var o = v.b; float d4 = dt; if (o.kind != BKind.Belt && (o.CX - cam.x) * (o.CX - cam.x) + (o.CZ - cam.z) * (o.CZ - cam.z) > 12100 && v.born >= 1 && o.kind != BKind.Filter) { if ((o.id + Time.frameCount & 3) != 0) { if (s) Silted(v); continue; } d4 = Mathf.Min(dt * 4, .4f); } else if (o.kind != BKind.Belt && o.kind != BKind.Filter && v.born >= 1 && (o.CX - cam.x) * (o.CX - cam.x) + (o.CZ - cam.z) * (o.CZ - cam.z) > 3000) { if ((o.id + Time.frameCount & 1) != 0) { if (s) Silted(v); continue; } d4 = Mathf.Min(dt * 2, .2f); } if (o.kind == BKind.Belt) { if (fresh || (o.id & 7) == beltTurn) PoseBelt(v); Belt(v, cam); Pour(v, cam); continue; } if (o.kind == BKind.Digger) Crawl(v, d4); else if (s) Pose(w, o, v.m.transform);
                v.pow = Mathf.MoveTowards(v.pow, o.on ? Mathf.Clamp01(w.PowerRatio) * World.Clear(o) : 0, d4 * 1.5f); if (s) Silted(v); v.spin += d4 * v.pow; if (v.born < 1) Rise(v, d4); More(v, d4); if (!o.broken) Animate(v, d4); Alive(v, cam, d4);
            }
            if (s) Stilts(); Mouths(dt); Streams(); for (int i = 1; i < Rules.Items; i++) for (int k = 0; k < inst[i].Count; k += 1023) { int n = Mathf.Min(1023, inst[i].Count - k); inst[i].CopyTo(k, buf, 0, n); Graphics.DrawMeshInstanced(im[i], 0, mm[i], buf, n, null, ShadowCastingMode.On, true); }
            if (finds != null && w.finds.Count > finds.Length) { var g = w.finds[w.finds.Count - 1]; if (!g.taken && !grain) { grain = new GameObject("the last grain"); grain.transform.SetParent(transform, false); grain.transform.position = new Vector3(g.x, g.y + .05f, g.z); grain.AddComponent<MeshFilter>().sharedMesh = Lump(.07f, .11f, 3); var gm = new Material(Mats.Get("gold")); gm.SetColor("_Emit", new Color(1, .7f, .25f, 5)); grain.AddComponent<MeshRenderer>().sharedMaterial = gm; var gl = grain.AddComponent<Light>(); gl.range = 9; gl.intensity = 2.5f; gl.color = new Color(1, .75f, .35f); } if (g.taken && grain) { Destroy(grain); grain = null; } if (grain) { grain.transform.Rotate(0, dt * 50, 0); if (Random.value < dt * 9) dust.Spark(grain.transform.position); } }
            if (s && finds != null) Sink(); for (int i = 1; i < 4; i++) mm[i].SetColor("_Emit", new Color(mm[i].color.r, mm[i].color.g, mm[i].color.b, .16f * (1 - Env.DayK))); if (s && finds != null) for (int i = 0; i < finds.Length; i++) { var q = w.finds[i]; if (!finds[i]) { if (q.kind == FindKind.Egg && !q.taken) MakeFind(i); continue; } if (q.taken) { Destroy(finds[i].gameObject); finds[i] = null; } else finds[i].gameObject.SetActive(World.Below(q.y) ? cave != null && cave.In(q.x, q.z) : w.f.Height(q.x, q.z) < q.y + .7f); }
            foreach (var o in w.worms) if (!worms.ContainsKey(o.id)) worms[o.id] = new WormView(transform, o, dust); gone.Clear(); foreach (var k in worms.Keys) if (!w.worms.Exists(o => o.id == k)) gone.Add(k); foreach (int k in gone) { worms[k].Kill(); worms.Remove(k); } foreach (var o in w.worms) worms[o.id].Tick(o, dt, w.f);
            foreach (var p in w.players.Values) if ((p.id != me || p.ride != 0 || Shown(p.veh) || Self(p)) && !av.ContainsKey(p.id)) { var a = new GameObject("player " + p.name).AddComponent<Avatar>(); a.transform.SetParent(transform, false); a.w = w; a.dust = dust; a.Init(p); av[p.id] = a; } gone.Clear(); foreach (var k in av.Keys) if (!w.players.ContainsKey(k) || k == me && w.players[k].ride == 0 && !Shown(w.players[k].veh) && !Self(w.players[k])) gone.Add(k); foreach (int k in gone) { Destroy(av[k].gameObject); av.Remove(k); } foreach (var a in av.Values) { a.p = w.players[a.p.id]; a.seat = a.p.ride != 0 && worms.TryGetValue(a.p.ride, out var wv) ? wv.Seat : a.p.veh < 0 ? TrainSeat(a.p) : a.p.veh == World.BoatId ? BoatSeat(a.p) : null; a.Tick(dt); }
            dust.Wind(cam, w.f); DrawLinks(); TentTick(); Slides(cam, dt); PrintsTick(cam, dt); Tick6(cam, dt); Tick7(cam, dt); Tick8(cam, dt); Tick10(cam, dt); Tick11(cam, dt); Tick14(cam, dt); Tick15(cam, dt); Tick16(cam, dt); Humps(cam, dt); foreach (var a in av.Values) { bool cl = ClimbTick(a, dt); a.gameObject.SetActive(a.p.id == me && Self(a.p) ? Game.I.ctl.Outside || InGlass : cl || a.p.veh <= 0 || a.p.veh == World.BoatId && !(a.p.id == me && Game.I.ctl.Inside)); }
        }
        /// <summary>A new machine comes up out of the sand and settles.</summary>
        void Rise(BView v, float dt)
        {
            if (v.born == 0) dust.Puff(v.m.transform.position + Vector3.up * .2f, .7f + .35f * v.b.Def.w, 6 + 3 * v.b.Def.w, .7f); v.born = Mathf.Min(1, v.born + dt / .55f); if (v.b.kind == BKind.Tree) return; float t = v.born, q = t - 1, e = 1 + 2.4f * q * q * q + 1.4f * q * q; v.m.transform.localScale = v.born >= 1 ? Vector3.one : new Vector3(1 + (1 - e) * .10f, Mathf.Max(.05f, e), 1 + (1 - e) * .10f);
        }
        static readonly Vector3 Boom = new Vector3(0, -.43f, 2.2f).normalized;
        /// <summary>The wheel is where the sand is taken: the arm comes down to it and slides out when it has to reach further.</summary>
        static float turretY(BView v, Transform t) { if (v.baseY == 0) v.baseY = t.localPosition.y; return v.baseY; }
        static readonly string[] St = { "", "st1", "st2", "st3" }; static readonly int[] Ways = { -90, 0, 90 };
        void DigArm(BView v, float dt)
        {
            var o = v.b; var m = v.m; var t = m.P("turret"); var arm = m.P("arm"); var wh = m.P("wheel"); if (arm.parent != t) { arm.SetParent(t, true); wh.SetParent(arm, true); for (int i = 1; i < 4; i++) m.P(St[i]).SetParent(arm, true); v.rest = wh.localPosition; v.shot = .5f; }
            if (o.turn >= 0) { float r = Mathf.Max(3.2f, o.fed * .1f); var q = Quaternion.Euler(0, o.turn - o.rot * 90 - Mathf.Asin(.3f / r) * Mathf.Rad2Deg, 0); bool there = Quaternion.Angle(t.localRotation, q) < 12; { float yw = t.localEulerAngles.y; yw = Mathf.SmoothDampAngle(yw, q.eulerAngles.y, ref v.yawV, .45f, 48 * Mathf.Max(.02f, v.pow), Mathf.Max(dt, 1e-4f)); t.localRotation = Quaternion.Euler(0, yw, 0); } t.localPosition = new Vector3(t.localPosition.x, turretY(v, t) + Mathf.Sin(v.spin * 61) * .004f * v.pow, t.localPosition.z); v.shot = Mathf.MoveTowards(v.shot, there ? r - 2.7f + .22f * Mathf.Sin(v.spin * 1.3f) : Mathf.Min(v.shot, r - 2.7f), dt * 1.1f * Mathf.Max(.2f, v.pow)); }
            for (int i = 1; i < 4; i++) m.P(St[i]).localPosition = Boom * (v.shot * i / 3); wh.localPosition = v.rest + Boom * v.shot; float len = v.rest.magnitude + v.shot; var p = wh.position; float ground = w.f.Height(p.x, p.z) + .42f, down = Mathf.Asin(Mathf.Clamp((arm.position.y - ground) / len, -.5f, .8f)) * Mathf.Rad2Deg - 11; if (!o.on) down = -6; v.fly = Mathf.Lerp(v.fly, down, 1 - Mathf.Exp(-dt * 2.5f)); arm.localRotation = Quaternion.Euler(v.fly, 0, 0);
            { var fn = m.P("fan"); if (fn.parent != t) { fn.SetParent(t, true); m.P("flap").SetParent(t, true); } fn.Rotate(0, dt * 1300 * v.pow, 0, Space.Self); m.P("flap").localRotation = Quaternion.Euler(-v.pow * (24 + 20 * Mathf.PerlinNoise(Time.time * 13, o.id)), 0, 0); }
            Buckets(v, wh, arm); wh.Rotate(dt * 200 * v.pow, 0, 0, Space.Self); if (v.pow < .3f || (p - Game.I.cam.transform.position).sqrMagnitude > 2500) return; if (Random.value < dt * 5) dust.Puff(p + Vector3.down * .3f, .5f, 1, .3f); if (Random.value < dt * 22) dust.Grains(p + t.forward * .5f + Vector3.up * .15f, 8, 1.1f, Vector3.up * .6f - t.forward, .18f);
        }
        /// <summary>A digger that moves on rolls there, it does not jump.</summary>
        void Crawl(BView v, float dt) { var o = v.b; var t = v.m.transform; var to = new Vector3(o.CX, o.y, o.CZ); var was = t.position; if ((to - was).sqrMagnitude > 9) { t.position = to; return; } var mv = Vector3.MoveTowards(was, new Vector3(to.x, was.y, to.z), dt * 1.1f); mv.y = Mathf.Lerp(was.y, to.y, 1 - Mathf.Exp(-dt * 6)); t.position = mv; if (o.cargo > 0 && v.pow > .3f && Random.value < dt * 14) dust.Puff(was + t.right * (Random.value < .5f ? 1.1f : -1.1f) + Vector3.up * .15f, .7f, 1, .4f); }
        void Animate(BView v, float dt)
        {
            var o = v.b; var m = v.m;
            switch (o.kind)
            {
                case BKind.Funnel: Derrick(v, dt); break; case BKind.WormDock: if (!v.set) { v.set = true; Sides(o, m); } break; case BKind.Charge: Fuses(v, dt); break;
                case BKind.Digger:
                    DigArm(v, dt); break;
                case BKind.Garage: Wash(v, dt); break; case BKind.Turbine: m.P("cups").Rotate(0, dt * (160 + 900 * Env.Wind + 1400 * Env.Storm), 0, Space.Self); m.P("rotor").Rotate(0, 0, dt * (95 + 190 * Env.Storm), Space.Self); break;
                case BKind.Tree: { float k = .18f + .82f * Mathf.SmoothStep(0, 1, o.fed / 100f); m.transform.localScale = Vector3.one * k; m.transform.rotation = Quaternion.Euler(Mathf.Sin(Time.time * 1.7f + o.x) * (.5f + 3.5f * Env.Storm) + 4 * Env.Storm, o.id * 77, Mathf.Sin(Time.time * 1.3f + o.z) * (.5f + 3 * Env.Storm)); break; }
                case BKind.Blower: m.P("fan").Rotate(0, 0, dt * 900 * v.pow, Space.Self); if (v.pow > .4f && Random.value < dt * 14) dust.Puff(m.transform.TransformPoint(new Vector3(Random.Range(-.5f, .5f), 1.4f + Random.Range(-.4f, .4f), 1.3f)) , .7f, 1, .5f); break;
                case BKind.Thumper:
                {
                    // lifted slowly, held for a moment, then it falls by its own weight
                    float t = v.spin * .9f % 1, h = t < .66f ? Mathf.SmoothStep(0, 1, t / .66f) : t < .78f ? 1 : 1 - Mathf.Pow((t - .78f) / .12f, 2); if (t > .9f) h = .05f * Mathf.Abs(Mathf.Sin((t - .9f) * 31.4f)) * (1 - t) * 10; m.P("hammer").localPosition = new Vector3(0, 1f + 1.6f * Mathf.Clamp01(h) * v.pow, 0);
                    if (v.pow > .5f && t >= .9f && v.fly < .9f) { var c = m.transform.position; for (int i = 0; i < 12; i++) { float a = i * .5236f; dust.Puff(c + new Vector3(Mathf.Sin(a), .08f, Mathf.Cos(a)) * 1.3f, .9f, 1, .5f); } dust.Grains(c + Vector3.up * .1f, 40, 2.2f, Vector3.up, 1f); Game.I.ctl.Shake((c - Game.I.cam.transform.position).magnitude); } v.fly = t; break;
                }
                case BKind.Silo: { float fk = Mathf.Clamp01((float)o.Total / World.Cap(o)); var wt = m.P("weight"); var wp = wt.localPosition; wp.y = Mathf.MoveTowards(wp.y, .42f + 2.6f * fk, dt * .5f); wt.localPosition = wp; m.P("vent").Rotate(0, dt * (40 + 240 * Env.Wind), 0, Space.Self); } m.P("gauge").localScale = new Vector3(1, Mathf.Max(.01f, (float)o.Total / World.Cap(o)), 1); break;
                case BKind.Splitter: { var t = m.P("arm"); t.localRotation = Quaternion.Slerp(t.localRotation, Quaternion.Euler(0, Ways[o.turn % 3], 0), 1 - Mathf.Exp(-dt * 16)); break; }   // points where the last load went
                case BKind.Filter: { var t = m.P("arm"); bool side = o.cargo > 0 && o.outCount > 0 && (int)o.outItem != o.cargo; t.localRotation = Quaternion.RotateTowards(t.localRotation, Quaternion.Euler(0, side ? o.turn == 0 ? 90 : -90 : 0, 0), dt * 720); if (o.cargo > 0 && (m.transform.position - Game.I.cam.transform.position).sqrMagnitude < 2500) inst[o.cargo].Add(Matrix4x4.TRS(m.transform.position + Vector3.up * (1.22f + .03f * Mathf.Sin(Time.time * 2)), Quaternion.Euler(0, Time.time * 40, 0), Vector3.one * 1.15f)); break; }   // the chosen material floats above it
                case BKind.Well: m.P("beam").localRotation = Quaternion.Euler(Mathf.Sin(v.spin * 1.6f) * 11, 0, 0); m.P("splash").gameObject.SetActive(v.pow > .2f); break;
                case BKind.Harpoon: Guns(v, dt); break;
                case BKind.Tunnel: { var t = m.P("fill"); float k = Mathf.Clamp01(o.Total / 60f); t.gameObject.SetActive(k > .02f); t.localScale = new Vector3(1, .3f + k, 1); break; } case BKind.Cable: { float k = Mathf.Clamp01(o.Total / (float)World.Cap(o)); var t = m.P("fill"); t.gameObject.SetActive(k > .01f); t.localScale = new Vector3(.75f + .25f * k, 1, .75f + .25f * k); t.localPosition = new Vector3(0, .56f + .52f * k, 0); break; }
                case BKind.Station: if (w.TrackOf(o.id) == null) m.P("fill").gameObject.SetActive(false); break;
                case BKind.Solar: { var d = m.transform.InverseTransformDirection(Env.SunDir); var q = d.y < .04f ? Quaternion.Euler(-28, 0, 0) : Quaternion.Euler(0, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0) * Quaternion.Euler(Mathf.Clamp(Mathf.Acos(Mathf.Clamp01(d.y)) * Mathf.Rad2Deg - 28.6f, -28, 32), 0, 0); m.P("panel").localRotation = Quaternion.RotateTowards(m.P("panel").localRotation, q, dt * 14); break; }
                case BKind.Outpost: m.P("dish").localRotation = Quaternion.Euler(0, Mathf.Sin(Time.time * .13f + o.id) * 110, 0); break;
            }
        }
        /// <summary>Grains that fly from the ground into the vacuum.</summary>
        /// <summary>Do I walk about with the camera behind me?</summary>
        static bool Self(Player p) => Game.I.playing && (Game.I.ctl.Behind || InGlass) && p.id == Game.I.myId && p.veh == 0 && p.ride == 0;
        public void Suck(Vector3 from, Vector3 to) => dust.Suck(from, to); public void Emote(int id, int what) { if (av.TryGetValue(id, out var a)) { a.emote = what; a.emoteT = what == 2 ? 2.6f : 3.6f; } }
        public void Puff(Vector3 p, float size, int n, float up) => dust.Puff(p, size, n, up); public void Grains(Vector3 p, int n, float speed, Vector3 dir, float wide = .06f) => dust.Grains(p, n, speed, dir, wide);
    }

    public partial class Dust : MonoBehaviour
    {
        ParticleSystem ps, smoke, wind, bits, fire; static Texture2D tex;
        static ParticleSystem Make(Transform t, string n, float grav, int max)
        {
            var g = new GameObject(n); g.transform.SetParent(t, false); var p = g.AddComponent<ParticleSystem>(); p.Stop(); var m = p.main; m.playOnAwake = false; m.loop = true; m.simulationSpace = ParticleSystemSimulationSpace.World; m.gravityModifier = grav; m.maxParticles = max; var e = p.emission; e.enabled = false; var sh = p.shape; sh.enabled = false;
            var c = p.colorOverLifetime; c.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .12f), new GradientAlphaKey(.6f, .5f), new GradientAlphaKey(0, 1) }); c.color = gr; var s = p.sizeOverLifetime; s.enabled = true; s.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, .45f, 1, 1.6f)); var ro = p.rotationOverLifetime; ro.enabled = true; ro.z = new ParticleSystem.MinMaxCurve(-.4f, .4f);
            if (!tex) { tex = new Texture2D(64, 64, TextureFormat.RGBA32, true); for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) { float dx = x / 31.5f - 1, dy = y / 31.5f - 1, r = Mathf.Sqrt(dx * dx + dy * dy), nn = Mathf.PerlinNoise(x * .09f, y * .09f) * .6f + Mathf.PerlinNoise(x * .2f + 9, y * .2f) * .4f; float a = Mathf.Clamp01((1 - r) * 1.5f) * Mathf.Clamp01(nn * 2.2f - .35f - r * .35f); tex.SetPixel(x, y, new Color(1, 1, 1, a)); } tex.Apply(); }
            var re = g.GetComponent<ParticleSystemRenderer>(); re.sharedMaterial = new Material(Resources.Load<Shader>("Shaders/Dust")) { mainTexture = tex }; re.shadowCastingMode = ShadowCastingMode.Off; p.Play(); return p;
        }
        void Awake() { ps = Make(transform, "dust", .09f, 900); smoke = Make(transform, "smoke", -.05f, 700); wind = Make(transform, "wind", 0, 1200); bits = Make(transform, "grains", 1, 2200); var so = bits.sizeOverLifetime; so.enabled = false; var co = bits.colorOverLifetime; co.enabled = false; var dot = new Texture2D(16, 16, TextureFormat.RGBA32, true); for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++) { float a = x / 7.5f - 1, b = y / 7.5f - 1, r = Mathf.Sqrt(a * a + b * b), l = 1.05f - .35f * (a * .5f - b * .7f + .5f); dot.SetPixel(x, y, new Color(l, l, l, Mathf.Clamp01((1 - r) * 5))); } dot.Apply(); var bm = new Material(Resources.Load<Shader>("Shaders/Dust")) { mainTexture = dot }; bm.SetFloat("_Soft", .01f); bits.GetComponent<ParticleSystemRenderer>().sharedMaterial = bm; fire = Make(transform, "fire", .28f, 9000); var fm = new Material(bm); fm.SetFloat("_Power", 7); fire.GetComponent<ParticleSystemRenderer>().sharedMaterial = fm; var sf = fire.sizeOverLifetime; sf.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, 1, 1, .15f)); var dr = fire.limitVelocityOverLifetime; dr.enabled = true; dr.dampen = .06f; dr.limit = 1.5f; }
        /// <summary>Single grains that fly and fall.</summary>
        public void Grains(Vector3 p, int n, float speed, Vector3 dir, float wide = .06f)
        {
            if (PostFx.quality == 0) n /= 3; else if (PostFx.quality > 2) n = n * 8 / 5; for (int i = 0; i < n; i++) { var r = Random.insideUnitSphere; float k = Random.value, b = Random.Range(.75f, 1.2f) * Mathf.Lerp(.22f, 1, Env.DayK); var c = k < .14f ? new Color(.95f, .92f, .86f) : k < .26f ? new Color(.40f, .27f, .18f) : new Color(.86f, .60f, .36f); c *= b; c.a = 1; bits.Emit(new ParticleSystem.EmitParams { position = p + r * wide, velocity = dir * speed * Random.Range(.5f, 1.1f) + r * speed * .45f, startSize = Random.Range(.006f, .016f), startLifetime = Random.Range(.35f, .8f), startColor = c }, 1); }
        }
        /// <summary>A load that falls: grains of its own colour, and clods between them.</summary>
        public void Fall(Vector3 p, Color col, int n, Vector3 v)
        {
            if (PostFx.quality == 0) n /= 3; else if (PostFx.quality > 2) n = n * 8 / 5; float lit = Mathf.Lerp(.22f, 1, Env.DayK); for (int i = 0; i < n; i++) { var r = Random.insideUnitSphere; var c = col * (lit * Random.Range(.75f, 1.15f)); c.a = 1; bits.Emit(new ParticleSystem.EmitParams { position = p + new Vector3(r.x * .20f, r.y * .06f, r.z * .16f), velocity = v * Random.Range(.6f, 1.2f) + new Vector3(r.x * .25f, -.3f, r.z * .25f), startSize = Random.value < .25f ? Random.Range(.04f, .075f) : Random.Range(.012f, .032f), startLifetime = Random.Range(.28f, .48f), startColor = c }, 1); }
        }
        /// <summary>Thin exhaust of a working engine.</summary>
        public void Fume(Vector3 p, float k) { float g = Random.Range(.16f, .28f) * Mathf.Lerp(.35f, 1, Env.DayK); smoke.Emit(new ParticleSystem.EmitParams { position = p, velocity = new Vector3(.55f + Env.Wind, 1.5f, .4f + Env.Wind * .7f) * Random.Range(.8f, 1.2f), startSize = Random.Range(.18f, .34f) * k, startLifetime = Random.Range(1.1f, 1.9f), startColor = new Color(g, g * .95f, g * .9f, .30f * k), rotation = Random.value * 360 }, 1); }
        public void Suck(Vector3 a, Vector3 b) { { var d = b - a; Grains(a, 6, d.magnitude * 5, d.normalized + Vector3.up * .1f, .2f); } for (int i = 0; i < 2; i++) { var p = a + Random.insideUnitSphere * .28f; float t = Random.Range(.16f, .26f); var c = C * Mathf.Lerp(.25f, 1, Env.DayK); c.a = .75f; ps.Emit(new ParticleSystem.EmitParams { position = p, velocity = (b - p) / t, startSize = Random.Range(.03f, .12f), startLifetime = t, startColor = c, rotation = Random.value * 360 }, 1); } }
        /// <summary>Sand that runs down a slope: a sheet of grains and now and then some dust.</summary>
        public void Run(Vector3 p, Vector3 down, float much)
        {
            float lit = Mathf.Lerp(.22f, 1, Env.DayK); for (int i = 0; i < 5; i++) { var r = Random.insideUnitSphere; var c = Color.Lerp(new Color(.62f, .40f, .23f), new Color(.92f, .68f, .44f), Random.value) * (lit * Random.Range(.8f, 1.1f)); c.a = 1; bits.Emit(new ParticleSystem.EmitParams { position = p + new Vector3(r.x * .25f, .02f + Random.value * .05f, r.z * .25f), velocity = down * Random.Range(.9f, 2.2f) + new Vector3(r.x * .15f, .35f + .3f * Random.value, r.z * .15f), startSize = Random.Range(.014f, .045f), startLifetime = Random.Range(.35f, .8f), startColor = c }, 1); }
            if (Random.value < .16f + much * .30f) { var c = C * Random.Range(.85f, 1.1f) * lit; c.a = .24f + .24f * much; ps.Emit(new ParticleSystem.EmitParams { position = p + Vector3.up * .08f, velocity = down * 1.1f + Vector3.up * .18f, startSize = Random.Range(.35f, .8f), startLifetime = Random.Range(.6f, 1.3f), startColor = c, rotation = Random.value * 360 }, 1); }
        }
        static readonly Color C = new Color(.86f, .60f, .36f);
        public void Puff(Vector3 p, float size, int n, float up)
        {
            for (int i = 0; i < n; i++) { var r = Random.insideUnitSphere; var c = C * Random.Range(.85f, 1.1f) * Mathf.Lerp(.2f, 1, Env.DayK); c.a = .5f; ps.Emit(new ParticleSystem.EmitParams { position = p + r * size * .4f, velocity = new Vector3(r.x * size + .5f, Random.Range(.3f, 1.3f) * up, r.z * size + .3f), startSize = size * Random.Range(.6f, 1.5f), startLifetime = Random.Range(.7f, 1.8f) + size * .25f, startColor = c, rotation = Random.value * 360 }, 1); }
        }
        public void Flame(Vector3 p, bool ground)
        {
            var r = Random.insideUnitSphere; smoke.Emit(new ParticleSystem.EmitParams { position = p + r * .3f, velocity = new Vector3(r.x, -14, r.z), startSize = Random.Range(1.2f, 2.2f), startLifetime = .35f, startColor = new Color(1.6f, 1.1f, .5f, .9f), rotation = Random.value * 360 }, 1); float g = Random.Range(.7f, .85f); smoke.Emit(new ParticleSystem.EmitParams { position = p + Vector3.down * 2 + r, velocity = ground ? new Vector3(r.x * 9, .8f, r.z * 9) : new Vector3(r.x, -3, r.z), startSize = Random.Range(2.5f, 4.5f), startLifetime = Random.Range(2.5f, 5f), startColor = new Color(g, g * .94f, g * .86f, .5f), rotation = Random.value * 360 }, 1);
        }
        public void Shot(Vector3 p, Vector3 d) { for (int i = 0; i < 7; i++) { var c = C; c.a = .8f; ps.Emit(new ParticleSystem.EmitParams { position = p + d * i * .5f, velocity = d * (95 - i * 3) + Random.insideUnitSphere, startSize = .8f - i * .06f, startLifetime = 1.6f, startColor = c }, 1); } }
        public void Hit(Vector3 p) { var r = Random.insideUnitSphere; bits.Emit(new ParticleSystem.EmitParams { position = p, velocity = new Vector3(r.x * 2.4f, 1.2f + 2 * Random.value, r.z * 2.4f), startSize = Random.Range(.012f, .03f), startLifetime = Random.Range(.2f, .5f), startColor = new Color(3f, 1.8f, .6f, 1) }, 1); }
        /// <summary>A rocket that bursts: a ball of coloured sparks that fall slowly.</summary>
        public void Burst(Vector3 p, Color c, int n, float speed) { if (PostFx.quality == 0) n /= 2; for (int i = 0; i < n; i++) { var d = Random.onUnitSphere * speed * Random.Range(.82f, 1.05f); var q = c * Random.Range(.6f, 1f); q.a = 1; fire.Emit(new ParticleSystem.EmitParams { position = p, velocity = d, startSize = Random.Range(.26f, .50f), startLifetime = Random.Range(1.6f, 3.2f), startColor = q }, 1); } }
        /// <summary>One tongue of a fire.</summary>
        public void Flame(Vector3 p) { fire.Emit(new ParticleSystem.EmitParams { position = p, velocity = new Vector3(Random.Range(-.10f, .10f), Random.Range(.7f, 1.5f), Random.Range(-.10f, .10f)), startSize = Random.Range(.10f, .22f), startLifetime = Random.Range(.25f, .55f), startColor = Color.Lerp(new Color(.55f, .10f, .015f, .8f), new Color(.65f, .30f, .06f, .8f), Random.value) }, 1); }
        /// <summary>Breath that shows in the cold.</summary>
        public void Breath(Vector3 p, Vector3 d) { for (int i = 0; i < 4; i++) ps.Emit(new ParticleSystem.EmitParams { position = p + Random.insideUnitSphere * .03f, velocity = d * Random.Range(.25f, .5f) + Vector3.up * .10f, startSize = Random.Range(.10f, .20f), startLifetime = Random.Range(.7f, 1.2f), startColor = new Color(.80f, .86f, .95f, .16f), rotation = Random.Range(0, 360) }, 1); }
        /// <summary>The tail of a rocket.</summary>
        public void Ember(Vector3 p, Color c, float up = -2) { for (int i = 0; i < 2; i++) { var q = c; q.a = 1; fire.Emit(new ParticleSystem.EmitParams { position = p + Random.insideUnitSphere * .12f, velocity = Vector3.up * up + Random.insideUnitSphere * .7f, startSize = Random.Range(.10f, .22f), startLifetime = Random.Range(.3f, .8f), startColor = q }, 1); } }
        public void Spark(Vector3 p) { ps.Emit(new ParticleSystem.EmitParams { position = p + Random.insideUnitSphere * .2f, velocity = Vector3.up * Random.Range(.4f, 1.2f), startSize = .07f, startLifetime = 1.8f, startColor = new Color(1, .8f, .4f, 1) }, 1); }
        public void Smoke(Vector3 p) { float g = Random.Range(.35f, .5f); smoke.Emit(new ParticleSystem.EmitParams { position = p, velocity = new Vector3(.5f, 1.4f, .35f), startSize = Random.Range(.5f, .9f), startLifetime = 4f, startColor = new Color(g, g * .95f, g * .9f, .3f), rotation = Random.value * 360 }, 1); }
        /// <summary>The wind tears sand off the tops of the dunes.</summary>
        void Crests(Vector3 cam, Field f)
        {
            float k = Env.Wind; if (k < .2f || World.Below(cam.y)) return; for (int i = Mathf.RoundToInt(Time.deltaTime * 420 * k + Random.value); i > 0; i--)
            {
                var q = Random.insideUnitCircle * 62; float x = cam.x + q.x, z = cam.z + q.y; if (Mathf.Abs(x) > 156 || Mathf.Abs(z) > 156) continue; float h = f.Height(x, z), up = f.Height(x - 2.4f, z - 1.8f), down = f.Height(x + 2.4f, z + 1.8f); if (h - down < .55f || up - h > .15f || h - f.Rock(x, z) < .3f) continue;
                float lit = Mathf.Lerp(.16f, 1, Env.DayK), s = Mathf.Clamp01((h - down) / 1.6f); var c = C * lit * 1.08f; c.a = (.10f + .22f * s) * (.4f + .6f * k); wind.Emit(new ParticleSystem.EmitParams { position = new Vector3(x, h + .12f, z), velocity = new Vector3(5.4f, .55f, 4.1f) * Random.Range(.7f, 1.3f) * (.6f + .8f * k), startSize = Random.Range(.7f, 2.1f), startLifetime = Random.Range(.9f, 2.1f), startColor = c, rotation = Random.value * 360 }, 1);
            }
        }
        public void Wind(Vector3 cam, Field f)
        {
            Crests(cam, f);
            float st = Env.Storm; if (st > .05f) for (int n = Mathf.RoundToInt(Time.deltaTime * 70 * st + Random.value * .9f); n > 0; n--) { var q = Random.insideUnitCircle * 30; float X = cam.x + q.x - 13, Z = cam.z + q.y - 10, b = Mathf.Lerp(.16f, 1, Env.DayK); var k = new Color(.78f * b, .53f * b, .33f * b, Random.Range(.12f, .30f) * st); wind.Emit(new ParticleSystem.EmitParams { position = new Vector3(X, Mathf.Max(f.Height(X, Z), cam.y - 3) + Random.Range(.2f, 7f), Z), velocity = new Vector3(21, Random.Range(-1f, 1f), 15.5f) * Random.Range(.8f, 1.25f), startSize = Random.Range(3.5f, 9f), startLifetime = Random.Range(1.2f, 2.2f), startColor = k, rotation = Random.value * 360 }, 1); }
            if (Random.value > Time.deltaTime * 26) return; var r = Random.insideUnitCircle * 38; float x = cam.x + r.x - 6, z = cam.z + r.y - 4; var c = C; c.a = Random.Range(.05f, .15f); float lit = Mathf.Lerp(.14f, 1, Env.DayK); c.r *= lit; c.g *= lit; c.b *= lit;
            wind.Emit(new ParticleSystem.EmitParams { position = new Vector3(x, f.Height(x, z) + Random.Range(.1f, .7f), z), velocity = new Vector3(5.2f, .15f, 3.9f) * Random.Range(.7f, 1.2f), startSize = Random.Range(1.5f, 4.5f), startLifetime = Random.Range(2f, 3.5f), startColor = c, rotation = Random.value * 360 }, 1);
        }
    }

    /// <summary>A sandworm: a tube that follows the path of its head, with a round mouth full of teeth.</summary>
    public class WormView
    {
        /// <summary>Where the body is: middles and radii of its rings.</summary>
        public readonly Vector3[] Mid = new Vector3[R + 8]; public readonly float[] Rad = new float[R + 8];
        const int R = 88, S = 36; const float Gap = .31f; float pace, heave; Vector3 lastH; readonly GameObject g, teeth; readonly Mesh m; readonly List<Vector3> path = new List<Vector3>(); readonly Vector3[] v = new Vector3[(R + 8) * (S + 1)], n = new Vector3[(R + 8) * (S + 1)]; float open, along, home, chew, clock, size = 1; bool wild; readonly List<Transform> spikes = new List<Transform>(); readonly Dust dust; static Mesh tooth;
        public WormView(Transform p, Worm o, Dust d)
        {
            dust = d; if (o.little > 0) size = o.Size; g = new GameObject("worm"); g.transform.SetParent(p, false); m = new Mesh(); m.MarkDynamic(); g.AddComponent<MeshFilter>().sharedMesh = m; var mt = new Material(Resources.Load<Shader>("Shaders/Worm")); mt.SetTexture("_Tex", Mats.Tex("leather_diff")); mt.SetTexture("_Rock", Mats.Tex("cliff_diff")); g.AddComponent<MeshRenderer>().sharedMaterial = mt;
            var f = new Vector3(Mathf.Sin(o.yaw), 0, Mathf.Cos(o.yaw)); for (int i = 0; i < 260; i++) path.Add(new Vector3(o.x, o.y, o.z) - f * i * .25f - Vector3.up * Mathf.Min(i * .05f, 3));
            var uv = new Vector2[v.Length]; var c = new Color32[v.Length]; var t = new List<int>(); int rows = R + 8; for (int j = 0; j < rows; j++) for (int i = 0; i <= S; i++) { int k = j * (S + 1) + i; uv[k] = new Vector2(i / (float)S, (j - 7) * Gap); c[k] = new Color32(255, (byte)(j < 7 ? 60 + (6 - j) * 32 : 0), 0, 255); if (j < rows - 1 && i < S) { t.Add(k); t.Add(k + 1); t.Add(k + S + 1); t.Add(k + 1); t.Add(k + S + 2); t.Add(k + S + 1); } }
            m.vertices = v; m.normals = n; m.uv = uv; m.colors32 = c; m.triangles = t.ToArray();
            if (!tooth)
            {
                tooth = new Mesh(); var tv = new List<Vector3>(); var tt = new List<int>(); var tc = new List<Color32>(); const int A = 9, B = 7; for (int j = 0; j <= B; j++) { float u = j / (float)B, rr = .082f * Mathf.Pow(1 - u, .75f) * (1 + .25f * Mathf.Exp(-u * 14)); for (int i = 0; i < A; i++) { float a = i * Mathf.PI * 2 / A; tv.Add(new Vector3(Mathf.Cos(a) * rr * .8f + .17f * u * u, u * .66f, Mathf.Sin(a) * rr)); tc.Add(new Color32((byte)Mathf.Lerp(70, 255, Mathf.Clamp01(u * 3.2f)), 0, 0, 255)); } }
                for (int j = 0; j < B; j++) for (int i = 0; i < A; i++) { int a = j * A + i, b = j * A + (i + 1) % A; tt.Add(a); tt.Add(a + A); tt.Add(b); tt.Add(b); tt.Add(a + A); tt.Add(b + A); } tooth.SetVertices(tv); tooth.SetTriangles(tt, 0); tooth.SetColors(tc); tooth.RecalculateNormals(); tooth.RecalculateBounds();
            }
            teeth = new GameObject("teeth"); teeth.transform.SetParent(g.transform, false); var bone = new Material(Mats.Get("bone")); bone.SetColor("_Color", new Color(.78f, .66f, .46f)); bone.SetFloat("_Smooth", .62f); bone.SetFloat("_Wear", 0);
            for (int ring = 0; ring < 3; ring++) for (int i = 0; i < 22; i++) { var q = new GameObject("t"); q.transform.SetParent(teeth.transform, false); q.AddComponent<MeshFilter>().sharedMesh = tooth; q.AddComponent<MeshRenderer>().sharedMaterial = bone; }
        }
        /// <summary>Where a rider sits: on the back, behind the mouth.</summary>
        public Vector3 Seat => At(3.4f * size) + Vector3.up * 1.36f * size;
        public void Kill() { Object.Destroy(g); Object.Destroy(m); }
        Vector3 At(float d) { float acc = 0; for (int i = 0; i < path.Count - 1; i++) { float l = Vector3.Distance(path[i], path[i + 1]); if (acc + l >= d) return Vector3.Lerp(path[i], path[i + 1], (d - acc) / Mathf.Max(l, 1e-4f)); acc += l; } return path[path.Count - 1]; }
        public void Tick(Worm o, float dt, Field f)
        {
            size = Mathf.MoveTowards(size, o.Size, dt * .3f); if (o.wild && !wild) { wild = true; g.GetComponent<MeshRenderer>().sharedMaterial.SetColor("_Tint", new Color(.62f, .50f, .62f)); }
            var h = new Vector3(o.x, o.y, o.z); if ((h - path[0]).sqrMagnitude > 400) for (int i = 0; i < path.Count; i++) path[i] += h - path[0]; path[0] = h; int want = 260; if (path.Count < want) path.Add(path[path.Count - 1] - Vector3.up * .05f); if ((path[0] - path[1]).sqrMagnitude > .06f) { path.Insert(0, h); path.RemoveAt(path.Count - 1); along += .25f; float hg = f.Height(h.x, h.z); if (Game.I.views && Mathf.Abs(h.y - hg) < 1.5f * size) { var pd = path[0] - path[1]; Game.I.views.Press(Views.Drag, h.x, h.z, Mathf.Atan2(pd.x, pd.z) * Mathf.Rad2Deg, 1.05f * size, .20f, 1, 0, 200); } } { float was = pace; pace = Mathf.Lerp(pace, (h - lastH).magnitude / Mathf.Max(dt, 1e-3f), 1 - Mathf.Exp(-dt * 4)); lastH = h; if (size > .8f && pace > 1.5f) { heave -= dt; if (heave < 0) { heave = .55f; float far = (Game.I.cam.transform.position - h).magnitude; Game.I.ctl.Quake(.16f * Mathf.Clamp01(1 - far / (20 * size)) * size, .6f); } } }
            bool eat = o.st == WormState.Eating || o.st == WormState.Ridden || o.st == WormState.Raid, un = o.st == WormState.Unloading, up = o.y > f.Height(o.x, o.z); chew = Mathf.MoveTowards(chew, eat ? 1 : 0, dt * 1.5f); clock += dt * (1 + chew) / Mathf.Sqrt(size); open = Mathf.Lerp(open, (eat || un ? 1 : up ? .55f : .15f) - chew * .42f * Mathf.Pow(.5f + .5f * Mathf.Sin(clock * 3.6f), 2), 1 - Mathf.Exp(-dt * (2 + 5 * chew)));
            Vector3 fwd = (path[0] - At(1.4f)).normalized; if (un || o.st == WormState.Waiting) fwd = Vector3.Slerp(new Vector3(Mathf.Sin(o.yaw), .1f, Mathf.Cos(o.yaw)), fwd, .3f).normalized; if (o.st != WormState.Unloading) { var sd = Vector3.Cross(Vector3.up, fwd).normalized; fwd = (fwd + sd * Mathf.Sin(clock * 1.7f) * (.06f + .08f * chew) + Vector3.up * Mathf.Sin(clock * 2.3f + 1) * .05f).normalized; } home = Mathf.MoveTowards(home, un ? 1 : 0, dt * .8f); var flat = new Vector3(fwd.x, 0, fwd.z).normalized; var tip = path[0] + Vector3.up * 1.1f * home * size; var pp = tip; int rows = R + 8;
            for (int j = 0; j < rows; j++)
            {
                Vector3 c, dir; float r;
                if (j < 8) { float k = (7 - j) / 7f; dir = fwd; c = tip + fwd * ((.35f - k * k * 2.6f) * size); r = Mathf.Lerp(1.05f + open * .38f, .32f, Mathf.Pow(k, .7f)); }   // into the mouth
                else { r = 0; float d = (j - 7) * Gap * size; float bunch = .17f * size * Mathf.Sin(d * .62f / size - clock * 2.1f) * Mathf.Clamp01(d / (2 * size)) * Mathf.Clamp01(pace * .5f); c = At(Mathf.Max(0, d + bunch)); if (home > .001f) c = Vector3.Lerp(c, path[0] + (Vector3.up * 1.1f - fwd * .2f) * home - flat * (d * .80f) - Vector3.up * (d * d * .055f + d * .08f), home); dir = (pp - c).normalized; if (dir == Vector3.zero) dir = fwd; float k = d / (R * Gap * size); r = Mathf.Lerp(1.08f + open * .40f, 1.42f, Mathf.Clamp01(d / 2.2f)) * Mathf.Sqrt(Mathf.Clamp01((1 - k) * 2.2f)); float wave = Mathf.Sin(d * .9f / size - clock * 4.2f), gulp = Mathf.Repeat(d / size - clock * 5.5f, 9) - 4.5f; float seg = Mathf.Repeat((j - 7) * Gap / 1.1f, 1); r *= 1 + .045f * wave + .11f * Mathf.Sqrt(Mathf.Sin(seg * Mathf.PI)) - .07f + .035f * Mathf.Cos(d * .62f / size - clock * 2.1f) * Mathf.Clamp01(pace * .5f) + .20f * chew * Mathf.Exp(-gulp * gulp * .8f) * Mathf.Clamp01(d / (3 * size)); if (j < 11) { float lp = j - 8; c = Vector3.Lerp(tip + fwd * ((.31f - lp * lp * .085f) * size), c, lp * .22f); r = (1.05f + open * .38f) * (j == 8 ? 1.075f : j == 9 ? 1.15f : 1.135f); } float ys = f.Height(c.x, c.z); if (j > 9 && j % 10 == 0 && Mathf.Abs(c.y - ys) < r * size * .8f && (path[0] - path[2]).sqrMagnitude > .1f && Random.value < dt * 2.2f) dust.Puff(new Vector3(c.x, ys + .1f, c.z), 1.2f * size, 1, .7f); if (j > 7 && c.y - ys > -.2f * size && c.y - ys < 3 * size && (path[0] - path[2]).sqrMagnitude > .1f && (c - Game.I.cam.transform.position).sqrMagnitude < 3600 && Random.value < dt * 4.5f) { var sd = Vector3.Cross(Vector3.up, dir).normalized * (Random.value < .5f ? 1 : -1); dust.Run(c + (sd * .8f + Vector3.up * .5f) * r * size, (sd * .5f + Vector3.down).normalized, .4f); } }
                Mid[j] = c; Rad[j] = r * size; pp = j < 8 ? tip : c; if (spikes.Count > 0 && j > 12 && j % 4 == 1 && (j - 13) / 4 < spikes.Count) { var sk = spikes[(j - 13) / 4]; float big = 3.4f * (1 - Mathf.Abs((j - 13) / 68f - .3f)); var top = Vector3.Cross(Vector3.Cross(dir, Vector3.up), dir).normalized; sk.position = c + top * (r * size * .93f); sk.rotation = Quaternion.FromToRotation(Vector3.up, (top - dir * .55f).normalized); sk.localScale = new Vector3(size * 1.9f, size * big * .55f, size * 1.9f); } var x = Vector3.Cross(Vector3.up, dir).normalized; if (x.sqrMagnitude < .1f) x = Vector3.right; var y = Vector3.Cross(dir, x);
                for (int i = 0; i <= S; i++) { float a = i * Mathf.PI * 2 / S; var q = x * Mathf.Cos(a) + y * Mathf.Sin(a); int e = j * (S + 1) + i; v[e] = c + q * (r * size); n[e] = j < 7 ? (j == 6 ? (fwd * .7f - q).normalized : -q) : j == 7 ? (fwd + q * .05f).normalized : j == 8 ? (fwd * .75f + q).normalized : q; }
            }
            m.vertices = v; m.normals = n; m.RecalculateBounds(); var rot = Quaternion.LookRotation(fwd); for (int i = 0; i < teeth.transform.childCount; i++) { int ring = i / 22; float a = (i % 22 + ring * .5f) * Mathf.PI / 11, rr = (1.0f + open * .36f) * (1 - ring * .17f), odd = .82f + .36f * Mathf.Repeat(i * .618f, 1); var t = teeth.transform.GetChild(i); var q = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0); t.position = tip + rot * (q * rr + Vector3.forward * (.26f - ring * .50f)) * size; var lean = rot * (Vector3.forward * (.35f + open * .5f + chew * .22f * Mathf.Sin(clock * 7.2f + a * 3 + ring * 2)) - q).normalized; var side2 = rot * -q; t.rotation = Quaternion.LookRotation(Vector3.Cross(side2, lean), lean); t.localScale = new Vector3(1, odd, 1) * (size * (ring == 0 ? 1f : ring == 1 ? .82f : .62f)); }
            float gy = f.Height(o.x, o.z); if (Mathf.Abs(o.y - gy) < 2.2f && o.st != WormState.Waiting && Random.value < dt * 26) dust.Puff(new Vector3(o.x, gy + .2f, o.z), 2.2f * size, 1, 1.6f);
        }
    }

    public partial class Avatar : MonoBehaviour
    {
        public Player p; public Vector3? seat; public World w; public Dust dust; public bool plain, wave; public readonly Gait gait = new Gait(); public float Miss, emoteT; public int emote; Model m, tool; int toolN = -1, look = -1; public int face, job; public bool stand; Model kit, kit2, mask; float jobK, tapT, blink, seeK, seeY, seeP, standK, leanK; Light lamp; Vector3 pos; float yaw, pitch, swing, kneel, work, suck, hy, idleT, idleK, stormK; int idleN; public int Force = -1; Spring hand;
        static readonly string[] Side = { "L", "R" };
        public void Init(Player q)
        {
            p = q; m = Model.Make(face > 0 ? "folk" : "suit", transform); foreach (var s in Side) { m.P("foot" + s).SetParent(m.P("shin" + s), true); m.P("shin" + s).SetParent(m.P("leg" + s), true); m.P("fore" + s).SetParent(m.P("arm" + s), true); m.P("arm" + s).SetParent(m.P("chest"), true); m.P("leg" + s).SetParent(m.P("hips"), true); } m.P("head").SetParent(m.P("chest"), true); m.P("chest").SetParent(m.P("hips"), true); hy = m.P("hips").localPosition.y; if (face > 0) { mask = Model.Make("face" + face, transform); mask.transform.SetParent(m.P("head"), true); }
            pos = new Vector3(p.x, p.y, p.z); yaw = p.yaw; gait.Ground = (x, z, y) => { if (w == null || World.Below(y)) return p.y; float g = w.f.Height(x, z), here = w.f.Height(pos.x, pos.z); return p.y - here > .3f && w.At(Mathf.FloorToInt(pos.x), Mathf.FloorToInt(pos.z)) != null ? p.y : g; }; gait.Step = q2 => { if (Game.I && Game.I.views && p.y - (w?.f.Height(p.x, p.z) ?? 0) < .3f && !World.Below(p.y)) Game.I.views.Press(Views.Boot, q2.x, q2.z, gait.yaw, q2 == gait.f[0].p ? -.085f : .085f, .19f, .9f); if (dust && gait.k > .5f && !(Game.I && Game.I.views && Game.I.views.OnCloth(q2.x, q2.z))) dust.Puff(q2, .22f + .2f * gait.k, 1, .15f); };
        }
        /// <summary>Hangs something on a part of the body.</summary>
        public GameObject Hang(string model, string on, Vector3 at) { var q = Model.Make(model, transform); q.transform.localPosition = at; q.transform.SetParent(m.P(on), true); return q.gameObject; }
        /// <summary>Between the ground and a seat: knees up, hands out.</summary>
        public void Boarding(Vector3 at, float y, float k)
        {
            transform.SetPositionAndRotation(at, Quaternion.Euler(0, y, 0)); float b = Mathf.Sin(k * Mathf.PI), s = k * k; foreach (var q in Side) { bool l = q == "L"; m.P("leg" + q).localRotation = Quaternion.Euler(-82 * s - (l ? 55 : 15) * b, 0, 0); m.P("shin" + q).localRotation = Quaternion.Euler(62 * s + (l ? 70 : 30) * b, 0, 0); m.P("foot" + q).localRotation = Quaternion.identity; m.P("arm" + q).localRotation = Quaternion.Euler(-52 * s - 55 * b, l ? 12 : -12, 0); m.P("fore" + q).localRotation = Quaternion.Euler(-28 - 12 * b, 0, 0); }
            m.P("hips").localPosition = new Vector3(0, hy, 0); m.P("hips").localRotation = Quaternion.identity; m.P("chest").localRotation = Quaternion.Euler(16 * b, 0, 0); m.P("head").localRotation = Quaternion.identity; if (tool) tool.gameObject.SetActive(false); pos = new Vector3(p.x, p.y, p.z);
        }
        /// <summary>What people do with nothing to do: wipe the brow, look out over the sand, stretch, shake the sand off. In a storm the arm goes before the face.</summary>
        void Rest(float k, bool busy, float dt)
        {
            bool open = Env.Storm > .35f && !World.Below(p.y) && !World.InTent(p.x, p.z), still = k < .05f && !busy && !open; idleT = still ? idleT + dt : 0; float turn = Mathf.Repeat(idleT + p.id * 1.7f, 9), on = still && idleT > 6 && turn < 3.2f ? 1 : 0; if (Force >= 0) { on = 1; idleN = Force; } else if (on > 0 && idleK <= .001f) idleN = Random.Range(0, 4); idleK = Mathf.MoveTowards(idleK, on, dt * 2.4f); stormK = Mathf.MoveTowards(stormK, open && !busy ? 1 : 0, dt * 1.8f);
            float e = idleK * idleK * (3 - 2 * idleK), T = Time.time; var aL = m.P("armL"); var fL = m.P("foreL"); var ch = m.P("chest"); var hd = m.P("head"); void To(Transform t, float x, float y, float z, float w) { t.localRotation = Quaternion.Slerp(t.localRotation, Quaternion.Euler(x, y, z), w); }
            if (stormK > 0) { float s = stormK * stormK * (3 - 2 * stormK), f = Mathf.Sin(T * 6.1f) * 3; To(aL, -112 + f, 26, 0, s); To(fL, -88, 32, 0, s); ch.localRotation *= Quaternion.Euler(14 * s, 0, 0); hd.localRotation *= Quaternion.Euler(12 * s, -10 * s, 0); return; }
            if (e <= 0) return; switch (idleN)
            {
                case 0: { float s = Mathf.Sin(T * 5) * 9; To(aL, -128, 24 + s, 0, e); To(fL, -104, 34, 0, e); hd.localRotation *= Quaternion.Euler(-9 * e, 0, 0); break; }
                case 1: To(aL, -122, 12, -8, e); To(fL, -96, 44, 0, e); hd.localRotation *= Quaternion.Euler(-4 * e, Mathf.Sin(T * .9f) * 34 * e, 0); ch.localRotation *= Quaternion.Euler(0, Mathf.Sin(T * .9f) * 12 * e, 0); break;
                case 2: { float s = .5f + .5f * Mathf.Sin(T * 1.6f); To(aL, -168, 0, -16 - 10 * s, e); To(fL, -14, 0, 0, e); ch.localRotation *= Quaternion.Euler(-13 * e * s, 0, 5 * e); hd.localRotation *= Quaternion.Euler(-14 * e * s, 0, 0); break; }
                default: { float s = Mathf.Sin(T * 15) * 16; To(aL, -34 + s, 18, 0, e); To(fL, -62, 20, 0, e); hd.localRotation *= Quaternion.Euler(24 * e, 0, 0); if (dust && Random.value < dt * 7 * e) dust.Fall(transform.position + Vector3.up * .95f + transform.forward * .12f, new Color(.88f, .62f, .38f), 3, Vector3.down * .3f); break; }
            }
        }
        static readonly Color[] Skin = { C(0xA87350), C(0xBB8860), C(0x8A5C3E), C(0xC99A72), C(0x996645) }, Cloths = { C(0x8E3B2A), C(0xB07A2E), C(0x34506B), C(0x5E6B3C), C(0x7A5A3C), C(0xB49C78), C(0x5A3348) }; static Color C(int h) => new Color((h >> 16) / 255f, (h >> 8 & 255) / 255f, (h & 255) / 255f);
        /// <summary>What people of the city do: 1 sweeps before the door, 2 carries a jar on her head, 3 beats a copper bowl, 4 looks round and talks, 5 repairs with a hammer.</summary>
        void Job(float k, float dt)
        {
            jobK = Mathf.MoveTowards(jobK, stand && !wave ? 1 : 0, dt * 2); float s = jobK * jobK * (3 - 2 * jobK), T = Time.time + p.id; var me = transform; var ch = m.P("chest"); var hd = m.P("head"); var aR = m.P("armR"); var fR = m.P("foreR"); var aL = m.P("armL"); var fL = m.P("foreL");
            void R(Vector3 at) => Swing.Reach(aR, fR, at, me.right * .7f - me.up - me.forward * .3f); void L2(Vector3 at) => Swing.Reach(aL, fL, at, -me.right * .7f - me.up - me.forward * .2f); bool near = (me.position - Game.I.cam.transform.position).sqrMagnitude < 400;
            if (!kit && job != 4) { kit = Model.Make(job == 1 ? "broom" : job == 2 ? "jar" : "hammer", me); if (job == 3) kit2 = Model.Make("bowl", me); if (job == 2) kit.Dye("tomb", Color.Lerp(C(0xE59A68), C(0xF2D2A4), p.id * .37f % 1)); } if (kit && !kit.gameObject.activeSelf) kit.gameObject.SetActive(true);
            switch (job)
            {
                case 1:
                {
                    float w = Mathf.Sin(T * 2.7f); ch.localRotation *= Quaternion.Euler(15 * s, w * 11 * s, 0); hd.localRotation *= Quaternion.Euler(10 * s, 0, 0); var foot = Vector3.Lerp(new Vector3(.34f, .09f, .20f), new Vector3(w * .36f, .015f + .035f * Mathf.Abs(Mathf.Cos(T * 2.7f)), .66f), s); var top = Vector3.Lerp(new Vector3(.31f, 1.4f, .14f), new Vector3(.12f + w * .05f, 1.30f, .20f), s); foot.y += Mathf.Clamp(w2(foot), -.25f, .35f);
                    var a = me.TransformPoint(foot); var d = (me.TransformPoint(top) - a).normalized; kit.transform.SetPositionAndRotation(a, Quaternion.LookRotation(Vector3.ProjectOnPlane(me.forward, d), d)); R(a + d * Mathf.Lerp(.92f, 1.18f, s)); if (s > .02f) { var r1 = aL.localRotation; var r2 = fL.localRotation; L2(a + d * .84f); aL.localRotation = Quaternion.Slerp(r1, aL.localRotation, s); fL.localRotation = Quaternion.Slerp(r2, fL.localRotation, s); }
                    if (s > .9f && near && dust && Mathf.Abs(w) < .5f && Random.value < dt * 9) dust.Puff(a, .30f, 1, .25f); break;
                    float w2(Vector3 q) { var g = me.TransformPoint(new Vector3(q.x, 0, q.z)); return this.w == null ? 0 : (this.w.f.Height(g.x, g.z) - me.position.y) * s; }
                }
                case 2: { hd.rotation = Quaternion.Slerp(hd.rotation, Quaternion.Euler(0, hd.eulerAngles.y, 0), .85f); kit.transform.SetPositionAndRotation(hd.position + hd.up * .292f, Quaternion.Euler(Mathf.Sin(T * 1.3f) * 1.2f, hd.eulerAngles.y, Mathf.Sin(T * 1.7f) * 1.4f)); if (!wave) R(kit.transform.TransformPoint(new Vector3(.125f, .13f, .02f))); if (s > 0) { aL.localRotation = Quaternion.Slerp(aL.localRotation, Quaternion.Euler(8, 0, -34), s); fL.localRotation = Quaternion.Slerp(fL.localRotation, Quaternion.Euler(-30, 62, 0), s); } break; }
                case 4: Rest(k, false, dt); if (stand && !wave && Mathf.Repeat(T, 13) < 4) { float q = Mathf.Sin(Mathf.Repeat(T, 13) / 4 * Mathf.PI), g = Mathf.Sin(T * 3.4f); aR.localRotation = Quaternion.Slerp(aR.localRotation, Quaternion.Euler(-46 + 12 * g, 10, 8), q); fR.localRotation = Quaternion.Slerp(fR.localRotation, Quaternion.Euler(-58 - 16 * g, 0, 0), q); hd.localRotation *= Quaternion.Euler(g * 3 * q, g * 6 * q, 0); } break;
                default:
                {
                    bool fix = job == 5; float r = Mathf.Repeat(T * (fix ? 1.5f : 2.3f), 1), up = r < .68f ? Mathf.SmoothStep(0, 1, r / .68f) : 1 - Mathf.Pow((r - .68f) / .32f, 2); if (r < tapT && s > .9f && near) { var hit = me.TransformPoint(fix ? new Vector3(.12f, .82f, .62f) : new Vector3(-.03f, 1.12f, .36f)); Game.I.sfx.At("clang", hit, fix ? .10f : .035f); if (fix && dust) dust.Spark(hit); } tapT = r; up *= s;
                    ch.localRotation *= Quaternion.Euler((fix ? 24 : 9) * s, fix ? -10 * up : 0, 0); hd.localRotation *= Quaternion.Euler((fix ? 12 : 24) * s, 0, 0); var rh = me.TransformPoint(Vector3.Lerp(new Vector3(.30f, .84f, .10f), fix ? new Vector3(.20f, .88f + .34f * up, .44f - .10f * up) : new Vector3(.15f, 1.15f + .10f * up, .27f), s));
                    kit.transform.SetPositionAndRotation(rh, me.rotation * Quaternion.Slerp(Quaternion.Euler(20, 0, 0), Quaternion.Euler(84 - 62 * up, fix ? -8 : -52, 0), s)); R(rh); if (fix) { if (s > 0) L2(me.TransformPoint(Vector3.Lerp(new Vector3(-.28f, .84f, .08f), new Vector3(-.14f, .92f, .48f), s))); break; } var lh = me.TransformPoint(Vector3.Lerp(new Vector3(-.30f, .86f, .10f), new Vector3(-.13f, 1.06f, .33f), s)); kit2.transform.SetPositionAndRotation(lh + me.TransformDirection(new Vector3(.05f, .02f, .03f)), me.rotation * Quaternion.Euler(28, 0, -46)); L2(lh); break;
                }
            }
        }
        float greetT = 9, greetWait; bool met;
        /// <summary>Who comes close is greeted: the right hand on the heart and a small bow. Then they talk a little with the free hand.</summary>
        void Greet(float dt)
        {
            greetWait -= dt; greetT += dt; var q = Game.I.ctl.pos; float d = new Vector2(q.x - p.x, q.z - p.z).magnitude; bool close = d < 3.6f && Mathf.Abs(q.y - p.y) < 2 && stand && !wave; if (close && !met && greetWait <= 0) { greetT = 0; greetWait = 40; } met = close; if (greetT > 3.4f || Force >= 0) return;
            float s = Mathf.Clamp01(greetT / .45f) * Mathf.Clamp01((3.4f - greetT) / .6f); s = s * s * (3 - 2 * s); float bow = Mathf.Sin(Mathf.Clamp01((greetT - .35f) / 1.5f) * Mathf.PI) * s; var ch = m.P("chest"); var a = job == 2 ? m.P("armL") : m.P("armR"); var f = job == 2 ? m.P("foreL") : m.P("foreR"); float side = job == 2 ? -1 : 1; var r1 = a.localRotation; var r2 = f.localRotation;
            if (job != 2) { ch.localRotation *= Quaternion.Euler(15 * bow, 0, 0); m.P("head").localRotation *= Quaternion.Euler(12 * bow, 0, 0); } if (kit && job != 2 && s > .3f) return; Swing.Reach(a, f, ch.TransformPoint(new Vector3(side * -.03f, .20f, .175f)), ch.right * (.9f * side) - ch.up * .8f); a.localRotation = Quaternion.Slerp(r1, a.localRotation, s); f.localRotation = Quaternion.Slerp(r2, f.localRotation, s);
        }
        /// <summary>0 wave, 1 come here, 2 over there, 3 hurray, 4 busy hands, 5 dance, 6 clap.</summary>
        void Pose(float t)
        {
            var aR = m.P("armR"); var fR = m.P("foreR"); var aL = m.P("armL"); var fL = m.P("foreL"); float T = Time.time; Quaternion E(float x, float y, float z) => Quaternion.Euler(x, y, z); switch (emote)
            {
                case 0: aR.localRotation = E(-150, 0, 18 + 10 * Mathf.Sin(T * 8)); fR.localRotation = E(-18, 0, 24 * Mathf.Sin(T * 8)); break;
                case 1: { float s = Mathf.Sin(T * 7) * .5f + .5f; aR.localRotation = E(-78, 0, 6); fR.localRotation = E(-20 - 85 * s, 0, 0); break; }
                case 2: aR.localRotation = E(-88 + pitch * .8f, 0, 0); fR.localRotation = E(-2, 0, 0); break;
                case 3: { float s = Mathf.Abs(Mathf.Sin(T * 7)); aR.localRotation = E(-165, 0, 14 + 8 * s); aL.localRotation = E(-165, 0, -14 - 8 * s); fR.localRotation = E(-24 + 20 * s, 0, 0); fL.localRotation = E(-24 + 20 * s, 0, 0); m.P("hips").localPosition += Vector3.up * .02f * s; break; }
                case 4: { float s = Mathf.Sin(T * 9); aR.localRotation = E(-46 + 16 * s, -14, 0); aL.localRotation = E(-46 - 16 * s, 14, 0); fR.localRotation = E(-38, 0, 0); fL.localRotation = E(-38, 0, 0); m.P("chest").localRotation *= E(20, 0, 0); break; }
                case 5: { float s = Mathf.Sin(T * 6.3f), c = Mathf.Cos(T * 6.3f); m.P("chest").localRotation *= E(0, s * 24, c * 7); aR.localRotation = E(-70 + 50 * s, 0, 34); aL.localRotation = E(-70 - 50 * s, 0, -34); fR.localRotation = E(-70, 0, 0); fL.localRotation = E(-70, 0, 0); m.P("head").localRotation *= E(8 * c, 0, 8 * s); break; }
                default: { float s = Mathf.Abs(Mathf.Sin(T * 11)); aR.localRotation = E(-62, -20 - 14 * s, 0); aL.localRotation = E(-62, 20 + 14 * s, 0); fR.localRotation = E(-46, -22, 0); fL.localRotation = E(-46, 22, 0); break; }
            }
        }
        /// <summary>People look at whoever comes up to them, for a while, and then back at what they were doing.</summary>
        void Glance(bool own, bool busy, float dt)
        {
            bool on = false; float ty = yaw, tp = pitch; if (!own && (plain || face > 0) && !busy && w != null && Mathf.Repeat(Time.time * .13f + p.id * .61f, 1) < .72f)
            {
                float bd = 7; foreach (var q in w.players.Values) { float dx = q.x - p.x, dz = q.z - p.z, d = Mathf.Sqrt(dx * dx + dz * dz); if (d > bd || d < .4f || q.id == p.id || Mathf.Abs(q.y - p.y) > 3) continue; float a = Mathf.Atan2(dx, dz) * Mathf.Rad2Deg; if (Mathf.Abs(Mathf.DeltaAngle(gait.yaw, a)) > 78) continue; bd = d; on = true; ty = a; tp = Mathf.Atan2(p.y - q.y, d) * Mathf.Rad2Deg; }
            }
            seeK = Mathf.MoveTowards(seeK, on ? 1 : 0, dt * 2); if (on) { seeY = seeK < .05f ? ty : Mathf.LerpAngle(seeY, ty, 1 - Mathf.Exp(-dt * 5)); seeP = Mathf.Lerp(seeP, tp, 1 - Mathf.Exp(-dt * 5)); }
        }
        public void Tick(float dt)
        {
            bool own = p.id == Game.I.myId;
            if (look != p.look) { look = p.look; Looks.Wear(m, look); if (mask) { var tone = Skin[p.id * 7 % Skin.Length]; m.Dye("face", tone); mask.Dye("face", tone); m.Dye("wrap", Cloths[p.id % 7]); mask.Dye("wrap", Cloths[(p.id * 3 + 2) % 7]); if (Looks.S(look) < 2) m.Dye("cloth", C(0xB9AD94)); else if (Looks.S(look) == 7) m.Dye("cloth", C(0x8F6E33)); } } if (mask) { blink -= dt; if (blink < 0) blink = Random.Range(2f, 6f); mask.P("lids").localRotation = Quaternion.Euler(blink < .14f ? 64 : 0, 0, 0); } if (!lamp) lamp = Views.Spot(m.P("head"), new Vector3(0, .2f, .25f), 6, 22, 60, 1.6f); lamp.enabled = !(plain && face > 0) && (!own || Game.I.ctl.lampOn) && (Env.Dark || World.Below(p.y)); var to = new Vector3(p.x, p.y, p.z); pos = (to - pos).sqrMagnitude > 25 ? to : Vector3.Lerp(pos, to, 1 - Mathf.Exp(-dt * (own ? 40 : 11))); yaw = Mathf.LerpAngle(yaw, p.yaw, 1 - Mathf.Exp(-dt * (own ? 24 : 12))); pitch = Mathf.Lerp(pitch, p.pitch, 1 - Mathf.Exp(-dt * 12)); var hips = m.P("hips"); var chest = m.P("chest"); var head = m.P("head"); float br = Time.time * 1.6f + p.id; if (p.sleep && !plain && Game.I.views.BedPose(p.id, out var bedP, out var bedQ)) { hips.localPosition = new Vector3(0, hy, 0); hips.localRotation = Quaternion.identity; chest.localRotation = Quaternion.Euler(9 + Mathf.Sin(br * .7f) * 1.2f, 0, 0); head.localRotation = Quaternion.Euler(12, 0, 0); foreach (var q in Side) { bool l = q == "L"; m.P("leg" + q).localRotation = Quaternion.Euler(l ? -42 : -24, 0, 0); m.P("shin" + q).localRotation = Quaternion.Euler(l ? 62 : 38, 0, 0); m.P("foot" + q).localRotation = Quaternion.Euler(14, 0, 0); m.P("arm" + q).localRotation = Quaternion.Euler(l ? -14 : -72, 0, l ? 6 : 0); m.P("fore" + q).localRotation = Quaternion.Euler(l ? -34 : -96, 0, 0); } transform.SetPositionAndRotation(bedP, bedQ); if (tool) tool.gameObject.SetActive(false); lamp.enabled = false; return; }
            if (gear && (p.ride != 0 || p.veh != 0)) { Destroy(gear.gameObject); gear = null; gearN = 0; } if (p.ride != 0 || p.veh < 0 || p.veh == World.BoatId) { hips.localPosition = new Vector3(0, hy, 0); hips.localRotation = Quaternion.identity; float sw = Mathf.Sin(Time.time * 2.3f) * 3; foreach (var q in Side) { m.P("leg" + q).localRotation = Quaternion.Euler(-62, q == "L" ? -28 : 28, 0); m.P("shin" + q).localRotation = Quaternion.Euler(70, 0, 0); m.P("foot" + q).localRotation = Quaternion.Euler(-8, 0, 0); m.P("arm" + q).localRotation = Quaternion.Euler(-60 + sw, 0, 0); m.P("fore" + q).localRotation = Quaternion.Euler(-20 - sw, 0, 0); } chest.localRotation = Quaternion.Euler(12 - sw, 0, sw * .7f); head.localRotation = Quaternion.Euler(Mathf.Clamp(pitch, -50, 45) - 12 + sw, 0, 0); transform.SetPositionAndRotation((seat ?? pos) - Vector3.up * .78f, Quaternion.Euler(0, yaw, 0)); if (tool) tool.gameObject.SetActive(false); return; } if (tool) tool.gameObject.SetActive(true);
            int n = p.tool; bool busy = p.anim > 0; if (n < 3) { if (busy) swing += dt / Mathf.Max(.45f, Rules.ToolTime[n]); else if (swing > 0) { swing += dt / Mathf.Max(.45f, Rules.ToolTime[n]); if (swing >= 1) swing = 0; } if (swing >= 1) swing -= 1; if (busy && swing <= 0) swing = .001f; } else swing = 0; suck = Mathf.MoveTowards(suck, busy && n >= 3 ? 1 : 0, dt * 6); work = Mathf.MoveTowards(work, busy ? 1 : 0, dt * 3.5f);
            kneel = Mathf.MoveTowards(kneel, busy && n < 2 && gait.k < .1f ? 1 : 0, dt * 2.8f); float kn = kneel * kneel * (3 - 2 * kneel), wk = work * work * (3 - 2 * work); gait.Tick(pos, yaw, kn, dt); float k = gait.k, cy = gait.Cycle * 6.2832f;
            // body: hips over the feet, chest turned to where he looks, head steady
            var ln = gait.Lean; transform.SetPositionAndRotation(pos, Quaternion.Euler(0, gait.yaw, 0)); var fL = transform.InverseTransformPoint(gait.f[0].p); var fR = transform.InverseTransformPoint(gait.f[1].p); float sway = Mathf.Sin(cy + .6f) * .018f * k, tw = Mathf.Clamp((fR.z - fL.z) * 14, -9, 9) * k, turn = Mathf.DeltaAngle(gait.yaw, yaw);
            // standing: the weight rests on one leg, then on the other; in a storm the whole body leans against the wind
            standK = Mathf.MoveTowards(standK, k < .05f && kn <= 0 && !gait.air && !busy ? 1 : 0, dt * 1.5f); float rest = Mathf.Sin(Time.time * .31f + p.id * 2.1f); rest = Mathf.Sign(rest) * Mathf.SmoothStep(0, 1, Mathf.Clamp01(Mathf.Abs(rest) * 2.2f)) * standK * standK * (3 - 2 * standK); sway += rest * .034f;
            leanK = Mathf.MoveTowards(leanK, Env.Storm > .4f && !World.Below(p.y) && !World.InTent(p.x, p.z) ? 1 : 0, dt * .8f); var wind = Quaternion.Euler(0, -gait.yaw, 0) * new Vector3(Rules.WindX, 0, Rules.WindZ) * (leanK * (7 + 3 * Mathf.PerlinNoise(Time.time * .9f, p.id))); ln += new Vector3(-wind.z, 0, wind.x);
            hips.localPosition = new Vector3(sway, hy - gait.Down - Mathf.Abs(rest) * .008f, -.05f * kn); hips.localRotation = Quaternion.Euler(ln.x * .35f, -tw, ln.z * .5f + Mathf.Sin(cy + .6f) * 2.2f * k + rest * 3.4f);
            Swing.At(n, n >= 3 ? suck : swing, out var sp3, out var sr, out bool load); float dig = n < 3 && swing > 0 ? Mathf.Sin(Mathf.Clamp01(swing / .72f) * Mathf.PI) : 0; chest.localRotation = Quaternion.Euler(ln.x * .65f + wk * (n == 2 ? 12 + 12 * dig : n >= 3 ? 6 : 14 + 12 * dig) + Mathf.Sin(br) * .9f, turn + tw * 1.7f + wk * (n == 2 ? 14 - 20 * dig : 0), ln.z * .5f - Mathf.Sin(cy + .6f) * 1.6f * k - rest * 4.6f);
            Glance(own, busy, dt);
            var see = Quaternion.Euler(Mathf.Clamp(Mathf.Lerp(pitch, seeP, seeK) + wk * 8, -50, 48) + Mathf.Sin(br * .37f) * 1.2f * (1 - k), Mathf.LerpAngle(yaw, seeY, seeK) + Mathf.Sin(br * .23f) * 2.5f * (1 - k) * (1 - wk), 0); head.rotation = Quaternion.Slerp(chest.rotation, see, .92f);
            emoteT -= dt; if (emoteT > 0) { if (tool) tool.gameObject.SetActive(false); Swim(fL, k, br); Feet(); Pose(br); return; } if (!plain && (p.song & 7) != 0) { if (tool) tool.gameObject.SetActive(false); Swim(fL, k, br); Feet(); Music(dt); return; } if (gear) { Destroy(gear.gameObject); gear = null; gearN = 0; } if (job == 5) { if (tool) tool.gameObject.SetActive(false); Swim(fL, k, br); Feet(); Job(k, dt); return; } if (kit && !plain) kit.gameObject.SetActive(false); if (plain) { Swim(fL, k, br); Feet(); if (job > 0) Job(k, dt); if (face > 0) Greet(dt); return; }
            if (toolN != n) { if (tool) Destroy(tool.gameObject); toolN = n; tool = Model.Make("tool" + n, chest); foreach (var q in new[] { "handR", "handL" }) if (tool.P(q)) tool.P(q).gameObject.SetActive(false); hand.v += new Vector3(0, -2.2f, -.6f); } var ld = tool.P("load"); if (ld) ld.gameObject.SetActive(load || n >= 3);
            float down = Mathf.Clamp(pitch, -30, 60) * .45f; var h = hand.To(new Vector3(0, Mathf.Clamp(gait.Dip * .5f, -.1f, .05f) + Mathf.Sin(cy * 2) * .010f * k, 0), dt, 2.6f, .6f);
            tool.transform.localPosition = (n == 2 ? new Vector3(.21f, .05f, .20f) : n >= 3 ? new Vector3(.11f, .09f, .21f) : new Vector3(.19f, .02f, .30f)) + sp3 * (n == 2 ? 1.1f : 1.5f) + h; tool.transform.localRotation = Quaternion.Euler((n == 2 ? new Vector3(14 + down * .4f, -38, 0) : n >= 3 ? new Vector3(8 + down, -20, 0) : new Vector3(6 + down * .5f, -18, 0)) + sr);
            Feet();
            void Feet() { Miss = 0; for (int i = 0; i < 2; i++) { var fw = Quaternion.Euler(0, Mathf.LerpAngle(gait.yaw, gait.f[i].yaw, .5f) + (i == 0 ? -5 : 5), 0) * Vector3.forward; Miss = Mathf.Max(Miss, Gait.Bend(m.P("leg" + Side[i]), m.P("shin" + Side[i]), m.P("foot" + Side[i]), gait.AnkleOf(i), gait.FootRot(i), fw)); } }
            // empty hands: they swing, or one waves
            void Swim(Vector3 f, float kk, float t) { float a = Mathf.Clamp(f.z / .5f, -1.2f, 1.2f) * kk; m.P("armL").localRotation = Quaternion.Euler(a * 30 - 4, 0, -5); m.P("foreL").localRotation = Quaternion.Euler(-16 - 22 * kk + a * 12, 0, 0); if (wave) { m.P("armR").localRotation = Quaternion.Euler(-150, 0, 18 + 10 * Mathf.Sin(Time.time * 8)); m.P("foreR").localRotation = Quaternion.Euler(-18, 0, 24 * Mathf.Sin(Time.time * 8)); } else { m.P("armR").localRotation = Quaternion.Euler(-a * 30 - 4, 0, 5); m.P("foreR").localRotation = Quaternion.Euler(-16 - 22 * kk - a * 12, 0, 0); } }
            var rt = chest; Swing.Reach(m.P("armR"), m.P("foreR"), tool.transform.TransformPoint(Swing.GripR(n)), rt.right * .7f - rt.up - rt.forward * .3f); var gl = Swing.GripL(n);
            if (gl != null) Swing.Reach(m.P("armL"), m.P("foreL"), tool.transform.TransformPoint(gl.Value), -rt.right * .7f - rt.up - rt.forward * .2f); else { float a = Mathf.Clamp(fL.z / .5f, -1.2f, 1.2f) * k; m.P("armL").localRotation = Quaternion.Euler(a * 30 - 4 - 34 * kn + (gait.air ? -30 : 0), 0, -5 - (gait.air ? 28 : 0)); m.P("foreL").localRotation = Quaternion.Euler(-16 - 22 * k + a * 12 - 26 * kn, 0, 0); }
            Rest(k, busy, dt);
        }
    }
}
