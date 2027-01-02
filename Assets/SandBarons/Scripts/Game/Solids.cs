using System.Collections.Generic; using UnityEngine;
namespace SandBarons
{
    /// <summary>Everything you can bump into. The shapes come from the models themselves, so you go under a cableway and stop at its legs.</summary>
    public static class Solids
    {
        static readonly Dictionary<string, Shape> made = new Dictionary<string, Shape>(); static readonly HashSet<string> still = new HashSet<string> { "body", "turret", "panel", "out", "drum" }; static readonly HashSet<string> soft = new HashSet<string> { "leaf", "flower", "date", "glow", "leafstem" };
        static Shape Build(string model, Quaternion q, float scale, float exit)
        {
            var s = new Shape(); foreach (var (name, pivot, l) in Model.Parts(model)) { if (!still.Contains(name) && !(name == "gun" && model == "massdriver")) continue; var o = name == "out" ? new Vector3(exit, pivot.y, pivot.z) : pivot; foreach (var (mat, mesh) in l) { if (soft.Contains(mat)) continue; var v = mesh.vertices; var t = mesh.triangles; for (int i = 0; i < v.Length; i++) v[i] = q * ((v[i] + o) * scale); for (int i = 0; i < t.Length; i += 3) { Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]]; s.Add(a.x, a.y, a.z, b.x, b.y, b.z, c.x, c.y, c.z); } } }
            return s.Done();
        }
        public static Shape Of(Building b) { if (b.kind == BKind.Tree) return Of(b.fed); string k = (int)b.kind + "/" + b.rot; if (!made.TryGetValue(k, out var s)) made[k] = s = Build(b.kind.ToString().ToLower(), Quaternion.Euler(0, b.rot * 90, 0), 1, Views.Exit(b).x); return s; }
        /// <summary>Only the trunk of a tree is in the way, thicker as it grows.</summary>
        static Shape Of(int grown) { string k = "tree" + grown / 25; if (!made.TryGetValue(k, out var s)) made[k] = s = Build("tree", Quaternion.identity, .18f + .82f * (grown / 25) / 4f, 0); return s; }
        static readonly Dictionary<GameObject, Shape> rocks = new Dictionary<GameObject, Shape>();
        public static Shape Of(GameObject g, string model) { if (!rocks.TryGetValue(g, out var s)) rocks[g] = s = Build(model, g.transform.rotation, g.transform.localScale.x, 0); return s; }
        public static void Forget() { rocks.Clear(); }
        public static bool Low(BKind k) => Views.Solid[(int)k] <= .45f;
    }

    /// <summary>The solid things round one body, gathered now and then.</summary>
    public class Near
    {
        public struct Round { public float x, z, r, lo, hi; }
        public readonly List<(Shape s, Vector3 at, Building b, Transform t)> l = new List<(Shape, Vector3, Building, Transform)>(); public readonly List<Round> rounds = new List<Round>(); readonly List<Building> low = new List<Building>(); float cx = 1e9f, cz, when; int layout; World w;
        /// <summary>Makes sure the list fits the place asked for.</summary>
        public void At(World world, float x, float z)
        {
            if (w == world && Mathf.Abs(x - cx) < 1.5f && Mathf.Abs(z - cz) < 1.5f && Time.time - when < .25f && layout == w.layout) return; w = world; cx = x; cz = z; when = Time.time; layout = w.layout; l.Clear(); rounds.Clear(); low.Clear(); const float R = 6.5f;
            foreach (var b in w.list) { if (Mathf.Abs(b.CX - x) > R + b.W * .5f + 1 || Mathf.Abs(b.CZ - z) > R + b.D * .5f + 1) continue; if (Solids.Low(b.kind)) low.Add(b); if (b.kind == BKind.Belt) continue; l.Add((Solids.Of(b), new Vector3(b.CX, b.y, b.CZ), b, null)); }
            Game.I.views.Around(x, z, R, this);
        }
        public bool Hit(float x, float z, float lo, float hi, bool fat = false) { if (w.InHull(x, z, lo - .1f)) return true; foreach (var q in l) if (q.s.Hits(x - q.at.x, z - q.at.z, lo - q.at.y, hi - q.at.y, fat)) return true; foreach (var q in rounds) { float a = x - q.x, b = z - q.z, r = q.r + (fat ? .12f : 0); if (a * a + b * b < r * r && lo < q.hi && hi > q.lo) return true; } return false; }
        public float Floor(float x, float z, float head) { float y = -1e9f; foreach (var q in l) { float v = q.s.Floor(x - q.at.x, z - q.at.z, head - q.at.y) + q.at.y; if (v > y && v <= head) y = v; } return y; }
        /// <summary>The ground a wheel finds: sand, and the low belts and pads on it, with softened edges.</summary>
        public float Ground(float x, float z, float y) { float h = w.f.Height(x, z); foreach (var b in low) { float d = Mathf.Max(Mathf.Abs(x - b.CX) - b.W * .5f, Mathf.Abs(z - b.CZ) - b.D * .5f); if (d > .5f) continue; float t = b.y + Views.Solid[(int)b.kind] * (1 - Mathf.Clamp01(d / .5f)); if (t > h && t < y + .4f) h = t; } return h; }
        public static bool Rim(World w, float x, float z, float y, bool foot = false) { foreach (var q in w.caves) { if (q.pyr || foot && !q.tomb && !q.hull) continue; float ax = x - q.x, az = z - q.z, d = ax * ax + az * az; if (d < 4.2f && d > 1.7f && q.y + .8f > y) return true; } return false; }
    }

    /// <summary>All vehicles as bodies with weight. The host moves the parked ones, every driver his own.</summary>
    public class Garage
    {
        class Car { public Rig r; public Near near = new Near(); public bool mine; public float look, clang; public int id; public byte moved; public float lean; } readonly Dictionary<int, Car> all = new Dictionary<int, Car>(); readonly List<int> gone = new List<int>(); World W => Game.I.world;
        static System.Numerics.Vector3 N(Vector3 v) => new System.Numerics.Vector3(v.x, v.y, v.z); public static Vector3 U(System.Numerics.Vector3 v) => new Vector3(v.X, v.Y, v.Z);
        public void Clear() => all.Clear();
        public Rig Of(int id) => all.TryGetValue(id, out var c) && c.mine ? c.r : null;
        static readonly Vector3[] Half = { new Vector3(1.05f, .95f, 1.75f), new Vector3(1.38f, 1.25f, 1.85f), new Vector3(1.28f, .95f, 3.1f), new Vector3(4.2f, 3, 5.7f), new Vector3(1, 1, 1), new Vector3(1.28f, .95f, 3.1f) }, Mid = { new Vector3(0, 1.0f, 0), new Vector3(0, 1.3f, 0), new Vector3(0, 1.45f, 0), new Vector3(0, 2.8f, 0), Vector3.zero, new Vector3(0, 1.45f, 0) };
        /// <summary>For the self-test: lets a car fall from there.</summary>
        public void Drop(Vehicle v, Vector3 at, float yaw) { var c = Get(v); c.r.Place(at.x, at.y, at.z, yaw, 0, 0, 0); c.r.asleep = false; v.x = at.x; v.y = at.y; v.z = at.z; }
        Car Get(Vehicle v)
        {
            if (all.TryGetValue(v.id, out var c)) return c; c = new Car { r = new Rig(v.kind), id = v.id, moved = v.moved }; var k = c; c.r.ground = (x, z, y) => k.near.Ground(x, z, y);
            c.r.inside = a => Mathf.Abs(a.X) > 153 || Mathf.Abs(a.Z) > 153 || k.near.Hit(a.X, a.Z, a.Y - .12f, a.Y + .12f, true) || Near.Rim(W, a.X, a.Z, a.Y) || Game.I.views.TrainHit(U(a)) || Game.I.views.InTitan(U(a)); c.near.At(W, v.x, v.z); Set(c, v); return all[v.id] = c;
        }
        void Set(Car c, Vehicle v) { float y = v.phys ? v.y : W.f.Height(v.x, v.z) + .05f; c.r.Place(v.x, y, v.z, v.yaw, v.pitch, v.roll, v.speed); c.r.idle = true; c.r.gas = c.r.turn = 0; }
        /// <summary>The player's own car: what the hands do, then one step.</summary>
        public Rig Drive(Vehicle v, float gas, float turn, bool brake, float dt) { var c = Get(v); if (!c.mine || c.moved != v.moved) { c.moved = v.moved; Set(c, v); c.mine = true; } var r = c.r; r.gas = gas; r.turn = turn; r.brake = brake; r.idle = false; r.asleep = false; Move(c, v, dt); return r; }
        public void Tick(float dt)
        {
            if (W == null) return; gone.Clear(); foreach (int k in all.Keys) if (!W.cars.Exists(o => o.id == k)) gone.Add(k); foreach (int k in gone) all.Remove(k); int me = Game.I.playing ? Game.I.myId : 0; bool host = Game.I.IsHost;
            foreach (var v in W.cars) { if (v.kind == VKind.Titan || v.kind == VKind.Airship) continue; if (v.kind == VKind.Sweeper && v.auto) { all.Remove(v.id); continue; } if (v.driver == me && me != 0 && Game.I.ctl.enabled) continue; var c = Get(v); bool mine = host && (v.driver == 0 || v.driver == me); if (!mine) { c.mine = false; c.near.At(W, v.x, v.z); Set(c, v); continue; } if (!c.mine || c.moved != v.moved) { c.moved = v.moved; c.mine = true; c.r.asleep = false; Set(c, v); } c.r.gas = c.r.turn = 0; c.r.idle = true; v.blade = false;
                Upright(c, v, dt); c.look -= dt; if (c.r.asleep && Stirred(v)) c.r.asleep = false; if (c.r.asleep) { if (c.look > 0) continue; c.look = .4f; c.near.At(W, v.x, v.z); foreach (var f in c.r.feet) if (Mathf.Abs(c.near.Ground(f.point.X, f.point.Z, f.point.Y + .5f) - f.point.Y) > .035f) c.r.asleep = false; if (c.r.asleep) { v.speed = 0; continue; } } Move(c, v, dt); }
        }
        void Move(Car c, Vehicle v, float dt)
        {
            var r = c.r; c.near.At(W, v.x, v.z); float yw = v.yaw * Mathf.Deg2Rad, s = Mathf.Sin(yw), q = Mathf.Cos(yw); r.drag = 0; r.power = W.Engine * (W.players.TryGetValue(v.driver, out var dr) && dr.role == World.Driver ? 1.25f : 1) * World.Care(v); r.hold = W.Tyres; r.mud = W.Quick(v.x, v.z); if (v.blade && r.Speed > -.2f) { float edge = v.y - Mathf.Sin(v.pitch * Mathf.Deg2Rad) * 2.2f - .07f; r.drag = Mathf.Min(48000, W.f.Heap(v.x + s * 2.4f, v.z + q * 2.4f, s, q, edge, W.BladeHalf, 1.8f) * 8900); }
            Whirled(v, r, dt); r.Run(Mathf.Min(dt, .1f)); foreach (var o in W.cars) if (o.id != v.id && o.kind != VKind.Titan && o.kind != VKind.Airship) Touch(c, v, o); var p = r.Origin; v.x = p.X; v.y = p.Y; v.z = p.Z; v.yaw = r.Yaw; v.pitch = r.Pitch; v.roll = r.Roll; v.speed = r.Speed; v.steer = r.steer * Mathf.Rad2Deg; v.phys = true;
            c.clang -= dt; if (r.hit > 1.2f && c.clang <= 0) { c.clang = .25f; var a = U(r.hitAt); Game.I.sfx.At(r.hit > 4 ? "clang" : "thump", a, Mathf.Clamp01(r.hit / 9) * .9f + .1f); Game.I.views.Puff(a, .6f, 2, .4f); } r.hit = 0;
            if (r.land > 1.6f) { float hard = Mathf.Clamp01((r.land - 1) / 7); var o = U(r.Origin); Game.I.sfx.At(hard > .6f ? "clang" : "thump", o, .35f + hard * .65f); foreach (var f in r.feet) Game.I.views.Puff(U(f.point) + Vector3.up * .1f, .7f + hard, 2 + (int)(hard * 4), .6f + hard); } r.land = 0;
        }
        /// <summary>A parked car that stands askew presses the sand under it flat; when it hangs on a machine or a wall it rolls to a free place beside it.</summary>
        void Upright(Car c, Vehicle v, float dt)
        {
            if (v.driver != 0 || v.auto || Mathf.Max(Mathf.Abs(v.pitch), Mathf.Abs(v.roll)) < 8 || Mathf.Abs(v.speed) > 1.5f) { c.lean = 0; return; } float was = c.lean; c.lean += dt; if (c.lean < 1.2f || Mathf.Floor(was * 4) == Mathf.Floor(c.lean * 4)) return;
            if (c.lean < 7) { W.f.Press(v.x, v.z, v.kind == VKind.Buggy ? 2.2f : 3.6f, .09f); c.r.asleep = false; return; }
            c.lean = 0; var me = Game.I.Me; float r0 = v.kind == VKind.Buggy ? 2.4f : 3.8f; for (int k = 1; k < 90; k++) { float a = k * 2.4f, d = 2 + k * .16f, x = v.x + Mathf.Cos(a) * d, z = v.z + Mathf.Sin(a) * d; if (Mathf.Abs(x) > 148 || Mathf.Abs(z) > 148 || !Flat(x, z, r0) || me != null && new Vector2(me.x - x, me.z - z).magnitude < r0 + 1) continue; foreach (var o in W.cars) if (o != v && new Vector2(o.x - x, o.z - z).magnitude < r0 + 3.5f) goto no; c.r.Place(x, W.f.Height(x, z) + .1f, z, v.yaw, 0, 0, 0); c.r.idle = true; v.x = x; v.z = z; v.y = W.f.Height(x, z); return; no:; }
        }
        bool Flat(float x, float z, float r)
        {
            float lo = 1e9f, hi = -1e9f; for (int i = 0; i < 9; i++) { float a = i * .785f, d = i == 8 ? 0 : r, h = W.f.Height(x + Mathf.Cos(a) * d, z + Mathf.Sin(a) * d); lo = Mathf.Min(lo, h); hi = Mathf.Max(hi, h); } if (hi - lo > r * .5f) return false; foreach (var b in W.list) if (Mathf.Abs(b.CX - x) < r + b.W * .5f && Mathf.Abs(b.CZ - z) < r + b.D * .5f) return false; foreach (var q in W.props) if (q.y + q.h > lo - .2f && new Vector2(q.x - x, q.z - z).magnitude < q.r + r) return false; foreach (var q in W.caves) if (!q.pyr && new Vector2(q.x - x, q.z - z).magnitude < r + 3) return false; return !W.ByHull(x, z, r) && !W.ByPyr(x, z, r);
        }
        bool Stirred(Vehicle v) { foreach (var t in W.twists) if (new Vector2(t.x - v.x, t.z - v.z).sqrMagnitude < 90) return true; return false; }
        /// <summary>A whirlwind drags cars round and up, light ones more than heavy ones.</summary>
        void Whirled(Vehicle v, Rig r, float dt)
        {
            foreach (var t in W.twists) { float dx = t.x - v.x, dz = t.z - v.z, d = Mathf.Sqrt(dx * dx + dz * dz); if (d > 9 || d < .01f) continue; float k = World.Power(t) * (1 - d / 9) * Mathf.Clamp(1300 / r.Mass, .25f, 1.3f), g = v.y - W.f.Height(v.x, v.z); dx /= d; dz /= d; r.v += new System.Numerics.Vector3(dx * 6 + dz * 15, d < 5 && g < 7 ? 21 : 2, dz * 6 - dx * 15) * (k * dt); r.w += new System.Numerics.Vector3(.4f, 2.6f, .3f) * (k * dt); r.idle = false; }
        }
        void Touch(Car a, Vehicle v, Vehicle o)
        {
            if ((new Vector2(v.x - o.x, v.z - o.z)).sqrMagnitude > 49) return; var b = Get(o); One(a, b); One(b, a); void One(Car p, Car q) // corners of p in the box of q
            {
                var inv = System.Numerics.Quaternion.Conjugate(q.r.q); int k = (int)q.r.kind; var or = q.r.Origin; foreach (var h in p.r.Hull)
                {
                    var at = p.r.p + p.r.Turn(h); var l = U(System.Numerics.Vector3.Transform(at - or, inv)) - Mid[k]; var e = Half[k]; if (Mathf.Abs(l.x) > e.x || Mathf.Abs(l.y) > e.y || Mathf.Abs(l.z) > e.z) continue; float dx = e.x - Mathf.Abs(l.x), dz = e.z - Mathf.Abs(l.z); var n = dx < dz ? new System.Numerics.Vector3(Mathf.Sign(l.x), 0, 0) : new System.Numerics.Vector3(0, 0, Mathf.Sign(l.z)); n = q.r.Turn(n); n.Y = 0; n = System.Numerics.Vector3.Normalize(n); float deep = Mathf.Min(dx, dz);
                    var va = p.r.VelAt(at); var vb = q.r.VelAt(at); bool pm = p.mine, qm = q.mine; if (pm) p.r.Bump(at, n, vb, q.r.Mass); if (qm) q.r.Bump(at, -n, va, p.r.Mass); float sum = p.r.Mass + q.r.Mass, m = Mathf.Min(.06f, deep); if (pm) p.r.p += n * m * (qm ? q.r.Mass / sum : 1); if (qm) q.r.p -= n * m * (pm ? p.r.Mass / sum : 1);
                }
            }
        }
        /// <summary>Pushes someone on foot out of the cars. Gives how the car that touched him moves.</summary>
        public Vector3? Push(ref Vector3 p)
        {
            Vector3? hit = null; foreach (var v in W.cars) { if (v.kind == VKind.Airship || Mathf.Abs(v.x - p.x) > 8 || Mathf.Abs(v.z - p.z) > 8 || Mathf.Abs(v.y - p.y) > 4) continue; int k = (int)v.kind; var rot = Quaternion.Euler(v.pitch, v.yaw, v.roll); var at = new Vector3(v.x, v.y, v.z); var l = Quaternion.Inverse(rot) * (p + Vector3.up * .9f - at) - Mid[k]; float hx = Half[k].x + .3f, hz = Half[k].z + .3f; if (k == 1 && l.z > 1.2f) { hx = 2.15f; hz = 2.55f; } if (Mathf.Abs(l.x) > hx || Mathf.Abs(l.z) > hz || Mathf.Abs(l.y) > Half[k].y + .85f) continue; if (hx - Mathf.Abs(l.x) < hz - Mathf.Abs(l.z)) l.x = Mathf.Sign(l.x) * hx; else l.z = Mathf.Sign(l.z) * hz; var q = at + rot * (l + Mid[k]); p.x = q.x; p.z = q.z; hit = Quaternion.Euler(0, v.yaw, 0) * Vector3.forward * v.speed; }
            return hit;
        }
        public bool Clear(float x, float z, float r) { foreach (var v in W.cars) if (v.kind != VKind.Airship && new Vector2(v.x - x, v.z - z).magnitude < r + 2) return false; return true; }
    }
}
