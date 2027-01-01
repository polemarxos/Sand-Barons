using System; using System.Collections; using System.Collections.Generic; using System.Linq; using UnityEngine;
namespace SandBarons
{
    public partial class AutoTest
    {
        /// <summary>0.21: what was built over buried houses, drifts that sink, real holes with ropes, the coat by lamplight.</summary>
        IEnumerator Look21()
        {
            void Hour(float day) { W.time = Rules.DayLength * (day - .34f + 1); G.env.Now(W, 0); } IEnumerator Run(int n) { for (int i = 0; i < n; i++) { W.Tick(.05f); W.ev.Clear(); yield return null; } }
            int id = 700000; Building Put(BKind k, int x, int z, int rot) { var b = new Building { id = id++, kind = k, x = x, z = z, rot = rot, sent = -1 }; if (k == BKind.Belt) { b.slot = new Item[Rules.BeltSlots]; b.slot[1] = (Item)(1 + Mathf.Abs(x) % 3); } W.Add(b); return b; }
            void Ground(float X, float Z, float r, float y, float over) { for (int i = 0; i < Field.N * Field.N; i++) { float x = i % Field.N * Field.Size - Field.Half - X, z = i / Field.N * Field.Size - Field.Half - Z; if (x * x + z * z < r * r) W.f.Set(i, over > 0 ? W.f.rock[i] + over : Mathf.Max(W.f.rock[i], y), false); } }
            Hour(.42f); var p = W.props.Where(q => q.kind == 2 && Mathf.Abs(q.x) < 125 && Mathf.Abs(q.z) < 125).OrderBy(q => W.props.Min(o => o.x == q.x ? 99 : Vector2.Distance(new Vector2(o.x, o.z), new Vector2(q.x, q.z)))).First(); var h = W.props.Where(q => q.kind < 2).OrderBy(q => Vector2.Distance(new Vector2(p.x, p.z), new Vector2(q.x, q.z))).First();
            Ground(p.x, p.z, 24, p.y + 8, 0); int px = Mathf.FloorToInt(p.x), pz = Mathf.FloorToInt(p.z), hx = Mathf.FloorToInt(h.x), hz = Mathf.FloorToInt(h.z); for (int i = -12; i < 12; i++) Put(BKind.Belt, px + i, pz, 1); var silo = Put(BKind.Silo, px + 12, pz - 1, 1); silo.stock[1] = 200; if (W.At(hx, hz) == null) Put(BKind.Digger, hx - 1, hz - 1, 1); yield return Run(30);
            Free(new Vector3(p.x + 3, p.y + 12, p.z - 14), new Vector3(p.x, p.y + 7, p.z)); yield return Run(8); yield return Shot("n01_before"); Ground(p.x, p.z, 24, 0, .22f); yield return Run(80); W.f.Relax(200000); yield return Run(30);
            Free(new Vector3(p.x + 3, p.y + 5.5f, p.z - 14), new Vector3(p.x, p.y + 2.8f, p.z)); yield return Run(8); yield return Shot("n02_over_the_house"); Free(new Vector3(p.x - 9, p.y + 1.7f, p.z - 5), new Vector3(p.x - 3, p.y + 3.2f, p.z)); yield return Run(8); yield return Shot("n03_legs"); Free(new Vector3(h.x + 6, p.y + 3.5f, h.z - 8), new Vector3(h.x, h.y + 3.5f, h.z)); yield return Run(8); yield return Shot("n04_machine");
            var low = W.list.Where(b => b.hold > World.NoHold).ToList(); Ok(low.Count > 8 && low.All(b => b.kind == BKind.Belt || b.y >= b.hold - .01f), "held up by the houses: " + low.Count);
            // a drift goes down with the ground round it
            var dg = W.list.First(b => b.kind == BKind.Digger && b.hold <= World.NoHold); dg.silt = .9f; yield return Run(30); Cam(dg.CX - 4.5f, 2.2f, dg.CZ - 5, dg.CX, .6f, dg.CZ); yield return Run(4); yield return Shot("n05_drift"); for (int i = 0; i < Field.N * Field.N; i++) { float x = Mathf.Abs(i % Field.N * Field.Size - Field.Half - dg.CX), z = Mathf.Abs(i / Field.N * Field.Size - Field.Half - dg.CZ); float d = Mathf.Max(x, z); if (d > 1.9f && d < 9) W.f.Set(i, Mathf.Max(W.f.rock[i], W.f.h[i] - 1.6f), false); } yield return Run(60); Cam(dg.CX - 5, 3.2f, dg.CZ - 5.5f, dg.CX, 1.4f, dg.CZ); yield return Run(4); yield return Shot("n06_drift_lower"); dg.silt = 0;
            // the holes
            foreach (var (c, n) in new[] { (W.caves.Find(q => !q.tomb && !q.hull && !q.pyr && !q.lake), "cave"), (W.caves.Find(q => q.tomb), "tomb"), (W.caves.Find(q => q.hull), "ship") })
            {
                if (c == null) { Log("no " + n); continue; } if (c.tomb) W.pieces = 4; if (c.hull) Bare(c.x, c.z, 9); OpenMouth(c); yield return Run(40); Log(n + " open " + W.Open(c)); Hour(.44f); var f = Quaternion.Euler(0, c.yaw, 0); var a = new Vector3(c.x, c.y, c.z);
                Free(a + f * new Vector3(1.6f, 2.3f, -4.2f), a + f * new Vector3(0, -.1f, .6f)); yield return Run(12); yield return Shot("h_" + n + "1"); Free(a + f * new Vector3(.2f, 2.0f, -1.9f), a + f * new Vector3(0, -1.6f, .8f)); yield return Run(8); yield return Shot("h_" + n + "2"); if (n == "cave") { Place(c.x - 3.2f, c.z - 1.2f, 70, 24); yield return Run(6); yield return Shot("h_eyes"); Free(a + new Vector3(-9, 2.6f, -7), a); yield return Run(4); yield return Shot("h_far"); }
                hold = null; G.ctl.enabled = true; G.hud.cinematic = false; G.ctl.Enter(c); yield return Frames(40); yield return Shot("h_" + n + "3_down"); var l = G.views.Ladder; Free(l + new Vector3(1.9f, 1.5f, 1.2f), l + Vector3.up * 2.9f); yield return Frames(8); yield return Shot("h_" + n + "4_up"); if (n == "cave") { hold = null; G.ctl.enabled = true; G.hud.cinematic = false; G.ctl.pos = l + new Vector3(0, 0, .8f); G.ctl.pitch = -10; G.ctl.yaw = 180; yield return Frames(4); G.ctl.TestGesture(PlayerCtl.FpClimb, .45f); yield return Frames(4); yield return Shot("h_hands"); G.ctl.TestDone(); }
                hold = null; G.ctl.enabled = true; G.hud.cinematic = false; G.ctl.Leave(c); yield return Frames(40); Ok(!World.Below(G.ctl.pos.y), "up again from the " + n);
            }
            // by lamplight
            Hour(.95f); var cm = new Beast { id = 900011, kind = BeastKind.Camel, x = -24, z = -20, yaw = .7f, hp = 9, st = 2 }; var fx = new Beast { id = 900012, kind = BeastKind.Fox, x = -22.4f, z = -21.5f, yaw = .4f, hp = 9, st = 0 }; W.beasts.Add(cm); W.beasts.Add(fx); Place(-20.5f, -22.5f, -55, 4); yield return Run(30); cm.x = -24; cm.z = -20; yield return Run(5); yield return Shot("l01_camel_night"); Hour(.44f); yield return Run(6); yield return Shot("l02_camel_day"); var g = G.ctl.pos; Free(new Vector3(-22.6f, W.f.Height(-22.6f, -18.2f) + 1.8f, -18.0f), new Vector3(-23.6f, W.f.Height(-24, -20) + 1.6f, -19.5f)); yield return Run(4); yield return Shot("l03_camel_face"); W.beasts.Remove(cm); W.beasts.Remove(fx);
        }
    }
}
