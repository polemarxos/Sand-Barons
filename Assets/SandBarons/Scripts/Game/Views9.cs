using System.Collections.Generic; using UnityEngine;
namespace SandBarons
{
    /// <summary>0.12: machines show their level and their work: sand that pours, buckets that fill, smoke, trembling; people climb in and out.</summary>
    public partial class Views
    {
        static readonly Color[] LevelCol = { Color.white, new Color(.08f, .42f, .46f), new Color(.13f, .13f, .16f) };
        BView Raise(Building o, float born)
        {
            var v = new BView { b = o, m = Model.Make(ModelName(o.kind), transform), born = born, rot = o.rot, lv = o.lv }; if (o.kind == BKind.Belt) PoseBelt(v); else { Pose(w, o, v.m.transform); FixExit(v.m, o); } if (o.kind == BKind.DronePort) v.drone = Model.Make("drone", transform).transform;
            if (o.lv > 0 && World.Better(o.kind) > 0) { Grow(v.m, o); v.m.Dye("paint", LevelCol[o.lv]); } b[o.id] = v; return v;
        }
        /// <summary>A new level brings new parts. Each hangs on the part of the machine that has the same name, so it turns and swings with it.</summary>
        static void Grow(Model m, Building o) { var u = Model.Make(ModelName(o.kind) + "_up" + o.lv, m.transform); foreach (var q in u.parts) { var on = m.P(q.Key); if (on) { q.Value.SetParent(on, true); q.Value.name = "grown"; } else Debug.LogError("no part " + q.Key + " on " + o.kind); } Object.Destroy(u.gameObject); }
        public int Grown(int id) { int n = 0; if (b.TryGetValue(id, out var v)) foreach (var t in v.m.GetComponentsInChildren<Transform>(true)) if (t.name == "grown") n++; return n; }
        void Lower(int id) { var v = b[id]; Destroy(v.m.gameObject); if (v.drone) Destroy(v.drone.gameObject); if (v.extra) Destroy(v.extra.gameObject); b.Remove(id); }
        readonly List<Building> again = new List<Building>();
        /// <summary>What was turned, moved or made better is set up anew.</summary>
        void Changed() { again.Clear(); foreach (var o in w.list) if (o.kind != BKind.Belt && b.TryGetValue(o.id, out var v) && (v.rot != o.rot || v.lv != o.lv)) again.Add(o); foreach (var o in again) { Lower(o.id); Raise(o, .35f); } }
        public void TestRest(int id, int act) { if (av.TryGetValue(id, out var a)) a.Force = act; }
        public void Glint(Vector3 p) => dust.Hit(p);
        /// <summary>The moment a machine reaches a new level.</summary>
        public void Better(int id) { if (!w.byId.TryGetValue(id, out var o)) return; float r = o.Def.w * .5f; for (int i = 0; i < 26; i++) { float a = i * .2417f; dust.Spark(new Vector3(o.CX + Mathf.Cos(a) * r, o.y + .2f + i % 5 * .35f, o.CZ + Mathf.Sin(a) * r)); } dust.Puff(new Vector3(o.CX, o.y + .3f, o.CZ), 1.2f, 8, .7f); }

        // ---------------- work that can be seen
        public int Poured; bool stepped; float lastFrac, bandPace;
        static readonly Color[] SandCol = { Color.white, new Color(.90f, .64f, .39f), new Color(.60f, .20f, .09f), new Color(.17f, .15f, .18f) };
        void Alive(BView v, Vector3 cam, float dt)
        {
            var o = v.b; if (v.pow < .1f || v.born < 1 || o.broken) return; var t = v.m.transform; float d = (t.position - cam).sqrMagnitude; if (d > 4900) return;
            switch (o.kind)
            {
                case BKind.Pump: case BKind.Intake: case BKind.Funnel: case BKind.RobotHub: case BKind.Blower: { float s = Mathf.Sin(v.spin * 71) * .0035f * v.pow; t.localScale = new Vector3(1 - s, 1 + s * 1.6f, 1 + s); break; }
                case BKind.Digger: if (v.exhaust > 0) v.exhaust -= dt; else { v.exhaust = .16f; var tu = v.m.P("turret"); dust.Fume(tu.TransformPoint(new Vector3(.4f, 1.34f, -.6f)), .55f + .2f * o.lv); } break;
            }
            if (o.kind == BKind.Pump) { if (v.exhaust > 0) v.exhaust -= dt; else { v.exhaust = .22f; dust.Fume(t.TransformPoint(new Vector3(-.8f, 2.3f, -.8f)), .6f); } }
        }
        /// <summary>Sand in the buckets of a digger: it comes up on the near side and falls out over the top.</summary>
        void Buckets(BView v, Transform wheel, Transform arm)
        {
            if (v.scoop == null) { v.scoop = new Transform[8]; for (int i = 0; i < 8; i++) { var g = new GameObject("scoop"); g.transform.SetParent(arm, false); g.AddComponent<MeshFilter>().sharedMesh = im[1]; g.AddComponent<MeshRenderer>().sharedMaterial = mm[1]; v.scoop[i] = g.transform; } }
            float turn = v.spin * 200; for (int i = 0; i < 8; i++) { float a = Mathf.Repeat(i * 45 + turn, 360), k = v.pow < .15f ? 0 : a > 175 && a < 350 ? Mathf.Clamp01((a - 175) / 25) * Mathf.Clamp01((350 - a) / 22) : 0; var s = v.scoop[i]; if (s.gameObject.activeSelf != k > .02f) s.gameObject.SetActive(k > .02f); if (k <= .02f) continue; float r = a * Mathf.Deg2Rad; s.localPosition = wheel.localPosition + new Vector3(0, Mathf.Cos(r), Mathf.Sin(r)) * .655f; s.localRotation = Quaternion.Euler(a, 0, 0); s.localScale = new Vector3(.95f, 1.25f, .60f) * k; }
            if (v.pow > .3f && Random.value < Time.deltaTime * 24) dust.Grains(wheel.position + arm.up * .55f - arm.forward * .12f, 7, .5f, Vector3.down - arm.forward * .5f, .14f);
        }
        /// <summary>A load goes over the edge of a belt into a machine, or drops out of one onto a belt.</summary>
        void Pour(BView v, Vector3 cam)
        {
            var o = v.b; if (o.slot == null || !stepped) return; int last = (int)o.slot[3], first = (int)o.slot[0]; var t = v.m.transform; bool near = (t.position - cam).sqrMagnitude < 1200;
            if (near && v.shape.into != null && !World.Split(v.shape.into.kind) && v.was3 != 0 && (last == 0 || (o.moved & 8) != 0)) { var p = t.TransformPoint(new Vector3(0, v.shape.h1 + .42f, .62f)); Poured++; dust.Fall(p, SandCol[v.was3], 16, t.forward * .9f); if (Random.value < .3f) dust.Puff(p + Vector3.down * .1f, .3f, 1, .15f); }
            if (near && first != 0 && (v.was0 == 0 || (o.moved & 1) != 0) && v.shape.turn == 0) { var from = w.At(o.x - World.DX(o.rot), o.z - World.DZ(o.rot)); if (from != null && from.kind != BKind.Belt && !World.Split(from.kind)) dust.Fall(t.TransformPoint(new Vector3(0, v.shape.h0 + .66f, -.42f)), SandCol[first], 9, t.forward * .25f); }
            v.was3 = last; v.was0 = first;
        }

        // ---------------- in and out of cars
        class Climb { public float t; public int car; public bool into; public Vector3 from; } readonly Dictionary<int, Climb> climbs = new Dictionary<int, Climb>(); readonly Dictionary<int, int> sits = new Dictionary<int, int>();
        public float ClimbHold; public float ClimbNow(int id) => climbs.TryGetValue(id, out var c) ? c.t : 0; public GameObject Nearest(string n) { var cam = Game.I.cam.transform.position; GameObject g = null; float bd = 1e9f; foreach (var q in scenery) if (q && q.name == n) { float d = (q.transform.position - cam).sqrMagnitude; if (d < bd) { bd = d; g = q; } } return g; }
        static Vector3 SeatAt(VKind k, bool mate) => k == VKind.Truck || k == VKind.Sweeper ? new Vector3(mate ? .42f : -.42f, .46f, .66f) : k == VKind.Buggy ? new Vector3(mate ? .3f : -.3f, -.06f, -.32f) : new Vector3(0, .62f, -.55f);
        bool Climbs(int player) => climbs.TryGetValue(player, out var c) && c.into;
        /// <summary>Shows somebody on his way to the seat or down from it. True while it lasts.</summary>
        bool ClimbTick(Avatar a, float dt)
        {
            int id = a.p.id, veh = Mathf.Max(0, a.p.veh); sits.TryGetValue(id, out int was); if (veh != was) { sits[id] = veh; int car = veh != 0 ? veh : was; if (cars.ContainsKey(car)) climbs[id] = new Climb { car = car, into = veh != 0, from = a.transform.position }; }
            if (!climbs.TryGetValue(id, out var c)) return false; var v = w.cars.Find(q => q.id == c.car); if (v == null || !cars.TryGetValue(c.car, out var cv)) { climbs.Remove(id); return false; }
            if (c.t >= 1) { climbs.Remove(id); return false; } c.t = ClimbHold > 0 ? ClimbHold : Mathf.Min(1, c.t + dt / .62f); bool mate = v.mate == id; var seat = cv.m.transform.TransformPoint(SeatAt(v.kind, mate) + new Vector3(0, -.1f, 0)); var ground = c.into ? c.from : new Vector3(a.p.x, a.p.y, a.p.z); float k = c.into ? c.t : 1 - c.t, e = k * k * (3 - 2 * k);
            var p = Vector3.Lerp(ground, seat, e) + Vector3.up * Mathf.Sin(k * Mathf.PI) * .38f; var to = c.into ? cv.m.transform.eulerAngles.y : a.p.yaw; a.Boarding(p, Mathf.LerpAngle(a.transform.eulerAngles.y, to, dt * 9), k); return true;
        }

        // ---------------- a worm under the sand lifts the ground over it
        readonly Dictionary<int, GameObject> humps = new Dictionary<int, GameObject>(); static Mesh hump;
        void Humps(Vector3 cam, float dt)
        {
            gone.Clear(); foreach (int k in humps.Keys) if (!w.worms.Exists(o => o.id == k)) gone.Add(k); foreach (int k in gone) { Destroy(humps[k]); humps.Remove(k); } if (!hump) { hump = Lump(1, .42f, 11); var hc = new Color32[hump.vertexCount]; for (int i = 0; i < hc.Length; i++) hc[i] = new Color32(0, 90, 255, 0); hump.colors32 = hc; }
            foreach (var o in w.worms)
            {
                if (!humps.TryGetValue(o.id, out var g)) { g = humps[o.id] = new GameObject("hump"); g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = hump; g.AddComponent<MeshRenderer>().sharedMaterial = Ground.Mat; g.transform.localScale = Vector3.zero; }
                float gy = w.f.Height(o.x, o.z), under = gy - o.y, s = o.Size, k = o.st == WormState.Waiting || o.st == WormState.Unloading ? 0 : Mathf.Clamp01((under + .4f) / .8f) * Mathf.Clamp01((5.5f * s - under) / (2 * s)); var want = new Vector3(1.9f, 1.15f, 2.7f) * (s * k); g.transform.localScale = Vector3.Lerp(g.transform.localScale, want, 1 - Mathf.Exp(-dt * 4)); bool on = g.transform.localScale.y > .05f; if (g.activeSelf != on && !on) { g.transform.position = new Vector3(o.x, gy - .15f, o.z); } g.GetComponent<MeshRenderer>().enabled = on; if (!on) continue;
                g.transform.SetPositionAndRotation(new Vector3(o.x, gy - .20f * s, o.z), Lie(w.f, o.x, o.z, o.yaw * Mathf.Rad2Deg, 2 * s, 1.6f * s)); if ((g.transform.position - cam).sqrMagnitude > 10000) continue; var f = g.transform.forward; if (Random.value < dt * 22) { var r = Random.insideUnitCircle; dust.Run(g.transform.TransformPoint(new Vector3(r.x * .7f, .30f, r.y * .7f)), (g.transform.right * Mathf.Sign(r.x) - f * .4f).normalized, .5f); }
            }
        }
        void End9() { foreach (var g in humps.Values) Destroy(g); humps.Clear(); climbs.Clear(); sits.Clear(); }
    }
}
