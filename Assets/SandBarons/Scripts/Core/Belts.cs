using System; using System.Collections.Generic;
namespace SandBarons
{
    /// <summary>How one belt lies: heights at both ends, bends, what joins it. The end of a belt is always exactly the start of the next one.</summary>
    public struct BeltShape
    {
        public float y, h0, h1, m0, m1, lift;      // y: height of the tile; h: ends relative to y; m: slopes there; lift: over a bump in the middle
        public int turn;                           // -1 loads come in from the left, +1 from the right, 0 straight
        public bool left, right, fed, ends; public Building into;   // side lines that join a straight one; fed: something gives it loads; ends: it leads nowhere
        public float H(float s)
        {
            if (s < 0) return h0 + m0 * s; if (s > 1) return h1 + m1 * (s - 1); float a = s * s, b = a * s;
            return h0 * (2 * b - 3 * a + 1) + m0 * (b - 2 * a + s) + h1 * (3 * a - 2 * b) + m1 * (b - a) + lift * 16 * a * (1 - s) * (1 - s);
        }
        /// <summary>Place (x right, z forward, from the middle of the tile) and heading along the belt, s from 0 to 1.</summary>
        public void At(float s, out float x, out float z, out float dx, out float dz)
        {
            if (turn == 0 || s >= 1) { x = 0; z = s - .5f; dx = 0; dz = 1; return; }
            if (s <= 0) { x = turn * (.5f - s); z = 0; dx = -turn; dz = 0; return; }
            float a = s * (float)Math.PI / 2, c = (float)Math.Cos(a), n = (float)Math.Sin(a); x = turn * (.5f - .5f * n); z = .5f - .5f * c; dx = -turn * c; dz = n;
        }
    }
    public class PlanCell { public int x, z, rot, err; public bool old, split, flip; }

    public partial class World
    {
        /// <summary>Goes up each time something is built, removed or turned.</summary>
        public int layout;
        public static bool Takes(BKind k) => Split(k) || k == BKind.Cable || k == BKind.Tunnel || k == BKind.Station || k == BKind.TradePad || k == BKind.Hopper || k == BKind.Silo || k == BKind.DronePort || k == BKind.Drum || k == BKind.Cannon || k == BKind.Thumper || k == BKind.WormDock;
        /// <summary>Does n put loads into this cell, moving in direction dir?</summary>
        public static bool Feeds(Building n, int x, int z, int dir)
        {
            dir &= 3; if (n == null || !n.Def.output) return false; if (n.kind == BKind.Belt) return n.rot == dir && n.x + DX(dir) == x && n.z + DZ(dir) == z;
            if (Split(n.kind)) return dir != ((n.rot + 2) & 3) && n.x + DX(dir) == x && n.z + DZ(dir) == z; if (n.rot != dir) return false; OutCell(n, out int ox, out int oz); return ox == x && oz == z;
        }
        void Inputs(Building b, Func<int, int, Building> at, out bool back, out bool left, out bool right, out int turn)
        {
            int r = b.rot, l = (r + 3) & 3, g = (r + 1) & 3; back = Feeds(at(b.x - DX(r), b.z - DZ(r)), b.x, b.z, r); left = Feeds(at(b.x + DX(l), b.z + DZ(l)), b.x, b.z, g); right = Feeds(at(b.x + DX(g), b.z + DZ(g)), b.x, b.z, l); turn = !back && left != right ? left ? -1 : 1 : 0;
        }
        public BeltShape Shape(Building b, Func<int, int, Building> at = null, int depth = 0)
        {
            if (at == null) at = At; var q = new BeltShape(); Inputs(b, at, out bool back, out bool left, out bool right, out q.turn); q.fed = back || left || right; if (q.turn == 0) { q.left = left; q.right = right; }
            int r = b.rot, side = q.turn == 0 ? (r + 2) & 3 : q.turn < 0 ? (r + 3) & 3 : (r + 1) & 3, go = (side + 2) & 3; float cx = b.x + .5f, cz = b.z + .5f, len = q.turn == 0 ? 1 : .785f;
            var from = at(b.x + DX(side), b.z + DZ(side)); bool mach = from != null && from.kind != BKind.Belt && Feeds(from, b.x, b.z, go); if (mach) q.h0 = from.y; else Ground(cx + DX(side) * .5f, cz + DZ(side) * .5f, go, out q.h0, out q.m0);
            var to = at(b.x + DX(r), b.z + DZ(r)); if (to != null && to.kind != BKind.Belt && Takes(to.kind)) { q.h1 = to.y; q.into = to; }
            else
            {
                Ground(cx + DX(r) * .5f, cz + DZ(r) * .5f, r, out q.h1, out q.m1); q.ends = to == null || to.kind != BKind.Belt || to.rot == ((r + 2) & 3);
                if (!q.ends && to.rot != r && depth < 4) { Inputs(to, at, out _, out _, out _, out int tt); if (tt == 0) { var s = Shape(to, at, depth + 1); q.h1 = s.y + s.H(.5f); q.m1 = 0; } }
            }
            q.y = (q.h0 + q.h1) / 2; q.h0 -= q.y; q.h1 -= q.y; q.m0 *= len; q.m1 *= len; q.lift = Math.Max(0, Math.Min(.4f, f.Height(cx, cz) - q.y - q.H(.5f))); return q;
        }
        void Ground(float x, float z, int dir, out float h, out float slope) { h = f.Height(x, z); slope = f.Height(x + DX(dir) * .5f, z + DZ(dir) * .5f) - f.Height(x - DX(dir) * .5f, z - DZ(dir) * .5f); }

        /// <summary>A belt that leads nowhere yet.</summary>
        public bool Dangling(Building n) { if (n == null || n.kind != BKind.Belt) return false; var f2 = At(n.x + DX(n.rot), n.z + DZ(n.rot)); return f2 == null || (f2.kind == BKind.Belt ? f2.rot == ((n.rot + 2) & 3) : !Takes(f2.kind)); }
        int Feeder(int x, int z) { for (int d = 0; d < 4; d++) if (Feeds(At(x - DX(d), z - DZ(d)), x, z, d)) return d; return -1; }
        int Loose(int x, int z) { int r = -1; for (int d = 0; d < 4; d++) { var n = At(x - DX(d), z - DZ(d)); if (Dangling(n) && n.rot != ((d + 2) & 3) && (r < 0 || n.rot == d)) r = d; } return r; }
        int SideTaker(int x, int z, int r, Building not) { int k = -1; foreach (int d in new[] { (r + 1) & 3, (r + 3) & 3 }) { var n = At(x + DX(d), z + DZ(d)); if (n != null && n != not && n.kind != BKind.Belt && Takes(n.kind)) k = k < 0 ? d : 9; } return k == 9 ? -1 : k; }
        /// <summary>The direction a single belt most likely wants here.</summary>
        public int Suggest(int x, int z, int rot)
        {
            int d = Feeder(x, z); var src = d >= 0 ? At(x - DX(d), z - DZ(d)) : null; if (d < 0) d = Loose(x, z);
            if (d >= 0) { var f2 = At(x + DX(d), z + DZ(d)); if (f2 != null && (f2.kind == BKind.Belt || Takes(f2.kind))) return d; int s = SideTaker(x, z, d, src); return s >= 0 ? s : d; }
            int one = -1; for (int r = 0; r < 4; r++) { var n = At(x + DX(r), z + DZ(r)); if (n != null && n.kind != BKind.Belt && Takes(n.kind)) one = one < 0 ? r : 9; } if (one >= 0) return one < 9 ? one : rot;
            for (int r = 0; r < 4; r++) { var n = At(x + DX(r), z + DZ(r)); if (n != null && n.kind == BKind.Belt && n.rot != ((r + 2) & 3)) one = one < 0 ? r : 9; } return one >= 0 && one < 9 ? one : rot;   // beside a line: into it
        }

        /// <summary>The line somebody means who drags from a to b. Out of the middle of a line it starts with a splitter. Dragged the wrong way round, from where loads should go to where they come from, it is turned.</summary>
        public List<PlanCell> Join(int ax, int az, int bx, int bz, int rot, bool flip, out Building into)
        {
            var l = Plan(ax, az, bx, bz, rot, flip, out into); if (ax == bx && az == bz) return l; var A = At(ax, az); if (A == null) { var B = At(bx, bz); if (B == null || B.kind != BKind.Belt || !l.Exists(c => c.err == 9)) return l; }
            else if (A.kind == BKind.Belt ? Fed(A) || l.Count > 0 && l[0].rot == A.rot && l[0].x == ax && l[0].z == az : A.Def.output) return l;
            var q = Plan(bx, bz, ax, az, rot, flip, out var end); if (q.Count == 0 || q.Exists(c => c.err != 0) || A != null && end != A || q.Exists(c => c.flip)) return l; into = end; return q;
        }
        bool Fed(Building b) { Inputs(b, At, out bool k, out bool l, out bool r, out _); return k || l || r; }
        /// <summary>A loose line that points at us and that nothing feeds yet: gives its belts turned round, so that it goes on with ours. Null when it carries loads.</summary>
        List<PlanCell> Round(Building e)
        {
            var l = new List<PlanCell>(); var b = e; for (int i = 0; i < 300; i++) { int n = 0; Building up = null; for (int d = 0; d < 4; d++) { var q = At(b.x - DX(d), b.z - DZ(d)); if (Feeds(q, b.x, b.z, d)) { n++; up = q; } } if (n > 1 || up != null && up.kind != BKind.Belt || up == e) return null; l.Add(new PlanCell { x = b.x, z = b.z, rot = ((up ?? b).rot + 2) & 3, old = true, flip = true }); if (up == null) return l; b = up; } return null;
        }

        /// <summary>A line from a to b with at most one corner. Starts at the exit of a machine, turns a loose end towards the new line, stops at what it reaches.</summary>
        public List<PlanCell> Plan(int ax, int az, int bx, int bz, int rot, bool flip, out Building into)
        {
            into = null; var l = new List<PlanCell>(); var A = At(ax, az); int start = -1; Building from = null; if (A != null && A.kind != BKind.Belt) { from = A; if (At(bx, bz) == A) return l; if (A.Def.output && !Split(A.kind)) { OutCell(A, out ax, out az); start = A.rot; A = At(ax, az); if (A != null && A.kind != BKind.Belt) return l; } }
            if (A != null && A.kind == BKind.Belt) start = A.rot; else if (start < 0) { start = Feeder(ax, az); if (start < 0) start = Loose(ax, az); }
            int dx = Math.Max(-40, Math.Min(40, bx - ax)), dz = Math.Max(-40, Math.Min(40, bz - az)); if (dx == 0 && dz == 0) l.Add(new PlanCell { x = ax, z = az, rot = from != null && start >= 0 ? start : rot, old = A != null });
            else
            {
                int rx = dx > 0 ? 1 : 3, rz = dz > 0 ? 0 : 2; bool xf = Math.Abs(dx) >= Math.Abs(dz); if (dx != 0 && dz != 0) { if (start == rx) xf = true; else if (start == rz) xf = false; if (flip) xf = !xf; if (A != null && A.kind == BKind.Belt) { int first = xf ? rx : rz; if (first == ((A.rot + 2) & 3) || first == A.rot && !Dangling(A)) xf = !xf; } }
                int n1 = Math.Abs(xf ? dx : dz), n2 = Math.Abs(xf ? dz : dx), r1 = xf ? rx : rz, r2 = xf ? rz : rx, x = ax, z = az; for (int i = 0; i < n1 + n2; i++) { int r = i < n1 ? r1 : r2; l.Add(new PlanCell { x = x, z = z, rot = r }); x += DX(r); z += DZ(r); } l.Add(new PlanCell { x = x, z = z, rot = n2 > 0 ? r2 : r1 });
                while (l.Count > 0 && At(l[0].x, l[0].z) is Building q && q.kind != BKind.Belt) l.RemoveAt(0);
                while (l.Count > 0 && At(l[l.Count - 1].x, l[l.Count - 1].z) is Building q && q.kind != BKind.Belt) { into = q; l.RemoveAt(l.Count - 1); }
                if (l.Count > 1 && into == null && At(l[l.Count - 1].x, l[l.Count - 1].z) is Building e && e.kind == BKind.Belt) { if (e.rot == ((l[l.Count - 2].rot + 2) & 3)) { var tr = Round(e); if (tr == null) l[l.Count - 1].err = 9; else { l.RemoveAt(l.Count - 1); l.AddRange(tr); var z9 = l[l.Count - 1]; into = At(z9.x + DX(z9.rot), z9.z + DZ(z9.rot)); } } else { into = e; l.RemoveAt(l.Count - 1); } }
            }
            if (l.Count == 0) return l; var a = l[0]; var b0 = At(a.x, a.z);
            if (b0 == null) { var n = At(a.x - DX(a.rot), a.z - DZ(a.rot)); if (Dangling(n) && n.rot != a.rot && n.rot != ((a.rot + 2) & 3) && Feeder(a.x, a.z) < 0) l.Insert(0, new PlanCell { x = n.x, z = n.z, rot = a.rot }); }
            else if (l.Count > 1 && b0.kind == BKind.Belt && b0.rot != a.rot && (!Dangling(b0) || b0.rot == ((a.rot + 2) & 3))) { if (b0.rot == ((a.rot + 2) & 3)) a.err = 8; else { a.split = true; a.rot = b0.rot; a.err = Check(BKind.Splitter, a.x, a.z, a.rot, false); } }
            var z0 = l[l.Count - 1]; if (into == null && l.Count > 1 && z0.err == 0 && !z0.flip) { var n = At(z0.x + DX(z0.rot), z0.z + DZ(z0.rot)); if (n == null) { int s = SideTaker(z0.x, z0.z, z0.rot, from); if (s >= 0) { z0.rot = s; into = At(z0.x + DX(s), z0.z + DZ(s)); } } else if (n.kind != BKind.Belt && Takes(n.kind) || n.kind == BKind.Belt && n.rot != ((z0.rot + 2) & 3)) into = n; }
            long left = money; for (int i = 0; i < l.Count; i++) { var c = l[i]; if (c.flip) continue; if (c.split) { c.old = true; left -= Rules.Def(BKind.Splitter).cost; if (c.err == 0 && left < 0) c.err = 2; continue; } var o = At(c.x, c.z); c.old = o != null && o.kind == BKind.Belt; if (c.err != 0) continue; if (c.old) { if (o.rot != c.rot && i > 0) { if (o.rot == ((l[i - 1].rot + 2) & 3)) { c.err = 9; continue; } into = o; l.RemoveRange(i, l.Count - i); break; } continue; } c.err = Check(BKind.Belt, c.x, c.z, c.rot, false); left -= Rules.Def(BKind.Belt).cost; if (c.err == 0 && left < 0) c.err = 2; }
            return l;
        }
        /// <summary>What the line of this belt ends in.</summary>
        public Building Follow1(Building b) { for (int i = 0; i < 400 && b != null; i++) { if (b.kind != BKind.Belt) return b; b = At(b.x + DX(b.rot), b.z + DZ(b.rot)); } return null; }
        /// <summary>Follows a line from a machine's exit to the machine it ends in. Null when it leads nowhere.</summary>
        public Building Leads(Building b, int max = 400)
        {
            OutCell(b, out int x, out int z); int dir = b.rot; for (int i = 0; i < max; i++) { var n = At(x, z); if (n == null) return null; if (n.kind != BKind.Belt) return Takes(n.kind) ? n : null; if (n.rot == ((dir + 2) & 3)) return null; dir = n.rot; x += DX(dir); z += DZ(dir); } return null;
        }
    }
}
