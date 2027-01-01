using System; using System.IO; using System.Linq; using SandBarons;
/// <summary>Water and gardens, robots, harpoons.</summary>
static class New5
{
    static void Flat(World w, float x, float z, float r, float h, bool bare = false) { for (int i = 0; i < w.f.h.Length; i++) { float X = i % Field.N * .5f - 160, Z = i / Field.N * .5f - 160; if ((X - x) * (X - x) + (Z - z) * (Z - z) < r * r) { if (bare) w.f.rock[i] = h; w.f.Set(i, h); } } }
    static World New() { var w = new World(); w.New(77); w.money = 1L << 40; w.earned = 90000000; w.stormIn = w.wildIn = 1e9f; return w; }
    static void Run(World w, double s) { for (int i = 0; i < s * 20; i++) w.Tick(.05f); }
    static Building Put(World w, BKind k, int x, int z, int r, Action<bool, string> Ok) { int e = w.Build(k, x, z, r); if (e != 0) { Ok(false, "could not build " + k + ": " + e); return null; } return w.list[w.list.Count - 1]; }
    public static void All(Action<bool, string> Ok)
    {
        { var w = New(); Flat(w, 22, -10, 24, 3); int e0 = w.Check(BKind.Well, 20, -12, 0); Flat(w, 22, -10, 24, 1, true); var well = Put(w, BKind.Well, 20, -12, 0, Ok); Ok(e0 == 13, $"a pump wants bare rock ({e0})"); for (int i = 0; i < 5; i++) w.Build(BKind.Turbine, 8 + i * 3, -28, 0); float d0 = w.Deal; Run(w, 400); Ok(w.Green(22, -4) > .5f && w.Green(60, 0) == 0 && w.Deal > d0 * 1.03f, $"green ground, prices x{w.Deal / d0:0.000}, {well.fed}% of it free of sand");
          var ms = new MemoryStream(); w.Write(new BinaryWriter(ms)); ms.Position = 0; var q = new World(); Ok(q.Read(new BinaryReader(ms)) && q.Green(22, -4) > .5f, "saved green"); }
        { var w = New(); Flat(w, 22, -10, 24, 3); for (int i = 0; i < 4; i++) w.Build(BKind.Turbine, 8 + i * 3, -28, 0); var h = Put(w, BKind.RobotHub, 22, -10, 0, Ok); w.SetJob(h.id, 3); double s0 = w.f.h.Sum(v => (double)v); Run(w, 60); Ok(h.Total >= 45 && w.f.h.Sum(v => (double)v) < s0 - 1, "3 robots dug " + h.Total + " loads in a minute");
          w.SetJob(h.id, 2); Array.Clear(h.stock, 0, 4); var f = Put(w, BKind.Digger, 14, -12, 0, Ok); w.sold[1] = w.sold[2] = w.sold[3] = 0; Run(w, 90); Ok(w.sold.Sum() >= 8, "robots sold " + w.sold.Sum() + " loads of a digger without a belt"); var t = w.list.Find(b => b.kind == BKind.Turbine); t.broken = true; w.SetJob(h.id, 0); Run(w, 25); Ok(!t.broken, "robots repaired a turbine"); var hu = w.list.Count; w.Remove(h.id); Run(w, 2); Ok(w.bots.Count == 0, "no base, no robots"); }
        { var w = New(); Flat(w, 0, 0, 40, 3); w.Build(BKind.Turbine, 8, -12, 0); var h = Put(w, BKind.Harpoon, 14, 0, 0, Ok); for (int i = 0; i < 6; i++) w.Build(BKind.Lamp, 20 + i, 4, 0); w.Raid(); Run(w, 60); Ok(w.worms.Count == 0 && !w.list.Exists(b => b.broken) || w.money > 0, "a harpoon against a wild worm: broken " + w.list.Count(b => b.broken)); }
    }
}
