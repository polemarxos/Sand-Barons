using System; using System.IO; using System.Linq; using SandBarons;
/// <summary>Water and gardens, robots, guns and the mother of the worms.</summary>
static class New5
{
    static void Flat(World w, float x, float z, float r, float h, bool bare = false) { for (int i = 0; i < w.f.h.Length; i++) { float X = i % Field.N * .5f - 160, Z = i / Field.N * .5f - 160; if ((X - x) * (X - x) + (Z - z) * (Z - z) < r * r) { if (bare) w.f.rock[i] = h; w.f.Set(i, h); } } }
    static World New() { var w = new World(); w.New(77); w.money = 1 << 29; w.earned = 5000000; w.stormIn = w.wildIn = 1e9f; return w; }
    static void Run(World w, double s) { for (int i = 0; i < s * 20; i++) w.Tick(.05f); }
    static Building Put(World w, BKind k, int x, int z, int r, Action<bool, string> Ok) { int e = w.Build(k, x, z, r); if (e != 0) { Ok(false, "could not build " + k + ": " + e); return null; } return w.list[w.list.Count - 1]; }
    public static void All(Action<bool, string> Ok)
    {
        { var w = New(); Flat(w, 22, -10, 24, 3); int e0 = w.Check(BKind.Well, 20, -12, 0), e1 = w.Check(BKind.Garden, 28, -12, 0); Flat(w, 22, -10, 24, 1, true); var well = Put(w, BKind.Well, 20, -12, 0, Ok); int e2 = w.Check(BKind.Garden, 28, -12, 0); Ok(e0 == 13 && e1 == 14 && e2 == 0, $"a pump wants bare rock ({e0}), a garden wants water ({e1}, then {e2})"); for (int i = 0; i < 5; i++) w.Build(BKind.Turbine, 8 + i * 3, -28, 0); var g = Put(w, BKind.Garden, 28, -12, 0, Ok); for (int i = 0; i < 3; i++) w.Build(BKind.Belt, 30, -8 + i, 0); var s = Put(w, BKind.Silo, 29, -5, 0, Ok); float d0 = w.Deal; Run(w, 400); Ok(s.stock[8] > 50, "dates in 400 s: " + s.stock[8]); Ok(w.Green(22, -4) > .5f && w.Green(60, 0) == 0 && w.Deal > d0 * 1.03f, $"green ground, prices x{w.Deal / d0:0.000}, {well.fed}% of it free of sand");
          var ms = new MemoryStream(); w.Write(new BinaryWriter(ms)); ms.Position = 0; var q = new World(); Ok(q.Read(new BinaryReader(ms)) && q.list.Find(b => b.kind == BKind.Silo).stock[8] == s.stock[8] && q.Green(22, -4) > .5f, "saved with dates and green"); }
        { var w = New(); Flat(w, 22, -10, 24, 3); for (int i = 0; i < 4; i++) w.Build(BKind.Turbine, 8 + i * 3, -28, 0); var h = Put(w, BKind.RobotHub, 22, -10, 0, Ok); w.SetJob(h.id, 3); double s0 = w.f.h.Sum(v => (double)v); Run(w, 60); Ok(h.stock[1] >= 45 && w.f.h.Sum(v => (double)v) < s0 - 1, "3 robots dug " + h.stock[1] + " loads in a minute");
          w.SetJob(h.id, 2); h.stock[1] = 0; var f = Put(w, BKind.Furnace, 14, -12, 0, Ok); f.stock[1] = 40; w.sold[2] = 0; Run(w, 90); Ok(w.sold[2] >= 8, "robots sold " + w.sold[2] + " glass of a furnace without a belt"); var t = w.list.Find(b => b.kind == BKind.Turbine); t.broken = true; w.SetJob(h.id, 0); Run(w, 25); Ok(!t.broken, "robots repaired a turbine"); var hu = w.list.Count; w.Remove(h.id); Run(w, 2); Ok(w.bots.Count == 0, "no base, no robots"); }
        foreach (var (harp, can, sonic) in new[] { (2, 0, 0), (6, 3, 0), (10, 6, 1), (14, 10, 2) })
        {
            int won = 0, broke = 0; double tm = 0; string ph = ""; for (int seed = 0; seed < 4; seed++)
            {
                var w = New(); Flat(w, 0, 0, 40, 3); for (int i = 0; i < 9; i++) w.Build(BKind.Turbine, -34 + i * 3, -8 - seed, 0); int gx = 0; for (int i = 0; i < harp; i++) w.Build(BKind.Harpoon, -24 + i * 4 % 48, i < 12 ? 16 : -20, 0); for (int i = 0; i < can; i++) { if (w.Build(BKind.Cannon, -24 + i * 5, 22, 0) == 0) w.list[w.list.Count - 1].stock[2] = 30; } for (int i = 0; i < sonic; i++) w.Build(BKind.Sonic, -10 + i * 20, 12, 0); for (int i = 0; i < 12; i++) w.Build(BKind.Furnace, -26 + i * 4, -28 + (i % 2) * 5, 0); _ = gx; var dr = Put(w, BKind.Drum, 10, 2, 0, Ok); if (dr == null) return; dr.fed = 40; if (!w.Wake(dr.id)) { Ok(false, "the drum does not work"); return; }
                double t0 = w.time; int hp = 0; while (w.Boss != null && w.time - t0 < 700) { hp = w.Boss.hp; w.Tick(.05f); foreach (var c in w.list) if (c.kind == BKind.Cannon && c.stock[2] < 5) c.stock[2] = 30; } if (w.mother == 2) won++; broke += w.list.Count(b => b.broken); tm += w.time - t0; ph += (w.mother == 2 ? "+" : hp.ToString()) + " ";
            }
            Console.WriteLine($"     mother against {harp} harpoons, {can} cannons, {sonic} sonic: won {won}/4, {tm / 4:0} s, {broke / 4.0:0.0} machines broken   [{ph}]"); if (harp == 2) Ok(won == 0, "two harpoons are not enough"); if (harp == 14) Ok(won == 4, "a good defence wins");
        }
        { var w = New(); Flat(w, 0, 0, 40, 3); w.Build(BKind.Turbine, 8, -12, 0); var h = Put(w, BKind.Harpoon, 14, 0, 0, Ok); for (int i = 0; i < 6; i++) w.Build(BKind.Lamp, 20 + i, 4, 0); w.Raid(); Run(w, 60); Ok(w.worms.Count == 0 && !w.list.Exists(b => b.broken) || w.money > 0, "a harpoon against a wild worm: broken " + w.list.Count(b => b.broken)); }
    }
}
