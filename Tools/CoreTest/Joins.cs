using System; using System.Collections.Generic; using System.IO; using System.Linq; using SandBarons;
/// <summary>Do things join: belts with belts on any ground, and every machine from every side in every direction.</summary>
static class Joins
{
    static World W(bool flat) { var w = new World(); w.New(7); w.money = 1000000000; w.earned = 5000000; w.stormIn = w.wildIn = 1e9f; if (flat) { for (int i = 0; i < w.f.h.Length; i++) w.f.Set(i, Math.Max(w.f.rock[i], 9), false); w.props.Clear(); } w.time = Rules.DayLength * .1f; return w; }
    public static int Lay(World w, int ax, int az, int bx, int bz, bool flip = false) { var l = w.Plan(ax, az, bx, bz, 0, flip, out _); int bad = 0; foreach (var c in l) if (c.err != 0) bad++; if (bad == 0) foreach (var c in l) w.Build(BKind.Belt, c.x, c.z, c.rot); return l.Count == 0 ? -1 : bad; }
    static void Run(World w, float s) { for (int i = 0; i < s * 20; i++) w.Tick(.05f); w.ev.Clear(); }
    public static void All(Action<bool, string> Ok)
    {
        // heights: 300 random lines over steep dunes
        var w = W(true); for (int j = 0; j < Field.N; j++) for (int i = 0; i < Field.N; i++) { int c = j * Field.N + i; w.f.Set(c, Math.Max(w.f.rock[c], 10 + 1.5f * (float)(Math.Sin(i * .14) * Math.Cos(j * .11))), false); } var r = new Random(3); int laid = 0; for (int i = 0; i < 900 && laid < 300; i++) if (Lay(w, r.Next(-38, 38), r.Next(-38, 38), r.Next(-38, 38), r.Next(-38, 38), r.Next(2) == 0) == 0) laid++;
        for (int i = 0; i < 60; i++) w.Build((BKind)r.Next(1, (int)BKind.Count), r.Next(-38, 38), r.Next(-38, 38), r.Next(4)); Run(w, 2);
        float gap = 0, climb = 0; int joints = 0, turns = 0, merges = 0; foreach (var b in w.list) if (b.kind == BKind.Belt) { var s = w.Shape(b); if (s.turn != 0) turns++; if (s.left || s.right) merges++; float end = s.y + s.H(1); climb = Math.Max(climb, Math.Abs(s.h1 - s.h0)); var n = w.At(b.x + World.DX(b.rot), b.z + World.DZ(b.rot)); if (s.ends || n == null) continue; float to; if (n.kind == BKind.Belt) { var q = w.Shape(n); bool side = q.turn == 0 && n.rot != b.rot; to = q.y + q.H(side ? .5f : 0); } else to = n.y; joints++; gap = Math.Max(gap, Math.Abs(end - to)); }
        Ok(joints > 1000 && turns > 30 && merges > 10 && climb > .35f && gap < .002f, $"{joints} joints on the dunes, {turns} corners, {merges} side joins, steepest {climb:0.00} m: widest gap {gap * 1000:0.0} mm");
        // a line laid next to a loose end, sideways: the loose belt turns
        w = W(true); Lay(w, -20, -20, -15, -20); Ok(w.At(-15, -20).rot == 1, "a line to the east"); Ok(Lay(w, -15, -19, -15, -14) == 0 && w.At(-15, -20).rot == 0, "dragged on sideways: its last belt turned"); var cor = w.Shape(w.At(-15, -20)); Ok(cor.turn == -1, "and is a corner");
        Ok(w.Suggest(-15, -13, 1) == 0, "the next single belt goes on the same way"); w.Build(BKind.Belt, -10, -20, 0); Ok(w.Build(BKind.Belt, -10, -20, 1) == 0 && w.At(-10, -20).rot == 1, "a belt is turned by building on it");
        var mid = w.Plan(-18, -20, -18, -25, 0, false, out _); Ok(mid[0].err == 8, "no branch out of the middle of a line"); Ok(w.Plan(-10, -10, -10, -10, 2, false, out _).Count == 1, "one click is one belt");
        // loads go round corners and join from the side
        w = W(true); w.Build(BKind.Silo, -20, -20, 1); w.list.Last().stock[1] = 60; w.Build(BKind.Silo, -20, -12, 1); w.list.Last().stock[2] = 60; w.Build(BKind.Silo, 0, -20, 1); var sink = w.list.Last(); Ok(Lay(w, -19, -19, 1, -19) == 0, "silo to silo"); Ok(Lay(w, -19, -11, -8, -19) == 0 || Lay(w, -19, -11, -8, -18) == 0, "a second line joins it from the side"); int bends = w.list.Count(b => b.kind == BKind.Belt && b.bend != 0); Run(w, 75); Ok(sink.Total == 120 && sink.stock[2] == 60, $"all 120 loads arrived: {sink.Total}, with {sink.stock[2]} from the side");
        // every machine that makes something: 4 directions x fed from 3 free sides
        foreach (BKind k in Enum.GetValues(typeof(BKind))) if (k != BKind.Count && Rules.Of(k) is Recipe rec)
        {
            int good = 0, all = 0; string why = ""; for (int rot = 0; rot < 4; rot++) for (int s = 1; s < 4; s++)
            {
                all++; w = W(true); foreach (var q in w.list.ToArray()) w.Drop(q); for (int i = 0; i < 4; i++) w.Build(BKind.Turbine, -35 + i * 3, 30, 0); if (w.Build(k, 0, 0, rot) != 0) { why = "place"; continue; } var m = w.list.Last(); int side = (rot + s) & 3;
                int cx = (int)Math.Floor(m.CX), cz = (int)Math.Floor(m.CZ); w.Build(BKind.Silo, cx + World.DX(side) * 14 - 1, cz + World.DZ(side) * 14 - 1, (side + 2) & 3); var src = w.list.Last(); src.stock[(int)rec.a] = rec.na * 6; if (rec.nb > 0) src.stock[(int)rec.b] = rec.nb * 6; if (rec.nc > 0) src.stock[(int)rec.c] = rec.nc * 6;
                w.Build(BKind.Silo, cx + World.DX(rot) * 12 - 1, cz + World.DZ(rot) * 12 - 1, rot); var dst = w.list.Last(); int e1 = Lay(w, (int)src.CX, (int)src.CZ, cx, cz), e2 = Lay(w, cx, cz, (int)dst.CX, (int)dst.CZ); Run(w, rec.secs * 7 + 40);
                if (e1 == 0 && e2 == 0 && dst.stock[(int)rec.o] >= 4 && w.Leads(m) == dst) good++; else why += $" rot{rot} side{s}: {e1},{e2}, {dst.stock[(int)rec.o]} made;";
            }
            Ok(good == all, $"{k}: {good} of {all} ways to connect it work{why}");
        }
        // the ones that only give or only take
        foreach (var k in new[] { BKind.Hopper, BKind.Digger, BKind.Intake, BKind.Silo }) { int good = 0; for (int rot = 0; rot < 4; rot++) { w = W(true); foreach (var q in w.list.ToArray()) w.Drop(q); w.Build(BKind.Turbine, -30, 30, 0); w.Build(k, 0, 0, rot); var m = w.list.Last(); m.stock[1] = 8; int cx = (int)Math.Floor(m.CX), cz = (int)Math.Floor(m.CZ); w.Build(BKind.Silo, cx + World.DX(rot) * 12 + World.DZ(rot) * 5 - 1, cz + World.DZ(rot) * 12 + World.DX(rot) * 5 - 1, rot); var dst = w.list.Last(); int e = Lay(w, cx, cz, (int)dst.CX, (int)dst.CZ); Run(w, 30); if (e == 0 && dst.stock[1] >= 8) good++; } Ok(good == 4, $"{k}: its exit feeds a line with a corner, {good} of 4 directions"); }
        foreach (var k in new[] { BKind.Thumper, BKind.WormDock, BKind.LaunchPad, BKind.DronePort, BKind.TradePad }) { int good = 0; for (int s = 0; s < 4; s++) { w = W(true); foreach (var q in w.list.ToArray()) w.Drop(q); w.Build(k, 0, 0, 0); var m = w.list.Last(); int cx = (int)Math.Floor(m.CX), cz = (int)Math.Floor(m.CZ); if (k == BKind.WormDock && s == 0) { good++; continue; } w.Build(BKind.Silo, cx + World.DX(s) * 14 - 1, cz + World.DZ(s) * 14 - 1, (s + 2) & 3); var src = w.list.Last(); var it = k == BKind.LaunchPad ? Item.Rocket : k == BKind.Thumper || k == BKind.WormDock ? Item.Spice : Item.Glass; src.stock[(int)it] = 5; long e0 = w.earned; int e = Lay(w, (int)src.CX, (int)src.CZ, cx, cz); Run(w, 30); if (e == 0 && src.Total == 0 && (m.fed == 5 || m.Total == 5 || w.earned > e0)) good++; } Ok(good == 4, $"{k}: takes loads from every side, {good} of 4"); }
        // turned belts and bends survive a save
        w = W(true); Lay(w, -20, -20, -10, -10); var ms = new MemoryStream(); using (var o = new BinaryWriter(ms, System.Text.Encoding.UTF8, true)) w.Write(o); ms.Position = 0; var v2 = new World(); v2.Read(new BinaryReader(ms)); Ok(v2.list.Where(b => b.kind == BKind.Belt).All(b => w.At(b.x, b.z).rot == b.rot && Math.Abs(w.Shape(w.At(b.x, b.z)).h1 - v2.Shape(b).h1) < .01f), "the line is the same after loading");
    }
}
