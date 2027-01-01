using System; using System.Collections.Generic; using System.Linq;
namespace SandBarons
{
/// <summary>For the tests: plays the whole game on the rules alone, about as fast as a careful person, and says how long each step takes. "dotnet run -c Release balance [seed]"</summary>
public static class Balance
{
    public class Ply
    {
        public World w = new World(); public Player p = new Player { id = 1 }; Random r; public List<(double t, string s)> log = new List<(double, string)>(); int fails; public Dictionary<BKind, int> n = new Dictionary<BKind, int>(); readonly List<Building> pads = new List<Building>(); public double busy; public int modules;
        public Ply(int seed) { r = new Random(seed); w.New(seed); w.players[1] = p; p.x = 0; p.z = -2; p.y = w.f.Height(0, -2); pads.Add(w.list[0]); w.wildIn = 1e9f; }
        /// <summary>What a pack after the other would bring by hand now, with a pad 9 m away: money a minute.</summary>
        public double ByHand() { double units = w.Pack, dig = units / Rules.ToolScoop[w.Tool] * Rules.ToolTime[w.Tool] * 1.15, walk = 2 * 9 / Rules.WalkSpeed(w.up[(int)Up.Boots]) + 1.5; return units / 10 * 10 * w.Deal / (dig + walk) * 60; }
        public void Say(string s) { log.Add((w.time / 60, s)); double all = Rate(), h = ByHand(); Console.WriteLine($"  {w.time / 60,6:0.0} min  {s}   ${w.money:N0}   {all:N0}/min   by hand {h:N0}/min = {(all + h < 1 ? 0 : h / (all + h) * 100):0}%   sand {w.f.LeftPart * 100:0.0}%"); }
        readonly Queue<(double, long)> inc = new Queue<(double, long)>(); public double Rate() { if (inc.Count < 2) return 0; var a = inc.First(); return (w.earned - a.Item2) / Math.Max(1, w.time - a.Item1) * 60; }
        double incT; int lic; public static Action<World> Each; /// <summary>The self-test hangs in here: gets what has happened, and may hold the bot up while a picture of it is drawn.</summary>
        public static Action<List<Ev>, int> Beat; int beats; double eachT = 300; public void Wait(double s) { for (int i = 0; i < s * 20; i++) { w.Tick(.05f); Beat?.Invoke(w.ev, ++beats); w.ev.Clear(); if (Each != null && w.time > eachT) { eachT = w.time + 300; Each(w); } if (w.time > incT) { incT = w.time + 5; inc.Enqueue((w.time, w.earned)); while (inc.Count > 24) inc.Dequeue(); } if (w.LicenceLevel > lic) { lic = w.LicenceLevel; Say("LICENCE " + lic + " " + Rules.LicenceEn[lic]); } } }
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
        /// <summary>A second and a third line from the sides of a dock.</summary>
        void Sides(Building a, Building b)
        {
            foreach (int side in new[] { 1, 3 }) for (int t = 0; t < 24; t++)
            {
                World.SideCell(a, side, out int sx, out int sz, out int rot); int bx = b.x + r.Next(b.W), bz = b.z + r.Next(b.D); var l = w.Plan(sx, sz, bx, bz, rot, (t & 1) == 1, out var into); if (into != b || l.Count == 0 || l.Exists(c => c.err != 0 || c.old) || l.Count > 44 || l[0].rot != rot || l[0].x != sx || l[0].z != sz) continue; var ids = new List<int>(); bool ok = true; foreach (var c in l) { if (w.Build(BKind.Belt, c.x, c.z, c.rot) != 0) { ok = false; break; } ids.Add(w.list[w.list.Count - 1].id); } if (ok) { lines++; Wait(3 + l.Count * .12); break; } foreach (int id in ids) { long m = w.money; w.Remove(id); w.money = m + 4; }
            }
        }
        public int lines; Building Pad() => pads[r.Next(pads.Count)];
        bool Power(int need) { int have = 0, use = 0; foreach (var b in w.list) { int q = b.Def.power; if (q < 0) have += (int)(-q * (b.kind == BKind.Solar ? .55f : 1)); else use += q; } float pu = 1; for (int t = 0; t < 30 && have * pu < use + need; t++) { var k = w.LicenceLevel >= 3 && w.money > 1600 ? BKind.Turbine : BKind.Solar; var b = Put(k, 0, 0, 8, 38, 0); if (b == null) return false; have += k == BKind.Turbine ? 30 : 3; Wait(5); } while (w.LicenceLevel >= 1 && w.Store < use * 60 && w.money > 1200 && n.GetValueOrDefault(BKind.Solar) > 0) { if (Put(BKind.Battery, 0, 0, 8, 38, 0) == null) break; Wait(3); } return true; }
        /// <summary>sand digger, then the chain of machines "k", then a pad. More inputs get their own feeders.</summary>
        Building Chain(BKind k, Building to, int depth)
        {
            if (k == BKind.Digger) { if (!Power(3)) return null; for (int t = 0; t < 6; t++) { var d = Put(BKind.Digger, to.CX, to.CZ, 7, 15); if (d == null) return null; Wait(5); if (Wire(d, to) != null) return d; Undo(d); } return null; }
            return null;
        }
        /// <summary>Sand of the storm: trees against the wind, a blower where many machines stand.</summary>
        public void Defend() { var b = w.list.Where(q => World.Fills(q.kind) && !w.Shelter(q.CX, q.CZ)).OrderBy(q => r.Next()).FirstOrDefault(); if (b == null) return; if (w.LicenceLevel >= 2 && w.money > 4000 && Power(5) && Put(BKind.Blower, b.CX, b.CZ, 3, 7, 0) != null) { Wait(4); return; } for (int t = 0; t < 3; t++) if (w.money > 100) Put(BKind.Tree, b.CX - Rules.WindX * 4, b.CZ - Rules.WindZ * 4, 0, 2, 0); Wait(3); }
        double cleanT; public int cleaned; public void Dust() { if (w.time < cleanT) return; cleanT = w.time + 8; var b = w.list.Where(q => q.silt > .35f).OrderByDescending(q => q.silt).FirstOrDefault(); if (b != null) { w.Clean(b.id); cleaned++; Wait(2.5); } }
        public static double Cost(BKind k) => Rules.Def(k).cost * 1.5 + 200;
        int lastFail; public bool Camp() { for (int t = 0; t < 12; t++) { var from = w.list.Where(b => b.kind == BKind.Outpost).ToList(); float ox = 0, oz = 0; if (from.Count > 0 && r.Next(4) > 0) { var f = from[r.Next(from.Count)]; ox = f.CX; oz = f.CZ; } var o = Put(BKind.Outpost, ox, oz, 24, 40, 1); if (o == null) continue; Wait(10); var q = Put(BKind.TradePad, o.CX, o.CZ, 10, 26, 6); if (q == null) { Undo(o); continue; } pads.Add(q); Wait(8); return true; } return false; }
        /// <summary>A worm of your own: a dock with its sifter, somewhere with a call.</summary>
        public bool WormHome()
        {
            var at = Pad(); if (!Power(16)) return false; var d = Put(BKind.WormDock, at.CX, at.CZ, 12, 30, 3); if (d == null) { Camp(); return false; } Wait(10); if (Wire(d, at) == null || !Black(d)) { Undo(d); fails++; if (fails % 4 == 0) Camp(); return false; } Sides(d, at); if (!w.list.Exists(b => b.kind == BKind.Thumper)) { var th = Put(BKind.Thumper, at.CX, at.CZ, 14, 40, 2); if (th == null || !Black(th)) return false; }
            Wait(20); return true;
        }
        /// <summary>Black sand for a dock: a digger with a filter before it; what is not black goes to a pad by robots or lies in a silo. Here in short: a digger beside it whose black sand is carried over by hand.</summary>
        bool Black(Building to) { fedBy.Add(to.id); return true; } readonly HashSet<int> fedBy = new HashSet<int>(); double feedT; public void Carry() { if (w.time < feedT) return; feedT = w.time + 20; int black = w.sold[3] - took; foreach (int id in fedBy) if (w.byId.TryGetValue(id, out var b)) { int need = Math.Min(black, w.Room(b, Item.Black)); if (need <= 0) continue; long cost = (long)(need * 60 * w.Deal); if (w.money < cost) return; w.money -= cost; b.fed += need; took += need; black -= need; } } int took;
        /// <summary>An underground funnel with a line to a pad.</summary>
        public bool Funnel() { var at = Pad(); if (!Power(60)) return false; var h = Put(BKind.Funnel, at.CX, at.CZ, 8, 26, 2); if (h == null) return false; if (Wire(h, at) == null) { Undo(h); return false; } Sides(h, at); Wait(20); return true; }
        public void Feed(Building th) { } public void Hub() { var at = Pad(); Power(8); var h = Put(BKind.RobotHub, at.CX, at.CZ, 8, 24, 2); if (h != null && Wire(h, at) == null) Undo(h); Wait(10); }
        void Log2(string s) => Console.WriteLine("     " + s);
        public bool Module(BKind k)
        {
            if (pads.Count < 1 + modules / 5 && w.LicenceLevel >= 2 && w.money > 1200 + Cost(k)) { float fx = 0, fz = 0; if (w.LicenceLevel >= 3 && pads.Count >= 3 && w.money > 9000 + Cost(k) && r.Next(2) == 0) { double a = r.NextDouble() * 6.283; var o = Put(BKind.Outpost, (float)Math.Cos(a) * 36, (float)Math.Sin(a) * 36, 0, 8); if (o != null) { fx = o.CX * 1.6f; fz = o.CZ * 1.6f; } } var q = Put(BKind.TradePad, fx, fz, fx == 0 ? 18 : 0, 34, 3); if (q != null) { pads.Add(q); Wait(8); } }
            if (fails > lastFail + 5 && w.LicenceLevel >= 3 && w.money > 5000) { lastFail = fails; Camp(); }
            var made = Chain(k, r.Next(2) == 0 ? pads[pads.Count - 1] : Pad(), 0); if (made == null) { fails++; Wait(5); return false; } modules++; Wait(12 + (k == BKind.Digger ? 0 : 20)); return true;
        }
        /// <summary>Money that lies about goes into the machines that stand.</summary>
        void Better() { if (w.LicenceLevel < 2 || modules < 14) return; for (int t = 0; t < 4; t++) { Building best = null; long bc = long.MaxValue; foreach (var q in w.list) { if (World.Better(q.kind) != 1 && World.Better(q.kind) != 3 || q.kind == BKind.Digger && q.turn < 0 || w.LicenceLevel < World.LevelLicence(q)) continue; int c = World.LevelCost(q); if (c > 0 && c < bc) { bc = c; best = q; } } if (best == null || bc > w.money * .5) return; if (!Power(best.Def.power > 0 ? 1 : 0)) return; w.Improve(best.id); better++; Wait(2); } } public int better;
        public void Upgrades(double part)
        {
            Better();
            for (int t = 0; t < 3; t++) { int best = -1; double bc = 1e18; for (int i = 0; i < (int)Up.Count; i++) { if (i == (int)Up.Worm && w.worms.Count == 0 || (i == 0 || i == 1 || i == 2) && w.LicenceLevel > 2 || i == (int)Up.Worm && w.LicenceLevel < 4) continue; int c = Rules.UpCost((Up)i, w.up[i]); if (c > 0 && c < bc) { bc = c; best = i; } } if (best < 0 || bc > w.money * part) return; w.Buy((Up)best); Wait(1.5); }
        }
        public void Clean() { foreach (var d in w.list.Where(b => b.kind == BKind.Digger && b.turn < 0 && !b.on).ToList()) { w.money += 160; w.Remove(d.id); n[BKind.Digger]--; } }
        public int Fails => fails;
    }
    /// <summary>The world the bot is in.</summary>
    public static World Now; public static void Run(string[] a)
    {
        int seed = a.Length > 1 ? int.Parse(a[1]) : 77; double max = a.Length > 2 ? double.Parse(a[2]) : 300; var g = new Ply(seed); var w = g.w; Now = w; Console.WriteLine("seed " + seed); int stuck = 0, defAt = -1; var r2 = new Random(1); double nextSay = 10;
        while (w.time < max * 60 && w.LicenceLevel < 5)
        {
            int l = w.LicenceLevel; if (w.time / 60 > nextSay) { nextSay += 30; g.Say("..  modules " + g.modules + " better " + g.better + "  " + string.Join(" ", g.n.Where(q => q.Value > 0).Select(q => q.Key + ":" + q.Value))); g.Clean(); }
            if (l < 1) { g.Upgrades(1); g.Hand(); continue; } g.Upgrades(l < 3 ? .45 : .35);
            int D = g.n.GetValueOrDefault(BKind.Digger); BKind want = BKind.Digger; g.Dust(); if (g.modules % 4 == 3 && w.money > 900 && defAt != g.modules) { defAt = g.modules; g.Defend(); }
            if (l == 1 && D >= 6) { g.Hand(); continue; } if (g.modules > 140) { if (l >= 4 && w.money > Rules.Def(BKind.Funnel).cost * 1.15) g.Funnel(); g.Wait(20); continue; }
            if (w.money > Ply.Cost(want) * 1.15) { if (g.Module(want)) stuck = 0; else if (++stuck > 3) { g.Wait(10); } } else if (g.Rate() < 1500 && l < 3) g.Hand(); else g.Wait(5);
        }
        if (w.LicenceLevel >= 5 && a.Length > 3)
        {
            int thFed = -1; double thT = 0, funT = 0; g.Say("the worms"); while (w.time < max * 60 && w.ending == 0) { g.Carry(); g.Dust(); g.Upgrades(.4); if (w.time / 60 > nextSay) { nextSay = w.time / 60 + 15; g.Say(".. worms " + w.worms.Count + " levels " + string.Join("", w.worms.Select(q => q.Level)) + " sand left " + (w.f.LeftPart * 100).ToString("0.0") + "% docks " + string.Join(" ", w.list.Where(b => b.kind == BKind.WormDock).Select(b => b.Total + (w.Leads(b) == null ? "!" : ""))) + " lines " + g.lines + " belts " + w.up[(int)Up.Belts]); g.Clean(); } int docks = g.n.GetValueOrDefault(BKind.WormDock); var th = w.list.Find(b => b.kind == BKind.Thumper); if (th != null && docks > w.worms.Count && th.fed == thFed && w.time > thT) { g.Feed(th); thT = w.time + 240; } if (th != null && th.fed != thFed) { thFed = th.fed; thT = w.time + 200; } if (g.n.GetValueOrDefault(BKind.RobotHub) < docks / 2) g.Hub(); if (docks < 14 && w.money > 120000) { g.WormHome(); } else if (docks >= 14 && g.n.GetValueOrDefault(BKind.Funnel) < 8 && w.money > 400000 && w.time > funT) { funT = w.time + (g.Funnel() ? 120 : 20); } else if (g.modules < 160 && w.money > 3000 && r2.Next(2) == 0) g.Module(BKind.Digger); else g.Wait(20); }
            g.Say("sand " + (w.f.LeftPart * 100).ToString("0.0") + "%, ending " + w.ending);
        }
        for (int k = 0; k < 5; k++) Console.Write($"  land {k}: {w.f.LandPart(k) * 100:0.0}%"); Console.WriteLine($"  cleaned {g.cleaned}, sold {string.Join("/", w.sold)}"); g.Say("END  modules " + g.modules + " failed " + g.Fails + "  " + string.Join(" ", g.n.Where(q => q.Value > 0).Select(q => q.Key + ":" + q.Value)) + "  sand left " + (w.LeftShown * 100).ToString("0.0") + "%");
    }
}
}
