using System.Collections.Generic; using UnityEngine; using UnityEngine.Rendering;
namespace SandBarons
{
    /// <summary>What came with 0.9: hoses and pipes, the crane, dynamite, camels, scorpions, bandits, the lost one, the wrecks, quicksand, hawks, ropes.</summary>
    public partial class Views
    {
        /// <summary>A round tube along points. The mesh is used again when there is one.</summary>
        static readonly List<Vector3> tuV = new List<Vector3>(), tuN = new List<Vector3>(); static readonly List<Color32> tuC = new List<Color32>(); static readonly List<int> tuT = new List<int>();
        static Mesh Tube(List<Vector3> p, float r, Mesh m = null, int A = 10)
        {
            int n = p.Count; tuV.Clear(); tuN.Clear(); tuC.Clear(); bool same = m && m.vertexCount == n * (A + 1); var up = Vector3.up; for (int i = 0; i < n; i++)
            {
                var d = (p[Mathf.Min(n - 1, i + 1)] - p[Mathf.Max(0, i - 1)]).normalized; var s = i > 0 ? (up - d * Vector3.Dot(up, d)).normalized : Vector3.Cross(Mathf.Abs(d.y) > .98f ? Vector3.right : Vector3.up, d).normalized; up = s; var u = Vector3.Cross(d, s); for (int a = 0; a <= A; a++) { float q = a * Mathf.PI * 2 / A; var o = s * Mathf.Cos(q) + u * Mathf.Sin(q); tuV.Add(p[i] + o * r); tuN.Add(o); tuC.Add(new Color32((byte)(o.y < -.5f ? 140 : 230), 0, 0, 255)); }
            }
            if (!m) m = new Mesh(); else if (!same) m.Clear(); m.SetVertices(tuV); m.SetNormals(tuN); m.SetColors(tuC); if (!same) { tuT.Clear(); for (int i = 0; i < n - 1; i++) for (int a = 0; a < A; a++) { int b0 = i * (A + 1) + a; tuT.Add(b0); tuT.Add(b0 + A + 1); tuT.Add(b0 + 1); tuT.Add(b0 + 1); tuT.Add(b0 + A + 1); tuT.Add(b0 + A + 2); } m.SetTriangles(tuT, 0); } m.RecalculateBounds(); return m;
        }
        GameObject Pipe(string n, string mat) { var g = new GameObject(n); g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>(); g.AddComponent<MeshRenderer>().sharedMaterial = Mats.Get(mat); return g; }

        // ---------------- pumps: a hose to the sand, a pipe to the far end
        class Line { public GameObject pipe, hose, noz; public readonly List<GameObject> feet = new List<GameObject>(); public int to = -1; public float[] y; public Vector3 a, b, mouth; public float wait; public bool lies; } readonly Dictionary<int, Line> lines = new Dictionary<int, Line>();
        void KillLine(Line l) { if (l.pipe) { Destroy(l.pipe.GetComponent<MeshFilter>().sharedMesh); Destroy(l.pipe); } if (l.hose) { Destroy(l.hose.GetComponent<MeshFilter>().sharedMesh); Destroy(l.hose); } if (l.noz) Destroy(l.noz); foreach (var g in l.feet) Destroy(g); }
        static readonly List<Vector3> hoseA = new List<Vector3>(), hoseB = new List<Vector3>();
        void Pumps(float dt)
        {
            gone.Clear(); foreach (int k in lines.Keys) if (!w.byId.TryGetValue(k, out var q) || q.kind != BKind.Pump) gone.Add(k); foreach (int k in gone) { KillLine(lines[k]); lines.Remove(k); }
            foreach (var v in b.Values)
            {
                var o = v.b; if (o.kind != BKind.Pump) continue; if (!lines.TryGetValue(o.id, out var l)) lines[o.id] = l = new Line { pipe = Pipe("pipe", "copper"), hose = Pipe("hose", "rubber"), noz = Model.Make("nozzle", transform).gameObject }; var end = w.OutletOf(o); l.pipe.SetActive(end != null); if (end == null) { foreach (var g in l.feet) Destroy(g); l.feet.Clear(); l.to = -1; }
                l.wait -= dt; if (end != null && l.wait <= 0) { l.wait = .7f; LayPipe(l, v, end); }
                // the hose hangs from the swivel and lies down to its mouth
                var tu = v.m.P("turret"); Vector3 want; if (o.fed > 0) { float a = o.turn * Mathf.Deg2Rad, r = o.fed * .1f; want = new Vector3(o.CX + Mathf.Sin(a) * r, 0, o.CZ + Mathf.Cos(a) * r); } else want = l.lies ? l.mouth : v.m.transform.TransformPoint(new Vector3(0, 0, 3.2f)); want.y = w.f.Height(want.x, want.z); if (!l.lies) { l.lies = true; l.mouth = want; } float away = (v.m.transform.position - Game.I.cam.transform.position).sqrMagnitude; if (away > 8100 && Time.frameCount % 60 != o.id % 60) continue; bool moves = (want - l.mouth).sqrMagnitude > 4e-4f && (Time.frameCount + o.id) % (away < 900 ? 1 : away < 2500 ? 3 : 9) == 0; l.mouth = Vector3.MoveTowards(l.mouth, want, dt * (away > 8100 ? 96 : 1.6f)); l.mouth.y = w.f.Height(l.mouth.x, l.mouth.z);
                var dir = l.mouth - tu.position; float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg; tu.rotation = Quaternion.RotateTowards(tu.rotation, Quaternion.Euler(0, yaw, 0), dt * 60); if (v.m.P("fan")) v.m.P("fan").localRotation = Quaternion.Euler(0, v.spin * 400, 0);
                l.noz.transform.position = l.mouth - Vector3.up * .06f; l.noz.transform.rotation = Quaternion.Euler(0, yaw, 0); if (moves || Time.frameCount % 60 == o.id % 60)
                {
                    var from = tu.TransformPoint(new Vector3(0, .65f, .80f)); var top = l.mouth + Vector3.up * .82f; float far = new Vector2(top.x - from.x, top.z - from.z).magnitude; var pts = hoseA; var q = hoseB; pts.Clear(); for (int i = 0; i <= 22; i++) { float t = i / 22f; var p = Vector3.Lerp(from, top, t); float drop = Mathf.Max(0, t - .08f), g = w.f.Height(p.x, p.z) + .22f; float y = Mathf.Lerp(from.y, g, Mathf.SmoothStep(0, 1, t * 2.6f)); if (t > .82f) y = Mathf.Lerp(y, top.y + .35f * Mathf.Sin((t - .82f) / .18f * Mathf.PI), Mathf.SmoothStep(0, 1, (t - .82f) / .18f)); p += Vector3.Cross(Vector3.up, dir).normalized * (Mathf.Sin(t * 6.28f) * .05f * far); pts.Add(new Vector3(p.x, Mathf.Max(y, g - .05f), p.z)); }
                    for (int k = 0; k < 2; k++) { q.Clear(); q.Add(pts[0]); for (int i = 0; i < pts.Count - 1; i++) { q.Add(Vector3.Lerp(pts[i], pts[i + 1], .25f)); q.Add(Vector3.Lerp(pts[i], pts[i + 1], .75f)); } q.Add(pts[pts.Count - 1]); (pts, q) = (q, pts); if (k == 0) for (int n = 0; n < 4; n++) { var was = pts[0]; for (int i = 1; i < pts.Count - 1; i++) { var now = pts[i]; pts[i] = (was + now * 2 + pts[i + 1]) * .25f; was = now; } } }
                    var mf = l.hose.GetComponent<MeshFilter>(); mf.sharedMesh = Tube(pts, .17f, mf.sharedMesh);
                }
                if (v.pow > .3f && o.on && (l.mouth - Game.I.cam.transform.position).sqrMagnitude < 2500) { if (Random.value < dt * 7) dust.Puff(l.mouth + Vector3.up * .1f, .7f, 1, .3f); if (Random.value < dt * 30) { var r = Random.insideUnitCircle.normalized * .75f; var p = l.mouth + new Vector3(r.x, .08f, r.y); dust.Grains(p, 7, 1.6f, new Vector3(-r.x, .35f, -r.y), .12f); } if (end != null && Random.value < dt * 5) dust.Puff(new Vector3(end.CX, end.y + 1.5f, end.CZ), .3f, 1, .2f); }
            }
        }
        /// <summary>Straight to the pipe end, over dunes and machines, on little legs. Laid again when the ground under it has moved.</summary>
        void LayPipe(Line l, BView v, Building end)
        {
            Vector3 a = v.m.transform.TransformPoint(new Vector3(0, 1.5f, -1.32f)), e = new Vector3(end.CX, end.y + 1.62f, end.CZ) - Quaternion.Euler(0, end.rot * 90, 0) * Vector3.forward * .15f; float far = new Vector2(e.x - a.x, e.z - a.z).magnitude; int n = Mathf.Max(4, Mathf.CeilToInt(far / 1.5f)); var y = new float[n + 1]; for (int i = 0; i <= n; i++) { float x = Mathf.Lerp(a.x, e.x, i / (float)n), z = Mathf.Lerp(a.z, e.z, i / (float)n), g = w.f.Height(x, z) + .55f; for (int q = -1; q <= 1; q++) { float t = Mathf.Clamp01((i + q * .5f) / n), X = Mathf.Lerp(a.x, e.x, t), Z = Mathf.Lerp(a.z, e.z, t); var o = w.At(Mathf.FloorToInt(X), Mathf.FloorToInt(Z)); if (o != null && o != v.b && o != end) g = Mathf.Max(g, o.y + Mathf.Min(6.2f, Solid[(int)o.kind]) + .7f); } y[i] = g; }
            y[0] = Mathf.Max(y[0], a.y + .35f); y[n] = Mathf.Max(y[n], e.y + .35f); for (int k = 0; k < 3; k++) { var c = (float[])y.Clone(); for (int i = 1; i < n; i++) y[i] = Mathf.Max(c[i], (c[i - 1] + c[i + 1]) * .5f - .06f); }
            bool same = l.to == end.id && l.y != null && l.y.Length == y.Length && (l.a - a).sqrMagnitude < .01f && (l.b - e).sqrMagnitude < .01f; if (same) for (int i = 0; i <= n && same; i++) if (Mathf.Abs(l.y[i] - y[i]) > .14f) same = false; if (same) return; l.to = end.id; l.y = y; l.a = a; l.b = e;
            var p = new List<Vector3> { a }; for (int i = 0; i <= n; i++) p.Add(new Vector3(Mathf.Lerp(a.x, e.x, i / (float)n), y[i], Mathf.Lerp(a.z, e.z, i / (float)n))); p.Add(e); for (int k = 0; k < 2; k++) { var q = new List<Vector3> { p[0] }; for (int i = 0; i < p.Count - 1; i++) { q.Add(Vector3.Lerp(p[i], p[i + 1], .25f)); q.Add(Vector3.Lerp(p[i], p[i + 1], .75f)); } q.Add(p[p.Count - 1]); p = q; }
            var mf = l.pipe.GetComponent<MeshFilter>(); mf.sharedMesh = Tube(p, .155f, mf.sharedMesh); foreach (var g in l.feet) Destroy(g); l.feet.Clear(); var rot = Quaternion.LookRotation(new Vector3(e.x - a.x, 0, e.z - a.z)); for (int i = 2; i < n - 1; i += 3) { float x = Mathf.Lerp(a.x, e.x, i / (float)n), z = Mathf.Lerp(a.z, e.z, i / (float)n); if (y[i] - w.f.Height(x, z) > 1.5f) continue; var f = Model.Make("pipefoot", transform); f.transform.SetPositionAndRotation(new Vector3(x, y[i] - .17f, z), rot); l.feet.Add(f.gameObject); }
        }

        // ---------------- cranes
        void Cranes(BView v, float dt)
        {
            var o = v.b; var m = v.m; var tu = m.P("turret"); var cab = m.P("cable"); var gr = m.P("grab"); if (gr.parent != tu) { cab.SetParent(tu, true); gr.SetParent(tu, true); m.P("jawL").SetParent(gr, true); m.P("jawR").SetParent(gr, true); v.rest = gr.localPosition; v.yawV = o.turn == 0 || o.turn == 3 ? 180 : 0; v.fly = -.4f; }
            float to = o.turn == 0 || o.turn == 3 ? 180 : 0; bool swings = o.turn == 1 || o.turn == 3; v.shot = Mathf.MoveTowards(v.shot, swings ? 1 : 0, dt * 2.2f); if (v.shot > .5f || !swings) v.yawV = Mathf.MoveTowards(v.yawV, to, dt * 110 * Mathf.Max(.25f, v.pow)); tu.localRotation = Quaternion.Euler(0, Mathf.SmoothStep(0, 180, v.yawV / 180) , 0);
            World.Under(o, v.yawV > 90 ? -1 : 1, out float x, out float z); float g = w.f.Height(x, z); var h = w.At(Mathf.FloorToInt(x), Mathf.FloorToInt(z)); if (h != null) g = Mathf.Max(g, h.y + Mathf.Min(4, Solid[(int)h.kind])); foreach (var c in w.cars) if (c.kind == VKind.Truck && new Vector2(c.x - x, c.z - z).magnitude < 4) g = Mathf.Max(g, c.y + 2.1f); float low = Mathf.Clamp(tu.position.y + v.rest.y - (g + 1.15f), .3f, 4.6f), down = Mathf.Lerp(low, .35f, v.shot); v.fly = Mathf.Lerp(v.fly, down, 1 - Mathf.Exp(-dt * 3.5f)); float sway = Mathf.Sin(Time.time * 1.9f + o.id) * (.6f + 3 * v.shot);
            gr.localPosition = v.rest - Vector3.up * v.fly; gr.localRotation = Quaternion.Euler(sway, 0, sway * .6f); cab.localScale = new Vector3(1, 1 + v.fly, 1); float open = o.Total > 0 ? 0 : 26; v.spin = 0; v.baseY = Mathf.MoveTowards(v.baseY, open, dt * 60); m.P("jawL").localRotation = Quaternion.Euler(0, 0, -v.baseY); m.P("jawR").localRotation = Quaternion.Euler(0, 0, v.baseY);
            if (o.Total > 0) { int k = 1; for (int i = 1; i < Rules.Items; i++) if (o.stock[i] > o.stock[k]) k = i; for (int i = 0; i < 3; i++) inst[k].Add(Matrix4x4.TRS(gr.TransformPoint(new Vector3(0, -.42f + .02f * i, -.24f + i * .24f)), Quaternion.Euler(0, i * 70, 0), Vector3.one * 1.5f)); }
        }

        // ---------------- dynamite
        void Fuses(BView v, float dt) { var s = v.m.P("spark"); s.gameObject.SetActive(v.b.on); if (!v.b.on) return; s.localScale = Vector3.one * Random.Range(.7f, 1.5f); for (int i = 0; i < 2; i++) if (Random.value < dt * 50) dust.Hit(s.position); if (Random.value < dt * 9) dust.Smoke(s.position); }
        class Flash { public Light l; public float t, k = 9; } readonly List<Flash> flashes = new List<Flash>();
        public void Blow(Vector3 p)
        {
            for (int i = 0; i < 9; i++) dust.Puff(p + Vector3.up * i * .7f, 5.5f - i * .3f, 6, 3.4f); for (int i = 0; i < 16; i++) { float a = i * .3927f; dust.Puff(p + new Vector3(Mathf.Cos(a), .1f, Mathf.Sin(a)) * 4.5f, 3.4f, 2, .7f); dust.Grains(p + Vector3.up * .5f, 60, 11, (new Vector3(Mathf.Cos(a), 1.7f, Mathf.Sin(a))).normalized, 1.6f); } for (int i = 0; i < 40; i++) dust.Hit(p + Random.insideUnitSphere * 1.5f + Vector3.up); for (int i = 0; i < 12; i++) dust.Smoke(p + Random.insideUnitSphere * 2.5f + Vector3.up * 2);
            var l = new GameObject("flash").AddComponent<Light>(); l.transform.SetParent(transform, false); l.transform.position = p + Vector3.up * 2.5f; l.range = 45; l.color = new Color(1, .66f, .3f); l.intensity = 9; flashes.Add(new Flash { l = l });
        }

        // ---------------- everybody who walks
        class BeastView { public Beast o; public Model m; public Avatar a; public Player p; public Vector3 pos; public float yaw, ph, lie, bite; public GameObject sack, lamp; public Light light; public bool dyed; public Transform[] leg, shin; public float sit, still, bark, yap = 1; public Vector2 look; public WormView worm; public Worm pup; public int ate; public float eatT; } readonly Dictionary<int, BeastView> beasts = new Dictionary<int, BeastView>(); static readonly string[] L4 = { "FL", "BL", "FR", "BR" };
        void KillBeast(BeastView v) { v.worm?.Kill(); if (v.m) Destroy(v.m.gameObject); if (v.a) Destroy(v.a.gameObject); }
        public Vector3 MouthOf(int id) => lines.TryGetValue(id, out var l) ? l.mouth : Vector3.zero; public Vector3 BeastAt(int id) => beasts.TryGetValue(id, out var v) ? v.pos : Vector3.zero;
        void Beasts(Vector3 cam, float dt)
        {
            foreach (var o in w.beasts) if (!beasts.ContainsKey(o.id))
            {
                var v = new BeastView { o = o, pos = new Vector3(o.x, w.f.Height(o.x, o.z), o.z), yaw = o.yaw * Mathf.Rad2Deg }; if (o.kind == BeastKind.Camel) { v.m = Model.Make("camel", transform); v.leg = new Transform[4]; v.shin = new Transform[4]; for (int i = 0; i < 4; i++) { v.leg[i] = v.m.P("leg" + L4[i]); v.shin[i] = v.m.P("shin" + L4[i]); v.shin[i].SetParent(v.leg[i], true); v.leg[i].SetParent(v.m.P("body"), true); } v.m.P("head").SetParent(v.m.P("neck"), true); foreach (var n in new[] { "neck", "tail", "bags", "load" }) v.m.P(n).SetParent(v.m.P("body"), true); }
                else if (o.kind == BeastKind.Fox) MakeFox(v); else if (o.kind == BeastKind.Pup) { v.pup = new Worm { id = o.id, x = o.x, z = o.z, y = v.pos.y, yaw = o.yaw, little = World.PupSize(o), name = "" }; v.worm = new WormView(transform, v.pup, dust); v.ate = o.target; } else if (o.kind == BeastKind.Scorpion) { v.m = Model.Make("scorpion", transform); foreach (var n in new[] { "tail", "clawL", "clawR", "leg0L", "leg0R", "leg1L", "leg1R" }) v.m.P(n).SetParent(v.m.P("body"), true); v.m.transform.localScale = Vector3.one * 1.25f; }
                else
                {
                    bool bad = o.kind == BeastKind.Bandit, hand = o.kind == BeastKind.Worker; v.p = new Player { id = 2000 + o.id, x = o.x, y = v.pos.y, z = o.z, yaw = v.yaw, look = hand ? Looks.Pack((int)(Hash(o.owner, 91) * 12), new[] { 0, 1, 4, 7, 3, 5 }[(int)(Hash(o.owner, 92) * 6)], 0) : bad ? Looks.Pack(o.id % 3 == 0 ? 1 : 6, 6, 0) : Looks.Pack(2, 1, 2) }; v.a = new GameObject(bad ? "bandit" : "lost one").AddComponent<Avatar>(); v.a.transform.SetParent(transform, false); v.a.w = w; v.a.dust = dust; v.a.plain = !hand; if (hand) { v.p.tool = 2; v.a.face = new[] { 1, 3, 4 }[o.owner % 3]; } v.a.Init(v.p); if (bad) { v.a.Hang("lantern", "foreR", new Vector3(.30f, .62f, .10f)); v.sack = v.a.Hang("sack", "chest", Vector3.zero); v.light = new GameObject("l").AddComponent<Light>(); v.light.transform.SetParent(v.a.transform, false); v.light.transform.localPosition = new Vector3(.5f, .8f, .4f); v.light.range = 7; v.light.color = new Color(1, .7f, .35f); v.light.shadows = LightShadows.None; }
                }
                beasts[o.id] = v;
            }
            gone.Clear(); foreach (int k in beasts.Keys) if (!w.beasts.Exists(o => o.id == k)) gone.Add(k); foreach (int k in gone) { if (beasts[k].o.kind == BeastKind.Scorpion) dust.Puff(beasts[k].pos, .5f, 3, .3f); KillBeast(beasts[k]); beasts.Remove(k); }
            foreach (var o in w.beasts)
            {
                var v = beasts[o.id]; v.o = o; if (o.kind == BeastKind.Pup) { PupMove(v, cam, dt); continue; } var to = new Vector3(o.x, w.f.Height(o.x, o.z), o.z); if (o.kind == BeastKind.Camel || o.kind == BeastKind.Scorpion) to.y = w.f.Height(o.x, o.z); var was = v.pos; v.pos = (to - v.pos).sqrMagnitude > 36 ? to : Vector3.Lerp(v.pos, to, 1 - Mathf.Exp(-dt * 8)); float ty = o.yaw * Mathf.Rad2Deg; v.yaw = Mathf.LerpAngle(v.yaw, ty, 1 - Mathf.Exp(-dt * 7)); float sp = new Vector2(v.pos.x - was.x, v.pos.z - was.z).magnitude / Mathf.Max(dt, 1e-3f); bool near = (v.pos - cam).sqrMagnitude < 160 * 160;
                if (v.a) { bool seen = near && !(o.kind == BeastKind.Lost && o.st == 2) && !(o.kind == BeastKind.Worker && o.st == 7) && !World.Below(cam.y); if (v.a.gameObject.activeSelf != seen) v.a.gameObject.SetActive(seen); if (!seen) continue; v.p.x = to.x; v.p.z = to.z; v.p.y = to.y - (o.kind == BeastKind.Bandit ? 0 : 0); v.p.yaw = v.yaw; if (o.kind == BeastKind.Bandit && o.st == 1) { v.p.pitch = 30; v.a.emote = 4; v.a.emoteT = .3f; } else if (o.kind == BeastKind.Worker) { bool dig = o.st == 2; v.a.job = o.st == 5 ? 5 : 0; v.a.stand = o.st == 5; v.p.anim = (byte)(dig ? 1 : 0); v.p.pitch = dig ? 26 : 0; v.p.sand = o.load * 10; } else v.p.pitch = 0; v.a.wave = o.kind == BeastKind.Lost && o.st == 0; v.a.Tick(dt); if (v.sack) v.sack.SetActive(o.load > 0); if (v.light) v.light.intensity = 1.6f * (1 - Env.DayK) + .1f; continue; }
                if (v.m.gameObject.activeSelf != near) v.m.gameObject.SetActive(near); if (!near) continue; if (o.kind == BeastKind.Camel) CamelMove(v, sp, dt); else if (o.kind == BeastKind.Fox) FoxMove(v, sp, dt); else ScorpionMove(v, sp, dt);
            }
        }
        /// <summary>A camel walks with both legs of one side together, and its neck swings along.</summary>
        void CamelMove(BeastView v, float sp, float dt)
        {
            var o = v.o; var m = v.m; float k = Mathf.Clamp01(sp / 1.2f), run = Mathf.Clamp01((sp - 3) / 3); v.ph += dt * (sp > .1f ? 1.1f + sp * .62f : 0) * 2.2f; bool lies = w.storm > 0 && o.st < 3; v.lie = Mathf.MoveTowards(v.lie, lies ? 1 : 0, dt * .6f); float li = Mathf.SmoothStep(0, 1, v.lie), T = Time.time + o.id; var bd = m.P("body");
            m.transform.SetPositionAndRotation(v.pos, Lie(w.f, v.pos.x, v.pos.z, v.yaw, .3f, .8f)); bd.localPosition = new Vector3(0, 1.35f - li * .86f + Mathf.Abs(Mathf.Sin(v.ph)) * .045f * k, 0); bd.localRotation = Quaternion.Euler(Mathf.Sin(v.ph * 2) * 1.6f * k, 0, Mathf.Sin(v.ph) * 3.2f * k);
            for (int i = 0; i < 4; i++) { bool back = (i & 1) == 1; float p = v.ph + (i > 1 ? Mathf.PI : 0) + (back ? -.5f : 0) + run * (back ? 1.3f : 0), sw = Mathf.Sin(p) * (22 + 14 * run) * k, lift = Mathf.Max(0, Mathf.Cos(p)) * (30 + 26 * run) * k; v.leg[i].localRotation = Quaternion.Euler(-sw - lift * .35f + li * (back ? 62 : -78), 0, 0); v.shin[i].localRotation = Quaternion.Euler(lift + li * (back ? -118 : 150), 0, 0); if (back && li < .01f) v.shin[i].localRotation = Quaternion.Euler(lift * .8f, 0, 0); }
            bool eat = o.st == 0 && sp < .1f && Mathf.Repeat(T * .07f, 1) < .45f; v.bite = Mathf.MoveTowards(v.bite, eat ? 1 : 0, dt * .7f); float e = Mathf.SmoothStep(0, 1, v.bite); m.P("neck").localRotation = Quaternion.Euler(Mathf.Sin(v.ph * 2 + .8f) * 4 * k + e * 46 + Mathf.Sin(T * .6f) * 2 - li * 10, Mathf.Sin(T * .33f) * 12 * (1 - k), 0); m.P("head").localRotation = Quaternion.Euler(-Mathf.Sin(v.ph * 2 + .8f) * 4 * k - e * 8 + Mathf.Sin(T * 5) * 1.5f * e, Mathf.Sin(T * .5f) * 10 * (1 - k), Mathf.Sin(T * 2.6f) * 1.5f * (1 - k)); m.P("tail").localRotation = Quaternion.Euler(0, 0, Mathf.Sin(T * 2.1f) * 14);
            m.P("bags").gameObject.SetActive(o.st > 0); float f = o.load / (float)Mathf.Max(1, w.CamelCap); m.P("load").gameObject.SetActive(o.st > 0 && f > .02f); m.P("load").localPosition = m.P("bags").localPosition + new Vector3(0, .17f - .16f * (1 - Mathf.Clamp01(f)), 0); if (sp > 1 && Random.value < dt * 4) dust.Puff(v.pos, .5f, 1, .2f);
        }
        void ScorpionMove(BeastView v, float sp, float dt)
        {
            var m = v.m; v.ph += dt * sp * 7; float k = Mathf.Clamp01(sp / 1.5f), T = Time.time; m.transform.SetPositionAndRotation(v.pos, Lie(w.f, v.pos.x, v.pos.z, v.yaw, .25f, .3f)); foreach (int g in new[] { 0, 1 }) foreach (var s in new[] { "L", "R" }) { float p = v.ph + (g == 0 ^ s == "L" ? 0 : Mathf.PI); m.P("leg" + g + s).localRotation = Quaternion.Euler(0, Mathf.Sin(p) * 17 * k, (s == "L" ? -1 : 1) * Mathf.Max(0, Mathf.Cos(p)) * 13 * k); }
            var me = Game.I.ctl.pos; float d = new Vector2(me.x - v.pos.x, me.z - v.pos.z).magnitude; v.bite = Mathf.MoveTowards(v.bite, v.o.st == 0 && d < 2.6f ? 1 : 0, dt * 4); m.P("tail").localRotation = Quaternion.Euler(Mathf.Sin(T * 3) * 4 + v.bite * (18 + 26 * Mathf.Max(0, Mathf.Sin(T * 9))), 0, Mathf.Sin(T * 2.2f) * 7); foreach (var s in new[] { "L", "R" }) m.P("claw" + s).localRotation = Quaternion.Euler(-v.bite * 24, (s == "L" ? 1 : -1) * (Mathf.Sin(T * 4 + (s == "L" ? 0 : 2)) * 6 - v.bite * 16), 0);
        }

        // ---------------- calls for help
        GameObject wreck; readonly GameObject[] helps = new GameObject[3]; int shownMis; float shownX, sm; public Light alarm;
        void Mission(float dt)
        {
            bool on = w.misOn == 2 && w.mis != World.MLost; if (wreck || helps[0]) if (!on || shownMis != w.mis || shownX != w.misX) { if (wreck) { scenery.Remove(wreck); Destroy(wreck); wreck = null; } for (int i = 0; i < 3; i++) if (helps[i]) { Destroy(helps[i]); helps[i] = null; } } if (!on) return;
            if (!helps[0] && !wreck) { shownMis = w.mis; shownX = w.misX; if (w.mis == World.MPlane) { var m = Model.Make("plane", transform); m.transform.SetPositionAndRotation(new Vector3(w.misX, w.f.Height(w.misX, w.misZ) - .35f, w.misZ), Lie(w.f, w.misX, w.misZ, w.misX * 7 % 360, 1.5f, 3)); wreck = m.gameObject; scenery.Add(wreck); } for (int i = 0; i < w.MisGoal; i++) { var h = Model.Make(w.mis == World.MPlane ? "find_crate" : "probe", transform); h.transform.position = new Vector3(w.misAx[i], w.misAy[i] - .35f, w.misAz[i]); h.transform.rotation = Quaternion.Euler(6, i * 70 + 20, -5); helps[i] = h.gameObject; } }
            for (int i = 0; i < 3; i++) if (helps[i]) { bool free = (w.misGot >> i & 1) == 0; if (helps[i].activeSelf != free) helps[i].SetActive(free); } if (w.mis == World.MProbe && helps[0]) { var li = helps[0].GetComponent<Model>().P("light"); if (li) li.gameObject.SetActive(Time.time % 1 < .5f); }
            if (wreck) { sm -= dt; if (sm < 0) { sm = .22f; dust.Smoke(wreck.transform.TransformPoint(new Vector3(0, 1.1f, 3.1f))); } }
        }
        GameObject radio; void RadioTick() { if (!tentAt) return; if (!radio) { var m = Model.Make("radio", tentAt); m.transform.localPosition = new Vector3(1.55f, .02f, -2.35f); radio = m.gameObject; } var l = radio.GetComponent<Model>().P("light"); l.gameObject.SetActive(w.misOn == 1 && Time.time % .7f < .35f); }

        // ---------------- quicksand
        readonly Vector4[] poolV = new Vector4[9]; static readonly int PoolsID = Shader.PropertyToID("_Pools"); void Quick() { for (int i = 0; i < 9; i++) poolV[i] = i < w.pools.Count && w.Live(w.pools[i]) ? new Vector4(w.pools[i].x, w.pools[i].z, w.pools[i].r, 1) : new Vector4(0, 0, 0, 0); Shader.SetGlobalVectorArray(PoolsID, poolV); }

        // ---------------- hawks: they circle where something lies under the sand
        class Hawk { public Model m; public float a; public Vector3 at; } readonly List<Hawk> hawks = new List<Hawk>();
        void Hawks(Vector3 cam, float dt)
        {
            bool day = Env.DayK > .35f && Env.Storm < .3f && w.ending == 0 && !World.Below(cam.y); while (hawks.Count < 2) { var m = Model.Make("hawk", transform); hawks.Add(new Hawk { m = m, a = hawks.Count * 2 }); }
            for (int i = 0; i < 2; i++)
            {
                var h = hawks[i]; if (h.m.gameObject.activeSelf != day) h.m.gameObject.SetActive(day); if (!day) continue; int slot = Mathf.FloorToInt(w.time / 110 + i * .5f); int best = -1; float bd = 1e9f; for (int k = 0; k < 14; k++) { int f = (int)(Hash(slot * 31 + i, k) * w.finds.Count); if (f < 0 || f >= w.finds.Count) continue; var q = w.finds[f]; if (q.taken || World.Below(q.y) || q.kind == FindKind.Gold) continue; float d = q.x * q.x + q.z * q.z; if (d < bd) { bd = d; best = f; } } if (best < 0) { h.m.gameObject.SetActive(false); continue; }
                var g = w.finds[best]; float r = 9 + 2 * Mathf.Sin(w.time * .13f + i); h.a = w.time * .42f + i * 2; var to = new Vector3(g.x + Mathf.Cos(h.a) * r, w.f.Height(g.x, g.z) + 19 + 3 * Mathf.Sin(w.time * .21f + i * 3), g.z + Mathf.Sin(h.a) * r); if (h.at == Vector3.zero) h.at = to; var was = h.at; h.at = Vector3.MoveTowards(h.at, to, dt * 14); var v = h.at - was; if (v.sqrMagnitude > 1e-7f) h.m.transform.rotation = Quaternion.Slerp(h.m.transform.rotation, Quaternion.LookRotation(v) * Quaternion.Euler(0, 0, 24), 1 - Mathf.Exp(-dt * 4)); h.m.transform.position = h.at; h.m.transform.localScale = Vector3.one * 1.7f; float fl = Mathf.Repeat(w.time * .11f + i * .4f, 1) < .22f ? Mathf.Sin(w.time * 17) * 30 : Mathf.Sin(w.time * 1.4f) * 3 - 7; h.m.P("wingL").localRotation = Quaternion.Euler(0, 0, fl); h.m.P("wingR").localRotation = Quaternion.Euler(0, 0, -fl);
            }
        }

        // ---------------- ropes
        class RopeV { public GameObject g; public float t; public Vector3 a, b; } readonly List<RopeV> ropes = new List<RopeV>();
        /// <summary>Shows a rope between two points for a moment. Call it again and again while it holds.</summary>
        public void Rope(int slot, Vector3 a, Vector3 b, float keep = .35f) { while (ropes.Count <= slot) ropes.Add(new RopeV()); var r = ropes[slot]; if (!r.g) r.g = Pipe("rope", "canvas"); r.t = keep; r.a = a; r.b = b; }
        void Ropes(float dt) { foreach (var r in ropes) { if (!r.g) continue; r.t -= dt; r.g.SetActive(r.t > 0); if (r.t <= 0) continue; var p = new List<Vector3>(); for (int i = 0; i <= 14; i++) { float t = i / 14f; p.Add(Vector3.Lerp(r.a, r.b, t) - Vector3.up * (.14f * Mathf.Sin(t * Mathf.PI) + .02f * Mathf.Sin(Time.time * 22 + t * 9))); } var mf = r.g.GetComponent<MeshFilter>(); mf.sharedMesh = Tube(p, .012f, mf.sharedMesh, 6); } }
        void Tick7(Vector3 cam, float dt) { Pumps(dt); Beasts(cam, dt); Mission(dt); RadioTick(); Hawks(cam, dt); Ropes(dt); if (Time.frameCount % 10 == 0) Quick(); for (int i = flashes.Count - 1; i >= 0; i--) { var f = flashes[i]; f.t += dt; f.l.intensity = f.k * Mathf.Exp(-f.t * 9); if (f.t > .7f) { Destroy(f.l.gameObject); flashes.RemoveAt(i); } } }
        void End7() { foreach (var l in lines.Values) KillLine(l); lines.Clear(); foreach (var v in beasts.Values) KillBeast(v); beasts.Clear(); foreach (var h in hawks) if (h.m) Destroy(h.m.gameObject); hawks.Clear(); if (wreck) { scenery.Remove(wreck); Destroy(wreck); wreck = null; } for (int i = 0; i < 3; i++) if (helps[i]) { Destroy(helps[i]); helps[i] = null; } radio = null; foreach (var f in flashes) if (f.l) Destroy(f.l.gameObject); flashes.Clear(); foreach (var r in ropes) if (r.g) r.g.SetActive(false); }
    }
}
