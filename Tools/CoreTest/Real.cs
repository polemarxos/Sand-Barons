using System; using System.Linq; using System.Collections.Generic; using SandBarons;
/// <summary>The mechanics as they are really played: one lamp and not four, no power, too little power, a storm, a base that runs on the sun.</summary>
static class Real
{
    static World Flat(float h, int seed = 77) { var w = new World(); w.New(seed); w.money = 1L << 40; w.earned = 5000000; w.stormIn = w.wildIn = 1e9f; for (int i = 0; i < w.f.h.Length; i++) { w.f.rock[i] = 0; w.f.h[i] = h; w.f.rich[i] = h / 4; } w.f.Virgin(); w.caves.Clear(); w.props.Clear(); w.pools.Clear(); w.f.Count(true); return w; }
    static List<Ev> Run(World w, double s) { var l = new List<Ev>(); for (int i = 0; i < s * 20; i++) { w.Tick(.05f); l.AddRange(w.ev); w.ev.Clear(); } return l; }
    static Building Put(World w, BKind k, int x, int z, int r = 0) { int e = w.Build(k, x, z, r); if (e != 0) Console.WriteLine($"  {k} at {x} {z}: error {e}"); return w.list.Last(); }
    static void At(World w, float day) => w.time = Rules.DayLength * (day - .34f);
    public static void All(Action<bool, string> Ok)
    {
        World.Wilds = true;
        foreach (var kind in new[] { BKind.Silo, BKind.WormDock, BKind.Outlet, BKind.Station }) foreach (int far in new[] { 8, 9 }) foreach (int pw in new[] { 0, 1, 2 })
        {
            int lost = 0, came = 0, paid = 0; for (int s = 0; s < 6; s++) { var w = Flat(1, 100 + s * 7); var b = Put(w, kind, 20, 0); b.stock[2] = 100; Put(w, BKind.Lamp, 20 + far, 1); if (pw == 1) { Put(w, BKind.Turbine, -12, -12); for (int i = 0; i < 6; i++) Put(w, BKind.Harpoon, -8 - i * 3, 14).broken = false; foreach (var q in w.list) if (q.kind == BKind.Harpoon) q.silt = 0; } else if (pw == 2) Put(w, BKind.Battery, -12, -12); At(w, .92f); Run(w, 2); foreach (var q in w.list.ToArray()) if (q.kind == BKind.Harpoon) w.Remove(q.id); came += w.Rob(); var ev = Run(w, 90); lost += 100 - b.Total; paid += ev.Count(e => e.k == EvKind.BeastGone); }
            Ok(lost == 0 && paid == came, $"one lamp {far} m from a {kind}, {(pw == 0 ? "no power at all" : pw == 1 ? "power" : "an empty battery")}: {came} bandits, {lost} loads gone, {paid} driven off");
        }
        { int lost = 0, came = 0; for (int s = 0; s < 6; s++) { var w = Flat(1, 300 + s); var b = Put(w, BKind.Silo, 20, 0); b.stock[2] = 300; Put(w, BKind.Fire, 24, 1); At(w, .92f); came += w.Rob(); Run(w, 90); lost += 300 - b.Total; } Ok(lost == 0, $"a campfire by the silo: {came} bandits, {lost} loads gone"); }
        { int lost = 0, came = 0; for (int s = 0; s < 6; s++) { var w = Flat(1, 300 + s); var b = Put(w, BKind.Silo, 20, 0); b.stock[2] = 300; Put(w, BKind.Lamp, -30, 1); At(w, .92f); came += w.Rob(); Run(w, 90); lost += 300 - b.Total; } Ok(lost > 0, $"a lamp 50 m away helps nobody: {came} bandits, {lost} loads gone"); }
        { var w = Flat(1); w.earned = 6000; At(w, .92f); Put(w, BKind.Lamp, 20, 0); var p = new Player { id = 1, x = 24, z = 0, sand = 100 }; w.players[1] = p; var ev = Run(w, 250); Ok(!ev.Any(e => e.k == EvKind.Stung), "no scorpion stings under a lamp without power"); }
        // wild worms against harpoons, on a base of twenty machines
        foreach (int guns in new[] { 0, 1, 2, 4 }) { World.Wilds = false; int broke = 0, killed = 0, shots = 0; double t0 = 0; for (int s = 0; s < 10; s++) { var w = Flat(3, 500 + s); At(w, .5f); for (int i = 0; i < 20; i++) Put(w, BKind.Solar, -10 + i % 5 * 6, 13 + i / 5 * (guns == 2 ? 6 : 4)); for (int i = 0; i < 2; i++) Put(w, BKind.Turbine, -14 + i * 3, -12); var at = new[] { (0, 1), (5, 29), (-14, 18), (18, 18) }; for (int i = 0; i < guns; i++) Put(w, BKind.Harpoon, at[i].Item1, at[i].Item2); w.ev.Clear(); w.Raid(); double t = 0; var ev = new List<Ev>(); while (t < 120 && w.worms.Count > 0) { ev.AddRange(Run(w, 1)); t++; } broke += ev.Count(e => e.k == EvKind.Broken); killed += ev.Count(e => e.k == EvKind.WildGone && e.b == 2); shots += ev.Count(e => e.k == EvKind.Shot); if (Environment.GetEnvironmentVariable("DBG") != null && s == 0) Console.WriteLine($"   power {w.powerMade} of {w.powerUsed} charge {w.charge} guns {string.Join(",", w.list.Where(q => q.kind == BKind.Harpoon).Select(q => q.CX + " " + q.CZ + (q.broken ? " broken" : "")))} ev {string.Join(" ", ev.Select(q => q.k))}"); t0 += t; } Ok(guns < 2 || broke <= (guns == 2 ? 4 : 1), $"{guns} harpoons, 10 wild worms: {broke} machines broken, {killed} worms beaten, {shots} shots, {t0 / 10:0} s each"); World.Wilds = true; }
        // a storm over a base that lives on the sun
        { var w = Flat(1); At(w, .45f); for (int i = 0; i < 3; i++) Put(w, BKind.Solar, 10 + i * 3, 12); var d = Put(w, BKind.Digger, 14, 2); Put(w, BKind.Blower, 11, 5); w.ForceStorm(); Run(w, Rules.StormTime - 2); Ok(d.silt < .05f, $"a blower on three solar panels keeps the digger clean in a storm: {d.silt:0.00} (power {w.powerMade} of {w.powerUsed})"); }
        { var w = Flat(1); At(w, .45f); for (int i = 0; i < 2; i++) Put(w, BKind.Solar, 10 + i * 3, 12); for (int i = 0; i < 5; i++) Put(w, BKind.Digger, 12 + i * 5, 0); var d = Put(w, BKind.Digger, 14, 6); Put(w, BKind.Blower, 11, 5); w.ForceStorm(); Run(w, Rules.StormTime - 2); Ok(d.silt < .05f, $"and with far too little power: {d.silt:0.00} (power {w.powerMade} of {w.powerUsed})"); }
        // everything that eats power, with a third of what it needs: slower, never dead
        foreach (var k in new[] { BKind.Digger, BKind.Pump, BKind.Funnel, BKind.Well, BKind.Harpoon, BKind.RobotHub, BKind.Cable, BKind.Thumper })
        {
            double Go(bool poor) { World.Wilds = false; var w = Flat(k == BKind.Well ? 0 : 3); At(w, .5f); int need = 0; var b = Put(w, k, 16, 0); if (k == BKind.Pump) Put(w, BKind.Outlet, 3, 7, 3); Building e = null; if (k == BKind.Cable) { b.stock[1] = 40; e = Put(w, BKind.Cable, 16, -30, 2); w.TryLink(b.id); } if (k == BKind.Thumper) { b.fed = 12; Put(w, BKind.WormDock, 24, 10); }
                if (!poor) for (int i = 0; i < 4; i++) Put(w, BKind.Turbine, -14 + i * 3, 14); else { int u = b.Def.power, n = Math.Max(1, (int)Math.Round(u / 3f / 6)); for (int i = 0; i < n; i++) Put(w, BKind.Solar, -14 + i * 3, 14); for (int i = 0; i < 1 && u < 18; i++) Put(w, BKind.Pump, -16, -8); }
                double v0 = w.f.h.Sum(q => (double)q) * .25; Worm wo = null; if (k == BKind.Harpoon) { wo = new Worm { id = 9999, wild = true, st = WormState.Raid, x = 30, z = 10, y = 4, hp = 5 }; w.worms.Add(wo); } if (k == BKind.RobotHub) { Put(w, BKind.Silo, 24, 4).broken = true; }
                var ev = Run(w, 40); need = 0; return k switch { BKind.Well => b.work, BKind.Harpoon => ev.Count(q => q.k == EvKind.Shot), BKind.RobotHub => ev.Count(q => q.k == EvKind.Repaired), BKind.Cable => e.Total + w.sold.Sum() + 40 - b.Total, BKind.Thumper => ev.Count(q => q.k == EvKind.WormCalled), _ => k == BKind.Digger ? b.Total + b.dig * .1 : v0 - w.f.h.Sum(q => (double)q) * .25 }; }
            double full = Go(false), poor2 = Go(true); Ok(full > 0 && poor2 > 0, $"{k}: with all the power {full:0.00}, with far too little {poor2:0.00}");
        }
        World.Wilds = false;
    }
}
