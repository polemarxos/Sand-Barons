using System; using System.Collections.Generic; using System.IO;
namespace SandBarons
{
    /// <summary>A railway between two stations with its train. The rails find their own way over the dunes.</summary>
    public class Track
    {
        public int id, a, b, ea, eb; public float[] x, z, y; public float len, da, db;                    // points one step apart; da, db: how far the stations have sunk since
        public float s, v, t, work; public bool off; public int dir = 1, at = 0; public int[] load = new int[Rules.Items]; public readonly int[][] box = { new int[Rules.Items], new int[Rules.Items] }; public readonly int[] nextOut = new int[2];
        public const float Front = 6.7f, End = 1.7f, Speed = 15; public const int Cap = 120, Store = 240; public static readonly float[] Cars = { 0, -3.15f, -5.65f };   // loco and two wagons
        public int Total(int[] q) { int n = 0; foreach (int i in q) n += i; return n; } public int Load => shown >= 0 ? shown : Total(load); public int shown = -1, shownItem = 1, boxA, boxB; public int Kind { get { if (shown >= 0) return shownItem; int m = 1; for (int i = 1; i < load.Length; i++) if (load[i] > load[m]) m = i; return m; } }
        public float Step => len / (x.Length - 1);
        public void At(float s, out float px, out float py, out float pz) { float q = Math.Max(0, Math.Min(x.Length - 1.001f, s / Step)); int i = (int)q; q -= i; px = x[i] + (x[i + 1] - x[i]) * q; pz = z[i] + (z[i + 1] - z[i]) * q; py = Y(i) + (Y(i + 1) - Y(i)) * q; }
        public float Y(int i) { float d = i * Step, e = len - d; return y[i] + da * Math.Max(0, Math.Min(1, (20 - d) / 12)) + db * Math.Max(0, Math.Min(1, (20 - e) / 12)); }
    }
    public partial class World
    {
        public readonly List<Track> tracks = new List<Track>(); readonly Dictionary<int, float> railAt = new Dictionary<int, float>(); public const float LaneZ = -1.0f; public const int RailCost = 900; public int trackVer;
        public Track TrackOf(int station) => tracks.Find(t => t.a == station || t.b == station);
        static void Lane(Building b, float lx, out float x, out float z) { float s = DZ(b.rot), c = DX(b.rot); x = b.CX + lx * s + LaneZ * c; z = b.CZ - lx * c + LaneZ * s; }

        /// <summary>The way from one station to the other: the shortest of the four that hits nothing. Null when all are blocked.</summary>
        public Track Route(Building a, Building b, bool free = false)
        {
            Track best = null; float bl = 1e9f; bool rough = false; for (int way = 0; way < 5 && (way < 1 || best == null || rough); way++) for (int bow = 0; bow < 3; bow++) for (int k = 0; k < 4; k++)
            {
                int ea = (k & 1) == 0 ? 1 : -1, eb = (k & 2) == 0 ? 1 : -1; Lane(a, -ea * 4, out float x0, out float z0); Lane(a, ea * 4, out float x1, out float z1); Lane(b, eb * 4, out float x2, out float z2); Lane(b, -eb * 4, out float x3, out float z3); float d = Dist(x1, z1, x2, z2), h = Math.Max(7, Math.Min(38, d * (bow == 0 ? .42f : bow == 1 ? .24f : .7f))), aside = way == 0 ? 0 : (way & 1) == 1 ? 14 * ((way + 1) / 2) : -14 * (way / 2); if (d < 6) continue; float ox = -(z2 - z1) / d * aside, oz = (x2 - x1) / d * aside;
                float ux = (x1 - x0) / 8, uz = (z1 - z0) / 8, vx = (x2 - x3) / 8, vz = (z2 - z3) / 8; var px = new List<float> { x0 }; var pz = new List<float> { z0 }; for (int i = 1; i < 8; i++) { px.Add(x0 + ux * i); pz.Add(z0 + uz * i); }
                int n = (int)(d * 2.2f) + 8; for (int i = 0; i <= n; i++) { float t = i / (float)n, q = 1 - t, c0 = q * q * q, c1 = 3 * q * q * t, c2 = 3 * q * t * t, c3 = t * t * t; float bump = 16 * t * t * q * q; px.Add(c0 * x1 + c1 * (x1 + ux * h) + c2 * (x2 + vx * h) + c3 * x2 + ox * bump); pz.Add(c0 * z1 + c1 * (z1 + uz * h) + c2 * (z2 + vz * h) + c3 * z2 + oz * bump); } for (int i = 1; i <= 8; i++) { px.Add(x2 - vx * i); pz.Add(z2 - vz * i); }
                float len = 0; for (int i = 1; i < px.Count; i++) len += Dist(px[i], pz[i], px[i - 1], pz[i - 1]); if (len >= bl) continue;
                // the same step everywhere
                int m = Math.Max(20, (int)Math.Round(len / .8f)); var r = new Track { a = a.id, b = b.id, ea = ea, eb = eb, len = len, x = new float[m + 1], z = new float[m + 1], y = new float[m + 1] }; int j = 0; float seg = Dist(px[0], pz[0], px[1], pz[1]), gone = 0; for (int i = 0; i <= m; i++) { float want = i * len / m; while (j < px.Count - 2 && gone + seg < want) { gone += seg; j++; seg = Dist(px[j], pz[j], px[j + 1], pz[j + 1]); } float t = seg > 0 ? Math.Min(1, (want - gone) / seg) : 0; r.x[i] = px[j] + (px[j + 1] - px[j]) * t; r.z[i] = pz[j] + (pz[j + 1] - pz[j]) * t; }
                // tight bends count as a detour
                float tight = 0; for (int i = 3; i < m; i++) { double a1 = Math.Atan2(r.x[i + 1] - r.x[i - 1], r.z[i + 1] - r.z[i - 1]) - Math.Atan2(r.x[i - 1] - r.x[i - 3], r.z[i - 1] - r.z[i - 3]); tight = Math.Max(tight, (float)Math.Abs(Math.IEEERemainder(a1, 6.28318530718)) / (2 * r.Step)); } float score = len * (1 + Math.Max(0, tight - .17f) * 9); if (score >= bl) continue;
                if (!free) { bool hit = false; float st = r.Step; for (int i = 0; i <= m && !hit; i++) { if (i * st < 8 || len - i * st < 8) continue; float X = r.x[i], Z = r.z[i]; if (Math.Abs(X) > 150 || Math.Abs(Z) > 150 || ByHull(X, Z, 2)) hit = true; for (int u = -1; u <= 1; u++) for (int w = -1; w <= 1; w++) { var o = At((int)Math.Floor(X + u * 1.1f), (int)Math.Floor(Z + w * 1.1f)); if (o != null && !(o == a && i * st < 10.5f) && !(o == b && len - i * st < 10.5f)) hit = true; } foreach (var p in props) if (Dist(p.x, p.z, X, Z) < p.r + 1.3f && (p.y + p.h > f.Height(X, Z) - .5f || Math.Min(i * st, len - i * st) < 22 && Bear(X, Z, 1.3f) > NoHold)) hit = true; if (railAt.ContainsKey(Key((int)Math.Floor(X), (int)Math.Floor(Z)))) hit = true; foreach (var c in caves) if (Dist(c.x, c.z, X, Z) < 3.2f) hit = true; } if (hit) continue; }
                // heights: over the tops, gently
                var top = new float[m + 1]; for (int i = 0; i <= m; i++) { float v = -99; for (int u = -4; u <= 4; u++) { int q = Math.Max(0, Math.Min(m, i + u)); v = Math.Max(v, Math.Max(f.Height(r.x[q], r.z[q]), Bear(r.x[q], r.z[q], 1))); } top[i] = v + .15f; } for (int i = 0; i <= m; i++) { float d0 = i * r.Step, d1 = len - d0; if (d0 < 9) top[i] = a.y + .14f; else if (d1 < 9) top[i] = b.y + .14f; }
                for (int pass = 0; pass < 3; pass++) { var o = (float[])top.Clone(); for (int i = 0; i <= m; i++) { float d0 = i * r.Step, d1 = len - d0; if (d0 < 9 || d1 < 9) continue; float s = 0; int c = 0; for (int u = -6; u <= 6; u++) { int q = i + u; if (q < 0 || q > m) continue; s += o[q]; c++; } top[i] = s / c; } } for (int i = 1; i <= m; i++) if (i * r.Step >= 9 && len - i * r.Step >= 9) top[i] = Math.Max(top[i], top[i - 1] - .3f * r.Step); for (int i = m - 1; i >= 0; i--) if (i * r.Step >= 9 && len - i * r.Step >= 9) top[i] = Math.Max(top[i], top[i + 1] - .3f * r.Step);
                for (int i = 0; i <= m; i++) { float d0 = i * r.Step - 9, d1 = len - i * r.Step - 9; if (d0 < 0 || d1 < 0) continue; top[i] = Math.Max(Math.Min(top[i], Math.Min(a.y + .4f * d0, b.y + .4f * d1) + .14f), Math.Max(a.y - .4f * d0, b.y - .4f * d1) + .14f); } r.y = top; best = r; bl = score; rough = tight > .22f;
            }
            return best;
        }
        /// <summary>Joins a station to the nearest one that is still alone. 0, or why not: 2 money, 10 something in the way, 12 no other station.</summary>
        public int Link(int id)
        {
            if (!byId.TryGetValue(id, out var a) || a.kind != BKind.Station || TrackOf(id) != null) return 12; var l = list.FindAll(o => o.kind == BKind.Station && o != a && TrackOf(o.id) == null); if (l.Count == 0) return 12; l.Sort((p, q) => Dist(p.CX, p.CZ, a.CX, a.CZ).CompareTo(Dist(q.CX, q.CZ, a.CX, a.CZ)));
            int e = 10; foreach (var b in l) { var t = Route(b, a); if (t == null) continue; int c = (int)t.len * RailCost; if (money < c) { e = 2; continue; } money -= c; t.id = nextId++; t.s = Track.Front; AddTrack(t); E(EvKind.Linked, a.CX, a.y, a.CZ, t.id, c); return 0; } return e;
        }
        public void AddTrack(Track t) { tracks.Add(t); if (t.id >= nextId) nextId = t.id + 1; Rails(); }
        void Rails() { trackVer++; railAt.Clear(); foreach (var t in tracks) for (int i = 0; i < t.x.Length; i++) for (int u = -1; u <= 1; u++) for (int w = -1; w <= 1; w++) { int k = Key((int)Math.Floor(t.x[i] + u * .8f), (int)Math.Floor(t.z[i] + w * .8f)); if (!railAt.TryGetValue(k, out float y) || t.y[i] < y) railAt[k] = t.y[i]; } }
        public void DropTracks(int station) { int n = tracks.RemoveAll(t => { if (t.a != station && t.b != station) return false; foreach (var p in players.Values) if (p.veh == -t.id) p.veh = 0; return true; }); if (n > 0) Rails(); }
        /// <summary>Rails over this ground, too low to build under?</summary>
        bool UnderRail(int x, int z) => railAt.TryGetValue(Key(x, z), out float y) && y - f.Height(x + .5f, z + .5f) < 1.5f;

        /// <summary>Asked for by a player: joins a lonely station.</summary>
        public void TryLink(int id) { int e = Link(id); if (e != 0) E(EvKind.Denied, 0, 0, 0, e); }
        /// <summary>The ends follow their stations down.</summary>
        public void Sag(Track t) { if (byId.TryGetValue(t.a, out var a)) t.da = a.y + .14f - t.y[0]; if (byId.TryGetValue(t.b, out var b)) t.db = b.y + .14f - t.y[t.y.Length - 1]; }
        void RunTrains(float dt)
        {
            foreach (var t in tracks)
            {
                if (!byId.TryGetValue(t.a, out var a) || !byId.TryGetValue(t.b, out var b)) continue; Sag(t); float lo = Track.Front, hi = t.len - Track.End;
                if (t.at < 0)
                {
                    float left = t.dir > 0 ? hi - t.s : t.s - lo; float want = Math.Min(Track.Speed, (float)Math.Sqrt(2 * 2.6f * Math.Max(0, left)) + .25f); t.v += Math.Max(-9 * dt, Math.Min(3.2f * dt, want - t.v)); t.s += t.v * t.dir * dt; Plow(t, dt); if (left <= .06f || t.dir > 0 && t.s >= hi || t.dir < 0 && t.s <= lo) { t.s = t.dir > 0 ? hi : lo; t.v = 0; t.at = t.dir > 0 ? 1 : 0; t.t = 0; t.off = t.Total(t.load) > 0; t.dir = -t.dir; E(EvKind.Arrived, (t.at == 0 ? a : b).CX, a.y, (t.at == 0 ? a : b).CZ, t.id); } continue;
                }
                var st = t.at == 0 ? a : b; var ot = t.at == 0 ? b : a; t.t += dt; t.work += dt * 45; int can = (int)t.work; t.work -= can; if (t.off) { for (int i = 1; i < Rules.Items && can > 0; i++) { int n = Math.Min(can, Math.Min(t.load[i], Track.Store - t.Total(t.box[t.at]))); if (n <= 0) continue; t.load[i] -= n; t.box[t.at][i] += n; can -= n; } if (t.Total(t.load) == 0) { t.off = false; t.t = .1f; } continue; }
                for (int i = 1; i < Rules.Items && can > 0; i++) { int n = Math.Min(can, Math.Min(st.stock[i], Track.Cap - t.Total(t.load))); if (n <= 0) continue; st.stock[i] -= n; t.load[i] += n; can -= n; }
                int all = t.Total(t.load); if (all >= Track.Cap || t.t > 12 && all > 0 || t.t > 6 && all == 0 && Sum(ot.stock) >= 20) { t.at = -1; t.v = 0; E(EvKind.Departed, st.CX, st.y, st.CZ, t.id); }
            }
        }
        /// <summary>Sand on the rails is thrown aside.</summary>
        void Plow(Track t, float dt)
        {
            t.work += dt; if (t.work < .1f) return; t.work = 0; t.At(t.s + (t.dir > 0 ? 2.5f : -7f), out float x, out float y, out float z); t.At(t.s + (t.dir > 0 ? 3.5f : -8f), out float x2, out _, out float z2); float h = f.Height(x, z) - y + .1f; if (h < .06f) return; float dx = x2 - x, dz = z2 - z, d = (float)Math.Sqrt(dx * dx + dz * dz); if (d < .1f) return; float v = f.Dig(x, z, 1.5f, Math.Min(2.5f, h * 5), Locked), s = rng.Next(2) * 2 - 1; f.Spread(x - dz / d * s * 3.4f, z + dx / d * s * 3.4f, 1.3f, v);
        }
        static int Sum(int[] a) { int n = 0; foreach (int i in a) n += i; return n; }
        public static void WriteT(BinaryWriter o, Track t) { o.Write(t.id); o.Write(t.a); o.Write(t.b); o.Write((sbyte)t.ea); o.Write((sbyte)t.eb); o.Write(t.len); o.Write((ushort)t.x.Length); for (int i = 0; i < t.x.Length; i++) { o.Write((short)Math.Round(t.x[i] * 180)); o.Write((short)Math.Round(t.z[i] * 180)); o.Write((short)Math.Round(t.y[i] * 500)); } o.Write(t.s); o.Write(t.v); o.Write(t.t); o.Write((sbyte)t.dir); o.Write((sbyte)t.at); o.Write(t.off); foreach (int i in t.load) o.Write((ushort)i); foreach (var q in t.box) foreach (int i in q) o.Write((ushort)i); }
        public static Track ReadT(BinaryReader r, int ver = Version) { var t = new Track { id = r.ReadInt32(), a = r.ReadInt32(), b = r.ReadInt32(), ea = r.ReadSByte(), eb = r.ReadSByte(), len = r.ReadSingle() }; int n = r.ReadUInt16(); t.x = new float[n]; t.z = new float[n]; t.y = new float[n]; for (int i = 0; i < n; i++) { t.x[i] = r.ReadInt16() / 180f; t.z[i] = r.ReadInt16() / 180f; t.y[i] = r.ReadInt16() / 500f; } t.s = r.ReadSingle(); t.v = r.ReadSingle(); t.t = r.ReadSingle(); t.dir = r.ReadSByte(); t.at = r.ReadSByte(); t.off = r.ReadBoolean(); Stock(r, ver).CopyTo(t.load, 0); foreach (var q in t.box) Stock(r, ver).CopyTo(q, 0); return t; }

        // ---------------- how much each machine gives, loads and money a minute
        float rateT; void Rates(float dt) { rateT += dt; if (rateT < 5) return; rateT = 0; foreach (var b in list) { if (b.kind == BKind.Belt && b.outN == 0 && b.rate == 0) continue; float a = b.outN * 12f, c = b.outV * 12f; b.rate += (a - b.rate) * .35f; b.worth += (c - b.worth) * .35f; if (b.rate < .4f && a == 0) { b.rate = b.worth = 0; b.mix = 0; } b.outN = 0; b.outV = 0; } }
        static void Tally(Building b, Item it) { b.outN++; b.outV += Rules.Price(it); }
    }
}
