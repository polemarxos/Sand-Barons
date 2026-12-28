using System; using System.Collections.Generic; using System.Linq; using SandBarons;
/// <summary>Plays the whole game on the rules alone, about as fast as a careful person, and says how long each step takes. "dotnet run -c Release balance [seed]"</summary>
static class Balance
{
    class Ply
    {
        public World w = new World(); public Player p = new Player { id = 1 }; Random r; public List<(double t, string s)> log = new List<(double, string)>(); int fails; public Dictionary<BKind, int> n = new Dictionary<BKind, int>(); readonly List<Building> pads = new List<Building>(); public double busy; public int modules;
        public Ply(int seed) { r = new Random(seed); w.New(seed); w.players[1] = p; p.x = 0; p.z = -2; p.y = w.f.Height(0, -2); pads.Add(w.list[0]); w.wildIn = 1e9f; }
        public void Say(string s) { log.Add((w.time / 60, s)); Console.WriteLine($"  {w.time / 60,6:0.0} min  {s}   ${w.money:N0}   {Rate():N0}/min"); }
        readonly Queue<(double, long)> inc = new Queue<(double, long)>(); public double Rate() { if (inc.Count < 2) return 0; var a = inc.First(); return (w.earned - a.Item2) / Math.Max(1, w.time - a.Item1) * 60; }
        double incT; int lic; public void Wait(double s) { for (int i = 0; i < s * 20; i++) { w.Tick(.05f); w.ev.Clear(); if (w.time > incT) { incT = w.time + 5; inc.Enqueue((w.time, w.earned)); while (inc.Count > 24) inc.Dequeue(); } if (w.LicenceLevel > lic) { lic = w.LicenceLevel; Say("LICENCE " + lic + " " + Rules.LicenceEn[lic]); } } }
        /// <summary>One trip by hand: dig until the pack is full, walk back, sell.</summary>
        public void Hand()
        {
            var pad = w.list[0]; double a = r.NextDouble() * 6.283, d = 6 + r.NextDouble() * 6; float x = pad.CX + (float)(Math.Cos(a) * d), z = pad.CZ + (float)(Math.Sin(a) * d); if (w.At((int)Math.Floor(x), (int)Math.Floor(z)) != null) return; float walk = (float)d / Rules.WalkSpeed(w.up[(int)Up.Boots]); Wait(walk); p.x = x; p.z = z; p.y = w.f.Height(x, z); int miss = 0; while (p.sand < w.Pack && miss < 4) { int s = p.sand; double b = r.NextDouble() * 6.283; w.DigBy(p, x + (float)Math.Cos(b) * 1.6f, z + (float)Math.Sin(b) * 1.6f); Wait(Rules.ToolTime[w.Tool] + .12); if (p.sand == s) miss++; else miss = 0; } Wait(walk); p.x = pad.CX + 3; p.z = pad.CZ - 3; w.Dump(p, pad.id);
        }
        bool Clear(int x, int z, int W, int D, int m) { for (int i = -m; i < W + m; i++) for (int j = -m; j < D + m; j++) if (w.At(x + i, z + j) != null) return false; return true; }
        /// <summary>A machine near a spot, with room round it.</summary>
        Building Put(BKind k, float nx, float nz, float min, float max, int gap = 1)
        {
            var d = Rules.Def(k); if (w.LicenceLevel < d.licence || w.money < d.cost) return null; for (int t = 0; t < 260; t++) { double a = r.NextDouble() * 6.283, q = min + r.NextDouble() * (max - min); int rot = r.Next(4), W = (rot & 1) == 0 ? d.w : d.d, D = (rot & 1) == 0 ? d.d : d.w, x = (int)Math.Round(nx + Math.Cos(a) * q - W * .5), z = (int)Math.Round(nz + Math.Sin(a) * q - D * .5); if (!Clear(x, z, W, D, gap)) continue; p.x = 140; p.z = 140; if (w.Build(k, x, z, rot) != 0) continue; n[k] = n.TryGetValue(k, out int c) ? c + 1 : 1; return w.list[w.list.Count - 1]; } return null;
        }
        void Undo(Building b) { if (b == null || !w.byId.ContainsKey(b.id)) return; long m = w.money; w.Remove(b.id); w.money = m + b.Def.cost; n[b.kind]--; }
        /// <summary>A line from a machine to another, the way a player drags it.</summary>
        List<int> Wire(Building a, Building b)
        {
            for (int t = 0; t < 30; t++)
            {
                int side = r.Next(4), bx = b.x + r.Next(b.W), bz = b.z + r.Next(b.D); var l = w.Plan(a.x + a.W / 2, a.z + a.D / 2, bx, bz, 0, (t & 1) == 1, out var into); if (into != b || l.Count == 0 || l.Exists(c => c.err != 0 || c.old) || l.Count > 36) continue; var ids = new List<int>(); bool ok = true; foreach (var c in l) { if (w.Build(BKind.Belt, c.x, c.z, c.rot) != 0) { ok = false; break; } ids.Add(w.list[w.list.Count - 1].id); } if (ok && w.Leads(a) == b) { Wait(3 + l.Count * .12); return ids; } foreach (int id in ids) { long m = w.money; w.Remove(id); w.money = m + 4; }
            }
            return null;
        }
        Building Pad() => pads[r.Next(pads.Count)];
        bool Power(int need) { int have = 0, use = 0; foreach (var b in w.list) { int q = b.Def.power; if (q < 0) have += (int)(-q * (b.kind == BKind.Solar ? .55f : 1)); else use += q; } float pu = 1 + .35f * w.up[(int)Up.Power]; for (int t = 0; t < 30 && have * pu < use + need; t++) { var k = w.LicenceLevel >= 3 && w.money > 1600 ? BKind.Turbine : BKind.Solar; var b = Put(k, 0, 0, 8, 38, 0); if (b == null) return false; have += k == BKind.Turbine ? 30 : 3; Wait(5); } while (w.LicenceLevel >= 1 && w.Store < use * 60 && w.money > 1200 && n.GetValueOrDefault(BKind.Solar) > 0) { if (Put(BKind.Battery, 0, 0, 8, 38, 0) == null) break; Wait(3); } return true; }
        /// <summary>sand digger, then the chain of machines "k", then a pad. More inputs get their own feeders.</summary>
        Building Chain(BKind k, Building to, int depth)
        {
            if (k == BKind.Digger) { if (!Power(3)) return null; for (int t = 0; t < 6; t++) { var d = Put(BKind.Digger, to.CX, to.CZ, 7, 15); if (d == null) return null; Wait(5); if (Wire(d, to) != null) return d; Undo(d); } return null; }
            if (!Power(Rules.Def(k).power)) return null; for (int t = 0; t < 5; t++)
            {
                var m = Put(k, to.CX, to.CZ, 8, 16, 2); if (m == null) return null; Wait(8); if (Wire(m, to) == null) { Undo(m); continue; } var rec = Rules.Of(k); bool ok = true; foreach (var (it, need) in new[] { (rec.a, rec.na), (rec.b, rec.nb), (rec.c, rec.nc) }) { if (need == 0) continue; double want = need / rec.secs * 60 * .8; for (int c = 0; c < 2 && want > 0 && ok; c++) { var src = it == Item.Sand ? BKind.Digger : it == Item.Glass ? BKind.Furnace : it == Item.Crystal ? BKind.Grower : BKind.Sifter; var s = Chain(src, m, depth + 1); if (s == null) { if (c == 0) ok = false; break; } want -= it == Item.Sand ? 31 : it == Item.Glass ? 15 : 7.5; } } if (ok) return m; w.Remove(m.id); n[k]--; return null;
            }
            return null;
        }
        public static double Cost(BKind k) => k == BKind.Digger ? 500 : k == BKind.Furnace ? 1300 : k == BKind.Sifter ? 3400 : k == BKind.Grower ? 9000 : k == BKind.Polisher ? 13500 : 55000;
        int lastFail; public bool Camp() { for (int t = 0; t < 12; t++) { var from = w.list.Where(b => b.kind == BKind.Outpost).ToList(); float ox = 0, oz = 0; if (from.Count > 0 && r.Next(4) > 0) { var f = from[r.Next(from.Count)]; ox = f.CX; oz = f.CZ; } var o = Put(BKind.Outpost, ox, oz, 24, 40, 1); if (o == null) continue; Wait(10); var q = Put(BKind.TradePad, o.CX, o.CZ, 10, 26, 6); if (q == null) { Undo(o); continue; } pads.Add(q); Wait(8); return true; } return false; }
        /// <summary>A worm of your own: a dock with its sifter, somewhere with a call.</summary>
        public bool WormHome()
        {
            var at = Pad(); if (!Power(16)) return false; var d = Put(BKind.WormDock, at.CX, at.CZ, 12, 40, 3); if (d == null) { Camp(); return false; } Wait(10); if (Chain(BKind.Sifter, d, 1) == null) { Undo(d); return false; } if (!w.list.Exists(b => b.kind == BKind.Thumper)) { var th = Put(BKind.Thumper, at.CX, at.CZ, 14, 40, 2); if (th == null || Chain(BKind.Sifter, th, 1) == null) return false; }
            if (!w.list.Exists(b => b.kind == BKind.MassDriver && Math.Sqrt((b.CX - d.CX) * (b.CX - d.CX) + (b.CZ - d.CZ) * (b.CZ - d.CZ)) < 40)) { Power(25); if (Put(BKind.MassDriver, d.CX, d.CZ, 6, 34, 1) == null) Log2("no room for a driver"); } Wait(20); return true;
        }
        public void Feed(Building th) { Chain(BKind.Sifter, th, 1); } public void Hub() { var at = Pad(); Power(8); var h = Put(BKind.RobotHub, at.CX, at.CZ, 8, 24, 2); if (h != null && Wire(h, at) == null) Undo(h); Wait(10); }
        void Log2(string s) => Console.WriteLine("     " + s);
        public bool Module(BKind k)
        {
            if (pads.Count < 1 + modules / 5 && w.LicenceLevel >= 2 && w.money > 1200 + Cost(k)) { float fx = 0, fz = 0; if (w.LicenceLevel >= 3 && pads.Count >= 3 && w.money > 9000 + Cost(k) && r.Next(2) == 0) { double a = r.NextDouble() * 6.283; var o = Put(BKind.Outpost, (float)Math.Cos(a) * 36, (float)Math.Sin(a) * 36, 0, 8); if (o != null) { fx = o.CX * 1.6f; fz = o.CZ * 1.6f; } } var q = Put(BKind.TradePad, fx, fz, fx == 0 ? 18 : 0, 34, 3); if (q != null) { pads.Add(q); Wait(8); } }
            if (fails > lastFail + 5 && w.LicenceLevel >= 3 && w.money > 5000) { lastFail = fails; Camp(); }
            var made = Chain(k, r.Next(2) == 0 ? pads[pads.Count - 1] : Pad(), 0); if (made == null) { fails++; Wait(5); return false; } modules++; Wait(12 + (k == BKind.Digger ? 0 : 20)); return true;
        }
        public void Upgrades(double part)
        {
            for (int t = 0; t < 3; t++) { int best = -1; double bc = 1e18; for (int i = 0; i < (int)Up.Count; i++) { if (i == (int)Up.Sifter && !n.ContainsKey(BKind.Sifter) || i == (int)Up.Grower && !n.ContainsKey(BKind.Grower) || i == (int)Up.Shop && !n.ContainsKey(BKind.Polisher) && !n.ContainsKey(BKind.ChipFab) || i == (int)Up.Furnace && !n.ContainsKey(BKind.Furnace) || i == (int)Up.Worm && w.worms.Count == 0 || (i == 0 || i == 1 || i == 2) && w.LicenceLevel > 2 || i == (int)Up.Worm && w.LicenceLevel < 4) continue; int c = Rules.UpCost((Up)i, w.up[i]); if (c > 0 && c < bc) { bc = c; best = i; } } if (best < 0 || bc > w.money * part) return; w.Buy((Up)best); Wait(1.5); }
        }
        public void Clean() { foreach (var d in w.list.Where(b => b.kind == BKind.Digger && b.turn < 0 && !b.on).ToList()) { w.money += 160; w.Remove(d.id); n[BKind.Digger]--; } }
        public int Fails => fails;
    }
    public static void Run(string[] a)
    {
        int seed = a.Length > 1 ? int.Parse(a[1]) : 77; double max = a.Length > 2 ? double.Parse(a[2]) : 300; var g = new Ply(seed); var w = g.w; Console.WriteLine("seed " + seed); int stuck = 0; var r2 = new Random(1); double nextSay = 10;
        while (w.time < max * 60 && w.LicenceLevel < 5)
        {
            int l = w.LicenceLevel; if (w.time / 60 > nextSay) { nextSay += 10; g.Say("..  modules " + g.modules + "  " + string.Join(" ", g.n.Where(q => q.Value > 0).Select(q => q.Key + ":" + q.Value))); g.Clean(); }
            if (l < 1) { g.Upgrades(1); g.Hand(); continue; } g.Upgrades(l < 3 ? .45 : .35);
            int D = g.n.GetValueOrDefault(BKind.Digger); BKind want = l == 1 ? BKind.Digger : l == 2 ? BKind.Furnace : l == 3 ? (g.n.GetValueOrDefault(BKind.Sifter) < 1 ? BKind.Sifter : BKind.Grower) : g.modules % 3 == 0 ? BKind.Grower : g.modules % 3 == 1 ? BKind.Polisher : BKind.ChipFab;
            if (l == 1 && D >= 6) { g.Hand(); continue; } if (g.modules > 60) { g.Wait(20); continue; }
            if (w.money > Ply.Cost(want) * 1.15) { if (g.Module(want)) stuck = 0; else if (++stuck > 3) { if (g.Module(BKind.Furnace)) stuck = 0; else g.Wait(10); } } else if (g.Rate() < 1500 && l < 3) g.Hand(); else g.Wait(5);
        }
        if (w.LicenceLevel >= 5 && a.Length > 3)
        {
            int thFed = -1; double thT = 0; g.Say("the worms"); while (w.time < max * 60 && w.ending == 0) { g.Upgrades(.4); if (w.time / 60 > nextSay) { nextSay = w.time / 60 + 15; g.Say(".. worms " + w.worms.Count + " levels " + string.Join("", w.worms.Select(q => q.Level)) + " sand left " + (w.f.LeftPart * 100).ToString("0.0") + "%"); g.Clean(); } int docks = g.n.GetValueOrDefault(BKind.WormDock); var th = w.list.Find(b => b.kind == BKind.Thumper); if (th != null && docks > w.worms.Count && th.fed == thFed && w.time > thT) { g.Feed(th); thT = w.time + 240; } if (th != null && th.fed != thFed) { thFed = th.fed; thT = w.time + 200; } if (g.n.GetValueOrDefault(BKind.RobotHub) < docks / 2) g.Hub(); if (docks < 14 && w.money > 120000) { g.WormHome(); } else if (g.modules < 40 && w.money > 80000 && r2.Next(3) == 0) g.Module(BKind.ChipFab); else g.Wait(20); }
            g.Say("sand " + (w.f.LeftPart * 100).ToString("0.0") + "%, ending " + w.ending);
        }
        g.Say("END  modules " + g.modules + " failed " + g.Fails + "  " + string.Join(" ", g.n.Where(q => q.Value > 0).Select(q => q.Key + ":" + q.Value)) + "  sand left " + (w.LeftShown * 100).ToString("0.0") + "%");
    }
}
