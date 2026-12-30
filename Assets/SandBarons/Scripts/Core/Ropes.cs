using System; using System.Collections.Generic; using System.IO;
namespace SandBarons
{
    /// <summary>A cableway: a loop of buckets between two stations, over dunes, pits and machines. The loop turns all the time; a bucket is filled and emptied as it passes a station.</summary>
    public class Rope
    {
        public int id, a, b; public float ax, az, bx, bz, len, s; public float[] pd, py;       // pylons: how far from a, how high their top
        public bool bore; public float dug; public int worm; public byte[] item, n; public readonly int[][] box = { new int[Rules.Items], new int[Rules.Items] }; public readonly int[] nextOut = new int[2]; public const float Gap = 9, Speed = 4.2f, Side = .95f; public const int Store = 240;
        public int Count => item.Length; public float Loop => 2 * len;
        /// <summary>Where bucket k is on the loop: 0 at station a, len at station b, then back.</summary>
        public float At(int k, float s) { float q = (k * Loop / Count + s) % Loop; return q; }
        public int Total(int e) { int m = 0; foreach (int i in box[e]) m += i; return m; }
    }
    public partial class World
    {
        public readonly List<Rope> ropes = new List<Rope>(); public const float RopeMax = 150, RopeTop = 3.35f; public const int RopeCost = 14;
        public Rope RopeOf(int station) => ropes.Find(t => t.a == station || t.b == station);
        /// <summary>Joins a cable station to the nearest one that is alone. 0, or why not: 2 money, 12 none, 23 too far, 24 not enough room for the pylons.</summary>
        public int Hang(int id)
        {
            if (!byId.TryGetValue(id, out var a) || a.kind != BKind.Cable || RopeOf(id) != null) return 12; Building b = null; float bd = 1e9f; foreach (var o in list) if (o.kind == BKind.Cable && o != a && RopeOf(o.id) == null) { float d = Dist(o.CX, o.CZ, a.CX, a.CZ); if (d < bd) { bd = d; b = o; } } if (b == null) return 12; if (bd > RopeMax) return 23; if (bd < 10) return 24; int c = (int)(bd * RopeCost); if (money < c) return 2;
            var t = new Rope { id = nextId++, a = b.id, b = a.id, ax = b.CX, az = b.CZ, bx = a.CX, bz = a.CZ, len = bd }; Masts(t, b.y, a.y); int n = Math.Max(4, (int)(t.Loop / Rope.Gap)); t.item = new byte[n]; t.n = new byte[n]; money -= c; ropes.Add(t); E(EvKind.Hung, a.CX, a.y, a.CZ, t.id, c); return 0;
        }
        /// <summary>Pylons every 28 m or so, each high enough for the rope to clear what stands and lies beneath it.</summary>
        void Masts(Rope t, float ya, float yb)
        {
            int n = Math.Max(0, (int)Math.Ceiling(t.len / 28) - 1); t.pd = new float[n]; t.py = new float[n]; float dx = (t.bx - t.ax) / t.len, dz = (t.bz - t.az) / t.len; for (int i = 0; i < n; i++)
            {
                float d0 = t.len * (i + 1) / (n + 1), best = d0; for (int k = 0; k < 11; k++) { float d = d0 + (k + 1) / 2 * ((k & 1) == 0 ? 1 : -1) * 1.0f, X = t.ax + dx * d, Z = t.az + dz * d; if (At((int)Math.Floor(X), (int)Math.Floor(Z)) == null && !ByHull(X, Z, 1)) { best = d; break; } } t.pd[i] = best;
                float top = f.Height(t.ax + dx * best, t.az + dz * best) + 6.5f; for (float d = best - 15; d <= best + 15; d += 1.5f) { if (d < 3 || d > t.len - 3) continue; float X = t.ax + dx * d, Z = t.az + dz * d, h = f.Height(X, Z); var o = At((int)Math.Floor(X), (int)Math.Floor(Z)); if (o != null) h = o.y + (o.kind == BKind.Turbine ? 9 : o.kind == BKind.Crane ? 7 : 4); top = Math.Max(top, h + 5.6f); } t.py[i] = top;
            }
        }
        public void Unhang(int station) { ropes.RemoveAll(t => t.a == station || t.b == station); }
        public void TryHang(int id) { int e = Hang(id); if (e != 0) E(EvKind.Denied, 0, 0, 0, e); }
        int Bucket(Rope t) { byId.TryGetValue(t.a, out var a); byId.TryGetValue(t.b, out var b); return (int)(4 * ((a == null ? 1 : Times(a.kind, a.lv)) + (b == null ? 1 : Times(b.kind, b.lv)))); }
        void RunRopes(float dt)
        {
            foreach (var t in ropes)
            {
                if (!byId.TryGetValue(t.a, out var a) || !byId.TryGetValue(t.b, out var b)) continue; bool ok = !a.broken && !b.broken && (!t.bore || t.dug >= 1); a.on = b.on = ok; if (!ok || !t.bore && (PowerRatio <= .05f || powerMade == 0 && charge <= 1)) { a.on = b.on = false; continue; }
                float was = t.s; t.s += (t.bore ? BoreSpeed : Rope.Speed * Math.Min(1, PowerRatio)) * dt; int cap = t.bore ? BoreLoad : Bucket(t);
                for (int k = 0; k < t.Count; k++) { float p = t.At(k, was), q = p + (t.s - was); if (p < t.len && q >= t.len) Pass(t, k, 1, b, cap); else if (q >= t.Loop) Pass(t, k, 0, a, cap); } if (t.s > t.Loop) t.s -= t.Loop;
            }
        }
        void Pass(Rope t, int k, int e, Building st, int cap)
        {
            if (t.n[k] > 0) { int m = Math.Min(t.n[k], Rope.Store - t.Total(e)); if (m > 0) { t.box[e][t.item[k]] += m; t.n[k] -= (byte)m; st.outN += m; st.outV += m * Rules.Price((Item)t.item[k]); } if (t.n[k] > 0) return; }
            int best = 0; for (int i = 1; i < Rules.Items; i++) if (st.stock[i] > st.stock[best]) best = i; if (best == 0) { t.item[k] = 0; return; } int g = Math.Min(cap, st.stock[best]); st.stock[best] -= g; t.item[k] = (byte)best; t.n[k] = (byte)g; st.sent = -1;
        }
        public static void WriteR(BinaryWriter o, Rope t) { o.Write(t.id); o.Write(t.a); o.Write(t.b); o.Write(t.ax); o.Write(t.az); o.Write(t.bx); o.Write(t.bz); o.Write(t.len); o.Write(t.s); o.Write((byte)t.pd.Length); for (int i = 0; i < t.pd.Length; i++) { o.Write(t.pd[i]); o.Write(t.py[i]); } o.Write((byte)t.Count); WriteLoads(o, t); foreach (var q in t.box) foreach (int i in q) o.Write((ushort)i); o.Write(t.bore); o.Write(t.dug); o.Write(t.worm); }
        public static Rope ReadR(BinaryReader r, int ver = Version) { var t = new Rope { id = r.ReadInt32(), a = r.ReadInt32(), b = r.ReadInt32(), ax = r.ReadSingle(), az = r.ReadSingle(), bx = r.ReadSingle(), bz = r.ReadSingle(), len = r.ReadSingle(), s = r.ReadSingle() }; int n = r.ReadByte(); t.pd = new float[n]; t.py = new float[n]; for (int i = 0; i < n; i++) { t.pd[i] = r.ReadSingle(); t.py[i] = r.ReadSingle(); } n = r.ReadByte(); t.item = new byte[n]; t.n = new byte[n]; ReadLoads(r, t); foreach (var q in t.box) for (int i = 0; i < q.Length; i++) q[i] = r.ReadUInt16(); if (ver > 12) { t.bore = r.ReadBoolean(); t.dug = r.ReadSingle(); t.worm = r.ReadInt32(); } return t; }
        public static void WriteLoads(BinaryWriter o, Rope t) { for (int i = 0; i < t.Count; i++) o.Write((byte)(t.item[i] << 6 | Math.Min(63, (int)t.n[i]))); }
        public static void ReadLoads(BinaryReader r, Rope t) { for (int i = 0; i < t.Count; i++) { int v = r.ReadByte(); t.item[i] = (byte)(v >> 6); t.n[i] = (byte)(v & 63); } }
    }
}
