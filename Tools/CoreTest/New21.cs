using System; using System.IO; using System.Linq; using System.Collections.Generic; using SandBarons;
/// <summary>Version 0.21: what was built over buried things stays on top of them when the sand goes.</summary>
static class New21
{
    static World Real(int seed) { World.Tent = true; var w = new World(); w.New(seed); w.money = 1L << 40; w.earned = 900000000; w.stormIn = w.wildIn = w.misIn = 1e9f; w.step = World.Steps; return w; }
    static World Copy(World w) { var ms = new MemoryStream(); using (var o = new BinaryWriter(ms, System.Text.Encoding.UTF8, true)) w.Write(o); ms.Position = 0; var v = new World(); return v.Read(new BinaryReader(ms)) ? v : null; }
    static void Sand(World w, Prop p, float up, float over) { for (int i = 0; i < w.f.h.Length; i++) { float x = i % Field.N * .5f - 160, z = i / Field.N * .5f - 160; if (Math.Abs(x - p.x) < 26 && Math.Abs(z - p.z) < 26) w.f.Set(i, up > 0 ? Math.Max(w.f.rock[i], p.y + up) : w.f.rock[i] + over); } }
    static int id = 90000; static Building Put(World w, BKind k, int x, int z, int rot) { var b = new Building { id = id++, kind = k, x = x, z = z, rot = rot, sent = -1 }; if (k == BKind.Belt) b.slot = new Item[Rules.BeltSlots]; w.Add(b); return b; }
    public static void All(Action<bool, string> Ok)
    {
        World.Wilds = false; var names = new[] { "house", "tower", "big house", "whale", "fountain", "statue", "columns", "basalt" };
        for (int kind = 0; kind < 8; kind++) for (int bend = 0; bend < 2; bend++)
        {
            World w = null; int pi = -1; for (int sd = 5; sd < 30 && pi < 0; sd++) { w = Real(sd); pi = w.props.FindIndex(q => q.kind == kind && Math.Abs(q.x) < 128 && Math.Abs(q.z) < 128); } if (pi < 0) { Ok(false, "no " + names[kind]); continue; } var p = w.props[pi]; w.list.RemoveAll(b => b.kind != BKind.TradePad && Math.Abs(b.CX - p.x) < 20); Sand(w, p, 9, 0);
            int X = (int)Math.Floor(p.x), Z = (int)Math.Floor(p.z); var l = new List<Building>(); if (bend == 0) for (int i = -13; i <= 13; i++) l.Add(Put(w, BKind.Belt, X + i, Z, 1)); else { for (int i = -13; i < 0; i++) l.Add(Put(w, BKind.Belt, X + i, Z, 1)); for (int i = 0; i < 13; i++) l.Add(Put(w, BKind.Belt, X, Z + i, 0)); }
            var silo = Put(w, BKind.Silo, bend == 0 ? X + 14 : X - 1, bend == 0 ? Z - 1 : Z + 13, 0); for (int i = 0; i < 30; i++) w.Tick(.05f); float high = l[13].y; Ok(l.All(b => w.Shape(b).y > p.y + 8.3f), names[kind] + ": with sand over it all lies on the sand");
            Sand(w, p, 0, .25f); for (int i = 0; i < 30; i++) w.Tick(.05f); float worst = 9, steep = 0, gap = 0; BeltShape? last = null; float lastEnd = 0;
            foreach (var b in l)
            {
                var q = w.Shape(b); for (float s = 0; s <= 1; s += .1f) { q.At(s, out float ax, out float az, out float dx, out float dz); foreach (float o in new[] { -.4f, 0, .4f }) { float lx = ax + dz * o, lz = az - dx * o; float gx = b.CX + lx * World.DZ(b.rot) + lz * World.DX(b.rot), gz = b.CZ - lx * World.DX(b.rot) + lz * World.DZ(b.rot), top = w.Bear(gx, gz); if (top > World.NoHold) worst = Math.Min(worst, q.y + q.H(s) - top); } }
                if (last != null) gap = Math.Max(gap, Math.Abs(q.y + q.h0 - lastEnd)); lastEnd = q.y + q.h1; steep = Math.Max(steep, Math.Abs(q.h1 - q.h0)); last = q;
            }
            Ok(worst > -.12f && worst < 8 && gap < .02f && steep < (kind == 1 ? 3.5f : 1.5f), $"{names[kind]}{(bend == 1 ? ", a bend on it" : "")}: lowest {worst:0.00} over the roof, gaps {gap:0.000}, steepest {steep:0.00} a metre, top {l[13].y - w.f.Height(l[13].CX, l[13].CZ):0.0} m over the ground, before {high - p.y:0.0}");
            for (int i = 0; i < 20 * 60; i++) { if (l[0].slot[0] == Item.None) l[0].slot[0] = (Item)1; w.Tick(.05f); } Ok(silo.Total > 20, "loads go over it: " + silo.Total);
            if (bend == 0) { var v = Copy(w); v.Holds(); Ok(v.list.Where(b => b.kind == BKind.Belt).All(b => Math.Abs(v.Shape(b).y - w.Shape(w.byId[b.id]).y) < .01f), "the same at a guest"); var mid = l[13]; w.Remove(mid.id); var m = Put(w, BKind.Battery, X, Z, 0); for (int i = 0; i < 30; i++) w.Tick(.05f); Ok(m.y > w.Bear(m.CX, m.CZ) - .01f, $"a machine stands on it: {m.y - w.Bear(m.CX, m.CZ):0.00}"); }
        }
        {   // the new prices, and what was bought at the old ones
            var w = Real(9); for (int i = 0; i < 7; i++) { int c = w.CostOf(BKind.Digger); Ok(c == (i < 5 ? 5000 : 22000), "digger " + (i + 1) + ": $" + c); Put(w, BKind.Digger, 20 + i * 5, 40, 0); } Ok(World.Worth(w.list.Last()) / 2 <= 5000, "no money made by selling diggers");
            string f = new[] { "data/", "Tools/CoreTest/data/", "../../../data/" }.Select(d => d + "v15.sav").First(File.Exists); World.Tent = true; var v = new World(); using var r = new BinaryReader(File.OpenRead(f)); Ok(v.Read(r) && r.BaseStream.Position == r.BaseStream.Length && v.money == 1252159 && v.up[0] == 4, "a game of 0.20 opens, money $" + v.money); long m = v.money; v.Remove(v.list.Find(b => b.kind == BKind.Pump).id); Ok(v.money - m == 80000, "an old pump gives back $" + (v.money - m)); m = v.money; v.SellCar(v.cars.Find(c => c.kind == VKind.Truck).id); Ok(v.money - m == 75000, "an old truck gives back $" + (v.money - m)); var q = Copy(v); Ok(q != null && q.list.Find(b => b.kind == BKind.Digger).old, "still known as old after saving");
        }
        {   // where nothing is buried all is as before
            var w = Real(7); w.props.Clear(); var b = Put(w, BKind.Belt, 20, 20, 1); var c = Put(w, BKind.Belt, 21, 20, 1); var q = w.Shape(b); Ok(Math.Abs(q.y + q.h1 - w.f.Height(21, 20.5f)) < 1e-4f && b.hold == World.NoHold, "without buried things belts lie on the sand");
        }
    }
}
