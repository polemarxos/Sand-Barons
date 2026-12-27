using System; using System.IO; using System.Linq; using System.Diagnostics; using SandBarons;
static class T
{
    static int bad; static double carry; static void Ok(bool c, string s) { Console.WriteLine((c ? "ok   " : "FAIL ") + s); if (!c) bad++; }
    static World W(long m = 10000000, bool lic = true) { var w = new World(); w.New(7); w.money = m; if (lic) w.earned = 1000000; return w; }
    static void Run(World w, float s) { for (int i = 0; i < s * 20; i++) w.Tick(0.05f); w.ev.Clear(); }
    static double Vol(World w) { double v = 0; foreach (float h in w.f.h) v += h; return v * 0.25; }
    static void Line(World w, int x, int z, int r, int n) { for (int i = 0; i < n; i++) { int e = w.Build(BKind.Belt, x + World.DX(r) * i, z + World.DZ(r) * i, r); if (e != 0) Ok(false, $"belt {i} at {x},{z}: {e}"); } }
    static int Main()
    {
        var w = W(0, false); double v0 = Vol(w); for (int i = 0; i < 641 * 641; i++) w.f.Wake(i); for (int i = 0; i < 400 && w.f.ActiveCount > 0; i++) w.f.Relax(500000);
        Ok(Math.Abs(Vol(w) - v0) < 25, $"sliding keeps the sand: {Vol(w) - v0:0.00} m3 of {v0:0}"); Ok(w.f.ActiveCount == 0, "the untouched desert comes to rest"); Ok(w.finds.All(q => !w.Exposed(q)), "nothing is uncovered at the start");
        // by hand with the spoon until the first licence, the way a player would
        w = W(0, false); var p = new Player { id = 1, x = 0, z = 3 }; w.players[1] = p; p.y = w.f.Height(0, 3); int pad = w.list[0].id; double t = 0, tl = 0, tr = 0; float ang = 0; var log = "";
        while (w.LicenceLevel < 1 && t < 3600) { ang += 0.37f; float dx = (float)Math.Cos(ang) * 2.5f, dz = (float)Math.Sin(ang) * 1.5f - 1.5f; w.DigBy(p, p.x + dx, p.z + dz); w.Tick(0.05f); t += 0.05; if (p.sand >= w.Pack) { w.Dump(p, pad); for (int i = 0; i < 80; i++) { w.Tick(0.05f); t += 0.05; } }
            if (w.up[0] < 1 && w.money >= 45) { w.Buy(Up.Tool); log += $" trowel {t:0}s"; } else if (w.up[1] < 1 && w.money >= 60) { w.Buy(Up.Pack); log += $" pack {t:0}s"; } }
        Ok(w.LicenceLevel == 1 && t > 60 && t < 600, $"first licence after {t / 60:0.0} min;{log}"); _ = tl + tr;
        // digger -> belt -> pad
        w = W(); Ok(w.Build(BKind.Digger, -10, 7, 1) == 0, "digger placed"); Ok(w.Build(BKind.Solar, -10, 12, 0) == 0, "solar placed"); Line(w, -7, 8, 1, 5); long e0 = w.earned; Run(w, 60); Ok(w.earned - e0 > 200, $"digger line earns {(w.earned - e0)} a minute"); 
        // glass line
        w = W(); w.Build(BKind.Digger, -18, 7, 1); w.Build(BKind.Digger, -18, -2, 0); w.Build(BKind.Solar, -18, 12, 0); w.Build(BKind.Solar, -15, 12, 0); w.Build(BKind.Solar, -12, 12, 0);
        Line(w, -15, 8, 1, 3); Ok(w.Build(BKind.Furnace, -12, 7, 1) == 0, "furnace placed"); Line(w, -9, 8, 1, 7); Run(w, 60); Ok(w.sold[2] > 8, $"glass sold in a minute: {w.sold[2]}");
        // splitter shares evenly
        w = W(); w.Build(BKind.Silo, -20, -20, 1); w.list.Last().stock[1] = 300; Line(w, -17, -19, 1, 2); w.Build(BKind.Splitter, -15, -19, 1); Line(w, -14, -19, 1, 2); w.Build(BKind.Silo, -12, -20, 1); Line(w, -15, -18, 0, 2); w.Build(BKind.Silo, -16, -16, 0); Line(w, -15, -20, 2, 2); w.Build(BKind.Silo, -16, -24, 2); Run(w, 90); var si = w.list.Where(b => b.kind == BKind.Silo).Skip(1).Select(b => b.Total).ToArray(); Ok(si.Max() - si.Min() <= 2 && si.Sum() > 295, "splitter: " + string.Join("/", si));
        // whole chain and worm
        w = W(); int E(int k) { if (k != 0) Ok(false, "placing: " + k); return k; }
        E(w.Build(BKind.WormDock, -22, -20, 0)); var dock = w.list.Last(); dock.fed = 40; E(w.Build(BKind.Thumper, -10, -20, 0)); w.list.Last().fed = 12; for (int i = 0; i < 6; i++) E(w.Build(BKind.Turbine, 10 + i * 3, -20, 0));
        World.OutCell(dock, out int ox, out int oz); E(w.Build(BKind.Belt, ox, oz, 0)); E(w.Build(BKind.Silo, ox - 1, oz + 1, 0)); double before = Vol(w); Run(w, 150); Ok(w.worms.Count == 1, "a worm came"); Ok(dock.Total + w.list.Last().Total > 200, $"the worm brought {dock.Total + w.list.Last().Total} loads, state {w.worms[0].st}, ate {before - Vol(w):0} m3");
        // drones, crystal
        w = W(); w.Build(BKind.Turbine, 20, 20, 0); E(w.Build(BKind.DronePort, 15, -20, 0)); var dp = w.list.Last(); dp.stock[1] = 60; e0 = w.earned; Run(w, 60); Ok(w.earned - e0 == 600, $"drones sold {w.earned - e0}");
        E(w.Build(BKind.Grower, 5, -20, 0)); var g = w.list.Last(); g.stock[1] = 6; g.stock[2] = 12; Run(w, 30); Ok(g.outCount >= 3, $"crystals made {g.outCount}");
        // finds
        w = W(); p = new Player { id = 1 }; w.players[1] = p; var q = w.finds[1]; p.x = q.x + 1; p.z = q.z; for (int i = 0; i < 400 && !w.Exposed(q); i++) { w.f.Dig(q.x, q.z, 1.2f, 0.2f); w.Tick(0.05f); } Ok(w.Exposed(q) && w.Take(p, 1) && !w.Take(p, 1), "a buried find can be uncovered and taken once");
        // sinking: dig all round a silo
        w = W(); w.Build(BKind.Silo, 12, -12, 0); var s0 = w.list.Last(); float y0 = s0.y; for (int k = 0; k < 900; k++) { double a = k * .3; w.f.Dig(13.5f + (float)Math.Cos(a) * 4, -10.5f + (float)Math.Sin(a) * 4, 1, 0.12f); w.Tick(0.05f); } Ok(s0.y < y0 - 0.1f, $"a building sinks with the sand: {y0:0.00} to {s0.y:0.00}");
        // save, load
        var ms = new MemoryStream(); w.Write(new BinaryWriter(ms)); var w2 = new World(); ms.Position = 0; Ok(w2.Read(new BinaryReader(ms)) && w2.list.Count == w.list.Count && w2.money == w.money && Math.Abs(Vol(w2) - Vol(w)) < 3, $"save and load, {ms.Length / 1024} KB"); 
        // how long the climb takes: hand digging, then a digger line for every bit of money
        w = W(0, false); p = new Player { id = 1, x = 0, z = 3 }; w.players[1] = p; pad = w.list[0].id; t = 0; ang = 0; var lic = new double[5]; int lines = 0, i0 = 0; double eco = 0;
        while (t < 7200 && w.LicenceLevel < 4) { ang += .37f; if (i0++ % 1200 == 0) { p.x = (float)Math.Cos(i0 * .7) * 14; p.z = (float)Math.Sin(i0 * .7) * 14 - 6; } w.DigBy(p, p.x + (float)Math.Cos(ang) * 2.5f, p.z + (float)Math.Sin(ang) * 1.5f - 1.5f); w.Tick(.05f); t += .05; if (p.sand >= w.Pack) { w.Dump(p, pad); for (int i = 0; i < 80; i++) { w.Tick(.05f); t += .05; } }
            for (int u = 0; u < 2; u++) { int c = Rules.UpCost((Up)u, w.up[u]); if (c > 0 && w.money >= c && c < 500 + w.earned / 3) w.Buy((Up)u); }
            // from here on the machines are counted as money per second: digger+solar+belts 480 gives 5, with a furnace 1300 gives 11, with grower and power 6000 gives 57 per pair
            if (w.LicenceLevel >= 1 && w.LicenceLevel < 2 && w.money > 500) { w.money -= 480; eco += 5; lines++; } else if (w.LicenceLevel == 2 && w.money > 1400) { w.money -= 1350; eco += 11; lines++; } else if (w.LicenceLevel == 3 && w.money > 7000) { w.money -= 6800; eco += 28; lines++; }
            w.money += (long)0; carry += eco * .05; if (carry > 10) { long c = (long)carry; carry -= c; w.money += c; w.earned += c; } if (w.LicenceLevel > 0 && lic[w.LicenceLevel] == 0) lic[w.LicenceLevel] = t; }
        Console.WriteLine("licences after min: " + string.Join(", ", lic.Skip(1).Select(o => (o / 60).ToString("0"))) + $", {lines} lines");
        // random play
        w = W(); var r = new Random(3); p = new Player { id = 1 }; w.players[1] = p; var sw = Stopwatch.StartNew(); int built = 0; var why = new int[8];
        for (int i = 0; i < 24000; i++) { if (i % 6 == 0) { var k = (BKind)r.Next((int)BKind.Count); if (r.Next(3) > 0) k = BKind.Belt; if (w.list.Count < 600 && w.Build(k, r.Next(-40, 40), r.Next(-40, 40), r.Next(4)) == 0) built++; } if (r.Next(60) == 0 && w.list.Count > 9) w.Remove(w.list[r.Next(w.list.Count)].id); if (i % 20 == 0) foreach (var b in w.list) if (b.kind == BKind.Hopper || b.kind == BKind.Silo) for (int k = 1; k < 5; k++) if (w.Room(b, (Item)k) > 5) b.stock[k] += 3; p.x = r.Next(-60, 60); p.z = r.Next(-60, 60); w.DigBy(p, p.x + 1, p.z); w.Tick(0.05f); w.ev.Clear(); }
        Ok(w.f.h.All(h => !float.IsNaN(h)) && w.f.h.Zip(w.f.rock, (a, b) => a - b).Min() > -0.002f, "no broken heights, no sand below the rock"); Ok(w.worms.All(o => !float.IsNaN(o.x) && Math.Abs(o.x) < 200), $"20 min of random play: {built} built ({string.Join(",", why)}), {w.worms.Count} worms, {sw.ElapsedMilliseconds / 24000f:0.00} ms a tick, home cleared {w.f.Cleared(42) * 100:0.0}%");
        Console.WriteLine(bad == 0 ? "ALL GOOD" : bad + " FAILED"); return bad;
    }
}
